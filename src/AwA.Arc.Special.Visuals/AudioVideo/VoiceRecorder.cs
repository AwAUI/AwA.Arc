using System;
using System.Collections.Generic;
using System.Globalization;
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

/// <summary>
/// A voice note composer with its conversation thread matching official Arc <c>VoiceRecorder</c> 1:1.
/// The thread lists voice bubbles (incoming on the left with a 28px avatar, yours on the right), each with play/pause
/// and a dual-tone scrubbable waveform that fills in as it plays. Below it, the 48px mic stretches into a recording bar
/// with a breathing rose REC dot, tabular <c>m:ss.d</c> timer, and live scrolling waveform; stop turns the bar into a
/// review with a 40-bar flexible scrubbable waveform; send morphs the bubble up into the thread; trash or Escape folds
/// the bar back into the mic. All frame-to-frame animations run via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> and style overrides with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class VoiceRecorder : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class BubbleRuntime
    {
        public BubbleRuntime(VoiceRecorderMessage message)
        {
            Message = message;
        }

        public VoiceRecorderMessage Message { get; }
        public Ref<Element> PillRef { get; } = new();
        public Ref<Element> PlayBtnRef { get; } = new();
        public Ref<Element> PlayGlyphRef { get; } = new();
        public Ref<Element> PauseGlyphRef { get; } = new();
        public Ref<Element> WaveSurfaceRef { get; } = new();
        public double Position { get; set; }
        public bool IsPlaying { get; set; }
        public double LastWaveExtent { get; set; }
        public double[]? ResampledPeaks;
        public int ResampledCount = -1;
        public string? CachedTimeText;
        public TextLayout? CachedTimeLayout;
        public TextEngine? CachedEngine;
        public float CachedFontSize;
        public bool IsScrubbing { get; set; }
        public long ScrubPointerId { get; set; } = -1;
    }

    // ---- Reactive state (ONLY bumped on discrete structural list changes!) ----
    private readonly State<int> _messagesVersion = new(0);

    // ---- Element refs (zero-rebuild imperative updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _listRef = new();
    private readonly Ref<Element> _composerRef = new();
    private readonly Ref<Element> _composerSurfaceRef = new();
    private readonly Ref<Element> _discardBtnRef = new();
    private readonly Ref<Element> _stopBtnRef = new();
    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _micBtnRef = new();
    private readonly Ref<Element> _reviewPlayBtnRef = new();
    private readonly Ref<Element> _reviewPlayGlyphRef = new();
    private readonly Ref<Element> _reviewPauseGlyphRef = new();
    private readonly ScrollController _listScroll = new() { ScrollbarWidth = ScrollbarWidth.None };

    // ---- Thread & playback state ----
    private IReadOnlyList<VoiceRecorderMessage>? _lastBoundMessages;
    private readonly List<VoiceRecorderMessage> _messages = [];
    private readonly List<BubbleRuntime> _bubbles = [];
    private bool _messagesInitialized;
    private bool _needsInitialScrollToEnd = true;

    // ---- Composer phase & take state ----
    private VoiceRecorderPhase _phase = VoiceRecorderPhase.Idle;
    private int _take;
    private int _sentCount;
    private double[] _samples = [];
    private int _sampleCount;
    private double[] _simulated = [];
    private double _time;
    private double _dotOpacity = 1.0;

    // ---- Review state ----
    private double[] _reviewPeaks = [];
    private double[]? _reviewFittedPeaks;
    private int _reviewFittedCount = -1;
    private double _reviewPosition;
    private bool _reviewPlaying;
    private double _lastReviewWaveLeft;
    private double _lastReviewWaveExtent;
    private bool _reviewScrubbing;
    private long _reviewScrubPointerId = -1;

    // ---- Motion channels ----
    private readonly VoiceRecorderPresenceChannel _discardPresence = new(
        VoiceRecorderMotion.SideFromScale, VoiceRecorderMotion.PopIn, VoiceRecorderMotion.ReducedPopInSeconds, initialShown: false);
    private readonly VoiceRecorderPresenceChannel _stopPresence = new(
        VoiceRecorderMotion.SideFromScale, VoiceRecorderMotion.PopIn, VoiceRecorderMotion.ReducedPopInSeconds, initialShown: false);
    private readonly VoiceRecorderPresenceChannel _sendPresence = new(
        VoiceRecorderMotion.SideFromScale, VoiceRecorderMotion.PopIn, VoiceRecorderMotion.ReducedPopInSeconds, initialShown: false);
    private readonly VoiceRecorderPresenceChannel _micPresence = new(
        VoiceRecorderMotion.MicFromScale, VoiceRecorderMotion.MicReturn, VoiceRecorderMotion.ReducedMicReturnSeconds, initialShown: true);
    private readonly VoiceRecorderBlurFadeChannel _hintFade = new(initialShown: true);
    private readonly VoiceRecorderBlurFadeChannel _recordingFade = new(initialShown: false);
    private readonly VoiceRecorderBlurFadeChannel _reviewFade = new(initialShown: false);
    private readonly VoiceRecorderRectSpring _morphSpring = new();
    private bool _morphIsMic;
    private bool _capsuleVisible;
    private double _capsuleTintMix; // 0 = RecordingBackground, 1 = ReviewBackground

    // ---- Send bubble fly-in & smooth scroll ----
    private string? _pendingFlyInMessageId;
    private Rect? _pendingFlyInCapsuleRect;
    private BubbleRuntime? _flyInBubble;
    private readonly VoiceRecorderRectSpring _flyInSpring = new();
    private bool _scrollAnimating;
    private double _scrollStartY;
    private double _scrollTargetY;
    private double _scrollElapsed;

    // ---- Hover & layout caches ----
    private bool _discardHovered;
    private float _lastComposerWidth;
    private string _announcement = string.Empty;

    // ---- Text layout caches for Composer DrawingSurface (zero per-frame alloc when unchanged) ----
    private TextEngine? _composerTextEngine;
    private string? _cachedHintText;
    private float _cachedHintMaxW;
    private TextLayout? _cachedHintLayout;
    private string? _cachedRecTimerText;
    private TextLayout? _cachedRecTimerLayout;
    private float _cachedRecTimerSlotW;
    private string? _cachedRevTimerText;
    private TextLayout? _cachedRevTimerLayout;

    // ---- Frame loop ----
    private IDisposable? _timer;
    private TimeSpan? _lastFrameClock;
    private bool _notifiedReady;

    // ---- Public properties (100% backwards-compatible + full official Arc API) ----

    /// <summary>Initial voice messages in the thread; when null defaults to <see cref="VoiceRecorderSamples.Thread"/>.</summary>
    public IReadOnlyList<VoiceRecorderMessage>? Messages { get; set; }

    /// <summary>Optional custom header node above the thread, separated by a 1px hairline.</summary>
    public Node? Header { get; set; }

    /// <summary>When true (or when <see cref="ContactName"/>/<see cref="Topic"/> are customized without <see cref="Header"/>), renders the built-in contact header.</summary>
    public bool ShowHeader { get; set; }

    /// <summary>Header contact name (default "Tomas Novak").</summary>
    public string ContactName { get; set; } = VoiceRecorderSamples.ContactName;

    /// <summary>Header topic subtitle (default "Garden fence").</summary>
    public string Topic { get; set; } = VoiceRecorderSamples.Topic;

    /// <summary>Maximum allowed recording duration (default 60 seconds, coerced to at least 1 second).</summary>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>The meta line under a bubble you send (default "Just now").</summary>
    public string? SentMeta { get; set; } = "Just now";

    /// <summary>Framing variant (Card or Plain).</summary>
    public VoiceRecorderVariant Variant { get; set; } = VoiceRecorderVariant.Card;

    /// <summary>Accessible label for the voice recorder.</summary>
    public string Label { get; set; } = "Voice messages";

    /// <summary>Supplies the 90ms input levels while recording; null uses deterministic simulated speech.</summary>
    public VoiceRecorderLevelSource? LevelSource { get; set; }

    /// <summary>Every visible and accessible word; null uses <see cref="VoiceRecorderLabels.Default"/>.</summary>
    private VoiceRecorderLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public VoiceRecorderLabels Labels
    {
        get => _labelsOverride ?? VoiceRecorderLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (Full, Reduced, Off).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Current composer phase (Idle, Recording, or Review).</summary>
    public VoiceRecorderPhase Phase => _phase;

    /// <summary>The length of the take so far (while recording) or of the take under review; zero at rest.</summary>
    public TimeSpan Elapsed => _phase == VoiceRecorderPhase.Idle ? TimeSpan.Zero : TimeSpan.FromSeconds(_time);

    /// <summary>Invoked when a recorded take is sent.</summary>
    public Action<VoiceRecorderMessage>? OnMessageSent { get; set; }

    /// <summary>Invoked when a recording or review take is discarded.</summary>
    public Action<VoiceRecorderMessage>? OnCancelled { get; set; }

    /// <summary>Invoked whenever <see cref="Phase"/> transitions.</summary>
    public Action<VoiceRecorderPhase>? OnPhaseChanged { get; set; }

    /// <summary>Invoked once mounted with this <see cref="VoiceRecorder"/> instance for imperative commands.</summary>
    public Action<VoiceRecorder>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS style merged onto the root container (e.g., max-width/height).</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Internal inspection for tests ----

    internal IReadOnlyList<VoiceRecorderMessage> CurrentMessages => _messages;

    internal int SampleCount => _sampleCount;

    internal int TakeNumber => _take;

    internal bool IsReviewPlaying => _reviewPlaying;

    internal double ReviewPosition => _reviewPosition;

    internal double DotOpacityValue => _dotOpacity;

    internal string LastAnnouncement => _announcement;

    internal bool IsMorphing => _morphSpring.IsActive;

    internal bool IsLoopActive => _timer is not null;

    internal string? PlayingMessageId
    {
        get
        {
            for (int i = 0; i < _bubbles.Count; i++)
            {
                if (_bubbles[i].IsPlaying)
                {
                    return _bubbles[i].Message.Id;
                }
            }
            return null;
        }
    }

    internal double MessagePosition(string id)
    {
        var b = FindBubble(id);
        return b?.Position ?? 0.0;
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private VoiceRecorderLabels EffectiveLabels =>
        _labelsOverride ?? VoiceRecorderLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private double EffectiveMaxSeconds => Math.Max(1.0, MaxDuration.TotalSeconds);

    // ---- Public commands (matching official TKCode.Arc) ----

    /// <summary>Starts a take (like the mic button). Nothing happens unless the composer is idle.</summary>
    public void StartRecording()
    {
        if (_phase != VoiceRecorderPhase.Idle)
        {
            return;
        }
        PauseAll();
        EnsureMessagesInitialized();
        _take = _messages.Count + 1;
        double max = EffectiveMaxSeconds;
        int capacity = VoiceRecorderPeaks.SampleCount(max) + 2;
        if (_samples.Length < capacity)
        {
            _samples = new double[capacity];
        }
        _simulated = LevelSource is null ? VoiceRecorderPeaks.Levels(_take, max + 0.2) : Array.Empty<double>();
        _sampleCount = 0;
        _time = 0.0;
        _dotOpacity = 1.0;
        _reviewPosition = 0.0;
        _reviewPlaying = false;
        _reviewPeaks = Array.Empty<double>();
        _reviewFittedPeaks = null;
        _reviewFittedCount = -1;

        var level = EffectiveMotionLevel;
        SetPhase(VoiceRecorderPhase.Recording);
        _capsuleVisible = true;
        _capsuleTintMix = 0.0;
        _recordingFade.Set(true);
        _reviewFade.Set(false);
        _hintFade.Hide(level);
        _discardPresence.Show(level);
        _stopPresence.Show(level);
        _sendPresence.Set(false);

        float width = ResolveComposerWidth();
        var from = _morphSpring.IsActive && _morphIsMic ? _morphSpring.Current : MicRect(width);
        _micPresence.Set(false);
        StartMorph(from, toMic: false, level, width);

        UpdateStopAriaName(0.0);
        Announce(EffectiveLabels.AnnounceRecording);
        ApplyComposerButtonStyles();
        InvalidateComposer();
        EnsureLoop();
    }

    /// <summary>Stops the take and opens the review (like the stop button). Nothing happens unless recording.</summary>
    public void StopRecording()
    {
        if (_phase != VoiceRecorderPhase.Recording)
        {
            return;
        }
        _time = Math.Min(_time, EffectiveMaxSeconds);
        FillSamples();
        _reviewPeaks = VoiceRecorderPeaks.Resample(new ArraySegment<double>(_samples, 0, _sampleCount), VoiceRecorderPeaks.ReviewBarCount);
        _reviewFittedPeaks = null;
        _reviewFittedCount = -1;
        _reviewPosition = 0.0;
        _reviewPlaying = false;

        var level = EffectiveMotionLevel;
        SetPhase(VoiceRecorderPhase.Review);
        _capsuleTintMix = 1.0;
        _recordingFade.Hide(level);
        _reviewFade.Show(level);
        _stopPresence.Hide(level);
        _sendPresence.Show(level);

        UpdateReviewPlayVisual();
        Announce(EffectiveLabels.AnnounceRecorded(VoiceRecorderClock.Format(_time)));
        ApplyComposerButtonStyles();
        InvalidateComposer();
        EnsureLoop();
    }

    /// <summary>
    /// Sends the take (like the send button): appends it to the thread and flies it in, then raises
    /// <see cref="OnMessageSent"/>. While recording it stops first. Nothing happens at rest.
    /// </summary>
    public void Send()
    {
        if (_phase == VoiceRecorderPhase.Recording)
        {
            StopRecording();
        }
        if (_phase != VoiceRecorderPhase.Review)
        {
            return;
        }
        var message = TakeAsMessage(SentMeta);
        _reviewPlaying = false;
        _reviewScrubbing = false;

        // Capture capsule screen rect before hiding for the send bubble fly-in spring
        Rect? capsuleScreenRect = null;
        if (EffectiveMotionLevel == ArcMotionLevel.Full && _composerRef.Current is { } compEl)
        {
            var cr = compEl.GetBoundingClientRect();
            if (cr.IsFinite && cr.Width > 0f)
            {
                var local = CapsuleRect(cr.Width);
                capsuleScreenRect = new Rect(cr.Left + local.X, cr.Top + local.Y, local.Width, local.Height);
            }
        }

        var level = EffectiveMotionLevel;
        SetPhase(VoiceRecorderPhase.Idle);
        _morphSpring.Stop();
        _capsuleVisible = false;
        _discardPresence.Hide(level);
        _sendPresence.Hide(level);
        _stopPresence.Set(false);
        _reviewFade.Set(false);
        _recordingFade.Set(false);
        _micPresence.Set(false);
        _micPresence.Show(level);
        _hintFade.Show(level);

        EnsureMessagesInitialized();
        _messages.Add(message);
        _bubbles.Add(new BubbleRuntime(message));
        _pendingFlyInMessageId = message.Id;
        _pendingFlyInCapsuleRect = capsuleScreenRect;
        _messagesVersion.Update(v => v + 1);

        UpdateReviewPlayVisual();
        ApplyComposerButtonStyles();
        InvalidateComposer();
        Announce(EffectiveLabels.AnnounceSent);
        EnsureLoop();
        OnMessageSent?.Invoke(message);
    }

    /// <summary>Discards the take (like the trash button or Escape) and invokes <see cref="OnCancelled"/>.</summary>
    public void Discard()
    {
        if (_phase == VoiceRecorderPhase.Idle)
        {
            return;
        }
        if (_phase == VoiceRecorderPhase.Recording)
        {
            _time = Math.Min(_time, EffectiveMaxSeconds);
            FillSamples();
        }
        var message = TakeAsMessage(null);
        _reviewPlaying = false;
        _reviewScrubbing = false;

        var level = EffectiveMotionLevel;
        float width = ResolveComposerWidth();
        var from = _morphSpring.IsActive && !_morphIsMic ? _morphSpring.Current : CapsuleRect(width);

        SetPhase(VoiceRecorderPhase.Idle);
        _capsuleVisible = false;
        _recordingFade.Set(false);
        _reviewFade.Set(false);
        _discardPresence.Hide(level);
        _stopPresence.Hide(level);
        _sendPresence.Hide(level);
        _micPresence.Set(true);
        _hintFade.Show(level);
        StartMorph(from, toMic: true, level, width);

        UpdateReviewPlayVisual();
        ApplyComposerButtonStyles();
        InvalidateComposer();
        Announce(EffectiveLabels.AnnounceDiscarded);
        EnsureLoop();
        OnCancelled?.Invoke(message);
    }

    /// <summary>Replaces the thread with <paramref name="messages"/> (stopping any playback) and scrolls to its end.</summary>
    public void ResetMessages(IEnumerable<VoiceRecorderMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        PauseAll();
        _flyInSpring.Stop();
        _flyInBubble = null;
        _pendingFlyInMessageId = null;
        _messages.Clear();
        _bubbles.Clear();
        foreach (var msg in messages)
        {
            _messages.Add(msg);
            _bubbles.Add(new BubbleRuntime(msg));
        }
        _messagesInitialized = true;
        _needsInitialScrollToEnd = true;
        _messagesVersion.Update(v => v + 1);
        EnsureLoop();
    }

    /// <summary>Plays the message with <paramref name="id"/> from where it stopped (from start if finished); any other playback pauses.</summary>
    public void PlayMessage(string id)
    {
        if (FindBubble(id) is { } bubble && !bubble.IsPlaying)
        {
            ToggleBubble(bubble);
        }
    }

    /// <summary>Pauses the message with <paramref name="id"/>.</summary>
    public void PauseMessage(string id)
    {
        if (FindBubble(id) is { } bubble && bubble.IsPlaying)
        {
            ToggleBubble(bubble);
        }
    }

    /// <summary>Seeks a message bubble to <paramref name="fraction"/> (0..1).</summary>
    public void SeekMessage(string id, double fraction)
    {
        if (FindBubble(id) is { } bubble)
        {
            SeekBubble(bubble, Math.Clamp(fraction, 0.0, 1.0));
        }
    }

    /// <summary>Toggles playback of the review take.</summary>
    public void ToggleReviewPlayback()
    {
        if (_phase != VoiceRecorderPhase.Review)
        {
            return;
        }
        if (_reviewPlaying)
        {
            _reviewPlaying = false;
        }
        else
        {
            PauseAll();
            if (_reviewPosition >= _time - 1e-6)
            {
                _reviewPosition = 0.0;
            }
            _reviewPlaying = true;
            EnsureLoop();
        }
        UpdateReviewPlayVisual();
        InvalidateComposer();
    }

    /// <summary>Seeks the review take to <paramref name="fraction"/> (0..1).</summary>
    public void SeekReview(double fraction)
    {
        if (_phase != VoiceRecorderPhase.Review)
        {
            return;
        }
        _reviewPosition = Math.Clamp(fraction, 0.0, 1.0) * _time;
        InvalidateComposer();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_notifiedReady)
        {
            _notifiedReady = true;
            OnReady?.Invoke(this);
        }
        ApplyComposerButtonStyles();
        UpdateReviewPlayVisual();
        for (int i = 0; i < _bubbles.Count; i++)
        {
            UpdateBubblePlayVisual(_bubbles[i]);
        }
        if (_needsInitialScrollToEnd)
        {
            _needsInitialScrollToEnd = false;
            ScrollToEnd(animate: false);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _reviewPlaying = false;
        for (int i = 0; i < _bubbles.Count; i++)
        {
            _bubbles[i].IsPlaying = false;
        }
    }

    private void FlushPostCommitActions()
    {
        if (_needsInitialScrollToEnd)
        {
            _needsInitialScrollToEnd = false;
            ScrollToEnd(animate: false);
        }

        if (_pendingFlyInMessageId is not null)
        {
            string targetId = _pendingFlyInMessageId;
            var originRect = _pendingFlyInCapsuleRect;
            _pendingFlyInMessageId = null;
            _pendingFlyInCapsuleRect = null;

            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
            var bubble = FindBubble(targetId);
            if (full && bubble is not null && originRect is { Width: > 1f } fromScreen && bubble.PillRef.Current is { } pillEl)
            {
                var toScreen = pillEl.GetBoundingClientRect();
                if (toScreen.IsFinite && toScreen.Width > 1f && toScreen.Height > 1f)
                {
                    var fromRel = new Rect(
                        fromScreen.Left - toScreen.Left,
                        fromScreen.Top - toScreen.Top,
                        fromScreen.Width,
                        fromScreen.Height);
                    var toRel = new Rect(0f, 0f, toScreen.Width, toScreen.Height);
                    _flyInBubble = bubble;
                    _flyInSpring.Stop();
                    _flyInSpring.Start(fromRel, toRel);
                    ApplyFlyInTransform();
                }
            }
            ScrollToEnd(animate: full);
        }
    }

    protected override Node Build()
    {
        _ = _messagesVersion.Value;
        SyncBoundMessages();
        _ = _labelsOverride is null ? VoiceRecorderLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var tokens = ArcThemeManager.Tokens;
        var labels = EffectiveLabels;

        var rootChildren = new NodeList();

        // 1. Optional Header over a 1px hairline (padding-bottom: 12px; margin-bottom: 12px)
        Node? headerNode = ResolveHeaderNode();
        if (headerNode is not null)
        {
            var headerHost = new Div
            {
                Class = "shrink-0 border-b border-border",
                Style = "padding-bottom:12px;margin-bottom:12px;",
                Children = [headerNode],
            };
            headerHost.Attributes["data-slot"] = "arc-voice-recorder-header";
            rootChildren.Add(headerHost);
        }

        // 2. Scrollable bottom-aligned thread (no visible scrollbar)
        var messageNodes = new NodeList(_bubbles.Count);
        for (int i = 0; i < _bubbles.Count; i++)
        {
            messageNodes.Add(BuildMessageRow(_bubbles[i], tokens, labels));
        }

        var messagesStack = new Div
        {
            Class = "flex flex-col justify-end min-h-full w-full",
            Style = "gap:12px;padding:4px 2px;",
            Children = messageNodes,
        };

        var listScroller = new Div
        {
            Ref = _listRef,
            ScrollController = _listScroll,
            Role = Role.List,
            AriaLabel = labels.MessagesList,
            Class = "flex-1 min-h-0 w-full overflow-y-auto overflow-x-hidden",
            Style = "min-height:140px;",
            Children = [messagesStack],
        };
        listScroller.Attributes["data-slot"] = "arc-voice-recorder-thread";
        rootChildren.Add(listScroller);

        // 3. Composer row over a 1px hairline (margin-top: 12px; padding-top: 12px)
        var composerHost = new Div
        {
            Class = "shrink-0 border-t border-border",
            Style = "margin-top:12px;padding-top:12px;",
            Children = [BuildComposerRow(tokens, labels)],
        };
        rootChildren.Add(composerHost);

        bool isCard = Variant == VoiceRecorderVariant.Card;
        string rootStyle = string.IsNullOrWhiteSpace(Style)
            ? "padding:14px 14px 12px 14px;"
            : "padding:14px 14px 12px 14px;" + Style;
        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = Label,
            Style = rootStyle,
            OnKeyDown = OnRootKeyDown,
            Children = rootChildren,
        };
        root.Attributes["data-phase"] = PhaseAttributeValue(_phase);
        root.Attributes["data-variant"] = isCard ? "card" : "plain";

        return ArcSpecialParts.Style(
            root,
            "arc-voice-recorder",
            isCard
                ? "flex w-full flex-col rounded-surface border border-border bg-surface text-foreground"
                : "flex w-full flex-col bg-transparent text-foreground",
            Class,
            Rest);
    }

    private Node? ResolveHeaderNode()
    {
        if (Header is not null)
        {
            return Header;
        }
        bool customContact = !string.Equals(ContactName, VoiceRecorderSamples.ContactName, StringComparison.Ordinal)
                             || !string.Equals(Topic, VoiceRecorderSamples.Topic, StringComparison.Ordinal);
        if (!ShowHeader && !customContact)
        {
            return null;
        }
        string initials = VoiceRecorderTextHelper.Initials(ContactName);
        return new Div
        {
            Class = "flex items-center justify-between",
            Style = "gap:10px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center min-w-0 flex-1",
                    Style = "gap:10px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex shrink-0 items-center justify-center rounded-pill overflow-hidden",
                            Style = "width:36px;height:36px;background:linear-gradient(135deg,#4FD1A5 0%,#F6C453 50%,#D9468F 100%);",
                            Children =
                            [
                                new UIText(initials)
                                {
                                    Class = "font-semibold select-none",
                                    Style = "font-size:13px;color:#ffffff;",
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col min-w-0 flex-1",
                            Children =
                            [
                                new UIText(ContactName) { Class = "truncate font-medium text-foreground", Style = "font-size:14px;" },
                                new UIText(Topic) { Class = "truncate text-muted", Style = "font-size:12px;" },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    // ---- Bubble builder ----

    private Node BuildMessageRow(BubbleRuntime bubble, ArcDesignTokens tokens, VoiceRecorderLabels labels)
    {
        var msg = bubble.Message;
        bool incoming = msg.IsIncoming;
        string timeStr = VoiceRecorderClock.Format(msg.Duration.TotalSeconds);
        string playAria = incoming
            ? (bubble.IsPlaying ? labels.PauseIncoming(msg.From ?? string.Empty, timeStr) : labels.PlayIncoming(msg.From ?? string.Empty, timeStr))
            : (bubble.IsPlaying ? labels.PauseOwn(timeStr) : labels.PlayOwn(timeStr));

        var playGlyph = new AwAUI.UI.Svg(VoiceRecorderGlyphs.PlaySolid)
        {
            Ref = bubble.PlayGlyphRef,
            Class = "pointer-events-none shrink-0",
            Style = bubble.IsPlaying ? "width:14px;height:14px;display:none;" : "width:14px;height:14px;",
        };
        playGlyph.Attributes["aria-hidden"] = "true";

        var pauseGlyph = new AwAUI.UI.Svg(VoiceRecorderGlyphs.PauseSolid)
        {
            Ref = bubble.PauseGlyphRef,
            Class = "pointer-events-none shrink-0",
            Style = bubble.IsPlaying ? "width:14px;height:14px;" : "width:14px;height:14px;display:none;",
        };
        pauseGlyph.Attributes["aria-hidden"] = "true";

        var playBtn = new UIButton
        {
            Ref = bubble.PlayBtnRef,
            AriaLabel = playAria,
            Class = incoming
                ? "inline-flex shrink-0 items-center justify-center rounded-pill bg-foreground text-surface cursor-pointer outline-none active:scale-[0.92] transition-transform focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface"
                : "inline-flex shrink-0 items-center justify-center rounded-pill bg-surface text-foreground cursor-pointer outline-none active:scale-[0.92] transition-transform focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "width:32px;height:32px;padding:0;",
            OnClick = _ => ToggleBubble(bubble),
            Children = [playGlyph, pauseGlyph],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-voice-recorder-bubble-play";
        playBtn.Attributes["data-message-id"] = msg.Id;

        var waveSurface = new DrawingSurface(ctx => DrawBubbleWaveAndTime(ctx, bubble))
        {
            Ref = bubble.WaveSurfaceRef,
            Measure = ctx => MeasureBubbleWaveAndTime(ctx, bubble),
            Class = "block min-w-0 shrink cursor-pointer",
            Style = "height:22px;",
            OnPointerDown = e => OnBubbleWavePointerDown(bubble, e),
            OnPointerMove = e => OnBubbleWavePointerMove(bubble, e),
            OnPointerUp = e => OnBubbleWavePointerUp(bubble, e),
            OnPointerCancel = e => OnBubbleWavePointerUp(bubble, e),
        };
        waveSurface.Attributes["data-slot"] = "arc-voice-recorder-bubble-wave";
        waveSurface.Attributes["data-message-id"] = msg.Id;

        var pill = new Div
        {
            Ref = bubble.PillRef,
            Class = incoming
                ? "inline-flex items-center rounded-pill bg-surface-muted text-foreground max-w-full"
                : "inline-flex items-center rounded-pill bg-foreground text-surface max-w-full",
            Style = "height:44px;padding:6px 14px 6px 6px;gap:10px;",
            Children = [playBtn, waveSurface],
        };
        pill.Attributes["data-slot"] = "arc-voice-recorder-bubble";
        pill.Attributes["data-message-id"] = msg.Id;
        pill.Attributes["data-own"] = incoming ? "false" : "true";

        var bodyChildren = new NodeList(2) { pill };
        if (!string.IsNullOrEmpty(msg.Meta))
        {
            bodyChildren.Add(new UIText(msg.Meta)
            {
                Class = "truncate text-muted select-none",
                Style = "margin:0 6px;font-size:12px;font-variant-numeric:tabular-nums;",
            });
        }

        var body = new Div
        {
            Class = incoming
                ? "flex flex-col items-start min-w-0 max-w-full"
                : "flex flex-col items-end min-w-0 max-w-full",
            Style = "gap:4px;",
            Children = bodyChildren,
        };

        if (!incoming)
        {
            var ownRow = new Div
            {
                Key = msg.Id,
                Class = "flex justify-end w-full min-w-0",
                Children = [body],
            };
            return ownRow;
        }

        // Incoming avatar (28px circle, SurfaceMuted background, TextSecondary initials or Bitmap)
        Node avatar = BuildIncomingAvatar(msg);
        var inRow = new Div
        {
            Key = msg.Id,
            Class = "flex items-end w-full min-w-0",
            Style = "gap:8px;",
            Children = [avatar, body],
        };
        return inRow;
    }

    private static Node BuildIncomingAvatar(VoiceRecorderMessage msg)
    {
        string marginBottom = string.IsNullOrEmpty(msg.Meta) ? "0px" : "20px";
        if (msg.Avatar is { } bmp)
        {
            var imgSurface = new DrawingSurface(ctx =>
            {
                var box = ctx.ContentBox;
                ctx.DrawingContext.Save();
                ctx.DrawingContext.ClipRoundRect(new RoundRect(box, box.Width * 0.5f));
                ctx.DrawingContext.DrawImage(bmp, box);
                ctx.DrawingContext.Restore();
            })
            {
                Width = 28f,
                Height = 28f,
                Class = "shrink-0 rounded-pill overflow-hidden bg-surface-muted",
                Style = FormattableString.Invariant($"width:28px;height:28px;margin-bottom:{marginBottom};"),
            };
            imgSurface.Attributes["aria-hidden"] = "true";
            return imgSurface;
        }

        string initials = VoiceRecorderTextHelper.Initials(msg.From);
        var avatar = new Div
        {
            Class = "flex shrink-0 items-center justify-center rounded-pill bg-surface-muted text-secondary overflow-hidden select-none",
            Style = FormattableString.Invariant($"width:28px;height:28px;margin-bottom:{marginBottom};"),
            Children = string.IsNullOrEmpty(initials)
                ? []
                : [new UIText(initials) { Class = "font-medium", Style = "font-size:11px;line-height:1;" }],
        };
        avatar.Attributes["aria-hidden"] = "true";
        return avatar;
    }

    private Size MeasureBubbleWaveAndTime(DrawingSurfaceMeasureContext ctx, BubbleRuntime bubble)
    {
        float fontSize = (float)ArcThemeManager.PeekTokens().TypeXS;
        string durText = VoiceRecorderClock.Format(bubble.Message.Duration.TotalSeconds);
        EnsureBubbleTimeLayout(ctx.TextEngine, bubble, durText, fontSize);
        float timeW = bubble.CachedTimeLayout is { } tl ? MathF.Ceiling(tl.Width) : 28f;
        float gap = (float)VoiceRecorderTokens.BubbleGap;
        float naturalWave = (float)VoiceRecorderBarsPainter.NaturalWidth(bubble.Message.Peaks.Count);
        float naturalTotal = naturalWave + gap + timeW;
        float avail = ctx.AvailableWidth;
        if (float.IsInfinity(avail) || avail <= 0f)
        {
            return new Size(naturalTotal, (float)VoiceRecorderTokens.BubbleWaveHeight);
        }
        float minTotal = MathF.Min(naturalTotal, MathF.Max(timeW + gap + 18f, avail));
        return new Size(MathF.Min(naturalTotal, minTotal), (float)VoiceRecorderTokens.BubbleWaveHeight);
    }

    private void DrawBubbleWaveAndTime(DrawingSurfacePaintContext ctx, BubbleRuntime bubble)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        bool incoming = bubble.Message.IsIncoming;
        Color ink = incoming ? tokens.Foreground : tokens.Surface;
        float fontSize = (float)tokens.TypeXS;

        double dur = bubble.Message.Duration.TotalSeconds;
        string timeText = VoiceRecorderClock.Format(bubble.IsPlaying ? bubble.Position : dur);
        EnsureBubbleTimeLayout(ctx.TextEngine, bubble, timeText, fontSize);
        float timeW = bubble.CachedTimeLayout is { } tl ? MathF.Ceiling(tl.Width) : 28f;

        float gap = (float)VoiceRecorderTokens.BubbleGap;
        float waveW = MathF.Max(0f, box.Width - gap - timeW);
        double progress = dur > 0 ? Math.Clamp(bubble.Position / dur, 0.0, 1.0) : 0.0;

        double extent = VoiceRecorderBarsPainter.Draw(
            ctx.DrawingContext,
            new Rect(box.Left, box.Top, waveW, box.Height),
            bubble.Message.Peaks,
            progress,
            ink,
            flexible: false,
            ref bubble.ResampledPeaks,
            ref bubble.ResampledCount);
        bubble.LastWaveExtent = extent;

        if (bubble.CachedTimeLayout is { } timeLayout)
        {
            float tx = box.Left + (float)extent + gap;
            float ty = box.Top + (box.Height - timeLayout.Height) * 0.5f;
            Color timeInk = ArcSpecialParts.WithAlpha(ink, ink.A * (float)VoiceRecorderTokens.BubbleTimeOpacity);
            timeLayout.Paint(ctx.DrawingContext, new Point(tx, ty), new Paint(timeInk));
        }
    }

    private static void EnsureBubbleTimeLayout(TextEngine engine, BubbleRuntime bubble, string text, float fontSize)
    {
        if (bubble.CachedTimeLayout is not null
            && ReferenceEquals(bubble.CachedEngine, engine)
            && MathF.Abs(bubble.CachedFontSize - fontSize) < 0.01f
            && string.Equals(bubble.CachedTimeText, text, StringComparison.Ordinal))
        {
            return;
        }
        bubble.CachedEngine = engine;
        bubble.CachedFontSize = fontSize;
        bubble.CachedTimeText = text;
        bubble.CachedTimeLayout = VoiceRecorderTextHelper.CreateTextLayout(engine, text, fontSize, tabular: true);
    }

    private void OnBubbleWavePointerDown(BubbleRuntime bubble, PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (!TryComputeBubbleFraction(bubble, e, out double fraction))
        {
            return;
        }
        bubble.IsScrubbing = true;
        bubble.ScrubPointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        SeekBubble(bubble, fraction);
        e.StopPropagation();
    }

    private void OnBubbleWavePointerMove(BubbleRuntime bubble, PointerEvent e)
    {
        if (!bubble.IsScrubbing || e.PointerId != bubble.ScrubPointerId)
        {
            return;
        }
        if (TryComputeBubbleFraction(bubble, e, out double fraction))
        {
            SeekBubble(bubble, fraction);
        }
    }

    private static void OnBubbleWavePointerUp(BubbleRuntime bubble, PointerEvent e)
    {
        if (!bubble.IsScrubbing || e.PointerId != bubble.ScrubPointerId)
        {
            return;
        }
        bubble.IsScrubbing = false;
        bubble.ScrubPointerId = -1;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
    }

    private static bool TryComputeBubbleFraction(BubbleRuntime bubble, PointerEvent e, out double fraction)
    {
        fraction = 0.0;
        var el = e.CurrentTarget ?? bubble.WaveSurfaceRef.Current;
        if (el is null)
        {
            return false;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        double extent = bubble.LastWaveExtent > 1.0 ? bubble.LastWaveExtent : Math.Max(0.0, b.Width - 38.0);
        if (extent <= 1.0)
        {
            return false;
        }
        double localX = e.Position.X - b.Left;
        // Ignore clicks on the timestamp past the waveform bars
        if (!bubble.IsScrubbing && localX > extent + 4.0)
        {
            return false;
        }
        fraction = Math.Clamp(localX / extent, 0.0, 1.0);
        return true;
    }

    // ---- Composer builder & painter ----

    private Node BuildComposerRow(ArcDesignTokens tokens, VoiceRecorderLabels labels)
    {
        var composerSurface = new DrawingSurface(DrawComposerSurface)
        {
            Ref = _composerSurfaceRef,
            Class = "block absolute inset-0 w-full h-full",
            Style = "width:100%;height:48px;",
            OnPointerDown = OnComposerPointerDown,
            OnPointerMove = OnComposerPointerMove,
            OnPointerUp = OnComposerPointerUp,
            OnPointerCancel = OnComposerPointerUp,
        };
        composerSurface.Attributes["data-slot"] = "arc-voice-recorder-composer";

        // 1. Discard button (40px, left: 0, top: 4px; hover -> SurfaceMuted + rose RecordColor)
        var discardBtn = new UIButton
        {
            Ref = _discardBtnRef,
            AriaLabel = labels.Discard,
            Class = "absolute inline-flex items-center justify-center rounded-pill bg-transparent text-secondary cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "left:0px;top:4px;width:40px;height:40px;padding:0;transform-origin:center;",
            OnClick = _ => Discard(),
            OnPointerEnter = _ =>
            {
                _discardHovered = true;
                ApplyDiscardHoverStyle();
            },
            OnPointerLeave = _ =>
            {
                _discardHovered = false;
                ApplyDiscardHoverStyle();
            },
            Children = [ArcSpecialParts.Glyph(VoiceRecorderGlyphs.Trash2, "size-[18px] pointer-events-none")],
        };
        discardBtn.Attributes["type"] = "button";
        discardBtn.Attributes["data-slot"] = "arc-voice-recorder-discard";

        // 2. Review Play button (32px, left: 56px, top: 8px; Foreground fill, Surface solid Play/Pause glyph)
        var revPlayGlyph = new AwAUI.UI.Svg(VoiceRecorderGlyphs.PlaySolid)
        {
            Ref = _reviewPlayGlyphRef,
            Class = "pointer-events-none shrink-0",
            Style = _reviewPlaying ? "width:14px;height:14px;display:none;" : "width:14px;height:14px;",
        };
        revPlayGlyph.Attributes["aria-hidden"] = "true";

        var revPauseGlyph = new AwAUI.UI.Svg(VoiceRecorderGlyphs.PauseSolid)
        {
            Ref = _reviewPauseGlyphRef,
            Class = "pointer-events-none shrink-0",
            Style = _reviewPlaying ? "width:14px;height:14px;" : "width:14px;height:14px;display:none;",
        };
        revPauseGlyph.Attributes["aria-hidden"] = "true";

        var reviewPlayBtn = new UIButton
        {
            Ref = _reviewPlayBtnRef,
            AriaLabel = _reviewPlaying ? labels.PausePreview : labels.PlayPreview,
            Class = "absolute inline-flex items-center justify-center rounded-pill bg-foreground text-surface cursor-pointer outline-none active:scale-[0.92] transition-transform focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "left:56px;top:8px;width:32px;height:32px;padding:0;transform-origin:center;",
            OnClick = _ => ToggleReviewPlayback(),
            Children = [revPlayGlyph, revPauseGlyph],
        };
        reviewPlayBtn.Attributes["type"] = "button";
        reviewPlayBtn.Attributes["data-slot"] = "arc-voice-recorder-review-play";

        // 3. Stop button (48px, right: 0, top: 0; Accent fill, AccentForeground solid 14px Square)
        var stopBtn = new UIButton
        {
            Ref = _stopBtnRef,
            AriaLabel = labels.StopAt(VoiceRecorderClock.Format(_time)),
            Class = "absolute inline-flex items-center justify-center rounded-pill bg-accent text-accent-foreground hover:bg-accent-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "right:0px;top:0px;width:48px;height:48px;padding:0;transform-origin:center;",
            OnClick = _ => StopRecording(),
            Children = [ArcSpecialParts.Glyph(VoiceRecorderGlyphs.SquareSolid, "size-[14px] pointer-events-none")],
        };
        stopBtn.Attributes["type"] = "button";
        stopBtn.Attributes["data-slot"] = "arc-voice-recorder-stop";

        // 4. Send button (48px, right: 0, top: 0; Accent fill, AccentForeground 18px ArrowUp)
        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            AriaLabel = labels.Send,
            Class = "absolute inline-flex items-center justify-center rounded-pill bg-accent text-accent-foreground hover:bg-accent-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "right:0px;top:0px;width:48px;height:48px;padding:0;transform-origin:center;",
            OnClick = _ => Send(),
            Children = [ArcSpecialParts.Glyph(VoiceRecorderGlyphs.ArrowUpBold, "size-[18px] pointer-events-none")],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-voice-recorder-send";

        // 5. Mic button (48px, right: 0, top: 0; Foreground fill, Surface 20px Mic glyph at 14px left inset)
        var micBtn = new UIButton
        {
            Ref = _micBtnRef,
            AriaLabel = labels.Record,
            Class = "absolute inline-flex items-center justify-start rounded-pill bg-foreground text-surface cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
            Style = "right:0px;top:0px;width:48px;height:48px;padding:0 0 0 14px;transform-origin:center;",
            OnClick = _ => StartRecording(),
            Children = [ArcSpecialParts.Glyph(VoiceRecorderGlyphs.Mic, "size-[20px] shrink-0 pointer-events-none")],
        };
        micBtn.Attributes["type"] = "button";
        micBtn.Attributes["data-slot"] = "arc-voice-recorder-record";

        return new Div
        {
            Ref = _composerRef,
            Class = "relative w-full shrink-0",
            Style = "height:48px;",
            Children = [composerSurface, discardBtn, reviewPlayBtn, stopBtn, sendBtn, micBtn],
        };
    }

    private void DrawComposerSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        if (MathF.Abs(_lastComposerWidth - box.Width) > 0.5f)
        {
            _lastComposerWidth = box.Width;
            if (_morphSpring.IsActive)
            {
                _morphSpring.Retarget(_morphIsMic ? MicRect(box.Width) : CapsuleRect(box.Width));
            }
        }

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var level = EffectiveMotionLevel;
        bool full = level == ArcMotionLevel.Full;
        float fontSize = (float)tokens.TypeSM;

        // 1. Idle hint text (left-aligned, truncated, blur-faded)
        double hintAlpha = _hintFade.Value;
        if (hintAlpha > 0.002)
        {
            float hintMaxW = MathF.Max(0f, box.Width - (float)VoiceRecorderTokens.ComposerHeight - (float)VoiceRecorderTokens.ComposerGap);
            if (hintMaxW > 4f)
            {
                var hintLayout = GetHintLayout(ctx.TextEngine, EffectiveLabels.Hint, fontSize, hintMaxW);
                float hy = box.Top + (box.Height - hintLayout.Height) * 0.5f;
                bool useLayer = full && hintAlpha < 0.999;
                if (useLayer)
                {
                    var blur = VoiceRecorderTextHelper.GetBlurFilter(VoiceRecorderMotion.BlurRadius * (1.0 - hintAlpha));
                    dc.PushLayer(new LayerOptions((float)Math.Clamp(hintAlpha, 0.0, 1.0), BlendMode.SrcOver, new Rect(box.Left - 4f, box.Top - 4f, hintMaxW + 8f, box.Height + 8f), blur));
                    hintLayout.Paint(dc, new Point(box.Left, hy), new Paint(tokens.TextMuted));
                    dc.PopLayer();
                }
                else
                {
                    Color hintColor = hintAlpha >= 0.999
                        ? tokens.TextMuted
                        : ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (float)hintAlpha);
                    hintLayout.Paint(dc, new Point(box.Left, hy), new Paint(hintColor));
                }
            }
        }

        // 2. Recording / Review Capsule
        if (!_capsuleVisible)
        {
            return;
        }

        Rect settled = CapsuleRect(box.Width);
        Rect capsule = _morphSpring.IsActive && !_morphIsMic ? _morphSpring.Current : settled;
        capsule = new Rect(box.Left + capsule.X, box.Top + capsule.Y, MathF.Max(0f, capsule.Width), MathF.Max(0f, capsule.Height));
        if (capsule.Width <= 0.5f || capsule.Height <= 0.5f)
        {
            return;
        }

        Color recBg = VoiceRecorderTokens.RecordingBackground(tokens);
        Color revBg = VoiceRecorderTokens.ReviewBackground(tokens);
        Color capsuleBg = _capsuleTintMix <= 0.001
            ? recBg
            : _capsuleTintMix >= 0.999
                ? revBg
                : ArcSpecialParts.LerpColor(recBg, revBg, (float)_capsuleTintMix);

        float radius = capsule.Height * 0.5f;
        var capsuleShape = new RoundRect(capsule, radius);
        dc.FillRoundRect(capsuleShape, capsuleBg);

        // Clip inner rows to capsule when morphing narrower than settled width
        bool clipToCapsule = capsule.Width < settled.Width - 0.5f;
        dc.Save();
        if (clipToCapsule)
        {
            dc.ClipRoundRect(capsuleShape);
        }

        float contentW = MathF.Max(0f, settled.Width);
        float contentLeft = capsule.Left;
        float contentTop = capsule.Top;
        float contentH = capsule.Height;

        // 2a. Recording row (breathing dot + tabular m:ss.d timer + live scrolling wave)
        double recAlpha = _recordingFade.Value;
        if (recAlpha > 0.002 && contentW > 16f)
        {
            bool useLayer = recAlpha < 0.999;
            if (useLayer)
            {
                var blur = full ? VoiceRecorderTextHelper.GetBlurFilter(VoiceRecorderMotion.BlurRadius * (1.0 - recAlpha)) : null;
                dc.PushLayer(new LayerOptions((float)Math.Clamp(recAlpha, 0.0, 1.0), BlendMode.SrcOver, new Rect(contentLeft - 4f, contentTop - 4f, contentW + 8f, contentH + 8f), blur));
            }

            float x = contentLeft + (float)VoiceRecorderTokens.RecordingRowLeft;
            float dotSize = (float)VoiceRecorderTokens.RecordDotSize;
            float dotY = contentTop + (contentH - dotSize) * 0.5f;
            Color recordInk = VoiceRecorderTokens.RecordColor(tokens);
            double dotOp = level == ArcMotionLevel.Off ? 1.0 : _dotOpacity;
            Color dotFill = ArcSpecialParts.WithAlpha(recordInk, recordInk.A * (float)Math.Clamp(dotOp, 0.0, 1.0));
            dc.FillEllipse(new Rect(x, dotY, dotSize, dotSize), dotFill);
            x += dotSize + (float)VoiceRecorderTokens.RowInnerSpacing;

            string timerStr = VoiceRecorderClock.FormatTenths(_time);
            var timerLayout = GetRecordTimerLayout(ctx.TextEngine, timerStr, fontSize);
            float ty = contentTop + (contentH - timerLayout.Height) * 0.5f;
            timerLayout.Paint(dc, new Point(x, ty), new Paint(tokens.Foreground));
            float slotW = MathF.Max(_cachedRecTimerSlotW, MathF.Ceiling(timerLayout.Width));
            x += slotW + (float)VoiceRecorderTokens.RowInnerSpacing;

            float waveRight = contentLeft + contentW - (float)VoiceRecorderTokens.RecordingRowRight;
            float waveW = MathF.Max(0f, waveRight - x);
            float waveH = (float)VoiceRecorderTokens.LiveWaveHeight;
            float waveY = contentTop + (contentH - waveH) * 0.5f;
            if (waveW > 1f)
            {
                VoiceRecorderLiveWavePainter.Draw(
                    dc,
                    new Rect(x, waveY, waveW, waveH),
                    _samples,
                    _sampleCount,
                    _time,
                    smooth: full,
                    tokens.Foreground);
            }

            if (useLayer)
            {
                dc.PopLayer();
            }
        }

        // 2b. Review row (32px play button space + 40-bar flexible waveform + tabular m:ss timer)
        double revAlpha = _reviewFade.Value;
        if (revAlpha > 0.002 && contentW > 24f)
        {
            bool useLayer = revAlpha < 0.999;
            if (useLayer)
            {
                var blur = full ? VoiceRecorderTextHelper.GetBlurFilter(VoiceRecorderMotion.BlurRadius * (1.0 - revAlpha)) : null;
                dc.PushLayer(new LayerOptions((float)Math.Clamp(revAlpha, 0.0, 1.0), BlendMode.SrcOver, new Rect(contentLeft - 4f, contentTop - 4f, contentW + 8f, contentH + 8f), blur));
            }

            string revStr = VoiceRecorderClock.Format(_reviewPlaying ? _reviewPosition : _time);
            var revLayout = GetReviewTimerLayout(ctx.TextEngine, revStr, fontSize);
            float revTimerW = MathF.Ceiling(revLayout.Width);
            float revTimerX = contentLeft + contentW - (float)VoiceRecorderTokens.ReviewRowRight - revTimerW;
            float revTimerY = contentTop + (contentH - revLayout.Height) * 0.5f;

            float waveLeft = contentLeft + (float)VoiceRecorderTokens.ReviewRowLeft + (float)VoiceRecorderTokens.PlaySize + (float)VoiceRecorderTokens.RowInnerSpacing;
            float waveRight = revTimerX - (float)VoiceRecorderTokens.RowInnerSpacing;
            float waveW = MathF.Max(0f, waveRight - waveLeft);
            float waveH = (float)VoiceRecorderTokens.ReviewWaveHeight;
            float waveY = contentTop + (contentH - waveH) * 0.5f;

            _lastReviewWaveLeft = waveLeft - box.Left;
            double progress = _time > 0 ? Math.Clamp(_reviewPosition / _time, 0.0, 1.0) : 0.0;
            _lastReviewWaveExtent = VoiceRecorderBarsPainter.Draw(
                dc,
                new Rect(waveLeft, waveY, waveW, waveH),
                _reviewPeaks,
                progress,
                tokens.Foreground,
                flexible: true,
                ref _reviewFittedPeaks,
                ref _reviewFittedCount);

            revLayout.Paint(dc, new Point(revTimerX, revTimerY), new Paint(tokens.Foreground));

            if (useLayer)
            {
                dc.PopLayer();
            }
        }

        dc.Restore();
    }

    private void OnComposerPointerDown(PointerEvent e)
    {
        if (_phase != VoiceRecorderPhase.Review || (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left))
        {
            return;
        }
        if (!TryComputeReviewFraction(e, out double fraction, strictHit: true))
        {
            return;
        }
        _reviewScrubbing = true;
        _reviewScrubPointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        SeekReview(fraction);
        e.StopPropagation();
    }

    private void OnComposerPointerMove(PointerEvent e)
    {
        if (!_reviewScrubbing || e.PointerId != _reviewScrubPointerId)
        {
            return;
        }
        if (TryComputeReviewFraction(e, out double fraction, strictHit: false))
        {
            SeekReview(fraction);
        }
    }

    private void OnComposerPointerUp(PointerEvent e)
    {
        if (!_reviewScrubbing || e.PointerId != _reviewScrubPointerId)
        {
            return;
        }
        _reviewScrubbing = false;
        _reviewScrubPointerId = -1;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
    }

    private bool TryComputeReviewFraction(PointerEvent e, out double fraction, bool strictHit)
    {
        fraction = 0.0;
        var el = e.CurrentTarget ?? _composerSurfaceRef.Current;
        if (el is null)
        {
            return false;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        double waveLeft = _lastReviewWaveLeft > 0 ? _lastReviewWaveLeft : 98.0;
        double extent = _lastReviewWaveExtent > 1.0 ? _lastReviewWaveExtent : Math.Max(0.0, b.Width - 196.0);
        if (extent <= 1.0)
        {
            return false;
        }
        double localX = e.Position.X - b.Left;
        if (strictHit && (localX < waveLeft - 4.0 || localX > waveLeft + extent + 4.0))
        {
            return false;
        }
        fraction = Math.Clamp((localX - waveLeft) / extent, 0.0, 1.0);
        return true;
    }

    // ---- Keyboard handling ----

    private void OnRootKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape && _phase != VoiceRecorderPhase.Idle)
        {
            Discard();
            _micBtnRef.Current?.Focus();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    // ---- Playback ----

    private void ToggleBubble(BubbleRuntime bubble)
    {
        if (bubble.IsPlaying)
        {
            SetBubblePlaying(bubble, false);
            return;
        }
        PauseAll();
        double duration = bubble.Message.Duration.TotalSeconds;
        if (bubble.Position >= duration - 1e-6)
        {
            bubble.Position = 0.0;
        }
        SetBubblePlaying(bubble, true);
        EnsureLoop();
    }

    private void SetBubblePlaying(BubbleRuntime bubble, bool playing)
    {
        if (bubble.IsPlaying == playing)
        {
            return;
        }
        bubble.IsPlaying = playing;
        UpdateBubblePlayVisual(bubble);
        InvalidateBubble(bubble);
    }

    private void SeekBubble(BubbleRuntime bubble, double fraction)
    {
        double duration = bubble.Message.Duration.TotalSeconds;
        bubble.Position = Math.Clamp(fraction, 0.0, 1.0) * duration;
        InvalidateBubble(bubble);
    }

    private void PauseAll()
    {
        for (int i = 0; i < _bubbles.Count; i++)
        {
            SetBubblePlaying(_bubbles[i], false);
        }
        if (_reviewPlaying)
        {
            _reviewPlaying = false;
            UpdateReviewPlayVisual();
            InvalidateComposer();
        }
    }

    // ---- 60fps zero-rebuild frame loop ----

    private void EnsureLoop()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastFrameClock ??= Root.Clock.Now;
        _timer = Root.Clock.Schedule(s_frameInterval, OnFrameTick);
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _lastFrameClock = null;
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            _lastFrameClock = null;
            return;
        }
        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            if (_lastFrameClock is { } prev)
            {
                double delta = (clock.Now - prev).TotalSeconds;
                if (delta > 0.0001)
                {
                    dt = Math.Min(delta, 0.05);
                }
            }
            _lastFrameClock = clock.Now;
        }

        bool keepRunning = Step(dt);
        if (keepRunning)
        {
            _timer = Root?.Clock?.Schedule(s_frameInterval, OnFrameTick);
        }
        else
        {
            _lastFrameClock = null;
        }
    }

    /// <summary>Advances the take clock, playback, morphs, presence pop-ins, blur-fades, and fly-in by <paramref name="dt"/> seconds.</summary>
    internal bool Step(double dt)
    {
        if (dt <= 0.0)
        {
            return false;
        }

        bool active = false;
        bool composerDirty = false;
        bool buttonsDirty = false;
        var level = EffectiveMotionLevel;

        FlushPostCommitActions();

        // 1. Recording clock + 90ms samples + breathing rose dot
        if (_phase == VoiceRecorderPhase.Recording)
        {
            double max = EffectiveMaxSeconds;
            _time = Math.Min(max, _time + dt);
            FillSamples();
            UpdateStopAriaName(_time);
            _dotOpacity = level == ArcMotionLevel.Off ? 1.0 : VoiceRecorderMotion.DotOpacity(_time);
            composerDirty = true;
            if (_time >= max - 1e-9)
            {
                StopRecording();
            }
            else
            {
                active = true;
            }
        }

        // 2. Review playback
        if (_reviewPlaying)
        {
            _reviewPosition += dt;
            if (_reviewPosition >= _time)
            {
                _reviewPosition = _time;
                _reviewPlaying = false;
                UpdateReviewPlayVisual();
            }
            else
            {
                active = true;
            }
            composerDirty = true;
        }

        // 3. Thread bubble playback
        for (int i = 0; i < _bubbles.Count; i++)
        {
            var bubble = _bubbles[i];
            if (!bubble.IsPlaying)
            {
                continue;
            }
            double duration = bubble.Message.Duration.TotalSeconds;
            bubble.Position += dt;
            if (bubble.Position >= duration)
            {
                bubble.Position = duration;
                SetBubblePlaying(bubble, false);
            }
            else
            {
                InvalidateBubble(bubble);
                active = true;
            }
        }

        // 4. Composer morph spring
        if (_morphSpring.Step(dt))
        {
            active = true;
            composerDirty = true;
            buttonsDirty = true;
        }
        else if (_morphIsMic && _micBtnRef.Current is not null)
        {
            buttonsDirty = true;
        }

        // 5. Presence pop-ins (Discard, Stop, Send, Mic)
        if (_discardPresence.Step(dt)) { active = true; buttonsDirty = true; }
        if (_stopPresence.Step(dt)) { active = true; buttonsDirty = true; }
        if (_sendPresence.Step(dt)) { active = true; buttonsDirty = true; }
        if (_micPresence.Step(dt)) { active = true; buttonsDirty = true; }

        // 6. Blur fades (Hint, RecordingRow, ReviewRow)
        if (_hintFade.Step(dt)) { active = true; composerDirty = true; }
        if (_recordingFade.Step(dt)) { active = true; composerDirty = true; }
        if (_reviewFade.Step(dt)) { active = true; composerDirty = true; buttonsDirty = true; }

        // 7. Sent bubble fly-in spring
        if (_flyInSpring.IsActive)
        {
            bool flying = _flyInSpring.Step(dt);
            ApplyFlyInTransform();
            if (flying)
            {
                active = true;
            }
            else
            {
                ClearFlyInTransform();
            }
        }

        // 8. Smooth 134ms scroll-to-end
        if (_scrollAnimating)
        {
            _scrollElapsed += dt;
            double dur = VoiceRecorderMotion.Scroll.TotalSeconds;
            double t = dur <= 0 ? 1.0 : Math.Clamp(_scrollElapsed / dur, 0.0, 1.0);
            double eased = t < 0.5 ? 2.0 * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 2.0) / 2.0;
            double y = _scrollStartY + (_scrollTargetY - _scrollStartY) * eased;
            _listScroll.JumpTo(0.0, y);
            if (t >= 1.0)
            {
                _scrollAnimating = false;
            }
            else
            {
                active = true;
            }
        }

        if (buttonsDirty)
        {
            ApplyComposerButtonStyles();
        }
        if (composerDirty)
        {
            InvalidateComposer();
        }
        return active;
    }

    // ---- Style & visual imperative sync (ZERO DOM rebuilds!) ----

    private void ApplyComposerButtonStyles()
    {
        var level = EffectiveMotionLevel;
        ApplyPresenceButton(_discardBtnRef.Current, _discardPresence, level);
        ApplyPresenceButton(_stopBtnRef.Current, _stopPresence, level);
        ApplyPresenceButton(_sendBtnRef.Current, _sendPresence, level);
        ApplyDiscardHoverStyle();

        // Review play button follows _reviewFade opacity & is interactive only in Review phase
        if (_reviewPlayBtnRef.Current is { } revBtn)
        {
            bool interactive = _phase == VoiceRecorderPhase.Review;
            double alpha = _reviewFade.Value;
            bool visible = interactive || alpha > 0.002;
            revBtn.SetStyleOverride("visibility", visible ? "visible" : "hidden");
            revBtn.SetStyleOverride("pointer-events", interactive ? "auto" : "none");
            revBtn.SetStyleOverride("opacity", visible ? Math.Clamp(alpha, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture) : "0");
        }

        // Mic button: handles both presence pop-in (after Send) and bar→mic layout fold morph (after Discard)
        if (_micBtnRef.Current is { } micBtn)
        {
            bool morphingMic = _morphSpring.IsActive && _morphIsMic;
            if (morphingMic)
            {
                var r = _morphSpring.Current;
                micBtn.SetStyleOverride("visibility", "visible");
                micBtn.SetStyleOverride("pointer-events", "auto");
                micBtn.SetStyleOverride("opacity", "1");
                micBtn.SetStyleOverride("transform", null);
                micBtn.SetStyleOverride("right", "auto");
                micBtn.SetStyleOverride("left", FormattableString.Invariant($"{r.X:0.##}px"));
                micBtn.SetStyleOverride("width", FormattableString.Invariant($"{MathF.Max(48f, r.Width):0.##}px"));
            }
            else
            {
                micBtn.SetStyleOverride("left", "auto");
                micBtn.SetStyleOverride("right", "0px");
                micBtn.SetStyleOverride("width", "48px");
                ApplyPresenceButton(micBtn, _micPresence, level);
            }
        }
    }

    private static void ApplyPresenceButton(Element? el, VoiceRecorderPresenceChannel channel, ArcMotionLevel level)
    {
        if (el is null)
        {
            return;
        }
        bool visible = channel.IsVisible;
        el.SetStyleOverride("visibility", visible ? "visible" : "hidden");
        el.SetStyleOverride("pointer-events", channel.IsShown ? "auto" : "none");
        if (!visible)
        {
            el.SetStyleOverride("opacity", "0");
            el.SetStyleOverride("transform", null);
            return;
        }
        double op = Math.Clamp(channel.Value, 0.0, 1.0);
        el.SetStyleOverride("opacity", op >= 0.999 ? "1" : op.ToString("0.###", CultureInfo.InvariantCulture));
        double scale = channel.ScaleFor(level);
        el.SetStyleOverride("transform", Math.Abs(scale - 1.0) < 0.002
            ? null
            : FormattableString.Invariant($"scale({scale:0.###})"));
    }

    private void ApplyDiscardHoverStyle()
    {
        if (_discardBtnRef.Current is not { } btn)
        {
            return;
        }
        if (_discardHovered && _discardPresence.IsShown)
        {
            var tokens = ArcThemeManager.PeekTokens();
            btn.SetStyleOverride("background-color", ArcSpecialParts.CssColor(tokens.SurfaceMuted));
            btn.SetStyleOverride("color", ArcSpecialParts.CssColor(VoiceRecorderTokens.RecordColor(tokens)));
        }
        else
        {
            btn.SetStyleOverride("background-color", null);
            btn.SetStyleOverride("color", null);
        }
    }

    private void ApplyFlyInTransform()
    {
        if (_flyInBubble?.PillRef.Current is not { } pillEl)
        {
            return;
        }
        var cur = _flyInSpring.Current;
        var box = pillEl.GetBoundingClientRect();
        float sx = box.Width > 1f ? Math.Clamp(cur.Width / box.Width, 0.25f, 3.0f) : 1f;
        float sy = box.Height > 1f ? Math.Clamp(cur.Height / box.Height, 0.25f, 3.0f) : 1f;
        pillEl.SetStyleOverride("transform-origin", "0 0");
        pillEl.SetStyleOverride("transform", FormattableString.Invariant($"translate({cur.X:0.##}px,{cur.Y:0.##}px) scale({sx:0.###},{sy:0.###})"));
    }

    private void ClearFlyInTransform()
    {
        if (_flyInBubble?.PillRef.Current is { } pillEl)
        {
            pillEl.SetStyleOverride("transform", null);
            pillEl.SetStyleOverride("transform-origin", null);
        }
        _flyInBubble = null;
    }

    private void UpdateReviewPlayVisual()
    {
        if (_reviewPlayGlyphRef.Current is { } playG)
        {
            playG.SetStyleOverride("display", _reviewPlaying ? "none" : "block");
        }
        if (_reviewPauseGlyphRef.Current is { } pauseG)
        {
            pauseG.SetStyleOverride("display", _reviewPlaying ? "block" : "none");
        }
        if (_reviewPlayBtnRef.Current is { } btn)
        {
            var labels = EffectiveLabels;
            btn.SetAttributeOverride("aria-label", _reviewPlaying ? labels.PausePreview : labels.PlayPreview);
            btn.SetAttributeOverride("data-playing", _reviewPlaying ? "true" : "false");
        }
    }

    private void UpdateBubblePlayVisual(BubbleRuntime bubble)
    {
        if (bubble.PlayGlyphRef.Current is { } playG)
        {
            playG.SetStyleOverride("display", bubble.IsPlaying ? "none" : "block");
        }
        if (bubble.PauseGlyphRef.Current is { } pauseG)
        {
            pauseG.SetStyleOverride("display", bubble.IsPlaying ? "block" : "none");
        }
        if (bubble.PlayBtnRef.Current is { } btn)
        {
            var labels = EffectiveLabels;
            var msg = bubble.Message;
            string time = VoiceRecorderClock.Format(msg.Duration.TotalSeconds);
            string aria = msg.IsIncoming
                ? (bubble.IsPlaying ? labels.PauseIncoming(msg.From ?? string.Empty, time) : labels.PlayIncoming(msg.From ?? string.Empty, time))
                : (bubble.IsPlaying ? labels.PauseOwn(time) : labels.PlayOwn(time));
            btn.SetAttributeOverride("aria-label", aria);
            btn.SetAttributeOverride("data-playing", bubble.IsPlaying ? "true" : "false");
        }
    }

    private void UpdateStopAriaName(double seconds)
    {
        if (_stopBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-label", EffectiveLabels.StopAt(VoiceRecorderClock.Format(seconds)));
        }
    }

    private void SetPhase(VoiceRecorderPhase next)
    {
        if (_phase == next)
        {
            return;
        }
        _phase = next;
        _rootRef.Current?.SetAttributeOverride("data-phase", PhaseAttributeValue(next));
        OnPhaseChanged?.Invoke(next);
    }

    private static string PhaseAttributeValue(VoiceRecorderPhase phase) => phase switch
    {
        VoiceRecorderPhase.Recording => "recording",
        VoiceRecorderPhase.Review => "review",
        _ => "idle",
    };

    private void Announce(string text)
    {
        _announcement = text;
        _rootRef.Current?.SetAttributeOverride("data-announcement", text);
    }

    // ---- Helpers ----

    private void SyncBoundMessages()
    {
        if (!_messagesInitialized || !ReferenceEquals(Messages, _lastBoundMessages))
        {
            _lastBoundMessages = Messages;
            _messagesInitialized = true;
            _messages.Clear();
            _bubbles.Clear();
            IReadOnlyList<VoiceRecorderMessage> source = Messages ?? VoiceRecorderSamples.Thread();
            for (int i = 0; i < source.Count; i++)
            {
                var msg = source[i];
                _messages.Add(msg);
                _bubbles.Add(new BubbleRuntime(msg));
            }
            _needsInitialScrollToEnd = true;
        }
    }

    private void EnsureMessagesInitialized()
    {
        if (!_messagesInitialized)
        {
            SyncBoundMessages();
        }
    }

    private BubbleRuntime? FindBubble(string id)
    {
        for (int i = 0; i < _bubbles.Count; i++)
        {
            if (string.Equals(_bubbles[i].Message.Id, id, StringComparison.Ordinal))
            {
                return _bubbles[i];
            }
        }
        return null;
    }

    private void FillSamples()
    {
        int born = Math.Min(_samples.Length, VoiceRecorderPeaks.SampleCount(_time));
        var source = LevelSource;
        while (_sampleCount < born)
        {
            int i = _sampleCount;
            double level = source is not null
                ? source(_take, i)
                : i < _simulated.Length ? _simulated[i] : VoiceRecorderPeaks.Silence;
            _samples[i] = double.IsNaN(level)
                ? VoiceRecorderPeaks.Silence
                : Math.Clamp(level, VoiceRecorderPeaks.Silence, VoiceRecorderPeaks.Loudest);
            _sampleCount++;
        }
    }

    private VoiceRecorderMessage TakeAsMessage(string? meta)
    {
        var samples = new ArraySegment<double>(_samples, 0, _sampleCount);
        double seconds = _time;
        return new VoiceRecorderMessage(
            string.Create(CultureInfo.InvariantCulture, $"voice-note-{++_sentCount}-{_take}"),
            TimeSpan.FromSeconds(seconds),
            VoiceRecorderPeaks.Resample(samples, VoiceRecorderPeaks.BarCount(seconds)),
            null,
            meta);
    }

    private void StartMorph(Rect from, bool toMic, ArcMotionLevel level, float width)
    {
        _morphIsMic = toMic;
        if (level != ArcMotionLevel.Full || width <= 1f)
        {
            _morphSpring.Stop();
            return;
        }
        var to = toMic ? MicRect(width) : CapsuleRect(width);
        _morphSpring.Start(from, to);
    }

    private float ResolveComposerWidth()
    {
        if (_composerRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 1f)
            {
                _lastComposerWidth = r.Width;
                return r.Width;
            }
        }
        return _lastComposerWidth > 1f ? _lastComposerWidth : 388f;
    }

    private static Rect MicRect(float width)
    {
        float h = (float)VoiceRecorderTokens.ComposerHeight;
        return new Rect(MathF.Max(0f, width - h), 0f, h, h);
    }

    private static Rect CapsuleRect(float width)
    {
        float left = (float)(VoiceRecorderTokens.DiscardSize + VoiceRecorderTokens.ComposerGap);
        float h = (float)VoiceRecorderTokens.ComposerHeight;
        float rightGap = (float)VoiceRecorderTokens.ComposerGap;
        return new Rect(left, 0f, MathF.Max(0f, width - left - rightGap - h), h);
    }

    private void ScrollToEnd(bool animate)
    {
        double target = Math.Max(0.0, _listScroll.MaxOffset.Y);
        if (!animate || Math.Abs(target - _listScroll.OffsetY) < 0.5)
        {
            _scrollAnimating = false;
            _listScroll.JumpTo(0.0, target);
            return;
        }
        _scrollStartY = _listScroll.OffsetY;
        _scrollTargetY = target;
        _scrollElapsed = 0.0;
        _scrollAnimating = true;
        EnsureLoop();
    }

    private void InvalidateComposer() =>
        (_composerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static void InvalidateBubble(BubbleRuntime bubble) =>
        (bubble.WaveSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private TextLayout GetHintLayout(TextEngine engine, string text, float fontSize, float maxWidth)
    {
        if (_cachedHintLayout is not null
            && ReferenceEquals(_composerTextEngine, engine)
            && string.Equals(_cachedHintText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedHintMaxW - maxWidth) < 0.5f)
        {
            return _cachedHintLayout;
        }
        ResetComposerTextEngineIfChanged(engine);
        _cachedHintText = text;
        _cachedHintMaxW = maxWidth;
        _cachedHintLayout = VoiceRecorderTextHelper.CreateTextLayout(engine, text, fontSize, tabular: false, maxWidth: maxWidth, ellipsis: true);
        return _cachedHintLayout;
    }

    private TextLayout GetRecordTimerLayout(TextEngine engine, string text, float fontSize)
    {
        if (_cachedRecTimerLayout is not null
            && ReferenceEquals(_composerTextEngine, engine)
            && string.Equals(_cachedRecTimerText, text, StringComparison.Ordinal))
        {
            return _cachedRecTimerLayout;
        }
        ResetComposerTextEngineIfChanged(engine);
        if (_cachedRecTimerSlotW <= 0f)
        {
            var probe = VoiceRecorderTextHelper.CreateTextLayout(engine, "0:00.0", fontSize, tabular: true);
            _cachedRecTimerSlotW = MathF.Ceiling(probe.Width);
        }
        _cachedRecTimerText = text;
        _cachedRecTimerLayout = VoiceRecorderTextHelper.CreateTextLayout(engine, text, fontSize, tabular: true);
        return _cachedRecTimerLayout;
    }

    private TextLayout GetReviewTimerLayout(TextEngine engine, string text, float fontSize)
    {
        if (_cachedRevTimerLayout is not null
            && ReferenceEquals(_composerTextEngine, engine)
            && string.Equals(_cachedRevTimerText, text, StringComparison.Ordinal))
        {
            return _cachedRevTimerLayout;
        }
        ResetComposerTextEngineIfChanged(engine);
        _cachedRevTimerText = text;
        _cachedRevTimerLayout = VoiceRecorderTextHelper.CreateTextLayout(engine, text, fontSize, tabular: true);
        return _cachedRevTimerLayout;
    }

    private void ResetComposerTextEngineIfChanged(TextEngine engine)
    {
        if (ReferenceEquals(_composerTextEngine, engine))
        {
            return;
        }
        _composerTextEngine = engine;
        _cachedHintLayout = null;
        _cachedRecTimerLayout = null;
        _cachedRecTimerSlotW = 0f;
        _cachedRevTimerLayout = null;
    }
}
