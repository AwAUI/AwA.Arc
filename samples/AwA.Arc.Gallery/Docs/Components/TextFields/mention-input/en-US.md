---
title: "Mention input"
summary: "Multi-line composer built on TokenTextEditor with @people and #channel suggestion popovers and structured MentionValue output."
---

<Demo name="Incident reply composer & structured Mentions" />

## When to use

`MentionInput` is a multi-line text composer built on [Token text editor](/arc/token-text-editor) for writing messages that reference people (`@`) and channels (`#`) as structured spans. Typing `@` or `#` at a word boundary opens a non-focus-stealing suggestion popover with live filtering and a gliding highlight, inserting `@Label` or `#Label` tokens while tracking exact character offsets inside `MentionValue`.

- **Incident and ticket reply composers**: let engineers write `"Thanks @Maya Chen, can @Jordan Lee check #releases?"` while persisting stable person/channel IDs (`Mention.Id`) for notifications and deep links.
- **Instant chat threads with Enter-to-send**: enable `IsSubmitOnEnter="true"` so pressing `Enter` submits the `MentionValue` when no suggestion popup is open, while `Shift+Enter` inserts a newline.
- **Task descriptions and review notes**: capture structured `@` assignments alongside plain text and serialize them cleanly with `MentionSerializer.Serialize(value)` into `@[Label](id)` / `#[Label](id)` markup.

## When not to use

- **Plain multi-line text without `@` or `#` references**: use [Textarea](/arc/textarea), which has no trigger detection or token bar.
- **Custom trigger symbols such as `/` commands or `$` variables**: use [Token text editor](/arc/token-text-editor) directly to configure arbitrary `TokenTrigger` definitions.
- **Standalone tags outside a sentence**: use [Tag input](/arc/tag-input) when values are discrete chips rather than inline prose references.
- **Picking a single record from a large directory**: use [Combobox](/arc/combobox) or [Select](/arc/select).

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

<MentionInput People="@_people"
              Channels="@_channels"
              Value="@_draft.Value"
              ValueChanged="v => _draft.Value = v"
              OnMentionAdded="m => Console.WriteLine(m.Id)"
              MinLines="2"
              MaxLines="6"
              Placeholder="Write a reply... type @ to mention or # for channels" />

