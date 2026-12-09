using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ReasoningTreeDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "ReasoningTree",
            new SpecialDemoItem(
                "ReasoningTree",
                "Interactive Tree-of-Thoughts beam search explainer with cubic-Bézier S-curve branch connectors, counting tabular score bars, dead-end pruning, illuminated winning path with leading sheen, floating hover/focus inspection tags, and narrow outline responsiveness.",
                static () => new ReasoningTreeDemoShowcase()));
    }
}

/// <summary>
/// Official 5-tab ArcGallery showcase for <see cref="ReasoningTree"/> recreating every official demo:
/// <c>ArchiveMove.axaml</c>, <c>BuildTime.axaml</c>, <c>AnswerLog.axaml</c>, <c>NarrowColumn.axaml</c>,
/// and <c>ReducedMotion.axaml</c>.
/// </summary>
public sealed partial class ReasoningTreeDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] s_tabs =
    [
        ("Archive move", "Official ArchiveMove.axaml: the built-in 21-thought story planning a 40 TB photo archive move. Beam 1 settles for Done by Sunday (0.88); beam 2 or 3 discovers Small region first (0.93)."),
        ("Build time", "Official BuildTime.axaml: custom 21-thought nightly build optimization tree where each beam width discovers a different answer — 0.84 (beam 1), 0.89 (beam 2), and 0.95 (beam 3)."),
        ("Answer log", "Official AnswerLog.axaml: thoughts without explicit scores receive deterministic FNV-1a + Mulberry32 seeded scores; switching beams or incrementing the seed logs every discovered winning path."),
        ("Narrow column", "Official NarrowColumn.axaml: in a 360 px column (< 620 px stage), the tree collapses into an indented DFS outline with rounded elbow connectors, compact header, and shortened Beam label."),
        ("Reduced motion", "Official ReducedMotion.axaml: opens directly on the finished beam-3 search with zero travel; Play, Next step, Restart, and beam switching still work cleanly in place."),
    ];

    internal static readonly IReadOnlyList<ReasoningThought> BuildTimeThoughts =
    [
        ReasoningThought.Create(
            "Cache dependencies", 0.78,
            "Restore packages and toolchains from a shared cache instead of downloading them every night.",
            [
                ReasoningThought.Create(
                    "Pin lockfiles", 0.81,
                    "Pin every lockfile so the cache key only changes when a dependency really does.",
                    [
                        ReasoningThought.Create("Weekly refresh", 0.84, "Rebuild the cache once a week and whenever a lockfile changes."),
                        ReasoningThought.Create("Per-branch caches", 0.66, "Keep one cache per release branch so hotfix builds never start cold."),
                    ]),
                ReasoningThought.Create(
                    "Warm the cache", 0.52,
                    "Run a small job before midnight that fills the cache for the nightly run.",
                    [
                        ReasoningThought.Create("Prefetch images", 0.48, "Pull the build container images onto every agent before the run starts."),
                        ReasoningThought.Create("Mirror registries", 0.57, "Serve packages from a registry mirror inside the build network."),
                    ]),
            ]),
        ReasoningThought.Create(
            "Split the tests", 0.71,
            "Run the slow integration suites on four agents in parallel instead of one.",
            [
                ReasoningThought.Create(
                    "Shard by duration", 0.77,
                    "Balance the shards by last week's timings so no agent waits on another.",
                    [
                        ReasoningThought.Create("Rebalance nightly", 0.89, "Recompute the shard plan every night from the previous run's timings."),
                        ReasoningThought.Create("Four fixed shards", 0.72, "Split the suites into four shards once and keep that plan."),
                    ]),
                ReasoningThought.Create(
                    "Shard by folder", 0.62,
                    "Give each agent a fixed set of test folders.",
                    [
                        ReasoningThought.Create("Merge small folders", 0.58, "Group the small folders so every shard runs about as long as the others."),
                        ReasoningThought.Create("Split the big folder", 0.75, "Break the one huge payments folder into four parts of its own."),
                    ]),
            ]),
        ReasoningThought.Create(
            "Build what changed", 0.66,
            "Skip the projects whose inputs did not change since the last green build.",
            [
                ReasoningThought.Create(
                    "Hash the inputs", 0.79,
                    "Hash each project's sources and settings to decide what has to be rebuilt.",
                    [
                        ReasoningThought.Create("Shared build cache", 0.95, "Share build outputs across agents so unchanged projects come straight from the cache."),
                        ReasoningThought.Create("Local cache only", 0.61, "Keep build outputs on each agent's own disk between runs."),
                    ]),
                ReasoningThought.Create(
                    "Trust timestamps", 0.35,
                    "Rebuild a project only when one of its files has a newer timestamp.",
                    [
                        ReasoningThought.Create("Touch on checkout", 0.30, "Reset every file's timestamp to its last commit time after checkout."),
                        ReasoningThought.Create("Ignore generated files", 0.41, "Leave generated sources out of the timestamp check."),
                    ]),
            ]),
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
            btn.Attributes["data-slot"] = $"reasoning-tree-demo-tab-{s_tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ReasoningTree
            {
                Key = "rt-tab-build-time",
                Question = "How do we halve the nightly build?",
                QuestionDetail = "The nightly build takes 84 minutes. How do we get it under 40 without dropping a single test suite?",
                BeamWidth = 1,
                Thoughts = BuildTimeThoughts,
            },
            2 => new ReasoningTreeAnswerLogView { Key = "rt-tab-answer-log" },
            3 => new ReasoningTree
            {
                Key = "rt-tab-narrow",
                Width = 360f,
            },
            4 => new ReasoningTree
            {
                Key = "rt-tab-reduced",
                BeamWidth = 3,
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
            _ => new ReasoningTree { Key = "rt-tab-archive-move" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 540px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-start justify-center py-1",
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

/// <summary>Official <c>AnswerLog.axaml</c> / <c>AnswerLog.axaml.cs</c> seeded-score interactive demo.</summary>
internal sealed partial class ReasoningTreeAnswerLogView : Component
{
    private static readonly IReadOnlyList<ReasoningThought> s_betaThoughts =
    [
        ReasoningThought.Create(
            "Open in week 18", null,
            "Open the beta in week 18, right after the spring release.",
            [
                ReasoningThought.Create(
                    "Invite-only start", null,
                    "Start with the 400 teams on the waitlist and open fully a week later.",
                    [
                        ReasoningThought.Create("Monday launch", null, "Send the invitations on Monday morning, when support is fully staffed.", key: "mon"),
                        ReasoningThought.Create("Thursday launch", null, "Send them on Thursday so the first feedback lands before the weekend.", key: "thu"),
                    ],
                    key: "invites"),
                ReasoningThought.Create("Open to everyone", null, "Let anyone sign up from the first day.", key: "open"),
            ],
            key: "early"),
        ReasoningThought.Create(
            "Open in week 20", null,
            "Open the beta in week 20, together with the conference talk.",
            [
                ReasoningThought.Create("Announce on stage", null, "Announce the beta during the conference keynote.", key: "talk"),
                ReasoningThought.Create("Blog post first", null, "Publish a blog post a day ahead so the talk can point to it.", key: "blog"),
            ],
            key: "mid"),
        ReasoningThought.Create("Open in week 23", null, "Open the beta in week 23, after the support team has grown.", key: "late"),
    ];

    private readonly List<string> _answers = new();
    private readonly State<int> _beamWidth = new(2);
    private readonly State<int> _seed = new(7);
    private readonly State<string> _log = new("Answers appear here as the search finds them.");
    private ReasoningTree? _tree;

    private void OnAnsweredDetail(ReasoningTreeAnsweredEventArgs e)
    {
        string path = string.Join(" → ", e.Path.Select(static t => t.Label));
        int currentSeed = _tree?.ActiveSeed ?? _seed.Peek();
        _answers.Insert(
            0,
            FormattableString.Invariant($"Beam {e.BeamWidth}, seed {currentSeed}: {e.Answer.Label} ({e.Score.ToString("0.00", CultureInfo.InvariantCulture)}) via {path}"));
        if (_answers.Count > 4)
        {
            _answers.RemoveAt(_answers.Count - 1);
        }
        _log.Value = string.Join("\n", _answers);
    }

    protected override Node Build()
    {
        int bw = _beamWidth.Value;
        int seed = _seed.Value;

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Style = "max-width: 744px;",
            Children =
            [
                new ReasoningTree
                {
                    Question = "Which week should the beta open?",
                    QuestionDetail = "Which week should the public beta of the team calendar open, given the support rota and the marketing plan?",
                    Thoughts = s_betaThoughts,
                    BeamWidth = bw,
                    Seed = seed,
                    OnReady = t => _tree = t,
                    OnBeamWidthChanged = v => _beamWidth.Value = v,
                    OnAnsweredDetail = OnAnsweredDetail,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => { _beamWidth.Value = 1; _tree?.SetBeamWidth(1); },
                            Children = [new UIText("Beam 1")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => { _beamWidth.Value = 2; _tree?.SetBeamWidth(2); },
                            Children = [new UIText("Beam 2")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => { _beamWidth.Value = 3; _tree?.SetBeamWidth(3); },
                            Children = [new UIText("Beam 3")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                int nextSeed = _seed.Peek() + 1;
                                _seed.Value = nextSeed;
                                _tree?.SetSeed(nextSeed);
                            },
                            Children = [new UIText("Next seed")],
                        },
                        new UIText(FormattableString.Invariant($"Beam width {bw} · seed {seed}"))
                        {
                            Class = "text-muted",
                            Style = "font-size: 13px; margin-left: 4px;",
                        },
                    ],
                },
                new UIText(_log.Value)
                {
                    Class = "text-secondary",
                    Style = "font-size: 13px; line-height: 20px; white-space: pre-wrap;",
                },
            ],
        };
    }
}
