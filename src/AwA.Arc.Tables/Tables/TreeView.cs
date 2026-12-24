using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>File or directory status badge displayed in <see cref="TreeView"/>.</summary>
public enum FileNodeStatus
{
    None = 0,
    Synced,
    Syncing,
    Modified,
    Conflict,
    ReadOnly,
    Error,
}

/// <summary>Hierarchical item for <see cref="TreeView"/>.</summary>
public sealed record TreeNodeItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    IReadOnlyList<TreeNodeItem>? Children = null,
    bool HasChildren = false,
    FileNodeStatus Status = FileNodeStatus.None,
    string? Badge = null,
    string? Metadata = null);

/// <summary>
/// Collapsible hierarchical tree navigation list (1:1 port of official Arc UI <c>uiarc.dev/components/tree-view</c>):
/// <para>
/// Features smooth accordion expand/collapse row height springs (<c>0 ↔ 38px</c> via <see cref="ArcMotionPresets.Smooth"/>),
/// staggered horizontal enter/exit slide (<c>x: -6px → 0</c>, <c>35ms</c> stagger), branch guide hairline reveal,
/// gliding <see cref="ArcMotionPresets.Morph"/> selection highlight pill, snappy spring-rotated chevrons (<c>0° ↔ 90°</c>),
/// folder open/close icon pop (<c>scale 0.6 → 1</c>), OKLAB file-type icon tints (<c>.cs/.ts/.tsx</c>, <c>.css/.axaml</c>,
/// <c>.md</c>, <c>.json</c>), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class TreeView : Component
{
    private const double RowSlotHeight = 38.0;
    private const double ItemHeight = 36.0;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // Exact Arc TreeView file-type hues
    private static readonly Color s_codeHue = new(0x31 / 255f, 0x78 / 255f, 0xC6 / 255f, 1f);
    private static readonly Color s_styleHue = new(0x8B / 255f, 0x6A / 255f, 0xCE / 255f, 1f);
    private static readonly Color s_markdownHue = new(0x38 / 255f, 0x89 / 255f, 0x6B / 255f, 1f);
    private static readonly Color s_jsonHue = new(0xC4 / 255f, 0x86 / 255f, 0x37 / 255f, 1f);

    private readonly record struct FlatRow(TreeNodeItem Item, int Depth, string? ParentId, bool HasChildren, bool IsExpanded);

    private sealed class SpringScalar
    {
        public double Value;
        public double Target;
        public double Velocity;
        public bool IsMoving => Math.Abs(Target - Value) > 0.08 || Math.Abs(Velocity) > 0.2;
    }

    private sealed class RowAccordionAnim
    {
        public double Height;
        public double HeightVel;
        public double TargetHeight;
        public double OffsetX;
        public double VelX;
        public double TargetX;
        public double Delay;
        public double Elapsed;
        public double OpacityDuration;
        public bool Exiting;

        public double CurrentOpacity
        {
            get
            {
                if (Exiting)
                {
                    double t = Math.Clamp(Elapsed / Math.Max(0.01, OpacityDuration), 0.0, 1.0);
                    return 1.0 - EaseStandard(t);
                }
                double raw = (Elapsed - Delay) / Math.Max(0.01, OpacityDuration);
                return EaseEnter(Math.Clamp(raw, 0.0, 1.0));
            }
        }

        public double CurrentGuideScale
        {
            get
            {
                if (Exiting) return CurrentOpacity;
                double raw = (Elapsed - Delay) / 0.24;
                return EaseEnter(Math.Clamp(raw, 0.0, 1.0));
            }
        }

        private static double EaseEnter(double t) => 1.0 - Math.Pow(1.0 - t, 3.0);
        private static double EaseStandard(double t) => 1.0 - Math.Pow(1.0 - t, 2.5);
    }

    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string?> _uncontrolledSelected = new((string?)null);
    private readonly State<int> _exitCleanupVersion = new(0);
    private readonly State<int> _loadVersion = new(0);
    private readonly State<string> _uncontrolledFilter = new("");
    private readonly State<string?> _draggingNodeId = new((string?)null);
    private readonly State<string?> _dropTargetId = new((string?)null);
    private readonly State<bool> _dropValid = new(false);
    private readonly State<int> _treeMutationVersion = new(0);
    private readonly State<string?> _contextNodeId = new((string?)null);

    // Lazy loading state
    private readonly Dictionary<string, IReadOnlyList<TreeNodeItem>> _loadedChildren = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TreeNodeLoadState> _loadStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _loadErrors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CancellationTokenSource> _loadCts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _loadGenerations = new(StringComparer.Ordinal);
    private bool _mounted;

    // Filter state cache
    private readonly HashSet<string> _filterIncluded = new(StringComparer.Ordinal);
    private readonly HashSet<string> _filterDirectMatches = new(StringComparer.Ordinal);

    // Drag & drop state
    private IReadOnlyList<TreeNodeItem>? _lastExternalItems;
    private IReadOnlyList<TreeNodeItem>? _localItems;
    private string? _pendingDragId;
    private long _dragPointerId = -1;
    private Point _dragStartPoint;
    private bool _suppressNextClick;

    // Context menu anchor
    private Rect _contextAnchor;

    // Refs & imperative 60Hz motion state (0 DOM rebuilds during expand/collapse/gliding/chevron frames!)
    private readonly Ref<Element> _listHostRef = new();
    private readonly Ref<Element> _highlightRef = new();
    private readonly Dictionary<string, Ref<Element>> _rowWrapRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _guideRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _chevronRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _iconRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpringScalar> _chevronSprings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpringScalar> _folderPopSprings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RowAccordionAnim> _rowAnims = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<FlatRow>> _exitingGroups = new(StringComparer.Ordinal);

    private readonly SpringScalar _hlY = new();
    private readonly SpringScalar _hlH = new() { Value = ItemHeight, Target = ItemHeight };
    private bool _hlInitialized;
    private bool _hlVisible;
    private string? _lastSelectedId;
    private List<FlatRow> _visibleRows = new();

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal float HighlightY => (float)_hlY.Value;
    internal float GetChevronAngle(string id) => _chevronSprings.TryGetValue(id, out var s) ? (float)s.Value : 0f;
    internal double GetRowAnimatedHeight(string id) => _rowAnims.TryGetValue(id, out var a) ? a.Height : RowSlotHeight;
    internal int ExitingRowCount
    {
        get
        {
            int count = 0;
            foreach (var list in _exitingGroups.Values) count += list.Count;
            return count;
        }
    }

    // ---- Public Properties (100% backward compatible + Official Arc parity) ----

    public IReadOnlyList<TreeNodeItem> Items { get; set; } = Array.Empty<TreeNodeItem>();
    public string? SelectedId { get; set; }
    public Action<string>? SelectedIdChanged { get; set; }
    public IReadOnlyCollection<string>? DefaultExpandedIds { get; set; }

    /// <summary>Shows subtle vertical parent branch guide hairlines when true (default: true).</summary>
    public bool ShowGuides { get; set; } = true;

    /// <summary>Shows folder and file icons when true (default: true).</summary>
    public bool ShowIcons { get; set; } = true;

    /// <summary>Shows a built-in ancestor-preserving search input above the tree.</summary>
    public bool ShowSearch { get; set; }

    /// <summary>Placeholder text for the built-in search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search files...";

    /// <summary>Controlled search filter query. When null, filtering is managed internally.</summary>
    public string? FilterQuery { get; set; }

    /// <summary>Invoked when the search query changes.</summary>
    public Action<string>? FilterQueryChanged { get; set; }

    /// <summary>Message shown when the tree is empty or no items match the search filter.</summary>
    public string EmptyMessage { get; set; } = "No matching items.";

    /// <summary>Async callback invoked when expanding a node whose <see cref="TreeNodeItem.HasChildren"/> is true and children are not yet loaded.</summary>
    public Func<TreeNodeItem, CancellationToken, Task<IReadOnlyList<TreeNodeItem>>>? LoadChildrenAsync { get; set; }

    /// <summary>Enables drag-and-drop move/reparent between directories.</summary>
    public bool Draggable { get; set; }

    /// <summary>Optional validation callback <c>(draggedNode, targetParentOrNull) =&gt; allowDrop</c> for drag-and-drop reparenting.</summary>
    public Func<TreeNodeItem, TreeNodeItem?, bool>? CanDrop { get; set; }

    /// <summary>Invoked when a node is moved to a new parent directory (or <c>null</c> for root).</summary>
    public Action<TreeNodeItem, TreeNodeItem?>? OnMoveNode { get; set; }

    /// <summary>Optional per-node context menu item factory invoked on right-click or <c>Shift+F10</c>/<c>ContextMenu</c> key.</summary>
    public Func<TreeNodeItem, IReadOnlyList<ArcMenuItem>>? ContextMenuItems { get; set; }

    /// <summary>Optional motion level override.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional lifecycle callback invoked once mounted.</summary>
    public Action<TreeView>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Currently open context menu node ID, or null when closed.</summary>
    public string? ContextMenuNodeId => _contextNodeId.Peek();

    /// <summary>Number of direct search matches in the most recent build.</summary>
    public int DirectFilterMatchCount => _filterDirectMatches.Count;

    /// <summary>Programmatically selects a node by ID.</summary>
    public void Select(string id) => SelectNode(id);

    /// <summary>Programmatically expands or collapses a branch by ID.</summary>
    public void SetBranchExpanded(string id, bool expanded) => SetExpanded(id, expanded);

    /// <summary>Updates the live search query (uncontrolled or invokes <see cref="FilterQueryChanged"/>).</summary>
    public void SetFilterQuery(string query)
    {
        string normalized = query ?? "";
        if (FilterQuery is null)
        {
            _uncontrolledFilter.Value = normalized;
        }
        FilterQueryChanged?.Invoke(normalized);
    }

    /// <summary>Current async lazy-load state of <paramref name="id"/>.</summary>
    public TreeNodeLoadState GetLoadState(string id)
        => _loadStates.TryGetValue(id, out var state) ? state : TreeNodeLoadState.Idle;

    /// <summary>Most recent lazy-load error message for <paramref name="id"/>, or null when none.</summary>
    public string? GetLoadError(string id)
        => _loadErrors.TryGetValue(id, out var err) ? err : null;

    /// <summary>Retries lazy-loading children for a failed node while preserving expansion state.</summary>
    public Task RetryLoadChildrenAsync(string id)
    {
        if (LoadChildrenAsync is null) return Task.CompletedTask;
        var node = FindNode(GetEffectiveItems(), id);
        return node is null ? Task.CompletedTask : BeginLoadChildrenAsync(node, preserveExistingChildren: true);
    }

    /// <summary>Reloads lazy children for <paramref name="id"/> while preserving expansion state of the node and descendants.</summary>
    public Task ReloadChildrenAsync(string id)
    {
        if (LoadChildrenAsync is null) return Task.CompletedTask;
        var node = FindNode(GetEffectiveItems(), id);
        return node is null ? Task.CompletedTask : BeginLoadChildrenAsync(node, preserveExistingChildren: true);
    }

    /// <summary>Validates whether <paramref name="nodeId"/> can be reparented under <paramref name="targetParentId"/> (or root when null).</summary>
    public bool CanMoveNode(string nodeId, string? targetParentId)
    {
        var items = GetEffectiveItems();
        var dragged = FindNode(items, nodeId);
        if (dragged is null) return false;

        TreeNodeItem? target = null;
        if (targetParentId is not null)
        {
            if (string.Equals(nodeId, targetParentId, StringComparison.Ordinal)) return false;
            target = FindNode(items, targetParentId);
            if (target is null || !IsDirectoryNode(target)) return false;
            if (IsDescendantOf(items, targetParentId, nodeId)) return false;
        }

        if (CanDrop is not null)
        {
            return CanDrop(dragged, target);
        }
        return true;
    }

    /// <summary>Validates and reparents <paramref name="nodeId"/> under <paramref name="targetParentId"/> (or root when null).</summary>
    public bool TryMoveNode(string nodeId, string? targetParentId)
    {
        if (!CanMoveNode(nodeId, targetParentId)) return false;

        var items = GetEffectiveItems();
        var dragged = FindNode(items, nodeId)!;
        TreeNodeItem? target = targetParentId is null ? null : FindNode(items, targetParentId);

        var currentParentId = FindParentId(items, nodeId);
        if (string.Equals(currentParentId, targetParentId, StringComparison.Ordinal))
        {
            return false;
        }

        var externalBefore = Items;
        var updated = ReparentTree(items, nodeId, targetParentId, dragged);
        if (updated is not null)
        {
            if (targetParentId is not null)
            {
                var nextExpanded = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
                {
                    [targetParentId] = true,
                };
                _expandedOverrides.Value = nextExpanded;
            }
            OnMoveNode?.Invoke(dragged, target);

            // If caller did not replace Items synchronously inside OnMoveNode, reflect the move locally.
            if (ReferenceEquals(Items, externalBefore))
            {
                _lastExternalItems = externalBefore;
                _localItems = updated;
                _treeMutationVersion.Value = _treeMutationVersion.Peek() + 1;
            }
            return true;
        }
        return false;
    }

    /// <summary>Programmatically opens the context menu anchored at <paramref name="nodeId"/>.</summary>
    public void OpenContextMenu(string nodeId)
    {
        if (ContextMenuItems is null) return;
        var node = FindNode(GetEffectiveItems(), nodeId);
        if (node is null) return;
        var menuItems = ContextMenuItems(node);
        if (menuItems is null || menuItems.Count == 0) return;

        if (_rowRefs.TryGetValue(nodeId, out var r) && r.Current is { } el)
        {
            var rect = el.BoundingRect;
            _contextAnchor = new Rect(rect.Left + 24f, rect.Bottom, 0f, 0f);
        }
        else
        {
            _contextAnchor = new Rect(0f, 0f, 0f, 0f);
        }
        _contextNodeId.Value = nodeId;
    }

    /// <summary>Closes the active context menu if open.</summary>
    public void CloseContextMenu()
    {
        if (_contextNodeId.Peek() is not null)
        {
            _contextNodeId.Value = null;
        }
    }

    protected override void OnMount()
    {
        _mounted = true;
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        foreach (var cts in _loadCts.Values)
        {
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            cts.Dispose();
        }
        _loadCts.Clear();
        _loadGenerations.Clear();
        _loadStates.Clear();
        _loadErrors.Clear();
        _loadedChildren.Clear();
        if (_dragPointerId >= 0)
        {
            _listHostRef.Current?.ReleasePointerCapture(_dragPointerId);
        }
        _dragPointerId = -1;
        _pendingDragId = null;
        StopAnimationLoop();
        _expandedOverrides.Peek().Clear();
        _rowWrapRefs.Clear();
        _rowRefs.Clear();
        _guideRefs.Clear();
        _chevronRefs.Clear();
        _iconRefs.Clear();
        _chevronSprings.Clear();
        _folderPopSprings.Clear();
        _rowAnims.Clear();
        _exitingGroups.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        var items = GetEffectiveItems();
        var overrides = _expandedOverrides.Value;
        _ = _exitCleanupVersion.Value;
        _ = _loadVersion.Value;
        _ = _treeMutationVersion.Value;
        string activeFilter = (FilterQuery ?? _uncontrolledFilter.Value ?? "").Trim();
        bool isFiltering = activeFilter.Length > 0;
        string? draggingId = _draggingNodeId.Value;
        string? dropTargetId = _dropTargetId.Value;
        bool dropValid = _dropValid.Value;
        string? contextNodeId = _contextNodeId.Value;
        var defaults = DefaultExpandedIds;
        string? selectedId = SelectedId ?? _uncontrolledSelected.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotionLevel;

        if (motion != ArcMotionLevel.Full && (_rowAnims.Count > 0 || _exitingGroups.Count > 0))
        {
            _rowAnims.Clear();
            _exitingGroups.Clear();
        }

        _filterIncluded.Clear();
        _filterDirectMatches.Clear();
        if (isFiltering)
        {
            MarkFilterMatches(items, activeFilter);
        }

        // Flatten visible live tree rows in display order for O(1) keyboard nav & highlight sync
        var flat = new List<FlatRow>(items.Count * 2);
        FlattenVisible(items, depth: 0, parentId: null, overrides, defaults, isFiltering, flat);
        _visibleRows = flat;

        // Sync chevron spring targets
        for (int i = 0; i < flat.Count; i++)
        {
            var r = flat[i];
            if (!r.HasChildren) continue;
            double targetAngle = r.IsExpanded ? 90.0 : 0.0;
            if (!_chevronSprings.TryGetValue(r.Item.Id, out var ch))
            {
                ch = new SpringScalar { Value = targetAngle, Target = targetAngle };
                _chevronSprings[r.Item.Id] = ch;
            }
            else if (motion != ArcMotionLevel.Full)
            {
                ch.Value = targetAngle;
                ch.Target = targetAngle;
                ch.Velocity = 0.0;
            }
            else
            {
                ch.Target = targetAngle;
            }
        }

        _lastSelectedId = selectedId;

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            return StopAnimationLoop;
        });

        UseEffect(() =>
        {
            SyncHighlightTarget(animate: motion == ArcMotionLevel.Full);
            ApplyImperativeTransforms();
            if (NeedsAnimation())
            {
                EnsureAnimationLoop();
            }
            return null;
        }, selectedId, flat.Count, motion, _exitingGroups.Count);

        // Gliding Morph spring selection highlight pill behind all rows
        var highlightPill = new Div
        {
            Ref = _highlightRef,
            Class = "pointer-events-none absolute left-0 right-0 top-0 z-0 rounded-[10px] bg-surface-muted transition-none",
            Style = _hlVisible
                ? FormattableString.Invariant($"height: {_hlH.Value:0.##}px; transform: translateY({_hlY.Value:0.##}px);")
                : "height: 0px; visibility: hidden;",
        };
        highlightPill.Attributes["data-slot"] = "arc-tree-highlight";

        var rowNodes = new NodeList(flat.Count + ExitingRowCount + 2);
        if (flat.Count == 0)
        {
            var emptyNode = new Div
            {
                Class = "flex items-center justify-center px-3 py-6 text-xs text-muted",
                Children = [new UIText(EmptyMessage)],
            };
            emptyNode.Attributes["data-slot"] = "arc-tree-empty";
            rowNodes.Add(emptyNode);
        }
        else
        {
            for (int i = 0; i < flat.Count; i++)
            {
                var row = flat[i];
                var loadState = GetLoadState(row.Item.Id);
                bool isDragging = string.Equals(draggingId, row.Item.Id, StringComparison.Ordinal);
                bool isDropTarget = string.Equals(dropTargetId, row.Item.Id, StringComparison.Ordinal);
                rowNodes.Add(BuildRowWrapper(row, i, selectedId, tokens, isExiting: false, loadState, isDragging, isDropTarget, dropValid));

                if (row.IsExpanded && (loadState == TreeNodeLoadState.Loading || loadState == TreeNodeLoadState.Error))
                {
                    rowNodes.Add(BuildStatusRow(row, loadState, GetLoadError(row.Item.Id)));
                }

                // Render any smoothly collapsing child rows directly beneath their collapsed parent
                if (!row.IsExpanded && _exitingGroups.TryGetValue(row.Item.Id, out var exitingList))
                {
                    for (int e = 0; e < exitingList.Count; e++)
                    {
                        rowNodes.Add(BuildRowWrapper(exitingList[e], flatIndex: -1, selectedId: null, tokens, isExiting: true, TreeNodeLoadState.Idle, false, false, false));
                    }
                }
            }
        }

        if (Draggable && draggingId is not null)
        {
            bool canDropRoot = CanMoveNode(draggingId, null);
            bool isRootHovered = string.Equals(dropTargetId, "__root__", StringComparison.Ordinal);
            var rootDrop = new Div
            {
                Key = "__arc-tree-root-dropzone",
                Class = ArcParts.Cn(
                    "mt-1.5 flex h-7 items-center justify-center rounded-[8px] border border-dashed px-2 text-[11px]",
                    isRootHovered && canDropRoot
                        ? "border-accent bg-accent-subtle/40 text-accent"
                        : canDropRoot
                            ? "border-border text-muted"
                            : "border-danger/50 text-danger opacity-70"),
                Children = [new UIText(canDropRoot ? "Drop here to move to root" : "Cannot move to root")],
            };
            rootDrop.Attributes["data-slot"] = "arc-tree-root-dropzone";
            rootDrop.Attributes["data-drop-valid"] = canDropRoot ? "true" : "false";
            rowNodes.Add(rootDrop);
        }

        var listHost = new Div
        {
            Ref = _listHostRef,
            Class = "relative flex flex-col",
            OnPointerMove = Draggable ? OnTreePointerMove : null,
            OnPointerUp = Draggable ? OnTreePointerUp : null,
            OnPointerCancel = Draggable ? _ => CancelDrag() : null,
            Children =
            [
                highlightPill,
                new Div { Class = "relative z-10 flex flex-col", Children = rowNodes },
            ],
        };

        var rootChildren = new NodeList(2);
        if (ShowSearch)
        {
            rootChildren.Add(BuildSearchBar(activeFilter, flat.Count, _filterDirectMatches.Count, motion));
        }

        if (ContextMenuItems is not null)
        {
            IReadOnlyList<ArcMenuItem>? activeMenuItems = null;
            if (contextNodeId is not null)
            {
                var ctxNode = FindNode(items, contextNodeId);
                if (ctxNode is not null)
                {
                    activeMenuItems = ContextMenuItems(ctxNode);
                }
            }
            bool menuOpen = activeMenuItems is { Count: > 0 };

            rootChildren.Add(new PopoverPrimitive.Root
            {
                Open = menuOpen,
                Modal = true,
                OnOpenChange = open => { if (!open) CloseContextMenu(); },
                Children =
                [
                    new PopperAnchor
                    {
                        AsChild = true,
                        VirtualRect = () => _contextAnchor,
                        Children = [listHost],
                    },
                    new ArcMenuSurface
                    {
                        Items = activeMenuItems,
                        Side = Side.Bottom,
                        Align = PopperAlign.Start,
                        SideOffset = 2f,
                    },
                ],
            });
        }
        else
        {
            rootChildren.Add(listHost);
        }

        var root = new Div
        {
            Role = Role.Tree,
            Children = rootChildren,
        };

        return ArcParts.Style(
            root,
            "arc-tree-view",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-[16px] border border-border bg-surface px-2 pt-1.5 pb-2 text-left shadow-resting",
            Class,
            Rest);
    }

    private Div BuildSearchBar(string activeFilter, int visibleCount, int directMatchCount, ArcMotionLevel motion)
    {
        bool hasQuery = activeFilter.Length > 0;
        var input = new UIInput
        {
            Value = activeFilter,
            Placeholder = SearchPlaceholder,
            Class = "min-w-0 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
            OnInput = e => SetFilterQuery(e.Value ?? ""),
        };
        input.Attributes["aria-label"] = "Search tree items";
        input.Attributes["data-slot"] = "arc-tree-search-input";

        var barChildren = new NodeList(4)
        {
            ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
            input,
        };

        if (hasQuery)
        {
            barChildren.Add(new Span(string.Format(CultureInfo.InvariantCulture, "{0}/{1}", directMatchCount, visibleCount))
            {
                Class = "shrink-0 text-[10px] tabular-nums text-muted",
            });
            var clearBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motion == ArcMotionLevel.Off ? null : "transition-colors"),
                OnClick = _ => SetFilterQuery(""),
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = "Clear search";
            clearBtn.Attributes["data-slot"] = "arc-tree-search-clear";
            barChildren.Add(clearBtn);
        }

        var bar = new Div
        {
            Class = "mb-1.5 flex w-full items-center gap-1.5 rounded-[10px] border border-border bg-surface-muted/40 px-2.5 py-1.5",
            Children = barChildren,
        };
        bar.Attributes["data-slot"] = "arc-tree-search";
        return bar;
    }

    private Node BuildStatusRow(FlatRow parentRow, TreeNodeLoadState loadState, string? errorMessage)
    {
        bool isError = loadState == TreeNodeLoadState.Error;
        string parentId = parentRow.Item.Id;
        int padLeft = 10 + (parentRow.Depth + 1) * 18 + 14;

        var content = new NodeList(3);
        if (isError)
        {
            content.Add(ArcParts.Glyph(ArcIcons.TriangleAlert, "size-3.5 shrink-0 text-danger pointer-events-none"));
            content.Add(new UIText(string.IsNullOrWhiteSpace(errorMessage) ? "Failed to load." : errorMessage!)
            {
                Class = "min-w-0 flex-1 truncate text-xs text-danger",
            });
            var retryBtn = new UIButton
            {
                Class = "inline-flex shrink-0 items-center gap-1 rounded-[8px] border border-border bg-surface px-2 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    _ = RetryLoadChildrenAsync(parentId);
                },
                Children =
                [
                    ArcParts.Glyph(ArcIcons.RefreshCw, "size-3 pointer-events-none"),
                    new UIText("Retry"),
                ],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-tree-retry";
            retryBtn.Attributes["aria-label"] = "Retry loading " + parentId;
            content.Add(retryBtn);
        }
        else
        {
            content.Add(new ArcSpinner { Class = "size-3.5 shrink-0 text-muted pointer-events-none" });
            content.Add(new UIText("Loading…") { Class = "text-xs text-muted" });
        }

        var row = new Div
        {
            Key = (isError ? "err-" : "load-") + parentId,
            Role = Role.TreeItem,
            Class = "relative mt-[2px] flex h-[32px] w-full items-center gap-1.5 pr-2.5 text-left",
            Style = FormattableString.Invariant($"padding-left: {padLeft}px;"),
            Children = content,
        };
        row.Attributes["data-slot"] = isError ? "arc-tree-error" : "arc-tree-loading";
        row.Attributes["data-parent-id"] = parentId;
        row.Attributes["aria-level"] = (parentRow.Depth + 2).ToString(CultureInfo.InvariantCulture);
        if (!isError)
        {
            row.Attributes["aria-busy"] = "true";
        }
        return row;
    }

    private Node BuildRowWrapper(
        FlatRow row,
        int flatIndex,
        string? selectedId,
        ArcDesignTokens tokens,
        bool isExiting,
        TreeNodeLoadState loadState,
        bool isDragging,
        bool isDropTarget,
        bool dropValid)
    {
        var item = row.Item;
        string id = item.Id;
        bool isSelected = !isExiting && string.Equals(selectedId, id, StringComparison.Ordinal);

        if (!_rowWrapRefs.TryGetValue(id, out var wrapRef))
        {
            wrapRef = new Ref<Element>();
            _rowWrapRefs[id] = wrapRef;
        }
        if (!_rowRefs.TryGetValue(id, out var rowRef))
        {
            rowRef = new Ref<Element>();
            _rowRefs[id] = rowRef;
        }

        _rowAnims.TryGetValue(id, out var anim);
        var rowChildren = new NodeList(7);

        // 1. Official Arc single immediate-parent branch guide hairline (depth >= 1)
        if (ShowGuides && row.Depth > 0)
        {
            if (!_guideRefs.TryGetValue(id, out var guideRef))
            {
                guideRef = new Ref<Element>();
                _guideRefs[id] = guideRef;
            }
            double gx = 16.5 + (row.Depth - 1) * 18.0;
            string guideStyle = anim is not null
                ? FormattableString.Invariant($"left: {gx:0.##}px; transform-origin: top; transform: scaleY({anim.CurrentGuideScale:0.###}); opacity: {anim.CurrentGuideScale:0.###};")
                : FormattableString.Invariant($"left: {gx:0.##}px; transform-origin: top;");
            var guide = new Div
            {
                Key = $"g-{id}",
                Ref = guideRef,
                Class = "pointer-events-none absolute top-[4px] bottom-[4px] z-[1] w-px bg-border",
                Style = guideStyle,
            };
            guide.Attributes["data-slot"] = "arc-tree-guide";
            guide.Attributes["aria-hidden"] = "true";
            rowChildren.Add(guide);
        }

        // 2. Snappy spring-rotated disclosure chevron (14px slot) or lazy-load spinner
        if (row.HasChildren)
        {
            if (loadState == TreeNodeLoadState.Loading && !isExiting)
            {
                var spinner = new Div
                {
                    Class = "relative z-[1] inline-flex w-[14px] h-4 shrink-0 items-center justify-center text-muted pointer-events-none",
                    Children = [new ArcSpinner { Class = "size-3 pointer-events-none" }],
                };
                spinner.Attributes["data-slot"] = "arc-tree-spinner";
                rowChildren.Add(spinner);
            }
            else
            {
                if (!_chevronRefs.TryGetValue(id, out var chevRef))
                {
                    chevRef = new Ref<Element>();
                    _chevronRefs[id] = chevRef;
                }
                double angle = _chevronSprings.TryGetValue(id, out var ch) ? ch.Value : (row.IsExpanded ? 90.0 : 0.0);
                bool nextExpanded = !row.IsExpanded;

                var chevronGlyphWrap = new Div
                {
                    Ref = chevRef,
                    Class = "inline-flex size-3.5 items-center justify-center pointer-events-none",
                    Style = FormattableString.Invariant($"transform: rotate({angle:0.##}deg);"),
                    Children = [ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 pointer-events-none")],
                };

                if (isExiting)
                {
                    rowChildren.Add(new Div
                    {
                        Class = "inline-flex w-[14px] h-4 shrink-0 items-center justify-center text-muted",
                        Children = [chevronGlyphWrap],
                    });
                }
                else
                {
                    var chevron = new UIButton
                    {
                        Class = "relative z-[1] inline-flex w-[14px] h-4 items-center justify-center rounded text-muted hover:text-foreground transition-colors cursor-pointer shrink-0",
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            SetExpanded(id, nextExpanded);
                        },
                        Children = [chevronGlyphWrap],
                    };
                    chevron.Attributes["type"] = "button";
                    chevron.Attributes["tabindex"] = "-1";
                    chevron.Attributes["aria-label"] = row.IsExpanded ? "Collapse" : "Expand";
                    rowChildren.Add(chevron);
                }
            }
        }
        else
        {
            rowChildren.Add(new Div { Class = "w-[14px] h-4 shrink-0" });
        }

        // 3. Icon with folder open/close swap + Snappy pop scale (0.6 -> 1.0) + OKLAB file-type tint
        if (ShowIcons && (item.Icon is not null || row.HasChildren))
        {
            if (!_iconRefs.TryGetValue(id, out var iconRef))
            {
                iconRef = new Ref<Element>();
                _iconRefs[id] = iconRef;
            }

            SvgDocument iconDoc = ResolveIcon(item, row.HasChildren, row.IsExpanded);
            Color iconColor = ResolveIconColor(item, row.HasChildren, row.IsExpanded, isSelected, tokens);
            string iconStyle = _folderPopSprings.TryGetValue(id, out var pop)
                ? FormattableString.Invariant($"color: {Oklch.ToCssHex(iconColor)}; transform: scale({pop.Value:0.###});")
                : "color: " + Oklch.ToCssHex(iconColor) + ";";

            var iconWrap = new Div
            {
                Ref = iconRef,
                Class = "relative z-[1] inline-flex size-4 shrink-0 items-center justify-center pointer-events-none",
                Style = iconStyle,
                Children = [ArcParts.Glyph(iconDoc, "size-4 pointer-events-none")],
            };
            rowChildren.Add(iconWrap);
        }

        // 4. Label
        rowChildren.Add(new UIText(item.Label)
        {
            Class = ArcParts.Cn(
                "relative z-[1] flex-1 min-w-0 truncate text-left text-sm transition-colors",
                isSelected ? "font-medium text-foreground" : "text-secondary"),
        });

        // 5. Optional metadata (e.g. file size / timestamp)
        if (!string.IsNullOrEmpty(item.Metadata))
        {
            var meta = new Span(item.Metadata)
            {
                Class = "relative z-[1] shrink-0 text-[11px] tabular-nums text-muted",
            };
            meta.Attributes["data-slot"] = "arc-tree-metadata";
            rowChildren.Add(meta);
        }

        // 6. Optional custom badge
        if (!string.IsNullOrEmpty(item.Badge))
        {
            var badge = new Span(item.Badge)
            {
                Class = "relative z-[1] shrink-0 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-secondary",
            };
            badge.Attributes["data-slot"] = "arc-tree-badge";
            rowChildren.Add(badge);
        }

        // 7. File state badge (Synced / Syncing / Modified / Conflict / ReadOnly / Error)
        if (item.Status != FileNodeStatus.None)
        {
            rowChildren.Add(BuildFileStatusBadge(item.Status));
        }

        int padLeft = 10 + row.Depth * 18;
        int capturedFlatIdx = flatIndex;
        string? dropRingClass = isDropTarget
            ? (dropValid
                ? "ring-1 ring-inset ring-accent bg-accent-subtle/40"
                : "ring-1 ring-inset ring-danger bg-danger-subtle/30")
            : null;
        var rowBtn = new UIButton
        {
            Key = "btn-" + id,
            Ref = rowRef,
            Role = isExiting ? Role.Presentation : Role.TreeItem,
            Class = ArcParts.Cn(
                "relative mt-[2px] flex h-[36px] w-full items-center justify-start gap-2 rounded-[10px] pr-2.5 text-left transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isExiting
                    ? "pointer-events-none text-secondary"
                    : isSelected
                        ? "bg-transparent text-foreground cursor-pointer"
                        : "hover:bg-surface-muted/70 text-secondary hover:text-foreground cursor-pointer",
                isDragging ? "opacity-50" : null,
                dropRingClass),
            Style = FormattableString.Invariant($"padding-left: {padLeft}px;"),
            OnPointerDown = isExiting ? null : e => OnRowPointerDown(e, id),
            OnClick = isExiting
                ? null
                : _ =>
                {
                    if (_suppressNextClick)
                    {
                        _suppressNextClick = false;
                        return;
                    }
                    SelectNode(id);
                    if (row.HasChildren)
                    {
                        SetExpanded(id, !row.IsExpanded);
                    }
                },
            OnKeyDown = isExiting ? null : e => OnRowKeyDown(e, capturedFlatIdx),
            Children = rowChildren,
        };
        rowBtn.Attributes["type"] = "button";
        rowBtn.Attributes["data-slot"] = isExiting ? "arc-tree-item-exiting" : "arc-tree-item";
        rowBtn.Attributes["data-node-id"] = id;
        if (isExiting)
        {
            rowBtn.Attributes["aria-hidden"] = "true";
            rowBtn.Attributes["tabindex"] = "-1";
        }
        else
        {
            rowBtn.Attributes["aria-level"] = (row.Depth + 1).ToString(CultureInfo.InvariantCulture);
            if (isSelected)
            {
                rowBtn.Attributes["data-selected"] = "true";
                rowBtn.Attributes["aria-selected"] = "true";
            }
            if (row.HasChildren)
            {
                rowBtn.Attributes["aria-expanded"] = row.IsExpanded ? "true" : "false";
            }
            if (item.Status != FileNodeStatus.None)
            {
                rowBtn.Attributes["data-file-status"] = item.Status.ToString().ToLowerInvariant();
            }
            if (loadState != TreeNodeLoadState.Idle)
            {
                rowBtn.Attributes["data-load-state"] = loadState.ToString().ToLowerInvariant();
            }
            if (isDragging)
            {
                rowBtn.Attributes["data-dragging"] = "true";
            }
            if (isDropTarget)
            {
                rowBtn.Attributes["data-drop-target"] = "true";
                rowBtn.Attributes["data-drop-valid"] = dropValid ? "true" : "false";
            }
        }

        string wrapStyle = anim is not null
            ? FormattableString.Invariant($"height: {anim.Height:0.##}px; overflow: hidden; opacity: {anim.CurrentOpacity:0.###}; transform: translateX({anim.OffsetX:0.##}px);")
            : FormattableString.Invariant($"height: {RowSlotHeight:0}px;");

        var rowWrap = new Div
        {
            Key = "row-" + id,
            Ref = wrapRef,
            Class = ArcParts.Cn("relative w-full min-w-0", isExiting ? "pointer-events-none" : null),
            Style = wrapStyle,
            Children = [rowBtn],
        };
        rowWrap.Attributes["data-slot"] = isExiting ? "arc-tree-row-exiting" : "arc-tree-row";
        if (isExiting)
        {
            rowWrap.Attributes["aria-hidden"] = "true";
        }
        return rowWrap;
    }

    private static Node BuildFileStatusBadge(FileNodeStatus status)
    {
        (string label, string cls, SvgDocument? icon) = status switch
        {
            FileNodeStatus.Synced => ("Synced", "bg-success-subtle text-success", ArcIcons.Check),
            FileNodeStatus.Syncing => ("Syncing", "bg-accent-subtle text-accent", ArcIcons.LoaderCircle),
            FileNodeStatus.Modified => ("Modified", "bg-warning-subtle text-warning", null),
            FileNodeStatus.Conflict => ("Conflict", "bg-danger-subtle text-danger", ArcIcons.TriangleAlert),
            FileNodeStatus.ReadOnly => ("Read-only", "bg-surface-muted text-muted", ArcIcons.Lock),
            FileNodeStatus.Error => ("Error", "bg-danger-subtle text-danger", ArcIcons.CircleAlert),
            _ => ("", "", null),
        };

        var children = new NodeList(2);
        if (icon is not null)
        {
            const string iconCls = "size-2.5 shrink-0 pointer-events-none";
            children.Add(status == FileNodeStatus.Syncing
                ? new ArcSpinner { Icon = icon, Class = iconCls }
                : ArcParts.Glyph(icon, iconCls));
        }
        children.Add(new UIText(label));

        var badge = new Span
        {
            Class = ArcParts.Cn("relative z-[1] inline-flex shrink-0 items-center gap-1 rounded-pill px-1.5 py-0.5 text-[10px] font-medium", cls),
            Children = children,
        };
        badge.Attributes["data-slot"] = "arc-tree-status-badge";
        badge.Attributes["data-status"] = status.ToString().ToLowerInvariant();
        badge.Attributes["aria-label"] = label;
        return badge;
    }

    // ---- Keyboard Navigation (WAI-ARIA Tree) ----

    private void OnRowKeyDown(KeyEvent e, int idx)
    {
        if (_visibleRows.Count == 0 || (uint)idx >= (uint)_visibleRows.Count) return;
        var row = _visibleRows[idx];

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                FocusRow((idx + 1) % _visibleRows.Count);
                break;
            case "ArrowUp":
                e.PreventDefault();
                FocusRow((idx - 1 + _visibleRows.Count) % _visibleRows.Count);
                break;
            case "Home":
                e.PreventDefault();
                FocusRow(0);
                break;
            case "End":
                e.PreventDefault();
                FocusRow(_visibleRows.Count - 1);
                break;
            case "ArrowRight":
                if (row.HasChildren)
                {
                    e.PreventDefault();
                    if (!row.IsExpanded)
                    {
                        SetExpanded(row.Item.Id, true);
                    }
                    else if (idx + 1 < _visibleRows.Count && string.Equals(_visibleRows[idx + 1].ParentId, row.Item.Id, StringComparison.Ordinal))
                    {
                        FocusRow(idx + 1);
                    }
                }
                break;
            case "ArrowLeft":
                e.PreventDefault();
                if (row.HasChildren && row.IsExpanded)
                {
                    SetExpanded(row.Item.Id, false);
                }
                else if (row.ParentId is { } parentId)
                {
                    for (int i = idx - 1; i >= 0; i--)
                    {
                        if (string.Equals(_visibleRows[i].Item.Id, parentId, StringComparison.Ordinal))
                        {
                            FocusRow(i);
                            break;
                        }
                    }
                }
                break;
            case "Escape" when _draggingNodeId.Peek() is not null || _pendingDragId is not null:
                e.PreventDefault();
                CancelDrag();
                break;
            case "ContextMenu" when ContextMenuItems is not null:
                e.PreventDefault();
                OpenContextMenu(row.Item.Id);
                break;
            case "F10" when ContextMenuItems is not null && (e.Modifiers & KeyModifiers.Shift) != 0:
                e.PreventDefault();
                OpenContextMenu(row.Item.Id);
                break;
        }
    }

    private void OnRowPointerDown(PointerEvent e, string nodeId)
    {
        bool isSecondary = e.Button == PointerButtons.Right
            || (e.Button == PointerButtons.Left && (e.Modifiers & KeyModifiers.Control) != 0);
        if (isSecondary && ContextMenuItems is not null)
        {
            var node = FindNode(GetEffectiveItems(), nodeId);
            if (node is not null)
            {
                var menuItems = ContextMenuItems(node);
                if (menuItems is { Count: > 0 })
                {
                    e.PreventDefault();
                    SelectNode(nodeId);
                    _contextAnchor = new Rect(e.Position.X, e.Position.Y, 0f, 0f);
                    _contextNodeId.Value = nodeId;
                    return;
                }
            }
        }

        if (Draggable && e.Button == PointerButtons.Left)
        {
            _pendingDragId = nodeId;
            _dragPointerId = e.PointerId;
            _dragStartPoint = e.Position;
            _suppressNextClick = false;
        }
    }

    private void OnTreePointerMove(PointerEvent e)
    {
        if (!Draggable || _pendingDragId is null || e.PointerId != _dragPointerId) return;

        double dx = e.Position.X - _dragStartPoint.X;
        double dy = e.Position.Y - _dragStartPoint.Y;
        if (_draggingNodeId.Peek() is null)
        {
            if (dx * dx + dy * dy < 16.0) return;
            _draggingNodeId.Value = _pendingDragId;
            _listHostRef.Current?.SetPointerCapture(e.PointerId);
            _suppressNextClick = true;
        }

        string draggedId = _draggingNodeId.Peek()!;
        string? hitTargetId = null;
        for (int i = 0; i < _visibleRows.Count; i++)
        {
            string candidateId = _visibleRows[i].Item.Id;
            if (_rowRefs.TryGetValue(candidateId, out var r) && r.Current is { } el)
            {
                var rect = el.BoundingRect;
                if (e.Position.Y >= rect.Top && e.Position.Y <= rect.Bottom)
                {
                    hitTargetId = candidateId;
                    break;
                }
            }
        }

        if (hitTargetId is null && _listHostRef.Current is { } hostEl)
        {
            var hostRect = hostEl.BoundingRect;
            if (e.Position.Y > hostRect.Bottom - 28f)
            {
                hitTargetId = "__root__";
            }
        }

        bool valid = hitTargetId is not null
            && (hitTargetId == "__root__"
                ? CanMoveNode(draggedId, null)
                : CanMoveNode(draggedId, hitTargetId));

        if (!string.Equals(_dropTargetId.Peek(), hitTargetId, StringComparison.Ordinal))
        {
            _dropTargetId.Value = hitTargetId;
        }
        if (_dropValid.Peek() != valid)
        {
            _dropValid.Value = valid;
        }
    }

    private void OnTreePointerUp(PointerEvent e)
    {
        if (!Draggable || e.PointerId != _dragPointerId) return;

        string? draggedId = _draggingNodeId.Peek();
        string? targetId = _dropTargetId.Peek();
        bool valid = _dropValid.Peek();
        CancelDrag();

        if (draggedId is not null && targetId is not null && valid)
        {
            TryMoveNode(draggedId, targetId == "__root__" ? null : targetId);
        }
    }

    private void CancelDrag()
    {
        if (_dragPointerId >= 0)
        {
            _listHostRef.Current?.ReleasePointerCapture(_dragPointerId);
        }
        _dragPointerId = -1;
        _pendingDragId = null;
        if (_draggingNodeId.Peek() is not null) _draggingNodeId.Value = null;
        if (_dropTargetId.Peek() is not null) _dropTargetId.Value = null;
        if (_dropValid.Peek()) _dropValid.Value = false;
    }

    private void FocusRow(int flatIdx)
    {
        if ((uint)flatIdx >= (uint)_visibleRows.Count) return;
        string id = _visibleRows[flatIdx].Item.Id;
        SelectNode(id);
        if (_rowRefs.TryGetValue(id, out var r) && r.Current is { } el)
        {
            el.Focus();
        }
    }

    // ---- State Transitions & Imperative 60Hz Official Arc Motion Engine ----

    private void SetExpanded(string id, bool expanded)
    {
        var motion = EffectiveMotionLevel;
        var currentOverrides = _expandedOverrides.Peek();
        var next = new Dictionary<string, bool>(currentOverrides, StringComparer.Ordinal)
        {
            [id] = expanded,
        };

        // Trigger async lazy loading if node declares HasChildren and has no children loaded yet
        if (expanded && LoadChildrenAsync is not null)
        {
            var node = FindNode(GetEffectiveItems(), id);
            if (node is not null
                && node.HasChildren
                && node.Children is not { Count: > 0 }
                && !_loadedChildren.ContainsKey(id)
                && GetLoadState(id) == TreeNodeLoadState.Idle)
            {
                _ = BeginLoadChildrenAsync(node, preserveExistingChildren: false);
            }
        }

        if (motion == ArcMotionLevel.Full)
        {
            // 1. Snappy chevron spring (0 <-> 90 deg) + folder open/close pop (scale 0.6 -> 1)
            if (!_chevronSprings.TryGetValue(id, out var ch))
            {
                ch = new SpringScalar { Value = expanded ? 0.0 : 90.0 };
                _chevronSprings[id] = ch;
            }
            ch.Target = expanded ? 90.0 : 0.0;

            _folderPopSprings[id] = new SpringScalar { Value = 0.65, Target = 1.0, Velocity = 1.8 };

            if (expanded)
            {
                // Cancel any exiting animation for this branch or its descendants
                _exitingGroups.Remove(id);

                // Compute newly visible descendants under this branch using next overrides
                var branch = FindNode(GetEffectiveItems(), id);
                var branchKids = branch is null ? null : GetEffectiveChildren(branch);
                if (branchKids is { Count: > 0 } kids)
                {
                    int parentDepth = 0;
                    for (int i = 0; i < _visibleRows.Count; i++)
                    {
                        if (string.Equals(_visibleRows[i].Item.Id, id, StringComparison.Ordinal))
                        {
                            parentDepth = _visibleRows[i].Depth;
                            break;
                        }
                    }

                    var revealed = new List<FlatRow>(kids.Count * 2);
                    FlattenVisible(kids, parentDepth + 1, id, next, DefaultExpandedIds, isFiltering: false, revealed);

                    for (int i = 0; i < revealed.Count; i++)
                    {
                        string childId = revealed[i].Item.Id;
                        _exitingGroups.Remove(childId);
                        double stagger = Math.Min(i, 7) * 0.035; // Official Arc stagger.item = 35ms, max 7

                        if (_rowAnims.TryGetValue(childId, out var existing))
                        {
                            // Smooth velocity-preserving mid-flight reversal!
                            existing.Exiting = false;
                            existing.TargetHeight = RowSlotHeight;
                            existing.TargetX = 0.0;
                            existing.Delay = 0.0;
                            existing.Elapsed = 0.0;
                            existing.OpacityDuration = 0.16;
                        }
                        else
                        {
                            _rowAnims[childId] = new RowAccordionAnim
                            {
                                Height = 0.0,
                                HeightVel = 0.0,
                                TargetHeight = RowSlotHeight,
                                OffsetX = -6.0,
                                VelX = 0.0,
                                TargetX = 0.0,
                                Delay = stagger,
                                Elapsed = 0.0,
                                OpacityDuration = 0.16,
                                Exiting = false,
                            };
                        }
                    }
                }
            }
            else
            {
                // Capture all currently visible descendants of `id` into _exitingGroups for smooth 38px -> 0px collapse!
                var collapsing = CollectVisibleDescendants(_visibleRows, id);
                if (collapsing.Count > 0)
                {
                    _exitingGroups[id] = collapsing;
                    for (int i = 0; i < collapsing.Count; i++)
                    {
                        string childId = collapsing[i].Item.Id;
                        _exitingGroups.Remove(childId);
                        if (_rowAnims.TryGetValue(childId, out var existing))
                        {
                            existing.Exiting = true;
                            existing.TargetHeight = 0.0;
                            existing.TargetX = -4.0;
                            existing.Delay = 0.0;
                            existing.Elapsed = 0.0;
                            existing.OpacityDuration = 0.12;
                        }
                        else
                        {
                            _rowAnims[childId] = new RowAccordionAnim
                            {
                                Height = RowSlotHeight,
                                HeightVel = 0.0,
                                TargetHeight = 0.0,
                                OffsetX = 0.0,
                                VelX = 0.0,
                                TargetX = -4.0,
                                Delay = 0.0,
                                Elapsed = 0.0,
                                OpacityDuration = 0.12,
                                Exiting = true,
                            };
                        }
                    }
                }
            }
        }
        else
        {
            _exitingGroups.Clear();
            _rowAnims.Clear();
        }

        _expandedOverrides.Value = next;
    }

    private static List<FlatRow> CollectVisibleDescendants(List<FlatRow> visible, string ancestorId)
    {
        var result = new List<FlatRow>();
        int startIdx = -1;
        int ancestorDepth = -1;
        for (int i = 0; i < visible.Count; i++)
        {
            if (string.Equals(visible[i].Item.Id, ancestorId, StringComparison.Ordinal))
            {
                startIdx = i + 1;
                ancestorDepth = visible[i].Depth;
                break;
            }
        }
        if (startIdx < 0) return result;

        for (int i = startIdx; i < visible.Count; i++)
        {
            if (visible[i].Depth <= ancestorDepth) break;
            result.Add(visible[i]);
        }
        return result;
    }

    private void SelectNode(string id)
    {
        if (SelectedId is null)
        {
            _uncontrolledSelected.Value = id;
        }
        SelectedIdChanged?.Invoke(id);
    }

    private void SyncHighlightTarget(bool animate)
    {
        if (string.IsNullOrEmpty(_lastSelectedId)
            || !_rowRefs.TryGetValue(_lastSelectedId, out var rowRef)
            || rowRef.Current is not { } rowEl
            || _listHostRef.Current is not { } hostEl)
        {
            _hlVisible = false;
            if (_highlightRef.Current is { } hl)
            {
                hl.SetStyleOverride("visibility", "hidden");
            }
            return;
        }

        var rowRect = rowEl.BoundingRect;
        var hostRect = hostEl.BoundingRect;
        if (rowRect.Height <= 1f) return;

        double targetY = rowRect.Top - hostRect.Top;
        double targetH = rowRect.Height;
        _hlVisible = true;

        if (!_hlInitialized || !animate)
        {
            _hlY.Value = targetY;
            _hlY.Target = targetY;
            _hlY.Velocity = 0.0;
            _hlH.Value = targetH;
            _hlH.Target = targetH;
            _hlH.Velocity = 0.0;
            _hlInitialized = true;
        }
        else
        {
            _hlY.Target = targetY;
            _hlH.Target = targetH;
        }
    }

    private bool NeedsAnimation()
    {
        if (_hlVisible && (_hlY.IsMoving || _hlH.IsMoving)) return true;
        if (_rowAnims.Count > 0) return true;
        foreach (var ch in _chevronSprings.Values)
        {
            if (ch.IsMoving) return true;
        }
        foreach (var pop in _folderPopSprings.Values)
        {
            if (pop.IsMoving) return true;
        }
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            if (_hasLastTickTime)
            {
                double measured = (clock.Now - _lastTickTime).TotalSeconds;
                if (measured > 0.0005 && measured <= 0.08) dt = measured;
            }
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
        }

        bool moving = false;

        // 1. Row accordion expand/collapse height + horizontal slide + opacity (official Arc Smooth spring!)
        bool anyExitingFinished = false;
        if (_rowAnims.Count > 0)
        {
            List<string>? doneAnims = null;
            foreach (var (k, anim) in _rowAnims)
            {
                anim.Elapsed += dt;
                bool rowMoving = false;

                // Height spring (ArcMotionPresets.Smooth, critically damped 0.40s)
                if (StepAnalyticalSpring(ref anim.Height, ref anim.HeightVel, anim.TargetHeight, dt, ArcMotionPresets.Smooth, 0.2, 0.8))
                {
                    if (anim.Height < 0.0) anim.Height = 0.0;
                    rowMoving = true;
                }

                // Horizontal slide spring (delayed by stagger on enter)
                if (anim.Exiting || anim.Elapsed >= anim.Delay)
                {
                    var xSpec = anim.Exiting ? ArcMotionPresets.Quick : ArcMotionPresets.Smooth;
                    if (StepAnalyticalSpring(ref anim.OffsetX, ref anim.VelX, anim.TargetX, dt, xSpec, 0.1, 0.4))
                    {
                        rowMoving = true;
                    }
                }
                else
                {
                    rowMoving = true;
                }

                // Opacity & branch guide timeline
                double totalOpacityTime = anim.Exiting ? anim.OpacityDuration : (anim.Delay + Math.Max(anim.OpacityDuration, 0.24));
                if (anim.Elapsed < totalOpacityTime)
                {
                    rowMoving = true;
                }

                if (!rowMoving)
                {
                    doneAnims ??= new List<string>(4);
                    doneAnims.Add(k);
                }
                else
                {
                    moving = true;
                }
            }

            if (doneAnims is not null)
            {
                for (int i = 0; i < doneAnims.Count; i++)
                {
                    string id = doneAnims[i];
                    if (_rowAnims.TryGetValue(id, out var finished))
                    {
                        _rowAnims.Remove(id);
                        if (finished.Exiting)
                        {
                            anyExitingFinished = true;
                        }
                        else if (_rowWrapRefs.TryGetValue(id, out var wrapRef) && wrapRef.Current is { } el)
                        {
                            el.SetStyleOverride("height", FormattableString.Invariant($"{RowSlotHeight:0}px"));
                            el.SetStyleOverride("overflow", "visible");
                            // Rest values, not null: nothing rebuilds here, so the node still carries the start frame
                            // (opacity 0, shifted) it was built with, and clearing the override would bring it back.
                            el.SetStyleOverride("opacity", "1");
                            el.SetStyleOverride("transform", "none");
                        }
                        if (!finished.Exiting && _guideRefs.TryGetValue(id, out var gRef) && gRef.Current is { } gEl)
                        {
                            gEl.SetStyleOverride("transform", "none");
                            gEl.SetStyleOverride("opacity", "1");
                        }
                    }
                }
            }

            // Re-sync highlight target while rows above/below are expanding or collapsing
            SyncHighlightTarget(animate: true);
        }

        // 2. Gliding selection highlight pill (official Arc Morph spring!)
        if (_hlVisible)
        {
            moving |= StepAnalyticalSpring(_hlY, dt, ArcMotionPresets.Morph, 0.15, 0.6);
            moving |= StepAnalyticalSpring(_hlH, dt, ArcMotionPresets.Morph, 0.15, 0.6);
        }

        // 3. Chevron rotation springs (official Arc Snappy spring!)
        foreach (var ch in _chevronSprings.Values)
        {
            if (ch.IsMoving)
            {
                moving |= StepAnalyticalSpring(ch, dt, ArcMotionPresets.Snappy, 0.25, 1.0);
            }
        }

        // 4. Folder pop scale springs (official Arc Snappy spring!)
        List<string>? donePops = null;
        foreach (var (k, pop) in _folderPopSprings)
        {
            if (StepAnalyticalSpring(pop, dt, ArcMotionPresets.Snappy, 0.004, 0.02))
            {
                moving = true;
            }
            else
            {
                donePops ??= new List<string>(2);
                donePops.Add(k);
            }
        }
        if (donePops is not null)
        {
            for (int i = 0; i < donePops.Count; i++)
            {
                _folderPopSprings.Remove(donePops[i]);
                if (_iconRefs.TryGetValue(donePops[i], out var ic) && ic.Current is { } el)
                {
                    el.SetStyleOverride("transform", "none");
                }
            }
        }

        ApplyImperativeTransforms();

        // Unmount collapsed exiting rows once their height reaches 0px (single clean pass)
        if (anyExitingFinished && _exitingGroups.Count > 0)
        {
            List<string>? finishedGroups = null;
            foreach (var (parentId, list) in _exitingGroups)
            {
                bool anyStillExiting = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (_rowAnims.ContainsKey(list[i].Item.Id))
                    {
                        anyStillExiting = true;
                        break;
                    }
                }
                if (!anyStillExiting)
                {
                    finishedGroups ??= new List<string>(2);
                    finishedGroups.Add(parentId);
                }
            }

            if (finishedGroups is not null)
            {
                for (int i = 0; i < finishedGroups.Count; i++)
                {
                    _exitingGroups.Remove(finishedGroups[i]);
                }
                _exitCleanupVersion.Value = _exitCleanupVersion.Peek() + 1;
            }
        }

        if (moving)
        {
            EnsureAnimationLoop();
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void ApplyImperativeTransforms()
    {
        if (_highlightRef.Current is { } hl)
        {
            if (_hlVisible)
            {
                hl.SetStyleOverride("visibility", "visible");
                hl.SetStyleOverride("height", FormattableString.Invariant($"{_hlH.Value:0.##}px"));
                hl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({_hlY.Value:0.##}px)"));
            }
            else
            {
                hl.SetStyleOverride("visibility", "hidden");
            }
        }

        foreach (var (id, ch) in _chevronSprings)
        {
            if (_chevronRefs.TryGetValue(id, out var r) && r.Current is { } el)
            {
                el.SetStyleOverride("transform", FormattableString.Invariant($"rotate({ch.Value:0.##}deg)"));
            }
        }

        foreach (var (id, pop) in _folderPopSprings)
        {
            if (_iconRefs.TryGetValue(id, out var r) && r.Current is { } el)
            {
                el.SetStyleOverride("transform", FormattableString.Invariant($"scale({pop.Value:0.###})"));
            }
        }

        foreach (var (id, anim) in _rowAnims)
        {
            if (_rowWrapRefs.TryGetValue(id, out var r) && r.Current is { } el)
            {
                el.SetStyleOverride("height", FormattableString.Invariant($"{anim.Height:0.##}px"));
                el.SetStyleOverride("overflow", "hidden");
                el.SetStyleOverride("opacity", anim.CurrentOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                el.SetStyleOverride("transform", FormattableString.Invariant($"translateX({anim.OffsetX:0.##}px)"));
            }
            if (_guideRefs.TryGetValue(id, out var gr) && gr.Current is { } gEl)
            {
                double gs = anim.CurrentGuideScale;
                gEl.SetStyleOverride("transform", FormattableString.Invariant($"scaleY({gs:0.###})"));
                gEl.SetStyleOverride("opacity", gs.ToString("0.###", CultureInfo.InvariantCulture));
            }
        }
    }

    private static bool StepAnalyticalSpring(SpringScalar s, double dt, in SpringSpec spec, double posEps, double velEps)
        => StepAnalyticalSpring(ref s.Value, ref s.Velocity, s.Target, dt, spec, posEps, velEps);

    private static bool StepAnalyticalSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }

    // ---- Visual Helpers (1:1 Arc Icon & Tint Rules) ----

    private static SvgDocument ResolveIcon(TreeNodeItem item, bool hasChildren, bool isExpanded)
    {
        if (hasChildren)
        {
            if (item.Icon is null || ReferenceEquals(item.Icon, ArcIcons.Folder))
            {
                return isExpanded ? ArcIcons.FolderOpen : ArcIcons.Folder;
            }
        }
        return item.Icon ?? ArcIcons.File;
    }

    private static Color ResolveIconColor(TreeNodeItem item, bool hasChildren, bool isExpanded, bool isSelected, ArcDesignTokens tokens)
    {
        if (hasChildren)
        {
            return (isExpanded || isSelected) ? tokens.Foreground : tokens.TextSecondary;
        }

        string label = item.Label ?? string.Empty;
        if (label.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".ts", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".tsx", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
        {
            return ArcColor.LerpOklab(s_codeHue, tokens.Foreground, 0.22);
        }
        if (label.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".scss", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase))
        {
            return ArcColor.LerpOklab(s_styleHue, tokens.Foreground, 0.27);
        }
        if (label.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase))
        {
            return ArcColor.LerpOklab(s_markdownHue, tokens.Foreground, 0.26);
        }
        if (label.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)
            || label.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
        {
            return ArcColor.LerpOklab(s_jsonHue, tokens.Foreground, 0.22);
        }

        return tokens.TextSecondary;
    }

    private IReadOnlyList<TreeNodeItem> GetEffectiveItems()
    {
        var external = Items ?? Array.Empty<TreeNodeItem>();
        if (_localItems is not null && ReferenceEquals(_lastExternalItems, external))
        {
            return _localItems;
        }
        return external;
    }

    private IReadOnlyList<TreeNodeItem>? GetEffectiveChildren(TreeNodeItem item)
    {
        if (item.Children is { Count: > 0 } staticKids)
        {
            return staticKids;
        }
        if (_loadedChildren.TryGetValue(item.Id, out var lazyKids) && lazyKids.Count > 0)
        {
            return lazyKids;
        }
        return null;
    }

    private static bool IsDirectoryNode(TreeNodeItem item)
        => item.HasChildren || item.Children is not null;

    private async Task BeginLoadChildrenAsync(TreeNodeItem node, bool preserveExistingChildren)
    {
        var loader = LoadChildrenAsync;
        if (loader is null) return;

        string id = node.Id;
        if (_loadCts.TryGetValue(id, out var prevCts))
        {
            try { prevCts.Cancel(); } catch (ObjectDisposedException) { }
            prevCts.Dispose();
        }

        var cts = new CancellationTokenSource();
        _loadCts[id] = cts;
        int gen = _loadGenerations.TryGetValue(id, out int prevGen) ? prevGen + 1 : 1;
        _loadGenerations[id] = gen;

        if (!preserveExistingChildren)
        {
            _loadedChildren.Remove(id);
        }
        _loadErrors.Remove(id);
        _loadStates[id] = TreeNodeLoadState.Loading;
        _loadVersion.Value = _loadVersion.Peek() + 1;

        try
        {
            var children = await loader(node, cts.Token).ConfigureAwait(true);
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadedChildren[id] = children ?? Array.Empty<TreeNodeItem>();
            _loadStates[id] = TreeNodeLoadState.Loaded;
            _loadErrors.Remove(id);
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        catch (OperationCanceledException)
        {
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadStates[id] = _loadedChildren.ContainsKey(id) ? TreeNodeLoadState.Loaded : TreeNodeLoadState.Idle;
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        catch (Exception ex)
        {
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadStates[id] = TreeNodeLoadState.Error;
            _loadErrors[id] = string.IsNullOrWhiteSpace(ex.Message) ? "Failed to load folder." : ex.Message;
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        finally
        {
            if (_loadCts.TryGetValue(id, out var currentCts) && ReferenceEquals(currentCts, cts))
            {
                _loadCts.Remove(id);
            }
            cts.Dispose();
        }
    }

    private bool MarkFilterMatches(IReadOnlyList<TreeNodeItem> items, string query)
    {
        bool any = false;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool selfMatch = MatchesQuery(item, query);
            var kids = GetEffectiveChildren(item);
            bool childMatch = kids is { Count: > 0 } && MarkFilterMatches(kids, query);
            if (selfMatch)
            {
                _filterDirectMatches.Add(item.Id);
            }
            if (selfMatch || childMatch)
            {
                _filterIncluded.Add(item.Id);
                any = true;
            }
        }
        return any;
    }

    private static bool MatchesQuery(TreeNodeItem item, string query)
    {
        if (item.Label.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (item.Id.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.IsNullOrEmpty(item.Badge) && item.Badge.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.IsNullOrEmpty(item.Metadata) && item.Metadata.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (item.Status != FileNodeStatus.None && item.Status.ToString().Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private void FlattenVisible(
        IReadOnlyList<TreeNodeItem> items,
        int depth,
        string? parentId,
        Dictionary<string, bool> overrides,
        IReadOnlyCollection<string>? defaults,
        bool isFiltering,
        List<FlatRow> output)
    {
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (isFiltering && !_filterIncluded.Contains(item.Id))
            {
                continue;
            }

            var kids = GetEffectiveChildren(item);
            bool hasLoadedChildren = kids is { Count: > 0 };
            bool hasChildren = hasLoadedChildren || item.HasChildren;
            bool hasVisibleChildren = false;
            if (isFiltering && hasLoadedChildren)
            {
                for (int k = 0; k < kids!.Count; k++)
                {
                    if (_filterIncluded.Contains(kids[k].Id))
                    {
                        hasVisibleChildren = true;
                        break;
                    }
                }
            }

            bool isExpanded = hasChildren && (
                (isFiltering && hasVisibleChildren) ||
                (overrides.TryGetValue(item.Id, out bool custom)
                    ? custom
                    : ContainsId(defaults, item.Id)));

            output.Add(new FlatRow(item, depth, parentId, hasChildren, isExpanded));
            if (isExpanded && hasLoadedChildren)
            {
                FlattenVisible(kids!, depth + 1, item.Id, overrides, defaults, isFiltering, output);
            }
        }
    }

    private TreeNodeItem? FindNode(IReadOnlyList<TreeNodeItem>? items, string id)
    {
        if (items is null) return null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.Equals(item.Id, id, StringComparison.Ordinal)) return item;
            var found = FindNode(GetEffectiveChildren(item), id);
            if (found is not null) return found;
        }
        return null;
    }

    private string? FindParentId(IReadOnlyList<TreeNodeItem> items, string targetId, string? parentId = null)
    {
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.Equals(item.Id, targetId, StringComparison.Ordinal)) return parentId;
            var kids = GetEffectiveChildren(item);
            if (kids is { Count: > 0 })
            {
                var found = FindParentId(kids, targetId, item.Id);
                if (found is not null) return found;
            }
        }
        return null;
    }

    private bool IsDescendantOf(IReadOnlyList<TreeNodeItem> items, string candidateId, string ancestorId)
    {
        var ancestor = FindNode(items, ancestorId);
        if (ancestor is null) return false;
        var kids = GetEffectiveChildren(ancestor);
        return kids is { Count: > 0 } && FindNode(kids, candidateId) is not null;
    }

    private IReadOnlyList<TreeNodeItem>? ReparentTree(
        IReadOnlyList<TreeNodeItem> roots,
        string draggedId,
        string? targetParentId,
        TreeNodeItem draggedNode)
    {
        var withoutDragged = RemoveNode(roots, draggedId, out bool removed);
        if (!removed) return null;

        if (targetParentId is null)
        {
            var nextRoots = new List<TreeNodeItem>(withoutDragged.Count + 1);
            nextRoots.AddRange(withoutDragged);
            nextRoots.Add(draggedNode);
            return nextRoots;
        }

        var updated = InsertChild(withoutDragged, targetParentId, draggedNode, out bool inserted);
        return inserted ? updated : null;
    }

    private IReadOnlyList<TreeNodeItem> RemoveNode(IReadOnlyList<TreeNodeItem> items, string targetId, out bool removed)
    {
        removed = false;
        List<TreeNodeItem>? copy = null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.Equals(item.Id, targetId, StringComparison.Ordinal))
            {
                removed = true;
                copy ??= CopyPrefix(items, i);
                continue;
            }

            var kids = GetEffectiveChildren(item);
            if (kids is { Count: > 0 })
            {
                var newKids = RemoveNode(kids, targetId, out bool childRemoved);
                if (childRemoved)
                {
                    removed = true;
                    if (newKids.Count == 0 && _loadedChildren.ContainsKey(item.Id))
                    {
                        _loadedChildren[item.Id] = Array.Empty<TreeNodeItem>();
                    }
                    copy ??= CopyPrefix(items, i);
                    copy.Add(item with { Children = newKids });
                    continue;
                }
            }

            copy?.Add(item);
        }
        return copy ?? items;
    }

    private IReadOnlyList<TreeNodeItem> InsertChild(IReadOnlyList<TreeNodeItem> items, string targetParentId, TreeNodeItem nodeToInsert, out bool inserted)
    {
        inserted = false;
        List<TreeNodeItem>? copy = null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.Equals(item.Id, targetParentId, StringComparison.Ordinal))
            {
                inserted = true;
                copy ??= CopyPrefix(items, i);
                var existingKids = GetEffectiveChildren(item);
                var nextKids = new List<TreeNodeItem>((existingKids?.Count ?? 0) + 1);
                if (existingKids is not null) nextKids.AddRange(existingKids);
                nextKids.Add(nodeToInsert);
                copy.Add(item with { Children = nextKids, HasChildren = true });
                continue;
            }

            var kids = GetEffectiveChildren(item);
            if (kids is { Count: > 0 })
            {
                var nextKids = InsertChild(kids, targetParentId, nodeToInsert, out bool didInsert);
                if (didInsert)
                {
                    inserted = true;
                    copy ??= CopyPrefix(items, i);
                    copy.Add(item with { Children = nextKids });
                    continue;
                }
            }

            copy?.Add(item);
        }
        return copy ?? items;
    }

    private static List<TreeNodeItem> CopyPrefix(IReadOnlyList<TreeNodeItem> source, int count)
    {
        var list = new List<TreeNodeItem>(source.Count);
        for (int i = 0; i < count; i++) list.Add(source[i]);
        return list;
    }

    private static bool ContainsId(IReadOnlyCollection<string>? ids, string target)
    {
        if (ids is null || ids.Count == 0) return false;
        if (ids is HashSet<string> set) return set.Contains(target);
        foreach (string candidate in ids)
        {
            if (string.Equals(candidate, target, StringComparison.Ordinal)) return true;
        }
        return false;
    }
}
