using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Single daily deviation series rendered as a folded horizon band in <see cref="HorizonChart"/>.</summary>
public sealed record HorizonSeries(string Name, string Unit, IReadOnlyList<double> Deviations);

/// <summary>
/// Dense multi-series horizon band chart folded by selectable band count (1–4 bands),
/// sortable by Name, Peak, or Latest deviation, with a synchronized day crosshair scrubber
/// reading every series at once.
/// </summary>
public sealed partial class HorizonChart : Component
{
    private static readonly SegmentedOption[] BandOptions =
    [
        new("1", "1 band"),
        new("2", "2 bands"),
        new("3", "3 bands"),
        new("4", "4 bands"),
    ];

    private static readonly SegmentedOption[] SortOptions =
    [
        new("peak", "Peak"),
        new("latest", "Latest"),
        new("name", "Name"),
    ];

    private readonly State<int> _bands = new(3);
    private readonly State<string> _sortBy = new("peak");
    private readonly State<int> _dayIndex = new(23);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Horizon telemetry bands";
    public string Subtitle { get; set; } = "Daily deviation from baseline across services folded into compact stacked bands.";
    public IReadOnlyList<HorizonSeries> Series { get; set; } = DefaultSeries;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        int bands = Math.Clamp(_bands.Value, 1, 4);
        string sortBy = _sortBy.Value;
        var raw = Series ?? Array.Empty<HorizonSeries>();
        int dayCount = raw.Count > 0 ? raw.Max(s => s.Deviations.Count) : 30;
        int dayIdx = Math.Clamp(_dayIndex.Value, 0, Math.Max(0, dayCount - 1));

        var sorted = sortBy switch
        {
            "name" => raw.OrderBy(s => s.Name, StringComparer.Ordinal).ToArray(),
            "latest" => raw.OrderByDescending(s => s.Deviations.Count > 0 ? Math.Abs(s.Deviations[^1]) : 0).ToArray(),
            _ => raw.OrderByDescending(s => s.Deviations.Count > 0 ? s.Deviations.Max(Math.Abs) : 0).ToArray(),
        };

        double maxAbs = 1.0;
        for (int i = 0; i < sorted.Length; i++)
        {
            var vals = sorted[i].Deviations;
            for (int j = 0; j < vals.Count; j++)
            {
                double a = Math.Abs(vals[j]);
                if (a > maxAbs) maxAbs = a;
            }
        }

