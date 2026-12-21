using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Terminal;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class TerminalTests
{
    [Fact]
    public void ManagedVtBackend_ParsesSgrTrueColorCursorOscAndWideGlyphs()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        string? lastTitle = null;
        int bells = 0;
        vt.TitleChanged += (_, t) => lastTitle = t;
        vt.Bell += (_, _) => bells++;

        vt.Feed("\x1b]2;AwA Terminal\x07");
        vt.Feed("\x1b]133;A\x07$ \x1b]133;B\x07");
        vt.Feed("\x1b[1;38;2;255;120;40;4:3mHello\x1b[0m \x1b]8;;https://awaui.com\x1b\\Link\x1b]8;;\x1b\\\r\n");
        vt.Feed("中文宽字符\x07");

        Assert.Equal("AwA Terminal", lastTitle);
        Assert.Equal(1, bells);

        var frame = vt.CaptureFrame();
        Assert.Equal(10, frame.Rows.Length);
        Assert.Equal(60, frame.Columns);
        Assert.Contains("$ Hello Link", frame.Rows[0].GetPlainText());
        Assert.True((frame.Rows[0].Flags & RowFlags.PromptLine) != 0);
        Assert.True((frame.Rows[0].Flags & RowFlags.HasHyperlink) != 0);
        Assert.Single(frame.Links);
        Assert.Equal("https://awaui.com", frame.Links[0]);

        // Verify TrueColor + Bold + Curly underline on 'H' (column 2)
        ulong cellH = frame.Rows[0].Cells[2];
        Assert.Equal((uint)'H', TCell.Codepoint(cellH));
        var styleH = frame.Rows[0].Styles[TCell.StyleIndex(cellH)];
        Assert.True((styleH.Flags & StyleFlags.Bold) != 0);
        Assert.Equal(UnderlineStyle.Curly, styleH.Underline);
        Assert.Equal(new TerminalRgb(255, 120, 40), styleH.Foreground.ToRgb());

        // Verify CJK wide cell + spacer tail on row 1
        ulong cellCjk = frame.Rows[1].Cells[0];
        Assert.Equal(CellWidth.Wide, TCell.Width(cellCjk));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(frame.Rows[1].Cells[1]));
        Assert.Equal("中文宽字符", frame.Rows[1].GetPlainText());
    }

    [Fact]
    public void ManagedVtBackend_SupportsAltScreenScrollbackSelectionAndSearch()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 4, maxScrollback: 100);
        for (int i = 1; i <= 8; i++)
        {
            vt.Feed($"line-{i} needle\r\n");
        }

        var bottom = vt.CaptureFrame();
        Assert.True(bottom.Scrollbar.TotalRows > 4);
        Assert.True(bottom.Scrollbar.IsAtBottom);

        // Search across scrollback + active screen
        vt.Search("needle");
        var searchFrame = vt.CaptureFrame();
        Assert.NotNull(searchFrame.Search);
        Assert.Equal(8, searchFrame.Search!.TotalMatches);
        vt.NextMatch();

        // Scroll to top and select word/range
        vt.Scroll(ViewportScroll.Top);
        var topFrame = vt.CaptureFrame();
        Assert.Equal(0, topFrame.Scrollbar.Offset);
        Assert.Contains("line-1", topFrame.Rows[0].GetPlainText());

        vt.Select(SelectionRequest.Range(new ViewportPoint(0, 0), new ViewportPoint(5, 0)));
        Assert.Equal("line-1", vt.GetSelectedText(TextFormat.Plain));
        Assert.Contains("<span>line-1</span>", vt.GetSelectedText(TextFormat.Html));

        // Alternate screen switch preserves primary buffer
        vt.Feed("\x1b[?1049hALT SCREEN");
        Assert.True(vt.IsAlternateScreen);
        Assert.Contains("ALT SCREEN", vt.CaptureFrame().Rows[0].GetPlainText());
        vt.Feed("\x1b[?1049l");
        Assert.False(vt.IsAlternateScreen);
    }

    [Fact]
    public void ColorMathAndInputEncoder_ComputeContrastAndVtSequences()
    {
        var darkBg = new TerminalRgb(20, 22, 27);
        var dimFg = new TerminalRgb(40, 42, 48);
        var adjusted = TerminalColorMath.EnsureContrast(dimFg, darkBg, 4.5);
        Assert.True(TerminalColorMath.ContrastRatio(adjusted, darkBg) >= 4.5);

        Assert.Equal("\x1b[A", Encoding.ASCII.GetString(TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("ArrowUp"), applicationCursorKeys: false)));
        Assert.Equal("\x1bOA", Encoding.ASCII.GetString(TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("ArrowUp"), applicationCursorKeys: true)));
        Assert.Equal([0x03], TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("c", TerminalKeyModifiers.Control)));
        Assert.Equal("\x1b[200~hello\x1b[201~", Encoding.UTF8.GetString(TerminalInputEncoder.EncodePaste("hello", bracketedPasteMode: true)));
    }

    [Fact]
    public void TerminalView_HeadlessSoftwareRenderAndRowCacheReuse()
    {
        using var vt = new ManagedVtBackend(columns: 50, rows: 12);
        vt.Feed("\x1b]2;CI Terminal\x07");
        vt.Feed("┌──────────┐\r\n│ \x1b[32mPASS 100\x1b[0m │\r\n└──────────┘\r\n");
        vt.Feed("\x1b[48;5;24mStatus Bar\x1b[0m");
        vt.Select(SelectionRequest.Line(new ViewportPoint(0, 1)));

        byte[]? capturedInput = null;
        var view = new TerminalView
        {
            Backend = vt,
            ShowHeader = true,
            Width = 520f,
            Height = 280f,
            ImeCompositionText = "你好",
            OnData = bytes => capturedInput = bytes,
        };

        using var host = new MediaProtocolHost(640f, 400f);
        host.Mount(view);

        using var bmp1 = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp1, Color.White) > 50000);
        Assert.True(view.RowCache.Misses > 0);

        // Update a single row so the view repaints: unchanged rows hit the row cache
        long hitsBefore = view.RowCache.Hits;
        vt.Feed("\x1b[5;1HRow 5 updated");
        host.Frame();
        using var bmp2 = host.RenderBitmap(Color.White);
        Assert.True(view.RowCache.Hits > hitsBefore);

        // Verify key & IME input dispatch
        view.HandleKeyInput(new TerminalKeyEvent("Enter"));
        Assert.Equal("\r"u8.ToArray(), capturedInput);
        view.CommitImeText("测试");
        Assert.Equal("测试", Encoding.UTF8.GetString(capturedInput!));
    }

    [Fact]
    public void TerminalView_StreamingOutputAndSelectionDrag_ZeroRebuilds()
    {
        using var vt = new ManagedVtBackend(columns: 50, rows: 12);
        vt.Feed("Ready $ \r\n");

        var view = new TerminalView
        {
            Backend = vt,
            ShowHeader = true,
            Width = 520f,
            Height = 280f,
        };

        using var host = new MediaProtocolHost(640f, 400f);
        host.Mount(view);

        int buildsInitial = view.BuildCount;

        // Streaming 20 terminal output chunks must repaint the DrawingSurface with ZERO VDOM rebuilds
        for (int i = 0; i < 20; i++)
        {
            vt.Feed($"log line {i:D2}: streaming zero-rebuild frame\r\n");
            host.Frame();
        }
        Assert.Equal(buildsInitial, view.BuildCount);

        // Dragging text selection across the terminal surface must also cause ZERO VDOM rebuilds
        var surface = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(surface);
        var rect = surface!.GetBoundingClientRect();
        var startPt = new Point(rect.Left + 20f, rect.Top + 20f);
        host.PointerDown(startPt);
        for (int i = 1; i <= 15; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 10f, startPt.Y + i * 4f));
        }
        host.PointerUp(new Point(startPt.X + 150f, startPt.Y + 60f));
        Assert.Equal(buildsInitial, view.BuildCount);
    }

    [Fact]
    public void TerminalTextMetrics_ParsesCssFontFamilies_WithPlatformFallbacksAndWeakCache()
    {
        var parsedQuoted = TerminalTextMetrics.ParseFontFamilies(
            " 'SF Mono', \"Menlo\", Monaco, 'Cascadia Code', Consolas, JetBrains Mono, monospace ",
            isMacOs: true,
            isWindows: false);
        Assert.Equal("SF Mono", parsedQuoted[0]);
        Assert.Equal("Menlo", parsedQuoted[1]);
        Assert.Equal("Monaco", parsedQuoted[2]);
        Assert.Equal("Cascadia Code", parsedQuoted[3]);
        Assert.Equal("Consolas", parsedQuoted[4]);
        Assert.Equal("JetBrains Mono", parsedQuoted[5]);
        Assert.Equal("monospace", parsedQuoted[^1]);
        Assert.Equal(parsedQuoted.Length, parsedQuoted.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var macExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, SFMono-Regular, monospace", isMacOs: true, isWindows: false);
        Assert.Equal(["SF Mono", "Menlo", "Monaco", "JetBrains Mono", "monospace"], macExpanded);

        var winExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, monospace", isMacOs: false, isWindows: true);
        Assert.Equal(["Cascadia Code", "Consolas", "Courier New", "monospace"], winExpanded);

        var linuxExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, monospace", isMacOs: false, isWindows: false);
        Assert.Equal(["JetBrains Mono", "DejaVu Sans Mono", "Liberation Mono", "Ubuntu Mono", "monospace"], linuxExpanded);

        var emptyFallback = TerminalTextMetrics.ParseFontFamilies("   ", isMacOs: true, isWindows: false);
        Assert.Equal(["SF Mono", "Menlo", "Monaco", "JetBrains Mono", "monospace"], emptyFallback);

        // Verify per-engine cache is strictly bounded at 64 entries
        var engine = new TestTextEngine();
        for (int i = 0; i < 90; i++)
        {
            _ = TerminalTextMetrics.GetOrCreate(engine, "SF Mono, Menlo, monospace", 10f + i * 0.25f, 1.25);
        }
        Assert.InRange(TerminalTextMetrics.GetCachedCountForEngine(engine), 1, TerminalTextMetrics.MaxEntriesPerEngine);

        // Verify weak engine cache does not pin temporary TextEngine instances
        var weakEngine = CreateTerminalMetricsOnTempEngine();
        for (int attempt = 0; attempt < 6 && IsAlive(weakEngine); attempt++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        Assert.False(IsAlive(weakEngine), "TerminalTextMetrics static cache pinned a temporary TextEngine.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<TextEngine> CreateTerminalMetricsOnTempEngine()
    {
        var temp = new TestTextEngine();
        var metrics = TerminalTextMetrics.GetOrCreate(temp, "SF Mono, Menlo, monospace", 13f, 1.25);
        Assert.Same(temp, metrics.Engine);
        return new WeakReference<TextEngine>(temp);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive<T>(WeakReference<T> wr) where T : class => wr.TryGetTarget(out _);

    [Fact]
    public void TerminalView_RealTextRenderer_HandlesPromptCjkStylesCursor_AndNullEngineFallback()
    {
        using var vt = new ManagedVtBackend(columns: 72, rows: 10);
        vt.Feed("token@tokendeMacBook-Air AwA.Code % \r\n");
        vt.Feed("\x1b[1mBoldText\x1b[0m \x1b[3mItalicText\x1b[0m \x1b[7mInverseVideo\x1b[0m \x1b[2mDimText\x1b[0m\r\n");
        vt.Feed("中文宽字符测试 Hello@100% 🚀\r\n");
        vt.Feed("┌────┐\r\n│ ok │\r\n└────┘");
        // Place focused block cursor directly over lowercase 't' on row 0 col 0
        vt.Feed("\x1b[1;1H");

        var view = new TerminalView
        {
            Backend = vt,
            FontFamily = "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            FontSize = 13f,
            LineHeight = 1.25,
            Width = 640f,
            Height = 260f,
            IsFocused = true,
        };

        using var host = new MediaProtocolHost(720f, 340f);
        host.Mount(view);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 50000);
        Assert.True(view.UsedRealTextMetrics);
        Assert.True(view.LastGlyphRunBatchCount > 0, "Expected ASCII GlyphRun fast-path draws when TextEngine is active.");
        Assert.True(view.LastShapedLayoutDrawCount > 0, "Expected shaped TextLayout draws for CJK/emoji cells.");
        Assert.True(view.LastFallbackGlyphDrawCount == 0);
        Assert.True(view.CachedGlyphLayoutCount > 0);

        // Also verify real system font engine resolution & rendering (SF Mono / Menlo on macOS, etc.)
        var systemEngine = new DefaultTextEngine(SystemFonts.CreateCollection());
        var sysMetrics = TerminalTextMetrics.GetOrCreate(
            systemEngine,
            "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            13f,
            1.25);
        if (sysMetrics.RegularFace is not null)
        {
            Assert.True(sysMetrics.SupportsAsciiFastPath);
            Assert.InRange(sysMetrics.CellMetrics.CellWidth, 5f, 16f);
            Assert.InRange(sysMetrics.CellMetrics.CellHeight, 12f, 28f);
            using var sysDc = new DrawingContext();
            var sysStats = default(TerminalView.TerminalRenderStats);
            TerminalView.DrawTerminal(
                sysDc,
                new Rect(0, 0, 640, 260),
                vt.CaptureFrame(),
                sysMetrics.CellMetrics,
                8f,
                new TerminalRowCache(),
                boldIsBright: false,
                minContrast: 1.0,
                customGlyphs: true,
                isFocused: true,
                unfocusedStyle: TerminalUnfocusedCursorStyle.Hollow,
                cursorBarWidth: 2f,
                cursorTextColor: null,
                hoveredLink: null,
                linkForeground: null,
                imeCompositionText: "你好",
                textMetrics: sysMetrics,
                layoutCache: new TerminalGlyphLayoutCache(),
                ref sysStats);
            Assert.True(sysStats.GlyphRunBatches > 0);
            Assert.True(sysStats.ShapedLayoutDraws > 0);
            Assert.Equal(0, sysStats.FallbackGlyphDraws);
        }

        // Verify headless null-TextEngine fallback path safely draws fallback glyphs without throwing
        var frame = vt.CaptureFrame();
        var fallbackMetrics = CellMetrics.FromFont(13f, 1.25);
        using var dc = new DrawingContext();
        var stats = default(TerminalView.TerminalRenderStats);
        TerminalView.DrawTerminal(
            dc,
            new Rect(0, 0, 640, 260),
            frame,
            fallbackMetrics,
            8f,
            new TerminalRowCache(),
            boldIsBright: false,
            minContrast: 1.0,
            customGlyphs: true,
            isFocused: true,
            unfocusedStyle: TerminalUnfocusedCursorStyle.Hollow,
            cursorBarWidth: 2f,
            cursorTextColor: null,
            hoveredLink: null,
            linkForeground: null,
            imeCompositionText: "测试",
            textMetrics: null,
            layoutCache: null,
            ref stats);
        Assert.Equal(0, stats.GlyphRunBatches);
        Assert.Equal(0, stats.ShapedLayoutDraws);
        Assert.True(stats.FallbackGlyphDraws > 0);
    }

    [Fact]
    public void TerminalView_ShowBorderFalse_FillContainer_ViewportSizeCallback_AndFocusRouting()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 10);
        vt.Feed("token@mac AwA.Code % ");

        var reportedSizes = new List<(int Cols, int Rows)>();
        byte[]? lastKeyBytes = null;

        var view = new TerminalView
        {
            Backend = vt,
            ShowBorder = false,
            FillContainer = true,
            Padding = 8f,
            FontSize = 13f,
            LineHeight = 1.25,
            OnViewportSizeChanged = (cols, rows) => reportedSizes.Add((cols, rows)),
            OnData = bytes => lastKeyBytes = bytes,
        };

        using var host = new MediaProtocolHost(640f, 320f);
        host.Mount(new Div
        {
            Style = "width: 640px; height: 320px; display: flex; flex-direction: column;",
            Children = [view],
        });

        var rootEl = host.FindBySlot("arc-terminal");
        var surfaceEl = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(rootEl);
        Assert.NotNull(surfaceEl);

        // ShowBorder = false omits rounded-panel and border-border card chrome
        var rootClass = rootEl!.GetAttribute("class") ?? string.Empty;
        Assert.DoesNotContain("rounded-panel", rootClass, StringComparison.Ordinal);
        Assert.DoesNotContain("border-border", rootClass, StringComparison.Ordinal);

        // OnViewportSizeChanged reports accurate (cols, rows) derived from real CellMetrics & measured ContentBox
        Assert.NotEmpty(reportedSizes);
        var (cols, rows) = reportedSizes[^1];
        var surfRect = surfaceEl!.GetBoundingClientRect();
        var expectedCols = Math.Max(1, (int)MathF.Floor(MathF.Max(0f, surfRect.Width - 16f) / view.Metrics.CellWidth));
        var expectedRows = Math.Max(1, (int)MathF.Floor(MathF.Max(0f, surfRect.Height - 16f) / view.Metrics.CellHeight));
        Assert.Equal(expectedCols, cols);
        Assert.Equal(expectedRows, rows);
        Assert.True(cols >= 20 && rows >= 8);

        // Clicking the terminal surface focuses it and routes keystrokes to OnData
        host.Click(surfaceEl);
        Assert.Same(surfaceEl, host.Root.FocusManager.FocusedElement);

        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyL, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(100), "l"));
        host.Frame();
        Assert.Equal("l"u8.ToArray(), lastKeyBytes);

        // Default ShowBorder = true keeps card border chrome
        var borderedView = new TerminalView { Backend = vt };
        using var borderedHost = new MediaProtocolHost(800f, 500f);
        borderedHost.Mount(borderedView);
        var borderedClass = borderedHost.FindBySlot("arc-terminal")!.GetAttribute("class") ?? string.Empty;
        Assert.Contains("rounded-panel", borderedClass, StringComparison.Ordinal);
        Assert.Contains("border-border", borderedClass, StringComparison.Ordinal);
    }

    [Fact]
    public void TerminalRowRenderer_CachesCompiledGlyphRuns_AndSupportsExternalCustomGlyphs()
    {
        using var vt = new ManagedVtBackend(columns: 64, rows: 6);
        vt.Feed("\x1b[38;2;130;170;255mpublic sealed class\x1b[0m Demo \u23FA\r\n");
        vt.Feed("第二行 中文测试 Hello 123\r\n");
        vt.Feed("third line plain ascii");

        var systemEngine = new DefaultTextEngine(SystemFonts.CreateCollection());
        var textMetrics = TerminalTextMetrics.GetOrCreate(
            systemEngine,
            "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            13f,
            1.25);

        var rowCache = new TerminalRowCache();
        var renderCache = new TerminalRowRenderCache();
        var layoutCache = new TerminalGlyphLayoutCache();
        var frame = vt.CaptureFrame();
        var customDrawn = new List<uint>();

        using (var dc1 = new DrawingContext())
        {
            TerminalRowRenderer.DrawRows(
                dc1,
                new Rect(0, 0, 640, 200),
                frame,
                textMetrics.CellMetrics,
                8f,
                rowCache,
                renderCache,
                textMetrics,
                layoutCache,
                isExternalCustomGlyph: static cp => cp == 0x23FA,
                drawExternalCustomGlyph: (dc, cp, rect, fg) =>
                {
                    customDrawn.Add(cp);
                    dc.FillRect(rect, fg);
                });
        }

        Assert.Single(customDrawn, 0x23FAu);
        long firstMisses = renderCache.Misses;
        Assert.True(firstMisses >= 6);
        Assert.Equal(0, renderCache.Hits);

        // Second paint of identical frame must hit 100% in TerminalRowRenderCache with zero new misses
        using (var dc2 = new DrawingContext())
        {
            TerminalRowRenderer.DrawRows(
                dc2,
                new Rect(0, 0, 640, 200),
                frame,
                textMetrics.CellMetrics,
                8f,
                rowCache,
                renderCache,
                textMetrics,
                layoutCache,
                isExternalCustomGlyph: static cp => cp == 0x23FA,
                drawExternalCustomGlyph: (dc, cp, rect, fg) =>
                {
                    customDrawn.Add(cp);
                    dc.FillRect(rect, fg);
                });
        }

        Assert.Equal(firstMisses, renderCache.Misses);
        Assert.True(renderCache.Hits >= firstMisses);
        Assert.Equal(2, customDrawn.Count);
    }

    [Fact]
    public void TerminalView_WiresNativeImeClient_CommitsCjk_AndAvoidsDoubleTypingWithPlatformTextInput()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 10);
        vt.Feed("prompt> ");
        var received = new List<byte[]>();

        var view = new TerminalView
        {
            Backend = vt,
            FillContainer = true,
            ShowBorder = false,
            OnData = bytes => received.Add(bytes),
        };

        using var host = new MediaProtocolHost(640f, 320f);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;
        host.Mount(new Div
        {
            Style = "width: 640px; height: 320px; display: flex; flex-direction: column;",
            Children = [view],
        });

        var surfaceEl = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(surfaceEl);
        Assert.NotNull(surfaceEl!.CustomTextInputClient);

        // Focus activates the platform TextInputMethod client so OS IME can switch 中/英.
        host.Click(surfaceEl);
        host.Frame();
        Assert.Same(surfaceEl.CustomTextInputClient, ime.Client);
        Assert.Same(surfaceEl, host.Root.Input.ActiveTextInputElement);
        Assert.True(ime.ShowCount >= 1);

        var client = ime.Client!;
        var caretBefore = client.GetCaretRect();
        Assert.True(caretBefore.Width > 0f && caretBefore.Height > 0f);

        // IME preedit updates composition state, advances caret rect, and suppresses raw KeyDown.
        client.SetComposition("nihao", new TextInputRange(5, 5));
        host.Frame();
        Assert.True(view.IsImeComposing);
        Assert.Equal(new TextInputRange(0, 5), client.Composition);
        Assert.Equal("nihao", client.GetText(new TextInputRange(0, 5)));
        Assert.True(client.GetCaretRect().Left > caretBefore.Left);

        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(10), "Enter"));
        Assert.Empty(received);

        // Committing CJK text writes UTF-8 once and exits composition.
        client.Commit("你好");
        host.Frame();
        Assert.False(view.IsImeComposing);
        Assert.Null(client.Composition);
        Assert.Single(received);
        Assert.Equal("你好", Encoding.UTF8.GetString(received[0]));
        received.Clear();

        // Real platform English key: KeyDown (Text=null) followed by Commit("a") must emit "a" only ONCE.
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyA, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(20), "a"));
        client.Commit("a");
        host.Frame();
        Assert.Single(received);
        Assert.Equal("a"u8.ToArray(), received[0]);
        received.Clear();

        // Special & control keys still emit via KeyDown.
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(30), "Enter"));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyC, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(40), "c"));
        Assert.Equal(2, received.Count);
        Assert.Equal("\r"u8.ToArray(), received[0]);
        Assert.Equal([0x03], received[1]);

        // Blur clears active preedit and detaches the platform IME client.
        client.SetComposition("zhong", new TextInputRange(5, 5));
        Assert.True(view.IsImeComposing);
        host.Root.FocusManager.ClearFocus();
        host.Frame();
        Assert.False(view.IsImeComposing);
        Assert.Null(ime.Client);
    }

    private sealed class RecordingTextInputMethod : TextInputMethod
    {
        public int ShowCount { get; private set; }
        public int NotifyCount { get; private set; }
        public int ResetCount { get; private set; }

        protected override void OnClientChanged(ITextInputClient? oldClient, ITextInputClient? newClient) { }
        public override void Show() => ShowCount++;
        public override void NotifyStateChanged() => NotifyCount++;
        public override void ResetComposition() => ResetCount++;
    }
}
