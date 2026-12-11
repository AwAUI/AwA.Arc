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
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class PropertyGridFidelityTests(ITestOutputHelper output)
{
    private static readonly PropertyGridItem[] s_sampleItems =
    [
        new("title", "Title", PropertyGridKind.Text, "Arc Card", "General", "Heading displayed inside the preview.", DefaultValue: "Arc Card"),
        new("enabled", "Enabled", PropertyGridKind.Boolean, true, "General", "Toggles active state.", DefaultValue: true),
        new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout", "Horizontal content alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
        new("padding", "Padding", PropertyGridKind.Slider, 16.0, "Layout", "Inner spacing.", DefaultValue: 16.0, Min: 0, Max: 48, Step: 4, Unit: "px"),
        new("radius", "Corner radius", PropertyGridKind.Number, 12.0, "Appearance", "Panel corner radius.", DefaultValue: 12.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
        new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance", "Hex accent color.", DefaultValue: "#2F6BFF"),
        new("runtime", "Runtime", PropertyGridKind.ReadOnly, ".NET 11 AOT", "Diagnostics", "Execution runtime.") { TypeName = "RuntimeInfo" },
    ];

    [Fact]
    public void PropertyGridTokens_AndOklchPalette_MatchOfficialTKCodeArcSpecification()
    {
        // Regular density geometry (TKCode.Arc PropertyGridToken / PropertyGridItemToken / PropertyGridCategoryItemToken)
        Assert.Equal(40.0, PropertyGridTokens.RegularRowHeight);
        Assert.Equal(34.0, PropertyGridTokens.RegularCategoryHeaderHeight);
        Assert.Equal(76.0, PropertyGridTokens.RegularDescriptionHeight);
        Assert.Equal(140.0, PropertyGridTokens.DefaultLabelWidth);
        Assert.Equal(64.0, PropertyGridTokens.MinLabelWidth);
        Assert.Equal(96.0, PropertyGridTokens.MinEditorWidth);
        Assert.Equal(7.0, PropertyGridTokens.SplitterWidth);
        Assert.Equal(14.0, PropertyGridTokens.ChevronSize);

        // Compact density geometry (TKCode.Arc ApplyCompact)
        Assert.Equal(30.0, PropertyGridTokens.CompactRowHeight);
        Assert.Equal(28.0, PropertyGridTokens.CompactCategoryHeaderHeight);
        Assert.Equal(56.0, PropertyGridTokens.CompactDescriptionHeight);
        Assert.Equal(128.0, PropertyGridTokens.CompactDefaultLabelWidth);

        // Light & Dark OKLCH palettes are distinct and O(1) reference-cached
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });

        var light1 = PropertyGridTokens.ResolvePalette(lightTokens, PropertyGridDensity.Regular);
        var light2 = PropertyGridTokens.ResolvePalette(lightTokens, PropertyGridDensity.Regular);
        Assert.Same(light1, light2);

        var darkCompact = PropertyGridTokens.ResolvePalette(darkTokens, PropertyGridDensity.Compact);
        Assert.False(light1.IsDark);
        Assert.True(darkCompact.IsDark);
        Assert.Equal(40.0, light1.RowHeight);
        Assert.Equal(30.0, darkCompact.RowHeight);
        Assert.NotEqual(light1.CategoryHeaderBgCss, darkCompact.CategoryHeaderBgCss);
        Assert.NotEqual(light1.SelectedRowBgCss, darkCompact.SelectedRowBgCss);
        Assert.NotEqual(light1.DescriptionBgCss, darkCompact.DescriptionBgCss);
    }

    [Fact]
    public void PropertyGrid_SortModes_CategorizedAndAlphabetical_AndInstantSearch()
    {
        using var host = new ArcTestHost(width: 560f, height: 640f);
        PropertyGrid? grid = null;

        host.Mount(new PropertyGrid
        {
            Title = "Inspector",
            Items = s_sampleItems,
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);
        Assert.Equal(PropertyGridSortMode.Categorized, grid!.ActiveSortMode);
        Assert.Equal(4, host.FindAllBySlot("arc-property-grid-category").Count);
        Assert.Equal(7, host.FindAllBySlot("arc-property-grid-row").Count);

        // Switch to Alphabetical sort mode via toolbar button
        var alphaBtn = host.FindBySlot("arc-property-grid-sort-alphabetical");
        Assert.NotNull(alphaBtn);
        host.Click(alphaBtn!);
        Assert.Equal(PropertyGridSortMode.Alphabetical, grid.ActiveSortMode);
        Assert.Equal("alphabetical", host.FindBySlot("arc-property-grid")!.GetAttribute("data-sort-mode"));
        Assert.Empty(host.FindAllBySlot("arc-property-grid-category"));

        var alphaRows = host.FindAllBySlot("arc-property-grid-row");
        Assert.Equal(7, alphaRows.Count);
        // Alphabetical by Label: Accent tint, Alignment, Corner radius, Enabled, Padding, Runtime, Title
        Assert.Equal("accent", alphaRows[0].GetAttribute("data-key"));
        Assert.Equal("align", alphaRows[1].GetAttribute("data-key"));
        Assert.Equal("radius", alphaRows[2].GetAttribute("data-key"));
        Assert.Equal("title", alphaRows[^1].GetAttribute("data-key"));

        // Switch back to Categorized
        host.Click(host.FindBySlot("arc-property-grid-sort-categorized")!);
        Assert.Equal(4, host.FindAllBySlot("arc-property-grid-category").Count);

        // Collapse all, then search for "radius" -> matching category auto-expands!
        grid.CollapseAll();
        host.Frame();
        Assert.Equal(0, grid.RealizedRowCount);

        grid.SetFilterText("radius");
        host.Frame();
        Assert.Equal(1, grid.TotalMatchedCount);
        Assert.Equal(1, grid.RealizedRowCount);
        Assert.Equal("radius", host.FindBySlot("arc-property-grid-row")!.GetAttribute("data-key"));

        // Clear search button restores full view
        var clearBtn = host.FindBySlot("arc-property-grid-search-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn!);
        Assert.Equal(7, grid.TotalMatchedCount);

        // Non-matching search displays empty state
        grid.SetFilterText("zzzz-no-such-prop");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-property-grid-empty"));
        Assert.Equal(0, grid.RealizedRowCount);
    }

    [Fact]
    public void PropertyGrid_LazyCollapsedCategories_DoNotMountHiddenRows()
    {
        var items = new List<PropertyGridItem>(30);
        string[] cats = ["Transform", "Material", "Lighting"];
        for (int c = 0; c < cats.Length; c++)
        {
            for (int i = 0; i < 10; i++)
            {
                items.Add(new PropertyGridItem(
                    $"p-{c}-{i}",
                    $"{cats[c]} Prop {i}",
                    PropertyGridKind.Number,
                    (double)i,
                    cats[c],
                    DefaultValue: (double)i));
            }
        }

        using var host = new ArcTestHost(width: 560f, height: 640f);
        PropertyGrid? grid = null;

        host.Mount(new PropertyGrid
        {
            Items = items,
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);
        Assert.Equal(30, grid!.RealizedRowCount);
        Assert.Equal(30, host.FindAllBySlot("arc-property-grid-row").Count);

        // Collapse first category -> 10 rows unmounted immediately!
        var catBtns = host.FindAllBySlot("arc-property-grid-category");
        Assert.Equal(3, catBtns.Count);
        host.Click(catBtns[0]);
        Assert.Equal(20, grid.RealizedRowCount);
        Assert.Equal(20, host.FindAllBySlot("arc-property-grid-row").Count);
        Assert.Equal(30, grid.TotalMatchedCount);

        // CollapseAll via toolbar button -> 0 rows mounted!
        grid.CollapseAll();
        host.Frame();
        Assert.Equal(0, grid.RealizedRowCount);
        Assert.Empty(host.FindAllBySlot("arc-property-grid-row"));

        // ExpandAll -> all 30 rows realized again
        grid.ExpandAll();
        host.Frame();
        Assert.Equal(30, grid.RealizedRowCount);
        Assert.Equal(30, host.FindAllBySlot("arc-property-grid-row").Count);
    }

    [Fact]
    public void PropertyGrid_AllTypedEditors_ModifiedDot_Reset_AndCustomEditorFactory()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        var changes = new List<(string Key, object? Value)>();
        PropertyGrid? grid = null;

        var items = new PropertyGridItem[]
        {
            new("enabled", "Enabled", PropertyGridKind.Boolean, true, "General", "Bool toggle.", DefaultValue: true),
            new("align", "Alignment", PropertyGridKind.Choice, "Center", "General", "Alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
            new("radius", "Radius", PropertyGridKind.Number, 12.0, "Layout", "Corner radius.", DefaultValue: 12.0, Min: 0, Max: 16, Step: 4, Unit: "px"),
            new("tint", "Tint", PropertyGridKind.Color, "#2F6BFF", "Appearance", "Color swatch.", DefaultValue: "#2F6BFF"),
            new("custom", "Preset", PropertyGridKind.Text, "Low", "Appearance", "Custom editor.", DefaultValue: "Low") { EditorKey = "preset" },
            new("ro", "Runtime", PropertyGridKind.ReadOnly, "NativeAOT", "Info", "Read-only field."),
        };

        host.Mount(new PropertyGrid
        {
            Items = items,
            PropertyChanged = (k, v) => changes.Add((k, v)),
            OnReady = g => grid = g,
            CustomEditor = ctx =>
            {
                if (ctx.Item.EditorKey != "preset") return null;
                var btn = new UIButton("Set Ultra")
                {
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        ctx.SetValue("Ultra");
                    },
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "custom-preset-btn";
                return btn;
            },
        });

        Assert.NotNull(grid);
        Assert.NotNull(host.FindBySlot("arc-property-editor-color-swatch"));
        Assert.NotNull(host.FindBySlot("arc-property-editor-readonly"));
        Assert.NotNull(host.FindBySlot("arc-property-editor-custom"));

        // Initially 0 modified dots
        Assert.Empty(host.FindAllBySlot("arc-property-grid-modified-dot"));

        // Toggle boolean -> modified dot & reset button appear
        host.Click(host.FindBySlot("arc-property-editor-bool")!);
        Assert.Contains(changes, c => c.Key == "enabled" && c.Value is false);
        Assert.Single(host.FindAllBySlot("arc-property-grid-modified-dot"));
        Assert.Single(host.FindAllBySlot("arc-property-grid-reset"));

        // Increment number -> clamps at Max=16
        var incBtn = host.FindBySlot("arc-property-editor-number-inc")!;
        host.Click(incBtn);
        Assert.Equal(16.0, changes[^1].Value);

        // Invoke custom editor factory button
        var customBtn = host.FindBySlot("custom-preset-btn")!;
        host.Click(customBtn);
        Assert.Equal("custom", changes[^1].Key);
        Assert.Equal("Ultra", changes[^1].Value);
        Assert.Equal(3, host.FindAllBySlot("arc-property-grid-modified-dot").Count);

        // ResetAll restores every modified property to DefaultValue
        grid!.ResetAll();
        host.Frame();
        Assert.Empty(host.FindAllBySlot("arc-property-grid-modified-dot"));
        Assert.Empty(host.FindAllBySlot("arc-property-grid-reset"));
    }

    [Fact]
    public void PropertyGrid_LiveDescriptionBar_ShowsSelectedNameTypeAndHelpCopy()
    {
        using var host = new ArcTestHost(width: 560f, height: 640f);
        host.Mount(new PropertyGrid { Items = s_sampleItems });

        // Initially selects first item ("title" -> String)
        var descType = host.FindBySlot("arc-property-grid-description-type");
        Assert.NotNull(descType);
        Assert.Equal("String", descType!.TextContent);

        // Click "runtime" row -> updates description type badge to explicit TypeName "RuntimeInfo"
        var runtimeRow = host.FindAllBySlot("arc-property-grid-row").Single(r => r.GetAttribute("data-key") == "runtime");
        host.Click(runtimeRow);

        descType = host.FindBySlot("arc-property-grid-description-type");
        Assert.Equal("RuntimeInfo", descType!.TextContent);
        var descBox = host.FindBySlot("arc-property-grid-description")!;
        Assert.Contains("Execution runtime.", descBox.TextContent);
    }

    [Fact]
    public void PropertyGrid_KeyboardRowNavigation_ArrowsHomeEndAndCategoryExpandCollapse()
    {
        using var host = new ArcTestHost(width: 560f, height: 640f);
        PropertyGrid? grid = null;

        host.Mount(new PropertyGrid
        {
            Items = s_sampleItems,
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);

        // Entry 0 is category "General", Entry 1 is "title", Entry 2 is "enabled"
        var generalCat = host.FindAllBySlot("arc-property-grid-category")[0];

        // ArrowDown from General category moves to "title" row and selects it
        host.KeyDown(generalCat, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("title", grid!.ActiveSelectedKey);

        // ArrowDown from "title" moves to "enabled"
        var titleRow = host.FindAllBySlot("arc-property-grid-row")[0];
        host.KeyDown(titleRow, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("enabled", grid.ActiveSelectedKey);

        // End jumps to last row ("runtime")
        var enabledRow = host.FindAllBySlot("arc-property-grid-row")[1];
        host.KeyDown(enabledRow, PhysicalKey.End, "End");
        Assert.Equal("runtime", grid.ActiveSelectedKey);

        // ArrowLeft on "General" category collapses it; ArrowRight re-expands it
        generalCat = host.FindAllBySlot("arc-property-grid-category")[0];
        host.KeyDown(generalCat, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("false", host.FindAllBySlot("arc-property-grid-category")[0].GetAttribute("aria-expanded"));
        Assert.Equal(5, grid.RealizedRowCount);

        generalCat = host.FindAllBySlot("arc-property-grid-category")[0];
        host.KeyDown(generalCat, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("true", host.FindAllBySlot("arc-property-grid-category")[0].GetAttribute("aria-expanded"));
        Assert.Equal(7, grid.RealizedRowCount);
    }

    [Fact]
    public void PropertyGrid_ImperativeSplitterDrag_ZeroDomRebuilds_AndDoubleClickReset()
    {
        using var host = new ArcTestHost(width: 560f, height: 640f);
        PropertyGrid? grid = null;
        double? lastReportedWidth = null;

        host.Mount(new PropertyGrid
        {
            Items = s_sampleItems,
            DefaultLabelWidth = 140.0,
            LabelWidthChanged = w => lastReportedWidth = w,
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);
        int buildsBefore = grid!.BuildCount;
        int projectionsBefore = grid.ProjectionCount;

        var splitter = host.FindBySlot("arc-property-grid-splitter");
        Assert.NotNull(splitter);
        var rect = splitter!.BoundingRect;
        var start = new Point(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);

        // Drag splitter across 60 frames (+1px per frame -> +60px total => ~200px)
        host.PointerDown(start);
        for (int step = 1; step <= 60; step++)
        {
            host.PointerMove(new Point(start.X + step, start.Y));
        }
        host.PointerUp(new Point(start.X + 60, start.Y));

        // EXTREME PERF: 0 DOM rebuilds and 0 re-projections across 60 splitter drag frames!
        Assert.Equal(buildsBefore, grid.BuildCount);
        Assert.Equal(projectionsBefore, grid.ProjectionCount);
        Assert.True(grid.CurrentLabelWidth >= 195.0 && grid.CurrentLabelWidth <= 205.0,
            $"Expected dragged width ~200px, got {grid.CurrentLabelWidth:F1}");
        Assert.NotNull(lastReportedWidth);
        Assert.Equal("200", host.FindBySlot("arc-property-grid")!.GetAttribute("data-label-width"));

        // Programmatic SetLabelWidth also executes with 0 DOM rebuilds
        grid.SetLabelWidth(150.0);
        Assert.Equal(buildsBefore, grid.BuildCount);
        Assert.Equal(150.0, grid.CurrentLabelWidth);
        Assert.Equal("150", host.FindBySlot("arc-property-grid")!.GetAttribute("data-label-width"));

        output.WriteLine($"Imperative 60-frame splitter drag: BuildCount delta = {grid.BuildCount - buildsBefore}, ProjectionCount delta = {grid.ProjectionCount - projectionsBefore}");
    }

    [Fact]
    public void PropertyGrid_LightDarkTheme_MotionCompliance_AndGalleryDemoRegistered()
    {
        try
        {
            // Verify gallery demo override is registered with Playground
            var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "property-grid");
            var spec = ComponentDemoRegistry.Get(entry);
            Assert.NotNull(spec);
            Assert.True(spec.Examples.Count >= 2);
            Assert.NotNull(spec.Examples[0].Playground);

            // Light theme + Reduced motion
            ArcTheme.Apply(t => t.Dark(false));
            using (var lightHost = new ArcTestHost(width: 560f, height: 520f))
            {
                lightHost.Mount(new PropertyGrid
                {
                    Title = "Light Inspector",
                    Items = s_sampleItems,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                });
                Assert.Equal("reduced", lightHost.FindBySlot("arc-property-grid")!.GetAttribute("data-motion"));
                using var lightBmp = lightHost.RenderBitmap();
                int lightPixels = ArcTestHost.CountNonColorPixels(lightBmp, Color.White);
                Assert.True(lightPixels >= 500, $"Expected rendered Light PropertyGrid, got {lightPixels} pixels.");
            }

            // Dark theme + Off motion + Compact density
            ArcTheme.Apply(t => t.Dark(true));
            using (var darkHost = new ArcTestHost(width: 560f, height: 520f))
            {
                darkHost.Mount(new PropertyGrid
                {
                    Title = "Dark Inspector",
                    Items = s_sampleItems,
                    Density = PropertyGridDensity.Compact,
                    MotionLevelOverride = ArcMotionLevel.Off,
                });
                var root = darkHost.FindBySlot("arc-property-grid")!;
                Assert.Equal("off", root.GetAttribute("data-motion"));
                Assert.Equal("compact", root.GetAttribute("data-density"));
                using var darkBmp = darkHost.RenderBitmap();
                int darkPixels = ArcTestHost.CountNonColorPixels(darkBmp, Color.Black);
                Assert.True(darkPixels >= 500, $"Expected rendered Dark PropertyGrid, got {darkPixels} pixels.");
            }
        }
        finally
        {
            ArcTheme.Apply(t => t.Dark(false));
        }
    }

    [Fact]
    public void PropertyGrid_LargeCorpus_200Items_MemoizedProjection_PerfBenchmark()
    {
        var items = new PropertyGridItem[200];
        for (int i = 0; i < 200; i++)
        {
            int catIdx = i / 20;
            items[i] = new PropertyGridItem(
                FormattableString.Invariant($"prop-{i:D3}"),
                FormattableString.Invariant($"Property {i:D3}"),
                (i % 4) switch
                {
                    0 => PropertyGridKind.Boolean,
                    1 => PropertyGridKind.Number,
                    2 => PropertyGridKind.Color,
                    _ => PropertyGridKind.Text,
                },
                (i % 4) switch
                {
                    0 => (object)(i % 2 == 0),
                    1 => (object)(double)(i % 100),
                    2 => "#2F6BFF",
                    _ => FormattableString.Invariant($"Value {i}"),
                },
                FormattableString.Invariant($"Category {catIdx}"),
                Description: FormattableString.Invariant($"Help text for property {i}."),
                DefaultValue: (i % 4) switch
                {
                    0 => (object)(i % 2 == 0),
                    1 => (object)(double)(i % 100),
                    2 => "#2F6BFF",
                    _ => FormattableString.Invariant($"Value {i}"),
                });
        }

        using var host = new ArcTestHost(width: 600f, height: 640f);
        PropertyGrid? grid = null;

        var mountSw = Stopwatch.StartNew();
        host.Mount(new PropertyGrid
        {
            Items = items,
            OnReady = g => grid = g,
        });
        mountSw.Stop();

        Assert.NotNull(grid);
        Assert.Equal(200, grid!.RealizedRowCount);

        // Collapse 8 of 10 categories -> only 40 rows realized
        for (int c = 2; c < 10; c++)
        {
            grid.ToggleCategory(FormattableString.Invariant($"Category {c}"));
        }
        host.Frame();
        Assert.Equal(40, grid.RealizedRowCount);
        Assert.Equal(200, grid.TotalMatchedCount);

        // Memoized projection: 30 row selections must NOT re-project!
        int projBefore = grid.ProjectionCount;
        var selectSw = Stopwatch.StartNew();
        var visibleRows = host.FindAllBySlot("arc-property-grid-row");
        for (int i = 0; i < 30; i++)
        {
            host.Click(visibleRows[i % visibleRows.Count]);
        }
        selectSw.Stop();

        Assert.Equal(projBefore, grid.ProjectionCount);
        output.WriteLine($"200-item mount: {mountSw.Elapsed.TotalMilliseconds:F2} ms | 8/10 collapsed RealizedRowCount={grid.RealizedRowCount} | 30 selections: {selectSw.Elapsed.TotalMilliseconds:F2} ms (ProjectionCount delta = {grid.ProjectionCount - projBefore})");
    }
}
