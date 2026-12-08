using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A chapter step in <see cref="ScrollStory"/>.</summary>
public sealed record ScrollStoryChapter(
    string Id,
    string Eyebrow,
    string Title,
    string Body,
    string MetricLabel,
    string MetricValue,
    double[] SparkValues);

/// <summary>
/// Narrative feature walkthrough with clickable/steppable story chapters alongside
/// a pinned preview stage that switches visual content per active step.
/// </summary>
public sealed partial class ScrollStory : Component
{
    private static readonly ScrollStoryChapter[] DefaultChapters =
    [
        new("ingest", "01 · Capture", "Stream every product signal with zero schema lag", "Connect SDK events, webhook deliveries, and billing updates into one normalized stream in under five minutes.", "Events / sec", "48,200", [22, 26, 30, 35, 39, 44, 48]),
        new("model", "02 · Model", "Turn raw activity into living cohorts and funnels", "Define retention curves, seat expansion alerts, and usage forecasts declaratively without waiting on nightly ETL.", "Query p95", "42 ms", [84, 72, 63, 55, 49, 45, 42]),
        new("act", "03 · Act", "Trigger pricing prompts and customer alerts in real time", "Route high-intent accounts to sales, send spend warnings before overages hit, and measure lift in the same canvas.", "Conversion lift", "+28.4%", [12, 15, 18, 21, 24, 26, 28]),
        new("scale", "04 · Scale", "Deploy globally with deterministic audit trails", "Pin every transformation to Git, replay historical windows safely, and enforce workspace-level RBAC.", "Uptime SLA", "99.99%", [99.9, 99.95, 99.98, 99.99, 99.99, 99.99, 99.99]),
    ];

    private readonly State<int> _stepIndex = new(0);

    public string Heading { get; set; } = "From raw event to decisive action";
    public string Subheading { get; set; } = "Step through each chapter to watch the pinned preview stage adapt.";
    public IReadOnlyList<ScrollStoryChapter>? Chapters { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var chapters = Chapters is { Count: > 0 } ? Chapters : DefaultChapters;
        int idx = Math.Clamp(_stepIndex.Value, 0, chapters.Count - 1);
        var current = chapters[idx];

        var chapterCards = new NodeList();
        for (int i = 0; i < chapters.Count; i++)
        {
            var ch = chapters[i];
            bool active = i == idx;
            int captured = i;
            chapterCards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card rounded-panel border p-4 flex flex-col gap-1.5 cursor-pointer",
                    active ? "border-accent bg-accent-subtle/25 shadow-resting" : "border-border-subtle bg-surface hover:border-border-strong opacity-80"),
                OnClick = _ => _stepIndex.Value = captured,
                Children =
                [
                    new Span { Class = active ? "text-[11px] font-semibold uppercase tracking-wider text-accent" : "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText(ch.Eyebrow)] },
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(ch.Title)] },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(ch.Body)] },
                ],
            });
        }

        // Pinned preview stage
        var stage = new Div
        {
            Class = "rounded-panel border border-border bg-surface-raised p-6 flex flex-col justify-between gap-5 shadow-raised",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText(current.Eyebrow)] },
                        new Span
                        {
                            Class = "text-xs text-muted tabular-nums",
                            Children = [new UIText("Step " + (idx + 1).ToString(CultureInfo.InvariantCulture) + " of " + chapters.Count.ToString(CultureInfo.InvariantCulture))],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div { Class = "text-xl font-semibold tracking-tight text-foreground", Children = [new UIText(current.Title)] },
                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(current.Body)] },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface p-4 flex flex-col gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-baseline justify-between",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(current.MetricLabel)] },
                                new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(current.MetricValue)] },
                            ],
                        },
                        new Sparkline { Values = current.SparkValues, Width = 320f, Height = 72f, ShowArea = true, ShowEndDot = true },
                        BlockParts.ProgressBar((idx + 1) / (double)chapters.Count, "bg-accent", "h-1.5"),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-2 border-t border-border-subtle",
                    Children =
                    [
                        new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = idx == 0,
                            OnClick = _ => _stepIndex.Value = Math.Max(0, idx - 1),
                            Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Previous")],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => _stepIndex.Value = (idx + 1) % chapters.Count,
                            Children = [new UIText(idx == chapters.Count - 1 ? "Restart" : "Next step"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-scroll-story",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, null, ArcIcons.Layers),
                new Div
                {
                    Class = "p-5 grid grid-cols-1 lg:grid-cols-2 gap-6 items-start",
                    Children =
                    [
                        new Div { Class = "flex flex-col gap-3", Children = chapterCards },
                        stage,
                    ],
                },
            ]);
    }
}
