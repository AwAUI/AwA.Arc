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
public sealed class HelpCenterFidelityTests
{
    [Fact]
    public void OfficialDataset_Search_Metrics_And_Sparkline_MatchReferenceSpec()
    {
        Assert.Equal("Nov 12, 2026", HelpCenter.DefaultTodayLabel);
        Assert.Equal(6, HelpCenter.DefaultCategories.Count);
        Assert.Equal(21, HelpCenter.DefaultArticles.Count);
        Assert.Equal(8, HelpCenter.DefaultSearches.Count);
        Assert.Equal(5, HelpCenter.DefaultMissedSearches.Count);
        Assert.Equal(8, HelpCenter.DefaultFeedback.Count);
        Assert.Equal(3, HelpCenter.DefaultSuggestions.Count);

        Assert.Equal(16, HelpCenter.DefaultArticles.Count(a => a.Status == HelpCenterArticleStatus.Published));
        Assert.Equal(3, HelpCenter.DefaultArticles.Count(a => a.Status == HelpCenterArticleStatus.Review));
        Assert.Equal(2, HelpCenter.DefaultArticles.Count(a => a.Status == HelpCenterArticleStatus.Draft));
        Assert.Equal(11, HelpCenter.DefaultArticles.Count(a => a.Status == HelpCenterArticleStatus.Published && HelpCenter.IsReviewedThisQuarter(a)));
        Assert.Equal(6, HelpCenter.DefaultFeedback.Count(f => !f.Resolved));
        Assert.Equal(2, HelpCenter.DefaultFeedback.Count(f => f.Resolved));

        var sso = HelpCenter.DefaultArticles.First(a => a.Id == "sso");
        Assert.Equal(92, HelpCenter.ComputeHelpfulnessPercent(sso));
        Assert.True(HelpCenter.IsReviewedThisQuarter(sso));
        Assert.Equal(HelpCenterVisibility.Customers, sso.Visibility);

        var reset = HelpCenter.DefaultArticles.First(a => a.Id == "reset-password");
        Assert.False(HelpCenter.IsReviewedThisQuarter(reset));

        var draft = HelpCenter.DefaultArticles.First(a => a.Id == "tax-id");
        Assert.Null(HelpCenter.ComputeHelpfulnessPercent(draft));

        Assert.Equal("5.1k", HelpCenter.FormatCompactViews(5120));
        Assert.Equal("3k", HelpCenter.FormatCompactViews(3000));
        Assert.Equal("12k", HelpCenter.FormatCompactViews(12400));
        Assert.Equal("640", HelpCenter.FormatCompactViews(640));
        Assert.Equal("0", HelpCenter.FormatCompactViews(0));

        var ssoResults = HelpCenter.SearchArticles("saml", HelpCenter.DefaultArticles);
        Assert.NotEmpty(ssoResults);
        Assert.Equal("sso", ssoResults[0].Id);

        var slackResults = HelpCenter.SearchArticles("slack", HelpCenter.DefaultArticles);
        Assert.NotEmpty(slackResults);
        Assert.Equal("connect-slack", slackResults[0].Id);

        var spark = HelpCenter.ComputeDailyViewSparkline("sso", sso.Views);
        Assert.Equal(14, spark.Length);
        Assert.True(spark.Sum() > 1000);
        Assert.Equal(spark, HelpCenter.ComputeDailyViewSparkline("sso", sso.Views));
    }

    [Fact]
    public void Studio_Navigation_Filters_CanvasPointer_Reorder_And_Shortcuts_WithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        HelpCenter? screen = null;

