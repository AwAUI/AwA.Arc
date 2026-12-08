using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle state of <see cref="DictationButton"/>.</summary>
public enum DictationStatus
{
    Idle = 0,
    Starting = 1,
    Listening = 2,
    Finalizing = 3,
    Error = 4,
}

/// <summary>One scripted dictation phrase with an optional interim guess that corrects on settle.</summary>
public sealed record DictationPhrase(string Text, string? Guess = null);

/// <summary>
/// Voice-to-text composer card with a live animated audio waveform, interim-to-final speech correction,
/// elapsed timer, and one-click send.
/// </summary>
public sealed partial class DictationButton : Component
{
    private const int BarCount = 18;
    private static readonly IReadOnlyList<DictationPhrase> s_defaultPhrases =
    [
        new("Ship the v2.4 release notes to the changelog", "Ship the too point for release notes"),
        new("and notify the design team before 4 PM.", "and notify design team before four."),
    ];

    private readonly State<string> _text = new("");
    private readonly State<DictationStatus> _status = new(DictationStatus.Idle);
    private readonly State<string> _interim = new("");
    private readonly State<double> _elapsedSec = new(0.0);
    private readonly State<int> _waveTick = new(0);
    private readonly State<string?> _error = new((string?)null);
    private readonly float[] _levels = new float[BarCount];

    private IDisposable? _timer;
    private bool _syncedInitial;
    private int _phraseIndex;
    private int _wordStep;
    private double _stepAccum;
    private double _phase;

    /// <summary>Initial or controlled text in the composer.</summary>
    public string? Text { get; set; }

    /// <summary>Placeholder shown when empty.</summary>
    public string Placeholder { get; set; } = "Speak or type a message...";

    /// <summary>Recognizer model badge label.</summary>
    public string ModelName { get; set; } = "Whisper v3";

    /// <summary>Maximum recording duration in seconds before auto-finalizing.</summary>
    public double MaxDurationSeconds { get; set; } = 30.0;

    /// <summary>Optional scripted phrases used by the built-in simulated recognizer.</summary>
    public IReadOnlyList<DictationPhrase>? Phrases { get; set; }

    /// <summary>Automatically starts a demo dictation pass on mount.</summary>
    public bool AutoPlay { get; set; }

    /// <summary>Invoked when the text value changes.</summary>
    public Action<string>? OnTranscriptChanged { get; set; }

    /// <summary>Invoked when a dictation pass commits finalized text.</summary>
    public Action<string>? OnCommitted { get; set; }

    /// <summary>Invoked when dictation status transitions.</summary>
    public Action<DictationStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked when the user sends the composed message.</summary>
    public Action<string>? OnSend { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (AutoPlay && _status.Peek() == DictationStatus.Idle)
        {
            StartDictation();
        }
    }

    protected override void OnUnmount() => StopTimer();

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SetStatus(DictationStatus next)
    {
        if (_status.Peek() == next) return;
        _status.Value = next;
        OnStatusChanged?.Invoke(next);
    }

