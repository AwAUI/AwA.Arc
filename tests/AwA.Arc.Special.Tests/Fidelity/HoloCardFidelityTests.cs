using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class HoloCardFidelityTests
{
    private const string ShotsDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly SvgDocument s_moonIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"48\" height=\"48\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#F5F1EA\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z\"/></svg>");

    private static readonly SvgDocument s_sparklesIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#AEBEDF\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z M20 3v4 M22 5h-4 M4 17v2 M5 18H3\"/></svg>");

    [Fact]
    public void HoloCardMath_MatchesOfficialDesignReference()
    {
        var size = HoloCardMath.CardSize(double.PositiveInfinity, double.PositiveInfinity);
        Assert.Equal(300f, size.Width, 0.01f);
        Assert.Equal(420f, size.Height, 0.01f);

        var clamped = HoloCardMath.CardSize(290, 600, 290);
        Assert.Equal(290f, clamped.Width, 0.01f);
        Assert.Equal(406f, clamped.Height, 0.01f);

        var (rxTopRight, ryTopRight) = HoloCardMath.Tilt(1.0, 0.0, 14.0);
        Assert.Equal(14.0, rxTopRight, 6);
        Assert.Equal(14.0, ryTopRight, 6);

        var (rxBottomLeft, ryBottomLeft) = HoloCardMath.Tilt(0.0, 1.0, 14.0);
        Assert.Equal(-14.0, rxBottomLeft, 6);
        Assert.Equal(-14.0, ryBottomLeft, 6);

        Assert.Equal(1.0, HoloCardMath.Scale(0.0), 6);
        Assert.Equal(1.035, HoloCardMath.Scale(1.0), 6);

        Assert.Equal(0.35, HoloCardMath.Shine(0.0, 0.0), 6);
        Assert.Equal(1.0, HoloCardMath.Shine(1.0, 0.0), 6);
        Assert.Equal(1.0, HoloCardMath.Shine(0.0, 90.0), 6);

        var (sox, soy) = HoloCardMath.ShadowOffset(10.0, -10.0);
        Assert.Equal(9.0, sox, 6);
        Assert.Equal(27.0, soy, 6);
        Assert.Equal(0.28, HoloCardMath.ShadowAlpha(0.0), 6);
        Assert.Equal(0.40, HoloCardMath.ShadowAlpha(1.0), 6);

        Assert.Equal(90.0, HoloCardMath.Hue(0.5, 0.5, 90.0), 6);
        Assert.Equal(90.0, HoloCardMath.Hue(1.0, 1.0, 0.0), 6);
        Assert.Equal(-90.0, HoloCardMath.Hue(0.0, 0.0, 0.0), 6);

        var (fx, fy) = HoloCardMath.FoilPosition(0.5, 0.25, 90.0);
        Assert.Equal(1.1, fx, 6);
        Assert.Equal(0.25, fy, 6);

        var (gx, gy) = HoloCardMath.GlitterDrift(1.0, 0.0);
        Assert.Equal(-18.0, gx, 6);
        Assert.Equal(18.0, gy, 6);

        Assert.False(HoloCardMath.IsFlippedAt(0.0));
        Assert.True(HoloCardMath.IsFlippedAt(180.0));
        Assert.False(HoloCardMath.IsFlippedAt(360.0));
        Assert.True(HoloCardMath.IsFlippedAt(-180.0));
        Assert.Equal(180.0, HoloCardMath.NextFlipTarget(0.0, HoloCardFlipSide.Right), 6);
        Assert.Equal(-180.0, HoloCardMath.NextFlipTarget(0.0, HoloCardFlipSide.Left), 6);

        var mFront = HoloCardMath.PlaneMatrix(290, 406, 900, 1.0, 0.0, 0.0);
        var mBack = HoloCardMath.PlaneMatrix(290, 406, 900, 1.0, 0.0, 180.0);
        Assert.True(HoloCardMath.FacesViewer(in mFront, 290f, 406f));
        Assert.False(HoloCardMath.FacesViewer(in mBack, 290f, 406f));
    }

    [Fact]
    public void HoloCard_SpringTiltAndDirectionalFlip_RetainsZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 600f);
        var events = new List<HoloCardFlippedEventArgs>();
        var card = new HoloCard
        {
            Width = 290,
            Label = "Mira Okafor, Lumen Society patron pass",
            FlippedChanged = e => events.Add(e),
        };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-10 bg-background",
            Children = [card],
        });

        var faceEl = host.FindBySlot("arc-holo-card-face")!;
        var frontEl = host.FindBySlot("arc-holo-card-front")!;
        var backEl = host.FindBySlot("arc-holo-card-back")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count);

        var rect = faceEl.GetBoundingClientRect();
        // Move pointer to top-right quadrant -> positive rotateX and positive rotateY
        host.MoveTo(new Point(rect.Left + rect.Width * 0.85f, rect.Top + rect.Height * 0.15f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.True(card.CurrentTiltX > 5.0, $"Expected positive X tilt, got {card.CurrentTiltX}");
        Assert.True(card.CurrentTiltY > 5.0, $"Expected positive Y tilt, got {card.CurrentTiltY}");
        Assert.True(card.CurrentHover > 0.7, $"Expected hover lift, got {card.CurrentHover}");

        // Click right half -> spins +180°
        host.ClickAt(new Point(rect.Left + rect.Width * 0.75f, rect.Top + rect.Height * 0.5f));
        Assert.Single(events);
        Assert.True(events[0].IsFlipped);
        Assert.Equal(HoloCardFlipSide.Right, events[0].Side);
        Assert.Equal(180.0, card.CurrentFlipTarget, 4);

        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        Assert.True(card.CurrentFlipAngle > 10.0 && card.CurrentFlipAngle < 180.0,
            $"Expected mid-spin flip angle, got {card.CurrentFlipAngle}");

        // Settle
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(180.0, card.CurrentFlipAngle, 0.5);

        // Click left half -> spins back to 0° (−180°)
        host.ClickAt(new Point(rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.5f));
        Assert.Equal(2, events.Count);
        Assert.False(events[1].IsFlipped);
        Assert.Equal(HoloCardFlipSide.Left, events[1].Side);
        Assert.Equal(0.0, card.CurrentFlipTarget, 4);

        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, card.CurrentFlipAngle, 0.5);

        // Keyboard Enter -> spins +180°
        host.KeyDown(faceEl, PhysicalKey.Enter, "Enter");
        Assert.Equal(3, events.Count);
        Assert.True(events[2].IsFlipped);
        Assert.Equal(HoloCardFlipSide.Keyboard, events[2].Side);

        // Verify ZERO DOM rebuilds across all pointer moves, tilts, and flips!
        Assert.Same(faceEl, host.FindBySlot("arc-holo-card-face"));
        Assert.Same(frontEl, host.FindBySlot("arc-holo-card-front"));
        Assert.Same(backEl, host.FindBySlot("arc-holo-card-back"));
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoloCard_TiltOnlyBadge_DoesNotFlipOrTakeFocus()
    {
        using var host = new SpecialTestHost(width: 500f, height: 500f);
        int flipCount = 0;
        var badge = new HoloCard
        {
            Width = 220,
            MaxTilt = 8,
            Intensity = 0.5,
            Label = "Night owl achievement badge",
            OnFlippedChanged = _ => flipCount++,
            Front = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center",
                Style = "background: #F5F1EA;",
                Children = [new UIText("Night owl") { Style = "color: #262117;" }],
            },
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-10 bg-background",
            Children = [badge],
        });

        Assert.False(badge.CanFlip);
        var face = host.FindBySlot("arc-holo-card-face")!;
        Assert.Equal("group", face.GetAttribute("role"));
        Assert.Equal("true", face.GetAttribute("data-tilt-only"));
        Assert.Null(host.FindBySlot("arc-holo-card-back"));

        host.Click(face);
        Assert.Equal(0, flipCount);
        Assert.Equal(0.0, badge.CurrentFlipTarget, 4);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoloCard_ReducedMotion_CrossFadesWithoutTiltOrSpin()
    {
        using var host = new SpecialTestHost(width: 500f, height: 500f);
        var card = new HoloCard
        {
            Width = 220,
            ReducedMotion = true,
            Label = "Gift card, 50 credits",
        };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-10 bg-background",
            Children = [card],
        });

        var face = host.FindBySlot("arc-holo-card-face")!;
        var rect = face.GetBoundingClientRect();

        // Pointer move must NOT tilt under reduced motion
        host.MoveTo(new Point(rect.Left + rect.Width * 0.9f, rect.Top + rect.Height * 0.1f));
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, card.CurrentTiltX, 6);
        Assert.Equal(0.0, card.CurrentTiltY, 6);

        // Click triggers 240 ms cross-fade
        host.Click(face);
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);
        Assert.True(card.CurrentFade > 0.1 && card.CurrentFade < 0.99, $"Expected mid-fade, got {card.CurrentFade}");

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, card.CurrentFade, 0.01);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoloCard_VisualVerification_RendersDefaultInteractiveAndDarkScreenshots()
    {
        Directory.CreateDirectory(ShotsDir);

        // 1. Default light-theme showcase: Mira Okafor Preview pass + Night Owl tilt-only Badge
        using (var host = new SpecialTestHost(width: 820f, height: 560f, scale: 2f))
        {
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background",
                Style = "gap: 56px; padding: 48px;",
                Children =
                [
                    new HoloCard
                    {
                        Width = 290,
                        Label = "Mira Okafor, Lumen Society patron pass",
                    },
                    BuildNightOwlBadge(),
                ],
            });
            host.SavePng(Path.Combine(ShotsDir, "HoloCard_default.png"), ArcThemeManager.Tokens.Background);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Interactive state: strongly tilted Mira front (rainbow diffraction foil + glitter + specular glare + leaning shadow)
        //    next to flipped Back ("Clear skies · Telescope bay 4, Fridays at dusk · Pass LX-0417-MO")
        using (var host = new SpecialTestHost(width: 860f, height: 560f, scale: 2f))
        {
            var tiltedFront = new HoloCard
            {
                Width = 290,
                Label = "Mira Okafor tilted",
            };
            var flippedBack = new HoloCard
            {
                Width = 290,
                IsFlipped = true,
                TiltX = -8.0,
                TiltY = -10.0,
                Label = "Mira Okafor back",
            };
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background",
                Style = "gap: 64px; padding: 48px;",
                Children = [tiltedFront, flippedBack],
            });

            var faces = host.FindAllBySlot("arc-holo-card-face");
            var frontRect = faces[0].GetBoundingClientRect();
            host.MoveTo(new Point(frontRect.Left + frontRect.Width * 0.82f, frontRect.Top + frontRect.Height * 0.18f));
            for (int i = 0; i < 30; i++) host.AdvanceClock(16);

            host.SavePng(Path.Combine(ShotsDir, "HoloCard_interactive.png"), ArcThemeManager.Tokens.Background);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Dark theme showcase: tilted Mira pass + Ada Brennan Controlled pass + ReducedMotion Gift card
        try
        {
            ArcThemeManager.Apply(b => b.Appearance(ArcAppearance.Dark));
            using var host = new SpecialTestHost(width: 1040f, height: 560f, scale: 2f, resetTheme: false);
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background",
                Style = "gap: 48px; padding: 48px;",
                Children =
                [
                    new HoloCard
                    {
                        Width = 270,
                        TiltX = 7.5,
                        TiltY = 9.5,
                        Label = "Mira Okafor dark",
                    },
                    BuildAdaControlledCard(),
                    BuildGiftCardReducedMotion(),
                ],
            });
            host.SavePng(Path.Combine(ShotsDir, "HoloCard_dark.png"), ArcThemeManager.Tokens.Background);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    private static HoloCard BuildNightOwlBadge()
    {
        return new HoloCard
        {
            Width = 220,
            MaxTilt = 8,
            Intensity = 0.5,
            Label = "Night owl achievement badge",
            Front = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #F5F1EA; gap: 10px; padding: 20px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-center rounded-full",
                        Style = "width: 104px; height: 104px; background: #DC855D;",
                        Children =
                        [
                            new AwAUI.UI.Svg(s_moonIcon) { Class = "block", Style = "width: 48px; height: 48px;" },
                        ],
                    },
                    new UIText("Night owl") { Class = "font-medium", Style = "font-size: 22px; color: #262117;" },
                    new UIText("30 late-night deploys") { Style = "font-size: 13px; color: #686357;" },
                ],
            },
        };
    }

    private static HoloCard BuildAdaControlledCard()
    {
        return new HoloCard
        {
            Width = 240,
            TiltX = -5.0,
            TiltY = 8.0,
            Label = "Spring summit pass, Ada Brennan",
            Front = new Div
            {
                Class = "flex h-full w-full flex-col",
                Style = "background: #0D1936;",
                Children =
                [
                    new Div
                    {
                        Class = "relative flex flex-1 items-center justify-center",
                        Style = "background: radial-gradient(90% 70% at 30% 25%, #2C807C 0%, #172A5A 60%, #0D1936 100%);",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-center rounded-full",
                                Style = "width: 96px; height: 96px; background: #70C1A5;",
                                Children =
                                [
                                    new UIText("AB") { Class = "font-semibold", Style = "font-size: 36px; color: #0D1936;" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "padding: 18px; gap: 2px;",
                        Children =
                        [
                            new UIText("Ada Brennan") { Class = "font-medium", Style = "font-size: 22px; color: #F5F5F5;" },
                            new UIText("Speaker · Spring summit") { Style = "font-size: 13px; color: #AEBEDF;" },
                        ],
                    },
                ],
            },
            Back = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #0D1936; gap: 6px; padding: 20px;",
                Children =
                [
                    new UIText("Hall C") { Class = "font-medium", Style = "font-size: 26px; color: #F5F5F5;" },
                    new UIText("Thursday, 10:30") { Style = "font-size: 14px; color: #AEBEDF;" },
                ],
            },
        };
    }

    private static HoloCard BuildGiftCardReducedMotion()
    {
        return new HoloCard
        {
            Width = 220,
            ReducedMotion = true,
            Label = "Gift card, 50 credits",
            Front = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #172A5A; gap: 6px; padding: 20px;",
                Children =
                [
                    new AwAUI.UI.Svg(s_sparklesIcon) { Class = "block", Style = "width: 40px; height: 40px;" },
                    new UIText("A gift for you") { Class = "font-medium", Style = "font-size: 20px; color: #F5F5F5;" },
                    new UIText("Turn it over") { Style = "font-size: 13px; color: #AEBEDF;" },
                ],
            },
            Back = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #172A5A; gap: 6px; padding: 20px;",
                Children =
                [
                    new UIText("50 credits") { Class = "font-medium", Style = "font-size: 30px; color: #F5F5F5;" },
                    new UIText("Code GLOW-7Q4K") { Style = "font-size: 13px; color: #AEBEDF;" },
                ],
            },
        };
    }
}
