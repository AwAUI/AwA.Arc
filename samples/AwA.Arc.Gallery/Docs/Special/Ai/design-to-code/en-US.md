---
title: "Design to code"
summary: "Visual wireframe-to-code generation preview panel."
---

<Demo name="Interactive Design-to-Code pipeline" />

## When to use

`DesignToCode` — Visual wireframe-to-code generation preview panel.

- Use when you need visual wireframe-to-code generation preview panel.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Empty drop zone & file import workflow

Setting Source = null opens on the dashed drop zone showing accepted image formats (PNG, JPEG or WebP, up to 10 MB), Choose file, Use sample, and the footer Import design file action.

<Demo name="Empty drop zone & file import workflow" />

### Responsive stacked & compact layouts

Follows the card's own width automatically: side-by-side at ≥ 640 px, stacked below 640 px, icon-only Import & omitted status filename below 520 px, and hidden model/meta captions below 440 px.

<Demo name="Responsive stacked & compact layouts" />

## Anatomy and states

Use DesignToCode to visualize screenshot- or frame-to-code pipelines with linked layout regions, OKLCH syntax-highlighted streaming code, and an interactive preview tab.

`DesignToCode` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Split Design-to-Code generator built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Design pane: theme-aware 240 × 300 Pricing Card sketch or dropped bitmap fitted with aspect ratio preserved, 1 px Accent scan line + 28 px trailing band, detected region callout boxes + positioned tags with 160 ms fade-in, drop zone with file validation, drag cover, Remove, Choose file, and Use sample.
- Output pane: file header with model mark & name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.
- Footer: retained crossfading status bar, Import design file action, and Quick-spring Generate / Stop / Regenerate / Try again action.
- Responsive `640 / 520 / 440 px` breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and `data-slot` attributes.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `status`, `tab`, `tablist`.
- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Output pane: file header with model mark & name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.
- **Responsive**: Responsive `640 / 520 / 440 px` breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and `data-slot` attributes.
- **Responsive**: Use DesignToCode to visualize screenshot- or frame-to-code pipelines with linked layout regions, OKLCH syntax-highlighted streaming code, and an interactive preview tab.
- **Performance**: Output pane: file header with model mark & name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.

## API reference

Public properties and callbacks on `DesignToCode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptedFileTypes` | `string` | `"image/png,image/jpeg,image/webp"` | Accepted image file types (MIME types, `image/*`, or extensions). |
| `AutoPlay` | `bool` | `true` | Loops the built-in simulation under Full motion (plays once under Reduced/Off) and stops on first interaction. |
| `FileName` | `string` | `"PricingCard.tsx"` | The generated file name shown in the code header, status line, and copy button label. |
| `Labels` | `DesignToCodeLabels` | `Default` | All localizable UI strings, status formatters, and screen-reader announcements. |
| `Language` | `string` | `"tsx"` | Syntax highlighting language (e.g. `tsx`, `cs`, `html`, `vue`). |
| `MaxFileSize` | `long` | `10485760` | Maximum accepted file size in bytes (10 MB by default). |
| `Model` | `DesignToCodeModel?` | `null` | Model credited in the output header (display name, SVG mark, optional tint). |
| `ModelName` | `string` | `"Claude Sonnet · Vision"` | Legacy/convenience model display name. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedTargetId` | `string?` | `"tsx"` | Active output framework target id. |
| `ShowTargetTabs` | `bool` | `false` | Shows framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS) in the output pane. |
| `Simulation` | `DesignToCodeSimulation?` | `Default Pricing Card` | Built-in simulation played when no Generator is wired (sketch, 5 regions, TSX/AwAUI/HTML targets, interactive preview). |
| `Source` | `DesignToCodeSource?` | `Sample pricing card` | Design image bitmap or theme-aware sketch; set null explicitly to open on the drop zone. |
| `SourceName` | `string` | `"pricing-card.png"` | Legacy/convenience design display name (overrides sample source name when set explicitly). |
| `View` | `DesignToCodeView` | `Code` | Active output layer (Code or Preview) with 100 ms / 160 ms crossfade. |
| `CodeLines` | `IReadOnlyList<string>?` | `null` | Legacy/convenience custom code lines list used during built-in simulation runs. |
| `Regions` | `IReadOnlyList<DesignToCodeRegion>?` | `null` | Legacy/convenience custom regions list used during built-in simulation runs. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `null` | Optional output framework target tabs (defaults to simulation targets when ShowTargetTabs is true). |
| `DesignFileImporter` | `Func<CancellationToken, Task<DesignToCodeSource>>?` | `null` | Custom async design-file importer for the footer Import button. |
| `Generator` | `Func<DesignToCodeSource, DesignToCodeContext, Task>?` | `null` | Custom async generator calling AddRegion and Write with CancellationToken support. |
| `OnChooseFileRequested` | `Func<bool>?` | `null` | Invoked when the choose file requested event occurs; inspect the delegate signature for its event payload. |
| `OnCompleted` | `Action<string>?` | `null` | Invoked when the completed event occurs; inspect the delegate signature for its event payload. |
| `OnCompletedArgs` | `Action<DesignToCodeCompletedEventArgs>?` | `null` | Invoked when the completed args event occurs; inspect the delegate signature for its event payload. |
| `OnCopied` | `Action<string>?` | `null` | Invoked when the copied event occurs; inspect the delegate signature for its event payload. |
| `OnPhaseChanged` | `Action<DesignToCodePhase>?` | `null` | Invoked after phase changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DesignToCode>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnTargetChanged` | `Action<DesignToCodeTarget>?` | `null` | Invoked after target changes; inspect the delegate signature for the updated value or event payload. |
| `OnViewChanged` | `Action<DesignToCodeView>?` | `null` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `null` | Custom live preview renderer invoked when the Preview tab opens after a finished run. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Code` | `string` | `not extracted` | Read-only code state exposed by the component. |
| `DetectedRegions` | `IReadOnlyList<DesignToCodeRegion>` | `not extracted` | Read-only detected regions state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | Read-only error message state exposed by the component. |
| `Phase` | `DesignToCodePhase` | `not extracted` | Read-only phase state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DesignToCodeCompletedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | The generated code. |
| `Design` | `DesignToCodeSource` | `—` | Structured data supplied by the consuming application. |
| `LineCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |

