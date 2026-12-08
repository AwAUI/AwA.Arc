using System;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Precision horizontal ruler-tape slider with minor/half/major graduation ticks scrolling beneath
/// a fixed center accent needle, pointer horizontal scrubbing, and keyboard stepping.
/// </summary>
public sealed partial class RulerSlider : Component
{
    private readonly ControllableState<double> _value = new();
    private readonly State<bool> _dragging = new(false);
    private readonly Ref<Element> _tapeRef = new();
    private long _dragPointerId = -1;
    private double _dragOriginX;
    private double _dragOriginValue;

    /// <summary>Controlled numeric value.</summary>
    public double? Value { get; set; }

    /// <summary>Initial uncontrolled numeric value.</summary>
    public double? DefaultValue { get; set; }

    /// <summary>Invoked whenever the value changes.</summary>
    public Action<double>? ValueChanged { get; set; }

    /// <summary>Minimum bound (default 0).</summary>
    public double Min { get; set; }

    /// <summary>Maximum bound (default 100).</summary>
    public double Max { get; set; } = 100.0;

    /// <summary>Step per minor tick (default 1).</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Number of minor steps per major tick (default 10).</summary>
    public int MajorEvery { get; set; } = 10;

    /// <summary>Logical pixels between adjacent minor ticks (default 10).</summary>
    public float TickSpacing { get; set; } = 10f;

    /// <summary>Optional header label.</summary>
    public string? Label { get; set; }

    /// <summary>Optional unit suffix displayed next to the readout (e.g. "px", "deg", "mm").</summary>
    public string? Unit { get; set; }

    /// <summary>Optional custom formatter for the numeric readout.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Disables scrubbing and keyboard stepping.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _dragPointerId = -1;

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        double min = double.IsFinite(Min) ? Min : 0.0;
        double max = double.IsFinite(Max) && Max > min ? Max : min + 100.0;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1.0;
        int majorEvery = Math.Max(2, MajorEvery);
        float spacing = Math.Clamp(TickSpacing, 5f, 32f);

        double defaultVal = Clamp(DefaultValue ?? (min + (max - min) * 0.5), min, max);
        double current = Snap(Clamp(_value.Sync(Value, defaultVal, ValueChanged), min, max), min, max, step);
        bool dragging = _dragging.Value && !Disabled;

        string readout = ValueFormatter is not null
            ? ValueFormatter(current)
            : current.ToString("0.##", CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(Unit) ? "" : " " + Unit);

        Color minorColor = tokens.ControlTrack;
        Color majorColor = tokens.BorderStrong;
        Color needleColor = tokens.Accent;
        Color surfaceFade = tokens.Surface;

        var tape = new PaintSurface((dc, bounds) =>
            DrawRulerTape(dc, bounds, current, min, max, step, majorEvery, spacing, minorColor, majorColor, needleColor, surfaceFade))
        {
            Ref = _tapeRef,
            Height = 48f,
            Class = ArcParts.Cn("block w-full h-[48px] select-none touch-none", Disabled ? "opacity-50" : dragging ? "cursor-grabbing" : "cursor-grab"),
            OnPointerDown = e =>
            {
                if (!Disabled) BeginScrub(e, current);
            },
            OnPointerMove = e =>
            {
                if (!Disabled && _dragPointerId == e.PointerId) MoveScrub(e, min, max, step, spacing);
            },
            OnPointerUp = e => EndScrub(e),
            OnPointerCancel = e => EndScrub(e),
        };
        tape.Attributes["data-slot"] = "arc-ruler-tape";

