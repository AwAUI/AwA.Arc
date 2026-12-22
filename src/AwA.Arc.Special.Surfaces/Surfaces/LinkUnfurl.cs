using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Message composer with continuous inline link unfurling (Arc Link unfurl, design reference).
/// <para>
/// Paste an address, type one followed by a space, or tap a sample pill to turn it into an inline link chip
/// with a loading shimmer sweep and breathing globe. Once resolved, the favicon pops in, the title rolls up,
/// the chip eases to its natural width, and the preview card continuously morphs directly out of the chip
/// (width leading, height following, favicon locked onto the chip's favicon, flight lift shadow, 1.91:1 cover
/// media settling from 1.08× zoom) while the toolbar glides smoothly underneath.
/// </para>
/// <para>
/// Click the chip, press Alt+Enter after it, click the card's collapse button, or drag the card upward to fold
/// it back into the inline chip with velocity-preserving spring physics. Zero DOM rebuilds occur during sweeps,
/// morphs, drags, sends, or state updates.
/// </para>
/// </summary>
public sealed partial class LinkUnfurl : Component
{
    internal const string TokenKind = "link";

    internal static readonly TimeSpan AutoPlayDelay = TimeSpan.FromMilliseconds(1100);
    internal static readonly TimeSpan SimulatedFetch = TimeSpan.FromMilliseconds(1150);
    internal static readonly TimeSpan ImageDecode = TimeSpan.FromMilliseconds(110);
    internal static readonly TimeSpan SentHold = TimeSpan.FromMilliseconds(1600);

    private const double ChipMorphSeconds = 0.340;
    private const double FaviconPopSeconds = 0.272;
    private const double HotTintSeconds = 0.160;
    private const double LinkExitSeconds = 0.180;
    private const double ContentExitSeconds = 0.180;
    private const double HeightSettleSeconds = 0.480;
    private const double ContentEnterSeconds = 0.240;
    private const double ContentEnterDelaySeconds = 0.120;
    private const double SendCheckTweenSeconds = 0.160;
    private const double CaretBlinkSeconds = 0.530;
    private const float DragThresholdPx = 6f;

    private sealed class ScheduledWait
    {
        public double DueSec;
        public TaskCompletionSource<bool> Tcs = null!;
        public CancellationTokenRegistration Registration;
    }

    private sealed class StageTextInputClient : ITextInputClient
    {
        private readonly LinkUnfurl _owner;

        public StageTextInputClient(LinkUnfurl owner) => _owner = owner;

        public TextInputOptions Options => new(TextInputContentType.Text, multiline: true, autoCorrect: true)
        {
            ReturnKeyType = TextInputReturnKeyType.Send,
            IsReadOnly = _owner._isSending,
        };

        public int Length => _owner._model.Text.Length;

        public TextInputRange Selection
        {
            get => new(Math.Min(_owner._model.SelectionAnchor, _owner._model.CaretIndex),
                Math.Max(_owner._model.SelectionAnchor, _owner._model.CaretIndex));
            set
            {
                var r = value.Clamp(_owner._model.Text.Length);
                _owner._model.SelectionAnchor = r.Start;
                _owner._model.CaretIndex = r.End;
                _owner.InvalidateStagePaint();
            }
        }

        public TextInputRange? Composition => null;

        public string GetText(TextInputRange range)
        {
            string text = _owner._model.Text;
            var r = range.Clamp(text.Length);
            return r.End > r.Start ? text.Substring(r.Start, r.End - r.Start) : string.Empty;
        }

        public Rect GetCaretRect()
        {
            var local = LinkUnfurlCanvasPainter.ComputeCaretRect(_owner._model);
            if (_owner._stageRef.Current is { IsAttached: true } el)
            {
                var box = el.GetBoundingClientRect();
                return new Rect(box.X + local.X, box.Y + local.Y, local.Width, local.Height);
            }
            return local;
        }

        public Rect GetTextBounds(TextInputRange range) => GetCaretRect();

        public void SetComposition(string text, TextInputRange selection)
        {
            // Composition preview commits directly on Commit
        }

        public void Commit(string text)
        {
            if (string.IsNullOrEmpty(text) || _owner._isSending) return;
            _owner.HandleTextCommit(text);
        }

        public void ReplaceRange(TextInputRange range, string text)
        {
            if (_owner._isSending) return;
            var r = range.Clamp(_owner._model.Text.Length);
            _owner.ReplaceDocumentRange(r.Start, r.End, text ?? string.Empty, detectConversion: true);
        }
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _composerRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _toolbarRef = new();
    private readonly Ref<Element> _tryRef = new();
    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _sendSurfaceRef = new();
    private readonly Ref<Element> _errorSurfaceRef = new();
    private readonly List<Ref<Element>> _sampleBtnRefs = new();

    private readonly LinkUnfurlStageModel _model = new();
    private readonly List<LinkUnfurlLink> _links = new();
    private readonly List<ScheduledWait> _waits = new();
    private readonly StageTextInputClient _textInputClient;

    private IReadOnlyList<LinkUnfurlPreview> _activeSamples = LinkUnfurlSamples.Previews;
    private string _startingText = LinkUnfurlSamples.Message;
    private string? _lastTextProp;
    private bool _initialized;
    private bool _interacted;
    private bool _autoPlayed;
    private bool _isSending;
    private bool _isSent;
    private string? _sendError;
    private int _counter;
    private int _sendGeneration;
    private CancellationTokenSource? _autoPlayCts;
    private IDisposable? _animTimer;
    private double _clockSec;
    private double _caretBlinkElapsed;
    private float _spinnerAngle;
    private bool _isCompact;
    private bool _isTight;

    // Send & content exit/enter choreography
    private LinkUnfurlTween _contentExitTween;
    private LinkUnfurlTween _heightSettleTween;
    private LinkUnfurlTween _sentCheckTween;
    private bool _sendExitRunning;
    private TaskCompletionSource<bool>? _sendExitTcs;
    private bool _sendEnterRunning;
    private TaskCompletionSource<bool>? _sendEnterTcs;

    // Pointer / Drag state
    private LinkUnfurlEntryState? _pressedChip;
    private LinkUnfurlHit _pressedHit;
    private LinkUnfurlEntryState? _dragEntry;
    private bool _dragPending;
    private bool _dragActive;
    private Point _dragOrigin;
    private double _dragStartProgress;
    private double _dragCardHeight = 300.0;
    private readonly (double Y, double TimeSec)[] _velSamples = new (double, double)[6];
    private int _velCount;
    private int _velHead;

    private bool _needsLayoutInvalidate;
    private bool _needsPaintInvalidate;

    public LinkUnfurl()
    {
        _textInputClient = new StageTextInputClient(this);
        _contentExitTween.Jump(0.0);
        _heightSettleTween.Jump(1.0);
        _sentCheckTween.Jump(0.0);
    }

    #region Public Properties & Events

    /// <summary>The message field's accessible name (e.g. <c>"Message #trail-club"</c>).</summary>
    public string Label { get; set; } = LinkUnfurlSamples.Channel;

    /// <summary>Placeholder text shown when the message is empty.</summary>
    public string Placeholder { get; set; } = LinkUnfurlSamples.Channel;

    /// <summary>Initial or controlled message text (null defaults to <see cref="LinkUnfurlSamples.Message"/>).</summary>
    public string? Text { get; set; }

    /// <summary>
    /// Sample links offered as pill buttons in the toolbar; null defaults to <see cref="LinkUnfurlSamples.Previews"/>,
    /// while an empty list hides the sample buttons and <c>"Try"</c> label.
    /// </summary>
    public IReadOnlyList<LinkUnfurlPreview>? Samples { get; set; }

    /// <summary>
    /// Optional async resolver fetching a <see cref="LinkUnfurlPreview"/> for a pasted address.
    /// Returning null marks the link as <see cref="LinkUnfurlStatus.Failed"/> (stays inline and retries on click).
    /// When null, matches <see cref="Samples"/> by address or builds a plain preview after the simulated 1.15s fetch.
    /// </summary>
    public Func<string, CancellationToken, Task<LinkUnfurlPreview?>>? Resolver { get; set; }

    /// <summary>Unfurls a preview card immediately upon resolution (default true). When false, links stay folded until activated.</summary>
    public bool AutoExpand { get; set; } = true;

    /// <summary>Pastes the first sample 1.1s after mount unless someone has interacted or <see cref="IsPaused"/> is true.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Time multiplier for the unfurl morph and simulated fetch (0.1 to 10, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Opens and folds cards instantly without morphing, freezes the loading sweep, and disables autoplay.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional accent color for unfurled inline link chips; null uses theme <see cref="ArcDesignTokens.Accent"/>.</summary>
    public Color? LinkAccent { get; set; }

