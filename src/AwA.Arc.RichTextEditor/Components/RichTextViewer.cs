using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Lightweight, read-only renderer for <see cref="RichTextDocument"/> (or Markdown/HTML/JSON input).
/// Intentionally allocates <b>zero</b> editing infrastructure: no <see cref="RichTextEditorEngine"/>,
/// no <see cref="RichTextEditorSurface"/>, no <c>TextInputClient</c>, no caret blink timer, and no undo history.
/// </summary>
public sealed partial class RichTextViewer : Component
{
    private readonly Dictionary<string, Bitmap> _decodedImages = new(StringComparer.Ordinal);
    private string? _lastSourceKey;
    private RichTextDocument? _lastDocumentRef;
    private RichTextDocument _resolvedDocument = RichTextDocument.Empty;

    /// <summary>Structured document to render (takes precedence over <see cref="Markdown"/>, <see cref="Html"/>, and <see cref="Json"/>).</summary>
    public RichTextDocument? Document { get; set; }

    /// <summary>Optional Markdown input parsed into a <see cref="RichTextDocument"/> when <see cref="Document"/> is null.</summary>
    public string? Markdown { get; set; }

    /// <summary>Optional HTML input parsed into a <see cref="RichTextDocument"/> when <see cref="Document"/> and <see cref="Markdown"/> are null.</summary>
    public string? Html { get; set; }

    /// <summary>Optional JSON input parsed via <see cref="RichTextJsonConverter"/> when higher-precedence inputs are null.</summary>
    public string? Json { get; set; }

    /// <summary>Invoked when a link inside the document is clicked.</summary>
    public Action<string>? OnLinkClick { get; set; }

    /// <summary>Invoked when a code block copy button is clicked.</summary>
    public Action<string>? OnCodeCopy { get; set; }

    /// <summary>Shows a copy button in code block headers (default <c>true</c>).</summary>
    public bool ShowCodeCopyButton { get; set; } = true;

    /// <summary>Optional additional Tailwind classes merged onto the viewer root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently resolved read-only document snapshot.</summary>
    public RichTextDocument ResolvedDocument => ResolveDocument();

    protected override void OnUnmount()
    {
        foreach (var bmp in _decodedImages.Values)
        {
            bmp.Dispose();
        }
        _decodedImages.Clear();
    }

    protected override Node Build()
    {
        var doc = ResolveDocument();
        var tokens = ArcThemeManager.Tokens;
        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;

        var children = new NodeList(doc.Blocks.Length);
        var orderedCounters = new Dictionary<int, int>();

        for (int i = 0; i < doc.Blocks.Length; i++)
        {
            var block = doc.Blocks[i];
            if (block.Kind != RichTextBlockKind.OrderedListItem)
            {
                orderedCounters.Clear();
            }

            int orderedNum = 1;
            if (block.Kind == RichTextBlockKind.OrderedListItem)
            {
                int lvl = block.IndentLevel;
                var deeper = new List<int>();
                foreach (int key in orderedCounters.Keys)
                {
                    if (key > lvl) deeper.Add(key);
                }
                for (int d = 0; d < deeper.Count; d++) orderedCounters.Remove(deeper[d]);
                orderedNum = orderedCounters.TryGetValue(lvl, out int prev) ? prev + 1 : 1;
                orderedCounters[lvl] = orderedNum;
            }

            children.Add(BuildBlockNode(block, i, orderedNum, tokens, isDark));
        }

        var article = new Div
        {
            Children = children,
        };
        article.Attributes["role"] = "article";
        article.Attributes["aria-label"] = "Rich text document";
        article.Attributes["aria-readonly"] = "true";
        article.Attributes["data-readonly"] = "true";
        article.Attributes["data-block-count"] = doc.Blocks.Length.ToString(CultureInfo.InvariantCulture);

        return ArcRichTextParts.Style(
            article,
            "arc-rich-text-viewer",
            "flex w-full flex-col gap-2 text-foreground select-text",
            Class,
            Rest);
    }

