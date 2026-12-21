using AwAUI.UI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class DashboardHostTests
{
    [Fact]
    public async Task DashboardHost_IsolatesWidgetErrorsTracksStaleAndPropagatesFiltersAndJson()
    {
        bool boomShouldThrow = true;
        var now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
        var bus = new DashboardFilterBus();
        string? observedRegion = null;

        var widgets = new List<DashboardWidget>
        {
            new("healthy", "Healthy KPI", ctx =>
            {
                observedRegion = ctx.GetFilter<string>("region");
                var el = new Div { Children = [new AwAUI.UI.Text("Region=" + (observedRegion ?? "all"))] };
                el.Attributes["data-slot"] = "healthy-body";
                return el;
            }, Col: 0, Row: 0, ColSpan: 4, RowSpan: 2, StaleAfter: TimeSpan.FromMinutes(5)),

            new("boom", "Unstable Widget", _ =>
            {
                if (boomShouldThrow) throw new InvalidOperationException("Boom render failure");
                var el = new Div { Children = [new AwAUI.UI.Text("Recovered!")] };
                el.Attributes["data-slot"] = "boom-recovered";
                return el;
            }, Col: 4, Row: 0, ColSpan: 4, RowSpan: 2),
        };

        var errors = new List<DashboardWidgetErrorEvent>();
        var hostCtrl = new DashboardHost
        {
            Widgets = widgets,
            FilterBus = bus,
            Clock = () => now,
            OnWidgetError = e => errors.Add(e),
        };

        using var host = new PlanningHost();
        host.Mount(hostCtrl);

        // Healthy widget rendered despite sibling crashing!
        Assert.NotNull(host.FindBySlot("healthy-body"));
        Assert.NotNull(host.FindBySlot("arc-dashboard-widget-error"));
        Assert.Contains(errors, e => e.WidgetId == "boom" && e.Phase == "render");

        // Global filter bus updates healthy widget
        bus.Set("region", "APAC");
        host.Frame();
        Assert.Equal("APAC", observedRegion);

        // Retry recovers boom widget
        boomShouldThrow = false;
        await hostCtrl.RetryWidgetAsync("boom");
        host.Frame();
        Assert.NotNull(host.FindBySlot("boom-recovered"));
        Assert.Null(hostCtrl.GetWidgetError("boom"));

        // Stale indicator tracks clock vs last refresh
        await hostCtrl.RefreshWidgetAsync("healthy");
        Assert.False(hostCtrl.IsWidgetStale("healthy"));
        now = now.AddMinutes(10);
        hostCtrl.CheckStaleness();
        Assert.True(hostCtrl.IsWidgetStale("healthy"));

        // Move + Resize + AOT-safe JSON layout save/restore
        hostCtrl.MoveWidget("boom", 6, 1);
        hostCtrl.ResizeWidget("healthy", 6, 3);
        string json = hostCtrl.SerializeLayoutJson();
        Assert.Contains("\"colSpan\": 6", json, StringComparison.Ordinal);

        var restored = new DashboardHost { Widgets = widgets };
        using var host2 = new PlanningHost();
        host2.Mount(restored);
        Assert.True(restored.ApplyLayoutJson(json));
        Assert.Equal(6, restored.GetPlacement("healthy")!.ColSpan);
        Assert.Equal(3, restored.GetPlacement("healthy")!.RowSpan);
        Assert.Equal(6, restored.GetPlacement("boom")!.Col);
    }
}
