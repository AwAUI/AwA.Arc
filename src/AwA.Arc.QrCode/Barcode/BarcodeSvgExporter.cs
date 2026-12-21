using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Barcode;

/// <summary>SVG export options for <see cref="BarcodeData"/>.</summary>
public sealed record BarcodeSvgOptions
{
    public static BarcodeSvgOptions Default { get; } = new();
    public int QuietZoneModules { get; init; } = 10;
    public int BarHeight { get; init; } = 60;
    public string ForegroundColor { get; init; } = "#000000";
    public string? BackgroundColor { get; init; } = "#FFFFFF";
    public bool IncludeText { get; init; } = true;
    public BarcodeTextAlignment TextAlignment { get; init; } = BarcodeTextAlignment.Center;
    public double TextScale { get; init; } = 1.0;
}

/// <summary>Pure .NET SVG exporter for 1D <see cref="BarcodeData"/>.</summary>
public static class BarcodeSvgExporter
{
    public static string ToSvg(BarcodeData barcode, BarcodeSvgOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(barcode);
        var opts = options ?? BarcodeSvgOptions.Default;
        int quiet = Math.Clamp(opts.QuietZoneModules, 0, 64);
        int barH = Math.Clamp(opts.BarHeight, 8, 512);
        int totalW = barcode.ModuleCount + quiet * 2;
        double textScale = Math.Clamp(opts.TextScale, 0.6, 2.0);
        int textAreaH = opts.IncludeText && !string.IsNullOrEmpty(barcode.DisplayText)
            ? (int)Math.Ceiling(14.0 * textScale)
            : 0;
        int totalH = barH + textAreaH;

        var sb = new StringBuilder(256 + barcode.ModuleCount * 4);
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {totalW} {totalH}\" shape-rendering=\"crispEdges\">\n");

        if (!string.IsNullOrEmpty(opts.BackgroundColor))
        {
            sb.Append("  <rect width=\"100%\" height=\"100%\" fill=\"");
            AppendXml(sb, opts.BackgroundColor);
            sb.Append("\"/>\n");
        }

        sb.Append("  <path fill=\"");
        AppendXml(sb, opts.ForegroundColor);
        sb.Append("\" d=\"");

        var modules = barcode.RawModules;
        int x = 0;
        while (x < modules.Length)
        {
            if (modules[x] == 0) { x++; continue; }
            int start = x;
            while (x < modules.Length && modules[x] != 0) x++;
            int len = x - start;
            sb.Append('M').Append(start + quiet).Append(",0h").Append(len).Append('v').Append(barH).Append("h-").Append(len).Append('z');
        }
        sb.Append("\"/>\n");

        if (textAreaH > 0)
        {
            double fontSize = Math.Max(6.0, 9.0 * textScale);
            (double tx, string anchor) = opts.TextAlignment switch
            {
                BarcodeTextAlignment.Left => (quiet, "start"),
                BarcodeTextAlignment.Right => (totalW - quiet, "end"),
                _ => (totalW * 0.5, "middle"),
            };
            double ty = barH + fontSize * 1.15;
            sb.Append(CultureInfo.InvariantCulture, $"  <text x=\"{tx:0.##}\" y=\"{ty:0.##}\" text-anchor=\"{anchor}\" font-family=\"monospace\" font-size=\"{fontSize:0.##}\" fill=\"");
            AppendXml(sb, opts.ForegroundColor);
            sb.Append("\">");
            AppendXml(sb, barcode.DisplayText);
            sb.Append("</text>\n");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    internal static void AppendXml(StringBuilder sb, string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '"': sb.Append("&quot;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                default: sb.Append(c); break;
            }
        }
    }
}
