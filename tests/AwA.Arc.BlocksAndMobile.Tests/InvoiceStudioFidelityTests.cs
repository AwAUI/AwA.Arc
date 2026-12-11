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
public sealed class InvoiceStudioFidelityTests
{
    [Fact]
    public void OfficialDataset_Calculations_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(new DateOnly(2026, 11, 12), InvoiceStudio.DefaultToday);
        Assert.Equal(7, InvoiceStudio.DefaultClients.Count);
        Assert.Equal(12, InvoiceStudio.DefaultInvoices.Count);

        var today = InvoiceStudio.DefaultToday;
        Assert.Equal(2, InvoiceStudio.DefaultInvoices.Count(i => InvoiceStudio.ComputeState(i, today) == InvoiceDisplayState.Draft));
        Assert.Equal(2, InvoiceStudio.DefaultInvoices.Count(i => InvoiceStudio.ComputeState(i, today) == InvoiceDisplayState.Open));
        Assert.Equal(2, InvoiceStudio.DefaultInvoices.Count(i => InvoiceStudio.ComputeState(i, today) == InvoiceDisplayState.Overdue));
        Assert.Equal(6, InvoiceStudio.DefaultInvoices.Count(i => InvoiceStudio.ComputeState(i, today) == InvoiceDisplayState.Paid));

        var ns1049 = InvoiceStudio.DefaultInvoices.First(i => i.Id == "ns-1049");
        var (sub, disc, tax, total) = InvoiceStudio.ComputeTotals(ns1049);
        Assert.Equal(13780.00, sub);
        Assert.Equal(0.00, disc);
        Assert.Equal(1222.98, tax);
        Assert.Equal(15002.98, total);

        Assert.Equal("$15,002.98", InvoiceStudio.FormatCurrency(total));
        Assert.Equal("$18.6k", InvoiceStudio.FormatCompactCurrency(18600));
        Assert.Equal("$450", InvoiceStudio.FormatCompactCurrency(450));
        Assert.Equal("Due on receipt", InvoiceStudio.FormatTerms(0));
        Assert.Equal("Net 30", InvoiceStudio.FormatTerms(30));
        Assert.Equal("Nov 12, 2026", InvoiceStudio.FormatDate(today));
        Assert.Equal("Draft, net 30", InvoiceStudio.FormatDueStatus(ns1049, today));

