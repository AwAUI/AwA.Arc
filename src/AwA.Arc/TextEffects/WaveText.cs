using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Kinetic wave typography animating individual characters along a smooth sine ripple
/// driven by <see cref="UIClock"/> and/or interactive hover focus.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer handle is disposed in Component.OnUnmount.")]
public sealed partial class WaveText : Component
{
    private readonly State<double> _phase = new(0.0);
    private readonly State<int> _hoveredIndex = new(-1);
    private IDisposable? _timer;

    /// <summary>Text rendered as wave-animated character spans.</summary>
    public string Text { get; set; } = "";

    /// <summary>Peak vertical displacement in logical pixels (default 6).</summary>
    public double Amplitude { get; set; } = 6.0;

    /// <summary>Phase step per character in radians (default 0.55).</summary>
    public double Frequency { get; set; } = 0.55;

    /// <summary>Continuously animates the wave via <see cref="UIClock"/> when true (default true).</summary>
    public bool Animated { get; set; } = true;

    /// <summary>Highlights and amplifies characters near the hovered glyph when true (default true).</summary>
    public bool Interactive { get; set; } = true;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        string text = Text ?? "";
        var motion = ArcThemeManager.MotionLevel;
        double amp = Math.Clamp(Amplitude, 0.0, 24.0);
        double freq = Math.Clamp(Frequency, 0.1, 2.0);
        bool runAnim = Animated && motion == ArcMotionLevel.Full;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            if (!runAnim || Root?.Clock is not { } clock) return null;
            ScheduleTick(clock);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, runAnim);

        double phase = runAnim ? _phase.Value : 0.0;
        int hoverIdx = Interactive ? _hoveredIndex.Value : -1;

        var chars = new NodeList(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            int idx = i;
            char ch = text[i];
            double offsetY = 0.0;

            if (motion != ArcMotionLevel.Off)
            {
                if (runAnim)
                {
                    offsetY = Math.Sin(phase + i * freq) * amp;
                }
                if (hoverIdx >= 0)
                {
                    double dist = Math.Abs(i - hoverIdx);
                    double boost = Math.Exp(-(dist * dist) / 4.0) * (amp * 1.15);
                    offsetY -= boost;
                }
            }

            bool isSpace = ch == ' ';
            var span = new Span(isSpace ? "\u00A0" : ch.ToString())
            {
                Key = i.ToString(CultureInfo.InvariantCulture),
                Class = ArcParts.Cn(
                    "inline-block transition-transform duration-150",
                    hoverIdx == idx ? "text-accent" : null),
                Style = FormattableString.Invariant($"transform: translateY({offsetY:0.##}px);"),
                OnPointerEnter = Interactive ? _ => _hoveredIndex.Value = idx : null,
            };
            span.Attributes["data-slot"] = "arc-wave-char";
            chars.Add(span);
        }

        var root = new Div
        {
            AriaLabel = text,
            OnPointerLeave = Interactive ? _ => _hoveredIndex.Value = -1 : null,
            Children = chars,
        };
        root.Attributes["data-animated"] = runAnim ? "true" : "false";
        root.Attributes["data-hovered-index"] = hoverIdx.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            "arc-wave-text",
            "inline-flex flex-wrap items-baseline py-2 text-xl font-semibold tracking-tight text-foreground select-none",
            Class,
            Rest);
    }

    private void ScheduleTick(UIClock clock)
    {
        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(40), () =>
        {
            _timer = null;
            if (!IsMounted || !Animated || ArcThemeManager.MotionLevel != ArcMotionLevel.Full) return;
            _phase.Update(p => (p + 0.22) % (Math.PI * 2.0));
            if (Root?.Clock is { } nextClock)
            {
                ScheduleTick(nextClock);
            }
        });
    }
}
