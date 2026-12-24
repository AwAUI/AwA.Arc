---
title: "Inline edit"
summary: "Click-to-edit text display that swaps into an inline input and commits on Enter or blur."
---

<Demo name="Rename in place" />

## When to use

`InlineEdit` — Click-to-edit text display that swaps into an inline input and commits on Enter or blur.

- Use when you need click-to-edit text display that swaps into an inline input and commits on Enter or blur.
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

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Click-to-edit text display that swaps into an inline input and commits on Enter or blur.
- Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.

## API reference

Public properties and callbacks on `InlineEdit`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | Prevents entering edit mode. |
| `Placeholder` | `string?` | `"Click to edit..."` | Fallback muted text displayed when empty. |
| `Value` | `string?` | `null` | Controlled committed text value. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked only when an edit is committed via Enter or blur. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.

## Source

- `src/AwA.Arc.Primitives/TextFields/InlineEdit.cs`
- NuGet package: `AwAUI.Arc`
