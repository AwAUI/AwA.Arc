using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Metered billing overview: spend so far, projected cycle total, daily spend BarChart, per-meter UsageMeters, and editable spending limit.</summary>
public sealed partial class UsageBilling : Component
{
    private static readonly ChartDatum[] DailySpend =
    [
        new("May 1", 42),
        new("May 3", 58),
        new("May 5", 51),
        new("May 7", 69),
        new("May 9", 74),
        new("May 11", 63),
        new("May 13", 86),
        new("May 15", 79),
    ];

    private readonly State<double> _spendLimit = new(900);
    private readonly State<string> _limitDraft = new("900");
    private readonly State<bool> _editingLimit = new(false);
    private readonly State<string?> _limitError = new((string?)null);
    private readonly State<string?> _notice = new((string?)null);

    public double SpendSoFar { get; set; } = 522.40;
    public double ProjectedTotal { get; set; } = 784.00;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double limit = _spendLimit.Value;
        bool overProjected = ProjectedTotal > limit;

        var header = BlockParts.HeaderBar(
            "Usage & metered billing",
            "Current cycle: May 1 – May 31, 2026 (Day 18 of 31)",
            new Badge
            {
                Variant = overProjected ? BadgeVariant.Warning : BadgeVariant.Success,
                ShowDot = true,
                Children = [new UIText(overProjected ? "Projected over limit" : "Within limit")],
            },
            ArcIcons.ChartBar);

        Node limitAction = _editingLimit.Value
            ? BuildLimitEditor()
            : new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _limitDraft.Value = limit.ToString("0", CultureInfo.InvariantCulture);
                    _limitError.Value = null;
                    _editingLimit.Value = true;
                },
                Children = [BlockParts.Glyph(ArcIcons.Pencil, "size-3.5"), new UIText("Edit limit (" + BlockParts.FormatCurrency(limit) + ")")],
            };

        var kpis = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
            Children =
            [
                BlockParts.KpiTile("Spend so far", BlockParts.FormatCurrency(SpendSoFar, decimals: 2)),
                BlockParts.KpiTile("Projected cycle", BlockParts.FormatCurrency(ProjectedTotal, decimals: 2), overProjected ? "Above cap" : "On budget", positive: !overProjected),
                BlockParts.KpiTile("Hard spending cap", BlockParts.FormatCurrency(limit)),
            ],
        };

        var meters = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Span { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Per-meter breakdown")] },
                new UsageMeter { Label = "Cycle spend vs hard cap", Used = SpendSoFar, Total = limit, Unit = "USD" },
                new UsageMeter { Label = "Edge API requests (+$18.40 overage)", Used = 1_180_000, Total = 1_000_000, Unit = "req" },
                new UsageMeter { Label = "Build minutes", Used = 3_420, Total = 4_000, Unit = "min" },
                new UsageMeter { Label = "Managed bandwidth", Used = 640_000_000_000, Total = 1_000_000_000_000, FormatBytes = true },
            ],
        };

        var chartPanel = new Div
        {
            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Daily metered spend (USD)")] },
                        limitAction,
                    ],
                },
                new BarChart { Data = DailySpend, Width = 460f, Height = 190f, ShowGrid = true, ShowLabels = true },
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
                    kpis,
                    new Div { Class = "grid grid-cols-1 lg:grid-cols-2 gap-4", Children = [chartPanel, meters] },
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

        body.Add(new BlockAnnouncer { Message = _limitError.Value ?? _notice.Value });

        return BlockParts.Shell("arc-block-usage-billing", Class, Rest, body);
    }

    private Div BuildLimitEditor()
    {
        var nodes = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new ArcInput
                    {
                        Value = _limitDraft.Value,
                        ValueChanged = v => { _limitDraft.Value = v; _limitError.Value = null; },
                        OnSubmit = _ => SaveLimit(),
                        Invalid = !string.IsNullOrEmpty(_limitError.Value),
                        Size = ControlSize.Small,
                        Class = "w-28",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => SaveLimit(),
                        Children = [new UIText("Save")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => { _editingLimit.Value = false; _limitError.Value = null; },
                        Children = [new UIText("Cancel")],
                    },
                ],
            },
        };
        if (!string.IsNullOrEmpty(_limitError.Value))
        {
            nodes.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(_limitError.Value)] });
        }
        return new Div { Class = "flex flex-col items-end gap-1", Children = nodes };
    }

    private void SaveLimit()
    {
        if (!double.TryParse(_limitDraft.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) || parsed < 100)
        {
            _limitError.Value = "Enter a spending limit of at least $100.";
            return;
        }
        _spendLimit.Value = parsed;
        _limitError.Value = null;
        _editingLimit.Value = false;
        _notice.Value = "Updated monthly spending limit to " + BlockParts.FormatCurrency(parsed);
    }
}
