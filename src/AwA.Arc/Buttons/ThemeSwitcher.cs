using System;
using System.Diagnostics.CodeAnalysis;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Viewport reveal transition style for <see cref="ThemeSwitcher"/>.</summary>
public enum ThemeSwitcherVariant
{
    Reveal,
    Eclipse,
    Split,
    Rise,
}

/// <summary>
/// Interactive light/dark appearance toggle bound reactively to <see cref="ArcThemeManager.Current"/>,
/// with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Snapshot bitmap and frame timer are disposed in Component.OnUnmount.")]
public sealed partial class ThemeSwitcher : Component
{
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _btnRef = new();
    private readonly Ref<Element> _overlaySurfaceRef = new();
    private readonly State<bool> _overlayActive = new(false);
    private Action<DrawingSurfacePaintContext>? _overlayDrawDelegate;
    private Action? _frameTickAction;
    private Bitmap? _snapshot;
    private Point _origin;
    private bool _hasOrigin;
    private ThemeSwitcherVariant _activeVariant = ThemeSwitcherVariant.Reveal;
    private double _progress = -1.0;
    private TimeSpan _animStart;
    private UIClock? _animClock;
    private IDisposable? _frameTimer;
    private int _overlayPaintVersion;
    private int _buildCount;
    private int _paintCount;

