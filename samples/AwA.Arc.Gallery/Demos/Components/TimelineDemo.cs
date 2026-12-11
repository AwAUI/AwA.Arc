using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="Timeline"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over <c>DemosBatchC</c>.
/// Demonstrates chronological day-grouped activity feeds, semantic tone-colored markers (dots, rings,
/// Lucide icons, portraits, and zero-rebuild pulsing live beacons), crisp retained <see cref="DrawingSurface"/>
/// connector rails (solid, dashed, pending), lazy collapsible details, category filtering,
/// Default/Compact density, and Light/Dark OKLCH theming.
/// </summary>
public static partial class TimelineDemo
{
    private static readonly DateTimeOffset s_demoNow = new(2026, 12, 11, 14, 30, 0, TimeSpan.Zero);

    private static IReadOnlyList<TimelineEvent> CreateActivityEvents() =>
    [
        new TimelineEvent("ev-live", s_demoNow.AddSeconds(-30), "rolling out edge-v2.18.4 to eu-west-1", "Deploy Bot")
        {
            Meta = "Canary 42% · 0.01% error rate · p95 18ms",
            Category = "Deploy",
            Tone = TimelineTone.Accent,
            IsLive = true,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "Automated canary verification is monitoring 12 edge PoPs. Traffic will promote to 100% after 5 minutes of green SLOs.",
        },
        new TimelineEvent("ev-merge", s_demoNow.AddMinutes(-14), "merged Checkout redesign into main", "Ana Ruiz")
        {
            Meta = "PR #212 · +412 −198 · 6 checks passed",
            Category = "Review",
            Tone = TimelineTone.Success,
            Icon = ArcIcons.CircleCheck,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "Includes new OKLCH focus rings, reduced-motion transitions, and 1:1 Arc spacing tokens across narrow viewports.",
        },
        new TimelineEvent("ev-alert", s_demoNow.AddHours(-2), "mitigated p99 latency spike on shard 4", "Autoscaler")
        {
            Meta = "eu-west-1 · scaled 6 → 10 replicas",
            Category = "Incident",
            Tone = TimelineTone.Warning,
            Icon = ArcIcons.TriangleAlert,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "Connection pool saturation cleared within 48 seconds after adding 4 warm standby workers.",
        },
        new TimelineEvent("ev-review", s_demoNow.AddHours(-26), "opened Pricing page copy review", "Theo Walsh")
        {
            Meta = "PR #219 · Requested review from Mina Park",
            Category = "Review",
            Tone = TimelineTone.Neutral,
            Icon = ArcIcons.Sparkles,
            RailStyle = TimelineRailStyle.Solid,
        },
        new TimelineEvent("ev-fail", s_demoNow.AddHours(-29), "smoke test failed on nightly build #804", "CI Runner")
        {
            Meta = "Job linux-x64 · 1 assertion failed",
            Category = "Incident",
            Tone = TimelineTone.Danger,
            Icon = ArcIcons.X,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "Snapshot diff detected a 1px hairline drift in dark mode; fixed and re-verified in commit 9f3c2a1.",
        },
        new TimelineEvent("ev-audit", s_demoNow.AddDays(-3), "rotated production webhook signing key", "Mina Park")
        {
            Meta = "Key ID whsec_9f3c · zero dropped deliveries",
            Category = "Security",
            Tone = TimelineTone.Success,
            MarkerKind = TimelineMarkerKind.Ring,
            RailStyle = TimelineRailStyle.Solid,
        },
    ];

