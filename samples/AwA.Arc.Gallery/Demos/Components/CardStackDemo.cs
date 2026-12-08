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
/// Dedicated 1:1 ArcGallery showcase for <see cref="CardStack"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// Mirrors official <c>TKCode.Arc.Gallery/Demos/Media/CardStack</c> (Shortlist, CustomActions, ProductReview, Compact).
/// </summary>
public static partial class CardStackDemo
{
    public sealed record Destination(string Id, string Name, string Country, string Note, int Scene)
    {
        public string Details => $"{Country} · {Note}";
    }

    public sealed record ProductListing(string Id, string Name, string CategoryPrice, string SubmittedBy);

    public static readonly IReadOnlyList<Destination> Destinations =
    [
        new("lisbon", "Lisbon", "Portugal", "Tiled streets, trams and late dinners.", 2),
        new("kyoto", "Kyoto", "Japan", "Temples, gardens and quiet mornings.", 5),
        new("oaxaca", "Oaxaca", "Mexico", "Markets, mezcal and mountain light.", 0),
        new("tbilisi", "Tbilisi", "Georgia", "Sulphur baths and balconies.", 4),
        new("hobart", "Hobart", "Australia", "Harbour walks and wild coast.", 3),
        new("bergen", "Bergen", "Norway", "Fjords on the doorstep.", 1),
    ];

    public static readonly IReadOnlyList<CardStackItem> DestinationItems = BuildDestinationItems();

    public static readonly IReadOnlyList<CardStackItem> CandidateItems =
    [
        new("ada", "Ada Lovelace", "Senior engineer · 9 years · Remote"),
        new("grace", "Grace Hopper", "Principal compiler architect · 12 years · Hybrid"),
        new("alan", "Alan Turing", "Staff systems researcher · 8 years · Remote"),
    ];

    public static readonly IReadOnlyList<ProductListing> Listings =
    [
        new("trail-runner", "Trail Runner 2", "Northwind · Footwear · $129.00", "Submitted by Mia Chen on 2026-10-18"),
        new("rain-shell", "Harbor Rain Shell", "Cascadia · Outerwear · $218.00", "Submitted by Noah Patel on 2026-10-19"),
        new("field-jacket", "Ridge Field Jacket", "Alder · Apparel · $184.00", "Submitted by Elena Park on 2026-10-20"),
    ];

    public static readonly IReadOnlyList<CardStackItem> ListingItems = BuildListingItems();

    private static CardStackItem[] BuildDestinationItems()
    {
        var arr = new CardStackItem[Destinations.Count];
        for (int i = 0; i < Destinations.Count; i++)
        {
            var d = Destinations[i];
            arr[i] = new CardStackItem(d.Id, d.Name, d.Details, Badge: d.Scene.ToString(CultureInfo.InvariantCulture));
        }
        return arr;
    }

