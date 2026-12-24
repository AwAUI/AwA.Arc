---
title: "User menu"
summary: "Compact avatar trigger with presence dot, account header block and profile actions."
---

<Demo name="Top Bar" />

## When to use

A user menu is the dedicated account entry point in an application's top bar or sidebar header. It pairs a compact pill trigger—displaying the signed-in user's initials avatar, optional presence dot, and truncated display name—with an elevated menu surface containing an identity header and account actions such as profile settings, billing, API keys, and sign out.

- **SaaS and admin console top bars**: keep Profile & preferences, Billing & plan, API keys, and Sign out one click away behind the user's avatar without crowding page toolbars.
- **Team and incident workspaces**: surface availability at a glance using `StatusColor` so teammates see whether an operator is active, away, or busy.
- **Compact navigation headers**: override `Initials` or adjust `Side` / `Align` so the menu opens cleanly inward from the top-right or bottom-left corner.

## When not to use

- **General page or table actions unrelated to the signed-in user**: use [Dropdown menu](/arc/dropdown-menu) with a labelled button trigger.
- **Right-click actions on a specific file, row, or card**: use [Context menu](/arc/context-menu).
- **Displaying an avatar alone or a stack of collaborators**: use [Avatar](/arc/avatar) or [Presence stack](/arc/presence-stack).
- **Full-page or multi-section account configuration**: place settings forms inside a [Drawer](/arc/drawer) or dedicated settings route and link to it from the user menu.
- **Picking a value inside a form**: use [Select](/arc/select) or [Combobox](/arc/combobox).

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

<UserMenu Name="Maya Lin"
          Email="maya@arc.design"
          StatusColor="bg-success"
          Items="@accountItems" />

@code {
    IReadOnlyList<ArcMenuItem> accountItems =>
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator("user-sep"),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ];
}
```

### C# composition

```csharp
new UserMenu
{
    Name = "Maya Lin",
    Email = "maya@arc.design",
    StatusColor = "bg-success",
    Side = Side.Bottom,
    Align = PopperAlign.End,
    Items =
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ],
};
```

## Examples

### Presence

Pass any semantic Tailwind background utility (`bg-success`, `bg-warning`, `bg-danger`) or a raw CSS color string via `StatusColor` to display an availability dot on both the trigger avatar and the dropdown header avatar.

<Demo name="Presence" />

## Anatomy and states

1. **Pill trigger** (`data-slot="arc-user-menu-trigger"`): a `rounded-pill` button (`border-border bg-surface shadow-resting`) housing a `28px` (`size-7`) avatar, the truncated `Name` (`max-w-[9rem]`), and a `ChevronDown` icon.
2. **Avatar & initials** (`data-slot="arc-user-menu-avatar"`): when `Initials` is omitted, `UserMenu` derives uppercase initials automatically (first and last word initials for multi-word names, first two characters for single-word names, or `"?"` when empty).
3. **Presence dot**: a `10px` (`size-2.5`) circular badge with a `2px` `ring-surface` border anchored to the bottom-right of the avatar whenever `StatusColor` is non-empty (`aria-hidden="true"`).
4. **Account header** (`data-slot="arc-user-menu-header"`): rendered at the top of the `min-w-[14.5rem]` floating surface with a `36px` (`size-9`) avatar, `Name`, optional `Email`, and a bottom divider.
5. **Action rows**: standard `ArcMenuItem` rows rendered beneath the account header with shared gliding highlight, optional icons, shortcut hints, and danger styling.

### Content guidelines and best practices

- Keep account destinations to **2–5 concise items**; link out to a full settings page rather than stuffing multi-section controls into the menu.
- Always place **Sign out** last beneath `ArcMenuItem.Separator()` with `Danger: true`.
- Only set `StatusColor` when presence is actively updated and meaningful in the product; otherwise omit it to keep the avatar clean.
- Set `Align = PopperAlign.End` (default) when the trigger sits on the right side of a top bar, and `PopperAlign.Start` when anchored in a left sidebar.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the trigger button, `Rest` forwards unmatched attributes to the trigger, and `Ref` exposes the mounted `Element`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-muted`, `--arc-secondary`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`.

## Motion

- Honors `ArcThemeManager.MotionLevel`:
  - **Full**: opens and closes the account panel via `animate-arc-menu-in` / `animate-arc-menu-out` with staggered row entry and a spring-gliding row highlight.
  - **Reduced**: short opacity fades without spatial movement.
  - **Off**: immediate toggle and highlight transitions.

## Accessibility and keyboard

- **ARIA attributes**: the trigger button integrates with `Popover.Trigger` (`aria-haspopup`, `aria-expanded`), decorative presence dots carry `aria-hidden="true"`, and the menu surface uses `Role.Menu` with `Role.MenuItem` rows and `Role.Separator` dividers.
- **Keyboard**: `Enter` or `Space` on the trigger opens the panel; `Tab` / `Arrow` navigation cycles across enabled menu items inside `FocusScope`; `Escape` or outside clicks dismiss the menu and return focus to the trigger.
- Provide a descriptive `aria-label` via `Rest` when `Name` is empty or abbreviated so screen readers announce the account trigger clearly.

## API reference

Public properties on `UserMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `""` | Display name shown in the trigger pill, menu header, and used to derive fallback initials. |
| `Email` | `string?` | `null` | Secondary email line rendered beneath `Name` inside the dropdown header. |
| `Initials` | `string?` | `null` | Optional explicit initials overriding automatic derivation from `Name`. |
| `StatusColor` | `string?` | `null` | Tailwind `bg-*` token or CSS color string for the avatar presence dot (`null` hides the dot). |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Account actions and separators rendered beneath the profile header. |
| `Side` | `Side` | `Side.Bottom` | Preferred edge relative to the trigger before collision flipping. |
| `Align` | `PopperAlign` | `PopperAlign.End` | Alignment along the trigger cross-axis (`Start`, `Center`, `End`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered trigger button. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional stable key for item reconciliation. |
| `Label` | `string` | `""` | Display label shown in the menu row. |
| `Shortcut` | `string?` | `null` | Optional keyboard shortcut hint rendered at the trailing edge. |
| `Icon` | `SvgDocument?` | `null` | Optional leading `16px` Lucide glyph rendered before the label. |
| `Danger` | `bool` | `false` | Applies danger text and highlight styling (typically for Sign out). |
| `IsSeparator` | `bool` | `false` | Renders a `1px` horizontal divider when `true` (via `ArcMenuItem.Separator()`). |
| `IsEnabled` | `bool` | `true` | Enables or disables highlight and activation for the item. |
| `OnClick` | `Action?` | `null` | Callback invoked after closing the menu when the item is activated. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Elevated Arc menu surface with icons, shortcut hints, separators, and danger actions.
- [Context menu](/arc/context-menu): Right-click contextual action surface anchored to the pointer position.
- [Avatar](/arc/avatar): Standalone user photo or initials badge for lists and headers.
- [Presence stack](/arc/presence-stack): Overlapping collaborator avatars with live status indicators.

## Source

- `src/AwA.Arc.Primitives/Menus/UserMenu.cs`
- NuGet package: `AwAUI.Arc`
