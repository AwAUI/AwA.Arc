using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class FeedbackMorphDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "FeedbackMorph",
            new SpecialDemoItem(
                "FeedbackMorph",
                "A feedback button that springs open into a small form with mood faces and a note, then folds into a thank-you pill, all in one shape.",
                static () => new FeedbackMorphDemoShowcase()));
    }
}

/// <summary>
/// Official ArcGallery showcase for <see cref="FeedbackMorph"/>: recreates the official <c>Preview</c>
/// release-notes stage with direction and result switches, plus interactive <c>Anchors &amp; Moods</c>
/// and <c>Reduced motion</c> tabs.
/// </summary>
public sealed partial class FeedbackMorphDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A release note with the feedback button above or below it. Switch which way the panel grows (down from top, up from bottom) and whether the simulated 1.1 s send succeeds or fails."),
        ("Anchors & Moods", "Anchor the morphing shape to Start, Center, or End, or pass a custom three-face mood scale with per-mood note prompts."),
        ("Reduced motion", "Under reduced motion the morph keeps the full feedback workflow while swapping faces with a crisp 150 ms crossfade — no spring bounce, blur, scale, stagger, or nudge."),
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
            btn.Attributes["data-slot"] = $"feedback-morph-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new FeedbackMorphAnchorsView { Key = "fm-tab-anchors" },
            2 => new FeedbackMorphPreviewView { Key = "fm-tab-reduced", MotionLevelOverride = ArcMotionLevel.Reduced },
            _ => new FeedbackMorphPreviewView { Key = "fm-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 490px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-1",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> release-notes stage.</summary>
internal sealed partial class FeedbackMorphPreviewView : Component
{
    private static readonly SegmentedOption[] s_directionOptions =
    [
        new("down", "Opens down"),
        new("up", "Opens up"),
    ];

    private static readonly SegmentedOption[] s_resultOptions =
    [
        new("ok", "Send succeeds"),
        new("fail", "Send fails"),
    ];

    private readonly State<string> _direction = new("down");
    private readonly State<string> _result = new("ok");
    private FeedbackMorph? _morph;

    public ArcMotionLevel? MotionLevelOverride { get; set; }

    private async Task HandleSimulatedSubmit(FeedbackMorphSubmission _, CancellationToken cancellation)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(1100), cancellation);
        if (string.Equals(_result.Peek(), "fail", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The sample send failed on purpose.");
        }
    }

    protected override Node Build()
    {
        bool up = string.Equals(_direction.Value, "up", StringComparison.Ordinal);

        var releaseNotes = new Div
        {
            Class = "flex flex-col justify-center h-full",
            Style = "padding: 76px 24px; gap: 12px;",
            Children =
            [
                new UIText("Release notes now group fixes by area")
                {
                    Class = "text-foreground font-medium",
                    Style = "max-width: 404px; font-size: 20px; line-height: 22px; letter-spacing: -0.6px;",
                },
                new UIText("Each release lists its changes under the part of the product they touch, so you can skip straight to the screens you use every day.")
                {
                    Class = "text-secondary",
                    Style = "max-width: 460px; font-size: 13px; line-height: 18px;",
                },
                new UIText("Older notes keep their original order. Switch to the flat list from the menu at the top if you prefer it.")
                {
                    Class = "text-secondary",
                    Style = "max-width: 460px; font-size: 13px; line-height: 18px;",
                },
            ],
        };

        var morphHost = new Div
        {
            Class = "flex justify-center w-full pointer-events-none",
            Style = up
                ? "position: absolute; left: 0; right: 0; bottom: 16px;"
                : "position: absolute; left: 0; right: 0; top: 16px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-auto",
                    Children =
                    [
                        new FeedbackMorph
                        {
                            Title = "How do release notes read?",
                            Side = up ? FeedbackMorphSide.Top : FeedbackMorphSide.Bottom,
                            Align = FeedbackMorphAlign.Center,
                            MotionLevelOverride = MotionLevelOverride,
                            SubmitHandler = HandleSimulatedSubmit,
                            OnReady = m => _morph = m,
                        },
                    ],
                },
            ],
        };

        var card = new Div
        {
            Class = "relative w-full border border-border bg-surface overflow-hidden",
            Style = "height: 400px; border-radius: 24px;",
            Children = [releaseNotes, morphHost],
        };

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 12px;",
            Children =
            [
                new ArcSegmentedControl
                {
                    Options = s_directionOptions,
                    Value = _direction.Value,
                    ValueChanged = v =>
                    {
                        _morph?.Close();
                        _direction.Value = v;
                    },
                    Size = ControlSize.Small,
                },
                new ArcSegmentedControl
                {
                    Options = s_resultOptions,
                    Value = _result.Value,
                    ValueChanged = v => _result.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col w-full items-stretch",
            Style = "max-width: 720px; gap: 16px;",
            Children = [card, controls],
        };
    }
}

/// <summary>Interactive anchor alignment and custom 3-mood scale demo from official <c>en-US.md</c>.</summary>
internal sealed partial class FeedbackMorphAnchorsView : Component
{
    private static readonly SegmentedOption[] s_alignOptions =
    [
        new("start", "Start"),
        new("center", "Center"),
        new("end", "End"),
    ];

    private static readonly IReadOnlyList<FeedbackMood> s_articleMoods =
    [
        new("no", "Not really", 1, "What were you looking for?"),
        new("some", "Somewhat", 2, "What was missing?"),
        new("yes", "Yes", 3, "Anything we should add?"),
    ];

    private readonly State<string> _align = new("start");
    private readonly State<string> _lastSubmission = new("Submit feedback to inspect payload.");
    private FeedbackMorph? _morph;

    protected override Node Build()
    {
        var align = _align.Value switch
        {
            "center" => FeedbackMorphAlign.Center,
            "end" => FeedbackMorphAlign.End,
            _ => FeedbackMorphAlign.Start,
        };

        string justify = align switch
        {
            FeedbackMorphAlign.Start => "justify-start",
            FeedbackMorphAlign.End => "justify-end",
            _ => "justify-center",
        };

        var stage = new Div
        {
            Class = "relative w-full border border-border bg-surface overflow-hidden p-5 flex flex-col justify-between",
            Style = "height: 360px; border-radius: 24px;",
            Children =
            [
                new Div
                {
                    Class = TailwindMerge.Cn("flex w-full", justify),
                    Children =
                    [
                        new FeedbackMorph
                        {
                            Label = "Rate this page",
                            Title = "Did this article help?",
                            Align = align,
                            Side = FeedbackMorphSide.Bottom,
                            Moods = s_articleMoods,
                            OnSubmitted = sub =>
                            {
                                string moodPart = sub.Mood ?? "none";
                                string msgPart = string.IsNullOrEmpty(sub.Message) ? "(no note)" : $"\"{sub.Message}\"";
                                _lastSubmission.Value = $"Submitted: mood={moodPart}, message={msgPart}";
                            },
                            OnReady = m => _morph = m,
                        },
                    ],
                },
                new UIText(_lastSubmission.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col w-full items-center",
            Style = "max-width: 720px; gap: 14px;",
            Children =
            [
                stage,
                new ArcSegmentedControl
                {
                    Options = s_alignOptions,
                    Value = _align.Value,
                    ValueChanged = v =>
                    {
                        _morph?.Close();
                        _align.Value = v;
                    },
                    Size = ControlSize.Small,
                },
            ],
        };
    }
}
