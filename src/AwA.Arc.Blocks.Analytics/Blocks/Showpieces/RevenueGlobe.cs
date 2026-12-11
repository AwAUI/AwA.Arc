using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Origin city payment stream feeding headquarters in <see cref="RevenueGlobe"/>.</summary>
public sealed record GlobeCityFlow(string City, string Region, double LonDeg, double LatDeg, double BaseHourlyUsd, int PeakHourUtc);

/// <summary>
/// Global live payments globe (1:1 port of official <c>TKCode.Arc/Blocks/Showpieces/RevenueGlobe</c>):
/// <para>
/// Renders Natural Earth 1:110m Fibonacci land &amp; ocean dot lattices on a retained <see cref="DrawingSurface"/>,
/// true 3D great-circle Slerp lifted payment arcs with animated flight heads and launch/arrival geodesic rings,
/// interactive drag-to-orbit with inertia, smooth camera fly-to on city/region selection, a 24-hour UTC timeline
/// scrubber with play/pause replay, regional filter pills, and a live revenue &amp; top-cities sidebar — with
/// 0 per-frame DOM rebuilds and 0 idle timers.
/// </para>
/// </summary>
public sealed partial class RevenueGlobe : Component
{
    private static readonly string[] Regions = ["All", "Americas", "EMEA", "APAC"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<int> _hourUtc = new(15);
    private readonly State<string> _region = new("All");
    private readonly State<string?> _selectedCity = new((string?)null);
    private readonly State<bool> _playing = new(false);
    private readonly State<string> _announcement = new("");

    private readonly RevenueGlobeEngine _engine = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _hoverBadgeRef = new();

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private double _hourAdvanceAccum;
    private int _paintVersion;
    private bool _readyFired;

    // ---- Diagnostics for fidelity & perf verification ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal RevenueGlobeEngine Engine => _engine;

    public string Title { get; set; } = "Global live revenue globe";
    public string Subtitle { get; set; } = "Payment arcs streaming from customer cities to San Francisco HQ across 24 UTC hours.";
    public IReadOnlyList<GlobeCityFlow> Cities { get; set; } = DefaultCities;

    /// <summary>Optional custom Fibonacci land/sea lattice. Defaults to embedded Natural Earth 1:110m.</summary>
    public RevenueGlobeLand? Land { get; set; }

    /// <summary>Headquarters latitude in degrees (default: San Francisco 37.7749°).</summary>
    public double HeadquartersLatDeg { get; set; } = 37.7749;

    /// <summary>Headquarters longitude in degrees (default: San Francisco -122.4194°).</summary>
    public double HeadquartersLonDeg { get; set; } = -122.4194;

    /// <summary>Optional motion level override.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional lifecycle callback invoked when mounted.</summary>
    public Action<RevenueGlobe>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public int CurrentHourUtc => _hourUtc.Peek();
    public string ActiveRegion => _region.Peek();
    public string? ActiveCity => _selectedCity.Peek();
    public bool IsPlaying => _playing.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Selects a city and smoothly flies the globe camera to face it.</summary>
    public void SelectCity(string? cityName)
    {
        _selectedCity.Value = cityName;
        _engine.SelectedCity = cityName;
        if (!string.IsNullOrEmpty(cityName))
        {
            var cities = Cities ?? Array.Empty<GlobeCityFlow>();
            for (int i = 0; i < cities.Count; i++)
            {
                if (string.Equals(cities[i].City, cityName, StringComparison.Ordinal))
                {
                    _engine.FlyToLatLon(cities[i].LatDeg, cities[i].LonDeg, EffectiveMotionLevel == ArcMotionLevel.Full);
                    _engine.LaunchSamplePayment(i);
                    _announcement.Value = "Focused globe on " + cityName;
                    break;
                }
            }
        }
        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Filters active arcs by region and flies the camera to that region's revenue-weighted centroid.</summary>
    public void SelectRegion(string region)
    {
        _region.Value = region;
        _selectedCity.Value = null;
        _engine.SelectedCity = null;
        _announcement.Value = "Filtered globe arcs to " + region;
        _engine.FlyToActiveCentroid(EffectiveMotionLevel == ArcMotionLevel.Full);
        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Toggles live day replay playback.</summary>
    public void TogglePlayback()
    {
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next)
        {
            _hourAdvanceAccum = 0;
            EnsureAnimationLoop();
        }
    }

    /// <summary>Sets the active UTC hour (0–23) and pauses playback.</summary>
    public void SetHour(int hourUtc)
    {
        _playing.Value = false;
        _hourUtc.Value = Math.Clamp(hourUtc, 0, 23);
        InvalidateSurface();
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var cities = Cities ?? Array.Empty<GlobeCityFlow>();
        int hour = Math.Clamp(_hourUtc.Value, 0, 23);
        string region = _region.Value;
        string? selectedCity = _selectedCity.Value;
        bool playing = _playing.Value;

        var activeCities = region == "All"
            ? cities.ToArray()
            : cities.Where(c => string.Equals(c.Region, region, StringComparison.Ordinal)).ToArray();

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

        _engine.SetHeadquarters(HeadquartersLatDeg, HeadquartersLonDeg);
        _engine.SelectedCity = selectedCity;
        _engine.SyncCities(cityTotals);

        var topCities = cityTotals.OrderByDescending(x => x.DayUsd).Take(5).ToArray();

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            EnsureAnimationLoopIfNeeded();
            return StopAnimationLoop;
        });

        // Region pills
        var pills = new NodeList(Regions.Length);
        for (int i = 0; i < Regions.Length; i++)
        {
            string r = Regions[i];
            pills.Add(BlockParts.PillButton(r, string.Equals(region, r, StringComparison.Ordinal), () => SelectRegion(r)));
        }

        // Retained DrawingSurface for 3D orthographic Natural Earth globe (0 per-frame DOM rebuilds!)
        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 500f,
            Height = 320f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 320px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-revenue-globe-surface";

        var hoverBadge = new Div
        {
            Ref = _hoverBadgeRef,
            Class = "pointer-events-none absolute left-3 top-3 rounded-pill border border-border bg-surface/90 px-2.5 py-1 text-[11px] font-medium text-foreground shadow-resting",
            Children = [new UIText(selectedCity ?? "Drag to orbit · Click a city")],
        };
        hoverBadge.Attributes["data-slot"] = "arc-revenue-globe-readout";

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-control cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children = [surface, hoverBadge],
        };
        stage.Attributes["data-slot"] = "arc-revenue-globe-stage";

