using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Bold website footer featuring an oversized scrolling wordmark marquee with
/// Pause/Play and speed controls above structured footer link columns.
/// </summary>
public sealed partial class FooterMarquee : Component
{
    private static readonly string[] SpeedLabels = ["0.5×", "1×", "2×"];
    private static readonly double[] SpeedFactors = [0.5, 1.0, 2.0];

    private readonly State<bool> _playing = new(true);
    private readonly State<int> _speedIndex = new(1);
    private readonly State<double> _offsetPx = new(0.0);
    private IDisposable? _timer;

    public string Wordmark { get; set; } = "AWA ARC STUDIO";
    public string Tagline { get; set; } = "Precision UI primitives and full-screen blocks for .NET desktop & web.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        bool playing = _playing.Value;
        int speedIdx = Math.Clamp(_speedIndex.Value, 0, SpeedFactors.Length - 1);
        double offset = _offsetPx.Value;

        bool allowMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (playing && allowMotion) EnsureTimer();
        else StopTimer();

        var words = new NodeList();
        for (int i = 0; i < 6; i++)
        {
            words.Add(new Span
            {
                Class = "text-4xl sm:text-6xl font-bold tracking-tighter text-foreground/85 shrink-0 select-none",
                Children = [new UIText(Wordmark)],
            });
            words.Add(new Span
            {
                Class = "text-2xl sm:text-4xl font-light text-accent shrink-0 select-none",
                Children = [new UIText("·")],
            });
        }

        var track = new Div
        {
            Class = "flex items-center gap-8 whitespace-nowrap",
            Style = string.Format(CultureInfo.InvariantCulture, "transform: translateX(-{0:0.##}px);", offset % 380.0),
            Children = words,
        };

        var speedPills = new NodeList();
        for (int i = 0; i < SpeedLabels.Length; i++)
        {
            int captured = i;
            speedPills.Add(BlockParts.PillButton(SpeedLabels[i], i == speedIdx, () => _speedIndex.Value = captured));
        }

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 px-6 py-3 border-b border-border-subtle bg-surface-muted/40",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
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
                                new UIText(playing ? "Pause marquee" : "Play marquee"),
                            ],
                        },
                        new Span { Class = "text-xs text-muted", Children = [new UIText(playing ? "Scrolling live" : "Paused")] },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = speedPills },
            ],
        };

        var marqueeBand = new Div
        {
            Class = "overflow-hidden py-8 border-b border-border bg-surface-raised/60",
            Children = [track],
        };

        var linkGrid = new Div
        {
            Class = "p-6 grid grid-cols-2 sm:grid-cols-4 gap-6 text-xs",
            Children =
            [
                new Div
                {
                    Class = "col-span-2 sm:col-span-1 flex flex-col gap-2",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("AwA.Arc")] },
                        new Span { Class = "text-secondary leading-relaxed", Children = [new UIText(Tagline)] },
                    ],
                },
                LinkColumn("Product", ["Components", "Marketing Blocks", "GradientMesh", "Pricing"]),
                LinkColumn("Developers", ["Documentation", "NativeAOT Guide", "Changelog", "GitHub"]),
                LinkColumn("Company", ["About", "Careers", "Security", "Contact"]),
            ],
        };

        var bottomBar = new Div
        {
            Class = "px-6 py-3 border-t border-border-subtle flex flex-wrap items-center justify-between gap-2 text-[11px] text-muted",
            Children =
            [
                new UIText("© 2026 AwA.Arc Studio. All rights reserved."),
                new UIText("MIT Licensed Primitives · Built with AwAUI"),
            ],
        };

        return BlockParts.Shell(
            "arc-block-footer-marquee",
            Class,
            Rest,
            [controls, marqueeBand, linkGrid, bottomBar]);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(40), Tick);
        void Tick()
        {
            _timer = null;
            if (!IsMounted || !_playing.Peek() || Root?.Clock is null) return;
            int idx = Math.Clamp(_speedIndex.Peek(), 0, SpeedFactors.Length - 1);
            _offsetPx.Value = (_offsetPx.Peek() + 2.2 * SpeedFactors[idx]) % 380.0;
            ScheduleNext();
        }
        ScheduleNext();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private static Div LinkColumn(string title, string[] links)
    {
        var items = new NodeList
        {
            new Span { Class = "font-semibold text-foreground mb-1", Children = [new UIText(title)] },
        };
        for (int i = 0; i < links.Length; i++)
        {
            items.Add(new Span { Class = "text-secondary hover:text-foreground cursor-pointer", Children = [new UIText(links[i])] });
        }
        return new Div { Class = "flex flex-col gap-1.5", Children = items };
    }
}
