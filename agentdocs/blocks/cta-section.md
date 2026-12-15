# CTA section

> A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.CtaSection`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/cta-section
- Canonical markdown: https://awaui.com/arc/blocks/cta-section.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need a call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new CtaSection();
var byName = BlockRegistry.Create("CtaSection");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Heading` | `string` | `"Ship polished interfaces in half the time"` | `set` | `configuration` | Primary heading displayed by the component. |
| `PrimaryCta` | `string` | `"Start building free"` | `set` | `configuration` | Text value controlling the component's primary cta content. |
| `SecondaryCta` | `string` | `"Browse blocks"` | `set` | `configuration` | Text value controlling the component's secondary cta content. |
| `Subheading` | `string` | `"Start with 145 accessible, NativeAOT-ready blocks backed by semantic design tokens."` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Call-to-action block supporting 3 variants (Centered, Split with interactive setup checklist card, and Dismissible Banner) with a live variant switcher.

## Accessibility and interaction

- Call-to-action block supporting 3 variants (Centered, Split with interactive setup checklist card, and Dismissible Banner) with a live variant switcher.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### CTA section

A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new CtaSection();
var byName = BlockRegistry.Create("CtaSection");
````

## Related

- [Site header](https://awaui.com/arc/blocks/site-header.md): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/CtaSection.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
