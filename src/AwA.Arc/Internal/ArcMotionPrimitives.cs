using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Motion choreography style for <see cref="ArcBlurSwap"/> (P2 BlurSwap, P26 Pop, ActionButton arrow, ThemeSwitcher rotation).
/// </summary>
public enum ArcSwapMode
{
    /// <summary>P2 BlurSwap: incoming rises 4px out of 4px blur (240ms enter); outgoing lifts -3px with 2px blur (160ms).</summary>
    BlurSwap,

    /// <summary>P2/P26 Pop: incoming scales from 0.6 out of 2px blur on Snappy spring; outgoing shrinks to 0.6 (160ms).</summary>
    Pop,

    /// <summary>ActionButton idle -> working/success: outgoing arrow leaves +8px right, incoming glyph pops in.</summary>
    ArrowOut,

    /// <summary>ActionButton working/success -> idle: incoming arrow glides in from -6px left, outgoing glyph shrinks out.</summary>
    ArrowIn,

    /// <summary>ThemeSwitcher light -> dark clockwise +/-30deg rotation + 0.7 scale swap.</summary>
    ThemeCw,

    /// <summary>ThemeSwitcher dark -> light counter-clockwise +/-30deg rotation + 0.7 scale swap.</summary>
    ThemeCcw,
}

/// <summary>
/// P2 / P26 presence-aware content swapper mirroring AtomUI.Arc's <c>ArcContentSwap</c> and <c>ButtonsGlyphSwap</c>.
/// Never animates on first mount; keeps outgoing content out-of-flow during its 160ms exit so layout size always matches
/// the incoming content; degrades cleanly to 120ms fade under Reduced motion and immediate replacement under Off.
/// </summary>
public sealed partial class ArcBlurSwap : Component
{
    private const int FullExitMs = 175;
    private const int ReducedExitMs = 135;

    private readonly State<int> _generation = new(0);
    private readonly State<bool> _hasExiting = new(false);

    private string? _lastKey;
    private Node? _lastNode;
    private Node? _exitingNode;
    private string? _exitingKey;
    private ArcSwapMode _activeMode = ArcSwapMode.BlurSwap;
    private IDisposable? _exitTimer;

    /// <summary>Identity key for the current content. Animations trigger only when this key changes after mount.</summary>
    public string ContentKey { get; set; } = "";

    /// <summary>Visual swap mode (default <see cref="ArcSwapMode.BlurSwap"/>).</summary>
    public ArcSwapMode Mode { get; set; } = ArcSwapMode.BlurSwap;

    /// <summary>Additional classes applied to the inline swap wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Current content node.</summary>
    public Node? Content { get; set; }

    protected override void OnUnmount()
    {
        _exitTimer?.Dispose();
        _exitTimer = null;
        _exitingNode = null;
        _exitingKey = null;
        _lastNode = null;
        _lastKey = null;
    }

    protected override Node Build()
    {
        var motion = ArcThemeManager.MotionLevel;
        string key = ContentKey ?? "";
        var mode = Mode;
        Node currentNode = Content ?? new Fragment();

        UseEffect(() =>
        {
            if (_lastKey is null)
            {
                _lastKey = key;
                _lastNode = currentNode;
                return null;
            }

            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                _lastNode = currentNode;
                return null;
            }

            var prevNode = _lastNode;
            var prevKey = _lastKey;
            _lastKey = key;
            _lastNode = currentNode;
            _activeMode = mode;

            _exitTimer?.Dispose();
            _exitTimer = null;

            if (motion != ArcMotionLevel.Off && prevNode is not null && Root?.Clock is { } clock)
            {
                _exitingNode = prevNode;
                _exitingKey = prevKey;
                int nextGen = _generation.Peek() + 1;
                _generation.Value = nextGen;
                _hasExiting.Value = true;

                int exitMs = motion == ArcMotionLevel.Full ? FullExitMs : ReducedExitMs;
                _exitTimer = clock.Schedule(TimeSpan.FromMilliseconds(exitMs), () =>
                {
                    _exitTimer = null;
                    if (!IsMounted) return;
                    if (_generation.Peek() == nextGen)
                    {
                        _exitingNode = null;
                        _exitingKey = null;
                        _hasExiting.Value = false;
                    }
                });
            }
            else
            {
                _exitingNode = null;
                _exitingKey = null;
                if (_hasExiting.Peek())
                {
                    _hasExiting.Value = false;
                }
            }

            return null;
        }, key, motion, mode);

