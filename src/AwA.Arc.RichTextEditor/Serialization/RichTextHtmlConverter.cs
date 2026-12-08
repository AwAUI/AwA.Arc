using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Bidirectional HTML serializer and tolerant, sanitizing HTML parser for <see cref="RichTextDocument"/>.
/// AOT- and trimming-safe with zero external dependencies.
/// </summary>
public static class RichTextHtmlConverter
{
    private sealed class HtmlNode
    {
        public HtmlNode(string? tag, string text = "")
        {
            Tag = tag;
            Text = text;
        }

        public string? Tag { get; }
        public string Text { get; }
        public Dictionary<string, string>? Attrs { get; set; }
        public List<HtmlNode> Children { get; } = [];

        public string? Attr(string name) =>
            Attrs is not null && Attrs.TryGetValue(name, out string? value) ? value : null;

        public void Add(HtmlNode child) => Children.Add(child);
    }

    private static readonly FrozenSet<string> s_voidTags = FrozenSet.ToFrozenSet(
        ["br", "hr", "img", "input", "meta", "link", "area", "base", "col", "embed", "source", "track", "wbr", "param"],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> s_rawTextTags = FrozenSet.ToFrozenSet(
        ["script", "style", "textarea", "title", "xmp"],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> s_dropTags = FrozenSet.ToFrozenSet(
        ["script", "style", "meta", "link", "title", "template", "iframe", "object", "embed", "svg", "canvas", "video", "audio", "button", "select", "textarea", "head", "noscript"],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> s_closesParagraph = FrozenSet.ToFrozenSet(
        ["address", "article", "aside", "blockquote", "div", "dl", "fieldset", "figure", "footer", "form",
         "h1", "h2", "h3", "h4", "h5", "h6", "header", "hr", "li", "main", "nav", "ol", "p", "pre", "section", "table", "ul"],
        StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, string> s_entities = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["amp"] = "&",
        ["lt"] = "<",
        ["gt"] = ">",
        ["quot"] = "\"",
        ["apos"] = "'",
        ["nbsp"] = "\u00A0",
        ["copy"] = "©",
        ["reg"] = "®",
        ["trade"] = "™",
        ["hellip"] = "…",
        ["mdash"] = "—",
        ["ndash"] = "–",
        ["lsquo"] = "‘",
        ["rsquo"] = "’",
        ["ldquo"] = "“",
        ["rdquo"] = "”",
        ["bull"] = "•",
        ["middot"] = "·",
        ["times"] = "×",
        ["laquo"] = "«",
        ["raquo"] = "»",
        ["euro"] = "€",
        ["pound"] = "£",
        ["yen"] = "¥",
        ["cent"] = "¢",
        ["sect"] = "§",
        ["deg"] = "°",
        ["plusmn"] = "±",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Escapes special HTML characters in text or attribute values.</summary>
    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text.Length + 8);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&#39;"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    /// <summary>Decodes named and numeric HTML entities.</summary>
    public static string DecodeEntities(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('&') < 0)
        {
            return text ?? string.Empty;
        }

        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '&')
            {
                int semi = text.IndexOf(';', i + 1);
                if (semi > i + 1 && semi - i <= 12)
                {
                    string entity = text.Substring(i + 1, semi - i - 1);
                    if (TryDecodeEntity(entity, out string decoded))
                    {
                        sb.Append(decoded);
                        i = semi + 1;
                        continue;
                    }
                }
            }
            sb.Append(text[i++]);
        }
        return sb.ToString();
    }

    /// <summary>Returns true if a URL uses an allowed scheme or relative path (rejects javascript:/vbscript:/data:text/html).</summary>
    public static bool IsSafeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string trimmed = url.Trim();
        if (trimmed.StartsWith('/') || trimmed.StartsWith('#') || trimmed.StartsWith("./", StringComparison.Ordinal) || trimmed.StartsWith("../", StringComparison.Ordinal))
        {
            return true;
        }

        int colon = trimmed.IndexOf(':');
        if (colon < 0)
        {
            return true;
        }

        string scheme = trimmed.Substring(0, colon).ToLowerInvariant();
        if (scheme is "http" or "https" or "mailto" or "tel")
        {
            return true;
        }

        if (scheme == "data" && trimmed.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    /// <summary>Serializes a <see cref="RichTextDocument"/> to clean, escaped HTML.</summary>
    public static string ToHtml(RichTextDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var sb = new StringBuilder();
        var blocks = document.Blocks;
        int i = 0;

        while (i < blocks.Length)
        {
            var block = blocks[i];
            if (block.IsListItem)
            {
                i = WriteListGroup(blocks, i, sb);
                continue;
            }

            WriteSingleBlock(block, sb);
            i++;
        }

        return sb.ToString();
    }

    /// <summary>Parses HTML into a normalized <see cref="RichTextDocument"/>.</summary>
    public static RichTextDocument FromHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return new RichTextDocument([RichTextBlock.EmptyParagraph()]);
        }

