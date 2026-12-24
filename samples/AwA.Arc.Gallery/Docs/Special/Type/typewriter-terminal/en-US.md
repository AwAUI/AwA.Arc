---
title: "Typewriter terminal"
summary: "A terminal window that plays a script, typing each command at a human pace and printing output line by line with a blinking caret."
---

<Demo name="TypewriterTerminal" />

## When to use

`TypewriterTerminal` renders a framed terminal window that performs a scripted CLI session. Command lines appear after a configurable `Prompt` and type out one character at a time at a slightly uneven human cadence; after `CommandDelay` (as if `Enter` were pressed), output lines print one by one with semantic tones, inline color spans, or ANSI SGR sequences. An active caret (`Block`, `Bar`, or `Underline`) stays solid while typing and blinks while idle, with optional title-bar Replay, Copy commands, and inline Play/Pause/Speed controls.

- **Install and quick-start sections** in documentation and product pages showing CLI commands alongside expected output.
- **Release notes and CLI changelogs** illustrating a short build, test, or deployment workflow.
- **Developer tool hero panels** that bring command-line products to life without embedded video files.

## When not to use

- **Interactive shells accepting live user input**: `TypewriterTerminal` only plays a predetermined script; pair it with [Terminal view](/arc/terminal-view) when displaying real terminal sessions.
- **Commands meant for multi-line manual selection**: animated typing is not selectable while playing; enable `ShowsCopy="true"` or pair with [Code block](/arc/code-block) / [Install snippet](/arc/install-snippet).
- **Large log streams**: every line is laid out on the control's `DrawingSurface`; keep scripts concise (a few dozen lines at most).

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

<TypewriterTerminal Title="~/projects/lantern"
                    IsLooping="true"
                    ShowsCopy="true"
                    MaxWidth="560"
                    Lines="@_lines" />
```

### C#

```csharp
using AwA.Arc.Special;

TypewriterTerminal? terminal = null;

var player = new TypewriterTerminal
{
    Title = "~/projects/lantern",
    Prompt = "$",
    IsLooping = true,
    ShowsCopy = true,
    ShowsControls = true,
    CaretStyle = TypewriterTerminalCaretStyle.Block,
    Lines =
    [
        TypewriterTerminalLine.Command("lantern init my-site"),
        TypewriterTerminalLine.Output("Creating a new site in ./my-site", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("Ready in 2.3s", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.9)),
        TypewriterTerminalLine.FromSpans(
        [
            new("  Local: ", TypewriterTerminalTone.Muted),
            new("http://localhost:4321", TypewriterTerminalTone.Accent, Bold: true),
        ]),
    ],
    ControllerRef = t => terminal = t,
    OnLineCompleted = (index, line) => Console.WriteLine($"Line {index}: {line.Text}"),
    OnCompleted = () => Console.WriteLine("Script finished"),
};
```

### Lines, tones, and rich spans

`Lines` holds an `IReadOnlyList<TypewriterTerminalLine>`. Construct entries using `TypewriterTerminalLine.Command(text, pause)` (typed character by character after `Prompt`) or `TypewriterTerminalLine.Output(text, tone, pause)` (printed whole). Available `TypewriterTerminalTone` values are `Default`, `Muted`, `Accent`, `Success`, `Warning`, and `Danger`. For multi-colored lines—such as flags, progress bars, or timings—use `TypewriterTerminalLine.FromSpans(...)` with `TypewriterTerminalSpan` items (`Bold`, `Dim`, and `Tone`), or embed standard ANSI SGR escape sequences directly in `Text`.

### Pace, scrolling, and title-bar chrome

- **Timing controls**: `TypingSpeed` sets characters per second (`28` by default, scaled by `SpeedMultiplier`); `CommandDelay` (`450 ms`) pauses after typing before the first output line; `OutputDelay` (`90 ms`) separates consecutive output lines; `IsLooping` restarts after `LoopDelay` (`3 s`) at the final prompt.
- **Window sizing & scrolling**: By default the terminal reserves the full script height so surrounding layout never shifts during playback. Set `Height` to cap the viewport and automatically scroll to follow each active line.
- **Title-bar actions**: `ShowsReplay` (`true` by default) reveals a Replay button (`ReplayText`) once a non-looping script completes. `ShowsCopy` adds a one-click command-copy button (`OnCopied` / `CommandTranscript`), and `ShowsControls` adds inline Play/Pause and `0.5×` / `1×` / `2×` speed cycle buttons.
- **Imperative playback**: Set `AutoPlay="false"` and control playback via `ControllerRef` using `Play()`, `Pause()`, `Restart()` (alias `Replay()`), `Complete()`, and `CopyCommands()`.

### Anatomy and states

1. **Title bar (`arc-typewriter-terminal-titlebar`)**: Three `11 px` macOS-style window dots (`aria-hidden="true"`), centered monospace `Title`, and right-aligned action buttons (`Play/Pause`, `Speed`, `Copy`, `Replay`).
2. **Scrollable screen (`arc-typewriter-terminal-scroll` / `arc-typewriter-terminal-screen`)**: A `DrawingSurface` laid out once per script change (`13 px` monospace, `1.65` line spacing) painting prompts, typed commands, multi-tone output, and the active caret (`Block`, `Bar`, or `Underline`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-warning`

