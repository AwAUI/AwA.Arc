---
title: "JSON viewer"
summary: "Collapsible JSON tree inspector with Light/Dark OKLCH syntax highlighting, ancestor-preserving search, viewport virtualization, and JSONPath copying."
---

<Demo name="Interactive inspector" />

## When to use

`JsonViewer` parses `Json`, `JsonNode`, or `JsonElement` payloads using a zero-reflection `System.Text.Json.JsonDocument` projection model and presents an interactive, collapsible tree with syntax-colored primitives, collapsed object/array previews, vertical indent guides, instant search with match stepping, and per-row value or JSONPath copy actions.

- **Webhook delivery inspection**: Display `invoice.paid` or `order.updated` event payloads with `InitialExpandDepth="2"` so developers see top-level metadata and `data` keys immediately while deeper branches stay collapsed.
- **API response debugging**: Render REST or RPC responses beside request builders, letting engineers click any row to inspect its formatted JSONPath (`$.data.customer.roles[0]`) and copy either the value or path in one click.
- **Structured log and audit details**: Embed inside incident timelines or observability drawers so operators can search keys and primitive values across nested `metadata` objects.
- **Large telemetry or catalog payloads**: Keep `Virtualized="true"` (enabled above 40 visible rows) so expanding thousands of nodes still realizes only the rows in the viewport band.

## When not to use

- **Showing a static snippet or config file to copy as one block**: Use [Code block](/arc/code-block), which presents raw monospace source with line numbers and a single header copy action.
- **Navigating selectable folders, routes, or non-JSON hierarchies**: Use [Tree view](/arc/tree-view), which is designed for item selection, file icons, and optional drag-and-drop rather than JSON parsing.
- **Comparing uniform records across sortable columns**: Use [Table](/arc/table) when every item shares the same fields and users sort or multi-select rows.
- **Editing JSON or text inline**: `JsonViewer` is read-only; use [Code editor](/arc/code-editor) or [Textarea](/arc/textarea) when users need to modify the document.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and table controls during application startup:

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

<JsonViewer Json="@_webhookJson"
            InitialExpandDepth="2"
            MaxTreeHeight="420"
            IsSearchable="true"
            IsCopyable="true"
            IsPathVisible="true"
            OnCopied="@HandleCopied" />
```

### Programmatic C# usage

```csharp
var viewer = new JsonViewer
{
    RootName = "$",
    InitialExpandDepth = 2,
    Density = JsonViewerDensity.Regular,
    Json = webhookPayload,
    OnRowSelected = (path, type) => UpdateInspectorStatus(path, type),
    OnCopied = (kind, path, text) => ShowCopyToast(kind, path),
};
```

### Anatomy

1. **Toolbar** (`ShowToolbar`, `IsSearchable`): Holds the search pill (`data-slot="arc-json-viewer-search-pill"`) with match counter (`1/3` or `0/0`), previous/next match buttons, clear-search button, and `Expand All` / `Collapse All` icon buttons.
2. **Tree body** (`MaxTreeHeight`, `ViewportHeight`): Vertical scrolling container (`420 px` max height by default) with 1 px vertical indent guide hairlines (`ShowGuides`) that highlight along the hovered or focused active branch.
3. **Tree rows**: Render the key or array index, colon, syntax-colored value (`String`, `Number`, `Boolean`, `Null`), collapsed previews (`{ id, name, ... }` or item counts), and hover/active `Copy value` and `Copy path` icon buttons (`IsCopyable`).
4. **Pagination row** (`PageSize`): When `PageSize > 0`, long branches show a `"Show N more"` button at the end of the page to reveal additional children on demand.
5. **Bottom JSONPath bar** (`IsPathVisible`): Displays the active row's formatted path (rooted at `RootName`, default `"$"`), its `JsonViewerValueType` badge, and a quick copy-path button.
6. **Parse error alert** (`data-slot="arc-json-viewer-error"`, `role="alert"`): Replaces the tree body with an inline danger diagnostic whenever `Json` fails to parse.

### Loading data (`Json`, `Value`, `Element`)

`JsonViewer` accepts three inputs with clear precedence: `Element` (`JsonElement?`) takes highest priority, followed by `Value` (`JsonNode?`), and finally `Json` (`string`). Whenever the active input changes, expansion resets to `DefaultExpandDepth ?? InitialExpandDepth`, active search reruns, and scroll resets to the top.

### 5,000-node virtualized viewport

Flat visible-row projection paired with viewport windowing (`Virtualized="true"`, `VirtualizationThreshold="40"`, `Overscan="5"`) materializes only the rows visible inside `MaxTreeHeight` / `ViewportHeight` (~15–30 DOM rows) even when all 5,000 nodes are expanded.

<Demo name="5,000-node virtualized viewport" />

### Malformed JSON error state

Invalid JSON input is caught safely without throwing unhandled exceptions, rendering an inline accessible `role="alert"` diagnostic and exposing the message on `ParseError`.

<Demo name="Malformed JSON error state" />

```xml
@using AwA.Arc

