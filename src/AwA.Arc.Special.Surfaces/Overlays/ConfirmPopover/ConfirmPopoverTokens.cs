using System;

namespace AwA.Arc.Special;

/// <summary>Placement side of a <see cref="ConfirmPopover"/> relative to its trigger.</summary>
public enum ConfirmPopoverPlacement
{
    Bottom,
    Top,
    Left,
    Right,
}

/// <summary>Alignment of a <see cref="ConfirmPopover"/> along its trigger edge.</summary>
public enum ConfirmPopoverAlignment
{
    Start,
    Center,
    End,
}

/// <summary>Initial button focused when a <see cref="ConfirmPopover"/> opens.</summary>
public enum ConfirmPopoverFocus
{
    /// <summary>The cancel button (default): a stray Enter keeps the item.</summary>
    Cancel,

    /// <summary>The confirm button, for actions that are easy to take back.</summary>
    Confirm,
}

/// <summary>Semantic tone of a <see cref="ConfirmPopover"/>.</summary>
public enum ConfirmPopoverTone
{
    /// <summary>Destructive action using Arc Danger color tokens.</summary>
    Destructive,

    /// <summary>Non-destructive affirmative action using Arc Accent / Primary tokens.</summary>
    Accent,

    /// <summary>Cautionary action using Arc Warning tokens.</summary>
    Warning,

    /// <summary>Neutral confirmation using muted surface &amp; foreground tokens.</summary>
    Neutral,
}

/// <summary>How a <see cref="ConfirmPopover"/> was dismissed without confirming. Mirrors <c>TKCode.Arc.Primitives.DismissReason</c>.</summary>
public enum ConfirmPopoverDismissReason
{
    /// <summary>Dismissed via the Cancel button, trigger toggle, or <see cref="ConfirmPopover.Close"/>.</summary>
    Programmatic,

    /// <summary>Dismissed by pressing Escape.</summary>
    Escape,

    /// <summary>Dismissed by pressing or focusing outside the popover and its trigger.</summary>
    PressOutside,
}

/// <summary>Event arguments raised when a <see cref="ConfirmPopover"/> closes without confirming.</summary>
public sealed class ConfirmPopoverCancelledEventArgs : EventArgs
{
    public ConfirmPopoverCancelledEventArgs(ConfirmPopoverDismissReason reason)
    {
        Reason = reason;
    }

    /// <summary>How the question was dismissed: Cancel button (<see cref="ConfirmPopoverDismissReason.Programmatic"/>), Escape, or a press outside.</summary>
    public ConfirmPopoverDismissReason Reason { get; }
}

/// <summary>
/// Geometry and design token constants for <see cref="ConfirmPopover"/>, faithfully matching
/// <c>TKCode.Arc.ConfirmPopoverToken</c>, <c>PopoverSurfaceToken</c>, and <c>PopoverToken</c>.
/// </summary>
internal static class ConfirmPopoverTokens
{
    /// <summary>Inner panel width inside the popover surface (272 px), matching <c>ConfirmPopoverToken.PanelWidth</c>.</summary>
    public const float PanelWidth = 272f;

    /// <summary>Circular mark diameter beside the question (32 px), matching <c>ConfirmPopoverToken.MarkSize</c>.</summary>
    public const float MarkSize = 32f;

    /// <summary>Glyph size inside the circular mark (16 px), matching <c>ConfirmPopoverToken.MarkGlyphSize</c>.</summary>
    public const float MarkGlyphSize = 16f;

    /// <summary>Space between the mark and the text column (12 px), matching <c>ConfirmPopoverToken.TextMargin</c>.</summary>
    public const float TextMarginLeft = 12f;

    /// <summary>Vertical gap between Title and Message (2 px), matching <c>ConfirmPopoverToken.TextSpacing</c>.</summary>
    public const float TextSpacing = 2f;

    /// <summary>Line height of the title and message (20 px), matching <c>ConfirmPopoverToken</c>.</summary>
    public const float TitleLineHeight = 20f;
    public const float MessageLineHeight = 20f;

    /// <summary>Margin above the action buttons (16 px) and gap between them (8 px).</summary>
    public const float ActionsMarginTop = 16f;
    public const float ActionsSpacing = 8f;

    /// <summary>Gap between trigger edge and popover surface/caret tip (6 px), matching <c>PopoverToken.SideOffset</c>.</summary>
    public const float DefaultSideOffset = 6f;

    /// <summary>Surface padding (16 px comfortable, 12 px compact), matching <c>PopoverSurfaceToken.PanelPadding</c>.</summary>
    public const float PanelPaddingComfortable = 16f;
    public const float PanelPaddingCompact = 12f;

    /// <summary>PopoverSurface min/max width bounds (192..352 px).</summary>
    public const float PanelMinWidth = 192f;
    public const float PanelMaxWidth = 352f;

    /// <summary>Directional pointer caret geometry.</summary>
    public const float ArrowWidth = 14f;
    public const float ArrowHeight = 7f;
    public const float ArrowFillet = 2.5f;
    public const float ArrowTipInset = 1.6f;

    /// <summary>
    /// Overscan bleed around the background <see cref="AwAUI.UI.DrawingSurface"/> so the floating drop shadow
    /// (dark mode: offsetY 22 + blur 55 ≈ 118 px reach) and directional caret stay inside the panel's
    /// <c>ContentInk</c> during opacity-layer entrance/exit fades and incremental damage tracking.
    /// </summary>
    public const float SurfaceBleedX = 104f;
    public const float SurfaceBleedTop = 84f;
    public const float SurfaceBleedBottom = 128f;

    /// <summary>Viewport collision padding (8 px).</summary>
    public const float ViewportPadding = 8f;

    /// <summary>Popover entrance/exit motion parameters matching <c>OverlayAnchoredPresence</c> (<c>OverlayAnchoredMotion.Popover</c>).</summary>
    public const double EnterTravelPx = 5.0;
    public const double EnterScale = 0.97;
    public const double ExitTravelPx = 2.5;
    public const double ExitScale = 0.98;

    public const double EnterPoseDurationMs = 580.0;
    public const double EnterFadeDurationMs = 160.0;
    public const double ReducedFadeDurationMs = 120.0;
    public const double ExitDurationMs = 160.0;
    public const double BusyFadeDurationMs = 160.0;
    public const double SpinnerPeriodSec = 0.85;
}
