using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Skeleton-to-content morphing region: while loading, size-matched shimmer blocks breathe smoothly; when resolved,
/// each block crossfades and spring-scales into crisp real content in staggered reading order.
/// </summary>
public sealed partial class SkeletonMorph : Component
{
    private readonly Ref<Element> _customRef = new();
    private readonly Ref<Element> _row0Ref = new();
    private readonly Ref<Element> _row1Ref = new();
    private readonly Ref<Element> _row2Ref = new();
    private readonly State<int> _resolveTick = new(0);
    private readonly State<bool> _internalLoading = new(true);
    private IDisposable? _timer;
    private double _shimmerPhase;
    private double _resolveProgress;
    private bool _lastLoading = true;
    private bool _initialized;

    public bool? IsLoading { get; set; }
    public bool DefaultLoading { get; set; } = true;
    public string LoadingLabel { get; set; } = "Loading workspace...";
    public int StaggerMs { get; set; } = 70;
    public bool ShowToggle { get; set; } = true;
    public Node? Content { get; set; }
    public Action? OnResolved { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        bool loading = IsLoading ?? DefaultLoading;
        _internalLoading.Value = loading;
        _lastLoading = loading;
        _resolveProgress = loading ? 0.0 : 1.0;
        _initialized = true;
        if (loading && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        bool loading = IsLoading ?? _internalLoading.Peek();
        bool keepGoing = false;
        if (loading)
        {
            _shimmerPhase = (_shimmerPhase + 0.033 * 0.9) % 1.0;
            _resolveProgress = 0.0;
            keepGoing = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
            InvalidateSkeletons();
        }
        else if (_resolveProgress < 1.0)
        {
            double dur = Math.Max(0.28, (StaggerMs * 4 + 260) / 1000.0);
            _resolveProgress = Math.Min(1.0, _resolveProgress + 0.033 / dur);
            keepGoing = _resolveProgress < 1.0;
            _resolveTick.Value = _resolveTick.Peek() + 1;
            InvalidateSkeletons();
            if (!keepGoing)
            {
                OnResolved?.Invoke();
            }
        }

        if (keepGoing) ScheduleTick();
    }

    private void InvalidateSkeletons()
    {
        (_customRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_row0Ref.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_row1Ref.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_row2Ref.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ToggleLoading()
    {
        bool next = !_internalLoading.Peek();
        _internalLoading.Value = next;
        _lastLoading = next;
        if (next)
        {
            _resolveProgress = 0.0;
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) ScheduleTick();
        }
        else if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _resolveProgress = 1.0;
            OnResolved?.Invoke();
        }
        else
        {
            _resolveProgress = 0.0;
            ScheduleTick();
        }
        InvalidateSkeletons();
    }

    protected override Node Build()
    {
        _ = _resolveTick.Value;
        bool loading = IsLoading ?? (_initialized ? _internalLoading.Value : DefaultLoading);

        UseEffect(() =>
        {
            if (loading != _lastLoading)
            {
                _lastLoading = loading;
                if (loading)
                {
                    _resolveProgress = 0.0;
                    if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) ScheduleTick();
                }
                else if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
                {
                    _resolveProgress = 1.0;
                    OnResolved?.Invoke();
                }
                else
                {
                    _resolveProgress = 0.0;
                    ScheduleTick();
                }
            }
            return null;
        }, loading);

        double progress = loading ? 0.0 : _resolveProgress;

        Node body;
        if (Content is not null)
        {
            double contentAlpha = loading ? 0.0 : Math.Clamp(progress, 0.0, 1.0);
            body = new Div
            {
                Class = "relative min-h-[120px]",
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"opacity: {contentAlpha:0.###}; transform: translateY({(1.0 - contentAlpha) * 6.0:0.##}px);"),
                        Children = [Content],
                    },
                    loading
                        ? new DrawingSurface(ctx => DrawSkeletonBlocks(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, (float)_shimmerPhase))
                        {
                            Ref = _customRef,
                            Width = 320f,
                            Height = 120f,
                            Style = "width: 100%; height: 120px;",
                            Class = "absolute inset-0 block pointer-events-none",
                        }
                        : new Div(),
                ],
            };
        }
        else
        {
            body = new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    BuildMorphRow(0, progress, loading, _row0Ref,
                        new Div
                        {
                            Class = "flex items-center gap-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = "size-10 rounded-pill bg-accent-subtle text-accent flex items-center justify-center shrink-0",
                                    Children = [ArcSpecialParts.Glyph(ArcIcons.Layers, "size-5")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new UIText("Nimbus Telemetry Cluster") { Class = "text-sm font-semibold text-foreground truncate" },
                                        new UIText("us-west-2 · 14 active replicas") { Class = "text-xs text-secondary truncate" },
                                    ],
                                },
                            ],
                        }, 44f),
                    BuildMorphRow(1, progress, loading, _row1Ref,
                        new UIText("P99 latency dropped 28% after switching prefix cache warming to rolling epochs.")
                        {
                            Class = "text-xs leading-relaxed text-secondary",
                        }, 36f),
                    BuildMorphRow(2, progress, loading, _row2Ref,
                        new Div
                        {
                            Class = "grid grid-cols-3 gap-2",
                            Children =
                            [
                                MakeChip("Uptime", "99.98%"),
                                MakeChip("Cache hit", "91.4%"),
                                MakeChip("Throughput", "4.2k/s"),
                            ],
                        }, 46f),
                ],
            };
        }

        var children = new NodeList(2);
        if (ShowToggle && !IsLoading.HasValue)
        {
            var toggleBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ToggleLoading(),
                Children =
                [
                    ArcSpecialParts.Glyph(loading ? ArcIcons.Sparkles : ArcIcons.RefreshCw, "size-3.5 text-accent"),
                    new UIText(loading ? "Resolve content" : "Show skeleton"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-skeleton-morph-toggle";

            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 pb-2 border-b border-border-subtle",
                Children =
                [
                    new Span(loading ? LoadingLabel : "Loaded")
                    {
                        Class = ArcSpecialParts.Cn("text-xs font-medium", loading ? "text-muted" : "text-success"),
                    },
                    toggleBtn,
                ],
            });
        }
        children.Add(body);

        var root = new Div { Children = children };
        root.Attributes["aria-busy"] = loading ? "true" : "false";
        root.Attributes["data-loading"] = loading ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-skeleton-morph",
            "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting max-w-md",
            Class,
            Rest);
    }

    private Div BuildMorphRow(
        int blockIdx,
        double progress,
        bool loading,
        Ref<Element> surfaceRef,
        Node realContent,
        float skelHeight)
    {
        double start = blockIdx * 0.22;
        double local = loading ? 0.0 : Math.Clamp((progress - start) / 0.52, 0.0, 1.0);
        double skelOpacity = 1.0 - local;

        var overlay = skelOpacity > 0.02
            ? new DrawingSurface(ctx => DrawSingleSkeleton(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, (float)_shimmerPhase, (float)skelOpacity, blockIdx == 0))
            {
                Ref = surfaceRef,
                Width = 320f,
                Height = skelHeight,
                Style = FormattableString.Invariant($"width: 100%; height: {skelHeight:0}px;"),
                Class = "pointer-events-none absolute inset-0 block",
            }
            : null;

        var list = new NodeList(2)
        {
            new Div
            {
                Style = FormattableString.Invariant($"opacity: {local:0.###}; transform: scale({0.97 + 0.03 * local:0.###});"),
                Children = [realContent],
            },
        };
        if (overlay is not null) list.Add(overlay);

        return new Div { Class = "relative", Children = list };
    }

    private static Div MakeChip(string label, string val)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-2.5 py-1.5",
            Children =
            [
                new UIText(label) { Class = "text-[10px] text-muted" },
                new UIText(val) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static void DrawSingleSkeleton(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, float shimmer, float opacity, bool withAvatar)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        Color baseFill = ArcSpecialParts.WithAlpha(tokens.ControlTrack, opacity * 0.85f);
        Color glow = ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, opacity * 0.7f);
        float sweepX = -w * 0.3f + shimmer * w * 1.6f;

        if (withAvatar)
        {
            ArcSpecialParts.DrawCircle(dc, 20f, h * 0.5f, 18f, baseFill);
            dc.FillRoundRect(new RoundRect(new Rect(50f, 6f, MathF.Max(40f, w * 0.52f), 12f), 6f), baseFill);
            dc.FillRoundRect(new RoundRect(new Rect(50f, 24f, MathF.Max(30f, w * 0.34f), 10f), 5f), baseFill);
        }
        else
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 4f, w, MathF.Max(12f, h * 0.42f)), 7f), baseFill);
            dc.FillRoundRect(new RoundRect(new Rect(0f, h * 0.58f, w * 0.72f, MathF.Max(10f, h * 0.32f)), 6f), baseFill);
        }

        // Diagonal shimmer highlight band
        var band = new Rect(Math.Clamp(sweepX, 0f, w), 0f, MathF.Min(54f, MathF.Max(0f, w - sweepX)), h);
        if (band.Width > 2f)
        {
            dc.FillRoundRect(new RoundRect(band, 8f), glow);
        }
    }

    private static void DrawSkeletonBlocks(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, float shimmer)
    {
        float w = bounds.Width;
        Color baseFill = ArcSpecialParts.WithAlpha(tokens.ControlTrack, 0.85f);
        dc.FillRoundRect(new RoundRect(new Rect(0f, 4f, w * 0.55f, 18f), 8f), baseFill);
        dc.FillRoundRect(new RoundRect(new Rect(0f, 34f, w, 14f), 7f), baseFill);
        dc.FillRoundRect(new RoundRect(new Rect(0f, 58f, w * 0.82f, 14f), 7f), baseFill);
        dc.FillRoundRect(new RoundRect(new Rect(0f, 84f, w * 0.4f, 24f), 12f), baseFill);

        float sx = -40f + shimmer * (w + 80f);
        dc.FillRoundRect(new RoundRect(new Rect(Math.Clamp(sx, 0f, w), 0f, 48f, bounds.Height), 8f),
            ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.55f));
    }
}
