using System;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>
/// Contract implemented by chart controls that support standalone SVG and pure-C# PNG export.
/// </summary>
public interface IChartExportable
{
    /// <summary>Exports the chart's current visual state as a standalone SVG document string.</summary>
    string ExportSvg(int width = 0, int height = 0);

    /// <summary>Exports the chart's current visual state as RFC 2083 PNG bytes (zero native dependencies, AOT-safe).</summary>
    byte[] ExportPng(int width = 0, int height = 0);
}

/// <summary>
/// Unified AOT-safe SVG and zero-dependency pure-C# PNG export entry points for Arc charts.
/// </summary>
public static class ArcChartExporter
{
    /// <summary>Exports <paramref name="chart"/> as a standalone SVG string.</summary>
    public static string ExportSvg(IChartExportable chart, int width = 0, int height = 0)
    {
        ArgumentNullException.ThrowIfNull(chart);
        return chart.ExportSvg(width, height);
    }

    /// <summary>Exports <paramref name="chart"/> as RFC 2083 PNG bytes.</summary>
    public static byte[] ExportPng(IChartExportable chart, int width = 0, int height = 0)
    {
        ArgumentNullException.ThrowIfNull(chart);
        return chart.ExportPng(width, height);
    }

    /// <summary>Resolves a positive integer canvas dimension from requested, preferred, and fallback sizes.</summary>
    internal static (int Width, int Height) ResolveSize(int requestedW, int requestedH, float defaultW, float defaultH)
    {
        int w = requestedW > 0 ? Math.Clamp(requestedW, 64, 4096) : Math.Clamp((int)MathF.Round(defaultW), 64, 4096);
        int h = requestedH > 0 ? Math.Clamp(requestedH, 48, 4096) : Math.Clamp((int)MathF.Round(defaultH), 48, 4096);
        return (w, h);
    }

    /// <summary>Formats a <see cref="Color"/> as an uppercase <c>#RRGGBB</c> string.</summary>
    internal static string ToHex(Color c)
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

    /// <summary>Escapes arbitrary text for safe inclusion inside SVG attributes and element bodies.</summary>
    internal static string EscapeXml(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            switch (ch)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }
}

/// <summary>Lightweight allocation-friendly standalone SVG builder for chart exports.</summary>
internal sealed class ChartSvgWriter
{
    private const string FontFamily = "Geist, Inter, -apple-system, BlinkMacSystemFont, sans-serif";
    private readonly StringBuilder _sb = new(2048);
    private readonly StringBuilder _defs = new(256);
    private bool _closed;

    public int Width { get; }
    public int Height { get; }

    public ChartSvgWriter(int width, int height, string? title, Color background, Color? borderColor = null, float cornerRadius = 10f)
    {
        Width = width;
        Height = height;

        _sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"");
        _sb.Append(width.ToString(CultureInfo.InvariantCulture));
        _sb.Append("\" height=\"");
        _sb.Append(height.ToString(CultureInfo.InvariantCulture));
        _sb.Append("\" viewBox=\"0 0 ");
        _sb.Append(width.ToString(CultureInfo.InvariantCulture));
        _sb.Append(' ');
        _sb.Append(height.ToString(CultureInfo.InvariantCulture));
        _sb.Append("\" role=\"img\"");
        if (!string.IsNullOrEmpty(title))
        {
            _sb.Append(" aria-label=\"");
            _sb.Append(ArcChartExporter.EscapeXml(title));
            _sb.Append('"');
        }
        _sb.AppendLine(">");

        if (!string.IsNullOrEmpty(title))
        {
            _sb.Append("  <title>");
            _sb.Append(ArcChartExporter.EscapeXml(title));
            _sb.AppendLine("</title>");
        }

        // Placeholder replaced when ToString() emits collected <defs>.
        _sb.Append("__DEFS_SLOT__");

