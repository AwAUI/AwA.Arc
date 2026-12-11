using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity and extreme performance verification suite for <see cref="MegaMenuMorph"/> against official
/// <c>TKCode.Arc.Special/Navigation/MegaMenuMorph</c>: pure math &amp; curves, spring specs, hover-intent
/// open/close grace timers, 36 px directional crossfade, floating surface <c>(X, Width, Height)</c> &amp; caret
/// morphing, zero per-frame DOM rebuilds (<see cref="MegaMenuMorph.BuildCount"/> delta == 0), clean timer
/// teardown on settle and unmount, full keyboard navigation, outside-click dismissal, Light/Dark theme reactivity,
/// Reduced/Off motion compliance, and Gallery registration.
/// </summary>
[Collection("ArcTheme")]
public sealed class MegaMenuMorphFidelityTests
{
    static MegaMenuMorphFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static MegaMenuSection[] SampleSections() =>
    [
        new MegaMenuSection(
            "product",
            "Product",
            [
                new MegaMenuLink("Boards", "Plan work across teams", ArcIcons.LayoutGrid),
                new MegaMenuLink("Docs", "Living specs and guides", ArcIcons.FileText),
            ],
            Columns: 1,
            PanelWidth: 320),
        new MegaMenuSection(
            "teams",
            "Teams",
            [
                new MegaMenuLink("Design", "Design systems and reviews", ArcIcons.Palette),
                new MegaMenuLink("Engineering", "PR checks and roadmaps", ArcIcons.Terminal),
                new MegaMenuLink("Operations", "SLAs and incident response", ArcIcons.ShieldCheck),
                new MegaMenuLink("Analytics", "Product usage insights", ArcIcons.ChartBar),
            ],
            Columns: 2,
            PanelWidth: 580,
            FeaturedTitle: "Arc Pro",
            FeaturedDescription: "Zero-rebuild spring morphing."),
        new MegaMenuSection(
            "developers",
            "Developers",
            [
                new MegaMenuLink("Quickstart", "Ship in five minutes", ArcIcons.Zap),
                new MegaMenuLink("API Reference", "Typed SDKs and webhooks", ArcIcons.BookOpen),
            ],
            Columns: 2,
            PanelWidth: 460,
            FooterText: "All systems operational"),
    ];

