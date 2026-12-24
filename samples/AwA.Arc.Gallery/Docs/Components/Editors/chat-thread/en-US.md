---
title: "Chat thread"
summary: "Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer."
---

<Demo name="Preview" />

## When to use

`ChatThread` — Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.

- Use when you need conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Chat` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Chat
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `log`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Arc conversation thread: grouped messages by author and time window, day separators, outgoing/incoming bubbles, Markdown (with live incremental streaming via AppendToMessage / CompleteMessage) or PlainText rendering, reactions with emoji picker, delivery status & retry, read receipts, typing indicator, scroll pinning with unread jump pill, and integrated ChatComposer.

## API reference

Public properties and callbacks on `ChatThread`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | Controls the culture setting. |
| `CurrentUserId` | `string?` | `null` | Participant id aligned to the outgoing right side. |
| `GroupWindow` | `TimeSpan` | `TimeSpan` | Controls the group window setting. |
| `InlineStyle` | `string?` | `null` | Text value controlling the component's inline style content. |
| `IsAttachmentEnabled` | `bool` | `true` | Controls whether the component is in the attachment enabled state. |
| `IsComposerVisible` | `bool` | `true` | Renders the integrated bottom ChatComposer. |
| `Label` | `string` | `"Conversation"` | Visible label text rendered by the control. |
| `Labels` | `ChatThreadLabels` | `ChatThreadLabels` | Label and localization strings consumed by the component. |
| `MarkdownServices` | `MarkdownServices?` | `null` | Controls the markdown services setting. |
| `MessageFormat` | `ChatMessageFormat` | `ChatMessageFormat.Markdown` | Selects the message format mode or option. |
| `Placeholder` | `string?` | `"Message"` | Placeholder text displayed while the input value is empty. |
| `ShowStreamCaret` | `bool` | `true` | Shows or hides the breathing stream caret during active message streaming. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | Reveal effect & pacing unit applied to incremental AppendToMessage() replies. |
| `TimeZone` | `TimeZoneInfo?` | `null` | Controls the time zone setting. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | Collection or structured accepted file types data consumed by the component. |
| `Messages` | `IReadOnlyList<ChatMessage>?` | `null` | Observable or list collection of chat messages. |
| `Participants` | `IEnumerable<ChatParticipant>?` | `null` | Participant directory supplying author display names and avatars. |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | Collection or structured reactions data consumed by the component. |
| `ReadBy` | `IReadOnlyDictionary<string, string>?` | `null` | Collection or structured read by data consumed by the component. |
| `TypingParticipantIds` | `IEnumerable<string>?` | `null` | Collection or structured typing participant ids data consumed by the component. |
| `OnAttachmentClicked` | `Action<ChatAttachmentEventArgs>?` | `null` | Invoked when the attachment clicked event occurs; inspect the delegate signature for its event payload. |
| `OnReactionToggled` | `Action<ChatReactionToggledEventArgs>?` | `null` | Invoked when the reaction toggled event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<ChatThread>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetryRequested` | `Action<ChatRetryEventArgs>?` | `null` | Invoked when the retry requested event occurs; inspect the delegate signature for its event payload. |
| `OnSendRequested` | `Action<ChatSendEventArgs>?` | `null` | Raised when the user submits a message from the composer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Composer` | `ChatComposer?` | `not extracted` | Read-only composer state exposed by the component. |
| `IsPinned` | `bool` | `not extracted` | Read-only is pinned state exposed by the component. |
| `UnreadCount` | `int` | `not extracted` | Read-only unread count state exposed by the component. |

## Supporting types

### `ChatAttachment` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Kind` | `ChatAttachmentKind` | `—` | Structured data supplied by the consuming application. |
| `Url` | `string?` | `—` | Text data supplied by the consuming application. |
| `File` | `StorageFile?` | `—` | Structured data supplied by the consuming application. |
| `Size` | `long?` | `—` | Structured data supplied by the consuming application. |
| `Width` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Height` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Alt` | `string?` | `—` | Text data supplied by the consuming application. |

### `ChatAttachmentEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | Structured data supplied by the consuming application. |
| `Attachment` | `ChatAttachment` | `—` | Structured data supplied by the consuming application. |
| `Handled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `Placeholder` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsAttachmentEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `—` | Collection data supplied by the consuming application. |
| `Labels` | `ChatComposerLabels` | `—` | Structured data supplied by the consuming application. |
| `Class` | `string?` | `—` | Text data supplied by the consuming application. |
| `InlineStyle` | `string?` | `—` | Text data supplied by the consuming application. |
| `OnReady` | `Action<ChatComposer>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnTextChanged` | `Action<string>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnSent` | `Action<ChatSendEventArgs>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Files` | `IReadOnlyList<ChatComposerFile>` | `—` | Collection data supplied by the consuming application. |
| `HasFiles` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsReady` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposerFile` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `File` | `StorageFile` | `—` | Structured data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Size` | `long?` | `—` | Structured data supplied by the consuming application. |
| `IsImage` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `Attach` | `string` | `—` | Text data supplied by the consuming application. |
| `Attachments` | `string` | `—` | Text data supplied by the consuming application. |
| `RemoveFile` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `ChatDraft` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Files` | `IReadOnlyList<StorageFile>` | `—` | Collection data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<ChatAttachment>` | `—` | Collection data supplied by the consuming application. |

### `ChatMessage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `AuthorId` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `CreatedAt` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<ChatAttachment>?` | `—` | Collection data supplied by the consuming application. |
| `Reactions` | `IReadOnlyList<ChatReaction>?` | `—` | Collection data supplied by the consuming application. |
| `Status` | `ChatMessageStatus?` | `—` | Structured data supplied by the consuming application. |
| `Format` | `ChatMessageFormat?` | `—` | Structured data supplied by the consuming application. |

### `ChatMessageFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `PlainText` | `0` |  |
| `Markdown` | `1` |  |

### `ChatMessageStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sending` | `0` |  |
| `Sent` | `1` |  |
| `Delivered` | `2` |  |
| `Read` | `3` |  |
| `Failed` | `4` |  |

### `ChatParticipant` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `—` | Text data supplied by the consuming application. |

### `ChatReaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | Text data supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Mine` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ChatReactionToggledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | Structured data supplied by the consuming application. |
| `Emoji` | `string` | `—` | Text data supplied by the consuming application. |
| `Handled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source

- `src/AwA.Arc.Chat/ChatThread.cs`
- NuGet package: `AwAUI.Arc.Chat`
