---
title: "Link unfurl"
summary: "Rich message composer that converts pasted URLs into inline loading chips and continuously morphs resolved previews into collapsible 1.91:1 share cards."
---

<Demo name="LinkUnfurl" />

## When to use

`LinkUnfurl` is a rich message composer built for chat channels, comment boxes, and quick-capture notes where people paste web links. Pasting an address—or typing an address followed by a space—turns it into an inline link chip with a shimmer loading sweep and breathing globe. When `Resolver` resolves a `LinkUnfurlPreview`, the favicon pops in, the title rolls up, the chip eases to fit, and the preview card continuously morphs directly out of the inline chip (width leading, height following, favicons aligned, 1.91:1 share media settling from `1.08×` zoom) while the toolbar glides smoothly underneath. Users can fold a card back into its chip by clicking the chip, pressing `Alt+Enter`, clicking collapse, or dragging the card upward.

- **Chat and comment composers**: let writers inspect Open Graph / oEmbed link cards before sending, and fold or remove noisy previews cleanly.
- **Note and inbox capture**: turn pasted URLs immediately into readable summary cards while keeping the underlying address text intact.
- **Product showcases**: demonstrate link parsing and async unfurl choreography out of the box using `Samples` and `AutoPlay`.

## When not to use

- **Previewing read-only links authored by someone else**: use [Hover card](/arc/hover-card) rather than a message composer.
- **Autocomplete tokens for people, channels, or records**: use [Mention input](/arc/mention-input) for caret-triggered `@` / `#` suggestions, or [Token text editor](/arc/token-text-editor) for custom inline tokens.
- **Multi-heading rich documents**: use [Rich text editor](/arc/rich-text-editor).
- **Single validated URL field**: use [Input](/arc/input) with field validation.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<LinkUnfurl Label="Message #trail-club"
            Placeholder="Message #trail-club"
            AutoExpand="true"
            AutoPlay="false"
            Resolver="@ResolveLinkAsync"
            SendHandler="@SendMessageAsync" />
```

### C#

```csharp
using AwA.Arc.Special;

var composer = new LinkUnfurl
{
    Label = "Message #trail-club",
    Placeholder = "Message #trail-club",
    AutoExpand = true,
    AutoPlay = false,
    Resolver = async (url, ct) =>
    {
        var dto = await unfurlClient.FetchAsync(url, ct);
        return dto is null
            ? null
            : new LinkUnfurlPreview(url, dto.SiteName, dto.Title)
            {
                Description = dto.Description,
                Image = dto.CoverBitmap,
                ImageAlt = dto.CoverAlt,
            };
    },
    SendHandler = async message =>
    {
        await chatApi.PostMessageAsync(message.Text, message.Previews);
    },
};
```

### Resolver, sending, and card states

1. **Address detection**: matches `http://`, `https://`, or bare `www.` strings with a valid dotted host and at least a 2-letter TLD (ignoring `localhost:3000` or incomplete `https://x`). `CurrentText` and `LinkUnfurlMessage.Text` always preserve the raw pasted addresses.
2. **`Resolver` & retry**: returning `null` marks the link `LinkUnfurlStatus.Failed` (stays inline without a card and retries when clicked or via `Retry(id)`). The passed `CancellationToken` cancels automatically if the user removes the link or sends the message.
3. **`SendHandler` lifecycle**: pressing `Enter` or Send raises `SendRequested` and awaits `SendHandler`. During flight the field turns read-only and the send button displays a spinner; on completion the message clears and shows a success check for 1.6 s; throwing displays an assertive `role="alert"` error beneath the composer while keeping the draft intact.
4. **Manual unfurling & imperative control**: set `AutoExpand = false` to keep resolved links folded as inline chips until clicked or toggled with `Alt+Enter`, and customize active chip tinting via `LinkAccent`. Capture `OnReady` to call `Paste`, `ExpandPreview`, `CollapsePreview`, `TogglePreview`, `RemoveLink`, `Clear`, `Replay`, or `Send`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Continuous chip-to-card morph**: one spring drives both card geometry and lane height simultaneously—width leads (`1 − (1 − p)^1.6`), height follows (`p^1.35`), corner radius interpolates from `13` to `18`, and a mid-flight elevation shadow fades out as the card lands.
- **Drag-to-fold & velocity preservation**: dragging a card upward follows 1:1 and folds it cleanly past `40%` height or on an upward flick; shorter drags spring back open.
- **Motion levels**: driven by `UIClock` with zero DOM rebuilds during sweeps, morphs, or drags. Under **Reduced**, **Off**, or `IsPaused = true`, cards snap open/closed immediately and loading sweeps render as a static tint.

## Accessibility and keyboard

