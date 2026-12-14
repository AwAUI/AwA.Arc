using System.Collections.Concurrent;
using System.IO.Pipelines;
using System.Text.Json;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Lsp;
using AwA.Arc.Editor.Lsp.JsonRpc;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class LanguageClientMultiLanguageTests
{
    private sealed class InMemoryLspServer : IAsyncDisposable
    {
        private readonly Pipe _clientToServer = new();
        private readonly Pipe _serverToClient = new();
        private readonly JsonRpcConnection _serverConnection;
        private readonly Stream _clientInput;
        private readonly Stream _clientOutput;
        private readonly Stream _serverInput;
        private readonly Stream _serverOutput;

        public InMemoryLspServer(string initializeCapabilitiesJson, string serverName = "test-lsp")
        {
            _clientInput = _serverToClient.Reader.AsStream();
            _clientOutput = _clientToServer.Writer.AsStream();
            _serverInput = _clientToServer.Reader.AsStream();
            _serverOutput = _serverToClient.Writer.AsStream();

            _serverConnection = new JsonRpcConnection(_serverInput, _serverOutput);
            _serverConnection.OnRequest("initialize", (parameters, _) =>
            {
                InitializeParams = parameters.Clone();
                var payload = $$"""
                {
                  "capabilities": {{initializeCapabilitiesJson}},
                  "serverInfo": { "name": "{{serverName}}", "version": "1.0.0" }
                }
                """;
                return Task.FromResult<JsonValueWriter?>(WriteRawJson(payload));
            });
            _serverConnection.OnNotification("initialized", _ => Initialized.TrySetResult());
            _serverConnection.OnRequest("shutdown", (_, _) => Task.FromResult<JsonValueWriter?>(null));
            _serverConnection.OnNotification("exit", _ => { });
            _serverConnection.OnNotification("textDocument/didOpen", p => RecordNotification("textDocument/didOpen", p));
            _serverConnection.OnNotification("textDocument/didChange", p => RecordNotification("textDocument/didChange", p));
            _serverConnection.OnNotification("textDocument/didSave", p => RecordNotification("textDocument/didSave", p));
            _serverConnection.OnNotification("textDocument/didClose", p => RecordNotification("textDocument/didClose", p));
            _serverConnection.OnNotification("workspace/didChangeConfiguration", p => RecordNotification("workspace/didChangeConfiguration", p));
            _serverConnection.OnNotification("workspace/didChangeWatchedFiles", p => RecordNotification("workspace/didChangeWatchedFiles", p));
        }

        public JsonElement InitializeParams { get; private set; }
        public TaskCompletionSource Initialized { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ConcurrentQueue<(string Method, JsonElement Params)> Notifications { get; } = new();
        private readonly ConcurrentDictionary<string, ConcurrentQueue<TaskCompletionSource<JsonElement>>> _notificationWaiters = new(StringComparer.Ordinal);

        public void OnRequest(string method, Func<JsonElement, CancellationToken, Task<JsonValueWriter?>> handler) =>
            _serverConnection.OnRequest(method, (p, ct) => handler(p, ct));

        public void OnRequestJson(string method, Func<JsonElement, string?> handler) =>
            _serverConnection.OnRequest(method, (p, _) =>
            {
                var json = handler(p);
                return Task.FromResult<JsonValueWriter?>(json is null ? null : WriteRawJson(json));
            });

        public void OnRequestError(string method, int code, string message) =>
            _serverConnection.OnRequest(method, (_, _) => throw new JsonRpcException(code, message));

        public async Task StartClientAsync(LanguageClient client, CancellationToken ct = default)
        {
            _serverConnection.Start();
            await client.StartAsync(_clientInput, _clientOutput, ct);
            await Initialized.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
        }

        public Task<JsonElement> SendRequestToClientAsync(string method, string paramsJson, CancellationToken ct = default) =>
            _serverConnection.SendRequest(method, WriteRawJson(paramsJson), ct);

        public void SendNotificationToClient(string method, string paramsJson) =>
            _serverConnection.SendNotification(method, WriteRawJson(paramsJson));

        public Task<JsonElement> WaitForNotificationAsync(string method, TimeSpan? timeout = null)
        {
            var tcs = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
            var queue = _notificationWaiters.GetOrAdd(method, _ => new ConcurrentQueue<TaskCompletionSource<JsonElement>>());
            queue.Enqueue(tcs);
            return tcs.Task.WaitAsync(timeout ?? TimeSpan.FromSeconds(5));
        }

        private void RecordNotification(string method, JsonElement parameters)
        {
            var clone = parameters.Clone();
            Notifications.Enqueue((method, clone));
            if (_notificationWaiters.TryGetValue(method, out var queue) && queue.TryDequeue(out var waiter))
            {
                waiter.TrySetResult(clone);
            }
        }

        public static JsonValueWriter WriteRawJson(string json)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement.Clone();
            return writer => root.WriteTo(writer);
        }

        public async ValueTask DisposeAsync()
        {
            _serverConnection.Dispose();
            await _clientToServer.Writer.CompleteAsync();
            await _clientToServer.Reader.CompleteAsync();
            await _serverToClient.Writer.CompleteAsync();
            await _serverToClient.Reader.CompleteAsync();
            await _clientInput.DisposeAsync();
            await _clientOutput.DisposeAsync();
            await _serverInput.DisposeAsync();
            await _serverOutput.DisposeAsync();
        }
    }

    [Fact]
    public async Task DynamicCapabilityRegistrationAndUnregistration_UpdatesCapabilitiesAndActiveProviders()
    {
        // Roslyn-style server: minimal static capabilities, registers all features dynamically after initialize.
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "roslyn-mock");
        var pullTriggered = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        server.OnRequestJson("textDocument/diagnostic", p =>
        {
            pullTriggered.TrySetResult(p.Clone());
            return """{ "kind": "full", "resultId": "dyn-1", "items": [] }""";
        });
        server.OnRequestJson("textDocument/hover", _ => """{ "contents": { "kind": "markdown", "value": "Dynamic hover" } }""");

        await using var client = new LanguageClient();
        await server.StartClientAsync(client);

        // Verify initialize capabilities declared dynamicRegistration + pull diagnostics support.
        var caps = server.InitializeParams.GetProperty("capabilities");
        Assert.True(caps.GetProperty("textDocument").GetProperty("diagnostic").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("workspace").GetProperty("diagnostics").GetProperty("refreshSupport").GetBoolean());
        Assert.True(caps.GetProperty("workspace").GetProperty("didChangeWatchedFiles").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("workspace").GetProperty("executeCommand").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("codeAction").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("rename").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("completion").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("hover").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("definition").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("references").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("documentSymbol").GetProperty("dynamicRegistration").GetBoolean());
        Assert.True(caps.GetProperty("textDocument").GetProperty("formatting").GetProperty("dynamicRegistration").GetBoolean());

        using var doc = new EditorDocument(new Uri("file:///workspace/Program.cs"), "class Program { }", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        Assert.False(client.SupportsCompletion);
        Assert.False(client.SupportsHover);
        Assert.False(client.SupportsSignatureHelp);
        Assert.False(client.SupportsDefinition);
        Assert.False(client.SupportsReferences);
        Assert.False(client.SupportsDocumentSymbol);
        Assert.False(client.SupportsCodeAction);
        Assert.False(client.SupportsCodeActionResolve);
        Assert.False(client.SupportsRename);
        Assert.False(client.SupportsRenamePrepare);
        Assert.False(client.SupportsFormatting);
        Assert.False(client.SupportsPullDiagnostics);
        Assert.False(client.SupportsDidChangeWatchedFiles);
        Assert.Empty(doc.Services.LanguageFeatures.HoverProvider.Ordered(doc.Model));
        Assert.Empty(doc.Services.LanguageFeatures.CodeActionProvider.Ordered(doc.Model));
        Assert.Empty(doc.Services.LanguageFeatures.RenameProvider.Ordered(doc.Model));

        // Dynamically register full capability set (as Roslyn LanguageServer does after handshake).
        await server.SendRequestToClientAsync("client/registerCapability", """
        {
          "registrations": [
            { "id": "reg-completion", "method": "textDocument/completion", "registerOptions": { "triggerCharacters": ["."], "resolveProvider": true } },
            { "id": "reg-hover", "method": "textDocument/hover" },
            { "id": "reg-sig", "method": "textDocument/signatureHelp", "registerOptions": { "triggerCharacters": ["("] } },
            { "id": "reg-def", "method": "textDocument/definition" },
            { "id": "reg-refs", "method": "textDocument/references" },
            { "id": "reg-sym", "method": "textDocument/documentSymbol" },
            { "id": "reg-ca", "method": "textDocument/codeAction", "registerOptions": { "resolveProvider": true, "codeActionKinds": ["quickfix", "refactor"] } },
            { "id": "reg-rename", "method": "textDocument/rename", "registerOptions": { "prepareProvider": true } },
            { "id": "reg-fmt", "method": "textDocument/formatting" },
            { "id": "reg-diag", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "roslyn", "interFileDependencies": true, "workspaceDiagnostics": true } },
            { "id": "reg-cmd", "method": "workspace/executeCommand", "registerOptions": { "commands": ["roslyn.applyFix"] } },
            { "id": "reg-watch", "method": "workspace/didChangeWatchedFiles" }
          ]
        }
        """);

        Assert.True(client.SupportsCompletion);
        Assert.True(client.SupportsHover);
        Assert.True(client.SupportsSignatureHelp);
        Assert.True(client.SupportsDefinition);
        Assert.True(client.SupportsReferences);
        Assert.True(client.SupportsDocumentSymbol);
        Assert.True(client.SupportsCodeAction);
        Assert.True(client.SupportsCodeActionResolve);
        Assert.True(client.SupportsRename);
        Assert.True(client.SupportsRenamePrepare);
        Assert.True(client.SupportsFormatting);
        Assert.True(client.SupportsPullDiagnostics);
        Assert.True(client.SupportsDidChangeWatchedFiles);

        // Active LspFeatureRegistration was refreshed immediately for the already-open document!
        Assert.NotEmpty(doc.Services.LanguageFeatures.HoverProvider.Ordered(doc.Model));
        Assert.NotEmpty(doc.Services.LanguageFeatures.CodeActionProvider.Ordered(doc.Model));
        Assert.NotEmpty(doc.Services.LanguageFeatures.RenameProvider.Ordered(doc.Model));

        var hover = await doc.RequestHoverAsync(client, 1, 7);
        Assert.NotNull(hover);
        Assert.Equal("Dynamic hover", hover!.Contents[0]);

        // Registering textDocument/diagnostic automatically pulled diagnostics for the already-open document.
        var pullParams = await pullTriggered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("roslyn", pullParams.GetProperty("identifier").GetString());

        // Now unregister rename and codeAction dynamically.
        await server.SendRequestToClientAsync("client/unregisterCapability", """
        {
          "unregisterations": [
            { "id": "reg-rename", "method": "textDocument/rename" },
            { "id": "reg-ca", "method": "textDocument/codeAction" }
          ]
        }
        """);

        Assert.False(client.SupportsRename);
        Assert.False(client.SupportsRenamePrepare);
        Assert.False(client.SupportsCodeAction);
        Assert.False(client.SupportsCodeActionResolve);
        Assert.True(client.SupportsHover); // still registered
        Assert.Empty(doc.Services.LanguageFeatures.RenameProvider.Ordered(doc.Model));
        Assert.Empty(doc.Services.LanguageFeatures.CodeActionProvider.Ordered(doc.Model));
        Assert.NotEmpty(doc.Services.LanguageFeatures.HoverProvider.Ordered(doc.Model));
    }

    [Fact]
    public async Task StaticCapabilities_PreservedWhenDynamicRegistrationRemoved()
    {
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2, "hoverProvider": true }""", "static-lsp");
        await using var client = new LanguageClient();
        await server.StartClientAsync(client);

        Assert.True(client.SupportsHover);
        await server.SendRequestToClientAsync("client/registerCapability", """
        { "registrations": [ { "id": "extra-hover", "method": "textDocument/hover" } ] }
        """);
        await server.SendRequestToClientAsync("client/unregisterCapability", """
        { "unregisterations": [ { "id": "extra-hover", "method": "textDocument/hover" } ] }
        """);

        // Static hover capability remains enabled after dynamic registration is unregistered.
        Assert.True(client.SupportsHover);
    }

    [Fact]
    public async Task PullDiagnostics_SupportsFullUnchangedRefreshDebouncedChangeAndDidSave()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": { "openClose": true, "change": 2, "save": { "includeText": false } },
          "diagnosticProvider": { "identifier": "pull-engine", "interFileDependencies": true, "workspaceDiagnostics": false }
        }
        """, "pull-lsp");

        var pullRequests = new ConcurrentQueue<JsonElement>();
        var pullCount = 0;
        var openDiagApplied = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var clearDiagApplied = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var saveDiagApplied = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var refreshPulled = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);

        server.OnRequestJson("textDocument/diagnostic", p =>
        {
            pullRequests.Enqueue(p.Clone());
            var n = Interlocked.Increment(ref pullCount);
            if (n == 1)
            {
                // Initial didOpen pull -> full report with 1 error + raw data
                return """
                {
                  "kind": "full",
                  "resultId": "res-1",
                  "items": [
                    {
                      "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } },
                      "severity": 1,
                      "code": "E100",
                      "source": "pull-engine",
                      "message": "Undefined identifier",
                      "data": { "fixId": 77 }
                    }
                  ]
                }
                """;
            }
            if (n == 2)
            {
                // Triggered by workspace/diagnostic/refresh -> unchanged with new resultId
                refreshPulled.TrySetResult(p.Clone());
                return """{ "kind": "unchanged", "resultId": "res-2" }""";
            }
            if (n == 3)
            {
                // Explicit RequestDiagnosticsAsync -> unchanged again
                return """{ "kind": "unchanged", "resultId": "res-3" }""";
            }
            if (n == 4)
            {
                // Debounced didChange pull -> full report clearing diagnostics
                return """{ "kind": "full", "resultId": "res-4", "items": [] }""";
            }
            // didSave pull -> full report with warning
            return """
            {
              "kind": "full",
              "resultId": "res-5",
              "items": [
                {
                  "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 5 } },
                  "severity": 2,
                  "source": "pull-engine",
                  "message": "Post-save warning"
                }
              ]
            }
            """;
        });

        await using var client = new LanguageClient(new LanguageClientOptions
        {
            PullDiagnosticsDebounce = TimeSpan.FromMilliseconds(50),
        });
        var eventCount = 0;
        client.DiagnosticsPublished += (_, args) =>
        {
            var idx = Interlocked.Increment(ref eventCount);
            if (idx == 1) openDiagApplied.TrySetResult(args);
            else if (idx == 2) clearDiagApplied.TrySetResult(args);
            else if (idx == 3) saveDiagApplied.TrySetResult(args);
        };

        await server.StartClientAsync(client);
        Assert.True(client.SupportsPullDiagnostics);

        using var doc = new EditorDocument(new Uri("file:///workspace/app.py"), "foo = 1", "python");
        using var binding = doc.AttachLanguageClient(client);

        // 1. didOpen auto-pull -> full diagnostics projected to markers and DiagnosticsPublished
        var firstEvent = await openDiagApplied.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(firstEvent.AppliedToDocument);
        var diag = Assert.Single(firstEvent.Diagnostics);
        Assert.Equal(LanguageClientDiagnosticSeverity.Error, diag.Severity);
        Assert.Equal("Undefined identifier", diag.Message);
        Assert.Equal(1, diag.StartLineNumber);
        Assert.Equal(1, diag.StartColumn);
        Assert.Equal(4, diag.EndColumn);
        Assert.Single(doc.GetDiagnostics());

        // 2. workspace/diagnostic/refresh -> sends previousResultId="res-1", gets unchanged="res-2", keeps markers
        await server.SendRequestToClientAsync("workspace/diagnostic/refresh", "null");
        var refreshParams = await refreshPulled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("pull-engine", refreshParams.GetProperty("identifier").GetString());
        Assert.Equal("res-1", refreshParams.GetProperty("previousResultId").GetString());

        // Wait until the client has processed the unchanged response and updated LastDiagnosticResultId to "res-2".
        var lspDoc = client.FindDocument(doc.Resource.AbsoluteUri);
        Assert.NotNull(lspDoc);
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (lspDoc!.LastDiagnosticResultId != "res-2" && DateTime.UtcNow < deadline)
        {
            await Task.Delay(5);
        }
        Assert.Equal("res-2", lspDoc.LastDiagnosticResultId);

        // Pulled diagnostics keep raw JSON (including `data`) for code actions!
        var rawDiags = lspDoc.GetDiagnosticsIn(new EditorRange(1, 1, 1, 4));
        var rawDiag = Assert.Single(rawDiags);
        Assert.Equal(77, rawDiag.GetProperty("data").GetProperty("fixId").GetInt32());

        // 3. Explicit RequestDiagnosticsAsync -> sends previousResultId="res-2", gets unchanged="res-3", returns preserved diagnostic
        var explicitResult = await doc.RequestDiagnosticsAsync(client);
        var preserved = Assert.Single(explicitResult);
        Assert.Equal("Undefined identifier", preserved.Message);
        Assert.Single(doc.GetDiagnostics());

        // 4. Rapid consecutive edits -> debounced so only the latest version pulls and clears markers
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 4, "bar")]));
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 4, "baz")]));

        var clearedEvent = await clearDiagApplied.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(clearedEvent.AppliedToDocument);
        Assert.Empty(clearedEvent.Diagnostics);
        Assert.Empty(doc.GetDiagnostics());

        // 5. didSave -> immediate pull diagnostics
        binding.NotifyDidSave();
        var savedEvent = await saveDiagApplied.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var warn = Assert.Single(savedEvent.Diagnostics);
        Assert.Equal(LanguageClientDiagnosticSeverity.Warning, warn.Severity);
        Assert.Equal("Post-save warning", warn.Message);
        Assert.Single(doc.GetDiagnostics());

        // Verify previousResultId chain across all 5 requests.
        var allRequests = pullRequests.ToArray();
        Assert.Equal(5, allRequests.Length);
        Assert.False(allRequests[0].TryGetProperty("previousResultId", out _));
        Assert.Equal("res-1", allRequests[1].GetProperty("previousResultId").GetString());
        Assert.Equal("res-2", allRequests[2].GetProperty("previousResultId").GetString());
        Assert.Equal("res-3", allRequests[3].GetProperty("previousResultId").GetString());
        Assert.Equal("res-4", allRequests[4].GetProperty("previousResultId").GetString());
    }

    [Fact]
    public async Task CodeActions_Resolve_And_ExecuteServerCommand_CrossFileAndUnlistedCommands()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "codeActionProvider": { "resolveProvider": true, "codeActionKinds": ["quickfix", "refactor"] },
          "executeCommandProvider": { "commands": ["listed.cmd"] }
        }
        """, "ts-mock");

        JsonElement capturedCodeActionParams = default;
        JsonElement capturedResolveParams = default;
        var executedCommands = new ConcurrentQueue<JsonElement>();

        server.OnRequestJson("textDocument/codeAction", p =>
        {
            capturedCodeActionParams = p.Clone();
            return """
            [
              {
                "title": "Import helper across files",
                "kind": "quickfix",
                "isPreferred": true,
                "data": { "fixId": "import-helper" }
              },
              {
                "title": "Apply TypeScript refactoring",
                "kind": "refactor.extract",
                "command": {
                  "title": "Apply Refactoring",
                  "command": "_typescript.applyRefactoring",
                  "arguments": ["extract_function", 42]
                }
              },
              {
                "title": "Unavailable fix",
                "kind": "quickfix",
                "disabled": { "reason": "Not applicable here" }
              }
            ]
            """;
        });

        server.OnRequestJson("codeAction/resolve", p =>
        {
            capturedResolveParams = p.Clone();
            return """
            {
              "title": "Import helper across files",
              "kind": "quickfix",
              "isPreferred": true,
              "edit": {
                "documentChanges": [
                  {
                    "textDocument": { "uri": "file:///workspace/a.ts", "version": 1 },
                    "edits": [
                      { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 0 } }, "newText": "import { helper } from './b';\n" }
                    ]
                  },
                  {
                    "textDocument": { "uri": "file:///workspace/b.ts", "version": null },
                    "edits": [
                      { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 0 } }, "newText": "export " }
                    ]
                  }
                ]
              }
            }
            """;
        });

        server.OnRequest("workspace/executeCommand", (p, _) =>
        {
            executedCommands.Enqueue(p.Clone());
            if (p.GetProperty("command").GetString() == "fail.cmd")
            {
                throw new JsonRpcException(JsonRpcErrorCodes.RequestFailed, "Server rejected command");
            }
            return Task.FromResult<JsonValueWriter?>(null);
        });

        var loggedErrors = new ConcurrentQueue<string>();
        await using var client = new LanguageClient();
        client.LogMessage += (_, e) =>
        {
            if (e.Type == LanguageClientMessageType.Error) loggedErrors.Enqueue(e.Message);
        };

        var diagPublished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.DiagnosticsPublished += (_, _) => diagPublished.TrySetResult();

        await server.StartClientAsync(client);
        using var doc = new EditorDocument(new Uri("file:///workspace/a.ts"), "helper();", "typescript");
        using var binding = doc.AttachLanguageClient(client);

        // Publish a diagnostic with raw `data` so RequestCodeActionsAsync forwards it in context.diagnostics.
        server.SendNotificationToClient("textDocument/publishDiagnostics", """
        {
          "uri": "file:///workspace/a.ts",
          "version": 1,
          "diagnostics": [
            {
              "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 6 } },
              "severity": 1,
              "code": 2304,
              "source": "ts",
              "message": "Cannot find name 'helper'.",
              "data": { "tsCode": 2304 }
            }
          ]
        }
        """);
        await diagPublished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var actions = await doc.RequestCodeActionsAsync(client, 1, 1, 1, 7, onlyKind: "quickfix", triggerKind: 1);
        Assert.Equal(3, actions.Count);

        // Verify diagnostic raw payload was forwarded into CodeActionParams.context.diagnostics!
        var ctx = capturedCodeActionParams.GetProperty("context");
        var ctxDiags = ctx.GetProperty("diagnostics");
        Assert.Equal(1, ctxDiags.GetArrayLength());
        Assert.Equal(2304, ctxDiags[0].GetProperty("data").GetProperty("tsCode").GetInt32());
        Assert.Equal("quickfix", ctx.GetProperty("only")[0].GetString());
        Assert.Equal(1, ctx.GetProperty("triggerKind").GetInt32());

        // Lazy action needs resolve
        var lazy = actions[0];
        Assert.True(lazy.NeedsResolve);
        Assert.NotNull(lazy.ResolveToken);
        Assert.True(lazy.IsPreferred);
        Assert.Null(lazy.Edit);

        // Resolve it -> receives cross-file edit
        var resolved = await client.ResolveCodeActionAsync(lazy);
        Assert.NotNull(resolved);
        Assert.False(resolved!.NeedsResolve);
        Assert.Null(resolved.ResolveToken);
        Assert.Equal("import-helper", capturedResolveParams.GetProperty("data").GetProperty("fixId").GetString());
        Assert.NotNull(resolved.Edit);
        Assert.Equal(2, resolved.Edit!.DocumentEdits.Count);
        Assert.Equal(new Uri("file:///workspace/a.ts"), resolved.Edit.DocumentEdits[0].DocumentUri);
        Assert.Equal(1, resolved.Edit.DocumentEdits[0].Version);
        Assert.Equal(new Uri("file:///workspace/b.ts"), resolved.Edit.DocumentEdits[1].DocumentUri);
        Assert.Null(resolved.Edit.DocumentEdits[1].Version);

        // Command-only action (unlisted command ID) executes cleanly via ExecuteServerCommandAsync
        var cmdAction = actions[1];
        Assert.False(cmdAction.NeedsResolve);
        Assert.NotNull(cmdAction.Command);
        Assert.Equal("_typescript.applyRefactoring", cmdAction.Command!.Id);
        Assert.True(await client.ExecuteServerCommandAsync(cmdAction.Command));
        Assert.True(executedCommands.TryDequeue(out var execPayload));
        Assert.Equal("_typescript.applyRefactoring", execPayload.GetProperty("command").GetString());
        Assert.Equal("extract_function", execPayload.GetProperty("arguments")[0].GetString());
        Assert.Equal(42, execPayload.GetProperty("arguments")[1].GetInt32());

        // Disabled action carries DisabledReason
        Assert.Equal("Not applicable here", actions[2].DisabledReason);

        // Internal ExecuteCommandAsync keeps existing whitelist behavior for unlisted commands.
        Assert.False(await client.ExecuteCommandAsync(new LanguageCommand("_typescript.applyRefactoring", "Apply")));
        Assert.True(await client.ExecuteCommandAsync(new LanguageCommand("listed.cmd", "Listed")));

        // ExecuteServerCommandAsync returns false and logs error when server returns JsonRpcException.
        Assert.False(await client.ExecuteServerCommandAsync(new LanguageClientCommand("fail.cmd", "Fail")));
        Assert.Contains(loggedErrors, msg => msg.Contains("fail.cmd", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Rename_PrepareRename_CrossFileEdits_ResourceOps_Rejection_And_FallbackWithoutPrepare()
    {
        // Case A: Server with prepareRename + full rename supporting documentChanges, changes, and rejection.
        await using (var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "renameProvider": { "prepareProvider": true }
        }
        """, "rename-lsp"))
        {
            var prepareStep = 0;
            server.OnRequest("textDocument/prepareRename", (_, _) =>
            {
                var step = Interlocked.Increment(ref prepareStep);
                return step switch
                {
                    1 => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 11 } },
                          "placeholder": "oldName"
                        }
                        """)),
                    2 => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "defaultBehavior": true }""")),
                    _ => throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Cannot rename keyword"),
                };
            });

            var renameStep = 0;
            server.OnRequest("textDocument/rename", (_, _) =>
            {
                var step = Interlocked.Increment(ref renameStep);
                return step switch
                {
                    // 1. Cross-file documentChanges + resource operations (create/rename/delete)
                    1 => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "documentChanges": [
                            {
                              "textDocument": { "uri": "file:///workspace/a.cs", "version": 1 },
                              "edits": [
                                { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 11 } }, "newText": "newName" }
                              ]
                            },
                            {
                              "textDocument": { "uri": "file:///workspace/b.cs", "version": null },
                              "edits": [
                                { "range": { "start": { "line": 2, "character": 0 }, "end": { "line": 2, "character": 7 } }, "newText": "newName" }
                              ]
                            },
                            { "kind": "create", "uri": "file:///workspace/new.cs" },
                            { "kind": "rename", "oldUri": "file:///workspace/old.cs", "newUri": "file:///workspace/renamed.cs" },
                            { "kind": "delete", "uri": "file:///workspace/obsolete.cs" }
                          ]
                        }
                        """)),
                    // 2. Cross-file changes map
                    2 => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "changes": {
                            "file:///workspace/a.cs": [
                              { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 11 } }, "newText": "altName" }
                            ],
                            "file:///workspace/c.cs": [
                              { "range": { "start": { "line": 1, "character": 2 }, "end": { "line": 1, "character": 9 } }, "newText": "altName" }
                            ]
                          }
                        }
                        """)),
                    // 3. Server rejection
                    _ => throw new JsonRpcException(JsonRpcErrorCodes.InvalidParams, "Identifier 'int' is a reserved keyword"),
                };
            });

            await using var client = new LanguageClient();
            await server.StartClientAsync(client);
            using var doc = new EditorDocument(new Uri("file:///workspace/a.cs"), "var oldName = 1;", "csharp");
            using var binding = doc.AttachLanguageClient(client);

            var prep1 = await doc.RequestPrepareRenameAsync(client, 1, 6);
            Assert.NotNull(prep1);
            Assert.True(prep1!.CanRename);
            Assert.Equal("oldName", prep1.Placeholder);
            Assert.Equal(5, prep1.StartColumn);
            Assert.Equal(12, prep1.EndColumn);

            var prep2 = await doc.RequestPrepareRenameAsync(client, 1, 6);
            Assert.NotNull(prep2);
            Assert.True(prep2!.CanRename);
            Assert.Equal("oldName", prep2.Placeholder);

            var prepRejected = await doc.RequestPrepareRenameAsync(client, 1, 2);
            Assert.NotNull(prepRejected);
            Assert.False(prepRejected!.CanRename);
            Assert.Equal("Cannot rename keyword", prepRejected.RejectReason);

            // Rename 1: documentChanges + resource operations
            var ren1 = await doc.RequestRenameAsync(client, 1, 6, "newName");
            Assert.NotNull(ren1);
            Assert.Null(ren1!.RejectReason);
            Assert.NotNull(ren1.Edit);
            Assert.Equal(2, ren1.Edit!.DocumentEdits.Count);
            Assert.Equal(1, ren1.Edit.DocumentEdits[0].Version);
            Assert.Null(ren1.Edit.DocumentEdits[1].Version);
            Assert.True(ren1.Edit.HasResourceOperations);
            Assert.Equal(3, ren1.Edit.ResourceOperations.Count);
            Assert.Equal(LanguageClientResourceOperationKind.Create, ren1.Edit.ResourceOperations[0].Kind);
            Assert.Equal(new Uri("file:///workspace/new.cs"), ren1.Edit.ResourceOperations[0].Uri);
            Assert.Equal(LanguageClientResourceOperationKind.Rename, ren1.Edit.ResourceOperations[1].Kind);
            Assert.Equal(new Uri("file:///workspace/old.cs"), ren1.Edit.ResourceOperations[1].OldUri);
            Assert.Equal(new Uri("file:///workspace/renamed.cs"), ren1.Edit.ResourceOperations[1].NewUri);
            Assert.Equal(LanguageClientResourceOperationKind.Delete, ren1.Edit.ResourceOperations[2].Kind);
            Assert.Equal(new Uri("file:///workspace/obsolete.cs"), ren1.Edit.ResourceOperations[2].Uri);

            // Rename 2: changes map
            var ren2 = await doc.RequestRenameAsync(client, 1, 6, "altName");
            Assert.NotNull(ren2?.Edit);
            Assert.False(ren2!.Edit!.HasResourceOperations);
            Assert.Equal(2, ren2.Edit.DocumentEdits.Count);

            // Rename 3: server rejection preserves exact reason
            var renRejected = await doc.RequestRenameAsync(client, 1, 6, "int");
            Assert.NotNull(renRejected);
            Assert.Null(renRejected!.Edit);
            Assert.Equal("Identifier 'int' is a reserved keyword", renRejected.RejectReason);
        }

        // Case B: Server supports rename WITHOUT prepareRename (SupportsRename=true, SupportsRenamePrepare=false).
        await using (var serverNoPrepare = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "renameProvider": true
        }
        """, "rename-no-prepare"))
        {
            var prepareCalled = false;
            serverNoPrepare.OnRequestJson("textDocument/prepareRename", _ =>
            {
                prepareCalled = true;
                return "null";
            });

            await using var client = new LanguageClient();
            await serverNoPrepare.StartClientAsync(client);
            Assert.True(client.SupportsRename);
            Assert.False(client.SupportsRenamePrepare);

            using var doc = new EditorDocument(new Uri("file:///workspace/no_prepare.py"), "def greet(): pass", "python");
            using var binding = doc.AttachLanguageClient(client);

            var prep = await doc.RequestPrepareRenameAsync(client, 1, 6);
            Assert.False(prepareCalled);
            Assert.NotNull(prep);
            Assert.True(prep!.CanRename);
            Assert.Equal("greet", prep.Placeholder);
            Assert.Equal(5, prep.StartColumn);
            Assert.Equal(10, prep.EndColumn);
        }
    }

    [Fact]
    public async Task References_DocumentSymbols_Formatting_And_WorkspaceNotifications()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "referencesProvider": true,
          "documentSymbolProvider": true,
          "documentFormattingProvider": true
        }
        """, "nav-fmt-lsp");

        server.OnRequestJson("textDocument/references", _ => """
        [
          { "uri": "file:///workspace/a.ts", "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 7 } } },
          { "uri": "file:///workspace/b.ts", "range": { "start": { "line": 3, "character": 2 }, "end": { "line": 3, "character": 5 } } }
        ]
        """);

        var symStep = 0;
        server.OnRequestJson("textDocument/documentSymbol", _ => Interlocked.Increment(ref symStep) == 1
            ? """
            [
              {
                "name": "Greeter",
                "detail": "class",
                "kind": 5,
                "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 4, "character": 1 } },
                "selectionRange": { "start": { "line": 0, "character": 6 }, "end": { "line": 0, "character": 13 } },
                "children": [
                  {
                    "name": "hello",
                    "detail": "() => void",
                    "kind": 6,
                    "range": { "start": { "line": 1, "character": 2 }, "end": { "line": 3, "character": 3 } },
                    "selectionRange": { "start": { "line": 1, "character": 2 }, "end": { "line": 1, "character": 7 } }
                  }
                ]
              }
            ]
            """
            : """
            [
              {
                "name": "FlatFn",
                "kind": 12,
                "containerName": "ModuleA",
                "location": {
                  "uri": "file:///workspace/a.ts",
                  "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 10 } }
                }
              }
            ]
            """);

        server.OnRequestJson("textDocument/formatting", p =>
        {
            Assert.Equal(2, p.GetProperty("options").GetProperty("tabSize").GetInt32());
            Assert.True(p.GetProperty("options").GetProperty("insertSpaces").GetBoolean());
            return """
            [
              { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 5 } }, "newText": "const" }
            ]
            """;
        });

        await using var client = new LanguageClient();
        await server.StartClientAsync(client);
        using var doc = new EditorDocument(new Uri("file:///workspace/a.ts"), "let  x = 1;", "typescript");
        using var binding = doc.AttachLanguageClient(client);

        var refs = await doc.RequestReferencesAsync(client, 1, 6, includeDeclaration: true);
        Assert.Equal(2, refs.Count);
        Assert.Equal(new Uri("file:///workspace/b.ts"), refs[1].TargetUri);
        Assert.Equal(4, refs[1].StartLineNumber);
        Assert.Equal(3, refs[1].StartColumn);

        var treeSymbols = await doc.RequestDocumentSymbolsAsync(client);
        var cls = Assert.Single(treeSymbols);
        Assert.Equal("Greeter", cls.Name);
        Assert.Equal(5, cls.Kind);
        Assert.Equal(7, cls.SelectionStartColumn);
        var method = Assert.Single(cls.Children);
        Assert.Equal("hello", method.Name);

        var flatSymbols = await doc.RequestDocumentSymbolsAsync(client);
        var flat = Assert.Single(flatSymbols);
        Assert.Equal("FlatFn", flat.Name);
        Assert.Equal("ModuleA", flat.Detail);
        Assert.Empty(flat.Children);

        var fmt = await doc.RequestFormattingAsync(client, tabSize: 2, insertSpaces: true);
        var edit = Assert.Single(fmt);
        Assert.Equal("const", edit.NewText);
        Assert.Equal(1, edit.StartLineNumber);
        Assert.Equal(6, edit.EndColumn);

        // Workspace notifications
        var cfgWaiter = server.WaitForNotificationAsync("workspace/didChangeConfiguration");
        using var settingsDoc = JsonDocument.Parse("""{ "python": { "analysis": { "typeCheckingMode": "basic" } } }""");
        client.NotifyDidChangeConfiguration(settingsDoc.RootElement.Clone());
        var cfgReceived = await cfgWaiter;
        Assert.Equal("basic", cfgReceived.GetProperty("settings").GetProperty("python").GetProperty("analysis").GetProperty("typeCheckingMode").GetString());

        var watchWaiter = server.WaitForNotificationAsync("workspace/didChangeWatchedFiles");
        client.NotifyDidChangeWatchedFiles(
        [
            new LanguageClientFileEvent(new Uri("file:///workspace/new.ts"), LanguageClientFileChangeType.Created),
            new LanguageClientFileEvent(new Uri("file:///workspace/a.ts"), LanguageClientFileChangeType.Changed),
            new LanguageClientFileEvent(new Uri("file:///workspace/old.ts"), LanguageClientFileChangeType.Deleted),
        ]);
        var watchReceived = await watchWaiter;
        var changes = watchReceived.GetProperty("changes");
        Assert.Equal(3, changes.GetArrayLength());
        Assert.Equal(1, changes[0].GetProperty("type").GetInt32());
        Assert.Equal(2, changes[1].GetProperty("type").GetInt32());
        Assert.Equal(3, changes[2].GetProperty("type").GetInt32());
    }

    [Fact]
    public async Task ApplyWorkspaceEditAsync_DelegatesExclusivelyToHostWithoutDoubleApply()
    {
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "edit-lsp");

        var hostCalls = 0;
        LanguageClientWorkspaceEdit? receivedEdit = null;
        var nextHostResult = new LanguageClientApplyEditResult(true);

        await using var client = new LanguageClient(new LanguageClientOptions
        {
            ApplyWorkspaceEditAsync = (edit, _) =>
            {
                Interlocked.Increment(ref hostCalls);
                receivedEdit = edit;
                return Task.FromResult(nextHostResult);
            },
        });
        await server.StartClientAsync(client);

        using var doc = new EditorDocument(new Uri("file:///workspace/doc.cs"), "hello world", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        var response = await server.SendRequestToClientAsync("workspace/applyEdit", """
        {
          "label": "Multi-file edit",
          "edit": {
            "documentChanges": [
              {
                "textDocument": { "uri": "file:///workspace/doc.cs", "version": 1 },
                "edits": [
                  { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 5 } }, "newText": "HELLO" }
                ]
              },
              {
                "textDocument": { "uri": "file:///workspace/unopened.cs", "version": null },
                "edits": [
                  { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 1 } }, "newText": "X" }
                ]
              },
              { "kind": "rename", "oldUri": "file:///workspace/a.cs", "newUri": "file:///workspace/b.cs" }
            ]
          }
        }
        """);

        Assert.True(response.GetProperty("applied").GetBoolean());
        Assert.Equal(1, hostCalls);
        Assert.NotNull(receivedEdit);
        Assert.Equal(2, receivedEdit!.DocumentEdits.Count);
        Assert.True(receivedEdit.HasResourceOperations);
        // Critical: Arc must NOT locally mutate doc when ApplyWorkspaceEditAsync is configured!
        Assert.Equal("hello world", doc.GetText());

        // Also verify host rejection details propagate back to server accurately.
        nextHostResult = new LanguageClientApplyEditResult(false, FailureReason: "Version conflict", FailedChange: 1);
        var rejected = await server.SendRequestToClientAsync("workspace/applyEdit", """
        {
          "edit": { "changes": { "file:///workspace/doc.cs": [] } }
        }
        """);
        Assert.False(rejected.GetProperty("applied").GetBoolean());
        Assert.Equal("Version conflict", rejected.GetProperty("failureReason").GetString());
        Assert.Equal(1, rejected.GetProperty("failedChange").GetInt32());
    }

    [Fact]
    public async Task MacOsSymlinkUriNormalization_MatchesVarAndPrivateVar_ForDiagnosticsAndApplyEdit()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        // 1. Nonexistent path alias matching (/var <-> /private/var and /tmp <-> /private/tmp) never throws.
        Assert.Equal(
            LspConvert.UriKey("file:///var/folders/fake_missing_dir/app.ts"),
            LspConvert.UriKey("file:///private/var/folders/fake_missing_dir/app.ts"));
        Assert.Equal(
            LspConvert.UriKey("file:///tmp/fake_missing_dir/app.py"),
            LspConvert.UriKey("file:///private/tmp/fake_missing_dir/app.py"));

        // 2. End-to-end: document attached via /var/..., server sends /private/var/... for publishDiagnostics & workspace/applyEdit.
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "symlink-lsp");
        var diagPublished = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var client = new LanguageClient();
        client.DiagnosticsPublished += (_, e) => diagPublished.TrySetResult(e);
        await server.StartClientAsync(client);

        var varUri = new Uri("file:///var/folders/nonexistent_arc_test/demo.ts");
        var privateVarUri = "file:///private/var/folders/nonexistent_arc_test/demo.ts";

        using var doc = new EditorDocument(varUri, "const x = 1;", "typescript");
        using var binding = doc.AttachLanguageClient(client);

        server.SendNotificationToClient("textDocument/publishDiagnostics", $$"""
        {
          "uri": "{{privateVarUri}}",
          "version": 1,
          "diagnostics": [
            {
              "range": { "start": { "line": 0, "character": 6 }, "end": { "line": 0, "character": 7 } },
              "severity": 2,
              "message": "Unused variable x"
            }
          ]
        }
        """);

        var args = await diagPublished.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(args.AppliedToDocument);
        Assert.Single(doc.GetDiagnostics());

        // Local workspace/applyEdit (no host override) finds open doc across /var <-> /private/var alias!
        var applyRes = await server.SendRequestToClientAsync("workspace/applyEdit", $$"""
        {
          "edit": {
            "changes": {
              "{{privateVarUri}}": [
                { "range": { "start": { "line": 0, "character": 6 }, "end": { "line": 0, "character": 7 } }, "newText": "y" }
              ]
            }
          }
        }
        """);
        Assert.True(applyRes.GetProperty("applied").GetBoolean());
        Assert.Equal("const y = 1;", doc.GetText());

        // 3. Real symlink directory on disk also resolves to same UriKey.
        var tempRoot = Path.Combine(Path.GetTempPath(), "arc-uri-symlink-" + Guid.NewGuid().ToString("N"));
        var realDir = Path.Combine(tempRoot, "real");
        var linkDir = Path.Combine(tempRoot, "link");
        try
        {
            Directory.CreateDirectory(realDir);
            Directory.CreateSymbolicLink(linkDir, realDir);
            var realFileUri = new Uri(Path.Combine(realDir, "main.cs"));
            var linkFileUri = new Uri(Path.Combine(linkDir, "main.cs"));
            Assert.Equal(LspConvert.UriKey(realFileUri), LspConvert.UriKey(linkFileUri));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task CodeEditor_ExternalWorkspaceEditAndCommandHandlers_TakeOverMultiFileCodeActionAndRename()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "codeActionProvider": { "resolveProvider": true },
          "renameProvider": { "prepareProvider": true }
        }
        """, "editor-bridge-lsp");

        server.OnRequestJson("textDocument/codeAction", _ => """
        [
          {
            "title": "Refactor across two files",
            "kind": "refactor",
            "edit": {
              "documentChanges": [
                {
                  "textDocument": { "uri": "file:///workspace/a.ts", "version": 1 },
                  "edits": [
                    { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 7 } }, "newText": "bar" }
                  ]
                },
                {
                  "textDocument": { "uri": "file:///workspace/b.ts", "version": null },
                  "edits": [
                    { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "newText": "bar" }
                  ]
                }
              ]
            },
            "command": {
              "title": "Post Refactor",
              "command": "_typescript.postRefactor",
              "arguments": ["done"]
            }
          }
        ]
        """);

        server.OnRequestJson("textDocument/prepareRename", _ => """
        {
          "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 7 } },
          "placeholder": "foo"
        }
        """);

        server.OnRequestJson("textDocument/rename", _ => """
        {
          "documentChanges": [
            {
              "textDocument": { "uri": "file:///workspace/a.ts", "version": 1 },
              "edits": [
                { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 7 } }, "newText": "baz" }
              ]
            },
            {
              "textDocument": { "uri": "file:///workspace/b.ts", "version": null },
              "edits": [
                { "range": { "start": { "line": 1, "character": 0 }, "end": { "line": 1, "character": 3 } }, "newText": "baz" }
              ]
            }
          ]
        }
        """);

        await using var client = new LanguageClient();
        await server.StartClientAsync(client);

        using var doc = new EditorDocument(new Uri("file:///workspace/a.ts"), "let foo = 1;", "typescript");
        using var binding = doc.AttachLanguageClient(client);

        var receivedEdits = new List<(CodeEditorWorkspaceEdit Edit, string Source)>();
        var receivedCommands = new List<CodeEditorCommand>();

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new CodeEditor(doc)
        {
            ExternalWorkspaceEditHandler = async (edit, source, _) =>
            {
                await Task.Yield();
                receivedEdits.Add((edit, source));
                return true;
            },
            ExternalCommandHandler = async (cmd, _) =>
            {
                await Task.Yield();
                receivedCommands.Add(cmd);
                return true;
            },
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        // 1. CodeAction triggers host edit handler + host command handler without local double-apply.
        editor!.SetSelection(new EditorSelection(1, 5, 1, 8));
        await editor.TriggerCodeActionAsync();
        Assert.True(editor.IsCodeActionOpen);
        Assert.True(await editor.ApplyCodeActionAsync(0));
        Assert.False(editor.IsCodeActionOpen);

        Assert.Single(receivedEdits);
        Assert.Equal("codeAction", receivedEdits[0].Source);
        var convertedCaEdit = receivedEdits[0].Edit.ToLanguageClientWorkspaceEdit();
        Assert.Equal(2, convertedCaEdit.DocumentEdits.Count);
        Assert.Equal(new Uri("file:///workspace/a.ts"), convertedCaEdit.DocumentEdits[0].DocumentUri);
        Assert.Equal(new Uri("file:///workspace/b.ts"), convertedCaEdit.DocumentEdits[1].DocumentUri);

        Assert.Single(receivedCommands);
        var convertedCmd = receivedCommands[0].ToLanguageClientCommand();
        Assert.Equal("_typescript.postRefactor", convertedCmd.Id);
        Assert.Equal("done", convertedCmd.Arguments![0].GetString());

        // Document text was NOT locally mutated by CodeEditor fallback!
        Assert.Equal("let foo = 1;", doc.GetText());

        // 2. Rename triggers host edit handler with multi-file edit without local double-apply.
        editor.SetPosition(new EditorPosition(1, 6));
        await editor.TriggerRenameAsync();
        Assert.True(editor.IsRenameOpen);
        Assert.True(await editor.CommitRenameAsync("baz"));
        Assert.False(editor.IsRenameOpen);

        Assert.Equal(2, receivedEdits.Count);
        Assert.Equal("rename", receivedEdits[1].Source);
        var convertedRenameEdit = receivedEdits[1].Edit.ToLanguageClientWorkspaceEdit();
        Assert.Equal(2, convertedRenameEdit.DocumentEdits.Count);
        Assert.Equal("baz", convertedRenameEdit.DocumentEdits[1].Edits[0].NewText);
        Assert.Equal("let foo = 1;", doc.GetText());
    }

    [Fact]
    public async Task CodeEditor_LazyResolveAndHostRejection_DoesNotFallbackOrRunFollowUpCommand()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "codeActionProvider": { "resolveProvider": true }
        }
        """, "lazy-ca-lsp");

        server.OnRequestJson("textDocument/codeAction", _ => """
        [
          {
            "title": "Lazy cross-file fix",
            "kind": "quickfix",
            "data": { "id": "fix-42" }
          }
        ]
        """);

        server.OnRequestJson("codeAction/resolve", _ => """
        {
          "title": "Lazy cross-file fix",
          "kind": "quickfix",
          "edit": {
            "documentChanges": [
              {
                "textDocument": { "uri": "file:///workspace/lazy.cs", "version": 1 },
                "edits": [
                  { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "newText": "int" }
                ]
              },
              {
                "textDocument": { "uri": "file:///workspace/other.cs", "version": null },
                "edits": [
                  { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 0 } }, "newText": "// ok\n" }
                ]
              }
            ]
          },
          "command": {
            "title": "Should Not Run When Edit Rejected",
            "command": "post.edit"
          }
        }
        """);

        await using var client = new LanguageClient();
        await server.StartClientAsync(client);

        using var doc = new EditorDocument(new Uri("file:///workspace/lazy.cs"), "var x = 1;", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        var editCalls = 0;
        var commandCalls = 0;
        CodeEditorWorkspaceEdit? capturedEdit = null;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new CodeEditor(doc)
        {
            ExternalWorkspaceEditHandler = (edit, _, _) =>
            {
                editCalls++;
                capturedEdit = edit;
                return Task.FromResult(false); // simulate user cancelled / version mismatch
            },
            ExternalCommandHandler = (_, _) =>
            {
                commandCalls++;
                return Task.FromResult(true);
            },
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        editor!.SetSelection(new EditorSelection(1, 1, 1, 4));
        await editor.TriggerCodeActionAsync();
        Assert.True(editor.IsCodeActionOpen);
        Assert.False(await editor.ApplyCodeActionAsync(0));
        Assert.Equal(1, editCalls);
        Assert.NotNull(capturedEdit);
        Assert.Equal(2, capturedEdit!.DocumentEdits.Count);
        Assert.Equal(0, commandCalls);
        Assert.Equal("var x = 1;", doc.GetText());
    }

    [Fact]
    public async Task LanguageClient_UriOverloadsAndPullDiagnosticsCancellation_BehaveDeterministically()
    {
        await using var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "diagnosticProvider": { "identifier": "slow-pull", "interFileDependencies": false, "workspaceDiagnostics": false },
          "referencesProvider": true,
          "documentSymbolProvider": true,
          "documentFormattingProvider": true,
          "codeActionProvider": true,
          "renameProvider": true
        }
        """, "uri-overload-lsp");

        var firstPullStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstPullCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondPullDone = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pullIndex = 0;

        server.OnRequest("textDocument/diagnostic", async (_, ct) =>
        {
            var idx = Interlocked.Increment(ref pullIndex);
            if (idx == 1)
            {
                firstPullStarted.TrySetResult();
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                }
                catch (OperationCanceledException)
                {
                    firstPullCancelled.TrySetResult();
                    throw;
                }
            }
            return InMemoryLspServer.WriteRawJson("""
            {
              "kind": "full",
              "resultId": "v2",
              "items": [
                {
                  "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } },
                  "severity": 3,
                  "message": "Info on v2"
                }
              ]
            }
            """);
        });
        server.OnRequestJson("textDocument/references", _ => """[{ "uri": "file:///workspace/u.cs", "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } } }]""");
        server.OnRequestJson("textDocument/documentSymbol", _ => """[{ "name": "Foo", "kind": 5, "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "selectionRange": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } } }]""");
        server.OnRequestJson("textDocument/formatting", _ => """[{ "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "newText": "bar" }]""");
        server.OnRequestJson("textDocument/codeAction", _ => """[{ "title": "Fix", "kind": "quickfix" }]""");
        server.OnRequestJson("textDocument/rename", _ => """{ "changes": { "file:///workspace/u.cs": [{ "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "newText": "baz" }] } }""");

        await using var client = new LanguageClient(new LanguageClientOptions
        {
            PullDiagnosticsDebounce = TimeSpan.FromMilliseconds(30),
        });
        client.DiagnosticsPublished += (_, e) => secondPullDone.TrySetResult(e);
        await server.StartClientAsync(client);

        var uri = new Uri("file:///workspace/u.cs");
        using var doc = new EditorDocument(uri, "foo", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        // Initial didOpen pull starts and blocks; editing cancels the stale v1 pull and triggers v2 pull.
        await firstPullStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 4, "bar")]));

        await firstPullCancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var published = await secondPullDone.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("Info on v2", Assert.Single(published.Diagnostics).Message);

        // Exercise all public Uri-based overloads directly on LanguageClient.
        Assert.Single(await client.RequestReferencesAsync(uri, 1, 1));
        Assert.Single(await client.RequestDocumentSymbolsAsync(uri));
        Assert.Single(await client.RequestFormattingAsync(uri));
        Assert.Single(await client.RequestCodeActionsAsync(uri, 1, 1, 1, 4));
        var prep = await client.RequestPrepareRenameAsync(uri, 1, 1);
        Assert.NotNull(prep);
        Assert.True(prep!.CanRename);
        Assert.Equal("bar", prep.Placeholder);
        var ren = await client.RequestRenameAsync(uri, 1, 1, "baz");
        Assert.NotNull(ren?.Edit);
        Assert.Single(await client.RequestDiagnosticsAsync(uri));
    }

    [Fact]
    public async Task MultiIdentifierPullDiagnostics_MergesDeduplicatesPreservesUnchangedAndFiltersSelector()
    {
        // Roslyn-style server registering multiple textDocument/diagnostic identifiers plus a razor-only registration.
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "roslyn-multi-diag");

        var requestsById = new ConcurrentDictionary<string, ConcurrentQueue<JsonElement>>(StringComparer.Ordinal);
        var pullRound = 0;

        server.OnRequest("textDocument/diagnostic", (p, _) =>
        {
            var id = p.TryGetProperty("identifier", out var idEl) && idEl.ValueKind == JsonValueKind.String
                ? idEl.GetString()!
                : "<null>";
            requestsById.GetOrAdd(id, _ => new ConcurrentQueue<JsonElement>()).Enqueue(p.Clone());

            var round = Volatile.Read(ref pullRound);
            if (round == 0)
            {
                return id switch
                {
                    "syntax" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "kind": "full",
                          "resultId": "syn-1",
                          "items": [
                            { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "severity": 1, "code": "CS1002", "message": "; expected" }
                          ]
                        }
                        """)),
                    "semantic" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "kind": "full",
                          "resultId": "sem-1",
                          "items": [
                            { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 9 } }, "severity": 1, "code": "CS0246", "message": "Missing type" }
                          ]
                        }
                        """)),
                    "analyzer" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "kind": "full",
                          "resultId": "ana-1",
                          "items": [
                            { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 3 } }, "severity": 1, "code": "CS1002", "message": "; expected" },
                            { "range": { "start": { "line": 0, "character": 10 }, "end": { "line": 0, "character": 12 } }, "severity": 2, "code": "IDE0059", "message": "Unused value" }
                          ]
                        }
                        """)),
                    _ => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "full", "items": [] }""")),
                };
            }
            if (round == 1)
            {
                return id switch
                {
                    "syntax" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "syn-2" }""")),
                    "semantic" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""
                        {
                          "kind": "full",
                          "resultId": "sem-2",
                          "items": [
                            { "range": { "start": { "line": 0, "character": 4 }, "end": { "line": 0, "character": 9 } }, "severity": 1, "code": "CS0029", "message": "Cannot convert type" }
                          ]
                        }
                        """)),
                    // Single failing identifier must not interrupt or discard other identifiers!
                    "analyzer" => throw new JsonRpcException(JsonRpcErrorCodes.InternalError, "Analyzer temporarily unavailable"),
                    _ => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "x" }""")),
                };
            }
            return id switch
            {
                "syntax" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "syn-3" }""")),
                "semantic" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "sem-3" }""")),
                "analyzer" => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "ana-2" }""")),
                _ => Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "kind": "unchanged", "resultId": "x" }""")),
            };
        });

        var firstPublish = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var publishCount = 0;

        await using var client = new LanguageClient();
        client.DiagnosticsPublished += (_, args) =>
        {
            if (Interlocked.Increment(ref publishCount) == 1)
            {
                firstPublish.TrySetResult(args);
            }
        };

        await server.StartClientAsync(client);
        using var doc = new EditorDocument(new Uri("file:///workspace/App.cs"), "var x = 1;", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        await server.SendRequestToClientAsync("client/registerCapability", """
        {
          "registrations": [
            { "id": "d-syn", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "syntax", "interFileDependencies": true, "workspaceDiagnostics": false } },
            { "id": "d-sem", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "semantic", "interFileDependencies": true, "workspaceDiagnostics": false } },
            { "id": "d-ana", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "analyzer", "interFileDependencies": true, "workspaceDiagnostics": false } },
            { "id": "d-razor", "method": "textDocument/diagnostic", "registerOptions": { "documentSelector": [{ "language": "aspnetcorerazor", "pattern": "**/*.{razor,cshtml}" }], "interFileDependencies": true, "workspaceDiagnostics": false } }
          ]
        }
        """);

        Assert.Equal(4, client.Capabilities!.DiagnosticIdentifiers.Count);

        // Round 0 (auto-pulled upon dynamic registration): 3 deduplicated diagnostics published in a single event!
        var r0 = await firstPublish.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, Volatile.Read(ref publishCount));
        Assert.Equal(3, r0.Diagnostics.Count);
        Assert.Contains(r0.Diagnostics, d => d.Code == "CS1002");
        Assert.Contains(r0.Diagnostics, d => d.Code == "CS0246");
        Assert.Contains(r0.Diagnostics, d => d.Code == "IDE0059");
        // Razor-only null-identifier registration was filtered out for csharp document.
        Assert.False(requestsById.ContainsKey("<null>"));

        // Round 1: syntax unchanged, semantic replaced, analyzer fails -> syntax & analyzer preserved, semantic updated!
        Volatile.Write(ref pullRound, 1);
        var r1 = await doc.RequestDiagnosticsAsync(client);
        Assert.Equal(3, r1.Count);
        Assert.Contains(r1, d => d.Code == "CS1002");
        Assert.Contains(r1, d => d.Code == "CS0029");
        Assert.Contains(r1, d => d.Code == "IDE0059");
        Assert.DoesNotContain(r1, d => d.Code == "CS0246");
        Assert.Equal(3, doc.GetDiagnostics().Count);

        // Round 2: all unchanged -> preserves merged diagnostics and sends each identifier's previousResultId.
        Volatile.Write(ref pullRound, 2);
        var r2 = await doc.RequestDiagnosticsAsync(client);
        Assert.Equal(3, r2.Count);
        Assert.Contains(r2, d => d.Code == "CS1002");
        Assert.Contains(r2, d => d.Code == "CS0029");
        Assert.Contains(r2, d => d.Code == "IDE0059");

        var synReqs = requestsById["syntax"].ToArray();
        Assert.Equal("syn-1", synReqs[1].GetProperty("previousResultId").GetString());
        Assert.Equal("syn-2", synReqs[2].GetProperty("previousResultId").GetString());
        var semReqs = requestsById["semantic"].ToArray();
        Assert.Equal("sem-1", semReqs[1].GetProperty("previousResultId").GetString());
        Assert.Equal("sem-2", semReqs[2].GetProperty("previousResultId").GetString());
        var anaReqs = requestsById["analyzer"].ToArray();
        Assert.Equal("ana-1", anaReqs[2].GetProperty("previousResultId").GetString());
    }

    [Fact]
    public async Task RequestWorkspaceDiagnosticsAsync_SupportsDirectItems_ProgressStreaming_And_UnopenedFiles()
    {
        // Case A: Direct items response + open doc merge + unopened file DiagnosticsPublished + unchanged preservation.
        await using (var server = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "diagnosticProvider": { "identifier": "WorkspaceDocs", "interFileDependencies": true, "workspaceDiagnostics": true }
        }
        """, "ws-direct-lsp"))
        {
            var wsCall = 0;
            JsonElement secondCallParams = default;
            server.OnRequestJson("textDocument/diagnostic", _ => """
            {
              "kind": "full",
              "resultId": "doc-a-1",
              "items": []
            }
            """);
            server.OnRequestJson("workspace/diagnostic", p =>
            {
                var n = Interlocked.Increment(ref wsCall);
                if (n == 1)
                {
                    return """
                    {
                      "items": [
                        {
                          "uri": "file:///workspace/unopened.cs",
                          "version": null,
                          "kind": "full",
                          "resultId": "u-1",
                          "items": [
                            { "range": { "start": { "line": 2, "character": 0 }, "end": { "line": 2, "character": 6 } }, "severity": 1, "code": "CS0103", "message": "Unopened file error" }
                          ]
                        },
                        {
                          "uri": "file:///workspace/open.cs",
                          "version": 1,
                          "kind": "full",
                          "resultId": "o-1",
                          "items": [
                            { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 4 } }, "severity": 2, "code": "CS0168", "message": "Open file warning" }
                          ]
                        }
                      ]
                    }
                    """;
                }
                secondCallParams = p.Clone();
                return """
                {
                  "items": [
                    { "uri": "file:///workspace/unopened.cs", "version": null, "kind": "unchanged", "resultId": "u-2" },
                    { "uri": "file:///workspace/open.cs", "version": 1, "kind": "unchanged", "resultId": "o-2" }
                  ]
                }
                """;
            });

            var publishedByUri = new ConcurrentDictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>();
            await using var client = new LanguageClient();
            client.DiagnosticsPublished += (_, e) => publishedByUri[e.DocumentUri] = e.Diagnostics;
            await server.StartClientAsync(client);

            Assert.True(client.SupportsWorkspaceDiagnostics);
            using var openDoc = new EditorDocument(new Uri("file:///workspace/open.cs"), "int unused;", "csharp");
            using var binding = openDoc.AttachLanguageClient(client);

            var ws1 = await client.RequestWorkspaceDiagnosticsAsync();
            var unopenedUri = new Uri("file:///workspace/unopened.cs");
            Assert.True(ws1.ContainsKey(unopenedUri));
            Assert.Equal("Unopened file error", Assert.Single(ws1[unopenedUri]).Message);
            Assert.True(publishedByUri.ContainsKey(unopenedUri));
            Assert.Equal("Unopened file error", Assert.Single(publishedByUri[unopenedUri]).Message);
            Assert.Equal("Open file warning", Assert.Single(openDoc.GetDiagnostics()).Message);

            // Second call returns unchanged -> preserves unopened file diagnostics and passes previousResultIds!
            var ws2 = await client.RequestWorkspaceDiagnosticsAsync();
            Assert.Equal("Unopened file error", Assert.Single(ws2[unopenedUri]).Message);
            Assert.Equal("WorkspaceDocs", secondCallParams.GetProperty("identifier").GetString());
            var prevIds = secondCallParams.GetProperty("previousResultIds");
            Assert.Equal(2, prevIds.GetArrayLength());
        }

        // Case B: Streaming $/progress via partialResultToken (pyright-langserver pattern).
        await using (var streamServer = new InMemoryLspServer("""
        {
          "textDocumentSync": 2,
          "diagnosticProvider": { "identifier": "Pyright", "interFileDependencies": true, "workspaceDiagnostics": true }
        }
        """, "pyright-stream-lsp"))
        {
            streamServer.OnRequest("workspace/diagnostic", (p, _) =>
            {
                var token = p.GetProperty("partialResultToken").GetString()!;
                streamServer.SendNotificationToClient("$/progress", $$"""
                {
                  "token": "{{token}}",
                  "value": {
                    "items": [
                      {
                        "uri": "file:///workspace/main.py",
                        "version": null,
                        "kind": "full",
                        "resultId": "py-1",
                        "items": [
                          { "range": { "start": { "line": 4, "character": 0 }, "end": { "line": 4, "character": 5 } }, "severity": 1, "code": "reportAssignmentType", "source": "Pyright", "message": "Streamed error 1" }
                        ]
                      }
                    ]
                  }
                }
                """);
                streamServer.SendNotificationToClient("$/progress", $$"""
                {
                  "token": "{{token}}",
                  "value": {
                    "items": [
                      {
                        "uri": "file:///workspace/util.py",
                        "version": null,
                        "kind": "full",
                        "resultId": "py-2",
                        "items": [
                          { "range": { "start": { "line": 1, "character": 2 }, "end": { "line": 1, "character": 8 } }, "severity": 2, "source": "Pyright", "message": "Streamed warning 2" }
                        ]
                      }
                    ]
                  }
                }
                """);
                return Task.FromResult<JsonValueWriter?>(InMemoryLspServer.WriteRawJson("""{ "items": [] }"""));
            });

            var publishedUnopened = new ConcurrentDictionary<Uri, IReadOnlyList<LanguageClientDiagnostic>>();
            await using var client = new LanguageClient();
            client.DiagnosticsPublished += (_, e) => publishedUnopened[e.DocumentUri] = e.Diagnostics;
            await streamServer.StartClientAsync(client);

            var result = await client.RequestWorkspaceDiagnosticsAsync();
            var mainUri = new Uri("file:///workspace/main.py");
            var utilUri = new Uri("file:///workspace/util.py");
            Assert.Equal("Streamed error 1", Assert.Single(result[mainUri]).Message);
            Assert.Equal("Streamed warning 2", Assert.Single(result[utilUri]).Message);
            Assert.Equal("Streamed error 1", Assert.Single(publishedUnopened[mainUri]).Message);
            Assert.Equal("Streamed warning 2", Assert.Single(publishedUnopened[utilUri]).Message);
        }
    }

    [Fact]
    public async Task DynamicSyncRetroactiveDidOpen_CapabilitiesChanged_And_ProjectInitializationComplete()
    {
        // csharp-ls / Roslyn pattern: static initialize omits textDocumentSync, dynamically registers didOpen/didChange/didSave/diagnostic later,
        // and emits workspace/projectInitializationComplete.
        await using var server = new InMemoryLspServer("""{}""", "csharp-ls-roslyn-mock");

        var didOpenWaiter = server.WaitForNotificationAsync("textDocument/didOpen");
        var didChangeWaiter = server.WaitForNotificationAsync("textDocument/didChange");
        var diagPullCount = 0;
        var postInitPull = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var postInitWorkspacePull = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var projectInitSent = false;

        server.OnRequestJson("textDocument/diagnostic", _ =>
        {
            Interlocked.Increment(ref diagPullCount);
            if (Volatile.Read(ref projectInitSent))
            {
                postInitPull.TrySetResult();
            }
            return """
            {
              "kind": "full",
              "resultId": "init-1",
              "items": [
                { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 5 } }, "severity": 1, "message": "Init error" }
              ]
            }
            """;
        });

        server.OnRequestJson("workspace/diagnostic", _ =>
        {
            if (Volatile.Read(ref projectInitSent))
            {
                postInitWorkspacePull.TrySetResult();
            }
            return """{ "items": [] }""";
        });

        var capChangedCount = 0;
        var projectInitEvent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var client = new LanguageClient();
        client.CapabilitiesChanged += (_, _) => Interlocked.Increment(ref capChangedCount);
        client.ProjectInitializationCompleted += (_, _) => projectInitEvent.TrySetResult();

        await server.StartClientAsync(client);
        using var doc = new EditorDocument(new Uri("file:///workspace/Program.cs"), "class Program {}", "csharp");
        using var binding = doc.AttachLanguageClient(client);

        // Before dynamic registration of textDocument/didOpen, didOpen was not yet sent.
        var lspDoc = client.FindDocument(doc.Resource.AbsoluteUri)!;
        Assert.False(lspDoc.DidOpenSent);

        // Server dynamically registers didOpen + didChange + didSave + diagnostic (workspaceDiagnostics: true).
        await server.SendRequestToClientAsync("client/registerCapability", """
        {
          "registrations": [
            { "id": "sync-open", "method": "textDocument/didOpen" },
            { "id": "sync-change", "method": "textDocument/didChange", "registerOptions": { "syncKind": 2 } },
            { "id": "sync-save", "method": "textDocument/didSave", "registerOptions": { "includeText": true } },
            { "id": "diag-ws", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "WorkspaceDocumentsAndProject", "interFileDependencies": true, "workspaceDiagnostics": true } }
          ]
        }
        """);

        Assert.Equal(1, Volatile.Read(ref capChangedCount));
        Assert.True(client.SupportsDidSave);
        Assert.True(client.SupportsDidSaveIncludeText);
        Assert.True(client.SupportsWorkspaceDiagnostics);
        Assert.True(lspDoc.DidOpenSent);

        // Retroactive didOpen reached the server!
        var openParams = await didOpenWaiter;
        Assert.Equal("file:///workspace/Program.cs", openParams.GetProperty("textDocument").GetProperty("uri").GetString());

        // Subsequent edit now streams didChange incrementally!
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 16, 1, 16, " ")]));
        var changeParams = await didChangeWaiter;
        Assert.Equal(doc.Version, changeParams.GetProperty("textDocument").GetProperty("version").GetInt32());

        // Server emits Roslyn workspace/projectInitializationComplete -> triggers event + doc pull + workspace pull!
        Volatile.Write(ref projectInitSent, true);
        server.SendNotificationToClient("workspace/projectInitializationComplete", "{}");

        await projectInitEvent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await postInitPull.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await postInitWorkspacePull.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(Volatile.Read(ref diagPullCount) >= 2);
    }

    [Fact]
    public async Task LongLivedStreamingWorkspaceDiagnostics_PublishesProgressImmediatelyBeforeRpcCompletes_AndCleansUpOnStop()
    {
        // Pyright diagnosticMode="workspace" behavior: workspace/diagnostic with partialResultToken stays pending
        // indefinitely while streaming $/progress chunks for unopened files until cancelled or closed.
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "pyright-long-lived-mock");

        var streamTokenTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var serverHandlerCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        server.OnRequest("workspace/diagnostic", async (p, ct) =>
        {
            var token = p.GetProperty("partialResultToken").GetString()!;
            streamTokenTcs.TrySetResult(token);

            // Emit unopened main.py diagnostic immediately via $/progress while keeping RPC pending!
            server.SendNotificationToClient("$/progress", $$"""
            {
              "token": "{{token}}",
              "value": {
                "items": [
                  {
                    "uri": "file:///workspace/main.py",
                    "version": null,
                    "kind": "full",
                    "resultId": "py-stream-1",
                    "items": [
                      {
                        "range": { "start": { "line": 9, "character": 15 }, "end": { "line": 9, "character": 22 } },
                        "severity": 1,
                        "code": "reportAssignmentType",
                        "source": "Pyright",
                        "message": "Type Literal['wrong'] is not assignable to int"
                      }
                    ]
                  }
                ]
              }
            }
            """);

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            }
            catch (OperationCanceledException)
            {
                serverHandlerCancelled.TrySetResult();
                throw;
            }
            return InMemoryLspServer.WriteRawJson("""{ "items": [] }""");
        });

        var mainUri = new Uri("file:///workspace/main.py");
        var firstErrorReceived = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var clearedReceived = new TaskCompletionSource<LanguageClientDiagnosticsEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mainEventCount = 0;

        await using var client = new LanguageClient();
        client.DiagnosticsPublished += (_, e) =>
        {
            if (e.DocumentUri != mainUri)
            {
                return;
            }
            var n = Interlocked.Increment(ref mainEventCount);
            if (n == 1) firstErrorReceived.TrySetResult(e);
            else if (n == 2) clearedReceived.TrySetResult(e);
        };

        await server.StartClientAsync(client);

        // Dynamic registration of workspaceDiagnostics=true triggers long-lived automatic workspace/diagnostic stream.
        await server.SendRequestToClientAsync("client/registerCapability", """
        {
          "registrations": [
            {
              "id": "pyright-ws-diag",
              "method": "textDocument/diagnostic",
              "registerOptions": {
                "identifier": "Pyright",
                "interFileDependencies": true,
                "workspaceDiagnostics": true
              }
            }
          ]
        }
        """);

        var token = await streamTokenTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // 1. First $/progress chunk triggers DiagnosticsPublished IMMEDIATELY while RPC is still hanging!
        var firstEvent = await firstErrorReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(serverHandlerCancelled.Task.IsCompleted);
        Assert.True(firstEvent.AppliedToDocument);
        var diag = Assert.Single(firstEvent.Diagnostics);
        Assert.Equal("reportAssignmentType", diag.Code);
        Assert.Equal(LanguageClientDiagnosticSeverity.Error, diag.Severity);
        Assert.Equal(10, diag.StartLineNumber);
        Assert.Equal(16, diag.StartColumn);

        // 2. Second $/progress chunk clears diagnostics immediately while RPC is STILL hanging!
        server.SendNotificationToClient("$/progress", $$"""
        {
          "token": "{{token}}",
          "value": {
            "items": [
              {
                "uri": "file:///workspace/main.py",
                "version": null,
                "kind": "full",
                "resultId": "py-stream-2",
                "items": []
              }
            ]
          }
        }
        """);

        var clearEvent = await clearedReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(serverHandlerCancelled.Task.IsCompleted);
        Assert.Empty(clearEvent.Diagnostics);

        // 3. StopAsync cleanly cancels the long-lived workspace/diagnostic request without hanging or leaking.
        await client.StopAsync();
        await serverHandlerCancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task RequestWorkspaceDiagnosticsAsync_MultiIdentifierRunsConcurrently_AndCancellationPreservesStreamedSnapshot()
    {
        // Two workspace diagnostic identifiers: one long-lived streaming (never returns until cancelled),
        // one fast direct response. Both must run concurrently and cancellation must retain streamed diagnostics.
        await using var server = new InMemoryLspServer("""{ "textDocumentSync": 2 }""", "multi-ws-stream-mock");

        server.OnRequest("workspace/diagnostic", async (p, ct) =>
        {
            var id = p.GetProperty("identifier").GetString();
            var token = p.GetProperty("partialResultToken").GetString()!;
            if (id == "stream-id")
            {
                server.SendNotificationToClient("$/progress", $$"""
                {
                  "token": "{{token}}",
                  "value": {
                    "items": [
                      {
                        "uri": "file:///workspace/streamed.py",
                        "version": null,
                        "kind": "full",
                        "resultId": "s-1",
                        "items": [
                          { "range": { "start": { "line": 0, "character": 0 }, "end": { "line": 0, "character": 4 } }, "severity": 1, "message": "Streamed error" }
                        ]
                      }
                    ]
                  }
                }
                """);
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return InMemoryLspServer.WriteRawJson("""{ "items": [] }""");
            }

            return InMemoryLspServer.WriteRawJson("""
            {
              "items": [
                {
                  "uri": "file:///workspace/fast.py",
                  "version": null,
                  "kind": "full",
                  "resultId": "f-1",
                  "items": [
                    { "range": { "start": { "line": 1, "character": 0 }, "end": { "line": 1, "character": 3 } }, "severity": 2, "message": "Fast warning" }
                  ]
                }
              ]
            }
            """);
        });

        var streamedUri = new Uri("file:///workspace/streamed.py");
        var fastUri = new Uri("file:///workspace/fast.py");
        var streamedPublished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fastPublished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var client = new LanguageClient();
        client.DiagnosticsPublished += (_, e) =>
        {
            if (e.DocumentUri == streamedUri) streamedPublished.TrySetResult();
            else if (e.DocumentUri == fastUri) fastPublished.TrySetResult();
        };

        await server.StartClientAsync(client);
        await server.SendRequestToClientAsync("client/registerCapability", """
        {
          "registrations": [
            { "id": "ws-stream", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "stream-id", "workspaceDiagnostics": true } },
            { "id": "ws-fast", "method": "textDocument/diagnostic", "registerOptions": { "identifier": "fast-id", "workspaceDiagnostics": true } }
          ]
        }
        """);

        // Wait for automatic stream to establish, then test explicit RequestWorkspaceDiagnosticsAsync with cancellation.
        await Task.WhenAll(
            streamedPublished.Task.WaitAsync(TimeSpan.FromSeconds(5)),
            fastPublished.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
        var snapshot = await client.RequestWorkspaceDiagnosticsAsync(cts.Token);
        Assert.Equal("Streamed error", Assert.Single(snapshot[streamedUri]).Message);
        Assert.Equal("Fast warning", Assert.Single(snapshot[fastUri]).Message);
    }
}
