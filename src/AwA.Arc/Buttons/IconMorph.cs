using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// P16 PathMorph icon transition: geometrically interpolates aligned vector contours between two built-in
/// <see cref="ArcIcons"/> glyphs on <see cref="ArcSpring.Morph"/>, falling back to a smooth blur-scale swap
/// for custom <see cref="SvgDocument"/> inputs without raw path data.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Frame timer is disposed in Component.OnUnmount.")]
public sealed partial class IconMorph : Component
{
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action? _stepAction;
    private UIClock? _clock;
    private IDisposable? _frameTimer;

    private double _current;
    private double _velocity;
    private double _target;
    private double _springX0;
    private double _springV0;
    private TimeSpan _springStart;
    private bool _initialized;

    private string? _cachedFromPath;
    private string? _cachedToPath;
    private List<ArcPathMorph.Contour>? _alignedFrom;
    private List<ArcPathMorph.Contour>? _alignedTo;
    private DisplayList? _cachedDisplayList0;
    private DisplayList? _cachedDisplayList1;
    private VectorPath? _cachedMidPath;
    private double _cachedMidT = double.NaN;
    private float _pixelSize = 20f;
    private Color _strokeColor;
    private float _lastBuiltSize = float.NaN;
    private Color _lastBuiltColor;
    private int _paintVersion;
    private int _buildCount;
    private int _paintCount;

    public SvgDocument? Icon { get; set; }
    public SvgDocument? SecondaryIcon { get; set; }
    public bool IsToggled { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public string? AriaLabel { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for zero-DOM-rebuild verification
    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;
    internal bool IsAnimating => _frameTimer is not null;
    internal double MorphProgress => _initialized ? _current : (IsToggled ? 1.0 : 0.0);

    protected override void OnUnmount()
    {
        StopLoop();
        _alignedFrom = null;
        _alignedTo = null;
        _cachedFromPath = null;
        _cachedToPath = null;
        _cachedDisplayList0 = null;
        _cachedDisplayList1 = null;
        _cachedMidPath = null;
        _cachedMidT = double.NaN;
        _drawDelegate = null;
        _stepAction = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool toggled = IsToggled;
        double target = toggled ? 1.0 : 0.0;
        var motionLevel = ArcThemeManager.MotionLevel;

        string? fromPath = ArcIcons.GetPathData(Icon);
        string? toPath = ArcIcons.GetPathData(SecondaryIcon);
        bool canMorph = !string.IsNullOrEmpty(fromPath) && !string.IsNullOrEmpty(toPath);

        if (!_initialized)
        {
            _current = target;
            _target = target;
            _velocity = 0.0;
        }

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                JumpTo(target, invalidate: false);
                return null;
            }

            if (motionLevel != ArcMotionLevel.Full || !canMorph)
            {
                JumpTo(target, invalidate: canMorph);
            }
            else
            {
                AnimateTo(Root?.Clock, target);
            }
            return null;
        }, target, motionLevel, canMorph);

        string boxSize = Size switch
        {
            ControlSize.Small => "size-4",
            ControlSize.Large => "size-6",
            _ => "size-5",
        };

        float pixelSize = Size switch
        {
            ControlSize.Small => 16f,
            ControlSize.Large => 24f,
            _ => 20f,
        };

