using System;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian
/// circular ripple shockwaves on every click or tap (1:1 port of <c>TKCode.Arc.DotGrid</c>).
/// Content placed inside sits on top and stays interactive while the field listens to pointer events across
/// the entire control. Under reduced motion dots never move (the lens only lights dots near the pointer and
/// clicks never ripple); with motion off the field stays still. Zero DOM rebuilds occur during animation.
/// </summary>
public sealed partial class DotGrid : Component
{
    /// <summary>Minimum field height in logical pixels (matching <c>DotGridToken.FieldMinHeight</c>).</summary>
    public const float DefaultMinHeight = 240f;

    /// <summary>A dot whose glow is at or below this threshold is drawn with the resting dot color.</summary>
    private const double GlowThreshold = 0.04;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly DotGridSimulation _simulation = new();
    private readonly Action<DrawingSurfacePaintContext> _paintCallback;
    private readonly Action<Rect, float> _boxChangedCallback;

    private Size _surfaceSize;
    private double _appliedGap = 22.0;
    private double _appliedDotSize = 1.4;
    private double _appliedRadius = 150.0;
    private double _appliedStrength = 16.0;
    private bool _appliedFade = true;
    private Color _dotColor;
    private Color _activeDotColor;
    private bool _colorsInitialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    private IDisposable? _frameTimer;
    private TimeSpan _lastTickClock;
    private bool _hasLastTickClock;

    public DotGrid()
    {
        _paintCallback = PaintField;
        _boxChangedCallback = OnSurfaceBoxChanged;
    }

    /// <summary>Optional fixed width in logical pixels. Leave null for responsive/container width.</summary>
    public float? Width { get; set; }

    /// <summary>Optional fixed height in logical pixels. Leave null to size via <see cref="MinHeight"/> and content.</summary>
    public float? Height { get; set; }

    /// <summary>Minimum height in logical pixels (default 240, matching <c>DotGridToken.FieldMinHeight</c>).</summary>
    public float? MinHeight { get; set; } = DefaultMinHeight;

    /// <summary>Optional maximum width in logical pixels.</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Spacing between dot centres in logical pixels; lower is denser. Clamped to at least 6 (default 22).</summary>
    public double Gap { get; set; } = 22.0;

    /// <summary>Resting dot radius in logical pixels (default 1.4).</summary>
    public double DotSize { get; set; } = 1.4;

    /// <summary>Radius of the pointer lens in logical pixels (default 150).</summary>
    public double Radius { get; set; } = 150.0;

    /// <summary>Maximum radial push of the pointer lens at one-third of <see cref="Radius"/>, in logical pixels (default 16).</summary>
    public double Strength { get; set; } = 16.0;

    /// <summary>Whether clicks and taps send a 620 px/s ripple wave through the field (default true).</summary>
    public bool IsRippleEnabled { get; set; } = true;

    /// <summary>Whether the dot field fades smoothly toward its edges via an elliptical falloff (default true).</summary>
    public bool IsFadeEnabled { get; set; } = true;

    /// <summary>Resting dot color; defaults to <see cref="ArcDesignTokens.BorderStrong"/>.</summary>
    public Color? DotColor { get; set; }

    /// <summary>Lit dot color under the pointer lens and ripple crests; defaults to <see cref="ArcDesignTokens.Accent"/>.</summary>
    public Color? ActiveDotColor { get; set; }

    /// <summary>
    /// Optional accessible name for the dot field container. When null or whitespace, the field acts as pure
    /// decoration while foreground content keeps its own semantics.
    /// </summary>
    public string? Label { get; set; }

    /// <summary>Optional foreground overlay children seated above the dot field.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional single foreground child rendered when <see cref="Children"/> is empty.</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS style appended to the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Underlying pure-math simulation (for unit and fidelity verification).</summary>
    internal DotGridSimulation Simulation => _simulation;

    /// <summary>Current layout bounding rect of the drawing surface element.</summary>
    internal Rect SurfaceBounds => _surfaceRef.Current?.GetBoundingClientRect() ?? default;

