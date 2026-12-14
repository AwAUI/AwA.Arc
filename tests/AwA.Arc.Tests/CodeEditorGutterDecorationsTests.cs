using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.Arc.Editor;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CodeEditorGutterDecorationsTests
{
    private const string SampleCode = """
        namespace DebugDemo;

        public static class Runner
        {
            public static int Compute(int n)
            {
                var total = 0;
                for (var i = 0; i < n; i++)
                {
                    total += i;
                }
                return total;
            }
        }
        """;

    [Fact]
    public void DefaultEditor_HasZeroWidthGlyphMargin_AndZeroPixelRegressionAfterClearing()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = SampleCode,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.False(editor!.ShowGlyphMargin);
        Assert.False(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, editor.Gutter.GlyphMargin.EffectiveWidth);
        Assert.Empty(editor.BreakpointMarkers);
        Assert.Null(editor.DebugFrameMarker);

        var baselineGutterWidth = editor.Surface.GutterWidth;
        var baselineContentWidth = editor.Surface.ContentWidth;
        using var baselineBitmap = host.RenderBitmap(Color.Black);

        // Temporarily enable breakpoints + debug frame, then clear both
        editor.SetBreakpointMarkers([new CodeEditorBreakpointMarker(3, CodeEditorBreakpointVisualState.Verified)]);
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(5, IsTopFrame: true));
        host.Frame();
        Assert.True(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(18d, editor.Gutter.GlyphMargin.EffectiveWidth);
        Assert.Equal(baselineGutterWidth + 18d, editor.Surface.GutterWidth);
        Assert.Equal(baselineContentWidth - 18d, editor.Surface.ContentWidth);

        editor.SetBreakpointMarkers(null);
        editor.SetDebugFrameMarker(null);
        host.Frame();

        Assert.False(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, editor.Gutter.GlyphMargin.EffectiveWidth);
        Assert.Equal(baselineGutterWidth, editor.Surface.GutterWidth);
        Assert.Equal(baselineContentWidth, editor.Surface.ContentWidth);

        using var restoredBitmap = host.RenderBitmap(Color.Black);
        Assert.Equal(0, ArcTestHost.CountDifferentPixels(baselineBitmap, restoredBitmap));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlyphMargin_AutoVisibility_ExplicitToggle_AndDocumentPreMountSafety()
    {
        using var doc = new EditorDocument(new Uri("file:///debug-visibility.cs"), SampleCode, "csharp");

        // Pre-mount transient reconciliation description must NOT attach to EditorDocument.Model
        var transient = new CodeEditor(doc) { ShowGlyphMargin = true };
        transient.SetBreakpointMarkers([new CodeEditorBreakpointMarker(2)]);
        transient.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(4));
        Assert.Equal(0, doc.ViewCount);

        var showExplicit = new State<bool>(false);
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        host.Mount(() => new CodeEditor(doc)
        {
            ShowGlyphMargin = showExplicit.Value,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal(1, doc.ViewCount);
        Assert.False(editor!.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, editor.Gutter.GlyphMargin.EffectiveWidth);

        // 1. Subscribing GutterLineClicked auto-shows glyph margin; unsubscribing hides it
        Action<CodeEditorGutterClickEventArgs> handler = static _ => { };
        editor.GutterLineClicked += handler;
        host.Frame();
        Assert.True(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(18d, editor.Gutter.GlyphMargin.EffectiveWidth);

        editor.GutterLineClicked -= handler;
        host.Frame();
        Assert.False(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, editor.Gutter.GlyphMargin.EffectiveWidth);

        // 2. Declarative ShowGlyphMargin reconciliation via AdoptProps
        showExplicit.Value = true;
        host.Frame();
        Assert.True(editor.ShowGlyphMargin);
        Assert.True(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(18d, editor.Gutter.GlyphMargin.EffectiveWidth);

        showExplicit.Value = false;
        host.Frame();
        Assert.False(editor.ShowGlyphMargin);
        Assert.False(editor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, editor.Gutter.GlyphMargin.EffectiveWidth);
        Assert.Equal(1, doc.ViewCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SetBreakpointMarkers_AndDebugFrame_ValidateDeduplicateCopyAndIgnoreOutOfBounds()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = "line1\nline2\nline3\nline4\nline5",
            LanguageId = "plaintext",
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);

        var input = new List<CodeEditorBreakpointMarker>
        {
            new(0, CodeEditorBreakpointVisualState.Verified, "invalid-zero"),
            new(-4, CodeEditorBreakpointVisualState.Disabled, "invalid-neg"),
            new(4, CodeEditorBreakpointVisualState.Verified, "first-4"),
            new(2, CodeEditorBreakpointVisualState.Logpoint, "log-2"),
            new(4, CodeEditorBreakpointVisualState.Conditional, "last-4"),
            new(999, CodeEditorBreakpointVisualState.Unverified, "beyond-eof"),
        };

        editor!.SetBreakpointMarkers(input);

        // Mutating caller list after SetBreakpointMarkers must not affect stored markers
        input.Clear();
        input.Add(new CodeEditorBreakpointMarker(1, CodeEditorBreakpointVisualState.Disabled));

        Assert.Equal(3, editor.BreakpointMarkers.Count);
        Assert.Equal(new CodeEditorBreakpointMarker(2, CodeEditorBreakpointVisualState.Logpoint, "log-2"), editor.BreakpointMarkers[0]);
        Assert.Equal(new CodeEditorBreakpointMarker(4, CodeEditorBreakpointVisualState.Conditional, "last-4"), editor.BreakpointMarkers[1]);
        Assert.Equal(new CodeEditorBreakpointMarker(999, CodeEditorBreakpointVisualState.Unverified, "beyond-eof"), editor.BreakpointMarkers[2]);

        // Invalid debug frame line (< 1) clears frame cleanly without throwing
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(0));
        Assert.Null(editor.DebugFrameMarker);
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(-2));
        Assert.Null(editor.DebugFrameMarker);

        // Out-of-bounds debug frame (> LineCount) is retained and safely skipped during paint
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(500, IsTopFrame: true));
        Assert.Equal(new CodeEditorDebugFrameMarker(500, IsTopFrame: true), editor.DebugFrameMarker);
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        }

        // Document replacement to fewer lines keeps markers without throwing out-of-bounds
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(4, IsTopFrame: true));
        editor.SetText("only-one-line");
        host.Frame();
        using (var bmpShort = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmpShort, Color.Black) > 200);
        }
        Assert.Equal(3, editor.BreakpointMarkers.Count);
        Assert.Equal(new CodeEditorDebugFrameMarker(4, IsTopFrame: true), editor.DebugFrameMarker);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AllFiveBreakpointStates_AndStackedDebugFrameHighlight_RenderAndClearCleanly()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = SampleCode,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowGlyphMargin = true,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var rect = editorEl!.GetBoundingClientRect();

        // Put cursor on line 10 so current-line highlight doesn't overlap lines 1..6
        editor!.SetPosition(new EditorPosition(10, 1));
        host.Frame();

        using var emptyGlyphBitmap = host.RenderBitmap(Color.Black);

        // Project all 5 visual breakpoint states on lines 1..5
        editor.SetBreakpointMarkers(
        [
            new CodeEditorBreakpointMarker(1, CodeEditorBreakpointVisualState.Verified),
            new CodeEditorBreakpointMarker(2, CodeEditorBreakpointVisualState.Unverified),
            new CodeEditorBreakpointMarker(3, CodeEditorBreakpointVisualState.Disabled),
            new CodeEditorBreakpointMarker(4, CodeEditorBreakpointVisualState.Conditional, "n > 0"),
            new CodeEditorBreakpointMarker(5, CodeEditorBreakpointVisualState.Logpoint, "total={total}"),
        ]);
        host.Frame();
        using var allStatesBitmap = host.RenderBitmap(Color.Black);

        const int glyphStripWidth = 28;
        var lineTops = new int[6];
        var lineHeightPx = (int)Math.Floor(editor.Surface.LineHeight);
        for (var line = 1; line <= 5; line++)
        {
            var y0 = (int)Math.Floor(rect.Y + editor.Surface.GetY(line));
            var y1 = (int)Math.Ceiling(y0 + editor.Surface.LineHeight);
            lineTops[line] = y0;
            var diff = CountDifferentPixelsInRect(emptyGlyphBitmap, allStatesBitmap, (int)rect.X, y0, (int)rect.X + glyphStripWidth, y1);
            Assert.True(diff > 15, $"Expected breakpoint state on line {line} to render visible glyph pixels, got {diff}");
        }

        // Verify all 5 breakpoint visual states render distinct glyph silhouettes/colors from one another
        for (var a = 1; a <= 5; a++)
        {
            for (var b = a + 1; b <= 5; b++)
            {
                var pairDiff = CountDifferentPixelsBetweenPatches(
                    allStatesBitmap,
                    (int)rect.X, lineTops[a],
                    (int)rect.X, lineTops[b],
                    glyphStripWidth, lineHeightPx);
                Assert.True(pairDiff > 5, $"Expected breakpoint states on lines {a} and {b} to be visually distinct, got {pairDiff} differing pixels");
            }
        }

        // Stack TopFrame execution marker on line 1 (which already has a Verified breakpoint!)
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(1, IsTopFrame: true));
        host.Frame();
        using var topFrameBitmap = host.RenderBitmap(Color.Black);

        var line1Top = (int)Math.Floor(rect.Y + editor.Surface.GetY(1));
        var line1Bottom = (int)Math.Ceiling(line1Top + editor.Surface.LineHeight);
        var contentLeft = (int)Math.Ceiling(rect.X + editor.Surface.GutterWidth + 2);
        var contentRight = (int)Math.Floor(rect.X + editor.Surface.GutterWidth + editor.Surface.ContentWidth - 2);

        var stackedGlyphDiff = CountDifferentPixelsInRect(allStatesBitmap, topFrameBitmap, (int)rect.X, line1Top, (int)rect.X + glyphStripWidth, line1Bottom);
        var topFrameContentDiff = CountDifferentPixelsInRect(allStatesBitmap, topFrameBitmap, contentLeft, line1Top, contentRight, line1Bottom);
        Assert.True(stackedGlyphDiff > 15, $"Expected TopFrame arrow overlaid on breakpoint to alter glyph pixels, got {stackedGlyphDiff}");
        Assert.True(topFrameContentDiff > 500, $"Expected TopFrame full-line highlight pixels, got {topFrameContentDiff}");

        // Switch to non-TopFrame (secondary stack frame) on line 1 -> visibly distinct from TopFrame
        editor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(1, IsTopFrame: false));
        host.Frame();
        using var secondaryFrameBitmap = host.RenderBitmap(Color.Black);

        var frameModeContentDiff = CountDifferentPixelsInRect(topFrameBitmap, secondaryFrameBitmap, contentLeft, line1Top, contentRight, line1Bottom);
        Assert.True(frameModeContentDiff > 500, $"Expected non-TopFrame highlight to differ visually from TopFrame, got {frameModeContentDiff}");

        // Clearing debug frame restores content & glyph pixels back to breakpoint-only state
        editor.SetDebugFrameMarker(null);
        host.Frame();
        using var clearedFrameBitmap = host.RenderBitmap(Color.Black);

        Assert.Null(editor.DebugFrameMarker);
        Assert.Equal(0, CountDifferentPixelsInRect(allStatesBitmap, clearedFrameBitmap, contentLeft, line1Top, contentRight, line1Bottom));
        Assert.Equal(0, CountDifferentPixelsInRect(allStatesBitmap, clearedFrameBitmap, (int)rect.X, line1Top, (int)rect.X + glyphStripWidth, line1Bottom));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlyphMargin_HoverPreview_DrawsOnEmptyLine_AndClearsOnExit()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = SampleCode,
            LanguageId = "csharp",
            ShowGlyphMargin = true,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var rect = editorEl!.GetBoundingClientRect();

        using var beforeHover = host.RenderBitmap(Color.Black);

        var line4Top = (int)Math.Floor(rect.Y + editor!.Surface.GetY(4));
        var line4Bottom = (int)Math.Ceiling(line4Top + editor.Surface.LineHeight);
        var glyphCenterX = rect.X + 19f;
        var line4CenterY = (float)(rect.Y + editor.Surface.GetY(4) + editor.Surface.LineHeight * 0.5);

        host.MoveTo(new Point(glyphCenterX, line4CenterY));
        using var duringHover = host.RenderBitmap(Color.Black);

        var hoverDiff = CountDifferentPixelsInRect(beforeHover, duringHover, (int)rect.X, line4Top, (int)rect.X + 28, line4Bottom);
        Assert.True(hoverDiff > 15, $"Expected hover preview dot in glyph margin on line 4, got {hoverDiff}");

        // Move pointer into code content area -> preview dot clears
        host.MoveTo(new Point((float)(rect.X + editor.Surface.GutterWidth + 40), line4CenterY));
        using var afterHover = host.RenderBitmap(Color.Black);

        Assert.Equal(0, CountDifferentPixelsInRect(beforeHover, afterHover, (int)rect.X, line4Top, (int)rect.X + 28, line4Bottom));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GutterLineClicked_HitsAccurateLine_RespectsHandled_AndForwardsButtonAndModifiers()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = "line1\nline2\nline3\nline4\nline5\nline6",
            LanguageId = "plaintext",
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var events = new List<CodeEditorGutterClickEventArgs>();
        var shouldHandle = true;
        editor!.GutterLineClicked += args =>
        {
            events.Add(args);
            args.Handled = shouldHandle;
        };
        host.Frame();

        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var rect = editorEl!.GetBoundingClientRect();

        // Set explicit selection on line 1
        var initialSelection = new EditorSelection(1, 1, 1, 5);
        editor.SetSelection(initialSelection);
        host.Frame();

        var glyphX = rect.X + 19f;

        // 1. Left-click line 4 with Handled = true -> fires event, preserves selection
        var line4Y = (float)(rect.Y + editor.Surface.GetY(4) + editor.Surface.LineHeight * 0.5);
        host.ClickAt(new Point(glyphX, line4Y));

        Assert.Single(events);
        Assert.Equal(4, events[0].LineNumber);
        Assert.Equal(4, events[0].ViewLineNumber);
        Assert.Equal(PointerButtons.Left, events[0].Button);
        Assert.Equal(KeyModifiers.None, events[0].Modifiers);
        Assert.Equal(initialSelection, editor.GetSelection());

        // 2. Shift + Left-click line 3 -> forwards KeyModifiers.Shift
        var line3Y = (float)(rect.Y + editor.Surface.GetY(3) + editor.Surface.LineHeight * 0.5);
        host.PointerDown(new Point(glyphX, line3Y), PointerButtons.Left, KeyModifiers.Shift);
        host.PointerUp(new Point(glyphX, line3Y), PointerButtons.Left, KeyModifiers.Shift);

        Assert.Equal(2, events.Count);
        Assert.Equal(3, events[1].LineNumber);
        Assert.Equal(3, events[1].ViewLineNumber);
        Assert.Equal(PointerButtons.Left, events[1].Button);
        Assert.Equal(KeyModifiers.Shift, events[1].Modifiers);
        Assert.Equal(initialSelection, editor.GetSelection());

        // 3. Right-click line 6 with Handled = false -> forwards Right button and does not alter selection
        shouldHandle = false;
        var line6Y = (float)(rect.Y + editor.Surface.GetY(6) + editor.Surface.LineHeight * 0.5);
        host.PointerDown(new Point(glyphX, line6Y), PointerButtons.Right, KeyModifiers.None);
        host.PointerUp(new Point(glyphX, line6Y), PointerButtons.Right, KeyModifiers.None);

        Assert.Equal(3, events.Count);
        Assert.Equal(6, events[2].LineNumber);
        Assert.Equal(PointerButtons.Right, events[2].Button);
        Assert.Equal(initialSelection, editor.GetSelection());

        // 4. Left-click line 5 with Handled = false -> falls through to whole-line selection
        var line5Y = (float)(rect.Y + editor.Surface.GetY(5) + editor.Surface.LineHeight * 0.5);
        host.ClickAt(new Point(glyphX, line5Y));

        Assert.Equal(4, events.Count);
        Assert.Equal(5, events[3].LineNumber);
        var selectedAfterUnhandled = editor.GetSelection();
        Assert.NotNull(selectedAfterUnhandled);
        Assert.Equal(5, selectedAfterUnhandled!.Value.StartLineNumber);
        Assert.Equal(5, selectedAfterUnhandled.Value.EndLineNumber);

        // 5. Clicking empty gutter whitespace below the last line must NOT raise GutterLineClicked
        var belowLastLineY = (float)(rect.Y + editor.Surface.GetY(6) + editor.Surface.LineHeight * 4.0);
        host.ClickAt(new Point(glyphX, belowLastLineY));
        Assert.Equal(4, events.Count);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GutterLineClicked_ScrolledAndWordWrapped_ReportsExactModelAndViewLines()
    {
        // Part 1: Scrolled multi-line document
        var manyLines = string.Join('\n', Enumerable.Range(1, 120).Select(static i => $"var line_{i} = {i};"));
        CodeEditor? scrolledEditor = null;
        using (var host = new ArcTestHost(width: 720f, height: 320f))
        {
            host.Mount(new CodeEditor
            {
                Text = manyLines,
                LanguageId = "csharp",
                ShowMinimap = false,
                OnReady = e => scrolledEditor = e,
            });

            Assert.NotNull(scrolledEditor);
            var clicks = new List<CodeEditorGutterClickEventArgs>();
            scrolledEditor!.GutterLineClicked += e =>
            {
                clicks.Add(e);
                e.Handled = true;
            };
            host.Frame();

            scrolledEditor.RevealLineInCenter(65);
            host.Frame();
            Assert.True(scrolledEditor.ViewModel!.ViewLayout.GetCurrentScrollTop() > 100);

            var rect = host.FindBySlot("arc-code-editor")!.GetBoundingClientRect();
            var line65Y = (float)(rect.Y + scrolledEditor.Surface.GetY(65) + scrolledEditor.Surface.LineHeight * 0.5);
            host.ClickAt(new Point(rect.X + 19f, line65Y));

            Assert.Single(clicks);
            Assert.Equal(65, clicks[0].LineNumber);
            Assert.Equal(65, clicks[0].ViewLineNumber);
            Assert.Empty(host.Diagnostics);
        }

        // Part 2: Word-wrapped document (multiple view lines per single model line)
        var wrappedText = "first\n" + string.Join(' ', Enumerable.Repeat("wrapping_segment", 6)) + "\nthird";
        CodeEditor? wrappedEditor = null;
        using (var host = new ArcTestHost(width: 300f, height: 360f))
        {
            host.Mount(new CodeEditor
            {
                Text = wrappedText,
                LanguageId = "plaintext",
                WordWrap = true,
                ShowMinimap = false,
                InlineStyle = "height:360px;",
                OnReady = e => wrappedEditor = e,
            });

            Assert.NotNull(wrappedEditor);
            var clicks = new List<CodeEditorGutterClickEventArgs>();
            wrappedEditor!.GutterLineClicked += e =>
            {
                clicks.Add(e);
                e.Handled = true;
            };
            host.Frame();

            var vm = wrappedEditor.ViewModel!;
            var modelLine2Range = vm.CoordinatesConverter.ConvertModelRangeToViewRange(
                new TextRange(2, 1, 2, wrappedEditor.Model.GetLineMaxColumn(2)));
            Assert.True(modelLine2Range.EndLineNumber > modelLine2Range.StartLineNumber,
                $"Expected model line 2 to wrap across multiple view lines, got {modelLine2Range}");

            var rect = host.FindBySlot("arc-code-editor")!.GetBoundingClientRect();
            var glyphX = rect.X + 19f;

            // Click first wrapped view line of model line 2
            var firstWrapY = (float)(rect.Y + wrappedEditor.Surface.GetY(modelLine2Range.StartLineNumber) + wrappedEditor.Surface.LineHeight * 0.5);
            Assert.True(firstWrapY < rect.Bottom, $"firstWrapY={firstWrapY}, rect={rect}");
            host.ClickAt(new Point(glyphX, firstWrapY));

            // Click final continuation view line of model line 2
            var lastWrapY = (float)(rect.Y + wrappedEditor.Surface.GetY(modelLine2Range.EndLineNumber) + wrappedEditor.Surface.LineHeight * 0.5);
            Assert.True(lastWrapY < rect.Bottom, $"lastWrapY={lastWrapY}, rect={rect}");
            host.ClickAt(new Point(glyphX, lastWrapY));

            // Click model line 3 (which sits below all wrapped segments of line 2)
            var line3View = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(new EditorPosition(3, 1)).LineNumber;
            var line3Y = (float)(rect.Y + wrappedEditor.Surface.GetY(line3View) + wrappedEditor.Surface.LineHeight * 0.5);
            Assert.True(line3Y < rect.Bottom, $"line3Y={line3Y}, rect={rect}");
            host.ClickAt(new Point(glyphX, line3Y));

            Assert.Equal(3, clicks.Count);
            Assert.Equal(2, clicks[0].LineNumber);
            Assert.Equal(modelLine2Range.StartLineNumber, clicks[0].ViewLineNumber);

            Assert.Equal(2, clicks[1].LineNumber);
            Assert.Equal(modelLine2Range.EndLineNumber, clicks[1].ViewLineNumber);

            Assert.Equal(3, clicks[2].LineNumber);
            Assert.Equal(line3View, clicks[2].ViewLineNumber);

            // Rendering debug frame + breakpoint on the wrapped model line succeeds with zero diagnostics
            wrappedEditor.SetBreakpointMarkers([new CodeEditorBreakpointMarker(2, CodeEditorBreakpointVisualState.Verified)]);
            wrappedEditor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(2, IsTopFrame: true));
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void SharedEditorDocument_TwoEditors_ProjectIndependentBreakpointsAndDebugFrames()
    {
        using var doc = new EditorDocument(new Uri("file:///shared-debug.cs"), SampleCode, "csharp");
        CodeEditor? leftEditor = null;
        CodeEditor? rightEditor = null;

        using var host = new ArcTestHost(width: 960f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new Div
        {
            Style = "display:flex;flex-direction:row;width:960px;height:360px;",
            Children =
            [
                new Div
                {
                    Style = "flex:1;height:100%;",
                    Children =
                    [
                        new CodeEditor(doc)
                        {
                            ShowMinimap = false,
                            OnReady = e => leftEditor = e,
                        },
                    ],
                },
                new Div
                {
                    Style = "flex:1;height:100%;",
                    Children =
                    [
                        new CodeEditor(doc)
                        {
                            ShowMinimap = false,
                            OnReady = e => rightEditor = e,
                        },
                    ],
                },
            ],
        });

        Assert.NotNull(leftEditor);
        Assert.NotNull(rightEditor);
        Assert.NotSame(leftEditor, rightEditor);
        Assert.Equal(2, doc.ViewCount);

        var leftClicks = new List<int>();
        var rightClicks = new List<int>();
        Action<CodeEditorGutterClickEventArgs> leftHandler = e => { leftClicks.Add(e.LineNumber); e.Handled = true; };
        Action<CodeEditorGutterClickEventArgs> rightHandler = e => { rightClicks.Add(e.LineNumber); e.Handled = true; };
        leftEditor!.GutterLineClicked += leftHandler;
        rightEditor!.GutterLineClicked += rightHandler;

        leftEditor.SetBreakpointMarkers(
        [
            new CodeEditorBreakpointMarker(2, CodeEditorBreakpointVisualState.Verified),
            new CodeEditorBreakpointMarker(5, CodeEditorBreakpointVisualState.Conditional),
        ]);
        leftEditor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(2, IsTopFrame: true));

        rightEditor.SetBreakpointMarkers(
        [
            new CodeEditorBreakpointMarker(7, CodeEditorBreakpointVisualState.Logpoint),
        ]);
        rightEditor.SetDebugFrameMarker(new CodeEditorDebugFrameMarker(7, IsTopFrame: false));
        host.Frame();

        // State isolation
        Assert.Equal([2, 5], leftEditor.BreakpointMarkers.Select(static m => m.LineNumber).ToArray());
        Assert.Equal([7], rightEditor.BreakpointMarkers.Select(static m => m.LineNumber).ToArray());
        Assert.Equal(new CodeEditorDebugFrameMarker(2, IsTopFrame: true), leftEditor.DebugFrameMarker);
        Assert.Equal(new CodeEditorDebugFrameMarker(7, IsTopFrame: false), rightEditor.DebugFrameMarker);

        // Click isolation across split views
        var editorEls = host.FindAllBySlot("arc-code-editor");
        Assert.Equal(2, editorEls.Count);
        var leftRect = editorEls[0].GetBoundingClientRect();
        var rightRect = editorEls[1].GetBoundingClientRect();

        host.ClickAt(new Point(leftRect.X + 19f, (float)(leftRect.Y + leftEditor.Surface.GetY(3) + leftEditor.Surface.LineHeight * 0.5)));
        host.ClickAt(new Point(rightRect.X + 19f, (float)(rightRect.Y + rightEditor.Surface.GetY(8) + rightEditor.Surface.LineHeight * 0.5)));
        Assert.Equal([3], leftClicks);
        Assert.Equal([8], rightClicks);

        using var bothPainted = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bothPainted, Color.Black) > 2000);

        // Clearing left editor's debug state & click handler hides ONLY left glyph margin
        leftEditor.SetBreakpointMarkers(null);
        leftEditor.SetDebugFrameMarker(null);
        leftEditor.GutterLineClicked -= leftHandler;
        host.Frame();
        Assert.Empty(leftEditor.BreakpointMarkers);
        Assert.Null(leftEditor.DebugFrameMarker);
        Assert.False(leftEditor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(0d, leftEditor.Gutter.GlyphMargin.EffectiveWidth);
        Assert.Single(rightEditor.BreakpointMarkers);
        Assert.Equal(new CodeEditorDebugFrameMarker(7, IsTopFrame: false), rightEditor.DebugFrameMarker);
        Assert.True(rightEditor.Gutter.GlyphMargin.IsVisible);
        Assert.Equal(18d, rightEditor.Gutter.GlyphMargin.EffectiveWidth);

        Assert.Empty(host.Diagnostics);
    }

    private static int CountDifferentPixelsInRect(Bitmap a, Bitmap b, int x0, int y0, int x1, int y1, byte tolerance = 2)
    {
        var minX = Math.Clamp(x0, 0, Math.Min(a.Width, b.Width));
        var maxX = Math.Clamp(x1, minX, Math.Min(a.Width, b.Width));
        var minY = Math.Clamp(y0, 0, Math.Min(a.Height, b.Height));
        var maxY = Math.Clamp(y1, minY, Math.Min(a.Height, b.Height));

        var diff = 0;
        for (var y = minY; y < maxY; y++)
        {
            var rowA = a.GetRow(y);
            var rowB = b.GetRow(y);
            for (var x = minX; x < maxX; x++)
            {
                var i = x * 4;
                if (Math.Abs(rowA[i] - rowB[i]) > tolerance ||
                    Math.Abs(rowA[i + 1] - rowB[i + 1]) > tolerance ||
                    Math.Abs(rowA[i + 2] - rowB[i + 2]) > tolerance ||
                    Math.Abs(rowA[i + 3] - rowB[i + 3]) > tolerance)
                {
                    diff++;
                }
            }
        }
        return diff;
    }

    private static int CountDifferentPixelsBetweenPatches(
        Bitmap bitmap,
        int xA, int yA,
        int xB, int yB,
        int width, int height,
        byte tolerance = 2)
    {
        var maxW = Math.Min(width, Math.Min(bitmap.Width - xA, bitmap.Width - xB));
        var maxH = Math.Min(height, Math.Min(bitmap.Height - yA, bitmap.Height - yB));
        if (maxW <= 0 || maxH <= 0 || xA < 0 || xB < 0 || yA < 0 || yB < 0) return 0;

        var diff = 0;
        for (var dy = 0; dy < maxH; dy++)
        {
            var rowA = bitmap.GetRow(yA + dy);
            var rowB = bitmap.GetRow(yB + dy);
            for (var dx = 0; dx < maxW; dx++)
            {
                var ia = (xA + dx) * 4;
                var ib = (xB + dx) * 4;
                if (Math.Abs(rowA[ia] - rowB[ib]) > tolerance ||
                    Math.Abs(rowA[ia + 1] - rowB[ib + 1]) > tolerance ||
                    Math.Abs(rowA[ia + 2] - rowB[ib + 2]) > tolerance ||
                    Math.Abs(rowA[ia + 3] - rowB[ib + 3]) > tolerance)
                {
                    diff++;
                }
            }
        }
        return diff;
    }
}
