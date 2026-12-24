---
title: "Tree select"
summary: "Dropdown hierarchical picker with single/multiple modes, cascading tri-state checkboxes, async lazy loading, and ancestor-preserving search."
---

<Demo name="Cascading multi-select organization tree" />

## When to use

`TreeSelect` picks one node or a cascading set of nodes from a nested hierarchy inside a compact dropdown trigger. Typing in the search bar filters the tree while keeping every matching node's ancestor trail expanded and highlighting matched substrings—complete with match count navigation (`1/N`, previous/next buttons) and optional async child loading.

- **Organization, department, and team pickers**: check a parent department in `TreeSelectMode.Multiple` to select all enabled squads beneath it, with tri-state (`mixed`) indicators on partially selected branches.
- **File, folder, and repository paths**: set `SelectionMode="TreeSelectMode.Single"`, `LeafOnly="true"`, and `ShowFullPath="true"` to require leaf picks and show the breadcrumb path in the trigger.
- **Permission scopes and category trees**: control how multi-selection outputs are summarized via `CheckStrategy` (`Leaves`, `Parents`, or `All`).
- **Large or remote hierarchies**: mark expandable placeholders with `HasChildren: true` and supply `LoadChildrenAsync` to load child branches on demand with inline spinners and error retry.

## When not to use

- **Fixed 2–5 level taxonomies where side-by-side sibling columns help**: use [Cascader](/arc/cascader).
- **Short flat lists**: use [Select](/arc/select) or [Multi select](/arc/multi-select).
- **Always-visible page navigation or inline tree inspection**: use [Tree view](/arc/tree-view).
- **Tabular multi-column records with pagination**: use [Lookup](/arc/lookup).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc

<TreeSelect Nodes="_orgTree"
            SelectionMode="TreeSelectMode.Multiple"
            CheckStrategy="TreeSelectCheckStrategy.Parents"
            Values="@_selectedUnits.Value"
            ValuesChanged="next => _selectedUnits.Value = next"
            ExpandDepth="1"
            Placeholder="Select teams..." />

@code {
    readonly State<IReadOnlyList<string>> _selectedUnits = new((IReadOnlyList<string>)["eng-ui"]);
    readonly TreeSelectNode[] _orgTree =
    [
        new("eng", "Engineering", ArcIcons.Code, Children:
        [
            new("eng-ui", "UI Platform", ArcIcons.Layers),
            new("eng-rt", "Runtime Core", ArcIcons.Cpu),
        ]),
        new("design", "Design Systems", ArcIcons.Palette, Children:
        [
            new("des-arc", "Arc Tokens", ArcIcons.Sparkles),
        ]),
    ];
}
```

### Programmatic C#

```csharp
var folderPicker = new TreeSelect
{
    Nodes = rootFolders,
    SelectionMode = TreeSelectMode.Single,
    LeafOnly = true,
    ShowFullPath = true,
    PathSeparator = " / ",
    ExpandDepth = -1,
    LoadChildrenAsync = async (node, ct) => await api.GetChildrenAsync(node.Value, ct),
    ValueChanged = path => OpenTargetFolder(path),
};
```

### Anatomy

1. **Trigger**: A `role="combobox"` button showing either the chosen label / joined ancestor path (`Single` mode) or removable chips + `"+N"` overflow pill (`Multiple` mode), along with an optional clear button (`IsClearable`) and rotating chevron.
2. **Search & match navigator** (`IsSearchable`): Auto-focused search input with live match count badge (`"1/3"`) and up/down match-jump buttons that scroll matching rows into view.
3. **Tree container**: A `role="tree"` (`max-h-64`) scrollable surface with `ArcListHighlight` glider and indented `role="treeitem"` rows (`depth * 16 + 8` px) showing expand toggles, optional tri-state checkboxes, icons, highlighted match text, and inline loading/retry rows for async lazy loading.

### Single selection, LeafOnly & ShowFullPath

In `TreeSelectMode.Single`, clicking a node commits `Value` and closes the popover. Set `LeafOnly = true` to make parent nodes expand/collapse instead of selecting, and set `ShowFullPath = true` to display the full ancestor chain joined by `PathSeparator` (`" / "` by default) inside the trigger.

<Demo name="Single selection, LeafOnly & ShowFullPath" />

### Check strategy comparison & disabled

In `TreeSelectMode.Multiple`, `CheckStrategy` controls which values are emitted to `Values` / `ValuesChanged` and rendered as trigger chips:
- **`Leaves`** (default): emits only checked leaf nodes.
- **`Parents`**: collapses fully checked subtrees into their parent node value.
- **`All`**: emits every fully checked parent and leaf node.

Set `Disabled = true` to lock the trigger, or `IsEnabled: false` on individual `TreeSelectNode` items so disabled leaves keep their state during parent cascading.

<Demo name="Check strategy comparison & disabled" />

## Motion

- The popover surface animates open and closed via `animate-arc-menu-in` and `animate-arc-menu-out`, while expand chevrons and the trigger chevron rotate smoothly (`arc-chevron`).
- `ArcListHighlight` glides smoothly across hovered and keyboard-focused tree rows.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays menu transitions, chevron rotation, and glider motion, **Reduced** falls back to short fades, and **Off** snaps immediately.

## Accessibility and keyboard

- The trigger exposes `role="combobox"` and `aria-expanded`; the tree container exposes `role="tree"` and `aria-multiselectable="true"` in `Multiple` mode.
- Each row exposes `role="treeitem"`, `aria-level`, `aria-posinset`, `aria-setsize`, `aria-selected`, `aria-expanded` (for branches), and tri-state `aria-checked` (`"true"`, `"mixed"`, `"false"`) in `Multiple` mode.
- Async loading rows use `role="status"` and failed child fetches render an inline `role="alert"` row with a **Retry** button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` (trigger) | Opens the tree dropdown popover (and focuses the search box if `IsSearchable` is true). |
| `ArrowDown` / `ArrowUp` (tree) | Moves focus to the next or previous visible tree row. |
| `ArrowRight` (tree row) | Expands a collapsed parent (triggering `LoadChildrenAsync` if lazy) or moves into its first child. |
| `ArrowLeft` (tree row) | Collapses an expanded parent or moves focus back to its parent node. |
| `Home` / `End` (tree) | Jumps to the first or last visible row in the tree. |
| `Enter` / `Space` (tree row) | Selects the node (`Single`), toggles branch expansion (`LeafOnly`), or toggles the tri-state checkbox (`Multiple`). |
| `Escape` (open) | Clears non-empty search text first; when empty, closes the dropdown popover. |

