---
title: "Empty state"
summary: "Centered zero-data placeholder with a muted icon badge, title, guidance copy, and primary or custom action buttons."
---

<Demo name="First Use" />

## When to use

`EmptyState` fills the space where a list, table, search result set, or workspace panel would sit when there is no data to render. Inside a dashed border panel (`border-dashed`), it presents a centered icon badge, headline, constrained guidance copy, and either a built-in primary CTA (`ActionLabel` / `OnAction`) or a custom row of recovery buttons (`Actions`), so users understand why the area is empty and what to do next.

- **First-use onboarding**: Show `"No projects yet"` with a primary `"New project"` action button where the project grid or table will live once the first record is created.
- **Zero results from search or filters**: Pair `ArcIcons.Search` with `"No matching components"` and custom `Actions` such as `"Reset filters"` and `"Browse docs"` so users recover in one click without retyping.
- **Completed queues with nothing pending**: Display `"All invoices are paid"` or `"Inbox zero"` with `ArcIcons.Check` and explanatory subtext—omitting action buttons altogether.
- **Scoped empty panels**: Drop `EmptyState` directly inside a [Card](/arc/card) body, sidebar tab, or split-pane detail view when only one sub-region has no items.

## When not to use

- **Data is still loading**: Use [Skeleton](/arc/skeleton) to preserve the shape of incoming rows or cards; showing an empty state while a request is in flight misleads users into thinking data is missing.
- **A request failed or a page with existing data has an error**: Use [Alert](/arc/alert) above the content so already-loaded data remains visible alongside retry instructions.
- **Transient confirmation feedback**: Use [Toast](/arc/toast) to confirm an action without replacing the main content area.
- **Structured item tiles with metadata and footers**: Use [Card](/arc/card) for actual records; an empty state is a placeholder, not a content item.
- **Full-page multi-scene empty state showcase**: Use [Empty states](/arc/empty-states) when you need a higher-level block preset across multiple application scenes.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Package"
            Title="No projects yet"
            Description="Projects keep your files, people and conversations in one place."
            ActionLabel="New project"
            OnAction="CreateProject" />
```

### C# component usage

```csharp
using AwA.Arc;

var empty = new EmptyState
{
    Icon = ArcIcons.Package,
    Title = "No projects yet",
    Description = "Projects keep your files, people and conversations in one place.",
    ActionLabel = "New project",
    OnAction = () => CreateProject(),
};
```

### Anatomy

`EmptyState` renders a centered column (`flex w-full flex-col items-center justify-center gap-2 rounded-panel border border-dashed border-border bg-surface px-6 py-12 text-center`) with `data-slot="arc-empty-state"`:

1. **Icon badge** (`Icon`): A 48 px (`size-12`) rounded-control box with `border-border bg-surface-muted text-secondary shadow-resting` holding a 20 px (`size-5`) SVG glyph. Defaults to `ArcIcons.Inbox` when `Icon` is `null`.
2. **Title** (`Title`): Optional headline (`text-base font-semibold leading-snug text-foreground`) rendered only when non-empty.
3. **Description** (`Description`): Optional supporting copy (`max-w-sm text-sm leading-relaxed text-secondary`), capped at `max-w-sm` so multi-line guidance stays easy to scan.
4. **Action row** (`ActionLabel` / `OnAction` and `Actions`): Optional centered flex-wrap row (`mt-2 flex flex-wrap items-center justify-center gap-2`). When `ActionLabel` is provided, `EmptyState` builds a primary accent pill button (`rounded-pill bg-accent text-accent-foreground`); any nodes in `Actions` render alongside or instead of it.

### Primary CTA vs. custom `Actions`

Use `ActionLabel` + `OnAction` for the common single-action case (`"New project"`, `"Import CSV"`). When the user needs both a primary and secondary path—such as clearing active search filters or opening documentation—leave `ActionLabel` unset and populate `Actions` with [Button](/arc/button) instances.

### Content guidelines

- **Title**: State the exact condition concisely without exclamation marks (`"No projects yet"`, `"No matching components"`, `"All checks passed"`).
- **Description**: Explain in one or two sentences why the view is empty or what populates it. Mention active filters if a query caused the empty view.
- **Action labels**: Use verb-noun pairs (`"New project"`, `"Reset filters"`) rather than generic labels like `"Submit"` or repeating the noun alone.

## Examples

### Zero Results

Provide custom button combinations via `Actions` when users need both a primary and secondary recovery path.

<Demo name="Zero Results" />

```xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Search"
            Title="No matching components"
            Description="No entries matched your active filters. Try clearing your query or browsing all categories."
            Actions="@recoveryActions" />

@code {
    NodeList recoveryActions =>
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => ResetFilters() },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ];
}
```

```csharp
var zeroResults = new EmptyState
{
    Icon = ArcIcons.Search,
    Title = "No matching components",
    Description = "No entries matched your active filters. Try clearing your query or browsing all categories.",
    Actions =
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => ResetFilters() },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ],
};
```

## Design tokens

Tokens referenced by `EmptyState`:

`--arc-background`, `--arc-surface`, `--arc-surface-muted`, `--arc-foreground`, `--arc-secondary`, `--arc-border`, `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-focus-ring`, `--arc-control-sm`, `--arc-radius-panel`, `--arc-radius-control`, `--arc-radius-pill`

## Motion

- `EmptyState` renders statically in layout so zero-data views appear immediately once a data fetch resolves to zero items, without distracting entry delays.
- The built-in primary CTA button applies smooth `transition-colors` feedback on hover (`bg-accent` to `bg-accent-strong`) while honoring `ArcThemeManager.MotionLevel` across Light and Dark appearances.

## Accessibility and keyboard

- The decorative icon glyph sets `aria-hidden="true"` and `pointer-events-none`, ensuring screen readers read `Title` and `Description` directly without redundant icon noise.
- `EmptyState` itself is non-focusable so `Tab` skips the container and lands directly on the built-in CTA button (`type="button"`) or any interactive controls passed to `Actions`.
- Built-in CTA buttons expose `focus-visible:ring-2 focus-visible:ring-focus-ring` and respond to `Enter` and `Space`. When adding icon-only buttons in `Actions`, provide a descriptive `aria-label`.
- Preserves semantic contrast via OKLCH theme tokens across Light, Dark, and High Contrast appearances.

## API reference

Public properties and callbacks on `EmptyState`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Icon` | `SvgDocument?` | `null` (`ArcIcons.Inbox`) | Lucide glyph rendered inside the centered 48 px icon badge; defaults to `ArcIcons.Inbox` when `null`. |
| `Title` | `string?` | `null` | Primary empty-state headline rendered below the icon badge. |
| `Description` | `string?` | `null` | Concise guidance copy (`max-w-sm`) explaining what appears here and how to populate it. |
| `ActionLabel` | `string?` | `null` | Optional label for the built-in primary accent pill CTA button. |
| `OnAction` | `Action?` | `null` | Callback invoked when the built-in `ActionLabel` button is clicked. |
| `Actions` | `NodeList?` | `null` | Optional custom action controls rendered in the centered action row alongside or instead of `ActionLabel`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root dashed container. |

## Related

- [Skeleton](/arc/skeleton): Placeholder shimmer shapes while content is still loading.
- [Alert](/arc/alert): Inline banner for errors or notices on pages that already show content.
- [Card](/arc/card): Modular surface container for populated records, settings, or previews.
- [Empty states](/arc/empty-states): Multi-scene empty-state block presets for application shells.

## Source

- `src/AwA.Arc.Primitives/Cards/EmptyState.cs`
- NuGet package: `AwAUI.Arc`
