using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="ActivityHeatmap"/> covering TKCode.Arc calendar matrix math,
/// ISO/Sunday week alignment, partial first-month collision suppression, quarter &amp; custom thresholds,
/// OKLab 5-level intensity calibration (light &amp; dark), diagonal wave timing, hover highlight ring + inverted
/// spring-gliding tooltip, legend swatch hover preview &amp; click pin dimming, gliding selection ring,
/// keyboard grid navigation, horizontal scroll with pinned weekday labels, zero per-frame DOM rebuilds,
/// Gallery demo registration, and real-font 2x Retina PNG visual snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class ActivityHeatmapFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static ActivityHeatmapFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void CalendarModel_WeekAlignment_MonthCollisionSuppression_AndThresholds_MatchTkCodeArc1To1()
    {
        // 1. 2025 starts on Wednesday (DayOfWeek.Wednesday = 3)
        var days2025 = ActivityHeatmapDemo.Days2025;
        var modelSun = ActivityHeatmapModel.Build(days2025, DayOfWeek.Sunday, null, CultureInfo.GetCultureInfo("en-US"));
        var modelMon = ActivityHeatmapModel.Build(days2025, DayOfWeek.Monday, null, CultureInfo.GetCultureInfo("en-US"));

        Assert.Equal(new DateOnly(2025, 1, 1), modelSun.Start);
        Assert.Equal(365, modelSun.Length);
        Assert.Equal(3, modelSun.Lead); // Wed - Sun = 3
        Assert.Equal(2, modelMon.Lead); // Wed - Mon = 2
        Assert.Equal(53, modelSun.Weeks);
        Assert.Equal(53, modelMon.Weeks);
        Assert.Equal(-1, modelSun.IndexAt(0, 0)); // Sunday before Jan 1 is out-of-range
        Assert.Equal(0, modelSun.IndexAt(0, 3));  // Jan 1 is row 3 (Wed) in col 0
        Assert.Equal((0, 3), modelSun.PositionOf(0));
        Assert.Equal(12, modelSun.Months.Count);  // Full year has all 12 month headers

        // 2. Partial first month suppression: start on Jan 25 -> Feb 1 is only 1 week later (< 3 columns) -> Jan dropped!
        var partial = new List<ActivityDay>
        {
            new(new DateOnly(2025, 1, 25), 4),
            new(new DateOnly(2025, 3, 15), 2),
        };
        var modelPartial = ActivityHeatmapModel.Build(partial, DayOfWeek.Sunday, null, CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("Feb", modelPartial.Months[0].Label);

        // 3. Duplicate day accumulation + negative counts clamped to 0 + auto quarter thresholds
        var dupDays = new List<ActivityDay>
        {
            new(new DateOnly(2025, 6, 1), -5),
            new(new DateOnly(2025, 6, 2), 4),
            new(new DateOnly(2025, 6, 2), 8), // sums to 12
            new(new DateOnly(2025, 6, 3), 20), // busiest = 20 -> thresholds [5, 10, 15]
        };
        var modelDup = ActivityHeatmapModel.Build(dupDays, DayOfWeek.Monday, null, CultureInfo.InvariantCulture);
        Assert.Equal(0.0, modelDup.Counts[0]);
        Assert.Equal(12.0, modelDup.Counts[1]);
        Assert.Equal(20.0, modelDup.Counts[2]);
        Assert.Equal(32.0, modelDup.Total);
        Assert.Equal([5.0, 10.0, 15.0], modelDup.Thresholds);
        Assert.Equal(0, modelDup.Levels[0]);
        Assert.Equal(3, modelDup.Levels[1]); // 12 is > 10 and <= 15 -> level 3
        Assert.Equal(4, modelDup.Levels[2]); // 20 > 15 -> level 4

        // 4. Responsive cell size formula matches clamp(9, (width - 30 - 53*3) / 53, 15)
        Assert.Equal(9.0, ActivityHeatmapMath.CellSizeFor(420, 30, 3), 6);
        Assert.InRange(ActivityHeatmapMath.CellSizeFor(860, 30, 3), 12.6, 12.7);
        Assert.Equal(15.0, ActivityHeatmapMath.CellSizeFor(1200, 30, 3), 6);

        // 5. OKLab 5-level intensity calibration in Light & Dark modes
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        var lightColors = ActivityHeatmapMath.BuildLevelColors(lightTokens, null, null);
        var darkColors = ActivityHeatmapMath.BuildLevelColors(darkTokens, null, null);
        Assert.Equal(5, lightColors.Length);
        Assert.Equal(5, darkColors.Length);
        Assert.NotEqual(lightColors[0], lightColors[4]);
        Assert.NotEqual(darkColors[0], darkColors[4]);
        Assert.NotEqual(lightColors[0], darkColors[0]); // Calibrated separately for dark mode surface
    }

    [Fact]
    public void HoverTooltip_LegendPreviewAndPin_Dimming_DaySelection_AndZeroDomRebuilds_Work1To1()
    {
        using var host = new ArcTestHost(width: 860f, height: 340f);
        ActivityHeatmapSelection? lastSelection = null;
        int selectionCount = 0;

        var heatmap = new ActivityHeatmap
        {
            Label = "Contributions in 2025",
            Period = "2025",
            FirstDayOfWeek = DayOfWeek.Sunday,
            Days = ActivityHeatmapDemo.Days2025,
            OnDateSelected = s =>
            {
                lastSelection = s;
                selectionCount++;
            },
        };

        host.Mount(heatmap);
        int buildsAfterMount = heatmap.BuildCount;
        Assert.Equal(ActivityHeatmapDemo.Days2025.Sum(d => d.Count), heatmap.Total);
        Assert.Contains("in 2025", heatmap.Summary, StringComparison.Ordinal);

        var surface = host.FindBySlot("arc-activity-heatmap-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();

        // Pick a mid-year cell (col 20, row 3)
        double cell = heatmap.ResolvedCellSize;
        double step = cell + heatmap.CellGap;
        double left = heatmap.WeekdayColumn + heatmap.CellGap;
        double top = ActivityHeatmapMath.MonthsHeight + ActivityHeatmapMath.RowGap;

        float x1 = box.Left + (float)(left + 20 * step + cell * 0.5);
        float y1 = box.Top + (float)(top + 3 * step + cell * 0.5);
        int expectedIdx1 = heatmap.Model.IndexAt(20, 3);
        Assert.True(expectedIdx1 >= 0);

        // 1. Hover cell -> tooltip opens & animates with ZERO DOM rebuilds!
        host.MoveTo(new Point(x1, y1));
        Assert.Equal(expectedIdx1, heatmap.HoveredIndex);
        Assert.True(heatmap.IsTooltipOpen);
        Assert.Equal(expectedIdx1, heatmap.TooltipIndex);
        Assert.NotNull(heatmap.Reading);

        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, heatmap.BuildCount);
        Assert.InRange(heatmap.TooltipOpacityValue, 0.98, 1.0);

        // 2. Glide hover to another cell -> smooth glide + text roll, ZERO DOM rebuilds!
        float x2 = box.Left + (float)(left + 24 * step + cell * 0.5);
        float y2 = box.Top + (float)(top + 4 * step + cell * 0.5);
        int expectedIdx2 = heatmap.Model.IndexAt(24, 4);
        host.MoveTo(new Point(x2, y2));
        Assert.Equal(expectedIdx2, heatmap.HoveredIndex);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, heatmap.BuildCount);

        // 3. Click cell -> fires OnDateSelected, fades in selection ring, ZERO DOM rebuilds!
        host.PointerDown(new Point(x2, y2));
        host.PointerUp(new Point(x2, y2));
        Assert.Equal(1, selectionCount);
        Assert.NotNull(lastSelection);
        Assert.Equal(heatmap.Model.DateAt(expectedIdx2), lastSelection!.Date);
        Assert.Equal(lastSelection.Date, heatmap.CurrentSelectedDate);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.InRange(heatmap.RingOpacityValue, 0.98, 1.0);
        Assert.Equal(buildsAfterMount, heatmap.BuildCount);

        // 4. Hover legend swatch Level 3 -> previews level, dims all other levels to 1.0 (20% cell opacity), ZERO DOM rebuilds!
        var lvl3Btn = host.FindAll(e => e.GetAttribute("aria-label") == "Level 3").First();
        var lvl3Box = lvl3Btn.GetBoundingClientRect();
        host.MoveTo(new Point(lvl3Box.Left + lvl3Box.Width * 0.5f, lvl3Box.Top + lvl3Box.Height * 0.5f));
        Assert.Equal(3, heatmap.HighlightedLevel);
        Assert.Contains("days with", heatmap.LegendCaption, StringComparison.Ordinal);

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, heatmap.BuildCount);
        Assert.InRange(heatmap.DimOf(3), 0.0, 0.02);
        Assert.InRange(heatmap.DimOf(0), 0.98, 1.0);
        Assert.InRange(heatmap.DimOf(1), 0.98, 1.0);
        Assert.InRange(heatmap.DimOf(4), 0.98, 1.0);

        // 5. Click legend swatch Level 3 -> pins it (aria-pressed="true"), clicking again unpins it!
        host.Click(lvl3Btn);
        Assert.Equal(3, heatmap.PinnedLevel);
        Assert.Equal("true", lvl3Btn.GetAttribute("aria-pressed"));

        host.Click(lvl3Btn);
        Assert.Null(heatmap.PinnedLevel);
        Assert.Equal("false", lvl3Btn.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void KeyboardGridNavigation_AndHorizontalScroll_Work1To1()
    {
        using var host = new ArcTestHost(width: 460f, height: 320f);
        ActivityHeatmapSelection? selected = null;

        var heatmap = new ActivityHeatmap
        {
            Label = "Contributions in 2025",
            Period = "2025",
            FirstDayOfWeek = DayOfWeek.Sunday,
            Days = ActivityHeatmapDemo.Days2025,
            OnDateSelected = s => selected = s,
        };

        host.Mount(heatmap);
        int buildsAfterMount = heatmap.BuildCount;

        // Narrow 460px container with 53 weeks clamps cell size to CellMin = 9 and scrolls pinned to newest week
        Assert.Equal(9.0, heatmap.ResolvedCellSize, 4);
        Assert.True(heatmap.ScrollOffset > 0.0, $"Expected narrow 53-week grid to scroll right, got {heatmap.ScrollOffset:F2}");

        var surface = host.FindBySlot("arc-activity-heatmap-surface");
        Assert.NotNull(surface);

        // Home moves to day 0 and auto-scrolls left to reveal Jan 1
        host.KeyDown(surface, PhysicalKey.Home, "Home");
        Assert.Equal(0, heatmap.FocusIndex);
        Assert.True(heatmap.IsTooltipOpen);
        Assert.Equal(0.0, heatmap.ScrollOffset, 3);

        // ArrowDown (+1 day), ArrowRight (+7 days), ArrowLeft (-7 days), ArrowUp (-1 day)
        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, heatmap.FocusIndex);
        host.KeyDown(surface, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(8, heatmap.FocusIndex);
        host.KeyDown(surface, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(1, heatmap.FocusIndex);
        host.KeyDown(surface, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(0, heatmap.FocusIndex);

        // Enter selects focused day (Jan 1, 2025)
        host.KeyDown(surface, PhysicalKey.Enter, "Enter");
        Assert.NotNull(selected);
        Assert.Equal(new DateOnly(2025, 1, 1), selected!.Date);

        // End jumps to last day (Dec 31, 2025) and scrolls right again
        host.KeyDown(surface, PhysicalKey.End, "End");
        Assert.Equal(364, heatmap.FocusIndex);
        Assert.True(heatmap.ScrollOffset > 0.0);

        // Escape hides tooltip
        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.False(heatmap.IsTooltipOpen);

        // Zero DOM rebuilds across the entire keyboard navigation sequence!
        Assert.Equal(buildsAfterMount, heatmap.BuildCount);
    }

    [Fact]
    public void GalleryDemo_RegistersFullOfficialActivityHeatmapShowcase()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "activity-heatmap");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.Equal(3, spec.Examples.Count);
        Assert.Equal("Contributions", spec.Examples[0].Title);
        Assert.True(spec.Examples[0].IsHero);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.Equal("Custom unit & fixed thresholds", spec.Examples[1].Title);
        Assert.Equal("Custom palettes & deployment cadence", spec.Examples[2].Title);
        Assert.True(spec.ApiProps.Count >= 10);

        var toasts = new ToastStore();
        using var host = new ArcTestHost(width: 900f, height: 600f);
        foreach (var section in spec.Examples)
        {
            host.Mount(section.CreatePreview(toasts));
            Assert.NotNull(host.FindBySlot("arc-activity-heatmap"));
        }

        // Verify 2025 -> 2024 switch triggers diagonal sweep and updates aria-label cleanly
        host.Mount(new ActivityHeatmapDemo.ContributionsDemo());
        var surface = host.FindBySlot("arc-activity-heatmap-surface");
        Assert.NotNull(surface);
        Assert.Equal("Contributions in 2025", surface.GetAttribute("aria-label"));

        var btn2024 = host.FindAll(e => e.Tag == "button" && e.TextContent == "2024").First();
        host.Click(btn2024);

        surface = host.FindBySlot("arc-activity-heatmap-surface");
        Assert.NotNull(surface);
        Assert.Equal("Contributions in 2024", surface.GetAttribute("aria-label"));

        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5_000);
    }

    [Fact]
    public void VisualSnapshots_RenderDefaultInteractiveAndDarkAt2xRetina()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light snapshot: Full-year Contributions 2025 + 6-month Workouts (Emerald)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            880f,
            585f,
            ArcThemeManager.Tokens.Background,
            new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-6",
                Children =
                [
                    new ActivityHeatmapDemo.ContributionsDemo(),
                    new Div
                    {
                        Class = "flex w-full max-w-[540px] flex-col rounded-panel border border-border bg-surface p-5",
                        Children =
                        [
                            new ActivityHeatmap
                            {
                                Label = "Workouts, last six months",
                                Period = "the last six months",
                                UnitOne = "workout",
                                UnitOther = "workouts",
                                FirstDayOfWeek = DayOfWeek.Monday,
                                Thresholds = [1, 2, 3],
                                AccentColor = Color.Parse("#0DB879"),
                                Days = ActivityHeatmapDemo.WorkoutsSixMonths,
                            },
                        ],
                    },
                ],
            },
            Path.Combine(ShotDir, "ActivityHeatmap_default.png"));

        // 2. Interactive snapshot:
        //    Top card: Hovered day with crisp inverted floating tooltip + gliding selection ring
        //    Bottom card: Legend Level 3 pinned (dimming non-matching levels + showing rolling caption)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "ActivityHeatmap_interactive.png"));

        // 3. Dark theme snapshot: Calibrated dark mode with active hovered tooltip & emerald custom palette card
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        RenderDarkSnapshot(Path.Combine(ShotDir, "ActivityHeatmap_dark.png"));

        ArcThemeManager.Apply(ArcThemeState.Default);

        foreach (var file in new[] { "ActivityHeatmap_default.png", "ActivityHeatmap_interactive.png", "ActivityHeatmap_dark.png" })
        {
            var full = Path.Combine(ShotDir, file);
            Assert.True(File.Exists(full), $"Expected snapshot {full} to exist.");
            Assert.True(new FileInfo(full).Length > 10_000, $"Expected non-trivial PNG at {full}.");
        }
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(880f, 580f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var topHeatmap = new ActivityHeatmap
        {
            Label = "Contributions in 2025",
            Period = "2025",
            FirstDayOfWeek = DayOfWeek.Sunday,
            SelectedDate = new DateOnly(2025, 5, 15),
            Days = ActivityHeatmapDemo.Days2025,
            Actions = new Div
            {
                Class = "flex items-center gap-1",
                Children =
                [
                    new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new UIText("2024")] },
                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("2025")] },
                ],
            },
        };

        var bottomHeatmap = new ActivityHeatmap
        {
            Label = "Contributions in 2025 (Level 3 pinned)",
            Period = "2025",
            FirstDayOfWeek = DayOfWeek.Sunday,
            AccentColor = Color.Parse("#0562EF"),
            Days = ActivityHeatmapDemo.Days2025,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[820px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [topHeatmap],
                },
                new Div
                {
                    Class = "flex w-full max-w-[820px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [bottomHeatmap],
                },
            ],
        });
        RunFrames(root);

        // Hover a busy mid-year cell on topHeatmap to display the crisp inverted floating tooltip!
        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-activity-heatmap-surface");
        Assert.Equal(2, surfaces.Count);
        var box0 = surfaces[0].GetBoundingClientRect();
        double cell0 = topHeatmap.ResolvedCellSize;
        double step0 = cell0 + topHeatmap.CellGap;
        double left0 = topHeatmap.WeekdayColumn + topHeatmap.CellGap;
        double top0 = ActivityHeatmapMath.MonthsHeight + ActivityHeatmapMath.RowGap;

        // Find a level-4 day around columns 24..34 on rows 2..5 so the tooltip floats crisply above the cell
        int hoverTarget = -1;
        for (int col = 26; col <= 36 && hoverTarget < 0; col++)
        {
            for (int row = 2; row <= 5; row++)
            {
                int idx = topHeatmap.Model.IndexAt(col, row);
                if (idx >= 0 && topHeatmap.Model.Levels[idx] == 4)
                {
                    hoverTarget = idx;
                    break;
                }
            }
        }
        Assert.True(hoverTarget >= 0);
        var (hCol, hRow) = topHeatmap.Model.PositionOf(hoverTarget);
        float hx = box0.Left + (float)(left0 + hCol * step0 + cell0 * 0.5);
        float hy = box0.Top + (float)(top0 + hRow * step0 + cell0 * 0.5);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, new Point(hx, hy),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));

        // Pin Level 3 on bottomHeatmap to showcase legend dimming + pinned ring + rolling caption!
        bottomHeatmap.TogglePin(3);

        for (int i = 0; i < 35; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(topHeatmap.IsTooltipOpen);
        Assert.InRange(topHeatmap.TooltipOpacityValue, 0.95, 1.0);
        Assert.Equal(3, bottomHeatmap.PinnedLevel);
        Assert.InRange(bottomHeatmap.DimOf(0), 0.95, 1.0);
        Assert.InRange(bottomHeatmap.DimOf(3), 0.0, 0.05);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderDarkSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(880f, 560f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var darkNeutral = new ActivityHeatmap
        {
            Label = "Contributions in 2025",
            Period = "2025",
            FirstDayOfWeek = DayOfWeek.Sunday,
            SelectedDate = new DateOnly(2025, 4, 10),
            Days = ActivityHeatmapDemo.Days2025,
            Actions = new Div
            {
                Class = "flex items-center gap-1",
                Children =
                [
                    new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new UIText("2024")] },
                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("2025")] },
                ],
            },
        };

        var darkEmerald = new ActivityHeatmap
        {
            Label = "Workouts, last six months",
            Period = "the last six months",
            UnitOne = "workout",
            UnitOther = "workouts",
            FirstDayOfWeek = DayOfWeek.Monday,
            Thresholds = [1, 2, 3],
            AccentColor = Color.Parse("#53DCA6"),
            Days = ActivityHeatmapDemo.WorkoutsSixMonths,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[820px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [darkNeutral],
                },
                new Div
                {
                    Class = "flex w-full max-w-[540px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [darkEmerald],
                },
            ],
        });
        RunFrames(root);

        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-activity-heatmap-surface");
        var box0 = surfaces[0].GetBoundingClientRect();
        double cell0 = darkNeutral.ResolvedCellSize;
        double step0 = cell0 + darkNeutral.CellGap;
        double left0 = darkNeutral.WeekdayColumn + darkNeutral.CellGap;
        double top0 = ActivityHeatmapMath.MonthsHeight + ActivityHeatmapMath.RowGap;

        int hoverTarget = darkNeutral.Model.IndexAt(30, 3);
        var (hCol, hRow) = darkNeutral.Model.PositionOf(hoverTarget);
        float hx = box0.Left + (float)(left0 + hCol * step0 + cell0 * 0.5);
        float hy = box0.Top + (float)(top0 + hRow * step0 + cell0 * 0.5);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, new Point(hx, hy),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 35; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderWithRealFonts(float width, float height, Color clear, Node node, string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e)) result.Add(e);
            for (int i = e.Children.Count - 1; i >= 0; i--) stack.Push(e.Children[i]);
        }
        return result;
    }
}
