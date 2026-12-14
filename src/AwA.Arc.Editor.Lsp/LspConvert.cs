// Conversions between the Language Server Protocol's structures and the engine's: positions (LSP: 0-based line and
// UTF-16 character; the engine: 1-based line and UTF-16 column), ranges, URIs, markup, diagnostics, edits and
// workspace edits. Written for this package; the mapping follows the specification and the shapes of the engine's
// languages.ts port. The feature results are in LspConvert.Features.cs.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Lsp.Protocol;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;

namespace AwA.Arc.Editor.Lsp;

internal static partial class LspConvert
{
    private static readonly LspJsonContext s_json = LspJsonContext.Default;

    /// <summary>JSON null (an immutable element of its own document).</summary>
    public static JsonElement NullElement { get; } = JsonDocument.Parse("null").RootElement.Clone();

    // ---- positions and ranges ----

    /// <summary>An LSP position (0-based) as an engine position (1-based); negative values clamp to the start.</summary>
    public static TextPosition ToPosition(Protocol.LspPosition position) =>
        new(Math.Max(0, position.Line) + 1, Math.Max(0, position.Character) + 1);

    public static TextRange ToRange(Protocol.LspRange range) => new(ToPosition(range.Start), ToPosition(range.End));

    public static Protocol.LspPosition FromPosition(TextPosition position) => new(position.LineNumber - 1, position.Column - 1);

    public static Protocol.LspRange FromRange(TextRange range) =>
        new(new Protocol.LspPosition(range.StartLineNumber - 1, range.StartColumn - 1), new Protocol.LspPosition(range.EndLineNumber - 1, range.EndColumn - 1));

    // ---- URIs ----

    /// <summary>The text a URI has in the protocol (percent-encoded, as <see cref="Uri.AbsoluteUri"/>).</summary>
    public static string FromUri(Uri uri) => uri.IsAbsoluteUri ? uri.AbsoluteUri : uri.OriginalString;

    /// <summary>A protocol URI; supports Roslyn / <c>csharp-ls</c> metadata schemes cleanly and falls back to relative without throwing.</summary>
    public static Uri ToUri(string uri) => LspMetadataUriHelper.CreateSafeUri(uri);

