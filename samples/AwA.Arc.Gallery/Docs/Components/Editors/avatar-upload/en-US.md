---
title: "Avatar upload"
summary: "Circular profile photo uploader with upload progress ring, magic-byte validation, and interactive 256px drag-pan & zoom crop editor."
---

<Demo name="Preview" />

## When to use

`AvatarUpload` is the dedicated field for a person's or workspace's circular picture. A retained `DrawingSurface` circle displays the current photo (or a dashed drop ring with automatic initials from `DisplayName` or a Lucide user glyph), paired with a title, accepted-format helper copy, and state-driven actions (`Upload photo`, `Change`, `Remove`, `Cancel upload`, `Retry`). Selecting or dropping a photo opens an interactive 256 px circular crop editor with drag panning, rubber-band edge overdrag, cursor-anchored wheel zoom, and keyboard controls. Confirming sends a square `AvatarUploadRequest` at `OutputSize` pixels and drives a smooth radial progress ring while uploading.

- **Account and profile settings**: let users upload, re-frame, replace, or remove their personal profile photo with live upload progress.
- **Workspace, team, or project branding**: upload a square team emblem or project avatar with automatic initials fallback when no image is set yet.
- **Onboarding steps**: provide an optional photo step (`AllowRemove = true`, `DefaultHasPhoto = false`) that users can complete or skip without blocking form submission.
- **Resilient network uploads**: pair `UploadHandler` with cancellation and `Retry` recovery while keeping the previous photo intact if the user cancels.

## When not to use

- **Multiple files or non-image documents**: use [File dropzone](/arc/file-dropzone) or [Attachment panel](/arc/attachment-panel), which list arbitrary files, sizes, and per-row statuses.
- **Read-only display of a profile picture**: use [Avatar](/arc/avatar) when no upload or cropping interaction is needed.
- **Wide banners, cover photos, or rectangular cards**: a circular 1:1 crop does not fit wide aspect ratios; use a rectangular image workflow instead.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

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

### Imperative C# usage with `UploadHandler`

```csharp
using AwA.Arc.Pro;

new AvatarUpload
{
    Name = "Profile photo",
    DisplayName = "Jasmine Brooks",
    OutputSize = 512,
    OutputFormat = AvatarImageFormat.Auto,
    UploadHandler = async (request, progress, ct) =>
    {
        // request.Bytes holds the encoded OutputSize x OutputSize PNG or JPEG
        // request.SourceRect holds the cut rectangle in the working image
        await api.UploadAvatarAsync(request.OpenStream(), request.ContentType, progress, ct);
    },
    OnSave = crop => SaveTransform(crop),
    OnFileRejected = (name, reason) => ShowRejection(name, reason),
    OnRemove = () => ClearAvatar(),
};
```

### Input sources and validation

Images enter `AvatarUpload` through drag-and-drop onto the circular stage, the file picker button, `Edit(bitmap, fileName)`, or `LoadAsync(stream, fileName)` / `LoadBytesAsync(bytes, fileName)`. Before decoding, the file is checked against `MaxFileSize` (default 10 MB) and inspected by magic bytes (PNG, JPEG, WebP, GIF, BMP by default, narrowed via `Accept`), so a misnamed file such as a PDF renamed to `.png` is rejected immediately with `OnFileRejected` (`Type`, `Size`, or `Unreadable`). Large images are downscaled to 2048 px on their long side before framing.

### Empty states, initials & sizing

With no photo set (`DefaultHasPhoto = false` and `Source = null`), the circular stage renders a dashed drop ring with automatic 1–2 uppercase initials computed from `DisplayName` (or `Initials` when `DisplayName` is unset), or a Lucide user glyph when both are blank. Set `AllowRemove = false` for required avatars and adjust `Size` for compact settings rows.

<Demo name="Empty states, initials & sizing" />

### Localization & motion levels

Supply `AvatarUploadLabels` to localize every button, error message, cropper instruction, and polite screen-reader announcement (`Uploading`, `Uploaded`, `Removed`, `WrongType`, `TooLarge`). Override `MotionLevel` per instance (`Full`, `Reduced`, or `Off`) or rely on `ArcThemeManager.MotionLevel`.

<Demo name="Localization & motion levels" />

### Anatomy and states

