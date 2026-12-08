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

/// <summary>Candidate thought node inside a <see cref="ReasoningTree"/>.</summary>
public sealed record ReasoningThought(
    string Id,
    string Label,
    double Score,
    string Detail,
    IReadOnlyList<ReasoningThought>? Children = null);

/// <summary>
/// Interactive Tree-of-Thoughts beam search explainer: proposes candidate thoughts across three depths, scores and
/// prunes branches by <see cref="BeamWidth"/>, and highlights the winning reasoning path to the final answer.
/// </summary>
public sealed partial class ReasoningTree : Component
{
    private static readonly IReadOnlyList<ReasoningThought> DefaultThoughts =
    [
        new("A", "Copy in batches", 0.80, "Copy in nightly 5 TB batches keeping the old cluster live.",
        [
            new("A1", "Oldest first", 0.85, "Move cold albums first so errors impact fewest users.",
            [
                new("A1a", "Done Sunday", 0.88, "Finish last batch Sunday night and cut over Monday morning."),
                new("A1b", "Verify Monday", 0.69, "Spend Monday comparing checksums before switching reads."),
            ]),
            new("A2", "Skip checksums", 0.28, "Skip verification to save six hours of copy time.",
            [
                new("A2a", "Trust copy", 0.25, "Switch reads Saturday and repair broken photos reactively."),
            ]),
        ]),
        new("B", "Pause uploads", 0.35, "Freeze customer uploads for the weekend.",
        [
            new("B1", "Queue writes", 0.47, "Hold uploads in a queue and replay after transfer.",
            [
                new("B1a", "Replay waves", 0.55, "Replay queued uploads region by region."),
            ]),
        ]),
        new("C", "Mirror + switch", 0.72, "Dual-write new photos, backfill archive, then cut over.",
        [
            new("C1", "Shadow reads", 0.64, "Compare old and new responses for a full week.",
            [
                new("C1a", "Next Friday", 0.79, "Switch next Friday after quiet shadow traffic."),
            ]),
            new("C2", "By region", 0.78, "Shift reads one region at a time starting smallest.",
            [
                new("C2a", "Small region 1st", 0.93, "Switch smallest region Saturday, rest Sunday if error rate stays flat."),
                new("C2b", "Auto rollback", 0.86, "Switch all regions with automatic rollback above 0.3% errors."),
            ]),
        ]),
    ];

    private static readonly float[] PrunedDash = [3f, 3f];

    private sealed class FlatNode
    {
        public required ReasoningThought Thought { get; init; }
        public required int Depth { get; init; }
        public required int ParentIdx { get; init; }
        public bool Kept { get; set; }
        public bool OnWinningPath { get; set; }
        public Point Pos { get; set; }
    }

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _depthKey = new(0);
    private readonly State<int> _beamWidth = new(2);
    private readonly State<bool> _playing = new(true);
    private readonly State<string?> _inspectedId = new((string?)null);
    private IDisposable? _timer;
    private double _storyTime;
    private bool _answeredEmitted;
    private bool _userControlled;
    private int _lastDepthKey = -1;

    public string Title { get; set; } = "Tree of thoughts";
    public string ModelName { get; set; } = "Lumen 4";
    public string Question { get; set; } = "How should we move the 40 TB photo archive?";
    public string QuestionDetail { get; set; } = "Move 40 TB of customer photos to the new cluster this weekend without taking uploads offline.";
    public IReadOnlyList<ReasoningThought>? Thoughts { get; set; }
    public int BeamWidth { get; set; } = 2;
    public bool AutoPlay { get; set; } = true;
    public Action<ReasoningThought>? OnAnswered { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _beamWidth.Value = Math.Clamp(BeamWidth, 1, 3);
        if (!AutoPlay || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _playing.Value = false;
            _storyTime = 4.0;
            SyncDepthKey();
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

    private IReadOnlyList<ReasoningThought> GetThoughts() => Thoughts is { Count: > 0 } t ? t : DefaultThoughts;

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek()) return;

        _storyTime += 0.033 * 0.55;
        if (_storyTime >= 4.0 && !_answeredEmitted)
        {
            _answeredEmitted = true;
            var (_, winner) = EvaluateBeam(GetThoughts(), _beamWidth.Peek());
            if (winner is not null) OnAnswered?.Invoke(winner);
        }
        if (_storyTime >= 5.5)
        {
            _storyTime = 0.0;
            _answeredEmitted = false;
        }

        SyncDepthKey();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void SyncDepthKey()
    {
        int rd = Math.Clamp((int)Math.Floor(_storyTime) + 1, 1, 4);
        int key = rd * 2 + (_storyTime >= 3.5 ? 1 : 0);
        if (key != _lastDepthKey)
        {
            _lastDepthKey = key;
            _depthKey.Value = key;
        }
    }

    private static (List<FlatNode> Nodes, ReasoningThought? Winner) EvaluateBeam(IReadOnlyList<ReasoningThought> roots, int beam)
    {
        var nodes = new List<FlatNode>();
        void AddRec(IReadOnlyList<ReasoningThought> list, int depth, int parentIdx)
        {
            for (int i = 0; i < list.Count; i++)
            {
                int myIdx = nodes.Count;
                nodes.Add(new FlatNode { Thought = list[i], Depth = depth, ParentIdx = parentIdx });
                if (list[i].Children is { Count: > 0 } kids && depth < 3)
                {
                    AddRec(kids, depth + 1, myIdx);
                }
            }
        }
        AddRec(roots, 1, -1);

        // Beam search depth by depth
        var activeParents = new HashSet<int> { -1 };
        int winnerIdx = -1;
        for (int depth = 1; depth <= 3; depth++)
        {
            var candidates = new List<int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Depth == depth && activeParents.Contains(nodes[i].ParentIdx))
                {
                    candidates.Add(i);
                }
            }
            candidates.Sort((a, b) => nodes[b].Thought.Score.CompareTo(nodes[a].Thought.Score));
            var nextParents = new HashSet<int>();
            int keep = Math.Min(beam, candidates.Count);
            for (int k = 0; k < keep; k++)
            {
                nodes[candidates[k]].Kept = true;
                nextParents.Add(candidates[k]);
            }
            if (depth == 3 && candidates.Count > 0)
            {
                winnerIdx = candidates[0];
            }
            activeParents = nextParents;
        }

