using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;

namespace AwA.Arc.Gallery.Catalog;

/// <summary>
/// Cross-platform on-demand binary asset loader for heavy gallery assets (such as 3D <c>.glb</c> models).
/// Desktop hosts read directly from <see cref="AppContext.BaseDirectory"/>; WebAssembly hosts register
/// a browser <c>fetch()</c> delegate via <see cref="NetworkLoader"/> so heavy assets are never embedded
/// into the initial <c>.wasm</c> binary.
/// </summary>
public static class GalleryAssets
{
    private static readonly ConcurrentDictionary<string, byte[]> s_cache = new(StringComparer.Ordinal);

    /// <summary>Optional async network loader registered by browser/WASM hosts.</summary>
    public static Func<string, Task<byte[]>>? NetworkLoader { get; set; }

    /// <summary>Tries to return a cached or local-disk asset synchronously (returns null when async fetch is needed).</summary>
    public static byte[]? TryGetSync(string relativePath)
    {
        if (s_cache.TryGetValue(relativePath, out var cached))
        {
            return cached;
        }
        if (NetworkLoader is not null)
        {
            return null;
        }
        string diskPath = Path.Combine(AppContext.BaseDirectory, relativePath);
        if (File.Exists(diskPath))
        {
            byte[] bytes = File.ReadAllBytes(diskPath);
            s_cache[relativePath] = bytes;
            return bytes;
        }
        return null;
    }

    /// <summary>Loads the asset from cache, registered <see cref="NetworkLoader"/>, or local disk.</summary>
    public static async Task<byte[]> LoadBytesAsync(string relativePath)
    {
        if (s_cache.TryGetValue(relativePath, out var cached))
        {
            return cached;
        }

        byte[] bytes;
        if (NetworkLoader is { } loader)
        {
            bytes = await loader(relativePath).ConfigureAwait(false);
        }
        else
        {
            string diskPath = Path.Combine(AppContext.BaseDirectory, relativePath);
            bytes = File.Exists(diskPath)
                ? await File.ReadAllBytesAsync(diskPath).ConfigureAwait(false)
                : [];
        }

        if (bytes.Length > 0)
        {
            s_cache[relativePath] = bytes;
        }
        return bytes;
    }
}
