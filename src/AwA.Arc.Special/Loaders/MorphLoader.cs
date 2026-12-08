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

/// <summary>Continuous 4-stroke loop shape for <see cref="MorphLoader"/>.</summary>
public enum MorphLoaderVariant
{
    Dots,
    Bars,
    Ring,
    Square,
}

/// <summary>Result state of <see cref="MorphLoader"/>.</summary>
public enum MorphLoaderStatus
{
    Loading,
    Success,
    Error,
}

/// <summary>
/// Four-stroke vector morphing loader: four continuous strokes animate as hopping Dots, equalizer Bars, a spinning
/// Ring, or a tumbling Square, then smoothly fold via springs into a Success checkmark or Error cross.
/// </summary>
public sealed partial class MorphLoader : Component
{
    private struct Seg
    {
        public float X1, Y1, X2, Y2;
    }

    private readonly Ref<Element> _canvasRef = new();
    private IDisposable? _timer;
    private double _phase;
    private double _morphT;
    private double _morphVel;
    private MorphLoaderStatus _lastStatus = MorphLoaderStatus.Loading;

    public MorphLoaderVariant Variant { get; set; } = MorphLoaderVariant.Dots;
    public MorphLoaderStatus Status { get; set; } = MorphLoaderStatus.Loading;
    public float Size { get; set; } = 44f;
    public float StrokeWidth { get; set; } = 3.2f;
    public string? Label { get; set; }
    public bool ShowLabel { get; set; } = true;
    public Color? Color { get; set; }
    public Action<MorphLoaderStatus>? OnStatusChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _lastStatus = Status;
        _morphT = Status == MorphLoaderStatus.Loading ? 0.0 : 1.0;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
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
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(25), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        var st = Status;
        if (st != _lastStatus)
        {
            _lastStatus = st;
            OnStatusChanged?.Invoke(st);
        }

