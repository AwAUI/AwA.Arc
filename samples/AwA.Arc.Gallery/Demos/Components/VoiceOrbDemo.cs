using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class VoiceOrbDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-audio-video",
            "VoiceOrb",
            new SpecialDemoItem(
                "VoiceOrb",
                "Domain-warped fluid marble voice sphere with 10 coupled springs, 5-harmonic Catmull-Rom silhouette, acoustic ripples, thinking rim band, live VoiceTranscript, and spring-morphing VoiceControls.",
                static () => new VoiceOrbDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="VoiceOrb"/> recreating all 6 official demos:
/// Preview, States, Levels, Tints, Call bar, and Reduced motion.
/// </summary>
public sealed partial class VoiceOrbDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A full voice-mode screen: status line, tap-to-act 200 px orb (start, send now, cancel answer, or interrupt), live word-by-word captions, and spring-morphing call bar driven by VoiceOrbSession."),
        ("States", "All five looks side by side at 144 px (the size suggested for narrow screens): Idle, Listening, Muted, Thinking, and Speaking with simulated speech envelopes."),
        ("Levels", "Your app owns the state and levels: pick a state and drag Input / Output level sliders (a stand-in for a microphone meter and TTS envelope) or toggle mute."),
        ("Tints", "Defaults to theme Accent; Tint derives lighter marble veins in OKLCH; Tint + Tint2 produce a two-color fluid marble while halo and ripples follow Tint."),
        ("Call bar", "VoiceTranscript and VoiceControls wired manually: Start, Mute, and End raise callbacks while Add a word / Next turn stream captions word by word."),
        ("Reduced motion", "Under reduced motion the conversation runs normally, but the orb holds one crisp still frame per state, captions fade in 120 ms without rising or blurring, and the call bar cross-fades cleanly."),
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
            btn.Attributes["data-slot"] = $"voice-orb-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new VoiceOrbStatesView { Key = "vo-tab-states" },
            2 => new VoiceOrbLevelsView { Key = "vo-tab-levels" },
            3 => new VoiceOrbTintsView { Key = "vo-tab-tints" },
            4 => new VoiceOrbCallBarView { Key = "vo-tab-callbar" },
            5 => new VoiceOrbReducedMotionView { Key = "vo-tab-reduced" },
            _ => new VoiceOrbPreviewView { Key = "vo-tab-preview" },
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
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> voice-mode screen.</summary>
internal sealed partial class VoiceOrbPreviewView : Component
{
    private static readonly TimeSpan s_sessionStep = TimeSpan.FromMilliseconds(32);

    private readonly VoiceOrbSession _session = new(VoiceOrbSamples.WeekendTrip);
    private readonly State<int> _revision = new(0);
    private VoiceOrb? _orb;
    private IDisposable? _sessionTimer;

    public ArcMotionLevel? MotionLevelOverride { get; set; }

    public bool ShowStatusAndNote { get; set; } = true;

    public VoiceOrbPreviewView()
    {
        _session.Changed += OnSessionChanged;
        _session.AnswerWord += OnAnswerWord;
    }

    protected override void OnUnmount()
    {
        StopSessionClock();
        _session.End();
        _session.Changed -= OnSessionChanged;
        _session.AnswerWord -= OnAnswerWord;
    }

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        if (IsMounted)
        {
            _revision.Update(v => v + 1);
            if (_session.IsActive)
            {
                EnsureSessionClock();
            }
            else
            {
                StopSessionClock();
            }
        }
    }

    private void OnAnswerWord(object? sender, string word)
    {
        _orb?.PulseOutput(0.55 + Math.Min(0.30, 0.03 * word.Length));
    }

    private void EnsureSessionClock()
    {
        if (_sessionTimer is not null || Root?.Clock is null || !_session.IsActive)
        {
            return;
        }
        _sessionTimer = Root.Clock.Schedule(s_sessionStep, StepSession);
    }

    private void StopSessionClock()
    {
        _sessionTimer?.Dispose();
        _sessionTimer = null;
    }

    private void StepSession()
    {
        _sessionTimer = null;
        if (!IsMounted || !_session.IsActive)
        {
            return;
        }
        _session.Advance(s_sessionStep);
        if (_session.IsActive)
        {
            EnsureSessionClock();
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;

        string statusText = _session.IsMuted && _session.State == VoiceOrbState.Listening
            ? "Muted"
            : _session.State switch
            {
                VoiceOrbState.Listening => "Listening",
                VoiceOrbState.Thinking => "Thinking",
                VoiceOrbState.Speaking => "Speaking",
                _ => "Ready",
            };

        string orbAria = _session.State switch
        {
            VoiceOrbState.Listening => "Send now",
            VoiceOrbState.Thinking => "Cancel and keep talking",
            VoiceOrbState.Speaking => "Interrupt",
            _ => "Start voice chat",
        };

        var orbButton = new UIButton
        {
            AriaLabel = orbAria,
            Class = "relative inline-flex items-center justify-center rounded-pill bg-transparent p-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-transform active:scale-95",
            Style = "width:200px;height:200px;",
            OnClick = _ => _session.Tap(),
            Children =
            [
                new VoiceOrb
                {
                    Size = 200f,
                    State = _session.State,
                    IsMuted = _session.IsMuted,
                    ShowControls = false,
                    ShowTranscript = false,
                    MotionLevelOverride = MotionLevelOverride,
                    OnReady = orb => _orb = orb,
                },
            ],
        };
        orbButton.Attributes["type"] = "button";
        orbButton.Attributes["data-slot"] = "voice-orb-preview-button";

        var children = new NodeList();
        if (ShowStatusAndNote)
        {
            var status = new UIText(statusText)
            {
                Class = "text-sm font-medium text-secondary text-center select-none",
            };
            status.Attributes["aria-live"] = "polite";
            status.Attributes["data-slot"] = "voice-orb-preview-status";
            children.Add(status);
        }

        children.Add(orbButton);
        children.Add(new VoiceTranscript
        {
            Text = _session.Text,
            Turn = _session.Turn,
            Speaker = _session.Speaker,
            IsComplete = _session.IsComplete,
            MotionLevelOverride = MotionLevelOverride,
        });
        children.Add(new VoiceControls
        {
            IsActive = _session.IsActive,
            IsMuted = _session.IsMuted,
            Elapsed = _session.ClockElapsed,
            MotionLevelOverride = MotionLevelOverride,
            OnStartRequested = () => _session.Start(),
            OnEndRequested = () => _session.End(),
            OnMuteChanged = m => _session.SetMuted(m),
        });

        if (ShowStatusAndNote)
        {
            children.Add(new UIText("This preview simulates a voice. It never opens a microphone.")
            {
                Class = "text-xs text-muted text-center",
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "max-width:480px;gap:14px;padding:12px 0;",
            Children = children,
        };
    }
}

/// <summary>Official <c>States.axaml</c>: all five states side by side at 144 px.</summary>
internal sealed partial class VoiceOrbStatesView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap:16px 8px;",
            Children =
            [
                StateTile("Idle", VoiceOrbState.Idle, false),
                StateTile("Listening", VoiceOrbState.Listening, false),
                StateTile("Muted", VoiceOrbState.Listening, true),
                StateTile("Thinking", VoiceOrbState.Thinking, false),
                StateTile("Speaking", VoiceOrbState.Speaking, false),
            ],
        };
    }

    private static Node StateTile(string caption, VoiceOrbState state, bool muted) => new Div
    {
        Class = "flex flex-col items-center gap-1",
        Children =
        [
            new VoiceOrb
            {
                Size = 144f,
                State = state,
                IsMuted = muted,
                ShowControls = false,
                ShowTranscript = false,
            },
            new UIText(caption) { Class = "text-sm text-secondary text-center" },
        ],
    };
}

