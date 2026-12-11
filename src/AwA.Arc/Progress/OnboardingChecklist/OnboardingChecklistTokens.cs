namespace AwA.Arc;

/// <summary>
/// Visual, sizing, and motion constants for <see cref="OnboardingChecklist"/> (1:1 port of
/// <c>TKCode.Arc/Progress/OnboardingChecklist/OnboardingChecklistToken.cs</c> and Arc timings).
/// </summary>
internal static class OnboardingChecklistTokens
{
    /// <summary>How long a checked step stays in place (struck through) before folding into the completed row.</summary>
    public const int DefaultSettleDelayMs = 720;

    /// <summary>At this width and below, the hide button shows only the chevron while preserving its accessible name.</summary>
    public const float NarrowWidthPx = 380f;

    /// <summary>Outer diameter of the header progress ring in DIPs.</summary>
    public const float RingSize = 40f;

    /// <summary>Stroke thickness of the header progress ring track and progress arc.</summary>
    public const float RingStrokeWidth = 3.2f;

    /// <summary>Delay before drawing the completion checkmark inside the ring once 100% is reached (seconds).</summary>
    public const float RingTickDelaySeconds = 0.12f;

    /// <summary>Duration of the ring completion checkmark stroke-draw animation (seconds).</summary>
    public const float RingTickDurationSeconds = 0.28f;

    /// <summary>Spring angular frequency for the progress ring sweep (smooth spring).</summary>
    public const float RingSpringOmega = 14.0f;

    /// <summary>Spring damping ratio for the progress ring sweep (critically damped).</summary>
    public const float RingSpringZeta = 0.92f;

    /// <summary>Spring angular frequency for the rolling digit counter (snappy spring).</summary>
    public const float RollSpringOmega = 22.0f;

    /// <summary>Spring damping ratio for the rolling digit counter.</summary>
    public const float RollSpringZeta = 0.90f;

    /// <summary>Duration of the horizontal strikethrough draw across a newly checked step title (seconds).</summary>
    public const float StrikeDurationSeconds = 0.24f;
}
