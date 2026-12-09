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

/// <summary>
/// 1:1 Fidelity tests for <see cref="TimeDial"/>, <see cref="TimeDialMath"/>, and <see cref="TimeDialRenderer"/>,
/// mirroring official <c>TKCode.Arc</c>'s <c>TimeDialTests</c> plus zero-DOM-rebuild verification and 2x Retina
/// real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class TimeDialFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void TimeDialMath_AnglesTurnsNearestSnappingAndReadout_MatchOfficialArc()
    {
        var center = new Point(100f, 100f);
        Assert.Equal(0.0, TimeDialMath.AngleOf(new Point(100f, 0f), center), precision: 9);
        Assert.Equal(90.0, TimeDialMath.AngleOf(new Point(200f, 100f), center), precision: 9);
        Assert.Equal(180.0, TimeDialMath.AngleOf(new Point(100f, 200f), center), precision: 9);
        Assert.Equal(270.0, TimeDialMath.AngleOf(new Point(0f, 100f), center), precision: 9);
        Assert.Equal(20.0, TimeDialMath.Turn(350.0, 10.0), precision: 9);
        Assert.Equal(-20.0, TimeDialMath.Turn(10.0, 350.0), precision: 9);

        // Clock nearest: 3 o'clock is 3:00 AM or 15:00 depending on which is nearer
        Assert.Equal(180.0, TimeDialMath.Nearest(90.0, 60.0, 720.0, 0.0, 1435.0, wrapsDay: true), precision: 9);
        Assert.Equal(900.0, TimeDialMath.Nearest(90.0, 800.0, 720.0, 0.0, 1435.0, wrapsDay: true), precision: 9);
        // Just past midnight going back wraps to evening
        Assert.InRange(TimeDialMath.Nearest(359.0, 0.0, 720.0, 0.0, 1435.0, wrapsDay: true), 1437.9, 1438.1);

        // Duration of up to two turns: second turn when already on it, never past maximum
        Assert.Equal(75.0, TimeDialMath.Nearest(90.0, 70.0, 60.0, 0.0, 120.0, wrapsDay: false), precision: 9);
        Assert.Equal(15.0, TimeDialMath.Nearest(90.0, 10.0, 60.0, 0.0, 120.0, wrapsDay: false), precision: 9);
        Assert.InRange(TimeDialMath.Nearest(350.0, 118.0, 60.0, 0.0, 120.0, wrapsDay: false), 118.32, 118.35);

        Assert.Equal(5.0, TimeDialMath.Snap(7.4, 5.0), precision: 9);
        Assert.Equal(10.0, TimeDialMath.Snap(7.6, 5.0), precision: 9);

        // Readout, spoken, quarter labels, and tick counts
        Assert.Equal(("7:05", "PM"), TimeDialMath.Readout(19 * 60 + 5, TimeDialMode.Time, false, "AM", "PM", "hr", "min"));
        Assert.Equal(("12:00", "AM"), TimeDialMath.Readout(0, TimeDialMode.Time, false, "AM", "PM", "hr", "min"));
        Assert.Equal(("19:05", ""), TimeDialMath.Readout(19 * 60 + 5, TimeDialMode.Time, true, "AM", "PM", "hr", "min"));
        Assert.Equal(("25", "min"), TimeDialMath.Readout(25, TimeDialMode.Duration, false, "AM", "PM", "hr", "min"));
        Assert.Equal(("1:25", "hr"), TimeDialMath.Readout(85, TimeDialMode.Duration, false, "AM", "PM", "hr", "min"));
        Assert.Equal("1 hr 25 min", TimeDialMath.Spoken(85, TimeDialMode.Duration, false, "AM", "PM", "hr", "min"));
        Assert.Equal("2 hr", TimeDialMath.Spoken(120, TimeDialMode.Duration, false, "AM", "PM", "hr", "min"));
        Assert.Equal("3", TimeDialMath.QuarterLabel(1, TimeDialMode.Time, 720.0));
        Assert.Equal("30", TimeDialMath.QuarterLabel(2, TimeDialMode.Duration, 60.0));
        Assert.Equal("2h", TimeDialMath.QuarterLabel(1, TimeDialMode.Duration, 480.0));
        Assert.Equal(60, TimeDialMath.TickCount(TimeDialMode.Time, 720.0, 5.0));
        Assert.Equal(12, TimeDialMath.TickCount(TimeDialMode.Duration, 60.0, 5.0));

        // Shortest-path follow target: crossing midnight moves +10m (not -710m); AM/PM switch moves 0
        Assert.Equal(1445.0, TimeDialMath.FollowTarget(1435.0, 5.0, TimeDialMode.Time), precision: 9);
        Assert.Equal(450.0, TimeDialMath.FollowTarget(450.0, 450.0 + 720.0, TimeDialMode.Time), precision: 9);
        Assert.Equal(85.0, TimeDialMath.FollowTarget(25.0, 85.0, TimeDialMode.Duration), precision: 9);
    }

    [Fact]
    public void TimeWrapsOverMidnight_AndDurationStaysInRange()
    {
        using var host = new SpecialTestHost(width: 480f, height: 360f);
        TimeDial? clock = null;
        TimeDial? timer = null;

        host.Mount(new Div
        {
            Class = "flex gap-4 p-4",
            Children =
            [
                new TimeDial { Value = TimeSpan.FromHours(25), OnReady = d => clock = d },
                new TimeDial
                {
                    Mode = TimeDialMode.Duration,
                    Maximum = TimeSpan.FromMinutes(90),
                    Value = TimeSpan.FromHours(3),
                    OnReady = d => timer = d,
                },
            ],
        });

        Assert.NotNull(clock);
        Assert.NotNull(timer);
        Assert.Equal(TimeSpan.FromHours(1), clock!.CurrentValue);
        Assert.Equal(TimeSpan.FromMinutes(90), timer!.CurrentValue);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeysStepValueCommitProperly_AndDurationStopsAtEnds()
    {
        using var host = new SpecialTestHost(width: 480f, height: 360f);
        TimeDial? dial = null;
        var commits = new List<TimeSpan>();

        host.Mount(new TimeDial
        {
            DefaultValue = new TimeSpan(23, 55, 0),
            OnReady = d => dial = d,
            OnValueCommitted = v => commits.Add(v),
        });

        Assert.NotNull(dial);
        var canvas = host.FindBySlot("arc-time-dial-canvas")!;
        canvas.Focus();
        host.Frame();

        host.KeyDown(canvas, "ArrowUp");
        Assert.Equal(TimeSpan.Zero, dial!.CurrentValue);
        host.KeyDown(canvas, "ArrowDown");
        Assert.Equal(new TimeSpan(23, 55, 0), dial.CurrentValue);
        host.KeyDown(canvas, "PageDown");
        Assert.Equal(new TimeSpan(22, 55, 0), dial.CurrentValue);
        host.KeyDown(canvas, "a");
        Assert.Equal(new TimeSpan(10, 55, 0), dial.CurrentValue);
        // Second 'a' changes nothing and commits nothing
        host.KeyDown(canvas, "a");
        Assert.Equal(new TimeSpan(10, 55, 0), dial.CurrentValue);
        host.KeyDown(canvas, "Home");
        Assert.Equal(TimeSpan.Zero, dial.CurrentValue);

        Assert.Equal(5, commits.Count);
        Assert.Equal("12:00 AM", dial.ValueText);
        Assert.Equal(1, dial.BuildCount);
        Assert.Empty(host.Diagnostics);

        // Duration stops cleanly at ends
        using var durHost = new SpecialTestHost(width: 480f, height: 360f);
        TimeDial? dur = null;
        durHost.Mount(new TimeDial
        {
            Mode = TimeDialMode.Duration,
            DefaultValue = TimeSpan.FromMinutes(115),
            Maximum = TimeSpan.FromMinutes(120),
            OnReady = d => dur = d,
        });

        var durCanvas = durHost.FindBySlot("arc-time-dial-canvas")!;
        durCanvas.Focus();
        durHost.Frame();
        durHost.KeyDown(durCanvas, "ArrowUp");
        durHost.KeyDown(durCanvas, "ArrowUp");
        Assert.Equal(TimeSpan.FromMinutes(120), dur!.CurrentValue);
        durHost.KeyDown(durCanvas, "Home");
        Assert.Equal(TimeSpan.Zero, dur.CurrentValue);
        durHost.KeyDown(durCanvas, "ArrowDown");
        Assert.Equal(TimeSpan.Zero, dur.CurrentValue);
        Assert.Equal("0 min", dur.ReadoutText);
        Assert.Equal(1, dur.BuildCount);
        Assert.Empty(durHost.Diagnostics);
    }

    [Fact]
    public void DraggingRoundFace_FollowsHandleCommitsOnRelease_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 400f, height: 400f);
        TimeDial? dial = null;
        int commits = 0;

        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-10",
            Children =
            [
                new TimeDial
                {
                    DefaultValue = TimeSpan.Zero,
                    Size = 240f,
                    OnReady = d => dial = d,
                    OnValueCommitted = _ => commits++,
                },
            ],
        });

        Assert.NotNull(dial);
        var surface = host.FindBySlot("arc-time-dial-canvas")!;
        Assert.IsType<DrawingSurfaceElement>(surface);
        var rect = surface.GetBoundingClientRect();
        var (localCenter, radius) = dial!.Track;

        Point At(double degrees)
        {
            double rad = degrees * Math.PI / 180.0;
            return new Point(
                rect.Left + localCenter.X + (float)(radius * Math.Sin(rad)),
                rect.Top + localCenter.Y - (float)(radius * Math.Cos(rad)));
        }

        host.PointerDown(At(90));
        Assert.Equal(TimeSpan.FromHours(3), dial.CurrentValue);
        Assert.True(dial.IsPressed);

        host.PointerMove(At(135), PointerButtons.Left);
        host.PointerMove(At(181), PointerButtons.Left);
        Assert.Equal(TimeSpan.FromHours(6), dial.CurrentValue);
        Assert.Equal(0, commits);

        // Advance mid-drag spring frames and verify handle & press spring progress with ZERO DOM rebuilds
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(dial.PressProgress > 0.4, $"Expected pressed handle scale spring active, got {dial.PressProgress:F3}");

        // Continue past 12 o'clock into afternoon (13:00)
        host.PointerMove(At(270), PointerButtons.Left);
        host.PointerMove(At(359), PointerButtons.Left);
        host.PointerMove(At(30), PointerButtons.Left);
        host.PointerUp(At(30));

        Assert.Equal(TimeSpan.FromHours(13), dial.CurrentValue);
        Assert.Equal("1:00 PM", dial.ValueText);
        Assert.Equal(1, commits);
        Assert.False(dial.IsPressed);

        // Settle springs and verify same DrawingSurfaceElement & zero DOM rebuilds
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Same(surface, host.FindBySlot("arc-time-dial-canvas"));
        Assert.Equal(1, dial.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReadoutClickSwitchesAmPm_AndAriaAttributesReflectSlider()
    {
        using var host = new SpecialTestHost(width: 400f, height: 400f);
        TimeDial? dial = null;
        int commits = 0;

        host.Mount(new TimeDial
        {
            Label = "Alarm",
            DefaultValue = new TimeSpan(7, 30, 0),
            Size = 240f,
            OnReady = d => dial = d,
            OnValueCommitted = _ => commits++,
        });

        Assert.NotNull(dial);
        var surface = host.FindBySlot("arc-time-dial-canvas")!;
        Assert.Equal("Alarm", surface.GetAttribute("aria-label"));
        Assert.Equal("0", surface.GetAttribute("aria-valuemin"));
        Assert.Equal("1435", surface.GetAttribute("aria-valuemax"));
        Assert.Equal("450", surface.GetAttribute("aria-valuenow"));
        Assert.Equal("7:30 AM", surface.GetAttribute("aria-valuetext"));

        double shownBefore = dial!.ShownMinutes;
        var rect = surface.GetBoundingClientRect();
        host.ClickAt(rect.Center);

        Assert.Equal(new TimeSpan(19, 30, 0), dial.CurrentValue);
        Assert.Equal("7:30 PM", dial.ReadoutText);
        Assert.Equal("1170", surface.GetAttribute("aria-valuenow"));
        Assert.Equal("7:30 PM", surface.GetAttribute("aria-valuetext"));
        Assert.Equal(1, commits);
        // Handle does not move when switching AM and PM
        Assert.Equal(shownBefore, dial.ShownMinutes, precision: 6);
        Assert.Equal(1, dial.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void VisualVerification_RenderRetinaShots_LightInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light showcase: all 3 official ArcGallery demos side by side
        CaptureRetinaShot(
            Path.Combine(ShotDir, "TimeDial_default.png"),
            width: 960f,
            height: 520f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildDefaultLightShowcase());

        // 2. Interactive showcase: pressed mid-drag handle (1.12x scale + halo), multi-turn duration fill (1:25 hr), and keyboard focus ring
        TimeDial? dragDial = null;
        TimeDial? durDial = null;
        TimeDial? focusDial = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "TimeDial_interactive.png"),
            width: 960f,
            height: 440f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveShowcase(d => dragDial = d, d => durDial = d, d => focusDial = d),
            interact: (root, clock, runFrames) =>
            {
                if (dragDial is not null)
                {
                    var surfaces = FindAll(root.RootElement, e => string.Equals(e.GetAttribute("data-slot"), "arc-time-dial-canvas", StringComparison.Ordinal));
                    if (surfaces.Count > 0)
                    {
                        var rect = surfaces[0].GetBoundingClientRect();
                        var (center, radius) = dragDial.Track;
                        // Grab at 9:15 (277.5 deg) and hold pressed while dragging to 10:20 (310 deg)
                        Point Pt(double deg)
                        {
                            double r = deg * Math.PI / 180.0;
                            return new Point(rect.Left + center.X + (float)(radius * Math.Sin(r)), rect.Top + center.Y - (float)(radius * Math.Cos(r)));
                        }
                        var p0 = Pt(277.5);
                        var p1 = Pt(315.0);
                        root.Input.DispatchPointer(MakePointer(RawPointerEventType.Move, p0, PointerButtons.None, PointerButtons.None));
                        root.Input.DispatchPointer(MakePointer(RawPointerEventType.Down, p0, PointerButtons.Left, PointerButtons.Left));
                        runFrames();
                        root.Input.DispatchPointer(MakePointer(RawPointerEventType.Move, p1, PointerButtons.Left, PointerButtons.Left));
                        runFrames();
                        for (int i = 0; i < 8; i++)
                        {
                            clock.Advance(TimeSpan.FromMilliseconds(16));
                            runFrames();
                        }
                    }
                }
                if (durDial is not null)
                {
                    // Multi-lap duration at 1:25 hr (past 1 full turn, second lap arc sweeping to 25 min)
                    durDial.SetValue(TimeSpan.FromMinutes(85), commit: false);
                    for (int i = 0; i < 45; i++)
                    {
                        clock.Advance(TimeSpan.FromMilliseconds(16));
                        runFrames();
                    }
                }
                if (focusDial is not null)
                {
                    focusDial.SetFocusVisibleForTest(focused: true, focusVisible: true);
                    runFrames();
                }
            });

        // 3. Dark theme showcase: Preview (7:30 PM), Duration (1:15 hr), and Clock24 (18:45 / 22:00)
        CaptureRetinaShot(
            Path.Combine(ShotDir, "TimeDial_dark.png"),
            width: 960f,
            height: 520f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildDarkShowcase());

        Assert.True(new FileInfo(Path.Combine(ShotDir, "TimeDial_default.png")).Length > 4096);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "TimeDial_interactive.png")).Length > 4096);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "TimeDial_dark.png")).Length > 4096);
    }

    // ------------------------------------------------------------------ Visual Showcase Builders

    private static Node BuildDefaultLightShowcase() => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:28px;padding:28px;",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:40px;",
                Children =
                [
                    // Preview.axaml
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Label = "Wake-up time",
                                DefaultValue = new TimeSpan(7, 30, 0),
                            },
                            new UIText("Alarm set for 7:30 AM.") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    // Duration.axaml
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Mode = TimeDialMode.Duration,
                                Label = "Focus length",
                                DefaultValue = TimeSpan.FromMinutes(25),
                                Step = TimeSpan.FromMinutes(5),
                                TurnLength = TimeSpan.FromHours(1),
                                Maximum = TimeSpan.FromHours(2),
                            },
                            new UIText("Focus length · 25 min") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    // Clock24.axaml (200px + 160px)
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:16px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-center",
                                Style = "gap:20px;",
                                Children =
                                [
                                    new TimeDial
                                    {
                                        Label = "Departure",
                                        DefaultValue = new TimeSpan(18, 45, 0),
                                        Is24Hour = true,
                                        Step = TimeSpan.FromMinutes(15),
                                        Size = 200f,
                                    },
                                    new TimeDial
                                    {
                                        Label = "Return",
                                        DefaultValue = new TimeSpan(22, 0, 0),
                                        Is24Hour = true,
                                        Step = TimeSpan.FromMinutes(15),
                                        Size = 160f,
                                    },
                                ],
                            },
                            new UIText("24-hour clock · 200 px & 160 px") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                ],
            },
        ],
    };

    private static Node BuildInteractiveShowcase(Action<TimeDial> onDragReady, Action<TimeDial> onDurReady, Action<TimeDial> onFocusReady) => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:24px;padding:28px;",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:48px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Label = "Active drag",
                                DefaultValue = new TimeSpan(9, 15, 0),
                                OnReady = onDragReady,
                            },
                            new UIText("Dragging · handle pressed (1.12x)") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Mode = TimeDialMode.Duration,
                                Label = "Deep work",
                                DefaultValue = TimeSpan.FromMinutes(25),
                                Step = TimeSpan.FromMinutes(5),
                                TurnLength = TimeSpan.FromHours(1),
                                Maximum = TimeSpan.FromHours(2),
                                OnReady = onDurReady,
                            },
                            new UIText("Duration lap 2 · 1 hr 25 min") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Label = "Keyboard focus",
                                DefaultValue = new TimeSpan(19, 5, 0),
                                OnReady = onFocusReady,
                            },
                            new UIText("Keyboard focus ring · 7:05 PM") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                ],
            },
        ],
    };

    private static Node BuildDarkShowcase() => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:28px;padding:28px;",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:40px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Label = "Evening alarm",
                                DefaultValue = new TimeSpan(19, 30, 0),
                            },
                            new UIText("Alarm set for 7:30 PM.") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new TimeDial
                            {
                                Mode = TimeDialMode.Duration,
                                Label = "Focus length",
                                DefaultValue = TimeSpan.FromMinutes(45),
                                Step = TimeSpan.FromMinutes(5),
                                TurnLength = TimeSpan.FromHours(1),
                                Maximum = TimeSpan.FromHours(2),
                            },
                            new UIText("Focus length · 45 min") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap:16px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-center",
                                Style = "gap:20px;",
                                Children =
                                [
                                    new TimeDial
                                    {
                                        Label = "Departure",
                                        DefaultValue = new TimeSpan(18, 45, 0),
                                        Is24Hour = true,
                                        Step = TimeSpan.FromMinutes(15),
                                        Size = 200f,
                                    },
                                    new TimeDial
                                    {
                                        Label = "Return",
                                        DefaultValue = new TimeSpan(22, 0, 0),
                                        Is24Hour = true,
                                        Step = TimeSpan.FromMinutes(15),
                                        Size = 160f,
                                    },
                                ],
                            },
                            new UIText("24-hour clock · dark theme") { Class = "text-xs text-muted text-center" },
                        ],
                    },
                ],
            },
        ],
    };

    // ------------------------------------------------------------------ Helpers

    private static RawPointerEvent MakePointer(RawPointerEventType type, Point pos, PointerButtons changed, PointerButtons pressed)
        => new(type, PointerType.Mouse, 1, pos, changed, pressed, KeyModifiers.None, TimeSpan.FromMilliseconds(16));

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e))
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

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
