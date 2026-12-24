---
title: "Code magic move"
summary: "A code block that animates between snippet versions: unchanged words glide to their new line and column, removed words lift out, and new code types in behind an accent caret."
---

<Demo name="CodeMagicMove" />

## When to use

`CodeMagicMove` illustrates how a code snippet evolves from one version to the next. Each step holds a snapshot with a short title and optional description. When advancing between steps, retained tokens glide smoothly to their new line and column, removed tokens fade and lift upward, and newly introduced code types in character by character behind an accent caret while the surface height animates to match the new line count. Lines added by the active step retain a subtle accent tint and left gutter rule, while the header reports `+added` and `−removed` line counts. Step indicator pips, keyboard navigation, and horizontal drag scrubbing walk through every change on a single retained `DrawingSurface` with zero per-frame DOM rebuilds.

- **API documentation and onboarding walkthroughs** that teach a workflow by building a call or component up step by step.
- **Release notes and migration guides** that highlight exact additions and refactors between two versions of a configuration or service method.
- **Interactive developer landing pages** where visitors can pause, jump directly to a step, or scrub back and forth across a refactor.

## When not to use

- **A single static snippet intended for copying**: use [Code block](/arc/code-block) with its built-in copy button.
- **Full-file code reviews or side-by-side diffs**: use [Diff editor](/arc/diff-editor); `CodeMagicMove` is designed for focused, screen-sized snippets.
- **Streaming command-line sessions with timed output**: use [Typewriter terminal](/arc/typewriter-terminal) when simulating terminal commands and program stdout.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<CodeMagicMove FileName="client.ts"
               Language="ts"
               Label="Quick start"
               AutoPlay="true"
               Steps="@_steps" />
```

### C#

```csharp
using AwA.Arc.Special;

IReadOnlyList<CodeMagicMoveStep> steps =
[
    CodeMagicMoveStep.From(
        "Open a connection",
        """
        const db = connect();
        """),
    CodeMagicMoveStep.From(
        "Pass your settings",
        """
        const db = connect({
          url: process.env.DATABASE_URL,
        });
        """,
        "Read the address from the environment."),
];

