using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Asymmetric bento grid of feature cards (varying spans) each containing a compact live visual
/// (sparkline, status chips, metrics, security badge) and interactive highlight selection.
/// </summary>
public sealed partial class FeatureBento : Component
{
    private static readonly double[] LatencyTrend = [18, 16, 15, 14, 13.4, 12.8, 11.9, 11.2, 10.6, 9.8];
    private static readonly double[] BuildThroughput = [42, 48, 55, 61, 69, 78, 86, 94];

    private readonly State<string> _activeTile = new("runtime");

    public string Heading { get; set; } = "Built for teams who sweat the details";
    public string Subheading { get; set; } = "Click any bento card to inspect its live telemetry and architectural guarantees.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string active = _activeTile.Value;

        // Tile 1 (Wide 2-col): Sub-12ms frame budget + Sparkline
        var runtimeTile = BentoCard(
            "runtime",
            "md:col-span-2",
            active == "runtime",
            ArcIcons.Zap,
            "Sub-12ms frame budget",
            "Incremental layout diffing and NativeAOT compilation keep every interaction locked at 120Hz.",
            new Div
            {
                Class = "mt-2 rounded-control border border-border-subtle bg-surface p-3 flex flex-wrap items-center justify-between gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[11px] uppercase tracking-wider text-muted", Children = [new UIText("p95 frame time")] },
                            new Span { Class = "text-2xl font-semibold tabular-nums text-foreground", Children = [new UIText("9.8 ms")] },
                            new Span { Class = "text-xs font-medium text-success", Children = [new UIText("-45% vs reflection UI")] },
                        ],
                    },
                    new Sparkline { Values = LatencyTrend, Width = 180f, Height = 46f, ShowArea = true, ShowEndDot = true },
                ],
            });

        // Tile 2 (1-col): Security & AOT badge
        var securityTile = BentoCard(
            "security",
            "md:col-span-1",
            active == "security",
            ArcIcons.ShieldCheck,
            "Zero-reflection AOT",
            "Verified trim-safe assemblies with deterministic builds and strict nullability.",
            new Div
            {
                Class = "mt-2 flex flex-wrap gap-1.5",
                Children =
                [
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("IsAotCompatible")] },
                    new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("IsTrimmable")] },
                    new Badge { Variant = BadgeVariant.Outline, Children = [new UIText("0 warnings")] },
                ],
            });

        // Tile 3 (1-col): Live deployment status chips
        var deployTile = BentoCard(
            "deploy",
            "md:col-span-1",
            active == "deploy",
            ArcIcons.Globe,
            "Multi-region ready",
            "Semantic tokens and RTL-safe spacing scale across every desktop and web target.",
            new Div
            {
                Class = "mt-2 flex flex-col gap-2",
                Children =
                [
                    StatusRow("macOS arm64", "Healthy", BadgeVariant.Success),
                    StatusRow("Windows x64", "Healthy", BadgeVariant.Success),
                    StatusRow("Linux Wayland", "Healthy", BadgeVariant.Accent),
                ],
            });

        // Tile 4 (Wide 2-col): Tokenized theming + throughput sparkline
        var tokensTile = BentoCard(
            "tokens",
            "md:col-span-2",
            active == "tokens",
            ArcIcons.Palette,
            "Semantic design tokens",
            "Switch light, dark, and brand palettes on the fly with compiled Tailwind v4 utilities.",
            new Div
            {
                Class = "mt-2 rounded-control border border-border-subtle bg-surface p-3 flex flex-wrap items-center justify-between gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-[11px] uppercase tracking-wider text-muted", Children = [new UIText("Block adoption index")] },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new AnimatedCounter { Value = 145, Suffix = " blocks", Class = "text-xl font-semibold text-foreground" },
                                    new Badge { Variant = BadgeVariant.Success, Children = [new UIText("+37 marketing")] },
                                ],
                            },
                        ],
                    },
                    new Sparkline { Values = BuildThroughput, Width = 180f, Height = 44f, ShowArea = true },
                ],
            });

        string detailCaption = active switch
        {
            "security" => "Zero runtime reflection guarantees full IL linker stripping and predictable binary sizes.",
            "deploy" => "Shared C# component trees target native GPU backends and browser canvases identically.",
            "tokens" => "Every surface, border, and series color resolves through --arc-* custom properties.",
            _ => "State<T> signals re-render only affected subtrees, keeping complex screens locked at 120fps.",
        };

        return BlockParts.Shell(
            "arc-block-feature-bento",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Bento Grid")] }, ArcIcons.LayoutGrid),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 md:grid-cols-3 gap-4",
                            Children = [runtimeTile, securityTile, deployTile, tokensTile],
                        },
                        new Div
                        {
                            Class = "rounded-control border border-border-subtle bg-surface-muted/40 px-4 py-2.5 text-xs text-secondary flex items-center gap-2",
                            Children = [BlockParts.Glyph(ArcIcons.Info, "size-3.5 text-accent shrink-0"), new UIText(detailCaption)],
                        },
                    ],
                },
            ]);
    }

    private Div BentoCard(string id, string spanClass, bool selected, AwAUI.Svg.SvgDocument icon, string title, string desc, Node visual) => new()
    {
        Class = BlockParts.Cn(
            "arc-mkt-card rounded-panel border p-5 flex flex-col justify-between gap-3 cursor-pointer",
            spanClass,
            selected ? "border-accent bg-accent-subtle/20 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
        OnClick = _ => _activeTile.Value = id,
        Children =
        [
            new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-8 items-center justify-center rounded-control border border-border bg-surface text-accent",
                                Children = [BlockParts.Glyph(icon, "size-4")],
                            },
                            selected
                                ? new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Selected")] }
                                : new Span(),
                        ],
                    },
                    new Div { Class = "text-base font-semibold tracking-tight text-foreground mt-1", Children = [new UIText(title)] },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(desc)] },
                ],
            },
            visual,
        ],
    };

    private static Div StatusRow(string label, string status, BadgeVariant variant) => new()
    {
        Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface px-3 py-1.5 text-xs",
        Children =
        [
            new Span { Class = "font-medium text-foreground", Children = [new UIText(label)] },
            new Badge { Variant = variant, ShowDot = true, Children = [new UIText(status)] },
        ],
    };
}
