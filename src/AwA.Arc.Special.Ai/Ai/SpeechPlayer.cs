using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Playback state of <see cref="SpeechPlayer"/>.</summary>
public enum SpeechPlayerState
{
    Idle,
    Playing,
    Paused,
    Finished,
}

/// <summary>Playback rate presets for <see cref="SpeechPlayer"/>.</summary>
public enum SpeechSpeed
{
    Normal,
    OneAndHalf,
    Twice,
}

/// <summary>Voice option selectable inside <see cref="SpeechPlayer"/>.</summary>
public sealed record SpeechVoice(string Id, string Name, string? Description = null);

/// <summary>
/// AI read-aloud speech player with interactive PaintSurface audio waveform scrubber,
/// synchronized word-by-word transcript highlight, voice picker, and playback speed control.
/// </summary>
public sealed partial class SpeechPlayer : Component
{
    private static readonly SpeechVoice[] s_defaultVoices =
    [
        new("ava", "Ava", "Warm & clear"),
        new("noah", "Noah", "Calm narrator"),
        new("clara", "Clara", "Crisp & upbeat"),
    ];

    private static readonly float[] s_waveHeights =
    [
        0.35f, 0.58f, 0.82f, 0.48f, 0.92f, 0.65f, 0.42f, 0.78f, 0.95f, 0.62f,
        0.38f, 0.72f, 0.88f, 0.54f, 0.46f, 0.84f, 0.96f, 0.68f, 0.40f, 0.76f,
        0.86f, 0.52f, 0.64f, 0.90f, 0.70f, 0.44f, 0.60f, 0.80f, 0.50f, 0.36f,
    ];

    private readonly State<SpeechPlayerState> _state = new(SpeechPlayerState.Idle);
    private readonly State<double> _positionSec = new(0.0);
    private readonly State<SpeechSpeed> _speed = new(SpeechSpeed.Normal);
    private readonly State<string> _voiceId = new("ava");
    private readonly Ref<Element> _waveRef = new();
    private IDisposable? _timer;

    public string AuthorName { get; set; } = "Arc Assistant";
    public string Text { get; set; } = "Streaming audio synthesis pairs word-level alignment timings with a lightweight waveform scrubber so readers can jump directly to any phrase.";
    public IReadOnlyList<SpeechVoice>? Voices { get; set; }
    public double DurationSeconds { get; set; } = 9.0;
    public Action<SpeechPlayerState>? OnStateChanged { get; set; }
    public Action<SpeechVoice>? OnVoiceChanged { get; set; }
    public Action<SpeechSpeed>? OnSpeedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var voices = Voices ?? s_defaultVoices;
        var state = _state.Value;
        var speed = _speed.Value;
        string voiceId = _voiceId.Value;
        double duration = Math.Max(1.0, DurationSeconds);
        double pos = Math.Clamp(_positionSec.Value, 0.0, duration);
        double progress = pos / duration;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            var clock = Root?.Clock;
            if (state != SpeechPlayerState.Playing || clock is null) return null;

