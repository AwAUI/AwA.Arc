using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Text;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Internal minimal standalone SVG + pure-C# zero-dependency RFC 2083 PNG export support for
/// <c>AwA.Arc.AdvancedCharts</c> (which does not reference <c>AwA.Arc.Charts</c>).
/// Uses IEEE 802.3 CRC32 and RFC 1950 zlib stored blocks + Adler-32; 100% NativeAOT and trimming safe.
/// </summary>
internal static class AdvChartExport
{
    public static (int Width, int Height) ResolveSize(int requestedW, int requestedH, float defaultW, float defaultH)
    {
        int w = requestedW > 0 ? Math.Clamp(requestedW, 64, 4096) : Math.Clamp((int)MathF.Round(defaultW), 64, 4096);
        int h = requestedH > 0 ? Math.Clamp(requestedH, 48, 4096) : Math.Clamp((int)MathF.Round(defaultH), 48, 4096);
        return (w, h);
    }

    public static string ToHex(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return string.Create(7, (r, g, b), static (span, rgb) =>
        {
            const string Hex = "0123456789ABCDEF";
            span[0] = '#';
            span[1] = Hex[rgb.r >> 4];
            span[2] = Hex[rgb.r & 0xF];
            span[3] = Hex[rgb.g >> 4];
            span[4] = Hex[rgb.g & 0xF];
            span[5] = Hex[rgb.b >> 4];
            span[6] = Hex[rgb.b & 0xF];
        });
    }

    public static string EscapeXml(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default: sb.Append(text[i]); break;
            }
        }
        return sb.ToString();
    }
}

internal sealed class AdvSvgWriter
{
    private const string FontFamily = "Geist, Inter, -apple-system, BlinkMacSystemFont, sans-serif";
    private readonly StringBuilder _sb = new(2048);
    private readonly StringBuilder _defs = new(256);
    private bool _closed;

