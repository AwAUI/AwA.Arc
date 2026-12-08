using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Video;

/// <summary>
/// Full video player component combining <see cref="VideoSurface"/>, <see cref="VideoCaptionLayer"/>,
/// chapter markers and navigation (<see cref="VideoChapters"/>), seek bar, speed/mute/loop/caption controls.
/// </summary>
public sealed partial class VideoPlayer : Component
{
    private static readonly double[] s_rates = [0.5, 1.0, 1.25, 1.5, 2.0];

    private readonly State<int> _revision = new(0);
    private readonly State<int> _selectedCaptionIndex = new(-1);
    private IVideoPlayer? _ownedPlayer;
    private IVideoPlayer? _subscribedPlayer;
    private VideoSource? _loadedSource;
    private bool _captionDefaultApplied;

    public IVideoPlayer? Player { get; set; }
    public VideoSource? Source { get; set; }
    public IReadOnlyList<VideoTextTrack>? TextTracks { get; set; }
    public VideoStretchMode Stretch { get; set; } = VideoStretchMode.Contain;
    public float Width { get; set; } = 680f;
    public float Height { get; set; } = 382f;
    public bool ShowControls { get; set; } = true;
    public double CaptionFontScale { get; set; } = 1.0;
    public Action<VideoPlaybackState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public IVideoPlayer ActivePlayer => Player ?? (_ownedPlayer ??= ArcVideo.CreatePlayer());

    public VideoTextTrack? ActiveCaptionTrack
    {
        get
        {
            var captions = GetCaptionTracks();
            int idx = _selectedCaptionIndex.Peek();
            return idx >= 0 && idx < captions.Count ? captions[idx] : null;
        }
    }

