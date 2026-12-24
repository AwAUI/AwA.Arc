---
title: "Card"
summary: "Modular Arc surface container with CardHeader, CardTitle, CardDescription, CardContent, and CardFooter slots, optional elevation, and interactive click states."
---

<Demo name="Status Updates" />

## When to use

`Card` is the primary grouped surface container in AwA.Arc for framing a coherent item—such as a project summary, release card, billing snapshot, or selectable workspace tile—inside consistent border, radius, padding, and shadow tokens. It pairs with modular slot components (`CardHeader`, `CardTitle`, `CardDescription`, `CardContent`, and `CardFooter`) so every card in a grid shares the same vertical rhythm without hand-tuning spacing on every screen.

- **Workspace and project grids**: Frame each project, environment, or repository with a title, short description, live status badge inside `CardContent`, and primary/secondary actions in `CardFooter`.
- **Settings and summary panels**: Separate configuration groups, release status blocks, or account overviews from the surrounding page canvas with `Elevated="true"` when a surface needs stronger visual hierarchy.
- **Selectable list or gallery tiles**: Enable `Interactive="true"` or attach `OnClick` when the entire surface acts as a clickable destination, applying pointer cursor, border emphasis, raised hover shadow, and keyboard focus rings automatically.
- **Modular record previews**: Combine `CardHeader` for identity, `CardContent` for compact metadata or progress indicators, and `CardFooter` for one or two trailing actions.

## When not to use

- **A single headline KPI with a trend delta pill**: Use [Metric card](/arc/metric-card), which aligns tabular figures, directional delta pills, corner icon badges, and an optional sparkline footer out of the box.
- **A blank list, filtered search miss, or onboarding placeholder**: Use [Empty state](/arc/empty-state), which provides a centered dashed frame, icon badge, balanced guidance copy, and a primary CTA.
- **Sections that expand and collapse inline**: Use [Expandable card](/arc/expandable-card) when users toggle extra details in place below a header.
- **Comparable multi-column records**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) when users scan and sort many attributes across aligned columns.
- **Modal confirmation or focused forms**: Use [Dialog](/arc/dialog) for blocking workflows that sit above the page rather than inside the layout flow.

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

### C# component usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var card = new Card
{
    Class = "w-full max-w-md",
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Weekly digest"] },
                new CardDescription { Children = ["Highlights from every team, every Friday."] },
            ],
        },
        new CardContent
        {
            Children = [new Text("Active release: v0.1.0-rc4") { Class = "text-sm text-secondary" }],
        },
        new CardFooter
        {
            Class = "justify-end",
            Children =
            [
                new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["View logs"] },
                new Button { Size = ControlSize.Small, Children = ["Deploy now"] },
            ],
        },
    ],
};
```

### Anatomy

`Card` is composed from a root container and five lightweight slot components defined in `AwA.Arc`:

1. **Root container (`Card`)**: Renders a vertical flex column (`flex flex-col rounded-panel border border-border text-foreground`) with resting (`bg-surface shadow-resting`) or raised (`bg-surface-raised shadow-raised`) surface tokens.
2. **`CardHeader`**: Vertical stack (`gap-1.5 px-6 pt-6 pb-3`) that groups the title row, optional trailing badges, and description.
3. **`CardTitle`**: Semantic heading (`Role.Heading`) styled at `text-lg font-semibold leading-tight tracking-tight text-foreground`.
4. **`CardDescription`**: Supporting muted subtitle (`text-sm leading-relaxed text-secondary`).
5. **`CardContent`**: Main body slot (`px-6 py-3`) for copy, status rows, tags, or nested controls.
6. **`CardFooter`**: Horizontal action bar (`flex items-center gap-3 px-6 pt-3 pb-6`). Add utility classes such as `justify-end` or `justify-between` via `Class` to align actions.

### Slots and composition

Every slot (`CardHeader`, `CardTitle`, `CardDescription`, `CardContent`, `CardFooter`) accepts `Class`, `Children`, and unmatched attributes via `Rest`, and merges utilities through `TailwindMerge` so custom padding, gaps, or background overrides never conflict with defaults. Omit any slot you do not need—for instance, a compact promo or selection card can use `CardHeader` alone without `CardContent` or `CardFooter`.

### Content guidelines

- **Title**: Keep titles to a concise noun phrase (`"Weekly digest"`, `"Atlas API"`) so grid columns stay visually aligned.
- **Description**: Limit supporting descriptions to one or two sentences that clarify purpose without repeating the title.
- **Footer actions**: Prefer one primary action and at most one secondary action per card footer; move bulk or multi-step editing into a dedicated view or [Dialog](/arc/dialog).

## Examples

### Elevated & Interactive

Toggle `Elevated` for raised shadow hierarchy (`bg-surface-raised shadow-raised`) and `Interactive` (or `OnClick`) for clickable card surfaces with hover border emphasis (`hover:border-border-strong hover:shadow-raised`) and `data-interactive="true"`.

<Demo name="Elevated & Interactive" />

```xml
@using AwA.Arc

