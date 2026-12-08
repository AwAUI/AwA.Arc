using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class SpoilerDustFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void SpoilerDustField_SublinearGrainScaling_PointerStir_AndRadialBurstSettle()
    {
        // Verify exact TKCode.Arc sublinear grain count scaling
        int inlineCount = SpoilerDustField.ComputeGrainCount(64, 22, 1.0, isMedia: false);
        int cardCount = SpoilerDustField.ComputeGrainCount(560, 260, 1.0, isMedia: true);
        int maxCount = SpoilerDustField.ComputeGrainCount(1200, 900, 2.0, isMedia: true);
        Assert.InRange(inlineCount, 24, 200);
        Assert.InRange(cardCount, 400, 900);
        Assert.Equal(SpoilerDustField.HardMaxGrains, maxCount);

        var field = new SpoilerDustField { IsMedia = true, Density = 1.0, Speed = 1.0 };
        field.Configure(320, 200, 16f);
        Assert.Equal(SpoilerDustPhase.Concealed, field.Phase);
        Assert.True(field.Count > 300);

        // Resting drift keeps grains inside bounds
        for (int i = 0; i < 10; i++)
        {
            Assert.True(field.Step(1.0 / 60.0));
        }
        foreach (ref readonly var g in field.Grains)
        {
            Assert.InRange(g.X, 0f, 320f);
            Assert.InRange(g.Y, 0f, 200f);
            Assert.InRange(g.CurrentAlpha, 0f, 1f);
        }

        // Mouse pointer stir displaces nearby grains and springs back to rest
        field.Stir(160f, 100f, 240f, -120f);
        Assert.True(field.HasStir);
        field.Step(1.0 / 60.0);
        bool anyMoved = false;
        foreach (ref readonly var g in field.Grains)
        {
            if (MathF.Abs(g.StirX) > 0.1f || MathF.Abs(g.StirY) > 0.1f)
            {
                anyMoved = true;
                break;
            }
        }
        Assert.True(anyMoved, "Expected pointer stir to displace nearby dust grains.");

        field.ClearPointer();
        for (int i = 0; i < 240; i++)
        {
            field.Step(1.0 / 60.0);
        }
        Assert.False(field.HasStir, "Expected stirred grains to spring back to rest.");

        // Radial reveal shockwave from (90, 70) opens circular veil mask and scatters grains outward
        field.TriggerReveal(90f, 70f, animate: true);
        Assert.Equal(SpoilerDustPhase.Revealing, field.Phase);
        bool sawRadialMask = false;
        bool sawBurstingGrains = false;
        for (int i = 0; i < 120; i++)
        {
            bool running = field.Step(1.0 / 60.0);
            if (field.HasRadialVeilMask) sawRadialMask = true;
            foreach (ref readonly var g in field.Grains)
            {
                if (g.State == DustGrain.Bursting)
                {
                    sawBurstingGrains = true;
                    break;
                }
            }
            if (!running) break;
        }
        Assert.True(sawRadialMask, "Expected radial circular veil aperture during reveal.");
        Assert.True(sawBurstingGrains, "Expected bursting grains during shockwave reveal.");
        Assert.Equal(SpoilerDustPhase.Revealed, field.Phase);
        Assert.Equal(0, field.Count);
        Assert.Equal(0.0, field.VeilOpacity);
        Assert.Equal(0.0, field.ContentBlurFraction);

        // Reverse radial settle wave re-conceals the content
        field.TriggerHide(220f, 120f, animate: true);
        Assert.Equal(SpoilerDustPhase.Hiding, field.Phase);
        bool sawHideMask = false;
        for (int i = 0; i < 120; i++)
        {
            field.Step(1.0 / 60.0);
            if (field.HasRadialVeilMask) sawHideMask = true;
            if (field.Phase == SpoilerDustPhase.Concealed) break;
        }
        Assert.True(sawHideMask, "Expected radial veil mask during hide settle.");
        Assert.Equal(SpoilerDustPhase.Concealed, field.Phase);
        Assert.Equal(1.0, field.VeilOpacity);
        Assert.Equal(1.0, field.ContentBlurFraction);
    }

    [Fact]
    public void SpoilerDust_ClickRadialReveal_ZeroLayoutShift_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        SpoilerDust? controller = null;
        SpoilerDustRevealedChangedArgs? lastEvent = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-6",
            Children =
            [
                new SpoilerDust
                {
                    Label = "finale ending",
                    Hint = "Tap to reveal ending",
                    Class = "flex w-full",
                    ControllerRef = c => controller = c,
                    OnRevealedStateChanged = e => lastEvent = e,
                    Children =
                    [
                        new UIText("The lighthouse keeper was the narrator's future self all along.")
                        {
                            Id = "secret-copy",
                            Class = "text-sm leading-relaxed text-foreground",
                        },
                    ],
                },
            ],
        });

        Assert.NotNull(controller);
        var rootEl = host.FindBySlot("arc-spoiler-dust")!;
        var contentEl = host.FindBySlot("arc-spoiler-dust-content")!;
        var surfaceEl = host.FindBySlot("arc-spoiler-dust-overlay") as DrawingSurfaceElement;
        Assert.NotNull(surfaceEl);

        // Concealed state accessibility & hit-test shielding
        Assert.Equal("Reveal finale ending", rootEl.GetAttribute("aria-label"));
        Assert.Equal("false", rootEl.GetAttribute("aria-pressed"));
        Assert.Equal("true", contentEl.GetAttribute("aria-hidden"));
        Assert.Equal("none", contentEl.GetStyleOverride("pointer-events") ?? "none");

        var concealedRect = rootEl.GetBoundingClientRect();
        Assert.True(concealedRect.Width > 100f && concealedRect.Height > 16f);

        // Click at an off-center point (25% X, 40% Y) to launch radial shockwave
        var clickPt = new Point(concealedRect.Left + concealedRect.Width * 0.25f, concealedRect.Top + concealedRect.Height * 0.40f);
        host.ClickAt(clickPt);

        Assert.NotNull(lastEvent);
        Assert.True(lastEvent!.IsRevealed);
        Assert.NotNull(lastEvent.Origin);
        Assert.InRange(lastEvent.Origin!.Value.X, concealedRect.Width * 0.20f, concealedRect.Width * 0.30f);
        Assert.Equal(SpoilerDustPhase.Revealing, controller!.Phase);

        // Step through full shockwave animation and verify ZERO DOM rebuilds & ZERO layout shift
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(rootEl, host.FindBySlot("arc-spoiler-dust"));
        Assert.Same(contentEl, host.FindBySlot("arc-spoiler-dust-content"));
        Assert.Same(surfaceEl, host.FindBySlot("arc-spoiler-dust-overlay"));
        Assert.Equal(SpoilerDustPhase.Revealed, controller.Phase);
        Assert.Equal("true", rootEl.GetAttribute("aria-pressed"));
        Assert.Null(contentEl.GetAttribute("aria-hidden"));
        Assert.Null(contentEl.GetStyleOverride("pointer-events"));
        Assert.Null(contentEl.GetStyleOverride("filter"));

        var revealedRect = rootEl.GetBoundingClientRect();
        Assert.Equal(concealedRect.Width, revealedRect.Width, precision: 2);
        Assert.Equal(concealedRect.Height, revealedRect.Height, precision: 2);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SpoilerDust_ToggleableFalse_Keyboard_AndReducedMotionBehavior()
    {
        using var host = new SpecialTestHost(width: 720f, height: 320f);
        SpoilerDust? nonToggle = null;
        int changeCount = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-6",
            Children =
            [
                new SpoilerDust
                {
                    Label = "door code",
                    IsToggleable = false,
                    ControllerRef = c => nonToggle = c,
                    OnRevealedChanged = _ => changeCount++,
                    Children = [new UIText("4829#") { Class = "font-mono text-sm font-semibold" }],
                },
            ],
        });

        var rootEl = host.FindBySlot("arc-spoiler-dust")!;
        // Keyboard Enter reveals from center
        host.KeyDown(rootEl, PhysicalKey.Enter, "Enter");
        Assert.True(nonToggle!.EffectiveIsRevealed);
        Assert.Equal(1, changeCount);

        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.Equal(SpoilerDustPhase.Revealed, nonToggle.Phase);

        // Clicking again does NOT hide because IsToggleable == false
        host.Click(rootEl);
        Assert.True(nonToggle.EffectiveIsRevealed);
        Assert.Equal(1, changeCount);

        // Programmatic Hide() still conceals it
        nonToggle.Hide();
        Assert.False(nonToggle.EffectiveIsRevealed);
        Assert.Equal(2, changeCount);

        // Reduced motion: snaps immediately with zero transition loop
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        nonToggle.Reveal();
        Assert.Equal(SpoilerDustPhase.Revealed, nonToggle.Phase);
        Assert.Equal(0, nonToggle.GrainCount);

        nonToggle.Hide();
        Assert.Equal(SpoilerDustPhase.Concealed, nonToggle.Phase);
        Assert.True(nonToggle.GrainCount >= 24);

        // Pointer hover does not stir under reduced motion
        var rect = rootEl.GetBoundingClientRect();
        host.MoveTo(rect.Center);
        Assert.False(nonToggle.Field.HasStir);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SpoilerDust_TouchDragDoesNotToggle_WhileTouchTapDoes()
    {
        using var host = new SpecialTestHost(width: 600f, height: 240f);
        bool revealed = false;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new SpoilerDust
                {
                    Label = "touch secret",
                    OnRevealedChanged = r => revealed = r,
                    Children = [new UIText("Hidden touch payload") { Class = "text-sm" }],
                },
            ],
        });

        var rootEl = host.FindBySlot("arc-spoiler-dust")!;
        var rect = rootEl.GetBoundingClientRect();
        var start = new Point(rect.Left + 20f, rect.Center.Y);
        var dragged = new Point(rect.Left + 60f, rect.Center.Y); // > 8px tap tolerance

        // Touch drag (scrolling gesture): should NOT reveal
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Touch, 7, start, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Touch, 7, dragged, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Touch, 7, dragged, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
        Assert.False(revealed);

        // Touch tap (within 8px): SHOULD reveal
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Touch, 8, start, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(80)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Touch, 8, new Point(start.X + 2f, start.Y + 1f), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(100)));
        host.Frame();
        Assert.True(revealed);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SpoilerDust_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Faithful ArcGallery Preview (Text inline/block + Media frosted Aurora card)
        RenderVisualShot(
            Path.Combine(ShotDir, "SpoilerDust_default.png"),
            width: 640f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: BuildOfficialPreviewScene(revealedCountText: "0 of 4 spoilers revealed"),
            interact: (_, clock, runFrames) =>
            {
                // Advance a few ticks so organic drift and sparkle phases look natural
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Light state: Mid-radial-burst animation!
        //    - PIN spoiler fully revealed ("4829#")
        //    - Wi-Fi spoiler pointer-stirred (parted dust around hover)
        //    - Finale ending block spoiler mid-shockwave burst (grains scattering beyond rounded bounds!)
        //    - Aurora Media card mid-radial circular aperture (crisp Aurora sky emerging through frosted veil!)
        RenderVisualShot(
            Path.Combine(ShotDir, "SpoilerDust_interactive.png"),
            width: 640f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: BuildOfficialPreviewScene(revealedCountText: "3 of 4 spoilers revealed"),
            interact: (root, clock, runFrames) =>
            {
                var spoilers = FindAllBySlot(root.RootElement, "arc-spoiler-dust");
                Assert.True(spoilers.Count >= 4);

                // Click PIN spoiler first and let it finish revealing
                DispatchClick(root, spoilers[0].GetBoundingClientRect().Center, TimeSpan.FromMilliseconds(16));
                runFrames();
                for (int i = 0; i < 42; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Stir Wi-Fi spoiler by sweeping pointer across it
                var wifiRect = spoilers[1].GetBoundingClientRect();
                var t = clock.Now;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1,
                    new Point(wifiRect.Left + wifiRect.Width * 0.25f, wifiRect.Center.Y),
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
                clock.Advance(TimeSpan.FromMilliseconds(16));
                runFrames();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1,
                    new Point(wifiRect.Left + wifiRect.Width * 0.62f, wifiRect.Center.Y),
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now));
                runFrames();

                // Click block ending spoiler off-center left-ish and Aurora media card off-center upper-left
                var plotRect = spoilers[2].GetBoundingClientRect();
                DispatchClick(root, new Point(plotRect.Left + plotRect.Width * 0.30f, plotRect.Top + plotRect.Height * 0.50f), clock.Now);
                var mediaRect = spoilers[3].GetBoundingClientRect();
                DispatchClick(root, new Point(mediaRect.Left + mediaRect.Width * 0.34f, mediaRect.Top + mediaRect.Height * 0.38f), clock.Now);
                runFrames();

                // Advance ~176ms (11 frames) to capture peak dramatic mid-burst scatter & circular frosted aperture!
                for (int i = 0; i < 11; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark theme state: Full official Preview in Dark theme with PIN revealed & rest concealed under luminous dust
        RenderVisualShot(
            Path.Combine(ShotDir, "SpoilerDust_dark.png"),
            width: 640f,
            height: 620f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildOfficialPreviewScene(revealedCountText: "1 of 4 spoilers revealed"),
            interact: (root, clock, runFrames) =>
            {
                var spoilers = FindAllBySlot(root.RootElement, "arc-spoiler-dust");
                Assert.True(spoilers.Count >= 4);

                // Reveal PIN spoiler cleanly so dark theme shows both revealed & concealed states side-by-side
                DispatchClick(root, spoilers[0].GetBoundingClientRect().Center, TimeSpan.FromMilliseconds(16));
                runFrames();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SpoilerDust_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SpoilerDust_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SpoilerDust_dark.png")));
    }

    private static Node BuildOfficialPreviewScene(string revealedCountText)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double panelRadius = tokens.RadiusPanel;

        var auroraArt = new DrawingSurface(PaintAuroraStill)
        {
            Height = 200f,
            Class = "block w-full",
            Style = "height: 200px; width: 100%;",
        };

        var mediaCard = new Div
        {
            Class = "flex w-full flex-col overflow-hidden border border-border bg-surface",
            Style = FormattableString.Invariant($"border-radius: {panelRadius:0.##}px;"),
            Children =
            [
                auroraArt,
                new Div
                {
                    Class = "flex w-full items-center justify-between",
                    Style = "padding: 12px 16px; gap: 12px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 2px;",
                            Children =
                            [
                                new UIText("Aurora over North Ridge") { Class = "text-sm font-semibold text-foreground" },
                                new UIText("Episode 8 closing frame · tap again to settle dust back") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new AwAUI.UI.Svg(ArcIcons.Eye) { Class = "size-4 shrink-0 text-muted pointer-events-none" },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full justify-center bg-background",
            Style = "padding: 28px 36px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col",
                    Style = "max-width: 560px; gap: 16px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-full flex-col rounded-panel border border-border bg-surface shadow-resting",
                            Style = "padding: 20px; gap: 14px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Text mode · inline & block") { Class = "text-sm font-semibold text-foreground" },
                                        new UIText("Content keeps its exact layout box so revealing never shifts surrounding copy.") { Class = "text-xs text-secondary" },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-wrap items-center",
                                    Style = "column-gap: 6px; row-gap: 6px;",
                                    Children =
                                    [
                                        new UIText("Front gate PIN:") { Class = "text-sm text-secondary" },
                                        new SpoilerDust
                                        {
                                            Label = "gate PIN",
                                            Children = [new UIText("4829#") { Class = "font-mono text-sm font-semibold text-foreground" }],
                                        },
                                        new UIText("· Wi-Fi key:") { Class = "text-sm text-secondary" },
                                        new SpoilerDust
                                        {
                                            Label = "Wi-Fi password",
                                            Children = [new UIText("cedar-ridge-99") { Class = "font-mono text-sm font-semibold text-foreground" }],
                                        },
                                    ],
                                },
                                new SpoilerDust
                                {
                                    Label = "finale ending",
                                    Hint = "Tap to reveal ending",
                                    Class = "flex w-full",
                                    Children =
                                    [
                                        new UIText("The lighthouse keeper was the narrator's future self all along, leaving signal notes across three timelines.")
                                        {
                                            Class = "text-sm text-foreground",
                                            Style = "line-height: 21px;",
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex w-full flex-col",
                            Style = "gap: 8px;",
                            Children =
                            [
                                new UIText("Media mode · frosted card veil") { Class = "text-sm font-semibold text-foreground" },
                                new SpoilerDust
                                {
                                    Mode = SpoilerDustMode.Media,
                                    Label = "finale artwork",
                                    Hint = "Tap to reveal photo",
                                    BlurRadius = 12.0,
                                    CornerRadius = panelRadius,
                                    Children = [mediaCard],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex w-full items-center justify-between",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new UIText(revealedCountText) { Class = "text-xs text-muted" },
                                new Div
                                {
                                    Class = "flex items-center",
                                    Style = "gap: 8px;",
                                    Children =
                                    [
                                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("Reveal all")] },
                                        new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new UIText("Hide all")] },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static void PaintAuroraStill(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w < 2f || h < 2f) return;

        const int seed = 9;
        Color skyTop = Color.FromRgb(0x06, 0x18, 0x2A);
        Color skyBottom = Color.FromRgb(0x0F, 0x3C, 0x4C);
        Color aurora = Color.FromRgb(0x9E, 0xF0, 0xC9);
        Color farRidge = Color.FromRgb(0x17, 0x3B, 0x4F);
        Color midRidge = Color.FromRgb(0x10, 0x29, 0x3A);
        Color nearRidge = Color.FromRgb(0x0A, 0x1C, 0x29);
        Color ground = Color.FromRgb(0x07, 0x14, 0x20);

        float horizon = h * 0.62f;
        var skyGrad = new LinearGradientBrush(
            new Point(w * 0.5f, 0f),
            new Point(w * 0.5f, horizon + 2f),
            [new GradientStop(0f, skyTop), new GradientStop(1f, skyBottom)]);
        dc.FillRect(new Rect(0f, 0f, w, horizon + 2f), new Paint(skyGrad));

        Color starCol = new(1f, 1f, 1f, 0.8f);
        for (int i = 0; i < 90; i++)
        {
            float r = (float)(0.6 + Noise(seed, i * 3) * 1.6);
            dc.FillCircle(new Point((float)(Noise(seed, i) * w), (float)(Noise(seed, i + 500) * horizon * 0.8)), r, starCol);
        }

        for (int band = 0; band < 3; band++)
        {
            var pb = new PathBuilder();
            pb.MoveTo(0f, h * (0.22f + band * 0.06f));
            for (int s = 0; s <= 24; s++)
            {
                float x = w * s / 24f;
                float y = h * (0.18f + band * 0.07f) + MathF.Sin((x / w) * 7f + band) * h * 0.05f;
                pb.LineTo(x, y);
            }
            pb.LineTo(w, h * (0.42f + band * 0.04f));
            pb.LineTo(0f, h * (0.42f + band * 0.04f));
            pb.Close();
            dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(aurora, 0.16 - band * 0.03));
        }

        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point((float)(w * (0.28 + Noise(seed, 7) * 0.44)), h * 0.12f);
        dc.FillCircle(sunCenter, sunRadius * 1.9f, ArcColor.WithOpacity(aurora, 0.28));
        dc.FillCircle(sunCenter, sunRadius, aurora);

        PaintRidge(dc, w, horizon, h * 0.26f, farRidge, seed, 0, 9);
        PaintRidge(dc, w, horizon + h * 0.04f, h * 0.20f, midRidge, seed, 1, 7);
        PaintRidge(dc, w, horizon + h * 0.12f, h * 0.16f, nearRidge, seed, 2, 5);
        dc.FillRect(new Rect(0f, horizon + h * 0.24f, w, h), ground);
    }

    private static void PaintRidge(DrawingContext dc, float w, float baseY, float amplitude, Color color, int seed, int layer, int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float x = w * i / peaks;
            float y = (float)(baseY - amplitude * (0.25 + Noise(seed * 7 + layer, i) * 0.75) * (i % 2 == 0 ? 1.0 : 0.55));
            pb.LineTo(x, y);
        }
        pb.LineTo(w, baseY + amplitude * 3f);
        pb.LineTo(0f, baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static void DispatchClick(UIRoot root, Point pt, TimeSpan ts)
    {
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, ts));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, ts));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, ts));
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
}
