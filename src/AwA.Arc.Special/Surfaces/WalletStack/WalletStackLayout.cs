using System;
using AwA.Arc.Gestures;

namespace AwA.Arc.Special;

/// <summary>
/// Where one card sits: its top edge in the stage (below the 12px inset), its scale about top centre,
/// the opacity of its drop shadow, and the card's own opacity.
/// </summary>
internal readonly record struct WalletStackPose(double Y, double Scale, double Shadow, double Opacity);

/// <summary>
/// Sizes that follow the card width: the card is ID-1 (85.60 × 53.98 mm) and the stage is 220px taller.
/// </summary>
internal readonly record struct WalletStackGeometry
{
    /// <summary>Default maximum wallet width (18.5rem).</summary>
    public const double DefaultWalletWidth = 296;

    /// <summary>ID-1 aspect ratio, width over height.</summary>
    public const double Aspect = 1.5858;

    /// <summary>The stage is the card height plus this.</summary>
    public const double StageExtra = 220;

    /// <summary>The cards are inset this much in the stage (the stage overhangs the wallet by as much on each side).</summary>
    public const double Inset = 12;

    /// <summary>How far shadows may spill sideways past the stage.</summary>
    public const double ShadowMargin = 96;

    /// <summary>Header row height (title + count or All cards pill).</summary>
    public const double HeaderHeight = 32;

    /// <summary>Card corner radius in cqw (3.18 mm on an 85.6 mm card).</summary>
    public const double CornerCqw = 3.715;

    public WalletStackGeometry(double cardWidth)
    {
        CardWidth = Math.Max(1.0, cardWidth);
        CardHeight = CardWidth / Aspect;
        StageHeight = CardHeight + StageExtra;
        RoundedStage = Math.Round(StageHeight);
    }

    public double CardWidth { get; }
    public double CardHeight { get; }
    public double StageHeight { get; }

    /// <summary>The stage height rounded to whole pixels; the pocket and tuck positions are measured from it.</summary>
    public double RoundedStage { get; }

    /// <summary>One percent of the card width (Arc's <c>cqw</c>): every detail of the face is a multiple of it.</summary>
    public double Cqw => CardWidth / 100.0;

    /// <summary>Card corner radius in px.</summary>
    public double CornerRadius => Cqw * CornerCqw;
}

/// <summary>
/// Pure layout solver for <see cref="WalletStack"/> (Arc Wallet stack, design reference):
/// every card's pose is a continuous function of stack position, fan amount, hover lift, open amount, and raise.
/// Z order never changes (the first card is always on top).
/// </summary>
internal static class WalletStackLayout
{
    /// <summary>The vertical centre of the resting stack: 83.17px at every card width.</summary>
    public const double CenterLine = 83.17;

    /// <summary>Hovered cards behind the front one rise this much.</summary>
    public const double HoverRise = 8.0;

    /// <summary>At most this many cards show in the stack (deeper ones wait behind the fourth) and in the pocket.</summary>
    public const int VisibleDepth = 4;

    /// <summary>The pocket's first layer sits this far above the bottom of the stage.</summary>
    public const double PocketTop = 42.0;

    /// <summary>The raised card's scale.</summary>
    public const double RaisedScale = 0.88;

    /// <summary>Maximum pointer tilt in degrees.</summary>
    public const double MaxTiltAngle = 5.0;

    /// <summary>Perspective distance in px (CSS perspective(900px)).</summary>
    public const double PerspectiveDepth = 900.0;

    /// <summary>Specular light opacity at rest.</summary>
    public const double RestLight = 0.25;

    /// <summary>Gap between cards in the stack: 6% of card height at rest, 22% when fanned.</summary>
    public static double Step(double cardHeight, double fan) => (0.06 + 0.16 * fan) * cardHeight;

    /// <summary>How many steps above the centre line the front card sits: half the visible depth (1.5 for four cards).</summary>
    public static double Half(int count) => (Math.Clamp(count, 1, VisibleDepth) - 1) / 2.0;

    /// <summary>The top of a card <paramref name="d"/> places behind the front (d ≥ 0).</summary>
    public static double StackY(double d, int count, double cardHeight, double fan)
        => CenterLine + (Half(count) - Math.Min(d, VisibleDepth - 1)) * Step(cardHeight, fan);