        NodeList visualChildren;
        if (canMorph)
        {
            bool pathsChanged = !string.Equals(_cachedFromPath, fromPath, StringComparison.Ordinal)
                || !string.Equals(_cachedToPath, toPath, StringComparison.Ordinal);
            if (pathsChanged)
            {
                _cachedFromPath = fromPath;
                _cachedToPath = toPath;
                var contoursA = ArcPathMorph.ParseAndResample(fromPath!);
                var contoursB = ArcPathMorph.ParseAndResample(toPath!);
                (_alignedFrom, _alignedTo) = ArcPathMorph.Align(contoursA, contoursB);
            }

            var tokens = ArcThemeManager.Tokens;
            var strokeColor = tokens.Foreground;
            _pixelSize = pixelSize;
            _strokeColor = strokeColor;

            if (pathsChanged || !_lastBuiltSize.Equals(pixelSize) || _lastBuiltColor != strokeColor)
            {
                _lastBuiltSize = pixelSize;
                _lastBuiltColor = strokeColor;
                _cachedDisplayList0 = null;
                _cachedDisplayList1 = null;
                _cachedMidPath = null;
                _cachedMidT = double.NaN;
                _paintVersion++;
            }

            _drawDelegate ??= PaintSurface;
            var surface = new DrawingSurface(_drawDelegate)
            {
                Key = "icon-morph-surface",
                Ref = _surfaceRef,
                Width = pixelSize,
                Height = pixelSize,
                PaintVersion = _paintVersion,
                AlwaysRepaint = false,
                ClipToBounds = true,
                Class = "shrink-0 pointer-events-none",
            };
            surface.Attributes["aria-hidden"] = "true";
            visualChildren = [surface];
        }
        else
        {
            StopLoop();
            string glyphSize = boxSize + " shrink-0 pointer-events-none";
            visualChildren = new NodeList();
            if (Icon is not null)
            {
                var primary = new Div
                {
                    Class = toggled
                        ? "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-0 scale-75 -rotate-45"
                        : "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-100 scale-100 rotate-0",
                    Style = toggled ? "filter: blur(2px);" : "filter: blur(0px);",
                    Children = [ArcParts.Glyph(Icon, glyphSize)],
                };
                primary.Attributes["aria-hidden"] = "true";
                visualChildren.Add(primary);
            }

            if (SecondaryIcon is not null)
            {
                var secondary = new Div
                {
                    Class = toggled
                        ? "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-100 scale-100 rotate-0"
                        : "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-0 scale-75 rotate-45",
                    Style = toggled ? "filter: blur(0px);" : "filter: blur(2px);",
                    Children = [ArcParts.Glyph(SecondaryIcon, glyphSize)],
                };
                secondary.Attributes["aria-hidden"] = "true";
                visualChildren.Add(secondary);
            }
        }

        if (OnClick is not null)
        {
            string buttonBox = Size switch
            {
                ControlSize.Small => "size-[var(--arc-control-sm)]",
                ControlSize.Large => "size-[var(--arc-control-lg)]",
                _ => "size-[var(--arc-control-md)]",
            };

            var button = ArcParts.Style(
                new UIButton
                {
                    Disabled = Disabled,
                    OnClick = OnClick,
                    Children =
                    [
                        new Div
                        {
                            Class = ArcParts.Cn("relative inline-flex items-center justify-center", boxSize),
                            Children = visualChildren,
                        },
                    ],
                },
                "arc-icon-morph",
                ArcParts.Cn(
                    "inline-flex shrink-0 items-center justify-center rounded-control text-foreground arc-press-96 outline-none cursor-pointer " +
                    "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:pointer-events-none disabled:opacity-45",
                    buttonBox),
                Class,
                Rest);
            button.Attributes["type"] = "button";
            button.Attributes["data-toggled"] = toggled ? "true" : "false";
            button.Attributes["aria-pressed"] = toggled ? "true" : "false";
            if (!string.IsNullOrEmpty(AriaLabel))
            {
                button.Attributes["aria-label"] ??= AriaLabel;
            }
            return button;
        }

