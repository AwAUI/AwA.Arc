namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class MindMapTests
{
    private static MindMapDocument SampleDoc() => new(
        "root",
        MindMapLayoutMode.Balanced,
        [
            new("root", null, "Architecture <2026>"),
            new("a", "root", "Frontend", Order: 0),
            new("b", "root", "Backend", Order: 1),
        ]);

    [Fact]
    public void MindMap_SupportsUndoRedoInlineEditAddDeleteReparentJsonAndSvg()
    {
        var map = new MindMap { Document = SampleDoc() };
        using var host = new PlanningHost();
        host.Mount(map);

        // Add child + sibling
        string? childId = map.AddChild("a", "Components");
        Assert.NotNull(childId);
        Assert.Equal(4, map.CurrentDocument.Nodes.Count);
        Assert.True(map.CanUndo);

        string? siblingId = map.AddSibling(childId, "Tokens");
        Assert.NotNull(siblingId);
        Assert.Equal(5, map.CurrentDocument.Nodes.Count);

        // Inline edit
        map.BeginInlineEdit(childId!);
        Assert.Equal(childId, map.EditingNodeId);
        map.CommitInlineEdit("Core Components");
        Assert.Null(map.EditingNodeId);
        Assert.Equal("Core Components", map.CurrentDocument.Nodes.First(n => n.Id == childId).Text);

        // Reparent cycle guard & valid reparent
        Assert.False(map.ReparentNode("root", "a")); // cannot reparent root
        Assert.False(map.ReparentNode("a", childId!)); // cannot create cycle
        Assert.True(map.ReparentNode(childId!, "b"));
        Assert.Equal("b", map.CurrentDocument.Nodes.First(n => n.Id == childId).ParentId);

        // Undo & Redo
        Assert.True(map.Undo());
        Assert.Equal("a", map.CurrentDocument.Nodes.First(n => n.Id == childId).ParentId);
        Assert.True(map.Redo());
        Assert.Equal("b", map.CurrentDocument.Nodes.First(n => n.Id == childId).ParentId);

        // Root delete protected; subtree delete removes descendants
        Assert.False(map.DeleteNode("root"));
        Assert.True(map.DeleteNode("b"));
        Assert.DoesNotContain(map.CurrentDocument.Nodes, n => n.Id == "b" || n.Id == childId);

        // All layout modes succeed with valid bounds
        foreach (var mode in Enum.GetValues<MindMapLayoutMode>())
        {
            var (nodes, _, bounds) = MindMapEngine.ComputeLayout(map.CurrentDocument with { Layout = mode });
            Assert.NotEmpty(nodes);
            Assert.True(bounds.Width > 0 && bounds.Height > 0);
        }

        // AOT-safe JSON save/load round-trip
        string json = map.SaveJson();
        var loaded = MindMapDocument.FromJson(json);
        Assert.NotNull(loaded);
        Assert.Equal(map.CurrentDocument.Nodes.Count, loaded!.Nodes.Count);

        // SVG export with curved Bezier paths and XML escaping
        string svg = map.ExportSvg();
        Assert.StartsWith("<svg", svg, StringComparison.Ordinal);
        Assert.Contains("Architecture &lt;2026&gt;", svg, StringComparison.Ordinal);
        Assert.Contains(" C ", svg, StringComparison.Ordinal);
    }
}
