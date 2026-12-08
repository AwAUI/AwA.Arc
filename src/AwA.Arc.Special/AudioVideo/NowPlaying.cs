using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Abstract vector cover artwork presets for <see cref="NowPlayingTrack"/>.</summary>
public enum NowPlayingArtworkKind
{
    LowOrbit,
    Saltwind,
    Lanterns,
    Facets,
    Riverglass,
}

/// <summary>One track in a <see cref="NowPlaying"/> queue.</summary>
public sealed record NowPlayingTrack(
    string Id,
    string Title,
    string Artist,
    TimeSpan Duration,
    NowPlayingArtworkKind Artwork = NowPlayingArtworkKind.LowOrbit,
    IReadOnlyList<double>? Peaks = null);

/// <summary>Curated sample queue for <see cref="NowPlaying"/>.</summary>
public static class NowPlayingSamples
{
    private static readonly NowPlayingTrack[] s_tracks =
    [
        new("low-orbit", "Low Orbit", "Mara Quell", TimeSpan.FromSeconds(206), NowPlayingArtworkKind.LowOrbit),
        new("saltwind-road", "Saltwind Road", "The Copper Fields", TimeSpan.FromSeconds(242), NowPlayingArtworkKind.Saltwind),
        new("paper-lanterns", "Paper, lanterns", "Iris Navarro", TimeSpan.FromSeconds(192), NowPlayingArtworkKind.Lanterns),
        new("steel-and-fern", "Steel and fern", "Okafor & Lund", TimeSpan.FromSeconds(227), NowPlayingArtworkKind.Facets),
        new("riverglass", "Riverglass", "Mara Quell", TimeSpan.FromSeconds(184), NowPlayingArtworkKind.Riverglass),
    ];

    /// <summary>Returns the five sample tracks with abstract vector cover scenes.</summary>
    public static IReadOnlyList<NowPlayingTrack> CreateTracks() => s_tracks;
}

/// <summary>
/// Interactive music player card with code-drawn abstract album covers, scrubbable vector waveform,
/// live level bars, queue navigation, and mini/expanded layout toggle.
/// </summary>
public sealed partial class NowPlaying : Component
{
    private static readonly TimeSpan s_tickInterval = TimeSpan.FromMilliseconds(50);
    private static readonly Color[] s_saltwindBands =
    [
        Color.FromRgba(0xE8, 0xC4, 0x8B, 0xFF),
        Color.FromRgba(0xD3, 0x9A, 0x5B, 0xFF),
        Color.FromRgba(0xB5, 0x78, 0x41, 0xFF),
    ];

    private readonly State<int> _index = new(0);
    private readonly State<bool> _playing = new(false);
    private readonly State<bool> _expanded = new(true);
    private readonly State<int> _displaySec = new(42);
    private readonly Ref<Element> _waveRef = new();
    private readonly Ref<Element> _levelsRef = new();

    private double _posSec = 42.0;
    private double _levelPhase;
    private IDisposable? _timer;
    private bool _scrubbing;
    private long _scrubPointerId = -1;

    /// <summary>Queue of tracks; defaults to <see cref="NowPlayingSamples.CreateTracks"/>.</summary>
    public IReadOnlyList<NowPlayingTrack>? Tracks { get; set; }

    /// <summary>Optional controlled active track index.</summary>
    public int? Index { get; set; }

    /// <summary>Optional controlled playing state.</summary>
    public bool? IsPlaying { get; set; }

    /// <summary>Optional controlled expanded card state (false shows compact mini-bar).</summary>
    public bool? IsExpanded { get; set; }

    /// <summary>Number of waveform bars rendered across the scrubber (default 44).</summary>
    public int PeakCount { get; set; } = 44;

