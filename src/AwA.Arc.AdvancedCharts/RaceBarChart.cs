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

namespace AwA.Arc.AdvancedCharts;

/// <summary>Category group descriptor for <see cref="RaceBarChart"/>.</summary>
public sealed record RaceBarGroup(
    string Id,
    string Label,
    Color? Color = null);

/// <summary>Single contestant's value at a specific frame in <see cref="RaceBarChart"/>.</summary>
public sealed record RaceBarEntry(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    string? Group = null);

/// <summary>One time period keyframe in <see cref="RaceBarChart"/>.</summary>
public sealed record RaceBarFrame(
    string PeriodLabel,
    IReadOnlyList<RaceBarEntry> Entries);

/// <summary>
/// Arc Pro animated bar chart race: continuous 60fps time interpolation between periods,
/// per-bar damped spring rank overtakes, smooth entering/exiting past top-N cutoff,
/// gliding dynamic axis ticks, rolling period readout, group legend, and draggable timeline scrubber.
/// </summary>
public sealed partial class RaceBarChart : Component
{
    private const float RowHeightPx = 30f;
    private const float RowGapPx = 8f;
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly State<int> _renderTick = new(0);
    private readonly State<bool> _playing = new(false);
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly Ref<Element> _sliderRef = new();

    private IDisposable? _rafTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTick;
    private bool _initialized;
    private bool _scrubbing;
    private long? _scrubPointerId;

    // Continuous playback & spring state
    private double _targetTime;
    private double _displayTime;
    private double _timeVel;
    private double _displayMax = 1.0;
    private readonly Dictionary<string, (double Pos, double Vel)> _rankSprings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _groupIndexMap = new(StringComparer.Ordinal);

