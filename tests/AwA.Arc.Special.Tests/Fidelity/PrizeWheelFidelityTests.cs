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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class PrizeWheelFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<PrizeWheelSegment> CreateLaunchSegments() =>
    [
        new("5-off", "5% off", "WHEEL-5OFF", 30.0, "On your next annual plan"),
        new("free-week", "Free week", "WHEEL-WEEK", 12.0, "Seven extra days on any plan"),
        new("25-off", "25% off", "WHEEL-25OFF", 18.0, "On your next annual plan"),
        new("team-plan", "Team plan", "WHEEL-TEAMYEAR", 1.0, "A full year of the team plan, free", IsFeatured: true),
        new("font-pack", "Font pack", "WHEEL-FONTS", 20.0, "Twelve display typefaces to keep"),
        new("extra-storage", "Extra storage", "WHEEL-50GB", 14.0, "Another 50 GB for six months"),
        new("3x-exports", "3x exports", "WHEEL-3XEXP", 3.0, "Triple export credits this quarter"),
        new("1-1-session", "1:1 session", "WHEEL-SESSION", 2.0, "Thirty minutes with a product designer"),
    ];

    private static IReadOnlyList<PrizeWheelSegment> CreateConferenceSegments() =>
    [
        new("early-entry", "Early entry", "CONF-EARLY", 40.0, "Skip the queue at the keynote"),
        new("tote-bag", "Tote bag", "CONF-TOTE", 25.0, "Pick one up at the merch stand"),
        new("free-coffee", "Free coffee", "CONF-COFFEE", 20.0, "Any drink at the lounge bar"),
        new("workshop-seat", "Workshop seat", "CONF-SEAT", 14.0, "A reserved seat in any workshop"),
        new("vip-pass", "VIP pass", "CONF-VIP", 1.0, "Speaker dinner and backstage tour", IsFeatured: true),
    ];

    private static IReadOnlyList<PrizeWheelSegment> CreateRaffleSegments() =>
    [
        new("Ada"), new("Bram"), new("Cleo"), new("Dev"),
        new("Elif"), new("Femi"), new("Gus"), new("Hana"),
    ];

    [Fact]
    public void PrizeWheel_Model_WeightedAndUniformGeometry_ThrowPlanAndPegCapsulePhysics()
    {
        var model = new PrizeWheelModel();
        model.Load([30, 0, 70], sizeByWeight: true);

        Assert.Equal(3, model.Count);
        Assert.Equal(0.3, model.Chance(0), precision: 6);
        Assert.Equal(0.0, model.Chance(1), precision: 6);
        Assert.Equal(0.7, model.Chance(2), precision: 6);
        Assert.Equal(108.0, model.Sweep(0), precision: 4);
        Assert.Equal(0.0, model.Sweep(1), precision: 4);
        Assert.Equal(252.0, model.Sweep(2), precision: 4);

        // Zero-weight slice is never picked
        for (int i = 0; i < 100; i++)
        {
            int picked = model.Pick(i / 100.0);
            Assert.NotEqual(1, picked);
        }

        // Uniform 8-slice layout (45° each)
        model.Load([30, 12, 18, 1, 20, 14, 3, 2], sizeByWeight: false);
        for (int i = 0; i < 8; i++)
        {
            Assert.Equal(i * 45.0, model.Start(i), precision: 6);
            Assert.Equal(45.0, model.Sweep(i), precision: 6);
        }

        // Throw kinematics: natural distance >= 900°, lands squarely on target segment 3
        model.Throw(index: 3, spot: 0.5, velocity: 1100.0, ramp: true);
        Assert.True(model.IsSpinning);
        Assert.True(model.SpinDistance >= 900.0, $"Expected travel >= 900°, got {model.SpinDistance}");

        double maxNegativeFlap = 0.0;
        int totalTicks = 0;
        for (int i = 0; i < 500; i++)
        {
            totalTicks += model.Step(1.0 / 60.0);
            maxNegativeFlap = Math.Min(maxNegativeFlap, model.Flap);
            Assert.InRange(model.Flap, -PrizeWheelModel.MaxFlap - 0.01, PrizeWheelModel.MaxFlap + 0.01);
        }

        Assert.False(model.IsSpinning);
        Assert.Equal(3, model.AtPointer());
        Assert.True(totalTicks >= 16, $"Expected >= 16 peg crossings over >= 2.5 turns, got {totalTicks}");
        Assert.True(maxNegativeFlap < -10.0, $"Expected pointer to deflect markedly against clockwise pegs, got min flap {maxNegativeFlap:F2}°");
        Assert.True(Math.Abs(model.Flap) < 0.2, $"Expected pointer spring to settle back to rest, got {model.Flap:F2}°");

        // Programmatic Plan respects turns & lands cleanly on index 6
        double beforePlan = model.Rotation;
        model.Plan(index: 6, spot: 0.5, turns: 5, seconds: 2.0);
        Assert.True(model.SpinDistance >= 5 * 360.0);
        for (int i = 0; i < 180; i++)
        {
            model.Step(1.0 / 60.0);
        }
        Assert.False(model.IsSpinning);
        Assert.Equal(6, model.AtPointer());
        Assert.True(model.Rotation - beforePlan >= 5 * 360.0);

        // Capsule SDF resting bend check when peg passes 12 o'clock (0°)
        double resting = PrizeWheelModel.RestingBend(0.0);
        Assert.True(resting < -10.0, $"Expected peg at 0° to push pointer tip right (negative angle), got {resting:F2}°");
        Assert.Equal(0.0, PrizeWheelModel.RestingBend(20.0), precision: 6);
    }

    [Fact]
    public void PrizeWheel_HubHoldChargeWindBack_AndReleaseThrow_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        PrizeWheel? wheel = null;
        int completedIndex = -1;
        PrizeWheelSegment? completedSeg = null;
        int ticks = 0;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new PrizeWheel
                {
                    Segments = CreateLaunchSegments(),
                    SizesByWeight = false,
                    IsDriftPaused = true,
                    WinnerPicker = _ => 3, // Featured "Team plan"
                    RandomSource = () => 0.5,
                    OnReady = w => wheel = w,
                    OnTicked = () => ticks++,
                    OnSpinCompleted = (idx, seg) =>
                    {
                        completedIndex = idx;
                        completedSeg = seg;
                    },
                },
            ],
        });

        Assert.NotNull(wheel);
        var rootBefore = host.FindBySlot("arc-prize-wheel")!;
        var surfaceBefore = host.FindBySlot("arc-prize-wheel-face") as DrawingSurfaceElement;
        var hubBefore = host.FindBySlot("arc-prize-wheel-spin")!;
        Assert.NotNull(surfaceBefore);

        double startRot = wheel!.Rotation;
        var hubCenter = hubBefore.GetBoundingClientRect().Center;

        // Hold pointer down on hub for ~550ms -> charges ring and winds wheel back counter-clockwise
        host.PointerDown(hubCenter);
        for (int i = 0; i < 34; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(wheel.IsCharging);
        Assert.True(wheel.Charge > 0.35 && wheel.Charge < 0.75, $"Expected mid-charge, got {wheel.Charge:F3}");
        Assert.True(wheel.Rotation < startRot - 2.0, $"Expected counter-clockwise wind-back, start={startRot:F2}, cur={wheel.Rotation:F2}");
        Assert.Equal("true", rootBefore.GetAttribute("data-charging"));
        Assert.Same(surfaceBefore, host.FindBySlot("arc-prize-wheel-face"));

        // Release hub -> throws wheel with momentum and settles on index 3 ("Team plan")
        host.PointerUp(hubCenter);
        Assert.True(wheel.IsSpinning);
        Assert.Equal("true", rootBefore.GetAttribute("data-spinning"));

        for (int i = 0; i < 420; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(wheel.IsSpinning);
        Assert.Equal(3, completedIndex);
        Assert.Equal("Team plan", completedSeg?.Label);
        Assert.Equal(3, wheel.ResultIndex);
        Assert.True(ticks >= 16, $"Expected >= 16 peg ticks, got {ticks}");
        Assert.Equal("true", rootBefore.GetAttribute("data-won"));

        // DrawingSurface element identity is preserved across the entire charge -> spin -> win -> card-flight lifecycle
        Assert.Same(surfaceBefore, host.FindBySlot("arc-prize-wheel-face"));
        var cardEl = host.FindBySlot("arc-prize-wheel-card");
        Assert.NotNull(cardEl);
        Assert.Equal("true", cardEl!.GetAttribute("data-visible"));

        // Odds row 3 is marked won
        var oddsRows = host.FindAllBySlot("arc-prize-wheel-odds-row");
        Assert.Equal(8, oddsRows.Count);
        Assert.Equal("true", oddsRows[3].GetAttribute("data-won"));
        Assert.Equal("true", oddsRows[3].GetAttribute("data-featured"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PrizeWheel_PointerDragFlick_WeakFlickCoastsWithHint_StrongFlickSpins()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        PrizeWheel? wheel = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new PrizeWheel
                {
                    Segments = CreateLaunchSegments(),
                    SizesByWeight = false,
                    IsDriftPaused = true,
                    WinnerPicker = _ => 0,
                    RandomSource = () => 0.5,
                    OnReady = w => wheel = w,
                },
            ],
        });

        Assert.NotNull(wheel);
        var stageRect = host.FindBySlot("arc-prize-wheel-stage")!.GetBoundingClientRect();
        var center = stageRect.Center;
        float r = MathF.Min(stageRect.Width, stageRect.Height) * 0.32f;

        // 1. Weak drag (~4° over 96ms = ~42 deg/s < 260 deg/s WeakThrow)
        host.PointerDown(new Point(center.X, center.Y - r));
        host.AdvanceClock(48);
        host.PointerMove(new Point(center.X + r * 0.04f, center.Y - r));
        host.AdvanceClock(48);
        host.PointerUp(new Point(center.X + r * 0.07f, center.Y - r));

        Assert.False(wheel!.IsSpinning);
        Assert.Equal(wheel.WeakHintText, wheel.DisplayHint);

        // 2. Strong clockwise flick (~45° over 32ms = ~1400 deg/s >> 260 deg/s)
        host.PointerDown(new Point(center.X, center.Y - r));
        host.AdvanceClock(16);
        host.PointerMove(new Point(center.X + r * 0.42f, center.Y - r * 0.90f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(center.X + r * 0.78f, center.Y - r * 0.62f));
        host.PointerUp(new Point(center.X + r * 0.78f, center.Y - r * 0.62f));

        Assert.True(wheel.IsSpinning);
        Assert.Equal(wheel.HintText, wheel.DisplayHint);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PrizeWheel_SingleSpinServerDrawn_LocksAsClaimedAndClearResultUnlocks()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        PrizeWheel? wheel = null;
        int copiedCount = 0;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new PrizeWheel
                {
                    Segments = CreateConferenceSegments(),
                    SizesByWeight = false,
                    IsSingleSpin = true,
                    IsDriftPaused = true,
                    Duration = TimeSpan.FromSeconds(1.2),
                    Turns = 3,
                    WinnerPicker = _ => 4, // VIP pass
                    RandomSource = () => 0.5,
                    OnReady = w => wheel = w,
                    OnCodeCopied = _ => copiedCount++,
                },
            ],
        });

        Assert.NotNull(wheel);
        var hub = host.FindBySlot("arc-prize-wheel-spin")!;
        host.Click(hub);

        for (int i = 0; i < 360; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(4, wheel!.ResultIndex);
        Assert.True(wheel.IsClaimed);
        Assert.Equal("true", host.FindBySlot("arc-prize-wheel")!.GetAttribute("data-claimed"));
        Assert.Null(host.FindBySlot("arc-prize-wheel-spin-again"));

        // Further Spin() calls are blocked while claimed
        Assert.Equal(-1, wheel.Spin());

        // Copy code button triggers OnCodeCopied
        var copyBtn = host.FindBySlot("arc-prize-wheel-copy");
        Assert.NotNull(copyBtn);
        host.Click(copyBtn!);
        Assert.Equal(1, copiedCount);

        // ClearResult unlocks single-spin wheel
        wheel.ClearResult();
        host.Frame();
        Assert.False(wheel.IsClaimed);
        Assert.Equal(-1, wheel.ResultIndex);
        Assert.NotEqual(-1, wheel.Spin());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PrizeWheel_ReducedMotion_LandsImmediatelyAndShowsCardInPlace()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        PrizeWheel? wheel = null;
        int completedIndex = -1;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new PrizeWheel
                {
                    Segments = CreateLaunchSegments(),
                    SizesByWeight = false,
                    RandomSource = () => 0.5,
                    OnReady = w => wheel = w,
                    OnSpinCompleted = (idx, _) => completedIndex = idx,
                },
            ],
        });

        Assert.NotNull(wheel);
        wheel!.SpinTo(2);
        host.Frame();

        Assert.False(wheel.IsSpinning);
        Assert.Equal(2, completedIndex);
        Assert.Equal(2, wheel.ResultIndex);
        Assert.Equal(0.0, wheel.Flap, precision: 6);
        var card = host.FindBySlot("arc-prize-wheel-card");
        Assert.NotNull(card);
        Assert.Equal("true", card!.GetAttribute("data-visible"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PrizeWheel_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official ArcGallery Preview (8 equal slices, featured Team plan, metallic rim & pegs, idle panel + odds list)
        RenderVisualShot(
            Path.Combine(ShotDir, "PrizeWheel_default.png"),
            width: 920f,
            height: 580f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background p-8",
                Style = "overflow: visible;",
                Children =
                [
                    new PrizeWheel
                    {
                        Label = "Launch reward wheel",
                        SizesByWeight = false,
                        IsDriftPaused = true,
                        Segments = CreateLaunchSegments(),
                        Style = "max-width: 860px;",
                    },
                ],
            });

        // 2. Interactive state:
        //    Top: Won reward state (accent-highlighted "Team plan" slice + settled reward card with dashed code box, Copy code, Spin again, lit odds row)
        //    Bottom left: Active hub press charging (~72% clockwise accent charge arc ring + counter-clockwise wind-back)
        //    Bottom right: Mid-spin Raffle wheel with rim peg actively deflecting the top capsule pointer!
        PrizeWheel? wonWheel = null;
        PrizeWheel? raffleWheel = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "PrizeWheel_interactive.png"),
            width: 920f,
            height: 980f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center bg-background p-7",
                Style = "gap: 44px; overflow: visible;",
                Children =
                [
                    new PrizeWheel
                    {
                        Label = "Launch reward wheel",
                        SizesByWeight = false,
                        IsDriftPaused = true,
                        Duration = TimeSpan.FromSeconds(0.6),
                        Turns = 2,
                        RandomSource = () => 0.5,
                        Segments = CreateLaunchSegments(),
                        OnReady = w => wonWheel = w,
                        Style = "max-width: 860px;",
                    },
                    new Div
                    {
                        Class = "flex w-full items-center justify-center",
                        Style = "gap: 64px; overflow: visible;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2",
                                Style = "overflow: visible;",
                                Children =
                                [
                                    new PrizeWheel
                                    {
                                        Label = "Charging hub demo",
                                        WheelSize = 310.0,
                                        IsPanelVisible = false,
                                        IsDriftPaused = true,
                                        SizesByWeight = false,
                                        Segments = CreateLaunchSegments(),
                                    },
                                    new UIText("Holding hub — 72% charge ring & wind-back") { Class = "text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2",
                                Style = "overflow: visible;",
                                Children =
                                [
                                    new PrizeWheel
                                    {
                                        Label = "Raffle wheel",
                                        WheelSize = 310.0,
                                        IsPanelVisible = false,
                                        IsInteractive = false,
                                        IsDriftPaused = true,
                                        SizesByWeight = false,
                                        SpinText = "Raffle",
                                        Duration = TimeSpan.FromSeconds(5.0),
                                        Turns = 6,
                                        RandomSource = () => 0.5,
                                        Segments = CreateRaffleSegments(),
                                        OnReady = w => raffleWheel = w,
                                    },
                                    new UIText("Mid-spin — rim peg deflecting spring pointer") { Class = "text-xs text-muted" },
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Top wheel: spin to featured index 3 ("Team plan") and settle highlight + reward card flight
                Assert.NotNull(wonWheel);
                wonWheel!.SpinTo(3);
                for (int i = 0; i < 160; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Bottom-left wheel: press & hold center hub for ~790ms (~72% charge arc ring + wind-back)
                var hubs = FindAllBySlot(root.RootElement, "arc-prize-wheel-spin");
                Assert.Equal(3, hubs.Count);
                var chargeHub = hubs[1].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, chargeHub, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, clock.Now));
                runFrame();
                for (int i = 0; i < 49; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Bottom-right wheel: launch spin and stop right when a peg kicks the pointer!
                Assert.NotNull(raffleWheel);
                raffleWheel!.SpinTo(5);
                for (int i = 0; i < 60; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                    if (raffleWheel.Flap < -18.0)
                    {
                        break;
                    }
                }
            });

        // 3. Dark theme state: Official Preview in Dark mode with won "Team plan" reward card + dark metallic rim/pegs/hub
        PrizeWheel? darkWheel = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "PrizeWheel_dark.png"),
            width: 920f,
            height: 580f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background p-8",
                Style = "overflow: visible;",
                Children =
                [
                    new PrizeWheel
                    {
                        Label = "Launch reward wheel",
                        SizesByWeight = false,
                        IsDriftPaused = true,
                        Duration = TimeSpan.FromSeconds(0.6),
                        Turns = 2,
                        RandomSource = () => 0.5,
                        Segments = CreateLaunchSegments(),
                        OnReady = w => darkWheel = w,
                        Style = "max-width: 860px;",
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                Assert.NotNull(darkWheel);
                darkWheel!.SpinTo(3);
                for (int i = 0; i < 160; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "PrizeWheel_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PrizeWheel_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PrizeWheel_dark.png")));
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
                // Fall back to next candidate or TestTextEngine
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
