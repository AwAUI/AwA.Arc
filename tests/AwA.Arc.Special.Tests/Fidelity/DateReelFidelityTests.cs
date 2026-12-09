using System;
using System.Collections.Generic;
using System.Globalization;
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
public sealed class DateReelFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void DateReelMath_MatchesOfficialCylindricalProjectionAndReleasePhysics()
    {
        // Wrap and IndexAt
        Assert.Equal(11, DateReelMath.Wrap(-1, 12));
        Assert.Equal(0, DateReelMath.Wrap(12, 12));
        Assert.Equal(11, DateReelMath.IndexAt(-0.6, 12, loops: true));
        Assert.Equal(0, DateReelMath.IndexAt(-0.6, 12, loops: false));
        Assert.Equal(11, DateReelMath.IndexAt(15.2, 12, loops: false));

        // Shortest-arc PositionFor on looping wheel (11 -> 0 moves +1 to 12; 0 -> 11 moves -1 to -1)
        Assert.Equal(12.0, DateReelMath.PositionFor(11.0, 0, 12, loops: true), 6);
        Assert.Equal(-1.0, DateReelMath.PositionFor(0.0, 11, 12, loops: true), 6);
        Assert.Equal(11.0, DateReelMath.PositionFor(0.0, 11, 12, loops: false), 6);

        // Step & Cylindrical projection
        double step5 = DateReelMath.Step(5);
        Assert.Equal(0.4, step5, 6);

        var center = DateReelMath.Project(0.0, step5, 90.0);
        Assert.True(center.Visible);
        Assert.Equal(0.0, center.Offset, 6);
        Assert.Equal(1.0, center.Scale, 6);
        Assert.Equal(0.0, center.Angle, 6);

        var row1 = DateReelMath.Project(1.0, step5, 90.0);
        Assert.True(row1.Visible);
        Assert.Equal(90.0 * Math.Sin(0.4), row1.Offset, 6);
        Assert.Equal(Math.Cos(0.4), row1.Scale, 6);

        var backHalf = DateReelMath.Project(4.0, step5, 90.0); // 4 * 0.4 = 1.6 > pi/2
        Assert.False(backHalf.Visible);

        // Inverse DeltaAt round-trip
        double inv = DateReelMath.DeltaAt(row1.Offset, step5, 90.0);
        Assert.Equal(1.0, inv, 4);

        // Opacity falloff curve & out-of-range dimming (0.35x)
        Assert.Equal(1.0, DateReelMath.OpacityAt(0.0, 0.85, allowed: true), 6);
        Assert.Equal(0.35, DateReelMath.OpacityAt(0.0, 0.85, allowed: false), 6);
        double edgeOpacity = DateReelMath.OpacityAt(0.8, 0.85, allowed: true);
        Assert.Equal(1.0 - 0.85 * Math.Pow(0.8 / (Math.PI / 2.0), 1.5), edgeOpacity, 6);

        // Flick settle momentum projection (decay 0.995 -> velocity * 0.199s)
        double settledLoop = DateReelMath.Settle(2.0, velocity: 20.0, count: 12, loops: true, decay: 0.995);
        Assert.Equal(6.0, settledLoop, 6); // 2 + 20 * 0.199 = 5.98 -> rounds to 6
        double settledClamped = DateReelMath.Settle(2.0, velocity: -50.0, count: 10, loops: false, decay: 0.995);
        Assert.Equal(0.0, settledClamped, 6);
    }

    [Fact]
    public void DateReel_DragFlick_Tap_Wheel_Keyboard_LeapYear_AndRangeClamp_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 520f, height: 360f);
        DateReel? reel = null;
        DateTime lastPicked = default;
        int changeCount = 0;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-8",
            Children =
            [
                new DateReel
                {
                    Width = 300f,
                    DefaultSelectedDate = new DateTime(2024, 1, 31),
                    MinDate = new DateTime(2020, 1, 1),
                    MaxDate = new DateTime(2030, 12, 31),
                    OnReady = r => reel = r,
                    OnSelectedDateChanged = (_, next) =>
                    {
                        lastPicked = next;
                        changeCount++;
                    },
                },
            ],
        });

        Assert.NotNull(reel);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(3, surfacesBefore.Count);
        Assert.NotNull(host.FindBySlot("arc-date-reel-band"));
        Assert.Equal(31, reel!.DayCount);

        var monthEl = host.FindBySlot("arc-date-reel-column-month")!;
        var dayEl = host.FindBySlot("arc-date-reel-column-day")!;
        var yearEl = host.FindBySlot("arc-date-reel-column-year")!;

        // 1. Leap year clamping: 2024-01-31 -> ArrowDown on Month -> 2024-02-29 (29 days in leap year!)
        host.KeyDown(monthEl, PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2024, 2, 29), reel.CurrentDate);
        Assert.Equal(new DateTime(2024, 2, 29), lastPicked);
        Assert.Equal(29, reel.DayCount);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Leap -> Non-leap clamping: 2024-02-29 -> ArrowDown on Year -> 2025-02-28 (28 days!)
        host.KeyDown(yearEl, PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2025, 2, 28), reel.CurrentDate);
        Assert.Equal(28, reel.DayCount);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. ArrowLeft / ArrowRight moves focus across columns in Order (Month -> Day -> Year)
        monthEl.Focus();
        host.Frame();
        host.KeyDown(monthEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(dayEl, host.Focused);
        host.KeyDown(dayEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(yearEl, host.Focused);
        host.KeyDown(yearEl, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(dayEl, host.Focused);

        // 4. Looping wrap: Day is 28 (of 28), ArrowDown wraps to Day 1
        host.KeyDown(dayEl, PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2025, 2, 1), reel.CurrentDate);

        // 5. PageDown steps by 5 rows (Day 1 -> Day 6), Home -> Day 1, End -> Day 28
        host.KeyDown(dayEl, PhysicalKey.PageDown, "PageDown");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2025, 2, 6), reel.CurrentDate);
        host.KeyDown(dayEl, PhysicalKey.End, "End");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2025, 2, 28), reel.CurrentDate);
        host.KeyDown(dayEl, PhysicalKey.Home, "Home");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(new DateTime(2025, 2, 1), reel.CurrentDate);

        // 6. Vertical inertial drag/flick on Month wheel (drag upward = advance forward multiple months)
        var monthRect = monthEl.GetBoundingClientRect();
        var startPt = new Point(monthRect.Center.X, monthRect.Center.Y + 30f);
        host.PointerDown(startPt);
        host.PointerMove(new Point(startPt.X, startPt.Y - 24f));
        host.PointerMove(new Point(startPt.X, startPt.Y - 60f));
        host.PointerMove(new Point(startPt.X, startPt.Y - 102f));
        host.PointerUp(new Point(startPt.X, startPt.Y - 102f));

        // Mid-animation: wheel should be coasting smoothly toward target
        Assert.True(reel.IsTurning, "Expected Month wheel to coast on spring after inertial flick.");
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.False(reel.IsTurning, "Expected Month wheel spring to settle.");
        Assert.True(reel.CurrentDate.Month > 2, $"Expected flick upward to advance past February, got {reel.CurrentDate:yyyy-MM-dd}.");

        // 7. Tap on row below center of Day wheel advances Day
        var dayRect = dayEl.GetBoundingClientRect();
        int dayBeforeTap = reel.CurrentDate.Day;
        host.ClickAt(new Point(dayRect.Center.X, dayRect.Center.Y + 36f));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(dayBeforeTap + 1, reel.CurrentDate.Day);

        // 8. Rubber-band resistance on Year wheel past MinDate (2020) and spring back
        reel.SetDate(new DateTime(2020, 6, 15), animate: false);
        host.Frame();
        var yearRect = yearEl.GetBoundingClientRect();
        var yStart = new Point(yearRect.Center.X, yearRect.Center.Y);
        host.PointerDown(yStart);
        host.PointerMove(new Point(yStart.X, yStart.Y + 120f)); // drag down past 2020
        Assert.True(reel.YearPosition < 0.0 && reel.YearPosition > -3.0, $"Expected rubber-banded negative YearPosition, got {reel.YearPosition}");
        host.PointerUp(new Point(yStart.X, yStart.Y + 120f));
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Equal(2020, reel.CurrentDate.Year);
        Assert.InRange(reel.YearPosition, -0.01, 0.01);

        // Zero DOM rebuilds throughout every single interaction
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.True(changeCount >= 5);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DateReel_OutOfRangeBounceBack_And_ReducedMotion_Compliance()
    {
        // Out-of-range pick bounces back to MinDate
        using (var host = new SpecialTestHost(width: 480f, height: 320f))
        {
            DateReel? reel = null;
            host.Mount(new DateReel
            {
                DefaultSelectedDate = new DateTime(2026, 3, 14),
                MinDate = new DateTime(2026, 3, 10),
                MaxDate = new DateTime(2026, 5, 20),
                OnReady = r => reel = r,
            });
            var dayEl = host.FindBySlot("arc-date-reel-column-day")!;
            host.KeyDown(dayEl, PhysicalKey.Home, "Home"); // attempts day 1 -> clamped to Mar 10
            for (int i = 0; i < 45; i++) host.AdvanceClock(16);
            Assert.Equal(new DateTime(2026, 3, 10), reel!.CurrentDate);
            Assert.InRange(reel.DayPosition, 8.95, 9.05);
            Assert.Empty(host.Diagnostics);
        }

        // Reduced motion jumps immediately without running spring animation
        using (var host = new SpecialTestHost(width: 480f, height: 320f))
        {
            DateReel? reel = null;
            host.Mount(new DateReel
            {
                DefaultSelectedDate = new DateTime(2026, 3, 14),
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = r => reel = r,
            });
            var monthEl = host.FindBySlot("arc-date-reel-column-month")!;
            host.KeyDown(monthEl, PhysicalKey.ArrowDown, "ArrowDown");
            Assert.Equal(new DateTime(2026, 4, 14), reel!.CurrentDate);
            Assert.False(reel.IsTurning, "Reduced motion must jump directly to target without spring animation.");
            Assert.Equal(3.0, reel.MonthPosition, 4);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DateReel_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview (300px, 5 rows, March 14 2026) + Official Birthday (260px, 3 rows, 21 Jun 1994)
        RenderVisualShot(
            Path.Combine(ShotDir, "DateReel_default.png"),
            width: 720f,
            height: 300f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 64px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 300px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 300f,
                                DefaultSelectedDate = new DateTime(2026, 3, 14),
                            },
                            new UIText("Saturday, March 14, 2026")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 260px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 260f,
                                Order = DateReelOrder.DayMonthYear,
                                UsesFullMonthNames = false,
                                VisibleItemCount = 3,
                                MinDate = new DateTime(1930, 1, 1),
                                MaxDate = new DateTime(2012, 12, 31),
                                DefaultSelectedDate = new DateTime(1994, 6, 21),
                                DayLabel = "Birth day",
                                MonthLabel = "Birth month",
                                YearLabel = "Birth year",
                            },
                            new UIText("Birthday · 1930–2012")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light state:
        //    Left: mid-drag fractional cylinder motion + faded out-of-range days before MinDate (March 14)
        //    Right: keyboard focus-visible ring wrapping the middle row of the Day column
        RenderVisualShot(
            Path.Combine(ShotDir, "DateReel_interactive.png"),
            width: 740f,
            height: 300f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 64px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 300px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 300f,
                                MinDate = new DateTime(2026, 3, 14),
                                MaxDate = new DateTime(2026, 12, 31),
                                DefaultSelectedDate = new DateTime(2026, 3, 14),
                            },
                            new UIText("Mid-drag motion & out-of-range fade")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 300px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 300f,
                                DefaultSelectedDate = new DateTime(2026, 3, 14),
                            },
                            new UIText("Keyboard focus ring (Day spinner)")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var reels = FindAllBySlot(root.RootElement, "arc-date-reel");
                Assert.Equal(2, reels.Count);

                // Left reel: hold Month column mid-drag by ~18px so rows sit between slots on the 3D drum
                var leftMonth = FindAllBySlot(reels[0], "arc-date-reel-column-month")[0];
                var mr = leftMonth.GetBoundingClientRect();
                var p0 = new Point(mr.Center.X, mr.Center.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p0, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p0, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(p0.X, p0.Y - 19f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                // Right reel: focus Month then ArrowRight to Day so keyboard focus-visible ring paints crisply
                var rightMonth = FindAllBySlot(reels[1], "arc-date-reel-column-month")[0];
                rightMonth.Focus();
                runFrame();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(64), "ArrowRight"));
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(80), "ArrowRight"));
                runFrame();
                clock.Advance(TimeSpan.FromMilliseconds(16));
                runFrame();
            });

        // 3. Dark theme state: Official Preview (5 rows) + YearMonthDay 7-row leap year reel
        RenderVisualShot(
            Path.Combine(ShotDir, "DateReel_dark.png"),
            width: 740f,
            height: 360f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 64px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 300px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 300f,
                                DefaultSelectedDate = new DateTime(2026, 3, 14),
                            },
                            new UIText("Saturday, March 14, 2026")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Style = "width: 300px;",
                        Children =
                        [
                            new DateReel
                            {
                                Width = 300f,
                                Order = DateReelOrder.YearMonthDay,
                                VisibleItemCount = 7,
                                DefaultSelectedDate = new DateTime(2024, 2, 29),
                            },
                            new UIText("YearMonthDay · 7 rows · Leap Day")
                            {
                                Class = "text-xs text-muted text-center",
                            },
                        ],
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "DateReel_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DateReel_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DateReel_dark.png")));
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
