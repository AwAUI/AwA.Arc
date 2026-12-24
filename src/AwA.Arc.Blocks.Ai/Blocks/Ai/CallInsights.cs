using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Recorded sales call analyzer with playhead scrubber, sentiment curve, speaker lanes, synchronized transcript, talk-time split, and action checklist.</summary>
public sealed partial class CallInsights : Component
{
    private sealed record TranscriptLine(int Minute, string Timestamp, string Speaker, bool IsRep, string Topic, string Text, double Sentiment);
    private sealed record ActionItem(string Id, string Text, string Owner);

    private static readonly double[] s_sentiment = [0.62, 0.71, 0.68, 0.54, 0.49, 0.74, 0.82, 0.88];

    private static readonly TranscriptLine[] s_lines =
    [
        new(1, "01:12", "Elena (AE)", true, "Intro", "Thanks for joining — we pulled your staging latency benchmarks ahead of the renewal discussion.", 0.72),
        new(6, "06:40", "Marcus (VP Eng)", false, "Security", "Our main blocker is EU data residency and ensuring prompts never get retained for model training.", 0.51),
        new(12, "12:18", "Elena (AE)", true, "Security", "Zero-data-retention is enforced at the gateway level and EU-Central pinning is live today.", 0.78),
        new(19, "19:05", "Marcus (VP Eng)", false, "Pricing", "If we expand from 40 to 105 seats this quarter, can you honor the annual volume tier?", 0.84),
        new(24, "24:30", "Elena (AE)", true, "Next steps", "Yes — I will send the updated order form and SOC 2 addendum by 4 PM today.", 0.90),
    ];

    private static readonly ActionItem[] s_actions =
    [
        new("act-1", "Send 105-seat annual order form with 18% volume tier", "Elena"),
        new("act-2", "Share EU-Central residency & zero-retention DPA addendum", "Elena"),
        new("act-3", "Introduce security architect for SSO test tenant", "Marcus"),
    ];

    private readonly State<double> _playheadMin = new(12.0);
    private readonly State<bool> _playing = new(false);
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _checkedActions = new(StringComparer.Ordinal) { "act-2" };
    private IDisposable? _timer;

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
        _ = _revision.Value;
        double playhead = _playheadMin.Value;
        bool playing = _playing.Value;
        var motion = ArcThemeManager.MotionLevel;

