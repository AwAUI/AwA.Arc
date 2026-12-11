using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Annotated milestone event that reveals when the playhead passes it in <see cref="LineReplay"/>.</summary>
public sealed record ReplayMilestone(int PointIndex, string TimeLabel, string Title, string Detail, BlockStatusTone Tone);

/// <summary>
/// Steppable and animated day-in-the-life line chart with play/pause, speed selector (1x / 2x / 4x),
/// timeline scrubber, and event milestone callouts that reveal as the playhead reaches them.
/// </summary>
public sealed partial class LineReplay : Component
{
    private static readonly SegmentedOption[] SpeedOptions =
    [
        new("1", "1×"),
        new("2", "2×"),
        new("4", "4×"),
    ];

    private readonly State<int> _playhead = new(16);
    private readonly State<bool> _playing = new(false);
    private readonly State<int> _speed = new(1);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();
    private readonly PathBuilder _path = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IReadOnlyList<double> _lastVals = Array.Empty<double>();
    private ReplayMilestone[] _lastRevealed = Array.Empty<ReplayMilestone>();
    private double _lastMaxVal = 1.0;
    private int _lastHead;
    private int _paintVersion;
    private IDisposable? _timer;

    public string Title { get; set; } = "Launch day traffic replay";
    public string Subtitle { get; set; } = "Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them.";
    public IReadOnlyList<double> Values { get; set; } = DefaultValues;
    public IReadOnlyList<string> TimeLabels { get; set; } = DefaultLabels;
    public IReadOnlyList<ReplayMilestone> Milestones { get; set; } = DefaultMilestones;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var vals = Values ?? Array.Empty<double>();
        var labels = TimeLabels ?? Array.Empty<string>();
        var milestones = Milestones ?? Array.Empty<ReplayMilestone>();
        int maxIdx = Math.Max(0, vals.Count - 1);
        int head = Math.Clamp(_playhead.Value, 0, maxIdx);
        bool playing = _playing.Value;
        int speed = _speed.Value;

