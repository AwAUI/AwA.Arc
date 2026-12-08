using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An audio track in <see cref="MediaPlayer"/>.</summary>
public sealed record MediaTrack(string Id, string Title, string Artist, string Album, int DurationSeconds, string AccentBadge);

/// <summary>
/// Audio playlist player with album art badge, Play/Pause, Previous/Next (wrapping),
/// seek slider, elapsed/duration clock, volume + mute toggle, and active-track indicator in playlist.
/// </summary>
public sealed partial class MediaPlayer : Component
{
    private static readonly MediaTrack[] DefaultTracks =
    [
        new("t1", "Midnight Compiler", "Arc Ambient Sessions", "Deep Focus Vol. 2", 214, "FLAC"),
        new("t2", "Critically Damped", "Sora & The Springs", "Motion Studies", 186, "24-bit"),
        new("t3", "Northern Aurora", "Kestrel Collective", "Linear Light", 242, "Spatial"),
        new("t4", "Zero Allocation", "Pulse Lab", "Runtime Beats", 198, "Hi-Res"),
    ];

    private readonly State<int> _trackIndex = new(0);
    private readonly State<bool> _playing = new(false);
    private readonly State<double> _positionSeconds = new(62.0);
    private readonly State<double> _volume = new(78.0);
    private readonly State<bool> _muted = new(false);
    private readonly State<string> _announcement = new("");
    private IDisposable? _timer;

