---
title: "Accordion"
summary: "Single or multi-open disclosure sections with rotating chevrons and clean dividers."
---

<Demo name="Default" />

## When to use

`Accordion` — Single or multi-open disclosure sections with rotating chevrons and clean dividers.

- Use for stacked sections that users can expand independently or as a single-open group.
- **Progressive disclosure**: keep long FAQs, inspector panels, or verbose copy concise until the user requests details.
- **Split workspace layouts**: let power users resize sidebars, previews, and code panes to fit their screen.
- **Bounded scrolling regions**: contain tall lists or logs inside fixed-height panels without breaking outer page layout.

## When not to use

- Use tabs when exactly one peer panel should be visible and expandable-card for one rich card detail region.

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

<Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
    <AccordionItem Value="free-plan" Title="What is included in the free plan?">
        <text>Unlimited projects, three collaborators and a week of version history.</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="Can I change plans later?">
        <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
    </AccordionItem>
    <AccordionItem Value="refunds" Title="How do refunds work?">
        <text>Annual plans can be refunded within 30 days.</text>
    </AccordionItem>
    <AccordionItem Value="nonprofits" Title="Do you offer discounts for nonprofits?">
        <text>Registered nonprofits and schools get 50% off every paid plan.</text>
    </AccordionItem>
</Accordion>
```

## Examples

### Multiple

Enable Multiple = true so users can keep several FAQ sections expanded simultaneously.

<Demo name="Multiple" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-controls`, `aria-expanded`, `aria-hidden`, `aria-labelledby`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Accordion`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Collapsible` | `bool` | `true` | Allows closing the currently open item in single-open mode. |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Multiple` | `bool` | `false` | Allows more than one AccordionItem to remain open at once. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Collection or structured default values data consumed by the component. |
| `Values` | `IReadOnlyList<string>?` | `null` | Collection or structured values data consumed by the component. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked after values changes; inspect the delegate signature for the updated value or event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/Accordion.cs`
- NuGet package: `AwAUI.Arc`
