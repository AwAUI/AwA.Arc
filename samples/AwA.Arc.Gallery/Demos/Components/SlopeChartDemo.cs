using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="SlopeChart"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the fallback Track 3 demo.
/// Showcases two-period before/after comparison, 4D morph-spring dataset switching with rolling rank arrows,
/// directional delta tinting vs story-line HighlightKey mode, cluster-centered label collision relaxation
/// with crisp 3-segment elbow leaders, hover/click spotlight isolation with inline delta pills and
/// spring-gliding tooltips, and an interactive Playground.
/// </summary>
public static partial class SlopeChartDemo
{
    public static readonly SlopeItem[] ChannelQ1Q2 =
    [
        new("search", "Organic search", 3.4, 5.8),
        new("email", "Lifecycle email", 6.1, 4.9),
        new("referral", "Partner referral", 4.2, 4.7),
        new("social", "Paid social", 2.8, 3.9),
        new("direct", "Direct", 5.0, 5.0),
    ];

    public static readonly SlopeItem[] ChannelQ2Q3 =
    [
        new("search", "Organic search", 5.8, 6.9),
        new("email", "Lifecycle email", 4.9, 6.2),
        new("referral", "Partner referral", 4.7, 3.8),
        new("social", "Paid social", 3.9, 5.1),
        new("direct", "Direct", 5.0, 4.4),
    ];

    public static readonly SlopeItem[] PackageAdoption =
    [
        new("core", "Core UI", 42, 74),
        new("charts", "Charts", 31, 58),
        new("editor", "Code Editor", 58, 49),
        new("mobile", "Mobile Kit", 22, 46),
        new("qr", "QrCode", 16, 38),
    ];

    public static readonly SlopeItem[] ClusteredLighthouse =
    [
        new("home", "Landing", 82, 99),
        new("docs", "Docs", 84, 98),
        new("atlas", "Atlas", 81, 97),
        new("charts", "Charts", 78, 96),
        new("legacy", "Legacy", 83, 76),
    ];

    private static readonly PlaygroundChoice[] s_colorModeChoices =
    [
        new("Auto", "Auto"),
        new("Directional", "Directional"),
        new("Neutral", "Neutral"),
    ];

    private static readonly PlaygroundChoice[] s_highlightChoices =
    [
        new("none", "None"),
        new("search", "Organic search"),
        new("email", "Lifecycle email"),
        new("social", "Paid social"),
    ];

