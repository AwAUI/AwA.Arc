---
title: "Chat thread"
summary: "Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions, read receipts, typing indicators, and integrated composer."
---

<Demo name="Preview" />

## When to use

`ChatThread` is a full conversational surface for support widgets, AI assistants, CRM account threads, and team rooms. It renders outgoing bubbles aligned to the right for `CurrentUserId` and incoming bubbles on the left with author names and avatars, groups consecutive messages within `GroupWindow`, inserts localized day separators, streams Markdown chunks incrementally via `AppendToMessage` / `CompleteMessage`, and manages scroll pinning, unread jump pills, reactions, read receipts, typing indicators, and an integrated `ChatComposer`.

- **Customer support and billing consoles**: display an agent and customer thread with file attachments, delivery/read states, and retry actions on failed outgoing messages.
- **AI assistant chat interfaces**: stream token-by-token Markdown replies with `AppendToMessage` and `CompleteMessage`, paced by `StreamReveal` (`Fade`, `SoftEdge`, `Decode`, `PixelTrail`, `BlurIn`, or `Rise`) and `ShowStreamCaret`, without re-parsing completed blocks.
- **Team incident or project rooms**: group consecutive messages from the same participant within `GroupWindow` (default 5 minutes), render image grids and file attachment rows, and let teammates toggle emoji reactions.
- **Read-receipt and live-presence feeds**: bind `ReadBy` and `TypingParticipantIds` so participant read-head avatars and animated typing bubbles update reactively.

## When not to use

- **Nested review discussions anchored to a document or clause**: use [Comment thread](/arc/comment-thread), which supports nested reply trees and resolution state.
- **Chronological audit or deployment event logs without a composer**: use [Timeline](/arc/timeline).
- **Multi-line note input with `@` or `/` trigger pills**: use [Token text editor](/arc/token-text-editor) or [Mention input](/arc/mention-input).
- **Rendering a single Markdown document or article**: use [Markdown](/arc/markdown).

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc
@using StreamMark.AwAUI.Rendering
@using StreamMark.Core.Pacing

<div class="h-[420px] w-full rounded-panel border border-border overflow-hidden">
    <ChatThread Label="Support conversation"
                Participants="@_participants"
                CurrentUserId="me"
                Messages="@_messages"
                ReadBy="@_readBy"
                TypingParticipantIds="@_typingIds"
                StreamReveal="@StreamRevealOptions.SoftEdge(charsPerSecond: 110)"
                OnSendRequested="@HandleSend" />
</div>
```

### Imperative C# usage with incremental streaming

```csharp
using System.Collections.ObjectModel;
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var participants = new ChatParticipant[]
{
    new("ai", "AwA Assistant"),
    new("me", "Alex Kim"),
};

var messages = new ObservableCollection<ChatMessage>
{
    new() { Id = "m1", AuthorId = "ai", Text = "How can I help?", CreatedAt = DateTimeOffset.Now },
};

ChatThread? threadRef = null;

