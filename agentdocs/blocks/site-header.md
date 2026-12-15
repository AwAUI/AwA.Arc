# Site header

> A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.SiteHeader`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/site-header
- Canonical markdown: https://awaui.com/arc/blocks/site-header.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need a sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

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
var block = new SiteHeader();
var byName = BlockRegistry.Create("SiteHeader");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BrandName` | `string` | `"AwA.Arc"` | `set` | `configuration` | Product or brand name rendered by the component. |
| `PrimaryCta` | `string` | `"Get started"` | `set` | `configuration` | Text value controlling the component's primary cta content. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Sticky website header with brand mark, active nav links, interactive mega-menu dropdown panels, mobile menu drawer toggle, and primary CTA buttons.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

## Responsive and platform behavior

- A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- Sticky website header with brand mark, active nav links, interactive mega-menu dropdown panels, mobile menu drawer toggle, and primary CTA buttons.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Site header

A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new SiteHeader();
var byName = BlockRegistry.Create("SiteHeader");
````

## Related

- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](https://awaui.com/arc/blocks/cta-section.md): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteHeader.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
