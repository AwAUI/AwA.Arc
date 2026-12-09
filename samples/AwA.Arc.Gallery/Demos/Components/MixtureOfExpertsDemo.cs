using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class MixtureOfExpertsDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "MixtureOfExperts",
            new SpecialDemoItem(
                "MixtureOfExperts",
                "Animated sparse Mixture-of-Experts explainer with Top-K gating router, capacity enforcement, cubic Bézier merge curves, arc-length packet trails, hover/pin inspection, and proportional load balance bar.",
                static () => new MixtureOfExpertsDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="MixtureOfExperts"/> recreating all 5 official demos:
/// Routing, Code model, Route log, Narrow, and Reduced motion.
/// </summary>
public sealed partial class MixtureOfExpertsDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Routing", "The default story: eight experts, fifteen tokens, Top 2. Point at or click any token or expert to freeze the story on its route or load."),
        ("Code model", "Five experts of a 96B code model at Top 1 with capacity factor 1.25. \" total\" and \" return\" omit scores and receive deterministic FNV-1a synthesized scores."),
        ("Route log", "Non-looping card with infinite capacity and Series3 / Series4 choice colors, streaming each routed token into an external live log with a Route again button."),
        ("Narrow", "Under 568 px the stage switches to a top-to-bottom vertical band with compact icon tiles; under 480 px card padding tightens and the active-parameters readout wraps."),
        ("Reduced motion", "Under reduced motion the card opens on the completed summary; Route again steps through the tokens cleanly in place without packet travel and stops."),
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
            btn.Attributes["data-slot"] = $"moe-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new MixtureOfExpertsCodeModelView { Key = "moe-tab-code-model" },
            2 => new MixtureOfExpertsRouteLogView { Key = "moe-tab-route-log" },
            3 => new MixtureOfExpertsNarrowView { Key = "moe-tab-narrow" },
            4 => new MixtureOfExpertsReducedMotionView { Key = "moe-tab-reduced" },
            _ => new MixtureOfExpertsRoutingView { Key = "moe-tab-routing" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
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
                    Class = "max-w-[600px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Routing.axaml</c>: default 8-expert, 15-token Top-2 story at MaxWidth 760.</summary>
internal sealed partial class MixtureOfExpertsRoutingView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:760px;",
        Children = [new MixtureOfExperts()],
    };
}

/// <summary>Official <c>CodeModel.axaml</c>: 5-expert code model, Top 1, 96B/4B/7.5B parameters, capacity factor 1.25.</summary>
internal sealed partial class MixtureOfExpertsCodeModelView : Component
{
    private static readonly IReadOnlyList<MixtureOfExpertsExpert> s_experts =
    [
        new("Keywords", "Reserved words such as if, for and return.", ArcIcons.Code),
        new("Names", "Variables, functions and types.", ArcIcons.Hash),
        new("Literals", "Numbers and quoted strings.", ArcIcons.Quote),
        new("Operators", "Arithmetic, comparison and assignment.", ArcIcons.Equal),
        new("Punctuation", "Brackets, commas and semicolons.", ArcIcons.Terminal),
    ];

    private static readonly IReadOnlyList<MixtureOfExpertsToken> s_tokens =
    [
        new("for", [62, 12, 3, 4, 6]),
        new("(", [5, 3, 2, 9, 70]),
        new("item", [8, 66, 4, 3, 2]),
        new(" in", [48, 21, 2, 9, 3]),
        new(" cart", [4, 71, 6, 2, 3]),
        new(")", [3, 2, 2, 8, 74]),
        new(" total"),
        new(" +=", [3, 5, 2, 68, 9]),
        new(" 0.5", [2, 6, 59, 12, 3]),
        new(";", [2, 2, 3, 6, 77]),
        new(" return"),
    ];

    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:760px;",
        Children =
        [
            new MixtureOfExperts
            {
                Title = "Routing in a code model",
                TopK = 1,
                Parameters = MixtureOfExpertsParameters.Parse("96, 4, 7.5"),
                CapacityFactor = 1.25,
                Experts = s_experts,
                Tokens = s_tokens,
            },
        ],
    };
}

/// <summary>Official <c>RouteLog.axaml</c> / <c>RouteLog.axaml.cs</c>: non-looping, Series3/Series4, live route log.</summary>
internal sealed partial class MixtureOfExpertsRouteLogView : Component
{
    private static readonly string[] s_expertNames = MixtureOfExpertsSamples.CreateExperts().Select(x => x.Name).ToArray();

    private readonly Queue<string> _lines = new();
    private readonly State<string> _logText = new("Waiting for the first token…");
    private readonly State<int> _topK = new(2);
    private readonly State<double> _activeB = new(30.0);
    private MixtureOfExperts? _card;

    private void OnRouted(MixtureOfExpertsTokenRoute e)
    {
        var choices = e.Experts.Select((expert, rank) => e.IsDropped(expert)
            ? $"{s_expertNames[expert]} (full)"
            : $"{s_expertNames[expert]} {Math.Round(e.Weights[rank] * 100).ToString(CultureInfo.InvariantCulture)}%");
        _lines.Enqueue($"{e.Index + 1,2}. {e.Token.Trim()} → {string.Join(", ", choices)}");
        while (_lines.Count > 5)
        {
            _lines.Dequeue();
        }
        _logText.Value = string.Join(Environment.NewLine, _lines);
    }

    private void OnTopKChanged(int k)
    {
        _topK.Value = k;
        _activeB.Value = MixtureOfExpertsParameters.Default.Active(k);
    }

    private void OnRestartClick()
    {
        _lines.Clear();
        _logText.Value = "Waiting for the first token…";
        _card?.Restart();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        int k = _topK.Value;
        string activeStr = MixtureOfExpertsParameters.FormatBillions(_activeB.Value);

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Style = "max-width:760px;",
            Children =
            [
                new MixtureOfExperts
                {
                    IsLooping = false,
                    CapacityFactor = double.PositiveInfinity,
                    FirstChoiceColor = tokens.Series3,
                    SecondChoiceColor = tokens.Series4,
                    OnRouted = OnRouted,
                    OnTopKChanged = OnTopKChanged,
                    OnReady = card => _card = card,
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Routes so far") { Class = "text-sm font-medium text-foreground" },
                                new Div
                                {
                                    Class = "flex items-center gap-3",
                                    Children =
                                    [
                                        new UIText(FormattableString.Invariant($"Top {k}")) { Class = "text-xs text-secondary" },
                                        new UIText(FormattableString.Invariant($"{activeStr}B active")) { Class = "text-xs text-secondary tabular-nums" },
                                        new ArcButton
                                        {
                                            Variant = ButtonVariant.Secondary,
                                            Size = ControlSize.Small,
                                            OnClick = _ => OnRestartClick(),
                                            Children = [new UIText("Route again")],
                                        },
                                    ],
                                },
                            ],
                        },
                        new UIText(_logText.Value)
                        {
                            Class = "font-mono text-xs text-secondary whitespace-pre-wrap",
                            Style = "line-height:18px;",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c>: 360 px centered card showing top-to-bottom stage and compact header.</summary>
internal sealed partial class MixtureOfExpertsNarrowView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto",
        Style = "width:360px;",
        Children =
        [
            new MixtureOfExperts
            {
                CardWidthHint = 360f,
            },
        ],
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c>: Reduced motion opens on summary; Route again steps without travel.</summary>
internal sealed partial class MixtureOfExpertsReducedMotionView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:760px;",
        Children =
        [
            new MixtureOfExperts
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
        ],
    };
}
