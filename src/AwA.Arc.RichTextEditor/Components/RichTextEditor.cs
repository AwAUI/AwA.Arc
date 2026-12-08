using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Full-featured block-based Rich Text Editor component for AwAUI with formatting toolbar,
/// floating selection &amp; slash command affordances, keyboard shortcuts, find &amp; replace bar,
/// Monarch syntax-highlighted code blocks via <see cref="AwA.Arc.CodeBlock"/>, editable tables,
/// task lists, read-only mode, and live word/character status bar.
/// </summary>
public sealed partial class RichTextEditor : Component
{
    private readonly RichTextEditorEngine _engine = new();
    private readonly State<int> _version = new(0);
    private readonly State<int> _activeBlockIndex = new(0);
    private readonly State<bool> _showBlockMenu = new(false);
    private readonly State<bool> _showFindBar = new(false);
    private readonly State<bool> _showLinkBar = new(false);
    private readonly State<bool> _showSlashMenu = new(false);
    private readonly State<string> _findQuery = new(string.Empty);
    private readonly State<string> _replaceText = new(string.Empty);
    private readonly State<bool> _findMatchCase = new(false);
    private readonly State<string> _linkInput = new(string.Empty);
    private readonly State<string> _slashFilter = new(string.Empty);
    private readonly HashSet<string> _editingCodeBlockIds = new(StringComparer.Ordinal);
    private readonly Ref<Element> _activeInputRef = new();
    private readonly Ref<Element> _findInputRef = new();

    private bool _engineWired;
    private bool _suppressExternalEvent;
    private RichTextDocument? _lastAppliedDocument;
    private string? _lastAppliedMarkdown;

    /// <summary>Controlled or initial structured document.</summary>
    public RichTextDocument? Document { get; set; }

    /// <summary>Controlled or initial Markdown content (used when <see cref="Document"/> is null).</summary>
    public string? Markdown { get; set; }

    /// <summary>When true, disables all editing interactions and hides editing affordances.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Shows the top formatting toolbar (default true).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>Shows the bottom word/character/block count status bar (default true).</summary>
    public bool ShowStatusBar { get; set; } = true;

    /// <summary>Placeholder displayed in empty paragraphs.</summary>
    public string? Placeholder { get; set; } = "Type '/' for commands, or start writing...";

    /// <summary>Invoked whenever the document content changes.</summary>
    public Action<RichTextContentChangedEventArgs>? OnContentChanged { get; set; }

    /// <summary>Convenience callback invoked with serialized Markdown whenever content changes.</summary>
    public Action<string>? OnMarkdownChanged { get; set; }