    /// <summary>Elapsed time beyond which Previous restarts the current track instead of skipping back (default 3s).</summary>
    public TimeSpan RestartThreshold { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Accessible label for the player region.</summary>
    public string Label { get; set; } = "Now playing";

    /// <summary>Invoked when the active track index changes.</summary>
    public Action<int>? OnIndexChanged { get; set; }

    /// <summary>Invoked when playback starts or pauses.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Invoked when the user scrubs or seeks to a new timestamp.</summary>
    public Action<TimeSpan>? OnSeek { get; set; }

    /// <summary>Invoked when expanded/mini mode toggles.</summary>
    public Action<bool>? OnExpandedChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var tracks = Tracks is { Count: > 0 } custom ? custom : NowPlayingSamples.CreateTracks();
        int idx = WrapIndex(Index ?? _index.Value, tracks.Count);
        var track = tracks[idx];
        bool playing = IsPlaying ?? _playing.Value;
        bool expanded = IsExpanded ?? _expanded.Value;
        _ = _displaySec.Value;
        double durationSec = Math.Max(1.0, track.Duration.TotalSeconds);
        double posSec = Math.Clamp(_posSec, 0.0, durationSec);

        if (playing)
        {
            EnsureTimer(tracks);
        }
        else
        {
            StopTimer();
        }

        int peakCount = Math.Clamp(PeakCount, 16, 96);
        double[] peaks = ResolvePeaks(track, peakCount);

        var coverSize = expanded ? 72f : 44f;
        var artwork = new DrawingSurface(ctx => DrawArtwork(ctx.DrawingContext, ctx.ContentBox, track.Artwork))
        {
            Width = coverSize,
            Height = coverSize,
            PaintVersion = (int)track.Artwork * 10 + (expanded ? 1 : 0),
            Class = "block shrink-0 rounded-[14px] overflow-hidden shadow-resting",
            Style = FormattableString.Invariant($"width:{coverSize:0}px;height:{coverSize:0}px;"),
        };
        artwork.Attributes["data-slot"] = "arc-now-playing-artwork";

        var levelsSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.Tokens;
            DrawLevels(ctx.DrawingContext, ctx.ContentBox, IsPlaying ?? _playing.Peek(), _levelPhase, t.Accent, t.TextMuted);
        })
        {
            Ref = _levelsRef,
            Width = 18f,
            Height = 14f,
            Class = "block shrink-0",
            Style = "width:18px;height:14px;",
        };

        var titleBlock = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        new UIText(track.Title) { Class = "truncate text-sm font-semibold text-foreground" },
                        levelsSurface,
                    ],
                },
                new UIText(track.Artist) { Class = "truncate text-xs text-secondary" },
            ],
        };

        var toggleBtn = new UIButton
        {
            AriaLabel = expanded ? "Collapse player" : "Expand player",
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = _ =>
            {
                bool next = !expanded;
                _expanded.Value = next;
                OnExpandedChanged?.Invoke(next);
            },
            Children = [ArcSpecialParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronUp, "size-4 pointer-events-none")],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-now-playing-toggle";

        var prevBtn = BuildTransportButton(
            "Previous track",
            "arc-now-playing-prev",
            ArcIcons.ChevronLeft,
            false,
            () => StepTrack(tracks, idx, -1, posSec));

        var playBtn = BuildTransportButton(
            playing ? "Pause" : "Play",
            "arc-now-playing-play",
            playing ? ArcIcons.Pause : ArcIcons.Play,
            true,
            () => SetPlaying(!playing));

        var nextBtn = BuildTransportButton(
            "Next track",
            "arc-now-playing-next",
            ArcIcons.ChevronRight,
            false,
            () => StepTrack(tracks, idx, 1, posSec));

        var rootChildren = new NodeList();

        if (!expanded)
        {
            rootChildren.Add(new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    artwork,
                    titleBlock,
                    new Div
                    {
                        Class = "flex items-center gap-1 shrink-0",
                        Children = [playBtn, nextBtn, toggleBtn],
                    },
                ],
            });
        }
        else
        {
            var header = new Div
            {
                Class = "flex items-center gap-3.5",
                Children =
                [
                    artwork,
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col gap-1",
                        Children =
                        [
                            new UIText(FormattableString.Invariant($"TRACK {idx + 1} OF {tracks.Count}"))
                            {
                                Class = "text-[10px] font-semibold tracking-wider text-muted uppercase tabular-nums",
                            },
                            titleBlock,
                        ],
                    },
                    toggleBtn,
                ],
            };

            var waveform = new DrawingSurface(ctx =>
            {
                var t = ArcThemeManager.Tokens;
                float prog = (float)Math.Clamp(_posSec / durationSec, 0.0, 1.0);
                DrawWaveform(ctx.DrawingContext, ctx.ContentBox, peaks, prog, IsPlaying ?? _playing.Peek(), _levelPhase, t.Accent, t.ControlTrack, t.Foreground);
            })
            {
                Ref = _waveRef,
                Width = 312f,
                Height = 44f,
                TabIndex = 0,
                AriaLabel = "Playback waveform",
                Class = "block w-full cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[10px]",
                Style = "width:100%;height:44px;",
                OnPointerDown = e => BeginScrub(e, durationSec),
                OnPointerMove = e => MoveScrub(e, durationSec),
                OnPointerUp = e => EndScrub(e, durationSec),
                OnPointerCancel = e => EndScrub(e, durationSec),
                OnKeyDown = e => HandleWaveKey(e, _posSec, durationSec),
            };
            waveform.Attributes["data-slot"] = "arc-now-playing-waveform";

            var timeRow = new Div
            {
                Class = "flex items-center justify-between text-[11px] font-medium text-muted tabular-nums",
                Children =
                [
                    new UIText(ArcSpecialParts.FormatDuration(TimeSpan.FromSeconds(posSec))),
                    new UIText("-" + ArcSpecialParts.FormatDuration(TimeSpan.FromSeconds(Math.Max(0.0, durationSec - posSec)))),
                ],
            };

            var controls = new Div
            {
                Class = "flex items-center justify-between gap-2 pt-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-xs text-muted",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Volume2, "size-3.5 text-secondary pointer-events-none"),
                            new UIText("Lossless"),
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children = [prevBtn, playBtn, nextBtn],
                    },
                    new UIText(ArcSpecialParts.FormatDuration(track.Duration))
                    {
                        Class = "text-xs text-muted tabular-nums min-w-[38px] text-right",
                    },
                ],
            };

            rootChildren.Add(header);
            rootChildren.Add(new Div { Class = "flex flex-col gap-1", Children = [waveform, timeRow] });
            rootChildren.Add(controls);
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = rootChildren,
        };
        return ArcSpecialParts.Style(
            root,
            "arc-now-playing",
            expanded
                ? "flex w-full max-w-[360px] flex-col gap-3.5 rounded-surface border border-border bg-surface-raised p-4 text-foreground shadow-raised"
                : "flex w-full max-w-[360px] flex-col rounded-panel border border-border bg-surface-raised px-3 py-2.5 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private static UIButton BuildTransportButton(string label, string slot, AwAUI.Svg.SvgDocument icon, bool primary, Action onClick)
    {
        var btn = new UIButton
        {
            AriaLabel = label,
            Class = primary
                ? "inline-flex size-10 items-center justify-center rounded-pill bg-foreground text-background shadow-resting hover:opacity-90 transition-opacity outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer"
                : "inline-flex size-8 items-center justify-center rounded-pill text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void SetPlaying(bool next)
    {
        _playing.Value = next;
        OnPlayingChanged?.Invoke(next);
    }

    private void StepTrack(IReadOnlyList<NowPlayingTrack> tracks, int currentIdx, int delta, double posSec)
    {
        if (delta < 0 && posSec > RestartThreshold.TotalSeconds)
        {
            _posSec = 0.0;
            _displaySec.Value = 0;
            InvalidateSurfaces();
            OnSeek?.Invoke(TimeSpan.Zero);
            return;
        }
        int nextIdx = WrapIndex(currentIdx + delta, tracks.Count);
        _index.Value = nextIdx;
        _posSec = 0.0;
        _displaySec.Value = 0;
        InvalidateSurfaces();
        OnIndexChanged?.Invoke(nextIdx);
        OnSeek?.Invoke(TimeSpan.Zero);
    }

    private void InvalidateSurfaces()
    {
        (_waveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_levelsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsureTimer(IReadOnlyList<NowPlayingTrack> tracks)
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_tickInterval, () => Tick(tracks));
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void Tick(IReadOnlyList<NowPlayingTrack> tracks)
    {
        _timer = null;
        bool playing = IsPlaying ?? _playing.Peek();
        if (!playing) return;

        int idx = WrapIndex(Index ?? _index.Peek(), tracks.Count);
        double durationSec = Math.Max(1.0, tracks[idx].Duration.TotalSeconds);
        double dt = s_tickInterval.TotalSeconds;

        if (!_scrubbing)
        {
            double nextPos = _posSec + dt;
            if (nextPos >= durationSec)
            {
                int nextIdx = WrapIndex(idx + 1, tracks.Count);
                _index.Value = nextIdx;
                _posSec = 0.0;
                _displaySec.Value = 0;
                OnIndexChanged?.Invoke(nextIdx);
            }
            else
            {
                _posSec = nextPos;
                int wholeSec = (int)Math.Floor(_posSec);
                if (wholeSec != _displaySec.Peek()) _displaySec.Value = wholeSec;
            }
        }
        _levelPhase += dt * 5.2;
        InvalidateSurfaces();
        EnsureTimer(tracks);
    }

    private void BeginScrub(PointerEvent e, double durationSec)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _scrubbing = true;
        _scrubPointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        SeekFromPointer(e, durationSec, notify: false);
    }

    private void MoveScrub(PointerEvent e, double durationSec)
    {
        if (!_scrubbing || e.PointerId != _scrubPointerId) return;
        SeekFromPointer(e, durationSec, notify: false);
    }

    private void EndScrub(PointerEvent e, double durationSec)
    {
        if (!_scrubbing || e.PointerId != _scrubPointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _scrubbing = false;
        _scrubPointerId = -1;
        SeekFromPointer(e, durationSec, notify: true);
    }

    private void SeekFromPointer(PointerEvent e, double durationSec, bool notify)
    {
        var el = _waveRef.Current ?? e.CurrentTarget;
        if (el is null) return;
        var bounds = el.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0f) bounds = el.GetBoundingClientRect();
        if (bounds.Width <= 1f) return;
        double ratio = Math.Clamp((e.Position.X - bounds.Left) / bounds.Width, 0.0, 1.0);
        double sec = ratio * durationSec;
        _posSec = sec;
        int wholeSec = (int)Math.Floor(sec);
        if (wholeSec != _displaySec.Peek()) _displaySec.Value = wholeSec;
        InvalidateSurfaces();
        if (notify) OnSeek?.Invoke(TimeSpan.FromSeconds(sec));
    }

    private void HandleWaveKey(KeyEvent e, double posSec, double durationSec)
    {
        double next = posSec;
        if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal)) next = Math.Min(durationSec, posSec + 5.0);
        else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal)) next = Math.Max(0.0, posSec - 5.0);
        else if (string.Equals(e.Key, "Home", StringComparison.Ordinal)) next = 0.0;
        else if (string.Equals(e.Key, "End", StringComparison.Ordinal)) next = durationSec;
        else return;

        e.PreventDefault();
        _posSec = next;
        _displaySec.Value = (int)Math.Floor(next);
        InvalidateSurfaces();
        OnSeek?.Invoke(TimeSpan.FromSeconds(next));
    }

    private static int WrapIndex(int index, int count)
    {
        if (count <= 0) return 0;
        int m = index % count;
        return m < 0 ? m + count : m;
    }

    private static double[] ResolvePeaks(NowPlayingTrack track, int count)
    {
        var result = new double[count];
        if (track.Peaks is { Count: > 0 } supplied)
        {
            for (int i = 0; i < count; i++)
            {
                int src = (int)Math.Clamp(Math.Floor(i / (double)count * supplied.Count), 0, supplied.Count - 1);
                result[i] = Math.Clamp(supplied[src], 0.12, 1.0);
            }
            return result;
        }

        uint hash = 2166136261u;
        for (int i = 0; i < track.Id.Length; i++)
        {
            hash = (hash ^ track.Id[i]) * 16777619u;
        }
        for (int i = 0; i < count; i++)
        {
            hash ^= hash << 13;
            hash ^= hash >> 17;
            hash ^= hash << 5;
            double noise = (hash & 0xFFFFu) / 65535.0;
            double env = 0.55 + 0.45 * Math.Sin((i / (double)count) * Math.PI * 3.1 + (hash % 7));
            result[i] = Math.Clamp(0.18 + noise * env * 0.78, 0.14, 0.98);
        }
        return result;
    }

    private static void DrawWaveform(
        DrawingContext dc,
        Rect rect,
        double[] peaks,
        float progress,
        bool playing,
        double phase,
        Color accent,
        Color trackColor,
        Color fg)
    {
        if (rect.Width <= 4f || rect.Height <= 4f || peaks.Length == 0) return;
        float gap = 2.5f;
        float barW = MathF.Max(2f, (rect.Width - gap * (peaks.Length - 1)) / peaks.Length);
        float midY = rect.Top + rect.Height * 0.5f;
        float maxH = rect.Height - 6f;

        for (int i = 0; i < peaks.Length; i++)
        {
            float barProgress = (i + 0.5f) / peaks.Length;
            float lift = playing ? (float)(0.07 * Math.Sin(phase * 1.4 + i * 0.55)) : 0f;
            float h = MathF.Max(4f, Math.Clamp((float)peaks[i] + lift, 0.12f, 1f) * maxH);
            float x = rect.Left + i * (barW + gap);
            float y = midY - h * 0.5f;
            Color col = barProgress <= progress ? accent : ArcSpecialParts.WithAlpha(trackColor, 0.9f);
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, h), barW * 0.5f), col);
        }

        // Playhead indicator needle
        float headX = rect.Left + rect.Width * Math.Clamp(progress, 0f, 1f);
        dc.DrawLine(new Point(headX, rect.Top + 2f), new Point(headX, rect.Bottom - 2f), fg, new Stroke(1.5f, StrokeCap.Round));
    }

    private static void DrawLevels(DrawingContext dc, Rect rect, bool playing, double phase, Color accent, Color muted)
    {
        float w = 3f;
        float gap = 2.5f;
        for (int i = 0; i < 3; i++)
        {
            float amp = playing
                ? (float)(0.3 + 0.7 * (0.5 + 0.5 * Math.Sin(phase * (1.2 + i * 0.35) + i * 1.7)))
                : 0.25f + i * 0.08f;
            float h = MathF.Max(3f, rect.Height * amp);
            float x = rect.Left + i * (w + gap);
            float y = rect.Bottom - h;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, w, h), 1.5f), playing ? accent : ArcSpecialParts.WithAlpha(muted, 0.45f));
        }
    }

    private static void DrawArtwork(DrawingContext dc, Rect rect, NowPlayingArtworkKind kind)
    {
        dc.Save();
        dc.ClipRoundRect(new RoundRect(rect, 12f));

        switch (kind)
        {
            case NowPlayingArtworkKind.LowOrbit:
            {
                var bg = new LinearGradientBrush(
                    new Point(rect.Left, rect.Top),
                    new Point(rect.Right, rect.Bottom),
                    [
                        new GradientStop(0f, Color.FromRgba(0x1B, 0x1C, 0x4B, 0xFF)),
                        new GradientStop(0.55f, Color.FromRgba(0x6A, 0x3A, 0x5C, 0xFF)),
                        new GradientStop(1f, Color.FromRgba(0xF0, 0xA2, 0x4A, 0xFF)),
                    ]);
                dc.FillRect(rect, (Paint)bg);
                var ringStroke = new Stroke(1.2f);
                var ringCol = Color.FromRgba(0xFF, 0xFF, 0xFF, 0x48);
                for (int i = 0; i < 3; i++)
                {
                    float r = rect.Width * (0.42f + i * 0.14f);
                    ArcSpecialParts.StrokeCircle(dc, rect.Right - rect.Width * 0.12f, rect.Bottom - rect.Height * 0.08f, r, ringCol, ringStroke);
                }
                break;
            }
            case NowPlayingArtworkKind.Saltwind:
            {
                var bg = new LinearGradientBrush(
                    new Point(rect.Center.X, rect.Top),
                    new Point(rect.Center.X, rect.Bottom),
                    [
                        new GradientStop(0f, Color.FromRgba(0xB9, 0xC7, 0xD6, 0xFF)),
                        new GradientStop(0.45f, Color.FromRgba(0xE4, 0xDC, 0xCD, 0xFF)),
                        new GradientStop(1f, Color.FromRgba(0xD9, 0xA8, 0x67, 0xFF)),
                    ]);
                dc.FillRect(rect, (Paint)bg);
                for (int b = 0; b < s_saltwindBands.Length; b++)
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(rect.Left, rect.Bottom);
                    float baseY = rect.Top + rect.Height * (0.48f + b * 0.17f);
                    float amp = rect.Height * (0.06f - b * 0.01f);
                    for (int s = 0; s <= 12; s++)
                    {
                        float t = s / 12f;
                        float x = rect.Left + rect.Width * t;
                        float y = baseY + amp * MathF.Sin(t * MathF.PI * 2.2f + b * 1.7f);
                        pb.LineTo(x, y);
                    }
                    pb.LineTo(rect.Right, rect.Bottom);
                    pb.Close();
                    dc.FillPath(pb.ToPath(), s_saltwindBands[b]);
                }
                break;
            }
            case NowPlayingArtworkKind.Lanterns:
            {
                dc.FillRect(rect, Color.FromRgba(0x0E, 0x0D, 0x0C, 0xFF));
                float r = rect.Width * 0.28f;
                ArcSpecialParts.StrokeCircle(dc, rect.Center.X, rect.Center.Y, r, Color.FromRgba(0xFF, 0xD9, 0xA0, 0x22), new Stroke(rect.Width * 0.16f));
                ArcSpecialParts.StrokeCircle(dc, rect.Center.X, rect.Center.Y, r, Color.FromRgba(0xFF, 0xE3, 0xB6, 0x55), new Stroke(rect.Width * 0.08f));
                ArcSpecialParts.StrokeCircle(dc, rect.Center.X, rect.Center.Y, r, Color.FromRgba(0xFF, 0xF1, 0xD8, 0xE8), new Stroke(rect.Width * 0.032f));
                break;
            }
            case NowPlayingArtworkKind.Facets:
            {
                dc.FillRect(rect, Color.FromRgba(0x2A, 0x2A, 0x2B, 0xFF));
                DrawTri(dc, rect, 0f, 0f, 0.58f, 0f, 0f, 0.68f, Color.FromRgba(0x8D, 0x8D, 0x8F, 0xFF));
                DrawTri(dc, rect, 0.58f, 0f, 1f, 0f, 0.29f, 1f, Color.FromRgba(0xD7, 0xD7, 0xD5, 0xFF));
                DrawTri(dc, rect, 0f, 0.68f, 0.58f, 0f, 0.29f, 1f, Color.FromRgba(0x5A, 0x5A, 0x5C, 0xFF));
                DrawTri(dc, rect, 1f, 0f, 1f, 0.58f, 0.29f, 1f, Color.FromRgba(0x3B, 0x3B, 0x3D, 0xFF));
                DrawTri(dc, rect, 1f, 0.58f, 1f, 1f, 0.29f, 1f, Color.FromRgba(0xB4, 0xB4, 0xB2, 0xFF));
                break;
            }
            default:
            {
                var bg = new LinearGradientBrush(
                    new Point(rect.Left, rect.Top),
                    new Point(rect.Right, rect.Bottom),
                    [
                        new GradientStop(0f, Color.FromRgba(0x0E, 0x3D, 0x4A, 0xFF)),
                        new GradientStop(0.55f, Color.FromRgba(0x16, 0x6E, 0x79, 0xFF)),
                        new GradientStop(1f, Color.FromRgba(0x09, 0x22, 0x34, 0xFF)),
                    ]);
                dc.FillRect(rect, (Paint)bg);
                ArcSpecialParts.StrokeCircle(dc, rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.35f, rect.Width * 0.42f, Color.FromRgba(0x9C, 0xF1, 0xE6, 0x50), new Stroke(rect.Width * 0.08f));
                ArcSpecialParts.StrokeCircle(dc, rect.Right - rect.Width * 0.15f, rect.Bottom - rect.Height * 0.2f, rect.Width * 0.36f, Color.FromRgba(0x74, 0xDF, 0xEC, 0x40), new Stroke(rect.Width * 0.06f));
                break;
            }
        }

        dc.Restore();
    }

    private static void DrawTri(DrawingContext dc, Rect r, float ax, float ay, float bx, float by, float cx, float cy, Color col)
    {
        var pb = new PathBuilder();
        pb.MoveTo(r.Left + r.Width * ax, r.Top + r.Height * ay);
        pb.LineTo(r.Left + r.Width * bx, r.Top + r.Height * by);
        pb.LineTo(r.Left + r.Width * cx, r.Top + r.Height * cy);
        pb.Close();
        dc.FillPath(pb.ToPath(), col);
    }
}
