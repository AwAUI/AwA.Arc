using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Client record selectable in <see cref="InvoiceStudio"/>.</summary>
public sealed record InvoiceStudioClient(string Id, string Name, string Email, string Address);

/// <summary>Editable line item inside <see cref="InvoiceStudio"/>.</summary>
public sealed record InvoiceStudioLine(string Id, string Description, int Quantity, double UnitPrice, double TaxRatePercent);

/// <summary>
/// Split invoice editor and live printed preview screen with client and payment terms selectors,
/// editable line items (add/remove/quantity/unit price/tax rate), percentage or fixed discount toggle,
/// auto-recalculating subtotal/tax/total, and validated Send Invoice workflow.
/// </summary>
public sealed partial class InvoiceStudio : Component
{
    private static readonly InvoiceStudioClient[] DefaultClients =
    [
        new("harbor", "Harbor & Pine Studio", "ap@harborpine.example", "12 Quay Street, Port Wren, OR 97001"),
        new("lumen", "Lumen Field Bakery", "hello@lumenfield.example", "88 Orchard Lane, Millbrook, VT 05401"),
        new("tallgrass", "Tallgrass Cycling Club", "treasurer@tallgrass.example", "3 Prairie Road, Kestrel, KS 66044"),
    ];

    private static readonly SelectOption[] ClientOptions =
        DefaultClients.Select(c => new SelectOption(c.Id, c.Name, c.Email)).ToArray();

    private static readonly SelectOption[] TermsOptions =
    [
        new("0", "Due on receipt"),
        new("15", "Net 15 days"),
        new("30", "Net 30 days"),
        new("45", "Net 45 days"),
    ];

    private static readonly SegmentedOption[] DiscountModeOptions =
    [
        new("percent", "% Percent"),
        new("fixed", "$ Fixed"),
    ];

    private static readonly DateOnly IssueDate = new(2026, 10, 14);

    private readonly State<string> _invoiceNumber = new("INV-0042");
    private readonly State<string> _selectedClientId = new("harbor");
    private readonly State<string> _paymentTerms = new("30");
    private readonly State<string> _discountMode = new("percent");
    private readonly State<string> _discountText = new("10");
    private readonly State<string> _notes = new("Thank you for working with us. Bank transfer details are included on the remittance slip.");
    private readonly State<List<InvoiceStudioLine>> _lines = new(CreateDefaultLines);
    private readonly State<string?> _validationError = new((string?)null);
    private readonly State<bool> _sent = new(false);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Invoice studio";
    public string SenderName { get; set; } = "Fernhill Design Co.";
    public string SenderAddress { get; set; } = "41 Linden Row, Ashford · billing@fernhill.example";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var lines = _lines.Value;
        var client = DefaultClients.FirstOrDefault(c => string.Equals(c.Id, _selectedClientId.Value, StringComparison.Ordinal))
            ?? DefaultClients[0];
        int termDays = int.TryParse(_paymentTerms.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedDays)
            ? parsedDays
            : 30;
        var dueDate = IssueDate.AddDays(termDays);

        bool isPercentDiscount = string.Equals(_discountMode.Value, "percent", StringComparison.Ordinal);
        double discountRaw = ParseDouble(_discountText.Value);
        if (discountRaw < 0) discountRaw = 0;

