using AwA.Arc.Editor;
using AwA.Arc.Editor.Platform.Markers;

namespace AwA.Arc;

/// <summary>Public diagnostic severity level mapped directly to the editor's internal <see cref="MarkerSeverity"/>.</summary>
[Flags]
public enum CodeEditorDiagnosticSeverity
{
    Hint = 1,
    Info = 2,
    Warning = 4,
    Error = 8,
}

/// <summary>Public diagnostic rendering tag mapped directly to the editor's internal <see cref="MarkerTag"/>.</summary>
public enum CodeEditorDiagnosticTag
{
    Unnecessary = 1,
    Deprecated = 2,
}

/// <summary>
/// Public, reflection-free diagnostic descriptor rendered as squiggles, overview ruler bands,
/// minimap indicators, and hover messages via the editor's existing <see cref="MarkerService"/>.
/// </summary>
public sealed record CodeEditorDiagnostic(
    TextRange Range,
    string Message,
    CodeEditorDiagnosticSeverity Severity = CodeEditorDiagnosticSeverity.Error,
    string? Code = null,
    string? Source = null,
    IReadOnlyList<CodeEditorDiagnosticTag>? Tags = null);

internal static class CodeEditorDiagnosticsHelper
{
    public const string DefaultOwner = "diagnostics";

    public static void SetDiagnostics(
        MarkerService markerService,
        Uri resource,
        IReadOnlyList<CodeEditorDiagnostic>? diagnostics,
        string owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (diagnostics is null || diagnostics.Count == 0)
        {
            markerService.ChangeOne(owner, resource, []);
            return;
        }

        var markers = new List<MarkerData>(diagnostics.Count);
        for (int i = 0; i < diagnostics.Count; i++)
        {
            var d = diagnostics[i];
            if (string.IsNullOrEmpty(d.Message))
            {
                continue;
            }

            MarkerTag[]? tags = null;
            if (d.Tags is { Count: > 0 } srcTags)
            {
                tags = new MarkerTag[srcTags.Count];
                for (int t = 0; t < srcTags.Count; t++)
                {
                    tags[t] = (MarkerTag)(int)srcTags[t];
                }
            }

            markers.Add(new MarkerData
            {
                StartLineNumber = Math.Max(1, d.Range.StartLineNumber),
                StartColumn = Math.Max(1, d.Range.StartColumn),
                EndLineNumber = Math.Max(1, d.Range.EndLineNumber),
                EndColumn = Math.Max(1, d.Range.EndColumn),
                Message = d.Message,
                Severity = (MarkerSeverity)(int)d.Severity,
                Code = d.Code,
                Source = d.Source,
                Tags = tags,
            });
        }

        markerService.ChangeOne(owner, resource, markers);
    }

    public static void ClearDiagnostics(MarkerService markerService, Uri resource, string? owner)
    {
        if (!string.IsNullOrWhiteSpace(owner))
        {
            markerService.ChangeOne(owner, resource, []);
            return;
        }

        var existing = markerService.Read(new MarkerReadOptions { Resource = resource });
        if (existing.Count == 0)
        {
            return;
        }

        var owners = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < existing.Count; i++)
        {
            owners.Add(existing[i].Owner);
        }
        foreach (var o in owners)
        {
            markerService.ChangeOne(o, resource, []);
        }
    }

    public static IReadOnlyList<CodeEditorDiagnostic> GetDiagnostics(MarkerService markerService, Uri resource, string? owner)
    {
        var markers = markerService.Read(new MarkerReadOptions
        {
            Resource = resource,
            Owner = string.IsNullOrWhiteSpace(owner) ? null : owner,
        });
        if (markers.Count == 0)
        {
            return Array.Empty<CodeEditorDiagnostic>();
        }

        var list = new List<CodeEditorDiagnostic>(markers.Count);
        for (int i = 0; i < markers.Count; i++)
        {
            var m = markers[i];
            CodeEditorDiagnosticTag[]? tags = null;
            if (m.Tags is { Count: > 0 } srcTags)
            {
                tags = new CodeEditorDiagnosticTag[srcTags.Count];
                for (int t = 0; t < srcTags.Count; t++)
                {
                    tags[t] = (CodeEditorDiagnosticTag)(int)srcTags[t];
                }
            }

            list.Add(new CodeEditorDiagnostic(
                new TextRange(m.StartLineNumber, m.StartColumn, m.EndLineNumber, m.EndColumn),
                m.Message,
                (CodeEditorDiagnosticSeverity)(int)m.Severity,
                m.Code,
                m.Source,
                tags));
        }

        return list;
    }
}

