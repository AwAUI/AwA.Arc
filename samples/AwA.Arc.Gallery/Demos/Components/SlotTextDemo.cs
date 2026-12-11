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
/// Dedicated 1:1 ArcGallery showcase for <see cref="SlotText"/>, overriding <c>"slot-text"</c> with
/// an interactive slot-reel Playground, directional numeric &amp; currency ticker, alphabetic word-shuffle
/// demo, hover/trigger replay cards, and tabular KPI readouts.
/// </summary>
public static partial class SlotTextDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("slot-text", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "SlotText",
            [
                new PlaygroundKnob("Spins", PlaygroundKnobKind.Number, 1, Group: "Motion", Min: 0, Max: 3, Step: 1, IsInteger: true),
                new PlaygroundKnob("DurationMs", PlaygroundKnobKind.Number, 900, Group: "Motion", Min: 200, Max: 1600, Step: 100, IsInteger: true),
                new PlaygroundKnob("StaggerMs", PlaygroundKnobKind.Number, 70, Group: "Motion", Min: 0, Max: 150, Step: 10, IsInteger: true),
                new PlaygroundKnob(
                    "Align",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "Layout",
                    Choices:
                    [
                        new("Auto", "Auto"),
                        new("End", "End"),
                        new("Start", "Start"),
                    ]),
                new PlaygroundKnob("Tabular", PlaygroundKnobKind.Switch, true, Group: "Layout"),
                new PlaygroundKnob("ReplayOnHover", PlaygroundKnobKind.Switch, false, Group: "Interaction"),
                new PlaygroundKnob("Announce", PlaygroundKnobKind.Switch, false, Group: "Accessibility"),
            ],
            (values, _) => new SlotTextPlaygroundDemo
            {
                Spins = KnobInt(values, "Spins", 1),
                DurationMs = KnobInt(values, "DurationMs", 900),
                StaggerMs = KnobInt(values, "StaggerMs", 70),
                Align = ParseAlign(KnobString(values, "Align", "Auto")),
                Tabular = KnobBool(values, "Tabular", true),
                ReplayOnHover = KnobBool(values, "ReplayOnHover", false),
                Announce = KnobBool(values, "Announce", false),
            },
            values =>
            {
                int spins = KnobInt(values, "Spins", 1);
                int durationMs = KnobInt(values, "DurationMs", 900);
                int staggerMs = KnobInt(values, "StaggerMs", 70);
                string align = KnobString(values, "Align", "Auto");
                bool tabular = KnobBool(values, "Tabular", true);
                bool replayOnHover = KnobBool(values, "ReplayOnHover", false);
                bool announce = KnobBool(values, "Announce", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<SlotText Value=\"@_amount.Value\" Format=\"@(n => $\"${n:#,##0.00}\")\"");
                if (spins != 1) sb.Append($" Spins=\"{spins}\"");
                if (durationMs != 900) sb.Append($" Duration=\"@TimeSpan.FromMilliseconds({durationMs})\"");
                if (staggerMs != 70) sb.Append($" Stagger=\"@TimeSpan.FromMilliseconds({staggerMs})\"");
                if (!string.Equals(align, "Auto", StringComparison.Ordinal)) sb.Append($" Align=\"SlotTextAlign.{align}\"");
                if (!tabular) sb.Append(" Tabular=\"false\"");
                if (replayOnHover) sb.Append(" ReplayOnHover=\"true\"");
                if (announce) sb.Append(" Announce=\"true\"");
                sb.AppendLine(" Class=\"text-4xl font-bold tracking-tight\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                int spins = KnobInt(values, "Spins", 1);
                int durationMs = KnobInt(values, "DurationMs", 900);
                int staggerMs = KnobInt(values, "StaggerMs", 70);
                string align = KnobString(values, "Align", "Auto");
                bool tabular = KnobBool(values, "Tabular", true);
                bool replayOnHover = KnobBool(values, "ReplayOnHover", false);
                bool announce = KnobBool(values, "Announce", false);

                var sb = new StringBuilder();
                sb.AppendLine("new SlotText");
                sb.AppendLine("{");
                sb.AppendLine("    Value = 14_820.50,");
                sb.AppendLine("    Format = n => $\"${n:#,##0.00}\",");
                if (spins != 1) sb.AppendLine($"    Spins = {spins},");
                if (durationMs != 900) sb.AppendLine($"    Duration = TimeSpan.FromMilliseconds({durationMs}),");
                if (staggerMs != 70) sb.AppendLine($"    Stagger = TimeSpan.FromMilliseconds({staggerMs}),");
                if (!string.Equals(align, "Auto", StringComparison.Ordinal)) sb.AppendLine($"    Align = SlotTextAlign.{align},");
                if (!tabular) sb.AppendLine("    Tabular = false,");
                if (replayOnHover) sb.AppendLine("    ReplayOnHover = true,");
                if (announce) sb.AppendLine("    Announce = true,");
                sb.AppendLine("    Class = \"text-4xl font-bold tracking-tight\",");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Mechanical slot-machine reel text",
                    "Every character is an independent reel rendered on a retained DrawingSurface with cached glyphs, vertical edge-fade masking, and velocity-proportional motion blur — running with zero per-frame DOM rebuilds. Leading currency symbols stay pinned while digits roll directionally and new columns spring in cleanly.",
                    _ => new SlotTextPlaygroundDemo(),
                    """
                    new SlotText
                    {
                        Value = 14_820.50,
                        Format = n => $"${n:#,##0.00}",
                        Spins = 1,
                        Duration = TimeSpan.FromSeconds(0.9),
                        Stagger = TimeSpan.FromSeconds(0.07),
                        Class = "text-4xl font-bold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <SlotText Value="@_amount.Value"
                                  Format="@(n => $"${n:#,##0.00}")"
                                  Class="text-4xl font-bold tracking-tight text-foreground" />
                        <div class="flex flex-wrap items-center justify-center gap-2">
                            <Button Size="ControlSize.Small" Variant="ButtonVariant.Primary" OnClick="@(_ => _amount.Update(v => v + 345.25))">+$345.25</Button>
                            <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 999.00)">$999.00</Button>
                            <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 1000.00)">$1,000.00</Button>
                        </div>
                    </div>

                    @code {
                        readonly State<double> _amount = new(14_820.50);
                    }
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Alphabetic shuffle & length morphing",
                    "Text values match reels from the start, shuffle letters deterministically through their own case, and spring-shrink departing reels cleanly.",
                    _ => new SlotTextWordShuffleDemo(),
                    """
                    new SlotText
                    {
                        Value = statusWord,
                        Align = SlotTextAlign.Start,
                        Spins = 1,
                        Class = "text-3xl font-bold tracking-tight",
                    };
                    """),
                new ComponentDemoSection(
                    "Hover replay & tabular KPI strip",
                    "Enable ReplayOnHover for tactile metric cards, and keep Tabular = true so numeric readouts never jitter horizontally.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            MetricCard("MRR (hover to spin)", new SlotText { Value = 128_450, Format = n => $"${n:#,##0}", ReplayOnHover = true, Class = "text-2xl font-bold text-foreground" }),
                            MetricCard("Release tag", new SlotText { Text = "v2.4.0", ReplayOnHover = true, Class = "text-2xl font-bold text-accent" }),
                            MetricCard("P99 Latency", new SlotText { Value = 18.4, Format = n => $"{n:0.0} ms", ReplayOnHover = true, Class = "text-2xl font-bold text-foreground" }),
                        ],
                    },
                    """
                    new SlotText { Value = 128_450, Format = n => $"${n:#,##0}", ReplayOnHover = true };
                    new SlotText { Text = "v2.4.0", ReplayOnHover = true, Class = "text-accent" };
                    new SlotText { Value = 18.4, Format = n => $"{n:0.0} ms", ReplayOnHover = true };
                    """),
            ],
            [
                new("Value", "object?", "null", "Number or text to display. Numbers go through Format (default en-US grouping); takes precedence over Text when non-null."),
                new("Text", "string", "\"\"", "Target string readout when Value is null."),
                new("Format", "Func<double, string>?", "null", "Custom formatter for numeric Value (null uses en-US #,##0.###)."),
                new("Duration", "TimeSpan", "0.9s", "Spin duration for the first reel; later reels add Stagger each."),
                new("Stagger", "TimeSpan", "0.07s", "Delay between reels stopping left-to-right."),
                new("Spins", "int", "1", "Extra full turns a digit reel makes before landing (0 rolls straight to target)."),
                new("Align", "SlotTextAlign?", "null", "End matches reels from the last char (numbers); Start matches from the first (text)."),
                new("ReplayOnHover", "bool", "false", "Replays a slot spin across all reels on pointer enter with zero DOM rebuilds."),
                new("Announce", "bool", "false", "Sets aria-live=\"polite\" to announce updated values to screen readers."),
                new("Tabular", "bool", "true", "Enables tabular numeral font features (tnum) for zero horizontal jitter."),
            ],
            Guidance: "Use SlotText for high-impact metric reveals, prices, release tags, and status transitions. Digits turn directionally through the wheel while letters shuffle deterministically — all painted directly on DrawingSurface with zero per-frame DOM rebuilds.");
    }

    private static Div MetricCard(string title, Node slot) => new()
    {
        Class = "flex min-w-[172px] flex-col gap-1.5 rounded-card border border-border bg-surface p-4",
        Children =
        [
            new Span { Class = "text-xs font-medium text-muted", Children = [new UIText(title)] },
            slot,
        ],
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static SlotTextAlign? ParseAlign(string value) => value switch
    {
        "Start" => SlotTextAlign.Start,
        "End" => SlotTextAlign.End,
        _ => null,
    };

    private sealed partial class SlotTextPlaygroundDemo : Component
    {
        private readonly State<double> _amount = new(14_820.50);
        private readonly State<int> _replayKey = new(0);

        public int Spins { get; set; } = 1;
        public int DurationMs { get; set; } = 900;
        public int StaggerMs { get; set; } = 70;
        public SlotTextAlign? Align { get; set; }
        public bool Tabular { get; set; } = true;
        public bool ReplayOnHover { get; set; }
        public bool Announce { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-5",
                Children =
                [
                    new SlotText
                    {
                        Value = _amount.Value,
                        Format = static n => $"${n:#,##0.00}",
                        Spins = Spins,
                        Duration = TimeSpan.FromMilliseconds(DurationMs),
                        Stagger = TimeSpan.FromMilliseconds(StaggerMs),
                        Align = Align,
                        Tabular = Tabular,
                        ReplayOnHover = ReplayOnHover,
                        Announce = Announce,
                        ReplayKey = _replayKey.Value,
                        Class = "text-4xl font-bold tracking-tight text-foreground",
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
                                OnClick = _ => _amount.Update(v => Math.Max(0, v - 1_250.0)),
                                Children = [new UIText("-$1,250")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => _amount.Update(v => v + 345.25),
                                Children = [new UIText("+$345.25")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _amount.Value = 999.00,
                                Children = [new UIText("$999.00")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _amount.Value = 1_000.00,
                                Children = [new UIText("$1,000.00")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _replayKey.Update(k => k + 1),
                                Children = [new UIText("Replay spin")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class SlotTextWordShuffleDemo : Component
    {
        private static readonly string[] s_words = ["Launch", "Lift", "Deploy", "Shipped", "Orbit"];
        private readonly State<int> _index = new(0);

        protected override Node Build()
        {
            string word = s_words[_index.Value % s_words.Length];
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new SlotText
                    {
                        Value = word,
                        Align = SlotTextAlign.Start,
                        Spins = 1,
                        Class = "text-3xl font-bold tracking-tight text-foreground",
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => _index.Update(i => (i + 1) % s_words.Length),
                                Children = [new UIText("Next state")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _index.Value = 0,
                                Children = [new UIText("Launch")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _index.Value = 1,
                                Children = [new UIText("Lift")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _index.Value = 3,
                                Children = [new UIText("Shipped")],
                            },
                        ],
                    },
                ],
            };
        }
    }
}
