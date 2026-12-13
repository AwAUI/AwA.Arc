using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Presentation mode when <see cref="FullScreenPanel"/> enters full screen.</summary>
public enum FullScreenMode
{
    Overlay,
    Viewport,
}

/// <summary>
/// Container panel that expands its content seamlessly into a full-viewport overlay portal
/// with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP
/// spring expansion from the inline card geometry, and global Escape key exit.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class FullScreenPanel : Component
{
    private readonly ControllableState<bool> _fullScreen = new();
    private readonly MotionValue _morphProgress = new(1.0);
    private readonly Ref<Element> _inlineRef = new();
    private readonly Ref<Element> _portalSurfaceRef = new();

    private Rect _savedInlineRect;
    private float _savedInlineHeight;
    private double _flipDx;
    private double _flipDy;
    private double _flipScale = 1.0;
    private bool _wasFull;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _morphProgress.IsAnimating;

    /// <summary>Controlled full-screen state.</summary>
    public bool? IsFullScreen { get; set; }

    /// <summary>Initial uncontrolled full-screen state.</summary>
    public bool DefaultFullScreen { get; set; }

    /// <summary>Invoked when full-screen mode changes.</summary>
    public Action<bool>? FullScreenChanged { get; set; }

    /// <summary>Optional panel title displayed in the header bar.</summary>
    public string? Title { get; set; }

    /// <summary>Full-screen display mode (default <see cref="FullScreenMode.Overlay"/>).</summary>
    public FullScreenMode Mode { get; set; } = FullScreenMode.Overlay;

    /// <summary>Shows the built-in Enter/Exit full-screen toggle button (default true).</summary>
    public bool ShowToggleButton { get; set; } = true;

    /// <summary>Allows pressing Escape to exit full-screen mode (default true).</summary>
    public bool ExitOnEscape { get; set; } = true;

    /// <summary>Shows an <c>Esc</c> shortcut hint beside the exit button while expanded (default true).</summary>
    public bool ShowEscapeHint { get; set; } = true;

    /// <summary>Optional extra action nodes rendered beside the toggle button in the header bar.</summary>
    public NodeList? HeaderActions { get; set; }

    /// <summary>Content rendered inside the panel.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the inline panel container (and its placeholder when expanded).</summary>
    public string? Class { get; set; }

    /// <summary>Optional Tailwind classes merged onto the expanded full-screen surface.</summary>
    public string? FullScreenClass { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _morphProgress.Dispose();
    }

    /// <summary>Expands this panel into full-screen mode.</summary>
    public void EnterFullScreen()
    {
        CaptureInlineGeometry();
        _fullScreen.Set(true);
    }

    /// <summary>Restores this panel from full-screen mode.</summary>
    public void ExitFullScreen() => _fullScreen.Set(false);

    /// <summary>Toggles between inline and full-screen mode.</summary>
    public void ToggleFullScreen()
    {
        bool current = _fullScreen.Sync(IsFullScreen, DefaultFullScreen, FullScreenChanged);
        if (!current)
        {
            CaptureInlineGeometry();
        }
        _fullScreen.Set(!current);
    }

    private void CaptureInlineGeometry()
    {
        if (_inlineRef.Current is { IsAttached: true } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Height <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Height > 0f)
            {
                _savedInlineRect = rect;
                _savedInlineHeight = rect.Height;
            }
        }
    }

    private void ApplyMorphTransform(double progress)
    {
        if (_portalSurfaceRef.Current is not { IsAttached: true } el)
        {
            return;
        }

        double p = Math.Clamp(progress, 0.0, 1.0);
        if (p >= 0.998)
        {
            el.SetStyleOverride("transform", null);
            el.SetStyleOverride("opacity", null);
            return;
        }

        double inv = 1.0 - p;
        double tx = _flipDx * inv;
        double ty = _flipDy * inv;
        double s = _flipScale + (1.0 - _flipScale) * p;
        double opacity = Math.Clamp(0.76 + 0.24 * p, 0.0, 1.0);

        el.SetStyleOverride(
            "transform",
            FormattableString.Invariant($"translate3d({tx:0.##}px, {ty:0.##}px, 0) scale({s:0.####})"));
        el.SetStyleOverride("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture));
    }

    protected override Node Build()
    {
        _buildCount++;
        bool full = _fullScreen.Sync(IsFullScreen, DefaultFullScreen, FullScreenChanged);
        var motion = ArcThemeManager.MotionLevel;
        _morphProgress.OnUpdate ??= ApplyMorphTransform;

        // Capture geometry before transitioning inline -> fullscreen (even when controlled externally)
        if (full && !_wasFull && _savedInlineRect.Width <= 1f)
        {
            CaptureInlineGeometry();
        }

        UseEffect(() =>
        {
            bool entering = full && !_wasFull;
            _wasFull = full;

            if (!full)
            {
                _morphProgress.Stop();
                _morphProgress.Jump(1.0);
                return null;
            }

            if (!entering || motion != ArcMotionLevel.Full || Root is not { } root)
            {
                _morphProgress.Jump(1.0);
                return null;
            }

            root.RequestAfterLayout(() =>
            {
                if (!IsMounted || _portalSurfaceRef.Current is not { IsAttached: true } surfaceEl)
                {
                    return;
                }

                var targetRect = surfaceEl.BoundingRect;
                if (targetRect.IsFinite && targetRect.Width > 10f && targetRect.Height > 10f &&
                    _savedInlineRect.IsFinite && _savedInlineRect.Width > 10f && _savedInlineRect.Height > 10f)
                {
                    _flipDx = Math.Clamp((_savedInlineRect.Center.X - targetRect.Center.X) * 0.14, -20.0, 20.0);
                    _flipDy = Math.Clamp((_savedInlineRect.Center.Y - targetRect.Center.Y) * 0.14, -10.0, 5.0);
                    _flipScale = 0.975;
                }
                else
                {
                    _flipDx = 0.0;
                    _flipDy = 5.0;
                    _flipScale = 0.975;
                }

                _morphProgress.Jump(0.0);
                _morphProgress.AnimateTo(root.Clock, 1.0, ArcSpring.Smooth);
            });
            return null;
        }, full, motion);

        var headerRight = new NodeList(4);
        if (HeaderActions is { Count: > 0 })
        {
            for (int i = 0; i < HeaderActions.Count; i++)
            {
                headerRight.Add(HeaderActions[i]);
            }
        }

        if (full && ExitOnEscape && ShowEscapeHint)
        {
            headerRight.Add(new Div
            {
                Class = "hidden sm:inline-flex items-center gap-1 text-[11px] text-muted select-none",
                Children =
                [
                    new UIText("Press"),
                    new Span("Esc")
                    {
                        Class = "inline-flex h-5 items-center rounded border border-border bg-surface-muted px-1.5 font-mono text-[10px] font-medium text-secondary",
                    },
                    new UIText("to exit"),
                ],
            });
        }

        if (ShowToggleButton)
        {
            var toggleBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (!full)
                    {
                        CaptureInlineGeometry();
                    }
                    _fullScreen.Set(!full);
                },
                Children =
                [
                    ArcParts.Glyph(full ? ArcIcons.Minimize2 : ArcIcons.Maximize2, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(full ? "Exit full screen" : "Full screen"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-pressed"] = full ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-fullscreen-toggle";
            headerRight.Add(toggleBtn);
        }

        var panelChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || headerRight.Count > 0)
        {
            var headerChildren = new NodeList(2);
            if (!string.IsNullOrEmpty(Title))
            {
                headerChildren.Add(new UIText(Title) { Class = "min-w-0 truncate text-sm font-semibold text-foreground" });
            }
            else
            {
                headerChildren.Add(new Div { Class = "flex-1" });
            }

            if (headerRight.Count > 0)
            {
                headerChildren.Add(new Div
                {
                    Class = "flex shrink-0 items-center gap-2",
                    Children = headerRight,
                });
            }

            var header = new Div
            {
                Class = full
                    ? "flex shrink-0 items-center justify-between gap-3 border-b border-border-subtle bg-surface px-5 py-3"
                    : "flex shrink-0 items-center justify-between gap-2 border-b border-border-subtle bg-surface px-4 py-2.5",
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-fullscreen-header";
            panelChildren.Add(header);
        }

        // Inline mode uses flex-auto (flex-basis: auto) so auto-height panels preserve their full intrinsic
        // content height without collapsing to 0px, while fixed-height panels still grow/shrink and scroll.
        // Fullscreen mode uses min-h-0 flex-1 inside the definite-height fixed viewport container.
        var body = new Div
        {
            Class = full
                ? "min-h-0 min-w-0 flex-1 overflow-auto p-6"
                : "min-h-0 min-w-0 flex-auto overflow-auto p-4",
            Children = Children ?? new NodeList(),
        };
        body.Attributes["data-slot"] = "arc-fullscreen-body";
        panelChildren.Add(body);

        var surface = new Div
        {
            TabIndex = full ? 0 : -1,
            OnKeyDown = e =>
            {
                if (full && ExitOnEscape && string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    _fullScreen.Set(false);
                }
            },
            Children = panelChildren,
        };
        surface.Attributes["data-fullscreen"] = full ? "true" : "false";
        surface.Attributes["data-mode"] = Mode.ToString().ToLowerInvariant();

        if (full)
        {
            surface.Ref = _portalSurfaceRef;
            Node portalRoot;
            if (Mode == FullScreenMode.Viewport)
            {
                var framedSurface = ArcParts.Style(
                    surface,
                    "arc-fullscreen-panel",
                    "flex min-h-0 w-full flex-1 flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-floating outline-none",
                    FullScreenClass,
                    Rest);

                var backdrop = new Div
                {
                    Class = "fixed inset-0 z-50 flex flex-col bg-scrim p-4 sm:p-6 animate-arc-backdrop-in",
                    Style = "backdrop-filter: blur(6px);",
                    Children = [framedSurface],
                };
                backdrop.Attributes["data-slot"] = "arc-fullscreen-backdrop";
                portalRoot = backdrop;
            }
            else
            {
                portalRoot = ArcParts.Style(
                    surface,
                    "arc-fullscreen-panel",
                    "fixed inset-0 z-50 flex flex-col bg-surface text-foreground outline-none",
                    FullScreenClass,
                    Rest);
            }

            float minH = Math.Max(96f, _savedInlineHeight);
            var restoreBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => _fullScreen.Set(false),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Minimize2, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText("Restore"),
                ],
            };
            restoreBtn.Attributes["type"] = "button";

            var placeholder = new Div
            {
                Class = ArcParts.Cn(
                    "flex w-full flex-col items-center justify-center gap-2 rounded-panel border border-dashed border-border bg-surface-muted/40 p-4 text-xs text-muted",
                    Class),
                Style = string.Create(CultureInfo.InvariantCulture, $"min-height:{minH:0.#}px;"),
                Children =
                [
                    new UIText(string.IsNullOrEmpty(Title) ? "Viewing in full screen" : $"{Title} — viewing in full screen")
                    {
                        Class = "font-medium text-secondary",
                    },
                    restoreBtn,
                ],
            };
            placeholder.Attributes["data-slot"] = "arc-fullscreen-placeholder";

            return new Fragment
            {
                Children =
                [
                    placeholder,
                    new UIPortal
                    {
                        ZOrder = OverlayZOrder.Toast - 10,
                        Children =
                        [
                            new DismissableLayer
                            {
                                Active = true,
                                DisableOutsidePointerEvents = true,
                                OnEscapeKeyDown = e =>
                                {
                                    if (!ExitOnEscape)
                                    {
                                        e.PreventDefault();
                                        return;
                                    }
                                    e.PreventDefault();
                                    _fullScreen.Set(false);
                                },
                                OnPointerDownOutside = e => e.PreventDefault(),
                                OnFocusOutside = e => e.PreventDefault(),
                                Children = [portalRoot],
                            },
                        ],
                    },
                ],
            };
        }

        surface.Ref = _inlineRef;
        return ArcParts.Style(
            surface,
            "arc-fullscreen-panel",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }
}