## API reference

Public properties and callbacks on `TreeSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<TreeSelectNode>` | `[]` | Root hierarchical tree nodes. |
| `LoadChildrenAsync` | `Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>>?` | `null` | Optional async lazy loader invoked when expanding a node with `HasChildren: true`. |
| `SelectionMode` | `TreeSelectMode` | `TreeSelectMode.Single` | `Single` click-to-pick mode or `Multiple` cascading checkbox mode. |
| `CheckStrategy` | `TreeSelectCheckStrategy` | `TreeSelectCheckStrategy.Leaves` | Controls whether `Multiple` mode reports `Leaves`, `Parents`, or `All`. |
| `Value` | `string?` | `null` | Controlled selected node value in `Single` mode. |
| `DefaultValue` | `string` | `""` | Default selected node value when uncontrolled in `Single` mode. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the single selected value changes. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled selected node values in `Multiple` mode. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Default selected values when uncontrolled in `Multiple` mode. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the multi-selected values change. |
| `LeafOnly` | `bool` | `false` | In `Single` mode, prevents selecting parent branches and toggles expansion instead. |
| `ShowFullPath` | `bool` | `false` | In `Single` mode, displays the joined ancestor path in the trigger. |
| `PathSeparator` | `string` | `" / "` | Separator inserted between path segments when `ShowFullPath` is true. |
| `ExpandDepth` | `int` | `1` | Initial auto-expand depth (`0` = collapsed, `1` = roots expanded, `-1` = expand all). |
| `MaxVisibleChips` | `int` | `2` | Maximum chips shown in the `Multiple` trigger before folding into `+N`. |
| `IsSearchable` | `bool` | `true` | Enables ancestor-preserving search filtering and match navigation. |
| `IsClearable` | `bool` | `true` | Shows a clear button in the trigger while a selection exists. |
| `Placeholder` | `string` | `"Select an option"` | Placeholder text shown when nothing is selected. |
| `SearchPlaceholder` | `string` | `"Search tree..."` | Placeholder text inside the tree search input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `TreeSelectMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Clicking a node selects it (or toggles expansion when `LeafOnly` is true) and closes the dropdown. |
| `Multiple` | `1` | Every row shows a tri-state checkbox; checking a parent cascades across enabled descendants. |

### `TreeSelectCheckStrategy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Leaves` | `0` | Reports only checked leaf nodes in `Values` and trigger chips. |
| `Parents` | `1` | Collapses fully checked subtrees and reports the parent node value instead of its leaves. |
| `All` | `2` | Reports every fully checked node (both parents and leaves). |

### `TreeSelectNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique node identifier stored in `Value` or `Values`. |
| `Label` | `string` | `—` | Display text rendered in the tree row and trigger. |
| `Icon` | `SvgDocument?` | `null` | Optional leading node icon. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting this node (preserved during parent cascading). |
| `Children` | `IReadOnlyList<TreeSelectNode>?` | `null` | Nested child nodes rendered beneath this branch. |
| `HasChildren` | `bool` | `false` | Marks an initially empty node as lazily expandable via `LoadChildrenAsync`. |

## Related

- [Cascader](/arc/cascader): Multi-column level-by-level picker for fixed 2–5 level hierarchies.
- [Multi select](/arc/multi-select): Flat single-line multi-select with removable chips and `+N` folding.
- [Tree view](/arc/tree-view): Inline page tree component for always-visible hierarchical navigation.
- [Select](/arc/select): Single-level dropdown option picker.
- [Lookup](/arc/lookup): Multi-column table picker with pagination and async remote loading.

## Source

- `src/AwA.Arc.Primitives/Selects/TreeSelect.cs`
- NuGet package: `AwAUI.Arc`