        // Top cities sidebar (clickable -> flies camera to city!)
        double maxCityUsd = topCities.Length > 0 ? topCities[0].DayUsd : 1;
        var cityRows = new NodeList(topCities.Length);
        for (int i = 0; i < topCities.Length; i++)
        {
            var item = topCities[i];
            string cityName = item.City.City;
            bool isSel = string.Equals(selectedCity, cityName, StringComparison.Ordinal);

            var rowBtn = new UIButton
            {
                Key = cityName,
                Class = BlockParts.Cn(
                    "flex w-full flex-col gap-1 rounded-control px-2 py-1.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "bg-accent-subtle/60" : "hover:bg-surface-muted/60"),
                OnClick = _ => SelectCity(isSel ? null : cityName),
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between text-xs gap-2",
                        Children =
                        [
                            new UIText(item.City.City + " · " + item.City.Region) { Class = "font-medium text-foreground truncate" },
                            new UIText(BlockParts.FormatCurrency(item.DayUsd)) { Class = "font-semibold text-foreground tabular-nums shrink-0" },
                        ],
                    },
                    BlockParts.ProgressBar(item.DayUsd / Math.Max(1, maxCityUsd), i == 0 || isSel ? "bg-accent" : "bg-series-2", "h-1.5"),
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-revenue-globe-city-row";
            rowBtn.Attributes["data-city"] = cityName;
            cityRows.Add(rowBtn);
        }

        // Day timeline scrubber
        var scrubber = new Div
        {
            Class = "flex items-center gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                BlockParts.PillButton(playing ? "Pause" : "Replay day", playing, TogglePlayback, icon: playing ? ArcIcons.Pause : ArcIcons.Play),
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
                            ValueChanged = v => SetHour((int)Math.Round(v)),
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
                                    Children = [stage, scrubber],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-3 w-full lg:w-[290px] shrink-0",
                                    Children =
                                    [
                                        BlockParts.KpiTile("Cumulative revenue (00:00–" + hour.ToString("00", CultureInfo.InvariantCulture) + ":00)", BlockParts.FormatCurrency(cumulativeDay), "Run rate " + BlockParts.FormatCurrency(hourlyNow) + "/hr", true),
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4 flex-1",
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
                                                new Div { Class = "flex flex-col gap-1.5", Children = cityRows },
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

    // ---- Pointer Interaction (Zero DOM Rebuilds During Drag!) ----

    private Point ToLocalPoint(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        }
        return e.Position;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocalPoint(e);
        if (_engine.HitTestCity(pt) is { } hitCity)
        {
            SelectCity(hitCity);
            return;
        }
        _engine.BeginDrag(pt);
        EnsureAnimationLoop();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocalPoint(e);
        if (_engine.IsDragging)
        {
            _engine.MoveDrag(pt);
            InvalidateSurface();
            return;
        }
        if (_engine.UpdateHover(pt))
        {
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (_engine.IsDragging)
        {
            _engine.EndDrag();
            EnsureAnimationLoopIfNeeded();
        }
    }

    // ---- Shared UIClock Animation Loop (Zero Idle Timers!) ----

    private void EnsureAnimationLoopIfNeeded()
    {
        if (_playing.Peek() || _engine.HasActiveMotion)
        {
            EnsureAnimationLoop();
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const double dt = 1.0 / 60.0;
        bool playing = _playing.Peek();
        var motion = EffectiveMotionLevel;

        bool moving = _engine.Step(dt, playing, motion);
        InvalidateSurface();

        if (playing)
        {
            _hourAdvanceAccum += dt;
            if (_hourAdvanceAccum >= 0.90)
            {
                _hourAdvanceAccum = 0;
                _hourUtc.Value = (_hourUtc.Peek() + 1) % 24;
            }
            moving = true;
        }

        if (moving)
        {
            EnsureAnimationLoop();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        _engine.Paint(ctx, Land ?? RevenueGlobeLand.Default, EffectiveMotionLevel, _playing.Peek());
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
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
