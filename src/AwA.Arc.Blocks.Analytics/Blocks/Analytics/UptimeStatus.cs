using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Service health model rendered by <see cref="UptimeStatus"/>.</summary>
public sealed record UptimeServiceModel(
    string Id,
    string Name,
    string Region,
    double UptimePct,
    double TargetSlaMs,
    IReadOnlyList<int> DayStatus90,
    IReadOnlyList<double> P50LatencyMs,
    IReadOnlyList<double> P95LatencyMs);

/// <summary>
/// Multi-service status page featuring 90-day uptime bar strips with day selection readout,
/// p50/p95 latency <see cref="LineChart"/> against target SLA for the chosen service,
/// and an incident <see cref="Timeline"/> with week paging.
/// </summary>
public sealed partial class UptimeStatus : Component
{
    private readonly State<string> _selectedServiceId = new("api");
    private readonly State<int> _selectedDay = new(89);
    private readonly State<int> _incidentWeek = new(0);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "System uptime & SLA status";
    public string Subtitle { get; set; } = "90-day daily availability across core services, response latency percentiles, and incident history.";
    public IReadOnlyList<UptimeServiceModel> Services { get; set; } = DefaultServices;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var services = Services ?? Array.Empty<UptimeServiceModel>();
        if (services.Count == 0)
        {
            return BlockParts.Shell("arc-block-uptime-status", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        string selId = _selectedServiceId.Value;
        var active = services.FirstOrDefault(s => string.Equals(s.Id, selId, StringComparison.Ordinal)) ?? services[0];
        int day = Math.Clamp(_selectedDay.Value, 0, 89);
        int weekPage = Math.Clamp(_incidentWeek.Value, 0, 2);

        bool allOperational = services.All(s => s.DayStatus90.Count == 0 || s.DayStatus90[^1] == 0);
        var statusBadge = new Badge
        {
            Variant = allOperational ? BadgeVariant.Success : BadgeVariant.Warning,
            ShowDot = true,
            Children = [new UIText(allOperational ? "All systems operational" : "Degraded performance")],
        };

        // 90-day uptime strips per service
        var serviceCards = new NodeList(services.Count);
        for (int i = 0; i < services.Count; i++)
        {
            var svc = services[i];
            bool isSelected = string.Equals(svc.Id, active.Id, StringComparison.Ordinal);

            var bars = new NodeList(90);
            for (int d = 0; d < 90; d++)
            {
                int st = d < svc.DayStatus90.Count ? svc.DayStatus90[d] : 0;
                bool isDaySelected = isSelected && d == day;
                string colCls = st switch
                {
                    2 => "bg-danger",
                    1 => "bg-warning",
                    _ => "bg-success",
                };
                int dayCap = d;
                string svcIdCap = svc.Id;

                var barBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex-1 h-7 rounded-[2px] cursor-pointer transition-opacity outline-none",
                        colCls,
                        isDaySelected ? "ring-2 ring-foreground opacity-100" : "opacity-85 hover:opacity-100"),
                    OnClick = _ =>
                    {
                        _selectedServiceId.Value = svcIdCap;
                        _selectedDay.Value = dayCap;
                        _announcement.Value = string.Format(CultureInfo.InvariantCulture, "{0} Day -{1}: {2}", svc.Name, 89 - dayCap, StatusLabel(st));
                    },
                };
                barBtn.Attributes["type"] = "button";
                barBtn.Attributes["aria-label"] = string.Format(CultureInfo.InvariantCulture, "{0} day {1} {2}", svc.Name, d + 1, StatusLabel(st));
                bars.Add(barBtn);
            }

            serviceCards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col gap-2 rounded-panel border p-3.5",
                    isSelected ? "border-accent bg-accent-subtle/25" : "border-border bg-surface-raised"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 flex-wrap",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "flex items-center gap-2 text-left cursor-pointer bg-transparent border-0 p-0",
                                OnClick = _ =>
                                {
                                    _selectedServiceId.Value = svc.Id;
                                    _announcement.Value = "Selected service " + svc.Name;
                                },
                                Children =
                                [
                                    new Div { Class = "size-2 rounded-pill bg-success" },
                                    new UIText(svc.Name) { Class = "text-xs font-semibold text-foreground" },
                                    new UIText(svc.Region) { Class = "text-[11px] text-muted" },
                                ],
                            },
                            new UIText(svc.UptimePct.ToString("0.00", CultureInfo.InvariantCulture) + "% uptime") { Class = "text-xs font-semibold text-foreground tabular-nums" },
                        ],
                    },
                    new Div { Class = "flex items-center gap-[2px] w-full", Children = bars },
                    new Div
                    {
                        Class = "flex items-center justify-between text-[10px] text-muted",
                        Children =
                        [
                            new UIText("90 days ago"),
                            new UIText(isSelected
                                ? string.Format(CultureInfo.InvariantCulture, "Selected: {0}d ago · {1}", 89 - day, StatusLabel(day < svc.DayStatus90.Count ? svc.DayStatus90[day] : 0))
                                : "Click any bar to inspect day"),
                            new UIText("Today"),
                        ],
                    },
                ],
            });
        }

        // Latency chart (p50, p95, SLA target) for selected service
        string[] latLabels = ["00:00", "02:00", "04:00", "06:00", "08:00", "10:00", "12:00", "14:00", "16:00", "18:00", "20:00", "22:00"];
        var targetLine = Enumerable.Repeat(active.TargetSlaMs, active.P95LatencyMs.Count).ToArray();
        var latencySeries = new List<LineSeries>
        {
            new("p95 (ms)", active.P95LatencyMs, tokens.Series1),
            new("p50 (ms)", active.P50LatencyMs, tokens.Success),
            new("SLA Target (" + active.TargetSlaMs.ToString("0", CultureInfo.InvariantCulture) + "ms)", targetLine, tokens.Warning),
        };

        var incidents = GetIncidentsForWeek(weekPage);
        string[] weekLabels = ["This week", "Last week", "2 weeks ago"];

        var bottomGrid = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-[1.35fr_1fr] gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 overflow-x-auto",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 flex-wrap",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new UIText(active.Name + " response latency") { Class = "text-sm font-semibold text-foreground" },
                                        new UIText(string.Format(
                                            CultureInfo.InvariantCulture,
                                            "p50 {0:0} ms · p95 {1:0} ms · SLA target < {2:0} ms",
                                            active.P50LatencyMs.Average(),
                                            active.P95LatencyMs.Average(),
                                            active.TargetSlaMs))
                                        { Class = "text-xs text-secondary tabular-nums" },
                                    ],
                                },
                                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(active.Region)] },
                            ],
                        },
                        new LineChart
                        {
                            Series = latencySeries,
                            Labels = latLabels,
                            Width = 480f,
                            Height = 200f,
                            ShowArea = false,
                            ShowDots = true,
                            ShowLegend = true,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Incident timeline · " + weekLabels[weekPage]) { Class = "text-sm font-semibold text-foreground" },
                                new Div
                                {
                                    Class = "flex items-center gap-1",
                                    Children =
                                    [
                                        BlockParts.PillButton("←", false, () =>
                                        {
                                            if (weekPage < 2) _incidentWeek.Value = weekPage + 1;
                                        }),
                                        BlockParts.PillButton("→", false, () =>
                                        {
                                            if (weekPage > 0) _incidentWeek.Value = weekPage - 1;
                                        }),
                                    ],
                                },
                            ],
                        },
                        new Timeline { Items = incidents },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-uptime-status",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, statusBadge, ArcIcons.ShieldCheck),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex flex-col gap-3", Children = serviceCards },
                        bottomGrid,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string StatusLabel(int code) => code switch
    {
        2 => "Major outage",
        1 => "Partial degradation",
        _ => "Operational (100%)",
    };

    private static TimelineItem[] GetIncidentsForWeek(int weekPage) => weekPage switch
    {
        1 =>
        [
            new("Webhook delivery delay resolved", "Backlog cleared in eu-central-1 after scaling worker replicas.", "8 days ago · 14m", TimelineTone.Warning, ArcIcons.Clock),
            new("Scheduled TLS certificate rotation", "Zero-downtime cert swap completed across all edge PoPs.", "11 days ago · 0m impact", TimelineTone.Success, ArcIcons.ShieldCheck),
        ],
        2 =>
        [
            new("Database read replica failover", "Automatic promotion completed in 28 seconds; transient 503s on reports.", "17 days ago · 6m", TimelineTone.Danger, ArcIcons.TriangleAlert),
            new("Edge CDN cache warm-up", "Purged stale static assets following v4.12 deployment.", "19 days ago · 2m", TimelineTone.Accent, ArcIcons.Server),
        ],
        _ =>
        [
            new("Elevated p95 latency on Inference API", "Mitigated by rerouting traffic from us-east-1b to us-east-1c.", "2 days ago · 11m", TimelineTone.Warning, ArcIcons.Activity),
            new("All core services healthy", "Zero customer-facing incidents recorded in the last 48 hours.", "Today · Ongoing", TimelineTone.Success, ArcIcons.CircleCheck),
        ],
    };

    private static int[] MakeDays(params (int Day, int Status)[] anomalies)
    {
        var arr = new int[90];
        for (int i = 0; i < anomalies.Length; i++)
        {
            int d = anomalies[i].Day;
            if (d >= 0 && d < 90) arr[d] = anomalies[i].Status;
        }
        return arr;
    }

    private static readonly UptimeServiceModel[] DefaultServices =
    [
        new("api", "Core GraphQL & REST API", "Global Edge", 99.98, 160,
            MakeDays((31, 1), (74, 1)),
            [38, 36, 34, 35, 42, 48, 52, 50, 49, 46, 43, 40],
            [92, 88, 84, 86, 108, 126, 138, 131, 124, 118, 106, 98]),
        new("ingest", "Telemetry Ingest Pipeline", "us-east · eu-central", 99.94, 220,
            MakeDays((18, 2), (56, 1), (82, 1)),
            [62, 58, 55, 60, 74, 86, 92, 88, 84, 79, 71, 66],
            [148, 136, 129, 142, 178, 204, 212, 198, 191, 176, 164, 154]),
        new("auth", "SSO & Identity Gateway", "Multi-region", 99.99, 110,
            MakeDays((61, 1)),
            [24, 22, 21, 22, 26, 29, 31, 30, 29, 27, 25, 24],
            [58, 54, 52, 55, 68, 76, 82, 79, 75, 71, 65, 61]),
    ];
}