- The multi-line `ITextInputClient` composer is named by `Label` and described by `Labels.KeyHint`, treating each inline link chip as an atomic token (one `Backspace`/`Delete` removes the whole link).
- Folded cards are hidden from hit-testing and tab order (returning focus to the editor if focused when folded); polite `aria-live="polite"` announcements report link additions, resolutions, card toggles, and removals, while failed sends surface assertive alerts.

| Key | Action |
| --- | --- |
| `Space` (after URL) | Converts the preceding valid URL into an inline loading link chip. |
| `Alt+Enter` | Expands or collapses the preview card for the nearest link before the caret. |
| `Backspace` / `Delete` | Removes the entire adjacent inline link chip when adjacent to a token. |
| `Shift+Enter` | Inserts a newline inside the message composer. |
| `Enter` | Sends the message and invokes `SendHandler`. |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | Navigates the caret across text and atomic link chips. |
| `Tab` / `Shift+Tab` | Moves between the composer, open card actions (collapse, remove, title link), sample pills, and send button. |

## API reference

Public properties and callbacks on `LinkUnfurl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoExpand` | `bool` | `true` | Immediately unfurls resolved previews into cards (`false` keeps chips folded until activated). |
| `AutoPlay` | `bool` | `true` | Automatically pastes the first sample 1.1 s after mount unless interacted with or `IsPaused` is `true`. |
| `IsPaused` | `bool` | `false` | Disables autoplay, freezes loading sweeps, and opens/folds cards instantaneously. |
| `Label` | `string` | `"Message #trail-club"` | Accessible name of the multi-line message composer. |
| `Labels` | `LinkUnfurlLabels` | `Default` | Customizable and localized strings, tooltips, and screen-reader announcement formats. |
| `LinkAccent` | `Color?` | `null` | Accent tint for expanded inline link chips (defaults to theme `--arc-accent`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `Placeholder` | `string` | `"Message #trail-club"` | Placeholder text shown when the message composer is empty. |
| `Speed` | `double` | `1` | Time multiplier for unfurl morphs and simulated fetches (`0.1..10`). |
| `Text` | `string?` | `null` | Initial or controlled message text (`null` defaults to sample message when `Samples` defaults apply). |
| `Width` | `double?` | `null` | Optional explicit composer width in logical pixels (defaults to responsive max `576px`). |
| `Samples` | `IReadOnlyList<LinkUnfurlPreview>?` | `null` | Sample link pills shown in the toolbar (`null` uses built-in previews; empty list hides toolbar samples). |
| `OnLinkResolved` | `Action<LinkUnfurlPreview>?` | `null` | Callback invoked when a link resolves to a preview. |
| `OnReady` | `Action<LinkUnfurl>?` | `null` | Invoked on mount with the component instance for calling `Paste`, `Replay`, `Send`, etc. |
| `OnSend` | `Action<string, IReadOnlyList<LinkUnfurlPreview>>?` | `null` | Callback receiving `(messageText, resolvedPreviews)` upon send. |
| `Resolver` | `Func<string, CancellationToken, Task<LinkUnfurlPreview?>>?` | `null` | Async metadata resolver returning `LinkUnfurlPreview?` (`null` marks `Failed`; when `null`, uses simulated 1.15 s fetch). |
| `SendHandler` | `Func<LinkUnfurlMessage, Task>?` | `null` | Async send handler holding the composer with a spinner until resolved or showing thrown error alerts. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `""` | Read-only message text with every inline link serialized as its raw address. |
| `IsSending` | `bool` | `false` | Read-only indicator that an async `SendHandler` task is currently running. |
| `Links` | `IReadOnlyList<LinkUnfurlLink>` | `[]` | Read-only list of link chips in document order. |
| `SendError` | `string?` | `null` | Read-only error message from the last failed send attempt, or `null`. |

Events: `SendRequested`, `LinkAdded`, `LinkResolved`, `LinkRemoved`, `PreviewToggled`. Public methods: `Paste(string address)`, `ExpandPreview(string id)`, `CollapsePreview(string id)`, `TogglePreview(string id)`, `Retry(string id)`, `RemoveLink(string id)`, `Clear()`, `Replay()`, `Send()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full shimmer sweep, title roll-up, favicon pop, and continuous chip-to-card FLIP morphs. |
| `Reduced` | `1` | Reduced motion: static loading tint and instantaneous card expand/fold transitions. |
| `Off` | `2` | Disables all motion and settles composer height and card states immediately. |

### `LinkUnfurlStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | Preview metadata is fetching; inline chip displays address under a shimmer sweep and breathing globe. |
| `Ready` | `1` | Preview resolved; inline chip displays favicon and title and can unfurl into a preview card. |
| `Failed` | `2` | Fetch failed or returned `null`; chip keeps raw address with no card and retries when clicked. |

### `LinkUnfurlLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the link chip within this composer. |
| `Url` | `string` | `—` | Normalized URL (`https://` prepended to bare `www.` addresses). |
| `Address` | `string` | `—` | Address string exactly as pasted or typed in the message. |
| `Status` | `LinkUnfurlStatus` | `Loading` | Current resolution state (`Loading`, `Ready`, or `Failed`). |
| `Preview` | `LinkUnfurlPreview?` | `null` | Resolved `LinkUnfurlPreview`, or `null` while loading or failed. |
| `IsExpanded` | `bool` | `false` | Whether the link's preview card is currently open or expanding. |

### `LinkUnfurlMessage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Message body with every link serialized as its raw address. |
| `Previews` | `IReadOnlyList<LinkUnfurlPreview>` | `—` | Resolved previews in the order their links appear in the message. |

### `LinkUnfurlPreview` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Address` | `string` | `—` | Raw URL address matched against pasted links. |
| `SiteName` | `string` | `—` | Publisher or site name displayed in the card header. |
| `Title` | `string` | `—` | Page headline displayed on the inline chip and linked card heading. |
| `Description` | `string` | `""` | Optional 1–2 line summary displayed beneath the card title. |
| `ArtKind` | `int` | `0` | Built-in procedural artwork index when `Image` and `ArtworkPainter` are omitted. |
| `Url` | `string` | `—` | Normalized destination URL opened by the card title link. |
| `Site` | `string` | `—` | Site display label alias for `SiteName`. |
| `Image` | `Bitmap?` | `null` | Optional share cover bitmap cropped to `1.91:1`. |
| `ImageAlt` | `string?` | `null` | Accessible description for `Image` (`null`/empty marks decorative). |
| `Favicon` | `Bitmap?` | `null` | Optional `16px` raster favicon shared across chip and card header. |
| `ArtworkPainter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for the `1.91:1` share media box. |
| `FaviconPainter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for the `16px` favicon slot. |
| `HasMedia` | `bool` | `false` | Whether the preview includes share artwork or bitmap media. |
| `Monogram` | `string` | `—` | Uppercase initial of `SiteName` drawn when no favicon is supplied. |

### `LinkUnfurlLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `KeyHint` | `string` | `—` | Keyboard shortcut help string bound as the composer's accessible description. |
| `Send` | `string` | `"Send"` | Accessible label for the idle send button. |
| `Sending` | `string` | `"Sending"` | Accessible label and live status while `SendHandler` is running. |
| `Try` | `string` | `"Try"` | Toolbar prefix label before the sample link buttons. |
| `SamplesGroup` | `string` | `—` | Accessible group name wrapping the toolbar sample pills. |
| `SamplePaste` | `Func<string, string>` | `—` | Accessible label for a sample pill when not yet pasted into the message. |
| `SampleLoading` | `Func<string, string>` | `—` | Accessible label for a sample pill while its link is fetching. |
| `SampleCollapse` | `Func<string, string>` | `—` | Accessible label for a sample pill whose preview card is currently open. |
| `SampleShow` | `Func<string, string>` | `—` | Accessible label for a sample pill whose resolved card is folded. |
| `LinkLoading` | `Func<string, string>` | `—` | Status text describing a link chip while loading. |
| `LinkReady` | `Func<string, string, string>` | `—` | Status text describing a resolved link chip (`site`, `title`). |
| `LinkFailed` | `Func<string, string>` | `—` | Status text describing a link chip whose preview failed to resolve. |
| `Card` | `Func<string, string, string>` | `—` | Accessible region label for an open preview card (`site`, `title`). |
| `CollapsePreview` | `Func<string, string>` | `—` | Accessible label for the card's collapse button. |
| `RemoveLink` | `Func<string, string>` | `—` | Accessible label for the card's remove button (which also deletes the link). |
| `AnnounceAdded` | `Func<string, string>` | `—` | Live announcement when an address converts into a link chip. |
| `AnnounceShown` | `Func<string, string, string>` | `—` | Live announcement when a link preview card unfurls. |
| `AnnounceReady` | `Func<string, string, string>` | `—` | Live announcement when a link preview finishes loading. |
| `AnnounceCollapsed` | `Func<string, string>` | `—` | Live announcement when a preview card folds back into its chip. |
| `AnnounceRemoved` | `Func<string, string>` | `—` | Live announcement when a link and its preview are removed. |

## Related

- [Mention input](/arc/mention-input): Text composer with `@people` and `#channel` autocomplete chips.
- [Token text editor](/arc/token-text-editor): Underlying inline-token editor for custom embedded chips.
- [Rich text editor](/arc/rich-text-editor): Lightweight formatted document editor for long-form writing.
- [Hover card](/arc/hover-card): Read-only hover/focus preview card for already-published links.
- [Input](/arc/input): Simple single-line field for validated standalone URL entry.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/LinkUnfurl.cs`
- NuGet package: `AwAUI.Arc.Special`