    public AdvSvgWriter(int width, int height, string? title, Color background, Color? border = null, float rx = 10f)
    {
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" role=\"img\""));
        if (!string.IsNullOrEmpty(title))
        {
            _sb.Append(" aria-label=\"").Append(AdvChartExport.EscapeXml(title)).Append('"');
        }
        _sb.AppendLine(">");
        if (!string.IsNullOrEmpty(title))
        {
            _sb.Append("  <title>").Append(AdvChartExport.EscapeXml(title)).AppendLine("</title>");
        }
        _sb.Append("__DEFS_SLOT__");
        Rect(0f, 0f, width, height, background, rx, border, border.HasValue ? 1f : 0f);
    }

    public void AddLinearGradient(string id, Color from, Color to, float opacity = 1f)
    {
        _defs.Append(string.Create(
            CultureInfo.InvariantCulture,
            $"    <linearGradient id=\"{AdvChartExport.EscapeXml(id)}\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop offset=\"0%\" stop-color=\"{AdvChartExport.ToHex(from)}\" stop-opacity=\"{Math.Clamp(from.A * opacity, 0f, 1f):0.###}\"/><stop offset=\"100%\" stop-color=\"{AdvChartExport.ToHex(to)}\" stop-opacity=\"{Math.Clamp(to.A * opacity, 0f, 1f):0.###}\"/></linearGradient>\n"));
    }

    public void Rect(float x, float y, float w, float h, Color fill, float rx = 0f, Color? stroke = null, float strokeWidth = 0f)
    {
        if (w <= 0f || h <= 0f) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <rect x=\"{x:0.##}\" y=\"{y:0.##}\" width=\"{w:0.##}\" height=\"{h:0.##}\""));
        if (rx > 0f) _sb.Append(string.Create(CultureInfo.InvariantCulture, $" rx=\"{rx:0.##}\" ry=\"{rx:0.##}\""));
        AppendFill(fill);
        if (stroke.HasValue && strokeWidth > 0f) AppendStroke(stroke.Value, strokeWidth);
        _sb.AppendLine("/>");
    }

    public void Circle(float cx, float cy, float r, Color? fill, Color? stroke = null, float strokeWidth = 0f)
    {
        if (r <= 0f) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <circle cx=\"{cx:0.##}\" cy=\"{cy:0.##}\" r=\"{r:0.##}\""));
        if (fill.HasValue) AppendFill(fill.Value); else _sb.Append(" fill=\"none\"");
        if (stroke.HasValue && strokeWidth > 0f) AppendStroke(stroke.Value, strokeWidth);
        _sb.AppendLine("/>");
    }

    public void Line(float x1, float y1, float x2, float y2, Color stroke, float strokeWidth = 1f)
    {
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <line x1=\"{x1:0.##}\" y1=\"{y1:0.##}\" x2=\"{x2:0.##}\" y2=\"{y2:0.##}\""));
        AppendStroke(stroke, strokeWidth);
        _sb.AppendLine("/>");
    }

    public void Path(string d, Color? fill, Color? stroke = null, float strokeWidth = 0f, string? dashArray = null, string? fillGradientId = null)
    {
        if (string.IsNullOrEmpty(d)) return;
        _sb.Append("  <path d=\"").Append(d).Append('"');
        if (!string.IsNullOrEmpty(fillGradientId))
        {
            _sb.Append(" fill=\"url(#").Append(AdvChartExport.EscapeXml(fillGradientId)).Append(")\"");
        }
        else if (fill.HasValue)
        {
            AppendFill(fill.Value);
        }
        else
        {
            _sb.Append(" fill=\"none\"");
        }
        if (stroke.HasValue && strokeWidth > 0f)
        {
            AppendStroke(stroke.Value, strokeWidth);
            if (!string.IsNullOrEmpty(dashArray))
            {
                _sb.Append(" stroke-dasharray=\"").Append(dashArray).Append('"');
            }
        }
        _sb.AppendLine("/>");
    }

    public void Text(float x, float y, string? text, float size, Color fill, string anchor = "start", int weight = 400)
    {
        if (string.IsNullOrEmpty(text)) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <text x=\"{x:0.##}\" y=\"{y:0.##}\" font-family=\"{FontFamily}\" font-size=\"{size:0.##}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\""));
        AppendFill(fill);
        _sb.Append('>').Append(AdvChartExport.EscapeXml(text)).AppendLine("</text>");
    }

    public static string AnnularSectorPathD(float cx, float cy, float rInner, float rOuter, double startRad, double endRad)
    {
        double sweep = endRad - startRad;
        if (sweep <= 1e-5 || rOuter <= rInner) return string.Empty;
        double clamped = Math.Min(sweep, Math.PI * 2.0 - 0.001);
        double e = startRad + clamped;
        int large = clamped > Math.PI ? 1 : 0;

        float ox0 = cx + (float)Math.Cos(startRad) * rOuter;
        float oy0 = cy + (float)Math.Sin(startRad) * rOuter;
        float ox1 = cx + (float)Math.Cos(e) * rOuter;
        float oy1 = cy + (float)Math.Sin(e) * rOuter;
        float ix1 = cx + (float)Math.Cos(e) * rInner;
        float iy1 = cy + (float)Math.Sin(e) * rInner;
        float ix0 = cx + (float)Math.Cos(startRad) * rInner;
        float iy0 = cy + (float)Math.Sin(startRad) * rInner;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"M {ox0:0.##} {oy0:0.##} A {rOuter:0.##} {rOuter:0.##} 0 {large} 1 {ox1:0.##} {oy1:0.##} L {ix1:0.##} {iy1:0.##} A {rInner:0.##} {rInner:0.##} 0 {large} 0 {ix0:0.##} {iy0:0.##} Z");
    }

    public override string ToString()
    {
        if (!_closed)
        {
            _closed = true;
            _sb.AppendLine("</svg>");
        }
        string defsBlock = _defs.Length > 0 ? "  <defs>\n" + _defs + "  </defs>\n" : string.Empty;
        return _sb.ToString().Replace("__DEFS_SLOT__", defsBlock, StringComparison.Ordinal);
    }

    private void AppendFill(Color fill)
    {
        _sb.Append(" fill=\"").Append(AdvChartExport.ToHex(fill)).Append('"');
        if (fill.A < 0.999f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" fill-opacity=\"{Math.Clamp(fill.A, 0f, 1f):0.###}\""));
        }
    }

    private void AppendStroke(Color stroke, float width)
    {
        _sb.Append(" stroke=\"").Append(AdvChartExport.ToHex(stroke)).Append('"');
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $" stroke-width=\"{width:0.##}\""));
        if (stroke.A < 0.999f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" stroke-opacity=\"{Math.Clamp(stroke.A, 0f, 1f):0.###}\""));
        }
    }
}

