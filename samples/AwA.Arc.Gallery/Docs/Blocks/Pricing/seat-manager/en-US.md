---
title: "Seat manager"
summary: "Workspace seat billing card with AvatarGroup stack, UsageMeter seat allocation, quantity stepper with rolling prorated today charge and monthly total, inline confirmation, and pending invite resend/revoke with undo."
---

<Demo name="Seat manager" />

## When to use

`SeatManager` is the team seat management section of a workspace billing page. It surfaces active members (`AvatarGroup`), pending invitations, and open seats inside a single `UsageMeter`, lets an admin increment or decrement purchased seats with `-` / `+` stepper buttons, rolls both `"Prorated charge today"` (computed via `delta * PricePerSeatMonthly * ProrationFraction`) and `"New monthly total"` via `AnimatedCounter` before anything is committed, reveals an inline `"Cancel"` / `"Confirm seat update"` bar whenever `effectiveDelta != 0`, and manages pending invites with one-shot `"Resend"` (disabling as `"Sent ✓"`) and `"Revoke"` backed by a LIFO `"Undo"` stack.

- **Mid-cycle per-seat billing adjustments**: let admins preview today's prorated charge (`ProrationFraction`) alongside the recurring monthly total before confirming seat additions or reductions.
- **Seat capacity guardrails**: the decrement (`-`) button disables automatically once `targetSeats <= usedSeats`, preventing admins from removing seats already occupied by active members or pending invites.
- **Recoverable invite revocation**: revoking pending invites frees open seats immediately and pushes each item onto a LIFO undo stack, displaying `"Revoked invite for {email}"` (or `"{email} ({count} revoked)"` when multiple are revoked) with an `"Undo"` button to restore them one by one.

## When not to use

- **Member roles, search, and removing active users**: use [Team members](/arc/team-members) for full roster management and role changes.
- **Comparing or switching subscription tiers**: use [Plan comparison](/arc/plan-comparison) or [Pricing calculator](/arc/pricing-calculator) when choosing between plans.
- **Prepaid usage credits or metered spend**: use [Credit top-up](/arc/credit-topup) or [Usage billing](/arc/usage-billing) when billing is driven by consumption rather than seats.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<SeatManager PricePerSeatMonthly="29"
             ProrationFraction="0.45"
             Class="max-w-2xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var seats = new SeatManager
{
    PricePerSeatMonthly = 24.0,
    ProrationFraction = 0.5,
    Class = "max-w-2xl mx-auto",
};
```

### Anatomy

- **Header bar**: users icon, `"Seat manager"` title, live summary subtitle (`"{active} active members · {pending} pending · {open} open"`), and a trailing `AvatarGroup` (`Max = 5`, `Size = ControlSize.Small`).
- **Seat allocation meter**: `UsageMeter` showing `usedSeats` against `targetSeats` (`Unit = "seats"`).
- **Plan seats stepper & quote card**: displays `"{PricePerSeatMonthly} / seat / month"`, `-` / `+` stepper buttons around the target seat count, two `AnimatedCounter` readouts (`"Prorated charge today"` with `Format = "N2"` and `"New monthly total"` with `Format = "N0"`), and the conditional `"Cancel"` / `"Confirm seat update"` action row when `effectiveDelta != 0`.
- **Pending invitations card**: lists each `PendingSeatInvite` with email, role, relative timestamp (or `"Resent just now"`), `"Resend"` (which sets `Disabled = true` and switches to `"Sent ✓"` after sending), `"Revoke"`, and the LIFO `"Undo"` banner whenever revoked items are stacked.

### Composition and shell properties

`SeatManager` renders inside the shared `arc-block-card` shell. Use `Class` to constrain max width or spacing, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling financial counters and seat meter**: adjusting the stepper rolls both `"Prorated charge today"` and `"New monthly total"` `AnimatedCounter` readouts simultaneously while `.arc-block-bar` transitions the `UsageMeter` fill width over 320 ms (`--ease-arc-smooth`).
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` replaces bar and card transitions with 120 ms opacity fades; `ArcMotionLevel.Off` updates counts, meter fill, and pending invite rows immediately.

## Accessibility and keyboard

- **Live status announcements**: confirming a seat update, resending an invite, revoking an invite, and undoing a revocation update `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- **Keyboard navigation and accessible stepper labels**: `Tab` moves through the `-` (`aria-label="Decrease seats"`) and `+` (`aria-label="Increase seats"`) stepper buttons, conditional `"Cancel"` / `"Confirm seat update"` buttons, each invite's `"Resend"` (disabled once sent) and `"Revoke"` buttons, and the `"Undo"` button when visible.
- **Disabled lower bound**: when `targetSeats <= usedSeats`, the `-` button is disabled cleanly so users cannot reduce purchased seats below active plus pending usage.

## API reference

Public properties on `SeatManager`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PricePerSeatMonthly` | `double` | `29` | Monthly price per seat used to compute the prorated charge today and the new recurring monthly total. |
| `ProrationFraction` | `double` | `0.45` | Fraction of the current billing period remaining, multiplied by `delta * PricePerSeatMonthly` for today's prorated charge. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PendingSeatInvite` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Email` | `string` | `—` | Invitee email address displayed in the pending invitations list. |
| `Role` | `string` | `—` | Assigned role label shown beside the invite timestamp. |
| `SentAgo` | `string` | `—` | Relative time string describing when the invitation was originally sent. |
| `Resent` | `bool` | `false` | Indicates whether the invitation has been resent in the current session, updating the row status to `"Resent just now"`. |

## Related

- [Team members](/arc/team-members): Full workspace roster with search, role selector, and member removal.
- [Plan comparison](/arc/plan-comparison): Side-by-side plan tiers with monthly/annual billing switch.
- [Pricing calculator](/arc/pricing-calculator): Seat-slider pricing calculator for prospective teams.
- [Usage billing](/arc/usage-billing): Metered spend and quota tracking for active subscriptions.
- [Credit top-up](/arc/credit-topup): Prepaid compute credits card with balance roll and auto top-up.
- [Usage meter](/arc/usage-meter): Progress bar primitive tracking occupied vs. total seats.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/SeatManager.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
