---
title: "Knowledge base"
summary: "The documents an assistant can search: upload sample files, watch staged upload-parse-embed progress with chunk counts, advance, re-index or delete documents, and preview ranked retrieval passages with highlighted query matches."
---

<Demo name="Knowledge base" />

## When to use

`KnowledgeBase` gives operators a single workspace to manage indexed documents and verify what an assistant actually retrieves for a given question. The header summarizes how many documents are indexed and the total searchable vector chunks alongside an `Upload sample doc` button. Each document row tracks its ingestion stage (`Uploading` -> `Parsing` -> `Embedding` -> `Indexed`) with a live `ProgressBar`, file size, chunk count, relative timestamp, and `Advance`, `Re-index`, and delete controls. Beside the list, a `Retrieval preview` panel filters indexed passages by query, assigns relevance scores, and highlights matched terms inline using `AiBlockParts.HighlightMatches`.

- **Assistant and support bot source management**: Upload handbooks, SLAs, and runbooks while watching each file advance through ingestion to `Indexed`.
- **Retrieval debugging**: Test customer questions in the `Retrieval preview` search box to confirm which document passages match and how they rank.
- **Re-indexing and lifecycle cleanup**: Re-run parsing/embedding on stale documents (`Re-index`) or remove outdated files from the index.

## When not to use

- **General file storage without vector indexing**: Use [File upload](/arc/file-upload) or [File dropzone](/arc/file-dropzone) when files are stored rather than chunked and retrieved.
- **Chat message attachments**: Use [AI composer](/arc/ai-composer) or [Attachment panel](/arc/attachment-panel) for per-turn prompt attachments.
- **Full-page document search for end users**: Use [Search results](/arc/search-results) or [Vector search](/arc/vector-search) when browsing general search results without document ingestion management.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<KnowledgeBase Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new KnowledgeBase
{
    Class = "max-w-6xl",
}
```

### Anatomy and ingestion stages

- **Header bar**: Displays the database icon, `"Knowledge base"` title, live summary (`"{readyCount} of {total} documents indexed · {totalChunks} searchable vector chunks"`), and `Upload sample doc` primary button.
- **Documents column (`lg:col-span-3`)**: Lists each document card with file icon, name, metadata (`"{SizeLabel} · {Chunks} chunks · {UpdatedAt}"`), stage badge (`Uploading` at 28%, `Parsing` at 56%, `Embedding` at 82%, `Indexed` at 100%), an `Advance` button for in-flight stages or `Re-index` for ready documents, a delete icon button, and a `ProgressBar` while indexing is in progress.
- **Retrieval preview (`lg:col-span-2`)**: Features a `SearchField` (`Placeholder = "Test a retrieval query..."`), passage hit count, and ranked result cards showing the document name, `Score` badge (`0.94`, `0.88`, …), and excerpt with highlighted query terms (or an empty message when no indexed passages match).

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Ingestion progress bars animate width changes smoothly over `320ms var(--ease-arc-smooth)` via `.arc-block-bar` as documents step through `Uploading`, `Parsing`, and `Embedding`.
- Query match highlights update immediately as the user types in `Retrieval preview`.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** replaces bar width easing with `120ms` opacity fades, and **Off** snaps all progress and state updates immediately.

## Accessibility and keyboard

- Stage badges never rely on color alone: each badge combines a semantic tint, status dot, and explicit stage label (`Uploading`, `Parsing`, `Embedding`, `Indexed`).
- All action buttons (`Upload sample doc`, `Advance`, `Re-index`, delete) and the `SearchField` are keyboard-accessible with `:focus-visible` focus rings; decorative glyphs carry `aria-hidden="true"`.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces uploaded files, stage transitions, re-index requests, and deleted documents.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between `Upload sample doc`, each document's `Advance` / `Re-index` and delete buttons, and the `Retrieval preview` `SearchField`. |
| `Enter` or `Space` | Activates the focused upload, stage-advance, re-index, or delete button. |

## API reference

Public properties on `KnowledgeBase` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent builder](/arc/agent-builder): Attach knowledge sources directly inside an agent's configuration and test chat.
- [Vector search](/arc/vector-search): Focused vector retrieval inspection block.
- [Source cards](/arc/source-cards): Present retrieved citations and document excerpts alongside answers.
- [File upload](/arc/file-upload): Upload general files without RAG chunking or retrieval preview.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/KnowledgeBase.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
