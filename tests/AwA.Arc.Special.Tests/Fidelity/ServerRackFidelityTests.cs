using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and performance tests for <see cref="ServerRack"/> verifying exact <c>TKCode.Arc</c>
/// spring/rubber-band/Catmull-Rom/formatting math, default 8-unit fleet, drawer slide &amp; hard-stop sway physics,
/// pointer click/drag/button hit testing, keyboard navigation, full power-cycle lifecycle, external fault injection,
/// Light &amp; Dark theme rendering, Reduced/Off motion &amp; pause clock cleanup, zero per-frame DOM rebuilds,
/// and low-allocation steady-state simulation ticks.
/// </summary>
[Collection("SpecialTheme")]
public sealed class ServerRackFidelityTests
{
    [Fact]
    public void Math_SpringRubberBandFormattingAndSparklinePaths_MatchOfficialSpec()
    {
        var x = 0.0;
        var v = 0.0;
        for (var i = 0; i < 120; i++)
        {
            ServerRackMath.StepSpring(ref x, ref v, 1.0, 11.5, 0.62, 1.0 / 60.0);
        }
        Assert.InRange(x, 0.98, 1.02);

        Assert.Equal(0.0, ServerRackMath.RubberBand(0, 64), precision: 6);
        Assert.True(ServerRackMath.RubberBand(1000, 64) < 64.0);
        Assert.True(ServerRackMath.RubberBand(64, 64) > 20.0);

        Assert.Equal("44%", ServerRackMath.FormatPercent(0.444));
        Assert.Equal("1.8 Gb/s", ServerRackMath.FormatNetwork(1.84));
        Assert.Equal("18 Gb/s", ServerRackMath.FormatNetwork(18.4));
        Assert.Equal("Up 12 s", ServerRackMath.FormatUptime(12));
        Assert.Equal("Up 5 min", ServerRackMath.FormatUptime(300));
        Assert.Equal("Up 2 h", ServerRackMath.FormatUptime(7200));
        Assert.Equal("Up 1 day", ServerRackMath.FormatUptime(86400));
        Assert.Equal("Up 9 days", ServerRackMath.FormatUptime(86400 * 9));

        Assert.True(ServerRackMath.IsUnpluggedSwitchPort(6));
        Assert.True(ServerRackMath.IsUnpluggedSwitchPort(13));
        Assert.True(ServerRackMath.IsUnpluggedSwitchPort(19));
        Assert.True(ServerRackMath.IsUnpluggedSwitchPort(22));
        Assert.False(ServerRackMath.IsUnpluggedSwitchPort(0));

        // Sparkline Catmull-Rom paths
        var samples = new float[ServerRackMath.SampleCount];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = 0.25f + 0.5f * MathF.Sin(i * 0.3f);
        }
        ServerRackMath.BuildSparklinePaths(samples, 1.0, 140.0, 40.0, new PathBuilder(), new PathBuilder(), out var line, out var area);
        Assert.False(line.IsEmpty);
        Assert.False(area.IsEmpty);
    }

    [Fact]
    public void ZeroConfigRack_LoadsEightDefaultUnits_WithApi03InFault()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ServerRack? rack = null;
        host.Mount(new Div
        {
            Class = "p-4 w-full",
            Children =
            [
                new ServerRack
                {
                    OnReady = r => rack = r,
                },
            ],
        });

        Assert.NotNull(rack);
        Assert.Equal("Rack B4", rack!.Title);
        Assert.Equal("Frankfurt, hall 2, row C", rack.Location);
        Assert.Equal(8, rack.Stage.UnitStates.Count);
        Assert.Equal("tor-01", rack.Stage.UnitStates[0].Id);
        Assert.Equal(ServerRackUnitKind.Switch, rack.Stage.UnitStates[0].Kind);
        Assert.Equal("api-03", rack.Stage.UnitStates[3].Id);
        Assert.Equal(ServerRackUnitStatus.Error, rack.Stage.UnitStates[3].Status);
        Assert.Equal(2, rack.Stage.UnitStates[4].Size);
        Assert.Equal(ServerRackUnitKind.Storage, rack.Stage.UnitStates[7].Kind);
        Assert.Equal(2, rack.Stage.UnitStates[7].Size);
        Assert.True(rack.CurrentPowerDraw > 0.0);
        Assert.Equal(ServerRackChipTone.Warn, rack.Chip.Tone);
        Assert.Equal("7 of 8 healthy", rack.Chip.StatusText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OpenAndCloseUnits_UnderOffMotion_SnapsImmediatelyAndRaisesEvents()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        ServerRack? rack = null;
        var changes = new List<(string? OldId, string? NewId)>();

        host.Mount(new ServerRack
        {
            AutoOpenFault = false,
            OnReady = r => rack = r,
            OnOpenUnitChanged = e => changes.Add((e.OldUnitId, e.NewUnitId)),
        });

        Assert.NotNull(rack);
        // Under Off motion with no restart running, animation clock stays stopped
        Assert.False(rack!.IsTimerActive);

        rack.OpenUnit("api-03");
        Assert.Equal("api-03", rack.CurrentOpenUnitId);
        Assert.Single(changes);
        Assert.Equal((null, "api-03"), changes[0]);

        var apiState = rack.Stage.UnitStates.Single(s => s.Id == "api-03");
        Assert.Equal(1.0, apiState.S, precision: 6);
        Assert.Equal(1.0, apiState.Chart, precision: 6);

        rack.OpenUnit("db-01");
        Assert.Equal("db-01", rack.CurrentOpenUnitId);
        Assert.Equal(0.0, apiState.S, precision: 6);
        Assert.Equal(1.0, rack.Stage.UnitStates.Single(s => s.Id == "db-01").S, precision: 6);

        rack.CloseUnit();
        Assert.Null(rack.CurrentOpenUnitId);
        Assert.Equal(0.0, rack.Stage.UnitStates.Single(s => s.Id == "db-01").S, precision: 6);
        Assert.False(rack.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PowerCycle_TransitionsThroughShutdownOffBootToHealthy_AndAnnouncesRecovery()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        ServerRack? rack = null;
        var powerEvents = new List<string>();
        var statusEvents = new List<(string Id, ServerRackUnitStatus Old, ServerRackUnitStatus New)>();

        host.Mount(new ServerRack
        {
            RestartDuration = TimeSpan.FromMilliseconds(1000),
            AutoOpenFault = false,
            OnReady = r => rack = r,
            OnPowerCycleRequested = e => powerEvents.Add(e.Unit.EffectiveId),
            OnUnitStatusChanged = e => statusEvents.Add((e.UnitId, e.OldStatus, e.NewStatus)),
        });

        Assert.NotNull(rack);
        Assert.True(rack!.PowerCycle("api-03"));
        // Duplicate trigger while restarting is ignored
        Assert.False(rack.PowerCycle("api-03"));

        Assert.Equal(["api-03"], powerEvents);
        Assert.Single(statusEvents);
        Assert.Equal(("api-03", ServerRackUnitStatus.Error, ServerRackUnitStatus.Restarting), statusEvents[0]);
        Assert.Equal("Restarting api-03.", rack.Announcement);
        Assert.Equal(ServerRackChipTone.Busy, rack.Chip.Tone);
        // Even under Off motion, restart loop runs until power cycle finishes
        Assert.True(rack.IsTimerActive);

        var state = rack.Stage.UnitStates.Single(s => s.Id == "api-03");
        rack.StepSimulation(0.05);
        Assert.Equal(ServerRackRestartPhase.Shutdown, state.GetRestartPhase(1.0));

        rack.StepSimulation(0.15);
        Assert.Equal(ServerRackRestartPhase.Off, state.GetRestartPhase(1.0));

        rack.StepSimulation(0.20);
        Assert.Equal(ServerRackRestartPhase.Boot, state.GetRestartPhase(1.0));

        rack.StepSimulation(0.70);
        Assert.False(state.IsRestarting);
        Assert.Equal(ServerRackUnitStatus.Healthy, state.Status);
        Assert.Equal(2, statusEvents.Count);
        Assert.Equal(("api-03", ServerRackUnitStatus.Restarting, ServerRackUnitStatus.Healthy), statusEvents[1]);
        Assert.Equal("api-03 is back online. All 8 healthy.", rack.Announcement);
        Assert.Equal(ServerRackChipTone.Ok, rack.Chip.Tone);
        Assert.Equal("All 8 healthy", rack.Chip.StatusText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RaisingFaultOnUnit_AnnouncesFaultJoltsLedAndUpdatesStatusChip()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        var units = ServerRack.CreateDefaultUnits();
        units[3].Status = ServerRackUnitStatus.Healthy;

        ServerRack? rack = null;
        host.Mount(new ServerRack
        {
            ItemsSource = units,
            AutoOpenFault = false,
            OnReady = r => rack = r,
        });

        Assert.NotNull(rack);
        Assert.Equal(ServerRackChipTone.Ok, rack!.Chip.Tone);

        units[1].Status = ServerRackUnitStatus.Error;
        var web01 = rack.Stage.UnitStates.Single(s => s.Id == "web-01");
        Assert.Equal(ServerRackUnitStatus.Error, web01.Status);
        Assert.Equal(1.0, web01.Jolt, precision: 6);
        Assert.Equal("web-01 reports a fault. Disk latency above 400 ms on /var", rack.Announcement);
        Assert.Equal(ServerRackChipTone.Warn, rack.Chip.Tone);
        Assert.Equal("7 of 8 healthy", rack.Chip.StatusText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void EntranceAutoOpen_OpensFaultyUnitUnlessDisabledOrOverridden()
    {
        using (var host = new SpecialTestHost(width: 760f, height: 760f))
        {
            ServerRack? rack = null;
            host.Mount(new ServerRack { OnReady = r => rack = r });
            Assert.Null(rack!.CurrentOpenUnitId);
            rack.StepSimulation(0.8);
            Assert.Equal("api-03", rack.CurrentOpenUnitId);
        }

        using (var host = new SpecialTestHost(width: 760f, height: 760f))
        {
            ServerRack? rack = null;
            host.Mount(new ServerRack { AutoOpenFault = false, OnReady = r => rack = r });
            rack!.StepSimulation(0.8);
            Assert.Null(rack.CurrentOpenUnitId);
        }

        using (var host = new SpecialTestHost(width: 760f, height: 760f))
        {
            ServerRack? rack = null;
            host.Mount(new ServerRack { DefaultOpenUnitId = "db-01", OnReady = r => rack = r });
            rack!.StepSimulation(0.8);
            Assert.Equal("db-01", rack.CurrentOpenUnitId);
        }
    }

    [Fact]
    public void FullMotionDrawer_BouncesOnHardStopSwaysRackAndRotatesScrews()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        ServerRack? rack = null;
        host.Mount(new ServerRack
        {
            AutoOpenFault = false,
            OnReady = r => rack = r,
        });

        Assert.NotNull(rack);
        rack!.OpenUnit("api-03");
        var state = rack.Stage.UnitStates.Single(s => s.Id == "api-03");

        bool hitLatch = false;
        bool sawSway = false;
        for (int i = 0; i < 90; i++)
        {
            rack.StepSimulation(1.0 / 60.0);
            if (state.Click > 0.05) hitLatch = true;
            if (Math.Abs(rack.Stage.Sway) > 0.01) sawSway = true;
        }

        Assert.True(hitLatch, "Expected drawer to hit hard stop and flash latch click.");
        Assert.True(sawSway, "Expected rack chassis to sway on drawer hard-stop impact.");
        Assert.InRange(state.S, 0.97, 1.03);
        Assert.True(state.Screw < -100.0, $"Expected thumbscrews turned out, got {state.Screw:0.0}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PointerClickDragAndPowerButtons_InteractAccurately()
    {
        using var host = new SpecialTestHost(width: 760f, height: 820f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        ServerRack? rack = null;
        host.Mount(new Div
        {
            Class = "p-4 w-full",
            Children =
            [
                new ServerRack
                {
                    AutoOpenFault = false,
                    OnReady = r => rack = r,
                },
            ],
        });

        Assert.NotNull(rack);
        var stageEl = host.FindBySlot("arc-server-rack-stage");
        Assert.NotNull(stageEl);
        var stageRect = stageEl!.GetBoundingClientRect();
        var stage = rack!.Stage;

        // 1. Click first unit faceplate ("tor-01") to open it
        var firstFaceCenter = new Point(
            stageRect.X + (float)(stage.WellLeft + stage.WellWidth * 0.5),
            stageRect.Y + (float)(stage.WellTop + 16.0));
        host.ClickAt(firstFaceCenter);
        Assert.Equal("tor-01", rack.CurrentOpenUnitId);

        // 2. Click again at its slid-out faceplate position to close it
        var slidCenter = new Point(
            firstFaceCenter.X,
            stageRect.Y + (float)(stage.WellTop + 16.0 + stage.LidDepth));
        host.ClickAt(slidCenter);
        Assert.Null(rack.CurrentOpenUnitId);

        // 3. Drag first unit faceplate downward past halfway and release to open it
        host.PointerDown(firstFaceCenter);
        host.PointerMove(new Point(firstFaceCenter.X, firstFaceCenter.Y + 12f));
        host.PointerMove(new Point(firstFaceCenter.X, firstFaceCenter.Y + (float)(stage.LidDepth * 0.75)));
        host.PointerUp(new Point(firstFaceCenter.X, firstFaceCenter.Y + (float)(stage.LidDepth * 0.75)));
        Assert.Equal("tor-01", rack.CurrentOpenUnitId);

        // 4. Click faceplate power button on tor-01 to trigger power cycle
        var torState = stage.UnitStates[0];
        var faceRect = stage.GetUnitFaceRect(torState, stage.CameraY);
        var powRect = stage.GetPowerButtonRect(torState, faceRect);
        var powPoint = new Point(stageRect.X + powRect.Center.X, stageRect.Y + powRect.Center.Y);
        host.ClickAt(powPoint);
        Assert.Equal(ServerRackUnitStatus.Restarting, torState.Status);

        // 5. Open api-03 (in Error state) and click its lid Power cycle button
        rack.OpenUnit("api-03");
        host.Frame();
        var apiState = stage.UnitStates[3];
        var cycleRect = stage.GetLidCycleButtonRect(apiState, stage.CameraY);
        var cyclePoint = new Point(stageRect.X + cycleRect.Center.X, stageRect.Y + cycleRect.Center.Y);
        host.ClickAt(cyclePoint);
        Assert.Equal(ServerRackUnitStatus.Restarting, apiState.Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeyboardNavigation_MovesBetweenUnitsOpensPowerCyclesAndEscapes()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        ServerRack? rack = null;
        host.Mount(new ServerRack
        {
            AutoOpenFault = false,
            OnReady = r => rack = r,
        });

        Assert.NotNull(rack);
        var stageEl = host.FindBySlot("arc-server-rack-stage");
        Assert.NotNull(stageEl);

        stageEl!.Focus();
        host.Frame();
        Assert.Equal("tor-01", rack!.Stage.FocusedUnitId);

        host.KeyDown(stageEl, PhysicalKey.ArrowDown);
        Assert.Equal("web-01", rack.Stage.FocusedUnitId);

        host.KeyDown(stageEl, PhysicalKey.End);
        Assert.Equal("nas-01", rack.Stage.FocusedUnitId);

        host.KeyDown(stageEl, PhysicalKey.Home);
        Assert.Equal("tor-01", rack.Stage.FocusedUnitId);

        host.KeyDown(stageEl, PhysicalKey.Enter);
        Assert.Equal("tor-01", rack.CurrentOpenUnitId);

        host.KeyDown(stageEl, PhysicalKey.Escape);
        Assert.Null(rack.CurrentOpenUnitId);
        Assert.Equal("tor-01", rack.Stage.FocusedUnitId);

        // 'p' shortcut power cycles the focused unit
        host.KeyDown(stageEl, "p");
        Assert.Equal(ServerRackUnitStatus.Restarting, rack.Stage.UnitStates[0].Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AnimationTicks_ZeroDomRebuilds_LowAllocations_AndCleanUnmountStop()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        ServerRack? rack = null;
        host.Mount(new ServerRack
        {
            AutoOpenFault = true,
            OnReady = r => rack = r,
        });

        Assert.NotNull(rack);
        int buildCountBefore = rack!.BuildCount;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // chip + stage

        // Advance 120 frames (auto-opens api-03, runs drawer spring, fans, LEDs, sparklines, kW draw ticks)
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(25);
        }

        // ZERO per-frame DOM rebuilds!
        Assert.Equal(buildCountBefore, rack.BuildCount);
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }
        Assert.Equal("api-03", rack.CurrentOpenUnitId);

        // Steady-state simulation step allocation check
        for (int i = 0; i < 60; i++)
        {
            rack.Stage.StepSimulation(1.0 / 60.0);
        }
        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 60; i++)
        {
            rack.Stage.StepSimulation(1.0 / 60.0);
        }
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        double bytesPerStep = (allocAfter - allocBefore) / 60.0;
        Assert.True(bytesPerStep < 128.0, $"Expected near-zero steady-state simulation allocation, got {bytesPerStep:0.0} B/step.");

        // Unmount cleanly stops clock timer
        Assert.True(rack.IsTimerActive);
        host.Root.Unmount();
        Assert.False(rack.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PausedRack_StopsIdleClock_WhileKeepingDrawersAndPowerCyclesInteractive()
    {
        using var host = new SpecialTestHost(width: 760f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        ServerRack? rack = null;
        host.Mount(new ServerRack
        {
            AutoOpenFault = false,
            IsPaused = true,
            OnReady = r => rack = r,
        });

        Assert.NotNull(rack);
        // Idle paused rack without entrance auto-open does not run a busy loop
        Assert.False(rack!.IsTimerActive);

        // Opening a drawer while paused still works interactively
        rack.OpenUnit("db-01");
        Assert.Equal("db-01", rack.CurrentOpenUnitId);
        Assert.True(rack.IsTimerActive);

        // Power cycle while paused still works interactively
        Assert.True(rack.PowerCycle("db-01"));
        Assert.Equal(ServerRackUnitStatus.Restarting, rack.Stage.UnitStates[4].Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LightAndDarkThemes_RenderDistinctRichVisualsWithoutDiagnostics()
    {
        Bitmap RenderTheme(ArcAppearance appearance)
        {
            using var host = new SpecialTestHost(width: 760f, height: 760f, resetTheme: false);
            ArcThemeManager.Apply(ArcThemeState.Default with
            {
                Appearance = appearance,
                MotionLevel = ArcMotionLevel.Reduced,
            });
            ServerRack? rack = null;
            host.Mount(new Div
            {
                Class = "p-6 bg-background w-full flex justify-center",
                Children =
                [
                    new ServerRack
                    {
                        DefaultOpenUnitId = "api-03",
                        OnReady = r => rack = r,
                    },
                ],
            });
            rack!.StepSimulation(0.8);
            host.Frame();
            Assert.Equal("api-03", rack.CurrentOpenUnitId);
            Assert.Empty(host.Diagnostics);
            var bg = ArcThemeManager.PeekTokens().Background;
            return host.RenderBitmap(bg);
        }

        using var lightBmp = RenderTheme(ArcAppearance.Light);
        using var darkBmp = RenderTheme(ArcAppearance.Dark);

        int lightPainted = SpecialTestHost.CountNonColorPixels(lightBmp, Color.White, tolerance: 3);
        int darkPainted = SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black, tolerance: 3);
        Assert.True(lightPainted > 20_000, $"Expected rich light-theme pixels, got {lightPainted}.");
        Assert.True(darkPainted > 20_000, $"Expected rich dark-theme pixels, got {darkPainted}.");

        // Verify Light and Dark themes are visually distinct
        int diffPixels = 0;
        for (int y = 0; y < lightBmp.Height; y += 4)
        {
            var r1 = lightBmp.GetRow(y);
            var r2 = darkBmp.GetRow(y);
            for (int x = 0; x < r1.Length; x += 16)
            {
                if (Math.Abs(r1[x] - r2[x]) > 15 || Math.Abs(r1[x + 1] - r2[x + 1]) > 15 || Math.Abs(r1[x + 2] - r2[x + 2]) > 15)
                {
                    diffPixels++;
                }
            }
        }
        Assert.True(diffPixels > 1000, $"Expected Light and Dark renders to differ significantly, diffPixels={diffPixels}.");
    }
}
