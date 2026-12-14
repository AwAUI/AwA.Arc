// The messages a language server sends the client: diagnostics, window messages, workspace edits, configuration,
// dynamic capability registrations, and refresh requests (specification 3.17).

using System.Text.Json;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Lsp.JsonRpc;
using AwA.Arc.Editor.Lsp.Protocol;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;

namespace AwA.Arc.Editor.Lsp;

/// <summary>A diagnostic the server published: the marker it shows and the protocol value code actions send back.</summary>
internal sealed record LspPublishedDiagnostic(MarkerData Marker, JsonElement Raw);

/// <summary>The diagnostics a server last published for one document.</summary>
internal sealed record LspPublishedDiagnostics(string Uri, int? Version, IReadOnlyList<LspPublishedDiagnostic> Items);

public sealed partial class LanguageClient
{
    private void RegisterHandlers(JsonRpcConnection connection)
    {
        connection.OnNotification("textDocument/publishDiagnostics", OnPublishDiagnostics);
        connection.OnNotification("window/showMessage", parameters => OnMessage(parameters, show: true));
        connection.OnNotification("window/logMessage", parameters => OnMessage(parameters, show: false));
        connection.OnNotification("$/progress", OnProgress);
        connection.OnNotification("workspace/projectInitializationComplete", OnProjectInitializationComplete);
        connection.OnRequest("window/showMessageRequest", OnShowMessageRequest);
        connection.OnRequest("workspace/applyEdit", OnApplyEdit);
        connection.OnRequest("workspace/configuration", OnConfiguration);
        connection.OnRequest("workspace/workspaceFolders", OnWorkspaceFolders);
        connection.OnRequest("client/registerCapability", OnRegisterCapability);
        connection.OnRequest("client/unregisterCapability", OnUnregisterCapability);
        connection.OnRequest("window/workDoneProgress/create", static (_, _) => Task.FromResult<JsonValueWriter?>(null));
        connection.OnRequest("workspace/semanticTokens/refresh", (_, _) => Refresh(static registration => registration.Providers.RefreshSemanticTokens()));
        connection.OnRequest("workspace/inlayHint/refresh", (_, _) => Refresh(static registration => registration.Providers.RefreshInlayHints()));
        connection.OnRequest("workspace/codeLens/refresh", (_, _) => Refresh(static registration => registration.Providers.RefreshCodeLenses()));
        connection.OnRequest("workspace/foldingRange/refresh", (_, _) => Refresh(static registration => registration.Providers.RefreshFoldingRanges()));
        connection.OnRequest("workspace/diagnostic/refresh", OnDiagnosticRefresh);
    }

    private void OnPublishDiagnostics(JsonElement parameters)
    {
        var published = parameters.Deserialize(s_json.PublishDiagnosticsParams);
        if (published is null)
        {
            return;
        }
        var items = ParsePublishedDiagnostics(published.Diagnostics, parameters, "diagnostics");
        ApplyPublishedDiagnostics(published.Uri, published.Version, items);
    }

