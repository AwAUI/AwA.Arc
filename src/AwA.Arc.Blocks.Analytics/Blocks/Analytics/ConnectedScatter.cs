using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Single monthly dual-measure coordinate in <see cref="ConnectedScatter"/>.</summary>
public sealed record ConnectedScatterPoint(string Month, double XValue, double YValue);

/// <summary>Named trajectory series in <see cref="ConnectedScatter"/>.</summary>
public sealed record ConnectedScatterSeries(
    string Id,
    string Name,
    string XLabel,
    string YLabel,
    string XUnit,
    string YUnit,
    double TargetY,
    IReadOnlyList<ConnectedScatterPoint> Points);

/// <summary>
/// Two-measure connected scatter trajectory plot across months with play/step scrubber controls,
/// series switcher, healthy-zone target threshold shading, and synced dual-metric readouts.
/// </summary>
public sealed partial class ConnectedScatter : Component
{
    private readonly State<string> _seriesId = new("saas");
    private readonly State<int> _headIndex = new(11);
    private readonly State<bool> _playing = new(false);
    private readonly State<string> _announcement = new("");
    private IDisposable? _playTimer;

    public string Title { get; set; } = "Connected scatter trajectory";
    public string Subtitle { get; set; } = "Track two coupled metrics across 12 months. Scrub or play to trace how efficiency and growth move together.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopPlayback();
    }

    private void StopPlayback()
    {
        _playTimer?.Dispose();
        _playTimer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var series = GetSeries(_seriesId.Value);
        var pts = series.Points;
        int maxIdx = Math.Max(0, pts.Count - 1);
        int headIdx = Math.Clamp(_headIndex.Value, 0, maxIdx);
        bool playing = _playing.Value;

        UseEffect(() =>
        {
            StopPlayback();
            if (!playing || Root?.Clock is not { } clock) return null;

            void ScheduleNext()
            {
                _playTimer = clock.Schedule(TimeSpan.FromMilliseconds(420), () =>
                {
                    _playTimer = null;
                    if (!IsMounted || !_playing.Peek()) return;
                    int next = _headIndex.Peek() + 1;
                    if (next > maxIdx)
                    {
                        _playing.Value = false;
                        return;
                    }
                    _headIndex.Value = next;
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopPlayback;
        }, playing, _seriesId.Value);

        var current = pts[headIdx];
        var start = pts[0];
        bool inHealthyZone = current.YValue >= series.TargetY;

        double minX = pts.Min(p => p.XValue) * 0.92;
        double maxX = pts.Max(p => p.XValue) * 1.06;
        double minY = Math.Min(pts.Min(p => p.YValue), series.TargetY) * 0.9;
        double maxY = Math.Max(pts.Max(p => p.YValue), series.TargetY) * 1.08;
        if (Math.Abs(maxX - minX) < 1e-6) maxX = minX + 1;
        if (Math.Abs(maxY - minY) < 1e-6) maxY = minY + 1;

        var seriesOptions = AllSeries.Select(s => new SegmentedOption(s.Id, s.Name)).ToArray();
        var trailing = new SegmentedControl
        {
            Options = seriesOptions,
            Value = series.Id,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _playing.Value = false;
                _seriesId.Value = v;
                _headIndex.Value = GetSeries(v).Points.Count - 1;
                _announcement.Value = "Switched trajectory to " + GetSeries(v).Name;
            },
        };

        // PaintSurface trajectory
        Color lineColor = tokens.Series1;
        Color healthyColor = tokens.Success;
        Color gridColor = tokens.BorderSubtle;
        Color axisColor = tokens.Border;
        Color surfaceColor = tokens.Surface;

        var plot = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 10f || bounds.Height <= 10f) return;
            float padL = 32f, padR = 24f, padT = 22f, padB = 26f;
            float pw = MathF.Max(1f, bounds.Width - padL - padR);
            float ph = MathF.Max(1f, bounds.Height - padT - padB);
            float left = bounds.Left + padL;
            float top = bounds.Top + padT;
            float bottom = top + ph;

            float MapX(double vx) => left + (float)((vx - minX) / (maxX - minX)) * pw;
            float MapY(double vy) => bottom - (float)((vy - minY) / (maxY - minY)) * ph;

            // Healthy target zone fill (above target Y)
            float targetYPos = MapY(series.TargetY);
            if (targetYPos > top)
            {
                dc.FillRect(new Rect(left, top, pw, targetYPos - top), ArcColor.WithOpacity(healthyColor, 0.10));
            }

            // Gridlines
            var gridStroke = new Stroke(1f);
            for (int g = 0; g <= 4; g++)
            {
                float gy = top + ph * (g / 4f);
                dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), gridColor, gridStroke);
                float gx = left + pw * (g / 4f);
                dc.DrawLine(new Point(gx, top), new Point(gx, bottom), gridColor, gridStroke);
            }

            // Target threshold dashed line
            dc.DrawLine(
                new Point(left, targetYPos),
                new Point(left + pw, targetYPos),
                healthyColor,
                new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round, dashes: [5f, 4f], dashOffset: 0f));

            // Full faint ghost trajectory
            if (pts.Count >= 2)
            {
                var ghost = new PathBuilder();
                ghost.MoveTo(MapX(pts[0].XValue), MapY(pts[0].YValue));
                for (int i = 1; i < pts.Count; i++) ghost.LineTo(MapX(pts[i].XValue), MapY(pts[i].YValue));
                dc.StrokePath(ghost.ToPath(), ArcColor.WithOpacity(axisColor, 0.7), new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round));
            }

            // Active connected path up to headIdx
            if (headIdx >= 1)
            {
                for (int i = 1; i <= headIdx; i++)
                {
                    float age = (float)i / Math.Max(1, headIdx);
                    var p0 = new Point(MapX(pts[i - 1].XValue), MapY(pts[i - 1].YValue));
                    var p1 = new Point(MapX(pts[i].XValue), MapY(pts[i].YValue));
                    Color segCol = ArcColor.WithOpacity(lineColor, 0.35 + 0.65 * age);
                    dc.DrawLine(p0, p1, segCol, new Stroke(2.6f, StrokeCap.Round, StrokeJoin.Round));
                }
            }

            // Historical nodes
            for (int i = 0; i <= headIdx; i++)
            {
                var p = new Point(MapX(pts[i].XValue), MapY(pts[i].YValue));
                if (i == headIdx)
                {
                    Color headCol = inHealthyZone ? healthyColor : lineColor;
                    dc.FillCircle(p, 9f, ArcColor.WithOpacity(headCol, 0.22));
                    dc.FillCircle(p, 5f, headCol);
                    dc.FillCircle(p, 2.2f, surfaceColor);
                }
                else
                {
                    dc.FillCircle(p, 3f, surfaceColor);
                    dc.StrokePath(VectorPath.FromEllipse(new Rect(p.X - 3f, p.Y - 3f, 6f, 6f)), lineColor, new Stroke(1.5f));
                }
            }
        })
        {
            Width = 580f,
            Height = 270f,
            PaintVersion = HashCode.Combine(headIdx, series.Name, pts.Count),
            ClipToBounds = true,
            Style = "width: 100%; height: 270px;",
            Class = "block select-none",
        };

        // Dual metric readouts
        double dx = current.XValue - start.XValue;
        double dy = current.YValue - start.YValue;

        var readouts = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
            Children =
            [
                BlockParts.KpiTile(
                    series.XLabel,
                    current.XValue.ToString("0.0", CultureInfo.InvariantCulture) + series.XUnit,
                    string.Format(CultureInfo.InvariantCulture, "{0:+0.0;-0.0;0.0}{1} vs {2}", dx, series.XUnit, start.Month),
                    dx >= 0),
                BlockParts.KpiTile(
                    series.YLabel,
                    current.YValue.ToString("0.0", CultureInfo.InvariantCulture) + series.YUnit,
                    string.Format(CultureInfo.InvariantCulture, "{0:+0.0;-0.0;0.0}{1} vs {2}", dy, series.YUnit, start.Month),
                    dy >= 0),
                BlockParts.KpiTile(
                    "Target zone (" + series.TargetY.ToString("0.#", CultureInfo.InvariantCulture) + series.YUnit + ")",
                    inHealthyZone ? "Healthy" : "Below target",
                    "Month: " + current.Month,
                    inHealthyZone),
            ],
        };

        // Playback and scrubber controls
        var playBtn = BlockParts.PillButton(
            playing ? "Pause" : "Play",
            playing,
            () =>
            {
                if (!playing && headIdx >= maxIdx)
                {
                    _headIndex.Value = 0;
                }
                _playing.Value = !playing;
            },
            icon: playing ? ArcIcons.Pause : ArcIcons.Play);

        var controlsBar = new Div
        {
            Class = "flex items-center gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                playBtn,
                BlockParts.PillButton("←", false, () =>
                {
                    _playing.Value = false;
                    if (headIdx > 0) _headIndex.Value = headIdx - 1;
                }),
                BlockParts.PillButton("→", false, () =>
                {
                    _playing.Value = false;
                    if (headIdx < maxIdx) _headIndex.Value = headIdx + 1;
                }),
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
                            Value = headIdx,
                            ValueChanged = v =>
                            {
                                _playing.Value = false;
                                _headIndex.Value = Math.Clamp((int)Math.Round(v), 0, maxIdx);
                            },
                        },
                    ],
                },
                new Badge
                {
                    Variant = BadgeVariant.Outline,
                    Children = [new UIText(current.Month)],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-connected-scatter",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.ChartLine),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        readouts,
                        new Div
                        {
                            Class = "relative rounded-panel border border-border bg-surface-raised p-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between text-[11px] text-muted px-2 pb-1",
                                    Children =
                                    [
                                        new UIText("Y: " + series.YLabel + " (" + series.YUnit + ")") { Class = "font-medium text-secondary" },
                                        new UIText("Healthy threshold >= " + series.TargetY.ToString("0.#", CultureInfo.InvariantCulture) + series.YUnit) { Class = "text-success font-medium" },
                                    ],
                                },
                                plot,
                                new Div
                                {
                                    Class = "flex items-center justify-between text-[11px] text-muted px-2 pt-1",
                                    Children =
                                    [
                                        new UIText(minX.ToString("0.#", CultureInfo.InvariantCulture) + series.XUnit) { Class = "tabular-nums" },
                                        new UIText("X: " + series.XLabel) { Class = "font-medium text-secondary" },
                                        new UIText(maxX.ToString("0.#", CultureInfo.InvariantCulture) + series.XUnit) { Class = "tabular-nums" },
                                    ],
                                },
                            ],
                        },
                        controlsBar,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static ConnectedScatterSeries GetSeries(string id)
        => AllSeries.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal)) ?? AllSeries[0];

    private static readonly ConnectedScatterSeries[] AllSeries =
    [
        new("saas", "Rule of 40", "YoY ARR Growth", "FCF Margin", "%", "%", 18.0,
        [
            new("Aug 25", 22.0, 11.4), new("Sep 25", 24.5, 12.8), new("Oct 25", 26.8, 14.1),
            new("Nov 25", 29.2, 15.0), new("Dec 25", 33.4, 16.5), new("Jan 26", 31.8, 17.8),
            new("Feb 26", 34.0, 19.2), new("Mar 26", 36.2, 20.6), new("Apr 26", 38.1, 21.4),
            new("May 26", 39.5, 22.8), new("Jun 26", 41.0, 23.5), new("Jul 26", 43.2, 24.9),
        ]),
        new("cac", "Unit Economics", "CAC Payback", "Net Retention", " mo", "%", 115.0,
        [
            new("Aug 25", 16.8, 108.2), new("Sep 25", 16.2, 109.4), new("Oct 25", 15.5, 111.0),
            new("Nov 25", 14.9, 112.5), new("Dec 25", 14.2, 114.2), new("Jan 26", 13.8, 115.8),
            new("Feb 26", 13.1, 117.1), new("Mar 26", 12.6, 118.4), new("Apr 26", 12.1, 119.2),
            new("May 26", 11.7, 120.8), new("Jun 26", 11.4, 121.6), new("Jul 26", 10.9, 123.1),
        ]),
    ];
}
