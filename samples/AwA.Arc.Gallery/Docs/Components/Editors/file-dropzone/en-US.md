---
title: "File dropzone"
summary: "Dashed upload target with drag-and-drop handling, browse trigger, and removable file list formatted with ArcFormatting.Bytes."
---

<Demo name="Upload" />

## When to use

`FileDropzone` is a focused attachment field for forms and settings cards that need a drag-and-drop target, an optional `Browse files` button (`OnBrowseClick`), and a clean list of selected files showing file names, MIME types, byte sizes formatted with `ArcFormatting.Bytes`, and per-row remove buttons.

- **Invoice, receipt, or asset forms**: let users drop multiple files onto a dashed card and remove unwanted entries before submitting the form.
- **Single-document intake** (`Multiple = false`): configure a dedicated single-file drop target for signed PDFs or CSV imports where dropping a new file replaces the previous selection.
- **Clear upfront format guidance**: use `Accept`, `Title`, and `Subtitle` so users see allowed extensions and limits before dragging files over the target.
- **Controlled or uncontrolled ownership**: bind `Files` + `FilesChanged` when a parent state owns the selected list, or leave `Files` null to let `FileDropzone` manage dropped files internally.

## When not to use

- **Per-file upload progress bars, cancel/retry buttons, category filters, list/thumbnail toggle, or inline rename**: use [Attachment panel](/arc/attachment-panel).
- **Circular profile picture with pan-and-zoom cropping**: use [Avatar upload](/arc/avatar-upload).
- **Only a button that opens the system file dialog without a drop area or file list**: use [Button](/arc/button).
- **Freehand signature capture**: use [Signature pad](/arc/signature-pad).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<FileDropzone Files="@_files.Value"
              FilesChanged="@(next => _files.Value = next)"
              Accept=".json, .webp, .svg, .pdf"
              Multiple="true"
              OnBrowseClick="@AttachSampleFile" />

@code {
    readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
        new DroppedFileInfo[]
        {
            new("design-tokens.json", 18_420, "application/json"),
            new("hero-preview.webp", 284_910, "image/webp"),
        });
}
```

### Imperative C# usage

```csharp
using AwA.Arc;

IReadOnlyList<DroppedFileInfo> files =
[
    new("design-tokens.json", 18_420, "application/json"),
    new("hero-preview.webp", 284_910, "image/webp"),
];

var dropzone = new FileDropzone
{
    Files = files,
    FilesChanged = next => files = next,
    Accept = ".json, .webp, .png, .pdf",
    Multiple = true,
    OnBrowseClick = () => OpenFilePicker(),
};
```

### Single file

Set `Multiple = false` and customize `Title` and `Subtitle` when only one document should be attached (for example, a signed PDF contract). Dropping a new file replaces the current selection instead of appending.

<Demo name="Single file" />

### Anatomy and behavior

1. **Drop target region** (`Role.Region`): a dashed container (`border-2 border-dashed rounded-panel`) showing a cloud-upload icon badge, `Title` (defaults to `"Drop files here or click to browse"` when `Multiple` is true, or `"Drop a file here or click to browse"` when false), `Subtitle` (defaults to `"Accepted formats: {Accept}"` or upload prompt), and an optional `Browse files` button when `OnBrowseClick` is provided.
2. **Drag-over state**: `OnDragEnter` and `OnDragOver` highlight the dropzone border and badge with `--arc-accent` and `--arc-accent-subtle` (`data-drag-over="true"`).
3. **File list** (`Role.List`, `AriaLabel="Selected files"`): appears below the drop area once one or more `DroppedFileInfo` entries are present, displaying each file's icon, truncated name, formatted `SizeBytes` + `ContentType`, and an accessible `"Remove {file.Name}"` button.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Border color and upload icon badge backgrounds transition smoothly via CSS color transitions when files are dragged over the drop target or when hovering buttons, honoring `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Semantic roles**: `region` (drop target labeled by `Title`), `list` (`"Selected files"`), `listitem` (each file row).
- **ARIA attributes**: `aria-label` on the drop region, file list, and each `"Remove {file.Name}"` icon button.
- Because `OnBrowseClick` renders a dedicated `<button type="button">Browse files</button>` inside the drop region, keyboard users can focus and trigger browsing directly without relying on drag-and-drop.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the `Browse files` button and each file row's Remove button. |
| `Enter` / `Space` | Activates `Browse files` or removes the focused file row. |

## API reference

Public properties and callbacks on `FileDropzone`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Accepted file extensions or MIME filter shown in the hint (e.g. `".png, .jpg, .pdf"`). |
| `Multiple` | `bool` | `true` | Allows accumulating multiple dropped files when true; replaces existing file when false. |
| `Subtitle` | `string?` | `null` | Secondary hint line displayed beneath the heading. |
| `Title` | `string?` | `null` | Custom dropzone heading text. |
| `Files` | `IReadOnlyList<DroppedFileInfo>?` | `null` | Controlled file list. Leave null for uncontrolled mode. |
| `FilesChanged` | `Action<IReadOnlyList<DroppedFileInfo>>?` | `null` | Callback fired whenever files are dropped or removed. |
| `OnBrowseClick` | `Action?` | `null` | Shows a `Browse files` button and handles drop area clicks. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Supporting types

### `DroppedFileInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | File name displayed in the selected file row. |
| `SizeBytes` | `long` | `—` | File size in bytes, formatted via `ArcFormatting.Bytes`. |
| `ContentType` | `string?` | `null` | Optional MIME type displayed alongside the formatted byte size. |

## Related

- [Attachment panel](/arc/attachment-panel): Full attachment manager with per-file upload progress, cancel/retry hooks, category chips, list/thumbnail toggle, rename, and inline preview.
- [Avatar upload](/arc/avatar-upload): Circular profile photo uploader with radial progress ring and 256 px cropper.
- [Signature pad](/arc/signature-pad): Freehand vector signature capture with SVG and PNG export.
- [Button](/arc/button): Standard trigger button when only a file dialog is needed.

## Source

- `src/AwA.Arc.Extras/Editors/FileDropzone.cs`
- NuGet package: `AwAUI.Arc`
