using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;

namespace AwA.Arc.Pro;

/// <summary>Result committed by <see cref="AvatarUpload"/> after framing and zooming.</summary>
public sealed record AvatarUploadCrop(
    string Label,
    double Zoom,
    double OffsetX,
    double OffsetY,
    int PresetIndex);

/// <summary>Lifecycle state of an <see cref="AvatarUpload"/> control, matching official <c>TKCode.Arc</c>.</summary>
public enum AvatarUploadState
{
    /// <summary>No picture: the field invites a pick, drop, or sample selection.</summary>
    Empty,

    /// <summary>A picture is currently being framed inside the circular cropper.</summary>
    Editing,

    /// <summary>The framed picture is uploading with a radial progress ring.</summary>
    Uploading,

    /// <summary>The field displays its committed avatar picture.</summary>
    Done,

    /// <summary>The upload failed; the previous picture is preserved on cancel and retry is offered.</summary>
    Failed,
}

/// <summary>Reason an <see cref="AvatarUpload"/> refused a file.</summary>
public enum AvatarUploadRejection
{
    /// <summary>The file is not an accepted image format (checked by magic bytes before extension).</summary>
    Type,

    /// <summary>The file exceeds <see cref="AvatarUpload.MaxFileSize"/>.</summary>
    Size,

    /// <summary>The file could not be decoded or read as an image.</summary>
    Unreadable,
}

/// <summary>Encoded output format for a framed picture saved by <see cref="AvatarUpload"/>.</summary>
public enum AvatarImageFormat
{
    /// <summary>PNG inputs (and unknown inputs) stay PNG; other inputs save as JPEG.</summary>
    Auto,

    /// <summary>Always PNG, preserving alpha transparency.</summary>
    Png,

    /// <summary>Always JPEG at <see cref="AvatarUpload.JpegQuality"/>.</summary>
    Jpeg,
}

/// <summary>Curated vector portrait preset for sample switching and zero-asset demos.</summary>
public sealed record AvatarUploadPreset(
    string Initials,
    string Name,
    Color Bg,
    Color Accent,
    Color Highlight);

/// <summary>Framed avatar payload delivered to <see cref="AvatarUpload.OnCropped"/> and <see cref="AvatarUpload.UploadHandler"/>.</summary>
public sealed class AvatarUploadRequest
{
    public AvatarUploadRequest(
        AvatarUploadCrop crop,
        Rect sourceRect,
        string? fileName,
        string contentType = "image/png",
        byte[]? bytes = null,
        Bitmap? image = null)
    {
        Crop = crop;
        SourceRect = sourceRect;
        FileName = fileName;
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "image/png" : contentType;
        Bytes = bytes ?? [];
        Image = image;
    }

    /// <summary>Committed crop transform parameters (zoom, pan, preset index, label).</summary>
    public AvatarUploadCrop Crop { get; }

    /// <summary>Source pixel square cut from the working image.</summary>
    public Rect SourceRect { get; }

    /// <summary>Original file name when loaded from a file or byte payload.</summary>
    public string? FileName { get; }

    /// <summary><c>image/png</c> or <c>image/jpeg</c> output MIME type.</summary>
    public string ContentType { get; }

    /// <summary>Optional encoded image bytes when available.</summary>
    public byte[] Bytes { get; }

    /// <summary>Optional cropped <see cref="Bitmap"/> when framing a bitmap image.</summary>
    public Bitmap? Image { get; }

    /// <summary>Suggested file name combining original stem with output extension.</summary>
    public string SuggestedFileName => AvatarImageTypes.SavedName(FileName, ContentType);

    /// <summary>Opens a read-only stream over <see cref="Bytes"/>.</summary>
    public Stream OpenStream() => new MemoryStream(Bytes, writable: false);
}

/// <summary>
/// Every word an <see cref="AvatarUpload"/> displays or announces politely to assistive technologies.
/// Replace this object to localize or customize copy, matching official <c>TKCode.Arc.AvatarUploadLabels</c>.
/// </summary>
public sealed class AvatarUploadLabels
{
    /// <summary>Default English labels (preserving backward-compatible "Apply photo" primary save label).</summary>
    public static AvatarUploadLabels Default { get; } = new();

    /// <summary>Strict TKCode.Arc English labels using "Save" on the cropper confirm button.</summary>
    public static AvatarUploadLabels Official { get; } = new() { Save = "Save" };

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AvatarUploadLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AvatarUploadLabels ResolveCached(LocalizationManager localization) =>
        FromLocalization(localization);

