using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests;

/// <summary>Continuous transform, opacity and clip motion must run as composite-only frames: no build, style, layout or repaint.</summary>
[Collection("ArcTheme")]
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

    [Fact]
    public void ShortcutRecorder_RecordingDotBreathesOnTheCompositor_AndActuallyFades()
    {
        using var host = new ArcTestHost(400, 200);
        host.Mount(new Div { Class = "p-6", Children = [new ShortcutRecorder { Label = "Palette" }] });
        host.AdvanceClock(500);
        host.Click(host.FindBySlot("arc-shortcut-button")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);

        var dot = host.FindBySlot("arc-shortcut-dot")!;
        AssertCompositeFrames(host, 8);

        // One full cycle: pair the strongest and the weakest opacity with what was painted at the dot's center
        (float Opacity, int Green) high = (0f, 0), low = (1f, 0);
        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
            float opacity = dot.VisualOverride.Opacity;
            if (opacity <= high.Opacity && opacity >= low.Opacity) continue;
            using var bitmap = host.RenderBitmap(Color.White);
            var center = dot.GetBoundingClientRect().Center;
            int green = bitmap.GetRow((int)center.Y)[(int)center.X * 4 + 1];
            if (opacity > high.Opacity) high = (opacity, green);
            if (opacity < low.Opacity) low = (opacity, green);
        }

        Assert.InRange(high.Opacity, 0.98f, 1f);
        Assert.InRange(low.Opacity, 0.3f, 0.4f);
        Assert.True(low.Green > high.Green + 60, $"The dot did not fade: green {high.Green} at full opacity, {low.Green} at the minimum.");
    }

    [Fact]
    public void Skeleton_SheenSweepsOnTheCompositor_AndStopsWhenLoaded()
    {
        using var host = new ArcTestHost(400, 200);
        var loading = new State<bool>(true);
        host.Mount(() => new Div
        {
            Class = "w-[300px] p-6",
            Children = [new Skeleton { IsLoading = loading.Value, Children = [new Text("Loaded")] }],
        });
        host.AdvanceClock(100);

        var sheen = host.FindBySlot("arc-skeleton-sheen")!;
        AssertCompositeFrames(host, 8);

        // One full sweep: from one width left of the box to two widths right of it, and the pixels follow
        float width = sheen.BoundingRect.Width;
        float min = float.MaxValue, max = float.MinValue;
        using var before = host.RenderBitmap(Color.White);
        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
            float x = sheen.VisualOverride.TranslateX;
            min = Math.Min(min, x);
            max = Math.Max(max, x);
        }
        Assert.True(width > 100f, $"Expected a laid-out sheen, got width {width}.");
        Assert.InRange(min, -width, -width * 0.9f);
        Assert.InRange(max, width * 1.8f, width * 2f);

        while (Math.Abs(sheen.VisualOverride.TranslateX) > width * 0.2f) host.AdvanceClock(16);
        using var centered = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountDifferentPixels(before, centered) > 200, "The sheen did not move on screen.");

        loading.Value = false;
        host.Frame();
        Assert.Equal(0, ArcAmbientMotion.GetActiveCount(host.Root));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Button_LoadingSpinnerTurnsOnTheCompositor_AndStopsWithLoading()
    {
        using var host = new ArcTestHost(400, 200);
        var loading = new State<bool>(true);
        host.Mount(() => new Div { Class = "p-6", Children = [new Button { IsLoading = loading.Value, Children = [new Text("Save")] }] });
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        var spinner = host.FindBySlot("arc-spinner")!;
        AssertCompositeFrames(host, 8);

        float first = spinner.VisualOverride.RotationRad;
        host.AdvanceClock(160);
        Assert.NotEqual(first, spinner.VisualOverride.RotationRad);

        loading.Value = false;
        host.Frame();
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Null(host.FindBySlot("arc-spinner"));
        Assert.Equal(0, ArcAmbientMotion.GetActiveCount(host.Root));
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Progress_IndeterminateBreathesOnTheCompositor()
    {
        using var host = new ArcTestHost(400, 200);
        var busy = new State<bool>(true);
        host.Mount(() => new Div { Class = "w-[300px] p-6", Children = [new Progress { Indeterminate = busy.Value, Value = 40 }] });
        host.AdvanceClock(100);

        var fill = host.FindBySlot("arc-progress-fill")!;
        AssertCompositeFrames(host, 8);

        float min = 1f, max = 0f;
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
            min = Math.Min(min, fill.VisualOverride.Opacity);
            max = Math.Max(max, fill.VisualOverride.Opacity);
        }
        Assert.InRange(min, 0.52f, 0.54f);
        Assert.InRange(max, 0.98f, 1f);

        busy.Value = false;
        host.Frame();
        Assert.Equal(0, ArcAmbientMotion.GetActiveCount(host.Root));
        Assert.False(host.FindBySlot("arc-progress-fill")!.HasVisualOverride);
    }
}