    /// <summary>
    /// Sends a ripple from <paramref name="origin"/> (in local coordinates of the control), as a click there would.
    /// Does nothing when <see cref="IsRippleEnabled"/> is false or motion is not <see cref="ArcMotionLevel.Full"/>.
    /// </summary>
    public void Ripple(Point origin)
    {
        if (!IsRippleEnabled)
        {
            return;
        }
        var motion = ArcThemeManager.Peek().MotionLevel;
        _simulation.CanMove = motion == ArcMotionLevel.Full;
        if (motion != ArcMotionLevel.Full)
        {
            return;
        }
        if (_simulation.AddRipple(origin.X, origin.Y))
        {
            Wake();
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _surfaceSize = default;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;

        Color dot = DotColor ?? tokens.BorderStrong;
        Color active = ActiveDotColor ?? tokens.Accent;
        double gap = Math.Max(DotGridSimulation.MinimumGap, double.IsFinite(Gap) ? Gap : DotGridSimulation.MinimumGap);
        double dotSize = Math.Max(0.0, double.IsFinite(DotSize) ? DotSize : 0.0);
        double radius = double.IsFinite(Radius) ? Radius : 150.0;
        double strength = double.IsFinite(Strength) ? Strength : 16.0;
        bool fade = IsFadeEnabled;

        bool visualChanged = !_colorsInitialized
            || dot != _dotColor
            || active != _activeDotColor
            || !dotSize.Equals(_appliedDotSize)
            || fade != _appliedFade;
        bool gapChanged = !gap.Equals(_appliedGap);
        bool lensChanged = !radius.Equals(_appliedRadius) || !strength.Equals(_appliedStrength);
        bool motionChanged = motion != _lastMotionLevel;

        _dotColor = dot;
        _activeDotColor = active;
        _colorsInitialized = true;
        _appliedGap = gap;
        _appliedDotSize = dotSize;
        _appliedRadius = radius;
        _appliedStrength = strength;
        _appliedFade = fade;
        _lastMotionLevel = motion;

        _simulation.Radius = radius;
        _simulation.Strength = strength;
        _simulation.CanMove = motion == ArcMotionLevel.Full;

        if (motionChanged && motion != ArcMotionLevel.Full)
        {
            // Under reduced/off motion every dot goes back home immediately; in Off the loop stops completely.
            _simulation.Rest();
            if (motion == ArcMotionLevel.Off)
            {
                StopTimer();
            }
            visualChanged = true;
        }

        if (gapChanged && _surfaceSize.Width > 0f && _surfaceSize.Height > 0f)
        {
            RebuildLattice(_surfaceSize.Width, _surfaceSize.Height);
            visualChanged = true;
        }
        else if (lensChanged && _simulation.LensPower > 0.0 && motion != ArcMotionLevel.Off)
        {
            Wake();
        }

        if (visualChanged)
        {
            InvalidateSurface();
        }

        var surface = new DrawingSurface(_paintCallback)
        {
            Ref = _surfaceRef,
            AlwaysRepaint = false,
            ClipToBounds = true,
            OnContentBoxChanged = _boxChangedCallback,
            Class = "pointer-events-none absolute block select-none",
            Style = "left: 0px; top: 0px; right: 0px; bottom: 0px;",
        };
        surface.Attributes["data-slot"] = "arc-dot-grid-canvas";
        surface.Attributes["aria-hidden"] = "true";

        NodeList? contentNodes = ResolveContentNodes();
        var rootChildren = new NodeList { surface };
        if (contentNodes is { Count: > 0 })
        {
            var overlay = new Div
            {
                Class = "relative z-10 flex w-full flex-1 flex-col items-center justify-center",
                Children = contentNodes,
            };
            overlay.Attributes["data-slot"] = "arc-dot-grid-content";
            rootChildren.Add(overlay);
        }

        string rootStyle = BuildRootStyle(contentNodes is { Count: > 0 });
        bool hasLabel = !string.IsNullOrWhiteSpace(Label);

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootStyle.Length > 0 ? rootStyle : null,
            OnPointerMoveCapture = HandlePointerMove,
            OnPointerDownCapture = HandlePointerDown,
            OnPointerUpCapture = HandlePointerUp,
            OnPointerLeave = _ => Leave(),
            OnPointerCancel = _ => Leave(),
            Children = rootChildren,
        };
        if (hasLabel)
        {
            root.Role = Role.Group;
            root.AriaLabel = Label;
        }
        root.Attributes["data-fade"] = fade ? "true" : "false";
        root.Attributes["data-ripple"] = IsRippleEnabled ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-dot-grid",
            "relative flex flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground select-none",
            Class,
            Rest);
    }

    private NodeList? ResolveContentNodes()
    {
        if (Children is { Count: > 0 })
        {
            return Children;
        }
        Node? single = Child ?? Content;
        if (single is not null)
        {
            return [single];
        }
        return null;
    }

    private string BuildRootStyle(bool hasContent)
    {
        var sb = new StringBuilder();
        bool hasWidthClass = !string.IsNullOrEmpty(Class)
            && (Class.Contains("w-full", StringComparison.Ordinal)
                || Class.Contains("w-[", StringComparison.Ordinal)
                || Class.Contains("w-screen", StringComparison.Ordinal));

        if (Width is { } w && float.IsFinite(w) && w > 0f)
        {
            sb.Append(FormattableString.Invariant($"width: {w:0.##}px; "));
        }
        else if (!hasWidthClass && !hasContent && MaxWidth is null
            && (string.IsNullOrEmpty(Style) || !Style.Contains("width", StringComparison.OrdinalIgnoreCase)))
        {
            // Give a clean default footprint when mounted standalone with no explicit width or children.
            sb.Append("width: 420px; ");
        }

        if (MaxWidth is { } mw && float.IsFinite(mw) && mw > 0f)
        {
            sb.Append(FormattableString.Invariant($"max-width: {mw:0.##}px; "));
        }

        if (Height is { } h && float.IsFinite(h) && h > 0f)
        {
            sb.Append(FormattableString.Invariant($"height: {h:0.##}px; "));
        }
        else if (MinHeight is { } mh && float.IsFinite(mh) && mh > 0f)
        {
            sb.Append(FormattableString.Invariant($"min-height: {mh:0.##}px; "));
        }

        if (!string.IsNullOrWhiteSpace(Style))
        {
            sb.Append(Style);
        }

        return sb.ToString().Trim();
    }

    private void OnSurfaceBoxChanged(Rect box, float _)
    {
        if (!float.IsFinite(box.Width) || !float.IsFinite(box.Height) || box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }
        var next = new Size(box.Width, box.Height);
        if (MathF.Abs(next.Width - _surfaceSize.Width) <= 0.5f && MathF.Abs(next.Height - _surfaceSize.Height) <= 0.5f
            && _simulation.Count > 0)
        {
            return;
        }
        _surfaceSize = next;
        RebuildLattice(next.Width, next.Height);
    }

    private void RebuildLattice(double width, double height)
    {
        _simulation.Build(width, height, _appliedGap);
        InvalidateSurface();
        // A lens resting over the field lights the newly built dots even if the loop had settled.
        if (_simulation.LensPower > 0.0 && _simulation.Count > 0 && ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Off)
        {
            Wake();
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        // A touch/pen finger only lights the field while pressed.
        if (e.PointerType != PointerType.Mouse && !e.Buttons.HasFlag(PointerButtons.Left))
        {
            return;
        }
        var p = ToLocalPoint(e);
        _simulation.PointerMoved(p.X, p.Y);
        Wake();
    }

    private void HandlePointerDown(PointerEvent e)
    {
        var p = ToLocalPoint(e);
        if (e.PointerType != PointerType.Mouse)
        {
            _simulation.PointerMoved(p.X, p.Y);
            _simulation.SnapLens();
            Wake();
        }
        bool isPrimaryPress = e.Button == PointerButtons.Left || e.Buttons.HasFlag(PointerButtons.Left);
        if (!isPrimaryPress)
        {
            return;
        }
        Ripple(p);
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            Leave();
        }
    }

    private void Leave()
    {
        _simulation.PointerLeft();
        Wake();
    }

    private void Wake()
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        _simulation.CanMove = motion == ArcMotionLevel.Full;
        if (motion == ArcMotionLevel.Off)
        {
            StopTimer();
            return;
        }
        if (_frameTimer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastTickClock = Root.Clock.Now;
        _hasLastTickClock = true;
        _frameTimer = Root.Clock.Schedule(s_frameInterval, OnFrameTick);
    }

    private void StopTimer()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickClock = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            _hasLastTickClock = false;
            _simulation.Rest();
            InvalidateSurface();
            return;
        }

        _simulation.CanMove = motion == ArcMotionLevel.Full;

        var clock = Root?.Clock;
        double dt = s_frameInterval.TotalSeconds;
        if (clock is not null)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickClock)
            {
                double elapsed = (now - _lastTickClock).TotalSeconds;
                if (elapsed > 0.0 && double.IsFinite(elapsed))
                {
                    dt = elapsed;
                }
            }
            _lastTickClock = now;
            _hasLastTickClock = true;
        }

        bool moving = _simulation.Step(dt);
        InvalidateSurface();

        if (moving && clock is not null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, OnFrameTick);
        }
        else
        {
            _hasLastTickClock = false;
        }
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void PaintField(DrawingSurfacePaintContext ctx)
    {
        Rect rect = ctx.ContentBox;
        float w = rect.Width;
        float h = rect.Height;
        if (!float.IsFinite(w) || !float.IsFinite(h) || w <= 0f || h <= 0f)
        {
            return;
        }

        if (_simulation.Count == 0
            || Math.Abs(_simulation.Width - w) > 0.5
            || Math.Abs(_simulation.Height - h) > 0.5
            || Math.Abs(_simulation.Gap - _appliedGap) > 1e-6)
        {
            _surfaceSize = new Size(w, h);
            _simulation.Build(w, h, _appliedGap);
        }

        float dotSize = (float)_appliedDotSize;
        int count = _simulation.Count;
        if (count == 0 || dotSize <= 0f)
        {
            return;
        }

        DrawingContext dc = ctx.DrawingContext;
        float ox = rect.Left;
        float oy = rect.Top;
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        // Elliptical fade radii matching TKCode.Arc DotGridField.FadeMask (0.7 * W, 0.7 * H; opaque to 0.4, clear at 1.0).
        float invRx = 1f / (0.7f * w);
        float invRy = 1f / (0.7f * h);
        bool fade = _appliedFade;
        Color baseColor = _dotColor;
        Color activeColor = _activeDotColor;

        // First pass: resting dots (glow <= GlowThreshold).
        for (int i = 0; i < count; i++)
        {
            if (_simulation.Glow(i) > GlowThreshold)
            {
                continue;
            }
            float x = (float)_simulation.X(i);
            float y = (float)_simulation.Y(i);
            float mask = fade ? ComputeEdgeFade(x, y, cx, cy, invRx, invRy) : 1f;
            if (mask <= 0.002f)
            {
                continue;
            }
            float alpha = baseColor.A * mask;
            if (alpha <= 0.002f)
            {
                continue;
            }
            dc.FillCircle(new Point(ox + x, oy + y), dotSize, ArcSpecialParts.WithAlpha(baseColor, alpha));
        }

        // Second pass: lit dots (glow > GlowThreshold) drawn on top with resting fade-out + growing active dot.
        for (int i = 0; i < count; i++)
        {
            double glow = _simulation.Glow(i);
            if (glow <= GlowThreshold)
            {
                continue;
            }
            float x = (float)_simulation.X(i);
            float y = (float)_simulation.Y(i);
            float mask = fade ? ComputeEdgeFade(x, y, cx, cy, invRx, invRy) : 1f;
            if (mask <= 0.002f)
            {
                continue;
            }

            var center = new Point(ox + x, oy + y);
            float g = (float)Math.Clamp(glow, 0.0, 1.0);
            float activeOpacity = Math.Clamp(0.4f + 0.6f * g, 0f, 1f);
            float aA = activeColor.A * activeOpacity;

            // Resting color fades out smoothly under the growing active dot, using exact PushOpacityMask equivalence.
            if (g < 0.5f)
            {
                float restOpacity = 1f - g * 2f;
                float aR = baseColor.A * restOpacity;
                float denom = 1f - aA * mask;
                float aREff = denom > 1e-4f ? (mask * aR * (1f - aA)) / denom : 0f;
                if (aREff > 0.002f)
                {
                    dc.FillCircle(center, dotSize, ArcSpecialParts.WithAlpha(baseColor, aREff));
                }
            }

            float radius = dotSize * (1f + g);
            float aAEff = aA * mask;
            if (aAEff > 0.002f)
            {
                dc.FillCircle(center, radius, ArcSpecialParts.WithAlpha(activeColor, aAEff));
            }
        }
    }

    /// <summary>
    /// Evaluates the elliptical radial opacity mask matching <c>TKCode.Arc.DotGridField.FadeMask</c>:
    /// opaque inside the inner 40% of an ellipse whose radii are 70% of the field's width and height,
    /// fading linearly to 0 at 100% of that ellipse.
    /// </summary>
    internal static float ComputeEdgeFade(float x, float y, float cx, float cy, float invRx, float invRy)
    {
        float nx = (x - cx) * invRx;
        float ny = (y - cy) * invRy;
        float dSq = nx * nx + ny * ny;
        if (dSq <= 0.16f) // 0.4^2
        {
            return 1f;
        }
        if (dSq >= 1f)
        {
            return 0f;
        }
        float d = MathF.Sqrt(dSq);
        return (1f - d) / 0.6f;
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? _rootRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(e.Position.X - b.Left, e.Position.Y - b.Top);
    }
}