        // Zero-frame-flash swap detection: on the exact frame ContentKey changes, render the new incoming
        // enter animation + previous outgoing exit animation immediately (before UseEffect commits state),
        // using the exact next generation key so UseEffect's state commit reuses both DOM nodes seamlessly.
        int storedGen = _generation.Value;
        bool isStartingSwap = _lastKey is not null
            && !string.Equals(_lastKey, key, StringComparison.Ordinal)
            && motion != ArcMotionLevel.Off
            && _lastNode is not null;

        int gen = isStartingSwap ? storedGen + 1 : storedGen;
        bool hasExiting = motion != ArcMotionLevel.Off && (isStartingSwap || (_hasExiting.Value && _exitingNode is not null));
        Node? exitNode = isStartingSwap ? _lastNode : _exitingNode;
        string? exitKey = isStartingSwap ? _lastKey : _exitingKey;
        ArcSwapMode effectiveMode = isStartingSwap ? mode : _activeMode;

        string? enterAnim = gen > 0 && motion != ArcMotionLevel.Off
            ? EnterClassFor(effectiveMode, motion == ArcMotionLevel.Full)
            : null;
        string? exitAnim = hasExiting
            ? ExitClassFor(effectiveMode, motion == ArcMotionLevel.Full)
            : null;

        var incoming = new Span
        {
            Key = gen == 0 ? "in-0" : FormattableString.Invariant($"in-{gen}-{key}"),
            Class = enterAnim is null
                ? "inline-flex items-center justify-center whitespace-nowrap"
                : "inline-flex items-center justify-center whitespace-nowrap " + enterAnim,
            Children = [currentNode],
        };

        var children = new NodeList(hasExiting ? 2 : 1);
        if (hasExiting && exitNode is not null)
        {
            var outgoing = new Span
            {
                Key = FormattableString.Invariant($"out-{gen}-{exitKey}"),
                Class = exitAnim is null
                    ? "pointer-events-none select-none absolute inset-0 flex items-center justify-center whitespace-nowrap"
                    : "pointer-events-none select-none absolute inset-0 flex items-center justify-center whitespace-nowrap " + exitAnim,
                Children = [exitNode],
            };
            outgoing.Attributes["aria-hidden"] = "true";
            children.Add(outgoing);
        }

        children.Add(incoming);

        var wrapper = new Span
        {
            Class = string.IsNullOrEmpty(Class)
                ? "relative inline-flex items-center justify-center whitespace-nowrap"
                : ArcParts.Cn("relative inline-flex items-center justify-center whitespace-nowrap", Class),
            Children = children,
        };
        wrapper.Attributes["data-slot"] = "arc-blur-swap";
        return wrapper;
    }

    private static string EnterClassFor(ArcSwapMode mode, bool full)
    {
        if (!full) return "animate-arc-fade-in";
        return mode switch
        {
            ArcSwapMode.Pop => "animate-arc-icon-pop",
            ArcSwapMode.ArrowOut => "animate-arc-icon-pop",
            ArcSwapMode.ArrowIn => "animate-arc-arrow-in",
            ArcSwapMode.ThemeCw => "animate-arc-theme-in-cw",
            ArcSwapMode.ThemeCcw => "animate-arc-theme-in-ccw",
            _ => "animate-arc-blur-swap",
        };
    }

    private static string ExitClassFor(ArcSwapMode mode, bool full)
    {
        if (!full) return "animate-arc-fade-out";
        return mode switch
        {
            ArcSwapMode.Pop => "animate-arc-icon-exit",
            ArcSwapMode.ArrowOut => "animate-arc-arrow-out",
            ArcSwapMode.ArrowIn => "animate-arc-icon-exit",
            ArcSwapMode.ThemeCw => "animate-arc-theme-out-cw",
            ArcSwapMode.ThemeCcw => "animate-arc-theme-out-ccw",
            _ => "animate-arc-blur-exit",
        };
    }
}

