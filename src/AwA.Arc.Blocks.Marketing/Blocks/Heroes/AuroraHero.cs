using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.GradientMesh;
using AwAUI;
using AwAUI.UI;
using ArcGradientMesh = AwA.Arc.GradientMesh.GradientMesh;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An incoming issue row routed in the triage window of <see cref="AuroraHero"/>.</summary>
public sealed record AuroraTriageItem(string Id, string Title, string Team, string Priority, bool Routed = false);

/// <summary>
/// Full-bleed hero over an animated <see cref="ArcGradientMesh"/> aurora backdrop with headline, CTAs,
/// and a glass product triage window routing live incoming issues to teams.
/// </summary>
public sealed partial class AuroraHero : Component
{
    private static readonly GradientMeshPoint[] AuroraPoints =
    [
        new(Color.Parse("#0EA5E9"), 0.18, 0.25, 0.72, "Cyan"),
        new(Color.Parse("#6366F1"), 0.52, 0.18, 0.68, "Indigo"),
        new(Color.Parse("#10B981"), 0.84, 0.36, 0.64, "Emerald"),
        new(Color.Parse("#8B5CF6"), 0.65, 0.82, 0.62, "Violet"),
    ];

    private readonly State<List<AuroraTriageItem>> _issues = new(() =>
    [
        new("ARC-841", "NativeAOT trim warning in custom chart tooltip", "Runtime", "High", true),
        new("ARC-842", "Add keyboard shortcut hint to pricing calculator", "Design", "Medium", false),
        new("ARC-843", "Webhook signature mismatch on rotated secret", "Platform", "Urgent", false),
        new("ARC-844", "Dark theme hairline contrast on secondary cards", "Design", "Low", true),
    ]);
    private readonly State<bool> _ambient = new(true);
    private readonly State<string> _announcement = new("");

    public string Eyebrow { get; set; } = "INTRODUCING ARC TRIAGE";
    public string Headline { get; set; } = "Route every issue before your team wakes up";
    public string Subheadline { get; set; } = "Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var issues = _issues.Value;
        bool ambient = _ambient.Value;

        int routedCount = 0;
        var rows = new NodeList();
        for (int i = 0; i < issues.Count; i++)
        {
            var item = issues[i];
            if (item.Routed) routedCount++;
            string capturedId = item.Id;
            BadgeVariant prioVariant = item.Priority switch
            {
                "Urgent" => BadgeVariant.Danger,
                "High" => BadgeVariant.Warning,
                _ => BadgeVariant.Secondary,
            };

            rows.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface/90 px-3 py-2.5 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Span { Class = "font-mono text-[11px] text-muted shrink-0", Children = [new UIText(item.Id)] },
                            new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(item.Title)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Badge { Variant = prioVariant, Children = [new UIText(item.Priority)] },
                            new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(item.Team)] },
                            new Button
                            {
                                Variant = item.Routed ? ButtonVariant.Ghost : ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => ToggleRoute(capturedId),
                                Children = [new UIText(item.Routed ? "Routed ✓" : "Route")],
                            },
                        ],
                    },
                ],
            });
        }

        var triageWindow = new Div
        {
            Class = "arc-mkt-glass relative rounded-surface border p-4 flex flex-col gap-3 shadow-floating",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-border-subtle",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Inbox, "size-4 text-accent"),
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Live triage queue")] },
                                new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(routedCount.ToString(CultureInfo.InvariantCulture) + " / " + issues.Count.ToString(CultureInfo.InvariantCulture) + " routed")] },
                            ],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => RouteAll(),
                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5"), new UIText("Auto-route all")],
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = rows },
            ],
        };

        var meshBg = new ArcGradientMesh
        {
            Mode = GradientMeshMode.Background,
            BaseColor = Color.Parse("#0B1120"),
            Points = AuroraPoints,
            IsAnimated = ambient,
            Grain = 0.08,
            Width = 960f,
            Height = 520f,
            Class = "absolute inset-0 w-full h-full opacity-35",
        };

        var heroContent = new Div
        {
            Class = "relative z-10 p-6 sm:p-8 flex flex-col gap-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText(Eyebrow)] },
                        new Switch
                        {
                            Checked = ambient,
                            Label = "Aurora motion",
                            CheckedChanged = v => _ambient.Value = v,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-3 max-w-2xl",
                    Children =
                    [
                        new Div { Class = "text-3xl sm:text-4xl font-bold tracking-tight text-foreground leading-tight", Children = [new UIText(Headline)] },
                        new Div { Class = "text-sm sm:text-base text-secondary leading-relaxed", Children = [new UIText(Subheadline)] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-3",
                    Children =
                    [
                        new Button
                        {
                            Variant = ButtonVariant.Primary,
                            OnClick = _ => RouteAll(),
                            Children = [new UIText("Start free trial"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => ResetQueue(),
                            Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-4"), new UIText("Replay queue")],
                        },
                    ],
                },
                triageWindow,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Shell(
            "arc-block-hero-aurora",
            Class,
            Rest,
            [
                new Div
                {
                    Class = "relative overflow-hidden min-h-[460px]",
                    Children = [meshBg, heroContent],
                },
            ]);
    }

    private void ToggleRoute(string id)
    {
        var cur = _issues.Peek();
        var next = new List<AuroraTriageItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++)
        {
            var item = cur[i];
            if (item.Id == id)
            {
                bool routed = !item.Routed;
                next.Add(item with { Routed = routed });
                _announcement.Value = (routed ? "Routed " : "Unrouted ") + item.Id + " to " + item.Team;
            }
            else
            {
                next.Add(item);
            }
        }
        _issues.Value = next;
    }

    private void RouteAll()
    {
        var cur = _issues.Peek();
        var next = new List<AuroraTriageItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++) next.Add(cur[i] with { Routed = true });
        _issues.Value = next;
        _announcement.Value = "All incoming issues routed to owning teams.";
    }

    private void ResetQueue()
    {
        var cur = _issues.Peek();
        var next = new List<AuroraTriageItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++) next.Add(cur[i] with { Routed = i == 0 });
        _issues.Value = next;
        _announcement.Value = "Reset triage queue.";
    }
}