        UseEffect(() =>
        {
            StopTimer();
            if (!playing || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock) return null;

            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(500), () =>
                {
                    _timer = null;
                    if (!IsMounted || !_playing.Peek()) return;
                    double next = Math.Min(26.0, _playheadMin.Peek() + 1.0);
                    _playheadMin.Value = next;
                    if (next >= 26.0)
                    {
                        _playing.Value = false;
                        _announcement.Value = "Playback completed.";
                        return;
                    }
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopTimer;
        }, playing, motion);

        var activeLine = s_lines.OrderBy(l => Math.Abs(l.Minute - playhead)).First();

        var momentPills = new NodeList();
        foreach (var line in s_lines)
        {
            var l = line;
            momentPills.Add(BlockParts.PillButton($"{l.Timestamp} · {l.Topic}", l.Timestamp == activeLine.Timestamp, () => _playheadMin.Value = l.Minute));
        }

        var transcriptRows = new NodeList();
        foreach (var line in s_lines)
        {
            var l = line;
            bool current = l.Timestamp == activeLine.Timestamp;
            var row = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-1 rounded-control border p-3 text-left cursor-pointer",
                    current ? "border-accent bg-accent-subtle/30" : "border-border-subtle bg-surface hover:border-border-strong"),
                OnClick = _ => _playheadMin.Value = l.Minute,
                Children =
                [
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
                                    new Badge { Key = l.Timestamp + "-spk", Variant = l.IsRep ? BadgeVariant.Secondary : BadgeVariant.Outline, Children = [new UIText(l.Speaker)] },
                                    new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(l.Timestamp)] },
                                ],
                            },
                            new Badge { Key = l.Timestamp + "-top", Variant = l.Sentiment >= 0.7 ? BadgeVariant.Success : BadgeVariant.Warning, Children = [new UIText(l.Topic)] },
                        ],
                    },
                    new Div { Class = "text-xs text-foreground leading-relaxed", Children = [new UIText(l.Text)] },
                ],
            };
            row.Attributes["type"] = "button";
            transcriptRows.Add(row);
        }

        var actionNodes = new NodeList();
        foreach (var act in s_actions)
        {
            var a = act;
            bool done = _checkedActions.Contains(a.Id);
            var btn = new UIButton
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2 text-left text-xs cursor-pointer hover:border-border-strong",
                OnClick = _ =>
                {
                    if (!_checkedActions.Add(a.Id)) _checkedActions.Remove(a.Id);
                    _announcement.Value = $"{a.Text} {(done ? "unchecked" : "completed")}.";
                    _revision.Value = _revision.Peek() + 1;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(done ? ArcIcons.CircleCheck : ArcIcons.Circle, done ? "size-4 text-success shrink-0" : "size-4 text-muted shrink-0"),
                            new Span { Class = done ? "line-through text-muted" : "text-foreground", Children = [new UIText(a.Text)] },
                        ],
                    },
                    new Badge { Key = a.Id + "-own", Variant = BadgeVariant.Default, Children = [new UIText(a.Owner)] },
                ],
            };
            btn.Attributes["type"] = "button";
            actionNodes.Add(btn);
        }

        var playbackControls = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (playing)
                        {
                            StopTimer();
                            _playing.Value = false;
                            _announcement.Value = "Playback paused.";
                            return;
                        }

                        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
                        {
                            // Under Reduced/Off motion, advance directly to the next call moment without a timer loop
                            var nextMoment = s_lines.FirstOrDefault(l => l.Minute > playhead);
                            _playheadMin.Value = nextMoment is not null ? nextMoment.Minute : s_lines[0].Minute;
                            _playing.Value = false;
                            _announcement.Value = "Jumped to next call moment.";
                            return;
                        }

                        if (playhead >= 26.0) _playheadMin.Value = 0.0;
                        _playing.Value = true;
                        _announcement.Value = "Playback started.";
                    },
                    Children =
                    [
                        BlockParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3.5 mr-1"),
                        new UIText(playing ? "Pause" : "Play"),
                    ],
                },
                new Span { Class = "text-xs font-medium text-secondary tabular-nums", Children = [new UIText($"{playhead.ToString("00", CultureInfo.InvariantCulture)}:00 / 26:00")] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-call-insights",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Call insights · Northwind Enterprise Renewal", "26m recorded call · Positive closing sentiment (88%)", playbackControls, ArcIcons.Phone),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-3 flex-wrap",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Sentiment timeline & playhead", $"Active: {activeLine.Topic}"),
                                        new Sparkline { Values = s_sentiment, Width = 180f, Height = 32f, ShowArea = true, ShowEndDot = true },
                                    ],
                                },
                                new Slider
                                {
                                    Min = 0,
                                    Max = 26,
                                    Step = 1,
                                    Value = playhead,
                                    ValueChanged = v => _playheadMin.Value = v,
                                },
                                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = momentPills },
                            ],
                        },
                        new Div
                        {
                            Class = "grid grid-cols-1 lg:grid-cols-5 gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "lg:col-span-3 flex flex-col gap-2",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Synchronized transcript"),
                                        .. transcriptRows,
                                    ],
                                },
                                new Div
                                {
                                    Class = "lg:col-span-2 flex flex-col gap-4",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4",
                                            Children =
                                            [
                                                AiBlockParts.SectionHeading("Talk-time split", "Balanced 44% / 56%"),
                                                new Div
                                                {
                                                    Class = "flex h-2.5 w-full overflow-hidden rounded-pill bg-surface-muted",
                                                    Children =
                                                    [
                                                        new Div { Class = "bg-accent h-full", Style = "width: 44%" },
                                                        new Div { Class = "bg-success h-full", Style = "width: 56%" },
                                                    ],
                                                },
                                                new Div
                                                {
                                                    Class = "flex items-center justify-between text-[11px] text-secondary",
                                                    Children = [new UIText("Elena (AE) · 44%"), new UIText("Marcus (Customer) · 56%")],
                                                },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4",
                                            Children =
                                            [
                                                AiBlockParts.SectionHeading("Action items", $"{_checkedActions.Count}/{s_actions.Length} done"),
                                                .. actionNodes,
                                            ],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
