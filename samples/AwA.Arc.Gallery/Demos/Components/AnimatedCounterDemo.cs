using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="AnimatedCounter"/>, overriding <c>"animated-counter"</c>
/// with an interactive odometer &amp; spring-counting Playground, billing headline KPI trio, falloff &amp;
/// directional-turn comparison, staggered zero-to-value reveal, and culture/compact/custom-formatter readouts.
/// </summary>
public static partial class AnimatedCounterDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("animated-counter", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AnimatedCounter",
            [
                new PlaygroundKnob("UseRollingDigits", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob(
                    "Spring",
                    PlaygroundKnobKind.Choice,
                    "Smooth",
                    Group: "Motion",
                    Choices:
                    [
                        new("Smooth", "Smooth"),
                        new("Snappy", "Snappy"),
                        new("Gentle", "Gentle"),
                        new("Responsive", "Responsive"),
                    ]),
                new PlaygroundKnob(
                    "Falloff",
                    PlaygroundKnobKind.Choice,
                    "Linear",
                    Group: "Wheel",
                    Choices:
                    [
                        new("Linear", "Linear"),
                        new("Eased", "Eased"),
                        new("None", "None"),
                    ]),
                new PlaygroundKnob("IsShortestTurn", PlaygroundKnobKind.Switch, false, Group: "Wheel"),
                new PlaygroundKnob("UseGrouping", PlaygroundKnobKind.Switch, true, Group: "Formatting"),
                new PlaygroundKnob("Compact", PlaygroundKnobKind.Switch, false, Group: "Formatting"),
                new PlaygroundKnob("Decimals", PlaygroundKnobKind.Number, 0, Group: "Formatting", Min: 0, Max: 3, Step: 1, IsInteger: true),
                new PlaygroundKnob("Prefix", PlaygroundKnobKind.Text, "$", Group: "Formatting", Presets: ["$", "€", ""]),
                new PlaygroundKnob("Suffix", PlaygroundKnobKind.Text, "", Group: "Formatting", Presets: ["", "%", " USD"]),
                new PlaygroundKnob(
                    "CultureName",
                    PlaygroundKnobKind.Choice,
                    "en-US",
                    Group: "Formatting",
                    Choices:
                    [
                        new("en-US", "en-US"),
                        new("de-DE", "de-DE"),
                        new("fr-FR", "fr-FR"),
                    ]),
            ],
            (values, _) => new InteractiveCounterPlaygroundDemo
            {
                UseRollingDigits = KnobBool(values, "UseRollingDigits", true),
                Spring = ParseSpring(KnobString(values, "Spring", "Smooth")),
                Falloff = ParseFalloff(KnobString(values, "Falloff", "Linear")),
                IsShortestTurn = KnobBool(values, "IsShortestTurn", false),
                UseGrouping = KnobBool(values, "UseGrouping", true),
                Compact = KnobBool(values, "Compact", false),
                Decimals = KnobInt(values, "Decimals", 0),
                Prefix = KnobString(values, "Prefix", "$"),
                Suffix = KnobString(values, "Suffix", ""),
                CultureName = KnobString(values, "CultureName", "en-US"),
            },
            values =>
            {
                bool rolling = KnobBool(values, "UseRollingDigits", true);
                string spring = KnobString(values, "Spring", "Smooth");
                string falloff = KnobString(values, "Falloff", "Linear");
                bool shortest = KnobBool(values, "IsShortestTurn", false);
                bool grouping = KnobBool(values, "UseGrouping", true);
                bool compact = KnobBool(values, "Compact", false);
                int decimals = KnobInt(values, "Decimals", 0);
                string prefix = KnobString(values, "Prefix", "$");
                string suffix = KnobString(values, "Suffix", "");
                string culture = KnobString(values, "CultureName", "en-US");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<AnimatedCounter Label=\"Monthly recurring revenue\" Value=\"@_value.Value\"");
                if (!string.IsNullOrEmpty(prefix)) sb.Append($" Prefix=\"{EscapeAttr(prefix)}\"");
                if (!string.IsNullOrEmpty(suffix)) sb.Append($" Suffix=\"{EscapeAttr(suffix)}\"");
                if (compact) sb.Append(" Compact=\"true\"");
                else if (decimals > 0) sb.Append($" Decimals=\"{decimals}\"");
                if (!grouping) sb.Append(" UseGrouping=\"false\"");
                if (!string.Equals(culture, "en-US", StringComparison.Ordinal)) sb.Append($" CultureName=\"{culture}\"");
                if (!rolling) sb.Append(" UseRollingDigits=\"false\"");
                if (!string.Equals(spring, "Smooth", StringComparison.Ordinal)) sb.Append($" Spring=\"ArcSpring.{spring}\"");
                if (rolling && !string.Equals(falloff, "Linear", StringComparison.Ordinal)) sb.Append($" Falloff=\"RollingDigitsFalloff.{falloff}\"");
                if (rolling && shortest) sb.Append(" IsShortestTurn=\"true\"");
                sb.AppendLine(" Class=\"text-4xl font-bold tracking-tight\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                bool rolling = KnobBool(values, "UseRollingDigits", true);
                string spring = KnobString(values, "Spring", "Smooth");
                string falloff = KnobString(values, "Falloff", "Linear");
                bool shortest = KnobBool(values, "IsShortestTurn", false);
                bool grouping = KnobBool(values, "UseGrouping", true);
                bool compact = KnobBool(values, "Compact", false);
                int decimals = KnobInt(values, "Decimals", 0);
                string prefix = KnobString(values, "Prefix", "$");
                string suffix = KnobString(values, "Suffix", "");
                string culture = KnobString(values, "CultureName", "en-US");

                var sb = new StringBuilder();
                sb.AppendLine("new AnimatedCounter");
                sb.AppendLine("{");
                sb.AppendLine("    Label = \"Monthly recurring revenue\",");
                sb.AppendLine("    Value = 48_250,");
                if (!string.IsNullOrEmpty(prefix)) sb.AppendLine($"    Prefix = \"{EscapeCSharp(prefix)}\",");
                if (!string.IsNullOrEmpty(suffix)) sb.AppendLine($"    Suffix = \"{EscapeCSharp(suffix)}\",");
                if (compact) sb.AppendLine("    Compact = true,");
                else if (decimals > 0) sb.AppendLine($"    Decimals = {decimals},");
                if (!grouping) sb.AppendLine("    UseGrouping = false,");
                if (!string.Equals(culture, "en-US", StringComparison.Ordinal)) sb.AppendLine($"    CultureName = \"{culture}\",");
                sb.AppendLine($"    UseRollingDigits = {(rolling ? "true" : "false")},");
                sb.AppendLine($"    Spring = ArcSpring.{spring},");
                if (rolling && !string.Equals(falloff, "Linear", StringComparison.Ordinal))
                    sb.AppendLine($"    Falloff = RollingDigitsFalloff.{falloff},");
                if (rolling && shortest)
                    sb.AppendLine("    IsShortestTurn = true,");
                sb.AppendLine("    Class = \"text-4xl font-bold tracking-tight\",");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Directional odometer & spring counter",
                    "Place-value-keyed rolling drums rendered on a retained DrawingSurface with zero per-frame DOM rebuilds. Watch individual digits turn in the direction of change and separator columns morph smoothly across digit-count boundaries (999 ↔ 1,000).",
                    _ => new InteractiveCounterPlaygroundDemo(),
                    """
                    new AnimatedCounter
                    {
                        Label = "Monthly recurring revenue",
                        Value = 48_250,
                        Prefix = "$",
                        Decimals = 0,
                        UseRollingDigits = true,
                        Spring = ArcSpring.Smooth,
                        Class = "text-4xl font-bold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <AnimatedCounter Label="Monthly recurring revenue"
                                         Value="@_value.Value"
                                         Prefix="$"
                                         UseRollingDigits="true"
                                         Class="text-4xl font-bold tracking-tight" />
                        <div class="flex flex-wrap items-center justify-center gap-2">
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v - 1_000))">-1,000</Button>
                            <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 1_000))">+1,000</Button>
                            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
                        </div>
                    </div>

                    @code {
                        readonly State<double> _value = new(48_250);
                    }
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Billing headline trio",
                    "Roll Revenue, Active users, and Conversion simultaneously with tabular numeral alignment so neighbouring KPI cards never jitter.",
                    _ => new BillingHeadlineTrioDemo(),
                    """
                    new AnimatedCounter { Label = "Revenue", Value = revenue, Prefix = "$", Decimals = 0 };
                    new AnimatedCounter { Label = "Active users", Value = users, Decimals = 0 };
                    new AnimatedCounter { Label = "Conversion", Value = rate, Decimals = 2, Suffix = "%" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center justify-center gap-4">
                        <AnimatedCounter Label="Revenue" Value="@_revenue.Value" Prefix="$" Decimals="0" Class="text-3xl font-bold" />
                        <AnimatedCounter Label="Active users" Value="@_users.Value" Decimals="0" Class="text-3xl font-bold" />
                        <AnimatedCounter Label="Conversion" Value="@_rate.Value" Decimals="2" Suffix="%" Class="text-3xl font-bold" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Falloff curves & shortest-turn wheels",
                    "Compare Linear (1 - d), Eased (number-field curve), and None (solid clipped strip) falloffs alongside shortest-turn wheel wrapping and staggered zero-to-value reveal.",
                    _ => new FalloffComparisonDemo(),
                    """
                    new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.Linear };
                    new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.Eased };
                    new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.None, GlyphPitch = 1.15 };
                    new AnimatedCounter { Value = count, IsShortestTurn = true };
                    """),
                new ComponentDemoSection(
                    "Compact, locale & custom formatters",
                    "Switch between Compact K/M/B notation, locale-aware separators (en-US / de-DE), negative deltas, and arbitrary ValueFormatter lambdas.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-5",
                        Children =
                        [
                            MetricCard("Compact notation", new AnimatedCounter { Value = 148_200, Compact = true, Class = "text-2xl font-bold" }),
                            MetricCard("European locale", new AnimatedCounter { Value = 12_480.75, Decimals = 2, Prefix = "€", CultureName = "de-DE", Class = "text-2xl font-bold" }),
                            MetricCard("Signed delta", new AnimatedCounter { Value = -14.2, Format = "+0.0;-0.0;0.0", Suffix = " ms", Class = "text-2xl font-bold" }),
                            MetricCard("Custom formatter", new AnimatedCounter { Value = 99.94, ValueFormatter = v => $"SLA {v:0.00}%", Class = "text-2xl font-bold" }),
                        ],
                    },
                    """
                    new AnimatedCounter { Value = 148_200, Compact = true };
                    new AnimatedCounter { Value = 12_480.75, Decimals = 2, Prefix = "€", CultureName = "de-DE" };
                    new AnimatedCounter { Value = -14.2, Format = "+0.0;-0.0;0.0", Suffix = " ms" };
                    new AnimatedCounter { Value = 99.94, ValueFormatter = v => $"SLA {v:0.00}%" };
                    """),
            ],
            [
                new("Value", "double", "0", "Target numeric value that rolls or interpolates smoothly on change."),
                new("Label", "string?", "null", "Optional accessible label rendered above the counter with blur-swap crossfade and 8px bottom margin."),
                new("Prefix", "string?", "null", "Optional text placed before the number (e.g. \"$\", \"€\")."),
                new("Suffix", "string?", "null", "Optional text placed after the number (e.g. \"%\", \" USD\", \" ms\")."),
                new("Decimals", "int?", "null", "Digits after the decimal point (negative counts as 0). Overrides default Format when set."),
                new("Format", "string", "\"N0\"", "Standard .NET numeric format string used when Decimals is null and Compact is false."),
                new("UseGrouping", "bool", "true", "Enables thousand grouping separators when formatting via Decimals or default Format."),
                new("CultureName", "string", "\"en-US\"", "Formatting culture controlling decimal and grouping separators."),
                new("Compact", "bool", "false", "Formats large values via ArcFormatting.Compact (K/M/B)."),
                new("ValueFormatter", "Func<double, string>?", "null", "Optional custom formatter taking highest precedence over Compact/Decimals/Format."),
                new("UseRollingDigits", "bool", "true", "True = place-value directional odometer wheels; false = continuous spring numeric counting."),
                new("Spring", "ArcSpring", "Smooth", "Spring preset driving wheel turns and continuous counting."),
                new("Falloff", "RollingDigitsFalloff", "Linear", "Opacity falloff curve for rolling glyphs (Linear, Eased, or None)."),
                new("GlyphPitch", "double", "1.0", "Vertical spacing between neighbouring glyphs on a wheel in em."),
                new("IsShortestTurn", "bool", "false", "Wraps each digit wheel the short way around (9 → 2 goes +3) instead of following value direction."),
                new("AnimateOnView", "bool", "false", "Rolls every digit up from zero with staggered reveal spring on first mount under Full motion."),
                new("IsArmed", "bool", "false", "Holds wheels at zero until cleared to false to play the staggered zero-to-value reveal."),
                new("IsInstant", "bool", "false", "Jumps immediately on value change without rolling (useful while typing)."),
            ],
            Guidance: "Use AnimatedCounter for headline KPIs, live telemetry, and billing prices. Tabular cached glyphs keep column widths rock steady and animate at 60fps with zero per-frame DOM rebuilds.");
    }

    private static Div MetricCard(string title, Node counter) => new()
    {
        Class = "flex min-w-[164px] flex-col gap-1.5 rounded-card border border-border bg-surface p-4",
        Children =
        [
            new Span { Class = "text-xs font-medium text-muted", Children = [new UIText(title)] },
            counter,
        ],
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ArcSpring ParseSpring(string name) => name switch
    {
        "Snappy" => ArcSpring.Snappy,
        "Gentle" => ArcSpring.Gentle,
        "Responsive" => ArcSpring.Responsive,
        "Quick" => ArcSpring.Quick,
        "Settle" => ArcSpring.Settle,
        _ => ArcSpring.Smooth,
    };

    private static RollingDigitsFalloff ParseFalloff(string name) => name switch
    {
        "Eased" => RollingDigitsFalloff.Eased,
        "None" => RollingDigitsFalloff.None,
        _ => RollingDigitsFalloff.Linear,
    };

    private static string EscapeAttr(string value)
        => value.Replace("&", "&amp;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal);

    private static string EscapeCSharp(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);

    private sealed partial class InteractiveCounterPlaygroundDemo : Component
    {
        private readonly State<double> _value = new(48_250);
        private readonly State<int> _revealSeed = new(0);

        public bool UseRollingDigits { get; set; } = true;
        public ArcSpring Spring { get; set; } = ArcSpring.Smooth;
        public RollingDigitsFalloff Falloff { get; set; } = RollingDigitsFalloff.Linear;
        public bool IsShortestTurn { get; set; }
        public bool UseGrouping { get; set; } = true;
        public bool Compact { get; set; }
        public int Decimals { get; set; }
        public string Prefix { get; set; } = "$";
        public string Suffix { get; set; } = "";
        public string CultureName { get; set; } = "en-US";

        protected override Node Build()
        {
            double val = _value.Value;
            int seed = _revealSeed.Value;
            bool replayed = seed > 0;

            return new Div
            {
                Class = "flex flex-col items-center gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-2",
                        Children =
                        [
                            new AnimatedCounter
                            {
                                Key = $"hero-counter-{seed}",
                                Label = "Monthly recurring revenue",
                                Value = val,
                                Prefix = Prefix,
                                Suffix = Suffix,
                                Decimals = Compact ? null : Decimals,
                                Compact = Compact,
                                UseGrouping = UseGrouping,
                                CultureName = CultureName,
                                UseRollingDigits = UseRollingDigits,
                                Spring = Spring,
                                Falloff = Falloff,
                                IsShortestTurn = IsShortestTurn,
                                AnimateOnView = replayed,
                                Class = "text-4xl font-bold tracking-tight",
                            },
                            new Badge
                            {
                                Variant = UseRollingDigits ? BadgeVariant.Secondary : BadgeVariant.Default,
                                Children =
                                [
                                    new UIText(UseRollingDigits
                                        ? $"Odometer · {Falloff} · {Spring}"
                                        : $"Spring Counting · {Spring}"),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _value.Update(v => v - 1_000),
                                Children = [new UIText("-1,000")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => _value.Update(v => v + 125),
                                Children = [new UIText("+125")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _value.Update(v => v + 1_000),
                                Children = [new UIText("+1,000")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _value.Value = Math.Abs(_value.Peek() - 999) < 0.5 ? 1_000 : 999,
                                Children = [new UIText("999 ↔ 1,000")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _revealSeed.Update(s => s + 1),
                                Children = [new UIText("Replay reveal")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _value.Value = 48_250,
                                Children = [new UIText("Reset")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class BillingHeadlineTrioDemo : Component
    {
        private readonly State<double> _revenue = new(128_450);
        private readonly State<double> _users = new(14_820);
        private readonly State<double> _rate = new(4.82);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "min-w-[168px] rounded-card border border-border bg-surface p-4",
                                Children =
                                [
                                    new AnimatedCounter
                                    {
                                        Label = "Revenue",
                                        Value = _revenue.Value,
                                        Prefix = "$",
                                        Decimals = 0,
                                        Class = "text-3xl font-bold tracking-tight",
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "min-w-[168px] rounded-card border border-border bg-surface p-4",
                                Children =
                                [
                                    new AnimatedCounter
                                    {
                                        Label = "Active users",
                                        Value = _users.Value,
                                        Decimals = 0,
                                        Class = "text-3xl font-bold tracking-tight",
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "min-w-[168px] rounded-card border border-border bg-surface p-4",
                                Children =
                                [
                                    new AnimatedCounter
                                    {
                                        Label = "Conversion",
                                        Value = _rate.Value,
                                        Decimals = 2,
                                        Suffix = "%",
                                        Class = "text-3xl font-bold tracking-tight",
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ =>
                                {
                                    _revenue.Update(v => v + 3_420);
                                    _users.Update(v => v + 285);
                                    _rate.Update(v => Math.Round(v + 0.14, 2));
                                },
                                Children = [new UIText("Simulate growth")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ =>
                                {
                                    _revenue.Value = 128_450;
                                    _users.Value = 14_820;
                                    _rate.Value = 4.82;
                                },
                                Children = [new UIText("Reset")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class FalloffComparisonDemo : Component
    {
        private readonly State<double> _count = new(9);

        protected override Node Build()
        {
            double value = _count.Value;
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            MetricCard("Linear falloff", new AnimatedCounter
                            {
                                Value = value,
                                UseGrouping = false,
                                Falloff = RollingDigitsFalloff.Linear,
                                Class = "text-3xl font-bold",
                            }),
                            MetricCard("Eased falloff", new AnimatedCounter
                            {
                                Value = value,
                                UseGrouping = false,
                                Falloff = RollingDigitsFalloff.Eased,
                                GlyphPitch = 1.05,
                                Class = "text-3xl font-bold",
                            }),
                            MetricCard("None (solid strip)", new AnimatedCounter
                            {
                                Value = value,
                                UseGrouping = false,
                                Falloff = RollingDigitsFalloff.None,
                                GlyphPitch = 1.15,
                                Class = "text-3xl font-bold",
                            }),
                            MetricCard("Shortest turn", new AnimatedCounter
                            {
                                Value = value,
                                UseGrouping = false,
                                IsShortestTurn = true,
                                Class = "text-3xl font-bold",
                            }),
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => _count.Value = Math.Abs(_count.Peek() - 9) < 0.5 ? 2 : 9,
                                Children = [new UIText("Toggle 9 ↔ 2")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _count.Update(v => v + 1),
                                Children = [new UIText("+1")],
                            },
                        ],
                    },
                ],
            };
        }
    }
}