    public IReadOnlyList<MediaTrack>? Tracks { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var tracks = Tracks is { Count: > 0 } ? Tracks : DefaultTracks;
        int idx = ((_trackIndex.Value % tracks.Count) + tracks.Count) % tracks.Count;
        var current = tracks[idx];
        bool playing = _playing.Value;
        double pos = Math.Clamp(_positionSeconds.Value, 0, current.DurationSeconds);
        bool muted = _muted.Value;
        double vol = muted ? 0 : _volume.Value;

        if (playing) EnsureTimer(tracks);
        else StopTimer();

        // Now playing panel
        var albumArt = new Div
        {
            Class = "flex size-16 shrink-0 items-center justify-center rounded-panel border border-accent/40 bg-accent-subtle text-accent shadow-resting",
            Children = [BlockParts.Glyph(ArcIcons.Music, "size-7")],
        };

        var transport = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => Skip(tracks, -1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-4")],
                },
                new Button
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Medium,
                    OnClick = _ =>
                    {
                        bool next = !_playing.Peek();
                        _playing.Value = next;
                        _announcement.Value = (next ? "Playing " : "Paused ") + current.Title;
                    },
                    Children =
                    [
                        BlockParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-4"),
                        new UIText(playing ? "Pause" : "Play"),
                    ],
                },
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => Skip(tracks, 1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-4")],
                },
            ],
        };

        var volumeBox = new Div
        {
            Class = "flex items-center gap-2 min-w-[150px]",
            Children =
            [
                new UIButton
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:text-foreground cursor-pointer shrink-0",
                    OnClick = _ => _muted.Value = !_muted.Peek(),
                    Children = [BlockParts.Glyph(muted ? ArcIcons.BellOff : ArcIcons.Volume2, "size-4")],
                },
                new Div
                {
                    Class = "flex-1",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = vol,
                            ValueChanged = v =>
                            {
                                _volume.Value = v;
                                _muted.Value = v <= 0.1;
                            },
                        },
                    ],
                },
            ],
        };

        var seekSection = new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Slider
                {
                    Min = 0,
                    Max = current.DurationSeconds,
                    Step = 1,
                    Value = pos,
                    ValueChanged = v => _positionSeconds.Value = v,
                },
                new Div
                {
                    Class = "flex items-center justify-between text-[11px] font-mono text-muted tabular-nums",
                    Children =
                    [
                        new UIText(FormatClock((int)Math.Round(pos))),
                        new UIText(FormatClock(current.DurationSeconds)),
                    ],
                },
            ],
        };

        var playerCard = new Div
        {
            Class = "rounded-panel border border-border bg-surface-raised p-5 flex flex-col gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-4 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3.5 min-w-0",
                            Children =
                            [
                                albumArt,
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5 min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2",
                                            Children =
                                            [
                                                new Span { Class = "text-base font-semibold text-foreground truncate", Children = [new UIText(current.Title)] },
                                                new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(current.AccentBadge)] },
                                            ],
                                        },
                                        new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(current.Artist + " · " + current.Album)] },
                                    ],
                                },
                            ],
                        },
                        new Badge
                        {
                            Variant = playing ? BadgeVariant.Success : BadgeVariant.Outline,
                            ShowDot = playing,
                            Children = [new UIText(playing ? "Playing" : "Paused")],
                        },
                    ],
                },
                seekSection,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-4",
                    Children = [transport, volumeBox],
                },
            ],
        };

        // Playlist rows
        var rows = new NodeList();
        for (int i = 0; i < tracks.Count; i++)
        {
            var t = tracks[i];
            bool active = i == idx;
            int captured = i;
            rows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex items-center justify-between gap-3 rounded-control border px-3.5 py-2.5 text-xs cursor-pointer transition-colors",
                    active ? "border-accent bg-accent-subtle/30" : "border-border-subtle bg-surface hover:bg-surface-muted/60"),
                OnClick = _ =>
                {
                    _trackIndex.Value = captured;
                    _positionSeconds.Value = 0;
                    _announcement.Value = "Selected track " + t.Title;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            active && playing
                                ? new Div
                                {
                                    Class = "flex items-end gap-0.5 h-3.5 w-4 shrink-0",
                                    Children =
                                    [
                                        new Span { Class = "w-1 h-2 bg-accent rounded-pill inline-block" },
                                        new Span { Class = "w-1 h-3.5 bg-accent rounded-pill inline-block" },
                                        new Span { Class = "w-1 h-2.5 bg-accent rounded-pill inline-block" },
                                    ],
                                }
                                : new Span { Class = "w-4 text-center font-mono text-muted shrink-0", Children = [new UIText((i + 1).ToString(CultureInfo.InvariantCulture))] },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = active ? "font-semibold text-accent truncate" : "font-medium text-foreground truncate", Children = [new UIText(t.Title)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(t.Artist)] },
                                ],
                            },
                        ],
                    },
                    new Span { Class = "font-mono text-[11px] text-muted tabular-nums shrink-0", Children = [new UIText(FormatClock(t.DurationSeconds))] },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-media-player",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Media player", "Playlist transport with wrapping skip, seek bar, and volume controls", null, ArcIcons.Music),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        playerCard,
                        new Div { Class = "flex flex-col gap-1.5", Children = rows },
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private void Skip(IReadOnlyList<MediaTrack> tracks, int delta)
    {
        int nextIdx = ((_trackIndex.Peek() + delta) % tracks.Count + tracks.Count) % tracks.Count;
        _trackIndex.Value = nextIdx;
        _positionSeconds.Value = 0;
        _announcement.Value = "Track: " + tracks[nextIdx].Title;
    }

    private void EnsureTimer(IReadOnlyList<MediaTrack> tracks)
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
        void Tick()
        {
            _timer = null;
            if (!IsMounted || !_playing.Peek() || Root?.Clock is null) return;
            int idx = ((_trackIndex.Peek() % tracks.Count) + tracks.Count) % tracks.Count;
            double nextPos = _positionSeconds.Peek() + 1.0;
            if (nextPos >= tracks[idx].DurationSeconds)
            {
                _trackIndex.Value = (idx + 1) % tracks.Count;
                _positionSeconds.Value = 0;
            }
            else
            {
                _positionSeconds.Value = nextPos;
            }
            ScheduleNext();
        }
        ScheduleNext();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private static string FormatClock(int seconds)
    {
        int m = seconds / 60;
        int s = seconds % 60;
        return m.ToString(CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture);
    }
}
