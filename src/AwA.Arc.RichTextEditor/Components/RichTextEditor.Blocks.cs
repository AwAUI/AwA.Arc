using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using AwA.Arc;
using AwAUI.Platform;
using AwAUI.UI;
using ArcCodeBlock = AwA.Arc.CodeBlock;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditor
{
    private static readonly string[] s_codeLanguages =
    [
        "csharp", "typescript", "javascript", "python", "rust", "json", "html", "css", "sql", "bash", "yaml", "markdown",
    ];

    private Node BuildCanvas(RichTextDocument doc, int activeIdx, bool readOnly)
    {
        var blockNodes = new NodeList(doc.Blocks.Length + 1);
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

            blockNodes.Add(BuildBlockItem(block, i, i == activeIdx, orderedNum, readOnly));
        }

        var canvas = new Div
        {
            Class = "flex min-h-[240px] flex-1 flex-col gap-1.5 overflow-y-auto px-5 py-4",
            Children = blockNodes,
        };
        canvas.Attributes["data-slot"] = "arc-rte-canvas";
        return canvas;
    }

    private Node BuildBlockItem(RichTextBlock block, int index, bool isActive, int orderedNumber, bool readOnly)
    {
        int indentPx = block.IndentLevel * 24;
        string indentStyle = indentPx > 0
            ? FormattableString.Invariant($"padding-left:{indentPx}px;")
            : string.Empty;

        Node contentNode = block.Kind switch
        {
            RichTextBlockKind.CodeBlock => BuildCodeBlockNode(block, index, readOnly),
            RichTextBlockKind.HorizontalRule => BuildDividerNode(index, isActive, readOnly),
            RichTextBlockKind.Table => BuildTableNode(block, index, isActive, readOnly),
            RichTextBlockKind.Image => BuildImageNode(block, index, isActive, readOnly),
            _ => BuildTextualBlockNode(block, index, isActive, orderedNumber, readOnly),
        };

        var wrapperChildren = new NodeList(3);
        if (isActive && !readOnly && block.IsTextual && block.Kind != RichTextBlockKind.CodeBlock)
        {
            wrapperChildren.Add(BuildFloatingFormatBar(index));
        }

        wrapperChildren.Add(contentNode);

        if (isActive && !readOnly && _showSlashMenu.Value)
        {
            wrapperChildren.Add(BuildSlashCommandMenu(index));
        }

        var wrapper = new Div
        {
            Key = block.Id,
            Class = ArcRichTextParts.Cn(
                "arc-rte-block flex flex-col rounded-control px-1.5 py-0.5",
                isActive && !readOnly ? "bg-surface-muted/35" : "hover:bg-surface-muted/20"),
            Style = indentStyle.Length > 0 ? indentStyle : null,
            OnClick = _ =>
            {
                if (!readOnly && _activeBlockIndex.Peek() != index)
                {
                    _activeBlockIndex.Value = index;
                    _engine.SetCaret(index, block.Length);
                    _showSlashMenu.Value = false;
                    BumpVersion();
                }
            },
            Children = wrapperChildren,
        };
        wrapper.Attributes["data-slot"] = "arc-rte-block";
        wrapper.Attributes["data-block-kind"] = block.Kind.ToString();
        return wrapper;
    }

    private Node BuildTextualBlockNode(RichTextBlock block, int index, bool isActive, int orderedNumber, bool readOnly)
    {
        string textClass = BlockTypographyClass(block.Kind, block.Alignment, block.IsChecked);

        Node bodyNode;
        if (isActive && !readOnly)
        {
            bodyNode = BuildEditableBlockBody(block, index, textClass);
        }
        else
        {
            bodyNode = BuildFormattedRunsNode(block, index, textClass);
        }

        switch (block.Kind)
        {
            case RichTextBlockKind.BlockQuote:
                return new Div
                {
                    Class = "border-l-[3px] border-accent/70 bg-surface-muted/40 py-1.5 pl-3.5 pr-2 rounded-r-control",
                    Children = [bodyNode],
                };

            case RichTextBlockKind.BulletListItem:
                return new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        new UIText("•") { Class = "mt-0.5 w-4 shrink-0 text-center text-sm font-bold text-secondary select-none" },
                        new Div { Class = "min-w-0 flex-1", Children = [bodyNode] },
                    ],
                };

            case RichTextBlockKind.OrderedListItem:
                return new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        new UIText(string.Create(CultureInfo.InvariantCulture, $"{orderedNumber}."))
                        {
                            Class = "mt-0.5 min-w-[20px] shrink-0 text-right text-sm font-medium tabular-nums text-secondary select-none",
                        },
                        new Div { Class = "min-w-0 flex-1", Children = [bodyNode] },
                    ],
                };

            case RichTextBlockKind.TaskListItem:
            {
                var checkbox = new UIButton
                {
                    Disabled = readOnly,
                    Class = ArcRichTextParts.Cn(
                        "mt-1 inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors cursor-pointer",
                        block.IsChecked
                            ? "border-accent bg-accent text-accent-foreground"
                            : "border-border-strong bg-surface hover:border-accent"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        _engine.ToggleTaskChecked(index);
                    },
                    Children = block.IsChecked
                        ? [ArcRichTextParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                        : [],
                };
                checkbox.Attributes["type"] = "button";
                checkbox.Attributes["role"] = "checkbox";
                checkbox.Attributes["aria-checked"] = block.IsChecked ? "true" : "false";
                checkbox.Attributes["aria-label"] = block.IsChecked ? "Mark task incomplete" : "Mark task complete";

                return new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        checkbox,
                        new Div { Class = "min-w-0 flex-1", Children = [bodyNode] },
                    ],
                };
            }

            default:
                return bodyNode;
        }
    }

    private Node BuildEditableBlockBody(RichTextBlock block, int index, string textClass)
    {
        string plain = block.PlainText;
        int lineCount = Math.Clamp(CountLines(plain), 1, 12);
        int rowHeight = block.Kind switch
        {
            RichTextBlockKind.Heading1 => 34,
            RichTextBlockKind.Heading2 => 28,
            RichTextBlockKind.Heading3 => 25,
            _ => 22,
        };

        var editor = new TextArea
        {
            Ref = _activeInputRef,
            Value = plain,
            Placeholder = block.Kind == RichTextBlockKind.Paragraph ? (Placeholder ?? string.Empty) : BlockKindLabel(block.Kind),
            Class = ArcRichTextParts.Cn(
                "w-full min-w-0 resize-none bg-transparent outline-none placeholder:text-muted/70",
                textClass),
            Style = FormattableString.Invariant($"min-height:{lineCount * rowHeight + 4}px;"),
            OnInput = e =>
            {
                string val = e.Value ?? string.Empty;
                _engine.SetBlockText(index, val);
                if (val.StartsWith('/'))
                {
                    _showSlashMenu.Value = true;
                    _slashFilter.Value = val.Substring(1);
                }
                else if (_showSlashMenu.Peek())
                {
                    _showSlashMenu.Value = false;
                    _slashFilter.Value = string.Empty;
                }
            },
            OnKeyDown = e => HandleBlockInputKeyDown(e, index, block),
        };

        bool hasRichFormatting = HasAnyInlineFormatting(block);
        if (!hasRichFormatting)
        {
            return editor;
        }

        // Show live formatted inline preview underneath when the active block contains styled runs/links.
        var preview = new Div
        {
            Class = "mt-1 rounded-control border border-border-subtle bg-surface/80 px-2.5 py-1",
            Children = [BuildFormattedRunsNode(block, index, textClass)],
        };
        preview.Attributes["data-slot"] = "arc-rte-live-preview";

        return new Div
        {
            Class = "flex flex-col",
            Children = [editor, preview],
        };
    }

    private void HandleBlockInputKeyDown(KeyEvent e, int index, RichTextBlock block)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool mod = e.HasPrimaryModifier || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (mod)
        {
            // Let HandleRootKeyDown process Ctrl/Cmd shortcuts.
            return;
        }

        if (e.Key == "Enter" && !shift && !e.IsRepeat)
        {
            e.PreventDefault();
            e.StopPropagation();
            if (_showSlashMenu.Peek())
            {
                _showSlashMenu.Value = false;
            }
            SyncActiveInputSelectionToEngine(index);
            _engine.SplitBlock();
            return;
        }

        if (e.Key == "Backspace" && !e.IsRepeat)
        {
            if (_activeInputRef.Current is InputElement input && input.SelectionStart == 0 && input.SelectionEnd == 0)
            {
                e.PreventDefault();
                e.StopPropagation();
                _engine.SetCaret(index, 0);
                _engine.Backspace();
            }
            return;
        }

        if (e.Key == "Tab")
        {
            e.PreventDefault();
            e.StopPropagation();
            _engine.SetCaret(index, block.Length);
            if (shift) _engine.Outdent();
            else _engine.Indent();
        }
    }

    private Node BuildCodeBlockNode(RichTextBlock block, int index, bool readOnly)
    {
        // Always ensure Monarch syntax highlighting is enabled when rendering code blocks.
        if (!ArcHighlighting.IsEnabled)
        {
            ArcHighlighting.Enable();
        }

        bool isEditingCode = !readOnly && _editingCodeBlockIds.Contains(block.Id);
        string currentLang = block.Language ?? string.Empty;

        var children = new NodeList(2);

        if (!readOnly)
        {
            var langButtons = new NodeList(s_codeLanguages.Length);
            for (int l = 0; l < s_codeLanguages.Length; l++)
            {
                string lang = s_codeLanguages[l];
                bool selected = string.Equals(currentLang, lang, StringComparison.OrdinalIgnoreCase);
                var pill = new UIButton
                {
                    Class = ArcRichTextParts.Cn(
                        "rounded-pill px-2 py-0.5 text-[11px] font-medium cursor-pointer transition-colors",
                        selected
                            ? "bg-accent text-accent-foreground"
                            : "text-secondary hover:bg-surface hover:text-foreground"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        _engine.SetCodeBlockLanguage(index, lang);
                        BumpVersion();
                    },
                    Children = [new UIText(lang)],
                };
                pill.Attributes["type"] = "button";
                langButtons.Add(pill);
            }

            var modeBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = e =>
                {
                    e.StopPropagation();
                    if (isEditingCode) _editingCodeBlockIds.Remove(block.Id);
                    else _editingCodeBlockIds.Add(block.Id);
                    BumpVersion();
                },
                Children =
                [
                    ArcRichTextParts.Glyph(isEditingCode ? ArcIcons.Eye : ArcIcons.Pencil, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(isEditingCode ? "Highlight" : "Edit Code"),
                ],
            };
            modeBtn.Attributes["type"] = "button";

            var deleteBtn = ToolbarIconButton(ArcIcons.Trash2, "Delete code block", false, false, () => _engine.DeleteBlock(index));

            var controlsBar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 rounded-t-panel border border-b-0 border-border bg-surface-muted/60 px-3 py-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1",
                        Children = langButtons,
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children = [modeBtn, deleteBtn],
                    },
                ],
            };
            controlsBar.Attributes["data-slot"] = "arc-rte-code-controls";
            children.Add(controlsBar);
        }

        if (isEditingCode)
        {
            string code = block.PlainText;
            int lines = Math.Clamp(CountLines(code), 3, 24);
            var codeEditor = new TextArea
            {
                Value = code,
                Placeholder = "Enter code...",
                Class = "w-full min-w-0 resize-none rounded-b-panel border border-border bg-surface-muted/40 p-3 font-mono text-[13px] leading-6 text-foreground placeholder:text-muted outline-none focus:border-accent",
                Style = FormattableString.Invariant($"min-height:{lines * 24 + 24}px;"),
                OnInput = e => _engine.SetBlockText(index, e.Value ?? string.Empty),
            };
            children.Add(codeEditor);
        }
        else
        {
            children.Add(new ArcCodeBlock
            {
                Code = block.PlainText,
                Language = string.IsNullOrWhiteSpace(block.Language) ? "plaintext" : block.Language,
                ShowLineNumbers = true,
                ShowCopyButton = true,
                OnCopy = OnCodeCopy,
                Class = readOnly ? null : "rounded-t-none",
            });
        }

        var container = new Div
        {
            Class = "my-1 flex flex-col",
            Children = children,
        };
        container.Attributes["data-slot"] = "arc-rte-code-block";
        return container;
    }

    private Node BuildDividerNode(int index, bool isActive, bool readOnly)
    {
        var line = new Div
        {
            Class = "my-2 h-px w-full bg-border",
        };

        if (!isActive || readOnly)
        {
            return line;
        }

        var delBtn = ToolbarIconButton(ArcIcons.Trash2, "Remove divider", false, false, () => _engine.DeleteBlock(index));
        return new Div
        {
            Class = "flex items-center gap-2 py-1",
            Children =
            [
                new Div { Class = "h-px flex-1 bg-border" },
                delBtn,
            ],
        };
    }

    private Node BuildImageNode(RichTextBlock block, int index, bool isActive, bool readOnly)
    {
        var children = new NodeList(3);
        if (!string.IsNullOrWhiteSpace(block.ImageSrc))
        {
            children.Add(new UIImage
            {
                Source = block.ImageSrc,
                Alt = string.IsNullOrEmpty(block.ImageAlt) ? "Embedded image" : block.ImageAlt,
                Class = "max-h-[360px] max-w-full rounded-control border border-border object-contain",
            });
        }
        if (!string.IsNullOrWhiteSpace(block.ImageAlt))
        {
            children.Add(new UIText(block.ImageAlt) { Class = "text-xs text-muted" });
        }
        if (isActive && !readOnly)
        {
            children.Add(ToolbarIconButton(ArcIcons.Trash2, "Remove image", false, false, () => _engine.DeleteBlock(index)));
        }

        return new Div
        {
            Class = "my-1.5 flex flex-col items-start gap-1.5",
            Children = children,
        };
    }

    private Node BuildTableNode(RichTextBlock block, int index, bool isActive, bool readOnly)
    {
        var rows = block.TableRows;
        var tableChildren = new NodeList(rows.Length);

        for (int r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            var cellNodes = new NodeList(row.Cells.Length);

            for (int c = 0; c < row.Cells.Length; c++)
            {
                var cell = row.Cells[c];
                int capturedRow = r;
                int capturedCol = c;
                string alignClass = AlignmentClass(cell.Alignment);

                Node cellContent = !readOnly
                    ? new UIInput
                    {
                        Value = cell.PlainText,
                        Placeholder = row.IsHeader ? "Header" : "",
                        Class = ArcRichTextParts.Cn(
                            "h-8 w-full min-w-[72px] bg-transparent px-2.5 text-xs outline-none placeholder:text-muted/60",
                            row.IsHeader ? "font-semibold text-foreground" : "text-foreground",
                            alignClass),
                        OnInput = e => _engine.SetTableCellText(index, capturedRow, capturedCol, e.Value ?? string.Empty),
                    }
                    : new UIText(string.IsNullOrEmpty(cell.PlainText) ? " " : cell.PlainText)
                    {
                        Class = ArcRichTextParts.Cn(
                            "block px-2.5 py-1.5 text-xs",
                            row.IsHeader ? "font-semibold text-foreground" : "text-foreground",
                            alignClass),
                    };

                cellNodes.Add(new Div
                {
                    Class = ArcRichTextParts.Cn(
                        "flex-1 min-w-[96px] border-r border-border last:border-r-0",
                        row.IsHeader ? "bg-surface-muted/70" : "bg-surface"),
                    Children = [cellContent],
                });
            }

            tableChildren.Add(new Div
            {
                Class = "flex w-full border-b border-border last:border-b-0",
                Children = cellNodes,
            });
        }

        var containerChildren = new NodeList(2);
        containerChildren.Add(new Div
        {
            Class = "overflow-x-auto rounded-control border border-border",
            Children = tableChildren,
        });

        if (isActive && !readOnly)
        {
            var addRowBtn = TableActionButton("+ Row", () => _engine.InsertTableRow(index));
            var delRowBtn = TableActionButton("- Row", () => _engine.DeleteTableRow(index, rows.Length - 1), rows.Length <= 1);
            var addColBtn = TableActionButton("+ Column", () => _engine.InsertTableColumn(index));
            var delColBtn = TableActionButton("- Column", () => _engine.DeleteTableColumn(index, rows[0].Cells.Length - 1), rows[0].Cells.Length <= 1);
            var delTableBtn = TableActionButton("Delete Table", () => _engine.DeleteBlock(index));

            containerChildren.Add(new Div
            {
                Class = "mt-1.5 flex flex-wrap items-center gap-1.5",
                Children = [addRowBtn, delRowBtn, addColBtn, delColBtn, delTableBtn],
            });
        }

        var wrapper = new Div
        {
            Class = "my-1.5 flex flex-col",
            Children = containerChildren,
        };
        wrapper.Attributes["data-slot"] = "arc-rte-table";
        return wrapper;
    }

    private static UIButton TableActionButton(string label, Action onClick, bool disabled = false)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = "inline-flex h-6 items-center rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 cursor-pointer",
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildFormattedRunsNode(RichTextBlock block, int blockIndex, string textClass)
    {
        if (block.Runs.IsDefaultOrEmpty)
        {
            string ph = block.Kind == RichTextBlockKind.Paragraph && blockIndex == 0
                ? (Placeholder ?? " ")
                : " ";
            return new UIText(ph)
            {
                Class = ArcRichTextParts.Cn(textClass, "text-muted/65"),
            };
        }

        // Gather any find matches belonging to this block
        List<(int Start, int End, bool IsActive)>? blockMatches = null;
        var allMatches = _engine.FindMatches;
        int activeMatchIdx = _engine.ActiveMatchIndex;
        for (int m = 0; m < allMatches.Count; m++)
        {
            if (allMatches[m].BlockIndex == blockIndex)
            {
                blockMatches ??= [];
                blockMatches.Add((allMatches[m].Start, allMatches[m].End, m == activeMatchIdx));
            }
        }

        var spans = new NodeList(block.Runs.Length);
        int cursor = 0;

        for (int i = 0; i < block.Runs.Length; i++)
        {
            var run = block.Runs[i];
            int runStart = cursor;
            int runEnd = cursor + run.Text.Length;
            cursor = runEnd;

            if (blockMatches is null)
            {
                spans.Add(BuildStyledSpan(run.Text, run, isFindMatch: false, isActiveFindMatch: false));
                continue;
            }

            int pos = runStart;
            for (int m = 0; m < blockMatches.Count; m++)
            {
                var (mStart, mEnd, mActive) = blockMatches[m];
                if (mEnd <= pos) continue;
                if (mStart >= runEnd) break;

                int overlapStart = Math.Max(pos, mStart);
                int overlapEnd = Math.Min(runEnd, mEnd);

                if (overlapStart > pos)
                {
                    string before = run.Text.Substring(pos - runStart, overlapStart - pos);
                    spans.Add(BuildStyledSpan(before, run, false, false));
                }

                string matched = run.Text.Substring(overlapStart - runStart, overlapEnd - overlapStart);
                spans.Add(BuildStyledSpan(matched, run, true, mActive));
                pos = overlapEnd;
            }

            if (pos < runEnd)
            {
                string tail = run.Text.Substring(pos - runStart, runEnd - pos);
                spans.Add(BuildStyledSpan(tail, run, false, false));
            }
        }

        return new UIText
        {
            Class = textClass,
            Children = spans,
        };
    }

    private static Span BuildStyledSpan(string text, RichTextRun run, bool isFindMatch, bool isActiveFindMatch)
    {
        var marks = run.Marks;
        string? classes = null;

        if ((marks & RichTextMarks.Bold) != 0) classes = ArcRichTextParts.Cn(classes, "font-bold");
        if ((marks & RichTextMarks.Italic) != 0) classes = ArcRichTextParts.Cn(classes, "italic");
        if ((marks & RichTextMarks.InlineCode) != 0) classes = ArcRichTextParts.Cn(classes, "arc-rte-inline-code");
        if ((marks & RichTextMarks.Highlight) != 0) classes = ArcRichTextParts.Cn(classes, "arc-rte-highlight");
        if (!string.IsNullOrWhiteSpace(run.LinkUrl)) classes = ArcRichTextParts.Cn(classes, "text-accent underline");
        if (isActiveFindMatch) classes = ArcRichTextParts.Cn(classes, "arc-rte-find-active");
        else if (isFindMatch) classes = ArcRichTextParts.Cn(classes, "arc-rte-find-match");

        string style = BuildRunInlineStyle(run);

        var span = new Span(text)
        {
            Class = classes ?? string.Empty,
            Style = style.Length > 0 ? style : null,
        };
        if (!string.IsNullOrWhiteSpace(run.LinkUrl))
        {
            span.Attributes["data-href"] = run.LinkUrl;
            span.Attributes["title"] = run.LinkUrl;
        }
        return span;
    }

    private static string BuildRunInlineStyle(RichTextRun run)
    {
        var marks = run.Marks;
        bool underline = (marks & RichTextMarks.Underline) != 0;
        bool strike = (marks & RichTextMarks.Strikethrough) != 0;
        bool sup = (marks & RichTextMarks.Superscript) != 0;
        bool sub = (marks & RichTextMarks.Subscript) != 0;
        bool hasFg = !string.IsNullOrWhiteSpace(run.TextColor);
        bool hasBg = !string.IsNullOrWhiteSpace(run.BackgroundColor);

        if (!underline && !strike && !sup && !sub && !hasFg && !hasBg)
        {
            return string.Empty;
        }

        var parts = new List<string>(4);
        if (underline && strike) parts.Add("text-decoration:underline line-through");
        else if (underline) parts.Add("text-decoration:underline");
        else if (strike) parts.Add("text-decoration:line-through");

        if (sup) parts.Add("font-size:0.75em;vertical-align:super");
        else if (sub) parts.Add("font-size:0.75em;vertical-align:sub");

        if (hasFg) parts.Add("color:" + run.TextColor);
        if (hasBg) parts.Add("background-color:" + run.BackgroundColor);

        return string.Join(';', parts) + ";";
    }

    private static string BlockTypographyClass(RichTextBlockKind kind, RichTextAlignment alignment, bool isCheckedTask)
    {
        string baseClass = kind switch
        {
            RichTextBlockKind.Heading1 => "text-2xl font-bold leading-tight tracking-tight text-foreground",
            RichTextBlockKind.Heading2 => "text-xl font-semibold leading-snug tracking-tight text-foreground",
            RichTextBlockKind.Heading3 => "text-base font-semibold leading-snug text-foreground",
            RichTextBlockKind.BlockQuote => "text-sm leading-6 italic text-secondary",
            RichTextBlockKind.TaskListItem when isCheckedTask => "text-sm leading-6 text-muted line-through",
            _ => "text-sm leading-6 text-foreground",
        };
        return ArcRichTextParts.Cn(baseClass, AlignmentClass(alignment));
    }

    private static string AlignmentClass(RichTextAlignment alignment) => alignment switch
    {
        RichTextAlignment.Center => "text-center",
        RichTextAlignment.End => "text-right",
        _ => "text-left",
    };

    private static bool HasAnyInlineFormatting(RichTextBlock block)
    {
        for (int i = 0; i < block.Runs.Length; i++)
        {
            var r = block.Runs[i];
            if (r.Marks != RichTextMarks.None ||
                !string.IsNullOrWhiteSpace(r.LinkUrl) ||
                !string.IsNullOrWhiteSpace(r.TextColor) ||
                !string.IsNullOrWhiteSpace(r.BackgroundColor))
            {
                return true;
            }
        }
        return false;
    }

    private static int CountLines(string text)
    {
        if (string.IsNullOrEmpty(text)) return 1;
        int count = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') count++;
        }
        return count;
    }
}