        int cur = winnerIdx;
        while (cur >= 0)
        {
            nodes[cur].OnWinningPath = true;
            cur = nodes[cur].ParentIdx;
        }

        return (nodes, winnerIdx >= 0 ? nodes[winnerIdx].Thought : null);
    }

    private void SetBeam(int beam)
    {
        _userControlled = true;
        _beamWidth.Value = Math.Clamp(beam, 1, 3);
        _storyTime = 0.0;
        _answeredEmitted = false;
        _lastDepthKey = -1;
        _playing.Value = true;
        SyncDepthKey();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void TogglePlay()
    {
        _userControlled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next)
        {
            if (_storyTime >= 4.0) { _storyTime = 0.0; _answeredEmitted = false; }
            ScheduleTick();
        }
    }

    protected override Node Build()
    {
        _ = _depthKey.Value;
        int beam = _beamWidth.Value;
        bool isPlaying = _userControlled ? _playing.Value : (AutoPlay && _playing.Value);
        var (nodes, winner) = EvaluateBeam(GetThoughts(), beam);
        int revealedDepth = Math.Clamp((int)Math.Floor(_storyTime) + 1, 1, 4);
        bool showWinner = _storyTime >= 3.5;

        var beamBar = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int b = 1; b <= 3; b++)
        {
            int val = b;
            bool active = beam == val;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2 py-0.5 text-xs font-medium border-0 cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => SetBeam(val),
                Children = [new UIText(FormattableString.Invariant($"Beam {val}"))],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = FormattableString.Invariant($"arc-reasoning-tree-beam-{val}");
            beamBar.Children.Add(btn);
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
                        ArcSpecialParts.Glyph(ArcIcons.Brain, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(ModelName) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] text-secondary" },
                    ],
                },
                beamBar,
            ],
        };

        var surface = new DrawingSurface(ctx =>
        {
            int rd = Math.Clamp((int)Math.Floor(_storyTime) + 1, 1, 4);
            bool sw = _storyTime >= 3.5;
            DrawTree(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, nodes, rd, sw, _storyTime);
        })
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 204f,
            Style = "width: 100%; height: 204px;",
            Class = "block",
        };

        // Top candidates quick-inspect strip (depth 3 leaves that survived)
        var inspectStrip = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        ReasoningThought? inspected = null;
        string? inspectedId = _inspectedId.Value;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.Depth != 3 || !n.Kept) continue;
            var th = n.Thought;
            bool isSel = string.Equals(inspectedId, th.Id, StringComparison.Ordinal);
            if (isSel) inspected = th;
            var chip = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-xs cursor-pointer transition-colors",
                    n.OnWinningPath && showWinner
                        ? "border-success/45 bg-success-subtle text-success font-semibold"
                        : isSel
                            ? "border-accent bg-accent-subtle text-accent font-medium"
                            : "border-border-subtle bg-surface-muted/50 text-secondary hover:text-foreground"),
                OnClick = _ => { _inspectedId.Value = th.Id; },
                Children =
                [
                    new UIText(th.Label),
                    new Span(th.Score.ToString("0.00", CultureInfo.InvariantCulture)) { Class = "tabular-nums font-mono text-[11px] opacity-80" },
                ],
            };
            chip.Attributes["type"] = "button";
            inspectStrip.Children.Add(chip);
        }

        string caption = inspected is not null
            ? FormattableString.Invariant($"{inspected.Label} ({inspected.Score:0.00}): {inspected.Detail}")
            : (showWinner && winner is not null)
                ? FormattableString.Invariant($"Best plan ({winner.Score:0.00}): {winner.Label} — {winner.Detail}")
                : QuestionDetail;

        var playBtn = MakeBtn(isPlaying ? ArcIcons.Pause : ArcIcons.Play, isPlaying ? "Pause" : "Play", "arc-reasoning-tree-play", TogglePlay);
        var stepBtn = MakeBtn(ArcIcons.ChevronRight, "Step", "arc-reasoning-tree-step", () =>
        {
            _userControlled = true;
            _playing.Value = false;
            _storyTime = Math.Floor(_storyTime + 0.01) + 1.0;
            if (_storyTime > 4.0) _storyTime = 0.0;
            SyncDepthKey();
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        });
        var restartBtn = MakeBtn(ArcIcons.RotateCcw, "Restart", "arc-reasoning-tree-restart", () => SetBeam(beam));

        var root = new Div
        {
            Children =
            [
                header,
                new UIText(Question) { Class = "text-xs font-medium text-secondary" },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/35 p-3",
                    Children = [surface],
                },
                inspectStrip,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new UIText(caption) { Class = "text-xs text-secondary flex-1 min-w-[180px]" },
                        new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn, restartBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-reasoning-tree",
            "flex flex-col gap-3.5 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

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

    private static void DrawTree(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        List<FlatNode> nodes,
        int revealedDepth,
        bool showWinner,
        double storyTime)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        Point rootPos = new(24f, h * 0.5f);

        // Layout columns for depths 1..3
        for (int depth = 1; depth <= 3; depth++)
        {
            float colX = 24f + (w - 56f) * (depth / 3f);
            int count = 0;
            for (int i = 0; i < nodes.Count; i++) if (nodes[i].Depth == depth) count++;
            int seen = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Depth != depth) continue;
                float ny = 18f + (h - 36f) * ((seen + 0.5f) / Math.Max(1, count));
                nodes[i].Pos = new Point(colX, ny);
                seen++;
            }
        }

        // Draw edges
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.Depth > revealedDepth) continue;
            Point parent = n.ParentIdx < 0 ? rootPos : nodes[n.ParentIdx].Pos;
            bool winEdge = showWinner && n.OnWinningPath;
            Color edgeCol = winEdge
                ? tokens.Success
                : n.Kept
                    ? tokens.Accent
                    : ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.45f);

            var pb = new PathBuilder();
            pb.MoveTo(parent);
            float midX = (parent.X + n.Pos.X) * 0.5f;
            pb.CubicTo(new Point(midX, parent.Y), new Point(midX, n.Pos.Y), n.Pos);

            Stroke stroke = n.Kept || winEdge
                ? new Stroke(winEdge ? 2.8f : 1.8f, StrokeCap.Round)
                : new Stroke(1.2f, StrokeCap.Round, StrokeJoin.Round, 4f, PrunedDash);
            dc.StrokePath(pb.ToPath(), edgeCol, stroke);

            // Animated sheen bead along winning path
            if (winEdge)
            {
                float t = (float)((storyTime * 0.8 + n.Depth * 0.25) % 1.0);
                float u = 1f - t;
                float bx = u * u * u * parent.X + 3 * u * u * t * midX + 3 * u * t * t * midX + t * t * t * n.Pos.X;
                float by = u * u * u * parent.Y + 3 * u * u * t * parent.Y + 3 * u * t * t * n.Pos.Y + t * t * t * n.Pos.Y;
                ArcSpecialParts.DrawCircle(dc, bx, by, 3.6f, tokens.Success);
            }
        }

        // Draw root question node
        ArcSpecialParts.DrawCircle(dc, rootPos.X, rootPos.Y, 13f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.16f));
        ArcSpecialParts.DrawCircle(dc, rootPos.X, rootPos.Y, 8f, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, rootPos.X, rootPos.Y, 8f, tokens.Accent, new Stroke(2.2f));

        // Draw thought nodes with score progress bars
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.Depth > revealedDepth) continue;
            bool win = showWinner && n.OnWinningPath;
            Color c = win ? tokens.Success : n.Kept ? tokens.Accent : tokens.TextMuted;
            float r = win ? 8f : n.Kept ? 6.5f : 4.5f;

            if (win) ArcSpecialParts.DrawCircle(dc, n.Pos.X, n.Pos.Y, 13f, ArcSpecialParts.WithAlpha(tokens.Success, 0.22f));
            ArcSpecialParts.DrawCircle(dc, n.Pos.X, n.Pos.Y, r, tokens.SurfaceRaised);
            ArcSpecialParts.StrokeCircle(dc, n.Pos.X, n.Pos.Y, r, c, new Stroke(win ? 2.4f : 1.6f));

            // Mini score bar beside node
            float barW = 24f;
            float bx = n.Pos.X + r + 5f;
            float by = n.Pos.Y - 2.5f;
            if (bx + barW <= w - 4f)
            {
                dc.FillRoundRect(new RoundRect(new Rect(bx, by, barW, 5f), 2.5f), tokens.ControlTrack);
                dc.FillRoundRect(new RoundRect(new Rect(bx, by, barW * (float)Math.Clamp(n.Thought.Score, 0.05, 1.0), 5f), 2.5f), c);
            }
        }
    }
}
