---
title: "File upload"
summary: "A complete file selection flow with dropzone constraints, per-file progress bars, queued/uploading/complete/error states, and retry or remove actions."
---

<Demo name="File upload" />

## When to use

Use `FileUpload` when users need a ready-made document or media upload queue that combines a validated `FileDropzone` with per-file progress bars, size-limit validation, and row-level retry, advance, and remove actions.

- **Document or asset attachments** where each queued file displays its formatted byte size, `UploadItemStatus` badge, and individual `Progress` bar.
- **Flows that validate file constraints up front**, rejecting oversized drops against `MaxFileSizeBytes` with an inline error message (`"Exceeds max file size"`) while preserving retry and removal controls.
- **Interactive upload previews and workflows** where users can drop files, click browse or `"Add sample"`, advance queued/uploading items, retry failed items, or clear the queue to reveal an empty drop prompt.

## When not to use

- **Picking files without a tracked upload queue or progress bars**: Use [File dropzone](/arc/file-dropzone) directly.
- **Displaying a single deterministic progress bar outside a file list**: Use [Progress](/arc/progress).
- **Uploading a single circular user profile picture**: Use [Avatar upload](/arc/avatar-upload).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<FileUpload AcceptedTypes=".pdf, .png, .jpg, .mp4, .csv"
            MaxFileSizeBytes="26214400" />
```

### Imperative C# usage

```csharp
var upload = new FileUpload
{
    AcceptedTypes = ".pdf, .png, .csv",
    MaxFileSizeBytes = 10 * 1024 * 1024, // 10 MB limit
    Class = "max-w-2xl",
};
```

## Anatomy and states

### Anatomy

1. **Header bar (`BlockParts.HeaderBar`)**: Displays `"File upload"`, the subtitle `"Validated dropzone with transfer progress, retries, and constraints"`, a live `"{completed} / {total} uploaded"` counter `Badge`, and an `"Add sample"` button.
2. **Dropzone (`FileDropzone`)**: Accepts multiple dropped files (`Multiple = true`), filters by `AcceptedTypes`, shows the `"Accepted: ... · Max N MB per file"` constraint summary, and wires `OnBrowseClick` and `FilesChanged`.
3. **File queue rows**: Each `UploadFileItem` renders a file icon, truncated file name, formatted byte size (`B`, `KB`, or `MB`) with optional `ErrorMessage`, a status `Badge`, row action buttons (`"Start"` / `"Complete"` for `Queued`/`Uploading`, `"Retry"` for `Error`, and trash remove for all rows), and a small `Progress` bar (`0–100`).
4. **Empty queue fallback**: Removing every row displays a dashed empty box (`"Queue is empty. Drop files or click Add sample to simulate an upload."`).
5. **Live region (`BlockAnnouncer`)**: Announces added sample files, dropped file counts, and retried uploads.

### Item lifecycle states (`UploadItemStatus`)

| `UploadItemStatus` | Badge & Progress tone | Available row actions |
| --- | --- | --- |
| `Queued` | `Secondary` badge / `Accent` progress bar (`0%`) | `"Start"` (advances to `Uploading` at `65%`) and remove |
| `Uploading` | `Accent` badge / `Accent` progress bar | `"Complete"` (advances to `Complete` at `100%`) and remove |
| `Complete` | `Success` badge / `Success` progress bar (`100%`) | Remove |
| `Error` | `Danger` badge / `Danger` progress bar + `ErrorMessage` | `"Retry"` (resets error and completes upload) and remove |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-file-upload`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Progress & state transitions**: Updating an item's status or progress immediately updates the Arc `Progress` bar width, semantic `ProgressTone`, and status `Badge` without layout shift.

## Accessibility and keyboard

- **Live status announcements**: `BlockAnnouncer` announces new files (`"Queued N file(s)."`), sample additions, and successful retries (`"Retried and uploaded ..."`).
- **Accessible row structure**: Uses `tabular-nums` for byte sizes, clear text labels on status badges (`Queued`, `Uploading`, `Complete`, `Error`) alongside semantic colors, and Arc `Button` controls for `"Add sample"`, `"Start"`, `"Complete"`, `"Retry"`, and remove.
- **Note on icon-only remove button**: The per-row trash remove button renders an icon glyph (`ArcIcons.Trash2`). Keep row order predictable so keyboard users can step cleanly from the status actions to the remove button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between `"Add sample"`, the `FileDropzone` browse target, and each row's `"Start"` / `"Complete"` / `"Retry"` and remove buttons. |
| `Enter` / `Space` | Activates the dropzone browse trigger or the focused row action button. |

## API reference

Public properties on `FileUpload`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptedTypes` | `string` | `".pdf, .png, .jpg, .mp4, .csv"` | Comma-separated file extensions or MIME filters passed to the embedded `FileDropzone` and shown in the subtitle. |
| `MaxFileSizeBytes` | `long` | `26214400` (`25 MB`) | Maximum allowed file size in bytes; dropped files exceeding this threshold enter `UploadItemStatus.Error`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `UploadItemStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Queued` | `0` | File is validated and waiting in the queue before transfer begins. |
| `Uploading` | `1` | Transfer is actively progressing toward `100%`. |
| `Complete` | `2` | Transfer finished successfully (`Progress = 100`). |
| `Error` | `3` | Transfer failed or exceeded `MaxFileSizeBytes`; displays `ErrorMessage` and a `"Retry"` button. |

### `UploadFileItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to target row actions (`Start`, `Complete`, `Retry`, remove). |
| `Name` | `string` | `—` | File name displayed in the queue row. |
| `SizeBytes` | `long` | `—` | File size in bytes formatted as `B`, `KB`, or `MB`. |
| `Status` | `UploadItemStatus` | `—` | Current transfer lifecycle status (`Queued`, `Uploading`, `Complete`, or `Error`). |
| `Progress` | `double` | `—` | Completion percentage (`0` to `100`) bound to the row's `Progress` bar. |
| `ErrorMessage` | `string?` | `null` | Optional failure reason appended beside the formatted file size when `Status` is `Error`. |

## Related

- [File dropzone](/arc/file-dropzone): Standalone drag-and-drop file picker primitive without an upload queue.
- [Progress](/arc/progress): Linear progress indicator used inside each upload row.
- [Avatar upload](/arc/avatar-upload): Dedicated single-image avatar selector with crop/preview styling.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Media/FileUpload.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
