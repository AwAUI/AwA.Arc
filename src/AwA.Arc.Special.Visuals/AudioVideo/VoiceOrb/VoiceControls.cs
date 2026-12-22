using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// The call bar of a voice conversation matching official Arc <c>VoiceControls</c> 1:1:
/// a 50 px tall rounded pill (<c>Surface</c>, 1 px <c>Border</c>, <c>ShadowResting</c>) showing
/// "Start voice chat" before a session, and a 40 px mute toggle, tabular <c>m:ss</c> elapsed clock,
/// and 40 px red end button during a session. Animates smoothly with official Arc springs
/// (<c>StartSpring</c> k=122 c=20.5, <c>EndSpring</c> ω=10.6 ζ=0.90) via style overrides with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class VoiceControls : Component
{
    /// <summary>The width spring when the session starts (k=122, c=20.5: ω≈11.0, ζ≈0.93).</summary>
    internal static readonly SpringSpec StartSpring = SpringSpec.FromPhysical(122, 20.5);

    /// <summary>The width spring when the session ends (ω=10.6, ζ=0.90).</summary>
    internal static readonly SpringSpec EndSpring = SpringSpec.FromPhysical(10.6 * 10.6, 2.0 * 0.9 * 10.6);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly State<bool> _active = new(false);
    private readonly State<bool> _muted = new(false);
    private readonly Ref<Element> _pillRef = new();
    private readonly Ref<Element> _idleGroupRef = new();
    private readonly Ref<Element> _liveGroupRef = new();

    private bool _hasMounted;
    private bool _lastActive;
    private double _animTime;
    private double _width;
    private double _widthVel;
    private double _targetWidth;
    private double _swapProgress = 1.0;
    private IDisposable? _timer;

    /// <summary>Optional controlled active state.</summary>
    public bool? IsActive { get; set; }

    /// <summary>Optional controlled mute state.</summary>
    public bool? IsMuted { get; set; }

    /// <summary>Elapsed session duration shown as <c>m:ss</c>.</summary>
    public TimeSpan Elapsed { get; set; }

    /// <summary>Optional labels override (English defaults when null).</summary>
    private VoiceControlsLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public VoiceControlsLabels Labels
    {
        get => _labelsOverride ?? VoiceControlsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when the user presses Start.</summary>
    public Action? OnStartRequested { get; set; }

    /// <summary>Invoked when the user presses End.</summary>
    public Action? OnEndRequested { get; set; }

    /// <summary>Invoked when the user toggles the microphone mute state.</summary>
    public Action<bool>? OnMuteChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root pill.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        bool active = IsActive ?? _active.Value;
        bool muted = IsMuted ?? _muted.Value;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        var tokens = ArcThemeManager.Tokens;
        var labels = _labelsOverride ?? VoiceControlsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

        if (!_hasMounted)
        {
            _hasMounted = true;
            _lastActive = active;
            _swapProgress = 1.0;
        }
        else if (_lastActive != active)
        {
            _lastActive = active;
            if (motion != ArcMotionLevel.Off)
            {
                double startW = _idleGroupRef.Current?.GetBoundingClientRect().Width ?? 168.0;
                double liveW = _liveGroupRef.Current?.GetBoundingClientRect().Width ?? 150.0;
                if (_width <= 0.1)
                {
                    _width = active ? startW : liveW;
                }
                _targetWidth = active ? liveW : startW;
                _swapProgress = 0.0;
                _animTime = 0.0;
                EnsureTimer();
            }
            else
            {
                _swapProgress = 1.0;
                _width = 0;
                _widthVel = 0;
            }
        }

        string clockText = VoiceControlsLabels.FormatClock(Elapsed);
        TimeSpan clampedElapsed = Elapsed < TimeSpan.Zero ? TimeSpan.Zero : Elapsed;
        int totalSec = (int)Math.Floor(clampedElapsed.TotalSeconds);
        string clockAria = labels.ClockName(totalSec / 60, totalSec % 60);

        // Start button (idle group): 48px tall, 16px left / 20px right padding, 8px gap, 18px mic glyph, 14px medium label.
        var startButton = new UIButton
        {
            AriaLabel = labels.Start,
            Class = "inline-flex items-center justify-center rounded-pill bg-transparent text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer select-none whitespace-nowrap",
            Style = "height:48px;padding:0 20px 0 16px;gap:8px;font-size:14px;font-weight:500;",
            OnClick = _ => TriggerStart(),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Mic, "size-[18px] shrink-0 pointer-events-none"),
                new UIText(labels.Start),
            ],
        };
        startButton.Attributes["type"] = "button";
        startButton.Attributes["data-slot"] = "arc-voice-controls-start";

        // Mute button (live group): 40x40px round toggle; muted fills with Foreground and glyph turns Surface.
        var muteButton = new UIButton
        {
            AriaLabel = muted ? labels.Unmute : labels.Mute,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center justify-center rounded-pill transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer shrink-0",
                muted
                    ? "bg-foreground text-surface"
                    : "bg-transparent text-foreground hover:bg-surface-muted"),
            Style = "width:40px;height:40px;",
            OnClick = _ => TriggerMute(!muted),
            Children =
            [
                ArcSpecialParts.Glyph(muted ? VoiceControlsIcons.MicOff : ArcIcons.Mic, "size-[18px] pointer-events-none"),
            ],
        };
        muteButton.Attributes["type"] = "button";
        muteButton.Attributes["aria-pressed"] = muted ? "true" : "false";
        muteButton.Attributes["data-slot"] = "arc-voice-controls-mute";
        muteButton.Attributes["data-muted"] = muted ? "true" : "false";

        // Elapsed clock: 14px tabular-nums secondary text, 8px horizontal padding.
        var clockTextNode = new UIText(clockText)
        {
            Class = "text-secondary select-none whitespace-nowrap",
            Style = "padding:0 8px;font-size:14px;font-variant-numeric:tabular-nums;",
        };
        clockTextNode.Attributes["aria-label"] = clockAria;
        clockTextNode.Attributes["data-slot"] = "arc-voice-controls-clock";

        // End button: 40x40px round button, danger foreground + danger fill at 12% light / 16% dark.
        string dangerFill = ArcSpecialParts.CssColor(tokens.Danger, tokens.IsDark ? 0.16f : 0.12f);
        string dangerInk = ArcSpecialParts.CssColor(tokens.Danger);
        var endButton = new UIButton
        {
            AriaLabel = labels.End,
            Class = "inline-flex items-center justify-center rounded-pill transition-opacity hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer shrink-0",
            Style = FormattableString.Invariant($"width:40px;height:40px;background-color:{dangerFill};color:{dangerInk};"),
            OnClick = _ => TriggerEnd(),
            Children =
            [
                ArcSpecialParts.Glyph(VoiceControlsIcons.PhoneOff, "size-[18px] pointer-events-none"),
            ],
        };
        endButton.Attributes["type"] = "button";
        endButton.Attributes["data-slot"] = "arc-voice-controls-end";

        bool swapping = _swapProgress < 0.999;

        var idleGroup = new Div
        {
            Ref = _idleGroupRef,
            Class = active && !swapping
                ? "hidden"
                : (active ? "pointer-events-none absolute inset-0 flex items-center justify-center" : "inline-flex items-center justify-center"),
            Children = [startButton],
        };
        idleGroup.Attributes["data-slot"] = "arc-voice-controls-idle-group";

        var liveGroup = new Div
        {
            Ref = _liveGroupRef,
            Class = !active && !swapping
                ? "hidden"
                : (!active ? "pointer-events-none absolute inset-0 flex items-center justify-center" : "inline-flex items-center justify-center"),
            Style = "height:48px;padding:0 4px;gap:4px;",
            Children = [muteButton, clockTextNode, endButton],
        };
        liveGroup.Attributes["data-slot"] = "arc-voice-controls-live-group";

        var pill = new Div
        {
            Ref = _pillRef,
            Class = "relative inline-flex items-center justify-center overflow-hidden rounded-pill border border-border bg-surface text-foreground shadow-resting",
            Style = "height:50px;",
            Children = [idleGroup, liveGroup],
        };
        pill.Attributes["data-active"] = active ? "true" : "false";
        pill.Attributes["data-muted"] = muted ? "true" : "false";
        return ArcSpecialParts.Style(pill, "arc-voice-controls", null, Class, Rest);
    }

    private void TriggerStart()
    {
        if (IsActive ?? _active.Peek())
        {
            return;
        }
        if (IsActive is null)
        {
            _active.Value = true;
        }
        OnStartRequested?.Invoke();
    }

    private void TriggerEnd()
    {
        if (!(IsActive ?? _active.Peek()))
        {
            return;
        }
        if (IsActive is null)
        {
            _active.Value = false;
        }
        OnEndRequested?.Invoke();
    }

    private void TriggerMute(bool nextMuted)
    {
        if (IsMuted is null)
        {
            _muted.Value = nextMuted;
        }
        OnMuteChanged?.Invoke(nextMuted);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            return;
        }
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        bool full = motion == ArcMotionLevel.Full;
        double dt = s_frameInterval.TotalSeconds;
        _animTime += dt;

        bool widthMoving = false;
        if (full && _targetWidth > 1.0 && _width > 1.0)
        {
            var spec = _lastActive ? StartSpring : EndSpring;
            widthMoving = ArcSpecialParts.StepSpring(ref _width, ref _widthVel, _targetWidth, dt, in spec);
            _pillRef.Current?.SetStyleOverride("width", widthMoving
                ? FormattableString.Invariant($"{_width:0.##}px")
                : null);
        }
        else
        {
            _pillRef.Current?.SetStyleOverride("width", null);
        }

        double enterDur = full ? 0.16 : 0.12;
        double leaveDur = 0.12;
        double enterT = Math.Clamp(_animTime / enterDur, 0.0, 1.0);
        double leaveT = Math.Clamp(_animTime / leaveDur, 0.0, 1.0);
        double enterE = 1.0 - (1.0 - enterT) * (1.0 - enterT);
        double leaveE = 1.0 - (1.0 - leaveT) * (1.0 - leaveT);
        _swapProgress = Math.Min(enterT, leaveT);

        var entering = _lastActive ? _liveGroupRef.Current : _idleGroupRef.Current;
        var leaving = _lastActive ? _idleGroupRef.Current : _liveGroupRef.Current;

        if (entering is not null)
        {
            entering.SetStyleOverride("visibility", null);
            if (enterT >= 1.0)
            {
                entering.SetStyleOverride("opacity", null);
                entering.SetStyleOverride("transform", null);
                entering.SetStyleOverride("filter", null);
            }
            else
            {
                entering.SetStyleOverride("opacity", enterE.ToString("0.###", CultureInfo.InvariantCulture));
                if (full)
                {
                    double scale = 0.92 + 0.08 * enterE;
                    double blur = 4.0 * (1.0 - enterE);
                    entering.SetStyleOverride("transform", FormattableString.Invariant($"scale({scale:0.###})"));
                    entering.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
                }
            }
        }

        if (leaving is not null)
        {
            if (leaveT >= 1.0)
            {
                leaving.SetStyleOverride("opacity", "0");
                leaving.SetStyleOverride("visibility", "hidden");
                leaving.SetStyleOverride("transform", null);
                leaving.SetStyleOverride("filter", null);
            }
            else
            {
                leaving.SetStyleOverride("visibility", null);
                leaving.SetStyleOverride("opacity", Math.Max(0.0, 1.0 - leaveE).ToString("0.###", CultureInfo.InvariantCulture));
                if (full)
                {
                    double scale = 1.0 - 0.08 * leaveE;
                    double blur = 4.0 * leaveE;
                    leaving.SetStyleOverride("transform", FormattableString.Invariant($"scale({scale:0.###})"));
                    leaving.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
                }
            }
        }

        if (widthMoving || _swapProgress < 1.0)
        {
            EnsureTimer();
        }
    }
}
