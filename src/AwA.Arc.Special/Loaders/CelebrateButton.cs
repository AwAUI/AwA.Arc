using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Lifecycle state of <see cref="CelebrateButton"/>.</summary>
public enum CelebrateButtonStatus
{
    /// <summary>At rest, showing the button's content. A press runs the action.</summary>
    Idle,

    /// <summary>The task returned by <see cref="CelebrateButton.Action"/> is running: a spinner and <see cref="CelebrateButton.PendingLabel"/> show and presses are ignored.</summary>
    Pending,

    /// <summary>The action succeeded: confetti bursts from the button's edges and the check with <see cref="CelebrateButton.SuccessLabel"/> shows. Presses are ignored.</summary>
    Success,

    /// <summary>The action failed: <see cref="CelebrateButton.ErrorLabel"/> shows without a burst. A press runs the action again.</summary>
    Error,
}

/// <summary>Arguments describing a <see cref="CelebrateButton"/> status transition.</summary>
public sealed class CelebrateButtonStatusChangedEventArgs : EventArgs
{
    public CelebrateButtonStatusChangedEventArgs(
        CelebrateButtonStatus oldStatus,
        CelebrateButtonStatus newStatus,
        Exception? error = null)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Error = error;
    }

    /// <summary>The status before the change.</summary>
    public CelebrateButtonStatus OldStatus { get; }

    /// <summary>The status after the change.</summary>
    public CelebrateButtonStatus NewStatus { get; }

    /// <summary>The exception thrown by <see cref="CelebrateButton.Action"/> when transitioning to <see cref="CelebrateButtonStatus.Error"/>; null otherwise.</summary>
    public Exception? Error { get; }
}

/// <summary>
/// Celebratory milestone action button achieving 1:1 fidelity with official Arc <c>CelebrateButton</c>:
/// a 40 px accent capsule with 20 px side padding and a 13 px medium label; pressing scales to 0.96 over 100 ms ease-out
/// and runs <see cref="Action"/> while showing a 14 px spinning ring and <see cref="PendingLabel"/>; on success, 44
/// multi-shape confetti pieces (ribbons, squares, circles, triangles) launch from the capsule outline with ballistic
/// gravity, air drag, sideways flutter, and 3D cosine tumble on an overflowing <see cref="DrawingSurface"/>
/// (<c>ClipToBounds = false</c>), the capsule kicks to 1.07× and settles back, the label morphs with a 2 px blur and
/// 4 px vertical drift into a 16 px check + <see cref="SuccessLabel"/> while the capsule width springs to fit, and after
/// <see cref="ResetAfter"/> (2.4 s) the button returns to rest.
/// </summary>
public sealed partial class CelebrateButton : Component
{
    private const double MaxFrameStep = 1.0 / 20.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private struct LabelChannel
    {
        public double Presence;
        public double PresenceStart;
        public double PresenceTarget;
        public double PresenceElapsed;
        public double PresenceDuration;
        public bool PresenceTweening;

        public double Drift;
        public double DriftVel;
        public double DriftStart;
        public double DriftTarget;
        public double DriftElapsed;
        public double DriftDuration;
        public bool DriftSpringing;
        public bool DriftTweening;

        public bool Visible;
        public bool BlurEnabled;
    }

    private readonly Ref<Element> _popRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _labelsRef = new();
    private readonly Ref<Element> _confettiRef = new();
    private readonly Ref<Element> _spinnerRef = new();
    private readonly Ref<Element>[] _viewRefs = [new(), new(), new(), new()];
    private readonly State<CelebrateButtonStatus> _status = new(CelebrateButtonStatus.Idle);

    private readonly ConfettiPiece[] _pieces = new ConfettiPiece[CelebrateConfettiMath.MaxLive];
    private readonly Color[] _defaultPalette = new Color[5];
    private readonly LabelChannel[] _labelStates = new LabelChannel[4];

    private Color[] _activePalette = [];
    private int _live;
    private Random _random = new();
    private bool _seedApplied;
    private int? _lastSeed;

    private IDisposable? _frameTimer;
    private IDisposable? _resetTimer;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    private bool _hasMounted;
    private CelebrateButtonStatus _activeStatus = CelebrateButtonStatus.Idle;
    private CelebrateButtonStatus _initialSizerStatus = CelebrateButtonStatus.Idle;
    private int _version;
    private bool _finishing;
    private Exception? _lastError;
    private string? _announcement;

    private bool _hasLastBurst;
    private TimeSpan _lastBurstAt;

    private double _kickClock = double.NaN;
    private double _kickScale = 1.0;

    private double _pressScale = 1.0;
    private double _pressStart = 1.0;
    private double _pressTarget = 1.0;
    private double _pressElapsed;
    private bool _pressAnimating;

    private double _shownWidth = double.NaN;
    private double _targetWidth = double.NaN;
    private double _widthVel;
    private bool _widthAnimating;
    private bool _widthOverrideActive;

    private double _spinnerAngle;
    private double _spinnerPulse;
    private double _spinnerOpacity = 1.0;

    /// <summary>Resting button label text when <see cref="Content"/> is not supplied.</summary>
    public string Label { get; set; } = "Ship release";

    /// <summary>Optional custom resting content node; falls back to <see cref="Label"/>.</summary>
    public Node? Content { get; set; }

    /// <summary>Shown beside the spinner while <see cref="Action"/> runs. Null (default) repeats <see cref="Label"/>.</summary>
    public string? PendingLabel { get; set; }

