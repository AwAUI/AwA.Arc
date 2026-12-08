using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Chapter in the <see cref="DnsResolution"/> lookup sequence.</summary>
public enum DnsResolutionStep
{
    ClientQuery,
    CacheMiss,
    RootQuery,
    RootReferral,
    TldQuery,
    TldReferral,
    AuthQuery,
    AuthAnswer,
    CacheStore,
    ClientAnswer,
    RepeatCached,
    Done,
}

/// <summary>Network participant inside <see cref="DnsResolution"/>.</summary>
public enum DnsResolutionNode
{
    Browser,
    Resolver,
    RootServer,
    TldServer,
    Authoritative,
}

/// <summary>
/// Animated explainer of recursive DNS resolution: packets travel between Browser, Recursive Resolver, Root,
/// TLD, and Authoritative name servers with live cache state, TTL tracking, round-trip metrics, and exchange log.
/// </summary>
public sealed partial class DnsResolution : Component
{
    private readonly record struct ExchangeSpec(
        DnsResolutionStep Step,
        DnsResolutionNode From,
        DnsResolutionNode To,
        string Label,
        int AddedMs,
        int AddedRtt,
        bool IsResponse);

    private static readonly ExchangeSpec[] FullExchanges =
    [
        new(DnsResolutionStep.ClientQuery, DnsResolutionNode.Browser, DnsResolutionNode.Resolver, "Query A record", 4, 1, false),
        new(DnsResolutionStep.CacheMiss, DnsResolutionNode.Resolver, DnsResolutionNode.Resolver, "Resolver cache miss", 1, 0, false),
        new(DnsResolutionStep.RootQuery, DnsResolutionNode.Resolver, DnsResolutionNode.RootServer, "Ask root (.) nameserver", 12, 1, false),
        new(DnsResolutionStep.RootReferral, DnsResolutionNode.RootServer, DnsResolutionNode.Resolver, "Refer to .dev TLD servers", 12, 0, true),
        new(DnsResolutionStep.TldQuery, DnsResolutionNode.Resolver, DnsResolutionNode.TldServer, "Ask .dev TLD nameserver", 16, 1, false),
        new(DnsResolutionStep.TldReferral, DnsResolutionNode.TldServer, DnsResolutionNode.Resolver, "Refer to authoritative NS", 15, 0, true),
        new(DnsResolutionStep.AuthQuery, DnsResolutionNode.Resolver, DnsResolutionNode.Authoritative, "Ask domain authoritative NS", 19, 1, false),
        new(DnsResolutionStep.AuthAnswer, DnsResolutionNode.Authoritative, DnsResolutionNode.Resolver, "Return A record + TTL", 19, 0, true),
        new(DnsResolutionStep.CacheStore, DnsResolutionNode.Resolver, DnsResolutionNode.Resolver, "Store answer in resolver cache", 1, 0, true),
        new(DnsResolutionStep.ClientAnswer, DnsResolutionNode.Resolver, DnsResolutionNode.Browser, "Deliver IP address to browser", 4, 0, true),
        new(DnsResolutionStep.RepeatCached, DnsResolutionNode.Browser, DnsResolutionNode.Resolver, "Second lookup → instant cache hit", 2, 1, true),
    ];

    private static readonly float[] DashedLink = [4f, 4f];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _stepKey = new(0);
    private readonly State<bool> _playing = new(true);
    private readonly State<double> _speed = new(1.0);
    private IDisposable? _timer;
    private double _storyTime;
    private int _lastStepIdx = -1;
    private bool _userControlled;