    private RichTextDocument ResolveDocument()
    {
        if (Document is not null)
        {
            if (!ReferenceEquals(Document, _lastDocumentRef))
            {
                _lastDocumentRef = Document;
                _lastSourceKey = null;
                _resolvedDocument = Document;
            }
            return _resolvedDocument;
        }

        _lastDocumentRef = null;
        if (Markdown is not null)
        {
            string key = "md:" + Markdown;
            if (!string.Equals(key, _lastSourceKey, StringComparison.Ordinal))
            {
                _lastSourceKey = key;
                _resolvedDocument = RichTextMarkdownConverter.FromMarkdown(Markdown);
            }
            return _resolvedDocument;
        }

        if (Html is not null)
        {
            string key = "html:" + Html;
            if (!string.Equals(key, _lastSourceKey, StringComparison.Ordinal))
            {
                _lastSourceKey = key;
                _resolvedDocument = RichTextHtmlConverter.FromHtml(Html);
            }
            return _resolvedDocument;
        }

        if (Json is not null)
        {
            string key = "json:" + Json;
            if (!string.Equals(key, _lastSourceKey, StringComparison.Ordinal))
            {
                _lastSourceKey = key;
                _resolvedDocument = RichTextJsonConverter.TryFromJson(Json, out var parsed, out _)
                    ? parsed
                    : RichTextDocument.Empty;
            }
            return _resolvedDocument;
        }

        _lastSourceKey = null;
        _resolvedDocument = RichTextDocument.Empty;
        return _resolvedDocument;
    }

