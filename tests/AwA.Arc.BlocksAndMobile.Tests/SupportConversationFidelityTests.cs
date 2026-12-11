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
public sealed class SupportConversationFidelityTests
{
    [Fact]
    public void OfficialDataset_QueueNavigation_And_TeamFiltering_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        SupportConversation? screen = null;

        host.Mount(new SupportConversation
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-support-conversation"));
        Assert.Equal("c4821", screen!.ActiveConversationId);
        Assert.Equal("sofia", screen.ActiveCustomer?.Id);
        Assert.Equal("inbox", screen.ActiveNavId);

        // Verify official dataset counts & names
        Assert.Equal(3, SupportConversation.DefaultAgents.Count);
        Assert.Contains(SupportConversation.DefaultAgents, a => a.Name == "Jordan Reyes");
        Assert.Contains(SupportConversation.DefaultAgents, a => a.Name == "Hannah Walsh");
        Assert.Contains(SupportConversation.DefaultAgents, a => a.Name == "Mateo Alvarez");

        Assert.Equal(3, SupportConversation.DefaultTeams.Count);
        Assert.Contains(SupportConversation.DefaultTeams, t => t.Label == "Scheduling");
        Assert.Contains(SupportConversation.DefaultTeams, t => t.Label == "Billing");
        Assert.Contains(SupportConversation.DefaultTeams, t => t.Label == "Messaging");

        Assert.Equal(5, SupportConversation.DefaultSavedReplies.Count);
        Assert.Contains(SupportConversation.DefaultSavedReplies, r => r.Title == "Past duplicates");
        Assert.Contains(SupportConversation.DefaultSavedReplies, r => r.Title == "Resync steps");
        Assert.Contains(SupportConversation.DefaultSavedReplies, r => r.Title == "Next clock change");
        Assert.Contains(SupportConversation.DefaultSavedReplies, r => r.Title == "Looking into it");
        Assert.Contains(SupportConversation.DefaultSavedReplies, r => r.Title == "Thanks and close");

        Assert.Equal(5, SupportConversation.DefaultHelpArticles.Count);
        Assert.Contains(SupportConversation.DefaultHelpArticles, a => a.Title == "Change who receives invoices");
        Assert.Contains(SupportConversation.DefaultHelpArticles, a => a.Title == "Export appointments to CSV");
        Assert.Equal(8, screen.Conversations.Count);
        Assert.Equal(8, screen.Customers.Count);

        // Single retained DrawingSurface renders the conversation timeline
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);

        int buildsBefore = screen.BuildCount;
        Assert.Equal(1, buildsBefore);
        Assert.False(screen.IsAnimationLoopActive);

