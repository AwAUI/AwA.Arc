namespace AwA.Arc.Editor.Lsp;

/// <summary>How a <see cref="LanguageClient"/> introduces itself to a language server and talks to the host.</summary>
public sealed class LanguageClientOptions
{
    /// <summary>
    /// The name of this connection: the owner of the diagnostics it shows (one owner per client, so two servers on one
    /// document keep their markers apart). Defaults to "lsp".
    /// </summary>
    public string Name { get; init; } = "lsp";

    /// <summary>The client name sent to the server in <c>initialize</c>. Defaults to "AwA.Arc.Editor".</summary>
    public string ClientName { get; init; } = "AwA.Arc.Editor";

    /// <summary>The client version sent to the server in <c>initialize</c>, if any.</summary>
    public string? ClientVersion { get; init; }

    /// <summary>The workspace root (a folder URI, usually <c>file:///...</c>); null when the documents have no workspace.</summary>
    public Uri? RootUri { get; init; }

    /// <summary>
    /// Optional explicit workspace folder URIs for multi-root workspaces. When null or empty, falls back to
    /// <see cref="RootUri"/> if set.
    /// </summary>
    public IReadOnlyList<Uri>? WorkspaceFolders { get; init; }

    /// <summary>
    /// Optional synchronization context used to dispatch incoming notifications, requests, and disconnect events.
    /// When null, <see cref="SynchronizationContext.Current"/> captured at <see cref="LanguageClient.StartAsync"/> is used.
    /// </summary>
    public SynchronizationContext? SynchronizationContext { get; init; }

    /// <summary>
    /// Optional handler for server <c>workspace/configuration</c> requests. Given an optional section name and scope URI,
    /// returns the configuration JSON element (or null for server defaults).
    /// </summary>
    public Func<string?, Uri?, System.Text.Json.JsonElement?>? ConfigurationProvider { get; init; }

    /// <summary>The server's initialization options as JSON text (sent as <c>initializationOptions</c>); null for none.</summary>
    public string? InitializationOptions { get; init; }

    /// <summary>The locale sent to the server (an IETF tag such as "en-US"); null uses the current UI culture.</summary>
    public string? Locale { get; init; }

    /// <summary>How long <see cref="LanguageClient.StopAsync"/> waits for the server's <c>shutdown</c> answer. Defaults to 5 seconds.</summary>
    public TimeSpan ShutdownTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Debounce delay before automatically pulling <c>textDocument/diagnostic</c> after a document edit.
    /// Defaults to 150 milliseconds.
    /// </summary>
    public TimeSpan PullDiagnosticsDebounce { get; init; } = TimeSpan.FromMilliseconds(150);

    /// <summary>
    /// Optional host handler for server-initiated <c>workspace/applyEdit</c> requests. When set, Arc delegates the
    /// edit exclusively to this callback instead of running its local single-session applier.
    /// </summary>
    public Func<LanguageClientWorkspaceEdit, CancellationToken, Task<LanguageClientApplyEditResult>>? ApplyWorkspaceEditAsync { get; init; }

    /// <summary>
    /// Answers the server's <c>window/showMessageRequest</c>: gets the message and the titles of its actions and returns
    /// the title the user chose, or null when the user dismissed it. Without a handler the request is answered with null.
    /// </summary>
    public Func<LanguageClientMessageEventArgs, IReadOnlyList<string>, CancellationToken, Task<string?>>? ShowMessageRequest { get; init; }
}

/// <summary>The kind of a message from a language server (the protocol's MessageType).</summary>
public enum LanguageClientMessageType
{
    /// <summary>An error.</summary>
    Error = 1,

    /// <summary>A warning.</summary>
    Warning = 2,

    /// <summary>Information.</summary>
    Info = 3,

    /// <summary>A log line.</summary>
    Log = 4,

    /// <summary>A debug line.</summary>
    Debug = 5,
}