    /// <summary>Localized labels and announcements (defaults to English).</summary>
    private LinkUnfurlLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public LinkUnfurlLabels Labels
    {
        get => _labelsOverride ?? LinkUnfurlLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (defaults to theme <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional explicit composer width in pixels (defaults to responsive max-width 576px).</summary>
    public double? Width { get; set; }

    /// <summary>
    /// Optional async handler invoked on send: holds the composer with a spinner until completed, then clears
    /// and shows the success check; throws to display an error alert under the composer while keeping the message.
    /// </summary>
    public Func<LinkUnfurlMessage, Task>? SendHandler { get; set; }

    /// <summary>Callback invoked once the component instance is mounted so callers can call <see cref="Replay"/>, <see cref="Paste"/>, etc.</summary>
    public Action<LinkUnfurl>? OnReady { get; set; }

    /// <summary>Backwards-compatible send callback receiving <c>(messageText, resolvedPreviews)</c>.</summary>
    public Action<string, IReadOnlyList<LinkUnfurlPreview>>? OnSend { get; set; }

    /// <summary>Backwards-compatible callback invoked when a link resolves to a preview.</summary>
    public Action<LinkUnfurlPreview>? OnLinkResolved { get; set; }

    /// <summary>Additional CSS classes merged onto the root wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current message text with every link represented by its address.</summary>
    public string CurrentText => _model.Text;

    /// <summary>The links currently in the message, in document order.</summary>
    public IReadOnlyList<LinkUnfurlLink> Links => _links;

    /// <summary>True while an async send is in flight.</summary>
    public bool IsSending => _isSending;

    /// <summary>The error message from the last failed send, or null when none.</summary>
    public string? SendError => _sendError;

    /// <summary>Raised on Enter or Send button click before <see cref="SendHandler"/>.</summary>
    public event EventHandler<LinkUnfurlSendRequestedEventArgs>? SendRequested;

    /// <summary>Raised when an address becomes an inline link chip.</summary>
    public event EventHandler<LinkUnfurlLinkEventArgs>? LinkAdded;

    /// <summary>Raised when a link's fetch completes (<see cref="LinkUnfurlStatus.Ready"/> or <see cref="LinkUnfurlStatus.Failed"/>).</summary>
    public event EventHandler<LinkUnfurlLinkEventArgs>? LinkResolved;

    /// <summary>Raised when a link leaves the message (remove button, Backspace/Delete, send, or clear).</summary>
    public event EventHandler<LinkUnfurlLinkEventArgs>? LinkRemoved;

    /// <summary>Raised when a link's card opens or folds.</summary>
    public event EventHandler<LinkUnfurlLinkEventArgs>? PreviewToggled;

    #endregion

    #region Internal Diagnostics & Test Hooks

    internal double EffectiveSpeed => double.IsNaN(Speed) ? 1.0 : Math.Clamp(Speed, 0.1, 10.0);

    internal ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    internal bool IsInstant => IsPaused || EffectiveMotionLevel != ArcMotionLevel.Full;

    internal bool IsSweeping => _model.IsSweeping;

    internal double SweepPhase => _model.SweepPhase;

    internal bool IsCompact => _isCompact;

    internal bool IsTight => _isTight;

    internal bool HasInteracted => _interacted;

    internal IReadOnlyList<LinkUnfurlEntryState> Entries => _model.Entries;

    private LinkUnfurlLabels EffectiveLabels =>
        _labelsOverride ?? LinkUnfurlLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    #endregion

    /// <summary>Creates a text-only plain preview derived from <paramref name="address"/>.</summary>
    public static LinkUnfurlPreview CreatePlainPreview(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return LinkUnfurlAddress.PlainPreview(LinkUnfurlAddress.TryParse(address, out string url) ? url : address);
    }

    #region Public Commands

    /// <summary>Pastes <paramref name="address"/> as an inline link chip at the caret and starts fetching its preview.</summary>
    public LinkUnfurlLink? Paste(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        _interacted = true;
        CancelAutoPlay();
        return AddLink(address.Trim(), atEnd: false)?.Link;
    }

    /// <summary>Opens the preview card for link <paramref name="id"/> (must be resolved).</summary>
    public void ExpandPreview(string id)
    {
        if (FindEntry(id) is { } entry)
        {
            Expand(entry);
        }
    }

    /// <summary>Folds the preview card for link <paramref name="id"/> back into its inline chip.</summary>
    public void CollapsePreview(string id)
    {
        if (FindEntry(id) is { } entry)
        {
            Collapse(entry);
        }
    }

    /// <summary>Toggles the preview card of link <paramref name="id"/>.</summary>
    public void TogglePreview(string id)
    {
        if (FindEntry(id) is not { } entry) return;
        if (entry.Link.IsExpanded) Collapse(entry);
        else Expand(entry);
    }

    /// <summary>Retries fetching the preview of a failed link.</summary>
    public void Retry(string id)
    {
        if (FindEntry(id) is { Link.Status: LinkUnfurlStatus.Failed } entry)
        {
            StartResolve(entry);
        }
    }

    /// <summary>Folds the card back into its chip, fades/scales the chip out (180ms), and deletes the link from the text.</summary>
    public void RemoveLink(string id)
    {
        if (FindEntry(id) is not { } entry || entry.IsLeaving) return;
        _interacted = true;
        entry.IsLeaving = true;
        entry.Fetch?.Cancel();

        if (entry.Link.IsExpanded || entry.Progress > 0.001)
        {
            entry.Link.IsExpanded = false;
            AnimateHot(entry, 0.0);
            entry.PendingExitAfterFold = true;
            entry.StartProgressSpring(0.0, null, useFoldSpring: true, instant: IsInstant);
            if (IsInstant)
            {
                entry.CardShown = false;
                BeginChipExit(entry);
            }
            else
            {
                EnsureAnimLoop();
            }
        }
        else
        {
            BeginChipExit(entry);
        }
        SyncImperativeUi();
        InvalidateStageLayout();
    }

    /// <summary>Clears the message and removes every link and card (cancelling pending fetches).</summary>
    public void Clear()
    {
        ClearAll(raiseRemoved: true);
        _model.Text = string.Empty;
        _model.Tokens.Clear();
        _model.CaretIndex = 0;
        _model.SelectionAnchor = 0;
        _model.EditorLayout = null;
        SyncImperativeUi();
        InvalidateStageLayout();
    }

    /// <summary>Restores the starting message, removes all links, and restarts autoplay after 1.1s.</summary>
    public void Replay()
    {
        CancelAutoPlay();
        ClearAll(raiseRemoved: true);
        _model.Text = _startingText;
        _model.Tokens.Clear();
        _model.CaretIndex = _model.Text.Length;
        _model.SelectionAnchor = _model.CaretIndex;
        _model.EditorLayout = null;
        _interacted = false;
        _autoPlayed = false;
        SetSendError(null);
        SyncImperativeUi();
        InvalidateStageLayout();
        StartAutoPlay();
    }

    /// <summary>Sends the current message (no-op if empty or already sending).</summary>
    public Task Send() => SendAsync();

    #endregion

    protected override void OnUnmount()
    {
        CancelAutoPlay();
        StopAnimLoop();
        CancelAllWaits();
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            _model.Entries[i].Dispose();
        }
        _model.Entries.Clear();
        _links.Clear();
    }

    protected override Node Build()
    {
        _ = _labelsOverride is null ? LinkUnfurlLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;

        _activeSamples = Samples is null ? LinkUnfurlSamples.Previews : Samples;
        _model.Placeholder = Placeholder;
        _model.LinkAccent = LinkAccent;
        _model.ContentShiftEnabled = fullMotion;

        if (!_initialized)
        {
            _initialized = true;
            _startingText = Text ?? LinkUnfurlSamples.Message;
            _lastTextProp = Text;
            _model.Text = _startingText;
            _model.CaretIndex = _model.Text.Length;
            _model.SelectionAnchor = _model.CaretIndex;
        }
        else if (Text is not null && !string.Equals(Text, _lastTextProp, StringComparison.Ordinal))
        {
            _lastTextProp = Text;
            _startingText = Text;
            if (!string.Equals(_model.Text, Text, StringComparison.Ordinal))
            {
                ClearAll(raiseRemoved: false);
                _model.Text = Text;
                _model.Tokens.Clear();
                _model.CaretIndex = _model.Text.Length;
                _model.SelectionAnchor = _model.CaretIndex;
                _model.EditorLayout = null;
            }
        }

        if (Width.HasValue)
        {
            double w = Math.Min(Width.Value, LinkUnfurlStageModel.ComposerMaxWidth);
            _isCompact = w < LinkUnfurlStageModel.CompactBreakpoint;
            _isTight = w < LinkUnfurlStageModel.TightBreakpoint;
            _model.IsCompact = _isCompact;
        }

        if (IsPaused)
        {
            CancelAutoPlay();
            for (int i = 0; i < _model.Entries.Count; i++)
            {
                var entry = _model.Entries[i];
                entry.JumpProgress(entry.Link.IsExpanded ? 1.0 : 0.0);
                entry.CardShown = entry.Link.IsExpanded;
            }
        }
        UpdateSweepState();

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            SyncImperativeUi();
            StartAutoPlay();
            return null;
        });

        // Build sample buttons in toolbar (stable refs so active/hover/aria updates cause zero DOM rebuilds)
        while (_sampleBtnRefs.Count < _activeSamples.Count)
        {
            _sampleBtnRefs.Add(new Ref<Element>());
        }

        var sampleNodes = new NodeList(_activeSamples.Count + 1);
        var tryLabel = new UIText(labels.Try)
        {
            Ref = _tryRef,
            Class = "shrink-0 select-none text-muted",
            Style = FormattableString.Invariant($"font-size:12px;line-height:16.8px;margin-right:4px;display:{(_isTight || _activeSamples.Count == 0 ? "none" : "inline-block")};"),
        };
        tryLabel.Attributes["aria-hidden"] = "true";
        tryLabel.Attributes["data-slot"] = "arc-link-unfurl-try";
        sampleNodes.Add(tryLabel);

