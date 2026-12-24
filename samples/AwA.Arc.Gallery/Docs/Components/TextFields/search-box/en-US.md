---
title: "Search box"
summary: "Search input paired with a non-focus-stealing anchored popup surface."
---

<Demo name="Playground" />

## When to use

`SearchBox` — Search input paired with a non-focus-stealing anchored popup surface.

- Use when you need search input paired with a non-focus-stealing anchored popup surface.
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

### Sizes & disabled state

Match toolbar density with Small, Medium, or Large sizes and communicate read-only search states with Disabled.

<Demo name="Sizes & disabled state" />

## Anatomy and states

Use SearchBox when you need full control over the anchored dropdown results (tabs, grouped previews, filters) while preserving focus in the search field.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Search input paired with a non-focus-stealing anchored popup surface.
- Arc search input paired with an anchored custom popup panel that never steals keyboard focus from the search input.
- Use SearchBox when you need full control over the anchored dropdown results (tabs, grouped previews, filters) while preserving focus in the search field.
- **Semantic roles**: `combobox`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `SearchBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseOnEscape` | `bool` | `true` | When true (default), pressing Escape closes the popup without clearing text; a second Escape clears text. |
| `DefaultOpen` | `bool` | `false` | Initial popup open state when uncontrolled. |
| `DefaultValue` | `string` | `""` | Initial query when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables input and prevents opening the popup. |
| `Open` | `bool?` | `null` | Controlled popup open state. |
| `OpenOnFocus` | `bool` | `false` | When true, focusing or clicking the search input opens the popup automatically. |
| `OpenOnInput` | `bool` | `false` | When true, typing non-empty text opens the popup automatically. |
| `Placeholder` | `string?` | `"Search..."` | Placeholder hint shown in the empty search input. |
| `PopupClass` | `string?` | `null` | Optional classes merged onto the popup surface. |
| `ShortcutHint` | `string?` | `null` | Optional trailing keyboard shortcut badge (e.g. ⌘K). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Field height preset. |
| `Value` | `string?` | `null` | Controlled query string. |
| `PopupContent` | `Node?` | `null` | Custom content rendered inside the anchored surface. |
| `OnSubmit` | `Action<string>?` | `null` | Raised when pressing Enter. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when the popup opens or closes. |
| `ValueChanged` | `Action<string>?` | `null` | Raised on every input change. |
| `Class` | `string?` | `null` | Additional classes merged onto the outer field frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.

## Source

- `src/AwA.Arc.Primitives/TextFields/SearchBox.cs`
- NuGet package: `AwAUI.Arc`
