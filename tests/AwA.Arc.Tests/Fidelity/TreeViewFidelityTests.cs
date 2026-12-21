using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class TreeViewFidelityTests
{
    private static readonly TreeNodeItem[] s_sampleTree =
    [
        new("src", "src/AwA.Arc", ArcIcons.Folder,
        [
            new("pickers", "Pickers", ArcIcons.Folder,
            [
                new("cal", "Calendar.cs", ArcIcons.FileCode),
                new("dp", "DatePicker.cs", ArcIcons.FileCode),
                new("cp", "ColorPicker.cs", ArcIcons.FileCode),
            ]),
            new("charts", "Charts", ArcIcons.Folder,
            [
                new("bar", "BarChart.cs", ArcIcons.FileCode),
                new("line", "LineChart.cs", ArcIcons.FileCode),
            ]),
            new("readme", "README.md", ArcIcons.FileText),
        ]),
    ];

    [Fact]
    public void GlidingHighlight_And_ChevronSpring_AnimateWithZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 480f, height: 520f);
        TreeView? tree = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[360px]",
            Children =
            [
                new TreeView
                {
                    Items = s_sampleTree,
                    DefaultExpandedIds = ["src", "pickers"],
                    MotionLevel = ArcMotionLevel.Full,
                    OnReady = t => tree = t,
                },
            ],
        });

        Assert.NotNull(tree);
        Assert.False(tree!.IsAnimationLoopActive);
        Assert.NotNull(host.FindBySlot("arc-tree-highlight"));
        Assert.NotEmpty(host.FindAllBySlot("arc-tree-guide"));

        // Select first row -> highlight snaps/positions
        var rows = host.FindAllBySlot("arc-tree-item");
        Assert.Equal(7, rows.Count);
        host.Click(rows[2]); // Calendar.cs
        float yFirst = tree.HighlightY;

        // Select a row further down -> highlight glides smoothly on 60Hz spring with ZERO DOM rebuilds!
        host.Click(rows[4]); // ColorPicker.cs
        Assert.True(tree.IsAnimationLoopActive);
        int buildsAfterSelect = tree.BuildCount;

        for (int i = 0; i < 40; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(buildsAfterSelect, tree.BuildCount);
        Assert.True(tree.HighlightY > yFirst + 20f, $"yFirst={yFirst} hlY={tree.HighlightY} ticks={tree.FrameTickCount} active={tree.IsAnimationLoopActive}");

        // Settles cleanly -> zero idle timers!
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(tree.IsAnimationLoopActive);
    }

    [Fact]
    public void KeyboardNavigation_WalksExpandsAndCollapsesTree()
    {
        using var host = new ArcTestHost(width: 480f, height: 520f);
        string? lastSelected = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[360px]",
            Children =
            [
                new TreeView
                {
                    Items = s_sampleTree,
                    MotionLevel = ArcMotionLevel.Off,
                    SelectedIdChanged = id => lastSelected = id,
                },
            ],
        });

        var rows = host.FindAllBySlot("arc-tree-item");
        Assert.Single(rows);
        rows[0].Focus();
        host.Frame();

        // ArrowRight expands "src"
        host.KeyDown(rows[0], PhysicalKey.ArrowRight, "ArrowRight");
        rows = host.FindAllBySlot("arc-tree-item");
        Assert.Equal(4, rows.Count);

        // ArrowDown moves to "pickers"
        host.KeyDown(rows[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("pickers", lastSelected);

        // ArrowLeft on collapsed child jumps back to parent "src"
        host.KeyDown(rows[1], PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("src", lastSelected);

        // ArrowLeft on expanded "src" collapses it
        host.KeyDown(rows[0], PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Single(host.FindAllBySlot("arc-tree-item"));
    }

    [Fact]
    public void RendersCrispPixels_InLightAndDarkThemes()
    {
        foreach (var dark in new[] { false, true })
        {
            using var host = new ArcTestHost(width: 460f, height: 480f, resetTheme: false);
            ArcThemeManager.ApplyToRoot(host.Root, ArcThemeState.Default with { Appearance = dark ? ArcAppearance.Dark : ArcAppearance.Light });

            host.Mount(new Div
            {
                Class = "p-4 w-[360px]",
                Children =
                [
                    new TreeView
                    {
                        Items = s_sampleTree,
                        DefaultExpandedIds = ["src", "pickers"],
                        SelectedId = "dp",
                        MotionLevel = ArcMotionLevel.Off,
                    },
                ],
            });

            var bg = dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(bg);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, bg) > 1200);
        }
    }

    [Fact]
    public void ExpandAndCollapse_AnimateRowHeightAccordionSmoothly_AndCleanupExitingRows()
    {
        using var host = new ArcTestHost(width: 480f, height: 520f);
        TreeView? tree = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[360px]",
            Children =
            [
                new TreeView
                {
                    Items = s_sampleTree,
                    DefaultExpandedIds = ["src"],
                    MotionLevel = ArcMotionLevel.Full,
                    OnReady = t => tree = t,
                },
            ],
        });

        Assert.NotNull(tree);
        Assert.False(tree!.IsAnimationLoopActive);

        // Expand "pickers" -> newly revealed children start from height 0px and grow smoothly to 38px!
        var pickersRow = host.FindAllBySlot("arc-tree-item")[1];
        host.Click(pickersRow);
        Assert.True(tree.IsAnimationLoopActive);
        Assert.True(tree.GetRowAnimatedHeight("cal") < 5.0, $"Expected newly expanding row to start near 0px, got {tree.GetRowAnimatedHeight("cal"):F2}");

        int buildsAfterExpand = tree.BuildCount;
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16.0);
        }
        Assert.False(tree.IsAnimationLoopActive);
        Assert.Equal(38.0, tree.GetRowAnimatedHeight("cal"));
        Assert.Equal(buildsAfterExpand, tree.BuildCount);

        // Collapse "pickers" -> children animate smoothly from 38px -> 0px as exiting rows, then unmount cleanly!
        host.Click(host.FindAllBySlot("arc-tree-item")[1]);
        Assert.Equal(4, host.FindAllBySlot("arc-tree-item").Count); // Live items immediately updated
        Assert.Equal(3, tree.ExitingRowCount); // 3 children smoothly collapsing
        Assert.True(tree.IsAnimationLoopActive);

        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16.0);
        }
        Assert.Equal(0, tree.ExitingRowCount);
        Assert.False(tree.IsAnimationLoopActive);
    }
}
