using System.Globalization;
using System.Text;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Contrib.Snippet;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco snippet controller: parses TextMate/VS Code snippet syntax (<c>$1</c>, <c>${1:default}</c>,
/// <c>${1|a,b,c|}</c>, <c>$0</c>, mirrored placeholders), inserts and highlights tabstops, handles Tab / Shift+Tab / Escape,
/// and shows a choice list overlay when a placeholder has choices.
/// </summary>
internal sealed class CodeEditorSnippetController : ICodeEditorContribution
{
    public const string Id = "snippetController2";
    internal static readonly RawContextKey<bool> InSnippetModeKey = new("inSnippetMode", false);
    internal static readonly RawContextKey<bool> HasNextTabstopKey = new("hasNextTabstop", false);
    internal static readonly RawContextKey<bool> HasPrevTabstopKey = new("hasPrevTabstop", false);
    private const string TabstopClass = "arc-snippet-tabstop";
    private const string FinalTabstopClass = "arc-snippet-final-tabstop";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new CodeEditorSnippetController(e), EditorContributionInstantiation.Lazy);

    public static EditorCommand JumpNextCommand { get; } = EditorCommand.Create(
        "jumpToNextSnippetPlaceholder",
        ContextKeyExpr.And(InSnippetModeKey, HasNextTabstopKey),
        static (e, _) => e.GetContribution<CodeEditorSnippetController>(Id)?.Next(),
        new EditorKeybinding((int)KeyCode.Tab) { Weight = KeybindingWeight.EditorContrib + 30 });

    public static EditorCommand JumpPrevCommand { get; } = EditorCommand.Create(
        "jumpToPrevSnippetPlaceholder",
        ContextKeyExpr.And(InSnippetModeKey, HasPrevTabstopKey),
        static (e, _) => e.GetContribution<CodeEditorSnippetController>(Id)?.Prev(),
        new EditorKeybinding(KeyMod.Shift | (int)KeyCode.Tab) { Weight = KeybindingWeight.EditorContrib + 30 });

    public static EditorCommand LeaveSnippetCommand { get; } = EditorCommand.Create(
        "leaveSnippet",
        InSnippetModeKey,
        static (e, _) => e.GetContribution<CodeEditorSnippetController>(Id)?.Cancel(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 30 });

    private sealed record TabstopGroup(int Index, List<string> DecorationIds, IReadOnlyList<string>? Choices);

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _inSnippetKey;
    private readonly IContextKey<bool> _hasNextKey;
    private readonly IContextKey<bool> _hasPrevKey;
    private readonly IDisposable _tabstopStyle;
    private readonly IDisposable _finalStyle;
    private readonly List<TabstopGroup> _groups = [];
    private int _groupPos = -1;

    private CodeEditorSnippetController(CodeEditor editor)
    {
        _editor = editor;
        _inSnippetKey = InSnippetModeKey.BindTo(editor.ContextKeyService);
        _hasNextKey = HasNextTabstopKey.BindTo(editor.ContextKeyService);
        _hasPrevKey = HasPrevTabstopKey.BindTo(editor.ContextKeyService);
        _tabstopStyle = editor.DecorationStyles.Register(TabstopClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.SnippetTabstopHighlight,
        });
        _finalStyle = editor.DecorationStyles.Register(FinalTabstopClass, new CodeEditorDecorationStyle
        {
            Border = CodeEditorThemeColor.SnippetFinalTabstopHighlightBorder,
        });
    }

    public bool IsInSnippetMode => _groups.Count > 0;

    public bool Insert(string template)
    {
        if (_editor.IsEffectiveReadOnly || _editor.ViewModel is null || string.IsNullOrEmpty(template)) return false;
        Cancel();

        var parsed = new SnippetParser().Parse(template, insertFinalTabstop: true, enforceFinalTabstop: true);
        var sel = _editor.GetSelection() ?? new TextSelection(1, 1, 1, 1);
        var startPos = sel.Range.Start;
        var baseOffset = _editor.Model.GetOffsetAt(startPos);
        var eol = _editor.Model.GetEOL();
        var lineIndent = ExtractLeadingWhitespace(_editor.Model.GetLineContent(startPos.LineNumber), startPos.Column - 1);

        // Flatten text (normalizing newlines to model EOL + start line indentation) and track placeholder spans
        var sb = new StringBuilder();
        var rawSpans = new List<(int Index, int Start, int Length, IReadOnlyList<string>? Choices)>();

        void AppendNormalized(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            for (var i = 0; i < raw.Length; i++)
            {
                var c = raw[i];
                if (c == '\r')
                {
                    if (i + 1 < raw.Length && raw[i + 1] == '\n') i++;
                    sb.Append(eol);
                    sb.Append(lineIndent);
                }
                else if (c == '\n')
                {
                    sb.Append(eol);
                    sb.Append(lineIndent);
                }
                else
                {
                    sb.Append(c);
                }
            }
        }

        void Walk(IEnumerable<Marker> markers)
        {
            foreach (var m in markers)
            {
                if (m is Placeholder ph)
                {
                    var s = sb.Length;
                    IReadOnlyList<string>? choices = null;
                    if (ph.Children.Count == 1 && ph.Children[0] is Choice ch)
                    {
                        choices = ch.Options.Select(o => o.Value).ToArray();
                        if (choices.Count > 0) AppendNormalized(choices[0]);
                    }
                    else
                    {
                        Walk(ph.Children);
                    }
                    rawSpans.Add((ph.Index, s, sb.Length - s, choices));
                }
                else
                {
                    AppendNormalized(m.ToString());
                }
            }
        }
        Walk(parsed.Children);

        var inserted = sb.ToString();
        _editor.PushUndoStop();
        _editor.ExecuteEdits("snippet", [new SingleEditOperation(sel.Range, inserted)]);

        // Group placeholders by tabstop index (1, 2, ..., 0 last)
        var byIdx = rawSpans
            .GroupBy(x => x.Index)
            .OrderBy(g => g.Key == 0 ? int.MaxValue : g.Key)
            .ToList();

        foreach (var grp in byIdx)
        {
            var decs = new List<ModelDeltaDecoration>();
            IReadOnlyList<string>? choices = null;
            foreach (var sp in grp)
            {
                choices ??= sp.Choices;
                var p1 = _editor.Model.GetPositionAt(baseOffset + sp.Start);
                var p2 = _editor.Model.GetPositionAt(baseOffset + sp.Start + sp.Length);
                var cls = grp.Key == 0 ? FinalTabstopClass : TabstopClass;
                var stickiness = grp.Key == 0 && sp.Length == 0
                    ? TrackedRangeStickiness.NeverGrowsWhenTypingAtEdges
                    : TrackedRangeStickiness.AlwaysGrowsWhenTypingAtEdges;
                decs.Add(new ModelDeltaDecoration(new TextRange(p1.LineNumber, p1.Column, p2.LineNumber, p2.Column),
                    new ModelDecorationOptions("snippet") { ClassName = cls, Stickiness = stickiness }));
            }
            var ids = _editor.Model.DeltaDecorations([], decs).ToList();
            _groups.Add(new TabstopGroup(grp.Key, ids, choices));
        }

        if (_groups.Count > 0)
        {
            _groupPos = 0;
            SelectCurrentGroup();
            if (_groups.Count == 1 && _groups[0].Index == 0)
            {
                Cancel();
            }
        }

        return true;
    }

    private static string ExtractLeadingWhitespace(string line, int maxChars)
    {
        var limit = Math.Min(line.Length, Math.Max(0, maxChars));
        var len = 0;
        while (len < limit && (line[len] == ' ' || line[len] == '\t')) len++;
        return len > 0 ? line[..len] : string.Empty;
    }

    public void Next()
    {
        if (_groups.Count == 0) return;
        if (_groupPos + 1 >= _groups.Count)
        {
            Cancel();
            return;
        }
        _groupPos++;
        SelectCurrentGroup();
        if (_groups[_groupPos].Index == 0) Cancel();
    }

    public void Prev()
    {
        if (_groups.Count == 0 || _groupPos <= 0) return;
        _groupPos--;
        SelectCurrentGroup();
    }

    public void Cancel()
    {
        if (_groups.Count > 0 && !_editor.Model.IsDisposed())
        {
            var allIds = _groups.SelectMany(g => g.DecorationIds).ToArray();
            if (allIds.Length > 0) _editor.Model.DeltaDecorations(allIds, []);
        }
        _groups.Clear();
        _groupPos = -1;
        _inSnippetKey.Set(false);
        _hasNextKey.Set(false);
        _hasPrevKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private void SelectCurrentGroup()
    {
        if (_groupPos < 0 || _groupPos >= _groups.Count) return;
        var grp = _groups[_groupPos];
        var sels = new List<TextSelection>(grp.DecorationIds.Count);
        foreach (var id in grp.DecorationIds)
        {
            if (_editor.Model.GetDecorationRange(id) is { } r)
            {
                sels.Add(new TextSelection(r.StartLineNumber, r.StartColumn, r.EndLineNumber, r.EndColumn));
            }
        }
        if (sels.Count > 0)
        {
            _editor.SetSelections(sels, "snippet");
            _editor.RevealRange(sels[0].Range);
        }

        _inSnippetKey.Set(true);
        _hasNextKey.Set(_groupPos + 1 < _groups.Count);
        _hasPrevKey.Set(_groupPos > 0);
        _editor.SetOverlay(Id, grp.Choices is { Count: > 0 } ? () => BuildChoiceOverlay(grp.Choices) : null);
    }

    private Node? BuildChoiceOverlay(IReadOnlyList<string> choices)
    {
        if (_editor.GetPosition() is not { } pos || _editor.GetScrolledVisiblePosition(pos) is not { } vis) return null;
        var items = new NodeList(choices.Count);
        foreach (var ch in choices)
        {
            var val = ch;
            items.Add(new UIButton
            {
                Class = "w-full px-2.5 py-1 text-left text-xs font-mono text-foreground hover:bg-accent-subtle cursor-pointer",
                OnClick = _ =>
                {
                    var sels = _editor.GetSelections();
                    var edits = sels.Select(s => new SingleEditOperation(s.Range, val)).ToArray();
                    _editor.ExecuteEdits("snippet.choice", edits);
                    Next();
                },
                Children = [new UIText(val)],
            });
        }
        return new Div
        {
            Style = FormattableString.Invariant($"position:absolute;left:{vis.Left:F0}px;top:{vis.Top + vis.Height + 2:F0}px;z-index:45;"),
            Class = "min-w-[120px] rounded-control border border-border bg-surface-raised py-1 shadow-floating flex flex-col",
            OnPointerDown = e => e.StopPropagation(),
            Children = items,
        };
    }

    public void Dispose()
    {
        Cancel();
        _tabstopStyle.Dispose();
        _finalStyle.Dispose();
    }
}
