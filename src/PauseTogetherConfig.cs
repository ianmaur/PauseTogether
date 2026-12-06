namespace PauseTogether;

/// <summary>
/// Server-side settings, stored in ModConfig/pausetogether.json.
/// </summary>
public class PauseTogetherConfig
{
    public const string FileName = "pausetogether.json";

    /// <summary>Turns the mod's time pausing on or off without uninstalling it.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Percentage of counted players who must be in a menu before time pauses.
    /// 100 means everyone. Lower values allow a majority vote, e.g. 50.
    /// </summary>
    public int PauseThresholdPercent { get; set; } = 100;

    /// <summary>
    /// If false (default), players who don't have the mod installed count as "playing",
    /// so time never pauses while they're online. If true, they are left out of the count.
    /// </summary>
    public bool IgnorePlayersWithoutMod { get; set; } = false;

    /// <summary>
    /// Dialog toggle codes that count as being "in a menu". "escapemenudialog" is the Esc/pause menu.
    /// Add e.g. "worldmapdialog" to also pause while the map is open.
    /// </summary>
    public string[] MenuDialogCodes { get; set; } = { "escapemenudialog" };

    /// <summary>Seconds everyone must stay in a menu before time pauses. Avoids flicker when tapping Esc.</summary>
    public float PauseDelaySeconds { get; set; } = 1.0f;

    /// <summary>Post a chat message when time pauses and resumes.</summary>
    public bool AnnounceInChat { get; set; } = true;

    /// <summary>
    /// While time is paused, players take no damage. Creatures still move while time is paused,
    /// so this keeps someone who stepped away in the menu safe.
    /// </summary>
    public bool PreventDamageWhilePaused { get; set; } = true;

    public void Sanitize()
    {
        if (PauseThresholdPercent < 1) PauseThresholdPercent = 1;
        if (PauseThresholdPercent > 100) PauseThresholdPercent = 100;
        if (PauseDelaySeconds < 0) PauseDelaySeconds = 0;
        MenuDialogCodes ??= new[] { "escapemenudialog" };
    }
}
