using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace PauseTogether;

/// <summary>
/// Watches for the pause menu (or other configured dialogs) and tells the server when the player
/// enters or leaves it. Does nothing if the server doesn't run Pause Together.
/// </summary>
public class ClientMenuWatcher
{
    private const int CheckIntervalMs = 200;

    private readonly ICoreClientAPI capi;
    private readonly IClientNetworkChannel channel;

    private HashSet<string> menuCodes = new(StringComparer.OrdinalIgnoreCase) { "escapemenudialog" };
    private bool helloSent;
    private bool lastInMenu;
    private TimeFreezer? freezer;

    public ClientMenuWatcher(ICoreClientAPI capi, IClientNetworkChannel channel)
    {
        this.capi = capi;
        this.channel = channel;
    }

    public void Start()
    {
        channel.SetMessageHandler<ClientSettingsPacket>(OnSettings);
        channel.SetMessageHandler<PauseStatePacket>(OnPauseState);

        capi.Event.LevelFinalize += OnLevelFinalize;
        capi.Event.RegisterGameTickListener(OnTick, CheckIntervalMs);
    }

    private void OnLevelFinalize()
    {
        freezer = new TimeFreezer(capi.World.Calendar);
        TrySendHello();
    }

    private void TrySendHello()
    {
        if (helloSent || !channel.Connected) return;

        lastInMenu = IsInMenu();
        channel.SendPacket(new MenuStatePacket { InMenu = lastInMenu });
        helloSent = true;
    }

    private void OnTick(float dt)
    {
        if (!helloSent)
        {
            if (freezer != null) TrySendHello();
            return;
        }

        bool inMenu = IsInMenu();
        if (inMenu == lastInMenu) return;

        lastInMenu = inMenu;
        channel.SendPacket(new MenuStatePacket { InMenu = inMenu });
    }

    private bool IsInMenu()
    {
        foreach (var gui in capi.OpenedGuis)
        {
            if (gui is GuiDialog dialog && dialog.IsOpened() && dialog.ToggleKeyCombinationCode != null && menuCodes.Contains(dialog.ToggleKeyCombinationCode))
            {
                return true;
            }
        }
        return false;
    }

    private void OnSettings(ClientSettingsPacket packet)
    {
        menuCodes = new HashSet<string>(packet.MenuDialogCodes ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
    }

    private void OnPauseState(PauseStatePacket packet)
    {
        // The server's calendar packets carry the real state; this just makes the sky and clock
        // stop (or start) immediately instead of waiting for the next periodic calendar update.
        if (freezer == null) return;
        if (packet.Paused && packet.TimeStopped) freezer.Hold();
        else freezer.Release();
    }
}
