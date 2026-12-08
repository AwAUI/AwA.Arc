using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic color tone for a <see cref="TimelineItem"/>.</summary>
public enum TimelineTone
{
    Default,
    Accent,
    Success,
    Warning,
    Danger
}

/// <summary>Single event entry in a <see cref="Timeline"/>.</summary>
public sealed record TimelineItem(
    string Title,
    string? Description = null,
    string? Timestamp = null,
    TimelineTone Tone = TimelineTone.Default,
    SvgDocument? Icon = null);

/// <summary>
/// Vertical activity timeline with tone-coded status markers, vertical connector rails, timestamps, and descriptions.
/// </summary>
public sealed partial class Timeline : Component
{
    public IReadOnlyList<TimelineItem> Items { get; set; } = Array.Empty<TimelineItem>();
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<TimelineItem>();
        var rows = new NodeList(items.Count);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool isLast = i == items.Count - 1;

            Node marker;
            if (item.Icon is not null)
            {
                marker = new Div
                {
                    Class = ArcParts.Cn(
                        "flex size-7 items-center justify-center rounded-pill border shrink-0",
                        IconBadgeClasses(item.Tone)),
                    Children = [ArcParts.Glyph(item.Icon, "size-3.5 pointer-events-none")],
                };
            }
            else
            {
                marker = new Div
                {
                    Class = "flex size-7 items-center justify-center shrink-0",
                    Children =
                    [
                        new Div
                        {
                            Class = ArcParts.Cn(
                                "size-2.5 rounded-pill ring-4 ring-surface",
                                DotClasses(item.Tone)),
                        },
                    ],
                };
            }

            var railChildren = new NodeList(2);
            railChildren.Add(marker);
            if (!isLast)
            {
                railChildren.Add(new Div { Class = "w-px flex-1 bg-border my-1" });
            }

            var headerChildren = new NodeList(2);
            headerChildren.Add(new UIText(item.Title)
            {
                Class = "text-sm font-medium text-foreground",
            });
            if (!string.IsNullOrEmpty(item.Timestamp))
            {
                headerChildren.Add(new UIText(item.Timestamp)
                {
                    Class = "text-xs text-muted tabular-nums shrink-0",
                });
            }

            var contentChildren = new NodeList(2);
            contentChildren.Add(new Div
            {
                Class = "flex flex-wrap items-baseline justify-between gap-2 min-h-[28px] pt-1",
                Children = headerChildren,
            });
            if (!string.IsNullOrEmpty(item.Description))
            {
                contentChildren.Add(new UIText(item.Description)
                {
                    Class = "text-sm text-secondary mt-1 leading-relaxed",
                });
            }

            var row = new Div
            {
                Class = "flex items-stretch gap-3.5",
                Children =
                [
                    new Div { Class = "flex flex-col items-center shrink-0", Children = railChildren },
                    new Div
                    {
                        Class = ArcParts.Cn("flex-1 min-w-0", isLast ? "pb-0" : "pb-6"),
                        Children = contentChildren,
                    },
                ],
            };
            row.Attributes["data-slot"] = "arc-timeline-item";
            rows.Add(row);
        }

        return ArcParts.Style(
            new Div { Children = rows },
            "arc-timeline",
            "flex flex-col",
            Class,
            Rest);
    }

    private static string DotClasses(TimelineTone tone) => tone switch
    {
        TimelineTone.Accent => "bg-accent",
        TimelineTone.Success => "bg-success",
        TimelineTone.Warning => "bg-warning",
        TimelineTone.Danger => "bg-danger",
        _ => "bg-border-strong",
    };

    private static string IconBadgeClasses(TimelineTone tone) => tone switch
    {
        TimelineTone.Accent => "border-accent/30 bg-accent-subtle text-accent",
        TimelineTone.Success => "border-success/30 bg-success-subtle text-success",
        TimelineTone.Warning => "border-warning/30 bg-warning-subtle text-warning",
        TimelineTone.Danger => "border-danger/30 bg-danger-subtle text-danger",
        _ => "border-border bg-surface-muted text-secondary",
    };
}
