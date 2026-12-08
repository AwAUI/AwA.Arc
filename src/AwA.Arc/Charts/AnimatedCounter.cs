using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Spring-animated numeric readout driven by <see cref="MotionValue"/> and <see cref="UIClock"/>.
/// Smoothly interpolates toward new values and splits formatted text into tabular parts via <see cref="ArcFormatting"/>.
/// </summary>
public sealed partial class AnimatedCounter : Component
{
    private readonly MotionValue _motion = new(0);
    private bool _initialized;

    public double Value { get; set; }
    public string Format { get; set; } = "N0";
    public string? Prefix { get; set; }
    public string? Suffix { get; set; }
    public bool Compact { get; set; }
    public bool UseRollingDigits { get; set; } = true;
    public ArcSpring Spring { get; set; } = ArcSpring.Smooth;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _motion.Dispose();
    }

    protected override Node Build()
    {
        var motionLevel = ArcThemeManager.MotionLevel;
        bool useRolling = UseRollingDigits && motionLevel == ArcMotionLevel.Full;
        double target = Value;
        var spring = Spring;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _motion.Jump(target);
                return null;
            }

            if (motionLevel != ArcMotionLevel.Full || useRolling)
            {
                _motion.Jump(target);
            }
            else
            {
                _motion.AnimateTo(Root?.Clock, target, spring);
            }

            return null;
        }, target, spring, motionLevel, useRolling);

        // Subscribe to MotionValue updates on every build while avoiding a 0-flash before the first commit.
        double animated = _motion.Value;
        double display = (!_initialized || useRolling) ? target : animated;

        string formatted = Compact
            ? ArcFormatting.Compact(display, CultureInfo.CurrentCulture)
            : display.ToString(string.IsNullOrEmpty(Format) ? "N0" : Format, CultureInfo.CurrentCulture);

        var children = new NodeList();

        if (!string.IsNullOrEmpty(Prefix))
        {
            var prefixSpan = new Span
            {
                Class = "text-secondary",
                Children = [new UIText(Prefix)],
            };
            prefixSpan.Attributes["data-part"] = "prefix";
            children.Add(prefixSpan);
        }

        if (useRolling)
        {
            children.Add(new Span
            {
                Class = "sr-only",
                Children = [new UIText(formatted)],
            });

            var rolling = new Span
            {
                Class = "inline-flex items-baseline",
                Children = [new ArcRollingDigits { Text = formatted }],
            };
            rolling.Attributes["aria-hidden"] = "true";
            rolling.Attributes["data-part"] = "rolling-digits";
            children.Add(rolling);
        }
        else
        {
            var parts = ArcFormatting.ToParts(formatted, CultureInfo.CurrentCulture);
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                var span = new Span
                {
                    Class = part.Kind == FormattedPartKind.Digit ? "tabular-nums" : "text-secondary",
                    Children = [new UIText(part.Text)],
                };
                span.Attributes["data-part"] = part.Kind switch
                {
                    FormattedPartKind.Digit => "digit",
                    FormattedPartKind.Group => "group",
                    FormattedPartKind.Decimal => "decimal",
                    _ => "literal",
                };
                children.Add(span);
            }
        }

        if (!string.IsNullOrEmpty(Suffix))
        {
            var suffixSpan = new Span
            {
                Class = "text-secondary",
                Children = [new UIText(Suffix)],
            };
            suffixSpan.Attributes["data-part"] = "suffix";
            children.Add(suffixSpan);
        }

        var root = new Span
        {
            AriaLabel = string.Concat(Prefix ?? "", formatted, Suffix ?? ""),
            Children = children,
        };

        return ArcParts.Style(
            root,
            "arc-animated-counter",
            "relative inline-flex items-baseline font-semibold tabular-nums text-foreground",
            Class,
            Rest);
    }
}
