---
title: "Attachment panel"
summary: "Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview."
---

<Demo name="Grouped attachment manager" />

## When to use

`AttachmentPanel` — Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

- Use when you need multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.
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
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-pressed`, `aria-selected`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `AttachmentPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Accepted format hint displayed inside the dropzone (e.g. `".pdf, .png, .xlsx"`). |
| `CategoryFilter` | `string?` | `null` | Controlled active category filter (`"All"` or empty shows every category). |
| `DefaultCategoryFilter` | `string` | `"All"` | Initial uncontrolled category filter. |
| `DefaultViewMode` | `AttachmentViewMode` | `AttachmentViewMode.List` | Initial uncontrolled view mode (default List). |
| `EmptyText` | `string` | `"No attachments yet."` | Empty state message displayed when no attachments match. |
| `EnableInlinePreview` | `bool` | `true` | When true (default), allows expanding inline preview for items with preview data when clicked. |
| `ErrorMessage` | `string?` | `null` | Optional panel-level error message displayed as an error state banner. |
| `GroupByCategory` | `bool` | `false` | Groups visible items beneath category headings. |
| `Multiple` | `bool` | `true` | Allows selecting or dropping multiple files (default true). |
| `ReadOnly` | `bool` | `false` | When true, disables adding, renaming, canceling, retrying, and deleting items. |
| `ShowCategoryFilter` | `bool` | `true` | Displays category filter chips. |
| `ShowDropzone` | `bool` | `true` | Shows the upload dropzone target. |
| `ShowViewToggle` | `bool` | `true` | Shows the List / Thumbnail view toggle in the header (default true). |
| `Title` | `string` | `"Attachments"` | Panel heading text (default `"Attachments"`). |
| `ViewMode` | `AttachmentViewMode?` | `null` | Controlled view layout mode (List or Thumbnail). |
| `Categories` | `IReadOnlyList<string>?` | `null` | Optional explicit category order for filter chips. Auto-derived from items when omitted. |
| `DefaultItems` | `IReadOnlyList<AttachmentItem>?` | `null` | Initial attachment list used in uncontrolled mode. |
| `Items` | `IReadOnlyList<AttachmentItem>?` | `null` | Controlled attachment list. Leave null for uncontrolled mode. |
| `CategoryFilterChanged` | `Action<string>?` | `null` | Callback invoked when the active category filter changes. |
| `ItemsChanged` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | Callback invoked whenever the attachment list changes (add, rename, delete, cancel, retry). |
| `OnBrowseClick` | `Action?` | `null` | Invoked when the user clicks the browse button or dropzone area. |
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
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `SizeBytes` | `long` | `—` | Numeric value supplied by the consuming application. |
| `ContentType` | `string?` | `—` | Text data supplied by the consuming application. |
| `Category` | `string?` | `—` | Text data supplied by the consuming application. |
| `Status` | `AttachmentStatus` | `—` | Structured data supplied by the consuming application. |
| `Progress` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ErrorMessage` | `string?` | `—` | Text data supplied by the consuming application. |
| `Url` | `string?` | `—` | Text data supplied by the consuming application. |
| `UploadedAt` | `string?` | `—` | Text data supplied by the consuming application. |
| `Thumbnail` | `Bitmap?` | `—` | Structured data supplied by the consuming application. |
| `PreviewText` | `string?` | `—` | Text data supplied by the consuming application. |
| `PreviewNode` | `Node?` | `—` | Structured data supplied by the consuming application. |
| `ResolvedCategory` | `string` | `—` | Text data supplied by the consuming application. |
| `HasInlinePreview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AttachmentStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` |  |
| `Uploading` | `1` |  |
| `Uploaded` | `2` |  |
| `Failed` | `3` |  |
| `Canceled` | `4` |  |

### `AttachmentViewMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `List` | `0` |  |
| `Thumbnail` | `1` |  |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Extras/Editors/AttachmentPanel.cs`
- NuGet package: `AwAUI.Arc`
