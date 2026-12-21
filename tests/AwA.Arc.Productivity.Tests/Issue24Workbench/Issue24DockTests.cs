using AwA.Arc.Dock;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Productivity.Tests.Issue24Workbench;

[Collection("ProductivityTheme")]
public sealed class Issue24DockTests
{
    private static (DockWorkspace Workspace, DockDocumentArea DocArea) CreateMdiWorkspace()
    {
        var doc1 = new DockPane("doc-1", "Program.cs", () => new UIText("class Program {}"));
        var doc2 = new DockPane("doc-2", "Startup.cs", () => new UIText("class Startup {}"));
        var doc3 = new DockPane("doc-3", "Notes.md", () => new UIText("# Notes"));
        var docGroup = new DockGroup(DockGroupKind.Document, doc1, doc2, doc3);
        var docArea = new DockDocumentArea(docGroup);
        var ws = new DockWorkspace { Root = docArea };
        ws.ActivatePane("doc-1");
        return (ws, docArea);
    }

    private sealed class FakeNativeFloatingHost : IDockFloatingWindowHost
    {
        public bool SupportsNativeWindows { get; set; } = true;
        public Dictionary<string, FakeHandle> Handles { get; } = new(StringComparer.Ordinal);
        public List<string> ClosedIds { get; } = new();

        public IDockFloatingWindowHandle OpenOrUpdate(
            DockFloat dockFloat,
            DockWorkspace workspace,
            Func<Node> contentFactory,
            Action onRedock,
            Action onClose)
        {
            if (!Handles.TryGetValue(dockFloat.Id, out var handle))
            {
                handle = new FakeHandle(dockFloat.Id, onRedock, onClose);
                Handles[dockFloat.Id] = handle;
            }
            handle.LastContent = contentFactory();
            return handle;
        }

        public void Close(string floatId)
        {
            ClosedIds.Add(floatId);
            Handles.Remove(floatId);
        }

        public sealed class FakeHandle(string floatId, Action onRedock, Action onClose) : IDockFloatingWindowHandle
        {
            public string FloatId { get; } = floatId;
            public (double X, double Y, double W, double H) Bounds { get; private set; }
            public string? Title { get; private set; }
            public bool Disposed { get; private set; }
            public Node? LastContent { get; set; }
            public Action RequestRedock { get; } = onRedock;
            public Action RequestClose { get; } = onClose;

            public void UpdateBounds(double x, double y, double width, double height) => Bounds = (x, y, width, height);
            public void UpdateTitle(string title) => Title = title;
            public void BringToFront() { }
            public void Focus() { }
            public void Dispose() => Disposed = true;
        }
    }

    [Fact]
    public void DockDocumentArea_MdiMode_CascadeTileMinimizeMaximizeAndRestore()
    {
        var (ws, docArea) = CreateMdiWorkspace();
        Assert.Equal(DockDocumentLayoutMode.Tabbed, docArea.LayoutMode);

        // Cascade switches to MDI and staggers overlapping windows
        docArea.Cascade(900, 600);
        Assert.Equal(DockDocumentLayoutMode.Mdi, docArea.LayoutMode);
        var s1 = docArea.GetMdiState("doc-1")!;
        var s2 = docArea.GetMdiState("doc-2")!;
        var s3 = docArea.GetMdiState("doc-3")!;
        Assert.True(s2.X > s1.X && s2.Y > s1.Y);
        Assert.True(s3.X > s2.X && s3.Y > s2.Y);

        // TileHorizontal arranges stacked equal-width rows
        docArea.TileHorizontal(900, 600);
        Assert.Equal(900, docArea.GetMdiState("doc-1")!.Width);
        Assert.Equal(0, docArea.GetMdiState("doc-1")!.Y);
        Assert.True(docArea.GetMdiState("doc-2")!.Y > docArea.GetMdiState("doc-1")!.Y);

        // TileVertical arranges side-by-side equal-height columns
        docArea.TileVertical(900, 600);
        Assert.Equal(600, docArea.GetMdiState("doc-1")!.Height);
        Assert.Equal(0, docArea.GetMdiState("doc-1")!.X);
        Assert.True(docArea.GetMdiState("doc-2")!.X > docArea.GetMdiState("doc-1")!.X);

        // Mount DockLayout in MDI mode and exercise Minimize bar + Maximize + Toggle back to Tabbed
        using var host = new ProductivityHost(1000, 700);
        host.Mount(new Div { Class = "w-[1000px] h-[700px]", Children = [new DockLayout { Workspace = ws }] });

        Assert.NotNull(host.FindBySlot("arc-dock-mdi-area"));
        Assert.Equal(3, host.FindAllBySlot("arc-dock-mdi-window").Count);
        Assert.Null(host.FindBySlot("arc-dock-mdi-minimize-bar"));

        // Minimize first window -> disappears from stage and appears in minimize bar
        docArea.MinimizeMdiWindow("doc-1");
        host.Frame();
        Assert.Equal(2, host.FindAllBySlot("arc-dock-mdi-window").Count);
        var minBar = host.FindBySlot("arc-dock-mdi-minimize-bar");
        Assert.NotNull(minBar);
        var restoreBtn = host.FindBySlot("arc-dock-mdi-minimized-item")!;
        Assert.Equal("doc-1", restoreBtn.GetAttribute("data-pane-id"));

        // Click restore chip -> restores window back to stage
        host.Click(restoreBtn);
        Assert.Equal(3, host.FindAllBySlot("arc-dock-mdi-window").Count);
        Assert.Null(host.FindBySlot("arc-dock-mdi-minimize-bar"));

        // Maximize second window
        docArea.MaximizeMdiWindow("doc-2");
        host.Frame();
        var win2 = host.FindAllBySlot("arc-dock-mdi-window").First(e => e.GetAttribute("data-pane-id") == "doc-2");
        Assert.Equal("true", win2.GetAttribute("data-maximized"));

        // Toggle back to Tabbed via toolbar button
        var tabbedBtn = host.FindBySlot("arc-dock-mdi-toggle-tabbed")!;
        host.Click(tabbedBtn);
        Assert.Equal(DockDocumentLayoutMode.Tabbed, docArea.LayoutMode);
        Assert.Null(host.FindBySlot("arc-dock-mdi-area"));
    }