/// <summary>
/// P5 SpringWidth: faithful AwAUI port of AtomUI.Arc's <c>SpringSizeDecorator</c> (Width axis).
/// Smoothly springs width on <see cref="MotionValue"/> (default <see cref="ArcSpring.Morph"/>) with velocity
/// preservation when <see cref="ContentKey"/> changes, never animating on initial mount or passive resizes,
/// and releasing width back to intrinsic <c>auto</c> once settled.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ArcSpringWidth : Component
{
    private readonly MotionValue _width = new(0);
    private readonly Ref<Element> _innerRef = new();
    private readonly State<bool> _animating = new(false);

    private string? _lastKey;
    private double _lastNaturalWidth;

    /// <summary>Identity key that triggers a spring width transition whenever it changes after mount.</summary>
    public string ContentKey { get; set; } = "";

    /// <summary>Spring preset when width grows (defaults to <see cref="ArcSpring.Morph"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Morph;

    /// <summary>Optional spring preset when width shrinks; defaults to <see cref="Spring"/>.</summary>
    public ArcSpring? ShrinkSpring { get; set; }

    public string? Class { get; set; }
    public NodeList? Children { get; set; }

    protected override void OnUnmount()
    {
        _width.Dispose();
        _lastKey = null;
    }

    protected override Node Build()
    {
        string key = ContentKey ?? "";
        var spring = Spring;
        var shrinkSpring = ShrinkSpring;

        UseEffect(() =>
        {
            if (_lastKey is null)
            {
                _lastKey = key;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double w = MeasureInnerWidth();
                    if (w > 0.5)
                    {
                        _lastNaturalWidth = w;
                    }
                });
                return null;
            }

            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                return null;
            }
            _lastKey = key;

            var motion = ArcThemeManager.Peek().MotionLevel;
            var clock = Root?.Clock;
            double fromW = _animating.Peek()
                ? _width.Peek()
                : (_lastNaturalWidth > 0.5 ? _lastNaturalWidth : MeasureInnerWidth());

            if (motion != ArcMotionLevel.Full || clock is null || fromW <= 0.5)
            {
                _width.Stop();
                _animating.Value = false;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double w = MeasureInnerWidth();
                    if (w > 0.5) _lastNaturalWidth = w;
                });
                return null;
            }

            if (!_animating.Peek())
            {
                _width.Jump(fromW);
            }
            _animating.Value = true;

            bool cancelled = false;
            Root?.RequestAfterLayout(() =>
            {
                if (cancelled || !IsMounted) return;
                double targetW = MeasureInnerWidth();
                if (targetW <= 0.5 || Math.Abs(targetW - fromW) < 0.75)
                {
                    if (targetW > 0.5) _lastNaturalWidth = targetW;
                    _width.Stop();
                    _animating.Value = false;
                    return;
                }

                _lastNaturalWidth = targetW;
                var effectiveSpring = targetW < fromW && shrinkSpring.HasValue ? shrinkSpring.Value : spring;
                _width.AnimateTo(Root?.Clock, targetW, effectiveSpring, onSettled: () =>
                {
                    if (!cancelled && IsMounted)
                    {
                        _animating.Value = false;
                    }
                });
            });

            return () => { cancelled = true; };
        }, key, spring, shrinkSpring);

        var motion = ArcThemeManager.MotionLevel;
        bool animating = _animating.Value;
        double animatedWidth = animating ? _width.Value : _width.Peek();

        // Zero-frame-flash width lock: on the exact frame ContentKey changes (before UseEffect fires),
        // immediately hold the previously measured natural width so layout NEVER jumps to the new width
        // for 1 frame and snaps back!
        bool keyChanged = _lastKey is not null
            && !string.Equals(_lastKey, key, StringComparison.Ordinal);
        bool holdPrevWidth = !animating && keyChanged && motion == ArcMotionLevel.Full && _lastNaturalWidth > 0.5;
        bool lockWidth = animating || holdPrevWidth;
        double effectiveWidth = animating ? animatedWidth : _lastNaturalWidth;

        var inner = new Span
        {
            Ref = _innerRef,
            Class = "inline-flex items-center justify-center whitespace-nowrap shrink-0",
            Children = Children ?? new NodeList(),
        };

        var outer = new Span
        {
            Class = ArcParts.Cn("relative inline-flex items-center justify-center whitespace-nowrap", Class),
            Style = lockWidth
                ? FormattableString.Invariant($"width: {Math.Max(0.0, effectiveWidth):0.##}px;")
                : null,
            Children = [inner],
        };
        outer.Attributes["data-slot"] = "arc-spring-width";
        if (lockWidth)
        {
            outer.Attributes["data-animating"] = "true";
        }
        return outer;
    }

    private double MeasureInnerWidth()
    {
        if (_innerRef.Current is not { IsAttached: true } el) return 0;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        return rect.IsFinite ? rect.Width : 0;
    }
}

