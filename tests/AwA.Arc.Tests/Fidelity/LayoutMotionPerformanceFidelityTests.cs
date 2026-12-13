using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Motion;
using AdvDataGrid = AwA.Arc.AdvancedCharts.DataGrid;
using AdvDataGridColumn = AwA.Arc.AdvancedCharts.DataGridColumn;
using AdvDataGridRow = AwA.Arc.AdvancedCharts.DataGridRow;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// Deep layout animation fidelity &amp; extreme zero-rebuild performance regression tests covering
/// <see cref="WaterfallPanel"/>, <see cref="TilePanel"/>, <see cref="CyclicPanel"/>, <see cref="Sticky"/>,
/// <see cref="BackToTop"/>, <see cref="FullScreenPanel"/>, <see cref="ResizablePanels"/>,
/// <see cref="FluidTabControl"/>, <see cref="Tabs"/>, <see cref="ArcSpringDisclosure"/>,
/// <see cref="ExpandableClamp"/>, <see cref="Reactions"/>, <see cref="ButtonGroup"/>,
/// <see cref="ImageCompare"/>, and <see cref="Slider"/>.
/// </summary>
[Collection("ArcTheme")]
public sealed class LayoutMotionPerformanceFidelityTests
{
    private static Node MakeTile(string title, float heightPx = 72f) => new Div
    {
        Class = "rounded-panel border border-border-subtle bg-surface p-3",
        Style = $"height: {heightPx:0.#}px;",
        Children = [new UIText(title) { Class = "text-xs font-medium text-foreground" }],
    };

    [Fact]
    public void WaterfallPanel_FlipReflow_AnimatesWithZeroPerFrameRebuilds_AndStopsCleanly()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        var cols = new State<int>(3);
        WaterfallPanel? panel = null;

        host.Mount(() =>
        {
            var descriptor = new WaterfallPanel
            {
                Columns = cols.Value,
                Gap = 10f,
                AnimateLayout = true,
                Items =
                [
                    new("w1", MakeTile("Card 1", 110f), 110),
                    new("w2", MakeTile("Card 2", 68f), 68),
                    new("w3", MakeTile("Card 3", 96f), 96),
                    new("w4", MakeTile("Card 4", 84f), 84),
                    new("w5", MakeTile("Card 5", 104f), 104),
                    new("w6", MakeTile("Card 6", 72f), 72),
                ],
            };
            panel ??= descriptor;
            return new Div { Style = "width: 680px; padding: 16px;", Children = [descriptor] };
        });

        Assert.NotNull(panel);
        Assert.False(panel!.IsAnimating);

        // Reflow from 3 columns to 2 columns -> 2D FLIP spring must engage with ZERO per-frame VDOM rebuilds
        cols.Value = 2;
        host.Frame();

        int buildsAfterReflow = panel.BuildCount;
        Assert.True(panel.IsAnimating, "Expected WaterfallPanel 2D FLIP spring to activate on column reflow.");

        for (int f = 0; f < 10; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterReflow, panel.BuildCount);

        // Settle completely -> zero idle timers
        host.AdvanceClock(1200);
        Assert.False(panel.IsAnimating);
        Assert.Equal(buildsAfterReflow, panel.BuildCount);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WaterfallPanel_ResponsiveMinColumnWidth_AdaptsColumns_AndHonorsReducedMotion()
    {
        using var host = new ArcTestHost(width: 640f, height: 400f);
        var prev = ArcThemeManager.Current;
        try
        {
            ArcThemeManager.Apply(prev with { MotionLevel = ArcMotionLevel.Off });
            var panel = new WaterfallPanel
            {
                Columns = 4,
                MinColumnWidth = 220f,
                Gap = 12f,
                Items =
                [
                    new("a", MakeTile("A", 80f), 80),
                    new("b", MakeTile("B", 80f), 80),
                    new("c", MakeTile("C", 80f), 80),
                    new("d", MakeTile("D", 80f), 80),
                ],
            };

            host.Mount(new Div { Style = "width: 500px;", Children = [panel] });
            host.Frame();

            // 500px with MinColumnWidth=220 and Gap=12 fits at most 2 columns (2*220+12 = 452 <= 500 < 684)
            var el = host.FindBySlot("arc-waterfall-panel");
            Assert.NotNull(el);
            Assert.Equal("2", el!.GetAttribute("data-columns"));
            Assert.False(panel.IsAnimating);
            Assert.Equal(0, host.Clock.PendingCount);
        }
        finally
        {
            ArcThemeManager.Apply(prev);
        }
    }

