using System;
using System.Collections.Generic;
using System.IO;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Upload lifecycle state for an <see cref="AttachmentItem"/>.</summary>
public enum AttachmentStatus
{
    Pending,
    Uploading,
    Uploaded,
    Failed,
    Canceled,
}

/// <summary>Presentation layout mode for <see cref="AttachmentPanel"/>.</summary>
public enum AttachmentViewMode
{
    List,
    Thumbnail,
}

/// <summary>Immutable descriptor representing one attachment inside <see cref="AttachmentPanel"/>.</summary>
public sealed record AttachmentItem(
    string Id,
    string Name,
    long SizeBytes,
    string? ContentType = null,
    string? Category = null,
    AttachmentStatus Status = AttachmentStatus.Uploaded,
    double Progress = 100.0,
    string? ErrorMessage = null,
    string? Url = null,
    string? UploadedAt = null,
    Bitmap? Thumbnail = null,
    string? PreviewText = null,
    Node? PreviewNode = null)
{
    /// <summary>Creates an <see cref="AttachmentItem"/> from a <see cref="DroppedFileInfo"/>.</summary>
    public static AttachmentItem FromDroppedFile(DroppedFileInfo file, string? id = null, string? category = null, AttachmentStatus status = AttachmentStatus.Pending)
    {
        ArgumentNullException.ThrowIfNull(file);
        string resolvedId = string.IsNullOrWhiteSpace(id) ? ArcParts.NextId("att") : id!;
        string resolvedCategory = !string.IsNullOrWhiteSpace(category)
            ? category!
            : AttachmentPanelHelpers.InferCategory(file.Name, file.ContentType);
        return new AttachmentItem(
            Id: resolvedId,
            Name: file.Name,
            SizeBytes: file.SizeBytes,
            ContentType: file.ContentType,
            Category: resolvedCategory,
            Status: status,
            Progress: status == AttachmentStatus.Uploaded ? 100.0 : 0.0);
    }

    /// <summary>Effective display category for grouping and filtering.</summary>
    public string ResolvedCategory => !string.IsNullOrWhiteSpace(Category)
        ? Category!
        : AttachmentPanelHelpers.InferCategory(Name, ContentType);

    /// <summary>True when the attachment exposes inline preview content.</summary>
    public bool HasInlinePreview => PreviewNode is not null || Thumbnail is { IsDisposed: false } || !string.IsNullOrEmpty(PreviewText);
}

/// <summary>Shared pure helpers for <see cref="AttachmentPanel"/> (category inference, icons, MIME guessing).</summary>
internal static class AttachmentPanelHelpers
{
    public static string InferCategory(string fileName, string? contentType)
    {
        string mime = contentType?.Trim().ToLowerInvariant() ?? "";
        if (mime.StartsWith("image/", StringComparison.Ordinal)) return "Images";
        if (mime.StartsWith("video/", StringComparison.Ordinal) || mime.StartsWith("audio/", StringComparison.Ordinal)) return "Media";
        if (mime.Contains("pdf", StringComparison.Ordinal)
            || mime.Contains("word", StringComparison.Ordinal)
            || mime.Contains("text/", StringComparison.Ordinal)) return "Documents";
        if (mime.Contains("spreadsheet", StringComparison.Ordinal)
            || mime.Contains("excel", StringComparison.Ordinal)
            || mime.Contains("csv", StringComparison.Ordinal)) return "Spreadsheets";
        if (mime.Contains("zip", StringComparison.Ordinal)
            || mime.Contains("tar", StringComparison.Ordinal)
            || mime.Contains("gzip", StringComparison.Ordinal)
            || mime.Contains("archive", StringComparison.Ordinal)) return "Archives";
        if (mime.Contains("json", StringComparison.Ordinal)
            || mime.Contains("xml", StringComparison.Ordinal)
            || mime.Contains("javascript", StringComparison.Ordinal)) return "Code";

        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg" or ".bmp" or ".heic" => "Images",
            ".mp4" or ".mov" or ".webm" or ".mp3" or ".wav" or ".flac" => "Media",
            ".pdf" or ".doc" or ".docx" or ".txt" or ".md" or ".rtf" => "Documents",
            ".xls" or ".xlsx" or ".csv" or ".tsv" => "Spreadsheets",
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "Archives",
            ".cs" or ".ts" or ".tsx" or ".js" or ".json" or ".xml" or ".yaml" or ".yml" => "Code",
            _ => "Other",
        };
    }

    public static string? GuessContentType(string fileName)
    {
        string ext = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(ext)) return null;
        return ext.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".json" => "application/json",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            ".csv" => "text/csv",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".zip" => "application/zip",
            ".mp4" => "video/mp4",
            ".mp3" => "audio/mpeg",
            _ => null,
        };
    }

    public static SvgDocument IconFor(AttachmentItem item) => item.ResolvedCategory switch
    {
        "Images" => ArcIcons.FileImage,
        "Media" => ArcIcons.FilePlay,
        "Documents" => ArcIcons.FileText,
        "Spreadsheets" => ArcIcons.FileSpreadsheet,
        "Archives" => ArcIcons.FileArchive,
        "Code" => ArcIcons.FileCode,
        _ => ArcIcons.File,
    };

    public static string StatusLabel(AttachmentStatus status) => status switch
    {
        AttachmentStatus.Pending => "Pending",
        AttachmentStatus.Uploading => "Uploading",
        AttachmentStatus.Uploaded => "Uploaded",
        AttachmentStatus.Failed => "Failed",
        AttachmentStatus.Canceled => "Canceled",
        _ => "Unknown",
    };

    public static bool PassesCategoryFilter(AttachmentItem item, string filter)
        => string.IsNullOrEmpty(filter)
            || string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.ResolvedCategory, filter, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> CollectCategories(IReadOnlyList<AttachmentItem> items, IReadOnlyList<string>? explicitCategories)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        if (explicitCategories is { Count: > 0 })
        {
            for (int i = 0; i < explicitCategories.Count; i++)
            {
                string c = explicitCategories[i];
                if (!string.IsNullOrWhiteSpace(c) && seen.Add(c))
                {
                    result.Add(c);
                }
            }
        }
        for (int i = 0; i < items.Count; i++)
        {
            string c = items[i].ResolvedCategory;
            if (!string.IsNullOrWhiteSpace(c) && seen.Add(c))
            {
                result.Add(c);
            }
        }
        return result;
    }
}