    private static readonly PlaygroundChoice[] s_periodChoices =
    [
        new("q1q2", "Q1 → Q2"),
        new("q2q3", "Q2 → Q3"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("slope-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Conversion rate by channel",
                "Compare two periods on shared vertical rails with rolling rank badges, story-line HighlightKey emphasis, and smooth 4D morph-spring transitions when switching datasets. Hover, click to pin, or use ↑/↓/←/→/Home/End/Enter/Escape to inspect in end-value order.",
                _ => new ChannelConversionDemo(),
                """
                new SlopeChart
                {
                    Label = "Conversion rate by channel",
                    StartLabel = "Q1",
                    EndLabel = "Q2",
                    HighlightKey = "search",
                    ValueFormatter = v => $"{v:0.0}%",
                    ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
                    Items = channelItems,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Directional delta coloring & click pinning",
                "Without a HighlightKey, SlopeChart colors upward slopes in semantic Success, downward slopes in Danger, and flat items in neutral ink. Click any line or label to pin its spotlight and inline delta pill.",
                _ => new PackageAdoptionDemo(),
                """
                new SlopeChart
                {
                    Title = "Quarterly package adoption (%)",
                    Description = "Hover to preview · click or press Enter to pin",
                    StartLabel = "Q1 2026",
                    EndLabel = "Q4 2026",
                    ValueFormatter = v => $"{v:0}%",
                    Items = adoptionItems,
                    OnActiveChanged = (key, item) => InspectDelta(item),
                };
                """),
            new ComponentDemoSection(
                "Cluster-centered collision relaxation & elbow leaders",
                "Even when five series start or finish within a few pixels of each other, cluster-centered SlopeLabelLayout.Relax keeps every label separated and draws crisp 3-segment elbow connectors back to each endpoint.",
                _ => new ClusteredScoresDemo(),
                """
                new SlopeChart
                {
                    Title = "Lighthouse performance score",
                    Description = "Clustered scores automatically spaced with elbow connectors",
                    StartLabel = "Before",
                    EndLabel = "After",
                    ValueFormatter = v => $"{v:0}",
                    Items = clusteredScores,
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<SlopeItem>", "[]", "Before/after comparison items (Key, Label, Start, End, optional Color). Stable Keys morph seamlessly across dataset updates."),
            new("StartLabel / EndLabel", "string", "\"Before\" / \"After\"", "Period headings centered above the left and right vertical rails."),
            new("HighlightKey", "string?", "null", "Draws a story item in Series1 accent; in Auto color mode, softens peer lines into calm TKCode.Arc neutral ink."),
            new("ColorMode", "SlopeColorMode", "Auto", "Coloring mode: Auto (Directional by default, Neutral when HighlightKey is set), Directional (Success/Danger/Neutral), or Neutral."),
            new("IsRankVisible", "bool", "true", "Displays up/down rank arrows and rolling rank deltas beside each end value."),
            new("ShowDeltaPill", "bool", "true", "Renders a compact inline delta pill at the midpoint of the spotlighted slope line."),
            new("ActiveKey", "string?", "null", "Optional controlled active/spotlighted item key."),
            new("PlotHeight", "double", "NaN (auto)", "Explicit plot height in px; NaN computes max(200, Items.Count * RowPitch)."),
            new("RowPitch", "double", "44", "Vertical pixels allocated per item when PlotHeight is auto."),
            new("LabelGap", "double", "20", "Minimum vertical gap in px between collision-relaxed labels in each column."),
            new("NarrowBreakpoint", "double", "440", "Width below which label typography steps down to TypeXS and side columns narrow."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "null", "Formats start and end values (defaults to en-US grouped #,0.# with true minus sign)."),
            new("ChangeFormatter", "Func<double, SlopeItem, string>?", "null", "Formats the before→after delta in tooltips, pills, and accessible announcements."),
            new("AnimateReveal", "bool", "true", "Plays the staggered left-to-right spring reveal entrance on mount under Full motion."),
            new("OnActiveChanged", "Action<string?, SlopeItem?>?", "null", "Raised when pointer hover, click pin, or keyboard navigation changes the active item."),
            new("Title / Description / ShowCard", "string? / bool", "null / false", "Optional card header and panel wrapper; renders frameless when omitted."),
        ],
        Guidance: "Use SlopeChart to compare 3 to 10 items across exactly two periods when both magnitude and rank changes matter. Keep item Keys stable across period toggles so lines, dots, leaders, and rolling rank numbers morph smoothly. For three or more periods, use LineChart.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "SlopeChart",
        [
            new PlaygroundKnob("Period", PlaygroundKnobKind.Choice, "q1q2", Group: "Data", Choices: s_periodChoices),
            new PlaygroundKnob("ColorMode", PlaygroundKnobKind.Choice, "Auto", Group: "Display", Choices: s_colorModeChoices),
            new PlaygroundKnob("HighlightKey", PlaygroundKnobKind.Choice, "search", Group: "Display", Choices: s_highlightChoices),
            new PlaygroundKnob("IsRankVisible", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("ShowDeltaPill", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("AnimateReveal", PlaygroundKnobKind.Switch, true, Group: "Motion"),
            new PlaygroundKnob("LabelGap", PlaygroundKnobKind.Number, 20, Group: "Layout", Min: 14, Max: 30, Step: 2, IsInteger: true),
        ],
        (knobs, _) =>
        {
            string period = knobs.TryGetValue("Period", out var pv) ? Convert.ToString(pv, CultureInfo.InvariantCulture) ?? "q1q2" : "q1q2";
            string modeStr = knobs.TryGetValue("ColorMode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            var colorMode = modeStr switch
            {
                "Directional" => SlopeColorMode.Directional,
                "Neutral" => SlopeColorMode.Neutral,
                _ => SlopeColorMode.Auto,
            };
            string hlRaw = knobs.TryGetValue("HighlightKey", out var hlv) ? Convert.ToString(hlv, CultureInfo.InvariantCulture) ?? "search" : "search";
            string? highlightKey = string.Equals(hlRaw, "none", StringComparison.Ordinal) ? null : hlRaw;
            bool isRankVisible = !knobs.TryGetValue("IsRankVisible", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            bool showDeltaPill = !knobs.TryGetValue("ShowDeltaPill", out var dpv) || Convert.ToBoolean(dpv, CultureInfo.InvariantCulture);
            bool animateReveal = !knobs.TryGetValue("AnimateReveal", out var av) || Convert.ToBoolean(av, CultureInfo.InvariantCulture);
            double labelGap = knobs.TryGetValue("LabelGap", out var lgv) && double.TryParse(Convert.ToString(lgv, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedGap)
                ? parsedGap
                : 20.0;

            bool isQ2Q3 = string.Equals(period, "q2q3", StringComparison.Ordinal);
            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new SlopeChart
                    {
                        Label = "Conversion rate by channel",
                        StartLabel = isQ2Q3 ? "Q2" : "Q1",
                        EndLabel = isQ2Q3 ? "Q3" : "Q2",
                        ColorMode = colorMode,
                        HighlightKey = highlightKey,
                        IsRankVisible = isRankVisible,
                        ShowDeltaPill = showDeltaPill,
                        AnimateReveal = animateReveal,
                        LabelGap = labelGap,
                        ValueFormatter = v => $"{v:0.0}%",
                        ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
                        Items = isQ2Q3 ? ChannelQ2Q3 : ChannelQ1Q2,
                    },
                ],
            };
        },
        knobs =>
        {
            string modeStr = knobs.TryGetValue("ColorMode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            string hlRaw = knobs.TryGetValue("HighlightKey", out var hlv) ? Convert.ToString(hlv, CultureInfo.InvariantCulture) ?? "search" : "search";
            bool isRankVisible = !knobs.TryGetValue("IsRankVisible", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            bool showDeltaPill = !knobs.TryGetValue("ShowDeltaPill", out var dpv) || Convert.ToBoolean(dpv, CultureInfo.InvariantCulture);
            string hlAttr = string.Equals(hlRaw, "none", StringComparison.Ordinal) ? "" : $" HighlightKey=\"{hlRaw}\"";
            return $"<SlopeChart StartLabel=\"Q1\" EndLabel=\"Q2\" ColorMode=\"SlopeColorMode.{modeStr}\"{hlAttr} IsRankVisible=\"{(isRankVisible ? "true" : "false")}\" ShowDeltaPill=\"{(showDeltaPill ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string modeStr = knobs.TryGetValue("ColorMode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            string hlRaw = knobs.TryGetValue("HighlightKey", out var hlv) ? Convert.ToString(hlv, CultureInfo.InvariantCulture) ?? "search" : "search";
            bool isRankVisible = !knobs.TryGetValue("IsRankVisible", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            bool showDeltaPill = !knobs.TryGetValue("ShowDeltaPill", out var dpv) || Convert.ToBoolean(dpv, CultureInfo.InvariantCulture);
            string hlLine = string.Equals(hlRaw, "none", StringComparison.Ordinal) ? "null" : $"\"{hlRaw}\"";
            return $$"""
                new SlopeChart
                {
                    Label = "Conversion rate by channel",
                    StartLabel = "Q1",
                    EndLabel = "Q2",
                    ColorMode = SlopeColorMode.{{modeStr}},
                    HighlightKey = {{hlLine}},
                    IsRankVisible = {{(isRankVisible ? "true" : "false")}},
                    ShowDeltaPill = {{(showDeltaPill ? "true" : "false")}},
                    ValueFormatter = v => $"{v:0.0}%",
                    ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
                    Items = channelItems,
                };
                """;
        });

    /// <summary>Hero interactive demo: Q1→Q2 vs Q2→Q3 spring dataset morphing with rolling rank movement and HighlightKey focus.</summary>
    public sealed partial class ChannelConversionDemo : Component
    {
        private readonly State<bool> _secondPeriod = new(false);
        private readonly State<SlopeColorMode> _colorMode = new(SlopeColorMode.Auto);

        protected override Node Build()
        {
            bool second = _secondPeriod.Value;
            SlopeColorMode mode = _colorMode.Value;

            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5 flex flex-col gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Conversion rate by channel") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Switch periods to watch 4D morph-spring lines and rolling rank badges") { Class = "text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = !second ? ButtonVariant.Primary : ButtonVariant.Ghost,
                                        OnClick = _ => _secondPeriod.Value = false,
                                        Children = [new UIText("Q1 → Q2")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = second ? ButtonVariant.Primary : ButtonVariant.Ghost,
                                        OnClick = _ => _secondPeriod.Value = true,
                                        Children = [new UIText("Q2 → Q3")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _colorMode.Value = mode == SlopeColorMode.Directional
                                            ? SlopeColorMode.Auto
                                            : SlopeColorMode.Directional,
                                        Children = [new UIText(mode == SlopeColorMode.Directional ? "Directional" : "Story Focus")],
                                    },
                                ],
                            },
                        ],
                    },
                    new SlopeChart
                    {
                        Label = second ? "Conversion rate Q2 to Q3" : "Conversion rate Q1 to Q2",
                        StartLabel = second ? "Q2" : "Q1",
                        EndLabel = second ? "Q3" : "Q2",
                        HighlightKey = mode == SlopeColorMode.Directional ? null : "search",
                        ColorMode = mode,
                        IsRankVisible = true,
                        ShowDeltaPill = true,
                        ValueFormatter = v => $"{v:0.0}%",
                        ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
                        Items = second ? ChannelQ2Q3 : ChannelQ1Q2,
                    },
                ],
            };
        }
    }

    /// <summary>Directional semantic delta coloring &amp; click pinning demo.</summary>
    public sealed partial class PackageAdoptionDemo : Component
    {
        private readonly State<string> _status = new("Hover to spotlight · click any line or label to pin its Q1 → Q4 delta.");

        protected override Node Build()
        {
            return new Div
            {
                Class = "w-full flex flex-col gap-3",
                Children =
                [
                    new SlopeChart
                    {
                        Title = "Quarterly package adoption (%)",
                        Description = "Upward slopes in Success · downward in Danger · inline delta pill on spotlight",
                        StartLabel = "Q1 2026",
                        EndLabel = "Q4 2026",
                        ColorMode = SlopeColorMode.Directional,
                        ValueFormatter = v => $"{v:0}%",
                        ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0} pts",
                        Items = PackageAdoption,
                        OnActiveChanged = (_, item) =>
                        {
                            if (item is null)
                            {
                                _status.Value = "Hover to spotlight · click any line or label to pin its Q1 → Q4 delta.";
                            }
                            else
                            {
                                double delta = item.End - item.Start;
                                _status.Value = $"{item.Label}: {item.Start:0}% → {item.End:0}% ({(delta >= 0 ? "+" : "−")}{Math.Abs(delta):0} pts)";
                            }
                        },
                    },
                    new UIText(_status.Value) { Class = "text-xs text-secondary px-1" },
                ],
            };
        }
    }

    /// <summary>Clustered endpoints demonstrating collision-relaxed labels and crisp elbow connectors.</summary>
    public sealed partial class ClusteredScoresDemo : Component
    {
        protected override Node Build()
        {
            return new SlopeChart
            {
                Title = "Lighthouse performance score",
                Description = "Clustered scores automatically spaced via cluster-centering relaxation",
                StartLabel = "Before",
                EndLabel = "After",
                ColorMode = SlopeColorMode.Directional,
                ValueFormatter = v => $"{v:0}",
                Items = ClusteredLighthouse,
            };
        }
    }
}
