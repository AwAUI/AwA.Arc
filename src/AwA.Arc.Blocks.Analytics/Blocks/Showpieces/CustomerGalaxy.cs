using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Customer dot node rendered inside <see cref="CustomerGalaxy"/>.</summary>
public sealed record GalaxyCustomer(string Id, string Name, string Tier, string HealthBand, double ArrUsd, int Seats, double AngleRad, double Radius);

/// <summary>
/// Customer portfolio scatter/galaxy visualizer sized by ARR and colored by health band,
/// with cluster grouping modes (Galaxy, By Health, By Tier), focus filter, and live cluster totals.
/// </summary>
public sealed partial class CustomerGalaxy : Component
{
    private static readonly SegmentedOption[] GroupOptions =
    [
        new("galaxy", "Galaxy"),
        new("health", "By Health"),
        new("tier", "By Tier"),
    ];

    private static readonly string[] FocusFilters = ["All", "Healthy", "Watch", "At Risk"];

    private readonly State<string> _groupMode = new("galaxy");
    private readonly State<string> _focusBand = new("All");
    private readonly State<double> _zoom = new(1.0);
    private readonly State<string> _selectedId = new("c1");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Customer ARR galaxy";
    public string Subtitle { get; set; } = "Every customer plotted by ARR size and health band. Group into clusters or zoom into risk cohorts.";
    public IReadOnlyList<GalaxyCustomer> Customers { get; set; } = DefaultCustomers;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var customers = Customers ?? Array.Empty<GalaxyCustomer>();
        string mode = _groupMode.Value;
        string focus = _focusBand.Value;
        double zoom = Math.Clamp(_zoom.Value, 0.7, 1.8);

        var filtered = focus == "All"
            ? customers.ToArray()
            : customers.Where(c => string.Equals(c.HealthBand, focus, StringComparison.Ordinal)).ToArray();

        var selected = filtered.FirstOrDefault(c => string.Equals(c.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? (filtered.Length > 0 ? filtered[0] : customers[0]);

        double totalArr = filtered.Sum(c => c.ArrUsd);
        int totalSeats = filtered.Sum(c => c.Seats);
        double maxArr = customers.Count > 0 ? customers.Max(c => c.ArrUsd) : 1;

        var trailing = new SegmentedControl
        {
            Options = GroupOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _groupMode.Value = v;
                _announcement.Value = "Grouped customer galaxy by " + v;
            },
        };

        var filterPills = new NodeList(FocusFilters.Length);
        for (int i = 0; i < FocusFilters.Length; i++)
        {
            string band = FocusFilters[i];
            int count = band == "All" ? customers.Count : customers.Count(c => string.Equals(c.HealthBand, band, StringComparison.Ordinal));
            filterPills.Add(BlockParts.PillButton(band, string.Equals(focus, band, StringComparison.Ordinal), () =>
            {
                _focusBand.Value = band;
                _announcement.Value = "Focused " + band + " accounts (" + count.ToString(CultureInfo.InvariantCulture) + ").";
            }, count.ToString(CultureInfo.InvariantCulture)));
        }

        Color bgCol = tokens.SurfaceMuted;
        Color ringCol = tokens.Border;
        Color healthyCol = tokens.Success;
        Color watchCol = tokens.Warning;
        Color riskCol = tokens.Danger;
        Color focusCol = tokens.Foreground;

        var surface = new PaintSurface((dc, bounds) =>
        {
            dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(bgCol, 0.55));
            float cx = bounds.Left + bounds.Width * 0.5f;
            float cy = bounds.Top + bounds.Height * 0.5f;
            float baseR = MathF.Min(bounds.Width, bounds.Height) * 0.40f * (float)zoom;

            if (mode == "galaxy")
            {
                // Concentric orbit rings
                for (int r = 1; r <= 3; r++)
                {
                    float rad = baseR * (r / 3f);
                    dc.StrokePath(
                        VectorPath.FromEllipse(new Rect(cx - rad, cy - rad, rad * 2f, rad * 2f)),
                        ArcColor.WithOpacity(ringCol, 0.55),
                        new Stroke(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [4f, 4f], dashOffset: 0f));
                }
            }
            else
            {
                // Three cluster halos
                for (int c = 0; c < 3; c++)
                {
                    float clusterX = bounds.Left + bounds.Width * (0.20f + c * 0.30f);
                    float haloR = MathF.Min(bounds.Width * 0.14f, bounds.Height * 0.36f) * (float)Math.Min(1.25, zoom);
                    dc.FillCircle(new Point(clusterX, cy), haloR, ArcColor.WithOpacity(ringCol, 0.18));
                    dc.StrokePath(
                        VectorPath.FromEllipse(new Rect(clusterX - haloR, cy - haloR, haloR * 2f, haloR * 2f)),
                        ArcColor.WithOpacity(ringCol, 0.6),
                        new Stroke(1f));
                }
            }

            // Plot every customer dot
            for (int i = 0; i < customers.Count; i++)
            {
                var c = customers[i];
                bool inFocus = focus == "All" || string.Equals(c.HealthBand, focus, StringComparison.Ordinal);
                bool isSel = string.Equals(c.Id, selected.Id, StringComparison.Ordinal);

                Point pos = ComputeDotPosition(c, i, mode, bounds, cx, cy, baseR);
                float dotR = 5f + (float)Math.Sqrt(c.ArrUsd / maxArr) * 15f;
                Color dotCol = c.HealthBand switch
                {
                    "Healthy" => healthyCol,
                    "Watch" => watchCol,
                    _ => riskCol,
                };

                float alpha = inFocus ? (isSel ? 1.0f : 0.82f) : 0.18f;
                if (isSel)
                {
                    dc.FillCircle(pos, dotR + 6f, ArcColor.WithOpacity(dotCol, 0.24));
                }
                dc.FillCircle(pos, dotR, ArcColor.WithOpacity(dotCol, alpha));
                if (isSel)
                {
                    dc.StrokePath(
                        VectorPath.FromEllipse(new Rect(pos.X - dotR - 2f, pos.Y - dotR - 2f, (dotR + 2f) * 2f, (dotR + 2f) * 2f)),
                        focusCol,
                        new Stroke(1.8f));
                }
            }
        })
        {
            Width = 560f,
            Height = 290f,
            Style = "width: 100%; height: 290px;",
            Class = "block",
        };

