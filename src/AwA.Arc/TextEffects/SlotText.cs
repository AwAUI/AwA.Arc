using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Slot-machine / odometer rolling text display where characters spin briefly through intermediate
/// glyphs on <see cref="UIClock"/> before locking onto the target <see cref="Text"/>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer handle is disposed in Component.OnUnmount.")]
public sealed partial class SlotText : Component
{
    private const string Digits = "0123456789";
    private const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Lower = "abcdefghijklmnopqrstuvwxyz";

    private readonly State<int> _step = new(0);
    private string? _previousText;
    private IDisposable? _timer;

    /// <summary>Target string or numeric readout to display.</summary>
    public string Text { get; set; } = "";

    /// <summary>Number of intermediate roll ticks whenever <see cref="Text"/> changes (default 6).</summary>
    public int RollSteps { get; set; } = 6;

    /// <summary>Milliseconds per roll tick (default 40).</summary>
    public int StepDurationMs { get; set; } = 40;

    /// <summary>Uses tabular monospace character cells for crisp alignment (default true).</summary>
    public bool Tabular { get; set; } = true;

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
        string target = Text ?? "";
        var motion = ArcThemeManager.MotionLevel;
        int totalSteps = Math.Clamp(RollSteps, 1, 20);
        int stepMs = Math.Clamp(StepDurationMs, 16, 200);

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;

            if (_previousText is null)
            {
                _previousText = target;
                _step.Value = totalSteps;
                return null;
            }
            if (string.Equals(_previousText, target, StringComparison.Ordinal))
            {
                return null;
            }

            _previousText = target;
            if (motion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
            {
                _step.Value = totalSteps;
                return null;
            }

            _step.Value = 0;
            ScheduleRoll(clock, totalSteps, stepMs);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, target, motion, totalSteps, stepMs);

        int currentStep = motion != ArcMotionLevel.Full ? totalSteps : _step.Value;
        bool settled = currentStep >= totalSteps;

        var chars = new NodeList(target.Length);
        for (int i = 0; i < target.Length; i++)
        {
            char ch = target[i];
            int charThreshold = Math.Max(1, totalSteps - (target.Length - 1 - i) % 3);
            bool charSettled = settled || currentStep >= charThreshold;
            char shown = charSettled ? ch : RollGlyph(ch, currentStep + i);

            var cell = new Span(shown.ToString())
            {
                Key = i.ToString(CultureInfo.InvariantCulture),
                Class = ArcParts.Cn(
                    "inline-block transition-transform duration-100",
                    Tabular ? "tabular-nums" : null),
                Style = charSettled ? "transform: translateY(0px);" : "transform: translateY(-2px);",
            };
            cell.Attributes["data-slot"] = "arc-slot-char";
            chars.Add(cell);
        }

        var root = new Div
        {
            AriaLabel = target,
            Children = chars,
        };
        root.Attributes["data-settled"] = settled ? "true" : "false";
        root.Attributes["data-text"] = target;

        return ArcParts.Style(
            root,
            "arc-slot-text",
            ArcParts.Cn("inline-flex items-baseline overflow-hidden font-semibold text-foreground", Tabular ? "tabular-nums" : null),
            Class,
            Rest);
    }

    private void ScheduleRoll(UIClock clock, int totalSteps, int stepMs)
    {
        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(stepMs), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            int next = _step.Peek() + 1;
            _step.Value = Math.Min(totalSteps, next);
            if (next < totalSteps && Root?.Clock is { } nextClock)
            {
                ScheduleRoll(nextClock, totalSteps, stepMs);
            }
        });
    }

    private static char RollGlyph(char target, int offset)
    {
        if (char.IsDigit(target))
        {
            int idx = (target - '0' + offset + 3) % Digits.Length;
            return Digits[idx];
        }
        if (target is >= 'A' and <= 'Z')
        {
            int idx = (target - 'A' + offset + 5) % Upper.Length;
            return Upper[idx];
        }
        if (target is >= 'a' and <= 'z')
        {
            int idx = (target - 'a' + offset + 5) % Lower.Length;
            return Lower[idx];
        }
        return target;
    }
}
