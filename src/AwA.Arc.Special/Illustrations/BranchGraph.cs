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

/// <summary>Git pull request integration strategy previewed by <see cref="BranchGraph"/>.</summary>
public enum BranchGraphStrategy
{
    Before,
    Merge,
    Rebase,
    Squash,
}

/// <summary>Visual role of a commit node inside <see cref="BranchGraph"/>.</summary>
public enum BranchGraphCommitKind
{
    Commit,
    Branch,
    Merge,
}

/// <summary>Single commit entry in a <see cref="BranchGraph"/> history.</summary>
public sealed record BranchGraphCommit(
    string Id,
    string Branch,
    string Message,
    string Author,
    string Hash,
    string Date,
    BranchGraphCommitKind Kind = BranchGraphCommitKind.Commit,
    string? Tag = null,
    int Additions = 24,
    int Deletions = 8);

/// <summary>
/// Interactive git commit graph that previews how a pull request lands under Before, Merge, Rebase, and Squash
/// strategies with animated branch lanes, Bezier curves, and commit diff inspection.
/// </summary>
public sealed partial class BranchGraph : Component
{
    private static readonly IReadOnlyList<BranchGraphCommit> DefaultCommits =
    [
        new("c1", "main", "Initialize stream cache middleware", "Lena Hart", "a4f1c2e", "3 days ago", BranchGraphCommitKind.Commit, "v1.4.0", 92, 14),
        new("c2", "feat/stream-cache", "Add prefix hash lookup table", "Owen Price", "b82d90a", "2 days ago", BranchGraphCommitKind.Branch, null, 68, 9),
        new("c3", "main", "Harden timeout retry backoff", "Priya Nair", "c19e4b1", "Yesterday", BranchGraphCommitKind.Commit, null, 31, 18),
        new("c4", "feat/stream-cache", "Evict stale buckets on TTL expiry", "Owen Price", "d57a03f", "6 hours ago", BranchGraphCommitKind.Commit, null, 54, 12),
        new("c5", "feat/stream-cache", "Add cache hit ratio telemetry", "Owen Price", "e93c61b", "2 hours ago", BranchGraphCommitKind.Commit, null, 41, 4),
    ];

    private static readonly BranchGraphStrategy[] Strategies =
    [
        BranchGraphStrategy.Before,
        BranchGraphStrategy.Merge,
        BranchGraphStrategy.Rebase,
        BranchGraphStrategy.Squash,
    ];

    private static readonly float[] DashPattern = [4f, 3f];

    private readonly Ref<Element> _graphRef = new();
    private readonly State<BranchGraphStrategy> _strategy = new(BranchGraphStrategy.Before);
    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _morphProgress = 1.0;
    private double _morphVel;
    private double _cycleElapsed;
    private bool _userInteracted;

