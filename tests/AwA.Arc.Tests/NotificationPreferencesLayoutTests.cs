using AwA.Arc.Blocks;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Regression tests for https://github.com/AwAUI/AwA.Arc/issues/14:
/// NotificationPreferences inside a vertical flex container collapses the channel matrix
/// to height ~2 and pointer clicks do not toggle cells.
/// </summary>
[Collection("ArcTheme")]
public sealed class NotificationPreferencesLayoutTests
{
    [Theory]
    [InlineData(820f)]
    [InlineData(1440f)]
    public void Matrix_HasVisibleHeight_AndClickTogglesCell(float width)
    {
        ArcBlocksCoreControls.Register();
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
}
