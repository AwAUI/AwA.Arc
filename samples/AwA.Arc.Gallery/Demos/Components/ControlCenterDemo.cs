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
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ControlCenterDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "ControlCenter",
            new SpecialDemoItem(
                "ControlCenter",
                "360×396 quick settings surface with wide Focus tile, Notifications & Presenting tiles, 28-segment elastic meters with swell & edge stretch, shared-element detail morphs, 120-minute circular session dial, and OKLCH people avatars.",
                static () => new ControlCenterDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ControlCenter"/> recreating all 6 official demos:
/// Preview, States, Custom, Events, Narrow, and Reduced motion.
/// </summary>
public sealed partial class ControlCenterDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Three focus modes, three channels, and three people; volume starts at 64. Tap a tile to toggle it with blur swaps, use a chevron to morph the tile into its detail, and drag the circular dial or segmented meters."),
        ("States", "Left: a running Focus session in the Recharge mode with Presenting on. Right: Notifications paused, muted volume (0%), and largest text size (130%)."),
        ("Custom", "Custom labels (\"Night shift settings\"), one focus mode (Night watch with Moon icon, 120 min), five scrollable channels, volume at 35, and nobody in the footer (row hidden)."),
        ("Events", "OnStateChange reports the full ControlCenterState snapshot and ControlCenterChangeReason after every change (once per step while dragging a meter), plus DetailOpened and DetailClosed."),
        ("Narrow", "In a 300 px slot the panel follows its container, tightens spacing, and uses the 150 px dial. Toggle Flush mode to preview the ≤ 455 px viewport breakpoint where the outer chrome melts into the page."),
        ("Reduced motion", "Under Reduced motion the detail fades in place without morph travel, swaps keep fade and blur without travel or scale, the dial and meters snap cleanly, and meters do not swell."),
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
            btn.Attributes["data-slot"] = $"control-center-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ControlCenterStatesView { Key = "cc-tab-states" },
            2 => new ControlCenterCustomView { Key = "cc-tab-custom" },
            3 => new ControlCenterEventsView { Key = "cc-tab-events" },
            4 => new ControlCenterNarrowView { Key = "cc-tab-narrow" },
            5 => new ControlCenterReducedMotionView { Key = "cc-tab-reduced" },
            _ => new ControlCenterPreviewView { Key = "cc-tab-preview" },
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
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>.</summary>
internal sealed partial class ControlCenterPreviewView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full items-center justify-center",
            Style = "min-height: 440px;",
            Children =
            [
                new ControlCenter
                {
                    Title = ControlCenterSamples.PanelName,
                    Volume = ControlCenterSamples.Volume,
                },
            ],
        };
    }
}

/// <summary>Official <c>States.axaml</c> / <c>States.axaml.cs</c>.</summary>
internal sealed partial class ControlCenterStatesView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-wrap items-center justify-center",
            Style = "gap: 24px; min-height: 440px;",
            Children =
            [
                new ControlCenter
                {
                    Key = "cc-busy",
                    Title = ControlCenterSamples.PanelName,
                    Volume = ControlCenterSamples.Volume,
                    IsPresenting = true,
                    InitialFocusModeId = "recharge",
                },
                new ControlCenter
                {
                    Key = "cc-quiet",
                    Title = ControlCenterSamples.PanelName,
                    AreNotificationsOn = false,
                    Volume = 0,
                    TextSize = 130,
                },
            ],
        };
    }
}

/// <summary>Official <c>Custom.axaml</c>.</summary>
internal sealed partial class ControlCenterCustomView : Component
{
    private static readonly ControlCenterLabels s_nightLabels = new()
    {
        PanelName = "Night shift settings",
        FocusTitle = "Quiet hours",
        PresentingTitle = "Sharing",
        PresentingOn = "Desktop masked",
        VolumeLabel = "Chime volume",
        StartSession = "Begin",
        UpdateSession = "Apply",
        EndSession = "Stop",
        AllNotifications = "Every channel",
    };

    private static readonly IReadOnlyList<ControlCenterFocusMode> s_nightModes =
    [
        new("night", "Night watch", "Rota cover until the morning handover", 120, ArcIcons.Moon),
    ];

