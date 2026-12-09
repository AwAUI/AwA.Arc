using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Video;

/// <summary>
/// Full video player component combining <see cref="VideoSurface"/>, poster image, <see cref="VideoCaptionLayer"/>,
/// chapter markers and navigation (<see cref="VideoChapters"/>), drag-scrubbable timeline, volume bar,
/// speed/mute/loop/caption controls, click-to-toggle stage, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).
/// </summary>
public sealed partial class VideoPlayer : Component
{
    private static readonly double[] s_rates = [0.5, 1.0, 1.25, 1.5, 2.0];

    private readonly State<int> _revision = new(0);
    private readonly State<int> _selectedCaptionIndex = new(int.MinValue);
    private readonly Ref<Element> _seekRef = new();
    private readonly Ref<Element> _volumeRef = new();

    private IVideoPlayer? _ownedPlayer;
    private IVideoPlayer? _subscribedPlayer;
    private VideoSource? _loadedSource;
    private bool _scrubbingSeek;
    private bool _scrubbingVolume;
    private bool _loopingApplied;
    private bool _inBuild;

    public IVideoPlayer? Player { get; set; }
    public VideoSource? Source { get; set; }
    public Bitmap? Poster { get; set; }
    public string? Title { get; set; }
    public IReadOnlyList<VideoTextTrack>? TextTracks { get; set; }
    public VideoStretchMode Stretch { get; set; } = VideoStretchMode.Contain;
    public float Width { get; set; } = 680f;
    public float Height { get; set; } = 382f;
    public bool ShowControls { get; set; } = true;
    public bool IsLooping { get; set; }
    public double CaptionFontScale { get; set; } = 1.0;
    public double CaptionBackgroundOpacity { get; set; } = 0.78;
    public Action<VideoPlaybackState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public IVideoPlayer ActivePlayer => Player ?? (_ownedPlayer ??= ArcVideo.CreatePlayer());
    public VideoPlaybackState State => ActivePlayer.State;

    public VideoTextTrack? ActiveCaptionTrack
    {
        get
        {
            var captions = GetCaptionTracks();
            int idx = ResolveCaptionIndex(captions, _selectedCaptionIndex.Peek());
            return idx >= 0 && idx < captions.Count ? captions[idx] : null;
        }
    }

    private static int ResolveCaptionIndex(List<VideoTextTrack> captions, int stored)
    {
        if (stored == int.MinValue)
        {
            return captions.FindIndex(t => t.IsDefault);
        }
        return stored;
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

    public void Play() => ActivePlayer.Play();
    public void Pause() => ActivePlayer.Pause();
    public void Seek(TimeSpan position, VideoSeekMode mode = VideoSeekMode.Accurate) => ActivePlayer.Seek(position, mode);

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

        if (!_loopingApplied && IsLooping)
        {
            _loopingApplied = true;
            player.IsLooping = true;
        }

        if (Source is not null && !SourcesEqual(_loadedSource, Source))
        {
            _loadedSource = Source;
            _ = player.LoadAsync(Source);
        }
    }

    private static bool SourcesEqual(VideoSource? a, VideoSource? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.GetType() != b.GetType()) return false;
        return (a, b) switch
        {
            (UriVideoSource ua, UriVideoSource ub) => ua.Uri == ub.Uri,
            (BytesVideoSource ba, BytesVideoSource bb) =>
                string.Equals(ba.MediaType, bb.MediaType, StringComparison.OrdinalIgnoreCase) &&
                ba.Data.Length == bb.Data.Length &&
                MemoryMarshal.TryGetArray(ba.Data, out var sa) &&
                MemoryMarshal.TryGetArray(bb.Data, out var sb) &&
                ReferenceEquals(sa.Array, sb.Array) && sa.Offset == sb.Offset && sa.Count == sb.Count,
            _ => false,
        };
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
        if (_inBuild) return;
        if (_subscribedPlayer is not null)
        {
            OnStateChanged?.Invoke(_subscribedPlayer.State);
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void OnPlayerUpdated(object? sender, EventArgs e)
    {
        if (_inBuild) return;
        _revision.Value = _revision.Peek() + 1;
    }

    private void TogglePlayPause(IVideoPlayer player)
    {
        if (player.State == VideoPlaybackState.Playing) player.Pause();
        else player.Play();
    }

    private void SeekFromClientX(IVideoPlayer player, float clientX, float fallbackWidth, double durSec, VideoSeekMode mode)
    {
        if (durSec <= 0) return;
        float localX = clientX;
        float trackW = fallbackWidth;
        if (_seekRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                localX -= rect.Left;
                trackW = rect.Width;
            }
        }
        double frac = Math.Clamp(localX / MathF.Max(1f, trackW), 0.0, 1.0);
        player.Seek(TimeSpan.FromSeconds(frac * durSec), mode);
    }

