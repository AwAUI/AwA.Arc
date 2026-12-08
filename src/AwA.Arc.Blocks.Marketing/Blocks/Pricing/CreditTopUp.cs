using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Usage credits card with current rolling balance, 14-day usage <see cref="BarChart"/>,
/// preset credit packs with bonus badges, custom amount <see cref="Slider"/>,
/// auto top-up toggle + threshold, and confirm purchase rolling the balance upward.
/// </summary>
public sealed partial class CreditTopUp : Component
{
    private sealed record CreditPack(int Credits, double Price, string? BonusLabel);

    private static readonly CreditPack[] Packs =
    [
        new(2500, 25, null),
        new(10000, 90, "+10% bonus"),
        new(25000, 200, "+25% bonus"),
    ];

    private static readonly ChartDatum[] Usage14Days =
    [
        new("D1", 180), new("D2", 210), new("D3", 195), new("D4", 240), new("D5", 265), new("D6", 220), new("D7", 190),
        new("D8", 250), new("D9", 290), new("D10", 310), new("D11", 275), new("D12", 330), new("D13", 305), new("D14", 340),
    ];

    private readonly State<double> _balance = new(4200);
    private readonly State<int> _selectedPack = new(1);
    private readonly State<double> _customCredits = new(10000);
    private readonly State<bool> _useCustom = new(false);
    private readonly State<bool> _autoTopUp = new(true);
    private readonly State<double> _threshold = new(1000);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double balance = _balance.Value;
        int packIdx = Math.Clamp(_selectedPack.Value, 0, Packs.Length - 1);
        bool useCustom = _useCustom.Value;
        bool autoTopUp = _autoTopUp.Value;
        double threshold = _threshold.Value;

        int creditsToAdd = useCustom ? (int)Math.Round(_customCredits.Value) : Packs[packIdx].Credits;
        double charge = useCustom ? Math.Round(creditsToAdd * 0.009, 2) : Packs[packIdx].Price;
        int daysLeft = Math.Max(1, (int)Math.Round(balance / 260.0));

        // Preset pack cards
        var packNodes = new NodeList();
        for (int i = 0; i < Packs.Length; i++)
        {
            var pack = Packs[i];
            bool active = !useCustom && i == packIdx;
            int captured = i;
            packNodes.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card rounded-panel border p-3.5 flex flex-col gap-1.5 cursor-pointer",
                    active ? "border-accent bg-accent-subtle/30 shadow-resting" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ =>
                {
                    _useCustom.Value = false;
                    _selectedPack.Value = captured;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-1",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(pack.Credits.ToString("N0", CultureInfo.InvariantCulture))] },
                            pack.BonusLabel is not null
                                ? new Badge { Variant = BadgeVariant.Success, Children = [new UIText(pack.BonusLabel)] }
                                : new Span(),
                        ],
                    },
                    new Span { Class = "text-xs text-muted", Children = [new UIText("credits · " + BlockParts.FormatCurrency(pack.Price))] },
                ],
            });
        }

        var body = new Div
        {
            Class = "p-5 grid grid-cols-1 lg:grid-cols-2 gap-6",
            Children =
            [
                // Left: Balance + 14-day bar chart
                new Div
                {
                    Class = "flex flex-col gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex items-baseline justify-between gap-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new Span { Class = "text-xs text-secondary", Children = [new UIText("Available credits")] },
                                        new AnimatedCounter { Value = balance, Format = "N0", Class = "text-3xl font-semibold tracking-tight text-foreground tabular-nums" },
                                    ],
                                },
                                new Badge { Variant = daysLeft < 7 ? BadgeVariant.Warning : BadgeVariant.Success, ShowDot = true, Children = [new UIText("~" + daysLeft.ToString(CultureInfo.InvariantCulture) + " days left")] },
                            ],
                        },
                        new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between text-xs",
                                    Children =
                                    [
                                        new Span { Class = "font-semibold text-foreground", Children = [new UIText("14-day credit burn")] },
                                        new Span { Class = "text-muted", Children = [new UIText("Avg 260 / day")] },
                                    ],
                                },
                                new BarChart { Data = Usage14Days, Width = 360f, Height = 150f, ShowGrid = true, ShowLabels = false },
                            ],
                        },
                    ],
                },
                // Right: Pack selector, custom slider, auto top-up, confirm
                new Div
                {
                    Class = "rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-4",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Select credit pack")] },
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5", Children = packNodes },
                        new Div
                        {
                            Class = "rounded-control border border-border-subtle bg-surface p-3 flex flex-col gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between text-xs",
                                    Children =
                                    [
                                        new Span { Class = "font-medium text-foreground", Children = [new UIText("Custom amount")] },
                                        new Span { Class = "font-mono text-secondary tabular-nums", Children = [new UIText(((int)Math.Round(_customCredits.Value)).ToString("N0", CultureInfo.InvariantCulture) + " credits")] },
                                    ],
                                },
                                new Slider
                                {
                                    Min = 1000,
                                    Max = 50000,
                                    Step = 1000,
                                    Value = _customCredits.Value,
                                    ValueChanged = v =>
                                    {
                                        _customCredits.Value = v;
                                        _useCustom.Value = true;
                                    },
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "rounded-control border border-border-subtle bg-surface p-3 flex flex-col gap-2.5",
                            Children =
                            [
                                new Switch
                                {
                                    Checked = autoTopUp,
                                    Label = "Auto top-up when balance drops below " + ((int)Math.Round(threshold)).ToString("N0", CultureInfo.InvariantCulture),
                                    CheckedChanged = v => _autoTopUp.Value = v,
                                },
                                autoTopUp
                                    ? new Slider
                                    {
                                        Min = 500,
                                        Max = 5000,
                                        Step = 500,
                                        Value = threshold,
                                        ValueChanged = v => _threshold.Value = v,
                                    }
                                    : new Div(),
                            ],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Primary,
                            Class = "w-full justify-center",
                            OnClick = _ =>
                            {
                                _balance.Value = _balance.Peek() + creditsToAdd;
                                _announcement.Value = "Added " + creditsToAdd.ToString("N0", CultureInfo.InvariantCulture) + " credits for " + BlockParts.FormatCurrency(charge);
                            },
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Zap, "size-4"),
                                new UIText("Add " + creditsToAdd.ToString("N0", CultureInfo.InvariantCulture) + " credits · " + BlockParts.FormatCurrency(charge)),
                            ],
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-credit-topup",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Credit top-up", "Prepaid compute credits with 14-day burn rate and auto-reload", null, ArcIcons.Zap),
                body,
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