var walkthrough = new CodeMagicMove
{
    FileName = "client.ts",
    Language = "ts",
    Label = "Quick start",
    Steps = steps,
    OnValueChanged = (index, step) => Console.WriteLine($"Step {index + 1}: {step.Title}"),
};
```

### Steps and controlled state

`Steps` accepts an `IReadOnlyList<CodeMagicMoveStep>` containing each snapshot's `Title`, `FileName` (falling back to the component's `FileName` when empty), `Code`, and optional `Caption` (also exposed as `Description` or via `CodeMagicMoveStep.From(...)`). If `Steps` is `null` or empty, `CodeMagicMove` falls back to a built-in three-step C# `WeatherService.cs` example. Tabs normalize to two spaces and shared leading indentation is stripped automatically.

`Value` sets a controlled step index; leaving it `null` lets the component manage `CurrentIndex` internally. `OnValueChanged` fires with the new index and `CodeMagicMoveStep` whenever a move begins toward another step or a drag commits. You can also drive transitions imperatively via `Next()`, `Previous()`, and `GoTo(index)` (or attach `ControllerRef`).

### Autoplay and playback controls

When `AutoPlay` is `true` (default), the walkthrough rests on each step for `Interval` (`3.2 s` by default) while filling the active step pill, then advances and loops from the last step back to the first. Autoplay pauses temporarily on mouse hover and sets local pause (`IsPaused` / `OnPausedChanged`) once the user manually steps, drags, or clicks the header Play/Pause button. Call `Play()`, `Pause()`, or `TogglePlay()` to control playback from code, and adjust `Speed` (default `1.0`) to scale move duration proportionally.

### Syntax highlighting and token matching

`Language` controls syntax token classification (defaults to `"csharp"`, supporting languages such as `"tsx"`, `"ts"`, `"csharp"`, and `"json"`). Between consecutive steps, `CodeMagicMove` first aligns tokens along the longest common sequence and then pairs remaining identical tokens by nearest distance so relocated lines glide cleanly rather than retyping. Lines containing at least one newly typed token receive the accent band and left indicator rule, and header counts summarize non-blank added and removed lines.

### Anatomy and states

1. **Header (`arc-code-magic-move-header`)**: Shows the file icon and resolved `CurrentFileName` (falling back to `Label`), `+AddedLines` / `−RemovedLines` counters (hidden on step `0`), and the Play/Pause toggle button.
2. **Code surface (`arc-code-magic-move-surface`)**: A focusable `DrawingSurface` painting line numbers, changed-line bands, gliding/lifting/typing syntax tokens, accent typing caret, and keyboard focus outline.
3. **Footer (`arc-code-magic-move-footer`)**: Displays the active step's `Title` and `Caption` beside the Previous button, animated step indicator dots, and Next button.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- **Removal and glide**: Removed tokens fade and lift `0.28` lines over `262 ms`. Kept tokens glide for at least `720 ms` (`600 ms + 35 ms` per line traveled), delayed by `100 ms` when removals occur and staggered by `12 ms` per lower line. Line numbers and surface height follow the interpolated line count along the same curve.
- **Typing and bands**: At `60%` of the glide, newly added tokens type in at ~`28 chars/s` (`35.5 ms/char`, capped at `1475 ms` for large diffs), fading each word in over `50 ms`; the accent caret holds `50 ms` after the final character and fades out over `300 ms`, while changed-line bands fade in over `220 ms`.
- **Interactive scrubbing and rubber-banding**: Dragging horizontally (`6 px` slop) scrubs the move timeline directly, committing past `1/3` of the `0.6 × width` span or on flicks `>= 500 px/s`, and rewinding at `1.5×` speed otherwise. Stepping backward mid-move reverses the active timeline, while jumping to another step rebases smoothly from every token's current position. Dragging past the first or last step stretches against a `40 px` rubber band (`20 px` dead zone) and settles via a critically damped spring.
- **Step pips and `MotionLevel`**: Active step pips expand from `6 px` to `24 px` over `440 ms`. Honors `ArcThemeManager.MotionLevel`: **Full** plays all word flight, typing, spring rubber-band, and autoplay animations; **Reduced** and **Off** disable autoplay and snap steps, bands, and counts immediately.

## Accessibility and keyboard

- **Semantic roles**: The code `DrawingSurface` exposes `role="group"`, `TabIndex="0"`, and a dynamic `aria-label` formatted as `"{Label}, step {n} of {total}"`.
- **Control labels**: Header Play/Pause (`"Pause walkthrough"` / `"Play walkthrough"`), Previous (`"Previous step"`), Next (`"Next step"`), and every step dot (`"Step {n}: {Title}"`) render as focusable `<button>` elements with explicit `aria-label` values.
- **Non-color cues**: Changes are communicated through numeric `+`/`−` line counters, step titles/captions, and a `2 px` left accent rule on changed lines rather than color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves focus between the code surface, footer navigation buttons, step dots, and header Play/Pause button. |
| `ArrowLeft` / `ArrowUp` | Jumps to the previous step and pauses autoplay. |
| `ArrowRight` / `ArrowDown` | Jumps to the next step and pauses autoplay. |
| `Home` | Jumps to the first step and pauses autoplay. |
| `End` | Jumps to the last step and pauses autoplay. |

## Responsive and performance notes

- **Responsive font fitting & compact footer**: Code size automatically scales between `13 px` and `10.5 px` so the widest step fits without wrapping or colliding. Below `520 px` surface width, the footer stacks into a compact layout with the caption on its own row and `44 px` tall touch targets for step dots.
- **Zero-rebuild rendering**: Token positioning, syntax colors, line-height interpolation, and step dot progress all render via `DrawingSurface` + `InvalidatePaint` on `UIClock` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, and methods on `CodeMagicMove` (inherits `AwAUI.UI.Component`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for the caret, changed-line bands, and active dot fill. |
| `AutoPlay` | `bool` | `true` | Whether the walkthrough automatically advances through steps, looping from last back to first. |
| `FileName` | `string?` | `null` | Default file name shown in the header when a step's own `FileName` is empty. |
| `Interval` | `TimeSpan` | `3.2 s` | How long autoplay rests on a step before advancing; the active dot fills meanwhile. |
| `IsPaused` | `bool?` | `null` | Optional controlled pause flag. Stepping, dragging, or clicking pause sets local pause. |
| `Label` | `string` | `"Code Magic Move"` | Accessible name of the walkthrough (also used as header fallback when `FileName` is empty). |
| `Language` | `string` | `"csharp"` | Language used to classify syntax tokens (e.g. `csharp`, `tsx`, `ts`, `json`). |
| `Speed` | `double` | `1.0` | Multiplies the pace of every move (must be finite and positive). |
| `Value` | `int?` | `null` | Optional controlled step index. When `null`, the component manages its own index. |
| `Steps` | `IReadOnlyList<CodeMagicMoveStep>?` | `null` | Ordered code versions to walk through (defaults to a 3-step `WeatherService.cs` sample when `null`). |
| `ControllerRef` | `Action<CodeMagicMove>?` | `null` | Optional callback invoked with this instance once mounted for imperative control. |
| `OnPausedChanged` | `Action<bool>?` | `null` | Raised when the pause state changes. |
| `OnValueChanged` | `Action<int, CodeMagicMoveStep>?` | `null` | Raised when a move starts toward a different step or when a drag commits to one. |
| `Class` | `string?` | `null` | Optional custom CSS classes appended to the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AddedLines` | `int` | `0` (step 0) | Read-only number of non-blank lines added in the current step relative to the previous step. |
| `CurrentFileName` | `string` | `""` | Read-only resolved file name shown in the header for the current step. |
| `CurrentIndex` | `int` | `0` | Read-only clamped index of the currently active step. |
| `CurrentStep` | `CodeMagicMoveStep?` | `—` | Read-only active `CodeMagicMoveStep`, or `null` if no steps exist. |
| `IsMoving` | `bool` | `false` | Read-only indicator of whether a move animation or drag scrub is currently active. |
| `IsPlaying` | `bool` | `true` | Read-only indicator of whether autoplay is actively running under `ArcMotionLevel.Full`. |
| `RemovedLines` | `int` | `0` (step 0) | Read-only number of non-blank lines removed in the current step relative to the previous step. |
| `Next()` | `void` | `—` | Moves to the next step (no-op at the last step). |
| `Previous()` | `void` | `—` | Moves to the previous step (no-op at the first step). |
| `GoTo(int index)` | `void` | `—` | Programmatically moves to the clamped step index. |
| `Play()` | `void` | `—` | Clears pause and resumes autoplay, advancing immediately if idle. |
| `Pause()` | `void` | `—` | Pauses autoplay at the current step. |
| `TogglePlay()` | `void` | `—` | Toggles between playing and paused states. |

## Supporting types

### `CodeMagicMoveStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Short step title rendered in the footer caption and step dot `aria-label`. |
| `FileName` | `string` | `—` | Step-specific file name overriding `CodeMagicMove.FileName` when non-empty. |
| `Code` | `string` | `—` | Source snippet for this step (tabs normalize to 2 spaces and shared indentation is trimmed). |
| `Caption` | `string?` | `null` | Optional explanatory subtitle displayed beneath `Title` in the footer. |
| `Description` | `string?` | `null` | Read-only alias returning `Caption`. |
| `From(title, code, description, fileName)` | `static CodeMagicMoveStep` | `—` | Convenience factory inheriting `CodeMagicMove.FileName` when `fileName` is omitted. |

## Related

- [Code block](/arc/code-block): Static syntax-highlighted code block with one-click copy support.
- [Diff editor](/arc/diff-editor): Side-by-side or unified diff viewer for larger file comparisons.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap board highlighting typed keys and shortcuts.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/CodeMagicMove.cs`
- NuGet package: `AwAUI.Arc.Special`
