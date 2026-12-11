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
/// Collapsible hierarchical tree navigation list (1:1 port of official <c>TKCode.Arc/Tables/TreeView</c>):
/// <para>
/// Features a gliding spring selection highlight pill, snappy spring-rotated chevrons (<c>0° ↔ 90°</c>),
/// folder open/close icon swap with micro-pop, staggered child row enter reveal, vertical ancestor indent guide rails,
/// OKLAB file-type icon tints (<c>.cs/.ts</c>, <c>.css/.axaml</c>, <c>.md</c>, <c>.json</c>), full WAI-ARIA tree
/// keyboard navigation (<c>ArrowUp/Down/Left/Right</c>, <c>Home/End</c>), and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class TreeView : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // Exact TKCode.Arc TreeViewToken file-type hues
    private static readonly Color s_codeHue = new(0x31 / 255f, 0x78 / 255f, 0xC6 / 255f, 1f);
    private static readonly Color s_styleHue = new(0x8B / 255f, 0x6A / 255f, 0xCE / 255f, 1f);
    private static readonly Color s_markdownHue = new(0x38 / 255f, 0x89 / 255f, 0x6B / 255f, 1f);
    private static readonly Color s_jsonHue = new(0xC4 / 255f, 0x86 / 255f, 0x37 / 255f, 1f);

    private readonly record struct FlatRow(TreeNodeItem Item, int Depth, string? ParentId, bool HasChildren, bool IsExpanded);

    private sealed class SpringScalar
    {
        public float Value;
        public float Target;
        public float Velocity;
        public bool IsMoving => MathF.Abs(Target - Value) > 0.04f || MathF.Abs(Velocity) > 0.1f;
    }

    private sealed class RowRevealAnim
    {
        public float Delay;
        public float Elapsed;
        public const float Duration = 0.22f;
        public bool Done => Elapsed >= Delay + Duration;
    }

    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string?> _uncontrolledSelected = new((string?)null);

    // Refs & imperative 60Hz motion state (0 DOM rebuilds during gliding/chevron/reveal frames!)
    private readonly Ref<Element> _listHostRef = new();
    private readonly Ref<Element> _highlightRef = new();
    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _chevronRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _iconRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpringScalar> _chevronSprings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpringScalar> _folderPopSprings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RowRevealAnim> _rowReveals = new(StringComparer.Ordinal);

    private readonly SpringScalar _hlY = new();
    private readonly SpringScalar _hlH = new() { Value = 34f, Target = 34f };
    private bool _hlInitialized;
    private bool _hlVisible;
    private string? _lastSelectedId;
    private List<FlatRow> _visibleRows = new();

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal float HighlightY => _hlY.Value;
    internal float GetChevronAngle(string id) => _chevronSprings.TryGetValue(id, out var s) ? s.Value : 0f;

    // ---- Public Properties (100% backward compatible + TKCode.Arc parity) ----

    public IReadOnlyList<TreeNodeItem> Items { get; set; } = Array.Empty<TreeNodeItem>();
    public string? SelectedId { get; set; }
    public Action<string>? SelectedIdChanged { get; set; }
    public IReadOnlyCollection<string>? DefaultExpandedIds { get; set; }

    /// <summary>Shows subtle vertical ancestor indent guide rails when true (default: true).</summary>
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
        _rowRefs.Clear();
        _chevronRefs.Clear();
        _iconRefs.Clear();
        _chevronSprings.Clear();
        _folderPopSprings.Clear();
        _rowReveals.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        var items = Items ?? Array.Empty<TreeNodeItem>();
        var overrides = _expandedOverrides.Value;
        var defaults = DefaultExpandedIds;
        string? selectedId = SelectedId ?? _uncontrolledSelected.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotionLevel;

        // Flatten visible tree rows in display order for O(1) keyboard nav & gliding highlight sync
        var flat = new List<FlatRow>(items.Count * 2);
        FlattenVisible(items, depth: 0, parentId: null, overrides, defaults, flat);
        _visibleRows = flat;

        // Sync chevron spring targets
        for (int i = 0; i < flat.Count; i++)
        {
            var r = flat[i];
            if (!r.HasChildren) continue;
            float targetAngle = r.IsExpanded ? 90f : 0f;
            if (!_chevronSprings.TryGetValue(r.Item.Id, out var ch))
            {
                ch = new SpringScalar { Value = targetAngle, Target = targetAngle };
                _chevronSprings[r.Item.Id] = ch;
            }
            else if (motion != ArcMotionLevel.Full)
            {
                ch.Value = targetAngle;
                ch.Target = targetAngle;
                ch.Velocity = 0f;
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
        }, selectedId, flat.Count, motion);

        // Gliding spring selection highlight pill behind all rows (NEVER uses inline opacity: 0!)
        var highlightPill = new Div
        {
            Ref = _highlightRef,
            Class = "pointer-events-none absolute left-0 right-0 top-0 z-0 rounded-[10px] bg-surface-muted/95 transition-none",
            Style = _hlVisible
                ? FormattableString.Invariant($"height: {_hlH.Value:0.##}px; transform: translateY({_hlY.Value:0.##}px);")
                : "height: 0px; visibility: hidden;",
        };
        highlightPill.Attributes["data-slot"] = "arc-tree-highlight";

        var rowNodes = new NodeList(flat.Count);
        for (int i = 0; i < flat.Count; i++)
        {
            rowNodes.Add(BuildRowNode(flat[i], i, selectedId, tokens));
        }

        var listHost = new Div
        {
            Ref = _listHostRef,
            Class = "relative flex flex-col gap-0.5",
            Children =
            [
                highlightPill,
                new Div { Class = "relative z-10 flex flex-col gap-0.5", Children = rowNodes },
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
            "flex flex-col rounded-[16px] border border-border bg-surface p-2 text-left shadow-resting",
            Class,
            Rest);
    }

    private Node BuildRowNode(FlatRow row, int flatIndex, string? selectedId, ArcDesignTokens tokens)
    {
        var item = row.Item;
        string id = item.Id;
        bool isSelected = string.Equals(selectedId, id, StringComparison.Ordinal);

        if (!_rowRefs.TryGetValue(id, out var rowRef))
        {
            rowRef = new Ref<Element>();
            _rowRefs[id] = rowRef;
        }

        var rowChildren = new NodeList(4);

        // 1. Ancestor vertical indent guide rails (1:1 TKCode.Arc 18px pitch)
        if (ShowGuides && row.Depth > 0)
        {
            for (int g = 0; g < row.Depth; g++)
            {
                float gx = 10f + g * 18f + 9f;
                var guide = new Div
                {
                    Key = $"g-{id}-{g}",
                    Class = "pointer-events-none absolute top-0 bottom-0 w-px bg-border/65",
                    Style = FormattableString.Invariant($"left: {gx:0.##}px;"),
                };
                guide.Attributes["data-slot"] = "arc-tree-guide";
                rowChildren.Add(guide);
            }
        }

        // 2. Snappy spring-rotated chevron
        if (row.HasChildren)
        {
            if (!_chevronRefs.TryGetValue(id, out var chevRef))
            {
                chevRef = new Ref<Element>();
                _chevronRefs[id] = chevRef;
            }
            float angle = _chevronSprings.TryGetValue(id, out var ch) ? ch.Value : (row.IsExpanded ? 90f : 0f);
            bool nextExpanded = !row.IsExpanded;

            var chevronGlyphWrap = new Div
            {
                Ref = chevRef,
                Class = "inline-flex size-4 items-center justify-center pointer-events-none",
                Style = FormattableString.Invariant($"transform: rotate({angle:0.##}deg);"),
                Children = [ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 pointer-events-none")],
            };

            var chevron = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded text-muted hover:text-foreground transition-colors cursor-pointer shrink-0",
                OnClick = e =>
                {
                    e.StopPropagation();
                    SetExpanded(id, nextExpanded);
                },
                Children = [chevronGlyphWrap],
            };
            chevron.Attributes["type"] = "button";
            chevron.Attributes["aria-label"] = row.IsExpanded ? "Collapse" : "Expand";
            rowChildren.Add(chevron);
        }
        else
        {
            rowChildren.Add(new Div { Class = "size-5 shrink-0" });
        }

        // 3. Icon with folder open/close swap + pop scale + OKLAB file-type tint
        if (ShowIcons && (item.Icon is not null || row.HasChildren))
        {
            if (!_iconRefs.TryGetValue(id, out var iconRef))
            {
                iconRef = new Ref<Element>();
                _iconRefs[id] = iconRef;
            }

            SvgDocument iconDoc = ResolveIcon(item, row.HasChildren, row.IsExpanded);
            Color iconColor = ResolveIconColor(item, row.HasChildren, row.IsExpanded, isSelected, tokens);

            var iconWrap = new Div
            {
                Ref = iconRef,
                Class = "inline-flex size-4 shrink-0 items-center justify-center pointer-events-none",
                Style = "color: " + Oklch.ToCssHex(iconColor) + ";",
                Children = [ArcParts.Glyph(iconDoc, "size-4 pointer-events-none")],
            };
            rowChildren.Add(iconWrap);
        }

        // 4. Label
        rowChildren.Add(new UIText(item.Label)
        {
            Class = ArcParts.Cn(
                "flex-1 min-w-0 truncate text-left text-sm transition-colors",
                isSelected ? "font-medium text-foreground" : "text-secondary"),
        });

        int padLeft = 10 + row.Depth * 18;
        int capturedFlatIdx = flatIndex;
        var rowBtn = new UIButton
        {
            Key = id,
            Ref = rowRef,
            Role = Role.TreeItem,
            Class = ArcParts.Cn(
                "relative w-full flex items-center justify-start gap-2 rounded-[10px] py-2 pr-3 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isSelected
                    ? "bg-transparent text-foreground"
                    : "hover:bg-surface-muted/65 text-secondary hover:text-foreground"),
            Style = FormattableString.Invariant($"padding-left: {padLeft}px;"),
            OnClick = _ =>
            {
                SelectNode(id);
                if (row.HasChildren)
                {
                    SetExpanded(id, !row.IsExpanded);
                }
            },
            OnKeyDown = e => OnRowKeyDown(e, capturedFlatIdx),
            Children = rowChildren,
        };
        rowBtn.Attributes["type"] = "button";
        rowBtn.Attributes["data-slot"] = "arc-tree-item";
        rowBtn.Attributes["data-node-id"] = id;
        rowBtn.Attributes["aria-level"] = (row.Depth + 1).ToString(CultureInfo.InvariantCulture);
        if (isSelected)
        {
            rowBtn.Attributes["data-selected"] = "true";
        }
        if (row.HasChildren)
        {
            rowBtn.Attributes["aria-expanded"] = row.IsExpanded ? "true" : "false";
        }
        return rowBtn;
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

    // ---- State Transitions & Imperative 60Hz Motion Engine ----

    private void SetExpanded(string id, bool expanded)
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            // Trigger snappy chevron spring + folder micro-pop
            if (!_chevronSprings.TryGetValue(id, out var ch))
            {
                ch = new SpringScalar { Value = expanded ? 0f : 90f };
                _chevronSprings[id] = ch;
            }
            ch.Target = expanded ? 90f : 0f;

            _folderPopSprings[id] = new SpringScalar { Value = 0.82f, Target = 1.0f, Velocity = 1.6f };

            // Stagger newly revealed children (EnterOffset = -6px, 18ms stagger)
            if (expanded)
            {
                var branch = FindNode(Items, id);
                if (branch?.Children is { Count: > 0 } kids)
                {
                    for (int i = 0; i < kids.Count; i++)
                    {
                        _rowReveals[kids[i].Id] = new RowRevealAnim { Delay = MathF.Min(i * 0.018f, 0.14f), Elapsed = 0f };
                    }
                }
            }
        }

        var next = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [id] = expanded,
        };
        _expandedOverrides.Value = next;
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

        var rowRect = rowEl.GetBoundingClientRect();
        var hostRect = hostEl.GetBoundingClientRect();
        if (rowRect.Height <= 1f) return;

        float targetY = rowRect.Top - hostRect.Top;
        float targetH = rowRect.Height;
        _hlVisible = true;

        if (!_hlInitialized || !animate)
        {
            _hlY.Value = targetY;
            _hlY.Target = targetY;
            _hlY.Velocity = 0f;
            _hlH.Value = targetH;
            _hlH.Target = targetH;
            _hlH.Velocity = 0f;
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
        foreach (var ch in _chevronSprings.Values)
        {
            if (ch.IsMoving) return true;
        }
        foreach (var pop in _folderPopSprings.Values)
        {
            if (pop.IsMoving) return true;
        }
        return _rowReveals.Count > 0;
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
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const float dt = 1f / 60f;
        bool moving = false;

        // 1. Gliding selection highlight spring (snappy spring: omega=24, zeta=0.90)
        if (_hlVisible)
        {
            moving |= StepSpring(_hlY, dt, 24f, 0.90f, 0.08f);
            moving |= StepSpring(_hlH, dt, 24f, 0.90f, 0.08f);
        }

        // 2. Chevron rotation springs
        foreach (var ch in _chevronSprings.Values)
        {
            if (ch.IsMoving)
            {
                moving |= StepSpring(ch, dt, 22f, 0.86f, 0.25f);
            }
        }

        // 3. Folder pop scale springs
        List<string>? donePops = null;
        foreach (var (k, pop) in _folderPopSprings)
        {
            if (StepSpring(pop, dt, 24f, 0.78f, 0.004f))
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

        // 4. Staggered child row enter reveals
        if (_rowReveals.Count > 0)
        {
            List<string>? doneReveals = null;
            foreach (var (k, anim) in _rowReveals)
            {
                anim.Elapsed += dt;
                if (anim.Done)
                {
                    doneReveals ??= new List<string>(4);
                    doneReveals.Add(k);
                }
                else
                {
                    moving = true;
                }
            }
            if (doneReveals is not null)
            {
                for (int i = 0; i < doneReveals.Count; i++)
                {
                    _rowReveals.Remove(doneReveals[i]);
                    if (_rowRefs.TryGetValue(doneReveals[i], out var rr) && rr.Current is { } el)
                    {
                        el.SetStyleOverride("opacity", null);
                        el.SetStyleOverride("transform", null);
                    }
                }
            }
        }

        ApplyImperativeTransforms();

        if (moving)
        {
            EnsureAnimationLoop();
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

        foreach (var (id, anim) in _rowReveals)
        {
            if (_rowRefs.TryGetValue(id, out var r) && r.Current is { } el)
            {
                float t = Math.Clamp((anim.Elapsed - anim.Delay) / RowRevealAnim.Duration, 0f, 1f);
                float eased = 1f - MathF.Pow(1f - t, 3f);
                float offsetY = (1f - eased) * -6f;
                el.SetStyleOverride("opacity", eased.ToString("0.###", CultureInfo.InvariantCulture));
                el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({offsetY:0.##}px)"));
            }
        }
    }

    private static bool StepSpring(SpringScalar s, float dt, float omega, float zeta, float eps)
    {
        float disp = s.Value - s.Target;
        float acc = -(omega * omega) * disp - (2f * zeta * omega) * s.Velocity;
        s.Velocity += acc * dt;
        s.Value += s.Velocity * dt;
        if (MathF.Abs(s.Target - s.Value) <= eps && MathF.Abs(s.Velocity) <= eps * 2.5f)
        {
            s.Value = s.Target;
            s.Velocity = 0f;
            return false;
        }
        return true;
    }

    // ---- Visual Helpers (1:1 TKCode.Arc Icon & Tint Rules) ----

    private static SvgDocument ResolveIcon(TreeNodeItem item, bool hasChildren, bool isExpanded)
    {
        if (hasChildren)
        {
            // Swap closed Folder <-> FolderOpen cleanly when caller uses default Folder or null
            if (item.Icon is null || ReferenceEquals(item.Icon, ArcIcons.Folder))
            {
                return isExpanded ? ArcIcons.FolderOpen : ArcIcons.Folder;
            }
        }
        return item.Icon ?? ArcIcons.File;
    }

    private static Color ResolveIconColor(TreeNodeItem item, bool hasChildren, bool isExpanded, bool isSelected, ArcDesignTokens tokens)
    {
        if (isSelected)
        {
            return tokens.Accent;
        }
        if (hasChildren)
        {
            return isExpanded ? tokens.Foreground : tokens.TextSecondary;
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