    private Node BuildBlockNode(
        RichTextBlock block,
        int index,
        int orderedNum,
        ArcDesignTokens tokens,
        bool isDark)
    {
        string key = string.IsNullOrEmpty(block.Id) ? "vb-" + index.ToString(CultureInfo.InvariantCulture) : block.Id;
        string alignClass = AlignmentClass(block.Alignment);
        string indentStyle = block.IndentLevel > 0
            ? FormattableString.Invariant($"margin-left: {block.IndentLevel * 24}px;")
            : string.Empty;

        switch (block.Kind)
        {
            case RichTextBlockKind.HorizontalRule:
            {
                var hr = new Div
                {
                    Key = key,
                    Role = Role.Separator,
                    Class = "my-2 h-px w-full bg-border",
                };
                hr.Attributes["data-slot"] = "arc-rtv-hr";
                hr.Attributes["data-block-kind"] = "horizontalRule";
                return hr;
            }

            case RichTextBlockKind.Heading1:
            case RichTextBlockKind.Heading2:
            case RichTextBlockKind.Heading3:
            {
                int level = block.Kind switch
                {
                    RichTextBlockKind.Heading1 => 1,
                    RichTextBlockKind.Heading2 => 2,
                    _ => 3,
                };
                string cls = level switch
                {
                    1 => "text-[28px] font-bold leading-[1.24] tracking-tight text-foreground mt-2",
                    2 => "text-[21px] font-semibold leading-[1.3] tracking-tight text-foreground mt-1.5",
                    _ => "text-[17px] font-semibold leading-[1.36] text-foreground mt-1",
                };
                var heading = new Div
                {
                    Key = key,
                    Role = Role.Heading,
                    Class = ArcRichTextParts.Cn("w-full flex flex-wrap items-baseline", cls, alignClass),
                    Style = indentStyle,
                    Children = BuildInlineNodes(block.Runs, tokens, isDark),
                };
                heading.Attributes["aria-level"] = level.ToString(CultureInfo.InvariantCulture);
                heading.Attributes["data-slot"] = "arc-rtv-heading";
                heading.Attributes["data-block-kind"] = block.Kind.ToString();
                heading.Attributes["data-align"] = block.Alignment.ToString().ToLowerInvariant();
                return heading;
            }

            case RichTextBlockKind.BlockQuote:
            {
                var quote = new Div
                {
                    Key = key,
                    Class = ArcRichTextParts.Cn(
                        "w-full rounded-r-control border-l-[3px] border-accent bg-surface-muted/50 px-4 py-1.5 text-[15px] italic leading-[1.6] text-secondary flex flex-wrap items-baseline",
                        alignClass),
                    Style = indentStyle,
                    Children = BuildInlineNodes(block.Runs, tokens, isDark),
                };
                quote.Attributes["data-slot"] = "arc-rtv-blockquote";
                quote.Attributes["data-block-kind"] = "blockQuote";
                quote.Attributes["data-align"] = block.Alignment.ToString().ToLowerInvariant();
                return quote;
            }

            case RichTextBlockKind.BulletListItem:
            {
                int bulletStyle = block.IndentLevel % 3;
                string glyph = bulletStyle switch { 0 => "•", 1 => "◦", _ => "▪" };
                var row = new Div
                {
                    Key = key,
                    Role = Role.ListItem,
                    Class = "flex w-full items-start gap-2.5 text-[15px] leading-[1.6] text-foreground",
                    Style = indentStyle,
                    Children =
                    [
                        new Span(glyph) { Class = "w-4 shrink-0 select-none text-center text-secondary" },
                        new Div
                        {
                            Class = ArcRichTextParts.Cn("flex-1 min-w-0 flex flex-wrap items-baseline", alignClass),
                            Children = BuildInlineNodes(block.Runs, tokens, isDark),
                        },
                    ],
                };
                row.Attributes["data-slot"] = "arc-rtv-bullet-item";
                row.Attributes["data-block-kind"] = "bulletListItem";
                return row;
            }

            case RichTextBlockKind.OrderedListItem:
            {
                var row = new Div
                {
                    Key = key,
                    Role = Role.ListItem,
                    Class = "flex w-full items-start gap-2.5 text-[15px] leading-[1.6] text-foreground",
                    Style = indentStyle,
                    Children =
                    [
                        new Span(orderedNum.ToString(CultureInfo.InvariantCulture) + ".")
                        {
                            Class = "w-6 shrink-0 select-none text-right text-sm font-medium text-secondary",
                        },
                        new Div
                        {
                            Class = ArcRichTextParts.Cn("flex-1 min-w-0 flex flex-wrap items-baseline", alignClass),
                            Children = BuildInlineNodes(block.Runs, tokens, isDark),
                        },
                    ],
                };
                row.Attributes["data-slot"] = "arc-rtv-ordered-item";
                row.Attributes["data-block-kind"] = "orderedListItem";
                row.Attributes["data-order"] = orderedNum.ToString(CultureInfo.InvariantCulture);
                return row;
            }

            case RichTextBlockKind.TaskListItem:
            {
                var checkBox = new Span
                {
                    Class = ArcRichTextParts.Cn(
                        "mt-1 inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border",
                        block.IsChecked
                            ? "border-accent bg-accent text-accent-foreground"
                            : "border-border-strong bg-surface"),
                    Children = block.IsChecked
                        ? [ArcRichTextParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                        : [],
                };
                checkBox.Attributes["aria-hidden"] = "true";

                var textWrap = new Div
                {
                    Class = ArcRichTextParts.Cn(
                        "flex-1 min-w-0 flex flex-wrap items-baseline",
                        block.IsChecked ? "line-through text-muted" : "text-foreground",
                        alignClass),
                    Children = BuildInlineNodes(block.Runs, tokens, isDark),
                };

                var row = new Div
                {
                    Key = key,
                    Role = Role.ListItem,
                    Class = "flex w-full items-start gap-2.5 text-[15px] leading-[1.6]",
                    Style = indentStyle,
                    Children = [checkBox, textWrap],
                };
                row.Attributes["data-slot"] = "arc-rtv-task-item";
                row.Attributes["data-block-kind"] = "taskListItem";
                row.Attributes["data-checked"] = block.IsChecked ? "true" : "false";
                return row;
            }

            case RichTextBlockKind.CodeBlock:
                return BuildCodeBlockNode(block, key, tokens, isDark);

            case RichTextBlockKind.Table:
                return BuildTableNode(block, key, tokens, isDark);

            case RichTextBlockKind.Image:
                return BuildImageNode(block, key, tokens);

            default:
            {
                var p = new Div
                {
                    Key = key,
                    Class = ArcRichTextParts.Cn("w-full text-[15px] leading-[1.6] text-foreground flex flex-wrap items-baseline", alignClass),
                    Style = indentStyle,
                    Children = BuildInlineNodes(block.Runs, tokens, isDark),
                };
                p.Attributes["data-slot"] = "arc-rtv-paragraph";
                p.Attributes["data-block-kind"] = "paragraph";
                p.Attributes["data-align"] = block.Alignment.ToString().ToLowerInvariant();
                return p;
            }
        }
    }

    private Node BuildCodeBlockNode(RichTextBlock block, string key, ArcDesignTokens tokens, bool isDark)
    {
        if (!ArcHighlighting.IsEnabled)
        {
            ArcHighlighting.Enable();
        }

        string lang = string.IsNullOrWhiteSpace(block.Language) ? "plain text" : block.Language!;
        string code = block.PlainText;

        var headerChildren = new NodeList(2)
        {
            new Span(lang) { Class = "font-mono text-[11px] font-medium text-secondary" },
        };
        if (ShowCodeCopyButton)
        {
            var copyBtn = new UIButton
            {
                Class = "inline-flex h-6 items-center rounded-control border border-border-subtle bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    if (e.DefaultPrevented) return;
                    OnCodeCopy?.Invoke(code);
                    _ = TryWriteClipboardTextAsync(code);
                },
                Children = [new UIText("Copy")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = "Copy code";
            copyBtn.Attributes["data-slot"] = "arc-rtv-code-copy";
            headerChildren.Add(copyBtn);
        }

        var header = new Div
        {
            Class = "flex h-8 items-center justify-between border-b border-border-subtle px-3",
            Children = headerChildren,
        };

        var codeNodes = new NodeList();
        if (code.Length > 0 && !string.IsNullOrWhiteSpace(block.Language) && CodeBlockHighlighter.SupportsLanguage(block.Language))
        {
            try
            {
                using var session = CodeBlockHighlighter.CreateSession(block.Language);
                if (session is not null)
                {
                    var lineSpans = session.Update(code);
                    int lineStart = 0;
                    for (int li = 0; li < lineSpans.Count; li++)
                    {
                        int nl = code.IndexOf('\n', lineStart);
                        int lineEnd = nl >= 0 ? nl : code.Length;
                        var lineChildren = new NodeList();
                        var spans = lineSpans[li];
                        int pos = lineStart;
                        for (int si = 0; si < spans.Length; si++)
                        {
                            var sp = spans[si];
                            int s0 = Math.Clamp(lineStart + sp.Start, pos, lineEnd);
                            int s1 = Math.Clamp(s0 + sp.Length, s0, lineEnd);
                            if (s0 > pos)
                            {
                                lineChildren.Add(new Span(code.Substring(pos, s0 - pos)));
                            }
                            if (s1 > s0)
                            {
                                var color = SyntaxColorOf(sp.Kind, isDark, tokens);
                                string style = string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"color: {ToCssRgba(color)};");
                                if (sp.Kind == CodeBlockSyntaxKind.Comment) style += " font-style: italic;";
                                if (sp.Kind == CodeBlockSyntaxKind.Keyword) style += " font-weight: 500;";
                                lineChildren.Add(new Span(code.Substring(s0, s1 - s0)) { Style = style });
                            }
                            pos = s1;
                        }
                        if (pos < lineEnd)
                        {
                            lineChildren.Add(new Span(code.Substring(pos, lineEnd - pos)));
                        }
                        if (lineChildren.Count == 0)
                        {
                            lineChildren.Add(new Span(" "));
                        }
                        codeNodes.Add(new Div { Class = "whitespace-pre-wrap font-mono text-[13px] leading-[1.58]", Children = lineChildren });
                        lineStart = nl >= 0 ? nl + 1 : code.Length;
                    }
                }
            }
            catch
            {
                codeNodes = new NodeList();
            }
        }

        if (codeNodes.Count == 0)
        {
            codeNodes.Add(new Div
            {
                Class = "whitespace-pre-wrap font-mono text-[13px] leading-[1.58] text-foreground",
                Children = [new UIText(code)],
            });
        }

        var container = new Div
        {
            Key = key,
            Class = "w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted",
            Children =
            [
                header,
                new Div { Class = "flex flex-col px-3.5 py-2.5 overflow-x-auto", Children = codeNodes },
            ],
        };
        container.Attributes["data-slot"] = "arc-rtv-code-block";
        container.Attributes["data-block-kind"] = "codeBlock";
        container.Attributes["data-language"] = lang;
        return container;
    }

    private Node BuildTableNode(RichTextBlock block, string key, ArcDesignTokens tokens, bool isDark)
    {
        var rows = block.TableRows;
        var rowNodes = new NodeList(rows.Length);

        for (int r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            var cellNodes = new NodeList(row.Cells.Length);
            for (int c = 0; c < row.Cells.Length; c++)
            {
                var cell = row.Cells[c];
                string alignClass = AlignmentClass(cell.Alignment);
                var cellEl = new Div
                {
                    Key = "c-" + c.ToString(CultureInfo.InvariantCulture),
                    Class = ArcRichTextParts.Cn(
                        "flex-1 min-w-0 px-2.5 py-1.5 text-[13.5px] leading-[1.45] flex flex-wrap items-baseline",
                        c > 0 ? "border-l border-border" : null,
                        row.IsHeader ? "font-semibold bg-surface-muted/80" : "font-normal bg-surface",
                        alignClass),
                    Children = BuildInlineNodes(cell.Runs, tokens, isDark),
                };
                cellEl.Attributes["role"] = row.IsHeader ? "columnheader" : "cell";
                cellEl.Attributes["data-slot"] = "arc-rtv-table-cell";
                cellEl.Attributes["data-align"] = cell.Alignment.ToString().ToLowerInvariant();
                cellNodes.Add(cellEl);
            }

            var rowEl = new Div
            {
                Key = "r-" + r.ToString(CultureInfo.InvariantCulture),
                Role = Role.Row,
                Class = ArcRichTextParts.Cn("flex w-full items-stretch", r > 0 ? "border-t border-border" : null),
                Children = cellNodes,
            };
            rowEl.Attributes["data-slot"] = "arc-rtv-table-row";
            if (row.IsHeader) rowEl.Attributes["data-header"] = "true";
            rowNodes.Add(rowEl);
        }

        var table = new Div
        {
            Key = key,
            Class = "w-full overflow-hidden rounded-panel border border-border bg-surface",
            Children = rowNodes,
        };
        table.Attributes["role"] = "table";
        table.Attributes["data-slot"] = "arc-rtv-table";
        table.Attributes["data-block-kind"] = "table";
        return table;
    }

    private Node BuildImageNode(RichTextBlock block, string key, ArcDesignTokens tokens)
    {
        var children = new NodeList(2);
        string src = block.ImageSrc ?? string.Empty;
        string alt = block.ImageAlt ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(src) && TryGetImageBitmap(src, out var bmp))
        {
            var captured = bmp;
            var imgSurface = new DrawingSurface
            {
                Class = "block w-full rounded-panel border border-border-subtle overflow-hidden",
                Measure = ctx =>
                {
                    float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 80f ? ctx.AvailableWidth : 460f;
                    float scale = MathF.Min(1f, MathF.Min(availW / Math.Max(1, captured.Width), 320f / Math.Max(1, captured.Height)));
                    return new Size(MathF.Max(80f, captured.Width * scale), MathF.Max(60f, captured.Height * scale));
                },
                Draw = ctx =>
                {
                    var rr = new RoundRect(ctx.ContentBox, 10f);
                    ctx.DrawingContext.Save();
                    ctx.DrawingContext.ClipRoundRect(rr);
                    ctx.DrawingContext.DrawImage(captured, ctx.ContentBox);
                    ctx.DrawingContext.Restore();
                    ctx.DrawingContext.StrokeRoundRect(rr, tokens.BorderSubtle, new Stroke(1f));
                },
            };
            imgSurface.Attributes["role"] = "img";
            imgSurface.Attributes["aria-label"] = string.IsNullOrWhiteSpace(alt) ? src : alt;
            imgSurface.Attributes["data-slot"] = "arc-rtv-image-surface";
            children.Add(imgSurface);
        }
        else
        {
            var placeholder = new Div
            {
                Class = "flex min-h-[120px] w-full max-w-[460px] items-center justify-center rounded-panel border border-border bg-surface-muted px-4 py-6 text-sm text-muted",
                Children = [new UIText(string.IsNullOrWhiteSpace(alt) ? (string.IsNullOrWhiteSpace(src) ? "Image" : src) : alt)],
            };
            placeholder.Attributes["role"] = "img";
            placeholder.Attributes["aria-label"] = string.IsNullOrWhiteSpace(alt) ? src : alt;
            placeholder.Attributes["data-slot"] = "arc-rtv-image-placeholder";
            children.Add(placeholder);
        }

        if (!string.IsNullOrWhiteSpace(alt))
        {
            children.Add(new UIText(alt) { Class = "text-xs text-muted mt-1" });
        }

        var wrap = new Div
        {
            Key = key,
            Class = "flex flex-col w-full",
            Children = children,
        };
        wrap.Attributes["data-slot"] = "arc-rtv-image";
        wrap.Attributes["data-block-kind"] = "image";
        if (!string.IsNullOrEmpty(src)) wrap.Attributes["data-image-src"] = src;
        return wrap;
    }

