---
title: "Mention input"
summary: "Multi-line composer with @people and #channel suggestion popovers and structured MentionValue."
---

<Demo name="Incident reply composer & structured Mentions" />

## When to use

`MentionInput` — Multi-line composer with @people and #channel suggestion popovers and structured MentionValue.

- Use when you need multi-line composer with @people and #channel suggestion popovers and structured MentionValue.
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

### Submit on Enter chat thread

Enable IsSubmitOnEnter = true to build an instant chat composer with Shift+Enter newlines.

<Demo name="Submit on Enter chat thread" />

### Disabled state

Lock threads while preserving prefilled mention tokens.

<Demo name="Disabled state" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Arc mention input: multi-line composer built on TokenTextEditor supporting `@` people and `#` channel mentions with live filtered suggestion popovers, keyboard navigation, and structured MentionValue output.
- **ARIA attributes**: `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## API reference

Public properties and callbacks on `MentionInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `MentionValue?` | `null` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables editing. |
| `IsSubmitOnEnter` | `bool` | `false` | Submits on Enter (Shift+Enter inserts newline). |
| `MaxLines` | `int` | `6` | Maximum lines before scrolling (default 6). |
| `MaxSuggestions` | `int` | `6` | Maximum number of suggestions listed in the popup (default 6). |
| `MinLines` | `int` | `2` | Minimum lines (default 2). |
| `Placeholder` | `string` | `"Write a message... type @ to mention or # for channels"` | Placeholder hint. |
| `Value` | `MentionValue?` | `null` | Controlled mention value (plain text + structured mention spans). |
| `Channels` | `IReadOnlyList<MentionChannel>` | `[]` | Channels suggested after typing #. |
| `People` | `IReadOnlyList<MentionPerson>` | `[]` | People suggested after typing @. |
| `OnMentionAdded` | `Action<Mention>?` | `null` | Callback invoked when a mention suggestion is inserted. |
| `OnSubmit` | `Action<MentionValue>?` | `null` | Callback invoked when Enter submits (when IsSubmitOnEnter is true). |
| `ValueChanged` | `Action<MentionValue>?` | `null` | Callback invoked whenever the text or mentions change. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `Mention` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `MentionKind` | `—` | Structured data supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

### `MentionChannel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |

### `MentionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Person` | `0` |  |
| `Channel` | `1` |  |

### `MentionPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string?` | `—` | Text data supplied by the consuming application. |

### `MentionValue` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Mentions` | `IReadOnlyList<Mention>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/MentionInput.cs`
- NuGet package: `AwAUI.Arc`