    private static List<LspPublishedDiagnostic> ParsePublishedDiagnostics(
        LspDiagnostic[]? diagnostics,
        JsonElement container,
        string arrayPropertyName)
    {
        if (diagnostics is null || diagnostics.Length == 0)
        {
            return [];
        }
        var items = new List<LspPublishedDiagnostic>(diagnostics.Length);
        if (container.ValueKind == JsonValueKind.Object
            && container.TryGetProperty(arrayPropertyName, out var raw)
            && raw.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var element in raw.EnumerateArray())
            {
                if (index < diagnostics.Length)
                {
                    items.Add(new LspPublishedDiagnostic(LspConvert.ToMarkerData(diagnostics[index]), element.Clone()));
                }
                index++;
            }
        }
        else
        {
            foreach (var diagnostic in diagnostics)
            {
                var rawElement = JsonSerializer.SerializeToElement(diagnostic, s_json.LspDiagnostic);
                items.Add(new LspPublishedDiagnostic(LspConvert.ToMarkerData(diagnostic), rawElement));
            }
        }
        return items;
    }

    internal IReadOnlyList<LanguageClientDiagnostic> ApplyPublishedDiagnostics(
        string uri,
        int? version,
        IReadOnlyList<LspPublishedDiagnostic> items,
        LspDocument? targetDocument = null)
    {
        var diagnostics = new LspPublishedDiagnostics(uri, version, items);
        var key = targetDocument?.UriKey ?? LspConvert.UriKey(uri);
        var applied = true;
        var document = targetDocument ?? FindDocument(uri);
        if (document is { IsOpen: true })
        {
            applied = document.ApplyDiagnostics(diagnostics);
        }
        if (applied)
        {
            if (items.Count == 0)
            {
                _diagnostics.Remove(key);
            }
            else
            {
                _diagnostics[key] = diagnostics;
            }
        }
        var publishedUri = document?.DocumentUri ?? LspConvert.ToUri(uri);
        NotifyProtocolEvent(LanguageClientProtocolEventKind.PublishDiagnostics, publishedUri, version);
        var publicItems = LspConvert.ToPublicDiagnostics(items);
        DiagnosticsPublished?.Invoke(this, new LanguageClientDiagnosticsEventArgs(publishedUri, version, publicItems, applied));
        return publicItems;
    }

    private Task<JsonValueWriter?> OnRegisterCapability(JsonElement parameters, CancellationToken cancellationToken)
    {
        if (_capabilities is not { } capabilities || LspConvert.IsNull(parameters))
        {
            return Task.FromResult<JsonValueWriter?>(null);
        }
        RegistrationParams? parsed;
        try
        {
            parsed = parameters.Deserialize(s_json.RegistrationParams);
        }
        catch (JsonException e)
        {
            Log(LanguageClientMessageType.Warning, $"Failed to parse client/registerCapability: {e.Message}");
            return Task.FromResult<JsonValueWriter?>(null);
        }
        if (parsed?.Registrations is { Length: > 0 } registrations)
        {
            var delta = capabilities.ApplyRegistrations(registrations);
            if (delta.Changed)
            {
                RefreshActiveFeatureRegistrations();
                if (delta.OpenCloseEnabled)
                {
                    foreach (var document in _documents.ToList())
                    {
                        if (document.IsOpen && !document.IsDetached)
                        {
                            document.EnsureDidOpenSent();
                        }
                    }
                }
                if (delta.DiagnosticRegistered)
                {
                    TriggerPullDiagnosticsForOpenDocuments();
                }
                if (delta.WorkspaceDiagnosticsRegistered)
                {
                    ScheduleWorkspaceDiagnosticsPull();
                }
                CapabilitiesChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        return Task.FromResult<JsonValueWriter?>(null);
    }

    private Task<JsonValueWriter?> OnUnregisterCapability(JsonElement parameters, CancellationToken cancellationToken)
    {
        if (_capabilities is not { } capabilities || LspConvert.IsNull(parameters))
        {
            return Task.FromResult<JsonValueWriter?>(null);
        }
        UnregistrationParams? parsed;
        try
        {
            parsed = parameters.Deserialize(s_json.UnregistrationParams);
        }
        catch (JsonException e)
        {
            Log(LanguageClientMessageType.Warning, $"Failed to parse client/unregisterCapability: {e.Message}");
            return Task.FromResult<JsonValueWriter?>(null);
        }
        if (parsed?.Unregisterations is { Length: > 0 } unregistrations && capabilities.RemoveRegistrations(unregistrations))
        {
            RefreshActiveFeatureRegistrations();
            foreach (var document in _documents.ToList())
            {
                if (document.IsOpen && !document.IsDetached)
                {
                    document.PrunePullDiagnosticBuckets(capabilities.GetDiagnosticIdentifiersForDocument(document.LanguageId, document.DocumentUri));
                }
            }
            CapabilitiesChanged?.Invoke(this, EventArgs.Empty);
        }
        return Task.FromResult<JsonValueWriter?>(null);
    }

    private Task<JsonValueWriter?> OnDiagnosticRefresh(JsonElement parameters, CancellationToken cancellationToken)
    {
        if (_capabilities is { DiagnosticProvider: true } capabilities)
        {
            TriggerPullDiagnosticsForOpenDocuments();
            if (capabilities.DiagnosticWorkspaceDiagnostics)
            {
                ScheduleWorkspaceDiagnosticsPull();
            }
        }
        return Task.FromResult<JsonValueWriter?>(null);
    }

    private void OnProjectInitializationComplete(JsonElement parameters)
    {
        if (_capabilities is { DiagnosticProvider: true } capabilities)
        {
            TriggerPullDiagnosticsForOpenDocuments();
            if (capabilities.DiagnosticWorkspaceDiagnostics)
            {
                ScheduleWorkspaceDiagnosticsPull();
            }
        }
        ProjectInitializationCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void OnProgress(JsonElement parameters)
    {
        if (parameters.ValueKind != JsonValueKind.Object || !parameters.TryGetProperty("token", out var tokenElement))
        {
            return;
        }
        var tokenKey = tokenElement.ValueKind == JsonValueKind.String
            ? tokenElement.GetString()
            : tokenElement.GetRawText();
        if (string.IsNullOrEmpty(tokenKey) || !_progressHandlers.TryGetValue(tokenKey, out var handler))
        {
            return;
        }
        if (parameters.TryGetProperty("value", out var valueElement))
        {
            handler(valueElement.Clone());
        }
    }

    private void RefreshActiveFeatureRegistrations()
    {
        foreach (var registration in _registrations.ToList())
        {
            registration.Refresh();
        }
    }

    private void TriggerPullDiagnosticsForOpenDocuments()
    {
        foreach (var document in _documents.ToList())
        {
            if (document.IsOpen && !document.IsDetached)
            {
                document.SchedulePullDiagnostics(debounced: false);
            }
        }
    }

    private void OnMessage(JsonElement parameters, bool show)
    {
        var message = parameters.Deserialize(s_json.ShowMessageParams);
        if (message is null)
        {
            return;
        }
        var args = new LanguageClientMessageEventArgs(ToMessageType(message.Type), message.Message);
        (show ? ShowMessage : LogMessage)?.Invoke(this, args);
    }

    private async Task<JsonValueWriter?> OnShowMessageRequest(JsonElement parameters, CancellationToken cancellationToken)
    {
        var request = parameters.Deserialize(s_json.ShowMessageRequestParams);
        if (request is null || _options.ShowMessageRequest is not { } handler)
        {
            return null;
        }
        var titles = request.Actions?.Select(static action => action.Title).ToList() ?? [];
        var chosen = await handler(new LanguageClientMessageEventArgs(ToMessageType(request.Type), request.Message), titles, cancellationToken);
        if (chosen is null)
        {
            return null;
        }
        var item = new MessageActionItem(chosen);
        return writer => JsonSerializer.Serialize(writer, item, s_json.MessageActionItem);
    }

    private async Task<JsonValueWriter?> OnApplyEdit(JsonElement parameters, CancellationToken cancellationToken)
    {
        var request = parameters.Deserialize(s_json.ApplyWorkspaceEditParams);
        if (request is null)
        {
            var invalid = new ApplyWorkspaceEditResult(false) { FailureReason = "The edit could not be read." };
            return writer => JsonSerializer.Serialize(writer, invalid, s_json.ApplyWorkspaceEditResult);
        }

        ApplyWorkspaceEditResult result;
        if (_options.ApplyWorkspaceEditAsync is { } hostApply)
        {
            var publicEdit = LspConvert.ToPublicWorkspaceEdit(request.Edit);
            try
            {
                var hostResult = await hostApply(publicEdit, cancellationToken).ConfigureAwait(false);
                result = hostResult is null
                    ? new ApplyWorkspaceEditResult(false) { FailureReason = "The host workspace edit handler returned no result." }
                    : new ApplyWorkspaceEditResult(hostResult.Applied)
                    {
                        FailureReason = hostResult.FailureReason,
                        FailedChange = hostResult.FailedChange,
                    };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Log(LanguageClientMessageType.Error, $"Host workspace/applyEdit handler failed: {e.Message}");
                result = new ApplyWorkspaceEditResult(false) { FailureReason = e.Message };
            }
        }
        else
        {
            result = ApplyWorkspaceEdit(LspConvert.ToWorkspaceEdit(request.Edit));
        }

        return writer => JsonSerializer.Serialize(writer, result, s_json.ApplyWorkspaceEditResult);
    }

    /// <summary>
    /// Applies a workspace edit to the attached documents, all or nothing: a file operation, a document that is not
    /// attached or a version that does not match fails the whole edit (the client announces failureHandling "abort"
    /// and no resource operations). Each document's edits are one undo step.
    /// </summary>
    internal ApplyWorkspaceEditResult ApplyWorkspaceEdit(WorkspaceEdit edit)
    {
        var byDocument = new List<(LspDocument Document, List<SingleEditOperation> Operations)>();
        for (var i = 0; i < edit.Edits.Count; i++)
        {
            switch (edit.Edits[i])
            {
                case WorkspaceTextEdit textEdit:
                    var document = FindDocument(LspConvert.FromUri(textEdit.Resource));
                    if (document is not { IsOpen: true })
                    {
                        return new ApplyWorkspaceEditResult(false) { FailureReason = $"The document {textEdit.Resource} is not open.", FailedChange = i };
                    }
                    if (textEdit.VersionId is { } version && version != document.Model.GetVersionId())
                    {
                        return new ApplyWorkspaceEditResult(false) { FailureReason = $"The document {textEdit.Resource} has changed (version {document.Model.GetVersionId()}, the edit is for {version}).", FailedChange = i };
                    }
                    var entry = byDocument.FirstOrDefault(pair => pair.Document == document);
                    if (entry.Document is null)
                    {
                        entry = (document, new List<SingleEditOperation>());
                        byDocument.Add(entry);
                    }
                    var model = document.Model;
                    entry.Operations.Add(new SingleEditOperation(model.ValidateRange(textEdit.TextEdit.Range), LspConvert.NormalizeEol(textEdit.TextEdit.Text, model.GetEOL())));
                    break;
                default:
                    return new ApplyWorkspaceEditResult(false) { FailureReason = "File operations are not supported.", FailedChange = i };
            }
        }
        foreach (var (document, operations) in byDocument)
        {
            var model = document.Model;
            model.PushStackElement();
            model.PushEditOperations(null, operations, null);
            model.PushStackElement();
        }
        return new ApplyWorkspaceEditResult(true);
    }

    private Task<JsonValueWriter?> OnConfiguration(JsonElement parameters, CancellationToken cancellationToken)
    {
        var values = new List<JsonElement?>();
        if (parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            var provider = _options.ConfigurationProvider;
            foreach (var item in items.EnumerateArray())
            {
                if (provider is null || item.ValueKind != JsonValueKind.Object)
                {
                    values.Add(null);
                    continue;
                }
                var section = item.TryGetProperty("section", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
                Uri? scopeUri = item.TryGetProperty("scopeUri", out var u) && u.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(u.GetString())
                    ? LspConvert.ToUri(u.GetString()!)
                    : null;
                try
                {
                    values.Add(provider(section, scopeUri));
                }
                catch
                {
                    values.Add(null);
                }
            }
        }
        return Task.FromResult<JsonValueWriter?>(writer =>
        {
            writer.WriteStartArray();
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i] is { ValueKind: not JsonValueKind.Undefined } element)
                {
                    element.WriteTo(writer);
                }
                else
                {
                    writer.WriteNullValue();
                }
            }
            writer.WriteEndArray();
        });
    }

    private Task<JsonValueWriter?> OnWorkspaceFolders(JsonElement parameters, CancellationToken cancellationToken)
    {
        var folders = BuildWorkspaceFolders();
        if (folders is null || folders.Length == 0)
        {
            return Task.FromResult<JsonValueWriter?>(null);
        }
        return Task.FromResult<JsonValueWriter?>(writer =>
        {
            writer.WriteStartArray();
            foreach (var folder in folders)
            {
                writer.WriteStartObject();
                writer.WriteString("uri", folder.Uri);
                writer.WriteString("name", folder.Name);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        });
    }

    private Task<JsonValueWriter?> Refresh(Action<LspFeatureRegistration> refresh)
    {
        foreach (var registration in _registrations.ToList())
        {
            refresh(registration);
        }
        return Task.FromResult<JsonValueWriter?>(null);
    }

    private static LanguageClientMessageType ToMessageType(int type) =>
        type is >= 1 and <= 5 ? (LanguageClientMessageType)type : LanguageClientMessageType.Info;
}