        var trailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = BandOptions,
                    Value = bands.ToString(CultureInfo.InvariantCulture),
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b))
                        {
                            _bands.Value = b;
                            _announcement.Value = "Folded horizon into " + v + " bands.";
                        }
                    },
                },
                new SegmentedControl
                {
                    Options = SortOptions,
                    Value = sortBy,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _sortBy.Value = v;
                        _announcement.Value = "Sorted horizon rows by " + v;
                    },
                },
            ],
        };

        Color posColor = tokens.Series1;
        Color negColor = tokens.Danger;
        Color trackBg = tokens.SurfaceMuted;
        Color cursorColor = tokens.Foreground;

        var rows = new NodeList(sorted.Length);
        for (int i = 0; i < sorted.Length; i++)
        {
            var s = sorted[i];
            double curVal = dayIdx < s.Deviations.Count ? s.Deviations[dayIdx] : 0;
            double peakVal = s.Deviations.Count > 0 ? s.Deviations.Max(Math.Abs) : 0;
            var valsSnap = s.Deviations;

            var bandCanvas = new DrawingSurface(ctx =>
            {
                var dc = ctx.DrawingContext;
                var bounds = ctx.ContentBox;
                if (bounds.Width <= 4f || bounds.Height <= 4f) return;
                dc.FillRoundRect(new RoundRect(bounds, 4f), trackBg);
                DrawHorizonRow(dc, bounds, valsSnap, bands, maxAbs, posColor, negColor, dayIdx, cursorColor);
            })
            {
                Key = "canvas-" + s.Name,
                Width = 420f,
                Height = 36f,
                PaintVersion = HashCode.Combine(s.Name, sortBy, dayIdx, bands, s.Deviations.Count),
                ClipToBounds = true,
                Style = "width: 100%; height: 36px;",
                Class = "block rounded-sm select-none",
            };

            rows.Add(new Div
            {
                Key = s.Name,
                Class = "grid grid-cols-1 md:grid-cols-[150px_1fr_92px] items-center gap-3 rounded-control border border-border-subtle bg-surface-raised px-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(s.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(string.Format(CultureInfo.InvariantCulture, "Peak ±{0:0.#}{1}", peakVal, s.Unit)) { Class = "text-[11px] text-muted tabular-nums" },
                        ],
                    },
                    bandCanvas,
                    new Div
                    {
                        Class = "flex items-center justify-end",
                        Children =
                        [
                            new Badge
                            {
                                Key = "badge-" + s.Name,
                                Variant = curVal > 0 ? BadgeVariant.Secondary : (curVal < -10 ? BadgeVariant.Danger : BadgeVariant.Default),
                                Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0:+0.#;-0.#;0}{1}", curVal, s.Unit))],
                            },
                        ],
                    },
                ],
            });
        }

        // Synchronized day scrubber
        var scrubber = new Div
        {
            Class = "flex items-center gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new UIText(string.Format(CultureInfo.InvariantCulture, "Day {0} of {1}", dayIdx + 1, dayCount)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
                new Div
                {
                    Class = "flex-1 min-w-[180px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = Math.Max(0, dayCount - 1),
                            Step = 1,
                            Value = dayIdx,
                            ValueChanged = v => _dayIndex.Value = Math.Clamp((int)Math.Round(v), 0, Math.Max(0, dayCount - 1)),
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        BlockParts.PillButton("←", false, () => { if (dayIdx > 0) _dayIndex.Value = dayIdx - 1; }),
                        BlockParts.PillButton("→", false, () => { if (dayIdx + 1 < dayCount) _dayIndex.Value = dayIdx + 1; }),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-horizon-chart",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Activity),
                new Div
                {
                    Class = "flex flex-col gap-3 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-[11px] text-muted flex-wrap gap-2",
                            Children =
                            [
                                new UIText("Blue bands = above baseline · Red bands = below baseline (folded " + bands.ToString(CultureInfo.InvariantCulture) + "×)") { Class = "text-secondary" },
                                new UIText("Synced crosshair active on Day " + (dayIdx + 1).ToString(CultureInfo.InvariantCulture)) { Class = "font-medium text-foreground tabular-nums" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2", Children = rows },
                        scrubber,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static void DrawHorizonRow(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<double> values,
        int bands,
        double maxAbs,
        Color posColor,
        Color negColor,
        int cursorIdx,
        Color cursorColor)
    {
        if (values.Count < 2 || bounds.Width <= 1f || bounds.Height <= 1f) return;

        double bandSize = maxAbs / bands;
        int n = values.Count;
        float stepX = bounds.Width / (n - 1);

        // Positive folded bands (drawn bottom-up)
        for (int b = 0; b < bands; b++)
        {
            double lo = b * bandSize;
            float alpha = 0.22f + 0.22f * b;
            var pb = new PathBuilder();
            pb.MoveTo(bounds.Left, bounds.Bottom);
            for (int i = 0; i < n; i++)
            {
                double v = values[i];
                double hFrac = v > lo ? Math.Clamp((v - lo) / bandSize, 0, 1) : 0;
                float x = bounds.Left + i * stepX;
                float y = bounds.Bottom - (float)hFrac * bounds.Height;
                pb.LineTo(x, y);
            }
            pb.LineTo(bounds.Right, bounds.Bottom);
            pb.Close();
            dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(posColor, alpha));
        }

        // Negative folded bands (drawn top-down)
        for (int b = 0; b < bands; b++)
        {
            double lo = b * bandSize;
            float alpha = 0.22f + 0.22f * b;
            var pb = new PathBuilder();
            pb.MoveTo(bounds.Left, bounds.Top);
            for (int i = 0; i < n; i++)
            {
                double v = -values[i];
                double hFrac = v > lo ? Math.Clamp((v - lo) / bandSize, 0, 1) : 0;
                float x = bounds.Left + i * stepX;
                float y = bounds.Top + (float)hFrac * bounds.Height;
                pb.LineTo(x, y);
            }
            pb.LineTo(bounds.Right, bounds.Top);
            pb.Close();
            dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(negColor, alpha));
        }

        // Synchronized crosshair
        float cx = bounds.Left + Math.Clamp(cursorIdx, 0, n - 1) * stepX;
        dc.DrawLine(new Point(cx, bounds.Top), new Point(cx, bounds.Bottom), cursorColor, new Stroke(1.5f));
    }

    private static readonly HorizonSeries[] DefaultSeries =
    [
        new("Checkout API", "%", [-4, -2, 3, 8, 12, 19, 24, 15, 7, 2, -6, -11, -18, -9, 1, 6, 14, 22, 28, 34, 26, 18, 11, 15, 21, 16, 9, 4, 8, 12]),
        new("Auth Edge", "%", [2, 5, 4, 1, -3, -8, -14, -19, -12, -5, 3, 9, 14, 11, 6, 2, -2, -7, -15, -24, -16, -8, -3, 4, 9, 13, 10, 7, 5, 3]),
        new("Search Index", "%", [8, 11, 16, 22, 29, 36, 41, 33, 25, 19, 14, 10, 6, 3, -1, -4, 2, 7, 15, 21, 27, 31, 28, 22, 18, 15, 12, 9, 14, 19]),
        new("Webhook Queue", "%", [-12, -16, -21, -14, -7, -3, 2, 6, 4, -2, -9, -17, -25, -31, -22, -15, -8, -4, 1, 5, 8, 3, -5, -13, -19, -14, -9, -6, -3, -8]),
        new("Billing Worker", "%", [1, 3, 2, 5, 9, 13, 11, 8, 6, 4, 7, 12, 16, 14, 9, 5, 3, 6, 10, 14, 18, 15, 11, 8, 6, 9, 12, 11, 7, 5]),
        new("Realtime Sync", "%", [-3, 1, 6, 12, 17, 14, 9, 3, -5, -12, -16, -10, -4, 4, 11, 19, 25, 29, 22, 16, 9, 2, -6, -11, -7, 1, 8, 15, 20, 24]),
    ];
}
