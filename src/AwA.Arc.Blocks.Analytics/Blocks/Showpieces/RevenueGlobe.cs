using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>One origin city streaming payments toward headquarters in <see cref="RevenueGlobe"/>.</summary>
public sealed record RevenueCityFlow(string City, string Region, double LatDeg, double LonDeg, double DayUsd, double SharePct);

/// <summary>
/// Live global revenue globe (1:1 port of official <c>uiarc.dev/components/blocks/revenue-globe</c>):
/// <para>
/// Renders an embedded Natural Earth 1:110m Fibonacci-dotted 3D globe on a retained <see cref="DrawingSurface"/>
/// with lifted great-circle payment arcs streaming into San Francisco HQ, geodesic launch &amp; arrival rings,
/// drag-to-orbit with inertia &amp; latitude rubber-banding, smooth camera fly-to, scrubbable 24-hour UTC replay
/// timeline, live regional breakdown, and top origin cities with zero per-frame DOM rebuilds and zero idle timers.
/// </para>
/// </summary>
public sealed partial class RevenueGlobe : Component
{
    private static readonly string[] RegionFilters = ["All", "Americas", "EMEA", "APAC"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _region = new("All");
    private readonly State<int> _hour = new(15);
    private readonly State<bool> _playing = new(false);
    private readonly State<string?> _selectedCity = new((string?)null);
    private readonly State<string> _announcement = new("");

    private readonly RevenueGlobeEngine _engine = new();
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private int _paintVersion;
    private double _replayClockAccumulator;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal RevenueGlobeEngine Engine => _engine;

    public string Title { get; set; } = "Global live revenue globe";
    public string Subtitle { get; set; } = "Live payment arcs streaming from customer cities to San Francisco HQ across 24 UTC hours.";
    public IReadOnlyList<RevenueCityFlow> Cities { get; set; } = DefaultCities;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<RevenueGlobe>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveRegion => _region.Peek();
    public string? ActiveCity => _selectedCity.Peek();
    public int ActiveHour => _hour.Peek();
    public bool IsPlaying => _playing.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Selects a city (or toggles off when already selected), flies the globe camera to it, and launches a payment arc.</summary>
    public void SelectCity(string? cityName)
    {
        string? next = string.Equals(_selectedCity.Peek(), cityName, StringComparison.Ordinal) ? null : cityName;
        _selectedCity.Value = next;
        _engine.SelectedCity = next;

        if (!string.IsNullOrEmpty(next))
        {
            _engine.FlyToCity(next, instant: EffectiveMotionLevel != ArcMotionLevel.Full);
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                _engine.LaunchPulseForCity(next);
            }
            _announcement.Value = "Focused payment origin " + next + ".";
        }
        else
        {
            _announcement.Value = "Cleared city selection.";
        }

        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Filters the globe to a region (<c>"All"</c>, <c>"Americas"</c>, <c>"EMEA"</c>, <c>"APAC"</c>) and flies camera to its centroid.</summary>
    public void SelectRegion(string region)
    {
        if (string.IsNullOrWhiteSpace(region)) region = "All";
        _region.Value = region;
        _selectedCity.Value = null;
        _engine.SelectedCity = null;
        SyncEngineData();
        _engine.FlyToActiveCentroid(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
        _announcement.Value = "Filtered revenue globe to " + region + ".";
        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Toggles 24-hour UTC payment stream replay.</summary>
    public void TogglePlayback()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full) return;
        bool next = !_playing.Peek();
        _playing.Value = next;
        _announcement.Value = next ? "Replaying 24-hour global payment stream." : "Paused payment stream replay.";
        if (next) EnsureAnimationLoop();
        else EnsureAnimationLoopIfNeeded();
    }

    /// <summary>Jumps the UTC clock to a specific hour (<c>0..24</c>).</summary>
    public void SetHour(int hour)
    {
        int clamped = Math.Clamp(hour, 0, 24);
        _playing.Value = false;
        _hour.Value = clamped;
        _announcement.Value = string.Format(CultureInfo.InvariantCulture, "Scrubbed timeline to {0:00}:00 UTC.", clamped);
        InvalidateSurface();
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var allCities = Cities ?? Array.Empty<RevenueCityFlow>();
        string region = _region.Value;
        int hour = Math.Clamp(_hour.Value, 0, 24);
        bool playing = _playing.Value;
        string? selCity = _selectedCity.Value;
        double progress = hour / 24.0;

        var visible = region == "All"
            ? allCities
            : allCities.Where(c => string.Equals(c.Region, region, StringComparison.Ordinal)).ToArray();

        _engine.SelectedCity = selCity;
        _engine.SetData(visible, progress);

        double totalRev = visible.Sum(c => c.DayUsd * progress);
        double allRegionsTotal = Math.Max(1.0, allCities.Sum(c => c.DayUsd * progress));
        double runRate = hour > 0 ? totalRev / hour : 0.0;
        int txCount = (int)Math.Round(totalRev / 118.0);
        double maxCity = visible.Count > 0 ? visible.Max(c => c.DayUsd * progress) : 1.0;

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            EnsureAnimationLoopIfNeeded();
            return StopAnimationLoop;
        }, playing);

