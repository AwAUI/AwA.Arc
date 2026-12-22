using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A quick settings panel (Arc Control center, design reference): a 360 × 396 surface with a wide Focus tile,
/// Notifications and Presenting tiles, and two 28-segment elastic meters for alert volume and text size.
/// A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications
/// morphs the tile into an in-panel detail over a light scrim while the main tiles become inert.
/// The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial
/// (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts,
/// updates, or ends the session. The Notifications detail offers a master switch, per-channel switches (dimmed to
/// 0.45 when paused yet still interactive), and an overlapping OKLCH avatar strip for people always let through.
/// All animations run via <see cref="DrawingSurface"/> + imperative style overrides with ZERO per-frame DOM rebuilds.
/// </summary>
public sealed partial class ControlCenter : Component
{
    private static readonly IReadOnlyList<ControlCenterFocusMode> s_defaultFocusModes = ControlCenterSamples.FocusModes();
    private static readonly IReadOnlyList<ControlCenterChannel> s_defaultChannels = ControlCenterSamples.Channels();
    private static readonly IReadOnlyList<ControlCenterPerson> s_defaultPeople = ControlCenterSamples.People();

    private const double TintDuration = 0.240;
    private const double TintReducedDuration = 0.120;
    private const double ScrimDuration = 0.230;
    private const double BodyEnterDelay = 0.060;
    private const double BodyEnterDuration = 0.240;
    private const double BodyReducedDuration = 0.150;
    private const double BodyExitDuration = 0.110;
    private const double ChannelDimDuration = 0.240;
    private const double ButtonPressDuration = 0.160;

    private sealed class MeterAnimState
    {
        public double Displayed;
        public double DisplayedVel;
        public double DisplayedTarget;

        public double Swell = 1.0;
        public double SwellVel;
        public double SwellTarget = 1.0;

        public double Stretch;
        public double StretchVel;
        public double StretchTarget;

        public bool Held;
        public bool Dragging;
        public bool PointerDown;
        public long PointerId = -1;
        public Point PressStart;
        public double GrabValue;
        public bool FocusVisible;
    }

    private sealed class SwitchAnimState
    {
        public double Progress;
        public double Velocity;
        public double Target;
        public bool Hovered;
        public bool FocusVisible;
        public readonly Ref<Element> ButtonRef = new();
        public readonly Ref<Element> SurfaceRef = new();
    }

    private sealed class ButtonPressState
    {
        public double Scale = 1.0;
        public double Start = 1.0;
        public double Target = 1.0;
        public double Elapsed = ButtonPressDuration;
        public bool Hovered;
        public bool Pressed;
        public bool FocusVisible;
        public bool PressedByKeyboard;
    }

    // Element & DrawingSurface refs
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _panelSurfaceRef = new();
    private readonly Ref<Element> _mainRef = new();

    private readonly Ref<Element> _focusHostRef = new();
    private readonly Ref<Element> _focusTileBtnRef = new();
    private readonly Ref<Element> _focusTileSurfaceRef = new();
    private readonly Ref<Element> _focusChevronBtnRef = new();
    private readonly Ref<Element> _focusChevronSurfaceRef = new();

    private readonly Ref<Element> _notifHostRef = new();
    private readonly Ref<Element> _notifTileBtnRef = new();
    private readonly Ref<Element> _notifTileSurfaceRef = new();
    private readonly Ref<Element> _notifChevronBtnRef = new();
    private readonly Ref<Element> _notifChevronSurfaceRef = new();

    private readonly Ref<Element> _presentHostRef = new();
    private readonly Ref<Element> _presentTileBtnRef = new();
    private readonly Ref<Element> _presentTileSurfaceRef = new();

    private readonly Ref<Element> _volHeaderSurfaceRef = new();
    private readonly Ref<Element> _volTrackRef = new();
    private readonly Ref<Element> _volTrackSurfaceRef = new();

    private readonly Ref<Element> _txtHeaderSurfaceRef = new();
    private readonly Ref<Element> _txtTrackRef = new();
    private readonly Ref<Element> _txtTrackSurfaceRef = new();

    private readonly Ref<Element> _scrimRef = new();
    private readonly Ref<Element> _frameOuterRef = new();
    private readonly Ref<Element> _frameClipRef = new();
    private readonly Ref<Element> _detailInnerRef = new();
    private readonly Ref<Element> _detailBadgeWrapRef = new();
    private readonly Ref<Element> _detailBadgeSurfaceRef = new();
    private readonly Ref<Element> _detailTitleWrapRef = new();
    private readonly Ref<Element> _detailTitleSurfaceRef = new();
    private readonly Ref<Element> _closeBtnRef = new();
    private readonly Ref<Element> _closeSurfaceRef = new();
    private readonly Ref<Element> _bodyHostRef = new();

    private readonly Ref<Element> _focusBodyRef = new();
    private readonly Ref<Element> _modeBarRef = new();
    private readonly Ref<Element> _modeBarSurfaceRef = new();
    private readonly List<Ref<Element>> _modeBtnRefs = new();
    private readonly Ref<Element> _modeDescSurfaceRef = new();
    private readonly Ref<Element> _dialRef = new();
    private readonly Ref<Element> _dialSurfaceRef = new();
    private readonly Ref<Element> _startBtnRef = new();
    private readonly Ref<Element> _startSurfaceRef = new();
    private readonly Ref<Element> _endBtnRef = new();
    private readonly Ref<Element> _endSurfaceRef = new();
    private readonly Ref<Element> _updateBtnRef = new();
    private readonly Ref<Element> _updateSurfaceRef = new();

    private readonly Ref<Element> _notifBodyRef = new();
    private readonly Ref<Element> _channelListRef = new();
    private readonly Ref<Element> _peopleRowRef = new();
    private readonly Ref<Element> _peopleAvatarsSurfaceRef = new();

    // Active resolved lists
    private IReadOnlyList<ControlCenterFocusMode> _activeModes = s_defaultFocusModes;
    private IReadOnlyList<ControlCenterChannel> _activeChannels = s_defaultChannels;
    private IReadOnlyList<ControlCenterPerson> _activePeople = s_defaultPeople;

    // Logical state (mutated imperatively without State<T> to guarantee ZERO DOM rebuilds)
    private bool _initialized;
    private int _volume = ControlCenterSamples.Volume;
    private int _textSize = 100;
    private bool _notificationsOn = true;
    private bool _presenting;
    private ControlCenterFocusSession? _focusSession;
    private readonly Dictionary<string, bool> _channelStates = new(StringComparer.Ordinal);
    private ControlCenterDetail _activeDetail = ControlCenterDetail.None;
    private ControlCenterDetail _shownDetail = ControlCenterDetail.None;
    private bool _closing;

    // Focus draft inside Focus detail (discarded if closed without Start/Update)
    private int _draftMode;
    private int _draftMinutes = 50;

    // Track last seen prop values for parent-driven updates
    private int _lastVolumeProp = int.MinValue;
    private int _lastTextSizeProp = int.MinValue;
    private bool _lastNotificationsOnProp = true;
    private bool _lastPresentingProp;
    private ControlCenterFocusSession? _lastFocusSessionProp;
    private ControlCenterDetail _lastActiveDetailProp = ControlCenterDetail.None;

    // Tile press springs & on-tint / badge tweens
    private double _focusPressScale = 1.0, _focusPressVel, _focusPressTarget = 1.0;
    private double _notifPressScale = 1.0, _notifPressVel, _notifPressTarget = 1.0;
    private double _presentPressScale = 1.0, _presentPressVel, _presentPressTarget = 1.0;

    private double _focusOn, _focusOnStart, _focusOnTarget, _focusOnElapsed = 1.0, _focusOnDur = TintDuration;
    private double _notifOn = 1.0, _notifOnStart = 1.0, _notifOnTarget = 1.0, _notifOnElapsed = 1.0, _notifOnDur = TintDuration;
    private double _presentOn, _presentOnStart, _presentOnTarget, _presentOnElapsed = 1.0, _presentOnDur = TintDuration;

    private bool _focusTileFocusVisible, _notifTileFocusVisible, _presentTileFocusVisible;
    private readonly ButtonPressState _focusChevronState = new();
    private readonly ButtonPressState _notifChevronState = new();
    private readonly ButtonPressState _closeState = new();
    private readonly ButtonPressState _startState = new();
    private readonly ButtonPressState _endState = new();
    private readonly ButtonPressState _updateState = new();

    // Content swaps (icon blur-pop & status/description blur-roll)
    private readonly ControlCenterSwapState<SvgDocument> _focusIconSwap = new(ControlCenterSwapKind.Pop, ControlCenterIcons.Headphones);
    private readonly ControlCenterSwapState<string> _focusStatusSwap = new(ControlCenterSwapKind.Roll, "Off");
    private readonly ControlCenterSwapState<SvgDocument> _notifIconSwap = new(ControlCenterSwapKind.Pop, ArcIcons.Bell);
    private readonly ControlCenterSwapState<string> _notifStatusSwap = new(ControlCenterSwapKind.Roll, "2 of 3 channels");
    private readonly ControlCenterSwapState<SvgDocument> _presentIconSwap = new(ControlCenterSwapKind.Pop, ControlCenterIcons.Presentation);
    private readonly ControlCenterSwapState<string> _presentStatusSwap = new(ControlCenterSwapKind.Roll, "Off");
    private readonly ControlCenterSwapState<SvgDocument> _volumeIconSwap = new(ControlCenterSwapKind.Pop, ArcIcons.Volume2);
    private readonly ControlCenterSwapState<SvgDocument> _detailIconSwap = new(ControlCenterSwapKind.Pop, ControlCenterIcons.Headphones);
    private readonly ControlCenterSwapState<string> _modeDescSwap = new(ControlCenterSwapKind.Roll, "");

    private int _shownVolumeIconKind = -1;
    private string _detailTitleText = "Focus";

    // Meter animation & drag states
    private readonly MeterAnimState _volMeter = new();
    private readonly MeterAnimState _txtMeter = new();

    // Mode bar pill spring
    private double _modePillPos;
    private double _modePillVel;
    private double _modePillTarget;
    private int _modeFocusVisibleIndex = -1;

    // Dial animation & drag state
    private double _dialKnob = 50.0;
    private double _dialKnobVel;
    private double _dialKnobTarget = 50.0;
    private SpringSpec _dialSpring = ControlCenterMath.QuickSpring;
    private double _dialRaw = 50.0;
    private double _dialLastAngle;
    private bool _dialPointerDown;
    private bool _dialDragging;
    private long _dialPointerId = -1;
    private Point _dialPressStart;
    private bool _dialFocusVisible;

    // Detail morph & fade states
    private double _morph;
    private double _morphVel;
    private double _morphTarget;

    private double _bodyOpacity;
    private double _bodyStart;
    private double _bodyTarget;
    private double _bodyElapsed = 1.0;
    private double _bodyDuration = BodyEnterDuration;
    private double _bodyDelay;

    private double _scrimOpacity;
    private double _scrimStart;
    private double _scrimTarget;
    private double _scrimElapsed = 1.0;

    private double _detailFade = 1.0;
    private double _detailFadeStart = 1.0;
    private double _detailFadeTarget = 1.0;
    private double _detailFadeElapsed = 1.0;

    private Rect _sourceRect;
    private Point _iconFlightFrom;
    private Point _titleFlightFrom;

    // Channel switches & dimming
    private readonly SwitchAnimState _masterSwitch = new();
    private readonly List<SwitchAnimState> _channelSwitches = new();
    private double _channelDimOpacity = 1.0;
    private double _channelDimStart = 1.0;
    private double _channelDimTarget = 1.0;
    private double _channelDimElapsed = 1.0;

    // Layout mode
    private double _resolvedPanelWidth = ControlCenterMath.PanelWidth;
    private bool _compact;
    private bool _flush;
    private double _lastStepTime;
    private IDisposable? _animTimer;
    private IDisposable? _clockTimer;
    private bool _mounted;

    // Public properties (backwards-compatible + full TKCode.Arc API)

    /// <summary>Panel accessible name (synced with <see cref="Labels"/> when <see cref="Labels"/> is not explicitly supplied).</summary>
    public string Title { get; set; } = ControlCenterSamples.PanelName;

    /// <summary>Alert volume, 0 to 100 (default 64).</summary>
    public int Volume { get; set; } = ControlCenterSamples.Volume;

    /// <summary>Text size in percent, 85 to 130 in steps of 5 (default 100).</summary>
    public int TextSize { get; set; } = 100;

    /// <summary>Whether notifications are enabled (default true).</summary>
    public bool AreNotificationsOn { get; set; } = true;

    /// <summary>Whether presenting mode is active (default false).</summary>
    public bool IsPresenting { get; set; }

    /// <summary>Optional running focus session.</summary>
    public ControlCenterFocusSession? FocusSession { get; set; }

    /// <summary>Convenience prop to start a focus session in a named mode on initial mount (e.g. "recharge").</summary>
    public string? InitialFocusModeId { get; set; }

    /// <summary>Optional initial focus duration in minutes when <see cref="InitialFocusModeId"/> is specified.</summary>
    public int? InitialFocusMinutes { get; set; }

    /// <summary>Which detail is currently open (None, Focus, or Notifications).</summary>
    public ControlCenterDetail ActiveDetail { get; set; } = ControlCenterDetail.None;

    /// <summary>Focus modes shown in the mode bar; defaults to the 3 studio sample modes.</summary>
    public IReadOnlyList<ControlCenterFocusMode>? FocusModes { get; set; }

    /// <summary>Notification channels shown in the Notifications detail; defaults to the 3 sample channels.</summary>
    public IReadOnlyList<ControlCenterChannel>? Channels { get; set; }

    /// <summary>People always let through; pass an empty array to hide the footer row, or null for the 3 sample people.</summary>
    public IReadOnlyList<ControlCenterPerson>? People { get; set; }

