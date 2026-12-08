using AwA.Arc.RichTextEditor;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class RichTextEditorTests
{
    [Fact]
    public void Engine_EditingFormattingUndoRedoAndRunCoalescing()
    {
        long now = 0;
        var engine = new RichTextEditorEngine { Clock = () => now };

        engine.InsertText("Hello world");
        now += 2000; // separate undo transaction
        engine.SetSelection(RichTextSelection.Range(new RichTextPosition(0, 6), new RichTextPosition(0, 11)));
        engine.ToggleMark(RichTextMarks.Bold);
        engine.ToggleMark(RichTextMarks.Italic);

        var firstBlock = engine.Blocks[0];
        Assert.Equal("Hello world", firstBlock.PlainText);
        Assert.Equal(2, firstBlock.Runs.Length);
        Assert.Equal(RichTextMarks.None, firstBlock.Runs[0].Marks);
        Assert.Equal(RichTextMarks.Bold | RichTextMarks.Italic, firstBlock.Runs[1].Marks);

        // Undo italic, then undo bold
        Assert.True(engine.CanUndo);
        Assert.True(engine.Undo());
        Assert.Equal(RichTextMarks.Bold, engine.Blocks[0].Runs[1].Marks);
        Assert.True(engine.Redo());
        Assert.Equal(RichTextMarks.Bold | RichTextMarks.Italic, engine.Blocks[0].Runs[1].Marks);

        // Split block & convert to heading
        engine.SetCaret(0, 5);
        engine.SplitBlock();
        Assert.Equal(2, engine.Blocks.Length);
        engine.SetBlockKindAt(0, RichTextBlockKind.Heading1);
        Assert.Equal(RichTextBlockKind.Heading1, engine.Blocks[0].Kind);
    }

    [Fact]
    public void Engine_TablesCodeBlocksFindReplaceAndClipboard()
    {
        var engine = new RichTextEditorEngine();
        engine.InsertText("Alpha beta alpha");
        int codeIdx = engine.InsertCodeBlock("csharp", "public sealed class Demo { }");
        Assert.Equal(RichTextBlockKind.CodeBlock, engine.Blocks[codeIdx].Kind);
        Assert.Equal("csharp", engine.Blocks[codeIdx].Language);

        int tableIdx = engine.InsertTable(2, 2);
        Assert.Equal(RichTextBlockKind.Table, engine.Blocks[tableIdx].Kind);
        Assert.True(engine.SetTableCellText(tableIdx, 0, 0, "Name"));
        Assert.True(engine.SetTableCellText(tableIdx, 1, 0, "Alpha"));
        Assert.True(engine.InsertTableRow(tableIdx));
        Assert.Equal(3, engine.Blocks[tableIdx].TableRows.Length);

        // Find & Replace
        var found = engine.Find("alpha", matchCase: false);
        Assert.True(found.Count >= 2);
        int replaced = engine.ReplaceAll("gamma");
        Assert.True(replaced >= 2);
        Assert.Contains("gamma", engine.Blocks[0].PlainText, StringComparison.Ordinal);

        // Clipboard Copy & Paste
        engine.SetSelection(RichTextSelection.Range(new RichTextPosition(0, 0), new RichTextPosition(0, 5)));
        var frag = engine.Copy();
        Assert.False(frag.IsEmpty);
        Assert.Equal("gamma", frag.PlainText);

        engine.SetCaret(0, engine.Blocks[0].Length);
        engine.Paste(frag);
        Assert.EndsWith("gamma", engine.Blocks[0].PlainText, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownAndHtml_Converters_RoundTripRichContent()
    {
        string md =
            "# Release Notes\n\n" +
            "This build adds **bold**, *italic*, `inline code`, and [docs](https://awaui.com).\n\n" +
            "- [x] Ship Dock\n" +
            "- [ ] Ship Ribbon\n\n" +
            "```csharp\nvar x = 42;\n```\n\n" +
            "| Package | Status |\n" +
            "| --- | --- |\n" +
            "| Dock | Ready |\n";

        var doc = RichTextMarkdownConverter.FromMarkdown(md);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.Heading1);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.TaskListItem && b.IsChecked);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.CodeBlock && b.Language == "csharp");
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.Table);

        string exportedMd = RichTextMarkdownConverter.ToMarkdown(doc);
        Assert.Contains("# Release Notes", exportedMd, StringComparison.Ordinal);
        Assert.Contains("```csharp", exportedMd, StringComparison.Ordinal);

        string html = RichTextHtmlConverter.ToHtml(doc);
        Assert.Contains("<h1>", html, StringComparison.Ordinal);
        Assert.Contains("<strong>bold</strong>", html, StringComparison.Ordinal);
        Assert.Contains("<table", html, StringComparison.Ordinal);

        var fromHtml = RichTextHtmlConverter.FromHtml(html);
        Assert.True(fromHtml.Blocks.Length >= 4);
    }

    [Fact]
    public void RichTextEditor_HeadlessSoftwareRender_WithHighlightingCodeBlock()
    {
        using var host = new ProductivityHost(1000, 720);
        Assert.True(ArcHighlighting.IsEnabled);

        string sampleMd =
            "# Architecture Overview\n\n" +
            "Built with **AwAUI** and *Arc* tokens.\n\n" +
            "```csharp\npublic static int Add(int a, int b) => a + b;\n```\n\n" +
            "- [x] Highlighting enabled\n" +
            "- [ ] Export HTML\n";

        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = sampleMd,
            ShowToolbar = true,
            ShowStatusBar = true,
        };
        host.Mount(new Div { Class = "w-[1000px] p-4", Children = [editor] });

        Assert.True(editor.Engine.Blocks.Length >= 4);
        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 5000, $"Expected RichTextEditor to render toolbar + blocks + highlighted CodeBlock, got {painted} pixels.");
    }
}