        for (int i = 0; i < _activeSamples.Count; i++)
        {
            int idx = i;
            var sample = _activeSamples[i];
            bool active = FindByAddress(sample.Url) is not null;

            var iconSurface = new DrawingSurface
            {
                Width = 14f,
                Height = 14f,
                Class = "shrink-0 pointer-events-none",
                Draw = ctx =>
                {
                    var t = ArcThemeManager.PeekTokens();
                    LinkUnfurlArt.PaintFavicon(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), sample, ctx.TextEngine, t.Foreground, t.Surface);
                },
            };

            var sampleBtn = new UIButton
            {
                Key = sample.Address,
                Ref = _sampleBtnRefs[idx],
                AriaLabel = labels.SamplePaste(sample.SiteName),
                Class = ArcSpecialParts.Cn(
                    "inline-flex shrink-0 items-center rounded-pill border border-border-subtle cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    fullMotion ? "active:scale-[0.94] transition-transform" : null),
                Style = BuildSampleStyle(tokens, active),
                OnClick = e =>
                {
                    e.StopPropagation();
                    OnSampleClick(sample);
                },
                Children =
                [
                    iconSurface,
                    new UIText(sample.SiteName) { Class = "whitespace-nowrap leading-none pointer-events-none" },
                ],
            };
            sampleBtn.Attributes["type"] = "button";
            sampleBtn.Attributes["data-slot"] = "arc-link-unfurl-sample";
            sampleBtn.Attributes["data-added"] = active ? "true" : "false";
            sampleNodes.Add(sampleBtn);
        }

        // Send button: 36x36 circle rendered via DrawingSurface for smooth ArrowUp / Spinner / Check transitions
        var sendSurface = new DrawingSurface
        {
            Ref = _sendSurfaceRef,
            Width = 36f,
            Height = 36f,
            Class = "block pointer-events-none",
            Draw = ctx =>
            {
                var t = ArcThemeManager.PeekTokens();
                LinkUnfurlCanvasPainter.PaintSendButton(
                    ctx.DrawingContext,
                    new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                    t,
                    _isSending,
                    _sentCheckTween.Value,
                    _spinnerAngle,
                    EffectiveMotionLevel == ArcMotionLevel.Full);
            },
        };

        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            AriaLabel = _isSending ? labels.Sending : labels.Send,
            Class = ArcSpecialParts.Cn(
                "ml-auto inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                fullMotion ? "active:scale-[0.94] transition-transform" : null),
            OnClick = e =>
            {
                e.StopPropagation();
                _ = SendAsync();
            },
            Children = [sendSurface],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-link-unfurl-send";
        sendBtn.Attributes["data-sending"] = _isSending ? "true" : "false";
        sendBtn.Attributes["data-sent"] = _isSent ? "true" : "false";

        // Unified Editor + Inline Chips + Continuous Unfurl Morph Card Lane DrawingSurface
        var stageSurface = new DrawingSurface
        {
            Ref = _stageRef,
            TabIndex = 0,
            Role = Role.TextBox,
            AriaLabel = Label,
            ClipToBounds = false,
            TextInputClient = _textInputClient,
            Class = "block w-full outline-none",
            Style = "min-height:80px;cursor:text;",
            Measure = ctx => LinkUnfurlCanvasPainter.MeasureStage(_model, ctx.TextEngine, ctx.AvailableWidth),
            Draw = ctx => LinkUnfurlCanvasPainter.PaintStage(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, _model, ArcThemeManager.PeekTokens()),
            OnContentBoxChanged = (box, _) => HandleStageSizeChanged(box.Width),
            OnFocus = _ =>
            {
                _model.IsFocused = true;
                _model.CaretVisible = true;
                _caretBlinkElapsed = 0.0;
                ApplyComposerBorder();
                EnsureAnimLoop();
                InvalidateStagePaint();
            },
            OnBlur = _ =>
            {
                _model.IsFocused = false;
                _model.CaretVisible = false;
                ApplyComposerBorder();
                InvalidateStagePaint();
            },
            OnKeyDown = HandleStageKeyDown,
            OnPointerDown = HandleStagePointerDown,
            OnPointerMove = HandleStagePointerMove,
            OnPointerUp = HandleStagePointerUp,
            OnPointerLeave = _ =>
            {
                if (_model.HoveredHit.Kind != LinkUnfurlHitKind.None)
                {
                    _model.HoveredHit = default;
                    UpdateStageCursor();
                    InvalidateStagePaint();
                }
            },
        };
        stageSurface.Attributes["data-slot"] = "arc-link-unfurl-input";
        stageSurface.Attributes["aria-multiline"] = "true";

        string toolbarPadding = _isCompact ? "8px 10px 10px 14px" : "10px 12px 12px 18px";
        var toolbar = new Div
        {
            Ref = _toolbarRef,
            Class = "flex items-center justify-between gap-2",
            Style = "padding:" + toolbarPadding + ";",
            Children =
            [
                new Div
                {
                    Class = "flex flex-1 flex-nowrap items-center gap-1 min-w-0 overflow-hidden",
                    Children = _activeSamples.Count == 0 ? [] : sampleNodes,
                },
                sendBtn,
            ],
        };
        toolbar.Attributes["data-slot"] = "arc-link-unfurl-toolbar";

        string composerStyle = Width.HasValue
            ? FormattableString.Invariant($"width:{Width.Value:0.##}px;max-width:576px;border-radius:26px;background:{ArcSpecialParts.CssColor(tokens.Surface)};border:1px solid {ArcSpecialParts.CssColor(_model.IsFocused ? tokens.BorderStrong : tokens.Border)};")
            : FormattableString.Invariant($"max-width:576px;border-radius:26px;background:{ArcSpecialParts.CssColor(tokens.Surface)};border:1px solid {ArcSpecialParts.CssColor(_model.IsFocused ? tokens.BorderStrong : tokens.Border)};");

        var composer = new Div
        {
            Ref = _composerRef,
            Class = "flex w-full flex-col transition-colors",
            Style = composerStyle,
            Children = [stageSurface, toolbar],
        };
        composer.Attributes["data-slot"] = "arc-link-unfurl-composer";

        // Error alert surface under the composer (zero DOM rebuilds when showing/clearing errors)
        var errorSurface = new DrawingSurface
        {
            Ref = _errorSurfaceRef,
            Role = Role.Alert,
            Class = "block w-full",
            Style = "padding:0 12px;",
            Measure = ctx => MeasureErrorSurface(ctx.TextEngine, ctx.AvailableWidth),
            Draw = ctx => PaintErrorSurface(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens()),
        };
        errorSurface.Attributes["data-slot"] = "arc-link-unfurl-error";
        errorSurface.Attributes["aria-live"] = "assertive";

        string rootStyle = Width.HasValue
            ? FormattableString.Invariant($"width:{Width.Value:0.##}px;max-width:576px;")
            : "max-width:576px;";

        var root = ArcSpecialParts.Style(
            new Div
            {
                Ref = _rootRef,
                Style = rootStyle,
                Children = [composer, errorSurface],
            },
            "arc-link-unfurl",
            "flex w-full flex-col gap-2 text-foreground",
            Class,
            Rest);
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-tight"] = _isTight ? "true" : "false";
        root.Attributes["data-sending"] = _isSending ? "true" : "false";
        root.Attributes["data-dragging"] = _dragActive ? "true" : "false";
        root.Attributes["data-error"] = _sendError is not null ? "true" : "false";
        root.Attributes["data-link-count"] = _links.Count.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-expanded-count"] = CountExpanded().ToString(CultureInfo.InvariantCulture);
        return root;
    }

    #region Responsive & Imperative Sync

    private void HandleStageSizeChanged(float width)
    {
        if (width <= 1f) return;
        float clamped = MathF.Min(width, LinkUnfurlStageModel.ComposerMaxWidth);
        bool nextCompact = clamped < LinkUnfurlStageModel.CompactBreakpoint;
        bool nextTight = clamped < LinkUnfurlStageModel.TightBreakpoint;
        if (nextCompact == _isCompact && nextTight == _isTight) return;

        _isCompact = nextCompact;
        _isTight = nextTight;
        _model.IsCompact = nextCompact;

        if (_toolbarRef.Current is { IsAttached: true } tb)
        {
            tb.SetStyleOverride("padding", _isCompact ? "8px 10px 10px 14px" : "10px 12px 12px 18px");
        }
        if (_tryRef.Current is { IsAttached: true } tryEl)
        {
            tryEl.SetStyleOverride("display", _isTight || _activeSamples.Count == 0 ? "none" : "inline-block");
        }
        SyncRootDataAttributes();
        InvalidateStageLayout();
    }

    private void ApplyComposerBorder()
    {
        if (_composerRef.Current is { IsAttached: true } el)
        {
            var t = ArcThemeManager.PeekTokens();
            el.SetStyleOverride("border-color", ArcSpecialParts.CssColor(_model.IsFocused ? t.BorderStrong : t.Border));
        }
    }

    private void SyncImperativeUi()
    {
        SyncRootDataAttributes();
        UpdateSampleButtonsImperative();
        UpdateSendButtonImperative();
        ApplyComposerBorder();
    }

