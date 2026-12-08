using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Indexed document knowledge base with staged upload→parse→embed status, chunk counts, re-index/delete actions, and highlighted retrieval search preview.</summary>
public sealed partial class KnowledgeBase : Component
{
    private enum IndexStage { Uploading, Parsing, Embedding, Ready }

    private sealed record KnowledgeDoc(
        string Id,
        string Name,
        string SizeLabel,
        IndexStage Stage,
        int Chunks,
        string UpdatedAt,
        string Excerpt);

    private readonly List<KnowledgeDoc> _docs =
    [
        new("doc-1", "Arc-Cloud-Architecture.pdf", "2.4 MB", IndexStage.Ready, 184, "12m ago", "All workspace data is encrypted at rest with AES-256-GCM and tenant-scoped KMS keys rotated every 90 days."),
        new("doc-2", "Webhook-Retry-Runbook.md", "64 KB", IndexStage.Ready, 42, "1h ago", "Failed webhook deliveries retry 8 times with exponential backoff over 24 hours using X-Arc-Signature-256 verification."),
        new("doc-3", "Enterprise-SLA-2026.pdf", "810 KB", IndexStage.Embedding, 61, "Just now", "Enterprise tier guarantees 99.95% API uptime with automated prorated SLA credits for outages exceeding 15 minutes."),
        new("doc-4", "Billing-Proration-Spec.md", "48 KB", IndexStage.Ready, 29, "Yesterday", "Mid-cycle seat additions are prorated by the hour and rolled onto the next monthly invoice automatically."),
    ];

    private readonly State<string> _searchQuery = new("webhook");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private int _sampleCounter = 1;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string query = _searchQuery.Value;

        int totalChunks = _docs.Sum(d => d.Chunks);
        int readyCount = _docs.Count(d => d.Stage == IndexStage.Ready);

        static (string Label, BadgeVariant Variant, double Progress) StageMeta(IndexStage stage) => stage switch
        {
            IndexStage.Uploading => ("Uploading", BadgeVariant.Default, 0.28),
            IndexStage.Parsing => ("Parsing", BadgeVariant.Warning, 0.56),
            IndexStage.Embedding => ("Embedding", BadgeVariant.Secondary, 0.82),
            _ => ("Indexed", BadgeVariant.Success, 1.0),
        };

        var docRows = new NodeList();
        for (int i = 0; i < _docs.Count; i++)
        {
            int idx = i;
            var doc = _docs[i];
            var (stageLabel, badgeVar, pct) = StageMeta(doc.Stage);

            docRows.Add(new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2.5 min-w-0",
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.FileText, "size-4 text-accent shrink-0"),
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(doc.Name)] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText($"{doc.SizeLabel} · {doc.Chunks} chunks · {doc.UpdatedAt}")] },
                                        ],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2 shrink-0",
                                Children =
                                [
                                    new Badge { Variant = badgeVar, ShowDot = true, Children = [new UIText(stageLabel)] },
                                    doc.Stage != IndexStage.Ready
                                        ? new ArcButton
                                        {
                                            Variant = ButtonVariant.Secondary,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                var next = (IndexStage)Math.Min((int)IndexStage.Ready, (int)doc.Stage + 1);
                                                _docs[idx] = doc with { Stage = next, Chunks = next == IndexStage.Ready ? doc.Chunks + 18 : doc.Chunks };
                                                _announcement.Value = $"{doc.Name} moved to {next}.";
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children = [new UIText("Advance")],
                                        }
                                        : new ArcButton
                                        {
                                            Variant = ButtonVariant.Ghost,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                _docs[idx] = doc with { Stage = IndexStage.Parsing, UpdatedAt = "Re-indexing..." };
                                                _announcement.Value = $"Re-indexing {doc.Name}.";
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5 mr-1"), new UIText("Re-index")],
                                        },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnClick = _ =>
                                        {
                                            _docs.RemoveAt(idx);
                                            _announcement.Value = $"Removed {doc.Name}.";
                                            _revision.Value = _revision.Peek() + 1;
                                        },
                                        Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5 text-danger")],
                                    },
                                ],
                            },
                        ],
                    },
                    .. (doc.Stage != IndexStage.Ready
                        ? new Node[] { BlockParts.ProgressBar(pct, "bg-accent", "h-1.5") }
                        : Array.Empty<Node>()),
                ],
            });
        }

        var trimmed = query.Trim();
        var hits = _docs
            .Where(d => d.Stage == IndexStage.Ready)
            .Where(d => string.IsNullOrEmpty(trimmed)
                || d.Excerpt.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                || d.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var hitNodes = new NodeList();
        if (hits.Length == 0)
        {
            hitNodes.Add(new Div { Class = "text-xs text-muted py-4 text-center", Children = [new UIText("No indexed passages matched this query.")] });
        }
        else
        {
            for (int i = 0; i < hits.Length; i++)
            {
                var doc = hits[i];
                double score = 0.94 - (i * 0.06);
                hitNodes.Add(new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface p-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = AiBlockParts.HighlightMatches(doc.Name, trimmed) },
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"Score {score.ToString("0.00", CultureInfo.InvariantCulture)}")] },
                            ],
                        },
                        new Div
                        {
                            Class = "text-xs text-secondary leading-relaxed",
                            Children = AiBlockParts.HighlightMatches(doc.Excerpt, trimmed),
                        },
                    ],
                });
            }
        }

        var addBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            OnClick = _ =>
            {
                int n = _sampleCounter++;
                _docs.Insert(0, new(
                    $"doc-new-{n}",
                    $"Security-Audit-Notes-{n}.pdf",
                    "420 KB",
                    IndexStage.Uploading,
                    16,
                    "Just now",
                    "Zero-retention inference endpoints disable prompt logging and enforce regional processing boundaries."));
                _announcement.Value = $"Added Security-Audit-Notes-{n}.pdf to ingestion queue.";
                _revision.Value = _revision.Peek() + 1;
            },
            Children = [BlockParts.Glyph(ArcIcons.Upload, "size-3.5 mr-1"), new UIText("Upload sample doc")],
        };

        return BlockParts.Shell(
            "arc-block-knowledge-base",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Knowledge base",
                    $"{readyCount} of {_docs.Count} documents indexed · {totalChunks} searchable vector chunks",
                    addBtn,
                    ArcIcons.Database),
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-5 gap-5 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "lg:col-span-3 flex flex-col gap-2.5",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Documents", $"{_docs.Count} files"),
                                .. docRows,
                            ],
                        },
                        new Div
                        {
                            Class = "lg:col-span-2 flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Retrieval preview", $"{hits.Length} passages"),
                                new SearchField
                                {
                                    Value = query,
                                    ValueChanged = v => _searchQuery.Value = v,
                                    Placeholder = "Test a retrieval query...",
                                    Size = ControlSize.Small,
                                },
                                new Div { Class = "flex flex-col gap-2", Children = hitNodes },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
