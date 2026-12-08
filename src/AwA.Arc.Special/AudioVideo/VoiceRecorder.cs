using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Current composer phase of <see cref="VoiceRecorder"/>.</summary>
public enum VoiceRecorderPhase
{
    Idle,
    Recording,
    Review,
}

/// <summary>Framing variant of <see cref="VoiceRecorder"/>.</summary>
public enum VoiceRecorderVariant
{
    Card,
    Plain,
}

/// <summary>One voice note in a <see cref="VoiceRecorder"/> conversation thread.</summary>
public sealed record VoiceRecorderMessage(
    string Id,
    TimeSpan Duration,
    IReadOnlyList<double> Peaks,
    string? From = null,
    string? Meta = null)
{
    /// <summary>True when sent by someone else.</summary>
    public bool IsIncoming => !string.IsNullOrEmpty(From);
}

/// <summary>Curated sample voice thread for <see cref="VoiceRecorder"/>.</summary>
public static class VoiceRecorderSamples
{
    public const string ContactName = "Tomas Novak";
    public const string Topic = "Garden fence";

    private static readonly VoiceRecorderMessage[] s_thread =
    [
        new("fence-1", TimeSpan.FromSeconds(14),
            [0.12, 0.18, 0.25, 0.34, 0.48, 0.62, 0.57, 0.71, 0.66, 0.44, 0.14, 0.79, 0.86, 0.74, 0.83, 0.68, 0.51, 0.26, 0.12, 0.14, 0.24, 0.37, 0.54, 0.42, 0.18],
            ContactName, "10:12 AM"),
        new("fence-2", TimeSpan.FromSeconds(6),
            [0.12, 0.14, 0.12, 0.21, 0.18, 0.12, 0.16, 0.28, 0.15, 0.12, 0.22, 0.14, 0.39, 0.24, 0.14],
            null, "10:15 AM"),
        new("fence-3", TimeSpan.FromSeconds(9),
            [0.14, 0.77, 0.62, 0.85, 0.73, 0.66, 0.58, 0.49, 0.44, 0.36, 0.29, 0.23, 0.12, 0.12, 0.18, 0.27, 0.34, 0.22, 0.31, 0.20],
            ContactName, "10:16 AM"),
    ];

    /// <summary>Returns the default three-message voice thread.</summary>
    public static IReadOnlyList<VoiceRecorderMessage> Thread() => s_thread;
}

/// <summary>
/// Voice note thread and interactive composer: play/scrub incoming and outgoing voice bubbles,
/// record live takes with an animated waveform, review/scrub takes, and send them into the thread.
/// </summary>
public sealed partial class VoiceRecorder : Component
{
    private static readonly TimeSpan s_tickInterval = TimeSpan.FromMilliseconds(90);
    private static readonly double[] s_fallbackPeaks = [0.22, 0.48, 0.65, 0.35, 0.52, 0.28];

    private readonly Ref<Element> _liveWaveRef = new();
    private readonly Ref<Element> _reviewWaveRef = new();
    private readonly Ref<Element> _activeBubbleWaveRef = new();
    private readonly State<VoiceRecorderPhase> _phase = new(VoiceRecorderPhase.Idle);
    private readonly State<int> _messagesVersion = new(0);
    private readonly State<string?> _playingId = new((string?)null);
    private readonly State<bool> _reviewPlaying = new(false);
    private readonly State<int> _displaySec = new(0);

    private double _playProgress;
    private double _recordElapsed;
    private double _reviewProgress;
    private readonly List<double> _livePeaks = [];
    private List<VoiceRecorderMessage>? _localMessages;
    private IDisposable? _timer;
    private int _takeNumber = 1;

    /// <summary>Initial voice messages in the thread; defaults to <see cref="VoiceRecorderSamples.Thread"/>.</summary>
    public IReadOnlyList<VoiceRecorderMessage>? Messages { get; set; }

    /// <summary>Header contact name (default "Tomas Novak").</summary>
    public string ContactName { get; set; } = VoiceRecorderSamples.ContactName;

    /// <summary>Header topic subtitle (default "Garden fence").</summary>
    public string Topic { get; set; } = VoiceRecorderSamples.Topic;

    /// <summary>Maximum allowed recording duration (default 2 minutes).</summary>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Framing variant (Card or Plain).</summary>
    public VoiceRecorderVariant Variant { get; set; } = VoiceRecorderVariant.Card;

    /// <summary>Accessible label for the voice recorder.</summary>
    public string Label { get; set; } = "Voice messages";