        var root = ParseHtml(html);
        var blocks = new List<RichTextBlock>();
        var inlineBuffer = new List<RichTextRun>();

        void FlushInline()
        {
            var normalized = RichTextRun.Normalize(inlineBuffer);
            if (!normalized.IsDefaultOrEmpty)
            {
                string plain = RichTextRun.GetPlainText(normalized);
                if (!string.IsNullOrWhiteSpace(plain))
                {
                    blocks.Add(new RichTextBlock(RichTextBlockKind.Paragraph, normalized));
                }
            }
            inlineBuffer.Clear();
        }

        CollectBlocks(root.Children, blocks, inlineBuffer, FlushInline, 0, RichTextMarks.None, null, null, null);
        FlushInline();

        return blocks.Count == 0
            ? new RichTextDocument([RichTextBlock.EmptyParagraph()])
            : new RichTextDocument(blocks);
    }

    /* ----------------------------------------------------------------------------------------------------------
     * HTML Export
     * -------------------------------------------------------------------------------------------------------- */

    private static int WriteListGroup(ImmutableArray<RichTextBlock> blocks, int startIndex, StringBuilder sb)
    {
        var stack = new List<(int Level, RichTextBlockKind Kind)>();
        int i = startIndex;

        while (i < blocks.Length && blocks[i].IsListItem)
        {
            var block = blocks[i];
            int level = block.IndentLevel;
            var kind = block.Kind;

            while (stack.Count > 1 && level < stack[^1].Level)
            {
                sb.Append("</li>").Append(ListCloseTag(stack[^1].Kind));
                stack.RemoveAt(stack.Count - 1);
            }

            if (stack.Count == 0 || level > stack[^1].Level)
            {
                sb.Append(ListOpenTag(kind));
                stack.Add((level, kind));
            }
            else if (stack[^1].Kind != kind)
            {
                sb.Append("</li>").Append(ListCloseTag(stack[^1].Kind)).Append(ListOpenTag(kind));
                stack[^1] = (stack[^1].Level, kind);
            }
            else
            {
                sb.Append("</li>");
            }

            if (kind == RichTextBlockKind.TaskListItem)
            {
                sb.Append("<li data-checked=\"").Append(block.IsChecked ? "true" : "false").Append("\">");
                sb.Append("<input type=\"checkbox\" disabled");
                if (block.IsChecked)
                {
                    sb.Append(" checked");
                }
                sb.Append(" />");
            }
            else
            {
                sb.Append("<li>");
            }

            WriteRuns(block.Runs, sb);
            i++;
        }

        while (stack.Count > 0)
        {
            sb.Append("</li>").Append(ListCloseTag(stack[^1].Kind));
            stack.RemoveAt(stack.Count - 1);
        }

        return i;
    }

    private static string ListOpenTag(RichTextBlockKind kind) => kind switch
    {
        RichTextBlockKind.OrderedListItem => "<ol>",
        RichTextBlockKind.TaskListItem => "<ul data-task-list=\"true\">",
        _ => "<ul>",
    };

    private static string ListCloseTag(RichTextBlockKind kind) =>
        kind == RichTextBlockKind.OrderedListItem ? "</ol>" : "</ul>";

    private static void WriteSingleBlock(RichTextBlock block, StringBuilder sb)
    {
        string alignAttr = AlignmentStyleAttr(block.Alignment);
        switch (block.Kind)
        {
            case RichTextBlockKind.Heading1:
                sb.Append("<h1").Append(alignAttr).Append('>');
                WriteRuns(block.Runs, sb);
                sb.Append("</h1>");
                break;

            case RichTextBlockKind.Heading2:
                sb.Append("<h2").Append(alignAttr).Append('>');
                WriteRuns(block.Runs, sb);
                sb.Append("</h2>");
                break;

            case RichTextBlockKind.Heading3:
                sb.Append("<h3").Append(alignAttr).Append('>');
                WriteRuns(block.Runs, sb);
                sb.Append("</h3>");
                break;

            case RichTextBlockKind.BlockQuote:
                sb.Append("<blockquote").Append(alignAttr).Append("><p>");
                WriteRuns(block.Runs, sb);
                sb.Append("</p></blockquote>");
                break;

            case RichTextBlockKind.CodeBlock:
                sb.Append("<pre");
                if (!string.IsNullOrWhiteSpace(block.Language))
                {
                    sb.Append(" data-lang=\"").Append(Escape(block.Language)).Append('"');
                }
                sb.Append("><code");
                if (!string.IsNullOrWhiteSpace(block.Language))
                {
                    sb.Append(" class=\"language-").Append(Escape(block.Language)).Append('"');
                }
                sb.Append('>').Append(Escape(block.PlainText)).Append("</code></pre>");
                break;

            case RichTextBlockKind.HorizontalRule:
                sb.Append("<hr />");
                break;

            case RichTextBlockKind.Image:
                if (!string.IsNullOrWhiteSpace(block.ImageSrc) && IsSafeUrl(block.ImageSrc))
                {
                    sb.Append("<img src=\"").Append(Escape(block.ImageSrc)).Append("\" alt=\"").Append(Escape(block.ImageAlt)).Append("\" />");
                }
                break;

            case RichTextBlockKind.Table:
                WriteTable(block, sb);
                break;

            default:
                sb.Append("<p").Append(alignAttr).Append('>');
                WriteRuns(block.Runs, sb);
                sb.Append("</p>");
                break;
        }
    }

    private static void WriteTable(RichTextBlock block, StringBuilder sb)
    {
        sb.Append("<table>");
        bool hasHeader = block.TableRows.Length > 0 && block.TableRows[0].IsHeader;
        int bodyStart = 0;

        if (hasHeader)
        {
            sb.Append("<thead><tr>");
            var headerRow = block.TableRows[0];
            for (int c = 0; c < headerRow.Cells.Length; c++)
            {
                var cell = headerRow.Cells[c];
                sb.Append("<th").Append(AlignmentStyleAttr(cell.Alignment)).Append('>');
                WriteRuns(cell.Runs, sb);
                sb.Append("</th>");
            }
            sb.Append("</tr></thead>");
            bodyStart = 1;
        }

        if (bodyStart < block.TableRows.Length)
        {
            sb.Append("<tbody>");
            for (int r = bodyStart; r < block.TableRows.Length; r++)
            {
                var row = block.TableRows[r];
                sb.Append("<tr>");
                for (int c = 0; c < row.Cells.Length; c++)
                {
                    var cell = row.Cells[c];
                    string tag = cell.IsHeader ? "th" : "td";
                    sb.Append('<').Append(tag).Append(AlignmentStyleAttr(cell.Alignment)).Append('>');
                    WriteRuns(cell.Runs, sb);
                    sb.Append("</").Append(tag).Append('>');
                }
                sb.Append("</tr>");
            }
            sb.Append("</tbody>");
        }

        sb.Append("</table>");
    }

    private static string AlignmentStyleAttr(RichTextAlignment alignment) => alignment switch
    {
        RichTextAlignment.Center => " style=\"text-align:center\"",
        RichTextAlignment.End => " style=\"text-align:right\"",
        _ => string.Empty,
    };

    private static void WriteRuns(ImmutableArray<RichTextRun> runs, StringBuilder sb)
    {
        if (runs.IsDefaultOrEmpty)
        {
            return;
        }

        for (int i = 0; i < runs.Length; i++)
        {
            var run = runs[i];
            bool hasLink = !string.IsNullOrWhiteSpace(run.LinkUrl) && IsSafeUrl(run.LinkUrl);
            bool hasColors = !string.IsNullOrWhiteSpace(run.TextColor) || !string.IsNullOrWhiteSpace(run.BackgroundColor);

            if (hasLink)
            {
                sb.Append("<a href=\"").Append(Escape(run.LinkUrl)).Append("\">");
            }
            if (hasColors)
            {
                sb.Append("<span style=\"");
                if (!string.IsNullOrWhiteSpace(run.TextColor))
                {
                    sb.Append("color:").Append(Escape(run.TextColor)).Append(';');
                }
                if (!string.IsNullOrWhiteSpace(run.BackgroundColor))
                {
                    sb.Append("background-color:").Append(Escape(run.BackgroundColor)).Append(';');
                }
                sb.Append("\">");
            }

            if ((run.Marks & RichTextMarks.Bold) != 0) sb.Append("<strong>");
            if ((run.Marks & RichTextMarks.Italic) != 0) sb.Append("<em>");
            if ((run.Marks & RichTextMarks.Underline) != 0) sb.Append("<u>");
            if ((run.Marks & RichTextMarks.Strikethrough) != 0) sb.Append("<s>");
            if ((run.Marks & RichTextMarks.Highlight) != 0) sb.Append("<mark>");
            if ((run.Marks & RichTextMarks.Superscript) != 0) sb.Append("<sup>");
            if ((run.Marks & RichTextMarks.Subscript) != 0) sb.Append("<sub>");
            if ((run.Marks & RichTextMarks.InlineCode) != 0) sb.Append("<code>");

            string escaped = Escape(run.Text).Replace("\n", "<br />", StringComparison.Ordinal);
            sb.Append(escaped);

            if ((run.Marks & RichTextMarks.InlineCode) != 0) sb.Append("</code>");
            if ((run.Marks & RichTextMarks.Subscript) != 0) sb.Append("</sub>");
            if ((run.Marks & RichTextMarks.Superscript) != 0) sb.Append("</sup>");
            if ((run.Marks & RichTextMarks.Highlight) != 0) sb.Append("</mark>");
            if ((run.Marks & RichTextMarks.Strikethrough) != 0) sb.Append("</s>");
            if ((run.Marks & RichTextMarks.Underline) != 0) sb.Append("</u>");
            if ((run.Marks & RichTextMarks.Italic) != 0) sb.Append("</em>");
            if ((run.Marks & RichTextMarks.Bold) != 0) sb.Append("</strong>");

            if (hasColors) sb.Append("</span>");
            if (hasLink) sb.Append("</a>");
        }
    }

    /* ----------------------------------------------------------------------------------------------------------
     * HTML Import
     * -------------------------------------------------------------------------------------------------------- */

    private static void CollectBlocks(
        List<HtmlNode> nodes,
        List<RichTextBlock> blocks,
        List<RichTextRun> inlineBuffer,
        Action flushInline,
        int listIndent,
        RichTextMarks marks,
        string? linkUrl,
        string? fg,
        string? bg)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node.Tag is null)
            {
                if (!string.IsNullOrEmpty(node.Text))
                {
                    inlineBuffer.Add(new RichTextRun(node.Text, marks, linkUrl, fg, bg));
                }
                continue;
            }

            string tag = node.Tag;
            if (s_dropTags.Contains(tag))
            {
                continue;
            }

            switch (tag)
            {
                case "br":
                    inlineBuffer.Add(new RichTextRun("\n", marks, linkUrl, fg, bg));
                    break;

                case "hr":
                    flushInline();
                    blocks.Add(RichTextBlock.CreateHorizontalRule());
                    break;

                case "img":
                {
                    string? src = node.Attr("src");
                    if (!string.IsNullOrWhiteSpace(src) && IsSafeUrl(src))
                    {
                        flushInline();
                        blocks.Add(RichTextBlock.CreateImage(src, node.Attr("alt")));
                    }
                    break;
                }

                case "h1":
                case "h2":
                case "h3":
                case "h4":
                case "h5":
                case "h6":
                {
                    flushInline();
                    var kind = tag switch
                    {
                        "h1" => RichTextBlockKind.Heading1,
                        "h2" => RichTextBlockKind.Heading2,
                        _ => RichTextBlockKind.Heading3,
                    };
                    var runs = CollectInlineRuns(node.Children, marks, linkUrl, fg, bg);
                    blocks.Add(new RichTextBlock(kind, runs, alignment: ParseAlignment(node)));
                    break;
                }

                case "p":
                {
                    flushInline();
                    var runs = CollectInlineRuns(node.Children, marks, linkUrl, fg, bg);
                    blocks.Add(new RichTextBlock(RichTextBlockKind.Paragraph, runs, alignment: ParseAlignment(node)));
                    break;
                }

                case "blockquote":
                {
                    flushInline();
                    var innerBlocks = new List<RichTextBlock>();
                    var innerInline = new List<RichTextRun>();
                    void FlushInner()
                    {
                        var norm = RichTextRun.Normalize(innerInline);
                        if (!norm.IsDefaultOrEmpty)
                        {
                            innerBlocks.Add(new RichTextBlock(RichTextBlockKind.BlockQuote, norm, alignment: ParseAlignment(node)));
                        }
                        innerInline.Clear();
                    }
                    CollectBlocks(node.Children, innerBlocks, innerInline, FlushInner, listIndent, marks, linkUrl, fg, bg);
                    FlushInner();
                    if (innerBlocks.Count == 0)
                    {
                        blocks.Add(RichTextBlock.CreateBlockQuote());
                    }
                    else
                    {
                        for (int b = 0; b < innerBlocks.Count; b++)
                        {
                            blocks.Add(innerBlocks[b].WithKind(RichTextBlockKind.BlockQuote));
                        }
                    }
                    break;
                }

                case "pre":
                {
                    flushInline();
                    string? lang = ExtractCodeLanguage(node);
                    string code = ExtractRawText(node);
                    blocks.Add(RichTextBlock.CreateCodeBlock(lang, code));
                    break;
                }

                case "ul":
                case "ol":
                {
                    flushInline();
                    bool isOrdered = tag == "ol";
                    bool isTaskList = string.Equals(node.Attr("data-task-list"), "true", StringComparison.OrdinalIgnoreCase);
                    CollectList(node, blocks, isOrdered, isTaskList, listIndent);
                    break;
                }

                case "table":
                {
                    flushInline();
                    var tableBlock = ParseTable(node);
                    if (tableBlock is not null)
                    {
                        blocks.Add(tableBlock);
                    }
                    break;
                }

                case "div":
                case "section":
                case "article":
                case "main":
                case "header":
                case "footer":
                case "aside":
                case "body":
                case "html":
                {
                    flushInline();
                    CollectBlocks(node.Children, blocks, inlineBuffer, flushInline, listIndent, marks, linkUrl, fg, bg);
                    flushInline();
                    break;
                }

                default:
                {
                    var (nextMarks, nextLink, nextFg, nextBg) = ApplyInlineStyle(node, marks, linkUrl, fg, bg);
                    CollectBlocks(node.Children, blocks, inlineBuffer, flushInline, listIndent, nextMarks, nextLink, nextFg, nextBg);
                    break;
                }
            }
        }
    }

    private static void CollectList(HtmlNode listNode, List<RichTextBlock> blocks, bool isOrdered, bool isTaskList, int indent)
    {
        for (int i = 0; i < listNode.Children.Count; i++)
        {
            var child = listNode.Children[i];
            if (child.Tag == "li")
            {
                bool hasCheckbox = isTaskList || child.Attr("data-checked") is not null;
                bool isChecked = string.Equals(child.Attr("data-checked"), "true", StringComparison.OrdinalIgnoreCase);

                var itemRuns = new List<RichTextRun>();
                var nestedLists = new List<HtmlNode>();

                for (int c = 0; c < child.Children.Count; c++)
                {
                    var liChild = child.Children[c];
                    if (liChild.Tag is "ul" or "ol")
                    {
                        nestedLists.Add(liChild);
                    }
                    else if (liChild.Tag == "input" && string.Equals(liChild.Attr("type"), "checkbox", StringComparison.OrdinalIgnoreCase))
                    {
                        hasCheckbox = true;
                        if (liChild.Attrs is not null && liChild.Attrs.ContainsKey("checked"))
                        {
                            isChecked = true;
                        }
                    }
                    else
                    {
                        CollectInlineNode(liChild, itemRuns, RichTextMarks.None, null, null, null);
                    }
                }

                var kind = hasCheckbox
                    ? RichTextBlockKind.TaskListItem
                    : isOrdered
                        ? RichTextBlockKind.OrderedListItem
                        : RichTextBlockKind.BulletListItem;

                blocks.Add(new RichTextBlock(kind, itemRuns, isChecked: isChecked, indentLevel: indent));

                for (int n = 0; n < nestedLists.Count; n++)
                {
                    var nested = nestedLists[n];
                    CollectList(
                        nested,
                        blocks,
                        nested.Tag == "ol",
                        string.Equals(nested.Attr("data-task-list"), "true", StringComparison.OrdinalIgnoreCase),
                        indent + 1);
                }
            }
            else if (child.Tag is "ul" or "ol")
            {
                CollectList(
                    child,
                    blocks,
                    child.Tag == "ol",
                    string.Equals(child.Attr("data-task-list"), "true", StringComparison.OrdinalIgnoreCase),
                    indent + 1);
            }
        }
    }

    private static RichTextBlock? ParseTable(HtmlNode tableNode)
    {
        var rowNodes = new List<(HtmlNode Row, bool InHeader)>();
        CollectTableRowNodes(tableNode, false, rowNodes);
        if (rowNodes.Count == 0)
        {
            return null;
        }

        var rows = new List<RichTextTableRow>(rowNodes.Count);
        for (int r = 0; r < rowNodes.Count; r++)
        {
            var (rowNode, inHeader) = rowNodes[r];
            var cells = ImmutableArray.CreateBuilder<RichTextTableCell>();
            bool allHeader = true;
            for (int c = 0; c < rowNode.Children.Count; c++)
            {
                var cellNode = rowNode.Children[c];
                if (cellNode.Tag is "th" or "td")
                {
                    bool isCellHeader = inHeader || cellNode.Tag == "th";
                    if (!isCellHeader) allHeader = false;
                    var cellRuns = CollectInlineRuns(cellNode.Children, RichTextMarks.None, null, null, null);
                    cells.Add(new RichTextTableCell(cellRuns, isCellHeader, ParseAlignment(cellNode)));
                }
            }

            if (cells.Count > 0)
            {
                rows.Add(new RichTextTableRow(cells.ToImmutable(), inHeader || (r == 0 && allHeader)));
            }
        }

        return rows.Count == 0 ? null : new RichTextBlock(RichTextBlockKind.Table, tableRows: rows);
    }

    private static void CollectTableRowNodes(HtmlNode node, bool inHeader, List<(HtmlNode Row, bool InHeader)> output)
    {
        for (int i = 0; i < node.Children.Count; i++)
        {
            var child = node.Children[i];
            if (child.Tag == "tr")
            {
                output.Add((child, inHeader));
            }
            else if (child.Tag == "thead")
            {
                CollectTableRowNodes(child, true, output);
            }
            else if (child.Tag is "tbody" or "tfoot")
            {
                CollectTableRowNodes(child, false, output);
            }
        }
    }

    private static ImmutableArray<RichTextRun> CollectInlineRuns(
        List<HtmlNode> nodes,
        RichTextMarks marks,
        string? linkUrl,
        string? fg,
        string? bg)
    {
        var list = new List<RichTextRun>();
        for (int i = 0; i < nodes.Count; i++)
        {
            CollectInlineNode(nodes[i], list, marks, linkUrl, fg, bg);
        }
        return RichTextRun.Normalize(list);
    }

    private static void CollectInlineNode(
        HtmlNode node,
        List<RichTextRun> list,
        RichTextMarks marks,
        string? linkUrl,
        string? fg,
        string? bg)
    {
        if (node.Tag is null)
        {
            if (!string.IsNullOrEmpty(node.Text))
            {
                list.Add(new RichTextRun(node.Text, marks, linkUrl, fg, bg));
            }
            return;
        }

        if (s_dropTags.Contains(node.Tag))
        {
            return;
        }

        if (node.Tag == "br")
        {
            list.Add(new RichTextRun("\n", marks, linkUrl, fg, bg));
            return;
        }

        var (nextMarks, nextLink, nextFg, nextBg) = ApplyInlineStyle(node, marks, linkUrl, fg, bg);
        for (int i = 0; i < node.Children.Count; i++)
        {
            CollectInlineNode(node.Children[i], list, nextMarks, nextLink, nextFg, nextBg);
        }
    }

    private static (RichTextMarks Marks, string? LinkUrl, string? TextColor, string? BackgroundColor) ApplyInlineStyle(
        HtmlNode node,
        RichTextMarks marks,
        string? linkUrl,
        string? fg,
        string? bg)
    {
        switch (node.Tag)
        {
            case "strong":
            case "b":
                marks |= RichTextMarks.Bold;
                break;
            case "em":
            case "i":
                marks |= RichTextMarks.Italic;
                break;
            case "u":
            case "ins":
                marks |= RichTextMarks.Underline;
                break;
            case "s":
            case "del":
            case "strike":
                marks |= RichTextMarks.Strikethrough;
                break;
            case "code":
            case "kbd":
            case "samp":
                marks |= RichTextMarks.InlineCode;
                break;
            case "mark":
                marks |= RichTextMarks.Highlight;
                break;
            case "sup":
                marks = (marks & ~RichTextMarks.Subscript) | RichTextMarks.Superscript;
                break;
            case "sub":
                marks = (marks & ~RichTextMarks.Superscript) | RichTextMarks.Subscript;
                break;
            case "a":
            {
                string? href = node.Attr("href");
                if (!string.IsNullOrWhiteSpace(href) && IsSafeUrl(href))
                {
                    linkUrl = href.Trim();
                }
                break;
            }
        }

        string? style = node.Attr("style");
        if (!string.IsNullOrWhiteSpace(style))
        {
            string[] decls = style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int i = 0; i < decls.Length; i++)
            {
                int colon = decls[i].IndexOf(':');
                if (colon <= 0) continue;
                string prop = decls[i].Substring(0, colon).Trim().ToLowerInvariant();
                string val = decls[i].Substring(colon + 1).Trim();
                switch (prop)
                {
                    case "font-weight" when val.Equals("bold", StringComparison.OrdinalIgnoreCase)
                                         || (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int w) && w >= 600):
                        marks |= RichTextMarks.Bold;
                        break;
                    case "font-style" when val.Equals("italic", StringComparison.OrdinalIgnoreCase) || val.Equals("oblique", StringComparison.OrdinalIgnoreCase):
                        marks |= RichTextMarks.Italic;
                        break;
                    case "text-decoration":
                    case "text-decoration-line":
                        if (val.Contains("underline", StringComparison.OrdinalIgnoreCase)) marks |= RichTextMarks.Underline;
                        if (val.Contains("line-through", StringComparison.OrdinalIgnoreCase)) marks |= RichTextMarks.Strikethrough;
                        break;
                    case "color" when !string.IsNullOrWhiteSpace(val):
                        fg = val;
                        break;
                    case "background-color" when !string.IsNullOrWhiteSpace(val):
                        bg = val;
                        break;
                }
            }
        }

        return (marks, linkUrl, fg, bg);
    }

    private static RichTextAlignment ParseAlignment(HtmlNode node)
    {
        string? align = node.Attr("align");
        if (string.Equals(align, "center", StringComparison.OrdinalIgnoreCase)) return RichTextAlignment.Center;
        if (string.Equals(align, "right", StringComparison.OrdinalIgnoreCase) || string.Equals(align, "end", StringComparison.OrdinalIgnoreCase)) return RichTextAlignment.End;

        string? style = node.Attr("style");
        if (!string.IsNullOrWhiteSpace(style))
        {
            if (style.Contains("text-align:center", StringComparison.OrdinalIgnoreCase) || style.Contains("text-align: center", StringComparison.OrdinalIgnoreCase))
            {
                return RichTextAlignment.Center;
            }
            if (style.Contains("text-align:right", StringComparison.OrdinalIgnoreCase) || style.Contains("text-align: right", StringComparison.OrdinalIgnoreCase) ||
                style.Contains("text-align:end", StringComparison.OrdinalIgnoreCase) || style.Contains("text-align: end", StringComparison.OrdinalIgnoreCase))
            {
                return RichTextAlignment.End;
            }
        }

        return RichTextAlignment.Start;
    }

    private static string? ExtractCodeLanguage(HtmlNode preNode)
    {
        string? lang = preNode.Attr("data-lang") ?? preNode.Attr("lang");
        if (!string.IsNullOrWhiteSpace(lang))
        {
            return lang.Trim();
        }

        string? fromClass = ExtractLanguageFromClass(preNode.Attr("class"));
        if (!string.IsNullOrWhiteSpace(fromClass))
        {
            return fromClass;
        }

        for (int i = 0; i < preNode.Children.Count; i++)
        {
            var child = preNode.Children[i];
            if (child.Tag == "code")
            {
                lang = child.Attr("data-lang") ?? ExtractLanguageFromClass(child.Attr("class"));
                if (!string.IsNullOrWhiteSpace(lang))
                {
                    return lang;
                }
            }
        }

        return null;
    }

    private static string? ExtractLanguageFromClass(string? classAttr)
    {
        if (string.IsNullOrWhiteSpace(classAttr))
        {
            return null;
        }

        string[] parts = classAttr.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("language-", StringComparison.OrdinalIgnoreCase) && parts[i].Length > 9)
            {
                return parts[i].Substring(9);
            }
            if (parts[i].StartsWith("lang-", StringComparison.OrdinalIgnoreCase) && parts[i].Length > 5)
            {
                return parts[i].Substring(5);
            }
        }
        return null;
    }

    private static string ExtractRawText(HtmlNode node)
    {
        var sb = new StringBuilder();
        AppendRawText(node, sb);
        return sb.ToString();
    }

    private static void AppendRawText(HtmlNode node, StringBuilder sb)
    {
        if (node.Tag is null)
        {
            sb.Append(node.Text);
            return;
        }
        if (node.Tag == "br")
        {
            sb.Append('\n');
            return;
        }
        for (int i = 0; i < node.Children.Count; i++)
        {
            AppendRawText(node.Children[i], sb);
        }
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Tolerant HTML Tokenizer
     * -------------------------------------------------------------------------------------------------------- */

    private static HtmlNode ParseHtml(string html)
    {
        var root = new HtmlNode("#root");
        var stack = new List<HtmlNode> { root };
        int i = 0;
        int n = html.Length;
        var text = new StringBuilder();

        void FlushText()
        {
            if (text.Length > 0)
            {
                stack[^1].Add(new HtmlNode(null, DecodeEntities(text.ToString())));
                text.Clear();
            }
        }

        while (i < n)
        {
            char c = html[i];
            if (c != '<' || i + 1 >= n)
            {
                text.Append(c);
                i++;
                continue;
            }

            char next = html[i + 1];
            if (next == '!' && i + 3 < n && string.CompareOrdinal(html, i, "<!--", 0, 4) == 0)
            {
                FlushText();
                int close = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                i = close < 0 ? n : close + 3;
                continue;
            }

            if (next is '!' or '?')
            {
                FlushText();
                int close = html.IndexOf('>', i + 2);
                i = close < 0 ? n : close + 1;
                continue;
            }

            if (next == '/')
            {
                int nameStart = i + 2;
                int nameEnd = nameStart;
                while (nameEnd < n && IsNameChar(html[nameEnd]))
                {
                    nameEnd++;
                }
                if (nameEnd == nameStart)
                {
                    text.Append(c);
                    i++;
                    continue;
                }
                FlushText();
                string name = html.Substring(nameStart, nameEnd - nameStart).ToLowerInvariant();
                int close = html.IndexOf('>', nameEnd);
                i = close < 0 ? n : close + 1;
                CloseElement(stack, name);
                continue;
            }

            if (!char.IsAsciiLetter(next))
            {
                text.Append(c);
                i++;
                continue;
            }

            FlushText();
            int start = i + 1;
            int end = start;
            while (end < n && IsNameChar(html[end]))
            {
                end++;
            }

            string tag = html.Substring(start, end - start).ToLowerInvariant();
            i = ParseAttributes(html, end, out var attrs, out bool selfClosing);
            OpenElement(stack, tag, attrs, selfClosing);

            if (s_rawTextTags.Contains(tag) && !selfClosing)
            {
                int closeAt = html.IndexOf("</" + tag, i, StringComparison.OrdinalIgnoreCase);
                string raw = closeAt < 0 ? html.Substring(i) : html.Substring(i, closeAt - i);
                if (raw.Length > 0)
                {
                    stack[^1].Add(new HtmlNode(null, DecodeEntities(raw)));
                }
                i = closeAt < 0 ? n : closeAt;
            }
        }

        FlushText();
        return root;
    }

    private static bool IsNameChar(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or ':' or '_';

    private static int ParseAttributes(string html, int i, out Dictionary<string, string>? attrs, out bool selfClosing)
    {
        attrs = null;
        selfClosing = false;
        int n = html.Length;

        while (i < n)
        {
            char c = html[i];
            if (c == '>')
            {
                return i + 1;
            }
            if (c == '/' && i + 1 < n && html[i + 1] == '>')
            {
                selfClosing = true;
                return i + 2;
            }
            if (char.IsWhiteSpace(c) || c == '/')
            {
                i++;
                continue;
            }

            int nameStart = i;
            while (i < n && !char.IsWhiteSpace(html[i]) && html[i] is not ('=' or '>' or '/'))
            {
                i++;
            }
            string name = html.Substring(nameStart, i - nameStart).ToLowerInvariant();

            while (i < n && char.IsWhiteSpace(html[i]))
            {
                i++;
            }

            string value = string.Empty;
            if (i < n && html[i] == '=')
            {
                i++;
                while (i < n && char.IsWhiteSpace(html[i]))
                {
                    i++;
                }
                if (i < n && html[i] is '"' or '\'')
                {
                    char quote = html[i];
                    int close = html.IndexOf(quote, i + 1);
                    value = close < 0 ? html.Substring(i + 1) : html.Substring(i + 1, close - i - 1);
                    i = close < 0 ? n : close + 1;
                }
                else
                {
                    int valStart = i;
                    while (i < n && !char.IsWhiteSpace(html[i]) && html[i] != '>')
                    {
                        i++;
                    }
                    value = html.Substring(valStart, i - valStart);
                }
                value = DecodeEntities(value);
            }

            (attrs ??= new Dictionary<string, string>(StringComparer.Ordinal))[name] = value;
        }

        return n;
    }

    private static void OpenElement(List<HtmlNode> stack, string tag, Dictionary<string, string>? attrs, bool selfClosing)
    {
        if (s_closesParagraph.Contains(tag))
        {
            CloseOpen(stack, "p", null);
        }
        if (tag == "li")
        {
            CloseOpen(stack, "li", ["ul", "ol"]);
        }
        if (tag is "td" or "th")
        {
            CloseOpen(stack, "td", ["tr", "table"]);
            CloseOpen(stack, "th", ["tr", "table"]);
        }
        if (tag == "tr")
        {
            CloseOpen(stack, "tr", ["table", "thead", "tbody", "tfoot"]);
        }

        var node = new HtmlNode(tag) { Attrs = attrs };
        stack[^1].Add(node);
        if (!selfClosing && !s_voidTags.Contains(tag))
        {
            stack.Add(node);
        }
    }

    private static void CloseOpen(List<HtmlNode> stack, string tag, string[]? stopAt)
    {
        for (int i = stack.Count - 1; i > 0; i--)
        {
            string? open = stack[i].Tag;
            if (open == tag)
            {
                stack.RemoveRange(i, stack.Count - i);
                return;
            }
            if (stopAt is not null && Array.IndexOf(stopAt, open) >= 0)
            {
                return;
            }
        }
    }

    private static void CloseElement(List<HtmlNode> stack, string tag)
    {
        for (int i = stack.Count - 1; i > 0; i--)
        {
            if (stack[i].Tag == tag)
            {
                stack.RemoveRange(i, stack.Count - i);
                return;
            }
        }
    }

    private static bool TryDecodeEntity(string entity, out string decoded)
    {
        if (entity.Length > 1 && entity[0] == '#')
        {
            int codePoint;
            bool parsed = entity[1] is 'x' or 'X'
                ? int.TryParse(entity.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out codePoint)
                : int.TryParse(entity.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out codePoint);
            if (parsed && codePoint > 0 && codePoint <= 0x10FFFF && !(codePoint >= 0xD800 && codePoint <= 0xDFFF))
            {
                decoded = char.ConvertFromUtf32(codePoint);
                return true;
            }
        }
        else if (s_entities.TryGetValue(entity, out string? named))
        {
            decoded = named;
            return true;
        }

        decoded = string.Empty;
        return false;
    }
}
