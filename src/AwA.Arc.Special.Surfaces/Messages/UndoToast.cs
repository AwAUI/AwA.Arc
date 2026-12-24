using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Why an <see cref="UndoToast"/> closed. Mirrors <c>TKCode.Arc.UndoToastCloseReason</c> with backwards-compatible aliases.</summary>
public enum UndoToastCloseReason
{
    /// <summary>The countdown ran out: the action stands.</summary>
    TimedOut = 0,

    /// <summary>Backwards-compatible alias for <see cref="TimedOut"/>.</summary>
    Timeout = TimedOut,

    /// <summary>The Undo button, the undo shortcut or <see cref="UndoToast.Undo"/>: the action is to be reverted.</summary>
    Undone = 1,

    /// <summary>The dismiss button, Escape, swipe-to-dismiss, or <see cref="UndoToast.Dismiss"/>: the action stands.</summary>
    Dismissed = 2,

    /// <summary>A newer action was shown in the same toast: the earlier one stands.</summary>
    Replaced = 3,

    /// <summary>Closed programmatically.</summary>
    Programmatic = 4,
}

/// <summary>Detailed close notification arguments mirroring <c>TKCode.Arc.UndoToastClosedEventArgs</c>.</summary>
public sealed class UndoToastClosedEventArgs : EventArgs
{
    public UndoToastClosedEventArgs(UndoToastCloseReason reason, string? message)
    {
        Reason = reason;
        Message = message;
    }

    /// <summary>How the toast closed; only <see cref="UndoToastCloseReason.Undone"/> asks for the action to be reverted.</summary>
    public UndoToastCloseReason Reason { get; }

    /// <summary>The message of the action the toast was showing.</summary>
    public string? Message { get; }

    /// <summary>True when the action was undone.</summary>
    public bool IsUndone => Reason == UndoToastCloseReason.Undone;

    /// <summary>Canonical official reason name (<c>"TimedOut"</c>, <c>"Undone"</c>, <c>"Dismissed"</c>, <c>"Replaced"</c>, <c>"Programmatic"</c>).</summary>
    public string ReasonName => Reason == UndoToastCloseReason.TimedOut ? "TimedOut" : Reason.ToString();
}

