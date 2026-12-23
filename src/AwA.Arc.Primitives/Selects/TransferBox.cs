using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Direction of a transfer operation in <see cref="TransferBox"/>.</summary>
public enum TransferBoxDirection
{
    ToTarget,
    ToSource,
}

/// <summary>An item that can shuttle between the source and target panes of <see cref="TransferBox"/>.</summary>
public sealed record TransferBoxItem(
    string Key,
    string Label,
    string? Description = null,
    bool IsEnabled = true);

/// <summary>
/// Arc transfer list (shuttle box): two side-by-side lists ("Available" and "Selected") with select-all checkboxes,
/// optional per-pane search filters, counts, and action buttons that shuttle items between lists.
/// </summary>
public sealed partial class TransferBox : Component
{
    private ControllableState<IReadOnlyList<string>> _targetKeys => field ??= new(KeyListComparer.Instance);
    private State<HashSet<string>> _sourceChecked => field ??= new(() => new HashSet<string>(StringComparer.Ordinal));
    private State<HashSet<string>> _targetChecked => field ??= new(() => new HashSet<string>(StringComparer.Ordinal));
    private State<string> _sourceQuery => field ??= new("");
    private State<string> _targetQuery => field ??= new("");

    /// <summary>Complete universe of items.</summary>
    public IReadOnlyList<TransferBoxItem> Items { get; set; } = Array.Empty<TransferBoxItem>();

    /// <summary>Controlled keys currently placed in the right (target) pane.</summary>
    public IReadOnlyList<string>? TargetKeys { get; set; }

    /// <summary>Initial keys in the target pane when uncontrolled.</summary>
    public IReadOnlyList<string>? DefaultTargetKeys { get; set; }

    /// <summary>Callback invoked whenever the target keys collection changes.</summary>
    public Action<IReadOnlyList<string>>? TargetKeysChanged { get; set; }

    /// <summary>Optional callback invoked with the direction and moved keys after each transfer.</summary>
    public Action<TransferBoxDirection, IReadOnlyList<string>>? OnTransfer { get; set; }

    /// <summary>Title of the left pane (default "Available").</summary>
    public string SourceHeader { get; set; } = "Available";

    /// <summary>Title of the right pane (default "Selected").</summary>
    public string TargetHeader { get; set; } = "Selected";

    /// <summary>Shows a select-all checkbox in each pane header (default true).</summary>
    public bool IsSelectAllVisible { get; set; } = true;

    /// <summary>Shows "Move all" buttons alongside move-selected buttons.</summary>
    public bool IsMoveAllVisible { get; set; }

    /// <summary>Shows a search input under each pane header.</summary>
    public bool IsSearchable { get; set; }

    /// <summary>Placeholder for pane search inputs.</summary>
    public string SearchPlaceholder { get; set; } = "Search...";

    /// <summary>Empty text when a pane has no items.</summary>
    public string EmptyText { get; set; } = "No items";

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<TransferBoxItem>();
        var currentTargetKeys = _targetKeys.Sync(
            TargetKeys is not null,
            TargetKeys ?? Array.Empty<string>(),
            DefaultTargetKeys ?? Array.Empty<string>(),
            TargetKeysChanged);

        var targetSet = new HashSet<string>(currentTargetKeys, StringComparer.Ordinal);
        var sourceItems = new List<TransferBoxItem>(items.Count);
        var targetItems = new List<TransferBoxItem>(currentTargetKeys.Count);
        for (int i = 0; i < items.Count; i++)
        {
            if (targetSet.Contains(items[i].Key)) targetItems.Add(items[i]);
            else sourceItems.Add(items[i]);
        }

        string srcQuery = _sourceQuery.Value;
        string dstQuery = _targetQuery.Value;
        var filteredSource = Filter(sourceItems, srcQuery);
        var filteredTarget = Filter(targetItems, dstQuery);

        var srcChecked = _sourceChecked.Value;
        var dstChecked = _targetChecked.Value;