## Motion

- **Humanized typing cadence**: Each command reveals its `Prompt` first, pauses `0.5 s` (`CommandLead`), and types characters at `TypingSpeed × SpeedMultiplier` with keystroke intervals varying naturally between `0.55×` and `1.45×` the mean. Output lines appear whole with no slide or fade.
- **Caret behavior**: The caret remains solid while typing and for `0.5 s` after the last keystroke, then blinks on a `1.06 s` period while waiting. On non-looping scripts, idle blinking stops after `12 s` (`IdleBlinkSeconds`) and rests solid to conserve frames.
- **`MotionLevel` support**: Honors `MotionLevel` or `ArcThemeManager.MotionLevel`: **Full** animates character-by-character typing and caret blinking; **Reduced** prints commands whole at their scheduled step time with a solid caret; **Off** reveals the entire script immediately (`Complete()`).

## Accessibility and keyboard

- **Semantic roles & full transcript**: The root container (`TabIndex="0"`) exposes `role="group"`, `aria-label` set to `Title`, and `aria-description` set to the complete plain-text `Transcript` (with prompts). The inner `DrawingSurface` exposes `role="document"` and `aria-label="{Transcript}"`, allowing screen readers to read the entire session immediately without waiting for typing.
- **Decorative chrome**: Window dots carry `aria-hidden="true"`, while title-bar Replay, Copy, Play/Pause, and Speed buttons are native `<button>` elements with descriptive `aria-label` attributes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the terminal root and any visible title-bar action buttons. |
| `Space` | Pauses or resumes playback when focus is on the terminal root. |
| `End` / `Enter` | Completes playback immediately (`Complete()`) so every line is shown at once. |
| `Home` | Restarts the script from line 0 (`Restart()`). |

## Responsive and performance notes

- **Layout-cached rendering**: `TypewriterTerminalPainter` caches `TextLayout` instances per script hash and theme palette, clipping active commands at the caret without per-frame text re-layout or DOM rebuilds.
- **Narrow viewports**: Monospace lines (`13 px`) wrap cleanly within the available width (command lines indent past the prompt width); keep commands concise or set `Height` to keep tall mobile scripts compact.

## API reference

