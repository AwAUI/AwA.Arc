using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Continuous horizontal row of customer wordmarks with Play/Pause toggle and speed selector.
/// </summary>
public sealed partial class LogoMarquee : Component
{
    private static readonly string[] DefaultLogos =
    [
        "KESTREL", "NORTHWIND", "SOLSTICE", "VERIDIAN", "HALCYON", "MERIDIAN", "HYPERION", "VANGUARD",
    ];

    private static readonly string[] SpeedLabels = ["Slow", "Normal", "Fast"];
    private static readonly double[] SpeedStepPx = [0.9, 1.8, 3.2];

    private readonly State<bool> _playing = new(true);
    private readonly State<int> _speedIndex = new(1);
    private readonly State<double> _offset = new(0.0);
    private IDisposable? _timer;

    public string Eyebrow { get; set; } = "Powering modern engineering teams worldwide";
    public IReadOnlyList<string>? Logos { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var logos = Logos is { Count: > 0 } ? Logos : DefaultLogos;
        bool playing = _playing.Value;
        int speedIdx = Math.Clamp(_speedIndex.Value, 0, SpeedStepPx.Length - 1);
        double offset = _offset.Value;

        bool allowMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (playing && allowMotion) EnsureTimer();
        else StopTimer();

        var trackItems = new NodeList();
        for (int repeat = 0; repeat < 2; repeat++)
        {
            for (int i = 0; i < logos.Count; i++)
            {
                trackItems.Add(new Div
                {
                    Class = "inline-flex items-center gap-2 rounded-pill border border-border-subtle bg-surface-raised px-4 py-2 text-xs font-bold tracking-[0.18em] text-secondary shrink-0 select-none",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent"),
                        new UIText(logos[i]),
                    ],
                });
            }
        }

        var speedPills = new NodeList();
        for (int i = 0; i < SpeedLabels.Length; i++)
        {
            int captured = i;
            speedPills.Add(BlockParts.PillButton(SpeedLabels[i], i == speedIdx, () => _speedIndex.Value = captured));
        }

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _playing.Value = !_playing.Peek(),
                    Children =
                    [
                        BlockParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"),
                        new UIText(playing ? "Pause" : "Play"),
                    ],
                },
                new Div { Class = "flex items-center gap-1", Children = speedPills },
            ],
        };

        return BlockParts.Shell(
            "arc-block-logo-marquee",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Customer marquee", Eyebrow, controls, ArcIcons.Globe),
                new Div
                {
                    Class = "overflow-hidden py-6 px-4 bg-surface",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-4 whitespace-nowrap",
                            Style = string.Format(CultureInfo.InvariantCulture, "transform: translateX(-{0:0.##}px);", offset % 480.0),
                            Children = trackItems,
                        },
                    ],
                },
            ]);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(40), Tick);
        void Tick()
        {
            _timer = null;
            if (!IsMounted || !_playing.Peek() || Root?.Clock is null) return;
            int idx = Math.Clamp(_speedIndex.Peek(), 0, SpeedStepPx.Length - 1);
            _offset.Value = (_offset.Peek() + SpeedStepPx[idx]) % 480.0;
            ScheduleNext();
        }
        ScheduleNext();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }
}