1. **Circular display stage** (`Size`, default `96` px): retained `DrawingSurface` showing the committed photo, initials, or user glyph, plus a hover camera scrim and drop-target highlight.
2. **Radial progress ring**: 3 px stroke outside the 90% inset avatar during `Uploading`, followed by an expanding settle pulse when `Done` completes.
3. **Title and status**: `Label` (or `Name`) beside `Description` (or `HelperText`), replaced dynamically by upload percentage, drop hint, or danger-colored validation/upload errors.
4. **Action buttons**: `Upload photo` or `Change` and `Remove` (when `AllowRemove` is `true`), `Cancel upload` while uploading, and `Retry` / `Cancel` on failure.
5. **256 px circular cropper**: retained `DrawingSurface` with an even-odd dark vignette mask, rule-of-thirds grid while dragging, zoom out/slider/zoom in controls, `Cancel`, and `Save` (or `Apply photo` in `AvatarUploadLabels.Default`).

| `AvatarUploadState` | Rendered stage & actions |
| --- | --- |
| `Empty` | Dashed circle with initials or user glyph, and `Upload photo`. |
| `Editing` | 256 px circular cropper, zoom slider row, `Cancel`, and save button. |
| `Uploading` | New photo inset at 90% inside a filling radial progress ring, and `Cancel upload`. |
| `Done` | Committed photo (hover camera scrim), `Change`, and `Remove` (if `AllowRemove`). |
| `Failed` | New photo with danger ring, error message, `Retry`, and `Cancel` (restores prior photo). |

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hovering the committed photo fades in the camera scrim; dragging a file over the stage animates the drop highlight; uploading eases the radial progress ring toward reported values and triggers an expanding settle pulse on completion.
- Panning past cropper edges applies rubber-band overdrag with damped-spring snap-back on release, and zoom buttons/keys animate smoothly with zero per-frame DOM rebuilds (`BuildCount` stays constant).
- Honors `ArcThemeManager.MotionLevel` and the per-instance `MotionLevel` override: **Full** plays spring physics, **Reduced** uses short crossfades without spatial stretch/springs, and **Off** snaps immediately with zero timers.

## Accessibility and keyboard

- **Semantic roles**: `application` (for the interactive cropper stage), `status` (for polite live announcements).
- **ARIA attributes**: `aria-atomic`, `aria-description`, `aria-label`, `aria-live`, `aria-orientation`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Live announcements report quarter-milestone upload progress (`Uploading 50%`), completion, removal, and rejection or upload failure reasons.

### Keyboard interaction

| Key | Where | Action |
| --- | --- | --- |
| `Enter` / `Space` | Action buttons | Triggers Upload, Change, Remove, Retry, Cancel, or Save. |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Crop stage | Nudges the photo inside the crop circle (`Shift` + Arrow moves in larger steps). |
| `+` / `-` | Crop stage | Zooms in or out one step. |
| `0` | Crop stage | Resets zoom and pan back to the centered covering crop. |
| `Enter` | Crop stage | Confirms the crop and starts upload/save. |
| `Escape` | Crop stage | Cancels framing and restores the previous state. |

## API reference