    public string Title { get; set; } = "Revenue by product";
    public string? Description { get; set; } = "Year to date, 2025";
    public string? Unit { get; set; }
    public IReadOnlyList<RaceBarGroup>? Groups { get; set; }
    public IReadOnlyList<RaceBarFrame> Frames { get; set; } = Array.Empty<RaceBarFrame>();
    public string? HighlightId { get; set; }
    public int MaxBars { get; set; } = 8;
    public int StepIntervalMs { get; set; } = 1400;
    public bool AutoPlay { get; set; }
    public bool Loop { get; set; }
    public Func<double, string>? FormatValue { get; set; }
    public Func<double, string>? FormatTick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        _rankSprings.Clear();
        _groupIndexMap.Clear();
    }

    private void StopLoop()
    {
        _rafTimer?.Dispose();
        _rafTimer = null;
        _hasLastTick = false;
    }

    private void EnsureLoop()
    {
        if (_rafTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastTickTime = clock.Now;
        _hasLastTick = true;

        void ScheduleNext()
        {
            _rafTimer = clock.Schedule(FrameInterval, OnFrame);
        }

        void OnFrame()
        {
            _rafTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk)
            {
                return;
            }

            double dt = _hasLastTick ? (clk.Now - _lastTickTime).TotalSeconds : FrameDtSec;
            _lastTickTime = clk.Now;
            _hasLastTick = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            bool keepRunning = StepPhysics(dt);
            _renderTick.Value = _renderTick.Peek() + 1;

            if (keepRunning)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private bool StepPhysics(double dt)
    {
        var frames = Frames;
        int frameCount = frames?.Count ?? 0;
        if (frameCount < 2)
        {
            _playing.Value = false;
            return false;
        }

        int maxFrame = frameCount - 1;
        bool reduced = ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full;
        double frameDurSec = Math.Max(0.25, StepIntervalMs / 1000.0);
        bool playing = _playing.Peek();

        if (playing && !_scrubbing)
        {
            _targetTime += dt / frameDurSec;
            if (_targetTime >= maxFrame)
            {
                if (Loop)
                {
                    _targetTime = 0.0;
                }
                else
                {
                    _targetTime = maxFrame;
                    _playing.Value = false;
                    playing = false;
                }
            }
        }

        if (reduced)
        {
            _displayTime = Math.Round(Math.Clamp(_targetTime, 0, maxFrame));
            _timeVel = 0;
        }
        else if (playing && !_scrubbing && Math.Abs(_targetTime - _displayTime) < 0.35)
        {
            // During steady forward playback, track continuously without lag
            _displayTime = _targetTime;
            _timeVel = 0;
        }
        else
        {
            // Critically damped spring for smooth stepping, scrubbing, and replay sweep
            const double kTime = 160.0;
            double cTime = 2.0 * Math.Sqrt(kTime);
            double diff = _displayTime - _targetTime;
            double acc = -kTime * diff - cTime * _timeVel;
            _timeVel += acc * dt;
            _displayTime += _timeVel * dt;
            if (Math.Abs(_displayTime - _targetTime) < 0.0008 && Math.Abs(_timeVel) < 0.005)
            {
                _displayTime = _targetTime;
                _timeVel = 0;
            }
        }

        _displayTime = Math.Clamp(_displayTime, 0.0, maxFrame);

        // Compute interpolated values and target ranks
        var interpolated = SampleEntries(frames!, _displayTime, out double leaderVal);
        double targetMax = Math.Max(1.0, leaderVal);
        if (reduced || _displayMax <= 1.001)
        {
            _displayMax = targetMax;
        }
        else
        {
            double alpha = 1.0 - Math.Exp(-10.0 * dt);
            _displayMax += (targetMax - _displayMax) * alpha;
            if (Math.Abs(_displayMax - targetMax) < targetMax * 0.001)
            {
                _displayMax = targetMax;
            }
        }

        // Update per-bar rank spring positions
        bool anySpringActive = false;
        const double kRank = 180.0;
        const double cRank = 23.0;
        for (int r = 0; r < interpolated.Count; r++)
        {
            string id = interpolated[r].Id;
            if (!_rankSprings.TryGetValue(id, out var st) || reduced)
            {
                _rankSprings[id] = (r, 0.0);
                continue;
            }

            double d = st.Pos - r;
            double a = -kRank * d - cRank * st.Vel;
            double nv = st.Vel + a * dt;
            double np = st.Pos + nv * dt;
            if (Math.Abs(np - r) < 0.002 && Math.Abs(nv) < 0.01)
            {
                np = r;
                nv = 0.0;
            }
            else
            {
                anySpringActive = true;
            }
            _rankSprings[id] = (np, nv);
        }

        bool timeSettling = Math.Abs(_displayTime - _targetTime) > 0.001 || Math.Abs(_timeVel) > 0.005;
        bool scaleSettling = Math.Abs(_displayMax - targetMax) > targetMax * 0.002;
        return playing || _scrubbing || timeSettling || scaleSettling || anySpringActive;
    }

    private static List<RaceBarEntry> SampleEntries(IReadOnlyList<RaceBarFrame> frames, double t, out double leaderValue)
    {
        int count = frames.Count;
        if (count == 0)
        {
            leaderValue = 1.0;
            return new List<RaceBarEntry>();
        }

        int lo = Math.Clamp((int)Math.Floor(t), 0, count - 1);
        int hi = Math.Clamp(lo + 1, 0, count - 1);
        double frac = Math.Clamp(t - lo, 0.0, 1.0);

        var loEntries = frames[lo].Entries;
        var hiEntries = frames[hi].Entries;

        Dictionary<string, double>? hiMap = null;
        if (hi != lo)
        {
            hiMap = new Dictionary<string, double>(hiEntries.Count, StringComparer.Ordinal);
            for (int i = 0; i < hiEntries.Count; i++) hiMap[hiEntries[i].Id] = hiEntries[i].Value;
        }

        var list = new List<RaceBarEntry>(loEntries.Count);
        for (int i = 0; i < loEntries.Count; i++)
        {
            var e = loEntries[i];
            double vLo = Math.Max(0, e.Value);
            double vHi = hiMap is not null && hiMap.TryGetValue(e.Id, out var hv) ? Math.Max(0, hv) : vLo;
            double v = vLo + (vHi - vLo) * frac;
            list.Add(e with { Value = v });
        }

        list.Sort((a, b) => b.Value.CompareTo(a.Value));
        leaderValue = list.Count > 0 ? Math.Max(1.0, list[0].Value) : 1.0;
        return list;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var frames = Frames ?? Array.Empty<RaceBarFrame>();
        int frameCount = frames.Count;
        int maxFrame = Math.Max(0, frameCount - 1);
        _ = _renderTick.Value;
        bool storedPlaying = _playing.Value;
        bool playing = _initialized ? storedPlaying : AutoPlay;
        string? hoveredId = _hoveredId.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                bool startPlay = AutoPlay && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && frameCount > 1;
                _playing.Value = startPlay;
                if (startPlay)
                {
                    EnsureLoop();
                }
            }
            return null;
        });

        UseEffect(() =>
        {
            if (playing && frameCount > 1)
            {
                EnsureLoop();
            }
            return null;
        }, playing, frameCount);

        double t = Math.Clamp(_displayTime, 0.0, maxFrame);
        int nearestIdx = frameCount > 0 ? Math.Clamp((int)Math.Round(t), 0, maxFrame) : 0;
        string periodText = frameCount > 0 ? frames[nearestIdx].PeriodLabel : "";

        // Build group color lookup
        _groupIndexMap.Clear();
        if (Groups is { Count: > 0 } groups)
        {
            for (int g = 0; g < groups.Count; g++)
            {
                _groupIndexMap[groups[g].Id] = g;
            }
        }

        // Stable identity color index from frame 0
        var idIndexMap = new Dictionary<string, int>(StringComparer.Ordinal);
        if (frameCount > 0)
        {
            var f0 = frames[0].Entries;
            for (int i = 0; i < f0.Count; i++) idIndexMap[f0[i].Id] = i;
        }

        var ranked = SampleEntries(frames, t, out double leaderVal);
        if (_displayMax <= 1.001) _displayMax = Math.Max(1.0, leaderVal);
        double scaleMax = Math.Max(1.0, _displayMax);

        // Ensure rank springs exist for all entries
        var rankOf = new Dictionary<string, int>(ranked.Count, StringComparer.Ordinal);
        var byId = new Dictionary<string, RaceBarEntry>(ranked.Count, StringComparer.Ordinal);
        for (int r = 0; r < ranked.Count; r++)
        {
            var e = ranked[r];
            rankOf[e.Id] = r;
            byId[e.Id] = e;
            if (!_rankSprings.ContainsKey(e.Id))
            {
                _rankSprings[e.Id] = (r, 0.0);
            }
        }

        // Stable DOM order (from frame 0) so keys stay stable across overtakes
        var stableEntries = new List<RaceBarEntry>(ranked.Count);
        if (frameCount > 0)
        {
            var f0 = frames[0].Entries;
            for (int i = 0; i < f0.Count; i++)
            {
                if (byId.TryGetValue(f0[i].Id, out var e)) stableEntries.Add(e);
            }
        }
        if (stableEntries.Count == 0) stableEntries.AddRange(ranked);

        int visibleBars = Math.Min(Math.Max(1, MaxBars), Math.Max(1, stableEntries.Count));
        float stageHeight = visibleBars * RowHeightPx + Math.Max(0, visibleBars - 1) * RowGapPx;

        // Dynamic nice axis ticks
        double tickStep = ComputeNiceStep(scaleMax, 4);
        var tickList = new List<double>(8);
        for (double tv = 0; tv <= scaleMax * 1.001; tv += tickStep)
        {
            tickList.Add(tv);
            if (tickList.Count >= 8) break;
        }

        // Header tick strip + vertical subtle gridlines
        var tickHeaderNodes = new NodeList(tickList.Count);
        for (int ti = 0; ti < tickList.Count; ti++)
        {
            double tv = tickList[ti];
            double pct = Math.Clamp((tv / scaleMax) * 100.0, 0.0, 100.0);
            string tickLbl = FormatTickValue(tv);
            tickHeaderNodes.Add(new Span(tickLbl)
            {
                Key = tv.ToString("0.##", CultureInfo.InvariantCulture),
                Class = "pointer-events-none absolute top-0 -translate-x-1/2 text-[10px] font-medium tabular-nums text-muted",
                Style = FormattableString.Invariant($"left: {pct:0.##}%;"),
            });
        }

        var gridLineNodes = new NodeList(tickList.Count);
        for (int ti = 0; ti < tickList.Count; ti++)
        {
            double tv = tickList[ti];
            double pct = Math.Clamp((tv / scaleMax) * 100.0, 0.0, 100.0);
            gridLineNodes.Add(new Div
            {
                Key = "g-" + tv.ToString("0.##", CultureInfo.InvariantCulture),
                Class = "pointer-events-none absolute top-0 bottom-0 w-px bg-border-subtle/70",
                Style = FormattableString.Invariant($"left: {pct:0.##}%;"),
            });
        }

        // Build rows positioned on their individual rank spring
        var rowNodes = new NodeList(stableEntries.Count);
        RaceBarEntry? hoveredEntry = null;
        int hoveredRank = 0;

        for (int i = 0; i < stableEntries.Count; i++)
        {
            var entry = stableEntries[i];
            int rank = rankOf.GetValueOrDefault(entry.Id, i);
            double rankPos = _rankSprings.TryGetValue(entry.Id, out var sp) ? sp.Pos : rank;
            float topPx = (float)(rankPos * (RowHeightPx + RowGapPx));

            // Fade items smoothly as they drop past MaxBars
            double visOpacity = rankPos <= visibleBars - 1
                ? 1.0
                : Math.Clamp(1.0 - (rankPos - (visibleBars - 1)), 0.0, 1.0);
            if (visOpacity <= 0.01) continue;

            bool isHighlighted = !string.IsNullOrEmpty(HighlightId) && string.Equals(entry.Id, HighlightId, StringComparison.Ordinal);
            bool isHovered = string.Equals(hoveredId, entry.Id, StringComparison.Ordinal);
            bool dimmed = hoveredId is not null && !isHovered;
            if (isHovered)
            {
                hoveredEntry = entry;
                hoveredRank = rank + 1;
            }

            Color barColor = ResolveEntryColor(tokens, entry, idIndexMap.GetValueOrDefault(entry.Id, i));
            double barPct = Math.Clamp((entry.Value / scaleMax) * 100.0, 1.5, 100.0);
            float fillAlpha = isHighlighted || isHovered ? 0.92f : 0.78f;
            string barBg = AdvChartParts.CssColor(AdvChartParts.WithAlpha(barColor, fillAlpha));
            string formattedVal = FormatEntryValue(entry.Value);

            var barNode = new Div
            {
                Class = "relative h-full rounded-r-[7px] rounded-l-[2px] transition-opacity duration-150",
                Style = FormattableString.Invariant($"width: {barPct:0.##}%; background-color: {barBg};"),
            };
            barNode.Attributes["data-slot"] = "arc-race-bar";

            var valLabel = new UIText(formattedVal)
            {
                Class = AdvChartParts.Cn(
                    "shrink-0 pl-2 text-xs tabular-nums whitespace-nowrap",
                    isHighlighted || isHovered ? "font-semibold text-foreground" : "font-medium text-secondary"),
            };

            var row = new Div
            {
                Key = entry.Id,
                Class = "absolute inset-x-0 top-0 flex items-center gap-3 cursor-pointer select-none",
                Style = FormattableString.Invariant(
                    $"height: {RowHeightPx:0}px; transform: translateY({topPx:0.#}px); opacity: {(dimmed ? visOpacity * 0.42 : visOpacity):0.###};"),
                OnPointerEnter = _ => _hoveredId.Value = entry.Id,
                OnPointerLeave = _ =>
                {
                    if (string.Equals(_hoveredId.Peek(), entry.Id, StringComparison.Ordinal))
                    {
                        _hoveredId.Value = null;
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex w-[124px] shrink-0 items-center justify-end gap-1.5 text-right",
                        Children =
                        [
                            new UIText(entry.Label)
                            {
                                Class = AdvChartParts.Cn(
                                    "truncate text-xs",
                                    isHighlighted || isHovered ? "font-semibold text-foreground" : "font-medium text-secondary"),
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "relative flex h-full flex-1 min-w-0 items-center pr-14",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex h-full w-full items-center",
                                Children = [barNode, valLabel],
                            },
                        ],
                    },
                ],
            };
            row.Attributes["data-slot"] = "arc-race-row";
            row.Attributes["data-rank"] = (rank + 1).ToString(CultureInfo.InvariantCulture);
            row.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
            rowNodes.Add(row);
        }

        // Play / Pause / Replay button
        bool atEnd = frameCount > 1 && !playing && _targetTime >= maxFrame - 0.01;
        var playBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => TogglePlay(maxFrame),
            Children =
            [
                AdvChartParts.Glyph(
                    playing ? ArcIcons.Pause : (atEnd ? ArcIcons.RotateCcw : ArcIcons.Play),
                    "size-3.5 pointer-events-none"),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["aria-label"] = playing ? "Pause race" : (atEnd ? "Replay race" : "Play race");
        playBtn.Attributes["data-slot"] = "arc-race-play";
        playBtn.Attributes["data-playing"] = playing ? "true" : "false";

        // Continuous draggable timeline slider (36px touch target)
        double progressPct = maxFrame > 0 ? Math.Clamp((t / maxFrame) * 100.0, 0.0, 100.0) : 0.0;
        var sliderTrack = new Div
        {
            Ref = _sliderRef,
            Role = Role.Slider,
            TabIndex = 0,
            Class = "relative flex h-9 flex-1 min-w-0 items-center cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control",
            Style = "touch-action: none;",
            OnPointerDown = e => BeginScrub(e, maxFrame),
            OnPointerMove = e => MoveScrub(e, maxFrame),
            OnPointerUp = e => EndScrub(e),
            OnPointerCancel = e => EndScrub(e),
            OnKeyDown = e => HandleKeyDown(e, maxFrame),
            Children =
            [
                new Div
                {
                    Class = "relative h-1.5 w-full rounded-pill bg-surface-muted overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "h-full rounded-pill bg-foreground",
                            Style = FormattableString.Invariant($"width: {progressPct:0.##}%;"),
                        },
                    ],
                },
                new Span
                {
                    Class = "pointer-events-none absolute top-1/2 size-3.5 -translate-x-1/2 -translate-y-1/2 rounded-pill border-2 border-foreground bg-surface shadow-resting",
                    Style = FormattableString.Invariant($"left: {progressPct:0.##}%;"),
                },
            ],
        };
        sliderTrack.Attributes["aria-label"] = "Timeline";
        sliderTrack.Attributes["aria-valuemin"] = "0";
        sliderTrack.Attributes["aria-valuemax"] = maxFrame.ToString(CultureInfo.InvariantCulture);
        sliderTrack.Attributes["aria-valuenow"] = nearestIdx.ToString(CultureInfo.InvariantCulture);
        sliderTrack.Attributes["aria-valuetext"] = periodText;
        sliderTrack.Attributes["data-slot"] = "arc-race-slider";

        string firstPeriod = frameCount > 0 ? frames[0].PeriodLabel : "";
        string lastPeriod = frameCount > 0 ? frames[^1].PeriodLabel : "";

        // Legend (when Groups provided)
        var bodyChildren = new NodeList(5);

        // 1. Header with large rolling period label
        var periodDisplay = new ArcBlurSwap
        {
            ContentKey = periodText,
            Mode = ArcSwapMode.BlurSwap,
            Content = new UIText(periodText)
            {
                Class = "text-2xl font-semibold tracking-tight tabular-nums text-foreground",
            },
        };

        var header = new Div
        {
            Class = "flex flex-wrap items-end justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(hoveredEntry is not null
                            ? $"#{hoveredRank} {hoveredEntry.Label} · {FormatEntryValue(hoveredEntry.Value)}"
                            : (Description ?? ""))
                        {
                            Class = "text-xs text-secondary tabular-nums",
                        },
                    ],
                },
                periodDisplay,
            ],
        };
        bodyChildren.Add(header);

        // 2. Dynamic axis ticks header aligned with plot track
        bodyChildren.Add(new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new Div { Class = "w-[124px] shrink-0" },
                new Div
                {
                    Class = "relative h-4 flex-1 min-w-0 pr-14",
                    Children =
                    [
                        new Div { Class = "relative h-full w-full", Children = tickHeaderNodes },
                    ],
                },
            ],
        });

        // 3. Clipped race stage with vertical gridlines + spring-animated bars
        var gridOverlay = new Div
        {
            Class = "pointer-events-none absolute inset-0 flex items-stretch gap-3",
            Children =
            [
                new Div { Class = "w-[124px] shrink-0" },
                new Div
                {
                    Class = "relative flex-1 min-w-0 pr-14",
                    Children =
                    [
                        new Div { Class = "relative h-full w-full", Children = gridLineNodes },
                    ],
                },
            ],
        };

        var stageItems = new NodeList(rowNodes.Count + 1) { gridOverlay };
        for (int i = 0; i < rowNodes.Count; i++) stageItems.Add(rowNodes[i]);

        bodyChildren.Add(new Div
        {
            Class = "relative w-full overflow-hidden",
            Style = FormattableString.Invariant($"height: {stageHeight:0}px;"),
            Children = stageItems,
        });

        // 4. Optional group legend
        if (Groups is { Count: > 0 } legendGroups)
        {
            var legendNodes = new NodeList(legendGroups.Count);
            for (int g = 0; g < legendGroups.Count; g++)
            {
                var grp = legendGroups[g];
                var gc = AdvChartParts.SeriesColor(tokens, g, grp.Color);
                legendNodes.Add(new Div
                {
                    Key = grp.Id,
                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                    Children =
                    [
                        new Span
                        {
                            Class = "size-2.5 rounded-[3px] shrink-0",
                            Style = "background-color: " + AdvChartParts.CssColor(gc) + ";",
                        },
                        new UIText(grp.Label),
                    ],
                });
            }
            bodyChildren.Add(new Div { Class = "flex flex-wrap items-center gap-4 pt-1", Children = legendNodes });
        }

        // 5. Timeline scrubber bar
        bodyChildren.Add(new Div
        {
            Class = "flex flex-col gap-0.5 border-t border-border-subtle pt-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3",
                    Children = [playBtn, sliderTrack],
                },
                new Div
                {
                    Class = "flex items-center justify-between pl-11 text-[11px] text-muted tabular-nums",
                    Children =
                    [
                        new UIText(firstPeriod),
                        new UIText(lastPeriod),
                    ],
                },
            ],
        });

        var root = new Div
        {
            TabIndex = 0,
            OnKeyDown = e => HandleKeyDown(e, maxFrame),
            Children = bodyChildren,
        };

        return AdvChartParts.Style(
            root,
            "arc-race-bar-chart",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private Color ResolveEntryColor(ArcDesignTokens tokens, RaceBarEntry entry, int fallbackIndex)
    {
        if (entry.Color.HasValue) return entry.Color.Value;
        if (!string.IsNullOrEmpty(entry.Group) && _groupIndexMap.TryGetValue(entry.Group, out int gIdx))
        {
            var grp = Groups![gIdx];
            return AdvChartParts.SeriesColor(tokens, gIdx, grp.Color);
        }
        return AdvChartParts.SeriesColor(tokens, fallbackIndex);
    }

    private string FormatEntryValue(double value)
    {
        if (FormatValue is { } fmt) return fmt(value);
        string core = ArcFormatting.Compact(value);
        return string.IsNullOrWhiteSpace(Unit) ? core : core + " " + Unit;
    }

    private string FormatTickValue(double value)
    {
        if (FormatTick is { } fmt) return fmt(value);
        if (FormatValue is { } fval) return fval(value);
        return ArcFormatting.Compact(value);
    }

    private static double ComputeNiceStep(double maxVal, int targetTicks)
    {
        double rough = Math.Max(1e-6, maxVal / Math.Max(1, targetTicks));
        double pow = Math.Pow(10.0, Math.Floor(Math.Log10(rough)));
        double norm = rough / pow;
        double nice = norm <= 1.5 ? 1.0 : norm <= 3.0 ? 2.0 : norm <= 7.0 ? 5.0 : 10.0;
        return nice * pow;
    }

    private void TogglePlay(int maxFrame)
    {
        _initialized = true;
        bool nowPlaying = _playing.Peek();
        if (!nowPlaying && _targetTime >= maxFrame - 0.01 && maxFrame > 0)
        {
            _targetTime = 0.0;
        }
        bool next = !nowPlaying;
        _playing.Value = next;
        if (next || Math.Abs(_displayTime - _targetTime) > 0.01)
        {
            EnsureLoop();
        }
    }

    private void BeginScrub(PointerEvent e, int maxFrame)
    {
        if (e.Button != PointerButtons.Left || maxFrame <= 0) return;
        e.PreventDefault();
        _initialized = true;
        _playing.Value = false;
        _scrubbing = true;
        _scrubPointerId = e.PointerId;
        if (_sliderRef.Current is { } el) el.SetPointerCapture(e.PointerId);
        UpdateScrubFromPointer(e, maxFrame);
        EnsureLoop();
    }

    private void MoveScrub(PointerEvent e, int maxFrame)
    {
        if (!_scrubbing || _scrubPointerId != e.PointerId) return;
        UpdateScrubFromPointer(e, maxFrame);
    }

    private void EndScrub(PointerEvent e)
    {
        if (!_scrubbing || _scrubPointerId != e.PointerId) return;
        _scrubbing = false;
        _scrubPointerId = null;
        if (_sliderRef.Current is { } el) el.ReleasePointerCapture(e.PointerId);
    }

    private void UpdateScrubFromPointer(PointerEvent e, int maxFrame)
    {
        if (_sliderRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        double pct = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        _targetTime = pct * maxFrame;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _displayTime = Math.Round(_targetTime);
        }
        _renderTick.Value = _renderTick.Peek() + 1;
    }

    private void HandleKeyDown(KeyEvent e, int maxFrame)
    {
        if (e.DefaultPrevented || maxFrame <= 0) return;
        switch (e.Key)
        {
            case " ":
            case "Enter":
                e.PreventDefault();
                TogglePlay(maxFrame);
                break;
            case "ArrowLeft":
                e.PreventDefault();
                _initialized = true;
                _playing.Value = false;
                _targetTime = Math.Max(0, Math.Round(_targetTime) - 1);
                EnsureLoop();
                break;
            case "ArrowRight":
                e.PreventDefault();
                _initialized = true;
                _playing.Value = false;
                _targetTime = Math.Min(maxFrame, Math.Round(_targetTime) + 1);
                EnsureLoop();
                break;
            case "Home":
                e.PreventDefault();
                _initialized = true;
                _playing.Value = false;
                _targetTime = 0;
                EnsureLoop();
                break;
            case "End":
                e.PreventDefault();
                _initialized = true;
                _playing.Value = false;
                _targetTime = maxFrame;
                EnsureLoop();
                break;
            case "Escape":
                _hoveredId.Value = null;
                break;
        }
    }
}