    /// <summary>Invoked when a recorded take is sent.</summary>
    public Action<VoiceRecorderMessage>? OnMessageSent { get; set; }

    /// <summary>Invoked when a recording or review take is discarded.</summary>
    public Action<VoiceRecorderMessage>? OnCancelled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var phase = _phase.Value;
        _ = _messagesVersion.Value;
        _ = _displaySec.Value;
        var messages = ResolveMessages();
        string? playingId = _playingId.Value;
        bool reviewPlaying = _reviewPlaying.Value;

        bool needsTimer = phase == VoiceRecorderPhase.Recording || playingId is not null || (phase == VoiceRecorderPhase.Review && reviewPlaying);
        if (needsTimer) EnsureTimer();
        else StopTimer();

        var tokens = ArcThemeManager.Tokens;

        // Header
        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-8 shrink-0 items-center justify-center rounded-pill bg-surface-muted text-xs font-semibold text-foreground",
                            Children = [new UIText(InitialsOf(ContactName))],
                        },
                        new Div
                        {
                            Class = "flex min-w-0 flex-col",
                            Children =
                            [
                                new UIText(ContactName) { Class = "truncate text-sm font-semibold text-foreground" },
                                new UIText(Topic) { Class = "truncate text-xs text-muted" },
                            ],
                        },
                    ],
                },
                new UIText(FormattableString.Invariant($"{messages.Count} notes"))
                {
                    Class = "text-xs text-muted tabular-nums shrink-0",
                },
            ],
        };

        // Message thread
        var threadList = new Div { Class = "flex flex-col gap-3 px-4 py-3.5 max-h-[280px] overflow-y-auto" };
        threadList.Attributes["data-slot"] = "arc-voice-recorder-thread";

        for (int i = 0; i < messages.Count; i++)
        {
            var msg = messages[i];
            bool isPlaying = string.Equals(playingId, msg.Id, StringComparison.Ordinal);
            double prog = isPlaying ? _playProgress : 0.0;
            threadList.Children.Add(BuildBubble(msg, isPlaying, prog, tokens));
        }

        // Composer footer
        var composer = BuildComposer(phase, _recordElapsed, reviewPlaying, _reviewProgress, tokens);

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = [header, threadList, composer],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-voice-recorder",
            Variant == VoiceRecorderVariant.Card
                ? "flex w-full max-w-[380px] flex-col overflow-hidden rounded-surface border border-border bg-surface-raised text-foreground shadow-raised"
                : "flex w-full max-w-[380px] flex-col text-foreground",
            Class,
            Rest);
    }

    private Node BuildBubble(VoiceRecorderMessage msg, bool isPlaying, double progress, ArcDesignTokens tokens)
    {
        bool incoming = msg.IsIncoming;
        Color activeBar = incoming ? tokens.Accent : tokens.Background;
        Color idleBar = incoming
            ? ArcSpecialParts.WithAlpha(tokens.TextMuted, 0.35f)
            : ArcSpecialParts.WithAlpha(tokens.Background, 0.38f);

        var wave = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.Tokens;
            bool act = string.Equals(_playingId.Peek(), msg.Id, StringComparison.Ordinal);
            Color aBar = incoming ? t.Accent : t.Background;
            Color iBar = incoming ? ArcSpecialParts.WithAlpha(t.TextMuted, 0.35f) : ArcSpecialParts.WithAlpha(t.Background, 0.38f);
            DrawPeaks(ctx.DrawingContext, ctx.ContentBox, msg.Peaks, act ? (float)_playProgress : 0f, aBar, iBar);
        })
        {
            Ref = isPlaying ? _activeBubbleWaveRef : null,
            Width = 152f,
            Height = 28f,
            Class = "block flex-1 cursor-pointer",
            Style = "width:152px;height:28px;",
            OnPointerDown = e =>
            {
                if (e.CurrentTarget is null) return;
                var b = e.CurrentTarget.BoundingRect;
                if (!b.IsFinite || b.Width <= 0f) b = e.CurrentTarget.GetBoundingClientRect();
                if (b.Width <= 1f) return;
                double ratio = Math.Clamp((e.Position.X - b.Left) / b.Width, 0.0, 1.0);
                _playProgress = ratio;
                _playingId.Value = msg.Id;
                (_activeBubbleWaveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
        };

        var playBtn = new UIButton
        {
            AriaLabel = isPlaying ? "Pause voice note" : "Play voice note",
            Class = incoming
                ? "inline-flex size-8 shrink-0 items-center justify-center rounded-pill bg-foreground text-background hover:opacity-90 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "inline-flex size-8 shrink-0 items-center justify-center rounded-pill bg-background text-foreground hover:opacity-90 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleMessagePlay(msg.Id),
            Children = [ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5 pointer-events-none")],
        };
        playBtn.Attributes["type"] = "button";

        var shownTime = isPlaying
            ? ArcSpecialParts.FormatDuration(TimeSpan.FromSeconds(msg.Duration.TotalSeconds * progress))
            : ArcSpecialParts.FormatDuration(msg.Duration);

        var pill = new Div
        {
            Class = incoming
                ? "flex items-center gap-2.5 rounded-[20px] rounded-bl-[6px] bg-surface-muted px-3 py-2 text-foreground"
                : "flex items-center gap-2.5 rounded-[20px] rounded-br-[6px] bg-foreground px-3 py-2 text-background",
            Children =
            [
                playBtn,
                wave,
                new UIText(shownTime)
                {
                    Class = incoming
                        ? "text-[11px] font-medium text-secondary tabular-nums shrink-0"
                        : "text-[11px] font-medium opacity-80 tabular-nums shrink-0",
                },
            ],
        };
        pill.Attributes["data-slot"] = "arc-voice-recorder-bubble";

        var col = new Div
        {
            Class = incoming ? "flex flex-col items-start gap-1" : "flex flex-col items-end gap-1",
            Children = string.IsNullOrEmpty(msg.Meta)
                ? [pill]
                : [pill, new UIText(msg.Meta) { Class = "px-1 text-[10px] text-muted tabular-nums" }],
        };

        if (!incoming)
        {
            return new Div { Key = msg.Id, Class = "flex justify-end", Children = [col] };
        }

        return new Div
        {
            Key = msg.Id,
            Class = "flex items-end gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex size-7 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-[10px] font-semibold text-accent mb-4",
                    Children = [new UIText(InitialsOf(msg.From ?? ContactName))],
                },
                col,
            ],
        };
    }

    private Node BuildComposer(VoiceRecorderPhase phase, double recordElapsed, bool reviewPlaying, double reviewProgress, ArcDesignTokens tokens)
    {
        if (phase == VoiceRecorderPhase.Idle)
        {
            var micBtn = new UIButton
            {
                AriaLabel = "Start voice recording",
                Class = "inline-flex size-10 shrink-0 items-center justify-center rounded-pill bg-accent text-accent-foreground shadow-resting hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StartRecording(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.Mic, "size-4 pointer-events-none")],
            };
            micBtn.Attributes["type"] = "button";
            micBtn.Attributes["data-slot"] = "arc-voice-recorder-record";

            return new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface px-4 py-3",
                Children =
                [
                    new UIText("Tap the mic to record a voice note") { Class = "text-xs text-muted" },
                    micBtn,
                ],
            };
        }

        var discardBtn = new UIButton
        {
            AriaLabel = "Discard take",
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-secondary hover:bg-danger-subtle hover:text-danger transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => DiscardTake(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Trash2, "size-4 pointer-events-none")],
        };
        discardBtn.Attributes["type"] = "button";
        discardBtn.Attributes["data-slot"] = "arc-voice-recorder-discard";

        if (phase == VoiceRecorderPhase.Recording)
        {
            var liveWave = new DrawingSurface(ctx =>
            {
                var t = ArcThemeManager.Tokens;
                DrawPeaks(ctx.DrawingContext, ctx.ContentBox, _livePeaks, 1f, t.Danger, ArcSpecialParts.WithAlpha(t.Danger, 0.25f));
            })
            {
                Ref = _liveWaveRef,
                Width = 172f,
                Height = 28f,
                Class = "block flex-1",
                Style = "width:172px;height:28px;",
            };

            var stopBtn = new UIButton
            {
                AriaLabel = "Stop recording",
                Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-danger text-accent-foreground shadow-resting hover:opacity-90 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StopRecording(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.Square, "size-3.5 pointer-events-none")],
            };
            stopBtn.Attributes["type"] = "button";
            stopBtn.Attributes["data-slot"] = "arc-voice-recorder-stop";

            return new Div
            {
                Class = "flex items-center gap-2.5 border-t border-border-subtle bg-surface px-3.5 py-2.5",
                Children =
                [
                    discardBtn,
                    new Div
                    {
                        Class = "flex flex-1 items-center gap-2 rounded-pill border border-border bg-surface-raised px-3 py-1.5",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-pill bg-danger arc-special-pulse shrink-0" },
                            new UIText(ArcSpecialParts.FormatDuration(TimeSpan.FromSeconds(recordElapsed)))
                            {
                                Class = "text-xs font-semibold text-foreground tabular-nums shrink-0",
                            },
                            liveWave,
                        ],
                    },
                    stopBtn,
                ],
            };
        }

        // Review phase
        var reviewPlayBtn = new UIButton
        {
            AriaLabel = reviewPlaying ? "Pause review" : "Play review",
            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-pill bg-foreground text-background cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                if (_reviewProgress >= 0.99) _reviewProgress = 0.0;
                _reviewPlaying.Value = !reviewPlaying;
            },
            Children = [ArcSpecialParts.Glyph(reviewPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3 pointer-events-none")],
        };
        reviewPlayBtn.Attributes["type"] = "button";

        var reviewWave = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.Tokens;
            DrawPeaks(ctx.DrawingContext, ctx.ContentBox, _livePeaks, (float)_reviewProgress, t.Accent, ArcSpecialParts.WithAlpha(t.TextMuted, 0.35f));
        })
        {
            Ref = _reviewWaveRef,
            Width = 152f,
            Height = 28f,
            Class = "block flex-1 cursor-pointer",
            Style = "width:152px;height:28px;",
            OnPointerDown = e =>
            {
                if (e.CurrentTarget is null) return;
                var b = e.CurrentTarget.BoundingRect;
                if (!b.IsFinite || b.Width <= 0f) b = e.CurrentTarget.GetBoundingClientRect();
                if (b.Width <= 1f) return;
                _reviewProgress = Math.Clamp((e.Position.X - b.Left) / b.Width, 0.0, 1.0);
                (_reviewWaveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
        };

        var sendBtn = new UIButton
        {
            AriaLabel = "Send voice note",
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-accent text-accent-foreground shadow-resting hover:bg-accent-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SendTake(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Send, "size-4 pointer-events-none")],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-voice-recorder-send";

        return new Div
        {
            Class = "flex items-center gap-2.5 border-t border-border-subtle bg-surface px-3.5 py-2.5",
            Children =
            [
                discardBtn,
                new Div
                {
                    Class = "flex flex-1 items-center gap-2 rounded-pill border border-border bg-surface-raised px-2.5 py-1.5",
                    Children =
                    [
                        reviewPlayBtn,
                        reviewWave,
                        new UIText(ArcSpecialParts.FormatDuration(TimeSpan.FromSeconds(Math.Max(1.0, recordElapsed))))
                        {
                            Class = "text-[11px] font-medium text-secondary tabular-nums shrink-0",
                        },
                    ],
                },
                sendBtn,
            ],
        };
    }

    private List<VoiceRecorderMessage> ResolveMessages()
    {
        if (_localMessages is not null) return _localMessages;
        var source = Messages is { Count: > 0 } m ? m : VoiceRecorderSamples.Thread();
        _localMessages = new List<VoiceRecorderMessage>(source);
        return _localMessages;
    }

    private void ToggleMessagePlay(string id)
    {
        if (string.Equals(_playingId.Peek(), id, StringComparison.Ordinal))
        {
            _playingId.Value = null;
            return;
        }
        _reviewPlaying.Value = false;
        _playProgress = 0.0;
        _playingId.Value = id;
        _displaySec.Value = 0;
    }

    private void StartRecording()
    {
        _playingId.Value = null;
        _reviewPlaying.Value = false;
        _livePeaks.Clear();
        _livePeaks.Add(0.18);
        _recordElapsed = 0.0;
        _displaySec.Value = 0;
        _phase.Value = VoiceRecorderPhase.Recording;
    }

    private void StopRecording()
    {
        if (_livePeaks.Count < 8)
        {
            for (int i = _livePeaks.Count; i < 16; i++)
            {
                _livePeaks.Add(SampleVoice(_takeNumber, i));
            }
        }
        if (_recordElapsed < 1.0) _recordElapsed = 2.0;
        _reviewProgress = 0.0;
        _reviewPlaying.Value = false;
        _phase.Value = VoiceRecorderPhase.Review;
    }

    private void DiscardTake()
    {
        var discarded = BuildTakeMessage();
        _livePeaks.Clear();
        _recordElapsed = 0.0;
        _reviewPlaying.Value = false;
        _phase.Value = VoiceRecorderPhase.Idle;
        OnCancelled?.Invoke(discarded);
    }

    private void SendTake()
    {
        var sent = BuildTakeMessage();
        ResolveMessages().Add(sent);
        _messagesVersion.Update(v => v + 1);
        _takeNumber++;
        _livePeaks.Clear();
        _recordElapsed = 0.0;
        _reviewPlaying.Value = false;
        _phase.Value = VoiceRecorderPhase.Idle;
        OnMessageSent?.Invoke(sent);
    }

    private VoiceRecorderMessage BuildTakeMessage()
    {
        double dur = Math.Max(1.0, _recordElapsed);
        var peaks = _livePeaks.Count > 0 ? _livePeaks.ToArray() : s_fallbackPeaks;
        return new VoiceRecorderMessage(
            ArcSpecialParts.NextId("voice"),
            TimeSpan.FromSeconds(dur),
            peaks,
            null,
            "Just now");
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_tickInterval, Tick);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void Tick()
    {
        _timer = null;
        double dt = s_tickInterval.TotalSeconds;
        var phase = _phase.Peek();

        if (phase == VoiceRecorderPhase.Recording)
        {
            _recordElapsed += dt;
            _livePeaks.Add(SampleVoice(_takeNumber, _livePeaks.Count));
            if (_livePeaks.Count > 40) _livePeaks.RemoveAt(0);
            int sec = (int)Math.Floor(_recordElapsed);
            if (sec != _displaySec.Peek()) _displaySec.Value = sec;
            (_liveWaveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (_recordElapsed >= MaxDuration.TotalSeconds)
            {
                StopRecording();
                return;
            }
            EnsureTimer();
            return;
        }

        if (phase == VoiceRecorderPhase.Review && _reviewPlaying.Peek())
        {
            double dur = Math.Max(1.0, _recordElapsed);
            double next = _reviewProgress + dt / dur;
            if (next >= 1.0)
            {
                _reviewProgress = 0.0;
                _reviewPlaying.Value = false;
            }
            else
            {
                _reviewProgress = next;
                EnsureTimer();
            }
            (_reviewWaveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }

        string? pid = _playingId.Peek();
        if (pid is not null)
        {
            var msgs = ResolveMessages();
            double dur = 8.0;
            for (int i = 0; i < msgs.Count; i++)
            {
                if (string.Equals(msgs[i].Id, pid, StringComparison.Ordinal))
                {
                    dur = Math.Max(1.0, msgs[i].Duration.TotalSeconds);
                    break;
                }
            }
            double next = _playProgress + dt / dur;
            if (next >= 1.0)
            {
                _playProgress = 0.0;
                _playingId.Value = null;
            }
            else
            {
                _playProgress = next;
                int sec = (int)Math.Floor(next * dur);
                if (sec != _displaySec.Peek()) _displaySec.Value = sec;
                EnsureTimer();
            }
            (_activeBubbleWaveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private static double SampleVoice(int take, int sample)
    {
        double t = sample * 0.09;
        double phrase = Math.Sin(t * 2.1 + take * 1.3) * Math.Sin(t * 0.85 + take * 0.7);
        double syllable = 0.5 + 0.5 * Math.Sin(t * 11.4 + sample * 0.4 + take);
        double level = phrase > -0.15 ? 0.22 + 0.72 * syllable * Math.Abs(phrase) : 0.12;
        return Math.Clamp(level, 0.12, 0.96);
    }

    private static void DrawPeaks(DrawingContext dc, Rect rect, IReadOnlyList<double> peaks, float progress, Color active, Color idle)
    {
        if (rect.Width <= 4f || rect.Height <= 4f || peaks.Count == 0) return;
        int count = Math.Min(peaks.Count, 32);
        float gap = 2.2f;
        float barW = MathF.Max(2f, (rect.Width - gap * (count - 1)) / count);
        float midY = rect.Center.Y;
        float maxH = rect.Height - 4f;

        for (int i = 0; i < count; i++)
        {
            int src = count == peaks.Count ? i : (int)(i / (double)count * peaks.Count);
            float amp = Math.Clamp((float)peaks[src], 0.12f, 1f);
            float h = MathF.Max(3.5f, amp * maxH);
            float x = rect.Left + i * (barW + gap);
            float y = midY - h * 0.5f;
            bool filled = (i + 0.5f) / count <= progress;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, h), barW * 0.5f), filled ? active : idle);
        }
    }

    private static string InitialsOf(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "V";
        string[] parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return FormattableString.Invariant($"{char.ToUpperInvariant(parts[0][0])}");
        return FormattableString.Invariant($"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}");
    }
}
