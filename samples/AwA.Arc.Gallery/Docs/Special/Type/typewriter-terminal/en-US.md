---
title: "Typewriter terminal"
summary: "Scripted streaming typewriter CLI playback block."
---

<Demo name="TypewriterTerminal" />

## When to use

`TypewriterTerminal` — Scripted streaming typewriter CLI playback block.

- Use when you need scripted streaming typewriter CLI playback block.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TypewriterTerminal` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official `AwA.Arc.TypewriterTerminal`.
- **Semantic roles**: `document`, `group`.
- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official `AwA.Arc.TypewriterTerminal`.

## API reference

Public properties and callbacks on `TypewriterTerminal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the script plays on its own once mounted (true); otherwise call Play. |
| `CaretColor` | `Color?` | `null` | Optional caret color override; defaults to TextSecondary. |
| `CaretStyle` | `TypewriterTerminalCaretStyle` | `TypewriterTerminalCaretStyle.Block` | Shape of the terminal caret (Block by default, matching official Arc). |
| `CommandDelay` | `TimeSpan` | `TimeSpan` | The pause between a command's last keystroke and its output, as if Enter was pressed and the program started. |
| `Height` | `double?` | `null` | Optional fixed terminal window height in pixels; enables scrolling to follow the newest line. |
| `IsLooping` | `bool` | `false` | Whether the script starts over after LoopDelay at the final prompt. |
| `LoopDelay` | `TimeSpan` | `TimeSpan` | How long a looping script rests at the final prompt before it starts over. |
| `MaxWidth` | `double?` | `null` | Optional maximum terminal width in pixels. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override; defaults to the active Arc theme motion level. |
| `OutputDelay` | `TimeSpan` | `TimeSpan` | The pause between two lines of output. |
| `Prompt` | `string` | `"$"` | The prompt drawn before each command (a space follows it). |
| `ReplayText` | `string` | `"Replay"` | The label of the Replay button. |
| `ShowsControls` | `bool` | `false` | Whether optional inline Play/Pause and Speed controls show in the title bar. |
| `ShowsCopy` | `bool` | `false` | Whether an optional Copy-commands icon button shows in the title bar. |
| `ShowsReplay` | `bool` | `true` | Whether a Replay button shows in the title bar once a non-looping script has finished. |
| `SpeedMultiplier` | `double` | `1` | Optional playback speed multiplier applied to TypingSpeed (default 1.0). |
| `Title` | `string?` | `"Terminal"` | The title in the window's bar, also its accessible name. |
| `TypingSpeed` | `double` | `28` | The typing pace in characters per second; each keystroke varies around it (default 28). |
| `Lines` | `IReadOnlyList<TypewriterTerminalLine>?` | `null` | The script, in order: commands to type and lines of output. |
| `ControllerRef` | `Action<TypewriterTerminal>?` | `null` | Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests). |
| `OnCompleted` | `Action?` | `null` | Raised when the last line is out. |
| `OnCopied` | `Action<string>?` | `null` | Raised when the Copy button or CopyCommands is invoked, passing the copied commands. |
| `OnLineCompleted` | `Action<int, TypewriterTerminalLine>?` | `null` | Raised when a line is complete: a command after its Enter, an output line as it appears. |
| `Class` | `string?` | `null` | Optional custom CSS classes appended to the outer terminal window. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CommandTranscript` | `string` | `not extracted` | Read-only command transcript state exposed by the component. |
| `CompletedLines` | `int` | `not extracted` | Read-only completed lines state exposed by the component. |
| `CurrentChars` | `int` | `not extracted` | Read-only current chars state exposed by the component. |
| `IsCaretShown` | `bool` | `not extracted` | Read-only is caret shown state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `Transcript` | `string` | `not extracted` | Read-only transcript state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TypewriterTerminalCaretStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Block` | `0` | Classic solid terminal block caret (official Arc default). |
| `Bar` | `1` | Slim 2px vertical bar caret. |
| `Underline` | `2` | 2px horizontal underline caret. |

### `TypewriterTerminalLine` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Kind` | `TypewriterTerminalLineKind` | `—` | Structured data supplied by the consuming application. |
| `Tone` | `TypewriterTerminalTone` | `—` | Structured data supplied by the consuming application. |
| `Pause` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `Spans` | `IReadOnlyList<TypewriterTerminalSpan>?` | `—` | Collection data supplied by the consuming application. |

### `TypewriterTerminalLineKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Command` | `0` | Typed character by character after the prompt. |
| `Output` | `1` | Printed whole, as a program's output. |

### `TypewriterTerminalSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `TypewriterTerminalTone` | `—` | Structured data supplied by the consuming application. |
| `Bold` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Dim` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TypewriterTerminalTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | The terminal's text color. |
| `Muted` | `1` | Quieter text, for progress and comments. |
| `Accent` | `2` | The accent color, for links and highlights. |
| `Success` | `3` | The success color. |
| `Warning` | `4` | The warning color. |
| `Danger` | `5` | The danger color, for errors. |

## Related

- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.

## Source

- `src/AwA.Arc.Special.Motion/Type/TypewriterTerminal.cs`
- NuGet package: `AwAUI.Arc.Special`
