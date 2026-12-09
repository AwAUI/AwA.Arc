using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Motion;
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

/// <summary>
/// 1:1 Fidelity tests for <see cref="ActivityRings"/> verifying exact <c>TKCode.Arc</c> progress &amp; lap math,
/// 90 ms staggered spring choreography with bounce overshoot, velocity-preserving target updates,
/// <c>GoalReached</c> once-per-crossing semantics, assistive <c>Describe()</c>, polar ring hit-testing &amp;
/// hover highlight, Reduced/Off motion compliance, zero per-frame DOM rebuilds, compact week-strip sizing,
/// and 2x Retina real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ActivityRingsFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ProgressOf_AndFraction_MatchOfficialArcSpec()
    {
        Assert.Equal(0.5, ActivityRings.ProgressOf(50, 100), precision: 9);
        Assert.Equal(1.5, ActivityRings.ProgressOf(150, 100), precision: 9);
        Assert.Equal(0.0, ActivityRings.ProgressOf(10, 0), precision: 9);
        Assert.Equal(0.0, ActivityRings.ProgressOf(-5, 100), precision: 9);
        Assert.Equal(0.0, ActivityRings.ProgressOf(double.NaN, 100), precision: 9);
        Assert.Equal(ActivityRings.MaxProgress, ActivityRings.ProgressOf(1000, 100), precision: 9);
        Assert.Equal(1.5, new ActivityRing("Exercise", 45, 30).Progress, precision: 9);

        Assert.Equal(0.4, ActivityRings.Fraction(0.4), precision: 9);
        Assert.Equal(0.3, ActivityRings.Fraction(1.3), precision: 9);
        Assert.Equal(1.0, ActivityRings.Fraction(1.0), precision: 9);
        Assert.Equal(1.0, ActivityRings.Fraction(2.0), precision: 9);
        Assert.Equal(0.0, ActivityRings.Fraction(0.0), precision: 9);
    }

    [Fact]
    public void FirstViewStagger_SpringOvershoot_AndVelocityPreservation_MatchOfficialArc()
    {
        var model = new ActivityRingsModel();
        ActivityRing[] rings =
        [
            new("Move", 520, 520, "kcal"),
            new("Exercise", 30, 30, "min"),
            new("Stand", 12, 12, "hr"),
        ];

        bool needsAnim = model.Sync(
            rings,
            isFullMotion: true,
            TimeSpan.FromMilliseconds(90),
            onGoalReached: null,
            isMountReveal: true,
            out bool changed);

        Assert.True(needsAnim);
        Assert.True(changed);
        Assert.Equal(0.0, model.GetShownProgress()[0], precision: 6);
        Assert.Equal(0.0, model.GetShownProgress()[1], precision: 6);
        Assert.Equal(0.0, model.GetShownProgress()[2], precision: 6);

        var spec = ActivityRingsModel.CreateFillSpring(TimeSpan.FromMilliseconds(900), 0.18);

        // After 64 ms (4 frames), outer ring is filling while ring 1 (90 ms stagger) & ring 2 (180 ms stagger) are still waiting!
        for (int i = 0; i < 4; i++)
        {
            model.Step(0.016, in spec);
        }
        var early = model.GetShownProgress();
        Assert.True(early[0] > 0.02, $"Expected outer ring moving after 64 ms, got {early[0]:F4}");
        Assert.Equal(0.0, early[1], precision: 6);
        Assert.Equal(0.0, early[2], precision: 6);

        // Run ~2.4 s (150 frames): outer ring overshoots 1.0 slightly (bounce = 0.18) and settles cleanly at 1.0
        double peak = 0.0;
        for (int i = 0; i < 150; i++)
        {
            model.Step(0.016, in spec);
            peak = Math.Max(peak, model.GetShownProgress()[0]);
        }
        Assert.True(peak > 1.005, $"Expected spring bounce overshoot > 1.005, got {peak:F4}");
        Assert.Equal(1.0, model.GetShownProgress()[0], precision: 3);
        Assert.Equal(1.0, model.GetShownProgress()[1], precision: 3);
        Assert.Equal(1.0, model.GetShownProgress()[2], precision: 3);

        // Mid-flight target boost preserves velocity (no snap/reset)
        model.Sync(
            [new("Move", 780, 520, "kcal"), rings[1], rings[2]],
            isFullMotion: true,
            TimeSpan.FromMilliseconds(90),
            onGoalReached: null,
            isMountReveal: true,
            out _);

        for (int i = 0; i < 10; i++)
        {
            model.Step(0.016, in spec);
        }
        double velBeforeBoost = model.Tracks[0].Velocity;
        Assert.True(velBeforeBoost > 0.2, $"Expected positive mid-flight velocity, got {velBeforeBoost:F4}");

        model.Sync(
            [new("Move", 1040, 520, "kcal"), rings[1], rings[2]],
            isFullMotion: true,
            TimeSpan.FromMilliseconds(90),
            onGoalReached: null,
            isMountReveal: true,
            out _);
        Assert.Equal(velBeforeBoost, model.Tracks[0].Velocity, precision: 9);
    }

    [Fact]
    public void GoalReached_FiresOnceAfterReveal_AndNeverOnInitialOverflow()
    {
        // Already past goal on initial view -> must NOT fire GoalReached
        var initialModel = new ActivityRingsModel();
        int initialCount = 0;
        initialModel.Sync(
            [new("Move", 900, 520, "kcal")],
            isFullMotion: false,
            TimeSpan.FromMilliseconds(90),
            _ => initialCount++,
            isMountReveal: true,
            out _);
        Assert.Equal(0, initialCount);

        // Interactive host: 500 -> 510 (no fire) -> 530 (fires once + announces) -> 700 (no second fire)
        using var host = new SpecialTestHost(width: 640f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        var reached = new List<string>();
        ActivityRings? ringsComponent = null;
        var moveState = new State<double>(500);

        host.Mount(new GoalHarness(moveState, r => reached.Add(r.Label), c => ringsComponent = c));
        Assert.Empty(reached);
        Assert.NotNull(ringsComponent);
        Assert.Equal("Move: 500 of 520 kcal, 96 percent. Exercise: 22 of 30 min, 73 percent.", ringsComponent!.Describe());

        moveState.Value = 510;
        host.Frame();
        Assert.Empty(reached);

        moveState.Value = 530;
        host.Frame();
        Assert.Equal(["Move"], reached);
        Assert.Equal("Move goal reached", ringsComponent.Announcement);

        moveState.Value = 700;
        host.Frame();
        Assert.Single(reached);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedAndOffMotion_SnapImmediately_WithZeroAnimationLoop()
    {
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new SpecialTestHost(width: 560f, height: 280f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
            ActivityRings? comp = null;

            host.Mount(new ComponentCapture<ActivityRings>(
                new ActivityRings
                {
                    Label = "Today",
                    Rings =
                    [
                        new("Move", 780, 520, "kcal"),
                        new("Exercise", 15, 30, "min"),
                    ],
                },
                c => comp = c));

            Assert.NotNull(comp);
            var shown = comp!.GetShownProgress();
            Assert.Equal(2, shown.Count);
            Assert.Equal(1.5, shown[0], precision: 9);
            Assert.Equal(0.5, shown[1], precision: 9);
            Assert.Equal(0, host.Clock.PendingCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PolarHitTest_HoverHighlight_Replay_AndCompactWeekSizing_WorkWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 340f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        int? lastHovered = null;
        ActivityRings? comp = null;

        host.Mount(new ComponentCapture<ActivityRings>(
            new ActivityRings
            {
                Label = "Today's goals",
                Diameter = 168f,
                RingThickness = 15f,
                RingGap = 3f,
                OnHoveredIndexChanged = idx => lastHovered = idx,
                Rings =
                [
                    new("Move", 460, 520, "kcal"),
                    new("Exercise", 38, 30, "min"),
                    new("Stand", 9, 12, "hr"),
                ],
            },
            c => comp = c));

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, surfacesBefore.Count); // 1 main rings canvas + 3 legend mini rings

        // Advance 20 frames (320 ms) during staggered fill -> zero DOM rebuilds (same DrawingSurfaceElement instances)
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        var surfacesDuring = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesDuring.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesDuring[i]);
        }

        // Polar hit test on outer ring (12 o'clock)
        var canvasEl = host.FindBySlot("arc-activity-rings-canvas")!;
        var rect = canvasEl.GetBoundingClientRect();
        Assert.Equal(168f, rect.Width, precision: 1);
        Assert.Equal(168f, rect.Height, precision: 1);

        // Move pointer onto outer ring top (cx, cy - 76)
        host.MoveTo(new Point(rect.Center.X, rect.Center.Y - 76f));
        host.AdvanceClock(64);
        Assert.Equal(0, lastHovered);
        Assert.Equal(0, comp!.HoveredIndex);

        // Move pointer onto middle ring right (cx + 58, cy)
        host.MoveTo(new Point(rect.Center.X + 58f, rect.Center.Y));
        host.AdvanceClock(64);
        Assert.Equal(1, lastHovered);
        Assert.Equal(1, comp.HoveredIndex);

        // Replay empties rings and re-animates staggered fill
        comp.Replay();
        Assert.Equal(0.0, comp.GetShownProgress()[0], precision: 6);
        host.AdvanceClock(120);
        Assert.True(comp.GetShownProgress()[0] > 0.05);

        // Verify compact Week sizing (Diameter = 48, RingThickness = 5, RingGap = 1.5) is NOT clamped up to 96 px!
        using var compactHost = new SpecialTestHost(width: 320f, height: 120f);
        compactHost.Mount(new ActivityRings
        {
            Label = "Monday",
            Diameter = 48f,
            RingThickness = 5f,
            RingGap = 1.5f,
            IsLegendVisible = false,
            Rings =
            [
                new("Move", 510, 520),
                new("Exercise", 35, 30),
            ],
        });
        var compactCanvas = compactHost.FindBySlot("arc-activity-rings-canvas")!;
        var compactRect = compactCanvas.GetBoundingClientRect();
        Assert.Equal(48f, compactRect.Width, precision: 1);
        Assert.Equal(48f, compactRect.Height, precision: 1);
        Assert.Empty(compactHost.FindAllBySlot("arc-activity-rings-row"));
        Assert.Empty(compactHost.Diagnostics);
    }

    [Fact]
    public void VisualVerification_Renders2xRetinaScreenshots_LightInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        string defaultPath = Path.Combine(ShotDir, "ActivityRings_default.png");
        string interactivePath = Path.Combine(ShotDir, "ActivityRings_interactive.png");
        string darkPath = Path.Combine(ShotDir, "ActivityRings_dark.png");

        // 1. Default Light Theme: Preview + Overflow + Compact Week strip
        CaptureRetinaShot(
            defaultPath,
            width: 820f,
            height: 540f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Off,
            rootNode: BuildDefaultLightScene());

        // 2. Interactive State (Light Theme, Full Motion):
        //    Top: Preview after clicking "Walk to the shop" twice -> Move crosses 100% ("Move closed."),
        //         with hovered Move ring lighting up its luminous bloom & live center telemetry readout!
        //    Bottom: Mid-animation staggered Replay snapshot showing outer ring ahead of middle/inner rings!
        CaptureRetinaShot(
            interactivePath,
            width: 820f,
            height: 540f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Full,
            rootNode: BuildInteractiveScene(),
            interact: (root, clock, runFrames) =>
            {
                // Settle top interactive demo first (~2.2 s)
                for (int i = 0; i < 140; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Click "Walk to the shop" twice (Move 380 -> 470 -> 560 > 520 => "Move closed." + overlap lap!)
                var walkBtn = FindElementByTestId(root, "shot-walk-btn");
                Assert.NotNull(walkBtn);
                ClickElement(root, walkBtn!);
                runFrames();
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                ClickElement(root, walkBtn!);
                runFrames();
                for (int i = 0; i < 120; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Trigger Replay on right-side rings FIRST, then hover left-side outer Move ring while right-side rings are mid-flight!
                var replayBtn = FindElementByTestId(root, "shot-replay-btn");
                Assert.NotNull(replayBtn);
                ClickElement(root, replayBtn!);
                runFrames();

                // Hover the outer Move ring on the left canvas (cx, cy - 76) and advance 256 ms (16 frames):
                // - Left Move ring hover bloom + sibling dimming + live 108% center readout reach full opacity
                // - Right rings are caught mid-flight with 90 ms stagger!
                var canvases = FindAllBySlot(root, "arc-activity-rings-canvas");
                Assert.True(canvases.Count >= 2);
                var topRect = canvases[0].GetBoundingClientRect();
                MovePointer(root, new Point(topRect.Center.X, topRect.Center.Y - 76f));
                runFrames();
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Theme: Luminous Apple-Watch Fitness Rings (Move/Exercise/Stand multi-lap) + Series Overflow + Dark Week Strip
        CaptureRetinaShot(
            darkPath,
            width: 820f,
            height: 540f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            motionLevel: ArcMotionLevel.Off,
            rootNode: BuildDarkThemeScene());

        Assert.True(new FileInfo(defaultPath).Length > 10_000, "Expected non-trivial default PNG.");
        Assert.True(new FileInfo(interactivePath).Length > 10_000, "Expected non-trivial interactive PNG.");
        Assert.True(new FileInfo(darkPath).Length > 10_000, "Expected non-trivial dark PNG.");
    }

    // ------------------------------------------------------------------ Visual Scenes

    private static Node BuildDefaultLightScene() => new Div
    {
        Class = "flex h-full w-full flex-col justify-between p-7 bg-background text-foreground",
        Children =
        [
            new Div
            {
                Class = "flex items-baseline justify-between border-b border-border pb-3",
                Children =
                [
                    new UIText("ActivityRings — Official Preview, Overflow & Week")
                    {
                        Class = "text-base font-semibold text-foreground",
                    },
                    new UIText("Light Theme · 168 px / 15 px / 3 px")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-wrap items-center justify-around gap-8 py-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Children =
                        [
                            new UIText("TODAY'S GOALS") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                            new ActivityRings
                            {
                                Label = "Today's goals",
                                Rings =
                                [
                                    new("Move", 380, 520, "kcal"),
                                    new("Exercise", 22, 30, "min"),
                                    new("Stand", 9, 12, "hr"),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Children =
                        [
                            new UIText("OVERFLOW (152% · 213% · 58%)") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                            new ActivityRings
                            {
                                Label = "A big day",
                                Rings =
                                [
                                    new("Move", 790, 520, "kcal"),
                                    new("Exercise", 64, 30, "min"),
                                    new("Stand", 7, 12, "hr"),
                                ],
                            },
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col items-center gap-3 rounded-2xl border border-border bg-surface p-4",
                Children =
                [
                    new UIText("WEEK AT A GLANCE (48 px · 5 px stroke · 1.5 px gap)") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                    BuildWeekStrip(),
                ],
            },
        ],
    };

    private static Node BuildInteractiveScene() => new InteractiveShotHost();

    private static Node BuildDarkThemeScene()
    {
        Color moveStart = Color.Parse("#FA114F");
        Color moveEnd = Color.Parse("#FF5286");
        Color exStart = Color.Parse("#92E82A");
        Color exEnd = Color.Parse("#D7FF45");
        Color standStart = Color.Parse("#00D8FF");
        Color standEnd = Color.Parse("#44F5FF");

        return new Div
        {
            Class = "flex h-full w-full flex-col justify-between p-7 bg-background text-foreground",
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline justify-between border-b border-border pb-3",
                    Children =
                    [
                        new UIText("ActivityRings — Dark Mode Luminous & Multi-Lap")
                        {
                            Class = "text-base font-semibold text-foreground",
                        },
                        new UIText("Dark Theme · Track 0.24 · Overlap Shadow 0x8C")
                        {
                            Class = "text-xs text-muted",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-around gap-8 py-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center gap-3",
                            Children =
                            [
                                new UIText("FITNESS LUMINOUS PALETTE") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                                new ActivityRings
                                {
                                    Label = "Fitness rings",
                                    Diameter = 176f,
                                    RingThickness = 16f,
                                    RingGap = 3.5f,
                                    Rings =
                                    [
                                        new("Move", 790, 520, "kcal", moveStart) { EndColor = moveEnd },
                                        new("Exercise", 48, 30, "min", exStart) { EndColor = exEnd },
                                        new("Stand", 10, 12, "hr", standStart) { EndColor = standEnd },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center gap-3",
                            Children =
                            [
                                new UIText("DARK SERIES OVERFLOW") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                                new ActivityRings
                                {
                                    Label = "A big day",
                                    Rings =
                                    [
                                        new("Move", 790, 520, "kcal"),
                                        new("Exercise", 64, 30, "min"),
                                        new("Stand", 7, 12, "hr"),
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col items-center gap-3 rounded-2xl border border-border bg-surface p-4",
                    Children =
                    [
                        new UIText("WEEK STRIP — DARK MODE") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                        BuildWeekStrip(),
                    ],
                },
            ],
        };
    }

    private static Node BuildWeekStrip()
    {
        (string ShortName, string FullName, double Move, double Exercise)[] days =
        [
            ("Mon", "Monday", 510, 35),
            ("Tue", "Tuesday", 260, 12),
            ("Wed", "Wednesday", 640, 48),
            ("Thu", "Thursday", 410, 30),
            ("Fri", "Friday", 120, 5),
        ];

        var items = new NodeList(days.Length);
        foreach (var d in days)
        {
            items.Add(new Div
            {
                Class = "flex flex-col items-center gap-1.5 px-4",
                Children =
                [
                    new ActivityRings
                    {
                        Label = d.FullName,
                        Diameter = 48f,
                        RingThickness = 5f,
                        RingGap = 1.5f,
                        IsLegendVisible = false,
                        Rings =
                        [
                            new("Move", d.Move, 520),
                            new("Exercise", d.Exercise, 30),
                        ],
                    },
                    new UIText(d.ShortName) { Class = "text-xs text-muted" },
                ],
            });
        }
        return new Div { Class = "flex items-center justify-center gap-2", Children = items };
    }

    private sealed partial class InteractiveShotHost : Component
    {
        private readonly State<double> _move = new(380);
        private readonly State<double> _exercise = new(22);
        private readonly State<double> _stand = new(9);
        private readonly State<string> _status = new("Keep going.");
        private readonly State<int> _replayToken = new(0);

        protected override Node Build()
        {
            var walkBtn = new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                Rest = new AttributeDictionary { ["data-testid"] = "shot-walk-btn" },
                OnClick = _ =>
                {
                    _move.Update(v => v + 90);
                    _exercise.Update(v => v + 6);
                },
                Children = [new UIText("Walk to the shop")],
            };

            var replayBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                Rest = new AttributeDictionary { ["data-testid"] = "shot-replay-btn" },
                OnClick = _ => _replayToken.Update(v => v + 1),
                Children = [new UIText("Replay")],
            };

            return new Div
            {
                Class = "flex h-full w-full flex-col justify-between p-7 bg-background text-foreground",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-baseline justify-between border-b border-border pb-3",
                        Children =
                        [
                            new UIText("ActivityRings — Interactive Hover, Goal Closed & Mid-Spring Stagger")
                            {
                                Class = "text-base font-semibold text-foreground",
                            },
                            new UIText(_status.Value)
                            {
                                Class = "text-xs font-medium text-accent",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-around gap-8 py-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-4",
                                Children =
                                [
                                    new UIText("HOVERED RING + GOAL CLOSED (108%)") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                                    new ActivityRings
                                    {
                                        Label = "Today's goals",
                                        OnGoalReached = r => _status.Value = $"{r.Label} closed.",
                                        Rings =
                                        [
                                            new("Move", _move.Value, 520, "kcal"),
                                            new("Exercise", _exercise.Value, 30, "min"),
                                            new("Stand", _stand.Value, 12, "hr"),
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex items-center gap-2",
                                        Children = [walkBtn, replayBtn],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center gap-4",
                                Children =
                                [
                                    new UIText("MID-REPLAY 90 MS STAGGER (t = 256 ms)") { Class = "text-[11px] font-semibold tracking-wider text-muted" },
                                    new ActivityRings
                                    {
                                        Label = "Staggered replay",
                                        ReplayToken = _replayToken.Value,
                                        Rings =
                                        [
                                            new("Move", 740, 520, "kcal", Color.Parse("#FA114F")) { EndColor = Color.Parse("#FF5286") },
                                            new("Exercise", 42, 30, "min", Color.Parse("#92E82A")) { EndColor = Color.Parse("#D7FF45") },
                                            new("Stand", 10, 12, "hr", Color.Parse("#00D8FF")) { EndColor = Color.Parse("#44F5FF") },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    new UIText("Left: outer Move ring hovered (bloom + dimmed siblings + live center 108% readout + highlighted legend row). Right: mid-flight 90 ms staggered spring reveal.")
                    {
                        Class = "text-center text-xs text-muted",
                    },
                ],
            };
        }
    }

    private sealed partial class GoalHarness(
        State<double> move,
        Action<ActivityRing> onReached,
        Action<ActivityRings> capture) : Component
    {
        private bool _captured;

        protected override Node Build()
        {
            var rings = new ActivityRings
            {
                Label = "Today",
                OnGoalReached = onReached,
                Rings =
                [
                    new("Move", move.Value, 520, "kcal"),
                    new("Exercise", 22, 30, "min"),
                ],
            };
            if (!_captured)
            {
                _captured = true;
                capture(rings);
            }
            return rings;
        }
    }

    private sealed partial class ComponentCapture<T>(T component, Action<T> capture) : Component
        where T : Component
    {
        protected override Node Build()
        {
            capture(component);
            return component;
        }
    }

    // ------------------------------------------------------------------ Helpers

    private static Element? FindElementByTestId(UIRoot root, string testId)
        => FindFirst(root.RootElement, e => string.Equals(e.GetAttribute("data-testid"), testId, StringComparison.Ordinal));

    private static List<Element> FindAllBySlot(UIRoot root, string slot)
    {
        var list = new List<Element>();
        Collect(root.RootElement, e => string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal), list);
        return list;
    }

    private static Element? FindFirst(Element node, Func<Element, bool> predicate)
    {
        if (predicate(node)) return node;
        for (int i = 0; i < node.Children.Count; i++)
        {
            var found = FindFirst(node.Children[i], predicate);
            if (found is not null) return found;
        }
        return null;
    }

    private static void Collect(Element node, Func<Element, bool> predicate, List<Element> results)
    {
        if (predicate(node)) results.Add(node);
        for (int i = 0; i < node.Children.Count; i++)
        {
            Collect(node.Children[i], predicate, results);
        }
    }

    private static void MovePointer(UIRoot root, Point pt)
    {
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1L, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero));
    }

    private static void ClickElement(UIRoot root, Element el)
    {
        var pt = el.GetBoundingClientRect().Center;
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1L, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero));
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1L, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero));
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1L, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero));
    }

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        ArcMotionLevel motionLevel,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = appearance,
            MotionLevel = motionLevel,
        });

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
