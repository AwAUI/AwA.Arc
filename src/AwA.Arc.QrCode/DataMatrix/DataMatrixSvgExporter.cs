using System;
using System.Globalization;
using System.Text;
using AwA.Arc.Barcode;

namespace AwA.Arc.DataMatrix;

/// <summary>SVG export options for <see cref="DataMatrixSymbol"/>.</summary>
public sealed record DataMatrixSvgOptions
{
    public static DataMatrixSvgOptions Default { get; } = new();
    public int QuietZoneModules { get; init; } = 2;
    public string ForegroundColor { get; init; } = "#000000";
    public string? BackgroundColor { get; init; } = "#FFFFFF";
}

/// <summary>Pure .NET vector SVG exporter for <see cref="DataMatrixSymbol"/>.</summary>
public static class DataMatrixSvgExporter
{
    public static string ToSvg(DataMatrixSymbol symbol, DataMatrixSvgOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        var opts = options ?? DataMatrixSvgOptions.Default;
        int quiet = Math.Clamp(opts.QuietZoneModules, 0, 16);
        int totalW = symbol.Width + quiet * 2;
        int totalH = symbol.Height + quiet * 2;

        var sb = new StringBuilder(256 + symbol.Width * symbol.Height * 4);
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {totalW} {totalH}\" shape-rendering=\"crispEdges\">\n");

        if (!string.IsNullOrEmpty(opts.BackgroundColor))
        {
            sb.Append("  <rect width=\"100%\" height=\"100%\" fill=\"");
            BarcodeSvgExporter.AppendXml(sb, opts.BackgroundColor);
            sb.Append("\"/>\n");
        }

        sb.Append("  <path fill=\"");
        BarcodeSvgExporter.AppendXml(sb, opts.ForegroundColor);
        sb.Append("\" d=\"");

        var cells = symbol.RawCells;
        for (int y = 0; y < symbol.Height; y++)
        {
            int row = y * symbol.Width;
            int iy = y + quiet;
            int x = 0;
            while (x < symbol.Width)
            {
                if (cells[row + x] == 0) { x++; continue; }
                int start = x;
                while (x < symbol.Width && cells[row + x] != 0) x++;
                int len = x - start;
                sb.Append('M').Append(start + quiet).Append(',').Append(iy)
                    .Append('h').Append(len).Append("v1h-").Append(len).Append('z');
            }
        }

        sb.Append("\"/>\n</svg>");
        return sb.ToString();
    }
}
