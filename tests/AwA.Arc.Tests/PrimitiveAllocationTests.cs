using AwA.Arc.Motion;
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

    private sealed class CountingItems(params ArcMenuItem[] items) : IReadOnlyList<ArcMenuItem>
    {
        public int Reads { get; private set; }
        public int Count { get { Reads++; return items.Length; } }
        public ArcMenuItem this[int index] { get { Reads++; return items[index]; } }
        public IEnumerator<ArcMenuItem> GetEnumerator() { Reads++; return ((IEnumerable<ArcMenuItem>)items).GetEnumerator(); }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public void ClosedMenu_IsNotBuiltUntilItOpens_AndCanBeOpenedAgain()
    {
        using var host = new ArcTestHost();
        var items = new CountingItems(new ArcMenuItem(Id: "a", Label: "First"), new ArcMenuItem(Id: "b", Label: "Second"));
        var open = new State<bool>(false);
        var tick = new State<int>(0);
        host.Mount(() =>
        {
            _ = tick.Value;
            return new DropdownMenu { Trigger = new Button { Children = ["Actions"] }, Items = items, Open = open.Value };
        });
        tick.Value++;
        host.Frame();
        Assert.Equal(0, items.Reads);
        Assert.Null(host.FindBySlot("arc-menu-content"));

        for (int round = 0; round < 2; round++)
        {
            open.Value = true;
            host.Frame();
            Assert.Equal(2, host.FindAllBySlot("arc-menu-item").Count);

            open.Value = false;
            host.Frame();
            host.AdvanceClock(1000);
            Assert.Null(host.FindBySlot("arc-menu-content"));
        }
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

    [Fact]
    public void Skeleton_TextLinesEachGetASheen_AndMotionOffRendersNone()
    {
        using var host = new ArcTestHost(400, 200);
        try
        {
            host.Mount(() => new Div { Class = "w-[300px] p-6", Children = [new Skeleton { Shape = SkeletonShape.Text, Lines = 3 }] });
            host.AdvanceClock(100);

            var sheens = host.FindAllBySlot("arc-skeleton-sheen");
            Assert.Equal(3, sheens.Count);
            Assert.Equal(3, ArcAmbientMotion.GetActiveCount(host.Root));
            Assert.All(sheens, s => Assert.True(s.HasVisualOverride));

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            host.Frame();
            Assert.Empty(host.FindAllBySlot("arc-skeleton-sheen"));
            Assert.Equal(0, ArcAmbientMotion.GetActiveCount(host.Root));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void Tabs_ParentRebuildWithSameContent_LeavesTriggersAndPanelsAlone()
    {
        const int count = 50;
        using var host = new ArcTestHost(1200, 2400);
        var tick = new State<int>(0);
        host.Mount(() =>
        {
            _ = tick.Value;
            var list = new NodeList(count);
            for (int i = 0; i < count; i++)
            {
                list.Add(new Tabs
                {
                    Value = "a",
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "a", Children = [new Text("One")] },
                                new TabsTrigger { Value = "b", Children = [new Text("Two")] },
                                new TabsTrigger { Value = "c", Children = [new Text("Three")] },
                            ],
                        },
                        new TabsContent { Value = "a", Children = [new Text("A")] },
                        new TabsContent { Value = "b", Children = [new Text("B")] },
                        new TabsContent { Value = "c", Children = [new Text("C")] },
                    ],
                });
            }
            return new Div { Class = "flex flex-wrap gap-2", Children = list };
        });
        host.AdvanceClock(1000);

        // Only Tabs and TabsList rebuild (their children hold components); triggers and panels keep their scope
        double perTabs = BytesPer(5, () => { tick.Value++; host.Frame(); }) / count;
        Assert.True(perTabs < 7000, $"unchanged Tabs costs {perTabs:0} B per parent rebuild");
    }

    [Fact]
    public void RollingDigits_UseOneTextElementPerReel()
    {
        using var host = new ArcTestHost(600, 200);
        var text = new State<string>("1,234");
        host.Mount(() => new Div { Class = "p-6", Children = [new ArcRollingDigits { Text = text.Value }] });

        // Root + 4 digits (cell + reel) + 1 literal (cell + text)
        var root = host.Root.RootElement.Children[0].Children[0];
        Assert.Equal(11, CountElements(root));
        var reels = host.FindAll(e => e.HasClass("arc-digit-reel"));
        Assert.Equal(4, reels.Count);
        Assert.All(reels, r => Assert.Equal("0\n1\n2\n3\n4\n5\n6\n7\n8\n9", r.TextContent));

        // Every reel is ten cells tall and shows its own digit: 1 sits one cell up, 4 four cells up
        float cell = reels[0].BoundingRect.Height / 10f;
        Assert.InRange(cell, reels[0].Parent!.BoundingRect.Height - 1f, reels[0].Parent!.BoundingRect.Height + 1f);
        host.AdvanceClock(2000);
        Assert.Equal(reels[0].BoundingRect.Top - cell * 1f, reels[0].GetBoundingClientRect().Top, 1);
        Assert.Equal(reels[3].BoundingRect.Top - cell * 4f, reels[3].GetBoundingClientRect().Top, 1);

        text.Value = "1,239";
        host.Frame();
        host.AdvanceClock(2000);
        Assert.Same(reels[3], host.FindAll(e => e.HasClass("arc-digit-reel"))[3]);
        Assert.Equal(reels[3].BoundingRect.Top - cell * 9f, reels[3].GetBoundingClientRect().Top, 1);
    }

    [Fact]
    public void UsageMeter_StaysWithinItsElementBudget()
    {
        using var host = new ArcTestHost(600, 200);
        host.Mount(new Div { Class = "w-[320px] p-6", Children = [new UsageMeter { Label = "Storage", Used = 30 }] });
        Assert.InRange(CountElements(host.FindBySlot("arc-usage-meter")!), 1, 16);
    }

    [Fact]
    public void ThumbControls_ShareOneLayoutSubscription_AndReleaseIt()
    {
        using var host = new ArcTestHost(800, 400);
        var shown = new State<bool>(true);
        SegmentedOption[] options = [new("a", "Day"), new("b", "Week")];
        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-2 p-6",
            Children = shown.Value
                ?
                [
                    new SegmentedControl { Options = options, Value = "a" },
                    new SegmentedControl { Options = options, Value = "b" },
                    new Pagination { TotalPages = 5, Page = 2 },
                ]
                : [],
        });
        host.AdvanceClock(500);
        Assert.Equal(3, ArcLayoutWatch.GetWatcherCount(host.Root));
        Assert.Equal(2, host.FindAllBySlot("arc-segmented-thumb").Count);

        shown.Value = false;
        host.Frame();
        Assert.Equal(0, ArcLayoutWatch.GetWatcherCount(host.Root));
    }
}
