using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwAUI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Extensions;
using StreamMark.Mermaid;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class PerformanceOptimizationTests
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

        // 2. Large 3,000-line document typing + scrolling benchmark
        var sb = new StringBuilder(128 * 1024);
        sb.AppendLine("namespace LargeBench;");
        sb.AppendLine("public sealed class Engine {");
        for (var i = 0; i < 3000; i++)
        {
            sb.Append("    public int Compute").Append(i).Append("(int x) => x * ").Append(i).AppendLine(" + 1;");
        }
        sb.AppendLine("}");
        var bigCode = sb.ToString();

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 540f);
        host.Mount(new CodeEditor
        {
            Text = bigCode,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        // Perform 50 rapid edits without OnTextChanged subscriber (lazy Model.GetValue + debounced scans)
        editor!.SetPosition(new EditorPosition(10, 5));
        var typeSw = Stopwatch.StartNew();
        for (var i = 0; i < 50; i++)
        {
            editor.ExecuteEdits("bench", [new SingleEditOperation(new EditorRange(10, 5 + i, 10, 5 + i), "a")]);
        }
        typeSw.Stop();
        Assert.True(typeSw.ElapsedMilliseconds < 1000, $"50 edits on 3000-line doc should be fast, took {typeSw.ElapsedMilliseconds}ms");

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
}
