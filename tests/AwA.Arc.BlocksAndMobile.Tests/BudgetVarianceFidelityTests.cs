using System;
using System.Collections.Generic;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class BudgetVarianceFidelityTests
{
    [Fact]
    public void OfficialDataset_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(3, BudgetVariance.DefaultPeriods.Count);
        Assert.Equal("month", BudgetVariance.DefaultPeriods[0].Id);
        Assert.Equal("quarter", BudgetVariance.DefaultPeriods[1].Id);
        Assert.Equal("ytd", BudgetVariance.DefaultPeriods[2].Id);

        Assert.Equal(7, BudgetVariance.DefaultDepartments.Count);
        Assert.Equal(5, BudgetVariance.DefaultDepartments[0].Lines.Count); // Engineering
        Assert.Equal(4, BudgetVariance.DefaultDepartments[1].Lines.Count); // Sales
        Assert.Equal(5, BudgetVariance.DefaultDepartments[2].Lines.Count); // Marketing
        Assert.Equal(4, BudgetVariance.DefaultDepartments[3].Lines.Count); // Customer success
        Assert.Equal(3, BudgetVariance.DefaultDepartments[4].Lines.Count); // Product and design
        Assert.Equal(4, BudgetVariance.DefaultDepartments[5].Lines.Count); // Finance and legal
        Assert.Equal(4, BudgetVariance.DefaultDepartments[6].Lines.Count); // People

        // Exact compact money & Unicode minus formatting
        Assert.Equal("$1.35M", BudgetVariance.FormatCompactMoney(1_350_000));
        Assert.Equal("+$240.0k", BudgetVariance.FormatCompactMoney(240_000, "$", signed: true));
        Assert.Equal("\u2212$18.2k", BudgetVariance.FormatCompactMoney(-18_200, "$", signed: true));
        Assert.Equal("$840", BudgetVariance.FormatCompactMoney(840));
        Assert.Equal("$0", BudgetVariance.FormatCompactMoney(0, "$", signed: true));

        // Exact share + tone formatting
        Assert.Equal("+2.4% over", BudgetVariance.FormatVarianceShare(0.024));
        Assert.Equal("\u22124.1% under", BudgetVariance.FormatVarianceShare(-0.041));
        Assert.Equal("+0.2% on plan", BudgetVariance.FormatVarianceShare(0.002));
        Assert.Equal("0.0% on plan", BudgetVariance.FormatVarianceShare(0.0));
    }

    [Fact]
    public void PeriodSwitch_And_Accordion_AnimateAt60Hz_WithZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 920f);
        BudgetVariance? block = null;
        string? lastPeriod = null;
        var toggles = new List<(string Id, bool Open)>();

        host.Mount(new BudgetVariance
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = b => block = b,
            OnPeriodChange = p => lastPeriod = p,
            OnDepartmentToggle = (id, open) => toggles.Add((id, open)),
        });

        Assert.NotNull(block);
        Assert.Equal("month", block!.ActivePeriod);
        Assert.Equal("engineering", block.ExpandedDepartmentId);
        Assert.Equal(1.4, block.ScaleMax, precision: 6);
        Assert.False(block.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the entire table (low DOM node count!)
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var allElements = host.FindAll(static _ => true);
        Assert.True(allElements.Count < 40, $"Expected compact DOM shell (<40 elements), got {allElements.Count}.");

        // 1. Idle check: 0 animation ticks while at rest
        int idleTicks = block.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, block.FrameTickCount);

        // 2. Click "Quarter" in SegmentedControl -> zero BudgetVariance rebuilds, 60Hz spring bars & numbers
        int buildsBefore = block.BuildCount;
        int paintsBefore = block.PaintCount;
        var quarterBtn = host.FindButtonByText("Quarter");
        Assert.NotNull(quarterBtn);
        host.Click(quarterBtn!);

        Assert.Equal("quarter", block.ActivePeriod);
        Assert.Equal("quarter", lastPeriod);
        Assert.Equal("true", host.FindButtonByText("Quarter")!.GetAttribute("aria-checked"));
        Assert.Equal("false", host.FindButtonByText("Month")!.GetAttribute("aria-checked"));
        Assert.Equal(1.4, block.ScaleMax, precision: 6); // Cross-period invariant scale
        Assert.Equal(buildsBefore, block.BuildCount);
        Assert.True(block.IsAnimationLoopActive);

        for (int i = 0; i < 35; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(buildsBefore, block.BuildCount);
        Assert.True(block.PaintCount > paintsBefore);

        // Settles cleanly -> zero idle timers
        for (int i = 0; i < 90; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(block.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, block.BuildCount);

        // 3. Click "Sales" row directly on the retained DrawingSurface -> single-open accordion (closes engineering, opens sales)
        Assert.True(block.TryGetDepartmentRowRect("sales", out var salesLocalRect));
        var surfRect = surfaces[0].BoundingRect;
        if (!surfRect.IsFinite) surfRect = surfaces[0].GetBoundingClientRect();
        var clickPt = new Point(surfRect.X + salesLocalRect.X + 40f, surfRect.Y + salesLocalRect.Y + salesLocalRect.Height * 0.5f);

        int paintsBeforeToggle = block.PaintCount;
        host.ClickPoint(clickPt);

        Assert.Equal("sales", block.ExpandedDepartmentId);
        Assert.Equal(buildsBefore, block.BuildCount);
        Assert.Contains(("engineering", false), toggles);
        Assert.Contains(("sales", true), toggles);
        Assert.True(block.IsAnimationLoopActive);

        for (int i = 0; i < 80; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(buildsBefore, block.BuildCount);
        Assert.True(block.PaintCount > paintsBeforeToggle);
        Assert.False(block.IsAnimationLoopActive);

        // 4. Toggle "sales" off programmatically -> collapses cleanly with zero rebuilds
        block.ToggleDepartment("sales");
        Assert.Null(block.ExpandedDepartmentId);
        for (int i = 0; i < 40; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(buildsBefore, block.BuildCount);
        Assert.False(block.IsAnimationLoopActive);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void ReducedMotion_SnapsImmediately_And_ResponsiveNarrowAndDarkRenderCleanly()
    {
        // Reduced motion: 0 timer ticks on period switch and toggle
        using (var host = new BlocksAndMobileHost(width: 420f, height: 960f))
        {
            BudgetVariance? block = null;
            host.Mount(new BudgetVariance
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = b => block = b,
            });
            Assert.NotNull(block);
            int builds = block!.BuildCount;

            block.SetPeriod("ytd");
            block.ToggleDepartment("marketing");
            host.Frame();

            Assert.Equal("ytd", block.ActivePeriod);
            Assert.Equal("marketing", block.ExpandedDepartmentId);
            Assert.Equal("true", host.FindButtonByText("Year to date")!.GetAttribute("aria-checked"));
            Assert.Equal("false", host.FindButtonByText("Month")!.GetAttribute("aria-checked"));
            Assert.False(block.IsAnimationLoopActive);
            Assert.Equal(0, block.FrameTickCount);
            Assert.Equal(builds, block.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 3000);
        }

        // Dark theme wide layout + empty state
        using (var host = new BlocksAndMobileHost(width: 1040f, height: 920f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new BudgetVariance());
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);

            host.Mount(new BudgetVariance { Departments = Array.Empty<BudgetDepartment>() });
            Assert.NotNull(host.FindBySlot("arc-block-budget-variance"));
            Assert.Empty(host.FindAll(static e => e is DrawingSurfaceElement));
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_BUDGET_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            System.IO.Directory.CreateDirectory(snapDir);

            // 1. Wide Light (Month, Engineering expanded)
            using (var host = new BlocksAndMobileHost(width: 1120f, height: 920f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new BudgetVariance { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(snapDir, "budget_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (Quarter, Sales expanded)
            using (var host = new BlocksAndMobileHost(width: 1120f, height: 920f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                BudgetVariance? bv = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new BudgetVariance { MotionLevel = ArcMotionLevel.Reduced, OnReady = b => bv = b }],
                });
                bv!.SetPeriod("quarter");
                bv.ToggleDepartment("sales");
                host.Frame();
                host.Clock.Advance(TimeSpan.FromMilliseconds(350));
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(snapDir, "budget_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Compact Narrow Light (420px)
            using (var host = new BlocksAndMobileHost(width: 440f, height: 1200f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new BudgetVariance { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(snapDir, "budget_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }
}
