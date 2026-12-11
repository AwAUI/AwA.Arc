using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit.Abstractions;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class TreeTableFidelityTests(ITestOutputHelper output)
{
    private static readonly TreeTableColumn[] s_columns =
    [
        new("name", "Name", Sortable: true),
        new("owner", "Owner", Sortable: true, Width: "110px"),
        new("loc", "LOC", AlignRight: true, Sortable: true, Width: "88px"),
    ];

    private static readonly TreeTableRow[] s_sampleRows =
    [
        new("src", new Dictionary<string, string> { ["name"] = "src/", ["owner"] = "Core", ["loc"] = "42,800" },
            Icon: ArcIcons.Folder, Badge: "2",
            Children:
            [
                new("arc", new Dictionary<string, string> { ["name"] = "AwA.Arc", ["owner"] = "UI", ["loc"] = "26,400" },
                    Icon: ArcIcons.Folder, Badge: "2",
                    Children:
                    [
                        new("tt", new Dictionary<string, string> { ["name"] = "TreeTable.cs", ["owner"] = "Grace", ["loc"] = "1,420" }, Icon: ArcIcons.FileCode),
                        new("sp", new Dictionary<string, string> { ["name"] = "Springs.cs", ["owner"] = "Ada", ["loc"] = "980" }, Icon: ArcIcons.FileCode),
                    ]),
                new("charts", new Dictionary<string, string> { ["name"] = "Charts", ["owner"] = "Viz", ["loc"] = "6,150" }, Icon: ArcIcons.ChartBar),
            ]),
        new("tests", new Dictionary<string, string> { ["name"] = "tests/", ["owner"] = "QA", ["loc"] = "11,400" },
            Icon: ArcIcons.ShieldCheck, Badge: "1",
            Children:
            [
                new("unit", new Dictionary<string, string> { ["name"] = "UnitTests", ["owner"] = "Bot", ["loc"] = "8,900" }, Icon: ArcIcons.Check),
            ]),
        new("readme", new Dictionary<string, string> { ["name"] = "README.md", ["owner"] = "Docs", ["loc"] = "240" }, Icon: ArcIcons.FileCode),
    ];

    [Fact]
    public void TreeTableTokens_AndOklchPalette_MatchOfficialTKCodeArcSpecification()
    {
        // Regular density geometry (TKCode.Arc TreeTableToken.CalculateTokenValues)
        Assert.Equal(44.0, TreeTableTokens.RegularRowHeight);
        Assert.Equal(40.0, TreeTableTokens.RegularHeaderHeight);
        Assert.Equal(20.0, TreeTableTokens.RegularIndentWidth);
        Assert.Equal(24.0, TreeTableTokens.RegularChevronExtent);
        Assert.Equal(44.0, TreeTableTokens.RegularCheckColumnWidth);
        Assert.Equal(10.0, TreeTableTokens.RegularTreeCellMargin);
        Assert.Equal(12.0, TreeTableTokens.RegularCellInlinePadding);
        Assert.Equal(26.0, TreeTableTokens.RegularTableCornerRadius);

        // Compact density geometry (TKCode.Arc TreeTableToken.ApplyCompact)
        Assert.Equal(32.0, TreeTableTokens.CompactRowHeight);
        Assert.Equal(32.0, TreeTableTokens.CompactHeaderHeight);
        Assert.Equal(16.0, TreeTableTokens.CompactIndentWidth);
        Assert.Equal(20.0, TreeTableTokens.CompactChevronExtent);
        Assert.Equal(36.0, TreeTableTokens.CompactCheckColumnWidth);
        Assert.Equal(10.0, TreeTableTokens.CompactCellInlinePadding);
        Assert.Equal(16.0, TreeTableTokens.CompactTableCornerRadius);

        // OKLCH Light & Dark palettes are distinct and O(1) reference-cached
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });

        var lightRegular1 = TreeTableTokens.ResolvePalette(lightTokens, TreeTableDensity.Regular);
        var lightRegular2 = TreeTableTokens.ResolvePalette(lightTokens, TreeTableDensity.Regular);
        Assert.Same(lightRegular1, lightRegular2);

        var darkCompact = TreeTableTokens.ResolvePalette(darkTokens, TreeTableDensity.Compact);
        Assert.False(lightRegular1.IsDark);
        Assert.True(darkCompact.IsDark);
        Assert.Equal(44.0, lightRegular1.RowHeight);
        Assert.Equal(32.0, darkCompact.RowHeight);
        Assert.NotEqual(lightRegular1.StripeBgCss, darkCompact.StripeBgCss);
        Assert.NotEqual(lightRegular1.HeaderBgCss, darkCompact.HeaderBgCss);
        Assert.NotEqual(lightRegular1.GuideColorCss, darkCompact.GuideColorCss);
    }

    [Fact]
    public void TreeTable_ExpandAll_CollapseAll_AndGuides_WithActiveBranchHighlight()
    {
        using var host = new ArcTestHost(width: 760f, height: 520f);
        TreeTable? table = null;

        host.Mount(new TreeTable
        {
            Columns = s_columns,
            Rows = s_sampleRows,
            ShowGuides = true,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        // Initially collapsed: 3 root rows visible
        Assert.Equal(3, table!.TotalVisibleRowCount);
        Assert.Equal(3, host.FindAllBySlot("arc-tree-table-row").Count);

        // Header expand-all button expands every branch
        var expandAllBtn = host.FindBySlot("arc-tree-table-expand-all");
        Assert.NotNull(expandAllBtn);
        Assert.Equal("false", expandAllBtn!.GetAttribute("data-all-expanded"));

        host.Click(expandAllBtn);
        Assert.Equal(8, table.TotalVisibleRowCount);
        Assert.Equal("true", host.FindBySlot("arc-tree-table-expand-all")!.GetAttribute("data-all-expanded"));

        // Verify per-level vertical indent guides: depth 0 -> 0 guides, depth 1 -> 1 guide, depth 2 -> 2 guides
        var allGuides = host.FindAllBySlot("arc-tree-table-guide");
        // arc (1), tt (2), sp (2), charts (1), unit (1) => 7 guide hairlines total
        Assert.Equal(7, allGuides.Count);

        // Clicking an expanded parent sets active branch & highlights its descendant guides
        var arcRow = host.FindAllBySlot("arc-tree-table-row").Single(e => e.GetAttribute("data-row-id") == "arc");
        host.Click(arcRow);
        Assert.Equal("arc", table.ActiveBranchId);
        var activeGuides = host.FindAllBySlot("arc-tree-table-guide").Where(e => e.GetAttribute("data-active") == "true").ToList();
        Assert.Equal(2, activeGuides.Count); // tt and sp both have level-1 guide belonging to "arc"

        // Collapse all via header button returns to 3 root rows
        host.Click(host.FindBySlot("arc-tree-table-expand-all")!);
        Assert.Equal(3, table.TotalVisibleRowCount);
    }

    [Fact]
    public void TreeTable_CascadingSelection_AndTriStateIndeterminateCheckboxes()
    {
        using var host = new ArcTestHost(width: 760f, height: 520f);
        TreeTable? table = null;
        IReadOnlyList<string>? lastSelected = null;

        host.Mount(new TreeTable
        {
            Selectable = true,
            CascadeSelection = true,
            DefaultExpandedIds = ["src", "arc", "tests"],
            Columns = s_columns,
            Rows = s_sampleRows,
            SelectedIdsChanged = ids => lastSelected = ids,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        Assert.Equal(TreeTableCheckState.Unchecked, table!.GetCheckState("src"));

        // Click checkbox of "arc" -> cascades down to "tt" and "sp"; "src" becomes Indeterminate
        var rows = host.FindAllBySlot("arc-tree-table-row");
        int arcIdx = rows.ToList().FindIndex(e => e.GetAttribute("data-row-id") == "arc");
        var checkboxes = host.FindAllBySlot("arc-tree-table-checkbox");
        host.Click(checkboxes[arcIdx]);

        Assert.NotNull(lastSelected);
        Assert.Contains("arc", lastSelected!);
        Assert.Contains("tt", lastSelected!);
        Assert.Contains("sp", lastSelected!);
        Assert.DoesNotContain("src", lastSelected!);
        Assert.Equal(TreeTableCheckState.Checked, table.GetCheckState("arc"));
        Assert.Equal(TreeTableCheckState.Indeterminate, table.GetCheckState("src"));

        // Verify DOM ARIA mixed state on "src" checkbox and header select-all checkbox
        checkboxes = host.FindAllBySlot("arc-tree-table-checkbox");
        Assert.Equal("mixed", checkboxes[0].GetAttribute("aria-checked"));
        Assert.Equal("true", checkboxes[0].GetAttribute("data-indeterminate"));

        var selectAll = host.FindBySlot("arc-tree-table-select-all");
        Assert.NotNull(selectAll);
        Assert.Equal("mixed", selectAll!.GetAttribute("aria-checked"));

        // Select "charts" (the remaining child of "src") -> "src" normalizes to Checked!
        rows = host.FindAllBySlot("arc-tree-table-row");
        int chartsIdx = rows.ToList().FindIndex(e => e.GetAttribute("data-row-id") == "charts");
        host.Click(checkboxes[chartsIdx]);
        Assert.Equal(TreeTableCheckState.Checked, table.GetCheckState("src"));
        Assert.Contains("src", lastSelected!);

        // Click header Select All -> selects all 8 rows
        host.Click(host.FindBySlot("arc-tree-table-select-all")!);
        Assert.Equal(8, lastSelected!.Count);
        Assert.Equal("true", host.FindBySlot("arc-tree-table-select-all")!.GetAttribute("aria-checked"));

        // Click header Select All again -> clears selection
        host.Click(host.FindBySlot("arc-tree-table-select-all")!);
        Assert.Empty(lastSelected!);
        Assert.Equal("false", host.FindBySlot("arc-tree-table-select-all")!.GetAttribute("aria-checked"));
    }

    [Fact]
    public void TreeTable_HierarchyPreservingNumericSort_AndAncestorPreservingSearch()
    {
        using var host = new ArcTestHost(width: 760f, height: 520f);
        TreeTable? table = null;

        host.Mount(new TreeTable
        {
            ShowSearch = true,
            DefaultExpandedIds = ["src", "arc", "tests"],
            Columns = s_columns,
            Rows = s_sampleRows,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);

        // Sort by LOC (3rd column, comma-formatted numbers: 240 < 11,400 < 42,800)
        var sortBtns = host.FindAllBySlot("arc-tree-table-sort");
        Assert.Equal(3, sortBtns.Count);
        host.Click(sortBtns[2]); // LOC ascending

        var rows = host.FindAllBySlot("arc-tree-table-row");
        Assert.Equal("readme", rows[0].GetAttribute("data-row-id")); // 240
        Assert.Equal("tests", rows[1].GetAttribute("data-row-id"));  // 11,400
        Assert.Equal("unit", rows[2].GetAttribute("data-row-id"));   // child of tests stays under tests!
        Assert.Equal("src", rows[3].GetAttribute("data-row-id"));    // 42,800

        // Search for "Springs" -> keeps "sp" AND its ancestors "src" and "arc" even if collapsed!
        table!.CollapseAll();
        host.Frame();
        Assert.Equal(3, table.TotalVisibleRowCount);

        table.SetFilterQuery("Springs");
        host.Frame();
        var filteredRows = host.FindAllBySlot("arc-tree-table-row");
        Assert.Equal(3, filteredRows.Count);
        Assert.Equal("src", filteredRows[0].GetAttribute("data-row-id"));
        Assert.Equal("arc", filteredRows[1].GetAttribute("data-row-id"));
        Assert.Equal("sp", filteredRows[2].GetAttribute("data-row-id"));

        // Clear search button restores full tree
        var clearBtn = host.FindBySlot("arc-tree-table-search-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn!);
        Assert.Equal(3, table.TotalVisibleRowCount);
    }

    [Fact]
    public void TreeTable_FullKeyboardTreegridNavigation()
    {
        using var host = new ArcTestHost(width: 760f, height: 520f);
        TreeTable? table = null;
        TreeTableRow? activated = null;

        host.Mount(new TreeTable
        {
            Selectable = true,
            Columns = s_columns,
            Rows = s_sampleRows,
            OnRowActivated = r => activated = r,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        var srcRow = host.FindAllBySlot("arc-tree-table-row")[0];

        // ArrowRight on collapsed parent expands it
        host.KeyDown(srcRow, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(5, table!.TotalVisibleRowCount);

        // ArrowRight on already-expanded parent descends to its first child ("arc")
        srcRow = host.FindAllBySlot("arc-tree-table-row")[0];
        host.KeyDown(srcRow, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("arc", table.FocusedRowId);

        // ArrowLeft on collapsed child ascends to parent ("src")
        var arcRow = host.FindAllBySlot("arc-tree-table-row")[1];
        host.KeyDown(arcRow, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("src", table.FocusedRowId);

        // End jumps to last visible row ("readme"), Home jumps back to first ("src")
        srcRow = host.FindAllBySlot("arc-tree-table-row")[0];
        host.KeyDown(srcRow, PhysicalKey.End, "End");
        Assert.Equal("readme", table.FocusedRowId);

        var lastRow = host.FindAllBySlot("arc-tree-table-row")[^1];
        host.KeyDown(lastRow, PhysicalKey.Home, "Home");
        Assert.Equal("src", table.FocusedRowId);

        // Space toggles selection; Enter activates row
        host.KeyDown(srcRow, PhysicalKey.Space, " ");
        Assert.Equal(TreeTableCheckState.Checked, table.GetCheckState("src"));

        host.KeyDown(srcRow, PhysicalKey.Enter, "Enter");
        Assert.NotNull(activated);
        Assert.Equal("src", activated!.Id);
    }

    [Fact]
    public void TreeTable_2000NodeDeepTree_VirtualizesRows_AndExpandsCollapsesSubMillisecond()
    {
        // Build a 2,000-node 3-level tree: 20 roots * (1 + 9 groups * (1 + 10 leaves)) = 2,000 nodes
        var roots = new TreeTableRow[20];
        var allExpandable = new List<string>(200);
        for (int r = 0; r < 20; r++)
        {
            string rootId = FormattableString.Invariant($"r-{r:D2}");
            allExpandable.Add(rootId);
            var groups = new TreeTableRow[9];
            for (int g = 0; g < 9; g++)
            {
                string groupId = FormattableString.Invariant($"{rootId}-g-{g:D2}");
                allExpandable.Add(groupId);
                var leaves = new TreeTableRow[10];
                for (int l = 0; l < 10; l++)
                {
                    string leafId = FormattableString.Invariant($"{groupId}-l-{l:D2}");
                    leaves[l] = new TreeTableRow(
                        leafId,
                        new Dictionary<string, string>
                        {
                            ["name"] = FormattableString.Invariant($"Leaf {r}-{g}-{l}"),
                            ["owner"] = "Team",
                            ["loc"] = (100 + l * 10).ToString(CultureInfo.InvariantCulture),
                        });
                }
                groups[g] = new TreeTableRow(
                    groupId,
                    new Dictionary<string, string> { ["name"] = FormattableString.Invariant($"Group {r}-{g}"), ["owner"] = "Team", ["loc"] = "1000" },
                    Children: leaves);
            }
            roots[r] = new TreeTableRow(
                rootId,
                new Dictionary<string, string> { ["name"] = FormattableString.Invariant($"Root {r}"), ["owner"] = "Platform", ["loc"] = "9000" },
                Children: groups);
        }

        using var host = new ArcTestHost(width: 820f, height: 540f);
        TreeTable? table = null;

        var mountSw = Stopwatch.StartNew();
        host.Mount(new TreeTable
        {
            Selectable = true,
            Virtualized = true,
            ViewportHeight = 440.0,
            Overscan = 4,
            DefaultExpandedIds = allExpandable,
            Columns = s_columns,
            Rows = roots,
            OnReady = t => table = t,
        });
        mountSw.Stop();

        Assert.NotNull(table);
        Assert.True(table!.IsVirtualized);
        Assert.Equal(2000, table.TotalVisibleRowCount);

        // CRITICAL: Only ~15-25 DOM rows materialized for 2,000 visible rows!
        int domRows = host.FindAllBySlot("arc-tree-table-row").Count;
        Assert.Equal(table.RealizedRowCount, domRows);
        Assert.InRange(domRows, 10, 26);

        // Scroll mid-tree: verifies projection cache hit (ProjectionCount does NOT increment during scroll!)
        int projectionsBeforeScroll = table.ProjectionCount;
        var scrollSw = Stopwatch.StartNew();
        table.ScrollToOffset(22000.0); // ~row 500
        host.Frame();
        scrollSw.Stop();

        Assert.Equal(projectionsBeforeScroll, table.ProjectionCount);
        Assert.True(table.RealizedFirstIndex >= 490 && table.RealizedFirstIndex <= 505,
            $"Expected realized window near row 500, got {table.RealizedFirstIndex}..{table.RealizedLastIndex}");
        Assert.InRange(host.FindAllBySlot("arc-tree-table-row").Count, 10, 26);

        // Measure pure projection + single-frame expand/collapse latency on 2,000-node tree
        table.ScrollToOffset(0.0);
        host.Root.RunFrame();
        table.CollapseRow("r-00");
        host.Root.RunFrame();
        table.ExpandRow("r-00");
        host.Root.RunFrame();

        // 1. Sub-millisecond tree projection benchmark (2,000-node expand/collapse)
        var projEngine = new TreeTableProjectionEngine();
        var overrides = new Dictionary<string, bool>(StringComparer.Ordinal);
        projEngine.EnsureProjected(roots, null, TreeTableSortDirection.None, "", null, allExpandable, overrides, 0);
        const int projIters = 100;
        var projSw = Stopwatch.StartNew();
        for (int i = 0; i < projIters; i++)
        {
            overrides["r-00"] = false;
            projEngine.EnsureProjected(roots, null, TreeTableSortDirection.None, "", null, allExpandable, overrides, i * 2 + 1);
            overrides["r-00"] = true;
            projEngine.EnsureProjected(roots, null, TreeTableSortDirection.None, "", null, allExpandable, overrides, i * 2 + 2);
        }
        projSw.Stop();
        double avgProjectionMs = projSw.Elapsed.TotalMilliseconds / (projIters * 2);

        // 2. Full UI frame expand/collapse (1 single RunFrame per toggle, avoiding 20-frame CSS transition drain)
        const int toggleIters = 10;
        var toggleSw = Stopwatch.StartNew();
        for (int i = 0; i < toggleIters; i++)
        {
            table.CollapseRow("r-00");
            host.Root.RunFrame();
            table.ExpandRow("r-00");
            host.Root.RunFrame();
        }
        toggleSw.Stop();
        double avgFrameToggleMs = toggleSw.Elapsed.TotalMilliseconds / (toggleIters * 2);

        output.WriteLine(
            $"2000-node TreeTable: mount={mountSw.Elapsed.TotalMilliseconds:F2}ms, " +
            $"realized={domRows}/2000 DOM rows, scrollTo500={scrollSw.Elapsed.TotalMilliseconds:F2}ms (0 re-projections), " +
            $"avgProjection={avgProjectionMs:F3}ms, avgFrameToggle={avgFrameToggleMs:F2}ms");

        Assert.True(avgProjectionMs < 1.0, $"Expected sub-millisecond 2,000-node projection, got {avgProjectionMs:F3}ms");
        Assert.True(avgFrameToggleMs < 15.0, $"Expected fast single-frame expand/collapse on 2,000-node virtualized tree, got {avgFrameToggleMs:F2}ms");
    }

    [Fact]
    public void TreeTable_MotionCompliance_LightDarkRendering_AndGalleryRegistration()
    {
        // Verify Gallery demo override is registered
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "tree-table");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        // Verify Light + Dark software rendering and MotionLevel attributes
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            ArcTheme.Apply(t => t.Dark(appearance == ArcAppearance.Dark));
            using var host = new ArcTestHost(width: 760f, height: 480f);
            host.Mount(new TreeTable
            {
                Selectable = true,
                Striped = true,
                ShowSearch = true,
                ShowGuides = true,
                DefaultExpandedIds = ["src", "arc"],
                MotionLevelOverride = appearance == ArcAppearance.Dark ? ArcMotionLevel.Reduced : ArcMotionLevel.Off,
                Columns = s_columns,
                Rows = s_sampleRows,
            });

            var root = host.FindBySlot("arc-tree-table");
            Assert.NotNull(root);
            Assert.Equal(appearance == ArcAppearance.Dark ? "reduced" : "off", root!.GetAttribute("data-motion"));

            using var bmp = host.RenderBitmap();
            int nonBlank = ArcTestHost.CountNonColorPixels(bmp, appearance == ArcAppearance.Dark ? Color.Black : Color.White);
            Assert.True(nonBlank >= 1000, $"Expected rich rendered TreeTable in {appearance} mode, got {nonBlank} pixels.");
        }

        // Restore default Light theme
        ArcTheme.Apply(t => t.Dark(false));
    }

    [Fact]
    public void TreeTable_SortFlipAnimation_GlidesSmoothlyWithZeroRebuilds_AndSettlesCleanly()
    {
        using var host = new ArcTestHost(width: 760f, height: 520f);
        TreeTable? table = null;

        host.Mount(new TreeTable
        {
            DefaultExpandedIds = ["src", "arc", "tests"],
            Columns = s_columns,
            Rows = s_sampleRows,
            MotionLevelOverride = ArcMotionLevel.Full,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        Assert.False(table!.HasActiveAnimationTimer);

        // Sort by LOC ascending -> "readme" moves from bottom to top, "src" moves down
        var sortBtns = host.FindAllBySlot("arc-tree-table-sort");
        host.Click(sortBtns[2]);

        Assert.True(table.HasActiveAnimationTimer);
        double initialReadmeOffset = table.GetRowFlipOffset("readme");
        Assert.True(initialReadmeOffset > 50.0, $"Expected readme moving up to have positive FLIP offset, got {initialReadmeOffset:F2}");

        int buildsAfterSort = table.BuildCount;
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16.0);
        }

        Assert.False(table.HasActiveAnimationTimer);
        Assert.Equal(0.0, table.GetRowFlipOffset("readme"));
        Assert.Equal(buildsAfterSort, table.BuildCount);
    }
}
