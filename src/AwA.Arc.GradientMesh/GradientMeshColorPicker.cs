using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.GradientMesh;

/// <summary>
/// Floating custom HSV/Hex color picker popover matching TKCode.Arc's <c>GradientMeshColorPad</c> +
/// <c>GradientMeshHueBar</c> + hex field + preview swatch + Done button.
/// </summary>
internal sealed partial class GradientMeshColorPicker : Component
{
    private const float PadWidth = 204f;
    private const float PadHeight = 136f;
    private const float HueHeight = 14f;

    private static readonly Stroke s_padBorderStroke = new(1f);
    private static readonly Stroke s_thumbStroke = new(2f);
    private static readonly GradientStop[] s_darkStops = [new(0f, new Color(0f, 0f, 0f, 0f)), new(1f, Color.Black)];
    private static readonly GradientStop[] s_spectrumStops =
    [
        new(0f, new Color(1f, 0f, 0f, 1f)),
        new(1f / 6f, new Color(1f, 1f, 0f, 1f)),
        new(2f / 6f, new Color(0f, 1f, 0f, 1f)),
        new(3f / 6f, new Color(0f, 1f, 1f, 1f)),
        new(4f / 6f, new Color(0f, 0f, 1f, 1f)),
        new(5f / 6f, new Color(1f, 0f, 1f, 1f)),
        new(1f, new Color(1f, 0f, 0f, 1f)),
    ];

    private readonly Ref<Element> _padRef = new();
    private readonly Ref<Element> _hueRef = new();

    private double _hue;
    private double _sat = 0.8;
    private double _val = 0.9;
    private Color _lastSyncedColor;
    private bool _hasSyncedColor;
    private bool _draggingPad;
    private bool _draggingHue;
    private long _padPointerId = -1;
    private long _huePointerId = -1;
    private string _hexText = "#FF5F3A";
    private int _paintVersion;

    // Cached gradient brushes to eliminate per-drag allocations
    private Rect _cachedPadRect;
    private double _cachedPadHue = double.NaN;
    private Paint _cachedHorizPaint;
    private Paint _cachedVertPaint;
    private bool _hasVertPaint;
    private Rect _cachedHueRect;
    private Paint _cachedSpectrumPaint;
    private bool _hasSpectrumPaint;

    public Color Value { get; set; } = Color.Parse("#FF5F3A");
    public Action<Color>? OnColorChanged { get; set; }
    public Action? OnDone { get; set; }

    protected override void OnUnmount()
    {
        if (_draggingPad && _padPointerId >= 0) _padRef.Current?.ReleasePointerCapture(_padPointerId);
        if (_draggingHue && _huePointerId >= 0) _hueRef.Current?.ReleasePointerCapture(_huePointerId);
        _draggingPad = false;
        _draggingHue = false;
    }

    private void SyncFromPropIfNeeded()
    {
        if (!_hasSyncedColor || !GradientMeshDefaults.SameRgb(_lastSyncedColor, Value))
        {
            _hasSyncedColor = true;
            _lastSyncedColor = Value;
            (_hue, _sat, _val) = GradientMeshHsv.FromColor(Value, _hue);
            _hexText = GradientMeshDefaults.ToHex(Value);
            _paintVersion++;
        }
    }

