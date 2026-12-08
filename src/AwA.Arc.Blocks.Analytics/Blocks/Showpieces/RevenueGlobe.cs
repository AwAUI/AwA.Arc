using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Origin city payment stream feeding headquarters in <see cref="RevenueGlobe"/>.</summary>
public sealed record GlobeCityFlow(string City, string Region, double LonDeg, double LatDeg, double BaseHourlyUsd, int PeakHourUtc);

/// <summary>
/// Global live payments globe showing origin-to-HQ arcs over a dotted projection,
/// a 24-hour timeline scrubber with play/pause stepping, regional filter pills,
/// and a live revenue, region mix, and top-cities sidebar.
/// </summary>
public sealed partial class RevenueGlobe : Component
{
    private static readonly string[] Regions = ["All", "Americas", "EMEA", "APAC"];

    private readonly State<int> _hourUtc = new(15);
    private readonly State<string> _region = new("All");
    private readonly State<bool> _playing = new(false);
    private readonly State<string> _announcement = new("");
    private IDisposable? _timer;

    public string Title { get; set; } = "Global live revenue globe";
    public string Subtitle { get; set; } = "Payment arcs streaming from customer cities to San Francisco HQ across 24 UTC hours.";
    public IReadOnlyList<GlobeCityFlow> Cities { get; set; } = DefaultCities;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var cities = Cities ?? Array.Empty<GlobeCityFlow>();
        int hour = Math.Clamp(_hourUtc.Value, 0, 23);
        string region = _region.Value;
        bool playing = _playing.Value;

        UseEffect(() =>
        {
            StopTimer();
            if (!playing || Root?.Clock is not { } clock) return null;

            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(460), () =>
                {
                    _timer = null;
                    if (!IsMounted || !_playing.Peek()) return;
                    _hourUtc.Value = (_hourUtc.Peek() + 1) % 24;
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopTimer;
        }, playing);

        var activeCities = region == "All"
            ? cities.ToArray()
            : cities.Where(c => string.Equals(c.Region, region, StringComparison.Ordinal)).ToArray();

        // Compute cumulative day revenue up to current UTC hour
        double hourlyNow = 0;
        double cumulativeDay = 0;
        var cityTotals = new (GlobeCityFlow City, double DayUsd, double HourUsd)[activeCities.Length];
        for (int i = 0; i < activeCities.Length; i++)
        {
            var c = activeCities[i];
            double daySum = 0;
            double nowVal = 0;
            for (int h = 0; h <= hour; h++)
            {
                double v = ComputeCityHourUsd(c, h);
                daySum += v;
                if (h == hour) nowVal = v;
            }
            hourlyNow += nowVal;
            cumulativeDay += daySum;
            cityTotals[i] = (c, daySum, nowVal);
        }

        var topCities = cityTotals.OrderByDescending(x => x.DayUsd).Take(5).ToArray();

        // Region pills
        var pills = new NodeList(Regions.Length);
        for (int i = 0; i < Regions.Length; i++)
        {
            string r = Regions[i];
            pills.Add(BlockParts.PillButton(r, string.Equals(region, r, StringComparison.Ordinal), () =>
            {
                _region.Value = r;
                _announcement.Value = "Filtered globe arcs to " + r;
            }));
        }

        // Globe PaintSurface with dotted land/graticule sphere + arcs to HQ (SF: -122, 37)
        Color globeFill = tokens.SurfaceMuted;
        Color gridCol = tokens.Border;
        Color arcCol = tokens.Series1;
        Color hqCol = tokens.Success;
        Color pulseCol = tokens.Accent;
        double rotationLon = -45.0 + (hour - 12) * 3.2;

        var surface = new PaintSurface((dc, bounds) =>
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            float cy = bounds.Top + bounds.Height * 0.5f;
            float radius = MathF.Min(bounds.Width, bounds.Height) * 0.43f;

            // Globe disc
            dc.FillCircle(new Point(cx, cy), radius, ArcColor.WithOpacity(globeFill, 0.75));
            dc.StrokePath(
                VectorPath.FromEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f)),
                tokens.BorderStrong,
                new Stroke(1.4f));

            // Dotted globe latitude/longitude mesh
            for (int lat = -60; lat <= 60; lat += 20)
            {
                for (int lon = -180; lon < 180; lon += 15)
                {
                    if (ProjectSphere(lon, lat, rotationLon, cx, cy, radius, out var pt, out float z))
                    {
                        dc.FillCircle(pt, z > 0.35f ? 1.5f : 1.0f, ArcColor.WithOpacity(gridCol, 0.40 + z * 0.45));
                    }
                }
            }

            // HQ point (San Francisco)
            bool hqVisible = ProjectSphere(-122.4, 37.8, rotationLon, cx, cy, radius, out var hqPt, out _);
            if (!hqVisible)
            {
                hqPt = new Point(cx - radius * 0.72f, cy - radius * 0.28f);
            }

