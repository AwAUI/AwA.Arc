---
title: "Attachment panel"
summary: "Multi-file attachment manager with per-file upload progress, cancel/retry hooks, list and thumbnail views, category filtering, inline rename, and preview."
---

<Demo name="Grouped attachment manager" />

## When to use

`AttachmentPanel` is a complete attachment workspace for forms, tickets, and document editors that need more than a bare drop target. It combines a drag-and-drop upload zone, a List / Thumbnail view toggle, category filter chips with optional category grouping, per-item upload progress bars, cancel and retry actions, inline file renaming, download triggers, and expandable inline previews.

- **Support tickets and contract workspaces**: collect signed PDFs, screenshots, and spreadsheets in one panel, automatically bucketed into `Documents`, `Images`, and `Spreadsheets` chips so reviewers can filter at a glance.
- **Resilient multi-file uploads**: surface per-file `Uploading` percentages, allow canceling an in-flight transfer via `OnCancelUpload`, and let users recover from `Failed` or `Canceled` items with `OnRetryUpload`.
- **Inline document inspection without leaving the page**: attach `PreviewText`, a decoded `Thumbnail` bitmap, or a custom `PreviewNode` to `AttachmentItem` so clicking a row expands its preview in place.
- **Review and audit views**: flip `ReadOnly` to `true` to hide the dropzone, rename, delete, cancel, and retry controls while keeping category filters, view toggling, downloads, and previews interactive.

## When not to use

- **Simple file picker + removable list with no progress, rename, or categories**: use [File dropzone](/arc/file-dropzone) for a lighter upload target paired with `DroppedFileInfo` rows.
- **Single circular profile photo with drag-pan and zoom cropping**: use [Avatar upload](/arc/avatar-upload).
- **Only a button that opens the system file dialog**: use [Button](/arc/button) wired to your own file picker call.
- **Inline attachments inside a live conversation stream**: use [Chat thread](/arc/chat-thread), which renders image galleries and file rows inside message bubbles.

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

<AttachmentPanel Title="Case Attachments"
                 Items="@_attachments.Value"
                 ItemsChanged="@(next => _attachments.Value = next)"
                 GroupByCategory="true"
                 Accept=".pdf, .png, .xlsx"
                 OnBrowseClick="@BrowseFiles"
                 OnCancelUpload="@CancelUpload"
                 OnRetryUpload="@RetryUpload"
                 OnDownload="@DownloadFile" />
```

### Imperative C# usage

```csharp
using AwA.Arc;

var items = new AttachmentItem[]
{
    new("a1", "contract.pdf", 245_000, "application/pdf",
        Status: AttachmentStatus.Uploaded, Progress: 100,
        PreviewText: "Signed master services agreement."),
    new("a2", "diagram.png", 88_000, "image/png",
        Status: AttachmentStatus.Uploading, Progress: 62),
    new("a3", "scan.jpg", 512_000, "image/jpeg",
        Status: AttachmentStatus.Failed, Progress: 30,
        ErrorMessage: "Network timeout"),
};