    public IReadOnlyList<VideoCue> Chapters
    {
        get
        {
            var tracks = TextTracks;
            if (tracks is null) return [];
            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i].Kind == VideoTextTrackKind.Chapters) return tracks[i].Cues;
            }
            return [];
        }
    }

    public VideoCue? CurrentChapter => VideoChapters.At(Chapters, ActivePlayer.Position);

    protected override void OnUnmount()
    {
        Unsubscribe();
        _ownedPlayer?.Dispose();
        _ownedPlayer = null;
    }

    public void NextChapter()
    {
        if (VideoChapters.NextStart(Chapters, ActivePlayer.Position) is { } target)
        {
            ActivePlayer.Seek(target);
        }
    }

    public void PreviousChapter()
    {
        if (VideoChapters.PreviousStart(Chapters, ActivePlayer.Position) is { } target)
        {
            ActivePlayer.Seek(target);
        }
    }

    public void SelectCaptionTrack(int index)
    {
        var captions = GetCaptionTracks();
        _selectedCaptionIndex.Value = index >= 0 && index < captions.Count ? index : -1;
    }

    private List<VideoTextTrack> GetCaptionTracks()
    {
        var list = new List<VideoTextTrack>();
        if (TextTracks is not null)
        {
            foreach (var t in TextTracks)
            {
                if (t.Kind is VideoTextTrackKind.Captions or VideoTextTrackKind.Subtitles) list.Add(t);
            }
        }
        return list;
    }

    private void SyncPlayer(IVideoPlayer player)
    {
        if (!ReferenceEquals(_subscribedPlayer, player))
        {
            Unsubscribe();
            _subscribedPlayer = player;
            player.StateChanged += OnPlayerStateChanged;
            player.PositionChanged += OnPlayerUpdated;
            player.DurationChanged += OnPlayerUpdated;
            player.FrameReady += OnPlayerUpdated;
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
            _subscribedPlayer.PositionChanged -= OnPlayerUpdated;
            _subscribedPlayer.DurationChanged -= OnPlayerUpdated;
            _subscribedPlayer.FrameReady -= OnPlayerUpdated;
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

    private void OnPlayerUpdated(object? sender, EventArgs e)
    {
        _revision.Value = _revision.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var player = ActivePlayer;
        SyncPlayer(player);

        var captionTracks = GetCaptionTracks();
        if (!_captionDefaultApplied && captionTracks.Count > 0)
        {
            _captionDefaultApplied = true;
            int defIdx = captionTracks.FindIndex(t => t.IsDefault);
            if (defIdx >= 0) _selectedCaptionIndex.Value = defIdx;
        }

        int capIdx = _selectedCaptionIndex.Value;
        var activeCaptionTrack = capIdx >= 0 && capIdx < captionTracks.Count ? captionTracks[capIdx] : null;
        var activeCues = activeCaptionTrack?.GetActiveCues(player.Position) ?? [];
        var chapters = Chapters;
        var currentChapter = VideoChapters.At(chapters, player.Position);

        float w = Math.Clamp(Width, 240f, 2560f);
        float h = Math.Clamp(Height, 140f, 1440f);
        var tokens = ArcThemeManager.Tokens;

        var stage = new Div
        {
            Class = "relative overflow-hidden bg-black",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            Children =
            [
                new VideoSurface { Player = player, Stretch = Stretch, Width = w, Height = h },
                new VideoCaptionLayer { ActiveCues = activeCues, FontScale = CaptionFontScale },
            ],
        };

        var rootChildren = new NodeList(2) { stage };

        if (ShowControls)
        {
            double durSec = Math.Max(0.0, player.Duration.TotalSeconds);
            double posSec = Math.Clamp(player.Position.TotalSeconds, 0.0, durSec > 0 ? durSec : 0.0);
            float progress = durSec > 0 ? (float)(posSec / durSec) : 0f;
            float seekW = MathF.Max(120f, w - 24f);

            var seekSurface = new PaintSurface((dc, bounds) => DrawSeekBar(dc, bounds, progress, chapters, durSec, tokens.Accent, tokens.BorderStrong))
            {
                Width = seekW,
                Height = 14f,
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 14px;", seekW),
                Class = "block cursor-pointer",
                OnPointerDown = e =>
                {
                    if (durSec <= 0) return;
                    double frac = Math.Clamp(e.Position.X / MathF.Max(1f, seekW), 0.0, 1.0);
                    player.Seek(TimeSpan.FromSeconds(frac * durSec));
                },
            };

            bool playing = player.State == VideoPlaybackState.Playing;
            var leftControls = new NodeList
            {
                CtrlBtn(playing ? "Pause" : "Play", () => { if (player.State == VideoPlaybackState.Playing) player.Pause(); else player.Play(); }, slot: "arc-video-play"),
                new Span { Class = "font-mono text-xs text-secondary px-1", Children = [new UIText($"{FormatTime(player.Position)} / {FormatTime(player.Duration)}")] },
            };

            if (currentChapter is not null)
            {
                var chap = new Span
                {
                    Class = "text-xs font-medium text-foreground truncate max-w-[180px]",
                    Children = [new UIText("· " + currentChapter.Text)],
                };
                chap.Attributes["data-slot"] = "arc-video-chapter";
                leftControls.Add(chap);
            }

            var rightControls = new NodeList();
            if (chapters.Count > 0)
            {
                rightControls.Add(CtrlBtn("⏮", PreviousChapter, slot: "arc-video-prev-chapter"));
                rightControls.Add(CtrlBtn("⏭", NextChapter, slot: "arc-video-next-chapter"));
            }

            if (captionTracks.Count > 0)
            {
                string ccLabel = activeCaptionTrack is not null ? $"CC: {activeCaptionTrack.DisplayLabel}" : "CC: Off";
                rightControls.Add(CtrlBtn(ccLabel, () =>
                {
                    int next = capIdx + 1;
                    _selectedCaptionIndex.Value = next >= captionTracks.Count ? -1 : next;
                }, active: activeCaptionTrack is not null, slot: "arc-video-cc"));
            }

            rightControls.Add(CtrlBtn($"{player.PlaybackRate:0.##}x", () =>
            {
                int curIdx = Array.FindIndex(s_rates, r => Math.Abs(r - player.PlaybackRate) < 0.05);
                player.PlaybackRate = s_rates[(curIdx + 1) % s_rates.Length];
                _revision.Value = _revision.Peek() + 1;
            }, slot: "arc-video-rate"));

            rightControls.Add(CtrlBtn(player.IsMuted ? "Muted" : "Audio", () =>
            {
                player.IsMuted = !player.IsMuted;
                _revision.Value = _revision.Peek() + 1;
            }, slot: "arc-video-mute"));

            var controls = new Div
            {
                Class = "flex flex-col gap-2 border-t border-border bg-surface p-3",
                Children =
                [
                    seekSurface,
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div { Class = "flex items-center gap-1.5 min-w-0", Children = leftControls },
                            new Div { Class = "flex items-center gap-1.5 shrink-0", Children = rightControls },
                        ],
                    },
                ],
            };
            controls.Attributes["data-slot"] = "arc-video-controls";
            rootChildren.Add(controls);
        }

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", w),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-video-player";
        root.Attributes["data-state"] = player.State.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("inline-flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting", root.Class.Text, Class);
        return root;
    }

    private static void DrawSeekBar(
        DrawingContext dc,
        Rect bounds,
        float progress,
        IReadOnlyList<VideoCue> chapters,
        double durationSec,
        Color accent,
        Color trackColor)
    {
        float trackY = bounds.Top + (bounds.Height - 4f) * 0.5f;
        dc.FillRect(new Rect(bounds.Left, trackY, bounds.Width, 4f), trackColor);
        float fillW = bounds.Width * Math.Clamp(progress, 0f, 1f);
        dc.FillRect(new Rect(bounds.Left, trackY, fillW, 4f), accent);

        if (durationSec > 0 && chapters.Count > 1)
        {
            for (int i = 1; i < chapters.Count; i++)
            {
                float frac = (float)Math.Clamp(chapters[i].Start.TotalSeconds / durationSec, 0.0, 1.0);
                float tickX = bounds.Left + bounds.Width * frac;
                dc.FillRect(new Rect(tickX - 1f, trackY - 2f, 2f, 8f), Color.White);
            }
        }

        float thumbX = bounds.Left + fillW;
        dc.FillRect(new Rect(thumbX - 4f, bounds.Top + 2f, 8f, 10f), accent);
    }

    private static UIButton CtrlBtn(string label, Action onClick, bool active = false, string? slot = null)
    {
        var btn = new UIButton
        {
            Class = active
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs font-medium text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        if (slot is not null) btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static string FormatTime(TimeSpan ts)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}
