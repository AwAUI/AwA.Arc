---
title: "Splash screen"
summary: "Launch splash overlay with brand emblem, progress bar and optional auto-close."
---

<Demo name="Interactive launch sequence" />

## When to use

`SplashScreen` — Launch splash overlay with brand emblem, progress bar and optional auto-close.

- Use when you need launch splash overlay with brand emblem, progress bar and optional auto-close.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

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

### Indeterminate boot card

Pass Progress = null to display a continuous indeterminate progress bar when startup duration is unknown.

<Demo name="Indeterminate boot card" />

## Anatomy and states

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SplashScreen`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoCloseMs` | `int` | `0` | Optional auto-dismiss timeout in milliseconds. Values <= 0 disable auto-dismiss. |
| `DefaultOpen` | `bool` | `true` | Initial uncontrolled visibility (default true). |
| `Dismissible` | `bool` | `false` | Shows a Skip / Dismiss button when true. |
| `Fullscreen` | `bool` | `false` | Renders as a fixed viewport portal overlay. |
| `Icon` | `SvgDocument?` | `null` | Optional brand icon displayed inside the centered emblem badge. |
| `Open` | `bool?` | `null` | Controlled visibility of the splash screen. |
| `Progress` | `double?` | `null` | Determinate 0..100 progress, or indeterminate when null. |
| `StatusMessage` | `string?` | `"Initializing workspace..."` | Current loading status message displayed beneath the progress bar. |
| `Subtitle` | `string?` | `null` | Optional subtitle or version line. |
| `Title` | `string` | `"AwA.Arc"` | Primary product or application name. |
| `Logo` | `Node?` | `null` | Optional custom logo node overriding Icon. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the splash screen opens or closes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the splash surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source

- `src/AwA.Arc.Primitives/Overlays/SplashScreen.cs`
- NuGet package: `AwAUI.Arc`
