---
title: "Onboarding tour"
summary: "A corner checklist that flies to each part of the app and becomes the tour tooltip, with a progress ring and resume."
---

<Demo name="Onboarding tour" />

## When to use

`OnboardingTour` — A corner checklist that flies to each part of the app and becomes the tour tooltip, with a progress ring and resume.

- Use when you need a corner checklist that flies to each part of the app and becomes the tour tooltip, with a progress ring and resume.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.App` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`OnboardingTour` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive first-run onboarding tour block (`onboarding-tour`): a corner checklist shell with a spring progress ring and drawing checkmarks that physically flies and morphs into a target-anchored tour tooltip with an iris spotlight closing onto real `data-tour` controls inside the self-contained sample workspace app.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `dialog`, `progressbar`, `region`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-modal`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `OnboardingTour`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultCompleted` | `IReadOnlyList<string>?` | `null` | Step IDs already finished before the tour loads (merged with any step having Done). |
| `Steps` | `IReadOnlyList<TourStep>?` | `null` | Ordered tour steps targeting `data-tour` elements. Defaults to built-in workspace steps. |
| `OnProgress` | `Action<IReadOnlyList<string>>?` | `null` | Called with the ordered list of finished step IDs whenever a step completes. |
| `OnSkip` | `Action<string>?` | `null` | Called when the user skips the tour, receiving the step ID they left on. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TourStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Body` | `string` | `—` | Text data supplied by the consuming application. |
| `Target` | `string` | `—` | Text data supplied by the consuming application. |
| `Done` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Login](/arc/login): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](/arc/onboarding-illustration): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](/arc/otp-input): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](/arc/multi-step-form): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](/arc/two-factor-setup): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
