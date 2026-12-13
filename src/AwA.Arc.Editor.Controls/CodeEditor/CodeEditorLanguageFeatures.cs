using AwAUI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Tokens;

namespace AwA.Arc;

/// <summary>Well-known completion source tags used to distinguish local offline completions from external/LSP providers.</summary>
public static class CodeEditorCompletionSources
{
    public const string Local = "local";
    public const string External = "external";
}

/// <summary>Public syntax/semantic token span with the actual resolved foreground color rendered by <see cref="CodeEditor"/>.</summary>
public readonly record struct CodeEditorTokenSpan(
    int StartOffset,
    int EndOffset,
    Color Foreground,
    bool Bold,
    bool Italic,
    bool Underline,
    bool Strikethrough,
    int ColorId,
    bool IsDefaultForeground);

/// <summary>Public completion item kind mirroring Monaco's <c>CompletionItemKind</c>.</summary>
public enum CodeEditorCompletionKind
{
    Method,
    Function,
    Constructor,
    Field,
    Variable,
    Class,
    Struct,
    Interface,
    Module,
    Property,
    Event,
    Operator,
    Unit,
    Value,
    Constant,
    Enum,
    EnumMember,
    Keyword,
    Text,
    Color,
    File,
    Reference,
    Folder,
    TypeParameter,
    Snippet,
}

/// <summary>Public completion trigger kind mirroring Monaco's <c>CompletionTriggerKind</c>.</summary>
public enum CodeEditorCompletionTriggerKind
{
    Invoke = 0,
    TriggerCharacter = 1,
    TriggerForIncompleteCompletions = 2,
}

/// <summary>Context passed to public <see cref="ICodeEditorCompletionProvider"/> implementations.</summary>
public sealed record CodeEditorCompletionContext(
    Uri Resource,
    string LanguageId,
    TextPosition Position,
    string WordUntilPosition,
    int WordStartColumn,
    CodeEditorCompletionTriggerKind TriggerKind,
    string? TriggerCharacter,
    int DocumentVersion);

/// <summary>Public completion item model used for registering providers and observing active suggestions without reflection.</summary>
public sealed record CodeEditorCompletionItem
{
    public required string Label { get; init; }
    public string? InsertText { get; init; }
    public CodeEditorCompletionKind Kind { get; init; } = CodeEditorCompletionKind.Text;
    public string? Detail { get; init; }
    public string? Documentation { get; init; }
    public string? SortText { get; init; }
    public string? FilterText { get; init; }
    public bool Preselect { get; init; }
    public TextRange? ReplaceRange { get; init; }
    public bool IsSnippet { get; init; }
    public string SourceTag { get; init; } = CodeEditorCompletionSources.External;
}

/// <summary>Public completion provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorCompletionProvider
{
    string ProviderId { get; }
    IReadOnlyList<string>? TriggerCharacters => null;
    ValueTask<IReadOnlyList<CodeEditorCompletionItem>?> ProvideCompletionsAsync(
        EditorDocument document,
        CodeEditorCompletionContext context,
        CancellationToken cancellationToken);
}

internal static class CodeEditorCompletionMapping
{
    public static CompletionItemKind ToInternalKind(CodeEditorCompletionKind kind) => kind switch
    {
        CodeEditorCompletionKind.Method => CompletionItemKind.Method,
        CodeEditorCompletionKind.Function => CompletionItemKind.Function,
        CodeEditorCompletionKind.Constructor => CompletionItemKind.Constructor,
        CodeEditorCompletionKind.Field => CompletionItemKind.Field,
        CodeEditorCompletionKind.Variable => CompletionItemKind.Variable,
        CodeEditorCompletionKind.Class => CompletionItemKind.Class,
        CodeEditorCompletionKind.Struct => CompletionItemKind.Struct,
        CodeEditorCompletionKind.Interface => CompletionItemKind.Interface,
        CodeEditorCompletionKind.Module => CompletionItemKind.Module,
        CodeEditorCompletionKind.Property => CompletionItemKind.Property,
        CodeEditorCompletionKind.Event => CompletionItemKind.Event,
        CodeEditorCompletionKind.Operator => CompletionItemKind.Operator,
        CodeEditorCompletionKind.Unit => CompletionItemKind.Unit,
        CodeEditorCompletionKind.Value => CompletionItemKind.Value,
        CodeEditorCompletionKind.Constant => CompletionItemKind.Constant,
        CodeEditorCompletionKind.Enum => CompletionItemKind.Enum,
        CodeEditorCompletionKind.EnumMember => CompletionItemKind.EnumMember,
        CodeEditorCompletionKind.Keyword => CompletionItemKind.Keyword,
        CodeEditorCompletionKind.Text => CompletionItemKind.Text,
        CodeEditorCompletionKind.Color => CompletionItemKind.Color,
        CodeEditorCompletionKind.File => CompletionItemKind.File,
        CodeEditorCompletionKind.Reference => CompletionItemKind.Reference,
        CodeEditorCompletionKind.Folder => CompletionItemKind.Folder,
        CodeEditorCompletionKind.TypeParameter => CompletionItemKind.TypeParameter,
        CodeEditorCompletionKind.Snippet => CompletionItemKind.Snippet,
        _ => CompletionItemKind.Text,
    };

