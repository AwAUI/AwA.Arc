using System.Text;
using AwA.Arc.Terminal;
using AwAUI;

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
}
