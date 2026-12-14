using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Tokens;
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
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Space)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.WinCtrl | (int)KeyCode.Space },
            Secondary = [KeyMod.WinCtrl | (int)KeyCode.Space],
        });

    public static EditorCommand AcceptSelectedCommand { get; } = EditorCommand.Create(
        "acceptSelectedSuggestion", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.AcceptSelected(),
        new EditorKeybinding((int)KeyCode.Tab) { Weight = KeybindingWeight.EditorContrib + 20 });

    public static EditorCommand AcceptSelectedOnEnterCommand { get; } = EditorCommand.Create(
        "acceptSelectedSuggestionOnEnter", SuggestWidgetVisibleKey,
        static (e, _) => e.GetContribution<SuggestController>(Id)?.AcceptSelectedOnEnter(),
        new EditorKeybinding((int)KeyCode.Enter) { Weight = KeybindingWeight.EditorContrib + 20 });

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
    private long _requestGeneration;
    private bool _disposed;
    private TextPosition _triggerPosition = new(1, 1);
    private bool _triggeredByCharacter;
    private int _selectedIndex;
    private bool _isOpen;
    private bool _showDetails = true;

    private SuggestController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = SuggestWidgetVisibleKey.BindTo(editor.ContextKeyService);
        _editor.DidType += OnDidType;
        _editor.DidChangeModelContent += OnModelContentChanged;
        _editor.DidChangeCursorSelection += OnCursorChanged;
        _editor.DidChangeTextFocus += OnFocusChanged;
    }

    public bool IsOpen => _isOpen;
    public int VisibleItemCount => _filtered.Count;
    public CompletionItem? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _filtered.Count ? _filtered[_selectedIndex].Item : null;

    public IReadOnlyList<CodeEditorCompletionItem> GetVisibleItemsSnapshot()
    {
        if (!_isOpen || _filtered.Count == 0) return [];
        var list = new List<CodeEditorCompletionItem>(_filtered.Count);
        for (var i = 0; i < _filtered.Count; i++)
        {
            list.Add(CodeEditorCompletionMapping.FromInternalItem(_filtered[i].Item));
        }
        return list;
    }

    private bool IsSuppressed() =>
        _editor.IsEffectiveReadOnly
        || _editor.Surface.TextInputClient.IsComposing
        || _editor.SuppressSuggestPredicate?.Invoke() == true;

    private void CancelAndDisposeCurrentRequest()
    {
        var previous = Interlocked.Exchange(ref _cts, null);
        if (previous is null) return;
        try
        {
            previous.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            previous.Dispose();
        }
    }

    public async Task TriggerAsync(CompletionTriggerKind triggerKind, string? triggerCharacter)
    {
        if (_disposed) return;

        if (IsSuppressed() || _editor.GetPosition() is not { } pos)
        {
            Hide();
            return;
        }

        var providers = _editor.LanguageFeatures.CompletionProvider.Ordered(_editor.Model);
        if (providers.Count == 0)
        {
            Hide();
            return;
        }

        var requestGen = Interlocked.Increment(ref _requestGeneration);
        var requestCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _cts, requestCts);
        if (previousCts is not null)
        {
            try { previousCts.Cancel(); }
            catch (ObjectDisposedException) { }
            finally { previousCts.Dispose(); }
        }

        var ct = requestCts.Token;
        var model = _editor.Model;
        var version = model.GetVersionId();
        var ctx = new CompletionContext(triggerKind) { TriggerCharacter = triggerCharacter };

        var gathered = new List<SuggestEntry>();
        foreach (var provider in providers)
        {
            if (ct.IsCancellationRequested || _disposed || Volatile.Read(ref _requestGeneration) != requestGen)
                return;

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

        if (_disposed
            || ct.IsCancellationRequested
            || Volatile.Read(ref _requestGeneration) != requestGen
            || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
            || model.IsDisposed()
            || model.GetVersionId() != version)
        {
            return;
        }

        RunOnUi(() =>
        {
            // First validate disposal, request identity/generation, and cancellation.
            // A stale/superseded/cancelled callback must return immediately without calling Hide()
            // or cancelling a newer active request.
            if (_disposed
                || Volatile.Read(ref _requestGeneration) != requestGen
                || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
                || ct.IsCancellationRequested)
            {
                return;
            }

            // Only the current active request generation may close the popup when state became invalid.
            if (model.IsDisposed()
                || model.GetVersionId() != version
                || _editor.GetPosition() != pos
                || IsSuppressed())
            {
                Hide();
                return;
            }
            _allEntries.Clear();
            _allEntries.AddRange(gathered);
            _triggerPosition = pos;
            _triggeredByCharacter = triggerKind == CompletionTriggerKind.TriggerCharacter;
            Refilter();
            if (_filtered.Count == 0)
            {
                Hide();
                return;
            }
            var wasOpen = _isOpen;
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
            if (!wasOpen) _editor.NotifySuggestVisibilityChanged(true);
            _ = ResolveSelectedAsync(requestGen, requestCts);
        });
    }

    public void MoveSelection(int delta)
    {
        if (_disposed || !_isOpen || _filtered.Count == 0) return;
        _selectedIndex = (_selectedIndex + delta + _filtered.Count) % _filtered.Count;
        _editor.InvalidateOverlays();
        _ = ResolveSelectedAsync(Volatile.Read(ref _requestGeneration), Volatile.Read(ref _cts));
    }

    public bool AcceptSelected()
    {
        if (_disposed || !_isOpen || _selectedIndex < 0 || _selectedIndex >= _filtered.Count) return false;
        var item = _filtered[_selectedIndex].Item;
        Hide();
        ApplyItem(item);
        return true;
    }

    public bool AcceptSelectedOnEnter()
    {
        if (_disposed || !_isOpen || _selectedIndex < 0 || _selectedIndex >= _filtered.Count) return false;
        var mode = _editor.AcceptSuggestionOnEnter;
        if (string.Equals(mode, "off", StringComparison.Ordinal))
        {
            Hide();
            _editor.TypeText("keyboard", "\n");
            return false;
        }

        if (string.Equals(mode, "smart", StringComparison.Ordinal))
        {
            var item = _filtered[_selectedIndex].Item;
            var isSnippet = (item.InsertTextRules & CompletionItemInsertTextRule.InsertAsSnippet) != 0;
            var replaceRange = item.Range.Replace;
            var existing = _editor.Model.GetValueInRange(_editor.Model.ValidateRange(replaceRange));
            var makesNoChange = string.Equals(existing, item.InsertText, StringComparison.Ordinal);
            if (isSnippet || makesNoChange)
            {
                Hide();
                _editor.TypeText("keyboard", "\n");
                return false;
            }
        }

        return AcceptSelected();
    }

    public void Hide()
    {
        Interlocked.Increment(ref _requestGeneration);
        CancelAndDisposeCurrentRequest();
        if (!_isOpen) return;
        _isOpen = false;
        _triggeredByCharacter = false;
        _visibleKey.Set(false);
        _allEntries.Clear();
        _filtered.Clear();
        _selectedIndex = 0;
        _editor.SetOverlay(Id, null);
        _editor.NotifySuggestVisibilityChanged(false);
    }

    private void ApplyItem(CompletionItem item)
    {
        if (IsSuppressed() || _editor.GetPosition() is not { } pos) return;
        var replaceRange = item.Range.Replace;
        var maxCol = _editor.Model.GetLineMaxColumn(pos.LineNumber);
        if (pos.LineNumber == replaceRange.EndLineNumber)
        {
            if (pos.Column > replaceRange.EndColumn)
            {
                replaceRange = new TextRange(replaceRange.StartLineNumber, replaceRange.StartColumn, pos.LineNumber, pos.Column);
            }
            else if (replaceRange.EndColumn > maxCol)
            {
                replaceRange = new TextRange(replaceRange.StartLineNumber, replaceRange.StartColumn, pos.LineNumber, maxCol);
            }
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

    private async Task ResolveSelectedAsync(long requestGen, CancellationTokenSource? requestCts)
    {
        if (_disposed || _selectedIndex < 0 || _selectedIndex >= _filtered.Count) return;
        var entry = _filtered[_selectedIndex];
        if (!entry.Provider.SupportsResolveCompletionItem) return;
        CancellationToken ct;
        try
        {
            ct = requestCts?.Token ?? CancellationToken.None;
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        try
        {
            var resolved = await entry.Provider.ResolveCompletionItem(entry.Item, ct).ConfigureAwait(false);
            if (resolved is null || _disposed || ct.IsCancellationRequested || Volatile.Read(ref _requestGeneration) != requestGen) return;
            RunOnUi(() =>
            {
                if (_disposed || !_isOpen || Volatile.Read(ref _requestGeneration) != requestGen || ct.IsCancellationRequested)
                    return;
                if (_selectedIndex < _filtered.Count && ReferenceEquals(_filtered[_selectedIndex].Item, entry.Item))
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
        if (_disposed || string.IsNullOrEmpty(text)) return;
        if (IsSuppressed())
        {
            Hide();
            return;
        }

        var lastChar = text[^1].ToString();

        // Check if any provider lists this trigger char
        var providers = _editor.LanguageFeatures.CompletionProvider.Ordered(_editor.Model);
        var isTrigger = providers.Any(p => p.TriggerCharacters is { } tc && tc.Contains(lastChar, StringComparer.Ordinal));
        if (isTrigger)
        {
            if (_editor.SuggestOnTriggerCharacters)
            {
                _ = TriggerAsync(CompletionTriggerKind.TriggerCharacter, lastChar);
            }
            else if (_isOpen)
            {
                Hide();
            }
            return;
        }

        var ch = text[^1];
        var isWordChar = char.IsLetterOrDigit(ch) || ch == '_' || (ch == '-' && _editor.Model.GetLanguageId() is "css" or "scss");
        if (_isOpen)
        {
            if (isWordChar)
            {
                Refilter();
                if (_filtered.Count == 0) Hide();
                else
                {
                    _editor.InvalidateOverlays();
                    _ = ResolveSelectedAsync(Volatile.Read(ref _requestGeneration), Volatile.Read(ref _cts));
                }
            }
            else
            {
                Hide();
            }
            return;
        }

        // Auto-suggest while typing identifier characters (outside comments/strings/regex, and not pure digits).
        if (_editor.QuickSuggestions && isWordChar && providers.Count > 0 && _editor.HasTextFocus && _editor.GetPosition() is { } pos)
        {
            var word = WorkspaceEditApplier.GetWordUntil(_editor.Model, pos);
            if (word.Length >= 1 && (char.IsLetter(word[0]) || word[0] == '_') && !IsInCommentOrString(pos, word.Length))
            {
                _ = TriggerAsync(CompletionTriggerKind.Invoke, null);
            }
        }
    }

    private bool IsInCommentOrString(TextPosition pos, int wordLength)
    {
        var model = _editor.Model;
        if (model.IsDisposed() || pos.LineNumber < 1 || pos.LineNumber > model.GetLineCount()) return false;
        if (model.Tokenization.IsCheapToTokenize(pos.LineNumber))
        {
            model.Tokenization.ForceTokenization(pos.LineNumber);
        }
        var tokens = model.Tokenization.GetLineTokens(pos.LineNumber);
        if (tokens.GetCount() == 0) return false;
        var offset = Math.Max(0, pos.Column - 1 - Math.Max(1, wordLength));
        var idx = tokens.FindTokenIndexAtOffset(offset);
        var kind = tokens.GetStandardTokenType(idx);
        return kind is StandardTokenType.Comment or StandardTokenType.String or StandardTokenType.RegEx;
    }

    private void OnModelContentChanged(ModelContentChangedEvent e)
    {
        if (!_isOpen) return;
        if (IsSuppressed() || e.IsFlush || e.IsUndoing || e.IsRedoing)
        {
            Hide();
            return;
        }

        if (_editor.GetPosition() is not { } pos || pos.LineNumber != _triggerPosition.LineNumber)
        {
            Hide();
            return;
        }

        // Handle Backspace / deletion while popup is open: refilter if still on a word, else hide.
        if (e.Changes.Any(static c => c.RangeLength > 0 && c.Text.Length == 0))
        {
            var word = WorkspaceEditApplier.GetWordUntil(_editor.Model, pos);
            if (word.Length == 0 && !_triggeredByCharacter)
            {
                Hide();
                return;
            }
            Refilter();
            if (_filtered.Count == 0) Hide();
            else _editor.InvalidateOverlays();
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

    private static bool IsLocalItem(CompletionItem item) =>
        string.Equals(item.ExtensionId, CodeEditorCompletionSources.Local, StringComparison.Ordinal);

    private void Refilter()
    {
        _filtered.Clear();
        var pos = _editor.GetPosition() ?? _triggerPosition;
        var word = WorkspaceEditApplier.GetWordUntil(_editor.Model, pos);

        // Track external (e.g., LSP) labels so local fallback keywords/words never duplicate or obscure LSP type info.
        HashSet<string>? externalLabels = null;
        for (var i = 0; i < _allEntries.Count; i++)
        {
            var item = _allEntries[i].Item;
            if (!IsLocalItem(item))
            {
                externalLabels ??= new HashSet<string>(StringComparer.Ordinal);
                externalLabels.Add(item.Label.Label);
            }
        }

        HashSet<string>? seenLocalLabels = null;
        foreach (var entry in _allEntries)
        {
            var isLocal = IsLocalItem(entry.Item);
            if (isLocal)
            {
                if (externalLabels is not null && externalLabels.Contains(entry.Item.Label.Label))
                    continue;
                seenLocalLabels ??= new HashSet<string>(StringComparer.Ordinal);
                if (!seenLocalLabels.Add(entry.Item.Label.Label))
                    continue;
            }

            var target = entry.Item.FilterText ?? entry.Item.Label.Label;
            var score = FuzzyScore(word, target);
            if (score < 0) continue;
            // Prioritize external/LSP semantic suggestions above local keyword/word fallbacks without hiding either.
            if (!isLocal) score += 250;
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

            var rowButton = new UIButton
            {
                Key = $"sg-{i}",
                Class = ArcParts.Cn(
                    "w-full flex items-center gap-1.5 px-2 py-0.5 text-left rounded cursor-pointer",
                    active ? "bg-accent-subtle text-foreground" : "hover:bg-surface-muted"),
                OnClick = _ => { _selectedIndex = idx; AcceptSelected(); },
                Children = rowChildren,
            };
            rowButton.Attributes["data-slot"] = "code-editor-suggest-item";
            rowButton.Attributes["data-selected"] = active ? "true" : "false";
            rowButton.Attributes["data-source"] = IsLocalItem(item) ? CodeEditorCompletionSources.Local : CodeEditorCompletionSources.External;
            rowButton.Attributes["data-label"] = item.Label.Label;
            listNodes.Add(rowButton);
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
                detailNodes.Add(ArcMarkdownRenderer.Render(docMd, "text-xs"));
            }
            containerChildren.Add(new Div
            {
                Class = "w-[260px] max-h-[260px] overflow-y-auto rounded-panel border border-border bg-surface-raised p-2.5 shadow-floating",
                Children = detailNodes,
            });
        }

        var overlay = new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:50;",
            Class = "flex items-start gap-1.5",
            OnPointerDown = e => e.StopPropagation(),
            Children = containerChildren,
        };
        overlay.Attributes["data-slot"] = "code-editor-suggest";
        return overlay;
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
        if (_disposed) return;
        _disposed = true;
        _editor.DidType -= OnDidType;
        _editor.DidChangeModelContent -= OnModelContentChanged;
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        _editor.DidChangeTextFocus -= OnFocusChanged;
        Hide();
        _visibleKey.Reset();
    }
}
