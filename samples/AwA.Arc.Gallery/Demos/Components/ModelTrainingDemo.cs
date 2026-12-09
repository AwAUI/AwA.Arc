using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ModelTrainingDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "ModelTraining",
            new SpecialDemoItem(
                "ModelTraining",
                "Animated 2.5D neural network training illustration: flying batch sheets, forward signal pulses, backward error dashes, learned weight thickening, live loss descent curve with validation point, evaluation score & pass/fail mark, step bar, and hover inspection.",
                static () => new ModelTrainingDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ModelTraining"/> recreating both official demos
/// (<c>TrainingLoop.axaml</c> and <c>OwnLosses.axaml</c>) plus Compact/Narrow and Reduced motion views.
/// </summary>
public sealed partial class ModelTrainingDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Training loop", "The default 5-step story (21.45 s loop): 3-4-4-2 Cat/Dog network on 2.5D plates, 12,800 training & 1,600 holdout photos, live loss curve from 0.69 to 0.08, and 94.2% evaluation clearing the 90% target. Point at any stack or layer to slow playback and inspect."),
        ("Own losses", "Custom spam filter (4 inputs, 48,000 emails, 20 epochs, Spam vs Inbox) with explicit measured LossValues that flatten early at 0.37 and score 88.6% below the 92% target — logging every weight update live via OnIterationCompleted."),
        ("Narrow", "Under 720 px the readout panel stacks below the diagram; under 600 px the step bar switches to numbers only and captions prefix the step name; under 480 px the data stacks lift side-by-side above the network."),
        ("Reduced motion", "Under reduced motion the play button hides and the illustration opens on the completed evaluation still frame; clicking any step jumps cleanly to that step's still frame."),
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
            btn.Attributes["data-slot"] = $"model-training-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ModelTrainingOwnLossesView { Key = "mt-tab-own-losses" },
            2 => new ModelTrainingNarrowView { Key = "mt-tab-narrow" },
            3 => new ModelTrainingReducedMotionView { Key = "mt-tab-reduced" },
            _ => new ModelTrainingLoopView { Key = "mt-tab-training-loop" },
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
                    Class = "max-w-[620px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>TrainingLoop.axaml</c>: default <see cref="ModelTraining"/> illustration.</summary>
internal sealed partial class ModelTrainingLoopView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width: 904px;",
        Children = [new ModelTraining()],
    };
}

/// <summary>Official <c>OwnLosses.axaml</c> / <c>OwnLosses.axaml.cs</c>: spam filter missing its target with live loss log.</summary>
internal sealed partial class ModelTrainingOwnLossesView : Component
{
    private static readonly IReadOnlyList<string> s_classes = ["Spam", "Inbox"];
    private static readonly IReadOnlyList<double> s_losses = [1.12, 0.71, 0.52, 0.44, 0.4, 0.38, 0.37];
    private static readonly ModelTrainingLabels s_labels = new() { Unit = "emails" };

    private readonly List<string> _entries = new();
    private readonly State<string> _logText = new("The loss after each weight update is logged here.");

    private void OnIterationCompleted(ModelTrainingIterationEventArgs e)
    {
        if (e.Iteration == 1)
        {
            _entries.Clear();
        }
        _entries.Add(string.Create(CultureInfo.InvariantCulture, $"{e.Iteration}: {e.Loss:0.00}"));
        _logText.Value = string.Join("  ·  ", _entries);
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col items-center gap-4",
        Style = "max-width: 904px;",
        Children =
        [
            new ModelTraining
            {
                InputCount = 4,
                Samples = 48000,
                HeldOutSamples = 6000,
                BatchSize = 64,
                Epochs = 20,
                Accuracy = 88.6,
                Target = 92,
                ClassNames = s_classes,
                Labels = s_labels,
                LossValues = s_losses,
                OnIterationCompleted = OnIterationCompleted,
            },
            new UIText(_logText.Value)
            {
                Class = "text-center text-muted",
                Style = "font-size: 13px;",
            },
        ],
    };
}

/// <summary>Compact/narrow responsive showcase (440 px): stacked readout panel, data stacks above network, numbered step bar.</summary>
internal sealed partial class ModelTrainingNarrowView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto",
        Style = "width: 440px;",
        Children =
        [
            new ModelTraining
            {
                WidthHint = 440f,
            },
        ],
    };
}

/// <summary>Reduced motion showcase: play button hidden, opens on completed evaluation still frame, steps jump cleanly.</summary>
internal sealed partial class ModelTrainingReducedMotionView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width: 904px;",
        Children =
        [
            new ModelTraining
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
        ],
    };
}