        int srcSelectedCount = CountCheckedEnabled(filteredSource, srcChecked);
        int dstSelectedCount = CountCheckedEnabled(filteredTarget, dstChecked);

        bool canMoveRight = !Disabled && srcSelectedCount > 0;
        bool canMoveLeft = !Disabled && dstSelectedCount > 0;
        bool canMoveAllRight = !Disabled && HasEnabled(filteredSource);
        bool canMoveAllLeft = !Disabled && HasEnabled(filteredTarget);

        var leftPane = BuildPane(
            slot: "arc-transfer-source",
            header: SourceHeader,
            allCount: sourceItems.Count,
            visible: filteredSource,
            checkedSet: srcChecked,
            query: srcQuery,
            onQueryChange: q => _sourceQuery.Value = q,
            onToggleItem: key => ToggleChecked(_sourceChecked, key),
            onToggleAll: all => ToggleAll(_sourceChecked, filteredSource, all),
            onQuickMove: key => MoveKeys([key], TransferBoxDirection.ToTarget, currentTargetKeys));

        var rightPane = BuildPane(
            slot: "arc-transfer-target",
            header: TargetHeader,
            allCount: targetItems.Count,
            visible: filteredTarget,
            checkedSet: dstChecked,
            query: dstQuery,
            onQueryChange: q => _targetQuery.Value = q,
            onToggleItem: key => ToggleChecked(_targetChecked, key),
            onToggleAll: all => ToggleAll(_targetChecked, filteredTarget, all),
            onQuickMove: key => MoveKeys([key], TransferBoxDirection.ToSource, currentTargetKeys));

        var actionButtons = new NodeList();
        if (IsMoveAllVisible)
        {
            actionButtons.Add(BuildActionButton(
                ArcIcons.ChevronsRight,
                "Move all to " + TargetHeader,
                "arc-transfer-move-all-right",
                canMoveAllRight,
                () => MoveKeys(EnabledKeys(filteredSource), TransferBoxDirection.ToTarget, currentTargetKeys)));
        }

        actionButtons.Add(BuildActionButton(
            ArcIcons.ChevronRight,
            "Move selected to " + TargetHeader,
            "arc-transfer-move-right",
            canMoveRight,
            () => MoveKeys(CheckedEnabledKeys(filteredSource, srcChecked), TransferBoxDirection.ToTarget, currentTargetKeys)));

        actionButtons.Add(BuildActionButton(
            ArcIcons.ChevronLeft,
            "Move selected to " + SourceHeader,
            "arc-transfer-move-left",
            canMoveLeft,
            () => MoveKeys(CheckedEnabledKeys(filteredTarget, dstChecked), TransferBoxDirection.ToSource, currentTargetKeys)));

        if (IsMoveAllVisible)
        {
            actionButtons.Add(BuildActionButton(
                ArcIcons.ChevronsLeft,
                "Move all to " + SourceHeader,
                "arc-transfer-move-all-left",
                canMoveAllLeft,
                () => MoveKeys(EnabledKeys(filteredTarget), TransferBoxDirection.ToSource, currentTargetKeys)));
        }

        var actionsCol = new Div
        {
            Class = "flex shrink-0 flex-col items-center justify-center gap-2 px-1",
            Children = actionButtons,
        };
        actionsCol.Attributes["data-slot"] = "arc-transfer-actions";

