using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class MorphNavFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void MorphNavTokens_AndSprings_MatchOfficialSpecification()
    {
        Assert.Equal(56.0, MorphNavTokens.BarHeight);
        Assert.Equal(46.0, MorphNavTokens.CompactBarHeight);
        Assert.Equal(36.0, MorphNavTokens.ItemHeight);
        Assert.Equal(32.0, MorphNavTokens.CompactItemHeight);
        Assert.Equal(14.0, MorphNavTokens.ItemPaddingX);
        Assert.Equal(11.0, MorphNavTokens.CompactItemPaddingX);
        Assert.Equal(26.0, MorphNavTokens.BrandMarkSize);
        Assert.Equal(0.92, MorphNavTokens.BrandMarkCompactScale);
        Assert.Equal(700.0, MorphNavTokens.FaceMaxWidth);
        Assert.Equal(16.0, MorphNavTokens.FaceGutter);
        Assert.Equal(20.0, MorphNavTokens.DividerInset);
        Assert.Equal(216.0, MorphNavTokens.FeatureWidth);
        Assert.Equal(248.0, MorphNavTokens.LinkColumnWidth);
        Assert.Equal(544.0, MorphNavTokens.SearchWidth);
        Assert.Equal(720.0, MorphNavTokens.DefaultCollapseBelow);
        Assert.Equal(420.0, MorphNavTokens.TinyViewportWidth);
        Assert.Equal(22.0, MorphNavTokens.OpenCornerRadius);

        Assert.Equal(SpringSpec.FromVisual(0.44, 0.06), MorphNavTokens.GrowSpring);
        Assert.Equal(SpringSpec.FromVisual(0.35, 0.0), MorphNavTokens.ShrinkSpring);
        Assert.Equal(SpringSpec.FromVisual(0.30, 0.05), MorphNavTokens.GlideSpring);
        Assert.Equal(SpringSpec.FromVisual(0.40, 0.0), MorphNavTokens.SlideSpring);
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.0), MorphNavTokens.CompactSpring);

        Assert.Equal(4.0, MorphNavTokens.BlurPx);
        Assert.Equal(20.0, MorphNavTokens.SlideInPx);
        Assert.Equal(10.0, MorphNavTokens.SlideOutPx);
        Assert.Equal(4.0, MorphNavTokens.DropInPx);
        Assert.Equal(2.0, MorphNavTokens.LiftOutPx);
        Assert.Equal(0.96, MorphNavTokens.BarScale);
        Assert.Equal(0.97, MorphNavTokens.SearchScale);
        Assert.Equal(60.0, MorphNavTokens.OpenIntentMs);
        Assert.Equal(180.0, MorphNavTokens.CloseIntentMs);

        // Derived palette in Light & Dark
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var lightPal = MorphNavTokens.ResolvePalette(lightTokens);
        Assert.InRange(lightPal.SurfaceColor.A, 0.93f, 0.95f);
        Assert.InRange(lightPal.HighlightColor.A, 0.04f, 0.05f);
        Assert.InRange(lightPal.LinkHoverColor.A, 0.03f, 0.04f);

        var opaquePal = MorphNavTokens.ResolvePalette(lightTokens, reduceTransparency: true);
        Assert.Equal(lightTokens.SurfaceRaised, opaquePal.SurfaceColor);
    }

    [Fact]
    public void MorphNavSearch_FourTierRanking_AndLimits_MatchOfficialAlgorithm()
    {
        var entries = BuildLanternSearchEntries();
        var results = new List<MorphNavSearchEntry>();

        // Empty query returns first 5 suggested entries in order
        MorphNavSearch.Rank(entries, "", results);
        Assert.Equal(5, results.Count);
        Assert.Equal("Notebooks", results[0].Label);
        Assert.Equal("Changelog", results[4].Label);

        // Tier 0 (label prefix) beats Tier 1 (word prefix), Tier 2 (label contains), Tier 3 (description/group/keywords)
        var tierEntries = new List<MorphNavSearchEntry>
        {
            new() { Label = "Billing Guide", Description = "About map routing", Keywords = "maps" }, // tier 3
            new() { Label = "Heatmaps", Description = "Density" },                                  // tier 2
            new() { Label = "Trail Maps", Description = "Offline" },                                // tier 1
            new() { Label = "Maps", Description = "Pin notes" },                                    // tier 0
        };
        MorphNavSearch.Rank(tierEntries, "map", results);
        Assert.Equal(4, results.Count);
        Assert.Equal("Maps", results[0].Label);
        Assert.Equal("Trail Maps", results[1].Label);
        Assert.Equal("Heatmaps", results[2].Label);
        Assert.Equal("Billing Guide", results[3].Label);

        // Keyword match ("billing" -> Pricing)
        MorphNavSearch.Rank(entries, "billing", results);
        Assert.Single(results);
        Assert.Equal("Pricing", results[0].Label);

        // Capped at MaxResults (6)
        MorphNavSearch.Rank(entries, "a", results);
        Assert.True(results.Count <= MorphNavSearch.MaxResults);
    }

    [Fact]
    public void MorphNavAnimator_SpringsGrowShrink_DirectionalSlide_Compact_AndReducedMotion()
    {
        var anim = new MorphNavAnimator();
        anim.MoveSurface(460, 56, 28, ArcMotionLevel.Full, animate: false);
        anim.SetShadowOpen(false, ArcMotionLevel.Full, animate: false);

        // Grow to panel: selects GrowSpring
        anim.MoveSurface(700, 340, 22, ArcMotionLevel.Full, animate: true);
        anim.SetShadowOpen(true, ArcMotionLevel.Full, animate: true);
        Assert.Equal(MorphNavTokens.GrowSpring, anim.LastSurfaceSpring);
        Assert.True(anim.IsSurfaceMorphing);

        // Mid-flight at 96 ms (6 frames)
        for (int i = 0; i < 6; i++) anim.Step(0.016, ArcMotionLevel.Full);
        Assert.InRange(anim.SurfaceWidth, 490.0, 695.0);
        Assert.InRange(anim.SurfaceHeight, 95.0, 330.0);
        Assert.InRange(anim.SurfaceRadius, 22.0, 28.0);
        Assert.InRange(anim.ShadowElevation, 0.1, 0.9);

        // Settle
        for (int i = 0; i < 60; i++) anim.Step(0.016, ArcMotionLevel.Full);
        Assert.Equal(700.0, anim.SurfaceWidth, 1);
        Assert.Equal(340.0, anim.SurfaceHeight, 1);
        Assert.Equal(22.0, anim.SurfaceRadius, 1);
        Assert.Equal(1.0, anim.ShadowElevation, 2);

        // Shrink back to bar: selects ShrinkSpring
        anim.MoveSurface(460, 56, 28, ArcMotionLevel.Full, animate: true);
        Assert.Equal(MorphNavTokens.ShrinkSpring, anim.LastSurfaceSpring);

        // Gliding highlight springs from item 0 to item 1
        anim.MoveHighlight(0, 0, 88, 36, ArcMotionLevel.Full, animate: true);
        Assert.Equal(0.0, anim.HighlightX, 2);
        anim.MoveHighlight(92, 0, 74, 36, ArcMotionLevel.Full, animate: true);
        for (int i = 0; i < 4; i++) anim.Step(0.016, ArcMotionLevel.Full);
        Assert.InRange(anim.HighlightX, 10.0, 88.0);

        // Directional face slide + blur crossfade
        var f1 = anim.GetOrCreatePanelFace("platform");
        var f2 = anim.GetOrCreatePanelFace("teams");
        f1.JumpRest(shown: true);
        f2.JumpRest(shown: false);
        f1.Hide(-MorphNavTokens.SlideOutPx, 0, 1.0, MorphNavTokens.ExitFadeSec, ArcMotionLevel.Full);
        f2.Show(MorphNavTokens.SlideInPx, 0, 1.0, MorphNavTokens.EnterDelaySec, ArcMotionLevel.Full);
        Assert.Equal(MorphNavTokens.SlideInPx, f2.OffsetX, 2);
        for (int i = 0; i < 4; i++) anim.Step(0.016, ArcMotionLevel.Full);
        Assert.True(f1.OffsetX < 0 && f1.Opacity < 0.8);
        Assert.True(f2.OffsetX > 0 && f2.OffsetX < MorphNavTokens.SlideInPx);
        Assert.True(f2.Blur > 0.2 && f2.Blur <= MorphNavTokens.BlurPx);

        // Reduced motion: keeps fade, drops slide offset & blur
        var reducedFace = anim.GetOrCreatePanelFace("reduced");
        reducedFace.JumpRest(shown: false);
        reducedFace.Show(MorphNavTokens.SlideInPx, 0, 1.0, MorphNavTokens.EnterDelaySec, ArcMotionLevel.Reduced);
        anim.Step(0.064, ArcMotionLevel.Reduced);
        Assert.Equal(0.0, reducedFace.OffsetX, 3);
        Assert.Equal(0.0, reducedFace.Blur, 3);
        Assert.InRange(reducedFace.Opacity, 0.1, 0.99);

        // Off motion: jumps immediately
        var offFace = anim.GetOrCreatePanelFace("off");
        offFace.JumpRest(shown: false);
        offFace.Show(MorphNavTokens.SlideInPx, 0, 1.0, MorphNavTokens.EnterDelaySec, ArcMotionLevel.Off);
        Assert.Equal(1.0, offFace.Opacity, 3);
        Assert.Equal(0.0, offFace.OffsetX, 3);
    }

    [Fact]
    public void MorphNav_FullInteractionLifecycle_HoverIntent_Search_Keyboard_Folded_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 960f, height: 680f);

        MorphNav? nav = null;
        var navigated = new List<MorphNavNavigateEvent>();
        int actionClicks = 0;

        var outside = new Div
        {
            Style = "position:absolute;left:16px;bottom:16px;width:90px;height:36px;",
            Children = [new UIText("Outside")],
        };
        outside.Attributes["data-slot"] = "outside-target";

        host.Mount(new Div
        {
            Class = "relative w-full h-full bg-background",
            Style = "padding-top:16px;",
            Children =
            [
                new MorphNav
                {
                    BrandName = "Lantern",
                    ActionLabel = "Get started",
                    SearchPlaceholder = "Search Lantern",
                    Items = BuildLanternItems(),
                    SearchEntries = BuildLanternSearchEntries(),
                    OnNavigate = navigated.Add,
                    OnActionInvoked = () => actionClicks++,
                    OnReady = n => nav = n,
                },
                outside,
            ],
        });

        Assert.NotNull(nav);
        var root = host.FindBySlot("arc-morph-nav")!;
        Assert.Equal("idle", root.GetAttribute("data-state"));

        // Capture persistent DrawingSurfaces before animation
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 2, $"Expected persistent DrawingSurfaces, found {surfacesBefore.Count}");

        // 1. Hover intent (60 ms delay before opening from closed bar)
        var items = host.FindAllBySlot("arc-morph-nav-item");
        Assert.Equal(4, items.Count);
        host.MoveTo(items[0]);
        Assert.Null(nav!.OpenValue);
        Assert.True(nav.IsOpenPending);

        // Advance 70 ms -> Platform panel opens!
        host.AdvanceClock(70);
        Assert.Equal("platform", nav.OpenValue);
        Assert.Equal("open", root.GetAttribute("data-state"));

        // Mid-morph animation ticks: ZERO DOM rebuilds (exact same DrawingSurfaceElement instances)
        for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        Assert.True(nav.CurrentSurfaceSize.Height > 120f, $"Expected expanded height, got {nav.CurrentSurfaceSize.Height}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Hover neighbour "Teams" while already open -> switches IMMEDIATELY (no 60 ms wait)
        host.MoveTo(items[1]);
        Assert.Equal("teams", nav.OpenValue);
        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Hover plain item "Pricing" -> closes panel immediately
        host.MoveTo(items[3]);
        Assert.Null(nav.OpenValue);

        // 4. Open via click & test outside click closes it
        host.Click(items[0]);
        Assert.Equal("platform", nav.OpenValue);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("outside-target")!);
        Assert.Null(nav.OpenValue);

        // 5. Hover intent close delay (180 ms when pointer leaves surface)
        host.Click(items[1]);
        Assert.Equal("teams", nav.OpenValue);
        host.MoveTo(new Point(20f, 650f));
        Assert.Equal("teams", nav.OpenValue);
        Assert.True(nav.IsClosePending);
        host.AdvanceClock(200);
        Assert.Null(nav.OpenValue);

        // 6. Keyboard navigation on triggers (ArrowRight, ArrowDown, Escape)
        items[0].Focus();
        host.Frame();
        host.KeyDown(items[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(items[1], host.Focused);
        host.KeyDown(items[1], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("teams", nav.OpenValue);
        host.KeyDown(host.Focused, PhysicalKey.Escape, "Escape");
        Assert.Null(nav.OpenValue);
        Assert.Same(items[1], host.Focused);

        // 7. Inline search: open, verify 5 suggestions, type "billing" -> 1 result, Enter invokes Navigate
        host.Click(host.FindBySlot("arc-morph-nav-search")!);
        Assert.True(nav.IsSearchOpen);
        Assert.Equal("search", root.GetAttribute("data-state"));
        Assert.Equal(5, nav.Results.Count);

        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        var searchInput = host.FindBySlot("arc-morph-nav-search-input")!;
        searchInput.Focus();
        host.Frame();
        host.TypeText("billing");
        Assert.Single(nav.Results);
        Assert.Equal("Pricing", nav.Results[0].Label);

        host.KeyDown(searchInput, PhysicalKey.Enter, "Enter");
        Assert.False(nav.IsSearchOpen);
        Assert.Single(navigated);
        Assert.Equal("Pricing", navigated[0].Label);

        // Allow bar crossfade/scale back in before clicking CTA
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);

        // 8. CTA click
        host.Click(host.FindBySlot("arc-morph-nav-cta")!);
        Assert.Equal(1, actionClicks);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MorphNav_FoldedBelowCollapseBelow_ShowsSingleMenuTriggerAndGroupedMenu()
    {
        using var host = new SpecialTestHost(width: 460f, height: 520f);
        MorphNav? nav = null;
        MorphNavNavigateEvent? chosen = null;

        host.Mount(new Div
        {
            Class = "relative w-full h-full bg-background",
            Style = "padding-top:14px;",
            Children =
            [
                new MorphNav
                {
                    BrandName = "Lantern",
                    ActionLabel = "Get started",
                    ViewportWidth = 460.0,
                    Items = BuildLanternItems(),
                    SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                    OnNavigate = e => chosen = e,
                    OnReady = n => nav = n,
                },
            ],
        });

        Assert.NotNull(nav);
        Assert.True(nav!.IsCollapsed);
        var menuTrigger = host.FindBySlot("arc-morph-nav-menu-trigger");
        Assert.NotNull(menuTrigger);
        Assert.Empty(host.FindAllBySlot("arc-morph-nav-item"));
        Assert.Null(host.FindBySlot("arc-morph-nav-search"));

        host.Click(menuTrigger!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(MorphNav.MenuFaceKey, nav.OpenKeyInternal);
        Assert.True(nav.CurrentSurfaceSize.Height > 180f);

        var menuLinks = host.FindAllBySlot("arc-morph-nav-menu-link");
        Assert.NotEmpty(menuLinks);
        host.Click(menuLinks[0]);
        Assert.NotNull(chosen);
        Assert.Equal("Notebooks", chosen!.Label);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MorphNav_VisualVerification_Generates2xRetinaScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light: Full Lantern bar + Compact bar + Current plain-item docs bar
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphNav_default.png"),
            width: 820f,
            height: 460f,
            appearance: ArcAppearance.Light,
            rootNode: BuildDefaultShotStage(ArcAppearance.Light));

        // 2. Interactive Light: Open Lantern "Platform" panel (2-col links + Harbour dusk 16:10 story + footer link)
        //    and inline Search bar open below
        MorphNav? panelNav = null;
        MorphNav? searchNav = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphNav_interactive.png"),
            width: 820f,
            height: 820f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveShotStage(n => panelNav = n, n => searchNav = n),
            interact: (root, clock, runFrames) =>
            {
                panelNav?.Open("platform");
                searchNav?.OpenSearch();
                runFrames();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode: Open Lantern "Teams" panel (Lagoon 16:10 story) + Folded responsive Menu below
        MorphNav? darkPanelNav = null;
        MorphNav? darkFoldedNav = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphNav_dark.png"),
            width: 820f,
            height: 880f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildDarkShotStage(n => darkPanelNav = n, n => darkFoldedNav = n),
            interact: (root, clock, runFrames) =>
            {
                darkPanelNav?.Open("teams");
                darkFoldedNav?.OpenMenu();
                runFrames();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "MorphNav_default.png")).Length > 2000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "MorphNav_interactive.png")).Length > 2000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "MorphNav_dark.png")).Length > 2000);
    }

    // ────────────────────────── Shot Builders ──────────────────────────

    private static Node BuildDefaultShotStage(ArcAppearance appearance)
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = appearance });

        return new Div
        {
            Class = "flex flex-col items-center w-full h-full bg-background",
            Style = "padding:32px 24px;gap:36px;",
            Children =
            [
                SectionCaption("Full floating bar (56 px pill)"),
                new MorphNav
                {
                    BrandName = "Lantern",
                    BrandMark = BuildBrandMark(tokens),
                    ActionLabel = "Get started",
                    SearchPlaceholder = "Search Lantern",
                    Current = "platform",
                    Items = BuildLanternItems(),
                    SearchEntries = BuildLanternSearchEntries(),
                },
                SectionCaption("Compact bar on scroll (46 px, brand name folded away)"),
                new MorphNav
                {
                    BrandName = "Lantern",
                    BrandMark = BuildBrandMark(tokens),
                    ActionLabel = "Get started",
                    Current = "teams",
                    IsCompact = true,
                    Items = BuildLanternItems(),
                    SearchEntries = BuildLanternSearchEntries(),
                },
                SectionCaption("Plain links with Current highlight"),
                new MorphNav
                {
                    BrandName = "Lantern docs",
                    ActionLabel = null,
                    Current = "overview",
                    Items =
                    [
                        new MorphNavItem { Value = "overview", Label = "Overview", Href = "/docs" },
                        new MorphNavItem { Value = "guides", Label = "Guides", Href = "/docs/guides" },
                        new MorphNavItem { Value = "api", Label = "API", Href = "/docs/api" },
                        new MorphNavItem { Value = "changelog", Label = "Changelog", Href = "/docs/changelog" },
                    ],
                    SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                },
            ],
        };
    }

    private static Node BuildInteractiveShotStage(Action<MorphNav> onPanelReady, Action<MorphNav> onSearchReady)
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });

        return new Div
        {
            Class = "flex flex-col items-center w-full h-full bg-background",
            Style = "padding:24px 24px;gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "relative w-full flex flex-col items-center",
                    Style = "height:385px;",
                    Children =
                    [
                        new MorphNav
                        {
                            BrandName = "Lantern",
                            BrandMark = BuildBrandMark(tokens),
                            ActionLabel = "Get started",
                            SearchPlaceholder = "Search Lantern",
                            CloseOnOutsideClick = false,
                            Items = BuildLanternItems(),
                            SearchEntries = BuildLanternSearchEntries(),
                            OnReady = onPanelReady,
                        },
                    ],
                },
                new Div
                {
                    Class = "relative w-full flex flex-col items-center",
                    Style = "height:380px;",
                    Children =
                    [
                        new MorphNav
                        {
                            BrandName = "Lantern",
                            BrandMark = BuildBrandMark(tokens),
                            ActionLabel = "Get started",
                            SearchPlaceholder = "Search Lantern",
                            CloseOnOutsideClick = false,
                            Items = BuildLanternItems(),
                            SearchEntries = BuildLanternSearchEntries(),
                            OnReady = onSearchReady,
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildDarkShotStage(Action<MorphNav> onPanelReady, Action<MorphNav> onFoldedReady)
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });

        return new Div
        {
            Class = "flex flex-col items-center w-full h-full bg-background",
            Style = "padding:24px 24px;gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "relative w-full flex flex-col items-center",
                    Style = "height:345px;",
                    Children =
                    [
                        new MorphNav
                        {
                            BrandName = "Lantern",
                            BrandMark = BuildBrandMark(tokens),
                            ActionLabel = "Get started",
                            SearchPlaceholder = "Search Lantern",
                            CloseOnOutsideClick = false,
                            Items = BuildLanternItems(),
                            SearchEntries = BuildLanternSearchEntries(),
                            OnReady = onPanelReady,
                        },
                    ],
                },
                new Div
                {
                    Class = "relative flex flex-col items-center",
                    Style = "width:460px;height:480px;",
                    Children =
                    [
                        new MorphNav
                        {
                            BrandName = "Lantern",
                            BrandMark = BuildBrandMark(tokens),
                            ActionLabel = "Get started",
                            ViewportWidth = 460.0,
                            CloseOnOutsideClick = false,
                            Items = BuildLanternItems(),
                            SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                            OnReady = onFoldedReady,
                        },
                    ],
                },
            ],
        };
    }

    private static Node SectionCaption(string text) =>
        new UIText(text)
        {
            Class = "text-muted",
            Style = "font-size:12px;margin-bottom:-24px;",
        };

    private static Node BuildBrandMark(ArcDesignTokens tokens)
    {
        var svg = new AwAUI.UI.Svg(ArcIcons.Sparkles)
        {
            Class = "shrink-0 pointer-events-none",
            Style = $"width:15px;height:15px;color:{CssRgb(tokens.Background)};",
        };
        return new Div
        {
            Class = "flex items-center justify-center",
            Style = $"width:26px;height:26px;border-radius:8px;background:{CssRgb(tokens.Foreground)};",
            Children = [svg],
        };
    }

    private static string CssRgb(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return $"rgb({r},{g},{b})";
    }

    private static IReadOnlyList<MorphNavItem> BuildLanternItems() =>
    [
        new MorphNavItem
        {
            Value = "platform",
            Label = "Platform",
            Links =
            [
                new MorphNavLink { Label = "Notebooks", Description = "Notes, sketches and photos in one place", Icon = ArcIcons.FileText, Href = "/notebooks" },
                new MorphNavLink { Label = "Maps", Description = "Pin every note to where you took it", Icon = ArcIcons.Globe, Href = "/maps" },
                new MorphNavLink { Label = "Timeline", Description = "Walk back through trips and seasons", Icon = ArcIcons.Clock, Href = "/timeline" },
                new MorphNavLink { Label = "Sync", Description = "Works offline and catches up later", Icon = ArcIcons.RefreshCw, Href = "/sync" },
                new MorphNavLink { Label = "Sharing", Description = "Send a trail to friends or a class", Icon = ArcIcons.Share2, Href = "/sharing" },
                new MorphNavLink { Label = "Exports", Description = "PDF, CSV and GPX in one step", Icon = ArcIcons.Download, Href = "/exports" },
            ],
            Feature = new MorphNavStory
            {
                Title = "Lantern 3 brings tide tables",
                Description = "Plan your walks around the water, hour by hour",
                Href = "/blog/lantern-3",
                SceneIndex = 1,
            },
            FooterLink = new MorphNavLink { Label = "Exports now keep your photo captions", Href = "/changelog/captions" },
        },
        new MorphNavItem
        {
            Value = "teams",
            Label = "Teams",
            Links =
            [
                new MorphNavLink { Label = "Classrooms", Description = "Shared notebooks for a whole class", Icon = ArcIcons.Users, Href = "/teams/classrooms" },
                new MorphNavLink { Label = "Birding clubs", Description = "Species lists that fill in as you walk", Icon = ArcIcons.Eye, Href = "/teams/birding" },
                new MorphNavLink { Label = "Research", Description = "Tag, filter and cite every sighting", Icon = ArcIcons.Database, Href = "/teams/research" },
                new MorphNavLink { Label = "Hiking groups", Description = "One shared map for every trip", Icon = ArcIcons.Flag, Href = "/teams/hiking" },
            ],
            Feature = new MorphNavStory
            {
                Title = "How a river trust logged four thousand sightings",
                Description = "Case study · 6 min read",
                Href = "/stories/river-trust",
                SceneIndex = 10,
            },
        },
        new MorphNavItem
        {
            Value = "learn",
            Label = "Learn",
            Links =
            [
                new MorphNavLink { Label = "Guides", Description = "Start with the basics", Icon = ArcIcons.BookOpen, Href = "/guides" },
                new MorphNavLink { Label = "Changelog", Description = "What changed this month", Icon = ArcIcons.Sparkles, Href = "/changelog" },
                new MorphNavLink { Label = "Community", Description = "Ask other walkers", Icon = ArcIcons.MessageCircle, Href = "/community" },
                new MorphNavLink { Label = "Help", Description = "Talk to a person", Icon = ArcIcons.CircleHelp, Href = "/help" },
            ],
            Feature = new MorphNavStory
            {
                Title = "A beginner's field kit",
                Description = "Guide · 9 min read",
                Href = "/guides/field-kit",
                SceneIndex = 2,
            },
        },
        new MorphNavItem { Value = "pricing", Label = "Pricing", Href = "/pricing" },
    ];

    private static IReadOnlyList<MorphNavSearchEntry> BuildLanternSearchEntries() =>
    [
        new MorphNavSearchEntry { Label = "Notebooks", Description = "Notes, sketches and photos in one place", Group = "Platform", Icon = ArcIcons.FileText, Href = "/notebooks" },
        new MorphNavSearchEntry { Label = "Maps", Description = "Pin every note to where you took it", Group = "Platform", Icon = ArcIcons.Globe, Href = "/maps" },
        new MorphNavSearchEntry { Label = "Pricing", Description = "Free, Plus and Team plans", Group = "Company", Icon = ArcIcons.Tag, Href = "/pricing", Keywords = "plans cost billing" },
        new MorphNavSearchEntry { Label = "Guides", Description = "Start with the basics", Group = "Learn", Icon = ArcIcons.BookOpen, Href = "/guides" },
        new MorphNavSearchEntry { Label = "Changelog", Description = "What changed this month", Group = "Learn", Icon = ArcIcons.Sparkles, Href = "/changelog", Keywords = "release news" },
        new MorphNavSearchEntry { Label = "Sync", Description = "Works offline and catches up later", Group = "Platform", Icon = ArcIcons.RefreshCw, Href = "/sync" },
        new MorphNavSearchEntry { Label = "Exports", Description = "PDF, CSV and GPX in one step", Group = "Platform", Icon = ArcIcons.Download, Href = "/exports" },
        new MorphNavSearchEntry { Label = "Classrooms", Description = "Shared notebooks for a whole class", Group = "Teams", Icon = ArcIcons.Users, Href = "/teams/classrooms", Keywords = "school students" },
        new MorphNavSearchEntry { Label = "Help", Description = "Talk to a person", Group = "Learn", Icon = ArcIcons.CircleHelp, Href = "/help", Keywords = "support contact" },
        new MorphNavSearchEntry { Label = "About Lantern", Description = "The small team behind the app", Group = "Company", Icon = ArcIcons.Heart, Href = "/about" },
    ];

    // ────────────────────────── Visual Shot Harness ──────────────────────────

    private static void AssertSameElements(IReadOnlyList<Element> expected, IReadOnlyList<Element> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Same(expected[i], actual[i]);
        }
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate
            }
        }
        return new TestTextEngine();
    }
}
