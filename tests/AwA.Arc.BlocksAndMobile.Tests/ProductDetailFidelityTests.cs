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
public sealed class ProductDetailFidelityTests
{
    [Fact]
    public void OfficialDataset_Calculations_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(3, ProductDetail.DefaultFinishes.Count);
        Assert.Equal("clay", ProductDetail.DefaultFinishes[0].Id);
        Assert.Equal("#b56a4c", ProductDetail.DefaultFinishes[0].SwatchHex);
        Assert.Equal("oat", ProductDetail.DefaultFinishes[1].Id);
        Assert.Equal("#d8cbb3", ProductDetail.DefaultFinishes[1].SwatchHex);
        Assert.Equal("charcoal", ProductDetail.DefaultFinishes[2].Id);
        Assert.Equal("#3b3a38", ProductDetail.DefaultFinishes[2].SwatchHex);
        Assert.All(ProductDetail.DefaultFinishes, f => Assert.Equal(4, f.Images.Count));

        Assert.Equal(2, ProductDetail.DefaultSizes.Count);
        Assert.Equal(180, ProductDetail.DefaultSizes[0].Price);
        Assert.Equal("38 cm tall", ProductDetail.DefaultSizes[0].Note);
        Assert.Equal(240, ProductDetail.DefaultSizes[1].Price);
        Assert.Equal("52 cm tall", ProductDetail.DefaultSizes[1].Note);
        Assert.Contains("charcoal", ProductDetail.DefaultSizes[1].SoldOutIn!);

        Assert.Equal(4.7, ProductDetail.DefaultRating);
        Assert.Equal(128, ProductDetail.DefaultReviewCount);
        Assert.Equal([98, 20, 6, 3, 1], ProductDetail.DefaultRatingDistribution.ToArray());

        Assert.Equal(3, ProductDetail.DefaultShipping.Count);
        Assert.Equal(3, ProductDetail.DefaultSections.Count);
        Assert.Equal(2, ProductDetail.DefaultLocations.Count);
        Assert.Equal(90, ProductDetail.DefaultDailyUnits.Count);
        Assert.Equal(90, ProductDetail.DefaultDailyViews.Count);
        Assert.Equal(new DateOnly(2026, 11, 11), ProductDetail.AnalyticsLastDay);
        Assert.Equal(5, ProductDetail.DefaultTrafficSources.Count);
        Assert.Equal(6, ProductDetail.DefaultOrders.Count);
        Assert.Equal(4, ProductDetail.DefaultActivity.Count);
        Assert.Equal("T-0193", ProductDetail.DefaultTransfer.Id);
        Assert.Equal(20, ProductDetail.DefaultTransfer.Items.Values.Sum());
        Assert.Equal(5, ProductDetail.DefaultRecentProducts.Count);

        Assert.Equal("$180", ProductDetail.FormatMoney(180));
        Assert.Equal("$15,240", ProductDetail.FormatMoney(15240));
        Assert.Equal("3,412", ProductDetail.FormatInt(3412));
        Assert.Equal("Sofia Ramirez", ProductDetail.FormatPersonName("sofia-ramirez"));
        Assert.Equal("Nov 11", ProductDetail.FormatAnalyticsDay(89, 90));
        Assert.Equal("Wed, Nov 11", ProductDetail.FormatAnalyticsDay(89, 90, includeWeekday: true));

