using AwA.Arc.Blocks;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Regression tests for https://github.com/AwAUI/AwA.Arc/issues/14:
/// NotificationPreferences inside a vertical flex container collapses the channel matrix
/// to height ~2 and pointer clicks do not toggle cells. Also covers the container-query
/// cascade ordering: base package stylesheets must register before the blocks sheets so
/// the wide-layout @[880px] row direction actually applies.
/// </summary>
[Collection("ArcTheme")]
public sealed class NotificationPreferencesLayoutTests
{
    [Theory]
    [InlineData(820f)]
    [InlineData(1440f)]
    public void Matrix_HasVisibleHeight_AndClickTogglesCell(float width)
    {
        ArcBlocksAppControls.Register();
        using var host = new ArcTestHost(width, 1000f);
        int saves = 0;
        host.Mount(new Div
        {
            Class = "flex w-full flex-col",
            Children = [new NotificationPreferences
            {
                OnChange = _ => { saves++; return Task.CompletedTask; }
            }],
        });
        host.AdvanceClock(500);

        var grid = host.FindBySlot("arc-notif-matrix");
        Assert.NotNull(grid);
        var rect = grid!.GetBoundingClientRect();
        Assert.True(rect.Height > 100f, $"Matrix height should be substantial at width {width}, got {rect.Height}.");

        var cell = host.FindBySlot("arc-notif-cell");
        Assert.NotNull(cell);
        var before = cell!.GetAttribute("aria-checked");
        host.Click(cell);
        host.AdvanceClock(500);
        var after = host.FindBySlot("arc-notif-cell")!.GetAttribute("aria-checked");
        Assert.Equal("true", before);
        Assert.Equal("false", after);
        Assert.Equal(1, saves);
    }

    [Fact]
    public void NarrowLayout_StacksPreviewBelowMatrix()
    {
        ArcBlocksAppControls.Register();
        using var host = new ArcTestHost(820f, 1000f);
        host.Mount(new Div
        {
            Class = "flex w-full flex-col",
            Children = [new NotificationPreferences()],
        });
        host.AdvanceClock(500);

        var matrix = host.FindBySlot("arc-notif-matrix")!.GetBoundingClientRect();
        var preview = host.FindBySlot("arc-notif-preview")!.GetBoundingClientRect();
        Assert.True(preview.Y >= matrix.Y + matrix.Height - 1f,
            $"Narrow layout should stack preview below matrix, matrix={matrix}, preview={preview}.");
    }

    [Fact]
    public void WideLayout_ContainerQuery_SwitchesToRow_PlacingPreviewBesideMatrix()
    {
        // The blocks stylesheet registers after the base packages (chained registration), so the
        // plain .flex-col utility cannot override the @[880px]:flex-row container variant.
        ArcBlocksAppControls.Register();
        using var host = new ArcTestHost(1440f, 1000f);
        host.Mount(new Div
        {
            Class = "flex w-full flex-col",
            Children = [new NotificationPreferences()],
        });
        host.AdvanceClock(500);

        var matrix = host.FindBySlot("arc-notif-matrix")!.GetBoundingClientRect();
        var preview = host.FindBySlot("arc-notif-preview")!.GetBoundingClientRect();
        Assert.True(Math.Abs(preview.Y - matrix.Y) < 40f,
            $"Wide layout should place preview beside the matrix in one row, matrix={matrix}, preview={preview}.");
        Assert.True(preview.X > matrix.X + 100f,
            $"Wide layout should place preview to the right of the matrix, matrix={matrix}, preview={preview}.");
    }
}