    private void VolumeFromClientX(IVideoPlayer player, float clientX, float fallbackWidth)
    {
        float localX = clientX;
        float trackW = fallbackWidth;
        if (_volumeRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                localX -= rect.Left;
                trackW = rect.Width;
            }
        }
        double vol = Math.Clamp(localX / MathF.Max(1f, trackW), 0.0, 1.0);
        player.IsMuted = vol < 0.01;
        player.Volume = vol;
        _revision.Value = _revision.Peek() + 1;
    }

    private void OnKeyDown(KeyEvent e, IVideoPlayer player, List<VideoTextTrack> captionTracks)
    {
        switch (e.Key)
        {
            case " ":
            case "k":
            case "K":
                e.PreventDefault();
                TogglePlayPause(player);
                break;
            case "j":
            case "J":
                e.PreventDefault();
                player.Seek(player.Position - TimeSpan.FromSeconds(10));
                break;
            case "l":
            case "L":
                e.PreventDefault();
                player.Seek(player.Position + TimeSpan.FromSeconds(10));
                break;
            case "ArrowLeft":
                e.PreventDefault();
                player.Seek(player.Position - TimeSpan.FromSeconds(5));
                break;
            case "ArrowRight":
                e.PreventDefault();
                player.Seek(player.Position + TimeSpan.FromSeconds(5));
                break;
            case "m":
            case "M":
                e.PreventDefault();
                player.IsMuted = !player.IsMuted;
                _revision.Value = _revision.Peek() + 1;
                break;
            case "c":
            case "C":
                if (captionTracks.Count > 0)
                {
                    e.PreventDefault();
                    int current = ResolveCaptionIndex(captionTracks, _selectedCaptionIndex.Peek());
                    int next = current + 1;
                    _selectedCaptionIndex.Value = next >= captionTracks.Count ? -1 : next;
                }
                break;
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var player = ActivePlayer;
        _inBuild = true;
        try
        {
            SyncPlayer(player);
        }
        finally
        {
            _inBuild = false;
        }

        var captionTracks = GetCaptionTracks();
        int capIdx = ResolveCaptionIndex(captionTracks, _selectedCaptionIndex.Value);
        var activeCaptionTrack = capIdx >= 0 && capIdx < captionTracks.Count ? captionTracks[capIdx] : null;
        var activeCues = activeCaptionTrack?.GetActiveCues(player.Position) ?? [];
        var chapters = Chapters;
        var currentChapter = VideoChapters.At(chapters, player.Position);

        float w = Math.Clamp(Width, 240f, 2560f);
        float h = Math.Clamp(Height, 140f, 1440f);
        var tokens = ArcThemeManager.Tokens;
        bool playing = player.State == VideoPlaybackState.Playing;

        var stageChildren = new NodeList(4)
        {
            new VideoSurface { Player = player, Poster = Poster, Stretch = Stretch, Width = w, Height = h },
            new VideoCaptionLayer
            {
                ActiveCues = activeCues,
                FontScale = CaptionFontScale,
                BackgroundOpacity = CaptionBackgroundOpacity,
            },
        };

        if (!string.IsNullOrWhiteSpace(Title))
        {
            stageChildren.Add(new Div
            {
                Class = "pointer-events-none absolute left-3 top-3 rounded-control bg-black/55 px-2.5 py-1 text-xs font-medium text-white",
                Children = [new UIText(Title)],
            });
        }

        if (!playing)
        {
            var playBadge = new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-14 items-center justify-center rounded-pill bg-black/60 text-xl text-white shadow-floating border border-white/20",
                        Children = [new UIText("▶")],
                    },
                ],
            };
            stageChildren.Add(playBadge);
        }

        var stage = new Div
        {
            Class = "relative overflow-hidden bg-black cursor-pointer select-none",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            OnClick = _ => TogglePlayPause(player),
            Children = stageChildren,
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
                Ref = _seekRef,
                Width = seekW,
                Height = 16f,
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 16px;", seekW),
                Class = "block cursor-pointer select-none",
                OnPointerDown = e =>
                {
                    _scrubbingSeek = true;
                    _seekRef.Current?.SetPointerCapture(e.PointerId);
                    SeekFromClientX(player, e.Position.X, seekW, durSec, VideoSeekMode.Fast);
                },
                OnPointerMove = e =>
                {
                    if (!_scrubbingSeek) return;
                    SeekFromClientX(player, e.Position.X, seekW, durSec, VideoSeekMode.Fast);
                },
                OnPointerUp = e =>
                {
                    if (!_scrubbingSeek) return;
                    _scrubbingSeek = false;
                    _seekRef.Current?.ReleasePointerCapture(e.PointerId);
                    SeekFromClientX(player, e.Position.X, seekW, durSec, VideoSeekMode.Accurate);
                },
                OnPointerCancel = e =>
                {
                    _scrubbingSeek = false;
                    _seekRef.Current?.ReleasePointerCapture(e.PointerId);
                },
            };

            var leftControls = new NodeList
            {
                CtrlBtn(playing ? "❚❚ Pause" : "▶ Play", () => TogglePlayPause(player), active: playing, slot: "arc-video-play"),
                new Span { Class = "font-mono text-xs text-secondary px-1", Children = [new UIText($"{FormatTime(player.Position)} / {FormatTime(player.Duration)}")] },
            };

            if (currentChapter is not null)
            {
                var chap = new Span
                {
                    Class = "text-xs font-medium text-foreground truncate max-w-[160px]",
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

            rightControls.Add(CtrlBtn("Loop", () =>
            {
                player.IsLooping = !player.IsLooping;
                _revision.Value = _revision.Peek() + 1;
            }, active: player.IsLooping, slot: "arc-video-loop"));

            rightControls.Add(CtrlBtn(player.IsMuted ? "Muted" : "Audio", () =>
            {
                player.IsMuted = !player.IsMuted;
                _revision.Value = _revision.Peek() + 1;
            }, active: player.IsMuted, slot: "arc-video-mute"));

            float volFrac = player.IsMuted ? 0f : (float)Math.Clamp(player.Volume, 0.0, 1.0);
            const float volW = 54f;
            var volSurface = new PaintSurface((dc, bounds) => DrawVolumeBar(dc, bounds, volFrac, tokens.Accent, tokens.BorderStrong))
            {
                Ref = _volumeRef,
                Width = volW,
                Height = 14f,
                Style = "width: 54px; height: 14px;",
                Class = "block cursor-pointer select-none",
                OnPointerDown = e =>
                {
                    _scrubbingVolume = true;
                    _volumeRef.Current?.SetPointerCapture(e.PointerId);
                    VolumeFromClientX(player, e.Position.X, volW);
                },
                OnPointerMove = e =>
                {
                    if (!_scrubbingVolume) return;
                    VolumeFromClientX(player, e.Position.X, volW);
                },
                OnPointerUp = e =>
                {
                    _scrubbingVolume = false;
                    _volumeRef.Current?.ReleasePointerCapture(e.PointerId);
                },
            };
            rightControls.Add(volSurface);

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
            TabIndex = 0,
            OnKeyDown = e => OnKeyDown(e, player, captionTracks),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-video-player";
        root.Attributes["data-state"] = player.State.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("inline-flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting outline-none", root.Class.Text, Class);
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
        dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, trackY, bounds.Width, 4f), 2f), trackColor);
        float fillW = bounds.Width * Math.Clamp(progress, 0f, 1f);
        if (fillW > 0.5f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, trackY, fillW, 4f), 2f), accent);
        }

        if (durationSec > 0 && chapters.Count > 1)
        {
            for (int i = 1; i < chapters.Count; i++)
            {
                float frac = (float)Math.Clamp(chapters[i].Start.TotalSeconds / durationSec, 0.0, 1.0);
                float tickX = bounds.Left + bounds.Width * frac;
                dc.FillRect(new Rect(tickX - 1f, trackY - 2f, 2f, 8f), Color.White);
            }
        }

        float thumbX = Math.Clamp(bounds.Left + fillW, bounds.Left + 5f, bounds.Right - 5f);
        dc.FillCircle(new Point(thumbX, bounds.Top + bounds.Height * 0.5f), 5.5f, accent);
    }

    private static void DrawVolumeBar(DrawingContext dc, Rect bounds, float level, Color accent, Color trackColor)
    {
        float y = bounds.Top + (bounds.Height - 4f) * 0.5f;
        dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, bounds.Width, 4f), 2f), trackColor);
        float fillW = bounds.Width * Math.Clamp(level, 0f, 1f);
        if (fillW > 0.5f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, fillW, 4f), 2f), accent);
        }
        float thumbX = Math.Clamp(bounds.Left + fillW, bounds.Left + 4f, bounds.Right - 4f);
        dc.FillCircle(new Point(thumbX, bounds.Top + bounds.Height * 0.5f), 4f, accent);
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
