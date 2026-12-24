using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using ArcTable = AwA.Arc.Table;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Billing overview with current plan card, next invoice summary, editable payment method, and downloadable invoice history table.</summary>
public sealed partial class BillingOverview : Component
{
    private readonly State<string> _plan = new("Pro");
    private readonly State<bool> _annual = new(true);
    private readonly State<string> _cardBrand = new("Visa");
    private readonly State<string> _cardLast4 = new("4242");
    private readonly State<string> _cardExpiry = new("09/28");
    private readonly State<bool> _editingCard = new(false);
    private readonly State<string> _cardBrandDraft = new("Visa");
    private readonly State<string> _cardDraft = new("4242");
    private readonly State<string> _cardExpiryDraft = new("09/28");
    private readonly State<string?> _cardError = new((string?)null);
    private readonly State<string?> _notice = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string plan = _plan.Value;
        bool annual = _annual.Value;
        int monthlyPrice = string.Equals(plan, "Enterprise", StringComparison.Ordinal)
            ? (annual ? 599 : 699)
            : (annual ? 240 : 290);

        var header = BlockParts.HeaderBar(
            "Billing overview",
            "Subscription plan, payment details, and invoice history",
            new Switch
            {
                Checked = annual,
                CheckedChanged = v =>
                {
                    _annual.Value = v;
                    _notice.Value = v ? "Switched to annual billing (save 17%)" : "Switched to monthly billing";
                },
                Label = "Annual billing",
            },
            ArcIcons.CreditCard);

