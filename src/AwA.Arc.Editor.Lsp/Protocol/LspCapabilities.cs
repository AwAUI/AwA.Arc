// What this client tells a server it can do (ClientCapabilities), and what it reads from the server's answer
// (ServerCapabilities) plus dynamic client/registerCapability updates, specification 3.17. Written for this package.

using System.Buffers;
using System.Text.Json;

namespace AwA.Arc.Editor.Lsp.Protocol;

/// <summary>The client capabilities this client sends in <c>initialize</c>.</summary>
internal static class LspClientCapabilities
{
    /// <summary>The capabilities as JSON (built once; a JsonElement of its own document is immutable).</summary>
    public static JsonElement Value { get; } = Build();

    private static JsonElement Build()
    {
        var buffer = new ArrayBufferWriter<byte>(4096);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();

            w.WriteStartObject("general");
            WriteStrings(w, "positionEncodings", "utf-16");
            w.WriteEndObject();

            w.WriteStartObject("window");
            w.WriteStartObject("showMessage");
            w.WriteStartObject("messageActionItem");
            w.WriteBoolean("additionalPropertiesSupport", false);
            w.WriteEndObject();
            w.WriteEndObject();
            w.WriteBoolean("workDoneProgress", false);
            w.WriteEndObject();

            w.WriteStartObject("workspace");
            w.WriteBoolean("applyEdit", true);
            w.WriteStartObject("workspaceEdit");
            w.WriteBoolean("documentChanges", true);
            WriteStrings(w, "resourceOperations");
            w.WriteString("failureHandling", "abort");
            w.WriteBoolean("normalizesLineEndings", true);
            w.WriteEndObject();
            w.WriteStartObject("didChangeConfiguration");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteEndObject();
            w.WriteStartObject("didChangeWatchedFiles");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteBoolean("relativePatternSupport", true);
            w.WriteEndObject();
            w.WriteBoolean("workspaceFolders", true);
            w.WriteBoolean("configuration", true);
            WriteRefresh(w, "semanticTokens");
            WriteRefresh(w, "inlayHint");
            WriteRefresh(w, "codeLens");
            WriteRefresh(w, "foldingRange");
            WriteRefresh(w, "diagnostics");
            w.WriteStartObject("executeCommand");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteEndObject();
            w.WriteStartObject("symbol");
            w.WriteBoolean("dynamicRegistration", true);
            WriteValueSet(w, "symbolKind", Range(1, 26));
            WriteValueSet(w, "tagSupport", 1);
            w.WriteStartObject("resolveSupport");
            WriteStrings(w, "properties", "location.range");
            w.WriteEndObject();
            w.WriteEndObject();
            w.WriteEndObject();

            w.WriteStartObject("textDocument");
            w.WriteStartObject("synchronization");
            w.WriteBoolean("dynamicRegistration", false);
            w.WriteBoolean("willSave", false);
            w.WriteBoolean("willSaveWaitUntil", false);
            w.WriteBoolean("didSave", true);
            w.WriteEndObject();

            w.WriteStartObject("publishDiagnostics");
            w.WriteBoolean("relatedInformation", true);
            WriteValueSet(w, "tagSupport", 1, 2);
            w.WriteBoolean("versionSupport", true);
            w.WriteBoolean("codeDescriptionSupport", true);
            w.WriteBoolean("dataSupport", true);
            w.WriteEndObject();

            w.WriteStartObject("diagnostic");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteBoolean("relatedDocumentSupport", false);
            w.WriteEndObject();

            w.WriteStartObject("completion");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteStartObject("completionItem");
            w.WriteBoolean("snippetSupport", true);
            w.WriteBoolean("commitCharactersSupport", true);
            WriteStrings(w, "documentationFormat", "markdown", "plaintext");
            w.WriteBoolean("deprecatedSupport", true);
            w.WriteBoolean("preselectSupport", true);
            WriteValueSet(w, "tagSupport", 1);
            w.WriteBoolean("insertReplaceSupport", true);
            w.WriteStartObject("resolveSupport");
            WriteStrings(w, "properties", "documentation", "detail", "additionalTextEdits");
            w.WriteEndObject();
            w.WriteBoolean("labelDetailsSupport", true);
            w.WriteEndObject();
            WriteValueSet(w, "completionItemKind", Range(1, 25));
            w.WriteBoolean("contextSupport", true);
            w.WriteStartObject("completionList");
            WriteStrings(w, "itemDefaults", "commitCharacters", "editRange", "insertTextFormat", "data");
            w.WriteEndObject();
            w.WriteEndObject();

            w.WriteStartObject("hover");
            w.WriteBoolean("dynamicRegistration", true);
            WriteStrings(w, "contentFormat", "markdown", "plaintext");
            w.WriteEndObject();

            w.WriteStartObject("signatureHelp");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteStartObject("signatureInformation");
            WriteStrings(w, "documentationFormat", "markdown", "plaintext");
            w.WriteStartObject("parameterInformation");
            w.WriteBoolean("labelOffsetSupport", true);
            w.WriteEndObject();
            w.WriteBoolean("activeParameterSupport", true);
            w.WriteEndObject();
            w.WriteBoolean("contextSupport", true);
            w.WriteEndObject();

            foreach (var name in new[] { "declaration", "definition", "typeDefinition", "implementation" })
            {
                w.WriteStartObject(name);
                w.WriteBoolean("dynamicRegistration", true);
                w.WriteBoolean("linkSupport", true);
                w.WriteEndObject();
            }
            WriteDynamicOnly(w, "references");
            WriteDynamicOnly(w, "documentHighlight");

            w.WriteStartObject("documentSymbol");
            w.WriteBoolean("dynamicRegistration", true);
            WriteValueSet(w, "symbolKind", Range(1, 26));
            w.WriteBoolean("hierarchicalDocumentSymbolSupport", true);
            WriteValueSet(w, "tagSupport", 1);
            w.WriteEndObject();

            w.WriteStartObject("codeAction");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteStartObject("codeActionLiteralSupport");
            w.WriteStartObject("codeActionKind");
            WriteStrings(w, "valueSet", "", "quickfix", "refactor", "refactor.extract", "refactor.inline", "refactor.rewrite", "source", "source.organizeImports", "source.fixAll");
            w.WriteEndObject();
            w.WriteEndObject();
            w.WriteBoolean("isPreferredSupport", true);
            w.WriteBoolean("disabledSupport", true);
            w.WriteBoolean("dataSupport", true);
            w.WriteStartObject("resolveSupport");
            WriteStrings(w, "properties", "edit");
            w.WriteEndObject();
            w.WriteEndObject();

            WriteDynamicOnly(w, "codeLens");
            WriteDynamicOnly(w, "formatting");
            w.WriteStartObject("rangeFormatting");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteBoolean("rangesSupport", true);
            w.WriteEndObject();
            WriteDynamicOnly(w, "onTypeFormatting");

            w.WriteStartObject("rename");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteBoolean("prepareSupport", true);
            w.WriteNumber("prepareSupportDefaultBehavior", 1);
            w.WriteEndObject();

            w.WriteStartObject("foldingRange");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteBoolean("lineFoldingOnly", true);
            w.WriteStartObject("foldingRangeKind");
            WriteStrings(w, "valueSet", "comment", "imports", "region");
            w.WriteEndObject();
            w.WriteEndObject();

            WriteDynamicOnly(w, "selectionRange");
            WriteDynamicOnly(w, "linkedEditingRange");
            WriteDynamicOnly(w, "colorProvider");

            w.WriteStartObject("semanticTokens");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteStartObject("requests");
            w.WriteBoolean("range", true);
            w.WriteStartObject("full");
            w.WriteBoolean("delta", true);
            w.WriteEndObject();
            w.WriteEndObject();
            WriteStrings(w, "tokenTypes", LspSemanticTokenTypes.Types);
            WriteStrings(w, "tokenModifiers", LspSemanticTokenTypes.Modifiers);
            WriteStrings(w, "formats", "relative");
            w.WriteBoolean("overlappingTokenSupport", false);
            w.WriteBoolean("multilineTokenSupport", false);
            w.WriteEndObject();

            w.WriteStartObject("inlayHint");
            w.WriteBoolean("dynamicRegistration", true);
            w.WriteStartObject("resolveSupport");
            WriteStrings(w, "properties", "tooltip", "textEdits", "label.tooltip", "label.location", "label.command");
            w.WriteEndObject();
            w.WriteEndObject();

            w.WriteEndObject(); // textDocument
            w.WriteEndObject();
        }
        using var document = JsonDocument.Parse(buffer.WrittenMemory);
        return document.RootElement.Clone();
    }

    private static int[] Range(int first, int last) => Enumerable.Range(first, last - first + 1).ToArray();

    private static void WriteStrings(Utf8JsonWriter w, string name, params ReadOnlySpan<string> values)
    {
        w.WriteStartArray(name);
        foreach (var value in values)
        {
            w.WriteStringValue(value);
        }
        w.WriteEndArray();
    }

    private static void WriteValueSet(Utf8JsonWriter w, string name, params ReadOnlySpan<int> values)
    {
        w.WriteStartObject(name);
        w.WriteStartArray("valueSet");
        foreach (var value in values)
        {
            w.WriteNumberValue(value);
        }
        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteRefresh(Utf8JsonWriter w, string name)
    {
        w.WriteStartObject(name);
        w.WriteBoolean("refreshSupport", true);
        w.WriteEndObject();
    }

    private static void WriteDynamicOnly(Utf8JsonWriter w, string name)
    {
        w.WriteStartObject(name);
        w.WriteBoolean("dynamicRegistration", true);
        w.WriteEndObject();
    }
}