        var container = ArcParts.Style(
            new Div { Children = visualChildren },
            "arc-icon-morph",
            ArcParts.Cn("relative inline-flex shrink-0 items-center justify-center", boxSize),
            Class,
            Rest);
        container.Attributes["data-toggled"] = toggled ? "true" : "false";
        if (!string.IsNullOrEmpty(AriaLabel))
        {
            container.Attributes["aria-label"] ??= AriaLabel;
        }
        return container;
    }

    private void JumpTo(double value, bool invalidate)
    {
        StopLoop();
        bool changed = Math.Abs(_current - value) > 1e-6 || Math.Abs(_target - value) > 1e-6;
        _current = value;
        _target = value;
        _velocity = 0.0;
        if (invalidate && changed)
        {
            InvalidateSurfacePaint();
        }
    }

    private void AnimateTo(UIClock? clock, double target)
    {
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            JumpTo(target, invalidate: true);
            return;
        }

        // Preserve live position & velocity if interrupted mid-flight
        if (_frameTimer is not null && _clock is not null)
        {
            double runningElapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
            var (liveDx, liveV) = SpringSolver.Evaluate(ArcMotionPresets.Morph, _springX0, _springV0, runningElapsed);
            _current = _target + liveDx;
            _velocity = liveV;
        }

        if (Math.Abs(_current - target) < 1e-4 && Math.Abs(_velocity) < 1e-3)
        {
            JumpTo(target, invalidate: true);
            return;
        }

        StopLoop();
        _clock = clock;
        _target = target;
        _springX0 = _current - target;
        _springV0 = _velocity;
        _springStart = clock.Now;
        ScheduleNextFrame();
    }

    private void ScheduleNextFrame()
    {
        if (!IsMounted || _clock is null)
        {
            return;
        }
        _stepAction ??= StepSpring;
        _frameTimer = _clock.Schedule(FrameStep, _stepAction);
    }

    private void StepSpring()
    {
        _frameTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopLoop();
            return;
        }

        double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
        var (dx, v) = SpringSolver.Evaluate(ArcMotionPresets.Morph, _springX0, _springV0, elapsed);
        if ((Math.Abs(dx) < 0.002 && Math.Abs(v) < 0.01) || elapsed > 8.0)
        {
            _current = _target;
            _velocity = 0.0;
            StopLoop();
            InvalidateSurfacePaint();
            return;
        }

        _current = _target + dx;
        _velocity = v;
        InvalidateSurfacePaint();
        ScheduleNextFrame();
    }

    private void StopLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _clock = null;
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        if (_alignedFrom is null || _alignedTo is null)
        {
            return;
        }

        double t = _initialized ? _current : _target;
        float scale = _pixelSize / 24f;
        var stroke = new Stroke(1.75f * scale, StrokeCap.Round, StrokeJoin.Round);
        var dc = ctx.DrawingContext;
        bool hasOffset = ctx.ContentBox.X != 0f || ctx.ContentBox.Y != 0f;
        if (hasOffset)
        {
            dc.Save();
            dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);
        }

        try
        {
            if (Math.Abs(t) <= 1e-4)
            {
                _cachedDisplayList0 ??= RecordGlyphDisplayList(
                    ArcPathMorph.InterpolateToPath(_alignedFrom, _alignedTo, 0.0, scale),
                    _strokeColor,
                    stroke);
                dc.DrawDisplayList(_cachedDisplayList0);
            }
            else if (Math.Abs(t - 1.0) <= 1e-4)
            {
                _cachedDisplayList1 ??= RecordGlyphDisplayList(
                    ArcPathMorph.InterpolateToPath(_alignedFrom, _alignedTo, 1.0, scale),
                    _strokeColor,
                    stroke);
                dc.DrawDisplayList(_cachedDisplayList1);
            }
            else
            {
                if (_cachedMidPath is null || Math.Abs(_cachedMidT - t) > 1e-6)
                {
                    _cachedMidT = t;
                    _cachedMidPath = ArcPathMorph.InterpolateToPath(_alignedFrom, _alignedTo, t, scale);
                }
                dc.StrokePath(_cachedMidPath, _strokeColor, stroke);
            }
        }
        finally
        {
            if (hasOffset)
            {
                dc.Restore();
            }
        }
    }

    private static DisplayList RecordGlyphDisplayList(VectorPath path, Color strokeColor, Stroke stroke)
    {
        using var dc = new DrawingContext(16);
        dc.StrokePath(path, strokeColor, stroke);
        return dc.Finish();
    }
}
