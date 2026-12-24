---
title: "Terminal"
summary: "High-performance VT100/ANSI/xterm terminal emulator with SGR TrueColor, ASCII GlyphRun batching, Unicode/CJK wide glyphs, OSC hyperlinks, shell integration, IME composition, and row-cache painting."
---

<Demo name="VT100 / xterm Terminal Emulator" />

## When to use

`TerminalView` renders a full VT100/ANSI/xterm terminal surface on AwAUI's retained `DrawingSurface`, backed by any `ITerminalBackend` (defaulting to the pure-managed `ManagedVtBackend` or a live PTY bridge). It supports 16/256/TrueColor SGR attributes, ASCII `GlyphRun` batching alongside Unicode/CJK wide-glyph shaping, vector box-drawing custom glyphs, alternate screen buffers, scrollback search, text selection, IME preedit tracking, and OSC 2 / 8 / 52 / 133 protocols.

- **IDE and developer workbench panes**: set `ShowBorder="false"` and `FillContainer="true"` to dock a live shell, REPL, or build runner seamlessly inside `DockLayout` or `ResizablePanels`.
- **Operations and SSH consoles**: wire `OnData` to your PTY or SSH stream, handle OSC 8 clickable links (`OnLinkClick`), and inspect command phases via OSC 133 `OnShellCommand`.
- **CI logs, test runners, and structured CLI dashboards**: feed ANSI streams into `ManagedVtBackend` for crisp vector box-drawing tables, curly underlines, and zero-flicker `TerminalRowCache` repaints.
- **Multilingual terminal input**: track OS IME composition candidates directly at the active cursor cell through `TextInputClient` (`ITextInputClient`).

## When not to use

- **Typing animated demo scripts or read-only terminal transcripts**: use [Typewriter terminal](/arc/typewriter-terminal) or [Code block](/arc/code-block).
- **Editing source files with syntax highlighting and line numbers**: use [Code editor](/arc/code-editor).
- **Log inspection tables with filtering and column sorting**: use [Table](/arc/table) or [Data grid](/arc/data-grid).

## Usage

Install `AwAUI.Arc.Terminal` and register Arc theme tokens and terminal controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Terminal
```

```csharp
ArcTheme.Register();
AwA.Arc.Terminal.ArcTerminalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Terminal

<TerminalView Backend="@_vt"
              ShowHeader="true"
              ShowBorder="true"
              FontSize="13"
              LineHeight="1.25"
              Width="760"
              Height="340"
              OnData="@SendBytesToPty"
              OnLinkClick="@OpenTerminalLink" />
```

### Programmatic C# usage

Create a `ManagedVtBackend` (or custom `ITerminalBackend`), feed VT/ANSI sequences, listen to `OnData`, `OnViewportSizeChanged`, `OnShellCommand`, and `OnClipboardRequested`, or drive clipboard/IME methods imperatively:

```csharp
using AwA.Arc.Terminal;

var vt = new ManagedVtBackend(columns: 78, rows: 16);
vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");

