---
title: "Branch graph"
summary: "A git commit graph that previews how a pull request lands: branches draw in as colored lanes, rebase lifts and replays commits, squash folds them into one, and hovering inspects commit details."
---

<Demo name="BranchGraph" />

## When to use

`BranchGraph` renders a focused slice of git commit history—newest commit at the top—with colored branch lanes, cubic-Bézier S-curves where branches diverge or merge, ring markers for merge commits, and ref pills on branch heads. Its header strategy picker previews how a pull request lands on the target branch:

- **Before**: Shows the current commit graph and summarizes how many commits the source branch is ahead and behind.
- **Merge**: Makes room at the top for a merge commit and draws both branch lines into it.
- **Rebase**: Lifts the pull request's commits as flying cards, arcs them one by one into the target lane with landing rings, and flashes their rewritten hashes in OKLab accent color.
- **Squash**: Flies all pull request commits into a single point and lands one squashed commit titled after the pull request.

Hovering a commit or stepping to it with the arrow keys dims unrelated branches and reveals a floating detail card with the commit message, body, author, diff stats, and file count.

- **Code review and pull request screens**: Pair a merge-strategy selector with a live visual preview showing teammates what the target branch history will look like.
- **Developer tools and git clients**: Display a compact commit graph with keyboard navigation and hover/pin commit inspection.
- **Version control and CI documentation**: Teach the visual difference between merge commits, linear rebases, and squashes without screenshots that go stale.

## When not to use

- **Long commit logs**: Every commit renders as a full row without virtualization. Keep histories to roughly 5–15 commits; use [Table](/arc/table) or [Data grid](/arc/data-grid) for full repository logs.
- **Release notes and activity feeds**: When readers care about chronological product changes rather than branch topology, use [Timeline](/arc/timeline).
- **Live repository truth**: Merge, rebase, and squash previews are computed client-side from `Commits`. Clarify in surrounding copy when a preview does not reflect a completed git operation.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no `Commits` passed, `BranchGraph` renders the built-in `#317 Search filters` pull request across three branches (reusing lanes after `fix/currency` merges) and cycles `Before → Rebase → Merge → Squash` every `2.6s` until the user interacts.

```xml
@using AwA.Arc.Special

<BranchGraph PullRequestTitle="Article search"
             PullRequestNumber="1024"
             SourceBranch="feat/search"
             TargetBranch="main"
             AutoPlay="false" />
```

Pass `Commits` ordered **oldest first** (the graph renders newest on top). Set `Parents` for multi-parent merges, `Body` and `Files` for the floating inspection card, and wire `OnStrategyChanged` or `OnSelectedCommitChanged` in C#:

```csharp
using AwA.Arc.Special;

var graph = new BranchGraph
{
    PullRequestTitle = "Article search",
    PullRequestNumber = 1024,
    SourceBranch = "feat/search",
    AutoPlay = false,
    Commits =
    [
        new("a41c0e7", "main", "Publish the help center", "Ines Duarte", "a41c0e7", "2 days ago", Additions: 512, Deletions: 0)
        {
            Files = 27,
        },
        new("6d2e9b1", "feat/search", "Index articles on save", "Ines Duarte", "6d2e9b1", "Yesterday", Additions: 186, Deletions: 11)
        {
            Body = "Each saved article is added to the search index right away.",
            Files = 6,
        },
        new("f03b58c", "main", "Upgrade to .NET 10", "Ines Duarte", "f03b58c", "3 hours ago", Additions: 9, Deletions: 9)
        {
            Parents = "a41c0e7",
            Files = 2,
        },
        new("b7a4e20", "feat/search", "Rank results by freshness", "Ines Duarte", "b7a4e20", "1 hour ago", Additions: 58, Deletions: 7)
        {
            Body = "Newer articles come first when two match equally well.",
            Files = 3,
        },
    ],
    OnStrategyChanged = strategy => Console.WriteLine($"Previewing: {strategy}"),
    OnSelectedCommitChanged = commit => Console.WriteLine($"Inspected: {commit?.Id ?? "none"}"),
};
```

### Controlling strategy, playback, and selection