    /// <summary>Shown beside the check after a success, and announced politely.</summary>
    public string SuccessLabel { get; set; } = "Done";

    /// <summary>Shown after a failure, and announced politely. A press then retries <see cref="Action"/>.</summary>
    public string ErrorLabel { get; set; } = "Try again";

    /// <summary>
    /// The asynchronous work a press runs. While running, <see cref="CelebrateButtonStatus.Pending"/> shows; on completion,
    /// <see cref="CelebrateButtonStatus.Success"/> bursts confetti; on exception, <see cref="CelebrateButtonStatus.Error"/>
    /// shows without confetti. When null, a press transitions straight to success.
    /// </summary>
    public Func<Task>? Action { get; set; }

    /// <summary>Optional externally controlled status. Moving it to <see cref="CelebrateButtonStatus.Success"/> plays a burst.</summary>
    public CelebrateButtonStatus? Status { get; set; }

    /// <summary>Pieces per burst (default 44; clamped to 0..180).</summary>
    public int ParticleCount { get; set; } = CelebrateConfettiMath.DefaultCount;

    /// <summary>Optional reset delay override. Zero or less stays in Success/Error until <see cref="Reset"/> is called.</summary>
    public TimeSpan? ResetAfter { get; set; }

    /// <summary>How long the success or error state stays before returning to rest in milliseconds (default 2400). Zero or less stays.</summary>
    public int ResetAfterMs { get; set; } = 2400;

    /// <summary>Shortest time between two confetti bursts (default 1.2 s).</summary>
    public TimeSpan Cooldown { get; set; } = TimeSpan.FromMilliseconds(1200);

    /// <summary>Optional custom confetti colors (picked evenly). Null uses the theme's weighted five-tone palette.</summary>
    public IReadOnlyList<Color>? ConfettiColors { get; set; }

    /// <summary>Disables interaction and dims the capsule to 0.52 opacity.</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to theme <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional PRNG seed for deterministic confetti emission.</summary>
    public int? Seed { get; set; }

    /// <summary>Invoked first on every accepted press (before <see cref="Action"/> runs).</summary>
    public Action? OnTrigger { get; set; }

    /// <summary>Invoked on every status change with the new status.</summary>
    public Action<CelebrateButtonStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked on every status change with old status, new status, and any failure exception.</summary>
    public Action<CelebrateButtonStatusChangedEventArgs>? OnStatusChange { get; set; }

    /// <summary>Optional callback invoked once mounted with this instance so callers can call <see cref="Celebrate"/> or <see cref="Reset"/>.</summary>
    public Action<CelebrateButton>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective status of the button.</summary>
    public CelebrateButtonStatus CurrentStatus => Status ?? _status.Peek();

    internal int LiveConfettiCount => _live;

    internal ReadOnlySpan<ConfettiPiece> LiveConfetti => _pieces.AsSpan(0, _live);

    internal double KickScale => _kickScale;

    internal double PressScaleValue => _pressScale;

    internal double ShownLabelWidth => _shownWidth;

    internal double LabelOpacity(CelebrateButtonStatus status) => _labelStates[(int)status].Presence;

    internal double LabelDrift(CelebrateButtonStatus status) => _labelStates[(int)status].Drift;

    internal bool LabelVisible(CelebrateButtonStatus status) => _labelStates[(int)status].Visible;

    internal bool IsAnimationLoopActive => _frameTimer is not null;

    internal bool IsResetPending => _resetTimer is not null;

    internal string? LastAnnouncement => _announcement;

    internal double SpinnerAngle => _spinnerAngle;

    internal double SpinnerOpacity => _spinnerOpacity;

