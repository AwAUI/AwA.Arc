using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using AwA.Arc.Gallery.Shell;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Extensions;
using StreamMark.Mermaid;
using Xunit.Abstractions;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class PerformanceOptimizationTests(ITestOutputHelper output)
{
    [Fact]
    public void MarkdownArcStyle_ReturnsIdenticalCachedReferenceForSameTokens()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var s1 = MarkdownArcStyle.FromTokens(tokens, fontSize: 14, leading: 1.6, blockSpacing: 12);
        var s2 = MarkdownArcStyle.FromTokens(tokens, fontSize: 14, leading: 1.6, blockSpacing: 12);
        var s3 = MarkdownArcStyle.FromTokens(tokens, fontSize: 16, leading: 1.6, blockSpacing: 12);

        Assert.Same(s1, s2);
        Assert.NotSame(s1, s3);
    }

    [Fact]
    public void MermaidDiagramRenderer_LruCache_AvoidsDuplicateParsing()
    {
        var renderer = new MermaidDiagramRenderer();
        const string chart = "flowchart LR\n    A[Input] --> B[Cache]\n    B --> C[Output]";
        var ctx = new DiagramRenderContext(
            IsDark: true,
            Foreground: Color.FromRgb(0xE6, 0xED, 0xF3),
            Background: Color.FromRgb(0x16, 0x1B, 0x22),
            Accent: Color.FromRgb(0x58, 0xA6, 0xFF),
            FontFamily: "Inter",
            FontSize: 14);

        using var first = renderer.Render(chart, ctx);
        Assert.NotNull(first);

        var sw = Stopwatch.StartNew();
        for (var i = 0; i < 50; i++)
        {
            using var cached = renderer.Render(chart, ctx);
            Assert.NotNull(cached);
            Assert.Equal(first!.Size, cached!.Size);
        }
        sw.Stop();
        // 50 cache hits should complete well under 50ms (un-cached Mermaider + SVG parse would be >1000ms)
        Assert.True(sw.ElapsedMilliseconds < 250, $"Expected fast Mermaid LRU cache hits, took {sw.ElapsedMilliseconds}ms");
    }

    [Fact]
    public void CodeEditor_LazyLanguageInit_LargeDocTyping_And_ScrollNoChurn()
    {
        // 1. Creating multiple CodeEditors should be fast because only requested language is registered
        var initSw = Stopwatch.StartNew();
        for (var i = 0; i < 10; i++)
        {
            var e = new CodeEditor { LanguageId = "csharp" };
            Assert.NotNull(e);
        }
        initSw.Stop();
        Assert.True(initSw.ElapsedMilliseconds < 1500, $"Expected fast lazy CodeEditor construction for 10 instances, took {initSw.ElapsedMilliseconds}ms");

        // 2. Large 15,000-line document typing (with frame render per burst) + scrolling benchmark
        var sb = new StringBuilder(640 * 1024);
        sb.AppendLine("namespace LargeBench;");
        sb.AppendLine("public sealed class Engine {");
        for (var i = 0; i < 15000; i++)
        {
            sb.Append("    public int Compute").Append(i).Append("(int x) => x * ").Append(i).AppendLine(" + 1;");
        }
        sb.AppendLine("}");
        var bigCode = sb.ToString();

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 540f);
        var mountSw = Stopwatch.StartNew();
        host.Mount(new CodeEditor
        {
            Text = bigCode,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            OnReady = e => editor = e,
        });
        mountSw.Stop();
        Assert.NotNull(editor);
        Assert.True(mountSw.ElapsedMilliseconds < 1500, $"Mount of 15,000-line doc should be fast, took {mountSw.ElapsedMilliseconds}ms");

        // Perform 50 rapid edits with frame renders (tests sparse O(viewport) minimap & incremental line cache)
        editor!.SetPosition(new EditorPosition(10, 5));
        var typeSw = Stopwatch.StartNew();
        for (var i = 0; i < 50; i++)
        {
            editor.ExecuteEdits("bench", [new SingleEditOperation(new EditorRange(10, 5 + i, 10, 5 + i), "a")]);
            if (i % 5 == 0) host.Frame();
        }
        typeSw.Stop();
        Assert.True(typeSw.ElapsedMilliseconds < 1000, $"50 edits + renders on 15,000-line doc should be fast, took {typeSw.ElapsedMilliseconds}ms");

        // Lazy Text getter must still return up-to-date content
        Assert.Contains(new string('a', 50), editor.Text, StringComparison.Ordinal);

        // Scroll across 30 viewport positions & render frames
        var scrollSw = Stopwatch.StartNew();
        for (var step = 0; step < 30; step++)
        {
            editor.ViewModel!.ViewLayout.SetScrollPosition(new NewScrollPosition(null, step * 120), ScrollType.Immediate);
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
        }
        scrollSw.Stop();
        Assert.True(scrollSw.ElapsedMilliseconds < 2500, $"30 scrolled full-frame renders on 15,000-line doc should be fast, took {scrollSw.ElapsedMilliseconds}ms");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task StreamMark_IncrementalCodeBlockStreaming_And_DiffEditorBatching()
    {
        // Stream 120 lines of code incrementally into MarkdownStream and render frames along the way
        using var stream = new MarkdownStream(smooth: false);
        using var host = new ArcTestHost(width: 820f, height: 480f);
        host.Mount(new Markdown { Stream = stream });

        stream.Push("```csharp\n");
        for (var i = 0; i < 120; i++)
        {
            stream.Push($"var item{i} = {i} * 2;\n");
            if (i % 30 == 0)
            {
                await stream.Document.WhenIdle();
                host.AdvanceClock(20);
                using var frame = host.RenderBitmap(Color.Black);
                Assert.True(ArcTestHost.CountNonColorPixels(frame, Color.Black) > 200);
            }
        }
        stream.Push("```\n");
        stream.Complete();
        await stream.Document.WhenIdle();
        host.AdvanceClock(20);
        using (var finalFrame = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(finalFrame, Color.Black) > 500);
        }
        Assert.Empty(host.Diagnostics);

        // DiffEditor with 25 scattered hunks exercises batched ReplaceViewZones & single-path DrawHatchedEmptyZone
        var origSb = new StringBuilder();
        var modSb = new StringBuilder();
        for (var i = 0; i < 250; i++)
        {
            origSb.Append("line ").Append(i).AppendLine(" original;");
            if (i % 10 == 5)
            {
                modSb.Append("line ").Append(i).AppendLine(" MODIFIED;");
                modSb.Append("line ").Append(i).AppendLine(" EXTRA;");
            }
            else
            {
                modSb.Append("line ").Append(i).AppendLine(" original;");
            }
        }

        DiffEditor? diff = null;
        DiffComputedEventArgs? stats = null;
        host.Mount(new DiffEditor
        {
            OriginalText = origSb.ToString(),
            ModifiedText = modSb.ToString(),
            LanguageId = "csharp",
            RenderSideBySide = true,
            OnReady = d => diff = d,
            OnDiffComputed = a => stats = a,
        });
        Assert.NotNull(diff);
        Assert.NotNull(stats);
        Assert.Equal(25, stats!.ChangeCount);
        using (var bmpDiff = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmpDiff, Color.Black) > 2000);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_MouseSelectionDrag_FullGallery_ProfileAndRegression()
    {
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var textEngine = new DefaultTextEngine(SystemFonts.CreateCollection());
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(1380f, 880f), 2f);
        var clock = new ManualUIClock();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new GalleryShell { InitialPage = "code-editor", InitialDark = false });
        for (int i = 0; i < 10 && root.NeedsFrame; i++) root.RunFrame();

        // Find the CodeEditor viewport element (data-slot="arc-code-editor")
        Element? FindEditorViewport(Element el)
        {
            if (el.GetAttribute("data-slot") == "arc-code-editor") return el;
            foreach (var c in el.Children)
            {
                if (FindEditorViewport(c) is { } found) return found;
            }
            return null;
        }

        var viewport = FindEditorViewport(root.RootElement);
        Assert.NotNull(viewport);
        var rect = viewport!.GetBoundingClientRect();
        Assert.True(rect.Width > 200 && rect.Height > 150, $"Editor rect: {rect}");

        // Warm-up software render target (2x Retina = 2760x1760)
        using var backend = new SoftwareRenderBackend();
        var pxSize = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(pxSize, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(Color.White));

        // 1. Mouse down on line 3 inside the editor
        var startPt = new Point(rect.X + 80f, rect.Y + 55f);
        var t = TimeSpan.FromMilliseconds(100);
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, startPt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.RunFrame();
        target.Render(pipeline.Frame, new RenderOptions(Color.White));

        // 2. Simulate 100 mouse-drag frames: moving across lines 3..9
        const int steps = 100;
        double dispatchMs = 0, runFrameMs = 0, styleMs = 0, layoutMs = 0, paintMs = 0, afterFrameMs = 0;
        long totalRecorded = 0, totalReused = 0, framesRan = 0, repaintedFrames = 0;
        int maxHorizontalCanvases = 0;
        string? sampleRecorded = null;

        for (int i = 1; i <= steps; i++)
        {
            t += TimeSpan.FromMilliseconds(8);
            var pt = new Point(rect.X + 80f + (i % 50) * 6f, rect.Y + 55f + (i / 15) * 18f);

            var sw = Stopwatch.StartNew();
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, pt,
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            dispatchMs += sw.Elapsed.TotalMilliseconds;

            if (root.NeedsFrame)
            {
                framesRan++;
                sw.Restart();
                root.RunFrame();
                runFrameMs += sw.Elapsed.TotalMilliseconds;

                var tm = pipeline.LastTimings;
                styleMs += tm.StyleMs;
                layoutMs += tm.LayoutMs;
                paintMs += tm.PaintMs;
                if (tm.Repainted)
                {
                    repaintedFrames++;
                    totalRecorded += tm.RecordedElements;
                    totalReused += tm.ReusedElements;
                    // Same-line horizontal drags (i in 2..14) must repaint at most 2 canvases (sel + cursor)
                    if (i >= 2 && i <= 14)
                    {
                        var canvasCount = pipeline.LastRecordedElements.Count(static e => e.Tag == "canvas");
                        if (canvasCount > maxHorizontalCanvases) maxHorizontalCanvases = canvasCount;
                    }
                }

                if (sampleRecorded is null && pipeline.LastRecordedElements.Count > 0)
                {
                    sampleRecorded = string.Join(", ", pipeline.LastRecordedElements.Select(e =>
                        $"{e.Tag}({e.GetAttribute("data-slot") ?? e.ClassName ?? ""})"));
                }

                sw.Restart();
                root.Input.AfterFrame();
                afterFrameMs += sw.Elapsed.TotalMilliseconds;
            }
        }

        // Dragging past the right edge (over minimap/scrollbar) should still extend selection cleanly
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, new Point(rect.Right + 20f, rect.Y + 120f),
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t + TimeSpan.FromMilliseconds(8)));
        root.RunFrame();

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, new Point(rect.Right + 20f, rect.Y + 120f),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t + TimeSpan.FromMilliseconds(16)));
        root.RunFrame();

        var avgRec = (double)totalRecorded / Math.Max(1, repaintedFrames);
        var avgReused = (double)totalReused / Math.Max(1, repaintedFrames);
        output.WriteLine($"=== FULL GALLERY MOUSE DRAG ({steps} moves, {framesRan} frames, {repaintedFrames} repainted) ===");
        output.WriteLine($"DispatchPointer total={dispatchMs:F2}ms ({dispatchMs / steps:F3}ms/ev)");
        output.WriteLine($"RunFrame total={runFrameMs:F2}ms ({runFrameMs / Math.Max(1, framesRan):F3}ms/frame) [Style={styleMs:F2}ms Layout={layoutMs:F2}ms Paint={paintMs:F2}ms]");
        output.WriteLine($"AfterFrame total={afterFrameMs:F2}ms ({afterFrameMs / Math.Max(1, framesRan):F3}ms/frame)");
        output.WriteLine($"Repainted avg: RecordedUnits={avgRec:F1}, ReusedUnits={avgReused:F1}, MaxHorizontalCanvases={maxHorizontalCanvases}");
        output.WriteLine($"Sample recorded elements: {sampleRecorded}");

        Assert.True(repaintedFrames < steps, $"Expected sub-character drag moves to deduplicate repaints, got {repaintedFrames}/{steps}");
        Assert.True(maxHorizontalCanvases <= 2, $"Expected horizontal drag to repaint <=2 canvases (sel+cursor), got {maxHorizontalCanvases}");
        Assert.True(avgReused >= 30, $"Expected HitCache unit reuse across Gallery subtrees, got avg {avgReused:F1}");

        // Also test standalone 15,000-line CodeEditor mouse drag with real DefaultTextEngine
        var sb = new StringBuilder(640 * 1024);
        sb.AppendLine("namespace LargeBench;");
        sb.AppendLine("public sealed class Engine {");
        for (int i = 0; i < 15000; i++)
            sb.Append("    public int Compute").Append(i).Append("(int x) => (x * ").Append(i).AppendLine(") + 1;");
        sb.AppendLine("}");

        CodeEditor? bigEditor = null;
        var bigPipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        bigPipeline.SetViewport(new Size(1000f, 600f), 2f);
        var bigRoot = new UIRoot { Pipeline = bigPipeline, Clock = new ManualUIClock() };
        ArcTheme.Attach(bigRoot);
        bigRoot.Mount(new CodeEditor
        {
            Text = sb.ToString(),
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            OnReady = e => bigEditor = e,
        });
        for (int i = 0; i < 10 && bigRoot.NeedsFrame; i++) bigRoot.RunFrame();
        Assert.NotNull(bigEditor);

        var bigDown = new Point(120f, 60f);
        bigRoot.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, bigDown,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        bigRoot.RunFrame();

        double bigDispatch = 0, bigFrame = 0, bigPaint = 0, bigLayout = 0;
        long bigRecorded = 0, bigReused = 0, bigFrames = 0;
        for (int i = 1; i <= steps; i++)
        {
            t += TimeSpan.FromMilliseconds(8);
            var pt = new Point(120f + (i % 40) * 8f, 60f + (i / 10) * 20f);
            var sw = Stopwatch.StartNew();
            bigRoot.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, pt,
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            bigDispatch += sw.Elapsed.TotalMilliseconds;
            if (bigRoot.NeedsFrame)
            {
                bigFrames++;
                sw.Restart();
                bigRoot.RunFrame();
                bigFrame += sw.Elapsed.TotalMilliseconds;
                bigLayout += bigPipeline.LastTimings.LayoutMs;
                bigPaint += bigPipeline.LastTimings.PaintMs;
                bigRecorded += bigPipeline.LastTimings.RecordedElements;
                bigReused += bigPipeline.LastTimings.ReusedElements;
            }
        }
        bigRoot.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, new Point(440f, 260f),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t + TimeSpan.FromMilliseconds(8)));
        bigRoot.RunFrame();

        var bigAvgRec = (double)bigRecorded / Math.Max(1, bigFrames);
        var bigAvgReused = (double)bigReused / Math.Max(1, bigFrames);
        output.WriteLine($"=== 15K-LINE CODEEDITOR DRAG ({steps} moves, {bigFrames} frames) ===");
        output.WriteLine($"DispatchPointer={bigDispatch:F2}ms ({bigDispatch / steps:F3}ms/ev), RunFrame={bigFrame:F2}ms ({bigFrame / Math.Max(1, bigFrames):F3}ms/f) [Layout={bigLayout:F2}ms Paint={bigPaint:F2}ms], Recorded={bigAvgRec:F1}, Reused={bigAvgReused:F1}");

        Assert.False(bigEditor!.GetSelection()!.Value.IsEmpty);
        Assert.True(bigAvgRec <= 4.5, $"Expected minimal layer invalidation on 15K-line drag, got avg recorded={bigAvgRec:F1}");
        Assert.True(bigAvgReused >= 5.5, $"Expected cached layers reused on 15K-line drag, got avg reused={bigAvgReused:F1}");
    }

    [Fact]
    public async Task AlgorithmicOptimizations_MermaidDisplayList_MonarchDispatch_ParserLinearTime_And_FontCache()
    {
        // 1. MarkdownArcStyle caches by sequence value equality even when callers allocate fresh font arrays
        var tokens = ArcThemeManager.PeekTokens();
        var sA = MarkdownArcStyle.FromTokens(tokens, fontFamilies: ["Inter", "sans-serif"], monospaceFontFamilies: ["JetBrains Mono", "monospace"]);
        var sB = MarkdownArcStyle.FromTokens(tokens, fontFamilies: ["Inter", "sans-serif"], monospaceFontFamilies: ["JetBrains Mono", "monospace"]);
        Assert.Same(sA, sB);

        // 2. Mermaid SvgDiagramResult caches a recorded DisplayList (200 draws without re-shaping)
        var mermaid = new MermaidDiagramRenderer();
        var ctx = new DiagramRenderContext(false, Color.FromRgb(0x18, 0x18, 0x1B), Color.White, Color.FromRgb(0x63, 0x66, 0xF1), "Inter", 14);
        using var diagram = mermaid.Render("flowchart LR\n  A[Markdown Stream] --> B[StreamMark Parser]\n  B --> C[Self-Drawn Blocks]\n  B --> D[Mermaid SVG + RaTeX]", ctx);
        Assert.NotNull(diagram);
        var dst = new Rect(0, 0, diagram!.Size.Width, diagram.Size.Height);
        // Warm up lazy DisplayList recording once
        using (var warmup = new DrawingContext()) { diagram.Draw(warmup, dst); _ = warmup.Finish(); }
        var drawSw = Stopwatch.StartNew();
        for (var i = 0; i < 200; i++)
        {
            using var dc = new DrawingContext();
            diagram.Draw(dc, dst);
            _ = dc.Finish();
        }
        drawSw.Stop();
        output.WriteLine($"Mermaid cached DisplayList 200x Draw: {drawSw.ElapsedMilliseconds}ms");
        Assert.True(drawSw.ElapsedMilliseconds < 150, $"Expected 200 cached Mermaid draws < 150ms, took {drawSw.ElapsedMilliseconds}ms");

        // 3. Adversarial linear-time parser + Remend stress (previously O(N^2))
        var stressSb = new StringBuilder();
        for (var i = 0; i < 400; i++) stressSb.Append("*a ");
        for (var i = 0; i < 400; i++) stressSb.Append("a* ");
        stressSb.Append("\n\n");
        for (var i = 0; i < 600; i++) stressSb.Append("<a ");
        stressSb.Append(">\n\n");
        stressSb.Append(new string('$', 1500)).Append("\n\n");
        for (var i = 0; i < 400; i++) stressSb.Append(@"\( x ");
        stressSb.Append("\n\n");
        for (var i = 0; i < 300; i++) stressSb.Append('[');
        for (var i = 0; i < 100; i++) stressSb.Append(" [x](https://a.test)");

        var parseSw = Stopwatch.StartNew();
        var doc = new StreamMark.Core.Streaming.StreamingDocument();
        doc.LoadNow(stressSb.ToString());
        parseSw.Stop();
        output.WriteLine($"Adversarial parser stress ({stressSb.Length} chars): {parseSw.ElapsedMilliseconds}ms");
        Assert.True(parseSw.ElapsedMilliseconds < 400, $"Expected linear-time parse < 400ms, took {parseSw.ElapsedMilliseconds}ms");
        Assert.True(doc.Latest.Count >= 4);

        // Also test Remend O(N) on repeated `<a <a ... >`
        var remendInput = string.Concat(Enumerable.Repeat("<a ", 800)) + ">";
        var remendSw = Stopwatch.StartNew();
        var healed = StreamMark.Core.Remend.Remend.Complete(remendInput);
        remendSw.Stop();
        output.WriteLine($"Remend HtmlTagHandler stress ({remendInput.Length} chars): {remendSw.ElapsedMilliseconds}ms");
        Assert.Equal(remendInput, healed);
        Assert.True(remendSw.ElapsedMilliseconds < 100, $"Expected O(N) Remend < 100ms, took {remendSw.ElapsedMilliseconds}ms");

        // 4. Hunt-Szymanski SnapshotEdit.Compute on 250-block document with middle edit
        var doc1Sb = new StringBuilder();
        var doc2Sb = new StringBuilder();
        for (var i = 0; i < 250; i++)
        {
            doc1Sb.Append("Paragraph number ").Append(i).AppendLine(" with distinct content.\n");
            if (i == 125) doc2Sb.AppendLine("Inserted brand new paragraph in the middle.\n");
            doc2Sb.Append("Paragraph number ").Append(i).AppendLine(" with distinct content.\n");
        }
        var sDoc1 = new StreamMark.Core.Streaming.StreamingDocument();
        sDoc1.LoadNow(doc1Sb.ToString());
        var sDoc2 = new StreamMark.Core.Streaming.StreamingDocument();
        sDoc2.LoadNow(doc2Sb.ToString());
        var editSw = Stopwatch.StartNew();
        var edit = StreamMark.Core.Streaming.SnapshotEdit.Compute(sDoc1.Latest, sDoc2.Latest);
        editSw.Stop();
        output.WriteLine($"Hunt-Szymanski SnapshotEdit (250 blocks): {editSw.ElapsedMilliseconds}ms, ops={edit.Ops.Count}");
        Assert.Equal(1, edit.Ops.Count(op => op.Kind == StreamMark.Core.Streaming.DiffKind.Insert));
        Assert.DoesNotContain(edit.Ops, op => op.Kind == StreamMark.Core.Streaming.DiffKind.Remove);
        Assert.True(editSw.ElapsedMilliseconds < 150, $"Expected Hunt-Szymanski edit < 150ms, took {editSw.ElapsedMilliseconds}ms");

        // 5. Monarch 3,000-line C# tokenization throughput with ASCII first-char dispatch
        ArcHighlighting.Enable();
        var csSb = new StringBuilder();
        for (var i = 0; i < 3000; i++)
        {
            csSb.Append("public record Pipeline").Append(i).Append("(string Name, bool ZeroSkia = true); // line ").Append(i).Append('\n');
        }
        var csCode = csSb.ToString();
        var hl = new MarkdownCodeHighlighter();
        using var session = hl.CreateSession("csharp", StreamMark.Core.Highlighting.HighlightThemeKind.Light);
        var hlSw = Stopwatch.StartNew();
        var lines = session.Update(csCode);
        hlSw.Stop();
        output.WriteLine($"Monarch 3,000-line C# tokenization: {hlSw.ElapsedMilliseconds}ms ({lines.Count} lines)");
        Assert.True(lines.Count >= 3000);
        Assert.True(lines[0].Length >= 5);
        Assert.True(hlSw.ElapsedMilliseconds < 1500, $"Expected fast 3,000-line Monarch highlight, took {hlSw.ElapsedMilliseconds}ms");

        await Task.CompletedTask;
    }
}