/// <summary>Official <c>Levels.axaml</c>: state selector + Input/Output level sliders + Mute switch.</summary>
internal sealed partial class VoiceOrbLevelsView : Component
{
    private static readonly SegmentedOption[] s_stateOptions =
    [
        new("idle", "Idle"),
        new("listening", "Listening"),
        new("thinking", "Thinking"),
        new("speaking", "Speaking"),
    ];

    private readonly State<string> _stateKey = new("listening");
    private readonly State<double> _inputLevel = new(0.30);
    private readonly State<double> _outputLevel = new(0.30);
    private readonly State<bool> _muted = new(false);

    protected override Node Build()
    {
        var state = _stateKey.Value switch
        {
            "idle" => VoiceOrbState.Idle,
            "thinking" => VoiceOrbState.Thinking,
            "speaking" => VoiceOrbState.Speaking,
            _ => VoiceOrbState.Listening,
        };
        double input = _inputLevel.Value;
        double output = _outputLevel.Value;
        bool muted = _muted.Value;

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center w-full",
            Style = "max-width:640px;gap:32px;",
            Children =
            [
                new VoiceOrb
                {
                    Size = 208f,
                    State = state,
                    InputLevel = input,
                    OutputLevel = output,
                    IsMuted = muted,
                    ShowControls = false,
                    ShowTranscript = false,
                },
                new Div
                {
                    Class = "flex flex-1 flex-col gap-4",
                    Style = "min-width:260px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_stateOptions,
                            Value = _stateKey.Value,
                            ValueChanged = v => _stateKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        BuildLevelSlider("Input level", input, v => _inputLevel.Value = v),
                        BuildLevelSlider("Output level", output, v => _outputLevel.Value = v),
                        new ArcSwitch
                        {
                            Label = "Microphone muted",
                            Checked = muted,
                            CheckedChanged = v => _muted.Value = v,
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildLevelSlider(string label, double value, Action<double> onChanged) => new Div
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between",
                Children =
                [
                    new UIText(label) { Class = "text-xs font-medium text-foreground" },
                    new UIText(value.ToString("0.00", CultureInfo.InvariantCulture)) { Class = "text-xs text-muted", Style = "font-variant-numeric:tabular-nums;" },
                ],
            },
            new ArcSlider
            {
                Min = 0.0,
                Max = 1.0,
                Step = 0.05,
                Value = value,
                ValueChanged = onChanged,
            },
        ],
    };
}

/// <summary>Official <c>Tints.axaml</c>: Accent, Tint, Tint + Tint2, and Warm tint.</summary>
internal sealed partial class VoiceOrbTintsView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap:16px;",
            Children =
            [
                TintTile("Accent", VoiceOrbState.Listening, null, null),
                TintTile("Tint", VoiceOrbState.Listening, Color.FromRgb(0x2E, 0x6F, 0xE8), null),
                TintTile("Tint and Tint2", VoiceOrbState.Speaking, Color.FromRgb(0x0F, 0x9D, 0x7A), Color.FromRgb(0x7D, 0xB7, 0xFF)),
                TintTile("Warm tint", VoiceOrbState.Thinking, Color.FromRgb(0xE0, 0x53, 0x3D), null),
            ],
        };
    }

    private static Node TintTile(string caption, VoiceOrbState state, Color? tint, Color? tint2) => new Div
    {
        Class = "flex flex-col items-center gap-1",
        Children =
        [
            new VoiceOrb
            {
                Size = 176f,
                State = state,
                Tint = tint,
                Tint2 = tint2,
                ShowControls = false,
                ShowTranscript = false,
            },
            new UIText(caption) { Class = "text-sm text-secondary text-center" },
        ],
    };
}

