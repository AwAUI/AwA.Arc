---
title: "Token text editor"
summary: "Multi-line text editor tracking structured TokenSpans alongside plain text, with live trigger query detection, removable token pills, atomic Backspace removal, and Enter submission."
---

<Demo name="Command & variable token composer" />

## When to use

`TokenTextEditor` is a multi-line composer that tracks structured `TokenSpan` ranges (such as `/command`, `@mention`, `#channel`, or `$variable`) alongside plain `Text`. It automatically reconciles token offsets when surrounding text changes, dissolves a token cleanly if edited in the middle, detects active `Triggers` as the user types (`TriggerChanged`), renders synchronized removable token pills (`ShowTokenBar`), and supports atomic `Backspace` removal and `Enter` submission.

- **AI prompt composers with `/` commands and `$` or `@` references**: detect active trigger queries with `TokenTrigger` (`LineStart`, `AfterWhitespaceOrLineStart`, or `Anywhere`) and insert chosen tokens cleanly using `TokenTextEditor.ApplyInsertToken(...)`.
- **Alert rule and template builders**: combine natural language with structured variables (such as `Notify @oncall when $LATENCY > 250ms`) so downstream handlers receive both the serialized `Text` string and typed `IReadOnlyList<TokenSpan>` metadata.
- **Custom mention or reference inputs**: build domain-specific suggestion popovers around `TriggerChanged` when you need custom token kinds beyond people and channels.

## When not to use

- **Built-in `@people` and `#channels` mention autocomplete out of the box**: use [Mention input](/arc/mention-input).
- **Plain multi-line text with no structured tokens**: use [Textarea](/arc/textarea).
- **A discrete list of tags with no surrounding prose**: use [Tag input](/arc/tag-input).
- **Excel-style mathematical expressions with live evaluation**: use [Formula editor](/arc/formula-editor).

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

<TokenTextEditor Text="@_text.Value"
                 TextChanged="@(next => _text.Value = next)"
                 Tokens="@_tokens.Value"
                 TokensChanged="@(next => _tokens.Value = next)"
                 Triggers="@_triggers"
                 TriggerChanged="@OnTriggerChanged"
                 Placeholder="Type / for a command or $ for a variable..."
                 MinLines="2"
                 MaxLines="6"
                 OnSubmit="@HandleSubmit" />
```

### Imperative C# usage with trigger insertion

```csharp
using AwA.Arc;

TokenTriggerState? activeTrigger = null;
string text = "";
IReadOnlyList<TokenSpan> tokens = [];

var editor = new TokenTextEditor
{
    Triggers =
    [
        new TokenTrigger('/', "Command", TokenTriggerPosition.LineStart),
        new TokenTrigger('$', "Variable", TokenTriggerPosition.AfterWhitespaceOrLineStart),
    ],
    TriggerChanged = state => activeTrigger = state,
    OnSubmit = (submittedText, submittedTokens) => Execute(submittedText, submittedTokens),
};

