---
title: "Empty state"
summary: "Centered zero-data placeholder with muted icon badge, guidance and primary CTA."
---

<Demo name="First Use" />

## When to use

`EmptyState` — Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

- Use when you need centered zero-data placeholder with muted icon badge, guidance and primary CTA.
- **Structured content grouping**: frame settings sections, summaries, and entity previews with consistent padding and elevation.
- **KPI and telemetry rows**: surface headline metrics, trend deltas, and live strips at the top of dashboards.
- **Helpful zero-data states**: turn empty tables or search misses into clear next steps with a focused call to action.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

## Examples

### Zero Results

Provide custom button combinations via Actions when users need both a primary and secondary recovery path.

<Demo name="Zero Results" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `EmptyState`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Optional primary call-to-action button label. |
| `Description` | `string?` | `null` | Concise guidance explaining what appears here and how to populate it. |
| `Icon` | `SvgDocument?` | `ArcIcons.Inbox` | Lucide glyph shown inside the centered icon badge. |
| `Title` | `string?` | `null` | Primary empty-state headline. |
| `Actions` | `NodeList?` | `null` | Optional custom action buttons rendered alongside or instead of ActionLabel. |
| `OnAction` | `Action?` | `null` | Callback invoked when the primary call-to-action button is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Related

- [Card](/arc/card): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric card](/arc/metric-card): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Metric ticker](/arc/metric-ticker): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.

## Source

- `src/AwA.Arc.Primitives/Cards/EmptyState.cs`
- NuGet package: `AwAUI.Arc`