var panel = new AttachmentPanel
{
    DefaultItems = items,
    GroupByCategory = true,
    ShowCategoryFilter = true,
    ShowViewToggle = true,
    OnCancelUpload = item => CancelUpload(item),
    OnRetryUpload = item => RetryUpload(item),
    OnRename = (item, nextName) => RenameAttachment(item, nextName),
};
```

### Anatomy and layout

1. **Header bar**: displays a paperclip icon, `Title`, a tabular item count badge, the `List` / `Thumbnail` segmented view toggle (`ShowViewToggle`), and an `Add` action button when `!ReadOnly && OnBrowseClick is not null`.
2. **Dropzone** (`ShowDropzone`): a dashed target hidden in `ReadOnly` mode that highlights with `--arc-accent-subtle` during drag-over and converts dropped local files into `AttachmentItem` instances via `AttachmentItem.FromDroppedFile`.
3. **Error banner** (`ErrorMessage`): an optional panel-level alert strip with a `Retry` button wired to `OnRetryError`.
4. **Category filter bar** (`ShowCategoryFilter`): appears automatically when more than one category exists across `Items`. Explicit `Categories` control chip ordering; otherwise `ResolvedCategory` infers `Images`, `Media`, `Documents`, `Spreadsheets`, `Archives`, `Code`, or `Other`.
5. **List or Thumbnail view** (`ViewMode` / `DefaultViewMode`): renders rows with progress bars and action buttons in `List` mode, or visual cards in `Thumbnail` mode, optionally grouped under category headers when `GroupByCategory` is `true`.
6. **Inline preview drawer** (`EnableInlinePreview`): expands beneath an item when `HasInlinePreview` is `true` (`PreviewNode`, `Thumbnail`, or `PreviewText`).

### Interaction states

- **Controlled vs. uncontrolled state**: pass `Items` + `ItemsChanged`, `ViewMode` + `ViewModeChanged`, and `CategoryFilter` + `CategoryFilterChanged` for parent-owned state, or rely on `DefaultItems`, `DefaultViewMode`, and `DefaultCategoryFilter` for self-managed state.
- **Inline rename**: clicking Rename replaces the item title with an inline input that commits on `Enter` or blur and cancels on `Escape`, updating the item list and firing `OnRename`.
- **Read-only (`ReadOnly`)**: hides the dropzone and suppresses add, rename, cancel, retry, and delete actions while preserving filtering, view switching, downloads, and previews.
- **Panel error (`ErrorMessage`)**: displays a danger banner above the item list with an optional `OnRetryError` recovery button.

### Composition and shell properties

`AttachmentPanel` supports standard AwA.Arc shell properties: `Class` merges Tailwind/Arc utility classes onto the root container, `Rest` forwards unmatched attributes onto the root element, and callbacks follow standard C# delegate conventions (`Action`, `Action<AttachmentItem>`, `Action<AttachmentItem, string>`).

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Border and surface tints transition smoothly when dragging files over the dropzone or hovering action buttons.
- View-mode switches, category chip filtering, and inline preview expansion update cleanly without jarring layout shifts, honoring `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-pressed`, `aria-selected`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow` (for upload progress indicators).
- Header view-mode buttons sit inside a `Role.Group` container labeled `"View mode"` with pressed state exposed via `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest`) if you embed multiple `AttachmentPanel` instances on the same screen.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the view toggle, add button, category chips, and per-item action buttons. |
| `Enter` / `Space` | Activates the focused filter chip, toggle button, download, retry, cancel, or preview button. |
| `Enter` (while renaming) | Commits the updated attachment file name and invokes `OnRename`. |
| `Escape` (while renaming) | Cancels inline renaming and restores the original file name. |

## API reference

