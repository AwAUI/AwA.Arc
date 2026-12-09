using System;
using System.Collections.Generic;
using System.Globalization;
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
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class WindowRangeFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";
    private static readonly DateTime s_firstDay = new(2026, 3, 2);
    private static readonly CultureInfo s_culture = CultureInfo.GetCultureInfo("en-US");

    [Fact]
    public void WindowRangeChart_MonotoneCubicTangents_Headroom_AndStandardEasing()
    {
        ReadOnlySpan<double> values = [10, 40, 20, 80, 80, 30];
        double top = WindowRangeChart.TopOf(values);
        Assert.Equal(80.0 / (1.0 - WindowRangeChart.Headroom), top, 6);

        // Peak sits Headroom below chart top; zero sits at bottom
        double peakY = WindowRangeChart.YOf(80.0, top, 10.0, 110.0);
        double zeroY = WindowRangeChart.YOf(0.0, top, 10.0, 110.0);
        Assert.Equal(10.0 + 100.0 * WindowRangeChart.Headroom, peakY, 4);
        Assert.Equal(110.0, zeroY, 4);

        // Fritsch-Carlson monotone tangents: local peak (index 1) and valley (index 2) have 0 slope -> no overshoot
        double[] ys = [100, 20, 80, 10, 10, 90];
        double[] tangents = new double[ys.Length];
        WindowRangeChart.Tangents(ys, h: 10.0, tangents);
        Assert.Equal(0.0, tangents[1], 6);
        Assert.Equal(0.0, tangents[2], 6);
        Assert.Equal(0.0, tangents[3], 6);
        Assert.Equal(0.0, tangents[4], 6);

        // Arc standard cubic-bezier(0.22, 1, 0.36, 1) easing
        Assert.Equal(0.0, WindowRangeChart.EaseStandard(0.0), 6);
        Assert.Equal(1.0, WindowRangeChart.EaseStandard(1.0), 6);
        double mid = WindowRangeChart.EaseStandard(0.5);
        Assert.InRange(mid, 0.94, 0.98);
    }

    [Fact]
    public void WindowRange_DomainSnapping_Limits_AndFormatters()
    {
        using var host = new SpecialTestHost(width: 720f, height: 320f);
        WindowRange? range = null;
        double lastStart = -1, lastEnd = -1;

        var data = SampleSessions();
        int last = data.Length - 1;

        host.Mount(new Div
        {
            Class = "w-full p-6",
            Children =
            [
                new WindowRange
                {
                    Label = "Report range",
                    Data = data,
                    MinSpan = 6,
                    MaxSpan = 90,
                    Start = last - 29,
                    End = last,
                    ChartHeight = 144f,
                    ValueFormatter = FormatDay,
                    SpanFormatter = static span => $"{span + 1:N0} days",
                    Ticks = MonthTicks(last),
                    OnReady = r => range = r,
                    OnValueChanged = (s, e) => { lastStart = s; lastEnd = e; },
                },
            ],
        });

        Assert.NotNull(range);
        Assert.Equal(0.0, range!.DomainMinimum, 6);
        Assert.Equal(last, range.DomainMaximum, 6);
        Assert.Equal(last - 29, range.WindowStart, 6);
        Assert.Equal(last, range.WindowEnd, 6);
        Assert.Equal("30 days", range.SpanReadoutText);
        Assert.Equal(FormatDay(last - 29), range.StartReadoutText);
        Assert.Equal(FormatDay(last), range.EndReadoutText);

        // SetRange respects MinSpan (6)
        range.SetRange(100, 102);
        Assert.Equal(100.0, range.WindowStart, 6);
        Assert.Equal(106.0, range.WindowEnd, 6);
        Assert.Equal(100.0, lastStart, 6);
        Assert.Equal(106.0, lastEnd, 6);
        Assert.Equal("7 days", range.SpanReadoutText);

        // SetRange respects MaxSpan (90)
        range.SetRange(10, 180);
        Assert.Equal(10.0, range.WindowStart, 6);
        Assert.Equal(100.0, range.WindowEnd, 6);

        // Advance clock so glide & odometer roll settle
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, range.StartReadoutRollProgress, 2);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WindowRange_PointerInteractions_Resize_Pan_FlickCoast_Glide_WheelZoom_Morph_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 340f);
        WindowRange? range = null;
        int changedCount = 0;
        int committedCount = 0;

        var data = SampleSessions();
        int last = data.Length - 1;

        host.Mount(new Div
        {
            Class = "w-full p-6",
            Children =
            [
                new WindowRange
                {
                    Label = "Report range",
                    Data = data,
                    Start = 80,
                    End = 120,
                    MinSpan = 10,
                    MaxSpan = 90,
                    ChartHeight = 144f,
                    IsLive = true,
                    ValueFormatter = FormatDay,
                    SpanFormatter = static span => $"{span + 1:N0} days",
                    Ticks = MonthTicks(last),
                    OnReady = r => range = r,
                    OnValueChanged = (_, _) => changedCount++,
                    OnValueCommitted = (_, _) => committedCount++,
                },
            ],
        });

        Assert.NotNull(range);
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaceBefore);
        var track = host.FindBySlot("arc-window-range-track")!;
        var rect = track.GetBoundingClientRect();
        float plotMidY = rect.Top + WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap + 72f;
        float chartLeft = rect.Left + WindowRangeTokens.EdgeWidth;
        float chartW = rect.Width - 2f * WindowRangeTokens.EdgeWidth;
        float XOfDay(double day) => chartLeft + (float)(day / last) * chartW;

        // 1. Drag left edge handle to resize start leftwards (80 -> ~50)
        float startEdgeX = XOfDay(80) - 6f;
        host.PointerDown(new Point(startEdgeX, plotMidY));
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        Assert.Equal(WindowRangeMode.Start, range!.Mode);
        Assert.True(range.StartGripScale > 1.10, $"Expected start grip stretch > 1.10, got {range.StartGripScale}");

        host.PointerMove(new Point(XOfDay(50) - 6f, plotMidY));
        host.AdvanceClock(16);
        Assert.True(range.WindowStart < 60, $"Expected WindowStart < 60 after left edge drag, got {range.WindowStart}");
        Assert.Equal(120.0, range.WindowEnd, 6);

        int commitBeforeRelease = committedCount;
        host.PointerUp(new Point(XOfDay(50) - 6f, plotMidY));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(committedCount > commitBeforeRelease, "Expected ValueCommitted after edge release.");

        // 2. Drag inside window to pan + flick fast to trigger Coast
        double spanBeforePan = range.WindowEnd - range.WindowStart;
        double startBeforePan = range.WindowStart;
        float midWinX = XOfDay((range.WindowStart + range.WindowEnd) * 0.5);
        host.PointerDown(new Point(midWinX, plotMidY));
        host.AdvanceClock(16);
        Assert.Equal(WindowRangeMode.Pan, range.Mode);
        Assert.True(range.PanPress > 0.05, $"Expected PanPress > 0.05 while holding window, got {range.PanPress}");

        // Fast rightward flick samples within 100ms velocity window
        host.PointerMove(new Point(midWinX + 25f, plotMidY));
        host.AdvanceClock(16);
        host.PointerMove(new Point(midWinX + 60f, plotMidY));
        host.AdvanceClock(16);
        host.PointerMove(new Point(midWinX + 100f, plotMidY));
        host.AdvanceClock(16);
        double startAtRelease = range.WindowStart;
        host.PointerUp(new Point(midWinX + 100f, plotMidY));

        Assert.True(range.LastReleaseSpeed > 200.0, $"Expected fast flick speed > 200 px/s, got {range.LastReleaseSpeed}");
        Assert.Equal(WindowRangeMode.Coast, range.Mode);

        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(WindowRangeMode.Idle, range.Mode);
        Assert.True(range.WindowStart > startAtRelease, $"Expected coast to carry window past {startAtRelease}, landed at {range.WindowStart}");
        Assert.Equal(spanBeforePan, range.WindowEnd - range.WindowStart, 4);
        Assert.True(range.WindowStart > startBeforePan);

        // 3. Click outside window to glide toward left
        float outsideLeftX = XOfDay(15);
        host.PointerDown(new Point(outsideLeftX, plotMidY));
        Assert.Equal(WindowRangeMode.Glide, range.Mode);
        host.AdvanceClock(32);
        host.PointerUp(new Point(outsideLeftX, plotMidY));
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.True(range.WindowStart < 25, $"Expected glide toward left to land near 0..25, got {range.WindowStart}");

        // 4. Wheel zoom narrows window (negative DeltaY)
        double spanBeforeZoom = range.WindowEnd - range.WindowStart;
        float centerX = XOfDay((range.WindowStart + range.WindowEnd) * 0.5);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel,
            PointerType.Mouse,
            1,
            new Point(centerX, plotMidY),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            host.Clock.Now,
            wheelDeltaX: 0f,
            wheelDeltaY: 120f)); // RawPointerEvent positive WheelDeltaY -> negative DOM DeltaY (zoom in)
        host.Frame();
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(range.WindowEnd - range.WindowStart < spanBeforeZoom,
            $"Expected wheel zoom-in to narrow span from {spanBeforeZoom}, got {range.WindowEnd - range.WindowStart}");

        // 5. Imperative SetData with same length morphs chart cleanly
        var updated = (double[])data.Clone();
        updated[^1] += 400.0;
        double oldLastShown = range.ShownData[^1];
        range.SetData(updated);
        host.AdvanceClock(32);
        double midMorphShown = range.ShownData[^1];
        Assert.True(midMorphShown > oldLastShown && midMorphShown < updated[^1],
            $"Expected smooth chart morph between {oldLastShown} and {updated[^1]}, got {midMorphShown}");
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Equal(updated[^1], range.ShownData[^1], 1);

        // 6. Zero DOM rebuilds across all interactions and frames!
        var surfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaceAfter);
        Assert.Same(surfaceBefore[0], surfaceAfter[0]);
        Assert.True(changedCount >= 5);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WindowRange_KeyboardThreeHandles_ShiftLargeStep_AndLimitNudge()
    {
        using var host = new SpecialTestHost(width: 720f, height: 320f);
        WindowRange? range = null;
        int committed = 0;

        host.Mount(new Div
        {
            Class = "w-full p-6",
            Children =
            [
                new WindowRange
                {
                    Label = "Latency",
                    Minimum = 0,
                    Maximum = 100,
                    Start = 20,
                    End = 50,
                    Step = 1,
                    LargeStep = 10,
                    MinSpan = 10,
                    OnReady = r => range = r,
                    OnValueCommitted = (_, _) => committed++,
                },
            ],
        });

        Assert.NotNull(range);
        var startHandle = host.FindBySlot("arc-window-range-start")!;
        var windowHandle = host.FindBySlot("arc-window-range-window")!;
        var endHandle = host.FindBySlot("arc-window-range-end")!;

        Assert.Equal("slider", startHandle.GetAttribute("role"));
        Assert.Equal("Latency, start", startHandle.GetAttribute("aria-label"));
        Assert.Equal("Latency, window", windowHandle.GetAttribute("aria-label"));
        Assert.Equal("Latency, end", endHandle.GetAttribute("aria-label"));

        // ArrowRight on start handle moves by Step (1) and starts odometer roll
        startHandle.Focus();
        host.KeyDown(startHandle, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(21.0, range!.WindowStart, 6);
        Assert.Equal(50.0, range.WindowEnd, 6);
        Assert.True(range.StartReadoutRollProgress < 0.9, "Expected odometer readout roll to start on keyboard change.");

        // Shift+ArrowRight on window handle pans both ends by LargeStep (10)
        windowHandle.Focus();
        host.KeyDown(windowHandle, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal(31.0, range.WindowStart, 6);
        Assert.Equal(60.0, range.WindowEnd, 6);

        // End key on end handle jumps to domain max (100)
        endHandle.Focus();
        host.KeyDown(endHandle, PhysicalKey.End, "End");
        Assert.Equal(100.0, range.WindowEnd, 6);

        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.True(committed >= 1);

        // Pressing ArrowRight again at domain max nudges the frame without changing value
        double shownBeforeNudge = range.ShownEnd;
        host.KeyDown(endHandle, PhysicalKey.ArrowRight, "ArrowRight");
        host.AdvanceClock(16);
        Assert.Equal(100.0, range.WindowEnd, 6);
        Assert.True(range.ShownEnd > shownBeforeNudge, $"Expected limit nudge to bump ShownEnd past {shownBeforeNudge}, got {range.ShownEnd}");
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(1000.0, range.ShownEnd, 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WindowRange_ReducedMotion_OffMotion_AndDisabled()
    {
        using var host = new SpecialTestHost(width: 720f, height: 320f);
        WindowRange? reduced = null;
        WindowRange? disabled = null;

        host.Mount(new Div
        {
            Class = "flex w-full flex-col gap-6 p-6",
            Children =
            [
                new WindowRange
                {
                    Minimum = 0,
                    Maximum = 100,
                    Start = 20,
                    End = 50,
                    IsLive = true,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    OnReady = r => reduced = r,
                },
                new WindowRange
                {
                    Minimum = 0,
                    Maximum = 100,
                    Start = 30,
                    End = 60,
                    Disabled = true,
                    OnReady = r => disabled = r,
                },
            ],
        });

        Assert.NotNull(reduced);
        Assert.NotNull(disabled);

        // Reduced motion jumps immediately without spring animation or readout roll
        reduced!.SetRange(40, 80);
        Assert.Equal(400.0, reduced.ShownStart, 2);
        Assert.Equal(800.0, reduced.ShownEnd, 2);
        Assert.Equal(1.0, reduced.StartReadoutRollProgress, 4);

        // Disabled blocks keyboard input
        var disabledStartHandle = host.FindAllBySlot("arc-window-range-start")[1];
        host.KeyDown(disabledStartHandle, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(30.0, disabled!.WindowStart, 6);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WindowRange_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        var sessions = SampleSessions();
        int last = sessions.Length - 1;
        var monthTicks = MonthTicks(last);

        // 1. Default Light state: Official ArcGallery Report card (30d selected, live pulsing dot, month ticks)
        RenderVisualShot(
            Path.Combine(ShotDir, "WindowRange_default.png"),
            width: 820f,
            height: 390f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children = [BuildReportCard(sessions, start: last - 29, end: last, preset: "30", monthTicks, accent: null)],
            },
            interact: (_, clock, runFrames) =>
            {
                // Advance to 0.42s so the live pulse ring is clearly visible at mid-expansion
                for (int i = 0; i < 26; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Light state: Top card mid-pan press (window tint + stretched grips + launch peak inside window)
        //    + Bottom compact card with Cobalt custom Accent & active keyboard focus ring on right edge!
        RenderVisualShot(
            Path.Combine(ShotDir, "WindowRange_interactive.png"),
            width: 820f,
            height: 600f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-5 bg-background p-6",
                Children =
                [
                    BuildReportCard(sessions, start: 85, end: 118, preset: "", monthTicks, accent: null),
                    new Div
                    {
                        Class = "flex w-full flex-col border border-border bg-surface",
                        Style = "max-width:744px;padding:18px;border-radius:20px;gap:12px;",
                        Children =
                        [
                            new UIText("Custom Accent (Cobalt) + Keyboard Focus Ring on End Handle")
                            {
                                Class = "text-xs font-medium text-secondary",
                            },
                            new WindowRange
                            {
                                Label = "Cobalt latency window",
                                Data = sessions,
                                Start = 40,
                                End = 105,
                                MinSpan = 10,
                                ChartHeight = 112f,
                                Accent = Color.FromRgb(0x2E, 0x6F, 0xE8),
                                ValueFormatter = FormatDay,
                                SpanFormatter = static span => $"{span + 1:N0} days",
                                Ticks = monthTicks,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                // Hold pointer inside top window to show pan press tint + stretched grips + pulse
                var tracks = FindAllBySlot(root.RootElement, "arc-window-range-track");
                var r0 = tracks[0].GetBoundingClientRect();
                float chartLeft = r0.Left + WindowRangeTokens.EdgeWidth;
                float chartW = r0.Width - 2f * WindowRangeTokens.EdgeWidth;
                float plotMidY = r0.Top + WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap + 72f;
                float winMidX = chartLeft + (101.5f / last) * chartW;

                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Move, PointerType.Mouse, 1, new Point(winMidX, plotMidY),
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Down, PointerType.Mouse, 1, new Point(winMidX, plotMidY),
                    PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrames();

                // Focus bottom range's end handle via keyboard to show crisp focus ring!
                var endHandles = FindAllBySlot(root.RootElement, "arc-window-range-end");
                endHandles[1].Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, PreventScroll = true });
                runFrames();

                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark theme state: Official Report card (90d selected, dark tokens) + Emerald custom Accent
        RenderVisualShot(
            Path.Combine(ShotDir, "WindowRange_dark.png"),
            width: 820f,
            height: 600f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-5 bg-background p-6",
                Children =
                [
                    BuildReportCard(sessions, start: last - 89, end: last, preset: "90", monthTicks, accent: null),
                    new Div
                    {
                        Class = "flex w-full flex-col border border-border bg-surface",
                        Style = "max-width:744px;padding:18px;border-radius:20px;gap:12px;",
                        Children =
                        [
                            new UIText("Emerald Custom Accent · Live Stream")
                            {
                                Class = "text-xs font-medium text-secondary",
                            },
                            new WindowRange
                            {
                                Label = "Emerald window",
                                Data = sessions,
                                Start = 90,
                                End = 150,
                                MinSpan = 6,
                                ChartHeight = 112f,
                                IsLive = true,
                                Accent = Color.FromRgb(0x10, 0xB9, 0x81),
                                ValueFormatter = FormatDay,
                                SpanFormatter = static span => $"{span + 1:N0} days",
                                Ticks = monthTicks,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 22; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "WindowRange_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "WindowRange_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "WindowRange_dark.png")));
    }

    private static Node BuildReportCard(
        double[] sessions,
        int start,
        int end,
        string preset,
        WindowRangeTick[] ticks,
        Color? accent)
    {
        int length = end - start + 1;
        double total = Sum(sessions, start, end);
        double previous = start - length >= 0 ? Sum(sessions, start - length, start - 1) : 0.0;
        double change = previous > 0.0 ? (total - previous) / previous : 0.0;
        bool up = change >= 0.0;
        string pct = Math.Abs(change).ToString("P1", s_culture).Replace(" ", "", StringComparison.Ordinal);
        string tone = up ? "text-success" : "text-danger";

        var glyph = new AwAUI.UI.Svg(up ? ArcIcons.TrendingUp : ArcIcons.TrendingDown)
        {
            Class = $"size-4 shrink-0 pointer-events-none {tone}",
        };

        return new Div
        {
            Class = "flex w-full flex-col border border-border bg-surface",
            Style = "max-width:744px;padding:20px 18px 18px 18px;border-radius:24px;gap:18px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap:2px;",
                            Children =
                            [
                                new UIText("Sessions") { Class = "text-[13px] text-secondary", Style = "line-height:18.2px;" },
                                new UIText(Math.Round(total).ToString("N0", s_culture))
                                {
                                    Class = "font-medium text-foreground",
                                    Style = "font-size:28px;line-height:30.8px;letter-spacing:-0.84px;font-variant-numeric:tabular-nums;",
                                },
                                new Div
                                {
                                    Class = "flex items-center gap-1",
                                    Style = "height:18.2px;",
                                    Children =
                                    [
                                        glyph,
                                        new UIText((up ? "+" : "−") + pct) { Class = $"text-[13px] font-medium {tone}", Style = "font-variant-numeric:tabular-nums;" },
                                        new UIText($"vs the previous {length:N0} days") { Class = "text-[13px] text-muted" },
                                    ],
                                },
                            ],
                        },
                        new ArcSegmentedControl
                        {
                            Options = [new("7", "7d"), new("30", "30d"), new("90", "90d")],
                            Value = preset,
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new WindowRange
                {
                    Label = "Report range",
                    Data = sessions,
                    Start = start,
                    End = end,
                    MinSpan = 6,
                    ChartHeight = 144f,
                    IsLive = true,
                    Accent = accent,
                    ValueFormatter = FormatDay,
                    SpanFormatter = static span => $"{span + 1:N0} days",
                    Ticks = ticks,
                },
            ],
        };
    }

    private static string FormatDay(double index) => s_firstDay.AddDays(index).ToString("MMM d", s_culture);

    private static WindowRangeTick[] MonthTicks(int last)
    {
        var ticks = new List<WindowRangeTick>();
        for (int i = 1; i <= last; i++)
        {
            var day = s_firstDay.AddDays(i);
            if (day.Day == 1)
            {
                ticks.Add(new WindowRangeTick(i, day.ToString("MMM", s_culture)));
            }
        }
        return ticks.ToArray();
    }

    private static double[] SampleSessions()
    {
        var random = new Random(23);
        var values = new double[182];
        const int launch = 97;
        for (int i = 0; i < values.Length; i++)
        {
            var day = s_firstDay.AddDays(i).DayOfWeek;
            double weekday = day switch
            {
                DayOfWeek.Saturday => 0.7,
                DayOfWeek.Sunday => 0.66,
                DayOfWeek.Monday => 1.04,
                DayOfWeek.Friday => 0.94,
                _ => 1.0,
            };
            double trend = 1500.0 + i * 4.2;
            double lift = i < launch ? 0.0 : 480.0 + 900.0 * Math.Exp(-(i - launch) / 2.2);
            double noise = 1.0 + (random.NextDouble() - 0.5) * 0.12;
            values[i] = Math.Round((trend + lift) * weekday * noise);
        }
        values[^1] = Math.Round(values[^1] * 0.34);
        return values;
    }

    private static double Sum(double[] values, int from, int to)
    {
        double sum = 0.0;
        for (int i = Math.Max(0, from); i <= Math.Min(values.Length - 1, to); i++)
        {
            sum += values[i];
        }
        return sum;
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
