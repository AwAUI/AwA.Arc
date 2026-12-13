using AwA.Arc.Editor;
using AwA.Arc.Editor.Lsp;
using AwA.Arc.Editor.Platform.Markers;

namespace AwA.Arc;

/// <summary>Connects a <see cref="CodeEditor"/> or shared <see cref="EditorDocument"/> to a language server through a <see cref="LanguageClient"/>.</summary>
public static class CodeEditorLanguageClientExtensions
{
    public static IDisposable AttachLanguageClient(this CodeEditor editor, LanguageClient client, Uri documentUri, string? languageId = null)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(documentUri);
        return client.Attach(editor.Model, editor.LanguageFeatures, editor.MarkerService, documentUri, languageId);
    }

    /// <summary>
    /// Attaches a shared <see cref="EditorDocument"/> to a <see cref="LanguageClient"/> once across all split views.
    /// Closing or unmounting individual <see cref="CodeEditor"/> views does not send <c>didClose</c> or detach LSP.
    /// </summary>
    public static ILspDocumentBinding AttachLanguageClient(this EditorDocument document, LanguageClient client, Uri? documentUri = null, string? languageId = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.AttachBinding(document.Model, document.Services.LanguageFeatures, document.Markers, documentUri ?? document.Resource, languageId);
    }

    /// <summary>
    /// Queries <c>textDocument/definition</c> through <paramref name="client"/> for the given 1-based position on <paramref name="document"/>.
    /// </summary>
    public static Task<IReadOnlyList<LanguageClientLocation>> RequestDefinitionAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestDefinitionAsync(document.Model, new TextPosition(lineNumber, column), cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/completion</c> through <paramref name="client"/> for the given 1-based position on <paramref name="document"/>.
    /// </summary>
    public static Task<IReadOnlyList<LanguageClientCompletionItem>> RequestCompletionsAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        string? triggerCharacter = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestCompletionsAsync(document.Model, new TextPosition(lineNumber, column), triggerCharacter, cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/hover</c> through <paramref name="client"/> for the given 1-based position on <paramref name="document"/>.
    /// </summary>
    public static Task<LanguageClientHover?> RequestHoverAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestHoverAsync(document.Model, new TextPosition(lineNumber, column), cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/signatureHelp</c> through <paramref name="client"/> for the given 1-based position on <paramref name="document"/>.
    /// </summary>
    public static Task<LanguageClientSignatureHelp?> RequestSignatureHelpAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        string? triggerCharacter = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestSignatureHelpAsync(document.Model, new TextPosition(lineNumber, column), triggerCharacter, cancellationToken);
    }

    /// <summary>Reads the current markers projected onto <paramref name="document"/> (optionally filtered by diagnostic owner).</summary>
    public static IReadOnlyList<LanguageClientDiagnostic> GetDiagnostics(this EditorDocument document, string? owner = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.IsDisposed)
        {
            return [];
        }
        var markers = document.Markers.Read(new MarkerReadOptions { Resource = document.Model.Uri, Owner = owner });
        if (markers.Count == 0)
        {
            return [];
        }
        var result = new List<LanguageClientDiagnostic>(markers.Count);
        foreach (var m in markers)
        {
            var severity = m.Severity switch
            {
                MarkerSeverity.Error => LanguageClientDiagnosticSeverity.Error,
                MarkerSeverity.Warning => LanguageClientDiagnosticSeverity.Warning,
                MarkerSeverity.Info => LanguageClientDiagnosticSeverity.Information,
                _ => LanguageClientDiagnosticSeverity.Hint,
            };
            result.Add(new LanguageClientDiagnostic(
                m.StartLineNumber,
                m.StartColumn,
                m.EndLineNumber,
                m.EndColumn,
                severity,
                m.Message ?? string.Empty,
                m.Source,
                m.Code));
        }
        return result;
    }
}