        double subtotal = 0;
        double totalTax = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            double lineNet = Math.Max(0, lines[i].Quantity) * Math.Max(0, lines[i].UnitPrice);
            subtotal += lineNet;
            totalTax += lineNet * (Math.Clamp(lines[i].TaxRatePercent, 0, 50) / 100.0);
        }

        double discountAmount = isPercentDiscount
            ? subtotal * (Math.Clamp(discountRaw, 0, 100) / 100.0)
            : Math.Min(subtotal, discountRaw);
        double grandTotal = Math.Max(0, subtotal - discountAmount + totalTax);

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Badge
                {
                    Variant = _sent.Value ? BadgeVariant.Success : BadgeVariant.Warning,
                    ShowDot = true,
                    Children = [new UIText(_sent.Value ? "Sent to " + client.Name : "Draft")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => SendInvoice(client, lines, grandTotal),
                    Children =
                    [
                        BlockParts.Glyph(_sent.Value ? ArcIcons.Check : ArcIcons.Send, "size-3.5"),
                        new UIText(_sent.Value ? "Resend invoice" : "Send invoice"),
                    ],
                },
            ],
        };

        var editorPane = BuildEditorPane(lines, isPercentDiscount, subtotal, discountAmount, totalTax, grandTotal);
        var previewPane = BuildPrintedPreview(client, dueDate, lines, subtotal, discountAmount, totalTax, grandTotal, isPercentDiscount, discountRaw);

        var split = new Div
        {
            Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1.15fr)_minmax(0,0.85fr)] gap-5 items-start",
            Children = [editorPane, previewPane],
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Live invoice editor with automatic tax, discount, and print preview",
            Icon = ArcIcons.FileText,
            Actions = actions,
            Children = [split],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-invoice-studio", "w-full", Class, Rest);
    }

    private Div BuildEditorPane(
        List<InvoiceStudioLine> lines,
        bool isPercentDiscount,
        double subtotal,
        double discountAmount,
        double totalTax,
        double grandTotal)
    {
        var children = new NodeList();

        if (!string.IsNullOrEmpty(_validationError.Value))
        {
            children.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-danger/35 bg-danger-subtle px-3 py-2 text-xs font-medium text-danger",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.CircleAlert, "size-4"),
                    new UIText(_validationError.Value),
                ],
            });
        }

        // Metadata fields
        children.Add(new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-3 gap-3",
            Children =
            [
                FieldBox("Client", new Select
                {
                    Options = ClientOptions,
                    Value = _selectedClientId.Value,
                    ValueChanged = v =>
                    {
                        _selectedClientId.Value = v;
                        _sent.Value = false;
                        _validationError.Value = null;
                    },
                    Size = ControlSize.Small,
                }),
                FieldBox("Payment terms", new Select
                {
                    Options = TermsOptions,
                    Value = _paymentTerms.Value,
                    ValueChanged = v =>
                    {
                        _paymentTerms.Value = v;
                        _sent.Value = false;
                    },
                    Size = ControlSize.Small,
                }),
                FieldBox("Invoice #", new Input
                {
                    Value = _invoiceNumber.Value,
                    ValueChanged = v =>
                    {
                        _invoiceNumber.Value = v;
                        _sent.Value = false;
                    },
                    Size = ControlSize.Small,
                }),
            ],
        });

        // Line items
        var lineNodes = new NodeList();
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            string lineId = line.Id;
            double lineTotal = Math.Max(0, line.Quantity) * Math.Max(0, line.UnitPrice);

            lineNodes.Add(new Div
            {
                Key = lineId,
                Class = "flex flex-col gap-2 rounded-control border border-border-subtle bg-surface p-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex-1 min-w-0",
                                Children =
                                [
                                    new Input
                                    {
                                        Value = line.Description,
                                        ValueChanged = v => UpdateLine(lineId, l => l with { Description = v }),
                                        Placeholder = "Line description",
                                        Size = ControlSize.Small,
                                    },
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = lines.Count <= 1,
                                OnClick = _ => RemoveLine(lineId),
                                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "grid grid-cols-[64px_92px_72px_minmax(0,1fr)] gap-2 items-center",
                        Children =
                        [
                            new Input
                            {
                                Value = line.Quantity.ToString(CultureInfo.InvariantCulture),
                                ValueChanged = v => UpdateLine(lineId, l => l with { Quantity = Math.Max(0, ParseInt(v)) }),
                                Placeholder = "Qty",
                                Size = ControlSize.Small,
                            },
                            new Input
                            {
                                Value = line.UnitPrice.ToString("0.##", CultureInfo.InvariantCulture),
                                ValueChanged = v => UpdateLine(lineId, l => l with { UnitPrice = Math.Max(0, ParseDouble(v)) }),
                                Placeholder = "Price",
                                Size = ControlSize.Small,
                            },
                            new Input
                            {
                                Value = line.TaxRatePercent.ToString("0.#", CultureInfo.InvariantCulture),
                                ValueChanged = v => UpdateLine(lineId, l => l with { TaxRatePercent = Math.Clamp(ParseDouble(v), 0, 50) }),
                                Placeholder = "Tax %",
                                Size = ControlSize.Small,
                            },
                            new Span
                            {
                                Class = "text-right text-xs font-semibold text-foreground tabular-nums truncate",
                                Children = [new UIText(BlockParts.FormatCurrency(lineTotal, decimals: 2))],
                            },
                        ],
                    },
                ],
            });
        }

        children.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Line items (Description · Qty · Unit $ · Tax %)")] },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => AddLine(),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                                new UIText("Add line"),
                            ],
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = lineNodes },
            ],
        });

        // Discount & Totals
        children.Add(new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-2 gap-4 rounded-panel border border-border-subtle bg-surface-muted/30 p-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold text-secondary", Children = [new UIText("Discount")] },
                        new SegmentedControl
                        {
                            Options = DiscountModeOptions,
                            Value = _discountMode.Value,
                            ValueChanged = v =>
                            {
                                _discountMode.Value = v;
                                _sent.Value = false;
                            },
                            Size = ControlSize.Small,
                        },
                        new Input
                        {
                            Value = _discountText.Value,
                            ValueChanged = v =>
                            {
                                _discountText.Value = v;
                                _sent.Value = false;
                            },
                            Placeholder = isPercentDiscount ? "Percent (0-100)" : "Fixed USD amount",
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col justify-center gap-1.5 text-xs",
                    Children =
                    [
                        SummaryLine("Subtotal", BlockParts.FormatCurrency(subtotal, decimals: 2)),
                        SummaryLine("Discount", "-" + BlockParts.FormatCurrency(discountAmount, decimals: 2), "text-success"),
                        SummaryLine("Tax", BlockParts.FormatCurrency(totalTax, decimals: 2)),
                        new Div { Class = "my-1 border-t border-border" },
                        SummaryLine("Total due", BlockParts.FormatCurrency(grandTotal, decimals: 2), "text-sm font-semibold text-foreground"),
                    ],
                },
            ],
        });

        children.Add(FieldBox("Invoice notes", new Textarea
        {
            Value = _notes.Value,
            ValueChanged = v => _notes.Value = v,
            Rows = 3,
            Placeholder = "Payment instructions or thank-you message...",
        }));

        return new Div
        {
            Class = "flex min-w-0 flex-col gap-4 overflow-hidden rounded-panel border border-border bg-surface-raised p-4",
            Children = children,
        };
    }

    private Div BuildPrintedPreview(
        InvoiceStudioClient client,
        DateOnly dueDate,
        List<InvoiceStudioLine> lines,
        double subtotal,
        double discountAmount,
        double totalTax,
        double grandTotal,
        bool isPercentDiscount,
        double discountRaw)
    {
        var tableRows = new NodeList();
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            double amount = Math.Max(0, l.Quantity) * Math.Max(0, l.UnitPrice);
            tableRows.Add(new Div
            {
                Key = "preview-" + l.Id,
                Class = "grid grid-cols-[minmax(96px,1fr)_36px_68px_76px] gap-2 border-b border-border-subtle py-2 text-xs items-center",
                Children =
                [
                    new Span { Class = "min-w-0 font-medium text-foreground truncate", Children = [new UIText(string.IsNullOrWhiteSpace(l.Description) ? "Untitled item" : l.Description)] },
                    new Span { Class = "text-right text-secondary tabular-nums", Children = [new UIText(l.Quantity.ToString(CultureInfo.InvariantCulture))] },
                    new Span { Class = "text-right text-secondary tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(l.UnitPrice, decimals: 2))] },
                    new Span { Class = "text-right font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(amount, decimals: 2))] },
                ],
            });
        }

        string discountLabel = isPercentDiscount
            ? "Discount (" + Math.Clamp(discountRaw, 0, 100).ToString("0.#", CultureInfo.InvariantCulture) + "%)"
            : "Discount (fixed)";

        return new Div
        {
            Class = "flex min-w-0 flex-col gap-5 overflow-hidden rounded-panel border border-border bg-surface p-5 shadow-raised",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-4 border-b border-border-subtle pb-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col gap-1",
                            Children =
                            [
                                new Div { Class = "text-base font-semibold tracking-tight text-foreground", Children = [new UIText(SenderName)] },
                                new Div { Class = "text-xs text-secondary", Children = [new UIText(SenderAddress)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex shrink-0 flex-col items-end gap-0.5 text-right",
                            Children =
                            [
                                new Span { Class = "text-[11px] font-semibold uppercase tracking-widest text-muted", Children = [new UIText("INVOICE")] },
                                new Span { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(_invoiceNumber.Value)] },
                                new Span { Class = "text-[11px] text-secondary tabular-nums", Children = [new UIText("Due " + dueDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture))] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-4 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-[10px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Bill to")] },
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText(client.Name)] },
                                new Span { Class = "text-secondary truncate", Children = [new UIText(client.Email)] },
                                new Span { Class = "text-muted", Children = [new UIText(client.Address)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex shrink-0 flex-col items-end gap-0.5 text-right",
                            Children =
                            [
                                new Span { Class = "text-[10px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Amount due")] },
                                new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(grandTotal, decimals: 2))] },
                                new Span { Class = "text-[11px] text-secondary tabular-nums", Children = [new UIText("Issued " + IssueDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture))] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col overflow-x-auto",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-[minmax(96px,1fr)_36px_68px_76px] gap-2 border-b border-border pb-1.5 text-[10px] font-semibold uppercase tracking-wider text-muted",
                            Children =
                            [
                                new UIText("Item"),
                                new Span { Class = "text-right", Children = [new UIText("Qty")] },
                                new Span { Class = "text-right", Children = [new UIText("Rate")] },
                                new Span { Class = "text-right", Children = [new UIText("Amount")] },
                            ],
                        },
                        new Div { Class = "flex flex-col", Children = tableRows },
                    ],
                },
                new Div
                {
                    Class = "ml-auto flex w-full max-w-[240px] flex-col gap-1.5 text-xs",
                    Children =
                    [
                        SummaryLine("Subtotal", BlockParts.FormatCurrency(subtotal, decimals: 2)),
                        SummaryLine(discountLabel, "-" + BlockParts.FormatCurrency(discountAmount, decimals: 2), "text-success"),
                        SummaryLine("Tax", BlockParts.FormatCurrency(totalTax, decimals: 2)),
                        new Div { Class = "my-1 border-t border-border" },
                        SummaryLine("Total", BlockParts.FormatCurrency(grandTotal, decimals: 2), "text-sm font-semibold text-foreground"),
                    ],
                },
                !string.IsNullOrWhiteSpace(_notes.Value)
                    ? new Div
                    {
                        Class = "rounded-control border border-border-subtle bg-surface-muted/35 p-3 text-xs text-secondary leading-relaxed",
                        Children = [new UIText(_notes.Value)],
                    }
                    : new Div(),
            ],
        };
    }

    private static Div FieldBox(string label, Node control) => new()
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(label)] },
            control,
        ],
    };

    private static Div SummaryLine(string label, string value, string? valueClass = null) => new()
    {
        Class = "flex items-center justify-between gap-2",
        Children =
        [
            new Span { Class = "text-secondary", Children = [new UIText(label)] },
            new Span { Class = BlockParts.Cn("font-medium text-foreground tabular-nums", valueClass), Children = [new UIText(value)] },
        ],
    };

    private void AddLine()
    {
        var next = new List<InvoiceStudioLine>(_lines.Peek())
        {
            new(BlockParts.NextId("inv-line"), "Design consultation", 2, 120.0, 8.0),
        };
        _lines.Value = next;
        _sent.Value = false;
        _validationError.Value = null;
        _announcement.Value = "Added new invoice line item";
    }

    private void RemoveLine(string lineId)
    {
        var current = _lines.Peek();
        if (current.Count <= 1) return;
        _lines.Value = current.Where(l => !string.Equals(l.Id, lineId, StringComparison.Ordinal)).ToList();
        _sent.Value = false;
        _announcement.Value = "Removed line item";
    }

    private void UpdateLine(string lineId, Func<InvoiceStudioLine, InvoiceStudioLine> update)
    {
        _lines.Value = _lines.Peek()
            .Select(l => string.Equals(l.Id, lineId, StringComparison.Ordinal) ? update(l) : l)
            .ToList();
        _sent.Value = false;
        _validationError.Value = null;
    }

    private void SendInvoice(InvoiceStudioClient client, List<InvoiceStudioLine> lines, double total)
    {
        if (string.IsNullOrWhiteSpace(_invoiceNumber.Peek()))
        {
            _validationError.Value = "Enter an invoice number before sending.";
            _announcement.Value = _validationError.Value;
            return;
        }
        if (lines.Count == 0 || lines.All(l => string.IsNullOrWhiteSpace(l.Description) || l.Quantity <= 0))
        {
            _validationError.Value = "Add at least one line item with a description and quantity greater than zero.";
            _announcement.Value = _validationError.Value;
            return;
        }
        if (total <= 0)
        {
            _validationError.Value = "Invoice total must be greater than $0.00.";
            _announcement.Value = _validationError.Value;
            return;
        }

        _validationError.Value = null;
        _sent.Value = true;
        _announcement.Value = "Invoice " + _invoiceNumber.Peek() + " sent to " + client.Name + " for " + BlockParts.FormatCurrency(total, decimals: 2);
    }

    private static int ParseInt(string? raw)
        => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;

    private static double ParseDouble(string? raw)
        => double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : 0;

    private static List<InvoiceStudioLine> CreateDefaultLines() =>
    [
        new("line-1", "Brand workshop, half day", 1, 1800.0, 8.0),
        new("line-2", "Logo refinements", 6, 95.0, 8.0),
        new("line-3", "Printed swatch book", 2, 42.5, 20.0),
    ];
}
