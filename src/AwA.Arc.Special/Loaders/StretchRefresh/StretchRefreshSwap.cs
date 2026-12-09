using System;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Isolated text rise-and-blur swapper (1:1 port of official StretchRefreshSwap in Text mode):
/// old text lifts -0.3 em, blurs to 2 px and fades out in 120 ms (.22, 1, .36, 1);
/// new text rises from +0.35 em out of 4 px blur over 240 ms (.16, 1, .3, 1).
/// Only rebuilds on discrete text changes; every animation frame updates imperatively via <see cref="Element.SetStyleOverride"/>.
/// </summary>
internal sealed partial class StretchRefreshTextSwap : Component
{
    private const double EnterDuration = 0.240;
    private const double ExitDuration = 0.120;
    private const double FrameDt = 0.016;

    private readonly Ref<Element> _inRef = new();
    private readonly Ref<Element> _outRef = new();
    private readonly State<int> _rev = new(0);

    private string _current = string.Empty;
    private string? _leaving;
    private double _enterTime = EnterDuration;
    private double _exitTime = ExitDuration;
    private double _exitFromOpacity = 1.0;
    private bool _hasLeaving;
    private bool _initialized;
    private IDisposable? _timer;

    public string Text { get; set; } = string.Empty;

    public string? TextClass { get; set; }

    public string? TextStyle { get; set; }

    public double FontSizePx { get; set; } = 12.0;

    public bool Centered { get; set; }

    public string? SlotName { get; set; }

    public ArcMotionLevel? MotionLevelOverride { get; set; }

    public Action<StretchRefreshTextSwap>? OnReady { get; set; }

    public string CurrentText => _current;

    protected override void OnMount()
    {
        _current = Text ?? string.Empty;
        _initialized = true;
        OnReady?.Invoke(this);
        ApplyFrame();
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    /// <summary>Imperatively swaps to <paramref name="nextText"/> without causing parent component rebuilds.</summary>
    public void ShowText(string? nextText, bool animate = true)
    {
        string value = nextText ?? string.Empty;
        if (_initialized && string.Equals(_current, value, StringComparison.Ordinal))
        {
            return;
        }

        var level = MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
        bool moving = animate && _initialized && IsMounted && level != ArcMotionLevel.Off;

        if (!moving)
        {
            StopTimer();
            _current = value;
            _leaving = null;
            _hasLeaving = false;
            _enterTime = EnterDuration;
            _exitTime = ExitDuration;
            _initialized = true;
            if (IsMounted)
            {
                _rev.Update(v => v + 1);
                Root?.RequestAfterLayout(ApplyFrame);
            }
            return;
        }

        double prevOpacity = _enterTime >= EnterDuration
            ? 1.0
            : StretchRefreshMath.EaseEnter(Math.Clamp(_enterTime / EnterDuration, 0.0, 1.0));
        _leaving = _current;
        _current = value;
        _hasLeaving = !string.IsNullOrEmpty(_leaving);
        _exitFromOpacity = Math.Max(0.05, prevOpacity);
        _enterTime = 0.0;
        _exitTime = 0.0;
        _initialized = true;

        _rev.Update(v => v + 1);
        Root?.RequestAfterLayout(() =>
        {
            ApplyFrame();
            ScheduleTick();
        });
    }

    private void ScheduleTick()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is null)
        {
            return;
        }
        _timer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(16), OnTick);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }

        _enterTime += FrameDt;
        if (_hasLeaving)
        {
            _exitTime += FrameDt;
            if (_exitTime >= ExitDuration)
            {
                _hasLeaving = false;
                _leaving = null;
                if (_outRef.Current is { } outEl)
                {
                    outEl.SetStyleOverride("opacity", "0");
                    outEl.SetStyleOverride("visibility", "hidden");
                }
            }
        }

        ApplyFrame();

        if (_enterTime < EnterDuration || _hasLeaving)
        {
            ScheduleTick();
        }
    }

    private void ApplyFrame()
    {
        var level = MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
        bool full = level == ArcMotionLevel.Full;

        if (_inRef.Current is { } inEl)
        {
            double f = _enterTime >= EnterDuration
                ? 1.0
                : StretchRefreshMath.EaseEnter(Math.Clamp(_enterTime / EnterDuration, 0.0, 1.0));
            inEl.SetStyleOverride("opacity", f >= 0.999 ? null : f.ToString("0.###", CultureInfo.InvariantCulture));
            if (full && f < 0.999)
            {
                double dy = 0.35 * FontSizePx * (1.0 - f);
                double blur = 4.0 * (1.0 - f);
                inEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
                inEl.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
            }
            else
            {
                inEl.SetStyleOverride("transform", null);
                inEl.SetStyleOverride("filter", null);
            }
        }

        if (_outRef.Current is { } outEl)
        {
            if (!_hasLeaving || string.IsNullOrEmpty(_leaving))
            {
                outEl.SetStyleOverride("opacity", "0");
                outEl.SetStyleOverride("visibility", "hidden");
                outEl.SetStyleOverride("transform", null);
                outEl.SetStyleOverride("filter", null);
            }
            else
            {
                double q = StretchRefreshMath.EaseStandard(Math.Clamp(_exitTime / ExitDuration, 0.0, 1.0));
                double op = Math.Clamp(_exitFromOpacity * (1.0 - q), 0.0, 1.0);
                outEl.SetStyleOverride("visibility", null);
                outEl.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
                if (full)
                {
                    double dy = -0.3 * FontSizePx * q;
                    double blur = 2.0 * q;
                    outEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
                    outEl.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
                }
                else
                {
                    outEl.SetStyleOverride("transform", null);
                    outEl.SetStyleOverride("filter", null);
                }
            }
        }
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        string propText = Text ?? string.Empty;
        if (!_initialized)
        {
            _current = propText;
        }

        string alignClass = Centered ? "justify-center text-center" : "justify-start text-left";

        string outStyle = _hasLeaving
            ? (TextStyle ?? "")
            : (string.IsNullOrEmpty(TextStyle) ? "opacity: 0; visibility: hidden;" : $"{TextStyle} opacity: 0; visibility: hidden;");

        var outSpan = new Span
        {
            Ref = _outRef,
            Class = ArcSpecialParts.Cn("pointer-events-none select-none absolute inset-0 flex items-center whitespace-nowrap", alignClass, TextClass),
            Style = outStyle,
            Children = [new UIText(_leaving ?? string.Empty)],
        };
        outSpan.Attributes["aria-hidden"] = "true";

        var inSpan = new Span
        {
            Ref = _inRef,
            Class = ArcSpecialParts.Cn("inline-flex items-center whitespace-nowrap", alignClass, TextClass),
            Style = TextStyle,
            Children = [new UIText(_current)],
        };

        var root = new Span
        {
            Class = ArcSpecialParts.Cn("relative inline-flex items-center whitespace-nowrap", alignClass),
            Children = [outSpan, inSpan],
        };
        if (!string.IsNullOrEmpty(SlotName))
        {
            root.Attributes["data-slot"] = SlotName;
        }
        root.Attributes["data-text"] = _current;
        return root;
    }
}