    [Fact]
    public void MegaMenuMorphMath_AndTokens_MatchTkCodeArc1To1()
    {
        // Geometry & timing tokens
        Assert.Equal(36.0, MegaMenuMorphTokens.TriggerHeight);
        Assert.Equal(14.0, MegaMenuMorphTokens.TriggerPaddingX);
        Assert.Equal(2.0, MegaMenuMorphTokens.TriggerGap);
        Assert.Equal(6.0, MegaMenuMorphTokens.ChevronGap);
        Assert.Equal(14.0, MegaMenuMorphTokens.ChevronSize);
        Assert.Equal(10.0, MegaMenuMorphTokens.PanelGap);
        Assert.Equal(12.0, MegaMenuMorphTokens.PanelPadding);
        Assert.Equal(760.0, MegaMenuMorphTokens.DefaultMaxPanelWidth);
        Assert.Equal(36.0, MegaMenuMorphTokens.SlideDistance);
        Assert.Equal(12.0, MegaMenuMorphTokens.ViewportMargin);
        Assert.Equal(24.0, MegaMenuMorphTokens.CaretEdgeInset);

        // Exact springs & durations
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.0), MegaMenuMorphTokens.MorphSpring);
        Assert.Equal(ArcMotionPresets.Snappy, MegaMenuMorphTokens.PillSpring);
        Assert.Equal(TimeSpan.FromMilliseconds(80), MegaMenuMorphTokens.DefaultOpenDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(220), MegaMenuMorphTokens.DefaultCloseDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(300), MegaMenuMorphTokens.SwapDuration);
        Assert.Equal(ArcMotionPresets.Instant, MegaMenuMorphTokens.ReducedSwapDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(200), MegaMenuMorphTokens.EnterDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(150), MegaMenuMorphTokens.ExitDuration);

        // PanelRect centering & edge clamping (exact TKCode.Arc MegaMenuMorphTests)
        Assert.Equal(new Rect(150f, 0f, 100f, 80f), MegaMenuMorphMath.PanelRect(200, new Size(100f, 80f), 0, 1000));
        Assert.Equal(new Rect(900f, 0f, 100f, 80f), MegaMenuMorphMath.PanelRect(980, new Size(100f, 80f), 0, 1000));
        Assert.Equal(new Rect(-20f, 0f, 100f, 80f), MegaMenuMorphMath.PanelRect(10, new Size(100f, 80f), -20, 1000));
        Assert.Equal(0f, MegaMenuMorphMath.PanelRect(100, new Size(500f, 80f), 0, 300).X);

        // Caret clamping
        Assert.Equal(150.0, MegaMenuMorphMath.CaretLocalX(anchorX: 250, panelX: 100, panelWidth: 300), 6);
        Assert.Equal(24.0, MegaMenuMorphMath.CaretLocalX(anchorX: 105, panelX: 100, panelWidth: 300), 6);
        Assert.Equal(276.0, MegaMenuMorphMath.CaretLocalX(anchorX: 395, panelX: 100, panelWidth: 300), 6);

        // Slide direction
        Assert.Equal(1, MegaMenuMorphMath.Direction(0, 2));
        Assert.Equal(-1, MegaMenuMorphMath.Direction(2, 1));
        Assert.Equal(0, MegaMenuMorphMath.Direction(-1, 1));
        Assert.Equal(0, MegaMenuMorphMath.Direction(1, 1));

        // Incoming & Outgoing 36px directional crossfade curves
        Assert.Equal((36.0, 0.0), MegaMenuMorphMath.Incoming(0.0, 1, 36.0));
        Assert.Equal((0.0, 1.0), MegaMenuMorphMath.Incoming(1.0, 1, 36.0));
        Assert.Equal(0.0, MegaMenuMorphMath.Incoming(0.15, -1, 36.0).Opacity, 9);
        Assert.Equal((0.0, 1.0), MegaMenuMorphMath.Outgoing(0.0, 1, 36.0));
        Assert.Equal(0.0, MegaMenuMorphMath.Outgoing(0.55, 1, 36.0).Opacity, 9);
        Assert.Equal(36.0, MegaMenuMorphMath.Outgoing(1.0, -1, 36.0).Offset, 9);
        Assert.Equal(0.0, MegaMenuMorphMath.Incoming(0.5, 1, 0.0).Offset, 9);

        // Union
        var a = new Rect(10f, 0f, 100f, 80f);
        var b = new Rect(80f, 0f, 120f, 110f);
        Assert.Equal(new Rect(10f, 0f, 190f, 110f), MegaMenuMorphMath.Union(a, b));
        Assert.Equal(b, MegaMenuMorphMath.Union(Rect.Empty, b));
        Assert.Equal(a, MegaMenuMorphMath.Union(a, Rect.Empty));

        // Easing curves (ArcEasings.Enter & ArcEasings.Standard)
        Assert.Equal(0.0, MegaMenuMorphMath.EaseEnter(0.0), 6);
        Assert.Equal(1.0, MegaMenuMorphMath.EaseEnter(1.0), 6);
        Assert.True(MegaMenuMorphMath.EaseEnter(0.5) > 0.8); // strong ease-out
        Assert.Equal(0.0, MegaMenuMorphMath.EaseStandard(0.0), 6);
        Assert.Equal(1.0, MegaMenuMorphMath.EaseStandard(1.0), 6);
        Assert.True(MegaMenuMorphMath.EaseStandard(0.5) > 0.75);

        // Presence lift & scale
        var (op0, lift0, scale0) = MegaMenuMorphMath.EvaluatePresence(0.0, fullMotion: true);
        Assert.Equal(0.0, op0, 6);
        Assert.Equal(-6.0, lift0, 6);
        Assert.Equal(0.985, scale0, 6);

        var (opHalf, liftHalf, scaleHalf) = MegaMenuMorphMath.EvaluatePresence(0.5, fullMotion: false);
        Assert.Equal(0.5, opHalf, 6);
        Assert.Equal(0.0, liftHalf, 6);
        Assert.Equal(1.0, scaleHalf, 6);
    }

    [Fact]
    public void ZeroPerFrameDomRebuilds_DuringMorphSpring_HighlightGlide_Crossfade_AndTimersStopOnSettleAndUnmount()
    {
        using var host = new ArcTestHost(width: 900f, height: 520f);
        MegaMenuMorph? menu = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new MegaMenuMorph
                {
                    Sections = SampleSections(),
                    PlainLinks = ["Pricing"],
                    OpenDelay = TimeSpan.Zero,
                    CloseDelay = TimeSpan.FromMilliseconds(220),
                    OnReady = m => menu = m,
                },
            ],
        });

        Assert.NotNull(menu);
        var triggers = host.FindAllBySlot("arc-mega-menu-trigger");
        Assert.Equal(3, triggers.Count);

        // 1. Open section 0 and capture BuildCount + retained element references
        host.MoveTo(triggers[0]);
        Assert.Equal(0, menu!.OpenIndex);

        int buildsAfterOpen = menu.BuildCount;
        var vpRef = host.FindBySlot("arc-mega-menu-viewport")!;
        var surfRef = host.FindBySlot("arc-mega-menu-surface")!;
        var caretRef = host.FindBySlot("arc-mega-menu-caret")!;
        var hlRef = host.FindBySlot("arc-mega-menu-highlight")!;

        // Step 26 frames (416 ms) through 200 ms enter presence + 160 ms highlight fade + Snappy chevron spring -> ZERO Build() calls!
        for (int i = 0; i < 26; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterOpen, menu.BuildCount);
        Assert.Equal(1.0, menu.CurrentPresence, 2);
        Assert.False(menu.IsAnimating);
        Assert.False(menu.HasActiveTimers);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Same(vpRef, host.FindBySlot("arc-mega-menu-viewport"));
        Assert.Same(surfRef, host.FindBySlot("arc-mega-menu-surface"));
        Assert.Same(caretRef, host.FindBySlot("arc-mega-menu-caret"));
        Assert.Same(hlRef, host.FindBySlot("arc-mega-menu-highlight"));

        // 2. Switch to section 1 (320 px -> 580 px, direction = +1): 1 discrete Build(), then 0 Build()s across all 45 frames!
        host.MoveTo(triggers[1]);
        Assert.Equal(1, menu.OpenIndex);
        Assert.Equal(0, menu.LeavingSectionIndex);
        int buildsAfterSwitch = menu.BuildCount;
        Assert.True(buildsAfterSwitch <= buildsAfterOpen + 1, $"Expected at most 1 discrete Build on switch, got {buildsAfterSwitch - buildsAfterOpen}");

        var vpAfterSwitch = host.FindBySlot("arc-mega-menu-viewport")!;
        var surfAfterSwitch = host.FindBySlot("arc-mega-menu-surface")!;
        var caretAfterSwitch = host.FindBySlot("arc-mega-menu-caret")!;
        var hlAfterSwitch = host.FindBySlot("arc-mega-menu-highlight")!;

        // Mid-morph after 4 frames (64 ms): panel width between 320 and 580, incoming from +right, outgoing to -left
        for (int i = 0; i < 4; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterSwitch, menu.BuildCount);
        Assert.InRange(menu.CurrentPanelRect.Width, 330f, 570f);
        Assert.True(menu.CurrentIncomingShiftX > 0.0, $"Expected incoming shift > 0, got {menu.CurrentIncomingShiftX}");
        Assert.True(menu.CurrentOutgoingShiftX < 0.0, $"Expected outgoing shift < 0, got {menu.CurrentOutgoingShiftX}");

        // Continue stepping until all springs & swap settle (40 more frames = 640 ms) -> STILL 0 Build() calls!
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterSwitch, menu.BuildCount);
        Assert.Equal(-1, menu.LeavingSectionIndex);
        Assert.InRange(menu.CurrentPanelRect.Width, 578f, 582f);
        Assert.Equal(0.0, menu.CurrentIncomingShiftX, 2);
        Assert.Equal(1.0, menu.CurrentIncomingOpacity, 2);
        Assert.False(menu.IsAnimating);
        Assert.False(menu.HasActiveTimers);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Same(vpAfterSwitch, host.FindBySlot("arc-mega-menu-viewport"));
        Assert.Same(surfAfterSwitch, host.FindBySlot("arc-mega-menu-surface"));
        Assert.Same(caretAfterSwitch, host.FindBySlot("arc-mega-menu-caret"));
        Assert.Same(hlAfterSwitch, host.FindBySlot("arc-mega-menu-highlight"));

        // 3. Switch back right-to-left (1 -> 0): incoming comes from -left, outgoing leaves to +right, 0 per-frame Build()s
        host.MoveTo(triggers[0]);
        int buildsAfterReverse = menu.BuildCount;
        for (int i = 0; i < 3; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterReverse, menu.BuildCount);
        Assert.True(menu.CurrentIncomingShiftX < 0.0, $"Expected incoming shift < 0 moving left, got {menu.CurrentIncomingShiftX}");
        Assert.True(menu.CurrentOutgoingShiftX > 0.0, $"Expected outgoing shift > 0 moving left, got {menu.CurrentOutgoingShiftX}");

        // 4. Unmount mid-animation: all timers must cancel immediately!
        Assert.True(menu.HasActiveTimers);
        host.Root.Unmount();
        Assert.False(menu.HasActiveTimers);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoverIntentGraceTimers_OpenDelay_CloseDelay_MidFadeReopen_AndClickOnlyMode()
    {
        using var host = new ArcTestHost(width: 900f, height: 520f);
        MegaMenuMorph? menu = null;

        host.Mount(new Div
        {
            Class = "relative w-full h-full p-6 flex justify-center items-start",
            Children =
            [
                new MegaMenuMorph
                {
                    Sections = SampleSections(),
                    PlainLinks = ["Pricing"],
                    OpenDelay = TimeSpan.FromMilliseconds(80),
                    CloseDelay = TimeSpan.FromMilliseconds(220),
                    OnReady = m => menu = m,
                },
            ],
        });

        Assert.NotNull(menu);
        var triggers = host.FindAllBySlot("arc-mega-menu-trigger");
        var plainLinks = host.FindAllBySlot("arc-mega-menu-plain-link");
        Assert.Single(plainLinks);

        // 1. Hover trigger 0: highlight pill appears immediately with 0 Build()s, panel waits 80 ms OpenDelay
        int buildsBeforeHover = menu!.BuildCount;
        host.MoveTo(triggers[0]);
        Assert.Equal(-1, menu.OpenIndex);
        Assert.True(menu.IsOpenPending);
        Assert.Equal(buildsBeforeHover, menu.BuildCount);

        // Leave before 80 ms expires -> cancels open timer, panel never opens
        host.AdvanceClock(40);
        Assert.Equal(-1, menu.OpenIndex);
        host.MoveTo(new Point(10f, 480f));
        Assert.False(menu.IsOpenPending);
        host.AdvanceClock(100);
        Assert.Equal(-1, menu.OpenIndex);

        // 2. Hover trigger 0 and wait 90 ms -> panel opens
        host.MoveTo(triggers[0]);
        host.AdvanceClock(90);
        Assert.Equal(0, menu.OpenIndex);
        Assert.False(menu.IsOpenPending);

        // Let enter settle
        host.AdvanceClock(240);
        Assert.Equal(1.0, menu.CurrentPresence, 2);

        // 3. Hover neighbour trigger 1 while open -> switches IMMEDIATELY (no 80 ms delay)
        host.MoveTo(triggers[1]);
        Assert.Equal(1, menu.OpenIndex);
        host.AdvanceClock(400);

        // 4. Leave bar & panel -> CloseDelay grace timer starts (stays open at 100 ms, cancels if pointer enters panel)
        host.MoveTo(new Point(10f, 480f));
        Assert.True(menu.IsClosePending);
        host.AdvanceClock(100);
        Assert.Equal(1, menu.OpenIndex);

        var viewport = host.FindBySlot("arc-mega-menu-viewport")!;
        host.MoveTo(viewport);
        Assert.False(menu.IsClosePending);
        host.AdvanceClock(300);
        Assert.Equal(1, menu.OpenIndex);

        // 5. Leave again and let 220 ms CloseDelay expire -> enters 150 ms exit fade
        host.MoveTo(new Point(10f, 480f));
        host.AdvanceClock(230);
        Assert.Equal(-1, menu.OpenIndex);
        Assert.Equal("closed", host.FindBySlot("arc-mega-menu-viewport")?.GetAttribute("data-state"));

        // 6. Mid-fade (after 48 ms): opacity < 1, reopening keeps viewport alive and fades back to 1
        host.AdvanceClock(48);
        Assert.InRange(menu.CurrentPresence, 0.05, 0.95);
        menu.Open(1);
        host.Frame();
        Assert.Equal(1, menu.OpenIndex);
        host.AdvanceClock(260);
        Assert.Equal(1.0, menu.CurrentPresence, 2);

        // 7. Hovering a plain link glides highlight and schedules close via CloseDelay
        host.MoveTo(plainLinks[0]);
        Assert.True(menu.IsClosePending);
        host.AdvanceClock(450);
        Assert.Equal(-1, menu.OpenIndex);
        Assert.Null(host.FindBySlot("arc-mega-menu-viewport"));

        // 8. Click-only mode (OpensOnHover = false): hover glides highlight with 0 Build()s, never opens panel
        using var clickHost = new ArcTestHost(width: 900f, height: 520f);
        MegaMenuMorph? clickMenu = null;
        clickHost.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new MegaMenuMorph
                {
                    Sections = SampleSections(),
                    OpensOnHover = false,
                    OnReady = m => clickMenu = m,
                },
            ],
        });

        var clickTriggers = clickHost.FindAllBySlot("arc-mega-menu-trigger");
        int baseBuilds = clickMenu!.BuildCount;
        clickHost.MoveTo(clickTriggers[0]);
        clickHost.AdvanceClock(200);
        clickHost.MoveTo(clickTriggers[1]);
        clickHost.AdvanceClock(200);
        Assert.Equal(-1, clickMenu.OpenIndex);
        Assert.Equal(baseBuilds, clickMenu.BuildCount); // 0 Build()s while highlight pill glides!

        // Clicking opens & second click closes
        clickHost.Click(clickTriggers[0]);
        Assert.Equal(0, clickMenu.OpenIndex);
        clickHost.AdvanceClock(240);
        clickHost.Click(clickTriggers[0]);
        Assert.Equal(-1, clickMenu.OpenIndex);
        Assert.Empty(host.Diagnostics);
        Assert.Empty(clickHost.Diagnostics);
    }

    [Fact]
    public void KeyboardNavigation_AndOutsideClick_MatchTkCodeArc1To1()
    {
        using var host = new ArcTestHost(width: 900f, height: 520f);
        MegaMenuMorph? menu = null;
        string? lastNav = null;

        var outside = new Div
        {
            Style = "position:absolute;left:16px;bottom:16px;width:90px;height:36px;",
            Children = [new UIText("Outside")],
        };
        outside.Attributes["data-slot"] = "outside-click-target";

        host.Mount(new Div
        {
            Class = "relative w-full h-full p-6 flex justify-center items-start",
            Children =
            [
                new MegaMenuMorph
                {
                    Sections = SampleSections(),
                    PlainLinks = ["Pricing"],
                    MotionLevel = ArcMotionLevel.Off,
                    OnNavigate = dest => lastNav = dest,
                    OnReady = m => menu = m,
                },
                outside,
            ],
        });

        var triggers = host.FindAllBySlot("arc-mega-menu-trigger");
        var plain = host.FindAllBySlot("arc-mega-menu-plain-link")[0];

        // 1. ArrowRight / ArrowLeft / Home / End wrap across triggers + plain links
        triggers[0].Focus();
        host.Frame();
        host.KeyDown(triggers[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(triggers[1], host.Focused);
        host.KeyDown(triggers[1], PhysicalKey.End, "End");
        Assert.Same(plain, host.Focused);
        host.KeyDown(plain, PhysicalKey.Home, "Home");
        Assert.Same(triggers[0], host.Focused);
        host.KeyDown(triggers[0], PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(plain, host.Focused);

        // 2. Carry open panel across triggers and close when moving onto plain link
        menu!.Open(0);
        host.Frame();
        triggers[0].Focus();
        host.Frame();
        host.KeyDown(triggers[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, menu.OpenIndex);
        Assert.Same(triggers[1], host.Focused);
        host.KeyDown(triggers[1], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, menu.OpenIndex);
        host.KeyDown(triggers[2], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(-1, menu.OpenIndex);
        Assert.Same(plain, host.Focused);

        // 3. ArrowDown opens panel and moves focus to first link; ArrowDown/Up/Home/End walk links; Escape returns to trigger
        triggers[1].Focus();
        host.Frame();
        host.KeyDown(triggers[1], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, menu.OpenIndex);
        var links = host.FindAllBySlot("arc-mega-menu-link");
        Assert.Equal(4, links.Count);
        Assert.Same(links[0], host.Focused);

        host.KeyDown(links[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(links[1], host.Focused);
        host.KeyDown(links[1], PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Same(links[0], host.Focused);

        // Shift+Tab from first link returns focus to owning trigger
        host.KeyDown(links[0], PhysicalKey.Tab, "Tab", KeyModifiers.Shift);
        Assert.Same(triggers[1], host.Focused);

        // Re-enter panel and press End -> then Tab past last button closes panel & focuses next trigger
        host.KeyDown(triggers[1], PhysicalKey.ArrowDown, "ArrowDown");
        host.KeyDown(host.Focused, PhysicalKey.End, "End");
        host.KeyDown(host.Focused, PhysicalKey.Tab, "Tab");
        Assert.Equal(-1, menu.OpenIndex);
        Assert.Same(triggers[2], host.Focused);

        // 4. Escape inside panel closes & returns focus to trigger
        host.KeyDown(triggers[2], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(2, menu.OpenIndex);
        host.KeyDown(host.Focused, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, menu.OpenIndex);
        Assert.Same(triggers[2], host.Focused);

        // 5. Outside click closes open panel
        menu.Open(0);
        host.Frame();
        Assert.Equal(0, menu.OpenIndex);
        host.Click(host.FindBySlot("outside-click-target")!);
        Assert.Equal(-1, menu.OpenIndex);

        // 6. Plain link click invokes OnNavigate
        host.Click(plain);
        Assert.Equal("Pricing", lastNav);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_ReducedAndOff_AndLightDarkThemeReactivity()
    {
        // 1. Reduced motion: panel rect jumps immediately on switch, 0 px horizontal slide, fade completes in 120 ms
        using (var host = new ArcTestHost(width: 900f, height: 520f))
        {
            MegaMenuMorph? menu = null;
            host.Mount(new Div
            {
                Class = "p-6 flex justify-center",
                Children =
                [
                    new MegaMenuMorph
                    {
                        Sections = SampleSections(),
                        MotionLevel = ArcMotionLevel.Reduced,
                        OpenDelay = TimeSpan.Zero,
                        OnReady = m => menu = m,
                    },
                ],
            });

            menu!.Open(0);
            host.Frame();
            host.AdvanceClock(240);
            Assert.Equal(1.0, menu.CurrentPresence, 2);

            menu.Open(1);
            host.Frame();
            // Panel width jumps immediately to 580 (no spring lag!)
            Assert.Equal(menu.TargetPanelRect.Width, menu.CurrentPanelRect.Width, 1);
            // Mid-swap at 48 ms: 0 px slide offset (fade-only!)
            host.AdvanceClock(48);
            Assert.Equal(0.0, menu.CurrentIncomingShiftX, 6);
            Assert.Equal(0.0, menu.CurrentOutgoingShiftX, 6);
            // Done by 120 ms (ArcMotionPresets.Instant)
            host.AdvanceClock(100);
            Assert.Equal(-1, menu.LeavingSectionIndex);
            Assert.False(menu.IsAnimating);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Off motion: instantaneous open, switch, and close with 0 animation timers
        using (var host = new ArcTestHost(width: 900f, height: 520f))
        {
            MegaMenuMorph? menu = null;
            host.Mount(new Div
            {
                Class = "p-6 flex justify-center",
                Children =
                [
                    new MegaMenuMorph
                    {
                        Sections = SampleSections(),
                        MotionLevel = ArcMotionLevel.Off,
                        OpenDelay = TimeSpan.Zero,
                        OnReady = m => menu = m,
                    },
                ],
            });

            menu!.Open(0);
            host.Frame();
            Assert.Equal(1.0, menu.CurrentPresence, 6);
            Assert.False(menu.HasActiveTimers);

            menu.Open(1);
            host.Frame();
            Assert.Equal(-1, menu.LeavingSectionIndex);
            Assert.Equal(menu.TargetPanelRect.Width, menu.CurrentPanelRect.Width, 1);
            Assert.False(menu.HasActiveTimers);

            menu.Close();
            host.Frame();
            Assert.Null(host.FindBySlot("arc-mega-menu-viewport"));
            Assert.False(menu.HasActiveTimers);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Light & Dark theme reactivity
        using (var host = new ArcTestHost(width: 820f, height: 480f))
        {
            MegaMenuMorph? menu = null;
            host.Mount(new Div
            {
                Class = "w-full h-full bg-background p-6 flex justify-center items-start",
                Children =
                [
                    new MegaMenuMorph
                    {
                        BrandName = "Tally",
                        Sections = MegaMenuMorphDemo.TallySections,
                        PlainLinks = ["Pricing"],
                        Actions = [new MegaMenuAction("Sign in"), new MegaMenuAction("Start now", Primary: true)],
                        DefaultOpenIndex = 0,
                        MotionLevel = ArcMotionLevel.Off,
                        OnReady = m => menu = m,
                    },
                ],
            });

            Assert.Equal(0, menu!.OpenIndex);
            using var lightBmp = host.RenderBitmap(ArcThemeManager.PeekTokens().Background);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Frame();
            using var darkBmp = host.RenderBitmap(ArcThemeManager.PeekTokens().Background);

            int diff = ArcTestHost.CountDifferentPixels(lightBmp, darkBmp, tolerance: 10);
            Assert.True(diff > 2000, $"Expected significant visual change between Light and Dark themes, got {diff} px");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void GalleryDemoOverride_RegistersAndMountsCleanly()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "mega-menu-morph");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3, $"Expected >= 3 dedicated MegaMenuMorph examples, got {spec.Examples.Count}");
        Assert.NotNull(spec.Examples[0].Playground);

        using var host = new ArcTestHost(width: 960f, height: 640f);
        var toasts = new ToastStore();
        foreach (var ex in spec.Examples)
        {
            host.Diagnostics.Clear();
            host.Mount(ex.CreatePreview(toasts));
            Assert.NotNull(host.FindBySlot("arc-mega-menu-morph"));
            Assert.Empty(host.Diagnostics);
        }
    }
}
