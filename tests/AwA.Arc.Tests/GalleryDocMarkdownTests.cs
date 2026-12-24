using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Gallery.Shell;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests;

public sealed class GalleryDocMarkdownTests
{
    private static ArcTestHost MountBlocks(params GalleryDocBlock[] blocks)
    {
        var entry = GalleryCatalog.FindBySlug("sidebar")!;
        var page = new GalleryDocPage
        {
            Slug = entry.Slug,
            RequestedLanguage = GalleryDocLanguages.EnUs,
            ActualLanguage = GalleryDocLanguages.EnUs,
            RelativePath = "test.md",
            Title = entry.Title,
            Summary = entry.Summary,
            BodyMarkdown = "",
            Blocks = blocks,
            TocItems = [],
            HasDemoTags = false,
            HasApiDirective = false,
        };
        var host = new ArcTestHost(width: 1200f, height: 700f);
        host.Mount(new Div
        {
            Class = "w-[1000px]",
            Children = [GalleryDocMarkdownView.Render(page, entry, new ComponentPageSpec([], []), new ToastStore(), null, static () => null).Content],
        });
        return host;
    }

    private static void AssertOneLine(ArcTestHost host, params string[] chips)
    {
        float lastRight = 0f;
        float? top = null;
        foreach (string chip in chips)
        {
            var el = host.FindAll(e => e.Tag is "span" or "button" && e.TextContent == chip).First();
            var r = el.GetBoundingClientRect();
            Assert.True(r.Width > 0f && r.Height is > 0f and < 30f, $"'{chip}' should be a one-line box, got {r}.");
            Assert.True(r.X > lastRight, $"'{chip}' should follow the text before it, got {r} after x={lastRight}.");
            Assert.True(top is null || Math.Abs(r.Y - top.Value) < 6f, $"'{chip}' left the line: y={r.Y}, line y={top}.");
            top ??= r.Y;
            lastRight = r.X + r.Width;
        }
    }

    [Fact]
    public void Paragraph_KeepsCodeBoldAndLinksOnTheTextLine()
    {
        using var host = MountBlocks(new DocParagraphBlock("Press `Key` to **fold** the [rail](/arc/blocks/sidebar) with `Fold` now."));
        AssertOneLine(host, "Key", "fold", "rail", "Fold");
    }

    [Fact]
    public void ListItemAndTableCell_KeepCodeOnTheTextLine()
    {
        using var list = MountBlocks(new DocListBlock(false, ["Set `One` or `Two` here."]));
        AssertOneLine(list, "One", "Two");

        using var table = MountBlocks(new DocTableBlock(["Name", "Notes"], [["x", "Use `One` or `Two` here."]]));
        AssertOneLine(table, "One", "Two");
    }
}
