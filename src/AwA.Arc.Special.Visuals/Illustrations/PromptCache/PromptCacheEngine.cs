using System;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>Semantic icon tone for <see cref="PromptCache"/> status lines.</summary>
internal enum PromptCacheStatusTone
{
    Secondary,
    Muted,
    Accent,
    Success,
    Warning,
}

/// <summary>Visual status state (icon + label + busy shimmer + crossfade transition).</summary>
internal sealed class PromptCacheStatusState
{
    public string? Key;
    public string? Text;
    public SvgDocument? Icon;
    public PromptCacheStatusTone Tone;
    public bool IsBusy;

    public string? PrevText;
    public SvgDocument? PrevIcon;
    public PromptCacheStatusTone PrevTone;
    public bool PrevBusy;

    public double SwapStart = double.NegativeInfinity;

    public void Show(string? text, SvgDocument? icon, PromptCacheStatusTone tone, bool busy, double wall, bool animate)
    {
        string key = (busy ? "b|" : "s|") + (icon is null ? "-" : icon.GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture))
            + "|" + (int)tone + "|" + (IsCountdown(text) ? "#" : text);
        if (key == Key)
        {
            Text = text;
            return;
        }
        if (animate && Key is not null)
        {
            PrevText = Text;
            PrevIcon = Icon;
            PrevTone = Tone;
            PrevBusy = IsBusy;
            SwapStart = wall;
        }
        else
        {
            PrevText = null;
            SwapStart = double.NegativeInfinity;
        }
        Key = key;
        Text = text;
        Icon = busy ? null : icon;
        Tone = tone;
        IsBusy = busy;
    }

    public void Hide(double wall, bool animate)
    {
        if (Key is null) return;
        if (animate)
        {
            PrevText = Text;
            PrevIcon = Icon;
            PrevTone = Tone;
            PrevBusy = IsBusy;
            SwapStart = wall;
        }
        else
        {
            PrevText = null;
            SwapStart = double.NegativeInfinity;
        }
        Key = null;
        Text = null;
        Icon = null;
        IsBusy = false;
    }

    public void Reset()
    {
        Key = null;
        Text = null;
        Icon = null;
        Tone = PromptCacheStatusTone.Secondary;
        IsBusy = false;
        PrevText = null;
        PrevIcon = null;
        PrevTone = PromptCacheStatusTone.Secondary;
        PrevBusy = false;
        SwapStart = double.NegativeInfinity;
    }

    public void Snap()
    {
        PrevText = null;
        PrevIcon = null;
        SwapStart = double.NegativeInfinity;
    }

    public bool IsAnimating(double wall) => wall - SwapStart < 0.17;

    private static bool IsCountdown(string? text) => !string.IsNullOrEmpty(text) && char.IsDigit(text[^1]);
}

/// <summary>Text crossfade transition state (used for caption and higher/lower cost label).</summary>
internal sealed class PromptCacheTextSwap
{
    public string Current = string.Empty;
    public string? Previous;
    public double SwapStart = double.NegativeInfinity;

    public void Set(string text, double wall, bool animate)
    {
        if (string.Equals(Current, text, StringComparison.Ordinal)) return;
        if (animate && !string.IsNullOrEmpty(Current))
        {
            Previous = Current;
            SwapStart = wall;
        }
        else
        {
            Previous = null;
            SwapStart = double.NegativeInfinity;
        }
        Current = text;
    }

    public void Jump(string text)
    {
        Current = text;
        Previous = null;
        SwapStart = double.NegativeInfinity;
    }

    public bool IsAnimating(double wall) => wall - SwapStart < 0.17;
}

/// <summary>Beat scheduler mirroring official <c>TKCode.Arc.ExplainerScript</c> 1:1.</summary>
internal sealed class PromptCacheScript
{
    private readonly List<Beat> _beats = new();
    private int _next;

    private readonly record struct Beat(double At, Action Act, bool IsStop);

    public double Length { get; set; }
    public int Count => _beats.Count;
    public bool IsFinished => _next >= _beats.Count;

    public void Clear()
    {
        _beats.Clear();
        _next = 0;
        Length = 0;
    }

    public void At(double seconds, Action act, bool isStop = false)
    {
        int index = _beats.FindLastIndex(b => b.At <= seconds) + 1;
        _beats.Insert(index, new Beat(seconds, act, isStop));
        Length = Math.Max(Length, seconds);
    }

    public void Rewind() => _next = 0;

    public bool RunTo(double time)
    {
        bool stopped = false;
        while (_next < _beats.Count && _beats[_next].At <= time)
        {
            var beat = _beats[_next++];
            beat.Act();
            stopped |= beat.IsStop;
        }
        return stopped;
    }

    public double? NextStopTime()
    {
        for (int i = _next; i < _beats.Count; i++)
        {
            if (_beats[i].IsStop)
            {
                return _beats[i].At;
            }
        }
        return null;
    }
}

/// <summary>Per-request live animation &amp; result state.</summary>
internal sealed class PromptCacheRowState
{
    public PromptCacheRequestPlan? Plan;
    public PromptCacheResult? Result;
    public bool Started;
    public bool Done;
    public PromptCacheTweenValue Processed;
    public PromptCacheTweenValue Cost;
    public PromptCacheTweenValue FirstToken;
    public double FadeFrom = double.NaN;
    public bool PendingReset;
    public PromptCacheStatusState Status { get; } = new();

    public void Reset()
    {
        Plan = null;
        Result = null;
        Started = false;
        Done = false;
        Processed.Jump(0);
        Cost.Jump(0);
        FirstToken.Jump(0);
        FadeFrom = double.NaN;
        PendingReset = false;
        Status.Reset();
    }
}

/// <summary>
/// Full deterministic story engine for <see cref="PromptCache"/>, ported 1:1 from official
/// <c>TKCode.Arc.PromptCache.Story.cs</c> and <c>Explainer.cs</c>.
/// </summary>
internal sealed class PromptCacheEngine
{
    private sealed class PendingBeat
    {
        public PendingBeat(PromptCacheEngine owner, double at, Action act, bool stop, int group)
        {
            At = at;
            IsStop = stop;
            Group = group;
            Run = () =>
            {
                owner._pending.Remove(this);
                act();
            };
        }

        public double At { get; }
        public bool IsStop { get; }
        public int Group { get; }
        public Action Run { get; }
    }

    private readonly record struct SimLeg(double T0, double T1, double S0, double S1, bool Smooth);

    private struct PlanCursor
    {
        public double ReadyAt;
        public double Sim;
        public bool Warm;
        public double LastUse;
        public int NextRow;
        public double Dwell;
    }