    private void SyncRootDataAttributes()
    {
        if (_rootRef.Current is not { IsAttached: true } root) return;
        root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
        root.SetAttributeOverride("data-tight", _isTight ? "true" : "false");
        root.SetAttributeOverride("data-sending", _isSending ? "true" : "false");
        root.SetAttributeOverride("data-dragging", _dragActive ? "true" : "false");
        root.SetAttributeOverride("data-error", _sendError is not null ? "true" : "false");
        root.SetAttributeOverride("data-link-count", _links.Count.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeOverride("data-expanded-count", CountExpanded().ToString(CultureInfo.InvariantCulture));
    }

    private void UpdateSampleButtonsImperative()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var labels = EffectiveLabels;
        for (int i = 0; i < _activeSamples.Count && i < _sampleBtnRefs.Count; i++)
        {
            if (_sampleBtnRefs[i].Current is not { IsAttached: true } btn) continue;
            var sample = _activeSamples[i];
            var entry = FindByAddress(sample.Url);
            bool active = entry is not null;
            btn.SetAttributeOverride("data-added", active ? "true" : "false");
            btn.SetStyleOverride("background-color", active ? ArcSpecialParts.CssColor(tokens.SurfaceMuted) : "transparent");
            btn.SetStyleOverride("color", ArcSpecialParts.CssColor(active ? tokens.Foreground : tokens.TextSecondary));
            btn.SetStyleOverride("pointer-events", _isSending ? "none" : "auto");
            btn.SetStyleOverride("opacity", _isSending ? "0.6" : "1");

            string aria = entry switch
            {
                null => labels.SamplePaste(sample.SiteName),
                { Link.Status: LinkUnfurlStatus.Loading } => labels.SampleLoading(sample.SiteName),
                { Link.IsExpanded: true } => labels.SampleCollapse(sample.SiteName),
                { Link.Status: LinkUnfurlStatus.Ready } => labels.SampleShow(sample.SiteName),
                _ => labels.SamplePaste(sample.SiteName),
            };
            btn.SetAttributeOverride("aria-label", aria);
        }
    }

    private void UpdateSendButtonImperative()
    {
        if (_sendBtnRef.Current is { IsAttached: true } btn)
        {
            var labels = EffectiveLabels;
            btn.SetAttributeOverride("aria-label", _isSending ? labels.Sending : labels.Send);
            btn.SetAttributeOverride("data-sending", _isSending ? "true" : "false");
            btn.SetAttributeOverride("data-sent", _isSent ? "true" : "false");
        }
        if (_sendSurfaceRef.Current is DrawingSurfaceElement sendSurf)
        {
            sendSurf.InvalidatePaint();
        }
    }

    private static string BuildSampleStyle(ArcDesignTokens tokens, bool active) =>
        FormattableString.Invariant(
            $"height:32px;padding:0 11px 0 9px;gap:6px;font-size:12px;background-color:{(active ? ArcSpecialParts.CssColor(tokens.SurfaceMuted) : "transparent")};color:{ArcSpecialParts.CssColor(active ? tokens.Foreground : tokens.TextSecondary)};");

    private Size MeasureErrorSurface(TextEngine engine, float availableWidth)
    {
        if (string.IsNullOrEmpty(_sendError))
        {
            return new Size(0f, 0f);
        }
        float w = float.IsFinite(availableWidth) && availableWidth > 24f
            ? availableWidth - 24f
            : LinkUnfurlStageModel.ComposerMaxWidth - 24f;
        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(16.8f),
            TextStyle = new TextStyle
            {
                FontSize = 12f,
                Color = Color.Black,
            },
        };
        var layout = engine.CreateLayout(_sendError, style, w);
        return new Size(w + 24f, layout.Height);
    }