            // Great-circle style quadratic arcs from active cities to HQ
            for (int i = 0; i < cityTotals.Length; i++)
            {
                var (c, _, nowVal) = cityTotals[i];
                if (!ProjectSphere(c.LonDeg, c.LatDeg, rotationLon, cx, cy, radius, out var pt, out _))
                {
                    // Project back-side cities gently onto the limb
                    double radLon = (c.LonDeg - rotationLon) * (Math.PI / 180.0);
                    double radLat = c.LatDeg * (Math.PI / 180.0);
                    pt = new Point(
                        cx + (float)(Math.Sin(radLon) * Math.Cos(radLat) * radius * 0.88),
                        cy - (float)(Math.Sin(radLat) * radius * 0.88));
                }

                float midX = (pt.X + hqPt.X) * 0.5f;
                float midY = (pt.Y + hqPt.Y) * 0.5f - 36f;

                var pb = new PathBuilder();
                pb.MoveTo(pt);
                pb.QuadTo(new Point(midX, midY), hqPt);
                float weight = 1.4f + (float)Math.Min(2.4, nowVal / 4500.0);
                dc.StrokePath(pb.ToPath(), ArcColor.WithOpacity(arcCol, 0.68), new Stroke(weight, StrokeCap.Round));

                // Animated pulse bead moving along curve based on hour
                float u = ((hour * 0.19f + i * 0.23f) % 1.0f);
                float inv = 1f - u;
                float bx = inv * inv * pt.X + 2f * inv * u * midX + u * u * hqPt.X;
                float by = inv * inv * pt.Y + 2f * inv * u * midY + u * u * hqPt.Y;
                dc.FillCircle(new Point(bx, by), 3.4f, pulseCol);

                // Origin city node
                dc.FillCircle(pt, 3.8f, arcCol);
            }

            // HQ glow beacon
            dc.FillCircle(hqPt, 9.5f, ArcColor.WithOpacity(hqCol, 0.25));
            dc.FillCircle(hqPt, 4.8f, hqCol);
        })
        {
            Width = 500f,
            Height = 300f,
            Style = "width: 100%; height: 300px;",
            Class = "block",
        };

        // Top cities sidebar
        double maxCityUsd = topCities.Length > 0 ? topCities[0].DayUsd : 1;
        var cityRows = new NodeList(topCities.Length);
        for (int i = 0; i < topCities.Length; i++)
        {
            var item = topCities[i];
            cityRows.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs gap-2",
                        Children =
                        [
                            new UIText(item.City.City + " · " + item.City.Region) { Class = "font-medium text-foreground truncate" },
                            new UIText(BlockParts.FormatCurrency(item.DayUsd)) { Class = "font-semibold text-foreground tabular-nums shrink-0" },
                        ],
                    },
                    BlockParts.ProgressBar(item.DayUsd / Math.Max(1, maxCityUsd), i == 0 ? "bg-accent" : "bg-series-2", "h-1.5"),
                ],
            });
        }

        // Day timeline scrubber
        var scrubber = new Div
        {
            Class = "flex items-center gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                BlockParts.PillButton(playing ? "Pause" : "Replay day", playing, () => _playing.Value = !playing, icon: playing ? ArcIcons.Pause : ArcIcons.Play),
                new Div
                {
                    Class = "flex-1 min-w-[160px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 23,
                            Step = 1,
                            Value = hour,
                            ValueChanged = v =>
                            {
                                _playing.Value = false;
                                _hourUtc.Value = Math.Clamp((int)Math.Round(v), 0, 23);
                            },
                        },
                    ],
                },
                new Badge
                {
                    Variant = BadgeVariant.Secondary,
                    Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0:00}:00 UTC", hour))],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-revenue-globe",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = pills }, ArcIcons.Globe),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-1 flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 min-w-0",
                                    Children = [surface, scrubber],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-3 w-full lg:w-[290px] shrink-0",
                                    Children =
                                    [
                                        BlockParts.KpiTile("Cumulative revenue (00:00–" + hour.ToString("00", CultureInfo.InvariantCulture) + ":00)", BlockParts.FormatCurrency(cumulativeDay), "Run rate " + BlockParts.FormatCurrency(hourlyNow) + "/hr", true),
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-raised p-4 flex-1",
                                            Children =
                                            [
                                                new Div
                                                {
                                                    Class = "flex items-center justify-between border-b border-border-subtle pb-1.5",
                                                    Children =
                                                    [
                                                        new UIText("Top origin cities") { Class = "text-xs font-semibold text-foreground" },
                                                        new UIText(region) { Class = "text-[11px] text-muted" },
                                                    ],
                                                },
                                                new Div { Class = "flex flex-col gap-2.5", Children = cityRows },
                                            ],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static bool ProjectSphere(double lonDeg, double latDeg, double centerLonDeg, float cx, float cy, float radius, out Point pt, out float z)
    {
        double lon = (lonDeg - centerLonDeg) * (Math.PI / 180.0);
        double lat = latDeg * (Math.PI / 180.0);
        double cosLat = Math.Cos(lat);
        double x = cosLat * Math.Sin(lon);
        double y = Math.Sin(lat);
        double zv = cosLat * Math.Cos(lon);
        z = (float)zv;
        pt = new Point(cx + (float)(x * radius), cy - (float)(y * radius));
        return zv >= 0.0;
    }

    private static double ComputeCityHourUsd(GlobeCityFlow city, int hourUtc)
    {
        double dist = Math.Min(Math.Abs(hourUtc - city.PeakHourUtc), 24 - Math.Abs(hourUtc - city.PeakHourUtc));
        double wave = 0.45 + 0.85 * Math.Exp(-Math.Pow(dist / 5.0, 2));
        return Math.Round(city.BaseHourlyUsd * wave);
    }

    private static readonly GlobeCityFlow[] DefaultCities =
    [
        new("New York", "Americas", -74.0, 40.7, 6800, 16),
        new("London", "EMEA", -0.1, 51.5, 5900, 11),
        new("Berlin", "EMEA", 13.4, 52.5, 4200, 10),
        new("Tokyo", "APAC", 139.7, 35.7, 5100, 3),
        new("Singapore", "APAC", 103.8, 1.3, 4400, 5),
        new("Toronto", "Americas", -79.4, 43.7, 3600, 17),
        new("São Paulo", "Americas", -46.6, -23.5, 2900, 15),
        new("Sydney", "APAC", 151.2, -33.9, 3200, 2),
        new("Paris", "EMEA", 2.3, 48.9, 3800, 12),
    ];
}