var thread = new ChatThread
{
    Label = "Assistant thread",
    Participants = participants,
    CurrentUserId = "me",
    Messages = messages,
    StreamReveal = StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word),
    OnReady = t => threadRef = t,
    OnSendRequested = e =>
    {
        var replyId = $"ai-{Guid.NewGuid():N}";
        messages.Add(new ChatMessage { Id = replyId, AuthorId = "ai", CreatedAt = DateTimeOffset.Now });
        threadRef?.AppendToMessage(replyId, "Streaming **Markdown** reply...");
        threadRef?.CompleteMessage(replyId);
    },
};
```

### Anatomy and features

1. **Scrolling message log**: pins automatically to the newest message while `IsPinned` is true; scrolling up increments `UnreadCount` for incoming messages and surfaces a jump pill (`ScrollToBottom()`).
2. **Day separators**: localized date dividers formatted using `Culture` and `TimeZone`.
3. **Author grouping**: consecutive messages by the same `AuthorId` within `GroupWindow` share a header and compact vertical spacing.
4. **Message bubbles**: support `ChatMessageFormat.Markdown` (with StreamMark syntax highlighting and single-newline line breaks via `DefaultMarkdownServices`) or `PlainText`, plus image and file `ChatAttachment` rows.
5. **Reactions, receipts, and typing row**: clickable `Reactions` chips with an emoji picker, `ReadBy` participant avatars, delivery status labels (`Sending`, `Sent`, `Delivered`, `Read`, `Failed`), retry action (`OnRetryRequested`), and a typing indicator bubble for `TypingParticipantIds`.
6. **Integrated composer** (`IsComposerVisible`): embeds a `ChatComposer` with `Placeholder`, optional file attachment tray (`IsAttachmentEnabled`, `AcceptedFileTypes`), and `OnSendRequested`.

### Composition and shell properties

`ChatThread` supports `Class` for Tailwind/Arc container classes and `InlineStyle` for inline style overrides (for example fixed viewport height). Expose `Composer`, `IsPinned`, and `UnreadCount` at runtime or call `FocusComposer()` and `ScrollToBottom()` via `OnReady`.

### Design tokens

Tokens referenced by `ChatThread` and its message bubbles:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Streaming message chunks paced via `AppendToMessage` / `CompleteMessage` adapt `StreamReveal` automatically to `ArcThemeManager.MotionLevel`: **Full** plays the configured reveal effect (`Fade`, `SoftEdge`, `Decode`, `PixelTrail`, `BlurIn`, or `Rise`), **Reduced** falls back to a 140 ms fade, and **Off** renders chunks immediately with `StreamRevealOptions.None`.
- Typing indicator animations and jump-pill transitions respect the active theme motion level.

## Accessibility and keyboard

- **Semantic roles**: `log` (for the live message feed).
- **ARIA attributes**: `aria-label` (sourced from `Label` on the thread and `Labels` on buttons).
- Provide a descriptive `Label` (such as `"Support conversation"`) so screen readers announce the thread context rather than a generic `"Conversation"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` (in composer) | Sends the current draft via `OnSendRequested` when text or attachments are present. |
| `Shift+Enter` (in composer) | Inserts a newline without sending. |
| `Tab` / `Shift+Tab` | Moves focus between message actions (add reaction, retry, attachments) and the composer controls. |
| `Escape` (in reaction picker) | Dismisses the open reaction emoji picker. |

## API reference

Public properties and callbacks on `ChatThread`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | Culture used to format timestamps and day separators. |
| `CurrentUserId` | `string?` | `null` | Participant ID aligned to the outgoing right side. |
| `GroupWindow` | `TimeSpan` | `5 minutes` | Maximum time gap for grouping consecutive messages by the same author. |
| `InlineStyle` | `string?` | `null` | Optional inline CSS style applied to the thread container. |
| `IsAttachmentEnabled` | `bool` | `true` | Enables attaching files inside the integrated `ChatComposer`. |
| `IsComposerVisible` | `bool` | `true` | Renders the integrated bottom `ChatComposer`. |
| `Label` | `string` | `"Conversation"` | Accessible label for the message log region. |
| `Labels` | `ChatThreadLabels` | `Localized defaults` | Localization strings for status labels, jump pill, and composer actions. |
| `MarkdownServices` | `MarkdownServices?` | `null` | Custom StreamMark services; defaults to `ChatThread.DefaultMarkdownServices`. |
| `MessageFormat` | `ChatMessageFormat` | `ChatMessageFormat.Markdown` | Default rendering format for messages without an explicit `Format`. |
| `Placeholder` | `string?` | `"Message"` | Placeholder text shown in the composer input when empty. |
| `ShowStreamCaret` | `bool` | `true` | Shows or hides the breathing stream caret during active message streaming. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | Reveal effect and pacing unit applied to `AppendToMessage` streams. |
| `TimeZone` | `TimeZoneInfo?` | `null` | Time zone used to format message timestamps and day boundaries. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | Optional file type filter passed to the composer attachment picker. |
| `Messages` | `IReadOnlyList<ChatMessage>?` | `null` | Controlled or observable message collection; uses internal list when null. |
| `Participants` | `IEnumerable<ChatParticipant>?` | `null` | Participant directory supplying author display names and avatars. |
| `Reactions` | `IReadOnlyList<string>` | `6 default emoji` | Quick-reaction emoji choices shown in the reaction picker. |
| `ReadBy` | `IReadOnlyDictionary<string, string>?` | `null` | Maps participant IDs to the ID of the last message they read. |
| `TypingParticipantIds` | `IEnumerable<string>?` | `null` | Participant IDs currently shown in the typing indicator bubble. |
| `OnAttachmentClicked` | `Action<ChatAttachmentEventArgs>?` | `null` | Invoked when a user clicks an image or file attachment. |
| `OnReactionToggled` | `Action<ChatReactionToggledEventArgs>?` | `null` | Invoked when a reaction chip or picker emoji is toggled. |
| `OnReady` | `Action<ChatThread>?` | `null` | Invoked when the thread mounts with the component instance. |
| `OnRetryRequested` | `Action<ChatRetryEventArgs>?` | `null` | Invoked when the user clicks Retry on a failed outgoing message. |
| `OnSendRequested` | `Action<ChatSendEventArgs>?` | `null` | Raised when the user submits a draft from the composer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Composer` | `ChatComposer?` | `read-only` | Reference to the integrated `ChatComposer` instance when visible. |
| `IsPinned` | `bool` | `read-only` | True when the scroll viewport is pinned to the latest message. |
| `UnreadCount` | `int` | `read-only` | Count of new messages received while scrolled up. |

