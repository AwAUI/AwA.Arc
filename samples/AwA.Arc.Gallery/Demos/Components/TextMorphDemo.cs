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
/// Dedicated 1:1 ArcGallery showcase for <see cref="TextMorph"/>, overriding <c>"text-morph"</c>
/// with an interactive kinetic glyph/word morph Playground (<c>Occurrence</c>, <c>PrefixSuffix</c>, <c>Word</c>),
/// deployment status pill with smooth container spring width, billing plan pricing with pinned currency/unit
/// affixes, and multi-line word-diff kinetic reflow.
/// </summary>
public static partial class TextMorphDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("text-morph", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "TextMorph",
            [
                new PlaygroundKnob(
                    "Matching",
                    PlaygroundKnobKind.Choice,
                    "Occurrence",
                    Group: "Diff",
                    Choices:
                    [
                        new("Occurrence", "Occurrence"),
                        new("PrefixSuffix", "PrefixSuffix"),
                        new("Word", "Word"),
                    ]),
                new PlaygroundKnob(
                    "Spring",
                    PlaygroundKnobKind.Choice,
                    "Morph",
                    Group: "Motion",
                    Choices:
                    [
                        new("Morph", "Morph"),
                        new("Smooth", "Smooth"),
                        new("Snappy", "Snappy"),
                        new("Gentle", "Gentle"),
                    ]),
                new PlaygroundKnob("BlurRadius", PlaygroundKnobKind.Number, 4, Group: "Motion", Min: 0, Max: 8, Step: 1, IsInteger: true),
                new PlaygroundKnob("Wrap", PlaygroundKnobKind.Switch, false, Group: "Layout"),
            ],
            (values, _) => new InteractiveTextMorphPlayground
            {
                Matching = ParseMatching(KnobString(values, "Matching", "Occurrence")),
                Spring = ParseSpring(KnobString(values, "Spring", "Morph")),
                BlurRadius = KnobInt(values, "BlurRadius", 4),
                Wrap = KnobBool(values, "Wrap", false),
            },
            values =>
            {
                string matching = KnobString(values, "Matching", "Occurrence");
                string spring = KnobString(values, "Spring", "Morph");
                int blur = KnobInt(values, "BlurRadius", 4);
                bool wrap = KnobBool(values, "Wrap", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<TextMorph Text=\"@_statuses[_index.Value]\"");
                if (!string.Equals(matching, "Occurrence", StringComparison.Ordinal)) sb.Append($" Matching=\"TextMorphMatching.{matching}\"");
                if (!string.Equals(spring, "Morph", StringComparison.Ordinal)) sb.Append($" Spring=\"ArcSpring.{spring}\"");
                if (blur != 4) sb.Append($" BlurRadius=\"{blur}\"");
                if (wrap) sb.Append(" Wrap=\"true\"");
                sb.Append(" Class=\"text-2xl font-semibold tracking-tight\" />");
                return sb.ToString();
            },
            values =>
            {
                string matching = KnobString(values, "Matching", "Occurrence");
                string spring = KnobString(values, "Spring", "Morph");
                int blur = KnobInt(values, "BlurRadius", 4);
                bool wrap = KnobBool(values, "Wrap", false);

                var sb = new StringBuilder();
                sb.AppendLine("new TextMorph");
                sb.AppendLine("{");
                sb.AppendLine("    Text = currentStatus,");
                sb.AppendLine($"    Matching = TextMorphMatching.{matching},");
                if (!string.Equals(spring, "Morph", StringComparison.Ordinal)) sb.AppendLine($"    Spring = ArcSpring.{spring},");
                if (blur != 4) sb.AppendLine($"    BlurRadius = {blur},");
                if (wrap) sb.AppendLine("    Wrap = true,");
                sb.AppendLine("    Class = \"text-2xl font-semibold tracking-tight\",");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Kinetic status morph",
                    "Shared characters glide smoothly on ArcSpring.Morph while exiting letters blur and lift away and new letters stagger-rise into focus. Container width follows on the same spring with zero per-frame DOM rebuilds.",
                    _ => new InteractiveTextMorphPlayground(),
                    """
                    new TextMorph
                    {
                        Text = statuses[index],
                        Matching = TextMorphMatching.Occurrence,
                        Spring = ArcSpring.Morph,
                        Class = "text-2xl font-semibold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextMorph Text="@_statuses[_index.Value]" Class="text-2xl font-semibold tracking-tight" />
                        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@NextStatus">Next status</Button>
                    </div>

                    @code {
                        static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
                        readonly State<int> _index = new(0);
                        void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
                    }
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Prefix and suffix pricing",
                    "Pin shared leading and trailing runs (>= 2 chars) with Matching = PrefixSuffix so currency signs and billing units glide smoothly while only the changed digits morph.",
                    _ => new PrefixSuffixPricingDemo(),
                    """
                    string[] prices = ["$12 / month", "$120 / year", "$10 / month"];

                    new TextMorph
                    {
                        Text = prices[index],
                        Matching = TextMorphMatching.PrefixSuffix,
                        Class = "text-2xl font-semibold tracking-tight tabular-nums",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextMorph Text="@_prices[_index.Value]"
                                   Matching="TextMorphMatching.PrefixSuffix"
                                   Class="text-2xl font-semibold tracking-tight tabular-nums" />
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@ChangePlan">Change plan</Button>
                    </div>

                    @code {
                        static readonly string[] _prices = ["$12 / month", "$120 / year", "$10 / month"];
                        readonly State<int> _index = new(0);
                        void ChangePlan(PointerEvent _) => _index.Update(v => (v + 1) % _prices.Length);
                    }
                    """),
                new ComponentDemoSection(
                    "Word-level multi-line morph",
                    "With Matching = Word and Wrap = true, shared words spring smoothly across X and Y coordinates while exiting words fade+blur out, entering words rise+sharpen in, and container height springs cleanly.",
                    _ => new WordWrapMorphDemo(),
                    """
                    new TextMorph
                    {
                        Text = headlines[index],
                        Matching = TextMorphMatching.Word,
                        Wrap = true,
                        Class = "text-xl font-semibold tracking-tight",
                    };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Target string morphed smoothly from the previous value."),
                new("Matching", "TextMorphMatching", "Occurrence", "Token pairing strategy: Occurrence (per-char), PrefixSuffix (pinned ends), or Word (word-level X/Y glide)."),
                new("Wrap", "bool", "false", "Enables multi-line wrapping with smooth container width and height spring interpolation."),
                new("Spring", "ArcSpring", "Morph", "Spring preset driving token glide and container size transitions."),
                new("BlurRadius", "double", "4.0", "Peak blur radius in px for entering and exiting tokens (0 disables blur)."),
                new("EnterRiseEm", "double", "0.14", "Vertical rise distance for entering tokens in em (TextMorphToken.EnterRiseEm)."),
                new("ExitLiftEm", "double", "0.10", "Vertical lift distance for exiting tokens in em (TextMorphToken.ExitLiftEm)."),
                new("Leading", "double", "0", "Optional explicit line-height multiplier (0 uses inherited font metrics)."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the root container."),
            ],
            Guidance: "Use TextMorph for concise status pills, button labels, plan prices, and morphing subheadlines. Inherits foreground color via text-current and animates with zero per-frame DOM rebuilds.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static TextMorphMatching ParseMatching(string name) => name switch
    {
        "PrefixSuffix" => TextMorphMatching.PrefixSuffix,
        "Word" => TextMorphMatching.Word,
        _ => TextMorphMatching.Occurrence,
    };

    private static ArcSpring ParseSpring(string name) => name switch
    {
        "Smooth" => ArcSpring.Smooth,
        "Snappy" => ArcSpring.Snappy,
        "Gentle" => ArcSpring.Gentle,
        "Responsive" => ArcSpring.Responsive,
        _ => ArcSpring.Morph,
    };

    private sealed partial class InteractiveTextMorphPlayground : Component
    {
        private static readonly string[] s_statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
        private readonly State<int> _index = new(0);

        public TextMorphMatching Matching { get; set; } = TextMorphMatching.Occurrence;
        public ArcSpring Spring { get; set; } = ArcSpring.Morph;
        public double BlurRadius { get; set; } = 4.0;
        public bool Wrap { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center justify-center rounded-pill border border-border bg-surface px-6 py-3 shadow-resting",
                        Children =
                        [
                            new TextMorph
                            {
                                Text = s_statuses[_index.Value],
                                Matching = Matching,
                                Spring = Spring,
                                BlurRadius = BlurRadius,
                                Wrap = Wrap,
                                Class = "text-2xl font-semibold tracking-tight text-foreground",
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
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => _index.Update(v => (v + 1) % s_statuses.Length),
                                Children = [new UIText("Next status")],
                            },
                            PresetButton("Deploy", 0),
                            PresetButton("Deploying", 1),
                            PresetButton("Deployed", 2),
                            PresetButton("Rolled back", 3),
                        ],
                    },
                ],
            };
        }

        private ArcButton PresetButton(string label, int idx) => new()
        {
            Variant = _index.Value == idx ? ButtonVariant.Secondary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => _index.Value = idx,
            Children = [new UIText(label)],
        };
    }

    private sealed partial class PrefixSuffixPricingDemo : Component
    {
        private static readonly string[] s_prices = ["$12 / month", "$120 / year", "$10 / month", "$990 / year"];
        private readonly State<int> _index = new(0);

        protected override Node Build() => new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "rounded-card border border-border bg-surface px-6 py-4",
                    Children =
                    [
                        new TextMorph
                        {
                            Text = s_prices[_index.Value],
                            Matching = TextMorphMatching.PrefixSuffix,
                            Class = "text-2xl font-semibold tracking-tight tabular-nums text-foreground",
                        },
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _index.Update(v => (v + 1) % s_prices.Length),
                    Children = [new UIText("Cycle plan price")],
                },
            ],
        };
    }

    private sealed partial class WordWrapMorphDemo : Component
    {
        private static readonly string[] s_phrases =
        [
            "Physical spring motion makes interfaces feel alive",
            "Physical spring motion keeps every word anchored cleanly across wrapped lines",
            "Kinetic typography feels alive",
        ];

        private readonly State<int> _index = new(0);

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-md flex-col items-start gap-4",
            Children =
            [
                new Div
                {
                    Class = "w-full rounded-card border border-border bg-surface p-5",
                    Children =
                    [
                        new TextMorph
                        {
                            Text = s_phrases[_index.Value],
                            Matching = TextMorphMatching.Word,
                            Wrap = true,
                            Leading = 1.3,
                            Class = "text-xl font-semibold tracking-tight text-foreground",
                        },
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _index.Update(v => (v + 1) % s_phrases.Length),
                    Children = [new UIText("Morph phrase")],
                },
            ],
        };
    }
}
