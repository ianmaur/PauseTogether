using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace PauseTogether;

/// <summary>
/// Tracks which players are sitting in a menu and pauses the calendar when enough of them are.
/// </summary>
public class ServerPauseController
{
    private const int TickIntervalMs = 250;

    private readonly ICoreServerAPI sapi;
    private readonly IServerNetworkChannel channel;
    private readonly ILogger logger;
    private PauseTogetherConfig config;

    /// <summary>Players whose client has the mod, keyed by player UID → currently in a menu.</summary>
    private readonly Dictionary<string, bool> menuStates = new();

    /// <summary>Health behaviours we've already hooked, so re-joins don't add duplicate handlers.</summary>
    private readonly ConditionalWeakTable<EntityBehaviorHealth, object> hookedHealth = new();

    private TimeFreezer? freezer;
    private bool paused;
    private long wantPauseSinceMs = -1;

    public ServerPauseController(ICoreServerAPI sapi, IServerNetworkChannel channel, PauseTogetherConfig config, ILogger logger)
    {
        this.sapi = sapi;
        this.channel = channel;
        this.config = config;
        this.logger = logger;
    }

    public bool IsPaused => paused;

    public void Start()
    {
        channel.SetMessageHandler<MenuStatePacket>(OnMenuStatePacket);

        sapi.Event.SaveGameLoaded += OnSaveGameLoaded;
        sapi.Event.PlayerNowPlaying += OnPlayerNowPlaying;
        sapi.Event.PlayerDisconnect += OnPlayerDisconnect;
        sapi.Event.GameWorldSave += OnGameWorldSave;
        sapi.Event.ServerRunPhase(EnumServerRunPhase.Shutdown, OnShutdown);
        sapi.Event.RegisterGameTickListener(OnTick, TickIntervalMs);
    }

    public void ApplyConfig(PauseTogetherConfig newConfig)
    {
        config = newConfig;
        var settings = new ClientSettingsPacket { MenuDialogCodes = config.MenuDialogCodes };
        foreach (var player in ModdedPlayers())
        {
            channel.SendPacket(settings, player);
        }
    }

    private void OnSaveGameLoaded()
    {
        freezer = new TimeFreezer(sapi.World.Calendar);
        // A crash while paused could have saved our modifier into the world. Never leave it behind.
        freezer.Release();
    }

    private void OnPlayerNowPlaying(IServerPlayer player)
    {
        HookDamage(player);
    }

    private void OnPlayerDisconnect(IServerPlayer player)
    {
        menuStates.Remove(player.PlayerUID);
    }

    private void OnMenuStatePacket(IServerPlayer fromPlayer, MenuStatePacket packet)
    {
        bool isNew = !menuStates.ContainsKey(fromPlayer.PlayerUID);
        menuStates[fromPlayer.PlayerUID] = packet.InMenu;

        if (isNew)
        {
            // First packet from this client: it has the mod, so tell it what counts as a menu
            // and whether time is paused right now.
            channel.SendPacket(new ClientSettingsPacket { MenuDialogCodes = config.MenuDialogCodes }, fromPlayer);
            channel.SendPacket(new PauseStatePacket { Paused = paused }, fromPlayer);
            HookDamage(fromPlayer);
        }
    }

    private void OnGameWorldSave()
    {
        // Time speed modifiers are saved with the world. Take ours out so the save never contains it;
        // the next tick puts it back if time should still be paused.
        freezer?.Release();
    }

    private void OnShutdown()
    {
        freezer?.Release();
    }

    private void OnTick(float dt)
    {
        if (freezer == null) return;

        bool want = ShouldPause(out _, out _);
        long now = sapi.World.ElapsedMilliseconds;

        if (want && !paused)
        {
            if (wantPauseSinceMs < 0) wantPauseSinceMs = now;
            if (now - wantPauseSinceMs >= config.PauseDelaySeconds * 1000f)
            {
                SetPaused(true);
            }
        }
        else if (!want)
        {
            wantPauseSinceMs = -1;
            if (paused) SetPaused(false);
        }

        // Keep the clock held at zero, even after a save or if an admin changes /time speed.
        if (paused) freezer.Hold();
    }

    private void SetPaused(bool value)
    {
        paused = value;
        wantPauseSinceMs = -1;

        if (value) freezer!.Hold();
        else freezer!.Release();

        var packet = new PauseStatePacket { Paused = value };
        foreach (var player in ModdedPlayers())
        {
            channel.SendPacket(packet, player);
        }

        logger.Notification(value ? "Pausing game calendar: players are in menus." : "Resuming game calendar.");
        if (config.AnnounceInChat)
        {
            sapi.BroadcastMessageToAllGroups(Lang.Get(value ? "pausetogether:chat-paused" : "pausetogether:chat-resumed"), EnumChatType.Notification);
        }
    }

    /// <summary>Decides whether time should be paused right now, per the config.</summary>
    public bool ShouldPause(out int counted, out int inMenu)
    {
        counted = 0;
        inMenu = 0;
        if (!config.Enabled) return false;

        foreach (var player in PlayingPlayers())
        {
            bool hasMod = menuStates.TryGetValue(player.PlayerUID, out bool playerInMenu);
            if (!hasMod && config.IgnorePlayersWithoutMod) continue;

            counted++;
            if (hasMod && playerInMenu) inMenu++;
        }

        return counted > 0 && inMenu > 0 && inMenu * 100 >= config.PauseThresholdPercent * counted;
    }

    private IEnumerable<IServerPlayer> PlayingPlayers()
    {
        return sapi.World.AllOnlinePlayers
            .OfType<IServerPlayer>()
            .Where(p => p.ConnectionState == EnumClientState.Playing);
    }

    private IEnumerable<IServerPlayer> ModdedPlayers()
    {
        return PlayingPlayers().Where(p => menuStates.ContainsKey(p.PlayerUID));
    }

    private void HookDamage(IServerPlayer player)
    {
        var health = player.Entity?.GetBehavior<EntityBehaviorHealth>();
        if (health == null || hookedHealth.TryGetValue(health, out _)) return;

        hookedHealth.Add(health, new object());
        health.onDamaged += (damage, source) => paused && config.PreventDamageWhilePaused ? 0f : damage;
    }

    /// <summary>Text for the /pausetogether status command.</summary>
    public string DescribeStatus()
    {
        var sb = new StringBuilder();
        bool want = ShouldPause(out int counted, out int inMenu);

        sb.AppendLine(Lang.Get(paused ? "pausetogether:status-paused" : "pausetogether:status-running"));
        if (!config.Enabled) sb.AppendLine(Lang.Get("pausetogether:status-disabled"));
        sb.AppendLine(Lang.Get("pausetogether:status-counts", inMenu, counted, config.PauseThresholdPercent));

        foreach (var player in PlayingPlayers())
        {
            string state = menuStates.TryGetValue(player.PlayerUID, out bool m)
                ? Lang.Get(m ? "pausetogether:status-player-menu" : "pausetogether:status-player-playing")
                : Lang.Get(config.IgnorePlayersWithoutMod ? "pausetogether:status-player-nomod-ignored" : "pausetogether:status-player-nomod");
            sb.AppendLine($"  {player.PlayerName}: {state}");
        }

        if (want && !paused) sb.AppendLine(Lang.Get("pausetogether:status-pending"));
        return sb.ToString().TrimEnd();
    }
}