    private NodeList BuildInlineNodes(
        System.Collections.Immutable.ImmutableArray<RichTextRun> runs,
        ArcDesignTokens tokens,
        bool isDark)
    {
        if (runs.IsDefaultOrEmpty)
        {
            return new NodeList(1) { new Span("") };
        }

        var nodes = new NodeList(runs.Length);
        Color defaultHighlight = isDark
            ? Color.FromRgba(0x42, 0x32, 0x0B, 0xD8)
            : Color.FromRgba(0xFE, 0xF0, 0x8A, 0xB8);

        for (int i = 0; i < runs.Length; i++)
        {
            var run = runs[i];
            var marks = run.Marks;
            bool isBold = (marks & RichTextMarks.Bold) != 0;
            bool isItalic = (marks & RichTextMarks.Italic) != 0;
            bool isUnderline = (marks & RichTextMarks.Underline) != 0;
            bool isStrike = (marks & RichTextMarks.Strikethrough) != 0;
            bool isCode = (marks & RichTextMarks.InlineCode) != 0;
            bool isHighlight = (marks & RichTextMarks.Highlight) != 0 || !string.IsNullOrWhiteSpace(run.BackgroundColor);
            bool isSup = (marks & RichTextMarks.Superscript) != 0;
            bool isSub = (marks & RichTextMarks.Subscript) != 0;
            bool hasLink = !string.IsNullOrWhiteSpace(run.LinkUrl);

            string cls = ArcRichTextParts.Cn(
                isBold ? "font-bold" : null,
                isItalic ? "italic" : null,
                isCode ? "rounded-[5px] border border-border-subtle bg-surface-muted px-1.5 py-[1px] font-mono text-[0.88em]" : null,
                isHighlight ? "rounded-[4px] px-1 py-[1px]" : null);

            string style = string.Empty;
            if (isUnderline && isStrike) style += "text-decoration: underline line-through;";
            else if (isUnderline || hasLink) style += "text-decoration: underline;";
            else if (isStrike) style += "text-decoration: line-through;";

            if (isSup) style += " font-size: 0.74em; vertical-align: super;";
            else if (isSub) style += " font-size: 0.74em; vertical-align: sub;";

            if (!string.IsNullOrWhiteSpace(run.TextColor))
            {
                Color fg = ResolveTextColor(run.TextColor, isDark, tokens.Foreground);
                style += string.Create(CultureInfo.InvariantCulture, $" color: {ToCssRgba(fg)};");
            }
            else if (hasLink)
            {
                style += string.Create(CultureInfo.InvariantCulture, $" color: {ToCssRgba(tokens.AccentStrong)};");
            }

            if (isHighlight)
            {
                Color bg = ResolveBackgroundColor(run.BackgroundColor, isDark, defaultHighlight);
                style += string.Create(CultureInfo.InvariantCulture, $" background-color: {ToCssRgba(bg)};");
            }

            if (hasLink)
            {
                string url = run.LinkUrl!;
                var linkBtn = new UIButton
                {
                    Class = ArcRichTextParts.Cn(
                        "inline border-0 bg-transparent p-0 text-left cursor-pointer underline outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[2px]",
                        cls),
                    Style = style,
                    OnClick = e =>
                    {
                        if (e.DefaultPrevented) return;
                        OnLinkClick?.Invoke(url);
                    },
                    Children = [new UIText(run.Text)],
                };
                linkBtn.Attributes["type"] = "button";
                linkBtn.Attributes["role"] = "link";
                linkBtn.Attributes["data-slot"] = "arc-rtv-link";
                linkBtn.Attributes["data-link-url"] = url;
                nodes.Add(linkBtn);
            }
            else
            {
                var span = new Span(run.Text)
                {
                    Class = cls,
                    Style = style,
                };
                span.Attributes["data-slot"] = isHighlight ? "arc-rtv-highlight" : isCode ? "arc-rtv-inline-code" : "arc-rtv-run";
                if (marks != RichTextMarks.None)
                {
                    span.Attributes["data-marks"] = marks.ToString();
                }
                nodes.Add(span);
            }
        }

        return nodes;
    }