    /// <summary>The top of the pocket's first layer.</summary>
    public static double PocketY(in WalletStackGeometry g) => g.RoundedStage - PocketTop;

    /// <summary>
    /// Drag distance of one card: from front position to pocket, so the front card follows the pointer 1:1
    /// (220.23px fanned and 265.03px at rest for a 296px card).
    /// </summary>
    public static double CardDistance(in WalletStackGeometry g, int count, double fan)
        => PocketY(g) - StackY(0, count, g.CardHeight, fan);

    /// <summary>
    /// Pull distance that closes an open card: the open card follows at 0.46 px per px (217.2px for a 296px card).
    /// </summary>
    public static double OpenDistance(in WalletStackGeometry g, int count)
        => StackY(0, count, g.CardHeight, 0) / 0.46;

    /// <summary>The pose in the stack and pocket (the closed layout).</summary>
    public static WalletStackPose Stack(double d, int count, in WalletStackGeometry g, double fan, double lift)
    {
        double h = g.CardHeight;
        double y, scale, shadow, opacity = 1.0;
        if (d >= 0)
        {
            y = StackY(d, count, h, fan);
            scale = 1.0 - 0.05 * Math.Min(d, VisibleDepth - 1);
            shadow = d < 1.0 ? 0.45 - 0.30 * d : 0.15;
            if (d > VisibleDepth - 1)
            {
                opacity = Math.Clamp(VisibleDepth - d, 0.0, 1.0);
            }
        }
        else if (d >= -1.0)
        {
            double t = -d;
            double front = StackY(0, count, h, fan);
            y = front + (PocketY(g) - front) * t;
            scale = 1.0 - 0.1 * t;
            shadow = 0.45 * (1.0 - t);
        }
        else
        {
            double depth = Math.Min(-d - 1.0, VisibleDepth - 2);
            y = Math.Min(PocketY(g) + 7.0 * depth, g.RoundedStage - 28.0);
            scale = 0.9 + 0.02 * depth;
            shadow = 0.0;
            if (-d > VisibleDepth - 1)
            {
                opacity = Math.Clamp(VisibleDepth + d, 0.0, 1.0);
            }
        }
        if (lift > 0)
        {
            y -= HoverRise * lift * Math.Min(1.0, Math.Abs(d));
            shadow += 0.35 * lift * Math.Clamp(1.0 + d, 0.0, 1.0);
        }
        return new WalletStackPose(y, scale, shadow, opacity);
    }

    /// <summary>The tucked pose of the <paramref name="rank"/>-th closed card while another one is open.</summary>
    public static WalletStackPose Tuck(int rank, in WalletStackGeometry g)
    {
        int m = Math.Min(rank, VisibleDepth - 2);
        double opacity = rank > VisibleDepth - 2 ? 0.0 : 1.0;
        return new WalletStackPose(g.RoundedStage - 30.0 - 6.0 * m, 0.94 - 0.02 * m, 0.0, opacity);
    }

    /// <summary>
    /// The full pose of card <paramref name="index"/> given stack position, fan, hover lift,
    /// summed open amount, this card's raise, and its tucked-row rank.
    /// </summary>
    public static WalletStackPose Pose(
        int index,
        int count,
        in WalletStackGeometry g,
        double position,
        double fan,
        double lift,
        double open,
        double raise,
        int tuckRank)
    {
        var stack = Stack(index - position, count, g, fan, lift);
        if (open == 0 && raise == 0)
        {
            return stack;
        }
        var tuck = Tuck(tuckRank, g);
        double tucked = Math.Max(0.0, open - raise);
        double y = stack.Y + (tuck.Y - stack.Y) * tucked + (0.0 - stack.Y) * raise;
        double scale = stack.Scale + (tuck.Scale - stack.Scale) * tucked + (RaisedScale - stack.Scale) * raise;
        double closedWeight = Math.Clamp(1.0 - open, 0.0, 1.0);
        double shadow = Math.Clamp(stack.Shadow * closedWeight + Math.Clamp(raise, 0.0, 1.0), 0.0, 1.0);
        double tuckedWeight = Math.Clamp(tucked, 0.0, 1.0);
        double opacity = stack.Opacity + (tuck.Opacity - stack.Opacity) * tuckedWeight;
        opacity += (1.0 - opacity) * Math.Clamp(raise, 0.0, 1.0);
        return new WalletStackPose(y, scale, shadow, opacity);
    }

