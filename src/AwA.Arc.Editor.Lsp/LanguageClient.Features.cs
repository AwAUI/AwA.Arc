// Public workspace notifications, server command execution, LSP 3.17 pull diagnostics, and reflection-free
// language feature queries (codeAction + resolve, prepareRename, rename, references, documentSymbol, formatting).

using System.Collections.Concurrent;
using System.Text.Json;
using AwA.Arc.Editor.Lsp.JsonRpc;
using AwA.Arc.Editor.Lsp.Protocol;
using AwA.Arc.Editor.Model;

namespace AwA.Arc.Editor.Lsp;

public sealed partial class LanguageClient
{
    private const int MaxPendingCodeActionResolves = 512;

    private readonly Lock _codeActionResolveLock = new();
    private readonly Dictionary<string, JsonElement> _pendingCodeActionResolves = new(StringComparer.Ordinal);
    private readonly Queue<string> _pendingCodeActionResolveOrder = new();
    private readonly ConcurrentDictionary<string, Action<JsonElement>> _progressHandlers = new(StringComparer.Ordinal);
    private readonly Lock _workspaceDiagLock = new();
    private readonly Dictionary<string, WorkspaceDiagnosticState> _workspaceDiagnostics = new(StringComparer.Ordinal);
    private CancellationTokenSource? _autoWorkspacePullCts;
    private long _nextCodeActionResolveId;
    private long _nextProgressTokenId;

    // ---- workspace notifications & server commands ----

    /// <summary>Sends <c>workspace/didChangeConfiguration</c> to the running server.</summary>
    public void NotifyDidChangeConfiguration(JsonElement settings)
    {
        if (_state != State.Running || _connection is not { IsClosed: false } connection)
        {
            return;
        }
        var payload = settings.ValueKind == JsonValueKind.Undefined ? LspConvert.NullElement : settings;
        connection.SendNotification(
            "workspace/didChangeConfiguration",
            new DidChangeConfigurationParams(payload),
            s_json.DidChangeConfigurationParams);
    }

