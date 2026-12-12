using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A scan event in <see cref="DeliveryTracker"/>.</summary>
public sealed record DeliveryScanEvent(
    string Title,
    string Location,
    string Timestamp,
    int StageIndex,
    bool IsMilestone = false);

/// <summary>
/// Order tracking card with ETA header, 5 interactive status steps (Ordered → Delivered),
/// a drawn route graphic with live delivery van marker, and newest-first scan history.
/// </summary>
public sealed partial class DeliveryTracker : Component
{
    private static readonly string[] DefaultStageNames =
    [
        "Ordered",
        "Packed",
        "Shipped",
        "Out for Delivery",
        "Delivered",
    ];

    private static readonly DeliveryScanEvent[] DefaultScans =
    [
        new("Delivered to front reception", "San Francisco, CA", "Today, 2:18 PM", 4, true),
        new("Out for delivery with courier", "Mission Hub, San Francisco", "Today, 8:42 AM", 3, true),
        new("Arrived at local sortation facility", "Oakland, CA", "Yesterday, 11:05 PM", 2),
        new("Departed regional distribution hub", "Reno, NV", "Yesterday, 4:30 PM", 2, true),
        new("Carrier picked up parcel", "Salt Lake City, UT", "Mon, 6:15 PM", 2),
        new("Packed & sealed with cold-chain insert", "Fulfillment Center #4", "Mon, 1:40 PM", 1, true),
        new("Order confirmed & label printed", "Online Store", "Mon, 9:12 AM", 0, true),
    ];

    private readonly State<int> _stageIndex = new(3);
    private bool _stageInitialized;
    private readonly State<string> _announcement = new("");
    private int _renderedStage = 3;
    private double _renderedProgress = 0.75;
    private readonly Action<DrawingSurfacePaintContext> _drawRoute;

