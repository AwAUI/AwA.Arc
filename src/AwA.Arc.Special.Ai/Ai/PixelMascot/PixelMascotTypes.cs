using System;

namespace AwA.Arc.Special.Ai;

/// <summary>What the assistant behind a <see cref="PixelMascot"/> is doing.</summary>
public enum PixelMascotStatus
{
    /// <summary>Waiting: the robot bobs, blinks and glances now and then.</summary>
    Idle = 0,

    /// <summary>Working on an answer: a thought bubble cycles three dots while the eyes look up at it.</summary>
    Thinking = 1,

    /// <summary>Writing the answer: a keyboard steps in, the hands type and a bar on the chest fills stroke by stroke.</summary>
    Writing = 2,

    /// <summary>Backward-compatible alias for <see cref="Writing"/>.</summary>
    Typing = Writing,

    /// <summary>Finished: the robot jumps with its arms up, happy eyes and a sparkle.</summary>
    Done = 3,

    /// <summary>Something failed: crossed eyes on a tinted screen and one shake.</summary>
    Error = 4,
}

/// <summary>The eye shapes of <see cref="PixelMascot"/>.</summary>
public enum PixelMascotEyes
{
    /// <summary>Two 2 × 2 eyes.</summary>
    Open,

    /// <summary>Happy carets (done).</summary>
    Happy,

    /// <summary>Crossed 3 × 3 eyes in the danger color (error).</summary>
    Crossed,
}

/// <summary>Arguments raised when <see cref="PixelMascot.ShownStatus"/> or <see cref="PixelMascotLoop.Status"/> changes.</summary>
public sealed class PixelMascotStatusChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public PixelMascotStatusChangedEventArgs(PixelMascotStatus oldStatus, PixelMascotStatus newStatus)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    /// <summary>The status the mascot showed before.</summary>
    public PixelMascotStatus OldStatus { get; }

    /// <summary>The status the mascot shows now.</summary>
    public PixelMascotStatus NewStatus { get; }
}
