// Reflection-free, AOT/trimming-safe public LSP DTOs for Roslyn Metadata-as-Source (csharp/metadata),
// Inlay Hints (textDocument/inlayHint), CodeLens (textDocument/codeLens + codeLens/resolve),
// Workspace Symbols (workspace/symbol), and metadata URI scheme location parsing.

using System.Text;
using System.Text.Json;

namespace AwA.Arc.Editor.Lsp;

/// <summary>A 0-based UTF-16 LSP document position.</summary>
public sealed record LspPosition(int Line, int Character);

/// <summary>A 0-based UTF-16 LSP document range.</summary>
public sealed record LspRange(LspPosition Start, LspPosition End);

/// <summary>An LSP command attached to a CodeLens or code action.</summary>
public sealed record LspCommand(
    string Title,
    string Command,
    IReadOnlyList<JsonElement>? Arguments = null);

/// <summary>
/// An LSP location (URI string + 0-based range) supporting standard <c>file://</c> as well as
/// Roslyn / <c>csharp-ls</c> metadata URI schemes (<c>csharp:/metadata/...</c>, <c>csharp-metadata:/...</c>,
/// <c>roslyn-source-generated:/...</c>).
/// </summary>
public sealed record LspLocation(string Uri, LspRange Range)
{
    /// <summary>Whether <see cref="Uri"/> uses a Roslyn or <c>csharp-ls</c> virtual metadata/source-generated URI scheme.</summary>
    public bool IsMetadataUri => LspMetadataUriHelper.IsMetadataScheme(Uri);