    private void StartDictation()
    {
        StopTimer();
        _error.Value = null;
        _interim.Value = "";
        _elapsedSec.Value = 0.0;
        _phraseIndex = 0;
        _wordStep = 0;
        _stepAccum = 0.0;
        SetStatus(DictationStatus.Starting);

        var clock = Root?.Clock;
        if (clock is null)
        {
            SetStatus(DictationStatus.Listening);
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(260), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            SetStatus(DictationStatus.Listening);
            RunListeningLoop();
        });
    }

    private void RunListeningLoop()
    {
        if (!IsMounted || Root?.Clock is not { } clock) return;
        var phrases = Phrases is { Count: > 0 } ? Phrases : s_defaultPhrases;

        void ScheduleTick() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(55), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted || _status.Peek() != DictationStatus.Listening) return;

            const double dt = 0.055;
            _phase += dt;
            double nextElapsed = _elapsedSec.Peek() + dt;
            _elapsedSec.Value = nextElapsed;

            // Update syllable-like waveform levels
            bool voiced = _phraseIndex < phrases.Count;
            for (int i = 0; i < BarCount; i++)
            {
                float env = MathF.Sin((i + 0.5f) / BarCount * MathF.PI);
                float wave = voiced
                    ? 0.22f + 0.72f * MathF.Abs(MathF.Sin((float)_phase * 5.2f + i * 0.48f)) * env
                    : 0.08f + 0.06f * MathF.Sin((float)_phase * 3f + i);
                _levels[i] = _levels[i] * 0.55f + Math.Clamp(wave, 0.08f, 1f) * 0.45f;
            }
            _waveTick.Value = _waveTick.Peek() + 1;

            // Advance scripted interim -> corrected words
            _stepAccum += dt;
            if (_stepAccum >= 0.24 && _phraseIndex < phrases.Count)
            {
                _stepAccum = 0;
                var phrase = phrases[_phraseIndex];
                string source = phrase.Guess ?? phrase.Text;
                string[] guessWords = source.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                _wordStep++;

                if (_wordStep <= guessWords.Length)
                {
                    _interim.Value = string.Join(' ', guessWords, 0, _wordStep);
                }
                else if (_wordStep == guessWords.Length + 1 && phrase.Guess is not null)
                {
                    _interim.Value = phrase.Text;
                }
                else
                {
                    AppendSettled(phrase.Text);
                    _interim.Value = "";
                    _phraseIndex++;
                    _wordStep = 0;
                }
            }

            if (_phraseIndex >= phrases.Count || nextElapsed >= Math.Max(3.0, MaxDurationSeconds))
            {
                FinishDictation();
                return;
            }

            ScheduleTick();
        }

        ScheduleTick();
    }

    private void FinishDictation()
    {
        StopTimer();
        SetStatus(DictationStatus.Finalizing);
        string pending = _interim.Peek();
        if (!string.IsNullOrWhiteSpace(pending))
        {
            AppendSettled(pending);
            _interim.Value = "";
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            CommitDone();
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(320), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            CommitDone();
        });
    }

    private void CommitDone()
    {
        Array.Clear(_levels);
        SetStatus(DictationStatus.Idle);
        OnCommitted?.Invoke(_text.Peek());
    }

    private void AppendSettled(string segment)
    {
        string current = _text.Peek();
        string combined = string.IsNullOrWhiteSpace(current)
            ? segment.Trim()
            : current.TrimEnd() + " " + segment.Trim();
        _text.Value = combined;
        OnTranscriptChanged?.Invoke(combined);
    }

    private void HandleSend()
    {
        string msg = _text.Peek().Trim();
        if (msg.Length == 0) return;
        StopTimer();
        _interim.Value = "";
        SetStatus(DictationStatus.Idle);
        OnSend?.Invoke(msg);
        _text.Value = "";
        OnTranscriptChanged?.Invoke("");
    }

    protected override Node Build()
    {
        if (!_syncedInitial && Text is not null)
        {
            _syncedInitial = true;
            _text.Value = Text;
        }

        var tokens = ArcThemeManager.Tokens;
        var status = _status.Value;
        var text = _text.Value;
        var interim = _interim.Value;
        var elapsed = _elapsedSec.Value;
        var error = _error.Value;
        _ = _waveTick.Value;

        bool listening = status is DictationStatus.Starting or DictationStatus.Listening;
        bool busy = status == DictationStatus.Finalizing;

        float[] barSnap = new float[BarCount];
        Array.Copy(_levels, barSnap, BarCount);
        Color barActive = tokens.Accent;
        Color barMuted = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.35f);

        var waveform = new PaintSurface((dc, rect) =>
        {
            float w = rect.Width;
            float h = rect.Height;
            float gap = 3f;
            float barW = Math.Max(2f, (w - gap * (BarCount - 1)) / BarCount);
            float midY = h * 0.5f;
            for (int i = 0; i < BarCount; i++)
            {
                float lv = listening ? Math.Max(0.14f, barSnap[i]) : 0.14f;
                float bh = Math.Max(3f, lv * (h - 4f));
                float bx = i * (barW + gap);
                float by = midY - bh * 0.5f;
                Color c = listening
                    ? ArcSpecialAiParts.WithAlpha(barActive, 0.45f + 0.55f * lv)
                    : barMuted;
                dc.FillRoundRect(new RoundRect(new Rect(bx, by, barW, bh), barW * 0.5f), c);
            }
        })
        {
            Width = 108f,
            Height = 26f,
            Class = "shrink-0",
        };
        waveform.Attributes["data-slot"] = "arc-dictation-button-waveform";

        string statusText = status switch
        {
            DictationStatus.Starting => "Connecting mic...",
            DictationStatus.Listening => FormattableString.Invariant($"Listening · {(int)(elapsed / 60)}:{(int)(elapsed % 60):00}"),
            DictationStatus.Finalizing => "Refining transcript...",
            DictationStatus.Error => error ?? "Microphone unavailable",
            _ => "Click mic to dictate",
        };

        var input = new UIInput
        {
            Value = text,
            Placeholder = Placeholder,
            Class = "min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _text.Value = e.Value;
                OnTranscriptChanged?.Invoke(e.Value);
            },
            OnSubmit = _ => HandleSend(),
        };
        input.Attributes["data-slot"] = "arc-dictation-button-input";

        var micBtn = new UIButton
        {
            Disabled = busy,
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-9 items-center gap-1.5 rounded-pill px-3 text-xs font-medium transition-colors cursor-pointer",
                listening
                    ? "bg-danger text-accent-foreground"
                    : "border border-border bg-surface-muted text-foreground hover:bg-surface-raised"),
            OnClick = _ =>
            {
                if (listening) FinishDictation();
                else StartDictation();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(listening ? ArcIcons.Pause : ArcIcons.Mic, "size-3.5 shrink-0"),
                new UIText(listening ? "Stop" : "Dictate"),
            ],
        };
        micBtn.Attributes["data-slot"] = "arc-dictation-button-mic";

        var sendBtn = new UIButton
        {
            Disabled = string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(interim),
            Class = "inline-flex h-9 items-center gap-1.5 rounded-pill bg-accent px-3.5 text-xs font-medium text-accent-foreground transition-opacity disabled:opacity-40 cursor-pointer",
            OnClick = _ => HandleSend(),
            Children =
            [
                new UIText("Send"),
            ],
        };
        sendBtn.Attributes["data-slot"] = "arc-dictation-button-send";

        var bodyChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Span
                            {
                                Class = ArcSpecialAiParts.Cn(
                                    "size-2 rounded-pill",
                                    listening ? "bg-danger arc-ai-pulse" :
                                    busy ? "bg-warning arc-ai-pulse" :
                                    status == DictationStatus.Error ? "bg-danger" : "bg-success"),
                            },
                            new UIText(statusText) { Class = "text-xs font-medium text-secondary tabular-nums" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            waveform,
                            new Span
                            {
                                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2 py-0.5 text-[11px] text-muted",
                                Children = [new UIText(ModelName)],
                            },
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-border bg-background px-3 py-2",
                Children = [input, micBtn, sendBtn],
            },
        };

        if (!string.IsNullOrEmpty(interim))
        {
            var preview = new Div
            {
                Class = "flex items-center gap-2 rounded-control bg-accent-subtle px-3 py-1.5 text-xs text-secondary",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent"),
                    new UIText(interim) { Class = "italic text-foreground" },
                ],
            };
            preview.Attributes["data-slot"] = "arc-dictation-button-interim";
            bodyChildren.Add(preview);
        }

        var root = new Div { Children = bodyChildren };
        return ArcSpecialAiParts.Style(
            root,
            "arc-dictation-button",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