/// <summary>
/// A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered
/// tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur),
/// swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo
/// shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.
/// Rendered via <see cref="DrawingSurface"/> + imperative <see cref="Element.SetStyleOverrides"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class UndoToast : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_ringTrackStroke = new((float)UndoToastMotion.RingThickness, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_ringArcStroke = new((float)UndoToastMotion.RingThickness, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(2.15f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly string[] s_uiFonts = ["system-ui", "sans-serif"];

    private enum VisualPhase
    {
        Hidden,
        Entering,
        Showing,
        Confirming,
        Exiting,
    }

    // Minimal state: only bumped when message text or reopen note actually changes (never per frame).
    private readonly State<int> _contentVersion = new(0);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _ringRef = new();
    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _undoRef = new();
    private readonly Ref<Element> _undoIdleRef = new();
    private readonly Ref<Element> _undoConfirmedRef = new();
    private readonly Ref<Element> _closeRef = new();
    private readonly Ref<Element> _reopenRef = new();

    private readonly UndoToastTimeline _timeline = new();

    // Cached ring text layout so 60fps ring redraws allocate almost nothing
    private TextLayout? _cachedSecLayout;
    private string? _cachedSecText;
    private uint _cachedSecColorArgb;
    private TextEngine? _cachedSecEngine;

    // Lifecycle & control state
    private bool _mountedInitialized;
    private bool? _lastControlledIsOpen;
    private string? _overrideMessage;
    private TimeSpan? _overrideDuration;
    private string? _statusNote;
    private TaskCompletionSource<bool>? _pending;
    private int _generation;
    private bool _visible;
    private bool _isPaused;
    private bool _pointerInside;
    private bool _focusWithin;
    private bool _shortcutSubscribed;
    private UIRoot? _shortcutRoot;

    // Animation loop & imperative motion state (zero per-frame State<T> mutations!)
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private VisualPhase _phase = VisualPhase.Hidden;

    // Surface transform / opacity / blur state
    private double _y;
    private double _yVel;
    private double _scale = 1.0;
    private double _scaleVel;
    private double _opacity = 1.0;
    private double _blur;

    // Enter / Exit / Confirm tween tracking
    private double _enterOpacityElapsed;
    private double _enterOpacityStart;
    private double _enterBlurStart;
    private double _exitElapsed;
    private double _exitStartX;
    private double _exitStartY;
    private double _exitTargetX;
    private double _exitTargetY;
    private double _exitStartScale;
    private double _exitStartOpacity;
    private double _exitStartBlur;
    private double _confirmElapsed;
    private double _confirmProgress;

    // Ring pause opacity tween (1.0 <-> 0.5 over 160ms Fast tween)
    private double _ringOpacity = UndoToastMotion.ActiveRingOpacity;
    private double _ringOpacityStart = UndoToastMotion.ActiveRingOpacity;
    private double _ringOpacityTarget = UndoToastMotion.ActiveRingOpacity;
    private double _ringOpacityElapsed = 1.0;

    // Swipe-to-dismiss rubber-band gesture state
    private bool _pointerTracking;
    private bool _dragging;
    private long _dragPointerId = -1;
    private double _dragStartX;
    private double _dragStartY;
    private double _dragLastX;
    private double _dragLastY;
    private TimeSpan _dragLastTime;
    private double _swipeX;
    private double _swipeXVel;
    private double _swipeY;
    private double _swipeYVel;
    private double _rawSwipeDx;
    private double _rawSwipeDy;
    private double _dragVelX;
    private double _dragVelY;

    // Public props (100% backwards-compatible + full official TKCode.Arc API)

    /// <summary>What just happened, in the past tense ("Conversation archived").</summary>
    public string Message { get; set; } = "Conversation archived";

    /// <summary>The undo button's label.</summary>
    public string UndoText { get; set; } = "Undo";

    /// <summary>Label for the optional reopen trigger button when <see cref="ShowReopenTrigger"/> is true.</summary>
    public string ReopenText { get; set; } = "Trigger toast";

    /// <summary>How long the action can be undone (5 seconds by default); time under the pointer or with focus inside does not count.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Controlled visibility override. Leave null for uncontrolled / imperative <see cref="Show(string, TimeSpan?)"/> usage.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Initial open state when <see cref="IsOpen"/> is null (default true for immediate standalone preview; set false when driving via <see cref="ShowAsync"/>).</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Whether the 28px countdown ring with centered seconds is shown (default true).</summary>
    public bool IsCountdownVisible { get; set; } = true;

    /// <summary>Whether Ctrl+Z / Cmd+Z undoes the action while the toast is open, unless a text input has focus (default true).</summary>
    public bool IsShortcutEnabled { get; set; } = true;

    /// <summary>Whether the countdown ticks automatically while shown (default true).</summary>
    public bool AutoStart { get; set; } = true;

    /// <summary>Whether to draw an additional subtle bottom progress hairline synced to the countdown (default false).</summary>
    public bool ShowProgressBar { get; set; }

    /// <summary>Whether clicking Undo plays a brief checkmark + "Restored" confirmation morph before exiting (default true).</summary>
    public bool ShowUndoConfirmation { get; set; } = true;

    /// <summary>Whether to render a compact reopen trigger pill when the toast is closed (default false: collapses cleanly to zero footprint).</summary>
    public bool ShowReopenTrigger { get; set; }

    /// <summary>Whether horizontal/downward swipe-to-dismiss with rubber-band physics is enabled (default true).</summary>
    public bool IsSwipeToDismissEnabled { get; set; } = true;

    /// <summary>Maximum toast width in logical pixels (official token: 416px).</summary>
    public double MaxToastWidth { get; set; } = UndoToastMotion.MaxToastWidth;

    /// <summary>Minimum toast width in logical pixels (official token: 280px).</summary>
    public double MinToastWidth { get; set; } = UndoToastMotion.MinToastWidth;

    /// <summary>Accessible labels and confirmation copy (English defaults).</summary>
    private UndoToastLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public UndoToastLabels Labels
    {
        get => _labelsOverride ?? UndoToastLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private UndoToastLabels EffectiveLabels =>
        _labelsOverride ?? UndoToastLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (defaults to theme <see cref="ArcThemeManager"/> motion level).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional command executed when the action is undone.</summary>
    public ICommand? UndoCommand { get; set; }

    /// <summary>Optional parameter passed to <see cref="UndoCommand"/>.</summary>
    public object? UndoCommandParameter { get; set; }

    /// <summary>Raised when the action is undone.</summary>
    public Action? OnUndo { get; set; }

    /// <summary>Raised when the toast closes with the close reason.</summary>
    public Action<UndoToastCloseReason>? OnClosed { get; set; }

    /// <summary>Raised when the toast closes with full <see cref="UndoToastClosedEventArgs"/> (reason + message).</summary>
    public Action<UndoToastClosedEventArgs>? OnClosedDetailed { get; set; }

    /// <summary>Invoked when the component mounts so callers can hold a reference for <see cref="Show(string, TimeSpan?)"/> and <see cref="ShowAsync"/>.</summary>
    public Action<UndoToast>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer toast container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the countdown is paused by pointer hover, focus inside, or swipe drag.</summary>
    public bool IsPaused => _isPaused;

    /// <summary>True while the toast is showing an active undoable action (not while exiting).</summary>
    public bool IsShowing => _visible;

    /// <summary>Remaining time to undo (zero when closed).</summary>
    public TimeSpan Remaining => _visible ? _timeline.Remaining : TimeSpan.Zero;

    /// <summary>Elapsed linear progress in [0, 1].</summary>
    public double Progress => _visible ? _timeline.Progress : 1.0;

    /// <summary>Current whole seconds shown inside the countdown ring.</summary>
    public int DisplaySeconds => _visible ? _timeline.DisplaySeconds : 0;

    private string EffectiveMessage => _overrideMessage ?? Message ?? string.Empty;

    private TimeSpan EffectiveDuration
    {
        get
        {
            var d = _overrideDuration ?? Duration;
            return d > TimeSpan.Zero ? d : TimeSpan.FromSeconds(5);
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Shows the toast with its current <see cref="Message"/> and <see cref="Duration"/>.</summary>
    public void Show() => ShowCore(animate: IsMounted, inPlace: false);

    /// <summary>
    /// Shows <paramref name="message"/> with a fresh countdown (<paramref name="duration"/>, or <see cref="Duration"/>).
    /// An action the toast was already showing stands (closes as <see cref="UndoToastCloseReason.Replaced"/>).
    /// </summary>
    public void Show(string message, TimeSpan? duration = null)
    {
        bool replacing = _visible;
        if (replacing)
        {
            Finish(UndoToastCloseReason.Replaced, animate: false);
        }

        bool textChanged = !string.Equals(EffectiveMessage, message, StringComparison.Ordinal);
        _overrideMessage = message;
        if (duration.HasValue)
        {
            _overrideDuration = duration.Value;
        }
        else
        {
            _overrideDuration = null;
        }
        _statusNote = null;

        if (textChanged && IsMounted)
        {
            _contentVersion.Update(static v => v + 1);
        }

        ShowCore(animate: IsMounted, inPlace: replacing);
    }

    /// <summary>
    /// Shows <paramref name="message"/> like <see cref="Show(string, TimeSpan?)"/> and completes when the toast closes:
    /// true when the action was undone, false when it stands.
    /// </summary>
    public Task<bool> ShowAsync(string message, TimeSpan? duration = null)
    {
        Show(message, duration);
        if (!_visible)
        {
            return Task.FromResult(false);
        }
        _pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _pending.Task;
    }

    /// <summary>Undoes the active action, firing callbacks/commands immediately and playing the confirmation morph / exit.</summary>
    public void Undo()
    {
        if (!_visible)
        {
            return;
        }
        Finish(UndoToastCloseReason.Undone, animate: true);
    }

    /// <summary>Dismisses the toast and lets the action stand.</summary>
    public void Dismiss()
    {
        if (!_visible)
        {
            return;
        }
        Finish(UndoToastCloseReason.Dismissed, animate: true);
    }

    /// <summary>Closes the toast programmatically.</summary>
    public void Close()
    {
        if (!_visible)
        {
            return;
        }
        Finish(UndoToastCloseReason.Programmatic, animate: true);
    }

    protected override void OnUnmount()
    {
        StopFrameLoop();
        UnsubscribeShortcut();
        if (_visible)
        {
            Finish(UndoToastCloseReason.Dismissed, animate: false);
        }
    }

    protected override Node Build()
    {
        _ = _contentVersion.Value;
        _ = _labelsOverride is null ? UndoToastLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        string msg = EffectiveMessage;
        string undoLabel = string.IsNullOrEmpty(UndoText) ? "Undo" : UndoText;
        string restoredLabel = string.IsNullOrEmpty(labels.Restored) ? "Restored" : labels.Restored;

        // Reconcile initial mount & controlled IsOpen transitions without clobbering imperative Show()/ShowAsync().
        UseEffect(() =>
        {
            OnReady?.Invoke(this);

            if (!_mountedInitialized)
            {
                _mountedInitialized = true;
                _lastControlledIsOpen = IsOpen;
                bool startOpen = IsOpen ?? DefaultOpen;
                if (startOpen)
                {
                    // First frame opens settled (no entrance jump on initial mount, matching official IsLoaded guard)
                    ShowCore(animate: false, inPlace: false);
                }
                else
                {
                    _visible = false;
                    _phase = VisualPhase.Hidden;
                    _opacity = 0.0;
                    _y = 0.0;
                    _scale = 1.0;
                    _blur = 0.0;
                    ApplyAllImperativeVisuals();
                }
            }
            else if (IsOpen.HasValue && IsOpen != _lastControlledIsOpen)
            {
                _lastControlledIsOpen = IsOpen;
                if (IsOpen.Value)
                {
                    if (!_visible)
                    {
                        ShowCore(animate: true, inPlace: false);
                    }
                }
                else if (_visible)
                {
                    Finish(UndoToastCloseReason.Dismissed, animate: true);
                }
            }
            else
            {
                ApplyAllImperativeVisuals();
            }

            UpdateShortcutSubscription();
            return null;
        }, IsOpen, IsShortcutEnabled, IsCountdownVisible, ShowProgressBar, ShowReopenTrigger, MotionLevel);

        var ringCanvas = new DrawingSurface(PaintRing)
        {
            Key = "__arc-undo-ring",
            Ref = _ringRef,
            Width = (float)UndoToastMotion.RingSize,
            Height = (float)UndoToastMotion.RingSize,
            ClipToBounds = false,
            Class = "shrink-0 pointer-events-none",
            Style = IsCountdownVisible
                ? "width:28px;height:28px;"
                : "display:none;width:28px;height:28px;",
        };
        ringCanvas.Attributes["aria-hidden"] = "true";
        ringCanvas.Attributes["data-slot"] = "arc-undo-toast-ring";

        var messageText = new UIText(msg)
        {
            Class = "text-sm font-medium text-foreground overflow-hidden",
            Style = "line-height:20px;max-height:40px;text-overflow:ellipsis;",
        };
        messageText.Attributes["data-slot"] = "arc-undo-toast-message";

        var messageWrap = new Div
        {
            Class = "flex-1 min-w-0",
            Style = "margin:0 12px;",
            Children = [messageText],
        };

        var undoIdleSpan = new Span
        {
            Ref = _undoIdleRef,
            Class = "inline-flex items-center gap-1.5",
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Undo2, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(undoLabel),
            ],
        };

        var undoConfirmedSpan = new Span
        {
            Ref = _undoConfirmedRef,
            Class = "pointer-events-none absolute right-0 top-0 bottom-0 inline-flex items-center justify-end gap-1 whitespace-nowrap text-success font-medium",
            Style = "opacity:0;visibility:hidden;padding-right:6px;",
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(restoredLabel),
            ],
        };
        undoConfirmedSpan.Attributes["aria-hidden"] = "true";

        var undoBtn = new UIButton
        {
            Ref = _undoRef,
            AriaLabel = labels.UndoName(undoLabel, msg),
            Class = "relative inline-flex shrink-0 items-center justify-center rounded-control min-h-[28px] px-2.5 text-[13px] font-medium whitespace-nowrap text-accent bg-transparent hover:bg-surface-muted active:scale-[0.96] transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = e =>
            {
                e.StopPropagation();
                Undo();
            },
            Children = [undoIdleSpan, undoConfirmedSpan],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-undo-toast-undo";

        var closeBtn = new UIButton
        {
            Ref = _closeRef,
            AriaLabel = labels.Dismiss,
            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-pill bg-transparent text-muted hover:bg-surface-muted hover:text-foreground active:scale-[0.94] transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = "width:28px;height:28px;min-height:28px;padding:0;",
            OnClick = e =>
            {
                e.StopPropagation();
                Dismiss();
            },
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-4 shrink-0 pointer-events-none")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["data-slot"] = "arc-undo-toast-dismiss";

        var actionsRow = new Div
        {
            Class = "flex shrink-0 items-center",
            Style = "gap:4px;",
            Children = [undoBtn, closeBtn],
        };

        var surfaceChildren = new NodeList(4) { ringCanvas, messageWrap, actionsRow };

        if (ShowProgressBar)
        {
            var barCanvas = new DrawingSurface(PaintProgressBar)
            {
                Key = "__arc-undo-bar",
                Ref = _barRef,
                Height = 3f,
                ClipToBounds = false,
                Class = "block w-full h-full",
                Style = "width:100%;height:3px;",
            };
            barCanvas.Attributes["aria-hidden"] = "true";
            barCanvas.Attributes["data-slot"] = "arc-undo-toast-progress";

            var barWrap = new Div
            {
                Class = "pointer-events-none absolute",
                Style = "left:22px;right:22px;bottom:2px;height:3px;",
                Children = [barCanvas],
            };
            surfaceChildren.Add(barWrap);
        }

        double minW = Math.Max(160.0, MinToastWidth);
        double maxW = Math.Max(minW, MaxToastWidth);

        var surface = new Div
        {
            Ref = _surfaceRef,
            TabIndex = 0,
            Role = Role.Status,
            AriaLabel = msg,
            Class = "relative flex items-center rounded-panel border border-border bg-surface-raised text-foreground shadow-floating outline-none select-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"min-width:{minW:0.##}px;max-width:{maxW:0.##}px;padding:8px 8px 8px 10px;"),
            OnPointerEnter = OnSurfacePointerEnter,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnFocusIn = OnSurfaceFocusIn,
            OnFocusOut = OnSurfaceFocusOut,
            OnKeyDown = OnSurfaceKeyDown,
            Children = surfaceChildren,
        };
        surface.Attributes["data-slot"] = "arc-undo-toast-surface";
        surface.Attributes["aria-live"] = "polite";
        if (IsShortcutEnabled)
        {
            surface.Attributes["aria-description"] = labels.ShortcutHint(UndoGestureText());
        }

        var rootChildren = new NodeList(2) { surface };

        if (ShowReopenTrigger)
        {
            var reopenBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-3.5 py-1.5 text-xs font-medium text-foreground shadow-resting hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ => Show(),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5 text-accent"),
                    new UIText(ReopenText),
                ],
            };
            reopenBtn.Attributes["type"] = "button";
            reopenBtn.Attributes["data-slot"] = "arc-undo-toast-reopen";

            var reopenWrap = new Div
            {
                Ref = _reopenRef,
                Class = "inline-flex items-center gap-3 rounded-pill border border-border-subtle bg-surface px-4 py-2 text-foreground shadow-resting",
                Style = _phase == VisualPhase.Hidden ? null : "display:none;",
                Children =
                [
                    new UIText(_statusNote ?? "Toast closed") { Class = "text-xs text-muted" },
                    reopenBtn,
                ],
            };
            rootChildren.Add(reopenWrap);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Children = rootChildren,
        };
        root.Attributes["data-open"] = _visible ? "true" : "false";
        root.Attributes["data-paused"] = _isPaused ? "true" : "false";
        root.Attributes["data-countdown"] = IsCountdownVisible ? "true" : "false";
        root.Attributes["data-state"] = PhaseName(_phase);

        return ArcSpecialParts.Style(
            root,
            "arc-undo-toast",
            "inline-flex flex-col items-center justify-center",
            Class,
            Rest);
    }

    #region Show, Confirm, and Exit Lifecycle

    private void ShowCore(bool animate, bool inPlace)
    {
        ++_generation;
        bool wasVisible = _visible;
        bool midExit = _phase == VisualPhase.Exiting && _opacity > 0.001 && _opacity < 0.999;

        _visible = true;
        _confirmProgress = 0.0;
        _confirmElapsed = 0.0;
        _pointerTracking = false;
        _dragging = false;
        _swipeX = 0.0;
        _swipeXVel = 0.0;
        _swipeY = 0.0;
        _swipeYVel = 0.0;
        _rawSwipeDx = 0.0;
        _rawSwipeDy = 0.0;
        _dragVelX = 0.0;
        _dragVelY = 0.0;

        var level = EffectiveMotionLevel;

        if (inPlace && wasVisible)
        {
            // Replaced in place: keep current settling motion and restart countdown cleanly.
            if (_phase != VisualPhase.Entering)
            {
                _phase = VisualPhase.Showing;
            }
        }
        else if (!animate || level == ArcMotionLevel.Off)
        {
            _phase = VisualPhase.Showing;
            _y = 0.0;
            _yVel = 0.0;
            _scale = 1.0;
            _scaleVel = 0.0;
            _opacity = 1.0;
            _blur = 0.0;
        }
        else if (level == ArcMotionLevel.Reduced)
        {
            _phase = VisualPhase.Entering;
            _y = 0.0;
            _yVel = 0.0;
            _scale = 1.0;
            _scaleVel = 0.0;
            _blur = 0.0;
            if (!midExit)
            {
                _opacity = 0.0;
            }
            _enterOpacityStart = _opacity;
            _enterBlurStart = 0.0;
            _enterOpacityElapsed = 0.0;
        }
        else
        {
            _phase = VisualPhase.Entering;
            if (!midExit)
            {
                // Official Arc toast enter: rises 16px from 96% scale with subtle deblur.
                _y = UndoToastMotion.EnterOffset;
                _yVel = 0.0;
                _scale = UndoToastMotion.EnterScale;
                _scaleVel = 0.0;
                _opacity = 0.0;
                _blur = UndoToastMotion.EnterBlur;
            }
            _enterOpacityStart = _opacity;
            _enterBlurStart = _blur;
            _enterOpacityElapsed = 0.0;
        }

        _timeline.Start(EffectiveDuration);
        _isPaused = false;
        _ringOpacity = UndoToastMotion.ActiveRingOpacity;
        _ringOpacityStart = _ringOpacity;
        _ringOpacityTarget = _ringOpacity;
        _ringOpacityElapsed = 1.0;

        UpdatePause(immediateRingOpacity: true);
        UpdateShortcutSubscription();
        ApplyAllImperativeVisuals();
        InvalidateSurfaces();
        EnsureFrameLoop();
    }

    private void Finish(UndoToastCloseReason reason, bool animate)
    {
        if (!_visible)
        {
            return;
        }

        string? message = EffectiveMessage;
        var pending = _pending;
        _pending = null;

        _visible = false;
        _timeline.Stop();
        _isPaused = false;
        _pointerTracking = false;
        _dragging = false;
        _statusNote = reason switch
        {
            UndoToastCloseReason.Undone => "Action undone",
            UndoToastCloseReason.TimedOut => "Committed after countdown",
            UndoToastCloseReason.Dismissed => "Toast dismissed",
            UndoToastCloseReason.Replaced => "Replaced by newer action",
            _ => "Toast closed",
        };
        if (ShowReopenTrigger && IsMounted)
        {
            _contentVersion.Update(static v => v + 1);
        }

        UpdateShortcutSubscription();

        if (reason != UndoToastCloseReason.Replaced)
        {
            _focusWithin = false;
            if (_surfaceRef.Current is { } surf && Root?.FocusManager.FocusedElement is { } focused && surf.IsInclusiveAncestorOf(focused))
            {
                focused.Blur();
            }

            var level = EffectiveMotionLevel;
            if (reason == UndoToastCloseReason.Undone && ShowUndoConfirmation && animate && IsMounted && level != ArcMotionLevel.Off)
            {
                StartConfirmMorph();
            }
            else
            {
                StartExit(animate, swiped: false);
            }
        }

        if (reason == UndoToastCloseReason.Undone)
        {
            OnUndo?.Invoke();
            if (UndoCommand is { } command && command.CanExecute(UndoCommandParameter))
            {
                command.Execute(UndoCommandParameter);
            }
        }

        OnClosed?.Invoke(reason);
        OnClosedDetailed?.Invoke(new UndoToastClosedEventArgs(reason, message));
        pending?.TrySetResult(reason == UndoToastCloseReason.Undone);
    }

    private void StartConfirmMorph()
    {
        ++_generation;
        _phase = VisualPhase.Confirming;
        _confirmElapsed = 0.0;
        _confirmProgress = 0.01;
        _y = 0.0;
        _yVel = 0.0;
        _scale = 1.0;
        _scaleVel = 0.0;
        _opacity = 1.0;
        _blur = 0.0;
        _ringOpacity = 1.0;
        _ringOpacityTarget = 1.0;
        _ringOpacityElapsed = 1.0;

        ApplyAllImperativeVisuals();
        InvalidateSurfaces();
        EnsureFrameLoop();
    }

    private void StartExit(bool animate, bool swiped)
    {
        ++_generation;
        var level = EffectiveMotionLevel;
        if (!animate || !IsMounted || level == ArcMotionLevel.Off)
        {
            CollapseImmediate();
            return;
        }

        _phase = VisualPhase.Exiting;
        _exitElapsed = 0.0;
        _exitStartX = _swipeX;
        _exitStartY = _y + _swipeY;
        _exitStartScale = _scale;
        _exitStartOpacity = _opacity;
        _exitStartBlur = _blur;

        if (swiped && level == ArcMotionLevel.Full)
        {
            if (Math.Abs(_rawSwipeDx) >= Math.Abs(_rawSwipeDy))
            {
                double dir = _rawSwipeDx >= 0.0 ? 1.0 : -1.0;
                _exitTargetX = dir * Math.Max(UndoToastMotion.SwipeExitTravel, Math.Abs(_swipeX) + 80.0);
                _exitTargetY = _exitStartY;
            }
            else
            {
                _exitTargetX = _exitStartX;
                _exitTargetY = Math.Max(48.0, _exitStartY + 36.0);
            }
        }
        else if (level == ArcMotionLevel.Reduced)
        {
            _exitTargetX = 0.0;
            _exitTargetY = 0.0;
        }
        else
        {
            _exitTargetX = 0.0;
            _exitTargetY = UndoToastMotion.ExitOffset;
        }

        ApplyAllImperativeVisuals();
        EnsureFrameLoop();
    }

    private void CollapseImmediate()
    {
        _phase = VisualPhase.Hidden;
        _pointerInside = false;
        _focusWithin = false;
        _opacity = 0.0;
        _y = 0.0;
        _yVel = 0.0;
        _scale = 1.0;
        _scaleVel = 0.0;
        _blur = 0.0;
        _swipeX = 0.0;
        _swipeXVel = 0.0;
        _swipeY = 0.0;
        _swipeYVel = 0.0;
        _confirmProgress = 0.0;
        _confirmElapsed = 0.0;
        StopFrameLoop();
        ApplyAllImperativeVisuals();
    }

    #endregion

    #region Unified 60fps Imperative Animation Loop

    private bool NeedsFrameLoop()
    {
        if (!IsMounted) return false;
        if (_phase is VisualPhase.Entering or VisualPhase.Confirming or VisualPhase.Exiting) return true;
        if (_visible && AutoStart && _timeline.IsRunning) return true;
        if (_ringOpacityElapsed < ArcMotionPresets.Fast.TotalSeconds) return true;
        if (!_dragging && (Math.Abs(_swipeX) > 0.05 || Math.Abs(_swipeXVel) > 0.5 || Math.Abs(_swipeY) > 0.05 || Math.Abs(_swipeYVel) > 0.5))
        {
            return true;
        }
        return false;
    }

    private void EnsureFrameLoop()
    {
        if (_frameTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        if (!NeedsFrameLoop()) return;
        _lastClock = clock.Now;
        _hasLastClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, OnFrameTick);
    }

    private void StopFrameLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastClock = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;

        double dt = _hasLastClock ? (clock.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clock.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.25) dt = FrameDtSec;

        bool ringDirty = false;
        bool barDirty = false;
        var level = EffectiveMotionLevel;

        // 1. Ring pause opacity tween (Fast 160ms)
        double fastSec = ArcMotionPresets.Fast.TotalSeconds;
        if (_ringOpacityElapsed < fastSec)
        {
            _ringOpacityElapsed = Math.Min(fastSec, _ringOpacityElapsed + dt);
            double t = fastSec > 0.0 ? _ringOpacityElapsed / fastSec : 1.0;
            double eased = UndoToastMotion.EaseStandard(t);
            _ringOpacity = _ringOpacityStart + (_ringOpacityTarget - _ringOpacityStart) * eased;
            ringDirty = true;
            barDirty = true;
        }

        // 2. Swipe rubber-band spring-back when released without dismissing
        if (!_dragging && (Math.Abs(_swipeX) > 0.02 || Math.Abs(_swipeXVel) > 0.1 || Math.Abs(_swipeY) > 0.02 || Math.Abs(_swipeYVel) > 0.1))
        {
            if (level == ArcMotionLevel.Full)
            {
                UndoToastMotion.StepSpring(ref _swipeX, ref _swipeXVel, 0.0, dt, ArcMotionPresets.Morph, 0.05, 0.25);
                UndoToastMotion.StepSpring(ref _swipeY, ref _swipeYVel, 0.0, dt, ArcMotionPresets.Morph, 0.05, 0.25);
            }
            else
            {
                _swipeX = 0.0;
                _swipeXVel = 0.0;
                _swipeY = 0.0;
                _swipeYVel = 0.0;
            }
        }

        // 3. Phase animations (Enter / Confirm / Exit)
        if (_phase == VisualPhase.Entering)
        {
            if (level == ArcMotionLevel.Reduced)
            {
                double dur = ArcMotionPresets.Instant.TotalSeconds;
                _enterOpacityElapsed = Math.Min(dur, _enterOpacityElapsed + dt);
                double e = UndoToastMotion.EaseStandard(dur > 0.0 ? _enterOpacityElapsed / dur : 1.0);
                _opacity = _enterOpacityStart + (1.0 - _enterOpacityStart) * e;
                if (_enterOpacityElapsed >= dur)
                {
                    _opacity = 1.0;
                    _phase = VisualPhase.Showing;
                }
            }
            else
            {
                bool yMoving = UndoToastMotion.StepSpring(ref _y, ref _yVel, 0.0, dt, ArcMotionPresets.Morph, 0.04, 0.2);
                bool sMoving = UndoToastMotion.StepSpring(ref _scale, ref _scaleVel, 1.0, dt, ArcMotionPresets.Morph, 0.0005, 0.005);

                double opDur = ArcMotionPresets.Standard.TotalSeconds;
                _enterOpacityElapsed = Math.Min(opDur, _enterOpacityElapsed + dt);
                double opEased = UndoToastMotion.EaseEnter(opDur > 0.0 ? _enterOpacityElapsed / opDur : 1.0);
                _opacity = _enterOpacityStart + (1.0 - _enterOpacityStart) * opEased;
                _blur = _enterBlurStart * (1.0 - opEased);

                if (!yMoving && !sMoving && _enterOpacityElapsed >= opDur)
                {
                    _y = 0.0;
                    _scale = 1.0;
                    _opacity = 1.0;
                    _blur = 0.0;
                    _phase = VisualPhase.Showing;
                }
            }
        }
        else if (_phase == VisualPhase.Confirming)
        {
            double confirmDur = level == ArcMotionLevel.Reduced
                ? UndoToastMotion.ConfirmDurationReducedSec
                : UndoToastMotion.ConfirmDurationFullSec;
            _confirmElapsed += dt;
            _confirmProgress = Math.Clamp(_confirmElapsed / confirmDur, 0.0, 1.0);
            ringDirty = true;
            barDirty = true;
            if (_confirmElapsed >= confirmDur)
            {
                StartExit(animate: true, swiped: false);
            }
        }
        else if (_phase == VisualPhase.Exiting)
        {
            double exitDur = level == ArcMotionLevel.Reduced
                ? ArcMotionPresets.Instant.TotalSeconds
                : ArcMotionPresets.Exit.TotalSeconds;
            _exitElapsed = Math.Min(exitDur, _exitElapsed + dt);
            double t = exitDur > 0.0 ? _exitElapsed / exitDur : 1.0;
            double e = level == ArcMotionLevel.Reduced
                ? UndoToastMotion.EaseStandard(t)
                : UndoToastMotion.EaseExit(t);

            _swipeX = _exitStartX + (_exitTargetX - _exitStartX) * e;
            _y = _exitStartY + (_exitTargetY - _exitStartY) * e;
            _swipeY = 0.0;
            _scale = level == ArcMotionLevel.Reduced
                ? 1.0
                : _exitStartScale + (UndoToastMotion.ExitScale - _exitStartScale) * e;
            _opacity = _exitStartOpacity * (1.0 - e);
            _blur = level == ArcMotionLevel.Reduced
                ? 0.0
                : _exitStartBlur + (UndoToastMotion.ExitBlur - _exitStartBlur) * e;

            if (_exitElapsed >= exitDur)
            {
                CollapseImmediate();
                return;
            }
        }

        // 4. Pausable countdown timeline (runs at ALL motion levels while visible & unpaused)
        if (_visible && AutoStart && _timeline.IsRunning)
        {
            bool completed = _timeline.Advance(dt);
            ringDirty = true;
            barDirty = true;
            if (completed)
            {
                InvalidateSurfaces();
                Finish(UndoToastCloseReason.TimedOut, animate: true);
                return;
            }
        }

        ApplyAllImperativeVisuals();

        if (ringDirty) (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (barDirty) (_barRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (NeedsFrameLoop())
        {
            _frameTimer = clock.Schedule(s_frameInterval, OnFrameTick);
        }
    }

    private void InvalidateSurfaces()
    {
        (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_barRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ApplyAllImperativeVisuals()
    {
        var rootEl = _rootRef.Current;
        var surfaceEl = _surfaceRef.Current;
        var reopenEl = _reopenRef.Current;
        bool hidden = _phase == VisualPhase.Hidden;

        if (rootEl is not null)
        {
            rootEl.SetAttributeOverride("data-open", _visible ? "true" : "false");
            rootEl.SetAttributeOverride("data-paused", _isPaused ? "true" : "false");
            rootEl.SetAttributeOverride("data-countdown", IsCountdownVisible ? "true" : "false");
            rootEl.SetAttributeOverride("data-state", PhaseName(_phase));
            rootEl.SetAttributeOverride("data-remaining-seconds", _timeline.DisplaySeconds.ToString(CultureInfo.InvariantCulture));
            rootEl.SetStyleOverride("display", hidden && !ShowReopenTrigger ? "none" : null);
        }

        if (reopenEl is not null)
        {
            // Explicit display: the node is built with "display:none" while the toast is open.
            reopenEl.SetStyleOverride("display", hidden ? "inline-flex" : "none");
        }

        if (surfaceEl is not null)
        {
            if (hidden)
            {
                surfaceEl.SetStyleOverride("display", "none");
                surfaceEl.SetStyleOverride("opacity", "0");
                surfaceEl.SetStyleOverride("transform", null);
                surfaceEl.SetStyleOverride("filter", null);
                surfaceEl.SetStyleOverride("pointer-events", "none");
            }
            else
            {
                double totalX = _swipeX;
                double totalY = _y + _swipeY;
                double dragOpacity = _dragging ? UndoToastMotion.ComputeSwipeOpacity(_swipeX, _swipeY) : 1.0;
                double finalOpacity = Math.Clamp(_opacity * dragOpacity, 0.0, 1.0);
                bool hasTransform = Math.Abs(totalX) > 0.01 || Math.Abs(totalY) > 0.01 || Math.Abs(_scale - 1.0) > 0.0005;
                string? transform = hasTransform
                    ? FormattableString.Invariant($"translate({totalX:0.##}px, {totalY:0.##}px) scale({ _scale:0.####})")
                    : null;
                string? filter = _blur > 0.05
                    ? FormattableString.Invariant($"blur({_blur:0.##}px)")
                    : null;

                surfaceEl.SetStyleOverride("display", null);
                surfaceEl.SetStyleOverride("opacity", finalOpacity >= 0.999 ? null : finalOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                surfaceEl.SetStyleOverride("transform", transform);
                surfaceEl.SetStyleOverride("filter", filter);
                surfaceEl.SetStyleOverride("pointer-events", _phase == VisualPhase.Exiting ? "none" : null);
            }
        }

        // Confirmation button morph (Undo <-> Restored) via zero-rebuild imperative overrides
        ApplyUndoButtonMorph();
    }

    private void ApplyUndoButtonMorph()
    {
        var idleEl = _undoIdleRef.Current;
        var confEl = _undoConfirmedRef.Current;
        if (idleEl is null || confEl is null) return;

        bool confirming = _phase == VisualPhase.Confirming || (_phase == VisualPhase.Exiting && _confirmProgress > 0.0);
        if (!confirming)
        {
            idleEl.SetStyleOverride("opacity", null);
            idleEl.SetStyleOverride("transform", null);
            idleEl.SetStyleOverride("filter", null);
            confEl.SetStyleOverride("opacity", "0");
            confEl.SetStyleOverride("visibility", "hidden");
            confEl.SetStyleOverride("transform", null);
            confEl.SetStyleOverride("filter", null);
            return;
        }

        double t = Math.Clamp(_confirmProgress / 0.45, 0.0, 1.0);
        double e = UndoToastMotion.EaseEnter(t);
        bool full = EffectiveMotionLevel == ArcMotionLevel.Full;

        double idleOpacity = Math.Clamp(1.0 - e * 1.4, 0.0, 1.0);
        double confOpacity = Math.Clamp(e, 0.0, 1.0);

        idleEl.SetStyleOverride("opacity", idleOpacity.ToString("0.###", CultureInfo.InvariantCulture));
        confEl.SetStyleOverride("visibility", "visible");
        confEl.SetStyleOverride("opacity", confOpacity.ToString("0.###", CultureInfo.InvariantCulture));

        if (full)
        {
            double idleScale = 1.0 - 0.08 * e;
            double confScale = 0.88 + 0.12 * e;
            double idleBlur = 2.5 * e;
            double confBlur = 2.5 * (1.0 - e);
            idleEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({idleScale:0.###})"));
            idleEl.SetStyleOverride("filter", idleBlur > 0.05 ? FormattableString.Invariant($"blur({idleBlur:0.##}px)") : null);
            confEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({confScale:0.###})"));
            confEl.SetStyleOverride("filter", confBlur > 0.05 ? FormattableString.Invariant($"blur({confBlur:0.##}px)") : null);
        }
        else
        {
            idleEl.SetStyleOverride("transform", null);
            idleEl.SetStyleOverride("filter", null);
            confEl.SetStyleOverride("transform", null);
            confEl.SetStyleOverride("filter", null);
        }
    }

    #endregion

    #region Pointer, Focus, Swipe-to-Dismiss, and Keyboard Shortcuts

    private void UpdatePause(bool immediateRingOpacity = false)
    {
        bool hold = _visible && (_pointerInside || _focusWithin || _dragging);
        if (hold == _isPaused && !immediateRingOpacity)
        {
            return;
        }

        _isPaused = hold;
        if (hold)
        {
            _timeline.Pause();
        }
        else
        {
            _timeline.Resume();
        }

        double targetOpacity = hold ? UndoToastMotion.PausedRingOpacity : UndoToastMotion.ActiveRingOpacity;
        var level = EffectiveMotionLevel;
        if (immediateRingOpacity || level == ArcMotionLevel.Off)
        {
            _ringOpacity = targetOpacity;
            _ringOpacityStart = targetOpacity;
            _ringOpacityTarget = targetOpacity;
            _ringOpacityElapsed = ArcMotionPresets.Fast.TotalSeconds;
        }
        else
        {
            _ringOpacityStart = _ringOpacity;
            _ringOpacityTarget = targetOpacity;
            _ringOpacityElapsed = 0.0;
        }

        ApplyAllImperativeVisuals();
        InvalidateSurfaces();
        EnsureFrameLoop();
    }

    private void OnSurfacePointerEnter(PointerEvent e)
    {
        _pointerInside = true;
        UpdatePause();
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        _pointerInside = false;
        UpdatePause();
    }

    private void OnSurfaceFocusIn(FocusEvent e)
    {
        _focusWithin = true;
        UpdatePause();
    }

    private void OnSurfaceFocusOut(FocusEvent e)
    {
        if (_surfaceRef.Current?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
        {
            _focusWithin = false;
            UpdatePause();
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (!IsSwipeToDismissEnabled || !_visible || e.Button != PointerButtons.Left)
        {
            return;
        }
        // Do not start a swipe gesture on action buttons so clicks remain crisp and immediate.
        if (_undoRef.Current?.IsInclusiveAncestorOf(e.Target) == true ||
            _closeRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
        {
            return;
        }

        _pointerTracking = true;
        _dragging = false;
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartY = e.Position.Y;
        _dragLastX = _dragStartX;
        _dragLastY = _dragStartY;
        _dragLastTime = e.Timestamp;
        _dragVelX = 0.0;
        _dragVelY = 0.0;
        _rawSwipeDx = 0.0;
        _rawSwipeDy = 0.0;
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!_pointerTracking || e.PointerId != _dragPointerId || !_visible)
        {
            return;
        }

        double dx = e.Position.X - _dragStartX;
        double dy = e.Position.Y - _dragStartY;

        if (!_dragging)
        {
            if (Math.Sqrt(dx * dx + dy * dy) < UndoToastMotion.DragSlop)
            {
                return;
            }
            _dragging = true;
            UpdatePause();
        }

        double dtSec = (e.Timestamp - _dragLastTime).TotalSeconds;
        if (dtSec > 0.001 && dtSec < 0.25)
        {
            double instVx = (e.Position.X - _dragLastX) / dtSec;
            double instVy = (e.Position.Y - _dragLastY) / dtSec;
            _dragVelX = _dragVelX * 0.45 + instVx * 0.55;
            _dragVelY = _dragVelY * 0.45 + instVy * 0.55;
        }
        _dragLastX = e.Position.X;
        _dragLastY = e.Position.Y;
        _dragLastTime = e.Timestamp;

        _rawSwipeDx = dx;
        _rawSwipeDy = dy;

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _swipeX = UndoToastMotion.ComputeSwipeX(dx);
            _swipeY = UndoToastMotion.ComputeSwipeY(dy);
        }
        else
        {
            _swipeX = Math.Clamp(dx, -UndoToastMotion.SwipeDismissDistance, UndoToastMotion.SwipeDismissDistance);
            _swipeY = Math.Clamp(dy, 0.0, UndoToastMotion.SwipeVerticalDismissDistance);
        }

        ApplyAllImperativeVisuals();
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_pointerTracking || e.PointerId != _dragPointerId)
        {
            return;
        }
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        bool wasDragging = _dragging;
        _pointerTracking = false;
        _dragging = false;
        _dragPointerId = -1;

        if (!wasDragging || !_visible)
        {
            return;
        }

        if (UndoToastMotion.ShouldSwipeDismiss(_rawSwipeDx, _rawSwipeDy, _dragVelX, _dragVelY))
        {
            string? message = EffectiveMessage;
            var pending = _pending;
            _pending = null;
            _visible = false;
            _timeline.Stop();
            _isPaused = false;
            _statusNote = "Toast dismissed";
            UpdateShortcutSubscription();
            StartExit(animate: true, swiped: true);
            OnClosed?.Invoke(UndoToastCloseReason.Dismissed);
            OnClosedDetailed?.Invoke(new UndoToastClosedEventArgs(UndoToastCloseReason.Dismissed, message));
            pending?.TrySetResult(false);
            return;
        }

        // Rubber-band spring back to resting position preserving release velocity
        _swipeXVel = _dragVelX * 0.35;
        _swipeYVel = _dragVelY * 0.35;
        UpdatePause();
        EnsureFrameLoop();
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (!_pointerTracking || e.PointerId != _dragPointerId)
        {
            return;
        }
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _pointerTracking = false;
        _dragging = false;
        _dragPointerId = -1;
        _swipeXVel = 0.0;
        _swipeYVel = 0.0;
        UpdatePause();
        EnsureFrameLoop();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || !_visible)
        {
            return;
        }

        if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            e.StopPropagation();
            Dismiss();
            return;
        }

        if (IsShortcutEnabled && IsUndoShortcut(e))
        {
            e.PreventDefault();
            e.StopPropagation();
            Undo();
            return;
        }

        // Pressing Enter while the toast surface itself is focused triggers Undo (buttons handle their own Enter).
        if ((e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.NumpadEnter || string.Equals(e.Key, "Enter", StringComparison.Ordinal)) &&
            ReferenceEquals(e.Target, _surfaceRef.Current))
        {
            e.PreventDefault();
            e.StopPropagation();
            Undo();
        }
    }

    private void UpdateShortcutSubscription()
    {
        var desiredRoot = IsMounted && _visible && IsShortcutEnabled ? Root : null;
        if (ReferenceEquals(desiredRoot, _shortcutRoot) && (_shortcutSubscribed == (desiredRoot is not null)))
        {
            return;
        }

        UnsubscribeShortcut();
        if (desiredRoot is not null)
        {
            _shortcutRoot = desiredRoot;
            _shortcutRoot.Input.PreviewKeyDown += OnRootPreviewKeyDown;
            _shortcutSubscribed = true;
        }
    }

    private void UnsubscribeShortcut()
    {
        if (_shortcutSubscribed && _shortcutRoot is not null)
        {
            _shortcutRoot.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
        }
        _shortcutSubscribed = false;
        _shortcutRoot = null;
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || !_visible || !IsShortcutEnabled || !IsUndoShortcut(e))
        {
            return;
        }
        // A text field keeps its own Ctrl/Cmd+Z undo (official TKCode.Arc behavior).
        if (e.Target is InputElement || _shortcutRoot?.FocusManager.FocusedElement is InputElement)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        Undo();
    }

    private static bool IsUndoShortcut(KeyEvent e)
    {
        if (!e.HasPrimaryModifier) return false;
        if ((e.Modifiers & (KeyModifiers.Shift | KeyModifiers.Alt)) != 0) return false;
        return e.PhysicalKey == PhysicalKey.KeyZ || string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase);
    }

    private static string UndoGestureText() => OperatingSystem.IsMacOS() ? "⌘Z" : "Ctrl+Z";

    #endregion

    #region DrawingSurface Vector Ring, Seconds Typography, Checkmark Morph & Progress Bar

    private void PaintRing(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.PeekTokens();

        float size = MathF.Min(rect.Width, rect.Height);
        if (size <= (float)UndoToastMotion.RingThickness) return;

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float thickness = (float)UndoToastMotion.RingThickness;
        float radius = (size - thickness) * 0.5f;

        bool confirming = _phase == VisualPhase.Confirming || (_phase == VisualPhase.Exiting && _confirmProgress > 0.0);

        if (confirming)
        {
            PaintConfirmationRing(dc, cx, cy, radius, tokens);
            return;
        }

        float ringAlpha = (float)Math.Clamp(_ringOpacity, 0.0, 1.0);
        Color trackColor = ArcSpecialParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * ringAlpha);
        Color arcColor = ArcSpecialParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * ringAlpha);

        // 1. Track circle (official ArcRing TrackBrush = BorderSubtle, Thickness = 2.5)
        dc.StrokePath(VectorPath.FromEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f)), trackColor, s_ringTrackStroke);

        // 2. Active countdown arc (12 o'clock clockwise, Value = 1 - progress, round caps)
        double val = _timeline.RingValue;
        if (val >= 0.9995)
        {
            dc.StrokePath(VectorPath.FromEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f)), arcColor, s_ringArcStroke);
        }
        else if (val > 0.001)
        {
            float startAngle = -MathF.PI * 0.5f;
            float sweepAngle = (float)(Math.PI * 2.0 * val);
            var arcPath = new PathBuilder()
                .AddArc(new Point(cx, cy), radius, radius, startAngle, sweepAngle)
                .ToPath();
            dc.StrokePath(arcPath, arcColor, s_ringArcStroke);
        }

        // 3. Centered seconds label (official PART_Seconds: 11px, Medium weight, TextSecondary)
        string secText = UndoToastMotion.FormatSeconds(_timeline.DisplaySeconds);
        PaintCenteredSeconds(ctx, cx, cy, secText, tokens.TextSecondary);
    }

    private void PaintConfirmationRing(DrawingContext dc, float cx, float cy, float radius, ArcDesignTokens tokens)
    {
        double e = UndoToastMotion.EaseEnter(Math.Clamp(_confirmProgress / 0.65, 0.0, 1.0));
        Color fillBg = ArcSpecialParts.WithAlpha(tokens.Success, (float)(0.14 * e));
        dc.FillEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), fillBg);
        dc.StrokePath(
            VectorPath.FromEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f)),
            tokens.Success,
            s_ringArcStroke);

        // Animated drawn checkmark stroke inside the 28px ring
        double checkT = Math.Clamp((_confirmProgress - 0.08) / 0.52, 0.0, 1.0);
        double checkE = UndoToastMotion.EaseEnter(checkT);
        if (checkE <= 0.01) return;

        var p0 = new Point(cx - radius * 0.42f, cy + radius * 0.03f);
        var p1 = new Point(cx - radius * 0.10f, cy + radius * 0.34f);
        var p2 = new Point(cx + radius * 0.45f, cy - radius * 0.30f);

        var pb = new PathBuilder();
        pb.MoveTo(p0);
        if (checkE < 0.40)
        {
            float seg = (float)(checkE / 0.40);
            pb.LineTo(new Point(p0.X + (p1.X - p0.X) * seg, p0.Y + (p1.Y - p0.Y) * seg));
        }
        else
        {
            pb.LineTo(p1);
            float seg = (float)((checkE - 0.40) / 0.60);
            pb.LineTo(new Point(p1.X + (p2.X - p1.X) * seg, p1.Y + (p2.Y - p1.Y) * seg));
        }
        dc.StrokePath(pb.ToPath(), tokens.Success, s_checkStroke);
    }

    private void PaintCenteredSeconds(DrawingSurfacePaintContext ctx, float cx, float cy, string secText, Color color)
    {
        uint argb = ColorToArgb(color);
        if (_cachedSecLayout is null ||
            !ReferenceEquals(_cachedSecEngine, ctx.TextEngine) ||
            !string.Equals(_cachedSecText, secText, StringComparison.Ordinal) ||
            _cachedSecColorArgb != argb)
        {
            var style = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = (float)UndoToastMotion.SecondsFontSize,
                FontWeight = FontWeight.Medium,
                Color = color,
            };
            _cachedSecLayout = ctx.TextEngine.CreateLayout(
                secText,
                new ParagraphStyle { TextStyle = style, MaxLines = 1 },
                float.PositiveInfinity);
            _cachedSecText = secText;
            _cachedSecColorArgb = argb;
            _cachedSecEngine = ctx.TextEngine;
        }

        float tx = cx - _cachedSecLayout.Width * 0.5f;
        float ty = cy - _cachedSecLayout.Height * 0.5f;
        _cachedSecLayout.Paint(ctx.DrawingContext, new Point(tx, ty));
    }

    private void PaintProgressBar(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 0.5f) return;

        var tokens = ArcThemeManager.PeekTokens();
        bool confirming = _phase == VisualPhase.Confirming || (_phase == VisualPhase.Exiting && _confirmProgress > 0.0);
        float alpha = (float)Math.Clamp(_ringOpacity, 0.0, 1.0);
        float barH = MathF.Min(2.5f, rect.Height);
        float y = rect.Y + rect.Height - barH;
        float r = barH * 0.5f;

        Color trackColor = ArcSpecialParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * alpha);
        dc.FillRoundRect(new RoundRect(new Rect(rect.X, y, rect.Width, barH), r), trackColor);

        double frac = confirming ? 1.0 : _timeline.RingValue;
        float fillW = (float)(rect.Width * Math.Clamp(frac, 0.0, 1.0));
        if (fillW > 0.5f)
        {
            Color fillBase = confirming ? tokens.Success : tokens.Accent;
            Color fillColor = ArcSpecialParts.WithAlpha(fillBase, fillBase.A * alpha);
            dc.FillRoundRect(new RoundRect(new Rect(rect.X, y, fillW, barH), r), fillColor);
        }
    }

    private static uint ColorToArgb(Color c)
    {
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private static string PhaseName(VisualPhase phase) => phase switch
    {
        VisualPhase.Entering => "entering",
        VisualPhase.Showing => "showing",
        VisualPhase.Confirming => "confirming",
        VisualPhase.Exiting => "exiting",
        _ => "hidden",
    };

    #endregion
}
