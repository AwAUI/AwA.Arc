using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using Xunit.Abstractions;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class EditorPerformanceAndMemoryTests(ITestOutputHelper output)
{
    private sealed class SimpleHoverProvider : IHoverProvider
    {
        public Task<Hover?> ProvideHover(TextModel model, EditorPosition pos, CancellationToken ct, HoverContext? ctx = null) =>
            Task.FromResult<Hover?>(new Hover([new MarkdownString("```csharp\nint Compute(int n)\n```\nSample hover.")]));
    }

    [Fact]
    public void CodeEditor_30LifecycleCycles_TrimAndDisposeClearAllCachesAndTimers()
    {
        var sample = string.Join("\n", Enumerable.Range(1, 80).Select(i => $"public int Value{i}(int x) => x + {i};"));

        for (var cycle = 0; cycle < 30; cycle++)
        {
            CodeEditor? editor = null;
            using (var host = new ArcTestHost(width: 900f, height: 500f, resetTheme: cycle == 0))
            {
                host.Mount(new CodeEditor
                {
                    Text = sample,
                    LanguageId = "csharp",
                    ShowLineNumbers = true,
                    ShowMinimap = true,
                    UseVsCodeDarkModernPalette = true,
                    OnReady = e => editor = e,
                });

                Assert.NotNull(editor);
                editor!.Surface.HandleFocus();
                editor.ExecuteEdits("cycle-edit", [new SingleEditOperation(new EditorRange(1, 1, 1, 1), $"// c{cycle} ")]);
                host.Frame();

                var activeStats = editor.GetMemoryStatsForTesting();
                Assert.True(activeStats.ShapedLineCacheCount > 0);
                Assert.True(activeStats.MinimapSegmentCacheCount > 0);
                Assert.True(activeStats.LineNumberGlyphCacheCount > 0);
                Assert.True(activeStats.ActiveTimerCount > 0);

                editor.TrimMemoryCaches();
                var trimmedStats = editor.GetMemoryStatsForTesting();
                Assert.Equal(0, trimmedStats.ShapedLineCacheCount);
                Assert.Equal(0, trimmedStats.ViewLineCacheCount);
                Assert.Equal(0, trimmedStats.MinimapSegmentCacheCount);
                Assert.Equal(0, trimmedStats.LineNumberGlyphCacheCount);
                Assert.Equal(0, trimmedStats.ActiveTimerCount);

                // Repaint once more before unmount/disposal to verify Dispose also clears populated caches.
                host.Frame();
                Assert.True(editor.GetMemoryStatsForTesting().ShapedLineCacheCount > 0);
                Assert.Empty(host.Diagnostics);
            }

            // Host disposal unmounts and disposes the editor surface and timers cleanly.
            var disposedStats = editor!.GetMemoryStatsForTesting();
            Assert.Equal(0, disposedStats.ShapedLineCacheCount);
            Assert.Equal(0, disposedStats.ViewLineCacheCount);
            Assert.Equal(0, disposedStats.MinimapSegmentCacheCount);
            Assert.Equal(0, disposedStats.LineNumberGlyphCacheCount);
            Assert.Equal(0, disposedStats.ActiveTimerCount);
        }
    }

    [Fact]
    public void CodeEditorTextMetrics_BoundedPerEngine_AndDoesNotPinDisposedTextEngines()
    {
        var boundedEngine = new TestTextEngine();
        var families = new[] { "Ahem", "monospace" };
        for (var i = 0; i < 100; i++)
        {
            var metrics = CodeEditorTextMetrics.GetOrCreate(families, fontSize: 10.0 + i * 0.25, engine: boundedEngine);
            Assert.NotNull(metrics);
        }

        var count = CodeEditorTextMetrics.GetCachedMetricsCountForEngine(boundedEngine);
        Assert.InRange(count, 1, CodeEditorTextMetrics.MaxMetricsEntriesPerEngine);

        // 1. Standalone temporary TextEngine passed to CodeEditorTextMetrics must NOT be pinned by the static cache.
        var weakStandaloneEngine = CreateMetricsWithTemporaryEngine();
        ForceFullGc(weakStandaloneEngine);
        Assert.False(IsAlive(weakStandaloneEngine), "CodeEditorTextMetrics static cache pinned a temporary TextEngine.");

        // 2. Verify unmounted CodeEditor + host TextEngine are GC-collectible (no static leaks in CodeEditor/Surface).
        var (weakEngine, weakEditor) = RunShortLivedEditorAndEngineCycle();
        ForceFullGc(weakEngine, weakEditor);
        var engineAlive = IsAlive(weakEngine);
        var editorAlive = IsAlive(weakEditor);
        output.WriteLine($"After GC: engineAlive={engineAlive}, editorAlive={editorAlive}");

        Assert.False(engineAlive, "Host TextEngine remained strongly referenced after host disposal.");
        Assert.False(editorAlive, "Unmounted CodeEditor remained strongly referenced after host disposal.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive<T>(WeakReference<T> weakRef) where T : class => weakRef.TryGetTarget(out _);

    private static void ForceFullGc(params object[] weakRefs)
    {
        for (var attempt = 0; attempt < 6; attempt++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            var anyAlive = false;
            for (var i = 0; i < weakRefs.Length; i++)
            {
                if (weakRefs[i] is WeakReference<TextEngine> we && IsAlive(we)) anyAlive = true;
                if (weakRefs[i] is WeakReference<CodeEditor> wc && IsAlive(wc)) anyAlive = true;
            }
            if (!anyAlive) return;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<TextEngine> CreateMetricsWithTemporaryEngine()
    {
        var tempEngine = new TestTextEngine();
        var metrics = CodeEditorTextMetrics.GetOrCreate(["Ahem", "monospace"], fontSize: 13.5, engine: tempEngine);
        Assert.Same(tempEngine, metrics.Engine);
        Assert.Equal(1, CodeEditorTextMetrics.GetCachedMetricsCountForEngine(tempEngine));
        return new WeakReference<TextEngine>(tempEngine);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<TextEngine> Engine, WeakReference<CodeEditor> Editor) RunShortLivedEditorAndEngineCycle()
    {
        WeakReference<TextEngine> weakEngine;
        WeakReference<CodeEditor> weakEditor;
        using (var host = new ArcTestHost(width: 800f, height: 420f))
        {
            CodeEditor? editor = null;
            host.Mount(new CodeEditor
            {
                Text = "namespace LeakCheck;\npublic class Demo { public int Run() => 42; }\n",
                LanguageId = "csharp",
                ShowLineNumbers = true,
                ShowMinimap = true,
                OnReady = e => editor = e,
            });
            Assert.NotNull(editor);
            editor!.Surface.HandleFocus();
            editor.ExecuteEdits("leak", [new SingleEditOperation(new EditorRange(1, 1, 1, 1), "// ")]);
            host.Frame();

            Assert.NotNull(host.Root.TextEngine);
            weakEngine = new WeakReference<TextEngine>(host.Root.TextEngine!);
            weakEditor = new WeakReference<CodeEditor>(editor);
            editor = null;
        }
        return (weakEngine, weakEditor);
    }

    [Fact]
    public void CodeEditor_50000LineStressTest_BoundsCachesAndStaysFast()
    {
        var sb = new StringBuilder(2_800_000);
        sb.AppendLine("namespace Stress50K;");
        sb.AppendLine("public sealed class LargeFileStress");
        sb.AppendLine("{");
        for (var i = 1; i <= 49_996; i++)
        {
            sb.Append("    public int ComputeLine").Append(i).Append("(int v) => v + ").Append(i).AppendLine(";");
        }
        sb.Append('}');
        var content = sb.ToString();

        var totalSw = Stopwatch.StartNew();
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 1024f, height: 600f);
        host.Mount(new CodeEditor
        {
            Text = content,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal(50_000, editor!.Model.GetLineCount());
        Assert.NotNull(editor.ViewModel);

        // Scroll across distant regions of the 50,000-line file and paint each viewport + minimap + gutter.
        int[] scrollTargets = [1, 1_500, 12_500, 25_000, 37_500, 49_950];
        var scrollSw = Stopwatch.StartNew();
        foreach (var line in scrollTargets)
        {
            editor.RevealLine(line, VerticalRevealType.Top, ScrollType.Immediate);
            host.Frame();

            var stats = editor.GetMemoryStatsForTesting();
            Assert.InRange(stats.ShapedLineCacheCount, 1, CodeEditorTextCache.MaxCapacity);
            Assert.InRange(stats.ViewLineCacheCount, 1, CodeEditorSurface.MaxViewLineCacheEntries);
            Assert.InRange(stats.MinimapSegmentCacheCount, 1, CodeEditorSurface.MaxMinimapSegmentCacheEntries);
            Assert.InRange(stats.LineNumberGlyphCacheCount, 1, CodeEditorSurface.MaxLineNumberGlyphCacheEntries);
        }
        scrollSw.Stop();

        // Execute edits in middle and end of the 50,000-line file and repaint.
        var editSw = Stopwatch.StartNew();
        editor.RevealLine(25_000, VerticalRevealType.Center, ScrollType.Immediate);
        editor.ExecuteEdits("stress-mid", [new SingleEditOperation(new EditorRange(25_000, 1, 25_000, 1), "// mid ")]);
        host.Frame();

        editor.RevealLine(49_950, VerticalRevealType.Center, ScrollType.Immediate);
        editor.ExecuteEdits("stress-end", [new SingleEditOperation(new EditorRange(49_950, 1, 49_950, 1), "// end ")]);
        host.Frame();
        editSw.Stop();
        totalSw.Stop();

        output.WriteLine($"50k stress: total={totalSw.ElapsedMilliseconds}ms, scroll+paint={scrollSw.ElapsedMilliseconds}ms, edits={editSw.ElapsedMilliseconds}ms");

        Assert.StartsWith("// mid ", editor.Model.GetLineContent(25_000), StringComparison.Ordinal);
        Assert.StartsWith("// end ", editor.Model.GetLineContent(49_950), StringComparison.Ordinal);

        var finalStats = editor.GetMemoryStatsForTesting();
        Assert.True(finalStats.ShapedLineCacheCount <= CodeEditorTextCache.MaxCapacity);
        Assert.True(finalStats.ViewLineCacheCount <= CodeEditorSurface.MaxViewLineCacheEntries);
        Assert.True(finalStats.MinimapSegmentCacheCount <= CodeEditorSurface.MaxMinimapSegmentCacheEntries);
        Assert.True(finalStats.LineNumberGlyphCacheCount <= CodeEditorSurface.MaxLineNumberGlyphCacheEntries);
        Assert.True(scrollSw.ElapsedMilliseconds < 2500, $"50k scroll + paint exceeded budget: {scrollSw.ElapsedMilliseconds}ms");
        Assert.True(editSw.ElapsedMilliseconds < 1500, $"50k edits + paint exceeded budget: {editSw.ElapsedMilliseconds}ms");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_TrimMemoryCaches_ClearsCachesHidesTransientOverlaysAndRepaintsIdentically()
    {
        var lines = string.Join("\n", Enumerable.Range(1, 120).Select(i => $"    public int Compute_{i:D3}(int x) => x * {i};"));
        var source = $"namespace TrimFidelity;\npublic sealed class Service\n{{\n{lines}\n}}";

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 540f);
        host.Mount(new CodeEditor
        {
            Text = source,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.RevealLine(25, VerticalRevealType.Top, ScrollType.Immediate);
        var expectedSelection = new EditorSelection(30, 16, 30, 27);
        editor.SetSelection(expectedSelection);
        host.AdvanceClock(50);
        host.Frame();

        var expectedText = editor.GetText();
        var expectedScrollTop = editor.ViewModel!.ViewLayout.GetCurrentScrollTop();
        using var beforeBmp = host.RenderBitmap();

        var populatedStats = editor.GetMemoryStatsForTesting();
        Assert.True(populatedStats.ShapedLineCacheCount > 0);
        Assert.True(populatedStats.ViewLineCacheCount > 0);
        Assert.True(populatedStats.MinimapSegmentCacheCount > 0);
        Assert.True(populatedStats.LineNumberGlyphCacheCount > 0);

        // Open a transient hover overlay and activate cursor blinking before trimming.
        using var hoverReg = editor.LanguageFeatures.HoverProvider.Register("csharp", new SimpleHoverProvider());
        var hover = editor.GetContribution<ContentHoverController>(ContentHoverController.Id);
        Assert.NotNull(hover);
        await hover!.ShowAtAsync(new EditorPosition(30, 18), fromMouse: false);
        Assert.True(hover.IsOpen);

        editor.Surface.HandleFocus();
        Assert.True(editor.GetMemoryStatsForTesting().ActiveTimerCount > 0);

        // Trim memory caches as if tab went into background.
        editor.TrimMemoryCaches();

        var trimmedStats = editor.GetMemoryStatsForTesting();
        Assert.Equal(0, trimmedStats.ShapedLineCacheCount);
        Assert.Equal(0, trimmedStats.ViewLineCacheCount);
        Assert.Equal(0, trimmedStats.MinimapSegmentCacheCount);
        Assert.Equal(0, trimmedStats.LineNumberGlyphCacheCount);
        Assert.Equal(0, trimmedStats.ActiveTimerCount);
        Assert.False(hover.IsOpen);

        // Underlying document, selection, and scroll state must remain 100% intact.
        Assert.Equal(expectedText, editor.GetText());
        Assert.Equal(expectedSelection, editor.GetSelection());
        Assert.Equal(expectedScrollTop, editor.ViewModel.ViewLayout.GetCurrentScrollTop(), precision: 2);

        // Switch back to unfocused baseline and trigger a fresh paint; rendered output must match pixel-for-pixel.
        editor.Surface.HandleBlur();
        using var afterBmp = host.RenderBitmap();

        var repopulatedStats = editor.GetMemoryStatsForTesting();
        Assert.True(repopulatedStats.ShapedLineCacheCount > 0);
        Assert.True(repopulatedStats.MinimapSegmentCacheCount > 0);
        Assert.True(repopulatedStats.LineNumberGlyphCacheCount > 0);
        Assert.Equal(expectedText, editor.GetText());
        Assert.Equal(expectedSelection, editor.GetSelection());
        Assert.Equal(expectedScrollTop, editor.ViewModel.ViewLayout.GetCurrentScrollTop(), precision: 2);
        Assert.Equal(0, ArcTestHost.CountDifferentPixels(beforeBmp, afterBmp, tolerance: 0));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_IdleTimerHygiene_ZeroTimersWhenUnfocusedSolidOrCaretSettled()
    {
        var lines = string.Join("\n", Enumerable.Range(1, 60).Select(i => $"var value_{i:D2} = {i};"));
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = lines,
            LanguageId = "csharp",
            CursorBlinking = "blink",
            CursorSmoothCaretAnimation = "off",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);

        // 1. Unfocused editor has zero running timers.
        Assert.Equal(0, editor!.GetMemoryStatsForTesting().ActiveTimerCount);

        // 2. Focused with CursorBlinking = "solid" has zero running blink timers.
        editor.CursorBlinking = "solid";
        editor.Surface.HandleFocus();
        host.AdvanceClock(200);
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        // 3. Switching to "blink" starts blink timer; switching back to "solid" stops it immediately.
        editor.CursorBlinking = "blink";
        Assert.Equal(1, editor.GetMemoryStatsForTesting().ActiveTimerCount);
        editor.CursorBlinking = "solid";
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        // 4. Switching to "smooth" starts blink timer; blurring stops all timers immediately.
        editor.CursorBlinking = "smooth";
        Assert.Equal(1, editor.GetMemoryStatsForTesting().ActiveTimerCount);
        editor.Surface.HandleBlur();
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        // 5. Smooth caret animation runs while moving and drops to 0 timers immediately after settling.
        editor.CursorBlinking = "solid";
        editor.CursorSmoothCaretAnimation = "on";
        editor.Surface.HandleFocus();
        editor.SetPosition(new EditorPosition(2, 5));
        host.AdvanceClock(150);
        Assert.False(editor.Surface.IsCaretAnimating);
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        editor.SetPosition(new EditorPosition(5, 12));
        Assert.True(editor.Surface.IsCaretAnimating);
        Assert.Equal(1, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        // Step clock past the 90ms smooth caret animation duration.
        for (var step = 0; step < 8; step++)
        {
            host.AdvanceClock(20);
        }
        Assert.False(editor.Surface.IsCaretAnimating);
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);

        // 6. Scroll stabilize timer fires once and returns to 0 active timers.
        editor.RevealLine(30, VerticalRevealType.Top, ScrollType.Immediate);
        host.AdvanceClock(50);
        Assert.Equal(0, editor.GetMemoryStatsForTesting().ActiveTimerCount);
        Assert.Empty(host.Diagnostics);
    }
}
