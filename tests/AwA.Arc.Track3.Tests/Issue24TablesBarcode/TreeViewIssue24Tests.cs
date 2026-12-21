using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Track3.Tests.Issue24TablesBarcode;

[Collection("Track3Theme")]
public sealed class TreeViewIssue24Tests
{
    private static void DispatchKey(Track3Host host, Element el, PhysicalKey key, string keyName, KeyModifiers modifiers = KeyModifiers.None)
    {
        el.Focus();
        host.Frame();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, modifiers, false, 0, TimeSpan.Zero, keyName));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, modifiers, false, 0, TimeSpan.FromMilliseconds(10), keyName));
        host.Frame();
    }

    private static void RightClick(Track3Host host, Element el)
    {
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        var pt = new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Right, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
    }

    [Fact]
    public async Task TreeView_LazyLoading_StatusBadges_Metadata_AndRetryPreserveExpansion()
    {
        using var host = new Track3Host(width: 520f, height: 520f);
        TreeView? tree = null;
        int attempts = 0;

        var items = new[]
        {
            new TreeNodeItem("cloud", "Cloud Drive", HasChildren: true, Status: FileNodeStatus.Syncing, Metadata: "12 files"),
            new TreeNodeItem("synced", "ok.cs", Status: FileNodeStatus.Synced, Badge: "v2", Metadata: "1.4 KB"),
            new TreeNodeItem("modified", "app.cs", Status: FileNodeStatus.Modified),
            new TreeNodeItem("conflict", "merge.cs", Status: FileNodeStatus.Conflict),
            new TreeNodeItem("readonly", "lock.json", Status: FileNodeStatus.ReadOnly),
            new TreeNodeItem("error", "broken.cs", Status: FileNodeStatus.Error),
        };

        host.Mount(new TreeView
        {
            Items = items,
            MotionLevel = ArcMotionLevel.Off,
            LoadChildrenAsync = (_, _) =>
            {
                attempts++;
                if (attempts == 1) return Task.FromException<IReadOnlyList<TreeNodeItem>>(new IOException("Offline"));
                return Task.FromResult<IReadOnlyList<TreeNodeItem>>(
                [
                    new("sub", "Nested", Children:
                    [
                        new("doc", "notes.md", Status: FileNodeStatus.Synced, Metadata: "2.1 KB"),
                    ]),
                ]);
            },
            OnReady = t => tree = t,
        });

        Assert.NotNull(tree);
        // Verify all 6 file status badges + metadata render
        var statusBadges = host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-status-badge");
        Assert.Equal(6, statusBadges.Count);
        Assert.Equal(2, host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-metadata").Count);
        Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-badge"));

        // Expand lazy node -> fails -> Error row + Retry button
        tree!.SetBranchExpanded("cloud", true);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(TreeNodeLoadState.Error, tree.GetLoadState("cloud"));
        Assert.Equal("Offline", tree.GetLoadError("cloud"));
        var retryBtn = host.FindBySlot("arc-tree-retry");
        Assert.NotNull(retryBtn);

        // Retry -> succeeds, expand nested, reload preserves nested expansion
        host.Click(retryBtn!);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(TreeNodeLoadState.Loaded, tree.GetLoadState("cloud"));

        tree.SetBranchExpanded("sub", true);
        host.Frame();
        Assert.NotNull(host.FindAll(e => e.GetAttribute("data-node-id") == "doc").FirstOrDefault());

        await tree.ReloadChildrenAsync("cloud");
        host.Frame();
        Assert.NotNull(host.FindAll(e => e.GetAttribute("data-node-id") == "doc").FirstOrDefault());
    }

    [Fact]
    public void TreeView_LiveSearch_PreservesAncestorPaths_AndClearRestores()
    {
        using var host = new Track3Host(width: 480f, height: 520f);
        TreeView? tree = null;

        var items = new[]
        {
            new TreeNodeItem("src", "src", Children:
            [
                new("ui", "ui", Children:
                [
                    new("btn", "Button.cs", Status: FileNodeStatus.Modified),
                    new("card", "Card.cs"),
                ]),
                new("core", "core", Children: [new("theme", "Theme.cs")]),
            ]),
        };

        host.Mount(new TreeView
        {
            Items = items,
            ShowSearch = true,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = t => tree = t,
        });

        Assert.NotNull(host.FindBySlot("arc-tree-search-input"));
        Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-item")); // collapsed initially

        tree!.SetFilterQuery("Button");
        host.Frame();
        var visible = host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-item");
        Assert.Equal(3, visible.Count); // src -> ui -> Button.cs
        Assert.Equal("src", visible[0].GetAttribute("data-node-id"));
        Assert.Equal("ui", visible[1].GetAttribute("data-node-id"));
        Assert.Equal("btn", visible[2].GetAttribute("data-node-id"));
        Assert.Equal(1, tree.DirectFilterMatchCount);

        // Search by empty match shows empty state
        tree.SetFilterQuery("does-not-exist");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-tree-empty"));

        // Clear restores tree
        host.Click(host.FindBySlot("arc-tree-search-clear")!);
        Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-item"));
    }

    [Fact]
    public void TreeView_DragDropReparent_ValidatesCyclesLeavesAndCanDropCallback()
    {
        using var host = new Track3Host(width: 480f, height: 520f);
        TreeView? tree = null;
        (string MovedId, string? TargetId)? lastMove = null;

        var items = new[]
        {
            new TreeNodeItem("dir-a", "Folder A", Children:
            [
                new("sub-a", "Sub A", Children: [new("file-1", "one.txt")]),
            ]),
            new TreeNodeItem("dir-b", "Folder B", Children: Array.Empty<TreeNodeItem>()),
            new TreeNodeItem("locked-dir", "Locked", Children: Array.Empty<TreeNodeItem>()),
            new TreeNodeItem("leaf", "root.md"),
        };

        host.Mount(new TreeView
        {
            Items = items,
            DefaultExpandedIds = ["dir-a", "sub-a"],
            Draggable = true,
            MotionLevel = ArcMotionLevel.Off,
            CanDrop = (_, target) => target?.Id != "locked-dir",
            OnMoveNode = (node, target) => lastMove = (node.Id, target?.Id),
            OnReady = t => tree = t,
        });

        Assert.NotNull(tree);
        // Self-drop, ancestor-into-descendant, drop-onto-leaf, and CanDrop-blocked folder are rejected
        Assert.False(tree!.CanMoveNode("dir-a", "dir-a"));
        Assert.False(tree.CanMoveNode("dir-a", "sub-a"));
        Assert.False(tree.CanMoveNode("file-1", "leaf"));
        Assert.False(tree.CanMoveNode("file-1", "locked-dir"));
        Assert.False(tree.TryMoveNode("file-1", "locked-dir"));
        Assert.Null(lastMove);

        // Valid reparent into Folder B
        Assert.True(tree.TryMoveNode("file-1", "dir-b"));
        Assert.Equal(("file-1", "dir-b"), lastMove);
        host.Frame();
        var movedRow = host.FindAll(e => e.GetAttribute("data-node-id") == "file-1").Single();
        Assert.Equal("2", movedRow.GetAttribute("aria-level"));

        // Move back to root
        Assert.True(tree.TryMoveNode("file-1", null));
        Assert.Equal(("file-1", null), lastMove);
        host.Frame();
        movedRow = host.FindAll(e => e.GetAttribute("data-node-id") == "file-1").Single();
        Assert.Equal("1", movedRow.GetAttribute("aria-level"));
    }

    [Fact]
    public void TreeView_ContextMenu_OpensViaRightClickAndKeyboardShortcuts()
    {
        using var host = new Track3Host(width: 480f, height: 520f);
        TreeView? tree = null;
        string? invokedAction = null;

        var items = new[]
        {
            new TreeNodeItem("a", "README.md", Status: FileNodeStatus.Synced),
            new TreeNodeItem("b", "Program.cs", Status: FileNodeStatus.Modified),
        };

        host.Mount(new TreeView
        {
            Items = items,
            MotionLevel = ArcMotionLevel.Off,
            ContextMenuItems = node =>
            [
                new ArcMenuItem(Id: "open", Label: "Open " + node.Label, OnClick: () => invokedAction = "open:" + node.Id),
                ArcMenuItem.Separator(),
                new ArcMenuItem(Id: "delete", Label: "Delete", Danger: true, OnClick: () => invokedAction = "delete:" + node.Id),
            ],
            OnReady = t => tree = t,
        });

        var rowA = host.FindAll(e => e.GetAttribute("data-node-id") == "a")[0];
        RightClick(host, rowA);
        Assert.Equal("a", tree!.ContextMenuNodeId);

        var openItem = host.FindAll(e => e.TextContent == "Open README.md").FirstOrDefault();
        Assert.NotNull(openItem);
        host.Click(openItem!);
        Assert.Equal("open:a", invokedAction);

        // Shift+F10 opens context menu on focused row
        var rowB = host.FindAll(e => e.GetAttribute("data-node-id") == "b")[0];
        DispatchKey(host, rowB, PhysicalKey.F10, "F10", KeyModifiers.Shift);
        Assert.Equal("b", tree.ContextMenuNodeId);
        tree.CloseContextMenu();
        host.Frame();
        Assert.Null(tree.ContextMenuNodeId);

        // ContextMenu key opens context menu as well
        DispatchKey(host, rowB, PhysicalKey.ContextMenu, "ContextMenu");
        Assert.Equal("b", tree.ContextMenuNodeId);

        // Render pixels check
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);
    }
}