    private static AvatarUploadLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new AvatarUploadLabels
        {
            Upload = ArcLocalization.Text(localization, "arc.AvatarUpload.Upload", d.Upload),
            Change = ArcLocalization.Text(localization, "arc.AvatarUpload.Change", d.Change),
            Remove = ArcLocalization.Text(localization, "arc.AvatarUpload.Remove", d.Remove),
            Save = ArcLocalization.Text(localization, "arc.AvatarUpload.Save", d.Save),
            Cancel = ArcLocalization.Text(localization, "arc.AvatarUpload.Cancel", d.Cancel),
            Retry = ArcLocalization.Text(localization, "arc.AvatarUpload.Retry", d.Retry),
            CancelUpload = ArcLocalization.Text(localization, "arc.AvatarUpload.CancelUpload", d.CancelUpload),
            DropHint = ArcLocalization.Text(localization, "arc.AvatarUpload.DropHint", d.DropHint),
            Uploading = percent => ArcLocalization.Text(localization, "arc.AvatarUpload.Uploading", "Uploading {0}%", percent),
            UploadFailed = ArcLocalization.Text(localization, "arc.AvatarUpload.UploadFailed", d.UploadFailed),
            Uploaded = ArcLocalization.Text(localization, "arc.AvatarUpload.Uploaded", d.Uploaded),
            Removed = ArcLocalization.Text(localization, "arc.AvatarUpload.Removed", d.Removed),
            WrongType = name => ArcLocalization.Text(
                localization, "arc.AvatarUpload.WrongType", "{0} is not a PNG, JPG, WebP or GIF image", name),
            WrongTypeOf = (name, types) =>
            {
                bool vowel = types.Length > 0 && "AEIOU".Contains(types[0], StringComparison.Ordinal);
                return vowel
                    ? ArcLocalization.Text(localization, "arc.AvatarUpload.WrongTypeOfAn", "{0} is not an {1} image", name, types)
                    : ArcLocalization.Text(localization, "arc.AvatarUpload.WrongTypeOfA", "{0} is not a {1} image", name, types);
            },
            TooLarge = (name, limit) => ArcLocalization.Text(
                localization, "arc.AvatarUpload.TooLarge", "{0} is larger than {1}", name, limit),
            Unreadable = name => ArcLocalization.Text(
                localization, "arc.AvatarUpload.Unreadable", "{0} could not be read", name),
            Picture = ArcLocalization.Text(localization, "arc.AvatarUpload.Picture", d.Picture),
            CropArea = ArcLocalization.Text(localization, "arc.AvatarUpload.CropArea", d.CropArea),
            CropHelp = ArcLocalization.Text(localization, "arc.AvatarUpload.CropHelp", d.CropHelp),
            Zoom = ArcLocalization.Text(localization, "arc.AvatarUpload.Zoom", d.Zoom),
            ZoomIn = ArcLocalization.Text(localization, "arc.AvatarUpload.ZoomIn", d.ZoomIn),
            ZoomOut = ArcLocalization.Text(localization, "arc.AvatarUpload.ZoomOut", d.ZoomOut),
            DragHint = ArcLocalization.Text(localization, "arc.AvatarUpload.DragHint", d.DragHint),
        };
    }

    /// <summary>Pick button label when no picture is set.</summary>
    public string Upload { get; init; } = "Upload photo";

    /// <summary>Pick button label when a picture is already set.</summary>
    public string Change { get; init; } = "Change";

    /// <summary>Button that removes the current picture.</summary>
    public string Remove { get; init; } = "Remove";

    /// <summary>Crop editor confirm button label.</summary>
    public string Save { get; init; } = "Apply photo";

    /// <summary>Crop editor cancel button label, and discard button on failed upload.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>Button that retries a failed upload.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Button that aborts an in-flight upload.</summary>
    public string CancelUpload { get; init; } = "Cancel upload";

    /// <summary>Status line shown while a file is dragged over the field.</summary>
    public string DropHint { get; init; } = "Drop to upload";

    /// <summary>Status line during upload from integer percentage: "Uploading 42%".</summary>
    public Func<int, string> Uploading { get; init; } = static percent => "Uploading " + percent.ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>Fallback error when an upload fails without a specific message.</summary>
    public string UploadFailed { get; init; } = "Upload failed";

    /// <summary>Polite announcement after a successful upload.</summary>
    public string Uploaded { get; init; } = "Photo updated";

    /// <summary>Polite announcement after removing the picture.</summary>
    public string Removed { get; init; } = "Photo removed";

    /// <summary>Refused file message when default types apply.</summary>
    public Func<string, string> WrongType { get; init; } = static name => name + " is not a PNG, JPG, WebP or GIF image";

    /// <summary>Refused file message when a custom <see cref="AvatarUpload.Accept"/> list is active.</summary>
    public Func<string, string, string> WrongTypeOf { get; init; } = static (name, types) =>
        name + " is not " + (types.Length > 0 && "AEIOU".Contains(types[0], StringComparison.Ordinal) ? "an " : "a ") + types + " image";

    /// <summary>Refused oversized file message from file name and formatted limit.</summary>
    public Func<string, string, string> TooLarge { get; init; } = static (name, limit) => name + " is larger than " + limit;

    /// <summary>Refused unreadable file message.</summary>
    public Func<string, string> Unreadable { get; init; } = static name => name + " could not be read";

    /// <summary>Accessible name of the circular avatar stage.</summary>
    public string Picture { get; init; } = "Profile photo";

    /// <summary>Accessible name of the circular crop stage.</summary>
    public string CropArea { get; init; } = "Photo position";

    /// <summary>Accessible keyboard instructions for the crop stage.</summary>
    public string CropHelp { get; init; } = "Drag or use the arrow keys to move the photo, plus and minus to zoom, 0 to reset, Enter to save, Escape to cancel";

    /// <summary>Accessible name of the zoom slider.</summary>
    public string Zoom { get; init; } = "Zoom";

    /// <summary>Accessible name of the zoom-in button.</summary>
    public string ZoomIn { get; init; } = "Zoom in";

    /// <summary>Accessible name of the zoom-out button.</summary>
    public string ZoomOut { get; init; } = "Zoom out";

    /// <summary>Subtle pill hint displayed at the bottom of the cropper stage.</summary>
    public string DragHint { get; init; } = "Drag to reposition";
}