    protected override Node Build()
    {
        SyncFromPropIfNeeded();
        var currentColor = GradientMeshHsv.ToColor(_hue, _sat, _val);
        string currentHex = GradientMeshDefaults.ToHex(currentColor);

        var padSurface = new DrawingSurface(DrawColorPad)
        {
            Ref = _padRef,
            Width = PadWidth,
            Height = PadHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            TabIndex = 0,
            Class = "block cursor-crosshair outline-none",
            Style = "width: 204px; height: 136px;",
            OnPointerDown = OnPadPointerDown,
            OnPointerMove = OnPadPointerMove,
            OnPointerUp = OnPadPointerUp,
            OnPointerCancel = OnPadPointerUp,
            OnKeyDown = OnPadKeyDown,
        };
        padSurface.Attributes["data-slot"] = "arc-gradient-mesh-color-pad";
        padSurface.Attributes["aria-label"] = "Color saturation and brightness";

        var hueSurface = new DrawingSurface(DrawHueBar)
        {
            Ref = _hueRef,
            Width = PadWidth,
            Height = HueHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            TabIndex = 0,
            Class = "block cursor-pointer outline-none",
            Style = "width: 204px; height: 14px;",
            OnPointerDown = OnHuePointerDown,
            OnPointerMove = OnHuePointerMove,
            OnPointerUp = OnHuePointerUp,
            OnPointerCancel = OnHuePointerUp,
            OnKeyDown = OnHueKeyDown,
        };
        hueSurface.Attributes["data-slot"] = "arc-gradient-mesh-hue-bar";
        hueSurface.Attributes["aria-label"] = "Hue";

        var previewChip = new Div
        {
            Class = "shrink-0 rounded-[8px] border border-border",
            Style = $"width: 28px; height: 28px; background-color: {currentHex};",
        };
        previewChip.Attributes["data-slot"] = "arc-gradient-mesh-custom-preview";

        var hexInput = new ArcInput
        {
            Size = ControlSize.Small,
            Placeholder = "#FF5F3A",
            Value = _hexText,
            Class = "w-[106px] font-mono text-xs",
            Rest = new AttributeDictionary
            {
                ["aria-label"] = "Hex color",
                ["data-slot"] = "arc-gradient-mesh-hex-input",
            },
            ValueChanged = text =>
            {
                _hexText = text;
                if (GradientMeshDefaults.TryParseHex(text, out var parsed))
                {
                    (_hue, _sat, _val) = GradientMeshHsv.FromColor(parsed, _hue);
                    _lastSyncedColor = parsed;
                    InvalidateSurfaces();
                    OnColorChanged?.Invoke(parsed);
                }
            },
        };

        var doneBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "px-2 min-h-[28px] h-[28px] text-xs",
            OnClick = _ => OnDone?.Invoke(),
            Children = [new UIText("Done")],
        };

        var footer = new Div
        {
            Class = "flex items-center gap-1.5",
            Children = [previewChip, hexInput, doneBtn],
        };

