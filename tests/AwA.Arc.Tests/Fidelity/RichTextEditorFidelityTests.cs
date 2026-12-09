using System;
using System.IO;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.RichTextEditor;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class RichTextEditorFidelityTests
{
    private const string SampleMarkdown =
        "# AwA.Arc v1.0 Release Notes\n\n" +
        "Build native cross-platform rich documents with **bold**, *italic*, ~~strikethrough~~, `inline code`, and [AwAUI docs](https://awaui.com).\n\n" +
        "> All editing mutations are immutable, undoable, and serialize cleanly to Markdown or sanitized HTML.\n\n" +
        "## Release Checklist\n\n" +
        "- [x] Direct-drawing WYSIWYG canvas with multi-block selection & caret\n" +
        "- [x] Live Monarch syntax highlighting inside editable code blocks\n" +
        "- [ ] Publish desktop & web live playground\n\n" +
        "```csharp\npublic static decimal ComputeArr(int seats, decimal unitPrice)\n{\n    return seats * unitPrice * 12m;\n}\n```\n\n" +
        "| Package | Capability | Runtime |\n" +
        "| --- | --- | --- |\n" +
        "| AwA.Arc.RichTextEditor | WYSIWYG Canvas | NativeAOT |\n" +
        "| AwA.Arc.DataGrid | Virtualized Grid | NativeAOT |\n";

    static RichTextEditorFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void RichTextEditor_RendersLightSelectionSlashAndDarkSnapshots()
    {
        string? outDir = Environment.GetEnvironmentVariable("AWA_RTE_SNAPSHOT_DIR");

        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        fonts.SetGenericFamily("monospace", "JetBrains Mono");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcRichTextEditorControls.Register();
        ArcTheme.Register();
        ArcHighlighting.Enable();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(920f, 820f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = SampleMarkdown,
            ShowToolbar = true,
            ShowFloatingToolbar = true,
            ShowBlockHandles = true,
            ShowStatusBar = true,
            Class = "w-full",
        };

        root.Mount(new Div
        {
            Class = "flex w-[920px] flex-col bg-background p-6",
            Children = [editor],
        });
        RunFrames(root);

        var surface = FindBySlot(root.RootElement, "arc-rte-surface");
        Assert.NotNull(surface);
        Assert.True(surface!.BoundingRect.Height >= 450f, $"Expected full document canvas height >= 450px, got {surface.BoundingRect.Height:0.0}px.");

        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "rte-light-default.png"));
        }

        // Focus & select "rich documents with bold" -> floating bubble toolbar appears cleanly over selection
        surface.Focus();
        editor.Engine.SetSelection(RichTextSelection.Range(1, 28, 52));
        RunFrames(root);
        var floatingBar = FindBySlot(root.RootElement, "arc-rte-floating-bar");
        Assert.NotNull(floatingBar);

        if (!string.IsNullOrEmpty(outDir))
        {
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "rte-light-selection.png"));
        }

        // Switch to Dark theme & let CSS transitions settle
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        RunFrames(root);
        clock.Advance(TimeSpan.FromMilliseconds(260));
        RunFrames(root);

        if (!string.IsNullOrEmpty(outDir))
        {
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "rte-dark-selection.png"));
        }

        // Switch back to Light, let transitions settle, insert new paragraph and trigger Slash Command popover
        ArcThemeManager.Apply(ArcThemeState.Default);
        RunFrames(root);
        clock.Advance(TimeSpan.FromMilliseconds(260));
        RunFrames(root);
        editor.Engine.SetCaret(0, editor.Engine.Blocks[0].Length);
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(600), "Enter"));
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(616), "Enter"));
        root.Input.DispatchTextInput("/");
        RunFrames(root);
        clock.Advance(TimeSpan.FromMilliseconds(260));
        RunFrames(root);
        Assert.NotNull(FindBySlot(root.RootElement, "arc-rte-slash-menu"));

        if (!string.IsNullOrEmpty(outDir))
        {
            SaveFrame(backend, pipeline, ArcThemeManager.Tokens.Background, Path.Combine(outDir, "rte-light-slash-menu.png"));
        }

        root.Unmount();
    }

    private static void SaveFrame(SoftwareRenderBackend backend, RenderPipeline pipeline, Color clear, string path)
    {
        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(path, PngCodec.Encode(target.Bitmap));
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
        if (string.Equals(root.GetAttribute("data-slot"), slot, StringComparison.Ordinal)) return root;
        for (int i = 0; i < root.Children.Count; i++)
        {
            var hit = FindBySlot(root.Children[i], slot);
            if (hit is not null) return hit;
        }
        return null;
    }
}
