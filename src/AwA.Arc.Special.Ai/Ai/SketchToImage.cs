using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Stage of the <see cref="SketchToImage"/> painting progression.</summary>
public enum SketchToImageStatus
{
    Idle,
    Sketching,
    Blocking,
    Refining,
    Done,
}

/// <summary>Ink tone used for sketch lines in <see cref="SketchToImage"/>.</summary>
public enum SketchToImageTone
{
    Accent,
    Neutral,
}

/// <summary>
/// Animated sketch-to-image generation canvas that draws pencil linework stroke by stroke,
/// blocks in flat watercolor regions, refines light and atmosphere, and resolves to the finished artwork.
/// </summary>
public sealed partial class SketchToImage : Component
{
    private readonly State<double> _progress = new(0.68);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;

    public string Prompt { get; set; } = "A sunlit alpine cabin beside a still mountain lake at dawn";
    public SketchToImageStatus? Status { get; set; }
    public SketchToImageTone Tone { get; set; } = SketchToImageTone.Accent;
    public bool AutoPlay { get; set; } = true;
    public bool Loop { get; set; } = true;
    public float CanvasWidth { get; set; } = 360f;
    public float CanvasHeight { get; set; } = 240f;
    public Action<SketchToImageStatus>? OnStageChanged { get; set; }
    public Action? OnReplay { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        bool playing = AutoPlay && _playing.Value && Status is null;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            var clock = Root?.Clock;
            if (!playing || !fullMotion || clock is null) return null;

            void Tick()
            {
                double next = _progress.Peek() + 0.012;
                if (next >= 1.0)
                {
                    if (Loop) next = 0.0;
                    else
                    {
                        _progress.Value = 1.0;
                        _playing.Value = false;
                        return;
                    }
                }
                _progress.Value = next;
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(48), Tick);
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(48), Tick);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, playing, fullMotion, Loop);

        double t = Status.HasValue ? ProgressForStatus(Status.Value) : Math.Clamp(_progress.Value, 0.0, 1.0);
        var stage = Status ?? StageForProgress(t);
        float w = MathF.Max(220f, CanvasWidth);
        float h = MathF.Max(140f, CanvasHeight);
        Color ink = Tone == SketchToImageTone.Neutral ? tokens.Foreground : tokens.Accent;

        var surface = new PaintSurface((dc, rect) => DrawScene(dc, rect, (float)t, tokens, ink))
        {
            Width = w,
            Height = h,
            Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px;"),
            Class = "block rounded-control border border-border-subtle overflow-hidden",
        };
        surface.Attributes["data-slot"] = "arc-sketch-to-image-canvas";

        (AwAUI.Svg.SvgDocument stageIcon, string stageLabel) = stage switch
        {
            SketchToImageStatus.Idle => (ArcIcons.Image, "Waiting"),
            SketchToImageStatus.Sketching => (ArcIcons.PenLine, "Sketching contours"),
            SketchToImageStatus.Blocking => (ArcIcons.Eraser, "Blocking color"),
            SketchToImageStatus.Refining => (ArcIcons.Sparkles, "Refining light"),
            _ => (ArcIcons.CircleCheck, "Finished"),
        };

        int pct = (int)Math.Round(t * 100.0);

        var playBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control border border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _playing.Value = !_playing.Peek(),
            Children = [ArcSpecialAiParts.Glyph(_playing.Value ? ArcIcons.Pause : ArcIcons.Play, "size-3.5")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["aria-label"] = _playing.Value ? "Pause preview" : "Play preview";
        playBtn.Attributes["data-slot"] = "arc-sketch-to-image-toggle";

        var replayBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _progress.Value = 0.0;
                _playing.Value = true;
                OnStageChanged?.Invoke(SketchToImageStatus.Sketching);
                OnReplay?.Invoke();
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Replay")],
        };
        replayBtn.Attributes["type"] = "button";
        replayBtn.Attributes["data-slot"] = "arc-sketch-to-image-replay";

        var stageRow = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-xs font-medium text-foreground",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(stageIcon, "size-3.5 shrink-0 text-accent"),
                        new UIText(stageLabel),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{pct}%")) { Class = "text-[11px] font-medium tabular-nums text-muted" },
                        playBtn,
                        replayBtn,
                    ],
                },
            ],
        };

        var progressBar = new Div
        {
            Class = "h-1.5 w-full overflow-hidden rounded-pill bg-control-track",
            Children =
            [
                new Div
                {
                    Class = "h-full rounded-pill bg-accent",
                    Style = FormattableString.Invariant($"width: {pct}%;"),
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    surface,
                    progressBar,
                    stageRow,
                    new UIText(Prompt) { Class = "text-xs text-muted leading-snug" },
                ],
            },
            "arc-sketch-to-image",
            "inline-flex flex-col gap-2.5 rounded-panel border border-border bg-surface p-3.5 shadow-resting",
            Class,
            Rest);
    }

    private static void DrawScene(DrawingContext dc, Rect rect, float t, ArcDesignTokens tokens, Color ink)
    {
        float w = rect.Width;
        float h = rect.Height;
        dc.FillRect(rect, tokens.SurfaceMuted);

        float sketchT = Math.Clamp(t / 0.35f, 0f, 1f);
        float blockT = Math.Clamp((t - 0.30f) / 0.35f, 0f, 1f);
        float refineT = Math.Clamp((t - 0.62f) / 0.38f, 0f, 1f);

        // Paper dot grid in early stage
        if (refineT < 0.9f)
        {
            Color grid = ArcSpecialAiParts.WithAlpha(tokens.Border, 0.45f * (1f - refineT));
            for (float gx = 16f; gx < w; gx += 20f)
            {
                for (float gy = 16f; gy < h; gy += 20f)
                {
                    ArcSpecialAiParts.DrawCircle(dc, rect.Left + gx, rect.Top + gy, 0.9f, grid);
                }
            }
        }

        // Blocking regions: sky, lake, mountains, cabin
        if (blockT > 0.01f)
        {
            float skyA = Math.Clamp(blockT * 1.4f, 0f, 1f);
            Color sky = ArcSpecialAiParts.WithAlpha(tokens.Series1, 0.22f + 0.18f * refineT);
            dc.FillRect(new Rect(rect.Left, rect.Top, w * skyA, h * 0.62f), sky);

            float lakeA = Math.Clamp((blockT - 0.15f) * 1.4f, 0f, 1f);
            Color lake = ArcSpecialAiParts.WithAlpha(tokens.Series2, 0.26f + 0.22f * refineT);
            dc.FillRect(new Rect(rect.Left, rect.Top + h * 0.62f, w * lakeA, h * 0.38f), lake);

            float mtnA = Math.Clamp((blockT - 0.28f) * 1.5f, 0f, 1f);
            if (mtnA > 0f)
            {
                var farMtn = new PathBuilder();
                farMtn.MoveTo(rect.Left, rect.Top + h * 0.62f);
                farMtn.LineTo(rect.Left + w * 0.28f, rect.Top + h * 0.24f);
                farMtn.LineTo(rect.Left + w * 0.56f, rect.Top + h * 0.62f);
                farMtn.Close();
                dc.FillPath(farMtn.ToPath(), ArcSpecialAiParts.WithAlpha(tokens.Series3, 0.42f * mtnA));

                var nearMtn = new PathBuilder();
                nearMtn.MoveTo(rect.Left + w * 0.36f, rect.Top + h * 0.62f);
                nearMtn.LineTo(rect.Left + w * 0.68f, rect.Top + h * 0.18f);
                nearMtn.LineTo(rect.Left + w, rect.Top + h * 0.62f);
                nearMtn.Close();
                dc.FillPath(nearMtn.ToPath(), ArcSpecialAiParts.WithAlpha(tokens.Accent, (0.34f + 0.22f * refineT) * mtnA));
            }

            float cabinA = Math.Clamp((blockT - 0.55f) * 2.2f, 0f, 1f);
            if (cabinA > 0f)
            {
                dc.FillRoundRect(
                    new RoundRect(new Rect(rect.Left + w * 0.16f, rect.Top + h * 0.50f, w * 0.16f, h * 0.13f), 3f),
                    ArcSpecialAiParts.WithAlpha(tokens.Warning, (0.55f + 0.3f * refineT) * cabinA));
            }
        }

        // Refining pass: warm sunrise glow, snow peaks, lake ripples
        if (refineT > 0.01f)
        {
            float sunX = rect.Left + w * 0.80f;
            float sunY = rect.Top + h * 0.20f;
            ArcSpecialAiParts.DrawCircle(dc, sunX, sunY, 34f * refineT, ArcSpecialAiParts.WithAlpha(tokens.Warning, 0.16f * refineT));
            ArcSpecialAiParts.DrawCircle(dc, sunX, sunY, 16f, ArcSpecialAiParts.WithAlpha(tokens.Warning, 0.85f * refineT));

            var rippleStroke = new Stroke(1.4f, StrokeCap.Round, StrokeJoin.Round);
            Color ripple = ArcSpecialAiParts.WithAlpha(tokens.Surface, 0.55f * refineT);
            for (int r = 0; r < 4; r++)
            {
                float ry = rect.Top + h * (0.69f + r * 0.07f);
                float rx = rect.Left + w * (0.66f - r * 0.04f);
                dc.DrawLine(new Point(rx, ry), new Point(rx + w * (0.20f - r * 0.02f), ry), ripple, rippleStroke);
            }
        }

        // Pencil contour lines that fade smoothly once finished
        float lineAlpha = Math.Clamp(1f - refineT * 0.72f, 0.22f, 1f);
        var pencil = new Stroke(1.6f, StrokeCap.Round, StrokeJoin.Round);
        Color pencilColor = ArcSpecialAiParts.WithAlpha(ink, lineAlpha);

        if (sketchT > 0.02f)
        {
            float horizonW = w * Math.Clamp(sketchT * 2.4f, 0f, 1f);
            dc.DrawLine(new Point(rect.Left, rect.Top + h * 0.62f), new Point(rect.Left + horizonW, rect.Top + h * 0.62f), pencilColor, pencil);
        }
        if (sketchT > 0.25f)
        {
            var mtnPath = new PathBuilder();
            mtnPath.MoveTo(rect.Left + w * 0.04f, rect.Top + h * 0.62f);
            mtnPath.LineTo(rect.Left + w * 0.28f, rect.Top + h * 0.24f);
            mtnPath.LineTo(rect.Left + w * 0.48f, rect.Top + h * 0.52f);
            mtnPath.LineTo(rect.Left + w * 0.68f, rect.Top + h * 0.18f);
            mtnPath.LineTo(rect.Left + w * 0.96f, rect.Top + h * 0.62f);
            dc.StrokePath(mtnPath.ToPath(), pencilColor, pencil);
        }
        if (sketchT > 0.58f)
        {
            var cabin = new PathBuilder();
            cabin.MoveTo(rect.Left + w * 0.14f, rect.Top + h * 0.50f);
            cabin.LineTo(rect.Left + w * 0.24f, rect.Top + h * 0.41f);
            cabin.LineTo(rect.Left + w * 0.34f, rect.Top + h * 0.50f);
            cabin.MoveTo(rect.Left + w * 0.16f, rect.Top + h * 0.50f);
            cabin.LineTo(rect.Left + w * 0.16f, rect.Top + h * 0.63f);
            cabin.LineTo(rect.Left + w * 0.32f, rect.Top + h * 0.63f);
            cabin.LineTo(rect.Left + w * 0.32f, rect.Top + h * 0.50f);
            dc.StrokePath(cabin.ToPath(), pencilColor, pencil);
        }

        // Animated moving pen / brush tip while actively drawing
        if (t > 0.02f && t < 0.70f)
        {
            float tipX = rect.Left + w * (0.12f + 0.76f * (t / 0.70f));
            float tipY = rect.Top + h * (0.48f - 0.18f * MathF.Sin(t * MathF.PI * 6f));
            ArcSpecialAiParts.DrawCircle(dc, tipX, tipY, 7f, ArcSpecialAiParts.WithAlpha(ink, 0.22f));
            ArcSpecialAiParts.DrawCircle(dc, tipX, tipY, 3.2f, ink);
        }
    }

    private static SketchToImageStatus StageForProgress(double t) => t switch
    {
        <= 0.01 => SketchToImageStatus.Idle,
        < 0.35 => SketchToImageStatus.Sketching,
        < 0.66 => SketchToImageStatus.Blocking,
        < 0.96 => SketchToImageStatus.Refining,
        _ => SketchToImageStatus.Done,
    };

    private static double ProgressForStatus(SketchToImageStatus status) => status switch
    {
        SketchToImageStatus.Idle => 0.0,
        SketchToImageStatus.Sketching => 0.22,
        SketchToImageStatus.Blocking => 0.52,
        SketchToImageStatus.Refining => 0.82,
        _ => 1.0,
    };
}