        // 0 idle ticks at rest
        int idleTicks = screen.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, screen.FrameTickCount);
        Assert.False(screen.IsAnimationLoopActive);

        // Navigate sidebar folders & teams with 0 root rebuilds
        var mentionsBtn = host.FindButtonByText("Mentions");
        Assert.NotNull(mentionsBtn);
        host.Click(mentionsBtn!);
        Assert.Equal("mentions", screen.ActiveNavId);
        Assert.Equal(2, screen.VisibleConversations.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var unassignedBtn = host.FindButtonByText("Unassigned");
        Assert.NotNull(unassignedBtn);
        host.Click(unassignedBtn!);
        Assert.Equal("unassigned", screen.ActiveNavId);
        Assert.Single(screen.VisibleConversations);
        Assert.Equal("c4806", screen.ActiveConversationId); // Olivia Bennett
        Assert.Equal("olivia", screen.ActiveCustomer?.Id);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var billingBtn = host.FindButtonByText("Billing");
        Assert.NotNull(billingBtn);
        host.Click(billingBtn!);
        Assert.Equal("team-billing", screen.ActiveNavId);
        Assert.Equal(2, screen.VisibleConversations.Count);
        Assert.All(screen.VisibleConversations, c => Assert.Equal("billing", c.Team));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var snoozedBtn = host.FindButtonByText("Snoozed");
        Assert.NotNull(snoozedBtn);
        host.Click(snoozedBtn!);
        Assert.Equal("snoozed", screen.ActiveNavId);
        Assert.Equal("c4798", screen.ActiveConversationId); // Diane Foster
        Assert.Equal(buildsBefore, screen.BuildCount);

        var closedBtn = host.FindButtonByText("Closed");
        Assert.NotNull(closedBtn);
        host.Click(closedBtn!);
        Assert.Equal("closed", screen.ActiveNavId);
        Assert.Equal("c4790", screen.ActiveConversationId); // Andre Williams
        Assert.NotNull(host.FindBySlot("arc-support-closed-notice"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Return to Your inbox & click Daniel Kim's unread queue row
        var inboxBtn = host.FindButtonByText("Your inbox");
        Assert.NotNull(inboxBtn);
        host.Click(inboxBtn!);
        Assert.Equal("inbox", screen.ActiveNavId);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var danielRow = host.FindAllBySlot("arc-support-queue-row")
            .FirstOrDefault(e => string.Equals(e.GetAttribute("data-conversation-id"), "c4817", StringComparison.Ordinal));
        Assert.NotNull(danielRow);
        host.Click(danielRow!);
        Assert.Equal("c4817", screen.ActiveConversationId);
        Assert.False(screen.ActiveConversation!.Unread); // Cleared unread on open
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void DrawingSurface_PriorityToggle_And_ScreenshotLightbox_WorkWithSpringSettleAndZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        SupportConversation? screen = null;

        host.Mount(new SupportConversation
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        int buildsBefore = screen!.BuildCount;
        int paintsBefore = screen.PaintCount;

        // 1. Click Priority flag button directly on DrawingSurface
        Assert.True(screen.ActiveConversation!.Priority);
        Assert.True(screen.TryGetPriorityButtonRect(out var flagRect));
        var flagPt = new Point(surfRect.X + flagRect.Center.X, surfRect.Y + flagRect.Center.Y);
        host.ClickPoint(flagPt);

        Assert.False(screen.ActiveConversation.Priority);
        Assert.True(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Step clock until spring settles and verify 0 idle ticks afterward
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(screen.IsAnimationLoopActive);
        Assert.True(screen.PaintCount > paintsBefore);
        int settledTicks = screen.FrameTickCount;
        for (int i = 0; i < 8; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(settledTicks, screen.FrameTickCount);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Click front-desk-week-46.png vector screenshot card directly on DrawingSurface -> opens Lightbox
        Assert.True(screen.TryGetScreenshotCardRect(out var shotRect));
        var shotPt = new Point(surfRect.X + shotRect.Center.X, surfRect.Y + shotRect.Center.Y);
        host.ClickPoint(shotPt);

        Assert.True(screen.IsLightboxOpen);
        Assert.NotNull(host.FindBySlot("arc-support-lightbox"));
        Assert.Single(host.FindAll(static e => e is DrawingSurfaceElement)); // Strictly 1 DrawingSurface even with lightbox open
        Assert.Equal(buildsBefore, screen.BuildCount);

        var closeBtn = host.FindBySlot("arc-support-lightbox-close");
        Assert.NotNull(closeBtn);
        host.Click(closeBtn!);
        Assert.False(screen.IsLightboxOpen);
        Assert.Null(host.FindBySlot("arc-support-lightbox"));
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void Composer_Macros_Articles_InternalNotes_StatusSnoozeAssign_And_UndoToast_WorkWithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        SupportConversation? screen = null;
        string? lastSent = null;
        bool? lastResolved = null;

        host.Mount(new SupportConversation
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnSend = msg => lastSent = msg,
            OnResolve = closed => lastResolved = closed,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;

        // 1. Open Saved Replies picker & insert "Looking into it" -> verifies {first} substitution for Sofia
        var savedBtn = host.FindBySlot("arc-support-saved-replies-btn");
        Assert.NotNull(savedBtn);
        host.Click(savedBtn!);
        Assert.NotNull(host.FindBySlot("arc-support-saved-replies-menu"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var lookingBtn = host.FindButtonByText("Looking into it");
        Assert.NotNull(lookingBtn);
        host.Click(lookingBtn!);
        Assert.Contains("Thanks Sofia", screen.DraftText, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Open Help Article picker & attach "Change who receives invoices"
        var articleBtn = host.FindBySlot("arc-support-article-btn");
        Assert.NotNull(articleBtn);
        host.Click(articleBtn!);
        Assert.NotNull(host.FindBySlot("arc-support-article-menu"));

        var invoiceArtBtn = host.FindButtonByText("Change who receives invoices");
        Assert.NotNull(invoiceArtBtn);
        host.Click(invoiceArtBtn!);
        Assert.Equal("billing-email", screen.AttachedArticleId);
        Assert.NotNull(host.FindBySlot("arc-support-draft-chips"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Send reply -> invokes OnSend, appends agent message, clears draft
        int itemsBefore = screen.ActiveConversation!.Items.Count;
        var sendBtn = host.FindBySlot("arc-support-send-btn");
        Assert.NotNull(sendBtn);
        host.Click(sendBtn!);

        Assert.Equal(itemsBefore + 1, screen.ActiveConversation.Items.Count);
        var sentItem = screen.ActiveConversation.Items[^1];
        Assert.Equal("message", sentItem.Kind);
        Assert.Equal("agent", sentItem.From);
        Assert.Equal("billing-email", sentItem.ArticleId);
        Assert.NotNull(lastSent);
        Assert.Equal("", screen.DraftText);
        Assert.Null(screen.AttachedArticleId);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Switch to Internal Note mode & add internal team note
        var noteTabBtn = host.FindButtonByText("Note");
        Assert.NotNull(noteTabBtn);
        host.Click(noteTabBtn!);
        Assert.Equal("note", screen.ComposerMode);

        screen.SetDraftText("@Mateo confirmed fix ships Monday.");
        host.Frame();
        lastSent = null;
        var addNoteBtn = host.FindBySlot("arc-support-send-btn");
        Assert.NotNull(addNoteBtn);
        host.Click(addNoteBtn!);

        Assert.Null(lastSent); // Internal note never fires customer OnSend
        Assert.Equal("note", screen.ActiveConversation.Items[^1].Kind);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Close conversation -> shows closed notice + Undo toast -> click Undo restores open!
        var resolveBtn = host.FindBySlot("arc-support-resolve-btn");
        Assert.NotNull(resolveBtn);
        host.Click(resolveBtn!);
        Assert.Equal("closed", screen.ActiveConversation.Status);
        Assert.True(lastResolved);
        Assert.NotNull(host.FindBySlot("arc-support-closed-notice"));
        Assert.NotNull(host.FindBySlot("arc-support-toast"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var undoBtn = host.FindBySlot("arc-support-toast-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        Assert.Equal("open", screen.ActiveConversation.Status);
        Assert.False(screen.HasUndoToast);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 6. Snooze -> Tomorrow at 9:00 -> Unsnooze
        var snoozeBtn = host.FindBySlot("arc-support-snooze-btn");
        Assert.NotNull(snoozeBtn);
        host.Click(snoozeBtn!);
        var tomorrowBtn = host.FindButtonByText("Tomorrow at 9:00");
        Assert.NotNull(tomorrowBtn);
        host.Click(tomorrowBtn!);
        Assert.Equal("snoozed", screen.ActiveConversation.Status);
        Assert.Equal("Tomorrow at 9:00", screen.ActiveConversation.SnoozedUntil);

        var unsnoozeBtn = host.FindBySlot("arc-support-unsnooze-btn");
        Assert.NotNull(unsnoozeBtn);
        host.Click(unsnoozeBtn!);
        Assert.Equal("open", screen.ActiveConversation.Status);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 7. Reassign to Hannah Walsh -> Undo restores Jordan Reyes
        var assignBtn = host.FindBySlot("arc-support-assign-btn");
        Assert.NotNull(assignBtn);
        host.Click(assignBtn!);
        var hannahBtn = host.FindButtonByText("Hannah Walsh");
        Assert.NotNull(hannahBtn);
        host.Click(hannahBtn!);
        Assert.Equal("hannah", screen.ActiveConversation.Assignee);

        var undoAssignBtn = host.FindBySlot("arc-support-toast-undo");
        Assert.NotNull(undoAssignBtn);
        host.Click(undoAssignBtn!);
        Assert.Equal("jordan", screen.ActiveConversation.Assignee);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void CustomerContextPanel_And_KeyboardShortcuts_WorkWithZeroRebuildsAndReducedMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        SupportConversation? screen = null;

        host.Mount(new SupportConversation
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;

        // 1. Google Calendar Resync updates synced timestamp + adds activity & thread event
        int actBefore = screen.ActiveCustomer!.Activity.Count;
        int itemsBefore = screen.ActiveConversation!.Items.Count;
        var resyncBtn = host.FindBySlot("arc-support-resync-btn");
        Assert.NotNull(resyncBtn);
        host.Click(resyncBtn!);

        Assert.Equal("just now", screen.ActiveCustomer.Calendar!.Synced);
        Assert.Equal(actBefore + 1, screen.ActiveCustomer.Activity.Count);
        Assert.Equal(itemsBefore + 1, screen.ActiveConversation.Items.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Unlink & re-link KIT-2291 issue
        Assert.True(screen.IsActiveCustomerIssueLinked);
        var unlinkBtn = host.FindBySlot("arc-support-issue-toggle-btn");
        Assert.NotNull(unlinkBtn);
        host.Click(unlinkBtn!);
        Assert.False(screen.IsActiveCustomerIssueLinked);

        var relinkBtn = host.FindBySlot("arc-support-issue-toggle-btn");
        Assert.NotNull(relinkBtn);
        host.Click(relinkBtn!);
        Assert.True(screen.IsActiveCustomerIssueLinked);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Expand previous conversation accordion & edit customer note
        var pastBtns = host.FindAllBySlot("arc-support-past-btn");
        Assert.Equal(3, pastBtns.Count);
        host.Click(pastBtns[0]);
        Assert.Equal("true", host.FindAllBySlot("arc-support-past-btn")[0].GetAttribute("aria-expanded"));

        screen.UpdateCustomerNote("VIP Lisbon physio clinic — prefers Portuguese reminders.", markSaved: true);
        host.Frame();
        Assert.Contains("VIP Lisbon", screen.ActiveCustomer.Note, StringComparison.Ordinal);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Switch to Activity tab & filter Billing / Product
        var activityTabBtn = host.FindButtonByText("Activity");
        Assert.NotNull(activityTabBtn);
        host.Click(activityTabBtn!);
        Assert.Equal("activity", screen.CustomerTab);

        screen.SetActivityFilter("billing");
        host.Frame();
        Assert.Equal("billing", screen.ActivityFilter);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Keyboard shortcuts on focused DrawingSurface (j, k, n, r, e, ?, Escape)
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        surface.Focus();

        DispatchKey(host, PhysicalKey.KeyJ, "j");
        Assert.Equal("c4817", screen.ActiveConversationId); // Next conversation in inbox

        DispatchKey(host, PhysicalKey.KeyK, "k");
        Assert.Equal("c4821", screen.ActiveConversationId); // Back to Sofia

        DispatchKey(host, PhysicalKey.KeyN, "n");
        Assert.Equal("note", screen.ComposerMode);

        DispatchKey(host, PhysicalKey.KeyR, "r");
        Assert.Equal("reply", screen.ComposerMode);

        DispatchKey(host, PhysicalKey.Slash, "?");
        Assert.True(screen.IsShortcutsOpen);
        Assert.NotNull(host.FindBySlot("arc-support-shortcuts-dialog"));

        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.False(screen.IsShortcutsOpen);

        DispatchKey(host, PhysicalKey.KeyE, "e");
        Assert.Equal("closed", screen.ActiveConversation!.Status);
        DispatchKey(host, PhysicalKey.KeyE, "e");
        Assert.Equal("open", screen.ActiveConversation.Status);

        Assert.Equal(buildsBefore, screen.BuildCount);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(0, screen.FrameTickCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_AndOptionalSnapshotsExport()
    {
        // Wide Light
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            host.Mount(new SupportConversation { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }

        // Wide Dark
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new SupportConversation { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        // Narrow Light (420x840) + mobile queue drawer toggle
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            SupportConversation? screen = null;
            host.Mount(new SupportConversation { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => screen = s });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);

            var mobileQueueBtn = host.FindBySlot("arc-support-mobile-queue-btn");
            Assert.NotNull(mobileQueueBtn);
            host.Click(mobileQueueBtn!);
            Assert.NotNull(host.FindBySlot("arc-support-mobile-queue-drawer"));
            Assert.Equal(1, screen!.BuildCount);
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
                    Children = [new SupportConversation { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "support_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new SupportConversation { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "support_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new SupportConversation { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "support_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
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
