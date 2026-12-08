using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Generation reveal lifecycle state for <see cref="ImageReveal"/>.</summary>
public enum ImageRevealStatus
{
    Idle = 0,
    Queued = 1,
    Generating = 2,
    Complete = 3,
    Error = 4,
}

/// <summary>
/// Progressive AI image diffusion reveal canvas: renders a soft coarse preview and fine grain below a
/// sweeping focus band, sharpens top-to-bottom into crisp artwork, sweeps a completion sheen, and shows
/// a floating progress ring pill with step count.
/// </summary>
public sealed partial class ImageReveal : Component
{
    private readonly State<ImageRevealStatus> _simStatus = new(ImageRevealStatus.Queued);
    private readonly State<float> _simProgress = new(0f);
    private readonly State<float> _sheen = new(-1f);
    private readonly State<float> _shimmerPhase = new(0f);
    private readonly State<bool> _paused = new(false);

    private IDisposable? _timer;
    private double _phaseTime;

    /// <summary>Explicit status. Leave null to run the built-in simulated diffusion reveal.</summary>
    public ImageRevealStatus? Status { get; set; }

    /// <summary>Explicit reveal progress from 0 to 1 when driving externally.</summary>
    public float? Progress { get; set; }

    /// <summary>Total diffusion denoising steps shown in the pill.</summary>
    public int Steps { get; set; } = 28;

    /// <summary>Canvas width / height ratio.</summary>
    public float AspectRatio { get; set; } = 16f / 10f;

    /// <summary>Artwork color palette seed.</summary>
    public int Seed { get; set; } = 42;

    /// <summary>Label shown while queued.</summary>
    public string QueueLabel { get; set; } = "Queued in GPU pool...";

    /// <summary>Message shown when <see cref="Status"/> is <see cref="ImageRevealStatus.Error"/>.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Shows the floating progress pill with circular ring and step counter.</summary>
    public bool ShowsProgress { get; set; } = true;

    /// <summary>Sweeps a light sheen across the canvas upon completion.</summary>
    public bool ShowsSheen { get; set; } = true;

    /// <summary>Automatically starts the reveal animation on mount.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Loops the simulated reveal continuously.</summary>
    public bool IsLooping { get; set; } = true;