<JsonViewer Json="@("{ \"broken\": [1, 2, }")" />
```

### Densities and imperative API

- **Densities** (`JsonViewerDensity`): `Regular` uses 30 px row slots, 16 px indentation, and 13 px monospace text; `Compact` uses 24 px row slots, 12 px indentation, and 12 px text. When `Density` is `null`, the viewer follows `ArcThemeManager.Tokens.Density`.
- **Imperative methods**: Call `ExpandAll()`, `CollapseAll()`, `Expand(path)`, `Collapse(path)`, `Toggle(path)`, `SetQuery(query)`, `NextMatch()`, `PreviousMatch()`, `FocusPath(path)`, `SetScrollTop(offset)`, or `CopyRow(path, kind)` on a component reference (or via `OnReady`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Row accordion springs**: In non-virtualized trees under `ArcMotionLevel.Full`, expanding a branch animates newly revealed rows with smooth height springs (`RowAccordionAnimator`) and an 18 ms sibling stagger (`slideFromX: -4`).
- **Virtualization handoff**: Once visible rows exceed `VirtualizationThreshold` (or virtualization is active), row accordion timers cancel automatically so scrolling stays locked at O(1) DOM cost.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** plays accordion and hover/copy micro-transitions, **Reduced** updates rows immediately with subtle color fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The tree body exposes `role="tree"`, parse diagnostics expose `role="alert"`, and decorative indent hairlines/icons carry `aria-hidden="true"`.
- **ARIA attributes**: Search controls expose `aria-label="Search JSON"`, `"Previous match"`, `"Next match"`, and `"Clear search"`; rows support full keyboard navigation and copy shortcuts.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves focus to the next or previous visible row and scrolls it into view. |
| `ArrowRight` | Expands a collapsed branch, or moves to the first child of an already-expanded branch. |
| `ArrowLeft` | Collapses an expanded branch, or moves focus to the parent branch. |
| `Home` / `End` | Jumps to the first (root) or last visible row. |
| `Enter` / `Space` | Toggles a branch row, or loads the next page on a `"Show N more"` row. |
| `Ctrl+C` / `Cmd+C` | Copies the focused row's JSON value (`JsonViewerCopyKind.Value`). |
| `Ctrl+Shift+C` / `Cmd+Shift+C` | Copies the focused row's JSONPath (`JsonViewerCopyKind.Path`). |
| `Enter` / `Shift+Enter` (in search) | Jumps to the next or previous search match. |
| `Escape` (in search) | Clears the active search query when non-empty. |

## API reference

Public properties and callbacks on `JsonViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpandDepth` | `int?` | `null` | Overrides `InitialExpandDepth` when set. |
| `Density` | `JsonViewerDensity?` | `null` | `Regular` (30 px) or `Compact` (24 px) row height density; follows theme density when null. |
| `Element` | `JsonElement?` | `null` | Optional `JsonElement` input (cloned safely; highest precedence). |
| `FilterMatchesOnly` | `bool` | `true` | Preserves matching nodes and ancestor paths while filtering out non-matches. |
| `InitialExpandDepth` | `int` | `2` | Tree nesting depth expanded automatically on initial load. |
| `IsCopyable` | `bool` | `true` | Shows hover Copy-Value and Copy-Path row actions and bottom path copy button. |
| `IsPathVisible` | `bool` | `true` | Displays the bottom active JSONPath bar with value-type badge and copy button. |
| `IsSearchable` | `bool` | `true` | Enables instant case-insensitive key and value search with match counter and stepping. |
| `Json` | `string` | `"{}"` | Raw JSON text parsed via zero-reflection `System.Text.Json.JsonDocument`. |
| `MaxTreeHeight` | `double` | `420` | Maximum scrollable height of the tree body in px. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance motion level override; follows `ArcThemeManager.MotionLevel` when null. |
| `Overscan` | `int` | `5` | Extra rows materialized above and below the visible viewport window. |
| `PageSize` | `int` | `0` | Optional per-branch child page size (`0` = unlimited with viewport virtualization; `> 0` shows `"Show N more"`). |
| `Query` | `string?` | `null` | Controlled search query. When null, search state is managed internally. |
| `RootName` | `string` | `"$"` | Root prefix used for JSONPath formatting (e.g., `$.user.roles[0]`). |
| `SearchPlaceholder` | `string` | `"Search keys and values"` | Placeholder text for the search input. |
| `ShowGuides` | `bool` | `true` | Draws 1 px vertical indent guide hairlines with active-branch highlighting. |
| `ShowToolbar` | `bool` | `true` | Displays the search bar and Expand All / Collapse All toolbar. |
| `Value` | `JsonNode?` | `null` | Optional `JsonNode` input (takes precedence over `Json`). |
| `ViewportHeight` | `double?` | `null` | Explicit scrollable viewport height in px (defaults to `MaxTreeHeight`). |
| `VirtualizationThreshold` | `int` | `40` | Row count threshold above which virtualization activates automatically. |
| `Virtualized` | `bool` | `true` | Enables viewport row virtualization above `VirtualizationThreshold`. |
| `OnCopied` | `Action<JsonViewerCopyKind, string, string>?` | `null` | Callback fired with `(kind, path, copiedText)` on copy. |
| `OnReady` | `Action<JsonViewer>?` | `null` | Invoked once after initial mount with this component instance. |
| `OnRowSelected` | `Action<string, JsonViewerValueType>?` | `null` | Callback fired with `(path, valueType)` when the active row changes. |
| `QueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMatchIndex` | `int` | `0` | Read-only 0-based index of the current search match. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` executions for performance diagnostics. |
| `CurrentPath` | `string?` | `null` | Read-only JSONPath of the currently active row. |
| `HasActiveAnimationTimer` | `bool` | `false` | Read-only flag indicating whether an expand/collapse accordion animation is active. |
| `IsVirtualized` | `bool` | `false` | Read-only flag indicating whether viewport windowing is active for the current render. |
| `MatchCount` | `int` | `0` | Read-only total number of search matches in the current query. |
| `ParseError` | `string?` | `null` | Read-only JSON parse error message, or `null` when valid. |
| `RealizedRowCount` | `int` | `0` | Read-only number of DOM rows realized in the current viewport window. |
| `TotalVisibleRowCount` | `int` | `0` | Read-only total number of flattened visible rows in the projected tree. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and row accordion transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without height/slide springs. |
| `Off` | `2` | Immediate state transitions with all animation timers disabled. |

