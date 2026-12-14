using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Symbol Rename controller (F2): queries <see cref="IRenameProvider"/>, resolves rename range,
/// shows inline floating rename input, and applies returned <see cref="WorkspaceEdit"/> in a single undo step.
/// </summary>
internal sealed class RenameController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.renameController";
    internal static readonly RawContextKey<bool> RenameInputVisibleKey = new("renameInputVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new RenameController(e), EditorContributionInstantiation.Lazy);

    public static EditorAction RenameAction { get; } = EditorAction.Create(
        "editor.action.rename", "Rename Symbol", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<RenameController>(Id)?.StartAsync() ?? Task.CompletedTask,
        new EditorKeybinding((int)KeyCode.F2));

    public static EditorCommand CancelCommand { get; } = EditorCommand.Create(
        "cancelRenameInput", RenameInputVisibleKey,
        static (e, _) => e.GetContribution<RenameController>(Id)?.Cancel(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 25 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private readonly Ref<Element> _inputRef = new();
    private TextPosition _position = new(1, 1);
    private string _newName = string.Empty;
    private string? _error;
    private bool _isOpen;

    private RenameController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = RenameInputVisibleKey.BindTo(editor.ContextKeyService);
    }

    public bool IsOpen => _isOpen;
    public string NewName => _newName;

    public async Task StartAsync()
    {
        if (_editor.IsEffectiveReadOnly || _editor.GetPosition() is not { } pos) return;
        var providers = _editor.LanguageFeatures.RenameProvider.Ordered(_editor.Model);
        if (providers.Count == 0) return;

        string initial = WorkspaceEditApplier.GetWordAt(_editor.Model, pos)?.Word ?? string.Empty;
        foreach (var provider in providers)
        {
            if (provider.SupportsResolveRenameLocation)
            {
                var loc = await provider.ResolveRenameLocation(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (loc is null) continue;
                if (!string.IsNullOrEmpty(loc.RejectReason)) return;
                initial = loc.Text;
                break;
            }
        }

        if (string.IsNullOrEmpty(initial)) return;
        RunOnUi(() =>
        {
            _position = pos;
            _newName = initial;
            _error = null;
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
            _editor.Root?.RequestAfterLayout(() => _inputRef.Current?.Focus());
        });
    }

    public async Task<bool> CommitAsync(string? overrideName = null)
    {
        if (!_isOpen || _editor.IsEffectiveReadOnly) return false;
        var name = overrideName ?? _newName;
        if (string.IsNullOrWhiteSpace(name)) { RunOnUi(Cancel); return false; }

        var providers = _editor.LanguageFeatures.RenameProvider.Ordered(_editor.Model);
        foreach (var provider in providers)
        {
            var res = await provider.ProvideRenameEdits(_editor.Model, _position, name, CancellationToken.None).ConfigureAwait(false);
            if (res is null) continue;
            if (!string.IsNullOrEmpty(res.RejectReason))
            {
                RunOnUi(() => { _error = res.RejectReason; _editor.InvalidateOverlays(); });
                return false;
            }
            if (_editor.ExternalWorkspaceEditHandler is { } externalHandler)
            {
                var publicEdit = WorkspaceEditApplier.ToPublicWorkspaceEdit(res.Edit);
                var hostApplied = await externalHandler(publicEdit, "rename", CancellationToken.None).ConfigureAwait(false);
                RunOnUi(Cancel);
                return hostApplied;
            }
            var applied = false;
            RunOnUi(() =>
            {
                applied = WorkspaceEditApplier.Apply(_editor, res.Edit, "rename");
                Cancel();
            });
            return applied;
        }

        RunOnUi(Cancel);
        return false;
    }

    public void Cancel()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _error = null;
        _visibleKey.Set(false);
        _editor.SetOverlay(Id, null);
        _editor.FocusEditor();
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _editor.ViewModel is not { } vm) return null;
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(_position);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 280));
        var y = _editor.Surface.GetY(vPos.LineNumber) + _editor.Surface.LineHeight + 2;

        var children = new NodeList(2)
        {
            new Div
            {
                Class = "flex items-center gap-1.5",
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter") { e.PreventDefault(); e.StopPropagation(); _ = CommitAsync(); }
                    else if (e.Key == "Escape") { e.PreventDefault(); e.StopPropagation(); Cancel(); }
                },
                Children =
                [
                    new Input
                    {
                        Ref = _inputRef,
                        Value = _newName,
                        Class = "w-48 rounded-control border border-accent bg-background px-2 py-1 text-xs font-mono text-foreground outline-none",
                        OnInput = e => { _newName = e.Value; _error = null; _editor.InvalidateOverlays(); },
                    },
                    new UIButton
                    {
                        Class = "px-2 py-1 rounded-control bg-accent text-accent-foreground text-[11px] font-medium cursor-pointer",
                        OnClick = e => { _ = CommitAsync(); },
                        Children = [new UIText("Rename")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(_error))
        {
            children.Add(new UIText(_error) { Class = "mt-1 text-[11px] text-danger-strong" });
        }

        return new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:52;",
            Class = "rounded-panel border border-border bg-surface-raised p-2 shadow-floating",
            OnPointerDown = e => e.StopPropagation(),
            Children = children,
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
        Cancel();
        _visibleKey.Reset();
    }
}
