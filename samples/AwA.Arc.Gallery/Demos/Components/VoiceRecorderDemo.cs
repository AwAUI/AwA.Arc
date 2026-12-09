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

internal static class VoiceRecorderDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-audio-video",
            "VoiceRecorder",
            new SpecialDemoItem(
                "VoiceRecorder",
                "Voice note thread and morphing composer with live 55.56 px/s scrolling waveform tape, breathing rose REC dot, tabular m:ss.d clock, 40-bar flexible review scrubber, spring pill/bubble morphs, and Reduced/Off motion compliance.",
                static () => new VoiceRecorderDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="VoiceRecorder"/> recreating all 5 official demos:
/// Preview, Events, Custom labels, Narrow, and Reduced motion.
/// </summary>
public sealed partial class VoiceRecorderDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A thread with a neighbour (14 s, 6 s, 9 s). Tap the mic to record with simulated speech, stop to review and scrub across 40 bars, then send it into the thread or discard with the trash or Escape; reset restores the three messages."),
        ("Events", "A 12-message scrolling thread with a 15-second limit: MessageSent and Cancelled deliver the take (duration and resampled bars) while Phase tracks Idle, Recording, and Review live."),
        ("Custom labels", "Custom VoiceRecorderLabels reword every visible and spoken string, SentMeta customizes the sent caption, and LevelSource supplies live 90 ms sample levels (a rhythmic hum with a beat)."),
        ("Narrow", "A 300 px phone-width column using Variant = Plain: bubble bars narrow smoothly, the capsule takes what discard and send leave, and review adapts to fewer bars instead of clipping."),
        ("Reduced motion", "Under reduced motion the mic becomes the bar at once and sent bubbles appear in place; side buttons fade without scaling, live bars step left one place per sample at full height, and the list jumps to its end."),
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
            btn.Attributes["data-slot"] = $"voice-recorder-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new VoiceRecorderEventsView { Key = "vr-tab-events" },
            2 => new VoiceRecorderCustomLabelsView { Key = "vr-tab-labels" },
            3 => new VoiceRecorderNarrowView { Key = "vr-tab-narrow" },
            4 => new VoiceRecorderReducedMotionView { Key = "vr-tab-reduced" },
            _ => new VoiceRecorderPreviewView { Key = "vr-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 500px;",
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
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: 416×408 card with gradient TN header and Reset button.</summary>
internal sealed partial class VoiceRecorderPreviewView : Component
{
    private readonly List<VoiceRecorderMessage> _initial = VoiceRecorderSamples.Thread();
    private VoiceRecorder? _recorder;

    protected override Node Build()
    {
        var resetBtn = new UIButton
        {
            AriaLabel = "Reset thread",
            Class = "inline-flex shrink-0 items-center justify-center rounded-pill bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = "width:36px;height:36px;padding:0;",
            OnClick = _ => _recorder?.ResetMessages(VoiceRecorderSamples.Thread()),
            Children = [new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-4 pointer-events-none" }],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["title"] = "Reset thread";
        resetBtn.Attributes["data-slot"] = "voice-recorder-preview-reset";

        var header = new Div
        {
            Class = "flex items-center w-full",
            Style = "gap:10px;",
            Children =
            [
                new Div
                {
                    Class = "flex shrink-0 items-center justify-center rounded-pill overflow-hidden",
                    Style = "width:36px;height:36px;background:linear-gradient(135deg,#4FD1A5 0%,#F6C453 50%,#D9468F 100%);",
                    Children =
                    [
                        new UIText("TN")
                        {
                            Class = "font-semibold select-none",
                            Style = "font-size:13px;color:#ffffff;",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col flex-1 min-w-0",
                    Children =
                    [
                        new UIText(VoiceRecorderSamples.ContactName)
                        {
                            Class = "truncate font-medium text-foreground",
                            Style = "font-size:14px;",
                        },
                        new UIText(VoiceRecorderSamples.Topic)
                        {
                            Class = "truncate text-muted",
                            Style = "font-size:12px;",
                        },
                    ],
                },
                resetBtn,
            ],
        };

        return new VoiceRecorder
        {
            Messages = _initial,
            Label = VoiceRecorderSamples.ThreadLabel,
            Header = header,
            Style = "max-width:416px;height:408px;",
            OnReady = r => _recorder = r,
        };
    }
}

/// <summary>Official <c>Events.axaml</c> / <c>Events.axaml.cs</c>: 12-message thread, 15s MaxDuration, live Phase + Events log.</summary>
internal sealed partial class VoiceRecorderEventsView : Component
{
    private readonly List<VoiceRecorderMessage> _initial = VoiceRecorderSamples.LongThread();
    private readonly State<VoiceRecorderPhase> _phase = new(VoiceRecorderPhase.Idle);
    private readonly State<int> _logVersion = new(0);
    private readonly List<string> _log = [];

    private void AddLog(string line)
    {
        _log.Insert(0, line);
        if (_log.Count > 8)
        {
            _log.RemoveAt(_log.Count - 1);
        }
        _logVersion.Update(v => v + 1);
    }

    protected override Node Build()
    {
        var phase = _phase.Value;
        _ = _logVersion.Value;

        var logNodes = new NodeList(_log.Count);
        for (int i = 0; i < _log.Count; i++)
        {
            logNodes.Add(new UIText(_log[i])
            {
                Class = "text-xs text-secondary",
                Style = "line-height:18px;",
            });
        }
        if (logNodes.Count == 0)
        {
            logNodes.Add(new UIText("Record, send, or discard to log events.")
            {
                Class = "text-xs text-muted",
            });
        }

        return new Div
        {
            Class = "flex flex-wrap items-start justify-center w-full",
            Style = "max-width:760px;gap:20px;",
            Children =
            [
                new VoiceRecorder
                {
                    Messages = _initial,
                    MaxDuration = TimeSpan.FromSeconds(15),
                    Label = "Voice messages with Ines Okafor",
                    Class = "flex-1",
                    Style = "min-width:300px;max-width:480px;height:460px;",
                    OnPhaseChanged = p => _phase.Value = p,
                    OnMessageSent = msg => AddLog(string.Create(CultureInfo.InvariantCulture,
                        $"Sent {msg.Id}: {msg.Duration.TotalSeconds:0.0} s, {msg.Peaks.Count} bars")),
                    OnCancelled = msg => AddLog(string.Create(CultureInfo.InvariantCulture,
                        $"Discarded a {msg.Duration.TotalSeconds:0.0} s take")),
                },
                new Div
                {
                    Class = "flex flex-col shrink-0",
                    Style = "width:240px;gap:8px;",
                    Children =
                    [
                        new UIText("Phase") { Class = "text-sm font-medium text-foreground" },
                        new UIText(phase.ToString()) { Class = "text-sm text-secondary" },
                        new UIText("Events") { Class = "text-sm font-medium text-foreground", Style = "margin-top:8px;" },
                        new Div { Class = "flex flex-col gap-1", Children = logNodes },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>CustomLabels.axaml</c> / <c>CustomLabels.axaml.cs</c>: custom labels, SentMeta, and custom LevelSource.</summary>
internal sealed partial class VoiceRecorderCustomLabelsView : Component
{
    private static readonly VoiceRecorderMessage[] s_empty = [];
    private static readonly VoiceRecorderLabels s_labels = new()
    {
        Hint = "Tap to talk to the crew",
        Record = "Start a voice note",
        Send = "Post voice note",
        Discard = "Throw away",
        StopAt = static time => $"Finish at {time}",
        AnnounceSent = "Posted",
    };

    protected override Node Build() => new VoiceRecorder
    {
        Messages = s_empty,
        SentMeta = "Sent from the porch",
        Label = "Voice notes for the build crew",
        Labels = s_labels,
        LevelSource = static (take, sample) =>
            0.3 + 0.25 * Math.Sin(sample * 0.7 + take) + (sample % 9 == 0 ? 0.35 : 0),
        Style = "max-width:416px;height:360px;",
    };
}

/// <summary>Official <c>Narrow.axaml</c> / <c>Narrow.axaml.cs</c>: 300×420 rounded-26 phone frame with Plain variant.</summary>
internal sealed partial class VoiceRecorderNarrowView : Component
{
    private readonly List<VoiceRecorderMessage> _initial = VoiceRecorderSamples.Thread();

    protected override Node Build() => new Div
    {
        Class = "overflow-hidden border border-border bg-surface",
        Style = "width:300px;height:420px;border-radius:26px;",
        Children =
        [
            new VoiceRecorder
            {
                Messages = _initial,
                Variant = VoiceRecorderVariant.Plain,
                Label = VoiceRecorderSamples.ThreadLabel,
                Class = "h-full",
            },
        ],
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c> / <c>ReducedMotion.axaml.cs</c>: Reduced motion level override.</summary>
internal sealed partial class VoiceRecorderReducedMotionView : Component
{
    private readonly List<VoiceRecorderMessage> _initial = VoiceRecorderSamples.Thread();

    protected override Node Build() => new VoiceRecorder
    {
        Messages = _initial,
        MotionLevelOverride = ArcMotionLevel.Reduced,
        Label = VoiceRecorderSamples.ThreadLabel,
        Style = "max-width:416px;height:360px;",
    };
}
