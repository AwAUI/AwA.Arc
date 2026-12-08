using System;
using System.Globalization;
using AwA.Arc;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditor
{
    private readonly record struct SlashCommandItem(string Id, string Label, string Description, SvgDocument Icon);

    private static readonly SlashCommandItem[] s_slashCommands =
    [
        new("p", "Paragraph", "Plain text block", ArcIcons.Pilcrow),
        new("h1", "Heading 1", "Large section heading", ArcIcons.Heading1),
        new("h2", "Heading 2", "Medium section heading", ArcIcons.Heading2),
        new("h3", "Heading 3", "Small subsection heading", ArcIcons.Heading3),
        new("bullet", "Bullet List", "Unordered bulleted list", ArcIcons.List),
        new("ordered", "Numbered List", "Sequential ordered list", ArcIcons.ListOrdered),
        new("task", "Task List", "Checkable to-do item", ArcIcons.ListTodo),
        new("quote", "Blockquote", "Indented callout quote", ArcIcons.Quote),
        new("code", "Code Block", "Syntax-highlighted code", ArcIcons.SquareCode),
        new("table", "Table", "Editable 3×3 data table", ArcIcons.Table),
        new("hr", "Divider", "Horizontal separator line", ArcIcons.Minus),
    ];

    private Node BuildToolbar(int activeIdx)
    {
        var activeKind = _engine.GetActiveBlockKind();
        var activeMarks = _engine.GetActiveMarks();
        bool hasLink = !string.IsNullOrEmpty(_engine.GetActiveLinkUrl());

        var row = new NodeList();

        // Block style selector button + dropdown
        var styleTrigger = new UIButton
        {
            Class = "arc-rte-toolbar-btn inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => _showBlockMenu.Value = !_showBlockMenu.Peek(),
            Children =
            [
                new UIText(BlockKindLabel(activeKind)) { Class = "min-w-[68px] text-left" },
                ArcRichTextParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted pointer-events-none"),
            ],
        };
        styleTrigger.Attributes["type"] = "button";
        styleTrigger.Attributes["aria-label"] = "Block style";
        row.Add(styleTrigger);

        row.Add(BuildToolbarDivider());

        // Inline marks
        row.Add(ToolbarIconButton(ArcIcons.Bold, "Bold (Ctrl+B)", (activeMarks & RichTextMarks.Bold) != 0, false, () => ApplyInlineMark(RichTextMarks.Bold)));
        row.Add(ToolbarIconButton(ArcIcons.Italic, "Italic (Ctrl+I)", (activeMarks & RichTextMarks.Italic) != 0, false, () => ApplyInlineMark(RichTextMarks.Italic)));
        row.Add(ToolbarIconButton(ArcIcons.Underline, "Underline (Ctrl+U)", (activeMarks & RichTextMarks.Underline) != 0, false, () => ApplyInlineMark(RichTextMarks.Underline)));
        row.Add(ToolbarIconButton(ArcIcons.Strikethrough, "Strikethrough", (activeMarks & RichTextMarks.Strikethrough) != 0, false, () => ApplyInlineMark(RichTextMarks.Strikethrough)));
        row.Add(ToolbarIconButton(ArcIcons.Code, "Inline Code", (activeMarks & RichTextMarks.InlineCode) != 0, false, () => ApplyInlineMark(RichTextMarks.InlineCode)));
        row.Add(ToolbarIconButton(ArcIcons.Highlighter, "Highlight", (activeMarks & RichTextMarks.Highlight) != 0, false, () => ApplyInlineMark(RichTextMarks.Highlight)));
        row.Add(ToolbarIconButton(ArcIcons.Link, "Link (Ctrl+K)", hasLink || _showLinkBar.Value, false, ToggleLinkBar));
        row.Add(ToolbarIconButton(ArcIcons.Eraser, "Clear Formatting", false, false, () =>
        {
            SyncActiveInputSelectionToEngine(activeIdx);
            _engine.ClearFormatting();
            BumpVersion();
        }));

        row.Add(BuildToolbarDivider());

        // Lists & structural blocks
        row.Add(ToolbarIconButton(ArcIcons.List, "Bullet List", activeKind == RichTextBlockKind.BulletListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.BulletListItem)));
        row.Add(ToolbarIconButton(ArcIcons.ListOrdered, "Ordered List", activeKind == RichTextBlockKind.OrderedListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.OrderedListItem)));
        row.Add(ToolbarIconButton(ArcIcons.ListTodo, "Task List", activeKind == RichTextBlockKind.TaskListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.TaskListItem)));
        row.Add(ToolbarIconButton(ArcIcons.Quote, "Blockquote", activeKind == RichTextBlockKind.BlockQuote, false, () => _engine.ToggleBlockKind(RichTextBlockKind.BlockQuote)));
        row.Add(ToolbarIconButton(ArcIcons.SquareCode, "Insert Code Block", activeKind == RichTextBlockKind.CodeBlock, false, () =>
        {
            int idx = _engine.InsertCodeBlock("csharp", "// Code");
            if (idx >= 0 && idx < _engine.Blocks.Length)
            {
                _editingCodeBlockIds.Add(_engine.Blocks[idx].Id);
                _activeBlockIndex.Value = idx;
                BumpVersion();
            }
        }));
        row.Add(ToolbarIconButton(ArcIcons.Table, "Insert Table", activeKind == RichTextBlockKind.Table, false, () => _engine.InsertTable(3, 3)));
        row.Add(ToolbarIconButton(ArcIcons.Minus, "Insert Divider", false, false, () => _engine.InsertHorizontalRule()));

        row.Add(BuildToolbarDivider());

        // History & Find
        row.Add(ToolbarIconButton(ArcIcons.Undo2, "Undo (Ctrl+Z)", false, !_engine.CanUndo, () => _engine.Undo()));
        row.Add(ToolbarIconButton(ArcIcons.Redo2, "Redo (Ctrl+Y)", false, !_engine.CanRedo, () => _engine.Redo()));
        row.Add(ToolbarIconButton(ArcIcons.Search, "Find & Replace (Ctrl+F)", _showFindBar.Value, false, ToggleFindBar));

        var toolbarItems = new NodeList(2);
        var mainBar = new Div
        {
            Class = "flex flex-wrap items-center gap-1 px-2.5 py-2",
            Children = row,
        };
        toolbarItems.Add(mainBar);

        if (_showBlockMenu.Value)
        {
            toolbarItems.Add(BuildBlockStyleDrawer(activeKind));
        }

        var container = new Div
        {
            Class = "flex flex-col border-b border-border bg-surface-muted/40",
            Children = toolbarItems,
        };
        container.Attributes["data-slot"] = "arc-rte-toolbar";
        container.Attributes["role"] = "toolbar";
        container.Attributes["aria-label"] = "Formatting options";
        return container;
    }

    private Node BuildBlockStyleDrawer(RichTextBlockKind activeKind)
    {
        var options = new (RichTextBlockKind Kind, string Label, SvgDocument Icon)[]
        {
            (RichTextBlockKind.Paragraph, "Paragraph", ArcIcons.Pilcrow),
            (RichTextBlockKind.Heading1, "Heading 1", ArcIcons.Heading1),
            (RichTextBlockKind.Heading2, "Heading 2", ArcIcons.Heading2),
            (RichTextBlockKind.Heading3, "Heading 3", ArcIcons.Heading3),
            (RichTextBlockKind.BlockQuote, "Blockquote", ArcIcons.Quote),
            (RichTextBlockKind.BulletListItem, "Bullet List", ArcIcons.List),
            (RichTextBlockKind.OrderedListItem, "Ordered List", ArcIcons.ListOrdered),
            (RichTextBlockKind.TaskListItem, "Task List", ArcIcons.ListTodo),
            (RichTextBlockKind.CodeBlock, "Code Block", ArcIcons.SquareCode),
        };

        var chips = new NodeList(options.Length);
        for (int i = 0; i < options.Length; i++)
        {
            var opt = options[i];
            bool selected = opt.Kind == activeKind;
            var btn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-control px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                    selected
                        ? "bg-accent-subtle text-accent"
                        : "text-secondary hover:bg-surface hover:text-foreground"),
                OnClick = _ =>
                {
                    _showBlockMenu.Value = false;
                    _engine.SetBlockKind(opt.Kind);
                    BumpVersion();
                },
                Children =
                [
                    ArcRichTextParts.Glyph(opt.Icon, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(opt.Label),
                ],
            };
            btn.Attributes["type"] = "button";
            chips.Add(btn);
        }

        var drawer = new Div
        {
            Class = "flex flex-wrap items-center gap-1 border-t border-border-subtle bg-surface px-3 py-1.5",
            Children = chips,
        };
        drawer.Attributes["data-slot"] = "arc-rte-block-style-menu";
        return drawer;
    }

    private Node BuildLinkBar()
    {
        var input = new UIInput
        {
            Value = _linkInput.Value,
            Placeholder = "https://example.com",
            Class = "h-7 min-w-0 flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e => _linkInput.Value = e.Value ?? string.Empty,
            OnSubmit = _ => CommitLink(),
        };

        var applyBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => CommitLink(),
            Children = [new UIText("Apply")],
        };
        applyBtn.Attributes["type"] = "button";

        var removeBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _linkInput.Value = string.Empty;
                CommitLink();
            },
            Children = [new UIText("Unlink")],
        };
        removeBtn.Attributes["type"] = "button";

        var closeBtn = ToolbarIconButton(ArcIcons.X, "Close link bar", false, false, () => _showLinkBar.Value = false);

        var bar = new Div
        {
            Class = "flex items-center gap-2 border-b border-border bg-surface-muted/30 px-3 py-2",
            Children =
            [
                ArcRichTextParts.Glyph(ArcIcons.Link, "size-3.5 text-muted shrink-0 pointer-events-none"),
                input,
                applyBtn,
                removeBtn,
                closeBtn,
            ],
        };
        bar.Attributes["data-slot"] = "arc-rte-link-bar";
        return bar;
    }

    private Node BuildFindBar(bool readOnly)
    {
        int matchCount = _engine.FindMatches.Count;
        int activeMatch = _engine.ActiveMatchIndex;
        string counterLabel = string.IsNullOrEmpty(_findQuery.Value)
            ? string.Empty
            : matchCount == 0
                ? "0 matches"
                : string.Create(CultureInfo.InvariantCulture, $"{activeMatch + 1} / {matchCount}");

        var findInput = new UIInput
        {
            Ref = _findInputRef,
            Value = _findQuery.Value,
            Placeholder = "Find in document...",
            Class = "h-7 min-w-[140px] flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e =>
            {
                string q = e.Value ?? string.Empty;
                _findQuery.Value = q;
                _engine.Find(q, _findMatchCase.Peek());
                BumpVersion();
            },
            OnSubmit = _ =>
            {
                _engine.NextMatch();
                BumpVersion();
            },
        };

        var caseBtn = new UIButton
        {
            Class = ArcRichTextParts.Cn(
                "inline-flex h-7 items-center justify-center rounded-control border px-2 text-xs font-mono font-medium cursor-pointer",
                _findMatchCase.Value
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ =>
            {
                bool next = !_findMatchCase.Peek();
                _findMatchCase.Value = next;
                _engine.Find(_findQuery.Peek(), next);
                BumpVersion();
            },
            Children = [new UIText("Aa")],
        };
        caseBtn.Attributes["type"] = "button";
        caseBtn.Attributes["aria-label"] = "Match case";

        var rowChildren = new NodeList(8)
        {
            ArcRichTextParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
            findInput,
            caseBtn,
            new UIText(counterLabel) { Class = "min-w-[54px] text-center text-[11px] tabular-nums text-muted" },
            ToolbarIconButton(ArcIcons.ChevronUp, "Previous match", false, matchCount == 0, () => { _engine.PreviousMatch(); BumpVersion(); }),
            ToolbarIconButton(ArcIcons.ChevronDown, "Next match", false, matchCount == 0, () => { _engine.NextMatch(); BumpVersion(); }),
            ToolbarIconButton(ArcIcons.X, "Close find bar", false, false, ToggleFindBar),
        };

        var rows = new NodeList(2)
        {
            new Div { Class = "flex items-center gap-1.5", Children = rowChildren },
        };

        if (!readOnly)
        {
            var replaceInput = new UIInput
            {
                Value = _replaceText.Value,
                Placeholder = "Replace with...",
                Class = "h-7 min-w-[140px] flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                OnInput = e => _replaceText.Value = e.Value ?? string.Empty,
                OnSubmit = _ =>
                {
                    _engine.ReplaceCurrent(_replaceText.Peek());
                    BumpVersion();
                },
            };

            var replaceBtn = new UIButton
            {
                Disabled = matchCount == 0,
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
                OnClick = _ =>
                {
                    _engine.ReplaceCurrent(_replaceText.Peek());
                    BumpVersion();
                },
                Children = [new UIText("Replace")],
            };
            replaceBtn.Attributes["type"] = "button";

            var replaceAllBtn = new UIButton
            {
                Disabled = matchCount == 0,
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
                OnClick = _ =>
                {
                    _engine.ReplaceAll(_replaceText.Peek());
                    BumpVersion();
                },
                Children = [new UIText("Replace All")],
            };
            replaceAllBtn.Attributes["type"] = "button";

            rows.Add(new Div
            {
                Class = "flex items-center gap-1.5",
                Children =
                [
                    ArcRichTextParts.Glyph(ArcIcons.Replace, "size-3.5 text-muted shrink-0 pointer-events-none"),
                    replaceInput,
                    replaceBtn,
                    replaceAllBtn,
                ],
            });
        }

        var bar = new Div
        {
            Class = "flex flex-col gap-1.5 border-b border-border bg-surface-muted/35 px-3 py-2",
            Children = rows,
        };
        bar.Attributes["data-slot"] = "arc-rte-find-bar";
        return bar;
    }

    private Node BuildSlashCommandMenu(int blockIndex)
    {
        string filter = _slashFilter.Value.Trim();
        var items = new NodeList();

        for (int i = 0; i < s_slashCommands.Length; i++)
        {
            var cmd = s_slashCommands[i];
            if (filter.Length > 0 &&
                !cmd.Label.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !cmd.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var capturedId = cmd.Id;
            var btn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-control px-2.5 py-1.5 text-left hover:bg-surface-muted cursor-pointer transition-colors",
                OnClick = _ => ExecuteSlashCommand(capturedId, blockIndex),
                Children =
                [
                    ArcRichTextParts.Glyph(cmd.Icon, "size-4 text-secondary shrink-0 pointer-events-none"),
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(cmd.Label) { Class = "text-xs font-medium text-foreground" },
                            new UIText(cmd.Description) { Class = "text-[11px] text-muted" },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            items.Add(btn);
        }

        if (items.Count == 0)
        {
            items.Add(new UIText("No matching commands") { Class = "px-2.5 py-2 text-xs text-muted" });
        }

        var menu = new Div
        {
            Class = "mt-1.5 flex max-w-[280px] flex-col gap-0.5 rounded-panel border border-border bg-surface p-1.5 shadow-floating",
            Children = items,
        };
        menu.Attributes["data-slot"] = "arc-rte-slash-menu";
        return menu;
    }

    private Node BuildFloatingFormatBar(int blockIndex)
    {
        var activeMarks = _engine.GetActiveMarks();
        var bar = new Div
        {
            Class = "mb-1.5 inline-flex items-center gap-0.5 self-start rounded-control border border-border bg-surface px-1 py-0.5 shadow-raised",
            Children =
            [
                ToolbarIconButton(ArcIcons.Bold, "Bold", (activeMarks & RichTextMarks.Bold) != 0, false, () => ApplyInlineMark(RichTextMarks.Bold)),
                ToolbarIconButton(ArcIcons.Italic, "Italic", (activeMarks & RichTextMarks.Italic) != 0, false, () => ApplyInlineMark(RichTextMarks.Italic)),
                ToolbarIconButton(ArcIcons.Underline, "Underline", (activeMarks & RichTextMarks.Underline) != 0, false, () => ApplyInlineMark(RichTextMarks.Underline)),
                ToolbarIconButton(ArcIcons.Strikethrough, "Strike", (activeMarks & RichTextMarks.Strikethrough) != 0, false, () => ApplyInlineMark(RichTextMarks.Strikethrough)),
                ToolbarIconButton(ArcIcons.Code, "Code", (activeMarks & RichTextMarks.InlineCode) != 0, false, () => ApplyInlineMark(RichTextMarks.InlineCode)),
                ToolbarIconButton(ArcIcons.Highlighter, "Highlight", (activeMarks & RichTextMarks.Highlight) != 0, false, () => ApplyInlineMark(RichTextMarks.Highlight)),
                ToolbarIconButton(ArcIcons.Link, "Link", !string.IsNullOrEmpty(_engine.GetActiveLinkUrl()), false, ToggleLinkBar),
                BuildToolbarDivider(),
                ToolbarIconButton(ArcIcons.Plus, "Slash commands", _showSlashMenu.Value, false, () =>
                {
                    _showSlashMenu.Value = !_showSlashMenu.Peek();
                    _slashFilter.Value = string.Empty;
                }),
                ToolbarIconButton(ArcIcons.ArrowUp, "Move block up", false, blockIndex <= 0, () => _engine.MoveBlockUp(blockIndex)),
                ToolbarIconButton(ArcIcons.ArrowDown, "Move block down", false, blockIndex + 1 >= _engine.Blocks.Length, () => _engine.MoveBlockDown(blockIndex)),
                ToolbarIconButton(ArcIcons.Copy, "Duplicate block", false, false, () => _engine.DuplicateBlock(blockIndex)),
                ToolbarIconButton(ArcIcons.Trash2, "Delete block", false, false, () => _engine.DeleteBlock(blockIndex)),
            ],
        };
        bar.Attributes["data-slot"] = "arc-rte-floating-bar";
        return bar;
    }

    private Node BuildStatusBar(RichTextDocument doc, int activeIdx, bool readOnly)
    {
        int words = doc.WordCount;
        int chars = doc.CharacterCount;
        int blockCount = doc.BlockCount;
        var activeKind = doc.Blocks[Math.Clamp(activeIdx, 0, doc.Blocks.Length - 1)].Kind;

        string stats = string.Create(
            CultureInfo.InvariantCulture,
            $"{words} {(words == 1 ? "word" : "words")} · {chars} {(chars == 1 ? "char" : "chars")} · {blockCount} {(blockCount == 1 ? "block" : "blocks")}");

        var left = new Div
        {
            Class = "flex items-center gap-2 text-[11px] text-muted",
            Children =
            [
                new UIText(BlockKindLabel(activeKind)) { Class = "rounded-pill border border-border-subtle bg-surface px-2 py-0.5 font-medium text-secondary" },
                new UIText(readOnly ? "Read-only" : "Editing") { Class = "text-[11px] text-muted" },
            ],
        };

        var right = new UIText(stats) { Class = "text-[11px] tabular-nums text-muted" };

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border bg-surface-muted/30 px-3 py-1.5",
            Children = [left, right],
        };
        footer.Attributes["data-slot"] = "arc-rte-status-bar";
        return footer;
    }

    private static UIButton ToolbarIconButton(SvgDocument icon, string label, bool active, bool disabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = ArcRichTextParts.Cn(
                "arc-rte-toolbar-btn inline-flex size-7 items-center justify-center rounded-control outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-35 cursor-pointer",
                active
                    ? "bg-accent-subtle text-accent"
                    : "text-secondary hover:bg-surface hover:text-foreground"),
            OnClick = _ => onClick(),
            Children = [ArcRichTextParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["title"] = label;
        return btn;
    }

    private static Div BuildToolbarDivider() => new()
    {
        Class = "mx-1 h-4 w-px bg-border shrink-0",
    };
}
