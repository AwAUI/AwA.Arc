---
title: "Hero section"
summary: "SaaS hero over an animated GradientMesh backdrop with a live switcher between Live Dashboard, Workflow Router, and Editorial Mesh stages."
---

<Demo name="Hero section" />

## When to use

A hero opens a landing page with a clear statement of what the product does alongside an immediate visual stage. `HeroSection` pairs customizable `Headline` and `Subheadline` copy over an animated `GradientMesh` backdrop with a built-in stage switcher across three `HeroSectionVariant` presentations—`LiveDashboard`, `WorkflowRouter`, and `EditorialMesh`—so visitors can explore product proof right inside the opening screen.

- **A platform product where the interface is the pitch**: `HeroSectionVariant.LiveDashboard` displays real-time session, conversion, and p95 latency KPI tiles above a live throughput `Sparkline`.
- **An automation or event-pipeline product**: `HeroSectionVariant.WorkflowRouter` renders a 4-stage `"Event Router Pipeline · order.paid"` graph (`Webhook Ingest`, `Schema Validate`, `Enrich Customer`, `Route & Notify`) where clicking any node or pressing `"Step event"` advances execution state (`Active`, `Done`, `Queued`).
- **A release or editorial showcase**: `HeroSectionVariant.EditorialMesh` pairs an edition banner (`"EDITION 04 · 2026"`) with compact metric highlights (`145+` blocks, `38 ms` NativeAOT startup).

## When not to use

- **An interactive issue-triage inbox hero**: Use [Aurora hero](/arc/hero-aurora) when you want an aurora mesh paired with a live issue-routing queue and `"Aurora motion"` toggle.
- **A hero whose sole goal is waitlist email capture**: Use [Hero signup](/arc/hero-signup), which centers on a validated email input, in-place confirmation, and avatar proof row.
- **The closing band of a landing page**: Use [CTA section](/arc/cta-section) at the end of a page; a hero opens the story.
- **Titles inside an application workspace**: Use [Page header](/arc/page-header) rather than a marketing hero inside app views.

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

<HeroSection Headline="The interface engine for ambitious software"
             Subheadline="Compose desktop-grade dashboards, automated workflows, and editorial launches from one shared C# token system." />
```

### Imperative C# usage

```csharp
var hero = new HeroSection
{
    Headline = "Ship native-speed interfaces from one C# codebase",
    Subheadline = "Compose dashboards, event pipelines, and editorial launches with shared OKLCH design tokens.",
    Class = "rounded-surface overflow-hidden",
};
```

## Anatomy and states

### Anatomy

1. **Header bar (`BlockParts.HeaderBar`)**: Displays `"Hero section"` with pill switcher buttons (`"Live Dashboard"`, `"Workflow Router"`, `"Editorial Mesh"`) to toggle `HeroSectionVariant` live.
2. **Mesh backdrop (`ArcGradientMesh`)**: Renders an animated `GradientMeshMode.Background` mesh (`#111827` base, Blue/Rose/Amber color stops, `Grain = 0.06`, `opacity-25`) behind the hero copy and stage.
3. **Headline & CTAs**: Displays an `"AwA.Arc Platform"` accent `Badge`, `Headline`, `Subheadline`, and `"Get started free"` / `"Read documentation"` action buttons.
4. **Interactive visual stage (`arc-mkt-glass`)**:
   - `LiveDashboard`: 3 KPI tiles (`Active Sessions`, `Conversion`, `Latency p95`) and a live request throughput `Sparkline` (`ShowArea = true`, `ShowEndDot = true`).
   - `WorkflowRouter`: `"Event Router Pipeline · order.paid"` with a `"Step event"` button and 4 clickable workflow cards (`01`–`04`) transitioning between `Done`, `Active`, and `Queued` badges.
   - `EditorialMesh`: Edition headline (`"Zero-compromise craft for desktop and web."`) paired with summary KPI tiles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-hero-section`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Animated mesh gradient**: `ArcGradientMesh` runs with `IsAnimated = true` across the hero surface, drifting smoothly behind the glass stage.
- **Interactive stage transitions**: Switching between `Live Dashboard`, `Workflow Router`, and `Editorial Mesh`, or stepping through workflow pipeline nodes, updates glass stage borders and badges immediately.

## Accessibility and keyboard

- **Interactive buttons & nodes**: Stage switcher pills, `"Get started free"`, `"Read documentation"`, and `"Step event"` use Arc `Button` / `BlockParts.PillButton` controls; workflow node cards respond to click events and display explicit text badges (`Active`, `Done`, `Queued`) rather than relying on color alone.
- **Contrast over glass**: Uses OKLCH `--arc-foreground` and `--arc-secondary` tokens over `--arc-surface` frosted panels for consistent readability in Light and Dark themes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the header stage switcher pills, primary/secondary hero buttons, and `"Step event"` button (in `WorkflowRouter` mode). |
| `Enter` / `Space` | Switches the active hero stage, activates hero CTAs, or advances the active workflow step. |

## API reference

Public properties on `HeroSection`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Headline` | `string` | `"The interface engine for ambitious software"` | Primary display headline shown above the interactive stage. |
| `Subheadline` | `string` | `"Compose desktop-grade dashboards, automated workflows, and editorial launches from one shared C# token system."` | Secondary descriptive copy displayed beneath `Headline`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HeroSectionVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LiveDashboard` | `0` | Glass stage displaying three KPI tiles and a live throughput `Sparkline`. |
| `WorkflowRouter` | `1` | Interactive 4-node `"Event Router Pipeline · order.paid"` graph with step controls. |
| `EditorialMesh` | `2` | Editorial edition banner paired with block count and NativeAOT startup KPI tiles. |

## Related

- [Aurora hero](/arc/hero-aurora): Full-screen aurora mesh hero with an interactive glass triage inbox.
- [Hero signup](/arc/hero-signup): Focused landing hero with headline, validated waitlist signup, and avatar proof over a dot-grid backdrop.
- [CTA section](/arc/cta-section): Centered, split, or dismissible banner call to action for closing a page.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/HeroSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
