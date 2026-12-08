using System;

namespace AwA.Arc.Special;

/// <summary>What turned a <see cref="HoloCard"/> over, and so which way it spun.</summary>
public enum HoloCardFlipSide
{
    /// <summary>A click or tap on the right half: the card spins a further half turn to the right (+180°).</summary>
    Right,

    /// <summary>A click or tap on the left half: the card spins half a turn back to the left (−180°).</summary>
    Left,

    /// <summary>Enter or Space: the card spins to the right (+180°).</summary>
    Keyboard,

    /// <summary><see cref="HoloCard.Flip(HoloCardFlipSide)"/> or a controlled <see cref="HoloCard.IsFlipped"/> update.</summary>
    Programmatic,
}

/// <summary>Event arguments raised when a <see cref="HoloCard"/> flips.</summary>
public sealed class HoloCardFlippedEventArgs : EventArgs
{
    /// <summary>Creates the arguments for a turn to <paramref name="isFlipped"/> caused by <paramref name="side"/>.</summary>
    public HoloCardFlippedEventArgs(bool isFlipped, HoloCardFlipSide side)
    {
        IsFlipped = isFlipped;
        Side = side;
    }

    /// <summary>Whether the back now faces the viewer.</summary>
    public bool IsFlipped { get; }

    /// <summary>What turned the card over: a click on the left or right half, the keyboard, or code.</summary>
    public HoloCardFlipSide Side { get; }
}
