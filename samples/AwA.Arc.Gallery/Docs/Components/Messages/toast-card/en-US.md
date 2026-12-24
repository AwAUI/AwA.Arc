---
title: "Toast"
summary: "Standalone presentational and dismissible Arc toast notification card."
---

<Demo name="Playground" />

## When to use

`Toast` — Standalone presentational and dismissible Arc toast notification card.

- Use when you need standalone presentational and dismissible Arc toast notification card.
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

## Examples

### All five semantic tones

Compare Default, Info, Success, Warning, and Danger cards stacked in a notification feed.

<Demo name="All five semantic tones" />

## Anatomy and states

### Variants and sizes

- **`ToastTone`**: `Default`, `Success`, `Warning`, `Danger`, `Info`, `Loading`

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Standalone presentational & interactive Arc toast notification card usable directly in layouts, inline previews, or custom notification hosts independently of ToastStack.

## API reference

Public properties and callbacks on `Toast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Optional inline action button label. |
| `Description` | `string?` | `null` | Optional supporting description. |
| `Dismissible` | `bool` | `true` | Whether a close button is rendered on the toast. |
| `Icon` | `SvgDocument?` | `null` | Optional custom icon overriding the tone's default icon. |
| `Open` | `bool?` | `null` | Controlled visibility override. |
| `Title` | `string?` | `null` | Primary toast heading. |
| `Tone` | `ToastTone` | `Default` | Default, Info, Success, Warning, or Danger. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is clicked. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user clicks the dismiss button. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the stack container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ToastTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` |  |
| `Success` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |
| `Info` | `4` |  |
| `Loading` | `5` |  |

## Related

- [Alert](/arc/alert): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet package: `AwAUI.Arc`
