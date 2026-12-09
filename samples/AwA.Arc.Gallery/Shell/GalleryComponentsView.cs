using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's /components Atlas view (GalleryComponentsView + GalleryAtlas):
/// category tabs with live match counts, a filter SearchField, and a responsive multi-column grid of
/// category cards whose clickable component tiles open the corresponding component page.
/// </summary>
public sealed partial class GalleryComponentsView : Component
{
    private static readonly string[] s_tabs = ["All", "Core", "Inputs", "Overlays", "Data & Media", "Applications", "Special", "Blocks & Mobile"];

    private readonly State<string> _tab = new("All");
    private readonly State<string> _query = new("");

    public Action<GalleryRoute>? OnNavigate { get; set; }

    protected override Node Build()
    {
        string activeTab = _tab.Value;
        string query = _query.Value.Trim();

        // Build tab strip with live match counts (just like ArcGallery's GalleryComponentsView)
        var tabOptions = new SegmentedOption[s_tabs.Length];
        for (int i = 0; i < s_tabs.Length; i++)
        {
            string name = s_tabs[i];
            int count = CountForTab(name, query);
            tabOptions[i] = new SegmentedOption(name, $"{name} ({count})");
        }

        var controlsBar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = tabOptions,
                    Value = activeTab,
                    ValueChanged = v => _tab.Value = v,
                },
                new Div
                {
                    Class = "w-full sm:w-[320px]",
                    Children =
                    [
                        new SearchField
                        {
                            Size = ControlSize.Small,
                            Placeholder = "Filter components...",
                            Value = _query.Value,
                            ValueChanged = v => _query.Value = v,
                        },
                    ],
                },
            ],
        };

        // Build Atlas category cards
        var cards = new NodeList();
        foreach (var cat in GalleryCatalog.Categories)
        {
            if (activeTab != "All" && !string.Equals(cat.AtlasGroup, activeTab, StringComparison.Ordinal))
            {
                continue;
            }

            var matching = cat.Entries.Where(e => Matches(e, query)).ToList();
            if (matching.Count == 0)
            {
                continue;
            }

            var tiles = new NodeList();
            foreach (var entry in matching)
            {
                var captured = entry;
                var tile = new UIButton
                {
                    Class = "inline-flex items-center rounded-[10px] border border-border-subtle bg-surface-muted/70 px-3 py-1.5 text-[13px] text-secondary hover:border-border-strong hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                    OnClick = _ => OnNavigate?.Invoke(GalleryRoute.ForComponent(captured.Slug)),
                    Children = [new UIText(captured.Title)],
                };
                tile.Attributes["type"] = "button";
                tile.Attributes["title"] = captured.Summary;
                tiles.Add(tile);
            }

            cards.Add(new Div
            {
                Class = "flex flex-col gap-3 rounded-[22px] border border-border-subtle bg-surface p-4 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(cat.Title) { Class = "text-sm font-medium text-foreground" },
                            new UIText(matching.Count.ToString(CultureInfo.InvariantCulture)) { Class = "font-mono text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap gap-1.5",
                        Children = tiles,
                    },
                ],
            });
        }

        Node atlasBody = cards.Count > 0
            ? new Div
            {
                Class = "grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4 items-start",
                Children = cards,
            }
            : new EmptyState
            {
                Icon = ArcIcons.Search,
                Title = "No components match",
                Description = $"No entries matched \"{query}\" in the {activeTab} tab.",
                ActionLabel = "Clear filter",
                OnAction = () =>
                {
                    _query.Value = "";
                    _tab.Value = "All";
                },
            };

        return new Div
        {
            Class = "relative flex-1 min-h-0 w-full overflow-y-auto overscroll-contain bg-background",
            Children =
            [
                new Div
                {
                    Class = "mx-auto flex w-full max-w-[1160px] flex-col gap-6 px-6 pt-10 pb-20",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                new UIText("Components") { Class = "text-[40px] font-semibold tracking-tight leading-none text-foreground" },
                                new UIText($"Browse all {GalleryCatalog.TotalComponentCount} implemented AwA.Arc components across {GalleryCatalog.Categories.Count} sidebar groups.")
                                {
                                    Class = "max-w-[640px] text-[15px] text-secondary",
                                },
                            ],
                        },
                        controlsBar,
                        atlasBody,
                    ],
                },
            ],
        };
    }

    private static int CountForTab(string tab, string query)
    {
        int count = 0;
        foreach (var cat in GalleryCatalog.Categories)
        {
            if (tab != "All" && !string.Equals(cat.AtlasGroup, tab, StringComparison.Ordinal))
            {
                continue;
            }
            foreach (var e in cat.Entries)
            {
                if (Matches(e, query)) count++;
            }
        }
        return count;
    }

    private static bool Matches(GalleryEntry entry, string query) =>
        query.Length == 0
        || entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || entry.ClassName.Contains(query, StringComparison.OrdinalIgnoreCase)
        || entry.CategoryTitle.Contains(query, StringComparison.OrdinalIgnoreCase);
}
