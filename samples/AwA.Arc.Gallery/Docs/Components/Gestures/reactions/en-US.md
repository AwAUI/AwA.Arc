---
title: "Reactions"
summary: "Pill reaction counters that toggle active accent state and update counts interactively."
---

<Demo name="Default" />

## When to use

`Reactions` renders a wrapping row of compact pill reaction chips—each pairing an emoji, an optional label, and a tabular counter. Readers can acknowledge posts, release notes, or review comments in a single tap without composing a full reply, toggling active accent styling and incrementing or decrementing counts immediately.

- **Release notes and changelogs**: let teammates tap `"Ship it"`, `"Love"`, or `"Fast"` beneath a release summary to signal adoption at a glance.
- **Status updates and incident digests**: give readers a one-tap `"Watching"` or `"Thanks"` acknowledgment so authors know an update was seen.
- **Design review and PR comments**: show agreed or celebratory reactions beneath comment cards without cluttering threads with short "+1" replies.
- **Locked or archived threads**: keep existing counts visible with `Disabled="true"` once a thread is closed.

## When not to use

- **Responses that require written text or attribution**: use [Comment thread](/arc/comment-thread) or [Chat thread](/arc/chat-thread).
- **Read-only static counts or live metrics** that viewers do not toggle: use [Badge](/arc/badge) or [Animated counter](/arc/animated-counter).
- **Choosing a single option from a list** (such as status or priority): use [Select](/arc/select), [Combobox](/arc/combobox), or [Morph select](/arc/morph-select).
- **Row-level triage actions** (archive, snooze, delete): use [Swipe actions](/arc/swipe-actions).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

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

    void HandleToggle(ReactionItem updated)
        => Console.WriteLine($"{updated.Id}: reacted={updated.Reacted}, count={updated.Count}");
}
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var items = new State<IReadOnlyList<ReactionItem>>(
[
    new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
    new("heart", "❤️", "Love", Count: 8),
    new("rocket", "🚀", "Fast", Count: 5),
]);

new Reactions
{
    Items = items.Value,
    OnToggle = updated =>
    {
        items.Value = items.Value
            .Select(x => x.Id == updated.Id ? updated : x)
            .ToArray();
    },
};
```

## Examples

### Disabled

Read-only or locked threads set `Disabled="true"` to keep reaction counts legible at `45%` opacity while suppressing pointer and keyboard toggling.

<Demo name="Disabled" />

## Anatomy and states

### Anatomy

1. **Group container** (`arc-reactions`): defaults to `role="group"` with `inline-flex flex-wrap items-center gap-1.5` so pills wrap cleanly across narrow columns.
2. **Reaction pill** (`data-slot="arc-reaction-chip"`, `<button type="button">`): a `28 px` (`h-7`) `rounded-pill` button with `1.5` gap (`gap-1.5`) containing:
   - Emoji glyph (`text-[13px] leading-none`)
   - Optional `Label` (`leading-none`)
   - Tabular counter (`tabular-nums leading-none`)
3. **Active / inactive styling**: driven by `data-reacted="true" | "false"`—reacted chips highlight with `border-accent bg-accent-subtle text-foreground`, whereas inactive chips use `border-border bg-surface text-secondary` with `hover:bg-surface-muted`.

### State and persistence

- Tapping a chip updates an immediate local override for instant feedback and fires `OnToggle(updated)` with the toggled `ReactionItem` record (`Reacted = !currentReacted`, `Count = Math.Max(0, currentCount ± 1)`).
- Assigning a new `Items` list reference (for example after syncing server counts) resets internal overrides to match the incoming `Items` source.
- Setting `Disabled="true"` applies `disabled:pointer-events-none disabled:opacity-45` across all chips.

### Best practices

- Keep `Id` values stable across reloads and pass short, human-readable `Label` strings (`"Ship it"`, `"Love"`) rather than raw codes so `aria-label` reads naturally.
- Use `tabular-nums` spacing to your advantage by keeping pill groups concise (`3–6` chips) beneath cards or posts.
- Persist the updated `ReactionItem` in `OnToggle` so the user's `Reacted` flag survives refreshes.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Each chip owns a `MotionValue` driven by a physical velocity-impulse spring (`SpringSpec.FromPhysical(420, 17)`, impulse velocity `6.5`, scale factor `0.14`) applied via composite-only `SetVisualOverride` (`ScaleX`/`ScaleY`) with zero VDOM rebuilds during animation.
- Rapid successive taps stack velocity (clamped to `±24.0`) instead of restarting from rest, giving responsive tactile feedback.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the physical velocity-impulse overshoot pop, **Reduced** softens transitions to color crossfades, and **Off** updates immediately.

## Accessibility and keyboard

- The root container defaults to `role="group"`, and each pill renders as a native `<button type="button">` with `aria-pressed="true" | "false"` and `aria-label="{Label} ({Count})"` whenever `Label` is set.
- Supply a descriptive `aria-label` on `Reactions` (via `Rest`, e.g., `"Reactions to Release 2026.10"`) so screen reader users hear what content the group refers to, and always set `Label` on `ReactionItem` when emojis alone could be ambiguous.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between enabled reaction chips in the group |
| `Enter` / `Space` | Toggles the focused reaction chip and updates `aria-pressed` and count |

## API reference

Public properties and callbacks on `Reactions`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables all reaction chips in the group and lowers opacity to `45%`. |
| `Items` | `IReadOnlyList<ReactionItem>?` | `null` | Ordered list of `ReactionItem` descriptors (`Id`, `Emoji`, `Label`, `Count`, `Reacted`). |
| `OnToggle` | `Action<ReactionItem>?` | `null` | Invoked with the updated `ReactionItem` record after a chip is toggled. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the group container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ReactionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable reaction identifier used for keying and persistence. |
| `Emoji` | `string` | `—` | Emoji glyph displayed at the start of the chip. |
| `Label` | `string?` | `null` | Optional short text label rendered beside `Emoji` and included in `aria-label`. |
| `Count` | `int` | `0` | Current reaction count displayed with tabular numerals. |
| `Reacted` | `bool` | `false` | Whether the current viewer has reacted (applies active accent styling and `aria-pressed="true"`). |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history, and Reset.
- [Comment thread](/arc/comment-thread): Full text replies and nested discussions when reactions are not enough.
- [Badge](/arc/badge): Static read-only status or count pills.

## Source

- `src/AwA.Arc.Primitives/Gestures/Reactions.cs`
- NuGet package: `AwAUI.Arc`
