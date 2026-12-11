using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit.Abstractions;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class JsonViewerFidelityTests(ITestOutputHelper output)
{
    private const string SampleJson = """
        {
          "user": {
            "name": "Ada Lovelace",
            "age": 36,
            "active": true,
            "deletedAt": null,
            "roles": ["admin", "editor", "viewer"],
            "emptyObj": {},
            "emptyArr": []
          },
          "meta": {
            "region": "us-east-1",
            "retries": 3
          }
        }
        """;

    private static string Build5000NodeJson()
    {
        // 1 root + 1 "dataset" + 1 "items" array + 1000 objects * (1 object + 4 leaves) = 5,003 nodes
        var sb = new StringBuilder(128 * 1024);
        sb.Append("{\"dataset\":\"perf-5k\",\"items\":[");
        for (int i = 0; i < 1000; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"id\":\"node-");
            sb.Append(i.ToString("D4", CultureInfo.InvariantCulture));
            sb.Append("\",\"latency\":");
            sb.Append((10 + (i * 13) % 190).ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"ok\":");
            sb.Append((i % 5 != 0) ? "true" : "false");
            sb.Append(",\"tag\":");
            sb.Append(i % 8 == 0 ? "null" : "\"core\"");
            sb.Append('}');
        }
        sb.Append("]}");
        return sb.ToString();
    }

    [Fact]
    public void JsonViewerTokens_AndOklchSyntaxPalette_MatchTKCodeArcSpecification()
    {
        // Regular density geometry (TKCode.Arc JsonViewerToken.CalculateTokenValues)
        Assert.Equal(30.0, JsonViewerTokens.RegularRowSlotHeight);
        Assert.Equal(16.0, JsonViewerTokens.RegularIndentWidth);
        Assert.Equal(13.0, JsonViewerTokens.RegularTreeFontSize);
        Assert.Equal(34.0, JsonViewerTokens.RegularToolSize);
        Assert.Equal(26.0, JsonViewerTokens.RegularInsetToolSize);
        Assert.Equal(30.0, JsonViewerTokens.RegularPathCopySize);

        // Compact density geometry (TKCode.Arc JsonViewerToken.ApplyCompact)
        Assert.Equal(24.0, JsonViewerTokens.CompactRowSlotHeight);
        Assert.Equal(12.0, JsonViewerTokens.CompactIndentWidth);
        Assert.Equal(12.0, JsonViewerTokens.CompactTreeFontSize);
        Assert.Equal(28.0, JsonViewerTokens.CompactToolSize);
        Assert.Equal(22.0, JsonViewerTokens.CompactInsetToolSize);
        Assert.Equal(24.0, JsonViewerTokens.CompactPathCopySize);

        // O(1) reference-cached Light/Dark OKLCH syntax palettes
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });

        var light1 = JsonViewerTokens.ResolvePalette(lightTokens, JsonViewerDensity.Regular);
        var light2 = JsonViewerTokens.ResolvePalette(lightTokens, JsonViewerDensity.Regular);
        Assert.Same(light1, light2);

        var darkCompact = JsonViewerTokens.ResolvePalette(darkTokens, JsonViewerDensity.Compact);
        Assert.False(light1.IsDark);
        Assert.True(darkCompact.IsDark);
        Assert.Equal(30.0, light1.RowSlotHeight);
        Assert.Equal(24.0, darkCompact.RowSlotHeight);

        // Distinct OKLCH syntax colors across light/dark and across types
        Assert.NotEqual(light1.StringColorCss, darkCompact.StringColorCss);
        Assert.NotEqual(light1.NumberColorCss, darkCompact.NumberColorCss);
        Assert.NotEqual(light1.BooleanColorCss, darkCompact.BooleanColorCss);
        Assert.NotEqual(light1.StringColorCss, light1.NumberColorCss);
        Assert.NotEqual(light1.NumberColorCss, light1.BooleanColorCss);
    }

    [Fact]
    public void JsonViewer_SyntaxColors_CollapsedSummaries_AndIndentGuides_WithActiveBranchHighlight()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        JsonViewer? viewer = null;

        host.Mount(new JsonViewer
        {
            Json = SampleJson,
            InitialExpandDepth = 2,
            ShowGuides = true,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        var root = host.FindBySlot("arc-json-viewer")!;

        // Collapsed summary previews at depth 2: roles ([ 3 items ]), emptyObj ({}), emptyArr ([])
        var previews = host.FindAllBySlot("arc-json-viewer-preview").Select(e => e.TextContent).ToList();
        Assert.Contains("[ 3 items ]", previews);
        Assert.Contains("{}", previews);
        Assert.Contains("[]", previews);

        // Syntax-colored primitives
        var values = host.FindAllBySlot("arc-json-viewer-value");
        Assert.Contains(values, v => v.GetAttribute("data-value-type") == "string" && v.TextContent == "\"Ada Lovelace\"");
        Assert.Contains(values, v => v.GetAttribute("data-value-type") == "number" && v.TextContent == "36");
        Assert.Contains(values, v => v.GetAttribute("data-value-type") == "boolean" && v.TextContent == "true");
        Assert.Contains(values, v => v.GetAttribute("data-value-type") == "null" && v.TextContent == "null");

        // Indent guide hairlines exist for nested rows
        var guides = host.FindAllBySlot("arc-json-viewer-guide");
        Assert.True(guides.Count > 0, "Expected vertical indent guide hairlines");

        // Focusing a child under $.user highlights the $.user branch guide
        viewer!.FocusPath("$.user.name");
        host.Root.RunFrame();
        var activeGuides = host.FindAllBySlot("arc-json-viewer-guide")
            .Where(g => g.GetAttribute("data-guide-active") == "true")
            .ToList();
        Assert.True(activeGuides.Count > 0, "Expected active-branch guide highlight");
    }

    [Fact]
    public void JsonViewer_ExpandAll_CollapseAll_AndDefaultExpandDepth()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        JsonViewer? viewer = null;

        host.Mount(new JsonViewer
        {
            Json = SampleJson,
            DefaultExpandDepth = 1,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        // Depth 1: root ($) expanded -> $.user (collapsed), $.meta (collapsed) => 3 rows
        Assert.Equal(3, viewer!.TotalVisibleRowCount);

        // Click Expand All toolbar button
        var expandAllBtn = host.FindBySlot("arc-json-viewer-expand-all")!;
        host.Click(expandAllBtn);
        // All nodes expanded including $.user.roles[0..2]
        Assert.True(viewer.TotalVisibleRowCount >= 14, $"Expected >= 14 expanded rows, got {viewer.TotalVisibleRowCount}");
        Assert.Contains("\"admin\"", host.FindBySlot("arc-json-viewer")!.TextContent, StringComparison.Ordinal);

        // Click Collapse All toolbar button
        var collapseAllBtn = host.FindBySlot("arc-json-viewer-collapse-all")!;
        host.Click(collapseAllBtn);
        Assert.Equal(3, viewer.TotalVisibleRowCount);
        Assert.DoesNotContain("\"admin\"", host.FindBySlot("arc-json-viewer")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void JsonViewer_InstantSearch_MatchCount_AncestorPreservation_AndMatchStepping()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        JsonViewer? viewer = null;

        host.Mount(new JsonViewer
        {
            Json = SampleJson,
            DefaultExpandDepth = 1,
            FilterMatchesOnly = true,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);

        // Search "e" or "admin" — test deep match inside collapsed $.user.roles[0]
        viewer!.SetQuery("admin");
        host.Root.RunFrame();

        Assert.Equal(1, viewer.MatchCount);
        Assert.Equal("1/1", host.FindBySlot("arc-json-viewer-match-count")!.TextContent);
        // Ancestors ($, $.user, $.user.roles) are preserved & auto-expanded; $.meta is filtered out
        var paths = host.FindAllBySlot("arc-json-viewer-row").Select(r => r.GetAttribute("data-path")).ToList();
        Assert.Contains("$", paths);
        Assert.Contains("$.user", paths);
        Assert.Contains("$.user.roles", paths);
        Assert.Contains("$.user.roles[0]", paths);
        Assert.DoesNotContain("$.meta", paths);

        // Mark highlight rendered
        Assert.True(host.FindAllBySlot("arc-json-viewer-mark").Count > 0);

        // Multi-match stepping ("e" matches name, active, deletedAt, roles[1]=editor, roles[2]=viewer, emptyObj, emptyArr, meta, region, retries)
        viewer.SetQuery("re");
        host.Root.RunFrame();
        Assert.True(viewer.MatchCount >= 2, $"Expected >= 2 matches for 're', got {viewer.MatchCount}");
        string? firstMatchPath = viewer.CurrentPath;
        Assert.Equal(0, viewer.ActiveMatchIndex);

        host.Click(host.FindBySlot("arc-json-viewer-next-match")!);
        Assert.Equal(1, viewer.ActiveMatchIndex);
        Assert.NotEqual(firstMatchPath, viewer.CurrentPath);

        host.Click(host.FindBySlot("arc-json-viewer-prev-match")!);
        Assert.Equal(0, viewer.ActiveMatchIndex);
        Assert.Equal(firstMatchPath, viewer.CurrentPath);

        // Clear search button restores tree
        host.Click(host.FindBySlot("arc-json-viewer-clear-search")!);
        Assert.Equal(0, viewer.MatchCount);
    }

    [Fact]
    public void JsonViewer_CopyValue_AndCopyJsonPath_WithCheckConfirmation()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        JsonViewer? viewer = null;
        JsonViewerCopyKind? lastKind = null;
        string? lastPath = null;
        string? lastText = null;

        host.Mount(new JsonViewer
        {
            Json = SampleJson,
            DefaultExpandDepth = 4,
            OnCopied = (kind, path, text) =>
            {
                lastKind = kind;
                lastPath = path;
                lastText = text;
            },
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);

        // Focus $.user.roles[0] ("admin")
        viewer!.FocusPath("$.user.roles[0]");
        host.Root.RunFrame();

        // Path bar displays exact JSONPath
        Assert.Equal("$.user.roles[0]", host.FindBySlot("arc-json-viewer-path")!.TextContent);
        Assert.Equal("string", host.FindBySlot("arc-json-viewer-path-type")!.TextContent);

        // Copy value on active row
        var activeRow = host.FindAllBySlot("arc-json-viewer-row").Single(r => r.GetAttribute("data-path") == "$.user.roles[0]");
        var copyValBtn = host.FindAllBySlot("arc-json-viewer-copy-value")
            .First(b => b.Parent?.Parent == activeRow);
        host.Click(copyValBtn);

        Assert.Equal(JsonViewerCopyKind.Value, lastKind);
        Assert.Equal("$.user.roles[0]", lastPath);
        Assert.Equal("admin", lastText);

        // Checkmark confirmation active immediately
        var updatedValBtn = host.FindAllBySlot("arc-json-viewer-copy-value")
            .First(b => b.GetAttribute("data-copied") == "true");
        Assert.Equal("true", updatedValBtn.GetAttribute("data-copied"));

        // Copy JSON path via bottom path bar
        host.Click(host.FindBySlot("arc-json-viewer-path-copy")!);
        Assert.Equal(JsonViewerCopyKind.Path, lastKind);
        Assert.Equal("$.user.roles[0]", lastPath);
        Assert.Equal("$.user.roles[0]", lastText);
        Assert.Equal("true", host.FindBySlot("arc-json-viewer-path-copy")!.GetAttribute("data-copied"));

        // Advance clock past 1400ms reset -> returns to idle
        host.Clock.Advance(TimeSpan.FromMilliseconds(1500));
        host.Root.RunFrame();
        Assert.Equal("false", host.FindBySlot("arc-json-viewer-path-copy")!.GetAttribute("data-copied"));
    }

    [Fact]
    public void JsonViewer_KeyboardTreeNavigation_AllWaiAriaKeys()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        JsonViewer? viewer = null;
        JsonViewerCopyKind? copiedKind = null;
        string? copiedText = null;

        host.Mount(new JsonViewer
        {
            Json = SampleJson,
            DefaultExpandDepth = 1,
            OnCopied = (kind, _, text) =>
            {
                copiedKind = kind;
                copiedText = text;
            },
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        Assert.Equal("$", viewer!.CurrentPath);

        Element ActiveRowEl() => host.FindAllBySlot("arc-json-viewer-row")
            .Single(r => r.GetAttribute("data-active") == "true");

        // ArrowDown -> $.user
        host.KeyDown(ActiveRowEl(), PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("$.user", viewer.CurrentPath);

        // ArrowRight -> expands $.user
        host.KeyDown(ActiveRowEl(), PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("true", ActiveRowEl().GetAttribute("data-open"));

        // ArrowRight again -> moves into first child $.user.name
        host.KeyDown(ActiveRowEl(), PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("$.user.name", viewer.CurrentPath);

        // Ctrl+C -> copies value "Ada Lovelace"
        host.KeyDown(ActiveRowEl(), PhysicalKey.KeyC, "c", KeyModifiers.Control);
        Assert.Equal(JsonViewerCopyKind.Value, copiedKind);
        Assert.Equal("Ada Lovelace", copiedText);

        // Ctrl+Shift+C -> copies path "$.user.name"
        host.KeyDown(ActiveRowEl(), PhysicalKey.KeyC, "c", KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Equal(JsonViewerCopyKind.Path, copiedKind);
        Assert.Equal("$.user.name", copiedText);

        // ArrowLeft on leaf -> moves to parent $.user
        host.KeyDown(ActiveRowEl(), PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("$.user", viewer.CurrentPath);

        // ArrowLeft on open branch -> collapses $.user
        host.KeyDown(ActiveRowEl(), PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("false", ActiveRowEl().GetAttribute("data-open"));

        // End -> jumps to last visible row ($.meta)
        host.KeyDown(ActiveRowEl(), PhysicalKey.End, "End");
        Assert.Equal("$.meta", viewer.CurrentPath);

        // Home -> jumps back to root ($)
        host.KeyDown(ActiveRowEl(), PhysicalKey.Home, "Home");
        Assert.Equal("$", viewer.CurrentPath);

        // Enter on open root -> collapses root
        host.KeyDown(ActiveRowEl(), PhysicalKey.Enter, "Enter");
        Assert.Equal(1, viewer.TotalVisibleRowCount);
    }

    [Fact]
    public void JsonViewer_MotionCompliance_Full_Reduced_Off()
    {
        foreach (var (level, expectedAttr) in new[]
        {
            (ArcMotionLevel.Full, "full"),
            (ArcMotionLevel.Reduced, "reduced"),
            (ArcMotionLevel.Off, "off"),
        })
        {
            using var host = new ArcTestHost(width: 600f, height: 360f);
            host.Mount(new JsonViewer
            {
                Json = """{"a":1,"b":{"c":2}}""",
                MotionLevelOverride = level,
            });
            var root = host.FindBySlot("arc-json-viewer")!;
            Assert.Equal(expectedAttr, root.GetAttribute("data-motion"));
        }
    }

    [Fact]
    public void JsonViewer_JsonNode_JsonElement_AndInvalidJsonError()
    {
        // 1. JsonNode input
        using (var host = new ArcTestHost(width: 600f, height: 360f))
        {
            var node = new JsonObject { ["service"] = "arc", ["port"] = 5288 };
            host.Mount(new JsonViewer { Value = node });
            var text = host.FindBySlot("arc-json-viewer")!.TextContent;
            Assert.Contains("\"service\"", text, StringComparison.Ordinal);
            Assert.Contains("5288", text, StringComparison.Ordinal);
        }

        // 2. JsonElement input
        using (var host = new ArcTestHost(width: 600f, height: 360f))
        {
            JsonElement cloned;
            using (var doc = JsonDocument.Parse("""{"ok":true,"count":42}"""))
            {
                cloned = doc.RootElement.Clone();
            }
            host.Mount(new JsonViewer { Element = cloned });
            var text = host.FindBySlot("arc-json-viewer")!.TextContent;
            Assert.Contains("42", text, StringComparison.Ordinal);
        }

        // 3. Invalid JSON error state
        using (var host = new ArcTestHost(width: 600f, height: 360f))
        {
            host.Mount(new JsonViewer { Json = "{ \"broken\": [1, 2, }" });
            var err = host.FindBySlot("arc-json-viewer-error")!;
            Assert.Contains("Invalid JSON:", err.TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void JsonViewer_5000Node_ViewportVirtualization_ExtremePerformance()
    {
        string bigJson = Build5000NodeJson();

        using var host = new ArcTestHost(width: 760f, height: 520f);
        JsonViewer? viewer = null;

        var sw = Stopwatch.StartNew();
        host.Mount(new JsonViewer
        {
            Json = bigJson,
            DefaultExpandDepth = 4,
            ViewportHeight = 360.0,
            Overscan = 4,
            OnReady = v => viewer = v,
        });
        sw.Stop();

        Assert.NotNull(viewer);
        Assert.True(viewer!.TotalVisibleRowCount >= 5000, $"Expected >= 5000 visible rows, got {viewer.TotalVisibleRowCount}");
        Assert.True(viewer.IsVirtualized, "Expected virtualization to activate for 5,000-node tree");

        int realizedDomRows = host.FindAllBySlot("arc-json-viewer-row").Count;
        Assert.Equal(viewer.RealizedRowCount, realizedDomRows);
        // 360px / 30px = 12 visible + 2 * 4 overscan = ~17-22 rows (strictly <= 30 DOM rows!)
        Assert.InRange(realizedDomRows, 10, 30);

        // Scroll to the middle (~row 2500 -> 2500 * 30 = 75,000px)
        var swScroll = Stopwatch.StartNew();
        viewer.SetScrollTop(75_000.0);
        host.Root.RunFrame();
        swScroll.Stop();

        int midRealized = host.FindAllBySlot("arc-json-viewer-row").Count;
        Assert.InRange(midRealized, 10, 30);
        Assert.NotNull(host.FindBySlot("arc-json-viewer-spacer-top"));
        Assert.NotNull(host.FindBySlot("arc-json-viewer-spacer-bottom"));

        output.WriteLine(
            $"JsonViewer 5,000-node virtualization: totalRows={viewer.TotalVisibleRowCount}, " +
            $"realizedDomRows={realizedDomRows} (midScroll={midRealized}), " +
            $"mountMs={sw.Elapsed.TotalMilliseconds:0.00}ms, scrollMs={swScroll.Elapsed.TotalMilliseconds:0.00}ms");
    }

    [Fact]
    public void JsonViewer_GalleryDemo_RegistersAndRendersCleanly()
    {
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "json-viewer");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        using var host = new ArcTestHost(width: 1200f, height: 800f);
        host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
        Assert.NotNull(host.FindBySlot("arc-json-viewer"));
        Assert.Empty(host.Diagnostics);
    }
}