    public static CodeEditorCompletionKind FromInternalKind(CompletionItemKind kind) => kind switch
    {
        CompletionItemKind.Method => CodeEditorCompletionKind.Method,
        CompletionItemKind.Function => CodeEditorCompletionKind.Function,
        CompletionItemKind.Constructor => CodeEditorCompletionKind.Constructor,
        CompletionItemKind.Field => CodeEditorCompletionKind.Field,
        CompletionItemKind.Variable => CodeEditorCompletionKind.Variable,
        CompletionItemKind.Class => CodeEditorCompletionKind.Class,
        CompletionItemKind.Struct => CodeEditorCompletionKind.Struct,
        CompletionItemKind.Interface => CodeEditorCompletionKind.Interface,
        CompletionItemKind.Module => CodeEditorCompletionKind.Module,
        CompletionItemKind.Property => CodeEditorCompletionKind.Property,
        CompletionItemKind.Event => CodeEditorCompletionKind.Event,
        CompletionItemKind.Operator => CodeEditorCompletionKind.Operator,
        CompletionItemKind.Unit => CodeEditorCompletionKind.Unit,
        CompletionItemKind.Value => CodeEditorCompletionKind.Value,
        CompletionItemKind.Constant => CodeEditorCompletionKind.Constant,
        CompletionItemKind.Enum => CodeEditorCompletionKind.Enum,
        CompletionItemKind.EnumMember => CodeEditorCompletionKind.EnumMember,
        CompletionItemKind.Keyword => CodeEditorCompletionKind.Keyword,
        CompletionItemKind.Text => CodeEditorCompletionKind.Text,
        CompletionItemKind.Color => CodeEditorCompletionKind.Color,
        CompletionItemKind.File => CodeEditorCompletionKind.File,
        CompletionItemKind.Reference => CodeEditorCompletionKind.Reference,
        CompletionItemKind.Folder => CodeEditorCompletionKind.Folder,
        CompletionItemKind.TypeParameter => CodeEditorCompletionKind.TypeParameter,
        CompletionItemKind.Snippet => CodeEditorCompletionKind.Snippet,
        _ => CodeEditorCompletionKind.Text,
    };

    public static CodeEditorCompletionTriggerKind FromInternalTrigger(CompletionTriggerKind kind) => kind switch
    {
        CompletionTriggerKind.TriggerCharacter => CodeEditorCompletionTriggerKind.TriggerCharacter,
        CompletionTriggerKind.TriggerForIncompleteCompletions => CodeEditorCompletionTriggerKind.TriggerForIncompleteCompletions,
        _ => CodeEditorCompletionTriggerKind.Invoke,
    };

    public static CodeEditorCompletionItem FromInternalItem(CompletionItem item) => new()
    {
        Label = item.Label.Label,
        InsertText = item.InsertText,
        Kind = FromInternalKind(item.Kind),
        Detail = item.Detail ?? item.Label.Detail,
        Documentation = item.Documentation?.Content,
        SortText = item.SortText,
        FilterText = item.FilterText,
        Preselect = item.Preselect,
        ReplaceRange = item.Range.Replace,
        IsSnippet = (item.InsertTextRules & CompletionItemInsertTextRule.InsertAsSnippet) != 0,
        SourceTag = string.Equals(item.ExtensionId, CodeEditorCompletionSources.Local, StringComparison.Ordinal)
            ? CodeEditorCompletionSources.Local
            : CodeEditorCompletionSources.External,
    };
}

public sealed partial class EditorDocument
{
    public event Action<string>? LanguageChanged;

