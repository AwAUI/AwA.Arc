using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Shared helpers for workspace edits and word range lookups on <see cref="TextModel"/>.</summary>
internal static class WorkspaceEditApplier
{
    public static (string Word, int StartColumn, int EndColumn)? GetWordAt(TextModel model, TextPosition pos)
    {
        var line = model.GetLineContent(Math.Clamp(pos.LineNumber, 1, model.GetLineCount()));
        if (line.Length == 0) return null;
        var idx = Math.Clamp(pos.Column - 1, 0, line.Length);
        if (idx == line.Length && idx > 0) idx--;
        if (!IsWordChar(line[idx]) && idx > 0 && IsWordChar(line[idx - 1])) idx--;
        if (!IsWordChar(line[idx])) return null;
        var s = idx;
        while (s > 0 && IsWordChar(line[s - 1])) s--;
        var e = idx;
        while (e < line.Length && IsWordChar(line[e])) e++;
        return (line[s..e], s + 1, e + 1);
    }

    public static string GetWordUntil(TextModel model, TextPosition pos)
    {
        var line = model.GetLineContent(Math.Clamp(pos.LineNumber, 1, model.GetLineCount()));
        var end = Math.Clamp(pos.Column - 1, 0, line.Length);
        var start = end;
        while (start > 0 && IsWordChar(line[start - 1])) start--;
        return line[start..end];
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    public static bool Apply(CodeEditor editor, WorkspaceEdit? edit, string source)
    {
        if (edit is null || editor.IsReadOnly) return false;
        var ops = new List<SingleEditOperation>();
        foreach (var entry in edit.Edits)
        {
            if (entry is WorkspaceTextEdit te && (te.Resource == editor.Model.Uri || te.Resource.ToString() == editor.Model.Uri.ToString()))
            {
                ops.Add(TextEdit.AsEditOperation(te.TextEdit));
            }
        }
        if (ops.Count == 0) return false;
        editor.PushUndoStop();
        var applied = editor.ExecuteEdits(source, ops);
        editor.PushUndoStop();
        return applied;
    }
}

/// <summary>
/// Full Monaco Code Action / Quick Fix controller (Ctrl+.): queries <see cref="ICodeActionProvider"/>s,
/// resolves lazy edits, renders floating quick-fix menu, and applies <see cref="WorkspaceEdit"/> + <see cref="LanguageCommand"/>.
/// </summary>
internal sealed class CodeActionController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.codeActionController";
    internal static readonly RawContextKey<bool> CodeActionMenuVisibleKey = new("codeActionMenuVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new CodeActionController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction QuickFixAction { get; } = EditorAction.Create(
        "editor.action.quickFix", "Quick Fix", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<CodeActionController>(Id)?.ShowAsync(CodeActionTriggerType.Invoke) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Period));

    public static EditorCommand CloseCommand { get; } = EditorCommand.Create(
        "closeCodeActionMenu", CodeActionMenuVisibleKey,
        static (e, _) => e.GetContribution<CodeActionController>(Id)?.Hide(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 20 });

    private sealed record ActionItem(CodeAction Action, ICodeActionProvider Provider);

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private readonly List<ActionItem> _items = [];
    private CancellationTokenSource? _cts;
    private bool _isOpen;

    private CodeActionController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = CodeActionMenuVisibleKey.BindTo(editor.ContextKeyService);
    }

    public bool IsOpen => _isOpen;
    public IReadOnlyList<CodeAction> AvailableActions => _items.Select(static i => i.Action).ToList();

    public async Task ShowAsync(CodeActionTriggerType trigger)
    {
        if (_editor.IsReadOnly) return;
        var sel = _editor.GetSelection() ?? new TextSelection(1, 1, 1, 1);
        var providers = _editor.LanguageFeatures.CodeActionProvider.Ordered(_editor.Model);
        if (providers.Count == 0) { Hide(); return; }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var ctx = new CodeActionContext(trigger);

        var gathered = new List<ActionItem>();
        foreach (var provider in providers)
        {
            try
            {
                var list = await provider.ProvideCodeActions(_editor.Model, sel.Range, ctx, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || list is null) continue;
                foreach (var a in list.Actions)
                {
                    if (string.IsNullOrEmpty(a.Disabled))
                        gathered.Add(new ActionItem(a, provider));
                }
            }
            catch (OperationCanceledException) { return; }
            catch { }
        }

        if (ct.IsCancellationRequested) return;
        RunOnUi(() =>
        {
            _items.Clear();
            _items.AddRange(gathered);
            if (_items.Count == 0) { Hide(); return; }
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    public async Task<bool> ApplyIndexAsync(int index)
    {
        if (index < 0 || index >= _items.Count) return false;
        var entry = _items[index];
        Hide();

        var action = entry.Action;
        if (action.Edit is null && entry.Provider.SupportsResolveCodeAction)
        {
            try
            {
                var resolved = await entry.Provider.ResolveCodeAction(action, CancellationToken.None).ConfigureAwait(false);
                if (resolved is not null) action = resolved;
            }
            catch { }
        }

        var applied = WorkspaceEditApplier.Apply(_editor, action.Edit, "codeAction");
        if (action.Command is { } cmd)
        {
            await _editor.ExecuteCommand(cmd.Id, cmd.Arguments is { Count: > 0 } ? cmd.Arguments[0] : null);
            applied = true;
        }
        return applied;
    }

    public void Hide()
    {
        _cts?.Cancel();
        if (!_isOpen) return;
        _isOpen = false;
        _items.Clear();
        _visibleKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _items.Count == 0 || _editor.ViewModel is not { } vm) return null;
        var pos = _editor.GetPosition() ?? new TextPosition(1, 1);
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 300));
        var y = _editor.Surface.GetY(vPos.LineNumber) + _editor.Surface.LineHeight + 2;

        var rows = new NodeList(_items.Count);
        for (var i = 0; i < _items.Count; i++)
        {
            var idx = i;
            var a = _items[i].Action;
            rows.Add(new UIButton
            {
                Key = $"ca-{i}",
                Class = "w-full flex items-center gap-2 px-2.5 py-1 text-left text-xs text-foreground rounded hover:bg-accent-subtle cursor-pointer",
                OnClick = e => { _ = ApplyIndexAsync(idx); },
                Children =
                [
                    new UIText(a.IsPreferred ? "★" : "💡") { Class = "text-[11px] shrink-0" },
                    new UIText(a.Title) { Class = "truncate" },
                ],
            });
        }

        return new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:51;",
            Class = "min-w-[240px] max-w-[360px] rounded-panel border border-border bg-surface-raised p-1 shadow-floating flex flex-col gap-0.5",
            OnPointerDown = e => e.StopPropagation(),
            Children = rows,
        };
    }

    private void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        Hide();
        _cts?.Dispose();
        _visibleKey.Reset();
    }
}
