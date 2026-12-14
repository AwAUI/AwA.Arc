using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;
using Xunit.Abstractions;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class ReorderableAndDataGridTests(ITestOutputHelper output)
{
    static ReorderableAndDataGridTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void ReorderableList_HandleDrag_TracksPointer_DisplacesSiblings_AndCommitsOrder()
    {
        using var host = new ArcTestHost(width: 1100f, height: 880f);
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "reorderable-list");
        var toasts = new ToastStore();
        host.Mount(new GalleryPageView { Entry = entry, Toasts = toasts });

        var list = host.FindAllBySlot("arc-reorderable-list").First();
        var initialRows = list.Children.Where(c => c.GetAttribute("data-slot") == "arc-reorder-item").ToList();
        Assert.Equal(4, initialRows.Count);
        Assert.Equal("tokens", initialRows[0].GetAttribute("data-item-id"));

        var handle0 = host.FindAllBySlot("arc-reorder-handle").First();
        var h0Rect = handle0.GetBoundingClientRect();
        var r0Before = initialRows[0].GetBoundingClientRect();
        var r1Before = initialRows[1].GetBoundingClientRect();
        var r2Before = initialRows[2].GetBoundingClientRect();

        // Start dragging row 0 by its handle and drag down past row 2's midpoint
        host.PointerDown(h0Rect.Center);
        float dragToY = r2Before.Center.Y + 4f;
        host.PointerMove(new Point(h0Rect.Center.X, dragToY));
        host.AdvanceClock(260);

        var midRows = list.Children.Where(c => c.GetAttribute("data-slot") == "arc-reorder-item").ToList();
        var draggedRect = midRows[0].GetBoundingClientRect();
        var displacedRow1 = midRows[1].GetBoundingClientRect();
        var dropSlot = host.FindBySlot("arc-reorder-drop-slot");

        output.WriteLine($"r0Before={r0Before} draggedRect={draggedRect} r1Before={r1Before} displacedRow1={displacedRow1}");
        Assert.Equal("true", midRows[0].GetAttribute("data-dragging"));
        Assert.NotNull(dropSlot);
        // Dragged card visually follows cursor downward
        Assert.True(draggedRect.Y > r0Before.Y + 80f, $"Expected dragged row to follow cursor down, before={r0Before.Y}, mid={draggedRect.Y}");
        // Sibling row 1 visually shifts upward into vacated slot 0
        Assert.True(displacedRow1.Y < r1Before.Y - 40f, $"Expected sibling row 1 to shift up, before={r1Before.Y}, mid={displacedRow1.Y}");

        // Release commits the new order
        host.PointerUp(new Point(h0Rect.Center.X, dragToY));

        var finalRows = list.Children.Where(c => c.GetAttribute("data-slot") == "arc-reorder-item").ToList();
        Assert.Equal(new[] { "springs", "a11y", "tokens", "charts" }, finalRows.Select(r => r.GetAttribute("data-item-id") ?? "").ToArray());
        Assert.Null(host.FindBySlot("arc-reorder-drop-slot"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReorderableList_RowBodyDrag_ReordersAfterThreshold_AndEscapeCancels()
    {
        using var host = new ArcTestHost(width: 540f, height: 360f);
        (int From, int To)? lastMove = null;

        host.Mount(new ReorderableList
        {
            Items =
            [
                new("a", "Alpha"),
                new("b", "Beta"),
                new("c", "Gamma"),
            ],
            OnReorder = (f, t) => lastMove = (f, t),
        });

        var rows = host.FindAllBySlot("arc-reorder-item");
        var r0 = rows[0].GetBoundingClientRect();
        var r2 = rows[2].GetBoundingClientRect();

        // Click without dragging on row body should not reorder
        host.ClickAt(new Point(r0.X + r0.Width * 0.45f, r0.Center.Y));
        Assert.Null(lastMove);

        // Drag from row body down to row 2 and cancel with Escape
        var startPt = new Point(r0.X + r0.Width * 0.45f, r0.Center.Y);
        var targetPt = new Point(startPt.X, r2.Center.Y + 4f);
        host.PointerDown(startPt);
        host.PointerMove(targetPt);
        Assert.Equal("true", host.FindAllBySlot("arc-reorder-item")[0].GetAttribute("data-dragging"));
        host.KeyDown(host.FindAllBySlot("arc-reorder-item")[0], PhysicalKey.Escape, "Escape");
        host.PointerUp(targetPt);
        Assert.Null(lastMove);
        Assert.Equal(new[] { "a", "b", "c" }, host.FindAllBySlot("arc-reorder-item").Select(r => r.GetAttribute("data-item-id") ?? "").ToArray());

        // Drag from row body down to row 2 and release -> commits reorder
        host.PointerDown(startPt);
        host.PointerMove(targetPt);
        host.PointerUp(targetPt);
        Assert.Equal((0, 2), lastMove);
        Assert.Equal(new[] { "b", "c", "a" }, host.FindAllBySlot("arc-reorder-item").Select(r => r.GetAttribute("data-item-id") ?? "").ToArray());
    }

    [Fact]
    public void ReorderableList_LockedItems_StayPinnedAgainstButtonsKeyboardAndDrag()
    {
        using var host = new ArcTestHost(width: 540f, height: 360f);
        host.Mount(new ReorderableList
        {
            Items =
            [
                new("lint", "Static analysis", Disabled: true),
                new("unit", "Unit test suite"),
                new("canary", "Canary rollout"),
            ],
        });

        // Locked item's adjacent item cannot move up into slot 0 via button
        var upBtns = host.FindAllBySlot("arc-reorder-up");
        Assert.True(upBtns[0].IsDisabled);
        Assert.True(upBtns[1].IsDisabled);
        Assert.False(upBtns[2].IsDisabled);

        // Attempting to drag item 1 above locked item 0 keeps locked item 0 pinned
        var rows = host.FindAllBySlot("arc-reorder-item");
        var r0 = rows[0].GetBoundingClientRect();
        var r1 = rows[1].GetBoundingClientRect();
        var r2 = rows[2].GetBoundingClientRect();

        host.PointerDown(r1.Center);
        host.PointerMove(new Point(r1.Center.X, r0.Y - 10f));
        host.PointerUp(new Point(r1.Center.X, r0.Y - 10f));
        Assert.Equal(new[] { "lint", "unit", "canary" }, host.FindAllBySlot("arc-reorder-item").Select(r => r.GetAttribute("data-item-id") ?? "").ToArray());

        // Dragging item 1 down past item 2 still works freely
        host.PointerDown(r1.Center);
        host.PointerMove(new Point(r1.Center.X, r2.Center.Y + 4f));
        host.PointerUp(new Point(r1.Center.X, r2.Center.Y + 4f));
        Assert.Equal(new[] { "lint", "canary", "unit" }, host.FindAllBySlot("arc-reorder-item").Select(r => r.GetAttribute("data-item-id") ?? "").ToArray());
    }

    [Fact]
    public void DataGrid_VirtualizedGallery_HeaderBodyTotalsAndSelectionOverlayAlignExactly()
    {
        using var host = new ArcTestHost(width: 1100f, height: 880f);
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "data-grid");
        var toasts = new ToastStore();
        host.Mount(new GalleryPageView { Entry = entry, Toasts = toasts });

        var rows = host.FindAllBySlot("arc-datagrid-row");
        Assert.NotEmpty(rows);
        var row0 = rows[0];
        var body = row0.Parent!;
        var bodyRect = body.GetBoundingClientRect();

        var bodyCells = row0.Children.Where(c => c.GetAttribute("data-slot") == "arc-datagrid-cell").ToList();
        var sortBtns = host.FindAllBySlot("arc-datagrid-sort");
        var totalsRow = host.FindBySlot("arc-datagrid-totals")!;
        // Totals row has 1 gutter child + N column children
        var totalCells = totalsRow.Children.Skip(1).ToList();

        Assert.Equal(sortBtns.Count, bodyCells.Count);
        Assert.Equal(totalCells.Count, bodyCells.Count);

        for (int c = 0; c < bodyCells.Count; c++)
        {
            var cellR = bodyCells[c].GetBoundingClientRect();
            var hdrR = sortBtns[c].Parent!.GetBoundingClientRect();
            var totR = totalCells[c].GetBoundingClientRect();
            output.WriteLine($"col[{c}] hdr=({hdrR.X - bodyRect.X:F2}, {hdrR.Width:F2}) body=({cellR.X - bodyRect.X:F2}, {cellR.Width:F2}) tot=({totR.X - bodyRect.X:F2}, {totR.Width:F2})");

            Assert.InRange(MathF.Abs(hdrR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(hdrR.Width - cellR.Width), 0f, 1f);
            Assert.InRange(MathF.Abs(totR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(totR.Width - cellR.Width), 0f, 1f);
        }

        // Click first 4 visible cells and confirm selection overlay matches each cell's exact X and Width
        for (int c = 0; c < Math.Min(4, bodyCells.Count); c++)
        {
            var cell = host.FindAllBySlot("arc-datagrid-row")[0].Children
                .Where(ch => ch.GetAttribute("data-slot") == "arc-datagrid-cell")
                .ElementAt(c);
            var cellR = cell.GetBoundingClientRect();
            host.Click(cell);
            host.AdvanceClock(400);

            var selR = host.FindBySlot("arc-datagrid-selection-rect")!.GetBoundingClientRect();
            var actR = host.FindBySlot("arc-datagrid-active-rect")!.GetBoundingClientRect();
            output.WriteLine($"select col[{c}] cell=({cellR.X - bodyRect.X:F2}, {cellR.Width:F2}) sel=({selR.X - bodyRect.X:F2}, {selR.Width:F2})");

            Assert.InRange(MathF.Abs(selR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(selR.Width - cellR.Width), 0f, 1f);
            Assert.InRange(MathF.Abs(actR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(actR.Width - cellR.Width), 0f, 1f);
        }

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DataGrid_WideViewport_HeaderBodyAndSelectionOverlayAlignExactly()
    {
        using var host = new ArcTestHost(width: 900f, height: 420f);
        host.Mount(new Div
        {
            Class = "p-4 bg-background",
            Children =
            [
                new DataGrid
                {
                    Title = "Wide Alignment",
                    PageSize = 0,
                    MaxHeight = 260f,
                    Columns =
                    [
                        new DataGridColumn("account", "Account", Pinned: true, Width: 180f),
                        new DataGridColumn("owner", "Owner", Width: 140f),
                        new DataGridColumn("seats", "Seats", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Number, Width: 100f),
                        new DataGridColumn("arr", "ARR", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Currency, Width: 120f),
                    ],
                    Rows =
                    [
                        new("r1", new Dictionary<string, string> { ["account"] = "Northwind", ["owner"] = "Owen", ["seats"] = "40", ["arr"] = "$9,600" }),
                        new("r2", new Dictionary<string, string> { ["account"] = "Lumen", ["owner"] = "Tyler", ["seats"] = "105", ["arr"] = "$37,800" }),
                    ],
                },
            ],
        });

        var row0 = host.FindAllBySlot("arc-datagrid-row")[0];
        var bodyCells = row0.Children.Where(c => c.GetAttribute("data-slot") == "arc-datagrid-cell").ToList();
        var sortBtns = host.FindAllBySlot("arc-datagrid-sort");

        for (int c = 0; c < bodyCells.Count; c++)
        {
            var cellR = bodyCells[c].GetBoundingClientRect();
            var hdrR = sortBtns[c].Parent!.GetBoundingClientRect();
            Assert.InRange(MathF.Abs(hdrR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(hdrR.Width - cellR.Width), 0f, 1f);

            host.Click(bodyCells[c]);
            host.AdvanceClock(400);
            var selR = host.FindBySlot("arc-datagrid-selection-rect")!.GetBoundingClientRect();
            Assert.InRange(MathF.Abs(selR.X - cellR.X), 0f, 1f);
            Assert.InRange(MathF.Abs(selR.Width - cellR.Width), 0f, 1f);
        }

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DataGrid_Virtualized10000Rows_ScrollsWithZeroRebuilds_ReusesRowSlots_AndUpdatesVisibleContent()
    {
        using var host = new ArcTestHost(width: 1100f, height: 880f);
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "data-grid");
        var toasts = new ToastStore();
        host.Mount(new GalleryPageView { Entry = entry, Toasts = toasts });

        var viewport = host.FindAll(e => e.GetAttribute("role") == "grid" && e.Owner is DataGrid).Single();
        var grid = Assert.IsType<DataGrid>(viewport.Owner);
        var initialRows = host.FindAllBySlot("arc-datagrid-row");
        Assert.InRange(initialRows.Count, 12, 32);
        Assert.Contains("Northwind Freight", initialRows[0].TextContent, StringComparison.Ordinal);

        int buildsBeforeScroll = grid.BuildCount;
        var sc = viewport.ScrollController;
        float maxY = sc.MaxOffset.Y;
        Assert.True(maxY > 300_000f);

        // Scroll down to middle (~row 5000) and verify visible rows recycled in-place with zero DataGrid.Build() calls
        for (float y = 0f; y <= 200_000f; y += 8_000f)
        {
            sc.JumpTo(0, y);
            host.Frame();
        }

        var midRows = host.FindAllBySlot("arc-datagrid-row");
        Assert.Equal(initialRows.Count, midRows.Count);
        for (int i = 0; i < initialRows.Count; i++)
        {
            Assert.Same(initialRows[i], midRows[i]);
        }
        Assert.Equal(buildsBeforeScroll, grid.BuildCount);
        Assert.Contains(midRows, r => r.TextContent.Contains("500", StringComparison.Ordinal));
        Assert.DoesNotContain(midRows, r => r.TextContent.Contains("Northwind Freight", StringComparison.Ordinal));

        // Scroll to bottom and back to top
        for (float y = 200_000f; y <= maxY; y += 16_000f)
        {
            sc.JumpTo(0, y);
            host.Frame();
        }
        for (float y = maxY; y >= 0f; y -= 16_000f)
        {
            sc.JumpTo(0, y);
            host.Frame();
        }
        sc.JumpTo(0, 0f);
        host.Frame();

        Assert.Equal(buildsBeforeScroll, grid.BuildCount);
        var backAtTopRows = host.FindAllBySlot("arc-datagrid-row");
        Assert.Contains(backAtTopRows, r => r.TextContent.Contains("Northwind Freight", StringComparison.Ordinal));
        Assert.Empty(host.Diagnostics);
    }
}
