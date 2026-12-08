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

/// <summary>Animated wave/fill pattern of <see cref="DotMatrixLoader"/>.</summary>
public enum DotMatrixLoaderVariant
{
    Wave,
    Spiral,
    Rain,
    Ripple,
    Snake,
    Scan,
}

/// <summary>Display status of <see cref="DotMatrixLoader"/>.</summary>
public enum DotMatrixLoaderStatus
{
    Loading,
    Success,
    Error,
    Idle,
}

/// <summary>
/// 5×5 (configurable) vector LED dot-matrix loader supporting Wave, Spiral, Rain, Ripple, Snake, and Scan
/// animations, determinate progress fill, pixel checkmark success morph, and damped error-shake cross morph.
/// </summary>
public sealed partial class DotMatrixLoader : Component
{
    private static readonly int[] CheckGlyph5 =
    [
        0, 0, 0, 0, 1,
        0, 0, 0, 1, 0,
        1, 0, 1, 0, 0,
        0, 1, 0, 0, 0,
        0, 0, 0, 0, 0,
    ];

    private static readonly int[] CrossGlyph5 =
    [
        1, 0, 0, 0, 1,
        0, 1, 0, 1, 0,
        0, 0, 1, 0, 0,
        0, 1, 0, 1, 0,
        1, 0, 0, 0, 1,
    ];

    private readonly Ref<Element> _canvasRef = new();
    private IDisposable? _timer;
    private double _phase;
    private double _statusAge;
    private DotMatrixLoaderStatus _lastStatus = DotMatrixLoaderStatus.Loading;

    public DotMatrixLoaderVariant Variant { get; set; } = DotMatrixLoaderVariant.Wave;
    public DotMatrixLoaderStatus Status { get; set; } = DotMatrixLoaderStatus.Loading;
    public int GridSize { get; set; } = 5;
    public float Size { get; set; } = 64f;
    public double? Progress { get; set; }
    public string Label { get; set; } = "Loading";
    public string SuccessLabel { get; set; } = "Done";
    public string ErrorLabel { get; set; } = "Failed";
    public string IdleLabel { get; set; } = "Ready";
    public bool ShowLabel { get; set; } = true;
    public Color? AccentColor { get; set; }
    public Action<DotMatrixLoaderStatus>? OnStatusChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _lastStatus = Status;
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
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        var st = Status;
        if (st != _lastStatus)
        {
            _lastStatus = st;
            _statusAge = 0.0;
            OnStatusChanged?.Invoke(st);
        }

