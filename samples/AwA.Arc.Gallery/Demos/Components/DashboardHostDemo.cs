using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class DashboardHostDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("dashboard-host", BuildSpec);

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Filter-linked dashboard canvas",
                    "Draggable/resizable widget grid with a shared DashboardFilterBus, stale tracking, per-widget error boundary isolation, and AOT-safe JSON layout persistence.",
                    _ => new DashboardPreview(),
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    var bus = new DashboardFilterBus();
                    new DashboardHost
                    {
                        Widgets = widgets,
                        FilterBus = bus,
                        Columns = 12,
                        RowHeight = 96.0,
                        OnLayoutChange = snapshot => PersistJson(snapshot),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Widgets", "IReadOnlyList<DashboardWidget>?", "null", "Catalog of draggable/resizable dashboard widgets."),
                new("FilterBus", "DashboardFilterBus?", "Internal", "Shared cross-widget filter bus."),
                new("Columns / RowHeight / Gap", "int / double / double", "12 / 96 / 12", "Responsive grid geometry."),
                new("ReadOnly", "bool", "false", "Locks widget positions and sizes."),
                new("OnLayoutChange / OnWidgetError", "Action<...>", "null", "Callbacks for layout persistence and isolated widget failures."),
            ]);
    }

    private sealed partial class DashboardPreview : Component
    {
        private readonly DashboardFilterBus _bus = new();
        private readonly DashboardWidget[] _widgets;

        public DashboardPreview()
        {
            _widgets =
            [
                new("rev", "Quarterly Revenue", ctx => new UIText($"Region: {ctx.GetFilter<string>("region") ?? "Global"} — $1.42M") { Class = "text-sm font-medium text-foreground" },
                    Col: 0, Row: 0, ColSpan: 6, RowSpan: 2, StaleAfter: TimeSpan.FromMinutes(5)),
                new("sla", "SLA Compliance", ctx => new UIText($"99.94% ({ctx.GetFilter<string>("region") ?? "Global"})") { Class = "text-sm font-medium text-success" },
                    Col: 6, Row: 0, ColSpan: 6, RowSpan: 2),
                new("alerts", "Active Alerts", _ => new UIText("0 critical · 2 informational") { Class = "text-xs text-secondary" },
                    Col: 0, Row: 2, ColSpan: 12, RowSpan: 1),
            ];
        }

        protected override Node Build() => new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new Button { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _bus.Set("region", "Global"), Children = [new UIText("Global")] },
                        new Button { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _bus.Set("region", "APAC"), Children = [new UIText("APAC")] },
                        new Button { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _bus.Set("region", "EMEA"), Children = [new UIText("EMEA")] },
                    ],
                },
                new DashboardHost
                {
                    Class = "w-full",
                    Widgets = _widgets,
                    FilterBus = _bus,
                    RowHeight = 76.0,
                },
            ],
        };
    }
}