    public string Title { get; set; } = "DNS resolution";
    public string Domain { get; set; } = "docs.lumen-garden.dev";
    public string Address { get; set; } = "203.0.113.42";
    public int TimeToLive { get; set; } = 300;
    public bool IsRepeatLookupShown { get; set; } = true;
    public bool AutoPlay { get; set; } = true;
    public double Speed { get; set; } = 1.0;
    public Action<DnsResolutionStep>? OnStepChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _speed.Value = Speed > 0 ? Speed : 1.0;
        if (!AutoPlay || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _playing.Value = false;
            _storyTime = StepCount();
            EmitStepIfChanged(StepCount());
            return;
        }
        _playing.Value = true;
        ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private int StepCount() => IsRepeatLookupShown ? FullExchanges.Length : FullExchanges.Length - 1;

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek()) return;

        int total = StepCount();
        _storyTime += 0.033 * Math.Clamp(_speed.Peek(), 0.25, 4.0) * 0.95;
        if (_storyTime >= total + 1.8) _storyTime = 0.0;

        EmitStepIfChanged(total);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void EmitStepIfChanged(int total)
    {
        int idx = _storyTime >= total ? total : Math.Clamp((int)_storyTime, 0, total - 1);
        if (idx != _lastStepIdx)
        {
            _lastStepIdx = idx;
            _stepKey.Value = idx;
            var step = idx >= total ? DnsResolutionStep.Done : FullExchanges[idx].Step;
            OnStepChanged?.Invoke(step);
        }
    }

    private void TogglePlay()
    {
        _userControlled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next)
        {
            if (_storyTime >= StepCount()) _storyTime = 0.0;
            ScheduleTick();
        }
        else
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void StepForward()
    {
        _userControlled = true;
        _playing.Value = false;
        _timer?.Dispose();
        _timer = null;
        int total = StepCount();
        double next = Math.Floor(_storyTime + 0.001) + 1.0;
        _storyTime = next > total ? 0.0 : next;
        EmitStepIfChanged(total);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void Restart()
    {
        _userControlled = true;
        _storyTime = 0.0;
        _lastStepIdx = -1;
        _playing.Value = true;
        EmitStepIfChanged(StepCount());
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _stepKey.Value;
        int total = StepCount();
        bool isPlaying = _userControlled ? _playing.Value : (AutoPlay && _playing.Value);
        bool done = _storyTime >= total;
        int stepIdx = done ? total - 1 : Math.Clamp((int)_storyTime, 0, total - 1);
        var current = FullExchanges[stepIdx];

        int totalMs = 0;
        int totalRtt = 0;
        for (int i = 0; i <= stepIdx; i++)
        {
            totalMs += FullExchanges[i].AddedMs;
            totalRtt += FullExchanges[i].AddedRtt;
        }

        bool isCached = stepIdx >= 8;
        bool isCacheHit = stepIdx == 10;
        bool hasAddress = stepIdx >= 9;

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Globe, "size-4 text-accent shrink-0"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(Domain) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-xs font-mono text-secondary truncate" },
                    ],
                },
                new Span(hasAddress ? FormattableString.Invariant($"A {Address}") : "Resolving...")
                {
                    Class = ArcSpecialParts.Cn(
                        "rounded-pill border px-2.5 py-0.5 text-xs font-mono font-medium",
                        hasAddress ? "border-success/35 bg-success-subtle text-success" : "border-accent/30 bg-accent-subtle text-accent"),
                },
            ],
        };

        var surface = new DrawingSurface(ctx =>
        {
            int tot = StepCount();
            bool d = _storyTime >= tot;
            int si = d ? tot - 1 : Math.Clamp((int)_storyTime, 0, tot - 1);
            float pt = d ? 1f : (float)Math.Clamp(_storyTime - si, 0.0, 1.0);
            DrawTopology(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, FullExchanges[si], pt, si >= 8, si == 10, d);
        })
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 200f,
            Style = "width: 100%; height: 200px;",
            Class = "block",
        };

        var nodeLegend = new Div
        {
            Class = "grid grid-cols-5 gap-1.5 text-center text-[11px]",
            Children =
            [
                MakeNodeTag("Browser", current.From == DnsResolutionNode.Browser || current.To == DnsResolutionNode.Browser),
                MakeNodeTag("Resolver", current.From == DnsResolutionNode.Resolver || current.To == DnsResolutionNode.Resolver),
                MakeNodeTag("Root (.)", current.From == DnsResolutionNode.RootServer || current.To == DnsResolutionNode.RootServer),
                MakeNodeTag("TLD (.dev)", current.From == DnsResolutionNode.TldServer || current.To == DnsResolutionNode.TldServer),
                MakeNodeTag("Auth NS", current.From == DnsResolutionNode.Authoritative || current.To == DnsResolutionNode.Authoritative),
            ],
        };

        var telemetry = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                MakeMetric("Round trips", totalRtt.ToString(CultureInfo.InvariantCulture)),
                MakeMetric("Elapsed", FormattableString.Invariant($"{totalMs} ms")),
                MakeMetric("Cache", isCacheHit ? "HIT (2 ms)" : isCached ? FormattableString.Invariant($"TTL {TimeToLive}s") : "MISS"),
            ],
        };

        var playBtn = MakeBtn(isPlaying ? ArcIcons.Pause : ArcIcons.Play, isPlaying ? "Pause" : "Play", "arc-dns-resolution-play", TogglePlay);
        var stepBtn = MakeBtn(ArcIcons.ChevronRight, "Step", "arc-dns-resolution-step", StepForward);
        var restartBtn = MakeBtn(ArcIcons.RotateCcw, "Restart", "arc-dns-resolution-restart", Restart);

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
            Children =
            [
                new UIText(FormattableString.Invariant($"Step {stepIdx + 1}/{total}: {current.Label}"))
                {
                    Class = "text-xs font-medium text-secondary flex-1 min-w-[180px]",
                },
                new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn, restartBtn] },
            ],
        };

        var root = new Div
        {
            Children =
            [
                header,
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/35 p-3 flex flex-col gap-2",
                    Children = [surface, nodeLegend],
                },
                telemetry,
                footer,
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-dns-resolution",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static Div MakeNodeTag(string name, bool active)
        => new()
        {
            Class = ArcSpecialParts.Cn(
                "rounded-pill border px-1.5 py-0.5 truncate transition-colors",
                active ? "border-accent/40 bg-accent-subtle text-accent font-semibold" : "border-border-subtle bg-surface text-muted"),
            Children = [new UIText(name)],
        };

    private static Div MakeMetric(string label, string value)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2",
            Children =
            [
                new UIText(label) { Class = "text-[11px] text-muted" },
                new UIText(value) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static UIButton MakeBtn(AwAUI.Svg.SvgDocument glyph, string label, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static void DrawTopology(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        ExchangeSpec current,
        float packetT,
        bool isCached,
        bool isCacheHit,
        bool done)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        Point pBrowser = new(w * 0.12f, h * 0.50f);
        Point pResolver = new(w * 0.44f, h * 0.50f);
        Point pRoot = new(w * 0.84f, h * 0.20f);
        Point pTld = new(w * 0.84f, h * 0.50f);
        Point pAuth = new(w * 0.84f, h * 0.80f);

        Point PosOf(DnsResolutionNode node) => node switch
        {
            DnsResolutionNode.Browser => pBrowser,
            DnsResolutionNode.Resolver => pResolver,
            DnsResolutionNode.RootServer => pRoot,
            DnsResolutionNode.TldServer => pTld,
            _ => pAuth,
        };

        var linkStroke = new Stroke(1.6f, StrokeCap.Round, StrokeJoin.Round, 4f, DashedLink);
        Color baseLink = tokens.BorderStrong;
        dc.DrawLine(pBrowser, pResolver, baseLink, linkStroke);
        dc.DrawLine(pResolver, pRoot, baseLink, linkStroke);
        dc.DrawLine(pResolver, pTld, baseLink, linkStroke);
        dc.DrawLine(pResolver, pAuth, baseLink, linkStroke);

        // Active exchange line and animated packet
        Point pFrom = PosOf(current.From);
        Point pTo = PosOf(current.To);
        Color pktColor = isCacheHit ? tokens.Success : current.IsResponse ? tokens.Series2 : tokens.Accent;
        if (current.From != current.To)
        {
            dc.DrawLine(pFrom, pTo, ArcSpecialParts.WithAlpha(pktColor, 0.55f), new Stroke(2.4f, StrokeCap.Round));
            float px = pFrom.X + (pTo.X - pFrom.X) * packetT;
            float py = pFrom.Y + (pTo.Y - pFrom.Y) * packetT;
            ArcSpecialParts.DrawCircle(dc, px, py, 10f, ArcSpecialParts.WithAlpha(pktColor, 0.24f));
            ArcSpecialParts.DrawCircle(dc, px, py, 5f, pktColor);
        }
        else
        {
            // Self pulse on resolver (cache miss/store)
            float pulseR = 22f + packetT * 14f;
            Color ringC = current.Step == DnsResolutionStep.CacheMiss ? tokens.Warning : tokens.Success;
            ArcSpecialParts.StrokeCircle(dc, pResolver.X, pResolver.Y, pulseR, ArcSpecialParts.WithAlpha(ringC, 1f - packetT), new Stroke(2f));
        }

        // Draw the 5 nodes
        DrawNode(dc, pBrowser, 18f, tokens, current.From == DnsResolutionNode.Browser || current.To == DnsResolutionNode.Browser, tokens.Series1, done);
        DrawNode(dc, pResolver, 22f, tokens, current.From == DnsResolutionNode.Resolver || current.To == DnsResolutionNode.Resolver, isCached ? tokens.Success : tokens.Accent, isCached);
        DrawNode(dc, pRoot, 15f, tokens, current.From == DnsResolutionNode.RootServer || current.To == DnsResolutionNode.RootServer, tokens.Series3, false);
        DrawNode(dc, pTld, 15f, tokens, current.From == DnsResolutionNode.TldServer || current.To == DnsResolutionNode.TldServer, tokens.Series4, false);
        DrawNode(dc, pAuth, 15f, tokens, current.From == DnsResolutionNode.Authoritative || current.To == DnsResolutionNode.Authoritative, tokens.Success, false);
    }

    private static void DrawNode(DrawingContext dc, Point center, float r, ArcDesignTokens tokens, bool active, Color accent, bool ringOk)
    {
        if (active)
        {
            ArcSpecialParts.DrawCircle(dc, center.X, center.Y, r + 7f, ArcSpecialParts.WithAlpha(accent, 0.16f));
        }
        ArcSpecialParts.DrawCircle(dc, center.X, center.Y, r, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, r, active || ringOk ? accent : tokens.BorderStrong, new Stroke(active ? 2.4f : 1.6f));
        ArcSpecialParts.DrawCircle(dc, center.X, center.Y, r * 0.34f, active || ringOk ? accent : tokens.TextMuted);
    }
}