/// <summary>The semantic token types and modifiers the specification predefines.</summary>
internal static class LspSemanticTokenTypes
{
    public static readonly string[] Types =
    [
        "namespace", "type", "class", "enum", "interface", "struct", "typeParameter", "parameter", "variable", "property",
        "enumMember", "event", "function", "method", "macro", "keyword", "modifier", "comment", "string", "number", "regexp",
        "operator", "decorator",
    ];

    public static readonly string[] Modifiers =
    [
        "declaration", "definition", "readonly", "static", "deprecated", "abstract", "async", "modification", "documentation",
        "defaultLibrary",
    ];
}

/// <summary>How the server wants documents synchronized (TextDocumentSyncKind).</summary>
internal enum LspTextDocumentSyncKind
{
    None = 0,
    Full = 1,
    Incremental = 2,
}

/// <summary>A single document filter from an LSP <c>DocumentSelector</c>.</summary>
internal sealed record LspDocumentFilter(string? Language, string? Scheme, string? Pattern);

/// <summary>One static or dynamic <c>textDocument/diagnostic</c> provider registration.</summary>
internal sealed record LspDiagnosticRegistration(
    string? Identifier,
    bool InterFileDependencies,
    bool WorkspaceDiagnostics,
    IReadOnlyList<LspDocumentFilter>? DocumentSelector);

