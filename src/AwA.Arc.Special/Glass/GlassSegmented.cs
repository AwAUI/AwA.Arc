using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One selectable option inside <see cref="GlassSegmented"/>.</summary>
public sealed class GlassSegment
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Frosted glass segmented control: a brighter specular glass lens glides and stretches on a spring
/// between options, swells on press, and supports pointer-drag scrubbing and keyboard navigation.
/// </summary>
public sealed partial class GlassSegmented : Component
{
    private static readonly IReadOnlyList<GlassSegment> s_defaultSegments =
    [
        new GlassSegment { Value = "day", Label = "Day" },
        new GlassSegment { Value = "week", Label = "Week" },
        new GlassSegment { Value = "month", Label = "Month" },
        new GlassSegment { Value = "year", Label = "Year" },
    ];

    private readonly Ref<Element> _trackRef = new();
    private readonly State<int> _selectedIndex = new(1);
    private readonly State<double> _lensPos = new(1.0);
    private readonly State<double> _lensStretch = new(0.0);
    private readonly State<bool> _pressed = new(false);

    private double _posVal = 1.0;
    private double _posVel;
    private double _posTarget = 1.0;
    private bool _dragging;
    private long _dragPointerId = -1;
    private IDisposable? _animTimer;

    public IReadOnlyList<GlassSegment>? Segments { get; set; }
    public int? SelectedIndex { get; set; }
    public string Label { get; set; } = "Glass segmented control";
    public Action<int, GlassSegment>? OnSelect { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var segments = Segments is { Count: > 0 } custom ? custom : s_defaultSegments;
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, segments.Count - 1);
        double lensPos = Math.Clamp(_lensPos.Value, 0.0, Math.Max(0, segments.Count - 1));
        double stretch = _lensStretch.Value;
        bool pressed = _pressed.Value;
        var tokens = ArcThemeManager.Tokens;

        const float segW = 86f;
        const float trackPad = 4f;
        const float trackH = 42f;
        float trackW = segments.Count * segW + trackPad * 2f;

        var surface = new PaintSurface((dc, rect) => PaintGlassTrackAndLens(dc, rect, segments.Count, lensPos, stretch, pressed, trackPad, tokens))
        {
            Width = trackW,
            Height = trackH,
            Class = "absolute inset-0 block pointer-events-none",
        };

