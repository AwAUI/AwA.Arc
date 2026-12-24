---
title: "Code block"
summary: "Monospace code viewer with filename/language header, line numbers and copy confirmation."
---

<Demo name="Default" />

## When to use

`CodeBlock` — Monospace code viewer with filename/language header, line numbers and copy confirmation.

- Use when you need monospace code viewer with filename/language header, line numbers and copy confirmation.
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
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<CodeBlock FileName="TelemetryCard.awaui"
           Language="awaui"
           ShowLineNumbers="true"
           ShowCopyButton="true"
           Code="@_source"
           OnCopy="@HandleCopy" />
```

## Examples

### Minimal command bar

Disable line numbers for single-line CLI commands while preserving one-click copy feedback.

<Demo name="Minimal command bar" />

## Anatomy and states

Include FileName for multi-line source files and turn off ShowLineNumbers for single-line shell install commands.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `CodeBlock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `""` | Source code string split into monospace lines. |
| `FileName` | `string?` | `null` | Optional filename shown with a FileCode icon in the header. |
| `Language` | `string?` | `null` | Optional language badge displayed in the header bar. |
| `ShowCopyButton` | `bool` | `true` | Renders the Copy button with timed Copied confirmation. |
| `ShowLineNumbers` | `bool` | `true` | Displays a tabular-nums line number gutter. |
| `OnCopy` | `Action<string>?` | `null` | Invoked with the Code payload when the user clicks Copy. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.

## Source

- `src/AwA.Arc.Primitives/Tables/CodeBlock.cs`
- NuGet package: `AwAUI.Arc`
