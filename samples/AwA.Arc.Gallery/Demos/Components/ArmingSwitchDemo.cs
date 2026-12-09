using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ArmingSwitchDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "ArmingSwitch",
            new SpecialDemoItem(
                "ArmingSwitch",
                "Aircraft-style 3D-projected guarded confirmation switch: brushed aluminium plate, translucent hinged safety cover, over-centre chrome bat toggle, filament-flickering jewel lamp, radial hold ring, and 240 Hz spring physics.",
                static () => new ArmingSwitchDemoShowcase()));
    }
}

/// <summary>
/// Interactive ArcGallery showcase for <see cref="ArmingSwitch"/>:
/// official Preview (Ship to production), Destructive Red Guard (Purge the archive),
/// Failure &amp; Retry ritual, and Locked / Motion &amp; Responsive layout lab.
/// </summary>
public sealed partial class ArmingSwitchDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Official Preview: lift or drag the translucent cover, snap the chrome bat toggle up until the lamp flickers on, then hold the lamp for 1.2 s to simulate a 1.4 s rollout before auto-safe drops the cover."),
        ("Destructive", "Safety-red CoverColor and AccentColor with an 1800 ms hold for irreversible operations, plus imperative Open / Arm / Safe controls and live event telemetry."),
        ("Failure & retry", "Simulate a failed or throwing ConfirmAction: the lamp blinks red, the plate shakes, the red ring drains, and the toggle stays armed so holding again retries."),
        ("Locked & motion", "Lock the guard so attempts rattle the cover and announce the refusal, or switch between Full, Reduced, and Off motion levels and narrow card widths."),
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
            btn.Attributes["data-slot"] = $"arming-switch-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ArmingSwitchDestructiveView { Key = "as-tab-destructive" },
            2 => new ArmingSwitchFailureView { Key = "as-tab-failure" },
            3 => new ArmingSwitchLockedMotionView { Key = "as-tab-locked" },
            _ => new ArmingSwitchPreviewView { Key = "as-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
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

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> demo.</summary>
internal sealed partial class ArmingSwitchPreviewView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full items-center justify-center",
            Style = "max-width: 840px; padding: 8px;",
            Children =
            [
                new ArmingSwitch
                {
                    Title = "Ship to production",
                    Description = "billing v5.2.0 to ap-south-1 and sa-east-1",
                    HoldLabel = "Hold to ship",
                    RunningStatusText = "Shipping",
                    DoneStatusText = "Shipped",
                    ArmedHint = "Press and hold the lamp to ship.",
                    RunningHint = "Pretending to roll out to both regions.",
                    DoneHint = "Sample release finished. Lift the cover to ship again.",
                    FailedHint = "The rollout stopped halfway. Hold the lamp to retry.",
                    ConfirmAction = static async () =>
                    {
                        await Task.Delay(1400);
                        return true;
                    },
                },
            ],
        };
    }
}

/// <summary>Custom safety-red destructive archive purge showcase with imperative controls and event log.</summary>
internal sealed partial class ArmingSwitchDestructiveView : Component
{
    private readonly State<bool> _autoSafe = new(true);
    private readonly State<string> _log = new("Lift the cover, arm the toggle, or drive it from code.");
    private readonly List<string> _entries = new();
    private ArmingSwitch? _switch;