Public properties and callbacks on `AvatarUpload`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Comma-separated accepted MIME types / extensions (e.g. `image/png,.jpg`); null uses default image types. |
| `AllowRemove` | `bool` | `true` | Controls visibility of the Remove action while a photo is set. |
| `DefaultHasPhoto` | `bool` | `true` | Whether the component starts with a default sample portrait photo. |
| `Description` | `string?` | `null` | Optional description override; takes precedence over `HelperText` when set. |
| `DisplayName` | `string?` | `null` | Person's display name; computes 1–2 uppercase initials automatically when set. |
| `FailNextUpload` | `bool` | `false` | Forces the next simulated upload attempt to fail (demo/test hook). |
| `HelperText` | `string` | `"PNG, JPG or WebP, up to 5 MB"` | Helper line shown below the title when `Description` is null. |
| `Initials` | `string` | `"JB"` | Explicit fallback initials shown when no photo is present and `DisplayName` is unset. |
| `JpegQuality` | `int` | `92` | JPEG output quality (`1..100`). |
| `Label` | `string?` | `null` | Optional alias for `Name`; takes precedence when non-null. |
| `Labels` | `AvatarUploadLabels?` | `English defaults` | Localizes every visible button, validation message, and polite live announcement. |
| `MaxFileSize` | `long?` | `10485760` | Maximum accepted file size in bytes (10 MB by default; null for unlimited). |
| `MaxZoom` | `double` | `4.0` | Maximum cropper zoom relative to covering zoom. |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance `Full` / `Reduced` / `Off` motion override. |
| `Name` | `string` | `"Profile photo"` | Heading shown beside the avatar circle. |
| `OutputFormat` | `AvatarImageFormat` | `AvatarImageFormat.Auto` | Output format for saved payloads. |
| `OutputSize` | `int` | `512` | Square output pixel side recorded in saved `AvatarUploadRequest`. |
| `ShowDemoControls` | `bool` | `false` | Displays the sample photo switcher and upload failure simulation controls below the main card. |
| `Size` | `double` | `96` | Diameter of the circular display stage in logical pixels. |
| `Source` | `Bitmap?` | `null` | Optional external `Bitmap` image to display in the circle. |
| `Presets` | `IReadOnlyList<AvatarUploadPreset>?` | `null` | Custom curated presets replacing the built-in 4 portraits when non-empty. |
| `ImageDecoder` | `Func<byte[], Bitmap>?` | `null` | Optional decoder used by `LoadBytesAsync` to turn image bytes into a `Bitmap`. |
| `OnCropped` | `Action<AvatarUploadRequest>?` | `null` | Raised with the full `AvatarUploadRequest` as soon as framing is confirmed (before upload). |
| `OnFileRejected` | `Action<string, AvatarUploadRejection>?` | `null` | Raised when a file is refused due to type, size, or unreadable content. |
| `OnReady` | `Action<AvatarUpload>?` | `null` | Raised once after initial mount with this component instance for imperative control or testing. |
| `OnRemove` | `Action?` | `null` | Raised when the current photo is removed. |
| `OnSave` | `Action<AvatarUploadCrop>?` | `null` | Raised with the committed crop transform after saving/uploading succeeds. |
| `OnStateChanged` | `Action<AvatarUploadState>?` | `null` | Raised whenever `State` transitions. |
| `UploadHandler` | `Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>?` | `null` | Optional async upload handler reporting `0..1` progress with cancellation and Retry support. |
| `Class` | `string?` | `null` | Additional Tailwind/CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `read-only` | Total number of times `Build` has executed (remains constant during animations). |
| `CurrentDragGridAlpha` | `double` | `read-only` | Current rule-of-thirds drag grid opacity (`0..1`). |
| `CurrentHoverScrim` | `double` | `read-only` | Current hover camera scrim opacity (`0..1`). |
| `CurrentInsetScale` | `double` | `read-only` | Current upload inset scale factor. |
| `CurrentOffsetX` | `double` | `read-only` | Current cropper horizontal pan offset in stage pixels. |
| `CurrentOffsetY` | `double` | `read-only` | Current cropper vertical pan offset in stage pixels. |
| `CurrentPresetIndex` | `int` | `read-only` | Current active sample preset index. |
| `CurrentSettlePulse` | `double` | `read-only` | Current settle pulse ring expansion progress (`0..1`). |
| `CurrentStretchX` | `double` | `read-only` | Current rubber-band horizontal overdrag stretch in stage pixels. |
| `CurrentStretchY` | `double` | `read-only` | Current rubber-band vertical overdrag stretch in stage pixels. |
| `CurrentZoom` | `double` | `read-only` | Current live cropper relative zoom. |
| `EffectiveInitials` | `string` | `read-only` | Effective initials displayed in the empty disc (empty string renders the user glyph). |
| `ErrorMessage` | `string?` | `read-only` | Current validation or upload error message, or null when healthy. |
| `HasActiveAnimationTimer` | `bool` | `read-only` | True while the frame animation clock is running. |
| `HasPhoto` | `bool` | `read-only` | True when an avatar photo or preset is currently committed. |
| `IsDragOver` | `bool` | `read-only` | True while a file drag-over state is active. |
| `LastAnnouncement` | `string` | `read-only` | Most recent polite live-region announcement text. |
| `Progress` | `double` | `read-only` | Current upload progress in `[0, 1]`. |
| `State` | `AvatarUploadState` | `read-only` | Current lifecycle state (`Empty`, `Editing`, `Uploading`, `Done`, or `Failed`). |
| `StatusText` | `string` | `read-only` | Current status copy rendered under the title. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, rubber-band snap-back, and radial settle transitions. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial scale or stretch springs. |
| `Off` | `2` | Instant transitions with zero animation timers. |

### `AvatarImageFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | PNG inputs (and unknown inputs) stay PNG; other inputs save as JPEG. |
| `Png` | `1` | Always encodes as PNG, preserving alpha transparency. |
| `Jpeg` | `2` | Always encodes as JPEG at `JpegQuality`. |

