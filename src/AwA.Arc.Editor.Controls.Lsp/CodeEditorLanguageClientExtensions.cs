using System.Text.Json;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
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

    /// <summary>
    /// Queries <c>textDocument/codeAction</c> through <paramref name="client"/> for the given 1-based UTF-16 range on
    /// <paramref name="document"/>, including intersecting diagnostics in the request context.
    /// </summary>
    public static Task<IReadOnlyList<LanguageClientCodeAction>> RequestCodeActionsAsync(
        this EditorDocument document,
        LanguageClient client,
        int startLine,
        int startColumn,
        int endLine,
        int endColumn,
        string? onlyKind = null,
        int triggerKind = 1,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestCodeActionsAsync(
            document.Model,
            new TextRange(startLine, startColumn, endLine, endColumn),
            onlyKind,
            triggerKind,
            cancellationToken);
    }

    /// <summary>Resolves a lazy <see cref="LanguageClientCodeAction"/> through <c>codeAction/resolve</c>.</summary>
    public static Task<LanguageClientCodeAction?> ResolveCodeActionAsync(
        this LanguageClient client,
        LanguageClientCodeAction action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        return client.ResolveCodeActionAsync(action, cancellationToken);
    }

    /// <summary>Executes a server command through <c>workspace/executeCommand</c>.</summary>
    public static Task<bool> ExecuteServerCommandAsync(
        this LanguageClient client,
        LanguageClientCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        return client.ExecuteServerCommandAsync(command, cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/prepareRename</c> through <paramref name="client"/> for the given 1-based position on
    /// <paramref name="document"/>. When the server supports rename without <c>prepareRename</c>, returns
    /// <c>CanRename = true</c> with the word at the cursor.
    /// </summary>
    public static Task<LanguageClientPrepareRenameResult?> RequestPrepareRenameAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestPrepareRenameAsync(document.Model, new TextPosition(lineNumber, column), cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/rename</c> through <paramref name="client"/> for the given 1-based position on
    /// <paramref name="document"/>.
    /// </summary>
    public static Task<LanguageClientRenameResult?> RequestRenameAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestRenameAsync(document.Model, new TextPosition(lineNumber, column), newName, cancellationToken);
    }

    /// <summary>
    /// Queries <c>textDocument/references</c> through <paramref name="client"/> for the given 1-based position on
    /// <paramref name="document"/>.
    /// </summary>
    public static Task<IReadOnlyList<LanguageClientLocation>> RequestReferencesAsync(
        this EditorDocument document,
        LanguageClient client,
        int lineNumber,
        int column,
        bool includeDeclaration = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestReferencesAsync(document.Model, new TextPosition(lineNumber, column), includeDeclaration, cancellationToken);
    }

    /// <summary>Queries <c>textDocument/documentSymbol</c> through <paramref name="client"/> for <paramref name="document"/>.</summary>
    public static Task<IReadOnlyList<LanguageClientDocumentSymbol>> RequestDocumentSymbolsAsync(
        this EditorDocument document,
        LanguageClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestDocumentSymbolsAsync(document.Model, cancellationToken);
    }

    /// <summary>Queries <c>textDocument/formatting</c> through <paramref name="client"/> for <paramref name="document"/>.</summary>
    public static Task<IReadOnlyList<LanguageClientTextEdit>> RequestFormattingAsync(
        this EditorDocument document,
        LanguageClient client,
        int tabSize = 4,
        bool insertSpaces = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestFormattingAsync(document.Model, tabSize, insertSpaces, cancellationToken);
    }

    /// <summary>
    /// Pulls <c>textDocument/diagnostic</c> through <paramref name="client"/> for <paramref name="document"/> when the
    /// server supports LSP 3.17 pull diagnostics.
    /// </summary>
    public static Task<IReadOnlyList<LanguageClientDiagnostic>> RequestDiagnosticsAsync(
        this EditorDocument document,
        LanguageClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(client);
        document.EnsureOpen();
        return client.RequestDiagnosticsAsync(document.Model, cancellationToken);
    }

    /// <summary>Converts a <see cref="CodeEditorWorkspaceEdit"/> into a <see cref="LanguageClientWorkspaceEdit"/>.</summary>
    public static LanguageClientWorkspaceEdit ToLanguageClientWorkspaceEdit(this CodeEditorWorkspaceEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        var docEdits = new LanguageClientDocumentTextEdits[edit.DocumentEdits.Count];
        for (var i = 0; i < edit.DocumentEdits.Count; i++)
        {
            var doc = edit.DocumentEdits[i];
            var textEdits = new LanguageClientTextEdit[doc.Edits.Count];
            for (var j = 0; j < doc.Edits.Count; j++)
            {
                var te = doc.Edits[j];
                textEdits[j] = new LanguageClientTextEdit(te.StartLineNumber, te.StartColumn, te.EndLineNumber, te.EndColumn, te.NewText);
            }
            docEdits[i] = new LanguageClientDocumentTextEdits(doc.DocumentUri, doc.Version, textEdits);
        }
        var resourceOps = new LanguageClientResourceOperation[edit.ResourceOperations.Count];
        for (var i = 0; i < edit.ResourceOperations.Count; i++)
        {
            var op = edit.ResourceOperations[i];
            var kind = op.Kind switch
            {
                CodeEditorResourceOperationKind.Create => LanguageClientResourceOperationKind.Create,
                CodeEditorResourceOperationKind.Rename => LanguageClientResourceOperationKind.Rename,
                _ => LanguageClientResourceOperationKind.Delete,
            };
            resourceOps[i] = new LanguageClientResourceOperation(kind, op.Uri, op.OldUri, op.NewUri);
        }
        return new LanguageClientWorkspaceEdit(docEdits, resourceOps);
    }

    /// <summary>Converts a <see cref="CodeEditorCommand"/> into a reflection-free <see cref="LanguageClientCommand"/>.</summary>
    public static LanguageClientCommand ToLanguageClientCommand(this CodeEditorCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        IReadOnlyList<JsonElement>? args = null;
        if (command.Arguments is { Count: > 0 } rawArgs)
        {
            var converted = new JsonElement[rawArgs.Count];
            for (var i = 0; i < rawArgs.Count; i++)
            {
                converted[i] = LspConvert.ToJsonElement(rawArgs[i]);
            }
            args = converted;
        }
        return new LanguageClientCommand(command.Id, command.Title, args);
    }

    internal static LanguageClientWorkspaceEdit ToLanguageClientWorkspaceEdit(this WorkspaceEdit edit) =>
        LspConvert.ToPublicWorkspaceEdit(edit);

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