    private static CardStackItem[] BuildListingItems()
    {
        var arr = new CardStackItem[Listings.Count];
        for (int i = 0; i < Listings.Count; i++)
        {
            var l = Listings[i];
            arr[i] = new CardStackItem(l.Id, l.Name, l.CategoryPrice, Badge: l.SubmittedBy);
        }
        return arr;
    }

#pragma warning disable CA2255 // Intentional module initializer for isolated Gallery demo registration
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("card-stack", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Shortlist",
                "Drag or flick the top card left or right, click the action buttons, or focus the deck and press ← / → and Backspace / Ctrl+Z. Underneath cards rise, scale, and un-darken continuously as the top card leaves.",
                _ => new ShortlistDemo(),
                """
                new CardStack
                {
                    Label = "Destinations",
                    LeftLabel = "Pass",
                    RightLabel = "Keep",
                    LeftOutcome = "skipped",
                    RightOutcome = "shortlisted",
                    Items = destinationItems,
                    ItemTemplate = item => BuildDestinationCard(item),
                    OnDecided = (item, decision) => Log($"{item.Title}: {(decision == CardDecision.Right ? "shortlisted" : "skipped")}"),
                    OnDecisionUndone = (item, _) => Log($"{item.Title}: restored"),
                    OnReset = () => Log("All cards are back in the stack."),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Custom actions & empty state",
                "Tailor LeftLabel and RightLabel to domain verbs such as \"Not now\" and \"Interview\", and provide EmptyContentBuilder to wire a custom post-review screen back to Reset.",
                _ => new CustomActionsDemo(),
                """
                new CardStack
                {
                    Label = "Candidates",
                    LeftLabel = "Not now",
                    RightLabel = "Interview",
                    Items = candidateItems,
                    ItemTemplate = item => new Div
                    {
                        Class = "flex h-full flex-col items-center justify-center gap-3.5 p-6 text-center",
                        Children =
                        [
                            new Avatar { Name = item.Title, Size = ControlSize.Large, Class = "size-16 text-lg" },
                            new Text(item.Title) { Class = "text-[18px] font-medium text-foreground" },
                            new Text(item.Subtitle ?? "") { Class = "text-[14px] text-secondary" },
                        ],
                    },
                    EmptyContentBuilder = reset => BuildCustomEmptyState(reset),
                };
                """),
            new ComponentDemoSection(
                "Product listing review",
                "Official merchandising approval layout: fixed-height product cards with Reject / Undo / Approve controls and past-tense announcements.",
                _ => new ProductReviewDemo(),
                """
                new CardStack
                {
                    Label = "Listings awaiting review",
                    LeftLabel = "Reject",
                    RightLabel = "Approve",
                    LeftOutcome = "rejected",
                    RightOutcome = "approved",
                    Items = listingItems,
                    ItemTemplate = item => BuildProductCard(item),
                };
                """),
            new ComponentDemoSection(
                "Compact & narrow responsive deck",
                "CardStack adapts to its own column width: below 416px cards shorten to 280px, and below 360px the Undo button collapses to an icon-only control so all three actions stay on one row.",
                _ => new CompactColumnDemo(),
                """
                new Div
                {
                    Class = "w-[320px] max-w-full",
                    Children = [new CardStack { Label = "Destinations", Items = destinationItems, ItemTemplate = BuildDestinationCard }],
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<CardStackItem>", "[]", "Ordered deck of cards. Changing the item ID sequence restarts the stack cleanly."),
            new("ItemTemplate", "Func<CardStackItem, Node>?", "null", "Custom card face renderer filling the 320×304 card surface; falls back to Title/Subtitle/Badge/Content."),
            new("LeftLabel / RightLabel", "string", "\"Pass\" / \"Keep\"", "Labels on the decision buttons and the corner drag stamps."),
            new("LeftOutcome / RightOutcome", "string?", "null", "Past-tense words used in polite screen-reader announcements (e.g. \"skipped\", \"shortlisted\")."),
            new("Label", "string", "\"Cards\"", "Accessible group name of the focusable card-stack stage."),
            new("LabelSelector", "Func<CardStackItem, string>?", "null", "Returns the short card name for accessible labels and announcements."),
            new("ShowControls", "bool", "true", "Renders the Neutral Left, Quiet Undo, and Primary Right button row beneath the stage."),
            new("EmptyTitle", "string", "\"All cards reviewed\"", "Default heading shown once every card has been decided."),
            new("EmptyContent / EmptyContentBuilder", "Node? / Func<Action, Node>?", "null", "Replaces the default empty state; EmptyContentBuilder receives the stack's Reset action."),
            new("CardHeight", "double?", "304 (280 compact)", "Optional explicit card height in logical pixels; stage reserves +24px for peeking cards behind."),
            new("CurrentIndex / CanUndo", "int / bool", "0 / false", "Read-only index of the current top card and whether a decision can be undone."),
            new("Decide / Undo / Reset", "methods", "—", "Imperative APIs that throw, restore from exit vector, or deal cards back deepest-first."),
            new("OnDecided / OnDecisionUndone / OnReset", "Action<...>?", "null", "Lifecycle callbacks invoked uniformly for drag, flick, button, keyboard, and code actions."),
        ],
        Guidance: "Use CardStack for focused one-by-one triage where each item deserves deliberate attention—shortlisting destinations, screening candidates, or approving product listings. Pair clear action verbs (Reject / Approve) with past-tense outcomes so screen-reader announcements read naturally.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "CardStack",
        [
            new PlaygroundKnob("LeftLabel", PlaygroundKnobKind.Text, "Pass", Group: "Labels"),
            new PlaygroundKnob("RightLabel", PlaygroundKnobKind.Text, "Keep", Group: "Labels"),
            new PlaygroundKnob("EmptyTitle", PlaygroundKnobKind.Text, "All cards reviewed", Group: "Labels"),
            new PlaygroundKnob("ShowControls", PlaygroundKnobKind.Switch, true, Group: "Layout"),
            new PlaygroundKnob("NarrowColumn", PlaygroundKnobKind.Switch, false, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            string left = knobs.TryGetValue("LeftLabel", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "Pass" : "Pass";
            string right = knobs.TryGetValue("RightLabel", out var rv) ? Convert.ToString(rv, CultureInfo.InvariantCulture) ?? "Keep" : "Keep";
            string emptyTitle = knobs.TryGetValue("EmptyTitle", out var ev) ? Convert.ToString(ev, CultureInfo.InvariantCulture) ?? "All cards reviewed" : "All cards reviewed";
            bool showControls = !knobs.TryGetValue("ShowControls", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            bool narrow = knobs.TryGetValue("NarrowColumn", out var nc) && Convert.ToBoolean(nc, CultureInfo.InvariantCulture);

            return new ShortlistDemo
            {
                LeftLabel = string.IsNullOrWhiteSpace(left) ? "Pass" : left,
                RightLabel = string.IsNullOrWhiteSpace(right) ? "Keep" : right,
                EmptyTitle = string.IsNullOrWhiteSpace(emptyTitle) ? "All cards reviewed" : emptyTitle,
                ShowControls = showControls,
                NarrowColumn = narrow,
            };
        },
        knobs =>
        {
            string left = knobs.TryGetValue("LeftLabel", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "Pass" : "Pass";
            string right = knobs.TryGetValue("RightLabel", out var rv) ? Convert.ToString(rv, CultureInfo.InvariantCulture) ?? "Keep" : "Keep";
            string emptyTitle = knobs.TryGetValue("EmptyTitle", out var ev) ? Convert.ToString(ev, CultureInfo.InvariantCulture) ?? "All cards reviewed" : "All cards reviewed";
            bool showControls = !knobs.TryGetValue("ShowControls", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);

            return string.Create(
                CultureInfo.InvariantCulture,
                $"<CardStack Label=\"Destinations\" LeftLabel=\"{left}\" RightLabel=\"{right}\" EmptyTitle=\"{emptyTitle}\" ShowControls=\"{(showControls ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string left = knobs.TryGetValue("LeftLabel", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "Pass" : "Pass";
            string right = knobs.TryGetValue("RightLabel", out var rv) ? Convert.ToString(rv, CultureInfo.InvariantCulture) ?? "Keep" : "Keep";
            string emptyTitle = knobs.TryGetValue("EmptyTitle", out var ev) ? Convert.ToString(ev, CultureInfo.InvariantCulture) ?? "All cards reviewed" : "All cards reviewed";
            bool showControls = !knobs.TryGetValue("ShowControls", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);

            return $$"""
                new CardStack
                {
                    Label = "Destinations",
                    LeftLabel = "{{left}}",
                    RightLabel = "{{right}}",
                    EmptyTitle = "{{emptyTitle}}",
                    ShowControls = {{(showControls ? "true" : "false")}},
                    Items = CardStackDemo.DestinationItems,
                    ItemTemplate = CardStackDemo.BuildDestinationCard,
                };
                """;
        });

    public static Node BuildDestinationCard(CardStackItem item)
    {
        int scene = int.TryParse(item.Badge, NumberStyles.Integer, CultureInfo.InvariantCulture, out int s) ? s : 0;
        return new Div
        {
            Class = "flex h-full w-full flex-col",
            Children =
            [
                new Div
                {
                    Class = "relative min-h-0 flex-1 w-full overflow-hidden",
                    Children = [new MediaArtSurface { Scene = scene }],
                },
                new Div
                {
                    Class = "flex shrink-0 flex-col gap-1 px-5 pt-4 pb-5",
                    Children =
                    [
                        new UIText(item.Title) { Class = "text-[18px] font-medium leading-snug text-foreground" },
                        new UIText(item.Subtitle ?? "") { Class = "text-[14px] leading-snug text-secondary" },
                    ],
                },
            ],
        };
    }

    public static Node BuildProductCard(CardStackItem item)
    {
        return new Div
        {
            Class = "flex h-full w-full flex-col gap-3 p-5",
            Children =
            [
                new Div
                {
                    Class = "flex h-[120px] w-full shrink-0 items-center justify-center rounded-[10px] bg-surface-muted",
                    Children = [new AwAUI.UI.Svg(ArcIcons.Package) { Class = "size-12 text-muted pointer-events-none" }],
                },
                new UIText(item.Title) { Class = "text-[18px] font-medium leading-snug text-foreground" },
                new UIText(item.Subtitle ?? "") { Class = "text-[14px] leading-snug text-secondary" },
                new UIText(item.Badge ?? "") { Class = "text-[13px] leading-snug text-muted" },
            ],
        };
    }

    /// <summary>Hero Shortlist demo (1:1 port of official <c>Shortlist.axaml</c>).</summary>
    public sealed partial class ShortlistDemo : Component
    {
        private readonly State<string> _log = new("Drag a card, or focus the stack and press ← / →.");

        public string LeftLabel { get; set; } = "Pass";
        public string RightLabel { get; set; } = "Keep";
        public string EmptyTitle { get; set; } = "All cards reviewed";
        public bool ShowControls { get; set; } = true;
        public bool NarrowColumn { get; set; }

        protected override Node Build()
        {
            var stack = new CardStack
            {
                Label = "Destinations",
                LeftLabel = LeftLabel,
                RightLabel = RightLabel,
                LeftOutcome = "skipped",
                RightOutcome = "shortlisted",
                EmptyTitle = EmptyTitle,
                ShowControls = ShowControls,
                Items = DestinationItems,
                ItemTemplate = BuildDestinationCard,
                OnDecided = (item, decision) =>
                    _log.Value = $"{item.Title}: {(decision == CardDecision.Right ? "shortlisted" : "skipped")}",
                OnDecisionUndone = (item, _) =>
                    _log.Value = $"{item.Title}: restored",
                OnReset = () =>
                    _log.Value = "All cards are back in the stack.",
            };

            return new Div
            {
                Class = NarrowColumn
                    ? "mx-auto flex w-[320px] max-w-full flex-col items-center gap-4"
                    : "flex w-full flex-col items-center gap-4",
                Children =
                [
                    stack,
                    new UIText(_log.Value)
                    {
                        Class = "text-center font-mono text-[13px] text-secondary",
                    },
                ],
            };
        }
    }

    /// <summary>Custom actions and custom empty state demo (1:1 port of official <c>CustomActions.axaml</c>).</summary>
    public sealed partial class CustomActionsDemo : Component
    {
        protected override Node Build()
        {
            return new CardStack
            {
                Label = "Candidates",
                LeftLabel = "Not now",
                RightLabel = "Interview",
                Items = CandidateItems,
                ItemTemplate = static item => new Div
                {
                    Class = "flex h-full w-full flex-col items-center justify-center gap-3.5 p-6 text-center",
                    Children =
                    [
                        new Avatar { Name = item.Title, Size = ControlSize.Large, Class = "size-16 text-lg" },
                        new UIText(item.Title) { Class = "text-[18px] font-medium text-foreground" },
                        new UIText(item.Subtitle ?? "") { Class = "text-[14px] text-secondary" },
                    ],
                },
                EmptyContentBuilder = static reset => new Div
                {
                    Class = "flex flex-col items-center justify-center gap-3 text-center",
                    Children =
                    [
                        new AwAUI.UI.Svg(ArcIcons.Check) { Class = "size-7 text-success pointer-events-none" },
                        new UIText("Every candidate has a decision") { Class = "text-base font-medium text-foreground" },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => reset(),
                            Children = [new UIText("Review again")],
                        },
                    ],
                },
            };
        }
    }

    /// <summary>Product listing review demo (1:1 port of official <c>ProductReview.webp</c>).</summary>
    public sealed partial class ProductReviewDemo : Component
    {
        private readonly State<string> _status = new("Drag a listing, or focus the deck and press the arrow keys.");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[560px] flex-col gap-4",
                Children =
                [
                    new UIText("New listings to review") { Class = "text-base font-medium text-foreground" },
                    new CardStack
                    {
                        Label = "Listings awaiting review",
                        LeftLabel = "Reject",
                        RightLabel = "Approve",
                        LeftOutcome = "rejected",
                        RightOutcome = "approved",
                        Items = ListingItems,
                        ItemTemplate = BuildProductCard,
                        OnDecided = (item, d) => _status.Value = $"{item.Title} {(d == CardDecision.Right ? "approved" : "rejected")}.",
                        OnDecisionUndone = (item, _) => _status.Value = $"{item.Title} returned to queue.",
                        OnReset = () => _status.Value = "All listings returned to queue.",
                    },
                    new UIText(_status.Value) { Class = "text-center text-[13px] text-secondary" },
                ],
            };
        }
    }

    /// <summary>Narrow 320px column showcasing responsive compact height and icon-only Undo button.</summary>
    public sealed partial class CompactColumnDemo : Component
    {
        protected override Node Build()
        {
            return new Div
            {
                Class = "mx-auto flex w-[320px] max-w-full flex-col items-center rounded-panel border border-border-subtle bg-surface-muted/40 p-4",
                Children =
                [
                    new CardStack
                    {
                        Label = "Compact destinations",
                        Items = DestinationItems,
                        ItemTemplate = BuildDestinationCard,
                    },
                ],
            };
        }
    }

    /// <summary>
    /// 1:1 AwAUI <see cref="DrawingSurface"/> port of official <c>TKCode.Arc.Gallery.Pages.MediaArt</c>:
    /// sky gradient, glowing sun, three sine-wave mountain ridges, and rippled lake for crisp offline card art.
    /// </summary>
    public sealed partial class MediaArtSurface : Component
    {
        private static readonly Color[][] s_palettes =
        [
            [Hex(0x1E3A5F), Hex(0xF6A96B), Hex(0xFFE2B8), Hex(0x5B5F8A), Hex(0x3E4A6E), Hex(0x1B2A3A), Hex(0x2C4A6B)],
            [Hex(0x5BA8D9), Hex(0xEAF6FF), Hex(0xFFF6D6), Hex(0x8DB5A4), Hex(0x4E7D6B), Hex(0x244538), Hex(0x4D8DB0)],
            [Hex(0xF29F58), Hex(0xF7D39B), Hex(0xFFF3D1), Hex(0xD07A4E), Hex(0xA4512F), Hex(0x5E2A1A), Hex(0xB9673F)],
            [Hex(0x3BA8D8), Hex(0xC2F1EA), Hex(0xFFFFFF), Hex(0x5FB3A6), Hex(0x2A8C80), Hex(0x0E4F4A), Hex(0x2F9DB0)],
            [Hex(0x2B1466), Hex(0xF05D8E), Hex(0xFFD8E6), Hex(0x7A3E9D), Hex(0x4B2A80), Hex(0x1F0F3D), Hex(0x5A2C7E)],
            [Hex(0xA9D3B5), Hex(0xF7F1DE), Hex(0xFFFBEA), Hex(0x8DB87A), Hex(0x55804A), Hex(0x26452A), Hex(0x6E9F86)],
        ];

        private static readonly float[] s_ridgeHeights = [0.52f, 0.62f, 0.74f];
        private static readonly float[] s_ridgeWaves = [0.08f, 0.06f, 0.05f];

        public int Scene { get; set; }

        protected override Node Build()
        {
            int scene = Scene;
            return new DrawingSurface(ctx => PaintLandscape(ctx.DrawingContext, ctx.ContentBox, scene))
            {
                Class = "block h-full w-full pointer-events-none",
            };
        }

        private static void PaintLandscape(DrawingContext dc, Rect bounds, int scene)
        {
            float w = bounds.Width;
            float h = bounds.Height;
            if (w <= 1f || h <= 1f) return;

            var p = s_palettes[((scene % s_palettes.Length) + s_palettes.Length) % s_palettes.Length];

            // 1. Sky gradient
            var skyBrush = new LinearGradientBrush(
                new Point(bounds.X, bounds.Y),
                new Point(bounds.X, bounds.Y + h * 0.72f),
                [new GradientStop(0f, p[0]), new GradientStop(1f, p[1])]);
            dc.FillRect(bounds, skyBrush);

            // 2. Sun + radial halo glow
            var sunCenter = new Point(bounds.X + w * (0.62f + (scene % 3) * 0.08f), bounds.Y + h * 0.36f);
            float radius = MathF.Min(w, h) * 0.09f;
            float glowR = radius * 3.2f;
            var glowBrush = new RadialGradientBrush(
                sunCenter,
                glowR,
                [
                    new GradientStop(0f, new Color(p[2].R, p[2].G, p[2].B, 150f / 255f)),
                    new GradientStop(1f, new Color(p[2].R, p[2].G, p[2].B, 0f)),
                ]);
            dc.FillCircle(sunCenter, glowR, glowBrush);
            dc.FillCircle(sunCenter, radius, p[2]);

            // 3. Three layered sine mountain ridges
            const int steps = 24;
            for (int layer = 0; layer < 3; layer++)
            {
                var pb = new PathBuilder();
                float baseY = bounds.Y + h * s_ridgeHeights[layer];
                float amp = h * s_ridgeWaves[layer];
                float phase = scene * 1.7f + layer * 2.1f;
                pb.MoveTo(bounds.X, bounds.Y + h);
                for (int i = 0; i <= steps; i++)
                {
                    float x = bounds.X + w * i / steps;
                    float t = (float)i / steps * MathF.PI * 2f;
                    float y = baseY - amp * (0.6f * MathF.Sin(t * (1.2f + layer * 0.35f) + phase) + 0.4f * MathF.Sin(t * 2.7f + phase * 1.3f));
                    pb.LineTo(x, y);
                }
                pb.LineTo(bounds.X + w, bounds.Y + h);
                pb.Close();
                dc.FillPath(pb.ToPath(), p[3 + layer]);
            }

            // 4. Lake gradient + soft white ripples
            float lakeTop = bounds.Y + h * 0.82f;
            float lakeH = bounds.Y + h - lakeTop;
            var lakeBrush = new LinearGradientBrush(
                new Point(bounds.X, lakeTop),
                new Point(bounds.X, bounds.Y + h),
                [new GradientStop(0f, p[6]), new GradientStop(1f, p[5])]);
            dc.FillRect(new Rect(bounds.X, lakeTop, w, lakeH), lakeBrush);

            var rippleColor = new Color(1f, 1f, 1f, 70f / 255f);
            var rippleStroke = new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round);
            for (int i = 0; i < 4; i++)
            {
                float y = lakeTop + lakeH * (0.25f + i * 0.18f);
                float inset = w * (0.18f + 0.06f * ((i + scene) % 3));
                dc.DrawLine(new Point(bounds.X + inset, y), new Point(bounds.X + w - inset * 1.4f, y), rippleColor, rippleStroke);
            }
        }

        private static Color Hex(uint rgb)
            => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
