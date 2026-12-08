using System;
using AwA.Arc.Gestures;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Computed geometry and reveal opacity for one swipe action layer at the current row offset and cover progress.
/// Exact 1:1 port of <c>TKCode.Arc.SwipeActionsRowLayers.Layer</c>.
/// </summary>
public readonly record struct SwipeLayerGeometry(
    Rect Fill,
    double GlyphCenter,
    double IconReveal,
    double LabelReveal);

/// <summary>Outcome of releasing a horizontal swipe drag on a <see cref="SwipeActionsRow"/>.</summary>
public readonly record struct SwipeReleaseDecision(
    bool Commit,
    SwipeActionSide Side,
    int ActionIndex,
    double TargetOffset,
    double LaunchVelocity);

/// <summary>
/// Pure 1:1 physics, geometry, arming hysteresis, and hit-testing equations for <see cref="SwipeActionsRow"/>,
/// ported verbatim from <c>TKCode.Arc/Gestures/SwipeActions/SwipeActionsRow.cs</c>,
/// <c>SwipeActionsRowLayers.cs</c>, and <c>SwipeActionsRowToken.cs</c>.
/// </summary>
public static class SwipeActionsMath
{
    /// <summary>Width of one revealed action while the row rests open (Arc: 76 px).</summary>
    public const double DefaultActionExtent = 76.0;

    /// <summary>Revealed action icon glyph extent (Arc: 20 px).</summary>
    public const double ActionGlyphExtent = 20.0;

    /// <summary>Gap between revealed action icon and label (Arc: 3 px).</summary>
    public const double ActionGlyphGap = 3.0;

    /// <summary>Lucide stroke width (Arc: 1.75 px).</summary>
    public const double GlyphStroke = 1.75;

    /// <summary>Minimum row body height (Arc: 64 px).</summary>
    public const double MinRowHeight = 64.0;

    /// <summary>Default left inset of the bottom hairline separator (Arc: 16 px).</summary>
    public const double DefaultSeparatorInset = 16.0;

    /// <summary>More actions button extent (Arc: 32 px).</summary>
    public const double MoreExtent = 32.0;

    /// <summary>More actions button corner radius (Arc: 12 px).</summary>
    public const double MoreRadius = 12.0;

    /// <summary>More actions ellipsis glyph size (Arc: 18 px).</summary>
    public const double MoreGlyphExtent = 18.0;

    /// <summary>More actions dropdown menu minimum width (Arc: 11 rem = 176 px).</summary>
    public const double MenuMinWidth = 176.0;

    /// <summary>More actions dropdown gap below button (Arc: 6 px).</summary>
    public const double MenuGap = 6.0;

    /// <summary>Movement before a press is read as a horizontal swipe or handed to the page as a scroll (Arc: 8 px).</summary>
    public const double Slop = 8.0;

    /// <summary>Seconds of travel projected from the release velocity (Arc: 0.1 s).</summary>
    public const double ProjectionSeconds = 0.1;

    /// <summary>Release speed in px/s that counts as a flick (Arc: 900 px/s).</summary>
    public const double FlickVelocity = 900.0;

    /// <summary>A full swipe needs the open width plus this margin, or <see cref="FullSwipeRatio"/> of the row width.</summary>
    public const double FullSwipeMargin = 48.0;

    /// <summary>Minimum fraction of row width required to arm a full swipe (Arc: 0.56).</summary>
    public const double FullSwipeRatio = 0.56;

    /// <summary>Once armed, a full swipe stays armed until the drag returns this far below the threshold (Arc: 20 px).</summary>
    public const double ArmHysteresis = 20.0;

    /// <summary>A row heading home may launch at most this many times its distance per second so opposite actions never flash.</summary>
    public const double HomeLaunchCap = 12.0;

    /// <summary>Delay before row height collapse starts after a removing commit (Arc: 120 ms).</summary>
    public const int CollapseDelayMs = 120;

    /// <summary>Delay before row opacity fade starts after a removing commit (Arc: 340 ms).</summary>
    public const int FadeDelayMs = 340;

    /// <summary>Fade duration under reduced motion (Arc: 150 ms).</summary>
    public const int ReducedFadeMs = 150;

    /// <summary>Auto-restore delay if the parent list does not remove a leaving item (Arc: 1400 ms).</summary>
    public const int RestoreDelayMs = 1400;

    /// <summary>Signed direction multiplier (+1 for Leading, -1 for Trailing).</summary>
    public static int Direction(SwipeActionSide side) => side == SwipeActionSide.Leading ? 1 : -1;

    /// <summary>Side corresponding to the sign of <paramref name="offset"/>.</summary>
    public static SwipeActionSide SideOf(double offset)
        => offset > 0.0 ? SwipeActionSide.Leading
         : offset < 0.0 ? SwipeActionSide.Trailing
         : SwipeActionSide.None;

