using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Physical card finish rendered by <see cref="WalletStack"/>.</summary>
public enum WalletStackMaterial
{
    Metal,
    Black,
    Glass,
    Color,
}

/// <summary>One recent transaction listed beneath an expanded <see cref="WalletStackCard"/>.</summary>
public sealed record WalletStackTransaction(
    string Id,
    string Merchant,
    string Detail,
    decimal Amount);

/// <summary>A single payment or membership card inside <see cref="WalletStack"/>.</summary>
public sealed record WalletStackCard(
    string Id,
    string Issuer,
    string Product,
    string LastFour,
    string Holder,
    string Expires,
    WalletStackMaterial Material,
    decimal Balance,
    string BalanceLabel,
    IReadOnlyList<WalletStackTransaction> Transactions,
    Color? Tint = null);

/// <summary>
/// Interactive digital wallet stack: four material finishes (Metal, Black, Glass, Color) with EMV chip
/// vector detailing, hover lift, tap-to-inspect balance and transactions, and deck cycling.
/// </summary>
public sealed partial class WalletStack : Component
{
    private static readonly Stroke s_chipStroke = new(1.2f);

    private static readonly IReadOnlyList<WalletStackCard> s_defaultCards =
    [
        new(
            "larkspur",
            "Larkspur",
            "Current account",
            "5306",
            "Mira Castell",
            "08/29",
            WalletStackMaterial.Metal,
            2914.35m,
            "Available",
            [
                new("l1", "Pinecrest Power", "Electricity · This morning", -96.40m),
                new("l2", "Odile Brandt", "Rent share · Monday", 640.00m),
                new("l3", "Second Story Books", "Two paperbacks · Oct 20", -27.15m),
            ]),
        new(
            "obsidian",
            "Obsidian",
            "Charge card",
            "1148",
            "Mira Castell",
            "02/28",
            WalletStackMaterial.Black,
            1472.18m,
            "Statement balance",
            [
                new("o1", "Ruth Okafor", "Paid you back · Oct 23", 75.00m),
                new("o2", "Marlow & Finch", "Birthday present · Oct 21", -84.00m),
                new("o3", "Kestrel Fuel", "Pump 6 · Oct 19", -58.30m),
            ]),
        new(
            "bayline",
            "Bayline",
            "Ride card",
            "6620",
            "Mira Castell",
            "10/27",
            WalletStackMaterial.Glass,
            37.80m,
            "Stored value",
            [
                new("b1", "Tram 12", "Quayside to Elm Park", -2.75m),
                new("b2", "Weekly fare cap", "Rides 9-11 refunded", 4.50m),
                new("b3", "Harbor Night Market", "Entry · Oct 14", -6.00m),
            ]),
        new(
            "pebble",
            "Pebble Gym",
            "Member",
            "2093",
            "Mira Castell",
            "05/28",
            WalletStackMaterial.Color,
            21.60m,
            "Class credit",
            [
                new("p1", "Rowing class", "Studio B · 6:30 AM", -12.00m),
                new("p2", "Friend referral", "Credit added", 15.00m),
                new("p3", "Front desk", "Towel hire · Oct 9", -2.40m),
            ],
            new Color(0.56f, 0.22f, 0.19f, 1f)),
    ];

    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<int> _frontIndex = new(0);

