using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Audio;

/// <summary>
/// Compact AwAUI audio player component bridged to any <see cref="IAudioPlayer"/> (defaulting to
/// <see cref="ArcAudio.CreatePlayer"/>). Renders play/pause, timeline progress bar, waveform bars,
/// elapsed/duration readout, mute toggle, and loop toggle.
/// </summary>
public sealed partial class AudioPlayer : Component
{
    private readonly State<int> _revision = new(0);
    private IAudioPlayer? _ownedPlayer;
    private IAudioPlayer? _subscribedPlayer;
    private AudioSource? _loadedSource;

    public IAudioPlayer? Player { get; set; }
    public AudioSource? Source { get; set; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public bool ShowWaveform { get; set; } = true;
    public float Width { get; set; } = 420f;
    public Action<AudioPlaybackState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public IAudioPlayer ActivePlayer => Player ?? (_ownedPlayer ??= ArcAudio.CreatePlayer());

    protected override void OnUnmount()
    {
        Unsubscribe();
        _ownedPlayer?.Dispose();
        _ownedPlayer = null;
    }

    private void SyncPlayer(IAudioPlayer player)
    {
        if (!ReferenceEquals(_subscribedPlayer, player))
        {
            Unsubscribe();
            _subscribedPlayer = player;
            player.StateChanged += OnPlayerStateChanged;
            player.PositionChanged += OnPlayerTick;
            player.DurationChanged += OnPlayerTick;
        }

        if (Source is not null && !ReferenceEquals(_loadedSource, Source))
        {
            _loadedSource = Source;
            _ = player.LoadAsync(Source);
        }
    }

    private void Unsubscribe()
    {
        if (_subscribedPlayer is not null)
        {
            _subscribedPlayer.StateChanged -= OnPlayerStateChanged;
            _subscribedPlayer.PositionChanged -= OnPlayerTick;
            _subscribedPlayer.DurationChanged -= OnPlayerTick;
            _subscribedPlayer = null;
        }
    }

    private void OnPlayerStateChanged(object? sender, EventArgs e)
    {
        if (_subscribedPlayer is not null)
        {
            OnStateChanged?.Invoke(_subscribedPlayer.State);
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void OnPlayerTick(object? sender, EventArgs e)
    {
        _revision.Value = _revision.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var player = ActivePlayer;
        SyncPlayer(player);

        var tokens = ArcThemeManager.Tokens;
        bool playing = player.State == AudioPlaybackState.Playing;
        double durationSec = Math.Max(0.0, player.Duration.TotalSeconds);
        double positionSec = Math.Clamp(player.Position.TotalSeconds, 0.0, durationSec > 0 ? durationSec : 0.0);
        double progress = durationSec > 0 ? positionSec / durationSec : 0.0;
        float w = Math.Clamp(Width, 240f, 1200f);

        var playBtn = new UIButton
        {
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-accent text-sm font-semibold text-accent-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (player.State == AudioPlaybackState.Playing) player.Pause();
                else player.Play();
            },
            Children = [new UIText(playing ? "❚❚" : "▶")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-audio-play";
        playBtn.Attributes["aria-label"] = playing ? "Pause" : "Play";

        var muteBtn = new UIButton
        {
            Class = "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                player.IsMuted = !player.IsMuted;
                _revision.Value = _revision.Peek() + 1;
            },
            Children = [new UIText(player.IsMuted ? "Muted" : $"{Math.Round(player.Volume * 100)}%")],
        };
        muteBtn.Attributes["type"] = "button";
        muteBtn.Attributes["data-slot"] = "arc-audio-mute";

        var loopBtn = new UIButton
        {
            Class = player.IsLooping
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-secondary hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                player.IsLooping = !player.IsLooping;
                _revision.Value = _revision.Peek() + 1;
            },
            Children = [new UIText("Loop")],
        };
        loopBtn.Attributes["type"] = "button";
        loopBtn.Attributes["data-slot"] = "arc-audio-loop";

        float waveW = MathF.Max(120f, w - 32f);
        var waveform = new PaintSurface((dc, bounds) => DrawWaveform(dc, bounds, (float)progress, tokens.Accent, tokens.BorderStrong))
        {
            Width = waveW,
            Height = ShowWaveform ? 34f : 10f,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", waveW, ShowWaveform ? 34f : 10f),
            Class = "block cursor-pointer",
            OnPointerDown = e =>
            {
                if (durationSec <= 0) return;
                double frac = Math.Clamp(e.Position.X / MathF.Max(1f, waveW), 0.0, 1.0);
                player.Seek(TimeSpan.FromSeconds(frac * durationSec));
            },
        };

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        playBtn,
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-sm font-medium text-foreground truncate", Children = [new UIText(Title ?? "Audio Track")] },
                                new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(Subtitle ?? player.State.ToString())] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children =
                    [
                        new Span { Class = "font-mono text-xs text-secondary", Children = [new UIText($"{FormatTime(player.Position)} / {FormatTime(player.Duration)}")] },
                        muteBtn,
                        loopBtn,
                    ],
                },
            ],
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", w),
            Children = [header, waveform],
        };
        root.Attributes["data-slot"] = "arc-audio-player";
        root.Attributes["data-state"] = player.State.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("flex flex-col gap-2.5 rounded-panel border border-border bg-surface p-3.5 text-foreground shadow-resting", root.Class.Text, Class);
        return root;
    }

    private static string FormatTime(TimeSpan ts)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static void DrawWaveform(DrawingContext dc, Rect bounds, float progress, Color activeColor, Color idleColor)
    {
        int bars = 40;
        float gap = 2f;
        float barW = MathF.Max(2f, (bounds.Width - (bars - 1) * gap) / bars);
        int filledBars = (int)MathF.Round(bars * Math.Clamp(progress, 0f, 1f));

        for (int i = 0; i < bars; i++)
        {
            float amp = 0.25f + 0.7f * MathF.Abs(MathF.Sin(i * 0.48f + 0.7f) * MathF.Cos(i * 0.21f));
            float h = MathF.Max(3f, bounds.Height * amp);
            float x = bounds.Left + i * (barW + gap);
            float y = bounds.Top + (bounds.Height - h) * 0.5f;
            dc.FillRect(new Rect(x, y, barW, h), i < filledBars ? activeColor : idleColor);
        }
    }
}