/// <summary>
/// P15 StrokeDraw: renders an SVG path (24x24 Lucide coordinates) with an animated stroke-draw sweep
/// driven by <see cref="MotionValue"/> + <see cref="Stroke"/> dashes/dash-offset.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ArcStrokeDraw : Component
{
    private readonly MotionValue _progress = new(0);
    private string? _cachedPathData;
    private float _cachedSize;
    private VectorPath? _cachedVectorPath;
    private float _cachedTotalLen = 1f;

    /// <summary>SVG path data in a 24x24 viewBox (e.g. Check = "M20 6 9 17l-5-5").</summary>
    public string PathData { get; set; } = "";

    /// <summary>Rendered square size in logical pixels.</summary>
    public float Size { get; set; } = 14f;

    /// <summary>Stroke width in logical pixels.</summary>
    public float StrokeWidth { get; set; } = 2.0f;

    /// <summary>Stroke color; defaults to <see cref="ArcDesignTokens.ControlGlyph"/>.</summary>
    public Color? StrokeColor { get; set; }

    /// <summary>Spring preset for the stroke draw-in.</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Snappy;

    public string? Class { get; set; }

    protected override void OnUnmount()
    {
        _progress.Dispose();
        _cachedVectorPath = null;
        _cachedPathData = null;
    }

    protected override Node Build()
    {
        var color = StrokeColor ?? ArcThemeManager.Tokens.ControlGlyph;
        var pathData = PathData ?? "";
        var spring = Spring;

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
            {
                _progress.Jump(0);
                _progress.AnimateTo(clock, 1.0, spring);
            }
            else
            {
                _progress.Jump(1.0);
            }
            return null;
        }, pathData, spring);

        if (!string.Equals(_cachedPathData, pathData, StringComparison.Ordinal) || Math.Abs(_cachedSize - Size) > 0.01f)
        {
            _cachedPathData = pathData;
            _cachedSize = Size;
            var contours = ArcPathMorph.ParseAndResample(pathData, 24);
            float scale = Size / 24f;
            _cachedTotalLen = Math.Max(1f, ArcPathMorph.TotalLength(contours, scale));
            _cachedVectorPath = ArcPathMorph.InterpolateToPath(contours, contours, 0, scale);
        }

        double p = Math.Clamp(_progress.Value, 0.0, 1.0);
        float drawn = (float)(_cachedTotalLen * p);
        float gap = _cachedTotalLen + 4f;
        var vectorPath = _cachedVectorPath;
        float strokeWidth = StrokeWidth;
        bool complete = p >= 0.995;

        return new PaintSurface((dc, rect) =>
        {
            if (vectorPath is null || drawn <= 0.01f) return;
            var stroke = complete
                ? new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round)
                : new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round, dashes: [drawn, gap], dashOffset: 0f);
            dc.StrokePath(vectorPath, color, stroke);
        })
        {
            Width = Size,
            Height = Size,
            Class = ArcParts.Cn("shrink-0 pointer-events-none", Class),
        };
    }
}

