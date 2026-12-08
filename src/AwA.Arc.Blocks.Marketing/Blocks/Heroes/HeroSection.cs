using System;
using System.Globalization;
using AwA.Arc.GradientMesh;
using AwAUI;
using AwAUI.UI;
using ArcGradientMesh = AwA.Arc.GradientMesh.GradientMesh;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Selectable layout variant of <see cref="HeroSection"/>.</summary>
public enum HeroSectionVariant
{
    LiveDashboard,
    WorkflowRouter,
    EditorialMesh,
}

/// <summary>
/// SaaS hero with 3 selectable variants: Live Dashboard over <see cref="ArcGradientMesh"/>,
/// Workflow Event Router graph, and Editorial Typography over mesh.
/// </summary>
public sealed partial class HeroSection : Component
{
    private static readonly double[] LiveTraffic = [310, 345, 390, 412, 468, 520, 565, 610];
    private static readonly string[] WorkflowSteps = ["Webhook Ingest", "Schema Validate", "Enrich Customer", "Route & Notify"];

    private static readonly GradientMeshPoint[] MeshPoints =
    [
        new(Color.Parse("#3B82F6"), 0.20, 0.30, 0.70, "Blue"),
        new(Color.Parse("#EC4899"), 0.78, 0.25, 0.65, "Rose"),
        new(Color.Parse("#F59E0B"), 0.55, 0.85, 0.60, "Amber"),
    ];

    private readonly State<HeroSectionVariant> _variant = new(HeroSectionVariant.LiveDashboard);
    private readonly State<int> _activeNode = new(1);

    public string Headline { get; set; } = "The interface engine for ambitious software";
    public string Subheadline { get; set; } = "Compose desktop-grade dashboards, automated workflows, and editorial launches from one shared C# token system.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var variant = _variant.Value;
        int activeNode = Math.Clamp(_activeNode.Value, 0, WorkflowSteps.Length - 1);

        var switcher = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton("Live Dashboard", variant == HeroSectionVariant.LiveDashboard, () => _variant.Value = HeroSectionVariant.LiveDashboard),
                BlockParts.PillButton("Workflow Router", variant == HeroSectionVariant.WorkflowRouter, () => _variant.Value = HeroSectionVariant.WorkflowRouter),
                BlockParts.PillButton("Editorial Mesh", variant == HeroSectionVariant.EditorialMesh, () => _variant.Value = HeroSectionVariant.EditorialMesh),
            ],
        };

        var mesh = new ArcGradientMesh
        {
            Mode = GradientMeshMode.Background,
            BaseColor = Color.Parse("#111827"),
            Points = MeshPoints,
            IsAnimated = true,
            Grain = 0.06,
            Width = 920f,
            Height = 440f,
            Class = "absolute inset-0 w-full h-full opacity-25",
        };

        Node visualStage;
        if (variant == HeroSectionVariant.WorkflowRouter)
        {
            var nodes = new NodeList();
            for (int i = 0; i < WorkflowSteps.Length; i++)
            {
                bool active = i == activeNode;
                bool passed = i < activeNode;
                int captured = i;
                nodes.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "rounded-panel border p-3.5 flex flex-col gap-1.5 cursor-pointer transition-colors",
                        active ? "border-accent bg-accent-subtle/40 shadow-resting" : passed ? "border-success/40 bg-success-subtle/30" : "border-border bg-surface/90 hover:border-border-strong"),
                    OnClick = _ => _activeNode.Value = captured,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new Span { Class = "font-mono text-[11px] text-muted", Children = [new UIText("0" + (i + 1).ToString(CultureInfo.InvariantCulture))] },
                                new Badge
                                {
                                    Variant = active ? BadgeVariant.Accent : passed ? BadgeVariant.Success : BadgeVariant.Outline,
                                    Children = [new UIText(active ? "Active" : passed ? "Done" : "Queued")],
                                },
                            ],
                        },
                        new Div { Class = "text-xs font-semibold text-foreground", Children = [new UIText(WorkflowSteps[i])] },
                    ],
                });
            }

            visualStage = new Div
            {
                Class = "arc-mkt-glass rounded-surface border p-4 flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Event Router Pipeline · order.paid")] },
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _activeNode.Value = (activeNode + 1) % WorkflowSteps.Length,
                                Children = [BlockParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText("Step event")],
                            },
                        ],
                    },
                    new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3", Children = nodes },
                ],
            };
        }
        else if (variant == HeroSectionVariant.EditorialMesh)
        {
            visualStage = new Div
            {
                Class = "arc-mkt-glass rounded-surface border p-6 flex flex-wrap items-center justify-between gap-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1 max-w-md",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-semibold uppercase tracking-[0.2em] text-accent", Children = [new UIText("EDITION 04 · 2026")] },
                            new Div { Class = "text-2xl font-semibold tracking-tight text-foreground", Children = [new UIText("Zero-compromise craft for desktop and web.")] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-6",
                        Children =
                        [
                            BlockParts.KpiTile("Blocks", "145+", "Production ready", true),
                            BlockParts.KpiTile("Startup", "38 ms", "NativeAOT", true),
                        ],
                    },
                ],
            };
        }
        else
        {
            visualStage = new Div
            {
                Class = "arc-mkt-glass rounded-surface border p-5 flex flex-col gap-4 shadow-raised",
                Children =
                [
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                        Children =
                        [
                            BlockParts.KpiTile("Active Sessions", "12,480", "+18.4%", true),
                            BlockParts.KpiTile("Conversion", "6.42%", "+1.1%", true),
                            BlockParts.KpiTile("Latency p95", "11.2 ms", "-4.6 ms", true),
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-panel border border-border-subtle bg-surface/90 p-3 flex flex-wrap items-center justify-between gap-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Live request throughput")] },
                                    new Span { Class = "text-[11px] text-muted", Children = [new UIText("Streaming across 14 edge regions")] },
                                ],
                            },
                            new Sparkline { Values = LiveTraffic, Width = 240f, Height = 52f, ShowArea = true, ShowEndDot = true },
                        ],
                    },
                ],
            };
        }

        var heroSurface = new Div
        {
            Class = "relative overflow-hidden p-6 sm:p-8 flex flex-col gap-6",
            Children =
            [
                mesh,
                new Div
                {
                    Class = "relative z-10 flex flex-col gap-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2.5 max-w-2xl",
                            Children =
                            [
                                new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("AwA.Arc Platform")] },
                                new Div { Class = "text-3xl sm:text-4xl font-bold tracking-tight text-foreground leading-tight", Children = [new UIText(Headline)] },
                                new Div { Class = "text-sm sm:text-base text-secondary leading-relaxed", Children = [new UIText(Subheadline)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-2.5",
                            Children =
                            [
                                new Button { Variant = ButtonVariant.Primary, Children = [new UIText("Get started free"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")] },
                                new Button { Variant = ButtonVariant.Secondary, Children = [BlockParts.Glyph(ArcIcons.BookOpen, "size-4"), new UIText("Read documentation")] },
                            ],
                        },
                        visualStage,
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-hero-section",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Hero section", "Switch between Live Dashboard, Workflow Router, and Editorial Mesh", switcher, ArcIcons.Sparkles),
                heroSurface,
            ]);
    }
}