### `DesignToCodeContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the run is stopped or replaced. |

### `DesignToCodeLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The card's accessible name. |
| `Design` | `string` | `—` | The design side's heading and group name. |
| `Output` | `string` | `—` | The output side's group name. |
| `Sample` | `string` | `—` | The tag after the sample design's name. |
| `DesignFile` | `string` | `—` | The tag after an imported frame's name. |
| `DropTitle` | `string` | `—` | The drop zone's heading. |
| `DropHint` | `Func<string, string, string>` | `—` | The drop zone's hint, from the accepted types ("PNG, JPEG or WebP") and the size limit ("10 MB"). |
| `ChooseFile` | `string` | `—` | The drop zone's file picker button. |
| `UseSample` | `string` | `—` | The drop zone's sample button. |
| `DropCover` | `string` | `—` | The cover shown while a file is dragged over the design side. |
| `Remove` | `string` | `—` | The name of the button that removes the design. |
| `Import` | `string` | `—` | The footer's import button (also its accessible name when it shows only its icon). |
| `Generate` | `string` | `—` | The main action before a run. |
| `Stop` | `string` | `—` | The main action while a run analyzes or writes. |
| `Regenerate` | `string` | `—` | The main action after a finished or stopped run. |
| `TryAgain` | `string` | `—` | The main action after a failed run. |
| `Code` | `string` | `—` | The Code segment of the view toggle. |
| `Preview` | `string` | `—` | The Preview segment of the view toggle. |
| `ViewToggle` | `string` | `—` | The view toggle's accessible name. |
| `Copy` | `Func<string, string>` | `—` | The copy button's accessible name, from the file name. |

### `DesignToCodeModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The file or frame name shown on the design side ("pricing-card.png"). |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `DesignToCodePhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No design yet: the design side shows the drop zone. |
| `Ready` | `1` | A design is in place and nothing has been generated for it yet. |
| `Analyzing` | `2` | The scan line crosses the design and its layout regions appear. |
| `Writing` | `3` | Code streams in beside the design, region by region. |
| `Done` | `4` | The code is finished. |
| `Stopped` | `5` | The person stopped the run; the partial code is kept. |
| `Error` | `6` | The run failed; the status names the problem and the fix. |

### `DesignToCodePricingPreview` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsYearly` | `bool` | `—` | Whether the Yearly billing option ($19/month) is active. |
| `ShownPrice` | `int` | `—` | Numeric value supplied by the consuming application. |
| `OnReady` | `Action<DesignToCodePricingPreview>?` | `—` | Optional callback fired when the preview mounts so the host can invoke `PreviewAction`. |

### `DesignToCodeRegion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `X` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `—` | Numeric value supplied by the consuming application. |
| `W` | `float` | `—` | Numeric value supplied by the consuming application. |
| `H` | `float` | `—` | Numeric value supplied by the consuming application. |
| `IsPercent` | `bool?` | `—` | Optional explicit coordinate mode; null auto-detects (`<= 1` as normalized fraction, otherwise percent). |
| `Width` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Height` | `float` | `—` | Numeric value supplied by the consuming application. |

### `DesignToCodeSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Source` | `DesignToCodeSource?` | `—` | Structured data supplied by the consuming application. |
| `Regions` | `IList<DesignToCodeRegion>?` | `—` | Collection data supplied by the consuming application. |
| `Parts` | `IList<DesignToCodeSimulationPart>?` | `—` | Collection data supplied by the consuming application. |
| `Model` | `DesignToCodeModel?` | `—` | Structured data supplied by the consuming application. |
| `FileName` | `string?` | `—` | Text data supplied by the consuming application. |
| `Language` | `string?` | `—` | Text data supplied by the consuming application. |
| `FrameName` | `string?` | `—` | Text data supplied by the consuming application. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `—` | Collection data supplied by the consuming application. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PreviewAction` | `Action<DesignToCodePricingPreview>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `DesignToCodeSimulationPart` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `RegionId` | `string?` | `—` | Text data supplied by the consuming application. |

### `DesignToCodeSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The file or frame name shown on the design side ("pricing-card.png"). |
| `Kind` | `DesignToCodeSourceKind` | `—` | Where the design came from. |
| `Image` | `Bitmap?` | `—` | The rendered design bitmap; null draws Sketch when provided. |
| `Sketch` | `DesignToCodeSketch?` | `—` | Draws the design in code in the card's theme colors when Image is null. |
| `SketchSize` | `Size` | `—` | The sketch's natural size: the design preserves its aspect ratio (240 × 300 by default). |
| `FilePath` | `string?` | `—` | Optional source file path. |
| `Size` | `long?` | `—` | The file's size in bytes, when known. |

### `DesignToCodeSourceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sample` | `0` | A sample design, such as a simulation's. |
| `File` | `1` | A screenshot dropped on the card or chosen with a file picker. |
| `DesignFile` | `2` | A frame imported from a design file. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DesignToCode.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
