using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Blind A/B model comparison arena with dual responses, vote-to-reveal identities, latency/speed/cost metrics, and live ELO standings.</summary>
public sealed partial class ModelArena : Component
{
    private sealed record BattleOutput(string ModelName, string Provider, int TtftMs, int TokPerSec, decimal Cost, string Answer);
    private sealed class EloRow
    {
        public string Model { get; init; } = "";
        public int Elo { get; set; }
        public int Wins { get; set; }
        public int Matches { get; set; }
    }

    private static readonly (string Prompt, BattleOutput Left, BattleOutput Right)[] s_rounds =
    [
        (
            "Explain when to choose NativeAOT over ReadyToRun for a .NET 11 microservice.",
            new(
                "Claude Sonnet 4.5",
                "Anthropic",
                480,
                92,
                0.0042m,
                "Choose NativeAOT when cold-start latency, container footprint, or scale-to-zero economics dominate (e.g., edge gateways, CLI tools, serverless workers). Stick with ReadyToRun when you depend on reflection-heavy libraries or runtime plugin loading."),
            new(
                "GPT-5.2",
                "OpenAI",
                410,
                108,
                0.0036m,
                "Pick NativeAOT for minimal memory overhead and <50ms startup on Linux containers once every serializer and DI root is source-generated. Prefer ReadyToRun if dynamic assembly loading or legacy ORMs prevent full trimming.")),
        (
            "Write a concise SQL migration strategy to drop a 15 GB unused index with zero downtime.",
            new(
                "Gemini 2.5 Pro",
                "Google",
                560,
                86,
                0.0029m,
                "1. Confirm zero scans in pg_stat_user_indexes for 30+ days.\n2. Run `DROP INDEX CONCURRENTLY idx_events_legacy_v1;` outside a transaction block.\n3. Monitor lock waits and reclaim disk space on the next vacuum cycle."),
            new(
                "Claude Opus 4.5",
                "Anthropic",
                890,
                64,
                0.0114m,
                "Verify `idx_scan = 0` across all read replicas, set `lock_timeout = '2s'`, and execute `DROP INDEX CONCURRENTLY`. Keep the DDL rollback script ready in case a quarterly batch report relies on it.")),
    ];

    private static readonly (string ModelName, string Provider, int TtftMs, int TokPerSec, decimal Cost)[] s_modelPool =
    [
        ("Claude Sonnet 4.5", "Anthropic", 470, 94, 0.0041m),
        ("GPT-5.2", "OpenAI", 405, 109, 0.0035m),
        ("Gemini 2.5 Pro", "Google", 540, 88, 0.0028m),
        ("Claude Opus 4.5", "Anthropic", 860, 66, 0.0112m),
    ];

    private readonly List<EloRow> _standings =
    [
        new() { Model = "Claude Sonnet 4.5", Elo = 1318, Wins = 42, Matches = 68 },
        new() { Model = "GPT-5.2", Elo = 1312, Wins = 40, Matches = 67 },
        new() { Model = "Claude Opus 4.5", Elo = 1304, Wins = 37, Matches = 62 },
        new() { Model = "Gemini 2.5 Pro", Elo = 1296, Wins = 35, Matches = 64 },
    ];

    private readonly State<int> _roundIndex = new(0);
    private readonly State<string> _promptInput = new(s_rounds[0].Prompt);
    private readonly State<string> _activePrompt = new(s_rounds[0].Prompt);
    private readonly State<BattleOutput?> _customLeft = new((BattleOutput?)null);
    private readonly State<BattleOutput?> _customRight = new((BattleOutput?)null);
    private readonly State<string?> _vote = new((string?)null);
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<string, string> _votedByPrompt = new(StringComparer.OrdinalIgnoreCase);
    private int _customPairCursor;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        int roundIdx = _roundIndex.Value;
        var round = s_rounds[roundIdx % s_rounds.Length];
        string activePrompt = _activePrompt.Value;
        var leftOutput = _customLeft.Value ?? round.Left;
        var rightOutput = _customRight.Value ?? round.Right;
        string? vote = _vote.Value;
        if (string.IsNullOrEmpty(vote) && _votedByPrompt.TryGetValue(activePrompt.Trim(), out var savedVote))
        {
            vote = savedVote;
        }
        bool revealed = !string.IsNullOrEmpty(vote);

