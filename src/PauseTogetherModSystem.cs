using System;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Client;

namespace PauseTogether;

/// <summary>
/// Pause Together: stops game time on a multiplayer server while everyone online is in the pause menu.
/// </summary>
public class PauseTogetherModSystem : ModSystem
{
    public const string ChannelName = "pausetogether";

    private ServerPauseController? server;
    private ClientMenuWatcher? client;

    public override bool ShouldLoad(EnumAppSide forSide) => true;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var channel = api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<MenuStatePacket>()
            .RegisterMessageType<ClientSettingsPacket>()
            .RegisterMessageType<PauseStatePacket>();

        server = new ServerPauseController(api, channel, LoadConfig(api), Mod.Logger);
        server.Start();
        RegisterCommands(api);
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        var channel = api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<MenuStatePacket>()
            .RegisterMessageType<ClientSettingsPacket>()
            .RegisterMessageType<PauseStatePacket>();

        client = new ClientMenuWatcher(api, channel);
        client.Start();
    }

    private PauseTogetherConfig LoadConfig(ICoreServerAPI api)
    {
        PauseTogetherConfig? config = null;
        try
        {
            config = api.LoadModConfig<PauseTogetherConfig>(PauseTogetherConfig.FileName);
        }
        catch (Exception e)
        {
            Mod.Logger.Error("Could not read {0}, using defaults: {1}", PauseTogetherConfig.FileName, e.Message);
        }

        config ??= new PauseTogetherConfig();
        config.Sanitize();
        // Write it back so new settings from updates appear in the file.
        api.StoreModConfig(config, PauseTogetherConfig.FileName);
        return config;
    }

    private void RegisterCommands(ICoreServerAPI api)
    {
        api.ChatCommands.Create("pausetogether")
            .WithAlias("ptog")
            .WithDescription(Lang.Get("pausetogether:cmd-desc"))
            .RequiresPrivilege(Privilege.chat)
            .HandleWith(_ => TextCommandResult.Success(server!.DescribeStatus()))
            .BeginSubCommand("status")
                .WithDescription(Lang.Get("pausetogether:cmd-status-desc"))
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(_ => TextCommandResult.Success(server!.DescribeStatus()))
            .EndSubCommand()
            .BeginSubCommand("enable")
                .WithDescription(Lang.Get("pausetogether:cmd-enable-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(_ => SetEnabled(api, true))
            .EndSubCommand()
            .BeginSubCommand("disable")
                .WithDescription(Lang.Get("pausetogether:cmd-disable-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(_ => SetEnabled(api, false))
            .EndSubCommand()
            .BeginSubCommand("time")
                .WithDescription(Lang.Get("pausetogether:cmd-time-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .WithArgs(api.ChatCommands.Parsers.Bool("on/off"))
                .HandleWith(args => SetEffect(api, c => c.PauseTime = (bool)args[0], "pausetogether:cmd-time-set", (bool)args[0]))
            .EndSubCommand()
            .BeginSubCommand("creatures")
                .WithDescription(Lang.Get("pausetogether:cmd-creatures-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .WithArgs(api.ChatCommands.Parsers.Bool("on/off"))
                .HandleWith(args => SetEffect(api, c => c.FreezeCreatures = (bool)args[0], "pausetogether:cmd-creatures-set", (bool)args[0]))
            .EndSubCommand()
            .BeginSubCommand("damage")
                .WithDescription(Lang.Get("pausetogether:cmd-damage-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .WithArgs(api.ChatCommands.Parsers.Bool("on/off"))
                .HandleWith(args => SetEffect(api, c => c.PreventDamageWhilePaused = (bool)args[0], "pausetogether:cmd-damage-set", (bool)args[0]))
            .EndSubCommand()
            .BeginSubCommand("reload")
                .WithDescription(Lang.Get("pausetogether:cmd-reload-desc"))
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(_ =>
                {
                    server!.ApplyConfig(LoadConfig(api));
                    return TextCommandResult.Success(Lang.Get("pausetogether:cmd-reloaded"));
                })
            .EndSubCommand();
    }

    private TextCommandResult SetEnabled(ICoreServerAPI api, bool enabled)
    {
        var config = LoadConfig(api);
        config.Enabled = enabled;
        api.StoreModConfig(config, PauseTogetherConfig.FileName);
        server!.ApplyConfig(config);
        return TextCommandResult.Success(Lang.Get(enabled ? "pausetogether:cmd-enabled" : "pausetogether:cmd-disabled"));
    }

    /// <summary>Changes one setting, saves it to the config file and applies it immediately.</summary>
    private TextCommandResult SetEffect(ICoreServerAPI api, Action<PauseTogetherConfig> change, string messageKey, bool value)
    {
        var config = LoadConfig(api);
        change(config);
        api.StoreModConfig(config, PauseTogetherConfig.FileName);
        server!.ApplyConfig(config);
        return TextCommandResult.Success(Lang.Get(messageKey, Lang.Get(value ? "pausetogether:on" : "pausetogether:off")));
    }
}
