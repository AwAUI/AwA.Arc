using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Extensions;
using StreamMark.AwAUI.Images;
using StreamMark.AwAUI.Rendering;
using StreamMark.AwAUI.Selection;
using StreamMark.AwAUI.Transcript;
using StreamMark.Core.Model;
using StreamMark.Core.Streaming;

namespace AwA.Arc.Tests;

public sealed class StreamMarkTests
{
    [Fact]
    public async Task StreamingDocument_IncrementalAppend_MatchesOneShotParse()
    {
        const string sample = """
            # StreamMark Title

            Hello **bold**, *italic*, `inline code`, <kbd>Ctrl+C</kbd>, and [AwAUI](https://awaui.com).

            - [ ] Task one
            - [x] Task two

            | Name | Score |
            | :--- | ---: |
            | Alice | 98 |
            | Bob | 87 |

            ```csharp
            public class Demo { public int Value => 42; }
            ```

            ```diff
            --- a/app.cs
            +++ b/app.cs
            @@ -1,2 +1,2 @@
            -var x = 1;
            +var x = 2;
             return x;
            ```

            > [!TIP]
            > Built-in GitHub alerts and `<details>` work out of the box.
            """;

        var oneShot = new StreamingDocument();
        oneShot.LoadNow(sample);
        var expected = oneShot.Latest;

        var incremental = new StreamingDocument();
        for (var i = 0; i < sample.Length; i += 7)
        {
            incremental.Append(sample.Substring(i, Math.Min(7, sample.Length - i)));
        }
        incremental.Complete();
        await incremental.WhenIdle();
        var actual = incremental.Latest;

        Assert.True(actual.IsComplete);
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i].GetType(), actual[i].GetType());
        }
    }

    [Fact]
    public void MarkdownView_RendersHeadless_SupportsSearchSelectionOutlineRefreshAndTaskToggle()
    {
        const string markdown = """
            # Intro

            Welcome to **AwAUI StreamMark** with search and selection.

            ## Tasks

            - [ ] First task
            - [x] Done task

            | Col A | Col B |
            | --- | --- |
            | one | two |

            <details>
            <summary>Expand me</summary>
            Hidden body paragraph.
            </details>
            """;

        MarkdownView? live = null;
        TaskToggleRequestedEventArgs? toggled = null;

        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new Div
        {
            Style = "width:760px;height:560px;overflow-y:auto;padding:16px;",
            Children =
            [
                new MarkdownView
                {
                    Markdown = markdown,
                    IsTaskInteractionEnabled = true,
                    Style = MarkdownStyle.DefaultDark,
                    OnReady = v => live = v,
                    OnTaskToggleRequested = e => toggled = e,
                },
            ],
        });

        Assert.NotNull(live);
        Assert.NotNull(live!.Snapshot);
        Assert.True(live.Snapshot!.Count >= 5);

        // Outline & Anchor navigation
        var outline = live.GetOutline();
        Assert.Equal(2, outline.Count);
        Assert.Equal("Intro", outline[0].Text);
        Assert.Equal("Tasks", outline[1].Text);
        Assert.NotNull(DocumentNavigation.ResolveAnchor(live.Snapshot, 0, "#tasks"));

        // Search
        var matches = live.Search.Find("task", matchCase: false);
        Assert.True(matches >= 3);
        live.Search.Next();
        Assert.Equal(1, live.Search.CurrentIndex);
        live.Search.Clear();
        Assert.Equal(0, live.Search.Count);

        // Selection & Copy text / markdown
        live.SelectionController.SelectAll();
        Assert.False(live.Selection.IsEmpty);
        var plain = live.SelectionController.GetSelectedText();
        var raw = live.SelectionController.GetSelectedMarkdown();
        Assert.Contains("Welcome to AwAUI StreamMark", plain);
        Assert.Contains("# Intro", raw);

        // RefreshMarkdown preserves DocumentId
        var docIdBefore = live.DocumentId;
        live.RefreshMarkdown(markdown + "\n\nAppended paragraph.");
        live.ApplyLatest();
        Assert.Equal(docIdBefore, live.DocumentId);

        // Task toggle ApplyTo verification
        var firstList = live.Snapshot.Blocks.First(b => b is ListBlock) as ListBlock;
        Assert.NotNull(firstList);
        var req = new TaskToggleRequestedEventArgs(live.DocumentId, live.Snapshot.Version, firstList!.Items[0].TaskMarker, false);
        Assert.True(live.IsCurrent(req));
        var updated = req.ApplyTo(markdown + "\n\nAppended paragraph.");
        Assert.NotNull(updated);
        Assert.Contains("- [x] First task", updated);
        Assert.Null(toggled);

        // Paint pixels cleanly without diagnostics
        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(bmp.Width > 0 && bmp.Height > 0);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task ImagePipeline_DecodesDataUriSvgNatively()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg" width="80" height="40"><rect width="80" height="40" fill="#2563eb"/><text x="10" y="25" fill="#ffffff" font-size="14">SVG</text></svg>""";
        var url = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        using var pipeline = new ImagePipeline();
        using var result = await pipeline.LoadAsync(url, 160);
        Assert.Equal(ImageLoadStatus.Loaded, result.Status);
        Assert.NotNull(result.Lease);
        Assert.Equal(80, result.PixelSize.Width);
        Assert.Equal(40, result.PixelSize.Height);
        Assert.IsType<SvgMarkdownImage>(result.Lease!.Image);
    }

    [Fact]
    public void TranscriptView_VirtualizesEntriesAndSearchesAcrossDeferredMessages()
    {
        TranscriptView? live = null;
        var entries = new List<TranscriptEntry>
        {
            new ContentEntry(new Div { Style = "padding:8px;", Children = [new Text("User prompt")] }),
            MarkdownEntry.FromText("# Reply 1\n\nFirst assistant response with keyword **alpha**."),
            MarkdownEntry.FromTextDeferred("# Reply 2\n\nDeferred history entry with keyword **beta**."),
        };

        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new Div
        {
            Style = "width:800px;height:600px;",
            Children =
            [
                new TranscriptView
                {
                    ItemsSource = entries,
                    MaxContentWidth = 720,
                    OnReady = v => live = v,
                },
            ],
        });

        Assert.NotNull(live);
        var count = live!.Search.Find("beta");
        Assert.Equal(1, count);
        Assert.True(((MarkdownEntry)entries[2]).IsParsed);
        Assert.Equal(2, live.GetOutline().Count);
        Assert.Empty(host.Diagnostics);
    }
}
