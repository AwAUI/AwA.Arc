---
title: "Tag input"
summary: "Multi-value pill token editor with Enter/comma creation and Backspace removal."
---

<Demo name="Preview" />

## When to use

`TagInput` — Multi-value pill token editor with Enter/comma creation and Backspace removal.

- Use when you need multi-value pill token editor with Enter/comma creation and Backspace removal.
- **Typed domain values**: capture currency amounts, international phone numbers, tags, quantities, and keyboard shortcuts with built-in formatting.
- **Precision adjustments**: let power users scrub values smoothly or step numeric ranges with keyboard arrows.
- **Touch and kiosk entry**: accept structured text and numbers cleanly when no hardware keyboard is available.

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

<TagInput Tags="@_tags.Value"
          TagsChanged="next => _tags.Value = next"
          Placeholder="Type tag and press Enter..."
          MaxTags="6" />

@code {
    readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
}
```

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |

## API reference

Public properties and callbacks on `TagInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowDuplicates` | `bool` | `false` | Allows case-insensitive duplicate tags when true. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `MaxTags` | `int?` | `null` | Optional maximum tag count; hides the inline input when reached. |
| `Placeholder` | `string?` | `"Add tag..."` | Placeholder text shown when no tags are present. |
| `DefaultTags` | `IReadOnlyList<string>?` | `null` | Initial tags when uncontrolled. |
| `Tags` | `IReadOnlyList<string>?` | `null` | Controlled list of tag strings. |
| `TagsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked whenever a tag is added or removed. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/TagInput.cs`
- NuGet package: `AwAUI.Arc`
