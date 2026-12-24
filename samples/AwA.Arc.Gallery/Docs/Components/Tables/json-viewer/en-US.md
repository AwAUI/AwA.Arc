---
title: "JSON viewer"
summary: "Interactive collapsible JSON tree with syntax-colored primitives and item counts."
---

<Demo name="Interactive inspector" />

## When to use

`JsonViewer` — Interactive collapsible JSON tree with syntax-colored primitives and item counts.

- Use when you need interactive collapsible JSON tree with syntax-colored primitives and item counts.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<JsonViewer Json="@_webhookJson" InitialExpandDepth="2" />
```

## Examples

### 5,000-node virtualized viewport

Flat visible-row projection with viewport windowing materializes only ~15–30 DOM rows even when all 5,000 nodes are expanded.

<Demo name="5,000-node virtualized viewport" />

### Malformed JSON error state

Gracefully catches JsonException and displays an inline accessible danger diagnostic.

<Demo name="Malformed JSON error state" />

## Anatomy and states

Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized. Use InitialExpandDepth = 1 or 2 for clean initial scannability.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value & Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value & Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- **Semantic roles**: `alert`, `tree`.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value & Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- **Responsive**: Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized.
- **Performance**: High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value & Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- **Performance**: Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized.

## API reference

Public properties and callbacks on `JsonViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpandDepth` | `int?` | `null` | AwA.Arc alias overriding InitialExpandDepth when set. |
| `Density` | `JsonViewerDensity?` | `null` | Regular (30 px) or Compact (24 px) row height density. |
| `Element` | `JsonElement?` | `null` | Optional JsonElement input (cloned safely). |
| `FilterMatchesOnly` | `bool` | `true` | Preserves matching nodes and ancestor paths while filtering out non-matches. |
| `InitialExpandDepth` | `int` | `2` | Tree nesting depth expanded automatically on initial load. |
| `IsCopyable` | `bool` | `true` | Shows hover Copy-Value and Copy-JSON-Path actions with Copy → Check confirmation. |
| `IsPathVisible` | `bool` | `true` | Displays the bottom active JSON path bar with type badge and copy button. |
| `IsSearchable` | `bool` | `true` | Enables instant case-insensitive key & value search with match count. |
| `Json` | `string` | `"{}"` | Raw JSON text parsed via zero-reflection System.Text.Json.JsonDocument. |
| `MaxTreeHeight` | `double` | `420` | Maximum scrollable height of the tree body in px (default 420). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Motion level override. When null, follows MotionLevel. |
| `Overscan` | `int` | `5` | Extra rows materialized above and below the visible viewport window (default 5). |
| `PageSize` | `int` | `0` | Optional per-branch child page size (0 = unlimited, relying on viewport virtualization; > 0 shows "Show N more"). |
| `Query` | `string?` | `null` | Controlled search query. When null, search is managed internally. |
| `RootName` | `string` | `"$"` | Root prefix used for JSONPath formatting (e.g. $.user.roles[0]). |
| `SearchPlaceholder` | `string` | `"Search keys and values"` | Placeholder text for the search input. |
| `ShowGuides` | `bool` | `true` | Draws 1px vertical indent guide hairlines with active-branch highlighting. |
| `ShowToolbar` | `bool` | `true` | Displays the search box and Expand All / Collapse All toolbar. |
| `Value` | `JsonNode?` | `null` | Optional JsonNode input (takes precedence over Json). |
| `ViewportHeight` | `double?` | `null` | Explicit scrollable viewport height in px (defaults to MaxTreeHeight). |
| `VirtualizationThreshold` | `int` | `40` | Row count threshold above which virtualization automatically activates (default 40). |
| `Virtualized` | `bool` | `true` | Enables viewport row virtualization above VirtualizationThreshold. |
| `OnCopied` | `Action<JsonViewerCopyKind, string, string>?` | `null` | Callback fired with (kind, path, copiedText) on copy. |
| `OnReady` | `Action<JsonViewer>?` | `null` | Invoked once after initial mount with this component instance. |
| `OnRowSelected` | `Action<string, JsonViewerValueType>?` | `null` | Callback fired when the active row changes. |
| `QueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMatchIndex` | `int` | `not extracted` | Read-only active match index state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentPath` | `string?` | `not extracted` | Read-only current path state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | Read-only is virtualized state exposed by the component. |
| `MatchCount` | `int` | `not extracted` | Read-only match count state exposed by the component. |
| `ParseError` | `string?` | `not extracted` | Read-only parse error state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | Read-only realized row count state exposed by the component. |
| `TotalVisibleRowCount` | `int` | `not extracted` | Read-only total visible row count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `JsonViewerCopyKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Value` | `0` |  |
| `Path` | `1` |  |

### `JsonViewerDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` |  |
| `Compact` | `1` |  |

### `JsonViewerValueType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Object` | `0` |  |
| `Array` | `1` |  |
| `String` | `2` |  |
| `Number` | `3` |  |
| `Boolean` | `4` |  |
| `Null` | `5` |  |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.

## Source

- `src/AwA.Arc.Tables/Tables/JsonViewer.cs`
- NuGet package: `AwAUI.Arc`
