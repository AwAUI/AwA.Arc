---
title: "Feature voting"
summary: "A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results."
---

<Demo name="Feature voting" />

## When to use

`FeatureVoting` — A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.

- Use when you need a compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.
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

## Motion

- A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.
- Compact feature poll card: selectable proposals with rolling vote counts & share bars, Submit vote transitioning to results state.

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `FeatureVoting`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PollSubtitle` | `string` | `"Cast your vote to help prioritize Q3 engineering work."` | Text value controlling the component's poll subtitle content. |
| `PollTitle` | `string` | `"What should we ship next?"` | Text value controlling the component's poll title content. |
| `Options` | `IReadOnlyList<ProposalOption>` | `4 items` | Selectable options rendered by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ProposalOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string` | `—` | Text data supplied by the consuming application. |
| `BaseVotes` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Activity feed](/arc/activity-feed): What happened in a workspace, grouped by day: who did what with an icon per kind, filter chips and a person picker, and new items that slide in live or wait behind a pill while paused.
- [Support widget](/arc/support-widget): The floating help widget a customer opens from the corner of a site: a greeting, article search and recent articles, a chat with the team that shows typing and replies, and the history of earlier conversations.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Support/FeatureVoting.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
