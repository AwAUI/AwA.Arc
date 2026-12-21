using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AwA.Arc.RichTextEditor;

/// <summary>Serializable DTO representing a complete <see cref="RichTextDocument"/>.</summary>
public sealed class RichTextDocumentDto
{
    public const string CurrentFormat = "awa-arc-richtext";
    public const int CurrentVersion = 1;

    public string Format { get; set; } = CurrentFormat;
    public int Version { get; set; } = CurrentVersion;
    public List<RichTextBlockDto> Blocks { get; set; } = new();
}

/// <summary>Serializable DTO representing a single <see cref="RichTextBlock"/>.</summary>
public sealed class RichTextBlockDto
{
    public string? Id { get; set; }
    public RichTextBlockKind Kind { get; set; } = RichTextBlockKind.Paragraph;
    public List<RichTextRunDto>? Runs { get; set; }
    public string? Language { get; set; }
    public bool? IsChecked { get; set; }
    public int? IndentLevel { get; set; }
    public RichTextAlignment? Alignment { get; set; }
    public List<RichTextTableRowDto>? TableRows { get; set; }
    public string? ImageSrc { get; set; }
    public string? ImageAlt { get; set; }
}

/// <summary>Serializable DTO representing a single <see cref="RichTextRun"/>.</summary>
public sealed class RichTextRunDto
{
    public string Text { get; set; } = string.Empty;
    public RichTextMarks? Marks { get; set; }
    public string? LinkUrl { get; set; }
    public string? TextColor { get; set; }
    public string? BackgroundColor { get; set; }
}

/// <summary>Serializable DTO representing a single <see cref="RichTextTableRow"/>.</summary>
public sealed class RichTextTableRowDto
{
    public bool IsHeader { get; set; }
    public List<RichTextTableCellDto> Cells { get; set; } = new();
}

/// <summary>Serializable DTO representing a single <see cref="RichTextTableCell"/>.</summary>
public sealed class RichTextTableCellDto
{
    public List<RichTextRunDto>? Runs { get; set; }
    public bool IsHeader { get; set; }
    public RichTextAlignment? Alignment { get; set; }
}

/// <summary>
/// Source-generated, 100% NativeAOT and trimming-safe JSON serialization context for <c>AwA.Arc.RichTextEditor</c>.
/// </summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false)]
[JsonSerializable(typeof(RichTextDocumentDto))]
[JsonSerializable(typeof(RichTextBlockDto))]
[JsonSerializable(typeof(RichTextRunDto))]
[JsonSerializable(typeof(RichTextTableRowDto))]
[JsonSerializable(typeof(RichTextTableCellDto))]
[JsonSerializable(typeof(List<RichTextBlockDto>))]
[JsonSerializable(typeof(List<RichTextRunDto>))]
[JsonSerializable(typeof(List<RichTextTableRowDto>))]
[JsonSerializable(typeof(List<RichTextTableCellDto>))]
public sealed partial class RichTextJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(RichTextDocumentDto))]
internal sealed partial class RichTextIndentedJsonContext : JsonSerializerContext;

/// <summary>
/// AOT-safe bidirectional JSON converter for <see cref="RichTextDocument"/> backed by the source-generated
/// <see cref="RichTextJsonContext"/>. Round-trips documents, blocks, runs, marks, lists, links, images,
/// tables, code blocks, indentation, and alignment with zero runtime reflection.
/// </summary>
public static class RichTextJsonConverter
{
    /// <summary>Serializes <paramref name="document"/> to JSON using <see cref="RichTextJsonContext"/>.</summary>
    public static string ToJson(RichTextDocument document, bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        var dto = ToDto(document);
        return indented
            ? JsonSerializer.Serialize(dto, RichTextIndentedJsonContext.Default.RichTextDocumentDto)
            : JsonSerializer.Serialize(dto, RichTextJsonContext.Default.RichTextDocumentDto);
    }

    /// <summary>Deserializes a <see cref="RichTextDocument"/> from JSON, throwing <see cref="FormatException"/> on invalid input.</summary>
    public static RichTextDocument FromJson(string json)
    {
        if (!TryFromJson(json, out var doc, out var error) || doc is null)
        {
            throw new FormatException(error ?? "Invalid rich text document JSON.");
        }
        return doc;
    }

    /// <summary>Attempts to deserialize a <see cref="RichTextDocument"/> from JSON without throwing.</summary>
    public static bool TryFromJson(string? json, [NotNullWhen(true)] out RichTextDocument? document, out string? error)
    {
        document = null;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Rich text document JSON is empty.";
            return false;
        }

        RichTextDocumentDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize(json, RichTextJsonContext.Default.RichTextDocumentDto);
        }
        catch (JsonException ex)
        {
            error = "Invalid rich text document JSON: " + ex.Message;
            return false;
        }

        if (dto is null)
        {
            error = "Rich text document JSON deserialized to null.";
            return false;
        }

        if (!string.IsNullOrEmpty(dto.Format) && !string.Equals(dto.Format, RichTextDocumentDto.CurrentFormat, StringComparison.Ordinal))
        {
            error = $"Unsupported rich text document format '{dto.Format}'. Expected '{RichTextDocumentDto.CurrentFormat}'.";
            return false;
        }

        if (dto.Version < 1 || dto.Version > RichTextDocumentDto.CurrentVersion)
        {
            error = $"Unsupported rich text document version {dto.Version}. Supported version: 1..{RichTextDocumentDto.CurrentVersion}.";
            return false;
        }

        document = FromDto(dto);
        return true;
    }

    /// <summary>Converts a <see cref="RichTextDocument"/> into its serializable DTO representation.</summary>
    public static RichTextDocumentDto ToDto(RichTextDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var blocks = new List<RichTextBlockDto>(document.Blocks.Length);
        for (int i = 0; i < document.Blocks.Length; i++)
        {
            blocks.Add(BlockToDto(document.Blocks[i]));
        }
        return new RichTextDocumentDto
        {
            Format = RichTextDocumentDto.CurrentFormat,
            Version = RichTextDocumentDto.CurrentVersion,
            Blocks = blocks,
        };
    }

    /// <summary>Reconstructs a <see cref="RichTextDocument"/> from its DTO representation.</summary>
    public static RichTextDocument FromDto(RichTextDocumentDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.Blocks is null || dto.Blocks.Count == 0)
        {
            return new RichTextDocument([RichTextBlock.EmptyParagraph()]);
        }
        var blocks = new List<RichTextBlock>(dto.Blocks.Count);
        for (int i = 0; i < dto.Blocks.Count; i++)
        {
            if (dto.Blocks[i] is { } b)
            {
                blocks.Add(BlockFromDto(b));
            }
        }
        return new RichTextDocument(blocks);
    }

    private static RichTextBlockDto BlockToDto(RichTextBlock block)
    {
        List<RichTextRunDto>? runs = null;
        if (!block.Runs.IsDefaultOrEmpty)
        {
            runs = RunsToDto(block.Runs);
        }

        List<RichTextTableRowDto>? tableRows = null;
        if (!block.TableRows.IsDefaultOrEmpty)
        {
            tableRows = new List<RichTextTableRowDto>(block.TableRows.Length);
            for (int r = 0; r < block.TableRows.Length; r++)
            {
                var row = block.TableRows[r];
                var cells = new List<RichTextTableCellDto>(row.Cells.Length);
                for (int c = 0; c < row.Cells.Length; c++)
                {
                    var cell = row.Cells[c];
                    cells.Add(new RichTextTableCellDto
                    {
                        Runs = cell.Runs.IsDefaultOrEmpty ? null : RunsToDto(cell.Runs),
                        IsHeader = cell.IsHeader,
                        Alignment = cell.Alignment == RichTextAlignment.Start ? null : cell.Alignment,
                    });
                }
                tableRows.Add(new RichTextTableRowDto
                {
                    IsHeader = row.IsHeader,
                    Cells = cells,
                });
            }
        }

        return new RichTextBlockDto
        {
            Id = block.Id,
            Kind = block.Kind,
            Runs = runs,
            Language = block.Language,
            IsChecked = block.Kind == RichTextBlockKind.TaskListItem ? block.IsChecked : null,
            IndentLevel = block.IndentLevel > 0 ? block.IndentLevel : null,
            Alignment = block.Alignment == RichTextAlignment.Start ? null : block.Alignment,
            TableRows = tableRows,
            ImageSrc = block.ImageSrc,
            ImageAlt = block.ImageAlt,
        };
    }

    private static RichTextBlock BlockFromDto(RichTextBlockDto dto)
    {
        List<RichTextRun>? runs = RunsFromDto(dto.Runs);

        List<RichTextTableRow>? rows = null;
        if (dto.TableRows is { Count: > 0 })
        {
            rows = new List<RichTextTableRow>(dto.TableRows.Count);
            for (int r = 0; r < dto.TableRows.Count; r++)
            {
                var rowDto = dto.TableRows[r];
                var cells = new List<RichTextTableCell>(rowDto.Cells?.Count ?? 0);
                if (rowDto.Cells is not null)
                {
                    for (int c = 0; c < rowDto.Cells.Count; c++)
                    {
                        var cellDto = rowDto.Cells[c];
                        var cellRuns = RunsFromDto(cellDto.Runs);
                        cells.Add(new RichTextTableCell(
                            cellRuns is null ? System.Collections.Immutable.ImmutableArray<RichTextRun>.Empty : [.. cellRuns],
                            cellDto.IsHeader || rowDto.IsHeader,
                            cellDto.Alignment ?? RichTextAlignment.Start));
                    }
                }
                rows.Add(new RichTextTableRow([.. cells], rowDto.IsHeader));
            }
        }

        return new RichTextBlock(
            kind: dto.Kind,
            runs: runs,
            id: dto.Id,
            language: dto.Language,
            isChecked: dto.IsChecked == true,
            indentLevel: dto.IndentLevel ?? 0,
            alignment: dto.Alignment ?? RichTextAlignment.Start,
            tableRows: rows,
            imageSrc: dto.ImageSrc,
            imageAlt: dto.ImageAlt);
    }

    private static List<RichTextRunDto> RunsToDto(System.Collections.Immutable.ImmutableArray<RichTextRun> runs)
    {
        var list = new List<RichTextRunDto>(runs.Length);
        for (int i = 0; i < runs.Length; i++)
        {
            var r = runs[i];
            list.Add(new RichTextRunDto
            {
                Text = r.Text,
                Marks = r.Marks == RichTextMarks.None ? null : r.Marks,
                LinkUrl = r.LinkUrl,
                TextColor = r.TextColor,
                BackgroundColor = r.BackgroundColor,
            });
        }
        return list;
    }

    private static List<RichTextRun>? RunsFromDto(List<RichTextRunDto>? runs)
    {
        if (runs is not { Count: > 0 })
        {
            return null;
        }
        var list = new List<RichTextRun>(runs.Count);
        for (int i = 0; i < runs.Count; i++)
        {
            var r = runs[i];
            if (r is null || string.IsNullOrEmpty(r.Text)) continue;
            list.Add(new RichTextRun(
                Text: r.Text,
                Marks: r.Marks ?? RichTextMarks.None,
                LinkUrl: r.LinkUrl,
                TextColor: r.TextColor,
                BackgroundColor: r.BackgroundColor));
        }
        return list;
    }
}
