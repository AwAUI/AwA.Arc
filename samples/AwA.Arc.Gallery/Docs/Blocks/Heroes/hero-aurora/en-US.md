---
title: "Aurora hero"
summary: "A full-screen hero over an animated GradientMesh aurora backdrop with headline, CTAs, and an interactive glass triage window routing incoming issues to teams."
---

<Demo name="Aurora hero" />

## When to use

`AuroraHero` opens a developer-tool, SaaS, or AI-workflow landing page with atmospheric aurora lighting and a live interactive product preview in one block. Four multi-stop `GradientMeshPoint` aurora ribbons drift behind the eyebrow badge, display headline, and CTAs, while an elevated glass triage window lets visitors route individual issues, auto-route the entire queue, or replay the queue on demand.

- **A flagship SaaS or developer-tool launch** where automated issue triage or routing is the core product pitch.
- **A dark-first or dual-theme landing page** needing layered `GradientMesh` depth with an inline `"Aurora motion"` toggle.
- **An interactive hero showcase** where visitors can click individual `"Route"` buttons or `"Auto-route all"` and immediately observe routed counts and screen reader announcements.

## When not to use

- **A hero with switchable dashboard, workflow router, and editorial variants**: Use [Hero section](/arc/hero-section) when you want visitors or pages to switch between `LiveDashboard`, `WorkflowRouter`, and `EditorialMesh` stages.
- **A landing hero focused solely on waitlist email capture**: Use [Hero signup](/arc/hero-signup), which pairs a headline with a validated waitlist input and avatar social proof over a dot-grid backdrop.
- **More than one hero on the same landing page**: `AuroraHero` drives an animated `GradientMesh` background intended as the opening band of a page.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<AuroraHero Eyebrow="INTRODUCING ARC TRIAGE"
            Headline="Route every issue before your team wakes up"
            Subheadline="Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds." />
```

### Imperative C# usage

```csharp
var hero = new AuroraHero
{
    Eyebrow = "AUTONOMOUS TRIAGE · V2",
    Headline = "Every incoming report finds its owning team",
    Subheadline = "Classify, prioritize, and assign production issues in milliseconds.",
    Class = "rounded-surface overflow-hidden",
};
```

## Anatomy and states

### Anatomy

1. **Aurora backdrop (`ArcGradientMesh`)**: Renders a `GradientMeshMode.Background` mesh over `#0B1120` (`Grain = 0.08`, `opacity-35`) with four color stops (Cyan, Indigo, Emerald, Violet), toggled live by the `"Aurora motion"` `Switch`.
2. **Header & copy block**: Displays an accent `Badge` with a status dot for `Eyebrow`, the `"Aurora motion"` `Switch`, the display `Headline`, `Subheadline`, and primary/secondary action buttons (`"Start free trial"` routes all queued issues; `"Replay queue"` resets the queue to only `ARC-841` routed).
3. **Glass triage window (`arc-mkt-glass`)**: Displays the inbox header with a live `"N / 4 routed"` counter badge, an `"Auto-route all"` button, and four `AuroraTriageItem` rows (`ARC-841` through `ARC-844`) showing issue ID, title, priority badge (`Urgent` = `Danger`, `High` = `Warning`, `Medium`/`Low` = `Secondary`), owning team badge, and a per-row `"Route"` / `"Routed ✓"` toggle button.
4. **Live region (`BlockAnnouncer`)**: Announces individual routing toggles (`"Routed ARC-842 to Design"`), bulk auto-routing, and queue resets.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-hero-aurora`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Animated aurora mesh**: `GradientMesh.IsAnimated` starts enabled (`true`) and drifts across the hero backdrop; toggling the `"Aurora motion"` `Switch` freezes or resumes mesh animation immediately.
- **Interactive state updates**: Routing individual items, clicking `"Start free trial"` / `"Auto-route all"`, or resetting via `"Replay queue"` updates row badges and the routed counter badge immediately.

## Accessibility and keyboard

- **Live status announcements**: A `BlockAnnouncer` region announces routing changes, bulk auto-routing, and queue resets to assistive technology.
- **Semantic badges & controls**: Priority and team metadata use `Badge` components with distinct text labels alongside color tones, and all triggers use Arc `Button` and `Switch` controls.
- **High-contrast tokens**: Preserves readable contrast over the translucent glass container across Light and Dark appearances.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the `"Aurora motion"` switch, `"Start free trial"`, `"Replay queue"`, `"Auto-route all"`, and each row's `"Route"` / `"Routed ✓"` button. |
| `Enter` / `Space` | Toggles `"Aurora motion"` or activates the focused action or row route button. |

## API reference

Public properties on `AuroraHero`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"INTRODUCING ARC TRIAGE"` | Small leading text displayed inside the accent badge above the headline. |
| `Headline` | `string` | `"Route every issue before your team wakes up"` | Primary display headline copy rendered above the triage window. |
| `Subheadline` | `string` | `"Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds."` | Secondary descriptive copy beneath the headline. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AuroraTriageItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Monospace issue key displayed at the start of the triage row (e.g. `"ARC-841"`). |
| `Title` | `string` | `—` | Issue summary text displayed inside the triage row. |
| `Team` | `string` | `—` | Owning engineering or design team name shown in an outline `Badge`. |
| `Priority` | `string` | `—` | Priority label (`"Urgent"`, `"High"`, `"Medium"`, or `"Low"`) mapped to semantic `BadgeVariant` tones. |
| `Routed` | `bool` | `false` | Whether the issue has been routed to its owning team (`"Routed ✓"` vs `"Route"`). |

## Related

- [Hero section](/arc/hero-section): SaaS hero with switchable Live Dashboard, Workflow Router, and Editorial Mesh stages.
- [Hero signup](/arc/hero-signup): Focused landing hero with headline, validated waitlist signup, and avatar proof over a dot-grid backdrop.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/AuroraHero.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
