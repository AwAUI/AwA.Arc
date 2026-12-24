---
title: "Avatar upload"
summary: "Circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor."
---

<Demo name="Preview" />

## When to use

`AvatarUpload` — Circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor.

- Use when you need circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pro` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<AvatarUpload Name="Profile photo"
              DisplayName="Jasmine Brooks"
              ShowDemoControls="true"
              OnSave="crop => SaveAvatar(crop)" />
```

## Examples

### Empty states, initials & sizing

With no photo set, the circular stage renders a dashed drop ring with automatic two-letter initials derived from DisplayName, or a crisp Lucide user glyph when no name is provided. Set AllowRemove to false for required avatars and customize Size for compact settings rows.

<Demo name="Empty states, initials & sizing" />

### Localization & motion levels

Supply AvatarUploadLabels to translate every button, validation error, cropper instruction, and polite screen-reader announcement. Switch between Full, Reduced, and Off motion to verify reduced crossfades and zero-timer instant snaps.

<Demo name="Localization & motion levels" />

## Anatomy and states

Use AvatarUpload in account profiles, team member forms, and workspace settings. Pair DisplayName for automatic initials fallback, supply UploadHandler to drive the radial progress ring from real network progress with built-in Cancel and Retry recovery, and rely on magic-byte validation to reject misnamed files before decoding.

`AvatarUpload` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).
- **Semantic roles**: `application`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-description`, `aria-label`, `aria-live`, `aria-orientation`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).

## API reference

Public properties and callbacks on `AvatarUpload`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Comma-separated accepted MIME types / extensions (e.g. `image/png,.jpg`); null uses default image types. |
| `AllowRemove` | `bool` | `true` | Controls visibility of the Remove action while a photo is set. |
| `DefaultHasPhoto` | `bool` | `true` | Whether the component starts with a default sample portrait photo (true by default for backward compatibility). |
| `Description` | `string?` | `null` | Optional `AwA.Arc` description override; takes precedence over HelperText when set. |
| `DisplayName` | `string?` | `null` | Person's display name; computes 1–2 uppercase initials automatically when set. |
| `FailNextUpload` | `bool` | `false` | Forces the next simulated upload attempt to fail (backward-compatible test/demo hook). |
| `HelperText` | `string` | `"PNG, JPG or WebP, up to 5 MB"` | Helper line shown below the title (default backward-compatible copy). |
| `Initials` | `string` | `"JB"` | Explicit fallback initials shown when no photo is present and DisplayName is unset. |
| `JpegQuality` | `int` | `92` | JPEG output quality 1..100 (92 by default). |
| `Label` | `string?` | `null` | Optional `AwA.Arc` alias for Name; takes precedence when non-null. |
| `Labels` | `AvatarUploadLabels?` | `English defaults` | Localizes every visible button, validation message, and polite live announcement. |
| `MaxFileSize` | `long?` | `10485760` | Maximum accepted file size in bytes (10 MB by default; null for unlimited). |
| `MaxZoom` | `double` | `4.0` | Maximum cropper zoom relative to covering zoom. |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance Full / Reduced / Off motion override. |
| `Name` | `string` | `"Profile photo"` | Heading shown beside the avatar circle (alias of Label). |
| `OutputFormat` | `AvatarImageFormat` | `AvatarImageFormat.Auto` | Output format for saved payloads (Auto by default). |
| `OutputSize` | `int` | `512` | Square output pixel side recorded in saved AvatarUploadRequest (512 by default). |
| `ShowDemoControls` | `bool` | `false` | Displays the sample photo switcher and upload failure simulation controls below the main card. |
| `Size` | `double` | `96` | Diameter of the circular display stage in logical pixels (96 px by default). |
| `Source` | `Bitmap?` | `null` | Optional external Bitmap image to display in the circle. |
| `Presets` | `IReadOnlyList<AvatarUploadPreset>?` | `null` | Custom curated presets replacing the built-in 4 portraits when non-empty. |
| `ImageDecoder` | `Func<byte[], Bitmap>?` | `null` | Optional decoder used by LoadBytesAsync to turn image bytes into a Bitmap. |
| `OnCropped` | `Action<AvatarUploadRequest>?` | `null` | Raised with the full AvatarUploadRequest as soon as framing is confirmed (before upload). |
| `OnFileRejected` | `Action<string, AvatarUploadRejection>?` | `null` | Raised when a file is refused due to type, size, or unreadable content. |
| `OnReady` | `Action<AvatarUpload>?` | `null` | Raised once after initial mount with this component instance for imperative control or testing. |
| `OnRemove` | `Action?` | `null` | Raised when the current photo is removed. |
| `OnSave` | `Action<AvatarUploadCrop>?` | `null` | Raised with the committed crop transform after saving/uploading succeeds. |
| `OnStateChanged` | `Action<AvatarUploadState>?` | `null` | Raised whenever State transitions. |
| `UploadHandler` | `Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>?` | `null` | Optional async upload handler reporting 0..1 progress with cancellation and Retry support. |
| `Class` | `string?` | `null` | Additional Tailwind/CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Total number of times Build has executed (used to verify zero per-frame DOM rebuilds). |
| `CurrentDragGridAlpha` | `double` | `not extracted` | Read-only current drag grid alpha state exposed by the component. |
| `CurrentHoverScrim` | `double` | `not extracted` | Read-only current hover scrim state exposed by the component. |
| `CurrentInsetScale` | `double` | `not extracted` | Read-only current inset scale state exposed by the component. |
| `CurrentOffsetX` | `double` | `not extracted` | Read-only current offset x state exposed by the component. |
| `CurrentOffsetY` | `double` | `not extracted` | Read-only current offset y state exposed by the component. |
| `CurrentPresetIndex` | `int` | `not extracted` | Read-only current preset index state exposed by the component. |
| `CurrentSettlePulse` | `double` | `not extracted` | Read-only current settle pulse state exposed by the component. |
| `CurrentStretchX` | `double` | `not extracted` | Read-only current stretch x state exposed by the component. |
| `CurrentStretchY` | `double` | `not extracted` | Read-only current stretch y state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | Read-only current zoom state exposed by the component. |
| `EffectiveInitials` | `string` | `not extracted` | Effective initials displayed in the empty disc (empty string renders the Lucide User glyph). |
| `ErrorMessage` | `string?` | `not extracted` | Read-only error message state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `HasPhoto` | `bool` | `not extracted` | Read-only has photo state exposed by the component. |
| `IsDragOver` | `bool` | `not extracted` | Read-only is drag over state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `Progress` | `double` | `not extracted` | Read-only progress state exposed by the component. |
| `State` | `AvatarUploadState` | `not extracted` | Read-only state state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `AvatarImageFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | PNG inputs (and unknown inputs) stay PNG; other inputs save as JPEG. |
| `Png` | `1` | Always PNG, preserving alpha transparency. |
| `Jpeg` | `2` | Always JPEG at JpegQuality. |

