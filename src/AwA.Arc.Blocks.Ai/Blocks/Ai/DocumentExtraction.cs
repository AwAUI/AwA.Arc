using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Side-by-side document extraction viewer with highlighted source spans, editable typed fields, confidence review filter, and live JSON output tab.</summary>
public sealed partial class DocumentExtraction : Component
{
    private sealed class ExtractedField
    {
        public string Key { get; init; } = "";
        public string Label { get; init; } = "";
        public string Value { get; set; } = "";
        public double Confidence { get; init; }
        public bool Verified { get; set; }
        public string SourceSnippet { get; init; } = "";
    }

    private readonly List<ExtractedField> _fields =
    [
        new() { Key = "vendor", Label = "Vendor name", Value = "Northwind Cloud Infrastructure LLC", Confidence = 0.99, Verified = true, SourceSnippet = "Northwind Cloud Infrastructure LLC" },
        new() { Key = "invoiceNumber", Label = "Invoice #", Value = "INV-2026-0418", Confidence = 0.98, Verified = true, SourceSnippet = "Invoice No: INV-2026-0418" },
        new() { Key = "dueDate", Label = "Due date", Value = "2026-05-15", Confidence = 0.71, Verified = false, SourceSnippet = "Net 30 (Due May 15, 2026)" },
        new() { Key = "subtotal", Label = "Subtotal (USD)", Value = "14200.00", Confidence = 0.96, Verified = true, SourceSnippet = "Subtotal: $14,200.00" },
        new() { Key = "taxAmount", Label = "Tax (USD)", Value = "681.60", Confidence = 0.64, Verified = false, SourceSnippet = "Estimated Local Tax (4.8%): $681.60" },
        new() { Key = "totalDue", Label = "Total due (USD)", Value = "14881.60", Confidence = 0.97, Verified = true, SourceSnippet = "TOTAL DUE: $14,881.60 USD" },
    ];

    private readonly State<string> _activeKey = new("dueDate");
    private readonly State<bool> _lowConfOnly = new(false);
    private readonly State<string> _viewTab = new("form");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string activeKey = _activeKey.Value;
        bool lowOnly = _lowConfOnly.Value;
        string tab = _viewTab.Value;

        int needsReview = _fields.Count(f => f.Confidence < 0.85 && !f.Verified);

        var docLines = new NodeList();
        foreach (var f in _fields)
        {
            var field = f;
            bool selected = field.Key == activeKey;
            bool low = field.Confidence < 0.85 && !field.Verified;
            var spanBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex items-center justify-between gap-2 w-full rounded-control border px-3 py-2 text-left text-xs font-mono cursor-pointer transition-colors",
                    selected
                        ? "border-accent bg-accent-subtle/40 text-foreground"
                        : low
                            ? "border-warning/40 bg-warning-subtle/40 text-foreground"
                            : "border-transparent bg-surface text-secondary hover:border-border"),
                OnClick = _ => _activeKey.Value = field.Key,
                Children =
                [
                    new Span { Children = [new UIText(field.SourceSnippet)] },
                    new Span { Class = "text-[10px] font-sans text-muted shrink-0", Children = [new UIText(field.Label)] },
                ],
            };
            spanBtn.Attributes["type"] = "button";
            docLines.Add(spanBtn);
        }

        var visibleFields = _fields.Where(f => !lowOnly || (f.Confidence < 0.85 && !f.Verified)).ToArray();
        var fieldRows = new NodeList();
        foreach (var f in visibleFields)
        {
            var field = f;
            bool selected = field.Key == activeKey;
            bool low = field.Confidence < 0.85 && !field.Verified;
            string pct = (field.Confidence * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%";

            fieldRows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-col gap-2 rounded-control border p-3 transition-colors",
                    selected ? "border-accent bg-accent-subtle/20" : "border-border bg-surface-raised"),
                OnClick = _ => _activeKey.Value = field.Key,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(field.Label)] },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new Badge
                                    {
                                        Key = field.Key + "-conf",
                                        Variant = field.Verified ? BadgeVariant.Success : (low ? BadgeVariant.Warning : BadgeVariant.Default),
                                        ShowDot = true,
                                        Children = [new UIText(field.Verified ? $"Verified · {pct}" : $"Review · {pct}")],
                                    },
                                    .. (!field.Verified
                                        ? new Node[]
                                        {
                                            new ArcButton
                                            {
                                                Key = field.Key + "-verify",
                                                Variant = ButtonVariant.Secondary,
                                                Size = ControlSize.Small,
                                                OnClick = _ =>
                                                {
                                                    field.Verified = true;
                                                    _announcement.Value = $"Verified {field.Label}.";
                                                    _revision.Value = _revision.Peek() + 1;
                                                },
                                                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3 mr-1"), new UIText("Verify")],
                                            },
                                        }
                                        : Array.Empty<Node>()),
                                ],
                            },
                        ],
                    },
                    new Input
                    {
                        Key = field.Key + "-input",
                        Value = field.Value,
                        ValueChanged = v =>
                        {
                            field.Value = v;
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Size = ControlSize.Small,
                    },
                ],
            });
        }

        string BuildJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            for (int i = 0; i < _fields.Count; i++)
            {
                var f = _fields[i];
                string escaped = f.Value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
                sb.Append("  \"").Append(f.Key).Append("\": \"").Append(escaped).Append('"');
                if (i < _fields.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
            sb.Append('}');
            return sb.ToString();
        }

        var rightPanel = new Tabs
        {
            Value = tab,
            ValueChanged = v => _viewTab.Value = v,
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "form", Children = [new UIText("Typed form")] },
                                new TabsTrigger { Value = "json", Children = [new UIText("JSON output")] },
                            ],
                        },
                        BlockParts.PillButton("Needs review", lowOnly, () => _lowConfOnly.Value = !lowOnly, needsReview.ToString(CultureInfo.InvariantCulture)),
                    ],
                },
                new TabsContent
                {
                    Value = "form",
                    Class = "pt-3 flex flex-col gap-2.5",
                    Children = fieldRows,
                },
                new TabsContent
                {
                    Value = "json",
                    Class = "pt-3",
                    Children = [new JsonViewer { Json = BuildJson(), InitialExpandDepth = 2 }],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-document-extraction",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Document extraction",
                    "Link extracted invoice fields back to source text spans and review low-confidence values.",
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Disabled = needsReview == 0,
                        OnClick = _ =>
                        {
                            foreach (var f in _fields) f.Verified = true;
                            _announcement.Value = "Verified all extracted fields.";
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children = [BlockParts.Glyph(ArcIcons.CheckCheck, "size-3.5 mr-1"), new UIText(needsReview == 0 ? "All verified" : $"Accept all ({needsReview})")],
                    },
                    ArcIcons.ScanText),
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2.5 border-b lg:border-b-0 lg:border-r border-border-subtle bg-surface-muted/20 p-5",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Source document · invoice-0418.pdf", "Click any span to inspect"),
                                new Div
                                {
                                    Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
                                    Children = docLines,
                                },
                            ],
                        },
                        new Div { Class = "p-5", Children = [rightPanel] },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
