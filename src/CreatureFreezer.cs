using Vintagestory.API.Datastructures;

namespace PauseTogether;

/// <summary>
/// Freezes creature AI through the game's own "runAiTasks" world setting. When it is false, every
/// creature cancels its current AI task (chasing, attacking, wandering, fleeing) and starts no new ones.
/// Physics still applies, so something mid-jump will still land.
///
/// The setting is saved with the world, so it is put back before every save (see Release) and is never
/// changed if an admin had already turned creature AI off themselves.
/// </summary>
public class CreatureFreezer
{
    public const string SettingKey = "runAiTasks";

    private readonly ITreeAttribute worldConfig;
    private bool applied;
    private bool hadSetting;
    private bool previousValue;

    public CreatureFreezer(ITreeAttribute worldConfig)
    {
        this.worldConfig = worldConfig;
    }

    public bool IsApplied => applied;

    /// <summary>Turns creature AI off, unless it is already off for some other reason.</summary>
    public void Hold()
    {
        if (applied) return;

        hadSetting = worldConfig.HasAttribute(SettingKey);
        previousValue = worldConfig.GetAsBool(SettingKey, true);

        // An admin (or another mod) has already frozen creatures: leave it entirely to them.
        if (!previousValue) return;

        worldConfig.SetBool(SettingKey, false);
        applied = true;
    }

    /// <summary>Restores creature AI to exactly how it was before Hold.</summary>
    public void Release()
    {
        if (!applied) return;

        if (hadSetting) worldConfig.SetBool(SettingKey, previousValue);
        else worldConfig.RemoveAttribute(SettingKey);

        applied = false;
    }
}
