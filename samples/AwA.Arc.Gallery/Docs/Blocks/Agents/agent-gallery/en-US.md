---
title: "Agent gallery"
summary: "A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls."
---

<Demo name="Agent gallery" />

## When to use

`AgentGallery` presents a workspace catalog of pre-built AI agents alongside a live detail inspector. Users can filter by category (`All`, `Engineering`, `Operations`, `Revenue`, `Support`), search across agent names, summaries, and categories with inline match highlighting, sort by popularity or rating, and select any card to inspect its capabilities, required permissions, and sample prompts before installing or uninstalling it.

- **Workspace agent marketplace**: Let teams browse curated engineering, ops, revenue, and support agents and toggle installation in one view.
- **Permission transparency before installation**: Surface exact repository, alert channel, or CRM permissions alongside capabilities and example prompts before an admin installs an agent.
- **Catalog discovery with highlighted search**: Help users quickly spot matching terms across titles and summaries using `AiBlockParts.HighlightMatches`.

## When not to use

- **Configuring or authoring a custom agent**: Use [Agent builder](/arc/agent-builder) when users need to edit system instructions, switch models, toggle tools, and test responses in a sandbox.
- **Choosing a foundation model**: Use [Model picker](/arc/model-picker) or [Model card](/arc/model-card) when picking an LLM rather than installing a packaged agent.
- **Searching unstructured documents**: Use [Search results](/arc/search-results) or [Knowledge base](/arc/knowledge-base) when querying indexed passages rather than browsing installable agents.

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

<AgentGallery Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentGallery
{
    Class = "max-w-6xl",
}
```

### Anatomy and responsive layout

- **Header bar**: Displays the grid icon, `"Agent gallery"` title, subtitle, and a live badge showing the count of installed agents (`N installed`).
- **Filter and sort toolbar**: Category filter pills on the left (`All`, `Engineering`, `Operations`, `Revenue`, `Support`) paired with a `SearchField` (`Placeholder = "Filter agents..."`) and `Popular` / `Top rated` sort pills on the right.
- **Card grid (`lg:col-span-2`)**: Responsive 1-to-2-column grid of selectable agent cards showing the category badge, `Installed` status badge or compact install count (`BlockParts.FormatCompact`), highlighted name and summary, star rating, and capability count.
- **Detail inspector (`lg:col-span-1`)**: Displays the selected agent's category, name, summary, `Install agent` / `Uninstall agent` action button, `Capabilities` checklist, `Required permissions` list with lock glyphs, and `Sample prompts` cards. On narrow viewports below `lg`, the inspector stacks cleanly beneath the card grid.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning-subtle`

## Motion

- Agent cards transition border and background tints over `160ms var(--ease-arc-standard)` via `.arc-ai-card` when hovered or selected.
- Category and sort pills transition smoothly over `150ms` via `.arc-block-pill`.
- Search match highlights (`AiBlockParts.HighlightMatches`) update inline immediately as the query changes.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches transitions to `120ms` opacity fades without spatial transforms, and **Off** applies all state changes immediately.

## Accessibility and keyboard

- Category and sort pills use `type="button"` with `aria-pressed` to communicate the active selection.
- Every agent card renders as a focusable `button` (`type="button"`) with `:focus-visible` ring styling (`focus-visible:ring-2 focus-visible:ring-focus-ring`).
- Installing or uninstalling an agent updates a polite `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- Decorative icons (`Check`, `Lock`, `Download`, `Trash2`, `LayoutGrid`) are marked `aria-hidden="true"`, and installed status pairs a green dot badge with explicit `"Installed"` text.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across category pills, the search box, sort pills, agent cards, and the inspector's `Install agent` / `Uninstall agent` button. |
| `Enter` or `Space` | Activates the focused filter pill, selects the focused agent card into the inspector, or installs/uninstalls the active agent. |

## API reference

Public properties on `AgentGallery` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent builder](/arc/agent-builder): Configure instructions, models, tools, and knowledge sources beside a live test sandbox.
- [Model picker](/arc/model-picker): Choose among AI models with context window, latency, and pricing details.
- [Integrations](/arc/integrations): Browse and connect third-party workspace integrations.
- [Search results](/arc/search-results): Full-page search listing with filters and highlighted snippets.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentGallery.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
