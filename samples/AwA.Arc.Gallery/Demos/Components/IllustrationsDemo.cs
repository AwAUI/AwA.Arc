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
/// Dedicated 1:1 ArcGallery showcases and interactive Playgrounds for <see cref="Illustration"/>,
/// <see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>, <see cref="PaymentFlow"/>,
/// and <see cref="VectorSearch"/>, matching official <c>TKCode.Arc/Illustrations/</c>.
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
                Title = "Edge Request Lifecycle",
                Badge = "DrawingSurface",
                Caption = "Packets travel from Edge PoP → API Gateway → Cache → Primary Store with zero per-frame DOM rebuilds.",
                DefaultPlaying = KnobBool(values, "DefaultPlaying", true),
                ShowControls = KnobBool(values, "ShowControls", true),
                IsCaptionVisible = KnobBool(values, "IsCaptionVisible", true),
                Speed = KnobDouble(values, "Speed", 1.0),
                CanvasHeight = 200f,
                OnPaint = PaintEdgeLifecycle,
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <Illustration Title="Edge Request Lifecycle"
                              Badge="DrawingSurface"
                              Caption="Packets travel from Edge PoP → API Gateway → Cache → Primary Store."
                              DefaultPlaying="{0}"
                              ShowControls="{1}"
                              IsCaptionVisible="{2}"
                              Speed="{3:0.#}"
                              OnPaint="@PaintEdgeLifecycle" />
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
                    Title = "Edge Request Lifecycle",
                    Badge = "DrawingSurface",
                    DefaultPlaying = {0},
                    ShowControls = {1},
                    IsCaptionVisible = {2},
                    Speed = {3:0.#},
                    OnPaint = (dc, bounds, phase, palette) => DrawPipeline(dc, bounds, phase, palette),
                }};
                """,
                KnobBool(values, "DefaultPlaying", true) ? "true" : "false",
                KnobBool(values, "ShowControls", true) ? "true" : "false",
                KnobBool(values, "IsCaptionVisible", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Retained DrawingSurface diagram host",
                    "Framed architecture diagram host with cached dotted backdrop, Play/Pause/Replay/Speed controls, keyboard shortcuts (Space/Enter/R), and custom OnPaint vector callback.",
                    _ => new Illustration
                    {
                        Title = "Edge Request Lifecycle",
                        Badge = "60fps retained",
                        Caption = "Packets travel from Edge PoP → API Gateway → Redis Cache → Primary Store.",
                        CanvasHeight = 200f,
                        OnPaint = PaintEdgeLifecycle,
                    },
                    """
                    new Illustration
                    {
                        Title = "Edge Request Lifecycle",
                        Badge = "60fps retained",
                        Caption = "Packets travel from Edge PoP → API Gateway → Redis Cache → Primary Store.",
                        OnPaint = (dc, bounds, phase, pal) => PaintEdgeLifecycle(dc, bounds, phase, pal),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Reduced motion poster frame",
                    "Under Reduced or Off motion, Illustration automatically renders a calm static poster frame and stops its animation clock immediately.",
                    _ => new Illustration
                    {
                        Title = "Static Topology Snapshot",
                        Badge = "Reduced motion",
                        Caption = "Zero active timers under Reduced or Off motion.",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        CanvasHeight = 180f,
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
                new("Title / Badge / Caption", "string?", "null", "Optional header title, badge pill, and caption override."),
                new("Label", "string?", "Per-scene", "Accessible region name exposed to screen readers."),
                new("IsPlaying / DefaultPlaying / Speed", "bool / double", "true / 1.0", "Playback control and speed multiplier (0.25–4)."),
                new("IsCaptionVisible / IsPlaybackButtonVisible", "bool", "true", "Shows the bottom caption line and round Play/Pause button."),
                new("OnPaint", "Action<DrawingContext, Rect, float, IllustrationPalette>?", "null", "Custom retained DrawingSurface paint delegate."),
                new("StepChanged / OnStepChanged", "event / Action", "null", "Raised whenever the story advances to a new step."),
            ],
            Guidance: "Use Illustration directly for bespoke technical architecture diagrams or one of the four built-in scenes (DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch).");
    }

    // ---- 2. DataFlow --------------------------------------------------------------------------

    public static ComponentPageSpec BuildDataFlowSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "DataFlow",
            [
                new PlaygroundKnob("EventsPerSecond", PlaygroundKnobKind.Number, 18.0, Group: "Traffic", Min: 4.0, Max: 60.0, Step: 4.0),
                new PlaygroundKnob("FilterRatio", PlaygroundKnobKind.Number, 0.14, Group: "Traffic", Min: 0.0, Max: 0.5, Step: 0.05),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new DataFlow
            {
                EventsPerSecond = KnobDouble(values, "EventsPerSecond", 18.0),
                FilterRatio = KnobDouble(values, "FilterRatio", 0.14),
                Speed = KnobDouble(values, "Speed", 1.0),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <DataFlow EventsPerSecond="{0:0}"
                          FilterRatio="{1:0.##}"
                          Speed="{2:0.#}" />
                """,
                KnobDouble(values, "EventsPerSecond", 18.0),
                KnobDouble(values, "FilterRatio", 0.14),
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new DataFlow
                {{
                    EventsPerSecond = {0:0},
                    FilterRatio = {1:0.##},
                    Speed = {2:0.#},
                }};
                """,
                KnobDouble(values, "EventsPerSecond", 18.0),
                KnobDouble(values, "FilterRatio", 0.14),
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Event ingestion & batch transform pipeline",
                    "Events stream from Web app, Mobile, and Webhooks into a buffered event stream (live depth meter), pull into batch Transform (spinning busy ring + red filtered drops), and commit to Warehouse and live Dashboards. Hover any node to trace its edges or click a source to emit a burst.",
                    _ => new DataFlowHeroShowcase(),
                    """
                    new DataFlow
                    {
                        EventsPerSecond = 18,
                        FilterRatio = 0.14,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom sources & reduced-motion poster",
                    "Supply up to 4 custom domain sources and inspect the calm steady-state poster frame under Reduced motion.",
                    _ => new DataFlow
                    {
                        Title = "Billing Telemetry Pipeline",
                        EventsPerSecond = 12,
                        FilterRatio = 0.08,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Sources =
                        [
                            new("Checkout API", "Stripe webhooks"),
                            new("Metering", "usage counters"),
                            new("Invoicing", "ledger events"),
                            new("Alerts", "threshold triggers"),
                        ],
                    },
                    """
                    new DataFlow
                    {
                        Title = "Billing Telemetry Pipeline",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Sources =
                        [
                            new("Checkout API", "Stripe webhooks"),
                            new("Metering", "usage counters"),
                            new("Invoicing", "ledger events"),
                            new("Alerts", "threshold triggers"),
                        ],
                    };
                    """),
            ],
            [
                new("EventsPerSecond", "double", "18", "Upstream event ingestion rate (1–60 events/s)."),
                new("FilterRatio", "double", "0.14", "Fraction of events filtered out red at the transform stage (0–0.5)."),
                new("Sources", "IReadOnlyList<DataFlowSource>?", "DefaultSources (3)", "Up to 4 event producer nodes with Lucide glyphs."),
                new("Labels", "DataFlowLabels", "Default", "All node titles, readouts, and step captions for localization."),
                new("RowsStored / EventsFiltered", "long", "Live", "Counters updated as clean and filtered events complete."),
            ]);
    }

    // ---- 3. MultiRegionFailover ---------------------------------------------------------------

    public static ComponentPageSpec BuildMultiRegionFailoverSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "MultiRegionFailover",
            [
                new PlaygroundKnob("IsAutomatic", PlaygroundKnobKind.Switch, true, Group: "Mode"),
                new PlaygroundKnob(
                    "Topology",
                    PlaygroundKnobKind.Choice,
                    "3 regions",
                    Group: "Regions",
                    Choices: [new("3 regions", "3 regions"), new("2 regions", "2 regions")]),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new MultiRegionFailover
            {
                IsAutomatic = KnobBool(values, "IsAutomatic", true),
                Regions = KnobString(values, "Topology", "3 regions") == "2 regions"
                    ? ["us-west-2", "eu-west-1"]
                    : MultiRegionFailover.DefaultRegions,
                Speed = KnobDouble(values, "Speed", 1.0),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <MultiRegionFailover IsAutomatic="{0}"
                                     Speed="{1:0.#}" />
                """,
                KnobBool(values, "IsAutomatic", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new MultiRegionFailover
                {{
                    IsAutomatic = {0},
                    Speed = {1:0.#},
                }};
                """,
                KnobBool(values, "IsAutomatic", true) ? "true" : "false",
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Active-standby multi-region failover",
                    "Global load balancer routes worldwide users to the active primary region while streaming green replication packets across standby regions. Click any region box directly on the canvas or use the Fail button to simulate a regional outage and automatic database promotion.",
                    toasts => new MultiRegionHeroShowcase { Toasts = toasts },
                    """
                    new MultiRegionFailover
                    {
                        Regions = ["us-east-1", "eu-west-1", "ap-southeast-1"],
                        IsAutomatic = true,
                        PrimaryRegionChanged = region => Log($"Promoted {region}"),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Two-region manual drill",
                    "Set IsAutomatic = false and supply two regions to run on-demand failover drills by clicking either region frame.",
                    _ => new MultiRegionFailover
                    {
                        Title = "Dual-Region Active / Standby",
                        Regions = ["us-west-2", "eu-west-1"],
                        IsAutomatic = false,
                    },
                    """
                    new MultiRegionFailover
                    {
                        Regions = ["us-west-2", "eu-west-1"],
                        IsAutomatic = false,
                    };
                    """),
            ],
            [
                new("Regions", "IReadOnlyList<string>?", "3 regions", "2 or 3 cloud region frames."),
                new("IsAutomatic", "bool", "true", "Plays the full outage → failover → recovery → failback loop automatically."),
                new("PrimaryRegion / TrafficRegion", "int", "0", "0-based indices of the current primary DB and active traffic region."),
                new("FailRegion(i) / RecoverRegion(i)", "method", "—", "Programmatically drives the exact regional health state machine."),
                new("PrimaryRegionChanged", "Action<string>?", "null", "Invoked with the promoted region name."),
            ]);
    }

    // ---- 4. PaymentFlow -----------------------------------------------------------------------

    public static ComponentPageSpec BuildPaymentFlowSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "PaymentFlow",
            [
                new PlaygroundKnob("Amount", PlaygroundKnobKind.Number, 42.0, Group: "Order", Min: 10.0, Max: 500.0, Step: 10.0),
                new PlaygroundKnob(
                    "Currency",
                    PlaygroundKnobKind.Choice,
                    "USD",
                    Group: "Order",
                    Choices: [new("USD", "USD"), new("EUR", "EUR"), new("GBP", "GBP"), new("JPY", "JPY")]),
                new PlaygroundKnob("DeclineEvery", PlaygroundKnobKind.Number, 4, Group: "Risk", Min: 0, Max: 6, Step: 1, IsInteger: true),
            ],
            (values, _) => new PaymentFlow
            {
                Amount = (decimal)KnobDouble(values, "Amount", 42.0),
                Currency = KnobString(values, "Currency", "USD"),
                DeclineEvery = KnobInt(values, "DeclineEvery", 4),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <PaymentFlow Amount="{0:0.##}m"
                             Currency="{1}"
                             DeclineEvery="{2}" />
                """,
                KnobDouble(values, "Amount", 42.0),
                KnobString(values, "Currency", "USD"),
                KnobInt(values, "DeclineEvery", 4)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new PaymentFlow
                {{
                    Amount = {0:0.##}m,
                    Currency = "{1}",
                    DeclineEvery = {2},
                }};
                """,
                KnobDouble(values, "Amount", 42.0),
                KnobString(values, "Currency", "USD"),
                KnobInt(values, "DeclineEvery", 4)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Card tokenization, authorization & settlement",
                    "Watch card details flow across Customer → Checkout → Gateway (Tokenized) → Card network → Issuing bank (spinning risk check), retrace on the return lane, and settle down the dashed payout curve to grow the Merchant balance. Every 4th payment declines automatically.",
                    toasts => new PaymentFlowHeroShowcase { Toasts = toasts },
                    """
                    new PaymentFlow
                    {
                        Amount = 42m,
                        Currency = "USD",
                        MerchantName = "Northwind",
                        DeclineEvery = 4,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "EUR settlement (reduced motion poster)",
                    "Customize Currency, Amount, CardLast4, and MerchantName; reduced motion renders the settled approval snapshot.",
                    _ => new PaymentFlow
                    {
                        Amount = 128.50m,
                        Currency = "EUR",
                        MerchantName = "Nordic Craft",
                        CardLast4 = "8819",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    },
                    """
                    new PaymentFlow
                    {
                        Amount = 128.50m,
                        Currency = "EUR",
                        MerchantName = "Nordic Craft",
                        CardLast4 = "8819",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Amount / Currency", "decimal / string", "42 / \"USD\"", "Transaction amount and ISO code or currency symbol."),
                new("MerchantName / CardLast4", "string", "\"Northwind\" / \"4242\"", "Checkout merchant subtitle and masked card number."),
                new("DeclineEvery", "int", "4", "Declines every N-th payment automatically (0 disables declines)."),
                new("Balance / PaymentCount", "decimal / int", "Live", "Live merchant payout balance and decided transaction count."),
                new("PaymentCompleted / OnPaymentCompleted", "event / Action", "null", "Notifies listeners on every approval or decline."),
            ]);
    }

    // ---- 5. VectorSearch ----------------------------------------------------------------------

    public static ComponentPageSpec BuildVectorSearchSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "VectorSearch",
            [
                new PlaygroundKnob("TopK", PlaygroundKnobKind.Number, 3, Group: "Retrieval", Min: 1, Max: 5, Step: 1, IsInteger: true),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Playback", Min: 0.5, Max: 3.0, Step: 0.5),
            ],
            (values, _) => new VectorSearch
            {
                TopK = KnobInt(values, "TopK", 3),
                Speed = KnobDouble(values, "Speed", 1.0),
            },
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc

                <VectorSearch TopK="{0}"
                              Speed="{1:0.#}" />
                """,
                KnobInt(values, "TopK", 3),
                KnobDouble(values, "Speed", 1.0)),
            values => string.Format(
                CultureInfo.InvariantCulture,
                """
                new VectorSearch
                {{
                    TopK = {0},
                    Speed = {1:0.#},
                }};
                """,
                KnobInt(values, "TopK", 3),
                KnobDouble(values, "Speed", 1.0)));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "256-dim semantic embedding & cosine similarity map",
                    "Real hashed word + trigram embeddings projected onto a deterministic stress-minimized 2D vector space of 32 help-center documents across Billing, Accounts, Shipping, and Security. Click any dot in the scatter plot, any result row, or Next query to run a live search.",
                    _ => new VectorSearchHeroShowcase(),
                    """
                    new VectorSearch
                    {
                        TopK = 3,
                        OnResultsChanged = (query, results) => Log(query, results),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom corpus & reduced-motion poster",
                    "Index any custom Documents and Queries list; under Reduced motion the query embedding, search ring, similarity rays, and Top-K scores render immediately.",
                    _ => new VectorSearch
                    {
                        Title = "Arc Docs Vector Index",
                        TopK = 3,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Queries = ["spring animation curve", "oklch dark theme contrast"],
                        Documents =
                        [
                            new("Spring Physics Guide", "Motion", "spring damping curve linear animation"),
                            new("Reduced Motion Policy", "Motion", "motion off reduced poster accessibility"),
                            new("OKLCH Color Tokens", "Theming", "oklch contrast dark light theme palette"),
                            new("Surface Elevation", "Theming", "shadow border surface dark mode"),
                            new("NativeAOT Deployment", "Runtime", "aot trimming reflection zero sourcegen"),
                            new("Retained DrawingSurface", "Runtime", "displaylist canvas zero rebuild performance"),
                        ],
                    },
                    """
                    new VectorSearch
                    {
                        Title = "Arc Docs Vector Index",
                        TopK = 3,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Queries = ["spring animation curve", "oklch dark theme contrast"],
                        Documents = customDocs,
                    };
                    """),
            ],
            [
                new("Documents", "IReadOnlyList<VectorSearchDocument>?", "DefaultDocuments (32)", "Corpus indexed into 256-dim cosine vectors and 2D clusters."),
                new("Queries", "IReadOnlyList<string>?", "DefaultQueries (3)", "Preset questions cycled through automatically."),
                new("TopK", "int", "3", "Number of nearest neighbors highlighted (1–5)."),
                new("Search(query)", "method", "—", "Embeds and animates any custom natural-language query immediately."),
                new("ResultsChanged / OnResultsChanged", "event / Action", "null", "Notifies listeners with ranked cosine-similarity hits."),
            ]);
    }

    // ---- Interactive Hero Wrappers & Helpers --------------------------------------------------

    private static void PaintEdgeLifecycle(DrawingContext ctx, Rect bounds, float phase, IllustrationPalette pal)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float cy = bounds.Y + h * 0.5f;
        float[] xs = [bounds.X + w * 0.14f, bounds.X + w * 0.38f, bounds.X + w * 0.62f, bounds.X + w * 0.86f];
        ctx.DrawLine(new Point(xs[0], cy), new Point(xs[^1], cy), pal.BorderStrong, new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round));

        float px = xs[0] + (xs[^1] - xs[0]) * phase;
        ctx.FillCircle(new Point(px, cy), 10f, Oklch.WithAlpha(pal.Accent, 0.18));
        ctx.FillCircle(new Point(px, cy), 5f, pal.Accent);

        for (int i = 0; i < xs.Length; i++)
        {
            var rr = new RoundRect(new Rect(xs[i] - 34f, cy - 22f, 68f, 44f), 12f);
            bool active = MathF.Abs(px - xs[i]) < 42f;
            ctx.FillRoundRect(rr, active ? pal.AccentSubtle : pal.Surface);
            ctx.StrokeRoundRect(rr, active ? pal.Accent : pal.BorderStrong, new Stroke(active ? 1.75f : 1f));
            ctx.FillCircle(new Point(xs[i], cy), 4.5f, active ? pal.Accent : pal.Secondary);
        }
    }

    private sealed partial class DataFlowHeroShowcase : Component
    {
        private readonly State<string> _profile = new("balanced");

        protected override Node Build()
        {
            (double eps, double ratio) = _profile.Value switch
            {
                "peak" => (48.0, 0.22),
                "strict" => (18.0, 0.45),
                _ => (18.0, 0.14),
            };

            return new Div
            {
                Class = "flex w-full max-w-[880px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _profile.Value,
                        ValueChanged = v => _profile.Value = v,
                        Options = [new("balanced", "Standard (18/s)"), new("peak", "Peak launch (48/s)"), new("strict", "Strict filter (45%)")],
                    },
                    new DataFlow
                    {
                        EventsPerSecond = eps,
                        FilterRatio = ratio,
                    },
                ],
            };
        }
    }

    private sealed partial class MultiRegionHeroShowcase : Component
    {
        private readonly State<bool> _auto = new(true);
        private readonly State<string> _primary = new("us-east-1");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[880px] flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between text-xs",
                        Children =
                        [
                            new UIText($"Active primary database: {_primary.Value}") { Class = "font-mono text-secondary" },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _auto.Value = !_auto.Value,
                                Children = [new UIText(_auto.Value ? "Mode: Automatic" : "Mode: Manual drill")],
                            },
                        ],
                    },
                    new MultiRegionFailover
                    {
                        IsAutomatic = _auto.Value,
                        PrimaryRegionChanged = r =>
                        {
                            _primary.Value = r;
                            Toasts?.Show("Primary database promoted", r, ToastTone.Success, 1600);
                        },
                    },
                ],
            };
        }
    }

    private sealed partial class PaymentFlowHeroShowcase : Component
    {
        private readonly State<string> _amt = new("42");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            decimal amount = _amt.Value switch
            {
                "19" => 19.00m,
                "299" => 299.00m,
                _ => 42.00m,
            };

            return new Div
            {
                Class = "flex w-full max-w-[880px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _amt.Value,
                        ValueChanged = v => _amt.Value = v,
                        Options = [new("19", "$19 Starter"), new("42", "$42 Pro"), new("299", "$299 Team")],
                    },
                    new PaymentFlow
                    {
                        Amount = amount,
                        Currency = "USD",
                        MerchantName = "Northwind",
                        OnPaymentCompleted = (outcome, balance) =>
                            Toasts?.Show(
                                outcome == PaymentOutcome.Approved ? "Payment approved" : "Payment declined",
                                $"Balance ${balance:N2}",
                                outcome == PaymentOutcome.Approved ? ToastTone.Success : ToastTone.Danger,
                                1600),
                    },
                ],
            };
        }
    }

    private sealed partial class VectorSearchHeroShowcase : Component
    {
        private readonly State<string> _topK = new("3");

        protected override Node Build()
        {
            int k = int.TryParse(_topK.Value, out int v) ? v : 3;
            return new Div
            {
                Class = "flex w-full max-w-[880px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _topK.Value,
                        ValueChanged = s => _topK.Value = s,
                        Options = [new("1", "Top 1"), new("3", "Top 3"), new("5", "Top 5")],
                    },
                    new VectorSearch { TopK = k },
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
