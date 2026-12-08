using AwA.Arc.Dock;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DockTests
{
    private static DockWorkspace CreateSampleWorkspace()
    {
        var explorer = new DockPane("explorer", "Explorer", () => new UIText("Project tree")) { PreferredEdge = DockEdge.Left };
        var outline = new DockPane("outline", "Outline", () => new UIText("Symbols")) { PreferredEdge = DockEdge.Left };
        var mainDoc = new DockPane("doc-main", "Program.cs", () => new UIText("Console.WriteLine();")) { IsDirty = true };
        var readmeDoc = new DockPane("doc-readme", "README.md", () => new UIText("# AwA.Arc"));
        var output = new DockPane("output", "Output", () => new UIText("Build succeeded.")) { PreferredEdge = DockEdge.Bottom };
        var props = new DockPane("props", "Properties", () => new UIText("Width: 120")) { PreferredEdge = DockEdge.Right };

        var leftGroup = new DockGroup(DockGroupKind.Tool, explorer, outline);
        var docGroup = new DockGroup(DockGroupKind.Document, mainDoc, readmeDoc);
        var docArea = new DockDocumentArea(docGroup);
        var bottomGroup = new DockGroup(DockGroupKind.Tool, output);
        var rightGroup = new DockGroup(DockGroupKind.Tool, props);

        var centerSplit = new DockSplit(DockOrientation.Vertical, docArea, bottomGroup);
        centerSplit.SetWeight(0, 0.72);
        centerSplit.SetWeight(1, 0.28);
        var rootSplit = new DockSplit(DockOrientation.Horizontal, leftGroup, centerSplit, rightGroup);
        rootSplit.SetWeight(0, 0.22);
        rootSplit.SetWeight(1, 0.56);
        rootSplit.SetWeight(2, 0.22);

        var ws = new DockWorkspace { Root = rootSplit };
        ws.ActivatePane("doc-main");
        return ws;
    }

    [Fact]
    public void Workspace_Mutations_SplitReorderCloseActivateAndMru()
    {
        var ws = CreateSampleWorkspace();
        Assert.Equal(6, ws.AllPanes().Count());
        Assert.Equal("doc-main", ws.ActivePaneId);

        // Activate panes to test MRU ordering
        Assert.True(ws.ActivatePane("explorer"));
        Assert.True(ws.ActivatePane("output"));
        var mru = ws.GetMruPanes();
        Assert.Equal("output", mru[0].Id);
        Assert.Equal("explorer", mru[1].Id);

        // Reorder tabs within explorer/outline group
        var leftGroup = ws.FindGroupContaining("explorer")!;
        Assert.Equal("explorer", leftGroup.Panes[0].Id);
        Assert.True(ws.ReorderTab(leftGroup, 0, 1));
        Assert.Equal("outline", leftGroup.Panes[0].Id);
        Assert.Equal("explorer", leftGroup.Panes[1].Id);

        // Split group with a new pane
        var terminal = new DockPane("terminal", "Terminal", () => new UIText("$ "));
        var bottomGroup = ws.FindGroupContaining("output")!;
        Assert.True(ws.SplitGroup(bottomGroup, terminal, DockDropZone.Right, 0.5));
        Assert.NotNull(ws.FindPane("terminal"));

        // Close pane with cancelable PaneClosing event
        bool cancel = true;
        ws.PaneClosing += (_, e) =>
        {
            if (cancel && e.Pane?.Id == "props") e.Cancel = true;
        };
        Assert.False(ws.ClosePane("props"));
        Assert.NotNull(ws.FindPane("props"));

        cancel = false;
        Assert.True(ws.ClosePane("props"));
        Assert.Null(ws.FindPane("props"));
    }

    [Fact]
    public void Workspace_AutoHide_Float_Redock_AndMaximize()
    {
        var ws = CreateSampleWorkspace();

        // Auto-hide left pane & expand/collapse flyout
        Assert.True(ws.AutoHidePane("explorer", DockEdge.Left));
        Assert.Single(ws.LeftAutoHide);
        Assert.Equal(DockPaneState.AutoHidden, ws.FindPane("explorer")!.State);

        Assert.True(ws.ExpandFlyout("explorer"));
        Assert.NotNull(ws.ExpandedFlyout);
        Assert.Equal("explorer", ws.ExpandedFlyout!.Pane.Id);
        ws.CollapseFlyout();
        Assert.Null(ws.ExpandedFlyout);

        // Pin back into layout
        Assert.True(ws.PinPane("explorer"));
        Assert.Empty(ws.LeftAutoHide);
        Assert.Equal(DockPaneState.Docked, ws.FindPane("explorer")!.State);

        // Float pane & redock
        var floated = ws.FloatPane("output", 120, 80, 420, 260);
        Assert.NotNull(floated);
        Assert.Single(ws.Floats);
        Assert.Equal(DockPaneState.Floating, ws.FindPane("output")!.State);

        Assert.True(ws.RedockFloat(floated!.Id));
        Assert.Empty(ws.Floats);
        Assert.Equal(DockPaneState.Docked, ws.FindPane("output")!.State);

        // Maximize & restore
        Assert.True(ws.MaximizePane("doc-main"));
        Assert.True(ws.IsMaximized);
        Assert.Equal("doc-main", ws.MaximizedPaneId);
        ws.RestoreMaximized();
        Assert.False(ws.IsMaximized);
    }

    [Fact]
    public void LayoutSerializer_AotJsonRoundTrip_PreservesSplitsFloatsAutoHideAndActive()
    {
        var ws = CreateSampleWorkspace();
        ws.AutoHidePane("props", DockEdge.Right);
        ws.FloatPane("output", 100, 120, 360, 220);
        ws.ActivatePane("doc-readme");

        string json = DockLayoutSerializer.Serialize(ws);
        Assert.Contains("\"awa-arc-dock\"", json, StringComparison.Ordinal);
        Assert.Contains("\"doc-readme\"", json, StringComparison.Ordinal);

        Assert.True(DockLayoutSerializer.TryDeserialize(json, out var snapshot, out var error));
        Assert.Null(error);
        Assert.NotNull(snapshot);
        Assert.Equal(DockLayoutSerializer.CurrentSchemaVersion, snapshot!.SchemaVersion);
        Assert.Single(snapshot.Floats);
        Assert.Single(snapshot.AutoHide);

        var restored = new DockWorkspace();
        bool loaded = DockLayoutLoader.TryLoad(
            restored,
            json,
            out var loadError,
            id => new DockPane(id, "Restored " + id, () => new UIText(id)));

        Assert.True(loaded, loadError);
        Assert.Equal("doc-readme", restored.ActivePaneId);
        Assert.Single(restored.Floats);
        Assert.Single(restored.RightAutoHide);
        Assert.NotNull(restored.FindPane("explorer"));
        Assert.NotNull(restored.FindPane("doc-main"));
        Assert.NotNull(restored.FindPane("output"));
        Assert.NotNull(restored.FindPane("props"));
    }

    [Fact]
    public void DragSession_ComputesDropZones_CommitsMove_AndCancels()
    {
        var ws = CreateSampleWorkspace();
        var session = new DockDragSession();
        var explorer = ws.FindPane("explorer")!;
        var sourceGroup = ws.FindGroupContaining("explorer")!;
        var targetGroup = ws.FindGroupContaining("props")!;
        var workspaceRect = new Rect(0, 0, 1200, 800);
        var targetRect = new Rect(900, 0, 300, 800);

        session.StartPaneDrag(explorer, sourceGroup, new Point(40, 20));
        Assert.True(session.IsActive);
        Assert.False(session.HasPassedThreshold);

        session.UpdatePointer(new Point(950, 400), workspaceRect, [(targetGroup, targetRect)]);
        Assert.True(session.HasPassedThreshold);
        Assert.NotNull(session.PreviewRect);

        session.SetExplicitDropZone(targetGroup, targetRect, DockDropZone.Center, workspaceRect);
        Assert.Equal(DockDropZone.Center, session.ComputedDropZone);
        Assert.True(session.Commit(ws));
        Assert.False(session.IsActive);
        Assert.Same(targetGroup, ws.FindGroupContaining("explorer"));

        // Cancel flow
        session.StartPaneDrag(explorer, targetGroup, new Point(920, 20));
        session.UpdatePointer(new Point(200, 200), workspaceRect, []);
        session.Cancel();
        Assert.False(session.IsActive);
        Assert.Null(session.DraggedPane);
    }

    [Fact]
    public void DockLayout_HeadlessSoftwareRender_DrawsNonEmptyPixelsAndHandlesTabClick()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();
        ws.AutoHidePane("props", DockEdge.Right);
        ws.FloatPane("output", 80, 90, 320, 200);

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Class = "w-[1200px] h-[760px]", Children = [layout] });

        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 1500, $"Expected DockLayout to render rich chrome, painted only {painted} pixels.");
        Assert.NotNull(host.FindBySlot("arc-dock-stage"));
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-group-header"));
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-autohide-tab"));
        Assert.NotNull(host.FindBySlot("arc-dock-floats-layer"));

        // Open pane switcher and verify it renders items cleanly
        layout.OpenPaneSwitcher();
        host.Frame();
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-switcher-item"));
        using var bmpSwitcher = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(bmpSwitcher, Color.White) > 1500);
        layout.ClosePaneSwitcher();
    }
}
