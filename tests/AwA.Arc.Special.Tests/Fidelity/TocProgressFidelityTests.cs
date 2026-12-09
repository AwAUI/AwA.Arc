using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
public sealed partial class TocProgressFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static (SpecialTestHost Host, TocProgress Toc, ScrollController Scroll) OpenArticle(
        ArcMotionLevel motion = ArcMotionLevel.Off,
        Action<TocProgress>? setup = null,
        float lastSpacer = 360f,
        float hostWidth = 900f,
        float hostHeight = 600f)
    {
        var host = new SpecialTestHost(width: hostWidth, height: hostHeight);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = motion });

        var scroll = new ScrollController();
        TocProgress? toc = null;

        string[] titles = ["Intro", "Setup", "Options", "Usage", "Notes"];
        var articleChildren = new NodeList(titles.Length * 2);
        for (int i = 0; i < titles.Length; i++)
        {
            int level = i == 2 ? 2 : 1;
            var heading = TocProgress.Heading(new Div
            {
                Style = "height: 40px;",
                Children = [new UIText(titles[i])],
            }, titles[i], level);
            articleChildren.Add(heading);
            articleChildren.Add(new Div
            {
                Style = FormattableString.Invariant($"height: {(i == titles.Length - 1 ? lastSpacer : 360f):0}px;"),
            });
        }

        var tocNode = new TocProgress
        {
            Target = scroll,
            DisplayMode = TocProgressDisplayMode.List,
            OnReady = t => toc = t,
        };
        setup?.Invoke(tocNode);

        host.Mount(new Div
        {
            Class = "flex w-full items-start",
            Style = "gap: 16px;",
            Children =
            [
                new Div
                {
                    ScrollController = scroll,
                    Class = "flex-1",
                    Style = "height: 400px; overflow-y: auto; overflow-x: hidden;",
                    Children = [new Div { Class = "flex flex-col", Children = articleChildren }],
                },
                new Div
                {
                    Class = "shrink-0",
                    Style = "width: 220px;",
                    Children = [tocNode],
                },
            ],
        });

        Assert.NotNull(toc);
        return (host, toc!, scroll);
    }

    private static void ScrollToOffset(SpecialTestHost host, ScrollController scroll, double y)
    {
        scroll.JumpTo(0, y);
        host.Frame();
        host.Frame();
    }

    // ---- 1. Pure Math Rules (1:1 TKCode.Arc.Tests) ----

    [Fact]
    public void Locate_FindsLastHeadingAboveReadingLine_AndHandlesEdgeCases()
    {
        double[] tops = [0, 400, 800, 1200];
        var start = TocProgressMath.Locate(tops, 0, 400, 2000, 0.25);
        Assert.Equal(0, start.ActiveIndex);
        Assert.Equal(0.25, start.SectionProgress, 9);
        Assert.Equal(0.0, start.Progress, 9);

        var mid = TocProgressMath.Locate(tops, 350, 400, 2000, 0.25);
        Assert.Equal(1, mid.ActiveIndex);
        Assert.Equal(50.0 / 400.0, mid.SectionProgress, 9);
        Assert.Equal(350.0 / 1600.0, mid.Progress, 9);

        var last = TocProgressMath.Locate(tops, 1150, 400, 2000, 0.25);
        Assert.Equal(3, last.ActiveIndex);
        Assert.Equal(50.0 / 800.0, last.SectionProgress, 9);

        // Before first heading, at end, non-scrollable, empty
        double[] lateTops = [300, 700];
        Assert.Equal(-1, TocProgressMath.Locate(lateTops, 0, 400, 2000, 0.25).ActiveIndex);
        Assert.Equal(new TocProgressPosition(1, 1, 1), TocProgressMath.Locate(lateTops, 1600, 400, 2000, 0.25));
        Assert.Equal(1.0, TocProgressMath.Locate(lateTops, 0, 400, 300, 0.25).Progress, 9);
        Assert.Equal(-1, TocProgressMath.Locate([], 0, 400, 2000, 0.25).ActiveIndex);
    }

    [Fact]
    public void OffsetFor_ReadingLineQuadraticEasing_MinutesLeft_AndWordCount_MatchOfficialRules()
    {
        Assert.Equal(784.0, TocProgressMath.OffsetFor(800, 16, 400, 2000), 9);
        Assert.Equal(0.0, TocProgressMath.OffsetFor(10, 16, 400, 2000), 9);
        Assert.Equal(1600.0, TocProgressMath.OffsetFor(1900, 16, 400, 2000), 9);

        // Last 300px ease down by t^2 to bottom of viewport
        Assert.Equal(100.0, TocProgressMath.ReadingLine(0, 400, 2000, 100), 9);
        Assert.Equal(1400.0, TocProgressMath.ReadingLine(1300, 400, 2000, 100), 9);
        Assert.Equal(1450.0 + 100.0 + 300.0 * 0.25, TocProgressMath.ReadingLine(1450, 400, 2000, 100), 9);
        Assert.Equal(2000.0, TocProgressMath.ReadingLine(1600, 400, 2000, 100), 9);

        double[] tops = [0, 900, 1900];
        double nearEnd = TocProgressMath.ReadingPosition(TocProgressMath.LocateAt(tops, 1599, 400, 2000, 100));
        Assert.True(nearEnd > 2.9);
        Assert.Equal(3.0, TocProgressMath.ReadingPosition(TocProgressMath.LocateAt(tops, 1600, 400, 2000, 100)), 9);

        // Minutes left countdown & word count
        Assert.Equal(6, TocProgressMath.MinutesLeft(0, 10, 6));
        Assert.Equal(6, TocProgressMath.MinutesLeft(1.65, 10, 6));
        Assert.Equal(5, TocProgressMath.MinutesLeft(1.87, 10, 6));
        Assert.Equal(1, TocProgressMath.MinutesLeft(9.99, 10, 6));
        Assert.Equal(0, TocProgressMath.MinutesLeft(10, 10, 6));
        Assert.Equal(4, TocProgressMath.CountWords("  two words\nand three  "));
    }

    // ---- 2. Stepped S-Bend Continuous Rail Geometry ----

    [Fact]
    public void RailEngine_Builds16SegmentCubicSBends_WithExactLanes_Knots_AndWrappedRowSupport()
    {
        var rail = new TocProgressRailEngine();
        TocProgressRowGeometry[] rows =
        [
            new(0, 26, 1),
            new(26, 26, 2),
            new(52, 44, 3), // Wrapped 2-line title!
            new(96, 26, 1),
        ];
        rail.BuildPath(rows);

        Assert.Equal(5.0, TocProgressRailEngine.LaneOf(1), 6);
        Assert.Equal(17.0, TocProgressRailEngine.LaneOf(2), 6);
        Assert.Equal(29.0, TocProgressRailEngine.LaneOf(3), 6);
        Assert.Equal(22.0, TocProgressRailEngine.TextLeftOf(1), 6);
        Assert.Equal(34.0, TocProgressRailEngine.TextLeftOf(2), 6);
        Assert.Equal(46.0, TocProgressRailEngine.TextLeftOf(3), 6);

        // Exact heading points: lane X and vertical centre Y
        Assert.Equal(5f, rail.HeadingPoint(0).X, 2);
        Assert.Equal(13f, rail.HeadingPoint(0).Y, 2);
        Assert.Equal(17f, rail.HeadingPoint(1).X, 2);
        Assert.Equal(39f, rail.HeadingPoint(1).Y, 2);
        Assert.Equal(29f, rail.HeadingPoint(2).X, 2);
        Assert.Equal(74f, rail.HeadingPoint(2).Y, 2); // 52 + 44/2
        Assert.Equal(5f, rail.HeadingPoint(3).X, 2);
        Assert.Equal(109f, rail.HeadingPoint(3).Y, 2); // 96 + 26/2

        // Three level changes => at least 3 * 16 bend segments plus start/end points
        Assert.True(rail.Points.Count > 50);

        // Mid-bend interpolation smoothly transitions X between lanes 1 and 2
        var midBend = rail.MarkerPoint(0.5);
        Assert.InRange(midBend.X, 5f, 17f);
        Assert.InRange(midBend.Y, 13f, 39f);

        // At reading == RowCount, marker reaches end of line (last bottom - 4px padding = 118px)
        Assert.Equal(rail.LineLength, rail.DistanceAt(4.0), 4);
        Assert.Equal(118f, rail.MarkerPoint(4.0).Y, 2);
    }

    // ---- 3. Live Scroll Tracking, States, and Stepped Rail Integration ----

    [Fact]
    public void Scrolling_CollectsHeadings_MovesActiveReadStates_Marker_AndDoneFlag()
    {
        var (host, toc, scroll) = OpenArticle(ArcMotionLevel.Off);
        using var _ = host;

        Assert.Equal(["Intro", "Setup", "Options", "Usage", "Notes"], toc.Sections.Select(s => s.Title));
        Assert.Equal(2, toc.Sections[2].ClampedLevel);
        Assert.Equal(0, toc.CurrentActiveIndex);

        // Verify stepped lane positions on mounted DOM
        Assert.Equal(5f, toc.HeadingPoint(1).X, 1);
        Assert.Equal(17f, toc.HeadingPoint(2).X, 1);
        Assert.Equal(5f, toc.HeadingPoint(3).X, 1);

        var changes = new List<(int Old, int New)>();
        toc.OnActiveIndexChanged = e => changes.Add((e.OldIndex, e.NewIndex));

        ScrollToOffset(host, scroll, 820);
        Assert.Equal(2, toc.CurrentActiveIndex);
        Assert.Equal(2.0 + (820.0 + 100.0 - 800.0) / 400.0, toc.CurrentReading, 3);
        Assert.Equal(TocProgressRowState.Read, toc.GetRowState(0));
        Assert.Equal(TocProgressRowState.Read, toc.GetRowState(1));
        Assert.Equal(TocProgressRowState.Active, toc.GetRowState(2));
        Assert.Equal(TocProgressRowState.Upcoming, toc.GetRowState(3));
        Assert.Contains((0, 2), changes);

        var items = host.FindAllBySlot("arc-toc-progress-item");
        Assert.Equal("current section", items[2].GetAttribute("data-help-text"));
        Assert.Equal("read", items[0].GetAttribute("data-help-text"));
        Assert.Equal("location", items[2].GetAttribute("aria-current"));

        // Marker rides between heading 2 and heading 3
        Assert.True(toc.MarkerPoint.Y > toc.HeadingPoint(2).Y);
        Assert.True(toc.MarkerPoint.Y < toc.HeadingPoint(3).Y);

        // Scroll to bottom => Done
        ScrollToOffset(host, scroll, scroll.ContentSize.Height);
        Assert.Equal(4, toc.CurrentActiveIndex);
        Assert.Equal(1.0, toc.CurrentProgress, 3);
        Assert.Equal("true", host.FindBySlot("arc-toc-progress")!.GetAttribute("data-done"));
        Assert.Equal(toc.LineLength, toc.MarkerDistance, 1);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. ScrollTo, ReadingOffset, Pinning, Spring & Takeover ----

    [Fact]
    public void ScrollTo_JumpsWithOffset_AndPinsShortLastSectionUntilReaderScrolls()
    {
        var (host, toc, scroll) = OpenArticle(ArcMotionLevel.Off, lastSpacer: 100f);
        using var _ = host;

        toc.ScrollTo(3);
        host.Frame();
        Assert.Equal(3 * 400.0 - 16.0, scroll.OffsetY, 1);
        Assert.Equal(3, toc.CurrentActiveIndex);

        // With ReadingOffset, heading lands exactly on reading line => CurrentReading == 1
        toc.ReadingOffset = 40.0;
        toc.ScrollTo(1);
        host.Frame();
        Assert.Equal(400.0 - 40.0, scroll.OffsetY, 1);
        Assert.Equal(1.0, toc.CurrentReading, 2);

        // Short last section cannot reach ReadingOffset => pins at index 4 until reader scrolls
        toc.ScrollTo(4);
        host.Frame();
        Assert.Equal(scroll.MaxOffset.Y, scroll.OffsetY, 1);
        Assert.Equal(4, toc.CurrentActiveIndex);
        Assert.Equal(4.0, toc.CurrentReading, 2);

        ScrollToOffset(host, scroll, scroll.OffsetY - 40.0);
        Assert.True(toc.CurrentReading > 4.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FullMotion_SpringsReadingPosition_GlidesSections_AllowsTakeover_WithZeroDomRebuilds()
    {
        var (host, toc, scroll) = OpenArticle(ArcMotionLevel.Full);
        using var _ = host;

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 2); // rail + header meta

        // Spring follows scroll step smoothly
        Assert.Equal(0.25, toc.CurrentReading, 2);
        ScrollToOffset(host, scroll, 820);
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(toc.CurrentReading, 0.55, 2.05);

        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(2.3, toc.CurrentReading, 1);
        Assert.Equal(2, toc.CurrentActiveIndex);

        // Glide to section 4 traces intermediate sections
        var seen = new List<int>();
        toc.OnActiveIndexChanged = e => seen.Add(e.NewIndex);
        toc.ScrollTo(4);
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(scroll.OffsetY > 820);
        Assert.True(scroll.OffsetY < 4 * 400 - 16);

        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(4, toc.CurrentActiveIndex);
        Assert.Contains(3, seen);

        // Reader takeover interrupts glide
        toc.ScrollTo(0);
        for (int i = 0; i < 4; i++)
        {
            host.AdvanceClock(16);
        }
        ScrollToOffset(host, scroll, 900);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(900.0, scroll.OffsetY, 1);
        Assert.Equal(2, toc.CurrentActiveIndex);

        // Zero DOM rebuilds: exact same DrawingSurfaceElement instances!
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Time Left Countdown, Word Estimate, Finished, and Custom Labels ----

    [Fact]
    public void TimeLeft_CountsDown_EndsOnFinished_EstimatesWords_AndSwitchesToPercentWithLabels()
    {
        var (host, toc, scroll) = OpenArticle(ArcMotionLevel.Off, setup: t => t.ReadingTime = 6.0);
        using var _ = host;

        Assert.Equal("6 min left", toc.DisplayedHeaderText);
        Assert.False(toc.IsFinished);

        ScrollToOffset(host, scroll, 1000);
        Assert.Equal("3 min left", toc.DisplayedHeaderText);

        ScrollToOffset(host, scroll, scroll.ContentSize.Height);
        Assert.True(toc.IsFinished);
        Assert.Equal("Finished", toc.DisplayedHeaderText);

        // Word-count estimation when ReadingTime is NaN (5 one-word headings / 230 wpm)
        var (estHost, estToc, _) = OpenArticle(ArcMotionLevel.Off);
        using var __ = estHost;
        Assert.Equal(5.0 / 230.0, estToc.TotalMinutes, 6);
        Assert.Equal("1 min left", estToc.DisplayedHeaderText);

        // Custom labels & percentage readout
        var (pctHost, pctToc, pctScroll) = OpenArticle(ArcMotionLevel.Off, setup: t =>
        {
            t.Labels = new TocProgressLabels { Title = "Contents", Percent = p => $"{p} pct" };
            t.ShowsTimeLeft = false;
        });
        using var ___ = pctHost;
        ScrollToOffset(pctHost, pctScroll, (pctScroll.ContentSize.Height - pctScroll.ViewportSize.Height) * 0.5);
        Assert.Equal("Contents", pctHost.FindBySlot("arc-toc-progress-title")!.TextContent);
        Assert.Equal("50 pct", pctToc.DisplayedHeaderText);
        Assert.Equal("Contents", pctHost.FindBySlot("arc-toc-progress")!.GetAttribute("aria-label"));
    }

    // ---- 6. Keyboard Navigation & Compact Mode Popup ----

    [Fact]
    public void Keyboard_WalksRows_EnterJumps_AndCompactPopupOpensClosesWithFocusReturn()
    {
        var (host, toc, scroll) = OpenArticle(ArcMotionLevel.Off);
        using var _ = host;

        var rows = host.FindAllBySlot("arc-toc-progress-item");
        Assert.Equal(5, rows.Count);
        Assert.All(rows, r => Assert.Equal(0, r.TabIndex));

        rows[0].Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        host.Frame();
        host.KeyDown(rows[0], PhysicalKey.ArrowDown);
        Assert.Same(rows[1], host.Focused);
        host.KeyDown(rows[1], PhysicalKey.End);
        Assert.Same(rows[4], host.Focused);
        host.KeyDown(rows[4], PhysicalKey.ArrowUp);
        Assert.Same(rows[3], host.Focused);
        host.KeyDown(rows[3], PhysicalKey.Enter);
        Assert.Equal(3 * 400.0 - 16.0, scroll.OffsetY, 1);

        // Compact mode: 40px pill with accessible name, opens 300px popup, Escape closes & restores focus
        var (cHost, cToc, cScroll) = OpenArticle(ArcMotionLevel.Off, setup: t => t.DisplayMode = TocProgressDisplayMode.Compact);
        using var __ = cHost;

        Assert.True(cToc.IsCompact);
        Assert.False(cToc.IsPopupOpen);
        ScrollToOffset(cHost, cScroll, 420);

        var toggle = cHost.FindBySlot("arc-toc-progress-toggle")!;
        int expectedPct = (int)Math.Round(cToc.CurrentProgress * 100.0);
        Assert.Equal($"Contents, Setup, {expectedPct}% read", toggle.GetAttribute("aria-label"));

        cHost.Click(toggle);
        Assert.True(cToc.IsPopupOpen);
        var popup = cHost.FindBySlot("arc-toc-progress-popup");
        Assert.NotNull(popup);
        var popupRows = cHost.FindAllBySlot("arc-toc-progress-item");
        Assert.Equal(5, popupRows.Count);
        Assert.Same(popupRows[1], cHost.Focused);

        // Escape closes popup and returns focus to compact button
        cHost.KeyDown(popupRows[1], PhysicalKey.Escape);
        Assert.False(cToc.IsPopupOpen);
        Assert.Same(toggle, cHost.Focused);

        // Auto mode switches to compact below 640px
        var (autoHost, autoToc, _) = OpenArticle(ArcMotionLevel.Off, setup: t => t.DisplayMode = TocProgressDisplayMode.Auto, hostWidth: 520f);
        using var ___ = autoHost;
        Assert.True(autoToc.IsCompact);
        autoHost.Layout(900f, 600f);
        Assert.False(autoToc.IsCompact);
        Assert.Empty(autoHost.Diagnostics);
    }

    // ---- 7. MANDATORY 2x Retina Visual Verification Shots ----

    [Fact]
    public void VisualShots_RenderDefaultInteractiveAndDarkAt2xRetina()
    {
        Directory.CreateDirectory(ShotDir);

        // Shot 1: Default Light Theme (Official Preview.axaml engineering post + stepped 3-level TocProgress)
        RenderVisualShot(
            Path.Combine(ShotDir, "TocProgress_default.png"),
            width: 760f,
            height: 540f,
            ArcAppearance.Light,
            BuildPreviewScene(out _));

        // Shot 2: Interactive Light Theme (Scrolled mid-article L1->L2->L3 S-bend progress + Compact pill with open 300px popup)
        ScrollController? midScroll = null;
        TocProgress? compactToc = null;
        ScrollController? compactScroll = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "TocProgress_interactive.png"),
            width: 1060f,
            height: 540f,
            ArcAppearance.Light,
            new Div
            {
                Class = "flex w-full h-full items-start bg-background",
                Style = "padding: 28px; gap: 28px;",
                Children =
                [
                    new Div
                    {
                        Class = "min-w-0 flex-1",
                        Children = [BuildPreviewScene(out midScroll, showOuterPadding: false)],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 flex-col items-start",
                        Style = "width: 308px; padding-top: 8px; gap: 12px;",
                        Children =
                        [
                            new UIText("Compact pill + popup")
                            {
                                Class = "text-xs font-medium text-muted",
                            },
                            BuildCompactPopupColumn(out compactToc, out compactScroll),
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Scroll preview article into Level 3 ("Timeouts on mobile") so L1->L2->L3 bends are filled in accent!
                if (midScroll is not null)
                {
                    midScroll.JumpTo(0, 760);
                    runFrames();
                }
                // Scroll compact article to ~42%, let both springs settle, then open the 300px popup!
                if (compactScroll is not null)
                {
                    compactScroll.JumpTo(0, 420);
                    runFrames();
                }
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                if (compactToc is not null)
                {
                    compactToc.ToggleCompactPopup();
                    runFrames();
                }
            });

        // Shot 3: Dark Theme (Engineering post scrolled to Finished + Dark stepped S-bend + Compact pill)
        ScrollController? darkScroll = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "TocProgress_dark.png"),
            width: 760f,
            height: 540f,
            ArcAppearance.Dark,
            BuildPreviewScene(out darkScroll),
            interact: (_, clock, runFrames) =>
            {
                if (darkScroll is not null)
                {
                    // Scroll to bottom so the full S-bend line fills in accent & header shows green Check + "Finished"!
                    darkScroll.JumpTo(0, darkScroll.ContentSize.Height);
                    runFrames();
                    for (int i = 0; i < 55; i++)
                    {
                        clock.Advance(TimeSpan.FromMilliseconds(16));
                        runFrames();
                    }
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "TocProgress_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "TocProgress_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "TocProgress_dark.png")).Length > 5_000);
    }

    private static Node BuildPreviewScene(out ScrollController scroll, bool showOuterPadding = true)
    {
        var sc = new ScrollController();
        scroll = sc;

        var articleBody = new Div
        {
            Class = "flex flex-col",
            Style = "padding: 28px 32px 44px 32px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 8px; margin-bottom: 8px;",
                    Children =
                    [
                        new UIText("How we halved photo upload failures on slow networks")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size: 21px; line-height: 24px; letter-spacing: -0.6px;",
                        },
                        new UIText("Field notes from the mobile team \u00b7 Spring release")
                        {
                            Class = "text-muted",
                            Style = "font-size: 12px; line-height: 16px;",
                        },
                        new Div { Class = "w-full bg-border-subtle", Style = "height: 1px; margin-top: 14px;" },
                    ],
                },
                ShotSection(1, "Why uploads failed",
                    "People share photos from trains, caf\u00e9s and car parks, where the signal comes and goes. One upload in twelve never reached us, and most of those people did not try a second time.",
                    "The failures were not random. They piled up on large pictures, on older phones and in the evening, when the networks in busy cities are at their slowest."),
                ShotSection(1, "Finding the failures",
                    "Our dashboards only counted the uploads that finished, so the first job was to see the ones that did not. We started recording every attempt on the phone itself.",
                    "Within a week we had half a million attempts, enough to split them by network type, file size and the moment the connection gave up."),
                ShotSectionWithCode(2, "Logging each attempt",
                    "Each attempt writes three marks to a small local journal, which is sent with the next successful request instead of through a new channel.",
                    "journal.mark(\"picked\");\nvar sent = await uploader.SendAsync(photo);\njournal.mark(sent ? \"stored\" : \"dropped\");"),
                ShotSection(2, "Where requests stalled",
                    "Almost every failed upload had already sent most of its bytes. The connection dropped near the end, and the whole file started again from zero.",
                    "Picture size mattered far more than the phone. A twelve megabyte photo failed four times as often as a three megabyte one on the same network."),
                ShotSection(3, "Timeouts on mobile",
                    "Our client waited thirty seconds for any reply. On a slow link a large file needs longer than that, so the client gave up on uploads that were still moving.",
                    "Raising the limit helped a little, but it also kept people staring at a spinner for a minute when the network really was gone."),
                ShotSection(1, "Uploading in pieces",
                    "The real fix was to stop treating a photo as one request. If a file travels in small parts, a dropped connection only costs the part in flight."),
                ShotSection(2, "Chunking the file",
                    "Photos now go up in parts of 256 kilobytes. The server keeps the parts it has and answers each request with the next offset it expects.",
                    "Small parts also let the progress bar move steadily, which turned out to matter: people waited longer when they could see the upload moving."),
                ShotSection(2, "Resuming after a drop",
                    "When the connection comes back, the phone asks where it left off and carries on from there. Uploads also survive the app going to the background.",
                    "We keep unfinished uploads for a day. After that the parts are cleaned up and the phone starts fresh."),
                ShotSection(1, "Results",
                    "Failed uploads fell from one in twelve to one in twenty-five, and the slowest tenth of uploads finished forty percent sooner.",
                    "Support tickets about missing photos dropped by more than half in the month after the release."),
                ShotSection(1, "Lessons for next time",
                    "Measure on the device first. Our servers looked healthy the whole time, because the requests that failed never arrived.",
                    "And test on a bad network on purpose. A throttled phone on a desk would have shown us the problem in an afternoon."),
            ],
        };

        var scroller = new Div
        {
            ScrollController = sc,
            Class = "w-full h-full",
            Style = "overflow-y: auto; overflow-x: hidden;",
            Children = [articleBody],
        };

        var articleCard = new Div
        {
            Class = "min-w-0 flex-1 rounded-[24px] border border-border bg-surface overflow-hidden",
            Style = "height: 480px;",
            Children = [scroller],
        };

        var footerHeading = new State<string>("Why uploads failed");
        var toc = new TocProgress
        {
            Target = sc,
            ReadingOffset = 28.0,
            ReadingTime = 5.0,
            DisplayMode = TocProgressDisplayMode.List,
            OnActiveIndexChanged = e =>
            {
                if (e.Entry is { Title: { Length: > 0 } t })
                {
                    footerHeading.Value = t;
                }
            },
        };

        var footer = new Div
        {
            Class = "flex items-center border-t border-border-subtle",
            Style = "padding-top: 12px; gap: 4px;",
            Children =
            [
                new UIText("Reading") { Class = "text-muted", Style = "font-size: 12px;" },
                new ShotReactiveText { Value = footerHeading },
            ],
        };

        var layout = new Div
        {
            Class = showOuterPadding ? "flex w-full items-start bg-background" : "flex w-full items-start",
            Style = showOuterPadding ? "padding: 28px; gap: 20px;" : "gap: 16px;",
            Children =
            [
                articleCard,
                new Div
                {
                    Class = "flex shrink-0 flex-col",
                    Style = "width: 224px; padding-top: 8px; gap: 16px;",
                    Children = [toc, footer],
                },
            ],
        };
        return layout;
    }

    private static Node BuildCompactPopupColumn(out TocProgress tocRefOut, out ScrollController scrollOut)
    {
        var sc = new ScrollController();
        scrollOut = sc;
        string[] headings = ["Before you start", "Day one: the first mix", "What the smell means", "Feeding every day", "Keeping it in the fridge", "Your first loaf", "When things go wrong"];
        int[] levels = [1, 1, 2, 1, 2, 1, 1];
        var items = new NodeList(headings.Length * 2);
        for (int i = 0; i < headings.Length; i++)
        {
            items.Add(TocProgress.Heading(new Div { Style = "height: 36px;", Children = [new UIText(headings[i])] }, headings[i], levels[i]));
            items.Add(new Div { Style = "height: 150px;" });
        }

        // Hidden scroll host providing live article metrics for the compact button + popup
        var hiddenScroller = new Div
        {
            ScrollController = sc,
            Style = "position: absolute; left: -2000px; top: 0; width: 320px; height: 320px; overflow-y: auto;",
            Children = [new Div { Class = "flex flex-col", Children = items }],
        };

        var toc = new TocProgress
        {
            Target = sc,
            DisplayMode = TocProgressDisplayMode.Compact,
            ReadingTime = 4.0,
        };
        tocRefOut = toc;

        return new Div
        {
            Class = "relative flex flex-col items-start",
            Children = [hiddenScroller, toc],
        };
    }

    private static Div ShotSection(int level, string title, params string[] paragraphs)
    {
        var list = new NodeList(paragraphs.Length + 1)
        {
            TocProgress.Heading(new UIText(title)
            {
                Class = "font-medium text-foreground",
                Style = level == 1 ? "font-size: 16px; line-height: 22px;" : level == 2 ? "font-size: 14.5px; line-height: 20px;" : "font-size: 13px; line-height: 18px;",
            }, title, level),
        };
        foreach (string p in paragraphs)
        {
            list.Add(new UIText(p) { Class = "text-secondary", Style = "font-size: 13px; line-height: 21px;" });
        }
        return new Div
        {
            Class = "flex flex-col",
            Style = level == 1 ? "gap: 10px; margin-top: 22px;" : "gap: 10px; margin-top: 16px;",
            Children = list,
        };
    }

    private static Div ShotSectionWithCode(int level, string title, string lead, string code) => new()
    {
        Class = "flex flex-col",
        Style = "gap: 10px; margin-top: 16px;",
        Children =
        [
            TocProgress.Heading(new UIText(title)
            {
                Class = "font-medium text-foreground",
                Style = "font-size: 14.5px; line-height: 20px;",
            }, title, level),
            new UIText(lead) { Class = "text-secondary", Style = "font-size: 13px; line-height: 21px;" },
            new Div
            {
                Class = "rounded-[14px] border border-border-subtle bg-surface-muted",
                Style = "padding: 12px 14px;",
                Children = [new UIText(code) { Class = "font-mono text-foreground", Style = "font-size: 12px; line-height: 18px; white-space: pre;" }],
            },
        ],
    };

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
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = ArcMotionLevel.Full });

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

    private sealed partial class ShotReactiveText : Component
    {
        public required State<string> Value { get; init; }

        protected override Node Build() => new UIText(Value.Value)
        {
            Class = "truncate text-secondary",
            Style = "font-size: 12px; max-width: 170px;",
        };
    }
}
