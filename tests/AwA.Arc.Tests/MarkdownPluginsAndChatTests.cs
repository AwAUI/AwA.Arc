using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;
using StreamMark.Core.Highlighting;
using StreamMark.Highlighting.TextMate;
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
    public void RaTeXMathRenderer_LayoutsAndDrawsDisplayAndInlineFormulasNatively()
    {
        var renderer = new RaTeXMathRenderer();
        var display = renderer.Layout(@"\int_{-\infty}^{\infty} e^{-x^2}\,dx = \sqrt{\pi}", display: true, out var displayErr);
        Assert.Null(displayErr);
        Assert.NotNull(display);
        Assert.True(display!.Width > 1);
        Assert.True(display.Ascent > 0);

        var inline = renderer.Layout(@"E = mc^2", display: false, out var inlineErr);
        Assert.Null(inlineErr);
        Assert.NotNull(inline);
        Assert.Equal(2, renderer.CacheCount);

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
    public void TextMateHighlighter_HighlightsIncrementallyAcrossLines()
    {
        var highlighter = new TextMateSyntaxHighlighter();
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
}