            double rate = RateMultiplier(speed);
            void Tick()
            {
                double next = _positionSec.Peek() + 0.08 * rate;
                if (next >= duration)
                {
                    _positionSec.Value = duration;
                    _state.Value = SpeechPlayerState.Finished;
                    OnStateChanged?.Invoke(SpeechPlayerState.Finished);
                    _timer = null;
                    return;
                }
                _positionSec.Value = next;
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(80), Tick);
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(80), Tick);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, state, speed, duration);

        string[] words = (Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int activeWord = state == SpeechPlayerState.Idle
            ? -1
            : Math.Clamp((int)Math.Floor(progress * words.Length), 0, Math.Max(0, words.Length - 1));

        var transcript = new Div { Class = "flex flex-wrap gap-x-1 gap-y-0.5 text-xs leading-relaxed" };
        transcript.Attributes["data-slot"] = "arc-speech-player-transcript";
        for (int i = 0; i < words.Length; i++)
        {
            bool isCurrent = i == activeWord && state != SpeechPlayerState.Finished;
            bool isSpoken = activeWord >= 0 && i < activeWord;
            transcript.Children.Add(new UIText(words[i])
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded px-0.5 transition-colors",
                    isCurrent
                        ? "bg-accent-subtle text-accent font-medium"
                        : isSpoken
                            ? "text-foreground"
                            : "text-secondary"),
            });
        }

        const float waveW = 320f;
        const float waveH = 34f;
        var waveSurface = new PaintSurface((dc, rect) => DrawWaveform(dc, rect, (float)progress, state == SpeechPlayerState.Playing, tokens))
        {
            Ref = _waveRef,
            Width = waveW,
            Height = waveH,
            Style = FormattableString.Invariant($"width: {waveW:0.##}px; height: {waveH:0.##}px;"),
            Class = "block cursor-pointer",
            OnPointerDown = e => SeekAtPointer(e, duration),
        };
        waveSurface.Attributes["data-slot"] = "arc-speech-player-waveform";

        var playBtn = new UIButton
        {
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-accent text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            OnClick = _ => TogglePlay(),
            Children = [ArcSpecialAiParts.Glyph(state == SpeechPlayerState.Playing ? ArcIcons.Pause : ArcIcons.Play, "size-4")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["aria-label"] = state == SpeechPlayerState.Playing ? "Pause speech" : "Play speech";
        playBtn.Attributes["data-slot"] = "arc-speech-player-play";

        string speedLabel = speed switch
        {
            SpeechSpeed.OneAndHalf => "1.5x",
            SpeechSpeed.Twice => "2x",
            _ => "1x",
        };

        var speedBtn = new UIButton
        {
            Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface-muted/60 px-2 py-1 text-[11px] font-semibold tabular-nums text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => CycleSpeed(),
            Children = [new UIText(speedLabel)],
        };
        speedBtn.Attributes["type"] = "button";
        speedBtn.Attributes["data-slot"] = "arc-speech-player-speed";

        var voicesRow = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        voicesRow.Attributes["data-slot"] = "arc-speech-player-voices";
        for (int i = 0; i < voices.Count; i++)
        {
            var voice = voices[i];
            bool active = string.Equals(voice.Id, voiceId, StringComparison.Ordinal);
            var vBtn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2.5 py-0.5 text-[11px] font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _voiceId.Value = voice.Id;
                    OnVoiceChanged?.Invoke(voice);
                },
                Children = [new UIText(voice.Name)],
            };
            vBtn.Attributes["type"] = "button";
            vBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            voicesRow.Children.Add(vBtn);
        }

        var playerBar = new Div
        {
            Class = "flex items-center gap-3 rounded-control border border-border-subtle bg-surface-muted/40 px-3 py-2",
            Children =
            [
                playBtn,
                new Div
                {
                    Class = "flex flex-1 flex-col gap-1 min-w-0",
                    Children =
                    [
                        waveSurface,
                        new Div
                        {
                            Class = "flex items-center justify-between text-[10px] tabular-nums text-muted",
                            Children =
                            [
                                new UIText(FormatTime(pos)),
                                new UIText(FormatTime(duration)),
                            ],
                        },
                    ],
                },
                speedBtn,
            ],
        };

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-xs font-medium text-foreground",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Volume2, "size-3.5 shrink-0 text-accent"),
                        new UIText(AuthorName),
                    ],
                },
                voicesRow,
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div { Children = [header, transcript, playerBar] },
            "arc-speech-player",
            "flex w-full max-w-[500px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void TogglePlay()
    {
        var current = _state.Peek();
        if (current == SpeechPlayerState.Playing)
        {
            _state.Value = SpeechPlayerState.Paused;
            OnStateChanged?.Invoke(SpeechPlayerState.Paused);
            return;
        }
        if (current == SpeechPlayerState.Finished)
        {
            _positionSec.Value = 0.0;
        }
        _state.Value = SpeechPlayerState.Playing;
        OnStateChanged?.Invoke(SpeechPlayerState.Playing);
    }

    private void CycleSpeed()
    {
        var next = _speed.Peek() switch
        {
            SpeechSpeed.Normal => SpeechSpeed.OneAndHalf,
            SpeechSpeed.OneAndHalf => SpeechSpeed.Twice,
            _ => SpeechSpeed.Normal,
        };
        _speed.Value = next;
        OnSpeedChanged?.Invoke(next);
    }

    private void SeekAtPointer(PointerEvent e, double duration)
    {
        if (_waveRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        float ratio = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0f, 1f);
        _positionSec.Value = ratio * duration;
        if (_state.Peek() == SpeechPlayerState.Finished)
        {
            _state.Value = SpeechPlayerState.Paused;
        }
    }

    private static void DrawWaveform(DrawingContext dc, Rect rect, float progress, bool playing, ArcDesignTokens tokens)
    {
        int count = s_waveHeights.Length;
        float gap = 3f;
        float barW = MathF.Max(2f, (rect.Width - gap * (count - 1)) / count);
        float midY = rect.Top + rect.Height * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float frac = (float)i / Math.Max(1, count - 1);
            bool active = frac <= progress;
            float pulse = playing && active ? 0.08f * MathF.Sin(progress * 28f + i * 0.6f) : 0f;
            float bh = Math.Clamp(s_waveHeights[i] + pulse, 0.2f, 1f) * (rect.Height - 4f);
            float x = rect.Left + i * (barW + gap);
            var barRect = new Rect(x, midY - bh * 0.5f, barW, bh);
            Color fill = active ? tokens.Accent : ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, 0.55f);
            dc.FillRoundRect(new RoundRect(barRect, barW * 0.5f), fill);
        }
    }

    private static double RateMultiplier(SpeechSpeed speed) => speed switch
    {
        SpeechSpeed.OneAndHalf => 1.5,
        SpeechSpeed.Twice => 2.0,
        _ => 1.0,
    };

    private static string FormatTime(double seconds)
    {
        int total = Math.Max(0, (int)Math.Round(seconds));
        int mins = total / 60;
        int secs = total % 60;
        return FormattableString.Invariant($"{mins}:{secs:00}");
    }
}