Public properties, callbacks, and methods on `TypewriterTerminal` (inherits `AwAUI.UI.Component`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Automatically plays the script on mount; set `false` to start manually via `Play()`. |
| `CaretColor` | `Color?` | `null` | Optional caret color override (defaults to `TextSecondary`). |
| `CaretStyle` | `TypewriterTerminalCaretStyle` | `TypewriterTerminalCaretStyle.Block` | Caret shape (`Block`, `Bar`, or `Underline`). |
| `CommandDelay` | `TimeSpan` | `450 ms` | Pause between a command's last keystroke and its first output line. |
| `Height` | `double?` | `null` | Optional fixed terminal height in logical px, enabling auto-scroll to the active line. |
| `IsLooping` | `bool` | `false` | Restarts the script from line 0 after `LoopDelay` at the final prompt. |
| `LoopDelay` | `TimeSpan` | `3 s` | Pause at the final prompt before a looping script restarts. |
| `MaxWidth` | `double?` | `null` | Optional maximum terminal width in logical px. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (defaults to theme `MotionLevel`). |
| `OutputDelay` | `TimeSpan` | `90 ms` | Pause between consecutive output lines. |
| `Prompt` | `string` | `"$"` | Prompt prefix drawn before each command (followed by a space). |
| `ReplayText` | `string` | `"Replay"` | Label and `aria-label` of the title-bar Replay button. |
| `ShowsControls` | `bool` | `false` | Shows inline Play/Pause and speed multiplier controls in the title bar. |
| `ShowsCopy` | `bool` | `false` | Shows a Copy commands icon button in the title bar. |
| `ShowsReplay` | `bool` | `true` | Shows the Replay button when a non-looping script finishes. |
| `SpeedMultiplier` | `double` | `1.0` | Playback speed multiplier applied to `TypingSpeed` (`0.1`–`10.0`). |
| `Title` | `string?` | `"Terminal"` | Window title bar text and root `aria-label`. |
| `TypingSpeed` | `double` | `28` | Mean typing pace in characters per second. |
| `Lines` | `IReadOnlyList<TypewriterTerminalLine>?` | `null` | Ordered script lines (defaults to a 7-line `lantern` sample when `null`). |
| `ControllerRef` | `Action<TypewriterTerminal>?` | `null` | Optional callback invoked with this instance on mount for imperative control. |
| `OnCompleted` | `Action?` | `null` | Raised when the final line finishes. |
| `OnCopied` | `Action<string>?` | `null` | Raised when the Copy button or `CopyCommands()` runs, passing the copied text. |
| `OnLineCompleted` | `Action<int, TypewriterTerminalLine>?` | `null` | Raised with line index and record as each command or output line finishes. |
| `Class` | `string?` | `null` | Optional custom CSS classes appended to the outer terminal window. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CommandTranscript` | `string` | `""` | Read-only newline-joined command lines (excluding output). |
| `CompletedLines` | `int` | `0` | Read-only count of completed script lines. |
| `CurrentChars` | `int` | `0` | Read-only count of typed characters on the active command line. |
| `IsCaretShown` | `bool` | `true` | Read-only current visibility of the caret during blink/idle cycles. |
| `IsFinished` | `bool` | `false` | Read-only indicator of whether all lines have completed. |
| `IsPlaying` | `bool` | `false` | Read-only indicator of whether playback is currently active. |
| `Transcript` | `string` | `""` | Read-only full plain-text script including prompts. |
| `Play()` | `void` | `—` | Resumes playback from the current line, or restarts if finished and non-looping. |
| `Pause()` | `void` | `—` | Pauses playback at the current character and stops the frame loop. |
| `Restart()` / `Replay()` | `void` | `—` | Resets playback to line 0 and begins playing. |
| `Complete()` | `void` | `—` | Reveals every line immediately and raises `OnCompleted` if not yet finished. |
| `CopyCommands()` | `void` | `—` | Copies `CommandTranscript` (or `Transcript` if no commands) and raises `OnCopied`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Character-by-character typing and blinking caret animation. |
| `Reduced` | `1` | Commands appear whole at their scheduled step time with a solid caret. |
| `Off` | `2` | Disables motion and snaps every line to completed state immediately. |

### `TypewriterTerminalCaretStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Block` | `0` | Classic solid terminal block caret (default). |
| `Bar` | `1` | Slim `2 px` vertical bar caret. |
| `Underline` | `2` | `2 px` horizontal underline caret. |

### `TypewriterTerminalLine` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Command or output line text (supports ANSI SGR escape sequences). |
| `Kind` | `TypewriterTerminalLineKind` | `TypewriterTerminalLineKind.Output` | Whether the line types after `Prompt` (`Command`) or prints whole (`Output`). |
| `Tone` | `TypewriterTerminalTone` | `TypewriterTerminalTone.Default` | Semantic color tone applied to the line. |
| `Pause` | `TimeSpan` | `default` | Extra delay inserted before this line begins. |
| `Spans` | `IReadOnlyList<TypewriterTerminalSpan>?` | `null` | Optional styled segments overriding single-tone `Text` rendering. |
| `Command(text, pause)` | `static TypewriterTerminalLine` | `—` | Creates a `Command` line typed character by character after `Prompt`. |
| `Output(text, tone, pause)` | `static TypewriterTerminalLine` | `—` | Creates an `Output` line rendered in the given `TypewriterTerminalTone`. |
| `FromSpans(spans, kind, pause)` | `static TypewriterTerminalLine` | `—` | Creates a multi-segment line from `TypewriterTerminalSpan` items. |

### `TypewriterTerminalLineKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Command` | `0` | Typed character by character after `Prompt`. |
| `Output` | `1` | Printed whole as program output. |

### `TypewriterTerminalSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Segment text content. |
| `Tone` | `TypewriterTerminalTone` | `TypewriterTerminalTone.Default` | Semantic color tone for this segment. |
| `Bold` | `bool` | `false` | Renders the segment in bold weight. |
| `Dim` | `bool` | `false` | Dims the segment opacity for secondary metadata such as timings. |

### `TypewriterTerminalTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Primary terminal foreground color. |
| `Muted` | `1` | Subdued color for progress messages, flags, and comments. |
| `Accent` | `2` | Theme accent color for URLs, commands, and highlights. |
| `Success` | `3` | Semantic success color for passing checks and completion statuses. |
| `Warning` | `4` | Semantic warning color for skipped items or cautions. |
| `Danger` | `5` | Semantic danger color for failures and errors. |

## Related

- [Code block](/arc/code-block): Syntax-highlighted code snippet card with copy support.
- [Install snippet](/arc/install-snippet): Multi-step quick-start snippet sequence with copyable package commands.
- [Terminal view](/arc/terminal-view): Interactive terminal display for real CLI output streams.
- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.

## Source

- `src/AwA.Arc.Special.Motion/Type/TypewriterTerminal.cs`
- NuGet package: `AwAUI.Arc.Special`