    private readonly List<PendingBeat> _pending = new();
    private readonly List<SimLeg> _legs = new();
    private readonly List<PromptCacheResult> _results = new();
    private readonly PromptCacheScript _script = new();

    // Data snapshot
    private PromptCacheSegment[] _segments = [];
    private PromptCacheRequest[] _requests = [];
    private int[] _tokens = [];
    private double[] _grows = [];
    private double _messageGrow = 1;
    private double[] _durations = [];
    private int _changeIndex = -1;
    private PromptCachePricing _pricing = new();
    private PromptCacheFirstTokenEstimator _firstToken = PromptCacheMath.DefaultFirstToken;
    private PromptCacheLabels _labels = new();
    private double _ttl = PromptCacheDefaults.Ttl;
    private bool _full = true;
    private bool _isLooping = true;

    // Story clock & playback state
    private double _now;
    private double _wall;
    private double _lastFrame;
    private double? _stepTarget;
    private double _framesUntil;
    private bool _isPlaying;
    private bool _isStepping;
    private bool _isFinished;
    private bool _canStep = true;
    private bool _isBuilt;
    private bool _building;
    private bool _jumping;
    private bool _hasEverRun;

    // Story state
    private PromptCacheRowState[] _rows = [];
    private PlanCursor _cursor;
    private double _simBase;
    private double _roundOrigin;
    private bool _warm;
    private double _lastUse = double.NegativeInfinity;
    private int _activeGroup = -1;
    private int _groupSeed;
    private double[] _stepStarts = [];
    private double _lastPlannedEnd = double.NaN;
    private double _expiryAt = double.NaN;
    private bool _roundComplete;
    private bool _idleShown;
    private bool _isChangeArmed;
    private PromptCacheState _cacheState = PromptCacheState.Empty;

    // Cache panel visuals
    private bool[] _panelOpen = [];
    private double[] _panelCloseAt = [];
    private PromptCacheTweenValue _panelTokens;
    private double _ringDisplay = 1;
    private PromptCacheTweenValue _ringOpacity;
    private PromptCacheTweenValue _ringLowMix;
    private PromptCacheTweenValue _panelSolidMix;
    private PromptCacheRequestPlan? _panelBand;

    // Flight state
    private int _flightRow = -1;
    private int _flightFrom;
    private double _flightStart = double.NaN;

    // Statistics
    private PromptCacheTweenValue _percent;
    private PromptCacheTweenValue _costSum;
    private PromptCacheTweenValue _uncachedSum;
    private PromptCacheTweenValue _speedup;
    private PromptCacheTweenValue _avgFirst;
    private PromptCacheTweenValue _avgUncached;
    private bool _hasCost;
    private bool _higher;
    private bool _hasHits;

    // Hover state
    private int _hoveredRow = -1;
    private int _hoveredSegment = -1;
    private PromptCacheTweenValue _hoverOpacity;

    // Text swaps & statuses
    private readonly PromptCacheStatusState _cacheStatus = new();
    private readonly PromptCacheTextSwap _captionSwap = new();
    private readonly PromptCacheTextSwap _costLabelSwap = new();
    private int _shownRemaining = -1;

    // Callbacks
    public Action<PromptCacheResult>? RequestCompleted;
    public Action? Expired;
    public Action<bool>? ChangeArmedChanged;
    public Action<bool>? PlayingChanged;
    public Action? ChromeChanged;

    // Public read-only accessors
    public PromptCacheSegment[] Segments => _segments;
    public PromptCacheRequest[] Requests => _requests;
    public double[] Grows => _grows;
    public double MessageGrow => _messageGrow;
    public int ChangeIndex => _changeIndex;
    public PromptCachePricing Pricing => _pricing;
    public PromptCacheFirstTokenEstimator FirstTokenEstimator => _firstToken;
    public PromptCacheLabels Labels => _labels;

    public void SetLabels(PromptCacheLabels labels) => _labels = labels;
    public double Ttl => _ttl;
    public int PrefixTokens => PromptCacheMath.Sum(_tokens);
    public PromptCacheRowState[] Rows => _rows;
    public IReadOnlyList<PromptCacheResult> Results => _results;
    public PromptCacheState CacheState => _cacheState;
    public bool IsChangeArmed => _isChangeArmed;
    public bool IsPlaying => _isPlaying;
    public bool IsStepping => _isStepping;
    public bool IsFinished => _isFinished;
    public bool CanStep => _canStep;
    public bool IsFullMotion => _full;
    public double StoryTime => _now;
    public double WallTime => _wall;
    public double SimulatedTime => SimAt(_now);
    public double RingShown => 1.0 - _ringDisplay;
    public double RingOpacity => Math.Clamp(_ringOpacity.Value(_wall), 0, 1);
    public double RingLowMix => Math.Clamp(_ringLowMix.Value(_wall), 0, 1);
    public double PanelSolidMix => Math.Clamp(_panelSolidMix.Value(_wall), 0, 1);
    public bool IsLow => _warm && _cacheState == PromptCacheState.Warm && PromptCacheMath.IsLow(SimAt(_now) - _lastUse, _ttl);
    public bool[] PanelOpen => _panelOpen;
    public double[] PanelCloseAt => _panelCloseAt;
    public double PanelTokensShown => _panelTokens.Value(_now);
    public PromptCacheRequestPlan? PanelBand => _panelBand;
    public int FlightRow => _flightRow;
    public int FlightFrom => _flightFrom;
    public double FlightStart => _flightStart;
    public bool HasCost => _hasCost;
    public bool HigherCost => _higher;
    public bool HasHits => _hasHits;
    public double PercentShown => _percent.Value(_now);
    public double CostSumShown => _costSum.Value(_now);
    public double UncachedSumShown => _uncachedSum.Value(_now);
    public double SpeedupShown => _speedup.Value(_now);
    public double AvgFirstShown => _avgFirst.Value(_now);
    public double AvgUncachedShown => _avgUncached.Value(_now);
    public PromptCacheStatusState CacheStatus => _cacheStatus;
    public PromptCacheTextSwap CaptionSwap => _captionSwap;
    public PromptCacheTextSwap CostLabelSwap => _costLabelSwap;
    public string Caption => _captionSwap.Current;
    public int HoveredRow => _hoveredRow;
    public int HoveredSegment => _hoveredSegment;
    public double HoverOpacity => Math.Clamp(_hoverOpacity.Value(_wall), 0, 1);
    public double ScriptLength => _script.Length;

