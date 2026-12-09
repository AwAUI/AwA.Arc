using System;
using System.Globalization;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>Where a <see cref="SlideToConfirm"/> is in its slide and confirm cycle.</summary>
public enum SlideToConfirmState
{
    /// <summary>At rest, waiting for a slide (also while the thumb springs back after an early release).</summary>
    Idle,

    /// <summary>The thumb is held by the pointer or glides while Space or Enter is held.</summary>
    Dragging,

    /// <summary>The slide completed and the task returned by <see cref="SlideToConfirm.ConfirmAction"/> is running.</summary>
    Pending,

    /// <summary>The action succeeded: the check and <see cref="SlideToConfirm.ConfirmedLabel"/> show.</summary>
    Confirmed,

    /// <summary>The action failed: <see cref="SlideToConfirm.ErrorLabel"/> replaces the label until the next slide.</summary>
    Error,
}

/// <summary>
/// A slider you drag to the end to confirm an action, for payments, transfers and other deliberate steps. A liquid fill
/// follows the thumb with a lag and necks down when the thumb pulls ahead, while the track swells around the pressed
/// thumb. Letting go before <see cref="Threshold"/> springs the thumb back. Letting go past it confirms: the track
/// draws into the thumb, a spinner shows while <see cref="ConfirmAction"/> runs, and the arrow morphs into a check
/// with <see cref="ConfirmedLabel"/> beside it. Arrow, Page, Home and End keys move the thumb; holding Space or Enter
/// glides it to the end.
/// </summary>
public sealed partial class SlideToConfirm : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _trackRef = new();

    private SlideToConfirmState _state = SlideToConfirmState.Idle;
    private double _progress;
    private int _actionVersion;
    private IDisposable? _resetTimer;
    private int _paintVersion;
    private bool _prevDisabled;
    private bool _prevHintEnabled = true;
    private ArcMotionLevel _prevMotionLevel = ArcMotionLevel.Full;

    /// <summary>The instruction drawn in the track and used as the slider's accessible name.</summary>
    public string Label { get; set; } = "Slide to confirm";

    /// <summary>Shown beside the spinner while <see cref="ConfirmAction"/> runs.</summary>
    public string PendingLabel { get; set; } = "Processing";

    /// <summary>Shown beside the check once the action succeeds.</summary>
    public string ConfirmedLabel { get; set; } = "Confirmed";

    /// <summary>Replaces the label, in the danger color, after the action fails, until the next slide starts.</summary>
    public string ErrorLabel { get; set; } = "Didn't go through, slide to retry";

    /// <summary>The fraction of the track the thumb must pass before letting go confirms (0.5 to 1). Below it the thumb springs back.</summary>
    public double Threshold { get; set; } = 0.9;

    /// <summary>How long after success the control expands back to idle; null stays confirmed until <see cref="Reset"/>.</summary>
    public TimeSpan? ResetAfter { get; set; }

    /// <summary>Milliseconds version of <see cref="ResetAfter"/> for backwards compatibility (null or &lt;= 0 disables auto-reset unless <see cref="ResetAfter"/> is set).</summary>
    public int? ResetAfterMs { get; set; }

    /// <summary>Nudges the thumb every few seconds while idle and untouched, so people see that it moves. Only with full motion.</summary>
    public bool IsHintEnabled { get; set; } = true;

    /// <summary>Disables interaction and renders at 52% opacity.</summary>
    public bool Disabled { get; set; }

    /// <summary>Enables or disables interaction (Arc <c>IsEnabled</c> equivalent; combined with <see cref="Disabled"/>).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>The color of the liquid fill and of the success circle; null uses the theme's <c>ControlFill</c>.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional fixed track width in logical pixels (minimum 200 px; &gt;= 360 px uses the 64 px tall track).</summary>
    public double? Width { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>
    /// Async work to run once a slide completes. While its task runs the control shows the spinner and
    /// <see cref="PendingLabel"/>; completion shows the check, an exception shows <see cref="ErrorLabel"/>.
    /// </summary>
    public Func<Task>? ConfirmAction { get; set; }

    /// <summary>Synchronous validation callback (returns true for confirmed, false for error). Ignored if <see cref="ConfirmAction"/> is set.</summary>
    public Func<bool>? OnConfirm { get; set; }

    /// <summary>Raised once when a slide completes (or when <see cref="OnConfirm"/> succeeds).</summary>
    public Action? OnConfirmed { get; set; }

    /// <summary>Raised whenever <see cref="State"/> changes.</summary>
    public Action<SlideToConfirmState>? OnStateChanged { get; set; }

    /// <summary>Raised whenever <see cref="State"/> changes, with old state, new state, and any failure exception.</summary>
    public Action<SlideToConfirmState, SlideToConfirmState, Exception?>? OnStateTransition { get; set; }

    /// <summary>Invoked on mount with this instance so parent code can call <see cref="Confirm"/> or <see cref="Reset"/>.</summary>
    public Action<SlideToConfirm>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Where the control is in its slide and confirm cycle.</summary>
    public SlideToConfirmState State => _state;

    /// <summary>How far the thumb is along the track, from 0 (start) to 1 (end).</summary>
    public double Progress => _progress;

    /// <summary>The exception thrown by <see cref="ConfirmAction"/> when in <see cref="SlideToConfirmState.Error"/>; null otherwise.</summary>
    public Exception? LastError => _lastError;

    /// <summary>True when disabled via <see cref="Disabled"/> or <see cref="IsEnabled"/>.</summary>
    private bool IsEffectivelyDisabled => Disabled || !IsEnabled;

    /// <summary>True while the pending, confirmed or returning choreography owns the control.</summary>
    private bool IsBusy => _state is SlideToConfirmState.Pending or SlideToConfirmState.Confirmed || _returning;

    private double EffectiveThreshold => double.IsNaN(Threshold) ? 0.9 : Math.Clamp(Threshold, 0.5, 1.0);

    private TimeSpan? EffectiveResetAfter
        => ResetAfter ?? (ResetAfterMs is { } ms && ms > 0 ? TimeSpan.FromMilliseconds(ms) : null);

    /// <summary>The value read by assistive technology: the thumb's position in percent (whole numbers).</summary>
    internal double AutomationValue => Math.Round(Math.Clamp(_progress, 0, 1) * 100);

    /// <summary>The value text: "N percent" while idle, the pending or confirmed text otherwise.</summary>
    internal string AutomationValueText => _state switch
    {
        SlideToConfirmState.Pending => PendingLabel,
        SlideToConfirmState.Confirmed => ConfirmedLabel,
        _ => FormattableString.Invariant($"{AutomationValue:0} percent"),
    };

    /// <summary>
    /// Confirms from code as the End key does: the thumb glides to the end and the slide completes. Ignored while
    /// pending or confirmed, and while disabled.
    /// </summary>
    public void Confirm()
    {
        if (IsEffectivelyDisabled || IsBusy)
        {
            return;
        }
        BeginCommit();
    }

    /// <summary>
    /// Returns a confirmed (or failed) control to its idle state: the track expands back and the thumb returns.
    /// Ignored while the action is still running.
    /// </summary>
    public void Reset()
    {
        if (_state == SlideToConfirmState.Confirmed)
        {
            BeginReturn(failed: false);
        }
        else if (_state == SlideToConfirmState.Error)
        {
            _showError = false;
            SetState(SlideToConfirmState.Idle);
            InvalidateText();
        }
    }

    protected override void OnMount()
    {
        _prevDisabled = IsEffectivelyDisabled;
        _prevHintEnabled = IsHintEnabled;
        _prevMotionLevel = EffectiveMotionLevel;
        _hintFirst = true;
        UpdateVisuals();
        SyncElementAttributes();
        UpdateHintTimer();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopFrameLoop();
        StopHintTimer();
        _resetTimer?.Dispose();
        _resetTimer = null;
        _actionVersion++;
        CancelGesture();
        SnapAll();
    }

    private static double HeightFor(double width)
        => width >= SlideToConfirmMath.TallFromWidth ? SlideToConfirmMath.TallTrackHeight : SlideToConfirmMath.TrackHeight;

    private void SyncSize(double width, double height)
    {
        double w = Math.Max(200.0, width);
        double h = height > 0 ? height : HeightFor(w);
        if (Math.Abs(w - _w) > 0.01 || Math.Abs(h - _h) > 0.01)
        {
            double progress = _travel > 0 ? _pos / _travel : 0;
            double tail = _travel > 0 ? _tail / _travel : 0;
            _w = w;
            _h = h;
            _travel = Math.Max(0, _w - _h);
            // Keep the thumb at the same fraction of the track when the width changes.
            _pos = progress * _travel;
            _tail = tail * _travel;
            if (_mode == Mode.Spring && _committing)
            {
                _target = _travel;
            }
            UpdateVisuals();
            _textDirty = true;
        }
    }

    private void SetState(SlideToConfirmState next)
    {
        SlideToConfirmState old = _state;
        if (old == next)
        {
            return;
        }
        _state = next;
        SyncElementAttributes();
        OnStateChanged?.Invoke(next);
        OnStateTransition?.Invoke(old, next, next == SlideToConfirmState.Error ? _lastError : null);
    }

    private void SyncElementAttributes()
    {
        if (_trackRef.Current is not { } el)
        {
            return;
        }
        string stateToken = _state switch
        {
            SlideToConfirmState.Dragging => "dragging",
            SlideToConfirmState.Pending => "pending",
            SlideToConfirmState.Confirmed => "confirmed",
            SlideToConfirmState.Error => "error",
            _ => "idle",
        };
        el.SetAttributeOverride("data-state", stateToken);
        el.SetAttributeOverride("aria-label", Label);
        el.SetAttributeOverride("aria-valuenow", AutomationValue.ToString("0", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuetext", AutomationValueText);
        el.SetAttributeOverride("aria-disabled", IsEffectivelyDisabled || IsBusy ? "true" : "false");

        string cursor = IsEffectivelyDisabled || _state is SlideToConfirmState.Pending or SlideToConfirmState.Confirmed
            ? "default"
            : _state == SlideToConfirmState.Dragging
                ? "ew-resize"
                : "pointer";
        el.SetStyleOverride("cursor", cursor);
    }

    // --- the cycle ---

    private void BeginCommit()
    {
        CancelHint();
        _committing = true;
        _showError = false;
        _lastError = null;
        _doneClock = -1;
        _returnClock = -1;
        _spinnerAtEnd = 0;
        _pressTarget = 0;
        _glideKey = null;
        SetMode(Mode.Spring, _travel, SlideToConfirmMath.Commit);

        Func<Task>? asyncAction = ConfirmAction;
        Func<bool>? syncConfirm = OnConfirm;
        int version = ++_actionVersion;

        if (asyncAction is not null)
        {
            OnConfirmed?.Invoke();
            _statusText = PendingLabel;
            SetState(SlideToConfirmState.Pending);
            _ = RunActionAsync(asyncAction, version);
        }
        else if (syncConfirm is not null)
        {
            bool ok;
            try
            {
                ok = syncConfirm();
            }
            catch (Exception ex)
            {
                _lastError = ex;
                BeginReturn(failed: true);
                InvalidateText();
                Kick();
                return;
            }
            if (ok)
            {
                OnConfirmed?.Invoke();
                EnterDone(version);
            }
            else
            {
                _lastError = null;
                BeginReturn(failed: true);
            }
        }
        else
        {
            OnConfirmed?.Invoke();
            EnterDone(version);
        }

        InvalidateText();
        Kick();
    }

    private async Task RunActionAsync(Func<Task> action, int version)
    {
        Exception? failure = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        if (!IsMounted || version != _actionVersion || _state != SlideToConfirmState.Pending)
        {
            return;
        }
        if (failure is null)
        {
            EnterDone(version);
        }
        else
        {
            _lastError = failure;
            BeginReturn(failed: true);
        }
    }

    private void EnterDone(int version)
    {
        _statusText = ConfirmedLabel;
        _lastError = null;
        SetState(SlideToConfirmState.Confirmed);
        InvalidateText();
        if (EffectiveResetAfter is { } after && Root?.Clock is { } clock)
        {
            _resetTimer?.Dispose();
            TimeSpan delay = after < TimeSpan.Zero ? TimeSpan.Zero : after;
            _resetTimer = clock.Schedule(delay, () =>
            {
                _resetTimer = null;
                if (IsMounted && version == _actionVersion && _state == SlideToConfirmState.Confirmed)
                {
                    BeginReturn(failed: false);
                }
            });
        }
        Kick();
    }

    /// <summary>Expands the track back and returns the thumb: after a success (reset) or a failure (error).</summary>
    private void BeginReturn(bool failed)
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        _returning = true;
        _returnFailed = failed;
        _returnClock = 0;
        _spinnerAtEnd = _spinnerShown;
        _committing = false;
        _retreatTarget = 0;
        _awaitThumbReturn = true;
        if (failed)
        {
            _showError = true;
            SetState(SlideToConfirmState.Error);
        }
        else
        {
            _showError = false;
            SetState(SlideToConfirmState.Idle);
        }
        _actionVersion++;
        InvalidateText();
        Kick();
    }

    private void FinishReturn()
    {
        _returning = false;
        _returnClock = -1;
        _doneClock = -1;
        _spinnerAtEnd = 0;
        _spinnerShown = 0;
        _hintFirst = false;
        SyncElementAttributes();
        UpdateHintTimer();
    }

    protected override Node Build()
    {
        // Subscribe to theme & motion changes so Light/Dark, Accent preset, or MotionLevel updates repaint cleanly.
        _ = ArcThemeManager.Tokens;
        ArcMotionLevel motion = EffectiveMotionLevel;

        bool disabled = IsEffectivelyDisabled;
        if (IsMounted)
        {
            if (disabled && !_prevDisabled)
            {
                CancelGesture();
                StopHintTimer();
            }
            if (_prevDisabled != disabled || _prevHintEnabled != IsHintEnabled || _prevMotionLevel != motion)
            {
                _prevDisabled = disabled;
                _prevHintEnabled = IsHintEnabled;
                _prevMotionLevel = motion;
                UpdateHintTimer();
                if (motion == ArcMotionLevel.Off)
                {
                    StopFrameLoop();
                    SnapAll();
                }
            }
            _textDirty = true;
            _paintVersion++;
        }

        double? explicitWidth = Width is > 0 ? Math.Max(200.0, Width.Value) : null;
        float? fixedH = explicitWidth.HasValue ? (float)HeightFor(explicitWidth.Value) : null;

        var surface = new DrawingSurface(DrawSurface)
        {
            Ref = _surfaceRef,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Measure = ctx =>
            {
                float w;
                if (explicitWidth.HasValue)
                {
                    w = (float)explicitWidth.Value;
                }
                else
                {
                    float avail = ctx.AvailableWidth;
                    w = float.IsInfinity(avail) || avail <= 0f ? 350f : MathF.Max(200f, avail);
                }
                float h = (float)HeightFor(w);
                return new Size(w, h);
            },
            OnContentBoxChanged = (rect, _) =>
            {
                if (rect.Width > 0 && rect.Height > 0)
                {
                    SyncSize(rect.Width, rect.Height);
                }
            },
            Class = "block w-full pointer-events-none",
            Style = explicitWidth.HasValue
                ? FormattableString.Invariant($"width: {explicitWidth.Value:0.##}px; height: {fixedH!.Value:0.##}px;")
                : "width: 100%;",
        };

        string trackStyle = explicitWidth.HasValue
            ? FormattableString.Invariant($"width: {explicitWidth.Value:0.##}px; min-width: 200px; height: {fixedH!.Value:0.##}px; overflow: visible;")
            : "width: 100%; min-width: 200px; overflow: visible;";

        var track = new UIButton
        {
            Ref = _trackRef,
            Role = Role.Slider,
            Disabled = disabled,
            Class = "relative inline-flex items-center border-0 bg-transparent p-0 select-none touch-none outline-none cursor-pointer",
            Style = trackStyle,
            OnPointerEnter = OnPointerEnterTrack,
            OnPointerLeave = OnPointerLeaveTrack,
            OnFocus = OnFocusTrack,
            OnBlur = OnBlurTrack,
            OnPointerDown = OnPointerDownTrack,
            OnPointerMove = OnPointerMoveTrack,
            OnPointerUp = OnPointerUpTrack,
            OnPointerCancel = OnPointerCancelTrack,
            OnKeyDown = OnKeyDownTrack,
            OnKeyUp = OnKeyUpTrack,
            Children = [surface],
        };

        track.Attributes["type"] = "button";
        track.Attributes["aria-label"] = Label;
        track.Attributes["aria-valuemin"] = "0";
        track.Attributes["aria-valuemax"] = "100";
        track.Attributes["aria-valuenow"] = AutomationValue.ToString("0", CultureInfo.InvariantCulture);
        track.Attributes["aria-valuetext"] = AutomationValueText;
        track.Attributes["aria-disabled"] = disabled || IsBusy ? "true" : "false";
        track.Attributes["data-state"] = _state switch
        {
            SlideToConfirmState.Dragging => "dragging",
            SlideToConfirmState.Pending => "pending",
            SlideToConfirmState.Confirmed => "confirmed",
            SlideToConfirmState.Error => "error",
            _ => "idle",
        };

        return ArcSpecialParts.Style(track, "arc-slide-to-confirm", null, Class, Rest);
    }
}