    private bool TryGetImageBitmap(string src, out Bitmap bitmap)
    {
        if (_decodedImages.TryGetValue(src, out bitmap!))
        {
            return true;
        }
        if (src.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            int comma = src.IndexOf(',');
            if (comma > 0 && src.AsSpan(0, comma).Contains(";base64", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(src[(comma + 1)..]);
                    var decoded = ImageDecoder.Decode(bytes);
                    if (decoded is not null)
                    {
                        _decodedImages[src] = decoded;
                        bitmap = decoded;
                        return true;
                    }
                }
                catch
                {
                    // Fallback to placeholder card
                }
            }
        }
        bitmap = null!;
        return false;
    }

    private System.Threading.Tasks.Task TryWriteClipboardTextAsync(string text)
    {
        try
        {
            if (Root?.Input.Clipboard is { } cb)
            {
                return cb.SetTextAsync(text);
            }
        }
        catch
        {
            // Headless environments may lack a clipboard backend
        }
        return System.Threading.Tasks.Task.CompletedTask;
    }

    private static string AlignmentClass(RichTextAlignment alignment) => alignment switch
    {
        RichTextAlignment.Center => "justify-center text-center",
        RichTextAlignment.End => "justify-end text-right",
        _ => "justify-start text-left",
    };

    private static Color SyntaxColorOf(CodeBlockSyntaxKind kind, bool isDark, ArcDesignTokens tokens) => kind switch
    {
        CodeBlockSyntaxKind.Comment => isDark ? Color.FromRgba(0x8B, 0x94, 0x9E, 0xFF) : Color.FromRgba(0x6E, 0x77, 0x81, 0xFF),
        CodeBlockSyntaxKind.String => isDark ? Color.FromRgba(0xA5, 0xD6, 0xFF, 0xFF) : Color.FromRgba(0x0A, 0x30, 0x69, 0xFF),
        CodeBlockSyntaxKind.Number => isDark ? Color.FromRgba(0x79, 0xC0, 0xFF, 0xFF) : Color.FromRgba(0x05, 0x50, 0xAE, 0xFF),
        CodeBlockSyntaxKind.Keyword => isDark ? Color.FromRgba(0xFF, 0x7B, 0x72, 0xFF) : Color.FromRgba(0xCF, 0x22, 0x2E, 0xFF),
        CodeBlockSyntaxKind.Type => isDark ? Color.FromRgba(0xFF, 0xA6, 0x57, 0xFF) : Color.FromRgba(0x95, 0x38, 0x00, 0xFF),
        CodeBlockSyntaxKind.Function => isDark ? Color.FromRgba(0xD2, 0xA8, 0xFF, 0xFF) : Color.FromRgba(0x82, 0x50, 0xDF, 0xFF),
        CodeBlockSyntaxKind.Property => isDark ? Color.FromRgba(0x79, 0xC0, 0xFF, 0xFF) : Color.FromRgba(0x05, 0x50, 0xAE, 0xFF),
        CodeBlockSyntaxKind.Tag => isDark ? Color.FromRgba(0x7E, 0xE7, 0x87, 0xFF) : Color.FromRgba(0x11, 0x63, 0x29, 0xFF),
        CodeBlockSyntaxKind.Punctuation => tokens.TextSecondary,
        CodeBlockSyntaxKind.Inserted => tokens.Success,
        CodeBlockSyntaxKind.Deleted => tokens.Danger,
        _ => tokens.Foreground,
    };