@code {
    readonly IReadOnlyList<MentionPerson> _people =
    [
        new("u-maya", "Maya Chen", "Staff Engineer"),
        new("u-jordan", "Jordan Lee", "Incident Lead"),
    ];

    readonly IReadOnlyList<MentionChannel> _channels =
    [
        new("c-releases", "releases", "Production deploys & rollouts"),
    ];

    readonly State<MentionValue> _draft = new(MentionValue.Empty);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var draft = new State<MentionValue>(MentionValue.Empty);

new MentionInput
{
    People =
    [
        new("u-maya", "Maya Chen", "Staff Engineer"),
        new("u-jordan", "Jordan Lee", "Incident Lead"),
    ],
    Channels =
    [
        new("c-releases", "releases", "Production deploys & rollouts"),
    ],
    Value = draft.Value,
    ValueChanged = v => draft.Value = v,
    IsSubmitOnEnter = true,
    OnSubmit = val =>
    {
        string serialized = MentionSerializer.Serialize(val);
        draft.Value = MentionValue.Empty;
    },
};
```

### Submit on Enter chat thread

Set `IsSubmitOnEnter="true"` to send messages on `Enter` while keeping `Shift+Enter` for line breaks. When the suggestion popover is open, `Enter` and `Tab` accept the highlighted suggestion instead of submitting prematurely.

<Demo name="Submit on Enter chat thread" />

### Disabled state

Set `Disabled="true"` to lock a thread while keeping existing text and mention pills readable.

<Demo name="Disabled state" />

## Anatomy and states

### Anatomy

1. **Token text editor** (`arc-token-text-editor`): auto-grows between `MinLines` and `MaxLines` (`22px * visibleLines + 12px`) and tracks `TokenSpan` offsets across edits.
2. **Inline token bar** (`data-slot="arc-token-editor-tokens"`): renders active `@Person` (accent-subtle pill) and `#Channel` (muted surface pill) chips below the editor with quick remove buttons (`aria-label="Remove {Label}"`). Pressing `Backspace` at the end of a token removes the whole token atomically.
3. **Suggestion popover** (`data-slot="arc-mention-suggestions"`): anchored below the editor (`SideOffset = 6`, `rounded-[18px]`, `shadow-floating`) without stealing focus (`OnOpenAutoFocus` / `OnCloseAutoFocus` prevented).
4. **Suggestion rows** (`data-slot="arc-mention-suggestion-item"`): displays an initials avatar or `#` badge alongside `Name` and `Role` / `Description`, tracked by `ArcListHighlight`.
5. **Empty state**: shows `No people match "{query}"` or `No channels match "{query}"` when the active trigger matches zero entries.

### Trigger rules and serialization

- `@` triggers a `Person` query after whitespace or at line start and allows up to `1` space inside the query (e.g., `@maya chen`), whereas `#` triggers a `Channel` query with no spaces allowed.
- Accepting a suggestion inserts `@Label ` or `#Label ` (adding a trailing space when needed), updates `MentionValue`, fires `OnMentionAdded`, and returns focus to the editor.
- `MentionSerializer.Serialize(value)` converts structured mentions into `@[Label](Id)` and `#[Label](Id)` storage markup.

### Interaction states

- **Controlled / uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed editing.
- **Disabled** (`Disabled`): dims the editor (`opacity-50`), hides token remove buttons, and prevents suggestion popovers from opening.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- The suggestion popover opens with `animate-arc-menu-in`, and the active row highlight glides smoothly via `ArcListHighlight` (`MoveTo(..., isScrollable: true)`).
- Honors `ArcThemeManager.MotionLevel` through `ArcListHighlight` and popover transition tokens.

## Accessibility and keyboard

- Suggestion options render with `role="option"` and `aria-selected="true"` / `"false"` tracking the active row.
- Token remove buttons carry `aria-label="Remove {Label}"`.
- Focus stays inside the `<textarea>` when the popover opens or closes (`OnOpenAutoFocus` / `OnCloseAutoFocus` prevented) and after selecting a suggestion with pointer or keyboard.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `@` / `#` (after whitespace or line start) | Opens the people or channel suggestion popover. |
| `ArrowDown` / `ArrowUp` (popup open) | Moves the highlight to the next or previous suggestion, wrapping at both ends. |
| `Enter` / `Tab` (popup open) | Inserts the highlighted mention token, fires `OnMentionAdded`, and keeps focus in the editor. |
| `Escape` (popup open) | Dismisses the suggestion popover for the current trigger. |
| `Enter` (popup closed, `IsSubmitOnEnter = true`) | Submits the current `MentionValue` via `OnSubmit`. |
| `Shift+Enter` | Inserts a newline without submitting. |
| `Backspace` (immediately after token) | Atomically deletes the preceding mention token and its trailing space. |

## API reference

Public properties and callbacks on `MentionInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `MentionValue?` | `null` | Initial `MentionValue` when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables text editing, token removal, and suggestion popovers. |
| `IsSubmitOnEnter` | `bool` | `false` | When `true`, pressing `Enter` without `Shift` invokes `OnSubmit` unless suggestions are open. |
| `MaxLines` | `int` | `6` | Maximum visible lines before vertical scrolling begins. |
| `MaxSuggestions` | `int` | `6` | Maximum number of matching people or channels rendered in the popover. |
| `MinLines` | `int` | `2` | Minimum visible lines determining initial height. |
| `Placeholder` | `string` | `"Write a message... type @ to mention or # for channels"` | Hint text displayed when empty. |
| `Value` | `MentionValue?` | `null` | Controlled `MentionValue` combining plain text and `Mention` spans. |
| `Channels` | `IReadOnlyList<MentionChannel>` | `[]` | Channel candidates offered after typing `#`. |
| `People` | `IReadOnlyList<MentionPerson>` | `[]` | Person candidates offered after typing `@`. |
| `OnMentionAdded` | `Action<Mention>?` | `null` | Callback invoked when a suggestion is accepted and inserted. |
| `OnSubmit` | `Action<MentionValue>?` | `null` | Callback invoked when `Enter` submits (with `IsSubmitOnEnter = true`). |
| `ValueChanged` | `Action<MentionValue>?` | `null` | Callback invoked whenever text or mentions change. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer `TokenTextEditor` container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the outer container element. |

## Supporting types

### `Mention` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `MentionKind` | `—` | Whether the mention targets a `Person` (`@`) or `Channel` (`#`). |
| `Id` | `string` | `—` | Stable identifier of the referenced person or channel. |
| `Label` | `string` | `—` | Display text rendered after `@` or `#`. |
| `Start` | `int` | `—` | Inclusive character offset of the trigger symbol inside `MentionValue.Text`. |
| `End` | `int` | `—` | Exclusive character offset immediately after `Label`. |
| `Text` | `string` | `—` | Computed token text (`@Label` or `#Label`). |

### `MentionChannel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable channel identifier stored in `Mention.Id`. |
| `Name` | `string` | `—` | Channel slug displayed after `#` and matched against the query. |
| `Description` | `string?` | `null` | Optional secondary description shown below the channel name and searchable. |

### `MentionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Person` | `0` | Person mention triggered by `@`. |
| `Channel` | `1` | Channel mention triggered by `#`. |

### `MentionPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable person identifier stored in `Mention.Id`. |
| `Name` | `string` | `—` | Display name shown in the suggestion list, initials badge, and `@Label` token. |
| `Role` | `string?` | `null` | Optional team or job role displayed below the name and searchable. |

### `MentionValue` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | Plain text string containing inline `@Label` and `#Label` tokens. |
| `Mentions` | `IReadOnlyList<Mention>` | `[]` | Sorted read-only list of structured `Mention` spans within `Text`. |

## Related

- [Token text editor](/arc/token-text-editor): Underlying multi-line token editor supporting custom `TokenTrigger` definitions.
- [Textarea](/arc/textarea): Plain multi-line text field without mention triggers or token tracking.
- [Tag input](/arc/tag-input): Discrete chip list input for tags, emails, or keywords outside prose.
- [Comment thread](/arc/comment-thread): Full threaded comment display and reply experience.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/MentionInput.cs`
- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- NuGet package: `AwAUI.Arc`