        var row = new Div { Class = "relative z-10 flex items-center" };
        for (int i = 0; i < segments.Count; i++)
        {
            int idx = i;
            var seg = segments[i];
            bool isSelected = i == selected;

            var inner = new NodeList(2);
            if (seg.Icon is not null)
            {
                inner.Add(ArcSpecialParts.Glyph(seg.Icon, "size-3.5 shrink-0 pointer-events-none"));
            }
            inner.Add(new UIText(seg.Label) { Class = "text-xs font-medium truncate" });

            var btn = new UIButton
            {
                Disabled = !seg.IsEnabled,
                Style = FormattableString.Invariant($"width: {segW:0.##}px; height: {trackH - trackPad * 2f:0.##}px;"),
                Class = ArcSpecialParts.Cn(
                    "flex items-center justify-center gap-1.5 rounded-pill transition-colors cursor-pointer select-none outline-none disabled:opacity-40 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "text-foreground font-semibold" : "text-secondary hover:text-foreground"),
                OnClick = _ => SelectSegment(idx, segments),
                Children = inner,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "radio";
            btn.Attributes["aria-checked"] = isSelected ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-glass-segmented-segment";
            row.Children.Add(btn);
        }

        var track = new Div
        {
            Ref = _trackRef,
            Role = Role.Group,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {trackW:0.##}px; height: {trackH:0.##}px; padding: {trackPad:0.##}px;"),
            OnPointerDown = e => BeginDrag(e, segments),
            OnPointerMove = e => MoveDrag(e, segments),
            OnPointerUp = e => EndDrag(e, segments),
            OnPointerCancel = e => EndDrag(e, segments),
            OnKeyDown = e => HandleKeyDown(e, selected, segments),
            Children = [surface, row],
        };
        track.Attributes["aria-label"] = Label;
        track.Attributes["data-slot"] = "arc-glass-segmented-track";

        return ArcSpecialParts.Style(
            track,
            "arc-glass-segmented",
            "arc-special-glass relative inline-flex items-center rounded-pill shadow-raised select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void SelectSegment(int idx, IReadOnlyList<GlassSegment> segments)
    {
        if (idx < 0 || idx >= segments.Count || !segments[idx].IsEnabled) return;
        _selectedIndex.Value = idx;
        StartSpring(idx);
        OnSelect?.Invoke(idx, segments[idx]);
    }

    private void BeginDrag(PointerEvent e, IReadOnlyList<GlassSegment> segments)
    {
        _dragging = true;
        _dragPointerId = e.PointerId;
        _pressed.Value = true;
        UpdateDragPos(e, segments.Count);
    }

    private void MoveDrag(PointerEvent e, IReadOnlyList<GlassSegment> segments)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        UpdateDragPos(e, segments.Count);
    }

    private void EndDrag(PointerEvent e, IReadOnlyList<GlassSegment> segments)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        _pressed.Value = false;
        int nearest = Math.Clamp((int)Math.Round(_posVal), 0, segments.Count - 1);
        if (segments[nearest].IsEnabled)
        {
            SelectSegment(nearest, segments);
        }
        else
        {
            StartSpring(Math.Clamp(_selectedIndex.Peek(), 0, segments.Count - 1));
        }
    }

    private void UpdateDragPos(PointerEvent e, int count)
    {
        if (count <= 0 || _trackRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        double norm = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double continuous = Math.Clamp(norm * count - 0.5, 0.0, Math.Max(0, count - 1));
        _posVel = (continuous - _posVal) * 20.0;
        _posVal = continuous;
        _lensPos.Value = continuous;
        _lensStretch.Value = Math.Clamp(Math.Abs(_posVel) * 0.025, 0.0, 0.24);
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<GlassSegment> segments)
    {
        int dir = e.Key switch
        {
            "ArrowLeft" => -1,
            "ArrowRight" => 1,
            "Home" => -999,
            "End" => 999,
            _ => 0,
        };
        if (dir == 0) return;
        e.PreventDefault();

        if (dir == -999)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i].IsEnabled) { SelectSegment(i, segments); return; }
            }
            return;
        }
        if (dir == 999)
        {
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                if (segments[i].IsEnabled) { SelectSegment(i, segments); return; }
            }
            return;
        }

        int next = selected;
        for (int s = 0; s < segments.Count; s++)
        {
            next = (next + dir + segments.Count) % segments.Count;
            if (segments[next].IsEnabled)
            {
                SelectSegment(next, segments);
                return;
            }
        }
    }

    private void StartSpring(double target)
    {
        _posTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null)
        {
            _posVal = target;
            _posVel = 0;
            _lensPos.Value = target;
            _lensStretch.Value = 0;
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            _lensPos.Value = _posVal;
            _lensStretch.Value = moving ? Math.Clamp(Math.Abs(_posVel) * 0.026, 0.0, 0.26) : 0.0;
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private static void PaintGlassTrackAndLens(
        DrawingContext dc,
        Rect rect,
        int count,
        double lensPos,
        double stretch,
        bool pressed,
        float pad,
        ArcDesignTokens tokens)
    {
        if (count <= 0 || rect.Width <= pad * 2f) return;
        float trackR = rect.Height * 0.5f;

        // Translucent frosted track fill + specular rim
        var trackBg = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomLeft,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.IsDark ? 0.55f : 0.65f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Surface, tokens.IsDark ? 0.45f : 0.55f)),
            ]);
        dc.FillRoundRect(new RoundRect(rect, trackR), new Paint(trackBg));

        float slotW = (rect.Width - pad * 2f) / count;
        float lensH = rect.Height - pad * 2f + (pressed ? 2f : 0f);
        float lensW = slotW * (1f + (float)stretch) + (pressed ? 4f : 0f);
        float cx = pad + ((float)lensPos + 0.5f) * slotW;
        float lx = Math.Clamp(cx - lensW * 0.5f, pad, rect.Width - pad - lensW);
        float ly = (rect.Height - lensH) * 0.5f;
        var lensRect = new Rect(lx, ly, lensW, lensH);
        float lensR = lensH * 0.5f;

        // Brighter glass lens with top specular reflection
        var lensBg = new LinearGradientBrush(
            lensRect.TopLeft,
            lensRect.BottomLeft,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.22f : 0.92f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.IsDark ? 0.72f : 0.78f)),
            ]);
        dc.FillRoundRect(new RoundRect(lensRect, lensR), new Paint(lensBg));
        dc.StrokeRoundRect(
            new RoundRect(lensRect.Inflate(-0.5f), lensR),
            ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.34f : 0.9f),
            new Stroke(1f));
    }
}