    private void PaintErrorSurface(DrawingContext dc, Rect box, TextEngine engine, ArcDesignTokens tokens)
    {
        if (string.IsNullOrEmpty(_sendError) || box.Width <= 1f || box.Height <= 1f) return;
        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(16.8f),
            TextStyle = new TextStyle
            {
                FontSize = 12f,
                Color = tokens.Danger,
            },
        };
        var layout = engine.CreateLayout(_sendError, style, MathF.Max(16f, box.Width));
        layout.Paint(dc, new Point(0f, 0f), new Paint(tokens.Danger));
    }

    private void SetSendError(string? message)
    {
        _sendError = message;
        if (_errorSurfaceRef.Current is DrawingSurfaceElement errSurf)
        {
            errSurf.SetAttributeOverride("data-error-text", message ?? string.Empty);
            errSurf.InvalidateLayout();
        }
        SyncRootDataAttributes();
    }

    #endregion

    #region Autoplay & Scheduler

    private void StartAutoPlay()
    {
        if (_autoPlayed || !AutoPlay || IsPaused || _interacted || _activeSamples.Count == 0)
        {
            return;
        }
        _autoPlayed = true;
        CancelAutoPlay();
        var cts = new CancellationTokenSource();
        _autoPlayCts = cts;
        _ = RunAutoPlayAsync(cts);
    }

    private async Task RunAutoPlayAsync(CancellationTokenSource cts)
    {
        try
        {
            await DelayClockAsync(AutoPlayDelay, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (!IsMounted || cts.IsCancellationRequested || _interacted || IsPaused || !AutoPlay || _activeSamples.Count == 0)
        {
            return;
        }
        string firstUrl = _activeSamples[0].Url;
        if (FindByAddress(firstUrl) is null)
        {
            AddLink(firstUrl, atEnd: true);
        }
    }

    private void CancelAutoPlay()
    {
        _autoPlayCts?.Cancel();
        _autoPlayCts?.Dispose();
        _autoPlayCts = null;
    }

    private Task DelayClockAsync(TimeSpan delay, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }
        double seconds = Math.Max(0.0, delay.TotalSeconds);
        if (seconds <= 1e-6)
        {
            return Task.CompletedTask;
        }
        var wait = new ScheduledWait
        {
            DueSec = _clockSec + seconds,
            Tcs = new TaskCompletionSource<bool>(),
        };
        if (cancellationToken.CanBeCanceled)
        {
            wait.Registration = cancellationToken.Register(() =>
            {
                _waits.Remove(wait);
                wait.Tcs.TrySetCanceled(cancellationToken);
            });
        }
        _waits.Add(wait);
        EnsureAnimLoop();
        return wait.Tcs.Task;
    }

    private void CancelAllWaits()
    {
        for (int i = 0; i < _waits.Count; i++)
        {
            _waits[i].Registration.Dispose();
            _waits[i].Tcs.TrySetCanceled();
        }
        _waits.Clear();
    }

    #endregion

    #region Link Lifecycle & Fetching

    private void OnSampleClick(LinkUnfurlPreview sample)
    {
        if (_isSending) return;
        _interacted = true;
        CancelAutoPlay();
        if (FindByAddress(sample.Url) is { } existing)
        {
            ActivateEntry(existing);
            return;
        }
        AddLink(sample.Url, atEnd: false);
    }

    private LinkUnfurlEntryState? AddLink(string address, bool atEnd)
    {
        if (_isSending || !LinkUnfurlAddress.TryParse(address, out string url))
        {
            return null;
        }

        var entry = CreateEntry(address, url);
        int start = atEnd ? _model.Text.Length : Math.Min(_model.SelectionAnchor, _model.CaretIndex);
        int end = atEnd ? _model.Text.Length : Math.Max(_model.SelectionAnchor, _model.CaretIndex);
        start = SnapOutOfToken(start, forward: false);
        end = SnapOutOfToken(end, forward: true);

        string oldText = _model.Text;
        bool needLeadingSpace = start > 0 && !char.IsWhiteSpace(oldText[start - 1]);
        bool needTrailingSpace = end >= oldText.Length || !char.IsWhiteSpace(oldText[end]);
        string prefixSpace = needLeadingSpace ? " " : string.Empty;
        string suffixSpace = needTrailingSpace ? " " : string.Empty;
        string insertion = prefixSpace + address + suffixSpace;

        int tokenStart = start + prefixSpace.Length;
        int tokenEnd = tokenStart + address.Length;

        string nextText = string.Concat(oldText.AsSpan(0, start), insertion, oldText.AsSpan(end));
        int delta = insertion.Length - (end - start);
        ReconcileTokensForEdit(start, end, delta);

        _model.Text = nextText;
        _model.Tokens.Add(new TokenSpan(TokenKind, entry.Id, address, tokenStart, tokenEnd));
        _model.Tokens.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        _model.CaretIndex = tokenEnd + suffixSpace.Length;
        _model.SelectionAnchor = _model.CaretIndex;
        _model.EditorLayout = null;
        SetSendError(null);

        SortEntriesByTokens();
        SyncImperativeUi();
        InvalidateStageLayout();

        LinkAdded?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
        StartResolve(entry);
        return entry;
    }

    private LinkUnfurlEntryState CreateEntry(string address, string url)
    {
        string id = "link-" + (++_counter).ToString(CultureInfo.InvariantCulture);
        var link = new LinkUnfurlLink(id, url, address);
        var entry = new LinkUnfurlEntryState(link);
        if (_stageRef.Current is DrawingSurfaceElement surf && surf.TextEngine is { } te)
        {
            float nat = LinkUnfurlCanvasPainter.MeasureChipNaturalWidth(te, entry.Label);
            entry.ShownWidth = nat;
            entry.TargetWidth = nat;
            entry.Width.Jump(nat);
        }
        _model.Entries.Add(entry);
        _links.Add(link);
        return entry;
    }

    private void StartResolve(LinkUnfurlEntryState entry)
    {
        entry.Fetch?.Cancel();
        entry.Fetch?.Dispose();
        var cts = new CancellationTokenSource();
        entry.Fetch = cts;
        entry.Link.Status = LinkUnfurlStatus.Loading;
        entry.Link.Preview = null;
        SetEntryLabel(entry, LinkUnfurlAddress.ShortForm(entry.Link.Url), animate: true);
        UpdateSweepState();
        SyncImperativeUi();
        InvalidateStagePaint();
        _ = ResolveAsync(entry, cts);
    }

    private async Task ResolveAsync(LinkUnfurlEntryState entry, CancellationTokenSource cts)
    {
        LinkUnfurlPreview? preview;
        try
        {
            var resolver = Resolver ?? DefaultResolveAsync;
            preview = await resolver(entry.Link.Url, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            preview = null;
        }

        if (!IsMounted || cts.IsCancellationRequested || entry.IsRemoved || !_model.Entries.Contains(entry))
        {
            return;
        }

        entry.Fetch = null;
        cts.Dispose();

        if (preview is null)
        {
            entry.Link.Status = LinkUnfurlStatus.Failed;
            SetEntryLabel(entry, LinkUnfurlAddress.ShortForm(entry.Link.Url), animate: true);
            UpdateSweepState();
            SyncImperativeUi();
            InvalidateStageLayout();
            LinkResolved?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
            return;
        }

        entry.Link.Preview = preview;
        entry.Link.Status = LinkUnfurlStatus.Ready;
        entry.HasCard = true;
        SetEntryLabel(entry, preview.Title, animate: true);

        if (IsInstant)
        {
            entry.Reveal.Jump(1.0);
            entry.Pop.Jump(1.0);
        }
        else
        {
            double s = EffectiveSpeed;
            entry.Reveal.Jump(0.0);
            entry.Pop.Jump(0.0);
            entry.Reveal.AnimateTo(1.0, ChipMorphSeconds / s, curve: 0);
            entry.Pop.AnimateTo(1.0, FaviconPopSeconds / s, curve: 0);
            EnsureAnimLoop();
        }

        UpdateSweepState();
        SyncImperativeUi();
        InvalidateStageLayout();

        OnLinkResolved?.Invoke(preview);
        LinkResolved?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));

        if (AutoExpand)
        {
            Expand(entry);
        }
    }

    private async Task<LinkUnfurlPreview?> DefaultResolveAsync(string url, CancellationToken cancellationToken)
    {
        LinkUnfurlPreview? sample = null;
        for (int i = 0; i < _activeSamples.Count; i++)
        {
            if (LinkUnfurlAddress.SameAddress(_activeSamples[i].Url, url))
            {
                sample = _activeSamples[i];
                break;
            }
        }
        TimeSpan wait = SimulatedFetch + (sample?.HasMedia == true ? ImageDecode : TimeSpan.Zero);
        TimeSpan scaled = TimeSpan.FromTicks((long)(wait.Ticks / EffectiveSpeed));
        await DelayClockAsync(scaled, cancellationToken);
        return sample ?? LinkUnfurlAddress.PlainPreview(url);
    }

    private void SetEntryLabel(LinkUnfurlEntryState entry, string label, bool animate)
    {
        entry.Label = label;
        if (_stageRef.Current is not DrawingSurfaceElement surf || surf.TextEngine is not { } te)
        {
            entry.ShownWidth = double.NaN;
            entry.TargetWidth = double.NaN;
            InvalidateStageLayout();
            return;
        }
        double target = LinkUnfurlCanvasPainter.MeasureChipNaturalWidth(te, label);
        entry.TargetWidth = target;
        if (double.IsNaN(entry.ShownWidth) || !animate || IsInstant)
        {
            entry.ShownWidth = target;
            entry.Width.Jump(target);
            InvalidateStageLayout();
            return;
        }
        entry.Width.Jump(entry.ShownWidth);
        entry.Width.AnimateTo(target, ChipMorphSeconds / EffectiveSpeed, curve: 0);
        EnsureAnimLoop();
    }

    private void Expand(LinkUnfurlEntryState entry)
    {
        if (entry.Link.Status != LinkUnfurlStatus.Ready || entry.Link.Preview is null ||
            entry.IsLeaving || entry.IsRemoved || entry.Link.IsExpanded)
        {
            return;
        }
        entry.Link.IsExpanded = true;
        entry.HasCard = true;
        entry.CardShown = true;
        AnimateHot(entry, 1.0);
        entry.StartProgressSpring(1.0, initialVelocity: null, useFoldSpring: false, instant: IsInstant);
        if (!IsInstant)
        {
            EnsureAnimLoop();
        }
        SyncImperativeUi();
        InvalidateStageLayout();
        PreviewToggled?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
    }

    private void Collapse(LinkUnfurlEntryState entry, double? velocity = null)
    {
        if (!entry.Link.IsExpanded || entry.IsLeaving)
        {
            return;
        }
        entry.Link.IsExpanded = false;
        AnimateHot(entry, 0.0);
        entry.StartProgressSpring(0.0, velocity, useFoldSpring: true, instant: IsInstant);
        if (IsInstant)
        {
            entry.CardShown = false;
        }
        else
        {
            EnsureAnimLoop();
        }
        SyncImperativeUi();
        InvalidateStageLayout();
        PreviewToggled?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
    }

    private void AnimateHot(LinkUnfurlEntryState entry, double target)
    {
        // Color tint transition: kept under Reduced motion, instant only under Off or IsPaused
        if (IsPaused || EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            entry.Hot.Jump(target);
            InvalidateStagePaint();
            return;
        }
        entry.Hot.AnimateTo(target, HotTintSeconds, curve: 2);
        EnsureAnimLoop();
    }

    private void BeginChipExit(LinkUnfurlEntryState entry)
    {
        entry.PendingExitAfterFold = false;
        if (IsInstant)
        {
            entry.Exit.Jump(0.0);
            FinishRemoveEntry(entry);
            return;
        }
        entry.PendingDeleteAfterExit = true;
        entry.Exit.AnimateTo(0.0, LinkExitSeconds, curve: 1);
        EnsureAnimLoop();
    }

    private void FinishRemoveEntry(LinkUnfurlEntryState entry)
    {
        entry.PendingDeleteAfterExit = false;
        if (!_model.Entries.Contains(entry)) return;
        DeleteLinkText(entry);
        ForgetEntry(entry);
        SyncImperativeUi();
        InvalidateStageLayout();
        LinkRemoved?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
    }

    private void RemovedByEditing(LinkUnfurlEntryState entry)
    {
        entry.IsRemoved = true;
        entry.Fetch?.Cancel();
        _links.Remove(entry.Link);
        UpdateSweepState();
        LinkRemoved?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));

        if (entry.CardShown && entry.Progress > 0.001 && !IsInstant)
        {
            entry.FoldsInPlace = true;
            entry.Link.IsExpanded = false;
            entry.PendingDropAfterFold = true;
            entry.StartProgressSpring(0.0, null, useFoldSpring: true, instant: false);
            EnsureAnimLoop();
        }
        else
        {
            ForgetEntry(entry);
        }
        SyncImperativeUi();
        InvalidateStageLayout();
    }

    private void ForgetEntry(LinkUnfurlEntryState entry)
    {
        entry.IsRemoved = true;
        entry.CardShown = false;
        _model.Entries.Remove(entry);
        _links.Remove(entry.Link);
        entry.Dispose();
        UpdateSweepState();
    }

    private void ClearAll(bool raiseRemoved)
    {
        var snapshot = _model.Entries.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            var entry = snapshot[i];
            entry.Fetch?.Cancel();
            entry.IsLeaving = true;
            if (raiseRemoved)
            {
                LinkRemoved?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
            }
            ForgetEntry(entry);
        }
    }

    private void DeleteLinkText(LinkUnfurlEntryState entry)
    {
        TokenSpan? found = null;
        for (int i = 0; i < _model.Tokens.Count; i++)
        {
            if (string.Equals(_model.Tokens[i].Id, entry.Id, StringComparison.Ordinal))
            {
                found = _model.Tokens[i];
                break;
            }
        }
        if (found is null) return;

        string text = _model.Text;
        int start = Math.Clamp(found.Start, 0, text.Length);
        int end = Math.Clamp(found.End, start, text.Length);
        if (end < text.Length && text[end] == ' ')
        {
            end++;
        }
        int removed = end - start;
        _model.Text = string.Concat(text.AsSpan(0, start), text.AsSpan(end));

        for (int i = _model.Tokens.Count - 1; i >= 0; i--)
        {
            var tok = _model.Tokens[i];
            if (string.Equals(tok.Id, entry.Id, StringComparison.Ordinal))
            {
                _model.Tokens.RemoveAt(i);
            }
            else if (tok.Start >= end)
            {
                _model.Tokens[i] = tok with { Start = tok.Start - removed, End = tok.End - removed };
            }
        }

        int caret = _model.CaretIndex;
        int nextCaret = caret >= end ? caret - removed : caret > start ? start : caret;
        _model.CaretIndex = Math.Clamp(nextCaret, 0, _model.Text.Length);
        _model.SelectionAnchor = _model.CaretIndex;
        _model.EditorLayout = null;
    }

    private void ActivateEntry(LinkUnfurlEntryState entry)
    {
        switch (entry.Link.Status)
        {
            case LinkUnfurlStatus.Ready:
                TogglePreview(entry.Id);
                break;
            case LinkUnfurlStatus.Failed:
                Retry(entry.Id);
                break;
        }
    }

    private void UpdateSweepState()
    {
        bool anyLoading = false;
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            if (_model.Entries[i].Link.Status == LinkUnfurlStatus.Loading)
            {
                anyLoading = true;
                break;
            }
        }
        bool wantSweep = anyLoading && !IsPaused && EffectiveMotionLevel == ArcMotionLevel.Full;
        _model.IsSweeping = wantSweep;
        if (wantSweep)
        {
            EnsureAnimLoop();
        }
        else
        {
            _model.SweepPhase = 0.0;
        }
    }

    private void SortEntriesByTokens()
    {
        var order = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < _model.Tokens.Count; i++)
        {
            order[_model.Tokens[i].Id] = _model.Tokens[i].Start;
        }
        _model.Entries.Sort((a, b) =>
        {
            int pa = order.TryGetValue(a.Id, out int sa) ? sa : int.MaxValue;
            int pb = order.TryGetValue(b.Id, out int sb) ? sb : int.MaxValue;
            return pa.CompareTo(pb);
        });
        _links.Clear();
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            if (!_model.Entries[i].IsRemoved)
            {
                _links.Add(_model.Entries[i].Link);
            }
        }
    }

    #endregion

    #region Send Choreography

    internal LinkUnfurlMessage BuildMessage()
    {
        var previews = new List<LinkUnfurlPreview>();
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            var entry = _model.Entries[i];
            if (!entry.IsLeaving && !entry.IsRemoved && entry.Link is { Status: LinkUnfurlStatus.Ready, Preview: { } preview })
            {
                previews.Add(preview);
            }
        }
        return new LinkUnfurlMessage(_model.Text, previews);
    }

    private async Task SendAsync()
    {
        _interacted = true;
        CancelAutoPlay();
        if (_isSending) return;

        var message = BuildMessage();
        if (string.IsNullOrWhiteSpace(message.Text)) return;

        var args = new LinkUnfurlSendRequestedEventArgs(message);
        SendRequested?.Invoke(this, args);
        if (args.Cancel) return;

        OnSend?.Invoke(message.Text, message.Previews);

        Task? pending = args.Pending;
        if (SendHandler is { } handler)
        {
            Task sent;
            try
            {
                sent = handler(message);
            }
            catch (Exception ex)
            {
                sent = Task.FromException(ex);
            }
            pending = pending is null ? sent : Task.WhenAll(pending, sent);
        }

        SetSendError(null);
        if (pending is not null && !pending.IsCompletedSuccessfully)
        {
            SetSendingState(true);
            try
            {
                await pending;
            }
            catch (Exception ex)
            {
                SetSendingState(false);
                SetSendError(FormatSendError(ex));
                return;
            }
            SetSendingState(false);
        }

        if (!IsMounted) return;
        await PlaySentSequenceAsync();
    }

    private string FormatSendError(Exception ex)
    {
        var inner = ex is AggregateException { InnerException: { } first } ? first : ex;
        return inner is OperationCanceledException || string.IsNullOrWhiteSpace(inner.Message)
            ? EffectiveLabels.SendFailed
            : inner.Message;
    }

    private void SetSendingState(bool sending)
    {
        _isSending = sending;
        _model.IsSending = sending;
        if (sending)
        {
            EnsureAnimLoop();
        }
        SyncImperativeUi();
        InvalidateStagePaint();
    }

    private async Task PlaySentSequenceAsync()
    {
        int generation = ++_sendGeneration;
        _isSent = true;
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _sentCheckTween.Jump(1.0);
        }
        else
        {
            _sentCheckTween.AnimateTo(1.0, SendCheckTweenSeconds, curve: 2);
            EnsureAnimLoop();
        }
        UpdateSendButtonImperative();
        _ = HoldSentCheckAsync(generation);

        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Off)
        {
            _model.ContentExitingOut = true;
            _model.ContentShiftEnabled = motion == ArcMotionLevel.Full;
            _contentExitTween.Jump(0.0);
            _contentExitTween.AnimateTo(1.0, ContentExitSeconds, curve: 1);
            _sendExitRunning = true;
            _sendExitTcs = new TaskCompletionSource<bool>();
            EnsureAnimLoop();
            await _sendExitTcs.Task;
            if (!IsMounted) return;
        }

        float oldHeight = _model.LastMeasuredHeight;
        ClearAll(raiseRemoved: true);
        _model.Text = string.Empty;
        _model.Tokens.Clear();
        _model.CaretIndex = 0;
        _model.SelectionAnchor = 0;
        _model.EditorLayout = null;
        SyncImperativeUi();

        if (motion == ArcMotionLevel.Full && oldHeight > 0f)
        {
            _model.HeightSettleFrom = oldHeight;
            _model.HeightSettleProgress = 0.0;
            _heightSettleTween.Jump(0.0);
            _heightSettleTween.AnimateTo(1.0, HeightSettleSeconds, curve: 2);
            EnsureAnimLoop();
        }
        else
        {
            _model.HeightSettleFrom = null;
            _model.HeightSettleProgress = 1.0;
        }
        InvalidateStageLayout();

        if (motion != ArcMotionLevel.Off)
        {
            _model.ContentExitingOut = false;
            _contentExitTween.AnimateTo(0.0, ContentEnterSeconds, curve: 2, delaySec: ContentEnterDelaySeconds);
            _sendEnterRunning = true;
            _sendEnterTcs = new TaskCompletionSource<bool>();
            EnsureAnimLoop();
            await _sendEnterTcs.Task;
        }
        else
        {
            _contentExitTween.Jump(0.0);
            _model.ContentExit = 0.0;
            InvalidateStagePaint();
        }
    }

    private async Task HoldSentCheckAsync(int generation)
    {
        try
        {
            await DelayClockAsync(SentHold);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (!IsMounted || generation != _sendGeneration) return;
        _isSent = false;
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _sentCheckTween.Jump(0.0);
        }
        else
        {
            _sentCheckTween.AnimateTo(0.0, SendCheckTweenSeconds, curve: 2);
            EnsureAnimLoop();
        }
        UpdateSendButtonImperative();
    }

    #endregion

    #region Text Editing & Keyboard Handling

    private void HandleTextCommit(string committed)
    {
        _interacted = true;
        CancelAutoPlay();
        int start = Math.Min(_model.SelectionAnchor, _model.CaretIndex);
        int end = Math.Max(_model.SelectionAnchor, _model.CaretIndex);
        ReplaceDocumentRange(start, end, committed, detectConversion: true);
    }

    private void ReplaceDocumentRange(int start, int end, string replacement, bool detectConversion)
    {
        if (_isSending) return;
        string oldText = _model.Text;
        start = Math.Clamp(start, 0, oldText.Length);
        end = Math.Clamp(end, start, oldText.Length);
        start = SnapOutOfToken(start, forward: false);
        end = SnapOutOfToken(end, forward: true);

        string nextText = string.Concat(oldText.AsSpan(0, start), replacement, oldText.AsSpan(end));
        int delta = replacement.Length - (end - start);

        var removedEntries = ReconcileTokensForEdit(start, end, delta);
        _model.Text = nextText;
        _model.CaretIndex = start + replacement.Length;
        _model.SelectionAnchor = _model.CaretIndex;
        _model.EditorLayout = null;
        _model.CaretVisible = true;
        _caretBlinkElapsed = 0.0;
        SetSendError(null);

        for (int i = 0; i < removedEntries.Count; i++)
        {
            RemovedByEditing(removedEntries[i]);
        }

        if (detectConversion && LinkUnfurlAddress.FindConversion(oldText, nextText, _model.Tokens) is { } conv)
        {
            ConvertRangeToLink(conv.Start, conv.Address, conv.Typed);
        }
        else
        {
            SortEntriesByTokens();
            SyncImperativeUi();
            InvalidateStageLayout();
        }
    }

    private void ConvertRangeToLink(int start, string address, bool typed)
    {
        if (_isSending || !LinkUnfurlAddress.TryParse(address, out string url)) return;
        string text = _model.Text;
        if (start < 0 || start + address.Length > text.Length ||
            string.CompareOrdinal(text, start, address, 0, address.Length) != 0 ||
            LinkUnfurlAddress.Covered(_model.Tokens, start, start + address.Length))
        {
            return;
        }

        var entry = CreateEntry(address, url);
        _model.Tokens.Add(new TokenSpan(TokenKind, entry.Id, address, start, start + address.Length));
        _model.Tokens.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        if (typed)
        {
            int after = Math.Min(text.Length, start + address.Length + 1);
            _model.CaretIndex = after;
            _model.SelectionAnchor = after;
        }
        else
        {
            _model.CaretIndex = start + address.Length;
            _model.SelectionAnchor = _model.CaretIndex;
        }
        _model.EditorLayout = null;
        SortEntriesByTokens();
        SyncImperativeUi();
        InvalidateStageLayout();

        LinkAdded?.Invoke(this, new LinkUnfurlLinkEventArgs(entry.Link));
        StartResolve(entry);
    }

    private List<LinkUnfurlEntryState> ReconcileTokensForEdit(int editStart, int editEnd, int delta)
    {
        var removed = new List<LinkUnfurlEntryState>();
        for (int i = _model.Tokens.Count - 1; i >= 0; i--)
        {
            var tok = _model.Tokens[i];
            if (tok.End <= editStart)
            {
                continue;
            }
            if (tok.Start >= editEnd)
            {
                _model.Tokens[i] = tok with { Start = tok.Start + delta, End = tok.End + delta };
            }
            else
            {
                _model.Tokens.RemoveAt(i);
                if (FindEntry(tok.Id) is { } entry && !entry.IsLeaving)
                {
                    removed.Add(entry);
                }
            }
        }
        return removed;
    }

    private int SnapOutOfToken(int offset, bool forward)
    {
        for (int i = 0; i < _model.Tokens.Count; i++)
        {
            var t = _model.Tokens[i];
            if (offset > t.Start && offset < t.End)
            {
                return forward ? t.End : t.Start;
            }
        }
        return offset;
    }

    private void HandleStageKeyDown(KeyEvent e)
    {
        _interacted = true;
        CancelAutoPlay();
        if (_isSending) return;

        bool shift = e.Modifiers.HasFlag(KeyModifiers.Shift);
        bool alt = e.Modifiers.HasFlag(KeyModifiers.Alt);
        bool cmdOrCtrl = e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta);

        if (e.Key == "Enter")
        {
            if (alt)
            {
                e.PreventDefault();
                ToggleLinkBeforeCaret();
                return;
            }
            if (shift)
            {
                e.PreventDefault();
                HandleTextCommit("\n");
                return;
            }
            e.PreventDefault();
            _ = SendAsync();
            return;
        }

        if (cmdOrCtrl && (e.Key == "a" || e.Key == "A"))
        {
            e.PreventDefault();
            _model.SelectionAnchor = 0;
            _model.CaretIndex = _model.Text.Length;
            InvalidateStagePaint();
            return;
        }

        if (e.Key == "Backspace")
        {
            e.PreventDefault();
            if (_model.SelectionAnchor != _model.CaretIndex)
            {
                ReplaceDocumentRange(Math.Min(_model.SelectionAnchor, _model.CaretIndex), Math.Max(_model.SelectionAnchor, _model.CaretIndex), string.Empty, false);
                return;
            }
            if (_model.CaretIndex <= 0) return;

            // Atomic link removal if caret sits immediately after a link token
            for (int i = 0; i < _model.Tokens.Count; i++)
            {
                if (_model.Tokens[i].End == _model.CaretIndex)
                {
                    ReplaceDocumentRange(_model.Tokens[i].Start, _model.Tokens[i].End, string.Empty, false);
                    return;
                }
            }
            ReplaceDocumentRange(_model.CaretIndex - 1, _model.CaretIndex, string.Empty, false);
            return;
        }

        if (e.Key == "Delete")
        {
            e.PreventDefault();
            if (_model.SelectionAnchor != _model.CaretIndex)
            {
                ReplaceDocumentRange(Math.Min(_model.SelectionAnchor, _model.CaretIndex), Math.Max(_model.SelectionAnchor, _model.CaretIndex), string.Empty, false);
                return;
            }
            if (_model.CaretIndex >= _model.Text.Length) return;
            for (int i = 0; i < _model.Tokens.Count; i++)
            {
                if (_model.Tokens[i].Start == _model.CaretIndex)
                {
                    ReplaceDocumentRange(_model.Tokens[i].Start, _model.Tokens[i].End, string.Empty, false);
                    return;
                }
            }
            ReplaceDocumentRange(_model.CaretIndex, _model.CaretIndex + 1, string.Empty, false);
            return;
        }

        if (e.Key == "ArrowLeft")
        {
            e.PreventDefault();
            int next = Math.Max(0, _model.CaretIndex - 1);
            next = SnapOutOfToken(next, forward: false);
            MoveCaret(next, shift);
            return;
        }

        if (e.Key == "ArrowRight")
        {
            e.PreventDefault();
            int next = Math.Min(_model.Text.Length, _model.CaretIndex + 1);
            next = SnapOutOfToken(next, forward: true);
            MoveCaret(next, shift);
            return;
        }

        if (e.Key == "Home")
        {
            e.PreventDefault();
            MoveCaret(0, shift);
            return;
        }

        if (e.Key == "End")
        {
            e.PreventDefault();
            MoveCaret(_model.Text.Length, shift);
            return;
        }
    }

    private void MoveCaret(int next, bool extendSelection)
    {
        _model.CaretIndex = Math.Clamp(next, 0, _model.Text.Length);
        if (!extendSelection)
        {
            _model.SelectionAnchor = _model.CaretIndex;
        }
        _model.CaretVisible = true;
        _caretBlinkElapsed = 0.0;
        InvalidateStagePaint();
    }

    private void ToggleLinkBeforeCaret()
    {
        int caret = Math.Min(_model.SelectionAnchor, _model.CaretIndex);
        LinkUnfurlEntryState? found = null;
        int best = -1;
        for (int i = 0; i < _model.Tokens.Count; i++)
        {
            var tok = _model.Tokens[i];
            if (tok.End <= caret && tok.End > best && FindEntry(tok.Id) is { } entry)
            {
                best = tok.End;
                found = entry;
            }
        }
        if (found is not null)
        {
            ActivateEntry(found);
        }
    }

    #endregion

    #region Pointer & Upward Drag-to-Fold Handling

    private Point ToStageLocal(PointerEvent e)
    {
        if (_stageRef.Current is { IsAttached: true } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.X, e.Position.Y - r.Y);
        }
        return e.Position;
    }

    private void HandleStagePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        _interacted = true;
        CancelAutoPlay();

        var pt = ToStageLocal(e);
        var hit = LinkUnfurlCanvasPainter.HitTest(_model, pt);
        _pressedHit = hit;
        _pressedChip = hit.Kind == LinkUnfurlHitKind.Chip ? hit.Entry : null;

        _dragEntry = null;
        _dragPending = false;
        _dragActive = false;

        if (hit.Kind == LinkUnfurlHitKind.CardHeader || hit.Kind == LinkUnfurlHitKind.CardBody)
        {
            bool canDrag = hit.Entry is { Link.IsExpanded: true } &&
                (e.PointerType != PointerType.Touch || hit.Kind == LinkUnfurlHitKind.CardHeader);
            if (canDrag)
            {
                _dragEntry = hit.Entry;
                _dragPending = true;
                _dragOrigin = pt;
                _dragStartProgress = hit.Entry!.Progress;
                _dragCardHeight = Math.Max(40.0, hit.Entry.CardSlotRect.Height);
                _velCount = 0;
                _velHead = 0;
                RecordVelocitySample(pt.Y);
                _stageRef.Current?.SetPointerCapture(e.PointerId);
            }
            return;
        }

        if (hit.Kind == LinkUnfurlHitKind.None)
        {
            _stageRef.Current?.Focus();
            int docPos = LinkUnfurlCanvasPainter.HitTestCaretDocOffset(_model, pt);
            _model.CaretIndex = docPos;
            _model.SelectionAnchor = docPos;
            _model.CaretVisible = true;
            _caretBlinkElapsed = 0.0;
            InvalidateStagePaint();
        }
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        var pt = ToStageLocal(e);

        if ((_dragPending || _dragActive) && _dragEntry is { } entry)
        {
            float dx = pt.X - _dragOrigin.X;
            float dy = pt.Y - _dragOrigin.Y;
            if (!_dragActive)
            {
                if (MathF.Abs(dy) >= DragThresholdPx && MathF.Abs(dy) >= MathF.Abs(dx))
                {
                    _dragPending = false;
                    _dragActive = true;
                    entry.IsDragging = true;
                    entry.ProgressAnimating = false;
                    _dragStartProgress = entry.Progress;
                    SyncRootDataAttributes();
                }
                else if (MathF.Abs(dx) > DragThresholdPx * 1.5f)
                {
                    _dragPending = false;
                    _dragEntry = null;
                }
            }

            if (_dragActive)
            {
                RecordVelocitySample(pt.Y);
                double nextP = LinkUnfurlDragFold.Progress(_dragStartProgress, dy, _dragCardHeight);
                entry.JumpProgress(nextP);
                InvalidateStageLayout();
                return;
            }
        }

        var hit = LinkUnfurlCanvasPainter.HitTest(_model, pt);
        if (!hit.Equals(_model.HoveredHit))
        {
            _model.HoveredHit = hit;
            UpdateStageCursor();
            InvalidateStagePaint();
        }
    }

    private void HandleStagePointerUp(PointerEvent e)
    {
        var pt = ToStageLocal(e);

        if (_dragActive && _dragEntry is { } dragEntry)
        {
            RecordVelocitySample(pt.Y);
            double velocityY = ComputeVelocityY();
            double progressVelocity = LinkUnfurlDragFold.ProgressVelocity(velocityY, _dragCardHeight);
            dragEntry.IsDragging = false;
            _dragActive = false;
            _dragPending = false;
            _dragEntry = null;
            SyncRootDataAttributes();

            if (LinkUnfurlDragFold.ShouldFold(dragEntry.Progress, velocityY))
            {
                Collapse(dragEntry, progressVelocity);
            }
            else
            {
                dragEntry.StartProgressSpring(1.0, progressVelocity, useFoldSpring: false, instant: IsInstant);
                if (!IsInstant) EnsureAnimLoop();
                InvalidateStageLayout();
            }
            _pressedChip = null;
            _pressedHit = default;
            return;
        }

        _dragPending = false;
        _dragEntry = null;

        var hit = LinkUnfurlCanvasPainter.HitTest(_model, pt);
        if (hit.Kind == LinkUnfurlHitKind.CardCollapse && _pressedHit.Kind == LinkUnfurlHitKind.CardCollapse && ReferenceEquals(hit.Entry, _pressedHit.Entry))
        {
            CollapsePreview(hit.Entry!.Id);
        }
        else if (hit.Kind == LinkUnfurlHitKind.CardRemove && _pressedHit.Kind == LinkUnfurlHitKind.CardRemove && ReferenceEquals(hit.Entry, _pressedHit.Entry))
        {
            RemoveLink(hit.Entry!.Id);
        }
        else if (hit.Kind == LinkUnfurlHitKind.CardTitle && _pressedHit.Kind == LinkUnfurlHitKind.CardTitle && ReferenceEquals(hit.Entry, _pressedHit.Entry))
        {
            // Keep link activation safe & deterministic in desktop/headless environments (no external process side-effects)
        }
        else if (hit.Kind == LinkUnfurlHitKind.Chip && _pressedChip is not null && ReferenceEquals(hit.Entry, _pressedChip))
        {
            ActivateEntry(_pressedChip);
        }

        _pressedChip = null;
        _pressedHit = default;
    }

    private void UpdateStageCursor()
    {
        if (_stageRef.Current is not { IsAttached: true } el) return;
        string cursor = _model.HoveredHit.Kind switch
        {
            LinkUnfurlHitKind.Chip or LinkUnfurlHitKind.CardTitle or LinkUnfurlHitKind.CardCollapse or LinkUnfurlHitKind.CardRemove => "pointer",
            LinkUnfurlHitKind.CardHeader or LinkUnfurlHitKind.CardBody => _dragActive ? "grabbing" : "grab",
            _ => "text",
        };
        el.SetStyleOverride("cursor", cursor);
    }

    private void RecordVelocitySample(double y)
    {
        double t = Root?.Clock?.Now.TotalSeconds ?? _clockSec;
        _velSamples[_velHead] = (y, t);
        _velHead = (_velHead + 1) % _velSamples.Length;
        if (_velCount < _velSamples.Length) _velCount++;
    }

    private double ComputeVelocityY()
    {
        if (_velCount < 2) return 0.0;
        int newestIdx = (_velHead - 1 + _velSamples.Length) % _velSamples.Length;
        int oldestIdx = (_velHead - _velCount + _velSamples.Length) % _velSamples.Length;
        var newest = _velSamples[newestIdx];
        var oldest = _velSamples[oldestIdx];
        double dt = newest.TimeSec - oldest.TimeSec;
        if (dt <= 1e-4) return 0.0;
        return (newest.Y - oldest.Y) / dt;
    }

    #endregion

    #region 60fps Unified Animation Loop (Zero DOM Rebuilds)

    private void EnsureAnimLoop()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is null) return;
        _animTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(16), StepFrame);
    }

    private void StopAnimLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    private void StepFrame()
    {
        _animTimer = null;
        if (!IsMounted) return;

        const double dt = 0.016;
        _clockSec += dt;
        bool keepRunning = false;
        bool stageLayoutDirty = false;
        bool stagePaintDirty = false;
        bool sendDirty = false;

        // 1. Advance scheduled clock waits (collect first, fire synchronously on UI thread)
        List<ScheduledWait>? due = null;
        for (int i = 0; i < _waits.Count; i++)
        {
            if (_waits[i].DueSec <= _clockSec + 1e-9)
            {
                due ??= new List<ScheduledWait>(2);
                due.Add(_waits[i]);
                _waits.RemoveAt(i);
                i--;
            }
        }
        if (due is not null)
        {
            for (int i = 0; i < due.Count; i++)
            {
                due[i].Registration.Dispose();
                due[i].Tcs.TrySetResult(true);
            }
            stageLayoutDirty = true;
        }
        if (_waits.Count > 0) keepRunning = true;

        // 2. Loading shimmer sweep
        if (_model.IsSweeping)
        {
            _model.SweepPhase = (_model.SweepPhase + dt / LinkUnfurlStageModel.SweepPeriod) % 1.0;
            stagePaintDirty = true;
            keepRunning = true;
        }

        // 3. Caret blink when focused
        if (_model.IsFocused && !_isSending && EffectiveMotionLevel != ArcMotionLevel.Off)
        {
            _caretBlinkElapsed += dt;
            if (_caretBlinkElapsed >= CaretBlinkSeconds)
            {
                _caretBlinkElapsed -= CaretBlinkSeconds;
                _model.CaretVisible = !_model.CaretVisible;
                stagePaintDirty = true;
            }
            keepRunning = true;
        }

        // 4. Send button spinner & check transition
        if (_isSending)
        {
            _spinnerAngle += (float)(dt * Math.PI * 2.4);
            sendDirty = true;
            keepRunning = true;
        }
        if (_sentCheckTween.Active)
        {
            if (_sentCheckTween.Step(dt)) keepRunning = true;
            sendDirty = true;
        }

        // 5. Send content exit / enter & height settle
        if (_contentExitTween.Active)
        {
            bool still = _contentExitTween.Step(dt);
            _model.ContentExit = _contentExitTween.Value;
            stagePaintDirty = true;
            if (still)
            {
                keepRunning = true;
            }
            else if (_sendExitRunning)
            {
                _sendExitRunning = false;
                var tcs = _sendExitTcs;
                _sendExitTcs = null;
                tcs?.TrySetResult(true);
            }
            else if (_sendEnterRunning)
            {
                _sendEnterRunning = false;
                var tcs = _sendEnterTcs;
                _sendEnterTcs = null;
                tcs?.TrySetResult(true);
            }
        }
        if (_heightSettleTween.Active)
        {
            bool still = _heightSettleTween.Step(dt);
            _model.HeightSettleProgress = _heightSettleTween.Value;
            stageLayoutDirty = true;
            if (still)
            {
                keepRunning = true;
            }
            else
            {
                _model.HeightSettleFrom = null;
            }
        }

        // 6. Per-entry chip tweens & card unfurl springs
        double speed = EffectiveSpeed;
        for (int i = _model.Entries.Count - 1; i >= 0; i--)
        {
            var entry = _model.Entries[i];

            if (entry.Width.Active)
            {
                if (entry.Width.Step(dt)) keepRunning = true;
                entry.ShownWidth = entry.Width.Value;
                stageLayoutDirty = true;
            }
            if (entry.Reveal.Active)
            {
                if (entry.Reveal.Step(dt)) keepRunning = true;
                stagePaintDirty = true;
            }
            if (entry.Pop.Active)
            {
                if (entry.Pop.Step(dt)) keepRunning = true;
                stagePaintDirty = true;
            }
            if (entry.Hot.Active)
            {
                if (entry.Hot.Step(dt)) keepRunning = true;
                stagePaintDirty = true;
            }
            if (entry.Exit.Active)
            {
                bool still = entry.Exit.Step(dt);
                stagePaintDirty = true;
                if (still)
                {
                    keepRunning = true;
                }
                else if (entry.PendingDeleteAfterExit)
                {
                    FinishRemoveEntry(entry);
                    stageLayoutDirty = true;
                    continue;
                }
            }

            if (entry.ProgressAnimating)
            {
                var spec = LinkUnfurlMorph.Scaled(entry.UsingFoldSpring ? LinkUnfurlMorph.Fold : LinkUnfurlMorph.Open, speed);
                bool moving = ArcSpecialParts.StepSpring(ref entry.Progress, ref entry.ProgressVelocity, entry.ProgressTarget, dt, spec);
                entry.Progress = Math.Clamp(entry.Progress, 0.0, 1.0);
                stageLayoutDirty = true;
                if (moving)
                {
                    keepRunning = true;
                }
                else
                {
                    entry.ProgressAnimating = false;
                    if (entry.ProgressTarget <= 0.0 && !entry.Link.IsExpanded && !entry.IsDragging)
                    {
                        entry.CardShown = false;
                        if (entry.PendingExitAfterFold)
                        {
                            BeginChipExit(entry);
                            keepRunning = true;
                        }
                        else if (entry.PendingDropAfterFold)
                        {
                            ForgetEntry(entry);
                            SyncImperativeUi();
                        }
                    }
                }
            }
        }

        if (stageLayoutDirty || _needsLayoutInvalidate)
        {
            _needsLayoutInvalidate = false;
            _needsPaintInvalidate = false;
            if (_stageRef.Current is DrawingSurfaceElement surf)
            {
                surf.InvalidateLayout();
            }
        }
        else if (stagePaintDirty || _needsPaintInvalidate)
        {
            _needsPaintInvalidate = false;
            if (_stageRef.Current is DrawingSurfaceElement surf)
            {
                surf.InvalidatePaint();
            }
        }

        if (sendDirty && _sendSurfaceRef.Current is DrawingSurfaceElement sendSurf)
        {
            sendSurf.InvalidatePaint();
        }

        if (keepRunning)
        {
            EnsureAnimLoop();
        }
    }

    private void InvalidateStageLayout()
    {
        if (_stageRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidateLayout();
        }
        else
        {
            _needsLayoutInvalidate = true;
        }
    }

    private void InvalidateStagePaint()
    {
        if (_stageRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidatePaint();
        }
        else
        {
            _needsPaintInvalidate = true;
        }
    }

    #endregion

    #region Helpers

    private LinkUnfurlEntryState? FindEntry(string id) => LinkUnfurlCanvasPainter.FindEntry(_model.Entries, id);

    private LinkUnfurlEntryState? FindByAddress(string url)
    {
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            var entry = _model.Entries[i];
            if (!entry.IsLeaving && !entry.IsRemoved && LinkUnfurlAddress.SameAddress(entry.Link.Url, url))
            {
                return entry;
            }
        }
        return null;
    }

    private int CountExpanded()
    {
        int count = 0;
        for (int i = 0; i < _model.Entries.Count; i++)
        {
            if (!_model.Entries[i].IsRemoved && _model.Entries[i].Link.IsExpanded) count++;
        }
        return count;
    }

    #endregion
}
