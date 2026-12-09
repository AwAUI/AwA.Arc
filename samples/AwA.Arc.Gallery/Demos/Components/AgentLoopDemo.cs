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
using ArcButton = AwA.Arc.Button;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class AgentLoopDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "AgentLoop",
            new SpecialDemoItem(
                "AgentLoop",
                "Animated explainer of the Gather context → Take action → Verify agent loop with comet trail, live tool pins, context token stack, responsive breakpoints, and playback controls.",
                static () => new AgentLoopDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="AgentLoop"/> recreating all 6 official demos:
/// Sample run, Build fix, Stopped run, Narrow, Event log, and Reduced motion.
/// </summary>
public sealed partial class AgentLoopDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Sample run", "No iterations passed: plays the built-in three-loop triage of a nightly export missing rows with Nimbus Pro 3, a retried Warehouse query, and a final pass."),
        ("Build fix", "Custom two-loop CI fix using Quill 2 Mini: reads the failing pipeline run, clears the cache key, reruns green, and notifies #builds."),
        ("Stopped run", "The last check fails, so the run ends Stopped: the ring stays neutral, the status and center show a stop mark, and the summary explains why."),
        ("Narrow", "In a 340 px column the context stack moves under the ring, the two lanes merge into one, station labels drop their icons, lower stations move to 140° / 220°, and speed wraps."),
        ("Event log", "AutoPlay and built-in controls off: external Play, Next step, Start over, and Double speed drive the loop while StationChanged and Finished append to the log."),
        ("Reduced motion", "Under reduced motion the card opens directly on its finished run; Play again and Next step still work in place without head travel or drop springs."),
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
            btn.Attributes["data-slot"] = $"agent-loop-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => BuildFixView(),
            2 => StoppedRunView(),
            3 => NarrowView(),
            4 => new AgentLoopEventLogView { Key = "al-tab-eventlog" },
            5 => ReducedMotionView(),
            _ => new AgentLoop { Key = "al-tab-sample" },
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
                    Class = "flex w-full items-center justify-center py-1",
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

    /// <summary>Official <c>BuildFix.axaml</c> two-loop CI run.</summary>
    internal static AgentLoop BuildFixView() => new()
    {
        Key = "al-tab-buildfix",
        Title = "Build fix",
        Task = "Fix the failing nightly build and tell #builds.",
        Summary = "The build cache key had changed. Clearing it fixed the build, and #builds has the details.",
        Model = new AgentLoopModel("Quill 2 Mini", ArcIcons.Sparkles),
        Iterations =
        [
            new AgentLoopIteration(
                new AgentLoopContext("Build log", "Stage 3 of 7 failed", 2900, ArcIcons.Terminal),
                [new AgentLoopCall("CI", "Read pipeline run", "Cache key changed", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
                new AgentLoopCheck(false, "Fix not applied yet")),
            new AgentLoopIteration(
                new AgentLoopContext("Pipeline file", "build.yml, 62 lines", 1700, ArcIcons.FileCode),
                [
                    new AgentLoopCall("CI", "Clear cache and rerun", "Build passed in 4m 05s", AgentLoopCallStatus.Ok, ArcIcons.GitBranch),
                    new AgentLoopCall("Chat", "Post update", "Posted in #builds", AgentLoopCallStatus.Ok, ArcIcons.MessageCircle),
                ],
                new AgentLoopCheck(true, "Build green, team told")),
        ],
    };

    /// <summary>Official <c>StoppedRun.axaml</c> two-loop flaky test run ending in Stopped.</summary>
    internal static AgentLoop StoppedRunView() => new()
    {
        Key = "al-tab-stopped",
        Title = "Flaky test",
        Task = "Find out why the checkout test fails one run in ten.",
        Summary = "Two passes found no cause. The agent stopped and left the test quarantined for a person to look at.",
        Iterations =
        [
            new AgentLoopIteration(
                new AgentLoopContext("Test history", "7 failures in 70 runs", 3100, ArcIcons.ChartBar),
                [new AgentLoopCall("CI", "Rerun with logs", "Passed 20 times in a row", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
                new AgentLoopCheck(false, "Failure not reproduced")),
            new AgentLoopIteration(
                new AgentLoopContext("Test source", "checkout.spec, 140 lines", 2200, ArcIcons.FileCode),
                [
                    new AgentLoopCall("CI", "Run under load", "Runner ran out of time", AgentLoopCallStatus.Error, ArcIcons.GitBranch),
                    new AgentLoopCall("Tracker", "Quarantine test", "Marked as flaky", AgentLoopCallStatus.Ok, ArcIcons.Flag),
                ],
                new AgentLoopCheck(false, "Cause still unknown")),
        ],
    };

    /// <summary>Official <c>Narrow.axaml</c> 340px card.</summary>
    internal static AgentLoop NarrowView() => new()
    {
        Key = "al-tab-narrow",
        Width = 340f,
    };

    /// <summary>Official <c>ReducedMotion.axaml</c> card.</summary>
    internal static AgentLoop ReducedMotionView() => new()
    {
        Key = "al-tab-reduced",
        MotionLevelOverride = ArcMotionLevel.Reduced,
    };
}

/// <summary>Official <c>EventLog.axaml</c> / <c>EventLog.axaml.cs</c> externally driven demo.</summary>
internal sealed partial class AgentLoopEventLogView : Component
{
    private readonly List<string> _entries = new();
    private readonly State<string> _log = new("Press Play: each station the head reaches is logged here.");
    private readonly State<bool> _playing = new(false);
    private readonly State<bool> _fast = new(false);
    private AgentLoop? _loop;

    private void OnStationChanged(int loop, AgentLoopStation station)
    {
        _entries.Add($"Loop {loop + 1}: {station}");
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        _log.Value = string.Join("  ·  ", _entries);
    }

    private void OnFinished(AgentLoopPhase phase)
    {
        _log.Value = phase == AgentLoopPhase.Stopped
            ? "Finished: stopped, the last check did not pass."
            : "Finished: done, the last check passed.";
    }

    protected override Node Build()
    {
        bool isPlaying = _playing.Value;
        bool isFast = _fast.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 744px;",
            Children =
            [
                new AgentLoop
                {
                    AutoPlay = false,
                    AreControlsVisible = false,
                    OnReady = loop => _loop = loop,
                    OnStationChanged = OnStationChanged,
                    OnFinished = OnFinished,
                    OnPlayingChanged = p => _playing.Value = p,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                if (_loop is null) return;
                                if (_loop.IsPlaying) _loop.Pause();
                                else _loop.Play();
                            },
                            Children = [new UIText(isPlaying ? "Pause" : "Play")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _loop?.StepForward(),
                            Children = [new UIText("Next step")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _entries.Clear();
                                _log.Value = "Started over.";
                                _loop?.Restart();
                            },
                            Children = [new UIText("Start over")],
                        },
                        new ArcSwitch
                        {
                            Label = "Double speed",
                            Checked = isFast,
                            CheckedChanged = v =>
                            {
                                _fast.Value = v;
                                _loop?.SetSpeed(v ? 2.0 : 1.0);
                            },
                        },
                    ],
                },
                new UIText(_log.Value)
                {
                    Class = "text-center text-muted",
                    Style = "font-size: 13px; line-height: 19px;",
                },
            ],
        };
    }
}