    public string Label { get; set; } = "Mira's wallet";
    public string CurrencySymbol { get; set; } = "$";
    public IReadOnlyList<WalletStackCard>? Cards { get; set; }
    public Action<WalletStackCard?>? OnSelectedCardChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private string FormatMoney(decimal amount, bool signed)
    {
        string sign = signed ? (amount >= 0 ? "+" : "-") : (amount < 0 ? "-" : "");
        decimal abs = Math.Abs(amount);
        return sign + CurrencySymbol + abs.ToString("N2", CultureInfo.InvariantCulture);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var cards = Cards is { Count: > 0 } ? Cards : s_defaultCards;
        string? selectedId = _selectedId.Value;
        string? hoveredId = _hoveredId.Value;
        int front = ((_frontIndex.Value % cards.Count) + cards.Count) % cards.Count;

        WalletStackCard? selected = null;
        if (selectedId is not null)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (string.Equals(cards[i].Id, selectedId, StringComparison.Ordinal)) { selected = cards[i]; break; }
            }
        }

        if (selected is not null)
        {
            var doneBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface px-3 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    _selectedId.Value = null;
                    OnSelectedCardChanged?.Invoke(null);
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5"), new UIText("All cards")],
            };
            doneBtn.Attributes["type"] = "button";
            doneBtn.Attributes["data-slot"] = "arc-wallet-stack-back";

            var txRows = new NodeList(selected.Transactions.Count);
            for (int i = 0; i < selected.Transactions.Count; i++)
            {
                var tx = selected.Transactions[i];
                txRows.Add(new Div
                {
                    Key = tx.Id,
                    Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(tx.Merchant) { Class = "font-semibold text-foreground" },
                                new UIText(tx.Detail) { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new UIText(FormatMoney(tx.Amount, true))
                        {
                            Class = ArcSpecialParts.Cn("font-mono font-semibold tabular-nums", tx.Amount >= 0 ? "text-success" : "text-foreground"),
                        },
                    ],
                });
            }

            return ArcSpecialParts.Style(
                new Div
                {
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                doneBtn,
                                new UIText(selected.Issuer + " · •••• " + selected.LastFour) { Class = "text-xs font-medium text-muted tabular-nums" },
                            ],
                        },
                        BuildCardSurface(tokens, selected, false, 0, true),
                        new Div
                        {
                            Class = "flex items-baseline justify-between rounded-panel border border-border-subtle bg-surface-raised px-4 py-3",
                            Children =
                            [
                                new UIText(selected.BalanceLabel) { Class = "text-xs text-secondary" },
                                new UIText(FormatMoney(selected.Balance, false)) { Class = "text-lg font-bold tabular-nums text-foreground" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = txRows },
                    ],
                },
                "arc-wallet-stack",
                "flex w-full max-w-sm flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
                Class,
                Rest);
        }

        // Stacked deck view
        var stackNodes = new NodeList(cards.Count);
        for (int slot = 0; slot < cards.Count; slot++)
        {
            int cardIdx = (front + slot) % cards.Count;
            var card = cards[cardIdx];
            bool isHov = string.Equals(hoveredId, card.Id, StringComparison.Ordinal);
            float topPx = slot * 42f - (isHov ? 8f : 0f);
            double scale = 0.94 + slot * (0.06 / Math.Max(1, cards.Count - 1));

            var wrapper = new Div
            {
                Key = card.Id,
                Class = "absolute inset-x-0 transition-transform cursor-pointer",
                Style = FormattableString.Invariant($"top: {topPx:0.#}px; transform: scale({scale:0.###}); z-index: {slot + 1};"),
                OnPointerEnter = _ => _hoveredId.Value = card.Id,
                OnPointerLeave = _ =>
                {
                    if (string.Equals(_hoveredId.Peek(), card.Id, StringComparison.Ordinal)) _hoveredId.Value = null;
                },
                OnClick = _ =>
                {
                    _selectedId.Value = card.Id;
                    OnSelectedCardChanged?.Invoke(card);
                },
                Children = [BuildCardSurface(tokens, card, isHov, slot, false)],
            };
            wrapper.Attributes["data-slot"] = "arc-wallet-stack-card";
            stackNodes.Add(wrapper);
        }

        var cycleBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _frontIndex.Value = (front + 1) % cards.Count,
            Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Cycle")],
        };
        cycleBtn.Attributes["type"] = "button";
        cycleBtn.Attributes["data-slot"] = "arc-wallet-stack-cycle";

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    ArcSpecialParts.Glyph(ArcIcons.CreditCard, "size-4 text-accent"),
                                    new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                                ],
                            },
                            cycleBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "relative w-full",
                        Style = FormattableString.Invariant($"height: {174 + (cards.Count - 1) * 42}px;"),
                        Children = stackNodes,
                    },
                ],
            },
            "arc-wallet-stack",
            "flex w-full max-w-sm flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private static Node BuildCardSurface(ArcDesignTokens tokens, WalletStackCard card, bool hovered, int index, bool expanded)
    {
        var (bgA, bgB, lightText) = card.Material switch
        {
            WalletStackMaterial.Metal => (new Color(0.76f, 0.78f, 0.82f, 1f), new Color(0.56f, 0.59f, 0.65f, 1f), false),
            WalletStackMaterial.Black => (new Color(0.14f, 0.15f, 0.18f, 1f), new Color(0.06f, 0.07f, 0.09f, 1f), true),
            WalletStackMaterial.Glass => (ArcSpecialParts.LerpColor(tokens.Accent, tokens.SurfaceRaised, 0.55f), ArcSpecialParts.LerpColor(tokens.Series2, tokens.SurfaceMuted, 0.45f), false),
            _ => (card.Tint ?? ArcSpecialParts.SeriesColor(tokens, index), ArcSpecialParts.LerpColor(card.Tint ?? ArcSpecialParts.SeriesColor(tokens, index), new Color(0.1f, 0.08f, 0.12f, 1f), 0.35f), true),
        };

        var art = new PaintSurface((dc, rect) =>
        {
            var grad = new LinearGradientBrush(
                new Point(0f, 0f),
                new Point(rect.Width, rect.Height),
                [new GradientStop(0f, bgA), new GradientStop(1f, bgB)]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), grad);

            // Subtle diagonal sheen
            var sheen = new LinearGradientBrush(
                new Point(rect.Width * 0.2f, 0f),
                new Point(rect.Width * 0.85f, rect.Height),
                [
                    new GradientStop(0f, new Color(1f, 1f, 1f, 0f)),
                    new GradientStop(0.5f, new Color(1f, 1f, 1f, hovered ? 0.22f : 0.12f)),
                    new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), sheen);

            // EMV chip
            var chipRect = new Rect(20f, 72f, 32f, 24f);
            dc.FillRoundRect(new RoundRect(chipRect, 4f), new Color(0.88f, 0.78f, 0.52f, 0.9f));
            dc.StrokeRoundRect(new RoundRect(chipRect, 4f), new Color(0.45f, 0.38f, 0.22f, 0.7f), s_chipStroke);
        })
        {
            Width = 320f,
            Height = 172f,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        string fg = lightText ? "text-white" : "text-slate-900";
        string fgSub = lightText ? "text-white/75" : "text-slate-800/75";

        return new Div
        {
            Class = ArcSpecialParts.Cn(
                "relative flex h-[172px] w-full flex-col justify-between overflow-hidden rounded-panel border border-white/20 p-4 shadow-raised",
                fg),
            Children =
            [
                art,
                new Div
                {
                    Class = "relative z-10 flex items-center justify-between",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(card.Issuer) { Class = "text-sm font-bold tracking-tight" },
                                new UIText(card.Product) { Class = ArcSpecialParts.Cn("text-[11px]", fgSub) },
                            ],
                        },
                        new Span(card.Material.ToString().ToUpperInvariant())
                        {
                            Class = "rounded-pill bg-black/15 px-2 py-0.5 text-[9px] font-bold tracking-widest",
                        },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex items-end justify-between",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText("•••• " + card.LastFour) { Class = "font-mono text-xs font-semibold tracking-widest tabular-nums" },
                                new UIText(card.Holder) { Class = ArcSpecialParts.Cn("text-[11px]", fgSub) },
                            ],
                        },
                        new UIText(expanded ? "EXP " + card.Expires : card.Expires) { Class = "font-mono text-[11px] tabular-nums" },
                    ],
                },
            ],
        };
    }
}
