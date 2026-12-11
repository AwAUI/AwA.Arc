using System;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class ProductListingFidelityTests
{
    [Fact]
    public void Dataset_Navigation_StatusTabs_Filters_Sort_And_Views_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        ProductListing? screen = null;

        host.Mount(new ProductListing
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-product-listing"));
        Assert.Equal("Oakmere", screen!.StoreName);
        Assert.Equal(14, screen.Products.Count);
        Assert.Equal(14, screen.VisibleProducts.Count);
        Assert.Equal("products", screen.ActiveNav);
        Assert.Equal("all", screen.ActiveStatusTab);
        Assert.Equal("grid", screen.ActiveViewMode);
        Assert.False(screen.IsAnimationLoopActive);

        // Verify key official Oakmere SKUs are present
        Assert.Contains(screen.Products, p => p.Name == "Woven lounge chair" && p.Sku == "OM-SEA-014");
        Assert.Contains(screen.Products, p => p.Name == "Dome table lamp" && p.Sku == "OM-LIG-003");
        Assert.Contains(screen.Products, p => p.Name == "Fringed linen throw" && p.CompareAt == 110);
        Assert.Contains(screen.Products, p => p.Name == "Speckled cups, pair" && ProductListing.TotalStock(p) == 0);
        Assert.Contains(screen.Products, p => p.Name == "Cream boucle sofa" && p.Status == "draft");
        Assert.Contains(screen.Products, p => p.Name == "Wine carafe" && p.Status == "archived");

        // Single retained DrawingSurface renders the catalog
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);

        int buildsBefore = screen.BuildCount;
        Assert.Equal(1, buildsBefore);

        // Zero idle animation ticks at rest
        int idleTicks = screen.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, screen.FrameTickCount);
        Assert.False(screen.IsAnimationLoopActive);

        // 1. Status tabs (Active=12, Drafts=1, Low stock=6, Archived=1, All=14)
        var activeTab = host.FindAll(static e => string.Equals(e.GetAttribute("data-status-tab"), "active", StringComparison.Ordinal)).Single();
        host.Click(activeTab);
        Assert.Equal("active", screen.ActiveStatusTab);
        Assert.Equal(12, screen.VisibleProducts.Count);
        Assert.All(screen.VisibleProducts, p => Assert.Equal("active", p.Status));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var draftTab = host.FindAll(static e => string.Equals(e.GetAttribute("data-status-tab"), "draft", StringComparison.Ordinal)).Single();
        host.Click(draftTab);
        Assert.Single(screen.VisibleProducts);
        Assert.Equal("p-sofa", screen.VisibleProducts[0].Id);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var lowTab = host.FindAll(static e => string.Equals(e.GetAttribute("data-status-tab"), "low", StringComparison.Ordinal)).Single();
        host.Click(lowTab);
        Assert.Equal(6, screen.VisibleProducts.Count);
        Assert.All(screen.VisibleProducts, p => Assert.True(p.Status != "archived" && ProductListing.StockState(p) != "ok"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var allTab = host.FindAll(static e => string.Equals(e.GetAttribute("data-status-tab"), "all", StringComparison.Ordinal)).Single();
        host.Click(allTab);
        Assert.Equal(14, screen.VisibleProducts.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Sidebar Sales Channels & Inventory & Other sections
        var igChannel = host.FindAll(static e => string.Equals(e.GetAttribute("data-channel-id"), "instagram", StringComparison.Ordinal)).Single();
        host.Click(igChannel);
        Assert.Equal("ch:instagram", screen.ActiveNav);
        Assert.NotEmpty(screen.VisibleProducts);
        Assert.All(screen.VisibleProducts, p => Assert.Contains("instagram", p.Channels));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Toggle same channel returns to Products
        igChannel = host.FindAll(static e => string.Equals(e.GetAttribute("data-channel-id"), "instagram", StringComparison.Ordinal)).Single();
        host.Click(igChannel);
        Assert.Equal("products", screen.ActiveNav);
        Assert.Equal(14, screen.VisibleProducts.Count);

        // Inventory nav switches to List view + lowest stock sort
        var invNav = host.FindAll(static e => string.Equals(e.GetAttribute("data-nav-id"), "inventory", StringComparison.Ordinal)).Single();
        host.Click(invNav);
        Assert.Equal("inventory", screen.ActiveNav);
        Assert.Equal("list", screen.ActiveViewMode);
        Assert.Equal("stock-asc", screen.SortBy);
        Assert.Equal(0, ProductListing.TotalStock(screen.VisibleProducts[0]));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Orders secondary section + "Go to products" button
        var ordersNav = host.FindAll(static e => string.Equals(e.GetAttribute("data-nav-id"), "orders", StringComparison.Ordinal)).Single();
        host.Click(ordersNav);
        Assert.Equal("orders", screen.ActiveNav);
        var goProducts = host.FindBySlot("arc-plp-go-products");
        Assert.NotNull(goProducts);
        host.Click(goProducts!);
        Assert.Equal("products", screen.ActiveNav);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Search + Collection / Color / Size / Price Filters + Clear
        screen.SetSearchQuery("carafe");
        host.Frame();
        Assert.Equal(2, screen.VisibleProducts.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        screen.SetSearchQuery("");
        var colTrigger = host.FindBySlot("arc-plp-filter-collection");
        Assert.NotNull(colTrigger);
        host.Click(colTrigger!);
        var lightingFacet = host.FindAll(static e => string.Equals(e.GetAttribute("data-facet"), "cat-Lighting", StringComparison.Ordinal)).Single();
        host.Click(lightingFacet);
        Assert.Equal(3, screen.VisibleProducts.Count);
        Assert.All(screen.VisibleProducts, p => Assert.Equal("Lighting", p.Category));

        screen.ToggleColorFilter("clay");
        host.Frame();
        Assert.Single(screen.VisibleProducts);
        Assert.Equal("p-ceramic", screen.VisibleProducts[0].Id);

        var clearBtn = host.FindBySlot("arc-plp-filter-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn!);
        Assert.False(screen.HasActiveFilters);
        Assert.Equal(14, screen.VisibleProducts.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Sorting & Grid/List toggle
        screen.SetSort("price-desc");
        host.Frame();
        Assert.Equal("p-sofa", screen.VisibleProducts[0].Id);

        screen.SetSort("best-selling");
        host.Frame();
        Assert.Equal("p-cups", screen.VisibleProducts[0].Id);

        screen.SetSort("featured");
        screen.SetViewMode("grid");
        host.Frame();
        Assert.Equal("p-lounge", screen.VisibleProducts[0].Id);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void SurfaceSelection_BulkActions_Undo_AddProduct_And_ExportCsv_WorkWithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        ProductListing? screen = null;

        host.Mount(new ProductListing
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        // Click selection checkbox directly on DrawingSurface for p-lounge and p-lamp
        Assert.True(screen.TryGetCheckboxRect("p-lounge", out var chk1));
        host.ClickPoint(new Point(surfRect.X + chk1.Center.X, surfRect.Y + chk1.Center.Y));
        Assert.Contains("p-lounge", screen.SelectedProductIds);
        Assert.NotNull(host.FindBySlot("arc-plp-bulk-bar"));

        Assert.True(screen.TryGetCheckboxRect("p-lamp", out var chk2));
        host.ClickPoint(new Point(surfRect.X + chk2.Center.X, surfRect.Y + chk2.Center.Y));
        Assert.Equal(2, screen.SelectedProductIds.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Click bulk Archive -> archives both and shows Undo toast
        var archiveBtn = host.FindBySlot("arc-plp-bulk-archive");
        Assert.NotNull(archiveBtn);
        host.Click(archiveBtn!);
        Assert.Empty(screen.SelectedProductIds);
        Assert.Equal("archived", screen.Products.First(p => p.Id == "p-lounge").Status);
        Assert.Equal("archived", screen.Products.First(p => p.Id == "p-lamp").Status);
        Assert.NotNull(host.FindBySlot("arc-plp-toast"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Click Undo -> restores both back to active
        var undoBtn = host.FindBySlot("arc-plp-toast-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        Assert.Equal("active", screen.Products.First(p => p.Id == "p-lounge").Status);
        Assert.Equal("active", screen.Products.First(p => p.Id == "p-lamp").Status);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Add product -> creates Untitled product draft, opens inspector, Undo removes it
        var addBtn = host.FindBySlot("arc-plp-add");
        Assert.NotNull(addBtn);
        host.Click(addBtn!);
        Assert.Equal(15, screen.Products.Count);
        Assert.True(screen.IsInspectorOpen);
        Assert.Equal("Untitled product", screen.Products.Last().Name);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var undoAdd = host.FindBySlot("arc-plp-toast-undo");
        Assert.NotNull(undoAdd);
        host.Click(undoAdd!);
        Assert.Equal(14, screen.Products.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Export CSV button
        var exportBtn = host.FindBySlot("arc-plp-export");
        Assert.NotNull(exportBtn);
        host.Click(exportBtn!);
        Assert.Contains("Woven lounge chair", screen.LastExportCsv, StringComparison.Ordinal);
        Assert.Contains("OM-SEA-014", screen.LastExportCsv, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void InspectorDrawer_Edits_Steppers_Channels_Keyboard_And_ListDragReorder_WorkWithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        ProductListing? screen = null;

        host.Mount(new ProductListing
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        // Click Fringed linen throw card on DrawingSurface -> opens Inspector drawer
        Assert.True(screen.TryGetItemRect("p-throw", out var throwRect));
        host.ClickPoint(new Point(surfRect.X + throwRect.Center.X, surfRect.Y + throwRect.Center.Y));
        Assert.True(screen.IsInspectorOpen);
        Assert.Equal("p-throw", screen.InspectedProductId);
        Assert.NotNull(host.FindBySlot("arc-plp-inspector"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Increment Size M stock via stepper button inside Inspector
        int stockMBefore = screen.Products.First(p => p.Id == "p-throw").Stock["M"];
        var incM = host.FindBySlot("arc-plp-stock-inc-M");
        Assert.NotNull(incM);
        host.Click(incM!);
        Assert.Equal(stockMBefore + 1, screen.Products.First(p => p.Id == "p-throw").Stock["M"]);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Toggle Amazon channel switch inside Inspector
        Assert.DoesNotContain("amazon", screen.Products.First(p => p.Id == "p-throw").Channels);
        var amazonSwitch = host.FindAll(static e => string.Equals(e.GetAttribute("data-channel-switch"), "amazon", StringComparison.Ordinal)).Single();
        host.Click(amazonSwitch);
        Assert.Contains("amazon", screen.Products.First(p => p.Id == "p-throw").Channels);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Click a Daily sales bar & switch gallery thumb
        var dayBar = host.FindAll(static e => string.Equals(e.GetAttribute("data-sales-day"), "11", StringComparison.Ordinal)).Single();
        host.Click(dayBar);
        var roomThumb = host.FindAll(static e => string.Equals(e.GetAttribute("data-gallery-thumb"), "1", StringComparison.Ordinal)).Single();
        host.Click(roomThumb);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Next product via inspector header button & Escape on surface closes inspector
        var nextBtn = host.FindBySlot("arc-plp-inspector-next");
        Assert.NotNull(nextBtn);
        host.Click(nextBtn!);
        Assert.Equal("p-carafe", screen.InspectedProductId);

        surface.Focus();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Escape, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        Assert.False(screen.IsInspectorOpen);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Switch to List view (Featured sort) and drag row 0 (p-lounge) below row 2 (p-throw) via handle
        screen.SetViewMode("list");
        host.Frame();
        Assert.Equal("p-lounge", screen.VisibleProducts[0].Id);
        Assert.True(screen.TryGetDragHandleRect("p-lounge", out var handleRect));
        Assert.True(screen.TryGetItemRect("p-throw", out var targetRowRect));

        var startPt = new Point(surfRect.X + handleRect.Center.X, surfRect.Y + handleRect.Center.Y);
        var midPt = new Point(startPt.X, startPt.Y + 24f);
        var endPt = new Point(startPt.X, surfRect.Y + targetRowRect.Center.Y + 12f);

        var t = TimeSpan.FromMilliseconds(32);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, startPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, startPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.False(screen.IsDraggingRow);

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, midPt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.True(screen.IsDraggingRow);

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, endPt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, endPt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
        Assert.True(screen.IsAnimationLoopActive);

        for (int i = 0; i < 80; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.False(screen.IsDraggingRow);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.NotEqual("p-lounge", screen.VisibleProducts[0].Id);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Zero idle ticks after spring settles
        int settledTicks = screen.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(settledTicks, screen.FrameTickCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_AndOptionalSnapshotsExport()
    {
        // Wide Light
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            host.Mount(new ProductListing { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }

        // Wide Dark
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new ProductListing { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        // Narrow Light (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            host.Mount(new ProductListing { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820 — full 4-column studio grid + Oakmere sidebar)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProductListing { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "plp_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820 — with Product Inspector open on Fringed linen throw)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                ProductListing? plp = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProductListing { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => plp = s }],
                });
                plp!.OpenProduct("p-throw");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "plp_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840 — 2-column responsive catalog)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new ProductListing { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "plp_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }
}
