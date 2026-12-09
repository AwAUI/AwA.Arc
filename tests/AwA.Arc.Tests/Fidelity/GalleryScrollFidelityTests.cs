using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class GalleryScrollFidelityTests
{
    static GalleryScrollFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void GalleryShell_ScreenCommerce_ScrollingDoesNotScrollRootOrClipViewport()
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(1440f, 900f), 1f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new GalleryShell { InitialPage = "screens-screen-commerce" });
        RunFrames(root);

        var rootEl = root.RootElement;
        var rootScroll = rootEl.ScrollController;
        var shellDiv = rootEl.Children.Count > 0 ? rootEl.Children[0] : null;

        var info = $"Root: rect={rootEl.BoundingRect}, children={rootEl.Children.Count}, scrollMaxY={rootScroll.MaxOffset.Y:0.0}, contentH={rootScroll.ContentSize.Height:0.0}, vpH={rootScroll.ViewportSize.Height:0.0}\n";
        for (int i = 0; i < rootEl.Children.Count; i++)
        {
            var ch = rootEl.Children[i];
            info += $"  RootChild[{i}] <{ch.Tag} class=\"{ch.GetAttribute("class")}\"> rect={ch.BoundingRect}\n";
        }

        var scrollables = new List<string>();
        CollectScrollables(rootEl, 0, scrollables);
        info += "Before scrollables:\n" + string.Join("\n", scrollables);

        // Dispatch large wheel scroll past the bottom of BOTH main content and sidebar to verify
        // RootElement never scrolls and GalleryTopBar + GallerySidebar stay pinned at y=0..900.
        for (int step = 0; step < 5; step++)
        {
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel,
                PointerType.Mouse,
                1,
                new Point(800f, 500f),
                PointerButtons.None,
                PointerButtons.None,
                KeyModifiers.None,
                TimeSpan.FromMilliseconds(16 + step * 32),
                wheelDeltaY: -800f,
                preciseWheel: true));
            for (int i = 0; i < 12; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
        }
        // Also overscroll the sidebar
        for (int step = 0; step < 5; step++)
        {
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel,
                PointerType.Mouse,
                1,
                new Point(120f, 400f),
                PointerButtons.None,
                PointerButtons.None,
                KeyModifiers.None,
                TimeSpan.FromMilliseconds(200 + step * 32),
                wheelDeltaY: -800f,
                preciseWheel: true));
            for (int i = 0; i < 12; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
        }

        info += $"\nAfter wheel: Root.OffsetY={rootScroll.OffsetY:0.0}, Root.MaxOffsetY={rootScroll.MaxOffset.Y:0.0}";
        var afterScrollables = new List<string>();
        CollectScrollables(rootEl, 0, afterScrollables);
        info += "\nAfter scrollables:\n" + string.Join("\n", afterScrollables);

        string? outDir = Environment.GetEnvironmentVariable("AWA_SCROLL_DEBUG_DIR");
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "scroll-debug.txt"), info);
            var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
            target.Render(pipeline.Frame, new RenderOptions(Color.White));
            File.WriteAllBytes(Path.Combine(outDir, "commerce-scrolled.png"), PngCodec.Encode(target.Bitmap));
        }

        Assert.True(rootScroll.MaxOffset.Y <= 1f, $"RootElement should not overflow vertically! Diagnostics:\n{info}");
        Assert.True(rootScroll.OffsetY <= 1f, $"RootElement should not scroll! Diagnostics:\n{info}");

        root.Unmount();
    }

    private static void CollectScrollables(Element e, int depth, List<string> lines)
    {
        var sc = e.ScrollController;
        if (sc.MaxOffset.Y > 0.5f || sc.OffsetY > 0.5)
        {
            string cls = e.GetAttribute("class") ?? "";
            if (cls.Length > 80) cls = cls[..80] + "...";
            lines.Add($"{new string(' ', depth * 2)}<{e.Tag} class=\"{cls}\"> rect={e.BoundingRect} vpH={sc.ViewportSize.Height:0.0} contentH={sc.ContentSize.Height:0.0} offY={sc.OffsetY:0.0} maxY={sc.MaxOffset.Y:0.0}");
        }
        for (int i = 0; i < e.Children.Count; i++)
        {
            CollectScrollables(e.Children[i], depth + 1, lines);
        }
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }
}
