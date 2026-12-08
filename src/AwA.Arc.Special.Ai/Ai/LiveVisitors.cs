using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Realtime feed connection state for <see cref="LiveVisitors"/>.</summary>
public enum LiveVisitorsConnection
{
    Connected = 0,
    Reconnecting = 1,
    Offline = 2,
}

/// <summary>Category of a realtime visitor arrival or conversion ping.</summary>
public enum LiveVisitorsPingKind
{
    Visit = 0,
    Signup = 1,
    Upgrade = 2,
}

/// <summary>Active page row with live visitor count.</summary>
public sealed record LiveVisitorsPage(string Path, int Visitors);

/// <summary>Geographic ping plotted on the dotted world map.</summary>
public sealed record LiveVisitorsPing(
    string Id,
    string City,
    double Lat,
    double Lon,
    LiveVisitorsPingKind Kind,
    float Age = 0f);

/// <summary>Recent conversion event row in the ticker.</summary>
public sealed record LiveVisitorsEvent(
    string Id,
    string Label,
    string Country,
    string Ago,
    LiveVisitorsPingKind Kind);

/// <summary>
/// Realtime visitors analytics card with pulsing live status, dotted Natural Earth world map with
/// rippling arrival pings, top pages bar chart, and live conversion ticker.
/// </summary>
public sealed partial class LiveVisitors : Component
{
    private static readonly string[] s_landRows =
    [
        ".....................#####.#############........##...................##...................",
        "..............#####.#####......#########..................##.....##########.#...#.........",
        "....######.########.########...########..........#####....#.##############################",
        "##.######################.###...####...##.......##########################################",
        "....##################...###....###...........###########################################.",
        ".....##...############...#####.................##..##############################...##....",
        "............###################............##.###################################...#.....",
        ".............##################.............#####################################.........",
        "..............################..............####################################..........",
        "..............#############................###.#####.#.##.####################..#.........",
        "..............############.................##.....#.#######################.#..##.........",
        "...............###########.................#####......#####################..###..........",
        "................#########.................##################################..............",
        ".................####...#................##################################...............",
        "..................###....#...............###################..############................",
        "...................####..................##################....###..####..................",
        "......................##.................#################.....##....###...#..............",
        "........................#.####...........#################......#......#..................",
        ".........................#######..........###############.............#...#...............",
        ".........................########..............##########............##.###...............",
        ".........................##########............########...............#.####..##..........",
        ".........................###########............#######................#.......###........",
        ".........................###########............#######...................................",
        "..........................##########............#######..#..................###.#.........",
        "...........................########.............#######.##.................#######........",
        "...........................########.............######..#.................#########.......",
        "...........................######................#####...................##########.......",
        "...........................######................####.....................##########......",
        "...........................#####.................###......................##...####.......",
        "..........................#####.................................................##......#.",
        "..........................###....................................................#......#.",
        "..........................###..........................................................#..",
        "..........................##..............................................................",
        "...........................#..............................................................",
    ];

    private static readonly (string City, string Country, double Lat, double Lon)[] s_cities =
    [
        ("San Francisco", "US", 37.77, -122.41),
        ("New York", "US", 40.71, -74.00),
        ("London", "UK", 51.50, -0.12),
        ("Berlin", "DE", 52.52, 13.40),
        ("Tokyo", "JP", 35.68, 139.69),
        ("Singapore", "SG", 1.35, 103.82),
        ("Sydney", "AU", -33.86, 151.20),
        ("Sao Paulo", "BR", -23.55, -46.63),
        ("Toronto", "CA", 43.65, -79.38),
    ];

    private readonly State<int> _simCount = new(148);
    private readonly State<bool> _paused = new(false);
    private readonly State<int> _tick = new(0);
    private readonly List<LiveVisitorsPage> _simPages =
    [
        new("/docs/components", 54),
        new("/pricing", 39),
        new("/playground", 31),
        new("/changelog", 24),
    ];
    private readonly List<LiveVisitorsPing> _simPings = new();
    private readonly List<LiveVisitorsEvent> _simEvents =
    [
        new("ev-1", "Pro upgrade", "UK", "4s ago", LiveVisitorsPingKind.Upgrade),
        new("ev-2", "New signup", "JP", "19s ago", LiveVisitorsPingKind.Signup),
        new("ev-3", "New signup", "US", "42s ago", LiveVisitorsPingKind.Signup),
    ];

    private IDisposable? _timer;
    private int _step;
    private bool _syncedPause;

    /// <summary>Explicit live visitor count; leave null to run built-in simulation.</summary>
    public int? Count { get; set; }

    /// <summary>Explicit top active pages.</summary>
    public IReadOnlyList<LiveVisitorsPage>? Pages { get; set; }