    /// <summary>
    /// Parses a single LSP <c>Location</c> (<c>{ uri, range }</c>) or <c>LocationLink</c>
    /// (<c>{ targetUri, targetRange, targetSelectionRange }</c>) without reflection.
    /// </summary>
    public static bool TryParse(JsonElement element, out LspLocation? location)
    {
        location = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        // LocationLink shape: targetUri + targetSelectionRange (or targetRange).
        if (element.TryGetProperty("targetUri", out var targetUriEl) && targetUriEl.ValueKind == JsonValueKind.String)
        {
            var targetUri = targetUriEl.GetString();
            if (string.IsNullOrWhiteSpace(targetUri))
            {
                return false;
            }

            if ((element.TryGetProperty("targetSelectionRange", out var selRangeEl) && LspModelJson.TryReadRange(selRangeEl, out var range)) ||
                (element.TryGetProperty("targetRange", out var targetRangeEl) && LspModelJson.TryReadRange(targetRangeEl, out range)))
            {
                location = new LspLocation(targetUri, range);
                return true;
            }

            return false;
        }

        // Standard Location shape: uri + range.
        if (element.TryGetProperty("uri", out var uriEl) && uriEl.ValueKind == JsonValueKind.String &&
            element.TryGetProperty("range", out var rangeEl) && LspModelJson.TryReadRange(rangeEl, out var stdRange))
        {
            var uri = uriEl.GetString();
            if (!string.IsNullOrWhiteSpace(uri))
            {
                location = new LspLocation(uri, stdRange);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Parses a <c>Location | Location[] | LocationLink | LocationLink[] | null</c> payload without reflection.
    /// </summary>
    public static IReadOnlyList<LspLocation> ParseLocations(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            return TryParse(element, out var single) && single is not null ? [single] : [];
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var list = new List<LspLocation>(element.GetArrayLength());
        foreach (var item in element.EnumerateArray())
        {
            if (TryParse(item, out var parsed) && parsed is not null)
            {
                list.Add(parsed);
            }
        }

        return list;
    }
}

/// <summary>Request DTO for Roslyn / <c>csharp-ls</c> custom <c>csharp/metadata</c> requests.</summary>
public sealed record RoslynMetadataRequest(string TextDocumentUri);

/// <summary>Response DTO returned by Roslyn / <c>csharp-ls</c> <c>csharp/metadata</c>.</summary>
public sealed record RoslynMetadataResponse(
    string ProjectName,
    string AssemblyName,
    string SymbolName,
    string Source);

/// <summary>An LSP inlay hint returned by <c>textDocument/inlayHint</c> (<c>Kind</c>: <c>1 = Type</c>, <c>2 = Parameter</c>).</summary>
public sealed record LspInlayHint(
    LspPosition Position,
    string Label,
    int? Kind,
    bool PaddingLeft,
    bool PaddingRight,
    string? Tooltip);

/// <summary>An LSP CodeLens returned by <c>textDocument/codeLens</c> or resolved by <c>codeLens/resolve</c>.</summary>
public sealed record LspCodeLens(
    LspRange Range,
    LspCommand? Command,
    string? RawDataJson);

/// <summary>
/// A workspace symbol returned by <c>workspace/symbol</c>, supporting both legacy <c>SymbolInformation</c>
/// (with full <c>location.range</c>) and LSP 3.17 <c>WorkspaceSymbol</c> (which may carry a URI-only location).
/// </summary>
public sealed record LspWorkspaceSymbol(
    string Name,
    int Kind,
    string Uri,
    LspRange? Range = null,
    string? ContainerName = null,
    string? RawDataJson = null)
{
    /// <summary>Full <see cref="LspLocation"/> when <see cref="Range"/> is present; null for URI-only LSP 3.17 symbols.</summary>
    public LspLocation? Location => Range is { } range ? new LspLocation(Uri, range) : null;
}

/// <summary>Helper predicates for Roslyn and <c>csharp-ls</c> virtual metadata / source-generated URI schemes.</summary>
public static class LspMetadataUriHelper
{
    public const string CSharpMetadataPrefix = "csharp:/metadata/";
    public const string CSharpMetadataDoubleSlashPrefix = "csharp://metadata/";
    public const string RoslynMetadataSchemePrefix = "csharp-metadata:";
    public const string RoslynSourceGeneratedSchemePrefix = "roslyn-source-generated:";

    /// <summary>
    /// Returns true when <paramref name="uri"/> uses a virtual Roslyn / <c>csharp-ls</c> metadata or
    /// source-generated document URI scheme (<c>csharp:/metadata/...</c>, <c>csharp-metadata:/...</c>,
    /// <c>roslyn-source-generated:/...</c>).
    /// </summary>
    public static bool IsMetadataScheme(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return false;
        }

        var trimmed = uri.Trim();
        return trimmed.StartsWith(CSharpMetadataPrefix, StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith(CSharpMetadataDoubleSlashPrefix, StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith(RoslynMetadataSchemePrefix, StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith(RoslynSourceGeneratedSchemePrefix, StringComparison.OrdinalIgnoreCase);
    }

    internal static Uri CreateSafeUri(string uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return new Uri(string.Empty, UriKind.Relative);
        }

        uri = UnescapeWindowsDriveColon(uri);

        if (Uri.TryCreate(uri, UriKind.Absolute, out var absolute))
        {
            return absolute;
        }

        if (IsMetadataScheme(uri))
        {
            var colonIndex = uri.IndexOf(':');
            if (colonIndex > 0)
            {
                var scheme = uri[..colonIndex];
                var rest = EscapeUnsafeUriCharacters(uri[(colonIndex + 1)..]);
                if (Uri.TryCreate(scheme + ":" + rest, UriKind.Absolute, out var escaped))
                {
                    return escaped;
                }
            }
        }

        if (Uri.TryCreate(uri, UriKind.RelativeOrAbsolute, out var fallback))
        {
            return fallback;
        }

        return new Uri(EscapeUnsafeUriCharacters(uri), UriKind.Relative);
    }

    private static string UnescapeWindowsDriveColon(string uri)
    {
        var prefixLen = 0;
        if (uri.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
        {
            prefixLen = "file:///".Length;
        }
        else if (uri.StartsWith("file://localhost/", StringComparison.OrdinalIgnoreCase))
        {
            prefixLen = "file://localhost/".Length;
        }

        if (prefixLen > 0
            && uri.Length >= prefixLen + 4
            && char.IsAsciiLetter(uri[prefixLen])
            && uri[prefixLen + 1] == '%'
            && uri[prefixLen + 2] == '3'
            && (uri[prefixLen + 3] == 'A' || uri[prefixLen + 3] == 'a')
            && (uri.Length == prefixLen + 4 || uri[prefixLen + 4] == '/'))
        {
            return string.Concat(uri.AsSpan(0, prefixLen + 1), ":", uri.AsSpan(prefixLen + 4));
        }

        return uri;
    }

    private static string EscapeUnsafeUriCharacters(string text)
    {
        var sb = new StringBuilder(text.Length + 16);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is ' ' or '<' or '>' or '"' or '`' or '{' or '}' or '|' or '^' or '[' or ']' or '\\' or '\r' or '\n' or '\t')
            {
                sb.Append('%');
                sb.Append(((int)c).ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}

/// <summary>Zero-reflection <see cref="JsonElement"/> / <see cref="Utf8JsonWriter"/> helpers for public LSP models.</summary>
internal static class LspModelJson
{
    public static void WritePosition(Utf8JsonWriter writer, LspPosition position)
    {
        writer.WriteStartObject();
        writer.WriteNumber("line", position.Line);
        writer.WriteNumber("character", position.Character);
        writer.WriteEndObject();
    }

    public static void WriteRange(Utf8JsonWriter writer, LspRange range)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("start");
        WritePosition(writer, range.Start);
        writer.WritePropertyName("end");
        WritePosition(writer, range.End);
        writer.WriteEndObject();
    }

    public static void WriteCommand(Utf8JsonWriter writer, LspCommand command)
    {
        writer.WriteStartObject();
        writer.WriteString("title", command.Title);
        writer.WriteString("command", command.Command);
        if (command.Arguments is { Count: > 0 } arguments)
        {
            writer.WriteStartArray("arguments");
            for (var i = 0; i < arguments.Count; i++)
            {
                var arg = arguments[i];
                if (arg.ValueKind == JsonValueKind.Undefined)
                {
                    writer.WriteNullValue();
                }
                else
                {
                    arg.WriteTo(writer);
                }
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    public static bool TryReadPosition(JsonElement element, out LspPosition position)
    {
        position = null!;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("line", out var lineEl) || !lineEl.TryGetInt32(out var line) ||
            !element.TryGetProperty("character", out var charEl) || !charEl.TryGetInt32(out var character))
        {
            return false;
        }

        position = new LspPosition(line, character);
        return true;
    }

    public static bool TryReadRange(JsonElement element, out LspRange range)
    {
        range = null!;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("start", out var startEl) || !TryReadPosition(startEl, out var start) ||
            !element.TryGetProperty("end", out var endEl) || !TryReadPosition(endEl, out var end))
        {
            return false;
        }

        range = new LspRange(start, end);
        return true;
    }

    public static LspCommand? ReadCommand(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var title = element.TryGetProperty("title", out var titleEl) && titleEl.ValueKind == JsonValueKind.String
            ? titleEl.GetString() ?? string.Empty
            : string.Empty;
        var commandId = element.TryGetProperty("command", out var cmdEl) && cmdEl.ValueKind == JsonValueKind.String
            ? cmdEl.GetString() ?? string.Empty
            : string.Empty;

        IReadOnlyList<JsonElement>? arguments = null;
        if (element.TryGetProperty("arguments", out var argsEl) && argsEl.ValueKind == JsonValueKind.Array)
        {
            var count = argsEl.GetArrayLength();
            if (count > 0)
            {
                var array = new JsonElement[count];
                var idx = 0;
                foreach (var item in argsEl.EnumerateArray())
                {
                    array[idx++] = item.Clone();
                }

                arguments = array;
            }
        }

        return new LspCommand(title, commandId, arguments);
    }

    public static string? ReadTooltip(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString();
        }

        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty("value", out var valueEl) &&
            valueEl.ValueKind == JsonValueKind.String)
        {
            return valueEl.GetString();
        }

        return null;
    }

    public static bool TryReadInlayHint(JsonElement element, out LspInlayHint? hint)
    {
        hint = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("position", out var posEl) || !TryReadPosition(posEl, out var position))
        {
            return false;
        }

        if (!element.TryGetProperty("label", out var labelEl))
        {
            return false;
        }

        string label;
        string? partTooltip = null;
        if (labelEl.ValueKind == JsonValueKind.String)
        {
            label = labelEl.GetString() ?? string.Empty;
        }
        else if (labelEl.ValueKind == JsonValueKind.Array)
        {
            var sb = new StringBuilder();
            foreach (var part in labelEl.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.Object)
                {
                    if (part.TryGetProperty("value", out var valueEl) && valueEl.ValueKind == JsonValueKind.String)
                    {
                        sb.Append(valueEl.GetString());
                    }

                    if (partTooltip is null && part.TryGetProperty("tooltip", out var partTipEl))
                    {
                        var tip = ReadTooltip(partTipEl);
                        if (!string.IsNullOrEmpty(tip))
                        {
                            partTooltip = tip;
                        }
                    }
                }
                else if (part.ValueKind == JsonValueKind.String)
                {
                    sb.Append(part.GetString());
                }
            }

            label = sb.ToString();
        }
        else
        {
            return false;
        }

        int? kind = element.TryGetProperty("kind", out var kindEl) && kindEl.ValueKind == JsonValueKind.Number && kindEl.TryGetInt32(out var kindVal)
            ? kindVal
            : null;
        var paddingLeft = element.TryGetProperty("paddingLeft", out var padLeftEl) && padLeftEl.ValueKind == JsonValueKind.True;
        var paddingRight = element.TryGetProperty("paddingRight", out var padRightEl) && padRightEl.ValueKind == JsonValueKind.True;
        var tooltip = element.TryGetProperty("tooltip", out var tipEl) ? ReadTooltip(tipEl) : null;
        tooltip ??= partTooltip;

        hint = new LspInlayHint(position, label, kind, paddingLeft, paddingRight, tooltip);
        return true;
    }

    public static bool TryReadCodeLens(JsonElement element, out LspCodeLens? lens)
    {
        lens = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("range", out var rangeEl) || !TryReadRange(rangeEl, out var range))
        {
            return false;
        }

        var command = element.TryGetProperty("command", out var cmdEl) ? ReadCommand(cmdEl) : null;
        string? rawDataJson = null;
        if (element.TryGetProperty("data", out var dataEl) &&
            dataEl.ValueKind is not JsonValueKind.Undefined and not JsonValueKind.Null)
        {
            rawDataJson = dataEl.GetRawText();
        }

        lens = new LspCodeLens(range, command, rawDataJson);
        return true;
    }

    public static bool TryReadWorkspaceSymbol(JsonElement element, out LspWorkspaceSymbol? symbol)
    {
        symbol = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("name", out var nameEl) || nameEl.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var name = nameEl.GetString() ?? string.Empty;
        var kind = element.TryGetProperty("kind", out var kindEl) && kindEl.ValueKind == JsonValueKind.Number && kindEl.TryGetInt32(out var kindVal)
            ? kindVal
            : 0;
        var containerName = element.TryGetProperty("containerName", out var containerEl) && containerEl.ValueKind == JsonValueKind.String
            ? containerEl.GetString()
            : null;

        if (!element.TryGetProperty("location", out var locationEl) || locationEl.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!locationEl.TryGetProperty("uri", out var uriEl) || uriEl.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var uri = uriEl.GetString();
        if (string.IsNullOrWhiteSpace(uri))
        {
            return false;
        }

        LspRange? range = locationEl.TryGetProperty("range", out var rangeEl) && TryReadRange(rangeEl, out var parsedRange)
            ? parsedRange
            : null;

        string? rawDataJson = null;
        if (element.TryGetProperty("data", out var dataEl) &&
            dataEl.ValueKind is not JsonValueKind.Undefined and not JsonValueKind.Null)
        {
            rawDataJson = dataEl.GetRawText();
        }

        symbol = new LspWorkspaceSymbol(name, kind, uri, range, containerName, rawDataJson);
        return true;
    }

    public static RoslynMetadataResponse? ReadRoslynMetadataResponse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var source = ReadOptionalString(element, "source")
            ?? ReadOptionalString(element, "Source")
            ?? ReadOptionalString(element, "text");
        if (source is null)
        {
            return null;
        }

        var projectName = ReadOptionalString(element, "projectName")
            ?? ReadOptionalString(element, "ProjectName")
            ?? string.Empty;
        var assemblyName = ReadOptionalString(element, "assemblyName")
            ?? ReadOptionalString(element, "AssemblyName")
            ?? string.Empty;
        var symbolName = ReadOptionalString(element, "symbolName")
            ?? ReadOptionalString(element, "SymbolName")
            ?? string.Empty;

        return new RoslynMetadataResponse(projectName, assemblyName, symbolName, source);
    }

    private static string? ReadOptionalString(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString()
            : null;
}
