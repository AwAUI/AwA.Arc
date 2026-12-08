using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class WorkflowTests
{
    private static WorkflowGraph CreateSamplePipeline()
    {
        var graph = new WorkflowGraph();

        var trigger = new WorkflowNode
        {
            Id = "trigger",
            Title = "Webhook Trigger",
            Category = "Input",
            X = 40,
            Y = 120,
            State = WorkflowNodeState.Succeeded,
            Ports = [new WorkflowPort { Id = "out", Label = "Payload", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "json" }],
        };
        var transform = new WorkflowNode
        {
            Id = "transform",
            Title = "Parse JSON",
            Category = "Transform",
            X = 320,
            Y = 80,
            State = WorkflowNodeState.Running,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "json" },
                new WorkflowPort { Id = "ok", Label = "Valid", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "record" },
                new WorkflowPort { Id = "err", Label = "Error", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "error" },
            ],
        };
        var notify = new WorkflowNode
        {
            Id = "notify",
            Title = "Send Alert",
            Category = "Action",
            X = 640,
            Y = 180,
            State = WorkflowNodeState.Idle,
            Ports = [new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "record" }],
        };

        graph.AddNode(trigger);
        graph.AddNode(transform);
        graph.AddNode(notify);
        graph.Connect("trigger", "transform", "out", "in");
        graph.Connect("transform", "notify", "ok", "in");
        return graph;
    }

    [Fact]
    public void WorkflowGraph_ValidatesConnections_RejectsSelfLoopDuplicatesAndCycles()
    {
        var graph = CreateSamplePipeline();
        Assert.Equal(3, graph.Nodes.Count);
        Assert.Equal(2, graph.Edges.Count);

        // Self-loop rejected
        Assert.False(graph.CanConnect("transform", "ok", "transform", "in", out _));

        // Duplicate connection rejected
        Assert.False(graph.CanConnect("trigger", "out", "transform", "in", out _));

        // Type mismatch rejected ("error" -> "record")
        Assert.False(graph.CanConnect("transform", "err", "notify", "in", out _));

        // Cycle rejected when AllowCycles == false
        var triggerNode = graph.FindNode("trigger")!;
        triggerNode.AddPort(new WorkflowPort { Id = "loop-in", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "any" });
        var notifyNode = graph.FindNode("notify")!;
        notifyNode.AddPort(new WorkflowPort { Id = "loop-out", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "any" });

        Assert.False(graph.AllowCycles);
        Assert.False(graph.CanConnect("notify", "loop-out", "trigger", "loop-in", out _));

        // Allowed when AllowCycles == true
        graph.AllowCycles = true;
        Assert.True(graph.CanConnect("notify", "loop-out", "trigger", "loop-in", out _));
    }

    [Fact]
    public void WorkflowHistory_UndoRedoAndBatchedTransactions()
    {
        var graph = CreateSamplePipeline();
        Assert.True(graph.History.CanUndo);

        var extra = new WorkflowNode
        {
            Id = "audit",
            Title = "Audit Log",
            X = 640,
            Y = 40,
            Ports = [new WorkflowPort { Id = "in", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left }],
        };
        graph.AddNode(extra);
        Assert.Equal(4, graph.Nodes.Count);

        Assert.True(graph.History.Undo());
        Assert.Equal(3, graph.Nodes.Count);
        Assert.Null(graph.FindNode("audit"));

        Assert.True(graph.History.Redo());
        Assert.Equal(4, graph.Nodes.Count);
        Assert.NotNull(graph.FindNode("audit"));

        // Batched move transaction collapses into 1 undo step
        double origX = graph.FindNode("trigger")!.X;
        graph.History.BeginTransaction("Move nodes");
        graph.MoveNode("trigger", origX + 120, 200);
        graph.MoveNode("transform", 500, 240);
        graph.History.Commit();

        Assert.Equal(origX + 120, graph.FindNode("trigger")!.X);
        Assert.True(graph.History.Undo());
        Assert.Equal(origX, graph.FindNode("trigger")!.X);
    }

    [Fact]
    public void WorkflowAutoLayout_ArrangesLeftToRightAndTopToBottom()
    {
        var graph = CreateSamplePipeline();
        // Scramble initial positions
        graph.MoveNode("trigger", 500, 500, recordHistory: false);
        graph.MoveNode("transform", 10, 10, recordHistory: false);
        graph.MoveNode("notify", 50, 300, recordHistory: false);

        var ltr = WorkflowAutoLayout.Apply(graph, new WorkflowAutoLayoutOptions
        {
            Direction = WorkflowLayoutDirection.LeftToRight,
            SnapToGrid = true,
            GridSize = 20,
        });
        Assert.Equal(3, ltr.RankCount);
        Assert.True(graph.FindNode("trigger")!.X < graph.FindNode("transform")!.X);
        Assert.True(graph.FindNode("transform")!.X < graph.FindNode("notify")!.X);

        var ttb = WorkflowAutoLayout.Apply(graph, new WorkflowAutoLayoutOptions
        {
            Direction = WorkflowLayoutDirection.TopToBottom,
        });
        Assert.Equal(3, ttb.RankCount);
        Assert.True(graph.FindNode("trigger")!.Y < graph.FindNode("transform")!.Y);
        Assert.True(graph.FindNode("transform")!.Y < graph.FindNode("notify")!.Y);
    }

    [Fact]
    public void WorkflowGraph_ClipboardAndAotJsonRoundTrip()
    {
        var graph = CreateSamplePipeline();
        graph.SelectNode("trigger");
        graph.SelectNode("transform", additive: true);
        var copied = graph.CopySelection();
        var pasted = graph.Paste(copied, 40, 40);
        Assert.Equal(2, pasted.Count);
        Assert.Equal(5, graph.Nodes.Count);
        Assert.Equal(3, graph.Edges.Count); // internal edge between trigger & transform cloned

        string json = graph.ExportJson(indented: true);
        Assert.True(WorkflowGraph.TryImportJson(json, out var imported));
        Assert.NotNull(imported);
        Assert.Equal(graph.Nodes.Count, imported!.Nodes.Count);
        Assert.Equal(graph.Edges.Count, imported.Edges.Count);
    }

    [Fact]
    public void WorkflowCanvas_MinimapAndZoomControls_HeadlessSoftwareRender()
    {
        using var host = new ProductivityHost(1200, 720);
        var graph = CreateSamplePipeline();
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            GridStyle = WorkflowGridStyle.Dots,
            EdgeStyle = WorkflowEdgeStyle.Bezier,
            Class = "w-full h-full",
        };
        var minimap = new WorkflowMinimap { Target = canvas };
        var zoomControls = new WorkflowZoomControls { Target = canvas };

        canvas.Overlay =
        [
            new Div
            {
                Class = "absolute bottom-4 left-4",
                Children = [zoomControls],
            },
            new Div
            {
                Class = "absolute bottom-4 right-4",
                Children = [minimap],
            },
        ];

        host.Mount(new Div { Class = "w-[1200px] h-[720px] relative", Children = [canvas] });

        // Test coordinate conversion round-trip & zoom controls
        var worldPt = new Point(250f, 180f);
        var screenPt = canvas.WorldToScreen(worldPt);
        var backToWorld = canvas.ScreenToWorld(screenPt);
        Assert.InRange(Math.Abs(backToWorld.X - worldPt.X), 0f, 0.1f);
        Assert.InRange(Math.Abs(backToWorld.Y - worldPt.Y), 0f, 0.1f);

        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 4000, $"Expected WorkflowCanvas + Minimap + ZoomControls to paint, got {painted} pixels.");
    }
}
