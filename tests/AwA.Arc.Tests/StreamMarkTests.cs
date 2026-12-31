using System;
using System.IO;
using AwAUI;
using AwAUI.UI;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Rendering;
using StreamMark.AwAUI.Themes;
using StreamMark.Mermaid;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class StreamMarkTests
{
    [Fact]
    public void StreamRevealPlayground_RendersPreviewAndControlDockCleanly()
    {
        var entry = AwA.Arc.Gallery.Catalog.GalleryCatalog.FindBySlug("markdown");
        Assert.NotNull(entry);
        var spec = AwA.Arc.Gallery.Catalog.ComponentDemoRegistry.Get(entry!);
        Assert.NotEmpty(spec.Examples);

        using var host = new ArcTestHost(width: 820f, height: 680f);
        host.Mount(new Div
        {
            Class = "w-full h-full bg-background p-6",
            Children = [spec.Examples[0].CreatePreview(new ToastStore())],
        });

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        Assert.Empty(host.Diagnostics);

        if (Environment.GetEnvironmentVariable("AWA_DUMP_REVEAL_DIR") is { Length: > 0 } dumpDir)
        {
            Directory.CreateDirectory(dumpDir);
            File.WriteAllBytes(Path.Combine(dumpDir, "playground.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
        }
    }

    [Fact]
    public void ArcCoalescedClock_CoalescesMultipleStreamsAndAdaptsCadence()
    {
        using var host = new ArcTestHost(width: 240f, height: 120f);
        host.Mount(new Div());

        var ticksA = 0;
        var ticksB = 0;
        using var subA = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => ticksA++, isStreamLoad: true);
        using var subB = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => ticksB++, isStreamLoad: true);

        Assert.Equal(2, AwA.Arc.Motion.ArcCoalescedClock.GetActiveStreamCount(host.Root));
        Assert.Equal(2, UICoalescedClock.GetActiveStreamCount(host.Root));

        // Both subscribers share a single 33 ms hub timer and fire synchronously in the same tick.
        host.AdvanceClock(16);
        Assert.Equal(0, ticksA);
        Assert.Equal(0, ticksB);

        host.AdvanceClock(20);
        Assert.Equal(1, ticksA);
        Assert.Equal(1, ticksB);

        // With 6 concurrent streams, subsequent ticks adapt to 50 ms.
        using var subC = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => { }, isStreamLoad: true);
        using var subD = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => { }, isStreamLoad: true);
        using var subE = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => { }, isStreamLoad: true);
        using var subF = AwA.Arc.Motion.ArcCoalescedClock.Subscribe(host.Root, () => { }, isStreamLoad: true);
        Assert.Equal(6, AwA.Arc.Motion.ArcCoalescedClock.GetActiveStreamCount(host.Root));
        Assert.Equal(6, UICoalescedClock.GetActiveStreamCount(host.Root));

        // Drain the previously-armed 33 ms tick so the new 50 ms schedule takes effect.
        host.AdvanceClock(35);
        var beforeAdaptive = ticksA;
        host.AdvanceClock(35);
        Assert.Equal(beforeAdaptive, ticksA);
        host.AdvanceClock(20);
        Assert.Equal(beforeAdaptive + 1, ticksA);
        Assert.Equal(beforeAdaptive + 1, ticksB);
    }

    [Fact]
    public void TypeForwarding_ResolvesStreamMarkAndMermaidFromAwAUIPackages()
    {
        Assert.Equal("AwAUI.Markdown", typeof(MarkdownView).Assembly.GetName().Name);
        Assert.Equal("AwAUI.Markdown", typeof(StreamMarkTheme).Assembly.GetName().Name);
        Assert.Equal("AwAUI.Markdown", typeof(MarkdownIcons).Assembly.GetName().Name);
        Assert.Equal("AwAUI.Markdown.Mermaid", typeof(MermaidPlugin).Assembly.GetName().Name);

        var arcStreamMarkAsm = typeof(ArcStreamMarkThemeExtensions).Assembly;
        var forwardedView = arcStreamMarkAsm.GetType("StreamMark.AwAUI.MarkdownView", throwOnError: true);
        var forwardedIcons = arcStreamMarkAsm.GetType("StreamMark.AwAUI.Rendering.MarkdownIcons", throwOnError: true);
        Assert.Same(typeof(MarkdownView), forwardedView);
        Assert.Same(typeof(MarkdownIcons), forwardedIcons);

        var arcMermaidAsm = System.Reflection.Assembly.Load("AwA.Arc.StreamMark.Mermaid");
        var forwardedMermaid = arcMermaidAsm.GetType("StreamMark.Mermaid.MermaidPlugin", throwOnError: true);
        Assert.Same(typeof(MermaidPlugin), forwardedMermaid);
    }
}