        _phase += 0.025 * 3.8;
        double targetMorph = st == MorphLoaderStatus.Loading ? 0.0 : 1.0;
        bool springActive = ArcSpecialParts.StepSpring(ref _morphT, ref _morphVel, targetMorph, 0.025, ArcMotionPresets.Morph);

        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if ((st == MorphLoaderStatus.Loading || springActive) && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var status = Status;
        var variant = Variant;
        float size = Math.Clamp(Size, 20f, 128f);
        float strokeW = Math.Clamp(StrokeWidth, 1.5f, size * 0.16f);

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                ScheduleTick();
            }
            else
            {
                _morphT = status == MorphLoaderStatus.Loading ? 0.0 : 1.0;
            }
            return null;
        }, status, variant);

        Color baseCol = Color ?? tokens.Accent;
        Color targetCol = status switch
        {
            MorphLoaderStatus.Success => tokens.Success,
            MorphLoaderStatus.Error => tokens.Danger,
            _ => baseCol,
        };
        var surface = new DrawingSurface(ctx =>
        {
            float m = (float)Math.Clamp(_morphT, 0.0, 1.0);
            Color dcCol = ArcSpecialParts.LerpColor(baseCol, targetCol, m);
            DrawStrokes(ctx.DrawingContext, ctx.ContentBox, variant, status, _phase, m, strokeW, dcCol);
        })
        {
            Ref = _canvasRef,
            Width = size,
            Height = size,
            Style = FormattableString.Invariant($"width: {size:0.#}px; height: {size:0.#}px;"),
            Class = "block shrink-0",
        };
        surface.Attributes["data-slot"] = "arc-morph-loader-canvas";

        string statusLabel = Label ?? status switch
        {
            MorphLoaderStatus.Success => "Done",
            MorphLoaderStatus.Error => "Failed",
            _ => "Loading",
        };

        var children = new NodeList(2) { surface };
        if (ShowLabel && !string.IsNullOrEmpty(statusLabel))
        {
            children.Add(new UIText(statusLabel)
            {
                Class = ArcSpecialParts.Cn(
                    "text-xs font-medium",
                    status == MorphLoaderStatus.Success ? "text-success"
                        : status == MorphLoaderStatus.Error ? "text-danger"
                        : "text-secondary"),
            });
        }

        var root = new Div { Role = Role.Status, Children = children };
        root.Attributes["aria-label"] = statusLabel;

        return ArcSpecialParts.Style(
            root,
            "arc-morph-loader",
            "inline-flex flex-col items-center justify-center gap-1.5",
            Class,
            Rest);
    }

    private static void DrawStrokes(
        DrawingContext dc,
        Rect bounds,
        MorphLoaderVariant variant,
        MorphLoaderStatus status,
        double phase,
        float morph,
        float strokeWidth,
        Color color)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.34f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        Span<Seg> loopSegs = stackalloc Seg[4];
        for (int i = 0; i < 4; i++)
        {
            float fi = i;
            if (variant == MorphLoaderVariant.Dots)
            {
                float x = cx + (fi - 1.5f) * (r * 0.58f);
                float hop = MathF.Sin((float)(phase - fi * 0.65)) * r * 0.34f;
                loopSegs[i] = new Seg { X1 = x, Y1 = cy + hop, X2 = x, Y2 = cy + hop + 0.1f };
            }
            else if (variant == MorphLoaderVariant.Bars)
            {
                float x = cx + (fi - 1.5f) * (r * 0.55f);
                float hh = r * (0.28f + 0.52f * (0.5f + 0.5f * MathF.Sin((float)(phase - fi * 0.7))));
                loopSegs[i] = new Seg { X1 = x, Y1 = cy - hh, X2 = x, Y2 = cy + hh };
            }
            else if (variant == MorphLoaderVariant.Ring)
            {
                float a0 = (float)phase + fi * (MathF.PI * 0.5f);
                float a1 = a0 + 0.72f + 0.25f * MathF.Sin((float)phase * 1.3f);
                loopSegs[i] = new Seg
                {
                    X1 = cx + MathF.Cos(a0) * r,
                    Y1 = cy + MathF.Sin(a0) * r,
                    X2 = cx + MathF.Cos(a1) * r,
                    Y2 = cy + MathF.Sin(a1) * r,
                };
            }
            else
            {
                float rot = (float)(phase * 0.45);
                float a0 = rot + fi * (MathF.PI * 0.5f) + MathF.PI * 0.25f;
                float a1 = a0 + MathF.PI * 0.5f;
                float x0 = cx + MathF.Cos(a0) * r;
                float y0 = cy + MathF.Sin(a0) * r;
                float x1 = cx + MathF.Cos(a1) * r;
                float y1 = cy + MathF.Sin(a1) * r;
                loopSegs[i] = new Seg
                {
                    X1 = x0 + (x1 - x0) * 0.14f,
                    Y1 = y0 + (y1 - y0) * 0.14f,
                    X2 = x0 + (x1 - x0) * 0.86f,
                    Y2 = y0 + (y1 - y0) * 0.86f,
                };
            }
        }

        // Target resolved glyph segments (checkmark or cross)
        Span<Seg> targetSegs = stackalloc Seg[4];
        if (status == MorphLoaderStatus.Error)
        {
            float d = r * 0.72f;
            targetSegs[0] = new Seg { X1 = cx - d, Y1 = cy - d, X2 = cx, Y2 = cy };
            targetSegs[1] = new Seg { X1 = cx, Y1 = cy, X2 = cx + d, Y2 = cy + d };
            targetSegs[2] = new Seg { X1 = cx + d, Y1 = cy - d, X2 = cx, Y2 = cy };
            targetSegs[3] = new Seg { X1 = cx, Y1 = cy, X2 = cx - d, Y2 = cy + d };
        }
        else
        {
            // Checkmark folded from 4 continuous strokes
            Point p0 = new(cx - r * 0.78f, cy + r * 0.04f);
            Point p1 = new(cx - r * 0.20f, cy + r * 0.62f);
            Point p2 = new(cx + r * 0.84f, cy - r * 0.54f);
            Point m01 = new((p0.X + p1.X) * 0.5f, (p0.Y + p1.Y) * 0.5f);
            Point m12 = new((p1.X + p2.X) * 0.5f, (p1.Y + p2.Y) * 0.5f);
            targetSegs[0] = new Seg { X1 = p0.X, Y1 = p0.Y, X2 = m01.X, Y2 = m01.Y };
            targetSegs[1] = new Seg { X1 = m01.X, Y1 = m01.Y, X2 = p1.X, Y2 = p1.Y };
            targetSegs[2] = new Seg { X1 = p1.X, Y1 = p1.Y, X2 = m12.X, Y2 = m12.Y };
            targetSegs[3] = new Seg { X1 = m12.X, Y1 = m12.Y, X2 = p2.X, Y2 = p2.Y };
        }

        for (int i = 0; i < 4; i++)
        {
            float x1 = loopSegs[i].X1 + (targetSegs[i].X1 - loopSegs[i].X1) * morph;
            float y1 = loopSegs[i].Y1 + (targetSegs[i].Y1 - loopSegs[i].Y1) * morph;
            float x2 = loopSegs[i].X2 + (targetSegs[i].X2 - loopSegs[i].X2) * morph;
            float y2 = loopSegs[i].Y2 + (targetSegs[i].Y2 - loopSegs[i].Y2) * morph;
            dc.DrawLine(new Point(x1, y1), new Point(x2, y2), color, stroke);
        }
    }
}
