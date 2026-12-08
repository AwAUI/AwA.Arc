using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using AwAUI;

namespace AwA.Arc.GradientMesh;

/// <summary>
/// Pure-managed CSS snippet generator and RFC 2083 24-bit RGB PNG encoder for <see cref="GradientMesh"/>.
/// Zero external codec dependencies; fully NativeAOT / trimming safe.
/// </summary>
public static class GradientMeshExporter
{
    private static readonly byte[] s_pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] s_chunkIhdr = [(byte)'I', (byte)'H', (byte)'D', (byte)'R'];
    private static readonly byte[] s_chunkIdat = [(byte)'I', (byte)'D', (byte)'A', (byte)'T'];
    private static readonly byte[] s_chunkIend = [(byte)'I', (byte)'E', (byte)'N', (byte)'D'];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    public static string GenerateCss(
        Color baseColor,
        IReadOnlyList<GradientMeshPoint> points,
        double grain = 0.0,
        bool isAnimated = false,
        double speed = 1.0)
    {
        ArgumentNullException.ThrowIfNull(points);
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder(1024);
        double clampedGrain = double.IsFinite(grain) ? Math.Clamp(grain, 0.0, 1.0) : 0.0;
        double clampedSpeed = double.IsFinite(speed) ? Math.Max(0.0, speed) : 0.0;
        bool animate = isAnimated && clampedSpeed > 0.0 && points.Count > 0;

        if (animate)
        {
            for (int i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                AppendProperty(sb, $"--gm-x-{i}", FormatPercent(GradientMeshPoint.ClampCoordinate(pt.X)));
                AppendProperty(sb, $"--gm-y-{i}", FormatPercent(GradientMeshPoint.ClampCoordinate(pt.Y)));
                AppendProperty(sb, $"--gm-s-{i}", FormatPercent(GradientMeshPoint.ClampSpread(pt.Spread)));
            }
            sb.Append('\n');
        }

        sb.Append(".gradient-mesh {\n");
        if (clampedGrain > 0.001)
        {
            sb.Append("  position: relative;\n");
            sb.Append("  overflow: hidden;\n");
        }
        sb.Append("  background-color: ").Append(GradientMeshDefaults.ToHex(baseColor)).Append(";\n");

        if (points.Count > 0)
        {
            sb.Append("  background-image:\n");
            for (int i = points.Count - 1; i >= 0; i--)
            {
                var pt = points[i];
                byte r = GradientMeshDefaults.ChannelByte(pt.Color.R);
                byte g = GradientMeshDefaults.ChannelByte(pt.Color.G);
                byte b = GradientMeshDefaults.ChannelByte(pt.Color.B);
                string hex = GradientMeshDefaults.ToHex(pt.Color);
                string rx = animate ? $"var(--gm-s-{i})" : FormatPercent(GradientMeshPoint.ClampSpread(pt.Spread));
                string px = animate ? $"var(--gm-x-{i})" : FormatPercent(GradientMeshPoint.ClampCoordinate(pt.X));
                string py = animate ? $"var(--gm-y-{i})" : FormatPercent(GradientMeshPoint.ClampCoordinate(pt.Y));

                sb.Append("    radial-gradient(ellipse ").Append(rx).Append(' ').Append(rx)
                  .Append(" at ").Append(px).Append(' ').Append(py).Append(", ")
                  .Append(hex).Append(" 0%, rgb(")
                  .Append(r.ToString(inv)).Append(' ').Append(g.ToString(inv)).Append(' ').Append(b.ToString(inv)).Append(" / 89.6%) 20%, rgb(")
                  .Append(r.ToString(inv)).Append(' ').Append(g.ToString(inv)).Append(' ').Append(b.ToString(inv)).Append(" / 64.8%) 40%, rgb(")
                  .Append(r.ToString(inv)).Append(' ').Append(g.ToString(inv)).Append(' ').Append(b.ToString(inv)).Append(" / 35.2%) 60%, rgb(")
                  .Append(r.ToString(inv)).Append(' ').Append(g.ToString(inv)).Append(' ').Append(b.ToString(inv)).Append(" / 10.4%) 80%, rgb(")
                  .Append(r.ToString(inv)).Append(' ').Append(g.ToString(inv)).Append(' ').Append(b.ToString(inv)).Append(" / 0%) 100%)")
                  .Append(i > 0 ? ",\n" : ";\n");
            }
        }

        if (animate)
        {
            double duration = GradientMeshDefaults.LoopSeconds / clampedSpeed;
            sb.Append("  animation: gradient-mesh-drift ").Append(duration.ToString("0.##", inv)).Append("s linear infinite;\n");
        }
        sb.Append("}\n");

        if (clampedGrain > 0.001)
        {
            sb.Append("\n.gradient-mesh::after {\n")
              .Append("  content: \"\";\n  position: absolute;\n  inset: 0;\n  pointer-events: none;\n  mix-blend-mode: overlay;\n  opacity: ")
              .Append((clampedGrain * 0.35).ToString("0.###", inv)).Append(";\n")
              .Append("  background-image: url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='180' height='180'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='0.8' numOctaves='3' stitchTiles='stitch'/%3E%3C/filter%3E%3Crect width='100%25' height='100%25' filter='url(%23n)'/%3E%3C/svg%3E\");\n}\n");
        }

        if (animate)
        {
            sb.Append("\n@keyframes gradient-mesh-drift {\n");
            double[] stops = [0.0, 0.25, 0.5, 0.75, 1.0];
            for (int s = 0; s < stops.Length; s++)
            {
                double phase = stops[s];
                sb.Append("  ").Append(((int)Math.Round(phase * 100.0)).ToString(inv)).Append("% {\n");
                for (int i = 0; i < points.Count; i++)
                {
                    var pt = points[i];
                    GradientMeshMath.EvaluateOrbit(i, phase, 1.0, out double ox, out double oy, out double sc);
                    sb.Append("    --gm-x-").Append(i.ToString(inv)).Append(": ").Append(FormatPercent(GradientMeshPoint.ClampCoordinate(pt.X) + ox)).Append(";\n");
                    sb.Append("    --gm-y-").Append(i.ToString(inv)).Append(": ").Append(FormatPercent(GradientMeshPoint.ClampCoordinate(pt.Y) + oy)).Append(";\n");
                    sb.Append("    --gm-s-").Append(i.ToString(inv)).Append(": ").Append(FormatPercent(GradientMeshPoint.ClampSpread(pt.Spread) * sc)).Append(";\n");
                }
                sb.Append("  }\n");
            }
            sb.Append("}\n\n@media (prefers-reduced-motion: reduce) {\n  .gradient-mesh {\n    animation: none;\n  }\n}\n");
        }

        return sb.ToString();
    }

    public static byte[] EncodePng(
        int width,
        int height,
        Color baseColor,
        ReadOnlySpan<GradientMeshRenderPoint> points,
        float grain = 0f)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if ((long)width * height > 64_000_000L) throw new ArgumentOutOfRangeException(nameof(width));

        float baseLinR = GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(baseColor.R));
        float baseLinG = GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(baseColor.G));
        float baseLinB = GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(baseColor.B));
        int count = points.Length;

        var invSpreadsArr = new float[count];
        for (int i = 0; i < count; i++) invSpreadsArr[i] = 1f / MathF.Max(0.001f, points[i].Spread);

        int rowBytes = width * 3;
        int filteredStride = 1 + rowBytes;
        using var idatStream = new MemoryStream(Math.Max(4096, Math.Min(width * height, 4 * 1024 * 1024)));
        using (var zlib = new ZLibStream(idatStream, CompressionLevel.Fastest, leaveOpen: true))
        {
            bool useParallel = !OperatingSystem.IsBrowser() && Environment.ProcessorCount > 1 && (long)width * height >= 65_536L && height >= 32;
            if (useParallel)
            {
                const int bandRows = 32;
                var ptsArr = points.ToArray();
                var rawBand = ArrayPool<byte>.Shared.Rent(bandRows * rowBytes);
                var filteredBand = ArrayPool<byte>.Shared.Rent(bandRows * filteredStride);
                try
                {
                    for (int bandY = 0; bandY < height; bandY += bandRows)
                    {
                        int rowsInBand = Math.Min(bandRows, height - bandY);
                        int startY = bandY;
                        Parallel.For(0, rowsInBand, localY =>
                        {
                            int rawOff = localY * rowBytes;
                            GradientMeshMath.RenderRowRgb24(rawBand, rawOff, startY + localY, width, height, baseLinR, baseLinG, baseLinB, ptsArr, invSpreadsArr, grain);
                            int filtOff = localY * filteredStride;
                            filteredBand[filtOff] = 1;
                            filteredBand[filtOff + 1] = rawBand[rawOff];
                            filteredBand[filtOff + 2] = rawBand[rawOff + 1];
                            filteredBand[filtOff + 3] = rawBand[rawOff + 2];
                            for (int i = 3; i < rowBytes; i++)
                                filteredBand[filtOff + 1 + i] = unchecked((byte)(rawBand[rawOff + i] - rawBand[rawOff + i - 3]));
                        });
                        zlib.Write(filteredBand, 0, rowsInBand * filteredStride);
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(rawBand);
                    ArrayPool<byte>.Shared.Return(filteredBand);
                }
            }
            else
            {
                var rawRow = ArrayPool<byte>.Shared.Rent(rowBytes);
                var filteredRow = ArrayPool<byte>.Shared.Rent(filteredStride);
                try
                {
                    filteredRow[0] = 1;
                    for (int y = 0; y < height; y++)
                    {
                        GradientMeshMath.RenderRowRgb24(rawRow, 0, y, width, height, baseLinR, baseLinG, baseLinB, points, invSpreadsArr, grain);
                        filteredRow[1] = rawRow[0];
                        filteredRow[2] = rawRow[1];
                        filteredRow[3] = rawRow[2];
                        for (int i = 3; i < rowBytes; i++)
                            filteredRow[1 + i] = unchecked((byte)(rawRow[i] - rawRow[i - 3]));
                        zlib.Write(filteredRow, 0, filteredStride);
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(rawRow);
                    ArrayPool<byte>.Shared.Return(filteredRow);
                }
            }
        }

        int idatLen = (int)idatStream.Length;
        var result = new byte[s_pngSignature.Length + 25 + 12 + idatLen + 12];
        using (var output = new MemoryStream(result, writable: true))
        {
            output.Write(s_pngSignature, 0, s_pngSignature.Length);
            Span<byte> ihdr = stackalloc byte[13];
            BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)width);
            BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)height);
            ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
            WriteChunk(output, s_chunkIhdr, ihdr);

            if (idatStream.TryGetBuffer(out var seg) && seg.Array is not null)
                WriteChunk(output, s_chunkIdat, seg.Array.AsSpan(seg.Offset, seg.Count));
            else
                WriteChunk(output, s_chunkIdat, idatStream.ToArray());

            WriteChunk(output, s_chunkIend, ReadOnlySpan<byte>.Empty);
        }
        return result;
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)data.Length);
        output.Write(header);
        output.Write(type);
        if (data.Length > 0) output.Write(data);

        uint crc = UpdateCrc(0xFFFFFFFFu, type);
        if (data.Length > 0) crc = UpdateCrc(crc, data);
        crc ^= 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(header, crc);
        output.Write(header);
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        var table = s_crcTable;
        for (int i = 0; i < data.Length; i++) crc = table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    private static void AppendProperty(StringBuilder sb, string name, string initialValue)
        => sb.Append("@property ").Append(name).Append(" { syntax: '<percentage>'; inherits: false; initial-value: ").Append(initialValue).Append("; }\n");

    private static string FormatPercent(double fraction)
        => string.Create(CultureInfo.InvariantCulture, $"{fraction * 100.0:0.##}%");
}
