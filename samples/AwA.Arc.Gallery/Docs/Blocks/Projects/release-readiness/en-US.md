---
title: "Release readiness"
summary: "A release gate where a short list of checks unlocks one action, with a progress bar, the owners, a notify switch and the result in place."
---

<Demo name="Release readiness" />

## When to use

`ReleaseReadiness` provides a pre-launch verification gate before an irreversible deployment or rollout. Automated checks appear pre-verified and locked, manual required checks must be ticked by their owners to fill the readiness `Progress` bar and unlock the `"Ship"` action, optional checks stay visible without blocking the gate, and shipping renders an inline `Alert` confirming whether `#releases` was notified.

- **Production deployment gates**: Pair CI/AOT/security verification badges with manual staging smoke tests and changelog sign-offs before enabling the `"Ship"` button.
- **Cross-team launch handoffs**: Surface each gate's owner (`Owner: Maya Lin`, `Owner: Priya Nair`) alongside `"Auto"`, `"Manual · Required"`, and `"Optional"` badges so everyone sees who owns the remaining blockers.
- **Notification-aware rollouts**: Let release captains toggle `"Notify #releases on ship"` prior to shipping and inspect the resulting broadcast status right inside the card.

## When not to use

- **Long multi-sprint project plans**: Use [Project board](/arc/project-board) or [Kanban board](/arc/kanban-board) when work items span dozens of cards, columns, or assignees.
- **Quantitative period goals**: Use [Goal tracker](/arc/goal-tracker) when tracking numeric progress toward targets rather than pass/fail gate items.
- **Single un-gated action confirmation**: Use [Action button](/arc/action-button) when a button only needs a pending/success transition without a prerequisite checklist.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<ReleaseReadiness ReleaseVersion="v2.4.0"
                  Class="max-w-3xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var gate = new ReleaseReadiness
{
    ReleaseVersion = "v2.5.0-rc.1",
    Class = "max-w-3xl",
};
```

## Anatomy and states

### Header, readiness progress, checklist rows, result alert, and footer

1. **Header bar**: Rendered via `BlockParts.HeaderBar` with `ArcIcons.ShieldCheck`, showing `"Release readiness · {ReleaseVersion}"`, a live remaining-gates subtitle (`"{N} required check(s) remaining"` or `"All required release gates passed"`), and a status `Badge` (`ShowDot = true`: `"Gated"`/`Warning`, `"Ready to ship"`/`Secondary`, or `"Shipped"`/`Success`).
2. **Progress bar**: Uses AwA.Arc `Progress` (`Value = requiredPassed`, `Max = Math.Max(1, requiredTotal)`, `ShowLabel = true`, `Label = "{passed} of {total} required gates verified"`), switching tone from `ProgressTone.Accent` to `ProgressTone.Success` once all required checks pass.
3. **Gate checklist rows**:
   - **Automated gates** (`Automated = true`): Render a locked, checked `Checkbox` (`Disabled = true`) with an `"Auto"` `Badge`.
   - **Manual required gates** (`Automated = false`, `Required = true`): Interactive `Checkbox` rows tagged `"Manual · Required"` (`BadgeVariant.Outline`) that directly control whether the ship button unlocks. Clicking either the `Checkbox` or the check's title/owner container toggles its state while unshipped.
   - **Optional gates** (`Required = false`): Tagged `"Optional"`; can be checked (via the `Checkbox` or row text) without affecting `requiredPassed` or blocking the release gate.
   - Each row displays its `Owner` and a right-aligned `"Passed"` (`Success`) or `"Pending"` (`Warning`) `Badge`.
4. **Shipped confirmation & footer**:
   - Before shipping, the footer renders a `"Notify #releases on ship"` `Switch` and the `"Ship {ReleaseVersion}"` primary `Button` (`ArcIcons.Zap`, disabled until `requiredPassed == requiredTotal`).
   - Clicking `"Ship"` locks all checkboxes and the notify switch, displays an `Alert` (`AlertTone.Success`, `"{ReleaseVersion} shipped to production"`) noting whether `#releases` was notified, and replaces the ship button with `"Reset gate"`.

### Composition and shell properties

`ReleaseReadiness` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-release-readiness"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-warning`

## Motion

- The embedded `Progress` bar, `Checkbox` marks, `Switch` thumb, and `Alert` status card follow AwA.Arc primitive transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates progress fill and control state changes; **Reduced** trims transitions to subtle fades; **Off** snaps all state changes immediately.

## Accessibility and keyboard

- Interactive manual `Checkbox` items (each labeled with `aria-label` set to the check's `Title`), the `"Notify #releases on ship"` `Switch`, and the footer `"Ship"` / `"Reset gate"` `Button` participate in standard `Tab` navigation; automated checks and the gated `"Ship"` button remain disabled until prerequisites pass.
- Gate status is always conveyed in text (`"Auto"`, `"Manual · Required"`, `"Optional"`, `"Passed"`, `"Pending"`, `"Gated"`, `"Ready to ship"`, `"Shipped"`) alongside semantic badge colors.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces `"{ReleaseVersion} shipped to production"` once the release action completes.

## API reference

Public properties on `ReleaseReadiness`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ReleaseVersion` | `string` | `"v2.4.0"` | Version label shown in the header title, ship button, and post-ship alert. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ReleaseReadiness.GateCheck` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to key the check row, checkbox, and status badges. |
| `Title` | `string` | `—` | Human-readable verification step label displayed beside the checkbox. |
| `Owner` | `string` | `—` | Person or automation system responsible for the check (for example, `"GitHub Actions"` or `"Maya Lin"`). |
| `Automated` | `bool` | `—` | When `true`, locks the checkbox and tags the row with an `"Auto"` badge. |
| `Required` | `bool` | `—` | When `true`, counts toward `requiredTotal` and must pass before the ship button unlocks. |
| `Passed` | `bool` | `—` | Current pass/pending state of the check. |

## Related

- [Checkbox](/arc/checkbox), [Switch](/arc/switch), and [Button](/arc/button): Core primitives composing the checklist, notify toggle, and ship trigger.
- [Progress](/arc/progress): Linear progress bar displaying verified required gates.
- [Alert](/arc/alert): Inline confirmation banner shown after shipping a release.
- [Goal tracker](/arc/goal-tracker): Quantitative OKR tracking block for period-level team goals.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/ReleaseReadiness.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
