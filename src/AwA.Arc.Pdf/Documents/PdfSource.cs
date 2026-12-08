using System;
using System.IO;

namespace AwA.Arc.Pdf;

public enum PdfSourceKind
{
    File,
    Bytes,
    Stream,
    Uri,
}

/// <summary>A PDF input source: file path, in-memory bytes, stream factory, or absolute URI.</summary>
public sealed class PdfSource
{
    private PdfSource(PdfSourceKind kind, string? displayName)
    {
        Kind = kind;
        DisplayName = displayName;
    }

    public PdfSourceKind Kind { get; }
    public string? FilePath { get; private init; }
    public ReadOnlyMemory<byte> Bytes { get; private init; }
    public Func<Stream>? OpenStream { get; private init; }
    public Uri? Uri { get; private init; }
    public string? DisplayName { get; init; }

    public static PdfSource FromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new PdfSource(PdfSourceKind.File, Path.GetFileName(path)) { FilePath = path };
    }

    public static PdfSource FromBytes(ReadOnlyMemory<byte> data)
        => new(PdfSourceKind.Bytes, null) { Bytes = data };

    public static PdfSource FromStream(Func<Stream> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return new PdfSource(PdfSourceKind.Stream, null) { OpenStream = open };
    }

    public static PdfSource FromUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri || uri.Scheme is not ("http" or "https" or "file"))
        {
            throw new ArgumentException("A PDF address must be an absolute http, https, or file URI.", nameof(uri));
        }

        if (uri.IsFile)
        {
            return FromFile(uri.LocalPath);
        }

        string name = Path.GetFileName(uri.AbsolutePath);
        return new PdfSource(PdfSourceKind.Uri, name.Length > 0 ? System.Uri.UnescapeDataString(name) : null) { Uri = uri };
    }

    public static PdfSource Parse(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return System.Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "file"
            ? FromUri(uri)
            : FromFile(text);
    }

    public PdfSource WithDisplayName(string? displayName) => new(Kind, displayName)
    {
        FilePath = FilePath,
        Bytes = Bytes,
        OpenStream = OpenStream,
        Uri = Uri,
    };

    public override string ToString() => DisplayName ?? Kind.ToString();
}
