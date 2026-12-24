---
title: "Terminal"
summary: "High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting."
---

<Demo name="VT100 / xterm Terminal Emulator" />

## When to use

`TerminalView` — High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.

- Use when you need high-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- **Developer and ops consoles**: embed live terminal emulation, PDF inspection, or native media playback directly in desktop apps.
- **Interactive 3D product previews**: load glTF/GLB assets with orbit camera controls, raycast picking, and lighting presets.
- **Synchronized caption and waveform playback**: review audio or video assets with frame-accurate seeking and keyboard shortcuts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Terminal` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Terminal
```

```csharp
ArcTheme.Register();
AwA.Arc.Terminal.ArcTerminalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TerminalView` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Supports SGR 16/256/TrueColor, native GPU/AwAUI.Text monospace rendering with ASCII GlyphRun batching and full Unicode/CJK shaping, row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights, keyboard encoding, and IME composition preview.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- **Performance**: Supports SGR 16/256/TrueColor, native GPU/AwAUI.Text monospace rendering with ASCII GlyphRun batching and full Unicode/CJK shaping, row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights, keyboard encoding, and IME composition preview.

## API reference

Public properties and callbacks on `TerminalView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowOsc52ClipboardWrite` | `bool` | `true` | When (default), OSC 52 clipboard write payloads are written to Clipboard. |
| `Backend` | `ITerminalBackend?` | `null` | Terminal engine (e.g. ManagedVtBackend or PTY bridge). |
| `BoldIsBright` | `bool` | `false` | Controls the bold is bright behavior or state. |
| `CursorBarWidth` | `float` | `2` | Controls the cursor bar width setting. |
| `CursorBlink` | `TerminalCursorBlink` | `TerminalCursorBlink.Program` | Selects the cursor blink mode or option. |
| `CursorTextColor` | `Color?` | `null` | Controls the cursor text color setting. |
| `CustomGlyphs` | `bool` | `true` | Controls the custom glyphs behavior or state. |
| `EnableClipboardShortcuts` | `bool` | `true` | Enables built-in clipboard shortcuts using Clipboard (`Cmd+C`/`Cmd+V` on macOS; `Ctrl+Shift+C`/`Ctrl+Shift+V` on Windows/Linux). |
| `FillContainer` | `bool` | `false` | When (or when Width/Height is NaN or <= 0), expands the terminal surface to fill its parent container dynamically. |
| `FontFamily` | `string` | `"ui-monospace, SFMono-Regular, Menlo, monospace"` | Text value controlling the component's font family content. |
| `FontSize` | `float` | `13` | Controls the font size setting. |
| `ForwardBackendOutput` | `bool` | `false` | When , protocol replies raised by an externally provided Backend via OutputReady are forwarded to OnData. Replies from the internally owned default backend are always forwarded. |
| `Height` | `float` | `400` | Height of the component or drawing surface, in device-independent units. |
| `ImeCompositionText` | `string?` | `null` | Text value controlling the component's ime composition text content. |
| `IsFocused` | `bool` | `true` | Controls whether the component is in the focused state. |
| `LineHeight` | `double` | `1.25` | Controls the line height setting. |
| `LinkForeground` | `Color?` | `null` | Controls the link foreground setting. |
| `MinimumContrastRatio` | `double` | `1` | Controls the minimum contrast ratio setting. |
| `Padding` | `float` | `8` | Controls the padding setting. |
| `ShowBorder` | `bool` | `true` | When (default), wraps the terminal in a rounded panel border. Set to to embed flat and borderless inside IDE panels. |
| `ShowHeader` | `bool` | `false` | Displays the OSC 2 terminal title bar and status chrome. |
| `TextBlink` | `bool` | `true` | Controls the text blink behavior or state. |
| `UnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle.Hollow` | Selects the unfocused cursor style mode or option. |
| `Width` | `float` | `720` | Width of the component or drawing surface, in device-independent units. |
| `HoveredLink` | `IReadOnlyList<CellSpan>?` | `null` | Collection or structured hovered link data consumed by the component. |
| `OnBell` | `Action?` | `null` | Invoked when the bell event occurs; inspect the delegate signature for its event payload. |
| `OnClipboardRequested` | `Action<TerminalClipboardRequest>?` | `null` | Raised when the backend receives an OSC 52 clipboard write or query request. |
| `OnData` | `Action<byte[]>?` | `null` | Callback receiving encoded VT keystrokes and committed IME text. |
| `OnLinkClick` | `Action<string>?` | `null` | Invoked when the link click event occurs; inspect the delegate signature for its event payload. |
| `OnShellCommand` | `Action<TerminalShellCommandEvent>?` | `null` | Raised when the backend receives OSC 133 shell integration markers (A/B/C/D). |
| `OnTitleChanged` | `Action<string>?` | `null` | Invoked after title changes; inspect the delegate signature for the updated value or event payload. |
| `OnViewportSizeChanged` | `Action<int, int>?` | `null` | Raised whenever the measured terminal grid dimensions `(cols, rows)` derived from the surface content box and real font CellMetrics change. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBackend` | `ITerminalBackend` | `not extracted` | Read-only active backend state exposed by the component. |
| `IsImeComposing` | `bool` | `not extracted` | Read-only is ime composing state exposed by the component. |
| `Metrics` | `CellMetrics` | `not extracted` | Read-only metrics state exposed by the component. |
| `RowCache` | `TerminalRowCache` | `—` | Per-row dirty-check cache minimizing software/GPU repaints. |
| `TextInputClient` | `ITextInputClient` | `not extracted` | Read-only text input client state exposed by the component. |

## Supporting types

### `CellMetrics` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CellWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `CellHeight` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Baseline` | `float` | `—` | Numeric value supplied by the consuming application. |
| `UnderlineY` | `float` | `—` | Numeric value supplied by the consuming application. |
| `StrikethroughY` | `float` | `—` | Numeric value supplied by the consuming application. |
| `StrokeThickness` | `float` | `—` | Numeric value supplied by the consuming application. |

### `CellSpan` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `StartColumn` | `int` | `—` | Numeric value supplied by the consuming application. |
| `EndColumn` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TerminalClipboardRequest` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Selection` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsQuery` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TerminalCursorBlink` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Off` | `0` |  |
| `On` | `1` |  |
| `Program` | `2` |  |

### `TerminalRowCache` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hits` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Misses` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TerminalShellCommandEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Phase` | `TerminalShellCommandPhase` | `—` | Structured data supplied by the consuming application. |
| `ExitCode` | `int?` | `—` | Structured data supplied by the consuming application. |
| `RawPayload` | `string?` | `—` | Text data supplied by the consuming application. |

### `TerminalShellCommandPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `PromptStart` | `0` |  |
| `CommandStart` | `1` |  |
| `CommandExecuted` | `2` |  |
| `CommandFinished` | `3` |  |

### `TerminalUnfocusedCursorStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Hollow` | `1` |  |
| `Solid` | `2` |  |

## Related

- [PDF viewer](/arc/pdf-viewer): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](/arc/audio-player): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](/arc/video-player): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](/arc/graphics-3d): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source

- `src/AwA.Arc.Terminal/Rendering/TerminalView.cs`
- NuGet package: `AwAUI.Arc.Terminal`
