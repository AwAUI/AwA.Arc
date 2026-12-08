using System;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>AI-augmented search field displaying a synthesized cited answer and source cards above classic workspace search results.</summary>
public sealed partial class AiSearchBar : Component
{
    private sealed record ClassicResult(string Title, string Path, string Snippet, string Category);

    private static readonly string[] s_suggestions =
    [
        "How do webhook retries handle 503 responses?",
        "What is the enterprise SLA credit threshold?",
        "How do I register AOT JSON envelopes?",
    ];

    private static readonly (int Num, string Title, string Path)[] s_sources =
    [
        (1, "Webhook Retry Runbook", "/docs/webhooks/retries"),
        (2, "Gateway Error Handling", "/docs/api/errors"),
    ];

    private static readonly ClassicResult[] s_results =
    [
        new("Webhook delivery & exponential backoff", "docs/webhooks/retries.md", "Failed 5xx deliveries retry 8 times over 24 hours with jittered exponential backoff.", "Docs"),
        new("Verifying X-Arc-Signature-256 headers", "docs/webhooks/security.md", "Rotate signing secrets safely with a 24-hour dual-signature overlap window.", "Security"),
        new("Dead-letter replay API endpoint", "docs/api/webhooks-replay.md", "Replay failed events individually or by time range via POST /v1/webhooks/replay.", "API"),
        new("Enterprise SLA & prorated credits", "docs/billing/sla.md", "Outages exceeding 15 minutes qualify for automated 10% prorated monthly credits.", "Billing"),
    ];

    private readonly State<string> _query = new("How do webhook retries handle 503 responses?");
    private readonly State<int?> _focusedCite = new(1);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string query = _query.Value;
        int? focusedCite = _focusedCite.Value;

        var suggestionPills = new NodeList();
        foreach (var s in s_suggestions)
        {
            string q = s;
            suggestionPills.Add(BlockParts.PillButton(q, string.Equals(query, q, StringComparison.OrdinalIgnoreCase), () =>
            {
                _query.Value = q;
                _announcement.Value = $"Searched: {q}";
            }));
        }

        string answerLead = query.Contains("SLA", StringComparison.OrdinalIgnoreCase)
            ? "Enterprise workspaces receive automated 10% prorated SLA credits whenever API availability drops for more than 15 consecutive minutes"
            : query.Contains("AOT", StringComparison.OrdinalIgnoreCase)
                ? "Register every DTO and closed generic ApiResponse<T> envelope inside AwAUIJsonContext so Minimal API endpoints remain 100% reflection-free"
                : "When an endpoint returns HTTP 503, the delivery worker retries up to 8 times with jittered exponential backoff across 24 hours before moving the payload to the dead-letter queue";

        var sourceCards = new NodeList();
        foreach (var (num, title, path) in s_sources)
        {
            bool active = focusedCite == num;
            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex items-center gap-2 rounded-control border px-3 py-2 text-left cursor-pointer",
                    active ? "border-accent bg-accent-subtle/35" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ => _focusedCite.Value = active ? null : num,
                Children =
                [
                    new Span
                    {
                        Class = BlockParts.Cn(
                            "inline-flex size-5 items-center justify-center rounded-pill text-[10px] font-semibold shrink-0",
                            active ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                        Children = [new UIText(num.ToString(CultureInfo.InvariantCulture))],
                    },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(title)] },
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(path)] },
                        ],
                    },
                ],
            };
            card.Attributes["type"] = "button";
            sourceCards.Add(card);
        }

        var matchedResults = s_results
            .Where(r => string.IsNullOrWhiteSpace(query)
                || query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Any(word => word.Length >= 3 && (r.Title.Contains(word, StringComparison.OrdinalIgnoreCase) || r.Snippet.Contains(word, StringComparison.OrdinalIgnoreCase))))
            .ToArray();
        if (matchedResults.Length == 0) matchedResults = s_results;

        var resultRows = new NodeList();
        foreach (var res in matchedResults)
        {
            resultRows.Add(new Div
            {
                Class = "flex items-start justify-between gap-3 rounded-control border border-border-subtle bg-surface-raised px-3.5 py-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(res.Title)] },
                            new Span { Class = "text-[11px] font-mono text-muted", Children = [new UIText(res.Path)] },
                            new Span { Class = "text-xs text-secondary leading-snug", Children = [new UIText(res.Snippet)] },
                        ],
                    },
                    new Badge { Key = res.Path, Variant = BadgeVariant.Default, Children = [new UIText(res.Category)] },
                ],
            });
        }

        var followUps = new NodeList();
        foreach (var fu in new[] { "How do I replay dead-lettered hooks?", "Show signature verification code" })
        {
            string nextQ = fu;
            followUps.Add(BlockParts.PillButton(nextQ, false, () => _query.Value = nextQ, icon: ArcIcons.CornerDownRight));
        }

        return BlockParts.Shell(
            "arc-block-ai-search-bar",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI search bar", "Instant plain-language answers with citations above classic search hits.", null, ArcIcons.Search),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new SearchField
                        {
                            Value = query,
                            ValueChanged = v => _query.Value = v,
                            Placeholder = "Ask a question or search docs...",
                            ShortcutHint = "⌘K",
                        },
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = suggestionPills },
                        new Div
                        {
                            Class = "flex flex-col gap-3 rounded-panel border border-accent/35 bg-accent-subtle/20 p-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-1.5 text-xs font-semibold text-accent",
                                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5"), new UIText("AI overview")],
                                        },
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("Grounded in 2 docs")] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "text-sm text-foreground leading-relaxed",
                                    Children =
                                    [
                                        new UIText(answerLead + " "),
                                        AiBlockParts.CitationPill(1, focusedCite == 1, () => _focusedCite.Value = 1),
                                        new UIText(" and replays are idempotent per delivery ID "),
                                        AiBlockParts.CitationPill(2, focusedCite == 2, () => _focusedCite.Value = 2),
                                        new UIText("."),
                                    ],
                                },
                                new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-2", Children = sourceCards },
                                new Div { Class = "flex items-center gap-1.5 flex-wrap pt-1", Children = followUps },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Classic results", $"{matchedResults.Length} matches"),
                                new Div { Class = "flex flex-col gap-2", Children = resultRows },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