/// <summary>
/// P6 SpringSizeDisclosure: faithful port of AtomUI.Arc's <c>SpringSizeDecorator</c> (Height mode).
/// Collapses to literally 0px (unmounted content) when closed and settled, and springs real numeric
/// height on <see cref="MotionValue"/> (<see cref="ArcSpring.Smooth"/>) with velocity preservation
/// when opening or closing — avoiding CSS Grid <c>0fr</c> discrete/intrinsic-height issues.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ArcSpringDisclosure : Component
{
    private readonly MotionValue _height = new(0);
    private readonly Ref<Element> _innerRef = new();
    private readonly State<bool> _mounted = new(false);
    private readonly State<bool> _animating = new(false);
    private bool _initialized;
    private bool _wasOpen;
    private double _lastNaturalHeight = 40.0;

    /// <summary>Whether the disclosure panel is expanded.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Spring preset used for expand/collapse (defaults to <see cref="ArcSpring.Smooth"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Smooth;

    public string? Class { get; set; }
    public NodeList? Children { get; set; }

    protected override void OnUnmount() => _height.Dispose();

    protected override Node Build()
    {
        bool open = IsOpen;
        var spring = Spring;

        bool storedMounted = _mounted.Value;
        bool storedAnimating = _animating.Value;
        double h = storedAnimating ? _height.Value : _height.Peek();

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _wasOpen = open;
                _mounted.Value = open;
                _animating.Value = false;
                if (!open)
                {
                    _height.Jump(0);
                }
                return null;
            }

            if (open == _wasOpen)
            {
                return null;
            }
            _wasOpen = open;

            var motion = ArcThemeManager.Peek().MotionLevel;
            var clock = Root?.Clock;

            if (motion != ArcMotionLevel.Full || clock is null)
            {
                _height.Stop();
                _animating.Value = false;
                _mounted.Value = open;
                return null;
            }

            if (open)
            {
                if (!_animating.Peek())
                {
                    _height.Jump(0);
                }
                _mounted.Value = true;
                _animating.Value = true;

                bool cancelled = false;
                Root?.RequestAfterLayout(() =>
                {
                    if (cancelled || !IsMounted || !IsOpen) return;
                    double target = _innerRef.Current is { IsAttached: true } el
                        ? (el.BoundingRect.Height > 0f ? el.BoundingRect.Height : el.GetBoundingClientRect().Height)
                        : 0;
                    if (target > 0.5)
                    {
                        _lastNaturalHeight = target;
                        _height.AnimateTo(Root?.Clock, target, spring, onSettled: () =>
                        {
                            if (!cancelled && IsMounted && IsOpen)
                            {
                                _animating.Value = false;
                            }
                        });
                    }
                    else
                    {
                        _animating.Value = false;
                    }
                });

                return () => { cancelled = true; };
            }
            else
            {
                double currentH = _animating.Peek()
                    ? _height.Peek()
                    : (_innerRef.Current is { IsAttached: true } el
                        ? (el.BoundingRect.Height > 0f ? el.BoundingRect.Height : el.GetBoundingClientRect().Height)
                        : _lastNaturalHeight);

                if (currentH > 0.5)
                {
                    _lastNaturalHeight = Math.Max(_lastNaturalHeight, currentH);
                    if (!_animating.Peek())
                    {
                        _height.Jump(currentH);
                    }
                    _animating.Value = true;

                    bool cancelled = false;
                    _height.AnimateTo(clock, 0, spring, onSettled: () =>
                    {
                        if (!cancelled && IsMounted && !IsOpen)
                        {
                            _animating.Value = false;
                            _mounted.Value = false;
                        }
                    });
                    return () => { cancelled = true; };
                }

                _animating.Value = false;
                _mounted.Value = false;
                return null;
            }
        }, open, spring);

        bool mounted = _initialized ? storedMounted : open;
        bool animating = _initialized ? storedAnimating : false;

        if (!mounted && !open)
        {
            return new Fragment([]);
        }

        var inner = new Div
        {
            Ref = _innerRef,
            Class = "w-full",
            Children = Children ?? [],
        };

        if (animating)
        {
            double clampedH = Math.Max(0.0, h);
            double fadeDenom = Math.Max(1.0, Math.Min(_lastNaturalHeight, 44.0));
            double opacity = Math.Clamp(clampedH / fadeDenom, 0.0, 1.0);
            var clip = new Div
            {
                Class = ArcParts.Cn("w-full overflow-hidden", Class),
                Style = FormattableString.Invariant($"height: {clampedH:0.##}px; opacity: {opacity:0.###};"),
                Children = [inner],
            };
            clip.Attributes["data-slot"] = "arc-disclosure";
            clip.Attributes["data-state"] = open ? "open" : "closed";
            return clip;
        }

        var rest = new Div
        {
            Class = ArcParts.Cn("w-full", Class),
            Children = [inner],
        };
        rest.Attributes["data-slot"] = "arc-disclosure";
        rest.Attributes["data-state"] = "open";
        return rest;
    }
}

