using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco GoTo Symbol + Peek View controller: Go to Definition (F12), Declaration, Type Definition,
/// Implementation, and Find/Peek References (Shift+F12 / Alt+F12) with an inline interactive Peek panel.
/// </summary>
internal sealed class NavigationAndPeekController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.gotoController";
    internal static readonly RawContextKey<bool> PeekVisibleKey = new("referenceSearchVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new NavigationAndPeekController(e), EditorContributionInstantiation.Lazy);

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
    private string _peekTitle = string.Empty;
    private List<LocationLink> _peekLocations = [];
    private int _selectedIndex;
    private bool _isOpen;

    private NavigationAndPeekController(CodeEditor editor)
    {
        _editor = editor;
        _peekVisibleKey = PeekVisibleKey.BindTo(editor.ContextKeyService);
    }

    public bool IsPeekOpen => _isOpen;
    public IReadOnlyList<LocationLink> PeekLocations => _peekLocations;

    public async Task GoToDefinitionAsync(bool peek)
    {
        if (_editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DefinitionProvider.Ordered(_editor.Model))
        {
            var r = await p.ProvideDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
            if (r is not null) results.AddRange(r);
        }
        HandleLocations("Definitions", results, forcePeek: peek);
    }

    public async Task GoToDeclarationAsync()
    {
        if (_editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DeclarationProvider.Ordered(_editor.Model))
        {
            var r = await p.ProvideDeclaration(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
            if (r is not null) results.AddRange(r);
        }
        HandleLocations("Declarations", results, forcePeek: false);
    }

    public async Task GoToTypeDefinitionAsync()
    {
        if (_editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.TypeDefinitionProvider.Ordered(_editor.Model))
        {
            var r = await p.ProvideTypeDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
            if (r is not null) results.AddRange(r);
        }
        HandleLocations("Type Definitions", results, forcePeek: false);
    }

    public async Task GoToImplementationAsync()
    {
        if (_editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.ImplementationProvider.Ordered(_editor.Model))
        {
            var r = await p.ProvideImplementation(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
            if (r is not null) results.AddRange(r);
        }
        HandleLocations("Implementations", results, forcePeek: false);
    }

    public async Task FindReferencesAsync()
    {
        if (_editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        var ctx = new ReferenceContext(IncludeDeclaration: true);
        foreach (var p in _editor.LanguageFeatures.ReferenceProvider.Ordered(_editor.Model))
        {
            var r = await p.ProvideReferences(_editor.Model, pos, ctx, CancellationToken.None).ConfigureAwait(false);
            if (r is not null) results.AddRange(r.Select(static l => (LocationLink)l));
        }
        HandleLocations("References", results, forcePeek: true);
    }

    public void JumpTo(int index)
    {
        if (index < 0 || index >= _peekLocations.Count) return;
        var loc = _peekLocations[index];
        var target = loc.TargetSelectionRange ?? loc.Range;
        _editor.SetSelection(new TextSelection(target.StartLineNumber, target.StartColumn, target.EndLineNumber, target.EndColumn), "goto");
        _editor.RevealRangeInCenter(target);
        ClosePeek();
    }

    public void ClosePeek()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _peekLocations.Clear();
        _peekVisibleKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private void HandleLocations(string title, List<LocationLink> locations, bool forcePeek)
    {
        if (locations.Count == 0) return;
        RunOnUi(() =>
        {
            if (!forcePeek && locations.Count == 1)
            {
                var target = locations[0].TargetSelectionRange ?? locations[0].Range;
                _editor.SetSelection(new TextSelection(target.StartLineNumber, target.StartColumn, target.EndLineNumber, target.EndColumn), "goto");
                _editor.RevealRangeInCenter(target);
                ClosePeek();
                return;
            }

            _peekTitle = $"{title} ({locations.Count})";
            _peekLocations = locations;
            _selectedIndex = 0;
            _isOpen = true;
            _peekVisibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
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

    private void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        ClosePeek();
        _peekVisibleKey.Reset();
    }
}