/// <summary>Side effects observed while applying a <c>client/registerCapability</c> batch.</summary>
internal readonly record struct DynamicRegistrationDelta(
    bool Changed,
    bool DiagnosticRegistered,
    bool WorkspaceDiagnosticsRegistered,
    bool OpenCloseEnabled);

/// <summary>
/// The effective server capabilities this client acts on, combining the static <c>initialize</c> answer with active
/// dynamic registrations from <c>client/registerCapability</c> and <c>client/unregisterCapability</c>.
/// </summary>
internal sealed class LspServerCapabilities
{
    private readonly Lock _lock = new();
    private readonly List<DynamicRegistrationEntry> _dynamicRegistrations = new();

    public LspServerCapabilities(JsonElement capabilities)
    {
        Raw = capabilities.ValueKind == JsonValueKind.Object ? capabilities.Clone() : default;
        RecomputeCore();
    }

    public JsonElement Raw { get; }

    public string PositionEncoding { get; private set; } = "utf-16";

    public bool OpenClose { get; private set; }

    public LspTextDocumentSyncKind SyncKind { get; private set; }

    public bool Save { get; private set; }

    public bool SaveIncludeText { get; private set; }

    public bool WorkspaceFoldersSupported { get; private set; }

    public bool DidChangeWatchedFiles { get; private set; }

    public bool DiagnosticProvider { get; private set; }

    /// <summary>Backward-compatible primary diagnostic identifier (first non-empty identifier, or null).</summary>
    public string? DiagnosticIdentifier { get; private set; }

    /// <summary>All distinct registered diagnostic identifiers across static and dynamic registrations (preserving null when untagged).</summary>
    public IReadOnlyList<string?> DiagnosticIdentifiers { get; private set; } = [];

    /// <summary>All active static and dynamic diagnostic registrations including optional document selectors.</summary>
    public IReadOnlyList<LspDiagnosticRegistration> DiagnosticRegistrations { get; private set; } = [];

    public bool DiagnosticInterFileDependencies { get; private set; }

    public bool DiagnosticWorkspaceDiagnostics { get; private set; }

    public bool Completion { get; private set; }

    public IReadOnlyList<string>? CompletionTriggerCharacters { get; private set; }

    public bool CompletionResolve { get; private set; }

    public bool Hover { get; private set; }

    public bool SignatureHelp { get; private set; }

    public IReadOnlyList<string>? SignatureHelpTriggerCharacters { get; private set; }

    public IReadOnlyList<string>? SignatureHelpRetriggerCharacters { get; private set; }

    public bool Declaration { get; private set; }

    public bool Definition { get; private set; }

    public bool TypeDefinition { get; private set; }

    public bool Implementation { get; private set; }

    public bool References { get; private set; }

    public bool DocumentHighlight { get; private set; }

    public bool DocumentSymbol { get; private set; }

    public bool CodeAction { get; private set; }

    public IReadOnlyList<string>? CodeActionKinds { get; private set; }

    public bool CodeActionResolve { get; private set; }

    public bool CodeLens { get; private set; }

    public bool CodeLensResolve { get; private set; }

    public bool DocumentFormatting { get; private set; }

    public bool DocumentRangeFormatting { get; private set; }

    public bool DocumentRangesFormatting { get; private set; }

    public IReadOnlyList<string>? OnTypeFormattingTriggerCharacters { get; private set; }

    public bool Rename { get; private set; }

    public bool RenamePrepare { get; private set; }

    public bool FoldingRange { get; private set; }

    public bool SelectionRange { get; private set; }

    public bool LinkedEditingRange { get; private set; }

    public bool Color { get; private set; }

    public bool InlayHint { get; private set; }

    public bool InlayHintResolve { get; private set; }

    public bool WorkspaceSymbol { get; private set; }

    public bool WorkspaceSymbolResolve { get; private set; }

    public (IReadOnlyList<string> TokenTypes, IReadOnlyList<string> TokenModifiers)? SemanticTokensLegend { get; private set; }

