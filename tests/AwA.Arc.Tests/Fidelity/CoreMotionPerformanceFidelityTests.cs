using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// Verifies official Arc motion fidelity and extreme zero-rebuild 60Hz performance across core
/// components (<see cref="ArcChartTooltip"/>, <see cref="ExpandableText"/>, <see cref="HoldToConfirm"/>,
/// <see cref="ReorderableList"/>, <see cref="Stepper"/>, <see cref="Carousel"/>, <see cref="Pagination"/>,
/// and <see cref="FilterToolbar"/>).
/// </summary>
[Collection("ArcTheme")]
public sealed class CoreMotionPerformanceFidelityTests
{
    [Fact]
    public void MotionValue_OnUpdateCallback_DrivesZeroRebuildSpring()
    {
        using var host = new ArcTestHost(width: 320f, height: 180f);
        var mv = new MotionValue(0.0);
        var samples = new List<double>();
        mv.OnUpdate = v => samples.Add(v);

        host.Mount(new Div { Class = "w-10 h-10" });

        mv.AnimateTo(host.Root.Clock, 100.0, ArcSpring.Smooth);
        Assert.True(mv.IsAnimating);

        host.AdvanceClock(120);
        Assert.True(samples.Count >= 4, $"Expected imperative 60Hz callbacks, got {samples.Count}");
        double mid = mv.Peek();
        Assert.True(mid > 5.0 && mid < 95.0, $"Expected smooth mid-flight value, got {mid:0.##}");

        host.AdvanceClock(900);
        Assert.False(mv.IsAnimating);
        Assert.Equal(100.0, mv.Peek(), precision: 2);
        mv.Dispose();
    }

