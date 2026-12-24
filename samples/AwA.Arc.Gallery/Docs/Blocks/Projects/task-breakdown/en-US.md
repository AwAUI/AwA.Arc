---
title: "Task breakdown"
summary: "Break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them."
---

<Demo name="Task breakdown" />

## When to use

`TaskBreakdown` — Break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them.

- Use when you need break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them.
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

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `TaskBreakdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ParentSummary` | `string` | `"End-to-end enterprise authentication with Okta/Entra provisioning and audit events."` | Text value controlling the component's parent summary content. |
| `ParentTitle` | `string` | `"Launch SAML SSO & SCIM directory sync"` | Text value controlling the component's parent title content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Availability picker](/arc/availability-picker): Find a meeting time across several people's calendars, see who is free at each time, and book the one that works.
- [Release readiness](/arc/release-readiness): A release gate where a short list of checks unlocks one action, with a progress bar, the owners, a notify switch and the result in place.
- [Feedback board](/arc/feedback-board): A public board of feature requests: filter by status, sort by top, newest or trending, vote with a rolling count, open a request to discuss it in a comment thread, and suggest new ones.
- [Smart scheduler](/arc/smart-scheduler): Find a meeting time by saying what matters in plain words: the best slots appear on a week next to everyone's busy times, each with its reasons, ready to book.
- [Goal tracker](/arc/goal-tracker): Team goals and key results for a period: progress bars marked where each result should be by today, owners, confidence, inline check-ins with a value and a note, and a timeline against the line to target.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/TaskBreakdown.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
