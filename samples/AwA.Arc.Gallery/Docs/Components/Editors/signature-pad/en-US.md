---
title: "Signature pad"
summary: "Freehand vector signature pad rendered on a retained DrawingSurface with quadratic curve smoothing, pen pressure, undo/redo, read-only replay, and SVG/PNG export."
---

<Demo name="Sign" />

## When to use

`SignaturePad` captures hand-drawn signatures on a retained `DrawingSurface` with smooth quadratic curve interpolation, pen pressure-sensitive stroke width modulation (`PressureSensitive`), Undo/Redo history, Clear, and pure-C# `ToSvg(...)` and `ToPng(...)` exports. Captured strokes are stored as portable, reflection-free `SignatureData` records that can be serialized, re-imported via `ImportData(...)`, or animated in read-only replay mode (`ReadOnly = true`).

- **Sales order forms and customer agreements**: embed a signing canvas (`Width >= 320` recommended) inside checkout or approval cards and export crisp PNGs or SVGs alongside the signer's typed name.
- **Delivery handoffs and field service sign-offs**: accept mouse, touch, or stylus input with pressure-sensitive nib modulation and instant Undo/Redo recovery.
- **Consent forms and audit trails**: persist `ExportData()` (`SignatureData`) with the record and render it later in `ReadOnly` mode with a `Replay` button (`ShowReplayButton`).

## When not to use

- **A typed name is sufficient**: use [Input](/arc/input) instead of requiring freehand drawing.
- **Deliberate confirmation without storing ink**: use [Hold to confirm](/arc/hold-to-confirm) or [Checkbox](/arc/checkbox).
- **Uploading an already-signed PDF or image file**: use [File dropzone](/arc/file-dropzone) or [Attachment panel](/arc/attachment-panel).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<SignaturePad Width="420"
              Height="160"
              StrokeWidth="2.5"
              OnChanged="@OnSignatureChanged" />
```

### Imperative C# usage with export and replay

```csharp
using AwA.Arc;

var pad = new SignaturePad
{
    Width = 420f,
    Height = 160f,
    StrokeWidth = 2.5f,
    PressureSensitive = true,
    OnChanged = () => Console.WriteLine("Signature updated"),
};

// Export strokes, SVG, or PNG (zero external dependencies)
SignatureData payload = pad.ExportData();
string svg = pad.ToSvg();
byte[] png = pad.ToPng(scale: 2);

// Render an immutable replay view from saved data
var replayPad = new SignaturePad
{
    Width = 420f,
    Height = 160f,
    ReadOnly = true,
    ShowReplayButton = true,
    Data = payload,
};
```

### Ink and compact approval pad

Adjust `Width`, `Height`, and `StrokeWidth` to embed a compact fine-nib signature pad inside approval cards or sidebars. Keep the pad at least `320 px` wide so pointer, trackpad, and stylus strokes feel natural above the dashed signing baseline.

<Demo name="Ink and compact approval pad" />

### Anatomy and states

1. **Drawing canvas** (`DrawingSurface`): renders a dashed baseline guide at 78% height, placeholder copy (`"Sign here"` or `"No signature"` in `ReadOnly`), and cached `VectorPath` strokes for `O(1)` history redraws during active pointer movement.
2. **Toolbar**: shows live stroke count (`"3 strokes"`) or input prompt (`"Draw with mouse, touch, or pen"`) alongside **Undo**, **Redo**, and **Clear** pill buttons (or **Replay** when `ReadOnly` and `ShowReplayButton` are true).
3. **Disabled (`Disabled`)**: dims the canvas to 55% opacity (`aria-disabled="true"`), blocks drawing, and disables all toolbar actions.
4. **Read-only (`ReadOnly`)**: displays bound `Data` (`aria-readonly="true"`), hides editing buttons, and optionally exposes `Replay()` (`ShowReplayButton`).

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Calling `Replay(durationMs)` animates recorded strokes progressively across the canvas on the root clock with zero DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: when `MotionLevel == ArcMotionLevel.Off`, `Replay()` completes immediately to show the full signature without timer ticks.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-readonly`, `aria-label` (`"Signature canvas"` in interactive mode, `"Signature preview"` in `ReadOnly` mode).
- Always pair `SignaturePad` with a visible field label or instruction indicating what the signer is approving.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the **Undo**, **Redo**, and **Clear** buttons (or **Replay** in `ReadOnly` mode). |
| `Enter` / `Space` | Activates the focused toolbar action button. |

## API reference

Public properties and callbacks on `SignaturePad`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Data` | `SignatureData?` | `null` | Optional signature data bound for declarative import or read-only replay. |
| `Disabled` | `bool` | `false` | Disables drawing and all toolbar controls. |
| `Height` | `float` | `160` | Canvas height in logical pixels (minimum `60`). |
| `PressureSensitive` | `bool` | `true` | Enables pen pressure-sensitive stroke width modulation. |
| `ReadOnly` | `bool` | `false` | Renders imported `Data` without editing controls; supports `Replay`. |
| `ShowReplayButton` | `bool` | `true` | Shows a `Replay` button in `ReadOnly` mode when strokes are present. |
| `StrokeWidth` | `float` | `2.5` | Base freehand ink stroke width in logical pixels (minimum `0.5`). |
| `Width` | `float` | `420` | Canvas width in logical pixels (minimum `80`). |
| `OnChanged` | `Action?` | `null` | Invoked when strokes are drawn, imported, undone, redone, or cleared. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `CanRedo` | `bool` | `read-only` | True when at least one undone stroke can be re-applied. |
| `CanUndo` | `bool` | `read-only` | True when at least one committed stroke can be undone. |
| `IsEmpty` | `bool` | `read-only` | True when no committed or active strokes are present. |
| `IsReplaying` | `bool` | `read-only` | True while stroke replay animation is running. |
| `StrokeCount` | `int` | `read-only` | Count of committed strokes currently on the pad. |

## Supporting types

### `SignatureData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Width` | `float` | `—` | Logical canvas width recorded when the signature was captured. |
| `Height` | `float` | `—` | Logical canvas height recorded when the signature was captured. |
| `StrokeWidth` | `float` | `—` | Default base stroke width recorded on the pad. |
| `Strokes` | `IReadOnlyList<SignatureStroke>` | `—` | Ordered list of captured freehand strokes. |

### `SignatureStroke` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Points` | `IReadOnlyList<SignaturePoint>` | `—` | Sampled points along the stroke path. |
| `BaseWidth` | `float` | `2.5` | Base stroke width in logical pixels used when rendering this stroke. |
| `HasPressure` | `bool` | `false` | True when `Points` carry varying pen-pressure samples. |

### `SignaturePoint` (record struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `X` | `float` | `—` | Horizontal coordinate in logical canvas pixels. |
| `Y` | `float` | `—` | Vertical coordinate in logical canvas pixels. |
| `Pressure` | `float` | `0.5` | Normalized stylus pressure in `[0, 1]` (`0.5` for mouse/touch). |

## Related

- [Input](/arc/input): Text input for a signer's printed name.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold confirmation button when no handwritten signature is needed.
- [File dropzone](/arc/file-dropzone): Upload an already-signed PDF or image file.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress and previews.

## Source

- `src/AwA.Arc.Extras/Editors/SignaturePad.cs`
- `src/AwA.Arc.Extras/Editors/SignaturePad/SignatureExport.cs`
- NuGet package: `AwAUI.Arc`