    /// <summary>Resting open width for a side with <paramref name="actionCount"/> actions.</summary>
    public static double OpenWidth(int actionCount, double actionExtent = DefaultActionExtent)
        => Math.Max(0, actionCount) * Math.Max(1.0, actionExtent);

    /// <summary>Index of the outermost action on <paramref name="side"/> (0 for Leading, count - 1 for Trailing).</summary>
    public static int OutermostIndex(SwipeActionSide side, int actionCount)
        => side == SwipeActionSide.Leading ? 0 : actionCount - 1;

    /// <summary>Full-swipe commit threshold: max(openWidth + 48, rowWidth * 0.56).</summary>
    public static double FullSwipeThreshold(double openWidth, double rowWidth)
        => Math.Max(openWidth + FullSwipeMargin, Math.Max(1.0, rowWidth) * FullSwipeRatio);

    /// <summary>
    /// Clamps a raw horizontal offset with Arc's 0.55 rubber-band resistance past the last stop on each side.
    /// Exact port of <c>SwipeActionsRow.Constrain</c>.
    /// </summary>
    public static double ConstrainOffset(
        double raw,
        int leadingCount,
        int trailingCount,
        double rowWidth,
        bool fullSwipeEnabled,
        double actionExtent = DefaultActionExtent)
    {
        double width = Math.Max(1.0, rowWidth);
        double leadingLimit = leadingCount <= 0
            ? 0.0
            : fullSwipeEnabled ? width : OpenWidth(leadingCount, actionExtent);
        double trailingLimit = trailingCount <= 0
            ? 0.0
            : fullSwipeEnabled ? width : OpenWidth(trailingCount, actionExtent);
        return RubberBand.Clamp(raw, -trailingLimit, leadingLimit, width);
    }

    /// <summary>
    /// Evaluates whether the full-swipe primary/destructive action should be armed at <paramref name="offset"/>,
    /// applying 20 px hysteresis when already armed so minor finger wobble does not disarm.
    /// </summary>
    public static bool EvaluateArm(
        double offset,
        bool currentlyArmed,
        int leadingCount,
        int trailingCount,
        double rowWidth,
        bool fullSwipeEnabled,
        double actionExtent = DefaultActionExtent)
    {
        var side = SideOf(offset);
        if (side == SwipeActionSide.None || !fullSwipeEnabled)
        {
            return false;
        }
        int count = side == SwipeActionSide.Leading ? leadingCount : trailingCount;
        if (count <= 0)
        {
            return false;
        }
        double limit = FullSwipeThreshold(OpenWidth(count, actionExtent), rowWidth);
        return Math.Abs(offset) > (currentlyArmed ? limit - ArmHysteresis : limit);
    }

    /// <summary>
    /// Caps launch velocity when heading home so the spring never overshoots zero and flashes opposite actions.
    /// </summary>
    public static double ClampLaunchVelocity(double fromOffset, double targetOffset, double velocity)
    {
        bool towardHome = targetOffset == 0.0 && Math.Sign(velocity) == -Math.Sign(fromOffset);
        if (!towardHome)
        {
            return velocity;
        }
        return Math.Sign(velocity) * Math.Min(Math.Abs(velocity), Math.Abs(fromOffset) * HomeLaunchCap);
    }

    /// <summary>
    /// Determines whether releasing a swipe at <paramref name="offset"/> and <paramref name="velocity"/> commits the
    /// outermost action, settles open on the revealed side, or springs closed to zero.
    /// Exact port of <c>SwipeActionsRow.Release</c>.
    /// </summary>
    public static SwipeReleaseDecision ResolveRelease(
        double offset,
        double velocity,
        bool armed,
        int leadingCount,
        int trailingCount,
        double rowWidth,
        bool fullSwipeEnabled,
        double actionExtent = DefaultActionExtent)
    {
        var side = SideOf(offset);
        int count = side == SwipeActionSide.Leading ? leadingCount
                  : side == SwipeActionSide.Trailing ? trailingCount
                  : 0;
        if (side == SwipeActionSide.None || count <= 0)
        {
            return new SwipeReleaseDecision(
                Commit: false,
                Side: SwipeActionSide.None,
                ActionIndex: -1,
                TargetOffset: 0.0,
                LaunchVelocity: ClampLaunchVelocity(offset, 0.0, velocity));
        }

        int direction = Direction(side);
        double distance = Math.Abs(offset);
        double outward = velocity * direction;
        double open = OpenWidth(count, actionExtent);
        double projected = distance + outward * ProjectionSeconds;
        double threshold = FullSwipeThreshold(open, rowWidth);
        bool canCommit = fullSwipeEnabled && count > 0;
        bool flung = distance > open && outward > FlickVelocity && projected > threshold;

        // A flick back toward home cancels an armed full swipe.
        if (canCommit && ((armed && outward > -FlickVelocity) || flung))
        {
            return new SwipeReleaseDecision(
                Commit: true,
                Side: side,
                ActionIndex: OutermostIndex(side, count),
                TargetOffset: direction * (Math.Max(1.0, rowWidth) + 2.0),
                LaunchVelocity: Math.Sign(velocity) == direction ? velocity : 0.0);
        }

        ReadOnlySpan<double> stops = [0.0, open];
        int stop = MomentumProjector.SelectSnapPoint(
            stops,
            distance,
            outward,
            SnapProjection.Linear(TimeSpan.FromSeconds(ProjectionSeconds)));

        double target = stop == 1 ? direction * open : 0.0;
        return new SwipeReleaseDecision(
            Commit: false,
            Side: stop == 1 ? side : SwipeActionSide.None,
            ActionIndex: -1,
            TargetOffset: target,
            LaunchVelocity: ClampLaunchVelocity(offset, target, velocity));
    }