    [Fact]
    public void DockLayoutSerializer_RoundTripsMdiLayoutAndWindowGeometry()
    {
        var (ws, docArea) = CreateMdiWorkspace();
        docArea.Cascade(800, 600);
        docArea.SetMdiWindowBounds("doc-1", 40, 50, 420, 280);
        docArea.MinimizeMdiWindow("doc-2");
        docArea.MaximizeMdiWindow("doc-3");

        string json = DockLayoutSerializer.Serialize(ws);
        Assert.Contains("\"documentLayoutMode\": \"Mdi\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"mdiWindows\"", json, StringComparison.OrdinalIgnoreCase);

        var restoredWs = new DockWorkspace();
        bool loaded = DockLayoutLoader.TryLoad(
            restoredWs,
            json,
            out var error,
            id => new DockPane(id, id, () => new UIText(id)));
        Assert.True(loaded, error);

        var restoredArea = restoredWs.DocumentArea!;
        Assert.Equal(DockDocumentLayoutMode.Mdi, restoredArea.LayoutMode);

        var r1 = restoredArea.GetMdiState("doc-1")!;
        Assert.Equal(40, r1.X);
        Assert.Equal(50, r1.Y);
        Assert.Equal(420, r1.Width);
        Assert.Equal(280, r1.Height);
        Assert.True(restoredArea.GetMdiState("doc-2")!.IsMinimized);
        Assert.True(restoredArea.GetMdiState("doc-3")!.IsMaximized);
    }

    [Fact]
    public void DockLayout_FloatingWindowHost_LiftsWindowModeAndFallsBackToOverlay()
    {
        var ws = new DockWorkspace();
        var main = new DockPane("main", "Main", () => new UIText("Main"));
        var tool = new DockPane("tool", "Inspector", () => new UIText("Inspector"));
        ws.Root = new DockGroup(DockGroupKind.Tool, main, tool);
        var fl = ws.FloatPane("tool", 120, 90, 360, 240)!;

        // 1. Native host enabled + Window mode -> lifted out of overlay
        var nativeHost = new FakeNativeFloatingHost { SupportsNativeWindows = true };
        using var host = new ProductivityHost(1000, 700);
        host.Mount(new Div
        {
            Class = "w-[1000px] h-[700px]",
            Children = [new DockLayout { Workspace = ws, FloatingMode = DockFloatingMode.Window, FloatingWindowHost = nativeHost }],
        });

        Assert.Equal("native", host.FindBySlot("arc-dock-layout")!.GetAttribute("data-floating-host"));
        Assert.Null(host.FindBySlot("arc-dock-floating-card"));
        Assert.True(nativeHost.Handles.TryGetValue(fl.Id, out var handle));
        Assert.Equal((120, 90, 360, 240), handle!.Bounds);
        Assert.Equal("Inspector", handle.Title);

        // Redocking via native handle closes and disposes the handle
        handle.RequestRedock();
        host.Frame();
        Assert.Contains(fl.Id, nativeHost.ClosedIds);
        Assert.True(handle.Disposed);
        Assert.Empty(ws.Floats);

        // 2. Fallback when host reports SupportsNativeWindows == false -> renders built-in overlay card
        ws.FloatPane("tool", 100, 80, 320, 220);
        var unsupportedHost = new FakeNativeFloatingHost { SupportsNativeWindows = false };
        host.Mount(new Div
        {
            Class = "w-[1000px] h-[700px]",
            Children = [new DockLayout { Workspace = ws, FloatingMode = DockFloatingMode.Window, FloatingWindowHost = unsupportedHost }],
        });
        Assert.Equal("overlay", host.FindBySlot("arc-dock-layout")!.GetAttribute("data-floating-host"));
        Assert.NotNull(host.FindBySlot("arc-dock-floating-card"));
        Assert.Empty(unsupportedHost.Handles);
    }
}
