using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Shared spring-gliding chart hover readout card (matching Arc / AtomUI.Arc's <c>ChartTooltip</c> &amp; <c>ChartsBTooltip</c>):
/// jumps immediately on first open, glides smoothly on <see cref="ArcMotionPresets.Snappy"/> between hovered points while
/// preserving velocity, fades + scales (<c>0.96 → 1</c>) on show/hide, and caches its last content while fading out.
/// </summary>
public sealed partial class ArcChartTooltip : Component
{
    private static readonly SpringSpec FollowSpring = ArcMotionPresets.Snappy; // visualDuration: 0.26, bounce: 0.12
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private const double FadeDurationSec = 0.16; // ArcMotionPresets.Fast

    private readonly State<bool> _mounted = new(false);
    private readonly Ref<Element> _cardRef = new();
    private readonly KeyValuePair<string, string>[] _styleBuf = new KeyValuePair<string, string>[4];
    private IDisposable? _timer;
    private Action? _onFrameAction;
    private TimeSpan _lastTime;
    private bool _hasLastTime;
    private int _buildCount;

    private double _x, _y, _vx, _vy;
    private double _tx, _ty;
    private bool _posInitialized;

    private double _presence; // 0..1
    private bool _wasOpen;
    private Node? _cachedContent;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _timer is not null;

    public bool Open { get; set; }
    public double TargetX { get; set; }
    public double TargetY { get; set; }
    public bool UsePercentX { get; set; }
    public bool UsePercentY { get; set; }
    public bool CenterX { get; set; } = true;
    public bool CenterY { get; set; }
    public Node? Content { get; set; }
    public string? Class { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastTime = false;
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _mounted.Value;
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        if (Open && Content is not null)
        {
            _cachedContent = Content;
            bool firstAppear = !_posInitialized || (!_wasOpen && _presence <= 0.002);
            _tx = TargetX;
            _ty = TargetY;
            if (firstAppear || !fullMotion)
            {
                _x = _tx;
                _y = _ty;
                _vx = 0;
                _vy = 0;
                _posInitialized = true;
            }
        }

        if (!fullMotion)
        {
            _presence = Open ? 1.0 : 0.0;
        }

        _wasOpen = Open;

        bool needsPos = fullMotion && _posInitialized && (Math.Abs(_tx - _x) > 0.12 || Math.Abs(_ty - _y) > 0.12 || Math.Abs(_vx) > 0.4 || Math.Abs(_vy) > 0.4);
        double targetPresence = Open ? 1.0 : 0.0;
        bool needsFade = fullMotion && Math.Abs(targetPresence - _presence) > 0.002;

        if (needsPos || needsFade)
        {
            EnsureLoop();
        }

        if (_presence <= 0.002 && !Open)
        {
            return new Div { Class = "pointer-events-none hidden" };
        }

        var body = Open ? (Content ?? _cachedContent) : _cachedContent;
        if (body is null)
        {
            return new Div { Class = "pointer-events-none hidden" };
        }

        FormatStyle(out string leftVal, out string topVal, out string opacityVal, out string transformVal);
        string style = string.Concat(
            "left: ", leftVal,
            "; top: ", topVal,
            "; opacity: ", opacityVal,
            "; transform: ", transformVal, ";");

        var card = new Div
        {
            Ref = _cardRef,
            Class = ArcParts.Cn(
                "pointer-events-none absolute z-30 rounded-panel border border-border bg-surface-raised/96 px-3 py-2 shadow-floating",
                Class),
            Style = style,
            Children = [body],
        };
        card.Attributes["data-slot"] = "arc-chart-tooltip";
        card.Attributes["data-state"] = Open ? "open" : "closed";
        return card;
    }

    private void FormatStyle(out string leftVal, out string topVal, out string opacityVal, out string transformVal)
    {
        double p = Math.Clamp(_presence, 0.0, 1.0);
        // Ease-out cubic feel for crisp fade + 0.96 -> 1 scale
        double eased = 1.0 - Math.Pow(1.0 - p, 2.2);
        double scale = 0.96 + 0.04 * eased;

        leftVal = UsePercentX
            ? FormattableString.Invariant($"{_x:0.##}%")
            : FormattableString.Invariant($"{_x:0.##}px");
        topVal = UsePercentY
            ? FormattableString.Invariant($"{_y:0.##}%")
            : FormattableString.Invariant($"{_y:0.##}px");
        opacityVal = eased.ToString("0.###", CultureInfo.InvariantCulture);

        string txPart = CenterX ? "-50%" : "0%";
        string tyPart = CenterY ? "-50%" : "0%";
        transformVal = FormattableString.Invariant($"translate({txPart}, {tyPart}) scale({scale:0.####})");
    }

    private void ApplyImperativeStyle()
    {
        if (_cardRef.Current is not { IsAttached: true } card)
        {
            return;
        }
        FormatStyle(out string leftVal, out string topVal, out string opacityVal, out string transformVal);
        _styleBuf[0] = new KeyValuePair<string, string>("left", leftVal);
        _styleBuf[1] = new KeyValuePair<string, string>("top", topVal);
        _styleBuf[2] = new KeyValuePair<string, string>("opacity", opacityVal);
        _styleBuf[3] = new KeyValuePair<string, string>("transform", transformVal);
        card.SetStyleOverrides(_styleBuf);
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastTime = clock.Now;
        _hasLastTime = true;
        _onFrameAction ??= OnFrame;
        _timer = clock.Schedule(FrameInterval, _onFrameAction);
    }

    private void OnFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clk)
        {
            return;
        }

        double dt = _hasLastTime ? (clk.Now - _lastTime).TotalSeconds : 0.016;
        _lastTime = clk.Now;
        _hasLastTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool moving = false;

        if (_posInitialized)
        {
            moving |= StepSpring(ref _x, ref _vx, _tx, dt);
            moving |= StepSpring(ref _y, ref _vy, _ty, dt);
        }

        double targetP = Open ? 1.0 : 0.0;
        double stepP = dt / FadeDurationSec;
        if (_presence < targetP)
        {
            _presence = Math.Min(targetP, _presence + stepP);
            moving = true;
        }
        else if (_presence > targetP)
        {
            _presence = Math.Max(targetP, _presence - stepP);
            moving = true;
        }

        if (_presence <= 0.001 && !Open)
        {
            _presence = 0.0;
            _posInitialized = false;
            // Single VDOM rebuild when fade-out finishes to unmount/hide the tooltip
            _mounted.Value = !_mounted.Peek();
            return;
        }

        // Zero-rebuild imperative style update on all 60Hz glide & fade frames
        ApplyImperativeStyle();

        if (moving)
        {
            _onFrameAction ??= OnFrame;
            _timer = clk.Schedule(FrameInterval, _onFrameAction);
        }
    }

    private static bool StepSpring(ref double pos, ref double vel, double target, double dt)
    {
        double dx = pos - target;
        if (Math.Abs(dx) < 0.12 && Math.Abs(vel) < 0.4)
        {
            pos = target;
            vel = 0;
            return false;
        }

        // Exact closed-form analytical step on ArcMotionPresets.Snappy (preserves velocity on retarget!)
        var (disp, nextVel) = SpringSolver.Evaluate(FollowSpring, dx, vel, dt);
        pos = target + disp;
        vel = nextVel;
        return true;
    }
}