        var ns1045 = InvoiceStudio.DefaultInvoices.First(i => i.Id == "ns-1045");
        Assert.Equal("4 days overdue", InvoiceStudio.FormatDueStatus(ns1045, today));
    }

    [Fact]
    public void Navigation_Filters_CanvasPointer_Search_And_Shortcuts_OperateWithZeroShellRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        InvoiceStudio? screen = null;

        host.Mount(new InvoiceStudio
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-invoice-studio"));
        Assert.Equal("ns-1049", screen!.SelectedInvoiceId);
        Assert.Equal("all", screen.ActiveView);
        Assert.Equal(19830.00, screen.OpenTotal);
        Assert.Equal(18600.00, screen.OverdueTotal);
        Assert.Equal(11758.50, screen.CollectedNovemberTotal);
        Assert.Equal(2, screen.CollectedNovemberCount);
        Assert.False(screen.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the Receivables & Cashflow canvas
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var surface = surfaces[0];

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

        // 2. Sidebar navigation filters
        host.Click(host.FindBySlot("arc-invoice-nav-overdue")!);
        Assert.Equal("overdue", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-nav-open")!);
        Assert.Equal("open", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-nav-drafts")!);
        Assert.Equal("drafts", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-collected")!);
        Assert.Equal("paid", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Client receivables filter toggles on and back off to "all"
        host.Click(host.FindBySlot("arc-invoice-client-lumen")!);
        Assert.Equal("client:lumen", screen.ActiveView);
        host.Click(host.FindBySlot("arc-invoice-client-lumen")!);
        Assert.Equal("all", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Direct pointer hover & click on the retained DrawingSurface status segment
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();
        Assert.True(screen.TryGetStatusSegmentRect("overdue", out var segRect));

        var segPt = new Point(
            surfRect.X + segRect.X + segRect.Width * 0.5f,
            surfRect.Y + segRect.Y + segRect.Height * 0.5f);

        int paintsBeforeHover = screen.PaintCount;
        DispatchPointer(host, RawPointerEventType.Move, segPt, PointerButtons.None, PointerButtons.None);
        host.Frame();
        Assert.True(screen.PaintCount > paintsBeforeHover);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.ClickPoint(segPt);
        Assert.Equal("overdue", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Clicking active segment again resets filter to "all"
        host.ClickPoint(segPt);
        Assert.Equal("all", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Live search filtering
        screen.SetSearchQuery("Kestrel");
        host.Frame();
        Assert.Equal("Kestrel", screen.SearchQuery);
        Assert.NotNull(host.FindBySlot("arc-invoice-row-ns-1047"));
        Assert.Null(host.FindBySlot("arc-invoice-row-ns-1049"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-search-clear")!);
        Assert.Equal("", screen.SearchQuery);
        Assert.NotNull(host.FindBySlot("arc-invoice-row-ns-1049"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Keyboard shortcut N creates a new draft invoice; Escape dismisses toast
        int countBeforeKey = screen.Invoices.Count;
        var rootEl = host.FindBySlot("arc-screen-invoice-studio")!;
        rootEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.KeyN, "n");
        Assert.Equal(countBeforeKey + 1, screen.Invoices.Count);
        Assert.Equal("NS-1050", screen.SelectedInvoice.Number);
        Assert.NotNull(screen.ToastMessage);
        Assert.Equal(buildsBefore, screen.BuildCount);

        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.Null(screen.ToastMessage);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void Editing_TaxDiscount_PaymentMethods_SendRecordDuplicateDelete_AndUndo_WithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        InvoiceStudio? screen = null;

        host.Mount(new InvoiceStudio
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;

        // 1. Add, edit, reorder, and remove line items on draft NS-1049
        int lineCountBefore = screen.SelectedInvoice.Items.Count;
        host.Click(host.FindBySlot("arc-invoice-add-line")!);
        Assert.Equal(lineCountBefore + 1, screen.SelectedInvoice.Items.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var addedLine = screen.SelectedInvoice.Items[^1];

        // Trying to send while new line has blank description fails with error toast
        host.Click(host.FindBySlot("arc-invoice-send")!);
        Assert.False(screen.IsSendDialogOpen);
        Assert.Equal("error", screen.ToastTone);
        Assert.Contains("Describe every line", screen.ToastMessage!, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Fill in description & rate -> total updates and DrawingSurface springs smoothly
        screen.UpdateLineItem(addedLine.Id, description: "Launch collateral kit", quantity: 2, rate: 500);
        host.Frame();
        Assert.True(screen.IsAnimationLoopActive);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(14780.00, InvoiceStudio.ComputeTotals(screen.SelectedInvoice).Subtotal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Reorder and remove the added line
        Assert.True(screen.MoveLineItem(addedLine.Id, -1));
        host.Frame();
        Assert.Equal(addedLine.Id, screen.SelectedInvoice.Items[^2].Id);

        host.Click(host.FindBySlot("arc-invoice-line-remove-" + addedLine.Id)!);
        Assert.Equal(lineCountBefore, screen.SelectedInvoice.Items.Count);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Edit / Preview mode toggle for drafts
        Assert.False(screen.IsPreviewMode);
        host.Click(host.FindBySlot("arc-invoice-mode-toggle")!);
        Assert.True(screen.IsPreviewMode);
        Assert.Equal("false", host.FindBySlot("arc-invoice-paper")!.GetAttribute("data-editable"));
        host.Click(host.FindBySlot("arc-invoice-mode-toggle")!);
        Assert.False(screen.IsPreviewMode);
        Assert.Equal("true", host.FindBySlot("arc-invoice-paper")!.GetAttribute("data-editable"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Tax, discount, terms, and payment method cascading (turning off card turns off Apple/Google Pay)
        screen.UpdateDiscountPercent(10);
        screen.UpdateTaxRate(6);
        screen.UpdateTerms(15);
        host.Frame();
        var (sub2, disc2, tax2, tot2) = InvoiceStudio.ComputeTotals(screen.SelectedInvoice);
        Assert.Equal(13780.00, sub2);
        Assert.Equal(1378.00, disc2);
        Assert.Equal(744.12, tax2);
        Assert.Equal(13146.12, tot2);
        Assert.Equal(new DateOnly(2026, 11, 27), InvoiceStudio.ComputeDueDate(screen.SelectedInvoice));

        screen.TogglePaymentMethod("applePay", true);
        Assert.True(screen.SelectedInvoice.Methods.ApplePay);
        screen.TogglePaymentMethod("card", false);
        Assert.False(screen.SelectedInvoice.Methods.Card);
        Assert.False(screen.SelectedInvoice.Methods.ApplePay);
        Assert.False(screen.SelectedInvoice.Methods.GooglePay);
        Assert.Equal(buildsBefore, screen.BuildCount);
        SettleClock(host, 90);

        // 4. Valid Send workflow -> modal -> confirm -> Sent + Undo back to Draft
        host.Click(host.FindBySlot("arc-invoice-send")!);
        Assert.True(screen.IsSendDialogOpen);
        Assert.NotNull(host.FindBySlot("arc-invoice-send-dialog"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-confirm-send")!);
        Assert.False(screen.IsSendDialogOpen);
        Assert.Equal(InvoiceStatus.Sent, screen.SelectedInvoice.Status);
        Assert.True(screen.HasUndoToast);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-toast-undo")!);
        Assert.Equal(InvoiceStatus.Draft, screen.SelectedInvoice.Status);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Switch to overdue invoice NS-1045 -> Send Reminder & Record Payment + Undo
        host.Click(host.FindBySlot("arc-invoice-row-ns-1045")!);
        Assert.Equal("ns-1045", screen.SelectedInvoiceId);
        Assert.Equal(InvoiceDisplayState.Overdue, InvoiceStudio.ComputeState(screen.SelectedInvoice, screen.CurrentToday));

        int actBefore = screen.SelectedInvoice.Activity.Count;
        host.Click(host.FindBySlot("arc-invoice-remind")!);
        Assert.Equal(actBefore + 1, screen.SelectedInvoice.Activity.Count);
        Assert.True(screen.IsReminderSentForSelected);
        Assert.Equal(buildsBefore, screen.BuildCount);

        double novBefore = screen.CollectedNovemberTotal;
        host.Click(host.FindBySlot("arc-invoice-record")!);
        Assert.Equal(InvoiceStatus.Paid, screen.SelectedInvoice.Status);
        Assert.Equal(novBefore + 6000.00, screen.CollectedNovemberTotal);
        Assert.True(screen.HasUndoToast);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-invoice-toast-undo")!);
        Assert.Equal(InvoiceStatus.Sent, screen.SelectedInvoice.Status);
        Assert.Equal(novBefore, screen.CollectedNovemberTotal);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 6. Duplicate -> Delete + Undo -> Copy Link -> Export CSV
        int invCount = screen.Invoices.Count;
        host.Click(host.FindBySlot("arc-invoice-duplicate")!);
        Assert.Equal(invCount + 1, screen.Invoices.Count);
        string dupId = screen.SelectedInvoiceId;
        Assert.Equal(InvoiceStatus.Draft, screen.SelectedInvoice.Status);

        host.Click(host.FindBySlot("arc-invoice-delete")!);
        Assert.Equal(invCount, screen.Invoices.Count);
        Assert.DoesNotContain(screen.Invoices, i => i.Id == dupId);

        host.Click(host.FindBySlot("arc-invoice-toast-undo")!);
        Assert.Equal(invCount + 1, screen.Invoices.Count);
        Assert.Contains(screen.Invoices, i => i.Id == dupId);

        host.Click(host.FindBySlot("arc-invoice-copy-link")!);
        Assert.True(screen.IsPaymentLinkCopied);

        host.Click(host.FindBySlot("arc-invoice-export")!);
        Assert.Contains("\"Number\",\"Client\",\"Status\",\"Issued\",\"Due\",\"Total\"", screen.LastExportedCsv, StringComparison.Ordinal);
        Assert.Contains("\"NS-1049\"", screen.LastExportedCsv, StringComparison.Ordinal);

        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void ReducedMotion_DarkTheme_NarrowLayout_And_OptionalSnapshots()
    {
        // 1. Reduced motion + Narrow viewport (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            InvoiceStudio? screen = null;
            host.Mount(new InvoiceStudio
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = s => screen = s,
            });
            Assert.NotNull(screen);
            int builds = screen!.BuildCount;

            // Mutations under Reduced motion snap immediately with zero animation ticks
            screen.UpdateTaxRate(0);
            host.Frame();
            Assert.False(screen.IsAnimationLoopActive);
            Assert.Equal(0, screen.FrameTickCount);
            Assert.Equal(builds, screen.BuildCount);

            // Narrow list drawer & details overlay toggle cleanly
            host.Click(host.FindBySlot("arc-invoice-back-list")!);
            Assert.NotNull(host.FindBySlot("arc-invoice-row-ns-1047"));
            host.Click(host.FindBySlot("arc-invoice-row-ns-1047")!);
            Assert.Equal("ns-1047", screen.SelectedInvoiceId);
            Assert.Equal(builds, screen.BuildCount);

            host.Click(host.FindBySlot("arc-invoice-narrow-details-toggle")!);
            Assert.NotNull(host.FindBySlot("arc-invoice-details"));
            screen.SetNarrowDetailsOpen(false);
            host.Frame();
            Assert.Equal(builds, screen.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 3000);
        }

        // 2. Wide Dark theme
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new InvoiceStudio { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }

        // 3. Optional PNG snapshot export when AWA_SCREEN_SNAPSHOT_DIR is configured
        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // Wide Light (1280x820, default draft NS-1049 for Lumen Optics)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new InvoiceStudio { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "invoice_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Wide Dark (1280x820, overdue invoice NS-1045 for Sable Audio)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                InvoiceStudio? studio = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new InvoiceStudio { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => studio = s }],
                });
                studio!.SelectInvoice("ns-1045");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "invoice_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Narrow Light (420x840)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new InvoiceStudio { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "invoice_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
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

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            KeyModifiers.None,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }
}
