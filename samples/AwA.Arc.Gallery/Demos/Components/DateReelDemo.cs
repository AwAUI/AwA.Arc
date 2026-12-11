using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class DateReelDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-data",
            "DateReel",
            new SpecialDemoItem(
                "DateReel",
                "A date picker made of turning wheels for day, month and year. Flick a wheel and it coasts, then comes to rest on a row.",
                static () => new DateReelDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="DateReel"/> recreating both official demos
/// (<c>Preview.axaml</c> and <c>Birthday.axaml</c>) plus an interactive <c>Orders &amp; ranges</c> playground.
/// </summary>
public sealed partial class DateReelDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Drag or flick a wheel, scroll over it, tap a row above or below, or focus a wheel and use the arrow keys."),
        ("Birthday", "Day first with short month names, three rows, and a range (1930–2012): rows outside the range are faded and the wheels turn back from them."),
        ("Orders & ranges", "Switch column order (MDY / DMY / YMD), visible row count (3 / 5 / 7), culture, leap-year clamping, or Reduced motion."),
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
            btn.Attributes["data-slot"] = $"date-reel-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new DateReelBirthdayDemoView { Key = "dr-tab-birthday" },
            2 => new DateReelPlaygroundDemoView { Key = "dr-tab-playground" },
            _ => new DateReelPreviewDemoView { Key = "dr-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 360px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full flex-1 items-center justify-center py-4",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[520px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> demo.</summary>
internal sealed partial class DateReelPreviewDemoView : Component
{
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private readonly State<string> _readout = new("Saturday, March 14, 2026");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "width: 300px;",
            Children =
            [
                new DateReel
                {
                    Width = 300f,
                    DefaultSelectedDate = new DateTime(2026, 3, 14),
                    OnSelectedDateChanged = (_, next) => _readout.Value = next.ToString("D", s_enUs),
                },
                new UIText(_readout.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>Official <c>Birthday.axaml</c> demo: DayMonthYear, short month names, 3 rows, 1930–2012 range.</summary>
internal sealed partial class DateReelBirthdayDemoView : Component
{
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private readonly State<string> _readout = new("Tuesday, June 21, 1994");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "width: 260px;",
            Children =
            [
                new DateReel
                {
                    Width = 260f,
                    Order = DateReelOrder.DayMonthYear,
                    UsesFullMonthNames = false,
                    VisibleItemCount = 3,
                    MinDate = new DateTime(1930, 1, 1),
                    MaxDate = new DateTime(2012, 12, 31),
                    DefaultSelectedDate = new DateTime(1994, 6, 21),
                    DayLabel = "Birth day",
                    MonthLabel = "Birth month",
                    YearLabel = "Birth year",
                    OnSelectedDateChanged = (_, next) => _readout.Value = next.ToString("D", s_enUs),
                },
                new UIText(_readout.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>Interactive playground demonstrating order, row count, culture, leap-year clamping, and Reduced motion.</summary>
internal sealed partial class DateReelPlaygroundDemoView : Component
{
    private static readonly SegmentedOption[] s_orderOptions =
    [
        new("mdy", "M · D · Y"),
        new("dmy", "D · M · Y"),
        new("ymd", "Y · M · D"),
    ];

    private static readonly SegmentedOption[] s_rowOptions =
    [
        new("3", "3 rows"),
        new("5", "5 rows"),
        new("7", "7 rows"),
    ];

    private readonly State<string> _orderKey = new("ymd");
    private readonly State<string> _rowsKey = new("5");
    private readonly State<bool> _fullMonths = new(true);
    private readonly State<bool> _reducedMotion = new(false);
    private readonly State<DateTime> _picked = new(new DateTime(2024, 2, 29));
    private DateReel? _reel;

    protected override Node Build()
    {
        var order = _orderKey.Value switch
        {
            "dmy" => DateReelOrder.DayMonthYear,
            "ymd" => DateReelOrder.YearMonthDay,
            _ => DateReelOrder.MonthDayYear,
        };
        int rows = _rowsKey.Value switch
        {
            "3" => 3,
            "7" => 7,
            _ => 5,
        };

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-8 w-full",
            Style = "max-width: 620px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center gap-3",
                    Children =
                    [
                        new DateReel
                        {
                            Width = 300f,
                            Order = order,
                            VisibleItemCount = rows,
                            UsesFullMonthNames = _fullMonths.Value,
                            MinDate = new DateTime(2020, 1, 1),
                            MaxDate = new DateTime(2030, 12, 31),
                            SelectedDate = _picked.Value,
                            MotionLevelOverride = _reducedMotion.Value ? ArcMotionLevel.Reduced : null,
                            OnReady = r => _reel = r,
                            OnSelectedDateChanged = (_, next) => _picked.Value = next,
                        },
                        new UIText(_picked.Value.ToString("yyyy-MM-dd (dddd)", global::AwA.Arc.ArcCulture.Get("en-US")))
                        {
                            Class = "text-xs text-muted text-center",
                            Style = "font-variant-numeric: tabular-nums;",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Style = "min-width: 220px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_orderOptions,
                            Value = _orderKey.Value,
                            ValueChanged = v => _orderKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcSegmentedControl
                        {
                            Options = s_rowOptions,
                            Value = _rowsKey.Value,
                            ValueChanged = v => _rowsKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcSwitch
                        {
                            Label = "Full month names",
                            Checked = _fullMonths.Value,
                            CheckedChanged = v => _fullMonths.Value = v,
                        },
                        new ArcSwitch
                        {
                            Label = "Reduced motion",
                            Checked = _reducedMotion.Value,
                            CheckedChanged = v => _reducedMotion.Value = v,
                        },
                        new Div
                        {
                            Class = "flex flex-wrap gap-2 pt-1",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _reel?.SetDate(new DateTime(2024, 2, 29)),
                                    Children = [new UIText("Feb 29, 2024")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _reel?.SetDate(new DateTime(2025, 2, 28)),
                                    Children = [new UIText("Non-leap 2025")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