        var statusBadge = new Div
        {
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-muted px-2.5 py-1 text-[11px] font-medium text-foreground tabular-nums",
            Children =
            [
                new Div { Class = BlockParts.Cn("size-2 rounded-pill", playing ? "bg-success" : "bg-accent") },
                new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1:00}:00 UTC", playing ? "REPLAY" : "LIVE", hour)),
            ],
        };

        var regionPills = new NodeList(RegionFilters.Length);
        for (int i = 0; i < RegionFilters.Length; i++)
        {
            string reg = RegionFilters[i];
            regionPills.Add(BlockParts.PillButton(reg, string.Equals(region, reg, StringComparison.Ordinal), () => SelectRegion(reg)));
        }

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 348f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 348px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-revenue-globe-surface";

        var globeCanvasStage = new Div
        {
            Class = "relative w-full overflow-hidden cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children =
            [
                surface,
                new Div
                {
                    Class = "pointer-events-none absolute left-3 top-3 inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface/90 px-2.5 py-1 text-[11px] text-secondary",
                    Children = [new UIText("Drag to orbit · Click any city to fly in")],
                },
            ],
        };
        globeCanvasStage.Attributes["data-slot"] = "arc-revenue-globe-stage";

        // Integrated Day Timeline Scrubber Bar
        var timelineBar = new Div
        {
            Class = "flex flex-col gap-2 border-t border-border-subtle bg-surface px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton(playing ? "Pause" : "Replay day", playing, TogglePlayback, icon: playing ? ArcIcons.Pause : ArcIcons.Play),
                        new Div
                        {
                            Class = "flex-1 min-w-[140px]",
                            Children =
                            [
                                new Slider
                                {
                                    Min = 1,
                                    Max = 24,
                                    Step = 1,
                                    Value = hour,
                                    ValueChanged = v => SetHour((int)Math.Round(v)),
                                },
                            ],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Outline,
                            Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0:00}:00 UTC", hour))],
                        },
                        BlockParts.PillButton("Now", hour == 15 && !playing, () => SetHour(15)),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between text-[10px] text-muted tabular-nums px-1",
                    Children =
                    [
                        new UIText("00:00"),
                        new UIText("06:00"),
                        new UIText("12:00"),
                        new UIText("18:00"),
                        new UIText("24:00 UTC"),
                    ],
                },
            ],
        };

        // Regional breakdown card (Americas / EMEA / APAC clickable rows)
        string[] regions = ["Americas", "EMEA", "APAC"];
        var regionRows = new NodeList(regions.Length);
        for (int i = 0; i < regions.Length; i++)
        {
            string regName = regions[i];
            double regRev = allCities
                .Where(c => string.Equals(c.Region, regName, StringComparison.Ordinal))
                .Sum(c => c.DayUsd * progress);
            double share = regRev / allRegionsTotal;
            bool isActiveReg = string.Equals(region, regName, StringComparison.Ordinal);
            Color dotCol = BlockParts.SeriesColor(i);

            var rowBtn = new UIButton
            {
                Key = "reg-" + regName,
                Class = BlockParts.Cn(
                    "w-full min-w-0 flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isActiveReg ? "border-accent bg-accent-subtle/40" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectRegion(isActiveReg ? "All" : regName),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dotCol) + ";" },
                                    new UIText(regName) { Class = "text-xs font-semibold text-foreground truncate" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2 shrink-0 tabular-nums",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0}%", share * 100.0)) { Class = "text-[11px] text-muted" },
                                    new UIText(BlockParts.FormatCurrency(regRev)) { Class = "text-xs font-semibold text-foreground" },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(share, isActiveReg ? "bg-accent" : "bg-foreground/75", "h-1"),
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["aria-pressed"] = isActiveReg ? "true" : "false";
            regionRows.Add(rowBtn);
        }

        // Top origin cities list
        var ranked = visible.OrderByDescending(c => c.DayUsd).Take(5).ToArray();
        var cityRows = new NodeList(ranked.Length);
        for (int i = 0; i < ranked.Length; i++)
        {
            var c = ranked[i];
            string cityName = c.City;
            double cityRev = c.DayUsd * progress;
            double frac = maxCity > 0 ? cityRev / maxCity : 0;
            bool isSelected = string.Equals(selCity, cityName, StringComparison.Ordinal);

            var btn = new UIButton
            {
                Key = cityName,
                Class = BlockParts.Cn(
                    "w-full min-w-0 flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isSelected ? "border-accent bg-accent-subtle/40" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectCity(cityName),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full min-w-0 text-xs",
                        Children =
                        [
                            new UIText(cityName + " · " + c.Region) { Class = "font-medium text-foreground truncate" },
                            new UIText(BlockParts.FormatCurrency(cityRev)) { Class = "font-semibold text-foreground tabular-nums shrink-0" },
                        ],
                    },
                    BlockParts.ProgressBar(frac, isSelected ? "bg-accent" : (i == 0 ? "bg-foreground" : "bg-accent/70"), "h-1"),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            cityRows.Add(btn);
        }

        var sidePanel = new Div
        {
            Class = "flex flex-col gap-3 w-full lg:w-[304px] shrink-0 min-w-0",
            Children =
            [
                BlockParts.KpiTile(
                    string.Format(CultureInfo.InvariantCulture, "Revenue today (00:00–{0:00}:00)", hour),
                    BlockParts.FormatCurrency(totalRev),
                    string.Format(CultureInfo.InvariantCulture, "{0}/hr · {1:N0} payments", BlockParts.FormatCurrency(runRate), txCount),
                    true),
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Regions") { Class = "text-xs font-semibold text-foreground" },
                                new UIText(region == "All" ? "Click to filter" : region) { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = regionRows },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Top origin cities") { Class = "text-xs font-semibold text-foreground" },
                                new UIText("Click to fly in") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = cityRows },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-revenue-globe",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, statusBadge, ArcIcons.Globe),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = regionPills },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row lg:items-start gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex w-full lg:flex-1 flex-col overflow-hidden rounded-panel border border-border bg-surface-raised min-w-0",
                                    Children = [globeCanvasStage, timelineBar],
                                },
                                sidePanel,
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- Retained Surface Interaction & 60Hz Loop (0 DOM rebuilds while animating!) ----

    private void SyncEngineData()
    {
        var allCities = Cities ?? Array.Empty<RevenueCityFlow>();
        string region = _region.Peek();
        double progress = Math.Clamp(_hour.Peek(), 0, 24) / 24.0;
        var visible = region == "All"
            ? allCities
            : allCities.Where(c => string.Equals(c.Region, region, StringComparison.Ordinal)).ToArray();
        _engine.SetData(visible, progress);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _engine.PointerDown(ToLocal(e));
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        bool changed = _engine.PointerMove(ToLocal(e));
        if (changed) InvalidateSurface();
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        string? hit = _engine.PointerUp(ToLocal(e));
        if (hit is not null)
        {
            SelectCity(hit);
        }
        else
        {
            EnsureAnimationLoopIfNeeded();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        _engine.Paint(ctx, RevenueGlobeLand.Default, EffectiveMotionLevel, _playing.Peek());
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsureAnimationLoopIfNeeded()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            StopAnimationLoop();
            return;
        }
        if (_playing.Peek() || _engine.NeedsAnimation(playing: false))
        {
            EnsureAnimationLoop();
        }
        else
        {
            StopAnimationLoop();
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
        bool keepAlive = _engine.Step(dt, playing, EffectiveMotionLevel);

        if (playing)
        {
            _replayClockAccumulator += dt;
            if (_replayClockAccumulator >= 0.72)
            {
                _replayClockAccumulator = 0;
                int nextHour = _hour.Peek() >= 24 ? 1 : _hour.Peek() + 1;
                _hour.Value = nextHour;
            }
        }
        else
        {
            _replayClockAccumulator = 0;
        }

        InvalidateSurface();
        if (keepAlive || playing)
        {
            EnsureAnimationLoop();
        }
    }

    private static readonly RevenueCityFlow[] DefaultCities =
    [
        new("London", "EMEA", 51.51, -0.13, 131_872, 16.2),
        new("New York", "Americas", 40.71, -74.01, 115_994, 14.3),
        new("Tokyo", "APAC", 35.68, 139.69, 110_355, 13.6),
        new("Singapore", "APAC", 1.35, 103.82, 100_498, 12.4),
        new("Berlin", "EMEA", 52.52, 13.40, 95_930, 11.8),
        new("Toronto", "Americas", 43.65, -79.38, 79_420, 9.8),
        new("Paris", "EMEA", 48.86, 2.35, 72_180, 8.9),
        new("Sydney", "APAC", -33.87, 151.21, 68_440, 8.4),
        new("São Paulo", "Americas", -23.55, -46.63, 54_820, 6.7),
        new("Austin", "Americas", 30.27, -97.74, 49_210, 6.1),
        new("Stockholm", "EMEA", 59.33, 18.07, 44_680, 5.5),
        new("Seoul", "APAC", 37.57, 126.98, 52_340, 6.4),
    ];
}