var terminal = new TerminalView
{
    Backend = vt,
    ShowHeader = true,
    EnableClipboardShortcuts = true,
    AllowOsc52ClipboardWrite = true,
    Width = 760f,
    Height = 340f,
    OnData = bytes => WriteToPty(bytes),
    OnViewportSizeChanged = (cols, rows) => ResizePty(cols, rows),
    OnTitleChanged = title => UpdatePaneTitle(title),
    OnShellCommand = ev => TrackCommandPhase(ev.Phase, ev.ExitCode),
};
```

### Anatomy and states

1. **Optional title header (`ShowHeader`)**: displays the OSC 2 window title updated by the terminal backend alongside status chrome.
2. **Retained terminal grid surface**: paints background cells, selection highlights, search highlights, vector box-drawing glyphs (`CustomGlyphs`), text runs, underlines/strikethroughs, cursor shapes (`CursorBarWidth`, `CursorBlink`, `UnfocusedCursorStyle`), and `ImeCompositionText` preedit overlays.
3. **Framing (`ShowBorder` & `FillContainer`)**: `ShowBorder="true"` (default) frames the view in a rounded panel border; set `ShowBorder="false"` and `FillContainer="true"` to embed flat inside split IDE panels.

### Composition and shell properties

`TerminalView` merges `Class` onto the root container and forwards unmatched attributes through `Rest`. Exposes `ActiveBackend`, `Metrics`, `RowCache`, `TextInputClient`, and `IsImeComposing` for programmatic inspection and testing.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

Cursor blinking honors `CursorBlink` (`Off`, `On`, or `Program`), and per-row dirty tracking ensures only changed terminal rows repaint on output without layout shifts across `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Contrast enforcement**: set `MinimumContrastRatio` (for example `4.5`) so ANSI foreground colors automatically adjust luminance against cell backgrounds to maintain readable contrast.
- **Native IME & keyboard encoding**: `TextInputClient` keeps OS IME candidate windows aligned with the active cursor cell, while `OnSurfaceKeyDown`/`OnSurfaceKeyUp` encode VT, Win32-input-mode, and Kitty keyboard protocol sequences.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Cmd+C` (macOS) / `Ctrl+Shift+C` (Windows/Linux) | Copies the active terminal selection via `CopySelectionAsync()` when `EnableClipboardShortcuts` is `true`. |
| `Cmd+V` (macOS) / `Ctrl+Shift+V` (Windows/Linux) | Pastes clipboard text via `PasteFromClipboardAsync()` when `EnableClipboardShortcuts` is `true`. |
| Printable keys / `Ctrl` / `Alt` / Navigation keys | Encodes VT/xterm/Kitty key sequences and emits raw bytes through `OnData`. |
| IME composition keys | Routed through `TextInputClient` (`UpdateImeComposition` / `CommitImeText`) without duplicate keystrokes. |

## Responsive and performance notes

- **Row-level dirty caching & GlyphRun batching**: `TerminalRowCache` tracks row hashes to skip clean rows, while contiguous ASCII spans batch into `GlyphRun` draw calls with `[ThreadStatic]` rect/line scratch lists.
- **Dynamic grid resizing**: when `FillContainer="true"` (or `Width`/`Height` is `<= 0` or `NaN`), `TerminalView` computes `(cols, rows)` from the measured surface box and `CellMetrics`, raising `OnViewportSizeChanged(cols, rows)`.

## API reference

Public properties and callbacks on `TerminalView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowOsc52ClipboardWrite` | `bool` | `true` | Automatically writes OSC 52 clipboard payloads to `PlatformServices.Clipboard`. |
| `Backend` | `ITerminalBackend?` | `null` | Terminal engine (`ManagedVtBackend` or custom PTY bridge); created internally when `null`. |
| `BoldIsBright` | `bool` | `false` | Renders bold standard-palette text using bright ANSI color indices (`8–15`). |
| `CursorBarWidth` | `float` | `2` | Stroke thickness in logical pixels for bar-style cursors. |
| `CursorBlink` | `TerminalCursorBlink` | `TerminalCursorBlink.Program` | Cursor blink policy (`Off`, `On`, or `Program`-controlled via DECSET). |
| `CursorTextColor` | `Color?` | `null` | Optional override color for text drawn underneath a solid block cursor. |
| `CustomGlyphs` | `bool` | `true` | Draws crisp geometric box-drawing, block-element, and powerline glyphs directly. |
| `EnableClipboardShortcuts` | `bool` | `true` | Enables `Cmd+C`/`Cmd+V` (macOS) and `Ctrl+Shift+C`/`Ctrl+Shift+V` (Windows/Linux). |
| `FillContainer` | `bool` | `false` | Expands the terminal surface dynamically to fill its parent container bounds. |
| `FontFamily` | `string` | `"ui-monospace, SFMono-Regular, Menlo, monospace"` | Monospace font stack used to measure `CellMetrics` and shape glyphs. |
| `FontSize` | `float` | `13` | Font size in logical pixels. |
| `ForwardBackendOutput` | `bool` | `false` | Forwards protocol replies from an external `Backend.OutputReady` event to `OnData`. |
| `Height` | `float` | `400` | Explicit terminal height in device-independent units (ignored when `FillContainer` is `true`). |
| `ImeCompositionText` | `string?` | `null` | Optional externally supplied IME preedit text rendered at the cursor position. |
| `IsFocused` | `bool` | `true` | Controls focused vs unfocused cursor appearance when native focus is not active. |
| `LineHeight` | `double` | `1.25` | Line-height multiplier applied to font metrics to compute `CellHeight`. |
| `LinkForeground` | `Color?` | `null` | Optional highlight color applied to hovered OSC 8 hyperlinks. |
| `MinimumContrastRatio` | `double` | `1` | Minimum WCAG contrast ratio (`1.0–21.0`) enforced between cell foreground and background. |
| `Padding` | `float` | `8` | Inner padding around the terminal character grid in logical pixels. |
| `ShowBorder` | `bool` | `true` | Wraps the terminal in a rounded panel border; set `false` for flush IDE panes. |
| `ShowHeader` | `bool` | `false` | Displays the OSC 2 terminal title bar above the grid. |
| `TextBlink` | `bool` | `true` | Enables rendering of SGR blink attributes. |
| `UnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle.Hollow` | Cursor appearance when the terminal loses focus (`None`, `Hollow`, or `Solid`). |
| `Width` | `float` | `720` | Explicit terminal width in device-independent units (ignored when `FillContainer` is `true`). |
| `HoveredLink` | `IReadOnlyList<CellSpan>?` | `null` | Highlighted cell spans for the currently hovered OSC 8 hyperlink. |
| `OnBell` | `Action?` | `null` | Invoked when the backend receives an ASCII BEL (`\x07`) control character. |
| `OnClipboardRequested` | `Action<TerminalClipboardRequest>?` | `null` | Raised when the backend receives an OSC 52 clipboard write or query sequence. |
| `OnData` | `Action<byte[]>?` | `null` | Callback receiving encoded VT keystrokes, pasted text, and committed IME bytes. |
| `OnLinkClick` | `Action<string>?` | `null` | Invoked with the target URI when the user clicks an OSC 8 hyperlink. |
| `OnShellCommand` | `Action<TerminalShellCommandEvent>?` | `null` | Raised when OSC 133 shell integration markers (`A`/`B`/`C`/`D`) arrive. |
| `OnTitleChanged` | `Action<string>?` | `null` | Invoked when an OSC 0/2 title sequence updates the terminal title. |
| `OnViewportSizeChanged` | `Action<int, int>?` | `null` | Raised whenever measured `(cols, rows)` grid dimensions change. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBackend` | `ITerminalBackend` | `—` | Read-only active backend (`Backend` if assigned, otherwise the owned `ManagedVtBackend`). |
| `IsImeComposing` | `bool` | `false` | Read-only flag indicating an active OS IME preedit session. |
| `Metrics` | `CellMetrics` | `—` | Read-only resolved monospace cell dimensions and text baseline offsets. |
| `RowCache` | `TerminalRowCache` | `—` | Per-row dirty-check cache minimizing software/GPU repaints. |
| `TextInputClient` | `ITextInputClient` | `—` | Read-only native IME bridge wired to the terminal surface. |

