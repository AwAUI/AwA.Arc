using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco-parity Find &amp; Replace controller + floating overlay bar (Ctrl/Cmd+F, Ctrl+H, F3, Shift+F3, Escape):
/// live match highlighting, case-sensitive / whole-word / regex / preserve-case / find-in-selection toggles,
/// match counter, next/previous navigation, single replace, and replace-all.
/// </summary>
internal sealed class FindController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.findController";
    internal static readonly RawContextKey<bool> FindWidgetVisibleKey = new("findWidgetVisible", false);
    private const string CurrentMatchClass = "arc-find-match-current";
    private const string OtherMatchClass = "arc-find-match";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new FindController(e), EditorContributionInstantiation.Eager);

    public static EditorAction StartFindAction { get; } = EditorAction.Create(
        "actions.find", "Find", null,
        static (e, _) => e.GetContribution<FindController>(Id)?.Open(replace: false),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyF));

    public static EditorAction StartFindReplaceAction { get; } = EditorAction.Create(
        "editor.action.startFindReplaceAction", "Replace", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<FindController>(Id)?.Open(replace: true),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyH) { Mac = new PlatformKeybindings { Primary = KeyMod.CtrlCmd | KeyMod.Alt | (int)KeyCode.KeyF } });

    public static EditorAction NextMatchAction { get; } = EditorAction.Create(
        "editor.action.nextMatchFindAction", "Find Next", null,
        static (e, _) => e.GetContribution<FindController>(Id)?.MoveNext(),
        new EditorKeybinding((int)KeyCode.F3),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyG));

    public static EditorAction PrevMatchAction { get; } = EditorAction.Create(
        "editor.action.previousMatchFindAction", "Find Previous", null,
        static (e, _) => e.GetContribution<FindController>(Id)?.MovePrevious(),
        new EditorKeybinding(KeyMod.Shift | (int)KeyCode.F3),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyG));

    public static EditorCommand CloseFindCommand { get; } = EditorCommand.Create(
        "closeFindWidget", FindWidgetVisibleKey,
        static (e, _) => e.GetContribution<FindController>(Id)?.Close(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 5 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _findVisibleKey;
    private readonly IDisposable _styleCurrent;
    private readonly IDisposable _styleOther;
    private readonly Ref<Element> _searchInputRef = new();

    private bool _isOpen;
    private bool _showReplace;
    private string _query = string.Empty;
    private string _replaceText = string.Empty;
    private bool _matchCase;
    private bool _wholeWord;
    private bool _isRegex;
    private bool _findInSelection;
    private TextRange? _searchScope;
    private List<FindMatch> _matches = [];
    private int _currentIndex = -1;
    private string[] _decorationIds = [];

    private FindController(CodeEditor editor)
    {
        _editor = editor;
        _findVisibleKey = FindWidgetVisibleKey.BindTo(editor.ContextKeyService);
        _styleCurrent = editor.DecorationStyles.Register(CurrentMatchClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.FindMatch,
            Border = CodeEditorThemeColor.FindMatchBorder,
            BorderThickness = 1.5,
            InlineCornerRadius = 2,
        });
        _styleOther = editor.DecorationStyles.Register(OtherMatchClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.FindMatchHighlight,
            InlineCornerRadius = 2,
        });
        _editor.DidChangeModelContent += OnModelChanged;
    }

    public bool IsOpen => _isOpen;
    public int MatchCount => _matches.Count;
    public int CurrentMatchIndex => _currentIndex;
    public TextRange? CurrentMatchRange => _isOpen && _currentIndex >= 0 && _currentIndex < _matches.Count ? _matches[_currentIndex].Range : null;
    public string Query => _query;
    public bool FindInSelection => _findInSelection;
    public TextRange? SearchScope => _searchScope;

    public bool Open(bool replace)
    {
        _isOpen = true;
        _showReplace = replace && !_editor.IsReadOnly;
        _findVisibleKey.Set(true);

        var selection = _editor.GetSelection();

        // Honor FindAutoFindInSelection ("never" | "always" | "multiline")
        var autoInSel = _editor.FindAutoFindInSelection;
        if (selection is { IsEmpty: false } selForScope
            && (string.Equals(autoInSel, "always", StringComparison.Ordinal)
                || (string.Equals(autoInSel, "multiline", StringComparison.Ordinal)
                    && selForScope.StartLineNumber != selForScope.EndLineNumber)))
        {
            _findInSelection = true;
            _searchScope = selForScope.Range;
        }
        else
        {
            _findInSelection = false;
            _searchScope = null;
        }

        // Honor FindSeedSearchStringFromSelection ("never" | "always" | "selection")
        var seedMode = _editor.FindSeedSearchStringFromSelection;
        if (!string.Equals(seedMode, "never", StringComparison.Ordinal) && selection is { } sel)
        {
            if (!sel.IsEmpty && sel.StartLineNumber == sel.EndLineNumber)
            {
                var selected = _editor.Model.GetValueInRange(sel.Range);
                if (!string.IsNullOrEmpty(selected)) _query = selected;
            }
            else if (sel.IsEmpty && string.Equals(seedMode, "always", StringComparison.Ordinal))
            {
                if (WorkspaceEditApplier.GetWordAt(_editor.Model, sel.Position) is { Word.Length: > 0 } word)
                {
                    _query = word.Word;
                }
            }
        }

        RefreshMatches(jumpToNearest: true);
        _editor.SetOverlay(Id, BuildOverlay);
        _editor.Root?.RequestAfterLayout(() => _searchInputRef.Current?.Focus());
        return true;
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _findInSelection = false;
        _searchScope = null;
        _findVisibleKey.Set(false);
        ClearDecorations();
        _editor.Surface.InvalidateLayers(CodeEditorLayers.Selection);
        _editor.SetOverlay(Id, null);
        _editor.FocusEditor();
    }

    public void SetQuery(string query)
    {
        _query = query ?? string.Empty;
        RefreshMatches(jumpToNearest: true);
        _editor.InvalidateOverlays();
    }

    public void MoveNext()
    {
        if (_matches.Count == 0) return;
        _currentIndex = (_currentIndex + 1) % _matches.Count;
        FocusCurrentMatch();
        ApplyDecorations();
        _editor.InvalidateOverlays();
    }

    public void MovePrevious()
    {
        if (_matches.Count == 0) return;
        _currentIndex = _currentIndex <= 0 ? _matches.Count - 1 : _currentIndex - 1;
        FocusCurrentMatch();
        ApplyDecorations();
        _editor.InvalidateOverlays();
    }

    public void ReplaceCurrent()
    {
        if (_editor.IsReadOnly || _matches.Count == 0 || _currentIndex < 0 || _currentIndex >= _matches.Count) return;
        var match = _matches[_currentIndex];
        _editor.PushUndoStop();
        _editor.ExecuteEdits("find.replace", [new SingleEditOperation(match.Range, _replaceText)]);
        _editor.PushUndoStop();
        RefreshMatches(jumpToNearest: true);
        _editor.InvalidateOverlays();
    }

    public void ReplaceAll()
    {
        if (_editor.IsReadOnly || _matches.Count == 0) return;
        var edits = new List<SingleEditOperation>(_matches.Count);
        for (var i = 0; i < _matches.Count; i++)
        {
            edits.Add(new SingleEditOperation(_matches[i].Range, _replaceText));
        }
        _editor.PushUndoStop();
        _editor.ExecuteEdits("find.replaceAll", edits);
        _editor.PushUndoStop();
        RefreshMatches(jumpToNearest: false);
        _editor.InvalidateOverlays();
    }

    private void OnModelChanged(ModelContentChangedEvent _)
    {
        if (_isOpen)
        {
            RefreshMatches(jumpToNearest: false);
            _editor.InvalidateOverlays();
        }
    }

    private void RefreshMatches(bool jumpToNearest)
    {
        if (string.IsNullOrEmpty(_query))
        {
            _matches = [];
            _currentIndex = -1;
            ClearDecorations();
            return;
        }

        try
        {
            var sep = _wholeWord ? "`~!@#$%^&*()-=+[{]}\\|;:'\",.<>/?" : null;
            if (_findInSelection && _searchScope is { } rawScope)
            {
                var scope = _editor.Model.ValidateRange(rawScope);
                _matches = [.. _editor.Model.FindMatches(_query, scope, isRegex: _isRegex, matchCase: _matchCase, wordSeparators: sep, captureMatches: false, limitResultCount: 9999)];
            }
            else
            {
                _matches = [.. _editor.Model.FindMatches(_query, searchOnlyEditableRange: false, isRegex: _isRegex, matchCase: _matchCase, wordSeparators: sep, captureMatches: false, limitResultCount: 9999)];
            }
        }
        catch
        {
            _matches = [];
        }

        if (_matches.Count == 0)
        {
            _currentIndex = -1;
        }
        else if (jumpToNearest && _editor.GetPosition() is { } pos)
        {
            _currentIndex = 0;
            for (var i = 0; i < _matches.Count; i++)
            {
                if (_matches[i].Range.Start >= pos)
                {
                    _currentIndex = i;
                    break;
                }
            }
            FocusCurrentMatch();
        }
        else
        {
            _currentIndex = Math.Clamp(_currentIndex, 0, _matches.Count - 1);
        }

        ApplyDecorations();
    }

    private void FocusCurrentMatch()
    {
        if (_currentIndex < 0 || _currentIndex >= _matches.Count) return;
        var r = _matches[_currentIndex].Range;
        _editor.SetSelection(new TextSelection(r.StartLineNumber, r.StartColumn, r.EndLineNumber, r.EndColumn), "find");
        _editor.RevealRangeInCenterIfOutsideViewport(r);
    }

    private void ApplyDecorations()
    {
        var decs = new List<ModelDeltaDecoration>(_matches.Count);
        for (var i = 0; i < _matches.Count; i++)
        {
            var isCurrent = i == _currentIndex;
            var cls = isCurrent ? CurrentMatchClass : OtherMatchClass;
            var markerColor = DecorationColor.FromTheme("editorOverviewRuler.findMatchForeground");
            decs.Add(new ModelDeltaDecoration(_matches[i].Range, new ModelDecorationOptions("find-match")
            {
                ClassName = cls,
                OverviewRuler = new ModelDecorationOverviewRulerOptions
                {
                    Color = markerColor,
                    Position = OverviewRulerLane.Center,
                },
                Minimap = new ModelDecorationMinimapOptions
                {
                    Color = markerColor,
                    Position = MinimapPosition.Inline,
                },
            }));
        }
        _decorationIds = [.. _editor.Model.DeltaDecorations(_decorationIds, decs)];
        _editor.Surface.InvalidateLayers(CodeEditorLayers.Selection);
    }

    private void ClearDecorations()
    {
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
            _decorationIds = [];
        }
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen) return null;

        var status = _matches.Count == 0
            ? (string.IsNullOrEmpty(_query) ? "No results" : "0 of 0")
            : $"{_currentIndex + 1} of {_matches.Count}";

        var toggleClass = (bool active) => ArcParts.Cn(
            "shrink-0 px-1.5 py-0.5 rounded text-[11px] font-mono cursor-pointer border",
            active ? "border-accent bg-accent-subtle text-accent-strong font-semibold" : "border-transparent text-secondary hover:bg-surface-muted");

        var searchRow = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5 min-w-0 max-w-full",
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    if ((e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) != 0) MovePrevious();
                    else MoveNext();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    Close();
                }
            },
            Children =
            [
                new Input
                {
                    Ref = _searchInputRef,
                    Size = ControlSize.Small,
                    Value = _query,
                    Placeholder = "Find",
                    Class = "w-48 shrink min-w-[96px] max-w-full",
                    OnInput = e => SetQuery(e.Value),
                },
                new UIButton { Class = toggleClass(_matchCase), OnClick = _ => { _matchCase = !_matchCase; RefreshMatches(true); _editor.InvalidateOverlays(); }, Children = [new UIText("Aa")] },
                new UIButton { Class = toggleClass(_wholeWord), OnClick = _ => { _wholeWord = !_wholeWord; RefreshMatches(true); _editor.InvalidateOverlays(); }, Children = [new UIText("Ab")] },
                new UIButton { Class = toggleClass(_isRegex), OnClick = _ => { _isRegex = !_isRegex; RefreshMatches(true); _editor.InvalidateOverlays(); }, Children = [new UIText(".*")] },
                new UIButton
                {
                    Class = toggleClass(_findInSelection),
                    OnClick = _ =>
                    {
                        if (_findInSelection)
                        {
                            _findInSelection = false;
                            _searchScope = null;
                        }
                        else if (_editor.GetSelection() is { IsEmpty: false } s)
                        {
                            _findInSelection = true;
                            _searchScope = s.Range;
                        }
                        RefreshMatches(true);
                        _editor.InvalidateOverlays();
                    },
                    Children = [new UIText("Sel")],
                },
                new UIText(status) { Class = "shrink-0 min-w-[54px] text-center text-[11px] text-muted tabular-nums" },
                new UIButton { Class = "shrink-0 px-1.5 py-0.5 rounded text-xs text-secondary hover:bg-surface-muted cursor-pointer", OnClick = _ => MovePrevious(), Children = [new UIText("↑")] },
                new UIButton { Class = "shrink-0 px-1.5 py-0.5 rounded text-xs text-secondary hover:bg-surface-muted cursor-pointer", OnClick = _ => MoveNext(), Children = [new UIText("↓")] },
                new UIButton { Class = "shrink-0 px-1.5 py-0.5 rounded text-xs text-secondary hover:bg-surface-muted cursor-pointer", OnClick = _ => Close(), Children = [new UIText("×")] },
            ],
        };

        var rows = new NodeList(2) { searchRow };
        if (_showReplace && !_editor.IsReadOnly)
        {
            rows.Add(new Div
            {
                Class = "flex flex-wrap items-center gap-1.5 mt-1.5 min-w-0 max-w-full",
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter") { e.PreventDefault(); e.StopPropagation(); ReplaceCurrent(); }
                    else if (e.Key == "Escape") { e.PreventDefault(); e.StopPropagation(); Close(); }
                },
                Children =
                [
                    new Input
                    {
                        Size = ControlSize.Small,
                        Value = _replaceText,
                        Placeholder = "Replace",
                        Class = "w-48 shrink min-w-[96px] max-w-full",
                        OnInput = e => { _replaceText = e.Value; _editor.InvalidateOverlays(); },
                    },
                    new UIButton { Class = "shrink-0 px-2 py-1 rounded-control border border-border text-[11px] text-foreground hover:bg-surface-muted cursor-pointer", OnClick = _ => ReplaceCurrent(), Children = [new UIText("Replace")] },
                    new UIButton { Class = "shrink-0 px-2 py-1 rounded-control border border-border text-[11px] text-foreground hover:bg-surface-muted cursor-pointer", OnClick = _ => ReplaceAll(), Children = [new UIText("All")] },
                ],
            });
        }

        var overlay = new Div
        {
            Style = "position:absolute;top:8px;right:20px;max-width:calc(100% - 28px);box-sizing:border-box;z-index:40;",
            Class = "rounded-panel border border-border bg-surface-raised p-2 shadow-floating overflow-hidden",
            OnPointerDown = e => e.StopPropagation(),
            Children = rows,
        };
        overlay.Attributes["data-slot"] = "arc-code-editor-find";
        return overlay;
    }

    public void Dispose()
    {
        _editor.DidChangeModelContent -= OnModelChanged;
        ClearDecorations();
        _editor.SetOverlay(Id, null);
        _styleCurrent.Dispose();
        _styleOther.Dispose();
        _findVisibleKey.Reset();
    }
}
