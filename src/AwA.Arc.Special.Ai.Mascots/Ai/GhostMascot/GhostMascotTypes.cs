using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// What the assistant behind a <see cref="GhostMascot"/> is doing; each status has its own pose, face and marks.
/// </summary>
public enum GhostMascotStatus
{
    /// <summary>Ready: the ghost floats, blinks now and then and glances around.</summary>
    Idle = 0,

    /// <summary>Listening (a microphone is open): it comes forward with wide eyes and a small head tilt.</summary>
    Listening = 1,

    /// <summary>Thinking (waiting for the first token): it drifts up, turns translucent and looks up at a swirl that curls in and out.</summary>
    Thinking = 2,

    /// <summary>Writing (streaming): it leans toward a line it writes with a tiny pen, eyes on the tip.</summary>
    Writing = 3,

    /// <summary>Done: it lifts with happy eyes, a small smile and a sparkle.</summary>
    Done = 4,

    /// <summary>Failed: it wobbles once, sinks and droops its eyes.</summary>
    Error = 5,

    /// <summary>Sleeping (standby): settles gently with peacefully closed eyes and slow floating Z marks.</summary>
    Sleeping = 6,
}

/// <summary>
/// The theme color a <see cref="GhostMascot"/>'s sheet takes when no <see cref="GhostMascot.SheetColor"/> is set.
/// Preserves legacy <see cref="Neutral"/> and <see cref="Muted"/> values alongside official <see cref="Accent"/>,
/// <see cref="Sheet"/>, and <see cref="Ink"/> treatments.
/// </summary>
public enum GhostMascotTone
{
    /// <summary>Foreground ink sheet with background-colored eyes (legacy alias of <see cref="Ink"/>).</summary>
    Neutral = 0,

    /// <summary>The accent color with accent-foreground eyes (default).</summary>
    Accent = 1,

    /// <summary>Soft muted surface sheet with a hairline edge and foreground eyes (marks keep the accent).</summary>
    Muted = 2,

    /// <summary>The classic pale ghost: a raised surface with a hairline edge and foreground eyes; the marks keep the accent.</summary>
    Sheet = 3,

    /// <summary>The foreground ink with background-colored eyes.</summary>
    Ink = 4,
}

/// <summary>Arguments of <see cref="GhostMascot.StatusChanged"/>: the status the self-playing ghost moved to.</summary>
public sealed class GhostMascotStatusChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments for <paramref name="status"/>.</summary>
    public GhostMascotStatusChangedEventArgs(GhostMascotStatus status)
    {
        Status = status;
    }

    /// <summary>The status the ghost shows now.</summary>
    public GhostMascotStatus Status { get; }
}
