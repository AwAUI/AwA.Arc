using AwA.Arc.Blocks;
using AwA.Arc.Reporting;
using AwA.Arc.Spreadsheet;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Regression tests for https://github.com/AwAUI/AwA.Arc/issues/14:
/// NotificationPreferences inside a vertical flex container collapses the channel matrix
/// to height ~2 and pointer clicks do not toggle cells. Also covers the container-query
/// cascade when optional packages register after the blocks stylesheet.
/// </summary>
[Collection("ArcTheme")]
public sealed class NotificationPreferencesLayoutTests
{
    private static void RegisterStyles()
    {
        ArcBlocksAppControls.Register();
        // Reproduce applications that load plain utilities after the container variants.
        ArcReportingControls.Register();
        ArcSpreadsheetControls.Register();
    }

    [Theory]
    [InlineData(820f)]
    [InlineData(1440f)]
    public void Matrix_HasVisibleHeight_AndPointerAndKeyboardEachSaveOnce(float width)
    {
        RegisterStyles();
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

        host.KeyDown(host.FindBySlot("arc-notif-cell")!, " ");
        host.AdvanceClock(500);
        Assert.Equal(before, host.FindBySlot("arc-notif-cell")!.GetAttribute("aria-checked"));
        Assert.Equal(2, saves);
    }

    [Theory]
    [InlineData(520f, 13f)]
    [InlineData(820f, 21f)]
    public void NarrowLayout_StacksPreviewBelowMatrix(float width, float inset)
    {
        RegisterStyles();
        using var host = new ArcTestHost(width, 1000f);
        host.Mount(new Div
        {
            Class = "flex w-full flex-col",
            Children = [new NotificationPreferences()],
        });
        host.AdvanceClock(500);

        var matrix = host.FindBySlot("arc-notif-matrix")!.GetBoundingClientRect();
        var preview = host.FindBySlot("arc-notif-preview")!.GetBoundingClientRect();
        // One pixel of border plus 12px compact or 20px regular padding.
        Assert.InRange(matrix.X, inset - 1f, inset + 1f);
        Assert.InRange(preview.Width, matrix.Width - 1f, matrix.Width + 1f);
        Assert.True(preview.Y >= matrix.Y + matrix.Height - 1f,
            $"Narrow layout should stack preview below matrix, matrix={matrix}, preview={preview}.");
    }

    [Fact]
    public void WideLayout_ContainerQuery_SwitchesToRow_PlacingPreviewBesideMatrix()
    {
        RegisterStyles();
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
        Assert.InRange(preview.Width, 319f, 321f);
        Assert.True(preview.X >= matrix.X + matrix.Width - 1f,
            $"Wide layout should place preview to the right of the matrix, matrix={matrix}, preview={preview}.");
    }
}
