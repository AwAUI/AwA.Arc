using System;
using System.Collections.Concurrent;
using AwA.Arc.Motion;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>Orientation of a <see cref="ToolDock"/> bar.</summary>
public enum ToolDockOrientation : byte
{
    /// <summary>Horizontal bar with group trays and floating labels opening above the dock (official default).</summary>
    Horizontal = 0,

    /// <summary>Vertical bar with group trays and floating labels opening to the right of the dock.</summary>
    Vertical = 1,
}

/// <summary>
/// Exact design tokens, geometry metrics, spring presets, timing constants, and Lucide glyphs for <see cref="ToolDock"/>
/// matching <c>TKCode.Arc.ToolDockToken</c>, <c>ToolDock.cs</c>, <c>ToolDockItem.cs</c>, <c>ToolDock.Tray.cs</c>,
/// <c>ToolDock.Label.cs</c>, and <c>ToolDockParts.cs</c>.
/// </summary>
internal static class ToolDockMetrics
{
    // ---- Bar & slot geometry (ToolDockToken) --------------------------------------------------------------------
    public const double SlotSize = 40.0;
    public const double SlotSpacing = 4.0;
    public const double BarPadding = 6.0;
    public const double GlyphSize = 20.0;

    // ---- Tray geometry (ToolDockToken / ToolDockSurface) --------------------------------------------------------
    public const double MemberSize = 36.0;
    public const double TrayPadding = 6.0;
    public const double TraySpacing = 4.0;
    public const double TrayInset = 30.0;
    public const double FilletRadius = 8.0;
    public const double OutlineThickness = 0.5;
    public const double CornerShare = 0.45;
    public const double FilletShare = 0.30;
    public const double TrayContentFadeStart = 0.45;
    public const double TrayContentFadeSpan = 0.40;

    // ---- Floating label geometry (ToolDockToken / ToolDockLabel / ToolDockLabelText) ----------------------------
    public const double LabelHeight = 28.0;
    public const double LabelGap = 10.0;
    public const double LabelPaddingX = 10.0;
    public const float LabelFontSize = 12f;
    public const float LabelLetterSpacing = -0.16f;
    public const double ShortcutSize = 16.0;
    public const float ShortcutFontSize = 10f;
    public const double ShortcutSpacing = 8.0;
    public const double ShortcutPaddingX = 4.0;
    public const double ShortcutOpacity = 0.80;
    public const double LabelHiddenScale = 0.96;
    public const double LabelHiddenDrop = 4.0;
    public const double SwapBlur = 2.0;

    // ---- Badge geometry (ToolDockToken / ToolDockBadge) ---------------------------------------------------------
    public const double BadgeHeight = 16.0;
    public const double BadgePaddingX = 5.0;
    public const float BadgeFontSize = 11f;
    public const double BadgeMarginX = 21.0;
    public const double BadgeMarginY = 3.0;
    public const double BadgeRingThickness = 2.0;

    // ---- Group corner mark (ToolDockToken) ----------------------------------------------------------------------
    public const double MarkSize = 5.0;
    public const double MarkMarginX = 28.0;
    public const double MarkMarginY = 28.0;
    public const double MarkOpacity = 0.55;

    // ---- Radii (RadiusStepN from ToolDockTheme.axaml) -----------------------------------------------------------
    public const double BarCornerRadius = 20.0;
    public const double TrayCornerRadius = 16.0;
    public const double SlotCornerRadius = 14.0;
    public const double MemberCornerRadius = 12.0;
    public const double LabelCornerRadius = 10.0;
    public const double ShortcutCornerRadius = 5.0;
    public const double SlotFocusRingRadius = 18.0;
    public const double MemberFocusRingRadius = 16.0;

    // ---- Interaction & motion constants -------------------------------------------------------------------------
    public const double DragThreshold = 3.0;
    public const double PressScale = 0.92;
    public const double LiftScale = 1.12;
    public const double MemberPressScale = 0.94;
    public const double GlyphSwapScale = 0.80;

    public const double PressDurationSeconds = 0.090;
    public const double ColorTransitionSeconds = 0.160;
    public const double ReducedColorTransitionSeconds = 0.120;
    public const double GlyphOutSeconds = 0.120;
    public const double GlyphInSeconds = 0.160;
    public const double MemberExitSeconds = 0.160;
    public const double MemberStaggerBaseSeconds = 0.080;
    public const double MemberStaggerStepSeconds = 0.035;
    public const double BadgeFadeSeconds = 0.160;
    public const double LabelHideSeconds = 0.140;
    public const double LabelReducedFadeSeconds = 0.100;
    public const double LabelTextOutSeconds = 0.120;
    public const double LabelTextInSeconds = 0.180;

    // ---- Label hover / focus / warm delays (ToolDock.Label.cs) --------------------------------------------------
    public static readonly TimeSpan HoverDelay = TimeSpan.FromMilliseconds(400);
    public static readonly TimeSpan FocusDelay = TimeSpan.FromMilliseconds(200);
    public static readonly TimeSpan LeaveDelay = TimeSpan.FromMilliseconds(180);
    public static readonly TimeSpan FocusLeaveDelay = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan WarmWindow = TimeSpan.FromMilliseconds(800);