    [Fact]
    public void TilePanel_DensePackingAndFlipReflow_AnimatesWithZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 500f);
        var cols = new State<int>(4);
        TilePanel? panel = null;

        host.Mount(() =>
        {
            var descriptor = new TilePanel
            {
                Columns = cols.Value,
                RowHeight = 76f,
                Gap = 10f,
                Dense = true,
                AnimateLayout = true,
                Tiles =
                [
                    new("hero", MakeTile("Hero"), ColumnSpan: 2, RowSpan: 2),
                    new("cpu", MakeTile("CPU")),
                    new("mem", MakeTile("Memory")),
                    new("net", MakeTile("Network"), ColumnSpan: 2),
                    new("slo", MakeTile("SLO")),
                ],
            };
            panel ??= descriptor;
            return new Div { Style = "width: 640px; padding: 16px;", Children = [descriptor] };
        });

        var rootEl = host.FindBySlot("arc-tile-panel");
        Assert.NotNull(rootEl);
        Assert.Equal("true", rootEl!.GetAttribute("data-dense"));
        Assert.Contains("grid-auto-flow: dense", rootEl.GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);

        // Reflow 4 -> 3 columns: triggers 2D FLIP spring with 0 per-frame rebuilds
        cols.Value = 3;
        host.Frame();

        int buildsAfterReflow = panel!.BuildCount;
        Assert.True(panel.IsAnimating, "Expected TilePanel 2D FLIP spring to activate on column change.");

        for (int f = 0; f < 10; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterReflow, panel.BuildCount);

        host.AdvanceClock(1200);
        Assert.False(panel.IsAnimating);
        Assert.Equal(buildsAfterReflow, panel.BuildCount);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CyclicPanel_SpringSlideAndPointerSwipe_ZeroPerFrameAndPerMoveRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 260f);
        var panel = new CyclicPanel
        {
            VisibleItemCount = 3,
            EnableSwipe = true,
            AnimateTransitions = true,
            Items =
            [
                MakeTile("One"),
                MakeTile("Two"),
                MakeTile("Three"),
                MakeTile("Four"),
                MakeTile("Five"),
                MakeTile("Six"),
            ],
        };

        host.Mount(new Div { Style = "width: 560px; padding: 16px;", Children = [panel] });

        // Off-edge buffer slots present for seamless sliding when items > visibleCount
        Assert.Equal(2, host.FindAllBySlot("arc-cyclic-buffer").Count);

        // 1. Click Next -> seamless spring slide with zero per-frame VDOM rebuilds
        var nextBtn = host.FindBySlot("arc-cyclic-next")!;
        host.Click(nextBtn);
        int buildsAfterStep = panel.BuildCount;
        Assert.True(panel.IsAnimating, "Expected CyclicPanel spring slide to run after stepping.");

        for (int f = 0; f < 8; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterStep, panel.BuildCount);

        host.AdvanceClock(1200);
        Assert.False(panel.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);

        // 2. 20-sample pointer swipe drag across viewport -> ZERO VDOM rebuilds during pointer moves!
        var viewport = host.FindBySlot("arc-cyclic-viewport")!;
        var rect = viewport.GetBoundingClientRect();
        var startPt = new Point(rect.Left + rect.Width * 0.75f, rect.Center.Y);
        int buildsBeforeDrag = panel.BuildCount;

        host.PointerDown(startPt);
        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(startPt.X - i * 8f, startPt.Y));
        }
        Assert.Equal(buildsBeforeDrag, panel.BuildCount);
        Assert.True(Math.Abs(panel.CurrentSlideOffset) > 20.0);

        // Release -> commits advancing to next slot & springs cleanly to rest
        host.PointerUp(new Point(startPt.X - 160f, startPt.Y));
        Assert.Equal("2", host.FindBySlot("arc-cyclic-panel")!.GetAttribute("data-offset"));

        host.AdvanceClock(1200);
        Assert.False(panel.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Sticky_AutoObservesScrollController_WithZeroRebuildsBetweenCrossings()
    {
        using var host = new ArcTestHost(width: 480f, height: 320f);
        var scroller = new ScrollController();
        var stuckEvents = new List<bool>();
        var sticky = new Sticky
        {
            Edge = StickyEdge.Top,
            Offset = 0f,
            ScrollController = scroller,
            ElevateWhenStuck = true,
            StuckChanged = s => stuckEvents.Add(s),
            Children = [new Div { Style = "height: 36px;", Children = [new UIText("Section Header")] }],
        };

        host.Mount(new Div
        {
            Style = "width: 420px; height: 220px; overflow-y: auto;",
            ScrollController = scroller,
            Children =
            [
                new Div { Style = "height: 100px;", Children = [new UIText("Intro spacer")] },
                sticky,
                new Div { Style = "height: 600px;", Children = [new UIText("Long scrollable content")] },
            ],
        });

        Assert.False(sticky.EffectiveIsStuck);
        int initialBuilds = sticky.BuildCount;

        // Scroll below threshold (0 -> 20 -> 50 -> 80px): ZERO rebuilds!
        foreach (double y in new[] { 20.0, 50.0, 80.0 })
        {
            scroller.JumpTo(0, y);
            host.Frame();
        }
        Assert.False(sticky.EffectiveIsStuck);
        Assert.Equal(initialBuilds, sticky.BuildCount);
        Assert.Empty(stuckEvents);

        // Cross threshold (140px): flips stuck ONCE and elevates
        scroller.JumpTo(0, 140.0);
        host.Frame();
        Assert.True(sticky.EffectiveIsStuck);
        Assert.Equal("true", host.FindBySlot("arc-sticky")!.GetAttribute("data-stuck"));
        Assert.Single(stuckEvents);
        Assert.True(stuckEvents[0]);

        int buildsAfterStuck = sticky.BuildCount;

        // Continue scrolling deeply (180 -> 260 -> 340px): ZERO rebuilds!
        foreach (double y in new[] { 180.0, 260.0, 340.0 })
        {
            scroller.JumpTo(0, y);
            host.Frame();
        }
        Assert.True(sticky.EffectiveIsStuck);
        Assert.Equal(buildsAfterStuck, sticky.BuildCount);

        // Scroll back to top: cleanly unstuck
        scroller.JumpTo(0, 0.0);
        host.Frame();
        Assert.False(sticky.EffectiveIsStuck);
        Assert.Equal("false", host.FindBySlot("arc-sticky")!.GetAttribute("data-stuck"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BackToTop_ScrollControllerProgressRingAndSpringReturn_ZeroParentAndPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 320f);
        var scroller = new ScrollController();
        int parentBuilds = 0;
        BackToTop? backToTop = null;

        host.Mount(() =>
        {
            parentBuilds++;
            backToTop ??= new BackToTop
            {
                ScrollController = scroller,
                Threshold = 140,
                ShowProgress = true,
                SmoothScroll = true,
            };
            return new Div
            {
                Class = "relative",
                Style = "width: 420px; height: 220px;",
                Children =
                [
                    new Div
                    {
                        Style = "width: 420px; height: 220px; overflow-y: auto;",
                        ScrollController = scroller,
                        Children = [new Div { Style = "height: 1100px;", Children = [new UIText("Tall feed")] }],
                    },
                    backToTop,
                ],
            };
        });

        Assert.NotNull(backToTop);
        int parentBuildsInitial = parentBuilds;
        Assert.Equal("false", host.FindBySlot("arc-back-to-top")!.GetAttribute("data-shown"));

        // Scroll past threshold -> crosses visibility once, zero parent rebuilds
        scroller.JumpTo(0, 200);
        host.Frame();
        Assert.Equal(parentBuildsInitial, parentBuilds);
        Assert.Equal("true", host.FindBySlot("arc-back-to-top")!.GetAttribute("data-shown"));
        Assert.NotNull(host.FindBySlot("arc-back-to-top-progress"));

        int selfBuildsAfterVisible = backToTop!.BuildCount;

        // Scroll continuously deeper -> ZERO parent rebuilds AND ZERO BackToTop rebuilds while progress ring repaints!
        foreach (double y in new[] { 260.0, 360.0, 480.0, 620.0 })
        {
            scroller.JumpTo(0, y);
            host.Frame();
        }
        Assert.Equal(parentBuildsInitial, parentBuilds);
        Assert.Equal(selfBuildsAfterVisible, backToTop.BuildCount);
        Assert.True(backToTop.ProgressFraction > 0.5, $"Expected progress > 0.5, got {backToTop.ProgressFraction:0.##}");

        // Click BackToTop -> smooth zero-rebuild spring scroll back to 0px
        host.Click(host.FindBySlot("arc-back-to-top")!);
        Assert.True(backToTop.IsScrollingToTop);

        int buildsAtSpringStart = backToTop.BuildCount;
        host.AdvanceClock(96);
        Assert.True(scroller.OffsetY < 600.0, $"Expected scroll offset decreasing mid-flight, got {scroller.OffsetY:0.##}");
        Assert.Equal(parentBuildsInitial, parentBuilds);
        Assert.Equal(buildsAtSpringStart, backToTop.BuildCount);

        host.AdvanceClock(1400);
        Assert.False(backToTop.IsScrollingToTop);
        Assert.True(scroller.OffsetY <= 1.0, $"Expected scroll returned to top, got {scroller.OffsetY:0.##}");
        // Advance past AwAUI's overlay scrollbar auto-hide timer as well -> 0 pending timers total
        host.AdvanceClock(2000);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FullScreenPanel_MorphExpansion_AnimatesWithZeroRebuilds_AndCancelsOnUnmount()
    {
        using var host = new ArcTestHost(width: 900f, height: 600f);
        var panel = new FullScreenPanel
        {
            Title = "Telemetry Stage",
            Mode = FullScreenMode.Viewport,
            Children = [new UIText("Live metrics")],
        };

        host.Mount(new Div { Style = "width: 480px; padding: 24px;", Children = [panel] });

        host.Click(host.FindBySlot("arc-fullscreen-toggle")!);
        int buildsAfterExpand = panel.BuildCount;
        Assert.True(panel.IsAnimating, "Expected FullScreenPanel morph spring to run on expansion.");

        var expanded = host.FindBySlot("arc-fullscreen-panel")!;
        Assert.True(expanded.BoundingRect.Width >= 820f);

        for (int f = 0; f < 8; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterExpand, panel.BuildCount);

        // Unmounting mid-flight must dispose the spring and leave 0 pending timers
        host.Root.Unmount();
        Assert.False(panel.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ResizablePanels_DragAndDoubleClickSpringReset_ZeroRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 240f);
        var split = new ResizablePanels
        {
            InitialRatio = 0.5,
            MinRatio = 0.2,
            MaxRatio = 0.8,
            Class = "w-full h-full",
            First = new Div { Children = [new UIText("Left")] },
            Second = new Div { Children = [new UIText("Right")] },
        };

        host.Mount(new Div { Style = "width: 600px; height: 180px; padding: 16px;", Children = [split] });

        var handle = host.FindBySlot("arc-resizable-handle")!;
        var handleCenter = handle.GetBoundingClientRect().Center;
        int buildsBeforeDrag = split.BuildCount;

        // 30-sample drag -> ZERO VDOM rebuilds during pointer moves!
        host.PointerDown(handleCenter);
        for (int i = 1; i <= 30; i++)
        {
            host.PointerMove(new Point(handleCenter.X + i * 4f, handleCenter.Y));
        }
        Assert.Equal(buildsBeforeDrag, split.BuildCount);
        Assert.True(split.CurrentRatio > 0.65, $"Expected live dragged ratio > 0.65, got {split.CurrentRatio:0.###}");

        host.PointerUp(new Point(handleCenter.X + 120f, handleCenter.Y));
        Assert.True(split.CurrentRatio > 0.65);

        // Double-click handle -> springs smoothly back to InitialRatio (0.5) with ZERO per-frame rebuilds!
        var updatedCenter = host.FindBySlot("arc-resizable-handle")!.GetBoundingClientRect().Center;
        host.ClickAt(updatedCenter);
        host.ClickAt(updatedCenter);

        int buildsAtResetStart = split.BuildCount;
        Assert.True(split.IsAnimating, "Expected double-click reset to spring back to InitialRatio.");

        for (int f = 0; f < 8; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAtResetStart, split.BuildCount);

        host.AdvanceClock(1200);
        Assert.False(split.IsAnimating);
        Assert.InRange(split.CurrentRatio, 0.49, 0.51);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FluidTabControl_AndTabs_GlideAndTrackDirectionWithoutExtraRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var fluid = new FluidTabControl
        {
            Variant = FluidTabVariant.Underline,
            Items =
            [
                new("a", "Overview", new UIText("Overview panel")),
                new("b", "Metrics", new UIText("Metrics panel")),
                new("c", "Settings", new UIText("Settings panel")),
            ],
        };

        host.Mount(new Div { Style = "width: 560px; padding: 16px;", Children = [fluid] });
        Assert.NotNull(host.FindBySlot("arc-fluid-tab-indicator"));

        int buildsAfterMount = fluid.BuildCount;
        var tabC = host.FindAllBySlot("arc-fluid-tab").Single(t => t.TextContent.Contains("Settings", StringComparison.Ordinal));
        host.Click(tabC);

        // Single rebuild for tab selection — indicator glides imperatively without a second post-layout rebuild!
        Assert.Equal(buildsAfterMount + 1, fluid.BuildCount);
        Assert.Equal("next", host.FindBySlot("arc-fluid-tab-panel")!.GetAttribute("data-direction"));

        var tabA = host.FindAllBySlot("arc-fluid-tab").Single(t => t.TextContent.Contains("Overview", StringComparison.Ordinal));
        host.Click(tabA);
        Assert.Equal(buildsAfterMount + 2, fluid.BuildCount);
        Assert.Equal("prev", host.FindBySlot("arc-fluid-tab-panel")!.GetAttribute("data-direction"));

        // Verify Tabs directional transition class (next vs prev)
        host.Mount(new Tabs
        {
            DefaultValue = "t1",
            Children =
            [
                new TabsList
                {
                    Children =
                    [
                        new TabsTrigger { Value = "t1", Children = [new UIText("One")] },
                        new TabsTrigger { Value = "t2", Children = [new UIText("Two")] },
                        new TabsTrigger { Value = "t3", Children = [new UIText("Three")] },
                    ],
                },
                new TabsContent { Value = "t1", Children = [new UIText("Panel 1")] },
                new TabsContent { Value = "t2", Children = [new UIText("Panel 2")] },
                new TabsContent { Value = "t3", Children = [new UIText("Panel 3")] },
            ],
        });

        var trigger3 = host.FindAllBySlot("arc-tabs-trigger").Single(t => t.TextContent == "Three");
        host.Click(trigger3);
        var panel3 = host.FindBySlot("arc-tabs-content")!;
        Assert.Equal("next", panel3.GetAttribute("data-direction"));
        Assert.Contains("animate-arc-tab-next", panel3.ClassName ?? string.Empty, StringComparison.Ordinal);

        var trigger1 = host.FindAllBySlot("arc-tabs-trigger").Single(t => t.TextContent == "One");
        host.Click(trigger1);
        var panel1 = host.FindBySlot("arc-tabs-content")!;
        Assert.Equal("prev", panel1.GetAttribute("data-direction"));
        Assert.Contains("animate-arc-tab-prev", panel1.ClassName ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ArcSpringDisclosure_AndExpandableClamp_ZeroFirstFrameFlashAndZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 520f, height: 420f);
        var open = new State<bool>(false);
        ArcSpringDisclosure? disclosure = null;

        host.Mount(() =>
        {
            var d = new ArcSpringDisclosure
            {
                IsOpen = open.Value,
                Children = [new Div { Style = "height: 160px;", Children = [new UIText("Tall spring panel")] }],
            };
            disclosure ??= d;
            return new Div { Style = "width: 440px; padding: 16px;", Children = [d] };
        });

        Assert.Null(host.FindBySlot("arc-disclosure"));

        // Flip open -> frame 0 BEFORE clock advances must be locked near 0px (zero 1-frame flash!)
        open.Value = true;
        host.Frame();

        var outer = host.FindBySlot("arc-disclosure");
        Assert.NotNull(outer);
        Assert.True(outer!.BoundingRect.Height <= 4f, $"Expected zero 1-frame flash (height locked near 0px), got {outer.BoundingRect.Height:0.##}px.");

        int buildsAtSpringStart = disclosure!.BuildCount;
        host.AdvanceClock(96);
        Assert.Equal(buildsAtSpringStart, disclosure.BuildCount);
        Assert.True(outer.BoundingRect.Height > 12f);

        host.AdvanceClock(1200);
        Assert.True(outer.BoundingRect.Height >= 155f);
        Assert.Equal(0, host.Clock.PendingCount);

        // ExpandableClamp zero first-frame flash & zero per-frame rebuilds
        var clamp = new ExpandableClamp
        {
            CollapsedHeight = 48,
            Children = [new Div { Style = "height: 180px;", Children = [new UIText("Clamped body")] }],
        };
        host.Mount(new Div { Style = "width: 440px; padding: 16px;", Children = [clamp] });

        var viewport = host.FindBySlot("arc-expandable-clamp-viewport")!;
        Assert.True(viewport.BoundingRect.Height <= 52f);

        host.Click(host.FindBySlot("arc-expandable-clamp-toggle")!);
        Assert.True(viewport.BoundingRect.Height <= 56f, $"Expected ExpandableClamp locked near CollapsedHeight on frame 0, got {viewport.BoundingRect.Height:0.##}px.");
        int clampBuilds = clamp.BuildCount;
        host.AdvanceClock(96);
        Assert.Equal(clampBuilds, clamp.BuildCount);
        host.AdvanceClock(1200);
        Assert.True(viewport.BoundingRect.Height >= 175f);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Reactions_ButtonGroup_ImageCompare_AndSlider_ZeroDragHoverAndImpulseRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);

        // 1. Reactions: velocity-impulse spring runs with ZERO per-frame VDOM rebuilds
        var reactions = new Reactions
        {
            Items =
            [
                new("fire", "🔥", "Fire", 3, false),
                new("rocket", "🚀", "Rocket", 7, true),
            ],
        };
        host.Mount(new Div { Style = "padding: 16px;", Children = [reactions] });

        var firstChip = host.FindAllBySlot("arc-reaction-chip")[0];
        host.Click(firstChip);
        int buildsAfterReact = reactions.BuildCount;
        Assert.True(reactions.IsAnimating);
        for (int f = 0; f < 8; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterReact, reactions.BuildCount);
        host.AdvanceClock(1200);
        Assert.False(reactions.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);

        // 2. ButtonGroup: hovering across attached buttons runs with ZERO VDOM rebuilds
        var group = new ButtonGroup
        {
            Attached = true,
            Children =
            [
                new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Day")] },
                new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Week")] },
                new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Month")] },
            ],
        };
        host.Mount(new Div { Style = "padding: 16px;", Children = [group] });
        var btns = host.FindAll(e => e.Tag == "button");
        int groupBuilds = group.BuildCount;
        foreach (var btn in btns)
        {
            host.MoveTo(btn);
        }
        Assert.Equal(groupBuilds, group.BuildCount);

        // 3. ImageCompare: 25-sample drag runs with ZERO VDOM rebuilds
        var compare = new ImageCompare
        {
            InitialPosition = 0.5,
            Class = "w-full h-full",
            Before = new Div { Style = "width: 400px; height: 200px;", Children = [new UIText("Before")] },
            After = new Div { Style = "width: 400px; height: 200px;", Children = [new UIText("After")] },
        };
        host.Mount(new Div { Style = "width: 400px; height: 200px; padding: 16px;", Children = [compare] });
        var cmpEl = host.FindBySlot("arc-image-compare")!;
        var cmpRect = cmpEl.GetBoundingClientRect();
        int cmpBuilds = compare.BuildCount;
        host.PointerDown(cmpRect.Center);
        for (int i = 1; i <= 25; i++)
        {
            host.PointerMove(new Point(cmpRect.Left + cmpRect.Width * (0.5f + i * 0.015f), cmpRect.Center.Y));
        }
        Assert.Equal(cmpBuilds, compare.BuildCount);
        Assert.True(compare.CurrentPosition > 0.8);
        host.PointerUp(new Point(cmpRect.Left + cmpRect.Width * 0.875f, cmpRect.Center.Y));
        Assert.True(compare.CurrentPosition > 0.8);

        // 4. Uncontrolled Slider without ValueChanged/ShowValue: 25-sample drag runs with ZERO VDOM rebuilds
        var slider = new Slider
        {
            Min = 0,
            Max = 100,
            DefaultValue = 25,
            Class = "w-full",
        };
        host.Mount(new Div { Style = "width: 360px; padding: 16px;", Children = [slider] });
        var track = host.FindBySlot("arc-slider-track")!;
        var trackRect = track.GetBoundingClientRect();
        var sliderCtrl = host.FindBySlot("arc-slider")!;
        int sliderBuilds = slider.BuildCount;

        host.PointerDown(new Point(trackRect.Left + trackRect.Width * 0.25f, trackRect.Center.Y));
        for (int i = 1; i <= 25; i++)
        {
            host.PointerMove(new Point(trackRect.Left + trackRect.Width * (0.25f + i * 0.02f), trackRect.Center.Y));
        }
        Assert.Equal(sliderBuilds, slider.BuildCount);
        Assert.Equal("dragging", sliderCtrl.GetAttribute("data-state"));
        Assert.Equal("75", sliderCtrl.GetAttribute("aria-valuenow"));

        host.PointerUp(new Point(trackRect.Left + trackRect.Width * 0.75f, trackRect.Center.Y));
        Assert.Equal("idle", host.FindBySlot("arc-slider")!.GetAttribute("data-state"));
        Assert.Equal("75", host.FindBySlot("arc-slider")!.GetAttribute("aria-valuenow"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Table_ColumnResizeDrag_ZeroRebuildsDuringPointerMove_AndCommitsOnUp()
    {
        using var host = new ArcTestHost(width: 900f, height: 480f);
        var table = new Table
        {
            ResizableColumns = true,
            Columns =
            [
                new("Name", "name", Width: "180px"),
                new("Role", "role", Width: "140px"),
                new("Region", "region", Width: "140px"),
            ],
            Rows =
            [
                new("r1", new Dictionary<string, string> { ["name"] = "Ada", ["role"] = "Staff", ["region"] = "US" }),
                new("r2", new Dictionary<string, string> { ["name"] = "Grace", ["role"] = "Principal", ["region"] = "EU" }),
                new("r3", new Dictionary<string, string> { ["name"] = "Linus", ["role"] = "Lead", ["region"] = "APAC" }),
            ],
        };

        host.Mount(new Div { Style = "width: 820px; padding: 16px;", Children = [table] });
        var handles = host.FindAllBySlot("arc-table-resize-handle");
        Assert.NotEmpty(handles);

        var handle = handles[0];
        var handlePt = handle.GetBoundingClientRect().Center;
        var colCells = host.FindAll(e => e.GetAttribute("data-col-key") == "name");
        Assert.True(colCells.Count >= 4, $"Expected header + 3 body cells tagged with data-col-key=name, got {colCells.Count}.");
        float initialW = colCells[0].GetBoundingClientRect().Width;

        host.PointerDown(handlePt);
        int buildsDuringDrag = table.BuildCount;

        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(handlePt.X + i * 3f, handlePt.Y));
        }

        Assert.Equal(buildsDuringDrag, table.BuildCount);
        float liveW = colCells[0].GetBoundingClientRect().Width;
        Assert.True(liveW > initialW + 40f, $"Expected live imperative resize width > {initialW + 40f:0.0}px, got {liveW:0.0}px.");

        host.PointerUp(new Point(handlePt.X + 60f, handlePt.Y));
        var committedCells = host.FindAll(e => e.GetAttribute("data-col-key") == "name");
        float finalW = committedCells[0].GetBoundingClientRect().Width;
        Assert.True(finalW > initialW + 40f, $"Expected committed width > {initialW + 40f:0.0}px, got {finalW:0.0}px.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AdvancedDataGrid_ColumnResizeDrag_ZeroRebuildsDuringPointerMove_AndCommitsOnUp()
    {
        AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
        using var host = new ArcTestHost(width: 920f, height: 460f);
        var grid = new AdvDataGrid
        {
            Title = "Zero-Rebuild Resize",
            PageSize = 0,
            MaxHeight = 280f,
            Columns =
            [
                new AdvDataGridColumn("account", "Account", Width: 180f),
                new AdvDataGridColumn("owner", "Owner", Width: 150f),
                new AdvDataGridColumn("arr", "ARR", Width: 130f),
            ],
            Rows =
            [
                new AdvDataGridRow("r1", new Dictionary<string, string> { ["account"] = "Northwind", ["owner"] = "Owen", ["arr"] = "$9,600" }),
                new AdvDataGridRow("r2", new Dictionary<string, string> { ["account"] = "Lumen", ["owner"] = "Tyler", ["arr"] = "$37,800" }),
                new AdvDataGridRow("r3", new Dictionary<string, string> { ["account"] = "Aether", ["owner"] = "Nora", ["arr"] = "$52,400" }),
            ],
        };

        host.Mount(new Div { Style = "width: 860px; padding: 16px;", Children = [grid] });
        var handles = host.FindAll(e => (e.GetAttribute("class") ?? "").Contains("cursor-col-resize", StringComparison.Ordinal));
        Assert.NotEmpty(handles);

        var handlePt = handles[0].GetBoundingClientRect().Center;
        var colCells = host.FindAll(e => e.GetAttribute("data-col-key") == "account");
        Assert.True(colCells.Count >= 4, $"Expected header + 3 body cells for account column, got {colCells.Count}.");
        float initialW = colCells[0].GetBoundingClientRect().Width;

        host.PointerDown(handlePt);
        int buildsDuringDrag = grid.BuildCount;

        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(handlePt.X + i * 3f, handlePt.Y));
        }

        Assert.Equal(buildsDuringDrag, grid.BuildCount);
        float liveW = colCells[0].GetBoundingClientRect().Width;
        Assert.True(liveW > initialW + 40f, $"Expected live imperative resize width > {initialW + 40f:0.0}px, got {liveW:0.0}px.");

        host.PointerUp(new Point(handlePt.X + 60f, handlePt.Y));
        var finalCells = host.FindAll(e => e.GetAttribute("data-col-key") == "account");
        float finalW = finalCells[0].GetBoundingClientRect().Width;
        Assert.True(finalW > initialW + 40f, $"Expected committed resize width > {initialW + 40f:0.0}px, got {finalW:0.0}px.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ToastStack_SwipeToDismissAndDynamicExpandedHeight_ZeroDragRebuilds()
    {
        using var host = new ArcTestHost(width: 900f, height: 600f);
        var store = new ToastStore();
        var stack = new ToastStack
        {
            Store = store,
            Position = ToastPosition.BottomRight,
        };

        host.Mount(new Div { Style = "position: relative; width: 900px; height: 600px;", Children = [stack] });
        store.Show("Short notification", description: "Compact single-line status.", durationMs: 0);
        store.Show(
            "Detailed deployment summary",
            description: "Multi-line description covering canary rollout across us-east, eu-central, and ap-northeast regions with zero regressions detected in P99 latency.",
            durationMs: 0);
        host.Frame();
        host.AdvanceClock(520); // finish arc-toast-in entrance animation

        // Hover front toast to expand stack -> dynamic measured heights prevent overlap between tall and short cards
        var initialToasts = host.FindAllBySlot("arc-toast");
        Assert.Equal(2, initialToasts.Count);
        host.MoveTo(initialToasts[^1]);
        host.AdvanceClock(800); // finish Morph expand transition

        var toasts = host.FindAllBySlot("arc-toast");
        Assert.Equal(2, toasts.Count);
        var backRect = toasts[0].GetBoundingClientRect();
        var frontRect = toasts[1].GetBoundingClientRect();
        Assert.True(
            backRect.Bottom <= frontRect.Top + 2f || frontRect.Bottom <= backRect.Top + 2f,
            $"Expected expanded multi-line toasts not to overlap: front={frontRect}, back={backRect}.");

        // Horizontal swipe past dismiss threshold on front toast: 20 moves -> ZERO VDOM rebuilds during drag, then dismisses on up
        var startPt = new Point(frontRect.Left + 80f, frontRect.Center.Y);
        int buildsBeforeSwipe = stack.BuildCount;
        host.PointerDown(startPt);
        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 6f, startPt.Y));
        }
        Assert.Equal(buildsBeforeSwipe, stack.BuildCount);

        host.PointerUp(new Point(startPt.X + 120f, startPt.Y));
        Assert.Single(store.Entries);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ScrubInput_SubStepPointerMove_DeduplicatesRebuilds()
    {
        using var host = new ArcTestHost(width: 500f, height: 220f);
        double latest = 50;
        var scrub = new ScrubInput
        {
            Label = "Opacity",
            Minimum = 0,
            Maximum = 100,
            Step = 10,
            PixelsPerStep = 20,
            DefaultValue = 50,
            ValueChanged = v => latest = v,
        };

        host.Mount(new Div { Style = "width: 320px; padding: 16px;", Children = [scrub] });
        var handle = host.FindBySlot("arc-scrub-handle")!;
        var startPt = handle.GetBoundingClientRect().Center;

        host.PointerDown(startPt);
        int buildsAfterDown = scrub.BuildCount;

        // 15 sub-step pointer moves totaling +6px (< half of PixelsPerStep=20 -> still rounds to 50) must trigger ZERO rebuilds
        for (int i = 1; i <= 15; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 0.4f, startPt.Y));
        }
        Assert.Equal(buildsAfterDown, scrub.BuildCount);
        Assert.Equal(50.0, latest);

        // Moving past one full step (+24px -> 60) updates value cleanly
        host.PointerMove(new Point(startPt.X + 24f, startPt.Y));
        Assert.Equal(60.0, latest);

        host.PointerUp(new Point(startPt.X + 24f, startPt.Y));
        Assert.Empty(host.Diagnostics);
    }
}
