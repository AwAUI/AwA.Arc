using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A transaction row shown in <see cref="WalletCard"/>.</summary>
public sealed record WalletTransaction(string Merchant, string Category, string Timestamp, double Amount, bool Pending = false);

/// <summary>
/// Payment card surface with invented network mark, balance &amp; monthly spend meter,
/// Freeze card toggle (frosts card state), Reveal/Copy card number toggle, and recent transactions list.
/// </summary>
public sealed partial class WalletCard : Component
{
    private static readonly WalletTransaction[] DefaultTransactions =
    [
        new("Linear Technologies", "Software", "Today · 10:14 AM", -48.00),
        new("Cloudflare Workers", "Infrastructure", "Yesterday · 6:02 PM", -124.50),
        new("Blue Bottle Coffee", "Team meals", "Mon · 9:28 AM", -18.40),
        new("Figma Organization", "Design tools", "Oct 18 · 2:10 PM", -75.00),
        new("Partner Rebate Credit", "Cashback", "Oct 15 · 8:00 AM", 36.20),
    ];

    private readonly State<bool> _frozen = new(false);
    private readonly State<bool> _revealed = new(false);
    private readonly State<string> _announcement = new("");

    public string CardHolder { get; set; } = "CLAIRE HENDERSON";
    public string CardNumber { get; set; } = "4921 8402 3190 7742";
    public string Expiry { get; set; } = "09 / 29";
    public string Cvc { get; set; } = "842";
    public double Balance { get; set; } = 14820.65;
    public double MonthlySpend { get; set; } = 3240.0;
    public double MonthlyLimit { get; set; } = 5000.0;
    public IReadOnlyList<WalletTransaction>? Transactions { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool frozen = _frozen.Value;
        bool revealed = _revealed.Value;
        var txs = Transactions is { Count: > 0 } ? Transactions : DefaultTransactions;

        string displayNumber = revealed ? CardNumber : "•••• •••• •••• " + CardNumber[^4..];
        string displayCvc = revealed ? Cvc : "•••";

        // Card face surface
        var cardSurface = new Div
        {
            Class = BlockParts.Cn(
                "relative overflow-hidden rounded-surface border p-5 flex flex-col justify-between min-h-[196px] shadow-raised",
                frozen
                    ? "arc-mkt-frosted border-border-strong bg-surface-muted text-secondary"
                    : "border-border-strong bg-foreground text-background"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.CreditCard, "size-5"),
                                new Span { Class = "text-xs font-semibold tracking-widest uppercase", Children = [new UIText("ARC CORPORATE")] },
                            ],
                        },
                        frozen
                            ? new Badge { Variant = BadgeVariant.Warning, ShowDot = true, Children = [new UIText("Frozen")] }
                            : new Div
                            {
                                Class = "flex items-center",
                                Children =
                                [
                                    new Span { Class = "size-5 rounded-pill bg-accent inline-block opacity-90" },
                                    new Span { Class = "size-5 -ml-2 rounded-pill bg-warning inline-block opacity-80" },
                                ],
                            },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1 my-4",
                    Children =
                    [
                        new Div { Class = "font-mono text-lg font-semibold tracking-[0.16em] tabular-nums", Children = [new UIText(displayNumber)] },
                        new Div
                        {
                            Class = "text-[11px] opacity-75",
                            Children = [new UIText(frozen ? "Card temporarily frozen — new charges declined" : "Virtual & physical card active")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-end justify-between gap-4 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-[10px] uppercase tracking-wider opacity-65", Children = [new UIText("Cardholder")] },
                                new Span { Class = "font-semibold tracking-wide", Children = [new UIText(CardHolder)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new Span { Class = "text-[10px] uppercase tracking-wider opacity-65", Children = [new UIText("Expires")] },
                                        new Span { Class = "font-mono font-semibold", Children = [new UIText(Expiry)] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new Span { Class = "text-[10px] uppercase tracking-wider opacity-65", Children = [new UIText("CVC")] },
                                        new Span { Class = "font-mono font-semibold", Children = [new UIText(displayCvc)] },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        // Controls row
        var controlsRow = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 rounded-panel border border-border-subtle bg-surface-raised px-4 py-3",
            Children =
            [
                new Switch
                {
                    Checked = frozen,
                    Label = frozen ? "Unfreeze card" : "Freeze card",
                    CheckedChanged = v =>
                    {
                        _frozen.Value = v;
                        _announcement.Value = v ? "Card frozen. Outgoing payments paused." : "Card active again.";
                    },
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                bool next = !_revealed.Peek();
                                _revealed.Value = next;
                                _announcement.Value = next ? "Card number revealed." : "Card number hidden.";
                            },
                            Children =
                            [
                                BlockParts.Glyph(revealed ? ArcIcons.EyeOff : ArcIcons.Eye, "size-3.5"),
                                new UIText(revealed ? "Hide details" : "Reveal details"),
                            ],
                        },
                        new CopyButton
                        {
                            Text = CardNumber.Replace(" ", "", StringComparison.Ordinal),
                            Label = "Copy number",
                            CopiedLabel = "Copied",
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Ghost,
                        },
                    ],
                },
            ],
        };

        // Balance + monthly spend meter
        var statsCard = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Available balance")] },
                        new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(Balance, "$", 2))] },
                    ],
                },
                new UsageMeter
                {
                    Label = "Monthly spend limit",
                    Used = MonthlySpend,
                    Total = MonthlyLimit,
                    Unit = "USD",
                },
            ],
        };

        // Recent transactions
        var txRows = new NodeList();
        for (int i = 0; i < txs.Count; i++)
        {
            var tx = txs[i];
            bool positive = tx.Amount >= 0;
            txRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 py-2.5 border-b border-border-subtle last:border-b-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Div { Class = "text-sm font-medium text-foreground truncate", Children = [new UIText(tx.Merchant)] },
                            new Div { Class = "text-xs text-muted", Children = [new UIText(tx.Category + " · " + tx.Timestamp)] },
                        ],
                    },
                    new Span
                    {
                        Class = BlockParts.Cn("text-sm font-semibold tabular-nums shrink-0", positive ? "text-success" : "text-foreground"),
                        Children = [new UIText((positive ? "+" : "") + BlockParts.FormatCurrency(tx.Amount, "$", 2))],
                    },
                ],
            });
        }

        var body = new Div
        {
            Class = "p-5 grid grid-cols-1 lg:grid-cols-2 gap-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-4",
                    Children = [cardSurface, controlsRow, statsCard],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between pb-1",
                            Children =
                            [
                                new Div { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Recent transactions")] },
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(txs.Count.ToString(CultureInfo.InvariantCulture) + " items")] },
                            ],
                        },
                        new Div { Class = "flex flex-col", Children = txRows },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-wallet-card",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Wallet card", "Corporate card controls, spend limit, and recent activity", null, ArcIcons.CreditCard),
                body,
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