Public properties and callbacks on `AttachmentPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Accepted format hint displayed inside the dropzone (e.g. `".pdf, .png, .xlsx"`). |
| `CategoryFilter` | `string?` | `null` | Controlled active category filter (`"All"` or empty shows every category). |
| `DefaultCategoryFilter` | `string` | `"All"` | Initial uncontrolled category filter. |
| `DefaultViewMode` | `AttachmentViewMode` | `AttachmentViewMode.List` | Initial uncontrolled view mode (`List` or `Thumbnail`). |
| `EmptyText` | `string` | `"No attachments yet."` | Empty state message displayed when no attachments match. |
| `EnableInlinePreview` | `bool` | `true` | When true, allows expanding inline preview for items with preview data when clicked. |
| `ErrorMessage` | `string?` | `null` | Optional panel-level error message displayed as an error state banner. |
| `GroupByCategory` | `bool` | `false` | Groups visible items beneath category headings. |
| `Multiple` | `bool` | `true` | Allows selecting or dropping multiple files. |
| `ReadOnly` | `bool` | `false` | When true, disables adding, renaming, canceling, retrying, and deleting items. |
| `ShowCategoryFilter` | `bool` | `true` | Displays category filter chips when multiple categories exist. |
| `ShowDropzone` | `bool` | `true` | Shows the drag-and-drop upload zone. |
| `ShowViewToggle` | `bool` | `true` | Shows the List / Thumbnail view toggle in the header. |
| `Title` | `string` | `"Attachments"` | Panel heading text. |
| `ViewMode` | `AttachmentViewMode?` | `null` | Controlled view layout mode (`List` or `Thumbnail`). |
| `Categories` | `IReadOnlyList<string>?` | `null` | Optional explicit category order for filter chips. Auto-derived from items when omitted. |
| `DefaultItems` | `IReadOnlyList<AttachmentItem>?` | `null` | Initial attachment list used in uncontrolled mode. |
| `Items` | `IReadOnlyList<AttachmentItem>?` | `null` | Controlled attachment list. Leave null for uncontrolled mode. |
| `CategoryFilterChanged` | `Action<string>?` | `null` | Callback invoked when the active category filter changes. |
| `ItemsChanged` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | Callback invoked whenever the attachment list changes (add, rename, delete, cancel, retry). |
| `OnBrowseClick` | `Action?` | `null` | Invoked when the user clicks the Add button or dropzone area. |
| `OnCancelUpload` | `Action<AttachmentItem>?` | `null` | Invoked when the user cancels an in-flight upload. |
| `OnDelete` | `Action<AttachmentItem>?` | `null` | Invoked when the user deletes an attachment. |
| `OnDownload` | `Action<AttachmentItem>?` | `null` | Invoked when the user clicks Download for an attachment. |
| `OnFilesAdded` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | Invoked when new files are dropped onto the panel. |
| `OnPreview` | `Action<AttachmentItem>?` | `null` | Invoked when the user requests preview of an attachment. |
| `OnRename` | `Action<AttachmentItem, string>?` | `null` | Invoked when the user confirms renaming an attachment. |
| `OnRetryError` | `Action?` | `null` | Optional callback invoked when clicking Retry on the panel-level error state. |
| `OnRetryUpload` | `Action<AttachmentItem>?` | `null` | Invoked when the user retries a failed or canceled upload. |
| `ViewModeChanged` | `Action<AttachmentViewMode>?` | `null` | Callback invoked when the user switches between List and Thumbnail view. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AttachmentItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the attachment entry. |
| `Name` | `string` | `—` | File name displayed in the row or card and editable via inline rename. |
| `SizeBytes` | `long` | `—` | File size in bytes, formatted with `ArcFormatting.Bytes`. |
| `ContentType` | `string?` | `null` | Optional MIME type used for metadata display and category inference. |
| `Category` | `string?` | `null` | Optional explicit category name; inferred from `Name` / `ContentType` when omitted. |
| `Status` | `AttachmentStatus` | `Uploaded` | Current upload lifecycle state of the item. |
| `Progress` | `double` | `100.0` | Upload completion percentage (`0` to `100`) shown while `Uploading`. |
| `ErrorMessage` | `string?` | `null` | Optional failure reason displayed when `Status` is `Failed`. |
| `Url` | `string?` | `null` | Optional remote or local URL associated with the attachment. |
| `UploadedAt` | `string?` | `null` | Optional formatted timestamp shown in the item metadata line. |
| `Thumbnail` | `Bitmap?` | `null` | Optional decoded thumbnail bitmap rendered in thumbnail cards and inline previews. |
| `PreviewText` | `string?` | `null` | Optional text excerpt rendered in the expandable inline preview. |
| `PreviewNode` | `Node?` | `null` | Optional custom AwAUI node tree rendered in the expandable inline preview. |
| `ResolvedCategory` | `string` | `—` | Computed category (uses `Category` when set, otherwise inferred from file type). |
| `HasInlinePreview` | `bool` | `—` | True when `PreviewNode`, a non-disposed `Thumbnail`, or `PreviewText` is present. |

### `AttachmentStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Queued locally and waiting for upload to start. |
| `Uploading` | `1` | Upload is actively transferring; shows progress percentage and Cancel button. |
| `Uploaded` | `2` | Upload completed successfully and item is ready for preview or download. |
| `Failed` | `3` | Upload encountered an error; shows `ErrorMessage` and Retry button. |
| `Canceled` | `4` | Upload was canceled by the user; offers Retry to restart. |

### `AttachmentViewMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `List` | `0` | Compact vertical list rows with full metadata, progress bar, and inline actions. |
| `Thumbnail` | `1` | Responsive visual card grid prioritizing thumbnails and file-type icons. |

## Related

- [File dropzone](/arc/file-dropzone): Lightweight dashed drop target and removable file list for simpler upload forms.
- [Avatar upload](/arc/avatar-upload): Circular profile photo uploader with upload progress ring and interactive 256 px crop editor.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions, and composer.
- [Rich text viewer](/arc/rich-text-viewer): Lightweight read-only renderer for `RichTextDocument`, Markdown, HTML, and JSON.

## Source

- `src/AwA.Arc.Extras/Editors/AttachmentPanel.cs`
- `src/AwA.Arc.Extras/Editors/AttachmentPanel/AttachmentPanelTypes.cs`
- NuGet package: `AwAUI.Arc`