    /// <summary>All strings, formats, and accessible names.</summary>
    private ControlCenterLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ControlCenterLabels Labels
    {
        get => _labelsOverride ?? ControlCenterLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Clock for session end times (defaults to <see cref="TimeProvider.System"/>).</summary>
    public TimeProvider? TimeProvider { get; set; }

    /// <summary>Optional explicit motion level override (Full, Reduced, or Off).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional explicit panel width (clamped to 360px; &lt;= 312px enters compact layout).</summary>
    public double? PanelWidth { get; set; }

    /// <summary>Optional explicit flush-layout override (drops outer border, radius, shadow, and fill).</summary>
    public bool? IsFlush { get; set; }

    /// <summary>Raised after every state change with the full <see cref="ControlCenterState"/> snapshot.</summary>
    public Action<ControlCenterState>? OnStateChanged { get; set; }

    /// <summary>Raised after every state change with both state snapshot and <see cref="ControlCenterChangeReason"/>.</summary>
    public Action<ControlCenterState, ControlCenterChangeReason>? OnStateChange { get; set; }

    /// <summary>Raised when a detail starts to open.</summary>
    public Action<ControlCenterDetail>? OnDetailOpened { get; set; }

    /// <summary>Raised when a detail starts to close.</summary>
    public Action<ControlCenterDetail>? OnDetailClosed { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for tests
    internal ControlCenterDetail CurrentShownDetail => _shownDetail;
    internal double CurrentMorphProgress => _morph;
    internal bool IsDetailClosing => _closing;
    internal int CurrentDraftMode => _draftMode;
    internal int CurrentDraftMinutes => _draftMinutes;
    internal double CurrentDialKnobMinutes => _dialKnob;
    internal double CurrentVolumeDisplayed => _volMeter.Displayed;
    internal double CurrentVolumeSwell => _volMeter.Swell;
    internal double CurrentVolumeStretch => _volMeter.Stretch;
    internal double CurrentTextSizeDisplayed => _txtMeter.Displayed;
    internal double CurrentChannelDimOpacity => _channelDimOpacity;
    internal bool IsCompactLayout => _compact;
    internal bool IsFlushLayout => _flush;

    private ControlCenterLabels EffectiveLabels =>
        _labelsOverride ?? ControlCenterLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private TimeProvider EffectiveClock => TimeProvider ?? System.TimeProvider.System;

    private ArcMotionLevel ResolveMotionLevel(bool subscribe = false)
    {
        if (MotionLevel.HasValue) return MotionLevel.Value;
        return subscribe ? ArcThemeManager.Tokens.MotionLevel : ArcThemeManager.PeekTokens().MotionLevel;
    }

    private string EffectivePanelName
    {
        get
        {
            var labels = EffectiveLabels;
            return _labelsOverride is not null
                ? labels.PanelName
                : (!string.IsNullOrEmpty(Title) ? Title : labels.PanelName);
        }
    }

    /// <summary>Returns the current snapshot of all panel controls.</summary>
    public ControlCenterState GetState()
    {
        var chMap = new Dictionary<string, bool>(_activeChannels.Count, StringComparer.Ordinal);
        for (int i = 0; i < _activeChannels.Count; i++)
        {
            var ch = _activeChannels[i];
            chMap[ch.Id] = GetChannelOn(ch);
        }
        return new ControlCenterState(
            _volume,
            _textSize,
            _notificationsOn,
            _presenting,
            _focusSession?.ModeId,
            _focusSession,
            chMap);
    }

    /// <summary>Opens Focus or Notifications detail (or closes if <see cref="ControlCenterDetail.None"/>).</summary>
    public void OpenDetail(ControlCenterDetail detail)
    {
        if (detail == ControlCenterDetail.None)
        {
            CloseDetail();
        }
        else
        {
            OpenDetailCore(detail, keyboard: false, immediate: false);
        }
    }

    /// <summary>Closes any open detail (discarding unsaved Focus edits).</summary>
    public void CloseDetail() => CloseDetailCore(keyboard: false);

    /// <summary>Starts or replaces a focus session.</summary>
    public void StartFocus(string? modeId = null, int? minutes = null)
    {
        var mode = FindMode(modeId) ?? (_activeModes.Count > 0 ? _activeModes[0] : null);
        if (mode is null) return;

        int length = ControlCenterMath.SnapMinutes(minutes ?? mode.DefaultMinutes);
        var until = ControlCenterMath.Until(EffectiveClock.GetLocalNow(), length);
        var reason = _focusSession is null ? ControlCenterChangeReason.FocusStarted : ControlCenterChangeReason.FocusUpdated;
        _focusSession = new ControlCenterFocusSession(mode.Id, length, until);
        UpdateFocusTileState(animate: _mounted);
        UpdateFocusActionVisibility();
        SyncAriaAttributes();
        RaiseStateChanged(reason);
        EnsureAnimationRunning();
    }

    /// <summary>Ends the running focus session, if any.</summary>
    public void EndFocus()
    {
        if (_focusSession is null) return;
        _focusSession = null;
        UpdateFocusTileState(animate: _mounted);
        UpdateFocusActionVisibility();
        SyncAriaAttributes();
        RaiseStateChanged(ControlCenterChangeReason.FocusEnded);
        EnsureAnimationRunning();
    }

    protected override void OnMount()
    {
        base.OnMount();
        _mounted = true;
        UpdateLayoutMetrics();
        ApplyAllVisualOverrides();
        if (_shownDetail == ControlCenterDetail.Focus && !_closing)
        {
            StartDetailClock();
        }
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        _animTimer?.Dispose();
        _animTimer = null;
        StopDetailClock();
        base.OnUnmount();
    }

    private void InitializeOrSyncProps()
    {
        _activeModes = FocusModes is { Count: > 0 } ? FocusModes : s_defaultFocusModes;
        _activeChannels = Channels ?? s_defaultChannels;
        _activePeople = People ?? s_defaultPeople;

        EnsureChannelSwitchPool(_activeChannels.Count);
        EnsureModeRefPool(_activeModes.Count);

        var labels = EffectiveLabels;

        if (!_initialized)
        {
            _initialized = true;
            _volume = Math.Clamp(Volume, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum);
            _textSize = ControlCenterMath.Snap(TextSize, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep);
            _notificationsOn = AreNotificationsOn;
            _presenting = IsPresenting;

            if (FocusSession is not null)
            {
                _focusSession = FocusSession;
            }
            else if (!string.IsNullOrEmpty(InitialFocusModeId))
            {
                var mode = FindMode(InitialFocusModeId) ?? (_activeModes.Count > 0 ? _activeModes[0] : null);
                if (mode is not null)
                {
                    int mins = ControlCenterMath.SnapMinutes(InitialFocusMinutes ?? mode.DefaultMinutes);
                    _focusSession = new ControlCenterFocusSession(mode.Id, mins, ControlCenterMath.Until(EffectiveClock.GetLocalNow(), mins));
                }
            }

            _channelStates.Clear();
            for (int i = 0; i < _activeChannels.Count; i++)
            {
                var ch = _activeChannels[i];
                _channelStates[ch.Id] = ch.DefaultOn;
                _channelSwitches[i].Progress = ch.DefaultOn ? 1.0 : 0.0;
                _channelSwitches[i].Target = ch.DefaultOn ? 1.0 : 0.0;
                _channelSwitches[i].Velocity = 0.0;
            }

            _masterSwitch.Progress = _notificationsOn ? 1.0 : 0.0;
            _masterSwitch.Target = _notificationsOn ? 1.0 : 0.0;
            _masterSwitch.Velocity = 0.0;

            _channelDimOpacity = _notificationsOn ? 1.0 : 0.45;
            _channelDimStart = _channelDimOpacity;
            _channelDimTarget = _channelDimOpacity;
            _channelDimElapsed = ChannelDimDuration;

            _volMeter.Displayed = _volume;
            _volMeter.DisplayedTarget = _volume;
            _txtMeter.Displayed = _textSize;
            _txtMeter.DisplayedTarget = _textSize;

            _focusOn = _focusSession is not null ? 1.0 : 0.0;
            _focusOnStart = _focusOn;
            _focusOnTarget = _focusOn;
            _focusOnElapsed = TintDuration;

            _notifOn = _notificationsOn ? 1.0 : 0.0;
            _notifOnStart = _notifOn;
            _notifOnTarget = _notifOn;
            _notifOnElapsed = TintDuration;

            _presentOn = _presenting ? 1.0 : 0.0;
            _presentOnStart = _presentOn;
            _presentOnTarget = _presentOn;
            _presentOnElapsed = TintDuration;

            UpdateFocusTileState(animate: false);
            UpdateNotificationsTileState(animate: false);
            UpdatePresentingTileState(animate: false);
            UpdateVolumeIconState(animate: false);

            LoadFocusDraft(animate: false);

            _lastVolumeProp = Volume;
            _lastTextSizeProp = TextSize;
            _lastNotificationsOnProp = AreNotificationsOn;
            _lastPresentingProp = IsPresenting;
            _lastFocusSessionProp = FocusSession;
            _lastActiveDetailProp = ActiveDetail;

            if (ActiveDetail != ControlCenterDetail.None)
            {
                OpenDetailCore(ActiveDetail, keyboard: false, immediate: true);
            }
        }
        else
        {
            // Sync any channels added later
            for (int i = 0; i < _activeChannels.Count; i++)
            {
                var ch = _activeChannels[i];
                if (!_channelStates.TryGetValue(ch.Id, out bool isOn))
                {
                    isOn = ch.DefaultOn;
                    _channelStates[ch.Id] = isOn;
                }
                _channelSwitches[i].Target = isOn ? 1.0 : 0.0;
                if (!_mounted)
                {
                    _channelSwitches[i].Progress = _channelSwitches[i].Target;
                }
            }

            if (Volume != _lastVolumeProp)
            {
                _lastVolumeProp = Volume;
                int clamped = Math.Clamp(Volume, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum);
                if (clamped != _volume)
                {
                    _volume = clamped;
                    SetMeterTarget(_volMeter, clamped, animate: _mounted);
                    UpdateVolumeIconState(animate: _mounted);
                }
            }

            if (TextSize != _lastTextSizeProp)
            {
                _lastTextSizeProp = TextSize;
                int snapped = ControlCenterMath.Snap(TextSize, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep);
                if (snapped != _textSize)
                {
                    _textSize = snapped;
                    SetMeterTarget(_txtMeter, snapped, animate: _mounted);
                }
            }

            if (AreNotificationsOn != _lastNotificationsOnProp)
            {
                _lastNotificationsOnProp = AreNotificationsOn;
                if (AreNotificationsOn != _notificationsOn)
                {
                    SetNotificationsOnInternal(AreNotificationsOn, animate: _mounted, notify: false);
                }
            }

            if (IsPresenting != _lastPresentingProp)
            {
                _lastPresentingProp = IsPresenting;
                if (IsPresenting != _presenting)
                {
                    SetPresentingInternal(IsPresenting, animate: _mounted, notify: false);
                }
            }

            if (!Equals(FocusSession, _lastFocusSessionProp))
            {
                _lastFocusSessionProp = FocusSession;
                _focusSession = FocusSession;
                UpdateFocusTileState(animate: _mounted);
                UpdateFocusActionVisibility();
            }

            if (ActiveDetail != _lastActiveDetailProp)
            {
                _lastActiveDetailProp = ActiveDetail;
                if (ActiveDetail == ControlCenterDetail.None)
                {
                    CloseDetailCore(keyboard: false);
                }
                else
                {
                    OpenDetailCore(ActiveDetail, keyboard: false, immediate: !_mounted);
                }
            }

            // Refresh texts in case Labels changed
            UpdateFocusTileState(animate: false);
            UpdateNotificationsTileState(animate: false);
            UpdatePresentingTileState(animate: false);
            UpdateDetailHeaderState(animate: false);
        }

        _detailTitleText = _shownDetail == ControlCenterDetail.Notifications
            ? labels.NotificationsTitle
            : labels.FocusTitle;

        UpdateLayoutMetrics();
    }

    private void EnsureChannelSwitchPool(int count)
    {
        while (_channelSwitches.Count < count)
        {
            _channelSwitches.Add(new SwitchAnimState());
        }
        if (_channelSwitches.Count > count)
        {
            _channelSwitches.RemoveRange(count, _channelSwitches.Count - count);
        }
    }

    private void EnsureModeRefPool(int count)
    {
        while (_modeBtnRefs.Count < count)
        {
            _modeBtnRefs.Add(new Ref<Element>());
        }
        if (_modeBtnRefs.Count > count)
        {
            _modeBtnRefs.RemoveRange(count, _modeBtnRefs.Count - count);
        }
    }

    private bool GetChannelOn(ControlCenterChannel ch)
        => _channelStates.TryGetValue(ch.Id, out bool on) ? on : ch.DefaultOn;

    private ControlCenterFocusMode? FindMode(string? id)
    {
        if (id is null) return null;
        for (int i = 0; i < _activeModes.Count; i++)
        {
            if (string.Equals(_activeModes[i].Id, id, StringComparison.Ordinal))
            {
                return _activeModes[i];
            }
        }
        return null;
    }

    private void UpdateLayoutMetrics()
    {
        double viewportW = Root?.RootElement?.BoundingRect is { IsFinite: true, Width: > 0f } rv ? rv.Width : double.PositiveInfinity;
        double desired = PanelWidth.HasValue ? Math.Min(ControlCenterMath.PanelWidth, Math.Max(220.0, PanelWidth.Value)) : ControlCenterMath.PanelWidth;

        if (_rootRef.Current is { } rootEl)
        {
            var r = rootEl.BoundingRect;
            if (r.IsFinite && r.Width > 40f)
            {
                desired = Math.Min(ControlCenterMath.PanelWidth, r.Width);
            }
        }

        _resolvedPanelWidth = Math.Min(ControlCenterMath.PanelWidth, Math.Min(desired, viewportW));
        _compact = viewportW <= ControlCenterMath.CompactViewport || _resolvedPanelWidth <= ControlCenterMath.CompactPanel;
        _flush = IsFlush ?? (viewportW <= ControlCenterMath.FlushViewport);
    }

    protected override Node Build()
    {
        _ = _labelsOverride is null ? ControlCenterLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var tokens = ArcThemeManager.Tokens;
        _ = ResolveMotionLevel(subscribe: true);
        InitializeOrSyncProps();

        var labels = EffectiveLabels;
        double panelW = PanelWidth.HasValue ? Math.Min(ControlCenterMath.PanelWidth, Math.Max(220.0, PanelWidth.Value)) : ControlCenterMath.PanelWidth;
        double panelH = ControlCenterMath.PanelHeight;

        double pad = _compact ? 6.0 : 10.0;
        double edge = _flush ? 0.0 : 1.0;
        double mainInset = pad + edge;
        double frameInset = 8.0 + edge;
        double gridGap = _compact ? 6.0 : 8.0;
        double focusChevRight = _compact ? 10.0 : 14.0;
        double dialSize = _compact ? 150.0 : 164.0;

        // 1. Panel Surface (ShadowFloating + SurfaceRaised + 1px Border, r=30; transparent when flush)
        var panelSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintPanelSurface(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), _flush);
        })
        {
            Ref = _panelSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        panelSurface.Attributes["aria-hidden"] = "true";

        // 2. Main Grid (Focus wide tile, Notifications & Presenting half tiles, Alert volume & Text size meters)
        var focusTileHost = BuildFocusTile(labels, focusChevRight);
        var notifTileHost = BuildNotificationsTile(labels);
        var presentTileHost = BuildPresentingTile(labels);
        var metersBlock = BuildMetersBlock(labels);

        var mainGrid = new Div
        {
            Ref = _mainRef,
            Class = "absolute grid",
            Style = FormattableString.Invariant(
                $"inset: {mainInset:0.##}px; grid-template-columns: 1fr 1fr; grid-template-rows: 84px 104px 1fr; gap: {gridGap:0.##}px;"),
            Children = [focusTileHost, notifTileHost, presentTileHost, metersBlock],
        };
        mainGrid.Attributes["data-slot"] = "arc-control-center-main";

        // 3. Scrim (SurfaceRaised at 55%, no blur, r=30 or 0 when flush)
        Color scrimColor = ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.55f);
        var scrim = new Div
        {
            Ref = _scrimRef,
            Class = "absolute inset-0",
            Style = FormattableString.Invariant(
                $"background: {ArcSpecialParts.CssColor(scrimColor)}; border-radius: {(_flush ? 0 : (int)ControlCenterMath.PanelCornerRadius)}px; opacity: {_scrimOpacity:0.###}; visibility: {(_shownDetail != ControlCenterDetail.None ? "visible" : "hidden")}; pointer-events: {(_shownDetail != ControlCenterDetail.None && !_closing ? "auto" : "none")};"),
            OnPointerDown = e =>
            {
                e.StopPropagation();
                CloseDetailCore(keyboard: false);
            },
        };
        scrim.Attributes["data-slot"] = "arc-control-center-scrim";
        scrim.Attributes["aria-hidden"] = "true";