    /// <summary>Updates the document language id, registers its built-in Monarch grammar if available, and resets tokenization.</summary>
    public void SetLanguage(string languageId)
    {
        EnsureOpen();
        ArgumentException.ThrowIfNullOrEmpty(languageId);

        var resolved = BuiltInLanguageSupport.EnsureRegistered(Services, RegisteredLanguages, languageId);
        Services.LanguageService.Codec.Register(resolved);
        BuiltInLanguageSupport.EnsureTokenizerReady(Services, resolved);

        var changed = !string.Equals(LanguageId, resolved, StringComparison.Ordinal);
        LanguageId = resolved;

        if (!string.Equals(Model.GetLanguageId(), resolved, StringComparison.Ordinal))
        {
            Model.SetLanguage(resolved);
        }
        else if (changed)
        {
            Model.Tokenization.ResetTokenization();
        }

        if (changed)
        {
            LanguageChanged?.Invoke(resolved);
        }
    }

    /// <summary>
    /// Registers a document-scoped completion provider that coexists with LSP and other providers attached to this document.
    /// Dispose the returned handle to unregister without affecting other providers.
    /// </summary>
    public IDisposable RegisterCompletionProvider(ICodeEditorCompletionProvider provider, string? languageId = null)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        LanguageSelector selector = string.IsNullOrWhiteSpace(languageId)
            ? new LanguageFilter { Language = "*" }
            : languageId;

        return Services.LanguageFeatures.CompletionProvider.Register(selector, new PublicCompletionProviderAdapter(this, provider));
    }

    private sealed class PublicCompletionProviderAdapter(
        EditorDocument document,
        ICodeEditorCompletionProvider inner) : ICompletionItemProvider
    {
        public string DebugDisplayName => inner.ProviderId;

        public IReadOnlyList<string>? TriggerCharacters => inner.TriggerCharacters;

        public async Task<CompletionList?> ProvideCompletionItems(
            TextModel model,
            TextPosition position,
            CompletionContext context,
            CancellationToken token)
        {
            if (document.IsDisposed || model.IsDisposed()) return null;

            var word = WorkspaceEditApplier.GetWordUntil(model, position);
            var wordStartCol = Math.Max(1, position.Column - word.Length);
            var publicContext = new CodeEditorCompletionContext(
                Resource: document.Resource,
                LanguageId: document.LanguageId,
                Position: position,
                WordUntilPosition: word,
                WordStartColumn: wordStartCol,
                TriggerKind: CodeEditorCompletionMapping.FromInternalTrigger(context.TriggerKind),
                TriggerCharacter: context.TriggerCharacter,
                DocumentVersion: model.GetVersionId());

            var provided = await inner.ProvideCompletionsAsync(document, publicContext, token).ConfigureAwait(false);
            if (provided is null || provided.Count == 0) return null;

            var defaultRange = new TextRange(position.LineNumber, wordStartCol, position.LineNumber, position.Column);
            var items = new List<CompletionItem>(provided.Count);
            for (var i = 0; i < provided.Count; i++)
            {
                var item = provided[i];
                if (string.IsNullOrEmpty(item.Label)) continue;
                var range = item.ReplaceRange ?? defaultRange;
                items.Add(new CompletionItem
                {
                    Label = item.Label,
                    Kind = CodeEditorCompletionMapping.ToInternalKind(item.Kind),
                    Detail = item.Detail,
                    Documentation = string.IsNullOrEmpty(item.Documentation) ? (StringOrMarkdown?)null : new StringOrMarkdown(item.Documentation),
                    SortText = item.SortText,
                    FilterText = item.FilterText,
                    Preselect = item.Preselect,
                    InsertText = item.InsertText ?? item.Label,
                    InsertTextRules = item.IsSnippet ? CompletionItemInsertTextRule.InsertAsSnippet : CompletionItemInsertTextRule.None,
                    Range = range,
                    ExtensionId = item.SourceTag,
                });
            }

            return items.Count > 0 ? new CompletionList(items) : null;
        }
    }
}

public sealed partial class CodeEditor
{
    private readonly Emitter<bool> _onSuggestVisibilityChanged = new();

    /// <summary>Optional host predicate returning true when an active modal/overlay (e.g., command palette or quick input) should suppress editor auto-suggest.</summary>
    public Func<bool>? SuppressSuggestPredicate { get; set; }

    /// <summary>True while the suggest popup widget is currently visible in this view.</summary>
    public bool IsSuggestOpen => GetContribution<SuggestController>(SuggestController.Id)?.IsOpen == true;

    /// <summary>True while the content hover popup widget is currently visible in this view.</summary>
    public bool IsHoverOpen => GetContribution<ContentHoverController>(ContentHoverController.Id)?.IsOpen == true;

    /// <summary>Current hover card Markdown text when <see cref="IsHoverOpen"/> is true, or empty string.</summary>
    public string HoverContentMarkdown => GetContribution<ContentHoverController>(ContentHoverController.Id)?.ContentMarkdown ?? string.Empty;

