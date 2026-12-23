using AwAUI;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests;

/// <summary>Continuous transform, opacity and clip motion must run as composite-only frames: no build, style, layout or repaint.</summary>
public sealed class PrimitiveCompositeMotionTests
{
    private static void AssertCompositeFrames(ArcTestHost host, int frames)
    {
        // The first frame records the visual slot; every later frame only updates it
        host.AdvanceClock(16);
        for (int i = 0; i < frames; i++)
        {
            var recorded = host.Pipeline.Frame;
            host.AdvanceClock(16);
            Assert.True(host.Pipeline.LastFramePureComposite, $"Frame {i} was not composite-only.");
            Assert.Same(recorded, host.Pipeline.Frame);
        }
    }

    private static Node Tile(string text) => new Div { Class = "flex h-full items-center", Children = [new Text(text)] };

    [Fact]
    public void TilePanel_ReflowIsCompositeOnly_AndEndsWithoutAnOverride()
    {
        using var host = new ArcTestHost(760, 520);
        var columns = new State<int>(4);
        host.Mount(() => new Div
        {
            Class = "w-[700px]",
            Children =
            [
                new TilePanel
                {
                    Columns = columns.Value,
                    RowHeight = 60,
                    Gap = 8,
                    AnimateLayout = true,
                    Tiles = [.. Enumerable.Range(0, 12).Select(i => new TileItem("t" + i, Tile("Tile " + i)))],
                },
            ],
        });
        host.AdvanceClock(500);

        columns.Value = 3;
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.HasVisualOverride));
        AssertCompositeFrames(host, 8);

        host.AdvanceClock(3000);
        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.Empty(host.FindAll(e => e.HasVisualOverride));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CyclicPanel_StepIsCompositeOnly_AndStartsAtTheOldPosition()
    {
        using var host = new ArcTestHost(760, 520);
        host.Mount(new Div { Class = "w-[600px]", Children = [new CyclicPanel { Items = [.. Enumerable.Range(0, 6).Select(i => Tile("Item " + i))] }] });
        host.AdvanceClock(500);

        // The first step also runs the button's own hover color transition, so measure the second one
        host.Click(host.FindAll(e => e.Tag == "button")[^1]);
        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        host.Click(host.FindAll(e => e.Tag == "button")[^1]);
        var track = host.FindBySlot("arc-cyclic-track")!;
        Assert.True(track.VisualOverride.TranslateX > 50f, $"Expected the track to start one slot back, got {track.VisualOverride.TranslateX}.");
        AssertCompositeFrames(host, 8);

        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.False(track.HasVisualOverride);
    }

    [Fact]
    public void HoldToConfirm_FillIsCompositeOnly_WhileHeld()
    {
        using var host = new ArcTestHost(400, 200);
        host.Mount(new HoldToConfirm { HoldDurationMs = 1000 });
        host.AdvanceClock(500);

        var fill = host.FindBySlot("arc-hold-fill")!;
        Assert.Equal(0f, fill.VisualOverride.Opacity);
        host.PointerDown(host.FindBySlot("arc-hold-to-confirm")!.GetBoundingClientRect().Center);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        AssertCompositeFrames(host, 8);

        // The reveal tracks elapsed time across the element's own width
        fill = host.FindBySlot("arc-hold-fill")!;
        Assert.InRange(fill.VisualOverride.ClipRect!.Value.Width / fill.BoundingRect.Width, 0.35f, 0.6f);
    }

    [Fact]
    public void CartFly_BagSettlesUpright_AfterACatchThatRebuildsMidFlight()
    {
        using var host = new ArcTestHost(960, 720);
        host.Mount(new CartFly
        {
            Class = "flex flex-col gap-12 p-6 w-[600px]",
            Children =
            [
                new Div { Class = "flex justify-end", Children = [new CartFlyCart { LabelText = "Bag" }] },
                new CartFlyButton { Name = "Shoe" },
            ],
        });
        host.AdvanceClock(500);

        host.Click(host.FindBySlot("arc-cart-fly-button")!);
        bool moved = false;
        for (int i = 0; i < 200; i++)
        {
            host.AdvanceClock(16);
            moved |= host.FindBySlot("arc-cart-fly-bag")!.HasVisualOverride;
        }

        var bag = host.FindBySlot("arc-cart-fly-bag")!;
        Assert.True(moved);
        Assert.False(bag.HasVisualOverride);
        Assert.Equal(bag.BoundingRect.Top, bag.GetBoundingClientRect().Top, 2);
        Assert.Equal(bag.BoundingRect.Width, bag.GetBoundingClientRect().Width, 2);
    }
}
