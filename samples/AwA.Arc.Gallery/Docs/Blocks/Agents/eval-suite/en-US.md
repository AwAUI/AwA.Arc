---
title: "Eval suite"
summary: "An evaluation suite for a prompt or a model: test cases run on a baseline and a candidate version, both pass rates with the change in points, every case marked passing, failing, regressed or fixed, filters for regressions, and an open case inspector with word diff or side-by-side outputs."
---

<Demo name="Eval suite" />

## When to use

`EvalSuite` compares a baseline prompt or model version (`v2.3 production`) against incrementing candidate versions (`v2.4`, `v2.5`, `v2.6`, …) across regression test cases before shipping. A three-tile KPI strip reports the baseline pass rate, candidate pass rate with point delta, and regression/fixed counts. Below it, status filter pills (`All`, `Regressed`, `Fixed`, `Passing`, `Failing`) and comparison mode toggles (`Word diff`, `Side by side`) let engineers isolate regressions and inspect outputs inline. Clicking `Run eval` advances through a 3-stage candidate cycle: run `#2` fixes the PII redaction regression (`ev-3`), run `#3` also fixes the strict JSON extraction failure (`ev-5`), and subsequent runs cycle modulo 3.

- **Pre-release prompt & guardrail verification**: Confirm boundary checks (such as refund escalation thresholds and PII redaction rules) improve without introducing regressions.
- **Model or version comparison**: Inspect baseline vs. candidate outputs either side by side with `PASS` / `FAIL` labels or as an inline word-level diff.
- **Regression triage**: Jump directly to `Regressed` or `Failing` cases using counted filter pills.

## When not to use

- **Blind preference voting between two models**: Use [Model arena](/arc/model-arena) when humans vote on open-ended responses without automated pass/fail checks.
- **Editing a single prompt in isolation**: Use [Prompt studio](/arc/prompt-studio) when tuning prompt wording and variables before running a full regression suite.
- **Dense multi-metric tabular results**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) when displaying dozens of numeric evaluation columns per case.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<EvalSuite Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new EvalSuite
{
    Class = "max-w-6xl",
}
```

### Anatomy and comparison modes

- **Header bar**: Shows the diff-compare icon, `"Eval suite"` title, subtitle, and `Run eval (#N)` primary button; re-running increments the run counter and candidate version (`v2.{3 + runCount}`) while cycling through 3 fix stages (`(runCount - 1) % 3`: run `#2` turns `ev-3` PII redaction into `Fixed`, run `#3` also turns `ev-5` JSON extraction into `Fixed`, and run `#4` resets to the initial baseline set).
- **KPI summary strip (`grid-cols-1 sm:grid-cols-3`)**: Displays `Baseline pass rate` (`v2.3 production`), `Candidate pass rate` with signed `+N pts` / `-N pts` delta, and `Regressions` paired with fixed count.
- **Toolbar**: Five counted status filter pills (`All`, `Regressed`, `Fixed`, `Passing`, `Failing`) on the left and `Word diff` / `Side by side` mode pills on the right.
- **Case list & detail inspector (`lg:grid-cols-5`)**: Left column lists each case with its title, truncated prompt input, and status badge (`Passing`, `Fixed`, `Regressed`, `Failing`); right column shows the selected case's full header, `Prompt input`, and either `AiBlockParts.RenderWordDiffInline` (`Word diff`) or two side-by-side `Baseline (v2.3)` / `Candidate (v2.{3 + runCount})` cards with `PASS` / `FAIL` indicators. When a filter matches zero cases in the current run, both columns show empty states with a `Show all cases` reset pill.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Case row buttons use `.arc-ai-card` transitions (`160ms var(--ease-arc-standard)`) for hover and active selection states.
- Filter and view-mode pills use `.arc-block-pill` transitions (`150ms`), while KPI tiles transition colors smoothly.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches transitions to `120ms` opacity fades, and **Off** snaps all updates immediately.

## Accessibility and keyboard

- Word diff deletions and insertions never rely on color alone: `.arc-ai-diff-del` applies `line-through` alongside danger styling, and `.arc-ai-diff-ins` pairs bold weight with success styling.
- Filter pills and mode switches use `type="button"` with `aria-pressed`, and every case row is a focusable `button` (`type="button"`) with `:focus-visible` ring styling.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces when an evaluation run completes.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across `Run eval`, status filter pills, `Word diff` / `Side by side` toggles, and the case list buttons. |
| `Enter` or `Space` | Runs a new evaluation pass, applies a status filter, switches diff mode, or opens the focused case in the inspector. |

## API reference

Public properties on `EvalSuite` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Prompt studio](/arc/prompt-studio): Author and test single system prompts with variables before running suite checks.
- [Model arena](/arc/model-arena): Side-by-side blind comparison and voting between two models.
- [Agent builder](/arc/agent-builder): Configure agent instructions, tools, and knowledge sources beside a live test chat.
- [Table](/arc/table): Display wide multi-column evaluation matrices and metrics.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/EvalSuite.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