        void CastVote(string choice)
        {
            string key = activePrompt.Trim();
            if (revealed || _votedByPrompt.ContainsKey(key)) return;
            _votedByPrompt[key] = choice;
            _vote.Value = choice;
            var leftRow = _standings.FirstOrDefault(r => r.Model == leftOutput.ModelName);
            var rightRow = _standings.FirstOrDefault(r => r.Model == rightOutput.ModelName);
            if (leftRow is not null) leftRow.Matches++;
            if (rightRow is not null) rightRow.Matches++;

            if (choice == "A")
            {
                if (leftRow is not null) { leftRow.Wins++; leftRow.Elo += 8; }
                if (rightRow is not null) rightRow.Elo -= 6;
            }
            else if (choice == "B")
            {
                if (rightRow is not null) { rightRow.Wins++; rightRow.Elo += 8; }
                if (leftRow is not null) leftRow.Elo -= 6;
            }
            _announcement.Value = $"Voted {choice}. Revealed Model A ({leftOutput.ModelName}) vs Model B ({rightOutput.ModelName}).";
            _revision.Value = _revision.Peek() + 1;
        }

        void RunCustomBattle()
        {
            string candidate = _promptInput.Peek().Trim();
            if (string.IsNullOrEmpty(candidate))
            {
                _announcement.Value = "Enter a prompt to run a battle.";
                return;
            }

            if (string.Equals(candidate, _activePrompt.Peek().Trim(), StringComparison.OrdinalIgnoreCase))
            {
                // Same prompt must not reset an existing vote and allow ELO farming
                _announcement.Value = "Enter a different prompt or click Next battle for a new round.";
                return;
            }

            int pairIdx = _customPairCursor++;
            var mA = s_modelPool[pairIdx % s_modelPool.Length];
            var mB = s_modelPool[(pairIdx + 1) % s_modelPool.Length];

            _customLeft.Value = new BattleOutput(
                mA.ModelName,
                mA.Provider,
                mA.TtftMs,
                mA.TokPerSec,
                mA.Cost,
                $"Approach for “{candidate}”: start with an explicit contract, isolate side effects behind an idempotency key, and instrument latency + failure budgets before scaling out.");
            _customRight.Value = new BattleOutput(
                mB.ModelName,
                mB.Provider,
                mB.TtftMs,
                mB.TokPerSec,
                mB.Cost,
                $"Recommendation for “{candidate}”: keep the hot path stateless, persist state transitions atomically, and add bounded exponential retries with dead-letter visibility.");
            _activePrompt.Value = candidate;
            _vote.Value = _votedByPrompt.TryGetValue(candidate, out var prev) ? prev : null;
            _announcement.Value = "Started new blind battle for submitted prompt.";
        }