### `AvatarUploadCrop` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Human-readable label or preset name for the committed crop. |
| `Zoom` | `double` | `—` | Committed relative zoom multiplier. |
| `OffsetX` | `double` | `—` | Committed horizontal pan offset in stage coordinates. |
| `OffsetY` | `double` | `—` | Committed vertical pan offset in stage coordinates. |
| `PresetIndex` | `int` | `—` | Index of the active preset when using curated presets. |

### `AvatarUploadLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Upload` | `string` | `"Upload photo"` | Pick button label when no picture is set. |
| `Change` | `string` | `"Change"` | Pick button label when a picture is already set. |
| `Remove` | `string` | `"Remove"` | Button that removes the current picture. |
| `Save` | `string` | `"Apply photo"` | Crop editor confirm button label (`"Save"` in `AvatarUploadLabels.Official`). |
| `Cancel` | `string` | `"Cancel"` | Crop editor cancel button label, and discard button on failed upload. |
| `Retry` | `string` | `"Retry"` | Button that retries a failed upload. |
| `CancelUpload` | `string` | `"Cancel upload"` | Button that aborts an in-flight upload. |
| `DropHint` | `string` | `—` | Status line shown while a file is dragged over the field. |
| `Uploading` | `Func<int, string>` | `—` | Status line during upload from integer percentage (e.g. `"Uploading 42%"`). |
| `UploadFailed` | `string` | `—` | Fallback error when an upload fails without a specific message. |
| `Uploaded` | `string` | `—` | Polite announcement after a successful upload. |
| `Removed` | `string` | `—` | Polite announcement after removing the picture. |
| `WrongType` | `Func<string, string>` | `—` | Refused file message when default types apply. |
| `WrongTypeOf` | `Func<string, string, string>` | `—` | Refused file message when a custom `Accept` list is active. |
| `TooLarge` | `Func<string, string, string>` | `—` | Refused oversized file message from file name and formatted limit. |
| `Unreadable` | `Func<string, string>` | `—` | Refused unreadable file message. |
| `Picture` | `string` | `—` | Accessible name of the circular avatar stage. |
| `CropArea` | `string` | `—` | Accessible name of the circular crop stage. |
| `CropHelp` | `string` | `—` | Accessible keyboard instructions for the crop stage. |
| `Zoom` | `string` | `—` | Accessible name of the zoom slider. |

### `AvatarUploadPreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Initials` | `string` | `—` | Initials drawn onto the curated vector portrait preset. |
| `Name` | `string` | `—` | Display name associated with the preset. |
| `Bg` | `Color` | `—` | Background gradient base color for the preset. |
| `Accent` | `Color` | `—` | Primary accent color used in the vector portrait preset. |
| `Highlight` | `Color` | `—` | Highlight color used for subtle rim lighting in the preset. |

### `AvatarUploadRejection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Type` | `0` | The file is not an accepted image format (checked by magic bytes before extension). |
| `Size` | `1` | The file exceeds `MaxFileSize`. |
| `Unreadable` | `2` | The file could not be decoded or read as an image. |

### `AvatarUploadRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Crop` | `AvatarUploadCrop` | `—` | Committed crop transform parameters (zoom, pan, preset index, label). |
| `SourceRect` | `Rect` | `—` | Source pixel square cut from the working image. |
| `FileName` | `string?` | `null` | Original file name when loaded from a file or byte payload. |
| `ContentType` | `string` | `"image/png"` | `image/png` or `image/jpeg` output MIME type. |
| `Bytes` | `byte[]` | `[]` | Optional encoded image bytes when available. |
| `Image` | `Bitmap?` | `null` | Optional cropped `Bitmap` when framing a bitmap image. |
| `SuggestedFileName` | `string` | `—` | Suggested file name combining original stem with output extension. |

### `AvatarUploadState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No picture: the field invites a pick, drop, or sample selection. |
| `Editing` | `1` | A picture is currently being framed inside the circular cropper. |
| `Uploading` | `2` | The framed picture is uploading with a radial progress ring. |
| `Done` | `3` | The field displays its committed avatar picture. |
| `Failed` | `4` | The upload failed; the previous picture is preserved on cancel and retry is offered. |

## Related

- [Avatar](/arc/avatar): Read-only avatar display with initials and status badges.
- [File dropzone](/arc/file-dropzone): Dashed upload target with browse trigger and removable file list.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, category filters, rename, and preview.

## Source

- `src/AwA.Arc.Pro/Editors/AvatarUpload.cs`
- `src/AwA.Arc.Pro/Editors/AvatarUpload/AvatarUploadTypes.cs`
- NuGet package: `AwAUI.Arc.Pro`