/// <summary>
/// Magic-byte file type sniffing, accept-list matching, size formatting, and initials computation for
/// <see cref="AvatarUpload"/>, ported 1:1 from <c>TKCode.Arc/Editors/AvatarUpload/AvatarImageTypes.cs</c>.
/// </summary>
public static class AvatarImageTypes
{
    /// <summary>Accepted MIME types when <see cref="AvatarUpload.Accept"/> is not set.</summary>
    public const string DefaultAccept = "image/png,image/jpeg,image/webp,image/gif,image/bmp";

    /// <summary>Number of leading bytes inspected by <see cref="Sniff"/>.</summary>
    public const int SniffLength = 16;

    private static readonly byte[] s_pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Sniffs the MIME type announced by a file's magic header bytes, or <see langword="null"/> if unrecognized.</summary>
    public static string? Sniff(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith(s_pngSignature))
        {
            return "image/png";
        }
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
        {
            return "image/jpeg";
        }
        if (head.StartsWith("GIF87a"u8) || head.StartsWith("GIF89a"u8))
        {
            return "image/gif";
        }
        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }
        if (head.StartsWith("BM"u8))
        {
            return "image/bmp";
        }
        if (head.Length >= 12 && head.Slice(4, 4).SequenceEqual("ftyp"u8))
        {
            var brand = head.Slice(8, 4);
            if (brand.SequenceEqual("avif"u8) || brand.SequenceEqual("avis"u8))
            {
                return "image/avif";
            }
            if (brand.SequenceEqual("heic"u8) || brand.SequenceEqual("heix"u8) || brand.SequenceEqual("mif1"u8) || brand.SequenceEqual("msf1"u8))
            {
                return "image/heic";
            }
        }
        return head.StartsWith("%PDF-"u8) ? "application/pdf" : null;
    }

    /// <summary>Identifies a file from its leading bytes first, falling back to its file extension.</summary>
    public static string? Detect(ReadOnlySpan<byte> head, string? name) => Sniff(head) ?? FromName(name);

    /// <summary>Resolves a common MIME type from a file name's extension.</summary>
    public static string? FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        string ext = Path.GetExtension(name).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".avif" => "image/avif",
            ".heic" or ".heif" => "image/heic",
            ".pdf" => "application/pdf",
            ".svg" => "image/svg+xml",
            _ => null,
        };
    }

    /// <summary>Parses a comma-separated HTML accept string into normalized lowercase tokens.</summary>
    public static IReadOnlyList<string> ParseAccept(string? accept)
    {
        string raw = string.IsNullOrWhiteSpace(accept) ? DefaultAccept : accept;
        string[] parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var list = new List<string>(parts.Length);
        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i].ToLowerInvariant();
            if (token.Length > 0 && !list.Contains(token))
            {
                list.Add(token);
            }
        }
        return list;
    }

    /// <summary>Tests whether a file with detected <paramref name="mime"/> and <paramref name="name"/> satisfies <paramref name="accept"/>.</summary>
    public static bool Accepts(string? accept, string? mime, string? name)
    {
        var accepted = ParseAccept(accept);
        string lowerName = (name ?? string.Empty).ToLowerInvariant();
        string? lowerMime = mime?.ToLowerInvariant();

        for (int i = 0; i < accepted.Count; i++)
        {
            string token = accepted[i];
            if (token.StartsWith('.'))
            {
                // When magic bytes contradict the extension (e.g. PDF renamed to .png), honor the sniffed MIME type.
                if (lowerMime is not null)
                {
                    if (MatchesExtension(lowerMime, token))
                    {
                        return true;
                    }
                }
                else if (lowerName.EndsWith(token, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (token.EndsWith("/*", StringComparison.Ordinal))
            {
                if (lowerMime is not null && lowerMime.StartsWith(token[..^1], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (string.Equals(lowerMime, token, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static bool MatchesExtension(string mime, string extToken) => mime switch
    {
        "image/png" => extToken == ".png",
        "image/jpeg" => extToken is ".jpg" or ".jpeg",
        "image/gif" => extToken == ".gif",
        "image/webp" => extToken == ".webp",
        "image/bmp" => extToken == ".bmp",
        "image/avif" => extToken == ".avif",
        "image/heic" => extToken is ".heic" or ".heif",
        _ => false,
    };

    /// <summary>Formats an accept list in human-readable words, e.g. "PNG, JPEG or WebP".</summary>
    public static string Describe(string? accept)
    {
        var parsed = ParseAccept(accept);
        var names = new List<string>(parsed.Count);
        for (int i = 0; i < parsed.Count; i++)
        {
            string token = parsed[i];
            string label = token switch
            {
                "image/png" or ".png" => "PNG",
                "image/jpeg" or "image/jpg" or ".jpg" or ".jpeg" => "JPEG",
                "image/webp" or ".webp" => "WebP",
                "image/gif" or ".gif" => "GIF",
                "image/bmp" or ".bmp" => "BMP",
                "image/avif" or ".avif" => "AVIF",
                "image/heic" or ".heic" or ".heif" => "HEIC",
                "image/*" => "image",
                _ => token.StartsWith('.') ? token[1..].ToUpperInvariant() : token,
            };
            if (!names.Contains(label))
            {
                names.Add(label);
            }
        }

        if (names.Count == 0) return "image";
        if (names.Count == 1) return names[0];
        var sb = new StringBuilder();
        for (int i = 0; i < names.Count - 1; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(names[i]);
        }
        sb.Append(" or ").Append(names[^1]);
        return sb.ToString();
    }

    /// <summary>Returns the canonical file extension (including dot) for <paramref name="contentType"/>.</summary>
    public static string ExtensionFor(string contentType) => string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";

    /// <summary>Builds a saved file name from an original name and output MIME type.</summary>
    public static string SavedName(string? originalName, string contentType)
    {
        string? stem = string.IsNullOrEmpty(originalName) ? null : Path.GetFileNameWithoutExtension(originalName);
        return (string.IsNullOrWhiteSpace(stem) ? "avatar" : stem) + ExtensionFor(contentType);
    }

    /// <summary>Formats a byte count concisely ("10 MB", "512 KB", "420 B").</summary>
    public static string FormatSize(long bytes)
    {
        var inv = CultureInfo.InvariantCulture;
        if (bytes >= 1024L * 1024L)
        {
            double mb = bytes / (1024.0 * 1024.0);
            return (Math.Abs(mb - Math.Truncate(mb)) < 1e-6 ? mb.ToString("0", inv) : mb.ToString("0.#", inv)) + " MB";
        }
        if (bytes >= 1024L)
        {
            return (bytes / 1024.0).ToString("0", inv) + " KB";
        }
        return bytes.ToString(inv) + " B";
    }

    /// <summary>Computes up to 2 uppercase initials from a display name (first letters of first and last word).</summary>
    public static string ComputeInitials(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return string.Empty;
        }
        string[] parts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }
        if (parts.Length == 1)
        {
            string word = parts[0];
            return word.Length >= 2
                ? char.ToUpperInvariant(word[0]).ToString() + char.ToUpperInvariant(word[1])
                : char.ToUpperInvariant(word[0]).ToString();
        }
        return char.ToUpperInvariant(parts[0][0]).ToString() + char.ToUpperInvariant(parts[^1][0]);
    }
}
