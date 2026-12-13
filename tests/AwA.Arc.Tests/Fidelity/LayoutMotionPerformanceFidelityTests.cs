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

    [Fact]
    public void AdvancedDataGrid_SelectionSpringAndHorizontalScroll_ZeroPerFrameRebuilds()
    {
        AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
        using var host = new ArcTestHost(width: 680f, height: 420f);
        var grid = new AdvDataGrid
        {
            Title = "Zero-Rebuild Overlay Spring",
            PageSize = 0,
            MaxHeight = 240f,
            ShowTotals = false,
            Columns =
            [
                new AdvDataGridColumn("account", "Account", Width: 180f, Pinned: true),
                new AdvDataGridColumn("owner", "Owner", Width: 180f),
                new AdvDataGridColumn("region", "Region", Width: 180f),
                new AdvDataGridColumn("stage", "Stage", Width: 180f),
                new AdvDataGridColumn("arr", "ARR", Width: 180f),
            ],
            Rows =
            [
                new AdvDataGridRow("r1", new Dictionary<string, string> { ["account"] = "Northwind", ["owner"] = "Owen", ["region"] = "NA", ["stage"] = "Won", ["arr"] = "$9,600" }),
                new AdvDataGridRow("r2", new Dictionary<string, string> { ["account"] = "Lumen", ["owner"] = "Tyler", ["region"] = "EU", ["stage"] = "Demo", ["arr"] = "$37,800" }),
                new AdvDataGridRow("r3", new Dictionary<string, string> { ["account"] = "Aether", ["owner"] = "Nora", ["region"] = "APAC", ["stage"] = "Trial", ["arr"] = "$52,400" }),
                new AdvDataGridRow("r4", new Dictionary<string, string> { ["account"] = "Helios", ["owner"] = "Mina", ["region"] = "NA", ["stage"] = "Negotiation", ["arr"] = "$84,000" }),
            ],
        };

        host.Mount(new Div { Style = "width: 620px; padding: 12px;", Children = [grid] });
        var ownerCells = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-cell" && e.GetAttribute("data-col-key") == "owner");
        var regionCells = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-cell" && e.GetAttribute("data-col-key") == "region");
        Assert.True(ownerCells.Count >= 4 && regionCells.Count >= 4);

        // Select first cell, then jump to a different cell -> SnappySpring overlay glide runs with ZERO VDOM rebuilds
        host.Click(ownerCells[0]);
        host.Click(regionCells[2]);
        Assert.True(grid.IsOverlayAnimating, "Expected AdvancedDataGrid selection/active overlay spring to animate on cell switch.");

        int buildsAtGlideStart = grid.BuildCount;
        for (int f = 0; f < 15; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAtGlideStart, grid.BuildCount);

        host.AdvanceClock(1200);
        Assert.False(grid.IsOverlayAnimating);
        Assert.Equal(buildsAtGlideStart, grid.BuildCount);

        // Horizontal scroll over the grid body must snap pinned overlays with ZERO VDOM rebuilds
        var scrollers = host.FindAll(e => (e.ClassName ?? string.Empty).Contains("overflow-auto", StringComparison.Ordinal));
        Assert.NotEmpty(scrollers);
        scrollers[0].ScrollController.JumpTo(120, 0);
        host.Frame();
        Assert.Equal(buildsAtGlideStart, grid.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FloatingButtonGroup_HoverAndPressGlider_ZeroRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 240f);
        var group = new FloatingButtonGroup
        {
            Variant = FloatingButtonGroupVariant.Floating,
            Items =
            [
                new FloatingButtonItem("bold", "Bold", ArcIcons.Bold),
                new FloatingButtonItem("italic", "Italic", ArcIcons.Italic),
                new FloatingButtonItem("code", "Code", ArcIcons.Code),
                new FloatingButtonItem("link", "Link", ArcIcons.Link),
            ],
        };

        host.Mount(new Div { Class = "p-8", Children = [group] });
        var items = host.FindAllBySlot("arc-floating-item");
        Assert.Equal(4, items.Count);
        var highlight = host.FindBySlot("arc-floating-highlight")!;
        Assert.NotNull(highlight);

        int buildsInitial = group.BuildCount;

        // First hover snaps cleanly without glide; subsequent hovers enable data-glide=true — all with 0 rebuilds
        host.MoveTo(items[0]);
        Assert.Equal("1", highlight.GetStyleOverride("opacity"));
        Assert.Null(highlight.GetAttribute("data-glide"));

        host.MoveTo(items[1]);
        Assert.Equal("true", highlight.GetAttribute("data-glide"));
        host.MoveTo(items[2]);
        host.MoveTo(items[3]);

        // Press and release -> data-pressing toggles imperatively with 0 rebuilds
        var center = items[2].GetBoundingClientRect().Center;
        host.PointerDown(center);
        Assert.Equal("true", highlight.GetAttribute("data-pressing"));
        host.PointerUp(center);
        Assert.Null(highlight.GetAttribute("data-pressing"));

        // Pointer leaves tray -> fades out with 0 rebuilds
        host.PointerMove(new Point(4f, 4f));
        Assert.Equal("0", highlight.GetStyleOverride("opacity"));
        Assert.Equal(buildsInitial, group.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExpandingSearch_MorphSpringExpandCollapseAndResultHover_ZeroPerFrameRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        var items = new ExpandingSearchItem[]
        {
            new("a", "Select", "Dropdown picker", "Inputs"),
            new("b", "Slider", "Range input", "Inputs"),
            new("c", "Switch", "Toggle control", "Inputs"),
        };

        var search = new ExpandingSearch
        {
            Label = "Search components",
            ExpandedWidth = 340,
            Items = items,
            Suggestions = items,
        };

        host.Mount(new Div { Class = "p-8", Children = [search] });
        var trigger = host.FindBySlot("arc-expanding-search-trigger")!;
        host.Click(trigger);

        Assert.True(search.IsAnimating, "Expected ExpandingSearch to animate width via ArcSpring.Morph on expand.");
        int buildsAfterExpand = search.BuildCount;

        for (int f = 0; f < 10; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterExpand, search.BuildCount);
        Assert.True(search.CurrentWidth > 80.0, $"Expected width expanding mid-spring, got {search.CurrentWidth:0.##}");

        host.AdvanceClock(1200);
        Assert.False(search.IsAnimating);
        Assert.InRange(search.CurrentWidth, 336.0, 344.0);
        Assert.Equal(buildsAfterExpand, search.BuildCount);

        // Hover across suggestion items and navigate with ArrowDown -> ZERO rebuilds!
        var rows = host.FindAllBySlot("arc-expanding-search-item");
        Assert.Equal(3, rows.Count);
        host.MoveTo(rows[1]);
        host.MoveTo(rows[2]);
        var input = host.FindBySlot("arc-expanding-search-input")!;
        host.KeyDown(input, PhysicalKey.ArrowDown);
        Assert.Equal(buildsAfterExpand, search.BuildCount);
        Assert.NotNull(host.FindBySlot("arc-list-highlight"));

        // Collapse via Escape -> springs smoothly back to circular width with ZERO per-frame rebuilds
        host.KeyDown(input, PhysicalKey.Escape);
        Assert.True(search.IsAnimating);
        int buildsAfterCollapse = search.BuildCount;
        for (int f = 0; f < 10; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterCollapse, search.BuildCount);
        host.AdvanceClock(1200);
        Assert.False(search.IsAnimating);
        Assert.InRange(search.CurrentWidth, 36.0, 52.0);
        Assert.Equal(buildsAfterCollapse, search.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MenusAndSelects_GlidingHighlightHoverAndKeyboard_ZeroRebuilds()
    {
        // 1. DropdownMenu / ArcMenuSurface
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            host.Mount(new Div
            {
                Class = "p-10",
                Children =
                [
                    new DropdownMenu
                    {
                        Trigger = new Button { Children = [new UIText("Actions")] },
                        Items =
                        [
                            new ArcMenuItem("edit", "Edit"),
                            new ArcMenuItem("dup", "Duplicate"),
                            new ArcMenuItem("del", "Delete", Danger: true),
                        ],
                    },
                ],
            });

            var trigger = host.FindAll(e => e.Tag == "button")[0];
            host.Click(trigger);
            var menuItems = host.FindAllBySlot("arc-menu-item");
            Assert.Equal(3, menuItems.Count);
            var glider = host.FindBySlot("arc-list-highlight")!;
            Assert.NotNull(glider);

            host.MoveTo(menuItems[0]);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Null(glider.GetAttribute("data-danger"));

            host.MoveTo(menuItems[2]);
            Assert.Equal("true", glider.GetAttribute("data-glide"));
            Assert.Equal("true", glider.GetAttribute("data-danger"));
            Assert.Empty(host.Diagnostics);
        }

        var options = new SelectOption[]
        {
            new("alpha", "Alpha"),
            new("beta", "Beta"),
            new("gamma", "Gamma"),
        };

        // 2. Select
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            string? picked = null;
            var select = new Select { Options = options, ValueChanged = v => picked = v };
            host.Mount(new Div { Class = "p-10 w-[260px]", Children = [select] });

            host.Click(host.FindBySlot("arc-select-trigger")!);
            var items = host.FindAllBySlot("arc-select-item");
            Assert.Equal(3, items.Count);
            var glider = host.FindBySlot("arc-list-highlight")!;
            int buildsWhenOpen = select.BuildCount;

            host.MoveTo(items[0]);
            host.MoveTo(items[1]);
            var list = host.FindBySlot("arc-select-list")!;
            host.KeyDown(list, PhysicalKey.ArrowDown); // moves active to index 2 ("gamma")
            Assert.Equal(buildsWhenOpen, select.BuildCount);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Equal("true", items[2].GetAttribute("data-highlighted"));

            host.KeyDown(list, PhysicalKey.Enter);
            Assert.Equal("gamma", picked);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Combobox
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            string? picked = null;
            var combo = new Combobox { Options = options, ValueChanged = v => picked = v };
            host.Mount(new Div { Class = "p-10 w-[260px]", Children = [combo] });

            host.Click(host.FindBySlot("arc-combobox-trigger")!);
            var items = host.FindAllBySlot("arc-combobox-item");
            Assert.Equal(3, items.Count);
            int buildsWhenOpen = combo.BuildCount;

            host.MoveTo(items[1]);
            host.MoveTo(items[2]);
            var search = host.FindBySlot("arc-combobox-search")!;
            host.KeyDown(search, PhysicalKey.ArrowUp); // moves active to index 1 ("beta")
            Assert.Equal(buildsWhenOpen, combo.BuildCount);
            Assert.Equal("true", items[1].GetAttribute("data-highlighted"));

            host.KeyDown(search, PhysicalKey.Enter);
            Assert.Equal("beta", picked);
            Assert.Empty(host.Diagnostics);
        }

        // 4. MorphSelect
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            string? picked = null;
            var morph = new MorphSelect
            {
                Options =
                [
                    new MorphSelectOption("one", "One", Group: "Numbers"),
                    new MorphSelectOption("two", "Two", Group: "Numbers"),
                    new MorphSelectOption("three", "Three", Group: "Numbers"),
                ],
                ValueChanged = v => picked = v,
            };
            host.Mount(new Div { Class = "p-10", Children = [morph] });

            host.Click(host.FindBySlot("arc-morph-select-trigger")!);
            var opts = host.FindAllBySlot("arc-morph-select-option");
            Assert.Equal(3, opts.Count);
            int buildsWhenOpen = morph.BuildCount;

            host.MoveTo(opts[0]);
            host.MoveTo(opts[1]);
            var list = host.FindBySlot("arc-morph-select-list")!;
            host.KeyDown(list, PhysicalKey.ArrowDown); // moves active to index 2 ("three")
            Assert.Equal(buildsWhenOpen, morph.BuildCount);
            Assert.Equal("true", opts[2].GetAttribute("data-highlighted"));

            host.KeyDown(list, PhysicalKey.Enter);
            Assert.Equal("three", picked);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ScrollArea_EdgeFade_AndMetricTicker_FlipRotate_ZeroPerFrameRebuilds()
    {
        // 1. ScrollArea edge fade masks update imperatively with 0 VDOM rebuilds
        using (var host = new ArcTestHost(width: 480f, height: 280f))
        {
            var scroller = new ScrollController();
            var scrollArea = new ScrollArea
            {
                ScrollController = scroller,
                MaxHeight = "120px",
                ShowFadeMask = true,
                Children = [new Div { Style = "height: 600px;", Children = [new UIText("Scrollable body")] }],
            };

            host.Mount(new Div { Style = "width: 320px; padding: 16px;", Children = [scrollArea] });
            var topFade = host.FindBySlot("arc-scroll-area-fade-top")!;
            var bottomFade = host.FindBySlot("arc-scroll-area-fade-bottom")!;
            Assert.Equal("0", topFade.GetStyleOverride("opacity"));
            Assert.Equal("1", bottomFade.GetStyleOverride("opacity"));

            int buildsInitial = scrollArea.BuildCount;
            foreach (double y in new[] { 60.0, 180.0, 320.0 })
            {
                scroller.JumpTo(0, y);
                host.Frame();
            }
            Assert.Equal(buildsInitial, scrollArea.BuildCount);
            Assert.Equal("1", topFade.GetStyleOverride("opacity"));
            Assert.Equal("1", bottomFade.GetStyleOverride("opacity"));

            scroller.JumpTo(0, scroller.MaxOffset.Y);
            host.Frame();
            Assert.Equal(buildsInitial, scrollArea.BuildCount);
            Assert.Equal("0", bottomFade.GetStyleOverride("opacity"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. MetricTicker auto-rotation uses zero-rebuild LayoutFlipAnimator
        using (var host = new ArcTestHost(width: 720f, height: 200f))
        {
            var ticker = new MetricTicker
            {
                AutoRotate = true,
                IntervalMs = 500,
                Items =
                [
                    new MetricTickerItem("rev", "Revenue", "$1.2M", 4.2),
                    new MetricTickerItem("usr", "Users", "48.3K", 1.8),
                    new MetricTickerItem("lat", "P99", "24ms", -3.1),
                    new MetricTickerItem("err", "Errors", "0.02%", -0.4),
                ],
            };

            host.Mount(new Div { Class = "p-6", Children = [ticker] });
            host.AdvanceClock(520);

            Assert.Equal("1", host.FindBySlot("arc-metric-ticker")!.GetAttribute("data-offset"));
            Assert.True(ticker.IsAnimating, "Expected MetricTicker rotation to play smooth FLIP spring.");
            int buildsAfterRotate = ticker.BuildCount;

            for (int f = 0; f < 10; f++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(buildsAfterRotate, ticker.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DateRangePicker_AndRating_HoverPreview_ZeroRebuilds()
    {
        // 1. DateRangePicker 84-day hover preview updates imperatively with 0 VDOM rebuilds
        using (var host = new ArcTestHost(width: 900f, height: 600f))
        {
            var picker = new DateRangePicker { ShowPresets = true };
            host.Mount(new Div { Class = "p-8 w-[320px]", Children = [picker] });

            host.Click(host.FindBySlot("arc-date-range-picker-trigger")!);
            var days = host.FindAllBySlot("arc-date-range-day");
            Assert.True(days.Count >= 42);

            // Pick a draft start date -> enters hover-preview range mode
            host.Click(days[10]);
            int buildsAfterStart = picker.BuildCount;

            for (int i = 11; i <= 18; i++)
            {
                host.MoveTo(days[i]);
            }
            Assert.Equal(buildsAfterStart, picker.BuildCount);
            Assert.Equal("true", days[18].GetAttribute("data-preview-selected"));
            Assert.Equal("true", days[14].GetAttribute("data-preview-in-range"));

            // Leaving the calendar clears hover preview with 0 rebuilds
            host.PointerMove(new Point(4f, 4f));
            Assert.Equal(buildsAfterStart, picker.BuildCount);
            Assert.Null(days[14].GetAttribute("data-preview-in-range"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. Rating star hover preview updates data-filled imperatively with 0 VDOM rebuilds
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            var rating = new Rating { DefaultValue = 2, Max = 5 };
            host.Mount(new Div { Class = "p-8", Children = [rating] });

            var stars = host.FindAllBySlot("arc-rating-star");
            Assert.Equal(5, stars.Count);
            Assert.Equal("true", stars[1].GetAttribute("data-filled"));
            Assert.Equal("false", stars[4].GetAttribute("data-filled"));

            int buildsInitial = rating.BuildCount;
            host.MoveTo(stars[4]);
            Assert.Equal(buildsInitial, rating.BuildCount);
            Assert.Equal("true", stars[4].GetAttribute("data-filled"));

            host.MoveTo(stars[0]);
            Assert.Equal(buildsInitial, rating.BuildCount);
            Assert.Equal("true", stars[0].GetAttribute("data-filled"));
            Assert.Equal("false", stars[1].GetAttribute("data-filled"));

            host.PointerMove(new Point(2f, 2f));
            Assert.Equal(buildsInitial, rating.BuildCount);
            Assert.Equal("true", stars[1].GetAttribute("data-filled"));
            Assert.Equal("false", stars[2].GetAttribute("data-filled"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PhoneInput_AndMoneyInput_DropdownHover_ZeroRebuilds()
    {
        // 1. PhoneInput country dropdown hover -> 0 outer PhoneInput rebuilds AND 0 virtual list rebuilds
        using (var host = new ArcTestHost(width: 640f, height: 520f))
        {
            var phone = new PhoneInput { DefaultCountry = "US" };
            host.Mount(new Div { Class = "p-8 w-[340px]", Children = [phone] });

            phone.OpenPicker();
            host.Frame();
            var options = host.FindAllBySlot("arc-phone-country-option");
            Assert.True(options.Count >= 4);

            int outerBuilds = phone.BuildCount;
            int listBuilds = phone.ListBuildCount;

            host.MoveTo(options[1]);
            host.MoveTo(options[2]);
            host.MoveTo(options[3]);

            Assert.Equal(outerBuilds, phone.BuildCount);
            Assert.Equal(listBuilds, phone.ListBuildCount);
            Assert.Equal("true", options[3].GetAttribute("data-active"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. MoneyInput currency menu hover & ArrowDown -> 0 MoneyInput DOM rebuilds
        using (var host = new ArcTestHost(width: 640f, height: 520f))
        {
            var money = new MoneyInput
            {
                DefaultCurrency = "USD",
                Currencies = ["USD", "EUR", "GBP", "JPY"],
            };
            host.Mount(new Div { Class = "p-8 w-[320px]", Children = [money] });

            money.OpenCurrencyMenu();
            host.Frame();
            var options = host.FindAllBySlot("arc-money-currency-option");
            Assert.Equal(4, options.Count);

            int buildsWhenOpen = money.SubtreeStats.DomBuilds;
            host.MoveTo(options[1]);
            host.MoveTo(options[2]);
            var list = host.FindBySlot("arc-money-currency-list")!;
            host.KeyDown(list, PhysicalKey.ArrowDown);

            Assert.Equal(buildsWhenOpen, money.SubtreeStats.DomBuilds);
            Assert.Equal("true", options[3].GetAttribute("data-active"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void MentionInput_SliderShowValue_AndBillingToggle_ZeroRebuildPaths()
    {
        // 1. MentionInput suggestion hover + ArrowDown -> 0 VDOM rebuilds
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var mention = new MentionInput
            {
                DefaultValue = new MentionValue("@"),
                People =
                [
                    new MentionPerson("u1", "Alice Chen", "Design"),
                    new MentionPerson("u2", "Bob Lin", "Engineering"),
                    new MentionPerson("u3", "Cara Park", "Product"),
                ],
            };
            host.Mount(new Div { Class = "p-8 w-[360px]", Children = [mention] });

            var rows = host.FindAllBySlot("arc-mention-suggestion-item");
            Assert.Equal(3, rows.Count);
            Assert.NotNull(host.FindBySlot("arc-list-highlight"));

            int buildsOpen = mention.BuildCount;
            host.MoveTo(rows[1]);
            host.MoveTo(rows[2]);
            Assert.Equal(buildsOpen, mention.BuildCount);
            Assert.Equal("true", rows[2].GetAttribute("data-highlighted"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. Slider with ShowValue = true uses imperative drag fast path (0 outer Slider rebuilds)
        using (var host = new ArcTestHost(width: 520f, height: 180f))
        {
            var slider = new Slider
            {
                DefaultValue = 20,
                Min = 0,
                Max = 100,
                Step = 1,
                ShowValue = true,
            };
            host.Mount(new Div { Class = "p-8 w-[360px]", Children = [slider] });

            var track = host.FindBySlot("arc-slider-track")!;
            var rect = track.GetBoundingClientRect();
            int buildsBeforeDrag = slider.BuildCount;

            host.PointerDown(new Point(rect.Left + rect.Width * 0.25f, rect.Center.Y));
            for (int i = 1; i <= 15; i++)
            {
                float frac = 0.25f + i * 0.04f;
                host.PointerMove(new Point(rect.Left + rect.Width * frac, rect.Center.Y));
            }
            Assert.Equal(buildsBeforeDrag, slider.BuildCount);
            Assert.Equal("85", host.FindBySlot("arc-slider-value")!.TextContent);
            host.PointerUp(new Point(rect.Left + rect.Width * 0.85f, rect.Center.Y));
            Assert.Empty(host.Diagnostics);
        }

        // 3. BillingToggle updates thumb imperatively without extra post-layout rebuild
        using (var host = new ArcTestHost(width: 520f, height: 180f))
        {
            var toggle = new BillingToggle { DefaultPeriod = BillingPeriod.Monthly };
            host.Mount(new Div { Class = "p-8", Children = [toggle] });

            var options = host.FindAllBySlot("arc-billing-option");
            Assert.Equal(2, options.Count);
            int buildsReady = toggle.BuildCount;

            host.Click(options[1]);
            Assert.Equal(buildsReady + 1, toggle.BuildCount);
            var thumb = host.FindBySlot("arc-billing-thumb")!;
            Assert.NotNull(thumb.GetStyleOverride("transform"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void RemainingPickers_GlidingHighlightHover_ZeroRebuilds()
    {
        var opts = new SelectOption[]
        {
            new("a", "Alpha"),
            new("b", "Beta"),
            new("c", "Gamma"),
        };

        // MultiSelect
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var ms = new MultiSelect { Options = opts };
            host.Mount(new Div { Class = "p-8 w-[280px]", Children = [ms] });
            host.Click(host.FindBySlot("arc-multi-select-trigger")!);
            var rows = host.FindAllBySlot("arc-multi-select-option");
            var glider = host.FindBySlot("arc-list-highlight")!;
            int builds = ms.BuildCount;
            host.MoveTo(rows[0]);
            host.MoveTo(rows[2]);
            Assert.Equal(builds, ms.BuildCount);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Equal("true", glider.GetAttribute("data-glide"));
            Assert.Empty(host.Diagnostics);
        }

        // TreeSelect
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var ts = new TreeSelect
            {
                Nodes =
                [
                    new TreeSelectNode("eng", "Engineering", Children:
                    [
                        new TreeSelectNode("fe", "Frontend"),
                        new TreeSelectNode("be", "Backend"),
                    ]),
                    new TreeSelectNode("des", "Design"),
                ],
            };
            host.Mount(new Div { Class = "p-8 w-[280px]", Children = [ts] });
            host.Click(host.FindBySlot("arc-tree-select-trigger")!);
            var rows = host.FindAll(e => e.Role == Role.TreeItem);
            Assert.True(rows.Count >= 3);
            var glider = host.FindBySlot("arc-list-highlight")!;
            int builds = ts.BuildCount;
            host.MoveTo(rows[0]);
            host.MoveTo(rows[2]);
            Assert.Equal(builds, ts.BuildCount);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Equal("true", glider.GetAttribute("data-glide"));
            Assert.Empty(host.Diagnostics);
        }

        // TimePicker
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var tp = new TimePicker { MinuteStep = 30 };
            host.Mount(new Div { Class = "p-8 w-[220px]", Children = [tp] });
            host.Click(host.FindBySlot("arc-time-picker-trigger")!);
            var rows = host.FindAllBySlot("arc-time-picker-option");
            Assert.True(rows.Count >= 4);
            var glider = host.FindBySlot("arc-list-highlight")!;
            int builds = tp.BuildCount;
            host.MoveTo(rows[0]);
            host.MoveTo(rows[2]);
            Assert.Equal(builds, tp.BuildCount);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Equal("true", glider.GetAttribute("data-glide"));
            Assert.Empty(host.Diagnostics);
        }

        // Cascader
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var cas = new Cascader
            {
                Options =
                [
                    new CascaderOption("na", "North America", Children: [new CascaderOption("us", "United States")]),
                    new CascaderOption("eu", "Europe", Children: [new CascaderOption("de", "Germany")]),
                    new CascaderOption("ap", "Asia Pacific"),
                ],
            };
            host.Mount(new Div { Class = "p-8 w-[260px]", Children = [cas] });
            host.Click(host.FindBySlot("arc-cascader-trigger")!);
            var rows = host.FindAllBySlot("arc-cascader-option");
            Assert.Equal(3, rows.Count);
            var glider = host.FindBySlot("arc-list-highlight")!;
            int builds = cas.BuildCount;
            host.MoveTo(rows[0]);
            host.MoveTo(rows[2]);
            Assert.Equal(builds, cas.BuildCount);
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Equal("true", glider.GetAttribute("data-glide"));
            Assert.Empty(host.Diagnostics);
        }
    }
}
