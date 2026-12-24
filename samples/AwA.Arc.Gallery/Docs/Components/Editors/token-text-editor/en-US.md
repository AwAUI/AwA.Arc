---
title: "Token text editor"
summary: "Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal."
---

<Demo name="Command & variable token composer" />

## When to use

`TokenTextEditor` — Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

- Use when you need multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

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

### Read-only & disabled states

Render captured templates in ReadOnly mode or lock the editor during execution.

<Demo name="Read-only & disabled states" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Multi-line text editor that tracks structured Tokens (commands, variables, mentions) alongside plain Text, detects active trigger queries (Triggers), renders inline removable token pills, and supports atomic Backspace removal and Enter submission.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Performance**: Multi-line text editor that tracks structured Tokens (commands, variables, mentions) alongside plain Text, detects active trigger queries (Triggers), renders inline removable token pills, and supports atomic Backspace removal and Enter submission.

## API reference

Public properties and callbacks on `TokenTextEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultText` | `string` | `""` | Initial plain text when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables editing. |
| `EditorRef` | `Ref<Element>?` | `null` | Optional external ref for the inner textarea element. |
| `MaxLines` | `int` | `6` | Maximum visible rows (default 6). |
| `MinLines` | `int` | `2` | Minimum visible rows (default 2). |
| `Placeholder` | `string?` | `"Type a message..."` | Placeholder hint shown when empty. |
| `ReadOnly` | `bool` | `false` | Read-only mode. |
| `ShowTokenBar` | `bool` | `true` | Shows removable token pills synchronized with spans. |
| `SubmitOnEnter` | `bool` | `true` | When true, pressing Enter without Shift invokes OnSubmit. |
| `Text` | `string?` | `null` | Controlled plain text (including token text). |
| `DefaultTokens` | `IReadOnlyList<TokenSpan>?` | `null` | Initial token spans when uncontrolled. |
| `Tokens` | `IReadOnlyList<TokenSpan>?` | `null` | Controlled token spans inside Text. |
| `Triggers` | `IReadOnlyList<TokenTrigger>` | `[]` | Trigger symbols that emit live TokenTriggerState queries. |
| `OnEditorKeyDown` | `Action<KeyEvent>?` | `null` | Optional key-down interceptor called before editor handling (set `e.PreventDefault()` to consume). |
| `OnSubmit` | `Action<string, IReadOnlyList<TokenSpan>>?` | `null` | Callback invoked on submit with current text and tokens. |
| `TextChanged` | `Action<string>?` | `null` | Callback invoked when plain text changes. |
| `TokensChanged` | `Action<IReadOnlyList<TokenSpan>>?` | `null` | Callback invoked when the token span list changes. |
| `TriggerChanged` | `Action<TokenTriggerState>?` | `null` | Callback invoked whenever the active TokenTriggerState changes (null when no trigger is active). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TokenSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TokenTrigger` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Symbol` | `Char` | `—` | Numeric value supplied by the consuming application. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Position` | `TokenTriggerPosition` | `—` | Structured data supplied by the consuming application. |
| `AllowSpacesInQuery` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `MaxQuerySpaces` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TokenTriggerPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Anywhere` | `0` |  |
| `AfterWhitespaceOrLineStart` | `1` |  |
| `LineStart` | `2` |  |

### `TokenTriggerState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `TokenTrigger` | `—` | Structured data supplied by the consuming application. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Query` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- NuGet package: `AwAUI.Arc`