        var card = new Div
        {
            Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-raised p-3 shadow-floating",
            Style = "width: 230px;",
            Children = [padSurface, hueSurface, footer],
        };
        card.Attributes["data-slot"] = "arc-gradient-mesh-color-popover";
        return card;
    }

    private void InvalidateSurfaces()
    {
        if (_padRef.Current is DrawingSurfaceElement padEl) padEl.InvalidatePaint();
        if (_hueRef.Current is DrawingSurfaceElement hueEl) hueEl.InvalidatePaint();
    }

    private void CommitHsv()
    {
        var color = GradientMeshHsv.ToColor(_hue, _sat, _val);
        _lastSyncedColor = color;
        _hexText = GradientMeshDefaults.ToHex(color);
        InvalidateSurfaces();
        OnColorChanged?.Invoke(color);
    }

    private void OnPadPointerDown(PointerEvent e)
    {
        if (_padRef.Current is not { } el) return;
        e.StopPropagation();
        _draggingPad = true;
        _padPointerId = e.PointerId;
        el.SetPointerCapture(e.PointerId);
        ApplyPadPointer(e.Position, el);
    }

    private void OnPadPointerMove(PointerEvent e)
    {
        if (!_draggingPad || _padRef.Current is not { } el) return;
        e.StopPropagation();
        ApplyPadPointer(e.Position, el);
    }

    private void OnPadPointerUp(PointerEvent e)
    {
        if (!_draggingPad) return;
        _draggingPad = false;
        _padRef.Current?.ReleasePointerCapture(e.PointerId);
        _padPointerId = -1;
    }

    private void ApplyPadPointer(Point pos, Element el)
    {
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        _sat = Math.Clamp((pos.X - rect.Left) / rect.Width, 0.0, 1.0);
        _val = 1.0 - Math.Clamp((pos.Y - rect.Top) / rect.Height, 0.0, 1.0);
        CommitHsv();
    }

    private void OnPadKeyDown(KeyEvent e)
    {
        double step = e.Modifiers.HasFlag(KeyModifiers.Shift) ? 0.1 : 0.02;
        switch (e.Key)
        {
            case "ArrowLeft": _sat = Math.Clamp(_sat - step, 0.0, 1.0); break;
            case "ArrowRight": _sat = Math.Clamp(_sat + step, 0.0, 1.0); break;
            case "ArrowUp": _val = Math.Clamp(_val + step, 0.0, 1.0); break;
            case "ArrowDown": _val = Math.Clamp(_val - step, 0.0, 1.0); break;
            default: return;
        }
        e.PreventDefault();
        CommitHsv();
    }

    private void OnHuePointerDown(PointerEvent e)
    {
        if (_hueRef.Current is not { } el) return;
        e.StopPropagation();
        _draggingHue = true;
        _huePointerId = e.PointerId;
        el.SetPointerCapture(e.PointerId);
        ApplyHuePointer(e.Position, el);
    }

    private void OnHuePointerMove(PointerEvent e)
    {
        if (!_draggingHue || _hueRef.Current is not { } el) return;
        e.StopPropagation();
        ApplyHuePointer(e.Position, el);
    }

    private void OnHuePointerUp(PointerEvent e)
    {
        if (!_draggingHue) return;
        _draggingHue = false;
        _hueRef.Current?.ReleasePointerCapture(e.PointerId);
        _huePointerId = -1;
    }

    private void ApplyHuePointer(Point pos, Element el)
    {
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        _hue = Math.Clamp((pos.X - rect.Left) / rect.Width, 0.0, 1.0) * 360.0;
        CommitHsv();
    }

    private void OnHueKeyDown(KeyEvent e)
    {
        double step = e.Modifiers.HasFlag(KeyModifiers.Shift) ? 15.0 : 3.0;
        if (e.Key is "ArrowLeft" or "ArrowDown") _hue = (_hue - step + 360.0) % 360.0;
        else if (e.Key is "ArrowRight" or "ArrowUp") _hue = (_hue + step) % 360.0;
        else return;
        e.PreventDefault();
        CommitHsv();
    }

    private void DrawColorPad(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        var rr = new RoundRect(rect, 8f);
        bool rectChanged = rect != _cachedPadRect;
        if (rectChanged || !_hasVertPaint)
        {
            _cachedPadRect = rect;
            _cachedVertPaint = new Paint(new LinearGradientBrush(
                new Point(rect.Center.X, rect.Top),
                new Point(rect.Center.X, rect.Bottom),
                s_darkStops));
            _hasVertPaint = true;
            _cachedPadHue = double.NaN;
        }
        if (double.IsNaN(_cachedPadHue) || Math.Abs(_cachedPadHue - _hue) > 0.01)
        {
            _cachedPadHue = _hue;
            var pure = GradientMeshHsv.ToColor(_hue, 1.0, 1.0);
            _cachedHorizPaint = new Paint(new LinearGradientBrush(
                new Point(rect.Left, rect.Center.Y),
                new Point(rect.Right, rect.Center.Y),
                [new GradientStop(0f, Color.White), new GradientStop(1f, pure)]));
        }

        dc.Save();
        dc.ClipRoundRect(rr);
        dc.FillRect(rect, _cachedHorizPaint);
        dc.FillRect(rect, _cachedVertPaint);
        dc.Restore();

        // Subtle rim border around pad
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), 7.5f), new Color(0f, 0f, 0f, 0.14f), s_padBorderStroke);

        // Thumb circle
        var thumbCenter = new Point(
            rect.Left + (float)_sat * rect.Width,
            rect.Top + (float)(1.0 - _val) * rect.Height);
        var current = GradientMeshHsv.ToColor(_hue, _sat, _val);
        dc.FillCircle(new Point(thumbCenter.X, thumbCenter.Y + 1f), 7.5f, new Color(0f, 0f, 0f, 0.25f));
        dc.FillCircle(thumbCenter, 6.5f, current);
        dc.StrokeRoundRect(
            new RoundRect(new Rect(thumbCenter.X - 6.5f, thumbCenter.Y - 6.5f, 13f, 13f), 6.5f),
            Color.White,
            s_thumbStroke);
    }

    private void DrawHueBar(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float radius = rect.Height * 0.5f;
        var rr = new RoundRect(rect, radius);
        if (!_hasSpectrumPaint || rect != _cachedHueRect)
        {
            _cachedHueRect = rect;
            _cachedSpectrumPaint = new Paint(new LinearGradientBrush(
                new Point(rect.Left, rect.Center.Y),
                new Point(rect.Right, rect.Center.Y),
                s_spectrumStops));
            _hasSpectrumPaint = true;
        }
        dc.FillRoundRect(rr, _cachedSpectrumPaint);

        float x = rect.Left + (float)Math.Clamp(_hue / 360.0, 0.0, 1.0) * rect.Width;
        x = Math.Clamp(x, rect.Left + radius, Math.Max(rect.Left + radius, rect.Right - radius));
        var center = new Point(x, rect.Center.Y);
        var pure = GradientMeshHsv.ToColor(_hue, 1.0, 1.0);
        float thumbR = MathF.Max(2f, radius - 1f);
        dc.FillCircle(new Point(center.X, center.Y + 1f), radius, new Color(0f, 0f, 0f, 0.24f));
        dc.FillCircle(center, thumbR, pure);
        dc.StrokeRoundRect(
            new RoundRect(new Rect(center.X - thumbR, center.Y - thumbR, thumbR * 2f, thumbR * 2f), thumbR),
            Color.White,
            s_thumbStroke);
    }
}