    /// <summary>Explicit map visitor pings.</summary>
    public IReadOnlyList<LiveVisitorsPing>? Visitors { get; set; }

    /// <summary>Explicit conversion ticker events.</summary>
    public IReadOnlyList<LiveVisitorsEvent>? Events { get; set; }

    /// <summary>Feed connection health badge.</summary>
    public LiveVisitorsConnection Connection { get; set; } = LiveVisitorsConnection.Connected;

    /// <summary>Initial paused state.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Shows the Pause/Resume toggle button.</summary>
    public bool IsPauseVisible { get; set; } = true;

    /// <summary>Automatically animates pings when mounted.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Invoked when the user toggles pause.</summary>
    public Action<bool>? OnPausedChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (_simPings.Count == 0)
        {
            for (int i = 0; i < 4; i++)
            {
                var c = s_cities[i * 2];
                _simPings.Add(new LiveVisitorsPing(
                    ArcSpecialAiParts.NextId("ping"),
                    c.City,
                    c.Lat,
                    c.Lon,
                    i == 0 ? LiveVisitorsPingKind.Upgrade : LiveVisitorsPingKind.Visit,
                    i * 0.22f));
            }
        }
        if (AutoPlay) EnsureLoop();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(80), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            if (!_paused.Peek() && Connection == LiveVisitorsConnection.Connected)
            {
                _step++;
                for (int i = _simPings.Count - 1; i >= 0; i--)
                {
                    float nextAge = _simPings[i].Age + 0.032f;
                    if (nextAge >= 1f) _simPings.RemoveAt(i);
                    else _simPings[i] = _simPings[i] with { Age = nextAge };
                }

                if (_step % 10 == 0)
                {
                    var city = s_cities[(_step / 10) % s_cities.Length];
                    var kind = (_step % 40 == 0)
                        ? LiveVisitorsPingKind.Upgrade
                        : (_step % 20 == 0 ? LiveVisitorsPingKind.Signup : LiveVisitorsPingKind.Visit);
                    _simPings.Add(new LiveVisitorsPing(ArcSpecialAiParts.NextId("ping"), city.City, city.Lat, city.Lon, kind, 0f));

                    int delta = (_step % 30 == 0) ? -2 : 3;
                    _simCount.Value = Math.Max(42, _simCount.Peek() + delta);

                    int pageIdx = (_step / 10) % _simPages.Count;
                    var pg = _simPages[pageIdx];
                    _simPages[pageIdx] = pg with { Visitors = Math.Max(6, pg.Visitors + ((_step % 20 == 0) ? 2 : -1)) };

                    if (kind != LiveVisitorsPingKind.Visit)
                    {
                        _simEvents.Insert(0, new LiveVisitorsEvent(
                            ArcSpecialAiParts.NextId("ev"),
                            kind == LiveVisitorsPingKind.Upgrade ? "Pro upgrade" : "New signup",
                            city.Country,
                            "just now",
                            kind));
                        if (_simEvents.Count > 3) _simEvents.RemoveAt(_simEvents.Count - 1);
                    }
                }

                _tick.Value = _tick.Peek() + 1;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        if (!_syncedPause)
        {
            _syncedPause = true;
            _paused.Value = IsPaused;
        }

        var tokens = ArcThemeManager.Tokens;
        _ = _tick.Value;
        bool paused = _paused.Value;
        int count = Count ?? _simCount.Value;
        IReadOnlyList<LiveVisitorsPage> pages = Pages ?? _simPages;
        IReadOnlyList<LiveVisitorsPing> pings = Visitors ?? _simPings;
        IReadOnlyList<LiveVisitorsEvent> events = Events ?? _simEvents;

        LiveVisitorsPing[] pingSnap = new LiveVisitorsPing[pings.Count];
        for (int i = 0; i < pings.Count; i++) pingSnap[i] = pings[i];

        Color landColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.36f);
        Color accent = tokens.Accent;
        Color success = tokens.Success;