- **Strategy selection**: Set `DefaultStrategy` for uncontrolled initialization or `Strategy` for controlled previews, or call `SelectStrategy(BranchGraphStrategy, bool)` via `OnReady`.
- **Playback lifecycle**: `AutoPlay` draws lines upward from the oldest commit on first sight and cycles strategies every `DwellSeconds` (`2.6s`). Hovering commits pauses cycling (resuming `ResumeAfterHoverSeconds` = `1.2s` after leaving), while the first click, tap, or key press stops autoplay permanently. Call `Play()`, `Pause()`, `TogglePlay()`, `StepForward()`, or `Restart()` imperatively, or set `StartsFinished = true` to open fully drawn without cycling.
- **Sample data**: `BranchGraphSamples.CreateCommits()` returns a fresh copy of the built-in 3-branch history.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Style` applies inline style declarations, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

- Reserves an `80px` lane gutter for up to three active lanes; each commit row is `44px` tall with ellipsis truncation on long messages.
- Below `720px` (`DateFrom`), the date column hides; below `560px` (`AuthorFrom`), the author hides; below `400px`, the hash column hides—all three remain available inside the floating detail card and accessible labels.
- Below `600px` (`NarrowWidth`), the strategy segmented control wraps onto its own full-width row beneath the header title.
- Tapping a commit on touch devices pins its detail card; tapping again or tapping outside dismisses it.

## Motion

- **First-load sweep**: Branch lanes draw upward from the oldest commit at `520 px/s`, landing each commit dot and raising `OnCommitDrawn` as the line reaches it.
- **Rebase and squash**: Commits lift into flying cards staggered `0.15s` apart, arc into the target lane with landing rings, and flash rewritten hashes in OKLab accent before settling to muted text.
- **Merge**: Top rows make room smoothly while the merge commit lands and both branch lines draw into it.
- **Reduced motion**: Honors `ArcThemeManager.MotionLevel` and `MotionLevelOverride`. Under `Reduced` or `Off`, all commits render immediately with no first-load sweep, no autoplay cycle, and instant strategy switches and commit inspection.

## Accessibility and keyboard

- The header strategy picker uses `role="radiogroup"` with `aria-checked` state on each strategy option (`Before`, `Merge`, `Rebase`, `Squash`).
- Commits form a single tab stop; focusing enters on the newest commit and exposes the hash, branch, author, date, diff stats, and branch heads in its accessible description.
- Strategy summaries are announced in a polite live region on user selection without announcing background autoplay cycles.
- Branch ref pills, merge ring icons, and `+` / `−` diff counters ensure state never relies on color alone.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between the strategy `radiogroup`, playback buttons (if shown), and the commit list |
| `ArrowLeft` / `ArrowRight` (on strategies) | Select `Before`, `Merge`, `Rebase`, or `Squash` immediately |
| `ArrowUp` / `ArrowDown` (on commits) | Move focus to the previous or next commit and show its detail card |
| `Home` / `End` | Jump to the newest or oldest commit (or first/last strategy when focused on strategies) |
| `Enter` / `Space` | Pin or toggle the focused commit's detail card |
| `Escape` | Dismiss the pinned commit detail card |

## API reference

Public properties and callbacks on `BranchGraph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the header strategy segmented control. |
| `AutoPlay` | `bool` | `true` | Plays the first-load draw-in sweep and cycles strategies automatically until user interaction. |
| `DefaultStrategy` | `BranchGraphStrategy` | `BranchGraphStrategy.Before` | Initial strategy when `Strategy` is uncontrolled. |
| `Labels` | `BranchGraphLabels` | `BranchGraphLabels` | Localization strings and formatters for strategies, summaries, and stats. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `PullRequestNumber` | `int` | `0` | Pull request number used in generated merge messages and squash titles. |
| `PullRequestTitle` | `string?` | `null` | Pull request title used in the header and squash commit message. |
| `SelectedCommit` | `BranchGraphCommit?` | `null` | Controlled pinned commit whose detail card stays open. |
| `ShowPlaybackControls` | `bool` | `true` | Shows or hides the optional playback buttons when controls are visible. |
| `SourceBranch` | `string?` | `null` | Name of the pull request's source branch. Inferred automatically if omitted. |
| `Speed` | `double` | `1` | Animation playback speed multiplier (`0` snaps transitions immediately). |
| `StartsFinished` | `bool` | `false` | Opens with all commits already drawn and skips the initial cycle. |
| `Strategy` | `BranchGraphStrategy?` | `null` | Controlled strategy value (`Before`, `Merge`, `Rebase`, or `Squash`). |
| `TargetBranch` | `string?` | `null` | Name of the target branch. Inferred from the base branch if omitted. |
| `Title` | `string?` | `null` | Primary heading displayed in the card header. |
| `Commits` | `IReadOnlyList<BranchGraphCommit>?` | `null` | Commit history listed oldest first; `null` uses the built-in 3-branch sample. |
| `OnCommitDrawn` | `Action<BranchGraphCommit, int, BranchGraphCommitKind>?` | `null` | Raised as each commit lands during the first-load sweep. |
| `OnReady` | `Action<BranchGraph>?` | `null` | Raised once mounted with the live `BranchGraph` instance. |
| `OnSelectCommit` | `Action<BranchGraphCommit>?` | `null` | Raised when a commit is clicked or selected via keyboard. |
| `OnSelectedCommitChanged` | `Action<BranchGraphCommit?>?` | `null` | Raised when the pinned commit changes (`null` when cleared). |
| `OnStrategyChanged` | `Action<BranchGraphStrategy>?` | `null` | Raised whenever the active integration strategy changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `CurrentStrategy` | `BranchGraphStrategy` | `—` | Read-only active integration strategy. |
| `HeadingText` | `string` | `—` | Read-only resolved header title text. |
| `IsCycling` | `bool` | `—` | Read-only flag indicating whether strategy auto-cycling is active. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `RevealedCount` | `int` | `—` | Read-only count of commits revealed during the draw-in sweep. |
| `SummaryText` | `string` | `—` | Read-only summary sentence for `CurrentStrategy`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, flying commit arcs, and OKLab hash flashes. |
| `Reduced` | `1` | Reduced motion: opens finished and swaps strategies immediately. |
| `Off` | `2` | Motion disabled: all transitions snap instantaneously. |