/// <summary>
/// P14 RollingDigits: splits a formatted number string via <see cref="ArcFormatting.ToParts"/> and renders
/// each numeric digit inside a vertical 0..9 odometer reel transitioning on Arc's Smooth spring.
/// </summary>
public sealed partial class ArcRollingDigits : Component
{
    private static readonly string[] s_digits = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private static readonly string[] s_digitTransforms =
    [
        "transform: translateY(0%);",
        "transform: translateY(-10%);",
        "transform: translateY(-20%);",
        "transform: translateY(-30%);",
        "transform: translateY(-40%);",
        "transform: translateY(-50%);",
        "transform: translateY(-60%);",
        "transform: translateY(-70%);",
        "transform: translateY(-80%);",
        "transform: translateY(-90%);",
    ];

    public string Text { get; set; } = "0";
    public string? Class { get; set; }

    protected override Node Build()
    {
        var parts = ArcFormatting.ToParts(Text ?? "0", CultureInfo.InvariantCulture);
        var nodes = new NodeList(parts.Count);

        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (part.Kind == FormattedPartKind.Digit && part.Text.Length == 1 && part.Text[0] is >= '0' and <= '9')
            {
                int digit = part.Text[0] - '0';
                var reelItems = new NodeList(10);
                for (int d = 0; d <= 9; d++)
                {
                    reelItems.Add(new Span
                    {
                        Class = "flex h-[1.15em] items-center justify-center leading-none",
                        Children = [new UIText(s_digits[d])],
                    });
                }

                nodes.Add(new Span
                {
                    Key = $"d-{parts.Count - i}",
                    Class = "inline-block h-[1.15em] overflow-hidden align-bottom",
                    Children =
                    [
                        new Span
                        {
                            Class = "arc-digit-reel flex flex-col items-center",
                            Style = s_digitTransforms[digit],
                            Children = reelItems,
                        },
                    ],
                });
            }
            else
            {
                nodes.Add(new Span
                {
                    Key = $"lit-{i}-{part.Text}",
                    Class = "inline-block leading-none",
                    Children = [new UIText(part.Text)],
                });
            }
        }

        return new Span
        {
            Class = ArcParts.Cn("inline-flex items-baseline tabular-nums", Class),
            Children = nodes,
        };
    }
}
