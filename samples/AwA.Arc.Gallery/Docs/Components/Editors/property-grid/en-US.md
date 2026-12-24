---
title: "Property grid"
summary: "Categorized AOT-safe property inspector with typed inline editors and description bar."
---

<Demo name="Interactive PropertyGrid" />

## When to use

`PropertyGrid` — Categorized AOT-safe property inspector with typed inline editors and description bar.

- Use when you need categorized AOT-safe property inspector with typed inline editors and description bar.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
<PropertyGrid Title="Surface Inspector" Items="@_items" PropertyChanged="Apply" />
```

## Examples

### Custom editor factory & compact telemetry

Supply CustomEditor to inject domain-specific inline editors (such as a quick preset bar) alongside Compact read-only runtime metrics.

<Demo name="Custom editor factory & compact telemetry" />

## Anatomy and states

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories & nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering & toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories & nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering & toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- **Semantic roles**: `alert`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`, `aria-orientation`, `aria-pressed`, `aria-valuemin`, `aria-valuenow`.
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
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Performance**: High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories & nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering & toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `PropertyGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Categorized` | `bool` | `true` | Groups properties under collapsible category headers (default true). Used as the initial sort mode when SortMode is null. |
| `DefaultExpandNested` | `bool` | `false` | When true, nested Children start expanded. |
| `DefaultLabelWidth` | `double` | `140` | Initial label column width in pixels; drag the column splitter to resize with zero DOM rebuilds. |
| `Density` | `PropertyGridDensity?` | `null` | Regular (40px rows) or Compact (30px rows); follows ArcThemeManager density when null. |
| `EmptyText` | `string` | `"No matching properties."` | Message shown when there are no properties or nothing matches the search query. |
| `FilterText` | `string?` | `null` | Controlled search filter text. When null, managed internally. |
| `LabelWidth` | `double?` | `null` | Controlled label column width in logical pixels. |
| `MinEditorWidth` | `double` | `96` | Minimum editor column width in logical pixels (AwA.Arc default: 96px). |
| `MinLabelWidth` | `double` | `64` | Minimum label column width in logical pixels (AwA.Arc default: 64px). |
| `MiscCategoryText` | `string` | `"General"` | Category name assigned to properties with an empty category (default `"General"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides ArcThemeManager motion (Full, Reduced, or Off) for chevron and switch transitions. |
| `ReadOnly` | `bool` | `false` | Disables all inline editors. |
| `SearchPlaceholder` | `string` | `"Search properties..."` | Placeholder text for the search input. |
| `SelectedKey` | `string?` | `null` | Controlled selected property key. |
| `ShowDescription` | `bool` | `true` | Displays the bottom description bar with selected property name, type badge, and help copy. |
| `ShowResetAll` | `bool` | `true` | Shows the Reset All button in the toolbar (default true). |
| `ShowSearch` | `bool` | `true` | Displays the instant search filter bar with match count and clear button. |
| `ShowSortToggle` | `bool` | `true` | Displays the Categorized / Alphabetical segmented toggle and Expand/Collapse All button. |
| `SortMode` | `PropertyGridSortMode?` | `null` | Controlled Categorized or Alphabetical ordering (defaults to Categorized). |
| `Source` | `IPropertyGridSource?` | `null` | Optional reflection-free IPropertyGridSource adapter (wins over Items). |
| `Title` | `string?` | `null` | Optional inspector header title. |
| `Items` | `IReadOnlyList<PropertyGridItem>` | `[]` | AOT-safe descriptors supporting Text, Number, Boolean, Choice, Color, Slider, and ReadOnly. |
| `CustomEditor` | `Func<PropertyGridEditorContext, Node>?` | `null` | Optional custom inline editor factory invoked before built-in editors. |
| `FilterTextChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LabelWidthChanged` | `Action<double>?` | `null` | Invoked when the user finishes dragging or resets the column splitter. |
| `OnBrowseFile` | `Action<PropertyGridItem, Action<string>>?` | `null` | Optional browse handler for FilePath rows without an item-level OnBrowse. |
| `OnReady` | `Action<PropertyGrid>?` | `null` | Invoked once when the component is mounted for programmatic control or test inspection. |
| `PropertyChanged` | `Action<string, object>?` | `null` | Invoked when any property value is edited or reset to its DefaultValue. |
| `SelectedKeyChanged` | `Action<string>?` | `null` | Invoked when a property row is selected. |
| `SortModeChanged` | `Action<PropertyGridSortMode>?` | `null` | Invoked when the sort mode changes. |
| `Validator` | `Func<PropertyGridItem, object, string>?` | `null` | Optional global validation callback invoked for each property in addition to Validate. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSelectedKey` | `string?` | `not extracted` | Read-only active selected key state exposed by the component. |
| `ActiveSortMode` | `PropertyGridSortMode` | `not extracted` | Read-only active sort mode state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of Build executions (remains constant during imperative splitter drags). |
| `CurrentLabelWidth` | `double` | `not extracted` | Read-only current label width state exposed by the component. |
| `ErrorCount` | `int` | `not extracted` | Read-only error count state exposed by the component. |
| `ProjectionCount` | `int` | `not extracted` | Read-only projection count state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | Read-only realized row count state exposed by the component. |
| `TotalMatchedCount` | `int` | `not extracted` | Read-only total matched count state exposed by the component. |
| `ValidationErrors` | `IReadOnlyDictionary<string, string>` | `not extracted` | Read-only validation errors state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PropertyGridDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` |  |
| `Compact` | `1` |  |

### `PropertyGridEditorContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `PropertyGridItem` | `—` | Structured data supplied by the consuming application. |
| `Value` | `object?` | `—` | Primary value carried by the model. |
| `IsReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsModified` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SetValue` | `Action<object>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ResetValue` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `PropertyGridItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Kind` | `PropertyGridKind` | `—` | Structured data supplied by the consuming application. |
| `Value` | `object?` | `—` | Primary value carried by the model. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `DefaultValue` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Choices` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |
| `Min` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Step` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Unit` | `string?` | `—` | Text data supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Disables all inline editors. |
| `TypeName` | `string?` | `—` | Optional explicit type label displayed in the bottom description bar (e.g. `"Vector2"`, `"Color"`). |
| `EditorKey` | `string?` | `—` | Optional custom editor key passed through PropertyGridEditorContext. |
| `Order` | `int` | `—` | Optional display order within a category (default 0 preserves declaration order). |
| `Children` | `IReadOnlyList<PropertyGridItem>?` | `—` | Optional nested sub-object or collection child property descriptors. |
| `DefaultExpanded` | `bool` | `—` | When true, nested Children start expanded. |
| `Validate` | `Func<object, string>?` | `—` | Optional validation callback returning an error message when invalid, or null when valid. |
| `FileFilter` | `string?` | `—` | Optional file filter hint used by FilePath. |

### `PropertyGridKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` |  |
| `Number` | `1` |  |
| `Boolean` | `2` |  |
| `Choice` | `3` |  |
| `Color` | `4` |  |
| `Slider` | `5` |  |
| `ReadOnly` | `6` | Disables all inline editors. |
| `SearchableChoice` | `7` |  |
| `Date` | `8` |  |
| `DateTime` | `9` |  |
| `Flags` | `10` |  |
| `FilePath` | `11` |  |
| `List` | `12` |  |

### `PropertyGridSortMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Categorized` | `0` |  |
| `Alphabetical` | `1` |  |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Extras/Editors/PropertyGrid.cs`
- NuGet package: `AwAUI.Arc`
