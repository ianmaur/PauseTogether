using System;
using Vintagestory.API.Common;

namespace PauseTogether;

/// <summary>
/// Stops the game calendar without touching anyone else's time settings.
///
/// The calendar's speed is the sum of all named time speed modifiers (vanilla uses "baseline" = 60,
/// and "/time stop" sets baseline to 0). This class adds one modifier of its own whose value cancels
/// out the rest, so the total is exactly 0, and removes it again to resume. An admin's /time stop or
/// /time speed keeps working, because baseline is never changed.
/// </summary>
public class TimeFreezer
{
    public const string ModifierName = "pausetogether";

    private readonly IGameCalendar calendar;
    private float ownValue;
    private bool applied;

    public TimeFreezer(IGameCalendar calendar)
    {
        this.calendar = calendar;
    }

    public bool IsApplied => applied;

    /// <summary>Keeps total time speed at 0. Safe to call every tick; recalculates if other modifiers change.</summary>
    public void Hold()
    {
        float total = calendar.SpeedOfTime;
        if (applied && Math.Abs(total) < 1e-4f) return;

        // total currently includes our own value (0 if not applied), so subtracting it cancels the others.
        ownValue -= total;
        calendar.SetTimeSpeedModifier(ModifierName, ownValue);
        applied = true;

        // Float sums can leave a tiny remainder; correct it once more.
        float residual = calendar.SpeedOfTime;
        if (Math.Abs(residual) >= 1e-4f)
        {
            ownValue -= residual;
            calendar.SetTimeSpeedModifier(ModifierName, ownValue);
        }
    }

    /// <summary>Removes our modifier, letting time run at whatever speed the other modifiers set.</summary>
    public void Release()
    {
        calendar.RemoveTimeSpeedModifier(ModifierName);
        ownValue = 0;
        applied = false;
    }
}
