using System;
using AwA.Arc.QrCode;
using AwAUI.Tailwind;

namespace AwA.Arc.Reporting;

/// <summary>Registration helper for <c>AwA.Arc.Reporting</c> controls and Tailwind stylesheet.</summary>
public static class ArcReportingControls
{
    private static bool s_registered;

    /// <summary>Idempotently registers <c>AwA.Arc.Reporting</c> styles and prerequisite Arc packages.</summary>
    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcQrCodeControls.Register();
        ArcReportingTailwind.Register();
    }
}

/// <summary>Supported output formats for report export.</summary>
public enum ReportExportFormat
{
    Pdf = 0,
    Html = 1,
    Csv = 2,
    Xlsx = 3,
}

internal static class ReportUiParts
{
    internal static string Cn(string? a, string? b = null, string? c = null, string? d = null)
        => TailwindMerge.Cn(a, b, c, d);
}