    public ControlSize Size { get; set; } = ControlSize.Medium;
    public ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;
    public ThemeSwitcherVariant Transition { get; set; } = ThemeSwitcherVariant.Reveal;
    public bool IsIconOnly { get; set; }
    public bool ShowLabel { get; set; }
    public string Text { get; set; } = "Switch theme";
    public string? Class { get; set; }
    public Action<bool>? OnToggle { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for zero-DOM-rebuild verification
    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;
    internal bool IsTransitionRunning => _frameTimer is not null;
    internal double TransitionProgress => _progress;

    protected override void OnUnmount()
    {
        ClearTransition();
        _overlayDrawDelegate = null;
        _frameTickAction = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        bool overlayActive = _overlayActive.Value;
        bool iconOnly = IsIconOnly && !ShowLabel;

        string? squareClass = iconOnly ? Size switch
        {
            ControlSize.Small => "size-[var(--arc-control-sm)] min-h-0 px-0 rounded-[12px] hover:shadow-none",
            ControlSize.Large => "size-[var(--arc-control-lg)] min-h-0 px-0 hover:shadow-none",
            _ => "size-[38px] min-h-[38px] px-0 rounded-[12px] hover:shadow-none",
        } : (Variant == ButtonVariant.Secondary ? "hover:border-border-strong" : null);

        string iconSizeClass = Size switch
        {
            ControlSize.Small => "size-4 shrink-0 pointer-events-none",
            ControlSize.Large => "size-5 shrink-0 pointer-events-none",
            _ => "size-[18px] shrink-0 pointer-events-none",
        };

        var iconSwap = new ArcBlurSwap
        {
            ContentKey = isDark ? "dark" : "light",
            Mode = isDark ? ArcSwapMode.ThemeCw : ArcSwapMode.ThemeCcw,
            Class = Size switch
            {
                ControlSize.Small => "size-4 shrink-0",
                ControlSize.Large => "size-5 shrink-0",
                _ => "size-[18px] shrink-0",
            },
            Content = ArcParts.Glyph(isDark ? ArcIcons.Moon : ArcIcons.Sun, iconSizeClass),
        };

        var iconWrap = new Span
        {
            Class = "inline-flex items-center justify-center shrink-0",
            Children = [iconSwap],
        };
        iconWrap.Attributes["data-slot"] = "arc-theme-icon-wrap";
        iconWrap.Attributes["aria-hidden"] = "true";

        var children = new NodeList { iconWrap };
        if (!iconOnly)
        {
            string label = !string.IsNullOrEmpty(Text) ? Text : (isDark ? "Dark" : "Light");
            children.Add(new UIText(label));
        }

        var attrs = new AttributeDictionary(Rest);
        attrs["data-theme"] = isDark ? "dark" : "light";
        attrs["data-transition"] = TransitionName(Transition);
        attrs["aria-pressed"] = isDark ? "true" : "false";
        attrs["aria-label"] ??= isDark ? "Switch to light mode" : "Switch to dark mode";

        var button = new Button
        {
            Key = "trigger",
            Variant = Variant,
            Size = Size,
            Ref = Ref ?? _btnRef,
            Class = ArcParts.Cn(squareClass, Class),
            OnClick = HandleClick,
            Children = children,
            Rest = attrs,
        };

        var nodes = new NodeList { button };
        if (overlayActive && _snapshot is { IsDisposed: false } && _progress >= 0.0)
        {
            _overlayDrawDelegate ??= PaintOverlaySurface;
            var surface = new DrawingSurface(_overlayDrawDelegate)
            {
                Key = "theme-transition-surface",
                Ref = _overlaySurfaceRef,
                PaintVersion = _overlayPaintVersion,
                AlwaysRepaint = false,
                ClipToBounds = true,
                Class = "block w-full h-full pointer-events-none",
            };

            var overlay = new Div
            {
                Class = "fixed inset-0 z-[9999] pointer-events-none",
                Children = [surface],
            };
            overlay.Attributes["aria-hidden"] = "true";
            overlay.Attributes["data-slot"] = "arc-theme-transition";

            nodes.Add(new Portal
            {
                Key = "transition-overlay",
                ZOrder = OverlayZOrder.Tooltip + 1000,
                Children = [overlay],
            });
        }

        return new Fragment { Children = nodes };
    }

    private void HandleClick(PointerEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }

        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        bool nextDark = !isDark;

        UIRoot? root = Root;
        UIClock? clock = root?.Clock;

        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && clock is not null)
        {
            // Release any prior snapshot BEFORE capturing a new full-viewport unmanaged Bitmap (avoids 2x peak RAM).
            ClearTransition();

            if (root?.CaptureSnapshot() is { } snapshot)
            {
                Element? btnEl = (Ref ?? _btnRef).Current ?? e.CurrentTarget as Element;
                Rect btnRect = btnEl?.GetBoundingClientRect() ?? Rect.Empty;
                if (!btnRect.IsEmpty)
                {
                    _origin = btnRect.Center;
                    _hasOrigin = true;
                }
                else
                {
                    _origin = e.Position;
                    _hasOrigin = e.Position.X > 0f || e.Position.Y > 0f;
                }

                _snapshot = snapshot;
                _activeVariant = Transition;
                _animStart = clock.Now;
                _progress = 0.0;
                _overlayPaintVersion++;

                try
                {
                    ArcThemeManager.Apply(t => t.Dark(nextDark));
                    OnToggle?.Invoke(nextDark);
                }
                catch
                {
                    ClearTransition();
                    if (_overlayActive.Peek())
                    {
                        _overlayActive.Value = false;
                    }
                    throw;
                }

                _overlayActive.Value = true;
                if (_overlaySurfaceRef.Current is DrawingSurfaceElement dse)
                {
                    dse.InvalidatePaint();
                }
                StartTransitionLoop(clock);
                return;
            }
        }

