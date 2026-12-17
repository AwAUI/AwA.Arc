using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Official Arc showcases and interactive Playgrounds for the <c>Illustrations</c> group:
/// <see cref="Illustration"/>, <see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>,
/// <see cref="PaymentFlow"/>, and <see cref="VectorSearch"/>.
/// </summary>
public static partial class IllustrationsDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("illustration", BuildIllustrationSpec);
        ComponentDemoRegistry.RegisterComponent("data-flow", BuildDataFlowSpec);
        ComponentDemoRegistry.RegisterComponent("multi-region-failover", BuildMultiRegionFailoverSpec);
        ComponentDemoRegistry.RegisterComponent("payment-flow", BuildPaymentFlowSpec);
        ComponentDemoRegistry.RegisterComponent("vector-search", BuildVectorSearchSpec);
    }

    // ---- 1. Illustration (Base Host) ----------------------------------------------------------

    public static ComponentPageSpec BuildIllustrationSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "Illustration",
            [
                new PlaygroundKnob("DefaultPlaying", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("ShowControls", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("IsCaptionVisible", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new Illustration
            {
                Title = "Custom Pipeline Illustration",
                Badge = "60fps retained",
                Caption = "Raw packets enter as hollow dots, transform in the core, and fan out as solid accent squares.",
                DefaultPlaying = KnobBool(values, "DefaultPlaying", true),
                ShowControls = KnobBool(values, "ShowControls", true),
                IsCaptionVisible = KnobBool(values, "IsCaptionVisible", true),
                Speed = KnobDouble(values, "Speed", 1.0),
                CanvasHeight = 230f,
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <Illustration Title="Custom Pipeline Illustration"
                              Badge="60fps retained"
                              Caption="Raw packets enter as hollow dots, transform in the core, and fan out as solid accent squares."
                              DefaultPlaying="{0}"
                              ShowControls="{1}"
                              IsCaptionVisible="{2}"
                              Speed="{3:0.#}" />
                """,
                KnobBool(values, "DefaultPlaying", true) ? "true" : "false",
                KnobBool(values, "ShowControls", true) ? "true" : "false",
                KnobBool(values, "IsCaptionVisible", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new Illustration
                {{
                    Title = "Custom Pipeline Illustration",
                    Badge = "60fps retained",
                    DefaultPlaying = {0},
                    ShowControls = {1},
                    IsCaptionVisible = {2},
                    Speed = {3:0.#},
                }};
                """,
                KnobBool(values, "DefaultPlaying", true) ? "true" : "false",
                KnobBool(values, "ShowControls", true) ? "true" : "false",
                KnobBool(values, "IsCaptionVisible", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Arc retained DrawingSurface host",
                    "Frameless or titled animated illustration host backed by a zero-DOM-rebuild DrawingSurface, UIClock lifecycle, keyboard shortcuts (Space/Enter/R), and custom OnPaint vector callback.",
                    _ => new Illustration
                    {
                        Title = "Arc Pipeline Canvas",
                        Badge = "60fps retained",
                        Caption = "Built-in Arc motion primitives: cubic paths, hollow-to-solid transforms, and theme-reactive OKLCH tokens.",
                        CanvasHeight = 230f,
                    },
                    """
                    new Illustration
                    {
                        Title = "Arc Pipeline Canvas",
                        Badge = "60fps retained",
                        Caption = "Built-in Arc motion primitives and theme-reactive OKLCH tokens.",
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom OnPaint scene",
                    "Supply an OnPaint delegate to draw any bespoke architectural diagram with live phase [0..1) and active IllustrationPalette tokens.",
                    _ => new Illustration
                    {
                        Title = "Edge Request Lifecycle",
                        Badge = "Custom OnPaint",
                        Caption = "Edge PoP → API Gateway → Redis Cache → Primary Store.",
                        CanvasHeight = 200f,
                        OnPaint = PaintEdgeLifecycle,
                    },
                    """
                    new Illustration
                    {
                        Title = "Edge Request Lifecycle",
                        Badge = "Custom OnPaint",
                        OnPaint = (dc, bounds, phase, pal) => PaintEdgeLifecycle(dc, bounds, phase, pal),
                    };
                    """),
                new ComponentDemoSection(
                    "Reduced motion poster frame",
                    "Under Reduced or Off motion, Illustration immediately stops its clock and renders a calm static poster frame.",
                    _ => new Illustration
                    {
                        Title = "Static Topology Snapshot",
                        Badge = "Reduced motion",
                        Caption = "Zero active timers under Reduced or Off motion.",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        CanvasHeight = 200f,
                    },
                    """
                    new Illustration
                    {
                        Title = "Static Topology Snapshot",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Title / Badge / Caption", "string?", "null", "Optional frame title, pill badge, and visible caption."),
                new("Label", "string?", "Per-scene", "Accessible region description for screen readers."),
                new("IsPlaying / Paused / Speed", "bool / double", "true / 1.0", "Playback control and speed multiplier (0.25–4)."),
                new("AccentColor", "Color?", "Theme Accent", "Optional accent color override for animated trails and marks."),
                new("OnPaint", "Action<DrawingContext, Rect, float, IllustrationPalette>?", "null", "Custom retained DrawingSurface paint callback."),
                new("StepChanged / OnStepChanged", "event / Action", "null", "Raised whenever the illustration advances to a new stage."),
            ],
            Guidance: "Use Illustration directly for custom architectural diagrams, or pick one of the four official Arc scenes: DataFlow, MultiRegionFailover, PaymentFlow, or VectorSearch.");
    }

    // ---- 2. DataFlow --------------------------------------------------------------------------

    public static ComponentPageSpec BuildDataFlowSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "DataFlow",
            [
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
                new PlaygroundKnob("Paused", PlaygroundKnobKind.Switch, false, Group: "Playback"),
                new PlaygroundKnob("AlertsShare", PlaygroundKnobKind.Number, 0.34, Group: "Routing", Min: 0.1, Max: 1.0, Step: 0.1),
            ],
            (values, _) =>
            {
                double share = KnobDouble(values, "AlertsShare", 0.34);
                return new DataFlow
                {
                    Speed = KnobDouble(values, "Speed", 1.0),
                    Paused = KnobBool(values, "Paused", false),
                    Destinations =
                    [
                        new("Warehouse", "Every record", "Stored in full for analysis", 1.0, IllustrationBrandMark.Warehouse),
                        new("Dashboard", "Live metrics", "Rolled up into metrics each minute", 1.0, IllustrationBrandMark.Dashboard),
                        new("Alerts", "Slack", "Only unusual records reach #data-alerts", share, IllustrationBrandMark.Slack),
                    ],
                };
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <DataFlow Speed="{0:0.#}"
                          Paused="{1}" />
                """,
                KnobDouble(values, "Speed", 1.0),
                KnobBool(values, "Paused", false) ? "true" : "false"),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new DataFlow
                {{
                    Speed = {0:0.#},
                    Paused = {1},
                }};
                """,
                KnobDouble(values, "Speed", 1.0),
                KnobBool(values, "Paused", false) ? "true" : "false"));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Sources → Transform core → Destinations",
                    "Official Arc Data Flow: App, Database (Supabase), and Events (Stripe webhooks) emit hollow dots along curved paths into the Transform core (rotating dashed ring + ripple + live processed count), where they morph into solid accent squares and fan out to Warehouse, Dashboard, and Alerts (Slack, share: 0.34). Hover any node to slow the flow and highlight its path.",
                    _ => new DataFlow(),
                    """
                    new DataFlow
                    {
                        Sources = DataFlow.DefaultSources,
                        Destinations = DataFlow.DefaultDestinations,
                        Core = new DataFlowCore("Transform", CountLabel: "processed", CountStart: 12_480),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom pipeline & reduced-motion poster",
                    "Configure domain Sources, Destinations (with per-destination Share thinning), and Core metadata. Reduced motion renders a still frame with raw dots on incoming paths and solid squares on outgoing paths.",
                    _ => new DataFlow
                    {
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Core = new DataFlowCore("Enrich", CountLabel: "events", CountStart: 48_210),
                        Sources =
                        [
                            new("Checkout", "Stripe", "Card charges and refunds", IllustrationBrandMark.Stripe),
                            new("Postgres", "Supabase", "Row changes via CDC", IllustrationBrandMark.Supabase),
                            new("Webhooks", "Partner API", "Signed HTTP deliveries", IllustrationBrandMark.Webhook),
                        ],
                        Destinations =
                        [
                            new("Warehouse", "Every record", "Stored in full", 1.0, IllustrationBrandMark.Warehouse),
                            new("Metrics", "Live KPIs", "Minute rollups", 1.0, IllustrationBrandMark.Dashboard),
                            new("Incidents", "Slack", "Anomalies only", 0.34, IllustrationBrandMark.Slack),
                        ],
                    },
                    """
                    new DataFlow
                    {
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Core = new DataFlowCore("Enrich", CountLabel: "events", CountStart: 48_210),
                    };
                    """),
            ],
            [
                new("Sources", "IReadOnlyList<DataFlowSource>?", "App, Database, Events", "Left-column producers with label, meta, hover detail, and brand mark."),
                new("Destinations", "IReadOnlyList<DataFlowDestination>?", "Warehouse, Dashboard, Alerts", "Right-column consumers with Share (0–1) thinning (Alerts defaults to 0.34)."),
                new("Core", "DataFlowCore", "Transform / 12,480 processed", "Central processing core label, hover tag, count word, and starting count."),
                new("Speed / Paused", "double / bool", "1.0 / false", "Pace multiplier (6.6s seamless cycle at 1×) and pause state."),
                new("AccentColor", "Color?", "Theme Accent", "Color of processed squares, outgoing trails, and active highlights."),
            ]);
    }

    // ---- 3. MultiRegionFailover ---------------------------------------------------------------

    public static ComponentPageSpec BuildMultiRegionFailoverSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "MultiRegionFailover",
            [
                new PlaygroundKnob("RequestsPerSecond", PlaygroundKnobKind.Number, 12000.0, Group: "Traffic", Min: 2000.0, Max: 50000.0, Step: 2000.0),
                new PlaygroundKnob("LatencyMs", PlaygroundKnobKind.Number, 38.0, Group: "Traffic", Min: 15.0, Max: 120.0, Step: 5.0),
                new PlaygroundKnob("Controls", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new MultiRegionFailover
            {
                RequestsPerSecond = KnobDouble(values, "RequestsPerSecond", 12000.0),
                LatencyMs = KnobDouble(values, "LatencyMs", 38.0),
                Controls = KnobBool(values, "Controls", true),
                Speed = KnobDouble(values, "Speed", 1.0),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <MultiRegionFailover Hostname="api.acme.dev"
                                     RequestsPerSecond="{0:0}"
                                     LatencyMs="{1:0}"
                                     Controls="{2}"
                                     Speed="{3:0.#}" />
                """,
                KnobDouble(values, "RequestsPerSecond", 12000.0),
                KnobDouble(values, "LatencyMs", 38.0),
                KnobBool(values, "Controls", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new MultiRegionFailover
                {{
                    Hostname = "api.acme.dev",
                    RequestsPerSecond = {0:0},
                    LatencyMs = {1:0},
                    Controls = {2},
                    Speed = {3:0.#},
                }};
                """,
                KnobDouble(values, "RequestsPerSecond", 12000.0),
                KnobDouble(values, "LatencyMs", 38.0),
                KnobBool(values, "Controls", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "2.5D isometric failover stage",
                    "Official Arc Multi-Region Failover: worldwide users stream requests along parabolic 3D arcs with floor shadows through a global load balancer (circular weight dial + split bar) to two 6-instance isometric region slabs. Click any scrubber step (Balanced, Degrade, Fail over, One region, Recover, Rebalance) or click US East to jump directly.",
                    toasts => new MultiRegionHeroShowcase { Toasts = toasts },
                    """
                    new MultiRegionFailover
                    {
                        Hostname = "api.acme.dev",
                        RequestsPerSecond = 12_000,
                        LatencyMs = 38,
                        Regions = ["us-east-1", "eu-west-1"],
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom regions & reduced-motion failover frame",
                    "Customize Hostname, region codes/names, and baseline traffic; under Reduced motion the stage shows the settled failover state and the step bar switches between settled frames.",
                    _ => new MultiRegionFailover
                    {
                        Hostname = "edge.northwind.cloud",
                        RequestsPerSecond = 24_000,
                        LatencyMs = 29,
                        Regions = ["us-west-2", "ap-northeast-1"],
                        PrimaryRegionLabel = "US West",
                        SecondaryRegionLabel = "Tokyo",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    },
                    """
                    new MultiRegionFailover
                    {
                        Hostname = "edge.northwind.cloud",
                        RequestsPerSecond = 24_000,
                        Regions = ["us-west-2", "ap-northeast-1"],
                        PrimaryRegionLabel = "US West",
                        SecondaryRegionLabel = "Tokyo",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Hostname", "string", "\"api.acme.dev\"", "Hostname displayed beneath the load balancer pedestal."),
                new("RequestsPerSecond / LatencyMs", "double", "12000 / 38", "Total user traffic and baseline primary p50 latency."),
                new("Regions", "IReadOnlyList<string>?", "us-east-1, eu-west-1", "Region codes displayed above/below the two 6-instance slabs."),
                new("Controls / IsAutomatic", "bool", "true / true", "Shows the 6-step interactive scrubber and loops automatically."),
                new("GoToStep(i) / FailRegion(i) / RecoverRegion(i)", "method", "—", "Jump to any stage or drive manual outage/recovery drills."),
            ]);
    }

    // ---- 4. PaymentFlow -----------------------------------------------------------------------

    public static ComponentPageSpec BuildPaymentFlowSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "PaymentFlow",
            [
                new PlaygroundKnob("Amount", PlaygroundKnobKind.Number, 42.5, Group: "Order", Min: 10.0, Max: 500.0, Step: 5.0),
                new PlaygroundKnob("Fee", PlaygroundKnobKind.Number, 1.53, Group: "Order", Min: 0.0, Max: 25.0, Step: 0.5),
                new PlaygroundKnob(
                    "Currency",
                    PlaygroundKnobKind.Choice,
                    "USD",
                    Group: "Order",
                    Choices: [new("USD", "USD"), new("EUR", "EUR"), new("GBP", "GBP"), new("JPY", "JPY")]),
                new PlaygroundKnob("HideSteps", PlaygroundKnobKind.Switch, false, Group: "Chrome"),
            ],
            (values, _) => new PaymentFlow
            {
                Amount = (decimal)KnobDouble(values, "Amount", 42.5),
                Fee = (decimal)KnobDouble(values, "Fee", 1.53),
                Currency = KnobString(values, "Currency", "USD"),
                HideSteps = KnobBool(values, "HideSteps", false),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <PaymentFlow Amount="{0:0.##}m"
                             Fee="{1:0.##}m"
                             Currency="{2}"
                             HideSteps="{3}" />
                """,
                KnobDouble(values, "Amount", 42.5),
                KnobDouble(values, "Fee", 1.53),
                KnobString(values, "Currency", "USD"),
                KnobBool(values, "HideSteps", false) ? "true" : "false"),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new PaymentFlow
                {{
                    Amount = {0:0.##}m,
                    Fee = {1:0.##}m,
                    Currency = "{2}",
                    HideSteps = {3},
                }};
                """,
                KnobDouble(values, "Amount", 42.5),
                KnobDouble(values, "Fee", 1.53),
                KnobString(values, "Currency", "USD"),
                KnobBool(values, "HideSteps", false) ? "true" : "false"));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Authorization & next-business-day settlement",
                    "Official Arc Payment Flow: a $42.50 chip glides from Checkout → Stripe → Mastercard → Bank (slipping underneath each card as its status updates), returns with ✓ Approved repainting the wire in green, then settles down the bottom rail—deducting the $1.53 fee to crossfade into $40.97—and rolls up Your balance ($1,284.10).",
                    _ => new PaymentFlow
                    {
                        Amount = 42.50m,
                        Fee = 1.53m,
                        InitialBalance = 1284.10m,
                        Currency = "USD",
                        Caption = "Approved in about a second, paid out the next business day.",
                    },
                    """
                    new PaymentFlow
                    {
                        Amount = 42.50m,
                        Fee = 1.53m,
                        InitialBalance = 1284.10m,
                        Currency = "USD",
                        Caption = "Approved in about a second, paid out the next business day.",
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "EUR settlement (reduced-motion still frame)",
                    "Under Reduced motion, PaymentFlow renders the settled frame right after the processor fee is deducted ($40.97 heading into Your balance).",
                    _ => new PaymentFlow
                    {
                        Amount = 128.50m,
                        Fee = 3.98m,
                        InitialBalance = 4820.00m,
                        Currency = "EUR",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    },
                    """
                    new PaymentFlow
                    {
                        Amount = 128.50m,
                        Fee = 3.98m,
                        InitialBalance = 4820.00m,
                        Currency = "EUR",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Amount / Fee", "decimal", "42.50 / 1.53", "Gross charge and processor fee (net payout = Amount − Fee)."),
                new("InitialBalance / Balance", "decimal", "1284.10", "Starting and live accumulated merchant payout balance."),
                new("Currency", "string", "\"USD\"", "ISO currency code or symbol for all formatted amounts."),
                new("AuthorizationMs", "int", "1340", "Authorization time counted to in the left progress step."),
                new("HideSteps", "bool", "false", "Hides the bottom Authorization / Settlement progress bar row."),
            ]);
    }

    // ---- 5. VectorSearch ----------------------------------------------------------------------

    public static ComponentPageSpec BuildVectorSearchSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "VectorSearch",
            [
                new PlaygroundKnob("TopK", PlaygroundKnobKind.Number, 3, Group: "Retrieval", Min: 1, Max: 5, Step: 1, IsInteger: true),
                new PlaygroundKnob("Dimensions", PlaygroundKnobKind.Number, 1536, Group: "Embedding", Min: 256, Max: 3072, Step: 256, IsInteger: true),
                new PlaygroundKnob("Controls", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new VectorSearch
            {
                TopK = KnobInt(values, "TopK", 3),
                Dimensions = KnobInt(values, "Dimensions", 1536),
                Controls = KnobBool(values, "Controls", true),
                Speed = KnobDouble(values, "Speed", 1.0),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <VectorSearch TopK="{0}"
                              Dimensions="{1}"
                              Controls="{2}"
                              Speed="{3:0.#}" />
                """,
                KnobInt(values, "TopK", 3),
                KnobInt(values, "Dimensions", 1536),
                KnobBool(values, "Controls", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new VectorSearch
                {{
                    TopK = {0},
                    Dimensions = {1},
                    Controls = {2},
                    Speed = {3:0.#},
                }};
                """,
                KnobInt(values, "TopK", 3),
                KnobInt(values, "Dimensions", 1536),
                KnobBool(values, "Controls", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Tilted 2.5D embedding plane & graph retrieval",
                    "Official Arc Vector Search: 18 help articles drop onto a tilted 2.5D embedding plane and fold into topic clusters (Billing, Access, Deploys); k-NN links connect neighbors, the query is typed and lowered on a vertical stem, a signal hops along shortest-path edges, and a widening ring lights the Top-K nearest documents with score chips and a ranked list.",
                    _ => new VectorSearch(),
                    """
                    new VectorSearch
                    {
                        Query = "How do I rotate a leaked API key?",
                        TopK = 3,
                        Dimensions = 1536,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom corpus & reduced-motion answer frame",
                    "Index any custom document corpus and query; under Reduced motion every point, cluster, shortest path, match line, score chip, and ranked row renders immediately while the step bar still jumps between stages.",
                    _ => new VectorSearch
                    {
                        TopK = 3,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Query = "How do I configure spring physics?",
                        Documents =
                        [
                            new("Spring physics guide", "Motion", "spring damping stiffness curve animation", IllustrationBrandMark.GitHub),
                            new("Reduced motion policy", "Motion", "motion reduced off poster accessibility", IllustrationBrandMark.Notion),
                            new("CSS easing baking", "Motion", "linear easing spring physics velocity", IllustrationBrandMark.GitHub),
                            new("OKLCH color tokens", "Theming", "oklch contrast dark light theme palette", IllustrationBrandMark.Linear),
                            new("Surface elevation", "Theming", "shadow border surface dark mode", IllustrationBrandMark.Notion),
                            new("Accent seed presets", "Theming", "accent violet blue green coral seed", IllustrationBrandMark.Slack),
                            new("NativeAOT deployment", "Runtime", "aot trimming reflection zero sourcegen", IllustrationBrandMark.GitHub),
                            new("Retained DrawingSurface", "Runtime", "displaylist canvas zero rebuild performance", IllustrationBrandMark.GitHub),
                            new("NetWasm bundle split", "Runtime", "wasm browser bundle lazy load", IllustrationBrandMark.Slack),
                        ],
                    },
                    """
                    new VectorSearch
                    {
                        TopK = 3,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Query = "How do I configure spring physics?",
                        Documents = customDocs,
                    };
                    """),
            ],
            [
                new("Documents", "IReadOnlyList<VectorSearchDocument>?", "18 articles (Billing, Access, Deploys)", "Corpus embedded and clustered onto the tilted 2.5D plane."),
                new("Query / Queries", "string / IReadOnlyList<string>?", "\"How do I rotate a leaked API key?\"", "Query typed, embedded into the 16-bar vector, and searched."),
                new("TopK / Dimensions", "int", "3 / 1536", "Nearest neighbors returned (1–5) and readout dimension count."),
                new("Controls", "bool", "true", "Shows the top 4-stage interactive step bar and Pause button."),
                new("Search(query) / GoToStep(i)", "method", "—", "Embeds a custom query immediately or jumps to Embed/Index/Query/Rank."),
            ]);
    }

    // ---- Helpers & Interactive Showcases ------------------------------------------------------

    private static void PaintEdgeLifecycle(DrawingContext ctx, Rect bounds, float phase, IllustrationPalette pal)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float cy = bounds.Y + h * 0.5f;
        float[] xs = [bounds.X + w * 0.14f, bounds.X + w * 0.38f, bounds.X + w * 0.62f, bounds.X + w * 0.86f];
        ctx.DrawLine(new Point(xs[0], cy), new Point(xs[^1], cy), pal.BorderStrong, new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round));

        float px = xs[0] + (xs[^1] - xs[0]) * phase;
        float trailStart = MathF.Max(xs[0], px - w * 0.12f);
        ctx.DrawLine(new Point(trailStart, cy), new Point(px, cy), Oklch.WithAlpha(pal.Accent, 0.65), new Stroke(2f, StrokeCap.Round));
        ctx.FillRoundRect(new RoundRect(new Rect(px - 4.5f, cy - 4.5f, 9f, 9f), 2.2f), pal.Accent);

        for (int i = 0; i < xs.Length; i++)
        {
            var rr = new RoundRect(new Rect(xs[i] - 34f, cy - 22f, 68f, 44f), 12f);
            bool active = MathF.Abs(px - xs[i]) < 42f;
            ctx.FillRoundRect(rr, active ? pal.AccentSubtle : pal.Surface);
            ctx.StrokeRoundRect(rr, active ? pal.Accent : pal.BorderStrong, new Stroke(active ? 1.5f : 1f));
            ctx.FillCircle(new Point(xs[i], cy), 4f, active ? pal.Accent : pal.Secondary);
        }
    }

    private sealed partial class MultiRegionHeroShowcase : Component
    {
        private readonly State<string> _primary = new("us-east-1");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-2",
                Children =
                [
                    new MultiRegionFailover
                    {
                        Hostname = "api.acme.dev",
                        RequestsPerSecond = 12_000,
                        LatencyMs = 38,
                        PrimaryRegionChanged = r =>
                        {
                            _primary.Value = r;
                            Toasts?.Show("Traffic shifted", $"Active primary: {r}", ToastTone.Info, 1600);
                        },
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string name, double fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;
}
