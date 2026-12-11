using System;

namespace AwA.Arc.Special.Ai;

/// <summary>Stage of the <see cref="SketchToImage"/> painting progression.</summary>
public enum SketchToImageStatus
{
    /// <summary>Blank paper: nothing has started (a queued request).</summary>
    Idle,

    /// <summary>Pencil strokes sketch the scene, a pen tip travelling between them.</summary>
    Sketching,

    /// <summary>A round brush blocks in flat colors region by region, back to front, over the dimmed sketch.</summary>
    Blocking,

    /// <summary>Soft detail passes, film grain and warm light refine the picture.</summary>
    Refining,

    /// <summary>The finished picture.</summary>
    Done,
}

/// <summary>The color of the pencil lines, pen tip, stage icon and progress line of a <see cref="SketchToImage"/>.</summary>
public enum SketchToImageTone
{
    /// <summary>The accent color.</summary>
    Accent,

    /// <summary>The foreground color.</summary>
    Neutral,
}

/// <summary>Arguments of <see cref="SketchToImage.StageChanged"/>: the stage now on screen.</summary>
public sealed class SketchToImageStageChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public SketchToImageStageChangedEventArgs(SketchToImageStatus stage, SketchToImageStatus previous)
    {
        Stage = stage;
        Previous = previous;
    }

    /// <summary>The stage now on screen.</summary>
    public SketchToImageStatus Stage { get; }

    /// <summary>The stage previously on screen.</summary>
    public SketchToImageStatus Previous { get; }
}

/// <summary>What a <see cref="SketchToImagePlayer"/> is doing.</summary>
internal enum SketchToImagePhase
{
    /// <summary>Nothing moves: holding a stage, the photo, or blank paper.</summary>
    Rest,

    /// <summary>The timeline advances toward the target at the pace of one pass per duration.</summary>
    Play,

    /// <summary>The uncontrolled loop holds the finished photo before it starts again.</summary>
    Hold,

    /// <summary>The canvas fades to blank paper (520 ms), resets while invisible and plays to the target again.</summary>
    FadeToPaper,

    /// <summary>Reduced motion: the old end state fades out (160 ms).</summary>
    ReducedOut,

    /// <summary>Reduced motion: the new end state fades in (160 ms).</summary>
    ReducedIn,
}

/// <summary>The opacities of the canvas layers at one point of the timeline.</summary>
internal readonly record struct SketchToImageLayers(
    double Lines,
    double SoftPass,
    double DetailPass,
    double Grain,
    double Light,
    double Photo,
    double ScanSweep);