        // 4. Detail Morph Frame (inset 8+edge, r=22, clips without stretching detail content)
        var detailFrame = BuildDetailOverlay(tokens, labels, panelW, panelH, frameInset, dialSize);

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            Class = "relative select-none text-foreground",
            Style = FormattableString.Invariant($"width: 100%; max-width: {panelW:0.##}px; height: {panelH:0.##}px;"),
            OnKeyDown = HandleRootKeyDown,
            Children = [panelSurface, mainGrid, scrim, detailFrame],
        };
        root.Attributes["aria-label"] = EffectivePanelName;
        root.Attributes["data-detail"] = _activeDetail.ToString().ToLowerInvariant();
        root.Attributes["data-compact"] = _compact ? "true" : "false";
        root.Attributes["data-flush"] = _flush ? "true" : "false";
        root.Attributes["data-focus-active"] = _focusSession is not null ? "true" : "false";
        root.Attributes["data-notifications-on"] = _notificationsOn ? "true" : "false";
        root.Attributes["data-presenting"] = _presenting ? "true" : "false";
        root.Attributes["data-volume"] = _volume.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-text-size"] = _textSize.ToString(CultureInfo.InvariantCulture);

        return ArcSpecialParts.Style(root, "arc-control-center", null, Class, Rest);
    }

    private Node BuildFocusTile(ControlCenterLabels labels, double chevronRight)
    {
        var tileSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintTile(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                wide: true, compact: _compact, onAmount: _focusOn,
                focusVisible: _focusTileFocusVisible,
                iconSwap: _focusIconSwap,
                title: CurrentFocusTitle(),
                statusSwap: _focusStatusSwap);
        })
        {
            Ref = _focusTileSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        tileSurface.Attributes["aria-hidden"] = "true";

        var tileBtn = new UIButton
        {
            Ref = _focusTileBtnRef,
            Class = "absolute inset-0 block cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = "width: 100%; height: 100%;",
            OnPointerDown = _ => SetTilePressed(0, true),
            OnPointerUp = _ => SetTilePressed(0, false),
            OnPointerLeave = _ => SetTilePressed(0, false),
            OnPointerCancel = _ => SetTilePressed(0, false),
            OnFocus = _ => { _focusTileFocusVisible = true; Invalidate(_focusTileSurfaceRef); },
            OnBlur = _ => { _focusTileFocusVisible = false; Invalidate(_focusTileSurfaceRef); },
            OnClick = _ => OnFocusTileClicked(),
            Children = [tileSurface],
        };
        tileBtn.Attributes["type"] = "button";
        tileBtn.Attributes["data-slot"] = "arc-control-center-focus";
        tileBtn.Attributes["aria-pressed"] = _focusSession is not null ? "true" : "false";
        tileBtn.Attributes["aria-label"] = $"{CurrentFocusTitle()}, {_focusStatusSwap.Current}";

        var chevSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintChevronButton(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), _focusChevronState.Hovered, _focusChevronState.FocusVisible);
        })
        {
            Ref = _focusChevronSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        chevSurface.Attributes["aria-hidden"] = "true";

        var chevronBtn = new UIButton
        {
            Ref = _focusChevronBtnRef,
            Class = "absolute cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = FormattableString.Invariant($"right: {chevronRight:0.##}px; top: 50%; margin-top: -16px; width: 32px; height: 32px;"),
            OnPointerEnter = _ => { _focusChevronState.Hovered = true; Invalidate(_focusChevronSurfaceRef); },
            OnPointerLeave = _ => { _focusChevronState.Hovered = false; Invalidate(_focusChevronSurfaceRef); },
            OnPointerDown = e => { e.StopPropagation(); _focusChevronState.PressedByKeyboard = false; },
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _focusChevronState.PressedByKeyboard = true; },
            OnFocus = _ => { _focusChevronState.FocusVisible = true; Invalidate(_focusChevronSurfaceRef); },
            OnBlur = _ => { _focusChevronState.FocusVisible = false; Invalidate(_focusChevronSurfaceRef); },
            OnClick = e =>
            {
                e.StopPropagation();
                OpenDetailCore(ControlCenterDetail.Focus, _focusChevronState.PressedByKeyboard, immediate: false);
            },
            Children = [chevSurface],
        };
        chevronBtn.Attributes["type"] = "button";
        chevronBtn.Attributes["data-slot"] = "arc-control-center-focus-chevron";
        chevronBtn.Attributes["aria-label"] = labels.FocusSettingsName;

        var host = new Div
        {
            Ref = _focusHostRef,
            Class = "relative h-full w-full",
            Style = "grid-column: 1 / span 2; grid-row: 1; transform-origin: 50% 50%;",
            Children = [tileBtn, chevronBtn],
        };
        return host;
    }

    private Node BuildNotificationsTile(ControlCenterLabels labels)
    {
        var tileSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintTile(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                wide: false, compact: _compact, onAmount: _notifOn,
                focusVisible: _notifTileFocusVisible,
                iconSwap: _notifIconSwap,
                title: labels.NotificationsTitle,
                statusSwap: _notifStatusSwap);
        })
        {
            Ref = _notifTileSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        tileSurface.Attributes["aria-hidden"] = "true";

        var tileBtn = new UIButton
        {
            Ref = _notifTileBtnRef,
            Class = "absolute inset-0 block cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = "width: 100%; height: 100%;",
            OnPointerDown = _ => SetTilePressed(1, true),
            OnPointerUp = _ => SetTilePressed(1, false),
            OnPointerLeave = _ => SetTilePressed(1, false),
            OnPointerCancel = _ => SetTilePressed(1, false),
            OnFocus = _ => { _notifTileFocusVisible = true; Invalidate(_notifTileSurfaceRef); },
            OnBlur = _ => { _notifTileFocusVisible = false; Invalidate(_notifTileSurfaceRef); },
            OnClick = _ => SetNotificationsOnInternal(!_notificationsOn, animate: true, notify: true),
            Children = [tileSurface],
        };
        tileBtn.Attributes["type"] = "button";
        tileBtn.Attributes["data-slot"] = "arc-control-center-notifications";
        tileBtn.Attributes["aria-pressed"] = _notificationsOn ? "true" : "false";
        tileBtn.Attributes["aria-label"] = $"{labels.NotificationsTitle}, {_notifStatusSwap.Current}";

        var chevSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintChevronButton(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), _notifChevronState.Hovered, _notifChevronState.FocusVisible);
        })
        {
            Ref = _notifChevronSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        chevSurface.Attributes["aria-hidden"] = "true";

        var chevronBtn = new UIButton
        {
            Ref = _notifChevronBtnRef,
            Class = "absolute cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = "right: 8px; top: 8px; width: 32px; height: 32px;",
            OnPointerEnter = _ => { _notifChevronState.Hovered = true; Invalidate(_notifChevronSurfaceRef); },
            OnPointerLeave = _ => { _notifChevronState.Hovered = false; Invalidate(_notifChevronSurfaceRef); },
            OnPointerDown = e => { e.StopPropagation(); _notifChevronState.PressedByKeyboard = false; },
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _notifChevronState.PressedByKeyboard = true; },
            OnFocus = _ => { _notifChevronState.FocusVisible = true; Invalidate(_notifChevronSurfaceRef); },
            OnBlur = _ => { _notifChevronState.FocusVisible = false; Invalidate(_notifChevronSurfaceRef); },
            OnClick = e =>
            {
                e.StopPropagation();
                OpenDetailCore(ControlCenterDetail.Notifications, _notifChevronState.PressedByKeyboard, immediate: false);
            },
            Children = [chevSurface],
        };
        chevronBtn.Attributes["type"] = "button";
        chevronBtn.Attributes["data-slot"] = "arc-control-center-notifications-chevron";
        chevronBtn.Attributes["aria-label"] = labels.ChannelSettingsName;

        return new Div
        {
            Ref = _notifHostRef,
            Class = "relative h-full w-full",
            Style = "grid-column: 1; grid-row: 2; transform-origin: 50% 50%;",
            Children = [tileBtn, chevronBtn],
        };
    }

    private Node BuildPresentingTile(ControlCenterLabels labels)
    {
        var tileSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintTile(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                wide: false, compact: _compact, onAmount: _presentOn,
                focusVisible: _presentTileFocusVisible,
                iconSwap: _presentIconSwap,
                title: labels.PresentingTitle,
                statusSwap: _presentStatusSwap);
        })
        {
            Ref = _presentTileSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        tileSurface.Attributes["aria-hidden"] = "true";

        var tileBtn = new UIButton
        {
            Ref = _presentTileBtnRef,
            Class = "absolute inset-0 block cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = "width: 100%; height: 100%;",
            OnPointerDown = _ => SetTilePressed(2, true),
            OnPointerUp = _ => SetTilePressed(2, false),
            OnPointerLeave = _ => SetTilePressed(2, false),
            OnPointerCancel = _ => SetTilePressed(2, false),
            OnFocus = _ => { _presentTileFocusVisible = true; Invalidate(_presentTileSurfaceRef); },
            OnBlur = _ => { _presentTileFocusVisible = false; Invalidate(_presentTileSurfaceRef); },
            OnClick = _ => SetPresentingInternal(!_presenting, animate: true, notify: true),
            Children = [tileSurface],
        };
        tileBtn.Attributes["type"] = "button";
        tileBtn.Attributes["data-slot"] = "arc-control-center-presenting";
        tileBtn.Attributes["aria-pressed"] = _presenting ? "true" : "false";
        tileBtn.Attributes["aria-label"] = $"{labels.PresentingTitle}, {_presentStatusSwap.Current}";

        return new Div
        {
            Ref = _presentHostRef,
            Class = "relative h-full w-full",
            Style = "grid-column: 2; grid-row: 2; transform-origin: 50% 50%;",
            Children = [tileBtn],
        };
    }

    private Node BuildMetersBlock(ControlCenterLabels labels)
    {
        // Alert volume meter
        var volHeader = new DrawingSurface(ctx =>
        {
            var lbl = labels;
            int shown = ControlCenterMath.Snap(_volMeter.Displayed, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum, 1);
            ControlCenterPainter.PaintMeterHeader(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                iconSwap: _volumeIconSwap, staticIcon: null,
                label: lbl.VolumeLabel,
                previewText: null, previewScale: 1.0,
                valueText: lbl.Percent(shown));
        })
        {
            Ref = _volHeaderSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block w-full",
            Style = "height: 20px;",
        };
        volHeader.Attributes["aria-hidden"] = "true";

        var volTrackSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintMeterTrack(
                ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(),
                _volMeter.Displayed, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum,
                _volMeter.Swell, _volMeter.Stretch, _volMeter.FocusVisible);
        })
        {
            Ref = _volTrackSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        volTrackSurface.Attributes["aria-hidden"] = "true";

        var volTrack = new Div
        {
            Ref = _volTrackRef,
            Role = Role.Slider,
            TabIndex = 0,
            Class = "relative w-full cursor-ew-resize select-none outline-none",
            Style = "height: 30px;",
            OnPointerDown = e => HandleMeterPointerDown(_volMeter, _volTrackRef, _volTrackSurfaceRef, e),
            OnPointerMove = e => HandleMeterPointerMove(_volMeter, _volTrackRef, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum, 1, isVolume: true, e),
            OnPointerUp = e => HandleMeterPointerUp(_volMeter, _volTrackRef, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum, 1, isVolume: true, e),
            OnPointerCancel = e => HandleMeterPointerCancel(_volMeter, _volTrackRef, isVolume: true, e),
            OnFocus = _ => { _volMeter.FocusVisible = true; Invalidate(_volTrackSurfaceRef); },
            OnBlur = _ => { _volMeter.FocusVisible = false; Invalidate(_volTrackSurfaceRef); },
            OnKeyDown = e => HandleMeterKeyDown(_volMeter, ControlCenterMath.VolumeMinimum, ControlCenterMath.VolumeMaximum, 1, isVolume: true, e),
            Children = [volTrackSurface],
        };
        volTrack.Attributes["data-slot"] = "arc-control-center-volume";
        volTrack.Attributes["aria-label"] = labels.VolumeLabel;
        volTrack.Attributes["aria-valuemin"] = "0";
        volTrack.Attributes["aria-valuemax"] = "100";
        volTrack.Attributes["aria-valuenow"] = _volume.ToString(CultureInfo.InvariantCulture);
        volTrack.Attributes["aria-valuetext"] = labels.Percent(_volume);

        // Text size meter
        var txtHeader = new DrawingSurface(ctx =>
        {
            var lbl = labels;
            int shown = ControlCenterMath.Snap(_txtMeter.Displayed, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep);
            ControlCenterPainter.PaintMeterHeader(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                iconSwap: null, staticIcon: ArcIcons.Type,
                label: lbl.TextSizeLabel,
                previewText: lbl.TextPreview, previewScale: _txtMeter.Displayed / 100.0,
                valueText: lbl.Percent(shown));
        })
        {
            Ref = _txtHeaderSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block w-full",
            Style = "height: 20px;",
        };
        txtHeader.Attributes["aria-hidden"] = "true";

        var txtTrackSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintMeterTrack(
                ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(),
                _txtMeter.Displayed, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum,
                _txtMeter.Swell, _txtMeter.Stretch, _txtMeter.FocusVisible);
        })
        {
            Ref = _txtTrackSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        txtTrackSurface.Attributes["aria-hidden"] = "true";

        var txtTrack = new Div
        {
            Ref = _txtTrackRef,
            Role = Role.Slider,
            TabIndex = 0,
            Class = "relative w-full cursor-ew-resize select-none outline-none",
            Style = "height: 30px;",
            OnPointerDown = e => HandleMeterPointerDown(_txtMeter, _txtTrackRef, _txtTrackSurfaceRef, e),
            OnPointerMove = e => HandleMeterPointerMove(_txtMeter, _txtTrackRef, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep, isVolume: false, e),
            OnPointerUp = e => HandleMeterPointerUp(_txtMeter, _txtTrackRef, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep, isVolume: false, e),
            OnPointerCancel = e => HandleMeterPointerCancel(_txtMeter, _txtTrackRef, isVolume: false, e),
            OnFocus = _ => { _txtMeter.FocusVisible = true; Invalidate(_txtTrackSurfaceRef); },
            OnBlur = _ => { _txtMeter.FocusVisible = false; Invalidate(_txtTrackSurfaceRef); },
            OnKeyDown = e => HandleMeterKeyDown(_txtMeter, ControlCenterMath.TextSizeMinimum, ControlCenterMath.TextSizeMaximum, ControlCenterMath.TextSizeStep, isVolume: false, e),
            Children = [txtTrackSurface],
        };
        txtTrack.Attributes["data-slot"] = "arc-control-center-text-size";
        txtTrack.Attributes["aria-label"] = labels.TextSizeLabel;
        txtTrack.Attributes["aria-valuemin"] = ControlCenterMath.TextSizeMinimum.ToString(CultureInfo.InvariantCulture);
        txtTrack.Attributes["aria-valuemax"] = ControlCenterMath.TextSizeMaximum.ToString(CultureInfo.InvariantCulture);
        txtTrack.Attributes["aria-valuenow"] = _textSize.ToString(CultureInfo.InvariantCulture);
        txtTrack.Attributes["aria-valuetext"] = labels.Percent(_textSize);

        return new Div
        {
            Class = "flex flex-col justify-center",
            Style = "grid-column: 1 / span 2; grid-row: 3; gap: 14px; padding: 4px 6px 6px 6px;",
            Children =
            [
                new Div { Class = "flex flex-col", Style = "gap: 8px;", Children = [volHeader, volTrack] },
                new Div { Class = "flex flex-col", Style = "gap: 8px;", Children = [txtHeader, txtTrack] },
            ],
        };
    }

    private Node BuildDetailOverlay(
        ArcDesignTokens tokens,
        ControlCenterLabels labels,
        double panelW,
        double panelH,
        double frameInset,
        double dialSize)
    {
        double fullW = Math.Max(0.0, panelW - frameInset * 2.0);
        double fullH = Math.Max(0.0, panelH - frameInset * 2.0);

        // Detail header: 36px active Accent badge, Display title, 32px Close button
        var detailBadgeSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintBadge(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), onAmount: 1.0, _detailIconSwap);
        })
        {
            Ref = _detailBadgeSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block h-full w-full",
        };
        detailBadgeSurface.Attributes["aria-hidden"] = "true";

        var detailBadgeWrap = new Div
        {
            Ref = _detailBadgeWrapRef,
            Style = "width: 36px; height: 36px; flex-shrink: 0;",
            Children = [detailBadgeSurface],
        };

        var detailTitleSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            var layout = ControlCenterPainter.GetText(ctx.TextEngine, _detailTitleText, display: true, (float)t.TypeSM, FontWeight.Medium, 0f, MathF.Max(20f, ctx.ContentBox.Width), tabular: true);
            layout.Paint(ctx.DrawingContext, new Point(0f, (ctx.ContentBox.Height - layout.Height) * 0.5f), new Paint(t.Foreground));
        })
        {
            Ref = _detailTitleSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block h-full w-full",
        };
        detailTitleSurface.Attributes["aria-hidden"] = "true";

        var detailTitleWrap = new Div
        {
            Ref = _detailTitleWrapRef,
            Class = "min-w-0 flex-1",
            Style = "height: 36px;",
            Children = [detailTitleSurface],
        };

        var closeSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintCloseButton(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), _closeState.Hovered, _closeState.Scale, _closeState.FocusVisible);
        })
        {
            Ref = _closeSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        closeSurface.Attributes["aria-hidden"] = "true";

        var closeBtn = new UIButton
        {
            Ref = _closeBtnRef,
            Class = "relative shrink-0 cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = FormattableString.Invariant($"width: 32px; height: 32px; opacity: {_bodyOpacity:0.###};"),
            OnPointerEnter = _ => { _closeState.Hovered = true; Invalidate(_closeSurfaceRef); },
            OnPointerLeave = _ => { _closeState.Hovered = false; SetButtonPressed(_closeState, false, 0.94); },
            OnPointerDown = _ => { _closeState.PressedByKeyboard = false; SetButtonPressed(_closeState, true, 0.94); },
            OnPointerUp = _ => SetButtonPressed(_closeState, false, 0.94),
            OnPointerCancel = _ => SetButtonPressed(_closeState, false, 0.94),
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _closeState.PressedByKeyboard = true; },
            OnFocus = _ => { _closeState.FocusVisible = true; Invalidate(_closeSurfaceRef); },
            OnBlur = _ => { _closeState.FocusVisible = false; Invalidate(_closeSurfaceRef); },
            OnClick = _ => CloseDetailCore(_closeState.PressedByKeyboard),
            Children = [closeSurface],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["data-slot"] = "arc-control-center-close";
        closeBtn.Attributes["aria-label"] = labels.Close;

        var header = new Div
        {
            Class = "flex items-center",
            Style = "height: 52px; padding: 12px 12px 4px 14px; gap: 12px; flex-shrink: 0;",
            Children = [detailBadgeWrap, detailTitleWrap, closeBtn],
        };

        var focusBody = BuildFocusBody(labels, dialSize);
        var notifBody = BuildNotificationsBody(tokens, labels);

        var bodyHost = new Div
        {
            Ref = _bodyHostRef,
            Class = "relative min-h-0 flex-1",
            Style = FormattableString.Invariant($"padding: 8px 14px 14px 14px; opacity: {_bodyOpacity:0.###};"),
            Children = [focusBody, notifBody],
        };

        var detailInner = new Div
        {
            Ref = _detailInnerRef,
            Role = Role.Dialog,
            Class = "absolute flex flex-col",
            Style = FormattableString.Invariant($"left: 0px; top: 0px; width: {fullW:0.##}px; height: {fullH:0.##}px;"),
            Children = [header, bodyHost],
        };
        detailInner.Attributes["aria-label"] = _detailTitleText;

        var frameClip = new Div
        {
            Ref = _frameClipRef,
            Class = "absolute overflow-hidden",
            Style = FormattableString.Invariant(
                $"left: 0px; top: 0px; width: {fullW:0.##}px; height: {fullH:0.##}px; background: {ArcSpecialParts.CssColor(tokens.SurfaceMuted)}; border-radius: {(int)ControlCenterMath.TileCornerRadius}px;"),
            Children = [detailInner],
        };

        bool visible = _shownDetail != ControlCenterDetail.None;
        var frameOuter = new Div
        {
            Ref = _frameOuterRef,
            Class = "absolute",
            Style = FormattableString.Invariant(
                $"inset: {frameInset:0.##}px; visibility: {(visible ? "visible" : "hidden")}; pointer-events: {(visible && !_closing ? "auto" : "none")}; opacity: 1;"),
            Children = [frameClip],
        };
        frameOuter.Attributes["data-slot"] = "arc-control-center-detail";
        frameOuter.Attributes["data-detail-kind"] = _shownDetail.ToString().ToLowerInvariant();
        return frameOuter;
    }

    private Node BuildFocusBody(ControlCenterLabels labels, double dialSize)
    {
        // Mode switch bar (36px pill well + gliding highlight pill + WAI-ARIA radiogroup)
        var modeBarSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintModeBar(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                _activeModes, _draftMode, _modePillPos, _modeFocusVisibleIndex);
        })
        {
            Ref = _modeBarSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        modeBarSurface.Attributes["aria-hidden"] = "true";

        var modeBtnNodes = new NodeList(_activeModes.Count + 1) { modeBarSurface };
        for (int i = 0; i < _activeModes.Count; i++)
        {
            int idx = i;
            var mode = _activeModes[i];
            bool selected = idx == _draftMode;
            var btn = new UIButton
            {
                Key = mode.Id,
                Ref = _modeBtnRefs[idx],
                Role = Role.Radio,
                TabIndex = selected || (_draftMode < 0 && idx == 0) ? 0 : -1,
                Class = "relative flex-1 cursor-pointer border-0 bg-transparent p-0 outline-none",
                Style = "height: 30px;",
                OnFocus = _ => { _modeFocusVisibleIndex = idx; Invalidate(_modeBarSurfaceRef); },
                OnBlur = _ => { if (_modeFocusVisibleIndex == idx) { _modeFocusVisibleIndex = -1; Invalidate(_modeBarSurfaceRef); } },
                OnClick = _ => PickFocusMode(idx, animate: true),
                OnKeyDown = e => HandleModeBarKeyDown(e),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-control-center-mode";
            btn.Attributes["data-mode-id"] = mode.Id;
            btn.Attributes["aria-label"] = mode.Label;
            btn.Attributes["aria-checked"] = selected ? "true" : "false";
            modeBtnNodes.Add(btn);
        }

        var modeBar = new Div
        {
            Ref = _modeBarRef,
            Class = "relative flex w-full items-center",
            Style = "height: 36px; padding: 3px; flex-shrink: 0;",
            Children = modeBtnNodes,
        };
        modeBar.Attributes["role"] = "radiogroup";
        modeBar.Attributes["data-slot"] = "arc-control-center-mode-bar";
        modeBar.Attributes["aria-label"] = labels.ModeGroupName;

        // Mode description (centered blur-roll swap)
        var modeDescSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            ControlCenterPainter.PaintSwapText(ctx.DrawingContext, ctx.TextEngine, _modeDescSwap, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), (float)t.TypeXS, t.TextSecondary, TextAlign.Center);
        })
        {
            Ref = _modeDescSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block w-full shrink-0",
            Style = "height: 18px;",
        };
        modeDescSurface.Attributes["data-slot"] = "arc-control-center-mode-desc";

        // Session-length circular dial
        var dialSurface = new DrawingSurface(ctx =>
        {
            var lbl = labels;
            int shownNum = ControlCenterMath.DialNumber(_dialKnob);
            var until = ControlCenterMath.Until(EffectiveClock.GetLocalNow(), shownNum);
            string untilText = lbl.Until(lbl.FormatTime(until));
            ControlCenterPainter.PaintDial(
                ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(),
                _dialKnob, lbl.MinutesUnit, untilText, _dialFocusVisible);
        })
        {
            Ref = _dialSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        dialSurface.Attributes["aria-hidden"] = "true";

        var dial = new Div
        {
            Ref = _dialRef,
            Role = Role.Slider,
            TabIndex = 0,
            Class = "relative cursor-pointer select-none outline-none",
            Style = FormattableString.Invariant($"width: {dialSize:0.##}px; height: {dialSize:0.##}px;"),
            OnPointerDown = HandleDialPointerDown,
            OnPointerMove = HandleDialPointerMove,
            OnPointerUp = HandleDialPointerUp,
            OnPointerCancel = HandleDialPointerCancel,
            OnFocus = _ => { _dialFocusVisible = true; Invalidate(_dialSurfaceRef); },
            OnBlur = _ => { _dialFocusVisible = false; Invalidate(_dialSurfaceRef); },
            OnKeyDown = HandleDialKeyDown,
            Children = [dialSurface],
        };
        dial.Attributes["data-slot"] = "arc-control-center-dial";
        dial.Attributes["aria-label"] = labels.SessionLengthName;
        dial.Attributes["aria-valuemin"] = ControlCenterMath.DialMinimum.ToString(CultureInfo.InvariantCulture);
        dial.Attributes["aria-valuemax"] = ControlCenterMath.DialMaximum.ToString(CultureInfo.InvariantCulture);
        dial.Attributes["aria-valuenow"] = _draftMinutes.ToString(CultureInfo.InvariantCulture);
        dial.Attributes["aria-valuetext"] = FormatDialValueText(_draftMinutes);

        var dialWrap = new Div
        {
            Class = "flex min-h-0 flex-1 items-center justify-center",
            Children = [dial],
        };

        // Action buttons: Start session (full width) OR End session + Update session (split)
        bool running = _focusSession is not null;

        var startSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintActionButton(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), labels.StartSession, primary: true, _startState.Scale, _startState.FocusVisible);
        })
        {
            Ref = _startSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        startSurface.Attributes["aria-hidden"] = "true";

        var startBtn = new UIButton
        {
            Ref = _startBtnRef,
            Class = "relative cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = running ? "display: none; flex: 1; height: 38px;" : "display: block; flex: 1; height: 38px;",
            OnPointerDown = _ => { _startState.PressedByKeyboard = false; SetButtonPressed(_startState, true, 0.97); },
            OnPointerUp = _ => SetButtonPressed(_startState, false, 0.97),
            OnPointerLeave = _ => SetButtonPressed(_startState, false, 0.97),
            OnPointerCancel = _ => SetButtonPressed(_startState, false, 0.97),
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _startState.PressedByKeyboard = true; },
            OnFocus = _ => { _startState.FocusVisible = true; Invalidate(_startSurfaceRef); },
            OnBlur = _ => { _startState.FocusVisible = false; Invalidate(_startSurfaceRef); },
            OnClick = _ => CommitFocusDraft(_startState.PressedByKeyboard),
            Children = [startSurface],
        };
        startBtn.Attributes["type"] = "button";
        startBtn.Attributes["data-slot"] = "arc-control-center-start";
        startBtn.Attributes["aria-label"] = labels.StartSession;

        var endSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintActionButton(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), labels.EndSession, primary: false, _endState.Scale, _endState.FocusVisible);
        })
        {
            Ref = _endSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        endSurface.Attributes["aria-hidden"] = "true";

        var endBtn = new UIButton
        {
            Ref = _endBtnRef,
            Class = "relative cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = running ? "display: block; flex: 1; height: 38px;" : "display: none; flex: 1; height: 38px;",
            OnPointerDown = _ => { _endState.PressedByKeyboard = false; SetButtonPressed(_endState, true, 0.97); },
            OnPointerUp = _ => SetButtonPressed(_endState, false, 0.97),
            OnPointerLeave = _ => SetButtonPressed(_endState, false, 0.97),
            OnPointerCancel = _ => SetButtonPressed(_endState, false, 0.97),
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _endState.PressedByKeyboard = true; },
            OnFocus = _ => { _endState.FocusVisible = true; Invalidate(_endSurfaceRef); },
            OnBlur = _ => { _endState.FocusVisible = false; Invalidate(_endSurfaceRef); },
            OnClick = _ =>
            {
                bool kb = _endState.PressedByKeyboard;
                EndFocus();
                CloseDetailCore(kb);
            },
            Children = [endSurface],
        };
        endBtn.Attributes["type"] = "button";
        endBtn.Attributes["data-slot"] = "arc-control-center-end";
        endBtn.Attributes["aria-label"] = labels.EndSession;

        var updateSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintActionButton(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), labels.UpdateSession, primary: true, _updateState.Scale, _updateState.FocusVisible);
        })
        {
            Ref = _updateSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        updateSurface.Attributes["aria-hidden"] = "true";

        var updateBtn = new UIButton
        {
            Ref = _updateBtnRef,
            Class = "relative cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = running ? "display: block; flex: 1; height: 38px;" : "display: none; flex: 1; height: 38px;",
            OnPointerDown = _ => { _updateState.PressedByKeyboard = false; SetButtonPressed(_updateState, true, 0.97); },
            OnPointerUp = _ => SetButtonPressed(_updateState, false, 0.97),
            OnPointerLeave = _ => SetButtonPressed(_updateState, false, 0.97),
            OnPointerCancel = _ => SetButtonPressed(_updateState, false, 0.97),
            OnKeyDown = e => { if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space) _updateState.PressedByKeyboard = true; },
            OnFocus = _ => { _updateState.FocusVisible = true; Invalidate(_updateSurfaceRef); },
            OnBlur = _ => { _updateState.FocusVisible = false; Invalidate(_updateSurfaceRef); },
            OnClick = _ => CommitFocusDraft(_updateState.PressedByKeyboard),
            Children = [updateSurface],
        };
        updateBtn.Attributes["type"] = "button";
        updateBtn.Attributes["data-slot"] = "arc-control-center-update";
        updateBtn.Attributes["aria-label"] = labels.UpdateSession;

        var actions = new Div
        {
            Class = "flex w-full shrink-0 items-center",
            Style = "height: 38px; gap: 8px;",
            Children = [startBtn, endBtn, updateBtn],
        };

        bool isFocusShown = _shownDetail == ControlCenterDetail.Focus;
        return new Div
        {
            Ref = _focusBodyRef,
            Class = "flex h-full w-full flex-col",
            Style = isFocusShown ? "display: flex; gap: 10px;" : "display: none; gap: 10px;",
            Children = [modeBar, modeDescSurface, dialWrap, actions],
        };
    }

    private Node BuildNotificationsBody(ArcDesignTokens tokens, ControlCenterLabels labels)
    {
        var masterSwitchNode = BuildCustomSwitch(
            _masterSwitch,
            labels.AllNotifications,
            "arc-control-center-all-switch",
            _notificationsOn,
            () => SetNotificationsOnInternal(!_notificationsOn, animate: true, notify: true));

        var masterRow = BuildSwitchRow(labels.AllNotifications, labels.AllNotificationsDescription, masterSwitchNode);

        var channelNodes = new NodeList(_activeChannels.Count);
        for (int i = 0; i < _activeChannels.Count; i++)
        {
            int idx = i;
            var ch = _activeChannels[i];
            bool isOn = GetChannelOn(ch);
            var swNode = BuildCustomSwitch(
                _channelSwitches[idx],
                ch.Label,
                $"arc-control-center-channel-{ch.Id}",
                isOn,
                () => ToggleChannel(idx));
            swNode.Attributes["data-channel-id"] = ch.Id;
            channelNodes.Add(BuildSwitchRow(ch.Label, ch.Description, swNode));
        }

        var channelList = new Div
        {
            Ref = _channelListRef,
            Class = "flex flex-col",
            Style = FormattableString.Invariant($"opacity: {_channelDimOpacity:0.###};"),
            Children = channelNodes,
        };
        channelList.Attributes["data-slot"] = "arc-control-center-channel-list";
        channelList.Attributes["data-dimmed"] = !_notificationsOn ? "true" : "false";

        var channelScroller = new Div
        {
            Class = "min-h-0 flex-1 overflow-y-auto",
            Style = FormattableString.Invariant($"border-top: 1px solid {ArcSpecialParts.CssColor(tokens.Border)}; padding-top: 4px;"),
            Children = [channelList],
        };

        // People footer row (hidden when _activePeople.Count == 0)
        int peopleCount = _activePeople.Count;
        float avatarsWidth = peopleCount == 0 ? 0f : 28f + 20f * (peopleCount - 1);
        var avatarsSurface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintPeopleAvatars(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), _activePeople);
        })
        {
            Ref = _peopleAvatarsSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none block shrink-0",
            Style = FormattableString.Invariant($"width: {avatarsWidth:0.##}px; height: 28px;"),
        };
        avatarsSurface.Attributes["aria-hidden"] = "true";

        var firstNames = new string[peopleCount];
        for (int i = 0; i < peopleCount; i++)
        {
            firstNames[i] = ControlCenterMath.FirstName(_activePeople[i].Name);
        }
        string sentence = labels.PeopleSentence(firstNames);

        var peopleText = new UIText(sentence)
        {
            Class = "min-w-0 flex-1 text-secondary",
            Style = "font-size: 12px; line-height: 16px; overflow: hidden;",
        };
        peopleText.Attributes["data-slot"] = "arc-control-center-people-text";

        var peopleRow = new Div
        {
            Ref = _peopleRowRef,
            Class = "flex shrink-0 items-center",
            Style = peopleCount > 0
                ? FormattableString.Invariant($"display: flex; border-top: 1px solid {ArcSpecialParts.CssColor(tokens.Border)}; padding-top: 10px; margin-top: 10px; gap: 10px;")
                : "display: none;",
            Children = [avatarsSurface, peopleText],
        };
        peopleRow.Attributes["data-slot"] = "arc-control-center-people";

        bool isNotifShown = _shownDetail == ControlCenterDetail.Notifications;
        return new Div
        {
            Ref = _notifBodyRef,
            Class = "flex h-full w-full flex-col",
            Style = isNotifShown ? "display: flex;" : "display: none;",
            Children = [masterRow, channelScroller, peopleRow],
        };
    }

    private static Node BuildSwitchRow(string label, string? description, Node switchNode)
    {
        var textCol = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col justify-center",
            Children =
            [
                new UIText(label) { Class = "truncate text-foreground", Style = "font-size: 14px; line-height: 18px;" },
            ],
        };
        if (!string.IsNullOrEmpty(description))
        {
            textCol.Children.Add(new UIText(description)
            {
                Class = "truncate text-secondary",
                Style = "font-size: 12px; line-height: 16px;",
            });
        }

        return new Div
        {
            Class = "flex items-center justify-between",
            Style = "gap: 12px; padding: 7px 0px;",
            Children = [textCol, switchNode],
        };
    }

    private UIButton BuildCustomSwitch(SwitchAnimState sw, string accessibleName, string slot, bool isChecked, Action onToggle)
    {
        var surface = new DrawingSurface(ctx =>
        {
            ControlCenterPainter.PaintSwitch(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), sw.Progress, sw.Hovered, sw.FocusVisible);
        })
        {
            Ref = sw.SurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Ref = sw.ButtonRef,
            Role = Role.Switch,
            Class = "relative shrink-0 cursor-pointer border-0 bg-transparent p-0 outline-none",
            Style = "width: 42px; height: 24px;",
            OnPointerEnter = _ => { sw.Hovered = true; Invalidate(sw.SurfaceRef); },
            OnPointerLeave = _ => { sw.Hovered = false; Invalidate(sw.SurfaceRef); },
            OnFocus = _ => { sw.FocusVisible = true; Invalidate(sw.SurfaceRef); },
            OnBlur = _ => { sw.FocusVisible = false; Invalidate(sw.SurfaceRef); },
            OnClick = _ => onToggle(),
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["aria-label"] = accessibleName;
        btn.Attributes["aria-checked"] = isChecked ? "true" : "false";
        btn.Attributes["data-state"] = isChecked ? "checked" : "unchecked";
        return btn;
    }

    // -------------------------------------------------------------------------
    // State updates, tiles & swaps
    // -------------------------------------------------------------------------

    private string CurrentFocusTitle()
    {
        var labels = EffectiveLabels;
        if (_focusSession is null) return labels.FocusTitle;
        return FindMode(_focusSession.ModeId)?.Label ?? labels.FocusTitle;
    }

    private void OnFocusTileClicked()
    {
        if (_focusSession is null)
        {
            StartFocus();
        }
        else
        {
            EndFocus();
        }
    }

    private void SetNotificationsOnInternal(bool on, bool animate, bool notify)
    {
        if (_notificationsOn == on) return;
        _notificationsOn = on;
        UpdateNotificationsTileState(animate);

        var motion = ResolveMotionLevel();
        _masterSwitch.Target = on ? 1.0 : 0.0;
        if (!animate || motion != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _masterSwitch.Progress = _masterSwitch.Target;
            _masterSwitch.Velocity = 0.0;
            Invalidate(_masterSwitch.SurfaceRef);
        }

        double targetDim = on ? 1.0 : 0.45;
        StartTween(ref _channelDimOpacity, ref _channelDimStart, ref _channelDimTarget, ref _channelDimElapsed, targetDim, ChannelDimDuration, animate && motion == ArcMotionLevel.Full);
        if (_channelListRef.Current is { } cl)
        {
            cl.SetAttributeOverride("data-dimmed", !on ? "true" : "false");
            cl.SetStyleOverride("opacity", FormattableString.Invariant($"{_channelDimOpacity:0.###}"));
        }

        if (_shownDetail == ControlCenterDetail.Notifications)
        {
            UpdateDetailHeaderState(animate);
        }

        SyncAriaAttributes();
        if (notify)
        {
            RaiseStateChanged(ControlCenterChangeReason.NotificationsToggled);
        }
        EnsureAnimationRunning();
    }

    private void SetPresentingInternal(bool on, bool animate, bool notify)
    {
        if (_presenting == on) return;
        _presenting = on;
        UpdatePresentingTileState(animate);
        SyncAriaAttributes();
        if (notify)
        {
            RaiseStateChanged(ControlCenterChangeReason.PresentingToggled);
        }
        EnsureAnimationRunning();
    }

    private void ToggleChannel(int index)
    {
        if (index < 0 || index >= _activeChannels.Count) return;
        var ch = _activeChannels[index];
        bool next = !GetChannelOn(ch);
        _channelStates[ch.Id] = next;

        var sw = _channelSwitches[index];
        sw.Target = next ? 1.0 : 0.0;
        if (ResolveMotionLevel() != ArcMotionLevel.Full || Root?.Clock is null)
        {
            sw.Progress = sw.Target;
            sw.Velocity = 0.0;
            Invalidate(sw.SurfaceRef);
        }
        if (sw.ButtonRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-checked", next ? "true" : "false");
            btn.SetAttributeOverride("data-state", next ? "checked" : "unchecked");
        }

        UpdateNotificationsTileState(animate: true);
        SyncAriaAttributes();
        RaiseStateChanged(ControlCenterChangeReason.ChannelToggled);
        EnsureAnimationRunning();
    }

    private void UpdateFocusTileState(bool animate)
    {
        var labels = EffectiveLabels;
        var motion = ResolveMotionLevel();
        bool on = _focusSession is not null;
        var mode = _focusSession is { } s ? FindMode(s.ModeId) : null;

        double tintDur = motion == ArcMotionLevel.Reduced ? TintReducedDuration : TintDuration;
        _focusOnDur = tintDur;
        StartTween(ref _focusOn, ref _focusOnStart, ref _focusOnTarget, ref _focusOnElapsed, on ? 1.0 : 0.0, tintDur, animate && motion != ArcMotionLevel.Off);

        string status = _focusSession is null
            ? labels.Off
            : labels.Until(labels.FormatTime(_focusSession.Until));
        var icon = _focusSession is null
            ? ControlCenterIcons.Headphones
            : (mode?.Icon ?? ControlCenterIcons.Headphones);

        _focusStatusSwap.Set(status, animate, motion);
        _focusIconSwap.Set(icon, animate, motion);
        Invalidate(_focusTileSurfaceRef);
    }

    private void UpdateNotificationsTileState(bool animate)
    {
        var labels = EffectiveLabels;
        var motion = ResolveMotionLevel();
        bool on = _notificationsOn;

        double tintDur = motion == ArcMotionLevel.Reduced ? TintReducedDuration : TintDuration;
        _notifOnDur = tintDur;
        StartTween(ref _notifOn, ref _notifOnStart, ref _notifOnTarget, ref _notifOnElapsed, on ? 1.0 : 0.0, tintDur, animate && motion != ArcMotionLevel.Off);

        int countOn = 0;
        for (int i = 0; i < _activeChannels.Count; i++)
        {
            if (GetChannelOn(_activeChannels[i])) countOn++;
        }
        string status = on ? labels.ChannelCount(countOn, _activeChannels.Count) : labels.NotificationsPaused;
        var icon = on ? ArcIcons.Bell : ArcIcons.BellOff;

        _notifStatusSwap.Set(status, animate, motion);
        _notifIconSwap.Set(icon, animate, motion);
        Invalidate(_notifTileSurfaceRef);
    }

    private void UpdatePresentingTileState(bool animate)
    {
        var labels = EffectiveLabels;
        var motion = ResolveMotionLevel();
        bool on = _presenting;

        double tintDur = motion == ArcMotionLevel.Reduced ? TintReducedDuration : TintDuration;
        _presentOnDur = tintDur;
        StartTween(ref _presentOn, ref _presentOnStart, ref _presentOnTarget, ref _presentOnElapsed, on ? 1.0 : 0.0, tintDur, animate && motion != ArcMotionLevel.Off);

        string status = on ? labels.PresentingOn : labels.Off;
        _presentStatusSwap.Set(status, animate, motion);
        _presentIconSwap.Jump(ControlCenterIcons.Presentation);
        Invalidate(_presentTileSurfaceRef);
    }

    private void UpdateVolumeIconState(bool animate)
    {
        int kind = _volume <= 0 ? 0 : _volume < 50 ? 1 : 2;
        if (kind == _shownVolumeIconKind) return;
        _shownVolumeIconKind = kind;
        _volumeIconSwap.Set(ControlCenterIcons.Volume(_volume), animate, ResolveMotionLevel());
        Invalidate(_volHeaderSurfaceRef);
    }

    private void SetTilePressed(int tileIndex, bool pressed)
    {
        bool full = ResolveMotionLevel() == ArcMotionLevel.Full && Root?.Clock is not null;
        double target = pressed && full ? 0.975 : 1.0;
        switch (tileIndex)
        {
            case 0:
                _focusPressTarget = target;
                if (!full) { _focusPressScale = 1.0; _focusPressVel = 0.0; }
                break;
            case 1:
                _notifPressTarget = target;
                if (!full) { _notifPressScale = 1.0; _notifPressVel = 0.0; }
                break;
            default:
                _presentPressTarget = target;
                if (!full) { _presentPressScale = 1.0; _presentPressVel = 0.0; }
                break;
        }
        EnsureAnimationRunning();
    }

    private void SetButtonPressed(ButtonPressState btn, bool pressed, double pressedScale)
    {
        btn.Pressed = pressed;
        bool full = ResolveMotionLevel() == ArcMotionLevel.Full && Root?.Clock is not null;
        double target = pressed && full ? pressedScale : 1.0;
        StartTween(ref btn.Scale, ref btn.Start, ref btn.Target, ref btn.Elapsed, target, ButtonPressDuration, full);
        EnsureAnimationRunning();
    }

    // -------------------------------------------------------------------------
    // Meters interaction (drag 1:1, tap-to-jump, swell 1.18, edge stretch 6px)
    // -------------------------------------------------------------------------

    private void SetMeterTarget(MeterAnimState meter, double value, bool animate)
    {
        meter.DisplayedTarget = value;
        if (!animate || ResolveMotionLevel() != ArcMotionLevel.Full || Root?.Clock is null)
        {
            meter.Displayed = value;
            meter.DisplayedVel = 0.0;
            InvalidateMeters();
        }
        else
        {
            EnsureAnimationRunning();
        }
    }

    private void SetMeterHeld(MeterAnimState meter, bool held)
    {
        meter.Held = held;
        bool full = ResolveMotionLevel() == ArcMotionLevel.Full && Root?.Clock is not null;
        meter.SwellTarget = held && full ? ControlCenterMath.MeterSwell : 1.0;
        if (!full)
        {
            meter.Swell = 1.0;
            meter.SwellVel = 0.0;
            InvalidateMeters();
        }
        else
        {
            EnsureAnimationRunning();
        }
    }

    private void HandleMeterPointerDown(MeterAnimState meter, Ref<Element> trackRef, Ref<Element> surfaceRef, PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        meter.PointerDown = true;
        meter.Dragging = false;
        meter.PointerId = e.PointerId;
        meter.PressStart = e.Position;
        meter.GrabValue = meter.Displayed;
        meter.DisplayedVel = 0.0;
        meter.DisplayedTarget = meter.Displayed;
        trackRef.Current?.SetPointerCapture(e.PointerId);
        SetMeterHeld(meter, true);
        Invalidate(surfaceRef);
    }

    private void HandleMeterPointerMove(
        MeterAnimState meter,
        Ref<Element> trackRef,
        int min,
        int max,
        int step,
        bool isVolume,
        PointerEvent e)
    {
        if (!meter.PointerDown || e.PointerId != meter.PointerId) return;
        double dx = e.Position.X - meter.PressStart.X;
        double dy = e.Position.Y - meter.PressStart.Y;

        if (!meter.Dragging)
        {
            if (Math.Abs(dx) >= 3.0 && Math.Abs(dx) >= Math.Abs(dy))
            {
                meter.Dragging = true;
            }
            else if (Math.Abs(dy) > 3.0 && Math.Abs(dy) > Math.Abs(dx))
            {
                return;
            }
            else
            {
                return;
            }
        }

        double width = GetElementWidth(trackRef, _resolvedPanelWidth - 34.0);
        double raw = ControlCenterMath.MeterDragValue(meter.GrabValue, dx, width, min, max);
        double range = max - min;
        double clamped = Math.Clamp(raw, min, max);
        double overflowPx = range <= 0.0 ? 0.0 : (raw - clamped) / range * width;

        meter.Stretch = ControlCenterMath.MeterStretch(overflowPx);
        meter.StretchTarget = meter.Stretch;
        meter.StretchVel = 0.0;
        meter.Displayed = clamped;
        meter.DisplayedTarget = clamped;
        meter.DisplayedVel = 0.0;

        int snapped = ControlCenterMath.Snap(clamped, min, max, step);
        CommitMeterValue(isVolume, snapped);
        InvalidateMeters();
    }

    private void HandleMeterPointerUp(
        MeterAnimState meter,
        Ref<Element> trackRef,
        int min,
        int max,
        int step,
        bool isVolume,
        PointerEvent e)
    {
        if (!meter.PointerDown || e.PointerId != meter.PointerId) return;
        meter.PointerDown = false;
        trackRef.Current?.ReleasePointerCapture(e.PointerId);
        SetMeterHeld(meter, false);

        if (meter.Dragging)
        {
            meter.Dragging = false;
            meter.StretchTarget = 0.0;
            int committed = isVolume ? _volume : _textSize;
            SetMeterTarget(meter, committed, animate: true);
            if (ResolveMotionLevel() != ArcMotionLevel.Full || Root?.Clock is null)
            {
                meter.Stretch = 0.0;
                meter.StretchVel = 0.0;
                InvalidateMeters();
            }
            else
            {
                EnsureAnimationRunning();
            }
            return;
        }

        // Tap-to-jump (moved <= 3px on both axes)
        double dx = e.Position.X - meter.PressStart.X;
        double dy = e.Position.Y - meter.PressStart.Y;
        if (Math.Abs(dx) <= 3.0 && Math.Abs(dy) <= 3.0 && trackRef.Current is { } el)
        {
            var rect = GetFiniteRect(el);
            if (rect.Width > 1f)
            {
                double localX = e.Position.X - rect.Left;
                double val = ControlCenterMath.MeterValueAt(localX, rect.Width, min, max);
                int snapped = ControlCenterMath.Snap(val, min, max, step);
                CommitMeterValue(isVolume, snapped);
                SetMeterTarget(meter, snapped, animate: true);
            }
        }
    }

    private void HandleMeterPointerCancel(MeterAnimState meter, Ref<Element> trackRef, bool isVolume, PointerEvent e)
    {
        if (!meter.PointerDown || e.PointerId != meter.PointerId) return;
        meter.PointerDown = false;
        meter.Dragging = false;
        trackRef.Current?.ReleasePointerCapture(e.PointerId);
        SetMeterHeld(meter, false);
        meter.StretchTarget = 0.0;
        SetMeterTarget(meter, isVolume ? _volume : _textSize, animate: true);
    }

    private void HandleMeterKeyDown(MeterAnimState meter, int min, int max, int step, bool isVolume, KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        int current = isVolume ? _volume : _textSize;
        if (ControlCenterMath.MeterKey(current, e.PhysicalKey, min, max, step) is not { } next) return;

        e.PreventDefault();
        e.StopPropagation();
        CommitMeterValue(isVolume, next);
        SetMeterTarget(meter, next, animate: true);
    }

    private void CommitMeterValue(bool isVolume, int next)
    {
        if (isVolume)
        {
            if (next == _volume) return;
            _volume = next;
            UpdateVolumeIconState(animate: true);
            SyncAriaAttributes();
            RaiseStateChanged(ControlCenterChangeReason.VolumeChanged);
        }
        else
        {
            if (next == _textSize) return;
            _textSize = next;
            SyncAriaAttributes();
            RaiseStateChanged(ControlCenterChangeReason.TextSizeChanged);
        }
    }

    private void InvalidateMeters()
    {
        Invalidate(_volHeaderSurfaceRef);
        Invalidate(_volTrackSurfaceRef);
        Invalidate(_txtHeaderSurfaceRef);
        Invalidate(_txtTrackSurfaceRef);
    }

    // -------------------------------------------------------------------------
    // Detail morph, shared-element flight, Focus & Notifications details
    // -------------------------------------------------------------------------

    private void OpenDetailCore(ControlCenterDetail detail, bool keyboard, bool immediate)
    {
        if (detail == ControlCenterDetail.None) return;
        if (_shownDetail == detail && !_closing) return;

        bool resume = _shownDetail == detail && _closing;
        if (_shownDetail != ControlCenterDetail.None && !resume)
        {
            FinishClose();
        }

        _closing = false;
        _shownDetail = detail;
        _activeDetail = detail;

        if (!resume && detail == ControlCenterDetail.Focus)
        {
            LoadFocusDraft(animate: false);
            if (_mounted) StartDetailClock();
        }

        UpdateDetailHeaderState(animate: false);
        MeasureSourceAndFlight(detail);

        var motion = ResolveMotionLevel();
        bool animate = !immediate && _mounted && Root?.Clock is not null && motion != ArcMotionLevel.Off;

        _detailFade = 1.0;
        _detailFadeStart = 1.0;
        _detailFadeTarget = 1.0;
        _detailFadeElapsed = 1.0;

        if (!animate)
        {
            _morph = 1.0;
            _morphVel = 0.0;
            _morphTarget = 1.0;
            _bodyOpacity = 1.0;
            _bodyStart = 1.0;
            _bodyTarget = 1.0;
            _bodyElapsed = BodyEnterDuration;
            _bodyDelay = 0.0;
            _scrimOpacity = 1.0;
            _scrimStart = 1.0;
            _scrimTarget = 1.0;
            _scrimElapsed = ScrimDuration;
        }
        else if (motion == ArcMotionLevel.Full)
        {
            if (!resume)
            {
                _morph = 0.0;
                _morphVel = 0.0;
                _bodyOpacity = 0.0;
            }
            _morphTarget = 1.0;
            _bodyStart = _bodyOpacity;
            _bodyTarget = 1.0;
            _bodyElapsed = 0.0;
            _bodyDuration = BodyEnterDuration;
            _bodyDelay = resume ? 0.0 : BodyEnterDelay;
            StartTween(ref _scrimOpacity, ref _scrimStart, ref _scrimTarget, ref _scrimElapsed, 1.0, ScrimDuration, true);
        }
        else // Reduced: no morph travel; fade in place
        {
            _morph = 1.0;
            _morphVel = 0.0;
            _morphTarget = 1.0;
            _bodyStart = 0.0;
            _bodyOpacity = 0.0;
            _bodyTarget = 1.0;
            _bodyElapsed = 0.0;
            _bodyDuration = BodyReducedDuration;
            _bodyDelay = 0.0;
            StartTween(ref _scrimOpacity, ref _scrimStart, ref _scrimTarget, ref _scrimElapsed, 1.0, ScrimDuration, true);
        }

        ApplyDetailVisibilityAndInert(open: true);
        ApplyMorphVisuals();
        SyncAriaAttributes();

        if (_mounted && !immediate)
        {
            _closeBtnRef.Current?.Focus();
            _closeState.FocusVisible = keyboard;
            Invalidate(_closeSurfaceRef);
            OnDetailOpened?.Invoke(detail);
        }

        if (animate)
        {
            EnsureAnimationRunning();
        }
    }

    private void CloseDetailCore(bool keyboard)
    {
        if (_shownDetail == ControlCenterDetail.None || _closing) return;

        var closingDetail = _shownDetail;
        _closing = true;
        _activeDetail = ControlCenterDetail.None;
        StopDetailClock();

        var motion = ResolveMotionLevel();
        bool hasClock = _mounted && Root?.Clock is not null;

        ApplyDetailVisibilityAndInert(open: false);
        SyncAriaAttributes();

        if (!hasClock || motion == ArcMotionLevel.Off)
        {
            FinishClose();
        }
        else if (motion == ArcMotionLevel.Full)
        {
            StartTween(ref _scrimOpacity, ref _scrimStart, ref _scrimTarget, ref _scrimElapsed, 0.0, ScrimDuration, true);
            _bodyStart = _bodyOpacity;
            _bodyTarget = 0.0;
            _bodyElapsed = 0.0;
            _bodyDuration = BodyExitDuration;
            _bodyDelay = 0.0;
            _morphTarget = 0.0;
            EnsureAnimationRunning();
        }
        else // Reduced: restore source tile immediately, fade detail in place over 150ms
        {
            GetSourceHostRef(closingDetail).Current?.SetStyleOverride("opacity", null);
            StartTween(ref _scrimOpacity, ref _scrimStart, ref _scrimTarget, ref _scrimElapsed, 0.0, ScrimDuration, true);
            StartTween(ref _detailFade, ref _detailFadeStart, ref _detailFadeTarget, ref _detailFadeElapsed, 0.0, BodyReducedDuration, true);
            EnsureAnimationRunning();
        }

        if (_mounted)
        {
            var chevron = closingDetail == ControlCenterDetail.Focus ? _focusChevronBtnRef.Current : _notifChevronBtnRef.Current;
            chevron?.Focus();
            if (closingDetail == ControlCenterDetail.Focus)
            {
                _focusChevronState.FocusVisible = keyboard;
                Invalidate(_focusChevronSurfaceRef);
            }
            else
            {
                _notifChevronState.FocusVisible = keyboard;
                Invalidate(_notifChevronSurfaceRef);
            }
            OnDetailClosed?.Invoke(closingDetail);
        }
    }

    private void FinishClose()
    {
        var prev = _shownDetail;
        _closing = false;
        _shownDetail = ControlCenterDetail.None;
        _morph = 0.0;
        _morphVel = 0.0;
        _morphTarget = 0.0;
        _scrimOpacity = 0.0;
        _scrimStart = 0.0;
        _scrimTarget = 0.0;
        _scrimElapsed = ScrimDuration;
        _bodyOpacity = 0.0;
        _bodyStart = 0.0;
        _bodyTarget = 0.0;
        _bodyElapsed = BodyEnterDuration;
        _detailFade = 1.0;

        if (prev != ControlCenterDetail.None)
        {
            GetSourceHostRef(prev).Current?.SetStyleOverride("opacity", null);
        }
        _focusHostRef.Current?.SetStyleOverride("opacity", null);
        _notifHostRef.Current?.SetStyleOverride("opacity", null);

        if (_scrimRef.Current is { } scrimEl)
        {
            scrimEl.SetStyleOverride("visibility", "hidden");
            scrimEl.SetStyleOverride("opacity", "0");
            scrimEl.SetStyleOverride("pointer-events", "none");
        }
        if (_frameOuterRef.Current is { } outerEl)
        {
            outerEl.SetStyleOverride("visibility", "hidden");
            outerEl.SetStyleOverride("pointer-events", "none");
            outerEl.SetStyleOverride("opacity", "1");
            outerEl.SetAttributeOverride("data-detail-kind", "none");
        }
        _detailBadgeWrapRef.Current?.SetStyleOverride("transform", null);
        _detailTitleWrapRef.Current?.SetStyleOverride("transform", null);
    }

    private Ref<Element> GetSourceHostRef(ControlCenterDetail detail)
        => detail == ControlCenterDetail.Focus ? _focusHostRef : _notifHostRef;

    private void MeasureSourceAndFlight(ControlCenterDetail detail)
    {
        double pad = _compact ? 6.0 : 10.0;
        double edge = _flush ? 0.0 : 1.0;
        double mainInset = pad + edge;
        double frameInset = 8.0 + edge;
        double gridGap = _compact ? 6.0 : 8.0;
        double innerW = Math.Max(100.0, _resolvedPanelWidth - mainInset * 2.0);

        double ox = mainInset - frameInset;
        double oy = mainInset - frameInset;

        if (detail == ControlCenterDetail.Focus)
        {
            _sourceRect = new Rect((float)ox, (float)oy, (float)innerW, 84f);
        }
        else
        {
            double halfW = Math.Max(40.0, (innerW - gridGap) * 0.5);
            _sourceRect = new Rect((float)ox, (float)(oy + 84.0 + gridGap), (float)halfW, 104f);
        }

        // Refine from live bounding rects when laid out
        if (_frameOuterRef.Current is { } frameEl && GetSourceHostRef(detail).Current is { } srcEl)
        {
            var fRect = GetFiniteRect(frameEl);
            var sRect = GetFiniteRect(srcEl);
            if (fRect.Width > 10f && sRect.Width > 10f)
            {
                _sourceRect = new Rect(sRect.Left - fRect.Left, sRect.Top - fRect.Top, sRect.Width, sRect.Height);
            }
        }

        float padLeft = _compact ? 10f : 14f;
        float padTop = _compact ? 10f : 12f;
        float padBottom = _compact ? 10f : 12f;

        // Detail header badge is at (14, 12), detail title center is at (62, 12 + 18 = 30)
        const float detailBadgeX = 14f;
        const float detailBadgeY = 12f;
        const float detailTitleX = 62f;
        const float detailTitleTopY = 12f;

        if (detail == ControlCenterDetail.Focus)
        {
            float srcBadgeX = _sourceRect.Left + padLeft;
            float srcBadgeY = _sourceRect.Top + (84f - 36f) * 0.5f;
            float srcTitleX = srcBadgeX + 36f + 12f;
            float srcTitleTopY = _sourceRect.Top + 16f;
            _iconFlightFrom = new Point(srcBadgeX - detailBadgeX, srcBadgeY - detailBadgeY);
            _titleFlightFrom = new Point(srcTitleX - detailTitleX, srcTitleTopY - detailTitleTopY);
        }
        else
        {
            float srcBadgeX = _sourceRect.Left + padLeft;
            float srcBadgeY = _sourceRect.Top + padTop;
            float srcTitleX = srcBadgeX;
            float srcTitleTopY = _sourceRect.Top + _sourceRect.Height - padBottom - 36f;
            _iconFlightFrom = new Point(srcBadgeX - detailBadgeX, srcBadgeY - detailBadgeY);
            _titleFlightFrom = new Point(srcTitleX - detailTitleX, srcTitleTopY - detailTitleTopY);
        }
    }

    private void ApplyDetailVisibilityAndInert(bool open)
    {
        if (_mainRef.Current is { } mainEl)
        {
            mainEl.SetStyleOverride("pointer-events", open ? "none" : "auto");
            mainEl.SetAttributeOverride("aria-hidden", open ? "true" : null);
        }

        string tab = open ? "-1" : "0";
        _focusTileBtnRef.Current?.SetAttributeOverride("tabindex", tab);
        _focusChevronBtnRef.Current?.SetAttributeOverride("tabindex", tab);
        _notifTileBtnRef.Current?.SetAttributeOverride("tabindex", tab);
        _notifChevronBtnRef.Current?.SetAttributeOverride("tabindex", tab);
        _presentTileBtnRef.Current?.SetAttributeOverride("tabindex", tab);
        _volTrackRef.Current?.SetAttributeOverride("tabindex", tab);
        _txtTrackRef.Current?.SetAttributeOverride("tabindex", tab);

        if (_focusBodyRef.Current is { } fb)
        {
            fb.SetStyleOverride("display", _shownDetail == ControlCenterDetail.Focus ? "flex" : "none");
        }
        if (_notifBodyRef.Current is { } nb)
        {
            nb.SetStyleOverride("display", _shownDetail == ControlCenterDetail.Notifications ? "flex" : "none");
        }
        if (_frameOuterRef.Current is { } outerEl)
        {
            outerEl.SetStyleOverride("visibility", _shownDetail != ControlCenterDetail.None ? "visible" : "hidden");
            outerEl.SetStyleOverride("pointer-events", open ? "auto" : "none");
            outerEl.SetAttributeOverride("data-detail-kind", _shownDetail.ToString().ToLowerInvariant());
        }
        if (_scrimRef.Current is { } scrimEl)
        {
            scrimEl.SetStyleOverride("visibility", _shownDetail != ControlCenterDetail.None ? "visible" : "hidden");
            scrimEl.SetStyleOverride("pointer-events", open ? "auto" : "none");
        }
        UpdateFocusActionVisibility();
    }

    private void ApplyMorphVisuals()
    {
        if (_shownDetail == ControlCenterDetail.None) return;

        double edge = _flush ? 0.0 : 1.0;
        double frameInset = 8.0 + edge;
        double fullW = Math.Max(0.0, _resolvedPanelWidth - frameInset * 2.0);
        double fullH = Math.Max(0.0, ControlCenterMath.PanelHeight - frameInset * 2.0);

        if (_frameOuterRef.Current is { } fEl)
        {
            var r = GetFiniteRect(fEl);
            if (r.Width > 10f && r.Height > 10f)
            {
                fullW = r.Width;
                fullH = r.Height;
            }
        }

        double p = _morph;
        double x, y, w, h;
        if (p >= 0.9999 || fullW <= 0.0)
        {
            x = 0.0;
            y = 0.0;
            w = fullW;
            h = fullH;
        }
        else
        {
            x = _sourceRect.Left + (0.0 - _sourceRect.Left) * p;
            y = _sourceRect.Top + (0.0 - _sourceRect.Top) * p;
            w = Math.Max(0.0, _sourceRect.Width + (fullW - _sourceRect.Width) * p);
            h = Math.Max(0.0, _sourceRect.Height + (fullH - _sourceRect.Height) * p);
        }

        double radius = Math.Min(ControlCenterMath.TileCornerRadius, Math.Min(w, h) * 0.5);

        if (_frameClipRef.Current is { } clipEl)
        {
            clipEl.SetStyleOverride("left", FormattableString.Invariant($"{x:0.##}px"));
            clipEl.SetStyleOverride("top", FormattableString.Invariant($"{y:0.##}px"));
            clipEl.SetStyleOverride("width", FormattableString.Invariant($"{w:0.##}px"));
            clipEl.SetStyleOverride("height", FormattableString.Invariant($"{h:0.##}px"));
            clipEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{radius:0.##}px"));
        }

        if (_detailInnerRef.Current is { } innerEl)
        {
            innerEl.SetStyleOverride("left", FormattableString.Invariant($"{-x:0.##}px"));
            innerEl.SetStyleOverride("top", FormattableString.Invariant($"{-y:0.##}px"));
            innerEl.SetStyleOverride("width", FormattableString.Invariant($"{fullW:0.##}px"));
            innerEl.SetStyleOverride("height", FormattableString.Invariant($"{fullH:0.##}px"));
        }

        // Shared badge & title flight
        double inv = 1.0 - p;
        if (_detailBadgeWrapRef.Current is { } badgeEl)
        {
            badgeEl.SetStyleOverride("transform", Math.Abs(inv) > 0.0005
                ? FormattableString.Invariant($"translate({_iconFlightFrom.X * inv:0.##}px, {_iconFlightFrom.Y * inv:0.##}px)")
                : null);
        }
        if (_detailTitleWrapRef.Current is { } titleEl)
        {
            titleEl.SetStyleOverride("transform", Math.Abs(inv) > 0.0005
                ? FormattableString.Invariant($"translate({_titleFlightFrom.X * inv:0.##}px, {_titleFlightFrom.Y * inv:0.##}px)")
                : null);
        }

        // Body & close opacity
        string bodyOpStr = FormattableString.Invariant($"{Math.Clamp(_bodyOpacity, 0.0, 1.0):0.###}");
        _bodyHostRef.Current?.SetStyleOverride("opacity", bodyOpStr);
        _closeBtnRef.Current?.SetStyleOverride("opacity", bodyOpStr);

        // Scrim opacity
        _scrimRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(_scrimOpacity, 0.0, 1.0):0.###}"));

        // Crossfade on close vs hidden source tile on open
        var srcHost = GetSourceHostRef(_shownDetail).Current;
        if (_closing && ResolveMotionLevel() == ArcMotionLevel.Full)
        {
            var (tileOp, detailOp) = ControlCenterMath.CloseCrossfade(1.0 - p);
            srcHost?.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(tileOp, 0.0, 1.0):0.###}"));
            _frameOuterRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(detailOp, 0.0, 1.0):0.###}"));
        }
        else if (_closing)
        {
            srcHost?.SetStyleOverride("opacity", "1");
            _frameOuterRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(_detailFade, 0.0, 1.0):0.###}"));
        }
        else
        {
            srcHost?.SetStyleOverride("opacity", "0");
            _frameOuterRef.Current?.SetStyleOverride("opacity", "1");
        }
    }

    private void UpdateDetailHeaderState(bool animate)
    {
        var labels = EffectiveLabels;
        var motion = ResolveMotionLevel();
        if (_shownDetail == ControlCenterDetail.Notifications)
        {
            _detailTitleText = labels.NotificationsTitle;
            _detailIconSwap.Set(_notificationsOn ? ArcIcons.Bell : ArcIcons.BellOff, animate, motion);
        }
        else
        {
            _detailTitleText = labels.FocusTitle;
            var mode = _draftMode >= 0 && _draftMode < _activeModes.Count ? _activeModes[_draftMode] : null;
            _detailIconSwap.Set(mode?.Icon ?? ControlCenterIcons.Headphones, animate, motion);
        }
        _detailInnerRef.Current?.SetAttributeOverride("aria-label", _detailTitleText);
        Invalidate(_detailTitleSurfaceRef);
        Invalidate(_detailBadgeSurfaceRef);
    }

    private void LoadFocusDraft(bool animate)
    {
        int index = 0;
        int minutes = _activeModes.Count > 0 ? _activeModes[0].DefaultMinutes : 30;
        if (_focusSession is { } session)
        {
            for (int i = 0; i < _activeModes.Count; i++)
            {
                if (string.Equals(_activeModes[i].Id, session.ModeId, StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }
            minutes = session.Minutes;
        }

        _draftMode = _activeModes.Count == 0 ? -1 : index;
        _draftMinutes = ControlCenterMath.SnapMinutes(minutes);
        _modePillPos = Math.Max(0, _draftMode);
        _modePillTarget = _modePillPos;
        _modePillVel = 0.0;

        _dialKnob = _draftMinutes;
        _dialKnobTarget = _draftMinutes;
        _dialKnobVel = 0.0;
        _dialRaw = _draftMinutes;

        string desc = _draftMode >= 0 && _draftMode < _activeModes.Count ? _activeModes[_draftMode].Description : "";
        _modeDescSwap.Set(desc, animate, ResolveMotionLevel());

        UpdateModeButtonsAria();
        UpdateFocusActionVisibility();
        UpdateDetailHeaderState(animate: false);
        UpdateDialAria();

        Invalidate(_modeBarSurfaceRef);
        Invalidate(_modeDescSurfaceRef);
        Invalidate(_dialSurfaceRef);
    }

    private void PickFocusMode(int index, bool animate)
    {
        if (index < 0 || index >= _activeModes.Count || index == _draftMode) return;
        _draftMode = index;
        var mode = _activeModes[index];
        _draftMinutes = ControlCenterMath.SnapMinutes(mode.DefaultMinutes);

        bool full = animate && ResolveMotionLevel() == ArcMotionLevel.Full && Root?.Clock is not null;
        _modePillTarget = index;
        if (!full)
        {
            _modePillPos = index;
            _modePillVel = 0.0;
        }

        _dialKnobTarget = _draftMinutes;
        _dialRaw = _draftMinutes;
        _dialSpring = ControlCenterMath.QuickSpring;
        if (!full)
        {
            _dialKnob = _draftMinutes;
            _dialKnobVel = 0.0;
        }

        _modeDescSwap.Set(mode.Description, animate, ResolveMotionLevel());
        UpdateModeButtonsAria();
        UpdateDetailHeaderState(animate);
        UpdateDialAria();

        Invalidate(_modeBarSurfaceRef);
        Invalidate(_modeDescSurfaceRef);
        Invalidate(_dialSurfaceRef);
        EnsureAnimationRunning();
    }

    private void UpdateModeButtonsAria()
    {
        for (int i = 0; i < _modeBtnRefs.Count; i++)
        {
            if (_modeBtnRefs[i].Current is { } el)
            {
                bool sel = i == _draftMode;
                el.SetAttributeOverride("aria-checked", sel ? "true" : "false");
                el.SetAttributeOverride("tabindex", sel || (_draftMode < 0 && i == 0) ? "0" : "-1");
            }
        }
    }

    private void UpdateFocusActionVisibility()
    {
        bool running = _focusSession is not null;
        _startBtnRef.Current?.SetStyleOverride("display", running ? "none" : "block");
        _endBtnRef.Current?.SetStyleOverride("display", running ? "block" : "none");
        _updateBtnRef.Current?.SetStyleOverride("display", running ? "block" : "none");
    }

    private void CommitFocusDraft(bool keyboard)
    {
        if (_draftMode >= 0 && _draftMode < _activeModes.Count)
        {
            StartFocus(_activeModes[_draftMode].Id, _draftMinutes);
        }
        CloseDetailCore(keyboard);
    }

    private void HandleModeBarKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None || _activeModes.Count == 0) return;
        int current = Math.Max(0, _draftMode);
        int next;
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowRight or PhysicalKey.ArrowDown:
                next = (current + 1) % _activeModes.Count;
                break;
            case PhysicalKey.ArrowLeft or PhysicalKey.ArrowUp:
                next = (current - 1 + _activeModes.Count) % _activeModes.Count;
                break;
            case PhysicalKey.Home:
                next = 0;
                break;
            case PhysicalKey.End:
                next = _activeModes.Count - 1;
                break;
            default:
                return;
        }

        e.PreventDefault();
        e.StopPropagation();
        _modeFocusVisibleIndex = next;
        _modeBtnRefs[next].Current?.Focus();
        PickFocusMode(next, animate: true);
    }

    // -------------------------------------------------------------------------
    // Circular Dial interaction (relative drag, angle unwrapping, rubber-band)
    // -------------------------------------------------------------------------

    private void HandleDialPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        _dialPointerDown = true;
        _dialDragging = false;
        _dialPointerId = e.PointerId;
        _dialPressStart = e.Position;
        _dialKnobVel = 0.0;
        _dialKnobTarget = _dialKnob;
        _dialRaw = _dialKnob;

        if (_dialRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            var rect = GetFiniteRect(el);
            var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
            _dialLastAngle = ControlCenterMath.AngleOf(local, new Point(rect.Width * 0.5f, rect.Height * 0.5f));
        }
    }

    private void HandleDialPointerMove(PointerEvent e)
    {
        if (!_dialPointerDown || e.PointerId != _dialPointerId || _dialRef.Current is not { } el) return;
        if (!_dialDragging)
        {
            double dx = e.Position.X - _dialPressStart.X;
            double dy = e.Position.Y - _dialPressStart.Y;
            if (dx * dx + dy * dy < 4.0) return; // 2px threshold
            _dialDragging = true;
        }

        var rect = GetFiniteRect(el);
        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        double angle = ControlCenterMath.AngleOf(local, new Point(rect.Width * 0.5f, rect.Height * 0.5f));
        _dialRaw += ControlCenterMath.AngleDelta(_dialLastAngle, angle) / ControlCenterMath.DegreesPerMinute;
        _dialLastAngle = angle;

        _dialKnob = ControlCenterMath.DialKnobMinutes(_dialRaw);
        _dialKnobTarget = _dialKnob;
        _dialKnobVel = 0.0;

        int snapped = ControlCenterMath.SnapMinutes(_dialRaw);
        if (snapped != _draftMinutes)
        {
            _draftMinutes = snapped;
            UpdateDialAria();
        }
        Invalidate(_dialSurfaceRef);
    }

    private void HandleDialPointerUp(PointerEvent e)
    {
        if (!_dialPointerDown || e.PointerId != _dialPointerId) return;
        _dialPointerDown = false;
        _dialRef.Current?.ReleasePointerCapture(e.PointerId);

        if (!_dialDragging) return;
        _dialDragging = false;

        int target = ControlCenterMath.SnapMinutes(_dialRaw);
        _draftMinutes = target;
        UpdateDialAria();

        bool inside = _dialRaw >= ControlCenterMath.DialMinimum && _dialRaw <= ControlCenterMath.DialMaximum;
        _dialSpring = inside ? ControlCenterMath.QuickSpring : ControlCenterMath.LayoutSpring;
        _dialKnobTarget = target;
        if (ResolveMotionLevel() != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _dialKnob = target;
            _dialKnobVel = 0.0;
            Invalidate(_dialSurfaceRef);
        }
        else
        {
            EnsureAnimationRunning();
        }
    }

    private void HandleDialPointerCancel(PointerEvent e)
    {
        if (!_dialPointerDown || e.PointerId != _dialPointerId) return;
        _dialPointerDown = false;
        _dialDragging = false;
        _dialRef.Current?.ReleasePointerCapture(e.PointerId);
        _dialKnobTarget = _draftMinutes;
        _dialSpring = ControlCenterMath.LayoutSpring;
        EnsureAnimationRunning();
    }

    private void HandleDialKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        if (ControlCenterMath.DialKey(_draftMinutes, e.PhysicalKey) is not { } next) return;

        e.PreventDefault();
        e.StopPropagation();
        _draftMinutes = next;
        _dialRaw = next;
        _dialKnobTarget = next;
        _dialSpring = ControlCenterMath.QuickSpring;
        UpdateDialAria();

        if (ResolveMotionLevel() != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _dialKnob = next;
            _dialKnobVel = 0.0;
            Invalidate(_dialSurfaceRef);
        }
        else
        {
            EnsureAnimationRunning();
        }
    }

    private string FormatDialValueText(int minutes)
    {
        var labels = EffectiveLabels;
        var until = ControlCenterMath.Until(EffectiveClock.GetLocalNow(), minutes);
        return labels.DialValueText(minutes, labels.FormatTime(until));
    }

    private void UpdateDialAria()
    {
        if (_dialRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-valuenow", _draftMinutes.ToString(CultureInfo.InvariantCulture));
            el.SetAttributeOverride("aria-valuetext", FormatDialValueText(_draftMinutes));
        }
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape && _shownDetail != ControlCenterDetail.None && !_closing)
        {
            e.PreventDefault();
            e.StopPropagation();
            CloseDetailCore(keyboard: true);
        }
    }

    // -------------------------------------------------------------------------
    // 60fps Clock Animation Loop (ZERO DOM rebuilds)
    // -------------------------------------------------------------------------

    private void StartDetailClock()
    {
        StopDetailClock();
        if (Root?.Clock is null) return;
        _clockTimer = Root.Clock.Schedule(TimeSpan.FromSeconds(5), OnDetailClockTick);
    }

    private void OnDetailClockTick()
    {
        _clockTimer = null;
        if (!_mounted || _shownDetail != ControlCenterDetail.Focus || _closing) return;
        UpdateDialAria();
        Invalidate(_dialSurfaceRef);
        StartDetailClock();
    }

    private void StopDetailClock()
    {
        _clockTimer?.Dispose();
        _clockTimer = null;
    }

    private static void StartTween(ref double value, ref double start, ref double target, ref double elapsed, double nextTarget, double duration, bool animate)
    {
        if (!animate || duration <= 0.0)
        {
            value = nextTarget;
            start = nextTarget;
            target = nextTarget;
            elapsed = duration;
            return;
        }
        start = value;
        target = nextTarget;
        elapsed = 0.0;
    }

    private static bool StepTween(ref double value, double start, double target, ref double elapsed, double duration, double dt, Func<double, double> ease)
    {
        if (elapsed >= duration)
        {
            value = target;
            return false;
        }
        elapsed = Math.Min(duration, elapsed + dt);
        double u = Math.Clamp(elapsed / duration, 0.0, 1.0);
        value = start + (target - start) * ease(u);
        if (elapsed >= duration)
        {
            value = target;
            return false;
        }
        return true;
    }

    private void EnsureAnimationRunning()
    {
        if (!_mounted || Root?.Clock is null) return;
        if (_animTimer is not null) return;
        _lastStepTime = Root.Clock.Now.TotalSeconds;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), StepFrame);
    }

    private void StepFrame()
    {
        _animTimer = null;
        if (!_mounted || Root?.Clock is null) return;

        double now = Root.Clock.Now.TotalSeconds;
        double dt = Math.Clamp(now - _lastStepTime, 0.001, 0.05);
        _lastStepTime = now;

        bool anyActive = false;
        bool focusTileDirty = false;
        bool notifTileDirty = false;
        bool presentTileDirty = false;
        bool metersDirty = false;
        bool morphDirty = false;
        bool dialDirty = false;
        bool modeBarDirty = false;
        bool modeDescDirty = false;
        bool detailHeaderDirty = false;

        // 1. Tile press springs
        if (StepTilePress(ref _focusPressScale, ref _focusPressVel, _focusPressTarget, dt, _focusHostRef)) anyActive = true;
        if (StepTilePress(ref _notifPressScale, ref _notifPressVel, _notifPressTarget, dt, _notifHostRef)) anyActive = true;
        if (StepTilePress(ref _presentPressScale, ref _presentPressVel, _presentPressTarget, dt, _presentHostRef)) anyActive = true;

        // 2. Tile on-tint & badge color tweens
        if (StepTween(ref _focusOn, _focusOnStart, _focusOnTarget, ref _focusOnElapsed, _focusOnDur, dt, ControlCenterMath.EaseStandard)) { anyActive = true; focusTileDirty = true; }
        else if (Math.Abs(_focusOn - _focusOnTarget) > 0.0001) { _focusOn = _focusOnTarget; focusTileDirty = true; }

        if (StepTween(ref _notifOn, _notifOnStart, _notifOnTarget, ref _notifOnElapsed, _notifOnDur, dt, ControlCenterMath.EaseStandard)) { anyActive = true; notifTileDirty = true; }
        else if (Math.Abs(_notifOn - _notifOnTarget) > 0.0001) { _notifOn = _notifOnTarget; notifTileDirty = true; }

        if (StepTween(ref _presentOn, _presentOnStart, _presentOnTarget, ref _presentOnElapsed, _presentOnDur, dt, ControlCenterMath.EaseStandard)) { anyActive = true; presentTileDirty = true; }
        else if (Math.Abs(_presentOn - _presentOnTarget) > 0.0001) { _presentOn = _presentOnTarget; presentTileDirty = true; }

        // 3. Content swaps (blur-pop & blur-roll)
        if (_focusIconSwap.IsAnimating) { if (_focusIconSwap.Step(dt)) anyActive = true; focusTileDirty = true; }
        if (_focusStatusSwap.IsAnimating) { if (_focusStatusSwap.Step(dt)) anyActive = true; focusTileDirty = true; }
        if (_notifIconSwap.IsAnimating) { if (_notifIconSwap.Step(dt)) anyActive = true; notifTileDirty = true; }
        if (_notifStatusSwap.IsAnimating) { if (_notifStatusSwap.Step(dt)) anyActive = true; notifTileDirty = true; }
        if (_presentStatusSwap.IsAnimating) { if (_presentStatusSwap.Step(dt)) anyActive = true; presentTileDirty = true; }
        if (_volumeIconSwap.IsAnimating) { if (_volumeIconSwap.Step(dt)) anyActive = true; metersDirty = true; }
        if (_detailIconSwap.IsAnimating) { if (_detailIconSwap.Step(dt)) anyActive = true; detailHeaderDirty = true; }
        if (_modeDescSwap.IsAnimating) { if (_modeDescSwap.Step(dt)) anyActive = true; modeDescDirty = true; }

        // 4. Meters (displayed value, swell, stretch)
        if (StepMeter(_volMeter, dt)) { anyActive = true; metersDirty = true; }
        if (StepMeter(_txtMeter, dt)) { anyActive = true; metersDirty = true; }

        // 5. Mode pill glide spring
        if (Math.Abs(_modePillPos - _modePillTarget) > 0.0005 || Math.Abs(_modePillVel) > 0.005)
        {
            if (ArcSpecialParts.StepSpring(ref _modePillPos, ref _modePillVel, _modePillTarget, dt, ControlCenterMath.LayoutSpring))
            {
                anyActive = true;
            }
            modeBarDirty = true;
        }

        // 6. Dial knob spring
        if (!_dialDragging && (Math.Abs(_dialKnob - _dialKnobTarget) > 0.002 || Math.Abs(_dialKnobVel) > 0.01))
        {
            if (ArcSpecialParts.StepSpring(ref _dialKnob, ref _dialKnobVel, _dialKnobTarget, dt, _dialSpring))
            {
                anyActive = true;
            }
            dialDirty = true;
        }

        // 7. Switches
        if (StepSwitch(_masterSwitch, dt)) anyActive = true;
        for (int i = 0; i < _channelSwitches.Count; i++)
        {
            if (StepSwitch(_channelSwitches[i], dt)) anyActive = true;
        }

        // 8. Channel list dimming
        if (_channelDimElapsed < ChannelDimDuration)
        {
            if (StepTween(ref _channelDimOpacity, _channelDimStart, _channelDimTarget, ref _channelDimElapsed, ChannelDimDuration, dt, ControlCenterMath.EaseStandard))
            {
                anyActive = true;
            }
            _channelListRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{_channelDimOpacity:0.###}"));
        }

        // 9. Action & close button press scales
        if (StepButtonPress(_closeState, dt, _closeSurfaceRef)) anyActive = true;
        if (StepButtonPress(_startState, dt, _startSurfaceRef)) anyActive = true;
        if (StepButtonPress(_endState, dt, _endSurfaceRef)) anyActive = true;
        if (StepButtonPress(_updateState, dt, _updateSurfaceRef)) anyActive = true;

        // 10. Detail morph, scrim, body fade, close completion
        if (_shownDetail != ControlCenterDetail.None)
        {
            bool morphMoving = Math.Abs(_morph - _morphTarget) > 0.0005 || Math.Abs(_morphVel) > 0.005;
            if (morphMoving)
            {
                if (ArcSpecialParts.StepSpring(ref _morph, ref _morphVel, _morphTarget, dt, ControlCenterMath.LayoutSpring))
                {
                    anyActive = true;
                }
                morphDirty = true;
            }

            if (_scrimElapsed < ScrimDuration)
            {
                if (StepTween(ref _scrimOpacity, _scrimStart, _scrimTarget, ref _scrimElapsed, ScrimDuration, dt, ControlCenterMath.EaseOut))
                {
                    anyActive = true;
                }
                morphDirty = true;
            }

            if (_bodyDelay > 0.0)
            {
                _bodyDelay = Math.Max(0.0, _bodyDelay - dt);
                anyActive = true;
                morphDirty = true;
            }
            else if (_bodyElapsed < _bodyDuration)
            {
                var ease = _closing ? (Func<double, double>)ControlCenterMath.EaseOut : ControlCenterMath.EaseEnter;
                if (StepTween(ref _bodyOpacity, _bodyStart, _bodyTarget, ref _bodyElapsed, _bodyDuration, dt, ease))
                {
                    anyActive = true;
                }
                morphDirty = true;
            }

            if (_closing && ResolveMotionLevel() != ArcMotionLevel.Full)
            {
                if (_detailFadeElapsed < BodyReducedDuration)
                {
                    if (StepTween(ref _detailFade, _detailFadeStart, _detailFadeTarget, ref _detailFadeElapsed, BodyReducedDuration, dt, ControlCenterMath.EaseOut))
                    {
                        anyActive = true;
                    }
                    morphDirty = true;
                }
                else
                {
                    FinishClose();
                    morphDirty = false;
                }
            }
            else if (_closing && !morphMoving && Math.Abs(_morph) < 0.002)
            {
                FinishClose();
                morphDirty = false;
            }
        }

        if (focusTileDirty) Invalidate(_focusTileSurfaceRef);
        if (notifTileDirty) Invalidate(_notifTileSurfaceRef);
        if (presentTileDirty) Invalidate(_presentTileSurfaceRef);
        if (metersDirty) InvalidateMeters();
        if (modeBarDirty) Invalidate(_modeBarSurfaceRef);
        if (modeDescDirty) Invalidate(_modeDescSurfaceRef);
        if (dialDirty) Invalidate(_dialSurfaceRef);
        if (detailHeaderDirty) Invalidate(_detailBadgeSurfaceRef);
        if (morphDirty) ApplyMorphVisuals();

        if (anyActive)
        {
            ScheduleTick();
        }
    }

    private static bool StepTilePress(ref double scale, ref double vel, double target, double dt, Ref<Element> hostRef)
    {
        if (Math.Abs(scale - target) <= 0.0005 && Math.Abs(vel) <= 0.005)
        {
            if (Math.Abs(scale - target) > 0.0)
            {
                scale = target;
                vel = 0.0;
                hostRef.Current?.SetStyleOverride("transform", Math.Abs(scale - 1.0) > 0.0005 ? FormattableString.Invariant($"scale({scale:0.####})") : null);
            }
            return false;
        }
        bool active = ArcSpecialParts.StepSpring(ref scale, ref vel, target, dt, ControlCenterMath.LayoutSpring);
        hostRef.Current?.SetStyleOverride("transform", Math.Abs(scale - 1.0) > 0.0005 ? FormattableString.Invariant($"scale({scale:0.####})") : null);
        return active;
    }

    private static bool StepMeter(MeterAnimState m, double dt)
    {
        bool active = false;
        if (!m.Dragging && (Math.Abs(m.Displayed - m.DisplayedTarget) > 0.005 || Math.Abs(m.DisplayedVel) > 0.02))
        {
            if (ArcSpecialParts.StepSpring(ref m.Displayed, ref m.DisplayedVel, m.DisplayedTarget, dt, ControlCenterMath.QuickSpring))
            {
                active = true;
            }
            else
            {
                m.Displayed = m.DisplayedTarget;
            }
        }

        if (Math.Abs(m.Swell - m.SwellTarget) > 0.0005 || Math.Abs(m.SwellVel) > 0.005)
        {
            if (ArcSpecialParts.StepSpring(ref m.Swell, ref m.SwellVel, m.SwellTarget, dt, ControlCenterMath.QuickSpring))
            {
                active = true;
            }
            else
            {
                m.Swell = m.SwellTarget;
            }
        }

        if (!m.Dragging && (Math.Abs(m.Stretch - m.StretchTarget) > 0.005 || Math.Abs(m.StretchVel) > 0.02))
        {
            if (ArcSpecialParts.StepSpring(ref m.Stretch, ref m.StretchVel, m.StretchTarget, dt, ControlCenterMath.LayoutSpring))
            {
                active = true;
            }
            else
            {
                m.Stretch = m.StretchTarget;
            }
        }

        return active;
    }

    private static bool StepSwitch(SwitchAnimState sw, double dt)
    {
        if (Math.Abs(sw.Progress - sw.Target) <= 0.001 && Math.Abs(sw.Velocity) <= 0.005)
        {
            if (Math.Abs(sw.Progress - sw.Target) > 0.0)
            {
                sw.Progress = sw.Target;
                sw.Velocity = 0.0;
                Invalidate(sw.SurfaceRef);
            }
            return false;
        }
        bool active = ArcSpecialParts.StepSpring(ref sw.Progress, ref sw.Velocity, sw.Target, dt, ControlCenterMath.QuickSpring);
        Invalidate(sw.SurfaceRef);
        return active;
    }

    private static bool StepButtonPress(ButtonPressState btn, double dt, Ref<Element> surfaceRef)
    {
        if (btn.Elapsed >= ButtonPressDuration) return false;
        bool active = StepTween(ref btn.Scale, btn.Start, btn.Target, ref btn.Elapsed, ButtonPressDuration, dt, ControlCenterMath.EaseStandard);
        Invalidate(surfaceRef);
        return active;
    }

    private void ApplyAllVisualOverrides()
    {
        SyncAriaAttributes();
        if (_shownDetail != ControlCenterDetail.None)
        {
            ApplyDetailVisibilityAndInert(open: !_closing);
            ApplyMorphVisuals();
        }
        Invalidate(_panelSurfaceRef);
        Invalidate(_focusTileSurfaceRef);
        Invalidate(_notifTileSurfaceRef);
        Invalidate(_presentTileSurfaceRef);
        InvalidateMeters();
    }

    private void SyncAriaAttributes()
    {
        var labels = EffectiveLabels;
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-detail", _activeDetail.ToString().ToLowerInvariant());
            rootEl.SetAttributeOverride("data-compact", _compact ? "true" : "false");
            rootEl.SetAttributeOverride("data-flush", _flush ? "true" : "false");
            rootEl.SetAttributeOverride("data-focus-active", _focusSession is not null ? "true" : "false");
            rootEl.SetAttributeOverride("data-notifications-on", _notificationsOn ? "true" : "false");
            rootEl.SetAttributeOverride("data-presenting", _presenting ? "true" : "false");
            rootEl.SetAttributeOverride("data-volume", _volume.ToString(CultureInfo.InvariantCulture));
            rootEl.SetAttributeOverride("data-text-size", _textSize.ToString(CultureInfo.InvariantCulture));
        }

        if (_focusTileBtnRef.Current is { } ft)
        {
            ft.SetAttributeOverride("aria-pressed", _focusSession is not null ? "true" : "false");
            ft.SetAttributeOverride("aria-label", $"{CurrentFocusTitle()}, {_focusStatusSwap.Current}");
        }
        if (_notifTileBtnRef.Current is { } nt)
        {
            nt.SetAttributeOverride("aria-pressed", _notificationsOn ? "true" : "false");
            nt.SetAttributeOverride("aria-label", $"{labels.NotificationsTitle}, {_notifStatusSwap.Current}");
        }
        if (_presentTileBtnRef.Current is { } pt)
        {
            pt.SetAttributeOverride("aria-pressed", _presenting ? "true" : "false");
            pt.SetAttributeOverride("aria-label", $"{labels.PresentingTitle}, {_presentStatusSwap.Current}");
        }
        if (_volTrackRef.Current is { } vt)
        {
            vt.SetAttributeOverride("aria-valuenow", _volume.ToString(CultureInfo.InvariantCulture));
            vt.SetAttributeOverride("aria-valuetext", labels.Percent(_volume));
        }
        if (_txtTrackRef.Current is { } tt)
        {
            tt.SetAttributeOverride("aria-valuenow", _textSize.ToString(CultureInfo.InvariantCulture));
            tt.SetAttributeOverride("aria-valuetext", labels.Percent(_textSize));
        }
        if (_masterSwitch.ButtonRef.Current is { } ms)
        {
            ms.SetAttributeOverride("aria-checked", _notificationsOn ? "true" : "false");
            ms.SetAttributeOverride("data-state", _notificationsOn ? "checked" : "unchecked");
        }
    }

    private void RaiseStateChanged(ControlCenterChangeReason reason)
    {
        if (OnStateChanged is null && OnStateChange is null) return;
        var state = GetState();
        OnStateChanged?.Invoke(state);
        OnStateChange?.Invoke(state, reason);
    }

    private static Rect GetFiniteRect(Element el)
    {
        var r = el.BoundingRect;
        if (!r.IsFinite || r.Width <= 0f || r.Height <= 0f)
        {
            r = el.GetBoundingClientRect();
        }
        return r;
    }

    private static void Invalidate(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private static double GetElementWidth(Ref<Element> r, double fallback)
    {
        if (r.Current is { } el)
        {
            var rect = GetFiniteRect(el);
            if (rect.IsFinite && rect.Width > 1f) return rect.Width;
        }
        return Math.Max(1.0, fallback);
    }
}
