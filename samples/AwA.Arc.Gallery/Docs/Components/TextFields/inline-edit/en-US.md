---
title: "Inline edit"
summary: "Click-to-edit text display that swaps into a focused inline input on activation and commits on Enter or blur."
---

<Demo name="Rename in place" />

## When to use

`InlineEdit` renders a value as clean resting text inside a subtle hover-pill button and swaps directly into a focused input in place when clicked or activated via keyboard. It shines for titles, labels, and short values that users read often and edit occasionally without needing an always-visible form border or modal dialog.

- **Project and workspace titles in page headers**: display `"AwA.Arc Design System"` as clean heading typography (`Class="font-semibold"`) that turns into an editable input on click.
- **Dashboard, report, and board names**: let users rename a saved report or Kanban column inline without leaving the current view or shifting neighboring controls.
- **Quick single-field corrections in inspectors and cards**: edit a short tagline, environment alias, or display name directly inside a summary panel, committing on `Enter` or blur and discarding on `Escape`.

## When not to use

- **Multi-field forms saved together**: use [Input](/arc/input) or [Textarea](/arc/textarea) inside [Form & item](/arc/form) so users can review all fields before submitting.
- **Fields that must always look editable**: search bars, sign-up inputs, or required onboarding fields belong in [Input](/arc/input) so their borders and labels are immediately discoverable.
- **Multi-line descriptions or long prose**: `InlineEdit` renders a single-line truncated display and a single-line input; use [Textarea](/arc/textarea) for multi-paragraph notes.
- **Choosing from a predefined option list**: use [Select](/arc/select) or [Combobox](/arc/combobox) for statuses, roles, or categories.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-col gap-2 max-w-md rounded-panel border border-border bg-surface p-4">
    <InlineEdit Value="@_title.Value"
                ValueChanged="v => _title.Value = v"
                Placeholder="Untitled project"
                Class="font-semibold" />
    <InlineEdit Value="@_subtitle.Value"
                ValueChanged="v => _subtitle.Value = v"
                Placeholder="Add a short tagline..." />
</div>

@code {
    readonly State<string> _title = new("AwA.Arc Design System");
    readonly State<string> _subtitle = new("OKLCH tokens + physical springs");
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var title = new State<string>("AwA.Arc Design System");

new InlineEdit
{
    Value = title.Value,
    ValueChanged = v => title.Value = v,
    Placeholder = "Untitled project",
    Class = "font-semibold",
};
```

## Anatomy and states

### Anatomy

1. **Resting trigger button** (`data-slot="arc-inline-edit"`): a `button` (`type="button"`) with `rounded-control`, `px-2.5 py-1.5`, and `hover:bg-surface-muted` that displays either `Value` (or `DefaultValue`) in `text-foreground` or `Placeholder` in `text-muted`, truncated cleanly with `truncate`.
2. **Edit affordance glyph**: a trailing 14 px `Pencil` icon (`size-3.5 text-muted`) that stays invisible (`opacity-0`) at rest and fades in (`opacity-100`) on hover (`group-hover`) or keyboard focus (`group-focus-visible`).
3. **Inline editor** (`data-slot="arc-inline-edit-input"`): when activated, swaps into a single-line `AwAUI.UI.Input` (`h-[var(--arc-control-sm)]`, `min-w-[120px]`, `border-border-strong`, `ring-2 ring-focus-ring`) pre-populated with a local draft copy and focused automatically via `UseEffect`.

### Interaction states

- **Controlled / uncontrolled value** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed state. `ValueChanged` fires only when an edit is committed via `Enter`, submit, or blur—never on intermediate keystrokes or when cancelled with `Escape`.
- **Editing draft isolation**: typing edits an internal `_draft` state; pressing `Escape` sets `_cancelled = true` and exits edit mode without modifying the committed value or invoking `ValueChanged`.
- **Disabled** (`Disabled`): prevents entering edit mode even if previously editing, disables the trigger button (`opacity-50`), and blocks pointer clicks.

### Best practices

- Provide a meaningful `Placeholder` (such as `"Add a short tagline..."`) so empty editable fields remain visible and clickable.
- Keep `InlineEdit` to concise single-line strings; wrap with `Field` or pass `aria-label` via `Class`/parent context if the resting text does not self-describe what is being renamed.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- The resting button transitions background color smoothly on hover (`transition-colors`), while the trailing `Pencil` glyph crossfades opacity (`transition-opacity`) on hover and keyboard focus-visible.
- Swapping between the resting display button and the compact 36 px (`--arc-control-sm`) input happens immediately on activation, commit, or cancel so text metrics remain crisp and predictable.

## Accessibility and keyboard

- The resting display renders as a native `<button type="button">` so keyboard users can Tab to it and press `Enter` or `Space` to start editing.
- Focus moves automatically into the inline `<input>` upon entering edit mode (`_inputRef.Current?.Focus()`).
- Disabled buttons are removed from normal keyboard activation (`Disabled="true"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (resting) | Enters edit mode and focuses the inline text input with the current text loaded into the draft. |
| `Enter` (editing) | Commits the draft value, exits edit mode, and invokes `ValueChanged`. |
| `Escape` (editing) | Cancels editing, discards the draft, and restores the previous committed value without calling `ValueChanged`. |
| `Tab` / blur (editing) | Commits the draft value when focus leaves the input (unless cancelled via `Escape`). |

## API reference

Public properties and callbacks on `InlineEdit`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial text value when used in uncontrolled mode. |
| `Disabled` | `bool` | `false` | Disables the resting button and prevents entering edit mode. |
| `Placeholder` | `string?` | `"Click to edit..."` | Muted fallback text displayed when the current value is empty, and forwarded as the input placeholder. |
| `Value` | `string?` | `null` | Controlled committed text value. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked only when an edit is committed via `Enter`, submit, or blur. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto both the resting trigger and the inline input. |

## Related

- [Input](/arc/input): Always-visible single-line text field for structured forms.
- [Textarea](/arc/textarea): Multi-line text editor with row sizing, max length, and character count.
- [Form field](/arc/form-field): Wraps controls with a label, required/optional markers, reserved validation line, and live character count.
- [Field & frame](/arc/field): Shared layout wrapper and input shell with `Prefix` / `Suffix` slots.

## Source

- `src/AwA.Arc.Primitives/TextFields/InlineEdit.cs`
- NuGet package: `AwAUI.Arc`
