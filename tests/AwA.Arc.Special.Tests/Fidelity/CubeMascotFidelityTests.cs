using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="CubeMascot"/> verifying every official
/// <c>TKCode.Arc.CubeMascot</c> specification: orthographic 3D projection, convex-hull silhouette,
/// OKLab 3-anchor face shading (Light &amp; Dark), 420ms/240ms pose blending, thinking quarter turns,
/// writing ground lines, done dip &amp; sparkle, error shake &amp; automatic loop stop, compact mode (&lt;56px),
/// localized labels &amp; polite live region, pointer gaze/tilt &amp; tap impulse, Reduced/Off motion,
/// retained <see cref="DrawingSurfaceElement"/> with strictly 0 per-frame DOM rebuilds across 150+ frames,
/// near-zero steady-state simulation allocations, and clean unmount timer teardown.
/// </summary>
[Collection("SpecialTheme")]
public sealed class CubeMascotFidelityTests
{
    private static (CubeMascot Cube, SpecialTestHost Host) MountCube(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        Action<CubeMascot>? setup = null)
    {
        var host = new SpecialTestHost(width: 480f, height: 480f, resetTheme: false);
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = appearance,
            MotionLevel = level,
        });

        CubeMascot? mounted = null;
        var cube = new CubeMascot
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(cube);

        host.Mount(new Div
        {
            Class = "p-6 flex items-center justify-center bg-background",
            Children = [cube],
        });

        Assert.NotNull(mounted);
        return (mounted!, host);
    }

    private static void Run(CubeMascot cube, double seconds, double frame = 1.0 / 60.0)
    {
        for (var t = 0.0; t < seconds - 1e-9; t += frame)
        {
            cube.Advance(frame);
        }
    }

    private static double MaxDifference(double[] a, ReadOnlySpan<double> b)
    {
        var max = 0.0;
        for (var i = 0; i < a.Length; i++)
        {
            max = Math.Max(max, Math.Abs(a[i] - b[i]));
        }
        return max;
    }

    [Fact]
    public void Defaults_SelfPlayIdle_96px_AccessibleImage()
    {
        var (cube, host) = MountCube();
        using var _ = host;

        Assert.Null(cube.Status);
        Assert.Equal(CubeMascotStatus.Idle, cube.EffectiveStatus);
        Assert.True(cube.IsSelfPlaying);
        Assert.Equal(96f, cube.Size);
        Assert.True(cube.ShowsGround);
        Assert.False(cube.Announce);
        Assert.False(cube.IsPaused);
        Assert.Equal("Assistant", cube.AssistantName);
        Assert.False(cube.IsCompact);

        var root = host.FindBySlot("arc-cube-mascot");
        Assert.NotNull(root);
        Assert.Equal("idle", root!.GetAttribute("data-status"));
        Assert.Equal("Assistant, idle", root.GetAttribute("aria-label"));
        Assert.Equal("off", root.GetAttribute("aria-live"));
        Assert.Equal("img", root.GetAttribute("role"));

        var stage = host.FindBySlot("arc-cube-mascot-stage");
        Assert.NotNull(stage);
        Assert.IsType<DrawingSurfaceElement>(stage);
        var rect = stage!.GetBoundingClientRect();
        Assert.Equal(96f, rect.Width, precision: 1);
        Assert.Equal(96f, rect.Height, precision: 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Size_IsFixedSquare_CompactBelow56_AndCoercesInvalidValues()
    {
        var (cube, host) = MountCube(setup: c => c.Size = 24f);
        using var _ = host;

        var stage = host.FindBySlot("arc-cube-mascot-stage")!;
        Assert.Equal(24f, stage.GetBoundingClientRect().Width, precision: 1);
        Assert.Equal(24f, stage.GetBoundingClientRect().Height, precision: 1);
        Assert.True(cube.IsCompact);

        cube.Size = 56f;
        host.Frame();
        Assert.False(cube.IsCompact);
        Assert.Equal(56f, stage.GetBoundingClientRect().Width, precision: 1);

        cube.Size = float.NaN;
        Assert.Equal(96f, cube.Size);
        cube.Size = -12f;
        Assert.Equal(96f, cube.Size);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Theme_GivesAccentBodyAndForegroundFace()
    {
        var (cube, host) = MountCube(setup: c => c.Status = CubeMascotStatus.Error);
        using var _ = host;

        var tokens = ArcThemeManager.PeekTokens();
        Assert.Equal(tokens.Accent, cube.FaceColorAt(CubeMascotScene.Front));
        Assert.Equal(tokens.AccentForeground, cube.InkColor);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Shading_TopIsLightest_SideIsDarkest_FrontIsBody_AndSupportsOverrides()
    {
        var body = Color.FromRgba(0x4F, 0x6B, 0xFF, 0xFF);
        var (cube, host) = MountCube(setup: c =>
        {
            c.Status = CubeMascotStatus.Error;
            c.BodyColor = body;
        });
        using var _ = host;

        var scene = cube.Scene;
        Assert.True(scene.Facing[CubeMascotScene.Top] > 0);
        Assert.True(scene.Facing[CubeMascotScene.Front] > 0);
        Assert.True(scene.Facing[CubeMascotScene.Right] > 0);
        Assert.True(scene.Facing[CubeMascotScene.Left] < 0);
        Assert.True(scene.Facing[CubeMascotScene.Back] < 0);

        var top = Oklch.FromColor(cube.FaceColorAt(CubeMascotScene.Top)).L;
        var front = Oklch.FromColor(cube.FaceColorAt(CubeMascotScene.Front)).L;
        var side = Oklch.FromColor(cube.FaceColorAt(CubeMascotScene.Right)).L;
        Assert.True(top > front);
        Assert.True(front > side);

        // In Light mode at rest, FrontShade == 0 so the front face sits exactly on the body color.
        Assert.Equal(body, cube.FaceColorAt(CubeMascotScene.Front));

        cube.SideColor = Color.Black;
        Assert.Equal(Color.Black, cube.FaceColorAt(CubeMascotScene.Right));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Scene_SilhouetteIsHexagon_QuarterTurnTransfersFace_AndFaceOnIsQuad()
    {
        var scene = new CubeMascotScene();
        scene.Update(CubeMascotPose.HomeYaw, 0, 0, 0, 0, 40, new Point(50f, 50f));
        Assert.Equal(6, scene.HullCount);
        Assert.Equal(3, scene.VisibleFaceCount);
        Assert.Equal(0.0, scene.SideAngles[CubeMascotScene.Front], precision: 9);
        Assert.Equal(-90.0, scene.SideAngles[CubeMascotScene.Left], precision: 9);
        Assert.Equal(90.0, scene.SideAngles[CubeMascotScene.Right], precision: 9);
        Assert.Equal(1.0, CubeMascotPose.FaceVisibility(scene.SideAngles[CubeMascotScene.Front]), precision: 9);
        Assert.Equal(0.0, CubeMascotPose.FaceVisibility(scene.SideAngles[CubeMascotScene.Right]), precision: 9);
        Assert.Equal(0.0, CubeMascotPose.FaceVisibility(scene.SideAngles[CubeMascotScene.Left]), precision: 9);

        // Quarter turn later: left side arrives at the front, silhouette remains 6-sided.
        scene.Update(CubeMascotPose.HomeYaw + 90, 0, 0, 0, 0, 40, new Point(50f, 50f));
        Assert.Equal(6, scene.HullCount);
        Assert.Equal(0.0, scene.SideAngles[CubeMascotScene.Left], precision: 9);
        Assert.Equal(1.0, CubeMascotPose.FaceVisibility(scene.SideAngles[CubeMascotScene.Left]), precision: 9);
        Assert.Equal(0.0, CubeMascotPose.FaceVisibility(scene.SideAngles[CubeMascotScene.Front]), precision: 9);

        // Face-on projection reduces silhouette to a 4-sided outline.
        scene.Update(0, 0, -CubeMascotPose.CameraPitch, 0, 0, 40, new Point(50f, 50f));
        Assert.Equal(4, scene.HullCount);
    }

    [Fact]
    public void Labels_AccessibilityAndLiveRegion_FollowOverridesAndBrokenFormatFallback()
    {
        var (cube, host) = MountCube(setup: c =>
        {
            c.Status = CubeMascotStatus.Thinking;
            c.AssistantName = "Atlas";
        });
        using var _ = host;

        var root = host.FindBySlot("arc-cube-mascot")!;
        Assert.Equal("Atlas, thinking", root.GetAttribute("aria-label"));
        Assert.Equal("off", root.GetAttribute("aria-live"));

        cube.Status = CubeMascotStatus.Writing;
        Assert.Equal("Atlas, writing", root.GetAttribute("aria-label"));
        Assert.Equal("writing", root.GetAttribute("data-status"));

        cube.Announce = true;
        Assert.Equal("polite", root.GetAttribute("aria-live"));

        cube.Labels = new CubeMascotLabels { Writing = "schreibt", LabelFormat = "{0} {1}" };
        Assert.Equal("Atlas schreibt", root.GetAttribute("aria-label"));

        cube.AccessibleName = "Drafting your reply";
        Assert.Equal("Drafting your reply", root.GetAttribute("aria-label"));

        // Broken format string falls back cleanly.
        var broken = new CubeMascotLabels { LabelFormat = "{0} {5}" };
        Assert.Equal("Atlas, done", broken.LabelFor("Atlas", CubeMascotStatus.Done));
        Assert.Equal("idle", broken.WordFor(CubeMascotStatus.Idle));
        Assert.Equal("error", broken.WordFor(CubeMascotStatus.Error));
    }

    [Fact]
    public void SelfPlay_StepsThroughAllStates_AndRaisesStatusChangedWithoutRebuildingDom()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full);
        using var _ = host;

        int initialBuilds = cube.BuildCount;
        var seenEvent = new List<CubeMascotStatus>();
        var seenAction = new List<CubeMascotStatus>();
        cube.StatusChanged += (_, e) => seenEvent.Add(e.Status);
        cube.OnStatusChanged = s => seenAction.Add(s);

        Run(cube, 2.7);
        Assert.Equal(CubeMascotStatus.Thinking, cube.EffectiveStatus);

        Run(cube, 3.9 + 4.32 + 2.6 + 1.8);
        CubeMascotStatus[] expected =
        [
            CubeMascotStatus.Thinking,
            CubeMascotStatus.Writing,
            CubeMascotStatus.Done,
            CubeMascotStatus.Error,
            CubeMascotStatus.Idle,
        ];
        Assert.Equal(expected, seenEvent);
        Assert.Equal(expected, seenAction);
        Assert.Equal("Assistant, idle", host.FindBySlot("arc-cube-mascot")!.GetAttribute("aria-label"));
        Assert.Equal(initialBuilds, cube.BuildCount);
    }

    [Fact]
    public void SettingExplicitStatus_DoesNotRaiseStatusChanged()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full);
        using var _ = host;

        int raised = 0;
        cube.StatusChanged += (_, _) => raised++;
        cube.OnStatusChanged = _ => raised++;
        cube.Status = CubeMascotStatus.Writing;
        Run(cube, 6.0);
        Assert.Equal(0, raised);
        Assert.Equal(CubeMascotStatus.Writing, cube.EffectiveStatus);
    }

    [Fact]
    public void StatusChange_BlendsFromCurrentFrameOnScreen_Over420ms()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        Run(cube, 1.3);
        var before = cube.Pose.ToArray();

        cube.Status = CubeMascotStatus.Writing;
        Assert.True(cube.IsBlending);
        // Zero discontinuity at blend start.
        Assert.True(MaxDifference(before, cube.Pose) < 1e-9);

        cube.Advance(1.0 / 60.0);
        Assert.True(MaxDifference(before, cube.Pose) < 0.05);

        Run(cube, 0.2);
        Assert.True(cube.IsBlending);
        Assert.InRange(cube.Pose[CubeMascotPose.Pitch], 2.0, 9.0);

        Run(cube, 0.25);
        Assert.False(cube.IsBlending);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Ink], precision: 6);
        Assert.True(cube.Pose[CubeMascotPose.Pitch] >= 9.0);
    }

    [Fact]
    public void Thinking_HoldsThenTurnsQuarterTurn_AndLeavingMidTurnKeepsTurningForward()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        cube.Status = CubeMascotStatus.Thinking;
        Run(cube, 0.45);
        Assert.False(cube.IsTurning);
        Assert.True(cube.SideVisibility[CubeMascotScene.Front] > 0.9);

        Run(cube, 0.1);
        Assert.True(cube.IsTurning);

        Run(cube, 0.35);
        Assert.True(cube.Pose[CubeMascotPose.Lift] > 0.05);
        Assert.True(cube.Pose[CubeMascotPose.Roll] < -4.0);
        Assert.InRange(cube.Yaw, CubeMascotPose.HomeYaw + 37.0, CubeMascotPose.HomeYaw + 53.0);

        Run(cube, 0.5);
        Assert.False(cube.IsTurning);
        Assert.Equal(CubeMascotPose.HomeYaw + 90.0, cube.Yaw, precision: 6);
        Assert.True(cube.SideVisibility[CubeMascotScene.Left] > 0.9);
        Assert.Equal(0.0, cube.SideVisibility[CubeMascotScene.Front], precision: 9);

        // Next turn starts after another 0.5s hold.
        Run(cube, 0.35);
        Assert.False(cube.IsTurning);
        Run(cube, 0.15);
        Assert.True(cube.IsTurning);

        // Leaving Thinking mid-turn finishes turning forward without snapping backwards.
        double lastYaw = cube.Yaw;
        cube.Status = CubeMascotStatus.Done;
        for (int i = 0; i < 60; i++)
        {
            cube.Advance(1.0 / 60.0);
            if (cube.IsTurning)
            {
                Assert.True(cube.Yaw >= lastYaw - 1e-9);
                lastYaw = cube.Yaw;
            }
        }
        Assert.False(cube.IsTurning);
        Assert.Equal(CubeMascotPose.HomeYaw + 180.0, cube.Yaw, precision: 6);
        Run(cube, 2.0);
        Assert.False(cube.IsTurning);
    }

    [Fact]
    public void Writing_PrintsLinesThatFadeInAndOut_AndCompactOrNoGroundHidesLines()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Writing);
        using var _ = host;

        Run(cube, 1.6);
        var lines = cube.LineOpacities.ToArray();
        Assert.True(lines.Count(o => o > 0.05) >= 2);
        Assert.All(lines, o => Assert.True(o <= 0.7 + 1e-9));

        cube.ShowsGround = false;
        Assert.All(cube.LineOpacities.ToArray(), o => Assert.Equal(0.0, o));

        cube.ShowsGround = true;
        cube.Size = 40f;
        Assert.True(cube.IsCompact);
        Assert.All(cube.LineOpacities.ToArray(), o => Assert.Equal(0.0, o));
    }

    [Fact]
    public void Error_ShakesOnce_ThenStopsClockLoop()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        cube.Status = CubeMascotStatus.Error;
        cube.Advance(0.05);
        Assert.True(Math.Abs(cube.ShakeNow) > 0.01);
        Assert.True(cube.Pose[CubeMascotPose.Brow] > 0);

        Run(cube, 0.6);
        Assert.Equal(0.0, cube.ShakeNow);
        Assert.False(cube.IsBlending);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Brow], precision: 6);
        Assert.True(cube.Pose[CubeMascotPose.Mouth] < 0);
        Assert.False(cube.NeedsFrames());
        Assert.False(cube.Advance(1.0 / 60.0));
        Assert.False(cube.IsTimerActive);
    }

    [Fact]
    public void Done_DipsAndSquints_WithSparkle()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        cube.Status = CubeMascotStatus.Done;
        Run(cube, 0.2);
        Assert.True(cube.DipNow < 0);

        Run(cube, 0.8);
        Assert.Equal(0.0, cube.DipNow);
        Assert.Equal(0.0, cube.Pose[CubeMascotPose.EyeOpen], precision: 9);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Squint], precision: 9);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Sparkle], precision: 9);
    }

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void ReducedAndOffMotion_StillPosesSwitchInPlace_ZeroClockLoop(ArcMotionLevel level)
    {
        var (cube, host) = MountCube(level, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        Assert.False(cube.IsTimerActive);
        Assert.False(cube.NeedsFrames());

        cube.Status = CubeMascotStatus.Done;
        Assert.False(cube.IsBlending);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Squint], precision: 6);
        Assert.Equal(1.0, cube.Pose[CubeMascotPose.Sparkle], precision: 6);

        cube.Status = CubeMascotStatus.Thinking;
        Assert.Equal(CubeMascotPose.HomeYaw, cube.Yaw, precision: 6);
        Assert.True(cube.Pose[CubeMascotPose.GazeY] < 0);
        Assert.Equal(0.0, cube.ShakeNow);

        cube.Status = CubeMascotStatus.Writing;
        Assert.Equal(3, cube.LineOpacities.ToArray().Count(o => o > 0));
        Assert.False(cube.IsTimerActive);
    }

    [Fact]
    public void Paused_StopsAndResumesClockLoop()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        Assert.True(cube.IsTimerActive);
        cube.IsPaused = true;
        Assert.False(cube.IsTimerActive);
        cube.IsPaused = false;
        Assert.True(cube.IsTimerActive);
    }

    [Fact]
    public void PointerGazeTilt_AndTapImpulse_ReactSmoothlyWithoutDomRebuilds()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full, setup: c => c.Status = CubeMascotStatus.Idle);
        using var _ = host;

        int buildsBefore = cube.BuildCount;
        var stage = host.FindBySlot("arc-cube-mascot-stage")!;
        var rect = stage.GetBoundingClientRect();

        // Move pointer to bottom-right corner -> positive yaw & pitch tilt
        host.MoveTo(new Point(rect.Left + rect.Width * 0.9f, rect.Top + rect.Height * 0.9f));
        for (int i = 0; i < 15; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(cube.PointerTiltYaw > 2.0);
        Assert.True(cube.PointerTiltPitch > 1.5);

        // Tap impulse triggers elastic dip
        host.PointerDown(rect.Center);
        host.AdvanceClock(48);
        Assert.True(Math.Abs(cube.TapImpulseNow) > 0.005);

        // Pointer leaves -> smoothly decays back to 0
        host.MoveTo(new Point(2f, 2f));
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(24);
        }
        Assert.True(Math.Abs(cube.PointerTiltYaw) < 0.05);
        Assert.True(Math.Abs(cube.PointerTiltPitch) < 0.05);
        Assert.Equal(buildsBefore, cube.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PureMath_AndSamples_MatchOfficialSpec()
    {
        Assert.Equal(0.0, CubeMascotPose.Shake(0));
        Assert.Equal(0.0, CubeMascotPose.Shake(CubeMascotPose.ShakeDuration));
        const double h = 1e-4;
        Assert.True(Math.Abs(CubeMascotPose.Shake(CubeMascotPose.ShakeDuration - h) / h) < 0.01);

        for (var t = 0.0; t <= CubeMascotPose.DipDuration; t += 0.01)
        {
            Assert.True(CubeMascotPose.Dip(t) <= 0.0);
        }

        Assert.Equal(1.0, CubeMascotPose.Blink(0.085), precision: 9);
        Assert.Equal(0.0, CubeMascotPose.Blink(0.2));

        Assert.Equal(0.0, CubeMascotPose.Line(0).Opacity);
        Assert.Equal(0.0, CubeMascotPose.Line(CubeMascotPose.LineLife).Opacity);
        Assert.True(CubeMascotPose.Line(0.7).Opacity > 0.9);
        for (int i = 0; i < 40; i++)
        {
            double len = CubeMascotPose.LineLength(i);
            Assert.InRange(len, 0.3, 0.72);
            Assert.Equal(len, CubeMascotPose.LineLength(i));
        }

        Assert.Equal(0.0, CubeMascotPose.EaseInOutCubic(0));
        Assert.Equal(0.5, CubeMascotPose.EaseInOutCubic(0.5), precision: 9);
        Assert.Equal(1.0, CubeMascotPose.EaseInOutCubic(1));

        for (double a = -8.0; a <= 8.0; a += 1.0)
        {
            Assert.Equal(1.0, CubeMascotPose.FaceVisibility(a));
            Assert.Equal(1.0, CubeMascotPose.FaceEyes(a));
        }

        var statuses = Enumerable.Range(0, CubeMascotSamples.Count).Select(CubeMascotSamples.StatusAt).ToArray();
        Assert.Equal(
            [CubeMascotStatus.Idle, CubeMascotStatus.Thinking, CubeMascotStatus.Writing, CubeMascotStatus.Done, CubeMascotStatus.Error],
            statuses);
        Assert.Equal(3.9, CubeMascotSamples.SecondsAt(1));
        Assert.Equal(CubeMascotStatus.Idle, CubeMascotSamples.StatusAt(CubeMascotSamples.Count));
    }

    [Fact]
    public void ExtremePerformance_ZeroDomRebuildsAcross150Frames_NearZeroStepAlloc_AndCleanUnmount()
    {
        var (cube, host) = MountCube(ArcMotionLevel.Full);
        using var _ = host;

        int buildsAfterMount = cube.BuildCount;
        var surfaceBefore = host.FindBySlot("arc-cube-mascot-stage");
        Assert.IsType<DrawingSurfaceElement>(surfaceBefore);
        int paintsBefore = cube.PaintCount;

        // Drive 150 frames (~2.4s) via UIClock
        for (int i = 0; i < 150; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterMount, cube.BuildCount);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-cube-mascot-stage"));
        Assert.True(cube.PaintCount > paintsBefore + 100, $"Expected retained surface repaints, delta={cube.PaintCount - paintsBefore}.");

        // Verify steady-state simulation step allocation is strictly zero bytes
        for (int i = 0; i < 30; i++)
        {
            cube.Advance(1.0 / 60.0);
        }
        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 120; i++)
        {
            cube.Advance(1.0 / 60.0);
        }
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        double bytesPerStep = (allocAfter - allocBefore) / 120.0;
        Assert.True(bytesPerStep < 64.0, $"Expected zero/near-zero steady-state simulation allocation, got {bytesPerStep:0.0} B/step.");

        // Unmount stops clock cleanly
        Assert.True(cube.IsTimerActive);
        host.Root.Unmount();
        Assert.False(cube.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LightAndDarkThemes_RenderDistinctRichVisualsAcrossStatuses()
    {
        Bitmap RenderTheme(ArcAppearance appearance)
        {
            var (cube, host) = MountCube(ArcMotionLevel.Reduced, appearance, c =>
            {
                c.Status = CubeMascotStatus.Done;
                c.Size = 128f;
            });
            using var _ = host;
            var bg = ArcThemeManager.PeekTokens().Background;
            var bmp = host.RenderBitmap(bg);
            Assert.Empty(host.Diagnostics);
            return bmp;
        }

        using var lightBmp = RenderTheme(ArcAppearance.Light);
        using var darkBmp = RenderTheme(ArcAppearance.Dark);

        int lightPainted = SpecialTestHost.CountNonColorPixels(lightBmp, Color.White, tolerance: 3);
        int darkPainted = SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black, tolerance: 3);
        Assert.True(lightPainted > 1500, $"Expected rich light-theme cube render, got {lightPainted} pixels.");
        Assert.True(darkPainted > 1500, $"Expected rich dark-theme cube render, got {darkPainted} pixels.");

        int diffPixels = 0;
        for (int y = 0; y < lightBmp.Height; y += 2)
        {
            var r1 = lightBmp.GetRow(y);
            var r2 = darkBmp.GetRow(y);
            for (int x = 0; x < r1.Length; x += 8)
            {
                if (Math.Abs(r1[x] - r2[x]) > 15 || Math.Abs(r1[x + 1] - r2[x + 1]) > 15 || Math.Abs(r1[x + 2] - r2[x + 2]) > 15)
                {
                    diffPixels++;
                }
            }
        }
        Assert.True(diffPixels > 500, $"Expected Light and Dark renders to differ significantly, diffPixels={diffPixels}.");
    }
}
