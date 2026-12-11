using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Five-level true-average pixel mosaic of an image (4, 8, 16, 32, and 64 columns, rows matching the batch's aspect),
/// pre-baked once into tiny <see cref="Bitmap"/> mip levels so every animation frame draws as a single nearest-neighbor
/// texture blit with zero allocations. Mirrors official <c>TKCode.Arc.ImageGenerationMosaic</c> 1:1.
/// </summary>
public sealed class ImageGenerationMosaic
{
    /// <summary>Number of resolution levels: 4, 8, 16, 32, and 64 columns.</summary>
    public const int LevelCount = 5;

    /// <summary>Column count of the coarsest level; each subsequent level doubles it.</summary>
    public const int CoarseColumns = 4;

    /// <summary>
    /// Stage boundaries on the 0..1 progress line:
    /// 0..0.18 coarse blocks fade in center-first, 0.18..0.82 levels 8/16/32/64 land, 0.82..1 full image crossfades in.
    /// </summary>
    internal static readonly double[] StageStarts = [0.0, 0.18, 0.34, 0.50, 0.66, 0.82, 1.0];

    private static readonly ConditionalWeakTable<Bitmap, PixelSource> s_sources = new();
    private static readonly ConditionalWeakTable<Bitmap, ImageGenerationMosaic> s_cache = new();

    private ImageGenerationMosaic(
        ImageGenerationMosaicLevel[] levels,
        ImageGenerationPixelRect crop,
        double aspect,
        int[] coarseRank)
    {
        Levels = levels;
        Crop = crop;
        Aspect = aspect;
        CoarseRank = coarseRank;
    }

    /// <summary>The 5 mosaic levels, coarsest (4 cols) first to finest (64 cols) last.</summary>
    public ImageGenerationMosaicLevel[] Levels { get; }

    /// <summary>The center-cropped source region in pixels matching the batch's aspect ratio.</summary>
    public ImageGenerationPixelRect Crop { get; }

    /// <summary>Height over width of the shape the mosaic was built for.</summary>
    public double Aspect { get; }

    /// <summary>Fade-in order for each coarse block (0 first): nearest the center first with seeded jitter.</summary>
    public int[] CoarseRank { get; }

    /// <summary>Row count of the coarsest level for a shape (height over width): at least 1, doubled at each level.</summary>
    public static int CoarseRows(double aspect)
    {
        double clean = double.IsFinite(aspect) && aspect > 0.0 ? aspect : 1.0;
        return Math.Max(1, (int)Math.Round(CoarseColumns * clean));
    }

    /// <summary>Registers the opaque BGRA pixel buffer a bitmap was built from so mosaic creation avoids readback.</summary>
    public static void Register(Bitmap bitmap, byte[] bgra, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(bgra);
        s_sources.AddOrUpdate(bitmap, new PixelSource(bgra, width, height));
    }

    /// <summary>
    /// Maps normalized progress (0..1) into stage index (0: coarse blocks, 1–4: finer mosaic levels, 5: full image)
    /// and local progress (0..1) within that stage.
    /// </summary>
    public static (int Stage, double Local) Phase(double progress)
    {
        progress = Math.Clamp(double.IsFinite(progress) ? progress : 0.0, 0.0, 1.0);
        for (int stage = 0; stage < StageStarts.Length - 1; stage++)
        {
            double end = StageStarts[stage + 1];
            if (progress < end || stage == StageStarts.Length - 2)
            {
                double start = StageStarts[stage];
                return (stage, Math.Clamp((progress - start) / (end - start), 0.0, 1.0));
            }
        }
        return (StageStarts.Length - 2, 1.0);
    }

    /// <summary>Builds (or retrieves from cache) the 5-level mosaic for <paramref name="bitmap"/> at <paramref name="aspect"/>.</summary>
    public static ImageGenerationMosaic? For(Bitmap bitmap, double aspect)
    {
        if (bitmap is null || bitmap.IsDisposed || bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            return null;
        }
        if (s_cache.TryGetValue(bitmap, out var cached) && Math.Abs(cached.Aspect - aspect) < 0.001)
        {
            return cached;
        }

        PixelSource? source = s_sources.TryGetValue(bitmap, out var registered) ? registered : ReadFromBitmap(bitmap);
        if (source is null)
        {
            return null;
        }

        var mosaic = Build(
            source.Bgra,
            source.Width,
            source.Height,
            aspect,
            seed: (uint)source.Width * 31u + (uint)source.Height);
        mosaic.CreateBitmaps();
        s_cache.AddOrUpdate(bitmap, mosaic);
        return mosaic;
    }

    /// <summary>
    /// Pure CPU builder: builds all 5 mosaic levels from opaque BGRA pixels (width × height × 4).
    /// The finest level averages source pixels per block; each coarser level averages 2 × 2 blocks of the level below.
    /// </summary>
    public static ImageGenerationMosaic Build(byte[] bgra, int width, int height, double aspect, uint seed)
    {
        ArgumentNullException.ThrowIfNull(bgra);
        aspect = double.IsFinite(aspect) && aspect > 0.0 ? aspect : 1.0;

        int cropWidth = width;
        int cropHeight = (int)Math.Round(width * aspect);
        if (cropHeight > height)
        {
            cropHeight = height;
            cropWidth = Math.Max(1, (int)Math.Round(height / aspect));
        }
        cropHeight = Math.Max(1, cropHeight);
        var crop = new ImageGenerationPixelRect((width - cropWidth) / 2, (height - cropHeight) / 2, cropWidth, cropHeight);

        int rows0 = CoarseRows(aspect);
        var levels = new ImageGenerationMosaicLevel[LevelCount];
        int finestCols = CoarseColumns << (LevelCount - 1);
        int finestRows = rows0 << (LevelCount - 1);
        var finest = new int[finestCols * finestRows];

        for (int row = 0; row < finestRows; row++)
        {
            int y0 = crop.Y + row * crop.Height / finestRows;
            int y1 = Math.Max(y0 + 1, crop.Y + (row + 1) * crop.Height / finestRows);
            for (int col = 0; col < finestCols; col++)
            {
                int x0 = crop.X + col * crop.Width / finestCols;
                int x1 = Math.Max(x0 + 1, crop.X + (col + 1) * crop.Width / finestCols);
                long b = 0, g = 0, r = 0, n = 0;
                for (int y = y0; y < y1 && y < height; y++)
                {
                    int i = (y * width + x0) * 4;
                    for (int x = x0; x < x1 && x < width; x++, i += 4)
                    {
                        b += bgra[i];
                        g += bgra[i + 1];
                        r += bgra[i + 2];
                        n++;
                    }
                }
                n = Math.Max(1, n);
                finest[row * finestCols + col] = Pack((int)(b / n), (int)(g / n), (int)(r / n));
            }
        }

        levels[LevelCount - 1] = new ImageGenerationMosaicLevel(finestCols, finestRows, finest);
        for (int level = LevelCount - 2; level >= 0; level--)
        {
            var below = levels[level + 1];
            int cols = below.Columns / 2;
            int rows = below.Rows / 2;
            var colors = new int[cols * rows];
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int b = 0, g = 0, r = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int c = below.Colors[(row * 2 + k / 2) * below.Columns + col * 2 + k % 2];
                        b += c & 0xFF;
                        g += (c >> 8) & 0xFF;
                        r += (c >> 16) & 0xFF;
                    }
                    colors[row * cols + col] = Pack(b / 4, g / 4, r / 4);
                }
            }
            levels[level] = new ImageGenerationMosaicLevel(cols, rows, colors);
        }

        return new ImageGenerationMosaic(levels, crop, aspect, Rank(CoarseColumns, rows0, seed));
    }

    /// <summary>Computes the center-first fade-in rank of coarse blocks with seeded deterministic jitter.</summary>
    public static int[] Rank(int cols, int rows, uint seed)
    {
        int count = cols * rows;
        var keys = new double[count];
        var order = new int[count];
        for (int i = 0; i < count; i++)
        {
            double dx = (i % cols + 0.5) / cols - 0.5;
            double dy = (i / cols + 0.5) / rows - 0.5;
            keys[i] = Math.Sqrt(dx * dx + dy * dy) + Jitter(i, seed) * 0.35;
            order[i] = i;
        }
        Array.Sort(keys, order);
        var rank = new int[count];
        for (int i = 0; i < count; i++)
        {
            rank[order[i]] = i;
        }
        return rank;
    }

    private static double Jitter(int i, uint seed)
    {
        unchecked
        {
            uint h = (uint)i * 2654435761u ^ seed * 40503u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFF) / 65535.0;
        }
    }

    private static int Pack(int b, int g, int r) => unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;

    /// <summary>Pre-bakes every mosaic level into a tiny <see cref="Bitmap"/> and the coarse level into <see cref="Color"/> values.</summary>
    internal void CreateBitmaps()
    {
        foreach (var level in Levels)
        {
            level.CreateBitmap();
        }
        Levels[0].BuildColorTable();
    }

    private static PixelSource? ReadFromBitmap(Bitmap bitmap)
    {
        if (bitmap.IsDisposed || bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            return null;
        }
        int w = bitmap.Width;
        int h = bitmap.Height;
        var bgra = new byte[w * h * 4];
        bool isBgra = bitmap.Format == PixelFormat.Bgra8888;
        for (int y = 0; y < h; y++)
        {
            ReadOnlySpan<byte> row = bitmap.GetRow(y);
            int dstOffset = y * w * 4;
            if (isBgra)
            {
                row.CopyTo(bgra.AsSpan(dstOffset, w * 4));
            }
            else
            {
                for (int x = 0; x < w * 4; x += 4)
                {
                    bgra[dstOffset + x] = row[x + 2];
                    bgra[dstOffset + x + 1] = row[x + 1];
                    bgra[dstOffset + x + 2] = row[x];
                    bgra[dstOffset + x + 3] = 255;
                }
            }
        }
        return new PixelSource(bgra, w, h);
    }

    private sealed record PixelSource(byte[] Bgra, int Width, int Height);
}