<div class="grid w-full max-w-xl grid-cols-1 gap-4 sm:grid-cols-2">
    <Card Elevated="true">
        <CardHeader>
            <CardTitle>Elevated surface</CardTitle>
            <CardDescription>Uses bg-surface-raised and shadow-raised for floating emphasis.</CardDescription>
        </CardHeader>
    </Card>
    <Card Interactive="true" @onclick="SelectCard">
        <CardHeader>
            <CardTitle>Interactive card</CardTitle>
            <CardDescription>Hover to see border emphasis — click anywhere on this card.</CardDescription>
        </CardHeader>
    </Card>
</div>
```

```csharp
var elevated = new Card
{
    Elevated = true,
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Elevated surface"] },
                new CardDescription { Children = ["Uses bg-surface-raised and shadow-raised."] },
            ],
        },
    ],
};

var interactive = new Card
{
    Interactive = true,
    OnClick = _ => SelectCard(),
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Interactive card"] },
                new CardDescription { Children = ["Hover to see border emphasis."] },
            ],
        },
    ],
};
```

## Design tokens

Tokens referenced by `Card` and its slots:

`--arc-background`, `--arc-surface`, `--arc-surface-raised`, `--arc-foreground`, `--arc-secondary`, `--arc-border`, `--arc-border-strong`, `--arc-focus-ring`, `--arc-shadow-resting`, `--arc-shadow-raised`, `--arc-radius-panel`

## Motion

- `Card` surfaces remain stationary in layout to keep multi-card grids stable and readable across screen sizes.
- When `Interactive` or `OnClick` is set, pointer hover transitions border contrast (`--arc-border` to `--arc-border-strong`) and elevation shadow (`--arc-shadow-resting` to `--arc-shadow-raised`) without shifting layout geometry.
- Under reduced or disabled motion preferences (`ArcThemeManager.MotionLevel`), visual state changes apply immediately without relying on movement to convey interactivity.

## Accessibility and keyboard

- `CardTitle` renders with `Role.Heading`, giving assistive technology a structural landmark for each card in a grid.
- Interactive cards (`Interactive="true"` or `OnClick` set) apply `focus-visible:ring-2 focus-visible:ring-focus-ring` and `data-interactive="true"`. When an entire card acts as a trigger, supply `tabindex="0"` and a keyboard handler or place a primary `Button` / link inside `CardFooter` so keyboard users can reach and activate it cleanly.
- Avoid nesting an interactive card click handler around competing buttons without clear separation; keep card-level navigation separate from secondary footer actions, and pass `aria-label` via `Rest` whenever a footer icon button has no visible text.
- Preserves semantic contrast via OKLCH theme tokens across Light, Dark, and High Contrast appearances.

## API reference

Public properties and callbacks on `Card`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Elevated` | `bool` | `false` | Applies `bg-surface-raised` and `shadow-raised` instead of resting `bg-surface` and `shadow-resting`. |
| `Interactive` | `bool` | `false` | Enables `data-interactive="true"`, pointer cursor, hover border/shadow emphasis, and focus-visible ring classes. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Optional pointer click handler; setting it automatically enables interactive styling. |
| `Children` | `NodeList?` | `null` | Slot nodes rendered inside the card, typically `CardHeader`, `CardContent`, and `CardFooter`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the card container via `TailwindMerge`. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

Slot components included alongside `Card`:

| Type | Role / Slot | Properties | Description |
| --- | --- | --- | --- |
| `CardHeader` | `arc-card-header` | `Class`, `Children`, `Rest` | Top padded container (`px-6 pt-6 pb-3`) grouping title and description. |
| `CardTitle` | `arc-card-title` | `Class`, `Children`, `Rest` | Heading element (`Role.Heading`) styled for card titles. |
| `CardDescription` | `arc-card-description` | `Class`, `Children`, `Rest` | Muted secondary subtitle (`text-sm leading-relaxed text-secondary`). |
| `CardContent` | `arc-card-content` | `Class`, `Children`, `Rest` | Main body slot (`px-6 py-3`) for text, badges, or controls. |
| `CardFooter` | `arc-card-footer` | `Class`, `Children`, `Rest` | Horizontal bottom action row (`flex items-center gap-3 px-6 pt-3 pb-6`). |

## Related

- [Metric card](/arc/metric-card): KPI showcase tile with display figure, trend delta pill, icon badge, and optional sparkline footer.
- [Metric ticker](/arc/metric-ticker): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- [Empty state](/arc/empty-state): Centered zero-data placeholder with muted icon badge, guidance copy, and primary CTA.
- [Expandable card](/arc/expandable-card): Card surface that reveals secondary details in place beneath its header.
- [Card stack](/arc/card-stack): Interactive deck of cards for sequential triage with drag and keyboard support.

## Source

- `src/AwA.Arc.Primitives/Cards/Card.cs`
- NuGet package: `AwAUI.Arc`