    private double StoryNow => _building ? 0 : _now;
    private double RollTime => _full ? PromptCacheTimeline.RollSeconds : 0;

    public void Configure(
        IReadOnlyList<PromptCacheSegment> segments,
        IReadOnlyList<PromptCacheRequest> requests,
        PromptCachePricing pricing,
        PromptCacheFirstTokenEstimator firstToken,
        double ttl,
        string? changeSegmentId,
        PromptCacheLabels labels,
        bool fullMotion,
        bool isLooping)
    {
        _segments = new PromptCacheSegment[segments.Count];
        for (int i = 0; i < segments.Count; i++) _segments[i] = segments[i];

        int reqCount = Math.Min(requests.Count, PromptCacheDefaults.MaxRequests);
        _requests = new PromptCacheRequest[reqCount];
        for (int i = 0; i < reqCount; i++) _requests[i] = requests[i];

        _tokens = new int[_segments.Length];
        for (int i = 0; i < _segments.Length; i++) _tokens[i] = Math.Max(0, _segments[i].Tokens);
        _grows = PromptCacheTimeline.Grows(_tokens);

        int maxMessage = 0;
        for (int i = 0; i < _requests.Length; i++) maxMessage = Math.Max(maxMessage, Math.Max(0, _requests[i].Tokens));
        _messageGrow = Math.Sqrt(maxMessage);
        if (_messageGrow <= 0) _messageGrow = 1;

        _durations = PromptCacheTimeline.SweepDurations(_grows, _messageGrow);
        _changeIndex = changeSegmentId is null
            ? -1
            : Array.FindIndex(_segments, s => string.Equals(s.Id, changeSegmentId, StringComparison.Ordinal));
        _pricing = pricing;
        _firstToken = firstToken;
        _labels = labels;
        _ttl = double.IsFinite(ttl) && ttl > 0 ? ttl : PromptCacheDefaults.Ttl;
        _full = fullMotion;
        _isLooping = isLooping;

        _rows = new PromptCacheRowState[_requests.Length];
        _stepStarts = new double[_requests.Length];
        for (int i = 0; i < _rows.Length; i++) _rows[i] = new PromptCacheRowState();

        _panelOpen = new bool[_segments.Length];
        _panelCloseAt = new double[_segments.Length];
        Array.Fill(_panelCloseAt, double.NaN);

        BuildStoryAndReset();
    }

    public void SetLooping(bool looping) => _isLooping = looping;

    public void SetMotionLevel(bool fullMotion)
    {
        if (_full == fullMotion) return;
        _full = fullMotion;
        if (_isBuilt && !_isFinished)
        {
            Replan();
        }
    }

    public void SetChangeArmed(bool armed, bool notify = true)
    {
        if (_isChangeArmed == armed) return;
        _isChangeArmed = armed;
        if (notify) ChangeArmedChanged?.Invoke(armed);
        ChromeChanged?.Invoke();
        if (!_isBuilt || _changeIndex < 0) return;

        string label = SegmentLabel(_changeIndex);
        string text = !_isChangeArmed
            ? _labels.ChangeReleased(label)
            : _warm ? _labels.ChangeArmed(label) : _labels.ChangeArmedCold(label);
        SetCaption(text);
        Replan();
        RequestFrames(0.25);
    }

    public void SetHover(int row, int segment, bool instant = false)
    {
        if (_hoveredRow == row && _hoveredSegment == segment)
        {
            if (instant) _hoverOpacity.Jump(row >= 0 ? 1.0 : 0.0);
            return;
        }
        bool wasVisible = _hoveredRow >= 0;
        bool nowVisible = row >= 0;
        _hoveredRow = row;
        _hoveredSegment = segment;
        if (wasVisible != nowVisible || instant)
        {
            if (_full && !instant)
            {
                _hoverOpacity.Tween(nowVisible ? 1.0 : 0.0, _wall, 0.14, cubicOut: false);
            }
            else
            {
                _hoverOpacity.Jump(nowVisible ? 1.0 : 0.0);
            }
            RequestFrames(0.2);
        }
    }

    public void Play(bool notify = true)
    {
        if (!_isBuilt || _rows.Length == 0 || _segments.Length == 0) return;
        if (_isFinished)
        {
            Restart(play: true, notify: notify);
            return;
        }
        _stepTarget = null;
        _isStepping = false;
        SetPlayingCore(true, notify);
    }

    public void Pause(bool notify = true)
    {
        _stepTarget = null;
        _isStepping = false;
        SetPlayingCore(false, notify);
    }

    public void StepForward()
    {
        if (!_isBuilt || _rows.Length == 0 || _segments.Length == 0 || _isFinished) return;

        SetPlayingCore(false, notify: true);
        if (!_full)
        {
            double target = _script.NextStopTime() ?? _script.Length;
            AdvanceTo(target);
            AfterStep();
            return;
        }

        double stepTarget = _script.NextStopTime() ?? _script.Length;
        _stepTarget = stepTarget;
        _isStepping = true;
        AlignStep();
        ChromeChanged?.Invoke();
    }

    public void Restart(bool? play = null, bool notify = true)
    {
        // RestartKeepsPlayState = true (official PromptCache behavior): a paused story stays paused at start
        bool shouldPlay = play ?? (_isPlaying || _isFinished);
        _now = 0;
        _stepTarget = null;
        _isStepping = false;
        _isFinished = false;
        BuildStoryAndReset();
        SetPlayingCore(shouldPlay, notify);
        ChromeChanged?.Invoke();
    }

    /// <summary>Moves directly to the end of the first round (used for Reduced motion opening and tests).</summary>
    public void JumpToEnd()
    {
        if (!_isBuilt) return;
        SetPlayingCore(false, notify: false);
        _jumping = true;
        try
        {
            AdvanceTo(_script.Length);
            CheckFinished();
            UpdateVisuals(_now);
            SnapWallVisuals();
        }
        finally
        {
            _jumping = false;
        }
        ChromeChanged?.Invoke();
    }

