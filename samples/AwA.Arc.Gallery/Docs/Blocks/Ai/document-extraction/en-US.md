---
title: "Document extraction"
summary: "Side-by-side document extraction reviewer linking highlighted source spans in a document pane to editable typed form fields, confidence badges, a Needs review filter, and a live JsonViewer output tab."
---

<Demo name="Document extraction" />

## When to use

`DocumentExtraction` turns unstructured documents into structured fields while keeping human verification effortless. It places clickable source text spans (`invoice-0418.pdf`) on the left alongside a two-tab inspector (`Typed form` and `JSON output`) on the right, highlighting the active field across both panes, flagging low-confidence values (`< 85%`) for review, and updating the live `JsonViewer` output as values are edited or verified.

- **Invoice, receipt, and contract intake**: inspect extracted vendor names, invoice numbers, due dates, subtotals, tax amounts, and totals side by side with the exact source snippet.
- **Confidence-gated human review**: filter straight to unverified fields under `85%` confidence using the **Needs review** pill, verify each item individually, or click **Accept all** in the header.
- **Schema-aligned JSON verification**: edit any extracted field in `Typed form` and switch to `JSON output` to inspect the updated serialized payload in `JsonViewer`.

## When not to use

- **Conversational Q&A over a document**: use [AI side panel](/arc/ai-side-panel) or [AI chat](/arc/ai-chat) when users ask open-ended questions or review prose rewrites rather than structured key-value fields.
- **Inline prose rewriting**: use [AI inline edit](/arc/ai-inline-edit) for paragraph-level copy editing.
- **Read-only JSON inspection without a source document**: use [JSON viewer](/arc/json-viewer) on its own.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl">
    <DocumentExtraction Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var extraction = new DocumentExtraction
{
    Class = "max-w-5xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("DocumentExtraction");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the scan-text glyph, `"Document extraction"` title, subtitle, and an **Accept all (`N`)** primary button (transitions to disabled **"All verified"** once zero unverified low-confidence fields remain).
- **Source document pane (`lg:col-span-2` left column)**: displays `"Source document · invoice-0418.pdf"` with clickable source snippet rows; selecting a span synchronizes `_activeKey` with the form on the right, while unverified spans below `85%` confidence retain a warning highlight.
- **Inspector pane (`lg:col-span-2` right column)**: combines `Tabs` (`Typed form`, `JSON output`) with a **Needs review** filter pill displaying the count of unverified fields under `85%` confidence:
  - **`Typed form`**: renders each `ExtractedField` card with its label, confidence `Badge` (`Verified · 99%` or `Review · 71%`), per-field **Verify** button when unverified, and an editable `Input` whose changes immediately flow into the JSON output.
  - **`JSON output`**: mounts `JsonViewer` (`InitialExpandDepth = 2`) rendering live properly escaped JSON built from `_fields`.

### Composition and shell properties

`DocumentExtraction` wraps `BlockParts.Shell("arc-block-document-extraction", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning-subtle`

## Motion

- Source snippet buttons and extracted field cards use `transition-colors` for smooth highlight feedback when switching `_activeKey`; filter pills use `.arc-block-pill` (`150ms`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to short opacity fades without spatial transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce per-field verification (`"Verified Due date."`) and bulk acceptance (`"Verified all extracted fields."`).
- **Non-color confidence indicators**: every field pairs colored borders/badges with explicit text (`Verified · 99%`, `Review · 71%`, and `Needs review` pill count) plus `ShowDot = true` indicators.
- **Keyboard flow**: `Tab` moves through **Accept all**, source snippet `<button type="button">` rows, `TabsTrigger` tabs, the **Needs review** pill (`aria-pressed`), and each field's **Verify** button and `Input`.

## Responsive behavior

- Uses `grid-cols-1 lg:grid-cols-2`: below `1024px` (`lg`), the source document pane stacks cleanly above the `Typed form` / `JSON output` inspector; on large screens they sit side by side.
- Header controls and the `Tabs` + **Needs review** toolbar use `flex-wrap` so tabs and counts never clip on narrow screens.

## API reference

Public properties and callbacks on `DocumentExtraction`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI side panel](/arc/ai-side-panel): Split document reader paired with an assistant for Q&A and prose edits.
- [JSON viewer](/arc/json-viewer): Expandable structured JSON inspector embedded in the output tab.
- [AI answer](/arc/ai-answer): Article-style cited response when output is prose rather than typed fields.
- [Form](/arc/form): General structured form layout without side-by-side document span linking.
- [File upload](/arc/file-upload): Upload documents prior to running an extraction pass.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/DocumentExtraction.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
