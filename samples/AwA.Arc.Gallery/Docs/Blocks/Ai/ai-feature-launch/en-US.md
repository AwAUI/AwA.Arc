---
title: "AI feature launch"
summary: "An in-product announcement card for a new AI capability: a multi-frame interactive preview you can pause or step through, capability highlights, a Try now button, and a dismiss flow that captures why."
---

<Demo name="AI feature launch" />

## When to use

`AiFeatureLaunch` announces a new AI capability directly inside the product where people work. It pairs a `"New"` badge and feature headline with an interactive 3-frame preview stage (pause/resume, step dots, and **Next frame** controls), a 3-column highlight grid, a **Try now** call to action, and a **Dismiss** flow that captures structured user feedback before collapsing into a restorable summary.

- **Contextual feature rollout**: introduce a capability like inline rewriting right above an editor or workspace view where it delivers immediate value.
- **Discovering quiet capabilities**: spotlight underused AI workflows with a concrete prompt-to-diff preview instead of a static changelog entry.
- **Collecting opt-out intent**: let users dismiss an announcement while recording whether it is irrelevant, wanted later, or already handled by an external tool.

## When not to use

- **System warnings, incidents, or billing alerts**: use [Alert](/arc/alert) or [Announcement bar](/arc/announcement-bar) for operational notices rather than feature invitations.
- **Full multi-step workspace onboarding**: use [AI setup wizard](/arc/ai-setup-wizard) or [Multi-step form](/arc/multi-step-form) when admins must configure providers, keys, and privacy scopes.
- **Long release histories across multiple versions**: use [Changelog feed](/arc/changelog-feed) instead of stacking multiple launch cards.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-2xl">
    <AiFeatureLaunch Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var launch = new AiFeatureLaunch
{
    Class = "max-w-2xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiFeatureLaunch");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the sparkles glyph, `"Introducing Inline AI Rewrite"` title, subtitle, and an accent `"New"` `Badge`.
- **Interactive preview stage**: displays one of three walkthrough frames (`"1 · Select passage"`, `"2 · Describe edit"`, `"3 · Review inline diff"`, starting on frame 3), **Pause** / **Resume** toggle, **Next frame** advance button, prompt/result boxes, and `Step 1`–`Step 3` pill buttons. When unpaused and not dismissed, frames auto-advance every `1800ms` under **Full** motion.
- **Highlights grid**: renders three capability tiles (`Word-level diffs`, `Workspace grounded`, `Zero data retention`) in a responsive `grid-cols-1 sm:grid-cols-3` layout.
- **Footer actions & dismiss reasons**: pairs **Try now** (toggles to **Enabled in editor** with a check icon) and **Dismiss** (expands three reason pills: `"Not relevant to my workflow"`, `"Remind me next week"`, `"Already using an external tool"`). Choosing a reason collapses the card into an `"Announcement dismissed"` state with a **Restore preview** button.

### Composition and shell properties

`AiFeatureLaunch` wraps `BlockParts.Shell("arc-block-ai-feature-launch", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Step indicator pills and dismiss-reason pills use `.arc-block-pill` `150ms` transitions; the card shell uses `.arc-block-card` transition tokens, and the preview stage schedules `1800ms` auto-advance ticks under **Full** motion.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions and auto-loops preview frames, **Reduced** falls back to `120ms` opacity fades without spatial transforms, and **Off** updates immediately. Under **Reduced** and **Off**, the background frame timer is disabled and clicking **Resume** advances one frame immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce preview pause/resume (`"Preview paused."`, `"Preview resumed."`), activation (`"Inline AI Editor enabled for this workspace."`), and dismissal reason selection.
- **Pressed state & icons**: step and reason pills set `type="button"` and `aria-pressed="true|false"` with `focus-visible:ring-2`; decorative glyphs set `aria-hidden="true"`.
- **Keyboard flow**: `Tab` reaches **Pause**/**Resume**, **Next frame**, step pills, **Try now**, **Dismiss**, reason pills, and **Restore preview** in reading order.

## Responsive behavior

- Highlight tiles stack into a single column below `640px` and expand to 3 columns from `sm` upward (`grid-cols-1 sm:grid-cols-3`).
- Stage controls and footer action rows use `flex-wrap` so buttons wrap cleanly inside narrow cards or sidebars.

## API reference

Public properties and callbacks on `AiFeatureLaunch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI inline edit](/arc/ai-inline-edit): The full interactive inline word-diff rewrite experience previewed inside this launch card.
- [AI setup wizard](/arc/ai-setup-wizard): Five-step admin onboarding flow for enabling AI across a workspace.
- [Announcement bar](/arc/announcement-bar): Full-width top banner for concise release or status notices.
- [Changelog feed](/arc/changelog-feed): Chronological product release feed when announcing multiple updates together.
- [Card](/arc/card): Base surface primitive for building custom promotional or informational containers.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiFeatureLaunch.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