    private static readonly (string Name, string Hex, Color LightText, Color DarkText, Color LightBg, Color DarkBg)[] s_palette =
    [
        ("Default", "", Color.Transparent, Color.Transparent, Color.Transparent, Color.Transparent),
        ("Gray", "#71717a", Color.FromRgba(0x63, 0x67, 0x70, 0xFF), Color.FromRgba(0xA4, 0xAA, 0xB5, 0xFF), Color.FromRgba(0xF1, 0xF2, 0xF4, 0xFF), Color.FromRgba(0x2D, 0x31, 0x3A, 0xFF)),
        ("Red", "#dc2626", Color.FromRgba(0xC8, 0x2B, 0x2B, 0xFF), Color.FromRgba(0xF8, 0x71, 0x71, 0xFF), Color.FromRgba(0xFE, 0xE2, 0xE2, 0xFF), Color.FromRgba(0x45, 0x1A, 0x1A, 0xFF)),
        ("Orange", "#ea580c", Color.FromRgba(0xC2, 0x41, 0x0C, 0xFF), Color.FromRgba(0xFB, 0x92, 0x3C, 0xFF), Color.FromRgba(0xFF, 0xED, 0xD5, 0xFF), Color.FromRgba(0x43, 0x1E, 0x0C, 0xFF)),
        ("Yellow", "#ca8a04", Color.FromRgba(0xA1, 0x62, 0x07, 0xFF), Color.FromRgba(0xFA, 0xCC, 0x15, 0xFF), Color.FromRgba(0xFE, 0xF3, 0xC7, 0xFF), Color.FromRgba(0x42, 0x32, 0x0B, 0xFF)),
        ("Green", "#16a34a", Color.FromRgba(0x15, 0x80, 0x3D, 0xFF), Color.FromRgba(0x4A, 0xDE, 0x80, 0xFF), Color.FromRgba(0xDC, 0xFC, 0xE7, 0xFF), Color.FromRgba(0x14, 0x35, 0x22, 0xFF)),
        ("Blue", "#2563eb", Color.FromRgba(0x1D, 0x4E, 0xD8, 0xFF), Color.FromRgba(0x60, 0xA5, 0xFA, 0xFF), Color.FromRgba(0xDB, 0xEA, 0xFE, 0xFF), Color.FromRgba(0x17, 0x2A, 0x4A, 0xFF)),
        ("Purple", "#7c3aed", Color.FromRgba(0x6D, 0x28, 0xD9, 0xFF), Color.FromRgba(0xC0, 0x84, 0xFC, 0xFF), Color.FromRgba(0xF3, 0xE8, 0xFF, 0xFF), Color.FromRgba(0x31, 0x1C, 0x4E, 0xFF)),
    ];