    internal Random ConfettiRandom
    {
        get => _random;
        set => _random = value ?? throw new ArgumentNullException(nameof(value));
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private TimeSpan EffectiveResetAfter => ResetAfter ?? TimeSpan.FromMilliseconds(ResetAfterMs);

    private string EffectivePendingLabel => PendingLabel ?? Label ?? string.Empty;

    private bool IsBusy => CurrentStatus is CelebrateButtonStatus.Pending or CelebrateButtonStatus.Success;

    private string CurrentAccessibleLabel => CurrentStatus switch
    {
        CelebrateButtonStatus.Pending => EffectivePendingLabel,
        CelebrateButtonStatus.Success => SuccessLabel,
        CelebrateButtonStatus.Error => ErrorLabel,
        _ => Label,
    };

    /// <summary>
    /// Plays a confetti burst and button kick now without changing <see cref="CurrentStatus"/>.
    /// Respects <see cref="Cooldown"/>, <see cref="ParticleCount"/>, and <see cref="ArcMotionLevel.Full"/>.
    /// </summary>
    public void Celebrate()
    {
        int count = Math.Clamp(ParticleCount, 0, CelebrateConfettiMath.MaxLive);
        if (!IsMounted || count <= 0 || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        TimeSpan now = Now();
        if (_hasLastBurst && (now - _lastBurstAt) < Cooldown)
        {
            return;
        }
        _hasLastBurst = true;
        _lastBurstAt = now;

        SyncSeedIfNeeded();

        var bodyRect = _bodyRef.Current?.GetBoundingClientRect() ?? default;
        double width = bodyRect.IsFinite && bodyRect.Width > 1f ? bodyRect.Width : 125.0;
        double height = bodyRect.IsFinite && bodyRect.Height > 1f ? bodyRect.Height : CelebrateConfettiMath.ButtonHeight;

        bool weighted;
        IReadOnlyList<Color> paletteSource;
        if (ConfettiColors is { Count: > 0 } custom)
        {
            weighted = false;
            paletteSource = custom;
        }
        else
        {
            weighted = true;
            CelebrateConfettiMath.ResolveDefaultPalette(ArcThemeManager.PeekTokens(), _defaultPalette);
            paletteSource = _defaultPalette;
        }

        SetPalette(paletteSource);
        if (_activePalette.Length == 0)
        {
            return;
        }

        _live = CelebrateConfettiMath.Emit(
            _pieces,
            _live,
            count,
            width,
            height,
            _activePalette.Length,
            weighted,
            _random);

        // Kick leaves 12 ms after the status flips, with the first pieces.
        _kickClock = -CelebrateConfettiMath.KickDelaySeconds;
        _kickScale = 1.0;
        ApplyKickStyle();

        (_confettiRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        EnsureFrameLoop();
    }

    /// <summary>Returns a succeeded or failed button to <see cref="CelebrateButtonStatus.Idle"/>. Ignored while pending.</summary>
    public void Reset()
    {
        var cur = CurrentStatus;
        if (cur is not (CelebrateButtonStatus.Success or CelebrateButtonStatus.Error))
        {
            return;
        }

        CancelResetTimer();
        if (Status.HasValue)
        {
            OnStatusChanged?.Invoke(CelebrateButtonStatus.Idle);
            OnStatusChange?.Invoke(new CelebrateButtonStatusChangedEventArgs(cur, CelebrateButtonStatus.Idle, null));
            return;
        }

        TransitionInternal(CelebrateButtonStatus.Idle, error: null);
    }

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        if (CurrentStatus == CelebrateButtonStatus.Pending && EffectiveMotionLevel != ArcMotionLevel.Off)
        {
            EnsureFrameLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopFrameLoop();
        CancelResetTimer();
        _live = 0;
        _kickClock = double.NaN;
        _kickScale = 1.0;
        _pressScale = 1.0;
        _pressAnimating = false;
        _widthAnimating = false;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var effectiveStatus = Status ?? _status.Value;

        SyncSeedIfNeeded();

        if (!_hasMounted)
        {
            _hasMounted = true;
            _activeStatus = effectiveStatus;
            _initialSizerStatus = effectiveStatus;
            InitializeLabelChannels(effectiveStatus);
        }
        else if (effectiveStatus != _activeStatus)
        {
            var oldStatus = _activeStatus;
            if (oldStatus == CelebrateButtonStatus.Pending && !_finishing)
            {
                _version++;
            }
            var error = effectiveStatus == CelebrateButtonStatus.Error ? _lastError : null;
            if (effectiveStatus != CelebrateButtonStatus.Error)
            {
                _lastError = null;
            }
            _activeStatus = effectiveStatus;
            HandleStatusEntered(oldStatus, effectiveStatus, error, animate: true);
        }

        // Track text changes so capsule width updates if labels are edited dynamically.
        string textKey = $"{Label}\0{PendingLabel}\0{SuccessLabel}\0{ErrorLabel}";
        UseEffect(() =>
        {
            RefreshActiveWidthAfterLayout();
            return null;
        }, textKey);

        string cursorClass = Disabled
            ? "cursor-default"
            : effectiveStatus switch
            {
                CelebrateButtonStatus.Pending => "cursor-progress",
                CelebrateButtonStatus.Success => "cursor-default",
                _ => "cursor-pointer",
            };

        string statusAttr = effectiveStatus switch
        {
            CelebrateButtonStatus.Pending => "pending",
            CelebrateButtonStatus.Success => "success",
            CelebrateButtonStatus.Error => "error",
            _ => "idle",
        };

        string bgHex = ArcSpecialParts.CssColor(tokens.Accent);
        string fgHex = ArcSpecialParts.CssColor(tokens.AccentForeground);
        string radiusCss = tokens.RadiusPill.ToString("0.##", CultureInfo.InvariantCulture) + "px";

        // Build the 4 stacked label views (exact TKCode.Arc CelebrateButtonLabels views).
        Node idleContent = Content ?? new UIText(Label);
        var spinnerSurface = new DrawingSurface(ctx =>
            CelebrateConfettiPainter.DrawSpinner(
                ctx.DrawingContext,
                ctx.ContentBox,
                ArcThemeManager.PeekTokens().AccentForeground,
                _spinnerAngle,
                _spinnerOpacity))
        {
            Ref = _spinnerRef,
            Width = (float)CelebrateConfettiMath.SpinnerSize,
            Height = (float)CelebrateConfettiMath.SpinnerSize,
            Style = "width:14px;height:14px;flex-shrink:0;pointer-events:none;",
        };

        var checkGlyph = ArcSpecialParts.Glyph(ArcIcons.Check, "shrink-0 pointer-events-none");
        checkGlyph.Style = "width:16px;height:16px;";

        var idleView = BuildLabelView(0, "arc-celebrate-button-label-idle", [idleContent]);
        var pendingView = BuildLabelView(1, "arc-celebrate-button-label-pending", [spinnerSurface, new UIText(EffectivePendingLabel)]);
        var successView = BuildLabelView(2, "arc-celebrate-button-label-success", [checkGlyph, new UIText(SuccessLabel)]);
        var errorView = BuildLabelView(3, "arc-celebrate-button-label-error", [new UIText(ErrorLabel)]);

        // Hidden initial-status sizer guarantees exact intrinsic pixel width on frame 0 before any override runs.
        var initialSizer = BuildInitialSizer(_initialSizerStatus, idleContent);

        var labelsHost = new Div
        {
            Ref = _labelsRef,
            Class = "relative inline-flex items-center justify-center pointer-events-none",
            Style = "height:40px;min-width:0;",
            Children = [initialSizer, idleView, pendingView, successView, errorView],
        };
        labelsHost.Attributes["data-slot"] = "arc-celebrate-button-labels";

        string bodyStyle = FormattableString.Invariant(
            $"height:40px;padding:0 20px;border-radius:{radiusCss};background-color:{bgHex};color:{fgHex};font-size:13px;font-weight:500;letter-spacing:-0.13px;line-height:1;overflow:hidden;transform-origin:center;{(Disabled ? "opacity:0.52;" : "")}");

        var bodyButton = new UIButton
        {
            Ref = _bodyRef,
            Disabled = Disabled,
            AriaLabel = ResolveAriaLabel(),
            Style = bodyStyle,
            Class = ArcSpecialParts.Cn(
                "relative inline-flex items-center justify-center border-0 select-none outline-none whitespace-nowrap focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
                cursorClass),
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerRelease,
            OnPointerLeave = HandlePointerRelease,
            OnPointerCancel = HandlePointerRelease,
            OnClick = _ => HandleClick(),
            Children = [labelsHost],
        };
        bodyButton.Attributes["type"] = "button";
        bodyButton.Attributes["data-slot"] = "arc-celebrate-button-trigger";
        bodyButton.Attributes["data-status"] = statusAttr;
        if (Disabled || effectiveStatus == CelebrateButtonStatus.Pending)
        {
            bodyButton.Attributes["aria-disabled"] = "true";
        }

        var popPanel = new Div
        {
            Ref = _popRef,
            Class = "relative inline-flex items-center justify-center",
            Style = "transform-origin:center;",
            Children = [bodyButton],
        };
        popPanel.Attributes["data-slot"] = "arc-celebrate-button-pop";

        var confettiSurface = new DrawingSurface(ctx =>
            CelebrateConfettiPainter.DrawConfetti(
                ctx.DrawingContext,
                ctx.ContentBox,
                _pieces.AsSpan(0, _live),
                _activePalette,
                CelebrateConfettiMath.ReachSide,
                CelebrateConfettiMath.ReachTop,
                CelebrateConfettiMath.ReachBottom))
        {
            Ref = _confettiRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 z-10",
            Style = "pointer-events:none;",
        };
        confettiSurface.Attributes["aria-hidden"] = "true";
        confettiSurface.Attributes["data-slot"] = "arc-celebrate-button-confetti";

        var announcer = new Div
        {
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap;pointer-events:none;",
            Children = _announcement is { Length: > 0 } msg ? [new UIText(msg)] : [],
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-celebrate-button-announcer";
        announcer.Attributes["data-announcement"] = _announcement ?? string.Empty;

        var root = new Div
        {
            Children = [popPanel, confettiSurface, announcer],
        };
        root.Attributes["data-status"] = statusAttr;

        return ArcSpecialParts.Style(
            root,
            "arc-celebrate-button",
            "relative inline-flex items-center justify-center",
            Class,
            Rest);
    }

    private string ResolveAriaLabel()
    {
        if (Rest is not null && Rest.TryGetValue("aria-label", out var custom) && custom is string s && !string.IsNullOrEmpty(s))
        {
            return s;
        }
        return CurrentAccessibleLabel;
    }

    private Div BuildLabelView(int index, string slot, NodeList children)
    {
        ref readonly var ch = ref _labelStates[index];
        string vis = ch.Visible ? "visible" : "hidden";
        string transform = Math.Abs(ch.Drift) > 0.01
            ? FormattableString.Invariant($"translate(-50%,-50%) translateY({ch.Drift:0.##}px)")
            : "translate(-50%,-50%)";

        // Keep transient filter:blur(...) strictly in SetStyleOverride so clearing the override never reveals a stale inline blur.
        var view = new Div
        {
            Ref = _viewRefs[index],
            Class = "inline-flex items-center justify-center whitespace-nowrap pointer-events-none",
            Style = FormattableString.Invariant(
                $"position:absolute;left:50%;top:50%;gap:8px;opacity:{Math.Clamp(ch.Presence, 0.0, 1.0):0.###};visibility:{vis};transform:{transform};"),
            Children = children,
        };
        view.Attributes["data-slot"] = slot;
        return view;
    }

    private Div BuildInitialSizer(CelebrateButtonStatus initial, Node idleContent)
    {
        NodeList sizerChildren = initial switch
        {
            CelebrateButtonStatus.Pending =>
            [
                new Div { Style = "width:14px;height:14px;flex-shrink:0;" },
                new UIText(EffectivePendingLabel),
            ],
            CelebrateButtonStatus.Success =>
            [
                new Div { Style = "width:16px;height:16px;flex-shrink:0;" },
                new UIText(SuccessLabel),
            ],
            CelebrateButtonStatus.Error => [new UIText(ErrorLabel)],
            _ => [Content is null ? new UIText(Label) : idleContent],
        };

        var sizer = new Div
        {
            Class = "inline-flex items-center justify-center whitespace-nowrap pointer-events-none",
            Style = "visibility:hidden;gap:8px;",
            Children = sizerChildren,
        };
        sizer.Attributes["aria-hidden"] = "true";
        return sizer;
    }

    private void InitializeLabelChannels(CelebrateButtonStatus initial)
    {
        for (int i = 0; i < _labelStates.Length; i++)
        {
            bool active = i == (int)initial;
            _labelStates[i] = new LabelChannel
            {
                Presence = active ? 1.0 : 0.0,
                PresenceTarget = active ? 1.0 : 0.0,
                Drift = 0.0,
                Visible = active,
                BlurEnabled = false,
            };
        }
    }

    private void SyncSeedIfNeeded()
    {
        if (!_seedApplied || _lastSeed != Seed)
        {
            _seedApplied = true;
            _lastSeed = Seed;
            if (Seed.HasValue)
            {
                _random = new Random(Seed.Value);
            }
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (Disabled || IsBusy || (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left))
        {
            return;
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        StartPressScale(CelebrateConfettiMath.PressScale);
    }

    private void HandlePointerRelease(PointerEvent _)
    {
        if (_pressTarget < 1.0 || Math.Abs(_pressScale - 1.0) > 0.001)
        {
            StartPressScale(1.0);
        }
    }

    private void StartPressScale(double target)
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _pressScale = 1.0;
            _pressTarget = 1.0;
            _pressAnimating = false;
            ApplyPressStyle();
            return;
        }

        _pressStart = _pressScale;
        _pressTarget = target;
        _pressElapsed = 0.0;
        _pressAnimating = Math.Abs(_pressStart - _pressTarget) > 0.0005;
        if (_pressAnimating)
        {
            EnsureFrameLoop();
        }
        else
        {
            _pressScale = target;
            ApplyPressStyle();
        }
    }

    private void HandleClick()
    {
        if (Disabled || IsBusy)
        {
            return;
        }

        // Release press scale smoothly if still depressed.
        if (_pressTarget < 1.0 || Math.Abs(_pressScale - 1.0) > 0.001)
        {
            StartPressScale(1.0);
        }

        OnTrigger?.Invoke();

        if (Status.HasValue)
        {
            return;
        }

        RunAction();
    }

    private void RunAction()
    {
        int version = ++_version;
        _lastError = null;
        var action = Action;
        if (action is null)
        {
            TransitionInternal(CelebrateButtonStatus.Success, error: null);
            return;
        }

        TransitionInternal(CelebrateButtonStatus.Pending, error: null);
        Task task;
        try
        {
            task = action() ?? Task.CompletedTask;
        }
        catch (Exception ex)
        {
            FinishAction(version, ex);
            return;
        }

        if (task.IsCompleted)
        {
            FinishAction(version, ExtractTaskException(task));
            return;
        }

        bool manualClock = Root?.Clock is ManualUIClock;
        _ = task.ContinueWith(
            t =>
            {
                var failure = ExtractTaskException(t);
                if (manualClock)
                {
                    FinishAction(version, failure);
                }
                else
                {
                    var clock = Root?.Clock;
                    if (clock is not null)
                    {
                        clock.Schedule(TimeSpan.Zero, () => FinishAction(version, failure));
                    }
                    else
                    {
                        FinishAction(version, failure);
                    }
                }
            },
            TaskContinuationOptions.ExecuteSynchronously);
    }

    private static Exception? ExtractTaskException(Task task)
    {
        if (task.IsFaulted)
        {
            return task.Exception?.InnerExceptions.Count == 1
                ? task.Exception.InnerExceptions[0]
                : task.Exception;
        }
        if (task.IsCanceled)
        {
            return new TaskCanceledException(task);
        }
        return null;
    }

    private void FinishAction(int version, Exception? failure)
    {
        if (!IsMounted || version != _version || CurrentStatus != CelebrateButtonStatus.Pending)
        {
            return;
        }

        _lastError = failure;
        _finishing = true;
        try
        {
            TransitionInternal(
                failure is null ? CelebrateButtonStatus.Success : CelebrateButtonStatus.Error,
                failure);
        }
        finally
        {
            _finishing = false;
        }
    }

    private void TransitionInternal(CelebrateButtonStatus next, Exception? error)
    {
        var old = _status.Peek();
        if (old == next)
        {
            return;
        }

        _activeStatus = next;
        _status.Value = next;
        HandleStatusEntered(old, next, error, animate: true);
    }

    private void HandleStatusEntered(
        CelebrateButtonStatus oldStatus,
        CelebrateButtonStatus nextStatus,
        Exception? error,
        bool animate)
    {
        CancelResetTimer();
        StartLabelSwap(oldStatus, nextStatus, animate);

        switch (nextStatus)
        {
            case CelebrateButtonStatus.Success:
                _announcement = SuccessLabel;
                Celebrate();
                StartResetTimer(nextStatus);
                break;

            case CelebrateButtonStatus.Error:
                _announcement = ErrorLabel;
                StartResetTimer(nextStatus);
                break;

            case CelebrateButtonStatus.Idle:
                _announcement = null;
                break;

            case CelebrateButtonStatus.Pending:
                if (EffectiveMotionLevel != ArcMotionLevel.Off)
                {
                    EnsureFrameLoop();
                }
                break;
        }

        OnStatusChanged?.Invoke(nextStatus);
        OnStatusChange?.Invoke(new CelebrateButtonStatusChangedEventArgs(oldStatus, nextStatus, error));
    }

    private void StartLabelSwap(CelebrateButtonStatus oldStatus, CelebrateButtonStatus nextStatus, bool animate)
    {
        var level = animate ? EffectiveMotionLevel : ArcMotionLevel.Off;
        bool full = level == ArcMotionLevel.Full;
        int nextIdx = (int)nextStatus;

        if (level == ArcMotionLevel.Off)
        {
            for (int i = 0; i < _labelStates.Length; i++)
            {
                bool active = i == nextIdx;
                _labelStates[i] = new LabelChannel
                {
                    Presence = active ? 1.0 : 0.0,
                    PresenceTarget = active ? 1.0 : 0.0,
                    Drift = 0.0,
                    Visible = active,
                    BlurEnabled = false,
                };
            }

            double snappedW = MeasureViewWidth(nextIdx);
            if (snappedW > 0.5)
            {
                _shownWidth = snappedW;
                _targetWidth = snappedW;
                _widthVel = 0.0;
                _widthAnimating = false;
                _widthOverrideActive = true;
                ApplyWidthStyle();
            }

            ApplyAllLabelStyles();
            return;
        }

        // Incoming view: from +4 px below for Success (rises in), or -4 px above for Idle/Pending/Error (drops in).
        ref var incoming = ref _labelStates[nextIdx];
        incoming.Visible = true;
        if (full && incoming.Presence <= 0.001)
        {
            incoming.Drift = nextStatus == CelebrateButtonStatus.Success
                ? CelebrateConfettiMath.Drift
                : -CelebrateConfettiMath.Drift;
            incoming.DriftVel = 0.0;
        }

        incoming.PresenceStart = incoming.Presence;
        incoming.PresenceTarget = 1.0;
        incoming.PresenceElapsed = 0.0;
        incoming.PresenceDuration = full
            ? CelebrateConfettiMath.LabelEnterSeconds
            : CelebrateConfettiMath.LabelReducedFadeSeconds;
        incoming.PresenceTweening = true;

        if (full)
        {
            incoming.DriftTarget = 0.0;
            incoming.DriftSpringing = true;
            incoming.DriftTweening = false;
            incoming.BlurEnabled = true;
        }
        else
        {
            incoming.Drift = 0.0;
            incoming.DriftVel = 0.0;
            incoming.DriftSpringing = false;
            incoming.DriftTweening = false;
            incoming.BlurEnabled = false;
        }

        // Outgoing views: fade, blur, and drift away (up -4 px when returning to Idle, down +4 px otherwise).
        double exitDriftTarget = nextStatus == CelebrateButtonStatus.Idle
            ? -CelebrateConfettiMath.Drift
            : CelebrateConfettiMath.Drift;

        for (int i = 0; i < _labelStates.Length; i++)
        {
            if (i == nextIdx || !_labelStates[i].Visible)
            {
                continue;
            }

            ref var outgoing = ref _labelStates[i];
            outgoing.PresenceStart = outgoing.Presence;
            outgoing.PresenceTarget = 0.0;
            outgoing.PresenceElapsed = 0.0;
            outgoing.PresenceDuration = full
                ? CelebrateConfettiMath.LabelExitSeconds
                : CelebrateConfettiMath.LabelReducedFadeSeconds;
            outgoing.PresenceTweening = true;

            if (full)
            {
                outgoing.DriftStart = outgoing.Drift;
                outgoing.DriftTarget = exitDriftTarget;
                outgoing.DriftElapsed = 0.0;
                outgoing.DriftDuration = CelebrateConfettiMath.LabelExitSeconds;
                outgoing.DriftSpringing = false;
                outgoing.DriftTweening = true;
                outgoing.BlurEnabled = true;
            }
            else
            {
                outgoing.Drift = 0.0;
                outgoing.DriftVel = 0.0;
                outgoing.DriftSpringing = false;
                outgoing.DriftTweening = false;
                outgoing.BlurEnabled = false;
            }
        }

        // Width spring toward active view's measured width (keeping current velocity if interrupted).
        double targetW = MeasureViewWidth(nextIdx);
        double currentW = !double.IsNaN(_shownWidth) && _shownWidth > 0.5
            ? _shownWidth
            : MeasureViewWidth((int)oldStatus);

        if (targetW > 0.5)
        {
            _targetWidth = targetW;
            if (full && currentW > 0.5)
            {
                if (double.IsNaN(_shownWidth) || _shownWidth <= 0.5)
                {
                    _shownWidth = currentW;
                }
                _widthAnimating = Math.Abs(_shownWidth - _targetWidth) > 0.05 || Math.Abs(_widthVel) > 0.05;
                _widthOverrideActive = true;
                ApplyWidthStyle();
            }
            else
            {
                _shownWidth = targetW;
                _widthVel = 0.0;
                _widthAnimating = false;
                _widthOverrideActive = true;
                ApplyWidthStyle();
            }
        }

        ApplyAllLabelStyles();
        EnsureFrameLoop();
    }

    private void RefreshActiveWidthAfterLayout()
    {
        if (!IsMounted)
        {
            return;
        }
        double targetW = MeasureViewWidth((int)_activeStatus);
        if (targetW <= 0.5)
        {
            return;
        }

        if (double.IsNaN(_shownWidth) || _shownWidth <= 0.5)
        {
            _shownWidth = targetW;
            _targetWidth = targetW;
            return;
        }

        if (Math.Abs(targetW - _targetWidth) <= 0.25)
        {
            return;
        }

        _targetWidth = targetW;
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _widthAnimating = true;
            _widthOverrideActive = true;
            ApplyWidthStyle();
            EnsureFrameLoop();
        }
        else
        {
            _shownWidth = targetW;
            _widthVel = 0.0;
            _widthAnimating = false;
            _widthOverrideActive = true;
            ApplyWidthStyle();
        }
    }

    private double MeasureViewWidth(int index)
    {
        var rect = _viewRefs[index].Current?.GetBoundingClientRect() ?? default;
        if (rect.IsFinite && rect.Width > 0.5f)
        {
            return rect.Width;
        }
        var hostRect = _labelsRef.Current?.GetBoundingClientRect() ?? default;
        return hostRect.IsFinite && hostRect.Width > 0.5f ? hostRect.Width : 0.0;
    }

    private void StartResetTimer(CelebrateButtonStatus expectedStatus)
    {
        var delay = EffectiveResetAfter;
        if (delay <= TimeSpan.Zero || Root?.Clock is null)
        {
            return;
        }

        _resetTimer = Root.Clock.Schedule(delay, () =>
        {
            _resetTimer = null;
            if (!IsMounted || CurrentStatus != expectedStatus)
            {
                return;
            }
            Reset();
        });
    }

    private void CancelResetTimer()
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
    }

    private void EnsureFrameLoop()
    {
        if (_frameTimer is not null || !IsMounted || Root?.Clock is null)
        {
            return;
        }

        _lastFrameTime = Now();
        _hasLastFrameTime = true;
        _frameTimer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StopFrameLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }

        TimeSpan now = Now();
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : (1.0 / 60.0);
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        if (dt <= 0.0 || !double.IsFinite(dt))
        {
            dt = 1.0 / 60.0;
        }
        dt = Math.Min(dt, MaxFrameStep);

        bool keepRunning = StepPhysics(dt);
        if (keepRunning)
        {
            EnsureFrameLoop();
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    /// <summary>Advances all active animation channels by <paramref name="dt"/> seconds; returns true while any channel remains active.</summary>
    internal bool StepPhysics(double dt)
    {
        var motion = EffectiveMotionLevel;
        bool full = motion == ArcMotionLevel.Full;
        bool active = false;

        // 1. Confetti physics
        if (_live > 0)
        {
            _live = CelebrateConfettiMath.Step(_pieces, _live, dt);
            (_confettiRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (_live > 0)
            {
                active = true;
            }
        }

        // 2. Kick scale (PART_Pop)
        if (!double.IsNaN(_kickClock))
        {
            if (!full)
            {
                _kickClock = double.NaN;
                _kickScale = 1.0;
                ApplyKickStyle();
            }
            else
            {
                _kickClock += dt;
                double kick = CelebrateConfettiMath.Kick(_kickClock);
                if (_kickClock >= CelebrateConfettiMath.KickUpSeconds + CelebrateConfettiMath.KickDownSeconds)
                {
                    _kickClock = double.NaN;
                    kick = 1.0;
                }
                else
                {
                    active = true;
                }
                _kickScale = kick;
                ApplyKickStyle();
            }
        }

        // 3. Press scale (PART_Body)
        if (_pressAnimating)
        {
            if (!full)
            {
                _pressScale = 1.0;
                _pressTarget = 1.0;
                _pressAnimating = false;
                ApplyPressStyle();
            }
            else
            {
                _pressElapsed += dt;
                double u = Math.Clamp(_pressElapsed / CelebrateConfettiMath.PressSeconds, 0.0, 1.0);
                double eased = CelebrateConfettiMath.EaseOut(u);
                _pressScale = _pressStart + ((_pressTarget - _pressStart) * eased);
                if (u >= 1.0)
                {
                    _pressScale = _pressTarget;
                    _pressAnimating = false;
                }
                else
                {
                    active = true;
                }
                ApplyPressStyle();
            }
        }

        // 4. Capsule width spring
        if (_widthAnimating)
        {
            if (!full)
            {
                _shownWidth = _targetWidth;
                _widthVel = 0.0;
                _widthAnimating = false;
                ApplyWidthStyle();
            }
            else
            {
                bool moving = ArcSpecialParts.StepSpring(
                    ref _shownWidth,
                    ref _widthVel,
                    _targetWidth,
                    dt,
                    in CelebrateConfettiMath.WidthSpring);
                _widthAnimating = moving;
                ApplyWidthStyle();
                if (moving)
                {
                    active = true;
                }
            }
        }

        // 5. Label crossfade, blur, and vertical drift
        bool anyLabelChanged = false;
        int activeIdx = (int)_activeStatus;
        for (int i = 0; i < _labelStates.Length; i++)
        {
            ref var ch = ref _labelStates[i];
            if (!ch.PresenceTweening && !ch.DriftSpringing && !ch.DriftTweening)
            {
                continue;
            }

            anyLabelChanged = true;

            if (ch.PresenceTweening)
            {
                ch.PresenceElapsed += dt;
                double u = ch.PresenceDuration <= 0.0
                    ? 1.0
                    : Math.Clamp(ch.PresenceElapsed / ch.PresenceDuration, 0.0, 1.0);
                double eased = CelebrateConfettiMath.EaseOut(u);
                ch.Presence = Math.Clamp(ch.PresenceStart + ((ch.PresenceTarget - ch.PresenceStart) * eased), 0.0, 1.0);
                if (u >= 1.0)
                {
                    ch.Presence = ch.PresenceTarget;
                    ch.PresenceTweening = false;
                    if (ch.Presence <= 0.001 && i != activeIdx)
                    {
                        ch.Visible = false;
                        ch.Drift = 0.0;
                        ch.DriftVel = 0.0;
                        ch.DriftSpringing = false;
                        ch.DriftTweening = false;
                        ch.BlurEnabled = false;
                    }
                    else if (ch.Presence >= 0.999)
                    {
                        ch.BlurEnabled = false;
                    }
                }
                else
                {
                    active = true;
                }
            }

            if (ch.DriftSpringing)
            {
                bool moving = ArcSpecialParts.StepSpring(
                    ref ch.Drift,
                    ref ch.DriftVel,
                    ch.DriftTarget,
                    dt,
                    in CelebrateConfettiMath.DriftSpring);
                if (!moving)
                {
                    ch.Drift = ch.DriftTarget;
                    ch.DriftVel = 0.0;
                    ch.DriftSpringing = false;
                }
                else
                {
                    active = true;
                }
            }
            else if (ch.DriftTweening)
            {
                ch.DriftElapsed += dt;
                double u = ch.DriftDuration <= 0.0
                    ? 1.0
                    : Math.Clamp(ch.DriftElapsed / ch.DriftDuration, 0.0, 1.0);
                double eased = CelebrateConfettiMath.EaseOut(u);
                ch.Drift = ch.DriftStart + ((ch.DriftTarget - ch.DriftStart) * eased);
                if (u >= 1.0)
                {
                    ch.Drift = ch.DriftTarget;
                    ch.DriftTweening = false;
                }
                else
                {
                    active = true;
                }
            }
        }

        if (anyLabelChanged)
        {
            ApplyAllLabelStyles();
        }

        // 6. Pending spinner rotation (Full) or busy pulse (Reduced)
        if (_labelStates[(int)CelebrateButtonStatus.Pending].Visible && motion != ArcMotionLevel.Off)
        {
            if (full)
            {
                _spinnerAngle = (_spinnerAngle + (dt / CelebrateConfettiMath.SpinnerTurnSeconds * 360.0)) % 360.0;
                _spinnerOpacity = 1.0;
            }
            else
            {
                _spinnerPulse = CelebrateConfettiMath.AdvanceBusyPulse(_spinnerPulse, dt);
                _spinnerOpacity = CelebrateConfettiMath.BusyPulseOpacity(_spinnerPulse);
            }
            (_spinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            active = true;
        }
        else if (_spinnerOpacity < 1.0)
        {
            _spinnerOpacity = 1.0;
            (_spinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        return active;
    }

    private void ApplyKickStyle()
    {
        var pop = _popRef.Current;
        if (pop is null) return;
        pop.SetStyleOverride(
            "transform",
            Math.Abs(_kickScale - 1.0) > 0.0005
                ? FormattableString.Invariant($"scale({_kickScale:0.####})")
                : null);
    }

    private void ApplyPressStyle()
    {
        var body = _bodyRef.Current;
        if (body is null) return;
        body.SetStyleOverride(
            "transform",
            Math.Abs(_pressScale - 1.0) > 0.0005
                ? FormattableString.Invariant($"scale({_pressScale:0.####})")
                : null);
    }

    private void ApplyWidthStyle()
    {
        var labels = _labelsRef.Current;
        if (labels is null || !_widthOverrideActive || double.IsNaN(_shownWidth) || _shownWidth <= 0.5)
        {
            return;
        }
        labels.SetStyleOverride("width", FormattableString.Invariant($"{_shownWidth:0.##}px"));
    }

    private void ApplyAllLabelStyles()
    {
        for (int i = 0; i < _labelStates.Length; i++)
        {
            var el = _viewRefs[i].Current;
            if (el is null) continue;
            ref readonly var ch = ref _labelStates[i];
            double p = Math.Clamp(ch.Presence, 0.0, 1.0);
            el.SetStyleOverride("opacity", p.ToString("0.###", CultureInfo.InvariantCulture));
            el.SetStyleOverride("visibility", ch.Visible ? "visible" : "hidden");
            el.SetStyleOverride(
                "transform",
                Math.Abs(ch.Drift) > 0.01
                    ? FormattableString.Invariant($"translate(-50%,-50%) translateY({ch.Drift:0.##}px)")
                    : "translate(-50%,-50%)");
            double blurPx = ch.BlurEnabled ? CelebrateConfettiMath.Blur * (1.0 - p) : 0.0;
            el.SetStyleOverride(
                "filter",
                blurPx > 0.05 ? FormattableString.Invariant($"blur({blurPx:0.##}px)") : null);
        }
    }

    private void SetPalette(IReadOnlyList<Color> palette)
    {
        bool same = _activePalette.Length == palette.Count;
        for (int i = 0; same && i < palette.Count; i++)
        {
            same = _activePalette[i] == palette[i];
        }
        if (same)
        {
            return;
        }

        if (_live > 0)
        {
            // Live pieces index into the palette; changing palette length/colors resets live pieces cleanly.
            _live = 0;
        }

        _activePalette = new Color[palette.Count];
        for (int i = 0; i < palette.Count; i++)
        {
            _activePalette[i] = palette[i];
        }
    }

    private TimeSpan Now() => Root?.Clock?.Now ?? TimeSpan.Zero;
}
