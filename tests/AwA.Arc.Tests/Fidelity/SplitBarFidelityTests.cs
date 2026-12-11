using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="SplitBar"/> against official
/// <c>TKCode.Arc/Charts/SplitBar</c>: OKLab color-mix fills, 3px trailing caps, 2px inner gaps,
/// exact +4.5% / label-fit hover widening physics on damped-harmonic springs, collision-avoided outside
/// label lane with S-curve cubic Bezier leaders, 3-line crossfading odometer readout, interactive legend
/// toggling with last-visible refusal shake, full keyboard navigation, Reduced/Off motion compliance,
/// Light/Dark OKLCH theme rendering, Gallery registration, and ZERO per-frame DOM rebuilds.
/// </summary>
[Collection("ArcTheme")]
public sealed class SplitBarFidelityTests
{
    static SplitBarFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Shares_Remainder_Formatting_And_OklabColorMix_MatchTkCodeArc1To1()
    {
        // 1. Exact OKLab color-mix verification matching TKCode.Arc SplitBarTests.Fills_Mix_The_Series_Color_Into_The_Surface_Like_Arc
        var darkSurface = Color.FromRgba(0x19, 0x19, 0x19, 255);
        var orange = Color.FromRgba(0xE6, 0x6E, 0x00, 255);
        var teal = Color.FromRgba(0x00, 0x9E, 0x84, 255);
        var purple = Color.FromRgba(0x9C, 0x37, 0xBE, 255);
        var white = Color.FromRgba(255, 255, 255, 255);

        AssertColorNear(SplitBarColors.Mix(orange, darkSurface, 0.42), 105, 61, 4);
        AssertColorNear(SplitBarColors.Mix(teal, white, 0.42), 128, 216, 201);
        AssertColorNear(SplitBarColors.Mix(purple, darkSurface, 0.62), 103, 48, 123);

        // 2. Basic proportional shares
        using (var host = new ArcTestHost(width: 600f, height: 260f))
        {
            var bar = new SplitBar
            {
                Width = 480f,
                Title = "Budget",
                Segments =
                [
                    new("rent", "Rent", 60),
                    new("food", "Food", 30),
                    new("fun", "Fun", 10),
                ],
            };
            host.Mount(bar);

            Assert.Equal(3, bar.Shares.Count);
            Assert.Equal(0.6, bar.Shares[0], 6);
            Assert.Equal(0.3, bar.Shares[1], 6);
            Assert.Equal(0.1, bar.Shares[2], 6);
            Assert.Equal(0.0, bar.RemainderShare, 6);
            Assert.Equal(100.0, bar.VisibleSum, 6);

            var legend = host.FindAllBySlot("arc-split-bar-legend-item");
            Assert.Equal(3, legend.Count);
            Assert.Contains("60.0%", legend[0].TextContent, StringComparison.Ordinal);
            Assert.Contains("30.0%", legend[1].TextContent, StringComparison.Ordinal);
            Assert.Contains("10.0%", legend[2].TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Larger Total leaves empty remainder, adds non-interactive remainder legend item, and shows "of 200 GB"
        using (var host = new ArcTestHost(width: 600f, height: 260f))
        {
            var bar = new SplitBar
            {
                Width = 480f,
                Title = "Storage",
                Total = 200,
                ValueSuffix = " GB",
                RemainderLabel = "Remaining",
                Segments =
                [
                    new("photos", "Photos", 50),
                    new("apps", "Apps", 25),
                ],
            };
            host.Mount(bar);

            Assert.Equal(0.25, bar.Shares[0], 6);
            Assert.Equal(0.125, bar.Shares[1], 6);
            Assert.Equal(0.625, bar.RemainderShare, 6);
            Assert.Contains("of 200 GB", bar.ReadoutText, StringComparison.Ordinal);
            Assert.Contains("of 200 GB", host.FindBySlot("arc-split-bar-header")!.TextContent, StringComparison.Ordinal);

            var remainder = host.FindBySlot("arc-split-bar-remainder");
            Assert.NotNull(remainder);
            Assert.Contains("Remaining", remainder!.TextContent, StringComparison.Ordinal);
            Assert.Contains("62.5%", remainder.TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }

        // 4. ShowsPercent = false renders formatted values in legend with Prefix/Decimals/Suffix
        using (var host = new ArcTestHost(width: 600f, height: 260f))
        {
            var bar = new SplitBar
            {
                Width = 480f,
                ValuePrefix = "$",
                ValueDecimals = 1,
                ShowsPercent = false,
                Segments =
                [
                    new("a", "Cloud", 125.5),
                    new("b", "CDN", 74.5),
                ],
            };
            host.Mount(bar);

            var legend = host.FindAllBySlot("arc-split-bar-legend-item");
            Assert.Contains("$125.5", legend[0].TextContent, StringComparison.Ordinal);
            Assert.Contains("$74.5", legend[1].TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void HoverWideningPhysics_SpringDynamics_TrackGeometry_And_ZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 280f);
        var bar = new SplitBar
        {
            Width = 480f,
            Title = "Mix",
            Segments =
            [
                new("a", "Alpha", 50),
                new("b", "Beta", 30),
                new("c", "Gamma", 20),
            ],
        };
        host.Mount(bar);

        // Verify 2px gap between adjacent segment rectangles
        var rects = bar.GetSegmentRects();
        Assert.Equal(3, rects.Count);
        Assert.Equal(2f, rects[1].Left - rects[0].Right, 2);
        Assert.Equal(2f, rects[2].Left - rects[1].Right, 2);

        int buildsAfterMount = bar.BuildCount;
        int paintsBefore = bar.PaintCount;

        // Highlight Beta (30%): must widen by +4.5% -> 0.345, siblings give way proportionally
        bar.SetHighlightedIndex(1);
        Assert.Equal(1, bar.CurrentHighlightedIndex);
        Assert.Equal(0.345, bar.GetTargetShare(1), 6);
        double rest = (1.0 - 0.345) / 0.7;
        Assert.Equal(0.5 * rest, bar.GetTargetShare(0), 6);
        Assert.Equal(0.2 * rest, bar.GetTargetShare(2), 6);
        Assert.Equal(1.0, bar.GetTargetShare(0) + bar.GetTargetShare(1) + bar.GetTargetShare(2), 6);

        // True base shares remain unchanged
        Assert.Equal(0.5, bar.Shares[0], 6);
        Assert.Equal(0.3, bar.Shares[1], 6);
        Assert.Equal(0.2, bar.Shares[2], 6);

        // Advance clock 200ms in 16ms frames -> spring must be ~75%-92% of the way to 0.345 with ZERO DOM rebuilds!
        Assert.True(bar.IsAnimating);
        for (int f = 0; f < 12; f++)
        {
            host.AdvanceClock(16.6);
        }
        double midShare = bar.CurrentShares[1];
        double progress = (midShare - 0.30) / 0.045;
        Assert.InRange(progress, 0.70, 0.96);
        Assert.Equal(buildsAfterMount, bar.BuildCount);
        Assert.True(bar.PaintCount > paintsBefore, "DrawingSurface must repaint on animation ticks.");

        // Advance to settle (~450ms total): spring settles cleanly and clock stops!
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16.6);
        }
        Assert.Equal(0.345, bar.CurrentShares[1], 3);
        Assert.False(bar.IsAnimating, "Animation clock must stop immediately after settling.");
        Assert.Equal(buildsAfterMount, bar.BuildCount);

        // Clear highlight via pointer leave / SetHighlightedIndex(-1): returns to 0.30 with ZERO DOM rebuilds
        bar.SetHighlightedIndex(-1);
        for (int f = 0; f < 50; f++)
        {
            host.AdvanceClock(16.6);
        }
        Assert.Equal(0.30, bar.CurrentShares[1], 3);
        Assert.False(bar.IsAnimating);
        Assert.Equal(buildsAfterMount, bar.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SmallSegment_WidensToFitLabel_OutsideLaneAvoidsCollisions_And_CollapsesWhenHidden()
    {
        using var host = new ArcTestHost(width: 640f, height: 300f);
        var bar = new SplitBar
        {
            Width = 480f,
            Title = "Narrow shares",
            Segments =
            [
                new("main", "Main", 94),
                new("one", "One", 2),
                new("two", "Two", 2),
                new("three", "Three", 2),
            ],
        };
        host.Mount(bar);

        // Main fits inside; the three 2% slivers move to the outside lane
        Assert.Equal(SplitBarLabelMode.Full, bar.GetLabelMode("main"));
        Assert.Equal(SplitBarLabelMode.Lane, bar.GetLabelMode("one"));
        Assert.Equal(SplitBarLabelMode.Lane, bar.GetLabelMode("two"));
        Assert.Equal(SplitBarLabelMode.Lane, bar.GetLabelMode("three"));
        Assert.Equal(40.0, bar.LaneHeight, 1);

        // Verify 3-pass collision avoidance: all lane labels stay inside [0, width - 4] and never overlap
        for (int i = 1; i <= 3; i++)
        {
            double x = bar.GetLaneX(i);
            double w = bar.GetLaneWidth(i);
            Assert.True(x >= -0.5, $"Lane label {i} left edge out of bounds: {x}");
            Assert.True(x + w <= 480.0 - 4.0 + 1.5, $"Lane label {i} right edge out of bounds: {x + w}");
            if (i > 1)
            {
                double prevRight = bar.GetLaneX(i - 1) + bar.GetLaneWidth(i - 1);
                Assert.True(x >= prevRight + 3.0, $"Lane label {i} overlaps previous label: {x} vs {prevRight}");
            }
        }

        // Highlighting a 2% sliver widens it MORE than +4.5% so its own label fits inside!
        bar.SetHighlightedIndex(3);
        Assert.True(bar.GetTargetShare(3) > 0.02 + 0.045, $"Expected narrow sliver to widen past +4.5%, got {bar.GetTargetShare(3)}");
        bar.SetHighlightedIndex(-1);

        // Hiding all 3 narrow slivers collapses the lane smoothly back to 0!
        int buildsBefore = bar.BuildCount;
        Assert.True(bar.ToggleSegment("one"));
        Assert.True(bar.ToggleSegment("two"));
        Assert.True(bar.ToggleSegment("three"));
        for (int f = 0; f < 60; f++)
        {
            host.AdvanceClock(16.6);
        }
        Assert.Equal(0.0, bar.LaneHeight, 1);
        Assert.False(bar.IsAnimating);
        Assert.Equal(buildsBefore, bar.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DatasetUpdate_SpringsShares_And_RemovedSegmentShrinksOutInPlace()
    {
        using var host = new ArcTestHost(width: 600f, height: 260f);
        var segsState = new State<IReadOnlyList<SplitBarSegment>>(
        [
            new SplitBarSegment("a", "Alpha", 50),
            new SplitBarSegment("b", "Beta", 50),
        ]);
        SplitBar? barRef = null;

        host.Mount(() =>
        {
            var node = new SplitBar
            {
                Width = 480f,
                Title = "Dynamic",
                Segments = segsState.Value,
            };
            barRef ??= node;
            return node;
        });

        Assert.NotNull(barRef);
        Assert.Equal(0.5, barRef!.CurrentShares[0], 4);

        // Update values: Alpha 50->150 (0.5 -> 0.75)
        segsState.Value =
        [
            new SplitBarSegment("a", "Alpha", 150),
            new SplitBarSegment("b", "Beta", 50),
        ];
        host.Frame();

        Assert.Equal(0.75, barRef.Shares[0], 6);
        // Mid-flight at ~100ms
        for (int f = 0; f < 6; f++) host.AdvanceClock(16.6);
        Assert.InRange(barRef.CurrentShares[0], 0.55, 0.74);

        // Settle
        for (int f = 0; f < 45; f++) host.AdvanceClock(16.6);
        Assert.Equal(0.75, barRef.CurrentShares[0], 3);
        Assert.False(barRef.IsAnimating);

        // Remove Beta: slot stays as shrinking leaving slot, then prunes on settle!
        segsState.Value = [new SplitBarSegment("a", "Alpha", 150)];
        host.Frame();
        Assert.Equal(2, barRef.ActiveSlotCount);
        Assert.Single(barRef.Shares);
        Assert.Equal(1.0, barRef.Shares[0], 6);

        for (int f = 0; f < 60; f++) host.AdvanceClock(16.6);
        Assert.Equal(1, barRef.ActiveSlotCount);
        Assert.False(barRef.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LegendToggle_RecalculatesShares_And_LastVisibleSegmentRefusesWithShake()
    {
        using var host = new ArcTestHost(width: 640f, height: 280f);
        var events = new List<(string Id, bool Hidden)>();
        var bar = new SplitBar
        {
            Width = 480f,
            Title = "Traffic",
            Segments =
            [
                new("a", "Alpha", 50),
                new("b", "Beta", 30),
                new("c", "Gamma", 20),
            ],
            OnHiddenChanged = (seg, hidden) => events.Add((seg.Id, hidden)),
        };
        host.Mount(bar);

        int buildsAfterMount = bar.BuildCount;
        var legend = host.FindAllBySlot("arc-split-bar-legend-item");
        Assert.Equal(3, legend.Count);

        // Click Beta to hide
        host.Click(legend[1]);
        Assert.True(bar.IsSegmentHidden("b"));
        Assert.Equal(50.0 / 70.0, bar.Shares[0], 6);
        Assert.Equal(0.0, bar.Shares[1], 6);
        Assert.Equal(20.0 / 70.0, bar.Shares[2], 6);
        Assert.Equal(70.0, bar.VisibleSum, 6);
        Assert.Equal("Beta hidden.", bar.LastAnnouncement);
        Assert.Single(events);
        Assert.Equal(("b", true), events[0]);

        legend = host.FindAllBySlot("arc-split-bar-legend-item");
        Assert.Equal("false", legend[1].GetAttribute("aria-pressed"));
        Assert.Contains("Off", legend[1].TextContent, StringComparison.Ordinal);

        // Hide Gamma too -> only Alpha remains visible
        host.Click(legend[2]);
        Assert.True(bar.IsSegmentHidden("c"));
        Assert.Equal(1.0, bar.Shares[0], 6);
        for (int f = 0; f < 50; f++) host.AdvanceClock(16.6);

        // Attempt to hide Alpha (last visible segment) -> REFUSED with refusal shake!
        legend = host.FindAllBySlot("arc-split-bar-legend-item");
        host.Click(legend[0]);
        Assert.False(bar.IsSegmentHidden("a"));
        Assert.Equal("Alpha is the only share shown, so it stays on.", bar.LastAnnouncement);
        Assert.True(bar.IsAnimating);

        // Mid-shake (~96ms): horizontal shake offset must be non-zero
        double maxShake = 0.0;
        for (int f = 0; f < 10; f++)
        {
            host.AdvanceClock(16.6);
            maxShake = Math.Max(maxShake, Math.Abs(bar.GetLegendShakeOffset("a")));
        }
        Assert.True(maxShake > 0.5, $"Expected refusal shake offset > 0.5px, got {maxShake}");

        // Finish shake (> 320ms): returns cleanly to 0 and clock stops
        for (int f = 0; f < 25; f++) host.AdvanceClock(16.6);
        Assert.Equal(0.0, bar.GetLegendShakeOffset("a"), 6);
        Assert.False(bar.IsAnimating);

        // Toggle Beta back on
        legend = host.FindAllBySlot("arc-split-bar-legend-item");
        host.Click(legend[1]);
        Assert.False(bar.IsSegmentHidden("b"));
        Assert.Equal("Beta shown.", bar.LastAnnouncement);

        // SplitBar parent BuildCount NEVER incremented across all legend toggles, springs, and refusal shake!
        Assert.Equal(buildsAfterMount, bar.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeyboardNavigation_Wraps_Invokes_RespectsHandled_And_Escapes()
    {
        using var host = new ArcTestHost(width: 640f, height: 280f);
        SplitBarSegmentInvokeEventArgs? lastInvoked = null;
        bool blockToggle = false;

        var bar = new SplitBar
        {
            Width = 480f,
            Unit = "votes",
            Segments =
            [
                new("a", "A", 10),
                new("b", "B", 30),
                new("c", "C", 60),
            ],
            OnSegmentInvoked = e =>
            {
                lastInvoked = e;
                if (blockToggle) e.Handled = true;
            },
        };
        host.Mount(bar);

        int buildsAfterMount = bar.BuildCount;
        var track = host.FindBySlot("arc-split-bar-track")!;
        track.Focus();
        host.Frame();

        // Focus alone highlights nothing
        Assert.Equal(-1, bar.CurrentHighlightedIndex);

        // ArrowRight moves 0 -> 1
        host.KeyDown(track, "ArrowRight");
        Assert.Equal(0, bar.CurrentHighlightedIndex);
        host.KeyDown(track, "ArrowRight");
        Assert.Equal(1, bar.CurrentHighlightedIndex);
        Assert.Equal("B, 30.0%, 30 votes.", bar.LastAnnouncement);

        // End -> 2, ArrowRight wraps to 0, ArrowLeft wraps to 2
        host.KeyDown(track, "End");
        Assert.Equal(2, bar.CurrentHighlightedIndex);
        host.KeyDown(track, "ArrowRight");
        Assert.Equal(0, bar.CurrentHighlightedIndex);
        host.KeyDown(track, "ArrowLeft");
        Assert.Equal(2, bar.CurrentHighlightedIndex);

        // Unhandled Enter invokes event AND hides segment C, advancing anchor so next ArrowRight -> 0
        host.KeyDown(track, "Enter");
        Assert.NotNull(lastInvoked);
        Assert.Equal(2, lastInvoked!.Index);
        Assert.Equal("C", lastInvoked.Segment.Label);
        Assert.Equal(0.6, lastInvoked.Share, 6);
        Assert.True(bar.IsSegmentHidden("c"));
        Assert.Equal(-1, bar.CurrentHighlightedIndex);
        Assert.Equal("C hidden.", bar.LastAnnouncement);

        host.KeyDown(track, "ArrowRight");
        Assert.Equal(0, bar.CurrentHighlightedIndex);

        // Handled Space keeps segment A visible!
        blockToggle = true;
        host.KeyDown(track, " ");
        Assert.False(bar.IsSegmentHidden("a"));

        // Escape clears highlight
        host.KeyDown(track, "Escape");
        Assert.Equal(-1, bar.CurrentHighlightedIndex);

        Assert.Equal(buildsAfterMount, bar.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReadoutPingPong_ReducedAndOffMotion_LightDarkThemes_And_GalleryDemo()
    {
        // 1. Readout line switching (0 -> 1 -> 2 -> 0) & Reduced/Off motion immediate snap
        foreach (var motion in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 640f, height: 280f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = motion });

            var bar = new SplitBar
            {
                Width = 480f,
                Title = "Orders",
                TotalLabel = "All",
                Unit = "orders",
                Segments =
                [
                    new("n", "North", 300),
                    new("s", "South", 100),
                ],
            };
            host.Mount(bar);

            Assert.Equal(0, bar.ReadoutLine);
            Assert.Contains("All", bar.ReadoutText, StringComparison.Ordinal);
            Assert.Contains("orders", bar.ReadoutText, StringComparison.Ordinal);

            bar.SetHighlightedIndex(1);
            Assert.Equal(1, bar.ReadoutLine);
            Assert.Contains("South", bar.ReadoutText, StringComparison.Ordinal);
            Assert.Contains("25.0%", bar.ReadoutText, StringComparison.Ordinal);
            Assert.False(bar.IsAnimating, $"MotionLevel={motion} must snap immediately without starting clock.");

            bar.SetHighlightedIndex(0);
            Assert.Equal(2, bar.ReadoutLine);
            Assert.Contains("North", bar.ReadoutText, StringComparison.Ordinal);

            bar.SetHighlightedIndex(-1);
            Assert.Equal(0, bar.ReadoutLine);

            // Refusal under Reduced/Off does NOT shake
            bar.ToggleSegment(1);
            Assert.False(bar.ToggleSegment(0));
            Assert.Equal(0.0, bar.GetLegendShakeOffset("n"), 6);
            Assert.False(bar.IsAnimating);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Light vs Dark OKLCH theme rendering produces distinct crisp pixels
        ArcThemeManager.Apply(ArcThemeState.Default);
        byte[] lightBytes;
        using (var hostLight = new ArcTestHost(width: 640f, height: 260f, resetTheme: false))
        {
            hostLight.Mount(new SplitBar
            {
                Title = "Traffic by source",
                Description = "Sessions on northwind.shop",
                Unit = "sessions",
                Segments =
                [
                    new("organic", "Organic search", 41600),
                    new("direct", "Direct", 24800),
                    new("paid", "Paid search", 19100),
                    new("social", "Social", 9900),
                    new("referral", "Referral", 3100),
                    new("other", "Other", 1500),
                ],
            });
            using var bmpLight = hostLight.RenderBitmap(ArcThemeManager.PeekTokens().Background);
            Assert.True(ArcTestHost.CountNonColorPixels(bmpLight, ArcThemeManager.PeekTokens().Background) > 2000);
            lightBytes = AwAUI.Imaging.PngCodec.Encode(bmpLight);
            Assert.Empty(hostLight.Diagnostics);
        }

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        using (var hostDark = new ArcTestHost(width: 640f, height: 260f, resetTheme: false))
        {
            hostDark.Mount(new SplitBar
            {
                Title = "Traffic by source",
                Description = "Sessions on northwind.shop",
                Unit = "sessions",
                Segments =
                [
                    new("organic", "Organic search", 41600),
                    new("direct", "Direct", 24800),
                    new("paid", "Paid search", 19100),
                    new("social", "Social", 9900),
                    new("referral", "Referral", 3100),
                    new("other", "Other", 1500),
                ],
            });
            using var bmpDark = hostDark.RenderBitmap(ArcThemeManager.PeekTokens().Background);
            Assert.True(ArcTestHost.CountNonColorPixels(bmpDark, ArcThemeManager.PeekTokens().Background) > 2000);
            byte[] darkBytes = AwAUI.Imaging.PngCodec.Encode(bmpDark);
            Assert.False(lightBytes.SequenceEqual(darkBytes), "Light and Dark theme renders must differ.");
            Assert.Empty(hostDark.Diagnostics);
        }
        ArcThemeManager.Apply(ArcThemeState.Default);

        // 3. Dedicated SplitBarDemo is registered in ComponentDemoRegistry and mounts cleanly
        var entry = GalleryCatalog.FindBySlug("split-bar");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.Equal(3, spec.Examples.Count);
        using (var hostDemo = new ArcTestHost(width: 720f, height: 420f))
        {
            hostDemo.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(hostDemo.FindBySlot("arc-split-bar"));
            Assert.NotNull(hostDemo.FindBySlot("arc-split-bar-surface"));
            Assert.NotNull(hostDemo.FindBySlot("arc-split-bar-readout"));
            Assert.Empty(hostDemo.Diagnostics);
        }
    }

    private static void AssertColorNear(Color actual, byte expectedR, byte expectedG, byte expectedB)
    {
        int r = (int)MathF.Round(actual.R * 255f);
        int g = (int)MathF.Round(actual.G * 255f);
        int b = (int)MathF.Round(actual.B * 255f);
        Assert.True(Math.Abs(r - expectedR) <= 1, $"R mismatch: actual {r}, expected {expectedR}");
        Assert.True(Math.Abs(g - expectedG) <= 1, $"G mismatch: actual {g}, expected {expectedG}");
        Assert.True(Math.Abs(b - expectedB) <= 1, $"B mismatch: actual {b}, expected {expectedB}");
    }
}