public sealed partial class EditorDocument
{
    /// <summary>Default owner identifier used by <see cref="SetDiagnostics"/> and <see cref="ClearDiagnostics"/>.</summary>
    public const string DefaultDiagnosticsOwner = CodeEditorDiagnosticsHelper.DefaultOwner;

    /// <summary>
    /// Replaces diagnostics for <paramref name="owner"/> on this document using the underlying <see cref="MarkerService"/>.
    /// Passing <c>null</c> or an empty list clears that owner's diagnostics.
    /// </summary>
    public void SetDiagnostics(IReadOnlyList<CodeEditorDiagnostic>? diagnostics, string owner = DefaultDiagnosticsOwner)
    {
        EnsureOpen();
        CodeEditorDiagnosticsHelper.SetDiagnostics(Markers, Resource, diagnostics, owner);
    }

    /// <summary>Clears diagnostics for <paramref name="owner"/>, or all owners on this document when <c>null</c>.</summary>
    public void ClearDiagnostics(string? owner = null)
    {
        EnsureOpen();
        CodeEditorDiagnosticsHelper.ClearDiagnostics(Markers, Resource, owner);
    }

    /// <summary>Returns active diagnostics on this document (optionally filtered by <paramref name="owner"/>).</summary>
    public IReadOnlyList<CodeEditorDiagnostic> GetDiagnostics(string? owner = null)
    {
        EnsureOpen();
        return CodeEditorDiagnosticsHelper.GetDiagnostics(Markers, Resource, owner);
    }
}

public sealed partial class CodeEditor
{
    /// <summary>Default owner identifier used by <see cref="SetDiagnostics"/> and <see cref="ClearDiagnostics"/>.</summary>
    public const string DefaultDiagnosticsOwner = CodeEditorDiagnosticsHelper.DefaultOwner;

    /// <summary>
    /// Replaces diagnostics for <paramref name="owner"/> on this editor's active document (or standalone model)
    /// using the existing <see cref="MarkerService"/>.
    /// </summary>
    public void SetDiagnostics(IReadOnlyList<CodeEditorDiagnostic>? diagnostics, string owner = DefaultDiagnosticsOwner)
    {
        if (Document is not null)
        {
            Document.SetDiagnostics(diagnostics, owner);
            return;
        }
        CodeEditorDiagnosticsHelper.SetDiagnostics(MarkerService, Model.Uri, diagnostics, owner);
    }

    /// <summary>Clears diagnostics for <paramref name="owner"/>, or all owners when <c>null</c>.</summary>
    public void ClearDiagnostics(string? owner = null)
    {
        if (Document is not null)
        {
            Document.ClearDiagnostics(owner);
            return;
        }
        CodeEditorDiagnosticsHelper.ClearDiagnostics(MarkerService, Model.Uri, owner);
    }

    /// <summary>Returns active diagnostics for this editor (optionally filtered by <paramref name="owner"/>).</summary>
    public IReadOnlyList<CodeEditorDiagnostic> GetDiagnostics(string? owner = null)
    {
        if (Document is not null)
        {
            return Document.GetDiagnostics(owner);
        }
        return CodeEditorDiagnosticsHelper.GetDiagnostics(MarkerService, Model.Uri, owner);
    }
}
