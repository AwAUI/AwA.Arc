---
title: "Alert"
summary: "Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones."
---

<Demo name="Dismiss" />

## When to use

`Alert` — Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.

- Use when you need semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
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

<Alert Tone="@AlertTone.Success"
       Title="Domain verified"
       Description="Emails from acme.dev will now be delivered."
       Dismissible="true"
       OnDismiss="OnDismiss" />
```

## Examples

### Tones

Five semantic tones communicate neutral context, information, confirmation, caution, and errors.

<Demo name="Tones" />

## Anatomy and states

### Variants and sizes

- **`AlertTone`**: `Neutral`, `Info`, `Success`, `Warning`, `Danger`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Alert`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Optional supporting message beneath the title. |
| `Dismissible` | `bool` | `false` | When true, renders a dismiss button that hides the alert. |
| `Icon` | `SvgDocument?` | `Tone default` | Optional custom Lucide glyph overriding the default tone icon. |
| `Title` | `string?` | `null` | Optional bold heading displayed at the top of the alert. |
| `Tone` | `AlertTone` | `AlertTone.Neutral` | Semantic visual style: Neutral, Info, Success, Warning, or Danger. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user dismisses the alert. |
| `Children` | `NodeList?` | `null` | Optional custom body content rendered beneath the description. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AlertTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` |  |
| `Info` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

## Related

- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/Alert.cs`
- NuGet package: `AwAUI.Arc`
