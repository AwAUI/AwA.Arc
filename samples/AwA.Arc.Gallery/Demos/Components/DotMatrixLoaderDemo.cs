using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class DotMatrixLoaderDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "DotMatrixLoader",
            new SpecialDemoItem(
                "DotMatrixLoader",
                "Six dot-grid LED loaders (Wave, Spiral, Rain, Ripple, Snake, Scan) with zero-alloc spring transitions, pattern-ordered determinate progress fill, phosphor afterglow, and dot-drawn check/cross resolution with damped error shake.",
                static () => new DotMatrixLoaderDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="DotMatrixLoader"/> recreating all official demos:
/// <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> (live 6-pattern selector, status switcher, determinate progress slider &amp; settled readout),
/// <c>Sizes.axaml</c> (Small/Medium/Large/ExtraLarge presets + 9×9 Scan inline pill badge),
/// plus a <c>Colors &amp; motion</c> comparison tab.
/// </summary>
public sealed partial class DotMatrixLoaderDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "All six patterns run live below; click any pattern tile to cross-blend, switch status to trigger staggered check/cross resolution and error shake, or drag the progress slider to fill strictly along the active pattern's order."),
        ("Sizes", "Named size presets (Small 32 px, Medium 48 px, Large 64 px, ExtraLarge 96 px) plus a 9×9 Scan matrix paired with a right-aligned inline status label."),
        ("Colors & motion", "Custom accent/inactive tracks, rounded LED pixel shapes, custom pattern callbacks, and Full / Reduced / Off motion compliance."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"dot-matrix-loader-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new DotMatrixLoaderSizesView { Key = "dml-tab-sizes" },
            2 => new DotMatrixLoaderColorsMotionView { Key = "dml-tab-colors-motion" },
            _ => new DotMatrixLoaderPreviewView { Key = "dml-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> interactive showcase.</summary>
internal sealed partial class DotMatrixLoaderPreviewView : Component
{
    private static readonly DotMatrixLoaderVariant[] s_variants =
    [
        DotMatrixLoaderVariant.Wave,
        DotMatrixLoaderVariant.Spiral,
        DotMatrixLoaderVariant.Rain,
        DotMatrixLoaderVariant.Ripple,
        DotMatrixLoaderVariant.Snake,
        DotMatrixLoaderVariant.Scan,
    ];

    private static readonly SegmentedOption[] s_statusOptions =
    [
        new("loading", "Loading"),
        new("success", "Success"),
        new("error", "Error"),
        new("idle", "Idle"),
    ];

    private readonly State<DotMatrixLoaderVariant> _variant = new(DotMatrixLoaderVariant.Wave);
    private readonly State<DotMatrixLoaderStatus> _status = new(DotMatrixLoaderStatus.Loading);
    private readonly State<bool> _determinate = new(false);
    private readonly State<double> _progressPct = new(64.0);
    private readonly State<DotMatrixLoaderStatus?> _settledStatus = new((DotMatrixLoaderStatus?)null);

    protected override Node Build()
    {
        DotMatrixLoaderVariant variant = _variant.Value;
        DotMatrixLoaderStatus status = _status.Value;
        bool determinate = _determinate.Value;
        double progressPct = _progressPct.Value;
        DotMatrixLoaderStatus? settled = _settledStatus.Value;
        double? progress = determinate ? progressPct / 100.0 : null;

        string statusKey = status switch
        {
            DotMatrixLoaderStatus.Success => "success",
            DotMatrixLoaderStatus.Error => "error",
            DotMatrixLoaderStatus.Idle => "idle",
            _ => "loading",
        };

        string readoutText;
        if (status == DotMatrixLoaderStatus.Loading)
        {
            readoutText = progress is double p
                ? FormattableString.Invariant($"{variant} · {Math.Round(p * 100.0):0}%")
                : FormattableString.Invariant($"{variant} · Indeterminate");
        }
        else if (settled == status)
        {
            readoutText = FormattableString.Invariant($"{variant} · {status} (settled)");
        }
        else
        {
            readoutText = FormattableString.Invariant($"{variant} · {status}");
        }

        // 1. Hero stage card
        var stageCard = new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-[12px] border border-border bg-surface-muted",
            Style = "padding: 28px 24px; gap: 12px;",
            Children =
            [
                new DotMatrixLoader
                {
                    Variant = variant,
                    Status = status,
                    Progress = progress,
                    Size = 84f,
                    ShowLabel = true,
                    Label = "Syncing",
                    SuccessLabel = "Synced",
                    ErrorLabel = "Sync failed",
                    IdleLabel = "Idle",
                    OnSettled = e => _settledStatus.Value = e.Status,
                },
                new UIText(readoutText)
                {
                    Class = "text-xs text-muted text-center select-none tabular-nums",
                },
            ],
        };
        stageCard.Attributes["data-slot"] = "dot-matrix-preview-stage";

        // 2. Six live pattern tiles
        var tileNodes = new NodeList(s_variants.Length);
        for (int i = 0; i < s_variants.Length; i++)
        {
            DotMatrixLoaderVariant v = s_variants[i];
            bool chosen = v == variant;
            var tile = new UIButton
            {
                AriaLabel = v.ToString(),
                Class = TailwindMerge.Cn(
                    "inline-flex flex-col items-center justify-center rounded-[8px] border transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    chosen
                        ? "border-accent bg-accent-subtle text-foreground"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                Style = "min-width: 76px; padding: 10px 12px; gap: 6px;",
                OnClick = _ =>
                {
                    _variant.Value = v;
                    _settledStatus.Value = null;
                },
                Children =
                [
                    new DotMatrixLoader
                    {
                        Variant = v,
                        Size = 32f,
                        IsDecorative = true,
                    },
                    new UIText(v.ToString())
                    {
                        Class = TailwindMerge.Cn(
                            "text-xs font-medium text-center",
                            chosen ? "text-foreground" : "text-secondary"),
                    },
                ],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["data-slot"] = $"dot-matrix-pattern-tile-{v.ToString().ToLowerInvariant()}";
            tile.Attributes["data-chosen"] = chosen ? "true" : "false";
            tileNodes.Add(tile);
        }

        var patternStrip = new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 8px;",
            Children = tileNodes,
        };

        // 3. Controls panel
        var controlsPanel = new Div
        {
            Class = "flex w-full flex-col rounded-[12px] border border-border bg-surface",
            Style = "padding: 16px; gap: 14px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between",
                    Style = "gap: 12px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_statusOptions,
                            Value = statusKey,
                            Size = ControlSize.Small,
                            ValueChanged = key =>
                            {
                                DotMatrixLoaderStatus next = key switch
                                {
                                    "success" => DotMatrixLoaderStatus.Success,
                                    "error" => DotMatrixLoaderStatus.Error,
                                    "idle" => DotMatrixLoaderStatus.Idle,
                                    _ => DotMatrixLoaderStatus.Loading,
                                };
                                _settledStatus.Value = null;
                                _status.Value = next;
                            },
                        },
                        new ArcSwitch
                        {
                            Label = "Determinate",
                            Checked = determinate,
                            CheckedChanged = isChecked =>
                            {
                                _determinate.Value = isChecked;
                                if (isChecked && _status.Peek() != DotMatrixLoaderStatus.Loading)
                                {
                                    _settledStatus.Value = null;
                                    _status.Value = DotMatrixLoaderStatus.Loading;
                                }
                            },
                        },
                    ],
                },
                new Div
                {
                    Class = "flex w-full flex-col gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Progress") { Class = "text-xs font-medium text-foreground" },
                                new UIText(FormattableString.Invariant($"{Math.Round(progressPct):0}%"))
                                {
                                    Class = "text-xs text-muted tabular-nums",
                                },
                            ],
                        },
                        new ArcSlider
                        {
                            Min = 0.0,
                            Max = 100.0,
                            Step = 1.0,
                            Value = progressPct,
                            ValueChanged = val =>
                            {
                                _progressPct.Value = val;
                                if (!_determinate.Peek())
                                {
                                    _determinate.Value = true;
                                }
                                if (_status.Peek() != DotMatrixLoaderStatus.Loading)
                                {
                                    _settledStatus.Value = null;
                                    _status.Value = DotMatrixLoaderStatus.Loading;
                                }
                            },
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "max-width: 560px; gap: 16px;",
            Children = [stageCard, patternStrip, controlsPanel],
        };
    }
}

