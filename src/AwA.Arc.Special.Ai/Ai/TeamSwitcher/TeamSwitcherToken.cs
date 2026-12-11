using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, motion, and visual tokens of <see cref="TeamSwitcher"/> (1:1 with official <c>TKCode.Arc.TeamSwitcherToken</c>).
/// </summary>
internal static class TeamSwitcherTokens
{
    public const float MaxWidth = 360f;
    public const float TriggerHeight = 52f;
    public const float TriggerPadLeft = 8f;
    public const float TriggerPadRight = 12f;
    public const float TriggerRadius = 14f;
    public const float TriggerGap = 10f;
    public const float TriggerTileSize = 32f;
    public const float TriggerGlyphSize = 16f;

    public const float NameFontSize = 14f;
    public const float NameLineHeight = 18f;
    public const float PlanFontSize = 12f;
    public const float PlanLineHeight = 16f;

    public const float MenuPadding = 6f;
    public const float MenuRadius = 18f;
    public const float MenuGap = 6f;
    public const float MenuMinWidth = 288f;

    public const float SearchHeight = 32f;
    public const float SearchMarginBottom = 4f;
    public const float SectionHeight = 26f;

    public const float RowHeight = 48f;
    public const float RowPaddingX = 10f;
    public const float RowTileSize = 28f;
    public const float RowGap = 10f;
    public const float HighlightRadius = 12f;
    public const int VisibleRows = 6;
    public const int MinListRows = 3;

    public const float SeparatorHeight = 9f; // 1px line + 4px top + 4px bottom
    public const float ActionHeight = 40f;
    public const float ActionGlyphSize = 16f;

    public const float RoleFontSize = 12f;
    public const float KeycapHeight = 20f;
    public const float KeycapPaddingX = 5f;
    public const float KeycapFontSize = 11f;
    public const float KeycapRadius = 6f;
    public const float CheckSize = 16f;

    public const float ViewHeaderHeight = 44f;
    public const float ViewShift = 6f;

    public const float TileBaseRadius = 8f;
    public const float TileTintOpacity = 0.16f;
    public static readonly Color TileInkLight = Color.White;
    public static readonly Color TileInkDark = Color.FromRgb(0x18, 0x18, 0x1B);

    // Motion constants matching TKCode.Arc TeamSwitcherPopup, TeamSwitcherMenu, TeamSwitcherFace, TeamSwitcherViewMotion
    public const double PopupEnterSeconds = 0.180;
    public const double PopupExitSeconds = 0.120;
    public const double PopupReducedSeconds = 0.120;
    public const double PopupFromScale = 0.98;

    public const double FaceOutSeconds = 0.100;
    public const double FaceInSeconds = 0.160;
    public const double FaceReducedSeconds = 0.120;
    public const float FaceRisePx = 2f;

    public const double ViewOutSeconds = 0.100;
    public const double ViewInSeconds = 0.160;
    public const double ViewReducedSeconds = 0.120;

    public const double HighlightFadeSeconds = 0.080;
    public const double CheckDrawSeconds = 0.180;
    public const double ShimmerPeriodSeconds = 1.400;
    public const double ErrorDurationSeconds = 4.0;

    /// <summary>Bounce-free spring settling in ~0.24s for the gliding row highlight.</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Snappy bounce-free spring for chevron rotation on open/close.</summary>
    public static readonly SpringSpec ChevronSpring = SpringSpec.FromVisual(0.20, 0.0);
}
