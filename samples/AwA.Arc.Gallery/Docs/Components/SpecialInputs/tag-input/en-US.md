---
title: "Tag input"
summary: "Multi-value pill token editor with Enter/comma creation, paste splitting, duplicate protection, MaxTags limits, and Backspace removal."
---

<Demo name="Preview" />

## When to use

`TagInput` turns short typed strings into removable pill chips inside a single wrapping field. Users type a keyword, press `Enter` or type a comma `,` (or paste comma-separated segments), and watch the chip appear inline next to the editor; pressing `Backspace` on an empty draft removes the trailing chip, and clicking any chip's `×` button removes it individually.

- **Support ticket and CRM labels**: let agents type ad-hoc labels (`billing`, `export`, `p2`) that grow organically without maintaining a fixed enum.
- **Email recipients and domain allow-lists**: collect multiple addresses or allowed SSO domains in one wrapping row while deduplicating entries case-insensitively (`AllowDuplicates="false"`).
- **Knowledge-base keywords and search tags**: cap tag count with `MaxTags`—once the limit is reached, the inline text box hides cleanly while existing pills remain removable.

## When not to use

- **Choosing from a predefined catalog or role list**: use [Multi-select](/arc/multi-select) or [Combobox](/arc/combobox) so users pick valid records instead of risking typos.
- **Toggleable filter facets over a table or feed**: use [Chip group](/arc/chip-group) when the options are fixed filter toggles.
- **Single-value fields**: use [Input](/arc/input) for one name, email address, or URL.
- **Inline `@people` or `#channel` mentions inside sentences**: use [Mention input](/arc/mention-input) or [Token text editor](/arc/token-text-editor) when tokens live inside prose or commands.
- **Numeric amounts or quantities**: use [Money input](/arc/money-input) or [Number field](/arc/number-field) when values need numeric parsing and formatting.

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

### Declarative `.awaui`

```xml
@using AwA.Arc

<Field Label="Labels" Description="Press Enter or a comma to add a tag.">
    <TagInput Tags="@_tags.Value"
              TagsChanged="next => _tags.Value = next"
              Placeholder="Type tag and press Enter..."
              MaxTags="6" />
</Field>

@code {
    readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
}
```

### C# component

```csharp
using AwA.Arc;

var tags = new TagInput
{
    DefaultTags = ["billing", "export"],
    Placeholder = "Add label...",
    MaxTags = 8,
    AllowDuplicates = false,
    TagsChanged = next => Console.WriteLine($"Tags ({next.Count}): {string.Join(", ", next)}"),
};
```

### Anatomy

1. **Wrapping container** (`data-slot="arc-tag-input"`): rounded field shell (`min-h-[var(--arc-control-md)]`) that wraps pills and the inline input across rows and focuses the input when clicked.
2. **Tag pills** (`data-slot="arc-tag-pill"`): compact pill chips (`max-w-[180px] truncate`) rendering each string with an optional trailing `×` remove button when not `Disabled`.
3. **Inline draft editor** (`data-slot="arc-tag-input-control"`): borderless flex input (`min-w-[84px]`) showing `Placeholder` when `Tags` is empty, automatically hidden when `MaxTags` is reached or `Disabled` is `true`.

### Controlled vs. uncontrolled state & duplicate handling

Pass `Tags` + `TagsChanged` for controlled ownership (each add or removal passes a fresh `IReadOnlyList<string>`), or `DefaultTags` for self-managed state. `TryAppend` trims whitespace, skips empty strings, enforces `MaxTags`, and blocks case-insensitive duplicates unless `AllowDuplicates="true"`. Any non-whitespace draft remaining on blur is committed automatically.

### Composition and shell properties

`TagInput` supports `Class` for merging Tailwind/Arc utility classes onto the root container, `Ref` for exposing the mounted `Element`, and works cleanly inside `Field` or `FormItem` for labels, descriptions, and error messages.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Focus & pill interactions**: uses CSS `transition-[border-color,box-shadow]` on the wrapping container and `transition-colors` on each pill's remove button, keeping layout shifts smooth with zero animation timers.

## Accessibility and keyboard

- **ARIA attributes**: each pill's remove button carries `aria-label="Remove {tag}"` and `type="button"` with a visible focus ring (`focus-visible:ring-2`).
- **Field labeling**: wrap `TagInput` in a `Field` or `FormItem` (or apply a descriptive `Label`) so screen readers announce the purpose of the tag editor.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `,` | Trims and commits the current draft as a new pill (respecting `MaxTags` and `AllowDuplicates`). |
| `Backspace` (at empty draft) | Removes the last tag pill in the list. |
| `Enter` / `Space` (on remove button) | Removes that specific tag pill. |
| `Tab` / `Shift+Tab` | Moves focus across pill remove buttons and the inline text editor. |

## API reference

Public properties and callbacks on `TagInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowDuplicates` | `bool` | `false` | Allows case-insensitive duplicate tags when true. |
| `DefaultTags` | `IReadOnlyList<string>?` | `null` | Initial tag list when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables input, hides remove buttons, and dims the field. |
| `MaxTags` | `int?` | `null` | Optional maximum tag count; hides the inline input once reached. |
| `Placeholder` | `string?` | `"Add tag..."` | Placeholder text shown in the inline input when no tags are present. |
| `Tags` | `IReadOnlyList<string>?` | `null` | Controlled list of tag strings. |
| `TagsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked with the updated list whenever a tag is added or removed. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |

## Related

- [Multi-select](/arc/multi-select): Dropdown multi-picker when tags must come from a fixed catalog.
- [Chip group](/arc/chip-group): Selectable pill group for facet filters and fixed choices.
- [Mention input](/arc/mention-input): Rich inline `@person` and `#channel` composer inside prose.
- [Token text editor](/arc/token-text-editor): Trigger-driven command and variable token composer.
- [Input](/arc/input): Standard single-line text input for a single string value.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/TagInput.cs`
- NuGet package: `AwAUI.Arc`
