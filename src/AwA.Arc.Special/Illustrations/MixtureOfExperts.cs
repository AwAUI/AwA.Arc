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

/// <summary>Specialist sub-network inside <see cref="MixtureOfExperts"/>.</summary>
public sealed record MixtureOfExpertsExpert(string Name, string Description);

/// <summary>Token with per-expert gating scores for <see cref="MixtureOfExperts"/>.</summary>
public sealed record MixtureOfExpertsToken(string Text, IReadOnlyList<double> Scores);

/// <summary>Single routed edge between a token and an expert.</summary>
public sealed record MixtureOfExpertsRoute(int TokenIndex, int ExpertIndex, double Weight, int Rank, bool Dropped);

/// <summary>
/// Interactive Mixture-of-Experts routing illustration: tokens flow through a gating router to their Top-K
/// specialist experts with glowing Bezier probability ribbons, particle streams, capacity load bars,
/// and zero DOM rebuilds during token-flight frames via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/>.
/// </summary>
public sealed partial class MixtureOfExperts : Component
{
    private static readonly IReadOnlyList<MixtureOfExpertsExpert> DefaultExperts =
    [
        new("Syntax", "Brackets, identifiers and language names."),
        new("Digits", "Whole numbers and digits inside dates."),
        new("Marks", "Commas, parentheses and sentence ends."),
        new("People", "Names of people, places and products."),
        new("Glue", "Short function words that join a sentence."),
        new("Actions", "Verbs and things someone does."),
        new("Time", "Months, weekdays and relative times."),
        new("Math", "Operators, variables and equations."),
    ];

    private static readonly IReadOnlyList<MixtureOfExpertsToken> DefaultTokens =
    [
        new("Ada", [24, 6, 3, 58, 7, 3, 5, 4]),
        new("wrote", [5, 3, 6, 4, 17, 61, 4, 5]),
        new("f", [47, 5, 4, 6, 5, 4, 7, 29]),
        new("(", [18, 4, 55, 3, 4, 6, 3, 5]),
        new("x", [31, 6, 3, 5, 7, 3, 5, 44]),
        new(")", [5, 3, 57, 4, 3, 7, 4, 21]),
        new("=", [3, 5, 23, 6, 5, 4, 7, 52]),
        new("7", [6, 63, 5, 3, 4, 6, 3, 20]),
        new("on", [4, 6, 3, 5, 46, 3, 27, 4]),
        new("Jan", [5, 3, 6, 22, 3, 7, 56, 5]),
        new("3", [3, 41, 4, 6, 5, 4, 36, 3]),
        new("in", [6, 4, 5, 3, 50, 19, 3, 5]),
        new("Rust", [38, 6, 3, 45, 7, 3, 5, 4]),
        new("today", [5, 3, 6, 4, 3, 26, 48, 5]),
        new(".", [3, 5, 60, 6, 18, 4, 7, 3]),
    ];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _tokenIndex = new(0);
    private readonly State<int> _topK = new(2);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _pulseT = 0.45;
    private bool _userToggled;

    public string Title { get; set; } = "Mixture of experts";
    public IReadOnlyList<MixtureOfExpertsExpert>? Experts { get; set; }
    public IReadOnlyList<MixtureOfExpertsToken>? Tokens { get; set; }
    public int TopK { get; set; } = 2;
    public double CapacityFactor { get; set; } = 1.0;
    public double TotalParametersB { get; set; } = 47.0;
    public bool AutoPlay { get; set; } = true;
    public Action<int, IReadOnlyList<MixtureOfExpertsRoute>>? OnTokenRouted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _topK.Value = Math.Clamp(TopK, 1, 2);
        bool play = AutoPlay && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        _playing.Value = play;
        if (play) ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<MixtureOfExpertsExpert> GetExperts() => Experts is { Count: > 0 } e ? e : DefaultExperts;
    private IReadOnlyList<MixtureOfExpertsToken> GetTokens() => Tokens is { Count: > 0 } t ? t : DefaultTokens;

    private void ScheduleTick()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(28), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek() || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;

