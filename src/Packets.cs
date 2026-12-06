using ProtoBuf;

namespace PauseTogether;

/// <summary>Client → server: the player's menu state. Also sent once on join to announce the mod is installed.</summary>
[ProtoContract]
public class MenuStatePacket
{
    [ProtoMember(1)]
    public bool InMenu { get; set; }
}

/// <summary>Server → client: which dialogs count as "in a menu".</summary>
[ProtoContract]
public class ClientSettingsPacket
{
    [ProtoMember(1)]
    public string[]? MenuDialogCodes { get; set; }
}

/// <summary>Server → client: whether the mod's pause is active, and whether it stops time.</summary>
[ProtoContract]
public class PauseStatePacket
{
    [ProtoMember(1)]
    public bool Paused { get; set; }

    /// <summary>True if this pause stops the clock (PauseTime). Added in 1.1.0.</summary>
    [ProtoMember(2)]
    public bool TimeStopped { get; set; }
}
