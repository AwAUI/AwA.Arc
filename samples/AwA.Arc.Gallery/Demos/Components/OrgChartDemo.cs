using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class OrgChartDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("org-chart", BuildSpec);

    private static readonly OrgNode[] s_nodes =
    [
        new("ceo", null, "Alice Chen", "Chief Executive Officer"),
        new("vp-eng", "ceo", "Bob Patel", "VP Engineering"),
        new("vp-des", "ceo", "Eve Novak", "Head of Design"),
        new("em", "vp-eng", "Carol Kim", "Platform Lead"),
        new("ic", "em", "Dan Rivera", "Staff Engineer"),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Interactive org hierarchy",
                    "Expand/collapse subtrees, pan/zoom/fit-to-view, highlight search matches, drag-to-reparent with cycle detection, and export XML-escaped SVG.",
                    toasts => new OrgChart
                    {
                        Class = "w-full",
                        Nodes = s_nodes,
                        Height = 380.0,
                        OnReparent = e => toasts.Show(new ToastOptions
                        {
                            Title = "Reparented node",
                            Description = $"{e.NodeId} -> {e.NewParentId ?? "root"}",
                            DurationMs = 1800,
                        }),
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new OrgChart
                    {
                        Nodes = nodes,
                        Orientation = OrgChartOrientation.TopToBottom,
                        AllowReparent = true,
                        Height = 380.0,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Nodes", "IReadOnlyList<OrgNode>?", "null", "Hierarchical nodes linked by ParentId."),
                new("Orientation", "OrgChartOrientation", "TopToBottom", "Layout orientation."),
                new("SearchQuery", "string?", "null", "Highlights matching nodes."),
                new("AllowReparent", "bool", "true", "Enables cycle-guarded drag-to-reparent."),
                new("RenderNode", "Func<OrgNode, OrgNodeContext, Node>?", "null", "Optional custom node card template."),
            ]);
    }
}
