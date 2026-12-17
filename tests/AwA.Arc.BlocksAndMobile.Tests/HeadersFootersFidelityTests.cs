using System;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class HeadersFootersFidelityTests
{
    private static void AdvanceFrames(BlocksAndMobileHost host, int count, int stepMs = 16)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(stepMs));
            host.Frame();
        }
    }

    [Fact]
    public void SiteHeader_MegaPanel_ScrollHysteresis_And_ZeroRebuildSpringMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;

        host.Mount(new SiteHeader
        {
            Variant = SiteHeaderVariant.Mega,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = h => header = h,
        });

        Assert.NotNull(header);
        Assert.False(header!.IsScrolled);
        Assert.Null(header.OpenItemValue);

        // Scroll hysteresis: > threshold becomes solid, must return below threshold - 4 to go transparent
        header.UpdateScrollOffset(14);
        host.Frame();
        Assert.True(header.IsScrolled);

        header.UpdateScrollOffset(6);
        host.Frame();
        Assert.True(header.IsScrolled);

        header.UpdateScrollOffset(2);
        host.Frame();
        Assert.False(header.IsScrolled);

        // Open mega panel: spring height + glide animate with 0 DOM rebuilds and settle cleanly
        header.OpenPanel("product");
        host.Frame();
        Assert.Equal("product", header.OpenItemValue);

        int buildsOpen = header.BuildCount;
        AdvanceFrames(host, 60);
        Assert.Equal(buildsOpen, header.BuildCount);
        Assert.False(header.IsAnimationLoopActive);

        // Switch panel horizontally & close
        header.OpenPanel("resources");
        host.Frame();
        Assert.Equal("resources", header.OpenItemValue);
        header.ClosePanel();
        host.Frame();
        Assert.Null(header.OpenItemValue);
    }

    [Fact]
    public void SiteFooter_LogoVariant_ArchRevealsWithZeroRebuilds_And_StopsIdleTimer()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 680f);
        SiteFooter? footer = null;

        host.Mount(new SiteFooter
        {
            Variant = SiteFooterVariant.Logo,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = f => footer = f,
        });

        Assert.NotNull(footer);
        Assert.True(footer!.IsAnimationLoopActive);
        int buildsStart = footer.BuildCount;

        AdvanceFrames(host, 75);
        Assert.Equal(buildsStart, footer.BuildCount);
        Assert.False(footer.IsAnimationLoopActive);
    }

    [Fact]
    public void CtaSection_SplitSetupCompletesThreeSteps_And_BannerDismissesCleanly()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        CtaSection? split = null;

        host.Mount(new CtaSection
        {
            Variant = CtaVariant.Split,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = c => split = c,
        });

        Assert.NotNull(split);
        Assert.Equal(0, split!.CompletedSteps);

        AdvanceFrames(host, 200);
        Assert.Equal(3, split.CompletedSteps);
        Assert.False(split.IsAnimationLoopActive);

        // Replay resets cleanly to 0 and runs again
        split.ReplaySetup();
        host.Frame();
        Assert.Equal(0, split.CompletedSteps);

        // Banner variant dismisses and restores
        CtaSection? banner = null;
        bool dismissedFired = false;
        host.Mount(new CtaSection
        {
            Key = "cta-banner",
            Variant = CtaVariant.Banner,
            IsDismissible = true,
            MotionLevel = ArcMotionLevel.Full,
            OnDismiss = () => dismissedFired = true,
            OnReady = c => banner = c,
        });

        Assert.NotNull(banner);
        Assert.True(banner!.IsOpen);
        banner.Dismiss();
        AdvanceFrames(host, 50);
        Assert.False(banner.IsOpen);
        Assert.True(dismissedFired);
        Assert.False(banner.IsAnimationLoopActive);

        banner.Show();
        host.Frame();
        Assert.True(banner.IsOpen);
    }

    [Fact]
    public void NewsletterSignup_ValidatesEmail_SubscribesAndDropsUpcomingIssue_And_Resets()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        NewsletterSignup? nl = null;
        string? subscribed = null;

        host.Mount(new NewsletterSignup
        {
            Variant = NewsletterVariant.Inline,
            MotionLevel = ArcMotionLevel.Full,
            OnSubscribed = e => subscribed = e,
            OnReady = n => nl = n,
        });

        Assert.NotNull(nl);
        Assert.Equal(NewsletterPhase.Idle, nl!.Phase);

        // Invalid email triggers error + 360ms shake, stays Idle
        nl.Submit("not-an-email");
        host.Frame();
        Assert.Equal(NewsletterPhase.Idle, nl.Phase);
        AdvanceFrames(host, 35);
        Assert.False(nl.IsAnimationLoopActive);

        // Valid email transitions Sending -> Done, drops Issue 149 with zero per-frame rebuilds during spring flight
        nl.Submit("maya@northwind.co");
        host.Frame();
        Assert.Equal(NewsletterPhase.Sending, nl.Phase);

        // Simulated 1100ms send completes
        AdvanceFrames(host, 75);
        Assert.Equal(NewsletterPhase.Done, nl.Phase);
        Assert.Equal("maya@northwind.co", nl.SubscribedEmail);
        Assert.Equal("maya@northwind.co", subscribed);

        int buildsAfterDone = nl.BuildCount;
        AdvanceFrames(host, 55);
        Assert.Equal(buildsAfterDone, nl.BuildCount);
        Assert.False(nl.IsAnimationLoopActive);

        // Reset returns cleanly to Idle
        nl.Reset();
        host.Frame();
        Assert.Equal(NewsletterPhase.Idle, nl.Phase);
        Assert.Null(nl.SubscribedEmail);
    }

    [Fact]
    public void FooterMarquee_KineticStrip_ZeroRebuilds_And_ReducedMotionZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        FooterMarquee? marquee = null;

        host.Mount(new FooterMarquee
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = m => marquee = m,
        });

        Assert.NotNull(marquee);
        Assert.False(marquee!.IsPaused);
        Assert.True(marquee.IsAnimationLoopActive);

        int buildsBefore = marquee.BuildCount;
        marquee.ApplyScrollDelta(450);
        AdvanceFrames(host, 60);
        Assert.Equal(buildsBefore, marquee.BuildCount);

        // Pausing settles impulses and stops the animation loop cleanly
        marquee.TogglePause();
        host.Frame();
        Assert.True(marquee.IsPaused);
        AdvanceFrames(host, 180);
        Assert.False(marquee.IsAnimationLoopActive);

        // Reduced motion never starts an idle timer
        FooterMarquee? reduced = null;
        host.Mount(new FooterMarquee
        {
            Key = "fm-reduced",
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = m => reduced = m,
        });

        Assert.NotNull(reduced);
        AdvanceFrames(host, 15);
        Assert.False(reduced!.IsAnimationLoopActive);
    }
}