/// <summary>Official <c>Sizes.axaml</c>: named size presets + 9×9 inline right-labeled Scan pill.</summary>
internal sealed partial class DotMatrixLoaderSizesView : Component
{
    protected override Node Build()
    {
        var presetRow = new Div
        {
            Class = "flex flex-wrap items-end justify-center",
            Style = "gap: 16px 24px;",
            Children =
            [
                PresetTile(DotMatrixLoaderSize.Small, "Small (32)"),
                PresetTile(DotMatrixLoaderSize.Medium, "Medium (48)"),
                PresetTile(DotMatrixLoaderSize.Large, "Large (64)"),
                PresetTile(DotMatrixLoaderSize.ExtraLarge, "ExtraLarge (96)"),
            ],
        };

        var inlinePill = new Div
        {
            Class = "inline-flex items-center justify-center rounded-pill border border-border-subtle bg-surface-muted",
            Style = "padding: 10px 14px;",
            Children =
            [
                new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Scan,
                    GridSize = 9,
                    Size = 36f,
                    ShowLabel = true,
                    LabelPlacement = DotMatrixLabelPlacement.Right,
                    Label = "Indexing repository…",
                },
            ],
        };
        inlinePill.Attributes["data-slot"] = "dot-matrix-sizes-inline-pill";

        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 20px;",
            Children = [presetRow, inlinePill],
        };
    }

    private static Node PresetTile(DotMatrixLoaderSize preset, string caption) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap: 8px;",
        Children =
        [
            new DotMatrixLoader
            {
                SizePreset = preset,
                Variant = DotMatrixLoaderVariant.Ripple,
                IsDecorative = true,
            },
            new UIText(caption) { Class = "text-xs text-secondary text-center" },
        ],
    };
}

