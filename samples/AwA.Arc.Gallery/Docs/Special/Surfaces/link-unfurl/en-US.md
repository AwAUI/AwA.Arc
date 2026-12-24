---
title: "Link unfurl"
summary: "Rich URL preview unfurl card with metadata and favicon."
---

<Demo name="LinkUnfurl" />

## When to use

`LinkUnfurl` — Rich URL preview unfurl card with metadata and favicon.

- Use when you need rich URL preview unfurl card with metadata and favicon.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`LinkUnfurl` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Once resolved, the favicon pops in, the title rolls up, the chip eases to its natural width, and the preview card continuously morphs directly out of the chip (width leading, height following, favicon locked onto the chip's favicon, flight lift shadow, 1.91:1 cover media settling from 1.08× zoom) while the toolbar glides smoothly underneath.
- Click the chip, press Alt+Enter after it, click the card's collapse button, or drag the card upward to fold it back into the inline chip with velocity-preserving spring physics.
- Zero DOM rebuilds occur during sweeps, morphs, drags, sends, or state updates.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-multiline`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `LinkUnfurl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoExpand` | `bool` | `true` | Unfurls a preview card immediately upon resolution (default true). When false, links stay folded until activated. |
| `AutoPlay` | `bool` | `true` | Pastes the first sample 1.1s after mount unless someone has interacted or IsPaused is true. |
| `IsPaused` | `bool` | `false` | Opens and folds cards instantly without morphing, freezes the loading sweep, and disables autoplay. |
| `Label` | `string` | `"Message #trail-club"` | The message field's accessible name (e.g. `"Message #trail-club"`). |
| `Labels` | `LinkUnfurlLabels` | `LinkUnfurlLabels` | Label and localization strings consumed by the component. |
| `LinkAccent` | `Color?` | `null` | Optional accent color for unfurled inline link chips; null uses theme Accent. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `Placeholder` | `string` | `"Message #trail-club"` | Placeholder text shown when the message is empty. |
| `Speed` | `double` | `1` | Time multiplier for the unfurl morph and simulated fetch (0.1 to 10, default 1.0). |
| `Text` | `string?` | `null` | Initial or controlled message text (null defaults to Message). |
| `Width` | `double?` | `null` | Optional explicit composer width in pixels (defaults to responsive max-width 576px). |
| `Samples` | `IReadOnlyList<LinkUnfurlPreview>?` | `null` | Sample links offered as pill buttons in the toolbar; null defaults to Previews, while an empty list hides the sample buttons and `"Try"` label. |
| `OnLinkResolved` | `Action<LinkUnfurlPreview>?` | `null` | Backwards-compatible callback invoked when a link resolves to a preview. |
| `OnReady` | `Action<LinkUnfurl>?` | `null` | Callback invoked once the component instance is mounted so callers can call Replay, Paste, etc. |
| `OnSend` | `Action<string, IReadOnlyList<LinkUnfurlPreview>>?` | `null` | Backwards-compatible send callback receiving `(messageText, resolvedPreviews)`. |
| `Resolver` | `Func<string, CancellationToken, Task<LinkUnfurlPreview>>?` | `null` | Optional async resolver fetching a LinkUnfurlPreview for a pasted address. Returning null marks the link as Failed (stays inline and retries on click). When null, matches Samples by address or builds a plain preview after the simulated 1.15s fetch. |
| `SendHandler` | `Func<LinkUnfurlMessage, Task>?` | `null` | Optional async handler invoked on send: holds the composer with a spinner until completed, then clears and shows the success check; throws to display an error alert under the composer while keeping the message. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `not extracted` | Read-only current text state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | Read-only is sending state exposed by the component. |
| `Links` | `IReadOnlyList<LinkUnfurlLink>` | `not extracted` | Read-only links state exposed by the component. |
| `SendError` | `string?` | `not extracted` | Read-only send error state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `LinkUnfurlLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `KeyHint` | `string` | `—` | Text data supplied by the consuming application. |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `Sending` | `string` | `—` | Text data supplied by the consuming application. |
| `Try` | `string` | `—` | Text data supplied by the consuming application. |
| `SamplesGroup` | `string` | `—` | Text data supplied by the consuming application. |
| `SamplePaste` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleLoading` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleCollapse` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleShow` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkLoading` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkReady` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkFailed` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Card` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CollapsePreview` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RemoveLink` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceAdded` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceShown` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceReady` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceCollapsed` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRemoved` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `LinkUnfurlLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The link's unique id within its composer. |
| `Url` | `string` | `—` | The normalized URL (`https://` added before bare `www.`). |
| `Address` | `string` | `—` | The address as it appears in the message text. |
| `Status` | `LinkUnfurlStatus` | `—` | Whether the preview is loading, ready, or failed. |
| `Preview` | `LinkUnfurlPreview?` | `—` | The resolved preview; null while loading or after failure. |
| `IsExpanded` | `bool` | `—` | Whether the link's preview card is currently expanded (or expanding). |

### `LinkUnfurlMessage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The message text with every link written out as its address. |
| `Previews` | `IReadOnlyList<LinkUnfurlPreview>` | `—` | The resolved previews in the order their links appear. |

### `LinkUnfurlPreview` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Address` | `string` | `—` | The address as it appears in the message text. |
| `SiteName` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `ArtKind` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Url` | `string` | `—` | The normalized URL (`https://` added before bare `www.`). |
| `Site` | `string` | `—` | Text data supplied by the consuming application. |
| `Image` | `Bitmap?` | `—` | Optional raster share image rendered cover-fitted at 1.91:1. |
| `ImageAlt` | `string?` | `—` | Accessible description of the preview image; null/empty marks it decorative. |
| `Favicon` | `Bitmap?` | `—` | Optional raster favicon drawn at 16px in inline chips and cards (14px on sample buttons). |
| `ArtworkPainter` | `Action<DrawingContext, Rect>?` | `—` | Optional procedural vector painter for the 1.91:1 share media box. |
| `FaviconPainter` | `Action<DrawingContext, Rect>?` | `—` | Optional procedural vector painter for the square favicon slot. |
| `HasMedia` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Monogram` | `string` | `—` | First letter or digit of SiteName in upper case (drawn when no favicon is supplied). |

### `LinkUnfurlStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | The preview is being fetched: the inline chip shows its short address under a loading sweep with a breathing globe. |
| `Ready` | `1` | The preview resolved: the inline chip shows its favicon and title and can unfurl into its card. |
| `Failed` | `2` | No preview could be found: the link keeps its short address, has no card, and retries when activated. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Sheet stack](/arc/sheet-stack): Layered depth-scaled stacked modal sheets.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/LinkUnfurl.cs`
- NuGet package: `AwAUI.Arc.Special`
