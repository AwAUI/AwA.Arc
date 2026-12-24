---
title: "Accordion"
summary: "Single or multi-open disclosure sections with rotating chevrons and clean dividers."
---

<Demo name="Default" />

## When to use

`Accordion` is a vertical column of headed disclosure rows whose panels open in place. It fits content that readers scan by heading and open only where relevant, keeping page length compact while preserving surrounding context.

- **Help center and billing FAQs**: answer questions such as "Can I change plans later?" or "How do refunds work?" so readers compare topics without leaving the page.
- **Settings pages with grouped explanations**: tuck detailed retention or SSO policy notes behind clear row titles while keeping primary toggles visible.
- **Checkout and order review**: present "Shipping address", "Payment method", and "Tax details" as compact rows that customers expand only when verifying or editing a section.
- **Developer documentation sidebars**: keep "Rate limits", "Pagination", and "Webhook retries" stacked alongside API references with concise paragraphs or code snippets inside each item.

## When not to use

- **A single standalone disclosure card** with a header, description, badge, and bordered surface: use [Expandable card](/arc/expandable-card), which presents a single card container with a clickable header bar.
- **Sibling views of the same data** such as "Overview", "Usage", and "Invoices" for one account: use [Tabs](/arc/tabs), which switches between peer panels via a tab list.
- **One long paragraph** that only needs a "Show more" toggle: use [Expandable text](/arc/expandable-text), or [Expandable content](/arc/expandable-content) for arbitrary rich blocks.
- **Sequential steps completed in order**: use [Stepper](/arc/stepper) to track progress through ordered stages.
- **Comparable or sortable tabular records**: use [Table](/arc/table) when columns must align across rows.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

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

<Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
    <AccordionItem Value="free-plan"
                   Title="What is included in the free plan?"
                   Subtitle="Projects, collaborators, and version history">
        <text>Unlimited projects, three collaborators, and seven days of version history.</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="Can I change plans later?">
        <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
    </AccordionItem>
    <AccordionItem Value="refunds" Title="How do refunds work?">
        <text>Annual plans can be refunded within 30 days of purchase.</text>
    </AccordionItem>
</Accordion>
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var openSection = new State<string>("free-plan");

