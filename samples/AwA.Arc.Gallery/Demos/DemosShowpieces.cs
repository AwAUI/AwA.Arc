using System;
using System.Collections.Generic;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static void RegisterShowpiecesPages(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. ActivityTerrain
        map["activity-terrain"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Activity terrain",
                    "A week of hourly visits, builds, and incidents in 3D pinhole perspective: drag to orbit with inertia, hover any hour for crosshair bands, X-ray outline, axis pills, and a 24-hour histogram card, click a bar to fly in, or press flat into a top-view heat map.",
                    _ => new ActivityTerrain
                    {
                        PlayIntro = true,
                    },
                    """
                    using AwA.Arc.Blocks;

                    new ActivityTerrain
                    {
                        PlayIntro = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Heat map",
                    "Start directly in Top view to compare the full 7×24 week as a flat, high-contrast heat map; switch back to Perspective at any time.",
                    _ => new ActivityTerrain
                    {
                        Title = "Weekly heat map",
                        Subtitle = "Top-down 7×24 view with flat bars and condensed day labels.",
                        InitialViewMode = "top",
                    },
                    """
                    new ActivityTerrain
                    {
                        InitialViewMode = "top",
                    };
                    """),
                new ComponentDemoSection(
                    "Incidents",
                    "Danger tone with HigherIsBetter = false so rising incident counts turn red in both the terrain scale and the week-over-week delta.",
                    _ => new ActivityTerrain
                    {
                        Title = "Incident spikes",
                        Subtitle = "Wednesday afternoon outage spike highlighted in Danger tone.",
                        InitialMetricId = "incidents",
                    },
                    """
                    new ActivityTerrain
                    {
                        InitialMetricId = "incidents",
                    };
                    """),
                new ComponentDemoSection(
                    "Live data",
                    "Swap the 7×24 dataset on the fly and watch all 168 bars morph in a diagonal wave across height and OKLab color.",
                    _ => new ActivityTerrainLiveDemo(),
                    """
                    terrain.Metrics = nextWeekMetrics;
                    terrain.RefreshData();
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Under 560px the toolbar stacks, the rest yaw shifts to 50°, and the summary blocks stack cleanly.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new ActivityTerrain { CompactLayout = true }],
                    },
                    """
                    new ActivityTerrain
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Metrics", "IReadOnlyList<ActivityTerrainMetric>", "DefaultMetrics (3)", "Visits, Builds, and Incidents (7×24 weekly metrics with OKLab tone & HigherIsBetter)."),
                new("Days", "IReadOnlyList<ActivityDaySeries>?", "null", "Optional single custom 7×24 dataset."),
                new("InitialViewMode", "string", "\"perspective\"", "Starting camera mode: \"perspective\" or \"top\"."),
                new("InitialMetricId", "string?", "first metric", "Initial metric key selected on mount."),
                new("PlayIntro", "bool", "false", "Plays the official 3D swoop-in & diagonal bar rise intro on mount."),
                new("SetViewMode(mode)", "method", "\"perspective\" | \"top\"", "Springs camera and bar heights between 3D terrain and top-down heat map."),
                new("SelectCell(day, hour, flyTo)", "method", "flyTo = true", "Lifts a bar and flies the pinhole camera target into it (zoom ≥ 1.5×)."),
                new("ResetView()", "method", "—", "Springs yaw, pitch, zoom, and target back to the rest pose."),
            ]);

        // 2. RevenueGlobe
        map["revenue-globe"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Revenue globe",
                    "Natural Earth 1:110m Fibonacci-dotted orthographic globe with 40 global cities streaming lifted 4-tier great-circle payment arcs into Denver HQ, geodesic launch & arrival rings, back-and-forth idle drift, region forecast cards, and top cities synced with globe rings.",
                    _ => new RevenueGlobe
                    {
                        AutoDrift = true,
                    },
                    """
                    using AwA.Arc.Blocks;

                    new RevenueGlobe
                    {
                        AutoDrift = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Playback & replay",
                    "24-hour UTC timeline replay running at 1500× speed with continuous payment arcs, arrival rings, and cumulative regional forecasts.",
                    _ => new RevenueGlobe
                    {
                        Title = "24-hour UTC replay",
                        Subtitle = "Replaying a full day of global orders from midnight to midnight UTC.",
                        AutoPlay = true,
                        InitialHour = 2.0,
                    },
                    """
                    new RevenueGlobe
                    {
                        AutoPlay = true,
                        InitialHour = 2.0,
                    };
                    """),
                new ComponentDemoSection(
                    "Selection & region focus",
                    "Selecting a region flies along a great circle to its revenue-weighted centroid, dims other regions, and labels the top three cities with haloed rings.",
                    _ => new RevenueGlobe
                    {
                        Title = "EMEA focus",
                        Subtitle = "Great-circle focus on EMEA cities with haloed top-3 city labels.",
                        InitialSelectedRegion = "EMEA",
                    },
                    """
                    new RevenueGlobe
                    {
                        InitialSelectedRegion = "EMEA",
                    };
                    """),
                new ComponentDemoSection(
                    "Live feed",
                    "Push live orders directly into the globe via AddPayment(city, amount) to launch arcs and increment today's totals.",
                    _ => new RevenueGlobeLiveFeedDemo(),
                    """
                    globe.AddPayment("Tokyo", 480);
                    """),
                new ComponentDemoSection(
                    "Reduced motion",
                    "Under Reduced motion, drift and flying arcs give way to calm static still arcs.",
                    _ => new RevenueGlobe
                    {
                        Title = "Reduced motion snapshot",
                        Subtitle = "Static full arcs with no drift or animated heads.",
                        MotionLevel = ArcMotionLevel.Reduced,
                    },
                    """
                    new RevenueGlobe
                    {
                        MotionLevel = ArcMotionLevel.Reduced,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Stacks the globe and regional breakdown vertically for narrow viewports.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new RevenueGlobe { CompactLayout = true }],
                    },
                    """
                    new RevenueGlobe
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Cities", "IReadOnlyList<RevenueCityFlow>", "DefaultCities (41)", "Global cities with coordinates, region, and daily volume."),
                new("AutoDrift", "bool", "false", "Enables idle ±43° back-and-forth yaw drift (4°/s) and ambient payment arcs."),
                new("AutoPlay", "bool", "false", "Starts 24-hour UTC replay automatically."),
                new("SelectCity(cityName)", "method", "string?", "Flies along a great circle to the city and launches a payment arc."),
                new("SelectRegion(region)", "method", "\"All\" | \"Americas\" | \"EMEA\" | \"APAC\"", "Flies to the region centroid and labels its top 3 cities."),
                new("AddPayment(city, amount)", "method", "string, double", "Launches a live payment arc and updates revenue totals."),
            ]);

        // 3. CustomerGalaxy
        map["customer-galaxy"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Customer galaxy",
                    "2,400 accounts (~$6M MRR) arranged in a tilted 2-armed spiral disc rotating at 0.028 rad/s (slowing on hover) that morphs on staggered wander + clockwise swirl springs into sunflower-packed Plan, Region, Health, and Industry clusters.",
                    _ => new CustomerGalaxy
                    {
                        AutoRotate = true,
                    },
                    """
                    using AwA.Arc.Blocks;

                    new CustomerGalaxy
                    {
                        AutoRotate = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Clusters",
                    "Grouped by Plan with non-overlapping sunflower discs and floating two-line cluster headers.",
                    _ => new CustomerGalaxy
                    {
                        Title = "Accounts by plan",
                        Subtitle = "Solo, Team, Business, and Corporate accounts packed by MRR.",
                        InitialGroupMode = "plan",
                        AutoRotate = true,
                    },
                    """
                    new CustomerGalaxy
                    {
                        InitialGroupMode = "plan",
                    };
                    """),
                new ComponentDemoSection(
                    "Focused cluster",
                    "Zoomed smoothly into a single cluster while siblings dim to 16% and totals update to match.",
                    _ => new CustomerGalaxy
                    {
                        Title = "Focused region · Meridian",
                        Subtitle = "Click Show all or another region row to switch focus.",
                        InitialGroupMode = "region",
                        InitialFocusCluster = "Meridian",
                    },
                    """
                    new CustomerGalaxy
                    {
                        InitialGroupMode = "region",
                        InitialFocusCluster = "Meridian",
                    };
                    """),
                new ComponentDemoSection(
                    "Side panel",
                    "Places the totals, breakdown, and largest accounts beside the galaxy stage.",
                    _ => new CustomerGalaxy
                    {
                        Title = "Executive portfolio view",
                        Subtitle = "Side-by-side stage and live account breakdown.",
                        SidePanel = true,
                        AutoRotate = true,
                    },
                    """
                    new CustomerGalaxy
                    {
                        SidePanel = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Your data · Strategic accounts",
                    "Pass any custom GalaxyCustomer collection while keeping spiral packing, swirl morphing, and pan/zoom.",
                    _ => new CustomerGalaxy
                    {
                        Title = "Strategic renewals",
                        Subtitle = "Focused executive book of top enterprise accounts.",
                        Customers =
                        [
                            new("s1", "Orbital Health", "Corporate", "Growing", 480_000, 620, 0, 0, "Aurora", "Biotech", "Ada Abernathy", "Second team onboarded"),
                            new("s2", "Aether Bank", "Corporate", "Steady", 410_000, 540, 0, 0, "Meridian", "Banking", "Bruno Castellan", "Quarterly review done"),
                            new("s3", "Kinetix Freight", "Corporate", "Cooling", 320_000, 410, 0, 0, "Harbor", "Shipping", "Celia Dunmore", "Fewer active seats"),
                            new("s4", "Boreal Energy", "Corporate", "At risk", 295_000, 360, 0, 0, "Highlands", "Analytics", "Dario Eastbrook", "Renewal in 12 days"),
                            new("s5", "Halcyon Bio", "Business", "Growing", 185_000, 220, 0, 0, "Aurora", "Biotech", "Elin Fairholm", "Upgrade call booked"),
                            new("s6", "Summit Retail", "Business", "Cooling", 140_000, 175, 0, 0, "Meridian", "Commerce", "Farah Greaves", "Champion changed roles"),
                            new("s7", "Prism Media", "Team", "Steady", 92_000, 110, 0, 0, "Harbor", "Gaming", "Gideon Hollins", "Renewal on track"),
                            new("s8", "Alder Systems", "Team", "At risk", 74_000, 88, 0, 0, "Aurora", "Analytics", "Hana Ingram", "Open escalation"),
                        ],
                    },
                    """
                    new CustomerGalaxy
                    {
                        Title = "Strategic renewals",
                        Customers = strategicAccounts,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Responsive single-column stacking below 620px.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new CustomerGalaxy { CompactLayout = true }],
                    },
                    """
                    new CustomerGalaxy
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Customers", "IReadOnlyList<GalaxyCustomer>", "DefaultCustomers (2,400)", "Seeded 2,400-account dataset (~$6M MRR)."),
                new("InitialGroupMode", "string", "\"all\"", "\"all\", \"plan\", \"region\", \"health\", or \"industry\"."),
                new("AutoRotate", "bool", "false", "Enables gentle 0.028 rad/s rotation that pauses smoothly when hovering."),
                new("SidePanel", "bool", "false", "Places totals and breakdown in a side column beside the stage."),
                new("SetGroupMode(mode)", "method", "string", "Triggers staggered wander + clockwise swirl spring morph into clusters."),
                new("FlyToCluster(name)", "method", "string", "Flies camera to a cluster and dims siblings."),
            ]);

        // 4. SemanticZoom
        map["semantic-zoom"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Semantic zoom",
                    "Harbor Line Transit (5 teams, 22 projects, ~150 tasks): continuous 1×–53× zoom with van Wijk flights, multi-scale dot grid, 9 smoothed LOD layers, clickable task checklists at deep zoom, guided tour, breadcrumbs, and live minimap.",
                    _ => new SemanticZoom(),
                    """
                    using AwA.Arc.Blocks;

                    new SemanticZoom();
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Guided tour",
                    "Runs the 7-stop automated van Wijk camera tour from Operations down to individual task checklists and back out; any pan or click hands control back immediately.",
                    _ => new SemanticZoom
                    {
                        Title = "Harbor Line Transit · Guided tour",
                        Subtitle = "Automated 7-stop van Wijk flight across teams, projects, and tasks.",
                        AutoStartTour = true,
                    },
                    """
                    new SemanticZoom
                    {
                        AutoStartTour = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Side panel",
                    "Syncs a side inspector listing the current scope's children or interactive task checklist.",
                    _ => new SemanticZoom
                    {
                        Title = "Harbor Line Transit · Inspector",
                        Subtitle = "Click any team, project, or task on canvas or in the side panel.",
                        SidePanel = true,
                    },
                    """
                    new SemanticZoom
                    {
                        SidePanel = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Your data · Release launch map",
                    "Pass any SemanticTeam hierarchy to map release trains, engineering portfolios, or architecture trees.",
                    _ => new SemanticZoom
                    {
                        Title = "v3.0 Launch readiness map",
                        Subtitle = "Zoom from release tracks down to launch blockers and checklists.",
                        Teams =
                        [
                            new("web", "Web & Docs", "Marketing site, interactive docs, and changelog.", 8, 82, 0,
                            [
                                new("p-site", "Launch Microsite", "Clara V.", 90,
                                [
                                    new("lt1", "Interactive hero canvas", "Clara V.", "Done", 5),
                                    new("lt2", "Pricing FAQ audit", "Theo M.", "In Review", 3),
                                    new("lt5", "Changelog video cut", "Nina P.", "In Progress", 3),
                                ], "Public launch microsite and interactive showcase."),
                            ], "Clara V."),
                            new("infra", "Cloud Infra", "Edge routing, multi-region failover, and telemetry.", 10, 68, 2,
                            [
                                new("p-edge", "Global Edge Cutover", "Kenji S.", 74,
                                [
                                    new("lt3", "EU-West read replicas", "Kenji S.", "Done", 8),
                                    new("lt4", "Load-test 120k rps", "Sonia R.", "In Progress", 8),
                                    new("lt6", "Failover runbook drill", "Devon L.", "Blocked", 5),
                                ], "Zero-downtime global edge network cutover."),
                            ], "Kenji S."),
                        ],
                    },
                    """
                    new SemanticZoom
                    {
                        Title = "v3.0 Launch readiness map",
                        Teams = launchTeams,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Compact framing for smaller screens with responsive stage height.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new SemanticZoom { CompactLayout = true }],
                    },
                    """
                    new SemanticZoom
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Teams", "IReadOnlyList<SemanticTeam>", "DefaultTeams (5)", "Harbor Line Transit: 5 teams, 22 projects, ~150 tasks."),
                new("AutoStartTour", "bool", "false", "Starts the 7-stop guided van Wijk tour automatically."),
                new("SidePanel", "bool", "false", "Displays a synced scope & checklist inspector beside the map."),
                new("FlyToTeam(teamId)", "method", "string", "Flies along a van Wijk curve into a team territory."),
                new("FlyToProject(teamId, projectId)", "method", "string, string", "Flies into a project card so task tiles and titles crossfade in."),
                new("ToggleTour()", "method", "—", "Starts or stops the guided camera tour."),
                new("FitAll()", "method", "—", "Flies back to the full organization overview."),
            ]);

        // 5. LayoutMorph
        map["layout-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Layout morph",
                    "The Harbor Lane spring edit (24 cards: 14 desk pieces and 10 designers) gliding on staggered 3D perspective springs with flight lift & banking tilt across Grid, Masonry, List, Stack, Carousel, and 3D Helix—complete with drag-to-spin physics and open-to-detail sheet morphing.",
                    _ => new LayoutMorph(),
                    """
                    using AwA.Arc.Blocks;

                    new LayoutMorph();
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Catalogue · Carousel",
                    "The 14 desk pieces starting in the 3D cylindrical Carousel view—drag or scroll to spin and snap with velocity.",
                    _ => new LayoutMorph
                    {
                        Title = "Spring desk catalogue",
                        Subtitle = "14 pieces on a 3D ring. Drag to spin or click a piece to open its detail sheet.",
                        Items = LayoutMorph.CreatePieces(),
                        InitialMode = "carousel",
                    },
                    """
                    new LayoutMorph
                    {
                        Items = pieces,
                        InitialMode = "carousel",
                    };
                    """),
                new ComponentDemoSection(
                    "Team · Stack fan",
                    "The 10 designers fanned in a curved Stack deck—hover any card to pull it up and forward along its rotated axes.",
                    _ => new LayoutMorph
                    {
                        Title = "Meet the designers",
                        Subtitle = "Hover a card in the fan to lift it, or click to inspect their bio.",
                        Items = LayoutMorph.CreateDesigners(),
                        InitialMode = "stack",
                    },
                    """
                    new LayoutMorph
                    {
                        Items = designers,
                        InitialMode = "stack",
                    };
                    """),
                new ComponentDemoSection(
                    "Helix & flat framing",
                    "Unframed (Framed = false) starting in the 3D vertical Helix spiral (10 cards per turn, −0.24 rad camera tilt).",
                    _ => new LayoutMorph
                    {
                        Title = "3D Helix · Unframed",
                        Subtitle = "Drag horizontally or vertically to spin along the 3D spiral.",
                        InitialMode = "helix",
                        Framed = false,
                    },
                    """
                    new LayoutMorph
                    {
                        InitialMode = "helix",
                        Framed = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Adapts card counts, padding, and stacked detail sheet geometry below 720px / 520px.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new LayoutMorph { CompactLayout = true }],
                    },
                    """
                    new LayoutMorph
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<MorphCardItem>", "DefaultItems (24)", "Harbor Lane spring edit (14 desk pieces + 10 designers)."),
                new("InitialMode", "string", "\"grid\"", "\"grid\", \"masonry\", \"list\", \"stack\", \"carousel\", or \"helix\"."),
                new("Framed", "bool", "true", "Renders with or without the outer card border frame."),
                new("SetMode(mode)", "method", "string", "Triggers distance-staggered 3D spring flight with arc lift & bank tilt."),
                new("SelectCardById(id, openDetail)", "method", "string, bool", "Focuses a card and optionally morphs it open into its detail sheet."),
            ]);

        // 6. ExplodedView
        map["exploded-view"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Exploded view",
                    "Stride Ledger 5-layer mobile screen (Base, Grid, Data, Controls, Overlay) projected through 3D perspective (2400px, rotateX 60°, rotateZ −40°, 136px layer gap) on an overdamped ScrollFollow spring (k=330, c=60) with animated bottom-up callouts and 7 story stops.",
                    _ => new ExplodedView(),
                    """
                    using AwA.Arc.Blocks;

                    new ExplodedView();
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Slider progress",
                    "Scrub continuous 0–100% progress with quick stop presets to see tilt lead separation on open and separation lead tilt on close.",
                    _ => new ExplodedView
                    {
                        Title = "Continuous progress control",
                        Subtitle = "Scrub or jump across 0–100% to inspect how tilt, spread, and callout leaders choreograph.",
                        ShowSlider = true,
                        InitialStop = 0,
                    },
                    """
                    new ExplodedView
                    {
                        ShowSlider = true,
                        InitialStop = 0,
                    };
                    """),
                new ComponentDemoSection(
                    "Custom layers · Architecture stack",
                    "Supply your own ExplodedLayer strata to explain software runtimes, token systems, or hardware stacks.",
                    _ => new ExplodedView
                    {
                        Title = "Runtime architecture stack",
                        Subtitle = "Inspect how AwA.Arc composes storage, transport, state, springs, and UI surfaces.",
                        Layers =
                        [
                            new("storage", "Storage & Cache", "Indexed local store", "WAL-backed snapshots, offline sync queue, and deterministic replay logs.", 0),
                            new("edge", "API Edge", "Low-latency gateway", "Typed gRPC / JSON-RPC transport with AOT source-generated serializers.", 1),
                            new("graph", "Data Graph", "Typed projections", "Incremental reactive selectors with zero runtime reflection overhead.", 2),
                            new("motion", "State & Motion", "Signals & springs", "Fine-grained state signals paired with 60–120Hz spring visual overrides.", 3),
                            new("chrome", "UI Chrome", "Design tokens & shells", "OKLCH semantic surfaces, responsive frames, and GPU display lists.", 4),
                        ],
                    },
                    """
                    new ExplodedView
                    {
                        Title = "Runtime architecture stack",
                        Layers = architectureLayers,
                    };
                    """),
                new ComponentDemoSection(
                    "Reduced motion",
                    "Discretizes the pose: flat at the two end stops and fully separated at every layer stop with no intermediate motion.",
                    _ => new ExplodedView
                    {
                        Title = "Reduced motion stops",
                        Subtitle = "Instant discrete transitions between assembled and exploded stops.",
                        MotionLevel = ArcMotionLevel.Reduced,
                    },
                    """
                    new ExplodedView
                    {
                        MotionLevel = ArcMotionLevel.Reduced,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow container",
                    "Tall composition (rotateX 62°, rotateZ −20°, 150px gap) with stacked story stops below the stage.",
                    _ => new Div
                    {
                        Class = "max-w-[440px] mx-auto w-full",
                        Children = [new ExplodedView { CompactLayout = true }],
                    },
                    """
                    new ExplodedView
                    {
                        CompactLayout = true,
                    };
                    """),
            ],
            [
                new("Layers", "IReadOnlyList<ExplodedLayer>", "DefaultLayers (5)", "Stride Ledger: Base, Grid, Data, Controls, Overlay."),
                new("InitialStop", "int", "3", "Starting story stop (0 Assembled, 1..5 layer focus, 6 Reassembled)."),
                new("ShowSlider", "bool", "false", "Shows continuous 0–100% progress bar and quick percentage presets."),
                new("SetStop(stop)", "method", "0..6", "Springs progress smoothly to the selected story stop."),
                new("SetExplodePercent(percent)", "method", "0..100", "Springs continuous 0..100% explosion progress on ScrollFollow."),
                new("SelectLayer(id)", "method", "string", "Focuses a layer and expands if currently collapsed."),
            ]);
    }

    private sealed partial class ActivityTerrainLiveDemo : Component
    {
        private readonly State<uint> _seed = new(20260302);
        private ActivityTerrain? _terrain;

        protected override Node Build()
        {
            uint seed = _seed.Value;
            var metrics = ActivityTerrain.CreateSeededMetrics(seed);
            var nextBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border bg-surface hover:bg-surface-muted text-xs font-medium text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    uint next = _seed.Peek() + 7;
                    _seed.Value = next;
                    if (_terrain is not null)
                    {
                        _terrain.Metrics = ActivityTerrain.CreateSeededMetrics(next);
                        _terrain.RefreshData();
                    }
                },
                Children = [new UIText("↻ Load next week (wave morph)")],
            };
            nextBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText($"Week seed #{seed}") { Class = "text-xs text-muted tabular-nums" },
                            nextBtn,
                        ],
                    },
                    new ActivityTerrain
                    {
                        Title = "Live weekly feed",
                        Subtitle = "Click Load next week to watch every bar morph on a diagonal wave.",
                        Metrics = metrics,
                        OnReady = t => _terrain = t,
                    },
                ],
            };
        }
    }

    private sealed partial class RevenueGlobeLiveFeedDemo : Component
    {
        private static readonly string[] s_feedCities = ["Tokyo", "Zurich", "Boston", "Osaka", "Copenhagen", "Rio de Janeiro", "Delhi", "Perth"];
        private int _cursor;
        private RevenueGlobe? _globe;

        protected override Node Build()
        {
            var sendBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border bg-surface hover:bg-surface-muted text-xs font-medium text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    string city = s_feedCities[_cursor++ % s_feedCities.Length];
                    double amt = 180 + (_cursor * 137 % 920);
                    _globe?.AddPayment(city, amt);
                },
                Children = [new UIText("⚡ Send live payment arc")],
            };
            sendBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Inject individual orders to fire live payment arcs to Denver HQ.") { Class = "text-xs text-muted" },
                            sendBtn,
                        ],
                    },
                    new RevenueGlobe
                    {
                        Title = "Live order stream",
                        Subtitle = "Each order launches a lifted 4-tier great-circle arc and HQ arrival ring.",
                        AutoDrift = true,
                        OnReady = g => _globe = g,
                    },
                ],
            };
        }
    }
}