/// <summary>Official <c>CallBar.axaml</c> / <c>CallBar.axaml.cs</c>: standalone VoiceTranscript + VoiceControls.</summary>
internal sealed partial class VoiceOrbCallBarView : Component
{
    private static readonly string[] s_lines =
    [
        "Can you find a quiet table for two on Friday?",
        "There is one at Juniper Hall at eight, by the window.",
        "Perfect, book it and add it to my calendar.",
        "Done. It is on your calendar with a reminder an hour before.",
    ];

    private static readonly TimeSpan s_second = TimeSpan.FromSeconds(1);

    private readonly State<bool> _active = new(false);
    private readonly State<bool> _muted = new(false);
    private readonly State<int> _elapsedSec = new(0);
    private readonly State<int> _turn = new(0);
    private readonly State<VoiceTranscriptSpeaker> _speaker = new(VoiceTranscriptSpeaker.System);
    private readonly State<string> _text = new("Press Start, then add words.");
    private readonly State<bool> _complete = new(true);
    private readonly State<string> _log = new("Events appear here.");

    private readonly List<string> _entries = new();
    private int _line;
    private int _wordCount;
    private IDisposable? _clock;

    protected override void OnUnmount()
    {
        StopClock();
    }

    private void StartClock()
    {
        if (_clock is not null || Root?.Clock is null)
        {
            return;
        }
        _clock = Root.Clock.Schedule(s_second, TickClock);
    }

