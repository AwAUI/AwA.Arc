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
    private sealed record SearchOverview(string Lead, string Tail, (int Num, string Title, string Path)[] Sources, string[] FollowUps);

    private static readonly string[] s_suggestions =
    [
        "How do webhook retries handle 503 responses?",
        "What is the enterprise SLA credit threshold?",
        "How do I register AOT JSON envelopes?",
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
    private readonly State<string?> _selectedResultPath = new((string?)null);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string query = _query.Value;
        int? focusedCite = _focusedCite.Value;
        string? selectedPath = _selectedResultPath.Value;

        var matchedResults = s_results
            .Where(r => string.IsNullOrWhiteSpace(query)
                || query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Any(word => word.Length >= 3 && (r.Title.Contains(word, StringComparison.OrdinalIgnoreCase) || r.Snippet.Contains(word, StringComparison.OrdinalIgnoreCase))))
            .ToArray();
        if (matchedResults.Length == 0) matchedResults = s_results;

        var overview = ResolveOverview(query, matchedResults);
        var sources = overview.Sources;
        if (focusedCite is { } fc && (fc < 1 || fc > sources.Length))
        {
            focusedCite = 1;
        }

        var suggestionPills = new NodeList();
        foreach (var s in s_suggestions)
        {
            string q = s;
            suggestionPills.Add(BlockParts.PillButton(q, string.Equals(query, q, StringComparison.OrdinalIgnoreCase), () =>
            {
                _query.Value = q;
                _focusedCite.Value = 1;
                _announcement.Value = $"Searched: {q}";
            }));
        }

        var sourceCards = new NodeList();
        foreach (var (num, title, path) in sources)
        {
            int citeNum = num;
            bool active = focusedCite == citeNum;
            var card = new UIButton
            {
                Key = $"src-{citeNum}-{path}",
                Class = BlockParts.Cn(
                    "arc-ai-card flex items-center gap-2 rounded-control border px-3 py-2 text-left cursor-pointer",
                    active ? "border-accent bg-accent-subtle/35" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ => _focusedCite.Value = active ? null : citeNum,
                Children =
                [
                    new Span
                    {
                        Class = BlockParts.Cn(
                            "inline-flex size-5 items-center justify-center rounded-pill text-[10px] font-semibold shrink-0",
                            active ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                        Children = [new UIText(citeNum.ToString(CultureInfo.InvariantCulture))],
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

        string? highlightTerm = query
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(w => w.Length >= 3);

        var resultRows = new NodeList();
        foreach (var res in matchedResults)
        {
            var r = res;
            bool isSelected = string.Equals(selectedPath, r.Path, StringComparison.Ordinal);
            var rowBtn = new UIButton
            {
                Key = r.Path,
                Class = BlockParts.Cn(
                    "arc-ai-card flex w-full items-start justify-between gap-3 rounded-control border px-3.5 py-2.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "border-accent bg-accent-subtle/30" : "border-border-subtle bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedResultPath.Value = r.Path;
                    _announcement.Value = $"Opened {r.Title} ({r.Path}).";
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = AiBlockParts.HighlightMatches(r.Title, highlightTerm) },
                            new Span { Class = "text-[11px] font-mono text-muted", Children = [new UIText(r.Path)] },
                            new Span { Class = "text-xs text-secondary leading-snug", Children = AiBlockParts.HighlightMatches(r.Snippet, highlightTerm) },
                        ],
                    },
                    new Badge { Key = "cat-" + r.Path, Variant = BadgeVariant.Default, Children = [new UIText(r.Category)] },
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            resultRows.Add(rowBtn);
        }

        var selectedResult = s_results.FirstOrDefault(r => string.Equals(r.Path, selectedPath, StringComparison.Ordinal));

        var followUps = new NodeList();
        foreach (var fu in overview.FollowUps)
        {
            string nextQ = fu;
            followUps.Add(BlockParts.PillButton(nextQ, false, () =>
            {
                _query.Value = nextQ;
                _focusedCite.Value = 1;
                _announcement.Value = $"Asked follow-up: {nextQ}";
            }, icon: ArcIcons.CornerDownRight));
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
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText($"Grounded in {sources.Length.ToString(CultureInfo.InvariantCulture)} docs")] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "text-sm text-foreground leading-relaxed",
                                    Children =
                                    [
                                        new UIText(overview.Lead + " "),
                                        AiBlockParts.CitationPill(1, focusedCite == 1, () => _focusedCite.Value = 1),
                                        new UIText(" " + overview.Tail + " "),
                                        .. (sources.Length >= 2
                                            ? new Node[] { AiBlockParts.CitationPill(2, focusedCite == 2, () => _focusedCite.Value = 2) }
                                            : Array.Empty<Node>()),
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
                                .. (selectedResult is not null
                                    ? new Node[]
                                    {
                                        new Div
                                        {
                                            Class = "flex items-center justify-between gap-2 rounded-control border border-accent/35 bg-accent-subtle/20 px-3 py-2 text-xs text-foreground",
                                            Children =
                                            [
                                                new UIText($"Viewing: {selectedResult.Title} ({selectedResult.Path})"),
                                                new Span { Class = "text-[11px] text-secondary", Children = [new UIText(selectedResult.Category)] },
                                            ],
                                        },
                                    }
                                    : Array.Empty<Node>()),
                                new Div { Class = "flex flex-col gap-2", Children = resultRows },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static SearchOverview ResolveOverview(string query, ClassicResult[] matchedResults)
    {
        if (query.Contains("signature", StringComparison.OrdinalIgnoreCase)
            || query.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || query.Contains("security", StringComparison.OrdinalIgnoreCase))
        {
            return new SearchOverview(
                "Compute an HMAC-SHA256 digest of the raw request body with your signing secret and compare it in constant time against the X-Arc-Signature-256 header",
                "while keeping both old and new secrets valid during the 24-hour rotation grace window",
                [
                    (1, "Webhook Signature Verification", "/docs/webhooks/security"),
                    (2, "Signing Secret Rotation", "/docs/webhooks/rotation"),
                ],
                ["How do webhook retries handle 503 responses?", "How do I replay dead-lettered hooks?"]);
        }

        if (query.Contains("replay", StringComparison.OrdinalIgnoreCase)
            || query.Contains("dead-letter", StringComparison.OrdinalIgnoreCase)
            || query.Contains("dead letter", StringComparison.OrdinalIgnoreCase))
        {
            return new SearchOverview(
                "Call POST /v1/webhooks/replay with either a single delivery ID or a UTC time window to redeliver dead-lettered events",
                "preserving original idempotency keys so downstream handlers stay safe",
                [
                    (1, "Dead-Letter Replay API", "/docs/api/webhooks-replay"),
                    (2, "Webhook Retry Runbook", "/docs/webhooks/retries"),
                ],
                ["Show signature verification code", "What is the enterprise SLA credit threshold?"]);
        }

        if (query.Contains("SLA", StringComparison.OrdinalIgnoreCase)
            || query.Contains("credit", StringComparison.OrdinalIgnoreCase)
            || query.Contains("billing", StringComparison.OrdinalIgnoreCase))
        {
            return new SearchOverview(
                "Enterprise workspaces receive automated 10% prorated SLA credits whenever API availability drops for more than 15 consecutive minutes",
                "applied directly to the next monthly invoice without opening a support ticket",
                [
                    (1, "Enterprise SLA Policy", "/docs/billing/sla"),
                    (2, "Automated Credit Ledger", "/docs/billing/credits"),
                ],
                ["How do webhook retries handle 503 responses?", "How do I register AOT JSON envelopes?"]);
        }

        if (query.Contains("AOT", StringComparison.OrdinalIgnoreCase)
            || query.Contains("JSON", StringComparison.OrdinalIgnoreCase)
            || query.Contains("envelope", StringComparison.OrdinalIgnoreCase))
        {
            return new SearchOverview(
                "Register every DTO and closed generic ApiResponse<T> envelope inside AwAUIJsonContext so Minimal API endpoints remain 100% reflection-free",
                "preventing trimming warnings and keeping cold starts deterministic under NativeAOT",
                [
                    (1, "NativeAOT JSON Contexts", "/docs/aot/json-envelopes"),
                    (2, "Minimal API Trimming Guide", "/docs/aot/minimal-api"),
                ],
                ["What is the enterprise SLA credit threshold?", "Show signature verification code"]);
        }

        if (query.Contains("503", StringComparison.OrdinalIgnoreCase)
            || query.Contains("retry", StringComparison.OrdinalIgnoreCase)
            || query.Contains("retries", StringComparison.OrdinalIgnoreCase)
            || query.Contains("webhook", StringComparison.OrdinalIgnoreCase))
        {
            return new SearchOverview(
                "When an endpoint returns HTTP 503, the delivery worker retries up to 8 times with jittered exponential backoff across 24 hours before moving the payload to the dead-letter queue",
                "and replays are idempotent per delivery ID",
                [
                    (1, "Webhook Retry Runbook", "/docs/webhooks/retries"),
                    (2, "Gateway Error Handling", "/docs/api/errors"),
                ],
                ["How do I replay dead-lettered hooks?", "Show signature verification code"]);
        }

        var topSources = matchedResults
            .Take(2)
            .Select((r, idx) => (idx + 1, r.Title, "/" + r.Path))
            .ToArray();
        return new SearchOverview(
            $"Matched workspace documentation for “{query.Trim()}”: {matchedResults[0].Snippet}",
            "with related references linked below",
            topSources,
            ["How do webhook retries handle 503 responses?", "Show signature verification code"]);
    }
}
