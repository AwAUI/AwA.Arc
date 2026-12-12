using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Quota and resource utilization meter with automatic normal, warning, and danger threshold coloring.</summary>
public sealed partial class UsageMeter : Component
{
    /// <summary>Resource label shown at the top-left of the meter.</summary>
    public string? Label { get; set; }

    /// <summary>Current amount consumed.</summary>
    public double Used { get; set; }

    /// <summary>Total available capacity (default 100).</summary>
    public double Total { get; set; } = 100;

    /// <summary>Optional unit suffix appended when <see cref="FormatBytes"/> is false (for example <c>"requests"</c>).</summary>
    public string? Unit { get; set; }

    /// <summary>When true, formats <see cref="Used"/> and <see cref="Total"/> using <see cref="ArcFormatting.Bytes"/>.</summary>
    public bool FormatBytes { get; set; }

    /// <summary>Utilization ratio (0..1) at or above which the bar turns warning-colored (default 0.75).</summary>
    public double WarningThreshold { get; set; } = 0.75;

    /// <summary>Utilization ratio (0..1) at or above which the bar turns danger-colored (default 0.9).</summary>
    public double DangerThreshold { get; set; } = 0.9;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        double total = Total > 0 ? Total : 1;
        double used = Math.Max(0, double.IsNaN(Used) ? 0 : Used);
        double ratio = Math.Clamp(used / total, 0.0, 1.0);
        double percent = ratio * 100.0;

        var tone = ratio >= DangerThreshold
            ? ProgressTone.Danger
            : ratio >= WarningThreshold
                ? ProgressTone.Warning
                : ProgressTone.Accent;

        string summary;
        if (FormatBytes)
        {
            long usedBytes = (long)Math.Round(used, MidpointRounding.AwayFromZero);
            long totalBytes = (long)Math.Round(total, MidpointRounding.AwayFromZero);
            summary = ArcFormatting.Bytes(usedBytes) + " / " + ArcFormatting.Bytes(totalBytes);
        }
        else
        {
            string suffix = string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit;
            summary = ArcFormatting.Compact(used) + " / " + ArcFormatting.Compact(total) + suffix;
        }

        string badgeClass = tone switch
        {
            ProgressTone.Danger => "text-danger",
            ProgressTone.Warning => "text-warning",
            _ => "text-secondary",
        };

        var headerChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            headerChildren.Add(new UIText(Label) { Class = "text-sm font-medium text-foreground" });
        }
        headerChildren.Add(new Div
        {
            Class = "ml-auto flex items-center gap-2 text-xs tabular-nums",
            Children =
            [
                new UIText(summary) { Class = "text-secondary transition-colors" },
                new ArcRollingDigits
                {
                    Text = string.Format(CultureInfo.InvariantCulture, "{0:0}%", percent),
                    Class = ArcParts.Cn("font-semibold transition-colors", badgeClass),
                },
            ],
        });

        var root = new Div
        {
            Class = ArcParts.Cn("flex w-full flex-col gap-2", Class),
            Children =
            [
                new Div { Class = "flex items-center justify-between gap-2", Children = headerChildren },
                new Progress
                {
                    Value = percent,
                    Max = 100,
                    Tone = tone,
                    Size = ControlSize.Medium,
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-usage-meter";
        root.Attributes["data-tone"] = tone.ToString().ToLowerInvariant();
        return root;
    }
}
