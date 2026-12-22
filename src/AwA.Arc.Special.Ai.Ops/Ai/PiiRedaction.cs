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
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Privacy-preserving AI guardrail &amp; PII redaction workbench (1:1 port of official <c>TKCode.Arc.PiiRedaction</c>)
/// rebuilt on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with
/// strictly zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Zero-reflection <c>[GeneratedRegex]</c> <see cref="PiiRedactor"/> detecting names (explicit + introductions),
///     emails, phone numbers, Luhn-valid payment cards, SSNs, API keys, and IPv4 addresses.</item>
///   <item>Interactive category filter cells (<c>Name</c>, <c>Email</c>, <c>Phone</c>, <c>Card</c>, plus <c>SSN</c>,
///     <c>API Key</c>, <c>IP</c>) that toggle detection per category in place with rolling redacted-count badge.</item>
///   <item>Staggered 120 ms scan mark tinting, colored <c>[TOKEN]</c> pills or animated black-bar / <c>[REDACTED]</c>
///     wipe-over, crossfading <c>Show original</c> switch, and click-to-temporarily-peek individual redacted spans.</item>
///   <item>3-node <c>You → PII guard → Model</c> flow strip with 460 ms ease-in-out travelling dots, 3–6 word chunked
///     streaming reply with 160 ms per-chunk fades, and local value restoration with colored mark highlights.</item>
///   <item>Copy redacted prompt → Check spring morph, <see cref="AutoPlay"/> loop, Light/Dark OKLCH palette,
///     and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class PiiRedaction : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly PiiRedactionSimulation s_defaultSimulation = PiiRedactionSimulation.CreateDefault();

    private static readonly PiiType[] s_allTypes =
    [
        PiiType.Name,
        PiiType.Email,
        PiiType.Phone,
        PiiType.Card,
        PiiType.Ssn,
        PiiType.ApiKey,
        PiiType.IpAddress,
    ];

    // Structural refs (0 DOM rebuilds across all interactions and animation frames)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _countBadgeSurfaceRef = new();
    private readonly Ref<Element> _simulatedTagRef = new();
    private readonly Ref<Element> _messageLabelSurfaceRef = new();
    private readonly Ref<Element> _toggleBtnRef = new();
    private readonly Ref<Element> _toggleSurfaceRef = new();
    private readonly Ref<Element> _messageBoxRef = new();
    private readonly Ref<Element> _editorWrapRef = new();
    private readonly Ref<Element> _editorRef = new();
    private readonly Ref<Element> _messageSurfaceRef = new();
    private readonly Ref<Element> _cellsWrapRef = new();
    private readonly Ref<Element>[] _cellBtnRefs = [new(), new(), new(), new(), new(), new(), new()];
    private readonly Ref<Element>[] _cellSurfaceRefs = [new(), new(), new(), new(), new(), new(), new()];
    private readonly Ref<Element> _flowSurfaceRef = new();
    private readonly Ref<Element> _replyBoxRef = new();
    private readonly Ref<Element> _replyModelTextRef = new();
    private readonly Ref<Element> _replySurfaceRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _copyBtnRef = new();
    private readonly Ref<Element> _copySurfaceRef = new();
    private readonly Ref<Element> _resetBtnRef = new();
    private readonly Ref<Element> _primaryBtnRef = new();
    private readonly Ref<Element> _primarySurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained visual engines
    private readonly PiiRedactionCountBadgeEngine _countBadge = new();
    private readonly PiiRedactionLabelEngine _messageLabel = new();
    private readonly PiiRedactionSwitchEngine _showOriginalSwitch = new();
    private readonly PiiRedactionMessageEngine _messageEngine = new();
    private readonly PiiRedactionCellEngine[] _cellEngines =
    [
        new(), new(), new(), new(), new(), new(), new(),
    ];
    private readonly PiiRedactionFlowEngine _flowEngine = new();
    private readonly PiiRedactionReplyEngine _replyEngine = new();
    private readonly PiiRedactionStatusEngine _statusEngine = new();
    private readonly PiiRedactionCopyEngine _copyEngine = new();
    private readonly PiiRedactionPrimaryButtonEngine _primaryEngine = new();

    // Runtime state (zero State<T> -> strictly 0 per-frame DOM rebuilds)
    private readonly HashSet<PiiType> _enabledTypes =
    [
        PiiType.Name,
        PiiType.Email,
        PiiType.Phone,
        PiiType.Card,
        PiiType.Ssn,
        PiiType.ApiKey,
        PiiType.IpAddress,
    ];
    private readonly PiiRedactionCellState[] _cellStates = new PiiRedactionCellState[PiiRedactor.TypeCount];

    private string _message = string.Empty;
    private bool _showOriginal;
    private PiiMaskStyle _maskStyle = PiiMaskStyle.Token;
    private PiiRedactionPhase _phase = PiiRedactionPhase.Redacted;
    private PiiRedactionResult? _result;
    private string? _rawReply;
    private string? _restoredReply;
    private List<PiiRestoredRange> _restoredRanges = [];
    private string? _error;
    private PiiRedactionStep _failedStep;
    private bool _stopped;
    private bool _tookOver;
    private bool _isNarrow;
    private bool _isCompact;
    private double? _containerWidthOverride;
    private bool _initialized;

    // Deterministic UIClock-driven sequence state
    private enum FlowStage
    {
        None = 0,
        ScanStagger = 1,
        ScanFinalWait = 2,
        SendHopOut = 3,
        SendGuardHold = 4,
        SendHopIn = 5,
        ThinkingWait = 6,
        StreamHopIn = 7,
        StreamChunks = 8,
        StreamFinalFade = 9,
        RestoreHold = 10,
        RestoreHopOut = 11,
        AutoPlayLead = 12,
        AutoPlayBeat = 13,
        AutoPlayRest = 14,
    }

    private FlowStage _stage = FlowStage.None;
    private double _stageElapsed;
    private int _scanEntityIndex;
    private int _streamChunkIndex;
    private int _runId;
    private CancellationTokenSource? _asyncCts;

    private IDisposable? _frameTimer;
    private Action<ArcThemeState>? _onThemeChanged;
    private TimeSpan _lastTick;
    private bool _hasLastTick;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>Initial user message to scan and redact. Null uses <see cref="Simulation"/> or the default preset.</summary>
    public string? Message { get; set; }

    /// <summary>Known customer/user names to flag in addition to built-in detectors.</summary>
    public IReadOnlyList<string>? Names { get; set; }

    /// <summary>Custom async detector replacing the built-in <see cref="PiiRedactor"/>.</summary>
    public Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>? Detector { get; set; }

    /// <summary>Custom async model sender receiving the safe prompt and returning a raw reply with placeholders.</summary>
    public Func<string, CancellationToken, Task<string>>? Sender { get; set; }

    /// <summary>Model name shown on the flow strip and above the reply.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Allows editing the message inline before a scan.</summary>
    public bool IsEditable { get; set; } = true;

    /// <summary>Initial state of the Show original / Masked toggle.</summary>
    public bool ShowOriginal { get; set; }

    /// <summary>Pre-authored simulation played when <see cref="Message"/> / <see cref="Sender"/> are not supplied.</summary>
    public PiiRedactionSimulation? Simulation { get; set; }

    /// <summary>
    /// Automatically loops Scan → Send → Stream → Restore → Reset under <c>Full</c> motion until user interaction.
    /// Defaults to false unless explicitly enabled.
    /// </summary>
    public bool AutoPlay { get; set; }

    /// <summary>
    /// Optional initial workflow phase. Null defaults to <see cref="PiiRedactionPhase.Idle"/> when
    /// <see cref="AutoPlay"/> is true or the message is empty, and <see cref="PiiRedactionPhase.Redacted"/> otherwise.
    /// </summary>
    public PiiRedactionPhase? InitialPhase { get; set; }

    /// <summary>Visual mask style for redacted spans (<see cref="PiiMaskStyle.Token"/> or <see cref="PiiMaskStyle.BlackBar"/>).</summary>
    public PiiMaskStyle MaskStyle { get; set; } = PiiMaskStyle.Token;

    /// <summary>Whether to show the Copy → Check button in the footer.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Whether to show the extended category cells (SSN, API Key, IP) even when none are detected.</summary>
    public bool ShowExtendedCategories { get; set; }

    /// <summary>All strings and format functions shown or announced by the card.</summary>
    private PiiRedactionLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PiiRedactionLabels Labels
    {
        get => _labelsOverride ?? PiiRedactionLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional custom category colors (default to Arc design series tokens).</summary>
    public Color? NameColor { get; set; }
    public Color? EmailColor { get; set; }
    public Color? PhoneColor { get; set; }
    public Color? CardColor { get; set; }
    public Color? SsnColor { get; set; }
    public Color? ApiKeyColor { get; set; }
    public Color? IpAddressColor { get; set; }

    /// <summary>Optional motion level override for isolated demos and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when a prompt is redacted.</summary>
    public Action<PiiRedactionResult>? OnRedacted { get; set; }

    /// <summary>Invoked when a model reply has local entities restored.</summary>
    public Action<string>? OnReplyRestored { get; set; }

    /// <summary>Invoked with full raw + restored + simulated metadata when a reply is restored.</summary>
    public Action<PiiReplyRestoredInfo>? OnReplyRestoredDetail { get; set; }

    /// <summary>Invoked when the redaction phase changes.</summary>
    public Action<PiiRedactionPhase>? OnPhaseChanged { get; set; }

    /// <summary>Invoked with (oldPhase, newPhase) on every phase transition.</summary>
    public Action<PiiRedactionPhase, PiiRedactionPhase>? OnPhaseTransition { get; set; }

    /// <summary>Invoked when the Copy button is activated with the copied safe prompt.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked once when mounted, exposing the live component instance.</summary>
    public Action<PiiRedaction>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & internal test hooks ----

    /// <summary>Current workflow phase.</summary>
    public PiiRedactionPhase Phase => _phase;

    /// <summary>The safe prompt once redacted, or null before a scan.</summary>
    public string? SafePrompt => HasSafePrompt ? _result?.SafePrompt : null;

    /// <summary>The locally restored reply once complete, or null.</summary>
    public string? Reply => _phase == PiiRedactionPhase.Done ? _restoredReply : null;

    /// <summary>The entities of the last redaction, in source order.</summary>
    public IReadOnlyList<PiiEntity> Entities => _result?.Entities ?? [];

    /// <summary>Whether the reply is simulated (no <see cref="Sender"/> provided).</summary>
    public bool IsSimulated => Sender is null;

    /// <summary>Whether the original message is currently displayed instead of the safe prompt.</summary>
    public bool IsShowingOriginal => _showOriginal;

    /// <summary>Current mask style.</summary>
    public PiiMaskStyle CurrentMaskStyle => _maskStyle;

    internal int BuildCount { get; private set; }
    internal bool HasActiveLoop => _frameTimer is not null;
    internal bool HasTakenOver => _tookOver;
    internal bool IsAutoPlaying => _stage is FlowStage.AutoPlayLead or FlowStage.AutoPlayBeat or FlowStage.AutoPlayRest;
    internal bool IsNarrow => _isNarrow;
    internal bool IsCompact => _isCompact;
    internal string? LastAnnouncement { get; private set; }
    internal string StatusText => _statusEngine.Text;
    internal string PrimaryLabelText => _primaryEngine.Label;
    internal string MessageLabelText => _messageLabel.Text;
    internal int MaskedCount => _countBadge.Count;
    internal bool IsCopied => _copyEngine.IsCopied;
    internal double CopyMorphProgress => _copyEngine.MorphProgress;
    internal int PeekedEntityIndex => _messageEngine.PeekEntityIndex;
    internal PiiRedactionMessageEngine MessageEngine => _messageEngine;
    internal PiiRedactionFlowEngine FlowEngine => _flowEngine;
    internal PiiRedactionReplyEngine ReplyEngine => _replyEngine;
    internal PiiRedactionCountBadgeEngine CountBadgeEngine => _countBadge;
    internal PiiRedactionCopyEngine CopyEngine => _copyEngine;
    internal PiiRedactionCellEngine CellEngine(PiiType type) => _cellEngines[(int)type];
    internal bool IsCategoryEnabled(PiiType type) => _enabledTypes.Contains(type);
    internal bool ForceNextScanFail { get; set; }
    internal bool ForceNextSendFail { get; set; }

    internal double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted)
            {
                UpdateResponsiveBreakpoints(value ?? MeasureRootWidth());
            }
        }
    }

    private PiiRedactionLabels EffectiveLabels =>
        _labelsOverride ?? PiiRedactionLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<string> EffectiveNames =>
        Names is { Count: > 0 } ? Names : (Simulation?.Names ?? s_defaultSimulation.Names ?? []);

    private string EffectiveModelName =>
        !string.IsNullOrWhiteSpace(ModelName)
            ? ModelName
            : (Simulation?.ModelName ?? s_defaultSimulation.ModelName ?? EffectiveLabels.Model);

    private bool HasSafePrompt =>
        _result is not null
        && _phase is not (PiiRedactionPhase.Idle or PiiRedactionPhase.Scanning)
        && !(_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Scan);

    private bool ShowsEditor =>
        _phase == PiiRedactionPhase.Idle
        || (_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Scan);

    private static bool IsWorking(PiiRedactionPhase phase) => phase is PiiRedactionPhase.Scanning
        or PiiRedactionPhase.Sending
        or PiiRedactionPhase.Thinking
        or PiiRedactionPhase.Streaming
        or PiiRedactionPhase.Restoring;

    // ---- Public Imperative Actions ----

    /// <summary>Scans the current message and marks/redacts detected PII entities. Stops AutoPlay.</summary>
    public void Scan()
    {
        TakeOver();
        StartScanCore();
    }

    /// <summary>Sends the safe prompt along the guard flow and restores the reply. Stops AutoPlay.</summary>
    public void Send()
    {
        TakeOver();
        StartSendCore();
    }

    /// <summary>Stops an in-flight scan or send, returning to Idle or Redacted.</summary>
    public void Stop()
    {
        TakeOver();
        StopCore();
    }

    /// <summary>Resets back to the editable message field.</summary>
    public void Reset()
    {
        TakeOver();
        ResetCore();
    }

    /// <summary>Toggles between the safe redacted prompt and the marked original message.</summary>
    public void ToggleShowOriginal()
    {
        if (!HasSafePrompt) return;
        TakeOver();
        _showOriginal = !_showOriginal;
        RefreshView(instant: false);
        EnsureLoop();
    }

    /// <summary>Switches between <see cref="PiiMaskStyle.Token"/> and <see cref="PiiMaskStyle.BlackBar"/>.</summary>
    public void SetMaskStyle(PiiMaskStyle style)
    {
        if (_maskStyle == style) return;
        TakeOver();
        _maskStyle = style;
        _messageEngine.SetMaskStyle(style, EffectiveMotionLevel);
        InvalidateSurface(_messageSurfaceRef);
        EnsureLoop();
    }

    /// <summary>Toggles a PII category filter on or off and immediately updates redaction if already scanned.</summary>
    public void ToggleCategory(PiiType type)
    {
        TakeOver();
        if (!_enabledTypes.Remove(type))
        {
            _enabledTypes.Add(type);
        }

        if (HasSafePrompt)
        {
            RecomputeRedactionInPlace();
        }
        else
        {
            RefreshCells(instant: false);
        }

        RefreshView(instant: false);
        EnsureLoop();
    }

    /// <summary>Temporarily peeks (or re-masks) a single redacted entity span by index.</summary>
    public bool PeekEntity(int index)
    {
        if (!HasSafePrompt || _showOriginal) return false;
        TakeOver();
        bool peeked = _messageEngine.TogglePeek(index);
        InvalidateSurface(_messageSurfaceRef);
        EnsureLoop();
        return peeked;
    }

    /// <summary>Copies the safe redacted prompt and triggers the Copy → Check spring morph.</summary>
    public void CopySafePrompt()
    {
        string? safe = SafePrompt;
        if (string.IsNullOrEmpty(safe)) return;
        TakeOver();
        OnCopy?.Invoke(safe);
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_copySurfaceRef);
        Announce(EffectiveLabels.Copied);
        EnsureLoop();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        EnsureInitialized();

        _onThemeChanged = _ =>
        {
            if (!IsMounted) return;
            InvalidateAllSurfaces();
        };
        ArcThemeManager.Changed += _onThemeChanged;

        UpdateResponsiveBreakpoints(_containerWidthOverride ?? MeasureRootWidth());
        RefreshView(instant: true);
        OnReady?.Invoke(this);

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full && _message.Trim().Length > 0)
        {
            _stage = FlowStage.AutoPlayLead;
            _stageElapsed = 0.0;
            EnsureLoop();
        }
        else if (NeedsAnimationLoop())
        {
            EnsureLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        CancelAsync();
        if (_onThemeChanged is not null)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _onThemeChanged = null;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        var sim = Simulation ?? s_defaultSimulation;
        _message = Message ?? sim.Message ?? string.Empty;
        _showOriginal = ShowOriginal;
        _maskStyle = MaskStyle;

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = PiiRedactionCellState.NotChecked;
        }

        var initial = InitialPhase ?? (AutoPlay || string.IsNullOrWhiteSpace(_message)
            ? PiiRedactionPhase.Idle
            : PiiRedactionPhase.Redacted);

        _replyEngine.SetPlaceholderAndReserve(EffectiveLabels.ReplyPlaceholder, sim.RestoredReply());

        if (initial == PiiRedactionPhase.Redacted && !string.IsNullOrWhiteSpace(_message))
        {
            var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
            _result = PiiRedactor.Redact(_message, matches);
            _phase = PiiRedactionPhase.Redacted;
            ApplyCompletedCellStates(_result.Entities);
            _messageEngine.SetData(_message, _result, _maskStyle, marksInitiallyShown: true);
            _countBadge.Update(_result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
        }
        else
        {
            _phase = PiiRedactionPhase.Idle;
            _result = null;
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
        }
    }

    // ---- Core Flow State Machine ----

    private void TakeOver()
    {
        if (_tookOver) return;
        _tookOver = true;
        if (_stage is FlowStage.AutoPlayLead or FlowStage.AutoPlayBeat or FlowStage.AutoPlayRest)
        {
            _stage = FlowStage.None;
            _stageElapsed = 0.0;
        }
    }

    private void CancelAsync()
    {
        _runId++;
        if (_asyncCts is not null)
        {
            _asyncCts.Cancel();
            _asyncCts.Dispose();
            _asyncCts = null;
        }
    }

    private void SetPhase(PiiRedactionPhase next)
    {
        var old = _phase;
        if (old == next) return;
        _phase = next;
        OnPhaseChanged?.Invoke(next);
        OnPhaseTransition?.Invoke(old, next);
        RefreshView(instant: false);

        string status = StatusFor(next);
        if (next == PiiRedactionPhase.Done && IsSimulated)
        {
            status += ". " + EffectiveLabels.SimulatedNotice;
        }
        Announce(status);
    }

    private void StartScanCore()
    {
        if (!ShowsEditor) return;
        if (string.IsNullOrWhiteSpace(_message)) return;

        CancelAsync();
        int runId = _runId;
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        _result = null;
        _stage = FlowStage.None;
        _stageElapsed = 0.0;

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = _enabledTypes.Contains((PiiType)i)
                ? PiiRedactionCellState.Checking
                : PiiRedactionCellState.Disabled;
        }

        SetPhase(PiiRedactionPhase.Scanning);

        if (ForceNextScanFail)
        {
            ForceNextScanFail = false;
            FailCore(PiiRedactionStep.Scan, "Detector service unavailable");
            return;
        }

        if (Detector is { } detector)
        {
            _asyncCts = new CancellationTokenSource();
            var ct = _asyncCts.Token;
            _ = RunAsyncDetector(detector, _message, runId, ct);
            EnsureLoop();
            return;
        }

        var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
        CompleteDetection(matches);
    }

    private async Task RunAsyncDetector(
        Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>> detector,
        string message,
        int runId,
        CancellationToken ct)
    {
        try
        {
            var matches = await detector(message, ct);
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            CompleteDetection(matches ?? []);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            FailCore(PiiRedactionStep.Scan, ex.Message);
        }
    }

    private void CompleteDetection(IReadOnlyList<PiiMatch> matches)
    {
        var result = PiiRedactor.Redact(_message, matches);
        _result = result;
        _messageEngine.SetData(_message, result, _maskStyle, marksInitiallyShown: EffectiveMotionLevel != ArcMotionLevel.Full);

        if (EffectiveMotionLevel != ArcMotionLevel.Full || result.Entities.Count == 0 || Root?.Clock is null)
        {
            FinishScanImmediately(result);
            return;
        }

        // Stagger entity marks 120ms apart starting with entity 0 immediately
        _scanEntityIndex = 0;
        RevealScanEntity(0);
        _scanEntityIndex = 1;
        _stage = _scanEntityIndex < result.Entities.Count ? FlowStage.ScanStagger : FlowStage.ScanFinalWait;
        _stageElapsed = 0.0;
        RefreshView(instant: false);
        EnsureLoop();
    }

    private void RevealScanEntity(int index)
    {
        if (_result is null || index < 0 || index >= _result.Entities.Count) return;
        var entity = _result.Entities[index];
        _messageEngine.StartMarkTint(index, EffectiveMotionLevel);

        int slot = (int)entity.Type;
        var prev = _cellStates[slot];
        var list = new List<string>(prev.Tokens.Count + 1);
        for (int i = 0; i < prev.Tokens.Count; i++) list.Add(prev.Tokens[i]);
        if (!list.Contains(entity.Token)) list.Add(entity.Token);
        _cellStates[slot] = new PiiRedactionCellState(PiiRedactionCellKind.Found, list);
        RefreshCells(instant: false);
        _countBadge.Update(index + 1, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        InvalidateSurface(_countBadgeSurfaceRef);
        InvalidateSurface(_messageSurfaceRef);
    }

    private void FinishScanImmediately(PiiRedactionResult result)
    {
        _messageEngine.FinishAllMarks();
        if (_maskStyle == PiiMaskStyle.BlackBar)
        {
            _messageEngine.TriggerWipe(EffectiveMotionLevel);
        }
        ApplyCompletedCellStates(result.Entities);
        _countBadge.Update(result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        SetPhase(PiiRedactionPhase.Redacted);
        OnRedacted?.Invoke(result);

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _stage = FlowStage.AutoPlayBeat;
            _stageElapsed = 0.0;
        }
        EnsureLoop();
    }

    private void StartSendCore()
    {
        if (_result is null
            || !(_phase == PiiRedactionPhase.Redacted
                 || (_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Send)))
        {
            return;
        }

        CancelAsync();
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        ClearReplyCore(instant: false);

        OnRedacted?.Invoke(_result);
        SetPhase(PiiRedactionPhase.Sending);

        if (ForceNextSendFail)
        {
            ForceNextSendFail = false;
            FailCore(PiiRedactionStep.Send, "Model endpoint timed out");
            return;
        }

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _flowEngine.SetActive(PiiFlowActiveNode.You);
            _flowEngine.SetOutConnector(visible: true, progress: 0.0, reversed: false);
            _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
            _stage = FlowStage.SendHopOut;
            _stageElapsed = 0.0;
            InvalidateSurface(_flowSurfaceRef);
            EnsureLoop();
        }
        else
        {
            EnterThinkingStage();
        }
    }

    private void EnterThinkingStage()
    {
        _flowEngine.SetOutConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetActive(PiiFlowActiveNode.Model);
        SetPhase(PiiRedactionPhase.Thinking);

        if (Sender is { } sender && _result is not null)
        {
            int runId = _runId;
            _asyncCts = new CancellationTokenSource();
            var ct = _asyncCts.Token;
            _ = RunAsyncSender(sender, _result.SafePrompt, runId, ct);
            EnsureLoop();
            return;
        }

        if (Root?.Clock is null)
        {
            string raw = SimulatedReply(_result?.Entities ?? []);
            EnterStreamingStage(raw);
            return;
        }

        _stage = FlowStage.ThinkingWait;
        _stageElapsed = 0.0;
        EnsureLoop();
    }

    private async Task RunAsyncSender(
        Func<string, CancellationToken, Task<string>> sender,
        string safePrompt,
        int runId,
        CancellationToken ct)
    {
        try
        {
            string raw = await sender(safePrompt, ct) ?? string.Empty;
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            EnterStreamingStage(raw);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            FailCore(PiiRedactionStep.Send, ex.Message);
        }
    }

    private void EnterStreamingStage(string raw)
    {
        _rawReply = raw;
        _restoredReply = PiiRedactor.RestoreWithRanges(raw, _result?.Entities, out _restoredRanges);
        _replyEngine.PrepareReply(_rawReply, _restoredReply, _restoredRanges);
        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
        SetPhase(PiiRedactionPhase.Streaming);

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _flowEngine.SetInConnector(visible: true, progress: 0.0, reversed: true);
            _stage = FlowStage.StreamHopIn;
            _stageElapsed = 0.0;
            _streamChunkIndex = 0;
            InvalidateSurface(_flowSurfaceRef);
            EnsureLoop();
        }
        else
        {
            _replyEngine.RevealAllChunks();
            EnterRestoringStage();
        }
    }

    private void EnterRestoringStage()
    {
        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
        SetPhase(PiiRedactionPhase.Restoring);

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _stage = FlowStage.RestoreHold;
            _stageElapsed = 0.0;
            EnsureLoop();
        }
        else
        {
            FinishReplyCore();
        }
    }

    private void FinishReplyCore()
    {
        _flowEngine.ClearFlow();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        SetPhase(PiiRedactionPhase.Done);

        string restored = _restoredReply ?? string.Empty;
        string raw = _rawReply ?? string.Empty;
        OnReplyRestored?.Invoke(restored);
        OnReplyRestoredDetail?.Invoke(new PiiReplyRestoredInfo(raw, restored, IsSimulated));

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _stage = FlowStage.AutoPlayRest;
            _stageElapsed = 0.0;
        }
        EnsureLoop();
    }

    private void FailCore(PiiRedactionStep step, string? message)
    {
        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _failedStep = step;
        _error = string.IsNullOrWhiteSpace(message) ? EffectiveLabels.Failed : message;

        if (step == PiiRedactionStep.Scan)
        {
            _result = null;
            ResetCellsToNotChecked();
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        }
        else
        {
            ClearReplyCore(instant: false);
        }

        SetPhase(PiiRedactionPhase.Error);
        EnsureLoop();
    }

    private void StopCore()
    {
        var phase = _phase;
        if (!IsWorking(phase)) return;

        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _stopped = true;

        if (phase == PiiRedactionPhase.Scanning)
        {
            _result = null;
            ResetCellsToNotChecked();
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
            SetPhase(PiiRedactionPhase.Idle);
        }
        else
        {
            ClearReplyCore(instant: false);
            SetPhase(PiiRedactionPhase.Redacted);
        }

        RefreshView(instant: false);
        EnsureLoop();
    }

    private void ResetCore()
    {
        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        _result = null;
        _showOriginal = false;
        _copyEngine.Reset();
        ResetCellsToNotChecked();
        ClearReplyCore(instant: false);
        _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
        _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        SetPhase(PiiRedactionPhase.Idle);
        RefreshView(instant: false);
        EnsureLoop();
    }

    private void RecomputeRedactionInPlace()
    {
        var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
        _result = PiiRedactor.Redact(_message, matches);
        _messageEngine.SetData(_message, _result, _maskStyle, marksInitiallyShown: true);
        ApplyCompletedCellStates(_result.Entities);
        _countBadge.Update(_result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
    }

    private void ClearReplyCore(bool instant)
    {
        _rawReply = null;
        _restoredReply = null;
        _restoredRanges = [];
        _replyEngine.Clear(EffectiveMotionLevel, instant);
        InvalidateSurface(_replySurfaceRef);
    }

    private void ResetCellsToNotChecked()
    {
        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = _enabledTypes.Contains((PiiType)i)
                ? PiiRedactionCellState.NotChecked
                : PiiRedactionCellState.Disabled;
        }
        RefreshCells(instant: false);
    }

    private void ApplyCompletedCellStates(IReadOnlyList<PiiEntity> entities)
    {
        var found = new List<string>?[PiiRedactor.TypeCount];
        for (int i = 0; i < entities.Count; i++)
        {
            var e = entities[i];
            int slot = (int)e.Type;
            found[slot] ??= [];
            if (!found[slot]!.Contains(e.Token))
            {
                found[slot]!.Add(e.Token);
            }
        }

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            if (!_enabledTypes.Contains((PiiType)i))
            {
                _cellStates[i] = PiiRedactionCellState.Disabled;
            }
            else if (found[i] is { Count: > 0 } tokens)
            {
                _cellStates[i] = new PiiRedactionCellState(PiiRedactionCellKind.Found, tokens);
            }
            else
            {
                _cellStates[i] = PiiRedactionCellState.None;
            }
        }
        RefreshCells(instant: false);
    }

    private string SimulatedReply(IReadOnlyList<PiiEntity> entities)
    {
        var sim = Simulation ?? s_defaultSimulation;
        return sim.Reply is { Length: > 0 } reply && string.Equals(_message, sim.Message, StringComparison.Ordinal)
            ? reply
            : PiiRedactionSimulation.StandInReply(entities);
    }

    // ---- Frame Loop (strictly zero idle timers) ----

    private bool NeedsAnimationLoop()
    {
        var level = EffectiveMotionLevel;
        if (_stage != FlowStage.None) return true;
        if (_countBadge.IsAnimating) return true;
        if (_messageLabel.IsAnimating) return true;
        if (_showOriginalSwitch.IsAnimating) return true;
        if (_messageEngine.IsAnimating) return true;
        if (_flowEngine.IsAnimating(level)) return true;
        if (_replyEngine.IsAnimating) return true;
        if (_statusEngine.IsAnimating(level)) return true;
        if (_copyEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _cellEngines.Length; i++)
        {
            if (_cellEngines[i].IsAnimating(level)) return true;
        }
        return false;
    }

    private void EnsureLoop()
    {
        if (!IsMounted) return;
        if (!NeedsAnimationLoop())
        {
            StopLoop();
            return;
        }
        if (_frameTimer is not null) return;
        var clock = Root?.Clock;
        if (clock is null) return;

        _lastTick = clock.Now;
        _hasLastTick = true;
        _frameTimer = clock.Schedule(s_frameInterval, OnFrameTick);
    }

    private void StopLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTick = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            if (_hasLastTick)
            {
                double delta = (clock.Now - _lastTick).TotalSeconds;
                if (delta > 0.0) dt = Math.Min(delta, 0.1);
            }
            _lastTick = clock.Now;
            _hasLastTick = true;
        }

        var level = EffectiveMotionLevel;

        StepFlowStage(dt, level);

        if (_countBadge.Step(dt, level)) InvalidateSurface(_countBadgeSurfaceRef);
        if (_messageLabel.Step(dt, level)) InvalidateSurface(_messageLabelSurfaceRef);
        if (_showOriginalSwitch.Step(dt, level)) InvalidateSurface(_toggleSurfaceRef);
        if (_messageEngine.Step(dt, level)) InvalidateSurface(_messageSurfaceRef);
        if (_flowEngine.Step(dt, level)) InvalidateSurface(_flowSurfaceRef);
        if (_replyEngine.Step(dt, level)) InvalidateSurface(_replySurfaceRef);
        if (_statusEngine.Step(dt, level)) InvalidateSurface(_statusSurfaceRef);
        if (_copyEngine.Step(dt, level)) InvalidateSurface(_copySurfaceRef);

        for (int i = 0; i < _cellEngines.Length; i++)
        {
            if (_cellEngines[i].Step(dt, level))
            {
                InvalidateSurface(_cellSurfaceRefs[i]);
            }
        }

        if (NeedsAnimationLoop() && clock is not null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, OnFrameTick);
        }
    }

    private void StepFlowStage(double dt, ArcMotionLevel level)
    {
        if (_stage == FlowStage.None) return;
        _stageElapsed += dt;

        switch (_stage)
        {
            case FlowStage.ScanStagger:
                if (_result is null)
                {
                    _stage = FlowStage.None;
                    break;
                }
                while (_stageElapsed >= PiiRedactionToken.MarkStaggerSeconds && _scanEntityIndex < _result.Entities.Count)
                {
                    _stageElapsed -= PiiRedactionToken.MarkStaggerSeconds;
                    RevealScanEntity(_scanEntityIndex++);
                }
                if (_scanEntityIndex >= _result.Entities.Count)
                {
                    _stage = FlowStage.ScanFinalWait;
                    _stageElapsed = 0.0;
                }
                break;

            case FlowStage.ScanFinalWait:
                if (_stageElapsed >= PiiRedactionToken.LayerInSeconds)
                {
                    if (_result is not null) FinishScanImmediately(_result);
                    else _stage = FlowStage.None;
                }
                break;

            case FlowStage.SendHopOut:
                {
                    double p = Math.Clamp(_stageElapsed / PiiRedactionToken.HopDurationSeconds, 0.0, 1.0);
                    _flowEngine.SetOutConnector(visible: true, progress: p, reversed: false);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        _flowEngine.SetOutConnector(visible: false, progress: 0.0, reversed: false);
                        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
                        _stage = FlowStage.SendGuardHold;
                        _stageElapsed = 0.0;
                    }
                    break;
                }

            case FlowStage.SendGuardHold:
                if (_stageElapsed >= PiiRedactionToken.GuardHoldSeconds)
                {
                    _flowEngine.SetInConnector(visible: true, progress: 0.0, reversed: false);
                    _stage = FlowStage.SendHopIn;
                    _stageElapsed = 0.0;
                    InvalidateSurface(_flowSurfaceRef);
                }
                break;

            case FlowStage.SendHopIn:
                {
                    double p = Math.Clamp(_stageElapsed / PiiRedactionToken.HopDurationSeconds, 0.0, 1.0);
                    _flowEngine.SetInConnector(visible: true, progress: p, reversed: false);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        EnterThinkingStage();
                    }
                    break;
                }

            case FlowStage.ThinkingWait:
                if (_stageElapsed >= PiiRedactionToken.SimulatedThinkingSeconds)
                {
                    string raw = SimulatedReply(_result?.Entities ?? []);
                    EnterStreamingStage(raw);
                }
                break;

            case FlowStage.StreamHopIn:
                {
                    double p = Math.Clamp(_stageElapsed / PiiRedactionToken.HopDurationSeconds, 0.0, 1.0);
                    _flowEngine.SetInConnector(visible: true, progress: p, reversed: true);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
                        _stage = FlowStage.StreamChunks;
                        _stageElapsed = 0.0;
                        _replyEngine.RevealNextChunk(level);
                        _streamChunkIndex = 1;
                        InvalidateSurface(_replySurfaceRef);
                    }
                    break;
                }

            case FlowStage.StreamChunks:
                while (_stageElapsed >= PiiRedactionToken.ChunkIntervalSeconds
                       && _streamChunkIndex < _replyEngine.TotalChunks)
                {
                    _stageElapsed -= PiiRedactionToken.ChunkIntervalSeconds;
                    _replyEngine.RevealNextChunk(level);
                    _streamChunkIndex++;
                    InvalidateSurface(_replySurfaceRef);
                }
                if (_streamChunkIndex >= _replyEngine.TotalChunks)
                {
                    _stage = FlowStage.StreamFinalFade;
                    _stageElapsed = 0.0;
                }
                break;

            case FlowStage.StreamFinalFade:
                if (_stageElapsed >= PiiRedactionToken.ChunkFadeSeconds)
                {
                    EnterRestoringStage();
                }
                break;

            case FlowStage.RestoreHold:
                if (_stageElapsed >= PiiRedactionToken.RestoreHoldSeconds)
                {
                    _flowEngine.SetOutConnector(visible: true, progress: 0.0, reversed: true);
                    _stage = FlowStage.RestoreHopOut;
                    _stageElapsed = 0.0;
                    InvalidateSurface(_flowSurfaceRef);
                }
                break;

            case FlowStage.RestoreHopOut:
                {
                    double p = Math.Clamp(_stageElapsed / PiiRedactionToken.HopDurationSeconds, 0.0, 1.0);
                    _flowEngine.SetOutConnector(visible: true, progress: p, reversed: true);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        FinishReplyCore();
                    }
                    break;
                }

            case FlowStage.AutoPlayLead:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= PiiRedactionToken.AutoPlayLeadSeconds)
                {
                    _stage = FlowStage.None;
                    StartScanCore();
                }
                break;

            case FlowStage.AutoPlayBeat:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= PiiRedactionToken.AutoPlayBeatSeconds)
                {
                    _stage = FlowStage.None;
                    StartSendCore();
                }
                break;

            case FlowStage.AutoPlayRest:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= PiiRedactionToken.AutoPlayRestSeconds)
                {
                    ResetCore();
                    if (AutoPlay && !_tookOver && level == ArcMotionLevel.Full)
                    {
                        _stage = FlowStage.AutoPlayLead;
                        _stageElapsed = 0.0;
                    }
                }
                break;
        }
    }

    // ---- Imperative View Synchronization (0 DOM Rebuilds) ----

    private void RefreshView(bool instant)
    {
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;
        bool editorShown = ShowsEditor;
        bool showRedacted = HasSafePrompt && !_showOriginal;
        bool showOriginal = !editorShown && !showRedacted;

        // Simulated tag visibility
        if (_simulatedTagRef.Current is { } simTag)
        {
            simTag.SetStyleOverride("display", IsSimulated && !_isCompact ? "inline-flex" : "none");
        }

        // Message section label
        string msgLabel = !HasSafePrompt ? labels.Message : _showOriginal ? labels.Original : labels.SafePrompt;
        _messageLabel.SetText(msgLabel, level, instant);
        InvalidateSurface(_messageLabelSurfaceRef);

        // Show original switch
        _showOriginalSwitch.Update(_showOriginal, HasSafePrompt, labels.ShowOriginal, level, animate: !instant);
        InvalidateSurface(_toggleSurfaceRef);
        if (_toggleBtnRef.Current is { } toggleBtn)
        {
            toggleBtn.SetAttributeOverride("aria-checked", _showOriginal ? "true" : "false");
            toggleBtn.SetAttributeOverride("aria-disabled", HasSafePrompt ? "false" : "true");
        }

        // Editor vs Message DrawingSurface visibility
        if (_editorWrapRef.Current is { } editorWrap)
        {
            editorWrap.SetStyleOverride("display", editorShown && IsEditable ? "block" : "none");
        }
        if (_messageSurfaceRef.Current is { } msgSurf)
        {
            msgSurf.SetStyleOverride("display", editorShown && IsEditable ? "none" : "block");
            msgSurf.SetStyleOverride("min-height", FormattableString.Invariant($"{Math.Max(PiiRedactionToken.MessageMinHeight, _messageEngine.NaturalHeight):0}px"));
        }

        _messageEngine.SetLayers(
            showOriginal: showOriginal,
            showRedacted: showRedacted,
            level: level,
            instant: instant || editorShown || _phase == PiiRedactionPhase.Scanning);
        InvalidateSurface(_messageSurfaceRef);

        // Cells & extended category visibility
        RefreshCells(instant);

        // Flow strip
        _flowEngine.SetLabels(labels.You, labels.Title, EffectiveModelName);
        InvalidateSurface(_flowSurfaceRef);

        // Reply layers
        bool streaming = _phase == PiiRedactionPhase.Streaming && _rawReply is not null;
        bool restored = _restoredReply is not null && _phase is PiiRedactionPhase.Restoring or PiiRedactionPhase.Done;
        bool placeholder = !streaming && !restored;
        _replyEngine.SetLayerTargets(placeholder, streaming, restored, level, instant);
        InvalidateSurface(_replySurfaceRef);

        // Footer status
        _statusEngine.Update(_phase, _stopped, StatusFor(_phase), level, instant);
        InvalidateSurface(_statusSurfaceRef);

        // Copy button
        _copyEngine.Update(labels.Copy, labels.Copied, HasSafePrompt);
        InvalidateSurface(_copySurfaceRef);
        if (_copyBtnRef.Current is { } copyBtn)
        {
            copyBtn.SetStyleOverride("display", ShowCopyButton ? "inline-flex" : "none");
            copyBtn.SetStyleOverride("opacity", HasSafePrompt ? "1" : "0.45");
            copyBtn.SetAttributeOverride("aria-disabled", HasSafePrompt ? "false" : "true");
        }

        // Reset button
        bool resettable = _phase != PiiRedactionPhase.Idle;
        if (_resetBtnRef.Current is { } resetBtn)
        {
            resetBtn.SetStyleOverride("opacity", resettable ? "1" : "0");
            resetBtn.SetStyleOverride("pointer-events", resettable ? "auto" : "none");
            resetBtn.SetAttributeOverride("aria-hidden", resettable ? "false" : "true");
        }

        // Primary button
        bool primaryEnabled = _phase != PiiRedactionPhase.Idle || _message.Trim().Length > 0;
        _primaryEngine.Update(PrimaryLabel(_phase), primaryEnabled);
        InvalidateSurface(_primarySurfaceRef);
        if (_primaryBtnRef.Current is { } primaryBtn)
        {
            primaryBtn.SetStyleOverride("opacity", primaryEnabled ? "1" : "0.5");
            primaryBtn.SetAttributeOverride("aria-disabled", primaryEnabled ? "false" : "true");
        }

        // Root data attributes
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-phase", _phase.ToString().ToLowerInvariant());
            rootEl.SetAttributeOverride("data-simulated", IsSimulated ? "true" : "false");
            rootEl.SetAttributeOverride("data-working", IsWorking(_phase) ? "true" : "false");
        }
    }

    private void RefreshCells(bool instant)
    {
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;

        bool anyExtended = ShowExtendedCategories;
        if (!anyExtended)
        {
            for (int i = 4; i < PiiRedactor.TypeCount; i++)
            {
                if (_cellStates[i].Kind == PiiRedactionCellKind.Found || !_enabledTypes.Contains((PiiType)i))
                {
                    anyExtended = true;
                    break;
                }
            }
        }

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            var type = (PiiType)i;
            var state = _cellStates[i];
            string valText = state.Kind switch
            {
                PiiRedactionCellKind.Checking => labels.Checking,
                PiiRedactionCellKind.Found => labels.Tokens(state.Tokens),
                PiiRedactionCellKind.None => labels.NoneFound,
                PiiRedactionCellKind.Disabled => labels.FilterOff,
                _ => labels.NotChecked,
            };

            _cellEngines[i].Update(labels.LabelFor(type), valText, state.Kind, level, instant);
            InvalidateSurface(_cellSurfaceRefs[i]);

            if (_cellBtnRefs[i].Current is { } btn)
            {
                bool visible = i < 4 || anyExtended;
                btn.SetStyleOverride("display", visible ? "block" : "none");
                btn.SetAttributeOverride("aria-pressed", _enabledTypes.Contains(type) ? "true" : "false");
                btn.SetAttributeOverride("aria-label", labels.LabelFor(type) + ", " + valText);
            }
        }
    }

    private void UpdateResponsiveBreakpoints(double width)
    {
        if (width <= 0.0) return;
        _isNarrow = width < PiiRedactionToken.NarrowWidth;
        _isCompact = width < PiiRedactionToken.CompactWidth;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("padding", _isCompact ? "14px" : "20px");
            rootEl.SetStyleOverride("gap", _isCompact ? "10px" : "14px");
        }
        if (_cellsWrapRef.Current is { } cellsEl)
        {
            cellsEl.SetStyleOverride(
                "grid-template-columns",
                _isNarrow ? "repeat(2, minmax(0, 1fr))" : "repeat(4, minmax(0, 1fr))");
        }
        if (_simulatedTagRef.Current is { } simTag)
        {
            simTag.SetStyleOverride("display", IsSimulated && !_isCompact ? "inline-flex" : "none");
        }
    }

    private double MeasureRootWidth()
    {
        var rect = _rootRef.Current?.GetBoundingClientRect() ?? default;
        return rect.Width > 1f ? rect.Width : PiiRedactionToken.CardMaxWidth;
    }

    private void Announce(string text)
    {
        LastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private Color ColorFor(PiiType type, ArcDesignTokens tokens)
        => PiiRedactionToken.TypeColor(
            type,
            tokens,
            NameColor,
            EmailColor,
            PhoneColor,
            CardColor,
            SsnColor,
            ApiKeyColor,
            IpAddressColor);

    private string PrimaryLabel(PiiRedactionPhase phase) => phase switch
    {
        PiiRedactionPhase.Idle => EffectiveLabels.Scan,
        PiiRedactionPhase.Redacted => EffectiveLabels.Send,
        PiiRedactionPhase.Done => EffectiveLabels.RunAgain,
        PiiRedactionPhase.Error => EffectiveLabels.Retry,
        _ => EffectiveLabels.Stop,
    };

    private string StatusFor(PiiRedactionPhase phase)
    {
        var labels = EffectiveLabels;
        return phase switch
        {
            PiiRedactionPhase.Idle => _stopped ? labels.Stopped : labels.Ready,
            PiiRedactionPhase.Scanning => labels.Scanning,
            PiiRedactionPhase.Redacted when _stopped => labels.Stopped,
            PiiRedactionPhase.Redacted => Entities.Count == 0 ? labels.NothingFound : labels.Redacted(Entities.Count),
            PiiRedactionPhase.Sending => labels.Sending,
            PiiRedactionPhase.Thinking => labels.Thinking(EffectiveModelName),
            PiiRedactionPhase.Streaming => labels.Streaming(EffectiveModelName),
            PiiRedactionPhase.Restoring => labels.Restoring,
            PiiRedactionPhase.Done => labels.Done,
            _ => string.IsNullOrWhiteSpace(_error) ? labels.Failed : _error!,
        };
    }

    private void OnPrimaryActionClick()
    {
        TakeOver();
        switch (_phase)
        {
            case PiiRedactionPhase.Idle:
                StartScanCore();
                break;
            case PiiRedactionPhase.Redacted:
                StartSendCore();
                break;
            case PiiRedactionPhase.Done:
                ResetCore();
                StartScanCore();
                break;
            case PiiRedactionPhase.Error:
                if (_failedStep == PiiRedactionStep.Send) StartSendCore();
                else StartScanCore();
                break;
            default:
                StopCore();
                break;
        }
    }

    private void OnMessageSurfaceClick(PointerEvent e)
    {
        if (!HasSafePrompt || _showOriginal) return;
        var rect = _messageSurfaceRef.Current?.GetBoundingClientRect() ?? default;
        var local = rect.Width > 1f
            ? new Point(e.Position.X - rect.X, e.Position.Y - rect.Y)
            : e.Position;
        int hit = _messageEngine.HitTestEntity(local);
        if (hit >= 0)
        {
            PeekEntity(hit);
        }
    }

    private static void InvalidateSurface(Ref<Element> r)
        => (r.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_countBadgeSurfaceRef);
        InvalidateSurface(_messageLabelSurfaceRef);
        InvalidateSurface(_toggleSurfaceRef);
        InvalidateSurface(_messageSurfaceRef);
        for (int i = 0; i < _cellSurfaceRefs.Length; i++) InvalidateSurface(_cellSurfaceRefs[i]);
        InvalidateSurface(_flowSurfaceRef);
        InvalidateSurface(_replySurfaceRef);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_copySurfaceRef);
        InvalidateSurface(_primarySurfaceRef);
    }

    // ---- Build (runs ONCE per mount -> 0 per-frame DOM rebuilds) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? PiiRedactionLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        var labels = EffectiveLabels;

        // 1. Header: Shield glyph + Title + Rolling count badge + Simulated tag
        var countBadgeSurface = new DrawingSurface(ctx => _countBadge.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _countBadgeSurfaceRef,
            Class = "h-[22px] w-[78px] shrink-0",
            Role = Role.Image,
            AriaLabel = _countBadge.Text,
        };
        countBadgeSurface.Attributes["data-slot"] = "arc-pii-redaction-count";

        var simulatedTag = new Span
        {
            Ref = _simulatedTagRef,
            Class = "inline-flex h-[22px] items-center rounded-pill bg-surface-muted px-2 text-[11px] font-medium text-secondary",
            Children = [new UIText(labels.Simulated)],
        };
        simulatedTag.Attributes["data-slot"] = "arc-pii-redaction-simulated";

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.ShieldCheck, "size-[18px] shrink-0 text-accent"),
                        new UIText(labels.Title) { Class = "truncate text-[15px] font-medium text-foreground" },
                        countBadgeSurface,
                    ],
                },
                simulatedTag,
            ],
        };

        // 2. Message section: Label + Show original switch + Editable input / Retained message surface
        var messageLabelSurface = new DrawingSurface(ctx => _messageLabel.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _messageLabelSurfaceRef,
            Class = "h-[24px] w-[140px] shrink-0",
            Role = Role.Image,
            AriaLabel = _messageLabel.Text,
        };

        var toggleSurface = new DrawingSurface(ctx => _showOriginalSwitch.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _toggleSurfaceRef,
            Class = "h-[24px] w-[124px] shrink-0 pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.ShowOriginal,
        };

        var toggleBtn = new UIButton
        {
            Ref = _toggleBtnRef,
            Class = "inline-flex items-center bg-transparent p-0 border-0 cursor-pointer outline-none",
            OnClick = _ => ToggleShowOriginal(),
            Children = [toggleSurface],
        };
        toggleBtn.Attributes["data-slot"] = "arc-pii-redaction-toggle";
        toggleBtn.Attributes["role"] = "switch";
        toggleBtn.Attributes["aria-checked"] = _showOriginal ? "true" : "false";
        toggleBtn.Attributes["aria-label"] = labels.ShowOriginal;

        var editor = new UIInput
        {
            Ref = _editorRef,
            Value = _message,
            Placeholder = labels.Placeholder,
            Class = "w-full min-h-[66px] bg-transparent text-[13.5px] leading-[22px] text-foreground outline-none",
            OnInput = e =>
            {
                TakeOver();
                _message = e.Value ?? string.Empty;
                _result = null;
                _replyEngine.Clear(EffectiveMotionLevel, instant: true);
                _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
                RefreshView(instant: true);
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" && (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta)))
                {
                    e.PreventDefault();
                    Scan();
                }
            },
        };
        editor.Attributes["data-slot"] = "arc-pii-redaction-input";

        var editorWrap = new Div
        {
            Ref = _editorWrapRef,
            Class = "w-full",
            Children = [editor],
        };

        var messageSurface = new DrawingSurface(ctx =>
        {
            var tokens = ArcThemeManager.PeekTokens();
            _messageEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                tokens,
                Root?.TextEngine,
                type => ColorFor(type, tokens));
        })
        {
            Ref = _messageSurfaceRef,
            Class = "w-full min-h-[66px] cursor-pointer select-none",
            Role = Role.Image,
            AriaLabel = labels.SafePrompt,
            OnPointerDown = OnMessageSurfaceClick,
        };
        messageSurface.Attributes["data-slot"] = "arc-pii-redaction-message";

        var messageBox = new Div
        {
            Ref = _messageBoxRef,
            Class = "rounded-[14px] border border-border-subtle bg-surface-muted px-[14px] py-[12px]",
            Children = [editorWrap, messageSurface],
        };

        var messageSection = new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex h-[28px] items-center justify-between gap-2",
                    Children = [messageLabelSurface, toggleBtn],
                },
                messageBox,
            ],
        };

        // 3. Category filter cells (4 core + 3 extended)
        var cellNodes = new NodeList();
        for (int i = 0; i < s_allTypes.Length; i++)
        {
            int captureIndex = i;
            var captureType = s_allTypes[i];

            var cellSurface = new DrawingSurface(ctx =>
            {
                var tokens = ArcThemeManager.PeekTokens();
                _cellEngines[captureIndex].Paint(
                    ctx.DrawingContext,
                    new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                    tokens,
                    Root?.TextEngine,
                    ColorFor(captureType, tokens));
            })
            {
                Ref = _cellSurfaceRefs[captureIndex],
                Class = "h-[52px] w-full pointer-events-none",
                Role = Role.Image,
                AriaLabel = labels.LabelFor(captureType),
            };

            var cellBtn = new UIButton
            {
                Key = "pii-cell-" + captureType.ToString().ToLowerInvariant(),
                Ref = _cellBtnRefs[captureIndex],
                Class = "w-full h-[52px] p-0 border-0 bg-transparent cursor-pointer outline-none text-left",
                OnClick = _ => ToggleCategory(captureType),
                Children = [cellSurface],
            };
            cellBtn.Attributes["data-slot"] = "arc-pii-redaction-cell";
            cellBtn.Attributes["data-pii-type"] = captureType.ToString().ToLowerInvariant();
            cellNodes.Add(cellBtn);
        }

        var cellsGrid = new Div
        {
            Ref = _cellsWrapRef,
            Class = "grid grid-cols-4 gap-2",
            Children = cellNodes,
        };
        cellsGrid.Attributes["data-slot"] = "arc-pii-redaction-cells";

        // 4. 3-node flow strip: You —— PII guard —— Model
        var flowSurface = new DrawingSurface(ctx => _flowEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _flowSurfaceRef,
            Class = "h-[32px] w-full pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.You + " → " + labels.Title + " → " + EffectiveModelName,
        };
        flowSurface.Attributes["data-slot"] = "arc-pii-redaction-flow";

        // 5. Reply box
        var replySurface = new DrawingSurface(ctx =>
        {
            var tokens = ArcThemeManager.PeekTokens();
            _replyEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                tokens,
                Root?.TextEngine,
                type => ColorFor(type, tokens));
        })
        {
            Ref = _replySurfaceRef,
            Class = "w-full min-h-[54px]",
            Role = Role.Image,
            AriaLabel = EffectiveModelName,
        };

        var replyBox = new Div
        {
            Ref = _replyBoxRef,
            Class = "flex flex-col gap-1.5 rounded-[14px] border border-border-subtle px-[14px] py-[12px]",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                        new UIText(EffectiveModelName)
                        {
                            Ref = _replyModelTextRef,
                            Class = "truncate text-xs font-medium text-secondary",
                        },
                    ],
                },
                replySurface,
            ],
        };
        replyBox.Attributes["data-slot"] = "arc-pii-redaction-reply";

        // 6. Footer: Status + Copy → Check + Reset + Primary action
        var statusSurface = new DrawingSurface(ctx => _statusEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _statusSurfaceRef,
            Class = "h-[28px] min-w-[140px] flex-1",
            Role = Role.Image,
            AriaLabel = StatusFor(_phase),
        };
        statusSurface.Attributes["data-slot"] = "arc-pii-redaction-status";

        var copySurface = new DrawingSurface(ctx => _copyEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _copySurfaceRef,
            Class = "h-[24px] w-[62px] pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.Copy,
        };

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex h-[32px] items-center justify-center rounded-control border border-border-subtle bg-surface-muted/60 px-2.5 cursor-pointer outline-none",
            OnClick = _ => CopySafePrompt(),
            Children = [copySurface],
        };
        copyBtn.Attributes["data-slot"] = "arc-pii-redaction-copy";
        copyBtn.Attributes["aria-label"] = labels.Copy;

        var resetBtn = new UIButton
        {
            Ref = _resetBtnRef,
            Class = "inline-flex h-[32px] min-w-[68px] items-center justify-center rounded-control border border-border-subtle bg-transparent px-3 text-xs font-medium text-secondary hover:text-foreground cursor-pointer outline-none",
            OnClick = _ => Reset(),
            Children = [new UIText(labels.Reset)],
        };
        resetBtn.Attributes["data-slot"] = "arc-pii-redaction-reset";

        var primarySurface = new DrawingSurface(ctx => _primaryEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Root?.TextEngine))
        {
            Ref = _primarySurfaceRef,
            Class = "h-[24px] w-[80px] pointer-events-none",
            Role = Role.Image,
            AriaLabel = PrimaryLabel(_phase),
        };

        var primaryBtn = new UIButton
        {
            Ref = _primaryBtnRef,
            Class = "inline-flex h-[32px] min-w-[104px] items-center justify-center rounded-control bg-accent px-3 cursor-pointer outline-none",
            OnClick = _ => OnPrimaryActionClick(),
            Children = [primarySurface],
        };
        primaryBtn.Attributes["data-slot"] = "arc-pii-redaction-send";
        primaryBtn.Attributes["aria-label"] = PrimaryLabel(_phase);

        var footer = new Div
        {
            Class = "flex min-h-[36px] flex-wrap items-center justify-between gap-2",
            Children =
            [
                statusSurface,
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [copyBtn, resetBtn, primaryBtn],
                },
            ],
        };

        var announcer = new Div { Ref = _announcerRef, Class = "sr-only" };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && IsWorking(_phase))
                {
                    e.PreventDefault();
                    Stop();
                }
            },
            Children =
            [
                header,
                messageSection,
                cellsGrid,
                flowSurface,
                replyBox,
                footer,
                announcer,
            ],
        };
        root.Attributes["aria-label"] = labels.CardName;

        return ArcSpecialAiParts.Style(
            root,
            "arc-pii-redaction",
            "flex w-full max-w-[640px] flex-col gap-[14px] rounded-[20px] border border-border bg-surface p-[20px] shadow-resting",
            Class,
            Rest);
    }
}
