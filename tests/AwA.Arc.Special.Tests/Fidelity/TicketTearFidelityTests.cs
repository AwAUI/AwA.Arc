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
public sealed class TicketTearFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void TicketTear_Geometry_HolesNotchesFibersAndHingeSnapMatchArcSpec()
    {
        var geom = new TicketTearGeometry(
            bodyWidth: 312.0,
            stubWidth: 104.0,
            height: 180.0,
            corner: 0.0,
            notch: 8.0,
            inset: 4.5,
            holeRadius: 2.0,
            holePitch: 10.0);

        // Span = 180 - 16 = 164; count = floor(164 / 10) - 1 = 15 holes evenly distributed
        Assert.Equal(15, geom.Holes.Count);
        Assert.True(geom.Holes[0] > geom.Notch);
        Assert.True(geom.Holes[^1] < geom.Height - geom.Notch);

        // SnapHinge never cuts through the middle of a hole; snaps to hole - HoleRadius
        double midHole = geom.Holes[5];
        double snapped = geom.SnapHinge(midHole);
        Assert.Equal(midHole - geom.HoleRadius, snapped, precision: 6);

        // Fibers add jagged slivers beyond the plain torn outline
        var plainBody = new List<TicketTearGeometry.DPoint>();
        var fiberBody = new List<TicketTearGeometry.DPoint>();
        geom.BuildBody(plainBody, fibers: false);
        geom.BuildBody(fiberBody, fibers: true);
        Assert.True(fiberBody.Count > plainBody.Count, "Expected fiber body edge to contain loose paper fiber vertices.");
        Assert.True(TicketTearGeometry.Area(plainBody) > 312.0 * 170.0);

        // Flap + attached stub partition the stub cleanly at a snapped hinge
        var attached = new List<TicketTearGeometry.DPoint>();
        var flap = new List<TicketTearGeometry.DPoint>();
        geom.BuildAttachedStub(attached, snapped);
        geom.BuildFlap(flap, snapped, fibers: true);
        Assert.True(attached.Count >= 4);
        Assert.True(flap.Count >= 8);
    }

    [Fact]
    public void TicketTear_Motion_MonotonicDragEarlyReleaseFlickRipAndFallPhysics()
    {
        double[] holes = [20.0, 40.0, 60.0, 80.0, 100.0, 120.0];
        var motion = new TicketTearMotion { CanMove = true };
        motion.Configure(height: 148.0, notch: 8.0, holes: holes);

        int freedCount = 0;
        int finishedCount = 0;
        motion.Freed += () => freedCount++;
        motion.Finished += () => finishedCount++;

        // Dragging down advances progress monotonically; pulling back never reverses progress
        motion.Grab();
        motion.Drag(pullX: 12.0, pullY: 50.0, velX: 40.0, velY: 120.0);
        double p1 = motion.Progress;
        Assert.True(p1 > 0.35 && p1 < 0.42, $"Unexpected drag progress: {p1}");
        Assert.True(motion.HolesTorn >= 2);
        Assert.True(motion.AngleTarget > 0.0);

        // Advance spring so flap bends visibly
        for (int i = 0; i < 20; i++) motion.Step(1.0 / 60.0);
        double bentAngle = motion.Angle;
        Assert.True(bentAngle > 0.05);

        // Pulling backwards does not undo the tear
        motion.Drag(pullX: 0.0, pullY: 10.0, velX: 0.0, velY: -100.0);
        Assert.Equal(p1, motion.Progress, precision: 6);

        // Releasing slowly springs flap back toward RestFraction (0.18) while preserving progress
        motion.Release(velX: 10.0, velY: 20.0);
        Assert.Equal(TicketTearPhase.Attached, motion.Phase);
        Assert.Equal(p1, motion.Progress, precision: 6);
        Assert.True(motion.AngleTarget < bentAngle * 0.25);

        // Re-grabbing and flicking past 700 px/s triggers automatic Rip -> Falling -> Gone
        motion.Grab();
        motion.Drag(pullX: 25.0, pullY: 15.0, velX: 850.0, velY: 200.0);
        motion.Release(velX: 850.0, velY: 200.0);
        Assert.Equal(TicketTearPhase.Ripping, motion.Phase);

        bool sawPopUp = false;
        bool sawGravityDrop = false;
        for (int i = 0; i < 120; i++)
        {
            motion.Step(1.0 / 60.0);
            if (motion.Phase == TicketTearPhase.Falling)
            {
                if (motion.FallOffsetY < -1.0) sawPopUp = true;
                if (motion.FallOffsetY > 15.0) sawGravityDrop = true;
            }
        }

        Assert.Equal(1, freedCount);
        Assert.Equal(1, finishedCount);
        Assert.True(sawPopUp, "Expected falling stub to pop upward initially.");
        Assert.True(sawGravityDrop, "Expected falling stub to accelerate downward under gravity.");
        Assert.Equal(TicketTearPhase.Gone, motion.Phase);
        Assert.Equal(0.0, motion.FallOpacity, precision: 6);
    }

    [Fact]
    public void TicketTear_PointerDragAndTransparentHoles_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f, scale: 1f);
        int tornCount = 0;
        // High-contrast coral backdrop behind ticket to verify EvenOdd holes show true background pixels
        Color backdrop = Color.FromRgba(0xE0, 0x5A, 0x47, 0xFF);
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-10",
            Style = "height: 420px; background: #E05A47; overflow: visible;",
            Children =
            [
                new Div
                {
                    Style = "width: 416px; overflow: visible;",
                    Children = [BuildHarborNightsTicket(onTorn: () => tornCount++)],
                },
            ],
        });

        var ticketEl = host.FindBySlot("arc-ticket-tear")!;
        var stubEl = host.FindBySlot("arc-ticket-tear-stub")!;
        var paperSurfaceBefore = host.FindBySlot("arc-ticket-tear-paper") as DrawingSurfaceElement;
        var flapSurfaceBefore = host.FindBySlot("arc-ticket-tear-flap") as DrawingSurfaceElement;
        Assert.NotNull(paperSurfaceBefore);
        Assert.NotNull(flapSurfaceBefore);

        var ticketRect = ticketEl.GetBoundingClientRect();
        var stubRect = stubEl.GetBoundingClientRect();
        Assert.True(ticketRect.Width >= 400f && ticketRect.Height >= 148f);

        // Verify a perforation hole center shows the coral backdrop (#E05A47), not opaque stub paper!
        using (var intactBmp = host.RenderBitmap(backdrop))
        {
            var g = new TicketTearGeometry(ticketRect.Width - stubRect.Width, stubRect.Width, ticketRect.Height, 0, 8, 4.5, 2, 10);
            int holeX = (int)Math.Round(stubRect.Left + g.Inset);
            int holeY = (int)Math.Round(ticketRect.Top + g.Holes[g.Holes.Count / 2]);
            var (r, gr, b) = ReadPixelRgb(intactBmp, holeX, holeY);
            Assert.True(r > 180 && gr < 130 && b < 110,
                $"Expected coral backdrop (#E05A47) to shine through perforation hole at ({holeX},{holeY}), got RGB({r},{gr},{b}).");
        }

        // Drag stub partway down and right with pointer capture
        var downPt = new Point(stubRect.Left + stubRect.Width * 0.5f, stubRect.Top + 28f);
        host.PointerDown(downPt);
        host.AdvanceClock(16);
        host.PointerMove(new Point(downPt.X + 46f, downPt.Y + 92f));
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);

        // ZERO DOM rebuilds: exact same DrawingSurfaceElement and stub references
        Assert.Same(paperSurfaceBefore, host.FindBySlot("arc-ticket-tear-paper"));
        Assert.Same(flapSurfaceBefore, host.FindBySlot("arc-ticket-tear-flap"));
        Assert.Same(stubEl, host.FindBySlot("arc-ticket-tear-stub"));
        Assert.Equal("held", ticketEl.GetAttribute("data-phase"));
        Assert.Equal(0, tornCount);

        // Drag past bottom of ticket so stub detaches cleanly
        host.PointerMove(new Point(downPt.X + 70f, downPt.Y + ticketRect.Height + 24f));
        host.PointerUp(new Point(downPt.X + 70f, downPt.Y + ticketRect.Height + 24f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);

        Assert.Equal(1, tornCount);
        Assert.Equal("gone", ticketEl.GetAttribute("data-phase"));
        Assert.Equal("true", ticketEl.GetAttribute("data-torn"));
        Assert.Same(paperSurfaceBefore, host.FindBySlot("arc-ticket-tear-paper"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TicketTear_KeyboardEnter_TransfersFocusAndResetsCleanly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 360f);
        int tornCount = 0;
        var controlledTorn = new State<bool>(false);
        host.Mount(() => new Div
        {
            Style = "width: 416px; padding: 20px; overflow: visible;",
            Children =
            [
                BuildHarborNightsTicket(
                    isTorn: controlledTorn.Value,
                    onTorn: () =>
                    {
                        tornCount++;
                        controlledTorn.Value = true;
                    }),
            ],
        });

        var ticketEl = host.FindBySlot("arc-ticket-tear")!;
        var stubEl = host.FindBySlot("arc-ticket-tear-stub")!;
        Assert.Equal("button", stubEl.GetAttribute("role"));
        Assert.Equal("Tear off stub to check in", stubEl.GetAttribute("aria-label"));

        // Focus stub and press Enter -> rips automatically and transfers focus to ticket root
        stubEl.Focus();
        Assert.Same(stubEl, host.Focused);
        host.KeyDown(stubEl, "Enter");
        for (int i = 0; i < 55; i++) host.AdvanceClock(16);

        Assert.Equal(1, tornCount);
        Assert.Same(ticketEl, host.Focused);
        Assert.Equal("gone", ticketEl.GetAttribute("data-phase"));

        // Reset via IsTorn = false -> fresh stub returns and fades in
        controlledTorn.Value = false;
        host.Frame();
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal("attached", ticketEl.GetAttribute("data-phase"));
        Assert.Equal("false", ticketEl.GetAttribute("data-torn"));
        Assert.Equal("0", stubEl.GetAttribute("tabindex"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TicketTear_StartsTorn_AndReducedMotionFadesInPlace()
    {
        // Starting with IsTorn = true shows body with no stub and raises NO OnTorn
        using (var host = new SpecialTestHost(width: 520f, height: 280f))
        {
            int tornCount = 0;
            host.Mount(new Div
            {
                Style = "width: 400px; padding: 20px;",
                Children = [BuildCouponTicket(isTorn: true, onTorn: () => tornCount++)],
            });
            var ticketEl = host.FindBySlot("arc-ticket-tear")!;
            Assert.Equal("gone", ticketEl.GetAttribute("data-phase"));
            Assert.Equal(0, tornCount);
            Assert.Empty(host.Diagnostics);
        }

        // Reduced motion: Enter finishes immediately and fades in place (~160 ms)
        using (var host = new SpecialTestHost(width: 520f, height: 280f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            int tornCount = 0;
            host.Mount(new Div
            {
                Style = "width: 400px; padding: 20px;",
                Children = [BuildCouponTicket(onTorn: () => tornCount++)],
            });

            var ticketEl = host.FindBySlot("arc-ticket-tear")!;
            var stubEl = host.FindBySlot("arc-ticket-tear-stub")!;
            host.KeyDown(stubEl, " ");

            // Immediate detachment into Falling (fade in place)
            Assert.Equal(1, tornCount);
            Assert.Equal("falling", ticketEl.GetAttribute("data-phase"));

            for (int i = 0; i < 16; i++) host.AdvanceClock(16);
            Assert.Equal("gone", ticketEl.GetAttribute("data-phase"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void TicketTear_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Harbor Nights (Preview) + Copper Kettle Coffee (Coupon over contrasting tinted stage)
        RenderVisualShot(
            Path.Combine(ShotDir, "TicketTear_default.png"),
            width: 540f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center justify-center bg-surface-muted p-8",
                Style = "height: 540px; gap: 36px; overflow: visible;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 416px; overflow: visible;",
                        Children = [BuildHarborNightsTicket()],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 400px; overflow: visible;",
                        Children = [BuildCouponTicket()],
                    },
                ],
            });

        // 2. Interactive state: Mid-tear Harbor Nights (curved 10-band flap with warped stub print + jagged body fibers + shadow)
        //    AND mid-fall Ferry to Saltmarsh (stub popped, rotated, and falling away!)
        RenderVisualShot(
            Path.Combine(ShotDir, "TicketTear_interactive.png"),
            width: 620f,
            height: 590f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center bg-surface-muted p-8",
                Style = "height: 590px; gap: 56px; overflow: visible;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 416px; overflow: visible;",
                        Children = [BuildHarborNightsTicket()],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 460px; overflow: visible;",
                        Children = [BuildFerryTicket()],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var stubs = FindAllBySlot(root.RootElement, "arc-ticket-tear-stub");
                Assert.Equal(2, stubs.Count);

                // Top ticket (Harbor Nights): actively pulled ~58% down and right so curved flap & fibers shine
                var topRect = stubs[0].GetBoundingClientRect();
                var p0 = new Point(topRect.Left + topRect.Width * 0.5f, topRect.Top + 26f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p0, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                var p1 = new Point(p0.X + 78f, p0.Y + topRect.Height * 0.56f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p1, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Bottom ticket (Ferry): press Enter to rip & capture mid-fall spinning stub
                stubs[1].Focus();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(400), "Enter"));
                runFrame();
                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Harbor Nights (intact dark body / light stub) + Copper Kettle Coffee (partially torn flap)
        RenderVisualShot(
            Path.Combine(ShotDir, "TicketTear_dark.png"),
            width: 560f,
            height: 540f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center justify-center bg-surface-muted p-8",
                Style = "height: 540px; gap: 36px; overflow: visible;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 416px; overflow: visible;",
                        Children = [BuildHarborNightsTicket()],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 400px; overflow: visible;",
                        Children = [BuildCouponTicket()],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var stubs = FindAllBySlot(root.RootElement, "arc-ticket-tear-stub");
                var couponRect = stubs[1].GetBoundingClientRect();
                var p0 = new Point(couponRect.Left + couponRect.Width * 0.5f, couponRect.Top + 20f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, p0, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                var p1 = new Point(p0.X + 60f, p0.Y + couponRect.Height * 0.48f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, p1, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();
                for (int i = 0; i < 16; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "TicketTear_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "TicketTear_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "TicketTear_dark.png")));
    }

    private static TicketTear BuildHarborNightsTicket(bool? isTorn = null, Action? onTorn = null)
    {
        var sparkles = new AwAUI.UI.Svg(ArcIcons.Sparkles) { Class = "size-5 text-secondary shrink-0 pointer-events-none" };
        sparkles.Attributes["aria-hidden"] = "true";

        return new TicketTear
        {
            Label = "Tear off stub to check in",
            IsTorn = isTorn,
            OnTorn = onTorn,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Style = "margin-bottom: 18px;",
                            Children =
                            [
                                sparkles,
                                new UIText("Nov 21, 2026") { Class = "text-secondary", Style = "font-size: 13px;" },
                            ],
                        },
                        new UIText("Harbor Nights")
                        {
                            Class = "font-medium",
                            Style = "font-size: 36px; line-height: 1.08; letter-spacing: -0.8px;",
                        },
                        new UIText("Old Customs Hall, Porto")
                        {
                            Class = "text-secondary text-sm",
                            Style = "margin-top: 2px;",
                        },
                        new Div
                        {
                            Style = "height: 1px; margin: 18px 0 16px 0; border-top: 1px dashed var(--arc-border-strong);",
                        },
                        new Div
                        {
                            Class = "flex items-start",
                            Style = "gap: 26px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Guest") { Class = "text-muted", Style = "font-size: 13px;" },
                                        new UIText("Noa Lindqvist") { Class = "text-sm font-medium" },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Doors") { Class = "text-muted", Style = "font-size: 13px;" },
                                        new UIText("19:00") { Class = "text-sm font-medium" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
            Stub = new Div
            {
                Class = "flex flex-col items-center text-center",
                Style = "gap: 10px;",
                Children =
                [
                    new UIText("One entry") { Style = "font-size: 13px; opacity: 0.72; text-align: center;" },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Children =
                        [
                            new UIText("Row C") { Class = "font-medium", Style = "font-size: 20px; line-height: 27px;" },
                            new UIText("Seat 8") { Class = "font-medium", Style = "font-size: 20px; line-height: 27px;" },
                        ],
                    },
                ],
            },
        };
    }

    private static TicketTear BuildFerryTicket(bool? isTorn = null, Action? onTorn = null)
    {
        return new TicketTear
        {
            Label = "Tear off stub to board",
            IsTorn = isTorn,
            OnTorn = onTorn,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 6px;",
                    Children =
                    [
                        new UIText("Ferry to Saltmarsh") { Class = "font-semibold", Style = "font-size: 18px; line-height: 1.3;" },
                        new UIText("Boards 09:40, quay 3") { Class = "text-sm text-secondary" },
                    ],
                },
            ],
            Stub = new UIText("Deck B") { Class = "text-sm font-semibold text-center" },
        };
    }

    private static TicketTear BuildCouponTicket(bool? isTorn = null, Action? onTorn = null)
    {
        return new TicketTear
        {
            Label = "Tear off coupon",
            StubWidth = 84.0,
            Background = Color.FromRgba(0xF6, 0xE7, 0xC1, 0xFF),
            Foreground = Color.FromRgba(0x3B, 0x2F, 0x16, 0xFF),
            StubBackground = Color.FromRgba(0x3B, 0x2F, 0x16, 0xFF),
            StubForeground = Color.FromRgba(0xF6, 0xE7, 0xC1, 0xFF),
            IsTorn = isTorn,
            OnTorn = onTorn,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 4px;",
                    Children =
                    [
                        new UIText("One free refill") { Class = "font-semibold", Style = "font-size: 20px; line-height: 1.25;" },
                        new UIText("Copper Kettle Coffee, valid until the end of the month") { Style = "font-size: 13px; line-height: 1.45;" },
                    ],
                },
            ],
            Stub = new UIText("K-204") { Class = "text-sm font-semibold text-center" },
        };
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
        root.SubtreeSnapshotProvider = (element, scaleOverride, clear, exclude) =>
        {
            var list = pipeline.TryRecordSubtreeDisplayList(element, exclude, out var bounds);
            if (list is null || list.IsEmpty || bounds.IsEmpty) return null;
            float s = scaleOverride is > 0f ? scaleOverride.Value : pipeline.Scale;
            var pxSize = PixelSize.FromSize(new Size(bounds.Width, bounds.Height), s);
            if (pxSize.IsEmpty) return null;
            using var subTarget = (BitmapRenderTarget)backend.CreateOffscreenTarget(pxSize, s);
            subTarget.Render(list, new RenderOptions(clear ?? Color.Transparent));
            var copy = new Bitmap(pxSize);
            subTarget.Bitmap.CopyTo(copy);
            return copy;
        };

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
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().SurfaceMuted));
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

    private static (int R, int G, int B) ReadPixelRgb(Bitmap bmp, int x, int y)
    {
        var row = bmp.GetRow(y);
        int off = x * 4;
        return bmp.Format == PixelFormat.Bgra8888
            ? (row[off + 2], row[off + 1], row[off])
            : (row[off], row[off + 1], row[off + 2]);
    }
}
