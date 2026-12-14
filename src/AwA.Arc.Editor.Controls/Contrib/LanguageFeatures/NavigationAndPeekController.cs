using AwAUI;
using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco GoTo Symbol + Peek View controller: Go to Definition (F12 / Cmd+Click / Ctrl+Click), Declaration,
/// Type Definition, Implementation, Cmd/Ctrl+Hover blue link underline, cross-file host navigation hooks,
/// and Find/Peek References (Shift+F12 / Alt+F12) with an inline interactive Peek panel.
/// </summary>
internal sealed class NavigationAndPeekController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.gotoController";
    private const string GoToHoverLinkClass = "arc-goto-hover-link";
    internal static readonly RawContextKey<bool> PeekVisibleKey = new("referenceSearchVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new NavigationAndPeekController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction RevealDefinitionAction { get; } = EditorAction.Create(
        "editor.action.revealDefinition", "Go to Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDefinitionAsync(peek: false) ?? Task.CompletedTask,
        new EditorKeybinding((int)KeyCode.F12));

    public static EditorAction PeekDefinitionAction { get; } = EditorAction.Create(
        "editor.action.peekDefinition", "Peek Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDefinitionAsync(peek: true) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.F12));

    public static EditorAction GoToDeclarationAction { get; } = EditorAction.Create(
        "editor.action.revealDeclaration", "Go to Declaration", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDeclarationAsync() ?? Task.CompletedTask);

    public static EditorAction GoToTypeDefinitionAction { get; } = EditorAction.Create(
        "editor.action.goToTypeDefinition", "Go to Type Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToTypeDefinitionAsync() ?? Task.CompletedTask);

    public static EditorAction GoToImplementationAction { get; } = EditorAction.Create(
        "editor.action.goToImplementation", "Go to Implementation", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToImplementationAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.F12));

    public static EditorAction ReferenceSearchAction { get; } = EditorAction.Create(
        "editor.action.referenceSearch.trigger", "Peek References", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.FindReferencesAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Shift | (int)KeyCode.F12));

    public static EditorCommand ClosePeekCommand { get; } = EditorCommand.Create(
        "closeReferenceSearch", PeekVisibleKey,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.ClosePeek(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 20 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _peekVisibleKey;
    private readonly IDisposable _hoverLinkStyleReg;
    private IDispatcher? _uiDispatcher;
    private string _peekTitle = string.Empty;
    private List<LocationLink> _peekLocations = [];
    private int _selectedIndex;
    private bool _isOpen;
    private string[] _hoverLinkDecorationIds = [];
    private TextRange? _hoverLinkRange;
    private TextPosition? _lastHoverPos;
    private CodeEditorMouseTargetType _lastHoverTargetType = CodeEditorMouseTargetType.Unknown;

    private NavigationAndPeekController(CodeEditor editor)
    {
        _editor = editor;
        CaptureUiDispatcher();
        _peekVisibleKey = PeekVisibleKey.BindTo(editor.ContextKeyService);
        _hoverLinkStyleReg = editor.DecorationStyles.Register(GoToHoverLinkClass, new CodeEditorDecorationStyle
        {
            Underline = DecorationUnderlineKind.Solid,
            UnderlineBrush = CodeEditorThemeColor.Link,
        });
        _editor.MouseMove += OnMouseMove;
        _editor.MouseDown += OnMouseDown;
        _editor.MouseLeave += OnMouseLeave;
        _editor.EditorKeyDown += OnKeyDown;
        _editor.EditorKeyUp += OnKeyUp;
        _editor.DidScrollChange += OnScrollChanged;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.DidChangeTextFocus += OnFocusChanged;
    }

    public bool IsPeekOpen => _isOpen;
    public IReadOnlyList<LocationLink> PeekLocations => _peekLocations;
    internal TextRange? ActiveHoverLinkRange => _hoverLinkRange;

    public async Task GoToDefinitionAsync(bool peek)
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DefinitionProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Definitions", results, forcePeek: peek).ConfigureAwait(false);
    }

    public async Task GoToDeclarationAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DeclarationProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideDeclaration(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Declarations", results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task GoToTypeDefinitionAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.TypeDefinitionProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideTypeDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Type Definitions", results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task GoToImplementationAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.ImplementationProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideImplementation(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Implementations", results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task FindReferencesAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        var ctx = new ReferenceContext(IncludeDeclaration: true);
        foreach (var p in _editor.LanguageFeatures.ReferenceProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideReferences(_editor.Model, pos, ctx, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r.Select(static l => (LocationLink)l));
            }
            catch
            {
            }
        }

        if (results.Count > 0 && _editor.OnShowReferences is { } onShowRefs)
        {
            var publicResults = new CodeEditorLocationLink[results.Count];
            for (var i = 0; i < results.Count; i++)
            {
                publicResults[i] = ToPublicLocationLink(results[i]);
            }
            try
            {
                await InvokeOnUiAsync(() => onShowRefs("References", publicResults)).ConfigureAwait(false);
            }
            catch
            {
            }
        }

        await HandleLocationsAsync("References", results, forcePeek: true).ConfigureAwait(false);
    }

    public void JumpTo(int index)
    {
        if (index < 0 || index >= _peekLocations.Count) return;
        var loc = _peekLocations[index];
        if (_editor.OnNavigateLocation is not null)
        {
            _ = NavigateToLocationAsync(loc);
            return;
        }
        ApplyLocalNavigation(loc);
    }

    public void ClosePeek()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _peekLocations.Clear();
        _peekVisibleKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private async Task HandleLocationsAsync(string title, List<LocationLink> locations, bool forcePeek)
    {
        if (locations.Count == 0) return;

        if (!forcePeek && locations.Count == 1)
        {
            await NavigateToLocationAsync(locations[0]).ConfigureAwait(false);
            return;
        }

        RunOnUi(() =>
        {
            if (_editor.Model.IsDisposed()) return;
            _peekTitle = $"{title} ({locations.Count})";
            _peekLocations = locations;
            _selectedIndex = 0;
            _isOpen = true;
            _peekVisibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    private async Task NavigateToLocationAsync(LocationLink loc)
    {
        if (_editor.OnNavigateLocation is { } handler)
        {
            bool handled;
            try
            {
                var publicLink = ToPublicLocationLink(loc);
                handled = await InvokeOnUiAsync(() => handler(publicLink)).ConfigureAwait(false);
            }
            catch
            {
                handled = false;
            }

            if (handled)
            {
                RunOnUi(ClosePeek);
                return;
            }
        }

        RunOnUi(() => ApplyLocalNavigation(loc));
    }

    private void ApplyLocalNavigation(LocationLink loc)
    {
        if (!_editor.Model.IsDisposed() && loc.Uri == _editor.Model.Uri)
        {
            var target = loc.TargetSelectionRange ?? loc.Range;
            _editor.SetSelections(
                [new TextSelection(target.StartLineNumber, target.StartColumn, target.EndLineNumber, target.EndColumn)],
                "goto",
                CursorChangeReason.Explicit);
            _editor.RevealRangeInCenter(target);
        }
        ClosePeek();
    }

    private static CodeEditorLocationLink ToPublicLocationLink(LocationLink loc) =>
        new(loc.Uri, loc.Range, loc.OriginSelectionRange, loc.TargetSelectionRange);

    private static bool IsGoToModifierHeld(KeyModifiers mods)
    {
        if ((mods & KeyModifiers.Alt) != 0) return false;
        return OperatingSystem.IsMacOS()
            ? (mods & KeyModifiers.Meta) != 0
            : (mods & KeyModifiers.Control) != 0;
    }

    private static bool IsGoToModifierKey(KeyEvent e)
    {
        var code = CodeEditorKeys.ToKeyCode(e);
        return OperatingSystem.IsMacOS() ? code == KeyCode.Meta : code == KeyCode.Ctrl;
    }

    private void OnMouseMove(CodeEditorMouseEvent e)
    {
        CaptureUiDispatcher();
        _lastHoverTargetType = e.Target.Type;
        _lastHoverPos = e.Target.Position;
        if (IsGoToModifierHeld(e.Event.Modifiers)
            && e.Target.Type == CodeEditorMouseTargetType.ContentText
            && e.Target.Position is { } pos)
        {
            UpdateHoverLink(pos);
        }
        else
        {
            ClearHoverLink();
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent e)
    {
        CaptureUiDispatcher();
        ClearHoverLink();
        if (e.Handled) return;
        if (!IsGoToModifierHeld(e.Event.Modifiers) || (e.Event.Modifiers & KeyModifiers.Shift) != 0) return;
        if (e.Event.PointerType == PointerType.Mouse && e.Event.Button != PointerButtons.None && e.Event.Button != PointerButtons.Left) return;
        if (e.Target.Type != CodeEditorMouseTargetType.ContentText || e.Target.Position is not { } pos) return;
        if (_editor.Model.IsDisposed() || !_editor.LanguageFeatures.DefinitionProvider.Has(_editor.Model)) return;

        e.Handled = true;
        e.Event.StopPropagation();
        _editor.SetSelections([new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column)], "mouse", CursorChangeReason.Explicit);
        _ = GoToDefinitionAsync(peek: false);
    }

    private void OnMouseLeave(PointerEvent _)
    {
        _lastHoverPos = null;
        _lastHoverTargetType = CodeEditorMouseTargetType.Unknown;
        ClearHoverLink();
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (_lastHoverTargetType == CodeEditorMouseTargetType.ContentText
            && _lastHoverPos is { } pos
            && (IsGoToModifierHeld(e.Modifiers) || IsGoToModifierKey(e))
            && (e.Modifiers & KeyModifiers.Alt) == 0)
        {
            UpdateHoverLink(pos);
        }
    }

    private void OnKeyUp(KeyEvent e)
    {
        if (!IsGoToModifierHeld(e.Modifiers) || IsGoToModifierKey(e))
        {
            ClearHoverLink();
        }
    }

    private void OnScrollChanged(AwA.Arc.Editor.ViewModel.ScrollChangedEvent _) => ClearHoverLink();
    private void OnContentChanged(ModelContentChangedEvent _) => ClearHoverLink();
    private void OnFocusChanged(bool focused) { if (!focused) ClearHoverLink(); }

    private void UpdateHoverLink(TextPosition pos)
    {
        if (_editor.Model.IsDisposed() || !_editor.LanguageFeatures.DefinitionProvider.Has(_editor.Model))
        {
            ClearHoverLink();
            return;
        }

        if (WorkspaceEditApplier.GetWordAt(_editor.Model, pos) is not { Word.Length: > 0 } word)
        {
            ClearHoverLink();
            return;
        }

        var range = new TextRange(pos.LineNumber, word.StartColumn, pos.LineNumber, word.EndColumn);
        if (_hoverLinkRange == range && _hoverLinkDecorationIds.Length > 0) return;

        _hoverLinkRange = range;
        _hoverLinkDecorationIds = [.. _editor.Model.DeltaDecorations(
            _hoverLinkDecorationIds,
            [new ModelDeltaDecoration(range, new ModelDecorationOptions("goto-hover-link") { ClassName = GoToHoverLinkClass })])];
        _editor.SetHoverPointerCursor(true);
    }

    private void ClearHoverLink()
    {
        if (_hoverLinkRange is null && _hoverLinkDecorationIds.Length == 0) return;
        _hoverLinkRange = null;
        if (_hoverLinkDecorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_hoverLinkDecorationIds, []);
            _hoverLinkDecorationIds = [];
        }
        _editor.SetHoverPointerCursor(false);
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _peekLocations.Count == 0) return null;
        var rows = new NodeList(_peekLocations.Count);
        for (var i = 0; i < _peekLocations.Count; i++)
        {
            var idx = i;
            var loc = _peekLocations[i];
            var lineNo = Math.Clamp(loc.Range.StartLineNumber, 1, _editor.Model.GetLineCount());
            var preview = loc.Uri == _editor.Model.Uri
                ? _editor.Model.GetLineContent(lineNo).Trim()
                : loc.Uri.AbsolutePath;
            rows.Add(new UIButton
            {
                Key = $"pk-{i}",
                Class = ArcParts.Cn(
                    "w-full flex items-center gap-2 px-2.5 py-1 text-left text-xs font-mono rounded cursor-pointer",
                    i == _selectedIndex ? "bg-accent-subtle text-foreground" : "hover:bg-surface-muted text-secondary"),
                OnClick = _ => JumpTo(idx),
                Children =
                [
                    new UIText($"L{loc.Range.StartLineNumber}:{loc.Range.StartColumn}") { Class = "text-[11px] text-accent-strong shrink-0 w-14 tabular-nums" },
                    new UIText(preview) { Class = "truncate" },
                ],
            });
        }

        return new Div
        {
            Style = "position:absolute;left:24px;right:24px;bottom:14px;z-index:46;",
            Class = "max-h-[200px] overflow-hidden rounded-panel border border-accent/60 bg-surface-raised shadow-floating flex flex-col",
            OnPointerDown = e => e.StopPropagation(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between px-3 py-1.5 bg-surface-muted border-b border-border text-xs font-medium text-foreground",
                    Children =
                    [
                        new UIText(_peekTitle),
                        new UIButton { Class = "px-1.5 text-muted hover:text-foreground cursor-pointer", OnClick = _ => ClosePeek(), Children = [new UIText("×")] },
                    ],
                },
                new Div { Class = "overflow-y-auto p-1 flex flex-col gap-0.5", Children = rows },
            ],
        };
    }

    private void CaptureUiDispatcher()
    {
        var resolved = _editor.Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
        if (resolved is not null) _uiDispatcher = resolved;
        else _uiDispatcher ??= Reactive.DefaultDispatcher;
    }

    private void RunOnUi(Action action)
    {
        var disp = _editor.Root?.Host?.Dispatcher ?? _uiDispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null)
        {
            if (disp.CheckAccess()) action();
            else disp.Post(action);
        }
        else
        {
            action();
        }
    }

    private Task<TResult> InvokeOnUiAsync<TResult>(Func<Task<TResult>> callback)
    {
        var disp = _editor.Root?.Host?.Dispatcher ?? _uiDispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is null || disp.CheckAccess())
        {
            return callback();
        }

        var tcs = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        disp.Post(() =>
        {
            try
            {
                var task = callback();
                if (task.IsCompleted)
                {
                    if (task.IsFaulted) tcs.TrySetException(task.Exception!.InnerExceptions);
                    else if (task.IsCanceled) tcs.TrySetCanceled();
                    else tcs.TrySetResult(task.Result);
                    return;
                }
                task.ContinueWith(
                    static (t, state) =>
                    {
                        var completion = (TaskCompletionSource<TResult>)state!;
                        if (t.IsFaulted) completion.TrySetException(t.Exception!.InnerExceptions);
                        else if (t.IsCanceled) completion.TrySetCanceled();
                        else completion.TrySetResult(t.Result);
                    },
                    tcs,
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }

    public void Dispose()
    {
        _editor.MouseMove -= OnMouseMove;
        _editor.MouseDown -= OnMouseDown;
        _editor.MouseLeave -= OnMouseLeave;
        _editor.EditorKeyDown -= OnKeyDown;
        _editor.EditorKeyUp -= OnKeyUp;
        _editor.DidScrollChange -= OnScrollChanged;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.DidChangeTextFocus -= OnFocusChanged;
        ClearHoverLink();
        _hoverLinkStyleReg.Dispose();
        ClosePeek();
        _peekVisibleKey.Reset();
    }
}
