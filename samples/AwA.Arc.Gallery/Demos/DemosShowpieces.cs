using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Blocks;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static void RegisterShowpiecesPages(Dictionary<string, ComponentPageSpec> map)
    {
        var showpiecesGroup = BlockCatalog.AllGroups.First(g => g.Code == "Showpieces");
        BlockInfo InfoOf(string slug) => BlockCatalog.AllBlocks.First(b => b.Slug == slug);

        // 1. ActivityTerrain
        map["activity-terrain"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Activity terrain",
                    "Interactive 7×24 hourly 3D activity terrain with 3 selectable metrics, drag-to-orbit with inertia, click-to-fly peak hours, and smooth spring flattening into a 2D heatmap.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("activity-terrain")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new ActivityTerrain
                    {
                        Title = "Activity terrain",
                        Subtitle = "Drag to orbit, click a peak to fly in, or flatten into a 2D heatmap.",
                        OnReady = terrain => terrain.SetOrbit(-32),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom dataset · Support ticket bursts",
                    "Pass your own 7×24 ActivityDaySeries list to visualize any weekly operational rhythm.",
                    _ => new ActivityTerrain
                    {
                        Title = "Support queue load",
                        Subtitle = "Custom 7×24 hourly inbound ticket dataset across global shifts.",
                        Days =
                        [
                            new("Mon", [8, 6, 5, 6, 12, 22, 38, 56, 74, 88, 92, 84, 72, 86, 94, 82, 66, 48, 34, 24, 18, 14, 12, 9]),
                            new("Tue", [7, 6, 5, 5, 11, 20, 34, 52, 68, 82, 86, 78, 68, 80, 88, 76, 60, 44, 30, 22, 16, 12, 10, 8]),
                            new("Wed", [9, 7, 6, 6, 14, 26, 44, 64, 84, 98, 104, 96, 82, 94, 102, 88, 70, 50, 36, 26, 18, 14, 11, 9]),
                            new("Thu", [8, 6, 5, 6, 12, 22, 40, 58, 76, 90, 96, 88, 76, 88, 92, 80, 64, 46, 32, 22, 16, 12, 10, 8]),
                            new("Fri", [7, 5, 4, 5, 10, 18, 32, 48, 64, 76, 80, 74, 62, 68, 70, 58, 46, 32, 22, 16, 12, 10, 8, 6]),
                            new("Sat", [5, 4, 3, 3, 4, 6, 10, 16, 24, 32, 38, 40, 36, 34, 32, 28, 24, 20, 16, 14, 12, 10, 8, 6]),
                            new("Sun", [4, 3, 3, 2, 3, 5, 8, 14, 20, 28, 32, 34, 32, 30, 28, 24, 22, 18, 16, 14, 12, 10, 8, 5]),
                        ],
                    },
                    """
                    new ActivityTerrain
                    {
                        Title = "Support queue load",
                        Days = mySevenByTwentyFourSeries,
                    };
                    """),
            ],
            [
                new("Metrics", "IReadOnlyList<ActivityTerrainMetric>", "DefaultMetrics (3)", "Selectable 7×24 weekly metrics with spring bar morphing."),
                new("Days", "IReadOnlyList<ActivityDaySeries>?", "null", "Optional custom 7×24 hourly dataset overriding built-in metrics."),
                new("SetViewMode(mode)", "method", "\"3d\" | \"heatmap\"", "Smoothly springs between 3D extruded terrain and top-down 2D heatmap."),
                new("SelectCell(day, hour, flyTo)", "method", "flyTo = true", "Highlights an hour and flies the 3D camera into that bar."),
                new("SetOrbit(degrees)", "method", "-80..80", "Smoothly springs the horizontal camera azimuth."),
                new("MotionLevel", "ArcMotionLevel?", "Theme default", "Full springs & inertia, or instant snap when Reduced/Off."),
            ]);

        // 2. RevenueGlobe
        map["revenue-globe"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Revenue globe",
                    "Natural Earth 1:110m Fibonacci-dotted 3D globe with live payment arcs flying to San Francisco HQ, geodesic launch & arrival rings, 24-hour UTC replay timeline, and interactive region & city drilldowns.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("revenue-globe")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new RevenueGlobe
                    {
                        Title = "Global live revenue globe",
                        OnReady = globe => globe.SelectCity("Tokyo"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom cities · Enterprise EMEA & APAC corridor",
                    "Provide custom RevenueCityFlow coordinates and daily volume to focus on specific markets.",
                    _ => new RevenueGlobe
                    {
                        Title = "EMEA & APAC settlement corridor",
                        Subtitle = "Custom city streams across Europe and Asia-Pacific settling into HQ.",
                        Cities =
                        [
                            new("Zurich", "EMEA", 47.37, 8.54, 142_600, 24.0),
                            new("Amsterdam", "EMEA", 52.37, 4.90, 118_400, 19.8),
                            new("Dublin", "EMEA", 53.35, -6.26, 94_200, 15.8),
                            new("Tokyo", "APAC", 35.68, 139.69, 128_900, 21.6),
                            new("Singapore", "APAC", 1.35, 103.82, 112_300, 18.8),
                        ],
                    },
                    """
                    new RevenueGlobe
                    {
                        Title = "EMEA & APAC settlement corridor",
                        Cities =
                        [
                            new("Zurich", "EMEA", 47.37, 8.54, 142_600, 24.0),
                            new("Tokyo", "APAC", 35.68, 139.69, 128_900, 21.6),
                        ],
                    };
                    """),
            ],
            [
                new("Cities", "IReadOnlyList<RevenueCityFlow>", "DefaultCities (12)", "Origin cities with lat/lon coordinates, region, and daily USD revenue."),
                new("SelectCity(cityName)", "method", "string?", "Flies the globe camera to a city and launches a glowing payment arc."),
                new("SelectRegion(region)", "method", "\"All\" | \"Americas\" | \"EMEA\" | \"APAC\"", "Filters active flows and rotates the globe to the region centroid."),
                new("TogglePlayback()", "method", "—", "Starts or pauses the 24-hour UTC payment stream replay."),
                new("SetHour(hour)", "method", "0..24", "Scrubs the UTC timeline clock and cumulative metrics."),
            ]);

        // 3. CustomerGalaxy
        map["customer-galaxy"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Customer galaxy",
                    "480-account luminous 3-arm spiral galaxy sized by ARR and colored by health, spiraling on 60Hz springs into labeled Plan, Region, or Health clusters with cluster fly-in and synced totals.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("customer-galaxy")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new CustomerGalaxy
                    {
                        Title = "Customer ARR galaxy",
                        OnReady = g => g.SetGroupMode("health"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom portfolio · Top strategic accounts",
                    "Bind a smaller named strategic book while keeping spring clustering, pan/zoom, and health filtering.",
                    _ => new CustomerGalaxy
                    {
                        Title = "Strategic accounts watch",
                        Subtitle = "Focused executive view of top enterprise renewals and risk cohorts.",
                        Customers =
                        [
                            new("s1", "Orbital Health", "Enterprise", "Healthy", 480_000, 620, 0.3, 0.28),
                            new("s2", "Aether Bank", "Enterprise", "Healthy", 410_000, 540, 1.5, 0.34),
                            new("s3", "Kinetix Freight", "Enterprise", "Watch", 320_000, 410, 2.7, 0.50),
                            new("s4", "Boreal Energy", "Enterprise", "At Risk", 295_000, 360, 4.1, 0.72),
                            new("s5", "Halcyon Bio", "Mid-Market", "Healthy", 185_000, 220, 5.2, 0.46),
                            new("s6", "Summit Retail", "Mid-Market", "Watch", 140_000, 175, 0.9, 0.64),
                            new("s7", "Prism Media", "Growth", "Healthy", 92_000, 110, 3.3, 0.68),
                            new("s8", "Alder Systems", "Growth", "At Risk", 74_000, 88, 4.9, 0.84),
                        ],
                    },
                    """
                    new CustomerGalaxy
                    {
                        Title = "Strategic accounts watch",
                        Customers = strategicAccounts,
                    };
                    """),
            ],
            [
                new("Customers", "IReadOnlyList<GalaxyCustomer>", "DefaultCustomers (480)", "Accounts with Tier, HealthBand, ArrUsd, Seats, and spiral coordinates."),
                new("SetGroupMode(mode)", "method", "\"galaxy\" | \"tier\" | \"region\" | \"health\"", "Spring-morphs every star between the spiral galaxy and labeled clusters."),
                new("FlyToCluster(name, index)", "method", "—", "Smoothly zooms and pans the camera into a cluster."),
                new("SelectCustomer(id)", "method", "string", "Highlights an account on canvas and updates the KPI readout."),
                new("ResetView()", "method", "—", "Smoothly resets pan and zoom to 1.0× fit-all."),
            ]);

        // 4. SemanticZoom
        map["semantic-zoom"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Semantic zoom",
                    "Continuous infinite-zoom canvas map revealing Organization → Teams → Projects → Tasks & People with LOD crossfading, click-to-fly camera springs, breadcrumbs, guided tour, and synchronized minimap.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("semantic-zoom")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new SemanticZoom
                    {
                        Title = "Semantic organization zoom",
                        OnReady = map => map.FlyToTeam("platform"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom hierarchy · Release launch map",
                    "Pass custom SemanticTeam trees to map any release train, portfolio, or architecture hierarchy.",
                    _ => new SemanticZoom
                    {
                        Title = "v3.0 Launch readiness map",
                        Subtitle = "Zoom from release tracks down to launch blockers and owners.",
                        Teams =
                        [
                            new("web", "Web & Docs", "Marketing site, interactive docs, and changelog.", 8, 42, 0,
                            [
                                new("p-site", "Launch Microsite", "Clara V.", 90,
                                [
                                    new("lt1", "Interactive hero canvas", "Clara V.", "Done", 5),
                                    new("lt2", "Pricing FAQ audit", "Theo M.", "In Review", 3),
                                ]),
                            ]),
                            new("infra", "Cloud Infra", "Edge routing, multi-region failover, and telemetry.", 10, 56, 3,
                            [
                                new("p-edge", "Global Edge Cutover", "Kenji S.", 74,
                                [
                                    new("lt3", "EU-West read replicas", "Kenji S.", "Done", 8),
                                    new("lt4", "Load-test 120k rps", "Sonia R.", "In Progress", 8),
                                ]),
                            ]),
                        ],
                    },
                    """
                    new SemanticZoom
                    {
                        Title = "v3.0 Launch readiness map",
                        Teams = launchTeams,
                    };
                    """),
            ],
            [
                new("Teams", "IReadOnlyList<SemanticTeam>", "DefaultTeams (3)", "Hierarchical teams → projects → tasks & assignees rendered on the map."),
                new("FlyToTeam(teamId)", "method", "string", "Smoothly flies the camera into a team territory (Level 2)."),
                new("FlyToProject(teamId, projectId)", "method", "string, string", "Flies deeper into a project so individual tasks & people fade in (Level 3)."),
                new("FitAll()", "method", "—", "Returns camera to the full organization overview (Level 1)."),
            ]);

        // 5. LayoutMorph
        map["layout-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Layout morph",
                    "24 curated cards flying on staggered 60Hz springs across Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with drag-to-spin physics and an open-card detail view.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("layout-morph")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new LayoutMorph
                    {
                        Title = "Multi-layout gallery morph",
                        OnReady = morph => morph.SetMode("helix"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom collection · Design tokens & primitives",
                    "Reuse LayoutMorph with any MorphCardItem set for product catalogs, team rosters, or media galleries.",
                    _ => new LayoutMorph
                    {
                        Title = "Arc design system modules",
                        Subtitle = "Switch between Grid, Masonry, List, Fan, Carousel, and 3D Helix.",
                        Items =
                        [
                            new("d1", "OKLCH Color", "Foundations", "38 tokens", "Perceptually uniform light & dark palettes.", 0),
                            new("d2", "Spring Motion", "Physics", "120 Hz", "Velocity-preserving interruptible springs.", 1),
                            new("d3", "Glass Surfaces", "Materials", "Backdrop", "Real-time GPU Gaussian blur & specular rims.", 2),
                            new("d4", "Data Charts", "Analytics", "14 charts", "Zero-alloc retained canvas visualizations.", 3),
                            new("d5", "Mobile Kit", "Touch", "36 controls", "44px touch targets, sheets, and wheel pickers.", 4),
                            new("d6", "AOT Runtime", "Engine", "0 reflect", "Native AOT safe trimming across all packages.", 5),
                            new("d7", "Command Bar", "Navigation", "⌘K", "Fuzzy search palette with keyboard roving focus.", 0),
                            new("d8", "Docked Tabs", "Chrome", "Magnetic", "Spring-gliding active pills and dock magnification.", 1),
                        ],
                    },
                    """
                    new LayoutMorph
                    {
                        Title = "Arc design system modules",
                        Items = designModules,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<MorphCardItem>", "DefaultItems (24)", "Cards rendered with procedural artwork, category, metric, and detail."),
                new("SetMode(mode)", "method", "\"grid\" | \"masonry\" | \"list\" | \"fan\" | \"carousel\" | \"helix\"", "Triggers staggered 60Hz spring flight to the target spatial layout."),
                new("SelectCardById(id, openDetail)", "method", "openDetail = false", "Selects a card and optionally opens its expanded detail view."),
            ]);

        // 6. ExplodedView
        map["exploded-view"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Exploded view",
                    "Live 5-layer Tally phone screen built in 3D perspective: layers tip back, separate with flat-space callout labels & leader lines, take turns in focus across 7 story stops, and reassemble into one calm surface.",
                    _ => new BlockGroupShowcase
                    {
                        Group = showpiecesGroup,
                        Blocks = [InfoOf("exploded-view")],
                    },
                    """
                    using AwA.Arc.Blocks;

                    new ExplodedView
                    {
                        Title = "Built in layers",
                        OnStopChange = stop => Console.WriteLine($"Stop {stop}"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom stack · Platform architecture layers",
                    "Supply custom ExplodedLayer metadata to explain system architecture, design tokens, or hardware strata.",
                    _ => new ExplodedView
                    {
                        Title = "Runtime architecture stack",
                        Subtitle = "Inspect how AwA.Arc composes native graphics, springs, signals, and storage.",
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
            ],
            [
                new("Layers", "IReadOnlyList<ExplodedLayer>", "DefaultLayers (5)", "Five layers bottom-to-top: Surface, Layout Grid, Content, Controls, Floating."),
                new("SetStop(stop)", "method", "0..6", "Steps through 0 (Assembled), 1–5 (each layer in focus), and 6 (Reassembled)."),
                new("SetExplodePercent(percent)", "method", "0..100", "Smoothly springs the 3D tilt and layer separation depth."),
                new("SelectLayer(id)", "method", "string", "Focuses a layer and auto-expands to 75% if currently collapsed."),
                new("OnStopChange", "Action<int>?", "null", "Callback fired whenever the focused story stop changes."),
            ]);
    }
}