    public DeliveryTracker()
    {
        _drawRoute = ctx =>
        {
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 8f || bounds.Height <= 8f) return;
            DrawRoute(ctx.DrawingContext, bounds, _renderedProgress, _renderedStage, ArcThemeManager.PeekTokens());
        };
    }

    public string OrderId { get; set; } = "ARC-48291";
    public string Carrier { get; set; } = "Arc Express · Priority Air";
    public string TrackingCode { get; set; } = "1Z999AA10123456784";
    public string Destination { get; set; } = "742 Valencia St, San Francisco, CA";
    public int InitialStage { get; set; } = 3;
    public IReadOnlyList<DeliveryScanEvent>? Scans { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (!_stageInitialized)
        {
            _stageInitialized = true;
            int initial = Math.Clamp(InitialStage, 0, DefaultStageNames.Length - 1);
            if (_stageIndex.Peek() != initial)
                _stageIndex.Value = initial;
        }

        int stage = Math.Clamp(_stageIndex.Value, 0, DefaultStageNames.Length - 1);
        var scans = Scans is { Count: > 0 } ? Scans : DefaultScans;
        double progress = stage / (double)(DefaultStageNames.Length - 1);
        _renderedStage = stage;
        _renderedProgress = progress;

        string etaHeadline = stage switch
        {
            0 => "Estimated arrival: Thu, Oct 24",
            1 => "Estimated arrival: Wed, Oct 23",
            2 => "Arriving tomorrow by 6:00 PM",
            3 => "Arriving today by 4:30 PM",
            _ => "Delivered · Today at 2:18 PM",
        };

        BadgeVariant statusVariant = stage switch
        {
            4 => BadgeVariant.Success,
            3 => BadgeVariant.Accent,
            _ => BadgeVariant.Default,
        };

        // Stage stepper items
        var steps = new StepItem[DefaultStageNames.Length];
        for (int i = 0; i < DefaultStageNames.Length; i++)
        {
            var st = i < stage ? StepStatus.Completed : (i == stage ? StepStatus.Active : StepStatus.Pending);
            steps[i] = new StepItem(DefaultStageNames[i], null, st);
        }

        // Route graphic canvas
        var routeCanvas = new DrawingSurface(_drawRoute)
        {
            Width = 560f,
            Height = 112f,
            PaintVersion = stage * 1000 + (int)Math.Round(progress * 100),
            ClipToBounds = true,
            Class = "w-full h-28 block select-none",
        };

        var routeCard = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 p-4 flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-xs text-secondary",
                    Children =
                    [
                        new Span { Class = "font-medium text-foreground", Children = [new UIText("Salt Lake City, UT")] },
                        new Span { Class = "tabular-nums text-muted", Children = [new UIText(((int)Math.Round(progress * 100)).ToString(CultureInfo.InvariantCulture) + "% of route")] },
                        new Span { Class = "font-medium text-foreground", Children = [new UIText("San Francisco, CA")] },
                    ],
                },
                routeCanvas,
                new Div
                {
                    Class = "flex items-center justify-between gap-2 text-xs text-muted flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-1.5",
                            Children = [BlockParts.Glyph(ArcIcons.Pin, "size-3.5 text-accent"), new UIText(Destination)],
                        },
                        new Div
                        {
                            Class = "inline-flex items-center gap-1.5",
                            Children =
                            [
                                new Span { Class = "font-mono text-[11px] text-secondary", Children = [new UIText(TrackingCode)] },
                                new CopyButton { Text = TrackingCode, Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Small, Variant = ButtonVariant.Ghost },
                            ],
                        },
                    ],
                },
            ],
        };

        // Preview stage switcher pills
        var stagePills = new NodeList();
        for (int i = 0; i < DefaultStageNames.Length; i++)
        {
            int captured = i;
            stagePills.Add(BlockParts.PillButton(DefaultStageNames[i], i == stage, () =>
            {
                _stageIndex.Value = captured;
                _announcement.Value = "Previewing delivery stage: " + DefaultStageNames[captured];
            }));
        }

        // Filter scan history to current stage (newest first)
        var timelineItems = new List<TimelineItem>();
        for (int i = 0; i < scans.Count; i++)
        {
            var scan = scans[i];
            if (scan.StageIndex <= stage)
            {
                var tone = scan.StageIndex == stage && timelineItems.Count == 0
                    ? (stage == 4 ? TimelineTone.Success : TimelineTone.Accent)
                    : TimelineTone.Default;
                timelineItems.Add(new TimelineItem(
                    scan.Title,
                    scan.Location,
                    scan.Timestamp,
                    tone,
                    scan.IsMilestone ? ArcIcons.Package : ArcIcons.CircleDot));
            }
        }

        var headerTrailing = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Badge { Variant = statusVariant, ShowDot = true, Children = [new UIText(DefaultStageNames[stage])] },
                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText("#" + OrderId)] },
            ],
        };

        var body = new Div
        {
            Class = "p-5 flex flex-col gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline justify-between gap-4 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Div { Class = "text-xs font-medium uppercase tracking-wider text-muted", Children = [new UIText(Carrier)] },
                                new Div { Class = "text-xl font-semibold tracking-tight text-foreground", Children = [new UIText(etaHeadline)] },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = stagePills },
                    ],
                },
                new Stepper
                {
                    Steps = steps,
                    ActiveIndex = stage,
                    OnStepClick = idx =>
                    {
                        _stageIndex.Value = idx;
                        _announcement.Value = "Stage set to " + DefaultStageNames[idx];
                    },
                },
                routeCard,
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new Div { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Scan history (newest first)")] },
                                new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(timelineItems.Count.ToString(CultureInfo.InvariantCulture) + " scans")] },
                            ],
                        },
                        new Timeline { Items = timelineItems },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Shell(
            "arc-block-delivery-tracker",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Delivery tracker", "Live parcel route and milestone scans", headerTrailing, ArcIcons.Package),
                body,
            ]);
    }

    private static void DrawRoute(DrawingContext dc, Rect bounds, double progress, int stage, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 20f || bounds.Height <= 20f) return;

        float padX = 28f;
        float left = bounds.Left + padX;
        float right = bounds.Right - padX;
        float midY = bounds.Top + bounds.Height * 0.56f;
        float span = Math.Max(1f, right - left);

        // Background curved route path
        var bgPath = new PathBuilder();
        bgPath.MoveTo(new Point(left, midY));
        bgPath.CubicTo(
            new Point(left + span * 0.28f, midY - 30f),
            new Point(left + span * 0.68f, midY + 28f),
            new Point(right, midY));
        dc.StrokePath(bgPath.ToPath(), ArcColor.WithOpacity(tokens.BorderStrong, 0.7), new Stroke(3f));

        // Sample waypoints along the cubic curve for active progress
        const int segments = 48;
        int activeSegments = Math.Max(1, (int)Math.Round(segments * progress));
        var activePath = new PathBuilder();
        Point vanPoint = new(left, midY);
        for (int i = 0; i <= activeSegments; i++)
        {
            float t = i / (float)segments;
            var pt = EvalCubic(
                new Point(left, midY),
                new Point(left + span * 0.28f, midY - 30f),
                new Point(left + span * 0.68f, midY + 28f),
                new Point(right, midY),
                t);
            if (i == 0) activePath.MoveTo(pt);
            else activePath.LineTo(pt);
            vanPoint = pt;
        }

        Color activeColor = stage == 4 ? tokens.Success : tokens.Accent;
        if (progress > 0.001)
        {
            dc.StrokePath(activePath.ToPath(), activeColor, new Stroke(3.5f));
        }

        // Waypoint stops for all 5 stages
        for (int s = 0; s < 5; s++)
        {
            float t = s / 4f;
            var pt = EvalCubic(
                new Point(left, midY),
                new Point(left + span * 0.28f, midY - 30f),
                new Point(left + span * 0.68f, midY + 28f),
                new Point(right, midY),
                t);
            bool reached = s <= stage;
            dc.FillCircle(pt, reached ? 5.5f : 4.5f, reached ? activeColor : tokens.Surface);
            var ring = new PathBuilder();
            ring.AddCircle(pt, reached ? 5.5f : 4.5f);
            dc.StrokePath(ring.ToPath(), reached ? tokens.Surface : tokens.BorderStrong, new Stroke(1.5f));
        }

        // Van marker pill at current progress
        dc.FillCircle(vanPoint, 13f, ArcColor.WithOpacity(activeColor, 0.18));
        dc.FillCircle(vanPoint, 8f, activeColor);
        dc.FillCircle(vanPoint, 3.2f, tokens.Surface);
    }

    private static Point EvalCubic(Point p0, Point p1, Point p2, Point p3, float t)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;
        float x = uuu * p0.X + 3f * uu * t * p1.X + 3f * u * tt * p2.X + ttt * p3.X;
        float y = uuu * p0.Y + 3f * uu * t * p1.Y + 3f * u * tt * p2.Y + ttt * p3.Y;
        return new Point(x, y);
    }
}
