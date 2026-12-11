using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Bold website footer featuring an oversized scrolling wordmark marquee with
/// Pause/Play, speed controls, and zero-rebuild 60Hz+ seamless <c>translate3d</c> scrolling.
/// </summary>
public sealed partial class FooterMarquee : Component
{
    private const double GapPx = 32.0;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly string[] SpeedLabels = ["0.5×", "1×", "2×"];
    private static readonly double[] SpeedPxPerSec = [32.0, 64.0, 128.0];

    private readonly State<bool> _playing = new(true);
    private readonly State<int> _speedIndex = new(1);
    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _firstHalfRef = new();

    private double _offsetPx;
    private IDisposable? _timer;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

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
        int speedIdx = Math.Clamp(_speedIndex.Value, 0, SpeedPxPerSec.Length - 1);
        bool allowMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        UseEffect(() =>
        {
            if (playing && allowMotion) EnsureTimer();
            else StopTimer();
            return null;
        }, playing, allowMotion, speedIdx);

        Node BuildHalf(Ref<Element>? halfRef, string keyPrefix, bool ariaHidden)
        {
            var words = new NodeList(8);
            for (int i = 0; i < 4; i++)
            {
                words.Add(new Span
                {
                    Key = $"{keyPrefix}-w-{i}",
                    Class = "text-4xl sm:text-6xl font-bold tracking-tighter text-foreground/85 shrink-0 select-none",
                    Children = [new UIText(Wordmark)],
                });
                words.Add(new Span
                {
                    Key = $"{keyPrefix}-d-{i}",
                    Class = "text-2xl sm:text-4xl font-light text-accent shrink-0 select-none",
                    Children = [new UIText("·")],
                });
            }
            var group = new Div
            {
                Key = keyPrefix,
                Ref = halfRef,
                Class = "flex items-center gap-8 shrink-0 whitespace-nowrap",
                Children = words,
            };
            if (ariaHidden) group.Attributes["aria-hidden"] = "true";
            return group;
        }

        var track = new Div
        {
            Ref = _trackRef,
            Class = "flex items-center gap-8 whitespace-nowrap will-change-transform",
            Style = FormattableString.Invariant($"transform: translate3d(-{_offsetPx:0.##}px, 0, 0);"),
            Children =
            [
                BuildHalf(_firstHalfRef, "half-a", ariaHidden: false),
                BuildHalf(null, "half-b", ariaHidden: true),
            ],
        };

        var speedPills = new NodeList(SpeedLabels.Length);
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
        _tickAction ??= Tick;
        _hasLastTickTime = false;
        _timer = clock.Schedule(s_frameStep, _tickAction);
    }

    private void Tick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek() || Root?.Clock is not { } clock) return;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : (1.0 / 60.0);
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.05) dt = 1.0 / 60.0;

        int idx = Math.Clamp(_speedIndex.Peek(), 0, SpeedPxPerSec.Length - 1);
        double halfW = _firstHalfRef.Current is { } halfEl && halfEl.BoundingRect.Width > 32f
            ? halfEl.BoundingRect.Width + GapPx
            : 1200.0;

        _offsetPx += SpeedPxPerSec[idx] * dt;
        if (_offsetPx >= halfW)
        {
            _offsetPx %= halfW;
        }

        _trackRef.Current?.SetStyleOverride(
            "transform",
            FormattableString.Invariant($"translate3d(-{_offsetPx:0.##}px, 0, 0)"));

        _timer = clock.Schedule(s_frameStep, _tickAction!);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastTickTime = false;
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