/// <summary>Custom color tokens, LED pixel shapes, custom pattern callback, and Full / Reduced / Off motion comparison.</summary>
internal sealed partial class DotMatrixLoaderColorsMotionView : Component
{
    private static readonly DotMatrixPatternEvaluator s_diamondPulse = static (row, col, n, time) =>
    {
        double mid = (n - 1) * 0.5;
        double manhattan = (Math.Abs(row - mid) + Math.Abs(col - mid)) / Math.Max(1.0, mid * 2.0);
        double wave = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * (time / 1.2 - manhattan * 1.3));
        return Math.Pow(wave, 1.8);
    };

    protected override Node Build()
    {
        var colorRow = new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 24px;",
            Children =
            [
                ShowcaseTile("Emerald + Track", new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Rain,
                    Size = 56f,
                    AccentColor = Color.FromRgb(0x10, 0xB9, 0x81),
                    InactiveColor = Color.FromRgba(0x10, 0xB9, 0x81, 0x26),
                    IsDecorative = true,
                }),
                ShowcaseTile("Amber Rounded LED", new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Snake,
                    Size = 56f,
                    DotShape = DotMatrixDotShape.RoundedSquare,
                    AccentColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
                    IsDecorative = true,
                }),
                ShowcaseTile("Custom Diamond", new DotMatrixLoader
                {
                    GridSize = 9,
                    Size = 56f,
                    CustomPattern = s_diamondPulse,
                    AccentColor = Color.FromRgb(0x8B, 0x5C, 0xF6),
                    IsDecorative = true,
                }),
            ],
        };

        var motionRow = new Div
        {
            Class = "flex flex-wrap items-center justify-center rounded-[12px] border border-border bg-surface-muted",
            Style = "padding: 16px 24px; gap: 28px;",
            Children =
            [
                ShowcaseTile("Full motion", new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Spiral,
                    Size = 48f,
                    MotionLevel = ArcMotionLevel.Full,
                    IsDecorative = true,
                }),
                ShowcaseTile("Reduced (pulse)", new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Spiral,
                    Size = 48f,
                    MotionLevel = ArcMotionLevel.Reduced,
                    IsDecorative = true,
                }),
                ShowcaseTile("Off (static)", new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Spiral,
                    Size = 48f,
                    MotionLevel = ArcMotionLevel.Off,
                    IsDecorative = true,
                }),
            ],
        };

        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 20px;",
            Children = [colorRow, motionRow],
        };
    }

    private static Node ShowcaseTile(string caption, Node loader) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap: 8px;",
        Children =
        [
            loader,
            new UIText(caption) { Class = "text-xs text-secondary text-center" },
        ],
    };
}