    private static readonly IReadOnlyList<ControlCenterChannel> s_nightChannels =
    [
        new("pager", "Pager", "Escalations for your rota", DefaultOn: true),
        new("deploys", "Deploys", "Releases leaving the queue", DefaultOn: true),
        new("tickets", "Tickets", "New items in your queue", DefaultOn: false),
        new("digest", "Morning digest", null, DefaultOn: false),
        new("social", "Team chatter", "Reactions and threads", DefaultOn: false),
    ];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full items-center justify-center",
            Style = "min-height: 440px;",
            Children =
            [
                new ControlCenter
                {
                    Volume = 35,
                    Labels = s_nightLabels,
                    FocusModes = s_nightModes,
                    Channels = s_nightChannels,
                    People = Array.Empty<ControlCenterPerson>(),
                },
            ],
        };
    }
}

/// <summary>Official <c>Events.axaml</c> / <c>Events.axaml.cs</c>.</summary>
internal sealed partial class ControlCenterEventsView : Component
{
    private readonly State<IReadOnlyList<string>> _lines = new(Array.Empty<string>());

    private void PushLine(string line)
    {
        var next = new List<string>(Math.Min(8, _lines.Peek().Count + 1)) { line };
        var existing = _lines.Peek();
        for (int i = 0; i < existing.Count && next.Count < 8; i++)
        {
            next.Add(existing[i]);
        }
        _lines.Value = next;
    }

    protected override Node Build()
    {
        var lines = _lines.Value;
        string logText = lines.Count == 0
            ? "Change something in the panel."
            : string.Join("\n", lines);

        return new Div
        {
            Class = "flex w-full flex-wrap items-start justify-center",
            Style = "gap: 24px; min-height: 440px;",
            Children =
            [
                new ControlCenter
                {
                    Title = ControlCenterSamples.PanelName,
                    Volume = ControlCenterSamples.Volume,
                    OnStateChange = (s, reason) =>
                    {
                        string focus = s.Focus is { } f
                            ? FormattableString.Invariant($"{f.ModeId} {f.Minutes} min")
                            : "no session";
                        int onCount = s.Channels?.Count(static kv => kv.Value) ?? 0;
                        int total = s.Channels?.Count ?? 0;
                        PushLine(FormattableString.Invariant(
                            $"{reason}: {focus}, alerts {(s.AreNotificationsOn ? "on" : "off")} ({onCount}/{total}), presenting {(s.IsPresenting ? "on" : "off")}, volume {s.Volume}, text {s.TextSize}%"));
                    },
                    OnDetailOpened = d => PushLine($"Opened {d}"),
                    OnDetailClosed = d => PushLine($"Closed {d}"),
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel bg-surface-muted p-4",
                    Style = "width: 300px; min-height: 180px;",
                    Children =
                    [
                        new UIText("Event log") { Class = "text-sm font-medium text-foreground" },
                        new UIText(logText)
                        {
                            Class = "whitespace-pre-wrap text-xs text-secondary",
                            Style = "line-height: 18px;",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c> / <c>Narrow.axaml.cs</c>.</summary>
internal sealed partial class ControlCenterNarrowView : Component
{
    private readonly State<bool> _flush = new(false);

    protected override Node Build()
    {
        bool isFlush = _flush.Value;
        var toggleBtn = new UIButton
        {
            Class = "inline-flex items-center justify-center rounded-pill border border-border bg-surface px-3 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => _flush.Value = !isFlush,
            Children = [new UIText(isFlush ? "Flush mode (≤ 455px): ON" : "Flush mode (≤ 455px): OFF")],
        };
        toggleBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-4",
            Style = "min-height: 440px;",
            Children =
            [
                toggleBtn,
                new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 300px;",
                    Children =
                    [
                        new ControlCenter
                        {
                            Title = ControlCenterSamples.PanelName,
                            Volume = ControlCenterSamples.Volume,
                            PanelWidth = 300,
                            IsFlush = isFlush,
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c> / <c>ReducedMotion.axaml.cs</c>.</summary>
internal sealed partial class ControlCenterReducedMotionView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full items-center justify-center",
            Style = "min-height: 440px;",
            Children =
            [
                new ControlCenter
                {
                    Title = ControlCenterSamples.PanelName,
                    Volume = ControlCenterSamples.Volume,
                    MotionLevel = ArcMotionLevel.Reduced,
                },
            ],
        };
    }
}