internal sealed class AdvPngCanvas
{
    private const int MaxStoredBlockSize = 65535;
    private static readonly byte[] s_pngSig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] s_ihdr = [(byte)'I', (byte)'H', (byte)'D', (byte)'R'];
    private static readonly byte[] s_idat = [(byte)'I', (byte)'D', (byte)'A', (byte)'T'];
    private static readonly byte[] s_iend = [(byte)'I', (byte)'E', (byte)'N', (byte)'D'];
    private static readonly uint[] s_crcTable = BuildCrcTable();
    private static readonly byte[] s_blank = [0, 0, 0, 0, 0, 0, 0];

    private readonly byte[] _pixels;

    public int Width { get; }
    public int Height { get; }

    public AdvPngCanvas(int width, int height, Color bg)
    {
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        _pixels = new byte[checked(Width * Height * 4)];
        byte r = ToByte(bg.R), g = ToByte(bg.G), b = ToByte(bg.B), a = ToByte(bg.A);
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            _pixels[i] = r; _pixels[i + 1] = g; _pixels[i + 2] = b; _pixels[i + 3] = a;
        }
    }

    public void FillRoundedRect(float x, float y, float w, float h, float radius, Color color)
    {
        if (w <= 0f || h <= 0f || color.A <= 0.001f) return;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(w, h) * 0.5f);
        int x0 = Math.Clamp((int)MathF.Floor(x - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h + 1f), 0, Height);
        float hw = w * 0.5f, hh = h * 0.5f, cx = x + hw, cy = y + hh;

        for (int py = y0; py < y1; py++)
        {
            float dy = MathF.Abs(py + 0.5f - cy) - (hh - r);
            for (int px = x0; px < x1; px++)
            {
                float dx = MathF.Abs(px + 0.5f - cx) - (hw - r);
                float ox = MathF.Max(dx, 0f), oy = MathF.Max(dy, 0f);
                float dist = MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(dx, dy), 0f) - r;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f) Blend(px, py, color, cov);
            }
        }
    }

    public void StrokeRoundedRect(float x, float y, float w, float h, float radius, float strokeWidth, Color color)
    {
        if (w <= 0f || h <= 0f || strokeWidth <= 0f || color.A <= 0.001f) return;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(w, h) * 0.5f);
        float half = strokeWidth * 0.5f;
        int x0 = Math.Clamp((int)MathF.Floor(x - half - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y - half - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w + half + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h + half + 1f), 0, Height);
        float hw = w * 0.5f, hh = h * 0.5f, cx = x + hw, cy = y + hh;

        for (int py = y0; py < y1; py++)
        {
            float dy = MathF.Abs(py + 0.5f - cy) - (hh - r);
            for (int px = x0; px < x1; px++)
            {
                float dx = MathF.Abs(px + 0.5f - cx) - (hw - r);
                float ox = MathF.Max(dx, 0f), oy = MathF.Max(dy, 0f);
                float dist = MathF.Abs(MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(dx, dy), 0f) - r) - half;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f) Blend(px, py, color, cov);
            }
        }
    }

    public void FillCircle(float cx, float cy, float radius, Color color)
    {
        if (radius <= 0f || color.A <= 0.001f) return;
        int x0 = Math.Clamp((int)MathF.Floor(cx - radius - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - radius - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + radius + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + radius + 1f), 0, Height);
        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float cov = Math.Clamp(0.5f - (MathF.Sqrt(dx * dx + dy * dy) - radius), 0f, 1f);
                if (cov > 0.004f) Blend(px, py, color, cov);
            }
        }
    }

    public void StrokeCircle(float cx, float cy, float radius, float strokeWidth, Color color)
    {
        if (radius <= 0f || strokeWidth <= 0f || color.A <= 0.001f) return;
        float half = strokeWidth * 0.5f;
        float pad = radius + half + 1f;
        int x0 = Math.Clamp((int)MathF.Floor(cx - pad), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - pad), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + pad), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + pad), 0, Height);
        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float dist = MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - radius) - half;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f) Blend(px, py, color, cov);
            }
        }
    }

    public void DrawLine(float x0, float y0, float x1, float y1, float strokeWidth, Color color)
    {
        if (strokeWidth <= 0f || color.A <= 0.001f) return;
        float vx = x1 - x0, vy = y1 - y0, lenSq = vx * vx + vy * vy, half = strokeWidth * 0.5f;
        int minX = Math.Clamp((int)MathF.Floor(MathF.Min(x0, x1) - half - 1f), 0, Width);
        int minY = Math.Clamp((int)MathF.Floor(MathF.Min(y0, y1) - half - 1f), 0, Height);
        int maxX = Math.Clamp((int)MathF.Ceiling(MathF.Max(x0, x1) + half + 1f), 0, Width);
        int maxY = Math.Clamp((int)MathF.Ceiling(MathF.Max(y0, y1) + half + 1f), 0, Height);

        for (int py = minY; py < maxY; py++)
        {
            for (int px = minX; px < maxX; px++)
            {
                float wx = px + 0.5f - x0, wy = py + 0.5f - y0;
                float t = lenSq > 1e-6f ? Math.Clamp((wx * vx + wy * vy) / lenSq, 0f, 1f) : 0f;
                float dx = wx - t * vx, dy = wy - t * vy;
                float cov = Math.Clamp(0.5f - (MathF.Sqrt(dx * dx + dy * dy) - half), 0f, 1f);
                if (cov > 0.004f) Blend(px, py, color, cov);
            }
        }
    }

    public void FillPolygon(ReadOnlySpan<float> xs, ReadOnlySpan<float> ys, Color color)
    {
        if (xs.Length < 3 || xs.Length != ys.Length || color.A <= 0.001f) return;
        float minX = xs[0], maxX = xs[0], minY = ys[0], maxY = ys[0];
        for (int i = 1; i < xs.Length; i++)
        {
            if (xs[i] < minX) minX = xs[i];
            if (xs[i] > maxX) maxX = xs[i];
            if (ys[i] < minY) minY = ys[i];
            if (ys[i] > maxY) maxY = ys[i];
        }
        int x0 = Math.Clamp((int)MathF.Floor(minX), 0, Width);
        int x1 = Math.Clamp((int)MathF.Ceiling(maxX), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(minY), 0, Height);
        int y1 = Math.Clamp((int)MathF.Ceiling(maxY), 0, Height);

        for (int py = y0; py < y1; py++)
        {
            float cy = py + 0.5f;
            for (int px = x0; px < x1; px++)
            {
                float cx = px + 0.5f;
                bool inside = false;
                for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                {
                    float yi = ys[i], yj = ys[j];
                    if ((yi > cy) != (yj > cy))
                    {
                        float xCross = (xs[j] - xs[i]) * (cy - yi) / (yj - yi) + xs[i];
                        if (cx < xCross) inside = !inside;
                    }
                }
                if (inside) Blend(px, py, color, 1f);
            }
        }
    }

    public void FillAnnularSector(float cx, float cy, float rInner, float rOuter, double startRad, double endRad, Color color)
    {
        double span = endRad - startRad;
        if (rOuter <= rInner || span <= 1e-4 || color.A <= 0.001f) return;
        float pad = rOuter + 1f;
        int x0 = Math.Clamp((int)MathF.Floor(cx - pad), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - pad), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + pad), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + pad), 0, Height);
        const double Tau = Math.PI * 2.0;

        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float r = MathF.Sqrt(dx * dx + dy * dy);
                float radialDist = MathF.Max(rInner - r, r - rOuter);
                if (radialDist > 1f) continue;

                double rel = Math.Atan2(dy, dx) - startRad;
                while (rel < 0.0) rel += Tau;
                while (rel >= Tau) rel -= Tau;
                if (rel <= span || span >= Tau - 1e-4)
                {
                    float cov = Math.Clamp(0.5f - radialDist, 0f, 1f);
                    if (cov > 0.004f) Blend(px, py, color, cov);
                }
            }
        }
    }

    public void DrawText(string? text, float x, float y, Color color, int align = 0)
    {
        if (string.IsNullOrEmpty(text) || color.A <= 0.001f) return;
        int ox = (int)MathF.Round(align switch { 1 => x - (text.Length * 6 - 1) * 0.5f, 2 => x - (text.Length * 6 - 1), _ => x });
        int oy = (int)MathF.Round(y);
        for (int i = 0; i < text.Length; i++)
        {
            byte[] glyph = GetGlyph(text[i]);
            int gx = ox + i * 6;
            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                if (bits == 0) continue;
                int py = oy + row;
                if ((uint)py >= (uint)Height) continue;
                for (int col = 0; col < 5; col++)
                {
                    if ((bits & (1 << (4 - col))) == 0) continue;
                    int px = gx + col;
                    if ((uint)px < (uint)Width) Blend(px, py, color, 1f);
                }
            }
        }
    }

    public byte[] ToPngBytes()
    {
        int stride = checked(Width * 4);
        int rawStride = 1 + stride;
        int rawLen = checked(rawStride * Height);
        var raw = new byte[rawLen];
        for (int y = 0; y < Height; y++)
        {
            raw[y * rawStride] = 0;
            _pixels.AsSpan(y * stride, stride).CopyTo(raw.AsSpan(y * rawStride + 1, stride));
        }

        int blockCount = Math.Max(1, (rawLen + MaxStoredBlockSize - 1) / MaxStoredBlockSize);
        var zlib = new byte[2 + rawLen + blockCount * 5 + 4];
        int pos = 0;
        zlib[pos++] = 0x78;
        zlib[pos++] = 0x01;
        int remaining = rawLen, srcOff = 0;
        while (true)
        {
            int chunk = Math.Min(remaining, MaxStoredBlockSize);
            remaining -= chunk;
            zlib[pos++] = remaining == 0 ? (byte)0x01 : (byte)0x00;
            ushort len = (ushort)chunk, nlen = (ushort)~len;
            zlib[pos++] = (byte)(len & 0xFF); zlib[pos++] = (byte)(len >> 8);
            zlib[pos++] = (byte)(nlen & 0xFF); zlib[pos++] = (byte)(nlen >> 8);
            if (chunk > 0) { raw.AsSpan(srcOff, chunk).CopyTo(zlib.AsSpan(pos, chunk)); pos += chunk; srcOff += chunk; }
            if (remaining == 0) break;
        }
        BinaryPrimitives.WriteUInt32BigEndian(zlib.AsSpan(pos, 4), Adler32(raw));
        pos += 4;

        var png = new byte[s_pngSig.Length + 25 + (12 + pos) + 12];
        using var ms = new MemoryStream(png, writable: true);
        ms.Write(s_pngSig);
        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)Height);
        ihdr[8] = 8; ihdr[9] = 6;
        WriteChunk(ms, s_ihdr, ihdr);
        WriteChunk(ms, s_idat, zlib.AsSpan(0, pos));
        WriteChunk(ms, s_iend, ReadOnlySpan<byte>.Empty);
        return png;
    }

    private void Blend(int px, int py, Color src, float coverage)
    {
        float sa = Math.Clamp(src.A * coverage, 0f, 1f);
        if (sa <= 0.001f) return;
        int i = (py * Width + px) * 4;
        float dr = _pixels[i] / 255f, dg = _pixels[i + 1] / 255f, db = _pixels[i + 2] / 255f, da = _pixels[i + 3] / 255f;
        float outA = sa + da * (1f - sa);
        if (outA <= 0.0001f) return;
        _pixels[i] = ToByte((src.R * sa + dr * da * (1f - sa)) / outA);
        _pixels[i + 1] = ToByte((src.G * sa + dg * da * (1f - sa)) / outA);
        _pixels[i + 2] = ToByte((src.B * sa + db * da * (1f - sa)) / outA);
        _pixels[i + 3] = ToByte(outA);
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);

    private static void WriteChunk(Stream stream, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> buf4 = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf4, (uint)data.Length);
        stream.Write(buf4);
        stream.Write(type);
        if (!data.IsEmpty) stream.Write(data);
        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, type);
        crc = UpdateCrc(crc, data);
        BinaryPrimitives.WriteUInt32BigEndian(buf4, crc ^ 0xFFFFFFFFu);
        stream.Write(buf4);
    }

    private static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < data.Length; i++) crc = s_crcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static uint Adler32(ReadOnlySpan<byte> data)
    {
        const uint Mod = 65521;
        uint s1 = 1, s2 = 0;
        for (int i = 0; i < data.Length; i++)
        {
            s1 += data[i]; if (s1 >= Mod) s1 -= Mod;
            s2 += s1; if (s2 >= Mod) s2 -= Mod;
        }
        return (s2 << 16) | s1;
    }

    private static byte[] GetGlyph(char ch) => char.ToUpperInvariant(ch) switch
    {
        'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
        'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        'J' => [0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C],
        'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        'N' => [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
        'O' => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'P' => [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
        'Q' => [0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D],
        'R' => [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
        'S' => [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
        'T' => [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
        'U' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'V' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
        'W' => [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
        'X' => [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
        'Y' => [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
        'Z' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
        '0' => [0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E],
        '1' => [0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E],
        '2' => [0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F],
        '3' => [0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E],
        '4' => [0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02],
        '5' => [0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E],
        '6' => [0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E],
        '7' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08],
        '8' => [0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E],
        '9' => [0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C],
        '-' or '−' => [0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00],
        '.' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C],
        ',' => [0x00, 0x00, 0x00, 0x00, 0x04, 0x04, 0x08],
        ':' => [0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00],
        '/' => [0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10],
        '%' => [0x19, 0x19, 0x02, 0x04, 0x08, 0x13, 0x13],
        _ => s_blank,
    };
}
