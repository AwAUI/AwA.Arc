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
public sealed class BookingPillFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void BookingPillMath_RowLayout_OpenGrow_GlidingChip_AndDividers_MatchOfficial()
    {
        // Closed resting state: 3 equal segments, chip opacity 0, both dividers opacity 1
        var rest = BookingPillMath.ComputeRowLayout(
            rowWidth: 648, rowHeight: 50, searchWidth: 48, searchHeight: 48,
            openGrow: 0.3, open0: 0, open1: 0, open2: 0, openIndex: -1);
        Assert.Equal(200f, rest.Segment0.Width, 2);
        Assert.Equal(200f, rest.Segment1.Width, 2);
        Assert.Equal(200f, rest.Segment2.Width, 2);
        Assert.Equal(0.0, rest.ChipOpacity, 4);
        Assert.Equal(1.0, rest.Divider0Opacity, 4);
        Assert.Equal(1.0, rest.Divider1Opacity, 4);
        Assert.Equal(600f, rest.SearchRect.Left, 2);

        // Segment 1 (Dates) open at 1.0: weights [1, 1.3, 1] -> sum = 3.3 -> open segment gets 1.3/3.3
        var openDates = BookingPillMath.ComputeRowLayout(
            rowWidth: 660, rowHeight: 50, searchWidth: 100, searchHeight: 48,
            openGrow: 0.3, open0: 0, open1: 1, open2: 0, openIndex: 1);
        double available = 560.0;
        Assert.Equal(available * (1.0 / 3.3), openDates.Segment0.Width, 1);
        Assert.Equal(available * (1.3 / 3.3), openDates.Segment1.Width, 1);
        Assert.Equal(available * (1.0 / 3.3), openDates.Segment2.Width, 1);
        Assert.Equal(openDates.Segment1.Left, openDates.ChipRect.Left, 2);
        Assert.Equal(openDates.Segment1.Width, openDates.ChipRect.Width, 2);
        Assert.Equal(1.0, openDates.ChipOpacity, 4);
        Assert.Equal(0.0, openDates.Divider0Opacity, 4);
        Assert.Equal(0.0, openDates.Divider1Opacity, 4);

        // Mid-glide transition from segment 0 (0.4) to segment 1 (0.6): chip blends left/right smoothly!
        var midGlide = BookingPillMath.ComputeRowLayout(
            rowWidth: 660, rowHeight: 50, searchWidth: 100, searchHeight: 48,
            openGrow: 0.3, open0: 0.4, open1: 0.6, open2: 0.0, openIndex: 1);
        Assert.True(midGlide.ChipRect.Left > midGlide.Segment0.Left);
        Assert.True(midGlide.ChipRect.Left < midGlide.Segment1.Left);
        Assert.Equal(1.0, midGlide.ChipOpacity, 4);
        Assert.Equal(0.4, midGlide.Divider0Opacity, 4); // 1 - max(0.4, 0.6) = 0.4
        Assert.Equal(0.4, midGlide.Divider1Opacity, 4); // 1 - max(0.6, 0.0) = 0.4

        // Panel horizontal anchor alignment: Place=left(0), Dates=center, Guests=right
        Assert.Equal(0.0, BookingPillMath.ComputePanelLeft(720, 340, BookingPillPart.Place), 3);
        Assert.Equal(190.0, BookingPillMath.ComputePanelLeft(720, 340, BookingPillPart.Dates), 3);
        Assert.Equal(380.0, BookingPillMath.ComputePanelLeft(720, 340, BookingPillPart.Guests), 3);
    }

    [Fact]
    public void BookingPillMath_Guests_Dates_AndFormatting_MatchOfficialRules()
    {
        var en = CultureInfo.GetCultureInfo("en-US");

        // Auto-adult rule: adding 1 child when Adults=0 automatically sets Adults=1
        var (a1, c1, i1, ch1) = BookingPillMath.ApplyGuestChange(0, 0, 0, 16, 5, kind: 1, delta: 1);
        Assert.True(ch1);
        Assert.Equal((1, 1, 0), (a1, c1, i1));

        // Last-adult lock: cannot decrement Adults from 1 to 0 while Children > 0
        Assert.False(BookingPillMath.CanChangeGuests(1, 1, 0, 16, 5, kind: 0, delta: -1));
        Assert.False(BookingPillMath.CanChangeGuests(1, 0, 1, 16, 5, kind: 0, delta: -1));
        Assert.True(BookingPillMath.CanChangeGuests(1, 0, 0, 16, 5, kind: 0, delta: -1));

        // Infants cap is independent of MaxGuests
        Assert.True(BookingPillMath.CanChangeGuests(16, 0, 0, 16, 5, kind: 2, delta: 1));
        Assert.False(BookingPillMath.CanChangeGuests(16, 0, 0, 16, 5, kind: 0, delta: 1));
        Assert.False(BookingPillMath.CanChangeGuests(2, 0, 5, 16, 5, kind: 2, delta: 1));

        // Date range two-step state machine
        var min = new DateOnly(2026, 3, 10);
        var past = BookingPillMath.PickDay(new DateOnly(2026, 3, 9), null, null, min);
        Assert.False(past.Accepted);

        var first = BookingPillMath.PickDay(new DateOnly(2026, 3, 14), null, null, min);
        Assert.True(first.Accepted);
        Assert.Equal(new DateOnly(2026, 3, 14), first.CheckIn);
        Assert.Null(first.CheckOut);
        Assert.False(first.AdvanceToGuests);

        var second = BookingPillMath.PickDay(new DateOnly(2026, 3, 18), first.CheckIn, first.CheckOut, min);
        Assert.True(second.Accepted);
        Assert.Equal(new DateOnly(2026, 3, 14), second.CheckIn);
        Assert.Equal(new DateOnly(2026, 3, 18), second.CheckOut);
        Assert.True(second.AdvanceToGuests);

        // Picking on or before check-in restarts range
        var restart = BookingPillMath.PickDay(new DateOnly(2026, 3, 12), first.CheckIn, null, min);
        Assert.Equal(new DateOnly(2026, 3, 12), restart.CheckIn);
        Assert.Null(restart.CheckOut);
        Assert.False(restart.AdvanceToGuests);

        // Exact official summaries
        Assert.Equal("Add dates", BookingPillMath.FormatDatesSummary(null, null, "Add dates", en));
        Assert.Equal("Mar 14 –", BookingPillMath.FormatDatesSummary(new DateOnly(2026, 3, 14), null, "Add dates", en));
        Assert.Equal("Mar 14 – 18", BookingPillMath.FormatDatesSummary(new DateOnly(2026, 3, 14), new DateOnly(2026, 3, 18), "Add dates", en));
        Assert.Equal("Mar 30 – Apr 2", BookingPillMath.FormatDatesSummary(new DateOnly(2026, 3, 30), new DateOnly(2026, 4, 2), "Add dates", en));

        Assert.Equal("Add guests", BookingPillMath.FormatGuestsSummary(0, 0, 0, "Add guests", "{0} guest", "{0} guests", "{0} infant", "{0} infants", en));
        Assert.Equal("1 guest", BookingPillMath.FormatGuestsSummary(1, 0, 0, "Add guests", "{0} guest", "{0} guests", "{0} infant", "{0} infants", en));
        Assert.Equal("3 guests, 1 infant", BookingPillMath.FormatGuestsSummary(2, 1, 1, "Add guests", "{0} guest", "{0} guests", "{0} infant", "{0} infants", en));

        Assert.Equal("Pick the first night", BookingPillMath.FormatStayLine(null, null, "Pick the first night", "Pick the day you leave", "{0} night", "{0} nights", en));
        Assert.Equal("Pick the day you leave", BookingPillMath.FormatStayLine(new DateOnly(2026, 3, 14), null, "Pick the first night", "Pick the day you leave", "{0} night", "{0} nights", en));
        Assert.Equal("4 nights", BookingPillMath.FormatStayLine(new DateOnly(2026, 3, 14), new DateOnly(2026, 3, 18), "Pick the first night", "Pick the day you leave", "{0} night", "{0} nights", en));
    }

    [Fact]
    public void BookingPill_FullFlow_Springs_RollingDigits_AndZeroDomRebuildsDuringAnimation()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        BookingPill? pill = null;
        BookingPillQuery? submitted = null;

        host.Mount(new Div
        {
            Class = "flex w-full justify-center p-8",
            Children =
            [
                new BookingPill
                {
                    MinDate = new DateOnly(2026, 4, 1),
                    OnReady = p => pill = p,
                    OnSearchRequested = q => submitted = q,
                },
            ],
        });

        Assert.NotNull(pill);
        var barSurfaceBefore = host.FindBySlot("arc-booking-pill-bar-canvas")!;
        Assert.IsType<DrawingSurfaceElement>(barSurfaceBefore);
        Assert.Equal(BookingPillPart.None, pill!.CurrentOpenPart);
        Assert.Equal(BookingPillMetrics.SearchSize, pill.CurrentSearchWidth, 1);

        // 1. Open Place segment -> springs animate with ZERO DOM rebuilds across frames
        host.Click(host.FindBySlot("arc-booking-pill-place")!);
        Assert.Equal(BookingPillPart.Place, pill.CurrentOpenPart);
        int buildsAfterOpen = pill.BuildCount;

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterOpen, pill.BuildCount);
        Assert.Same(barSurfaceBefore, host.FindBySlot("arc-booking-pill-bar-canvas"));
        Assert.InRange(pill.Openness(0), 0.95, 1.05);
        Assert.True(pill.CurrentSearchWidth > BookingPillMetrics.SearchSize + 20.0);

        // 2. Pick a place ("Kyoto") -> auto-advances to Dates picker!
        var placeOptions = host.FindAllBySlot("arc-booking-pill-place-option");
        Assert.Equal(6, placeOptions.Count);
        Element? kyotoBtn = null;
        foreach (var opt in placeOptions)
        {
            if (string.Equals(opt.GetAttribute("data-place"), "Kyoto", StringComparison.Ordinal))
            {
                kyotoBtn = opt;
                break;
            }
        }
        Assert.NotNull(kyotoBtn);
        host.Click(kyotoBtn!);
        Assert.Equal("Kyoto", pill.CurrentPlace);
        Assert.Equal(BookingPillPart.Dates, pill.CurrentOpenPart);

        int buildsAfterDatesOpen = pill.BuildCount;
        var monthSurface = host.FindBySlot("arc-booking-pill-month")!;
        Assert.IsType<DrawingSurfaceElement>(monthSurface);

        // Glide animation from Place -> Dates runs with ZERO DOM rebuilds
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterDatesOpen, pill.BuildCount);
        Assert.InRange(pill.Openness(1), 0.95, 1.05);
        Assert.InRange(pill.Openness(0), -0.05, 0.05);

        // 3. Pick CheckIn + hover preview (zero DOM rebuild!) + pick CheckOut -> auto-advances to Guests!
        pill.PickDay(new DateOnly(2026, 4, 14));
        host.AdvanceClock(16); // flush discrete PickDay commit before verifying hover causes zero DOM rebuilds
        Assert.Equal(new DateOnly(2026, 4, 14), pill.CurrentCheckIn);
        Assert.Null(pill.CurrentCheckOut);
        Assert.Equal("Pick the day you leave", pill.StayLine);

        int buildsBeforeHover = pill.BuildCount;
        var mRect = monthSurface.GetBoundingClientRect();
        host.MoveTo(new Point(mRect.Left + mRect.Width * 0.72f, mRect.Top + mRect.Height * 0.55f));
        host.AdvanceClock(16);
        Assert.Equal(buildsBeforeHover, pill.BuildCount);

        pill.PickDay(new DateOnly(2026, 4, 18));
        host.AdvanceClock(16);
        Assert.Equal(new DateOnly(2026, 4, 18), pill.CurrentCheckOut);
        Assert.Equal(BookingPillPart.Guests, pill.CurrentOpenPart);
        Assert.Equal("Apr 14 – 18", pill.DatesSummary);
        Assert.Equal("4 nights", pill.StayLine);

        // 4. Guests picker: click Children '+' when Adults=0 -> auto-adds 1 Adult + rolls odometer counters with ZERO DOM rebuilds!
        var childPlus = host.FindBySlot("arc-booking-pill-guest-plus-1")!;
        host.Click(childPlus);
        Assert.Equal(1, pill.CurrentAdults);
        Assert.Equal(1, pill.CurrentChildren);

        int buildsAfterGuestClick = pill.BuildCount;
        var adultsCounterBefore = host.FindBySlot("arc-booking-pill-guest-count-0")!;
        Assert.IsType<DrawingSurfaceElement>(adultsCounterBefore);

        // Mid-roll check + settle check with zero DOM rebuilds
        host.AdvanceClock(48);
        Assert.Equal(buildsAfterGuestClick, pill.BuildCount);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterGuestClick, pill.BuildCount);
        Assert.Same(adultsCounterBefore, host.FindBySlot("arc-booking-pill-guest-count-0"));
        Assert.Equal(1.0, pill.GuestWheelPosition(0), 2);
        Assert.Equal(1.0, pill.GuestWheelPosition(1), 2);
        Assert.Equal("2 guests", pill.GuestsSummary);

        // 5. Clicking Search closes picker and emits exact BookingPillQuery
        host.Click(host.FindBySlot("arc-booking-pill-search")!);
        Assert.Equal(BookingPillPart.None, pill.CurrentOpenPart);
        Assert.NotNull(submitted);
        Assert.Equal("Kyoto", submitted!.Place);
        Assert.Equal(new DateOnly(2026, 4, 14), submitted.CheckIn);
        Assert.Equal(new DateOnly(2026, 4, 18), submitted.CheckOut);
        Assert.Equal(1, submitted.Adults);
        Assert.Equal(1, submitted.Children);
        Assert.Equal(0, submitted.Infants);

        // Closing spring settles back to resting state with ZERO DOM rebuilds
        int buildsAfterSearch = pill.BuildCount;
        for (int i = 0; i < 80; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterSearch, pill.BuildCount);
        Assert.InRange(pill.Openness(2), -0.05, 0.05);
        Assert.Equal(BookingPillMetrics.SearchSize, pill.CurrentSearchWidth, 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BookingPill_Keyboard_Escape_MonthKeys_OutsideDismiss_AndReducedOffMotion()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        BookingPill? pill = null;

        host.Mount(new Div
        {
            Class = "flex w-full justify-center p-8",
            Children =
            [
                new BookingPill
                {
                    MinDate = new DateOnly(2026, 5, 1),
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    OnReady = p => pill = p,
                },
            ],
        });

        Assert.NotNull(pill);

        // Reduced motion snaps spatial springs immediately without waiting for spring ticks
        host.Click(host.FindBySlot("arc-booking-pill-dates")!);
        Assert.Equal(BookingPillPart.Dates, pill!.CurrentOpenPart);
        Assert.Equal(1.0, pill.Openness(1), 3);
        Assert.True(pill.CurrentSearchWidth > BookingPillMetrics.SearchSize + 20.0);

        // Keyboard navigation in calendar month surface (ArrowRight, ArrowDown, Enter)
        var monthEl = host.FindBySlot("arc-booking-pill-month")!;
        monthEl.Focus();
        var startCursor = pill.CursorDay;
        host.KeyDown(monthEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(startCursor.AddDays(1), pill.CursorDay);
        host.KeyDown(monthEl, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(startCursor.AddDays(8), pill.CursorDay);
        host.KeyDown(monthEl, PhysicalKey.Enter, "Enter");
        Assert.Equal(startCursor.AddDays(8), pill.CurrentCheckIn);

        // Escape dismisses open picker cleanly
        host.KeyDown(monthEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(BookingPillPart.None, pill.CurrentOpenPart);
        Assert.Null(host.FindBySlot("arc-booking-pill-panel"));

        // Outside pointer press on light-dismiss catch layer closes open picker
        host.Click(host.FindBySlot("arc-booking-pill-guests")!);
        Assert.Equal(BookingPillPart.Guests, pill.CurrentOpenPart);
        var dismissLayer = host.FindBySlot("arc-booking-pill-dismiss")!;
        host.PointerDown(new Point(4f, 4f));
        Assert.Equal(BookingPillPart.None, pill.CurrentOpenPart);
        Assert.NotNull(dismissLayer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BookingPill_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        var fixedCheckIn = new DateOnly(2026, 12, 18);
        var fixedCheckOut = new DateOnly(2026, 12, 22);

        // 1. Default Light state: official Preview (empty resting) + official Prefilled (Hobart, Stay, Party, Find rooms)
        RenderVisualShot(
            Path.Combine(ShotDir, "BookingPill_default.png"),
            width: 800f,
            height: 300f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 32px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full max-w-[720px] flex-col items-center gap-2",
                        Children =
                        [
                            new UIText("Preview (resting)") { Class = "text-xs font-medium text-muted self-start pl-3" },
                            new BookingPill(),
                        ],
                    },
                    new Div
                    {
                        Class = "flex w-full max-w-[640px] flex-col items-center gap-2",
                        Children =
                        [
                            new UIText("Prefilled (custom labels & initial trip)") { Class = "text-xs font-medium text-muted self-start pl-3" },
                            new BookingPill
                            {
                                Class = "max-w-[640px]",
                                PlaceLabel = "Destination",
                                DatesLabel = "Stay",
                                GuestsLabel = "Party",
                                SearchText = "Find rooms",
                                Place = "Hobart",
                                CheckIn = fixedCheckIn,
                                CheckOut = fixedCheckOut,
                                Adults = 2,
                                Children = 1,
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light state: morphed expanded pill with gliding raised chip, widened segment, expanded Search button,
        //    AND custom-painted Dates calendar showing live confirmed stay band + Guests picker with rolling counters
        RenderVisualShot(
            Path.Combine(ShotDir, "BookingPill_interactive.png"),
            width: 820f,
            height: 860f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-8",
                Style = "gap: 24px;",
                Children =
                [
                    new Div
                    {
                        Class = "relative w-full max-w-[720px]",
                        Style = "height: 455px;",
                        Children =
                        [
                            new BookingPill
                            {
                                Place = "Kyoto",
                                CheckIn = fixedCheckIn,
                                CheckOut = fixedCheckOut,
                                Adults = 2,
                                Children = 1,
                                MinDate = new DateOnly(2026, 12, 9),
                                OpenPart = BookingPillPart.Dates,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "relative w-full max-w-[720px]",
                        Style = "height: 310px;",
                        Children =
                        [
                            new BookingPill
                            {
                                Place = "Lisbon",
                                CheckIn = fixedCheckIn,
                                CheckOut = fixedCheckOut,
                                Adults = 2,
                                Children = 1,
                                Infants = 1,
                                OpenPart = BookingPillPart.Guests,
                            },
                        ],
                    },
                ],
            });

        // 3. Dark theme state: morphed dark pill with open Place picker + morphed dark pill with open Dates calendar
        RenderVisualShot(
            Path.Combine(ShotDir, "BookingPill_dark.png"),
            width: 820f,
            height: 980f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-8",
                Style = "gap: 24px;",
                Children =
                [
                    new Div
                    {
                        Class = "relative w-full max-w-[720px]",
                        Style = "height: 455px;",
                        Children =
                        [
                            new BookingPill
                            {
                                Place = "Reykjavik",
                                CheckIn = fixedCheckIn,
                                CheckOut = fixedCheckOut,
                                Adults = 2,
                                MinDate = new DateOnly(2026, 12, 9),
                                OpenPart = BookingPillPart.Dates,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "relative w-full max-w-[720px]",
                        Style = "height: 440px;",
                        Children =
                        [
                            new BookingPill
                            {
                                Place = "Lisbon",
                                OpenPart = BookingPillPart.Place,
                            },
                        ],
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "BookingPill_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "BookingPill_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "BookingPill_dark.png")));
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
}
