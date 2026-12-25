using AwAUI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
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

/// <summary>Public reflection-free CodeLens model shown above a declaration line.</summary>
public sealed record CodeEditorCodeLens(
    TextRange Range,
    CodeEditorCommand? Command = null,
    string? Id = null);

/// <summary>Public reflection-free target location passed to <see cref="CodeEditor.OnNavigateLocation"/> and <see cref="CodeEditor.OnShowReferences"/>.</summary>
public sealed record CodeEditorLocationLink(
    Uri Uri,
    TextRange Range,
    TextRange? OriginSelectionRange = null,
    TextRange? TargetSelectionRange = null);

/// <summary>Public CodeLens provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorCodeLensProvider
{
    /// <summary>Raised when CodeLenses for the document should be refreshed.</summary>
    event Action? Changed { add { } remove { } }

    ValueTask<IReadOnlyList<CodeEditorCodeLens>?> ProvideCodeLensesAsync(
        EditorDocument document,
        CancellationToken cancellationToken);
}

/// <summary>Public reflection-free hover payload returned by <see cref="ICodeEditorHoverProvider"/>.</summary>
public sealed record CodeEditorHover(
    string Markdown,
    TextRange? Range = null);

/// <summary>Public hover provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorHoverProvider
{
    ValueTask<CodeEditorHover?> ProvideHoverAsync(
        EditorDocument document,
        TextPosition position,
        CancellationToken cancellationToken);
}

/// <summary>Public Go-to-Definition provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorDefinitionProvider
{
    ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDefinitionAsync(
        EditorDocument document,
        TextPosition position,
        CancellationToken cancellationToken);
}

/// <summary>Public Go-to-Type-Definition provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorTypeDefinitionProvider
{
    ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideTypeDefinitionAsync(
        EditorDocument document,
        TextPosition position,
        CancellationToken cancellationToken);
}

/// <summary>Public Go-to-Implementation provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorImplementationProvider
{
    ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideImplementationAsync(
        EditorDocument document,
        TextPosition position,
        CancellationToken cancellationToken);
}

/// <summary>Public Go-to-Declaration provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorDeclarationProvider
{
    ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDeclarationAsync(
        EditorDocument document,
        TextPosition position,
        CancellationToken cancellationToken);
}

/// <summary>Public Find-References provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorReferenceProvider
{
    ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideReferencesAsync(
        EditorDocument document,
        TextPosition position,
        bool includeDeclaration,
        CancellationToken cancellationToken);
}

/// <summary>Public inlay hint kind mirroring LSP / Monaco <c>InlayHintKind</c>.</summary>
public enum CodeEditorInlayHintKind
{
    Other = 0,
    Type = 1,
    Parameter = 2,
}

/// <summary>Public reflection-free inlay hint model rendered inline inside a line.</summary>
public sealed record CodeEditorInlayHint(
    TextPosition Position,
    string Label,
    CodeEditorInlayHintKind Kind = CodeEditorInlayHintKind.Other,
    bool PaddingLeft = false,
    bool PaddingRight = false,
    string? Tooltip = null);

/// <summary>Public inlay hints provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorInlayHintsProvider
{
    /// <summary>Raised when inlay hints for the document should be refreshed.</summary>
    event Action? Changed { add { } remove { } }

    ValueTask<IReadOnlyList<CodeEditorInlayHint>?> ProvideInlayHintsAsync(
        EditorDocument document,
        TextRange range,
        CancellationToken cancellationToken);
}

/// <summary>Public reflection-free parameter descriptor within a callable signature.</summary>
public sealed record CodeEditorParameterInformation(
    string Label,
    string? Documentation = null);

/// <summary>Public reflection-free callable signature displayed in parameter hints.</summary>
public sealed record CodeEditorSignatureInformation(
    string Label,
    string? Documentation = null,
    IReadOnlyList<CodeEditorParameterInformation>? Parameters = null,
    int? ActiveParameter = null);

