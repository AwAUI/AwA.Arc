---
title: "Expanding search"
summary: "Icon button that expands into a ranked, grouped search field with match highlighting."
---

<Demo name="Console header search" />

## When to use

`ExpandingSearch` — Icon button that expands into a ranked, grouped search field with match highlighting.

- Use when you need icon button that expands into a ranked, grouped search field with match highlighting.
- **Structured data-entry forms**: collect names, emails, descriptions, and settings with clear labels, hints, and inline validation feedback.
- **Filter and lookup bars**: let users narrow tables, logs, or directories instantaneously from a compact header field.
- **Inline editing and collaboration**: edit titles in place or compose rich mentions without opening a full modal dialog.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Anchored at start

Pin the collapsed button to the leading edge with Anchor = Start so the field expands rightward into toolbar space.

<Demo name="Anchored at start" />

### Controlled query & disabled state

Drive expansion and query externally or lock search while data loads.

<Demo name="Controlled query & disabled state" />

## Anatomy and states

Use ExpandingSearch in crowded app headers where search should stay an unobtrusive icon until invoked.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc expanding search: waits as a compact circular icon button until activated, smoothly springs open via Morph into a search field with zero per-frame VDOM rebuilds, and displays Suggestions when empty and ranked, grouped results with highlighted match spans while typing.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `ExpandingSearch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Anchor` | `ExpandingSearchAnchor` | `End` | Edge where the collapsed icon button rests (Start or End). |
| `DefaultExpanded` | `bool` | `false` | Initial expanded state when uncontrolled. |
| `DefaultQuery` | `string` | `""` | Initial query text when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `EmptyHint` | `string` | `"Try a shorter word or check the spelling."` | Helper copy shown beneath the empty state. |
| `Expanded` | `bool?` | `null` | Controlled expanded state. |
| `ExpandedWidth` | `double` | `340` | Expanded search field width in logical pixels. |
| `Label` | `string` | `"Search"` | Accessible name of the trigger button and search field. |
| `MaxResults` | `int` | `6` | Maximum number of ranked results shown (default 6). |
| `Placeholder` | `string?` | `null` | Placeholder inside the expanded search field; defaults to Label. |
| `Query` | `string?` | `null` | Controlled query text. |
| `SuggestionsLabel` | `string` | `"Recent"` | Heading shown above Suggestions (default "Recent"). |
| `Items` | `IReadOnlyList<ExpandingSearchItem>` | `[]` | Searchable entries ranked by match quality and grouped by Group. |
| `Suggestions` | `IReadOnlyList<ExpandingSearchItem>?` | `null` | Recent or suggested entries shown before the user types. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Callback invoked when expanded state changes. |
| `OnSelect` | `Action<ExpandingSearchItem>?` | `null` | Invoked when a suggestion or match is activated. |
| `QueryChanged` | `Action<string>?` | `null` | Callback invoked when query text changes. |
| `Class` | `string?` | `null` | Additional classes merged onto the outer lane container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ExpandingSearchAnchor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` |  |
| `End` | `1` |  |

### `ExpandingSearchItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `Group` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Keywords` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |
| `Tag` | `object?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.

## Source

- `src/AwA.Arc.Primitives/TextFields/ExpandingSearch.cs`
- NuGet package: `AwAUI.Arc`
