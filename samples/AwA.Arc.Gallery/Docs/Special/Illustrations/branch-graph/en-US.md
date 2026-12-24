---
title: "Branch graph"
summary: "Interactive branching execution/commit graph illustration."
---

<Demo name="BranchGraph" />

## When to use

`BranchGraph` — Interactive branching execution/commit graph illustration.

- Use when you need interactive branching execution/commit graph illustration.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`BranchGraph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Interactive git commit graph that previews how a pull request lands under Before, Merge, Rebase, and Squash strategies with dynamic lane allocation, S-curve cubic Bezier branch-off & merge connectors, first-load sweep, lifted flying commit cards with landing rings, OKLab hash rewrite flash, branch ref pills, and floating commit detail inspection — rendered via a single DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `BranchGraph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Controls the are controls visible behavior or state. |
| `AutoPlay` | `bool` | `true` | Controls the auto play behavior or state. |
| `DefaultStrategy` | `BranchGraphStrategy` | `BranchGraphStrategy.Before` | Selects the default strategy mode or option. |
| `Labels` | `BranchGraphLabels` | `BranchGraphLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `PullRequestNumber` | `int` | `0` | Controls the pull request number setting. |
| `PullRequestTitle` | `string?` | `null` | Text value controlling the component's pull request title content. |
| `SelectedCommit` | `BranchGraphCommit?` | `null` | Controls the selected commit setting. |
| `ShowPlaybackControls` | `bool` | `true` | Controls whether the playback controls is visible. |
| `SourceBranch` | `string?` | `null` | Text value controlling the component's source branch content. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `StartsFinished` | `bool` | `false` | Controls the starts finished behavior or state. |
| `Strategy` | `BranchGraphStrategy?` | `null` | Controls the strategy setting. |
| `TargetBranch` | `string?` | `null` | Text value controlling the component's target branch content. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Commits` | `IReadOnlyList<BranchGraphCommit>?` | `null` | Collection or structured commits data consumed by the component. |
| `OnCommitDrawn` | `Action<BranchGraphCommit, int, BranchGraphCommitKind>?` | `null` | Invoked when the commit drawn event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<BranchGraph>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSelectCommit` | `Action<BranchGraphCommit>?` | `null` | Invoked when the select commit event occurs; inspect the delegate signature for its event payload. |
| `OnSelectedCommitChanged` | `Action<BranchGraphCommit>?` | `null` | Invoked after selected commit changes; inspect the delegate signature for the updated value or event payload. |
| `OnStrategyChanged` | `Action<BranchGraphStrategy>?` | `null` | Invoked after strategy changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `CurrentStrategy` | `BranchGraphStrategy` | `not extracted` | Read-only current strategy state exposed by the component. |
| `HeadingText` | `string` | `not extracted` | Read-only heading text state exposed by the component. |
| `IsCycling` | `bool` | `not extracted` | Read-only is cycling state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `RevealedCount` | `int` | `not extracted` | Read-only revealed count state exposed by the component. |
| `SummaryText` | `string` | `not extracted` | Read-only summary text state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BranchGraphCommit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Branch` | `string` | `—` | Text data supplied by the consuming application. |
| `Message` | `string` | `—` | Text data supplied by the consuming application. |
| `Author` | `string` | `—` | Text data supplied by the consuming application. |
| `Hash` | `string?` | `—` | Text data supplied by the consuming application. |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |
| `Kind` | `BranchGraphCommitKind` | `—` | Structured data supplied by the consuming application. |
| `Tag` | `string?` | `—` | Text data supplied by the consuming application. |
| `Additions` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Deletions` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Parents` | `string?` | `—` | Parent commit ids separated by commas, spaces, or semicolons (first parent on this branch). |
| `Body` | `string?` | `—` | Optional extended commit message body shown in the detail card (up to 2 lines). |
| `Files` | `int?` | `—` | Optional number of files changed, displayed in the detail card footer. |
| `AuthorColor` | `Color?` | `—` | Optional author avatar hue override when AuthorAvatar is not provided. |
| `AuthorAvatar` | `Bitmap?` | `—` | Optional author avatar bitmap. |

### `BranchGraphCommitKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Commit` | `0` |  |
| `Branch` | `1` |  |
| `Merge` | `2` |  |

### `BranchGraphLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Describe` | `Func<string, string, string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Before` | `string` | `—` | Text data supplied by the consuming application. |
| `Merge` | `string` | `—` | Text data supplied by the consuming application. |
| `Rebase` | `string` | `—` | Text data supplied by the consuming application. |
| `Squash` | `string` | `—` | Text data supplied by the consuming application. |
| `StrategyGroup` | `string` | `—` | Text data supplied by the consuming application. |
| `JustNow` | `string` | `—` | Text data supplied by the consuming application. |
| `CommitList` | `string` | `—` | Text data supplied by the consuming application. |
| `GraphName` | `Func<string, string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `BeforeSummary` | `Func<string, string, int, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HistorySummary` | `Func<int, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MergeSummary` | `Func<int, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RebaseSummary` | `Func<int, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SquashSummary` | `Func<int, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MergeMessage` | `Func<int, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SquashMessage` | `Func<string, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Stats` | `Func<int, int, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Files` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Heads` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `BranchGraphStrategy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Before` | `0` |  |
| `Merge` | `1` |  |
| `Rebase` | `2` |  |
| `Squash` | `3` |  |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](/arc/model-training): Live loss curve & gradient descent step training diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/BranchGraph.cs`
- NuGet package: `AwAUI.Arc.Special`