    /// <summary>
    /// The key two spellings of one document share: servers differ in what they percent-encode (a drive colon, a
    /// space) or whether they resolve symlinks (e.g. macOS <c>/var</c> vs <c>/private/var</c>, <c>/tmp</c> vs
    /// <c>/private/tmp</c>), so the key unescapes the URI, lowercases Windows drive letters, and normalizes Unix file
    /// symlink prefixes without throwing for nonexistent paths.
    /// </summary>
    public static string UriKey(string uri)
    {
        var text = Uri.UnescapeDataString(uri);
        if (text.StartsWith("file://localhost/", StringComparison.OrdinalIgnoreCase))
        {
            text = "file:///" + text["file://localhost/".Length..];
        }
        if (text.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
        {
            if (text.Length > 9 && text[9] == ':' && char.IsAsciiLetter(text[8]))
            {
                return "file:///" + char.ToLowerInvariant(text[8]) + text[9..];
            }
            var localPath = text["file://".Length..];
            return "file://" + NormalizeUnixFilePath(localPath);
        }
        return text;
    }

    public static string UriKey(Uri uri) => UriKey(FromUri(uri));

    private static string NormalizeUnixFilePath(string path)
    {
        if (string.IsNullOrEmpty(path) || path[0] != '/')
        {
            return path;
        }
        var normalized = NormalizeMacOsAliasPrefix(path);
        if (OperatingSystem.IsWindows())
        {
            return normalized;
        }
        var resolved = ResolveUnixSymlinkSegments(normalized);
        return NormalizeMacOsAliasPrefix(resolved);
    }

    private static string NormalizeMacOsAliasPrefix(string path)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return path;
        }
        if (string.Equals(path, "/var", StringComparison.Ordinal) || path.StartsWith("/var/", StringComparison.Ordinal))
        {
            return "/private" + path;
        }
        if (string.Equals(path, "/tmp", StringComparison.Ordinal) || path.StartsWith("/tmp/", StringComparison.Ordinal))
        {
            return "/private" + path;
        }
        if (string.Equals(path, "/etc", StringComparison.Ordinal) || path.StartsWith("/etc/", StringComparison.Ordinal))
        {
            return "/private" + path;
        }
        return path;
    }

    private static string ResolveUnixSymlinkSegments(string path)
    {
        try
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                return "/";
            }
            var current = string.Empty;
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (segment == ".")
                {
                    continue;
                }
                current = current.Length == 0 ? "/" + segment : current + "/" + segment;
                var isLast = i == segments.Length - 1;
                if (Directory.Exists(current))
                {
                    var target = new DirectoryInfo(current).ResolveLinkTarget(returnFinalTarget: true);
                    if (target is not null && !string.IsNullOrEmpty(target.FullName))
                    {
                        current = target.FullName.TrimEnd('/');
                    }
                    continue;
                }
                if (isLast && File.Exists(current))
                {
                    var target = new FileInfo(current).ResolveLinkTarget(returnFinalTarget: true);
                    if (target is not null && !string.IsNullOrEmpty(target.FullName))
                    {
                        current = target.FullName;
                    }
                    continue;
                }
                // Once a segment does not exist on disk, append the remaining segments verbatim without further syscalls.
                for (var j = i + 1; j < segments.Length; j++)
                {
                    if (segments[j] != ".")
                    {
                        current += "/" + segments[j];
                    }
                }
                break;
            }
            return current.Length == 0 ? "/" : current;
        }
        catch
        {
            return path;
        }
    }

    // ---- markup ----

    [GeneratedRegex(@"[\\`*_{}\[\]()#+\-!~]")]
    private static partial Regex MarkdownSyntax();

    /// <summary>Plain text shown as Markdown: the syntax characters escaped (upstream's escapeMarkdownSyntaxTokens).</summary>
    public static string EscapeMarkdown(string text) => MarkdownSyntax().Replace(text, @"\$&");

    /// <summary>MarkupContent, MarkedString or a list of MarkedString (hover contents) as Markdown strings.</summary>
    public static IReadOnlyList<MarkdownString> ToMarkdownStrings(LspHoverContents contents)
    {
        var list = new List<MarkdownString>();
        switch (contents)
        {
            case LspHoverItem[] items:
                foreach (var item in items)
                {
                    if (ToMarkdownString(item) is { } markdown)
                    {
                        list.Add(markdown);
                    }
                }
                break;
            case string text:
                if (text.Length > 0)
                {
                    list.Add(new MarkdownString(text));
                }
                break;
            case LspMarkupContent markup:
                if (ToMarkdownString(markup) is { } content)
                {
                    list.Add(content);
                }
                break;
            case LspMarkedStringObject marked:
                list.Add(ToMarkdownString(marked));
                break;
        }
        return list;
    }

    private static MarkdownString? ToMarkdownString(LspHoverItem item) => item switch
    {
        string text => text.Length == 0 ? null : new MarkdownString(text),
        LspMarkupContent markup => ToMarkdownString(markup),
        LspMarkedStringObject marked => ToMarkdownString(marked),
        _ => null,
    };

    private static MarkdownString? ToMarkdownString(LspMarkupContent markup)
    {
        if (string.IsNullOrEmpty(markup.Value))
        {
            return null;
        }
        return markup.Kind == "markdown"
            ? new MarkdownString(markup.Value)
            : new MarkdownString(EscapeMarkdown(markup.Value));
    }

    private static MarkdownString ToMarkdownString(LspMarkedStringObject marked) =>
        new("```" + marked.Language + "\n" + marked.Value + "\n```");

    /// <summary>string | MarkupContent (documentation): plain text stays a string, Markdown becomes a MarkdownString.</summary>
    public static StringOrMarkdown? ToDocumentation(LspStringOrMarkup? value) => value switch
    {
        string text => text,
        LspMarkupContent markup => markup.Kind == "markdown" ? new MarkdownString(markup.Value) : markup.Value,
        _ => null,
    };

    /// <summary>The engine's documentation in the protocol (for an active signature help sent back).</summary>
    public static LspStringOrMarkup? FromDocumentation(StringOrMarkdown? value) => value switch
    {
        { } doc => doc switch
        {
            string plain => plain,
            MarkdownString markdown => new LspMarkupContent("markdown", markdown.Value),
            _ => null,
        },
        null => null,
    };

    // ---- commands, edits ----

    public static LanguageCommand? ToCommand(Protocol.LspCommand? command)
    {
        if (command is null)
        {
            return null;
        }
        return new LanguageCommand(command.Command, command.Title)
        {
            Arguments = command.Arguments?.Select(static argument => (object?)argument).ToList(),
        };
    }

    public static Protocol.LspCommand FromCommand(LanguageCommand command) =>
        new(command.Title, command.Id)
        {
            Arguments = command.Arguments?.Select(static argument => argument is JsonElement element ? element : ToJsonElement(argument)).ToArray(),
        };

    public static LanguageClientCommand? ToPublicCommand(Protocol.LspCommand? command) =>
        command is null
            ? null
            : new LanguageClientCommand(command.Command, command.Title, command.Arguments is { Length: > 0 } args ? args.Select(static a => a.Clone()).ToArray() : null);

    public static LanguageClientCommand? ToPublicCommand(LanguageCommand? command) =>
        command is null
            ? null
            : new LanguageClientCommand(
                command.Id,
                command.Title,
                command.Arguments is { Count: > 0 } args
                    ? args.Select(static argument => argument is JsonElement element ? element.Clone() : ToJsonElement(argument)).ToArray()
                    : null);

    public static JsonElement ToJsonElement(object? value) => value switch
    {
        null => NullElement,
        JsonElement element => element.ValueKind == JsonValueKind.Undefined ? NullElement : element.Clone(),
        string s => JsonSerializer.SerializeToElement(s, s_json.String),
        bool b => JsonSerializer.SerializeToElement(b, s_json.Boolean),
        int i => JsonSerializer.SerializeToElement(i, s_json.Int32),
        long l => JsonSerializer.SerializeToElement((double)l, s_json.Double),
        double d => JsonSerializer.SerializeToElement(d, s_json.Double),
        float f => JsonSerializer.SerializeToElement((double)f, s_json.Double),
        _ => JsonSerializer.SerializeToElement(value.ToString() ?? string.Empty, s_json.String),
    };

    public static LanguageClientTextEdit ToPublicTextEdit(LspTextEdit edit)
    {
        var range = ToRange(edit.Range);
        return new LanguageClientTextEdit(range.StartLineNumber, range.StartColumn, range.EndLineNumber, range.EndColumn, edit.NewText);
    }

    public static Languages.TextEdit ToTextEdit(LspTextEdit edit) => new(ToRange(edit.Range), edit.NewText);

    public static IReadOnlyList<Languages.TextEdit> ToTextEdits(LspTextEdit[]? edits) =>
        edits is null ? [] : edits.Select(ToTextEdit).ToList();

    public static SingleEditOperation ToEditOperation(LspTextEdit edit) => new(ToRange(edit.Range), edit.NewText);

    // ---- diagnostics ----

    public static MarkerSeverity ToSeverity(int? severity) => severity switch
    {
        1 => MarkerSeverity.Error,
        2 => MarkerSeverity.Warning,
        3 => MarkerSeverity.Info,
        4 => MarkerSeverity.Hint,
        // The specification leaves a missing severity to the client; upstream's language client shows an error.
        _ => MarkerSeverity.Error,
    };

    public static MarkerData ToMarkerData(LspDiagnostic diagnostic)
    {
        var range = ToRange(diagnostic.Range);
        var code = diagnostic.Code switch
        {
            string text => text,
            long number => number.ToString(CultureInfo.InvariantCulture),
            _ => null,
        };
        List<MarkerTag>? tags = null;
        if (diagnostic.Tags is { Length: > 0 })
        {
            tags = new List<MarkerTag>();
            foreach (var tag in diagnostic.Tags)
            {
                if (tag is 1 or 2)
                {
                    tags.Add((MarkerTag)tag);
                }
            }
        }
        return new MarkerData
        {
            Severity = ToSeverity(diagnostic.Severity),
            Message = diagnostic.Message,
            Source = diagnostic.Source,
            Code = code,
            CodeTarget = diagnostic.CodeDescription?.Href is { } href && Uri.TryCreate(href, UriKind.Absolute, out var target) ? target : null,
            StartLineNumber = range.StartLineNumber,
            StartColumn = range.StartColumn,
            EndLineNumber = range.EndLineNumber,
            EndColumn = range.EndColumn,
            Tags = tags,
            RelatedInformation = diagnostic.RelatedInformation?.Select(static info =>
            {
                var infoRange = ToRange(info.Location.Range);
                return new RelatedInformation(ToUri(info.Location.Uri), info.Message, infoRange.StartLineNumber, infoRange.StartColumn, infoRange.EndLineNumber, infoRange.EndColumn);
            }).ToList(),
        };
    }

    public static LanguageClientDiagnostic ToPublicDiagnostic(MarkerData m)
    {
        var severity = m.Severity switch
        {
            MarkerSeverity.Error => LanguageClientDiagnosticSeverity.Error,
            MarkerSeverity.Warning => LanguageClientDiagnosticSeverity.Warning,
            MarkerSeverity.Info => LanguageClientDiagnosticSeverity.Information,
            _ => LanguageClientDiagnosticSeverity.Hint,
        };
        return new LanguageClientDiagnostic(
            m.StartLineNumber,
            m.StartColumn,
            m.EndLineNumber,
            m.EndColumn,
            severity,
            m.Message ?? string.Empty,
            m.Source,
            m.Code);
    }

    public static IReadOnlyList<LanguageClientDiagnostic> ToPublicDiagnostics(IReadOnlyList<LspPublishedDiagnostic> items)
    {
        if (items.Count == 0)
        {
            return [];
        }
        var result = new List<LanguageClientDiagnostic>(items.Count);
        foreach (var item in items)
        {
            result.Add(ToPublicDiagnostic(item.Marker));
        }
        return result;
    }

    // ---- workspace edits ----

    /// <summary>
    /// Converts a protocol <see cref="LspWorkspaceEdit"/> into the public reflection-free
    /// <see cref="LanguageClientWorkspaceEdit"/>, preserving document versions, multi-file edits, and resource operations.
    /// </summary>
    public static LanguageClientWorkspaceEdit ToPublicWorkspaceEdit(LspWorkspaceEdit? edit)
    {
        if (edit is null)
        {
            return new LanguageClientWorkspaceEdit([], []);
        }
        var docEdits = new List<LanguageClientDocumentTextEdits>();
        var resourceOps = new List<LanguageClientResourceOperation>();
        if (edit.DocumentChanges is { Length: > 0 } documentChanges)
        {
            foreach (var change in documentChanges)
            {
                switch (change)
                {
                    case LspTextDocumentEdit documentEdit:
                        var resource = ToUri(documentEdit.TextDocument.Uri);
                        var textEdits = new LanguageClientTextEdit[documentEdit.Edits.Length];
                        for (var i = 0; i < documentEdit.Edits.Length; i++)
                        {
                            textEdits[i] = ToPublicTextEdit(documentEdit.Edits[i]);
                        }
                        docEdits.Add(new LanguageClientDocumentTextEdits(resource, documentEdit.TextDocument.Version, textEdits));
                        break;
                    case LspResourceOperation operation:
                        switch (operation.Kind)
                        {
                            case "create":
                                resourceOps.Add(new LanguageClientResourceOperation(
                                    LanguageClientResourceOperationKind.Create,
                                    operation.Uri is { } createUri ? ToUri(createUri) : null,
                                    null,
                                    null));
                                break;
                            case "rename":
                                resourceOps.Add(new LanguageClientResourceOperation(
                                    LanguageClientResourceOperationKind.Rename,
                                    null,
                                    operation.OldUri is { } oldUri ? ToUri(oldUri) : null,
                                    operation.NewUri is { } newUri ? ToUri(newUri) : null));
                                break;
                            case "delete":
                                resourceOps.Add(new LanguageClientResourceOperation(
                                    LanguageClientResourceOperationKind.Delete,
                                    operation.Uri is { } deleteUri ? ToUri(deleteUri) : null,
                                    null,
                                    null));
                                break;
                        }
                        break;
                }
            }
            return new LanguageClientWorkspaceEdit(docEdits, resourceOps);
        }
        if (edit.Changes is not null)
        {
            foreach (var (uri, edits) in edit.Changes)
            {
                var resource = ToUri(uri);
                var textEdits = new LanguageClientTextEdit[edits.Length];
                for (var i = 0; i < edits.Length; i++)
                {
                    textEdits[i] = ToPublicTextEdit(edits[i]);
                }
                docEdits.Add(new LanguageClientDocumentTextEdits(resource, null, textEdits));
            }
        }
        return new LanguageClientWorkspaceEdit(docEdits, resourceOps);
    }

    /// <summary>Converts an internal engine <see cref="WorkspaceEdit"/> into <see cref="LanguageClientWorkspaceEdit"/>.</summary>
    public static LanguageClientWorkspaceEdit ToPublicWorkspaceEdit(WorkspaceEdit? edit)
    {
        if (edit is null || edit.Edits.Count == 0)
        {
            return new LanguageClientWorkspaceEdit([], []);
        }
        var docGroups = new List<(Uri Uri, int? Version, List<LanguageClientTextEdit> Edits)>();
        var resourceOps = new List<LanguageClientResourceOperation>();
        foreach (var entry in edit.Edits)
        {
            switch (entry)
            {
                case WorkspaceTextEdit te:
                    var key = UriKey(te.Resource);
                    List<LanguageClientTextEdit>? targetList = null;
                    foreach (var group in docGroups)
                    {
                        if (UriKey(group.Uri) == key && group.Version == te.VersionId)
                        {
                            targetList = group.Edits;
                            break;
                        }
                    }
                    if (targetList is null)
                    {
                        targetList = new List<LanguageClientTextEdit>();
                        docGroups.Add((te.Resource, te.VersionId, targetList));
                    }
                    var r = te.TextEdit.Range;
                    targetList.Add(new LanguageClientTextEdit(r.StartLineNumber, r.StartColumn, r.EndLineNumber, r.EndColumn, te.TextEdit.Text));
                    break;
                case WorkspaceFileEdit fe:
                    if (fe.OldResource is null && fe.NewResource is not null)
                    {
                        resourceOps.Add(new LanguageClientResourceOperation(LanguageClientResourceOperationKind.Create, fe.NewResource, null, null));
                    }
                    else if (fe.OldResource is not null && fe.NewResource is not null)
                    {
                        resourceOps.Add(new LanguageClientResourceOperation(LanguageClientResourceOperationKind.Rename, null, fe.OldResource, fe.NewResource));
                    }
                    else if (fe.OldResource is not null && fe.NewResource is null)
                    {
                        resourceOps.Add(new LanguageClientResourceOperation(LanguageClientResourceOperationKind.Delete, fe.OldResource, null, null));
                    }
                    break;
            }
        }
        var docEdits = new LanguageClientDocumentTextEdits[docGroups.Count];
        for (var i = 0; i < docGroups.Count; i++)
        {
            docEdits[i] = new LanguageClientDocumentTextEdits(docGroups[i].Uri, docGroups[i].Version, docGroups[i].Edits);
        }
        return new LanguageClientWorkspaceEdit(docEdits, resourceOps);
    }

    /// <summary>
    /// A protocol workspace edit as the engine's. The document changes (TextDocumentEdit | CreateFile | RenameFile |
    /// DeleteFile) win over the changes map, as the specification says.
    /// </summary>
    public static WorkspaceEdit ToWorkspaceEdit(LspWorkspaceEdit? edit)
    {
        var entries = new List<WorkspaceEditEntry>();
        if (edit is null)
        {
            return new WorkspaceEdit(entries);
        }
        if (edit.DocumentChanges is { Length: > 0 } documentChanges)
        {
            foreach (var change in documentChanges)
            {
                switch (change)
                {
                    case LspTextDocumentEdit documentEdit:
                        var resource = ToUri(documentEdit.TextDocument.Uri);
                        foreach (var textEdit in documentEdit.Edits)
                        {
                            entries.Add(new WorkspaceTextEdit(resource, ToTextEdit(textEdit)) { VersionId = documentEdit.TextDocument.Version });
                        }
                        break;
                    case LspResourceOperation operation:
                        var options = ToFileOptions(operation.Options);
                        switch (operation.Kind)
                        {
                            case "create":
                                entries.Add(new WorkspaceFileEdit(null, operation.Uri is { } createUri ? ToUri(createUri) : null) { Options = options });
                                break;
                            case "rename":
                                entries.Add(new WorkspaceFileEdit(
                                    operation.OldUri is { } oldUri ? ToUri(oldUri) : null,
                                    operation.NewUri is { } newUri ? ToUri(newUri) : null) { Options = options });
                                break;
                            case "delete":
                                entries.Add(new WorkspaceFileEdit(operation.Uri is { } deleteUri ? ToUri(deleteUri) : null, null) { Options = options });
                                break;
                        }
                        break;
                }
            }
            return new WorkspaceEdit(entries);
        }
        if (edit.Changes is not null)
        {
            foreach (var (uri, edits) in edit.Changes)
            {
                var resource = ToUri(uri);
                foreach (var textEdit in edits)
                {
                    entries.Add(new WorkspaceTextEdit(resource, ToTextEdit(textEdit)));
                }
            }
        }
        return new WorkspaceEdit(entries);
    }

    private static WorkspaceFileEditOptions? ToFileOptions(LspResourceOperationOptions? options) =>
        options is null
            ? null
            : new WorkspaceFileEditOptions
            {
                Overwrite = options.Overwrite,
                IgnoreIfExists = options.IgnoreIfExists,
                IgnoreIfNotExists = options.IgnoreIfNotExists,
                Recursive = options.Recursive,
            };

    // ---- JSON helpers ----

    public static bool GetBool(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    /// <summary>A result that is absent or JSON null.</summary>
    public static bool IsNull(JsonElement element) => element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null;

    /// <summary>Text with the line breaks the model uses (servers may send \r\n or \n).</summary>
    public static string NormalizeEol(string text, string eol)
    {
        if (text.IndexOf('\r') < 0 && eol == "\n")
        {
            return text;
        }
        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
                builder.Append(eol);
            }
            else if (c == '\n')
            {
                builder.Append(eol);
            }
            else
            {
                builder.Append(c);
            }
        }
        return builder.ToString();
    }
}
