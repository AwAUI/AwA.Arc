using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A compact confirmation popover anchored to the control that asks it ("Delete these notes?" with Cancel and an action).
/// Faithfully ports <c>TKCode.Arc.ConfirmPopover</c> + <c>OverlayAnchoredPresence</c> natively to AwAUI:
/// <list type="bullet">
///   <item>Unified <see cref="DrawingSurface"/> floating surface (<c>SurfaceRaised</c>, 1 px <c>Border</c>, <c>ShadowFloating</c>) with seamless directional pointer caret.</item>
///   <item>Official <c>OverlayAnchoredMotion.Popover</c> spring scale (0.97 → 1.0, 5 px directional travel on 580 ms <c>CssSpring</c>, 160 ms fade; 160 ms exit at half travel / 0.98) with mid-flight reversal and origin-aligned transform.</item>
///   <item>Viewport collision flipping &amp; clamping so the surface and caret always stay in bounds.</item>
///   <item>Destructive, Accent, Warning, and Neutral semantic tones; optional custom <see cref="Icon"/> (null hides mark).</item>
///   <item>Async <see cref="ConfirmHandler"/> with 60 fps <see cref="DrawingSurface"/> spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph.</item>
///   <item>Optional typed confirmation phrase (<see cref="RequireConfirmationText"/>), <see cref="ConfirmAsync"/> awaitable API, and <see cref="ICommand"/> execution.</item>
///   <item>Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape &amp; outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// All animations execute via <see cref="DrawingSurfaceElement.InvalidatePaint"/> and imperative <see cref="Element.SetStyleOverrides"/> with zero per-frame DOM rebuilds.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Clock subscription is disposed in OnUnmount.")]
public sealed partial class ConfirmPopover : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly string _panelId = ArcSpecialParts.NextId("arc-confirm-popover");
    private readonly string _titleId = ArcSpecialParts.NextId("arc-confirm-popover-title");
    private readonly string _messageId = ArcSpecialParts.NextId("arc-confirm-popover-msg");

    // Discrete states only — NEVER mutated in an animation frame loop.
    private readonly State<bool> _openState = new(false);
    private readonly State<bool> _portalMounted = new(false);
    private readonly State<bool> _busyState = new(false);
    private readonly State<string> _typedPhrase = new("");

    private readonly Ref<Element> _triggerRef = new();
    private readonly Ref<Element> _posWrapperRef = new();
    private readonly Ref<Element> _panelRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _markSurfaceRef = new();
    private readonly Ref<Element> _markGlyphWrapRef = new();
    private readonly Ref<Element> _cancelBtnRef = new();
    private readonly Ref<Element> _confirmBtnRef = new();
    private readonly Ref<Element> _confirmLabelRef = new();
    private readonly Ref<Element> _spinnerSurfaceRef = new();
    private readonly Ref<Element> _phraseInputRef = new();

    private readonly ConfirmPopoverMotionEngine _motion = new();

    private UIRoot? _layoutRoot;
    private IDisposable? _animTimer;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    private bool _initialized;
    private bool? _lastControlledOpen;
    private bool _isBusy;
    private int _busyGeneration;
    private bool _lastTriggerInputWasKeyboard;
    private bool _openedByKeyboard;
    private bool _readyNotified;
    private string? _lastResult;
    private TaskCompletionSource<bool>? _pending;

    // Cached placement state to prevent redundant layout invalidations
    private ConfirmPopoverPlacementResult _placement = new(
        0f, 0f, ConfirmPopoverPlacement.Bottom, ConfirmPopoverAlignment.Center, 152f, 152f, 0f);
    private bool _hasPlaced;
    private Rect _lastAnchorRect;
    private Size _lastPanelSize;
    private Size _lastViewportSize;
    private ConfirmPopoverPlacement _lastPrefPlacement;
    private ConfirmPopoverAlignment _lastPrefAlignment;
    private bool _lastShowArrow;

    #region Public API

    /// <summary>Label for the built-in trigger button when <see cref="Trigger"/> is not supplied.</summary>
    public string TriggerText { get; set; } = "Delete project";

    /// <summary>Optional custom trigger node (mirrors <c>ConfirmPopover.Trigger</c> / <c>ConfirmPopover.Attach</c>).</summary>
    public Node? Trigger { get; set; }

    /// <summary>Short, specific confirmation question (e.g. "Delete these notes?").</summary>
    public string Title { get; set; } = "Delete this project?";

    /// <summary>Optional secondary line explaining the consequence; null or empty hides it.</summary>
    public string? Message { get; set; } = "All environments, deployments, and logs will be permanently removed.";

    /// <summary>Confirm action verb label (e.g. "Delete", "Publish", "Revoke key").</summary>
    public string ConfirmText { get; set; } = "Delete";

    /// <summary>Cancel action label.</summary>
    public string CancelText { get; set; } = "Cancel";

    /// <summary>True (default) for a destructive action using Danger color tokens; false uses Accent/Primary unless <see cref="Tone"/> is specified.</summary>
    public bool IsDestructive { get; set; } = true;

    /// <summary>Optional explicit semantic tone overriding <see cref="IsDestructive"/> (Destructive, Accent, Warning, Neutral).</summary>
    public ConfirmPopoverTone? Tone { get; set; }

    /// <summary>Mark glyph beside the question (defaults to <see cref="ArcIcons.TriangleAlert"/>); set to <c>null</c> to hide the mark.</summary>
    public SvgDocument? Icon { get; set; } = ArcIcons.TriangleAlert;

    /// <summary>Controlled open state; when null, the popover manages its own open state.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Preferred side of the trigger (flips automatically when near a viewport edge).</summary>
    public ConfirmPopoverPlacement Placement { get; set; } = ConfirmPopoverPlacement.Bottom;

    /// <summary>Alignment along the trigger edge (defaults to <see cref="ConfirmPopoverAlignment.Center"/>).</summary>
    public ConfirmPopoverAlignment Alignment { get; set; } = ConfirmPopoverAlignment.Center;

    /// <summary>Gap between trigger edge and popover/caret tip in logical pixels (default 6 px).</summary>
    public double Offset { get; set; } = ConfirmPopoverTokens.DefaultSideOffset;

    /// <summary>Whether to render the integrated directional pointer caret facing the trigger (default true).</summary>
    public bool ShowArrow { get; set; } = true;

    /// <summary>Which button receives keyboard focus when the popover opens (defaults to <see cref="ConfirmPopoverFocus.Cancel"/>).</summary>
    public ConfirmPopoverFocus InitialFocus { get; set; } = ConfirmPopoverFocus.Cancel;

    /// <summary>Optional confirmation phrase the user must type before Confirm becomes enabled.</summary>
    public string? RequireConfirmationText { get; set; }

    /// <summary>Optional placeholder for the typed confirmation input.</summary>
    public string? ConfirmationPlaceholder { get; set; }

    /// <summary>Optional async work to run on confirm; shows a spinner and disables Cancel until it returns true (closes) or false/throws (stays open with retry shake).</summary>
    public Func<Task<bool>>? ConfirmHandler { get; set; }

    /// <summary>Optional <see cref="ICommand"/> executed after confirmation succeeds.</summary>
    public ICommand? Command { get; set; }

    /// <summary>Optional parameter passed to <see cref="Command"/>.</summary>
    public object? CommandParameter { get; set; }

    /// <summary>Invoked when the action is confirmed.</summary>
    public Action? OnConfirm { get; set; }

    /// <summary>Invoked when the popover is cancelled or dismissed.</summary>
    public Action? OnCancel { get; set; }

    /// <summary>Detailed cancel callback carrying <see cref="ConfirmPopoverDismissReason"/>.</summary>
    public Action<ConfirmPopoverCancelledEventArgs>? OnCancelled { get; set; }

    /// <summary>Invoked when open state changes.</summary>
    public Action<bool>? OnOpenChanged { get; set; }

    /// <summary>Optional motion level override (Full / Reduced / Off).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional portal Z-order override (default 60).</summary>
    public int ZOrder { get; set; } = 60;

    /// <summary>Optional callback invoked once mounted with this component instance for imperative control (e.g. <see cref="ConfirmAsync"/>).</summary>
    public Action<ConfirmPopover>? OnReady { get; set; }

    /// <summary>Additional CSS classes on the root wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while <see cref="ConfirmHandler"/> is executing.</summary>
    public bool IsBusy => _isBusy;

    /// <summary>Current logical open state.</summary>
    public bool IsOpenState => IsOpen ?? _openState.Peek();

    /// <summary>Actual resolved placement side after viewport collision flipping.</summary>
    public ConfirmPopoverPlacement ActualPlacement => _placement.ActualSide;

    /// <summary>Last outcome text ("Confirmed", "Cancelled", or null while open/initial).</summary>
    public string? LastResult => _lastResult;

    #endregion

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private ConfirmPopoverTone EffectiveTone => Tone ?? (IsDestructive ? ConfirmPopoverTone.Destructive : ConfirmPopoverTone.Accent);

    private bool PhraseSatisfied =>
        string.IsNullOrEmpty(RequireConfirmationText)
        || string.Equals(_typedPhrase.Peek().Trim(), RequireConfirmationText.Trim(), StringComparison.Ordinal);

    #region Imperative Methods

    /// <summary>Opens the confirmation popover anchored to its trigger.</summary>
    public void Open()
    {
        if (IsOpenState && !_motion.IsClosing)
        {
            return;
        }

        _lastResult = null;
        _typedPhrase.Value = "";
        _busyGeneration++;
        _isBusy = false;
        _busyState.Value = false;
        _motion.SetBusy(false, EffectiveMotionLevel);

        if (IsOpen is null)
        {
            _openState.Value = true;
        }

        StartOpenAnimation();
        OnOpenChanged?.Invoke(true);
    }

    /// <summary>Closes the popover as programmatically cancelled.</summary>
    public void Close() => CancelCore(ConfirmPopoverDismissReason.Programmatic, restoreFocus: true);

    /// <summary>Cancels and closes the popover.</summary>
    public void Cancel() => CancelCore(ConfirmPopoverDismissReason.Programmatic, restoreFocus: true);

    /// <summary>Confirms the action (running <see cref="ConfirmHandler"/> first when configured).</summary>
    public void Confirm() => _ = ConfirmCoreAsync();

    /// <summary>
    /// Opens the confirmation popover and completes when it closes: <c>true</c> if confirmed, <c>false</c> if cancelled.
    /// If already open with a pending task, returns the same task.
    /// </summary>
    public Task<bool> ConfirmAsync()
    {
        if (IsOpenState && _pending is not null)
        {
            return _pending.Task;
        }

        var pending = new TaskCompletionSource<bool>();
        _pending = pending;
        Open();
        return pending.Task;
    }

    #endregion

    #region Lifecycle

    protected override void OnMount()
    {
        if (Root is { } root)
        {
            _layoutRoot = root;
            root.LayoutCompleted += OnLayoutCompleted;
        }
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimClock();
        if (_layoutRoot is not null)
        {
            _layoutRoot.LayoutCompleted -= OnLayoutCompleted;
            _layoutRoot = null;
        }

        _busyGeneration++;
        _isBusy = false;

        var pending = _pending;
        _pending = null;
        pending?.TrySetResult(false);
    }

    #endregion

    #region Open / Close / Confirm Core

    private void ToggleFromTrigger()
    {
        if (IsOpenState)
        {
            CancelCore(ConfirmPopoverDismissReason.Programmatic, restoreFocus: true);
        }
        else
        {
            _openedByKeyboard = _lastTriggerInputWasKeyboard;
            Open();
        }
    }

    private void CancelCore(ConfirmPopoverDismissReason reason, bool restoreFocus)
    {
        bool wasOpen = IsOpenState || _portalMounted.Peek();
        _busyGeneration++;
        _isBusy = false;
        _busyState.Value = false;
        _motion.SetBusy(false, EffectiveMotionLevel);
        _lastResult = "Cancelled";

        if (IsOpen is null)
        {
            _openState.Value = false;
            if (wasOpen)
            {
                StartCloseAnimation(confirmed: false);
                if (restoreFocus && reason != ConfirmPopoverDismissReason.PressOutside)
                {
                    ScheduleRestoreFocusToTrigger(keyboard: reason == ConfirmPopoverDismissReason.Escape || _openedByKeyboard);
                }
            }
        }

        if (wasOpen)
        {
            OnOpenChanged?.Invoke(false);
            OnCancel?.Invoke();
            OnCancelled?.Invoke(new ConfirmPopoverCancelledEventArgs(reason));
        }

        var pending = _pending;
        _pending = null;
        pending?.TrySetResult(false);
    }

    private async Task ConfirmCoreAsync()
    {
        if (!IsOpenState || _isBusy)
        {
            return;
        }

        if (!PhraseSatisfied)
        {
            TriggerErrorFeedback(focusInput: true);
            return;
        }

        if (ConfirmHandler is { } handler)
        {
            int generation = ++_busyGeneration;
            _isBusy = true;
            _busyState.Value = true;
            _motion.SetBusy(true, EffectiveMotionLevel);
            ApplyMotionStyles();
            EnsureAnimClock();

            IDispatcher? dispatcher = Root?.Host?.Dispatcher;
            bool ok;
#pragma warning disable CA1031
            try
            {
                ok = await handler();
            }
            catch (Exception)
            {
                ok = false;
            }
#pragma warning restore CA1031

            void Complete()
            {
                bool current = generation == _busyGeneration && IsOpenState && IsMounted;
                if (generation == _busyGeneration)
                {
                    _isBusy = false;
                    if (IsMounted)
                    {
                        _busyState.Value = false;
                        _motion.SetBusy(false, EffectiveMotionLevel);
                        ApplyMotionStyles();
                    }
                }

                if (!ok)
                {
                    if (current)
                    {
                        TriggerErrorFeedback(focusInput: false);
                        _confirmBtnRef.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                    }
                    return;
                }

                if (!current)
                {
                    // Dismissed while handler ran, but the work succeeded: report confirmation (matches TKCode.Arc).
                    InvokeConfirmedCallbacks();
                    return;
                }

                FinishConfirm();
            }

            if (dispatcher is not null && !dispatcher.CheckAccess())
            {
                dispatcher.Post(Complete);
            }
            else
            {
                Complete();
            }
            return;
        }

        FinishConfirm();
    }

    private void FinishConfirm()
    {
        _lastResult = "Confirmed";
        if (IsOpen is null)
        {
            _openState.Value = false;
            StartCloseAnimation(confirmed: true);
            ScheduleRestoreFocusToTrigger(keyboard: _openedByKeyboard);
        }

        OnOpenChanged?.Invoke(false);
        InvokeConfirmedCallbacks();

        var pending = _pending;
        _pending = null;
        pending?.TrySetResult(true);
    }

    private void InvokeConfirmedCallbacks()
    {
        OnConfirm?.Invoke();
        if (Command is { } command && command.CanExecute(CommandParameter))
        {
            command.Execute(CommandParameter);
        }
    }

    private void TriggerErrorFeedback(bool focusInput)
    {
        _motion.TriggerErrorShake(EffectiveMotionLevel);
        ApplyMotionStyles();
        EnsureAnimClock();
        if (focusInput)
        {
            _phraseInputRef.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        }
    }

    private void StartOpenAnimation()
    {
        _hasPlaced = false;
        _portalMounted.Value = true;
        var level = EffectiveMotionLevel;
        _motion.StartOpen(level);
        ApplyMotionStyles();
        if (level != ArcMotionLevel.Off)
        {
            EnsureAnimClock();
        }
        else
        {
            StopAnimClock();
        }
    }

    private void StartCloseAnimation(bool confirmed)
    {
        var level = EffectiveMotionLevel;
        bool immediate = _motion.StartClose(level, confirmed);
        if (immediate)
        {
            StopAnimClock();
            _portalMounted.Value = false;
            _hasPlaced = false;
            return;
        }

        ApplyMotionStyles();
        EnsureAnimClock();
    }

    private void ScheduleRestoreFocusToTrigger(bool keyboard)
    {
        if (Root is { } root)
        {
            // Run after reconciliation deactivates FocusScope so focus trapping cannot pull focus back into the closing panel.
            root.RequestAfterLayout(() =>
            {
                if (IsMounted && !IsOpenState)
                {
                    RestoreFocusToTrigger(keyboard);
                }
            });
        }
        else
        {
            RestoreFocusToTrigger(keyboard);
        }
    }

    private void RestoreFocusToTrigger(bool keyboard)
    {
        Element? triggerEl = FindFocusableTrigger();
        if (triggerEl is { IsAttached: true })
        {
            triggerEl.Focus(new FocusOptions
            {
                Origin = keyboard ? FocusOrigin.Keyboard : FocusOrigin.Pointer,
                PreventScroll = true,
            });
        }
    }

    private Element? FindFocusableTrigger()
    {
        Element? root = _triggerRef.Current;
        if (root is null || !root.IsAttached)
        {
            return null;
        }
        if (string.Equals(root.Tag, "button", StringComparison.OrdinalIgnoreCase) || root.TabIndex >= 0)
        {
            return root;
        }
        if (Root is { } uiRoot)
        {
            var tabOrder = uiRoot.FocusManager.GetTabOrder(root);
            if (tabOrder.Count > 0)
            {
                return tabOrder[0];
            }
        }
        return root;
    }

    #endregion

    #region Layout & Zero-DOM-Rebuild Animation Loop

    private void OnLayoutCompleted(UIRoot root)
    {
        if (!IsMounted || !_portalMounted.Peek())
        {
            return;
        }

        PositionPopover(root);
    }

    private void PositionPopover(UIRoot root)
    {
        Element? anchorEl = _triggerRef.Current;
        Element? posWrapper = _posWrapperRef.Current;
        Element? panelEl = _panelRef.Current;
        if (anchorEl is null || posWrapper is null || panelEl is null || !anchorEl.IsRendered || !panelEl.IsRendered)
        {
            return;
        }

        Rect anchorRect = anchorEl.GetBoundingClientRect();
        Size panelSize = panelEl.BoundingRect.Size;
        if (panelSize.Width <= 0f || panelSize.Height <= 0f)
        {
            panelSize = panelEl.GetBoundingClientRect().Size;
        }
        Size viewportSize = root.ViewportSize;
        if (!anchorRect.IsFinite || panelSize.Width <= 0f || panelSize.Height <= 0f)
        {
            return;
        }

        bool inputsChanged = !_hasPlaced
            || !RectApproxEqual(anchorRect, _lastAnchorRect)
            || !SizeApproxEqual(panelSize, _lastPanelSize)
            || !SizeApproxEqual(viewportSize, _lastViewportSize)
            || _lastPrefPlacement != Placement
            || _lastPrefAlignment != Alignment
            || _lastShowArrow != ShowArrow;

        if (!inputsChanged)
        {
            return;
        }

        _lastAnchorRect = anchorRect;
        _lastPanelSize = panelSize;
        _lastViewportSize = viewportSize;
        _lastPrefPlacement = Placement;
        _lastPrefAlignment = Alignment;
        _lastShowArrow = ShowArrow;

        var tokens = ArcThemeManager.PeekTokens();
        var viewport = new Rect(0f, 0f, viewportSize.Width, viewportSize.Height);
        var next = ConfirmPopoverLayout.Compute(
            anchorRect,
            panelSize,
            viewport,
            Placement,
            Alignment,
            (float)Offset,
            ShowArrow,
            (float)tokens.RadiusPanel);

        bool placementChanged = !_hasPlaced || next != _placement;
        _placement = next;
        _hasPlaced = true;

        if (placementChanged)
        {
            posWrapper.SetStyleOverride("left", FormattableString.Invariant($"{next.X:0.##}px"));
            posWrapper.SetStyleOverride("top", FormattableString.Invariant($"{next.Y:0.##}px"));

            panelEl.SetAttributeOverride("data-side", SideName(next.ActualSide));
            panelEl.SetAttributeOverride("data-align", AlignName(next.Alignment));
            ApplyMotionStyles();
            InvalidateVectorSurfaces();
        }
    }

    private void EnsureAnimClock()
    {
        if (_animTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animTimer = clock.Schedule(s_frameInterval, OnAnimTick);
    }

    private void StopAnimClock()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastFrameTime = false;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (!IsMounted)
        {
            return;
        }

        var clock = Root?.Clock;
        double dtMs = 16.0;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasLastFrameTime)
            {
                double delta = (now - _lastFrameTime).TotalMilliseconds;
                if (delta > 0.1)
                {
                    dtMs = delta;
                }
            }
            _lastFrameTime = now;
            _hasLastFrameTime = true;
        }

        var level = EffectiveMotionLevel;
        bool exitFinished = _motion.Step(dtMs, level);
        ApplyMotionStyles();
        InvalidateVectorSurfaces();

        if (exitFinished)
        {
            StopAnimClock();
            _hasPlaced = false;
            _portalMounted.Value = false;
            return;
        }

        if (_motion.IsAnimating)
        {
            _animTimer = clock?.Schedule(s_frameInterval, OnAnimTick);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void ApplyMotionStyles()
    {
        if (_panelRef.Current is { IsAttached: true } panel)
        {
            var (travelX, travelY) = ConfirmPopoverLayout.TravelOffset(_placement.ActualSide, _motion.Travel);
            float tx = travelX + (float)_motion.ShakeX;
            float ty = travelY;
            double scale = _motion.Scale;
            double opacity = _motion.Opacity;

            string originCss = FormattableString.Invariant($"{_placement.OriginX:0.##}px {_placement.OriginY:0.##}px");
            string transformCss = Math.Abs(tx) < 0.01f && Math.Abs(ty) < 0.01f && Math.Abs(scale - 1.0) < 0.0005
                ? "none"
                : FormattableString.Invariant($"translate({tx:0.##}px, {ty:0.##}px) scale({scale:0.####})");

            panel.SetStyleOverride("transform-origin", originCss);
            panel.SetStyleOverride("transform", transformCss);
            panel.SetStyleOverride("opacity", FormattableString.Invariant($"{opacity:0.####}"));
        }

        double busyFade = _motion.BusyFade;
        if (_confirmLabelRef.Current is { IsAttached: true } labelEl)
        {
            double labelOpacity = Math.Clamp(1.0 - busyFade, 0.0, 1.0);
            labelEl.SetStyleOverride("opacity", FormattableString.Invariant($"{labelOpacity:0.###}"));
        }

        if (_markGlyphWrapRef.Current is { IsAttached: true } glyphEl)
        {
            double glyphOpacity = Math.Clamp(1.0 - _motion.ConfirmFlash, 0.0, 1.0);
            glyphEl.SetStyleOverride("opacity", FormattableString.Invariant($"{glyphOpacity:0.###}"));
        }
    }

    private void InvalidateVectorSurfaces()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement bgSurface)
        {
            bgSurface.InvalidatePaint();
        }
        if (_markSurfaceRef.Current is DrawingSurfaceElement markSurface)
        {
            markSurface.InvalidatePaint();
        }
        if (_spinnerSurfaceRef.Current is DrawingSurfaceElement spinnerSurface)
        {
            spinnerSurface.InvalidatePaint();
        }
    }

    #endregion

    #region Build

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool open = IsOpen ?? _openState.Value;
        bool busy = _busyState.Value;
        var tone = EffectiveTone;
        bool? controlledOpen = IsOpen;

        // First-mount snap (pure in-memory motion state; never writes State<T> inside Build)
        if (!_initialized && open)
        {
            _motion.SnapOpen();
        }

        // Sync initial / controlled IsOpen transitions in UseEffect (zero AW1005 diagnostics)
        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _lastControlledOpen = controlledOpen;
                if (open && !_portalMounted.Peek())
                {
                    _motion.SnapOpen();
                    _portalMounted.Value = true;
                }
                return null;
            }

            if (controlledOpen != _lastControlledOpen)
            {
                bool prev = _lastControlledOpen ?? _openState.Peek();
                _lastControlledOpen = controlledOpen;
                if (open && !prev)
                {
                    StartOpenAnimation();
                }
                else if (!open && prev)
                {
                    StartCloseAnimation(confirmed: false);
                }
            }

            return null;
        }, controlledOpen, open);

        bool mounted = open || _portalMounted.Value;

        Node triggerNode = BuildTrigger(open, tone);
        var rootChildren = new NodeList(mounted ? 2 : 1) { triggerNode };

        if (mounted)
        {
            rootChildren.Add(BuildPortal(open, busy, tone, tokens));
        }

        var root = ArcSpecialParts.Style(
            new Div { Children = rootChildren },
            "arc-confirm-popover",
            "relative inline-flex items-center",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        root.Attributes["data-tone"] = ToneName(tone);
        return root;
    }

    private Node BuildTrigger(bool open, ConfirmPopoverTone tone)
    {
        if (Trigger is not null)
        {
            var wrapper = new Span
            {
                Ref = _triggerRef,
                Class = "inline-flex items-center",
                OnPointerDown = _ => _lastTriggerInputWasKeyboard = false,
                OnClick = e =>
                {
                    if (!e.DefaultPrevented)
                    {
                        ToggleFromTrigger();
                    }
                },
                OnKeyDown = e =>
                {
                    if (e.Key is "Enter" or " ")
                    {
                        _lastTriggerInputWasKeyboard = true;
                        // Non-button triggers open directly; native <button> children will fire OnClick.
                        if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                        {
                            e.PreventDefault();
                            ToggleFromTrigger();
                        }
                    }
                },
                Children = [Trigger],
            };
            wrapper.Attributes["data-slot"] = "arc-confirm-popover-trigger";
            wrapper.Attributes["aria-expanded"] = open ? "true" : "false";
            wrapper.Attributes["aria-controls"] = _panelId;
            wrapper.Attributes["data-state"] = open ? "open" : "closed";
            return wrapper;
        }

        string triggerToneClass = tone switch
        {
            ConfirmPopoverTone.Destructive =>
                "bg-surface text-danger border-border hover:border-danger hover:bg-surface-muted",
            ConfirmPopoverTone.Warning =>
                "bg-surface text-warning border-border hover:border-warning hover:bg-surface-muted",
            ConfirmPopoverTone.Accent =>
                "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting",
            _ =>
                "bg-surface text-foreground border-border hover:bg-surface-muted hover:shadow-resting",
        };

        var triggerGlyph = tone switch
        {
            ConfirmPopoverTone.Destructive => ArcIcons.Trash2,
            ConfirmPopoverTone.Warning => ArcIcons.TriangleAlert,
            ConfirmPopoverTone.Accent => ArcIcons.Send,
            _ => ArcIcons.Info,
        };

        var btn = new UIButton
        {
            Ref = _triggerRef,
            Class = ArcSpecialParts.Cn(
                "inline-flex shrink-0 items-center justify-center gap-1.5 rounded-control border font-medium whitespace-nowrap outline-none select-none cursor-pointer " +
                "min-h-[var(--arc-control-sm)] px-[var(--arc-btn-px-sm)] text-[13px] transition-colors " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                triggerToneClass),
            OnPointerDown = _ => _lastTriggerInputWasKeyboard = false,
            OnKeyDown = e =>
            {
                if (e.Key is "Enter" or " ")
                {
                    _lastTriggerInputWasKeyboard = true;
                }
            },
            OnClick = _ => ToggleFromTrigger(),
            Children =
            [
                ArcSpecialParts.Glyph(triggerGlyph, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(TriggerText),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-haspopup"] = "dialog";
        btn.Attributes["aria-expanded"] = open ? "true" : "false";
        btn.Attributes["aria-controls"] = _panelId;
        btn.Attributes["data-state"] = open ? "open" : "closed";
        btn.Attributes["data-slot"] = "arc-confirm-popover-trigger";
        return btn;
    }

    private Node BuildPortal(bool open, bool busy, ConfirmPopoverTone tone, ArcDesignTokens tokens)
    {
        float pad = tokens.Density == ArcDensity.Compact
            ? ConfirmPopoverTokens.PanelPaddingCompact
            : ConfirmPopoverTokens.PanelPaddingComfortable;
        bool hasIcon = Icon is not null;
        bool hasMessage = !string.IsNullOrEmpty(Message);
        bool hasPhrase = !string.IsNullOrEmpty(RequireConfirmationText);
        bool confirmDisabled = busy || (hasPhrase && !PhraseSatisfied);

        // Background + integrated directional pointer caret surface.
        // Expanded beyond the panel bounds by the shadow + caret bleed so AwAUI's ContentInk
        // includes the full floating shadow and caret when opacity < 1 allocates an offscreen layer.
        const float bleedX = ConfirmPopoverTokens.SurfaceBleedX;
        const float bleedTop = ConfirmPopoverTokens.SurfaceBleedTop;
        const float bleedBottom = ConfirmPopoverTokens.SurfaceBleedBottom;

        var bgSurface = new DrawingSurface(ctx =>
        {
            float cardWidth = ctx.ContentBox.Width - 2f * bleedX;
            float cardHeight = ctx.ContentBox.Height - bleedTop - bleedBottom;
            if (cardWidth <= 1f || cardHeight <= 1f)
            {
                return;
            }

            var currentTokens = ArcThemeManager.PeekTokens();
            ctx.DrawingContext.Save();
            ctx.DrawingContext.Translate(bleedX, bleedTop);
            try
            {
                ConfirmPopoverPainter.PaintSurface(
                    ctx.DrawingContext,
                    new Rect(0f, 0f, cardWidth, cardHeight),
                    (float)currentTokens.RadiusPanel,
                    _placement.ActualSide,
                    ShowArrow,
                    _placement.ArrowCenterOffset,
                    (float)_motion.ErrorPulse,
                    currentTokens);
            }
            finally
            {
                ctx.DrawingContext.Restore();
            }
        })
        {
            Ref = _surfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = FormattableString.Invariant(
                $"position: absolute; left: -{bleedX:0}px; top: -{bleedTop:0}px; right: -{bleedX:0}px; bottom: -{bleedBottom:0}px;"),
        };
        bgSurface.Attributes["aria-hidden"] = "true";
        bgSurface.Attributes["data-slot"] = "arc-confirm-popover-surface";

        // Top content row: optional 32px Mark + Title/Message stack
        var bodyRowChildren = new NodeList(2);

        if (hasIcon && Icon is { } iconDoc)
        {
            string glyphColorClass = tone switch
            {
                ConfirmPopoverTone.Destructive => "text-danger",
                ConfirmPopoverTone.Warning => "text-warning",
                ConfirmPopoverTone.Neutral => "text-foreground",
                _ => "text-accent",
            };

            var markSurface = new DrawingSurface(ctx =>
            {
                ConfirmPopoverPainter.PaintMark(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    EffectiveTone,
                    (float)_motion.ErrorPulse,
                    (float)_motion.ConfirmFlash,
                    ArcThemeManager.PeekTokens());
            })
            {
                Ref = _markSurfaceRef,
                ClipToBounds = false,
                Class = "pointer-events-none",
                Style = "position: absolute; inset: 0; width: 32px; height: 32px;",
            };

            var glyphWrap = new Span
            {
                Ref = _markGlyphWrapRef,
                Class = ArcSpecialParts.Cn("relative z-10 inline-flex items-center justify-center pointer-events-none", glyphColorClass),
                Style = FormattableString.Invariant($"opacity: {Math.Clamp(1.0 - _motion.ConfirmFlash, 0.0, 1.0):0.###};"),
                Children = [ArcSpecialParts.Glyph(iconDoc, "size-4 shrink-0 pointer-events-none")],
            };

            var markBox = new Div
            {
                Class = "relative flex shrink-0 items-center justify-center",
                Style = "width: 32px; height: 32px;",
                Children = [markSurface, glyphWrap],
            };
            markBox.Attributes["data-slot"] = "arc-confirm-popover-mark";
            markBox.Attributes["aria-hidden"] = "true";
            bodyRowChildren.Add(markBox);
        }

        var textChildren = new NodeList(hasMessage ? 2 : 1);
        var titleNode = new UIText(Title)
        {
            Id = _titleId,
            Class = "font-medium text-foreground",
            Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px; line-height: {ConfirmPopoverTokens.TitleLineHeight:0}px;"),
        };
        titleNode.Attributes["data-slot"] = "arc-confirm-popover-title";
        textChildren.Add(titleNode);

        if (hasMessage && Message is { } messageText)
        {
            var msgNode = new UIText(messageText)
            {
                Id = _messageId,
                Class = "text-secondary",
                Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px; line-height: {ConfirmPopoverTokens.MessageLineHeight:0}px;"),
            };
            msgNode.Attributes["data-slot"] = "arc-confirm-popover-message";
            textChildren.Add(msgNode);
        }

        var textColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 justify-center",
            Style = FormattableString.Invariant(
                $"gap: {ConfirmPopoverTokens.TextSpacing:0}px;{(hasIcon ? $" margin-left: {ConfirmPopoverTokens.TextMarginLeft:0}px;" : "")}"),
            Children = textChildren,
        };
        bodyRowChildren.Add(textColumn);

        var headerRow = new Div
        {
            Class = "flex items-start w-full",
            Children = bodyRowChildren,
        };

        var innerChildren = new NodeList(hasPhrase ? 3 : 2) { headerRow };

        // Optional typed confirmation input
        if (hasPhrase && RequireConfirmationText is { } phrase)
        {
            string currentTyped = _typedPhrase.Value;
            var phraseInput = new UIInput
            {
                Ref = _phraseInputRef,
                Value = currentTyped,
                Placeholder = ConfirmationPlaceholder ?? $"Type \"{phrase}\" to confirm",
                Disabled = busy,
                Class = "w-full rounded-[10px] border border-border bg-surface px-3 py-1.5 text-xs text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnInput = e => _typedPhrase.Value = e.Value,
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Confirm();
                    }
                },
            };
            phraseInput.Attributes["data-slot"] = "arc-confirm-popover-input";
            phraseInput.Attributes["aria-label"] = $"Type {phrase} to confirm";

            innerChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5",
                Style = "margin-top: 12px;",
                Children =
                [
                    new UIText($"Type \"{phrase}\" to confirm") { Class = "text-[11px] font-medium text-muted" },
                    phraseInput,
                ],
            });
        }

        // Actions row (Cancel + Confirm, small, right-aligned, 8px apart, 16px margin top)
        var cancelBtn = new UIButton
        {
            Ref = _cancelBtnRef,
            Disabled = busy,
            Class = ArcSpecialParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-control border font-medium whitespace-nowrap outline-none select-none " +
                "min-h-[var(--arc-control-sm)] px-[var(--arc-btn-px-sm)] text-[13px] transition-colors " +
                "bg-surface text-foreground border-border hover:bg-surface-muted hover:shadow-resting " +
                "disabled:bg-surface-muted disabled:text-muted disabled:border-border " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised",
                busy ? "cursor-not-allowed" : "cursor-pointer"),
            OnClick = e =>
            {
                e.StopPropagation();
                CancelCore(ConfirmPopoverDismissReason.Programmatic, restoreFocus: true);
            },
            Children = [new UIText(CancelText)],
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-confirm-popover-cancel";
        cancelBtn.Attributes["data-variant"] = "secondary";
        cancelBtn.Attributes["data-size"] = "sm";
        if (InitialFocus == ConfirmPopoverFocus.Cancel)
        {
            cancelBtn.Attributes["data-initial-focus"] = "true";
        }

        string confirmVariantClass = tone switch
        {
            ConfirmPopoverTone.Destructive =>
                "bg-surface text-danger border-border hover:border-danger hover:bg-surface-muted " +
                "disabled:bg-surface-muted disabled:border-border disabled:text-[var(--arc-danger-disabled)]",
            ConfirmPopoverTone.Warning =>
                "bg-surface text-warning border-border hover:border-warning hover:bg-surface-muted " +
                "disabled:bg-surface-muted disabled:border-border disabled:text-muted",
            ConfirmPopoverTone.Neutral =>
                "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting disabled:opacity-[0.52]",
            _ =>
                "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting disabled:opacity-[0.52]",
        };

        var confirmLabel = new Span
        {
            Ref = _confirmLabelRef,
            Class = "inline-flex items-center justify-center whitespace-nowrap",
            Style = FormattableString.Invariant($"opacity: {Math.Clamp(1.0 - _motion.BusyFade, 0.0, 1.0):0.###};"),
            Children = [new UIText(ConfirmText)],
        };

        var spinnerSurface = new DrawingSurface(ctx =>
        {
            float spinnerOpacity = (float)_motion.BusyFade;
            if (spinnerOpacity <= 0.002f) return;
            var cur = ArcThemeManager.PeekTokens();
            Color spinnerColor = EffectiveTone switch
            {
                ConfirmPopoverTone.Destructive => cur.Danger,
                ConfirmPopoverTone.Warning => cur.Warning,
                _ => cur.Background,
            };
            ConfirmPopoverPainter.PaintSpinner(ctx.DrawingContext, ctx.ContentBox, _motion.SpinnerAngleRad, spinnerOpacity, spinnerColor);
        })
        {
            Ref = _spinnerSurfaceRef,
            Width = 14f,
            Height = 14f,
            Class = "pointer-events-none",
        };

        var spinnerWrap = new Span
        {
            Class = "pointer-events-none flex items-center justify-center",
            Style = "position: absolute; inset: 0;",
            Children = [spinnerSurface],
        };
        spinnerWrap.Attributes["aria-hidden"] = "true";

        var confirmBtn = new UIButton
        {
            Ref = _confirmBtnRef,
            Disabled = confirmDisabled && !busy,
            Class = ArcSpecialParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-control border font-medium whitespace-nowrap outline-none select-none " +
                "min-h-[var(--arc-control-sm)] px-[var(--arc-btn-px-sm)] text-[13px] transition-colors " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised",
                confirmVariantClass,
                busy ? "cursor-progress" : (confirmDisabled ? "cursor-not-allowed" : "cursor-pointer")),
            OnClick = e =>
            {
                e.StopPropagation();
                if (!busy)
                {
                    Confirm();
                }
            },
            Children = [confirmLabel, spinnerWrap],
        };
        confirmBtn.Attributes["type"] = "button";
        confirmBtn.Attributes["data-slot"] = "arc-confirm-popover-confirm";
        confirmBtn.Attributes["data-variant"] = tone == ConfirmPopoverTone.Destructive ? "danger" : "primary";
        confirmBtn.Attributes["data-size"] = "sm";
        confirmBtn.Attributes["aria-describedby"] = _titleId;
        confirmBtn.Attributes["aria-busy"] = busy ? "true" : null;
        confirmBtn.Attributes["aria-disabled"] = busy ? "true" : null;
        confirmBtn.Attributes["data-loading"] = busy ? "true" : null;
        if (InitialFocus == ConfirmPopoverFocus.Confirm)
        {
            confirmBtn.Attributes["data-initial-focus"] = "true";
        }

        var actionsRow = new Div
        {
            Class = "flex items-center justify-end",
            Style = FormattableString.Invariant(
                $"margin-top: {ConfirmPopoverTokens.ActionsMarginTop:0}px; gap: {ConfirmPopoverTokens.ActionsSpacing:0}px;"),
            Children = [cancelBtn, confirmBtn],
        };
        innerChildren.Add(actionsRow);

        var contentInner = new Div
        {
            Class = "relative z-10 flex flex-col",
            Style = FormattableString.Invariant($"width: {ConfirmPopoverTokens.PanelWidth:0}px;"),
            Children = innerChildren,
        };

        // Compute initial inline transform & opacity matching current motion state
        var (initTx, initTy) = ConfirmPopoverLayout.TravelOffset(_placement.ActualSide, _motion.Travel);
        string initTransform = Math.Abs(initTx) < 0.01f && Math.Abs(initTy) < 0.01f && Math.Abs(_motion.Scale - 1.0) < 0.0005
            ? "none"
            : FormattableString.Invariant($"translate({initTx + (float)_motion.ShakeX:0.##}px, {initTy:0.##}px) scale({_motion.Scale:0.####})");

        var panel = new Div
        {
            Id = _panelId,
            Ref = _panelRef,
            Role = Role.AlertDialog,
            TabIndex = open ? -1 : null,
            Class = "relative outline-none select-none text-foreground",
            Style = FormattableString.Invariant(
                $"padding: {pad:0}px; transform-origin: {_placement.OriginX:0.##}px {_placement.OriginY:0.##}px; transform: {initTransform}; opacity: {_motion.Opacity:0.####};{(open ? "" : " pointer-events: none;")}"),
            OnKeyDown = OnPanelKeyDown,
            Children = [bgSurface, contentInner],
        };
        panel.Attributes["data-slot"] = "arc-confirm-popover-panel";
        panel.Attributes["data-state"] = open ? "open" : "closed";
        panel.Attributes["data-side"] = SideName(_placement.ActualSide);
        panel.Attributes["data-align"] = AlignName(_placement.Alignment);
        panel.Attributes["data-tone"] = ToneName(tone);
        panel.Attributes["data-has-icon"] = hasIcon ? "true" : "false";
        panel.Attributes["data-has-message"] = hasMessage ? "true" : "false";
        panel.Attributes["aria-labelledby"] = _titleId;
        if (hasMessage)
        {
            panel.Attributes["aria-describedby"] = _messageId;
        }
        if (!open)
        {
            panel.Attributes["aria-hidden"] = "true";
        }

        var posWrapper = new Div
        {
            Ref = _posWrapperRef,
            Style = FormattableString.Invariant(
                $"position: fixed; left: {_placement.X:0.##}px; top: {_placement.Y:0.##}px; z-index: {ZOrder}; min-width: max-content;"),
            Children = [panel],
        };
        posWrapper.Attributes["data-slot"] = "arc-confirm-popover-positioner";

        var layer = new DismissableLayer
        {
            Active = open,
            DisableOutsidePointerEvents = false,
            OnInteractOutside = e =>
            {
                if (e.Target is { } target && _triggerRef.Current is { } trigger && trigger.IsInclusiveAncestorOf(target))
                {
                    e.PreventDefault();
                }
            },
            OnFocusOutside = e =>
            {
                // Match TKCode.Arc OverlayAnchoredPresence: Escape and outside pointer press dismiss; passive focus shifts do not.
                e.PreventDefault();
            },
            OnDismiss = reason =>
            {
                if (!open) return;
                var mapped = reason == DismissReason.EscapeKey
                    ? ConfirmPopoverDismissReason.Escape
                    : ConfirmPopoverDismissReason.PressOutside;
                CancelCore(mapped, restoreFocus: mapped == ConfirmPopoverDismissReason.Escape);
            },
            Children = [posWrapper],
        };

        var scope = new FocusScope
        {
            Active = open,
            Loop = open,
            Trapped = open,
            OnMountAutoFocus = e =>
            {
                e.PreventDefault();
                Element? target = !string.IsNullOrEmpty(RequireConfirmationText) && _phraseInputRef.Current is { IsAttached: true } input
                    ? input
                    : InitialFocus == ConfirmPopoverFocus.Confirm
                        ? _confirmBtnRef.Current
                        : _cancelBtnRef.Current;
                target?.Focus(new FocusOptions
                {
                    Origin = _openedByKeyboard ? FocusOrigin.Keyboard : FocusOrigin.Pointer,
                    PreventScroll = true,
                });
            },
            OnUnmountAutoFocus = e =>
            {
                // Focus restoration is handled synchronously in CancelCore / FinishConfirm so focus returns immediately even while exit plays.
                e.PreventDefault();
            },
            Children = [layer],
        };

        return new UIPortal
        {
            ZOrder = ZOrder,
            Children = [scope],
        };
    }

    private void OnPanelKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || !IsOpenState)
        {
            return;
        }

        // Left and Right move between Cancel and Confirm, matching TKCode.Arc ConfirmPopoverPanel.OnKeyDown
        if (e.Key is "ArrowLeft" or "ArrowRight")
        {
            var focused = Root?.FocusManager.FocusedElement;
            bool onCancel = focused is not null && ReferenceEquals(focused, _cancelBtnRef.Current);
            bool onConfirm = focused is not null && ReferenceEquals(focused, _confirmBtnRef.Current);
            if (onCancel || onConfirm)
            {
                Element? next = string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal)
                    ? _confirmBtnRef.Current
                    : _cancelBtnRef.Current;
                if (next is { IsAttached: true, IsDisabled: false })
                {
                    next.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, PreventScroll = true });
                    e.PreventDefault();
                }
            }
        }
    }

    #endregion

    #region Helpers

    private static bool RectApproxEqual(Rect a, Rect b)
        => MathF.Abs(a.X - b.X) < 0.25f
        && MathF.Abs(a.Y - b.Y) < 0.25f
        && MathF.Abs(a.Width - b.Width) < 0.25f
        && MathF.Abs(a.Height - b.Height) < 0.25f;

    private static bool SizeApproxEqual(Size a, Size b)
        => MathF.Abs(a.Width - b.Width) < 0.25f
        && MathF.Abs(a.Height - b.Height) < 0.25f;

    private static string SideName(ConfirmPopoverPlacement side) => side switch
    {
        ConfirmPopoverPlacement.Top => "top",
        ConfirmPopoverPlacement.Left => "left",
        ConfirmPopoverPlacement.Right => "right",
        _ => "bottom",
    };

    private static string AlignName(ConfirmPopoverAlignment align) => align switch
    {
        ConfirmPopoverAlignment.Start => "start",
        ConfirmPopoverAlignment.End => "end",
        _ => "center",
    };

    private static string ToneName(ConfirmPopoverTone tone) => tone switch
    {
        ConfirmPopoverTone.Destructive => "destructive",
        ConfirmPopoverTone.Warning => "warning",
        ConfirmPopoverTone.Neutral => "neutral",
        _ => "accent",
    };

    #endregion
}