        UseEffect(() =>
        {
            StopTimer();
            if (!playing || Root?.Clock is not { } clock) return null;

            int intervalMs = speed switch { 4 => 110, 2 => 220, _ => 420 };
            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(intervalMs), () =>
                {
                    _timer = null;
                    if (!IsMounted || !_playing.Peek()) return;
                    int next = _playhead.Peek() + 1;
                    if (next > maxIdx)
                    {
                        _playing.Value = false;
                        return;
                    }
                    _playhead.Value = next;
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopTimer;
        }, playing, speed, maxIdx);

        double maxVal = vals.Count > 0 ? vals.Max() * 1.15 : 1;
        double currentVal = vals.Count > 0 ? vals[head] : 0;
        double peakSoFar = vals.Count > 0 ? vals.Take(head + 1).Max() : 0;
        string currentTime = head < labels.Count ? labels[head] : (head.ToString(CultureInfo.InvariantCulture) + ":00");

        var revealed = milestones.Where(m => m.PointIndex <= head).ToArray();

        var trailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Badge
                {
                    Variant = playing ? BadgeVariant.Accent : BadgeVariant.Outline,
                    ShowDot = playing,
                    Children = [new UIText(currentTime + " UTC")],
                },
                new SegmentedControl
                {
                    Options = SpeedOptions,
                    Value = speed.ToString(CultureInfo.InvariantCulture),
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int s))
                        {
                            _speed.Value = s;
                            _announcement.Value = "Playback speed set to " + v + "x";
                        }
                    },
                },
            ],
        };

        _lastVals = vals;
        _lastRevealed = revealed;
        _lastMaxVal = maxVal;
        _lastHead = head;
        _paintVersion++;
        _paintDelegate ??= PaintSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 640f,
            Height = 230f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 230px;",
            Class = "block select-none",
        };

        // Scrubber controls
        var playBar = new Div
        {
            Class = "flex items-center gap-2.5 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                BlockParts.PillButton(
                    playing ? "Pause" : "Play",
                    playing,
                    () =>
                    {
                        if (!playing && head >= maxIdx) _playhead.Value = 0;
                        _playing.Value = !playing;
                    },
                    icon: playing ? ArcIcons.Pause : ArcIcons.Play),
                BlockParts.PillButton("Restart", false, () =>
                {
                    _playing.Value = false;
                    _playhead.Value = 0;
                    _announcement.Value = "Reset replay to 00:00.";
                }, icon: ArcIcons.RotateCcw),
                new Div
                {
                    Class = "flex-1 min-w-[160px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = maxIdx,
                            Step = 1,
                            Value = head,
                            ValueChanged = v =>
                            {
                                _playing.Value = false;
                                _playhead.Value = Math.Clamp((int)Math.Round(v), 0, maxIdx);
                            },
                        },
                    ],
                },
                new UIText(string.Format(CultureInfo.InvariantCulture, "{0:N0} req/s", currentVal)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
            ],
        };

        // Milestone callout cards (revealed vs locked)
        var callouts = new NodeList(milestones.Count);
        for (int i = 0; i < milestones.Count; i++)
        {
            var m = milestones[i];
            bool unlocked = m.PointIndex <= head;
            int targetIdx = Math.Clamp(m.PointIndex, 0, maxIdx);

            callouts.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col gap-1 rounded-control border p-3 cursor-pointer",
                    unlocked ? "border-border bg-surface-raised opacity-100" : "border-dashed border-border-subtle bg-surface-muted/40 opacity-55"),
                OnClick = _ =>
                {
                    _playing.Value = false;
                    _playhead.Value = targetIdx;
                    _announcement.Value = "Jumped to milestone " + m.Title;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Badge
                            {
                                Variant = unlocked ? BlockParts.ToBadgeVariant(m.Tone) : BadgeVariant.Default,
                                ShowDot = unlocked,
                                Children = [new UIText(m.TimeLabel)],
                            },
                            new UIText(unlocked ? "Revealed" : "Upcoming") { Class = "text-[10px] font-medium text-muted" },
                        ],
                    },
                    new UIText(unlocked ? m.Title : "Milestone locked") { Class = "text-xs font-semibold text-foreground mt-0.5" },
                    new UIText(unlocked ? m.Detail : "Scrub or play past " + m.TimeLabel + " to reveal.") { Class = "text-[11px] text-secondary leading-snug" },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-line-replay",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Play),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("Current throughput", string.Format(CultureInfo.InvariantCulture, "{0:N0} req/s", currentVal), "At " + currentTime + " UTC", true),
                                BlockParts.KpiTile("Peak so far", string.Format(CultureInfo.InvariantCulture, "{0:N0} req/s", peakSoFar), "Elapsed " + (head + 1).ToString(CultureInfo.InvariantCulture) + " / " + vals.Count.ToString(CultureInfo.InvariantCulture) + " hrs", null),
                                BlockParts.KpiTile("Milestones reached", string.Format(CultureInfo.InvariantCulture, "{0} / {1}", revealed.Length, milestones.Count), "Click any card to jump", null),
                            ],
                        },
                        new Div
                        {
                            Class = "rounded-panel border border-border bg-surface-raised p-4",
                            Children = [surface],
                        },
                        playBar,
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2.5", Children = callouts },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static readonly string[] DefaultLabels =
    [
        "00:00", "01:00", "02:00", "03:00", "04:00", "05:00", "06:00", "07:00",
        "08:00", "09:00", "10:00", "11:00", "12:00", "13:00", "14:00", "15:00",
        "16:00", "17:00", "18:00", "19:00", "20:00", "21:00", "22:00", "23:00",
    ];

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var bounds = ctx.ContentBox;
        var vals = _lastVals;
        if (vals.Count < 2 || bounds.Width <= 4f || bounds.Height <= 4f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        double maxVal = Math.Max(1e-6, _lastMaxVal);
        int head = Math.Clamp(_lastHead, 0, vals.Count - 1);
        var revealed = _lastRevealed;

        Color lineCol = tokens.Series1;
        Color ghostCol = tokens.Border;
        Color gridCol = tokens.BorderSubtle;
        Color surfaceCol = tokens.Surface;

        float padX = 16f, padT = 20f, padB = 14f;
        float pw = MathF.Max(1f, bounds.Width - padX * 2f);
        float ph = MathF.Max(1f, bounds.Height - padT - padB);
        float left = bounds.Left + padX;
        float top = bounds.Top + padT;
        float bottom = top + ph;

        float MapX(int i) => left + pw * (i / (float)Math.Max(1, vals.Count - 1));
        float MapY(double v) => bottom - (float)(v / maxVal) * ph;

        for (int g = 0; g <= 4; g++)
        {
            float gy = top + ph * (g / 4f);
            dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), gridCol, new Stroke(1f));
        }

        _path.Clear();
        _path.MoveTo(MapX(0), MapY(vals[0]));
        for (int i = 1; i < vals.Count; i++) _path.LineTo(MapX(i), MapY(vals[i]));
        dc.StrokePath(_path.ToPathShared(), ArcColor.WithOpacity(ghostCol, 0.55), new Stroke(1.4f, StrokeCap.Round, StrokeJoin.Round, dashes: [4f, 4f], dashOffset: 0f));

        if (head >= 1)
        {
            _path.Clear();
            _path.MoveTo(MapX(0), bottom);
            for (int i = 0; i <= head; i++) _path.LineTo(MapX(i), MapY(vals[i]));
            _path.LineTo(MapX(head), bottom);
            _path.Close();
            dc.FillPath(_path.ToPathShared(), ArcColor.WithOpacity(lineCol, 0.18));

            _path.Clear();
            _path.MoveTo(MapX(0), MapY(vals[0]));
            for (int i = 1; i <= head; i++) _path.LineTo(MapX(i), MapY(vals[i]));
            dc.StrokePath(_path.ToPathShared(), lineCol, new Stroke(2.5f, StrokeCap.Round, StrokeJoin.Round));
        }

        for (int i = 0; i < revealed.Length; i++)
        {
            var m = revealed[i];
            int mi = Math.Clamp(m.PointIndex, 0, vals.Count - 1);
            float mx = MapX(mi);
            float my = MapY(vals[mi]);
            Color mCol = m.Tone switch
            {
                BlockStatusTone.Success => tokens.Success,
                BlockStatusTone.Warning => tokens.Warning,
                BlockStatusTone.Danger => tokens.Danger,
                _ => tokens.Accent,
            };
            dc.DrawLine(new Point(mx, top), new Point(mx, my), ArcColor.WithOpacity(mCol, 0.45), new Stroke(1.2f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 3f], dashOffset: 0f));
            dc.FillCircle(new Point(mx, my), 5.5f, mCol);
            dc.FillCircle(new Point(mx, my), 2.2f, surfaceCol);
        }

        float hx = MapX(head);
        float hy = MapY(vals[head]);
        dc.DrawLine(new Point(hx, top), new Point(hx, bottom), tokens.Foreground, new Stroke(1.2f));
        dc.FillCircle(new Point(hx, hy), 9f, ArcColor.WithOpacity(lineCol, 0.24));
        dc.FillCircle(new Point(hx, hy), 4.5f, lineCol);
        dc.FillCircle(new Point(hx, hy), 2f, surfaceCol);
    }

    private static readonly double[] DefaultValues =
    [
        1120, 980, 910, 860, 940, 1180, 1620, 2340,
        3410, 4820, 5690, 6120, 5840, 6480, 8920, 9450,
        8710, 7920, 7140, 6230, 5410, 4120, 2980, 2140,
    ];

    private static readonly ReplayMilestone[] DefaultMilestones =
    [
        new(8, "08:00", "EU morning ramp", "Enterprise workspaces opened across London & Berlin.", BlockStatusTone.Accent),
        new(14, "14:00", "v2.0 launch blog live", "Traffic surged 46% within 22 minutes of homepage reveal.", BlockStatusTone.Success),
        new(15, "15:00", "Auto-scale triggered", "Edge cluster scaled from 12 to 24 pods cleanly.", BlockStatusTone.Warning),
        new(20, "20:00", "APAC evening steady state", "p95 latency returned to 44 ms baseline.", BlockStatusTone.Success),
    ];
}