    [Fact]
    public void ArcChartTooltip_GlidesImperatively_WithZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 320f);
        var targetX = new State<double>(60.0);
        var targetY = new State<double>(80.0);
        var open = new State<bool>(true);
        ArcChartTooltip? tooltip = null;

        host.Mount(() =>
        {
            var descriptor = new ArcChartTooltip
            {
                Open = open.Value,
                TargetX = targetX.Value,
                TargetY = targetY.Value,
                Content = new UIText("Revenue: $42k"),
            };
            tooltip ??= descriptor;
            return new Div
            {
                Class = "relative w-[400px] h-[240px]",
                Children = [descriptor],
            };
        });

        host.AdvanceClock(300);
        Assert.NotNull(tooltip);

        // Move hover target -> should glide smoothly across 60Hz frames with ZERO VDOM rebuilds
        targetX.Value = 280.0;
        targetY.Value = 160.0;
        host.Frame();

        int buildsAfterTargetChange = tooltip!.BuildCount;
        Assert.True(tooltip.IsAnimating);

        host.AdvanceClock(96);
        int buildsMidFlight = tooltip.BuildCount;
        Assert.Equal(buildsAfterTargetChange, buildsMidFlight);

        host.AdvanceClock(700);
        Assert.False(tooltip.IsAnimating);
        Assert.Equal(buildsAfterTargetChange, tooltip.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExpandableText_SpringsHeightImperatively_WithZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 520f, height: 420f);
        var comp = new ExpandableText
        {
            Lines = 2,
            Text = "AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, " +
                   "and accessible Radix-inspired primitives into a cohesive cross-platform UI kit. " +
                   "Every component adapts seamlessly across light and dark appearances, compact and comfortable " +
                   "density scales, and eight curated accent palettes without requiring manual stylesheet overrides.",
        };

        host.Mount(new Div
        {
            Class = "p-6 w-[440px]",
            Children = [comp],
        });

        var viewport = host.FindBySlot("arc-expandable-text-viewport")!;
        var toggle = host.FindBySlot("arc-expandable-text-toggle")!;
        float collapsedH = viewport.BoundingRect.Height;

        host.Click(toggle);
        int buildsAtStart = comp.BuildCount;
        Assert.True(comp.IsAnimating);

        // Advance mid-flight: height changes smoothly while BuildCount stays completely flat!
        host.AdvanceClock(96);
        float midH = viewport.BoundingRect.Height;
        Assert.Equal(buildsAtStart, comp.BuildCount);
        Assert.True(midH > collapsedH + 2f, $"Expected height growth mid-flight ({collapsedH:0.##} -> {midH:0.##})");

        host.AdvanceClock(900);
        Assert.False(comp.IsAnimating);
        float expandedH = viewport.BoundingRect.Height;
        Assert.True(expandedH > midH + 2f, $"Expected settled expanded height ({midH:0.##} -> {expandedH:0.##})");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoldToConfirm_SweepsClipPathImperatively_WithZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 220f);
        var hold = new HoldToConfirm
        {
            Label = "Hold to delete",
            HoldDurationMs = 500,
        };

        host.Mount(new Div
        {
            Class = "p-6",
            Children = [hold],
        });

        var btn = host.FindBySlot("arc-hold-to-confirm")!;
        var center = btn.GetBoundingClientRect().Center;

        host.PointerDown(center);
        int buildsAfterPress = hold.BuildCount;

        // Hold for 240ms (~15 ticks at 60Hz) -> zero VDOM rebuilds!
        host.AdvanceClock(240);
        Assert.Equal(buildsAfterPress, hold.BuildCount);

        // Release early -> smooth spring back with zero VDOM rebuilds!
        host.PointerUp(center);
        int buildsAfterRelease = hold.BuildCount;
        host.AdvanceClock(160);
        Assert.Equal(buildsAfterRelease, hold.BuildCount);

        host.AdvanceClock(800);
        Assert.False(hold.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReorderableList_MoveDown_TriggersZeroRebuildFlipSpring_AndDragDoesNotRebuildPerPixel()
    {
        using var host = new ArcTestHost(width: 560f, height: 420f);
        var list = new ReorderableList
        {
            Items =
            [
                new("a", "Alpha", "First row"),
                new("b", "Beta", "Second row"),
                new("c", "Gamma", "Third row"),
            ],
        };

        host.Mount(new Div
        {
            Class = "p-4 w-[480px]",
            Children = [list],
        });

        // 1) Button Move Down triggers RowFlipAnimator with ZERO VDOM rebuilds across 60Hz frames
        var downBtn0 = host.FindAllBySlot("arc-reorder-down")[0];
        host.Click(downBtn0);
        Assert.True(list.IsFlipAnimating);
        int buildsAfterMove = list.BuildCount;

        host.AdvanceClock(128);
        Assert.Equal(buildsAfterMove, list.BuildCount);

        host.AdvanceClock(900);
        Assert.False(list.IsFlipAnimating);
        Assert.Equal(buildsAfterMove, list.BuildCount);

        // 2) Pointer drag within the same drop slot updates transform imperatively with ZERO VDOM rebuilds
        var handle0 = host.FindAllBySlot("arc-reorder-handle")[0];
        var h0 = handle0.GetBoundingClientRect().Center;
        host.PointerDown(h0);
        int buildsAtDragStart = list.BuildCount;

        host.PointerMove(new Point(h0.X, h0.Y + 4f));
        host.PointerMove(new Point(h0.X, h0.Y + 8f));
        host.PointerMove(new Point(h0.X, h0.Y + 12f));
        Assert.Equal(buildsAtDragStart, list.BuildCount);

        host.PointerUp(new Point(h0.X, h0.Y + 12f));
        host.AdvanceClock(800);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stepper_RendersScaleTransformConnectorFill_AndStrokeDrawCheck()
    {
        using var host = new ArcTestHost(width: 720f, height: 240f);
        var active = new State<int>(0);
        var steps = new StepItem[]
        {
            new("Profile", "Your details"),
            new("Workspace", "Name and URL"),
            new("Team", "Invite members"),
        };

        host.Mount(() => new Div
        {
            Class = "p-6 w-[640px]",
            Children =
            [
                new Stepper
                {
                    Steps = steps,
                    ActiveIndex = active.Value,
                },
            ],
        });

        var fills = host.FindAllBySlot("arc-stepper-connector-fill");
        Assert.Equal(2, fills.Count);
        Assert.Equal("false", fills[0].GetAttribute("data-completed"));
        Assert.Contains("scaleX(0)", fills[0].GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);

        active.Value = 1;
        host.Frame();

        fills = host.FindAllBySlot("arc-stepper-connector-fill");
        Assert.Equal("true", fills[0].GetAttribute("data-completed"));
        Assert.Contains("scaleX(1)", fills[0].GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal("false", fills[1].GetAttribute("data-completed"));
        Assert.Contains("ease-[var(--ease-arc-smooth)]", fills[0].ClassName ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Carousel_ContinuousTrack_SpringsWithZeroRebuilds_AndSwipesWithPointer()
    {
        using var host = new ArcTestHost(width: 600f, height: 360f);
        var carousel = new Carousel
        {
            Slides =
            [
                new Div { Class = "h-48 p-6", Children = [new UIText("Slide 1")] },
                new Div { Class = "h-48 p-6", Children = [new UIText("Slide 2")] },
                new Div { Class = "h-48 p-6", Children = [new UIText("Slide 3")] },
            ],
        };

        host.Mount(new Div
        {
            Class = "p-6 w-[520px]",
            Children = [carousel],
        });

        Assert.NotNull(host.FindBySlot("arc-carousel-track"));
        Assert.Contains("Slide 1", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);

        var nextBtn = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label") == "Next slide").Single();
        host.Click(nextBtn);
        Assert.Contains("Slide 2", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);
        Assert.True(carousel.IsAnimating);

        int buildsAfterNext = carousel.BuildCount;
        host.AdvanceClock(128);
        Assert.Equal(buildsAfterNext, carousel.BuildCount);

        host.AdvanceClock(900);
        Assert.False(carousel.IsAnimating);
        Assert.Equal(buildsAfterNext, carousel.BuildCount);

        // Pointer drag left past 22% advances to Slide 3 with zero rebuilds during drag
        var vp = host.FindBySlot("arc-carousel-viewport")!;
        var vpRect = vp.GetBoundingClientRect();
        var start = new Point(vpRect.X + vpRect.Width * 0.75f, vpRect.Center.Y);
        var end = new Point(vpRect.X + vpRect.Width * 0.20f, vpRect.Center.Y);

        int buildsBeforeDrag = carousel.BuildCount;
        host.PointerDown(start);
        host.PointerMove(new Point((start.X + end.X) * 0.5f, start.Y));
        host.PointerMove(end);
        Assert.Equal(buildsBeforeDrag, carousel.BuildCount);

        host.PointerUp(end);
        Assert.Contains("Slide 3", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);
        host.AdvanceClock(900);
        Assert.False(carousel.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Pagination_RendersGlidingMorphIndicator_AlignedToActivePage()
    {
        using var host = new ArcTestHost(width: 600f, height: 180f);
        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Pagination
                {
                    TotalPages = 6,
                    DefaultPage = 1,
                },
            ],
        });

        var indicator = host.FindBySlot("arc-pagination-indicator");
        Assert.NotNull(indicator);
        Assert.Contains("ease-[var(--ease-arc-morph)]", indicator!.ClassName ?? string.Empty, StringComparison.Ordinal);
        string? stylePage1 = indicator.GetAttribute("style");

        var page3 = host.FindAllBySlot("arc-pagination-page").Single(p => p.TextContent == "3");
        host.Click(page3);

        var indicatorAfter = host.FindBySlot("arc-pagination-indicator")!;
        string? stylePage3 = indicatorAfter.GetAttribute("style");
        Assert.NotEqual(stylePage1, stylePage3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FilterToolbar_ReflowsRemainingChipsHorizontally_WithZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 800f, height: 260f);
        var toolbar = new FilterToolbar
        {
            DefaultActiveFilters =
            [
                new("status", "Status", "Open"),
                new("owner", "Owner", "Maya"),
            ],
            Fields =
            [
                new("priority", "Priority", [new("p1", "High"), new("p2", "Normal")]),
            ],
        };

        host.Mount(new Div
        {
            Class = "p-6 w-[740px]",
            Children = [toolbar],
        });

        // Open menu -> verify spring entrance class
        var trigger = host.FindBySlot("arc-filter-menu-trigger")!;
        host.Click(trigger);
        var panel = host.FindBySlot("arc-filter-menu-panel")!;
        Assert.Contains("animate-arc-menu-in", panel.ClassName ?? string.Empty, StringComparison.Ordinal);
        host.Click(trigger);

        // Remove first chip -> surviving "owner" chip glides left via horizontal FLIP with 0 VDOM rebuilds
        var removeBtns = host.FindAllBySlot("arc-filter-chip-remove");
        host.Click(removeBtns[0]);
        Assert.Single(host.FindAllBySlot("arc-filter-chip"));
        Assert.True(toolbar.IsAnimating);

        int buildsAfterRemove = toolbar.BuildCount;
        host.AdvanceClock(112);
        Assert.Equal(buildsAfterRemove, toolbar.BuildCount);

        host.AdvanceClock(900);
        Assert.False(toolbar.IsAnimating);
        Assert.Equal(buildsAfterRemove, toolbar.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
