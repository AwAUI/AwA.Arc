using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>Guards the allocation and element budgets of the base components.</summary>
[Collection("ArcTheme")]
public sealed class PrimitiveAllocationTests
{
    private static double BytesPer(int count, Action action)
    {
        action();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < count; i++) action();
        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)count;
    }

    private static int CountElements(Element element)
    {
        int count = 1;
        foreach (var child in element.Children) count += CountElements(child);
        return count;
    }

    // A parent rebuild creates one short-lived props object per child; it must not allocate state, refs or renderers.
    public static TheoryData<string, Func<Component>, int> PropsObjects => new()
    {
        { "Button", () => new Button(), 160 },
        { "Checkbox", () => new Checkbox(), 160 },
        { "Switch", () => new Switch(), 160 },
        { "Input", () => new Input(), 200 },
        { "Select", () => new Select(), 200 },
        { "Combobox", () => new Combobox(), 220 },
        { "SearchBox", () => new SearchBox(), 220 },
        { "NumberField", () => new NumberField(), 260 },
        { "Slider", () => new Slider(), 240 },
        { "ProgressRing", () => new ProgressRing(), 760 },
        { "ShortcutRecorder", () => new ShortcutRecorder(), 640 },
        { "MoneyInput", () => new MoneyInput(), 760 },
    };

    [Theory]
    [MemberData(nameof(PropsObjects))]
    public void PropsObject_StaysWithinAllocationBudget(string name, Func<Component> create, int budget)
    {
        double bytes = BytesPer(200, () => create());
        Assert.True(bytes <= budget, $"new {name}() allocates {bytes:0} B, budget {budget} B");
    }

    [Fact]
    public void ArcIcons_CachedAccess_DoesNotAllocate()
        => Assert.Equal(0, BytesPer(1000, () => _ = ArcIcons.Check));

    [Fact]
    public void Button_ParentRebuildWithSameText_SkipsTheButtonSubtree()
    {
        const int count = 100;
        using var host = new ArcTestHost(1200, 900);
        var tick = new State<int>(0);
        host.Mount(() =>
        {
            _ = tick.Value;
            var list = new NodeList(count);
            for (int i = 0; i < count; i++) list.Add(new Button { Children = [new Text("Action")] });
            return new Div { Class = "flex flex-wrap", Children = list };
        });

        double perButton = BytesPer(5, () => { tick.Value++; host.Frame(); }) / count;
        Assert.True(perButton < 700, $"unchanged Button costs {perButton:0} B per parent rebuild");
    }

    [Fact]
    public void Button_PicksUpChangedChildrenAndAttributes()
    {
        using var host = new ArcTestHost();
        var label = new State<string>("One");
        host.Mount(() => new Button
        {
            Children = [new Text(label.Value)],
            Rest = new AttributeDictionary { ["data-test"] = label.Value },
        });

        label.Value = "Two";
        host.Frame();
        host.AdvanceClock(1000);
        var button = host.FindBySlot("arc-button")!;
        Assert.Equal("Two", button.TextContent);
        Assert.Equal("Two", button.GetAttribute("data-test"));
    }

    [Fact]
    public void Button_MountsLabelSwapLayersOnlyAfterTheLabelChanges()
    {
        using var host = new ArcTestHost();
        var label = new State<string>("Save");
        host.Mount(() => new Button { Children = [new Text(label.Value)] });

        var outer = host.FindBySlot("arc-spring-width")!;
        Assert.Null(host.FindBySlot("arc-blur-swap"));
        Assert.InRange(CountElements(host.FindBySlot("arc-button")!), 1, 4);

        // The very first change still blurs "Save" out while "Saved changes" comes in, inside the same outer element
        label.Value = "Saved changes";
        host.Frame();
        Assert.Same(outer, host.FindBySlot("arc-spring-width"));
        var swap = host.FindBySlot("arc-blur-swap")!;
        Assert.Contains("Save", swap.Children[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("true", swap.Children[0].GetAttribute("aria-hidden"));
        Assert.Equal("true", outer.GetAttribute("data-animating"));

        host.AdvanceClock(2000);
        Assert.Null(outer.GetAttribute("data-animating"));
        Assert.Equal("Saved changes", outer.TextContent);
        Assert.Empty(host.Diagnostics);
    }
}