/// <summary>Public reflection-free signature help payload returned by <see cref="ICodeEditorSignatureHelpProvider"/>.</summary>
public sealed record CodeEditorSignatureHelp(
    IReadOnlyList<CodeEditorSignatureInformation> Signatures,
    int ActiveSignature = 0,
    int ActiveParameter = 0);

/// <summary>Public reflection-free semantic tokens legend mirroring LSP / Monaco <c>SemanticTokensLegend</c>.</summary>
public sealed record CodeEditorSemanticTokensLegend(
    IReadOnlyList<string> TokenTypes,
    IReadOnlyList<string> TokenModifiers);

/// <summary>Public reflection-free semantic tokens payload (5 uint values per token: deltaLine, deltaStart, length, tokenType, tokenModifiers).</summary>
public sealed record CodeEditorSemanticTokens(
    uint[] Data,
    string? ResultId = null);

/// <summary>Public document semantic tokens provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorSemanticTokensProvider
{
    event Action? Changed { add { } remove { } }

    CodeEditorSemanticTokensLegend Legend { get; }

    ValueTask<CodeEditorSemanticTokens?> ProvideDocumentSemanticTokensAsync(
        EditorDocument document,
        CancellationToken cancellationToken);
}

/// <summary>Public signature help (parameter hints) provider contract registered on an <see cref="EditorDocument"/>.</summary>
public interface ICodeEditorSignatureHelpProvider
{
    IReadOnlyList<string>? TriggerCharacters => null;
    IReadOnlyList<string>? RetriggerCharacters => null;