## Supporting types

### `CellMetrics` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CellWidth` | `float` | `—` | Width of a single monospace column cell in logical pixels. |
| `CellHeight` | `float` | `—` | Height of a single terminal row in logical pixels. |
| `Baseline` | `float` | `—` | Distance from the top of the cell to the text baseline. |
| `UnderlineY` | `float` | `—` | Vertical offset for SGR underline strokes. |
| `StrikethroughY` | `float` | `—` | Vertical offset for SGR strikethrough strokes. |
| `StrokeThickness` | `float` | `—` | Line thickness used for underlines, strikethroughs, and box drawing. |

### `CellSpan` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Zero-based row index of the cell span. |
| `StartColumn` | `int` | `—` | Inclusive starting column index. |
| `EndColumn` | `int` | `—` | Exclusive or inclusive ending column index of the span. |

### `TerminalClipboardRequest` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Selection` | `string` | `—` | Clipboard target selector from the OSC 52 sequence (e.g. `"c"` or `"p"`). |
| `Text` | `string?` | `—` | Decoded UTF-8 payload to write to the clipboard when `IsQuery` is `false`. |
| `IsQuery` | `bool` | `—` | True when the remote program requested a clipboard read (`?`) rather than a write. |

### `TerminalCursorBlink` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Off` | `0` | Disables cursor blinking regardless of VT sequences. |
| `On` | `1` | Keeps cursor blinking enabled continuously. |
| `Program` | `2` | Defers cursor blinking state to VT DECSET `12` control sequences (default). |

### `TerminalRowCache` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hits` | `long` | `0` | Number of row paint checks satisfied by cached row state. |
| `Misses` | `long` | `0` | Number of rows requiring repaint due to content or style changes. |
| `Count` | `int` | `0` | Number of row entries currently retained in the cache. |

### `TerminalShellCommandEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Phase` | `TerminalShellCommandPhase` | `—` | OSC 133 lifecycle phase (`A`, `B`, `C`, or `D`). |
| `ExitCode` | `int?` | `—` | Optional process exit code reported on `CommandFinished` (`OSC 133;D`). |
| `RawPayload` | `string?` | `—` | Raw parameter payload carried inside the OSC 133 sequence. |

### `TerminalShellCommandPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `PromptStart` | `0` | Shell prompt began (`OSC 133;A`). |
| `CommandStart` | `1` | User command input began after the prompt (`OSC 133;B`). |
| `CommandExecuted` | `2` | Command execution started and output is streaming (`OSC 133;C`). |
| `CommandFinished` | `3` | Command finished executing with an optional `ExitCode` (`OSC 133;D`). |

### `TerminalUnfocusedCursorStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Hides the cursor completely when the terminal does not have focus. |
| `Hollow` | `1` | Draws an outlined hollow block cursor when unfocused (default). |
| `Solid` | `2` | Keeps a filled block cursor visible even when unfocused. |

## Related

- [Typewriter terminal](/arc/typewriter-terminal): Animated replay terminal for product walkthroughs and scripted output.
- [Code editor](/arc/code-editor): Syntax-highlighted editable source buffer.
- [Code block](/arc/code-block): Read-only code snippet container with copy trigger.
- [PDF viewer](/arc/pdf-viewer): Multi-page PDF viewer with search, outline, and text selection.

## Source

- `src/AwA.Arc.Terminal/Rendering/TerminalView.cs`
- NuGet package: `AwAUI.Arc.Terminal`