    /// <summary>Sends <c>workspace/didChangeWatchedFiles</c> notifications for file create/change/delete events.</summary>
    public void NotifyDidChangeWatchedFiles(IReadOnlyList<LanguageClientFileEvent> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count == 0 || _state != State.Running || _connection is not { IsClosed: false } connection)
        {
            return;
        }
        var events = new LspFileEvent[changes.Count];
        for (var i = 0; i < changes.Count; i++)
        {
            events[i] = new LspFileEvent(LspConvert.FromUri(changes[i].Uri), (int)changes[i].Type);
        }
        connection.SendNotification(
            "workspace/didChangeWatchedFiles",
            new DidChangeWatchedFilesParams(events),
            s_json.DidChangeWatchedFilesParams);
    }

    /// <summary>
    /// Executes a server command via <c>workspace/executeCommand</c>. Unlike the internal capability-gated helper,
    /// this sends any non-empty command while the client is running so servers that return unlisted code-action
    /// commands (such as <c>_typescript.applyRefactoring</c> or Roslyn commands) execute reliably.
    /// </summary>
    public async Task<bool> ExecuteServerCommandAsync(
        LanguageClientCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (_state != State.Running || _connection is not { IsClosed: false } connection
            || string.IsNullOrWhiteSpace(command.Id))
        {
            return false;
        }
        var parameters = new ExecuteCommandParams(command.Id)
        {
            Arguments = command.Arguments is { Count: > 0 } args ? args.ToArray() : null,
        };
        try
        {
            await connection.SendRequest("workspace/executeCommand", parameters, s_json.ExecuteCommandParams, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (JsonRpcException e)
        {
            if (!e.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"workspace/executeCommand '{command.Id}' failed: {e.Message}");
            }
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    // ---- code actions + resolve ----

    /// <summary>Queries <c>textDocument/codeAction</c> for an open document URI and 1-based UTF-16 range.</summary>
    public Task<IReadOnlyList<LanguageClientCodeAction>> RequestCodeActionsAsync(
        Uri documentUri,
        int startLine,
        int startColumn,
        int endLine,
        int endColumn,
        string? onlyKind = null,
        int triggerKind = 1,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientCodeAction>>([]);
        }
        return RequestCodeActionsAsync(document, new TextRange(startLine, startColumn, endLine, endColumn), onlyKind, triggerKind, cancellationToken);
    }

    internal Task<IReadOnlyList<LanguageClientCodeAction>> RequestCodeActionsAsync(
        TextModel model,
        TextRange range,
        string? onlyKind = null,
        int triggerKind = 1,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientCodeAction>>([]);
        }
        return RequestCodeActionsAsync(document, range, onlyKind, triggerKind, cancellationToken);
    }

    private async Task<IReadOnlyList<LanguageClientCodeAction>> RequestCodeActionsAsync(
        LspDocument document,
        TextRange range,
        string? onlyKind,
        int triggerKind,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { CodeAction: true } capabilities)
        {
            return [];
        }
        var model = document.Model;
        var requestVersion = model.GetVersionId();
        var validatedRange = model.ValidateRange(range);
        var diagnostics = document.GetDiagnosticsIn(validatedRange);
        var parameters = new CodeActionParams(
            document.Identifier,
            LspConvert.FromRange(validatedRange),
            new LspCodeActionContext(diagnostics.Count == 0 ? [] : diagnostics.ToArray())
            {
                Only = string.IsNullOrWhiteSpace(onlyKind) ? null : [onlyKind],
                TriggerKind = triggerKind,
            });
        try
        {
            var raw = await connection.SendRequest("textDocument/codeAction", parameters, s_json.CodeActionParams, cancellationToken).ConfigureAwait(false);
            if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed()
                || model.GetVersionId() != requestVersion || raw.ValueKind != JsonValueKind.Array)
            {
                return [];
            }
            var canResolve = capabilities.CodeActionResolve;
            var result = new List<LanguageClientCodeAction>(raw.GetArrayLength());
            foreach (var element in raw.EnumerateArray())
            {
                LspCodeActionOrCommand entry;
                try
                {
                    entry = element.Deserialize(s_json.LspCodeActionOrCommand);
                }
                catch (JsonException)
                {
                    continue;
                }
                switch (entry)
                {
                    case Protocol.LspCommand bare:
                        result.Add(new LanguageClientCodeAction(
                            bare.Title,
                            Kind: null,
                            IsPreferred: false,
                            DisabledReason: null,
                            Edit: null,
                            Command: LspConvert.ToPublicCommand(bare),
                            NeedsResolve: false,
                            ResolveToken: null));
                        break;
                    case LspCodeAction action:
                        var edit = action.Edit is null ? null : LspConvert.ToPublicWorkspaceEdit(action.Edit);
                        var command = LspConvert.ToPublicCommand(action.Command);
                        var hasData = action.Data is { ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined };
                        var needsResolve = canResolve
                            && action.Disabled is null
                            && edit is null
                            && (command is null || hasData);
                        string? resolveToken = null;
                        if (needsResolve)
                        {
                            resolveToken = StorePendingCodeActionResolve(element.Clone());
                        }
                        result.Add(new LanguageClientCodeAction(
                            action.Title,
                            action.Kind,
                            action.IsPreferred == true,
                            action.Disabled?.Reason,
                            edit,
                            command,
                            needsResolve,
                            resolveToken));
                        break;
                }
            }
            return result;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/codeAction failed: {rpc.Message}");
            }
            return [];
        }
    }

    /// <summary>Resolves a lazy <see cref="LanguageClientCodeAction"/> via <c>codeAction/resolve</c>.</summary>
    public async Task<LanguageClientCodeAction?> ResolveCodeActionAsync(
        LanguageClientCodeAction action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!action.NeedsResolve && string.IsNullOrEmpty(action.ResolveToken))
        {
            return action;
        }
        if (!IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { CodeActionResolve: true }
            || string.IsNullOrEmpty(action.ResolveToken)
            || !TryGetPendingCodeActionResolve(action.ResolveToken, out var rawAction))
        {
            return null;
        }
        try
        {
            var raw = await connection.SendRequest("codeAction/resolve", writer => rawAction.WriteTo(writer), cancellationToken).ConfigureAwait(false);
            if (!IsRunning || LspConvert.IsNull(raw))
            {
                return null;
            }
            var entry = raw.Deserialize(s_json.LspCodeActionOrCommand);
            return entry switch
            {
                Protocol.LspCommand bare => new LanguageClientCodeAction(
                    string.IsNullOrEmpty(bare.Title) ? action.Title : bare.Title,
                    action.Kind,
                    action.IsPreferred,
                    action.DisabledReason,
                    action.Edit,
                    LspConvert.ToPublicCommand(bare),
                    NeedsResolve: false,
                    ResolveToken: null),
                LspCodeAction resolved => new LanguageClientCodeAction(
                    string.IsNullOrEmpty(resolved.Title) ? action.Title : resolved.Title,
                    resolved.Kind ?? action.Kind,
                    resolved.IsPreferred ?? action.IsPreferred,
                    resolved.Disabled?.Reason ?? action.DisabledReason,
                    resolved.Edit is not null ? LspConvert.ToPublicWorkspaceEdit(resolved.Edit) : action.Edit,
                    resolved.Command is not null ? LspConvert.ToPublicCommand(resolved.Command) : action.Command,
                    NeedsResolve: false,
                    ResolveToken: null),
                _ => null,
            };
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request codeAction/resolve failed: {rpc.Message}");
            }
            return null;
        }
    }

    // ---- rename + prepareRename ----

    /// <summary>
    /// Queries <c>textDocument/prepareRename</c> for an open document URI and 1-based position. When the server
    /// supports rename without <c>prepareRename</c>, returns <c>CanRename = true</c> with the word at the cursor.
    /// </summary>
    public Task<LanguageClientPrepareRenameResult?> RequestPrepareRenameAsync(
        Uri documentUri,
        int lineNumber,
        int column,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<LanguageClientPrepareRenameResult?>(null);
        }
        return RequestPrepareRenameAsync(document, new TextPosition(lineNumber, column), cancellationToken);
    }

    internal Task<LanguageClientPrepareRenameResult?> RequestPrepareRenameAsync(
        TextModel model,
        TextPosition position,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<LanguageClientPrepareRenameResult?>(null);
        }
        return RequestPrepareRenameAsync(document, position, cancellationToken);
    }

    private async Task<LanguageClientPrepareRenameResult?> RequestPrepareRenameAsync(
        LspDocument document,
        TextPosition position,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { Rename: true } capabilities)
        {
            return null;
        }
        var model = document.Model;
        var validated = model.ValidatePosition(position);

        // Distinguish servers that support rename without prepareRename so callers are not blocked.
        if (!capabilities.RenamePrepare)
        {
            var word = WordHelper.GetWordAtText(validated.Column, WordHelper.DefaultWordRegExp, model.GetLineContent(validated.LineNumber), 0);
            if (word is not null)
            {
                return new LanguageClientPrepareRenameResult(
                    CanRename: true,
                    validated.LineNumber,
                    word.StartColumn,
                    validated.LineNumber,
                    word.EndColumn,
                    word.Word);
            }
            return new LanguageClientPrepareRenameResult(
                CanRename: true,
                validated.LineNumber,
                validated.Column,
                validated.LineNumber,
                validated.Column,
                string.Empty);
        }

        var requestVersion = model.GetVersionId();
        var parameters = new TextDocumentPositionParams(document.Identifier, LspConvert.FromPosition(validated));
        JsonElement raw;
        try
        {
            raw = await connection.SendRequest("textDocument/prepareRename", parameters, s_json.TextDocumentPositionParams, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonRpcException e) when (!e.IsCancellation)
        {
            return new LanguageClientPrepareRenameResult(
                CanRename: false,
                validated.LineNumber,
                validated.Column,
                validated.LineNumber,
                validated.Column,
                string.Empty,
                RejectReason: e.Message);
        }
        catch (Exception e) when (e is JsonRpcException or IOException)
        {
            return null;
        }

        if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed() || model.GetVersionId() != requestVersion)
        {
            return null;
        }
        if (LspConvert.IsNull(raw))
        {
            return new LanguageClientPrepareRenameResult(
                CanRename: false,
                validated.LineNumber,
                validated.Column,
                validated.LineNumber,
                validated.Column,
                string.Empty,
                RejectReason: "The element can't be renamed.");
        }

        LspPrepareRenameResult prepared;
        try
        {
            prepared = raw.Deserialize(s_json.LspPrepareRenameResult);
        }
        catch (JsonException)
        {
            return new LanguageClientPrepareRenameResult(
                CanRename: false,
                validated.LineNumber,
                validated.Column,
                validated.LineNumber,
                validated.Column,
                string.Empty,
                RejectReason: "The element can't be renamed.");
        }

        switch (prepared)
        {
            case LspPrepareRenameDefaultBehavior { DefaultBehavior: true }:
                var word = WordHelper.GetWordAtText(validated.Column, WordHelper.DefaultWordRegExp, model.GetLineContent(validated.LineNumber), 0);
                if (word is null)
                {
                    return new LanguageClientPrepareRenameResult(
                        CanRename: false,
                        validated.LineNumber,
                        validated.Column,
                        validated.LineNumber,
                        validated.Column,
                        string.Empty,
                        RejectReason: "The element can't be renamed.");
                }
                return new LanguageClientPrepareRenameResult(
                    CanRename: true,
                    validated.LineNumber,
                    word.StartColumn,
                    validated.LineNumber,
                    word.EndColumn,
                    word.Word);
            case LspPrepareRenamePlaceholder withPlaceholder:
                var placeholderRange = model.ValidateRange(LspConvert.ToRange(withPlaceholder.Range));
                return new LanguageClientPrepareRenameResult(
                    CanRename: true,
                    placeholderRange.StartLineNumber,
                    placeholderRange.StartColumn,
                    placeholderRange.EndLineNumber,
                    placeholderRange.EndColumn,
                    withPlaceholder.Placeholder ?? model.GetValueInRange(placeholderRange));
            case Protocol.LspRange plain:
                var plainRange = model.ValidateRange(LspConvert.ToRange(plain));
                return new LanguageClientPrepareRenameResult(
                    CanRename: true,
                    plainRange.StartLineNumber,
                    plainRange.StartColumn,
                    plainRange.EndLineNumber,
                    plainRange.EndColumn,
                    model.GetValueInRange(plainRange));
            default:
                return new LanguageClientPrepareRenameResult(
                    CanRename: false,
                    validated.LineNumber,
                    validated.Column,
                    validated.LineNumber,
                    validated.Column,
                    string.Empty,
                    RejectReason: "The element can't be renamed.");
        }
    }

    /// <summary>Queries <c>textDocument/rename</c> for an open document URI and 1-based position.</summary>
    public Task<LanguageClientRenameResult?> RequestRenameAsync(
        Uri documentUri,
        int lineNumber,
        int column,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        ArgumentNullException.ThrowIfNull(newName);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<LanguageClientRenameResult?>(null);
        }
        return RequestRenameAsync(document, new TextPosition(lineNumber, column), newName, cancellationToken);
    }

    internal Task<LanguageClientRenameResult?> RequestRenameAsync(
        TextModel model,
        TextPosition position,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(newName);
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<LanguageClientRenameResult?>(null);
        }
        return RequestRenameAsync(document, position, newName, cancellationToken);
    }

    private async Task<LanguageClientRenameResult?> RequestRenameAsync(
        LspDocument document,
        TextPosition position,
        string newName,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { Rename: true })
        {
            return null;
        }
        var model = document.Model;
        var requestVersion = model.GetVersionId();
        var parameters = new RenameParams(document.Identifier, LspConvert.FromPosition(position), newName);
        try
        {
            var raw = await connection.SendRequest("textDocument/rename", parameters, s_json.RenameParams, cancellationToken).ConfigureAwait(false);
            if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed() || model.GetVersionId() != requestVersion)
            {
                return null;
            }
            if (LspConvert.IsNull(raw))
            {
                return new LanguageClientRenameResult(Edit: null, RejectReason: null);
            }
            var lspEdit = raw.Deserialize(s_json.LspWorkspaceEdit);
            return new LanguageClientRenameResult(LspConvert.ToPublicWorkspaceEdit(lspEdit), RejectReason: null);
        }
        catch (JsonRpcException e) when (!e.IsCancellation)
        {
            return new LanguageClientRenameResult(Edit: null, RejectReason: e.Message);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonException jsonEx)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/rename failed to parse edit: {jsonEx.Message}");
            }
            return null;
        }
    }

    // ---- references, document symbols, formatting ----

    /// <summary>Queries <c>textDocument/references</c> for an open document URI and 1-based position.</summary>
    public Task<IReadOnlyList<LanguageClientLocation>> RequestReferencesAsync(
        Uri documentUri,
        int lineNumber,
        int column,
        bool includeDeclaration = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientLocation>>([]);
        }
        return RequestReferencesAsync(document, new TextPosition(lineNumber, column), includeDeclaration, cancellationToken);
    }

    internal Task<IReadOnlyList<LanguageClientLocation>> RequestReferencesAsync(
        TextModel model,
        TextPosition position,
        bool includeDeclaration = true,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientLocation>>([]);
        }
        return RequestReferencesAsync(document, position, includeDeclaration, cancellationToken);
    }

    private async Task<IReadOnlyList<LanguageClientLocation>> RequestReferencesAsync(
        LspDocument document,
        TextPosition position,
        bool includeDeclaration,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { References: true })
        {
            return [];
        }
        var model = document.Model;
        var requestVersion = model.GetVersionId();
        var parameters = new ReferenceParams(
            document.Identifier,
            LspConvert.FromPosition(position),
            new LspReferenceContext(includeDeclaration));
        try
        {
            var raw = await connection.SendRequest("textDocument/references", parameters, s_json.ReferenceParams, cancellationToken).ConfigureAwait(false);
            if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed()
                || model.GetVersionId() != requestVersion || LspConvert.IsNull(raw))
            {
                return [];
            }
            var locations = raw.Deserialize(s_json.LspLocationArray);
            if (locations is null || locations.Length == 0)
            {
                return [];
            }
            var result = new LanguageClientLocation[locations.Length];
            for (var i = 0; i < locations.Length; i++)
            {
                var range = LspConvert.ToRange(locations[i].Range);
                result[i] = new LanguageClientLocation(
                    LspConvert.ToUri(locations[i].Uri),
                    range.StartLineNumber,
                    range.StartColumn,
                    range.EndLineNumber,
                    range.EndColumn);
            }
            return result;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/references failed: {rpc.Message}");
            }
            return [];
        }
    }

    /// <summary>Queries <c>textDocument/documentSymbol</c> for an open document URI.</summary>
    public Task<IReadOnlyList<LanguageClientDocumentSymbol>> RequestDocumentSymbolsAsync(
        Uri documentUri,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientDocumentSymbol>>([]);
        }
        return RequestDocumentSymbolsAsync(document, cancellationToken);
    }

    internal Task<IReadOnlyList<LanguageClientDocumentSymbol>> RequestDocumentSymbolsAsync(
        TextModel model,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientDocumentSymbol>>([]);
        }
        return RequestDocumentSymbolsAsync(document, cancellationToken);
    }

    private async Task<IReadOnlyList<LanguageClientDocumentSymbol>> RequestDocumentSymbolsAsync(
        LspDocument document,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { DocumentSymbol: true })
        {
            return [];
        }
        var model = document.Model;
        var requestVersion = model.GetVersionId();
        var parameters = new TextDocumentParams(document.Identifier);
        try
        {
            var raw = await connection.SendRequest("textDocument/documentSymbol", parameters, s_json.TextDocumentParams, cancellationToken).ConfigureAwait(false);
            if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed()
                || model.GetVersionId() != requestVersion || LspConvert.IsNull(raw))
            {
                return [];
            }
            var parsed = raw.Deserialize(s_json.LspDocumentSymbolItemArray);
            return LspConvert.ToPublicDocumentSymbols(parsed);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/documentSymbol failed: {rpc.Message}");
            }
            return [];
        }
    }

    /// <summary>Queries <c>textDocument/formatting</c> for an open document URI.</summary>
    public Task<IReadOnlyList<LanguageClientTextEdit>> RequestFormattingAsync(
        Uri documentUri,
        int tabSize = 4,
        bool insertSpaces = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientTextEdit>>([]);
        }
        return RequestFormattingAsync(document, tabSize, insertSpaces, cancellationToken);
    }

    internal Task<IReadOnlyList<LanguageClientTextEdit>> RequestFormattingAsync(
        TextModel model,
        int tabSize = 4,
        bool insertSpaces = true,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientTextEdit>>([]);
        }
        return RequestFormattingAsync(document, tabSize, insertSpaces, cancellationToken);
    }

    private async Task<IReadOnlyList<LanguageClientTextEdit>> RequestFormattingAsync(
        LspDocument document,
        int tabSize,
        bool insertSpaces,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { DocumentFormatting: true })
        {
            return [];
        }
        var model = document.Model;
        var requestVersion = model.GetVersionId();
        var parameters = new DocumentFormattingParams(document.Identifier, new LspFormattingOptions(Math.Max(1, tabSize), insertSpaces));
        try
        {
            var raw = await connection.SendRequest("textDocument/formatting", parameters, s_json.DocumentFormattingParams, cancellationToken).ConfigureAwait(false);
            if (!IsRunning || !document.IsOpen || document.IsDetached || model.IsDisposed()
                || model.GetVersionId() != requestVersion || LspConvert.IsNull(raw))
            {
                return [];
            }
            var edits = raw.Deserialize(s_json.LspTextEditArray);
            if (edits is null || edits.Length == 0)
            {
                return [];
            }
            var result = new LanguageClientTextEdit[edits.Length];
            for (var i = 0; i < edits.Length; i++)
            {
                result[i] = LspConvert.ToPublicTextEdit(edits[i]);
            }
            return result;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/formatting failed: {rpc.Message}");
            }
            return [];
        }
    }

    // ---- navigation & hover (reflection-free URI + 0-based position overloads) ----

    /// <summary>Whether the server supports go-to-type-definition (<c>textDocument/typeDefinition</c>).</summary>
    public bool SupportsTypeDefinition => _capabilities is { TypeDefinition: true };

    /// <summary>Whether the server supports go-to-implementation (<c>textDocument/implementation</c>).</summary>
    public bool SupportsImplementation => _capabilities is { Implementation: true };

    /// <summary>Whether the server supports go-to-declaration (<c>textDocument/declaration</c>).</summary>
    public bool SupportsDeclaration => _capabilities is { Declaration: true };

    /// <summary>
    /// Queries <c>textDocument/definition</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>,
    /// handling <c>Location</c>, <c>Location[]</c>, and <c>LocationLink[]</c> responses without reflection.
    /// </summary>
    public Task<IReadOnlyList<LspLocation>> RequestDefinitionAsync(
        string uri,
        LspPosition position,
        CancellationToken ct = default) =>
        RequestNavigationLocationsAsync("textDocument/definition", uri, position, _capabilities is { Definition: true }, ct);

    /// <summary>
    /// Queries <c>textDocument/typeDefinition</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>,
    /// handling <c>Location</c>, <c>Location[]</c>, and <c>LocationLink[]</c> responses without reflection.
    /// </summary>
    public Task<IReadOnlyList<LspLocation>> RequestTypeDefinitionAsync(
        string uri,
        LspPosition position,
        CancellationToken ct = default) =>
        RequestNavigationLocationsAsync("textDocument/typeDefinition", uri, position, _capabilities is { TypeDefinition: true }, ct);

    /// <summary>
    /// Queries <c>textDocument/implementation</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>,
    /// handling <c>Location</c>, <c>Location[]</c>, and <c>LocationLink[]</c> responses without reflection.
    /// </summary>
    public Task<IReadOnlyList<LspLocation>> RequestImplementationAsync(
        string uri,
        LspPosition position,
        CancellationToken ct = default) =>
        RequestNavigationLocationsAsync("textDocument/implementation", uri, position, _capabilities is { Implementation: true }, ct);

    /// <summary>
    /// Queries <c>textDocument/declaration</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>,
    /// handling <c>Location</c>, <c>Location[]</c>, and <c>LocationLink[]</c> responses without reflection.
    /// </summary>
    public Task<IReadOnlyList<LspLocation>> RequestDeclarationAsync(
        string uri,
        LspPosition position,
        CancellationToken ct = default) =>
        RequestNavigationLocationsAsync("textDocument/declaration", uri, position, _capabilities is { Declaration: true }, ct);

    /// <summary>
    /// Queries <c>textDocument/references</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>
    /// without reflection.
    /// </summary>
    public async Task<IReadOnlyList<LspLocation>> RequestReferencesAsync(
        string uri,
        LspPosition position,
        bool includeDeclaration = true,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (string.IsNullOrWhiteSpace(uri) || !IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { References: true })
        {
            return [];
        }

        try
        {
            var raw = await connection.SendRequest(
                "textDocument/references",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", uri);
                    writer.WriteEndObject();
                    writer.WritePropertyName("position");
                    LspModelJson.WritePosition(writer, position);
                    writer.WriteStartObject("context");
                    writer.WriteBoolean("includeDeclaration", includeDeclaration);
                    writer.WriteEndObject();
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || LspConvert.IsNull(raw))
            {
                return [];
            }

            return LspLocation.ParseLocations(raw);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/references failed: {rpc.Message}");
            }
            return [];
        }
    }

    /// <summary>
    /// Queries <c>textDocument/hover</c> for <paramref name="uri"/> and 0-based <paramref name="position"/>
    /// without reflection.
    /// </summary>
    public async Task<LanguageClientHover?> RequestHoverAsync(
        string uri,
        LspPosition position,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (string.IsNullOrWhiteSpace(uri) || !IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { Hover: true })
        {
            return null;
        }

        try
        {
            var raw = await connection.SendRequest(
                "textDocument/hover",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", uri);
                    writer.WriteEndObject();
                    writer.WritePropertyName("position");
                    LspModelJson.WritePosition(writer, position);
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || LspConvert.IsNull(raw) || raw.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!raw.TryGetProperty("contents", out var contentsEl))
            {
                return null;
            }

            var texts = new List<string>();
            ExtractHoverContentStrings(contentsEl, texts);
            if (texts.Count == 0)
            {
                return null;
            }

            int? startLine = null;
            int? startCol = null;
            int? endLine = null;
            int? endCol = null;
            if (raw.TryGetProperty("range", out var rangeEl) && LspModelJson.TryReadRange(rangeEl, out var range))
            {
                startLine = Math.Max(0, range.Start.Line) + 1;
                startCol = Math.Max(0, range.Start.Character) + 1;
                endLine = Math.Max(0, range.End.Line) + 1;
                endCol = Math.Max(0, range.End.Character) + 1;
            }

            return new LanguageClientHover(texts, startLine, startCol, endLine, endCol);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/hover failed: {rpc.Message}");
            }
            return null;
        }
    }

    private async Task<IReadOnlyList<LspLocation>> RequestNavigationLocationsAsync(
        string method,
        string uri,
        LspPosition position,
        bool capabilitySupported,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (string.IsNullOrWhiteSpace(uri) || !IsRunning || _connection is not { IsClosed: false } connection
            || !capabilitySupported)
        {
            return [];
        }

        try
        {
            var raw = await connection.SendRequest(
                method,
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", uri);
                    writer.WriteEndObject();
                    writer.WritePropertyName("position");
                    LspModelJson.WritePosition(writer, position);
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || LspConvert.IsNull(raw))
            {
                return [];
            }

            return LspLocation.ParseLocations(raw);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request {method} failed: {rpc.Message}");
            }
            return [];
        }
    }

    private static void ExtractHoverContentStrings(JsonElement element, List<string> target)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                var text = element.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    target.Add(text);
                }
                break;

            case JsonValueKind.Object:
                if (element.TryGetProperty("language", out var langEl) && langEl.ValueKind == JsonValueKind.String &&
                    element.TryGetProperty("value", out var markedValEl) && markedValEl.ValueKind == JsonValueKind.String)
                {
                    var code = markedValEl.GetString();
                    if (!string.IsNullOrEmpty(code))
                    {
                        var lang = langEl.GetString() ?? string.Empty;
                        target.Add($"```{lang}\n{code}\n```");
                    }
                }
                else if (element.TryGetProperty("value", out var valueEl) && valueEl.ValueKind == JsonValueKind.String)
                {
                    var val = valueEl.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        target.Add(val);
                    }
                }
                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    ExtractHoverContentStrings(item, target);
                }
                break;
        }
    }

    // ---- Roslyn metadata-as-source (csharp/metadata) ----

    /// <summary>
    /// Requests decompiled C# metadata-as-source content via custom LSP request <c>csharp/metadata</c>.
    /// Reflection-free and AOT-safe.
    /// </summary>
    public Task<RoslynMetadataResponse?> RequestRoslynMetadataAsync(
        RoslynMetadataRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return RequestRoslynMetadataAsync(request.TextDocumentUri, ct);
    }

    /// <summary>
    /// Requests decompiled C# metadata-as-source content via custom LSP request <c>csharp/metadata</c>
    /// using <c>{ "textDocument": { "uri": metadataUri } }</c>. Supports <c>csharp:/metadata/...</c>,
    /// <c>csharp-metadata:/...</c>, and <c>roslyn-source-generated:/...</c> URIs without reflection.
    /// </summary>
    public async Task<RoslynMetadataResponse?> RequestRoslynMetadataAsync(
        string metadataUri,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(metadataUri) || !IsRunning || _connection is not { IsClosed: false } connection)
        {
            return null;
        }

        try
        {
            var raw = await connection.SendRequest(
                "csharp/metadata",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", metadataUri);
                    writer.WriteEndObject();
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || LspConvert.IsNull(raw))
            {
                return null;
            }

            return LspModelJson.ReadRoslynMetadataResponse(raw);
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(
                    rpc.Code == JsonRpcErrorCodes.MethodNotFound ? LanguageClientMessageType.Warning : LanguageClientMessageType.Error,
                    $"Request csharp/metadata failed: {rpc.Message}");
            }
            return null;
        }
    }

    // ---- inlay hints (textDocument/inlayHint) ----

    /// <summary>
    /// Queries <c>textDocument/inlayHint</c> for <paramref name="documentUri"/> and 0-based <paramref name="range"/>,
    /// supporting both string and <c>InlayHintLabelPart[]</c> labels without reflection.
    /// </summary>
    public async Task<IReadOnlyList<LspInlayHint>> RequestInlayHintsAsync(
        string documentUri,
        LspRange range,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(range);
        if (string.IsNullOrWhiteSpace(documentUri) || !IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { InlayHint: true })
        {
            return [];
        }

        try
        {
            var raw = await connection.SendRequest(
                "textDocument/inlayHint",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", documentUri);
                    writer.WriteEndObject();
                    writer.WritePropertyName("range");
                    LspModelJson.WriteRange(writer, range);
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || raw.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var hints = new List<LspInlayHint>(raw.GetArrayLength());
            foreach (var element in raw.EnumerateArray())
            {
                if (LspModelJson.TryReadInlayHint(element, out var hint) && hint is not null)
                {
                    hints.Add(hint);
                }
            }

            return hints;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/inlayHint failed: {rpc.Message}");
            }
            return [];
        }
    }

    // ---- code lens (textDocument/codeLens + codeLens/resolve) ----

    /// <summary>Queries <c>textDocument/codeLens</c> for <paramref name="documentUri"/> without reflection.</summary>
    public async Task<IReadOnlyList<LspCodeLens>> RequestCodeLensesAsync(
        string documentUri,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(documentUri) || !IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { CodeLens: true })
        {
            return [];
        }

        try
        {
            var raw = await connection.SendRequest(
                "textDocument/codeLens",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteStartObject("textDocument");
                    writer.WriteString("uri", documentUri);
                    writer.WriteEndObject();
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || raw.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var lenses = new List<LspCodeLens>(raw.GetArrayLength());
            foreach (var element in raw.EnumerateArray())
            {
                if (LspModelJson.TryReadCodeLens(element, out var lens) && lens is not null)
                {
                    lenses.Add(lens);
                }
            }

            return lenses;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request textDocument/codeLens failed: {rpc.Message}");
            }
            return [];
        }
    }

    /// <summary>
    /// Resolves a lazy <see cref="LspCodeLens"/> via <c>codeLens/resolve</c>, preserving its raw <c>data</c> JSON
    /// payload without reflection.
    /// </summary>
    public async Task<LspCodeLens?> ResolveCodeLensAsync(
        LspCodeLens lens,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lens);
        if (lens.Command is not null && string.IsNullOrWhiteSpace(lens.RawDataJson))
        {
            return lens;
        }

        if (!IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { CodeLensResolve: true })
        {
            return null;
        }

        JsonDocument? dataDoc = null;
        if (!string.IsNullOrWhiteSpace(lens.RawDataJson))
        {
            try
            {
                dataDoc = JsonDocument.Parse(lens.RawDataJson);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        Task<JsonElement> pending;
        using (dataDoc)
        {
            try
            {
                pending = connection.SendRequest(
                    "codeLens/resolve",
                    writer =>
                    {
                        writer.WriteStartObject();
                        writer.WritePropertyName("range");
                        LspModelJson.WriteRange(writer, lens.Range);
                        if (lens.Command is { } command)
                        {
                            writer.WritePropertyName("command");
                            LspModelJson.WriteCommand(writer, command);
                        }
                        if (dataDoc is not null)
                        {
                            writer.WritePropertyName("data");
                            dataDoc.RootElement.WriteTo(writer);
                        }
                        writer.WriteEndObject();
                    },
                    ct);
            }
            catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
            {
                return null;
            }
        }

        try
        {
            var raw = await pending.ConfigureAwait(false);
            if (!IsRunning || LspConvert.IsNull(raw))
            {
                return null;
            }

            if (!LspModelJson.TryReadCodeLens(raw, out var resolved) || resolved is null)
            {
                return null;
            }

            return resolved.RawDataJson is null && lens.RawDataJson is not null
                ? resolved with { RawDataJson = lens.RawDataJson }
                : resolved;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request codeLens/resolve failed: {rpc.Message}");
            }
            return null;
        }
    }

    // ---- workspace symbols (workspace/symbol) ----

    /// <summary>
    /// Queries <c>workspace/symbol</c> for symbols matching <paramref name="query"/>, supporting both
    /// <c>SymbolInformation[]</c> and LSP 3.17 <c>WorkspaceSymbol[]</c> responses without reflection.
    /// </summary>
    public async Task<IReadOnlyList<LspWorkspaceSymbol>> RequestWorkspaceSymbolsAsync(
        string query,
        CancellationToken ct = default)
    {
        if (!IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { WorkspaceSymbol: true })
        {
            return [];
        }

        var effectiveQuery = query ?? string.Empty;
        try
        {
            var raw = await connection.SendRequest(
                "workspace/symbol",
                writer =>
                {
                    writer.WriteStartObject();
                    writer.WriteString("query", effectiveQuery);
                    writer.WriteEndObject();
                },
                ct).ConfigureAwait(false);

            if (!IsRunning || raw.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var symbols = new List<LspWorkspaceSymbol>(raw.GetArrayLength());
            foreach (var element in raw.EnumerateArray())
            {
                if (LspModelJson.TryReadWorkspaceSymbol(element, out var symbol) && symbol is not null)
                {
                    symbols.Add(symbol);
                }
            }

            return symbols;
        }
        catch (Exception e) when (e is JsonRpcException or IOException or JsonException)
        {
            if (e is JsonRpcException rpc && !rpc.IsCancellation)
            {
                Log(LanguageClientMessageType.Error, $"Request workspace/symbol failed: {rpc.Message}");
            }
            return [];
        }
    }

    // ---- pull diagnostics (LSP 3.17) ----

    /// <summary>
    /// Pulls <c>textDocument/diagnostic</c> for an open document URI when the server supports pull diagnostics,
    /// updating markers and raising <see cref="DiagnosticsPublished"/> through the same pipeline as push diagnostics.
    /// </summary>
    public Task<IReadOnlyList<LanguageClientDiagnostic>> RequestDiagnosticsAsync(
        Uri documentUri,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentUri);
        if (FindOpenDocument(documentUri) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientDiagnostic>>([]);
        }
        return RequestDiagnosticsCoreAsync(document, cancellationToken);
    }

    internal Task<IReadOnlyList<LanguageClientDiagnostic>> RequestDiagnosticsAsync(
        TextModel model,
        CancellationToken cancellationToken = default)
    {
        if (GetDocument(model) is not { } document)
        {
            return Task.FromResult<IReadOnlyList<LanguageClientDiagnostic>>([]);
        }
        return RequestDiagnosticsCoreAsync(document, cancellationToken);
    }

    private async Task<IReadOnlyList<LanguageClientDiagnostic>> RequestDiagnosticsCoreAsync(
        LspDocument document,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _capabilities is not { DiagnosticProvider: true })
        {
            return [];
        }
        document.CancelPendingPullDiagnostics();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, document.DetachToken);
        var expectedVersion = document.Model.GetVersionId();
        return await PullDiagnosticsAsync(document, expectedVersion, linked.Token).ConfigureAwait(false);
    }

    internal async Task RunScheduledPullDiagnosticsAsync(
        LspDocument document,
        bool debounced,
        int expectedVersion,
        CancellationToken cancellationToken)
    {
        try
        {
            if (debounced && _options.PullDiagnosticsDebounce > TimeSpan.Zero)
            {
                await Task.Delay(_options.PullDiagnosticsDebounce, cancellationToken).ConfigureAwait(false);
            }
            if (cancellationToken.IsCancellationRequested || !IsRunning || !document.IsOpen || document.IsDetached
                || document.Model.IsDisposed() || document.Model.GetVersionId() != expectedVersion)
            {
                return;
            }
            await PullDiagnosticsAsync(document, expectedVersion, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task<IReadOnlyList<LanguageClientDiagnostic>> PullDiagnosticsAsync(
        LspDocument document,
        int expectedVersion,
        CancellationToken cancellationToken)
    {
        if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
            || _connection is not { IsClosed: false } connection
            || _capabilities is not { DiagnosticProvider: true } capabilities)
        {
            return [];
        }

        var identifiers = capabilities.GetDiagnosticIdentifiersForDocument(document.LanguageId, document.DocumentUri);
        if (identifiers.Count == 0)
        {
            return [];
        }

        var updates = new List<(string? Identifier, bool IsFull, string? ResultId, IReadOnlyList<LspPublishedDiagnostic>? Items)>(identifiers.Count);

        foreach (var identifier in identifiers)
        {
            if (cancellationToken.IsCancellationRequested || !IsRunning || !document.IsOpen || document.IsDetached
                || document.Model.IsDisposed() || document.Model.GetVersionId() != expectedVersion)
            {
                return [];
            }

            var parameters = new DocumentDiagnosticParams(document.Identifier)
            {
                Identifier = identifier,
                PreviousResultId = document.GetDiagnosticResultId(identifier),
            };

            JsonElement raw;
            try
            {
                raw = await connection.SendRequest("textDocument/diagnostic", parameters, s_json.DocumentDiagnosticParams, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonRpcException e)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return [];
                }
                if (!e.IsCancellation)
                {
                    var label = identifier ?? "default";
                    Log(LanguageClientMessageType.Warning, $"Request textDocument/diagnostic ({label}) failed: {e.Message}");
                }
                continue;
            }
            catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException)
            {
                return [];
            }

            if (cancellationToken.IsCancellationRequested || !IsRunning || !document.IsOpen || document.IsDetached
                || document.Model.IsDisposed() || document.Model.GetVersionId() != expectedVersion)
            {
                return [];
            }
            if (LspConvert.IsNull(raw))
            {
                continue;
            }

            LspDocumentDiagnosticReport? report;
            try
            {
                report = raw.Deserialize(s_json.LspDocumentDiagnosticReport);
            }
            catch (JsonException e)
            {
                Log(LanguageClientMessageType.Warning, $"Failed to parse textDocument/diagnostic response: {e.Message}");
                continue;
            }
            if (report is null)
            {
                continue;
            }

            if (string.Equals(report.Kind, "unchanged", StringComparison.OrdinalIgnoreCase))
            {
                updates.Add((identifier, IsFull: false, report.ResultId, Items: null));
            }
            else
            {
                var items = ParsePublishedDiagnostics(report.Items, raw, "items");
                updates.Add((identifier, IsFull: true, report.ResultId, items));
            }
        }

        if (updates.Count == 0)
        {
            return [];
        }

        return await RunOnContextAsync<IReadOnlyList<LanguageClientDiagnostic>>(() =>
        {
            if (!IsRunning || !document.IsOpen || document.IsDetached || document.Model.IsDisposed()
                || document.Model.GetVersionId() != expectedVersion)
            {
                return [];
            }

            var anyFull = false;
            foreach (var update in updates)
            {
                if (update.IsFull)
                {
                    document.UpdateDiagnosticBucketFull(update.Identifier, update.ResultId, update.Items!);
                    anyFull = true;
                }
                else
                {
                    document.UpdateDiagnosticBucketUnchanged(update.Identifier, update.ResultId);
                }
            }

            var merged = document.BuildMergedPullDiagnostics(identifiers);
            if (anyFull)
            {
                return ApplyPublishedDiagnostics(document.Uri, expectedVersion, merged, document);
            }
            if (merged.Count > 0)
            {
                return LspConvert.ToPublicDiagnostics(merged);
            }
            var existing = document.CurrentDiagnostics;
            if (existing.Count > 0)
            {
                return LspConvert.ToPublicDiagnostics(existing);
            }
            return _diagnostics.TryGetValue(document.UriKey, out var cached)
                ? LspConvert.ToPublicDiagnostics(cached.Items)
                : [];
        }).ConfigureAwait(false);
    }

    // ---- workspace pull diagnostics (LSP 3.17 workspace/diagnostic) ----

    /// <summary>
    /// Pulls workspace-wide diagnostics (<c>workspace/diagnostic</c>) across all workspace-diagnostic providers,
    /// supporting both direct <c>items</c> responses and streaming <c>$/progress</c> (<c>partialResultToken</c>) chunks.
    /// Full reports for unopened files are stored and published through <see cref="DiagnosticsPublished"/>; open files
    /// also update their editor markers without clobbering document-only diagnostic identifiers.
    /// </summary>
    public Task<IReadOnlyDictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>> RequestWorkspaceDiagnosticsAsync(
        CancellationToken cancellationToken = default)
    {
        CancelPendingAutoWorkspacePull();
        return PullWorkspaceDiagnosticsAsync(cancellationToken, isAutomatic: false);
    }

    private void ScheduleWorkspaceDiagnosticsPull()
    {
        if (!IsRunning || _capabilities is not { DiagnosticProvider: true, DiagnosticWorkspaceDiagnostics: true })
        {
            return;
        }
        CancellationTokenSource? previous;
        var next = new CancellationTokenSource();
        lock (_workspaceDiagLock)
        {
            previous = _autoWorkspacePullCts;
            _autoWorkspacePullCts = next;
        }
        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            previous.Dispose();
        }
        _ = RunScheduledWorkspaceDiagnosticsPullAsync(next.Token);
    }

    private async Task RunScheduledWorkspaceDiagnosticsPullAsync(CancellationToken cancellationToken)
    {
        try
        {
            await PullWorkspaceDiagnosticsAsync(cancellationToken, isAutomatic: true).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task<IReadOnlyDictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>> PullWorkspaceDiagnosticsAsync(
        CancellationToken cancellationToken,
        bool isAutomatic)
    {
        if (!IsRunning || _connection is not { IsClosed: false } connection
            || _capabilities is not { DiagnosticProvider: true, DiagnosticWorkspaceDiagnostics: true } capabilities)
        {
            return new Dictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>();
        }

        var identifiers = capabilities.GetWorkspaceDiagnosticIdentifiers();
        if (identifiers.Count == 0)
        {
            identifiers = [capabilities.DiagnosticIdentifier];
        }

        if (identifiers.Count == 1)
        {
            await PullSingleWorkspaceDiagnosticIdentifierAsync(connection, capabilities, identifiers[0], cancellationToken, isAutomatic).ConfigureAwait(false);
        }
        else
        {
            var tasks = new Task[identifiers.Count];
            for (var i = 0; i < identifiers.Count; i++)
            {
                tasks[i] = PullSingleWorkspaceDiagnosticIdentifierAsync(connection, capabilities, identifiers[i], cancellationToken, isAutomatic);
            }
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        if (!IsRunning)
        {
            return new Dictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>();
        }

        return await RunOnContextAsync(BuildWorkspaceDiagnosticsSnapshotOnContext).ConfigureAwait(false);
    }

    private async Task PullSingleWorkspaceDiagnosticIdentifierAsync(
        JsonRpcConnection connection,
        LspServerCapabilities capabilities,
        string? identifier,
        CancellationToken cancellationToken,
        bool isAutomatic)
    {
        if (cancellationToken.IsCancellationRequested || !IsRunning)
        {
            return;
        }

        var previousIds = BuildWorkspacePreviousResultIds(identifier);
        var partialToken = $"awaui-ws-diag-{Interlocked.Increment(ref _nextProgressTokenId)}";

        // OnProgress runs on _context (same UI thread as publishDiagnostics), so each streaming $/progress chunk from
        // long-lived servers (such as pyright-langserver in diagnosticMode="workspace") is applied immediately without
        // waiting for the workspace/diagnostic RPC response to complete.
        _progressHandlers[partialToken] = value =>
        {
            if (cancellationToken.IsCancellationRequested || !IsRunning)
            {
                return;
            }
            var chunkItems = new List<(LspWorkspaceDocumentDiagnosticReport Report, JsonElement Raw)>();
            ExtractWorkspaceReportItems(value, chunkItems);
            if (chunkItems.Count > 0)
            {
                ApplyWorkspaceDiagnosticItemsOnContext(identifier, chunkItems, capabilities);
            }
        };

        JsonElement raw = default;
        var succeeded = false;
        try
        {
            var parameters = new WorkspaceDiagnosticParams(previousIds)
            {
                Identifier = identifier,
                PartialResultToken = partialToken,
            };
            raw = await connection.SendRequest("workspace/diagnostic", parameters, s_json.WorkspaceDiagnosticParams, cancellationToken).ConfigureAwait(false);
            succeeded = true;
        }
        catch (JsonRpcException e)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            if (!e.IsCancellation && !(isAutomatic && e.Code == JsonRpcErrorCodes.MethodNotFound))
            {
                var label = identifier ?? "default";
                Log(LanguageClientMessageType.Warning, $"Request workspace/diagnostic ({label}) failed: {e.Message}");
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException)
        {
            return;
        }
        finally
        {
            // Flush the synchronization context barrier before removing the progress handler so every $/progress
            // notification posted before the response frame has already been applied in arrival order.
            if (succeeded && IsRunning)
            {
                await RunOnContextAsync(static () => 0).ConfigureAwait(false);
            }
            _progressHandlers.TryRemove(partialToken, out _);
        }

        if (!succeeded || cancellationToken.IsCancellationRequested || !IsRunning || LspConvert.IsNull(raw))
        {
            return;
        }

        var finalItems = new List<(LspWorkspaceDocumentDiagnosticReport Report, JsonElement Raw)>();
        ExtractWorkspaceReportItems(raw, finalItems);
        if (finalItems.Count > 0)
        {
            await RunOnContextAsync(() =>
            {
                if (!cancellationToken.IsCancellationRequested && IsRunning)
                {
                    ApplyWorkspaceDiagnosticItemsOnContext(identifier, finalItems, capabilities);
                }
                return 0;
            }).ConfigureAwait(false);
        }
    }

    private void ApplyWorkspaceDiagnosticItemsOnContext(
        string? identifier,
        IReadOnlyList<(LspWorkspaceDocumentDiagnosticReport Report, JsonElement Raw)> items,
        LspServerCapabilities capabilities)
    {
        if (!IsRunning || items.Count == 0)
        {
            return;
        }

        var bucketKey = string.IsNullOrEmpty(identifier) ? string.Empty : identifier;
        var fullUpdatedUris = new Dictionary<string, (string OriginalUri, int? Version)>(StringComparer.Ordinal);

        lock (_workspaceDiagLock)
        {
            foreach (var (report, rawReport) in items)
            {
                if (string.IsNullOrWhiteSpace(report.Uri))
                {
                    continue;
                }
                var uriKey = LspConvert.UriKey(report.Uri);
                if (!_workspaceDiagnostics.TryGetValue(uriKey, out var state))
                {
                    state = new WorkspaceDiagnosticState(report.Uri, LspConvert.ToUri(report.Uri));
                    _workspaceDiagnostics[uriKey] = state;
                }
                if (!state.Buckets.TryGetValue(bucketKey, out var bucket))
                {
                    bucket = new PullDiagnosticBucket();
                    state.Buckets[bucketKey] = bucket;
                }

                var openDoc = FindDocument(report.Uri);
                if (string.Equals(report.Kind, "unchanged", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(report.ResultId))
                    {
                        bucket.ResultId = report.ResultId;
                    }
                    if (openDoc is { IsOpen: true })
                    {
                        openDoc.UpdateDiagnosticBucketUnchanged(identifier, report.ResultId);
                    }
                }
                else
                {
                    var parsed = ParsePublishedDiagnostics(report.Items, rawReport, "items");
                    bucket.ResultId = report.ResultId;
                    bucket.Items = parsed;
                    if (openDoc is { IsOpen: true })
                    {
                        openDoc.UpdateDiagnosticBucketFull(identifier, report.ResultId, parsed);
                    }
                    fullUpdatedUris[uriKey] = (report.Uri, report.Version);
                }
            }
        }

        foreach (var (uriKey, (originalUri, version)) in fullUpdatedUris)
        {
            if (FindDocument(originalUri) is { IsOpen: true } openDoc)
            {
                var mergedOpen = openDoc.BuildMergedPullDiagnostics(
                    capabilities.GetDiagnosticIdentifiersForDocument(openDoc.LanguageId, openDoc.DocumentUri));
                ApplyPublishedDiagnostics(openDoc.Uri, openDoc.Model.GetVersionId(), mergedOpen, openDoc);
            }
            else
            {
                var mergedClosed = MergeWorkspaceState(uriKey);
                ApplyPublishedDiagnostics(originalUri, version, mergedClosed);
            }
        }
    }

    private IReadOnlyDictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>> BuildWorkspaceDiagnosticsSnapshotOnContext()
    {
        var snapshot = new Dictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>();
        if (!IsRunning)
        {
            return snapshot;
        }
        List<(string UriKey, Uri DocumentUri, string OriginalUri)> entries;
        lock (_workspaceDiagLock)
        {
            entries = new List<(string, Uri, string)>(_workspaceDiagnostics.Count);
            foreach (var (uriKey, state) in _workspaceDiagnostics)
            {
                entries.Add((uriKey, state.DocumentUri, state.OriginalUri));
            }
        }
        foreach (var (uriKey, documentUri, originalUri) in entries)
        {
            if (FindDocument(originalUri) is { IsOpen: true } openDoc)
            {
                snapshot[openDoc.DocumentUri] = LspConvert.ToPublicDiagnostics(openDoc.BuildMergedPullDiagnostics());
            }
            else
            {
                snapshot[documentUri] = LspConvert.ToPublicDiagnostics(MergeWorkspaceState(uriKey));
            }
        }
        return snapshot;
    }

    private LspPreviousResultId[] BuildWorkspacePreviousResultIds(string? identifier)
    {
        var bucketKey = string.IsNullOrEmpty(identifier) ? string.Empty : identifier;
        lock (_workspaceDiagLock)
        {
            if (_workspaceDiagnostics.Count == 0)
            {
                return [];
            }
            var list = new List<LspPreviousResultId>();
            foreach (var state in _workspaceDiagnostics.Values)
            {
                if (state.Buckets.TryGetValue(bucketKey, out var bucket) && !string.IsNullOrEmpty(bucket.ResultId))
                {
                    list.Add(new LspPreviousResultId(state.OriginalUri, bucket.ResultId));
                }
            }
            return list.Count == 0 ? [] : list.ToArray();
        }
    }

    private IReadOnlyList<LspPublishedDiagnostic> MergeWorkspaceState(string uriKey)
    {
        lock (_workspaceDiagLock)
        {
            if (!_workspaceDiagnostics.TryGetValue(uriKey, out var state) || state.Buckets.Count == 0)
            {
                return [];
            }
            var merged = new List<LspPublishedDiagnostic>();
            var seen = new HashSet<DiagnosticDedupKey>();
            foreach (var bucket in state.Buckets.Values)
            {
                LspDocument.AppendDeduplicated(bucket.Items, merged, seen);
            }
            return merged;
        }
    }

    private static void ExtractWorkspaceReportItems(
        JsonElement container,
        List<(LspWorkspaceDocumentDiagnosticReport Report, JsonElement Raw)> target)
    {
        JsonElement itemsArray;
        if (container.ValueKind == JsonValueKind.Object
            && container.TryGetProperty("items", out var prop)
            && prop.ValueKind == JsonValueKind.Array)
        {
            itemsArray = prop;
        }
        else if (container.ValueKind == JsonValueKind.Array)
        {
            itemsArray = container;
        }
        else
        {
            return;
        }

        foreach (var element in itemsArray.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                continue;
            }
            try
            {
                var report = element.Deserialize(s_json.LspWorkspaceDocumentDiagnosticReport);
                if (report is not null)
                {
                    target.Add((report, element.Clone()));
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private void CancelPendingAutoWorkspacePull()
    {
        CancellationTokenSource? previous;
        lock (_workspaceDiagLock)
        {
            previous = _autoWorkspacePullCts;
            _autoWorkspacePullCts = null;
        }
        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            previous.Dispose();
        }
    }

    private void ClearWorkspaceDiagnosticsState()
    {
        CancelPendingAutoWorkspacePull();
        _progressHandlers.Clear();
        lock (_workspaceDiagLock)
        {
            _workspaceDiagnostics.Clear();
        }
    }

    private sealed class WorkspaceDiagnosticState(string originalUri, Uri documentUri)
    {
        public string OriginalUri { get; } = originalUri;

        public Uri DocumentUri { get; } = documentUri;

        public Dictionary<string, PullDiagnosticBucket> Buckets { get; } = new(StringComparer.Ordinal);
    }

    // ---- helpers ----

    private LspDocument? FindOpenDocument(Uri documentUri)
    {
        if (_state != State.Running)
        {
            return null;
        }
        var doc = FindDocument(LspConvert.FromUri(documentUri));
        return doc is { IsOpen: true, IsDetached: false } ? doc : null;
    }

    private string StorePendingCodeActionResolve(JsonElement element)
    {
        var token = $"ca-{Interlocked.Increment(ref _nextCodeActionResolveId)}";
        lock (_codeActionResolveLock)
        {
            _pendingCodeActionResolves[token] = element;
            _pendingCodeActionResolveOrder.Enqueue(token);
            while (_pendingCodeActionResolves.Count > MaxPendingCodeActionResolves && _pendingCodeActionResolveOrder.TryDequeue(out var oldest))
            {
                _pendingCodeActionResolves.Remove(oldest);
            }
        }
        return token;
    }

    private bool TryGetPendingCodeActionResolve(string token, out JsonElement element)
    {
        lock (_codeActionResolveLock)
        {
            return _pendingCodeActionResolves.TryGetValue(token, out element);
        }
    }

    private void ClearPendingCodeActionResolves()
    {
        lock (_codeActionResolveLock)
        {
            _pendingCodeActionResolves.Clear();
            _pendingCodeActionResolveOrder.Clear();
        }
    }

    private Task<T> RunOnContextAsync<T>(Func<T> action)
    {
        var context = _context;
        if (context is null || ReferenceEquals(SynchronizationContext.Current, context))
        {
            return Task.FromResult(action());
        }
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Post(_ =>
        {
            try
            {
                tcs.TrySetResult(action());
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        }, null);
        return tcs.Task;
    }
}