        // Top accounts list in current focus
        var topList = filtered.OrderByDescending(c => c.ArrUsd).Take(6).ToArray();
        var accountRows = new NodeList(topList.Length);
        for (int i = 0; i < topList.Length; i++)
        {
            var c = topList[i];
            bool active = string.Equals(c.Id, selected.Id, StringComparison.Ordinal);
            BlockStatusTone tone = c.HealthBand == "Healthy" ? BlockStatusTone.Success : (c.HealthBand == "Watch" ? BlockStatusTone.Warning : BlockStatusTone.Danger);
            accountRows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex items-center justify-between gap-2 rounded-control border px-3 py-2 cursor-pointer",
                    active ? "border-accent bg-accent-subtle/35" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedId.Value = c.Id;
                    _announcement.Value = string.Format(CultureInfo.InvariantCulture, "Selected {0} ({1} ARR, {2}).", c.Name, BlockParts.FormatCurrency(c.ArrUsd), c.HealthBand);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = BlockParts.Cn("size-2.5 shrink-0 rounded-pill", BlockParts.ToneDotClass(tone)) },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(c.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1} seats", c.Tier, c.Seats)) { Class = "text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new UIText(BlockParts.FormatCurrency(c.ArrUsd)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
                ],
            });
        }

        // Cluster label captions when grouped
        Node? clusterCaptions = null;
        if (mode != "galaxy")
        {
            string[] names = mode == "health" ? ["Healthy", "Watch", "At Risk"] : ["Enterprise", "Mid-Market", "Growth"];
            clusterCaptions = new Div
            {
                Class = "grid grid-cols-3 text-center text-xs font-semibold text-secondary pt-1",
                Children = [new UIText(names[0]), new UIText(names[1]), new UIText(names[2])],
            };
        }

        var canvasCol = new NodeList { surface };
        if (clusterCaptions is not null) canvasCol.Add(clusterCaptions);
        canvasCol.Add(new Div
        {
            Class = "flex items-center gap-3 pt-2",
            Children =
            [
                new UIText(string.Format(CultureInfo.InvariantCulture, "Zoom {0:0.0}×", zoom)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                new Div
                {
                    Class = "flex-1",
                    Children = [new Slider { Min = 70, Max = 180, Step = 5, Value = Math.Round(zoom * 100), ValueChanged = v => _zoom.Value = v / 100.0 }],
                },
                BlockParts.PillButton("Reset", false, () => _zoom.Value = 1.0),
            ],
        });

        return BlockParts.Shell(
            "arc-block-customer-galaxy",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Sparkles),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = filterPills },
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("In-view ARR", BlockParts.FormatCurrency(totalArr), filtered.Length.ToString(CultureInfo.InvariantCulture) + " accounts", true),
                                BlockParts.KpiTile("Active seats", totalSeats.ToString("N0", CultureInfo.InvariantCulture), "Avg " + (filtered.Length > 0 ? (totalSeats / filtered.Length).ToString(CultureInfo.InvariantCulture) : "0") + " / acct", null),
                                BlockParts.KpiTile("Selected account", selected.Name, BlockParts.FormatCurrency(selected.ArrUsd) + " · " + selected.HealthBand, selected.HealthBand == "Healthy"),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div { Class = "flex flex-1 flex-col rounded-panel border border-border bg-surface-raised p-4 min-w-0", Children = canvasCol },
                                new Div
                                {
                                    Class = "flex flex-col gap-2 w-full lg:w-[276px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        new UIText("Largest accounts in view") { Class = "text-xs font-semibold text-foreground pb-1 border-b border-border-subtle" },
                                        new Div { Class = "flex flex-col gap-1.5", Children = accountRows },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static Point ComputeDotPosition(GalaxyCustomer c, int idx, string mode, Rect bounds, float cx, float cy, float baseR)
    {
        if (mode == "galaxy")
        {
            float r = (float)(c.Radius * baseR);
            return new Point(cx + MathF.Cos((float)c.AngleRad) * r, cy + MathF.Sin((float)c.AngleRad) * r * 0.78f);
        }

        int bucket = mode == "health"
            ? (c.HealthBand == "Healthy" ? 0 : (c.HealthBand == "Watch" ? 1 : 2))
            : (c.Tier == "Enterprise" ? 0 : (c.Tier == "Mid-Market" ? 1 : 2));

        float clusterX = bounds.Left + bounds.Width * (0.20f + bucket * 0.30f);
        float angle = idx * 2.39996f; // golden angle spiral packing
        float dist = 16f + (idx % 5) * 14f;
        return new Point(clusterX + MathF.Cos(angle) * dist, cy + MathF.Sin(angle) * dist);
    }

    private static readonly GalaxyCustomer[] DefaultCustomers =
    [
        new("c1", "Helios Robotics", "Enterprise", "Healthy", 310_000, 420, 0.3, 0.34),
        new("c2", "Meridian Health", "Enterprise", "Healthy", 268_000, 360, 1.4, 0.42),
        new("c3", "Northwind Logistics", "Enterprise", "Watch", 184_000, 200, 2.5, 0.56),
        new("c4", "Vanguard Retail", "Enterprise", "Healthy", 242_000, 310, 3.6, 0.38),
        new("c5", "Cobalt Systems", "Enterprise", "At Risk", 156_000, 180, 4.8, 0.78),
        new("c6", "Apex Cloud", "Enterprise", "Healthy", 218_000, 275, 5.7, 0.46),
        new("c7", "Kestrel Bio", "Mid-Market", "Healthy", 112_000, 140, 0.9, 0.62),
        new("c8", "Solstice Media", "Mid-Market", "Watch", 94_000, 118, 2.0, 0.68),
        new("c9", "Cinder Studio", "Mid-Market", "Healthy", 86_000, 102, 3.1, 0.54),
        new("c10", "Harbor Freight Co", "Mid-Market", "At Risk", 78_000, 92, 4.2, 0.84),
        new("c11", "Bluebird Labs", "Growth", "Healthy", 52_000, 68, 5.1, 0.72),
        new("c12", "Quarry AI", "Growth", "Watch", 46_000, 54, 1.1, 0.86),
        new("c13", "Driftwood Digital", "Growth", "At Risk", 38_000, 42, 2.8, 0.91),
        new("c14", "Lumen Analytics", "Growth", "Healthy", 64_000, 82, 3.9, 0.66),
        new("c15", "Redwood Finance", "Mid-Market", "Healthy", 128_000, 158, 5.9, 0.50),
    ];
}