    private void StopClock()
    {
        _clock?.Dispose();
        _clock = null;
    }

    private void TickClock()
    {
        _clock = null;
        if (!IsMounted || !_active.Peek())
        {
            return;
        }
        _elapsedSec.Update(v => v + 1);
        StartClock();
    }

    private void WriteLog(string entry)
    {
        _entries.Add(entry);
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        _log.Value = string.Join("  ·  ", _entries);
    }

    private void OnStart()
    {
        _active.Value = true;
        _muted.Value = false;
        _elapsedSec.Value = 0;
        _line = 0;
        _wordCount = 0;
        StartNewTurn();
        StartClock();
        WriteLog("StartRequested");
    }

    private void OnEnd()
    {
        StopClock();
        _active.Value = false;
        _muted.Value = false;
        _turn.Update(v => v + 1);
        _speaker.Value = VoiceTranscriptSpeaker.System;
        _text.Value = $"Call ended after {VoiceControlsLabels.FormatClock(TimeSpan.FromSeconds(_elapsedSec.Peek()))}.";
        _complete.Value = true;
        WriteLog("EndRequested");
    }

    private void OnMute(bool muted)
    {
        _muted.Value = muted;
        WriteLog($"MuteChanged: {(muted ? "muted" : "on")}");
    }

    private void OnAddWord()
    {
        if (!_active.Peek())
        {
            return;
        }
        string[] words = s_lines[_line % s_lines.Length].Split(' ');
        if (_wordCount >= words.Length)
        {
            OnNextTurn();
            return;
        }
        _wordCount++;
        _text.Value = string.Join(' ', words, 0, _wordCount);
        _complete.Value = _wordCount == words.Length;
    }

    private void OnNextTurn()
    {
        if (!_active.Peek())
        {
            return;
        }
        _line++;
        _wordCount = 0;
        StartNewTurn();
    }

    private void StartNewTurn()
    {
        _turn.Update(v => v + 1);
        _speaker.Value = _line % 2 == 0 ? VoiceTranscriptSpeaker.User : VoiceTranscriptSpeaker.Assistant;
        _text.Value = "";
        _complete.Value = false;
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width:480px;",
            Children =
            [
                new VoiceTranscript
                {
                    Text = _text.Value,
                    Turn = _turn.Value,
                    Speaker = _speaker.Value,
                    IsComplete = _complete.Value,
                },
                new VoiceControls
                {
                    IsActive = _active.Value,
                    IsMuted = _muted.Value,
                    Elapsed = TimeSpan.FromSeconds(_elapsedSec.Value),
                    OnStartRequested = OnStart,
                    OnEndRequested = OnEnd,
                    OnMuteChanged = OnMute,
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
                            OnClick = _ => OnAddWord(),
                            Children = [new UIText("Add a word")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => OnNextTurn(),
                            Children = [new UIText("Next turn")],
                        },
                    ],
                },
                new UIText(_log.Value)
                {
                    Class = "text-xs text-muted text-center",
                    Style = "font-size:13px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c>: session with Reduced motion level override.</summary>
internal sealed partial class VoiceOrbReducedMotionView : Component
{
    protected override Node Build() => new VoiceOrbPreviewView
    {
        MotionLevelOverride = ArcMotionLevel.Reduced,
        ShowStatusAndNote = false,
    };
}
