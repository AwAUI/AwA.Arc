---
title: "Reactions"
summary: "Pill reaction counters that toggle active accent state and update counts interactively."
---

<Demo name="Default" />

## When to use

`Reactions` — Pill reaction counters that toggle active accent state and update counts interactively.

- Use when you need pill reaction counters that toggle active accent state and update counts interactively.
- **High-stakes confirmations**: prevent accidental destructive taps by requiring deliberate gesture intent.
- **Touch-friendly triage**: expose contextual row or card actions on narrow viewports without crowding every surface with buttons.
- **Interactive feedback rows**: let users react, dismiss, or advance through items fluidly with direct manipulation.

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

<Reactions Items="_items" OnToggle="HandleToggle" />

@code {
    readonly ReactionItem[] _items =
    [
        new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
        new("heart", "❤️", "Love", Count: 8),
        new("rocket", "🚀", "Fast", Count: 5),
        new("eyes", "👀", "Watching", Count: 3),
    ];

    void HandleToggle(ReactionItem updated) => Console.WriteLine($"{updated.Id}: {updated.Count}");
}
```

## Examples

### Disabled

Read-only or locked threads disable reaction toggling while keeping counts visible.

<Demo name="Disabled" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive pill reaction chips that toggle active accent styling, increment or decrement counts, and pop with P27 physical velocity-impulse spring overshoot on tap (zero per-frame VDOM rebuilds).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Reactions`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables all reaction chips in the group. |
| `Items` | `IReadOnlyList<ReactionItem>?` | `null` | Reaction pill descriptors (Id, Emoji, Label, Count, Reacted). |
| `OnToggle` | `Action<ReactionItem>?` | `null` | Invoked with the updated ReactionItem record after a chip toggles. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the group container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ReactionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Emoji` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Reacted` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source

- `src/AwA.Arc.Primitives/Gestures/Reactions.cs`
- NuGet package: `AwAUI.Arc`