## Supporting types

### `ChatAttachment` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the attachment. |
| `Name` | `string` | `—` | Display file name shown on file rows or accessibility labels. |
| `Kind` | `ChatAttachmentKind` | `—` | Attachment kind (`Image` or `File`). |
| `Url` | `string?` | `null` | Optional URL for image rendering or link opening. |
| `File` | `StorageFile?` | `null` | Optional local `StorageFile` reference attached from the picker. |
| `Size` | `long?` | `null` | Optional byte size displayed on file attachment rows. |
| `Width` | `double?` | `null` | Optional intrinsic image width for layout sizing. |
| `Height` | `double?` | `null` | Optional intrinsic image height for layout sizing. |
| `Alt` | `string?` | `null` | Alternative text description for image attachments. |

### `ChatAttachmentEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | Parent message containing the clicked attachment. |
| `Attachment` | `ChatAttachment` | `—` | The attachment that was clicked. |
| `Handled` | `bool` | `false` | Set to `true` to suppress the thread's default open action. |

### `ChatComposer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | Current composer draft text. |
| `Placeholder` | `string?` | `"Message"` | Placeholder hint displayed in the input box. |
| `IsEnabled` | `bool` | `true` | Enables or disables typing and sending in the composer. |
| `IsAttachmentEnabled` | `bool` | `true` | Shows the attach button and accepts dropped/pasted files. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | Optional file filter passed to the file picker. |
| `Labels` | `ChatComposerLabels` | `—` | Localization labels for Send, Attach, and file removal actions. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the composer root. |
| `InlineStyle` | `string?` | `null` | Optional inline CSS style for the composer root. |
| `OnReady` | `Action<ChatComposer>?` | `null` | Invoked when the composer mounts. |
| `OnTextChanged` | `Action<string>?` | `null` | Invoked whenever the composer draft text changes. |
| `OnSent` | `Action<ChatSendEventArgs>?` | `null` | Invoked when the user submits a draft. |
| `Files` | `IReadOnlyList<ChatComposerFile>` | `read-only` | Currently staged attachment files in the composer tray. |
| `HasFiles` | `bool` | `read-only` | True when one or more files are staged in the tray. |
| `IsReady` | `bool` | `read-only` | True after the composer has mounted and attached. |