    private static Color ResolveTextColor(string? spec, bool isDark, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(spec)) return fallback;
        string trimmed = spec.Trim();
        for (int i = 1; i < s_palette.Length; i++)
        {
            if (string.Equals(trimmed, s_palette[i].Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, s_palette[i].Hex, StringComparison.OrdinalIgnoreCase))
            {
                return isDark ? s_palette[i].DarkText : s_palette[i].LightText;
            }
        }
        return TryParseHexColor(trimmed, out var parsed) ? parsed : fallback;
    }

    private static Color ResolveBackgroundColor(string? spec, bool isDark, Color defaultHighlight)
    {
        if (string.IsNullOrWhiteSpace(spec)) return defaultHighlight;
        string trimmed = spec.Trim();
        for (int i = 1; i < s_palette.Length; i++)
        {
            if (string.Equals(trimmed, s_palette[i].Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, s_palette[i].Hex, StringComparison.OrdinalIgnoreCase))
            {
                return isDark ? s_palette[i].DarkBg : s_palette[i].LightBg;
            }
        }
        return TryParseHexColor(trimmed, out var parsed) ? parsed : defaultHighlight;
    }

    private static bool TryParseHexColor(string text, out Color color)
    {
        color = default;
        if (string.IsNullOrEmpty(text) || text[0] != '#') return false;
        ReadOnlySpan<char> hex = text.AsSpan(1);
        if (hex.Length == 6 &&
            byte.TryParse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
            byte.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
            byte.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
        {
            color = Color.FromRgba(r, g, b, 0xFF);
            return true;
        }
        if (hex.Length == 3 &&
            byte.TryParse(hex[..1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r3) &&
            byte.TryParse(hex[1..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g3) &&
            byte.TryParse(hex[2..3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b3))
        {
            color = Color.FromRgba((byte)(r3 * 17), (byte)(g3 * 17), (byte)(b3 * 17), 0xFF);
            return true;
        }
        return false;
    }

    private static string ToCssRgba(Color c)
    {
        byte r = (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return string.Create(CultureInfo.InvariantCulture, $"rgba({r}, {g}, {b}, {c.A:0.###})");
    }
}