        _phase += 0.033 * 3.4;
        _statusAge += 0.033;
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        bool keepRunning = st == DotMatrixLoaderStatus.Loading || _statusAge < 0.75;
        if (keepRunning && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var status = Status;
        var variant = Variant;
        int n = Math.Clamp(GridSize, 3, 7);
        float size = Math.Clamp(Size, 28f, 160f);
        double? progress = Progress;
        Color activeColor = status switch
        {
            DotMatrixLoaderStatus.Success => tokens.Success,
            DotMatrixLoaderStatus.Error => tokens.Danger,
            DotMatrixLoaderStatus.Idle => tokens.TextMuted,
            _ => AccentColor ?? tokens.Accent,
        };

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                _statusAge = 0.0;
                ScheduleTick();
            }
            return null;
        }, status, variant);

        var surface = new DrawingSurface(ctx =>
            DrawMatrix(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, n, variant, status, progress, _phase, _statusAge, activeColor))
        {
            Ref = _canvasRef,
            Width = size,
            Height = size,
            Style = FormattableString.Invariant($"width: {size:0.#}px; height: {size:0.#}px;"),
            Class = "block shrink-0",
        };
        surface.Attributes["data-slot"] = "arc-dot-matrix-loader-canvas";

        string caption = status switch
        {
            DotMatrixLoaderStatus.Success => SuccessLabel,
            DotMatrixLoaderStatus.Error => ErrorLabel,
            DotMatrixLoaderStatus.Idle => IdleLabel,
            _ => progress.HasValue
                ? FormattableString.Invariant($"{Label} {Math.Clamp(progress.Value, 0.0, 1.0) * 100:0}%")
                : Label,
        };

        var children = new NodeList(2) { surface };
        if (ShowLabel && !string.IsNullOrEmpty(caption))
        {
            children.Add(new UIText(caption)
            {
                Class = ArcSpecialParts.Cn(
                    "text-xs font-medium tabular-nums",
                    status == DotMatrixLoaderStatus.Success ? "text-success"
                        : status == DotMatrixLoaderStatus.Error ? "text-danger"
                        : "text-secondary"),
            });
        }

        var root = new Div
        {
            Role = Role.Status,
            Children = children,
        };
        root.Attributes["aria-label"] = caption;

        return ArcSpecialParts.Style(
            root,
            "arc-dot-matrix-loader",
            "inline-flex flex-col items-center justify-center gap-2",
            Class,
            Rest);
    }

    private static void DrawMatrix(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        int n,
        DotMatrixLoaderVariant variant,
        DotMatrixLoaderStatus status,
        double? progress,
        double phase,
        double statusAge,
        Color activeColor)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        float pad = side * 0.12f;
        float step = (side - pad * 2f) / Math.Max(1, n - 1);
        float baseR = MathF.Max(1.8f, step * 0.28f);

        // Damped horizontal error shake
        float shakeX = 0f;
        if (status == DotMatrixLoaderStatus.Error && statusAge < 0.55)
        {
            shakeX = (float)(Math.Sin(statusAge * 44.0) * Math.Exp(-statusAge * 7.5) * side * 0.08);
        }

        float originX = bounds.Center.X - (side - pad * 2f) * 0.5f + shakeX;
        float originY = bounds.Center.Y - (side - pad * 2f) * 0.5f;
        float mid = (n - 1) * 0.5f;

        for (int row = 0; row < n; row++)
        {
            for (int col = 0; col < n; col++)
            {
                float intensity = SampleDot(row, col, n, mid, variant, status, progress, phase);
                float cx = originX + col * step;
                float cy = originY + row * step;
                float r = baseR * (0.62f + 0.52f * intensity);
                Color dotCol = ArcSpecialParts.LerpColor(
                    ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.55f),
                    activeColor,
                    intensity);
                ArcSpecialParts.DrawCircle(dc, cx, cy, r, dotCol);
            }
        }
    }

    private static float SampleDot(
        int row,
        int col,
        int n,
        float mid,
        DotMatrixLoaderVariant variant,
        DotMatrixLoaderStatus status,
        double? progress,
        double phase)
    {
        if (status == DotMatrixLoaderStatus.Idle) return 0.25f;

        if (status is DotMatrixLoaderStatus.Success or DotMatrixLoaderStatus.Error)
        {
            int gr = Math.Clamp((int)MathF.Round(row * 4f / Math.Max(1, n - 1)), 0, 4);
            int gc = Math.Clamp((int)MathF.Round(col * 4f / Math.Max(1, n - 1)), 0, 4);
            int idx = gr * 5 + gc;
            int bit = status == DotMatrixLoaderStatus.Success ? CheckGlyph5[idx] : CrossGlyph5[idx];
            return bit > 0 ? 1f : 0.12f;
        }

        if (progress is { } p)
        {
            double clamped = Math.Clamp(p, 0.0, 1.0);
            int total = n * n;
            double order = variant switch
            {
                DotMatrixLoaderVariant.Rain => ((n - 1 - row) * n + col) / (double)total,
                DotMatrixLoaderVariant.Ripple => Math.Sqrt((row - mid) * (row - mid) + (col - mid) * (col - mid)) / (Math.Max(1.0, mid) * 1.45),
                _ => (row * n + col) / (double)total,
            };
            return order <= clamped ? 1f : 0.14f;
        }

        double val = variant switch
        {
            DotMatrixLoaderVariant.Spiral =>
                0.5 + 0.5 * Math.Cos(Math.Atan2(row - mid, col - mid) * 2.0 - phase),
            DotMatrixLoaderVariant.Rain =>
                0.5 + 0.5 * Math.Sin(row * 0.9 - phase * 1.3 + col * 1.7),
            DotMatrixLoaderVariant.Ripple =>
                0.5 + 0.5 * Math.Sin(Math.Sqrt((row - mid) * (row - mid) + (col - mid) * (col - mid)) * 1.6 - phase * 1.2),
            DotMatrixLoaderVariant.Snake =>
                0.5 + 0.5 * Math.Sin(((row % 2 == 0 ? col : (n - 1 - col)) + row * n) * 0.45 - phase * 1.4),
            DotMatrixLoaderVariant.Scan =>
                Math.Exp(-Math.Pow(row - ((Math.Sin(phase * 0.7) * 0.5 + 0.5) * (n - 1)), 2.0) * 1.8),
            _ =>
                0.5 + 0.5 * Math.Sin((row + col) * 0.85 - phase),
        };
        return (float)Math.Clamp(val, 0.08, 1.0);
    }
}