/// <summary>A message a language server sent (<c>window/showMessage</c>, <c>window/logMessage</c>) or one the client logs.</summary>
public sealed class LanguageClientMessageEventArgs : EventArgs
{
    /// <summary>Creates the arguments of a message.</summary>
    public LanguageClientMessageEventArgs(LanguageClientMessageType type, string message)
    {
        Type = type;
        Message = message;
    }

    /// <summary>The kind of the message.</summary>
    public LanguageClientMessageType Type { get; }

    /// <summary>The text of the message.</summary>
    public string Message { get; }
}

/// <summary>Severity of a published LSP diagnostic.</summary>
public enum LanguageClientDiagnosticSeverity
{
    Error = 1,
    Warning = 2,
    Information = 3,
    Hint = 4,
}

/// <summary>A single 1-based editor diagnostic published by a <see cref="LanguageClient"/>.</summary>
public sealed record LanguageClientDiagnostic(
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    LanguageClientDiagnosticSeverity Severity,
    string Message,
    string? Source = null,
    string? Code = null);

/// <summary>Arguments raised when a language server publishes diagnostics for a document URI.</summary>
public sealed class LanguageClientDiagnosticsEventArgs : EventArgs
{
    public LanguageClientDiagnosticsEventArgs(
        Uri documentUri,
        int? version,
        IReadOnlyList<LanguageClientDiagnostic> diagnostics,
        bool appliedToDocument)
    {
        DocumentUri = documentUri;
        Version = version;
        Diagnostics = diagnostics;
        AppliedToDocument = appliedToDocument;
    }

    public Uri DocumentUri { get; }
    public int? Version { get; }
    public IReadOnlyList<LanguageClientDiagnostic> Diagnostics { get; }
    public bool AppliedToDocument { get; }
}

/// <summary>A 1-based navigation target returned by a <see cref="LanguageClient"/>.</summary>
public sealed record LanguageClientLocation(
    Uri TargetUri,
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn);

/// <summary>A completion item returned by a <see cref="LanguageClient"/> query.</summary>
public sealed record LanguageClientCompletionItem(
    string Label,
    string? InsertText = null,
    string? Detail = null,
    string? Documentation = null,
    int Kind = 0);

/// <summary>A hover result returned by a <see cref="LanguageClient"/> query.</summary>
public sealed record LanguageClientHover(
    IReadOnlyList<string> Contents,
    int? StartLineNumber = null,
    int? StartColumn = null,
    int? EndLineNumber = null,
    int? EndColumn = null);

/// <summary>A single signature item returned by <c>textDocument/signatureHelp</c>.</summary>
public sealed record LanguageClientSignatureInformation(
    string Label,
    string? Documentation,
    IReadOnlyList<string> Parameters);

/// <summary>A signature help result returned by a <see cref="LanguageClient"/> query.</summary>
public sealed record LanguageClientSignatureHelp(
    IReadOnlyList<LanguageClientSignatureInformation> Signatures,
    int ActiveSignature,
    int ActiveParameter);

/// <summary>Kind of document-sync protocol message exchanged by <see cref="LanguageClient"/>.</summary>
public enum LanguageClientProtocolEventKind
{
    DidOpen = 0,
    DidChange = 1,
    DidSave = 2,
    DidClose = 3,
    PublishDiagnostics = 4,
}

/// <summary>Protocol notification trace event emitted when a document sync or diagnostics notification is processed.</summary>
public sealed record LanguageClientProtocolEvent(
    LanguageClientProtocolEventKind Kind,
    Uri DocumentUri,
    int? Version);

/// <summary>A document-level LSP binding that survives view splits and view unmounts until disposed.</summary>
public interface ILspDocumentBinding : IDisposable
{
    Uri DocumentUri { get; }
    string LanguageId { get; }
    bool IsOpen { get; }
    void NotifyDidSave(string? savedText = null);
}
