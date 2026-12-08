using System;
using System.IO;

namespace AwA.Arc.Video;

/// <summary>Video source to load: URI, local file path, or encoded bytes in memory.</summary>
public abstract class VideoSource
{
    private protected VideoSource() { }

    public string? DisplayName { get; init; }

    public static VideoSource FromUri(Uri uri, string? displayName = null)
        => new UriVideoSource(uri ?? throw new ArgumentNullException(nameof(uri))) { DisplayName = displayName ?? Path.GetFileName(uri.AbsolutePath) };

    public static VideoSource FromFile(string path, string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new UriVideoSource(new Uri(Path.GetFullPath(path))) { DisplayName = displayName ?? Path.GetFileName(path) };
    }

    public static VideoSource FromBytes(ReadOnlyMemory<byte> data, string mediaType = "video/mp4", string? displayName = null)
        => new BytesVideoSource(data, mediaType) { DisplayName = displayName };
}

public sealed class UriVideoSource : VideoSource
{
    internal UriVideoSource(Uri uri) => Uri = uri;
    public Uri Uri { get; }
}

public sealed class BytesVideoSource : VideoSource
{
    internal BytesVideoSource(ReadOnlyMemory<byte> data, string mediaType)
    {
        Data = data;
        MediaType = mediaType;
    }

    public ReadOnlyMemory<byte> Data { get; }
    public string MediaType { get; }
}