        var map = new PaintSurface((dc, rect) =>
        {
            int cols = s_landRows[0].Length;
            int rows = s_landRows.Length;
            float cellW = rect.Width / cols;
            float cellH = rect.Height / rows;
            float dotR = MathF.Max(1.1f, MathF.Min(cellW, cellH) * 0.3f);

            for (int r = 0; r < rows; r++)
            {
                string line = s_landRows[r];
                float cy = (r + 0.5f) * cellH;
                for (int c = 0; c < cols; c++)
                {
                    if (line[c] == '#')
                    {
                        ArcSpecialAiParts.DrawCircle(dc, (c + 0.5f) * cellW, cy, dotR, landColor);
                    }
                }
            }

            // Project lat/lon onto equirectangular 80N..-56S, -180..180
            for (int i = 0; i < pingSnap.Length; i++)
            {
                var p = pingSnap[i];
                float nx = (float)((p.Lon + 180.0) / 360.0);
                float ny = (float)((80.0 - p.Lat) / 136.0);
                float px = Math.Clamp(nx, 0.02f, 0.98f) * rect.Width;
                float py = Math.Clamp(ny, 0.04f, 0.96f) * rect.Height;
                float fade = 1f - Math.Clamp(p.Age, 0f, 1f);
                Color pingColor = p.Kind == LiveVisitorsPingKind.Visit ? accent : success;

                float ringR = 3f + p.Age * 13f;
                ArcSpecialAiParts.StrokeCircle(dc, px, py, ringR, ArcSpecialAiParts.WithAlpha(pingColor, fade * 0.65f), new Stroke(1.4f));
                ArcSpecialAiParts.DrawCircle(dc, px, py, 2.8f, ArcSpecialAiParts.WithAlpha(pingColor, 0.45f + 0.55f * fade));
            }
        })
        {
            Width = 460f,
            Height = 166f,
            Class = "w-full",
        };
        map.Attributes["data-slot"] = "arc-live-visitors-map";

        int maxPage = 1;
        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i].Visitors > maxPage) maxPage = pages[i].Visitors;
        }

        var pageNodes = new NodeList();
        for (int i = 0; i < pages.Count; i++)
        {
            var pg = pages[i];
            int pct = Math.Clamp((int)Math.Round(pg.Visitors * 100.0 / maxPage), 4, 100);
            pageNodes.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new UIText(pg.Path) { Class = "font-mono text-secondary" },
                            new UIText(pg.Visitors.ToString("N0", CultureInfo.InvariantCulture)) { Class = "font-medium text-foreground tabular-nums" },
                        ],
                    },
                    new Div
                    {
                        Class = "h-1.5 w-full overflow-hidden rounded-pill bg-surface-muted",
                        Children =
                        [
                            new Div
                            {
                                Class = "h-full rounded-pill bg-accent/80",
                                Style = FormattableString.Invariant($"width: {pct}%;"),
                            },
                        ],
                    },
                ],
            });
        }

        var eventNodes = new NodeList();
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            eventNodes.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            new Span { Class = ev.Kind == LiveVisitorsPingKind.Upgrade ? "size-1.5 rounded-pill bg-success" : "size-1.5 rounded-pill bg-accent" },
                            new UIText(ev.Label) { Class = "font-medium text-foreground" },
                            new Span
                            {
                                Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] text-muted",
                                Children = [new UIText(ev.Country)],
                            },
                        ],
                    },
                    new UIText(ev.Ago) { Class = "text-[11px] text-muted tabular-nums" },
                ],
            });
        }

        string connLabel = Connection switch
        {
            LiveVisitorsConnection.Reconnecting => "Reconnecting",
            LiveVisitorsConnection.Offline => "Offline",
            _ => paused ? "Paused" : "Live",
        };
        string connDot = Connection switch
        {
            LiveVisitorsConnection.Reconnecting => "bg-warning arc-ai-pulse",
            LiveVisitorsConnection.Offline => "bg-danger",
            _ => paused ? "bg-muted" : "bg-success arc-ai-pulse",
        };

        var pauseBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                bool next = !_paused.Peek();
                _paused.Value = next;
                OnPausedChanged?.Invoke(next);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3 shrink-0"),
                new UIText(paused ? "Resume" : "Pause"),
            ],
        };
        pauseBtn.Attributes["data-slot"] = "arc-live-visitors-pause";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-baseline gap-2.5",
                            Children =
                            [
                                new UIText(count.ToString("N0", CultureInfo.InvariantCulture)) { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums" },
                                new UIText("active visitors") { Class = "text-xs text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "inline-flex items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-1 text-[11px] font-medium text-secondary",
                                    Children =
                                    [
                                        new Span { Class = ArcSpecialAiParts.Cn("size-2 rounded-pill", connDot) },
                                        new UIText(connLabel),
                                    ],
                                },
                                IsPauseVisible ? pauseBtn : new Span(),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-background/60 p-2.5",
                    Children = [map],
                },
                new Div
                {
                    Class = "grid grid-cols-1 gap-4 sm:grid-cols-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                new UIText("Top pages") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                                new Div { Class = "flex flex-col gap-2", Children = pageNodes },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                new UIText("Recent conversions") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                                new Div { Class = "flex flex-col gap-2", Children = eventNodes },
                            ],
                        },
                    ],
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-live-visitors",
            "flex w-full max-w-2xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
