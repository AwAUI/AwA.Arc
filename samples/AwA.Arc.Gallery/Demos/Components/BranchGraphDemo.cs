using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class BranchGraphDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "BranchGraph",
            new SpecialDemoItem(
                "BranchGraph",
                "Interactive git pull request commit graph with dynamic lanes, S-curve Bezier branch/merge paths, lifted card flight choreography, OKLab hash rewrite flash, branch ref pills, and floating commit detail inspection.",
                static () => new BranchGraphDemoShowcase()));
    }
}

/// <summary>
/// Official ArcGallery showcase for <see cref="BranchGraph"/> recreating <c>PullRequest.axaml</c> and
/// <c>MergePreview.axaml</c>, plus a Reduced motion preview tab.
/// </summary>
public sealed partial class BranchGraphDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] s_tabs =
    [
        ("Pull request", "Official PullRequest.axaml: with no commits given, previews the sample #317 Search filters pull request (3 branches, lane reuse after fix/currency merges) and cycles Before → Rebase → Merge → Squash."),
        ("Merge preview", "Official MergePreview.axaml: a merge preview for a code review screen (#1024 Article search) with four commits, two lanes, extended commit bodies, diff stats, and AutoPlay disabled."),
        ("Reduced motion", "Under Reduced motion, every commit renders immediately with no first-load sweep, no autoplay cycle, and instant strategy switching and commit inspection."),
    ];

    private static readonly IReadOnlyList<BranchGraphCommit> s_mergePreviewCommits =
    [
        new("a41c0e7", "main", "Publish the help center", "Ines Duarte", "a41c0e7", "2 days ago", Additions: 512, Deletions: 0)
        {
            Files = 27,
        },
        new("6d2e9b1", "feat/search", "Index articles on save", "Ines Duarte", "6d2e9b1", "Yesterday", Additions: 186, Deletions: 11)
        {
            Body = "Each saved article is added to the search index right away.",
            Files = 6,
        },
        new("f03b58c", "main", "Upgrade to .NET 10", "Ines Duarte", "f03b58c", "3 hours ago", Additions: 9, Deletions: 9)
        {
            Parents = "a41c0e7",
            Files = 2,
        },
        new("b7a4e20", "feat/search", "Rank results by freshness", "Ines Duarte", "b7a4e20", "1 hour ago", Additions: 58, Deletions: 7)
        {
            Body = "Newer articles come first when two match equally well.",
            Files = 3,
        },
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(s_tabs.Length);
        for (int i = 0; i < s_tabs.Length; i++)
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
                Children = [new UIText(s_tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"branch-graph-demo-tab-{s_tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new BranchGraph
            {
                Key = "bg-tab-merge-preview",
                PullRequestTitle = "Article search",
                PullRequestNumber = 1024,
                SourceBranch = "feat/search",
                AutoPlay = false,
                Commits = s_mergePreviewCommits,
            },
            2 => new BranchGraph
            {
                Key = "bg-tab-reduced",
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
            _ => new BranchGraph
            {
                Key = "bg-tab-pull-request",
            },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 520px;",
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
                new UIText(s_tabs[active].Caption)
                {
                    Class = "max-w-[600px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}