/// <summary>Integer pixel rectangle representing a mosaic crop region.</summary>
public readonly record struct ImageGenerationPixelRect(int X, int Y, int Width, int Height);

/// <summary>One level of an <see cref="ImageGenerationMosaic"/>: packed BGRA colors and a pre-baked tiny <see cref="Bitmap"/>.</summary>
public sealed class ImageGenerationMosaicLevel
{
    public ImageGenerationMosaicLevel(int columns, int rows, int[] colors)
    {
        Columns = columns;
        Rows = rows;
        Colors = colors;
    }

    public int Columns { get; }
    public int Rows { get; }

    /// <summary>Packed 0xFFRRGGBB (little-endian BGRA) colors, row-major.</summary>
    public int[] Colors { get; }

    /// <summary>Tiny <see cref="Bitmap"/> (<see cref="Columns"/> × <see cref="Rows"/>) for single-blit nearest rendering.</summary>
    public Bitmap? Bitmap { get; private set; }

    /// <summary>Pre-decoded <see cref="Color"/> values for coarse-level per-block fade-in without per-frame conversion.</summary>
    public Color[]? ColorTable { get; private set; }

    internal void CreateBitmap()
    {
        if (Bitmap is not null && !Bitmap.IsDisposed)
        {
            return;
        }
        var bmp = new Bitmap(new PixelSize(Columns, Rows), PixelFormat.Bgra8888);
        for (int row = 0; row < Rows; row++)
        {
            Span<byte> dst = bmp.GetRow(row);
            ReadOnlySpan<int> src = Colors.AsSpan(row * Columns, Columns);
            MemoryMarshal.AsBytes(src).CopyTo(dst);
        }
        bmp.Invalidate();
        Bitmap = bmp;
    }

    internal void BuildColorTable()
    {
        if (ColorTable is not null)
        {
            return;
        }
        var table = new Color[Colors.Length];
        for (int i = 0; i < Colors.Length; i++)
        {
            int c = Colors[i];
            float b = (c & 0xFF) / 255f;
            float g = ((c >> 8) & 0xFF) / 255f;
            float r = ((c >> 16) & 0xFF) / 255f;
            table[i] = new Color(r, g, b, 1f);
        }
        ColorTable = table;
    }
}
