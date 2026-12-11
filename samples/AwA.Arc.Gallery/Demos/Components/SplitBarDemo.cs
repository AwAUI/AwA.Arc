using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Pro;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="SplitBar"/>:
/// official "Traffic by source · Sessions on northwind.shop" with 7d/30d/90d spring reflow and dynamic segment
/// add/remove, storage quota bar with empty remainder capacity and value/percent legend toggle, and a dense
/// narrow-shares lane showcasing 3-pass collision-avoided outside labels with cubic Bezier S-curve leaders.
/// </summary>
public static partial class SplitBarDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("split-bar", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Traffic by source",
                "Hover or arrow through segments to trigger +4.5% damped-harmonic hover widening with proportional sibling give-way, switch between 7d/30d/90d to watch shares and odometer digits reflow smoothly, or click legend entries to hide segments (try hiding the last remaining share for the refusal shake).",
                toasts => new TrafficBySourceDemo { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new SplitBar
                {
                    Title = "Traffic by source",
                    Description = "Sessions on northwind.shop",
                    Unit = "sessions",
                    Segments =
                    [
                        new("organic", "Organic search", 41600),
                        new("direct", "Direct", 24800),
                        new("paid", "Paid search", 19100),
                        new("social", "Social", 9900),
                        new("referral", "Referral", 3100),
                        new("other", "Other", 1500),
                    ],
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <SplitBar Title="Traffic by source"
                          Description="Sessions on northwind.shop"
                          Unit="sessions"
                          Segments="@_segments" />
                """),
            new ComponentDemoSection(
                "Capacity quota & remainder",
                "Set Total larger than the sum of parts to leave the unused portion of the track open as a hollow remainder entry, and toggle ShowsPercent to switch legend readouts between percentages and formatted values.",
                toasts => new StorageCapacityDemo { Toasts = toasts },
                """
                new SplitBar
                {
                    Title = "Cluster NVMe storage",
                    Description = "512 GB provisioned volume",
                    Total = 512,
                    RemainderLabel = "Free space",
                    ValueSuffix = " GB",
                    ValueDecimals = 1,
                    ShowsPercent = false,
                    Segments = storageSegments,
                };
                """,
                AwauiCode: """
                <SplitBar Title="Cluster NVMe storage"
                          Description="512 GB provisioned volume"
                          Total="512"
                          RemainderLabel="Free space"
                          ValueSuffix=" GB"
                          ValueDecimals="1"
                          ShowsPercent="false"
                          Segments="@_storage" />
                """),
            new ComponentDemoSection(
                "Outside label lane & S-curve leaders",
                "Shares too narrow to hold an inside label glide into the collision-avoided lane below the bar with cubic Bezier S-curve leader lines. Hovering any narrow sliver widens it just enough to reveal its label cleanly inside the track.",
                toasts => new NarrowLaneDemo { Toasts = toasts },
                """
                new SplitBar
                {
                    Title = "Response status codes",
                    Description = "Edge gateway requests (last 24h)",
                    Unit = "req",
                    Segments =
                    [
                        new("2xx", "200 OK", 91400),
                        new("3xx", "304 Cache", 4200),
                        new("404", "404 Miss", 2100),
                        new("429", "429 Limit", 1400),
                        new("5xx", "502 Edge", 900),
                    ],
                };
                """,
                AwauiCode: """
                <SplitBar Title="Response status codes"
                          Description="Edge gateway requests (last 24h)"
                          Unit="req"
                          Segments="@_statusCodes" />
                """),
        ],
        [
            new("Title / Description", "string? / string?", "null", "Heading and subtitle paired with the blur-crossfading odometer readout."),
            new("Unit", "string?", "null", "Unit word appended after values in the readout and screen-reader announcements."),
            new("TotalLabel", "string", "\"Total\"", "Readout label shown when no segment is highlighted."),
            new("Total", "double", "NaN", "Optional capacity larger than the sum of visible parts; leaves the remainder empty on the track."),
            new("RemainderLabel", "string?", "\"Remaining\"", "Legend label for the empty remainder when Total exceeds the visible sum; null omits it."),
            new("ValueDecimals / Prefix / Suffix", "int / string? / string?", "0 / null / null", "Controls numeric value formatting (0–6 decimals, e.g. \"$\" prefix or \" GB\" suffix)."),
            new("FormatValueFunc", "Func<double, string>?", "null", "Custom formatter overriding built-in prefix/decimals/suffix formatting."),
            new("Segments", "IReadOnlyList<SplitBarSegment>", "[]", "Proportional shares matched by stable Id for smooth spring reflow across updates."),
            new("ShowLegend", "bool", "true", "Shows the interactive toggleable legend below the bar."),
            new("ShowReadout", "bool", "true", "Shows the rolling odometer readout beside the heading."),
            new("ShowsPercent", "bool", "true", "Displays share percentages in the legend; false shows formatted values instead."),
            new("HighlightedIndex", "int?", "null", "Optional controlled highlighted segment index (-1 for none)."),
            new("OnSegmentClick", "Action<SplitBarSegment>?", "null", "Raised when a segment or legend entry is clicked."),
            new("OnSegmentInvoked", "Action<SplitBarSegmentInvokeEventArgs>?", "null", "Raised on bar click or Enter/Space; set Handled = true to prevent keyboard toggle."),
            new("OnHiddenChanged", "Action<SplitBarSegment, bool>?", "null", "Raised when a segment is hidden or restored."),
        ]);

    private sealed partial class TrafficBySourceDemo : Component
    {
        private readonly State<string> _range = new("30d");
        private readonly State<bool> _includeEmail = new(false);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string range = _range.Value;
            bool includeEmail = _includeEmail.Value;

            var list = new List<SplitBarSegment>(7);
            switch (range)
            {
                case "7d":
                    list.Add(new("organic", "Organic search", 9840));
                    list.Add(new("direct", "Direct", 6420));
                    list.Add(new("paid", "Paid search", 4910));
                    list.Add(new("social", "Social", 3120));
                    if (includeEmail) list.Add(new("email", "Newsletter", 1850));
                    list.Add(new("referral", "Referral", 890));
                    list.Add(new("other", "Other", 410));
                    break;
                case "90d":
                    list.Add(new("organic", "Organic search", 138200));
                    list.Add(new("direct", "Direct", 74500));
                    list.Add(new("paid", "Paid search", 58900));
                    list.Add(new("social", "Social", 27400));
                    if (includeEmail) list.Add(new("email", "Newsletter", 19600));
                    list.Add(new("referral", "Referral", 11200));
                    list.Add(new("other", "Other", 5800));
                    break;
                default:
                    list.Add(new("organic", "Organic search", 41600));
                    list.Add(new("direct", "Direct", 24800));
                    list.Add(new("paid", "Paid search", 19100));
                    list.Add(new("social", "Social", 9900));
                    if (includeEmail) list.Add(new("email", "Newsletter", 6400));
                    list.Add(new("referral", "Referral", 3100));
                    list.Add(new("other", "Other", 1500));
                    break;
            }

            var toolbar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5",
                        Children =
                        [
                            PillBtn("7 days", range == "7d", () => _range.Value = "7d"),
                            PillBtn("30 days", range == "30d", () => _range.Value = "30d"),
                            PillBtn("90 days", range == "90d", () => _range.Value = "90d"),
                        ],
                    },
                    PillBtn(includeEmail ? "Remove Newsletter" : "+ Add Newsletter", includeEmail, () => _includeEmail.Value = !includeEmail),
                ],
            };

            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    toolbar,
                    new SplitBar
                    {
                        Title = "Traffic by source",
                        Description = "Sessions on northwind.shop",
                        Unit = "sessions",
                        Segments = list,
                        OnHiddenChanged = (seg, hidden) =>
                            Toasts?.Show(hidden ? $"Hidden {seg.Label}" : $"Restored {seg.Label}"),
                    },
                ],
            };
        }
    }

    private sealed partial class StorageCapacityDemo : Component
    {
        private readonly State<bool> _showsPercent = new(false);
        private readonly State<bool> _expandedQuota = new(false);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            bool showsPercent = _showsPercent.Value;
            bool expanded = _expandedQuota.Value;
            double total = expanded ? 1024.0 : 512.0;

            SplitBarSegment[] segments =
            [
                new("models", "Model weights", 184.6),
                new("datasets", "Datasets", 112.4),
                new("artifacts", "Build artifacts", 54.8),
                new("logs", "Telemetry logs", 18.2),
            ];

            var controls = new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5",
                        Children =
                        [
                            PillBtn("512 GB disk", !expanded, () => _expandedQuota.Value = false),
                            PillBtn("1,024 GB disk", expanded, () => _expandedQuota.Value = true),
                        ],
                    },
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5",
                        Children =
                        [
                            PillBtn("Values (GB)", !showsPercent, () => _showsPercent.Value = false),
                            PillBtn("Shares (%)", showsPercent, () => _showsPercent.Value = true),
                        ],
                    },
                ],
            };

            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    controls,
                    new SplitBar
                    {
                        Title = "Cluster NVMe storage",
                        Description = string.Format(CultureInfo.InvariantCulture, "{0:N0} GB provisioned volume", total),
                        Total = total,
                        RemainderLabel = "Free space",
                        ValueSuffix = " GB",
                        ValueDecimals = 1,
                        ShowsPercent = showsPercent,
                        Segments = segments,
                    },
                ],
            };
        }
    }

    private sealed partial class NarrowLaneDemo : Component
    {
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            SplitBarSegment[] segments =
            [
                new("2xx", "200 OK", 91400),
                new("3xx", "304 Cache", 4200),
                new("404", "404 Miss", 2100),
                new("429", "429 Limit", 1400),
                new("5xx", "502 Edge", 900),
            ];

            return new SplitBar
            {
                Title = "Response status codes",
                Description = "Edge gateway requests (last 24h)",
                Unit = "req",
                Segments = segments,
            };
        }
    }

    private static UIButton PillBtn(string label, bool active, Action onClick)
    {
        var btn = new UIButton(label)
        {
            Class = active
                ? "h-6 rounded-pill border-0 bg-surface px-2.5 text-xs font-medium text-foreground shadow-resting cursor-pointer"
                : "h-6 rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
