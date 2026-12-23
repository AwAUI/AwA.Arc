using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;
using StreamMark.Core.Highlighting;
using StreamMark.Mermaid;
using StreamMark.RaTeX;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class MarkdownPluginsAndChatTests
{
    [Fact]
    public async Task MermaidDiagramRenderer_RendersFlowchartNativelyWithoutSkia()
    {
        var renderer = new MermaidDiagramRenderer();
        Assert.True(renderer.CanRender("mermaid"));
        Assert.False(renderer.CanRender("csharp"));

        const string chart = """
            flowchart LR
                A[Start] --> B{Ready?}
                B -->|Yes| C[Render SVG]
                B -->|No| D[Retry]
            """;

        var ctx = new DiagramRenderContext(
            IsDark: true,
            Foreground: Color.FromRgb(0xE6, 0xED, 0xF3),
            Background: Color.FromRgb(0x16, 0x1B, 0x22),
            Accent: Color.FromRgb(0x58, 0xA6, 0xFF),
            FontFamily: "Inter",
            FontSize: 14);

        using var result = await renderer.RenderAsync("mermaid", chart, ctx, default);
        Assert.NotNull(result);
        Assert.IsType<SvgDiagramResult>(result);
        Assert.True(result!.Size.Width > 50);
        Assert.True(result.Size.Height > 30);

        // Render via Markdown + MermaidPlugin in headless ArcTestHost
        var services = new MarkdownServices
        {
            Plugins = [new MermaidPlugin(renderer)],
        };
        using var host = new ArcTestHost(width: 800f, height: 500f);
        host.Mount(new Markdown
        {
            Text = $"```mermaid\n{chart}\n```",
            Services = services,
        });

        // Allow background Mermaid render task to settle
        await Task.Delay(250);
        host.AdvanceClock(50);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task MermaidDiagramRenderer_ParsesAndDrawsTextLabelsInsideNodes()
    {
        var renderer = new MermaidDiagramRenderer();
        const string chart = """
            flowchart LR
                A[Markdown Stream] --> B[StreamMark Parser]
            """;

        var ctx = new DiagramRenderContext(
            IsDark: false,
            Foreground: Color.FromRgb(0x18, 0x18, 0x1B),
            Background: Color.White,
            Accent: Color.FromRgb(0x63, 0x66, 0xF1),
            FontFamily: "Inter",
            FontSize: 14);

        using var result = await renderer.RenderAsync("mermaid", chart, ctx, default);
        var svgResult = Assert.IsType<SvgDiagramResult>(result);
        Assert.Contains("Markdown Stream", svgResult.Svg, StringComparison.Ordinal);

        int width = Math.Max(1, (int)Math.Ceiling(svgResult.Size.Width));
        int height = Math.Max(1, (int)Math.Ceiling(svgResult.Size.Height));
        using var backend = new AwAUI.Render.SoftwareRenderBackend();

        static int CountDarkPixels(AwAUI.Graphics.Bitmap bitmap)
        {
            int count = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                var row = bitmap.GetRow(y);
                for (int x = 0; x < row.Length; x += 4)
                {
                    // Dark text pixels inside light purple node fills have low luminance
                    byte r = bitmap.Format == AwAUI.Graphics.PixelFormat.Bgra8888 ? row[x + 2] : row[x];
                    byte g = row[x + 1];
                    byte b = bitmap.Format == AwAUI.Graphics.PixelFormat.Bgra8888 ? row[x] : row[x + 2];
                    if (r < 90 && g < 90 && b < 90)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        int darkWithText;
        using (var target = (AwAUI.Render.BitmapRenderTarget)backend.CreateOffscreenTarget(new PixelSize(width, height), 1.0))
        {
            using var dc = new AwAUI.Graphics.DrawingContext();
            svgResult.Draw(dc, new Rect(0, 0, width, height));
            target.Render(dc.Finish(), new AwAUI.Graphics.RenderOptions(Color.White));
            darkWithText = CountDarkPixels(target.Bitmap);
        }

        // Compare against parsing the same SVG without a TextRenderer (which drops <text> nodes)
        var docWithoutText = AwAUI.Svg.SvgDocument.Parse(svgResult.Svg);
        int darkWithoutText;
        using (var target = (AwAUI.Render.BitmapRenderTarget)backend.CreateOffscreenTarget(new PixelSize(width, height), 1.0))
        {
            target.Render(docWithoutText.ToDisplayList(new Rect(0, 0, width, height)), new AwAUI.Graphics.RenderOptions(Color.White));
            darkWithoutText = CountDarkPixels(target.Bitmap);
        }

        Assert.True(
            darkWithText > darkWithoutText + 100,
            $"Expected Mermaid node <text> labels to paint visibly (dark pixels with text: {darkWithText}, without text: {darkWithoutText}).");
    }

    [Fact]
    public void Markdown_WithCustomServices_AppliesMonarchHighlightingByDefault_AndRespectsOptOut()
    {
        ArcHighlighting.Enable();
        var customServices = new MarkdownServices
        {
            Plugins = [new MermaidPlugin(), new RaTeXPlugin()],
        };
        Assert.Null(customServices.Registry.Highlighter);

        Markdown? mdDefault = null;
        Markdown? mdOptOut = null;
        using var host = new ArcTestHost(width: 720f, height: 320f);
        host.Mount(new Div
        {
            Style = "display:flex;flex-direction:column;gap:8px;width:700px;",
            Children =
            [
                new Markdown
                {
                    Text = "```csharp\npublic record Pipeline(string Name, bool ZeroSkia = true);\n```",
                    Services = customServices,
                    OnReady = m => mdDefault = m,
                },
                new Markdown
                {
                    Text = "```csharp\npublic record Pipeline(string Name, bool ZeroSkia = true);\n```",
                    Services = customServices,
                    UseMonarchHighlighting = false,
                    OnReady = m => mdOptOut = m,
                },
            ],
        });

        Assert.NotNull(mdDefault?.View);
        var defaultServices = mdDefault!.View!.Services;
        Assert.NotNull(defaultServices);
        Assert.NotNull(defaultServices!.Registry.Highlighter);
        Assert.True(defaultServices.Registry.Highlighter!.SupportsLanguage("csharp"));
        // Custom plugins must be preserved alongside the augmented Monarch highlighter
        Assert.NotEmpty(defaultServices.Registry.Diagrams);
        Assert.NotNull(defaultServices.Registry.Math);

        Assert.NotNull(mdOptOut?.View);
        Assert.NotNull(mdOptOut!.View!.Services);
        Assert.Null(mdOptOut.View.Services!.Registry.Highlighter);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RaTeXMathRenderer_LayoutsAndDrawsDisplayAndInlineFormulasNatively()
    {
        var renderer = new RaTeXMathRenderer();
        var display = renderer.Layout(@"\int_{-\infty}^{\infty} e^{-x^2}\,dx = \sqrt{\pi}", display: true, out var displayErr);

        // AwA.Arc.StreamMark.RaTeX.Native currently ships a bundled native binary for osx-arm64 only.
        // On platforms where ratex_ffi is present (macOS arm64), assert full native layout; on Linux/Windows
        // without the native binary, assert graceful error reporting and non-crashing Markdown fallback.
        bool hasNativeLibrary = OperatingSystem.IsMacOS() &&
                                System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64;

        if (hasNativeLibrary || displayErr is null)
        {
            Assert.Null(displayErr);
            Assert.NotNull(display);
            Assert.True(display!.Width > 1);
            Assert.True(display.Ascent > 0);

            var inline = renderer.Layout(@"E = mc^2", display: false, out var inlineErr);
            Assert.Null(inlineErr);
            Assert.NotNull(inline);
            Assert.Equal(2, renderer.CacheCount);
        }
        else
        {
            Assert.Null(display);
            Assert.False(string.IsNullOrWhiteSpace(displayErr));
            var inline = renderer.Layout(@"E = mc^2", display: false, out var inlineErr);
            Assert.Null(inline);
            Assert.False(string.IsNullOrWhiteSpace(inlineErr));
        }

        // Render full Markdown document containing both inline and display math through RaTeXPlugin
        var services = new MarkdownServices
        {
            Plugins = [new RaTeXPlugin(renderer)],
        };
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new Markdown
        {
            Text = """
                Einstein wrote $E = mc^2$ in 1905.

                $$
                \sum_{n=1}^{\infty} \frac{1}{n^2} = \frac{\pi^2}{6}
                $$
                """,
            Services = services,
        });

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 150);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MarkdownCodeHighlighter_HighlightsIncrementallyAcrossLines()
    {
        ArcHighlighting.Enable();
        var highlighter = MarkdownCodeHighlighter.Shared;
        Assert.True(highlighter.SupportsLanguage("csharp"));
        Assert.True(highlighter.SupportsLanguage("ts"));
        Assert.False(highlighter.SupportsLanguage("plaintext"));

        using var session = highlighter.CreateSession("csharp", HighlightThemeKind.Dark);
        var lines1 = session.Update("public class Foo\n{\n    public int Bar => 42;\n}");
        Assert.Equal(4, lines1.Count);
        Assert.Contains(lines1[0], t => t.Foreground != 0);

        var lines2 = session.Update("public class Foo\n{\n    public int Bar => 42;\n}\n// trailing comment");
        Assert.Equal(5, lines2.Count);
        Assert.Equal(lines1[0], lines2[0]);
        Assert.Contains(lines2[4], t => t.Foreground != 0 && t.Style.HasFlag(HighlightFontStyle.Italic));

        // Mid-document edit must preserve earlier snapshots immutably and reuse unchanged suffix tokens
        var lines3 = session.Update("public class Bar\n{\n    public int Bar => 42;\n}\n// trailing comment");
        Assert.Equal(5, lines3.Count);
        Assert.Equal(lines2[4], lines3[4]);
        Assert.Equal(4, lines1.Count);
        Assert.Equal(5, lines2.Count);

        // Appending past initial committed buffer capacity (16 lines) preserves prior snapshots
        var sb = new System.Text.StringBuilder("var x0 = 0;");
        var snapshots = new System.Collections.Generic.List<(int Count, System.Collections.Immutable.ImmutableArray<HighlightToken> Last)>();
        for (var i = 1; i <= 24; i++)
        {
            sb.Append('\n').Append("var x").Append(i).Append(" = ").Append(i).Append(';');
            var snap = session.Update(sb.ToString());
            snapshots.Add((snap.Count, snap[^1]));
            Assert.Equal(i + 1, snap.Count);
        }
        for (var i = 0; i < snapshots.Count; i++)
        {
            Assert.Equal(i + 2, snapshots[i].Count);
            Assert.NotEmpty(snapshots[i].Last);
        }
    }

    [Fact]
    public async Task MarkdownControl_SupportsMonarchHighlightingStreamingSearchSelectionAndOutline()
    {
        ArcHighlighting.Enable();
        Markdown? md = null;
        var readyCount = 0;

        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new Div
        {
            Style = "width:760px;height:560px;overflow-y:auto;",
            Children =
            [
                new Markdown
                {
                    Text = """
                        # Arc Markdown

                        Supports **Monarch** syntax highlighting:

                        ```csharp
                        var answer = 42;
                        ```

                        ## Second Section

                        Search target: **Antigravity**.
                        """,
                    OnReady = m => md = m,
                    OnDocumentReady = () => readyCount++,
                },
            ],
        });

        Assert.NotNull(md);
        Assert.True(md!.IsDocumentReady);
        Assert.True(readyCount >= 1);
        Assert.Equal(2, md.GetOutline().Count);
        Assert.Equal(1, md.Find("Antigravity"));
        Assert.Equal(1, md.MatchCount);
        Assert.Equal(0, md.CurrentMatchIndex);

        md.SelectAll();
        Assert.True(md.HasSelection);
        Assert.Contains("Antigravity", md.GetSelectedText());

        // Stream append + complete
        md.IsPaced = false;
        md.Append("# Streamed Heading\n\n");
        md.Append("Hello from **live stream**!");
        md.Complete();
        if (md.Stream is not null)
        {
            await md.Stream.Document.WhenIdle();
        }
        host.AdvanceClock(50);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ChatThreadAndComposer_RenderMessagesStreamRepliesAndSendDrafts()
    {
        ArcHighlighting.Enable();
        var participants = new[]
        {
            new ChatParticipant("me", "Alex Chen"),
            new ChatParticipant("bot", "Arc Assistant"),
        };
        var messages = new ObservableCollection<ChatMessage>
        {
            new("m1", "me", "Show me a C# snippet.", DateTimeOffset.Now.AddMinutes(-2)) { Status = ChatMessageStatus.Read },
            new("m2", "bot", "Sure! Here is a quick example:\n```csharp\nConsole.WriteLine(\"Hi\");\n```", DateTimeOffset.Now.AddMinutes(-1)),
        };

        ChatThread? thread = null;
        ChatDraft? sentDraft = null;

        using var host = new ArcTestHost(width: 800f, height: 640f);
        host.Mount(new Div
        {
            Style = "width:800px;height:640px;",
            Children =
            [
                new ChatThread
                {
                    Messages = messages,
                    Participants = participants,
                    CurrentUserId = "me",
                    ReadBy = new System.Collections.Generic.Dictionary<string, string> { ["bot"] = "m1" },
                    OnReady = t => thread = t,
                    OnSendRequested = e => sentDraft = e.Draft,
                },
            ],
        });

        Assert.NotNull(thread);
        Assert.NotNull(thread!.Composer);

        // Stream incremental reply into a new bot message
        var reply = new ChatMessage("m3", "bot", "", DateTimeOffset.Now);
        messages.Add(reply);
        Assert.True(thread.AppendToMessage("m3", "Streaming **reply** chunk 1 "));
        Assert.True(thread.AppendToMessage("m3", "and chunk 2."));
        Assert.True(thread.CompleteMessage("m3"));
        Assert.Equal("Streaming **reply** chunk 1 and chunk 2.", reply.Text);

        // Composer send
        thread.Composer!.SetText("  Thanks!  ");
        Assert.True(thread.Composer.IsReady);
        Assert.True(thread.Composer.Send());
        Assert.NotNull(sentDraft);
        Assert.Equal("Thanks!", sentDraft!.Text);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 250);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task Gallery_MarkdownPage_RendersAllBlocksWithoutErrors()
    {
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
        var fonts = new AwAUI.Text.FontCollection { SystemFonts = AwAUI.Text.SystemFonts.Default };
        var textEngine = new AwAUI.Text.DefaultTextEngine(fonts);
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(1380, 1280), 1f);
        var clock = new ManualUIClock();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var diags = new System.Collections.Generic.List<UIDiagnostic>();
        root.Diagnostic += diags.Add;
        var errors = new System.Collections.Generic.List<UIError>();
        root.UnhandledError += errors.Add;

        root.Mount(new AwA.Arc.Gallery.Shell.GalleryShell { InitialPage = "markdown" });
        for (int i = 0; i < 6; i++) root.RunFrame();
        for (int step = 0; step < 10; step++)
        {
            await Task.Delay(60);
            clock.Advance(TimeSpan.FromMilliseconds(60));
            root.RunFrame();
        }
        for (int i = 0; i < 6; i++) root.RunFrame();

        Assert.Empty(errors);
        Assert.DoesNotContain(diags, d => d.Severity == DiagnosticSeverity.Error);

        var cards = new System.Collections.Generic.List<Element>();
        void CollectCards(Element e)
        {
            if (e.ClassName.Contains("rounded-panel", StringComparison.Ordinal)) cards.Add(e);
            foreach (var c in e.Children) CollectCards(c);
        }
        CollectCards(root.RootElement);

        var markdownCard = cards.FirstOrDefault(c => c.Children.Count == 1 && c.Children[0].Children.Count >= 7);
        Assert.NotNull(markdownCard);
        Assert.True(markdownCard!.BoundingRect.Height > 400, $"Expected Markdown preview card height > 400px, got {markdownCard.BoundingRect.Height:F1}px.");

        using var backend = new AwAUI.Render.SoftwareRenderBackend();
        using var target = (AwAUI.Render.BitmapRenderTarget)backend.CreateOffscreenTarget(new PixelSize(1380, 1280), 1.0);
        target.Render(pipeline.Frame, new AwAUI.Graphics.RenderOptions(Color.White));
        Assert.True(ArcTestHost.CountNonColorPixels(target.Bitmap, Color.White) > 5000);
    }

    [Fact]
    public async Task DiagramAndTable_FullscreenExpand_RenderNonEmptyBodyInOverlay()
    {
        var services = new MarkdownServices
        {
            Plugins = [new MermaidPlugin()],
        };
        using var host = new ArcTestHost(width: 1000f, height: 700f);
        host.Mount(new Markdown
        {
            Text = """
                ```mermaid
                flowchart LR
                    A[Markdown Stream] --> B[StreamMark Parser]
                ```

                | Feature | Status |
                | --- | --- |
                | Fullscreen | Ready |
                """,
            Services = services,
        });

        for (int step = 0; step < 10; step++)
        {
            await Task.Delay(50);
            host.AdvanceClock(50);
        }

        // Find the Mermaid Fullscreen button (title="Fullscreen") and click it
        Element? FindFullscreenButton(Element el)
        {
            if (el.GetAttribute("title") == "Fullscreen") return el;
            foreach (var c in el.Children)
            {
                if (FindFullscreenButton(c) is { } found) return found;
            }
            return null;
        }

        var expandBtn = FindFullscreenButton(host.Root.RootElement);
        Assert.NotNull(expandBtn);
        host.Click(expandBtn!);
        host.Frame();

        Element? FindBySlot(Element el, string slot)
        {
            if (el.GetAttribute("data-slot") == slot) return el;
            foreach (var c in el.Children)
            {
                if (FindBySlot(c, slot) is { } found) return found;
            }
            return null;
        }

        var panel = FindBySlot(host.Root.RootElement, "streammark-block-overlay-panel");
        Assert.NotNull(panel);
        var panelRect = panel!.GetBoundingClientRect();
        Assert.True(panelRect.Height > 300, $"Expected fullscreen diagram overlay panel height > 300px, got {panelRect.Height:F1}px.");
        Assert.True(panel.Children.Count >= 2);
        var bodyRect = panel.Children[1].GetBoundingClientRect();
        Assert.True(bodyRect.Height > 250, $"Expected fullscreen diagram body height > 250px, got {bodyRect.Height:F1}px.");

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        Assert.Empty(host.Diagnostics);
    }
}