        var tapeHost = new Div
        {
            Role = Role.Slider,
            TabIndex = Disabled ? -1 : 0,
            Class = "relative w-full overflow-hidden rounded-control border border-border bg-surface-muted/40 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnKeyDown = e => HandleKeyDown(e, current, min, max, step, majorEvery),
            Children = [tape],
        };
        tapeHost.Attributes["aria-label"] = Label ?? "Ruler slider";
        tapeHost.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        tapeHost.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        tapeHost.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);
        tapeHost.Attributes["data-slot"] = "arc-ruler-control";

        var decBtn = new UIButton("−")
        {
            Disabled = Disabled || current <= min,
            Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
            OnClick = _ => _value.Set(Snap(Clamp(current - step, min, max), min, max, step)),
        };
        decBtn.Attributes["type"] = "button";
        decBtn.Attributes["aria-label"] = "Decrement";
        decBtn.Attributes["data-slot"] = "arc-ruler-dec";

        var incBtn = new UIButton("+")
        {
            Disabled = Disabled || current >= max,
            Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
            OnClick = _ => _value.Set(Snap(Clamp(current + step, min, max), min, max, step)),
        };
        incBtn.Attributes["type"] = "button";
        incBtn.Attributes["aria-label"] = "Increment";
        incBtn.Attributes["data-slot"] = "arc-ruler-inc";

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new UIText(Label ?? "Value") { Class = "text-xs font-medium text-secondary" },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        decBtn,
                        new UIText(readout) { Class = "min-w-[3.5rem] text-center text-sm font-semibold tabular-nums text-foreground" },
                        incBtn,
                    ],
                },
            ],
        };

        var root = ArcParts.Style(
            new Div { Children = [header, tapeHost] },
            "arc-ruler-slider",
            "flex w-full flex-col gap-2 rounded-panel border border-border bg-surface p-3.5 shadow-resting",
            Class,
            Rest);
        root.Attributes["data-dragging"] = dragging ? "true" : "false";
        return root;
    }

    private void BeginScrub(PointerEvent e, double current)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        _dragOriginX = e.Position.X;
        _dragOriginValue = current;
        _dragging.Value = true;
    }

    private void MoveScrub(PointerEvent e, double min, double max, double step, float spacing)
    {
        // Dragging tape left moves to higher values (natural ruler feel)
        double dx = _dragOriginX - e.Position.X;
        double deltaSteps = dx / spacing;
        double next = Snap(Clamp(_dragOriginValue + deltaSteps * step, min, max), min, max, step);
        _value.Set(next);
    }

    private void EndScrub(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _dragging.Value = false;
    }

    private void HandleKeyDown(KeyEvent e, double current, double min, double max, double step, int majorEvery)
    {
        if (Disabled) return;
        double? next = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => current - step,
            "ArrowRight" or "ArrowUp" => current + step,
            "PageDown" => current - step * majorEvery,
            "PageUp" => current + step * majorEvery,
            "Home" => min,
            "End" => max,
            _ => null,
        };
        if (next is null) return;
        e.PreventDefault();
        _value.Set(Snap(Clamp(next.Value, min, max), min, max, step));
    }

    private static double Clamp(double v, double min, double max) => Math.Clamp(v, min, max);

    private static double Snap(double v, double min, double max, double step)
        => Math.Clamp(min + Math.Round((v - min) / step) * step, min, max);

    private static void DrawRulerTape(
        DrawingContext dc,
        Rect bounds,
        double current,
        double min,
        double max,
        double step,
        int majorEvery,
        float spacing,
        Color minorColor,
        Color majorColor,
        Color needleColor,
        Color surfaceFade)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float centerX = bounds.Center.X;
        float baseY = bounds.Y + bounds.Height - 8f;
        int halfTicks = (int)MathF.Ceiling(bounds.Width * 0.5f / spacing) + 2;
        long centerStep = (long)Math.Round((current - min) / step);
        long maxStep = (long)Math.Round((max - min) / step);

        for (long s = centerStep - halfTicks; s <= centerStep + halfTicks; s++)
        {
            if (s < 0 || s > maxStep) continue;
            double tickVal = min + s * step;
            float x = centerX + (float)((tickVal - current) / step) * spacing;
            if (x < bounds.X - 2f || x > bounds.Right + 2f) continue;

            bool isMajor = (s % majorEvery) == 0;
            bool isHalf = !isMajor && (majorEvery % 2 == 0) && (s % (majorEvery / 2) == 0);
            float h = isMajor ? 22f : isHalf ? 15f : 10f;
            float w = isMajor ? 2f : 1.25f;

            // Soft edge falloff
            float edgeDist = MathF.Min(x - bounds.X, bounds.Right - x);
            float alpha = Math.Clamp(edgeDist / 28f, 0.15f, 1f);
            Color baseCol = isMajor ? majorColor : minorColor;
            Color col = new Color(baseCol.R, baseCol.G, baseCol.B, baseCol.A * alpha);

            dc.FillRoundRect(new RoundRect(new Rect(x - w * 0.5f, baseY - h, w, h), 1f), col);
        }

        // Fixed center accent needle
        dc.FillRoundRect(new RoundRect(new Rect(centerX - 1.5f, bounds.Y + 6f, 3f, bounds.Height - 12f), 1.5f), needleColor);
        _ = surfaceFade;
    }
}