### `JsonViewerCopyKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Value` | `0` | Copies the row's primitive value or formatted JSON subtree. |
| `Path` | `1` | Copies the row's formatted JSONPath expression (e.g., `$.data.items[0]`). |

### `JsonViewerDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` | Standard row density (30 px row height, 16 px indent, 13 px text). |
| `Compact` | `1` | Compact row density (24 px row height, 12 px indent, 12 px text). |

### `JsonViewerValueType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Object` | `0` | JSON object node (`{ ... }`). |
| `Array` | `1` | JSON array node (`[ ... ]`). |
| `String` | `2` | JSON string primitive. |
| `Number` | `3` | JSON numeric primitive. |
| `Boolean` | `4` | JSON boolean primitive (`true` or `false`). |
| `Null` | `5` | JSON `null` literal. |

## Related

- [Code block](/arc/code-block): Read-only source frame for copying complete JSON snippets as raw text.
- [Tree view](/arc/tree-view): Hierarchical tree navigation for files, folders, and selectable items.
- [Table](/arc/table): Sortable multi-column data table for uniform record collections.
- [Copy button](/arc/copy-button): Standalone inline copy trigger for single IDs or secrets.

## Source

- `src/AwA.Arc.Tables/Tables/JsonViewer.cs`
- NuGet package: `AwAUI.Arc`
