using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class GestureOnboardingDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "GestureOnboarding",
            new SpecialDemoItem(
                "GestureOnboarding",
                "Interactive gesture-teaching onboarding carousel with live 10:9 mini-interfaces (swipe to archive, press and hold to peek, double tap to like, pull to refresh), sculpted glassy hand coach, progress ring, and responsive wide/compact layouts.",
                static () => new GestureOnboardingDemoShowcase()));
    }
}

/// <summary>
/// Official ArcGallery showcase for <see cref="GestureOnboarding"/> recreating <c>Preview.axaml</c>
/// alongside interactive Compact, Custom &amp; Accent, and Motion &amp; Coach views.
/// </summary>
public sealed partial class GestureOnboardingDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Practice each gesture on the live 10:9 stage — swipe left, press and hold, double tap, and pull to refresh — or navigate with the step list and keyboard."),
        ("Compact", "Below 600 px the carousel stacks vertically with compact padding, 18 px title scale, and an expanding horizontal dot strip replacing the vertical step list."),
        ("Custom & accent", "Pass custom GestureOnboardingStep lists, toggle AutoAdvance and ShowSkip, customize AccentColor, and observe OnStepCompleted, OnSkipped, and OnCompleted callbacks."),
        ("Motion & coach", "Under Reduced motion, IsPaused, or Speed = 0, the glassy hand coach freezes in each gesture's canonical key pose while every live gesture remains fully interactive."),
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
            btn.Attributes["data-slot"] = $"gesture-onboarding-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new GestureOnboardingCompactView { Key = "go-tab-compact" },
            2 => new GestureOnboardingCustomView { Key = "go-tab-custom" },
            3 => new GestureOnboardingMotionView { Key = "go-tab-motion" },
            _ => new GestureOnboardingPreviewView { Key = "go-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 480px;",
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
                    Class = "max-w-[580px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c>: zero-config 820 px wide carousel.</summary>
internal sealed partial class GestureOnboardingPreviewView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center p-2",
        Children =
        [
            new GestureOnboarding
            {
                Class = "max-w-[820px] w-full",
            },
        ],
    };
}

/// <summary>Compact (&lt; 600 px) stacked layout with expanding dot strip.</summary>
internal sealed partial class GestureOnboardingCompactView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center p-2",
        Children =
        [
            new GestureOnboarding
            {
                Compact = true,
                Class = "w-full",
                Style = "max-width:410px;",
            },
        ],
    };
}

/// <summary>Custom steps, AccentColor swatches, AutoAdvance / ShowSkip toggles, and event log.</summary>
internal sealed partial class GestureOnboardingCustomView : Component
{
    private static readonly GestureOnboardingStep[] s_customSteps =
    [
        new("archive", GestureKind.Swipe, "Swipe to archive",
            "Drag a thread left past the mark to file it out of your inbox.",
            "Swipe the message left", "Archived", "Swipe"),
        new("refresh", GestureKind.PullToRefresh, "Pull to refresh",
            "Pull the feed downward until the ring arms, then release.",
            "Pull the feed down", "Updated", "Refresh"),
    ];

    private static readonly (string Name, Color? Color)[] s_accents =
    [
        ("Theme", null),
        ("Cobalt", Color.FromRgb(0x2E, 0x6F, 0xE8)),
        ("Emerald", Color.FromRgb(0x0F, 0x9D, 0x7A)),
        ("Coral", Color.FromRgb(0xE0, 0x53, 0x3D)),
    ];

    private readonly State<int> _accentIdx = new(1);
    private readonly State<bool> _autoAdvance = new(false);
    private readonly State<bool> _showSkip = new(true);
    private readonly State<string> _log = new("Practice a gesture or click Complete to see events.");
    private readonly List<string> _entries = new();
    private GestureOnboarding? _onboarding;

    private void Record(string entry)
    {
        _entries.Add(entry);
        if (_entries.Count > 4) _entries.RemoveAt(0);
        _log.Value = string.Join("  ·  ", _entries);
    }

    protected override Node Build()
    {
        var swatchNodes = new NodeList(s_accents.Length);
        for (int i = 0; i < s_accents.Length; i++)
        {
            int idx = i;
            bool sel = _accentIdx.Value == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-pill px-2.5 text-xs font-medium cursor-pointer border",
                    sel ? "border-foreground bg-foreground text-background" : "border-border bg-surface text-secondary hover:text-foreground"),
                OnClick = _ => _accentIdx.Value = idx,
                Children = [new UIText(s_accents[i].Name)],
            };
            btn.Attributes["type"] = "button";
            swatchNodes.Add(btn);
        }

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width:820px;",
            Children =
            [
                new GestureOnboarding
                {
                    Steps = s_customSteps,
                    AccentColor = s_accents[_accentIdx.Value].Color,
                    AutoAdvance = _autoAdvance.Value,
                    ShowSkip = _showSkip.Value,
                    Label = "Workspace gesture tour",
                    OnReady = inst => _onboarding = inst,
                    OnStepCompleted = (step, i) => Record($"StepCompleted[{i}]: {step.Id}"),
                    OnSkipped = () => Record("Skipped"),
                    OnCompleted = () => Record("Completed"),
                    OnSelectionChanged = i => Record($"SelectionChanged: {i}"),
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1.5", Children = swatchNodes },
                        new ArcSwitch
                        {
                            Label = "Auto-advance",
                            Checked = _autoAdvance.Value,
                            CheckedChanged = v => _autoAdvance.Value = v,
                        },
                        new ArcSwitch
                        {
                            Label = "Show skip",
                            Checked = _showSkip.Value,
                            CheckedChanged = v => _showSkip.Value = v,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _onboarding?.CompleteCurrentStep(),
                            Children = [new UIText("Complete step")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _onboarding?.Reset(),
                            Children = [new UIText("Reset")],
                        },
                    ],
                },
                new UIText(_log.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>Reduced motion, IsPaused, and Speed playback controls.</summary>
internal sealed partial class GestureOnboardingMotionView : Component
{
    private static readonly SegmentedOption[] s_motionOptions =
    [
        new("full", "Full"),
        new("reduced", "Reduced"),
        new("off", "Off"),
    ];

    private readonly State<string> _motionKey = new("reduced");
    private readonly State<bool> _paused = new(false);
    private readonly State<double> _speed = new(1.0);

    protected override Node Build()
    {
        var level = _motionKey.Value switch
        {
            "full" => ArcMotionLevel.Full,
            "off" => ArcMotionLevel.Off,
            _ => ArcMotionLevel.Reduced,
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width:820px;",
            Children =
            [
                new GestureOnboarding
                {
                    MotionLevel = level,
                    IsPaused = _paused.Value,
                    Speed = _speed.Value,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_motionOptions,
                            Value = _motionKey.Value,
                            ValueChanged = v => _motionKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcSwitch
                        {
                            Label = "Paused",
                            Checked = _paused.Value,
                            CheckedChanged = v => _paused.Value = v,
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Style = "width:210px;",
                            Children =
                            [
                                new UIText(FormattableString.Invariant($"Speed {_speed.Value:0.0}×"))
                                {
                                    Class = "text-xs text-secondary shrink-0",
                                    Style = "font-variant-numeric:tabular-nums;",
                                },
                                new ArcSlider
                                {
                                    Min = 0.0,
                                    Max = 2.0,
                                    Step = 0.25,
                                    Value = _speed.Value,
                                    ValueChanged = v => _speed.Value = v,
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