    ValueTask<CodeEditorSignatureHelp?> ProvideSignatureHelpAsync(
        EditorDocument document,
        TextPosition position,
        string? triggerCharacter,
        bool isRetrigger,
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

    /// <summary>
    /// Registers a document-scoped CodeLens provider that coexists with LSP and other providers attached to this document.
    /// Dispose the returned handle to unregister without affecting other providers.
    /// </summary>
    public IDisposable RegisterCodeLensProvider(ICodeEditorCodeLensProvider provider, string? languageId = null)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        LanguageSelector selector = string.IsNullOrWhiteSpace(languageId)
            ? new LanguageFilter { Language = "*" }
            : languageId;

        var adapter = new PublicCodeLensProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.CodeLensProvider.Register(selector, adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            registration.Dispose();
            adapter.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped hover provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterHoverProvider(ICodeEditorHoverProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicHoverProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.HoverProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped definition provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterDefinitionProvider(ICodeEditorDefinitionProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicDefinitionProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.DefinitionProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped type definition provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterTypeDefinitionProvider(ICodeEditorTypeDefinitionProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicTypeDefinitionProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.TypeDefinitionProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped implementation provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterImplementationProvider(ICodeEditorImplementationProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicImplementationProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.ImplementationProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped declaration provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterDeclarationProvider(ICodeEditorDeclarationProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicDeclarationProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.DeclarationProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped reference provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterReferenceProvider(ICodeEditorReferenceProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicReferenceProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.ReferenceProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped inlay hints provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterInlayHintsProvider(ICodeEditorInlayHintsProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicInlayHintsProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.InlayHintsProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped signature help (parameter hints) provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterSignatureHelpProvider(ICodeEditorSignatureHelpProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicSignatureHelpProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.SignatureHelpProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    /// <summary>
    /// Registers a document-scoped semantic tokens provider strictly scoped to this document's URI.
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public IDisposable RegisterSemanticTokensProvider(ICodeEditorSemanticTokensProvider provider)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(provider);

        var adapter = new PublicSemanticTokensProviderAdapter(this, provider);
        var registration = Services.LanguageFeatures.DocumentSemanticTokensProvider.Register(CreateDocumentScopedSelector(), adapter);
        return RegistrationDisposable.ToDisposable(() =>
        {
            adapter.Dispose();
            registration.Dispose();
        });
    }

    private LanguageSelector CreateDocumentScopedSelector()
    {
        var scheme = LanguageSelector.GetScheme(Resource);
        var fsPath = LanguageSelector.FsPath(Resource);
        if (!string.IsNullOrEmpty(scheme) && !string.IsNullOrEmpty(fsPath))
        {
            return new LanguageFilter
            {
                Language = "*",
                Scheme = scheme,
                Pattern = fsPath,
                HasAccessToAllModels = true,
            };
        }
        return new LanguageFilter { Language = "*", HasAccessToAllModels = true };
    }

    private static IReadOnlyList<LocationLink>? ConvertLocationLinks(IReadOnlyList<CodeEditorLocationLink>? provided)
    {
        if (provided is null || provided.Count == 0) return null;
        var result = new List<LocationLink>(provided.Count);
        for (var i = 0; i < provided.Count; i++)
        {
            var item = provided[i];
            if (item.Uri is null) continue;
            result.Add(new LocationLink(item.Uri, item.Range)
            {
                OriginSelectionRange = item.OriginSelectionRange,
                TargetSelectionRange = item.TargetSelectionRange,
            });
        }
        return result.Count > 0 ? result : null;
    }

    private sealed class PublicHoverProviderAdapter(EditorDocument document, ICodeEditorHoverProvider inner) : IHoverProvider, IDisposable
    {
        private bool _disposed;

        public async Task<Hover?> ProvideHover(TextModel model, TextPosition position, CancellationToken token, HoverContext? context = null)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideHoverAsync(document, position, token).ConfigureAwait(false);
            if (_disposed || provided is null || string.IsNullOrWhiteSpace(provided.Markdown)) return null;
            return new Hover([new MarkdownString(provided.Markdown) { IsTrusted = false }]) { Range = provided.Range };
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicDefinitionProviderAdapter(EditorDocument document, ICodeEditorDefinitionProvider inner) : IDefinitionProvider, IDisposable
    {
        private bool _disposed;

        public async Task<IReadOnlyList<LocationLink>?> ProvideDefinition(TextModel model, TextPosition position, CancellationToken token)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideDefinitionAsync(document, position, token).ConfigureAwait(false);
            return _disposed ? null : ConvertLocationLinks(provided);
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicTypeDefinitionProviderAdapter(EditorDocument document, ICodeEditorTypeDefinitionProvider inner) : ITypeDefinitionProvider, IDisposable
    {
        private bool _disposed;

        public async Task<IReadOnlyList<LocationLink>?> ProvideTypeDefinition(TextModel model, TextPosition position, CancellationToken token)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideTypeDefinitionAsync(document, position, token).ConfigureAwait(false);
            return _disposed ? null : ConvertLocationLinks(provided);
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicImplementationProviderAdapter(EditorDocument document, ICodeEditorImplementationProvider inner) : IImplementationProvider, IDisposable
    {
        private bool _disposed;

        public async Task<IReadOnlyList<LocationLink>?> ProvideImplementation(TextModel model, TextPosition position, CancellationToken token)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideImplementationAsync(document, position, token).ConfigureAwait(false);
            return _disposed ? null : ConvertLocationLinks(provided);
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicDeclarationProviderAdapter(EditorDocument document, ICodeEditorDeclarationProvider inner) : IDeclarationProvider, IDisposable
    {
        private bool _disposed;

        public async Task<IReadOnlyList<LocationLink>?> ProvideDeclaration(TextModel model, TextPosition position, CancellationToken token)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideDeclarationAsync(document, position, token).ConfigureAwait(false);
            return _disposed ? null : ConvertLocationLinks(provided);
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicReferenceProviderAdapter(EditorDocument document, ICodeEditorReferenceProvider inner) : IReferenceProvider, IDisposable
    {
        private bool _disposed;

        public async Task<IReadOnlyList<Location>?> ProvideReferences(TextModel model, TextPosition position, ReferenceContext context, CancellationToken token)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideReferencesAsync(document, position, context.IncludeDeclaration, token).ConfigureAwait(false);
            if (_disposed || provided is null || provided.Count == 0) return null;
            var result = new List<Location>(provided.Count);
            for (var i = 0; i < provided.Count; i++)
            {
                var item = provided[i];
                if (item.Uri is null) continue;
                result.Add(new Location(item.Uri, item.Range));
            }
            return result.Count > 0 ? result : null;
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicInlayHintsProviderAdapter : IInlayHintsProvider, IDisposable
    {
        private readonly EditorDocument _document;
        private readonly ICodeEditorInlayHintsProvider _inner;
        private readonly Action _onInnerChanged;
        private bool _disposed;

        public PublicInlayHintsProviderAdapter(EditorDocument document, ICodeEditorInlayHintsProvider inner)
        {
            _document = document;
            _inner = inner;
            _onInnerChanged = () =>
            {
                if (!_disposed) DidChangeInlayHints?.Invoke();
            };
            _inner.Changed += _onInnerChanged;
        }

        public event Action? DidChangeInlayHints;

        public async Task<InlayHintList?> ProvideInlayHints(TextModel model, TextRange range, CancellationToken token)
        {
            if (_disposed || _document.IsDisposed || model.IsDisposed() || model.Uri != _document.Resource) return null;
            var provided = await _inner.ProvideInlayHintsAsync(_document, range, token).ConfigureAwait(false);
            if (_disposed || provided is null || provided.Count == 0) return null;

            var hints = new List<InlayHint>(provided.Count);
            for (var i = 0; i < provided.Count; i++)
            {
                var item = provided[i];
                if (string.IsNullOrEmpty(item.Label)) continue;
                InlayHintKind? kind = item.Kind switch
                {
                    CodeEditorInlayHintKind.Type => InlayHintKind.Type,
                    CodeEditorInlayHintKind.Parameter => InlayHintKind.Parameter,
                    _ => null,
                };
                hints.Add(new InlayHint(item.Position)
                {
                    Label = item.Label,
                    Kind = kind,
                    PaddingLeft = item.PaddingLeft,
                    PaddingRight = item.PaddingRight,
                    Tooltip = string.IsNullOrEmpty(item.Tooltip) ? (StringOrMarkdown?)null : new StringOrMarkdown(item.Tooltip),
                });
            }

            return hints.Count > 0 ? new InlayHintList(hints) : null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _inner.Changed -= _onInnerChanged;
            DidChangeInlayHints = null;
        }
    }

    private sealed class PublicSemanticTokensProviderAdapter : IDocumentSemanticTokensProvider, IDisposable
    {
        private readonly EditorDocument _document;
        private readonly ICodeEditorSemanticTokensProvider _inner;
        private readonly Action _onInnerChanged;
        private bool _disposed;

        public PublicSemanticTokensProviderAdapter(EditorDocument document, ICodeEditorSemanticTokensProvider inner)
        {
            _document = document;
            _inner = inner;
            _onInnerChanged = () =>
            {
                if (!_disposed) DidChange?.Invoke();
            };
            _inner.Changed += _onInnerChanged;
        }

        public event Action? DidChange;

        public SemanticTokensLegend GetLegend()
        {
            var legend = _inner.Legend;
            return new SemanticTokensLegend(
                legend?.TokenTypes ?? [],
                legend?.TokenModifiers ?? []);
        }

        public async Task<SemanticTokensOrEdits?> ProvideDocumentSemanticTokens(
            TextModel model,
            string? lastResultId,
            CancellationToken token)
        {
            if (_disposed || _document.IsDisposed || model.IsDisposed() || model.Uri != _document.Resource)
                return null;

            var provided = await _inner.ProvideDocumentSemanticTokensAsync(_document, token).ConfigureAwait(false);
            if (_disposed || provided is null || provided.Data is null || provided.Data.Length == 0)
                return null;

            return new SemanticTokens(provided.Data) { ResultId = provided.ResultId };
        }

        public void ReleaseDocumentSemanticTokens(string? resultId)
        {
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _inner.Changed -= _onInnerChanged;
            DidChange = null;
        }
    }

    private sealed class PublicSignatureHelpProviderAdapter(EditorDocument document, ICodeEditorSignatureHelpProvider inner)
        : ISignatureHelpProvider, IDisposable
    {
        private bool _disposed;

        public IReadOnlyList<string>? SignatureHelpTriggerCharacters => inner.TriggerCharacters;
        public IReadOnlyList<string>? SignatureHelpRetriggerCharacters => inner.RetriggerCharacters;

        public async Task<SignatureHelpResult?> ProvideSignatureHelp(
            TextModel model,
            TextPosition position,
            CancellationToken token,
            SignatureHelpContext context)
        {
            if (_disposed || document.IsDisposed || model.IsDisposed() || model.Uri != document.Resource) return null;
            var provided = await inner.ProvideSignatureHelpAsync(
                document,
                position,
                context.TriggerCharacter,
                context.IsRetrigger,
                token).ConfigureAwait(false);
            if (_disposed || provided is null || provided.Signatures is null || provided.Signatures.Count == 0) return null;

            var sigs = new List<SignatureInformation>(provided.Signatures.Count);
            for (var i = 0; i < provided.Signatures.Count; i++)
            {
                var s = provided.Signatures[i];
                if (string.IsNullOrEmpty(s.Label)) continue;
                var paramList = s.Parameters is { Count: > 0 } ps
                    ? ConvertParameters(ps)
                    : Array.Empty<ParameterInformation>();
                sigs.Add(new SignatureInformation(s.Label, paramList)
                {
                    Documentation = string.IsNullOrEmpty(s.Documentation) ? (StringOrMarkdown?)null : new StringOrMarkdown(s.Documentation),
                    ActiveParameter = s.ActiveParameter,
                });
            }

            if (sigs.Count == 0) return null;
            return new SignatureHelpResult(new SignatureHelp(sigs, provided.ActiveSignature, provided.ActiveParameter));
        }

        private static ParameterInformation[] ConvertParameters(IReadOnlyList<CodeEditorParameterInformation> parameters)
        {
            var result = new ParameterInformation[parameters.Count];
            for (var i = 0; i < parameters.Count; i++)
            {
                var p = parameters[i];
                result[i] = new ParameterInformation
                {
                    Label = p.Label,
                    Documentation = string.IsNullOrEmpty(p.Documentation) ? (StringOrMarkdown?)null : new StringOrMarkdown(p.Documentation),
                };
            }
            return result;
        }

        public void Dispose() => _disposed = true;
    }

    private sealed class PublicCodeLensProviderAdapter : ICodeLensProvider, IDisposable
    {
        private readonly EditorDocument _document;
        private readonly ICodeEditorCodeLensProvider _inner;
        private readonly Action _onInnerChanged;
        private bool _disposed;

        public PublicCodeLensProviderAdapter(EditorDocument document, ICodeEditorCodeLensProvider inner)
        {
            _document = document;
            _inner = inner;
            _onInnerChanged = () =>
            {
                if (!_disposed) DidChange?.Invoke(this);
            };
            _inner.Changed += _onInnerChanged;
        }

        public event Action<ICodeLensProvider>? DidChange;

        public async Task<CodeLensList?> ProvideCodeLenses(TextModel model, CancellationToken token)
        {
            if (_disposed || _document.IsDisposed || model.IsDisposed()) return null;

            var provided = await _inner.ProvideCodeLensesAsync(_document, token).ConfigureAwait(false);
            if (_disposed || provided is null || provided.Count == 0) return null;

            var lenses = new List<CodeLens>(provided.Count);
            for (var i = 0; i < provided.Count; i++)
            {
                var item = provided[i];
                if (item.Command is not { Title.Length: > 0 } cmd) continue;
                var internalCommand = new LanguageCommand(cmd.Id, cmd.Title)
                {
                    Arguments = cmd.Arguments,
                };
                lenses.Add(new CodeLens(item.Range)
                {
                    Id = item.Id,
                    Command = internalCommand,
                });
            }

            return lenses.Count > 0 ? new CodeLensList(lenses) : null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _inner.Changed -= _onInnerChanged;
            DidChange = null;
        }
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

    /// <summary>Number of active CodeLens entries currently attached to this editor view.</summary>
    public int CodeLensCount =>
        _attached ? (GetContribution<CodeLensController>(CodeLensController.Id)?.LensCount ?? 0) : 0;

    /// <summary>Returns a snapshot of the currently visible CodeLens entries in line order.</summary>
    public IReadOnlyList<CodeEditorCodeLens> GetVisibleCodeLenses() =>
        _attached ? (GetContribution<CodeLensController>(CodeLensController.Id)?.GetVisibleLensesSnapshot() ?? []) : [];

    /// <summary>Explicitly refreshes CodeLens annotations from all registered providers for this view.</summary>
    public Task RefreshCodeLensesAsync() =>
        _attached ? (GetContribution<CodeLensController>(CodeLensController.Id)?.RefreshAsync() ?? Task.CompletedTask) : Task.CompletedTask;

    /// <summary>True while the parameter hints (signature help) popup widget is currently visible in this view.</summary>
    public bool IsParameterHintsOpen =>
        _attached && TryGetExistingContribution<ParameterHintsController>(ParameterHintsController.Id)?.IsOpen == true;

    /// <summary>Explicitly triggers parameter hints (signature help) at the primary cursor position.</summary>
    public Task TriggerParameterHintsAsync()
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<ParameterHintsController>(ParameterHintsController.Id)?.TriggerAsync(SignatureHelpTriggerKind.Invoke, null)
            ?? Task.CompletedTask;
    }

    /// <summary>Closes the parameter hints (signature help) popup widget if currently open.</summary>
    public void HideParameterHints() =>
        TryGetExistingContribution<ParameterHintsController>(ParameterHintsController.Id)?.Hide();

    /// <summary>Number of active inlay hints currently rendered in this editor view.</summary>
    public int InlayHintCount =>
        _attached ? (GetContribution<InlayHintsController>(InlayHintsController.Id)?.HintCount ?? 0) : 0;

    /// <summary>Explicitly refreshes inlay hints from all registered providers for this view.</summary>
    public Task RefreshInlayHintsAsync() =>
        _attached ? (GetContribution<InlayHintsController>(InlayHintsController.Id)?.RefreshAsync() ?? Task.CompletedTask) : Task.CompletedTask;

    /// <summary>True while an interactive snippet tab-stop session is active in this editor view.</summary>
    public bool IsInSnippetMode =>
        _attached && TryGetExistingContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id)?.IsInSnippetMode == true;

    /// <summary>Navigates to (or peeks) the definition of the symbol at the primary cursor.</summary>
    public Task GoToDefinitionAsync(bool peek = false)
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.GoToDefinitionAsync(peek)
            ?? Task.CompletedTask;
    }

    /// <summary>Navigates to the declaration of the symbol at the primary cursor.</summary>
    public Task GoToDeclarationAsync()
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.GoToDeclarationAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Navigates to the type definition of the symbol at the primary cursor.</summary>
    public Task GoToTypeDefinitionAsync()
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.GoToTypeDefinitionAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Navigates to the implementation(s) of the symbol at the primary cursor.</summary>
    public Task GoToImplementationAsync()
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.GoToImplementationAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Finds references for the symbol at the primary cursor, notifying <see cref="OnShowReferences"/> and opening Peek.</summary>
    public Task FindReferencesAsync()
    {
        if (!_attached) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)?.FindReferencesAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Jumps the caret to the bracket matching the bracket at or enclosing the primary cursor.</summary>
    public void JumpToMatchingBracket()
    {
        if (!_attached) return;
        OnBeforeInteractionEvent();
        GetContribution<BracketMatchingController>(BracketMatchingController.Id)?.JumpToBracket();
    }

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
