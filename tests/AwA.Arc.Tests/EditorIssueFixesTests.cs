using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class EditorIssueFixesTests
{
    private static float GetColumnCenterX(CodeEditor editor, string columnId)
    {
        double afterWidth = 0;
        foreach (var col in editor.Gutter.Columns)
        {
            if (!col.IsBeforeLineNumbers) afterWidth += col.EffectiveWidth;
        }
        var lineNumRight = editor.Surface.GutterWidth - 14.0 - afterWidth;
        double beforeX = 10.0;
        double afterX = lineNumRight + 4.0;
        foreach (var col in editor.Gutter.Columns)
        {
            var w = col.EffectiveWidth;
            if (w <= 0) continue;
            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;
            if (string.Equals(col.Id, columnId, StringComparison.Ordinal))
            {
                return (float)(x + w * 0.5);
            }
        }
        throw new InvalidOperationException($"Gutter column '{columnId}' is not visible.");
    }

    private static (double R, double G, double B) AverageRgbInRect(Bitmap bitmap, Rect region)
    {
        var x0 = Math.Clamp((int)MathF.Floor(region.X), 0, bitmap.Width);
        var y0 = Math.Clamp((int)MathF.Floor(region.Y), 0, bitmap.Height);
        var x1 = Math.Clamp((int)MathF.Ceiling(region.X + region.Width), 0, bitmap.Width);
        var y1 = Math.Clamp((int)MathF.Ceiling(region.Y + region.Height), 0, bitmap.Height);

        double sumR = 0, sumG = 0, sumB = 0;
        int count = 0;
        for (var y = y0; y < y1; y++)
        {
            var row = bitmap.GetRow(y);
            for (var x = x0; x < x1; x++)
            {
                var off = x * 4;
                var r = bitmap.Format == PixelFormat.Bgra8888 ? row[off + 2] : row[off];
                var g = row[off + 1];
                var b = bitmap.Format == PixelFormat.Bgra8888 ? row[off] : row[off + 2];
                sumR += r;
                sumG += g;
                sumB += b;
                count++;
            }
        }
        return count > 0 ? (sumR / count, sumG / count, sumB / count) : (0, 0, 0);
    }

    private static int CountMatchingPixelsInRect(Bitmap bitmap, Rect region, Color target, byte tolerance = 14)
    {
        var tR = (byte)Math.Clamp((int)MathF.Round(target.R * 255f), 0, 255);
        var tG = (byte)Math.Clamp((int)MathF.Round(target.G * 255f), 0, 255);
        var tB = (byte)Math.Clamp((int)MathF.Round(target.B * 255f), 0, 255);

        var x0 = Math.Clamp((int)MathF.Floor(region.X), 0, bitmap.Width);
        var y0 = Math.Clamp((int)MathF.Floor(region.Y), 0, bitmap.Height);
        var x1 = Math.Clamp((int)MathF.Ceiling(region.X + region.Width), 0, bitmap.Width);
        var y1 = Math.Clamp((int)MathF.Ceiling(region.Y + region.Height), 0, bitmap.Height);

        var count = 0;
        for (var y = y0; y < y1; y++)
        {
            var row = bitmap.GetRow(y);
            for (var x = x0; x < x1; x++)
            {
                var off = x * 4;
                var r = bitmap.Format == PixelFormat.Bgra8888 ? row[off + 2] : row[off];
                var g = row[off + 1];
                var b = bitmap.Format == PixelFormat.Bgra8888 ? row[off] : row[off + 2];
                if (Math.Abs(r - tR) <= tolerance && Math.Abs(g - tG) <= tolerance && Math.Abs(b - tB) <= tolerance)
                {
                    count++;
                }
            }
        }
        return count;
    }

    // ---- Issue #33: Code folding rendering glitch (stale line/indent caches) & gutter hover cursor ----

    [Fact]
    public void CodeFolding_FoldAndUnfold_InvalidateLineAndIndentCaches_PixelIdenticalToFreshRepaint()
    {
        const string source = """
            namespace Demo
            {
                public sealed class Engine
                {
                    public int Compute(int x)
                    {
                        if (x > 0)
                        {
                            return x * 2;
                        }
                        return 0;
                    }

                    public int Helper()
                    {
                        return 42;
                    }
                }
            }
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 520f);
        host.Mount(new CodeEditor
        {
            Text = source,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowIndentGuides = true,
            ShowMinimap = true,
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        // Prime _viewLineCache and _indentGuidesCache on initial expanded render.
        using (var initialBmp = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F)))
        {
            Assert.True(initialBmp.Width > 0);
        }

        var editorEl = host.FindBySlot("arc-code-editor")!;
        var hostRect = editorEl.GetBoundingClientRect();
        var foldX = hostRect.X + GetColumnCenterX(editor!, "folding");
        var line5Y = hostRect.Y + (float)editor.Surface.GetY(5) + (float)editor.Surface.LineHeight * 0.5f;

        // Click the fold chevron on line 5 (`public int Compute(int x)`).
        host.ClickAt(new Point(foldX, line5Y));
        Assert.Single(editor.GetCollapsedFoldRanges());
        Assert.Equal(5, editor.GetCollapsedFoldRanges()[0].StartLineNumber);

        // View line 6 must now map to model line 12 (`        }`), NOT stale cached model line 6 (`        {`).
        var vm = editor.ViewModel!;
        var visibleRange = new EditorRange(1, 1, vm.GetLineCount(), vm.GetLineMaxColumn(vm.GetLineCount()));
        var foldedViewLine6 = editor.Surface.GetShapedLine(6, visibleRange).Text;
        Assert.Equal(vm.GetLineContent(6), foldedViewLine6);
        Assert.NotEqual(editor.Model.GetLineContent(6), foldedViewLine6);

        // Rendered bitmap after fold must be pixel-identical to a completely fresh repaint (no stale text or indent guides).
        using (var foldedCached = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F)))
        {
            editor.Surface.InvalidateLineCache();
            editor.Surface.ResetMinimap();
            editor.Surface.InvalidateLayers(CodeEditorLayers.All);
            using var foldedFresh = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F));
            Assert.Equal(0, ArcTestHost.CountDifferentPixels(foldedCached, foldedFresh, 0));
        }

        // Click chevron again to unfold: rendered bitmap must again match a fresh repaint identically.
        host.ClickAt(new Point(foldX, line5Y));
        Assert.Empty(editor.GetCollapsedFoldRanges());

        var expandedRange = new EditorRange(1, 1, vm.GetLineCount(), vm.GetLineMaxColumn(vm.GetLineCount()));
        Assert.Equal(editor.Model.GetLineContent(6), editor.Surface.GetShapedLine(6, expandedRange).Text);

        using (var unfoldedCached = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F)))
        {
            editor.Surface.InvalidateLineCache();
            editor.Surface.ResetMinimap();
            editor.Surface.InvalidateLayers(CodeEditorLayers.All);
            using var unfoldedFresh = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F));
            Assert.Equal(0, ArcTestHost.CountDifferentPixels(unfoldedCached, unfoldedFresh, 0));
        }

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_GutterHoverCursor_PointerOverClickableColumns_DefaultOverGutter_TextOverContent()
    {
        const string source = """
            namespace Demo
            {
                public sealed class Engine
                {
                    public int Compute(int x)
                    {
                        var y = x + 1;
                        return y;
                    }
                }
            }
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = source,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowGlyphMargin = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.GutterLineClicked += _ => { };
        editor.SetGitLineChanges([new CodeEditorGitLineChange(7, 7, CodeEditorGitChangeKind.Modified)]);
        host.Frame();

        var editorEl = host.FindBySlot("arc-code-editor")!;
        var hostRect = editorEl.GetBoundingClientRect();
        var lineH = (float)editor.Surface.LineHeight;
        var foldX = hostRect.X + GetColumnCenterX(editor, "folding");
        var gitX = hostRect.X + GetColumnCenterX(editor, CodeEditorGutter.GitDiffId);
        var glyphX = hostRect.X + GetColumnCenterX(editor, CodeEditorGutter.GlyphMarginId);

        // 1. Hover over foldable line 5 chevron -> cursor-pointer
        var line5Y = hostRect.Y + (float)editor.Surface.GetY(5) + lineH * 0.5f;
        host.PointerMove(new Point(foldX, line5Y));
        Assert.Contains("cursor-pointer", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // 2. Hover over non-foldable line 7 in folding column -> cursor-default (not cursor-text, not cursor-pointer)
        var line7Y = hostRect.Y + (float)editor.Surface.GetY(7) + lineH * 0.5f;
        host.PointerMove(new Point(foldX, line7Y));
        Assert.Contains("cursor-default", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("cursor-pointer", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("cursor-text", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // 3. Hover over Git diff changed line 7 -> cursor-pointer; unchanged line 5 -> cursor-default
        host.PointerMove(new Point(gitX, line7Y));
        Assert.Contains("cursor-pointer", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);
        host.PointerMove(new Point(gitX, line5Y));
        Assert.Contains("cursor-default", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // 4. Hover over clickable glyph margin -> cursor-pointer
        host.PointerMove(new Point(glyphX, line5Y));
        Assert.Contains("cursor-pointer", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // 5. Hover over line number area -> cursor-default
        var lineNumX = hostRect.X + (float)(editor.Surface.GutterWidth - editor.Surface.GutterLineNumberRightPadding) - 8f;
        host.PointerMove(new Point(lineNumX, line5Y));
        Assert.Contains("cursor-default", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // 6. Hover over text content area -> restores cursor-text
        var textX = hostRect.X + (float)editor.Surface.GutterWidth + 40f;
        host.PointerMove(new Point(textX, line5Y));
        Assert.Contains("cursor-text", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        Assert.Empty(host.Diagnostics);
    }

    // ---- Issue #22: Non-monospace font ASCII text overlap ----

    [Fact]
    public void CodeEditorTextMetrics_ProportionalFont_DisablesMonospaceFastPath_AndUsesRealAdvances()
    {
        var monoEngine = new TestTextEngine();
        var monoMetrics = new CodeEditorTextMetrics(["Ahem"], 14, 1.35, monoEngine);
        Assert.True(monoMetrics.IsMonospace);
        Assert.True(monoMetrics.SupportsFastPath);
        Assert.NotNull(monoMetrics.AsciiGlyphs);

        var propEngine = new TestTextEngine();
        propEngine.Collection.Register(new ProportionalTestFontFace("ProportionalSans"));
        var propMetrics = new CodeEditorTextMetrics(["ProportionalSans"], 14, 1.35, propEngine);

        Assert.False(propMetrics.IsMonospace);
        Assert.False(propMetrics.SupportsFastPath);
        Assert.Null(propMetrics.AsciiGlyphs);

        using var propCache = new CodeEditorTextCache(propMetrics);
        var shaped = propCache.GetLine("iiilllmmwwWW 00", 4, null);
        Assert.False(shaped.IsFastPath);

        // Real proportional glyph advances must reflect narrow 'i' vs wide 'm'/'W' instead of fixed-cell overlap.
        var iWidth = shaped.GetX(2) - shaped.GetX(1);
        var mWidth = shaped.GetX(8) - shaped.GetX(7);
        var wWidth = shaped.GetX(12) - shaped.GetX(11);
        Assert.True(iWidth > 0, $"Expected positive advance for 'i', got {iWidth}");
        Assert.True(mWidth > iWidth * 2.5, $"Expected 'm' ({mWidth:F2}px) to be much wider than 'i' ({iWidth:F2}px).");
        Assert.True(wWidth > iWidth * 2.5, $"Expected 'W' ({wWidth:F2}px) to be much wider than 'i' ({iWidth:F2}px).");

        // Monospace font keeps the fast path enabled.
        using var monoCache = new CodeEditorTextCache(monoMetrics);
        var monoShaped = monoCache.GetLine("iiilllmmwwWW 00", 4, null);
        Assert.True(monoShaped.IsFastPath);
        Assert.Equal(monoMetrics.CharWidth, monoShaped.GetX(2) - monoShaped.GetX(1), precision: 3);
        Assert.Equal(monoMetrics.CharWidth, monoShaped.GetX(8) - monoShaped.GetX(7), precision: 3);
    }

    [Fact]
    public void CodeEditor_WithProportionalFont_DisablesFastPathAndRendersCleanly()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 720f, height: 240f);
        ((TestTextEngine)host.Root.TextEngine!).Collection.Register(new ProportionalTestFontFace("ProportionalSans"));

        host.Mount(new CodeEditor
        {
            Text = "iii lll mmm www WWW 000 Microsoft YaHei / Segoe UI test",
            LanguageId = "plaintext",
            FontFamily = ["ProportionalSans"],
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        host.Frame();
        Assert.False(editor!.Surface.Metrics.IsPlaceholder);
        Assert.False(editor.Surface.Metrics.IsMonospace);
        Assert.False(editor.Surface.Metrics.SupportsFastPath);

        // Verify real system proportional font detection via DefaultEngine (SystemFonts) too.
        var systemProportional = new CodeEditorTextMetrics(
            ["Helvetica", "Arial", "Segoe UI", "Microsoft YaHei", "DejaVu Sans", "sans-serif"],
            14,
            1.35,
            CodeEditorTextMetrics.DefaultEngine);
        Assert.False(systemProportional.IsMonospace);
        Assert.False(systemProportional.SupportsFastPath);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Issue #29: Editor Find overlay clipped on the left in narrow viewports ----

    [Theory]
    [InlineData(240f)]
    [InlineData(280f)]
    [InlineData(360f)]
    [InlineData(440f)]
    [InlineData(960f)]
    public void FindOverlay_RespectsViewportBounds_NoLeftClippingWhenNarrow_FullWidthWhenWide(float viewportWidth)
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: viewportWidth, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = "alpha beta\nalpha gamma\nalpha delta\n",
            LanguageId = "plaintext",
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.True(editor!.ShowFindReplace());
        var find = editor.GetContribution<FindController>(FindController.Id)!;
        find.SetQuery("alpha");
        host.Frame();

        var editorRoot = host.FindBySlot("arc-code-editor")!;
        var findOverlay = host.FindBySlot("arc-code-editor-find");
        Assert.NotNull(findOverlay);

        var editorRect = editorRoot.GetBoundingClientRect();
        var findRect = findOverlay!.GetBoundingClientRect();

        Assert.True(findRect.X >= editorRect.X - 0.5f,
            $"Find overlay clipped on left at width={viewportWidth}: find.X={findRect.X:F1}, editor.X={editorRect.X:F1}");
        Assert.True(findRect.Right <= editorRect.Right + 0.5f,
            $"Find overlay clipped on right at width={viewportWidth}: find.Right={findRect.Right:F1}, editor.Right={editorRect.Right:F1}");

        var inputs = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-input", StringComparison.Ordinal)
            && findOverlay.IsInclusiveAncestorOf(e));
        Assert.Equal(2, inputs.Count);

        foreach (var inputEl in inputs)
        {
            var r = inputEl.GetBoundingClientRect();
            Assert.True(r.X >= editorRect.X - 0.5f, $"Input clipped on left at width={viewportWidth}: input.X={r.X:F1}, editor.X={editorRect.X:F1}");
            Assert.True(r.Right <= editorRect.Right + 0.5f, $"Input clipped on right at width={viewportWidth}: input.Right={r.Right:F1}, editor.Right={editorRect.Right:F1}");
            Assert.True(r.Width >= 90f, $"Input collapsed too narrow at width={viewportWidth}: width={r.Width:F1}");
            if (viewportWidth >= 900f)
            {
                Assert.True(r.Width >= 180f, $"Expected full w-48 input width (>=180px) at wide viewport, got {r.Width:F1}px");
            }
        }

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(bmp.Width > 0);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Issue #28: Strong contrast between current Find match and other matches ----

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FindMatchHighlight_StrongContrastBetweenCurrentAndOtherMatches_WhenFindInputHasFocus(bool darkModern)
    {
        var previousState = ArcThemeManager.Peek();
        try
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = darkModern ? ArcAppearance.Dark : ArcAppearance.Light });

            CodeEditor? editor = null;
            using var host = new ArcTestHost(width: 900f, height: 320f, resetTheme: false);
            host.Mount(new CodeEditor
            {
                Text = "alpha\nalpha\nalpha\n",
                LanguageId = "plaintext",
                ShowMinimap = false,
                UseVsCodeDarkModernPalette = darkModern,
                OnReady = e => editor = e,
            });

            Assert.NotNull(editor);
            var palette = editor!.Surface.Palette;
            Assert.True(palette.FindMatch.A - palette.FindMatchHighlight.A >= 0.35f,
                $"Expected strong alpha separation between current ({palette.FindMatch.A:F2}) and other ({palette.FindMatchHighlight.A:F2}) Find matches.");
            Assert.True(palette.FindMatchBorder.A >= 0.9f, "Expected crisp opaque border on current Find match.");

            editor.SetPosition(new EditorPosition(1, 1));
            Assert.True(editor.ShowFind());
            host.Frame();

            // Focus the Find input so the editor surface loses text focus (where InactiveSelectionBackground previously washed out the current match).
            var findInput = host.FindAll(static e => e.Tag == "input").First();
            findInput.Focus();
            host.Frame();
            Assert.False(editor.IsTextFocused);
            Assert.Equal(new EditorRange(1, 1, 1, 6), editor.GetActiveFindMatchRange());

            var editorRect = host.FindBySlot("arc-code-editor")!.GetBoundingClientRect();
            var bgClear = darkModern ? Color.FromRgb(0x1F, 0x1F, 0x1F) : Color.White;
            using var bmp = host.RenderBitmap(bgClear);

            var lineH = (float)editor.Surface.LineHeight;
            var x1 = editorRect.X + (float)editor.Surface.GetX(1, 1);
            var x2 = editorRect.X + (float)editor.Surface.GetX(1, 6);
            var currentRect = new Rect(x1, editorRect.Y + (float)editor.Surface.GetY(1), x2 - x1, lineH);
            // Use line 3 so its expanded border probe rect does not overlap line 1's bottom border.
            var otherRect = new Rect(x1, editorRect.Y + (float)editor.Surface.GetY(3), x2 - x1, lineH);

            // Border pixels for the active match must appear on line 1 and not on non-current line 2.
            var currentBorderRect = new Rect(currentRect.X - 2, currentRect.Y - 2, currentRect.Width + 4, currentRect.Height + 4);
            var otherBorderRect = new Rect(otherRect.X - 2, otherRect.Y - 2, otherRect.Width + 4, otherRect.Height + 4);
            var currentBorderPx = CountMatchingPixelsInRect(bmp, currentBorderRect, palette.FindMatchBorder, tolerance: 24);
            var otherBorderPx = CountMatchingPixelsInRect(bmp, otherBorderRect, palette.FindMatchBorder, tolerance: 24);
            Assert.True(currentBorderPx > 20, $"Expected crisp active-match border pixels on current match, got {currentBorderPx}");
            Assert.Equal(0, otherBorderPx);

            // Average RGB fill difference between current match and non-current match must be clearly distinct (not washed out).
            var (cr, cg, cb) = AverageRgbInRect(bmp, currentRect);
            var (orR, orG, orB) = AverageRgbInRect(bmp, otherRect);
            var rgbDistance = Math.Sqrt(Math.Pow(cr - orR, 2) + Math.Pow(cg - orG, 2) + Math.Pow(cb - orB, 2));
            Assert.True(rgbDistance > 40.0,
                $"Expected strong visual color separation (>40 RGB distance) between current match ({cr:F0},{cg:F0},{cb:F0}) and other match ({orR:F0},{orG:F0},{orB:F0}), got {rgbDistance:F1}");

            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            ArcThemeManager.Apply(previousState);
        }
    }

    // ---- Issue #26: DiffEditor overview ruler diff markers click-to-jump ----

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void DiffEditor_OverviewRulerClickOnDiffMarker_JumpsToCorrespondingHunk(bool sideBySide, bool hideUnchanged)
    {
        var origLines = Enumerable.Range(1, 120).Select(i => $"public int Line_{i:D3}() => {i};").ToArray();
        var modLines = (string[])origLines.Clone();
        modLines[9] = "public int Line_010_Changed() => 1010;";   // Hunk 1 at line 10
        modLines[59] = "public int Line_060_Changed() => 6060;";  // Hunk 2 at line 60
        modLines[104] = "public int Line_105_Changed() => 1050;"; // Hunk 3 at line 105

        DiffEditor? diff = null;
        using var host = new ArcTestHost(width: 960f, height: 320f);
        host.Mount(new DiffEditor
        {
            OriginalText = string.Join("\n", origLines),
            ModifiedText = string.Join("\n", modLines),
            LanguageId = "csharp",
            RenderSideBySide = sideBySide,
            HideUnchangedRegions = hideUnchanged,
            OnReady = d => diff = d,
        });

        Assert.NotNull(diff);
        host.Frame();
        Assert.NotNull(diff!.CurrentDiff);
        Assert.Equal(3, diff.CurrentDiff!.Changes.Count);

        var overviewEl = host.FindBySlot("arc-diff-overview");
        Assert.NotNull(overviewEl);
        Assert.Contains("cursor-pointer", overviewEl!.ClassName ?? string.Empty, StringComparison.Ordinal);

        var overviewRect = overviewEl.GetBoundingClientRect();
        Assert.True(overviewRect.Width >= 10f && overviewRect.Height >= 200f);

        var mod = diff.ModifiedEditor!;
        var orig = diff.OriginalEditor!;

        // 1. Click Hunk 3 marker (line 105) on right half of overview ruler -> jumps straight to line 105!
        var hunk3Y = overviewRect.Y + (float)((105 - 1) / 120.0 * overviewRect.Height) + 1f;
        var rightHalfX = overviewRect.X + overviewRect.Width * 0.75f;
        host.ClickAt(new Point(rightHalfX, hunk3Y));
        host.Frame();

        Assert.Equal(105, mod.GetPosition()?.LineNumber);
        var vpAfterHunk3 = mod.ViewModel!.ViewLayout.GetLinesViewportData();
        var viewLine105 = mod.ViewModel.CoordinatesConverter.ConvertModelPositionToViewPosition(new EditorPosition(105, 1)).LineNumber;
        Assert.InRange(viewLine105, vpAfterHunk3.StartLineNumber, vpAfterHunk3.EndLineNumber);
        if (sideBySide)
        {
            Assert.Equal(mod.ViewModel.ViewLayout.GetCurrentScrollTop(), orig.ViewModel!.ViewLayout.GetCurrentScrollTop(), precision: 1);
        }

        // 2. Click Hunk 2 marker (line 60) on left half of overview ruler -> jumps to line 60!
        var hunk2Y = overviewRect.Y + (float)((60 - 1) / 120.0 * overviewRect.Height) + 1f;
        var leftHalfX = overviewRect.X + overviewRect.Width * 0.25f;
        host.ClickAt(new Point(leftHalfX, hunk2Y));
        host.Frame();

        Assert.Equal(60, mod.GetPosition()?.LineNumber);
        var vpAfterHunk2 = mod.ViewModel.ViewLayout.GetLinesViewportData();
        var viewLine60 = mod.ViewModel.CoordinatesConverter.ConvertModelPositionToViewPosition(new EditorPosition(60, 1)).LineNumber;
        Assert.InRange(viewLine60, vpAfterHunk2.StartLineNumber, vpAfterHunk2.EndLineNumber);

        // 3. Click Hunk 1 marker (line 10) -> jumps back up to line 10!
        var hunk1Y = overviewRect.Y + (float)((10 - 1) / 120.0 * overviewRect.Height) + 1f;
        host.ClickAt(new Point(rightHalfX, hunk1Y));
        host.Frame();

        Assert.Equal(10, mod.GetPosition()?.LineNumber);

        // 4. Click blank track near line 82 -> scrolls viewport to reveal line ~82
        var blankY = overviewRect.Y + (float)((82 - 1) / 120.0 * overviewRect.Height);
        host.ClickAt(new Point(rightHalfX, blankY));
        host.Frame();

        var vpAfterBlank = mod.ViewModel.ViewLayout.GetLinesViewportData();
        var viewLine82 = mod.ViewModel.CoordinatesConverter.ConvertModelPositionToViewPosition(new EditorPosition(82, 1)).LineNumber;
        Assert.InRange(viewLine82, vpAfterBlank.StartLineNumber, vpAfterBlank.EndLineNumber);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        Assert.Empty(host.Diagnostics);
    }

    private sealed class ProportionalTestFontFace : FontFace
    {
        public const int UnitsPerEm = 1000;

        public ProportionalTestFontFace(string familyName)
        {
            Descriptor = new FontDescriptor(familyName, FontWeight.Normal, FontStyle.Normal);
            Metrics = new FontMetrics
            {
                UnitsPerEm = UnitsPerEm,
                Ascender = 800,
                Descender = -200,
                LineGap = 0,
                Hhea = new VerticalMetrics(800, -200, 0),
                Typo = new VerticalMetrics(800, -200, 0),
                Win = new VerticalMetrics(800, -200, 0),
                XHeight = 520,
                CapHeight = 720,
                UnderlinePosition = -100,
                UnderlineThickness = 50,
                StrikeoutPosition = 360,
                StrikeoutThickness = 50,
                IsFixedPitch = false,
                XMin = 0,
                YMin = -200,
                XMax = 960,
                YMax = 800,
                AdvanceWidthMax = 960,
            };
        }

        public override FontDescriptor Descriptor { get; }
        public override FontMetrics Metrics { get; }
        public override int GlyphCount => 128;
        public override OutlineFormat OutlineFormat => OutlineFormat.TrueType;
        public override ReadOnlyMemory<byte> GetTable(uint tag) => ReadOnlyMemory<byte>.Empty;
        public override IReadOnlyList<VariationAxis> Axes => Array.Empty<VariationAxis>();
        public override GlyphImage? GetColorGlyph(ushort glyph, float size) => null;

        public override bool TryGetGlyph(int codePoint, out ushort glyph)
        {
            if (codePoint is >= 32 and <= 126)
            {
                glyph = (ushort)codePoint;
                return true;
            }
            glyph = 0;
            return false;
        }

        public override int GetAdvance(ushort glyph) => (char)glyph switch
        {
            'i' or 'l' or 'I' or '.' or ',' or ':' or ';' or '!' or '|' => 260,
            ' ' => 300,
            'f' or 'j' or 'r' or 't' => 360,
            'm' or 'w' or 'M' or 'W' => 940,
            _ => 560,
        };

        public override bool TryGetGlyphBounds(ushort glyph, out Rect bounds)
        {
            var adv = GetAdvance(glyph);
            bounds = glyph != ' ' ? new Rect(0, -800, adv, 1000) : default;
            return glyph != ' ';
        }

        public override bool GetOutline(ushort glyph, in FontVariation variation, PathBuilder sink, in Matrix3x2 transform)
        {
            if (glyph == ' ' || glyph == 0) return true;
            var adv = GetAdvance(glyph);
            sink.MoveTo(Vector2.Transform(new Vector2(0, -800), transform));
            sink.LineTo(Vector2.Transform(new Vector2(adv, -800), transform));
            sink.LineTo(Vector2.Transform(new Vector2(adv, 200), transform));
            sink.LineTo(Vector2.Transform(new Vector2(0, 200), transform));
            sink.Close();
            return true;
        }
    }
}