    private static IReadOnlyList<TimelineEvent> CreateRailVariantEvents() =>
    [
        new TimelineEvent("rv-1", s_demoNow.AddMinutes(-2), "Production deploy streaming", "Pipeline")
        {
            Meta = "Solid rail · Active pulsing beacon",
            Tone = TimelineTone.Accent,
            IsLive = true,
            RailStyle = TimelineRailStyle.Solid,
        },
        new TimelineEvent("rv-2", s_demoNow.AddMinutes(-18), "Integration suite passed", "CI")
        {
            Meta = "Solid rail · Lucide icon badge",
            Tone = TimelineTone.Success,
            Icon = ArcIcons.CircleCheck,
            RailStyle = TimelineRailStyle.Dashed,
        },
        new TimelineEvent("rv-3", s_demoNow.AddMinutes(-45), "Manual QA sign-off", "Design")
        {
            Meta = "Dashed rail · Hollow ring marker",
            Tone = TimelineTone.Warning,
            MarkerKind = TimelineMarkerKind.Ring,
            RailStyle = TimelineRailStyle.Pending,
        },
        new TimelineEvent("rv-4", s_demoNow.AddHours(-2), "Scheduled post-release audit", "Ops")
        {
            Meta = "Pending dotted rail · Minimal dot marker",
            Tone = TimelineTone.Neutral,
            MarkerKind = TimelineMarkerKind.Dot,
        },
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("timeline", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "Timeline",
            [
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Default",
                    Group: "Layout",
                    Choices:
                    [
                        new("Default", "Default"),
                        new("Compact", "Compact"),
                    ]),
                new PlaygroundKnob(
                    "Timestamp",
                    PlaygroundKnobKind.Choice,
                    "Relative",
                    Group: "Formatting",
                    Choices:
                    [
                        new("Relative", "Relative"),
                        new("Absolute", "Absolute"),
                        new("Both", "Both"),
                    ]),
                new PlaygroundKnob("ShowDayHeaders", PlaygroundKnobKind.Switch, true, Group: "Feed"),
                new PlaygroundKnob("ShowCategoryFilter", PlaygroundKnobKind.Switch, true, Group: "Feed"),
                new PlaygroundKnob("Narrow", PlaygroundKnobKind.Switch, false, Group: "Layout"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (IReadOnlyDictionary<string, object> values, ToastStore toasts) =>
            {
                var density = ParseDensity(values);
                var tsFormat = ParseTimestampFormat(values);
                bool showDays = GetBool(values, "ShowDayHeaders", true);
                bool showFilters = GetBool(values, "ShowCategoryFilter", true);
                bool narrow = GetBool(values, "Narrow", false);
                var motion = ParseMotion(values);

                return new Div
                {
                    Class = narrow
                        ? "w-full max-w-[380px] mx-auto rounded-panel border border-border bg-surface p-4 shadow-resting"
                        : "w-full max-w-[540px] mx-auto rounded-panel border border-border bg-surface p-5 shadow-resting",
                    Children =
                    [
                        new Timeline
                        {
                            Label = "Deployment & review activity",
                            Now = s_demoNow,
                            Events = CreateActivityEvents(),
                            Density = density,
                            TimestampFormat = tsFormat,
                            ShowDayHeaders = showDays,
                            ShowCategoryFilter = showFilters,
                            IsNarrow = narrow,
                            MotionLevel = motion,
                            DefaultExpandedIds = ["ev-live"],
                            OnExpandedChanged = args =>
                                toasts?.Show($"{(args.IsExpanded ? "Expanded" : "Collapsed")}: {args.Item.Title}"),
                            OnCategoryChanged = cat =>
                                toasts?.Show(cat is null ? "Showing all categories" : $"Filtered: {cat}"),
                        },
                    ],
                };
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                var density = ParseDensity(values);
                var tsFormat = ParseTimestampFormat(values);
                bool showDays = GetBool(values, "ShowDayHeaders", true);
                bool showFilters = GetBool(values, "ShowCategoryFilter", true);
                return $"""
                    <Timeline Events="@_events"
                              Density="TimelineDensity.{density}"
                              TimestampFormat="TimelineTimestampFormat.{tsFormat}"
                              ShowDayHeaders="{(showDays ? "true" : "false")}"
                              ShowCategoryFilter="{(showFilters ? "true" : "false")}" />
                    """;
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                var density = ParseDensity(values);
                var tsFormat = ParseTimestampFormat(values);
                bool showDays = GetBool(values, "ShowDayHeaders", true);
                bool showFilters = GetBool(values, "ShowCategoryFilter", true);
                bool narrow = GetBool(values, "Narrow", false);
                var motion = ParseMotion(values);
                return $$"""
                    new Timeline
                    {
                        Events = events,
                        Density = TimelineDensity.{{density}},
                        TimestampFormat = TimelineTimestampFormat.{{tsFormat}},
                        ShowDayHeaders = {{(showDays ? "true" : "false")}},
                        ShowCategoryFilter = {{(showFilters ? "true" : "false")}},
                        IsNarrow = {{(narrow ? "true" : "false")}},
                        MotionLevel = ArcMotionLevel.{{motion}},
                    };
                    """;
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Activity stream with live pulse & collapsible details",
                    "1:1 Arc activity timeline with day dividers, relative/absolute timestamps, filterable categories, lazy collapsible detail payloads, keyboard roving focus, and a zero-rebuild pulsing live beacon.",
                    toasts => new TimelineHeroDemo { Toasts = toasts },
                    """
                    new Timeline
                    {
                        Label = "Deployment & review activity",
                        Events = events,
                        ShowDayHeaders = true,
                        ShowCategoryFilter = true,
                        DefaultExpandedIds = ["ev-live"],
                    };
                    """,
                    IsHero: true,
                    Playground: playground,
                    AwauiCode: """
                    <Timeline Events="@_events"
                              ShowDayHeaders="true"
                              ShowCategoryFilter="true" />
                    """),
                new ComponentDemoSection(
                    "Rail styles & milestone marker variants",
                    "Mix Solid, Dashed, and Pending retained DrawingSurface rails with Pulsing Live, Lucide Icon, Hollow Ring, and Dot markers.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[480px] mx-auto rounded-panel border border-border bg-surface p-5 shadow-resting",
                        Children =
                        [
                            new Timeline
                            {
                                Label = "Release stages",
                                Now = s_demoNow,
                                ShowDayHeaders = false,
                                Events = CreateRailVariantEvents(),
                            },
                        ],
                    },
                    """
                    new Timeline
                    {
                        ShowDayHeaders = false,
                        Events =
                        [
                            new("rv-1", now, "Production deploy streaming", "Pipeline") { IsLive = true, Tone = TimelineTone.Accent, RailStyle = TimelineRailStyle.Solid },
                            new("rv-2", now.AddMinutes(-18), "Integration suite passed", "CI") { Icon = ArcIcons.CircleCheck, Tone = TimelineTone.Success, RailStyle = TimelineRailStyle.Dashed },
                            new("rv-3", now.AddMinutes(-45), "Manual QA sign-off", "Design") { MarkerKind = TimelineMarkerKind.Ring, Tone = TimelineTone.Warning, RailStyle = TimelineRailStyle.Pending },
                            new("rv-4", now.AddHours(-2), "Scheduled post-release audit", "Ops") { MarkerKind = TimelineMarkerKind.Dot },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Compact density & legacy TimelineItem compatibility",
                    "Switch to TimelineDensity.Compact for dense audit logs, or pass legacy TimelineItem records directly via Items with zero migration effort.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[460px] mx-auto rounded-panel border border-border bg-surface p-4 shadow-resting",
                        Children =
                        [
                            new Timeline
                            {
                                Density = TimelineDensity.Compact,
                                Items =
                                [
                                    new("Build queued", "Queued on runner-eu-02", "10:02", TimelineTone.Default),
                                    new("Compilation succeeded", "Release net10.0 + net11.0 (0 warnings)", "10:03", TimelineTone.Accent),
                                    new("Smoke test failed on shard 2", "Transient timeout — auto-retrying", "10:04", TimelineTone.Danger),
                                    new("Retry passed", "All 142 fidelity assertions green", "10:06", TimelineTone.Success),
                                ],
                            },
                        ],
                    },
                    """
                    new Timeline
                    {
                        Density = TimelineDensity.Compact,
                        Items =
                        [
                            new("Build queued", "Queued on runner-eu-02", "10:02", TimelineTone.Default),
                            new("Compilation succeeded", "Release net10.0 + net11.0", "10:03", TimelineTone.Accent),
                            new("Retry passed", "All checks green", "10:06", TimelineTone.Success),
                        ],
                    };
                    """),
            ],
            [
                new("Events", "IReadOnlyList<TimelineEvent>?", "null", "Rich TKCode.Arc events sorted newest-first with day grouping, actors, icons/avatars, live pulse, rail styles, categories, and collapsible details."),
                new("Items", "IReadOnlyList<TimelineItem>", "Empty", "100% backward-compatible legacy entries with Title, Description, Timestamp, Tone, and optional Icon."),
                new("Now", "DateTimeOffset", "UtcNow", "Reference clock for relative time labels ('Now', '9m', '2h') and day headings ('Today', 'Yesterday')."),
                new("TimeZone", "TimeZoneInfo", "UTC", "Time zone for calendar day grouping and clock times."),
                new("Culture", "CultureInfo?", "en-US", "Culture used for day headings and clock time formatting."),
                new("Label", "string", "\"Activity\"", "Accessible region name (aria-label)."),
                new("Density", "TimelineDensity", "Default", "Spacing density: Default (28px markers) or Compact (22px markers)."),
                new("TimestampFormat", "TimelineTimestampFormat", "Relative", "Time display mode: Relative (Arc default), Absolute, or Both."),
                new("ShowDayHeaders", "bool?", "Auto", "Shows calendar day dividers with update counts (defaults to true for Events, false for legacy Items)."),
                new("ShowCategoryFilter", "bool", "false", "Displays interactive category filter pills when events define Category values."),
                new("SelectedCategory", "string?", "null", "Controlled active category filter (null shows all)."),
                new("ExpandedIds", "IReadOnlyList<string>?", "null", "Controlled list of expanded event IDs."),
                new("DefaultExpandedIds", "IReadOnlyList<string>?", "null", "Initial expanded event IDs applied on first render."),
                new("IsNarrow", "bool", "false", "Tightens horizontal padding and gaps for narrow (<420px) containers."),
                new("MotionLevel", "ArcMotionLevel?", "Theme default", "Per-instance motion override: Full, Reduced, or Off."),
                new("OnExpandedChanged", "Action<TimelineExpandedChangedEventArgs>?", "null", "Raised when an expandable row opens or closes."),
                new("OnCategoryChanged", "Action<string?>?", "null", "Raised when the selected category filter changes."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the timeline root."),
            ]);
    }

    private static TimelineDensity ParseDensity(IReadOnlyDictionary<string, object> values)
        => values.TryGetValue("Density", out var raw) && raw is string s && Enum.TryParse<TimelineDensity>(s, out var parsed)
            ? parsed
            : TimelineDensity.Default;

    private static TimelineTimestampFormat ParseTimestampFormat(IReadOnlyDictionary<string, object> values)
        => values.TryGetValue("Timestamp", out var raw) && raw is string s && Enum.TryParse<TimelineTimestampFormat>(s, out var parsed)
            ? parsed
            : TimelineTimestampFormat.Relative;

    private static ArcMotionLevel ParseMotion(IReadOnlyDictionary<string, object> values)
        => values.TryGetValue("Motion", out var raw) && raw is string s && Enum.TryParse<ArcMotionLevel>(s, out var parsed)
            ? parsed
            : ArcMotionLevel.Full;

    private static bool GetBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private sealed partial class TimelineHeroDemo : Component
    {
        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new Div
        {
            Class = "w-full max-w-[540px] mx-auto rounded-panel border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                new Timeline
                {
                    Label = "Deployment & review activity",
                    Now = s_demoNow,
                    Events = CreateActivityEvents(),
                    ShowDayHeaders = true,
                    ShowCategoryFilter = true,
                    DefaultExpandedIds = ["ev-live"],
                    OnExpandedChanged = args =>
                        Toasts?.Show($"{(args.IsExpanded ? "Expanded" : "Collapsed")}: {args.Item.Title}"),
                    OnCategoryChanged = cat =>
                        Toasts?.Show(cat is null ? "Showing all categories" : $"Filtered: {cat}"),
                },
            ],
        };
    }
}
