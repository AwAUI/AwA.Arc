using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Suggest (autocomplete) controller &amp; floating popup widget (Ctrl+Space, trigger characters,
/// fuzzy filtering, kind badges, Markdown docs side panel via <see cref="Markdown"/>, snippet &amp; additionalTextEdits support).
/// </summary>
internal sealed class SuggestController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.suggestController";
    internal static readonly RawContextKey<bool> SuggestWidgetVisibleKey = new("suggestWidgetVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new SuggestController(e), EditorContributionInstantiation.BeforeFirstInteraction);

    public static EditorAction TriggerSuggestAction { get; } = EditorAction.Create(
        "editor.action.triggerSuggest", "Trigger Suggest", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.TriggerAsync(CompletionTriggerKind.Invoke, null) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Space));

    public static EditorCommand AcceptSelectedCommand { get; } = EditorCommand.Create(
        "acceptSelectedSuggestion", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.AcceptSelected(),
        new EditorKeybinding((int)KeyCode.Enter) { Weight = KeybindingWeight.EditorContrib + 20 },
        new EditorKeybinding((int)KeyCode.Tab) { Weight = KeybindingWeight.EditorContrib + 20 });

    public static EditorCommand SelectNextCommand { get; } = EditorCommand.Create(
        "selectNextSuggestion", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.MoveSelection(1),
        new EditorKeybinding((int)KeyCode.DownArrow) { Weight = KeybindingWeight.EditorContrib + 20 });

    public static EditorCommand SelectPrevCommand { get; } = EditorCommand.Create(
        "selectPrevSuggestion", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.MoveSelection(-1),
        new EditorKeybinding((int)KeyCode.UpArrow) { Weight = KeybindingWeight.EditorContrib + 20 });

    public static EditorCommand HideSuggestCommand { get; } = EditorCommand.Create(
        "hideSuggestWidget", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.Hide(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 20 });

    private sealed record SuggestEntry(CompletionItem Item, ICompletionItemProvider Provider, int Score);

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private readonly List<SuggestEntry> _allEntries = [];
    private readonly List<SuggestEntry> _filtered = [];
    private CancellationTokenSource? _cts;
    private TextPosition _triggerPosition = new(1, 1);
    private int _selectedIndex;
    private bool _isOpen;
    private bool _showDetails = true;

    private SuggestController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = SuggestWidgetVisibleKey.BindTo(editor.ContextKeyService);
        _editor.DidType += OnDidType;
        _editor.DidChangeCursorSelection += OnCursorChanged;
        _editor.DidChangeTextFocus += OnFocusChanged;
    }

    public bool IsOpen => _isOpen;
    public int VisibleItemCount => _filtered.Count;
    public CompletionItem? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _filtered.Count ? _filtered[_selectedIndex].Item : null;

    public async Task TriggerAsync(CompletionTriggerKind triggerKind, string? triggerCharacter)
    {
        if (_editor.IsReadOnly || _editor.GetPosition() is not { } pos) return;

        var providers = _editor.LanguageFeatures.CompletionProvider.Ordered(_editor.Model);
        if (providers.Count == 0)
        {
            Hide();
            return;
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var model = _editor.Model;
        var version = model.GetVersionId();
        var ctx = new CompletionContext(triggerKind) { TriggerCharacter = triggerCharacter };

        var gathered = new List<SuggestEntry>();
        foreach (var provider in providers)
        {
            if (triggerKind == CompletionTriggerKind.TriggerCharacter && triggerCharacter is not null)
            {
                if (provider.TriggerCharacters is not { } chars || !chars.Contains(triggerCharacter, StringComparer.Ordinal))
                    continue;
            }

            try
            {
                var list = await provider.ProvideCompletionItems(model, pos, ctx, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || list is null) continue;
                for (var i = 0; i < list.Suggestions.Count; i++)
                {
                    gathered.Add(new SuggestEntry(list.Suggestions[i], provider, 0));
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
            }
        }

        if (ct.IsCancellationRequested || model.IsDisposed() || model.GetVersionId() != version) return;

        RunOnUi(() =>
        {
            if (ct.IsCancellationRequested || model.IsDisposed() || model.GetVersionId() != version) return;
            _allEntries.Clear();
            _allEntries.AddRange(gathered);
            _triggerPosition = pos;
            Refilter();
            if (_filtered.Count == 0)
            {
                Hide();
                return;
            }
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
            _ = ResolveSelectedAsync();
        });
    }

    public void MoveSelection(int delta)
    {
        if (!_isOpen || _filtered.Count == 0) return;
        _selectedIndex = (_selectedIndex + delta + _filtered.Count) % _filtered.Count;
        _editor.InvalidateOverlays();
        _ = ResolveSelectedAsync();
    }

    public bool AcceptSelected()
    {
        if (!_isOpen || _selectedIndex < 0 || _selectedIndex >= _filtered.Count) return false;
        var item = _filtered[_selectedIndex].Item;
        Hide();
        ApplyItem(item);
        return true;
    }

    public void Hide()
    {
        _cts?.Cancel();
        if (!_isOpen) return;
        _isOpen = false;
        _visibleKey.Set(false);
        _allEntries.Clear();
        _filtered.Clear();
        _selectedIndex = 0;
        _editor.SetOverlay(Id, null);
    }

    private void ApplyItem(CompletionItem item)
    {
        if (_editor.IsReadOnly || _editor.GetPosition() is not { } pos) return;
        var replaceRange = item.Range.Replace;
        if (pos.LineNumber == replaceRange.EndLineNumber && pos.Column > replaceRange.EndColumn)
        {
            replaceRange = new TextRange(replaceRange.StartLineNumber, replaceRange.StartColumn, pos.LineNumber, pos.Column);
        }

        _editor.PushUndoStop();
        if ((item.InsertTextRules & CompletionItemInsertTextRule.InsertAsSnippet) != 0)
        {
            _editor.SetSelection(new TextSelection(replaceRange.StartLineNumber, replaceRange.StartColumn, replaceRange.EndLineNumber, replaceRange.EndColumn), "suggest");
            _editor.GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id)?.Insert(item.InsertText);
            if (item.AdditionalTextEdits is { Count: > 0 } extra)
            {
                _editor.ExecuteEdits("suggest.additional", extra);
            }
        }
        else
        {
            var edits = new List<SingleEditOperation> { new(replaceRange, item.InsertText) };
            if (item.AdditionalTextEdits is { Count: > 0 } extra)
            {
                edits.AddRange(extra);
            }
            _editor.ExecuteEdits("suggest", edits);
        }
        _editor.PushUndoStop();

        if (item.Command is { } cmd)
        {
            _ = _editor.ExecuteCommand(cmd.Id, cmd.Arguments is { Count: > 0 } ? cmd.Arguments[0] : null);
        }
    }

    private async Task ResolveSelectedAsync()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _filtered.Count) return;
        var entry = _filtered[_selectedIndex];
        if (!entry.Provider.SupportsResolveCompletionItem) return;
        try
        {
            var resolved = await entry.Provider.ResolveCompletionItem(entry.Item, _cts?.Token ?? CancellationToken.None).ConfigureAwait(false);
            if (resolved is null) return;
            RunOnUi(() =>
            {
                if (_isOpen && _selectedIndex < _filtered.Count && ReferenceEquals(_filtered[_selectedIndex].Item, entry.Item))
                {
                    _filtered[_selectedIndex] = entry with { Item = resolved };
                    _editor.InvalidateOverlays();
                }
            });
        }
        catch
        {
        }
    }

    private void OnDidType(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        var lastChar = text[^1].ToString();

        // Check if any provider lists this trigger char
        var providers = _editor.LanguageFeatures.CompletionProvider.Ordered(_editor.Model);
        var isTrigger = providers.Any(p => p.TriggerCharacters is { } tc && tc.Contains(lastChar, StringComparer.Ordinal));
        if (isTrigger)
        {
            _ = TriggerAsync(CompletionTriggerKind.TriggerCharacter, lastChar);
            return;
        }

        if (_isOpen)
        {
            if (char.IsLetterOrDigit(text[^1]) || text[^1] == '_')
            {
                Refilter();
                if (_filtered.Count == 0) Hide();
                else _editor.InvalidateOverlays();
            }
            else
            {
                Hide();
            }
        }
    }

    private void OnCursorChanged(AwA.Arc.Editor.ViewModel.CursorStateChangedEvent e)
    {
        if (!_isOpen || e.Selections.Count == 0) return;
        var p = e.Selections[0].Position;
        if (p.LineNumber != _triggerPosition.LineNumber || p.Column < _triggerPosition.Column - 24)
        {
            Hide();
        }
    }

    private void OnFocusChanged(bool focused)
    {
        if (!focused && _isOpen) Hide();
    }

    private void Refilter()
    {
        _filtered.Clear();
        var pos = _editor.GetPosition() ?? _triggerPosition;
        var word = WorkspaceEditApplier.GetWordUntil(_editor.Model, pos);

        foreach (var entry in _allEntries)
        {
            var target = entry.Item.FilterText ?? entry.Item.Label.Label;
            var score = FuzzyScore(word, target);
            if (score < 0) continue;
            if (entry.Item.Preselect) score += 10000;
            _filtered.Add(entry with { Score = score });
        }

        _filtered.Sort(static (a, b) =>
        {
            var cmp = b.Score.CompareTo(a.Score);
            if (cmp != 0) return cmp;
            var sa = a.Item.SortText ?? a.Item.Label.Label;
            var sb = b.Item.SortText ?? b.Item.Label.Label;
            return string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
        });

        _selectedIndex = 0;
    }

    private static int FuzzyScore(string query, string target)
    {
        if (string.IsNullOrEmpty(query)) return 1;
        if (target.StartsWith(query, StringComparison.Ordinal)) return 1000 - target.Length;
        if (target.StartsWith(query, StringComparison.OrdinalIgnoreCase)) return 800 - target.Length;
        var idx = target.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0) return 500 - idx * 4 - target.Length;

        var qi = 0;
        var score = 0;
        var prevMatch = -2;
        for (var ti = 0; ti < target.Length && qi < query.Length; ti++)
        {
            if (char.ToLowerInvariant(target[ti]) == char.ToLowerInvariant(query[qi]))
            {
                score += (ti == prevMatch + 1) ? 15 : 5;
                if (ti == 0 || !char.IsLetterOrDigit(target[ti - 1]) || char.IsUpper(target[ti])) score += 8;
                prevMatch = ti;
                qi++;
            }
        }
        return qi == query.Length ? Math.Max(1, score) : -1;
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _filtered.Count == 0 || _editor.ViewModel is not { } vm) return null;
        var pos = _editor.GetPosition() ?? _triggerPosition;
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 320));
        var yBelow = _editor.Surface.GetY(vPos.LineNumber) + _editor.Surface.LineHeight + 2;
        var maxVisible = Math.Min(10, _filtered.Count);
        var estH = maxVisible * 24 + 10;
        var y = (yBelow + estH > _editor.Surface.ViewportHeight && _editor.Surface.GetY(vPos.LineNumber) > estH)
            ? _editor.Surface.GetY(vPos.LineNumber) - estH - 2
            : yBelow;

        var start = Math.Max(0, _selectedIndex - maxVisible + 1);
        var end = Math.Min(_filtered.Count, start + maxVisible);
        var listNodes = new NodeList(end - start);
        for (var i = start; i < end; i++)
        {
            var idx = i;
            var item = _filtered[i].Item;
            var active = i == _selectedIndex;
            var (badge, badgeClass) = KindBadge(item.Kind);
            var rowChildren = new NodeList(3)
            {
                new UIText(badge) { Class = ArcParts.Cn("w-7 shrink-0 text-center font-mono text-[10px] rounded px-0.5", badgeClass) },
                new UIText(item.Label.Label) { Class = "text-xs font-mono text-foreground truncate" },
            };
            if (!string.IsNullOrEmpty(item.Detail ?? item.Label.Detail))
            {
                rowChildren.Add(new UIText(item.Detail ?? item.Label.Detail!) { Class = "ml-auto pl-3 text-[11px] text-muted truncate max-w-[140px]" });
            }

            listNodes.Add(new UIButton
            {
                Key = $"sg-{i}",
                Class = ArcParts.Cn(
                    "w-full flex items-center gap-1.5 px-2 py-0.5 text-left rounded cursor-pointer",
                    active ? "bg-accent-subtle text-foreground" : "hover:bg-surface-muted"),
                OnClick = _ => { _selectedIndex = idx; AcceptSelected(); },
                Children = rowChildren,
            });
        }

        var containerChildren = new NodeList(2)
        {
            new Div
            {
                Class = "w-[300px] max-h-[260px] overflow-y-auto rounded-panel border border-border bg-surface-raised p-1 shadow-floating flex flex-col gap-0.5",
                Children = listNodes,
            },
        };

        var selItem = SelectedItem;
        if (_showDetails && selItem is not null && (!string.IsNullOrEmpty(selItem.Detail) || selItem.Documentation is not null))
        {
            var docMd = selItem.Documentation?.Content;
            var detailNodes = new NodeList(2);
            if (!string.IsNullOrEmpty(selItem.Detail))
            {
                detailNodes.Add(new UIText(selItem.Detail) { Class = "font-mono text-[11px] text-accent-strong mb-1 break-all" });
            }
            if (!string.IsNullOrEmpty(docMd))
            {
                detailNodes.Add(new Markdown { Text = docMd, Class = "text-xs" });
            }
            containerChildren.Add(new Div
            {
                Class = "w-[260px] max-h-[260px] overflow-y-auto rounded-panel border border-border bg-surface-raised p-2.5 shadow-floating",
                Children = detailNodes,
            });
        }

        return new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:50;",
            Class = "flex items-start gap-1.5",
            OnPointerDown = e => e.StopPropagation(),
            Children = containerChildren,
        };
    }

    private static (string Badge, string Class) KindBadge(CompletionItemKind kind) => kind switch
    {
        CompletionItemKind.Method or CompletionItemKind.Function or CompletionItemKind.Constructor => ("fn", "bg-accent-subtle text-accent-strong"),
        CompletionItemKind.Class or CompletionItemKind.Struct or CompletionItemKind.Interface => ("cls", "bg-warning-subtle text-warning-strong"),
        CompletionItemKind.Property or CompletionItemKind.Field => ("prop", "bg-info-subtle text-info-strong"),
        CompletionItemKind.Keyword => ("kw", "bg-surface-muted text-secondary"),
        CompletionItemKind.Snippet => ("snip", "bg-success-subtle text-success-strong"),
        CompletionItemKind.Variable or CompletionItemKind.Constant => ("var", "bg-info-subtle text-info-strong"),
        CompletionItemKind.Enum or CompletionItemKind.EnumMember => ("enum", "bg-warning-subtle text-warning-strong"),
        _ => ("txt", "bg-surface-muted text-muted"),
    };

    private void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _editor.DidType -= OnDidType;
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        _editor.DidChangeTextFocus -= OnFocusChanged;
        Hide();
        _cts?.Dispose();
        _visibleKey.Reset();
    }
}
