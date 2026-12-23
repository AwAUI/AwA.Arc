using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Lifecycle phase of a <see cref="ConfirmMorph"/> confirmation pill.</summary>
public enum ConfirmMorphState
{
    Idle,
    Confirming,
    Pending,
    Done,
    Error,
}

/// <summary>Confirmation interaction mode for <see cref="ConfirmMorph"/>.</summary>
public enum ConfirmMorphMode
{
    /// <summary>Single click on Confirm (after 280ms arming delay).</summary>
    Press,

    /// <summary>Press and hold Confirm until its edge-inverted fill sweeps to 100%.</summary>
    Hold,

    /// <summary>Press Confirm to start a short cancellable countdown.</summary>
    Countdown,
}

/// <summary>Semantic tone for the <see cref="ConfirmMorph"/> confirmation button.</summary>
public enum ConfirmMorphTone
{
    Danger,
    Neutral,
}

/// <summary>
/// Arc in-place confirmation pill: morphs smoothly in width (<see cref="ArcSpring.Morph"/> growing,
/// <see cref="ArcSpring.Smooth"/> shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending →
/// Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts,
/// staggered blur-swap faces, and P15 <see cref="ArcStrokeDraw"/> completion check.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ConfirmMorph : Component
{
    private const int ArmDelayMs = 280;
    private const string CheckPathData = "M4 12l5 5L20 6";

    private ControllableState<ConfirmMorphState> _state => field ??= new();
    private MotionValue _holdProgress => field ??= new(0);
    private State<bool> _holding => field ??= new(false);
    private State<bool> _counting => field ??= new(false);
    private State<int> _secondsLeft => field ??= new(0);
    private State<bool> _isUndoing => field ??= new(false);
    private Ref<Element> _holdFillRef => field ??= new();
    private VisualBindCallback? _fillVisual;
    private Action? _holdTick;

    private IDisposable? _timeoutTimer;
    private IDisposable? _holdTimer;
    private IDisposable? _countdownTimer;
    private TimeSpan _armedAt;
    private TimeSpan _holdStartedAt;
    private double _remainingTimeoutMs;
    private TimeSpan _timeoutStartedAt;
    private bool _hovered;
    private bool _isHolding;
    private int _generation;
    private bool _unmounted;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public string Label { get; set; } = "Delete project";
    public SvgDocument? Icon { get; set; }
    public string? Prompt { get; set; }
    public string ConfirmLabel { get; set; } = "Delete";
    public string CancelLabel { get; set; } = "Cancel";
    public string PendingLabel { get; set; } = "Deleting";
    public string DoneLabel { get; set; } = "Deleted";
    public string ErrorLabel { get; set; } = "Couldn't finish";
    public string RetryLabel { get; set; } = "Retry";
    public string UndoLabel { get; set; } = "Undo";
    public string UndoingLabel { get; set; } = "Restoring";
    public ConfirmMorphTone Tone { get; set; } = ConfirmMorphTone.Danger;
    public ConfirmMorphMode ConfirmMode { get; set; } = ConfirmMorphMode.Press;
    public int HoldDurationMs { get; set; } = 1000;
    public int CountdownSeconds { get; set; } = 3;
    public int ConfirmTimeoutMs { get; set; } = 6000;
    public int ResultTimeoutMs { get; set; } = 5000;
    public ConfirmMorphState? State { get; set; }
    public ConfirmMorphState DefaultState { get; set; } = ConfirmMorphState.Idle;
    public Action<ConfirmMorphState>? StateChanged { get; set; }
    public Func<Task>? ConfirmAction { get; set; }
    public Func<Task>? UndoAction { get; set; }
    public Action? OnConfirm { get; set; }
    public Action? OnUndo { get; set; }
    public Action? OnCancel { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _unmounted = true;
        _generation++;
        StopAllTimers();
        _holdProgress.Dispose();
    }

    private void ApplyHoldFillOverride(double _)
    {
        if (_holdFillRef.Current is not { IsAttached: true } fill) return;
        var props = VisualProps.Identity;
        ApplyFillVisual(ref props);
        fill.SetVisualOverride(in props);
    }

    /// <summary>Reveals the inverted face from the left. Composite-only, so a hold never restyles or repaints.</summary>
    private void ApplyFillVisual(ref VisualProps props)
    {
        double p = Math.Clamp(_holdProgress.Peek(), 0d, 1d);
        if (p >= 1d) return;
        var box = _holdFillRef.Current?.BoundingRect ?? default;
        props.Opacity = p > 0d ? 1f : 0f;
        props.ClipRect = new Rect(0f, 0f, (float)(box.Width * p), box.Height);
    }

    protected override Node Build()
    {
        _buildCount++;
        _holdProgress.OnUpdate ??= ApplyHoldFillOverride;
        _unmounted = false;
        var tokens = ArcThemeManager.Tokens;
        var state = _state.Sync(State, DefaultState, StateChanged);
        bool counting = _counting.Value && state == ConfirmMorphState.Confirming;
        int secondsLeft = _secondsLeft.Value;
        bool isUndoing = _isUndoing.Value;
        double holdRatio = Math.Clamp(_holdProgress.Peek(), 0d, 1d);
        bool hasUndo = UndoAction is not null || OnUndo is not null;
        bool isDanger = Tone == ConfirmMorphTone.Danger;

        string promptText = !string.IsNullOrEmpty(Prompt) ? Prompt : (Label + "?");

        Node face = state switch
        {
            ConfirmMorphState.Confirming => counting
                ? BuildCountdownFace(secondsLeft, isDanger)
                : BuildConfirmingFace(promptText, isDanger, holdRatio),
            ConfirmMorphState.Pending => BuildPendingFace(isUndoing ? UndoingLabel : PendingLabel),
            ConfirmMorphState.Done => BuildDoneFace(hasUndo, tokens),
            ConfirmMorphState.Error => BuildErrorFace(),
            _ => BuildIdleFace(isDanger),
        };

        string pillSurfaceClass = state switch
        {
            ConfirmMorphState.Confirming => "border-border-strong bg-surface-raised shadow-raised pl-4 pr-1.5",
            ConfirmMorphState.Pending => "border-border bg-surface-muted px-4",
            ConfirmMorphState.Done => "border-success/35 bg-success-subtle text-success pl-3.5 pr-1.5",
            ConfirmMorphState.Error => "border-danger/40 bg-danger-subtle text-danger pl-3.5 pr-1.5 animate-arc-limit-shake",
            _ => isDanger
                ? "border-border bg-surface text-danger hover:border-danger hover:bg-surface-muted px-0"
                : "border-border bg-surface text-foreground hover:bg-surface-muted hover:border-border-strong px-0",
        };

        var springShell = new ArcSpringWidth
        {
            ContentKey = $"{state}:{counting}:{hasUndo}",
            Spring = ArcSpring.Morph,
            ShrinkSpring = ArcSpring.Smooth,
            Children = [face],
        };

        var pill = ArcParts.Style(
            new Div
            {
                OnPointerEnter = _ => PauseTimeout(),
                OnPointerLeave = _ => ResumeTimeout(),
                OnKeyDown = HandleKeyDown,
                Children = [springShell],
            },
            "arc-confirm-morph",
            ArcParts.Cn(
                "inline-flex min-h-[var(--arc-control-md)] items-center justify-center rounded-pill border transition-colors",
                pillSurfaceClass,
                Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);

        pill.Attributes["data-state"] = state.ToString().ToLowerInvariant();
        pill.Attributes["data-mode"] = ConfirmMode.ToString().ToLowerInvariant();
        pill.Attributes["data-tone"] = isDanger ? "danger" : "neutral";
        if (counting) pill.Attributes["data-counting"] = "true";
        if (state == ConfirmMorphState.Confirming)
        {
            pill.Role = Role.Group;
            pill.Attributes["aria-label"] = promptText;
        }
        return pill;
    }

    private Node BuildIdleFace(bool isDanger)
    {
        var children = new NodeList();
        var icon = Icon ?? (isDanger ? ArcIcons.Trash2 : null);
        if (icon is not null)
        {
            children.Add(ArcParts.Glyph(icon, "size-4 shrink-0 pointer-events-none"));
        }
        children.Add(new UIText(Label));

        var btn = new UIButton
        {
            Disabled = Disabled,
            Class = "inline-flex min-h-[calc(var(--arc-control-md)-2px)] items-center justify-center gap-2 rounded-pill px-4 text-sm font-medium bg-transparent border-0 text-current cursor-pointer outline-none arc-press-97 focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (!e.DefaultPrevented && !Disabled) Ask();
            },
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-confirm-trigger";
        return btn;
    }

    private Node BuildConfirmingFace(string promptText, bool isDanger, double holdRatio)
    {
        var promptNode = new Span(promptText)
        {
            Key = "cm-prompt",
            Class = "text-sm font-medium text-foreground whitespace-nowrap mr-2 animate-arc-blur-swap",
        };

        var cancelBtn = new UIButton(CancelLabel)
        {
            Key = "cm-cancel",
            Class = "inline-flex h-8 items-center justify-center rounded-pill px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none arc-press-96 focus-visible:ring-2 focus-visible:ring-focus-ring animate-arc-blur-swap",
            Style = "animation-delay: 35ms;",
            OnClick = e =>
            {
                if (!e.DefaultPrevented) Cancel();
            },
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-confirm-cancel";

        string confirmToneClass = isDanger
            ? "bg-danger text-white hover:opacity-90"
            : "bg-foreground text-background hover:opacity-90";

        UIButton confirmBtn;
        if (ConfirmMode == ConfirmMorphMode.Hold)
        {
            var baseLabel = new Span(ConfirmLabel) { Class = "relative z-10 pointer-events-none" };
            var fillOverlay = new Span(ConfirmLabel)
            {
                Ref = _holdFillRef,
                Class = ArcParts.Cn(
                    "pointer-events-none absolute inset-0 z-20 flex items-center justify-center rounded-pill",
                    isDanger ? "bg-danger text-white" : "bg-foreground text-background"),
                BindVisual = _fillVisual ??= ApplyFillVisual,
            };
            fillOverlay.Attributes["aria-hidden"] = "true";

            confirmBtn = new UIButton
            {
                Key = "cm-confirm-hold",
                Class = ArcParts.Cn(
                    "relative inline-flex h-8 items-center justify-center overflow-hidden rounded-pill border px-3.5 text-xs font-medium cursor-pointer select-none outline-none arc-press-96 focus-visible:ring-2 focus-visible:ring-focus-ring animate-arc-blur-swap",
                    isDanger ? "border-danger/50 bg-danger-subtle text-danger" : "border-border-strong bg-surface text-foreground"),
                Style = "animation-delay: 70ms;",
                OnPointerDown = HandleHoldDown,
                OnPointerUp = _ => CancelHold(),
                OnPointerLeave = _ => CancelHold(),
                OnPointerCancel = _ => CancelHold(),
                Children = [baseLabel, fillOverlay],
            };
            confirmBtn.Attributes["aria-description"] = "Press and hold";
        }
        else
        {
            confirmBtn = new UIButton(ConfirmLabel)
            {
                Key = "cm-confirm",
                Class = ArcParts.Cn(
                    "inline-flex h-8 items-center justify-center rounded-pill px-3.5 text-xs font-medium cursor-pointer outline-none arc-press-96 focus-visible:ring-2 focus-visible:ring-focus-ring animate-arc-blur-swap",
                    confirmToneClass),
                Style = "animation-delay: 70ms;",
                OnClick = HandleConfirmClick,
            };
        }

        confirmBtn.Attributes["type"] = "button";
        confirmBtn.Attributes["data-slot"] = "arc-confirm-accept";

        return new Span
        {
            Class = "inline-flex items-center gap-1.5 whitespace-nowrap",
            Children = [promptNode, cancelBtn, confirmBtn],
        };
    }

    private Node BuildCountdownFace(int secondsLeft, bool isDanger)
    {
        var badge = new Span
        {
            Class = ArcParts.Cn(
                "inline-flex size-6 items-center justify-center rounded-pill text-xs font-semibold tabular-nums",
                isDanger ? "bg-danger text-white" : "bg-foreground text-background"),
            Children = [new ArcRollingDigits { Text = Math.Max(0, secondsLeft).ToString(CultureInfo.InvariantCulture) }],
        };

        var label = new Span(ConfirmLabel + " in")
        {
            Class = "text-sm font-medium text-foreground whitespace-nowrap",
        };

        var cancelBtn = new UIButton(CancelLabel)
        {
            Class = "ml-1 inline-flex h-8 items-center justify-center rounded-pill px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none arc-press-96",
            OnClick = e =>
            {
                if (!e.DefaultPrevented) Cancel();
            },
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-confirm-cancel";

        return new Span
        {
            Class = "inline-flex items-center gap-2 whitespace-nowrap animate-arc-blur-swap",
            Children = [label, badge, cancelBtn],
        };
    }

    private static Node BuildPendingFace(string label)
        => new Span
        {
            Key = "cm-pending",
            Class = "inline-flex items-center gap-2 text-sm font-medium text-secondary whitespace-nowrap animate-arc-blur-swap",
            Children =
            [
                ArcParts.Glyph(ArcIcons.LoaderCircle, "size-4 shrink-0 pointer-events-none animate-arc-spin"),
                new UIText(label),
            ],
        };

    private Node BuildDoneFace(bool hasUndo, ArcDesignTokens tokens)
    {
        var items = new NodeList
        {
            new ArcStrokeDraw
            {
                Key = "cm-check",
                PathData = CheckPathData,
                Size = 15f,
                StrokeWidth = 2.0f,
                StrokeColor = tokens.Success,
                Spring = ArcSpring.Snappy,
            },
            new Span(DoneLabel) { Class = "text-sm font-medium text-success whitespace-nowrap animate-arc-blur-swap" },
        };

        if (hasUndo)
        {
            var undoBtn = new UIButton(UndoLabel)
            {
                Key = "cm-undo",
                Class = "ml-1 inline-flex h-8 items-center justify-center rounded-pill border border-success/30 bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none arc-press-96 animate-arc-blur-swap",
                Style = "animation-delay: 35ms;",
                OnClick = e =>
                {
                    if (!e.DefaultPrevented) ExecuteUndo();
                },
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-confirm-undo";
            items.Add(undoBtn);
        }

        return new Span
        {
            Class = "inline-flex items-center gap-2 whitespace-nowrap pr-2",
            Children = items,
        };
    }

    private Node BuildErrorFace()
    {
        var retryBtn = new UIButton(RetryLabel)
        {
            Key = "cm-retry",
            Class = "ml-1 inline-flex h-8 items-center justify-center rounded-pill bg-danger px-3 text-xs font-medium text-white hover:opacity-90 cursor-pointer outline-none arc-press-96",
            OnClick = e =>
            {
                if (!e.DefaultPrevented) ExecuteConfirm();
            },
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-confirm-retry";

        var cancelBtn = new UIButton(CancelLabel)
        {
            Key = "cm-err-cancel",
            Class = "inline-flex h-8 items-center justify-center rounded-pill px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer outline-none",
            OnClick = e =>
            {
                if (!e.DefaultPrevented) Cancel();
            },
        };
        cancelBtn.Attributes["type"] = "button";

        return new Span
        {
            Class = "inline-flex items-center gap-1.5 whitespace-nowrap animate-arc-blur-swap",
            Children =
            [
                ArcParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger pointer-events-none"),
                new Span(ErrorLabel) { Class = "text-sm font-medium text-danger whitespace-nowrap" },
                retryBtn,
                cancelBtn,
            ],
        };
    }

    /// <summary>Opens the confirmation face programmatically.</summary>
    public void Ask()
    {
        if (Disabled || _state.Value != ConfirmMorphState.Idle) return;
        StopAllTimers();
        _generation++;
        _armedAt = Root?.Clock?.Now ?? TimeSpan.Zero;
        _counting.Value = false;
        _isUndoing.Value = false;
        _holdProgress.Jump(0);
        _state.Set(ConfirmMorphState.Confirming);
        StartTimeout(ConfirmTimeoutMs);
    }

    /// <summary>Cancels confirmation or result and returns to idle.</summary>
    public void Cancel()
    {
        StopAllTimers();
        _generation++;
        _isHolding = false;
        _holding.Value = false;
        _counting.Value = false;
        _isUndoing.Value = false;
        _holdProgress.Jump(0);
        if (_state.Value != ConfirmMorphState.Idle)
        {
            _state.Set(ConfirmMorphState.Idle);
            OnCancel?.Invoke();
        }
    }

    private bool IsArmed()
    {
        var clock = Root?.Clock;
        if (clock is null) return true;
        return (clock.Now - _armedAt).TotalMilliseconds >= ArmDelayMs;
    }

    private void HandleConfirmClick(PointerEvent e)
    {
        if (e.DefaultPrevented || !IsArmed()) return;

        if (ConfirmMode == ConfirmMorphMode.Countdown)
        {
            StartCountdown();
            return;
        }

        ExecuteConfirm();
    }

    private void HandleHoldDown(PointerEvent e)
    {
        if (e.DefaultPrevented || !IsArmed()) return;
        _timeoutTimer?.Dispose();
        _timeoutTimer = null;
        _holdTimer?.Dispose();
        _holdTimer = null;
        _holdProgress.Stop();

        int durationMs = Math.Max(150, HoldDurationMs);
        var clock = Root?.Clock;
        if (clock is null)
        {
            ExecuteConfirm();
            return;
        }

        double existing = Math.Clamp(_holdProgress.Peek(), 0d, 0.99d);
        _isHolding = true;
        _holding.Value = true;
        _holdStartedAt = clock.Now - TimeSpan.FromMilliseconds(existing * durationMs);
        _holdProgress.Jump(existing);
        ScheduleHoldStep(clock);
    }

    private void ScheduleHoldStep(UIClock clock) => _holdTimer = clock.ScheduleFrame(_holdTick ??= StepHold);

    private void StepHold()
    {
        _holdTimer = null;
        if (!_isHolding || _unmounted || Root?.Clock is not { } clock) return;
        double ratio = Math.Clamp((clock.Now - _holdStartedAt).TotalMilliseconds / Math.Max(150, HoldDurationMs), 0d, 1d);
        if (ratio >= 1d)
        {
            _isHolding = false;
            _holding.Value = false;
            _holdProgress.Jump(1d);
            ExecuteConfirm();
        }
        else
        {
            _holdProgress.Jump(ratio);
            ScheduleHoldStep(clock);
        }
    }

    private void CancelHold()
    {
        if (!_isHolding) return;
        _isHolding = false;
        _holding.Value = false;
        _holdTimer?.Dispose();
        _holdTimer = null;
        _holdProgress.AnimateTo(Root?.Clock, 0d, ArcSpring.Smooth);
        StartTimeout(ConfirmTimeoutMs);
    }

    private void StartCountdown()
    {
        _timeoutTimer?.Dispose();
        _timeoutTimer = null;
        int secs = Math.Max(1, CountdownSeconds);
        _secondsLeft.Value = secs;
        _counting.Value = true;

        var clock = Root?.Clock;
        if (clock is null)
        {
            ExecuteConfirm();
            return;
        }

        int gen = _generation;
        ScheduleCountdownTick(clock, secs, gen);
    }

    private void ScheduleCountdownTick(UIClock clock, int currentSec, int gen)
    {
        _countdownTimer?.Dispose();
        _countdownTimer = clock.Schedule(TimeSpan.FromSeconds(1), () =>
        {
            _countdownTimer = null;
            if (_unmounted || gen != _generation || !_counting.Peek()) return;
            int next = currentSec - 1;
            if (next <= 0)
            {
                _counting.Value = false;
                ExecuteConfirm();
            }
            else
            {
                _secondsLeft.Value = next;
                ScheduleCountdownTick(clock, next, gen);
            }
        });
    }

    private void ExecuteConfirm()
    {
        StopAllTimers();
        _counting.Value = false;
        _isUndoing.Value = false;
        int gen = ++_generation;

        if (ConfirmAction is { } asyncAction)
        {
            _state.Set(ConfirmMorphState.Pending);
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            _ = RunAsync(asyncAction, ConfirmMorphState.Done, ConfirmMorphState.Error, gen, dispatcher);
            return;
        }

#pragma warning disable CA1031
        try
        {
            OnConfirm?.Invoke();
            EnterResult(gen, ConfirmMorphState.Done);
        }
        catch (Exception)
        {
            EnterResult(gen, ConfirmMorphState.Error);
        }
#pragma warning restore CA1031
    }

    private void ExecuteUndo()
    {
        StopAllTimers();
        int gen = ++_generation;

        if (UndoAction is { } asyncUndo)
        {
            _isUndoing.Value = true;
            _state.Set(ConfirmMorphState.Pending);
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            _ = RunAsync(asyncUndo, ConfirmMorphState.Idle, ConfirmMorphState.Error, gen, dispatcher);
            return;
        }

#pragma warning disable CA1031
        try
        {
            OnUndo?.Invoke();
            _isUndoing.Value = false;
            _state.Set(ConfirmMorphState.Idle);
        }
        catch (Exception)
        {
            _isUndoing.Value = false;
            EnterResult(gen, ConfirmMorphState.Error);
        }
#pragma warning restore CA1031
    }

    private async Task RunAsync(Func<Task> work, ConfirmMorphState onSuccess, ConfirmMorphState onError, int gen, IDispatcher? dispatcher)
    {
        ConfirmMorphState outcome;
#pragma warning disable CA1031
        try
        {
            if (work() is { } task)
            {
                await task.ConfigureAwait(false);
            }
            outcome = onSuccess;
        }
        catch (Exception)
        {
            outcome = onError;
        }
#pragma warning restore CA1031

        void Complete()
        {
            if (_unmounted || gen != _generation) return;
            _isUndoing.Value = false;
            if (outcome == ConfirmMorphState.Idle)
            {
                _state.Set(ConfirmMorphState.Idle);
            }
            else
            {
                EnterResult(gen, outcome);
            }
        }

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(Complete);
        }
        else
        {
            Complete();
        }
    }

    private void EnterResult(int gen, ConfirmMorphState result)
    {
        if (_unmounted || gen != _generation) return;
        _state.Set(result);
        if (result == ConfirmMorphState.Done && ResultTimeoutMs > 0)
        {
            StartTimeout(ResultTimeoutMs);
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _state.Value != ConfirmMorphState.Idle && _state.Value != ConfirmMorphState.Pending)
        {
            e.PreventDefault();
            Cancel();
        }
        else if (e.Key == "Enter" && _counting.Peek())
        {
            e.PreventDefault();
            ExecuteConfirm();
        }
    }

    private void StartTimeout(int durationMs)
    {
        _timeoutTimer?.Dispose();
        _timeoutTimer = null;
        if (durationMs <= 0 || _state.IsControlled) return;
        _remainingTimeoutMs = durationMs;
        if (!_hovered)
        {
            ScheduleTimeout();
        }
    }

    private void ScheduleTimeout()
    {
        var clock = Root?.Clock;
        if (clock is null || _remainingTimeoutMs <= 0) return;
        int gen = _generation;
        _timeoutStartedAt = clock.Now;
        _timeoutTimer?.Dispose();
        _timeoutTimer = clock.Schedule(TimeSpan.FromMilliseconds(_remainingTimeoutMs), () =>
        {
            _timeoutTimer = null;
            _remainingTimeoutMs = 0;
            if (!_unmounted && gen == _generation && _state.Value is ConfirmMorphState.Confirming or ConfirmMorphState.Done)
            {
                _state.Set(ConfirmMorphState.Idle);
            }
        });
    }

    private void PauseTimeout()
    {
        _hovered = true;
        if (_timeoutTimer is not null && Root?.Clock is { } clock)
        {
            double elapsed = (clock.Now - _timeoutStartedAt).TotalMilliseconds;
            _remainingTimeoutMs = Math.Max(0, _remainingTimeoutMs - elapsed);
            _timeoutTimer.Dispose();
            _timeoutTimer = null;
        }
    }

    private void ResumeTimeout()
    {
        _hovered = false;
        if (_remainingTimeoutMs > 0 && _state.Value is ConfirmMorphState.Confirming or ConfirmMorphState.Done)
        {
            ScheduleTimeout();
        }
    }

    private void StopAllTimers()
    {
        _timeoutTimer?.Dispose();
        _timeoutTimer = null;
        _holdTimer?.Dispose();
        _holdTimer = null;
        _countdownTimer?.Dispose();
        _countdownTimer = null;
        _remainingTimeoutMs = 0;
    }
}
