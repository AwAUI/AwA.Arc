---
title: "Card"
summary: "Modular Arc surface container with Header, Title, Description, Content and Footer slots."
---

<Demo name="Status Updates" />

## When to use

`Card` — Modular Arc surface container with Header, Title, Description, Content and Footer slots.

- Use as a semantic grouped surface with optional header, content, and footer regions.
- **Structured content grouping**: frame settings sections, summaries, and entity previews with consistent padding and elevation.
- **KPI and telemetry rows**: surface headline metrics, trend deltas, and live strips at the top of dashboards.
- **Helpful zero-data states**: turn empty tables or search misses into clear next steps with a focused call to action.

## When not to use

- Do not use a card merely to add a border; use Div with Arc surface tokens when no card semantics are needed.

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

<Card class="w-full max-w-md">
    <CardHeader>
        <CardTitle>Weekly digest</CardTitle>
        <CardDescription>Highlights from every team, every Friday.</CardDescription>
    </CardHeader>
    <CardContent>
        <text class="text-sm text-secondary">Active release: v0.1.0-rc4</text>
    </CardContent>
    <CardFooter class="justify-end">
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
        <Button Size="@ControlSize.Small">Deploy now</Button>
    </CardFooter>
</Card>
```

## Examples

### Elevated & Interactive

Toggle Elevated for raised shadow hierarchy and Interactive (or OnClick) for clickable card surfaces.

<Demo name="Elevated & Interactive" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Arc rounded-panel surface container with optional elevation and interactive hover treatment.

## API reference

Public properties and callbacks on `Card`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Elevated` | `bool` | `false` | Applies bg-surface-raised and shadow-raised instead of resting chrome. |
| `Interactive` | `bool` | `false` | Enables pointer cursor and hover border/shadow transitions. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Optional click handler; automatically enables interactive styling. |
| `Children` | `NodeList?` | `null` | Modular CardHeader, CardTitle, CardDescription, CardContent, and CardFooter slots. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the card container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Metric card](/arc/metric-card): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Metric ticker](/arc/metric-ticker): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- [Empty state](/arc/empty-state): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source

- `src/AwA.Arc.Primitives/Cards/Card.cs`
- NuGet package: `AwAUI.Arc`
