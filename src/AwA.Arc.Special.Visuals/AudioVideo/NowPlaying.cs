using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Persistent "now playing" media player matching official Arc <c>NowPlaying</c> 1:1:
/// a 336 × 64 px mini bar (cover thumbnail, title/artist, 3-bar dancing levels, play and next) that
/// grows in place in one continuous spring morph (<c>Expand</c> ω=11.34 ζ=0.9 / <c>Collapse</c> ω=11.3 ζ=1)
/// into the 410.8 px full player with a 192 px cover banner, 54-bar scrubbable waveform with continuous
/// playhead cut and 1.18× firm-spring stretch, tabular elapsed/remaining timestamps, and previous/play/next
/// controls. Shared artwork, play, and next elements fly between layouts while secondary parts stagger in
/// and out with vertical rise and 2 px blur. Pull the full cover down (> 70 px or ≥ 600 px/s flick) or
/// press Escape to fold back.
/// <para>
/// All continuous animations (shell spring, shared-element flight, artwork slide/blur/crossfade, play/pause
/// glyph morph, waveform cut/stretch, level bars, restart glide, pull-to-collapse) run via
/// <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> and imperative
/// <see cref="Element.SetStyleOverride"/> with zero per-frame DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class NowPlaying : Component
{
    private const double WaveBarGap = 2.0;
    private const double WaveBarRadius = 2.0;
    private const double WaveBarMinHeight = 3.0;
    private const double WaveScrubStretch = 1.18;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Presence channels for single-layout parts (exact official delays & vertical rises)
    private struct PresenceChannel
    {
        public double Offset;
        public double DelaySec;
        public double Value;
        public double StartValue;
        public double Elapsed;
        public double Duration;
        public bool Present;
        public bool Entering;
        public bool Travel;
        public bool Animating;

        public static PresenceChannel Create(double offset, double delayMs, bool initialPresent) => new()
        {
            Offset = offset,
            DelaySec = delayMs / 1000.0,
            Value = initialPresent ? 1.0 : 0.0,
            StartValue = initialPresent ? 1.0 : 0.0,
            Present = initialPresent,
            Entering = initialPresent,
            Animating = false,
        };

        public void Show(bool animate, ArcMotionLevel level)
        {
            Present = true;
            Entering = true;
            if (!animate || level == ArcMotionLevel.Off)
            {
                Value = 1.0;
                StartValue = 1.0;
                Animating = false;
                return;
            }
            Travel = level == ArcMotionLevel.Full;
            StartValue = Value;
            Elapsed = Travel ? -DelaySec : 0.0;
            Duration = NowPlayingMotion.EnterSec;
            Animating = true;
        }

        public void Hide(bool animate, ArcMotionLevel level)
        {
            Present = false;
            Entering = false;
            if (!animate || level == ArcMotionLevel.Off)
            {
                Value = 0.0;
                StartValue = 0.0;
                Animating = false;
                return;
            }
            Travel = level == ArcMotionLevel.Full;
            StartValue = Value;
            Elapsed = 0.0;
            Duration = Travel ? NowPlayingMotion.ExitSec : NowPlayingMotion.ReducedExitSec;
            Animating = true;
        }

        public bool Step(double dt)
        {
            if (!Animating)
            {
                return false;
            }
            Elapsed += dt;
            if (Elapsed < 0.0)
            {
                return true;
            }
            double t = Duration > 0.0 ? Math.Clamp(Elapsed / Duration, 0.0, 1.0) : 1.0;
            double eased = Entering ? NowPlayingMotion.EnterEase(t) : NowPlayingMotion.ExitEase(t);
            double target = Entering ? 1.0 : 0.0;
            Value = StartValue + (target - StartValue) * eased;
            if (t >= 1.0)
            {
                Value = target;
                Animating = false;
            }
            return Animating;
        }
    }

    // Track text face swap channel (exact official 120ms exit rise -6px, 240ms enter rise +6px + 2px blur)
    private struct TextFaceChannel
    {
        public double Value;
        public double StartValue;
        public double Elapsed;
        public double Duration;
        public bool Entering;
        public bool Travel;
        public bool Animating;

        public static TextFaceChannel Create(bool visible) => new()
        {
            Value = visible ? 1.0 : 0.0,
            StartValue = visible ? 1.0 : 0.0,
            Entering = visible,
        };

        public void AnimateTo(bool entering, bool animate, ArcMotionLevel level)
        {
            Entering = entering;
            if (!animate || level == ArcMotionLevel.Off)
            {
                Value = entering ? 1.0 : 0.0;
                StartValue = Value;
                Animating = false;
                return;
            }
            Travel = level == ArcMotionLevel.Full;
            StartValue = entering ? 0.0 : Value;
            Value = StartValue;
            Elapsed = 0.0;
            Duration = entering ? NowPlayingMotion.EnterSec : NowPlayingMotion.GlyphOutSec;
            Animating = true;
        }

        public bool Step(double dt)
        {
            if (!Animating)
            {
                return false;
            }
            Elapsed += dt;
            double t = Duration > 0.0 ? Math.Clamp(Elapsed / Duration, 0.0, 1.0) : 1.0;
            double eased = Entering ? NowPlayingMotion.EnterEase(t) : NowPlayingMotion.EaseOut(t);
            double target = Entering ? 1.0 : 0.0;
            Value = StartValue + (target - StartValue) * eased;
            if (t >= 1.0)
            {
                Value = target;
                Animating = false;
            }
            return Animating;
        }
    }

    // Reactive state (only mutated on discrete state transitions / 1Hz whole-second ticks — NEVER per-frame!)
    private readonly State<int> _index = new(0);
    private readonly State<bool> _playing = new(false);
    private readonly State<bool> _expanded = new(false);
    private readonly State<int> _displaySec = new(0);
    private readonly State<int> _textSwapRev = new(0);
    private bool _hasLocalIndex;
    private bool _hasLocalPlaying;
    private bool _hasLocalExpanded;

    // Element refs for zero-DOM-rebuild animation
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _clipRef = new();
    private readonly Ref<Element> _shellSurfaceRef = new();
    private readonly Ref<Element> _artHitRef = new();
    private readonly Ref<Element> _mainRef = new();
    private readonly Ref<Element> _miniFaceARef = new();
    private readonly Ref<Element> _miniFaceBRef = new();
    private readonly Ref<Element> _collapseRef = new();
    private readonly Ref<Element> _infoRef = new();
    private readonly Ref<Element> _fullFaceARef = new();
    private readonly Ref<Element> _fullFaceBRef = new();
    private readonly Ref<Element> _waveAreaRef = new();
    private readonly Ref<Element> _waveSurfaceRef = new();
    private readonly Ref<Element> _prevRef = new();
    private readonly Ref<Element> _playRef = new();
    private readonly Ref<Element> _playGlyphRef = new();
    private readonly Ref<Element> _nextRef = new();
    private readonly Ref<Element> _nextGlyphRef = new();
    private readonly Ref<Element> _collapseGlyphRef = new();
    private readonly Ref<Element> _prevGlyphRef = new();

    // Playback clock, levels, peaks
    private readonly NowPlayingClock _clock = new();
    private readonly NowPlayingLevelsModel _levelsModel = new();
    private IReadOnlyList<NowPlayingTrack> _resolvedTracks = NowPlayingSamples.CreateTracks();
    private double[] _peaks = [];
    private string? _peaksTrackId;
    private IReadOnlyList<double>? _peaksSource;
    private int _peaksCountCached;
    private TimeSpan? _lastAppliedCurrentTime;
    private int _shownSecond = -1;
    private double _shownDuration = -1;

    // Layout & morph spring
    private NowPlayingLayout _layout = NowPlayingLayout.Compute(NowPlayingLayout.MaxShellWidth, false);
    private double _heightValue = NowPlayingLayout.MiniShellHeight;
    private double _heightVel;
    private bool _heightAnimating;
    private bool _heightIsTween;
    private double _heightTweenStart;
    private double _heightTweenTarget;
    private double _heightTweenElapsed;
    private bool _targetExpanded;
    private bool _fly;
    private bool _initialized;

    // Presence channels
    private PresenceChannel _mainPresence = PresenceChannel.Create(4, 100, true);
    private PresenceChannel _levelsPresence = PresenceChannel.Create(0, 140, true);
    private PresenceChannel _progressPresence = PresenceChannel.Create(0, 160, true);
    private PresenceChannel _infoPresence = PresenceChannel.Create(12, 80, false);
    private PresenceChannel _wavePresence = PresenceChannel.Create(14, 120, false);
    private PresenceChannel _prevPresence = PresenceChannel.Create(10, 140, false);
    private PresenceChannel _collapsePresence = PresenceChannel.Create(0, 160, false);
    private PresenceChannel _nextPresence = PresenceChannel.Create(0, 140, true);

    // Track swap (artwork slide/blur/crossfade + dual text faces)
    private NowPlayingTrack? _currentTrack;
    private NowPlayingTrack? _outgoingTrack;
    private double _artSlide = 1.0;
    private double _artSlideVel;
    private bool _artSlideAnimating;
    private double _artFade = 1.0;
    private double _artFadeElapsed = NowPlayingMotion.FadeSec;
    private double _artSign = 1.0;
    private bool _artTravel = true;

    private int _activeFace; // 0 = A, 1 = B
    private string _faceATitle = string.Empty;
    private string _faceAArtist = string.Empty;
    private string _faceBTitle = string.Empty;
    private string _faceBArtist = string.Empty;
    private TextFaceChannel _faceAChannel = TextFaceChannel.Create(true);
    private TextFaceChannel _faceBChannel = TextFaceChannel.Create(false);

    // Play/pause morphing glyph & play button style crossfade
    private bool _lastPlaying;
    private double _playIconVal = 1.0;
    private double _playIconVel;
    private double _playIconStart = 1.0;
    private double _playIconElapsed = NowPlayingMotion.FadeSec;
    private bool _playIconSpring;
    private bool _playIconAnimating;

    private double _pauseIconVal;
    private double _pauseIconVel;
    private double _pauseIconStart;
    private double _pauseIconElapsed = NowPlayingMotion.FadeSec;
    private bool _pauseIconSpring;
    private bool _pauseIconAnimating;
    private bool _playGlyphTravel = true;

    private double _playFullBlend;
    private double _playFullStart;
    private double _playFullTarget;
    private double _playFullElapsed = NowPlayingMotion.EnterSec;
    private bool _playPressed;
    private bool _collapseHovered;
    private bool _collapsePressed;

    // Waveform scrub & stretch spring
    private bool _scrubbing;
    private long _scrubPointerId = -1;
    private double _waveStretch = 1.0;
    private double _waveStretchVel;
    private double _waveStretchTarget = 1.0;
    private bool _waveStretchAnimating;

    // Restart smooth-spring glide
    private double _restartOffset;
    private double _restartVel;
    private bool _restartAnimating;

    // Pull-to-collapse gesture on artwork
    private bool _pulling;
    private long _pullPointerId = -1;
    private float _pullStartY;
    private float _pullLastY;
    private TimeSpan _pullLastTime;
    private double _pullVelocityY;
    private double _pullOffset;
    private double _pullVel;
    private bool _pullAnimating;
    private SpringSpec _pullSpring = NowPlayingPull.ReturnSpring;

    // Pending skip metadata (for accurate direction/reason on controlled/uncontrolled index changes)
    private NowPlayingSkipDirection? _pendingDirection;
    private NowPlayingIndexChangeReason? _pendingReason;
    private int _lastIndex = -1;
    private bool _readyNotified;
    private IDisposable? _timer;

    // ------------------------------------------------------------------ Public API

    /// <summary>Queue of tracks; defaults to <see cref="NowPlayingSamples.CreateTracks"/>.</summary>
    public IReadOnlyList<NowPlayingTrack>? Tracks { get; set; }

    /// <summary>Optional controlled active track index.</summary>
    public int? Index { get; set; }

    /// <summary>Initial active track index when <see cref="Index"/> is uncontrolled (default 0).</summary>
    public int DefaultIndex { get; set; }

    /// <summary>Optional controlled playing state.</summary>
    public bool? IsPlaying { get; set; }

    /// <summary>Initial playing state when <see cref="IsPlaying"/> is uncontrolled (default false).</summary>
    public bool DefaultIsPlaying { get; set; }

    /// <summary>Optional controlled expanded state (false shows the 336×64 mini bar; true shows the full player).</summary>
    public bool? IsExpanded { get; set; }

    /// <summary>Initial expanded state when <see cref="IsExpanded"/> is uncontrolled (default false).</summary>
    public bool DefaultIsExpanded { get; set; }

    /// <summary>
    /// Host-reported playback position (for wiring real audio). Each new value corrects the built-in clock,
    /// which continues smoothly between updates; ignored while the user is dragging the waveform.
    /// </summary>
    public TimeSpan? CurrentTime { get; set; }

    /// <summary>Current playback position (read-only).</summary>
    public TimeSpan Position => TimeSpan.FromSeconds(_clock.Position);

    /// <summary>Current active track, or null when the queue is empty.</summary>
    public NowPlayingTrack? CurrentTrack => _currentTrack;

    /// <summary>Number of waveform bars rendered across the scrubber (default 54, clamped 8..240).</summary>
    public int PeakCount { get; set; } = NowPlayingPeaks.DefaultCount;

    /// <summary>Elapsed time beyond which Previous restarts the current track instead of skipping back (default 3 s).</summary>
    public TimeSpan RestartThreshold { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Arrow-key seek step on the waveform slider (default 5 s).</summary>
    public TimeSpan SeekStep { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Page Up / Page Down seek step on the waveform slider (default 30 s).</summary>
    public TimeSpan SeekPageStep { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Accessible label for the player region ("Now playing").</summary>
    public string Label { get; set; } = "Now playing";

    /// <summary>Optional localized labels override; defaults to English <see cref="NowPlayingLabels"/>.</summary>
    private NowPlayingLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public NowPlayingLabels Labels
    {
        get => _labelsOverride ?? NowPlayingLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private NowPlayingLabels EffectiveLabels =>
        _labelsOverride ?? NowPlayingLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional explicit shell width (clamped to max 336 px); null fills up to 336 px.</summary>
    public float? Width { get; set; }

    /// <summary>Optional compact-mode override (drops mini next button); null follows the 360 px viewport breakpoint.</summary>
    public bool? IsCompact { get; set; }

    /// <summary>Optional per-instance motion level override (e.g., for Reduced Motion demos and tests).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked once when the player mounts so hosts can call <see cref="Play"/>, <see cref="Next"/>, etc.</summary>
    public Action<NowPlaying>? OnReady { get; set; }

    /// <summary>Invoked when the active track index changes.</summary>
    public Action<int>? OnIndexChanged { get; set; }

    /// <summary>Detailed track index change callback carrying direction and reason.</summary>
    public Action<NowPlayingIndexChangedEventArgs>? OnIndexChangedDetail { get; set; }

    /// <summary>Invoked when playback starts or pauses.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Detailed play/pause callback.</summary>
    public Action<NowPlayingPlayingChangedEventArgs>? OnPlayingChangedDetail { get; set; }

    /// <summary>Invoked when the user scrubs, keyboard-seeks, restarts, or calls <see cref="SeekTo"/>.</summary>
    public Action<TimeSpan>? OnSeek { get; set; }

    /// <summary>Detailed seek callback carrying the seek reason.</summary>
    public Action<NowPlayingSeekEventArgs>? OnSeekRequested { get; set; }

    /// <summary>Invoked when expanded/mini mode toggles.</summary>
    public Action<bool>? OnExpandedChanged { get; set; }

    /// <summary>Detailed expand/collapse callback.</summary>
    public Action<NowPlayingExpandedChangedEventArgs>? OnExpandedChangedDetail { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection (tests)

    internal NowPlayingLayout CurrentLayout => _layout;

    internal NowPlayingClock Clock => _clock;

    internal NowPlayingLevelsModel LevelsModel => _levelsModel;

    internal double ShellHeight => _heightValue;

    internal double ShellRadius => NowPlayingLayout.RadiusAt(Math.Clamp(_layout.Progress(_heightValue), 0.0, 1.2));

    internal double PullOffset => _pullOffset;

    internal double WaveStretch => _waveStretch;

    internal bool IsMorphing => _heightAnimating;

    internal bool IsScrubbing => _scrubbing;

    internal bool IsArtworkSwapping => _artSlideAnimating || _artFade < 0.999;

    internal double DisplayedSeconds => Math.Clamp(_clock.Position + _restartOffset, 0.0, _clock.Duration);

    internal IReadOnlyList<double> Peaks => _peaks;

    internal string AnnouncementText
    {
        get
        {
            var labels = EffectiveLabels;
            if (_currentTrack is null) return string.Empty;
            bool playing = CurrentPlayingPeek;
            return NowPlayingLabels.Format(
                labels.Announcement,
                _currentTrack.Title,
                _currentTrack.Artist,
                playing ? labels.Playing : labels.Paused);
        }
    }

    internal Rect SharedArtRect => NowPlayingLayout.Lerp(_layout.MiniArt, _layout.FullArt, SharedProgress);

    internal Rect SharedPlayRect => NowPlayingLayout.Lerp(_layout.MiniPlay, _layout.FullPlay, SharedProgress);

    internal Rect SharedNextRect => _layout.IsCompact
        ? _layout.FullNext
        : NowPlayingLayout.Lerp(_layout.MiniNext, _layout.FullNext, SharedProgress);

    private double SharedProgress => _fly ? _layout.Progress(_heightValue) : (_targetExpanded ? 1.0 : 0.0);

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    // ------------------------------------------------------------------ Public Imperative Methods

    private bool CurrentPlayingPeek => IsPlaying ?? (_hasLocalPlaying ? _playing.Peek() : DefaultIsPlaying);

    private bool CurrentExpandedPeek => IsExpanded ?? (_hasLocalExpanded ? _expanded.Peek() : DefaultIsExpanded);

    private int CurrentIndexPeek => Index ?? (_hasLocalIndex ? _index.Peek() : DefaultIndex);

    /// <summary>Opens the full player.</summary>
    public void Expand() => SetExpandedInternal(true);

    /// <summary>Folds the full player back into the mini bar.</summary>
    public void Collapse() => SetExpandedInternal(false);

    /// <summary>Toggles between mini bar and full player.</summary>
    public void ToggleExpanded() => SetExpandedInternal(!CurrentExpandedPeek);

    /// <summary>Starts playback.</summary>
    public void Play() => SetPlayingInternal(true);

    /// <summary>Pauses playback.</summary>
    public void Pause() => SetPlayingInternal(false);

    /// <summary>Toggles play/pause.</summary>
    public void TogglePlay() => SetPlayingInternal(!CurrentPlayingPeek);

    /// <summary>Advances to the next track (wrapping at the end of the queue).</summary>
    public void Next() => SkipInternal(NowPlayingSkipDirection.Forward, NowPlayingIndexChangeReason.Skip);

    /// <summary>
    /// Restarts the current track with a smooth playhead glide when more than <see cref="RestartThreshold"/>
    /// has played; otherwise moves to the previous track (wrapping at the start).
    /// </summary>
    public void Previous()
    {
        if (_currentTrack is null) return;
        if (DisplayedSeconds > RestartThreshold.TotalSeconds)
        {
            RestartInternal();
            return;
        }
        SkipInternal(NowPlayingSkipDirection.Backward, NowPlayingIndexChangeReason.Skip);
    }

    /// <summary>Seeks to <paramref name="position"/> (clamped) and raises seek callbacks.</summary>
    public void SeekTo(TimeSpan position) => CommitSeek(position.TotalSeconds, NowPlayingSeekReason.Method);

    /// <summary>Reports the host audio's current playback position (ignored while dragging the waveform).</summary>
    public void ReportCurrentTime(TimeSpan position)
    {
        if (_clock.Correct(position.TotalSeconds))
        {
            _restartOffset = 0.0;
            _restartVel = 0.0;
            _restartAnimating = false;
            SyncTimeDisplay(force: false);
            InvalidateDynamicSurfaces();
        }
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
        SyncLayoutFromBounds();
        ApplyAllAnimatedStyles();
        InvalidateAllSurfaces();
        if (NeedsAnimationFrame())
        {
            EnsureTimer();
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        var tracks = Tracks is { Count: > 0 } custom ? custom : NowPlayingSamples.CreateTracks();
        _resolvedTracks = tracks;
        _ = _labelsOverride is null ? NowPlayingLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        // Subscribe unconditionally to all uncontrolled states on frame 1 so updates always trigger reconciliation.
        int localIndex = _index.Value;
        bool localPlaying = _playing.Value;
        bool localExpanded = _expanded.Value;
        int rawIndex = Index ?? (_hasLocalIndex ? localIndex : DefaultIndex);
        int idx = WrapIndex(rawIndex, tracks.Count);
        var track = tracks[idx];
        bool playing = IsPlaying ?? (_hasLocalPlaying ? localPlaying : DefaultIsPlaying);
        bool expanded = IsExpanded ?? (_hasLocalExpanded ? localExpanded : DefaultIsExpanded);
        _ = _displaySec.Value;
        _ = _textSwapRev.Value;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        var tokens = ArcThemeManager.Tokens;
        var labels = EffectiveLabels;

        bool compact = ResolveCompact();
        double desiredWidth = ResolveShellWidth();
        if (!_initialized)
        {
            _initialized = true;
            _layout = NowPlayingLayout.Compute(desiredWidth, compact);
            _targetExpanded = expanded;
            _fly = false;
            _heightValue = expanded ? _layout.FullHeight : _layout.MiniHeight;
            _heightVel = 0.0;
            _heightAnimating = false;
            _playFullBlend = expanded ? 1.0 : 0.0;
            _playFullStart = _playFullBlend;
            _playFullTarget = _playFullBlend;
            _playFullElapsed = NowPlayingMotion.EnterSec;

            _mainPresence = PresenceChannel.Create(4, 100, !expanded);
            _levelsPresence = PresenceChannel.Create(0, 140, !expanded);
            _progressPresence = PresenceChannel.Create(0, 160, !expanded);
            _infoPresence = PresenceChannel.Create(12, 80, expanded);
            _wavePresence = PresenceChannel.Create(14, 120, expanded);
            _prevPresence = PresenceChannel.Create(10, 140, expanded);
            _collapsePresence = PresenceChannel.Create(0, 160, expanded);
            _nextPresence = PresenceChannel.Create(0, 140, expanded || !compact);

            _lastIndex = idx;
            LoadTrackInternal(track, NowPlayingSkipDirection.Forward, animate: false, motion);

            _lastPlaying = playing;
            _playIconVal = playing ? 0.0 : 1.0;
            _pauseIconVal = playing ? 1.0 : 0.0;
            _levelsModel.Sync(playing, motion, animate: false);
        }
        else
        {
            EnsureLayoutFor(desiredWidth, compact, motion);

            if (expanded != _targetExpanded)
            {
                BeginExpandTransition(expanded, motion);
            }

            if (idx != _lastIndex || !ReferenceEquals(track, _currentTrack))
            {
                var dir = _pendingDirection ?? (idx >= _lastIndex ? NowPlayingSkipDirection.Forward : NowPlayingSkipDirection.Backward);
                _pendingDirection = null;
                _pendingReason = null;
                _lastIndex = idx;
                LoadTrackInternal(track, dir, animate: IsMounted, motion);
            }

            if (playing != _lastPlaying)
            {
                _lastPlaying = playing;
                BeginPlayGlyphTransition(playing, IsMounted, motion);
            }

            _levelsModel.Sync(playing, motion, animate: IsMounted);
        }

        // Apply host-driven CurrentTime if changed
        if (CurrentTime.HasValue && CurrentTime != _lastAppliedCurrentTime)
        {
            _lastAppliedCurrentTime = CurrentTime;
            if (_clock.Correct(CurrentTime.Value.TotalSeconds))
            {
                _restartOffset = 0.0;
                _restartVel = 0.0;
                _restartAnimating = false;
            }
        }

        EnsurePeaks(track);

        if (NeedsAnimationFrame())
        {
            EnsureTimer();
        }
        else
        {
            StopTimer();
        }

        double shownSec = DisplayedSeconds;
        double durationSec = _clock.Duration;
        _shownSecond = NowPlayingFormat.Floor(shownSec);
        _shownDuration = durationSec;

        string elapsedStr = NowPlayingFormat.Elapsed(shownSec);
        string remainingStr = NowPlayingFormat.Remaining(shownSec, durationSec, labels.RemainingSign);
        string posValueText = NowPlayingFormat.ValueText(shownSec, durationSec, labels.PositionValue);

        double morphP = _layout.Progress(_heightValue);
        double shellRadius = NowPlayingLayout.RadiusAt(Math.Clamp(morphP, 0.0, 1.2));
        double clipRadius = NowPlayingLayout.ClipRadiusAt(Math.Clamp(morphP, 0.0, 1.2));

        // 1. Unified inner canvas: artwork (with interpolated rounded clip & skip transition), mini levels, mini progress line
        var shellSurface = new DrawingSurface(PaintShellSurface)
        {
            Ref = _shellSurfaceRef,
            AlwaysRepaint = true,
            ClipToBounds = false,
            OnContentBoxChanged = (box, _) => OnShellContentBoxChanged(box),
            Class = "block pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        shellSurface.Attributes["aria-hidden"] = "true";

        // 2. Artwork interactive hit overlay (pull-to-collapse when expanded; click to expand when collapsed)
        Rect artRect = SharedArtRect;
        var artHit = new Div
        {
            Ref = _artHitRef,
            Class = _targetExpanded ? "cursor-grab select-none" : "cursor-pointer select-none",
            Style = RectStyle(artRect) + "z-index:1;",
            OnPointerDown = OnArtworkPointerDown,
            OnPointerMove = OnArtworkPointerMove,
            OnPointerUp = OnArtworkPointerUp,
            OnPointerCancel = OnArtworkPointerCancel,
        };
        artHit.Attributes["data-slot"] = "arc-now-playing-artwork";
        if (!string.IsNullOrEmpty(track.ArtworkAlt))
        {
            artHit.Attributes["role"] = "img";
            artHit.Attributes["aria-label"] = track.ArtworkAlt;
        }
        else
        {
            artHit.Attributes["aria-hidden"] = "true";
        }

        // 3. Mini main expand button with dual stacked track-swap faces
        var miniFaceA = BuildTrackFace(
            _miniFaceARef, _faceATitle, _faceAArtist, isFull: false, _faceAChannel);
        var miniFaceB = BuildTrackFace(
            _miniFaceBRef, _faceBTitle, _faceBArtist, isFull: false, _faceBChannel);

        var mainBtn = new UIButton
        {
            Ref = _mainRef,
            AriaLabel = NowPlayingLabels.Format(labels.ExpandButton, track.Title, track.Artist),
            TabIndex = _mainPresence.Present ? 1 : -1,
            Class = "relative flex items-center bg-transparent text-left outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none overflow-hidden",
            Style = RectStyle(_layout.MiniMain) + PresenceStyle(_mainPresence) + "padding:0 2px;z-index:2;",
            OnClick = _ => SetExpandedInternal(true),
            Children = [miniFaceA, miniFaceB],
        };
        mainBtn.Attributes["type"] = "button";
        mainBtn.Attributes["aria-expanded"] = _targetExpanded ? "true" : "false";
        mainBtn.Attributes["data-slot"] = _targetExpanded ? "arc-now-playing-main" : "arc-now-playing-toggle";

        // 4. Full collapse button (34x34 dark-glass circle on top-right of full artwork)
        var collapseGlyph = new DrawingSurface(PaintCollapseGlyph)
        {
            Ref = _collapseGlyphRef,
            Width = 34f,
            Height = 34f,
            AlwaysRepaint = true,
            Class = "block pointer-events-none",
            Style = "width:34px;height:34px;",
        };
        string collapseBg = ArcSpecialParts.CssColor(_collapseHovered ? NowPlayingColors.CollapseHoverFill : NowPlayingColors.CollapseFill);
        var collapseBtn = new UIButton
        {
            Ref = _collapseRef,
            AriaLabel = labels.CollapseButton,
            TabIndex = _collapsePresence.Present ? 2 : -1,
            Class = "inline-flex items-center justify-center rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none",
            Style = RectStyle(_layout.Collapse) + PresenceStyle(_collapsePresence) +
                FormattableString.Invariant($"background-color:{collapseBg};z-index:3;"),
            OnPointerEnter = _ =>
            {
                _collapseHovered = true;
                ApplyCollapseButtonStyle();
            },
            OnPointerLeave = _ =>
            {
                _collapseHovered = false;
                _collapsePressed = false;
                ApplyCollapseButtonStyle();
            },
            OnPointerDown = _ =>
            {
                _collapsePressed = true;
                ApplyCollapseButtonStyle();
            },
            OnPointerUp = _ =>
            {
                _collapsePressed = false;
                ApplyCollapseButtonStyle();
            },
            OnClick = _ => SetExpandedInternal(false),
            Children = [collapseGlyph],
        };
        collapseBtn.Attributes["type"] = "button";
        collapseBtn.Attributes["aria-expanded"] = _targetExpanded ? "true" : "false";
        collapseBtn.Attributes["data-slot"] = _targetExpanded ? "arc-now-playing-toggle" : "arc-now-playing-collapse";

        // 5. Full track info block with dual stacked track-swap faces
        var fullFaceA = BuildTrackFace(
            _fullFaceARef, _faceATitle, _faceAArtist, isFull: true, _faceAChannel);
        var fullFaceB = BuildTrackFace(
            _fullFaceBRef, _faceBTitle, _faceBArtist, isFull: true, _faceBChannel);

        var infoBlock = new Div
        {
            Ref = _infoRef,
            Class = "overflow-hidden pointer-events-none select-none",
            Style = RectStyle(_layout.Info) + PresenceStyle(_infoPresence) + "z-index:2;",
            Children = [fullFaceA, fullFaceB],
        };
        infoBlock.Attributes["data-slot"] = "arc-now-playing-info";

        // 6. Full waveform scrubber + tabular elapsed/remaining timestamps
        var waveSurface = new DrawingSurface(PaintWaveform)
        {
            Ref = _waveSurfaceRef,
            Width = _layout.Wave.Width,
            Height = _layout.Wave.Height,
            ClipToBounds = false,
            AlwaysRepaint = true,
            TabIndex = _wavePresence.Present ? 3 : -1,
            AriaLabel = labels.Position,
            Class = "block w-full cursor-ew-resize select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"width:100%;height:{NowPlayingLayout.WaveHeight:0.##}px;"),
            OnPointerDown = OnWavePointerDown,
            OnPointerMove = OnWavePointerMove,
            OnPointerUp = OnWavePointerUp,
            OnPointerCancel = OnWavePointerCancel,
            OnKeyDown = OnWaveKeyDown,
        };
        waveSurface.Attributes["role"] = "slider";
        waveSurface.Attributes["aria-valuemin"] = "0";
        waveSurface.Attributes["aria-valuemax"] = NowPlayingFormat.Floor(durationSec).ToString(CultureInfo.InvariantCulture);
        waveSurface.Attributes["aria-valuenow"] = NowPlayingFormat.Floor(shownSec).ToString(CultureInfo.InvariantCulture);
        waveSurface.Attributes["aria-valuetext"] = posValueText;
        waveSurface.Attributes["data-slot"] = "arc-now-playing-waveform";

        var elapsedNode = new UIText(elapsedStr)
        {
            Class = "text-muted select-none",
            Style = FormattableString.Invariant($"font-size:12px;line-height:{NowPlayingLayout.TimesHeight:0.#}px;font-variant-numeric:tabular-nums;"),
        };
        elapsedNode.Attributes["data-slot"] = "arc-now-playing-elapsed";
        elapsedNode.Attributes["aria-hidden"] = "true";

        var remainingNode = new UIText(remainingStr)
        {
            Class = "text-muted select-none",
            Style = FormattableString.Invariant($"font-size:12px;line-height:{NowPlayingLayout.TimesHeight:0.#}px;font-variant-numeric:tabular-nums;text-align:right;"),
        };
        remainingNode.Attributes["data-slot"] = "arc-now-playing-remaining";
        remainingNode.Attributes["aria-hidden"] = "true";

        var timeRow = new Div
        {
            Class = "flex items-center justify-between w-full",
            Style = FormattableString.Invariant($"margin-top:{NowPlayingLayout.TimesGap:0.##}px;height:{NowPlayingLayout.TimesHeight:0.#}px;"),
            Children = [elapsedNode, remainingNode],
        };

        var waveAreaRect = new Rect(
            _layout.Wave.X,
            _layout.Wave.Y,
            _layout.Wave.Width,
            _layout.Times.Bottom - _layout.Wave.Y);
        var waveArea = new Div
        {
            Ref = _waveAreaRef,
            Class = "flex flex-col",
            Style = RectStyle(waveAreaRect) + PresenceStyle(_wavePresence) + "z-index:2;",
            Children = [waveSurface, timeRow],
        };

        // 7. Full previous button (44x44 circle)
        var prevGlyph = new DrawingSurface(PaintPrevGlyph)
        {
            Ref = _prevGlyphRef,
            Width = 44f,
            Height = 44f,
            AlwaysRepaint = true,
            Class = "block pointer-events-none",
            Style = "width:100%;height:100%;",
        };
        var prevBtn = new UIButton
        {
            Ref = _prevRef,
            AriaLabel = labels.PreviousButton,
            TabIndex = _prevPresence.Present ? 4 : -1,
            Class = "inline-flex items-center justify-center rounded-pill bg-transparent hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none",
            Style = RectStyle(_layout.Previous) + PresenceStyle(_prevPresence) + "z-index:2;",
            OnClick = _ => Previous(),
            Children = [prevGlyph],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["data-slot"] = "arc-now-playing-prev";

        // 8. Shared play button (flies between MiniPlay 40x40 and FullPlay 52x52)
        Rect playRect = SharedPlayRect;
        var playGlyph = new DrawingSurface(PaintPlayGlyph)
        {
            Ref = _playGlyphRef,
            Width = playRect.Width,
            Height = playRect.Height,
            AlwaysRepaint = true,
            ClipToBounds = false,
            Class = "block pointer-events-none",
            Style = "width:100%;height:100%;",
        };
        string playBg = ArcSpecialParts.CssColor(ResolvePlayBackground(tokens));
        var playBtn = new UIButton
        {
            Ref = _playRef,
            AriaLabel = NowPlayingLabels.Format(playing ? labels.PauseButton : labels.PlayButton, track.Title),
            TabIndex = 5,
            Class = "inline-flex items-center justify-center rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none",
            Style = RectStyle(playRect) + FormattableString.Invariant($"background-color:{playBg};z-index:3;"),
            OnPointerDown = _ =>
            {
                _playPressed = true;
                ApplyPlayButtonStyle();
            },
            OnPointerUp = _ =>
            {
                _playPressed = false;
                ApplyPlayButtonStyle();
            },
            OnPointerLeave = _ =>
            {
                if (_playPressed)
                {
                    _playPressed = false;
                    ApplyPlayButtonStyle();
                }
            },
            OnClick = _ => TogglePlay(),
            Children = [playGlyph],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-now-playing-play";
        playBtn.Attributes["data-playing"] = playing ? "true" : "false";

        // 9. Shared next button (flies between MiniNext 40x40 and FullNext 44x44)
        Rect nextRect = SharedNextRect;
        var nextGlyph = new DrawingSurface(PaintNextGlyph)
        {
            Ref = _nextGlyphRef,
            Width = nextRect.Width,
            Height = nextRect.Height,
            AlwaysRepaint = true,
            Class = "block pointer-events-none",
            Style = "width:100%;height:100%;",
        };
        var nextBtn = new UIButton
        {
            Ref = _nextRef,
            AriaLabel = labels.NextButton,
            TabIndex = _nextPresence.Present ? 6 : -1,
            Class = "inline-flex items-center justify-center rounded-pill bg-transparent hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none",
            Style = RectStyle(nextRect) + PresenceStyle(_nextPresence) + "z-index:3;",
            OnClick = _ => Next(),
            Children = [nextGlyph],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["data-slot"] = "arc-now-playing-next";

        // 10. Clipped inner container (shellRadius - 1) inside floating outer shell
        var clipHost = new Div
        {
            Ref = _clipRef,
            Class = "overflow-hidden",
            Style = FormattableString.Invariant($"position:absolute;inset:0;border-radius:{clipRadius:0.##}px;"),
            Children =
            [
                shellSurface,
                artHit,
                mainBtn,
                collapseBtn,
                infoBlock,
                waveArea,
                prevBtn,
                playBtn,
                nextBtn,
            ],
        };

        string widthCss = Width.HasValue
            ? FormattableString.Invariant($"width:{NowPlayingLayout.ShellWidthFor(Width.Value):0.##}px;max-width:100%;")
            : FormattableString.Invariant($"width:{NowPlayingLayout.MaxShellWidth:0.##}px;max-width:100%;");

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = Label,
            OnKeyDown = OnRootKeyDown,
            // The pull offset is applied by ApplyPullStyle only: releasing a pull rebuilds, and an offset baked here would outlive it.
            Style = FormattableString.Invariant(
                $"position:relative;{widthCss}height:{_heightValue:0.##}px;border-radius:{shellRadius:0.##}px;box-shadow:{tokens.ShadowFloating};"),
            Children = [clipHost],
        };
        root.Attributes["data-expanded"] = _targetExpanded ? "true" : "false";
        root.Attributes["data-playing"] = playing ? "true" : "false";
        root.Attributes["data-compact"] = _layout.IsCompact ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-now-playing",
            "box-border border border-border bg-surface-raised text-foreground select-none",
            Class,
            Rest);
    }

    private static Node BuildTrackFace(
        Ref<Element> faceRef,
        string title,
        string artist,
        bool isFull,
        in TextFaceChannel ch)
    {
        double o = Math.Clamp(ch.Value, 0.0, 1.0);
        string vis = o <= 0.001 ? "visibility:hidden;" : string.Empty;
        string transform = string.Empty;
        string filter = string.Empty;
        if (ch.Travel && ch.Animating)
        {
            double dy = ch.Entering ? 6.0 * (1.0 - o) : -6.0 * (1.0 - o);
            transform = FormattableString.Invariant($"transform:translateY({dy:0.##}px);");
            if (ch.Entering && o < 0.999)
            {
                double blur = 2.0 * (1.0 - o);
                if (blur > 0.05)
                {
                    filter = FormattableString.Invariant($"filter:blur({blur:0.##}px);");
                }
            }
        }

        var titleNode = new UIText(title)
        {
            Class = "truncate font-medium text-foreground w-full",
            Style = isFull
                ? "font-size:18px;line-height:23.1px;letter-spacing:-0.18px;"
                : "font-size:14px;line-height:19.6px;letter-spacing:-0.16px;",
        };
        var artistNode = new UIText(artist)
        {
            Class = "truncate text-secondary w-full",
            Style = isFull
                ? "font-size:14px;line-height:22.9px;"
                : "font-size:12px;line-height:16.8px;",
        };

        return new Div
        {
            Ref = faceRef,
            Class = "flex flex-col justify-center min-w-0 w-full pointer-events-none",
            Style = FormattableString.Invariant($"position:absolute;inset:0;opacity:{o:0.###};{vis}{transform}{filter}"),
            Children = [titleNode, artistNode],
        };
    }

    // ------------------------------------------------------------------ Painting

    private void PaintShellSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        double morphP = _layout.Progress(_heightValue);

        // 1. Artwork at SharedRect(art) with interpolated corner radius (12 -> 20)
        Rect artRect = SharedArtRect;
        float artRadius = (float)NowPlayingLayout.ArtRadiusAt(Math.Clamp(morphP, 0.0, 1.2));
        NowPlayingArtworkRenderer.DrawCoverTransition(
            dc,
            artRect,
            artRadius,
            tokens.SurfaceMuted,
            _currentTrack,
            _outgoingTrack,
            _artSlide,
            _artFade,
            _artSign,
            _artTravel);

        // 2. Mini 3-bar level indicator (fades out on expand, staggers in on collapse)
        double lvlOpacity = Math.Clamp(_levelsPresence.Value, 0.0, 1.0);
        if (lvlOpacity > 0.002)
        {
            Color lvlColor = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * (float)lvlOpacity);
            _levelsModel.Draw(dc, _layout.MiniLevels, lvlColor);
        }

        // 3. Mini 2px progress line at y=62..64 (clipped at rest, revealed during morph)
        double progOpacity = Math.Clamp(_progressPresence.Value, 0.0, 1.0);
        double frac = _clock.Duration > 0.0 ? Math.Clamp(DisplayedSeconds / _clock.Duration, 0.0, 1.0) : 0.0;
        if (progOpacity > 0.002 && frac > 0.0005 && _layout.MiniProgress.Width > 0.5f)
        {
            Rect pRect = _layout.MiniProgress;
            float w = pRect.Width * (float)frac;
            float r = pRect.Height * 0.5f;
            Color col = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * (float)progOpacity);
            dc.FillRoundRect(new RoundRect(new Rect(pRect.Left, pRect.Top, w, pRect.Height), r), col);
        }
    }

    private void PaintWaveform(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        int n = _peaks.Length;
        if (n <= 0 || rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        Color playedInk = tokens.Foreground;
        Color unplayedInk = NowPlayingColors.WaveUnplayed(tokens);
        double frac = _clock.Duration > 0.0 ? Math.Clamp(DisplayedSeconds / _clock.Duration, 0.0, 1.0) : 0.0;

        float barW = MathF.Max(1f, (float)((rect.Width - (n - 1) * WaveBarGap) / n));
        float radius = MathF.Min((float)WaveBarRadius, barW * 0.5f);
        float stretch = (float)_waveStretch;
        float midY = rect.Top + rect.Height * 0.5f;

        // Unplayed pass (16% Foreground)
        DrawWaveBars(dc, rect.Left, rect.Height, midY, barW, radius, stretch, unplayedInk);

        // Played pass (solid Foreground), clipped continuously at playhead (may split a bar)
        if (frac > 0.0001)
        {
            dc.Save();
            dc.ClipRect(new Rect(rect.Left, rect.Top - rect.Height, rect.Width * (float)frac, rect.Height * 3f));
            DrawWaveBars(dc, rect.Left, rect.Height, midY, barW, radius, stretch, playedInk);
            dc.Restore();
        }
    }

    private void DrawWaveBars(
        DrawingContext dc,
        float left,
        float height,
        float midY,
        float barW,
        float radius,
        float stretch,
        Color color)
    {
        float step = barW + (float)WaveBarGap;
        for (int i = 0; i < _peaks.Length; i++)
        {
            float barH = MathF.Max((float)WaveBarMinHeight, (float)_peaks[i] * height) * stretch;
            float x = left + i * step;
            float y = midY - barH * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, barH), radius), color);
        }
    }

    private void PaintPlayGlyph(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        Color ink = Oklch.MixOklab(tokens.Foreground, tokens.Background, Math.Clamp(_playFullBlend, 0.0, 1.0));
        float size = (float)(18.0 + 6.0 * Math.Clamp(SharedProgress, 0.0, 1.0));

        DrawMorphGlyphLayer(ctx.DrawingContext, ctx.ContentBox, NowPlayingGlyphs.Play, size, ink, opticalShift: 0.06f, _playIconVal);
        DrawMorphGlyphLayer(ctx.DrawingContext, ctx.ContentBox, NowPlayingGlyphs.Pause, size, ink, opticalShift: 0f, _pauseIconVal);
    }

    private void DrawMorphGlyphLayer(
        DrawingContext dc,
        Rect box,
        AwAUI.Svg.SvgDocument doc,
        float glyphSize,
        Color ink,
        float opticalShift,
        double value)
    {
        double o = Math.Clamp(value, 0.0, 1.0);
        if (o <= 0.001)
        {
            return;
        }
        bool morphing = _playGlyphTravel && o < 0.999;
        float scale = morphing ? (float)(0.6 + 0.4 * value) : 1f;
        float blur = morphing ? (float)(2.0 * (1.0 - o)) : 0f;
        NowPlayingGlyphs.DrawGlyph(dc, box, doc, glyphSize, ink, opticalShift, scale, (float)o, blur);
    }

    private void PaintNextGlyph(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float size = (float)(18.0 + 2.0 * Math.Clamp(SharedProgress, 0.0, 1.0));
        NowPlayingGlyphs.DrawGlyph(ctx.DrawingContext, ctx.ContentBox, NowPlayingGlyphs.SkipForward, size, tokens.Foreground);
    }

    private void PaintPrevGlyph(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        NowPlayingGlyphs.DrawGlyph(ctx.DrawingContext, ctx.ContentBox, NowPlayingGlyphs.SkipBack, 20f, tokens.Foreground);
    }

    private void PaintCollapseGlyph(DrawingSurfacePaintContext ctx)
    {
        NowPlayingGlyphs.DrawGlyph(ctx.DrawingContext, ctx.ContentBox, NowPlayingGlyphs.ChevronDown, 18f, NowPlayingColors.CollapseGlyph);
    }

    // ------------------------------------------------------------------ State Transitions

    private void SetExpandedInternal(bool next)
    {
        bool current = CurrentExpandedPeek;
        if (current == next && _targetExpanded == next)
        {
            return;
        }
        if (IsExpanded is null)
        {
            _hasLocalExpanded = true;
            _expanded.Value = next;
        }
        if (next != _targetExpanded)
        {
            BeginExpandTransition(next, EffectiveMotionLevel);
        }
        OnExpandedChanged?.Invoke(next);
        OnExpandedChangedDetail?.Invoke(new NowPlayingExpandedChangedEventArgs(next));
    }

    private void BeginExpandTransition(bool expanded, ArcMotionLevel motion)
    {
        _targetExpanded = expanded;
        bool animate = IsMounted && motion != ArcMotionLevel.Off;
        _fly = animate && motion == ArcMotionLevel.Full;

        if (expanded)
        {
            _mainPresence.Hide(animate, motion);
            _levelsPresence.Hide(animate, motion);
            _progressPresence.Hide(animate, motion);
            _infoPresence.Show(animate, motion);
            _wavePresence.Show(animate, motion);
            _prevPresence.Show(animate, motion);
            _collapsePresence.Show(animate, motion);
        }
        else
        {
            _collapsePresence.Hide(animate, motion);
            _infoPresence.Hide(animate, motion);
            _wavePresence.Hide(animate, motion);
            _prevPresence.Hide(animate, motion);
            _mainPresence.Show(animate, motion);
            _levelsPresence.Show(animate, motion);
            _progressPresence.Show(animate, motion);
            if (Math.Abs(_pullOffset) > 0.01 && !_pullAnimating)
            {
                _pullSpring = NowPlayingMotion.Smooth;
                _pullAnimating = true;
            }
        }
        SyncCompactNext(animate, motion);

        double targetH = expanded ? _layout.FullHeight : _layout.MiniHeight;
        if (!animate)
        {
            _heightValue = targetH;
            _heightVel = 0.0;
            _heightAnimating = false;
            _heightIsTween = false;
            _playFullBlend = expanded ? 1.0 : 0.0;
            _playFullTarget = _playFullBlend;
            _playFullElapsed = NowPlayingMotion.EnterSec;
        }
        else if (motion == ArcMotionLevel.Full)
        {
            _heightIsTween = false;
            _heightAnimating = true;
            _playFullStart = _playFullBlend;
            _playFullTarget = expanded ? 1.0 : 0.0;
            _playFullElapsed = 0.0;
        }
        else
        {
            // Reduced motion: 160ms EaseOut height tween; shared parts jump to final places immediately.
            _heightIsTween = true;
            _heightTweenStart = _heightValue;
            _heightTweenTarget = targetH;
            _heightTweenElapsed = 0.0;
            _heightVel = 0.0;
            _heightAnimating = true;
            _playFullBlend = expanded ? 1.0 : 0.0;
            _playFullTarget = _playFullBlend;
            _playFullElapsed = NowPlayingMotion.EnterSec;
        }

        ApplyAllAnimatedStyles();
        InvalidateAllSurfaces();
        if (NeedsAnimationFrame())
        {
            EnsureTimer();
        }
    }

    private void SyncCompactNext(bool animate, ArcMotionLevel motion)
    {
        if (_layout.IsCompact && !_targetExpanded)
        {
            if (_nextPresence.Present)
            {
                _nextPresence.Hide(animate, motion);
            }
        }
        else if (!_nextPresence.Present)
        {
            _nextPresence.Show(animate && _layout.IsCompact, motion);
        }
    }

    private void SetPlayingInternal(bool next)
    {
        bool current = CurrentPlayingPeek;
        if (current == next)
        {
            return;
        }
        if (IsPlaying is null)
        {
            _hasLocalPlaying = true;
            _playing.Value = next;
        }
        else
        {
            _lastPlaying = next;
            var motion = EffectiveMotionLevel;
            BeginPlayGlyphTransition(next, IsMounted, motion);
            _levelsModel.Sync(next, motion, animate: IsMounted);
            if (NeedsAnimationFrame()) EnsureTimer();
        }
        OnPlayingChanged?.Invoke(next);
        OnPlayingChangedDetail?.Invoke(new NowPlayingPlayingChangedEventArgs(next));
    }

    private void BeginPlayGlyphTransition(bool playing, bool animate, ArcMotionLevel motion)
    {
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _playIconVal = playing ? 0.0 : 1.0;
            _pauseIconVal = playing ? 1.0 : 0.0;
            _playIconVel = 0.0;
            _pauseIconVel = 0.0;
            _playIconAnimating = false;
            _pauseIconAnimating = false;
            (_playGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }

        bool full = motion == ArcMotionLevel.Full;
        _playGlyphTravel = full;

        if (playing)
        {
            // Play leaving (120ms ease-out), Pause entering (Firm spring in full, 240ms ease-out in reduced)
            _playIconSpring = false;
            _playIconStart = _playIconVal;
            _playIconElapsed = 0.0;
            _playIconAnimating = true;

            _pauseIconSpring = full;
            _pauseIconStart = _pauseIconVal;
            _pauseIconElapsed = 0.0;
            _pauseIconAnimating = true;
        }
        else
        {
            // Pause leaving (120ms ease-out), Play entering (Firm spring in full, 240ms ease-out in reduced)
            _pauseIconSpring = false;
            _pauseIconStart = _pauseIconVal;
            _pauseIconElapsed = 0.0;
            _pauseIconAnimating = true;

            _playIconSpring = full;
            _playIconStart = _playIconVal;
            _playIconElapsed = 0.0;
            _playIconAnimating = true;
        }

        EnsureTimer();
    }

    private void SkipInternal(NowPlayingSkipDirection direction, NowPlayingIndexChangeReason reason)
    {
        var tracks = _resolvedTracks;
        int count = tracks.Count;
        if (count == 0) return;

        int oldIdx = WrapIndex(CurrentIndexPeek, count);
        int nextIdx = direction == NowPlayingSkipDirection.Forward
            ? (oldIdx + 1) % count
            : (oldIdx - 1 + count) % count;

        _pendingDirection = direction;
        _pendingReason = reason;

        if (nextIdx == oldIdx)
        {
            // Single-track queue restarts with the same slide animation
            LoadTrackInternal(tracks[nextIdx], direction, animate: IsMounted, EffectiveMotionLevel);
            _textSwapRev.Update(v => v + 1);
        }
        else if (Index is null)
        {
            _hasLocalIndex = true;
            _index.Value = nextIdx;
        }
        else
        {
            _lastIndex = nextIdx;
            LoadTrackInternal(tracks[nextIdx], direction, animate: IsMounted, EffectiveMotionLevel);
        }

        OnIndexChanged?.Invoke(nextIdx);
        OnIndexChangedDetail?.Invoke(new NowPlayingIndexChangedEventArgs(oldIdx, nextIdx, direction, reason));
    }

    private void RestartInternal()
    {
        double from = DisplayedSeconds;
        _clock.Seek(0.0);
        var motion = EffectiveMotionLevel;
        if (IsMounted && motion != ArcMotionLevel.Off && from > 0.01)
        {
            _restartOffset = from;
            _restartVel = 0.0;
            _restartAnimating = true;
            EnsureTimer();
        }
        else
        {
            _restartOffset = 0.0;
            _restartVel = 0.0;
            _restartAnimating = false;
        }
        SyncTimeDisplay(force: true);
        InvalidateDynamicSurfaces();
        OnSeek?.Invoke(TimeSpan.Zero);
        OnSeekRequested?.Invoke(new NowPlayingSeekEventArgs(TimeSpan.Zero, NowPlayingSeekReason.Restart));
    }

    private void LoadTrackInternal(NowPlayingTrack track, NowPlayingSkipDirection direction, bool animate, ArcMotionLevel motion)
    {
        var prevTrack = _currentTrack;
        _currentTrack = track;
        _restartOffset = 0.0;
        _restartVel = 0.0;
        _restartAnimating = false;
        _clock.IsFrozen = false;
        _clock.Load(track.Duration.TotalSeconds);
        EnsurePeaks(track);

        bool doAnim = animate && prevTrack is not null && motion != ArcMotionLevel.Off;
        if (doAnim)
        {
            _outgoingTrack = prevTrack;
            _artSign = direction == NowPlayingSkipDirection.Forward ? 1.0 : -1.0;
            _artTravel = motion == ArcMotionLevel.Full;
            _artFade = 0.0;
            _artFadeElapsed = 0.0;
            if (_artTravel)
            {
                _artSlide = 0.0;
                _artSlideVel = 0.0;
                _artSlideAnimating = true;
            }
            else
            {
                _artSlide = 1.0;
                _artSlideVel = 0.0;
                _artSlideAnimating = false;
            }

            // Flip dual text faces
            if (_activeFace == 0)
            {
                _activeFace = 1;
                _faceBTitle = track.Title;
                _faceBArtist = track.Artist;
                _faceAChannel.AnimateTo(entering: false, animate: true, motion);
                _faceBChannel.AnimateTo(entering: true, animate: true, motion);
            }
            else
            {
                _activeFace = 0;
                _faceATitle = track.Title;
                _faceAArtist = track.Artist;
                _faceBChannel.AnimateTo(entering: false, animate: true, motion);
                _faceAChannel.AnimateTo(entering: true, animate: true, motion);
            }
            EnsureTimer();
        }
        else
        {
            _outgoingTrack = null;
            _artSlide = 1.0;
            _artSlideVel = 0.0;
            _artSlideAnimating = false;
            _artFade = 1.0;
            _artFadeElapsed = NowPlayingMotion.FadeSec;
            _activeFace = 0;
            _faceATitle = track.Title;
            _faceAArtist = track.Artist;
            _faceBTitle = string.Empty;
            _faceBArtist = string.Empty;
            _faceAChannel = TextFaceChannel.Create(true);
            _faceBChannel = TextFaceChannel.Create(false);
        }

        _shownSecond = 0;
        _shownDuration = _clock.Duration;
        if (_displaySec.Peek() != 0)
        {
            _displaySec.Value = 0;
        }
        InvalidateDynamicSurfaces();
    }

    private void CommitSeek(double seconds, NowPlayingSeekReason reason)
    {
        if (_currentTrack is null) return;
        _restartOffset = 0.0;
        _restartVel = 0.0;
        _restartAnimating = false;
        double target = double.IsFinite(seconds) ? Math.Clamp(seconds, 0.0, _clock.Duration) : 0.0;
        bool frozen = _clock.IsFrozen;
        _clock.IsFrozen = false;
        _clock.Seek(target);
        _clock.IsFrozen = frozen;
        SyncTimeDisplay(force: true);
        InvalidateDynamicSurfaces();
        var ts = TimeSpan.FromSeconds(target);
        OnSeek?.Invoke(ts);
        OnSeekRequested?.Invoke(new NowPlayingSeekEventArgs(ts, reason));
    }

    private void SyncTimeDisplay(bool force)
    {
        int sec = NowPlayingFormat.Floor(DisplayedSeconds);
        if (force || sec != _shownSecond || _clock.Duration != _shownDuration)
        {
            _shownSecond = sec;
            _shownDuration = _clock.Duration;
            if (_displaySec.Peek() != sec)
            {
                _displaySec.Value = sec;
            }
        }
    }

    // ------------------------------------------------------------------ Unified Frame Loop (Zero Per-Frame DOM Rebuilds)

    private bool NeedsAnimationFrame()
    {
        bool playing = CurrentPlayingPeek;
        return (playing && _currentTrack is not null && _clock.Duration > 0.0)
            || _levelsModel.NeedsFrame
            || _heightAnimating
            || _mainPresence.Animating
            || _levelsPresence.Animating
            || _progressPresence.Animating
            || _infoPresence.Animating
            || _wavePresence.Animating
            || _prevPresence.Animating
            || _collapsePresence.Animating
            || _nextPresence.Animating
            || _artSlideAnimating
            || _artFadeElapsed < NowPlayingMotion.FadeSec
            || _faceAChannel.Animating
            || _faceBChannel.Animating
            || _playIconAnimating
            || _pauseIconAnimating
            || _playFullElapsed < NowPlayingMotion.EnterSec
            || _waveStretchAnimating
            || _restartAnimating
            || _pullAnimating;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted) return;

        double dt = s_frameInterval.TotalSeconds;
        bool playing = CurrentPlayingPeek;
        bool shellDirty = false;
        bool waveDirty = false;
        bool playGlyphDirty = false;
        bool stylesDirty = false;

        // 1. Playback clock
        if (playing && _currentTrack is not null && _clock.Duration > 0.0)
        {
            if (_clock.Advance(dt))
            {
                SyncTimeDisplay(force: true);
                SkipInternal(NowPlayingSkipDirection.Forward, NowPlayingIndexChangeReason.Ended);
                shellDirty = true;
                waveDirty = true;
            }
            else if (!_clock.IsFrozen)
            {
                SyncTimeDisplay(force: false);
                shellDirty = true;
                waveDirty = true;
            }
        }

        // 2. Restart smooth-spring glide
        if (_restartAnimating)
        {
            var spec = NowPlayingMotion.Smooth;
            _restartAnimating = StepSpringValue(ref _restartOffset, ref _restartVel, 0.0, dt, in spec, 0.01, 0.05);
            SyncTimeDisplay(force: false);
            shellDirty = true;
            waveDirty = true;
        }

        // 3. Levels bars
        if (_levelsModel.Step(dt))
        {
            shellDirty = true;
        }
        else if (playing)
        {
            shellDirty = true;
        }

        // 4. Shell morph height
        if (_heightAnimating)
        {
            if (_heightIsTween)
            {
                _heightTweenElapsed = Math.Min(NowPlayingMotion.ReducedShellSec, _heightTweenElapsed + dt);
                double t = _heightTweenElapsed / NowPlayingMotion.ReducedShellSec;
                _heightValue = _heightTweenStart + (_heightTweenTarget - _heightTweenStart) * NowPlayingMotion.EaseOut(t);
                if (t >= 1.0)
                {
                    _heightValue = _heightTweenTarget;
                    _heightAnimating = false;
                }
            }
            else
            {
                double targetH = _targetExpanded ? _layout.FullHeight : _layout.MiniHeight;
                var spec = _targetExpanded ? NowPlayingMotion.Expand : NowPlayingMotion.Collapse;
                _heightAnimating = StepSpringValue(ref _heightValue, ref _heightVel, targetH, dt, in spec, 0.05, 0.15);
            }
            stylesDirty = true;
            shellDirty = true;
            playGlyphDirty = true;
        }

        // 5. Presence channels
        if (_mainPresence.Step(dt)
            | _levelsPresence.Step(dt)
            | _progressPresence.Step(dt)
            | _infoPresence.Step(dt)
            | _wavePresence.Step(dt)
            | _prevPresence.Step(dt)
            | _collapsePresence.Step(dt)
            | _nextPresence.Step(dt))
        {
            stylesDirty = true;
            shellDirty = true;
        }

        // 6. Artwork track-skip slide & crossfade
        if (_artSlideAnimating)
        {
            var spec = NowPlayingMotion.Smooth;
            _artSlideAnimating = StepSpringValue(ref _artSlide, ref _artSlideVel, 1.0, dt, in spec, 0.001, 0.005);
            shellDirty = true;
        }
        if (_artFadeElapsed < NowPlayingMotion.FadeSec)
        {
            _artFadeElapsed = Math.Min(NowPlayingMotion.FadeSec, _artFadeElapsed + dt);
            _artFade = NowPlayingMotion.EaseOut(_artFadeElapsed / NowPlayingMotion.FadeSec);
            if (_artFadeElapsed >= NowPlayingMotion.FadeSec && !_artSlideAnimating)
            {
                _outgoingTrack = null;
            }
            shellDirty = true;
        }

        // 7. Track text dual faces
        if (_faceAChannel.Step(dt) | _faceBChannel.Step(dt))
        {
            ApplyTextFaceStyles();
        }

        // 8. Play/Pause morphing glyph
        if (_playIconAnimating)
        {
            _playIconAnimating = StepGlyphChannel(
                ref _playIconVal, ref _playIconVel, _playIconStart, ref _playIconElapsed,
                _playIconSpring, target: _lastPlaying ? 0.0 : 1.0, dt);
            playGlyphDirty = true;
        }
        if (_pauseIconAnimating)
        {
            _pauseIconAnimating = StepGlyphChannel(
                ref _pauseIconVal, ref _pauseIconVel, _pauseIconStart, ref _pauseIconElapsed,
                _pauseIconSpring, target: _lastPlaying ? 1.0 : 0.0, dt);
            playGlyphDirty = true;
        }

        // 9. Play button fill/ink crossfade (240ms Standard curve)
        if (_playFullElapsed < NowPlayingMotion.EnterSec)
        {
            _playFullElapsed = Math.Min(NowPlayingMotion.EnterSec, _playFullElapsed + dt);
            double k = NowPlayingMotion.StandardEase(_playFullElapsed / NowPlayingMotion.EnterSec);
            _playFullBlend = _playFullStart + (_playFullTarget - _playFullStart) * k;
            ApplyPlayButtonStyle();
            playGlyphDirty = true;
        }

        // 10. Waveform scrub vertical stretch spring (Firm k=400, c=40)
        if (_waveStretchAnimating)
        {
            var spec = NowPlayingMotion.Firm;
            _waveStretchAnimating = StepSpringValue(ref _waveStretch, ref _waveStretchVel, _waveStretchTarget, dt, in spec, 0.0008, 0.004);
            waveDirty = true;
        }

        // 11. Pull-to-collapse return spring
        if (_pullAnimating)
        {
            _pullAnimating = StepSpringValue(ref _pullOffset, ref _pullVel, 0.0, dt, in _pullSpring, 0.05, 0.2);
            ApplyPullStyle();
        }

        if (stylesDirty)
        {
            ApplyAllAnimatedStyles();
            (_nextGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (shellDirty)
        {
            (_shellSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (waveDirty)
        {
            (_waveSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (playGlyphDirty)
        {
            (_playGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (NeedsAnimationFrame())
        {
            EnsureTimer();
        }
    }

    private static bool StepGlyphChannel(
        ref double value,
        ref double velocity,
        double start,
        ref double elapsed,
        bool useSpring,
        double target,
        double dt)
    {
        if (useSpring)
        {
            var spec = NowPlayingMotion.Firm;
            return StepSpringValue(ref value, ref velocity, target, dt, in spec, 0.001, 0.005);
        }
        double duration = target > 0.5 ? NowPlayingMotion.FadeSec : NowPlayingMotion.GlyphOutSec;
        elapsed = Math.Min(duration, elapsed + dt);
        double t = duration > 0.0 ? elapsed / duration : 1.0;
        value = start + (target - start) * NowPlayingMotion.EaseOut(t);
        velocity = 0.0;
        return t < 1.0;
    }

    private static bool StepSpringValue(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        in SpringSpec spec,
        double restDelta,
        double restSpeed)
    {
        double dx = value - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(velocity) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < restDelta && Math.Abs(nextV) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Imperative Style Application

    private void ApplyAllAnimatedStyles()
    {
        double p = Math.Clamp(_layout.Progress(_heightValue), 0.0, 1.2);
        double shellR = NowPlayingLayout.RadiusAt(p);
        double clipR = NowPlayingLayout.ClipRadiusAt(p);

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("height", FormattableString.Invariant($"{_heightValue:0.##}px"));
            rootEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{shellR:0.##}px"));
            ApplyPullStyle();
        }
        if (_clipRef.Current is { } clipEl)
        {
            clipEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{clipR:0.##}px"));
        }

        ApplyRect(_artHitRef.Current, SharedArtRect);
        ApplyRect(_mainRef.Current, _layout.MiniMain);
        ApplyPresence(_mainRef.Current, in _mainPresence);

        ApplyRect(_collapseRef.Current, _layout.Collapse);
        ApplyPresence(_collapseRef.Current, in _collapsePresence);
        ApplyCollapseButtonStyle();

        ApplyRect(_infoRef.Current, _layout.Info);
        ApplyPresence(_infoRef.Current, in _infoPresence, interactive: false);

        var waveAreaRect = new Rect(_layout.Wave.X, _layout.Wave.Y, _layout.Wave.Width, _layout.Times.Bottom - _layout.Wave.Y);
        ApplyRect(_waveAreaRef.Current, waveAreaRect);
        ApplyPresence(_waveAreaRef.Current, in _wavePresence);

        ApplyRect(_prevRef.Current, _layout.Previous);
        ApplyPresence(_prevRef.Current, in _prevPresence);

        ApplyRect(_playRef.Current, SharedPlayRect);
        ApplyPlayButtonStyle();

        ApplyRect(_nextRef.Current, SharedNextRect);
        ApplyPresence(_nextRef.Current, in _nextPresence);
        // Leaving the compact layout shows this button without a rebuild, so its tab stop has to follow here.
        _nextRef.Current?.SetAttributeOverride("tabindex", _nextPresence.Present ? "6" : "-1");

        ApplyTextFaceStyles();
    }

    private void ApplyPullStyle()
    {
        _rootRef.Current?.SetStyleOverride(
            "transform",
            Math.Abs(_pullOffset) > 0.01
                ? FormattableString.Invariant($"translateY({_pullOffset:0.##}px)")
                : null);
    }

    private void ApplyPlayButtonStyle()
    {
        if (_playRef.Current is not { } playEl) return;
        var tokens = ArcThemeManager.PeekTokens();
        playEl.SetStyleOverride("background-color", ArcSpecialParts.CssColor(ResolvePlayBackground(tokens)));
    }

    private Color ResolvePlayBackground(ArcDesignTokens tokens)
    {
        if (_playPressed && _targetExpanded)
        {
            return NowPlayingColors.PlayPressed(tokens);
        }
        return Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, Math.Clamp(_playFullBlend, 0.0, 1.0));
    }

    private void ApplyCollapseButtonStyle()
    {
        if (_collapseRef.Current is not { } el) return;
        Color bg = _collapseHovered ? NowPlayingColors.CollapseHoverFill : NowPlayingColors.CollapseFill;
        el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(bg));
        if (!_collapsePresence.Animating)
        {
            el.SetStyleOverride("transform", _collapsePressed ? "scale(0.94)" : null);
        }
    }

    private void ApplyTextFaceStyles()
    {
        ApplyFace(_miniFaceARef.Current, in _faceAChannel);
        ApplyFace(_miniFaceBRef.Current, in _faceBChannel);
        ApplyFace(_fullFaceARef.Current, in _faceAChannel);
        ApplyFace(_fullFaceBRef.Current, in _faceBChannel);
    }

    private static void ApplyFace(Element? el, in TextFaceChannel ch)
    {
        if (el is null) return;
        double o = Math.Clamp(ch.Value, 0.0, 1.0);
        el.SetStyleOverride("opacity", o.ToString("0.###", CultureInfo.InvariantCulture));
        // Rest values, not null: a rebuild during the swap bakes the start frame (hidden, shifted, blurred) into the node.
        // "inherit" rather than "visible", so a face never shows inside a hidden container.
        el.SetStyleOverride("visibility", o <= 0.001 ? "hidden" : "inherit");
        if (ch.Travel && ch.Animating)
        {
            double dy = ch.Entering ? 6.0 * (1.0 - o) : -6.0 * (1.0 - o);
            el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
            double blur = ch.Entering && o < 0.999 ? 2.0 * (1.0 - o) : 0.0;
            el.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : "none");
        }
        else
        {
            el.SetStyleOverride("transform", "none");
            el.SetStyleOverride("filter", "none");
        }
    }

    private static void ApplyRect(Element? el, Rect r)
    {
        if (el is null) return;
        el.SetStyleOverride("left", FormattableString.Invariant($"{r.X:0.##}px"));
        el.SetStyleOverride("top", FormattableString.Invariant($"{r.Y:0.##}px"));
        el.SetStyleOverride("width", FormattableString.Invariant($"{r.Width:0.##}px"));
        el.SetStyleOverride("height", FormattableString.Invariant($"{r.Height:0.##}px"));
    }

    private static void ApplyPresence(Element? el, in PresenceChannel ch, bool interactive = true)
    {
        if (el is null) return;
        double o = Math.Clamp(ch.Value, 0.0, 1.0);
        el.SetStyleOverride("opacity", o.ToString("0.###", CultureInfo.InvariantCulture));
        bool hidden = !ch.Present && o <= 0.001;
        el.SetStyleOverride("visibility", hidden ? "hidden" : "inherit");
        el.SetStyleOverride("pointer-events", ch.Present && interactive ? "auto" : "none");

        bool moving = ch.Animating && ch.Travel;
        if (moving && ch.Entering && ch.Offset != 0.0)
        {
            double dy = ch.Offset * (1.0 - o);
            el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
        }
        else if (!moving)
        {
            el.SetStyleOverride("transform", null);
        }

        double blur = moving && o < 0.999 ? 2.0 * (1.0 - o) : 0.0;
        el.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
    }

    private static string RectStyle(Rect r) =>
        FormattableString.Invariant($"position:absolute;left:{r.X:0.##}px;top:{r.Y:0.##}px;width:{r.Width:0.##}px;height:{r.Height:0.##}px;");

    private static string PresenceStyle(in PresenceChannel ch)
    {
        double o = Math.Clamp(ch.Value, 0.0, 1.0);
        string vis = !ch.Present && o <= 0.001 ? "visibility:hidden;" : string.Empty;
        string pe = ch.Present ? string.Empty : "pointer-events:none;";
        return FormattableString.Invariant($"opacity:{o:0.###};{vis}{pe}");
    }

    private void InvalidateDynamicSurfaces()
    {
        (_shellSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_waveSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateDynamicSurfaces();
        (_playGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_nextGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_prevGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_collapseGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Layout & Responsive Width

    private bool ResolveCompact()
    {
        if (IsCompact.HasValue) return IsCompact.Value;
        float vw = Root?.ViewportSize.Width ?? 0f;
        return vw > 0f && vw <= (float)NowPlayingLayout.CompactViewport;
    }

    private double ResolveShellWidth()
    {
        if (Width.HasValue)
        {
            return NowPlayingLayout.ShellWidthFor(Width.Value);
        }
        if (_rootRef.Current is { } rootEl)
        {
            var bounds = rootEl.BoundingRect;
            if (bounds.IsFinite && bounds.Width > 20f)
            {
                return NowPlayingLayout.ShellWidthFor(bounds.Width);
            }
        }
        return _layout.ShellWidth > 0 ? _layout.ShellWidth : NowPlayingLayout.MaxShellWidth;
    }

    private void SyncLayoutFromBounds()
    {
        if (_rootRef.Current is not { } rootEl) return;
        var bounds = rootEl.GetBoundingClientRect();
        if (!bounds.IsFinite || bounds.Width <= 20f) return;
        double w = Width.HasValue
            ? NowPlayingLayout.ShellWidthFor(Width.Value)
            : NowPlayingLayout.ShellWidthFor(bounds.Width);
        EnsureLayoutFor(w, ResolveCompact(), EffectiveMotionLevel);
    }

    private void OnShellContentBoxChanged(Rect box)
    {
        if (box.Width <= 20f) return;
        double shellW = Width.HasValue
            ? NowPlayingLayout.ShellWidthFor(Width.Value)
            : NowPlayingLayout.ShellWidthFor(box.Width + 2.0 * NowPlayingLayout.Border);
        bool compact = ResolveCompact();
        if (Math.Abs(shellW - _layout.ShellWidth) > 0.5 || compact != _layout.IsCompact)
        {
            EnsureLayoutFor(shellW, compact, EffectiveMotionLevel);
            ApplyAllAnimatedStyles();
            InvalidateAllSurfaces();
        }
    }

    private void EnsureLayoutFor(double shellWidth, bool compact, ArcMotionLevel motion)
    {
        if (Math.Abs(shellWidth - _layout.ShellWidth) <= 0.5 && compact == _layout.IsCompact)
        {
            return;
        }
        double wasFull = _layout.FullHeight;
        _layout = NowPlayingLayout.Compute(shellWidth, compact);
        double target = _targetExpanded ? _layout.FullHeight : _layout.MiniHeight;
        if (!_heightAnimating)
        {
            _heightValue = target;
        }
        else if (Math.Abs(wasFull - _layout.FullHeight) > 0.01 && _heightIsTween)
        {
            _heightTweenTarget = target;
        }
        SyncCompactNext(animate: false, motion);
    }

    // ------------------------------------------------------------------ Waveform Scrub & Keyboard

    private void OnWavePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _scrubbing = true;
        _scrubPointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);

        _restartOffset = 0.0;
        _restartVel = 0.0;
        _restartAnimating = false;
        _clock.IsFrozen = true;

        var motion = EffectiveMotionLevel;
        _waveStretchTarget = WaveScrubStretch;
        if (motion == ArcMotionLevel.Off)
        {
            _waveStretch = WaveScrubStretch;
            _waveStretchAnimating = false;
        }
        else
        {
            _waveStretchAnimating = true;
            EnsureTimer();
        }

        double sec = SecondsAtWavePointer(e);
        _clock.Seek(sec);
        SyncTimeDisplay(force: true);
        InvalidateDynamicSurfaces();
    }

    private void OnWavePointerMove(PointerEvent e)
    {
        if (!_scrubbing || e.PointerId != _scrubPointerId) return;
        e.PreventDefault();
        double sec = SecondsAtWavePointer(e);
        _clock.Seek(sec);
        SyncTimeDisplay(force: true);
        InvalidateDynamicSurfaces();
    }

    private void OnWavePointerUp(PointerEvent e)
    {
        if (!_scrubbing || e.PointerId != _scrubPointerId) return;
        e.PreventDefault();
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double sec = SecondsAtWavePointer(e);
        EndScrub(sec);
    }

    private void OnWavePointerCancel(PointerEvent e)
    {
        if (!_scrubbing || e.PointerId != _scrubPointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndScrub(_clock.Position);
    }

    private void EndScrub(double commitSeconds)
    {
        _scrubbing = false;
        _scrubPointerId = -1;
        _clock.IsFrozen = false;

        var motion = EffectiveMotionLevel;
        _waveStretchTarget = 1.0;
        if (motion == ArcMotionLevel.Off)
        {
            _waveStretch = 1.0;
            _waveStretchAnimating = false;
        }
        else
        {
            _waveStretchAnimating = true;
            EnsureTimer();
        }

        CommitSeek(commitSeconds, NowPlayingSeekReason.Drag);
    }

    private double SecondsAtWavePointer(PointerEvent e)
    {
        var el = _waveSurfaceRef.Current ?? e.CurrentTarget;
        if (el is null || _clock.Duration <= 0.0) return 0.0;
        var bounds = el.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 1f) bounds = el.GetBoundingClientRect();
        if (bounds.Width <= 1f) return 0.0;
        double ratio = Math.Clamp((e.Position.X - bounds.Left) / bounds.Width, 0.0, 1.0);
        return ratio * _clock.Duration;
    }

    private void OnWaveKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        double small = Math.Max(0.5, SeekStep.TotalSeconds);
        double large = Math.Max(small, SeekPageStep.TotalSeconds);
        double? target = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => DisplayedSeconds - small,
            "ArrowRight" or "ArrowUp" => DisplayedSeconds + small,
            "PageDown" => DisplayedSeconds - large,
            "PageUp" => DisplayedSeconds + large,
            "Home" => 0.0,
            "End" => Math.Max(0.0, _clock.Duration - 1.0),
            _ => null,
        };
        if (target.HasValue)
        {
            e.PreventDefault();
            CommitSeek(target.Value, NowPlayingSeekReason.Keyboard);
        }
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (e.Modifiers == KeyModifiers.None && _targetExpanded && string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SetExpandedInternal(false);
        }
    }

    // ------------------------------------------------------------------ Pull-to-Collapse on Artwork

    private void OnArtworkPointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        if (!_targetExpanded)
        {
            // Tapping the mini thumbnail opens the full player
            e.PreventDefault();
            SetExpandedInternal(true);
            return;
        }
        e.PreventDefault();
        _pulling = true;
        _pullPointerId = e.PointerId;
        _pullStartY = e.Position.Y;
        _pullLastY = e.Position.Y;
        _pullLastTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _pullVelocityY = 0.0;
        _pullAnimating = false;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
    }

    private void OnArtworkPointerMove(PointerEvent e)
    {
        if (!_pulling || e.PointerId != _pullPointerId) return;
        e.PreventDefault();
        var now = Root?.Clock?.Now ?? _pullLastTime;
        double dt = (now - _pullLastTime).TotalSeconds;
        float dyStep = e.Position.Y - _pullLastY;
        if (dt > 0.0005)
        {
            double instVy = dyStep / dt;
            _pullVelocityY = _pullVelocityY * 0.4 + instVy * 0.6;
        }
        _pullLastY = e.Position.Y;
        _pullLastTime = now;

        double totalDy = e.Position.Y - _pullStartY;
        _pullOffset = NowPlayingPull.Offset(totalDy);
        ApplyPullStyle();
    }

    private void OnArtworkPointerUp(PointerEvent e)
    {
        if (!_pulling || e.PointerId != _pullPointerId) return;
        e.PreventDefault();
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ReleasePull(_pullVelocityY);
    }

    private void OnArtworkPointerCancel(PointerEvent e)
    {
        if (!_pulling || e.PointerId != _pullPointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ReleasePull(0.0);
    }

    private void ReleasePull(double velocityY)
    {
        _pulling = false;
        _pullPointerId = -1;
        var motion = EffectiveMotionLevel;
        if (_targetExpanded && NowPlayingPull.ShouldClose(_pullOffset, velocityY))
        {
            if (motion == ArcMotionLevel.Off)
            {
                _pullOffset = 0.0;
                _pullVel = 0.0;
                _pullAnimating = false;
                ApplyPullStyle();
            }
            else
            {
                _pullSpring = NowPlayingMotion.Smooth;
                _pullAnimating = true;
                EnsureTimer();
            }
            SetExpandedInternal(false);
            return;
        }

        if (motion == ArcMotionLevel.Off)
        {
            _pullOffset = 0.0;
            _pullVel = 0.0;
            _pullAnimating = false;
            ApplyPullStyle();
        }
        else
        {
            _pullSpring = NowPlayingPull.ReturnSpring;
            _pullAnimating = true;
            EnsureTimer();
        }
    }

    // ------------------------------------------------------------------ Helpers

    private void EnsurePeaks(NowPlayingTrack track)
    {
        int count = Math.Clamp(PeakCount, 8, 240);
        if (_peaks.Length == count
            && string.Equals(_peaksTrackId, track.Id, StringComparison.Ordinal)
            && ReferenceEquals(_peaksSource, track.Peaks)
            && _peaksCountCached == count)
        {
            return;
        }
        _peaksTrackId = track.Id;
        _peaksSource = track.Peaks;
        _peaksCountCached = count;
        _peaks = track.Peaks is { Count: > 0 } given
            ? NowPlayingPeaks.Resample(given, count)
            : NowPlayingPeaks.Generate(track.Id, count);
    }

    private static int WrapIndex(int index, int count)
    {
        if (count <= 0) return 0;
        int m = index % count;
        return m < 0 ? m + count : m;
    }
}