        var root = ArcParts.Style(
            new Div { Children = [leftPane, actionsCol, rightPane] },
            "arc-transfer-box",
            "flex w-full items-stretch gap-3",
            Class,
            Rest);
        if (Disabled) root.Attributes["data-disabled"] = "true";
        return root;
    }

    private Node BuildPane(
        string slot,
        string header,
        int allCount,
        List<TransferBoxItem> visible,
        HashSet<string> checkedSet,
        string query,
        Action<string> onQueryChange,
        Action<string> onToggleItem,
        Action<bool> onToggleAll,
        Action<string> onQuickMove)
    {
        int enabledCount = 0;
        int checkedEnabledCount = 0;
        for (int i = 0; i < visible.Count; i++)
        {
            if (!visible[i].IsEnabled) continue;
            enabledCount++;
            if (checkedSet.Contains(visible[i].Key)) checkedEnabledCount++;
        }

        bool allChecked = enabledCount > 0 && checkedEnabledCount == enabledCount;
        bool indeterminate = checkedEnabledCount > 0 && checkedEnabledCount < enabledCount;

        var headerLeft = new Div { Class = "flex min-w-0 items-center gap-2" };
        if (IsSelectAllVisible)
        {
            headerLeft.Children.Add(new Checkbox
            {
                Checked = allChecked,
                Indeterminate = indeterminate,
                Disabled = Disabled || enabledCount == 0,
                CheckedChanged = next => onToggleAll(next),
            });
        }
        headerLeft.Children.Add(new UIText(header) { Class = "truncate text-sm font-semibold text-foreground" });

        string countLabel = checkedEnabledCount > 0
            ? string.Concat(
                checkedEnabledCount.ToString(CultureInfo.InvariantCulture),
                "/",
                allCount.ToString(CultureInfo.InvariantCulture))
            : allCount.ToString(CultureInfo.InvariantCulture);

        var paneHeader = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-3 py-2.5",
            Children =
            [
                headerLeft,
                new UIText(countLabel) { Class = "shrink-0 text-xs tabular-nums text-muted" },
            ],
        };

        var paneChildren = new NodeList { paneHeader };

        if (IsSearchable)
        {
            var searchInput = new UIInput
            {
                Value = query,
                Placeholder = SearchPlaceholder,
                Disabled = Disabled,
                Class = "h-8 min-w-0 flex-1 border-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => onQueryChange(e.Value),
            };
            searchInput.Attributes["data-slot"] = slot + "-search";
            paneChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-b border-border-subtle px-3 py-1",
                Children = [ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"), searchInput],
            });
        }

        var list = new Div
        {
            Role = Role.ListBox,
            Class = "flex h-[220px] flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5",
        };
        list.Attributes["data-slot"] = slot + "-list";

        if (visible.Count == 0)
        {
            string msg = query.Trim().Length > 0 ? "No matches" : EmptyText;
            list.Children.Add(new UIText(msg) { Class = "py-10 text-center text-xs text-muted" });
        }
        else
        {
            for (int i = 0; i < visible.Count; i++)
            {
                var item = visible[i];
                bool isChecked = checkedSet.Contains(item.Key);
                bool disabled = Disabled || !item.IsEnabled;

                var box = new Span
                {
                    Class = ArcParts.Cn(
                        "inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors",
                        isChecked
                            ? "border-control-on bg-control-on text-control-glyph"
                            : "border-border-strong bg-surface"),
                    Children = isChecked ? [ArcParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")] : [],
                };

                var textCol = new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col text-left",
                    Children = [new UIText(item.Label) { Class = "truncate text-sm text-foreground" }],
                };
                if (!string.IsNullOrEmpty(item.Description))
                {
                    textCol.Children.Add(new UIText(item.Description) { Class = "truncate text-xs text-secondary" });
                }

                string itemKey = item.Key;
                var row = new UIButton
                {
                    Key = itemKey,
                    Role = Role.Option,
                    Disabled = disabled,
                    Class = ArcParts.Cn(
                        "flex w-full items-center gap-2.5 rounded-[10px] px-2.5 py-1.5 text-left transition-colors outline-none select-none cursor-pointer " +
                        "hover:bg-surface-muted disabled:pointer-events-none disabled:opacity-45",
                        isChecked ? "bg-accent-subtle/50" : null),
                    OnClick = _ =>
                    {
                        if (!disabled) onToggleItem(itemKey);
                    },
                    Children = [box, textCol],
                };
                row.Attributes["type"] = "button";
                row.Attributes["data-slot"] = slot + "-item";
                row.Attributes["aria-selected"] = isChecked ? "true" : "false";
                list.Children.Add(row);
            }
        }

        paneChildren.Add(list);

        var pane = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Children = paneChildren,
        };
        pane.Attributes["data-slot"] = slot;
        return pane;
    }

    private static UIButton BuildActionButton(
        AwAUI.Svg.SvgDocument icon,
        string ariaLabel,
        string slot,
        bool enabled,
        Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            AriaLabel = ariaLabel,
            Class = "inline-flex size-9 items-center justify-center rounded-control border border-border bg-surface text-foreground shadow-resting transition-colors " +
                    "hover:border-border-strong hover:bg-surface-muted active:scale-95 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring " +
                    "disabled:pointer-events-none disabled:opacity-40 cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void MoveKeys(IReadOnlyList<string> keysToMove, TransferBoxDirection direction, IReadOnlyList<string> currentTargetKeys)
    {
        if (keysToMove.Count == 0) return;

        var moveSet = new HashSet<string>(keysToMove, StringComparer.Ordinal);
        var nextTargets = new List<string>(currentTargetKeys);

        if (direction == TransferBoxDirection.ToTarget)
        {
            var existing = new HashSet<string>(nextTargets, StringComparer.Ordinal);
            for (int i = 0; i < keysToMove.Count; i++)
            {
                if (existing.Add(keysToMove[i]))
                {
                    nextTargets.Add(keysToMove[i]);
                }
            }
            RemoveFromChecked(_sourceChecked, moveSet);
        }
        else
        {
            nextTargets.RemoveAll(k => moveSet.Contains(k));
            RemoveFromChecked(_targetChecked, moveSet);
        }

        _targetKeys.Set(nextTargets);
        OnTransfer?.Invoke(direction, keysToMove);
    }

    private static void ToggleChecked(State<HashSet<string>> state, string key)
    {
        var copy = new HashSet<string>(state.Peek(), StringComparer.Ordinal);
        if (!copy.Add(key)) copy.Remove(key);
        state.Value = copy;
    }

    private static void ToggleAll(State<HashSet<string>> state, List<TransferBoxItem> visible, bool check)
    {
        var copy = new HashSet<string>(state.Peek(), StringComparer.Ordinal);
        for (int i = 0; i < visible.Count; i++)
        {
            if (!visible[i].IsEnabled) continue;
            if (check) copy.Add(visible[i].Key);
            else copy.Remove(visible[i].Key);
        }
        state.Value = copy;
    }

    private static void RemoveFromChecked(State<HashSet<string>> state, HashSet<string> removed)
    {
        var copy = new HashSet<string>(state.Peek(), StringComparer.Ordinal);
        copy.ExceptWith(removed);
        state.Value = copy;
    }

    private static List<TransferBoxItem> Filter(List<TransferBoxItem> list, string query)
    {
        string trimmed = query.Trim();
        if (trimmed.Length == 0) return list;
        var filtered = new List<TransferBoxItem>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                item.Key.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                (item.Description is not null && item.Description.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                filtered.Add(item);
            }
        }
        return filtered;
    }

    private static int CountCheckedEnabled(List<TransferBoxItem> list, HashSet<string> set)
    {
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsEnabled && set.Contains(list[i].Key)) count++;
        }
        return count;
    }

    private static bool HasEnabled(List<TransferBoxItem> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsEnabled) return true;
        }
        return false;
    }

    private static List<string> EnabledKeys(List<TransferBoxItem> list)
    {
        var keys = new List<string>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsEnabled) keys.Add(list[i].Key);
        }
        return keys;
    }

    private static List<string> CheckedEnabledKeys(List<TransferBoxItem> list, HashSet<string> set)
    {
        var keys = new List<string>();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsEnabled && set.Contains(list[i].Key)) keys.Add(list[i].Key);
        }
        return keys;
    }

    private sealed class KeyListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly KeyListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++) hash.Add(obj[i], StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }
}
