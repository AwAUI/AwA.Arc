using System.Globalization;
using System.Text.RegularExpressions;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Rows revealed by an expand animation must still be visible once it settles. Text content alone cannot tell: a row left
/// at its start frame (opacity 0 or height 0) is in the tree but blank on screen.
/// </summary>
[Collection("ArcTheme")]
public sealed class ExpandedRowsStayVisibleTests
{
    [Fact]
    public void TreeView_RevealedRowsAndFolderIcon_RestAtFullOpacityAndSize()
    {
        using var host = Mount(new TreeView
        {
            Items =
            [
                new TreeNodeItem("styles", "styles", Children:
                [
                    new TreeNodeItem("tokens", "tokens.css"),
                    new TreeNodeItem("theme", "theme.css"),
                ]),
            ],
        });

        host.Click(host.FindAllBySlot("arc-tree-item").Single());
        Settle(host);

        var rows = host.FindAllBySlot("arc-tree-item");
        Assert.Equal(3, rows.Count);
        Assert.All(rows, AssertVisible);
        foreach (var element in host.FindAllBySlot("arc-tree-row").SelectMany(Descendants))
        {
            var scale = Regex.Match(Effective(element, "transform") ?? "", @"scale\(([\d.]+)\)");
            Assert.True(!scale.Success || Parse(scale.Groups[1].Value) > 0.99, "An icon stayed at its pop start scale.");
        }
    }

    [Fact]
    public void JsonViewer_RevealedRows_RestVisible()
    {
        using var host = Mount(new JsonViewer { Json = """{"meta":{"version":1,"stable":true}}""", InitialExpandDepth = 1 });
        host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("\"meta\"", StringComparison.Ordinal)).Single());
        Settle(host);
        AssertVisible(Leaf(host, "\"version\""));
        AssertVisible(Leaf(host, "\"stable\""));
    }

    [Fact]
    public void TreeTable_RevealedRows_RestVisible()
    {
        static Dictionary<string, string> Name(string value) => new() { ["name"] = value };
        using var host = Mount(new TreeTable
        {
            Columns = [new TreeTableColumn("name", "Name")],
            Rows = [new TreeTableRow("eng", Name("Engineering"), [new TreeTableRow("web", Name("Web team")), new TreeTableRow("ios", Name("iOS team"))])],
        });
        host.Click(host.FindBySlot("arc-tree-table-toggle")!);
        Settle(host);
        AssertVisible(Leaf(host, "Web team"));
        AssertVisible(Leaf(host, "iOS team"));
    }

    private static ArcTestHost Mount(Node node)
    {
        var host = new ArcTestHost();
        host.Mount(new Div { Class = "p-6 w-[520px]", Children = [node] });
        Settle(host);
        return host;
    }

    private static void Settle(ArcTestHost host)
    {
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
    }

    private static Element Leaf(ArcTestHost host, string text)
        => host.FindAll(e => e.TextContent.Contains(text, StringComparison.Ordinal)).Last();

    private static IEnumerable<Element> Descendants(Element element)
        => element.Children.OfType<Element>().SelectMany(c => Descendants(c).Prepend(c));

    private static void AssertVisible(Element element)
    {
        Assert.True(element.GetBoundingClientRect().Height > 8f, "The row has no height.");
        for (Element? el = element; el is not null; el = el.Parent)
        {
            Assert.True(Parse(Effective(el, "opacity") ?? "1") > 0.99, $"'{el.TextContent}' rests at opacity {Effective(el, "opacity")}.");
            bool clips = Effective(el, "overflow") == "hidden";
            Assert.False(clips && Effective(el, "height") is ("0px" or "0"), $"'{el.TextContent}' is clipped to height 0.");
        }
    }

    /// <summary>The inline value in effect: a runtime override wins over the style the node was built with.</summary>
    private static string? Effective(Element element, string property)
    {
        if (element.GetStyleOverride(property) is { } value) return value;
        var match = Regex.Match(element.GetAttribute("style") ?? "", $@"(?:^|;)\s*{property}\s*:\s*([^;]+)");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
