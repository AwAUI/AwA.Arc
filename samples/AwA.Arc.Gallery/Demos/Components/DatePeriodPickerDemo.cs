using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class DatePeriodPickerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("date-period-picker", BuildSpec);

    private static readonly ClosedDatePeriod[] s_closed =
    [
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Month, quarter & fiscal year picker",
                "Switch granularities, configure fiscal year start month (e.g. April), and visually block closed accounting periods.",
                _ => new PeriodPreview(),
                """
                new DatePeriodPicker
                {
                    DefaultPeriod = DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4),
                    FiscalYearStartMonth = 4,
                    ClosedPeriods =
                    [
                        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
                    ],
                    AllowClosedPeriods = false,
                    SelectedPeriodChanged = p => Console.WriteLine(p?.Label),
                };
                """,
                IsHero: true),
        ],
        [
            new("SelectedPeriod / DefaultPeriod", "DatePeriod?", "null", "Controlled or initial selected accounting/calendar period."),
            new("Granularity / DefaultGranularity", "DatePeriodGranularity", "Month", "Active granularity tab (Month, Quarter, FiscalYear)."),
            new("FiscalYearStartMonth", "int", "1", "First month of the fiscal year (1..12)."),
            new("Presets", "IReadOnlyList<DatePeriodPreset>?", "Default", "Shortcut presets displayed in the side rail."),
            new("ClosedPeriods", "IReadOnlyList<ClosedDatePeriod>?", "null", "Accounting periods overlaid with a closed badge."),
            new("AllowClosedPeriods", "bool", "false", "When true, closed periods remain selectable."),
        ]);

    private sealed partial class PeriodPreview : Component
    {
        private readonly State<DatePeriod?> _period = new(DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4));

        protected override Node Build()
        {
            var current = _period.Value;
            return new Div
            {
                Class = "flex w-full max-w-md flex-col gap-3",
                Children =
                [
                    new DatePeriodPicker
                    {
                        SelectedPeriod = current,
                        SelectedPeriodChanged = p => _period.Value = p,
                        FiscalYearStartMonth = 4,
                        ClosedPeriods = s_closed,
                        ShowPresets = true,
                    },
                    new UIText(current is null ? "No period selected" : $"{current.Value.Label} ({current.Value.Start:yyyy-MM-dd} to {current.Value.End:yyyy-MM-dd})")
                    {
                        Class = "font-mono text-xs text-muted",
                    },
                ],
            };
        }
    }
}
