using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Productivity.Tests.Issue24Workbench;

[Collection("ProductivityTheme")]
public sealed class Issue24WorkflowTests
{
    [Fact]
    public void WorkflowHistory_CapturesAndRestoresTitleSubtitleMetadataAndPorts()
    {
        var graph = new WorkflowGraph();
        var node = new WorkflowNode("n1", "Original Title", 10, 20, subtitle: "Old sub")
        {
            Metadata = { ["env"] = "dev", ["owner"] = "alice" },
        };
        node.AddInput("in", "Input", WorkflowPortSide.Left, "json");
        node.AddOutput("out", "Output", WorkflowPortSide.Right, "json");
        graph.AddNode(node);

        // Edit Title, Subtitle, Metadata, and Ports in one transaction
        graph.UpdateNode("n1", n =>
        {
            n.Title = "Updated Title";
            n.Subtitle = "New sub";
            n.Metadata["env"] = "prod";
            n.Metadata["tier"] = "critical";
            n.Metadata.Remove("owner");
            n.Ports[0].Label = "Payload";
            n.Ports[0].DataType = "record";
            n.AddOutput("err", "Error", WorkflowPortSide.Bottom, "error");
        }, "Edit node details");

        Assert.Equal("Updated Title", node.Title);
        Assert.Equal("New sub", node.Subtitle);
        Assert.Equal("prod", node.Metadata["env"]);
        Assert.Equal("critical", node.Metadata["tier"]);
        Assert.False(node.Metadata.ContainsKey("owner"));
        Assert.Equal(3, node.Ports.Count);
        Assert.Equal("Payload", node.Ports[0].Label);

        // Undo restores Title, Subtitle, Metadata, and Ports cleanly
        Assert.True(graph.History.Undo());
        Assert.Equal("Original Title", node.Title);
        Assert.Equal("Old sub", node.Subtitle);
        Assert.Equal("dev", node.Metadata["env"]);
        Assert.Equal("alice", node.Metadata["owner"]);
        Assert.False(node.Metadata.ContainsKey("tier"));
        Assert.Equal(2, node.Ports.Count);
        Assert.Equal("Input", node.Ports[0].Label);
        Assert.Equal("json", node.Ports[0].DataType);

        // Redo reapplies all edits cleanly
        Assert.True(graph.History.Redo());
        Assert.Equal("Updated Title", node.Title);
        Assert.Equal("New sub", node.Subtitle);
        Assert.Equal("prod", node.Metadata["env"]);
        Assert.Equal("critical", node.Metadata["tier"]);
        Assert.False(node.Metadata.ContainsKey("owner"));
        Assert.Equal(3, node.Ports.Count);
        Assert.Equal("Payload", node.Ports[0].Label);
        Assert.Equal("err", node.Ports[2].Id);
    }

    [Fact]
    public void WorkflowGraph_IconRegistry_RestoresLiveIconsOnImportAndPaste()
    {
        var registryMap = new Dictionary<string, SvgDocument>(StringComparer.Ordinal)
        {
            ["trigger"] = ArcIcons.Zap,
            ["db"] = ArcIcons.Database,
        };
        Func<string, SvgDocument?> registry = key => registryMap.TryGetValue(key, out var doc) ? doc : null;

        var graph = new WorkflowGraph { IconRegistry = registry };
        graph.AddNode(new WorkflowNode("a", "Start", 0, 0) { IconKey = "trigger", Icon = ArcIcons.Zap });
        graph.AddNode(new WorkflowNode("b", "Store", 260, 0) { IconKey = "db", Icon = ArcIcons.Database });
        graph.Connect("a", "b");

        string json = graph.ExportJson(indented: true);

        // Import without registry -> IconKey preserved, live Icon is null
        var rawImported = WorkflowGraph.ImportJson(json);
        Assert.Equal("trigger", rawImported.FindNode("a")!.IconKey);
        Assert.Null(rawImported.FindNode("a")!.Icon);

        // ResolveIcons populates live Icons retroactively
        Assert.Equal(2, rawImported.ResolveIcons(registry));
        Assert.Same(ArcIcons.Zap, rawImported.FindNode("a")!.Icon);
        Assert.Same(ArcIcons.Database, rawImported.FindNode("b")!.Icon);

        // Import with registry directly restores live Icons immediately
        var imported = WorkflowGraph.ImportJson(json, registry);
        Assert.Same(ArcIcons.Zap, imported.FindNode("a")!.Icon);
        Assert.Same(ArcIcons.Database, imported.FindNode("b")!.Icon);

        Assert.True(WorkflowGraph.TryImportJson(json, registry, out var tryImported));
        Assert.Same(ArcIcons.Zap, tryImported!.FindNode("a")!.Icon);

        // Paste restores Icon via IconRegistry even when original node is absent
        var clipData = graph.CopyNodes(["a"]);
        var fresh = new WorkflowGraph { IconRegistry = registry };
        var pasted = fresh.Paste(clipData);
        Assert.Single(pasted);
        Assert.Same(ArcIcons.Zap, pasted[0].Icon);
    }
}
