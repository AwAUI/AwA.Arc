---
title: "CTA section"
summary: "A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner."
---

<Demo name="CTA section" />

## When to use

`CtaSection` — A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

- Use when you need a call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Split · Self-completing setup card

Watch Northwind create the workspace, import 214 issues, and invite 4 teammates automatically (or click Replay).

<Demo name="Split · Self-completing setup card" />

### Custom visual

Pass any custom Node into Visual to replace the default setup card inside the Split stage.

<Demo name="Custom visual" />

### Narrow container

Stacks actions full-width and tightens padding below 560px.

<Demo name="Narrow container" />

## Anatomy and states

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Faithful call-to-action block matching official `uiarc.dev/components/blocks/cta-section`: Centered with overlapping portrait faces, Split with the self-completing `Northwind` workspace setup card (`520 + i × 620ms` timeline, dashed→solid→green checkmark, progress line, staggered teammate avatars, and `Setting up` ↔ `Ready` swap), and Banner with smooth spring height collapse dismissal (`Smooth 0.40s`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `CtaSection`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Heading` | `string?` | `null` | Primary heading displayed by the component. |
| `IsDismissible` | `bool` | `false` | Shows dismiss button on Banner with smooth spring height collapse. |
| `IsSecondaryActionVisible` | `bool` | `true` | Controls whether the component is in the secondary action visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Note` | `string?` | `"No credit card required"` | Text value controlling the component's note content. |
| `PrimaryAction` | `CtaAction?` | `null` | Controls the primary action setting. |
| `SecondaryAction` | `CtaAction?` | `null` | Controls the secondary action setting. |
| `SetupWorkspace` | `string` | `"Northwind"` | Workspace name & initial mark on the Split setup card. |
| `ShowFaces` | `bool` | `true` | Controls whether the faces is visible. |
| `Subheading` | `string?` | `null` | Secondary heading displayed beneath the primary heading. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Variant` | `CtaVariant` | `Centered` | Centered, Split (with self-completing setup card), or Banner (dismissible). |
| `Points` | `IReadOnlyList<string>?` | `null` | Collection or structured points data consumed by the component. |
| `SetupSteps` | `IReadOnlyList<string>?` | `null` | Collection or structured setup steps data consumed by the component. |
| `Visual` | `Node?` | `null (setup card)` | Optional custom Node replacing the Split setup card. |
| `OnActionInvoked` | `Action<CtaActionEventArgs>?` | `null` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `OnDismiss` | `Action?` | `null` | Invoked when the dismiss event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<CtaSection>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CompletedSteps` | `int` | `not extracted` | Read-only completed steps state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CtaAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `ConfirmedLabel` | `string?` | `—` | Text data supplied by the consuming application. |

### `CtaActionEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `CtaAction` | `—` | Structured data supplied by the consuming application. |
| `IsPrimary` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsConfirmed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `CtaVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Centered` | `0` | Centered closing card with headline, description, two actions, overlapping faces, and note. |
| `Split` | `1` | Two-column layout with benefit checklist on the left and a self-completing workspace setup card on the right. |
| `Banner` | `2` | Compact single-row dismissible banner with smooth spring height collapse. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/CtaSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