    public bool SemanticTokensFull { get; private set; }

    public bool SemanticTokensDelta { get; private set; }

    public bool SemanticTokensRange { get; private set; }

    public IReadOnlyList<string> ExecuteCommands { get; private set; } = [];

    /// <summary>
    /// Returns the distinct diagnostic identifiers applicable to a document with <paramref name="languageId"/> and
    /// <paramref name="documentUri"/>, filtering out registrations whose <c>documentSelector</c> targets other languages.
    /// </summary>
    public IReadOnlyList<string?> GetDiagnosticIdentifiersForDocument(string languageId, Uri documentUri)
    {
        var registrations = DiagnosticRegistrations;
        if (registrations.Count == 0)
        {
            return DiagnosticProvider ? [DiagnosticIdentifier] : [];
        }
        var result = new List<string?>(registrations.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var sawNull = false;
        foreach (var reg in registrations)
        {
            if (reg.DocumentSelector is { Count: > 0 } selector && !MatchesDocumentSelector(selector, languageId, documentUri))
            {
                continue;
            }
            AddDistinctIdentifier(reg.Identifier, result, seen, ref sawNull);
        }
        return result;
    }

    /// <summary>Returns the distinct diagnostic identifiers registered with <c>workspaceDiagnostics: true</c>.</summary>
    public IReadOnlyList<string?> GetWorkspaceDiagnosticIdentifiers()
    {
        var registrations = DiagnosticRegistrations;
        if (registrations.Count == 0)
        {
            return DiagnosticProvider && DiagnosticWorkspaceDiagnostics ? [DiagnosticIdentifier] : [];
        }
        var result = new List<string?>(registrations.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var sawNull = false;
        foreach (var reg in registrations)
        {
            if (!reg.WorkspaceDiagnostics)
            {
                continue;
            }
            AddDistinctIdentifier(reg.Identifier, result, seen, ref sawNull);
        }
        return result;
    }

    /// <summary>
    /// Applies dynamic registrations from <c>client/registerCapability</c>, reporting whether pull diagnostics,
    /// workspace diagnostics, or document open/close synchronization became active/updated.
    /// </summary>
    public DynamicRegistrationDelta ApplyRegistrations(IReadOnlyList<LspRegistration> registrations)
    {
        if (registrations.Count == 0)
        {
            return default;
        }
        lock (_lock)
        {
            var hadDiagnostic = DiagnosticProvider;
            var hadWorkspaceDiagnostics = DiagnosticWorkspaceDiagnostics;
            var hadOpenClose = OpenClose;
            var changed = false;
            var diagnosticRegistered = false;
            var workspaceDiagRegistered = false;
            var openCloseRegistered = false;
            foreach (var registration in registrations)
            {
                if (string.IsNullOrWhiteSpace(registration.Method))
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(registration.Id))
                {
                    _dynamicRegistrations.RemoveAll(existing => string.Equals(existing.Id, registration.Id, StringComparison.Ordinal));
                }
                var options = registration.RegisterOptions is { ValueKind: JsonValueKind.Object } obj
                    ? obj.Clone()
                    : default;
                _dynamicRegistrations.Add(new DynamicRegistrationEntry(registration.Id, registration.Method, options));
                changed = true;
                if (string.Equals(registration.Method, "textDocument/diagnostic", StringComparison.Ordinal))
                {
                    diagnosticRegistered = true;
                    if (Bool(options, "workspaceDiagnostics"))
                    {
                        workspaceDiagRegistered = true;
                    }
                }
                else if (string.Equals(registration.Method, "textDocument/didOpen", StringComparison.Ordinal))
                {
                    openCloseRegistered = true;
                }
            }
            if (changed)
            {
                RecomputeCore();
            }
            return new DynamicRegistrationDelta(
                Changed: changed,
                DiagnosticRegistered: diagnosticRegistered || (!hadDiagnostic && DiagnosticProvider),
                WorkspaceDiagnosticsRegistered: workspaceDiagRegistered || (!hadWorkspaceDiagnostics && DiagnosticWorkspaceDiagnostics),
                OpenCloseEnabled: (!hadOpenClose && OpenClose) || (openCloseRegistered && OpenClose));
        }
    }

    /// <summary>Removes dynamic registrations from <c>client/unregisterCapability</c> and recomputes capabilities.</summary>
    public bool RemoveRegistrations(IReadOnlyList<LspUnregistration> unregistrations)
    {
        if (unregistrations.Count == 0)
        {
            return false;
        }
        lock (_lock)
        {
            var removed = false;
            foreach (var unregistration in unregistrations)
            {
                if (!string.IsNullOrEmpty(unregistration.Id))
                {
                    removed |= _dynamicRegistrations.RemoveAll(entry => string.Equals(entry.Id, unregistration.Id, StringComparison.Ordinal)) > 0;
                }
                else if (!string.IsNullOrEmpty(unregistration.Method))
                {
                    removed |= _dynamicRegistrations.RemoveAll(entry => string.Equals(entry.Method, unregistration.Method, StringComparison.Ordinal)) > 0;
                }
            }
            if (removed)
            {
                RecomputeCore();
            }
            return removed;
        }
    }

    private void RecomputeCore()
    {
        ResetDefaults();
        var diagnosticRegistrations = new List<LspDiagnosticRegistration>();
        ApplyStaticCapabilities(Raw, diagnosticRegistrations);
        foreach (var entry in _dynamicRegistrations)
        {
            ApplyDynamicRegistration(entry.Method, entry.RegisterOptions, diagnosticRegistrations);
        }
        FinalizeDiagnosticRegistrations(diagnosticRegistrations);
    }

    private void FinalizeDiagnosticRegistrations(List<LspDiagnosticRegistration> registrations)
    {
        if (registrations.Count == 0)
        {
            DiagnosticRegistrations = [];
            DiagnosticIdentifiers = [];
            DiagnosticIdentifier = null;
            return;
        }
        DiagnosticRegistrations = registrations.ToArray();
        var distinct = new List<string?>(registrations.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var sawNull = false;
        string? primary = null;
        foreach (var reg in registrations)
        {
            AddDistinctIdentifier(reg.Identifier, distinct, seen, ref sawNull);
            if (primary is null && !string.IsNullOrEmpty(reg.Identifier))
            {
                primary = reg.Identifier;
            }
        }
        DiagnosticIdentifiers = distinct;
        DiagnosticIdentifier = primary;
    }

    private static void AddDistinctIdentifier(string? identifier, List<string?> destination, HashSet<string> seen, ref bool sawNull)
    {
        var normalized = string.IsNullOrEmpty(identifier) ? null : identifier;
        if (normalized is null)
        {
            if (!sawNull)
            {
                sawNull = true;
                destination.Add(null);
            }
        }
        else if (seen.Add(normalized))
        {
            destination.Add(normalized);
        }
    }

    private void ResetDefaults()
    {
        PositionEncoding = "utf-16";
        OpenClose = false;
        SyncKind = LspTextDocumentSyncKind.None;
        Save = false;
        SaveIncludeText = false;
        WorkspaceFoldersSupported = false;
        DidChangeWatchedFiles = false;
        DiagnosticProvider = false;
        DiagnosticIdentifier = null;
        DiagnosticIdentifiers = [];
        DiagnosticRegistrations = [];
        DiagnosticInterFileDependencies = false;
        DiagnosticWorkspaceDiagnostics = false;
        Completion = false;
        CompletionTriggerCharacters = null;
        CompletionResolve = false;
        Hover = false;
        SignatureHelp = false;
        SignatureHelpTriggerCharacters = null;
        SignatureHelpRetriggerCharacters = null;
        Declaration = false;
        Definition = false;
        TypeDefinition = false;
        Implementation = false;
        References = false;
        DocumentHighlight = false;
        DocumentSymbol = false;
        CodeAction = false;
        CodeActionKinds = null;
        CodeActionResolve = false;
        CodeLens = false;
        CodeLensResolve = false;
        DocumentFormatting = false;
        DocumentRangeFormatting = false;
        DocumentRangesFormatting = false;
        OnTypeFormattingTriggerCharacters = null;
        Rename = false;
        RenamePrepare = false;
        FoldingRange = false;
        SelectionRange = false;
        LinkedEditingRange = false;
        Color = false;
        InlayHint = false;
        InlayHintResolve = false;
        WorkspaceSymbol = false;
        WorkspaceSymbolResolve = false;
        SemanticTokensLegend = null;
        SemanticTokensFull = false;
        SemanticTokensDelta = false;
        SemanticTokensRange = false;
        ExecuteCommands = [];
    }

    private void ApplyStaticCapabilities(JsonElement raw, List<LspDiagnosticRegistration> diagnosticRegistrations)
    {
        // textDocumentSync: TextDocumentSyncKind | TextDocumentSyncOptions
        if (TryGet(raw, "textDocumentSync", out var sync))
        {
            if (sync.ValueKind == JsonValueKind.Number && sync.TryGetInt32(out var kind))
            {
                SyncKind = (LspTextDocumentSyncKind)kind;
                OpenClose = SyncKind != LspTextDocumentSyncKind.None;
            }
            else if (sync.ValueKind == JsonValueKind.Object)
            {
                OpenClose = Bool(sync, "openClose");
                SyncKind = TryGet(sync, "change", out var change) && change.TryGetInt32(out var changeKind)
                    ? (LspTextDocumentSyncKind)changeKind
                    : LspTextDocumentSyncKind.None;
                if (TryGet(sync, "save", out var save))
                {
                    if (save.ValueKind == JsonValueKind.True)
                    {
                        Save = true;
                    }
                    else if (save.ValueKind == JsonValueKind.Object)
                    {
                        Save = true;
                        SaveIncludeText = Bool(save, "includeText");
                    }
                }
            }
        }

        if (TryGet(raw, "workspace", out var workspace) && workspace.ValueKind == JsonValueKind.Object
            && TryGet(workspace, "workspaceFolders", out var wsFolders) && wsFolders.ValueKind == JsonValueKind.Object)
        {
            WorkspaceFoldersSupported = Bool(wsFolders, "supported");
        }

        if (Provider(raw, "diagnosticProvider", out var diagnostic))
        {
            DiagnosticProvider = true;
            var identifier = String(diagnostic, "identifier");
            if (string.IsNullOrEmpty(identifier))
            {
                identifier = null;
            }
            var interFile = Bool(diagnostic, "interFileDependencies");
            var workspaceDiag = Bool(diagnostic, "workspaceDiagnostics");
            DiagnosticInterFileDependencies |= interFile;
            DiagnosticWorkspaceDiagnostics |= workspaceDiag;
            diagnosticRegistrations.Add(new LspDiagnosticRegistration(
                identifier,
                interFile,
                workspaceDiag,
                ParseDocumentSelector(diagnostic)));
        }

        if (Provider(raw, "completionProvider", out var completion))
        {
            Completion = true;
            CompletionTriggerCharacters = Strings(completion, "triggerCharacters");
            CompletionResolve = Bool(completion, "resolveProvider");
        }
        Hover = Provider(raw, "hoverProvider", out _);
        if (Provider(raw, "signatureHelpProvider", out var signatureHelp))
        {
            SignatureHelp = true;
            SignatureHelpTriggerCharacters = Strings(signatureHelp, "triggerCharacters");
            SignatureHelpRetriggerCharacters = Strings(signatureHelp, "retriggerCharacters");
        }
        Declaration = Provider(raw, "declarationProvider", out _);
        Definition = Provider(raw, "definitionProvider", out _);
        TypeDefinition = Provider(raw, "typeDefinitionProvider", out _);
        Implementation = Provider(raw, "implementationProvider", out _);
        References = Provider(raw, "referencesProvider", out _);
        DocumentHighlight = Provider(raw, "documentHighlightProvider", out _);
        DocumentSymbol = Provider(raw, "documentSymbolProvider", out _);
        if (Provider(raw, "codeActionProvider", out var codeAction))
        {
            CodeAction = true;
            CodeActionKinds = Strings(codeAction, "codeActionKinds");
            CodeActionResolve = Bool(codeAction, "resolveProvider");
        }
        if (Provider(raw, "codeLensProvider", out var codeLens))
        {
            CodeLens = true;
            CodeLensResolve = Bool(codeLens, "resolveProvider");
        }
        DocumentFormatting = Provider(raw, "documentFormattingProvider", out _);
        if (Provider(raw, "documentRangeFormattingProvider", out var rangeFormatting))
        {
            DocumentRangeFormatting = true;
            DocumentRangesFormatting = Bool(rangeFormatting, "rangesSupport");
        }
        if (TryGet(raw, "documentOnTypeFormattingProvider", out var onType) && onType.ValueKind == JsonValueKind.Object
            && TryGet(onType, "firstTriggerCharacter", out var first) && first.ValueKind == JsonValueKind.String)
        {
            var characters = new List<string> { first.GetString()! };
            characters.AddRange(Strings(onType, "moreTriggerCharacter") ?? []);
            OnTypeFormattingTriggerCharacters = characters;
        }
        if (Provider(raw, "renameProvider", out var rename))
        {
            Rename = true;
            RenamePrepare = Bool(rename, "prepareProvider");
        }
        FoldingRange = Provider(raw, "foldingRangeProvider", out _);
        SelectionRange = Provider(raw, "selectionRangeProvider", out _);
        LinkedEditingRange = Provider(raw, "linkedEditingRangeProvider", out _);
        Color = Provider(raw, "colorProvider", out _);
        if (Provider(raw, "inlayHintProvider", out var inlayHint))
        {
            InlayHint = true;
            InlayHintResolve = Bool(inlayHint, "resolveProvider");
        }
        if (Provider(raw, "workspaceSymbolProvider", out var workspaceSymbol))
        {
            WorkspaceSymbol = true;
            WorkspaceSymbolResolve = Bool(workspaceSymbol, "resolveProvider");
        }
        if (TryGet(raw, "semanticTokensProvider", out var semantic) && semantic.ValueKind == JsonValueKind.Object
            && TryGet(semantic, "legend", out var legend) && legend.ValueKind == JsonValueKind.Object)
        {
            SemanticTokensLegend = (Strings(legend, "tokenTypes") ?? [], Strings(legend, "tokenModifiers") ?? []);
            SemanticTokensRange = Provider(semantic, "range", out _);
            if (Provider(semantic, "full", out var full))
            {
                SemanticTokensFull = true;
                SemanticTokensDelta = Bool(full, "delta");
            }
        }
        if (TryGet(raw, "executeCommandProvider", out var executeCommand) && executeCommand.ValueKind == JsonValueKind.Object)
        {
            ExecuteCommands = Strings(executeCommand, "commands") ?? [];
        }
        if (TryGet(raw, "positionEncoding", out var encoding) && encoding.ValueKind == JsonValueKind.String)
        {
            PositionEncoding = encoding.GetString()!;
        }
    }

    private void ApplyDynamicRegistration(string method, JsonElement options, List<LspDiagnosticRegistration> diagnosticRegistrations)
    {
        switch (method)
        {
            case "textDocument/completion":
                Completion = true;
                CompletionTriggerCharacters = MergeStrings(CompletionTriggerCharacters, Strings(options, "triggerCharacters"));
                CompletionResolve |= Bool(options, "resolveProvider");
                break;
            case "textDocument/hover":
                Hover = true;
                break;
            case "textDocument/signatureHelp":
                SignatureHelp = true;
                SignatureHelpTriggerCharacters = MergeStrings(SignatureHelpTriggerCharacters, Strings(options, "triggerCharacters"));
                SignatureHelpRetriggerCharacters = MergeStrings(SignatureHelpRetriggerCharacters, Strings(options, "retriggerCharacters"));
                break;
            case "textDocument/declaration":
                Declaration = true;
                break;
            case "textDocument/definition":
                Definition = true;
                break;
            case "textDocument/typeDefinition":
                TypeDefinition = true;
                break;
            case "textDocument/implementation":
                Implementation = true;
                break;
            case "textDocument/references":
                References = true;
                break;
            case "textDocument/documentHighlight":
                DocumentHighlight = true;
                break;
            case "textDocument/documentSymbol":
                DocumentSymbol = true;
                break;
            case "textDocument/codeAction":
                CodeAction = true;
                CodeActionKinds = MergeStrings(CodeActionKinds, Strings(options, "codeActionKinds"));
                CodeActionResolve |= Bool(options, "resolveProvider");
                break;
            case "textDocument/codeLens":
                CodeLens = true;
                CodeLensResolve |= Bool(options, "resolveProvider");
                break;
            case "textDocument/formatting":
                DocumentFormatting = true;
                break;
            case "textDocument/rangeFormatting":
                DocumentRangeFormatting = true;
                DocumentRangesFormatting |= Bool(options, "rangesSupport");
                break;
            case "textDocument/onTypeFormatting":
                if (TryGet(options, "firstTriggerCharacter", out var first) && first.ValueKind == JsonValueKind.String)
                {
                    var characters = new List<string> { first.GetString()! };
                    characters.AddRange(Strings(options, "moreTriggerCharacter") ?? []);
                    OnTypeFormattingTriggerCharacters = MergeStrings(OnTypeFormattingTriggerCharacters, characters);
                }
                break;
            case "textDocument/rename":
                Rename = true;
                RenamePrepare |= Bool(options, "prepareProvider");
                break;
            case "textDocument/foldingRange":
                FoldingRange = true;
                break;
            case "textDocument/selectionRange":
                SelectionRange = true;
                break;
            case "textDocument/linkedEditingRange":
                LinkedEditingRange = true;
                break;
            case "textDocument/documentColor":
                Color = true;
                break;
            case "textDocument/inlayHint":
                InlayHint = true;
                InlayHintResolve |= Bool(options, "resolveProvider");
                break;
            case "textDocument/semanticTokens":
            case "textDocument/semanticTokens/full":
            case "textDocument/semanticTokens/range":
                if (TryGet(options, "legend", out var legend) && legend.ValueKind == JsonValueKind.Object)
                {
                    SemanticTokensLegend = (Strings(legend, "tokenTypes") ?? [], Strings(legend, "tokenModifiers") ?? []);
                }
                SemanticTokensRange |= Provider(options, "range", out _) || string.Equals(method, "textDocument/semanticTokens/range", StringComparison.Ordinal);
                if (Provider(options, "full", out var full))
                {
                    SemanticTokensFull = true;
                    SemanticTokensDelta |= Bool(full, "delta");
                }
                else if (string.Equals(method, "textDocument/semanticTokens/full", StringComparison.Ordinal))
                {
                    SemanticTokensFull = true;
                }
                break;
            case "textDocument/diagnostic":
                DiagnosticProvider = true;
                var diagIdentifier = String(options, "identifier");
                if (string.IsNullOrEmpty(diagIdentifier))
                {
                    diagIdentifier = null;
                }
                var interFile = Bool(options, "interFileDependencies");
                var workspaceDiag = Bool(options, "workspaceDiagnostics");
                DiagnosticInterFileDependencies |= interFile;
                DiagnosticWorkspaceDiagnostics |= workspaceDiag;
                diagnosticRegistrations.Add(new LspDiagnosticRegistration(
                    diagIdentifier,
                    interFile,
                    workspaceDiag,
                    ParseDocumentSelector(options)));
                break;
            case "workspace/executeCommand":
                ExecuteCommands = MergeStrings(ExecuteCommands, Strings(options, "commands")) ?? [];
                break;
            case "workspace/symbol":
                WorkspaceSymbol = true;
                WorkspaceSymbolResolve |= Bool(options, "resolveProvider");
                break;
            case "workspace/didChangeWatchedFiles":
                DidChangeWatchedFiles = true;
                break;
            case "textDocument/didSave":
                Save = true;
                SaveIncludeText |= Bool(options, "includeText");
                break;
            case "textDocument/didOpen":
            case "textDocument/didClose":
                OpenClose = true;
                break;
            case "textDocument/didChange":
                if (TryGet(options, "syncKind", out var syncKind) && syncKind.TryGetInt32(out var kind))
                {
                    SyncKind = (LspTextDocumentSyncKind)kind;
                }
                break;
        }
    }

    private static IReadOnlyList<string>? MergeStrings(IReadOnlyList<string>? existing, IReadOnlyList<string>? added)
    {
        if (added is null || added.Count == 0)
        {
            return existing;
        }
        if (existing is null || existing.Count == 0)
        {
            return added;
        }
        var merged = new List<string>(existing.Count + added.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in existing)
        {
            if (seen.Add(item))
            {
                merged.Add(item);
            }
        }
        foreach (var item in added)
        {
            if (seen.Add(item))
            {
                merged.Add(item);
            }
        }
        return merged;
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value))
        {
            return true;
        }
        value = default;
        return false;
    }