    /// <summary>Invoked when a code block's copy button is clicked.</summary>
    public Action<string>? OnCodeCopy { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root editor shell.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Exposes the underlying headless editing engine for programmatic inspection and commands.</summary>
    public RichTextEditorEngine Engine => _engine;

    protected override void OnMount()
    {
        EnsureEngineWired();
        SyncExternalContent();
    }

    protected override void OnUnmount()
    {
        if (_engineWired)
        {
            _engine.DocumentChanged -= HandleEngineDocumentChanged;
            _engine.SelectionChanged -= HandleEngineSelectionChanged;
            _engineWired = false;
        }
        _editingCodeBlockIds.Clear();
    }

    protected override Node Build()
    {
        EnsureEngineWired();
        SyncExternalContent();

        // Subscribe to reactive state ticks
        _ = _version.Value;
        int activeIdx = Math.Clamp(_activeBlockIndex.Value, 0, _engine.Blocks.Length - 1);
        bool readOnly = ReadOnly;
        var doc = _engine.Document;

        var rootChildren = new NodeList(6);

        if (ShowToolbar && !readOnly)
        {
            rootChildren.Add(BuildToolbar(activeIdx));
        }

        if (_showLinkBar.Value && !readOnly)
        {
            rootChildren.Add(BuildLinkBar());
        }

        if (_showFindBar.Value)
        {
            rootChildren.Add(BuildFindBar(readOnly));
        }

        rootChildren.Add(BuildCanvas(doc, activeIdx, readOnly));

        if (ShowStatusBar)
        {
            rootChildren.Add(BuildStatusBar(doc, activeIdx, readOnly));
        }

        var shell = new Div
        {
            OnKeyDown = HandleRootKeyDown,
            Children = rootChildren,
        };
        shell.Attributes["role"] = "region";
        shell.Attributes["aria-label"] = "Rich text editor";
        shell.Attributes["data-readonly"] = readOnly ? "true" : "false";

        return ArcRichTextParts.Style(
            shell,
            "arc-rich-text-editor",
            "flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void EnsureEngineWired()
    {
        if (_engineWired)
        {
            return;
        }
        _engine.DocumentChanged += HandleEngineDocumentChanged;
        _engine.SelectionChanged += HandleEngineSelectionChanged;
        _engineWired = true;
    }

    private void SyncExternalContent()
    {
        if (Document is not null && !ReferenceEquals(Document, _lastAppliedDocument))
        {
            _lastAppliedDocument = Document;
            _suppressExternalEvent = true;
            try
            {
                _engine.LoadDocument(Document, recordHistory: false);
            }
            finally
            {
                _suppressExternalEvent = false;
            }
            _activeBlockIndex.Value = 0;
        }
        else if (Document is null && Markdown is not null && !string.Equals(Markdown, _lastAppliedMarkdown, StringComparison.Ordinal))
        {
            _lastAppliedMarkdown = Markdown;
            _suppressExternalEvent = true;
            try
            {
                _engine.LoadMarkdown(Markdown, recordHistory: false);
            }
            finally
            {
                _suppressExternalEvent = false;
            }
            _activeBlockIndex.Value = 0;
        }
    }

    private void HandleEngineDocumentChanged(RichTextContentChangedEventArgs args)
    {
        _lastAppliedDocument = args.Document;
        if (_lastAppliedMarkdown is not null)
        {
            _lastAppliedMarkdown = args.Markdown;
        }

        int targetBlock = Math.Clamp(_engine.Selection.Start.BlockIndex, 0, Math.Max(0, _engine.Blocks.Length - 1));
        _activeBlockIndex.Value = targetBlock;
        BumpVersion();

        if (!_suppressExternalEvent)
        {
            OnContentChanged?.Invoke(args);
            if (OnMarkdownChanged is not null)
            {
                OnMarkdownChanged(args.Markdown);
            }
        }
    }

    private void HandleEngineSelectionChanged(RichTextSelection selection)
    {
        int targetBlock = Math.Clamp(selection.Start.BlockIndex, 0, Math.Max(0, _engine.Blocks.Length - 1));
        _activeBlockIndex.Value = targetBlock;
        BumpVersion();
    }

    private void BumpVersion()
    {
        _version.Value = _version.Peek() + 1;
    }

    /// <summary>
    /// Synchronizes the active <see cref="InputElement"/> selection into the headless engine before running
    /// an inline formatting command so selected text inside the active block receives the mark or link.
    /// </summary>
    private void SyncActiveInputSelectionToEngine(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex >= _engine.Blocks.Length)
        {
            return;
        }

        if (_activeInputRef.Current is InputElement input)
        {
            int start = Math.Clamp(input.SelectionStart, 0, _engine.Blocks[blockIndex].Length);
            int end = Math.Clamp(input.SelectionEnd, start, _engine.Blocks[blockIndex].Length);
            if (end > start)
            {
                _engine.SetSelection(RichTextSelection.Range(blockIndex, start, end));
                return;
            }
            _engine.SetCaret(blockIndex, start);
            return;
        }

        if (_engine.Selection.Start.BlockIndex != blockIndex)
        {
            _engine.SetCaret(blockIndex, _engine.Blocks[blockIndex].Length);
        }
    }

    private void ApplyInlineMark(RichTextMarks mark)
    {
        if (ReadOnly) return;
        int idx = Math.Clamp(_activeBlockIndex.Peek(), 0, _engine.Blocks.Length - 1);
        SyncActiveInputSelectionToEngine(idx);

        // If the selection is collapsed on a non-empty block and the user clicked a toolbar mark button,
        // apply to the whole active block when there's no active sub-range so visual feedback is immediate.
        if (_engine.Selection.IsCollapsed && _engine.Blocks[idx].IsTextual && _engine.Blocks[idx].Length > 0 && _activeInputRef.Current is not InputElement)
        {
            _engine.SetSelection(RichTextSelection.Range(idx, 0, _engine.Blocks[idx].Length));
            _engine.ToggleMark(mark);
            _engine.SetCaret(idx, _engine.Blocks[idx].Length);
        }
        else
        {
            _engine.ToggleMark(mark);
        }

        BumpVersion();
    }

    private void ToggleLinkBar()
    {
        if (ReadOnly) return;
        bool next = !_showLinkBar.Peek();
        _showLinkBar.Value = next;
        if (next)
        {
            int idx = Math.Clamp(_activeBlockIndex.Peek(), 0, _engine.Blocks.Length - 1);
            SyncActiveInputSelectionToEngine(idx);
            _linkInput.Value = _engine.GetActiveLinkUrl() ?? string.Empty;
        }
    }

    private void CommitLink()
    {
        if (ReadOnly) return;
        int idx = Math.Clamp(_activeBlockIndex.Peek(), 0, _engine.Blocks.Length - 1);
        SyncActiveInputSelectionToEngine(idx);
        string url = _linkInput.Peek().Trim();
        if (string.IsNullOrEmpty(url))
        {
            _engine.RemoveLink();
        }
        else
        {
            _engine.SetLink(url);
        }
        _showLinkBar.Value = false;
        BumpVersion();
    }

    private void ToggleFindBar()
    {
        bool next = !_showFindBar.Peek();
        _showFindBar.Value = next;
        if (!next)
        {
            _engine.ClearFind();
        }
        else if (!string.IsNullOrEmpty(_findQuery.Peek()))
        {
            _engine.Find(_findQuery.Peek(), _findMatchCase.Peek());
        }
        BumpVersion();
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        bool mod = e.HasPrimaryModifier || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        string key = e.Key;

        if (key == "Escape")
        {
            if (_showSlashMenu.Peek() || _showBlockMenu.Peek() || _showLinkBar.Peek() || _showFindBar.Peek())
            {
                _showSlashMenu.Value = false;
                _showBlockMenu.Value = false;
                _showLinkBar.Value = false;
                if (_showFindBar.Peek())
                {
                    _showFindBar.Value = false;
                    _engine.ClearFind();
                }
                e.PreventDefault();
                e.StopPropagation();
                BumpVersion();
            }
            return;
        }

        if (!mod)
        {
            return;
        }

        if (string.Equals(key, "f", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (!_showFindBar.Peek())
            {
                ToggleFindBar();
            }
            _findInputRef.Current?.Focus();
            return;
        }

        if (ReadOnly)
        {
            return;
        }

        if (string.Equals(key, "b", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            ApplyInlineMark(RichTextMarks.Bold);
        }
        else if (string.Equals(key, "i", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            ApplyInlineMark(RichTextMarks.Italic);
        }
        else if (string.Equals(key, "u", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            ApplyInlineMark(RichTextMarks.Underline);
        }
        else if (string.Equals(key, "k", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            ToggleLinkBar();
        }
        else if (string.Equals(key, "z", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (shift) _engine.Redo();
            else _engine.Undo();
        }
        else if (string.Equals(key, "y", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            _engine.Redo();
        }
    }

    private void ExecuteSlashCommand(string commandId, int blockIndex)
    {
        _showSlashMenu.Value = false;
        _slashFilter.Value = string.Empty;

        // Clear the leading "/" text before applying the block command.
        if (blockIndex >= 0 && blockIndex < _engine.Blocks.Length)
        {
            var block = _engine.Blocks[blockIndex];
            if (block.IsTextual && block.PlainText.StartsWith('/'))
            {
                _engine.SetBlockText(blockIndex, string.Empty);
            }
            _engine.SetCaret(blockIndex, 0);
        }

        switch (commandId)
        {
            case "p":
                _engine.SetBlockKind(RichTextBlockKind.Paragraph);
                break;
            case "h1":
                _engine.SetBlockKind(RichTextBlockKind.Heading1);
                break;
            case "h2":
                _engine.SetBlockKind(RichTextBlockKind.Heading2);
                break;
            case "h3":
                _engine.SetBlockKind(RichTextBlockKind.Heading3);
                break;
            case "bullet":
                _engine.SetBlockKind(RichTextBlockKind.BulletListItem);
                break;
            case "ordered":
                _engine.SetBlockKind(RichTextBlockKind.OrderedListItem);
                break;
            case "task":
                _engine.SetBlockKind(RichTextBlockKind.TaskListItem);
                break;
            case "quote":
                _engine.SetBlockKind(RichTextBlockKind.BlockQuote);
                break;
            case "code":
            {
                int idx = _engine.InsertCodeBlock("csharp", "// Write code here");
                if (idx >= 0 && idx < _engine.Blocks.Length)
                {
                    _editingCodeBlockIds.Add(_engine.Blocks[idx].Id);
                    _activeBlockIndex.Value = idx;
                }
                break;
            }
            case "table":
                _engine.InsertTable(3, 3);
                break;
            case "hr":
                _engine.InsertHorizontalRule();
                break;
        }

        BumpVersion();
    }

    private static string BlockKindLabel(RichTextBlockKind kind) => kind switch
    {
        RichTextBlockKind.Heading1 => "Heading 1",
        RichTextBlockKind.Heading2 => "Heading 2",
        RichTextBlockKind.Heading3 => "Heading 3",
        RichTextBlockKind.BlockQuote => "Quote",
        RichTextBlockKind.BulletListItem => "Bullet List",
        RichTextBlockKind.OrderedListItem => "Numbered List",
        RichTextBlockKind.TaskListItem => "Task List",
        RichTextBlockKind.CodeBlock => "Code Block",
        RichTextBlockKind.HorizontalRule => "Divider",
        RichTextBlockKind.Table => "Table",
        RichTextBlockKind.Image => "Image",
        _ => "Paragraph",
    };
}