    /// <summary>Explicitly shows the content hover card at <paramref name="position"/> (or the primary cursor position).</summary>
    public Task ShowHoverAsync(TextPosition? position = null)
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        var targetPos = position ?? GetPosition();
        if (targetPos is not { } pos) return Task.CompletedTask;
        return GetContribution<ContentHoverController>(ContentHoverController.Id)?.ShowAtAsync(pos)
            ?? Task.CompletedTask;
    }

    /// <summary>Closes the content hover popup widget if currently open.</summary>
    public void HideHover() => GetContribution<ContentHoverController>(ContentHoverController.Id)?.Hide();

    /// <summary>True while platform IME composition preedit is active in this view.</summary>
    public bool IsImeComposing => _surface.TextInputClient.IsComposing;

    /// <summary>True when semantic tokens have been populated on the active document model.</summary>
    public bool HasSemanticTokens => !Model.IsDisposed() && Model.Tokenization.HasSomeSemanticTokens();

    /// <summary>Currently highlighted completion item when the suggest popup is open, or null.</summary>
    public CodeEditorCompletionItem? SelectedSuggestion =>
        GetContribution<SuggestController>(SuggestController.Id)?.SelectedItem is { } item
            ? CodeEditorCompletionMapping.FromInternalItem(item)
            : null;

    /// <summary>Raised when this view's suggest popup opens or closes.</summary>
    public event Action<bool>? SuggestVisibilityChanged
    {
        add
        {
            if (value is not null) _onSuggestVisibilityChanged.Add(value);
        }
        remove
        {
            if (value is not null) _onSuggestVisibilityChanged.Remove(value);
        }
    }

    internal void NotifySuggestVisibilityChanged(bool isOpen) => _onSuggestVisibilityChanged.Fire(isOpen);

    /// <summary>Explicitly triggers the suggest widget (equivalent to Ctrl+Space).</summary>
    public Task TriggerSuggestAsync()
    {
        if (!_attached || IsEffectiveReadOnly) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<SuggestController>(SuggestController.Id)?.TriggerAsync(CompletionTriggerKind.Invoke, null)
            ?? Task.CompletedTask;
    }

    /// <summary>Closes the suggest widget if currently open.</summary>
    public void HideSuggest() => GetContribution<SuggestController>(SuggestController.Id)?.Hide();

    /// <summary>Returns a snapshot of the currently visible filtered completion items in display order.</summary>
    public IReadOnlyList<CodeEditorCompletionItem> GetVisibleSuggestions() =>
        GetContribution<SuggestController>(SuggestController.Id)?.GetVisibleItemsSnapshot() ?? [];

    /// <summary>Returns whether accurate syntax tokens have been computed for the 1-based model line.</summary>
    public bool HasAccurateTokensForLine(int lineNumber)
    {
        if (Model.IsDisposed() || lineNumber < 1 || lineNumber > Model.GetLineCount()) return false;
        return Model.Tokenization.HasAccurateTokensForLine(lineNumber);
    }

    /// <summary>
    /// Returns the tokenized spans and actual resolved foreground colors for a 1-based model line.
    /// Uses the same active theme palette as the editor's rendered text layer.
    /// </summary>
    public IReadOnlyList<CodeEditorTokenSpan> GetLineTokenSpans(int lineNumber, bool forceTokenization = true)
    {
        if (Model.IsDisposed() || lineNumber < 1 || lineNumber > Model.GetLineCount())
        {
            return [];
        }

        if (forceTokenization)
        {
            Model.Tokenization.ForceTokenization(lineNumber);
        }

        var tokens = Model.Tokenization.GetLineTokens(lineNumber);
        var count = tokens.GetCount();
        if (count == 0) return [];

        var defaultFg = _surface.Palette.Foreground;
        var result = new List<CodeEditorTokenSpan>(count);
        var start = 0;
        for (var i = 0; i < count; i++)
        {
            var end = tokens.GetEndOffset(i);
            var presentation = tokens.GetPresentation(i);
            var colorId = (int)presentation.Foreground;
            var resolvedColor = _surface.ResolveTokenColor(colorId);
            result.Add(new CodeEditorTokenSpan(
                StartOffset: start,
                EndOffset: end,
                Foreground: resolvedColor,
                Bold: presentation.Bold,
                Italic: presentation.Italic,
                Underline: presentation.Underline,
                Strikethrough: presentation.Strikethrough,
                ColorId: colorId,
                IsDefaultForeground: colorId <= 1));
            start = end;
        }

        return result;
    }
}