        ArcThemeManager.Apply(t => t.Dark(nextDark));
        OnToggle?.Invoke(nextDark);
    }

    private void StartTransitionLoop(UIClock clock)
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _animClock = clock;
        ScheduleNextFrame();
    }

    private void ScheduleNextFrame()
    {
        if (!IsMounted || _animClock is null || _snapshot is null || _snapshot.IsDisposed)
        {
            return;
        }
        _frameTickAction ??= StepTransitionFrame;
        _frameTimer = _animClock.Schedule(FrameStep, _frameTickAction);
    }

    private void StepTransitionFrame()
    {
        _frameTimer = null;
        if (!IsMounted || _animClock is null || _snapshot is null || _snapshot.IsDisposed)
        {
            ClearTransition();
            if (IsMounted && _overlayActive.Peek())
            {
                _overlayActive.Value = false;
            }
            return;
        }

        double durationMs = ArcMotionPresets.Considered.TotalMilliseconds;
        double raw = (_animClock.Now - _animStart).TotalMilliseconds / durationMs;
        if (raw >= 1.0)
        {
            ClearTransition();
            _overlayActive.Value = false;
            return;
        }

        _progress = Math.Clamp(raw, 0.0, 1.0);
        _overlayPaintVersion++;
        if (_overlaySurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
        ScheduleNextFrame();
    }

    private void ClearTransition()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _animClock = null;
        _snapshot?.Dispose();
        _snapshot = null;
        _progress = -1.0;
    }

    private void PaintOverlaySurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        if (_snapshot is { IsDisposed: false } activeSnapshot && _progress >= 0.0)
        {
            PaintOverlay(ctx.DrawingContext, ctx.ContentBox, activeSnapshot, _activeVariant, _origin, _hasOrigin, _progress);
        }
    }

    private static void PaintOverlay(
        DrawingContext dc,
        Rect rect,
        Bitmap snapshot,
        ThemeSwitcherVariant variant,
        Point origin,
        bool hasOrigin,
        double progress)
    {
        if (snapshot.IsDisposed || rect.IsEmpty)
        {
            return;
        }

        double eased = CubicBezierInOut(Math.Clamp(progress, 0.0, 1.0));
        var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
        pb.AddRect(rect);

        switch (variant)
        {
            case ThemeSwitcherVariant.Reveal:
            {
                Point center = hasOrigin ? origin : rect.Center;
                float maxDist = MaxDistanceToCorners(center, rect);
                float radius = (float)(maxDist * eased);
                if (radius > 0.5f)
                {
                    pb.AddCircle(center, radius);
                }
                break;
            }
            case ThemeSwitcherVariant.Eclipse:
            {
                float diag = MathF.Sqrt(rect.Width * rect.Width + rect.Height * rect.Height);
                float radius = diag * 0.85f;
                Point rectCenter = rect.Center;
                float ux = 0.70710678f;
                float uy = 0.70710678f;
                if (hasOrigin)
                {
                    float dx = origin.X - rectCenter.X;
                    float dy = origin.Y - rectCenter.Y;
                    float len = MathF.Sqrt(dx * dx + dy * dy);
                    if (len > 4f)
                    {
                        ux = dx / len;
                        uy = dy / len;
                    }
                }
                float startDist = radius + diag * 0.5f;
                float currentDist = (float)(startDist * (1.0 - eased));
                var discCenter = new Point(rectCenter.X + ux * currentDist, rectCenter.Y + uy * currentDist);
                if (radius > 0.5f)
                {
                    pb.AddCircle(discCenter, radius);
                }
                break;
            }
            case ThemeSwitcherVariant.Split:
            {
                float width = (float)(rect.Width * eased);
                if (width > 0.5f)
                {
                    pb.AddRect(new Rect(rect.X + (rect.Width - width) * 0.5f, rect.Y, width, rect.Height));
                }
                break;
            }
            case ThemeSwitcherVariant.Rise:
            {
                float height = (float)(rect.Height * eased);
                if (height > 0.5f)
                {
                    pb.AddRect(new Rect(rect.X, rect.Bottom - height, rect.Width, height));
                }
                break;
            }
        }

        VectorPath excludePath = pb.ToPath();
        dc.Save();
        dc.ClipPath(excludePath);
        dc.DrawImage(snapshot, rect);
        dc.Restore();
    }

    private static float MaxDistanceToCorners(Point origin, Rect rect)
    {
        float d0 = Distance(origin, rect.TopLeft);
        float d1 = Distance(origin, rect.TopRight);
        float d2 = Distance(origin, rect.BottomLeft);
        float d3 = Distance(origin, rect.BottomRight);
        return MathF.Max(MathF.Max(d0, d1), MathF.Max(d2, d3));
    }

    private static float Distance(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static double CubicBezierInOut(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        // Arc EaseInOut: cubic-bezier(0.65, 0, 0.35, 1)
        const double x1 = 0.65;
        const double y1 = 0.0;
        const double x2 = 0.35;
        const double y2 = 1.0;

        double u = t;
        for (int i = 0; i < 8; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - (bx - t) / dx, 0.0, 1.0);
        }

        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    private static string TransitionName(ThemeSwitcherVariant variant) => variant switch
    {
        ThemeSwitcherVariant.Eclipse => "eclipse",
        ThemeSwitcherVariant.Split => "split",
        ThemeSwitcherVariant.Rise => "rise",
        _ => "reveal",
    };
}
