---
title: "Code review"
summary: "A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved."
---

<Demo name="Code review" />

## When to use

`CodeReview` places a complete pull request review workflow inside one self-contained card, built for developer consoles and internal review tools where reviewers inspect diffs before shipping:

- **Pull request line reviews.** File tabs show `+additions` / `-deletions` counts and track which files have been marked `Viewed`. Clicking any diff line opens an inline comment composer directly below that line.
- **Resolvable threads and one-click suggestions.** Open review threads render with an `Avatar`, author name, line reference, and a **Resolve** action that collapses the conversation into a single muted bar with **Reopen**. Threads carrying a suggested code replacement expose an **Apply suggestion** button that updates the diff line in place.
- **In-card approval.** The header action toggles between **Approve PR** and **Approved**, updating a polite `BlockAnnouncer` region when approved.

## When not to use

- **Displaying a read-only code snippet.** Use [Code block](/arc/code-block) when reviewers do not comment or apply suggestions.
- **Comparing raw text without review threads.** Use [Diff editor](/arc/diff-editor) for side-by-side editing or plain comparisons.
- **Watching an AI agent stream live edits.** Use [Agent run](/arc/agent-run) when presenting autonomous execution steps.
- **Multi-message general chat threads.** Use [Comment thread](/arc/comment-thread) for standalone nested discussions not anchored to diff lines.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and App block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-4xl p-6">
    <CodeReview PullRequestTitle="PR #418 · Add 30s grace window for concurrent token refresh"
                Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class PullRequestReviewPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new CodeReview
            {
                PullRequestTitle = "PR #418 · Add 30s grace window for concurrent token refresh",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and interactive flow

- **Header bar**: Renders the `GitCompareArrows` icon, `PullRequestTitle`, a live viewed-file counter (`1 of 2 files viewed · Click any diff line to comment`), and the **Approve PR** / **Approved** toggle button.
- **File tab bar**: Lists each changed file (`src/Auth/TokenStore.cs`, `tests/Auth/TokenStoreTests.cs`) with a viewed check icon, addition/deletion counters, and a `Viewed` `Checkbox` synchronized with the active file.
- **Diff lines & inline composer**: Added (`+`) and removed (`-`) lines use semantic `bg-success-subtle/35` and `bg-danger-subtle/35` shading. Clicking any line opens an inline `Input` composer (`Leave a review comment on line ...`) with a `Comment` button.
- **Review threads & suggestions**: Each active thread displays the reviewer's `Avatar`, comment body, optional `Suggested change` block with **Apply suggestion** -> **Applied to diff**, and **Resolve** / **Reopen** folding.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Transitions across file tabs, approval state, and resolved thread collapse follow `ArcThemeManager.MotionLevel`: **Full** uses smooth state transitions, **Reduced** simplifies movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Diff lines render explicit `+`, `-`, and space gutter prefixes alongside line numbers so additions and deletions never rely on color alone.
- Approving the pull request updates a polite `BlockAnnouncer` region (`"Pull request approved"`).
- Keyboard users can **Tab** across the **Approve PR** button, file tabs, `Viewed` checkbox, diff line buttons, and thread action buttons, triggering any control with **Enter** or **Space**.

## API reference

Public properties on `CodeReview`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PullRequestTitle` | `string` | `"PR #418 · Add 30s grace window for concurrent token refresh"` | Pull request title displayed in the block header bar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/CodeReview.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
