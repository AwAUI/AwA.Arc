using AwA.Arc.Editor;
using AwA.Arc.Editor.Platform;

namespace AwA.Arc;

internal enum EditorContributionInstantiation
{
    Eager,
    AfterFirstRender,
    BeforeFirstInteraction,
    Eventually,
    Lazy,
}

internal interface ICodeEditorContribution : IDisposable
{
    object? SaveViewState() => null;
    void RestoreViewState(object? state) { }
}

internal sealed record EditorContributionDescription(
    string Id,
    Func<CodeEditor, ICodeEditorContribution> Create,
    EditorContributionInstantiation Instantiation = EditorContributionInstantiation.Eager);

internal sealed record EditorKeybinding(int Primary)
{
    public IReadOnlyList<int>? Secondary { get; init; }
    public PlatformKeybindings? Mac { get; init; }
    public PlatformKeybindings? Win { get; init; }
    public PlatformKeybindings? Linux { get; init; }
    public ContextKeyExpression? When { get; init; }
    public int Weight { get; init; } = KeybindingWeight.EditorContrib;
    public object? Args { get; init; }
}

internal abstract class EditorCommand
{
    protected EditorCommand(string id, ContextKeyExpression? precondition, IReadOnlyList<EditorKeybinding>? keybindings)
    {
        Id = id;
        Precondition = precondition;
        Keybindings = keybindings ?? [];
    }

    public string Id { get; }
    public ContextKeyExpression? Precondition { get; }
    public IReadOnlyList<EditorKeybinding> Keybindings { get; }

    public abstract Task RunEditorCommand(CodeEditor editor, object? args);

    public static EditorCommand Create(string id, ContextKeyExpression? precondition, Func<CodeEditor, object?, Task> run, params EditorKeybinding[] keybindings) =>
        new DelegateCommand(id, precondition, keybindings, run);

    public static EditorCommand Create(string id, ContextKeyExpression? precondition, Action<CodeEditor, object?> run, params EditorKeybinding[] keybindings) =>
        new DelegateCommand(id, precondition, keybindings, (editor, args) =>
        {
            run(editor, args);
            return Task.CompletedTask;
        });

    public static EditorCommand BindToContribution<T>(
        string contributionId,
        string id,
        ContextKeyExpression? precondition,
        Action<T, object?> handler,
        params EditorKeybinding[] keybindings)
        where T : class, ICodeEditorContribution =>
        new DelegateCommand(id, precondition, keybindings, (editor, args) =>
        {
            if (editor.GetContribution<T>(contributionId) is { } controller)
            {
                handler(controller, args);
            }
            return Task.CompletedTask;
        });

    private sealed class DelegateCommand(string id, ContextKeyExpression? precondition, IReadOnlyList<EditorKeybinding> keybindings, Func<CodeEditor, object?, Task> run)
        : EditorCommand(id, precondition, keybindings)
    {
        public override Task RunEditorCommand(CodeEditor editor, object? args) => run(editor, args);
    }
}

internal abstract class EditorAction : EditorCommand
{
    protected EditorAction(string id, string label, string? alias, ContextKeyExpression? precondition, IReadOnlyList<EditorKeybinding>? keybindings)
        : base(id, precondition, keybindings)
    {
        Label = label;
        Alias = alias ?? label;
    }

    public string Label { get; }
    public string Alias { get; }
    public sealed override Task RunEditorCommand(CodeEditor editor, object? args) => Run(editor, args);
    public abstract Task Run(CodeEditor editor, object? args);

    public static EditorAction Create(string id, string label, ContextKeyExpression? precondition, Func<CodeEditor, object?, Task> run, params EditorKeybinding[] keybindings) =>
        new DelegateAction(id, label, precondition, keybindings, run);

    public static EditorAction Create(string id, string label, ContextKeyExpression? precondition, Action<CodeEditor, object?> run, params EditorKeybinding[] keybindings) =>
        new DelegateAction(id, label, precondition, keybindings, (editor, args) =>
        {
            run(editor, args);
            return Task.CompletedTask;
        });

    private sealed class DelegateAction(string id, string label, ContextKeyExpression? precondition, IReadOnlyList<EditorKeybinding> keybindings, Func<CodeEditor, object?, Task> run)
        : EditorAction(id, label, null, precondition, keybindings)
    {
        public override Task Run(CodeEditor editor, object? args) => run(editor, args);
    }
}

internal sealed class CodeEditorAction(CodeEditor editor, EditorAction action)
{
    public string Id => action.Id;
    public string Label => action.Label;
    public string Alias => action.Alias;
    public ContextKeyExpression? Precondition => action.Precondition;
    public bool IsSupported() => editor.ContextKeyService.ContextMatchesRules(action.Precondition);
    public Task Run(object? args = null) => IsSupported() ? action.RunEditorCommand(editor, args) : Task.CompletedTask;
}

internal static class EditorHandler
{
    public const string CompositionStart = "compositionStart";
    public const string CompositionEnd = "compositionEnd";
    public const string Type = "type";
    public const string ReplacePreviousChar = "replacePreviousChar";
    public const string CompositionType = "compositionType";
    public const string Paste = "paste";
    public const string Cut = "cut";
}

internal sealed record TypePayload(string Text);
internal sealed record ReplacePreviousCharPayload(string Text, int ReplaceCharCnt);
internal sealed record CompositionTypePayload(string Text, int ReplacePrevCharCnt, int ReplaceNextCharCnt, int PositionDelta);
internal sealed record PastePayload(string Text)
{
    public bool PasteOnNewLine { get; init; }
    public IReadOnlyList<string>? MulticursorText { get; init; }
    public bool IsBlock { get; init; }
}