        Rect(0f, 0f, width, height, background, cornerRadius, borderColor, borderColor.HasValue ? 1f : 0f);
    }

    public void AddLinearGradient(string id, float x1Pct, float y1Pct, float x2Pct, float y2Pct, ReadOnlySpan<(float Offset, Color Color)> stops)
    {
        _defs.Append("    <linearGradient id=\"");
        _defs.Append(ArcChartExporter.EscapeXml(id));
        _defs.Append(string.Create(CultureInfo.InvariantCulture, $"\" x1=\"{x1Pct:0.#}%\" y1=\"{y1Pct:0.#}%\" x2=\"{x2Pct:0.#}%\" y2=\"{y2Pct:0.#}%\">"));
        _defs.AppendLine();
        for (int i = 0; i < stops.Length; i++)
        {
            var (offset, color) = stops[i];
            _defs.Append(string.Create(CultureInfo.InvariantCulture, $"      <stop offset=\"{Math.Clamp(offset, 0f, 1f) * 100f:0.##}%\" stop-color=\"{ArcChartExporter.ToHex(color)}\""));
            if (color.A < 0.999f)
            {
                _defs.Append(string.Create(CultureInfo.InvariantCulture, $" stop-opacity=\"{Math.Clamp(color.A, 0f, 1f):0.###}\""));
            }
            _defs.AppendLine("/>");
        }
        _defs.AppendLine("    </linearGradient>");
    }

    public void Rect(float x, float y, float w, float h, Color fill, float rx = 0f, Color? stroke = null, float strokeWidth = 0f)
    {
        if (w <= 0f || h <= 0f) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <rect x=\"{x:0.##}\" y=\"{y:0.##}\" width=\"{w:0.##}\" height=\"{h:0.##}\""));
        if (rx > 0f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" rx=\"{rx:0.##}\" ry=\"{rx:0.##}\""));
        }
        AppendFillAndOpacity(fill);
        if (stroke.HasValue && strokeWidth > 0f)
        {
            AppendStroke(stroke.Value, strokeWidth);
        }
        _sb.AppendLine("/>");
    }

    public void RectUrlFill(float x, float y, float w, float h, string gradientId, float rx = 0f, Color? stroke = null, float strokeWidth = 0f)
    {
        if (w <= 0f || h <= 0f) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <rect x=\"{x:0.##}\" y=\"{y:0.##}\" width=\"{w:0.##}\" height=\"{h:0.##}\""));
        if (rx > 0f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" rx=\"{rx:0.##}\" ry=\"{rx:0.##}\""));
        }
        _sb.Append(" fill=\"url(#").Append(ArcChartExporter.EscapeXml(gradientId)).Append(")\"");
        if (stroke.HasValue && strokeWidth > 0f)
        {
            AppendStroke(stroke.Value, strokeWidth);
        }
        _sb.AppendLine("/>");
    }

    public void Line(float x1, float y1, float x2, float y2, Color stroke, float strokeWidth = 1f, string? dashArray = null, bool roundCap = false)
    {
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <line x1=\"{x1:0.##}\" y1=\"{y1:0.##}\" x2=\"{x2:0.##}\" y2=\"{y2:0.##}\""));
        AppendStroke(stroke, strokeWidth, dashArray, roundCap);
        _sb.AppendLine("/>");
    }

    public void Circle(float cx, float cy, float r, Color? fill, Color? stroke = null, float strokeWidth = 0f)
    {
        if (r <= 0f) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <circle cx=\"{cx:0.##}\" cy=\"{cy:0.##}\" r=\"{r:0.##}\""));
        if (fill.HasValue)
        {
            AppendFillAndOpacity(fill.Value);
        }
        else
        {
            _sb.Append(" fill=\"none\"");
        }
        if (stroke.HasValue && strokeWidth > 0f)
        {
            AppendStroke(stroke.Value, strokeWidth);
        }
        _sb.AppendLine("/>");
    }

    public void Path(string d, Color? fill, Color? stroke = null, float strokeWidth = 0f, string? dashArray = null, bool roundCap = false)
    {
        if (string.IsNullOrEmpty(d)) return;
        _sb.Append("  <path d=\"").Append(d).Append('"');
        if (fill.HasValue)
        {
            AppendFillAndOpacity(fill.Value);
        }
        else
        {
            _sb.Append(" fill=\"none\"");
        }
        if (stroke.HasValue && strokeWidth > 0f)
        {
            AppendStroke(stroke.Value, strokeWidth, dashArray, roundCap);
        }
        _sb.AppendLine("/>");
    }

    public void PathUrlFill(string d, string gradientId)
    {
        if (string.IsNullOrEmpty(d)) return;
        _sb.Append("  <path d=\"").Append(d).Append("\" fill=\"url(#").Append(ArcChartExporter.EscapeXml(gradientId)).AppendLine(")\"/>");
    }

    public void Text(
        float x,
        float y,
        string? text,
        float fontSize,
        Color fill,
        string anchor = "start",
        int fontWeight = 400,
        bool tabular = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $"  <text x=\"{x:0.##}\" y=\"{y:0.##}\" font-family=\"{FontFamily}\" font-size=\"{fontSize:0.##}\" font-weight=\"{fontWeight}\" text-anchor=\"{anchor}\""));
        if (tabular)
        {
            _sb.Append(" font-variant-numeric=\"tabular-nums\"");
        }
        AppendFillAndOpacity(fill);
        _sb.Append('>');
        _sb.Append(ArcChartExporter.EscapeXml(text));
        _sb.AppendLine("</text>");
    }

    public static string ArcPathD(float cx, float cy, float r, double startRad, double sweepRad)
    {
        if (Math.Abs(sweepRad) <= 1e-5 || r <= 0f) return string.Empty;
        double clamped = Math.Clamp(sweepRad, -(Math.PI * 2.0 - 0.001), Math.PI * 2.0 - 0.001);
        double endRad = startRad + clamped;
        float x0 = cx + (float)Math.Cos(startRad) * r;
        float y0 = cy + (float)Math.Sin(startRad) * r;
        float x1 = cx + (float)Math.Cos(endRad) * r;
        float y1 = cy + (float)Math.Sin(endRad) * r;
        int large = Math.Abs(clamped) > Math.PI ? 1 : 0;
        int sweep = clamped >= 0 ? 1 : 0;
        return string.Create(CultureInfo.InvariantCulture, $"M {x0:0.##} {y0:0.##} A {r:0.##} {r:0.##} 0 {large} {sweep} {x1:0.##} {y1:0.##}");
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
        string raw = _sb.ToString();
        string defsBlock = _defs.Length > 0
            ? "  <defs>\n" + _defs + "  </defs>\n"
            : string.Empty;
        return raw.Replace("__DEFS_SLOT__", defsBlock, StringComparison.Ordinal);
    }

    private void AppendFillAndOpacity(Color fill)
    {
        _sb.Append(" fill=\"").Append(ArcChartExporter.ToHex(fill)).Append('"');
        if (fill.A < 0.999f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" fill-opacity=\"{Math.Clamp(fill.A, 0f, 1f):0.###}\""));
        }
    }

    private void AppendStroke(Color stroke, float width, string? dashArray = null, bool roundCap = false)
    {
        _sb.Append(" stroke=\"").Append(ArcChartExporter.ToHex(stroke)).Append('"');
        _sb.Append(string.Create(CultureInfo.InvariantCulture, $" stroke-width=\"{width:0.##}\""));
        if (stroke.A < 0.999f)
        {
            _sb.Append(string.Create(CultureInfo.InvariantCulture, $" stroke-opacity=\"{Math.Clamp(stroke.A, 0f, 1f):0.###}\""));
        }
        if (!string.IsNullOrEmpty(dashArray))
        {
            _sb.Append(" stroke-dasharray=\"").Append(dashArray).Append('"');
        }
        if (roundCap)
        {
            _sb.Append(" stroke-linecap=\"round\" stroke-linejoin=\"round\"");
        }
    }
}