    private void Record(string text)
    {
        _entries.Add(text);
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        _log.Value = string.Join("  ·  ", _entries);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 840px;",
            Children =
            [
                new ArmingSwitch
                {
                    Title = "Purge the archive",
                    Description = "cold-storage, 1.2 TB in 18 buckets",
                    HoldLabel = "Hold to purge",
                    RunningStatusText = "Purging",
                    DoneStatusText = "Purged",
                    ArmedHint = "Press and hold the lamp to purge the archive.",
                    RunningHint = "Purging 18 cold-storage buckets.",
                    DoneHint = "Archive purged. This cannot be undone.",
                    HoldDuration = TimeSpan.FromMilliseconds(1800),
                    IsAutoSafeEnabled = _autoSafe.Value,
                    CoverColor = Color.FromRgb(0xDF, 0x3E, 0x36),
                    AccentColor = Color.FromRgb(0xE5, 0x48, 0x4D),
                    OnReady = sw => _switch = sw,
                    OnCoverOpenChanged = open => Record(open ? "CoverOpen" : "CoverClosed"),
                    OnArmedChanged = armed => Record(armed ? "Armed" : "Disarmed"),
                    OnConfirmed = () => Record("Confirmed"),
                    StatusChanged = e => Record($"Status: {e.OldStatus} -> {e.NewStatus}"),
                    ConfirmAction = static async () =>
                    {
                        await Task.Delay(1100);
                        return true;
                    },
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _switch?.OpenCover(),
                            Children = [new UIText("OpenCover()")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _switch?.Arm(),
                            Children = [new UIText("Arm()")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _switch?.MakeSafe(),
                            Children = [new UIText("MakeSafe()")],
                        },
                        new ArcSwitch
                        {
                            Label = "Auto-safe after done",
                            Checked = _autoSafe.Value,
                            CheckedChanged = v => _autoSafe.Value = v,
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

/// <summary>Failure &amp; retry showcase demonstrating red lamp blink, plate shake, and immediate retry.</summary>
internal sealed partial class ArmingSwitchFailureView : Component
{
    private static readonly SegmentedOption[] s_outcomeOptions =
    [
        new("fail", "Return false"),
        new("throw", "Throw error"),
        new("ok", "Succeed"),
    ];

    private readonly State<string> _mode = new("fail");
    private readonly State<string> _lastOutcome = new("Hold the lamp to test failure, shake, and retry.");

    protected override Node Build()
    {
        string mode = _mode.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 840px;",
            Children =
            [
                new ArmingSwitch
                {
                    Title = "Failover primary cluster",
                    Description = "eu-central-1 -> eu-west-1 replica",
                    HoldLabel = "Hold to failover",
                    RunningStatusText = "Failing over",
                    DoneStatusText = "Promoted",
                    ArmedHint = "Press and hold the lamp to promote the standby.",
                    RunningHint = "Checking replication lag across nodes.",
                    DoneHint = "Standby promoted cleanly.",
                    FailedHint = "Health check timed out. Hold the lamp to retry.",
                    HoldDuration = TimeSpan.FromMilliseconds(900),
                    StatusChanged = e =>
                    {
                        if (e.NewStatus == ArmingSwitchStatus.Failed)
                        {
                            _lastOutcome.Value = e.Error is not null
                                ? $"Failed with exception: {e.Error.Message}"
                                : "Failed (returned false) — switch remains armed for retry.";
                        }
                        else if (e.NewStatus == ArmingSwitchStatus.Done)
                        {
                            _lastOutcome.Value = "Succeeded cleanly!";
                        }
                    },
                    ConfirmAction = async () =>
                    {
                        await Task.Delay(750);
                        string current = _mode.Peek();
                        if (string.Equals(current, "throw", StringComparison.Ordinal))
                        {
                            throw new InvalidOperationException("Replica lag exceeded 250 ms threshold.");
                        }
                        return string.Equals(current, "ok", StringComparison.Ordinal);
                    },
                },
                new ArcSegmentedControl
                {
                    Options = s_outcomeOptions,
                    Value = mode,
                    ValueChanged = v => _mode.Value = v,
                    Size = ControlSize.Small,
                },
                new UIText(_lastOutcome.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>Locked guard rattle, motion level override, and responsive width preview.</summary>
internal sealed partial class ArmingSwitchLockedMotionView : Component
{
    private static readonly SegmentedOption[] s_motionOptions =
    [
        new("full", "Full motion"),
        new("reduced", "Reduced"),
        new("off", "Off"),
    ];

    private readonly State<bool> _locked = new(true);
    private readonly State<string> _motionKey = new("full");
    private readonly State<bool> _narrow = new(false);

    protected override Node Build()
    {
        var motion = _motionKey.Value switch
        {
            "reduced" => ArcMotionLevel.Reduced,
            "off" => ArcMotionLevel.Off,
            _ => ArcMotionLevel.Full,
        };
        bool narrow = _narrow.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 840px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new ArcSwitch
                        {
                            Label = "Locked",
                            Checked = _locked.Value,
                            CheckedChanged = v => _locked.Value = v,
                        },
                        new ArcSwitch
                        {
                            Label = "Narrow width (460 px)",
                            Checked = narrow,
                            CheckedChanged = v => _narrow.Value = v,
                        },
                        new ArcSegmentedControl
                        {
                            Options = s_motionOptions,
                            Value = _motionKey.Value,
                            ValueChanged = v => _motionKey.Value = v,
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex w-full justify-center",
                    Style = narrow ? "max-width: 460px;" : "max-width: 840px;",
                    Children =
                    [
                        new ArmingSwitch
                        {
                            Key = narrow ? "as-narrow" : "as-wide",
                            Title = "Rotate root signing keys",
                            Description = "kms-prod-01 (requires 2-of-3 quorum)",
                            HoldLabel = "Hold to rotate",
                            IsLocked = _locked.Value,
                            MotionLevel = motion,
                            ConfirmAction = static async () =>
                            {
                                await Task.Delay(900);
                                return true;
                            },
                        },
                    ],
                },
            ],
        };
    }
}