    // boolean | XxxOptions | XxxRegistrationOptions: true or an object announces the feature.
    private static bool Provider(JsonElement element, string name, out JsonElement options)
    {
        options = default;
        if (!TryGet(element, name, out var value))
        {
            return false;
        }
        switch (value.ValueKind)
        {
            case JsonValueKind.True:
                return true;
            case JsonValueKind.Object:
                options = value;
                return true;
            default:
                return false;
        }
    }

    private static bool Bool(JsonElement element, string name) => TryGet(element, name, out var value) && value.ValueKind == JsonValueKind.True;

    private static string? String(JsonElement element, string name) =>
        TryGet(element, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static IReadOnlyList<string>? Strings(JsonElement element, string name)
    {
        if (!TryGet(element, name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }
        var list = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                list.Add(item.GetString()!);
            }
        }
        return list;
    }

    private static IReadOnlyList<LspDocumentFilter>? ParseDocumentSelector(JsonElement options)
    {
        if (!TryGet(options, "documentSelector", out var selector) || selector.ValueKind != JsonValueKind.Array)
        {
            return null;
        }
        var filters = new List<LspDocumentFilter>();
        foreach (var item in selector.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var lang = item.GetString();
                if (!string.IsNullOrEmpty(lang))
                {
                    filters.Add(new LspDocumentFilter(lang, null, null));
                }
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                var lang = String(item, "language");
                var scheme = String(item, "scheme");
                var pattern = String(item, "pattern");
                if (!string.IsNullOrEmpty(lang) || !string.IsNullOrEmpty(scheme) || !string.IsNullOrEmpty(pattern))
                {
                    filters.Add(new LspDocumentFilter(lang, scheme, pattern));
                }
            }
        }
        return filters.Count == 0 ? null : filters;
    }

    private static bool MatchesDocumentSelector(IReadOnlyList<LspDocumentFilter> selector, string languageId, Uri documentUri)
    {
        foreach (var filter in selector)
        {
            if (MatchesDocumentFilter(filter, languageId, documentUri))
            {
                return true;
            }
        }
        return false;
    }

    private static bool MatchesDocumentFilter(LspDocumentFilter filter, string languageId, Uri documentUri)
    {
        if (!string.IsNullOrEmpty(filter.Language) && filter.Language != "*"
            && !string.Equals(filter.Language, languageId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        if (!string.IsNullOrEmpty(filter.Scheme) && filter.Scheme != "*"
            && (!documentUri.IsAbsoluteUri || !string.Equals(filter.Scheme, documentUri.Scheme, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }
        if (!string.IsNullOrEmpty(filter.Pattern))
        {
            return MatchesSimpleGlob(filter.Pattern, documentUri.IsAbsoluteUri ? documentUri.AbsolutePath : documentUri.OriginalString);
        }
        return true;
    }

    private static bool MatchesSimpleGlob(string pattern, string path)
    {
        if (pattern is "*" or "**" or "**/*")
        {
            return true;
        }
        // Match common LSP extension globs such as "**/*.cs", "*.py", "**/*.{razor,cshtml}".
        var effective = pattern;
        if (effective.StartsWith("**/", StringComparison.Ordinal))
        {
            effective = effective[3..];
        }
        if (effective.StartsWith("*.", StringComparison.Ordinal))
        {
            var extPart = effective[2..];
            if (extPart.StartsWith('{') && extPart.EndsWith('}') && extPart.Length > 2)
            {
                var options = extPart[1..^1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var ext in options)
                {
                    if (path.EndsWith("." + ext, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                return false;
            }
            if (!extPart.Contains('*') && !extPart.Contains('?') && !extPart.Contains('/'))
            {
                return path.EndsWith("." + extPart, StringComparison.OrdinalIgnoreCase);
            }
        }
        return true;
    }

    private sealed record DynamicRegistrationEntry(string Id, string Method, JsonElement RegisterOptions);
}