    /// <summary>
    /// The tucked-row slot of card <paramref name="index"/>: its rank among the cards skipping the raised one.
    /// The raised card takes the slot it would have next to <paramref name="previousRaised"/> so switching cards
    /// hands slots cleanly without overlapping.
    /// </summary>
    public static int TuckRank(int index, int raised, int previousRaised)
    {
        int skipped = index == raised ? previousRaised : raised;
        return skipped >= 0 && skipped < index ? index - 1 : index;
    }

    /// <summary>The activity panel under the open card: rises 16px and fades in over the last 60% of opening.</summary>
    public static (double Offset, double Opacity) Detail(double open)
        => (16.0 * (1.0 - Math.Clamp(open, 0.0, 1.0)), Math.Clamp((open - 0.4) / 0.6, 0.0, 1.0));

    /// <summary>Top of the activity panel: below the raised card plus 14px.</summary>
    public static double DetailTop(in WalletStackGeometry g) => WalletStackGeometry.Inset + RaisedScale * g.CardHeight + 14.0;
}

/// <summary>
/// Pure vertical drag physics for <see cref="WalletStack"/>:
/// 1:1 card cycling with iOS rubber-banding past the ends, 0.2s linear momentum projection (clamped to ±1 card),
/// and open-card downward pull-to-close with upward stretch resistance.
/// </summary>
internal static class WalletStackGesture
{
    /// <summary>Movement threshold before a press becomes a drag (px).</summary>
    public const double Threshold = 8.0;

    /// <summary>Momentum coast projection horizon (0.2s).</summary>
    public static readonly TimeSpan Projection = TimeSpan.FromSeconds(0.2);

    /// <summary>iOS/Arc rubber-band resistance constant.</summary>
    public const double RubberFactor = 0.55;

    /// <summary>Stretch limit of an open card pulled upward, as a fraction of card width.</summary>
    public const double OpenRubberFraction = 0.213;

    /// <summary>Continuous stack position during a vertical drag with rubber-banding past ends.</summary>
    public static double DragPosition(double start, double offset, double distance, int count)
    {
        if (distance <= 0 || count <= 0)
        {
            return start;
        }
        double raw = start + offset / distance;
        int last = count - 1;
        if (raw < 0)
        {
            return RubberBand.Apply(raw * distance, distance, RubberFactor) / distance;
        }
        if (raw > last)
        {
            return last + RubberBand.Apply((raw - last) * distance, distance, RubberFactor) / distance;
        }
        return raw;
    }

    /// <summary>Card index a drag release snaps to: round(pos + v·0.2s), clamped to ±1 from startIndex.</summary>
    public static int ReleaseTarget(double position, double velocity, double distance, int startIndex, int count)
    {
        if (count <= 0)
        {
            return 0;
        }
        double cardsPerSecond = distance > 0 ? velocity / distance : 0.0;
        double projected = MomentumProjector.ProjectedPosition(position, cardsPerSecond, SnapProjection.Linear(Projection));
        int target = (int)Math.Floor(projected + 0.5);
        target = Math.Clamp(target, startIndex - 1, startIndex + 1);
        return Math.Clamp(target, 0, count - 1);
    }

    /// <summary>Open amount while pulling the open card down (towards 0) or up (rubber-banded above 1).</summary>
    public static double OpenAmount(double start, double offset, double distance, double cardWidth)
    {
        if (distance <= 0)
        {
            return start;
        }
        double raw = start - offset / distance;
        if (raw <= 0)
        {
            return 0.0;
        }
        if (raw > 1.0)
        {
            double limit = OpenRubberFraction * cardWidth;
            return 1.0 + RubberBand.Apply((raw - 1.0) * distance, limit, RubberFactor) / distance;
        }
        return raw;
    }

    /// <summary>Whether releasing the pulled open card closes it (projected open amount &lt; 0.5).</summary>
    public static bool ReleaseCloses(double open, double velocity, double distance)
    {
        double rate = distance > 0 ? -velocity / distance : 0.0;
        return MomentumProjector.ProjectedPosition(open, rate, SnapProjection.Linear(Projection)) < 0.5;
    }
}
