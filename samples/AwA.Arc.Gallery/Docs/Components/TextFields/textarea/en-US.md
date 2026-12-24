---
title: "Textarea"
summary: "Multi-line text editor with row-based minimum height, optional MaxLength clamping, live tabular counter, and validation states."
---

<Demo name="Preview" />

## When to use

`Textarea` is the standard multi-line plain-text input for notes, comments, descriptions, and longer prose. It wraps a native `AwAUI.UI.TextArea` with Arc's `border-border-strong` chrome, computes its initial `min-height` from `Rows` (`Rows * 22 + 20` px), optionally enforces a hard `MaxLength` cap on input, and renders a tabular right-aligned character counter (`ShowCount="true"`) that turns `text-danger` when reaching the limit.

- **Support ticket replies and internal notes**: capture multi-sentence replies, refund justifications, or incident summaries with comfortable vertical breathing room (`Rows="4"` or higher).
- **Bio, release notes, and catalog descriptions**: enforce strict `MaxLength` bounds alongside `ShowCount="true"` so writers see `"142 / 200"` live as they type.
- **Read-only or archived multi-line records**: display immutable changelog notes or audit comments with `ReadOnly="true"` or `Disabled="true"`.

## When not to use

- **Single-line inputs like names, emails, or URLs**: use [Input](/arc/input), which avoids unintended line breaks and supports `Leading`/`Trailing` slots.
- **Soft character limits that warn without truncating pasted text**: wrap a native `AwAUI.UI.TextArea` inside [Form field](/arc/form-field), which flags overflow visually without cutting off input.
- **Messages with `@people` and `#channel` autocomplete tokens**: use [Mention input](/arc/mention-input) or [Token text editor](/arc/token-text-editor).
- **Formatted text with headings, lists, links, or rendered Markdown**: use [Rich text editor](/arc/rich-text-editor) or [Markdown](/arc/markdown).
- **Click-to-edit headings or short inline labels**: use [Inline edit](/arc/inline-edit).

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

<FormItem Label="Release notes" For="release-notes" Required="true">
    <Textarea Id="release-notes"
              Value="@_notes.Value"
              ValueChanged="v => _notes.Value = v"
              Placeholder="Write release notes..."
              Rows="4"
              MaxLength="200"
              ShowCount="true" />
</FormItem>

@code {
    readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var notes = new State<string>("");

new Textarea
{
    Id = "release-notes",
    Value = notes.Value,
    ValueChanged = v => notes.Value = v,
    Placeholder = "Write release notes...",
    Rows = 4,
    MaxLength = 200,
    ShowCount = true,
};
```

### States

Use `Invalid="true"` to apply danger border styling (`border-danger`) alongside `aria-invalid="true"`, `ReadOnly="true"` for selectable non-editable notes, and `Disabled="true"` to dim opacity (`opacity-60`) and lock interaction.

<Demo name="States" />

## Anatomy and states

### Anatomy

1. **Textarea editor** (`data-slot="arc-textarea"`, `role="textbox"`): renders `AwAUI.UI.TextArea` with `rounded-control border border-border-strong bg-surface p-3 text-sm`, `rows="{Rows}"`, and `min-height: {Rows * 22 + 20}px`.
2. **Wrapper container** (`data-slot="arc-textarea-wrapper"`): when `ShowCount="true"`, wraps the editor and counter in a `flex w-full flex-col gap-1.5` container and merges `Class` onto the wrapper; when `ShowCount="false"`, `Class` merges directly onto the editor.
3. **Tabular counter** (`data-slot="arc-textarea-count"`): rendered below the editor when `ShowCount="true"`, formatted as `"{count} / {MaxLength}"` (or `"{count}"` when `MaxLength` is `null`), shifting from `text-muted` to `text-danger` once `count >= MaxLength`.

### Interaction states

- **Hard `MaxLength` clamping**: when `MaxLength` is set (`>= 0`), `Textarea` sets the `maxlength` attribute and clamps `e.Value` to `MaxLength` inside `OnInput`, calling `Invalidate()` if truncated.
- **Controlled / uncontrolled** (`Value` vs. internal `ControllableState<string>`): pass `Value` + `ValueChanged` for external state ownership, or omit `Value` for self-managed state.
- **Invalid / ReadOnly / Disabled**: `Invalid` adds `data-invalid="true"`, `aria-invalid="true"`, and danger border tokens; `ReadOnly` allows focus and copying; `Disabled` sets `pointer-events-none bg-surface-muted opacity-60`.

### Content guidelines and best practices

- Pair `Textarea` with a visible label via [Form & item](/arc/form) (`FormItem`), [Form field](/arc/form-field), or [Field & frame](/arc/field) rather than relying solely on `Placeholder`.
- Normalize `\r\n` vs. `\n` line endings in your persistence or comparison layer if values come from mixed desktop platforms.
- Choose `Rows` to fit typical input length (e.g., `Rows="3"` for brief remarks, `Rows="6"` for detailed incident summaries).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Transitions `border-color` and `background-color` smoothly across rest, hover, `focus-visible`, and invalid states without shifting surrounding form layout.

## Accessibility and keyboard

- Sets `role="textbox"`, `aria-invalid="true"` when `Invalid="true"`, and `maxlength` when `MaxLength` is configured.
- Pair `Id` with `FormItem.For` / `Field.For` (or pass `aria-label` / `aria-describedby` via `Rest`) so screen readers announce the field's label and any validation alert.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the next or previous control (skipped when `Disabled` is `true`). |
| `Enter` | Inserts a newline inside the multi-line editor. |
| Navigation & clipboard keys | Standard multi-line caret movement (`Up`/`Down`/`Home`/`End`), selection, undo/redo, and clipboard shortcuts. |

## API reference

Public properties and callbacks on `Textarea`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables text input, applies `opacity-60`, and blocks pointer interaction. |
| `Id` | `string?` | `null` | Element ID applied to the inner `<textarea>` for `<label for="...">` pairing. |
| `Invalid` | `bool` | `false` | Applies danger border styling (`border-danger`) and sets `aria-invalid="true"`. |
| `MaxLength` | `int?` | `null` | Optional maximum character count enforced on input and shown in `ShowCount`. |
| `Placeholder` | `string?` | `null` | Muted hint text shown while the editor is empty. |
| `ReadOnly` | `bool` | `false` | Prevents edits while keeping focus, selection, and copying active. |
| `Rows` | `int` | `4` | Minimum visible row count used to compute `min-height` (`Rows * 22 + 20` px; minimum 1). |
| `ShowCount` | `bool` | `false` | Renders a live tabular character counter (`"n / MaxLength"` or `"n"`) below the editor. |
| `Value` | `string?` | `null` | Controlled multi-line text value. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked on input edits with the clamped string value. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the wrapper (when `ShowCount` is `true`) or editor. |
| `Ref` | `Ref<Element>?` | `null` | Element reference forwarded to the inner `AwAUI.UI.TextArea` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes merged onto the inner `AwAUI.UI.TextArea` element. |

## Related

- [Input](/arc/input): Single-line text field with `Outline`/`Ghost` variants and `Leading`/`Trailing` slots.
- [Form field](/arc/form-field): Single-field wrapper with reserved validation message swaps and soft `MaxLength` overflow warnings.
- [Mention input](/arc/mention-input): Multi-line composer with `@people` and `#channel` autocomplete tokens.
- [Rich text editor](/arc/rich-text-editor): Formatted multi-line editor supporting headings, lists, and inline styling.

## Source

- `src/AwA.Arc.Primitives/TextFields/Textarea.cs`
- NuGet package: `AwAUI.Arc`
