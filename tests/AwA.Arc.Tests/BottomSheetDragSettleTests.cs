using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>A sheet released before the dismiss threshold must spring all the way back, not rest at the release offset.</summary>
[Collection("ArcTheme")]
public sealed class BottomSheetDragSettleTests
{
    [Theory]
    [InlineData(30f)]
    [InlineData(60f)]
    public void ShortDrag_SpringsBackToRest(float distance)
    {
        using var host = new ArcTestHost(width: 640f, height: 640f);
        host.Mount(new BottomSheet
        {
            DefaultOpen = true,
            Title = "Share",
            Children = [new Div { Style = "height: 260px;", Children = ["Sheet body"] }],
        });
        Run(host, 120);
        var sheet = host.FindBySlot("arc-bottom-sheet")!;
        var backdrop = host.FindBySlot("arc-bottom-sheet-backdrop")!;
        float rest = sheet.GetBoundingClientRect().Top;

        var grab = host.FindBySlot("arc-bottom-sheet-handle")!.GetBoundingClientRect().Center;
        host.PointerDown(grab);
        for (int i = 1; i <= 6; i++)
        {
            host.PointerMove(new Point(grab.X, grab.Y + distance * i / 6f));
            Run(host, 4);
        }
        Run(host, 20); // hold still, so the release is not a flick
        Assert.Equal(rest + distance, sheet.GetBoundingClientRect().Top, 1f);
        Assert.NotNull(backdrop.GetStyleOverride("opacity"));

        host.PointerUp(new Point(grab.X, grab.Y + distance));
        Run(host, 150);

        Assert.Same(sheet, host.FindBySlot("arc-bottom-sheet"));
        Assert.Equal(rest, sheet.GetBoundingClientRect().Top, 0.5f);
        Assert.Null(backdrop.GetStyleOverride("opacity"));
        Assert.DoesNotContain("opacity", backdrop.GetAttribute("style") ?? "", StringComparison.Ordinal);
    }

    private static void Run(ArcTestHost host, int frames)
    {
        host.Frame();
        for (int i = 0; i < frames; i++) host.AdvanceClock(16);
    }
}
