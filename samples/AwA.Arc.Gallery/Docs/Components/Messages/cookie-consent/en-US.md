---
title: "Cookie consent"
summary: "Privacy consent banner with Accept all, Reject optional and granular category toggles."
---

<Demo name="Interactive privacy consent & category preferences" />

## When to use

`CookieConsent` — Privacy consent banner with Accept all, Reject optional and granular category toggles.

- Use when you need privacy consent banner with Accept all, Reject optional and granular category toggles.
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

### Compact compliance banner

Customize Title, Description, and button labels for minimal two-category deployments.

<Demo name="Compact compliance banner" />

## Anatomy and states

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-checked`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `CookieConsent`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptAllLabel` | `string` | `"Accept all"` | Label for the primary accept-all CTA. |
| `CustomizeLabel` | `string` | `"Customize"` | Label for the customize preferences toggle. |
| `DefaultOpen` | `bool` | `true` | Initial uncontrolled visibility (default true). |
| `Description` | `string` | `"We use essential cookies to keep this app running smoothly and optional cookies to measure reliability."` | Supporting explanation copy. |
| `Open` | `bool?` | `null` | Controlled visibility of the consent banner. |
| `RejectOptionalLabel` | `string` | `"Reject optional"` | Label for the reject-optional CTA. |
| `SaveLabel` | `string` | `"Save preferences"` | Label for the save custom preferences button. |
| `Title` | `string` | `"We value your privacy"` | Banner title. |
| `Categories` | `IReadOnlyList<CookieConsentCategory>` | `DefaultCategories` | Configurable privacy categories (Required categories stay locked on). |
| `OnConsentSaved` | `Action<IReadOnlyDictionary<string, bool>>?` | `null` | Raised with final category selections. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when visibility changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the consent card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CookieConsentCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Banner title. |
| `Description` | `string` | `—` | Supporting explanation copy. |
| `Required` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Alert](/arc/alert): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent pill badge, CTA link and dismiss control.

## Source

- `src/AwA.Arc.Primitives/Messages/CookieConsent.cs`
- NuGet package: `AwAUI.Arc`
