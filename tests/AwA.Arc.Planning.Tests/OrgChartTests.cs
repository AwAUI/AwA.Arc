using AwAUI.UI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class OrgChartTests
{
    private static List<OrgNode> SampleNodes() =>
    [
        new("ceo", null, "Alice <CEO>", "Executive"),
        new("vp", "ceo", "Bob & Co", "Engineering"),
        new("em", "vp", "Carol", "Platform Lead"),
        new("ic", "em", "Dan", "Staff Engineer"),
        new("design", "ceo", "Eve", "Head of Design"),
    ];

    [Fact]
    public void OrgChart_EnforcesCycleGuardAndValidatesReparentAndExportsEscapedSvg()
    {
        var nodes = SampleNodes();

        // Self-parent blocked
        var selfRes = OrgChartEngine.ValidateReparent(nodes, "vp", "vp");
        Assert.False(selfRes.Succeeded);

        // Descendant cycle blocked (vp -> ic -> em -> vp!)
        var cycRes = OrgChartEngine.ValidateReparent(nodes, "vp", "ic");
        Assert.False(cycRes.Succeeded);
        Assert.Contains("cycle", cycRes.ErrorReason, StringComparison.OrdinalIgnoreCase);

        // Valid reparent (em under design) succeeds
        var (ok, updated) = OrgChartEngine.TryReparent(nodes, "em", "design");
        Assert.True(ok.Succeeded);
        Assert.Equal("design", updated.First(n => n.Id == "em").ParentId);

        // SVG export XML-escapes special characters and includes connector paths
        string svg = OrgChartEngine.ExportSvg(updated, searchQuery: "Carol");
        Assert.StartsWith("<svg", svg, StringComparison.Ordinal);
        Assert.EndsWith("</svg>", svg, StringComparison.Ordinal);
        Assert.Contains("Alice &lt;CEO&gt;", svg, StringComparison.Ordinal);
        Assert.Contains("Bob &amp; Co", svg, StringComparison.Ordinal);
        Assert.Contains("<path ", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void OrgChart_SupportsCustomTemplateSearchAndFitToView()
    {
        OrgReparentEvent? reparented = null;
        var chart = new OrgChart
        {
            Nodes = SampleNodes(),
            SearchQuery = "Dan",
            OnReparent = e => reparented = e,
            RenderNode = (node, ctx) =>
            {
                var el = new Div { Children = [new AwAUI.UI.Text(node.Title)] };
                el.Attributes["data-slot"] = ctx.IsSearchMatch ? "org-match" : "org-custom";
                return el;
            },
        };

        using var host = new PlanningHost();
        host.Mount(chart);

        Assert.Single(host.FindAllBySlot("org-match"));
        Assert.Equal(4, host.FindAllBySlot("org-custom").Count);

        chart.FitToView(800, 480);
        Assert.InRange(chart.Zoom, 0.25, 1.5);

        Assert.False(chart.TryReparentNode("ceo", "ic").Succeeded);
        Assert.True(chart.TryReparentNode("ic", "design").Succeeded);
        Assert.NotNull(reparented);
        Assert.Equal("design", reparented!.NewParentId);
    }
}
