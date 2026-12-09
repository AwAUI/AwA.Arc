using System;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcBadge = AwA.Arc.Badge;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class StretchRefreshDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "StretchRefresh",
            new SpecialDemoItem(
                "StretchRefresh",
                "Elastic pull-to-refresh activity sheet with rubber-band stretch physics, peeling 26 px top corners, 72×3 pill stretch meter, spinning header glyph, stroke-drawn result mark, row spread, and FLIP-animated feed updates.",
                static () => new StretchRefreshDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="StretchRefresh"/> recreating all 5 official demos:
/// Preview, Custom rows, Errors, Narrow, and Reduced motion.
/// </summary>
public sealed partial class StretchRefreshDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A 376 × 368 activity card. Pull the feed down (mouse, touch, or the wheel at the top) or press the round button: the simulated backend answers after 1150 ms with 3, then 1, then 2 new entries, then none. Reset brings back the first seven entries."),
        ("Custom rows", "Your own items and row template: a deploy queue keyed by build number. The events log shows what started each refresh and what it returned."),
        ("Errors", "Every other refresh fails here: the handler throws, and the line gives way to a cross and the error label. Labels are reworded through StretchRefreshLabels; a refresh that returns nothing shows the done label."),
        ("Narrow", "A 280 px column with a lower threshold (56): the rows wrap cleanly and the line still fills to full width exactly at the threshold."),
        ("Reduced motion", "Reduced motion: the sheet still follows the pull and the rows still spread, but the line does not over-stretch or run (its segment rests mid-line and breathes in opacity while refreshing), the sheet jumps instead of springing, and new rows only fade in."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"stretch-refresh-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new StretchRefreshCustomRowsView { Key = "sr-tab-custom" },
            2 => new StretchRefreshErrorsView { Key = "sr-tab-errors" },
            3 => new StretchRefreshNarrowView { Key = "sr-tab-narrow" },
            4 => new StretchRefreshReducedMotionView { Key = "sr-tab-reduced" },
            _ => new StretchRefreshPreviewView { Key = "sr-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 500px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: 376 × 368 Northbeam activity card + Reset button.</summary>
internal sealed partial class StretchRefreshPreviewView : Component
{
    private readonly StretchRefreshSampleFeed _feed = new();
    private readonly State<int> _revision = new(0);
    private readonly StretchRefreshLabels _labels = new() { RefreshButton = StretchRefreshSamples.RefreshLabel };

    protected override void OnMount()
    {
        _feed.Changed += OnFeedChanged;
    }

    protected override void OnUnmount()
    {
        _feed.Changed -= OnFeedChanged;
    }

    private void OnFeedChanged(object? sender, EventArgs e)
    {
        if (IsMounted)
        {
            _revision.Update(v => v + 1);
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;

        return new Div
        {
            Class = "flex flex-col items-end w-full",
            Style = "max-width: 376px; gap: 12px; margin: 12px auto;",
            Children =
            [
                new StretchRefresh
                {
                    Title = StretchRefreshSamples.Title,
                    Subtitle = _feed.Subtitle,
                    ItemsSource = _feed.Items,
                    Labels = _labels,
                    RefreshHandler = _feed.RefreshAsync,
                    MaxWidth = 376f,
                    Height = 368f,
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Disabled = !_feed.IsChanged,
                    OnClick = _ => _feed.Reset(),
                    Children = [new UIText("Reset")],
                },
            ],
        };
    }
}

/// <summary>One build in the deploy queue demo (invented, matching CustomRows.axaml.cs).</summary>
public sealed record StretchRefreshDemoBuild(string Name, string Branch, string Stage);

/// <summary>Official <c>CustomRows.axaml</c> / <c>CustomRows.axaml.cs</c>: Deploy queue + Events log.</summary>
internal sealed partial class StretchRefreshCustomRowsView : Component
{
    private readonly ObservableCollection<StretchRefreshDemoBuild> _builds =
    [
        new("Build 512", "main · 4 min ago", "Queued"),
        new("Build 511", "release/2.3 · 9 min ago", "Testing"),
        new("Build 510", "main · 21 min ago", "Live"),
    ];

    private readonly ObservableCollection<string> _log = [];
    private readonly State<int> _rev = new(0);
    private int _next = 513;

    private void AddLog(string line)
    {
        _log.Insert(0, line);
        if (_log.Count > 8)
        {
            _log.RemoveAt(_log.Count - 1);
        }
        if (IsMounted)
        {
            _rev.Update(v => v + 1);
        }
    }

    protected override Node Build()
    {
        _ = _rev.Value;

        var logNodes = new NodeList(Math.Max(1, _log.Count));
        if (_log.Count == 0)
        {
            logNodes.Add(new UIText("Pull or press Refresh to see events.")
            {
                Class = "text-xs text-muted",
            });
        }
        else
        {
            for (int i = 0; i < _log.Count; i++)
            {
                logNodes.Add(new UIText(_log[i])
                {
                    Class = "text-xs text-secondary",
                    Style = "line-height: 18px;",
                });
            }
        }

        return new Div
        {
            Class = "flex flex-wrap items-start justify-center w-full",
            Style = "gap: 24px; margin: 12px 0;",
            Children =
            [
                new StretchRefresh
                {
                    Title = "Deploy queue",
                    Subtitle = $"{_builds.Count} builds waiting",
                    ItemsSource = _builds,
                    ItemKeySelector = static item => ((StretchRefreshDemoBuild)item).Name,
                    ItemTemplate = static item =>
                    {
                        var b = (StretchRefreshDemoBuild)item;
                        return new Div
                        {
                            Class = "flex flex-row items-center justify-between w-full",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col min-w-0 flex-1",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText(b.Name) { Class = "text-sm font-medium text-foreground truncate" },
                                        new UIText(b.Branch) { Class = "text-xs text-muted truncate" },
                                    ],
                                },
                                new ArcBadge
                                {
                                    Children = [new UIText(b.Stage)],
                                },
                            ],
                        };
                    },
                    RefreshHandler = async ct =>
                    {
                        await Task.Delay(900, ct);
                        _builds.Insert(0, new StretchRefreshDemoBuild($"Build {_next++}", "main · just now", "Queued"));
                        if (IsMounted) _rev.Update(v => v + 1);
                        return "1 new build";
                    },
                    OnRefreshStarted = e => AddLog($"Started by {e.Trigger}"),
                    OnRefreshCompletedDetail = e => AddLog(e.IsFailed ? "Failed" : $"Result: {e.ResultText}"),
                    Width = 340f,
                    Height = 340f,
                },
                new Div
                {
                    Class = "flex flex-col",
                    Style = "width: 200px; gap: 6px;",
                    Children =
                    [
                        new UIText("Events") { Class = "text-sm font-medium text-foreground" },
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 4px;",
                            Children = logNodes,
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Errors.axaml</c> / <c>Errors.axaml.cs</c>: alternating error/success with custom labels.</summary>
internal sealed partial class StretchRefreshErrorsView : Component
{
    private static readonly string[] s_items =
    [
        "Weekly digest is ready",
        "Your export finished",
        "Two seats were added to the team",
        "Password changed on a new device",
    ];

    private static readonly StretchRefreshLabels s_labels = new()
    {
        PullHint = "Pull to check mail",
        ReleaseHint = "Let go to check",
        Refreshing = "Checking",
        Done = "No new mail",
        Error = "Mail server unreachable",
        RefreshButton = "Check mail",
    };

    private readonly State<string> _subtitle = new("Last checked 3 min ago");
    private int _attempt;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex items-center justify-center w-full",
            Style = "margin: 12px 0;",
            Children =
            [
                new StretchRefresh
                {
                    Title = "Inbox",
                    Subtitle = _subtitle.Value,
                    ItemsSource = s_items,
                    Labels = s_labels,
                    RefreshHandler = async ct =>
                    {
                        await Task.Delay(800, ct);
                        if (_attempt++ % 2 == 0)
                        {
                            throw new InvalidOperationException("The mail server did not answer.");
                        }
                        if (IsMounted) _subtitle.Value = "Last checked just now";
                        return null;
                    },
                    Width = 340f,
                    Height = 320f,
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c> / <c>Narrow.axaml.cs</c>: 280 × 360 column with Threshold = 56.</summary>
internal sealed partial class StretchRefreshNarrowView : Component
{
    private readonly StretchRefreshSampleFeed _feed = new();
    private readonly State<int> _rev = new(0);

    protected override void OnMount() => _feed.Changed += OnFeedChanged;
    protected override void OnUnmount() => _feed.Changed -= OnFeedChanged;

    private void OnFeedChanged(object? sender, EventArgs e)
    {
        if (IsMounted) _rev.Update(v => v + 1);
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        return new Div
        {
            Class = "flex items-center justify-center w-full",
            Style = "margin: 12px 0;",
            Children =
            [
                new StretchRefresh
                {
                    Title = StretchRefreshSamples.Title,
                    Subtitle = _feed.Subtitle,
                    ItemsSource = _feed.Items,
                    Threshold = 56f,
                    RefreshHandler = _feed.RefreshAsync,
                    Width = 280f,
                    Height = 360f,
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c> / <c>ReducedMotion.axaml.cs</c>: MotionLevelOverride = Reduced.</summary>
internal sealed partial class StretchRefreshReducedMotionView : Component
{
    private readonly StretchRefreshSampleFeed _feed = new();
    private readonly State<int> _rev = new(0);

    protected override void OnMount() => _feed.Changed += OnFeedChanged;
    protected override void OnUnmount() => _feed.Changed -= OnFeedChanged;

    private void OnFeedChanged(object? sender, EventArgs e)
    {
        if (IsMounted) _rev.Update(v => v + 1);
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        return new Div
        {
            Class = "flex items-center justify-center w-full",
            Style = "margin: 12px 0;",
            Children =
            [
                new StretchRefresh
                {
                    Title = StretchRefreshSamples.Title,
                    Subtitle = _feed.Subtitle,
                    ItemsSource = _feed.Items,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    RefreshHandler = _feed.RefreshAsync,
                    MaxWidth = 376f,
                    Height = 368f,
                },
            ],
        };
    }
}