        var summaryCards = new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-3 gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col justify-between gap-3 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-muted", Children = [new UIText("Current plan")] },
                                new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Active")] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-baseline gap-1",
                            Children =
                            [
                                new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(plan + " · " + BlockParts.FormatCurrency(monthlyPrice))] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText("/mo")] },
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                string next = string.Equals(plan, "Pro", StringComparison.Ordinal) ? "Enterprise" : "Pro";
                                _plan.Value = next;
                                _notice.Value = "Plan switched to " + next;
                            },
                            Children = [new UIText(string.Equals(plan, "Pro", StringComparison.Ordinal) ? "Upgrade to Enterprise" : "Switch to Pro")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col justify-between gap-2 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-muted", Children = [new UIText("Next invoice")] },
                        new Div { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(monthlyPrice))] },
                        new Span { Class = "text-xs text-secondary", Children = [new UIText("Scheduled for Jun 1, 2026 · 14 seats")] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col justify-between gap-2 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-muted", Children = [new UIText("Payment method")] },
                        _editingCard.Value
                            ? BuildCardEditor()
                            : new Div { Class = "text-sm font-medium text-foreground", Children = [new UIText(_cardBrand.Value + " ending in " + _cardLast4.Value + " · Exp " + _cardExpiry.Value)] },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                if (_editingCard.Value)
                                {
                                    _editingCard.Value = false;
                                    _cardError.Value = null;
                                }
                                else
                                {
                                    _cardBrandDraft.Value = _cardBrand.Value;
                                    _cardDraft.Value = _cardLast4.Value;
                                    _cardExpiryDraft.Value = _cardExpiry.Value;
                                    _cardError.Value = null;
                                    _editingCard.Value = true;
                                }
                            },
                            Children = [new UIText(_editingCard.Value ? "Cancel" : "Update card")],
                        },
                    ],
                },
            ],
        };

        var columns = new TableColumn[]
        {
            new("Invoice", "id"),
            new("Date", "date"),
            new("Amount", "amount", AlignRight: true),
            new("Status", "status", Sortable: false),
            new("PDF", "action", AlignRight: true, Sortable: false),
        };

        TableRow MakeInvoice(string id, string date, string amount) =>
            new(
                id,
                new Dictionary<string, string> { ["id"] = id, ["date"] = date, ["amount"] = amount, ["status"] = "Paid", ["action"] = "Download" },
                new Dictionary<string, Node>
                {
                    ["status"] = new Badge { Key = "st-" + id, Variant = BadgeVariant.Success, Children = [new UIText("Paid")] },
                    ["action"] = new ArcButton
                    {
                        Key = "dl-" + id,
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _notice.Value = "Downloaded " + id + ".pdf",
                        Children = [BlockParts.Glyph(ArcIcons.Download, "size-3.5"), new UIText("PDF")],
                    },
                });

        var table = new ArcTable
        {
            Columns = columns,
            Rows =
            [
                MakeInvoice("INV-2026-05", "May 1, 2026", "$240.00"),
                MakeInvoice("INV-2026-04", "Apr 1, 2026", "$240.00"),
                MakeInvoice("INV-2026-03", "Mar 1, 2026", "$240.00"),
            ],
        };

        var body = new NodeList
        {
            header,
            new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    summaryCards,
                    new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted pt-1", Children = [new UIText("Invoice history")] },
                    table,
                ],
            },
        };

        if (!string.IsNullOrEmpty(_notice.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-success",
                Children = [new UIText(_notice.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-billing-overview", Class, Rest, body);
    }

    private Div BuildCardEditor()
    {
        var nodes = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2 flex-wrap",
                Children =
                [
                    new ArcInput
                    {
                        Value = _cardDraft.Value,
                        ValueChanged = v => { _cardDraft.Value = v; _cardError.Value = null; },
                        OnSubmit = _ => SaveCard(),
                        Invalid = !string.IsNullOrEmpty(_cardError.Value),
                        Placeholder = "Last 4 digits or card number",
                        Size = ControlSize.Small,
                        Class = "flex-1 min-w-[110px]",
                    },
                    new ArcSelect
                    {
                        Value = _cardBrandDraft.Value,
                        ValueChanged = v => _cardBrandDraft.Value = v,
                        Size = ControlSize.Small,
                        Class = "w-28",
                        Options = [new("Visa", "Visa"), new("Mastercard", "Mastercard"), new("Amex", "Amex")],
                    },
                    new ArcInput
                    {
                        Value = _cardExpiryDraft.Value,
                        ValueChanged = v => { _cardExpiryDraft.Value = v; _cardError.Value = null; },
                        OnSubmit = _ => SaveCard(),
                        Placeholder = "MM/YY",
                        Size = ControlSize.Small,
                        Class = "w-20",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => SaveCard(),
                        Children = [new UIText("Save")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(_cardError.Value))
        {
            nodes.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(_cardError.Value)] });
        }

        return new Div { Class = "flex flex-col gap-1.5", Children = nodes };
    }

    private void SaveCard()
    {
        string cleaned = new string(_cardDraft.Value.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
        bool allDigits = cleaned.Length > 0 && cleaned.All(char.IsDigit);
        if (!allDigits || (cleaned.Length != 4 && cleaned.Length is < 15 or > 16))
        {
            _cardError.Value = "Enter the last 4 digits (or a 15–16 digit card number).";
            return;
        }

        string brand = _cardBrandDraft.Value;
        if (cleaned.Length >= 15)
        {
            if (cleaned.StartsWith('4')) brand = "Visa";
            else if (cleaned.StartsWith("34", StringComparison.Ordinal) || cleaned.StartsWith("37", StringComparison.Ordinal)) brand = "Amex";
            else if (cleaned.StartsWith('5') || cleaned.StartsWith('2')) brand = "Mastercard";
        }

        string expiry = _cardExpiryDraft.Value.Trim();
        if (expiry.Length != 5 || expiry[2] != '/' || !char.IsDigit(expiry[0]) || !char.IsDigit(expiry[1]) || !char.IsDigit(expiry[3]) || !char.IsDigit(expiry[4])
            || int.Parse(expiry[..2], CultureInfo.InvariantCulture) is < 1 or > 12)
        {
            _cardError.Value = "Enter a valid expiry date in MM/YY format.";
            return;
        }

        _cardBrand.Value = brand;
        _cardLast4.Value = cleaned[^4..];
        _cardExpiry.Value = expiry;
        _cardError.Value = null;
        _editingCard.Value = false;
        _notice.Value = "Updated default payment card to " + brand + " ending in " + cleaned[^4..];
    }
}
