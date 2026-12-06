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
/// Tracks which players are sitting in a menu and pauses the world when enough of them are.
/// What "paused" means is set per server: stop time (PauseTime), freeze creatures (FreezeCreatures), or both.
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

    private TimeFreezer? time;
    private CreatureFreezer? creatures;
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

        // The next tick applies the new effects; make sure clients know whether time is stopped.
        if (paused)
        {
            ApplyEffects();
            BroadcastPauseState();
        }
    }

    private void OnSaveGameLoaded()
    {
        time = new TimeFreezer(sapi.World.Calendar);
        creatures = new CreatureFreezer(sapi.World.Config);

        // A crash while paused could have saved our time modifier into the world. Never leave it behind.
        time.Release();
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
            // and whether the world is paused right now.
            channel.SendPacket(new ClientSettingsPacket { MenuDialogCodes = config.MenuDialogCodes }, fromPlayer);
            channel.SendPacket(CurrentPauseState(), fromPlayer);
            HookDamage(fromPlayer);
        }
    }

    private void OnGameWorldSave()
    {
        // Both the time modifier and the creature AI setting are saved with the world. Take them out so a
        // save never contains them; the next tick puts them back if the world should still be paused.
        ReleaseEffects();
    }

    private void OnShutdown()
    {
        ReleaseEffects();
    }

    private void OnTick(float dt)
    {
        if (time == null) return;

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

        // Keep the effects held: after a save, after /time speed, or if the config was reloaded.
        if (paused) ApplyEffects();
    }

    private void SetPaused(bool value)
    {
        paused = value;
        wantPauseSinceMs = -1;

        if (value) ApplyEffects();
        else ReleaseEffects();

        BroadcastPauseState();

        logger.Notification(value
            ? $"Pausing: players are in menus (time: {OnOff(config.PauseTime)}, creatures: {OnOff(config.FreezeCreatures)})."
            : "Resuming: a player is back in the game.");

        if (config.AnnounceInChat)
        {
            sapi.BroadcastMessageToAllGroups(Lang.Get(value ? PausedMessageKey() : "pausetogether:chat-resumed"), EnumChatType.Notification);
        }
    }

    /// <summary>Applies the configured effects, and lifts any that were switched off while paused.</summary>
    private void ApplyEffects()
    {
        if (config.PauseTime) time?.Hold();
        else time?.Release();

        if (config.FreezeCreatures) creatures?.Hold();
        else creatures?.Release();
    }

    private void ReleaseEffects()
    {
        time?.Release();
        creatures?.Release();
    }

    private PauseStatePacket CurrentPauseState() => new()
    {
        Paused = paused,
        TimeStopped = paused && config.PauseTime
    };

    private void BroadcastPauseState()
    {
        var packet = CurrentPauseState();
        foreach (var player in ModdedPlayers())
        {
            channel.SendPacket(packet, player);
        }
    }

    private string PausedMessageKey()
    {
        if (config.PauseTime && config.FreezeCreatures) return "pausetogether:chat-paused-both";
        return config.PauseTime ? "pausetogether:chat-paused-time" : "pausetogether:chat-paused-creatures";
    }

    private static string OnOff(bool value) => value ? "on" : "off";

    /// <summary>Decides whether the world should be paused right now, per the config.</summary>
    public bool ShouldPause(out int counted, out int inMenu)
    {
        counted = 0;
        inMenu = 0;
        if (!config.Enabled || !config.HasAnyEffect()) return false;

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
        else if (!config.HasAnyEffect()) sb.AppendLine(Lang.Get("pausetogether:status-noeffects"));

        sb.AppendLine(Lang.Get("pausetogether:status-effects",
            Lang.Get(config.PauseTime ? "pausetogether:on" : "pausetogether:off"),
            Lang.Get(config.FreezeCreatures ? "pausetogether:on" : "pausetogether:off"),
            Lang.Get(config.PreventDamageWhilePaused ? "pausetogether:on" : "pausetogether:off")));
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