    // ---- Official SpringSpecs -----------------------------------------------------------------------------------
    /// <summary>Selection tint glide (fitted ω0 15.4, ζ 0.9).</summary>
    public static readonly SpringSpec TintSpring = SpringSpec.FromVisual(0.34, 0.1);

    /// <summary>Slot press release bounce (Arc 580 ms critically damped spring, fitted ω0 13.79).</summary>
    public static readonly SpringSpec ReleaseSpring = SpringSpec.FromVisual(0.38, 0.0);

    /// <summary>Tray opening, drag lift, reflow, and label width morph (Smooth: visual 0.4, bounce 0).</summary>
    public static readonly SpringSpec SmoothSpring = ArcMotionPresets.Smooth;

    /// <summary>Tray sinking back (fitted ω0 17.05, ζ 0.98).</summary>
    public static readonly SpringSpec TrayCloseSpring = SpringSpec.FromVisual(0.3, 0.0);

    /// <summary>Tray member entry, glyph morph in, and badge pop in (fitted ω0 20.14, ζ 1).</summary>
    public static readonly SpringSpec EnterSpring = SpringSpec.FromVisual(0.26, 0.0);

    /// <summary>Badge rolling digits (fitted ω0 18.9, ζ 1).</summary>
    public static readonly SpringSpec BadgeRollSpring = SpringSpec.FromVisual(0.28, 0.0);

    /// <summary>Floating label appearing (fitted ω0 23.9, ζ 1).</summary>
    public static readonly SpringSpec LabelShowSpring = SpringSpec.FromVisual(0.22, 0.0);

    /// <summary>Floating label gliding between targets (fitted ω0 17.4, ζ 1).</summary>
    public static readonly SpringSpec LabelGlideSpring = SpringSpec.FromVisual(0.3, 0.0);

    // ---- Surface bleed (covers tray, floating label, focus rings, drag lift, and raised shadows) ----------------
    public const float HorizontalBleedTop = 128f;
    public const float HorizontalBleedBottom = 36f;
    public const float HorizontalBleedSide = 120f;

    public const float VerticalBleedTop = 64f;
    public const float VerticalBleedBottom = 64f;
    public const float VerticalBleedLeft = 36f;
    public const float VerticalBleedRight = 240f;

    public static double ScaleCorner(double radius, double cornerFactor)
        => cornerFactor == 1.0 ? radius : Math.Round(radius * cornerFactor, 2);

    // ---- Shared Lucide 24x24 glyphs used in official ToolDock & ArcGallery demos --------------------------------
    private static readonly ConcurrentDictionary<string, SvgDocument> s_lucideCache = new(StringComparer.Ordinal);

    /// <summary>Creates or fetches a cached 24×24 Lucide stroke <see cref="SvgDocument"/> for a raw path.</summary>
    public static SvgDocument Lucide(string name, string pathData)
        => s_lucideCache.GetOrAdd(name, _ => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>"));

    /// <summary>Lucide <c>mouse-pointer-2</c> (Select tool in official ToolDock Preview &amp; Groups demos).</summary>
    public static SvgDocument MousePointer2 => Lucide(
        "mouse-pointer-2",
        "M4.037 4.688a.495.495 0 0 1 .651-.651l16 6.5a.5.5 0 0 1-.063.947l-6.124 1.58a2 2 0 0 0-1.438 1.435l-1.579 6.126a.5.5 0 0 1-.947.063z");

    /// <summary>Lucide <c>hand</c> (Pan tool in official ToolDock Preview demo).</summary>
    public static SvgDocument Hand => Lucide(
        "hand",
        "M18 11V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2 M14 10V4a2 2 0 0 0-2-2a2 2 0 0 0-2 2v2 M10 10.5V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2v8 M18 8a2 2 0 1 1 4 0v6a8 8 0 0 1-8 8h-2c-2.8 0-4.5-.86-5.99-2.34l-3.6-3.6a2 2 0 0 1 2.83-2.82L7 15");

    /// <summary>Lucide <c>diamond</c> (Diamond shape in official ToolDock Preview demo).</summary>
    public static SvgDocument Diamond => Lucide(
        "diamond",
        "M2.7 10.3a2.41 2.41 0 0 0 0 3.41l7.59 7.59a2.41 2.41 0 0 0 3.41 0l7.59-7.59a2.41 2.41 0 0 0 0-3.41l-7.59-7.59a2.41 2.41 0 0 0-3.41 0Z");

    /// <summary>Lucide <c>hexagon</c> (Hexagon shape in official ToolDock Preview demo).</summary>
    public static SvgDocument Hexagon => Lucide(
        "hexagon",
        "M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z");

    /// <summary>Lucide <c>sticky-note</c> (Note tool in official ToolDock Preview demo).</summary>
    public static SvgDocument StickyNote => Lucide(
        "sticky-note",
        "M21 9a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 15 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2z M15 3v5a1 1 0 0 0 1 1h5");
}