### `BranchGraphCommit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable commit identifier referenced by `Parents`. |
| `Branch` | `string` | `—` | Branch name determining lane placement and ref pills. |
| `Message` | `string` | `—` | Single-line commit subject displayed in the row and card. |
| `Author` | `string` | `""` | Commit author name shown in wide rows and the detail card. |
| `Hash` | `string?` | `null` | Short commit hash displayed in the row and rewritten on rebase. |
| `Date` | `string` | `""` | Relative or formatted timestamp string. |
| `Kind` | `BranchGraphCommitKind` | `Commit` | Visual node role (`Commit`, `Branch`, or `Merge`). |
| `Tag` | `string?` | `null` | Optional tag badge rendered alongside branch pills. |
| `Additions` | `int?` | `null` | Optional added line count shown as `+N` in the detail card. |
| `Deletions` | `int?` | `null` | Optional removed line count shown as `−N` in the detail card. |
| `Parents` | `string?` | `null` | Parent commit IDs separated by commas, spaces, or semicolons (first parent stays on this branch). |
| `Body` | `string?` | `null` | Optional extended commit message body shown in the detail card (up to 2 lines). |
| `Files` | `int?` | `null` | Optional number of files changed, displayed in the detail card footer. |
| `AuthorColor` | `Color?` | `null` | Optional author avatar hue override when `AuthorAvatar` is not provided. |
| `AuthorAvatar` | `Bitmap?` | `null` | Optional author avatar bitmap rendered in the detail card. |

### `BranchGraphCommitKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Commit` | `0` | Standard single-parent commit rendered as a solid lane dot. |
| `Branch` | `1` | Commit marking where a new branch diverges from its base lane. |
| `Merge` | `2` | Multi-parent merge commit rendered as a ring with a merge icon. |

### `BranchGraphLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Describe` | `Func<string, string, string, string, string>` | `—` | Accessible commit summary formatter `(message, id, branch, author)`. |
| `Before` | `string` | `"Before"` | Label for the unmodified history strategy button. |
| `Merge` | `string` | `"Merge"` | Label for the merge strategy button. |
| `Rebase` | `string` | `"Rebase"` | Label for the rebase strategy button. |
| `Squash` | `string` | `"Squash"` | Label for the squash strategy button. |
| `StrategyGroup` | `string` | `—` | Accessible name for the strategy `radiogroup`. |
| `JustNow` | `string` | `"Just now"` | Timestamp label applied to newly synthesized merge/squash commits. |
| `CommitList` | `string` | `—` | Accessible label for the commit list region. |
| `GraphName` | `Func<string, string, string, string>` | `—` | Accessible graph name formatter `(title, source, target)`. |
| `BeforeSummary` | `Func<string, string, int, int, string>` | `—` | Summary formatter `(source, target, ahead, behind)` for `Before`. |
| `HistorySummary` | `Func<int, int, string>` | `—` | Fallback summary formatter `(commits, branches)` when no PR target applies. |
| `MergeSummary` | `Func<int, string, string>` | `—` | Summary formatter `(count, target)` for `Merge`. |
| `RebaseSummary` | `Func<int, string, string>` | `—` | Summary formatter `(count, target)` for `Rebase`. |
| `SquashSummary` | `Func<int, string, string>` | `—` | Summary formatter `(count, target)` for `Squash`. |
| `MergeMessage` | `Func<int, string, string>` | `—` | Generated merge commit subject formatter `(prNumber, source)`. |
| `SquashMessage` | `Func<string, int, string>` | `—` | Generated squash commit subject formatter `(prTitle, prNumber)`. |
| `Stats` | `Func<int, int, int, string>` | `—` | Accessible diff stats formatter `(added, removed, files)`. |
| `Files` | `Func<int, string>` | `—` | File count formatter for the detail card footer. |
| `Heads` | `Func<string, string>` | `—` | Accessible formatter for branch head ref pills. |

### `BranchGraphStrategy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Before` | `0` | Displays the original unmerged commit history and ahead/behind summary. |
| `Merge` | `1` | Previews a two-parent merge commit joining source and target branches. |
| `Rebase` | `2` | Lifts and replays pull request commits onto the target tip with rewritten hashes. |
| `Squash` | `3` | Folds all pull request commits into a single commit on the target branch. |

## Related

- [Timeline](/arc/timeline): Linear chronological activity stream without branching lanes.
- [Reasoning tree](/arc/reasoning-tree): Tree-of-thought search visualization with scoring and pruning.
- [Agent timeline](/arc/agent-timeline): Multi-agent execution lanes over time.
- [Table](/arc/table): Full virtualized or paged commit history table for long logs.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/BranchGraph.cs`
- NuGet package: `AwAUI.Arc.Special`