        var sampleVar = new ProductVariantState("oat:large", "oat", "large", 240, null, 88, "FH-LGT-021-OA-L", "5601234567732", true, false);
        Assert.Equal("low", ProductDetail.ComputeStockLevel(1, sampleVar));
        Assert.Equal("Low, 1 left", ProductDetail.FormatStockStatus("low", sampleVar, 1));
        Assert.Equal("out", ProductDetail.ComputeStockLevel(0, sampleVar));
        Assert.Equal("Sold out", ProductDetail.FormatStockStatus("out", sampleVar, 0));
        var backorderVar = sampleVar with { Oversell = true };
        Assert.Equal("low", ProductDetail.ComputeStockLevel(0, backorderVar));
        Assert.Equal("Backorder", ProductDetail.FormatStockStatus("low", backorderVar, 0));
        var untrackedVar = sampleVar with { Track = false };
        Assert.Equal("in", ProductDetail.ComputeStockLevel(0, untrackedVar));
        Assert.Equal("Not tracked", ProductDetail.FormatStockStatus("in", untrackedVar, 0));
    }

    [Fact]
    public void MerchantWorkspace_Overview_Inventory_Analytics_And_Shortcuts_WithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        ProductDetail? screen = null;

        host.Mount(new ProductDetail
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-product-detail"));
        Assert.Equal("overview", screen!.ActiveView);
        Assert.Equal("clay:small", screen.SelectedVariantKey);
        Assert.Equal(75, screen.TotalOnHand);
        Assert.Equal(9, screen.TotalCommitted);
        Assert.Equal(66, screen.TotalAvailable);
        Assert.Equal(20, screen.TotalIncoming);
        Assert.Equal(2, screen.LowOrOutVariantCount);
        Assert.False(screen.IsDirty);
        Assert.False(screen.IsAnimationLoopActive);

        // Single retained DrawingSurface on Overview tab
        var overviewSurfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(overviewSurfaces);
        var gallerySurface = overviewSurfaces[0];

        // 1. Zero idle timers at rest
        int idleTicks = screen.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, screen.FrameTickCount);
        Assert.False(screen.IsAnimationLoopActive);

        int buildsBefore = screen.BuildCount;

        // 2. Direct pointer hover & click on Overview gallery DrawingSurface -> opens Lightbox, Escape closes
        var gRect = gallerySurface.BoundingRect;
        if (!gRect.IsFinite) gRect = gallerySurface.GetBoundingClientRect();
        var gCenter = new Point(gRect.X + gRect.Width * 0.5f, gRect.Y + gRect.Height * 0.5f);

        int paintsBeforeHover = screen.PaintCount;
        DispatchPointer(host, RawPointerEventType.Move, gCenter, PointerButtons.None, PointerButtons.None);
        host.Frame();
        Assert.True(screen.PaintCount > paintsBeforeHover);

        host.ClickPoint(gCenter);
        Assert.True(screen.IsLightboxOpen);
        Assert.NotNull(host.FindBySlot("arc-pd-lightbox"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var rootEl = host.FindBySlot("arc-screen-product-detail")!;
        rootEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.False(screen.IsLightboxOpen);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Overview media management (select thumb, make cover, add photo, remove photo)
        host.Click(host.FindBySlot("arc-pd-thumb-table-lamp")!);
        Assert.Equal("table-lamp", screen.ActiveOverviewPhotoId);
        SettleClock(host, 60);
        Assert.False(screen.IsAnimationLoopActive);

        host.Click(host.FindBySlot("arc-pd-make-cover")!);
        Assert.Equal("table-lamp", screen.DraftImages[0].Id);
        Assert.True(screen.IsDirty);

        int imgCountBeforeAdd = screen.DraftImages.Count;
        host.Click(host.FindBySlot("arc-pd-add-photo")!);
        Assert.Equal(imgCountBeforeAdd + 1, screen.DraftImages.Count);
        SettleClock(host, 60);

        host.Click(host.FindBySlot("arc-pd-remove-photo")!);
        Assert.Equal(imgCountBeforeAdd, screen.DraftImages.Count);
        SettleClock(host, 60);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Draft edits (title, status, tags, channels) + Save & Discard
        screen.SetProductTitle("Arch stoneware lamp");
        screen.SetProductStatus("draft");
        screen.AddTag("portuguese");
        Assert.Contains("Portuguese", screen.DraftTags);
        Assert.NotNull(host.FindBySlot("arc-pd-channel-tiktok"));
        screen.ToggleChannel("tiktok", true);
        host.Frame();
        Assert.Contains("tiktok", screen.DraftChannels);
        Assert.True(screen.DirtyChangeCount >= 4);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Save via Ctrl+S shortcut
        int actBeforeSave = screen.Activity.Count;
        rootEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.KeyS, "s", KeyModifiers.Control);
        Assert.False(screen.IsDirty);
        Assert.Equal("just now", screen.UpdatedLabel);
        Assert.Equal(actBeforeSave + 1, screen.Activity.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Dirty edit + Discard
        screen.SetProductStatus("active");
        host.Frame();
        Assert.True(screen.IsDirty);
        host.Click(host.FindBySlot("arc-pd-discard")!);
        Assert.False(screen.IsDirty);
        Assert.Equal("draft", screen.DraftStatus);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Low-stock filter, Variant selection, J/K shortcuts, and location stock steppers
        host.Click(host.FindBySlot("arc-pd-low-stock-toggle")!);
        Assert.Null(host.FindBySlot("arc-pd-variant-clay-small"));
        Assert.NotNull(host.FindBySlot("arc-pd-variant-charcoal-large"));

        // oat:large is now row 0 (comfortably visible above fold)
        host.Click(host.FindBySlot("arc-pd-variant-oat-large")!);
        Assert.Equal("oat:large", screen.SelectedVariantKey);

        host.Click(host.FindBySlot("arc-pd-low-stock-toggle")!);
        Assert.NotNull(host.FindBySlot("arc-pd-variant-clay-small"));

        rootEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.KeyJ, "j");
        Assert.Equal("charcoal:small", screen.SelectedVariantKey);
        DispatchKey(host, PhysicalKey.KeyK, "k");
        Assert.Equal("oat:large", screen.SelectedVariantKey);

        int portoBefore = screen.GetLocationStock("oat:large", "porto");
        host.Click(host.FindBySlot("arc-pd-stock-inc-porto")!);
        Assert.Equal(portoBefore + 1, screen.GetLocationStock("oat:large", "porto"));
        Assert.Equal(76, screen.TotalOnHand);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 6. Inventory tab & receiving Transfer T-0193
        host.Click(host.FindBySlot("arc-pd-tab-inventory")!);
        Assert.Equal("inventory", screen.ActiveView);
        Assert.True(screen.IsVariantSoldOut("charcoal:large"));

        host.Click(host.FindBySlot("arc-pd-receive-transfer")!);
        Assert.True(screen.TransferReceived);
        Assert.Equal(0, screen.TotalIncoming);
        Assert.Equal(96, screen.TotalOnHand);
        Assert.False(screen.IsVariantSoldOut("charcoal:large"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 7. Analytics tab: retained DrawingSurface bar chart + pointer hover/click + range/metric switches
        host.Click(host.FindBySlot("arc-pd-tab-analytics")!);
        Assert.Equal("analytics", screen.ActiveView);
        SettleClock(host, 60);
        Assert.False(screen.IsAnimationLoopActive);

        var analyticsSurfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(analyticsSurfaces);
        var chartSurface = analyticsSurfaces[0];

        Assert.True(screen.TryGetAnalyticsBarRect(10, out var barRect));
        var cRect = chartSurface.BoundingRect;
        if (!cRect.IsFinite) cRect = chartSurface.GetBoundingClientRect();
        var barPt = new Point(cRect.X + barRect.X + barRect.Width * 0.5f, cRect.Y + barRect.Y + barRect.Height * 0.5f);

        DispatchPointer(host, RawPointerEventType.Move, barPt, PointerButtons.None, PointerButtons.None);
        host.Frame();
        Assert.Equal(10, screen.HoveredAnalyticsBarIndex);

        screen.SetAnalyticsRange(7);
        screen.SetAnalyticsMetric("units");
        host.Frame();
        SettleClock(host, 60);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(7, screen.AnalyticsRangeDays);
        Assert.Equal("units", screen.AnalyticsMetric);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 8. Sidebar elsewhere navigation & Reset demo data
        host.Click(host.FindBySlot("arc-pd-nav-orders")!);
        Assert.Equal("orders", screen.ActiveNav);
        Assert.NotNull(host.FindBySlot("arc-pd-elsewhere"));
        host.Click(host.FindBySlot("arc-pd-back-to-product")!);
        Assert.Equal("products", screen.ActiveNav);

        host.Click(host.FindBySlot("arc-pd-reset-demo")!);
        Assert.Equal("overview", screen.ActiveView);
        Assert.Equal("Arch ceramic lamp", screen.DraftName);
        Assert.Equal(75, screen.TotalOnHand);
        Assert.False(screen.TransferReceived);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void StorefrontPDP_Finishes_Sizes_CarouselDrag_Wishlist_BagDrawer_Reviews_And_Accordions_WithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        ProductDetail? screen = null;

        host.Mount(new ProductDetail
        {
            DefaultView = "storefront",
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.Equal("storefront", screen!.ActiveView);
        Assert.Equal("clay", screen.StorefrontFinishId);
        Assert.Equal("small", screen.StorefrontSizeId);
        Assert.Equal(0, screen.StorefrontSlideIndex);
        Assert.Equal(0, screen.BagItemCount);
        Assert.False(screen.IsAnimationLoopActive);

        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var sfSurface = surfaces[0];

        int buildsBefore = screen.BuildCount;

        // 1. Direct pointer drag-to-swipe on Storefront carousel DrawingSurface
        var sfRect = sfSurface.BoundingRect;
        if (!sfRect.IsFinite) sfRect = sfSurface.GetBoundingClientRect();
        var startPt = new Point(sfRect.X + sfRect.Width * 0.72f, sfRect.Y + sfRect.Height * 0.5f);
        var dragEndPt = new Point(sfRect.X + sfRect.Width * 0.25f, sfRect.Y + sfRect.Height * 0.5f);

        DispatchPointer(host, RawPointerEventType.Down, startPt, PointerButtons.Left, PointerButtons.Left);
        DispatchPointer(host, RawPointerEventType.Move, dragEndPt, PointerButtons.None, PointerButtons.Left);
        DispatchPointer(host, RawPointerEventType.Up, dragEndPt, PointerButtons.Left, PointerButtons.None);
        host.Frame();
        Assert.Equal(1, screen.StorefrontSlideIndex);
        SettleClock(host, 80);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Thumbnail click & Prev button & Lightbox zoom
        host.Click(host.FindBySlot("arc-pd-sf-thumb-2")!);
        Assert.Equal(2, screen.StorefrontSlideIndex);
        SettleClock(host, 80);

        host.Click(host.FindBySlot("arc-pd-carousel-prev")!);
        Assert.Equal(1, screen.StorefrontSlideIndex);
        SettleClock(host, 80);

        host.Click(host.FindBySlot("arc-pd-zoom-btn")!);
        Assert.True(screen.IsLightboxOpen);
        host.Click(host.FindBySlot("arc-pd-lightbox-close")!);
        Assert.False(screen.IsLightboxOpen);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Finish swatches & Size cards (Charcoal + Large is Sold out -> Notify me flow)
        host.Click(host.FindBySlot("arc-pd-finish-charcoal")!);
        Assert.Equal("charcoal", screen.StorefrontFinishId);
        Assert.Equal(0, screen.StorefrontSlideIndex);
        SettleClock(host, 60);

        host.Click(host.FindBySlot("arc-pd-size-large")!);
        Assert.Equal("large", screen.StorefrontSizeId);
        Assert.Null(host.FindBySlot("arc-pd-add-to-bag"));
        Assert.NotNull(host.FindBySlot("arc-pd-notify-btn"));
        host.Click(host.FindBySlot("arc-pd-notify-btn")!);
        Assert.True(screen.IsVariantNotified("charcoal:large"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Switch to Oat + Large ($240, in stock) -> quantity 2 -> Add to bag
        host.Click(host.FindBySlot("arc-pd-finish-oat")!);
        SettleClock(host, 60);
        host.Click(host.FindBySlot("arc-pd-qty-inc")!);
        Assert.Equal(2, screen.StorefrontQuantity);

        host.Click(host.FindBySlot("arc-pd-add-to-bag")!);
        Assert.Equal(2, screen.BagItemCount);
        Assert.Equal(480, screen.BagSubtotal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Wishlist & Share
        host.Click(host.FindBySlot("arc-pd-wishlist-btn")!);
        Assert.True(screen.IsWishlisted);
        host.Click(host.FindBySlot("arc-pd-share-btn")!);
        Assert.Equal("Product link copied", screen.ToastMessage);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Slide-over Bag Drawer: increment, decrement, checkout
        host.Click(host.FindBySlot("arc-pd-bag-btn")!);
        Assert.True(screen.IsBagOpen);
        Assert.NotNull(host.FindBySlot("arc-pd-bag-drawer"));

        host.Click(host.FindBySlot("arc-pd-bag-inc-oat-large")!);
        Assert.Equal(3, screen.BagItemCount);
        Assert.Equal(720, screen.BagSubtotal);

        host.Click(host.FindBySlot("arc-pd-bag-dec-oat-large")!);
        Assert.Equal(2, screen.BagItemCount);

        host.Click(host.FindBySlot("arc-pd-bag-checkout")!);
        Assert.False(screen.IsBagOpen);
        Assert.Equal(0, screen.BagItemCount);
        Assert.Contains("Order preview placed", screen.ToastMessage!, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Accordions & Review Histogram Filter + Sort
        Assert.True(screen.IsAccordionOpen("details"));
        Assert.False(screen.IsAccordionOpen("care"));
        Assert.NotNull(host.FindBySlot("arc-pd-accordion-care"));
        screen.ToggleAccordion("care");
        host.Frame();
        Assert.True(screen.IsAccordionOpen("care"));

        Assert.NotNull(host.FindBySlot("arc-pd-review-bar-5"));
        screen.SetReviewStarFilter(5);
        host.Frame();
        Assert.Equal(5, screen.ReviewStarFilter);
        screen.SetReviewStarFilter(5);
        host.Frame();
        Assert.Null(screen.ReviewStarFilter);

        // Mobile device preview frame
        screen.SetStorefrontDevice("mobile");
        host.Frame();
        Assert.Equal("mobile", host.FindBySlot("arc-pd-storefront-frame")!.GetAttribute("data-device"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, 60);
        Assert.False(screen.IsAnimationLoopActive);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void ReducedMotion_DarkTheme_NarrowLayout_And_OptionalSnapshots()
    {
        // 1. Reduced motion + Narrow viewport (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            ProductDetail? screen = null;
            host.Mount(new ProductDetail
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = s => screen = s,
            });
            Assert.NotNull(screen);
            int builds = screen!.BuildCount;

            // Transitions snap instantaneously with 0 animation ticks under Reduced motion
            screen.SelectOverviewPhoto("table-lamp");
            screen.SetView("analytics");
            screen.SetView("storefront");
            screen.SelectStorefrontFinish("oat");
            screen.SelectStorefrontSlide(2);
            host.Frame();
            Assert.False(screen.IsAnimationLoopActive);
            Assert.Equal(0, screen.FrameTickCount);
            Assert.Equal(builds, screen.BuildCount);

            // Narrow slide-over sidebar & variant editor drawers toggle cleanly
            host.Click(host.FindBySlot("arc-pd-menu-btn")!);
            Assert.NotNull(host.FindBySlot("arc-pd-sidebar-overlay"));
            screen.SetNarrowSidebarOpen(false);
            host.Frame();

            host.Click(host.FindBySlot("arc-pd-variant-drawer-btn")!);
            Assert.NotNull(host.FindBySlot("arc-pd-variant-overlay"));
            host.Click(host.FindBySlot("arc-pd-variant-close")!);
            Assert.Null(host.FindBySlot("arc-pd-variant-overlay"));
            Assert.Equal(builds, screen.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 3000);
        }

        // 2. Wide Dark theme
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new ProductDetail { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }

        // 3. Optional PNG snapshot export when AWA_SCREEN_SNAPSHOT_DIR is configured
        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // Wide Light (1280x820, default Fernhill Merchant Product Detail Overview workspace)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProductDetail { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "pdp_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Wide Dark (1280x820, Dark theme Storefront PDP for Arch ceramic lamp)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProductDetail { DefaultView = "storefront", MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "pdp_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Narrow Light (420x840, Light theme Storefront mobile PDP)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new ProductDetail { DefaultView = "storefront", MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "pdp_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }

    private static void SettleClock(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void DispatchPointer(
        BlocksAndMobileHost host,
        RawPointerEventType type,
        Point pos,
        PointerButtons changed,
        PointerButtons buttons)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            type,
            PointerType.Mouse,
            1,
            pos,
            changed,
            buttons,
            KeyModifiers.None,
            host.Clock.Now));
    }

    private static void DispatchKey(
        BlocksAndMobileHost host,
        PhysicalKey physical,
        string logical,
        KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            modifiers,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }
}
