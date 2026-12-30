namespace CRUNE.Core.Input;

internal static class RapidClickTiming
{
    internal const double LegacyTimerTickMs = 15.625;

    internal static double EffectiveDelayMs(int storedDelayMs, InputWaitTimerMode mode)
    {
        var clamped = Math.Clamp(storedDelayMs, 1, 250);
        if (mode != InputWaitTimerMode.HighResolution)
            return clamped;

        var legacyTicks = Math.Ceiling(clamped / LegacyTimerTickMs);
        return legacyTicks * LegacyTimerTickMs;
    }
}
