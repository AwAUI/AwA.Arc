using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AwA.Arc.Reporting;

/// <summary>RFC-4180 escaped tabular CSV exporter for reports and rendered pages.</summary>
public static class ReportCsvExporter
{
    /// <summary>Exports tabular data from a <see cref="ReportDefinition"/> and <see cref="ReportDataSource"/>.</summary>
    public static string Export(
        ReportDefinition definition,
        ReportDataSource dataSource,
        bool includeBom = false,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(dataSource);
        culture ??= CultureInfo.InvariantCulture;

        var columns = ResolveExportColumns(definition, dataSource);
        var sb = new StringBuilder();
        if (includeBom) sb.Append('\uFEFF');

        AppendRow(sb, columns.Select(static c => c.Header).ToList());
        for (int r = 0; r < dataSource.Rows.Count; r++)
        {
            var ctx = new ReportExpressionContext
            {
                CurrentRow = dataSource.Rows[r],
                GroupRows = dataSource.Rows,
                ReportRows = dataSource.Rows,
                Parameters = dataSource.Parameters,
                RowNumber = r + 1,
                Culture = culture,
            };
            var values = new List<string>(columns.Count);
            foreach ((string _, string expr, string? fmt) in columns)
            {
                values.Add(ReportExpressionEvaluator.EvaluateFormatted(expr, ctx, fmt));
            }
            AppendRow(sb, values);
        }

        return sb.ToString();
    }

    /// <summary>Exports structured rows reconstructed from <see cref="RenderedText"/> primitives.</summary>
    public static string Export(RenderedReport report, bool includeBom = false)
    {
        ArgumentNullException.ThrowIfNull(report);
        var sb = new StringBuilder();
        if (includeBom) sb.Append('\uFEFF');

        foreach (RenderedPage page in report.Pages)
        {
            var rows = page.Primitives
                .OfType<RenderedText>()
                .OrderBy(static t => Math.Round(t.YMm, 1))
                .ThenBy(static t => t.XMm)
                .GroupBy(static t => Math.Round(t.YMm, 1));
            foreach (IGrouping<double, RenderedText> line in rows)
            {
                AppendRow(sb, line.Select(static t => t.Text).ToList());
            }
        }
        return sb.ToString();
    }

    /// <summary>Encodes the CSV output as UTF-8 bytes.</summary>
    public static byte[] ExportUtf8(ReportDefinition definition, ReportDataSource dataSource, bool includeBom = false, CultureInfo? culture = null)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: includeBom).GetBytes(Export(definition, dataSource, includeBom: false, culture));

    /// <summary>Escapes a single field according to RFC 4180.</summary>
    public static string EscapeField(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        bool needsQuote = value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n');
        if (!needsQuote) return value;
        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static void AppendRow(StringBuilder sb, IReadOnlyList<string> fields)
    {
        for (int i = 0; i < fields.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(EscapeField(fields[i]));
        }
        sb.Append("\r\n");
    }

    internal static List<(string Header, string Expression, string? Format)> ResolveExportColumns(
        ReportDefinition definition,
        ReportDataSource dataSource)
    {
        // Prefer first Table element columns if present
        foreach (ReportBand band in definition.Bands)
        {
            if (!band.Visible) continue;
            foreach (ReportElement el in band.Elements)
            {
                if (el.Visible && el.Kind == ReportElementKind.Table && el.TableColumns.Count > 0)
                {
                    return el.TableColumns
                        .Select(static c => (string.IsNullOrWhiteSpace(c.Header) ? c.Expression : c.Header, c.Expression, c.Format))
                        .ToList();
                }
            }
        }

        // Next prefer Field elements inside Detail bands
        var detailFields = new List<(string Header, string Expression, string? Format)>();
        foreach (ReportBand band in definition.Bands)
        {
            if (!band.Visible || band.Kind != ReportBandKind.Detail) continue;
            foreach (ReportElement el in band.Elements.OrderBy(static e => e.XMm))
            {
                if (el.Visible && el.Kind == ReportElementKind.Field && !string.IsNullOrWhiteSpace(el.Expression))
                {
                    string header = !string.IsNullOrWhiteSpace(el.Name) ? el.Name : el.Expression.Trim('[', ']');
                    detailFields.Add((header, el.Expression, el.Format));
                }
            }
        }
        if (detailFields.Count > 0) return detailFields;

        // Fall back to distinct row field names
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cols = new List<(string Header, string Expression, string? Format)>();
        foreach (IReportRow row in dataSource.Rows)
        {
            foreach (string key in row.FieldNames)
            {
                if (seen.Add(key))
                {
                    cols.Add((key, $"[{key}]", null));
                }
            }
        }
        return cols;
    }
}