    public string Title { get; set; } = "Branch graph";
    public string PullRequestTitle { get; set; } = "Stream cache prefix lookup";
    public int PullRequestNumber { get; set; } = 142;
    public string SourceBranch { get; set; } = "feat/stream-cache";
    public string TargetBranch { get; set; } = "main";
    public IReadOnlyList<BranchGraphCommit>? Commits { get; set; }
    public BranchGraphStrategy? Strategy { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<BranchGraphStrategy>? OnStrategyChanged { get; set; }
    public Action<BranchGraphCommit>? OnSelectCommit { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (Strategy.HasValue) _strategy.Value = Strategy.Value;
        bool shouldPlay = AutoPlay && !Strategy.HasValue && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        _playing.Value = shouldPlay;
        if (shouldPlay) ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<BranchGraphCommit> GetBaseCommits()
        => Commits is { Count: > 0 } custom ? custom : DefaultCommits;

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        bool animating = ArcSpecialParts.StepSpring(ref _morphProgress, ref _morphVel, 1.0, 0.033, ArcMotionPresets.Smooth);
        bool cycling = _playing.Peek() && !Strategy.HasValue;
        if (cycling)
        {
            _cycleElapsed += 0.033;
            if (_cycleElapsed >= 2.8)
            {
                _cycleElapsed = 0.0;
                int nextIdx = ((int)_strategy.Peek() + 1) % Strategies.Length;
                ApplyStrategy(Strategies[nextIdx], fromUser: false);
                animating = true;
            }
        }

        (_graphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (animating || cycling) ScheduleTick();
    }

    private void ApplyStrategy(BranchGraphStrategy next, bool fromUser)
    {
        if (fromUser)
        {
            _userInteracted = true;
            _playing.Value = false;
        }
        _strategy.Value = next;
        _morphProgress = 0.0;
        _morphVel = 0.0;
        _cycleElapsed = 0.0;
        OnStrategyChanged?.Invoke(next);
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
        else
        {
            _morphProgress = 1.0;
        }
        (_graphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void TogglePlay()
    {
        _userInteracted = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        _cycleElapsed = 0.0;
        if (next) ScheduleTick();
    }

    private List<(BranchGraphCommit Commit, int Lane, bool IsSynthetic)> BuildViewRows(BranchGraphStrategy strat)
    {
        var src = GetBaseCommits();
        var mainList = new List<BranchGraphCommit>();
        var prList = new List<BranchGraphCommit>();
        for (int i = 0; i < src.Count; i++)
        {
            if (string.Equals(src[i].Branch, TargetBranch, StringComparison.Ordinal))
                mainList.Add(src[i]);
            else
                prList.Add(src[i]);
        }

        var rows = new List<(BranchGraphCommit Commit, int Lane, bool IsSynthetic)>(src.Count + 1);
        if (strat == BranchGraphStrategy.Before)
        {
            for (int i = src.Count - 1; i >= 0; i--)
            {
                int lane = string.Equals(src[i].Branch, TargetBranch, StringComparison.Ordinal) ? 0 : 1;
                rows.Add((src[i], lane, false));
            }
        }
        else if (strat == BranchGraphStrategy.Merge)
        {
            int add = 0;
            int del = 0;
            for (int i = 0; i < prList.Count; i++) { add += prList[i].Additions; del += prList[i].Deletions; }
            rows.Add((new BranchGraphCommit(
                "merge", TargetBranch,
                FormattableString.Invariant($"Merge pull request #{PullRequestNumber} from {SourceBranch}"),
                "Merge bot", "f80d2c4", "Just now", BranchGraphCommitKind.Merge, null, add, del), 0, true));
            for (int i = src.Count - 1; i >= 0; i--)
            {
                int lane = string.Equals(src[i].Branch, TargetBranch, StringComparison.Ordinal) ? 0 : 1;
                rows.Add((src[i], lane, false));
            }
        }
        else if (strat == BranchGraphStrategy.Rebase)
        {
            for (int i = prList.Count - 1; i >= 0; i--)
            {
                var c = prList[i];
                rows.Add((c with { Branch = TargetBranch, Hash = "r" + c.Hash[1..] }, 0, true));
            }
            for (int i = mainList.Count - 1; i >= 0; i--)
            {
                rows.Add((mainList[i], 0, false));
            }
        }
        else
        {
            int add = 0;
            int del = 0;
            for (int i = 0; i < prList.Count; i++) { add += prList[i].Additions; del += prList[i].Deletions; }
            rows.Add((new BranchGraphCommit(
                "squash", TargetBranch,
                FormattableString.Invariant($"{PullRequestTitle} (#{PullRequestNumber})"),
                prList.Count > 0 ? prList[^1].Author : "Author",
                "s49e11a", "Just now", BranchGraphCommitKind.Commit, "squashed", add, del), 0, true));
            for (int i = mainList.Count - 1; i >= 0; i--)
            {
                rows.Add((mainList[i], 0, false));
            }
        }
        return rows;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var strat = Strategy ?? _strategy.Value;
        bool isPlaying = _userInteracted ? _playing.Value : (AutoPlay && !Strategy.HasValue && _playing.Value);
        var rows = BuildViewRows(strat);
        string? selectedId = _selectedId.Value;

        var stratBar = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int i = 0; i < Strategies.Length; i++)
        {
            var s = Strategies[i];
            bool active = s == strat;
            string label = s.ToString();
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2.5 py-1 text-xs font-medium border-0 cursor-pointer transition-colors",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => ApplyStrategy(s, fromUser: true),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = s switch
            {
                BranchGraphStrategy.Before => "arc-branch-graph-strategy-before",
                BranchGraphStrategy.Merge => "arc-branch-graph-strategy-merge",
                BranchGraphStrategy.Rebase => "arc-branch-graph-strategy-rebase",
                _ => "arc-branch-graph-strategy-squash",
            };
            stratBar.Children.Add(btn);
        }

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
                        ArcSpecialParts.Glyph(ArcIcons.GitBranch, "size-4 text-accent shrink-0"),
                        new UIText(FormattableString.Invariant($"#{PullRequestNumber} {PullRequestTitle}"))
                        {
                            Class = "text-sm font-semibold text-foreground truncate",
                        },
                        new Span(FormattableString.Invariant($"{SourceBranch} → {TargetBranch}"))
                        {
                            Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-mono text-secondary shrink-0",
                        },
                    ],
                },
                stratBar,
            ],
        };