    private void SnapWallVisuals()
    {
        bool hasCache = _cacheState is not (PromptCacheState.Empty or PromptCacheState.Expired);
        _ringOpacity.Jump(hasCache ? 1.0 : 0.0);
        _panelSolidMix.Jump(hasCache ? 1.0 : 0.0);
        bool low = _warm && _cacheState == PromptCacheState.Warm && PromptCacheMath.IsLow(SimAt(_now) - _lastUse, _ttl);
        _ringLowMix.Jump(low ? 1.0 : 0.0);
        _ringDisplay = _warm ? PromptCacheMath.Drained(SimAt(_now) - _lastUse, _ttl) : 1.0;
        _captionSwap.Jump(_captionSwap.Current);
        _costLabelSwap.Jump(_costLabelSwap.Current);
        _cacheStatus.Snap();
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Status.Snap();
        }
    }

    /// <summary>Advances story clock by <paramref name="seconds"/> deterministically (used by tests &amp; screenshots).</summary>
    public void Advance(double seconds, double wallStep = 0.016)
    {
        if (!_isBuilt || seconds <= 0) return;
        // Step in small increments so ring follow and transitions settle realistically
        double remaining = seconds;
        while (remaining > 1e-9)
        {
            double dt = Math.Min(remaining, wallStep);
            _wall += dt;
            AdvanceTo(_now + dt);
            CheckFinished();
            remaining -= dt;
        }
    }

    public bool Tick(double dtWall, double speed)
    {
        if (!_isBuilt) return false;
        double clampedDt = Math.Clamp(dtWall, 0.0, 0.1);
        _wall += clampedDt;

        double clampedSpeed = double.IsFinite(speed) ? Math.Clamp(speed, 0.0, 4.0) : 1.0;

        if (_isPlaying || _stepTarget is not null)
        {
            double target = _now + clampedDt * clampedSpeed;
            if (_stepTarget is { } step && target >= step)
            {
                target = step;
            }
            AdvanceTo(target);
            if (_stepTarget is { } reached && _now >= reached - 1e-9)
            {
                AfterStep();
            }
            CheckFinished();
        }
        else
        {
            UpdateVisuals(_now);
        }

        return WantsFrames(clampedSpeed);
    }

    public bool WantsFrames(double speed)
    {
        if (_isPlaying && speed > 0) return true;
        if (_stepTarget is not null && speed > 0) return true;
        if (_wall < _framesUntil) return true;
        if (HasActiveAnimations()) return true;
        return false;
    }

    private bool HasActiveAnimations()
    {
        if (_cacheStatus.IsAnimating(_wall) || _captionSwap.IsAnimating(_wall) || _costLabelSwap.IsAnimating(_wall)) return true;
        if (_ringOpacity.IsMoving(_wall) || _ringLowMix.IsMoving(_wall) || _panelSolidMix.IsMoving(_wall) || _hoverOpacity.IsMoving(_wall)) return true;
        if (_cacheStatus.IsBusy && _full) return true;
        for (int i = 0; i < _rows.Length; i++)
        {
            var r = _rows[i];
            if (r.Status.IsAnimating(_wall) || (r.Status.IsBusy && _full)) return true;
            if (r.Processed.IsMoving(_now) || r.Cost.IsMoving(_now) || r.FirstToken.IsMoving(_now)) return true;
        }
        if (_panelTokens.IsMoving(_now) || _percent.IsMoving(_now) || _costSum.IsMoving(_now) || _speedup.IsMoving(_now)) return true;
        return false;
    }

    private void RequestFrames(double seconds)
    {
        _framesUntil = Math.Max(_framesUntil, _wall + seconds);
    }

    private void SetPlayingCore(bool playing, bool notify)
    {
        if (_isPlaying == playing) return;
        _isPlaying = playing;
        if (notify) PlayingChanged?.Invoke(playing);
        ChromeChanged?.Invoke();
    }

    // ------------------------------------------------------------------ Story building & planning

    private void BuildStoryAndReset()
    {
        _script.Clear();
        _isBuilt = true;
        _building = true;
        try
        {
            _pending.Clear();
            _legs.Clear();
            _results.Clear();
            _simBase = 0;
            _roundOrigin = 0;
            _warm = false;
            _lastUse = double.NegativeInfinity;
            _activeGroup = -1;
            _roundComplete = _rows.Length == 0;
            _idleShown = false;
            _flightRow = -1;
            _cursor = new PlanCursor
            {
                ReadyAt = 0,
                Sim = 0,
                Warm = false,
                LastUse = double.NegativeInfinity,
                NextRow = 0,
                Dwell = _full ? PromptCacheTimeline.OpeningSeconds : PromptCacheTimeline.ReducedOpening,
            };
            PlanFrom(_cursor);
            Commit();
        }
        finally
        {
            _building = false;
        }
        ResetScene();
        _now = 0;
        _lastFrame = 0;
        UpdateCanStep();
    }

    private void ResetScene()
    {
        bool animate = _hasEverRun && _isPlaying && _full;
        _hasEverRun = true;
        if (_isChangeArmed)
        {
            _isChangeArmed = false;
            ChangeArmedChanged?.Invoke(false);
        }
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Reset();
        }
        for (int i = 0; i < _panelOpen.Length; i++)
        {
            bool wasOpen = _panelOpen[i];
            _panelOpen[i] = false;
            _panelCloseAt[i] = animate && wasOpen ? (_panelOpen.Length - 1 - i) * PromptCacheTimeline.CloseStagger : double.NaN;
        }
        if (animate)
        {
            _panelTokens.Jump(_panelTokens.Value(_lastFrame));
            _panelTokens = Rolled(_panelTokens, 0, 0);
        }
        else
        {
            _panelTokens.Jump(0);
        }
        _panelBand = null;
        _ringDisplay = 1;
        _ringOpacity.Jump(0);
        _ringLowMix.Jump(0);
        _panelSolidMix.Jump(0);
        _lastFrame = 0;
        _flightRow = -1;
        _flightStart = double.NaN;
        _hasCost = false;
        _hasHits = false;
        _higher = false;
        _percent.Jump(0);
        _costSum.Jump(0);
        _uncachedSum.Jump(0);
        _speedup.Jump(0);
        _avgFirst.Jump(0);
        _avgUncached.Jump(0);
        _costLabelSwap.Jump(_labels.LowerCost);
        SetCacheState(PromptCacheState.Empty, instant: true);
        _captionSwap.Jump(_labels.Opening(PromptCacheMath.FormatTokens(PrefixTokens)));
    }

    private PendingBeat AddBeat(double at, Action act, bool stop = false, int group = -1)
    {
        var beat = new PendingBeat(this, Math.Max(at, StoryNow), act, stop, group);
        _pending.Add(beat);
        return beat;
    }

    private void Commit()
    {
        _script.Clear();
        for (int i = 0; i < _pending.Count; i++)
        {
            var p = _pending[i];
            _script.At(p.At, p.Run, p.IsStop);
        }
        UpdateLength();
        UpdateCanStep();
    }

    private void UpdateLength()
    {
        double max = 0.0;
        for (int i = 0; i < _pending.Count; i++)
        {
            max = Math.Max(max, _pending[i].At);
        }
        double length;
        if (!_roundComplete && !double.IsNaN(_lastPlannedEnd))
        {
            length = _lastPlannedEnd;
        }
        else if (_full && !double.IsNaN(_expiryAt) && _pending.Count > 0)
        {
            length = _expiryAt + PromptCacheTimeline.LongestRequest + PromptCacheTimeline.RollSeconds + 0.5;
        }
        else
        {
            length = max;
        }
        _script.Length = _pending.Count == 0 ? 0 : length;
    }

    private void UpdateCanStep()
    {
        bool next = !_isFinished && _rows.Length > 0 && _segments.Length > 0 && (_script.NextStopTime() is not null || !_script.IsFinished);
        if (_canStep != next)
        {
            _canStep = next;
            ChromeChanged?.Invoke();
        }
    }

    public double SimAt(double t)
    {
        double s = _simBase;
        for (int i = 0; i < _legs.Count; i++)
        {
            var leg = _legs[i];
            if (t < leg.T0) break;
            if (t >= leg.T1)
            {
                s = leg.S1;
                continue;
            }
            double p = leg.T1 > leg.T0 ? (t - leg.T0) / (leg.T1 - leg.T0) : 1;
            s = leg.S0 + (leg.S1 - leg.S0) * (leg.Smooth ? PromptCacheTimeline.SmoothStep(p) : p);
            break;
        }
        return s;
    }

    private void PlanFrom(PlanCursor c)
    {
        _pending.RemoveAll(p => _activeGroup < 0 || p.Group != _activeGroup);
        _legs.Clear();
        _simBase = c.Sim;
        _lastPlannedEnd = double.NaN;
        _expiryAt = double.NaN;
        if (_rows.Length == 0 || _segments.Length == 0) return;

        double t = c.ReadyAt;
        double sim = c.Sim;
        bool warm = c.Warm;
        double lastUse = c.LastUse;
        bool armed = _isChangeArmed && _changeIndex >= 0;
        double dwell = c.Dwell;

        for (int row = c.NextRow; row < _rows.Length; row++)
        {
            double gapStart;
            double start;
            double simAt = sim;
            if (row == 0)
            {
                start = t + dwell;
                gapStart = start;
            }
            else
            {
                gapStart = t + dwell;
                simAt = sim + Math.Max(0, _requests[row].Gap);
                start = _full ? gapStart + PromptCacheTimeline.GapSeconds : gapStart;
                _legs.Add(new SimLeg(gapStart, start, sim, simAt, true));
            }
            _stepStarts[row] = gapStart;
            bool warmAt = warm && simAt - lastUse < _ttl;
            var (kind, brk) = PromptCacheMath.Classify(warmAt, armed, _changeIndex, _segments.Length);
            var plan = PromptCacheTimeline.Plan(kind, brk, _durations, start, _full);
            var result = Outcome(row, kind, brk, simAt, armed, !warmAt);
            AddRequestBeats(row, plan, result, armed, simAt);
            warm = true;
            lastUse = simAt;
            sim = simAt;
            t = plan.Done;
            armed = false;
            dwell = _full ? PromptCacheTimeline.DwellSeconds : PromptCacheTimeline.ReducedBetween;
            _lastPlannedEnd = plan.Done + RollTime;
        }

        if (!warm) return;

        if (_full)
        {
            double idleAt = t + PromptCacheTimeline.IdleSeconds;
            double remaining = Math.Max(0, _ttl - (sim - lastUse));
            double expiry = idleAt + PromptCacheTimeline.DrainTime(remaining, _ttl);
            _legs.Add(new SimLeg(idleAt, expiry, sim, sim + remaining, false));
            if (!_idleShown || idleAt > StoryNow)
            {
                AddBeat(idleAt, OnIdle);
            }
            _expiryAt = Math.Max(expiry, StoryNow);
            double at = _expiryAt;
            AddBeat(at, () => OnExpiry(at));
        }
        else
        {
            double stopAt = Math.Max(t + 0.05, StoryNow);
            AddBeat(stopAt, () => OnReducedIdleStop(stopAt), stop: true);
            double expiry = Math.Max(t + PromptCacheTimeline.ReducedIdle, StoryNow);
            _legs.Add(new SimLeg(expiry, expiry, sim, Math.Max(sim, lastUse + _ttl), false));
            _expiryAt = expiry;
            AddBeat(expiry, () => OnExpiry(expiry), stop: true);
        }
    }

    private PromptCacheResult Outcome(int row, PromptCacheRequestKind kind, int? brk, double simAt, bool changed, bool cold)
    {
        var request = _requests[row];
        var r = PromptCacheMath.Compute(_tokens, request.Tokens, kind, brk, _pricing, _firstToken);
        return new PromptCacheResult
        {
            Index = row,
            Time = Math.Max(0, simAt - _roundOrigin),
            Kind = r.Kind,
            BreakIndex = r.BreakIndex,
            BreakSegmentId = r.BreakIndex is { } k && k < _segments.Length ? _segments[k].Id : null,
            CachedTokens = r.CachedTokens,
            WrittenTokens = r.WrittenTokens,
            ProcessedTokens = r.ProcessedTokens,
            Cost = r.Cost,
            UncachedCost = r.UncachedCost,
            FirstToken = r.FirstToken,
            UncachedFirstToken = r.UncachedFirstToken,
            IsChanged = changed,
            IsCold = cold,
            Message = request.Message,
        };
    }

    private void AddRequestBeats(int row, PromptCacheRequestPlan plan, PromptCacheResult result, bool consumesArm, double simAt)
    {
        int g = ++_groupSeed;
        AddBeat(plan.Start, () => OnRequestStart(row, plan, result, consumesArm, simAt, g), group: g);
        if (!double.IsNaN(plan.PanelWritingAt))
        {
            AddBeat(plan.PanelWritingAt, () => OnPanelWriting(plan), group: g);
        }
        if (plan.Kind == PromptCacheRequestKind.Hit)
        {
            AddBeat(plan.RefreshAt, () => OnRefresh(plan.RefreshAt), group: g);
        }
        if (_full && !double.IsNaN(plan.FlightStart))
        {
            AddBeat(plan.FlightStart, () => OnFlight(row, plan), group: g);
        }
        if (!double.IsNaN(plan.Land))
        {
            AddBeat(plan.Land, () => OnLand(plan), group: g);
        }
        AddBeat(plan.Done, () => OnRequestDone(row, plan, result), group: g);
        double end = plan.Done + RollTime;
        AddBeat(end, () => OnRequestEnd(g), stop: true, group: g);
    }

    private void Replan()
    {
        if (!_isBuilt || _isFinished) return;
        PlanFrom(_cursor);
        Commit();
    }

    // ------------------------------------------------------------------ Beats

    private void OnRequestStart(int row, PromptCacheRequestPlan plan, PromptCacheResult result, bool consumesArm, double simAt, int group)
    {
        _activeGroup = group;
        CheckExpiry(SimAt(plan.Start));
        var r = _rows[row];
        r.Reset();
        r.Plan = plan;
        r.Result = result;
        r.Started = true;
        if (consumesArm && _isChangeArmed)
        {
            _isChangeArmed = false;
            ChangeArmedChanged?.Invoke(false);
            ChromeChanged?.Invoke();
        }
        _cursor = new PlanCursor
        {
            ReadyAt = plan.Done,
            Sim = simAt,
            Warm = true,
            LastUse = simAt,
            NextRow = row + 1,
            Dwell = _full ? PromptCacheTimeline.DwellSeconds : PromptCacheTimeline.ReducedBetween,
        };
        switch (plan.Kind)
        {
            case PromptCacheRequestKind.Hit:
                SetCaption(_labels.HitStarted(row + 1));
                r.Status.Show(_labels.ReadingCache, null, PromptCacheStatusTone.Secondary, busy: true, _wall, _full);
                SetCacheState(PromptCacheState.Reading);
                _panelBand = plan;
                break;
            case PromptCacheRequestKind.Partial:
                SetCaption(_labels.PartialStarted(SegmentLabel(plan.Break ?? 0), row + 1));
                r.Status.Show(_labels.Processing, null, PromptCacheStatusTone.Secondary, busy: true, _wall, _full);
                break;
            default:
                SetCaption(_labels.WriteStarted(row + 1, PromptCacheMath.FormatTokens(result.ProcessedTokens)));
                r.Status.Show(_labels.Processing, null, PromptCacheStatusTone.Secondary, busy: true, _wall, _full);
                break;
        }
        RequestFrames(0.25);
    }

    private void OnPanelWriting(PromptCacheRequestPlan plan)
    {
        SetCacheState(PromptCacheState.Writing);
        if (plan.Kind != PromptCacheRequestKind.Partial || plan.Break is not { } k) return;
        CloseSegments(k, plan.PanelWritingAt);
        _panelTokens = Rolled(_panelTokens, PromptCacheMath.Sum(_tokens, 0, k), plan.PanelWritingAt);
    }

    private void OnRefresh(double at)
    {
        _lastUse = SimAt(at);
        _warm = true;
    }

    private void OnFlight(int row, PromptCacheRequestPlan plan)
    {
        _flightRow = row;
        _flightFrom = plan.Kind == PromptCacheRequestKind.Partial ? plan.Break ?? 0 : 0;
        _flightStart = plan.FlightStart;
    }

    private void OnLand(PromptCacheRequestPlan plan)
    {
        _flightRow = -1;
        _flightStart = double.NaN;
        bool hidden = _cacheState is PromptCacheState.Empty or PromptCacheState.Expired || !_warm;
        int from = plan.Kind == PromptCacheRequestKind.Partial ? plan.Break ?? 0 : 0;
        for (int i = from; i < _panelOpen.Length; i++)
        {
            _panelOpen[i] = true;
            _panelCloseAt[i] = double.NaN;
        }
        _warm = true;
        _lastUse = SimAt(plan.Land);
        _panelTokens = Rolled(_panelTokens, PrefixTokens, plan.Land);
        if (hidden)
        {
            _ringDisplay = 0;
        }
        SetCacheState(PromptCacheState.Warm);
    }

    private void OnRequestDone(int row, PromptCacheRequestPlan plan, PromptCacheResult result)
    {
        var r = _rows[row];
        r.Done = true;
        double at = plan.Done;
        PromptCacheResult? previous = row > 0 ? _rows[row - 1].Result : null;
        RollNumbers(r, previous, result, at);

        string caption;
        switch (result.Kind)
        {
            case PromptCacheRequestKind.Hit:
                r.Status.Show(_labels.CacheHit, ArcIcons.Zap, PromptCacheStatusTone.Success, busy: false, _wall, _full);
                caption = _labels.HitDone(
                    PromptCacheMath.FormatTokens(result.CachedTokens),
                    PromptCacheMath.FormatRatio(Ratio(_pricing.CacheReadPrice)),
                    PromptCacheMath.FormatTokens(_requests[row].Tokens));
                break;
            case PromptCacheRequestKind.Partial:
                r.Status.Show(_labels.PartialHit, ArcIcons.Unlink, PromptCacheStatusTone.Warning, busy: false, _wall, _full);
                caption = _labels.PartialDone(
                    PromptCacheMath.FormatTokens(result.CachedTokens),
                    PromptCacheMath.FormatTokens(result.WrittenTokens),
                    SegmentLabel(result.BreakIndex ?? 0));
                break;
            default:
                r.Status.Show(_labels.CacheWrite, ArcIcons.PenLine, PromptCacheStatusTone.Accent, busy: false, _wall, _full);
                caption = _labels.WriteDone(
                    PromptCacheMath.DurationWords(_ttl),
                    PromptCacheMath.FormatRatio(Ratio(_pricing.CacheWritePrice)));
                break;
        }

        if (_panelBand == plan)
        {
            _panelBand = null;
        }
        if (_cacheState is PromptCacheState.Reading or PromptCacheState.Writing)
        {
            SetCacheState(PromptCacheState.Warm);
        }
        _results.Add(result);
        RollStats(at);
        SetCaption(caption);
        if (row == _rows.Length - 1)
        {
            _roundComplete = true;
            UpdateLength();
        }
        RequestCompleted?.Invoke(result);
        RequestFrames(0.5);
    }

    private void OnRequestEnd(int group)
    {
        if (_activeGroup == group)
        {
            _activeGroup = -1;
        }
    }

    private void OnIdle()
    {
        _idleShown = true;
        SetCaption(_labels.Idle(PromptCacheMath.DurationWords(_ttl)));
        RequestFrames(0.25);
    }

    private void OnReducedIdleStop(double at)
    {
        if (_isPlaying) return;
        StartNewRound(at, at);
    }

    private void OnExpiry(double at)
    {
        if (_isLooping && _isPlaying && !_full)
        {
            Expire(at, visual: true);
            _pending.RemoveAll(p => p.Group != _activeGroup || _activeGroup < 0);
            double next = at + PromptCacheTimeline.ReducedExpired;
            AddBeat(next, () => StartContinuation(next), stop: true);
            Commit();
            return;
        }
        if (_isLooping)
        {
            Expire(at, visual: !_full);
            StartContinuation(at);
            return;
        }
        Expire(at, visual: true, settle: true);
        _pending.Clear();
        Commit();
    }

    // ------------------------------------------------------------------ Rounds & stepping

    private void BeginRound(double at, bool fade)
    {
        _roundComplete = _rows.Length == 0;
        _results.Clear();
        _idleShown = false;
        _activeGroup = -1;
        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i];
            if (fade && row.Started)
            {
                row.FadeFrom = at;
                row.PendingReset = true;
            }
            else
            {
                row.Reset();
            }
        }
    }

    private void StartContinuation(double at)
    {
        _pending.Clear();
        double simAt = SimAt(at);
        _legs.Clear();
        _simBase = simAt;
        BeginRound(at, fade: false);
        _roundOrigin = simAt;
        if (_rows.Length == 0 || _segments.Length == 0)
        {
            Commit();
            return;
        }
        var result = Outcome(0, PromptCacheRequestKind.Write, null, simAt, changed: false, cold: true);
        var plan = PromptCacheTimeline.Plan(PromptCacheRequestKind.Write, null, _durations, at, full: false);
        var r = _rows[0];
        r.Plan = plan;
        r.Result = result;
        r.Started = true;
        r.Done = true;
        r.Processed.Jump(result.ProcessedTokens);
        r.Cost.Jump(result.Cost);
        r.FirstToken.Jump(result.FirstToken);
        r.Status.Show(_labels.CacheWrite, ArcIcons.PenLine, PromptCacheStatusTone.Accent, busy: false, _wall, _full);
        for (int i = 0; i < _panelOpen.Length; i++)
        {
            _panelOpen[i] = true;
            _panelCloseAt[i] = double.NaN;
        }
        bool wasHidden = _cacheState is PromptCacheState.Empty or PromptCacheState.Expired;
        _warm = true;
        _lastUse = simAt;
        _panelTokens = Rolled(_panelTokens, PrefixTokens, at);
        if (wasHidden && !_full)
        {
            _ringDisplay = 0;
        }
        SetCacheState(PromptCacheState.Warm);
        _results.Add(result);
        RollStats(at);
        SetCaption(_labels.WriteDone(PromptCacheMath.DurationWords(_ttl), PromptCacheMath.FormatRatio(Ratio(_pricing.CacheWritePrice))));
        _roundComplete = _rows.Length == 1;
        _cursor = new PlanCursor
        {
            ReadyAt = at,
            Sim = simAt,
            Warm = true,
            LastUse = simAt,
            NextRow = 1,
            Dwell = _full ? PromptCacheTimeline.ContinueSeconds : PromptCacheTimeline.ReducedBetween,
        };
        PlanFrom(_cursor);
        Commit();
        RequestCompleted?.Invoke(result);
    }

    private void StartNewRound(double now, double start)
    {
        double simNow = SimAt(now);
        CheckExpiry(simNow);
        _pending.Clear();
        _legs.Clear();
        _simBase = simNow;
        BeginRound(start, fade: _full);
        _roundOrigin = simNow;
        _cursor = new PlanCursor
        {
            ReadyAt = start,
            Sim = simNow,
            Warm = _warm,
            LastUse = _lastUse,
            NextRow = 0,
            Dwell = 0,
        };
        PlanFrom(_cursor);
        Commit();
    }

    private void AlignStep()
    {
        if (!_isBuilt || _activeGroup >= 0 || _rows.Length == 0 || _segments.Length == 0) return;
        double now = _now;
        if (!_roundComplete)
        {
            int next = _cursor.NextRow;
            if (next < _stepStarts.Length && now < _stepStarts[next])
            {
                AdvanceTo(_stepStarts[next]);
            }
            return;
        }
        double target = _script.NextStopTime() ?? _script.Length;
        if (target <= now) return;
        double simNow = SimAt(now);
        bool warm = _warm && simNow - _lastUse < _ttl;
        bool armed = _isChangeArmed && _changeIndex >= 0;
        var (kind, brk) = PromptCacheMath.Classify(warm, armed, _changeIndex, _segments.Length);
        var probe = PromptCacheTimeline.Plan(kind, brk, _durations, 0, _full);
        double start = Math.Max(now, target - (probe.Done + RollTime));
        StartNewRound(now, start);
        if (start > now)
        {
            AdvanceTo(start);
        }
    }

    private void AdvanceTo(double time)
    {
        if (time < _now) return;
        _now = time;
        _script.RunTo(time);
        UpdateVisuals(time);
        UpdateCanStep();
    }

    private void AfterStep()
    {
        _stepTarget = null;
        _isStepping = false;
        CheckFinished();
        UpdateCanStep();
        ChromeChanged?.Invoke();
    }

    private void CheckFinished()
    {
        if (_isFinished || !_script.IsFinished || _now < _script.Length - 1e-9) return;
        _isFinished = true;
        _stepTarget = null;
        _isStepping = false;
        SetPlayingCore(false, notify: true);
        UpdateCanStep();
        ChromeChanged?.Invoke();
    }

    // ------------------------------------------------------------------ Frame visuals & cache state

    private void UpdateVisuals(double now)
    {
        if (_building) return;
        double dt = Math.Max(0, now - _lastFrame);
        _lastFrame = now;
        double sim = SimAt(now);
        CheckExpiry(sim);

        double target = _warm ? PromptCacheMath.Drained(sim - _lastUse, _ttl) : 1.0;
        _ringDisplay = _full ? PromptCacheMath.Follow(_ringDisplay, target, dt) : target;
        if (Math.Abs(_ringDisplay - target) < 0.0005)
        {
            _ringDisplay = target;
        }

        bool low = _warm && _cacheState == PromptCacheState.Warm && PromptCacheMath.IsLow(sim - _lastUse, _ttl);
        double targetLow = low ? 1.0 : 0.0;
        if (Math.Abs(_ringLowMix.Target - targetLow) > 0.01)
        {
            if (_full) _ringLowMix.Tween(targetLow, _wall, 0.24, cubicOut: false);
            else _ringLowMix.Jump(targetLow);
        }

        if (_cacheState == PromptCacheState.Warm)
        {
            RefreshCacheStatus(force: false);
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            var r = _rows[i];
            if (r.PendingReset && (!_full || now >= r.FadeFrom + PromptCacheTimeline.RowFadeSeconds))
            {
                r.Reset();
            }
        }
    }

    private void CheckExpiry(double sim)
    {
        if (_warm && sim - _lastUse >= _ttl)
        {
            Expire(StoryNow, visual: true);
        }
    }

    private void Expire(double at, bool visual, bool settle = false)
    {
        bool wasWarm = _warm;
        _warm = false;
        if (visual)
        {
            if (settle || !_full)
            {
                Array.Fill(_panelOpen, false);
                Array.Fill(_panelCloseAt, double.NaN);
                _panelTokens.Jump(0);
            }
            else
            {
                CloseSegments(0, at);
                _panelTokens = Rolled(_panelTokens, 0, at);
            }
            _panelBand = null;
            SetCacheState(PromptCacheState.Expired);
            SetCaption(_labels.ExpiredCaption);
        }
        if (wasWarm)
        {
            Expired?.Invoke();
        }
    }

    private void CloseSegments(int from, double at)
    {
        int n = _panelOpen.Length;
        for (int i = from; i < n; i++)
        {
            if (!_panelOpen[i]) continue;
            _panelOpen[i] = false;
            _panelCloseAt[i] = _full ? at + (n - 1 - i) * PromptCacheTimeline.CloseStagger : double.NaN;
        }
    }

    private void SetCacheState(PromptCacheState state, bool instant = false)
    {
        _cacheState = state;
        bool snap = instant || _jumping || !_full;
        bool hasCache = state is not (PromptCacheState.Empty or PromptCacheState.Expired);
        double targetRingOp = hasCache ? 1.0 : 0.0;
        double targetSolid = hasCache ? 1.0 : 0.0;
        if (snap)
        {
            _ringOpacity.Jump(targetRingOp);
            _panelSolidMix.Jump(targetSolid);
        }
        else
        {
            _ringOpacity.Tween(targetRingOp, _wall, 0.16, cubicOut: false);
            _panelSolidMix.Tween(targetSolid, _wall, 0.24, cubicOut: false);
        }
        RefreshCacheStatus(force: true, instant: snap);
    }

    private void RefreshCacheStatus(bool force, bool instant = false)
    {
        bool animate = _full && !instant;
        switch (_cacheState)
        {
            case PromptCacheState.Empty:
                _cacheStatus.Show(_labels.Empty, PromptCacheIcons.CircleDashed, PromptCacheStatusTone.Muted, busy: false, _wall, animate);
                break;
            case PromptCacheState.Writing:
                _cacheStatus.Show(_labels.Writing, null, PromptCacheStatusTone.Secondary, busy: true, _wall, animate);
                break;
            case PromptCacheState.Reading:
                _cacheStatus.Show(_labels.Reading, null, PromptCacheStatusTone.Secondary, busy: true, _wall, animate);
                break;
            case PromptCacheState.Expired:
                _cacheStatus.Show(_labels.Expired, PromptCacheIcons.TimerOff, PromptCacheStatusTone.Warning, busy: false, _wall, animate);
                break;
            default:
                int remaining = PromptCacheMath.RemainingSeconds(SimAt(_now) - _lastUse, _ttl);
                if (force || remaining != _shownRemaining)
                {
                    _shownRemaining = remaining;
                    _cacheStatus.Show(_labels.ExpiresIn(PromptCacheMath.FormatClock(remaining)), null, PromptCacheStatusTone.Secondary, busy: false, _wall, animate);
                }
                return;
        }
        _shownRemaining = -1;
    }

    private void SetCaption(string text)
    {
        _captionSwap.Set(text, _wall, _full);
    }

    private double Ratio(double price) => _pricing.InputPrice > 0 ? price / _pricing.InputPrice : 0;

    private string SegmentLabel(int index) => index >= 0 && index < _segments.Length ? _segments[index].Label : string.Empty;

    private PromptCacheTweenValue Rolled(PromptCacheTweenValue value, double to, double at)
    {
        if (_full)
        {
            value.Tween(to, at, PromptCacheTimeline.RollSeconds, cubicOut: true);
        }
        else
        {
            value.Jump(to);
        }
        return value;
    }

    private void RollNumbers(PromptCacheRowState r, PromptCacheResult? previous, PromptCacheResult result, double at)
    {
        r.Processed.Jump(previous?.ProcessedTokens ?? 0);
        r.Cost.Jump(previous?.Cost ?? 0);
        r.FirstToken.Jump(previous?.FirstToken ?? 0);
        r.Processed = Rolled(r.Processed, result.ProcessedTokens, at);
        r.Cost = Rolled(r.Cost, result.Cost, at);
        r.FirstToken = Rolled(r.FirstToken, result.FirstToken, at);
    }

    private void RollStats(double at)
    {
        var (cost, uncached, percent, higher) = PromptCacheMath.CostSummary(_results);
        var (hits, first, uncachedFirst, speedup) = PromptCacheMath.SpeedSummary(_results);
        if (!_hasCost)
        {
            _percent.Jump(0);
            _costSum.Jump(0);
            _uncachedSum.Jump(0);
        }
        _hasCost = _results.Count > 0;
        _higher = higher;
        _percent = Rolled(_percent, percent, at);
        _costSum = Rolled(_costSum, cost, at);
        _uncachedSum = Rolled(_uncachedSum, uncached, at);
        if (hits > 0)
        {
            if (!_hasHits)
            {
                _speedup.Jump(0);
                _avgFirst.Jump(first);
                _avgUncached.Jump(uncachedFirst);
            }
            _hasHits = true;
            _speedup = Rolled(_speedup, speedup, at);
            _avgFirst = Rolled(_avgFirst, first, at);
            _avgUncached = Rolled(_avgUncached, uncachedFirst, at);
        }
        else
        {
            _hasHits = false;
        }
        _costLabelSwap.Set(_higher ? _labels.HigherCost : _labels.LowerCost, _wall, _full);
    }

    /// <summary>Helper computing band progress (left edge in prefix fraction) at story time <paramref name="now"/>.</summary>
    public double BandAt(PromptCacheRequestPlan plan, double now)
    {
        if (!_full || plan.CachedTo <= 0 || double.IsNaN(plan.BandStart))
        {
            return double.NaN;
        }
        double p = (now - plan.BandStart) / PromptCacheTimeline.BandSeconds;
        if (p < 0 || p >= 1)
        {
            return double.NaN;
        }
        double w = PromptCacheTimeline.BandWidth;
        return -w + (1 + w) * PromptCacheTimeline.EaseArcInOut(p);
    }
}