new Accordion
{
    Value = openSection.Value,
    ValueChanged = next => openSection.Value = next,
    Collapsible = true,
    Class = "w-full max-w-xl",
    Children =
    [
        new AccordionItem
        {
            Value = "free-plan",
            Title = "What is included in the free plan?",
            Children = [new Text("Unlimited projects, three collaborators, and seven days of version history.")],
        },
        new AccordionItem
        {
            Value = "change-plans",
            Title = "Can I change plans later?",
            Children = [new Text("Yes. Plan changes apply immediately and the difference is prorated on your next invoice.")],
        },
    ],
};
```

## Examples

### Multiple

Set `Multiple="true"` (with `DefaultValues` or controlled `Values` + `ValuesChanged`) so users can keep several disclosure sections expanded simultaneously when comparing details side by side.

<Demo name="Multiple" />

## Anatomy and states

### Anatomy

1. **Root container** (`Accordion`): sets `data-orientation="vertical"` and top/bottom `border-y border-border` rules around the stacked items.
2. **Item wrapper** (`AccordionItem`): separates rows with `border-b border-border-subtle` (omitted on the last item) and reflects `data-state="open" | "closed"` plus optional `data-disabled="true"`.
3. **Header trigger** (`role="heading"` wrapping a native `<button type="button">`): renders `Title` (`text-sm font-medium text-foreground`), optional `Subtitle` (`text-xs text-secondary`), and a trailing 17 px `ChevronDown` glyph (`arc-chevron`) that rotates 180° when open.
4. **Collapsible panel** (`ArcSpringDisclosure`): wraps `Children` in a `role="region"` container (`pb-4 text-sm leading-relaxed text-secondary`) linked to its trigger via `aria-labelledby` and `aria-controls`.

### Controlled and uncontrolled state

- **Single-open mode** (`Multiple == false`): pass `Value` + `ValueChanged` for controlled ownership, or `DefaultValue` for uncontrolled state. When `Collapsible` is `true` (default), clicking the currently open trigger sets the value to `""` and closes all rows; when `Collapsible` is `false`, one item remains open.
- **Multi-open mode** (`Multiple == true`): pass `Values` + `ValuesChanged` for controlled ownership, or `DefaultValues` for uncontrolled state. Each item toggles independently in the active key list.
- **Item keys**: each `AccordionItem` resolves its key from `Value`, falling back to `Title`, then an auto-generated ID.
- **Disabled state** (`Disabled`): available on both `Accordion` (disabling the entire group) and individual `AccordionItem` rows; suppresses clicks, dims opacity to 40%, and removes pointer events.

### Best practices

- Put the most frequently asked question first and open it with `DefaultValue` when the page centers on a single topic, or leave `DefaultValue=""` for a dense FAQ index so all questions scan cleanly.
- Write `Title` as a clear sentence-case question or concise noun phrase; use `Subtitle` sparingly when an extra line of metadata helps distinguish similarly named sections.
- Avoid placing required legal notices or complex multi-field forms inside collapsed items where validation errors can remain hidden—use [Form](/arc/form) on the visible page instead.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Panel height animates through `ArcSpringDisclosure` using `ArcSpring.Smooth`, and the 17 px chevron rotates smoothly 180° via `.arc-chevron.rotate-180`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays smooth spring disclosure and chevron rotation, **Reduced** falls back to short crossfades without spatial travel, and **Off** snaps open and closed immediately.

## Accessibility and keyboard

- Each item header wraps a native `<button type="button">` inside `role="heading"`, exposing `aria-expanded` (`"true"` / `"false"`), `aria-controls`, and `data-state`.
- Each body renders as `role="region"` with `aria-labelledby` pointing to its trigger ID, `aria-hidden="true"` when closed, and `pointer-events-none` during collapse so hidden controls are not clickable.
- Provide a descriptive `aria-label` (via `Rest`) if you customize an item trigger with non-text content.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between enabled item triggers and any interactive elements inside open panels |
| `Enter` / `Space` | Expands or collapses the focused `AccordionItem` trigger |

## API reference

Public properties and callbacks on `Accordion`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Collapsible` | `bool` | `true` | Allows closing the currently open item in single-open mode. |
| `DefaultValue` | `string` | `""` | Initial expanded item key used in uncontrolled single-open mode. |
| `Disabled` | `bool` | `false` | Disables all items in the accordion and dims trigger contrast. |
| `Multiple` | `bool` | `false` | Allows multiple `AccordionItem` sections to remain open simultaneously. |
| `Value` | `string?` | `null` | Controlled expanded item key in single-open mode. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Initial expanded item keys used in uncontrolled multi-open mode. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled expanded item keys in multi-open mode. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked with the next key (or `""` when collapsed) in single-open mode. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked with the updated list of expanded keys in multi-open mode. |
| `Children` | `NodeList?` | `null` | `AccordionItem` children rendered inside the accordion. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public properties on `AccordionItem`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Unique item key matched against `Accordion.Value` / `Values` (falls back to `Title` or an auto ID). |
| `Title` | `string` | `""` | Primary heading text displayed on the clickable trigger row. |
| `Subtitle` | `string?` | `null` | Optional secondary line rendered below `Title` inside the trigger. |
| `Disabled` | `bool` | `false` | Disables this item independently even when the parent `Accordion` is enabled. |
| `Children` | `NodeList?` | `null` | Disclosure panel content revealed when the item is open. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the item container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the item root element. |

## Related

- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (`ExpandableClamp`) with fade mask and Read more toggle.
- [Tabs](/arc/tabs): Switch between sibling views of the same content without vertical stacking.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal, or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/Accordion.cs`
- NuGet package: `AwAUI.Arc`