        const float rowH = 44f;
        float canvasH = MathF.Max(140f, rows.Count * rowH);
        var graphSurface = new DrawingSurface(ctx => DrawLanes(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, rows, strat, (float)Math.Clamp(_morphProgress, 0.0, 1.0), _selectedId.Peek()))
        {
            Ref = _graphRef,
            Width = 76f,
            Height = canvasH,
            Style = FormattableString.Invariant($"width: 76px; height: {canvasH:0}px;"),
            Class = "block shrink-0",
        };

        var rowList = new Div { Class = "flex flex-1 min-w-0 flex-col" };
        BranchGraphCommit? selectedCommit = null;
        for (int i = 0; i < rows.Count; i++)
        {
            var (commit, lane, isSynth) = rows[i];
            bool selected = string.Equals(selectedId, commit.Id, StringComparison.Ordinal);
            if (selected) selectedCommit = commit;
            Color laneCol = lane == 0 ? tokens.Series1 : tokens.Series2;
            var captured = commit;
            var rowBtn = new UIButton
            {
                Style = FormattableString.Invariant($"height: {rowH:0}px;"),
                Class = ArcSpecialParts.Cn(
                    "flex w-full items-center justify-between gap-3 rounded-control px-2.5 text-left border transition-colors cursor-pointer",
                    selected
                        ? "border-accent/50 bg-accent-subtle/60"
                        : isSynth
                            ? "border-border-subtle bg-surface-raised hover:bg-surface-muted/70"
                            : "border-transparent bg-transparent hover:bg-surface-muted/60"),
                OnClick = _ =>
                {
                    _selectedId.Value = string.Equals(_selectedId.Peek(), captured.Id, StringComparison.Ordinal) ? null : captured.Id;
                    OnSelectCommit?.Invoke(captured);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0 flex-1",
                        Children =
                        [
                            new UIText(commit.Message) { Class = "text-xs font-medium text-foreground truncate" },
                            new Span(commit.Branch)
                            {
                                Class = "rounded-pill px-1.5 py-0.5 text-[10px] font-medium shrink-0",
                                Style = FormattableString.Invariant($"background-color: {ArcSpecialParts.CssColor(laneCol, 0.14f)}; color: {ArcSpecialParts.CssColor(laneCol)};"),
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0 text-[11px] tabular-nums",
                        Children =
                        [
                            new Span(FormattableString.Invariant($"+{commit.Additions}")) { Class = "text-success font-mono" },
                            new Span(FormattableString.Invariant($"-{commit.Deletions}")) { Class = "text-danger font-mono" },
                            new Span(commit.Hash) { Class = "rounded bg-surface-muted px-1.5 py-0.5 font-mono text-secondary" },
                        ],
                    },
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-branch-graph-row";
            rowList.Children.Add(rowBtn);
        }

        string stratNote = strat switch
        {
            BranchGraphStrategy.Merge => "Creates a two-parent merge commit preserving full branch history.",
            BranchGraphStrategy.Rebase => "Replays PR commits linearly onto target tip with fresh commit hashes.",
            BranchGraphStrategy.Squash => "Folds all pull request commits into one clean commit on target.",
            _ => "Diverged feature branch ready to land onto target.",
        };

        var playBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => TogglePlay(),
            Children = [ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"), new UIText(isPlaying ? "Pause" : "Cycle")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-branch-graph-play";

        var stepBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => ApplyStrategy(Strategies[((int)strat + 1) % Strategies.Length], fromUser: true),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5"), new UIText("Next")],
        };
        stepBtn.Attributes["type"] = "button";
        stepBtn.Attributes["data-slot"] = "arc-branch-graph-step";

        var footerText = selectedCommit is not null
            ? FormattableString.Invariant($"{selectedCommit.Author} · {selectedCommit.Date} · {selectedCommit.Hash} (+{selectedCommit.Additions} -{selectedCommit.Deletions})")
            : stratNote;

        var root = new Div
        {
            Children =
            [
                header,
                new Div
                {
                    Class = "flex items-start gap-2 rounded-panel border border-border-subtle bg-surface-muted/35 p-2.5",
                    Children = [graphSurface, rowList],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new UIText(footerText) { Class = "text-xs text-secondary flex-1 min-w-[180px]" },
                        new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-branch-graph",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static void DrawLanes(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        List<(BranchGraphCommit Commit, int Lane, bool IsSynthetic)> rows,
        BranchGraphStrategy strat,
        float morph,
        string? selectedId)
    {
        if (rows.Count == 0) return;
        float rowH = bounds.Height / rows.Count;
        float lane0X = 24f;
        float lane1X = 54f;
        Color mainCol = tokens.Series1;
        Color featCol = tokens.Series2;

        // Draw vertical trunk for main lane
        int firstMain = -1;
        int lastMain = -1;
        int firstFeat = -1;
        int lastFeat = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Lane == 0)
            {
                if (firstMain < 0) firstMain = i;
                lastMain = i;
            }
            else
            {
                if (firstFeat < 0) firstFeat = i;
                lastFeat = i;
            }
        }

        if (firstMain >= 0 && lastMain > firstMain)
        {
            float y0 = firstMain * rowH + rowH * 0.5f;
            float y1 = lastMain * rowH + rowH * 0.5f;
            dc.DrawLine(new Point(lane0X, y0), new Point(lane0X, y1), mainCol, new Stroke(2.5f, StrokeCap.Round));
        }

        if (firstFeat >= 0)
        {
            float y0 = firstFeat * rowH + rowH * 0.5f;
            float y1 = lastFeat * rowH + rowH * 0.5f;
            if (lastFeat > firstFeat)
            {
                dc.DrawLine(new Point(lane1X, y0), new Point(lane1X, y1), featCol, new Stroke(2.5f, StrokeCap.Round));
            }
            // Branch-out curve from oldest main commit
            if (lastMain > lastFeat)
            {
                float py = lastMain * rowH + rowH * 0.5f;
                var pb = new PathBuilder();
                pb.MoveTo(lane0X, py);
                pb.CubicTo(new Point(lane0X, (py + y1) * 0.5f), new Point(lane1X, (py + y1) * 0.5f), new Point(lane1X, y1));
                dc.StrokePath(pb.ToPath(), featCol, new Stroke(2.2f, StrokeCap.Round));
            }
            // Merge-in curve into top merge commit
            if (strat == BranchGraphStrategy.Merge && firstMain == 0)
            {
                float my = rowH * 0.5f;
                var pb = new PathBuilder();
                pb.MoveTo(lane1X, y0);
                pb.CubicTo(new Point(lane1X, (my + y0) * 0.5f), new Point(lane0X, (my + y0) * 0.5f), new Point(lane0X, my));
                dc.StrokePath(pb.ToPath(), ArcSpecialParts.WithAlpha(featCol, 0.35f + 0.65f * morph), new Stroke(2.2f, StrokeCap.Round));
            }
        }

        // Dashed ghost replay arc for Rebase/Squash
        if (strat is BranchGraphStrategy.Rebase or BranchGraphStrategy.Squash)
        {
            float yTop = rowH * 0.5f;
            float yBot = (rows.Count - 1) * rowH + rowH * 0.5f;
            var ghost = new PathBuilder();
            ghost.MoveTo(lane1X, yBot - rowH * 0.5f);
            ghost.CubicTo(new Point(lane1X + 8f, (yTop + yBot) * 0.5f), new Point(lane1X, yTop + 6f), new Point(lane0X + 8f, yTop));
            dc.StrokePath(ghost.ToPath(), ArcSpecialParts.WithAlpha(featCol, 0.45f), new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round, 4f, DashPattern));
        }

        // Draw commit nodes
        for (int i = 0; i < rows.Count; i++)
        {
            var (commit, lane, isSynth) = rows[i];
            float x = lane == 0 ? lane0X : lane1X;
            if (isSynth && strat != BranchGraphStrategy.Merge)
            {
                x = lane1X + (lane0X - lane1X) * morph;
            }
            float y = i * rowH + rowH * 0.5f;
            Color col = lane == 0 ? mainCol : featCol;
            bool selected = string.Equals(selectedId, commit.Id, StringComparison.Ordinal);

            if (selected || isSynth)
            {
                ArcSpecialParts.DrawCircle(dc, x, y, 11f, ArcSpecialParts.WithAlpha(col, 0.2f));
            }
            if (commit.Kind == BranchGraphCommitKind.Merge)
            {
                ArcSpecialParts.DrawCircle(dc, x, y, 7.5f, tokens.Surface);
                ArcSpecialParts.StrokeCircle(dc, x, y, 7.5f, col, new Stroke(2.6f));
                ArcSpecialParts.DrawCircle(dc, x, y, 2.8f, col);
            }
            else
            {
                ArcSpecialParts.DrawCircle(dc, x, y, 6.2f, tokens.Surface);
                ArcSpecialParts.DrawCircle(dc, x, y, 4.6f, col);
            }
        }
    }
}
