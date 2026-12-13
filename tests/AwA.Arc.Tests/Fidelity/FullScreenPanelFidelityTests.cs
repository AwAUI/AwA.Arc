using System;
using System.IO;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class FullScreenPanelFidelityTests
{
    static FullScreenPanelFidelityTests()
    {
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
    }

    [Fact]
    public void InlineAutoHeightPanel_DoesNotCollapseBodyContent()
    {
        using var host = new ArcTestHost(900f, 640f);
        host.Mount(new Div
        {
            Class = "flex w-[900px] flex-col items-center p-8 bg-background",
            Children =
            [
                new FullScreenPanel
                {
                    Title = "Cluster Telemetry Canvas",
                    Class = "w-full max-w-[560px]",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-3 gap-3",
                            Children =
                            [
                                MakeCard("Throughput", "14.2k req/s"),
                                MakeCard("P99 Latency", "24.6 ms"),
                                MakeCard("Active Nodes", "12 / 12"),
                            ],
                        },
                    ],
                },
            ],
        });

        var panel = host.FindBySlot("arc-fullscreen-panel");
        var header = host.FindBySlot("arc-fullscreen-header");
        var body = host.FindBySlot("arc-fullscreen-body");

        Assert.NotNull(panel);
        Assert.NotNull(header);
        Assert.NotNull(body);
        Assert.Equal("false", panel!.GetAttribute("data-fullscreen"));

        // Body must preserve its full natural content height rather than collapsing to 0 + padding.
        Assert.True(body!.BoundingRect.Height >= 72f, $"Expected inline FullScreenPanel body height >= 72px, got {body.BoundingRect.Height:0.0}px.");
        Assert.True(panel.BoundingRect.Height >= header!.BoundingRect.Height + body.BoundingRect.Height - 2f,
            $"Expected FullScreenPanel height ({panel.BoundingRect.Height:0.0}) to encompass header ({header.BoundingRect.Height:0.0}) + body ({body.BoundingRect.Height:0.0}).");
    }

    [Fact]
    public void FullScreenExpansion_IgnoresInlineMaxWidth_AndExitsOnGlobalEscape()
    {
        bool? lastState = null;
        using var host = new ArcTestHost(960f, 640f);
        host.Mount(new Div
        {
            Class = "flex w-[960px] flex-col items-center p-8 bg-background",
            Children =
            [
                new FullScreenPanel
                {
                    Title = "SQL Query Inspector",
                    Mode = FullScreenMode.Overlay,
                    Class = "w-full max-w-[560px]",
                    FullScreenChanged = v => lastState = v,
                    Children =
                    [
                        new UIText("SELECT region, p99_ms FROM edge_requests;"),
                    ],
                },
            ],
        });

        var inlinePanel = host.FindBySlot("arc-fullscreen-panel");
        Assert.NotNull(inlinePanel);
        Assert.True(inlinePanel!.BoundingRect.Width <= 561f, $"Inline panel should honor max-w-[560px], got {inlinePanel.BoundingRect.Width:0.0}px.");

        var toggle = host.FindBySlot("arc-fullscreen-toggle");
        Assert.NotNull(toggle);
        host.Click(toggle!);

        Assert.True(lastState);
        var placeholder = host.FindBySlot("arc-fullscreen-placeholder");
        Assert.NotNull(placeholder);
        Assert.True(placeholder!.BoundingRect.Height >= 96f, "Placeholder should reserve inline footprint.");

        var expandedPanel = host.FindBySlot("arc-fullscreen-panel");
        Assert.NotNull(expandedPanel);
        Assert.Equal("true", expandedPanel!.GetAttribute("data-fullscreen"));
        Assert.True(expandedPanel.BoundingRect.Width >= 950f, $"Expanded panel must cover full viewport width, got {expandedPanel.BoundingRect.Width:0.0}px.");
        Assert.True(expandedPanel.BoundingRect.Height >= 630f, $"Expanded panel must cover full viewport height, got {expandedPanel.BoundingRect.Height:0.0}px.");

        // Press Escape globally without manually clicking inside the fullscreen surface first.
        host.KeyDown(null, "Escape");
        Assert.False(lastState);
        Assert.Null(host.FindBySlot("arc-fullscreen-placeholder"));
        Assert.Equal("false", host.FindBySlot("arc-fullscreen-panel")?.GetAttribute("data-fullscreen"));
    }

    [Fact]
    public void ViewportMode_RendersBackdropScrim_AndRestoresViaToggle()
    {
        using var host = new ArcTestHost(960f, 640f);
        host.Mount(new Div
        {
            Class = "w-[960px] p-8",
            Children =
            [
                new FullScreenPanel
                {
                    Title = "Viewport Stage",
                    Mode = FullScreenMode.Viewport,
                    Class = "max-w-[480px]",
                    Children = [new UIText("Viewport content")],
                },
            ],
        });

        host.Click(host.FindBySlot("arc-fullscreen-toggle")!);
        var backdrop = host.FindBySlot("arc-fullscreen-backdrop");
        var expanded = host.FindBySlot("arc-fullscreen-panel");
        Assert.NotNull(backdrop);
        Assert.NotNull(expanded);
        Assert.Equal("viewport", expanded!.GetAttribute("data-mode"));
        Assert.True(expanded.BoundingRect.Width >= 880f, $"Viewport expanded panel should span viewport minus inset padding, got {expanded.BoundingRect.Width:0.0}px.");

        host.Click(host.FindBySlot("arc-fullscreen-toggle")!);
        Assert.Null(host.FindBySlot("arc-fullscreen-backdrop"));
        Assert.Equal("false", host.FindBySlot("arc-fullscreen-panel")?.GetAttribute("data-fullscreen"));
    }

    [Fact]
    public void GalleryDemo_RendersInlineAndExpandedSnapshots()
    {
        string? outDir = Environment.GetEnvironmentVariable("AWA_FS_SNAPSHOT_DIR");
        var entry = GalleryCatalog.FindBySlug("full-screen-panel");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);

        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(860f, 520f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new Div
        {
            Class = "flex h-full w-full flex-col items-center justify-center bg-surface-muted/40 p-8",
            Children = [spec!.Examples[0].CreatePreview(new ToastStore())],
        });
        RunFrames(root);

        var body = FindBySlot(root.RootElement, "arc-fullscreen-body");
        Assert.NotNull(body);
        Assert.True(body!.BoundingRect.Height >= 110f, $"Hero FullScreenPanel demo body should not clip, got {body.BoundingRect.Height:0.0}px.");

        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "fullscreen-inline.png"));
        }

        // Expand to fullscreen
        var toggle = FindBySlot(root.RootElement, "arc-fullscreen-toggle");
        Assert.NotNull(toggle);
        ClickCenter(root, toggle!);
        RunFrames(root);
        Assert.Equal("true", FindBySlot(root.RootElement, "arc-fullscreen-panel")?.GetAttribute("data-fullscreen"));

        if (!string.IsNullOrEmpty(outDir))
        {
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "fullscreen-expanded.png"));
        }

        // Exit via Escape
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Escape, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(48), "Escape"));
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Escape, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(64), "Escape"));
        RunFrames(root);
        Assert.Equal("false", FindBySlot(root.RootElement, "arc-fullscreen-panel")?.GetAttribute("data-fullscreen"));

        root.Unmount();
    }

    private static void SaveFrame(SoftwareRenderBackend backend, RenderPipeline pipeline, Color clear, string path)
    {
        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(path, PngCodec.Encode(target.Bitmap));
    }

    private static void ClickCenter(UIRoot root, Element element)
    {
        var pt = element.GetBoundingClientRect().Center;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(24)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static Element? FindBySlot(Element root, string slot)
    {
        if (string.Equals(root.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
        {
            return root;
        }
        for (int i = 0; i < root.Children.Count; i++)
        {
            var hit = FindBySlot(root.Children[i], slot);
            if (hit is not null) return hit;
        }
        return null;
    }

    private static Node MakeCard(string title, string value) => new Div
    {
        Class = "flex flex-col justify-between gap-2 rounded-control border border-border bg-surface p-3 shadow-resting",
        Children =
        [
            new UIText(title) { Class = "text-xs font-semibold text-foreground" },
            new UIText(value) { Class = "text-sm font-medium text-secondary" },
        ],
    };
}
