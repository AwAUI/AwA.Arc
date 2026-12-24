---
title: "Task breakdown"
summary: "Break a large task into subtasks, edit each title, estimate and assignee, reorder rows, inspect per-person workload bars, and create the batch in one click."
---

<Demo name="Task breakdown" />

## When to use

`TaskBreakdown` helps teams turn a high-level initiative or epic (`ParentTitle` + `ParentSummary`) into an ordered, estimated list of subtasks before committing them to a sprint. Each row lets you move the subtask up or down, edit its title inline, pick an assignee and hour estimate, remove or add subtasks, and watch each teammate's workload bar update in real time before creating the batch.

- **Sprint planning and epic refinement**: Split a multi-day feature (such as SAML SSO & SCIM provisioning) into actionable subtasks and balance hours across engineers and designers before clicking `"Create"`.
- **Preventing assignee overload**: Spot when one teammate's assigned hours exceed the `10h` threshold as the workload bar turns from `--arc-accent` to `--arc-warning`.
- **Interactive draft editing**: Reorder subtasks in sequence, adjust estimates between `2h` and `12h`, or append follow-up items without leaving the planning card.

## When not to use

- **Ongoing sprint execution**: Once subtasks are created, manage status columns and active work on [Kanban board](/arc/kanban-board) or [Project board](/arc/project-board).
- **Start/end dates and Gantt dependencies**: Use [Gantt timeline](/arc/gantt-timeline) when tasks require calendar durations and timeline bars.
- **Standalone sortable lists**: Use [Reorderable list](/arc/reorderable-list) when you only need item ordering without hour estimates or workload aggregation.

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

<TaskBreakdown ParentTitle="Launch SAML SSO & SCIM directory sync"
               ParentSummary="End-to-end enterprise authentication with Okta/Entra provisioning and audit events."
               Class="max-w-4xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var breakdown = new TaskBreakdown
{
    ParentTitle = "Migrate billing webhooks to v2",
    ParentSummary = "Add idempotency keys, HMAC signature rotation, and replay endpoints.",
    Class = "max-w-4xl",
};
```

## Anatomy and states

### Header, subtask editor rows, workload panel, and creation footer

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.ListTodo`, showing `ParentTitle`, `ParentSummary`, and a live summary `Badge` (`"{count} subtasks · {totalHours}h total"`).
2. **Editable subtask rows**: Each `SubtaskDraft` row renders inside a rounded panel with:
   - **Reorder buttons**: Move-up (`ArcIcons.ArrowUp`) and move-down (`ArcIcons.ArrowDown`) ghost `Button`s, automatically disabled on the first and last rows respectively.
   - **Title input**: Inline `Input` (`ControlSize.Small`, `flex-1 min-w-[200px]`) updating the subtask title on every change.
   - **Assignee & estimate selectors**: Two `Select` controls (`w-36` for team members `Maya Lin`, `Devon Brooks`, `Alex Rivera`, `Claire Zhou`; `w-20` for hour presets `2h`, `4h`, `5h`, `6h`, `8h`, `12h`).
   - **Remove button**: Ghost `Button` (`ArcIcons.X`) to delete the row.
3. **Workload by assignee panel**: A responsive two-column grid (`grid-cols-1 sm:grid-cols-2`) computing each teammate's total assigned hours (`tabular-nums`) and rendering `BlockParts.ProgressBar` scaled against `Math.Max(12, maxAssigneeHours)`. Bars switch from `bg-accent` to `bg-warning` whenever a teammate's load exceeds `10h`.
4. **Creation alert & footer**:
   - `"Add subtask"` secondary `Button` (`ArcIcons.Plus`) appends a new `2h` draft assigned round-robin across the team and clears any prior created banner.
   - `"Create {count} subtasks"` primary `Button` (`ArcIcons.Check`, disabled when the list is empty) marks the batch as created, shows an `Alert` (`AlertTone.Success`, `"Created {count} subtasks ({totalHours}h estimated)"`), and updates the button label to `"Subtasks created"`.

### Composition and shell properties

`TaskBreakdown` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-task-breakdown"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-warning`

## Motion

- Workload bars, inline `Input` focus rings, `Select` popovers, and the post-creation `Alert` follow AwA.Arc primitive motion curves.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates control transitions and popovers; **Reduced** trims transitions to subtle fades; **Off** applies list edits and state changes immediately.

## Accessibility and keyboard

- Every row's reorder buttons (`ArrowUp` / `ArrowDown`), title `Input`, assignee `Select`, hours `Select`, and remove button follow logical left-to-right `Tab` order; boundary reorder buttons and empty-list `"Create"` actions use `Disabled` properly.
- Per-assignee totals use `tabular-nums` alongside text labels (`"{hours}h"`) so workload overload is readable without relying solely on warning bar color.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces `"Created subtasks"` upon batch creation.

## API reference

Public properties on `TaskBreakdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ParentTitle` | `string` | `"Launch SAML SSO & SCIM directory sync"` | Primary title of the parent task or epic shown in the header bar. |
| `ParentSummary` | `string` | `"End-to-end enterprise authentication with Okta/Entra provisioning and audit events."` | Descriptive subtitle explaining the scope of the parent task. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TaskBreakdown.SubtaskDraft` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to key row controls and target edits or removals. |
| `Title` | `string` | `—` | Editable summary text for the subtask row. |
| `Hours` | `int` | `—` | Estimated effort in hours (`2`, `4`, `5`, `6`, `8`, or `12`), summed in the header and workload bars. |
| `Assignee` | `string` | `—` | Selected teammate name whose workload bar aggregates this subtask's hours. |

## Related

- [Reorderable list](/arc/reorderable-list): Drag-and-keyboard sortable list primitive for standalone ordered items.
- [Kanban board](/arc/kanban-board) and [Project board](/arc/project-board): Multi-column task tracking boards for managing created subtasks.
- [Gantt timeline](/arc/gantt-timeline): Date-based timeline view when subtasks require start/end scheduling.
- [Goal tracker](/arc/goal-tracker): Period OKR tracker for measuring higher-level outcomes across teams.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/TaskBreakdown.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