    /// <summary>Invoked when reveal status changes.</summary>
    public Action<ImageRevealStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked when a reveal finishes.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Invoked when the user clicks Retry or Replay.</summary>
    public Action? OnRetry { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (Status is null && AutoPlay)
        {
            RestartSimulation();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void RestartSimulation()
    {
        _timer?.Dispose();
        _timer = null;
        _phaseTime = 0;
        _sheen.Value = -1f;
        _simProgress.Value = 0f;
        SetSimStatus(ImageRevealStatus.Queued);
        EnsureLoop();
    }

    private void SetSimStatus(ImageRevealStatus next)
    {
        if (_simStatus.Peek() == next) return;
        _simStatus.Value = next;
        OnStatusChanged?.Invoke(next);
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(36), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            if (!_paused.Peek() && Status is null)
            {
                const double dt = 0.036;
                _phaseTime += dt;
                _shimmerPhase.Value = (_shimmerPhase.Peek() + (float)dt * 0.7f) % 1f;

                var st = _simStatus.Peek();
                if (st == ImageRevealStatus.Queued)
                {
                    if (_phaseTime >= 0.75)
                    {
                        _phaseTime = 0;
                        SetSimStatus(ImageRevealStatus.Generating);
                    }
                }
                else if (st == ImageRevealStatus.Generating)
                {
                    float nextP = Math.Clamp((float)(_phaseTime / 2.6), 0f, 1f);
                    _simProgress.Value = nextP;
                    if (nextP >= 1f)
                    {
                        _phaseTime = 0;
                        _sheen.Value = ShowsSheen ? 0f : -1f;
                        SetSimStatus(ImageRevealStatus.Complete);
                        OnCompleted?.Invoke();
                    }
                }
                else if (st == ImageRevealStatus.Complete)
                {
                    float sh = _sheen.Peek();
                    if (sh >= 0f)
                    {
                        float nextSh = sh + (float)dt * 1.45f;
                        _sheen.Value = nextSh >= 1f ? -1f : nextSh;
                    }
                    if (IsLooping && _phaseTime >= 2.2)
                    {
                        _phaseTime = 0;
                        _simProgress.Value = 0f;
                        _sheen.Value = -1f;
                        SetSimStatus(ImageRevealStatus.Queued);
                    }
                }
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var status = Status ?? _simStatus.Value;
        float progress = Progress.HasValue ? Math.Clamp(Progress.Value, 0f, 1f) : _simProgress.Value;
        if (status == ImageRevealStatus.Complete) progress = 1f;
        float sheen = _sheen.Value;
        float shimmer = _shimmerPhase.Value;
        bool paused = _paused.Value;
        int totalSteps = Math.Max(1, Steps);
        int currentStep = Math.Clamp((int)MathF.Round(progress * totalSteps), 0, totalSteps);

        float width = 460f;
        float height = Math.Clamp(width / Math.Max(0.5f, AspectRatio), 170f, 340f);
        int seed = Seed;
        Color c1 = ArcSpecialAiParts.SeriesColor(tokens, seed % 6);
        Color c2 = ArcSpecialAiParts.SeriesColor(tokens, (seed + 1) % 6);
        Color c3 = ArcSpecialAiParts.SeriesColor(tokens, (seed + 3) % 6);

        var canvas = new PaintSurface((dc, rect) =>
        {
            float w = rect.Width;
            float h = rect.Height;
            dc.Save();
            dc.ClipRoundRect(new RoundRect(rect, 14f));
            dc.FillRect(rect, tokens.SurfaceMuted);

            if (status == ImageRevealStatus.Queued)
            {
                float sx = -w * 0.5f + shimmer * w * 1.6f;
                var shimGrad = new LinearGradientBrush(
                    new Point(sx, 0),
                    new Point(sx + w * 0.5f, h * 0.35f),
                    [
                        new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0f)),
                        new GradientStop(0.5f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.08f)),
                        new GradientStop(1f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0f)),
                    ]);
                dc.FillRect(rect, shimGrad);
            }
            else if (status is ImageRevealStatus.Generating or ImageRevealStatus.Complete)
            {
                // Sharp target artwork
                var sky = new LinearGradientBrush(
                    new Point(0, 0),
                    new Point(w, h),
                    [
                        new GradientStop(0f, ArcSpecialAiParts.WithAlpha(c1, 0.65f)),
                        new GradientStop(0.5f, ArcSpecialAiParts.WithAlpha(c2, 0.52f)),
                        new GradientStop(1f, ArcSpecialAiParts.WithAlpha(c3, 0.72f)),
                    ]);
                dc.FillRect(rect, sky);

                // Focal glow & layered ridges
                dc.FillCircle(new Point(w * 0.68f, h * 0.3f), MathF.Min(w, h) * 0.28f,
                    new RadialGradientBrush(
                        new Point(w * 0.68f, h * 0.3f),
                        MathF.Min(w, h) * 0.28f,
                        [
                            new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0.95f)),
                            new GradientStop(1f, ArcSpecialAiParts.WithAlpha(c2, 0f)),
                        ]));

                for (int ridge = 0; ridge < 3; ridge++)
                {
                    float by = h * (0.52f + ridge * 0.14f);
                    var pb = new PathBuilder();
                    pb.MoveTo(0, h).LineTo(0, by);
                    for (int i = 1; i <= 12; i++)
                    {
                        float u = i / 12f;
                        float y = by - MathF.Sin(u * MathF.PI * (1.4f + ridge * 0.5f) + seed * 0.2f + ridge) * (h * 0.14f);
                        pb.LineTo(u * w, y);
                    }
                    pb.LineTo(w, h).Close();
                    dc.FillPath(pb.ToPath(), ArcSpecialAiParts.WithAlpha(ridge == 2 ? c3 : c1, 0.4f + ridge * 0.22f));
                }

                // Soft coarse diffusion cells & feathered focus band below the reveal line
                if (progress < 0.999f)
                {
                    float bandH = h * 0.22f;
                    float bandTop = progress * (h + bandH) - bandH;
                    float veilTop = Math.Max(0f, bandTop);

                    // Soft misty veil + coarse color blocks below band
                    const int cols = 12;
                    const int rows = 8;
                    float cw = w / cols;
                    float ch = h / rows;
                    for (int r = 0; r < rows; r++)
                    {
                        float ry = r * ch;
                        if (ry + ch < veilTop) continue;
                        float factor = Math.Clamp((ry - veilTop) / Math.Max(1f, bandH), 0f, 1f);
                        for (int col = 0; col < cols; col++)
                        {
                            Color cellColor = ((r + col + seed) % 3) switch
                            {
                                0 => c1,
                                1 => c2,
                                _ => c3,
                            };
                            dc.FillRect(
                                new Rect(col * cw, ry, cw + 0.5f, ch + 0.5f),
                                ArcSpecialAiParts.WithAlpha(cellColor, 0.52f * factor));
                        }
                    }

                    // Feathered sweep band
                    var bandGrad = new LinearGradientBrush(
                        new Point(0, bandTop),
                        new Point(0, bandTop + bandH),
                        [
                            new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0f)),
                            new GradientStop(0.45f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0.32f)),
                            new GradientStop(1f, ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, 0.72f)),
                        ]);
                    dc.FillRect(new Rect(0, bandTop, w, bandH), bandGrad);
                }

                // Completion sheen
                if (sheen >= 0f && sheen < 1f)
                {
                    float sheenW = w * 0.45f;
                    float sx = -sheenW + (w + sheenW) * sheen;
                    float alpha = MathF.Sin(MathF.PI * sheen) * 0.36f;
                    var sheenGrad = new LinearGradientBrush(
                        new Point(sx, 0),
                        new Point(sx + sheenW, h * 0.6f),
                        [
                            new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0f)),
                            new GradientStop(0.5f, ArcSpecialAiParts.WithAlpha(tokens.Surface, alpha)),
                            new GradientStop(1f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0f)),
                        ]);
                    dc.FillRect(rect, sheenGrad);
                }
            }

            dc.Restore();
        })
        {
            Width = width,
            Height = height,
            Class = "w-full rounded-panel",
        };
        canvas.Attributes["data-slot"] = "arc-image-reveal-canvas";

        // Progress ring icon
        var ring = new PaintSurface((dc, rect) =>
        {
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.5f;
            float r = MathF.Min(cx, cy) - 2f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.16f), new Stroke(2f));
            if (progress > 0.01f)
            {
                var pb = new PathBuilder();
                int segs = Math.Max(4, (int)(progress * 28));
                for (int i = 0; i <= segs; i++)
                {
                    float a = -MathF.PI * 0.5f + (progress * 2f * MathF.PI) * (i / (float)segs);
                    float px = cx + MathF.Cos(a) * r;
                    float py = cy + MathF.Sin(a) * r;
                    if (i == 0) pb.MoveTo(px, py);
                    else pb.LineTo(px, py);
                }
                dc.StrokePath(pb.ToPath(), tokens.Accent, new Stroke(2f, StrokeCap.Round));
            }
        })
        {
            Width = 18f,
            Height = 18f,
            Class = "shrink-0",
        };

        string pillText = status switch
        {
            ImageRevealStatus.Queued => QueueLabel,
            ImageRevealStatus.Generating => FormattableString.Invariant($"Step {currentStep}/{totalSteps} · {(int)(progress * 100)}%"),
            ImageRevealStatus.Complete => FormattableString.Invariant($"Ready · {totalSteps} steps"),
            ImageRevealStatus.Error => ErrorMessage ?? "Generation failed",
            _ => "Idle",
        };

        var controls = new NodeList();
        if (Status is null)
        {
            var pauseBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => _paused.Value = !_paused.Peek(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3 shrink-0"),
                    new UIText(paused ? "Resume" : "Pause"),
                ],
            };
            pauseBtn.Attributes["data-slot"] = "arc-image-reveal-pause";
            controls.Add(pauseBtn);
        }

        var replayBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                OnRetry?.Invoke();
                if (Status is null) RestartSimulation();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"),
                new UIText(status == ImageRevealStatus.Error ? "Retry" : "Replay"),
            ],
        };
        replayBtn.Attributes["data-slot"] = status == ImageRevealStatus.Error ? "arc-image-reveal-retry" : "arc-image-reveal-replay";
        controls.Add(replayBtn);

        var rootChildren = new NodeList { canvas };
        if (ShowsProgress)
        {
            var footer = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 pt-1",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-2 rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-1 text-xs font-medium text-secondary tabular-nums",
                        Children =
                        [
                            status == ImageRevealStatus.Error
                                ? ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 text-danger")
                                : status == ImageRevealStatus.Complete
                                    ? ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 shrink-0 text-success")
                                    : ring,
                            new UIText(pillText),
                        ],
                    },
                    new Div { Class = "flex items-center gap-1.5", Children = controls },
                ],
            };
            footer.Attributes["data-slot"] = "arc-image-reveal-pill";
            rootChildren.Add(footer);
        }

        var root = new Div { Children = rootChildren };
        return ArcSpecialAiParts.Style(
            root,
            "arc-image-reveal",
            "flex w-full max-w-xl flex-col gap-2.5 rounded-surface border border-border bg-surface p-3.5 shadow-resting",
            Class,
            Rest);
    }
}