### `ChatComposerFile` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the staged composer file. |
| `File` | `StorageFile` | `—` | Underlying `StorageFile` selected or dropped by the user. |
| `Name` | `string` | `—` | Display file name. |
| `Size` | `long?` | `null` | File size in bytes when known. |
| `IsImage` | `bool` | `—` | True when the file is recognized as an image. |

### `ChatComposerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Send` | `string` | `—` | Accessible name and tooltip for the send button. |
| `Attach` | `string` | `—` | Accessible name and tooltip for the attach button. |
| `Attachments` | `string` | `—` | Accessible label for the staged attachments tray. |
| `RemoveFile` | `Func<string, string>` | `—` | Formatter returning the remove button label for a file name. |

### `ChatDraft` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Trimmed message text submitted from the composer. |
| `Files` | `IReadOnlyList<StorageFile>` | `—` | Staged local `StorageFile` instances included in the submission. |
| `Attachments` | `IReadOnlyList<ChatAttachment>` | `—` | Pre-built `ChatAttachment` descriptors corresponding to `Files`. |

### `ChatMessage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique message identifier used for streaming, reactions, and `ReadBy` tracking. |
| `AuthorId` | `string` | `—` | Identifier matching a `ChatParticipant.Id` (compared with `CurrentUserId`). |
| `Text` | `string?` | `null` | Message body text (Markdown or plain text). |
| `CreatedAt` | `DateTimeOffset` | `—` | Timestamp used for ordering, grouping, and day separators. |
| `Attachments` | `IReadOnlyList<ChatAttachment>?` | `null` | Optional image or file attachments rendered inside the bubble. |
| `Reactions` | `IReadOnlyList<ChatReaction>?` | `null` | Optional emoji reactions and counts rendered beneath the bubble. |
| `Status` | `ChatMessageStatus?` | `null` | Delivery status displayed beneath outgoing messages. |
| `Format` | `ChatMessageFormat?` | `null` | Optional per-message format override (`PlainText` or `Markdown`). |

### `ChatMessageFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `PlainText` | `0` | Renders message text verbatim without Markdown parsing. |
| `Markdown` | `1` | Parses and renders message text using StreamMark Markdown and syntax highlighting. |

### `ChatMessageStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sending` | `0` | Message is currently in flight to the server. |
| `Sent` | `1` | Message was accepted by the server. |
| `Delivered` | `2` | Message was delivered to the recipient's device or session. |
| `Read` | `3` | Message has been read by the recipient. |
| `Failed` | `4` | Delivery failed; dims the bubble and exposes a Retry action on the latest outgoing message. |

### `ChatParticipant` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable participant identifier matched against `ChatMessage.AuthorId` and `CurrentUserId`. |
| `Name` | `string` | `—` | Display name shown above incoming message groups and in typing/read-receipt labels. |
| `Avatar` | `string?` | `null` | Optional avatar image source; initials are rendered when omitted. |

### `ChatReaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | Emoji glyph displayed on the reaction chip. |
| `Count` | `int` | `—` | Total number of participants who added this reaction. |
| `Mine` | `bool` | `false` | True when the current user has toggled this reaction on. |

### `ChatReactionToggledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | Target message whose reaction was toggled. |
| `Emoji` | `string` | `—` | Emoji string that was selected or clicked. |
| `Handled` | `bool` | `false` | Set to `true` when the host handles reaction state updates itself. |

## Related

- [Markdown](/arc/markdown): Standalone streaming Markdown viewer backed by StreamMark.
- [Comment thread](/arc/comment-thread): Nested review comments with resolve and edit support.
- [Timeline](/arc/timeline): Chronological activity feed without a composer.
- [Token text editor](/arc/token-text-editor): Multi-line composer supporting structured `/` and `@` token spans.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress and previews.

## Source

- `src/AwA.Arc.Chat/ChatThread.cs`
- NuGet package: `AwAUI.Arc.Chat`