// When the user picks a suggestion for activeTrigger:
if (activeTrigger is not null)
{
    (text, tokens) = TokenTextEditor.ApplyInsertToken(
        text, tokens, activeTrigger, id: "build", label: "build");
}
```

### Read-only & disabled states

Set `ReadOnly = true` to display captured templates with non-removable token pills, or `Disabled = true` to lock the editor while a command is running.

<Demo name="Read-only & disabled states" />

### Anatomy and behavior

1. **Multi-line input** (`UITextArea`, `Role.TextBox`): auto-sizes between `MinLines` (default `2`) and `MaxLines` (default `6`) rows at `22 px` line height, preserving native caret, IME, clipboard, and selection behavior.
2. **Token bar** (`ShowTokenBar = true`): renders a wrap-friendly strip of `arc-token-pill` badges below the editor synchronized with `Tokens` (highlighting `"Channel"` tokens in neutral surface styling and other kinds in `--arc-accent-subtle`), each with an accessible `"Remove {tok.Label}"` button when editable.
3. **Trigger detection** (`DetectTrigger`): scans backward from the caret on the current line, ignoring characters inside existing tokens, and raises `TriggerChanged` with a `TokenTriggerState` (or `null` when closed).
4. **Atomic removal and offset reconciliation**: pressing `Backspace` when the text ends immediately at a token's `End` boundary deletes the entire token (and trailing space) atomically; edits elsewhere shift downstream `TokenSpan` offsets or dissolve a partially edited token into plain text.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Focus border and disabled opacity transitions follow standard Arc theme transitions; token pills appear and dismiss immediately without distracting motion.

## Accessibility and keyboard

- **Semantic roles**: `textbox` on the inner multi-line input.
- **ARIA attributes**: `aria-label` (on each pill's `"Remove {Label}"` button; supply `aria-label` on the root via `Rest` when there is no visible `<Field>` label).
- Use `OnEditorKeyDown` (and call `e.PreventDefault()`) when hosting a suggestion popover so `ArrowUp`, `ArrowDown`, `Enter`, or `Escape` can navigate your popover before reaching the editor.

### Keyboard interaction

| Key | Action |
| --- | --- |
| Typing a configured `TokenTrigger.Symbol` | Activates a live `TokenTriggerState` via `TriggerChanged` when `Position` rules match. |
| `Backspace` (at token boundary) | Atomically removes the trailing `TokenSpan` and its trailing space. |
| `Enter` | Invokes `OnSubmit` with `(Text, Tokens)` when `SubmitOnEnter` is true (without `Shift`). |
| `Shift+Enter` | Inserts a newline without submitting. |

## API reference

Public properties and callbacks on `TokenTextEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultText` | `string` | `""` | Initial plain text used in uncontrolled mode. |
| `Disabled` | `bool` | `false` | Disables typing, pill removal, and submission while dimming the surface. |
| `EditorRef` | `Ref<Element>?` | `null` | Optional external ref attached to the inner textarea element. |
| `MaxLines` | `int` | `6` | Maximum visible row height before scrolling. |
| `MinLines` | `int` | `2` | Minimum visible row height (`>= 1`). |
| `Placeholder` | `string?` | `"Type a message..."` | Placeholder hint displayed when the editor is empty. |
| `ReadOnly` | `bool` | `false` | Keeps text selectable and visible while blocking edits and hiding pill remove buttons. |
| `ShowTokenBar` | `bool` | `true` | Shows removable token pills beneath the textarea synchronized with `Tokens`. |
| `SubmitOnEnter` | `bool` | `true` | When true, pressing `Enter` without `Shift` invokes `OnSubmit`. |
| `Text` | `string?` | `null` | Controlled plain text (including embedded token text). |
| `DefaultTokens` | `IReadOnlyList<TokenSpan>?` | `null` | Initial `TokenSpan` list used in uncontrolled mode. |
| `Tokens` | `IReadOnlyList<TokenSpan>?` | `null` | Controlled `TokenSpan` list synchronized with `Text`. |
| `Triggers` | `IReadOnlyList<TokenTrigger>` | `[]` | Trigger definitions scanned while typing to emit `TokenTriggerState` queries. |
| `OnEditorKeyDown` | `Action<KeyEvent>?` | `null` | Key-down interceptor invoked before built-in editor handling (`e.PreventDefault()` consumes the key). |
| `OnSubmit` | `Action<string, IReadOnlyList<TokenSpan>>?` | `null` | Invoked on submit with current `(text, tokens)`. |
| `TextChanged` | `Action<string>?` | `null` | Invoked whenever the plain text changes. |
| `TokensChanged` | `Action<IReadOnlyList<TokenSpan>>?` | `null` | Invoked whenever the `TokenSpan` list changes. |
| `TriggerChanged` | `Action<TokenTriggerState?>?` | `null` | Invoked when the active `TokenTriggerState` changes (or `null` when dismissed). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TokenSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Semantic token category (e.g. `"Command"`, `"Variable"`, `"Channel"`). |
| `Id` | `string` | `—` | Stable identifier backing the token for serialization or lookup. |
| `Label` | `string` | `—` | Display text rendered inside the text and token pill (excluding trigger symbol). |
| `Start` | `int` | `—` | Zero-based inclusive start character offset in `Text`. |
| `End` | `int` | `—` | Exclusive end character offset in `Text`. |
| `Length` | `int` | `—` | Computed character span length (`End - Start`). |

### `TokenTrigger` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Symbol` | `char` | `—` | Trigger character that starts a query (such as `'/'`, `'@'`, or `'$'`). |
| `Kind` | `string` | `—` | Token `Kind` assigned when inserting from this trigger. |
| `Position` | `TokenTriggerPosition` | `AfterWhitespaceOrLineStart` | Rule constraining where `Symbol` may open a query. |
| `AllowSpacesInQuery` | `bool` | `false` | Allows spaces inside the query up to `MaxQuerySpaces`. |
| `MaxQuerySpaces` | `int` | `1` | Maximum spaces permitted inside a query when `AllowSpacesInQuery` is true. |
| `IsEnabled` | `bool` | `true` | Enables or disables matching for this trigger definition. |

### `TokenTriggerPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Anywhere` | `0` | Matches the trigger symbol regardless of the preceding character. |
| `AfterWhitespaceOrLineStart` | `1` | Matches at offset `0`, right after a newline, or after whitespace. |
| `LineStart` | `2` | Matches only at the first character of the text or immediately after a newline. |

### `TokenTriggerState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `TokenTrigger` | `—` | The `TokenTrigger` definition that matched. |
| `Start` | `int` | `—` | Zero-based character index of the trigger symbol in `Text`. |
| `End` | `int` | `—` | Caret character index marking the end of the active query. |
| `Query` | `string` | `—` | Substring typed after the trigger symbol (`Text[Start+1..End]`). |

## Related

- [Mention input](/arc/mention-input): Ready-made `@people` and `#channels` composer with built-in suggestion menu.
- [Textarea](/arc/textarea): Plain multi-line text input without token tracking.
- [Tag input](/arc/tag-input): Discrete multi-value chip input without prose text.
- [Formula editor](/arc/formula-editor): Expression editor with variable/function picker and live evaluation.
- [AI composer](/arc/ai-composer): Full AI prompt composer with attachments, tool selectors, and model picker.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- NuGet package: `AwAUI.Arc`
