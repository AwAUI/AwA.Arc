using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Hierarchical item for <see cref="TreeView"/>.</summary>
public sealed record TreeNodeItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    IReadOnlyList<TreeNodeItem>? Children = null);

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

    /// <summary>Optional motion level override.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional lifecycle callback invoked once mounted.</summary>
    public Action<TreeView>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Programmatically selects a node by ID.</summary>
    public void Select(string id) => SelectNode(id);

    /// <summary>Programmatically expands or collapses a branch by ID.</summary>
    public void SetBranchExpanded(string id, bool expanded) => SetExpanded(id, expanded);

    protected override void OnUnmount()
    {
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
        var items = Items ?? Array.Empty<TreeNodeItem>();
        var overrides = _expandedOverrides.Value;
        _ = _exitCleanupVersion.Value;
        var defaults = DefaultExpandedIds;
        string? selectedId = SelectedId ?? _uncontrolledSelected.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotionLevel;

        if (motion != ArcMotionLevel.Full && (_rowAnims.Count > 0 || _exitingGroups.Count > 0))
        {
            _rowAnims.Clear();
            _exitingGroups.Clear();
        }

        // Flatten visible live tree rows in display order for O(1) keyboard nav & highlight sync
        var flat = new List<FlatRow>(items.Count * 2);
        FlattenVisible(items, depth: 0, parentId: null, overrides, defaults, flat);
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

        var rowNodes = new NodeList(flat.Count + ExitingRowCount);
        for (int i = 0; i < flat.Count; i++)
        {
            var row = flat[i];
            rowNodes.Add(BuildRowWrapper(row, i, selectedId, tokens, isExiting: false));

            // Render any smoothly collapsing child rows directly beneath their collapsed parent
            if (!row.IsExpanded && _exitingGroups.TryGetValue(row.Item.Id, out var exitingList))
            {
                for (int e = 0; e < exitingList.Count; e++)
                {
                    rowNodes.Add(BuildRowWrapper(exitingList[e], flatIndex: -1, selectedId: null, tokens, isExiting: true));
                }
            }
        }

        var listHost = new Div
        {
            Ref = _listHostRef,
            Class = "relative flex flex-col",
            Children =
            [
                highlightPill,
                new Div { Class = "relative z-10 flex flex-col", Children = rowNodes },
            ],
        };

        var root = new Div
        {
            Role = Role.Tree,
            Children = [listHost],
        };

        return ArcParts.Style(
            root,
            "arc-tree-view",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-[16px] border border-border bg-surface px-2 pt-1.5 pb-2 text-left shadow-resting",
            Class,
            Rest);
    }

    private Node BuildRowWrapper(FlatRow row, int flatIndex, string? selectedId, ArcDesignTokens tokens, bool isExiting)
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
        var rowChildren = new NodeList(4);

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

        // 2. Snappy spring-rotated disclosure chevron (14px slot)
        if (row.HasChildren)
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

        int padLeft = 10 + row.Depth * 18;
        int capturedFlatIdx = flatIndex;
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
                        : "hover:bg-surface-muted/70 text-secondary hover:text-foreground cursor-pointer"),
            Style = FormattableString.Invariant($"padding-left: {padLeft}px;"),
            OnClick = isExiting
                ? null
                : _ =>
                {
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
        }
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
                var branch = FindNode(Items, id);
                if (branch?.Children is { Count: > 0 } kids)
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
                    FlattenVisible(kids, parentDepth + 1, id, next, DefaultExpandedIds, revealed);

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
                            el.SetStyleOverride("opacity", null);
                            el.SetStyleOverride("transform", null);
                        }
                        if (!finished.Exiting && _guideRefs.TryGetValue(id, out var gRef) && gRef.Current is { } gEl)
                        {
                            gEl.SetStyleOverride("transform", null);
                            gEl.SetStyleOverride("opacity", null);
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
                    el.SetStyleOverride("transform", null);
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

    private static void FlattenVisible(
        IReadOnlyList<TreeNodeItem> items,
        int depth,
        string? parentId,
        Dictionary<string, bool> overrides,
        IReadOnlyCollection<string>? defaults,
        List<FlatRow> output)
    {
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool hasChildren = item.Children is { Count: > 0 };
            bool isExpanded = hasChildren && (overrides.TryGetValue(item.Id, out bool custom)
                ? custom
                : ContainsId(defaults, item.Id));

            output.Add(new FlatRow(item, depth, parentId, hasChildren, isExpanded));
            if (hasChildren && isExpanded && item.Children is not null)
            {
                FlattenVisible(item.Children, depth + 1, item.Id, overrides, defaults, output);
            }
        }
    }

    private static TreeNodeItem? FindNode(IReadOnlyList<TreeNodeItem>? items, string id)
    {
        if (items is null) return null;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, id, StringComparison.Ordinal)) return items[i];
            var found = FindNode(items[i].Children, id);
            if (found is not null) return found;
        }
        return null;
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
