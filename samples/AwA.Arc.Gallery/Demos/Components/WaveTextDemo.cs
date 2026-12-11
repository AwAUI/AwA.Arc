using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="WaveText"/>, overriding <c>"wave-text"</c> with an
/// interactive physics Playground (Wave / Bounce / Scatter), hover ripple &amp; swell demonstration,
/// heading-level scale gallery, and wrapped multi-line typography with OKLab lift tinting.
/// </summary>
public static partial class WaveTextDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("wave-text", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "WaveText",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Wave",
                    Group: "Physics",
                    Choices:
                    [
                        new("Wave", "Wave"),
                        new("Bounce", "Bounce"),
                        new("Scatter", "Scatter"),
                    ]),
                new PlaygroundKnob(
                    "Trigger",
                    PlaygroundKnobKind.Choice,
                    "Both",
                    Group: "Interaction",
                    Choices:
                    [
                        new("Both", "Both"),
                        new("Hover", "Hover"),
                        new("InView", "InView"),
                        new("Manual", "Manual"),
                    ]),
                new PlaygroundKnob(
                    "Level",
                    PlaygroundKnobKind.Choice,
                    "H2",
                    Group: "Typography",
                    Choices:
                    [
                        new("H1", "H1"),
                        new("H2", "H2"),
                        new("H3", "H3"),
                        new("Paragraph", "Paragraph"),
                    ]),
                new PlaygroundKnob("Amplitude", PlaygroundKnobKind.Number, 0.4, Group: "Physics", Min: 0.1, Max: 1.0, Step: 0.1),
                new PlaygroundKnob("StaggerMs", PlaygroundKnobKind.Number, 32, Group: "Physics", Min: 0, Max: 80, Step: 8, IsInteger: true),
                new PlaygroundKnob("Continuous", PlaygroundKnobKind.Switch, false, Group: "Physics"),
                new PlaygroundKnob("Interactive", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
            ],
            (values, _) => new WaveTextPlaygroundDemo
            {
                Variant = ParseVariant(KnobString(values, "Variant", "Wave")),
                Trigger = ParseTrigger(KnobString(values, "Trigger", "Both")),
                Level = ParseLevel(KnobString(values, "Level", "H2")),
                Amplitude = KnobDouble(values, "Amplitude", 0.4),
                StaggerMs = KnobInt(values, "StaggerMs", 32),
                Continuous = KnobBool(values, "Continuous", false),
                Interactive = KnobBool(values, "Interactive", true),
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Wave");
                string trigger = KnobString(values, "Trigger", "Both");
                string level = KnobString(values, "Level", "H2");
                double amp = KnobDouble(values, "Amplitude", 0.4);
                int staggerMs = KnobInt(values, "StaggerMs", 32);
                bool continuous = KnobBool(values, "Continuous", false);
                bool interactive = KnobBool(values, "Interactive", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<WaveText Text=\"Motion with weight\"");
                if (!string.Equals(variant, "Wave", StringComparison.Ordinal)) sb.Append($" Variant=\"WaveTextVariant.{variant}\"");
                if (!string.Equals(trigger, "Both", StringComparison.Ordinal)) sb.Append($" Trigger=\"WaveTextTrigger.{trigger}\"");
                if (!string.Equals(level, "H2", StringComparison.Ordinal)) sb.Append($" Level=\"WaveTextLevel.{level}\"");
                if (Math.Abs(amp - 0.4) > 0.01) sb.Append(FormattableString.Invariant($" Amplitude=\"{amp:0.##}\""));
                if (staggerMs != 32) sb.Append($" Stagger=\"@TimeSpan.FromMilliseconds({staggerMs})\"");
                if (continuous) sb.Append(" Continuous=\"true\"");
                if (!interactive) sb.Append(" Interactive=\"false\"");
                sb.AppendLine(" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Wave");
                string trigger = KnobString(values, "Trigger", "Both");
                string level = KnobString(values, "Level", "H2");
                double amp = KnobDouble(values, "Amplitude", 0.4);
                int staggerMs = KnobInt(values, "StaggerMs", 32);
                bool continuous = KnobBool(values, "Continuous", false);
                bool interactive = KnobBool(values, "Interactive", true);

                var sb = new StringBuilder();
                sb.AppendLine("new WaveText");
                sb.AppendLine("{");
                sb.AppendLine("    Text = \"Motion with weight\",");
                if (!string.Equals(variant, "Wave", StringComparison.Ordinal)) sb.AppendLine($"    Variant = WaveTextVariant.{variant},");
                if (!string.Equals(trigger, "Both", StringComparison.Ordinal)) sb.AppendLine($"    Trigger = WaveTextTrigger.{trigger},");
                if (!string.Equals(level, "H2", StringComparison.Ordinal)) sb.AppendLine($"    Level = WaveTextLevel.{level},");
                if (Math.Abs(amp - 0.4) > 0.01) sb.AppendLine(FormattableString.Invariant($"    Amplitude = {amp:0.##},"));
                if (staggerMs != 32) sb.AppendLine($"    Stagger = TimeSpan.FromMilliseconds({staggerMs}),");
                if (continuous) sb.AppendLine("    Continuous = true,");
                if (!interactive) sb.AppendLine("    Interactive = false,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Spring physics kinetic wave typography",
                    "Hover across the headline or trigger a programmatic sweep. Entering sends a full-line spring ripple from the hovered letter; dragging along it sends a localized swell while tinting lifted glyphs in OKLab toward the accent color — all painted on a retained DrawingSurface with zero per-frame DOM rebuilds.",
                    _ => new WaveTextPlaygroundDemo(),
                    """
                    new WaveText
                    {
                        Text = "Motion with weight",
                        Variant = WaveTextVariant.Wave,
                        Trigger = WaveTextTrigger.Both,
                        Amplitude = 0.4,
                        Stagger = TimeSpan.FromMilliseconds(32),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <WaveText Text="Motion with weight"
                              Variant="WaveTextVariant.Wave"
                              Trigger="WaveTextTrigger.Both"
                              Amplitude="0.4" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Wave, Bounce & Scatter physics variants",
                    "Compare directional spring tilt (Wave), gravity hop with baseline squash-and-stretch (Bounce), and deterministic 2D burst return (Scatter).",
                    _ => new WaveTextVariantsShowcaseDemo(),
                    """
                    new WaveText { Text = "Travelling spring wave", Variant = WaveTextVariant.Wave };
                    new WaveText { Text = "Gravity bounce & squash", Variant = WaveTextVariant.Bounce };
                    new WaveText { Text = "Playful scatter burst", Variant = WaveTextVariant.Scatter };
                    """),
                new ComponentDemoSection(
                    "Multi-line wrapping & continuous ambient mode",
                    "Words wrap intact respecting MaxWidthInChars and explicit newlines, while Continuous = true layers a gentle ambient sine ripple.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-start gap-4",
                        Children =
                        [
                            new WaveText
                            {
                                Text = "Ride the springy travelling wave",
                                Level = WaveTextLevel.H3,
                                MaxWidthInChars = 18,
                                Trigger = WaveTextTrigger.Hover,
                            },
                            new WaveText
                            {
                                Text = "Gentle ambient wave",
                                Level = WaveTextLevel.Paragraph,
                                Amplitude = 0.22,
                                Frequency = 0.4,
                                Continuous = true,
                                Class = "text-secondary",
                            },
                        ],
                    },
                    """
                    new WaveText { Text = "Ride the springy travelling wave", MaxWidthInChars = 18, Trigger = WaveTextTrigger.Hover };
                    new WaveText { Text = "Gentle ambient wave", Level = WaveTextLevel.Paragraph, Continuous = true };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Text to display and animate; words wrap as whole words and \\n forces a line break."),
                new("Variant", "WaveTextVariant", "Wave", "Physics model: Wave (spring + tilt), Bounce (gravity + squash), or Scatter (2D burst)."),
                new("Trigger", "WaveTextTrigger", "Both", "What starts waves: Both (in-view + hover), Hover, InView, or Manual (Play() only)."),
                new("Level", "WaveTextLevel", "H2", "Typography scale and heading level (H1, H2, H3, Paragraph)."),
                new("Amplitude", "double", "0.4", "Peak lift in em (values <= 2.0) or legacy logical pixels (values > 2.0)."),
                new("Stagger", "TimeSpan", "32 ms", "Delay between neighbouring letters as the travelling wave propagates."),
                new("Delay", "TimeSpan", "0 ms", "Initial wait before the in-view entrance sweep fires."),
                new("MaxWidthInChars", "double", "0", "Line wrap limit measured in \"0\" glyph widths (0 disables)."),
                new("Tracking / Leading", "double", "0 / 1.1", "Letter spacing in em and line height multiplier (1.4 for Paragraph)."),
                new("WaveColor", "Color?", "null", "OKLab peak lift tint color (null defaults to Arc Accent token)."),
                new("Continuous", "bool", "false", "Layers a gentle continuous ambient sine ripple alongside interactive hover waves."),
            ],
            Guidance: "Use WaveText for expressive hero headings and tactile interactive titles. Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string name, double fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static WaveTextVariant ParseVariant(string value) => value switch
    {
        "Bounce" => WaveTextVariant.Bounce,
        "Scatter" => WaveTextVariant.Scatter,
        _ => WaveTextVariant.Wave,
    };

    private static WaveTextTrigger ParseTrigger(string value) => value switch
    {
        "Hover" => WaveTextTrigger.Hover,
        "InView" => WaveTextTrigger.InView,
        "Manual" => WaveTextTrigger.Manual,
        _ => WaveTextTrigger.Both,
    };

    private static WaveTextLevel ParseLevel(string value) => value switch
    {
        "H1" => WaveTextLevel.H1,
        "H3" => WaveTextLevel.H3,
        "Paragraph" => WaveTextLevel.Paragraph,
        _ => WaveTextLevel.H2,
    };

    private sealed partial class WaveTextPlaygroundDemo : Component
    {
        private WaveText? _waveInstance;

        public WaveTextVariant Variant { get; set; } = WaveTextVariant.Wave;
        public WaveTextTrigger Trigger { get; set; } = WaveTextTrigger.Both;
        public WaveTextLevel Level { get; set; } = WaveTextLevel.H2;
        public double Amplitude { get; set; } = 0.4;
        public int StaggerMs { get; set; } = 32;
        public bool Continuous { get; set; }
        public bool Interactive { get; set; } = true;

        protected override Node Build()
        {
            var wave = new WaveText
            {
                Text = "Motion with weight",
                Variant = Variant,
                Trigger = Trigger,
                Level = Level,
                Amplitude = Amplitude,
                Stagger = TimeSpan.FromMilliseconds(StaggerMs),
                Continuous = Continuous,
                Interactive = Interactive,
            };
            _waveInstance = wave;

            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    wave,
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => _waveInstance?.Play(0),
                                Children = [new UIText("Play from start")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _waveInstance?.Play(Math.Max(0, (_waveInstance?.LetterCount ?? 1) / 2)),
                                Children = [new UIText("Ripple from center")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class WaveTextVariantsShowcaseDemo : Component
    {
        private WaveText? _waveRef;
        private WaveText? _bounceRef;
        private WaveText? _scatterRef;

        protected override Node Build()
        {
            var wave = new WaveText { Text = "Travelling spring wave", Variant = WaveTextVariant.Wave, Level = WaveTextLevel.H3, Trigger = WaveTextTrigger.Hover };
            var bounce = new WaveText { Text = "Gravity bounce & squash", Variant = WaveTextVariant.Bounce, Level = WaveTextLevel.H3, Trigger = WaveTextTrigger.Hover };
            var scatter = new WaveText { Text = "Playful scatter burst", Variant = WaveTextVariant.Scatter, Level = WaveTextLevel.H3, Trigger = WaveTextTrigger.Hover };
            _waveRef = wave;
            _bounceRef = bounce;
            _scatterRef = scatter;

            return new Div
            {
                Class = "flex flex-col items-start gap-4",
                Children =
                [
                    Row("Wave", wave, () => _waveRef?.Play()),
                    Row("Bounce", bounce, () => _bounceRef?.Play()),
                    Row("Scatter", scatter, () => _scatterRef?.Play()),
                ],
            };
        }

        private static Div Row(string label, WaveText control, Action onPlay) => new()
        {
            Class = "flex flex-wrap items-center gap-4",
            Children =
            [
                new ArcButton
                {
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Secondary,
                    OnClick = _ => onPlay(),
                    Children = [new UIText($"Play {label}")],
                },
                control,
            ],
        };
    }
}
