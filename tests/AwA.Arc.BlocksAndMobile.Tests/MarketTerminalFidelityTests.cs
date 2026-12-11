using System;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class MarketTerminalFidelityTests
{
    private static Element FindExactButton(BlocksAndMobileHost host, string label)
    {
        var btn = host.FindAll(e =>
            string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && string.Equals(e.TextContent.Trim(), label, StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(btn);
        return btn!;
    }

    private static Element FindButtonInside(Element container, string label)
    {
        Element? Walk(Element el)
        {
            if (string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase)
                && string.Equals(el.TextContent.Trim(), label, StringComparison.Ordinal))
            {
                return el;
            }
            for (int i = 0; i < el.Children.Count; i++)
            {
                if (el.Children[i] is Element child)
                {
                    var found = Walk(child);
                    if (found is not null) return found;
                }
            }
            return null;
        }
        var btn = Walk(container);
        Assert.NotNull(btn);
        return btn!;
    }

    private static int CountPaintTags(Element root)
    {
        int count = string.Equals(root.Tag, "paint", StringComparison.Ordinal) ? 1 : 0;
        for (int i = 0; i < root.Children.Count; i++)
        {
            if (root.Children[i] is Element child) count += CountPaintTags(child);
        }
        return count;
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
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

    private static void SettleAnimations(BlocksAndMobileHost host, int maxFrames = 90)
    {
        for (int i = 0; i < maxFrames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    [Fact]
    public void OfficialDataset_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(13, MarketTerminal.DefaultSymbols.Count);
        Assert.Equal("NVDA", MarketTerminal.DefaultSymbols[0].Ticker);
        Assert.Equal(212.48, MarketTerminal.DefaultSymbols[0].Price);
        Assert.Equal("JPM", MarketTerminal.DefaultSymbols[^1].Ticker);
        Assert.Equal("NYSE", MarketTerminal.DefaultSymbols[^1].Exchange);

        Assert.Equal(3, MarketTerminal.DefaultWatchlists.Count);
        Assert.Equal("tech", MarketTerminal.DefaultWatchlists[0].Id);
        Assert.Equal(7, MarketTerminal.DefaultWatchlists[0].Tickers.Count);
        Assert.Equal("momentum", MarketTerminal.DefaultWatchlists[1].Id);
        Assert.Equal("income", MarketTerminal.DefaultWatchlists[2].Id);

        Assert.Equal(5, MarketTerminal.TimeRanges.Count);
        Assert.Equal(["1D", "5D", "1M", "6M", "1Y"], MarketTerminal.TimeRanges.Select(r => r.Id).ToArray());

        Assert.Equal(2, MarketTerminal.DefaultAccounts.Count);
        Assert.Equal("individual", MarketTerminal.DefaultAccounts[0].Id);
        Assert.Equal(24860.35, MarketTerminal.DefaultAccounts[0].BuyingPower);
        Assert.Equal(6, MarketTerminal.DefaultAccounts[0].Holdings.Count);
        Assert.Equal(4, MarketTerminal.DefaultAccounts[0].Orders.Count);
        Assert.Equal(8, MarketTerminal.DefaultAccounts[0].Activity.Count);

        Assert.Equal("roth", MarketTerminal.DefaultAccounts[1].Id);
        Assert.Equal(6412.80, MarketTerminal.DefaultAccounts[1].BuyingPower);
        Assert.Equal(5, MarketTerminal.DefaultAccounts[1].Holdings.Count);

        Assert.Equal("$24,860.35", MarketTerminal.FormatCurrency(24860.35));
        Assert.Equal("+4.17", MarketTerminal.FormatSignedNumber(4.17));
        Assert.Equal("\u22121.93", MarketTerminal.FormatSignedNumber(-1.93));
        Assert.Equal("+$2,500.00", MarketTerminal.FormatSignedCurrency(2500.00));
        Assert.Equal("\u2212$4,192.80", MarketTerminal.FormatSignedCurrency(-4192.80));
        Assert.Equal("+2.00%", MarketTerminal.FormatSignedPercent(2.0));
        Assert.Equal("176M", MarketTerminal.FormatCompactVolume(176_000_000));
        Assert.Equal("5.18T", MarketTerminal.FormatMarketCap(5_180_000_000_000));
    }

    [Fact]
    public void Navigation_Accounts_Watchlists_PositionDrawer_And_SignOut_HaveZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MarketTerminal? terminal = null;

        host.Mount(new MarketTerminal
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = t => terminal = t,
        });

        Assert.NotNull(terminal);
        Assert.NotNull(host.FindBySlot("arc-screen-market-terminal"));
        Assert.Single(host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Equal(0, CountPaintTags(host.Root.RootElement));
        Assert.Equal("NVDA", terminal!.ActiveTicker);
        Assert.Equal("6M", terminal.ActiveRangeId);
        Assert.Equal("trade", terminal.ActivePage);
        Assert.Equal("individual", terminal.ActiveAccountId);
        Assert.False(terminal.IsAnimationLoopActive);

        // Zero idle ticks while at rest
        int idleTicks = terminal.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, terminal.FrameTickCount);

        int buildsBefore = terminal.BuildCount;

        // 1. Click another ticker in the Watchlist sidebar
        var aaplRow = host.FindAll(static e => string.Equals(e.GetAttribute("data-ticker"), "AAPL", StringComparison.Ordinal)).First();
        host.Click(aaplRow);
        Assert.Equal("AAPL", terminal.ActiveTicker);
        Assert.Equal(buildsBefore, terminal.BuildCount);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);

        // 2. Star / unstar AAPL in active watchlist
        var starBtn = host.FindBySlot("arc-market-star");
        Assert.NotNull(starBtn);
        Assert.Equal("true", starBtn!.GetAttribute("aria-pressed"));
        host.Click(starBtn);
        Assert.Equal("false", host.FindBySlot("arc-market-star")!.GetAttribute("aria-pressed"));
        host.Click(host.FindBySlot("arc-market-star")!);
        Assert.Equal("true", host.FindBySlot("arc-market-star")!.GetAttribute("aria-pressed"));
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 3. Switch watchlist -> Momentum -> back to Tech leaders
        host.Click(host.FindBySlot("arc-market-watchlist-switcher")!);
        var momentumOpt = host.FindAll(static e => string.Equals(e.GetAttribute("data-watchlist-option"), "momentum", StringComparison.Ordinal)).First();
        host.Click(momentumOpt);
        Assert.Equal("momentum", terminal.ActiveWatchlistId);
        Assert.NotNull(host.FindAll(static e => string.Equals(e.GetAttribute("data-ticker"), "PLTR", StringComparison.Ordinal)).FirstOrDefault());
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // Create a new watchlist
        host.Click(host.FindBySlot("arc-market-watchlist-switcher")!);
        host.Click(FindExactButton(host, "New watchlist"));
        Assert.StartsWith("list-", terminal.ActiveWatchlistId, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // Switch back to Tech leaders
        host.Click(host.FindBySlot("arc-market-watchlist-switcher")!);
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-watchlist-option"), "tech", StringComparison.Ordinal)).First());
        Assert.Equal("tech", terminal.ActiveWatchlistId);

        // 4. Switch Account -> Roth IRA -> back to Individual
        host.Click(host.FindBySlot("arc-market-account-switcher")!);
        var rothOpt = host.FindAll(static e => string.Equals(e.GetAttribute("data-account-option"), "roth", StringComparison.Ordinal)).First();
        host.Click(rothOpt);
        Assert.Equal("roth", terminal.ActiveAccountId);
        Assert.Equal(5, terminal.ActiveHoldingCount);
        Assert.Equal(6412.80, terminal.ActiveBuyingPower);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        host.Click(host.FindBySlot("arc-market-account-switcher")!);
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-account-option"), "individual", StringComparison.Ordinal)).First());
        Assert.Equal("individual", terminal.ActiveAccountId);
        Assert.Equal(6, terminal.ActiveHoldingCount);

        // 5. Navigate Positions -> sort -> open Position Details Drawer -> Buy more -> close
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-nav-page"), "positions", StringComparison.Ordinal)).First());
        Assert.Equal("positions", terminal.ActivePage);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        var symSort = host.FindAll(static e => string.Equals(e.GetAttribute("data-sort-key"), "symbol", StringComparison.Ordinal)).First();
        host.Click(symSort);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        var nvdaPosRow = host.FindAll(static e => string.Equals(e.GetAttribute("data-position-row"), "NVDA", StringComparison.Ordinal)).First();
        host.Click(nvdaPosRow);
        Assert.Equal("NVDA", terminal.InspectedPositionTicker);
        var drawer = host.FindBySlot("arc-market-position-drawer");
        Assert.NotNull(drawer);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // Click "Sell" inside drawer -> closes drawer & configures Sell ticket for NVDA
        host.Click(FindButtonInside(drawer!, "Sell"));
        Assert.Null(terminal.InspectedPositionTicker);
        Assert.Equal("sell", terminal.OrderSide);
        Assert.Equal(120, terminal.OrderShares);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 6. Navigate Orders -> filter Working / Filled / Canceled / All
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-nav-page"), "orders", StringComparison.Ordinal)).First());
        Assert.Equal("orders", terminal.ActivePage);
        host.Click(FindExactButton(host, "Working"));
        host.Click(FindExactButton(host, "Filled"));
        host.Click(FindExactButton(host, "Canceled"));
        host.Click(FindExactButton(host, "All"));
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 7. Navigate Activity -> filter Trades / Dividends / Cash / All
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-nav-page"), "activity", StringComparison.Ordinal)).First());
        Assert.Equal("activity", terminal.ActivePage);
        host.Click(FindExactButton(host, "Trades"));
        host.Click(FindExactButton(host, "Dividends"));
        host.Click(FindExactButton(host, "Cash"));
        host.Click(FindExactButton(host, "All"));
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 8. User menu -> Sign out -> Sign in
        host.Click(host.FindBySlot("arc-market-user-menu")!);
        host.Click(FindExactButton(host, "Sign out"));
        Assert.True(terminal.IsSignedOut);
        Assert.NotNull(host.FindBySlot("arc-market-signed-out"));
        Assert.Equal(buildsBefore, terminal.BuildCount);

        host.Click(FindExactButton(host, "Sign in as Ava Mitchell"));
        Assert.False(terminal.IsSignedOut);
        Assert.Equal(buildsBefore, terminal.BuildCount);
    }

    [Fact]
    public void ChartInteractions_Scrub_Pan_Zoom_Ranges_MA_And_Keyboard_HaveZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MarketTerminal? terminal = null;
        TimeSpan inputTime = TimeSpan.FromSeconds(1);

        host.Mount(new MarketTerminal
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = t => terminal = t,
        });

        Assert.NotNull(terminal);
        var surf = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surf.BoundingRect;
        if (!surfRect.IsFinite || surfRect.Width <= 0f) surfRect = surf.GetBoundingClientRect();
        Assert.True(surfRect.Width > 300f && surfRect.Height > 220f, $"Unexpected chart rect: {surfRect}");

        void DispatchPointer(RawPointerEventType type, Point clientPt, PointerButtons changed, PointerButtons buttons)
        {
            inputTime += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, clientPt, changed, buttons, KeyModifiers.None, inputTime));
            host.Frame();
        }

        Point ToClient(Point local) => new(surfRect.X + local.X, surfRect.Y + local.Y);

        int buildsBefore = terminal!.BuildCount;
        int paintsBefore = terminal.ChartPaintCount;

        // 1. Direct pointer hover scrub across bars
        Assert.True(terminal.TryGetCandlePoint(terminal.ActiveBarCount - 10, out var barPt));
        DispatchPointer(RawPointerEventType.Move, ToClient(barPt), PointerButtons.None, PointerButtons.None);
        Assert.True(terminal.HoveredCandleIndex >= 0);
        Assert.True(terminal.ChartPaintCount > paintsBefore);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 2. Pointer drag pan across chart
        var dragStart = new Point(surfRect.X + surfRect.Width * 0.5f, surfRect.Y + surfRect.Height * 0.5f);
        var dragEnd = new Point(dragStart.X + 90f, dragStart.Y);
        DispatchPointer(RawPointerEventType.Down, dragStart, PointerButtons.Left, PointerButtons.Left);
        DispatchPointer(RawPointerEventType.Move, dragEnd, PointerButtons.None, PointerButtons.Left);
        DispatchPointer(RawPointerEventType.Up, dragEnd, PointerButtons.Left, PointerButtons.None);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 3. Switch time ranges 1D -> 5D -> 1M -> 1Y -> 6M
        host.Click(FindExactButton(host, "1D"));
        Assert.Equal("1D", terminal.ActiveRangeId);
        Assert.Equal(56 + 40, terminal.ActiveBarCount);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);

        host.Click(FindExactButton(host, "1Y"));
        Assert.Equal("1Y", terminal.ActiveRangeId);
        Assert.Equal(252 + 50, terminal.ActiveBarCount);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);

        host.Click(FindExactButton(host, "6M"));
        Assert.Equal("6M", terminal.ActiveRangeId);
        SettleAnimations(host);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 4. Toggle MA 20 and MA 50
        int paintsBeforeMa = terminal.ChartPaintCount;
        var ma20 = host.FindAll(static e => string.Equals(e.GetAttribute("data-average"), "ma20", StringComparison.Ordinal)).First();
        var ma50 = host.FindAll(static e => string.Equals(e.GetAttribute("data-average"), "ma50", StringComparison.Ordinal)).First();
        host.Click(ma20);
        Assert.False(terminal.ShowMa20);
        host.Click(ma50);
        Assert.False(terminal.ShowMa50);
        Assert.True(terminal.ChartPaintCount > paintsBeforeMa);
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-average"), "ma20", StringComparison.Ordinal)).First());
        host.Click(host.FindAll(static e => string.Equals(e.GetAttribute("data-average"), "ma50", StringComparison.Ordinal)).First());
        Assert.True(terminal.ShowMa20 && terminal.ShowMa50);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 5. Zoom in / Zoom out / Reset view
        double spanDefault = terminal.VisibleSpan;
        var zoomInBtn = host.FindAll(static e => string.Equals(e.GetAttribute("aria-label"), "Zoom in", StringComparison.Ordinal)).First();
        var zoomOutBtn = host.FindAll(static e => string.Equals(e.GetAttribute("aria-label"), "Zoom out", StringComparison.Ordinal)).First();
        var resetBtn = host.FindAll(static e => string.Equals(e.GetAttribute("aria-label"), "Reset view", StringComparison.Ordinal)).First();

        host.Click(zoomInBtn);
        Assert.True(terminal.VisibleSpan < spanDefault);
        Assert.True(terminal.IsAnimationLoopActive);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);

        double spanZoomedIn = terminal.VisibleSpan;
        host.Click(zoomOutBtn);
        Assert.True(terminal.VisibleSpan > spanZoomedIn);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);

        host.Click(resetBtn);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 6. Focus chart & keyboard scrub / zoom / reset / escape
        surf.Focus();
        host.Frame();
        Assert.Equal(terminal.ActiveBarCount - 1, terminal.HoveredCandleIndex);

        DispatchKey(host, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(terminal.ActiveBarCount - 2, terminal.HoveredCandleIndex);

        DispatchKey(host, PhysicalKey.ArrowLeft, "ArrowLeft", KeyModifiers.Shift);
        Assert.Equal(terminal.ActiveBarCount - 12, terminal.HoveredCandleIndex);

        DispatchKey(host, PhysicalKey.Home, "Home");
        Assert.Equal(0, terminal.HoveredCandleIndex);

        DispatchKey(host, PhysicalKey.End, "End");
        Assert.Equal(terminal.ActiveBarCount - 1, terminal.HoveredCandleIndex);

        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, terminal.HoveredCandleIndex);
        SettleAnimations(host);
        Assert.False(terminal.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, terminal.BuildCount);
    }

    [Fact]
    public void OrderTicket_MarketFill_LimitQueue_Cancel_And_SimulateTick_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MarketTerminal? terminal = null;

        host.Mount(new MarketTerminal
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = t => terminal = t,
        });

        Assert.NotNull(terminal);
        int buildsBefore = terminal!.BuildCount;
        double bpBefore = terminal.ActiveBuyingPower;
        int ordersBefore = terminal.ActiveOrderCount;

        // 1. Place Market Buy 10 NVDA -> fills immediately, reduces buying power, adds order
        host.Click(host.FindBySlot("arc-market-submit-order")!);
        Assert.Equal(ordersBefore + 1, terminal.ActiveOrderCount);
        Assert.True(terminal.ActiveBuyingPower < bpBefore);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 2. Switch to Limit order -> default buy limit is -1% below market -> queues as Working
        host.Click(FindExactButton(host, "Limit"));
        Assert.Equal("limit", terminal.OrderType);
        Assert.NotNull(host.FindBySlot("arc-market-limit-input"));
        int workingBefore = terminal.WorkingOrderCount;
        host.Click(host.FindBySlot("arc-market-submit-order")!);
        Assert.Equal(workingBefore + 1, terminal.WorkingOrderCount);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 3. Cancel the newly placed working order via Open Orders X button
        var cancelBtn = host.FindAll(static e => e.GetAttribute("data-cancel-order") is not null).First();
        host.Click(cancelBtn);
        Assert.Equal(workingBefore, terminal.WorkingOrderCount);
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 4. Sell validation: trying to sell more shares than held returns null
        terminal.SetOrderSide("sell");
        terminal.SetOrderShares(9999);
        host.Frame();
        Assert.Null(terminal.SubmitOrder());
        Assert.Equal(buildsBefore, terminal.BuildCount);

        // 5. Live/Paused toggle + SimulateTick
        var liveToggle = host.FindBySlot("arc-market-live-toggle")!;
        host.Click(liveToggle);
        Assert.True(terminal.IsLivePaused);
        host.Click(host.FindBySlot("arc-market-live-toggle")!);
        Assert.False(terminal.IsLivePaused);

        double priceBefore = terminal.ActivePrice;
        int paintsBefore = terminal.ChartPaintCount;
        terminal.SimulateTick();
        host.Frame();
        Assert.NotEqual(priceBefore, terminal.ActivePrice);
        Assert.True(terminal.ChartPaintCount > paintsBefore);
        Assert.False(terminal.IsAnimationLoopActive);
        Assert.Equal(0, terminal.FrameTickCount);
        Assert.Equal(buildsBefore, terminal.BuildCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_And_OptionalSnapshotExport()
    {
        // Narrow Light (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            host.Mount(new MarketTerminal { MotionLevel = ArcMotionLevel.Reduced });
            Assert.NotNull(host.FindBySlot("arc-screen-market-terminal"));
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);
        }

        // Wide Dark (1280x820)
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new MarketTerminal { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MarketTerminal { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "market_wide_light.png"), PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820, with Limit order line & hovered candle crosshair)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                MarketTerminal? mt = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MarketTerminal { MotionLevel = ArcMotionLevel.Reduced, OnReady = t => mt = t }],
                });
                mt!.SetOrderType("limit");
                mt.SetHoveredCandleImperative(mt.ActiveBarCount - 14);
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "market_wide_dark.png"), PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new MarketTerminal { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "market_narrow_light.png"), PngCodec.Encode(bmp));
            }
        }
    }
}