    /// <summary>Maps an action's list index to its draw rank (0 sits against content; count-1 sits at outer edge).</summary>
    public static int RankOfAction(SwipeActionSide side, int actionIndex, int count)
        => side == SwipeActionSide.Leading ? count - 1 - actionIndex : actionIndex;

    /// <summary>Maps a draw rank back to its action index in the side's action list.</summary>
    public static int ActionIndexOfRank(SwipeActionSide side, int rank, int count)
        => side == SwipeActionSide.Leading ? count - 1 - rank : rank;

    /// <summary>
    /// Exact 1:1 port of <c>TKCode.Arc.SwipeActionsRowLayers.Compute</c>:
    /// rank 0 sits against the content and the highest rank at the outer edge; each layer's inner edge is
    /// <c>(count - rank) * revealed / count</c> from the outer edge; the covering layer expands to fill the whole
    /// revealed width while ranks above it slide away.
    /// </summary>
    public static SwipeLayerGeometry ComputeLayer(
        SwipeActionSide side,
        int rank,
        int count,
        double offset,
        int? coverRank,
        double cover,
        double width,
        double height,
        double actionExtent = DefaultActionExtent)
    {
        int direction = Direction(side);
        double revealed = Math.Max(0.0, offset * direction);
        double share = count > 0 ? revealed / count : 0.0;
        double start = count > 0 ? (count - rank) * revealed / count : 0.0;
        double inset = coverRank == rank
            ? start + cover * (revealed - start)
            : coverRank is { } covering && rank > covering
                ? start * (1.0 - cover)
                : start;

        double extent = Math.Max(1.0, actionExtent);
        double glyphShift = coverRank == rank
            ? share * 0.5 + cover * (extent * 0.5 - share * 0.5)
            : share * 0.5;
        double anchor = side == SwipeActionSide.Leading ? inset : width - inset;
        double center = anchor - direction * glyphShift;

        double ownIcon = Clamp01((share - extent * 0.25) / (extent * 0.55));
        double ownLabel = Clamp01((share - extent * 0.72) / (extent * 0.24));
        double icon, label;
        if (coverRank == rank)
        {
            icon = Math.Max(ownIcon, cover);
            label = Math.Max(ownLabel, cover);
        }
        else if (coverRank is not null)
        {
            icon = ownIcon * (1.0 - cover);
            label = ownLabel * (1.0 - cover);
        }
        else
        {
            icon = ownIcon;
            label = ownLabel;
        }

        float fillW = (float)Math.Max(0.0, inset);
        float fillH = (float)Math.Max(0.0, height);
        Rect fill = side == SwipeActionSide.Leading
            ? new Rect(0f, 0f, fillW, fillH)
            : new Rect((float)(width - inset), 0f, fillW, fillH);

        return new SwipeLayerGeometry(fill, center, icon, label);
    }

    /// <summary>Hit-tests <paramref name="point"/> against revealed layers from topmost rank down.</summary>
    public static int HitTestRank(
        Point point,
        SwipeActionSide side,
        int count,
        double offset,
        int? coverRank,
        double cover,
        double width,
        double height,
        double actionExtent = DefaultActionExtent)
    {
        if (count <= 0 || Math.Abs(offset) < 0.5)
        {
            return -1;
        }
        for (int rank = count - 1; rank >= 0; rank--)
        {
            var layer = ComputeLayer(side, rank, count, offset, coverRank, cover, width, height, actionExtent);
            if (layer.Fill.Contains(point))
            {
                return ActionIndexOfRank(side, rank, count);
            }
        }
        return -1;
    }

    /// <summary>Arc's Neutral action fill: foreground mixed 20% into surface in OKLab.</summary>
    public static Color ComputeNeutralActionColor(ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.20);

    private static double Clamp01(double value) => Math.Clamp(value, 0.0, 1.0);
}
