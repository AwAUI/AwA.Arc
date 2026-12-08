using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>KPI metric card with a large tabular figure, colored trend delta pill, optional icon, and footer slot.</summary>
public sealed partial class MetricCard : Component
{
    /// <summary>Metric title displayed at the top.</summary>
    public string? Label { get; set; }

    /// <summary>Primary formatted metric figure.</summary>
    public string? Value { get; set; }

    /// <summary>Optional trend delta text (for example <c>"+12.4%"</c>).</summary>
    public string? Delta { get; set; }

    /// <summary>
    /// Trend direction for <see cref="Delta"/>: <c>true</c> renders a positive success pill with <see cref="ArcIcons.TrendingUp"/>,
    /// <c>false</c> renders a negative danger pill with <see cref="ArcIcons.TrendingDown"/>, and <c>null</c> renders a neutral pill.
    /// </summary>
    public bool? DeltaPositive { get; set; }

    /// <summary>Optional explanatory subtext beneath the figure.</summary>
    public string? Subtext { get; set; }

    /// <summary>Optional leading or corner icon displayed in a soft rounded badge.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional footer node separated by a subtle top divider.</summary>
    public Node? Footer { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root card.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        var headerChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            headerChildren.Add(new UIText(Label) { Class = "text-sm font-medium text-secondary" });
        }
        if (Icon is not null)
        {
            headerChildren.Add(new Div
            {
                Class = "ml-auto flex size-9 shrink-0 items-center justify-center rounded-control bg-surface-muted text-secondary",
                Children = [ArcParts.Glyph(Icon, "size-4 pointer-events-none")],
            });
        }

        var valueRowChildren = new NodeList();
        if (!string.IsNullOrEmpty(Value))
        {
            valueRowChildren.Add(new UIText(Value)
            {
                Class = "text-3xl font-bold leading-none tracking-tight text-foreground tabular-nums",
            });
        }

        if (!string.IsNullOrEmpty(Delta))
        {
            var deltaChildren = new NodeList();
            if (DeltaPositive == true)
            {
                deltaChildren.Add(ArcParts.Glyph(ArcIcons.TrendingUp, "size-3.5 shrink-0 pointer-events-none"));
            }
            else if (DeltaPositive == false)
            {
                deltaChildren.Add(ArcParts.Glyph(ArcIcons.TrendingDown, "size-3.5 shrink-0 pointer-events-none"));
            }
            deltaChildren.Add(new UIText(Delta) { Class = "tabular-nums" });

            string pillClass = DeltaPositive switch
            {
                true => "bg-success-subtle text-success",
                false => "bg-danger-subtle text-danger",
                null => "bg-surface-muted text-secondary",
            };

            var pill = new Div
            {
                Class = ArcParts.Cn("inline-flex items-center gap-1 rounded-pill px-2.5 py-0.5 text-xs font-semibold", pillClass),
                Children = deltaChildren,
            };
            pill.Attributes["data-slot"] = "arc-metric-delta";
            valueRowChildren.Add(pill);
        }

        var rootChildren = new NodeList();
        if (headerChildren.Count > 0)
        {
            rootChildren.Add(new Div { Class = "flex items-center justify-between gap-3", Children = headerChildren });
        }
        if (valueRowChildren.Count > 0)
        {
            rootChildren.Add(new Div { Class = "flex flex-wrap items-baseline gap-2.5", Children = valueRowChildren });
        }
        if (!string.IsNullOrEmpty(Subtext))
        {
            rootChildren.Add(new UIText(Subtext) { Class = "text-xs leading-relaxed text-muted" });
        }
        if (Footer is not null)
        {
            rootChildren.Add(new Div
            {
                Class = "mt-1 border-t border-border-subtle pt-3 text-xs text-secondary",
                Children = [Footer],
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn(
                "flex flex-col gap-3 rounded-panel border border-border bg-surface p-5 shadow-resting",
                Class),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-metric-card";
        return root;
    }
}