        _pulseT += 0.028 * 1.15;
        if (_pulseT >= 1.0)
        {
            _pulseT = 0.0;
            var toks = GetTokens();
            int next = (_tokenIndex.Peek() + 1) % toks.Count;
            _tokenIndex.Value = next;
            var routes = ComputeRoutes(toks, GetExperts().Count, _topK.Peek(), CapacityFactor, out _);
            var forToken = new List<MixtureOfExpertsRoute>();
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i].TokenIndex == next) forToken.Add(routes[i]);
            }
            OnTokenRouted?.Invoke(next, forToken);
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private static List<MixtureOfExpertsRoute> ComputeRoutes(
        IReadOnlyList<MixtureOfExpertsToken> toks,
        int expertCount,
        int k,
        double capacityFactor,
        out int[] loads)
    {
        int cap = Math.Max(2, (int)Math.Ceiling(toks.Count * k / (double)Math.Max(1, expertCount) * Math.Max(0.5, capacityFactor)));
        loads = new int[expertCount];
        var routes = new List<MixtureOfExpertsRoute>(toks.Count * k);

        for (int ti = 0; ti < toks.Count; ti++)
        {
            var scores = toks[ti].Scores;
            int n = Math.Min(expertCount, scores.Count);
            var indices = new int[n];
            for (int j = 0; j < n; j++) indices[j] = j;
            Array.Sort(indices, (a, b) => scores[b].CompareTo(scores[a]));

            int take = Math.Min(k, n);
            double sum = 0;
            for (int r = 0; r < take; r++) sum += Math.Max(0.01, scores[indices[r]]);
            for (int r = 0; r < take; r++)
            {
                int ei = indices[r];
                bool dropped = loads[ei] >= cap;
                if (!dropped) loads[ei]++;
                routes.Add(new MixtureOfExpertsRoute(ti, ei, Math.Max(0.01, scores[ei]) / sum, r, dropped));
            }
        }
        return routes;
    }

    private void SelectToken(int idx)
    {
        _userToggled = true;
        _playing.Value = false;
        _timer?.Dispose();
        _timer = null;
        _tokenIndex.Value = idx;
        _pulseT = 0.65;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void TogglePlay()
    {
        _userToggled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next) ScheduleTick();
        else
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    protected override Node Build()
    {
        var experts = GetExperts();
        var toks = GetTokens();
        int k = _topK.Value;
        int curTok = Math.Clamp(_tokenIndex.Value, 0, toks.Count - 1);
        bool isPlaying = _userToggled ? _playing.Value : (AutoPlay && _playing.Value);

        var routes = ComputeRoutes(toks, experts.Count, k, CapacityFactor, out var loads);
        int cap = Math.Max(2, (int)Math.Ceiling(toks.Count * k / (double)Math.Max(1, experts.Count) * Math.Max(0.5, CapacityFactor)));
        double activeB = TotalParametersB * (0.14 + 0.86 * (k / (double)Math.Max(1, experts.Count)));

        var activeRoutes = new List<MixtureOfExpertsRoute>(k);
        for (int i = 0; i < routes.Count; i++)
        {
            if (routes[i].TokenIndex == curTok) activeRoutes.Add(routes[i]);
        }

        var topKBar = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int opt = 1; opt <= 2; opt++)
        {
            int val = opt;
            bool active = k == val;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2.5 py-0.5 text-xs font-medium border-0 cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => { _topK.Value = val; },
                Children = [new UIText(FormattableString.Invariant($"Top-{val}"))],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = FormattableString.Invariant($"arc-mixture-of-experts-top-{val}");
            topKBar.Children.Add(btn);
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Cpu, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(FormattableString.Invariant($"{activeB:0.0}B / {TotalParametersB:0}B active"))
                        {
                            Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[11px] font-semibold tabular-nums text-accent",
                        },
                    ],
                },
                topKBar,
            ],
        };

        var tokenStrip = new Div { Class = "flex flex-wrap items-center gap-1" };
        for (int i = 0; i < toks.Count; i++)
        {
            int idx = i;
            bool active = i == curTok;
            var chip = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-control border px-2 py-0.5 text-xs font-mono cursor-pointer transition-colors",
                    active
                        ? "border-accent bg-accent text-accent-foreground font-semibold"
                        : "border-border-subtle bg-surface-muted/60 text-foreground hover:bg-surface-muted"),
                OnClick = _ => SelectToken(idx),
                Children = [new UIText(toks[i].Text)],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-mixture-of-experts-token";
            tokenStrip.Children.Add(chip);
        }

        var surface = new DrawingSurface(ctx =>
            DrawRouting(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, experts.Count, activeRoutes, loads, cap, (float)_pulseT))
        {
            Ref = _surfaceRef,
            Width = 540f,
            Height = 180f,
            Style = "width: 100%; height: 180px;",
            Class = "block",
        };

        var expertRow = new Div { Class = "grid grid-cols-4 sm:grid-cols-8 gap-1.5" };
        for (int ei = 0; ei < experts.Count; ei++)
        {
            int rank = -1;
            bool dropped = false;
            double weight = 0;
            for (int r = 0; r < activeRoutes.Count; r++)
            {
                if (activeRoutes[r].ExpertIndex == ei)
                {
                    rank = activeRoutes[r].Rank;
                    dropped = activeRoutes[r].Dropped;
                    weight = activeRoutes[r].Weight;
                }
            }
            string tileClass = rank == 0
                ? "border-accent bg-accent-subtle text-accent"
                : rank > 0
                    ? (dropped ? "border-warning/60 bg-warning-subtle text-warning" : "border-series-2/60 bg-surface-raised text-foreground")
                    : "border-border-subtle bg-surface-muted/40 text-muted";

            expertRow.Children.Add(new Div
            {
                Class = ArcSpecialParts.Cn("flex flex-col items-center rounded-control border px-1.5 py-1.5 text-center", tileClass),
                Children =
                [
                    new UIText(experts[ei].Name) { Class = "text-[11px] font-semibold truncate w-full" },
                    new UIText(rank >= 0 ? FormattableString.Invariant($"{weight * 100:0}%") : FormattableString.Invariant($"{loads[ei]}/{cap}"))
                    {
                        Class = "text-[10px] tabular-nums opacity-80",
                    },
                ],
            });
        }

        string routeDesc = activeRoutes.Count > 0
            ? FormattableString.Invariant($"\"{toks[curTok].Text}\" → {experts[activeRoutes[0].ExpertIndex].Name} ({activeRoutes[0].Weight * 100:0}%)")
                + (activeRoutes.Count > 1
                    ? FormattableString.Invariant($" + {experts[activeRoutes[1].ExpertIndex].Name} ({activeRoutes[1].Weight * 100:0}%{(activeRoutes[1].Dropped ? ", capped" : "")})")
                    : "")
            : toks[curTok].Text;

        var playBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => TogglePlay(),
            Children = [ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"), new UIText(isPlaying ? "Pause" : "Play")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-mixture-of-experts-play";

        var stepBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => SelectToken((curTok + 1) % toks.Count),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5"), new UIText("Next token")],
        };
        stepBtn.Attributes["type"] = "button";
        stepBtn.Attributes["data-slot"] = "arc-mixture-of-experts-step";

        var root = new Div
        {
            Children =
            [
                header,
                tokenStrip,
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/35 p-3 flex flex-col gap-2",
                    Children = [surface, expertRow],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new UIText(routeDesc) { Class = "text-xs font-medium text-secondary flex-1 min-w-[180px]" },
                        new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-mixture-of-experts",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static void DrawRouting(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        int expertCount,
        List<MixtureOfExpertsRoute> activeRoutes,
        int[] loads,
        int cap,
        float pulse)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        Point router = new(w * 0.5f, 28f);
        float bottomY = h - 24f;

        // Ambient glow behind router
        var hubAura = new RadialGradientBrush(
            router,
            78f,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Accent, tokens.IsDark ? 0.22f : 0.14f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Accent, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, router.X, router.Y, 78f, new Paint(hubAura));

        // Inactive expert channels & capacity load bars
        for (int i = 0; i < expertCount; i++)
        {
            float ex = (i + 0.5f) * (w / Math.Max(1, expertCount));
            var pb = new PathBuilder();
            pb.MoveTo(router);
            pb.CubicTo(new Point(router.X, h * 0.48f), new Point(ex, h * 0.52f), new Point(ex, bottomY));
            dc.StrokePath(pb.ToPath(), ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.34f), new Stroke(1.2f));

            // Expert docking socket
            ArcSpecialParts.DrawCircle(dc, ex, bottomY, 4.2f, tokens.SurfaceRaised);
            ArcSpecialParts.StrokeCircle(dc, ex, bottomY, 4.2f, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.7f), new Stroke(1.2f));

            // Mini capacity meter at bottom
            float fillRatio = Math.Clamp(loads[i] / (float)Math.Max(1, cap), 0f, 1f);
            float bw = MathF.Min(32f, (w / Math.Max(1, expertCount)) * 0.58f);
            var barBg = new Rect(ex - bw * 0.5f, bottomY + 10f, bw, 5.5f);
            dc.FillRoundRect(new RoundRect(barBg, 2.75f), tokens.ControlTrack);
            if (fillRatio > 0.01f)
            {
                var barFill = new Rect(ex - bw * 0.5f, bottomY + 10f, bw * fillRatio, 5.5f);
                dc.FillRoundRect(new RoundRect(barFill, 2.75f), fillRatio >= 1f ? tokens.Warning : tokens.Series1);
            }
        }

        // Active Top-K routed Bezier ribbons + multi-bead luminous photon streams
        for (int r = 0; r < activeRoutes.Count; r++)
        {
            var rt = activeRoutes[r];
            float ex = (rt.ExpertIndex + 0.5f) * (w / Math.Max(1, expertCount));
            Color c = rt.Dropped ? tokens.Warning : (rt.Rank == 0 ? tokens.Accent : tokens.Series2);
            Point c1 = new(router.X, h * 0.48f);
            Point c2 = new(ex, h * 0.52f);
            Point end = new(ex, bottomY);

            var pb = new PathBuilder();
            pb.MoveTo(router);
            pb.CubicTo(c1, c2, end);
            var path = pb.ToPath();

            // Outer soft glow ribbon + crisp core stroke
            float coreW = (float)(2.2 + rt.Weight * 3.4);
            dc.StrokePath(path, ArcSpecialParts.WithAlpha(c, 0.22f), new Stroke(coreW + 5f, StrokeCap.Round));
            dc.StrokePath(path, c, new Stroke(coreW, StrokeCap.Round));

            // Lit expert docking port
            ArcSpecialParts.DrawCircle(dc, ex, bottomY, 9f, ArcSpecialParts.WithAlpha(c, 0.24f));
            ArcSpecialParts.DrawCircle(dc, ex, bottomY, 4.8f, c);

            // Multi-bead token trail along cubic Bezier
            for (int trail = 2; trail >= 0; trail--)
            {
                float t = Math.Clamp(pulse - trail * 0.075f, 0f, 1f);
                float u = 1f - t;
                float bx = u * u * u * router.X + 3f * u * u * t * c1.X + 3f * u * t * t * c2.X + t * t * t * end.X;
                float by = u * u * u * router.Y + 3f * u * u * t * c1.Y + 3f * u * t * t * c2.Y + t * t * t * end.Y;
                float fade = 1f - trail * 0.30f;
                if (trail == 0)
                {
                    ArcSpecialParts.DrawCircle(dc, bx, by, 9.5f, ArcSpecialParts.WithAlpha(c, 0.32f));
                    ArcSpecialParts.DrawCircle(dc, bx, by, 4.5f, c);
                    ArcSpecialParts.DrawCircle(dc, bx, by, 2.0f, new Color(1f, 1f, 1f, 0.95f));
                }
                else
                {
                    ArcSpecialParts.DrawCircle(dc, bx, by, 3.2f * fade, ArcSpecialParts.WithAlpha(c, 0.65f * fade));
                }
            }
        }

        // Gating router hub
        ArcSpecialParts.DrawCircle(dc, router.X, router.Y, 21f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.16f));
        ArcSpecialParts.DrawCircle(dc, router.X, router.Y, 13.5f, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, router.X, router.Y, 13.5f, tokens.Accent, new Stroke(2.4f));
        ArcSpecialParts.DrawCircle(dc, router.X, router.Y, 4.6f, tokens.Accent);
    }
}
