using System.Text.Json;

namespace AwA.Arc.Editor.Lsp;

/// <summary>A single 1-based UTF-16 text edit returned or received by a <see cref="LanguageClient"/>.</summary>
public sealed record LanguageClientTextEdit(
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    string NewText);

/// <summary>Edits targeting one document URI in a <see cref="LanguageClientWorkspaceEdit"/>.</summary>
public sealed record LanguageClientDocumentTextEdits(
    Uri DocumentUri,
    int? Version,
    IReadOnlyList<LanguageClientTextEdit> Edits);

/// <summary>Kind of file/resource operation in an LSP workspace edit.</summary>
public enum LanguageClientResourceOperationKind
{
    Create,
    Rename,
    Delete,
}

/// <summary>A file create, rename, or delete operation in a <see cref="LanguageClientWorkspaceEdit"/>.</summary>
public sealed record LanguageClientResourceOperation(
    LanguageClientResourceOperationKind Kind,
    Uri? Uri,
    Uri? OldUri,
    Uri? NewUri);

/// <summary>A reflection-free workspace edit containing per-document text edits and optional resource operations.</summary>
public sealed record LanguageClientWorkspaceEdit(
    IReadOnlyList<LanguageClientDocumentTextEdits> DocumentEdits,
    IReadOnlyList<LanguageClientResourceOperation> ResourceOperations)
{
    /// <summary>Whether the edit contains any file create, rename, or delete operations.</summary>
    public bool HasResourceOperations => ResourceOperations.Count > 0;

    /// <summary>Whether the edit has neither document text edits nor resource operations.</summary>
    public bool IsEmpty => DocumentEdits.Count == 0 && ResourceOperations.Count == 0;
}

/// <summary>Result returned by a host <see cref="LanguageClientOptions.ApplyWorkspaceEditAsync"/> handler.</summary>
public sealed record LanguageClientApplyEditResult(
    bool Applied,
    string? FailureReason = null,
    int? FailedChange = null);

/// <summary>A server command attached to a code action or executed via <c>workspace/executeCommand</c>.</summary>
public sealed record LanguageClientCommand(
    string Id,
    string Title,
    IReadOnlyList<JsonElement>? Arguments = null);

/// <summary>A code action returned by <c>textDocument/codeAction</c> or resolved by <c>codeAction/resolve</c>.</summary>
public sealed record LanguageClientCodeAction(
    string Title,
    string? Kind,
    bool IsPreferred,
    string? DisabledReason,
    LanguageClientWorkspaceEdit? Edit,
    LanguageClientCommand? Command,
    bool NeedsResolve,
    string? ResolveToken = null);

/// <summary>Result of <c>textDocument/prepareRename</c> (1-based UTF-16 range and placeholder).</summary>
public sealed record LanguageClientPrepareRenameResult(
    bool CanRename,
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    string Placeholder,
    string? RejectReason = null);

/// <summary>Result of <c>textDocument/rename</c> with either a workspace edit or the server's rejection reason.</summary>
public sealed record LanguageClientRenameResult(
    LanguageClientWorkspaceEdit? Edit,
    string? RejectReason = null);

/// <summary>A hierarchical or flat document symbol returned by <c>textDocument/documentSymbol</c> (1-based UTF-16 ranges).</summary>
public sealed record LanguageClientDocumentSymbol(
    string Name,
    string Detail,
    int Kind,
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    int SelectionStartLineNumber,
    int SelectionStartColumn,
    int SelectionEndLineNumber,
    int SelectionEndColumn,
    IReadOnlyList<LanguageClientDocumentSymbol> Children);

/// <summary>Kind of file-system change sent in <c>workspace/didChangeWatchedFiles</c> (LSP FileChangeType).</summary>
public enum LanguageClientFileChangeType
{
    Created = 1,
    Changed = 2,
    Deleted = 3,
}

/// <summary>A watched file change event sent via <see cref="LanguageClient.NotifyDidChangeWatchedFiles"/>.</summary>
public sealed record LanguageClientFileEvent(
    Uri Uri,
    LanguageClientFileChangeType Type);