        host.Mount(new HelpCenter
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-help-center"));
        Assert.Equal("articles", screen!.ActivePage);
        Assert.Equal("sso", screen.SelectedArticleId);
        Assert.Equal(16, screen.PublishedCount);
        Assert.Equal(5, screen.UnreviewedLiveCount);
        Assert.Equal(6, screen.OpenFeedbackCount);
        Assert.False(screen.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the status breakdown & 14-day views sparkline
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

        // 2. Collection filter, status tabs, sort cycle, quarterly review & mine toggle
        host.Click(host.FindBySlot("arc-hc-col-billing")!);
        Assert.Equal("billing", screen.ActiveCollectionId);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-breadcrumb")!);
        Assert.Null(screen.ActiveCollectionId);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-status-draft")!);
        Assert.Equal("draft", screen.StatusFilter);
        Assert.NotNull(host.FindBySlot("arc-hc-row-tax-id"));
        Assert.Null(host.FindBySlot("arc-hc-row-sso"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-status-all")!);
        Assert.Equal("all", screen.StatusFilter);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-sort")!);
        Assert.Equal("updated", screen.SortBy);
        host.Click(host.FindBySlot("arc-hc-sort")!);
        Assert.Equal("views", screen.SortBy);
        host.Click(host.FindBySlot("arc-hc-sort")!);
        Assert.Equal("rating", screen.SortBy);
        host.Click(host.FindBySlot("arc-hc-sort")!);
        Assert.Equal("order", screen.SortBy);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-review-start")!);
        Assert.True(screen.OnlyUnreviewed);
        Assert.Equal("keyboard-shortcuts", screen.SelectedArticleId);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-chip-unreviewed")!);
        Assert.False(screen.OnlyUnreviewed);
        host.Click(host.FindBySlot("arc-hc-status-all")!);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-filter-mine")!);
        Assert.True(screen.OnlyMine);
        host.Click(host.FindBySlot("arc-hc-chip-mine")!);
        Assert.False(screen.OnlyMine);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Direct pointer hover & click on the retained DrawingSurface
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();
        Assert.True(screen.TryGetSegmentRect("review", out var revRect));
        Assert.True(screen.TryGetSparkBarRect(13, out var sparkRect));

        var revPt = new Point(surfRect.X + revRect.X + revRect.Width * 0.5f, surfRect.Y + revRect.Y + revRect.Height * 0.5f);
        var sparkPt = new Point(surfRect.X + sparkRect.X + sparkRect.Width * 0.5f, surfRect.Y + sparkRect.Y + sparkRect.Height * 0.5f);

        int paintsBeforeHover = screen.PaintCount;
        DispatchPointer(host, RawPointerEventType.Move, sparkPt, PointerButtons.None, PointerButtons.None);
        host.Frame();
        Assert.True(screen.PaintCount > paintsBeforeHover);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.ClickPoint(revPt);
        Assert.Equal("review", screen.StatusFilter);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Clicking active segment again resets to "all"
        host.ClickPoint(revPt);
        Assert.Equal("all", screen.StatusFilter);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Live search + clear
        screen.SetSearchQuery("GitHub");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-hc-row-github"));
        Assert.Null(host.FindBySlot("arc-hc-row-sso"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-search-clear")!);
        Assert.Equal("", screen.SearchQuery);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Keyboard navigation, Alt+Arrow reorder, N new draft, and Escape
        screen.SelectArticle("create-workspace");
        host.Frame();
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);

        var rootEl = host.FindBySlot("arc-screen-help-center")!;
        rootEl.Focus();
        host.Frame();

        // Alt+ArrowDown moves create-workspace below invite-teammates inside "start"
        DispatchKey(host, PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Alt);
        var startIds = screen.Articles.Where(a => a.CategoryId == "start").Select(a => a.Id).ToList();
        Assert.Equal("invite-teammates", startIds[0]);
        Assert.Equal("create-workspace", startIds[1]);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // ArrowUp moves selection up to invite-teammates and animates 14-day sparkline
        DispatchKey(host, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal("invite-teammates", screen.SelectedArticleId);
        Assert.True(screen.IsAnimationLoopActive);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Key N creates new draft article
        int countBeforeN = screen.Articles.Count;
        DispatchKey(host, PhysicalKey.KeyN, "n");
        Assert.Equal(countBeforeN + 1, screen.Articles.Count);
        Assert.Equal(HelpCenterArticleStatus.Draft, screen.SelectedArticle.Status);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void Authoring_PublishUndo_InsightsDetails_HelpSite_SearchInsights_And_Feedback_WithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        HelpCenter? screen = null;

        host.Mount(new HelpCenter
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;

        // 1. Authoring new article + Publish + Undo
        host.Click(host.FindBySlot("arc-hc-new-article")!);
        string draftId = screen.SelectedArticleId;
        Assert.True(screen.SelectedArticle.Editable);
        Assert.Equal(HelpCenterArticleStatus.Draft, screen.SelectedArticle.Status);

        screen.UpdateArticle(draftId, title: "Configure custom webhooks", summary: "Send signed events to your backend.", body: "Open Settings, then Webhooks.\n\nPaste your HTTPS endpoint and save.");
        host.Frame();
        Assert.Equal("Configure custom webhooks", screen.SelectedArticle.Title);

        host.Click(host.FindBySlot("arc-hc-publish-toggle")!);
        Assert.Equal(HelpCenterArticleStatus.Published, screen.SelectedArticle.Status);
        Assert.False(screen.SelectedArticle.Editable);
        Assert.Single(screen.SelectedArticle.Sections);
        Assert.Equal(2, screen.SelectedArticle.Sections[0].Paragraphs.Count);
        Assert.True(screen.HasUndoToast);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(host.FindBySlot("arc-hc-toast-undo")!);
        Assert.Equal(HelpCenterArticleStatus.Draft, screen.SelectedArticle.Status);
        Assert.True(screen.SelectedArticle.Editable);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Insights panel: TOC jump, Visibility toggle, Mark reviewed + Undo, Copy link
        screen.SelectArticle("reset-password");
        host.Frame();
        SettleClock(host, 90);

        host.Click(host.FindBySlot("arc-hc-toc-sso")!);
        Assert.Equal("sso", screen.ActiveSectionId);

        host.Click(host.FindBySlot("arc-hc-vis-customers")!);
        Assert.Equal(HelpCenterVisibility.Customers, screen.SelectedArticle.Visibility);

        int dueBefore = screen.UnreviewedLiveCount;
        host.Click(host.FindBySlot("arc-hc-mark-reviewed")!);
        Assert.Equal(dueBefore - 1, screen.UnreviewedLiveCount);
        Assert.True(screen.HasUndoToast);
        SettleClock(host, 90);

        host.Click(host.FindBySlot("arc-hc-toast-undo")!);
        Assert.Equal(dueBefore, screen.UnreviewedLiveCount);
        SettleClock(host, 90);

        host.Click(host.FindBySlot("arc-hc-copy-link")!);
        Assert.True(screen.IsLinkCopied);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Help site preview: search suggestions, topic drilldown, article feedback, contact support
        host.Click(host.FindBySlot("arc-hc-nav-site")!);
        Assert.Equal("site", screen.ActivePage);
        Assert.Equal("home", screen.SiteViewKind);

        host.Click(host.FindBySlot("arc-hc-site-suggest-0")!);
        Assert.Equal("invoice", screen.SiteSearchQuery);
        Assert.NotNull(host.FindBySlot("arc-hc-site-result-download-invoices"));

        // Clear hero search so topic cards sit above the fold, then drill into a topic and short article
        screen.SetSiteSearchQuery("");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-hc-site-contact"));
        screen.SendContactSupport();
        host.Frame();
        Assert.True(screen.IsSupportRequestSent);

        host.Click(host.FindBySlot("arc-hc-site-topic-start")!);
        Assert.Equal("category", screen.SiteViewKind);
        Assert.Equal("start", screen.SiteViewTargetId);

        host.Click(host.FindBySlot("arc-hc-site-article-keyboard-shortcuts")!);
        Assert.Equal("article", screen.SiteViewKind);
        Assert.Equal("keyboard-shortcuts", screen.SiteViewTargetId);

        int openFbBefore = screen.OpenFeedbackCount;
        host.Click(host.FindBySlot("arc-hc-site-fb-no")!);
        screen.SubmitSiteFeedback("keyboard-shortcuts", false, "Add Vim navigation shortcuts too.");
        host.Frame();
        Assert.Equal(openFbBefore + 1, screen.OpenFeedbackCount);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Search insights: range switcher + Draft article from missed search + Undo
        host.Click(host.FindBySlot("arc-hc-nav-insights")!);
        Assert.Equal("insights", screen.ActivePage);

        host.Click(host.FindBySlot("arc-hc-range-7d")!);
        Assert.Equal("7d", screen.InsightsRange);
        host.Click(host.FindBySlot("arc-hc-range-90d")!);
        Assert.Equal("90d", screen.InsightsRange);

        int missedBefore = screen.MissedSearches.Count;
        host.Click(host.FindBySlot("arc-hc-draft-missed-dark-mode")!);
        Assert.Equal("articles", screen.ActivePage);
        Assert.Equal("Dark mode", screen.SelectedArticle.Title);
        Assert.Equal(missedBefore - 1, screen.MissedSearches.Count);
        Assert.True(screen.HasUndoToast);
        SettleClock(host, 90);

        host.Click(host.FindBySlot("arc-hc-toast-undo")!);
        Assert.Equal(missedBefore, screen.MissedSearches.Count);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Feedback inbox: Resolve + Undo + Filter tabs
        host.Click(host.FindBySlot("arc-hc-nav-feedback")!);
        Assert.Equal("feedback", screen.ActivePage);

        int openBeforeResolve = screen.OpenFeedbackCount;
        host.Click(host.FindBySlot("arc-hc-fb-toggle-f1")!);
        Assert.Equal(openBeforeResolve - 1, screen.OpenFeedbackCount);
        Assert.True(screen.HasUndoToast);

        host.Click(host.FindBySlot("arc-hc-toast-undo")!);
        Assert.Equal(openBeforeResolve, screen.OpenFeedbackCount);

        host.Click(host.FindBySlot("arc-hc-fb-filter-resolved")!);
        Assert.Equal("resolved", screen.FeedbackFilter);
        host.Click(host.FindBySlot("arc-hc-fb-filter-all")!);
        Assert.Equal("all", screen.FeedbackFilter);
        host.Click(host.FindBySlot("arc-hc-fb-filter-open")!);
        Assert.Equal("open", screen.FeedbackFilter);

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
            HelpCenter? screen = null;
            host.Mount(new HelpCenter
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = s => screen = s,
            });
            Assert.NotNull(screen);
            int builds = screen!.BuildCount;

            // Mutations under Reduced motion snap immediately with zero animation ticks
            screen.SelectArticle("invite-teammates");
            host.Frame();
            Assert.False(screen.IsAnimationLoopActive);
            Assert.Equal(0, screen.FrameTickCount);
            Assert.Equal(builds, screen.BuildCount);

            // Narrow article list overlay & insights drawer toggle cleanly
            host.Click(host.FindBySlot("arc-hc-narrow-list-toggle")!);
            Assert.True(screen.IsNarrowListOpen);
            Assert.NotNull(host.FindBySlot("arc-hc-narrow-list"));
            host.Click(host.FindBySlot("arc-hc-row-create-workspace")!);
            Assert.Equal("create-workspace", screen.SelectedArticleId);
            Assert.False(screen.IsNarrowListOpen);
            Assert.Equal(builds, screen.BuildCount);

            host.Click(host.FindBySlot("arc-hc-narrow-insights-toggle")!);
            Assert.True(screen.IsNarrowInsightsOpen);
            Assert.NotNull(host.FindBySlot("arc-hc-narrow-insights"));
            host.Click(host.FindBySlot("arc-hc-narrow-insights-close")!);
            Assert.False(screen.IsNarrowInsightsOpen);
            Assert.Equal(builds, screen.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 3000);
        }

        // 2. Wide Dark theme
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new HelpCenter { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }

        // 3. Optional PNG snapshot export when AWA_SCREEN_SNAPSHOT_DIR is configured
        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // Wide Light (1280x820, default SSO article with docked Insights panel)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new HelpCenter { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "help_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Wide Dark (1280x820, Help site preview or Connect Slack article in Dark mode)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                HelpCenter? hc = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new HelpCenter { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => hc = s }],
                });
                hc!.SelectArticle("connect-slack");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "help_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // Narrow Light (420x840)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new HelpCenter { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "help_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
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