### `AvatarUploadCrop` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Zoom` | `double` | `—` | Accessible name of the zoom slider. |
| `OffsetX` | `double` | `—` | Numeric value supplied by the consuming application. |
| `OffsetY` | `double` | `—` | Numeric value supplied by the consuming application. |
| `PresetIndex` | `int` | `—` | Numeric value supplied by the consuming application. |

### `AvatarUploadLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Upload` | `string` | `—` | Pick button label when no picture is set. |
| `Change` | `string` | `—` | Pick button label when a picture is already set. |
| `Remove` | `string` | `—` | Button that removes the current picture. |
| `Save` | `string` | `—` | Crop editor confirm button label. |
| `Cancel` | `string` | `—` | Crop editor cancel button label, and discard button on failed upload. |
| `Retry` | `string` | `—` | Button that retries a failed upload. |
| `CancelUpload` | `string` | `—` | Button that aborts an in-flight upload. |
| `DropHint` | `string` | `—` | Status line shown while a file is dragged over the field. |
| `Uploading` | `Func<int, string>` | `—` | Status line during upload from integer percentage: "Uploading 42%". |
| `UploadFailed` | `string` | `—` | Fallback error when an upload fails without a specific message. |
| `Uploaded` | `string` | `—` | Polite announcement after a successful upload. |
| `Removed` | `string` | `—` | Polite announcement after removing the picture. |
| `WrongType` | `Func<string, string>` | `—` | Refused file message when default types apply. |
| `WrongTypeOf` | `Func<string, string, string>` | `—` | Refused file message when a custom Accept list is active. |
| `TooLarge` | `Func<string, string, string>` | `—` | Refused oversized file message from file name and formatted limit. |
| `Unreadable` | `Func<string, string>` | `—` | Refused unreadable file message. |
| `Picture` | `string` | `—` | Accessible name of the circular avatar stage. |
| `CropArea` | `string` | `—` | Accessible name of the circular crop stage. |
| `CropHelp` | `string` | `—` | Accessible keyboard instructions for the crop stage. |
| `Zoom` | `string` | `—` | Accessible name of the zoom slider. |

### `AvatarUploadPreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Initials` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Bg` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Highlight` | `Color` | `—` | Structured data supplied by the consuming application. |

### `AvatarUploadRejection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Type` | `0` | The file is not an accepted image format (checked by magic bytes before extension). |
| `Size` | `1` | The file exceeds MaxFileSize. |
| `Unreadable` | `2` | Refused unreadable file message. |

### `AvatarUploadRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Crop` | `AvatarUploadCrop` | `—` | Committed crop transform parameters (zoom, pan, preset index, label). |
| `SourceRect` | `Rect` | `—` | Source pixel square cut from the working image. |
| `FileName` | `string?` | `—` | Original file name when loaded from a file or byte payload. |
| `ContentType` | `string` | `—` | `image/png` or `image/jpeg` output MIME type. |
| `Bytes` | `byte[]` | `—` | Optional encoded image bytes when available. |
| `Image` | `Bitmap?` | `—` | Optional cropped Bitmap when framing a bitmap image. |
| `SuggestedFileName` | `string` | `—` | Text data supplied by the consuming application. |

### `AvatarUploadState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No picture: the field invites a pick, drop, or sample selection. |
| `Editing` | `1` | A picture is currently being framed inside the circular cropper. |
| `Uploading` | `2` | Status line during upload from integer percentage: "Uploading 42%". |
| `Done` | `3` | The field displays its committed avatar picture. |
| `Failed` | `4` | The upload failed; the previous picture is preserved on cancel and retry is offered. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Pro/Editors/AvatarUpload.cs`
- NuGet package: `AwAUI.Arc.Pro`
