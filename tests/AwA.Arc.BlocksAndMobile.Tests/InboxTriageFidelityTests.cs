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
public sealed class InboxTriageFidelityTests
{
    [Fact]
    public void Queues_Filters_Sort_Search_And_WorkspaceSwitch_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        InboxTriage? inbox = null;

        host.Mount(new InboxTriage
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = i => inbox = i,
        });

        Assert.NotNull(inbox);
        Assert.NotNull(host.FindBySlot("arc-screen-inbox-triage"));
        Assert.Equal("inbox", inbox!.ActiveQueue);
        Assert.Equal(16, inbox.Conversations.Count);
        Assert.Equal(12, inbox.VisibleConversations.Count);
        Assert.Equal("4821", inbox.ActiveConversationId);
        Assert.Equal(4, inbox.Agents.Count);
        Assert.Equal(5, inbox.Tags.Count);
        Assert.Equal(12, inbox.Customers.Count);
        Assert.False(inbox.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the triage queue list
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);

        int buildsBefore = inbox.BuildCount;
        Assert.Equal(1, buildsBefore);

        // 0 idle ticks at rest
        int idleTicks = inbox.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, inbox.FrameTickCount);
        Assert.False(inbox.IsAnimationLoopActive);

        // 1. Switch queues via sidebar buttons
        var mineBtn = host.FindBySlot("arc-inbox-queue-mine");
        Assert.NotNull(mineBtn);
        host.Click(mineBtn!);
        Assert.Equal("mine", inbox.ActiveQueue);
        Assert.Equal(4, inbox.VisibleConversations.Count);
        Assert.All(inbox.VisibleConversations, c => Assert.Equal("hannah", c.AssigneeId));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var unassignedBtn = host.FindBySlot("arc-inbox-queue-unassigned");
        Assert.NotNull(unassignedBtn);
        host.Click(unassignedBtn!);
        Assert.Equal("unassigned", inbox.ActiveQueue);
        Assert.Equal(4, inbox.VisibleConversations.Count);
        Assert.All(inbox.VisibleConversations, c => Assert.Null(c.AssigneeId));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var snoozedBtn = host.FindBySlot("arc-inbox-queue-snoozed");
        Assert.NotNull(snoozedBtn);
        host.Click(snoozedBtn!);
        Assert.Equal("snoozed", inbox.ActiveQueue);
        Assert.Equal(2, inbox.VisibleConversations.Count);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var resolvedBtn = host.FindBySlot("arc-inbox-queue-resolved");
        Assert.NotNull(resolvedBtn);
        host.Click(resolvedBtn!);
        Assert.Equal("resolved", inbox.ActiveQueue);
        Assert.Equal(2, inbox.VisibleConversations.Count);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // Team member queue (Jordan Reyes)
        var jordanBtn = host.FindBySlot("arc-inbox-team-jordan");
        Assert.NotNull(jordanBtn);
        host.Click(jordanBtn!);
        Assert.Equal("agent-jordan", inbox.ActiveQueue);
        Assert.Equal(2, inbox.VisibleConversations.Count);
        Assert.All(inbox.VisibleConversations, c => Assert.Equal("jordan", c.AssigneeId));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // Back to Inbox
        var inboxBtn = host.FindBySlot("arc-inbox-queue-inbox");
        Assert.NotNull(inboxBtn);
        host.Click(inboxBtn!);
        Assert.Equal("inbox", inbox.ActiveQueue);
        Assert.Equal(12, inbox.VisibleConversations.Count);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 2. Filter strip: Unread / Due soon / All
        var unreadTab = host.FindBySlot("arc-inbox-filter-unread");
        Assert.NotNull(unreadTab);
        host.Click(unreadTab!);
        Assert.Equal("unread", inbox.ActiveFilter);
        Assert.Equal(4, inbox.VisibleConversations.Count);
        Assert.All(inbox.VisibleConversations, c => Assert.True(c.Unread));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var riskTab = host.FindBySlot("arc-inbox-filter-risk");
        Assert.NotNull(riskTab);
        host.Click(riskTab!);
        Assert.Equal("risk", inbox.ActiveFilter);
        Assert.Equal(3, inbox.VisibleConversations.Count); // #4821 (14m), #4818 (-6m), #4815 (26m)
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var allTab = host.FindBySlot("arc-inbox-filter-all");
        Assert.NotNull(allTab);
        host.Click(allTab!);
        Assert.Equal("all", inbox.ActiveFilter);
        Assert.Equal(12, inbox.VisibleConversations.Count);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 3. Sort menu: Reply due first puts overdue #4818 (-6m) first!
        var sortBtn = host.FindBySlot("arc-inbox-sort-trigger");
        Assert.NotNull(sortBtn);
        host.Click(sortBtn!);
        var sortSlaBtn = host.FindBySlot("arc-inbox-sort-sla");
        Assert.NotNull(sortSlaBtn);
        host.Click(sortSlaBtn!);
        Assert.Equal("sla", inbox.SortBy);
        Assert.Equal("4818", inbox.VisibleConversations[0].Id);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        inbox.SetSort("newest");
        host.Frame();
        Assert.Equal("4821", inbox.VisibleConversations[0].Id);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 4. Search filtering by message body/company/ticket ID
        inbox.SetSearchQuery("Okta");
        host.Frame();
        Assert.Single(inbox.VisibleConversations);
        Assert.Equal("4818", inbox.VisibleConversations[0].Id);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        inbox.SetSearchQuery("");
        host.Frame();
        Assert.Equal(12, inbox.VisibleConversations.Count);

        // 5. Availability toggle & Workspace switcher (Fieldnote sales -> Back to support)
        Assert.True(inbox.IsAvailable);
        var availSwitch = host.FindAll(static e => string.Equals(e.GetAttribute("data-slot"), "arc-switch", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(availSwitch);
        host.Click(availSwitch!);
        Assert.False(inbox.IsAvailable);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var wsBtn = host.FindBySlot("arc-inbox-workspace-switcher");
        Assert.NotNull(wsBtn);
        host.Click(wsBtn!);
        var salesBtn = host.FindButtonByText("Fieldnote sales");
        Assert.NotNull(salesBtn);
        host.Click(salesBtn!);
        Assert.Equal("sales", inbox.WorkspaceId);
        Assert.NotNull(host.FindBySlot("arc-inbox-notice"));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var backSupportBtn = host.FindBySlot("arc-inbox-notice-action");
        Assert.NotNull(backSupportBtn);
        host.Click(backSupportBtn!);
        Assert.Equal("support", inbox.WorkspaceId);
        Assert.Equal(buildsBefore, inbox.BuildCount);
    }

    [Fact]
    public void SurfacePointer_Selection_BulkActions_Refund_And_UndoToast_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        InboxTriage? inbox = null;

        host.Mount(new InboxTriage
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = i => inbox = i,
        });

        Assert.NotNull(inbox);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        int buildsBefore = inbox!.BuildCount;
        int paintsBefore = inbox.PaintCount;

        // 1. Hover & click row #4819 (Marcus Johnson) directly on DrawingSurface
        Assert.True(inbox.TryGetRowRect("4819", out var row4819));
        var row4819Pt = new Point(surfRect.X + row4819.Center.X + 20f, surfRect.Y + row4819.Center.Y);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, row4819Pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        Assert.Equal("4819", inbox.HoveredConversationId);
        Assert.True(inbox.PaintCount > paintsBefore);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        host.ClickPoint(row4819Pt);
        Assert.Equal("4819", inbox.ActiveConversationId);
        Assert.False(inbox.Conversations.First(c => c.Id == "4819").Unread); // Marked read on open
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // Step active-row spring animation until settled and verify 0 idle ticks afterward
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(inbox.IsAnimationLoopActive);
        int settledTicks = inbox.FrameTickCount;
        for (int i = 0; i < 8; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(settledTicks, inbox.FrameTickCount);

        // 2. Marcus Johnson's duplicate Stripe charge callout -> Issue simulated refund -> Undo!
        var refundBtn = host.FindBySlot("arc-inbox-refund-btn");
        Assert.NotNull(refundBtn);
        host.Click(refundBtn!);
        Assert.True(inbox.Conversations.First(c => c.Id == "4819").Refunded);
        Assert.True(inbox.HasToast);
        Assert.Contains("Refund issued", inbox.ToastText ?? "", StringComparison.Ordinal);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var undoBtn = host.FindBySlot("arc-inbox-toast-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        Assert.False(inbox.Conversations.First(c => c.Id == "4819").Refunded);
        Assert.False(inbox.HasToast);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 3. Click left checkbox hitboxes on DrawingSurface for bulk selection -> bulk Resolve -> Undo
        Assert.True(inbox.TryGetRowCheckboxRect("4821", out var cb1));
        Assert.True(inbox.TryGetRowCheckboxRect("4819", out var cb2));
        host.ClickPoint(new Point(surfRect.X + cb1.Center.X, surfRect.Y + cb1.Center.Y));
        host.ClickPoint(new Point(surfRect.X + cb2.Center.X, surfRect.Y + cb2.Center.Y));
        Assert.Equal(2, inbox.SelectedConversationIds.Count);
        Assert.NotNull(host.FindBySlot("arc-inbox-bulk-bar"));
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var bulkResolve = host.FindBySlot("arc-inbox-bulk-resolve");
        Assert.NotNull(bulkResolve);
        host.Click(bulkResolve!);
        Assert.Equal(10, inbox.VisibleConversations.Count);
        Assert.Empty(inbox.SelectedConversationIds);
        Assert.True(inbox.HasToast);
        Assert.Contains("2 conversations", inbox.ToastText ?? "", StringComparison.Ordinal);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        var undoBulk = host.FindBySlot("arc-inbox-toast-undo");
        Assert.NotNull(undoBulk);
        host.Click(undoBulk!);
        Assert.Equal(12, inbox.VisibleConversations.Count);
        Assert.Equal(buildsBefore, inbox.BuildCount);
    }

    [Fact]
    public void ThreadComposer_ContextControls_And_KeyboardShortcuts_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        InboxTriage? inbox = null;

        host.Mount(new InboxTriage
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = i => inbox = i,
        });

        Assert.NotNull(inbox);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        int buildsBefore = inbox!.BuildCount;

        // 1. Keyboard triage navigation & actions on focused surface
        surface.Focus();
        DispatchKey(host, PhysicalKey.KeyJ, "j");
        Assert.Equal("4819", inbox.ActiveConversationId);
        DispatchKey(host, PhysicalKey.KeyK, "k");
        Assert.Equal("4821", inbox.ActiveConversationId);

        // 'N' switches to internal note mode; 'R' switches back to reply mode
        DispatchKey(host, PhysicalKey.KeyN, "n");
        Assert.Equal("note", inbox.ComposerMode);
        Assert.True(inbox.SendComposerMessage("Checking export worker timeout config."));
        host.Frame();
        var conv4821 = inbox.Conversations.First(c => c.Id == "4821");
        Assert.Equal("note", conv4821.Messages[^1].Kind);
        Assert.Contains("export worker", conv4821.Messages[^1].Body, StringComparison.Ordinal);

        DispatchKey(host, PhysicalKey.KeyR, "r");
        Assert.Equal("reply", inbox.ComposerMode);

        // Saved reply inserts personalized greeting for Emma and sends reply
        var savedBtn = host.FindBySlot("arc-inbox-saved-reply-btn");
        Assert.NotNull(savedBtn);
        host.Click(savedBtn!);
        var lookingOpt = host.FindBySlot("arc-inbox-saved-opt-looking");
        Assert.NotNull(lookingOpt);
        host.Click(lookingOpt!);

        var sendBtn = host.FindBySlot("arc-inbox-send-btn");
        Assert.NotNull(sendBtn);
        host.Click(sendBtn!);
        conv4821 = inbox.Conversations.First(c => c.Id == "4821");
        Assert.Equal("agent", conv4821.Messages[^1].Kind);
        Assert.StartsWith("Hi Emma,", conv4821.Messages[^1].Body, StringComparison.Ordinal);
        Assert.Null(conv4821.SlaMinutes);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 2. Context sidebar: Priority, Tags, Linked Issue Unlink & Re-create, Copy Email
        var highPrioBtn = host.FindBySlot("arc-inbox-priority-high");
        Assert.NotNull(highPrioBtn);
        host.Click(highPrioBtn!);
        Assert.Equal("high", inbox.Conversations.First(c => c.Id == "4821").Priority);

        var addTagBtn = host.FindBySlot("arc-inbox-add-tag-btn");
        Assert.NotNull(addTagBtn);
        host.Click(addTagBtn!);
        var addBilling = host.FindBySlot("arc-inbox-add-tag-billing");
        Assert.NotNull(addBilling);
        host.Click(addBilling!);
        Assert.Contains("billing", inbox.Conversations.First(c => c.Id == "4821").Tags);

        var unlinkBtn = host.FindBySlot("arc-inbox-unlink-issue");
        Assert.NotNull(unlinkBtn);
        host.Click(unlinkBtn!);
        Assert.Null(inbox.Conversations.First(c => c.Id == "4821").Issue);

        var createIssueBtn = host.FindBySlot("arc-inbox-create-issue");
        Assert.NotNull(createIssueBtn);
        host.Click(createIssueBtn!);
        Assert.NotNull(inbox.Conversations.First(c => c.Id == "4821").Issue);

        var copyBtn = host.FindBySlot("arc-inbox-copy-email");
        Assert.NotNull(copyBtn);
        host.Click(copyBtn!);
        Assert.True(inbox.IsEmailCopied);
        Assert.Equal(buildsBefore, inbox.BuildCount);

        // 3. Keyboard 'H' snoozes, 'E' resolves, '?' opens shortcuts modal, 'Escape' closes it
        surface.Focus();
        DispatchKey(host, PhysicalKey.KeyH, "h");
        Assert.Equal("snoozed", inbox.Conversations.First(c => c.Id == "4821").Status);
        inbox.PerformUndo();
        host.Frame();
        Assert.Equal("open", inbox.Conversations.First(c => c.Id == "4821").Status);

        surface.Focus();
        DispatchKey(host, PhysicalKey.Slash, "?");
        Assert.True(inbox.IsShortcutsOpen);
        Assert.NotNull(host.FindBySlot("arc-inbox-shortcuts-modal"));
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.False(inbox.IsShortcutsOpen);

        // Reduced motion never starts an idle timer
        Assert.Equal(buildsBefore, inbox.BuildCount);
        Assert.False(inbox.IsAnimationLoopActive);
        Assert.Equal(0, inbox.FrameTickCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_AndOptionalSnapshotsExport()
    {
        // Wide Light
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            host.Mount(new InboxTriage { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }

        // Wide Dark
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new InboxTriage { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        // Narrow Light (420px) + tap conversation row opens narrow thread overlay and Back returns
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            InboxTriage? narrow = null;
            host.Mount(new InboxTriage { MotionLevel = ArcMotionLevel.Reduced, OnReady = i => narrow = i });
            Assert.NotNull(narrow);
            int buildsBefore = narrow!.BuildCount;
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);

            var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
            var sr = surface.BoundingRect;
            if (!sr.IsFinite) sr = surface.GetBoundingClientRect();
            Assert.True(narrow.TryGetRowRect("4819", out var r4819));
            host.ClickPoint(new Point(sr.X + r4819.Center.X + 20f, sr.Y + r4819.Center.Y));
            Assert.Equal("4819", narrow.ActiveConversationId);
            var backBtn = host.FindBySlot("arc-inbox-back-btn");
            Assert.NotNull(backBtn);
            host.Click(backBtn!);
            Assert.Equal(buildsBefore, narrow.BuildCount);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820) — default Emma Collins #4821 with urgent SLA, internal note & linked GitHub issue
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new InboxTriage { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "inbox_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820) — Marcus Johnson #4819 selected showing Stripe duplicate charge callout
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                InboxTriage? darkInbox = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new InboxTriage { MotionLevel = ArcMotionLevel.Reduced, OnReady = i => darkInbox = i }],
                });
                darkInbox!.SelectConversation("4819", openNarrowThread: false);
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "inbox_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840) — responsive mobile queue view
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new InboxTriage { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "inbox_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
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
