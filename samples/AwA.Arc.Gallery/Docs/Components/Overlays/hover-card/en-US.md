---
title: "Hover card"
summary: "Hover- and focus-triggered floating preview card with configurable open and close delays."
---

<Demo name="Mention" />

## When to use

`HoverCard` reveals a lightweight, contextual preview beside an inline mention, owner badge, or link when the pointer hovers over the trigger or keyboard focus lands on it. It keeps the user anchored in the current thread, table, or list while inspecting supplementary details.

- **Inline mentions in comments and incident threads**: hovering `@maya` in a review comment surfaces her role, bio, and timezone without opening a separate profile page.
- **Deployment or issue owners in data tables**: preview the assigned engineer's team and availability directly from a compact table cell.
- **Link and record previews**: summarize a linked pull request, customer account, or support ticket on hover while reserving clicks for navigation.
- **Team rosters and reviewer lists**: pair with [Hover card profile](/arc/hover-card-profile) so every member preview shares consistent layout and hierarchy.

## When not to use

- **One-line hints for icon buttons or truncated labels**: use [Tooltip](/arc/tooltip), which renders a compact high-contrast pill without a multi-row card layout.
- **Forms, inputs, or menus opened on click**: use [Popover](/arc/popover), which supports click-triggered interactive forms and explicit focus management.
- **Signed-in account switchers and personal menus**: use [User menu](/arc/user-menu) for profile actions and sign-out controls.
- **Blocking confirmations or warnings**: use [Dialog](/arc/dialog), since a hover card dismisses as soon as the pointer leaves or the user clicks outside.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<HoverCard OpenDelayMs="200" CloseDelayMs="150">
    <HoverCardTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
    </HoverCardTrigger>
    <HoverCardContent class="w-80">
        <div class="flex items-start gap-3">
            <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
            <div class="flex flex-col gap-1">
                <text class="text-sm font-semibold">Maya Chen</text>
                <text class="text-xs text-secondary">Product designer, Payments.</text>
            </div>
        </div>
    </HoverCardContent>
</HoverCard>
```

### C# usage

```csharp
using AwA.Arc;

var card = new HoverCard
{
    OpenDelayMs = 200,
    CloseDelayMs = 150,
    Children =
    [
        new HoverCardTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Ghost, Children = ["@maya"] }],
        },
        new HoverCardContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            Class = "w-80",
            Children =
            [
                new HoverCardProfile
                {
                    Name = "Maya Chen",
                    Handle = "@maya",
                    RoleBadge = "Payments",
                    Presence = PresenceStatus.Online,
                    Bio = "Designs checkout and billing flows.",
                    Meta = "Lisbon · 14:20 local time",
                },
            ],
        },
    ],
};
```

### Anatomy and timing

1. **`HoverCard`**: root coordinator providing `OpenDelayMs` (default `250 ms`), `CloseDelayMs` (default `150 ms`), and `Open` / `DefaultOpen` state.
2. **`HoverCardTrigger`**: inline interactive trigger (`aria-haspopup="dialog"`, `aria-expanded`, `aria-controls`). Non-touch pointer hover schedules opening after `OpenDelayMs`, while keyboard focus (`FocusOrigin != Pointer`) opens immediately.
3. **`HoverCardContent`**: floating `PopperContent` surface (`w-72`, `rounded-panel`, `p-4`, `shadow-floating`) with collision flipping (`AvoidCollisions = true`). Moving the pointer from the trigger across the `6 px` gap into `HoverCardContent` within `CloseDelayMs` cancels dismissal so the card stays open while hovered.

### Best practices

- **Keep previews mostly read-only**: use `HoverCard` for supplementary context; if the user must fill out fields or click multiple controls, switch to [Popover](/arc/popover).
- **Use a focusable trigger**: wrap a `Button` or link with `AsChild="true"` so keyboard users can reach the preview via `Tab`.
- **Keep `OpenDelayMs` around 200–300 ms**: prevents accidental flashes when the pointer sweeps across dense text or tables.
- **Pair with `HoverCardProfile`**: use [Hover card profile](/arc/hover-card-profile) for uniform user cards with avatar, role badge, bio, and metrics.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Drives hover open and close timers through AwAUI's `UIClock`, keeping timing deterministic across desktop, browser, and headless tests.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates entrance and exit via `animate-arc-popup-in` and `animate-arc-popup-out`, **Reduced** falls back to short opacity fades, and **Off** snaps immediately.

## Accessibility and keyboard

- `HoverCardTrigger` exposes `aria-haspopup="dialog"`, `aria-expanded`, `aria-controls`, and `data-state`; `HoverCardContent` marks closed states with `aria-hidden="true"`.
- Keyboard focus entering the trigger from `Tab` opens the card immediately, while pointer-initiated focus does not prematurely open before the hover delay.
- Provide a clear `aria-label` via `Rest` when the trigger contains only an icon or avatar without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` onto trigger | Opens the hover card immediately when focus arrives from keyboard navigation. |
| `Tab` away from trigger/card | Closes the card when neither the trigger nor the card remains hovered or focused. |
| `Escape` | Dismisses the open card via `DismissableLayer`. |

## API reference

### `HoverCard`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `150` | Grace period in milliseconds before closing after pointer leave. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | Controlled open state; pair with `OpenChanged` to synchronize state. |
| `OpenDelayMs` | `int` | `250` | Delay in milliseconds before opening on pointer hover. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `Children` | `NodeList?` | `null` | Child sub-components (`HoverCardTrigger`, `HoverCardContent`). |

### `HoverCardTrigger`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | Merges trigger attributes and hover/focus handlers directly onto the single child element. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Children` | `NodeList?` | `null` | Trigger label or wrapped child element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the trigger element. |

### `HoverCardContent`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Side` | `Side` | `Side.Bottom` | Preferred placement side relative to the trigger (`Top`, `Right`, `Bottom`, `Left`). |
| `SideOffset` | `float` | `6f` | Distance in pixels between trigger and card surface. |
| `Align` | `PopperAlign` | `PopperAlign.Center` | Cross-axis alignment (`Start`, `Center`, `End`). |
| `AlignOffset` | `float` | `0f` | Cross-axis pixel offset along the trigger edge. |
| `AvoidCollisions` | `bool` | `true` | Automatically flips or shifts the card when colliding with viewport edges. |
| `CollisionPadding` | `float` | `8f` | Minimum viewport margin in pixels when resolving collisions. |
| `Sticky` | `PopperSticky` | `PopperSticky.Partial` | Controls how the floating card sticks to the trigger while scrolling. |
| `HideWhenDetached` | `bool` | `false` | Hides the card when its anchor scrolls completely out of view. |
| `ZOrder` | `int` | `0` | Portal stacking order override. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the card surface (default `w-72`). |
| `Children` | `NodeList?` | `null` | Preview content rendered inside the floating surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the surface element. |

## Related

- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats, and follow toggle.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and click-triggered interactive forms.
- [Tooltip](/arc/tooltip): High-contrast pill hint displayed on pointer hover or keyboard focus.
- [Avatar](/arc/avatar): Circular user portrait with initials fallback and presence indicator.
- [User menu](/arc/user-menu): Account menu for the signed-in user's profile and session actions.

## Source

- `src/AwA.Arc.Primitives/Overlays/HoverCard.cs`
- NuGet package: `AwAUI.Arc`