        Div RenderCompetitor(string blindLabel, BattleOutput output, bool won)
        {
            return new Div
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col justify-between gap-3 rounded-panel border p-4",
                    won ? "border-success bg-success-subtle/20" : "border-border bg-surface-raised"),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(revealed ? output.ModelName : blindLabel)] },
                                    new Badge
                                    {
                                        Variant = won ? BadgeVariant.Success : BadgeVariant.Default,
                                        ShowDot = revealed,
                                        Children = [new UIText(revealed ? output.Provider : "Anonymous")],
                                    },
                                ],
                            },
                            new Div { Class = "text-xs text-foreground leading-relaxed whitespace-pre-wrap", Children = [new UIText(output.Answer)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-2.5 text-[11px] text-muted tabular-nums",
                        Children =
                        [
                            new Span { Children = [new UIText($"TTFT {output.TtftMs} ms")] },
                            new Span { Children = [new UIText($"{output.TokPerSec} tok/s")] },
                            new Span { Children = [new UIText("$" + output.Cost.ToString("0.0000", CultureInfo.InvariantCulture))] },
                        ],
                    },
                ],
            };
        }

        var standingRows = new NodeList();
        var sorted = _standings.OrderByDescending(s => s.Elo).ToArray();
        for (int i = 0; i < sorted.Length; i++)
        {
            var row = sorted[i];
            int winRate = row.Matches > 0 ? (int)Math.Round(row.Wins * 100.0 / row.Matches) : 0;
            standingRows.Add(new Div
            {
                Key = row.Model,
                Class = "flex items-center justify-between gap-3 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5",
                        Children =
                        [
                            new Span { Class = "w-5 text-center font-semibold text-muted tabular-nums", Children = [new UIText($"#{i + 1}")] },
                            new Span { Class = "font-medium text-foreground", Children = [new UIText(row.Model)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-3 tabular-nums",
                        Children =
                        [
                            new Span { Class = "text-muted", Children = [new UIText($"{winRate}% win")] },
                            new Badge { Key = "elo-" + row.Model, Variant = i == 0 ? BadgeVariant.Secondary : BadgeVariant.Default, Children = [new UIText($"ELO {row.Elo}")] },
                        ],
                    },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-model-arena",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Model arena",
                    "Blind A/B comparison — vote on response quality to reveal model identities and update ELO.",
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            int next = (roundIdx + 1) % s_rounds.Length;
                            _roundIndex.Value = next;
                            _customLeft.Value = null;
                            _customRight.Value = null;
                            string nextPrompt = s_rounds[next].Prompt;
                            _promptInput.Value = nextPrompt;
                            _activePrompt.Value = nextPrompt;
                            _vote.Value = _votedByPrompt.TryGetValue(nextPrompt.Trim(), out var prev) ? prev : null;
                            _announcement.Value = "Loaded next blind battle round.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5 mr-1"), new UIText("Next battle")],
                    },
                    ArcIcons.Trophy),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Input
                                {
                                    Value = _promptInput.Value,
                                    ValueChanged = v => _promptInput.Value = v,
                                    Placeholder = "Enter a prompt to test two anonymous models...",
                                    Size = ControlSize.Small,
                                    Class = "flex-1",
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => RunCustomBattle(),
                                    Children = [new UIText("Run battle")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "grid grid-cols-1 md:grid-cols-2 gap-3",
                            Children =
                            [
                                RenderCompetitor("Model A", leftOutput, vote == "A"),
                                RenderCompetitor("Model B", rightOutput, vote == "B"),
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center gap-2 flex-wrap",
                            Children =
                            [
                                new ArcButton { Variant = vote == "A" ? ButtonVariant.Primary : ButtonVariant.Secondary, Size = ControlSize.Small, Disabled = revealed, OnClick = _ => CastVote("A"), Children = [new UIText("A is better")] },
                                new ArcButton { Variant = vote == "B" ? ButtonVariant.Primary : ButtonVariant.Secondary, Size = ControlSize.Small, Disabled = revealed, OnClick = _ => CastVote("B"), Children = [new UIText("B is better")] },
                                new ArcButton { Variant = vote == "Tie" ? ButtonVariant.Primary : ButtonVariant.Ghost, Size = ControlSize.Small, Disabled = revealed, OnClick = _ => CastVote("Tie"), Children = [new UIText("Tie")] },
                                new ArcButton { Variant = vote == "Both bad" ? ButtonVariant.Danger : ButtonVariant.Ghost, Size = ControlSize.Small, Disabled = revealed, OnClick = _ => CastVote("Both bad"), Children = [new UIText("Both bad")] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2 border-t border-border-subtle pt-4",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Arena ELO standings", "Updated live after every vote"),
                                new Div { Class = "flex flex-col gap-1.5", Children = standingRows },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
