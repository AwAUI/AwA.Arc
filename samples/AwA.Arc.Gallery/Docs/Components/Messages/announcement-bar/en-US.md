---
title: "Announcement bar"
summary: "Top-level release banner with accent pill badge, CTA link and dismiss control."
---

<Demo name="Remembered Dismissal" />

## When to use

`AnnouncementBar` — Top-level release banner with accent pill badge, CTA link and dismiss control.

- Use when you need top-level release banner with accent pill badge, CTA link and dismiss control.
- **Inline status communication**: highlight warnings, tips, maintenance notices, or validation summaries inside the page flow.
- **Transient action feedback**: confirm saves, copies, and background completions automatically without stealing focus.
- **Global announcements and consent**: present release highlights or privacy preferences clearly without obscuring primary workflows.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

<AnnouncementBar Badge="New"
                 Message="AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion."
                 ActionLabel="Read changelog"
                 OnAction="OpenChangelog"
                 Dismissible="true" />
```

## Examples

### Persistent Notice

Set Dismissible = false for critical maintenance or staging notices that should remain visible.

<Demo name="Persistent Notice" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `AnnouncementBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Optional inline action button label. |
| `Badge` | `string?` | `null` | Optional accent pill rendered before the announcement message. |
| `Dismissible` | `bool` | `true` | Displays a close button that hides the bar when clicked. |
| `Message` | `string?` | `null` | Main single-line announcement copy. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is clicked. |
| `OnDismiss` | `Action?` | `null` | Callback fired after the user dismisses the bar. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |

## Related

- [Alert](/arc/alert): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/AnnouncementBar.cs`
- NuGet package: `AwAUI.Arc`
