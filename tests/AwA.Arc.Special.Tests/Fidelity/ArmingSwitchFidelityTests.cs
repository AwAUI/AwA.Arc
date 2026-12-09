using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ArmingSwitchFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ArmingSwitchView_AndMotionSolvers_MatchOfficialGeometry()
    {
        // Plate width & responsive margins
        Assert.Equal(560.0, ArmingSwitchView.PlateWidthFor(700.0), 3);
        Assert.Equal(460.0 * 0.95, ArmingSwitchView.PlateWidthFor(460.0), 3);
        Assert.Equal(310.0 * 0.98, ArmingSwitchView.PlateWidthFor(310.0), 3);
        Assert.Equal(120.0, ArmingSwitchView.PlateWidthFor(80.0), 3);

        // 3D perspective camera: FaceMatrix4x4 must agree with Project() on any face point
        var view = new ArmingSwitchView();
        view.Update(442.0, new Point(24f, 53f), rotateX: 6.0, rotateY: -6.0);
        var origin = ArmingSwitchView.CoverPoint(42.0, 0.0, 0.0, 0.16);
        var uAxis = ArmingSwitchView.CoverAxis(42.0, 1.0, 0.0, 0.0);
        var vAxis = ArmingSwitchView.CoverAxis(42.0, 0.0, 1.0, 0.0);
        var mat = view.FaceMatrix4x4(origin, uAxis, vAxis, 1.0 / 442.0);

        double uPx = 0.13 * 442.0;
        double vPx = 0.28 * 442.0;
        var direct = view.Project(origin + (uAxis * 0.13) + (vAxis * 0.28));
        float px = (float)(uPx * mat.M11 + vPx * mat.M21 + mat.M41);
        float py = (float)(uPx * mat.M12 + vPx * mat.M22 + mat.M42);
        float pw = (float)(uPx * mat.M14 + vPx * mat.M24 + mat.M44);
        Assert.InRange(Math.Abs((px / pw) - direct.X), 0.0, 0.05);
        Assert.InRange(Math.Abs((py / pw) - direct.Y), 0.0, 0.05);

        // Cover hinge angle solver & rubber-banding past 96°
        Assert.Equal(0.0, ArmingSwitchMotion.CoverAngleAt(new Point(0.32f, 0.514f)), 2);
        Assert.InRange(ArmingSwitchMotion.CoverAngleAt(new Point(0.32f, 0.114f)), 89.5, 90.5);
        double pastStop = ArmingSwitchMotion.CoverAngleAt(new Point(0.32f, -0.25f));
        Assert.True(pastStop > ArmingSwitchMotion.CoverOpenAngle && pastStop < 120.0, $"Expected rubber-banded angle > 96, got {pastStop}");

        // Bat angle solver
        Assert.Equal(0.0, ArmingSwitchMotion.BatAngleAt(new Point(0.32f, 0.34f)), 2);
        Assert.True(ArmingSwitchMotion.BatAngleAt(new Point(0.32f, 0.20f)) < -30.0);
        Assert.True(ArmingSwitchMotion.BatAngleAt(new Point(0.32f, 0.48f)) > 30.0);

        // Filament flicker curve matches measured keyframes
        Assert.Equal(0.0, ArmingSwitchMotion.Flicker(0.0), 4);
        Assert.Equal(0.445, ArmingSwitchMotion.Flicker(0.067), 3);
        Assert.Equal(0.796, ArmingSwitchMotion.Flicker(0.167), 3);
        Assert.Equal(0.605, ArmingSwitchMotion.Flicker(0.217), 3);
        Assert.Equal(0.92, ArmingSwitchMotion.Flicker(0.433), 4);
    }

    [Fact]
    public void ArmingSwitch_FullRitual_ClickHoldAutoSafe_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 900f, height: 480f);
        ArmingSwitch? sw = null;
        var transitions = new List<ArmingSwitchStatus>();
        int confirmedCount = 0;
        var pending = new TaskCompletionSource<bool>();

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new ArmingSwitch
                {
                    Title = "Ship to production",
                    Description = "billing v5.2.0 to ap-south-1 and sa-east-1",
                    HoldDuration = TimeSpan.FromMilliseconds(600),
                    OnReady = s => sw = s,
                    OnStatusChanged = transitions.Add,
                    OnConfirmed = () => confirmedCount++,
                    ConfirmAction = () => pending.Task,
                },
            ],
        });

        Assert.NotNull(sw);
        var rootEl = host.FindBySlot("arc-arming-switch")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(3, surfacesBefore.Count); // stage, chip, hint
        Assert.Equal("safe", rootEl.GetAttribute("data-status"));
        Assert.Equal("wide", rootEl.GetAttribute("data-layout"));

        // 1. Click cover hit to lift cover
        var coverHit = host.FindBySlot("arc-arming-switch-cover")!;
        host.Click(coverHit);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);

        Assert.Equal(ArmingSwitchStatus.Open, sw!.Status);
        Assert.True(sw.IsCoverOpen);
        Assert.False(sw.IsArmed);
        Assert.True(sw.CoverAngle > 85.0, $"Expected cover to spring open near 96°, got {sw.CoverAngle}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Click switch hit to arm
        var switchHit = host.FindBySlot("arc-arming-switch-toggle")!;
        host.Click(switchHit);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal(ArmingSwitchStatus.Armed, sw.Status);
        Assert.True(sw.IsArmed);
        Assert.True(sw.BatAngle < -28.0, $"Expected bat snapped up near -32°, got {sw.BatAngle}");
        Assert.True(sw.LampLevel > 0.5, $"Expected lamp lit after arming, got {sw.LampLevel}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Partial hold on lamp then release drains ring
        var lampHit = host.FindBySlot("arc-arming-switch-lamp")!;
        var lampCenter = lampHit.GetBoundingClientRect().Center;
        host.PointerDown(lampCenter);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16); // ~256 ms of 600 ms
        Assert.True(sw.IsHolding);
        Assert.True(sw.HoldProgress > 0.25, $"Expected hold progress > 0.25, got {sw.HoldProgress}");
        host.PointerUp(lampCenter);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.False(sw.IsHolding);
        Assert.True(sw.HoldProgress < 0.05, $"Expected hold ring to drain, got {sw.HoldProgress}");
        Assert.Equal(ArmingSwitchStatus.Armed, sw.Status);

        // 4. Full hold completes -> Running -> Done -> Auto-Safe
        host.PointerDown(lampCenter);
        for (int i = 0; i < 48; i++) host.AdvanceClock(16); // > 600 ms
        host.PointerUp(lampCenter);

        Assert.Equal(1, confirmedCount);
        Assert.Equal(ArmingSwitchStatus.Running, sw.Status);
        Assert.True(sw.IsRunning);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // Complete async rollout
        pending.SetResult(true);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal(ArmingSwitchStatus.Done, sw.Status);
        Assert.False(sw.IsRunning);

        // Auto-safe drops cover after 1.15 s and throws bat back to safe while keeping Done green lamp
        for (int i = 0; i < 95; i++) host.AdvanceClock(16);
        Assert.False(sw.IsCoverOpen);
        Assert.False(sw.IsArmed);
        Assert.Equal(ArmingSwitchStatus.Done, sw.Status);
        Assert.True(sw.CoverAngle < 5.0, $"Expected cover dropped shut, got {sw.CoverAngle}");
        Assert.True(sw.BatAngle > 28.0, $"Expected falling cover to throw bat to safe (+32°), got {sw.BatAngle}");

        // Lifting cover again clears Done -> Open
        sw.OpenCover();
        Assert.Equal(ArmingSwitchStatus.Open, sw.Status);

        Assert.Equal(
            [ArmingSwitchStatus.Open, ArmingSwitchStatus.Armed, ArmingSwitchStatus.Running, ArmingSwitchStatus.Done, ArmingSwitchStatus.Open],
            transitions);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ArmingSwitch_FailureRetry_Keyboard_Locked_AndMotionLevels()
    {
        using var host = new SpecialTestHost(width: 900f, height: 480f);
        ArmingSwitch? sw = null;
        int attempts = 0;
        Exception? capturedError = null;

        host.Mount(new ArmingSwitch
        {
            HoldDuration = TimeSpan.FromMilliseconds(350),
            OnReady = s => sw = s,
            StatusChanged = e => capturedError = e.Error,
            ConfirmAction = () =>
            {
                attempts++;
                if (attempts == 1)
                {
                    return Task.FromException<bool>(new InvalidOperationException("Rollout halted"));
                }
                return Task.FromResult(true);
            },
        });

        Assert.NotNull(sw);
        var coverHit = host.FindBySlot("arc-arming-switch-cover")!;
        var switchHit = host.FindBySlot("arc-arming-switch-toggle")!;
        var lampHit = host.FindBySlot("arc-arming-switch-lamp")!;

        // Keyboard trying to arm under closed cover knocks lid & refuses
        host.KeyDown(switchHit, PhysicalKey.Enter, "Enter");
        Assert.False(sw!.IsArmed);
        Assert.Equal(ArmingSwitch.CoverFirstText, sw.CurrentHint);

        // ArrowUp on cover opens, ArrowUp on switch arms
        host.KeyDown(coverHit, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.True(sw.IsCoverOpen);
        host.KeyDown(switchHit, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.True(sw.IsArmed);

        // Hold Space on lamp -> fails on 1st attempt, stays armed for retry
        DispatchKeyDown(host, lampHit, PhysicalKey.Space, " ");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        DispatchKeyUp(host, PhysicalKey.Space, " ");
        Assert.Equal(ArmingSwitchStatus.Failed, sw.Status);
        Assert.True(sw.IsArmed);
        Assert.NotNull(capturedError);
        Assert.Equal("Rollout halted", capturedError!.Message);

        // Retry with Enter -> succeeds
        DispatchKeyDown(host, lampHit, PhysicalKey.Enter, "Enter");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        DispatchKeyUp(host, PhysicalKey.Enter, "Enter");
        Assert.Equal(ArmingSwitchStatus.Done, sw.Status);

        // Escape makes safe (close then lift cover to start a new round and clear Done)
        sw.CloseCover();
        sw.OpenCover();
        sw.Arm();
        Assert.True(sw.IsArmed);
        Assert.Equal(ArmingSwitchStatus.Armed, sw.Status);
        host.KeyDown(lampHit, PhysicalKey.Escape, "Escape");
        Assert.False(sw.IsCoverOpen);
        Assert.False(sw.IsArmed);
        Assert.Equal(ArmingSwitchStatus.Safe, sw.Status);

        // Locked refuses & rattles
        sw.IsLocked = true;
        host.KeyDown(coverHit, PhysicalKey.Enter, "Enter");
        Assert.False(sw.IsCoverOpen);
        Assert.Equal(ArmingSwitch.LockedText, sw.CurrentHint);

        // Reduced & Off motion snap cover and bat immediately
        sw.IsLocked = false;
        sw.MotionLevel = ArcMotionLevel.Reduced;
        sw.OpenCover();
        Assert.Equal(ArmingSwitchMotion.CoverOpenAngle, sw.CoverAngle, 2);
        sw.Arm();
        Assert.Equal(-ArmingSwitchMotion.BatThrow, sw.BatAngle, 2);

        sw.MotionLevel = ArcMotionLevel.Off;
        sw.MakeSafe();
        Assert.Equal(0.0, sw.CoverAngle, 2);
        Assert.Equal(ArmingSwitchMotion.BatThrow, sw.BatAngle, 2);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ArmingSwitch_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: official Preview card at rest
        RenderVisualShot(
            Path.Combine(ShotDir, "ArmingSwitch_default.png"),
            width: 900f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new ArmingSwitch
                    {
                        Title = "Ship to production",
                        Description = "billing v5.2.0 to ap-south-1 and sa-east-1",
                        HoldLabel = "Hold to ship",
                        RunningStatusText = "Shipping",
                        DoneStatusText = "Shipped",
                        ArmedHint = "Press and hold the lamp to ship.",
                        RunningHint = "Pretending to roll out to both regions.",
                        DoneHint = "Sample release finished. Lift the cover to ship again.",
                        FailedHint = "The rollout stopped halfway. Hold the lamp to retry.",
                    },
                ],
            });

        // 2. Interactive Light state: Armed + Mid-Hold (65% ring + amber bloom) + Red Purge Done (green lamp + burst + glint)
        ArmingSwitch? topInteractive = null;
        ArmingSwitch? bottomInteractive = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ArmingSwitch_interactive.png"),
            width: 900f,
            height: 820f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new ArmingSwitch
                    {
                        Title = "Ship to production",
                        Description = "billing v5.2.0 to ap-south-1 and sa-east-1",
                        HoldLabel = "Hold to ship",
                        HoldDuration = TimeSpan.FromMilliseconds(1200),
                        ArmedHint = "Press and hold the lamp to ship.",
                        OnReady = s => topInteractive = s,
                    },
                    new ArmingSwitch
                    {
                        Title = "Purge the archive",
                        Description = "cold-storage, 1.2 TB in 18 buckets",
                        HoldLabel = "Hold to purge",
                        DoneStatusText = "Purged",
                        DoneHint = "Archive purged. This cannot be undone.",
                        HoldDuration = TimeSpan.FromMilliseconds(600),
                        IsAutoSafeEnabled = false,
                        CoverColor = Color.FromRgb(0xDF, 0x3E, 0x36),
                        AccentColor = Color.FromRgb(0xE5, 0x48, 0x4D),
                        OnReady = s => bottomInteractive = s,
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                Assert.NotNull(topInteractive);
                Assert.NotNull(bottomInteractive);

                // Top: open cover -> arm -> hold lamp to ~65%
                topInteractive!.OpenCover();
                topInteractive.Arm();
                topInteractive.AdvanceFrames(600);
                runFrames();

                var lamps = FindAllBySlot(root.RootElement, "arc-arming-switch-lamp");
                var topLampPt = lamps[0].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, topLampPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, topLampPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(20)));
                runFrames();
                for (int i = 0; i < 48; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Bottom: open cover -> arm -> complete hold -> freeze mid-glint + green burst!
                bottomInteractive!.OpenCover();
                bottomInteractive.Arm();
                bottomInteractive.AdvanceFrames(500);
                bottomInteractive.CompleteHold();
                bottomInteractive.AdvanceFrames(280);
                runFrames();
            });

        // 3. Dark theme state: Dark Safe (top) + Dark Armed Mid-Hold 72% (bottom)
        ArmingSwitch? darkArmed = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ArmingSwitch_dark.png"),
            width: 900f,
            height: 820f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new ArmingSwitch
                    {
                        Title = "Ship to production",
                        Description = "billing v5.2.0 to ap-south-1 and sa-east-1",
                        HoldLabel = "Hold to ship",
                    },
                    new ArmingSwitch
                    {
                        Title = "Deploy cluster failover",
                        Description = "eu-central-1 -> eu-west-1 primary",
                        HoldLabel = "Hold to failover",
                        HoldDuration = TimeSpan.FromMilliseconds(1200),
                        ArmedHint = "Press and hold the lamp to promote the standby.",
                        OnReady = s => darkArmed = s,
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                Assert.NotNull(darkArmed);
                darkArmed!.OpenCover();
                darkArmed.Arm();
                darkArmed.AdvanceFrames(600);
                runFrames();

                var lamps = FindAllBySlot(root.RootElement, "arc-arming-switch-lamp");
                var pt = lamps[1].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(20)));
                runFrames();
                for (int i = 0; i < 54; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ArmingSwitch_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ArmingSwitch_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ArmingSwitch_dark.png")));
    }

    [Fact]
    public void ArmingSwitch_PointerDragCoverAndBat_ClosingCoverSafesArmedSwitch()
    {
        using var host = new SpecialTestHost(width: 900f, height: 480f);
        ArmingSwitch? sw = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children = [new ArmingSwitch { OnReady = s => sw = s }],
        });

        Assert.NotNull(sw);
        var coverHit = host.FindBySlot("arc-arming-switch-cover")!;
        var coverRect = coverHit.GetBoundingClientRect();
        var startCover = new Point(coverRect.Center.X, coverRect.Bottom - 20f);

        // Drag cover smoothly up past halfway (48°)
        host.PointerDown(startCover);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startCover.X, coverRect.Top + 40f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(startCover.X, coverRect.Top - 10f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(startCover.X, coverRect.Top - 10f));
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);

        Assert.True(sw!.IsCoverOpen, $"Expected cover open after upward drag, angle={sw.CoverAngle}");
        Assert.Equal(ArmingSwitchStatus.Open, sw.Status);

        // Drag bat toggle up past centre -> over-centre spring slams it armed
        var switchHit = host.FindBySlot("arc-arming-switch-toggle")!;
        var swRect = switchHit.GetBoundingClientRect();
        var startBat = new Point(swRect.Center.X, swRect.Bottom - 10f);
        var hitAtStart = host.Pipeline.HitTest(startBat);
        Assert.Same(switchHit, hitAtStart);
        host.PointerDown(startBat);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startBat.X, swRect.Center.Y));
        host.AdvanceClock(16);
        host.PointerMove(new Point(startBat.X, swRect.Top + 4f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(startBat.X, swRect.Top + 4f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.True(sw.IsArmed, $"Expected bat armed after upward drag past centre, batAngle={sw.BatAngle}");
        Assert.Equal(ArmingSwitchStatus.Armed, sw.Status);

        // Closing the cover while armed catches the bat at 22° and pushes it back to safe
        sw.CloseCover();
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.False(sw.IsCoverOpen);
        Assert.False(sw.IsArmed);
        Assert.Equal(ArmingSwitchStatus.Safe, sw.Status);
        Assert.True(sw.BatAngle > 28.0);
        Assert.Empty(host.Diagnostics);
    }

    private static void DispatchKeyDown(SpecialTestHost host, Element target, PhysicalKey key, string logical)
    {
        if (!ReferenceEquals(host.Focused, target))
        {
            target.Focus();
            host.Frame();
        }
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

    private static void DispatchKeyUp(SpecialTestHost host, PhysicalKey key, string logical)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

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
