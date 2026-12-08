using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// P21 sweeping highlight band text shimmer: glides a raised-cosine luminance band across each character
/// when <see cref="IsActive"/> is true and <see cref="ArcMotionLevel.Full"/> is active.
/// Renders plain solid foreground text when inactive or under reduced/off motion.
/// </summary>
public sealed partial class TextShimmer : Component
{
    private const int FrameIntervalMs = 32;
    private const int CalmPauseMs = 350;
    private const double BandRadius = 2.4;

    private readonly State<double> _phase = new(0d);
    private IDisposable? _timer;

    /// <summary>Text content to display.</summary>
    public string Text { get; set; } = "";

    /// <summary>Whether the sweeping highlight band animation is active (default true).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Duration of one left-to-right highlight sweep in milliseconds (default 1800ms).</summary>
    public int SweepDurationMs { get; set; } = 1800;

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        string text = Text ?? "";
        int durationMs = Math.Max(300, SweepDurationMs);
        var clock = Root?.Clock;
        bool animating = IsActive && theme.MotionLevel == ArcMotionLevel.Full && clock is not null && text.Length > 0;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;

            if (!animating || clock is null)
            {
                _phase.Value = 0d;
                return null;
            }

            bool cancelled = false;
            TimeSpan startedAt = clock.Now;
            double totalCycleMs = durationMs + CalmPauseMs;

            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(FrameIntervalMs), () =>
                {
                    _timer = null;
                    if (cancelled)
                    {
                        return;
                    }

                    double elapsedMs = (clock.Now - startedAt).TotalMilliseconds;
                    double cyclePos = elapsedMs % totalCycleMs;
                    if (cyclePos < 0d)
                    {
                        cyclePos += totalCycleMs;
                    }

                    _phase.Value = cyclePos <= durationMs ? cyclePos / durationMs : 1d;
                    ScheduleNext();
                });
            }

            _phase.Value = 0d;
            ScheduleNext();

            return () =>
            {
                cancelled = true;
                _timer?.Dispose();
                _timer = null;
            };
        }, animating, durationMs);

        if (!animating)
        {
            return ArcParts.Style(
                new UIText(text),
                "arc-text-shimmer",
                "inline-block font-medium text-foreground",
                Class,
                Rest);
        }

        var tokens = theme.ResolveTokens();
        Color baseColor = Color.Lerp(tokens.TextMuted, tokens.Foreground, 0.12f);
        Color peakColor = tokens.Foreground;
        string baseHex = FormatHex(baseColor);

        double phase = Math.Clamp(_phase.Value, 0d, 1d);
        double bandCenter = phase * (text.Length + 5.0) - 2.5;

        var chars = new NodeList(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            double dist = Math.Abs(i - bandCenter);
            double weight = 0d;
            if (dist < BandRadius)
            {
                double normalized = dist / BandRadius;
                weight = 0.5 * (1.0 + Math.Cos(Math.PI * normalized));
            }

            string hex = weight > 0.001d
                ? FormatHex(Color.Lerp(baseColor, peakColor, (float)weight))
                : baseHex;

            chars.Add(new Span(text.Substring(i, 1))
            {
                Style = "color: " + hex + ";",
            });
        }

        var root = new Span
        {
            Style = "animation: none;",
            Children = chars,
        };

        return ArcParts.Style(
            root,
            "arc-text-shimmer",
            "inline-block font-medium whitespace-pre-wrap animate-arc-shimmer",
            Class,
            Rest);
    }

    private static string FormatHex(Color color)
    {
        int r = Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        return string.Format(CultureInfo.InvariantCulture, "#{0:x2}{1:x2}{2:x2}", r, g, b);
    }
}
