using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special;

/// <summary>
/// A feedback button that becomes a small form and then a thank-you pill, all in one morphing shape, achieving 1:1
/// visual, algorithmic, and interaction fidelity with official Arc <c>FeedbackMorph</c>.
/// The trigger pill springs open on a critically damped 0.36 s spring into a 352 px panel with staggered rows,
/// five 24-unit stroked mood faces fanned from the center outward over a gliding 48 px circular highlight,
/// blur-swapped captions and per-mood note prompts, rolling remaining-character digits, an empty-send horizontal
/// nudge spring, an async busy spinner swap with error recovery, and a thank-you confirmation pill whose ring and
/// checkmark draw themselves while the thank-you words rise one by one.
/// All continuous animations run via <see cref="DrawingSurface"/> + <see cref="Element.SetStyleOverride"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class FeedbackMorph : Component
{
    private const double MaxFrameStep = 1.0 / 20.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly IReadOnlyList<FeedbackMood> s_defaultMoods = FeedbackMood.CreateDefaults();
    private static readonly string[] s_digitChars = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];

    // Animation engine (plain fields mutated on 60fps clock tick -> SetStyleOverride + InvalidatePaint ONLY)
    private readonly FeedbackMorphMotionEngine _anim = new();

    // Discrete UI revision (bumped ONLY on discrete state/text transitions, NEVER per-frame or inside Build)
    private FeedbackMorphState _currentState = FeedbackMorphState.Closed;
    private readonly State<int> _uiRev = new(0);

    // Element refs for zero-DOM-rebuild imperative updates & DrawingSurface repaints
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _surfacePaintRef = new();
    private readonly Ref<Element> _stageRef = new();

    private readonly Ref<Element> _triggerFaceRef = new();
    private readonly Ref<Element> _triggerBtnRef = new();
    private readonly Ref<Element> _triggerGlyphRef = new();

    private readonly Ref<Element> _panelFaceRef = new();
    private readonly Ref<Element> _rowHeaderRef = new();
    private readonly Ref<Element> _rowMoodBlockRef = new();
    private readonly Ref<Element> _moodNudgeRef = new();
    private readonly Ref<Element> _moodsRowRef = new();
    private readonly Ref<Element> _moodHighlightRef = new();
    private readonly List<Ref<Element>> _moodBtnRefs = new();
    private readonly List<Ref<Element>> _moodFaceRefs = new();
    private readonly Ref<Element> _closeBtnRef = new();
    private readonly Ref<Element> _closeGlyphRef = new();

    private readonly Ref<Element> _captionInRef = new();
    private readonly Ref<Element> _captionOutRef = new();

    private readonly Ref<Element> _rowFieldRef = new();
    private readonly Ref<Element> _noteRef = new();
    private readonly Ref<Element> _promptWrapRef = new();
    private readonly Ref<Element> _promptInRef = new();
    private readonly Ref<Element> _promptOutRef = new();

    private readonly Ref<Element> _rowActionsRef = new();
    private readonly Ref<Element> _statusInRef = new();
    private readonly Ref<Element> _statusOutRef = new();
    private readonly Ref<Element> _errorGlyphRef = new();
    private readonly Ref<Element>[] _digitReelRefs = [new(), new(), new(), new(), new(), new()];

    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _sendIdleRef = new();
    private readonly Ref<Element> _sendBusyRef = new();
    private readonly Ref<Element> _sendArrowRef = new();
    private readonly Ref<Element> _spinnerRef = new();

    private readonly Ref<Element> _sentFaceRef = new();
    private readonly Ref<Element> _sentMarkRef = new();
    private readonly List<Ref<Element>> _sentWordRefs = new();

    // Plain mutable interaction state
    private FeedbackMood? _selectedMood;
    private int _hoveredMoodIdx = -1;
    private string _message = string.Empty;
    private FeedbackStatusKind _statusKind = FeedbackStatusKind.None;
    private bool _noteFocused;
    private bool _closeHovered;
    private bool _sendHovered;
    private bool _triggerPressed;
    private string _announcement = string.Empty;
    private Exception? _lastError;

    // BlurSwap discrete snapshots
    private string _currentCaption = string.Empty;
    private bool _currentCaptionNamed;
    private string _prevCaption = string.Empty;
    private bool _prevCaptionNamed;

    private string _currentPrompt = string.Empty;
    private string _prevPrompt = string.Empty;

    private FeedbackStatusKind _prevStatusKind = FeedbackStatusKind.None;
    private string _prevStatusText = string.Empty;

    // Cached measurements & lifecycle
    private bool _hasMounted;
    private bool? _lastControlledOpen;
    private FeedbackMood? _lastControlledMood;
    private string? _lastControlledMessage;
    private bool _hasLastControlledMood;
    private bool _hasLastControlledMessage;
    private Size _anchorSize = new(148f, (float)FeedbackMorphTokens.PillHeight);
    private Size _panelSize = new((float)FeedbackMorphTokens.PanelWidth, (float)FeedbackMorphTokens.EstimatedPanelHeight);
    private Size _sentSize = new(238f, (float)FeedbackMorphTokens.PillHeight);
    private double _moodsRowWidth = FeedbackMorphTokens.PanelWidth - FeedbackMorphTokens.PanelPadding * 2.0;

    private IDisposable? _frameTimer;
    private IDisposable? _resetTimer;
    private CancellationTokenSource? _submitCts;
    private UIRoot? _subscribedRoot;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private Action? _pendingFocus;

    // ────────────────────────── Public API (Official Arc + Backwards Compatible) ──────────────────────────

    /// <summary>The trigger button's text and accessible name.</summary>
    public string Label { get; set; } = "Give feedback";

    /// <summary>The question at the top of the panel; also the panel's accessible name.</summary>
    public string Title { get; set; } = "How are we doing?";

    /// <summary>The mood scale, from unhappy to happy; null uses the five built-in faces.</summary>
    public IReadOnlyList<FeedbackMood>? Moods { get; set; }

    /// <summary>Optional initial/controlled picked mood.</summary>
    public FeedbackMood? SelectedMood { get; set; }

    /// <summary>Optional initial/controlled note text.</summary>
    public string? Message { get; set; }

    /// <summary>The note's prompt while no face is picked (a picked face shows its own <see cref="FeedbackMood.Prompt"/>).</summary>
    public string Placeholder { get; set; } = "Share what's on your mind";

    /// <summary>The note's character limit (the status line counts down to it).</summary>
    public int MaxLength { get; set; } = 500;

    /// <summary>The words of the thank-you pill, also announced after a successful send.</summary>
    public string SuccessLabel { get; set; } = "Got it, thank you for writing";

    /// <summary>How long the thank-you pill stays before folding back into the button (defaults to <see cref="ResetAfterMs"/> / 3200 ms).</summary>
    public TimeSpan? ResetAfter { get; set; }

    /// <summary>Milliseconds version of <see cref="ResetAfter"/> for backwards compatibility (default 3200).</summary>
    public int ResetAfterMs { get; set; } = 3200;

    /// <summary>Whether the panel grows down from the button (<see cref="FeedbackMorphSide.Bottom"/>) or up (<see cref="FeedbackMorphSide.Top"/>).</summary>
    public FeedbackMorphSide Side { get; set; } = FeedbackMorphSide.Bottom;

    /// <summary>Which horizontal point of the button the panel stays anchored to (<see cref="FeedbackMorphAlign.Center"/> by default).</summary>
    public FeedbackMorphAlign Align { get; set; } = FeedbackMorphAlign.Center;

    /// <summary>Optional controlled/initial open state.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>
    /// Async submission handler. While its task runs, the send button spins and the note is read-only;
    /// on completion the thank-you pill shows; on exception the panel stays open with <see cref="ErrorMessage"/> and the draft.
    /// Null accepts every submission immediately.
    /// </summary>
    public Func<FeedbackMorphSubmission, CancellationToken, Task>? SubmitHandler { get; set; }

    /// <summary>The close button's accessible name.</summary>
    public string CloseLabel { get; set; } = "Close feedback form";

    /// <summary>The send button's text.</summary>
    public string SendLabel { get; set; } = "Send";

    /// <summary>The send button's text while <see cref="SubmitHandler"/> runs, also announced.</summary>
    public string SendingLabel { get; set; } = "Sending";

    /// <summary>The caption under the faces until one is hovered or picked.</summary>
    public string CaptionHint { get; set; } = "Tap the face closest to how you feel";

    /// <summary>Shown beside the send button and announced when there is nothing to send yet.</summary>
    public string EmptyHint { get; set; } = "Tap a face or add a few words";

    /// <summary>Shown beside the send button and announced when a send failed.</summary>
    public string ErrorMessage { get; set; } = "Not sent. Please try once more.";

    /// <summary>The word after the remaining-characters count in the status line ("480 left").</summary>
    public string RemainingLabel { get; set; } = "left";

    /// <summary>The accessible name of the row of faces.</summary>
    public string MoodsLabel { get; set; } = "Mood";

    /// <summary>Whether pressing outside the open panel folds it (default true).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Backwards-compatible submit callback invoked with (mood, note) on accepted submission.</summary>
    public Action<FeedbackMood, string>? OnSubmit { get; set; }

    /// <summary>Official submission callback invoked with full <see cref="FeedbackMorphSubmission"/> (even when only a note was entered).</summary>
    public Action<FeedbackMorphSubmission>? OnSubmitted { get; set; }

    /// <summary>Invoked whenever <see cref="State"/> changes.</summary>
    public Action<FeedbackMorphState>? OnStateChanged { get; set; }

    /// <summary>Invoked whenever <see cref="State"/> changes with (oldState, newState, error).</summary>
    public Action<FeedbackMorphState, FeedbackMorphState, Exception?>? OnStateTransition { get; set; }

    /// <summary>Invoked when the selected mood changes with (oldMood, newMood).</summary>
    public Action<FeedbackMood?, FeedbackMood?>? OnSelectionChanged { get; set; }

    /// <summary>Invoked when the note text changes.</summary>
    public Action<string>? OnMessageChanged { get; set; }

    /// <summary>Invoked when open state toggles.</summary>
    public Action<bool>? OnOpenChanged { get; set; }

    /// <summary>Invoked on mount with this component instance so parent code can call <see cref="Open"/>, <see cref="Close"/>, <see cref="Submit"/>, or <see cref="ClearDraft"/>.</summary>
    public Action<FeedbackMorph>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Live Inspection & Programmatic API ──────────────────────────

    /// <summary>Where the control currently is in its open, send and thank-you cycle.</summary>
    public FeedbackMorphState State => _currentState;

    /// <summary>The currently selected mood, or null.</summary>
    public FeedbackMood? CurrentMood => _selectedMood;

    /// <summary>The current draft note text.</summary>
    public string CurrentMessage => _message;

    /// <summary>Whether there is something to send: a picked face or a non-blank note.</summary>
    public bool HasContent => _selectedMood is not null || !string.IsNullOrWhiteSpace(_message);

    /// <summary>The latest exception thrown by <see cref="SubmitHandler"/>, if any.</summary>
    public Exception? LastError => _lastError;

    /// <summary>The latest polite live-region announcement (for accessibility and tests).</summary>
    internal string Announcement => _announcement;

    /// <summary>The current status kind displayed at the bottom-left of the panel (for tests).</summary>
    internal FeedbackStatusKind CurrentStatusKind => _statusKind;

    /// <summary>The current animated surface size (for tests).</summary>
    internal Size CurrentSurfaceSize => new((float)_anim.SurfaceWidth, (float)_anim.SurfaceHeight);

    /// <summary>The current animation engine (for tests).</summary>
    internal FeedbackMorphMotionEngine Motion => _anim;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<FeedbackMood> EffectiveMoods => Moods is { Count: > 0 } m ? m : s_defaultMoods;

    private int EffectiveMaxLength => Math.Max(1, MaxLength);

    private TimeSpan EffectiveResetAfter
    {
        get
        {
            var span = ResetAfter ?? TimeSpan.FromMilliseconds(ResetAfterMs);
            return span > TimeSpan.Zero ? span : TimeSpan.FromMilliseconds(1);
        }
    }

    /// <summary>Opens the panel from the button (dismissing the thank-you pill immediately if showing).</summary>
    public void Open()
    {
        var cur = _currentState;
        if (cur is FeedbackMorphState.Open or FeedbackMorphState.Sending)
        {
            return;
        }
        if (cur == FeedbackMorphState.Sent)
        {
            EndSent(animate: false);
        }

        _statusKind = FeedbackStatusKind.None;
        _hoveredMoodIdx = -1;
        _lastError = null;
        var motion = EffectiveMotionLevel;

        MeasureFaces();
        SetState(FeedbackMorphState.Open, error: null);

        _anim.TriggerFace.StartExit(motion, FeedbackMorphTokens.OpenExitSec);
        _anim.SentFace.Jump(false);
        _anim.PanelFace.StartEnter(motion, FeedbackMorphTokens.OpenDelaySec, scaleIn: true);
        _anim.StartPanelEntrance(Side, motion);
        _anim.SyncSurfaceSize(_panelSize.Width, _panelSize.Height, motion, jump: false);
        _anim.SyncShadowState(FeedbackMorphState.Open, motion, jump: false);
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, motion, jump: true);
        _anim.SyncMoodSelection(FindSelectedMoodIndex(), -1, _moodsRowWidth, motion, animate: false);
        _anim.SyncRemainingCounter(EffectiveMaxLength - _message.Length, ArcMotionLevel.Off);

        SyncCaption(animate: false);
        SyncPrompt(animate: false);
        SyncStatus(animate: false);
        SyncRootSubscriptions(true);

        _pendingFocus = FocusFirstMoodOrNote;
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    /// <summary>Folds the panel back into the button, keeping the draft (cancelling any send in progress).</summary>
    public void Close() => CloseCore(returnFocus: IsFocusInside());

    /// <summary>Clears the picked mood and draft note.</summary>
    public void ClearDraft()
    {
        var oldMood = _selectedMood;
        _selectedMood = null;
        _hoveredMoodIdx = -1;
        _message = string.Empty;
        _statusKind = FeedbackStatusKind.None;
        if (oldMood is not null)
        {
            OnSelectionChanged?.Invoke(oldMood, null);
        }
        OnMessageChanged?.Invoke(string.Empty);
        _anim.SyncMoodSelection(-1, -1, _moodsRowWidth, EffectiveMotionLevel, animate: false);
        _anim.SyncBusyAndEmpty(busy: false, empty: true, EffectiveMotionLevel, jump: false);
        SyncCaption(animate: false);
        SyncPrompt(animate: false);
        SyncStatus(animate: false);
        ApplyAnimVisuals();
        BumpDiscreteUi();
    }

    /// <summary>Submits the picked mood and note; with nothing to send, shows <see cref="EmptyHint"/> and nudges the faces.</summary>
    public void Submit()
    {
        if (_currentState != FeedbackMorphState.Open)
        {
            return;
        }

        var motion = EffectiveMotionLevel;
        if (!HasContent)
        {
            _statusKind = FeedbackStatusKind.Hint;
            SyncStatus(animate: true);
            Announce(EmptyHint);
            _anim.TriggerEmptyNudge(motion);
            ApplyAnimVisuals();
            EnsureFrameLoop();
            BumpDiscreteUi();
            return;
        }

        var submission = new FeedbackMorphSubmission(_selectedMood, _message.Trim());
        _lastError = null;
        _statusKind = FeedbackStatusKind.None;
        SyncStatus(animate: true);
        SetState(FeedbackMorphState.Sending, error: null);
        Announce(SendingLabel);
        _anim.SyncBusyAndEmpty(busy: true, empty: false, motion, jump: false);
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();

        if (SubmitHandler is { } handler)
        {
            var cts = new CancellationTokenSource();
            _submitCts = cts;
            RunSubmitAsync(handler, submission, cts);
            return;
        }

        CompleteSubmitSuccess(submission);
    }

    // With ManualUIClock the continuation applies the result directly, before this task completes.
    internal Task SubmitContinuation { get; private set; } = Task.CompletedTask;

    private void RunSubmitAsync(
        Func<FeedbackMorphSubmission, CancellationToken, Task> handler,
        FeedbackMorphSubmission submission,
        CancellationTokenSource cts)
    {
        SubmitContinuation = Task.CompletedTask;
        Task task;
        try
        {
            task = handler(submission, cts.Token) ?? Task.CompletedTask;
        }
        catch (OperationCanceledException)
        {
            FinishSubmitToken(cts);
            return;
        }
        catch (Exception ex)
        {
            HandleSubmitFailure(cts, ex);
            return;
        }

        if (task.IsCompleted)
        {
            HandleSubmitTaskResult(cts, submission, task);
            return;
        }

        bool manualClock = Root?.Clock is ManualUIClock;
        SubmitContinuation = task.ContinueWith(
            t =>
            {
                if (manualClock)
                {
                    HandleSubmitTaskResult(cts, submission, t);
                }
                else if (Root?.Clock is { } clock)
                {
                    clock.Schedule(TimeSpan.Zero, () => HandleSubmitTaskResult(cts, submission, t));
                }
                else
                {
                    HandleSubmitTaskResult(cts, submission, t);
                }
            },
            TaskContinuationOptions.ExecuteSynchronously);
    }

    private void HandleSubmitTaskResult(CancellationTokenSource cts, FeedbackMorphSubmission submission, Task task)
    {
        if (!IsMounted)
        {
            FinishSubmitToken(cts);
            return;
        }
        if (task.IsCanceled)
        {
            FinishSubmitToken(cts);
            return;
        }
        if (task.IsFaulted)
        {
            Exception ex = task.Exception?.InnerExceptions.Count == 1
                ? task.Exception.InnerExceptions[0]
                : (Exception?)task.Exception ?? new InvalidOperationException("Submission failed.");
            if (ex is OperationCanceledException)
            {
                FinishSubmitToken(cts);
                return;
            }
            HandleSubmitFailure(cts, ex);
            return;
        }
        if (!FinishSubmitToken(cts))
        {
            return;
        }
        CompleteSubmitSuccess(submission);
    }

    private void HandleSubmitFailure(CancellationTokenSource cts, Exception error)
    {
        if (!FinishSubmitToken(cts))
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        _lastError = error;
        _statusKind = FeedbackStatusKind.Error;
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, motion, jump: false);
        SetState(FeedbackMorphState.Open, error);
        SyncStatus(animate: true);
        Announce(ErrorMessage);
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void CompleteSubmitSuccess(FeedbackMorphSubmission submission)
    {
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, EffectiveMotionLevel, jump: false);
        OnSubmitted?.Invoke(submission);
        if (OnSubmit is { } legacySubmit)
        {
            var moods = EffectiveMoods;
            var legacyMood = submission.MoodItem ?? (moods.Count > 0 ? moods[Math.Min(3, moods.Count - 1)] : new FeedbackMood("neutral", "Neutral", 2));
            legacySubmit.Invoke(legacyMood, submission.Message);
        }

        if (_currentState == FeedbackMorphState.Sending)
        {
            Succeed();
        }
    }

    private void Succeed()
    {
        bool focusInside = IsFocusInside();
        var motion = EffectiveMotionLevel;
        MeasureFaces();
        SetState(FeedbackMorphState.Sent, error: null);
        SyncRootSubscriptions(true); // Keep Escape listening while Sent pill shows

        string[] words = SplitWords(SuccessLabel);
        _anim.PanelFace.StartExit(motion, FeedbackMorphTokens.SentExitSec);
        _anim.TriggerFace.Jump(false);
        _anim.SentFace.StartEnter(motion, FeedbackMorphTokens.SentDelaySec, scaleIn: true);
        _anim.StartSentEntrance(words.Length, motion);
        _anim.SyncSurfaceSize(_sentSize.Width, _sentSize.Height, motion, jump: false);
        _anim.SyncShadowState(FeedbackMorphState.Sent, motion, jump: false);

        Announce(SuccessLabel);
        if (focusInside)
        {
            _pendingFocus = () => _sentFaceRef.Current?.Focus();
        }

        ScheduleResetTimer();
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void ScheduleResetTimer()
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        if (Root?.Clock is not { } clock) return;
        _resetTimer = clock.Schedule(EffectiveResetAfter, () =>
        {
            _resetTimer = null;
            if (!IsMounted || _currentState != FeedbackMorphState.Sent) return;
            EndSent(animate: true);
        });
    }

    internal void EndSent(bool animate)
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        if (_currentState != FeedbackMorphState.Sent)
        {
            return;
        }

        bool focusInside = IsFocusInside();
        var motion = animate ? EffectiveMotionLevel : ArcMotionLevel.Off;

        // Clear draft after a successful send
        var oldMood = _selectedMood;
        _selectedMood = null;
        _hoveredMoodIdx = -1;
        _message = string.Empty;
        _statusKind = FeedbackStatusKind.None;
        if (oldMood is not null) OnSelectionChanged?.Invoke(oldMood, null);
        OnMessageChanged?.Invoke(string.Empty);

        MeasureFaces();
        SetState(FeedbackMorphState.Closed, error: null);
        SyncRootSubscriptions(false);

        _anim.SentFace.StartExit(motion, FeedbackMorphTokens.FoldExitSec);
        _anim.PanelFace.Jump(false);
        _anim.TriggerFace.StartEnter(motion, FeedbackMorphTokens.FoldDelaySec, scaleIn: false);
        _anim.SyncSurfaceSize(_anchorSize.Width, _anchorSize.Height, motion, jump: !animate);
        _anim.SyncShadowState(FeedbackMorphState.Closed, motion, jump: !animate);

        if (focusInside)
        {
            _pendingFocus = () => _triggerBtnRef.Current?.Focus();
        }

        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void CloseCore(bool returnFocus)
    {
        var cur = _currentState;
        if (cur == FeedbackMorphState.Sent)
        {
            EndSent(animate: true);
            return;
        }
        if (cur is not (FeedbackMorphState.Open or FeedbackMorphState.Sending))
        {
            return;
        }

        CancelSubmit();
        var motion = EffectiveMotionLevel;
        MeasureFaces();
        SetState(FeedbackMorphState.Closed, error: null);
        SyncRootSubscriptions(false);

        _hoveredMoodIdx = -1;
        _anim.StartPanelLeave(Side, motion);
        _anim.PanelFace.StartExit(motion, FeedbackMorphTokens.CloseExitSec);
        _anim.SentFace.Jump(false);
        _anim.TriggerFace.StartEnter(motion, FeedbackMorphTokens.CloseDelaySec, scaleIn: false);
        _anim.SyncSurfaceSize(_anchorSize.Width, _anchorSize.Height, motion, jump: false);
        _anim.SyncShadowState(FeedbackMorphState.Closed, motion, jump: false);
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, motion, jump: false);

        if (returnFocus)
        {
            _pendingFocus = () => _triggerBtnRef.Current?.Focus();
        }

        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private bool FinishSubmitToken(CancellationTokenSource cts)
    {
        bool current = ReferenceEquals(_submitCts, cts) && !cts.IsCancellationRequested;
        if (ReferenceEquals(_submitCts, cts))
        {
            _submitCts = null;
        }
        cts.Dispose();
        return current;
    }

    private void CancelSubmit()
    {
        if (_submitCts is not { } cts) return;
        _submitCts = null;
        try { cts.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    private void SetState(FeedbackMorphState next, Exception? error)
    {
        var old = _currentState;
        if (old == next && error is null) return;
        bool wasOpen = old is FeedbackMorphState.Open or FeedbackMorphState.Sending;
        bool nowOpen = next is FeedbackMorphState.Open or FeedbackMorphState.Sending;
        _currentState = next;
        if (wasOpen != nowOpen)
        {
            OnOpenChanged?.Invoke(nowOpen);
        }
        OnStateChanged?.Invoke(next);
        OnStateTransition?.Invoke(old, next, error);
    }

    private void Announce(string? text)
    {
        _announcement = text ?? string.Empty;
    }

    private void BumpDiscreteUi()
    {
        if (IsMounted)
        {
            _uiRev.Update(static v => v + 1);
        }
    }

    // ────────────────────────── Lifecycle & Build ──────────────────────────

    protected override void OnUnmount()
    {
        StopFrameLoop();
        _resetTimer?.Dispose();
        _resetTimer = null;
        CancelSubmit();
        UnsubscribeRootInput();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var palette = FeedbackMorphTokens.ResolvePalette(tokens);
        _ = _uiRev.Value;
        var motion = EffectiveMotionLevel;
        var moods = EffectiveMoods;
        string[] sentWords = SplitWords(SuccessLabel);

        SyncControlledProps(moods, motion);

        _anim.EnsureMoodCount(moods.Count);
        _anim.EnsureSentWordCount(sentWords.Length);
        EnsureRefList(_moodBtnRefs, moods.Count);
        EnsureRefList(_moodFaceRefs, moods.Count);
        EnsureRefList(_sentWordRefs, sentWords.Length);

        double panelW = ResolvePanelWidth();
        _moodsRowWidth = Math.Max(40.0, panelW - FeedbackMorphTokens.PanelPadding * 2.0);
        if (!_hasMounted)
        {
            _hasMounted = true;
            _anchorSize = new Size(EstimateTriggerWidth(Label), (float)FeedbackMorphTokens.PillHeight);
            _panelSize = new Size((float)panelW, (float)FeedbackMorphTokens.EstimatedPanelHeight);
            _sentSize = new Size(EstimateSentWidth(SuccessLabel), (float)FeedbackMorphTokens.PillHeight);

            if (IsOpen == true && _currentState == FeedbackMorphState.Closed)
            {
                _currentState = FeedbackMorphState.Open;
            }
            _lastControlledOpen = IsOpen;

            var initState = _currentState;
            var initialSize = TargetSizeFor(initState);
            _anim.SyncSurfaceSize(initialSize.Width, initialSize.Height, motion, jump: true);
            _anim.SyncShadowState(initState, motion, jump: true);
            _anim.TriggerFace.Jump(initState == FeedbackMorphState.Closed);
            _anim.PanelFace.Jump(initState is FeedbackMorphState.Open or FeedbackMorphState.Sending);
            _anim.SentFace.Jump(initState == FeedbackMorphState.Sent);
            _anim.SyncBusyAndEmpty(initState == FeedbackMorphState.Sending, !HasContent, motion, jump: true);
            _anim.SyncMoodSelection(FindSelectedMoodIndex(), -1, _moodsRowWidth, motion, animate: false);
            _anim.SyncRemainingCounter(EffectiveMaxLength - _message.Length, ArcMotionLevel.Off);
            for (int i = 0; i < _anim.Rows.Length; i++) _anim.Rows[i].Rest();
            for (int i = 0; i < _anim.Moods.Count; i++) _anim.Moods[i].RestEntrance();
            _anim.RingProgress = 1.0;
            _anim.CheckProgress = 1.0;
            for (int i = 0; i < _anim.SentWords.Count; i++) _anim.SentWords[i].Rest();

            _currentCaption = ResolveCaptionText(moods);
            _currentCaptionNamed = (_hoveredMoodIdx >= 0 || _selectedMood is not null);
            _currentPrompt = ResolvePromptText();
        }
        var state = _currentState;

        // Invisible in-flow sizer keeping root element strictly at the Trigger pill's size in layout
        var triggerSizer = BuildTriggerSizer();

        // Morphing surface DrawingSurface (ClipToBounds=false so Pill/Panel/Sent shadows never clip)
        var surfacePaint = new DrawingSurface(PaintSurfaceLayer)
        {
            Key = "fm-surface-paint",
            Ref = _surfacePaintRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        surfacePaint.Attributes["aria-hidden"] = "true";

        // Persistent 3 faces inside the stage
        Node triggerFace = BuildTriggerFace(state, palette);
        Node panelFace = BuildPanelFace(state, moods, panelW, palette);
        Node sentFace = BuildSentFace(sentWords, palette);

        var stage = new Div
        {
            Key = "fm-stage",
            Ref = _stageRef,
            Style = "position:absolute;inset:0;overflow:visible;",
            Children = [triggerFace, panelFace, sentFace],
        };

        var surface = new Div
        {
            Key = "fm-surface",
            Ref = _surfaceRef,
            Style = BuildSurfaceBaseStyle(),
            OnKeyDown = HandleLocalKeyDown,
            Children = [surfacePaint, stage],
        };
        surface.Attributes["data-slot"] = "arc-feedback-morph-surface";
        surface.Attributes["data-state"] = StateSlug(state);

        // Polite screen-reader live region
        var liveStatus = new UIText(_announcement)
        {
            Key = "fm-live-status",
            Style = "position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none;",
        };
        liveStatus.Attributes["aria-live"] = "polite";
        liveStatus.Attributes["data-slot"] = "arc-feedback-morph-status";

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant(
                $"position:relative;display:inline-flex;align-items:center;height:{FeedbackMorphTokens.PillHeight:0}px;overflow:visible;"),
            Children = [triggerSizer, surface, liveStatus],
        };

        var styled = ArcSpecialParts.Style(root, "arc-feedback-morph", null, Class, Rest);
        styled.Attributes["data-state"] = StateSlug(state);
        styled.Attributes["data-side"] = Side == FeedbackMorphSide.Top ? "top" : "bottom";
        styled.Attributes["data-align"] = Align switch
        {
            FeedbackMorphAlign.Start => "start",
            FeedbackMorphAlign.End => "end",
            _ => "center",
        };
        styled.Attributes["data-open"] = state is FeedbackMorphState.Open or FeedbackMorphState.Sending ? "true" : "false";

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            return null;
        });

        UseEffect(() =>
        {
            if (IsOpen.HasValue && IsOpen != _lastControlledOpen)
            {
                _lastControlledOpen = IsOpen;
                bool shouldOpen = IsOpen.Value;
                bool currentlyOpen = _currentState is FeedbackMorphState.Open or FeedbackMorphState.Sending;
                if (shouldOpen && !currentlyOpen)
                {
                    Open();
                }
                else if (!shouldOpen && currentlyOpen)
                {
                    CloseCore(returnFocus: false);
                }
            }
            SyncRootSubscriptions(_currentState != FeedbackMorphState.Closed);
            ApplyAnimVisuals();

            // Measure real laid-out faces after layout settles and snap/adjust smoothly
            Root?.RequestAfterLayout(() =>
            {
                if (!IsMounted) return;
                bool sizeChanged = MeasureFaces();
                if (sizeChanged)
                {
                    var target = TargetSizeFor(_currentState);
                    _anim.SyncSurfaceSize(target.Width, target.Height, EffectiveMotionLevel, jump: !_anim.IsSizeMoving);
                    _anim.SyncMoodSelection(FindSelectedMoodIndex(), _hoveredMoodIdx, _moodsRowWidth, EffectiveMotionLevel, animate: false);
                }
                ApplyAnimVisuals();
                RunPendingFocus();
            });
            return null;
        }, state, IsOpen, Side, Align, Label, Title, SuccessLabel, moods.Count, tokens.IsDark, tokens.AccentPreset, motion, _uiRev.Value);

        return styled;
    }

    private void SyncControlledProps(IReadOnlyList<FeedbackMood> moods, ArcMotionLevel motion)
    {
        if (!_hasLastControlledMood || !ReferenceEquals(_lastControlledMood, SelectedMood))
        {
            _hasLastControlledMood = true;
            _lastControlledMood = SelectedMood;
            if (SelectedMood is not null)
            {
                _selectedMood = SelectedMood;
                _anim.SyncMoodSelection(FindSelectedMoodIndex(), _hoveredMoodIdx, _moodsRowWidth, motion, animate: _hasMounted);
                if (_hasMounted)
                {
                    SyncCaption(animate: true);
                    SyncPrompt(animate: true);
                }
            }
        }

        if (!_hasLastControlledMessage || !string.Equals(_lastControlledMessage, Message, StringComparison.Ordinal))
        {
            _hasLastControlledMessage = true;
            _lastControlledMessage = Message;
            if (Message is not null)
            {
                string clamped = ClampMessage(Message);
                _message = clamped;
                _anim.SyncRemainingCounter(EffectiveMaxLength - _message.Length, motion);
            }
        }

        if (_selectedMood is not null && FindSelectedMoodIndex(moods) < 0)
        {
            _selectedMood = null;
        }
    }

    // ────────────────────────── Face Builders ──────────────────────────

    private Node BuildTriggerSizer()
    {
        var sizer = new Div
        {
            Key = "fm-trigger-sizer",
            Class = "inline-flex items-center whitespace-nowrap select-none pointer-events-none",
            Style = FormattableString.Invariant(
                $"visibility:hidden;height:{FeedbackMorphTokens.PillHeight:0}px;padding:0 {FeedbackMorphTokens.PillPaddingRight:0}px 0 {FeedbackMorphTokens.PillPaddingLeft:0}px;gap:{FeedbackMorphTokens.PillGap:0}px;font-size:{FeedbackMorphTokens.LabelFontSize:0}px;font-weight:500;line-height:{FeedbackMorphTokens.LabelLineHeight:0}px;"),
            Children =
            [
                new Div { Style = FormattableString.Invariant($"width:{FeedbackMorphTokens.PillGlyphSize:0}px;height:{FeedbackMorphTokens.PillGlyphSize:0}px;flex-shrink:0;") },
                new UIText(Label),
            ],
        };
        sizer.Attributes["aria-hidden"] = "true";
        return sizer;
    }

    private Node BuildTriggerFace(FeedbackMorphState state, in FeedbackMorphPalette palette)
    {
        var glyph = new DrawingSurface(PaintTriggerGlyphLayer)
        {
            Key = "fm-trigger-glyph",
            Ref = _triggerGlyphRef,
            Class = "pointer-events-none shrink-0",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.PillGlyphSize:0}px;height:{FeedbackMorphTokens.PillGlyphSize:0}px;"),
        };
        glyph.Attributes["aria-hidden"] = "true";

        bool isClosed = state == FeedbackMorphState.Closed;

        var btn = new UIButton
        {
            Key = "fm-trigger-btn",
            Ref = _triggerBtnRef,
            AriaLabel = Label,
            Class = "inline-flex items-center whitespace-nowrap select-none cursor-pointer bg-transparent border-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height:{FeedbackMorphTokens.PillHeight:0}px;padding:0 {FeedbackMorphTokens.PillPaddingRight:0}px 0 {FeedbackMorphTokens.PillPaddingLeft:0}px;gap:{FeedbackMorphTokens.PillGap:0}px;border-radius:9999px;font-size:{FeedbackMorphTokens.LabelFontSize:0}px;font-weight:500;line-height:{FeedbackMorphTokens.LabelLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.Foreground)};"),
            OnPointerDown = HandleTriggerPointerDown,
            OnPointerUp = _ => SetTriggerPressed(false),
            OnPointerCancel = _ => SetTriggerPressed(false),
            OnPointerLeave = _ => SetTriggerPressed(false),
            OnClick = _ =>
            {
                SetTriggerPressed(false);
                if (_currentState == FeedbackMorphState.Closed) Open();
            },
            Children =
            [
                glyph,
                new UIText(Label) { Class = "whitespace-nowrap" },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-feedback-morph-trigger";
        btn.Attributes["tabindex"] = isClosed ? "0" : "-1";
        if (!isClosed) btn.Attributes["aria-hidden"] = "true";

        var wrap = new Div
        {
            Key = "fm-face-trigger",
            Ref = _triggerFaceRef,
            Style = BuildFacePositionStyle(fixedWidth: null, height: FeedbackMorphTokens.PillHeight),
            Children = [btn],
        };
        return wrap;
    }

    private Node BuildPanelFace(
        FeedbackMorphState state,
        IReadOnlyList<FeedbackMood> moods,
        double panelWidth,
        in FeedbackMorphPalette palette)
    {
        bool busy = state == FeedbackMorphState.Sending;

        // 1. Header row (28px): Title + 28px round close button
        var closeGlyph = new DrawingSurface(PaintCloseGlyphLayer)
        {
            Key = "fm-close-glyph",
            Ref = _closeGlyphRef,
            Class = "pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.CloseGlyphSize:0}px;height:{FeedbackMorphTokens.CloseGlyphSize:0}px;"),
        };
        closeGlyph.Attributes["aria-hidden"] = "true";

        var closeBtn = new UIButton
        {
            Key = "fm-close-btn",
            Ref = _closeBtnRef,
            AriaLabel = CloseLabel,
            Class = "inline-flex items-center justify-center rounded-pill border-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 shrink-0",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.CloseSize:0}px;height:{FeedbackMorphTokens.CloseSize:0}px;background:{(_closeHovered ? ArcSpecialParts.CssColor(palette.HighlightFill) : "transparent")};"),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                _closeHovered = true;
                UpdateCloseHoverVisuals();
            },
            OnPointerLeave = _ =>
            {
                _closeHovered = false;
                UpdateCloseHoverVisuals();
            },
            OnClick = _ => CloseCore(returnFocus: true),
            Children = [closeGlyph],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["data-slot"] = "arc-feedback-morph-close";

        var headerRow = new Div
        {
            Key = "fm-row-header",
            Ref = _rowHeaderRef,
            Class = "flex items-center justify-between w-full",
            Style = FormattableString.Invariant($"height:{FeedbackMorphTokens.HeaderHeight:0}px;gap:8px;"),
            Children =
            [
                new UIText(Title)
                {
                    Class = "flex-1 min-w-0 truncate select-none",
                    Style = FormattableString.Invariant(
                        $"padding-left:{FeedbackMorphTokens.TitlePaddingLeft:0}px;font-size:{FeedbackMorphTokens.TitleFontSize:0}px;font-weight:500;line-height:{FeedbackMorphTokens.TitleLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.Foreground)};"),
                },
                closeBtn,
            ],
        };

        // 2. Mood block: gliding 48px circular highlight + equal-column 44px mood radio buttons + blur-swap caption
        var highlightSurface = new DrawingSurface(PaintMoodHighlightLayer)
        {
            Key = "fm-mood-highlight",
            Ref = _moodHighlightRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        highlightSurface.Attributes["aria-hidden"] = "true";

        int selectedIdx = FindSelectedMoodIndex(moods);
        int tabStopIdx = selectedIdx >= 0 ? selectedIdx : 0;

        var moodCols = new NodeList(moods.Count);
        for (int i = 0; i < moods.Count; i++)
        {
            int idx = i;
            var mood = moods[i];
            bool isSelected = idx == selectedIdx;

            var faceSurface = new DrawingSurface(ctx => PaintMoodFaceLayer(ctx, idx))
            {
                Key = FormattableString.Invariant($"fm-mood-face-{idx}"),
                Ref = _moodFaceRefs[idx],
                ClipToBounds = false,
                Class = "pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{FeedbackMorphTokens.MoodButtonSize:0}px;height:{FeedbackMorphTokens.MoodButtonSize:0}px;"),
            };
            faceSurface.Attributes["aria-hidden"] = "true";

            var moodBtn = new UIButton
            {
                Key = FormattableString.Invariant($"fm-mood-btn-{idx}"),
                Ref = _moodBtnRefs[idx],
                AriaLabel = mood.DisplayLabel,
                Class = "relative inline-flex items-center justify-center rounded-pill bg-transparent border-0 p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
                Style = FormattableString.Invariant(
                    $"width:{FeedbackMorphTokens.MoodButtonSize:0}px;height:{FeedbackMorphTokens.MoodButtonSize:0}px;"),
                OnPointerEnter = e =>
                {
                    if (e.PointerType == PointerType.Touch || _currentState != FeedbackMorphState.Open) return;
                    SetHoveredMood(idx);
                },
                OnPointerLeave = _ =>
                {
                    if (_hoveredMoodIdx == idx) SetHoveredMood(-1);
                },
                OnClick = _ => PickMood(idx, focus: false),
                OnKeyDown = e => HandleMoodKeyDown(e, idx),
                Children = [faceSurface],
            };
            moodBtn.Attributes["type"] = "button";
            moodBtn.Attributes["role"] = "radio";
            moodBtn.Attributes["aria-checked"] = isSelected ? "true" : "false";
            moodBtn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            moodBtn.Attributes["tabindex"] = idx == tabStopIdx ? "0" : "-1";
            moodBtn.Attributes["data-slot"] = "arc-feedback-morph-mood";
            moodBtn.Attributes["data-mood-id"] = mood.Id;

            moodCols.Add(new Div
            {
                Key = FormattableString.Invariant($"fm-mood-col-{idx}"),
                Class = "flex flex-1 items-center justify-center",
                Style = FormattableString.Invariant($"height:{FeedbackMorphTokens.MoodRowHeight:0}px;"),
                Children = [moodBtn],
            });
        }

        var moodsRow = new Div
        {
            Key = "fm-moods-row",
            Ref = _moodsRowRef,
            Class = "relative flex items-center w-full",
            Style = FormattableString.Invariant($"height:{FeedbackMorphTokens.MoodRowHeight:0}px;"),
            Children =
            [
                highlightSurface,
                new Div
                {
                    Class = "relative flex items-center w-full h-full",
                    Children = moodCols,
                },
            ],
        };
        moodsRow.Attributes["role"] = "radiogroup";
        moodsRow.Attributes["aria-label"] = MoodsLabel;
        moodsRow.Attributes["data-slot"] = "arc-feedback-morph-moods";

        var captionHost = new Div
        {
            Key = "fm-caption-host",
            Class = "relative w-full overflow-hidden flex items-center justify-center",
            Style = FormattableString.Invariant($"height:{FeedbackMorphTokens.SmallLineHeight:0}px;"),
            Children =
            [
                new UIText(_prevCaption)
                {
                    Key = "fm-caption-out",
                    Ref = _captionOutRef,
                    Class = "truncate select-none pointer-events-none text-center",
                    Style = FormattableString.Invariant(
                        $"position:absolute;inset:0;display:flex;align-items:center;justify-content:center;font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:{FeedbackMorphTokens.SmallLineHeight:0}px;color:{ArcSpecialParts.CssColor(_prevCaptionNamed ? palette.TextSecondary : palette.TextMuted)};visibility:hidden;opacity:0;"),
                },
                new UIText(_currentCaption)
                {
                    Key = "fm-caption-in",
                    Ref = _captionInRef,
                    Class = "truncate select-none text-center",
                    Style = FormattableString.Invariant(
                        $"font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:{FeedbackMorphTokens.SmallLineHeight:0}px;color:{ArcSpecialParts.CssColor(_currentCaptionNamed ? palette.TextSecondary : palette.TextMuted)};"),
                },
            ],
        };
        captionHost.Attributes["data-slot"] = "arc-feedback-morph-caption";

        var moodNudgeWrap = new Div
        {
            Key = "fm-mood-nudge",
            Ref = _moodNudgeRef,
            Class = "flex flex-col w-full",
            Style = FormattableString.Invariant($"gap:{FeedbackMorphTokens.CaptionGap:0}px;"),
            Children = [moodsRow, captionHost],
        };

        var moodBlockRow = new Div
        {
            Key = "fm-row-moodblock",
            Ref = _rowMoodBlockRef,
            Class = "w-full",
            Children = [moodNudgeWrap],
        };

        // 3. Note field (80px): tinted rounded container + borderless multiline TextArea + BlurSwap prompt overlay
        Color fieldBorder = _noteFocused ? palette.BorderStrong : palette.BorderSubtle;
        var note = new UITextArea
        {
            Key = "fm-note",
            Ref = _noteRef,
            Value = _message,
            Placeholder = "",
            ReadOnly = busy,
            Class = "w-full h-full bg-transparent border-0 outline-none",
            Style = FormattableString.Invariant(
                $"width:100%;height:100%;background:transparent;border:none;outline:none;resize:none;padding:{FeedbackMorphTokens.FieldPaddingY:0}px {FeedbackMorphTokens.FieldPaddingX:0}px;font-size:{FeedbackMorphTokens.LabelFontSize:0}px;line-height:{FeedbackMorphTokens.FieldLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.Foreground)};"),
            OnInput = e => HandleNoteInput(e.Value),
            OnFocus = _ => HandleNoteFocus(true),
            OnBlur = _ => HandleNoteFocus(false),
            OnKeyDown = HandleNoteKeyDown,
        };
        note.Attributes["aria-label"] = Placeholder;
        note.Attributes["data-slot"] = "arc-feedback-morph-input";

        bool showPrompt = string.IsNullOrEmpty(_message);
        var promptWrap = new Div
        {
            Key = "fm-prompt-wrap",
            Ref = _promptWrapRef,
            Class = "pointer-events-none select-none",
            Style = FormattableString.Invariant(
                $"position:absolute;inset:0;padding:{FeedbackMorphTokens.FieldPaddingY:0}px {FeedbackMorphTokens.FieldPaddingX:0}px;visibility:{(showPrompt ? "visible" : "hidden")};"),
            Children =
            [
                new UIText(_prevPrompt)
                {
                    Key = "fm-prompt-out",
                    Ref = _promptOutRef,
                    Class = "pointer-events-none select-none",
                    Style = FormattableString.Invariant(
                        $"position:absolute;top:{FeedbackMorphTokens.FieldPaddingY:0}px;left:{FeedbackMorphTokens.FieldPaddingX:0}px;right:{FeedbackMorphTokens.FieldPaddingX:0}px;font-size:{FeedbackMorphTokens.LabelFontSize:0}px;line-height:{FeedbackMorphTokens.FieldLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.TextMuted)};visibility:hidden;opacity:0;"),
                },
                new UIText(_currentPrompt)
                {
                    Key = "fm-prompt-in",
                    Ref = _promptInRef,
                    Class = "pointer-events-none select-none",
                    Style = FormattableString.Invariant(
                        $"font-size:{FeedbackMorphTokens.LabelFontSize:0}px;line-height:{FeedbackMorphTokens.FieldLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.TextMuted)};"),
                },
            ],
        };
        promptWrap.Attributes["aria-hidden"] = "true";
        promptWrap.Attributes["data-slot"] = "arc-feedback-morph-prompt";

        var fieldRow = new Div
        {
            Key = "fm-row-field",
            Ref = _rowFieldRef,
            Class = "relative w-full overflow-hidden",
            Style = FormattableString.Invariant(
                $"height:{FeedbackMorphTokens.FieldHeight:0}px;background:{ArcSpecialParts.CssColor(palette.FieldFill)};border:1px solid {ArcSpecialParts.CssColor(fieldBorder)};border-radius:{FeedbackMorphTokens.FieldRadius:0}px;"),
            Children = [note, promptWrap],
        };
        fieldRow.Attributes["data-slot"] = "arc-feedback-morph-field";

        // 4. Actions row (32px): BlurSwap status (Counter with RollingDigits / Hint / Error) + stable-width Send button
        var statusInContent = BuildStatusNode(EffectiveStatusKind(), palette);
        var statusOutContent = BuildStatusOutNode(palette);

        var statusHost = new Div
        {
            Key = "fm-status-host",
            Class = "relative flex-1 min-w-0 flex items-center overflow-hidden",
            Style = FormattableString.Invariant(
                $"height:{FeedbackMorphTokens.ActionsHeight:0}px;padding-left:{FeedbackMorphTokens.StatusPaddingLeft:0}px;font-size:{FeedbackMorphTokens.SmallFontSize:0}px;"),
            Children =
            [
                new Div
                {
                    Key = "fm-status-out",
                    Ref = _statusOutRef,
                    Class = "flex items-center w-full min-w-0 pointer-events-none select-none",
                    Style = "position:absolute;inset:0;visibility:hidden;opacity:0;",
                    Children = statusOutContent is not null ? [statusOutContent] : [],
                },
                new Div
                {
                    Key = "fm-status-in",
                    Ref = _statusInRef,
                    Class = "flex items-center w-full min-w-0",
                    Children = statusInContent is not null ? [statusInContent] : [],
                },
            ],
        };
        statusHost.Attributes["data-slot"] = "arc-feedback-morph-status-line";

        var sendBtn = BuildSendButton(busy, palette);

        var actionsRow = new Div
        {
            Key = "fm-row-actions",
            Ref = _rowActionsRef,
            Class = "flex items-center justify-between w-full",
            Style = FormattableString.Invariant($"height:{FeedbackMorphTokens.ActionsHeight:0}px;gap:12px;"),
            Children = [statusHost, sendBtn],
        };

        var panelContent = new Div
        {
            Class = "flex flex-col w-full",
            Style = FormattableString.Invariant(
                $"padding:{FeedbackMorphTokens.PanelPadding:0}px;gap:{FeedbackMorphTokens.RowGap:0}px;"),
            Children = [headerRow, moodBlockRow, fieldRow, actionsRow],
        };

        var panelFace = new Div
        {
            Key = "fm-face-panel",
            Ref = _panelFaceRef,
            Style = BuildFacePositionStyle(fixedWidth: panelWidth, height: null),
            Children = [panelContent],
        };
        panelFace.Attributes["role"] = "dialog";
        panelFace.Attributes["aria-label"] = Title;
        panelFace.Attributes["data-slot"] = "arc-feedback-morph-panel";
        return panelFace;
    }

    private Node BuildSendButton(bool busy, in FeedbackMorphPalette palette)
    {
        var arrowSurface = new DrawingSurface(PaintSendArrowLayer)
        {
            Key = "fm-send-arrow",
            Ref = _sendArrowRef,
            Class = "pointer-events-none shrink-0",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.SmallGlyphSize:0}px;height:{FeedbackMorphTokens.SmallGlyphSize:0}px;"),
        };
        arrowSurface.Attributes["aria-hidden"] = "true";

        var spinnerSurface = new DrawingSurface(PaintSpinnerLayer)
        {
            Key = "fm-send-spinner",
            Ref = _spinnerRef,
            Class = "pointer-events-none shrink-0",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.SmallGlyphSize:0}px;height:{FeedbackMorphTokens.SmallGlyphSize:0}px;"),
        };
        spinnerSurface.Attributes["aria-hidden"] = "true";

        string glyphBox = FormattableString.Invariant(
            $"width:{FeedbackMorphTokens.SmallGlyphSize:0}px;height:{FeedbackMorphTokens.SmallGlyphSize:0}px;flex-shrink:0;");

        // Zero-height invisible sizers guarantee exact max-width of idle & busy labels so button NEVER shifts width
        var idleSizer = new Div
        {
            Class = "flex items-center whitespace-nowrap pointer-events-none select-none",
            Style = FormattableString.Invariant($"height:0;overflow:hidden;visibility:hidden;gap:{FeedbackMorphTokens.SendGlyphGap:0}px;"),
            Children = [new UIText(SendLabel), new Div { Style = glyphBox }],
        };
        idleSizer.Attributes["aria-hidden"] = "true";

        var busySizer = new Div
        {
            Class = "flex items-center whitespace-nowrap pointer-events-none select-none",
            Style = FormattableString.Invariant($"height:0;overflow:hidden;visibility:hidden;gap:{FeedbackMorphTokens.SendGlyphGap:0}px;"),
            Children = [new Div { Style = glyphBox }, new UIText(SendingLabel)],
        };
        busySizer.Attributes["aria-hidden"] = "true";

        var idleLayer = new Div
        {
            Key = "fm-send-idle",
            Ref = _sendIdleRef,
            Class = "flex items-center justify-center whitespace-nowrap",
            Style = FormattableString.Invariant($"position:absolute;inset:0;gap:{FeedbackMorphTokens.SendGlyphGap:0}px;"),
            Children = [new UIText(SendLabel), arrowSurface],
        };

        var busyLayer = new Div
        {
            Key = "fm-send-busy",
            Ref = _sendBusyRef,
            Class = "flex items-center justify-center whitespace-nowrap",
            Style = FormattableString.Invariant($"position:absolute;inset:0;gap:{FeedbackMorphTokens.SendGlyphGap:0}px;visibility:hidden;opacity:0;"),
            Children = [spinnerSurface, new UIText(SendingLabel)],
        };

        var overlay = new Div
        {
            Class = "relative inline-flex flex-col items-center justify-center h-full",
            Children = [idleSizer, busySizer, idleLayer, busyLayer],
        };

        Color bg = _sendHovered && !busy ? palette.AccentStrong : palette.Accent;
        var btn = new UIButton
        {
            Key = "fm-send-btn",
            Ref = _sendBtnRef,
            AriaLabel = busy ? SendingLabel : SendLabel,
            Class = "inline-flex items-center justify-center border-0 select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 shrink-0",
            Style = FormattableString.Invariant(
                $"height:{FeedbackMorphTokens.ActionsHeight:0}px;padding:0 {FeedbackMorphTokens.SendPaddingX:0}px;border-radius:{FeedbackMorphTokens.FieldRadius:0}px;background:{ArcSpecialParts.CssColor(bg)};color:{ArcSpecialParts.CssColor(palette.AccentForeground)};font-size:{FeedbackMorphTokens.LabelFontSize:0}px;font-weight:500;line-height:{FeedbackMorphTokens.LabelLineHeight:0}px;cursor:{(busy ? "wait" : "pointer")};"),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                _sendHovered = true;
                UpdateSendHoverVisuals();
            },
            OnPointerLeave = _ =>
            {
                _sendHovered = false;
                UpdateSendHoverVisuals();
            },
            OnClick = _ => Submit(),
            Children = [overlay],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-feedback-morph-submit";
        btn.Attributes["data-busy"] = busy ? "true" : "false";
        btn.Attributes["data-empty"] = !HasContent ? "true" : "false";
        return btn;
    }

    private Node? BuildStatusNode(FeedbackStatusKind kind, in FeedbackMorphPalette palette)
    {
        switch (kind)
        {
            case FeedbackStatusKind.Counter:
                return BuildRollingCounterNode(palette);

            case FeedbackStatusKind.Hint:
                return new UIText(EmptyHint)
                {
                    Class = "truncate select-none",
                    Style = FormattableString.Invariant(
                        $"font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:{FeedbackMorphTokens.SmallLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.TextSecondary)};"),
                };

            case FeedbackStatusKind.Error:
                var alertGlyph = new DrawingSurface(PaintErrorGlyphLayer)
                {
                    Key = "fm-error-glyph",
                    Ref = _errorGlyphRef,
                    Class = "pointer-events-none shrink-0",
                    Style = FormattableString.Invariant(
                        $"width:{FeedbackMorphTokens.SmallGlyphSize:0}px;height:{FeedbackMorphTokens.SmallGlyphSize:0}px;"),
                };
                alertGlyph.Attributes["aria-hidden"] = "true";
                return new Div
                {
                    Class = "flex items-center min-w-0 w-full",
                    Style = "gap:6px;",
                    Children =
                    [
                        alertGlyph,
                        new UIText(ErrorMessage)
                        {
                            Class = "truncate select-none",
                            Style = FormattableString.Invariant(
                                $"font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:{FeedbackMorphTokens.SmallLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.Danger)};"),
                        },
                    ],
                };

            default:
                return null;
        }
    }

    private Node? BuildStatusOutNode(in FeedbackMorphPalette palette)
    {
        if (string.IsNullOrEmpty(_prevStatusText)) return null;
        Color col = _prevStatusKind switch
        {
            FeedbackStatusKind.Error => palette.Danger,
            FeedbackStatusKind.Hint => palette.TextSecondary,
            _ => palette.TextMuted,
        };
        return new UIText(_prevStatusText)
        {
            Class = "truncate select-none",
            Style = FormattableString.Invariant(
                $"font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:{FeedbackMorphTokens.SmallLineHeight:0}px;color:{ArcSpecialParts.CssColor(col)};"),
        };
    }

    private Node BuildRollingCounterNode(in FeedbackMorphPalette palette)
    {
        int remaining = Math.Max(0, EffectiveMaxLength - _message.Length);
        string numText = remaining.ToString(CultureInfo.InvariantCulture);
        int digitCount = Math.Min(numText.Length, _digitReelRefs.Length);
        string mutedCss = ArcSpecialParts.CssColor(palette.TextMuted);

        var digitCols = new NodeList(digitCount);
        for (int i = 0; i < digitCount; i++)
        {
            int place = digitCount - 1 - i; // 0 = ones, 1 = tens, ...
            var cells = new NodeList(10);
            for (int d = 0; d <= 9; d++)
            {
                cells.Add(new Span(s_digitChars[d])
                {
                    Style = "display:flex;height:16px;align-items:center;justify-content:center;line-height:16px;",
                });
            }

            double val = _anim.DigitValues[place];
            digitCols.Add(new Span
            {
                Key = FormattableString.Invariant($"fm-digit-place-{place}"),
                Style = "display:inline-block;height:16px;overflow:hidden;vertical-align:middle;",
                Children =
                [
                    new Span
                    {
                        Ref = _digitReelRefs[place],
                        Style = FormattableString.Invariant(
                            $"display:flex;flex-direction:column;align-items:center;transform:translateY({-val * 16.0:0.##}px);"),
                        Children = cells,
                    },
                ],
            });
        }

        return new Div
        {
            Class = "inline-flex items-center select-none tabular-nums",
            Style = FormattableString.Invariant(
                $"gap:3px;font-size:{FeedbackMorphTokens.SmallFontSize:0}px;line-height:16px;color:{mutedCss};"),
            Children =
            [
                new Span
                {
                    Class = "inline-flex items-center",
                    Style = "letter-spacing:-0.02em;",
                    Children = digitCols,
                },
                new UIText(RemainingLabel)
                {
                    Style = FormattableString.Invariant($"color:{mutedCss};line-height:16px;"),
                },
            ],
        };
    }

    private Node BuildSentFace(string[] words, in FeedbackMorphPalette palette)
    {
        var mark = new DrawingSurface(PaintSentMarkLayer)
        {
            Key = "fm-sent-mark",
            Ref = _sentMarkRef,
            Class = "pointer-events-none shrink-0",
            Style = FormattableString.Invariant(
                $"width:{FeedbackMorphTokens.SentGlyphSize:0}px;height:{FeedbackMorphTokens.SentGlyphSize:0}px;"),
        };
        mark.Attributes["aria-hidden"] = "true";

        var wordNodes = new NodeList(words.Length);
        for (int i = 0; i < words.Length; i++)
        {
            wordNodes.Add(new Span(words[i])
            {
                Key = FormattableString.Invariant($"fm-sent-word-{i}"),
                Ref = _sentWordRefs[i],
                Class = "inline-block whitespace-nowrap select-none",
                Style = FormattableString.Invariant(
                    $"font-size:{FeedbackMorphTokens.LabelFontSize:0}px;font-weight:500;line-height:{FeedbackMorphTokens.LabelLineHeight:0}px;color:{ArcSpecialParts.CssColor(palette.Foreground)};"),
            });
        }

        var btn = new UIButton
        {
            Key = "fm-sent-btn",
            AriaLabel = SuccessLabel,
            Class = "inline-flex items-center whitespace-nowrap select-none cursor-pointer bg-transparent border-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height:{FeedbackMorphTokens.PillHeight:0}px;padding:0 {FeedbackMorphTokens.SentPaddingRight:0}px 0 {FeedbackMorphTokens.SentPaddingLeft:0}px;gap:{FeedbackMorphTokens.PillGap:0}px;border-radius:9999px;"),
            OnClick = _ => EndSent(animate: true),
            Children =
            [
                mark,
                new Div
                {
                    Class = "inline-flex items-center",
                    Style = FormattableString.Invariant($"gap:{FeedbackMorphTokens.WordGap:0.#}px;"),
                    Children = wordNodes,
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["tabindex"] = "-1";
        btn.Attributes["data-slot"] = "arc-feedback-morph-done";

        var wrap = new Div
        {
            Key = "fm-face-sent",
            Ref = _sentFaceRef,
            Style = BuildFacePositionStyle(fixedWidth: null, height: FeedbackMorphTokens.PillHeight),
            Children = [btn],
        };
        return wrap;
    }

    // ────────────────────────── Interaction Handlers ──────────────────────────

    private void HandleTriggerPointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        if (_currentState != FeedbackMorphState.Closed) return;
        SetTriggerPressed(true);
    }

    private void SetTriggerPressed(bool pressed)
    {
        if (_triggerPressed == pressed) return;
        _triggerPressed = pressed;
        _anim.SetTriggerPressed(pressed, EffectiveMotionLevel);
        ApplyAnimVisuals();
        EnsureFrameLoop();
    }

    private void SetHoveredMood(int idx)
    {
        if (_hoveredMoodIdx == idx) return;
        _hoveredMoodIdx = idx;
        var motion = EffectiveMotionLevel;
        _anim.SyncMoodSelection(FindSelectedMoodIndex(), _hoveredMoodIdx, _moodsRowWidth, motion, animate: true);
        SyncCaption(animate: true);
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void PickMood(int idx, bool focus)
    {
        if (_currentState != FeedbackMorphState.Open) return;
        var moods = EffectiveMoods;
        if (idx < 0 || idx >= moods.Count) return;

        var oldMood = _selectedMood;
        var nextMood = moods[idx];
        var motion = EffectiveMotionLevel;

        if (!ReferenceEquals(oldMood, nextMood))
        {
            _selectedMood = nextMood;
            OnSelectionChanged?.Invoke(oldMood, nextMood);
        }

        if (_statusKind is FeedbackStatusKind.Hint or FeedbackStatusKind.Error)
        {
            _statusKind = FeedbackStatusKind.None;
            SyncStatus(animate: true);
        }

        _anim.SyncMoodSelection(idx, _hoveredMoodIdx, _moodsRowWidth, motion, animate: true);
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, motion, jump: false);
        SyncCaption(animate: true);
        SyncPrompt(animate: true);

        if (focus)
        {
            _pendingFocus = () =>
            {
                if (idx >= 0 && idx < _moodBtnRefs.Count) _moodBtnRefs[idx].Current?.Focus();
            };
        }

        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void HandleMoodKeyDown(KeyEvent e, int index)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None || _currentState != FeedbackMorphState.Open)
        {
            return;
        }
        var moods = EffectiveMoods;
        if (moods.Count == 0) return;

        int next = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => (index + 1) % moods.Count,
            "ArrowLeft" or "ArrowUp" => (index - 1 + moods.Count) % moods.Count,
            "Home" => 0,
            "End" => moods.Count - 1,
            _ => -1,
        };
        if (next < 0) return;

        e.PreventDefault();
        PickMood(next, focus: true);
    }

    private void HandleNoteInput(string rawValue)
    {
        if (_currentState != FeedbackMorphState.Open) return;
        string clamped = ClampMessage(rawValue);
        if (string.Equals(_message, clamped, StringComparison.Ordinal)) return;

        _message = clamped;
        OnMessageChanged?.Invoke(_message);

        if (_statusKind is FeedbackStatusKind.Hint or FeedbackStatusKind.Error)
        {
            _statusKind = FeedbackStatusKind.None;
        }

        var motion = EffectiveMotionLevel;
        _anim.SyncBusyAndEmpty(busy: false, empty: !HasContent, motion, jump: false);
        _anim.SyncRemainingCounter(EffectiveMaxLength - _message.Length, motion);
        SyncStatus(animate: true);
        ApplyAnimVisuals();
        EnsureFrameLoop();
        BumpDiscreteUi();
    }

    private void HandleNoteFocus(bool focused)
    {
        if (_noteFocused == focused) return;
        _noteFocused = focused;
        if (_rowFieldRef.Current is { } el)
        {
            var tokens = ArcThemeManager.PeekTokens();
            el.SetStyleOverride("border-color", ArcSpecialParts.CssColor(focused ? tokens.BorderStrong : tokens.BorderSubtle));
        }
    }

    private void HandleNoteKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal)
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            e.PreventDefault();
            Submit();
        }
    }

    private void HandleLocalKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && e.Modifiers == KeyModifiers.None)
        {
            var st = _currentState;
            if (st is FeedbackMorphState.Open or FeedbackMorphState.Sending or FeedbackMorphState.Sent)
            {
                e.PreventDefault();
                CloseCore(returnFocus: true);
            }
        }
    }

    private void UpdateCloseHoverVisuals()
    {
        var pal = FeedbackMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        if (_closeBtnRef.Current is { } el)
        {
            el.SetStyleOverride("background-color", _closeHovered ? ArcSpecialParts.CssColor(pal.HighlightFill) : "transparent");
        }
        (_closeGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void UpdateSendHoverVisuals()
    {
        if (_sendBtnRef.Current is { } el)
        {
            var pal = FeedbackMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
            bool busy = _currentState == FeedbackMorphState.Sending;
            el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(_sendHovered && !busy ? pal.AccentStrong : pal.Accent));
        }
    }

    // ────────────────────────── Root Input Subscriptions (Outside Press + Escape) ──────────────────────────

    private void SyncRootSubscriptions(bool watch)
    {
        var root = Root;
        if (!watch || root is null)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root)) return;

        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        _subscribedRoot.Input.PreviewKeyDown += OnRootPreviewKeyDown;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!CloseOnOutsideClick) return;
        var st = _currentState;
        if (st is not (FeedbackMorphState.Open or FeedbackMorphState.Sending)) return;
        if (IsInsideElement(e.Target, _rootRef.Current)) return;
        CloseCore(returnFocus: false);
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && e.Modifiers == KeyModifiers.None)
        {
            var st = _currentState;
            if (st is FeedbackMorphState.Open or FeedbackMorphState.Sending or FeedbackMorphState.Sent)
            {
                e.PreventDefault();
                CloseCore(returnFocus: true);
            }
        }
    }

    // ────────────────────────── BlurSwap Snapshot Helpers ──────────────────────────

    private string ResolveCaptionText(IReadOnlyList<FeedbackMood> moods)
    {
        if (_hoveredMoodIdx >= 0 && _hoveredMoodIdx < moods.Count)
        {
            return moods[_hoveredMoodIdx].DisplayLabel;
        }
        if (_selectedMood is not null)
        {
            return _selectedMood.DisplayLabel;
        }
        return CaptionHint;
    }

    private string ResolvePromptText() => _selectedMood?.Prompt ?? Placeholder;

    private FeedbackStatusKind EffectiveStatusKind()
    {
        if (_statusKind != FeedbackStatusKind.None) return _statusKind;
        return _message.Length > 0 ? FeedbackStatusKind.Counter : FeedbackStatusKind.None;
    }

    private void SyncCaption(bool animate)
    {
        var moods = EffectiveMoods;
        string next = ResolveCaptionText(moods);
        bool nextNamed = (_hoveredMoodIdx >= 0 && _hoveredMoodIdx < moods.Count) || _selectedMood is not null;
        if (string.Equals(_currentCaption, next, StringComparison.Ordinal) && _currentCaptionNamed == nextNamed)
        {
            return;
        }
        _prevCaption = _currentCaption;
        _prevCaptionNamed = _currentCaptionNamed;
        _currentCaption = next;
        _currentCaptionNamed = nextNamed;

        if (animate)
        {
            _anim.CaptionSwap.Trigger(EffectiveMotionLevel, !string.IsNullOrEmpty(_prevCaption));
        }
        else
        {
            _anim.CaptionSwap.JumpRest();
        }
    }

    private void SyncPrompt(bool animate)
    {
        string next = ResolvePromptText();
        if (string.Equals(_currentPrompt, next, StringComparison.Ordinal))
        {
            return;
        }
        _prevPrompt = _currentPrompt;
        _currentPrompt = next;

        if (animate && string.IsNullOrEmpty(_message))
        {
            _anim.PromptSwap.Trigger(EffectiveMotionLevel, !string.IsNullOrEmpty(_prevPrompt));
        }
        else
        {
            _anim.PromptSwap.JumpRest();
        }
    }

    private FeedbackStatusKind _lastAppliedStatusKind = FeedbackStatusKind.None;

    private void SyncStatus(bool animate)
    {
        var nextKind = EffectiveStatusKind();
        if (nextKind == _lastAppliedStatusKind) return;

        _prevStatusKind = _lastAppliedStatusKind;
        _prevStatusText = _prevStatusKind switch
        {
            FeedbackStatusKind.Hint => EmptyHint,
            FeedbackStatusKind.Error => ErrorMessage,
            FeedbackStatusKind.Counter => FormattableString.Invariant($"{Math.Max(0, EffectiveMaxLength - _message.Length)} {RemainingLabel}"),
            _ => string.Empty,
        };
        _lastAppliedStatusKind = nextKind;

        if (animate)
        {
            _anim.StatusSwap.Trigger(EffectiveMotionLevel, !string.IsNullOrEmpty(_prevStatusText));
        }
        else
        {
            _anim.StatusSwap.JumpRest();
        }
    }

    // ────────────────────────── 60fps Imperative Animation Loop ──────────────────────────

    private void EnsureFrameLoop()
    {
        if (_frameTimer is not null || !_anim.HasActiveMotion || Root?.Clock is null)
        {
            return;
        }
        _lastFrameTime = Root.Clock.Now;
        _hasLastFrameTime = true;
        _frameTimer = Root.Clock.Schedule(s_frameInterval, TickFrame);
    }

    private void StopFrameLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastFrameTime = false;
    }

    private void TickFrame()
    {
        _frameTimer = null;
        if (!IsMounted) return;

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasLastFrameTime)
            {
                dt = Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, MaxFrameStep);
            }
            _lastFrameTime = now;
            _hasLastFrameTime = true;
        }

        bool keepGoing = _anim.Step(dt);
        ApplyAnimVisuals();

        if (keepGoing || _anim.HasActiveMotion)
        {
            _frameTimer = Root?.Clock?.Schedule(s_frameInterval, TickFrame);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void ApplyAnimVisuals()
    {
        // 1. Surface rect anchored on trigger + press scale + stage clip
        if (_surfaceRef.Current is { } surfEl)
        {
            double w = Math.Max(20.0, _anim.SurfaceWidth);
            double h = Math.Max(20.0, _anim.SurfaceHeight);
            var rect = FeedbackMorphTokens.PlaceSurface(new Size((float)w, (float)h), _anchorSize, Side, Align);

            surfEl.SetStyleOverride("left", FormattableString.Invariant($"{rect.X:0.##}px"));
            surfEl.SetStyleOverride("top", FormattableString.Invariant($"{rect.Y:0.##}px"));
            surfEl.SetStyleOverride("width", FormattableString.Invariant($"{rect.Width:0.##}px"));
            surfEl.SetStyleOverride("height", FormattableString.Invariant($"{rect.Height:0.##}px"));
            surfEl.SetStyleOverride("z-index", _currentState == FeedbackMorphState.Closed && !_anim.ShouldClipStage ? "1" : "30");
            surfEl.SetStyleOverride(
                "transform",
                Math.Abs(_anim.PressScale - 1.0) > 0.0005
                    ? FormattableString.Invariant($"scale({_anim.PressScale:0.####})")
                    : null);
        }

        if (_stageRef.Current is { } stageEl)
        {
            bool clip = _anim.ShouldClipStage;
            if (clip)
            {
                double r = Math.Min(FeedbackMorphTokens.SurfaceCornerRadius, Math.Min(_anim.SurfaceWidth, _anim.SurfaceHeight) * 0.5);
                stageEl.SetStyleOverride("overflow", "hidden");
                stageEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{r:0.##}px"));
            }
            else
            {
                stageEl.SetStyleOverride("overflow", "visible");
                stageEl.SetStyleOverride("border-radius", null);
            }
        }

        // 2. Three faces (opacity, scale, blur, visibility, pointer-events)
        ApplyFaceChannel(_triggerFaceRef.Current, _anim.TriggerFace);
        ApplyFaceChannel(_panelFaceRef.Current, _anim.PanelFace);
        ApplyFaceChannel(_sentFaceRef.Current, _anim.SentFace);

        // 3. Panel 4 staggered rows
        ApplyRowChannel(_rowHeaderRef.Current, _anim.Rows[0]);
        ApplyRowChannel(_rowMoodBlockRef.Current, _anim.Rows[1]);
        ApplyRowChannel(_rowFieldRef.Current, _anim.Rows[2]);
        ApplyRowChannel(_rowActionsRef.Current, _anim.Rows[3]);

        // 4. Mood empty-send horizontal nudge & busy opacity
        if (_moodNudgeRef.Current is { } nudgeEl)
        {
            nudgeEl.SetStyleOverride(
                "transform",
                Math.Abs(_anim.NudgeX) > 0.04
                    ? FormattableString.Invariant($"translateX({_anim.NudgeX:0.##}px)")
                    : null);
        }

        if (_moodsRowRef.Current is { } moodsRowEl)
        {
            moodsRowEl.SetStyleOverride(
                "opacity",
                _anim.MoodsRowOpacity < 0.999
                    ? _anim.MoodsRowOpacity.ToString("0.###", CultureInfo.InvariantCulture)
                    : null);
            moodsRowEl.SetStyleOverride("pointer-events", _anim.IsBusy ? "none" : "auto");
        }

        // 5. Send button opacity & idle/busy vertical blur-swap
        if (_sendBtnRef.Current is { } sendEl)
        {
            sendEl.SetStyleOverride(
                "opacity",
                _anim.SendOpacity < 0.999
                    ? _anim.SendOpacity.ToString("0.###", CultureInfo.InvariantCulture)
                    : null);
        }

        if (_sendIdleRef.Current is { } idleEl && _sendBusyRef.Current is { } busyEl)
        {
            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
            double bOp = Math.Clamp(_anim.BusyOpacity, 0.0, 1.0);
            double bDrift = Math.Clamp(_anim.BusyDrift, 0.0, 1.0);
            double iOp = Math.Clamp(1.0 - bOp, 0.0, 1.0);

            idleEl.SetStyleOverride("opacity", iOp.ToString("0.###", CultureInfo.InvariantCulture));
            idleEl.SetStyleOverride("visibility", iOp <= 0.002 ? "hidden" : "visible");
            if (full)
            {
                double iy = -FeedbackMorphTokens.SendSwapOffsetPx * bDrift;
                double ib = FeedbackMorphTokens.SendSwapBlurPx * bOp;
                idleEl.SetStyleOverride("transform", Math.Abs(iy) > 0.04 ? FormattableString.Invariant($"translateY({iy:0.##}px)") : null);
                idleEl.SetStyleOverride("filter", ib > 0.05 ? FormattableString.Invariant($"blur({ib:0.##}px)") : null);
            }
            else
            {
                idleEl.SetStyleOverride("transform", null);
                idleEl.SetStyleOverride("filter", null);
            }

            busyEl.SetStyleOverride("opacity", bOp.ToString("0.###", CultureInfo.InvariantCulture));
            busyEl.SetStyleOverride("visibility", bOp <= 0.002 ? "hidden" : "visible");
            if (full)
            {
                double by = FeedbackMorphTokens.SendSwapOffsetPx * (1.0 - bDrift);
                double bb = FeedbackMorphTokens.SendSwapBlurPx * (1.0 - bOp);
                busyEl.SetStyleOverride("transform", Math.Abs(by) > 0.04 ? FormattableString.Invariant($"translateY({by:0.##}px)") : null);
                busyEl.SetStyleOverride("filter", bb > 0.05 ? FormattableString.Invariant($"blur({bb:0.##}px)") : null);
            }
            else
            {
                busyEl.SetStyleOverride("transform", null);
                busyEl.SetStyleOverride("filter", null);
            }
        }

        // 6. BlurSwap layers (Caption, Prompt, Status)
        ApplyBlurSwap(_captionInRef.Current, _captionOutRef.Current, _anim.CaptionSwap);
        if (_promptWrapRef.Current is { } pw)
        {
            pw.SetStyleOverride("visibility", string.IsNullOrEmpty(_message) ? "visible" : "hidden");
        }
        ApplyBlurSwap(_promptInRef.Current, _promptOutRef.Current, _anim.PromptSwap);
        ApplyBlurSwap(_statusInRef.Current, _statusOutRef.Current, _anim.StatusSwap);

        // 7. Rolling digit reels
        for (int i = 0; i < _digitReelRefs.Length; i++)
        {
            if (_digitReelRefs[i].Current is { } reelEl)
            {
                reelEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({-_anim.DigitValues[i] * 16.0:0.##}px)"));
            }
        }

        // 8. Sent word-by-word rises
        for (int i = 0; i < _sentWordRefs.Count && i < _anim.SentWords.Count; i++)
        {
            if (_sentWordRefs[i].Current is not { } wordEl) continue;
            var wch = _anim.SentWords[i];
            wordEl.SetStyleOverride("opacity", wch.Opacity < 0.999 ? wch.Opacity.ToString("0.###", CultureInfo.InvariantCulture) : null);
            wordEl.SetStyleOverride("transform", Math.Abs(wch.Y) > 0.04 ? FormattableString.Invariant($"translateY({wch.Y:0.##}px)") : null);
            wordEl.SetStyleOverride("filter", wch.Blur > 0.05 ? FormattableString.Invariant($"blur({wch.Blur:0.##}px)") : null);
        }

        // 9. Repaint DrawingSurfaces (zero DOM rebuilds)
        (_surfacePaintRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_moodHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        for (int i = 0; i < _moodFaceRefs.Count; i++)
        {
            (_moodFaceRefs[i].Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_anim.IsBusy || _anim.BusyOpacity > 0.01)
        {
            (_spinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_anim.SentFace.Visible)
        {
            (_sentMarkRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void ApplyFaceChannel(Element? faceEl, FeedbackMorphMotionEngine.FaceChannel f)
    {
        if (faceEl is null) return;

        ApplyFaceAnchorOrigin(faceEl);
        if (!f.Visible)
        {
            faceEl.SetStyleOverride("visibility", "hidden");
            faceEl.SetStyleOverride("opacity", "0");
            faceEl.SetStyleOverride("pointer-events", "none");
            faceEl.SetStyleOverride("transform", null);
            faceEl.SetStyleOverride("filter", null);
            return;
        }

        faceEl.SetStyleOverride("visibility", "visible");
        faceEl.SetStyleOverride("opacity", Math.Clamp(f.Opacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
        faceEl.SetStyleOverride("pointer-events", f.Active ? "auto" : "none");
        faceEl.SetStyleOverride(
            "transform",
            Math.Abs(f.Scale - 1.0) > 0.0008
                ? FormattableString.Invariant($"scale({f.Scale:0.####})")
                : null);
        faceEl.SetStyleOverride(
            "filter",
            f.Blur > 0.05 ? FormattableString.Invariant($"blur({f.Blur:0.##}px)") : null);
    }

    private static void ApplyRowChannel(Element? rowEl, FeedbackMorphMotionEngine.RowStaggerChannel r)
    {
        if (rowEl is null) return;
        rowEl.SetStyleOverride("opacity", r.Opacity < 0.999 ? r.Opacity.ToString("0.###", CultureInfo.InvariantCulture) : null);
        rowEl.SetStyleOverride("transform", Math.Abs(r.Y) > 0.04 ? FormattableString.Invariant($"translateY({r.Y:0.##}px)") : null);
        rowEl.SetStyleOverride("filter", r.Blur > 0.05 ? FormattableString.Invariant($"blur({r.Blur:0.##}px)") : null);
    }

    private static void ApplyBlurSwap(Element? inEl, Element? outEl, FeedbackMorphMotionEngine.BlurSwapChannel ch)
    {
        if (inEl is not null)
        {
            inEl.SetStyleOverride("opacity", ch.InOpacity < 0.999 ? ch.InOpacity.ToString("0.###", CultureInfo.InvariantCulture) : null);
            inEl.SetStyleOverride("transform", Math.Abs(ch.InY) > 0.04 ? FormattableString.Invariant($"translateY({ch.InY:0.##}px)") : null);
            inEl.SetStyleOverride("filter", ch.InBlur > 0.05 ? FormattableString.Invariant($"blur({ch.InBlur:0.##}px)") : null);
        }
        if (outEl is not null)
        {
            if (!ch.OutVisible)
            {
                outEl.SetStyleOverride("visibility", "hidden");
                outEl.SetStyleOverride("opacity", "0");
                outEl.SetStyleOverride("transform", null);
                outEl.SetStyleOverride("filter", null);
            }
            else
            {
                outEl.SetStyleOverride("visibility", "visible");
                outEl.SetStyleOverride("opacity", ch.OutOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                outEl.SetStyleOverride("transform", Math.Abs(ch.OutY) > 0.04 ? FormattableString.Invariant($"translateY({ch.OutY:0.##}px)") : null);
                outEl.SetStyleOverride("filter", ch.OutBlur > 0.05 ? FormattableString.Invariant($"blur({ch.OutBlur:0.##}px)") : null);
            }
        }
    }

    // ────────────────────────── DrawingSurface Paint Callbacks ──────────────────────────

    private void PaintSurfaceLayer(DrawingSurfacePaintContext ctx)
    {
        var pal = FeedbackMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        FeedbackMorphPainter.PaintSurface(
            ctx.DrawingContext,
            ctx.ContentBox,
            pal,
            _anim.ShadowFromState,
            _anim.ShadowToState,
            _anim.ShadowProgress);
    }

    private void PaintTriggerGlyphLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        FeedbackMorphPainter.PaintBubbleGlyph(ctx.DrawingContext, ctx.ContentBox, tokens.TextSecondary);
    }

    private void PaintCloseGlyphLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        FeedbackMorphPainter.PaintCloseGlyph(ctx.DrawingContext, ctx.ContentBox, _closeHovered ? tokens.Foreground : tokens.TextSecondary);
    }

    private void PaintMoodHighlightLayer(DrawingSurfacePaintContext ctx)
    {
        var pal = FeedbackMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        FeedbackMorphPainter.PaintMoodHighlight(ctx.DrawingContext, ctx.ContentBox, _anim.HighlightX, _anim.HighlightOpacity, pal);
    }

    private void PaintMoodFaceLayer(DrawingSurfacePaintContext ctx, int index)
    {
        var moods = EffectiveMoods;
        if (index < 0 || index >= moods.Count || index >= _anim.Moods.Count) return;
        var mood = moods[index];
        var ch = _anim.Moods[index];
        var tokens = ArcThemeManager.PeekTokens();
        Color ink = ch.Emphasis <= 0.001
            ? tokens.TextSecondary
            : ch.Emphasis >= 0.999
                ? tokens.Foreground
                : Oklch.MixOklab(tokens.TextSecondary, tokens.Foreground, ch.Emphasis);
        FeedbackMorphPainter.PaintMoodFace(
            ctx.DrawingContext,
            ctx.ContentBox,
            mood.Face,
            mood.GlyphPath,
            ch.EffectiveScale,
            ch.EnterOpacity,
            ink);
    }

    private void PaintSendArrowLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        FeedbackMorphPainter.PaintSendArrow(ctx.DrawingContext, ctx.ContentBox, tokens.AccentForeground);
    }

    private void PaintSpinnerLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        FeedbackMorphPainter.PaintSpinner(ctx.DrawingContext, ctx.ContentBox, _anim.SpinnerAngleRad, tokens.AccentForeground);
    }

    private void PaintErrorGlyphLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        FeedbackMorphPainter.PaintErrorGlyph(ctx.DrawingContext, ctx.ContentBox, tokens.Danger);
    }

    private void PaintSentMarkLayer(DrawingSurfacePaintContext ctx)
    {
        var pal = FeedbackMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        FeedbackMorphPainter.PaintSentMark(ctx.DrawingContext, ctx.ContentBox, _anim.RingProgress, _anim.CheckProgress, pal);
    }

    // ────────────────────────── Layout, Geometry & Focus Helpers ──────────────────────────

    private string BuildSurfaceBaseStyle()
    {
        var rect = FeedbackMorphTokens.PlaceSurface(
            new Size((float)_anim.SurfaceWidth, (float)_anim.SurfaceHeight),
            _anchorSize,
            Side,
            Align);
        return FormattableString.Invariant(
            $"position:absolute;z-index:1;left:{rect.X:0.##}px;top:{rect.Y:0.##}px;width:{rect.Width:0.##}px;height:{rect.Height:0.##}px;transform-origin:50% 50%;overflow:visible;");
    }

    private string BuildFacePositionStyle(double? fixedWidth, double? height)
    {
        string originX = Align switch
        {
            FeedbackMorphAlign.Start => "0%",
            FeedbackMorphAlign.End => "100%",
            _ => "50%",
        };
        string originY = Side == FeedbackMorphSide.Top ? "100%" : "0%";
        string posX = Align switch
        {
            FeedbackMorphAlign.Start => "left:0;",
            FeedbackMorphAlign.End => "right:0;",
            _ => "left:50%;",
        };
        string posY = Side == FeedbackMorphSide.Top ? "bottom:0;" : "top:0;";
        string wCss = fixedWidth.HasValue ? FormattableString.Invariant($"width:{fixedWidth.Value:0.##}px;") : "";
        string hCss = height.HasValue ? FormattableString.Invariant($"height:{height.Value:0.##}px;") : "";
        return FormattableString.Invariant(
            $"position:absolute;{posX}{posY}{wCss}{hCss}transform-origin:{originX} {originY};");
    }

    private void ApplyFaceAnchorOrigin(Element faceEl)
    {
        string originX = Align switch
        {
            FeedbackMorphAlign.Start => "0%",
            FeedbackMorphAlign.End => "100%",
            _ => "50%",
        };
        string originY = Side == FeedbackMorphSide.Top ? "100%" : "0%";
        faceEl.SetStyleOverride("transform-origin", FormattableString.Invariant($"{originX} {originY}"));

        // Keep horizontal centering aligned cleanly inside the morphing surface without colliding with scale()
        if (Align == FeedbackMorphAlign.Center)
        {
            double faceW = ReferenceEquals(faceEl, _panelFaceRef.Current)
                ? _panelSize.Width
                : ReferenceEquals(faceEl, _sentFaceRef.Current)
                    ? _sentSize.Width
                    : _anchorSize.Width;
            double left = (_anim.SurfaceWidth - faceW) * 0.5;
            faceEl.SetStyleOverride("left", FormattableString.Invariant($"{left:0.##}px"));
            faceEl.SetStyleOverride("right", null);
        }
        else if (Align == FeedbackMorphAlign.Start)
        {
            faceEl.SetStyleOverride("left", "0px");
            faceEl.SetStyleOverride("right", null);
        }
        else
        {
            faceEl.SetStyleOverride("left", null);
            faceEl.SetStyleOverride("right", "0px");
        }

        if (Side == FeedbackMorphSide.Top)
        {
            faceEl.SetStyleOverride("top", null);
            faceEl.SetStyleOverride("bottom", "0px");
        }
        else
        {
            faceEl.SetStyleOverride("top", "0px");
            faceEl.SetStyleOverride("bottom", null);
        }
    }

    private bool MeasureFaces()
    {
        bool changed = false;

        if (TryMeasure(_rootRef.Current, out var rootRect) && rootRect.Width > 10f && rootRect.Height > 10f)
        {
            if (MathF.Abs(_anchorSize.Width - rootRect.Width) > 0.5f || MathF.Abs(_anchorSize.Height - rootRect.Height) > 0.5f)
            {
                _anchorSize = new Size(rootRect.Width, rootRect.Height);
                changed = true;
            }
        }
        else if (TryMeasure(_triggerBtnRef.Current, out var trigRect) && trigRect.Width > 10f && trigRect.Height > 10f)
        {
            if (MathF.Abs(_anchorSize.Width - trigRect.Width) > 0.5f || MathF.Abs(_anchorSize.Height - trigRect.Height) > 0.5f)
            {
                _anchorSize = new Size(trigRect.Width, trigRect.Height);
                changed = true;
            }
        }

        if (TryMeasure(_panelFaceRef.Current, out var panelRect) && panelRect.Width > 40f && panelRect.Height > 60f)
        {
            if (MathF.Abs(_panelSize.Width - panelRect.Width) > 0.5f || MathF.Abs(_panelSize.Height - panelRect.Height) > 0.5f)
            {
                _panelSize = new Size(panelRect.Width, panelRect.Height);
                changed = true;
            }
        }

        if (TryMeasure(_sentFaceRef.Current, out var sentRect) && sentRect.Width > 40f && sentRect.Height > 10f)
        {
            if (MathF.Abs(_sentSize.Width - sentRect.Width) > 0.5f || MathF.Abs(_sentSize.Height - sentRect.Height) > 0.5f)
            {
                _sentSize = new Size(sentRect.Width, sentRect.Height);
                changed = true;
            }
        }

        if (TryMeasure(_moodsRowRef.Current, out var rowRect) && rowRect.Width > 40f)
        {
            if (Math.Abs(_moodsRowWidth - rowRect.Width) > 0.5)
            {
                _moodsRowWidth = rowRect.Width;
                changed = true;
            }
        }

        return changed;
    }

    private static bool TryMeasure(Element? el, out Rect rect)
    {
        if (el is { IsAttached: true })
        {
            rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
            {
                rect = el.GetBoundingClientRect();
            }
            return rect.IsFinite && rect.Width > 0f && rect.Height > 0f;
        }
        rect = default;
        return false;
    }

    private double ResolvePanelWidth()
    {
        double w = FeedbackMorphTokens.PanelWidth;
        if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 0f)
            {
                double capped = vp.Width - 2.0 * FeedbackMorphTokens.ViewportMargin;
                if (capped > 120.0)
                {
                    w = Math.Min(w, capped);
                }
            }
        }
        return w;
    }

    private Size TargetSizeFor(FeedbackMorphState state) => state switch
    {
        FeedbackMorphState.Open or FeedbackMorphState.Sending => _panelSize,
        FeedbackMorphState.Sent => _sentSize,
        _ => _anchorSize,
    };

    private static float EstimateTriggerWidth(string label)
    {
        int len = string.IsNullOrEmpty(label) ? 0 : label.Length;
        return (float)(FeedbackMorphTokens.PillPaddingLeft + FeedbackMorphTokens.PillGlyphSize + FeedbackMorphTokens.PillGap + len * 7.2 + FeedbackMorphTokens.PillPaddingRight);
    }

    private static float EstimateSentWidth(string label)
    {
        int len = string.IsNullOrEmpty(label) ? 0 : label.Length;
        return (float)(FeedbackMorphTokens.SentPaddingLeft + FeedbackMorphTokens.SentGlyphSize + FeedbackMorphTokens.PillGap + len * 7.0 + FeedbackMorphTokens.SentPaddingRight);
    }

    private int FindSelectedMoodIndex() => FindSelectedMoodIndex(EffectiveMoods);

    private int FindSelectedMoodIndex(IReadOnlyList<FeedbackMood> moods)
    {
        if (_selectedMood is null) return -1;
        for (int i = 0; i < moods.Count; i++)
        {
            if (ReferenceEquals(moods[i], _selectedMood) || string.Equals(moods[i].Id, _selectedMood.Id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private string ClampMessage(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        int max = EffectiveMaxLength;
        return raw.Length > max ? raw.Substring(0, max) : raw;
    }

    private void FocusFirstMoodOrNote()
    {
        if (_currentState != FeedbackMorphState.Open) return;
        int idx = FindSelectedMoodIndex();
        if (idx < 0) idx = 0;
        if (idx < _moodBtnRefs.Count && _moodBtnRefs[idx].Current is { } moodEl)
        {
            moodEl.Focus();
            return;
        }
        _noteRef.Current?.Focus();
    }

    private void RunPendingFocus()
    {
        if (_pendingFocus is { } action)
        {
            _pendingFocus = null;
            action();
        }
    }

    private bool IsFocusInside()
    {
        var focused = Root?.FocusManager.FocusedElement;
        return focused is not null && IsInsideElement(focused, _rootRef.Current);
    }

    private static bool IsInsideElement(Element? candidate, Element? container)
    {
        if (candidate is null || container is null) return false;
        for (Element? cur = candidate; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, container)) return true;
        }
        return false;
    }

    private static string[] SplitWords(string? text)
        => string.IsNullOrWhiteSpace(text)
            ? Array.Empty<string>()
            : text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static void EnsureRefList(List<Ref<Element>> list, int count)
    {
        while (list.Count < count) list.Add(new Ref<Element>());
        if (list.Count > count) list.RemoveRange(count, list.Count - count);
    }

    private static string StateSlug(FeedbackMorphState state) => state switch
    {
        FeedbackMorphState.Open => "open",
        FeedbackMorphState.Sending => "sending",
        FeedbackMorphState.Sent => "sent",
        _ => "closed",
    };
}
