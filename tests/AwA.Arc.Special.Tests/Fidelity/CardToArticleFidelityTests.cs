using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using AwA.Arc;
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
public sealed class CardToArticleFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    #region Pure Layout, Typography, Prose & Pull-Gesture Math

    [Theory]
    [InlineData(680, 2, 332)]
    [InlineData(652, 2, 318)]
    [InlineData(592, 2, 288)]
    [InlineData(522, 2, 253)]
    public void Layout_WideGrids_HaveTwoColumns16Apart(double width, int columns, double column)
    {
        Assert.Equal(columns, CardToArticleLayout.Columns(width));
        var slot = CardToArticleLayout.Slot(1, width, 4.0 / 3.0);
        Assert.InRange(slot.Width, column - 0.5, column + 0.5);
        Assert.InRange(slot.X, column + 15.5, column + 16.5);
        Assert.InRange(slot.Height, slot.Width * 0.75 - 0.01, slot.Width * 0.75 + 0.01);
    }

    [Fact]
    public void Layout_NarrowGridsAtMost520_HaveOneColumn12Apart()
    {
        Assert.Equal(1, CardToArticleLayout.Columns(520));
        var second = CardToArticleLayout.Slot(1, 472, 4.0 / 3.0);
        Assert.Equal(0f, second.X);
        Assert.InRange(second.Width, 471.9f, 472.1f);
        Assert.InRange(second.Y, 472f * 0.75f + 11.9f, 472f * 0.75f + 12.1f);
        Assert.InRange(CardToArticleLayout.GridHeight(4, 680, 4.0 / 3.0), 2 * 249 + 16 - 0.1, 2 * 249 + 16 + 0.1);
    }

    [Theory]
    [InlineData(1440, 1000, 380, 24, 680, 952)]
    [InlineData(700, 844, 16, 24, 668, 796)]
    [InlineData(521, 844, 16, 24, 489, 796)]
    [InlineData(520, 844, 8, 12, 504, 820)]
    [InlineData(390, 844, 8, 12, 374, 820)]
    [InlineData(1440, 1400, 380, 24, 680, 1352)]
    public void Layout_Sheet_IsAtMost680WideAndInsetFromViewport(double vw, double vh, double x, double y, double w, double h)
    {
        var sheet = CardToArticleLayout.Sheet(new Size((float)vw, (float)vh));
        Assert.InRange(sheet.X, x - 0.05, x + 0.05);
        Assert.InRange(sheet.Y, y - 0.05, y + 0.05);
        Assert.InRange(sheet.Width, w - 0.05, w + 0.05);
        Assert.InRange(sheet.Height, h - 0.05, h + 0.05);
    }

    [Theory]
    [InlineData(320, 20)]
    [InlineData(390, 23.4)]
    [InlineData(640, 38.4)]
    [InlineData(760, 45.6)]
    [InlineData(1440, 48)]
    public void Layout_BodyPaddingX_Is6vwClampedBetween20And48(double vw, double padding)
    {
        Assert.InRange(CardToArticleLayout.BodyPaddingX(vw), padding - 0.01, padding + 0.01);
    }

    [Theory]
    [InlineData(332, 11.288)]
    [InlineData(374, 12.716)]
    [InlineData(680, 20)]
    public void Layout_MetaFontSize_Is3Point4PercentCappedAt20(double width, double expected)
    {
        Assert.InRange(CardToArticleLayout.MetaFontSize(width), expected - 0.002, expected + 0.002);
    }

    [Fact]
    public void Layout_BalancedWrap_PicksNarrowestWidthWithSameLineCount()
    {
        static int Lines(double w) => (int)Math.Ceiling(300.0 / Math.Max(10.0, Math.Floor(w / 10.0) * 10.0));
        double width = CardToArticleLayout.Balance(200.0, Lines);
        Assert.Equal(2, Lines(200.0));
        Assert.Equal(2, Lines(width));
        Assert.InRange(width, 149.4, 150.6);
        Assert.Equal(400.0, CardToArticleLayout.Balance(400.0, Lines));
    }

    [Fact]
    public void Layout_ProseSplittingAndInitials_MatchSpec()
    {
        var blocks = CardToArticleLayout.SplitProse("One line\nwrapped.\n\n> A quote.\n\nLast.");
        Assert.Equal(3, blocks.Count);
        Assert.Equal(new CardToArticleLayout.ProseBlock("One line wrapped.", false), blocks[0]);
        Assert.Equal(new CardToArticleLayout.ProseBlock("A quote.", true), blocks[1]);
        Assert.False(blocks[2].IsQuote);
        Assert.Equal("SV", CardToArticleLayout.Initials("Sigrid Vale"));
        Assert.Equal("A", CardToArticleLayout.Initials("ada"));
        Assert.Equal("", CardToArticleLayout.Initials(""));
    }

    [Theory]
    [InlineData(60, 18, 0.96)]
    [InlineData(160, 48, 0.8933)]
    [InlineData(260, 78, 0.8267)]
    [InlineData(360, 108, 0.76)]
    [InlineData(480, 144, 0.68)]
    [InlineData(760, 144, 0.68)]
    [InlineData(-40, 0, 1.0)]
    public void PullGesture_Lift_FollowsDistanceLinearlyAndCapsAt480(double d, double dy, double scale)
    {
        var (actualDy, actualScale) = CardToArticlePullGesture.Lift(d);
        Assert.InRange(actualDy, dy - 0.01, dy + 0.01);
        Assert.InRange(actualScale, scale - 0.0002, scale + 0.0002);
    }

    [Fact]
    public void PullGesture_MouseThresholds_FlickVelocity_AndCaps()
    {
        var pull = new CardToArticlePullGesture();
        pull.PressMouse(100, Ms(0));
        Assert.Equal(CardToArticlePullResult.Follow, pull.Move(101, true, Ms(16)));
        Assert.Equal(1.0, pull.Distance);
        Assert.Equal(CardToArticlePullResult.Follow, pull.Move(220, true, Ms(1000)));
        Assert.Equal(120.0, pull.Distance);
        Assert.Equal(CardToArticlePullResult.SnapBack, pull.Release(Ms(1200)));

        pull.Reset();
        pull.PressMouse(100, Ms(2000));
        pull.Move(221, true, Ms(3000));
        Assert.Equal(CardToArticlePullResult.Dismiss, pull.Release(Ms(3200)));

        // Fast downward flick (< 120px distance, > 600 px/s velocity) dismisses.
        var flick = new CardToArticlePullGesture();
        flick.PressMouse(0, Ms(0));
        for (int i = 1; i <= 6; i++)
        {
            flick.Move(i * 11, true, Ms(i * 16));
        }
        Assert.True(flick.Distance < 120.0);
        Assert.Equal(CardToArticlePullResult.Dismiss, flick.Release(Ms(96)));
        Assert.True(flick.ReleaseVelocity > 600.0);

        // Upward drag does not rubber-band; huge downward drag caps at 480.
        var cap = new CardToArticlePullGesture();
        cap.PressMouse(500, Ms(0));
        cap.Move(400, true, Ms(16));
        Assert.Equal(0.0, cap.Distance);
        cap.Move(1500, true, Ms(32));
        Assert.Equal(480.0, cap.Distance);
    }

    [Fact]
    public void PullGesture_TouchSlop_Handover_AndWheelIdle()
    {
        // Touch slop at top: 11px does not trigger; 16px triggers and re-zeros.
        var touch = new CardToArticlePullGesture();
        touch.PressTouch(100, atTop: true, Ms(0));
        Assert.Equal(CardToArticlePullResult.None, touch.Move(111, true, Ms(16)));
        Assert.Equal(CardToArticlePullResult.Follow, touch.Move(116, true, Ms(32)));
        Assert.Equal(0.0, touch.Distance);
        touch.Move(122, true, Ms(48));
        Assert.Equal(6.0, touch.Distance);

        // Scrolled touch hands over smoothly once content reaches top.
        var handover = new CardToArticlePullGesture();
        handover.PressTouch(100, atTop: false, Ms(0));
        Assert.Equal(CardToArticlePullResult.None, handover.Move(200, false, Ms(100)));
        Assert.Equal(CardToArticlePullResult.Follow, handover.Move(250, true, Ms(200)));
        Assert.Equal(50.0, handover.Distance);

        // Wheel pull at top: 0.6 factor, 150ms idle snap-back, reverse wheel subtracts, > 120 dismisses.
        var wheel = new CardToArticlePullGesture();
        Assert.Equal(CardToArticlePullResult.None, wheel.Wheel(6, atTop: false, Ms(0)));
        Assert.Equal(CardToArticlePullResult.None, wheel.Wheel(-6, atTop: true, Ms(0)));
        Assert.Equal(CardToArticlePullResult.Follow, wheel.Wheel(50, atTop: true, Ms(10)));
        Assert.InRange(wheel.Distance, 29.99, 30.01);
        Assert.Equal(CardToArticlePullResult.Follow, wheel.Wheel(-20, atTop: true, Ms(20)));
        Assert.InRange(wheel.Distance, 17.99, 18.01);
        Assert.False(wheel.WheelIdleElapsed(Ms(120)));
        Assert.True(wheel.WheelIdleElapsed(Ms(171)));

        var wheelDismiss = new CardToArticlePullGesture();
        var res = CardToArticlePullResult.Follow;
        double t = 10.0;
        while (res == CardToArticlePullResult.Follow)
        {
            t += 10.0;
            res = wheelDismiss.Wheel(6, true, Ms(t));
        }
        Assert.Equal(CardToArticlePullResult.Dismiss, res);
        Assert.True(wheelDismiss.Distance > 120.0);
    }

    #endregion

    #region Interactive FLIP Morph, Zero-DOM-Rebuild, Gestures & Accessibility

    [Fact]
    public void CardToArticle_FlipMorph_AnimatesWithZeroDomRebuilds_AndReversesMidFlight()
    {
        using var host = new SpecialTestHost(width: 1200f, height: 840f);
        var events = new List<CardToArticleOpenChangedEventArgs>();
        CardToArticle? component = null;
        host.Mount(() =>
        {
            component = new CardToArticle
            {
                Items = CardToArticleSamples.Stories(),
                OpenItemChanged = events.Add,
            };
            return new Div { Class = "p-6 bg-background", Children = [component] };
        });

        var cards = host.FindAllBySlot("arc-card-to-article-card");
        Assert.Equal(4, cards.Count);
        var firstCard = cards[0];
        var cardRect = firstCard.GetBoundingClientRect();
        Assert.True(cardRect.Width > 300f && cardRect.Height > 220f, $"Unexpected card rect: {cardRect}");

        // Click first card -> opens with FLIP flight starting at progress 0 (sitting on card).
        host.Click(firstCard);
        Assert.NotNull(component);
        Assert.Equal("cloud-reading", component!.CurrentOpenItemId);
        Assert.Single(events);
        Assert.Equal(CardToArticleChangeReason.Click, events[0].Reason);
        Assert.Equal("true", firstCard.GetAttribute("data-away"));
        Assert.Equal("true", firstCard.GetAttribute("aria-expanded"));

        var sheetBefore = host.FindBySlot("arc-card-to-article-sheet")!;
        var heroBefore = host.FindBySlot("arc-card-to-article-hero")!;
        var bodyBefore = host.FindBySlot("arc-card-to-article-body")!;
        var closeBefore = host.FindBySlot("arc-card-to-article-close")!;
        var backdropBefore = host.FindBySlot("arc-card-to-article-backdrop") as DrawingSurfaceElement;
        Assert.NotNull(backdropBefore);

        // Mid-flight (~200ms): transforms & scale-compensated border-radius are live, with ZERO DOM rebuilds!
        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(sheetBefore, host.FindBySlot("arc-card-to-article-sheet"));
        Assert.Same(heroBefore, host.FindBySlot("arc-card-to-article-hero"));
        Assert.Same(bodyBefore, host.FindBySlot("arc-card-to-article-body"));
        Assert.Same(closeBefore, host.FindBySlot("arc-card-to-article-close"));
        Assert.Same(backdropBefore, host.FindBySlot("arc-card-to-article-backdrop"));

        Assert.True(component.FlightProgress > 0.15 && component.FlightProgress < 0.98,
            $"Expected mid-flight progress, got {component.FlightProgress}");
        Assert.True(component.BodyRevealValue > 0.0, "Body reveal should begin after 135ms delay.");

        string? midRadius = sheetBefore.GetStyleOverride("border-radius");
        Assert.NotNull(midRadius);
        Assert.Contains("/", midRadius, StringComparison.Ordinal); // Elliptical scale-compensated radius!

        string? heroTransform = heroBefore.GetStyleOverride("transform");
        Assert.NotNull(heroTransform);
        Assert.Contains("scale(1,", heroTransform, StringComparison.Ordinal);

        // Settle open (~1.2s total).
        for (int i = 0; i < 75; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, component.FlightProgress);
        Assert.Equal(1.0, component.ScrimValue);
        Assert.Equal(1.0, component.BodyRevealValue);
        Assert.Equal(1.0, component.CloseRevealValue);
        Assert.Same(sheetBefore, host.FindBySlot("arc-card-to-article-sheet"));

        // Close -> mid-close -> immediately reopen same card: velocity is preserved!
        component.Close();
        host.Frame();
        for (int i = 0; i < 8; i++)
        {
            host.AdvanceClock(16);
        }
        double midCloseProgress = component.FlightProgress;
        Assert.True(midCloseProgress < 0.95 && midCloseProgress > 0.05);
        Assert.True(component.FlightVelocity < 0.0, "Closing flight velocity must be negative.");

        component.Open("cloud-reading");
        host.Frame();
        // Next frame still travels slightly toward 0 due to preserved negative velocity before reversing!
        host.AdvanceClock(16);
        Assert.True(component.FlightProgress < midCloseProgress,
            $"Expected preserved momentum on reopen ({component.FlightProgress} < {midCloseProgress}).");
        Assert.Same(sheetBefore, host.FindBySlot("arc-card-to-article-sheet"));

        // Let it finish reopening, then close cleanly to hand back card.
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, component.FlightProgress);

        host.KeyDown(closeBefore, "Escape");
        Assert.Equal(CardToArticleChangeReason.Escape, events[^1].Reason);
        for (int i = 0; i < 80; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Null(component.CurrentOpenItemId);
        Assert.False(component.IsArticleMounted);
        Assert.Equal("false", firstCard.GetAttribute("data-away"));
        Assert.Same(firstCard, host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CardToArticle_KeyboardScroll_FocusTrap_AndPullToDismiss_WorkEndToEnd()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        var reasons = new List<CardToArticleChangeReason>();
        CardToArticle? component = null;
        host.Mount(() =>
        {
            component = new CardToArticle
            {
                Items = CardToArticleSamples.Stories(),
                OpenItemChanged = e => reasons.Add(e.Reason),
            };
            return new Div { Class = "p-6 bg-background", Children = [component] };
        });

        // Open via Enter key on focused card.
        var card = host.FindAllBySlot("arc-card-to-article-card")[0];
        host.KeyDown(card, "Enter");
        Assert.Equal("cloud-reading", component!.CurrentOpenItemId);
        Assert.Equal(CardToArticleChangeReason.Keyboard, reasons[^1]);

        var closeBtn = host.FindBySlot("arc-card-to-article-close")!;
        Assert.Same(closeBtn, host.Focused);

        // Tab stays trapped on close button.
        host.KeyDown(closeBtn, "Tab");
        Assert.Same(closeBtn, host.Focused);

        // ArrowDown / End / Home scroll the article and drive reading progress bar.
        Assert.Equal(0.0, component.ReadingProgress);
        host.KeyDown(closeBtn, "ArrowDown");
        Assert.True(component.ReadingProgress > 0.0);
        host.KeyDown(closeBtn, "End");
        Assert.InRange(component.ReadingProgress, 0.99, 1.0);
        host.KeyDown(closeBtn, "Home");
        Assert.Equal(0.0, component.ReadingProgress);

        // Mouse drag on hero < 120px snaps back; drag > 120px dismisses with Drag reason.
        var hero = host.FindBySlot("arc-card-to-article-hero")!;
        var heroRect = hero.GetBoundingClientRect();
        var start = new Point(heroRect.Center.X, heroRect.Top + 120f);
        host.PointerDown(start);
        host.PointerMove(new Point(start.X, start.Y + 60f));
        Assert.InRange(component.PullDistance, 59.5, 60.5);
        // Pause > 60ms past the last pointer timestamp so flick velocity is zero, then release -> snaps back (Off motion: immediately 0).
        host.AdvanceClock(250);
        host.PointerUp(new Point(start.X, start.Y + 60f));
        Assert.Equal(0.0, component.PullDistance);
        Assert.Equal("cloud-reading", component.CurrentOpenItemId);

        // Mouse drag on body text must NOT pull.
        var body = host.FindBySlot("arc-card-to-article-body")!;
        var bodyRect = body.GetBoundingClientRect();
        var bodyStart = new Point(bodyRect.Center.X, bodyRect.Top + 30f);
        host.PointerDown(bodyStart);
        host.PointerMove(new Point(bodyStart.X, bodyStart.Y + 180f));
        host.PointerUp(new Point(bodyStart.X, bodyStart.Y + 180f));
        Assert.Equal(0.0, component.PullDistance);
        Assert.Equal("cloud-reading", component.CurrentOpenItemId);

        // Mouse drag on hero > 120px dismisses.
        host.PointerDown(start);
        host.PointerMove(new Point(start.X, start.Y + 140f));
        host.PointerUp(new Point(start.X, start.Y + 140f));
        Assert.Null(component.CurrentOpenItemId);
        Assert.Equal(CardToArticleChangeReason.Drag, reasons[^1]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CardToArticle_Narrow_ReducedMotion_ControlledInitialOpen_AndBackwardsCompat()
    {
        // 1. Initial OpenItemId opens immediately without morph.
        using (var host = new SpecialTestHost(width: 1100f, height: 800f))
        {
            CardToArticle? comp = null;
            host.Mount(() =>
            {
                comp = new CardToArticle
                {
                    Items = CardToArticleSamples.Stories(),
                    OpenItemId = "island-ferry",
                };
                return new Div { Class = "p-6 bg-background", Children = [comp] };
            });

            Assert.Equal("island-ferry", comp!.CurrentOpenItemId);
            Assert.False(comp.IsFlightActive);
            Assert.Equal(1.0, comp.BodyRevealValue);
            Assert.Equal(1.0, comp.ScrimValue);
            Assert.NotNull(host.FindBySlot("arc-card-to-article-sheet"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. Narrow 360px grid uses 1 column and ReducedMotion places sheet immediately with fade-only.
        using (var host = new SpecialTestHost(width: 960f, height: 760f))
        {
            CardToArticleItem? compatCallbackItem = null;
            CardToArticle? comp = null;
            host.Mount(() =>
            {
                comp = new CardToArticle
                {
                    Width = 360.0,
                    MotionLevel = ArcMotionLevel.Reduced,
                    Items = CardToArticleSamples.MoreStories(),
                    OnOpenItemChanged = item => compatCallbackItem = item,
                };
                return new Div { Class = "p-6 bg-background", Children = [comp] };
            });

            Assert.True(comp!.IsNarrowGrid);
            var grid = host.FindBySlot("arc-card-to-article-grid")!;
            Assert.Equal("1", grid.GetAttribute("data-columns"));

            comp.Open("city-meteors");
            host.Frame();
            Assert.NotNull(compatCallbackItem);
            Assert.Equal("city-meteors", compatCallbackItem!.Id);
            Assert.Equal(1.0, comp.FlightProgress);
            Assert.Equal(0.0, comp.BodyRevealValue);

            for (int i = 0; i < 30; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(1.0, comp.BodyRevealValue);

            // Reduced close removes immediately.
            comp.Close();
            host.Frame();
            Assert.False(comp.IsArticleMounted);
            Assert.Empty(host.Diagnostics);
        }
    }

    #endregion

    #region 2x Retina Visual Verification Screenshots (Real Font)

    [Fact]
    public void CardToArticle_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: 2×2 editorial grid with all 4 vector scenes (Clouds, Ferry, Bread, Moss),
        // frosted tag pills, balanced headlines, dark bottom scrims, and subtle hover lift on card 2.
        RenderVisualShot(
            Path.Combine(ShotDir, "CardToArticle_default.png"),
            width: 820f,
            height: 640f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new CardToArticle
                    {
                        Items = CardToArticleSamples.Stories(),
                    },
                ],
            },
            interact: (root, _, runFrame) =>
            {
                var cards = FindAllBySlot(root.RootElement, "arc-card-to-article-card");
                if (cards.Count > 1)
                {
                    var r = cards[1].GetBoundingClientRect();
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move,
                        PointerType.Mouse,
                        1,
                        r.Center,
                        PointerButtons.None,
                        PointerButtons.None,
                        KeyModifiers.None,
                        TimeSpan.FromMilliseconds(16)));
                    runFrame();
                }
            });

        // 2. Interactive Light state: expanded editorial article sheet over 10px frosted blurred backdrop,
        // full-bleed vector hero with uncut frosted tag pill, 36px frosted circular close button, author byline + pull quote.
        RenderVisualShot(
            Path.Combine(ShotDir, "CardToArticle_interactive.png"),
            width: 960f,
            height: 920f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Children =
                [
                    new CardToArticle
                    {
                        Items = CardToArticleSamples.Stories(),
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var cards = FindAllBySlot(root.RootElement, "arc-card-to-article-card");
                var center = cards[0].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, center, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                // Settle full spring open (~1.3s).
                for (int i = 0; i < 85; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Clear keyboard focus ring on close button so the clean frosted pill renders naturally.
                root.FocusManager.ClearFocus();
                runFrame();
            });

        // 3. Dark theme state: expanded "Counting meteors" night-sky article in Dark appearance.
        RenderVisualShot(
            Path.Combine(ShotDir, "CardToArticle_dark.png"),
            width: 960f,
            height: 920f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Children =
                [
                    new CardToArticle
                    {
                        Items = CardToArticleSamples.AllStories(),
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var cards = FindAllBySlot(root.RootElement, "arc-card-to-article-card");
                var center = cards[5].GetBoundingClientRect().Center; // city-meteors night sky!
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, center, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                for (int i = 0; i < 85; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                root.FocusManager.ClearFocus();
                runFrame();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "CardToArticle_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CardToArticle_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CardToArticle_dark.png")));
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
                // Fall back to next candidate or TestTextEngine.
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }

    #endregion
}
