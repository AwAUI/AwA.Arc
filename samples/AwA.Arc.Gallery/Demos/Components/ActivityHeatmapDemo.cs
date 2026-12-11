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
/// Dedicated 1:1 ArcGallery showcase for <see cref="ActivityHeatmap"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// Mirrors <c>Contributions.axaml</c> and <c>CustomUnit.axaml</c> from official <c>TKCode.Arc.Gallery</c>.
/// </summary>
public static partial class ActivityHeatmapDemo
{
    public static readonly IReadOnlyList<ActivityDay> Days2024 = BuildYear(2024, 5);
    public static readonly IReadOnlyList<ActivityDay> Days2025 = BuildYear(2025, 11);
    public static readonly IReadOnlyList<ActivityDay> WorkoutsSixMonths = BuildWorkouts();
    public static readonly IReadOnlyList<ActivityDay> DeploysHalfYear = BuildDeploys();

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("activity-heatmap", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Contributions",
                "A full year of daily contributions with weekday rhythm, streaks, and quiet weeks. Switch between 2024 and 2025 to watch the grid recolor in a diagonal sweep and month headers glide into alignment; hover or pin any swatch in the legend to isolate a single intensity level, or navigate cells with arrow keys.",
                _ => new ContributionsDemo(),
                """
                new ActivityHeatmap
                {
                    Label = "Contributions in 2025",
                    Period = "2025",
                    FirstDayOfWeek = DayOfWeek.Sunday,
                    Days = days2025,
                    Actions = yearSwitchButtons,
                    OnDateSelected = e => Console.WriteLine($"Selected {e.Date:MMM d, yyyy}: {e.Count} (level {e.Level})"),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Custom unit & fixed thresholds",
                "Set UnitOne and UnitOther for singular/plural readouts, start weeks on Monday for a work/training calendar, and supply explicit Thresholds so intensity levels stay consistent across datasets.",
                _ => new CustomUnitDemo(),
                """
                new ActivityHeatmap
                {
                    Label = "Workouts, last six months",
                    Period = "the last six months",
                    UnitOne = "workout",
                    UnitOther = "workouts",
                    FirstDayOfWeek = DayOfWeek.Monday,
                    Thresholds = [1, 2, 3],
                    Days = workouts,
                };
                """),
            new ComponentDemoSection(
                "Custom palettes & deployment cadence",
                "Override AccentColor or supply a 5-color Palette for emerald, violet, or amber intensity ramps calibrated in OKLab for both light and dark modes, paired with custom tooltip formatting.",
                _ => new CustomPaletteDemo(),
                """
                new ActivityHeatmap
                {
                    Label = "Production deploys",
                    Period = "the last six months",
                    UnitOne = "deploy",
                    UnitOther = "deploys",
                    FirstDayOfWeek = DayOfWeek.Monday,
                    Thresholds = [2, 5, 10],
                    AccentColor = Color.Parse("#0DB879"),
                    Days = deploys,
                };
                """),
        ],
        [
            new("Days", "IReadOnlyList<ActivityDay>", "[]", "Calendar days plotted as 7 rows × N week columns. Missing days count as zero; duplicate dates sum."),
            new("Label", "string?", "null", "Accessible name of the calendar grid (e.g. \"Contributions in 2025\"). Falls back to Title or Summary."),
            new("Period", "string?", "null", "Finishes the summary readout: \"1,284 contributions in {Period}\". Omitting hides \"in\"."),
            new("UnitOne / UnitOther", "string", "\"contribution\" / \"contributions\"", "Singular and plural nouns used in the summary line, tooltips, and legend captions."),
            new("FirstDayOfWeek", "DayOfWeek", "Monday", "First weekday row at the top of every column (Sunday for GitHub/official Arc contributions)."),
            new("Thresholds", "IReadOnlyList<double>?", "Auto (quarters)", "Three upper bounds separating levels 1–3; above the third is level 4. Default: 25%/50%/75% of busiest day."),
            new("SelectedDate", "DateOnly?", "null", "Controlled selected day; a 1.5px ring glides smoothly to it on a CSS spring."),
            new("Actions", "Node?", "null", "Optional controls placed right-aligned beside the summary readout (e.g. year switch buttons)."),
            new("AccentColor / Palette", "Color? / IReadOnlyList<Color>?", "Theme Accent", "Accent color for OKLab 5-level ramp (0.065/0.26/0.50/0.76/1.0) or explicit 5-swatch palette."),
            new("Culture", "CultureInfo?", "en-US", "Formatting culture for abbreviated month/weekday labels, grouped counts, and tooltip dates."),
            new("ShowMonths / ShowWeekdays / ShowLegend", "bool", "true", "Toggle collision-free month labels, pinned Mon/Wed/Fri labels, and interactive filter legend."),
            new("FormatTooltip / OnDateSelected", "Delegates", "null", "Custom tooltip headline copy and day selection callback (click, Enter, or Space)."),
        ],
        Guidance: "Use ActivityHeatmap to reveal weekly rhythm, streaks, and quiet spells across a season or year. Fix Thresholds when comparing two years or teams so the same color always represents the same daily volume.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "ActivityHeatmap",
        [
            new PlaygroundKnob("Year", PlaygroundKnobKind.Choice, "2025", Group: "Data", Choices: [new("2025", "2025"), new("2024", "2024")]),
            new PlaygroundKnob("Accent", PlaygroundKnobKind.Choice, "theme", Group: "Appearance", Choices:
            [
                new("theme", "Theme accent"),
                new("emerald", "Emerald"),
                new("blue", "Blue"),
                new("violet", "Violet"),
                new("amber", "Amber"),
            ]),
            new PlaygroundKnob("WeekStart", PlaygroundKnobKind.Choice, "Sunday", Group: "Calendar", Choices: [new("Sunday", "Sunday"), new("Monday", "Monday")]),
            new PlaygroundKnob("ShowMonths", PlaygroundKnobKind.Switch, true, Group: "Layout"),
            new PlaygroundKnob("ShowWeekdays", PlaygroundKnobKind.Switch, true, Group: "Layout"),
            new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            string year = knobs.TryGetValue("Year", out var yv) ? Convert.ToString(yv, CultureInfo.InvariantCulture) ?? "2025" : "2025";
            string accent = knobs.TryGetValue("Accent", out var av) ? Convert.ToString(av, CultureInfo.InvariantCulture) ?? "theme" : "theme";
            string weekStart = knobs.TryGetValue("WeekStart", out var wv) ? Convert.ToString(wv, CultureInfo.InvariantCulture) ?? "Sunday" : "Sunday";
            bool showMonths = !knobs.TryGetValue("ShowMonths", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool showWeekdays = !knobs.TryGetValue("ShowWeekdays", out var sw) || Convert.ToBoolean(sw, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);

            Color? accentColor = accent switch
            {
                "emerald" => Color.Parse("#0DB879"),
                "blue" => Color.Parse("#0562EF"),
                "violet" => Color.Parse("#7747FF"),
                "amber" => Color.Parse("#F3AD20"),
                _ => null,
            };

            return new Div
            {
                Class = "w-full max-w-[820px] rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new ActivityHeatmap
                    {
                        Label = $"Contributions in {year}",
                        Period = year,
                        FirstDayOfWeek = string.Equals(weekStart, "Monday", StringComparison.Ordinal) ? DayOfWeek.Monday : DayOfWeek.Sunday,
                        ShowMonths = showMonths,
                        ShowWeekdays = showWeekdays,
                        ShowLegend = showLegend,
                        AccentColor = accentColor,
                        Days = string.Equals(year, "2024", StringComparison.Ordinal) ? Days2024 : Days2025,
                    },
                ],
            };
        },
        knobs =>
        {
            string year = knobs.TryGetValue("Year", out var yv) ? Convert.ToString(yv, CultureInfo.InvariantCulture) ?? "2025" : "2025";
            string weekStart = knobs.TryGetValue("WeekStart", out var wv) ? Convert.ToString(wv, CultureInfo.InvariantCulture) ?? "Sunday" : "Sunday";
            bool showMonths = !knobs.TryGetValue("ShowMonths", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool showWeekdays = !knobs.TryGetValue("ShowWeekdays", out var sw) || Convert.ToBoolean(sw, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return $"<ActivityHeatmap Label=\"Contributions in {year}\" Period=\"{year}\" FirstDayOfWeek=\"{weekStart}\" ShowMonths=\"{(showMonths ? "true" : "false")}\" ShowWeekdays=\"{(showWeekdays ? "true" : "false")}\" ShowLegend=\"{(showLegend ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string year = knobs.TryGetValue("Year", out var yv) ? Convert.ToString(yv, CultureInfo.InvariantCulture) ?? "2025" : "2025";
            string weekStart = knobs.TryGetValue("WeekStart", out var wv) ? Convert.ToString(wv, CultureInfo.InvariantCulture) ?? "Sunday" : "Sunday";
            bool showMonths = !knobs.TryGetValue("ShowMonths", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool showWeekdays = !knobs.TryGetValue("ShowWeekdays", out var sw) || Convert.ToBoolean(sw, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return $$"""
                new ActivityHeatmap
                {
                    Label = "Contributions in {{year}}",
                    Period = "{{year}}",
                    FirstDayOfWeek = DayOfWeek.{{weekStart}},
                    ShowMonths = {{(showMonths ? "true" : "false")}},
                    ShowWeekdays = {{(showWeekdays ? "true" : "false")}},
                    ShowLegend = {{(showLegend ? "true" : "false")}},
                    Days = days{{year}},
                };
                """;
        });

    /// <summary>Exact deterministic year generator from official <c>Contributions.axaml.cs</c>.</summary>
    public static List<ActivityDay> BuildYear(int year, int seed)
    {
        var random = new Random(seed);
        var days = new List<ActivityDay>();
        int streak = 0;
        for (var date = new DateOnly(year, 1, 1); date.Year == year; date = date.AddDays(1))
        {
            if (streak <= 0 && random.NextDouble() < 0.08)
            {
                streak = random.Next(3, 12);
            }
            bool weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            bool quiet = date.DayOfYear % 61 < 6;
            bool busy = streak-- > 0;
            int count = quiet ? 0 : random.NextDouble() < (weekend ? 0.55 : 0.18) ? 0 : random.Next(1, busy ? 14 : 7);
            days.Add(new ActivityDay(date, count));
        }
        return days;
    }

    /// <summary>Exact deterministic 6-month workouts generator from official <c>CustomUnit.axaml.cs</c>.</summary>
    public static List<ActivityDay> BuildWorkouts()
    {
        var random = new Random(21);
        var days = new List<ActivityDay>();
        for (var date = new DateOnly(2025, 5, 1); date.Month <= 10; date = date.AddDays(1))
        {
            bool weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            bool rest = random.NextDouble() < (weekend ? 0.6 : 0.25);
            days.Add(new ActivityDay(date, rest ? 0 : random.Next(1, 5)));
        }
        return days;
    }

    private static List<ActivityDay> BuildDeploys()
    {
        var random = new Random(37);
        var days = new List<ActivityDay>();
        for (var date = new DateOnly(2025, 5, 1); date.Month <= 10; date = date.AddDays(1))
        {
            bool weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            int count = weekend
                ? (random.NextDouble() < 0.85 ? 0 : random.Next(1, 3))
                : (random.NextDouble() < 0.14 ? 0 : random.Next(1, 14));
            days.Add(new ActivityDay(date, count));
        }
        return days;
    }

    /// <summary>Official ArcGallery hero demo (<c>Contributions.axaml</c>): 2024/2025 switch with diagonal sweep &amp; day selection.</summary>
    public sealed partial class ContributionsDemo : Component
    {
        private readonly State<int> _year = new(2025);
        private readonly State<string> _selectedText = new("Click a day or press Enter on it.");

        protected override Node Build()
        {
            int year = _year.Value;
            var days = year == 2024 ? Days2024 : Days2025;

            var actions = new Div
            {
                Class = "flex items-center gap-1",
                Children =
                [
                    new ArcButton
                    {
                        Variant = year == 2024 ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _year.Value = 2024,
                        Children = [new UIText("2024")],
                    },
                    new ArcButton
                    {
                        Variant = year == 2025 ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _year.Value = 2025,
                        Children = [new UIText("2025")],
                    },
                ],
            };

            return new Div
            {
                Class = "flex w-full max-w-[820px] flex-col gap-3 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new ActivityHeatmap
                    {
                        Label = $"Contributions in {year}",
                        Period = year.ToString(CultureInfo.InvariantCulture),
                        FirstDayOfWeek = DayOfWeek.Sunday,
                        Days = days,
                        Actions = actions,
                        OnDateSelected = e => _selectedText.Value = string.Format(
                            global::AwA.Arc.ArcCulture.Get("en-US"),
                            "Selected {0:MMM d, yyyy}: {1:#,0.##} {2} (level {3})",
                            e.Date,
                            e.Count,
                            e.Count == 1 ? "contribution" : "contributions",
                            e.Level),
                    },
                    new UIText(_selectedText.Value)
                    {
                        Class = "text-[13px] text-muted",
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery secondary demo (<c>CustomUnit.axaml</c>): six months of workouts starting Monday with fixed [1, 2, 3] thresholds.</summary>
    public sealed partial class CustomUnitDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[520px] flex-col rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new ActivityHeatmap
                {
                    Label = "Workouts, last six months",
                    Period = "the last six months",
                    UnitOne = "workout",
                    UnitOther = "workouts",
                    FirstDayOfWeek = DayOfWeek.Monday,
                    Thresholds = [1, 2, 3],
                    Days = WorkoutsSixMonths,
                },
            ],
        };
    }

    /// <summary>Custom palette selector showcasing OKLab-calibrated Emerald, Violet, and Amber ramps with fixed thresholds.</summary>
    public sealed partial class CustomPaletteDemo : Component
    {
        private readonly State<string> _palette = new("emerald");

        protected override Node Build()
        {
            string p = _palette.Value;
            Color accent = p switch
            {
                "violet" => Color.Parse("#7747FF"),
                "amber" => Color.Parse("#F3AD20"),
                _ => Color.Parse("#0DB879"),
            };

            var actions = new Div
            {
                Class = "flex items-center gap-1",
                Children =
                [
                    new ArcButton
                    {
                        Variant = p == "emerald" ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _palette.Value = "emerald",
                        Children = [new UIText("Emerald")],
                    },
                    new ArcButton
                    {
                        Variant = p == "violet" ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _palette.Value = "violet",
                        Children = [new UIText("Violet")],
                    },
                    new ArcButton
                    {
                        Variant = p == "amber" ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _palette.Value = "amber",
                        Children = [new UIText("Amber")],
                    },
                ],
            };

            return new Div
            {
                Class = "flex w-full max-w-[560px] flex-col rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new ActivityHeatmap
                    {
                        Label = "Production deploys",
                        Period = "the last six months",
                        UnitOne = "deploy",
                        UnitOther = "deploys",
                        FirstDayOfWeek = DayOfWeek.Monday,
                        Thresholds = [2, 5, 10],
                        AccentColor = accent,
                        Actions = actions,
                        Days = DeploysHalfYear,
                    },
                ],
            };
        }
    }
}
