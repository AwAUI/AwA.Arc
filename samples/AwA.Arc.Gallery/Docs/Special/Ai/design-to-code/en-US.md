---
title: "Design to code"
summary: "A split screenshot-to-code pipeline card where a scan line detects layout regions, syntax-highlighted code streams in linked region by region, and a live preview sits one tab away."
---

<Demo name="Interactive Design-to-Code pipeline" />

## When to use

`DesignToCode` visualizes a screenshot- or design-frame-to-code pipeline in one split card. Users drop a UI screenshot onto the design pane or import a frame from a design file. A 1 px scan line sweeps across the design and detected layout regions appear as callout boxes with positioned tags. Code then streams into the output pane region by region with OKLCH syntax highlighting; hovering or focusing a region box or tag highlights its corresponding code lines, and hovering a code line highlights its box on the design. One segmented toggle away, the **Preview** tab renders the finished component interactively.

- **Design-to-code generators**: upload a screenshot or import a design-file frame and stream component code (with optional framework target tabs such as React / Tailwind, AwAUI C#, or HTML / CSS).
- **Explainable vision pipelines**: surface which layout regions the vision model detected before and while code streams out.
- **Product onboarding and showcases**: attach a `DesignToCodeSimulation` with a `Sketch` or bitmap so visitors see the full scan, region-linked streaming, and interactive preview loop without a backend.

## When not to use

- **Plain file uploads with no code generation**: use [File upload](/arc/file-upload) or a drop zone instead.
- **Finished code without a source design**: use [Code block](/arc/code-block) when there is no screenshot or region linkage to display.
- **A full multi-file IDE workspace**: compose a dedicated multi-pane layout rather than stretching this single-card pipeline.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<DesignToCode ShowTargetTabs="true"
              SelectedTargetId="tsx"
              AcceptedFileTypes="image/png,image/jpeg,image/webp"
              OnCompletedArgs="@HandleCompleted" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var card = new DesignToCode
{
    Source = null, // Open on the drop zone
    Model = new DesignToCodeModel("Claude Sonnet · Vision"),
    FileName = "PricingCard.tsx",
    Language = "tsx",
    Generator = async (source, context) =>
    {
        await foreach (var evt in visionBackend.StreamAsync(source, context.CancellationToken))
        {
            if (evt.Region is { } r)
            {
                context.AddRegion(new DesignToCodeRegion(r.Id, r.Label, r.X, r.Y, r.Width, r.Height));
            }
            else
            {
                context.Write(evt.Text, evt.RegionId);
            }
        }
    },
    OnCompletedArgs = e => SaveDraft(e.Code, e.LineCount, e.Elapsed),
};
```

Without a custom `Generator` and with `Simulation` set to `null`, the card opens on its drop zone. Leaving `Simulation` at its default plays the built-in Pricing Card simulation (including a theme-aware `DesignToCodeSketch`, five layout regions, React / AwAUI C# / HTML targets, and an interactive `DesignToCodePricingPreview`) on a loop while visible until the user interacts. Set `Source = null` explicitly when you want to start on the drop zone while keeping the **Use sample** fallback available.

### Anatomy

1. **Design pane**: header displaying `Source.Name`, a `"Sample"` or `"Design file"` tag, and a **Remove** button (`RemoveDesign()`); below it, either the fitted design canvas with 1 px Accent callout boxes and positioned region tags, or the dashed drop zone.
2. **Region callouts & tags**: each `DesignToCodeRegion` renders a 1 px Accent box and a focusable tag button aligned with its top edge (shifting inside the box when margin space is tight).
3. **Output pane**: header with file name, `Model` mark and name, **Code** / **Preview** segmented toggle, optional framework target tabs (`ShowTargetTabs`), and a morphing Copy → Check button (`1.9 s` hold); below it, a retained syntax-highlighted code surface with line numbers, hanging wrap indent, and region row tinting, or the crossfading Preview host.
4. **Footer**: crossfading status icon and message (with line count and elapsed time once done), **Import design file** (`DesignFileImporter` / `ImportDesignFileAsync()`), and the primary **Generate code** / **Stop** / **Regenerate** / **Try again** button.

### Pipeline phases

| `Phase` | Status bar | Primary action |
| --- | --- | --- |
| `Empty` | `Add a design to start` | `Generate code` (disabled) |
| `Ready` | `Ready pricing-card.png` | `Generate code` |
| `Analyzing` | `Analyzing layout pricing-card.png · 3 regions` | `Stop` |
| `Writing` | `Writing PricingCard.tsx · 5 regions` | `Stop` |
| `Done` | `Done PricingCard.tsx · 52 lines in 3.4s` | `Regenerate` |
| `Stopped` | `Stopped PricingCard.tsx · Partial code kept` | `Regenerate` |
| `Error` | Error message describing the failure and fix | `Try again` |

## Examples

### Empty drop zone & file import workflow

Setting `Source = null` opens the card on the dashed drop zone listing `AcceptedFileTypes` (`image/png,image/jpeg,image/webp`) and `MaxFileSize` (`10 MB`), with **Choose file** (`OnChooseFileRequested` + `LoadFile`), **Use sample** (`UseSample()`), and the footer **Import design file** (`DesignFileImporter`). Invalid file types or oversized files surface a clear inline error without discarding an existing design.

<Demo name="Empty drop zone & file import workflow" />

### Responsive stacked & compact layouts

`DesignToCode` adapts to its own card width rather than the viewport: at `>= 640 px` the design and output panes sit side by side (`344 px` design + flexible code); below `640 px` they stack vertically (`352 px` each) so height never jumps during streaming; below `520 px` the status omits the filename and **Import design file** collapses to an icon button with its accessible label intact; below `440 px` the model name and meta caption hide while preserving the model mark. Long code lines wrap with a hanging indent so the code pane never scrolls horizontally.

<Demo name="Responsive stacked & compact layouts" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnChooseFileRequested`, `OnCompleted`, `OnCompletedArgs`, `OnCopied`, `OnPhaseChanged`, `OnReady`, `OnTargetChanged`, `OnViewChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers are driven by a single `UIClock` loop with zero per-frame DOM rebuilds:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Scan line (`Analyzing`) | 1 px Accent scan line + 28 px trail sweeps across the design over 1 s | None | None |
| Layout regions | Callout boxes and tags fade in (`160 ms`) as the scan line crosses their top edge | Appear immediately | Appear immediately |
| Streaming code (`Writing`) | Word-paced batches (~34 ms, 3–8 words) fade in over `140 ms`; active region tints its rows | Streams one region part at a time | Streams one region part at a time |
| `Code` / `Preview` & status | Crossfades (`100 ms` out, `160 ms` in) | Short crossfade | Switches immediately |
| Built-in `AutoPlay` loop | Loops generate → code → preview while on screen until first interaction | Plays once | Plays once |

## Accessibility and keyboard

- Presents as a region named `"Design to code"` containing two named groups (`Design` and `Output`), with a polite live region (`aria-live="polite"`) announcing phase transitions, region counts, completion metadata, stops, and errors.
- Each detected region tag is a focusable button (`"Price: show its code"`) that highlights both its box on the design and its linked lines in the code pane—ensuring bidirectional inspection never depends on pointer hover.
- The Code area exposes `aria-busy` while streaming without flooding screen readers with individual token announcements.
- Code and Preview layers toggle visibility and tab order cleanly so hidden controls are skipped by `Tab`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through Remove, region tag buttons, framework target tabs, Code/Preview toggle, Copy, Import design file, and the primary action. |
| `ArrowLeft` / `ArrowRight` | Switches between `Code` and `Preview` on the segmented toggle or moves across target tabs. |
| `Enter` / `Space` | Activates the focused region tag, toggle, copy, file picker, or primary action. |
| `Escape` | Stops an active `Analyzing` or `Writing` run while preserving any partial code already streamed. |

## API reference

Public properties and callbacks on `DesignToCode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptedFileTypes` | `string` | `"image/png,image/jpeg,image/webp"` | Accepted image file types (MIME types, `image/*`, or extensions). |
| `AutoPlay` | `bool` | `true` | Loops the built-in simulation under `Full` motion (plays once under `Reduced`/`Off`) and stops on first interaction. |
| `FileName` | `string` | `"PricingCard.tsx"` | Generated file name shown in the code header, status line, and copy button label. |
| `Labels` | `DesignToCodeLabels` | `Default` | All localizable UI strings, status formatters, and screen-reader announcements. |
| `Language` | `string` | `"tsx"` | Syntax highlighting language (`tsx`, `cs`, `html`, `vue`, etc.). |
| `MaxFileSize` | `long` | `10485760` | Maximum accepted file size in bytes (10 MB by default). |
| `Model` | `DesignToCodeModel?` | `null` | Model credited in the output header (display name, SVG mark, optional tint). |
| `ModelName` | `string` | `"Claude Sonnet · Vision"` | Convenience model display name used when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `SelectedTargetId` | `string?` | `"tsx"` | Active output framework target id. |
| `ShowTargetTabs` | `bool` | `false` | Shows framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS) in the output pane. |
| `Simulation` | `DesignToCodeSimulation?` | `Default Pricing Card` | Built-in simulation played when no `Generator` is wired. |
| `Source` | `DesignToCodeSource?` | `Sample pricing card` | Design image bitmap or theme-aware sketch; set `null` explicitly to open on the drop zone. |
| `SourceName` | `string` | `"pricing-card.png"` | Convenience design display name overriding sample source name when set explicitly. |
| `View` | `DesignToCodeView` | `Code` | Active output layer (`Code` or `Preview`) with `100 ms` / `160 ms` crossfade. |
| `CodeLines` | `IReadOnlyList<string>?` | `null` | Convenience custom code lines list used during built-in simulation runs. |
| `Regions` | `IReadOnlyList<DesignToCodeRegion>?` | `null` | Convenience custom regions list used during built-in simulation runs. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `null` | Optional output framework target tabs (defaults to simulation targets when `ShowTargetTabs` is `true`). |
| `DesignFileImporter` | `Func<CancellationToken, Task<DesignToCodeSource?>>?` | `null` | Custom async design-file importer invoked by the footer Import button. |
| `Generator` | `Func<DesignToCodeSource, DesignToCodeContext, Task>?` | `null` | Custom async generator calling `AddRegion` and `Write` with `CancellationToken` support. |
| `OnChooseFileRequested` | `Func<bool>?` | `null` | Invoked when the user clicks Choose file; return `true` if the host handles the picker via `LoadFile`. |
| `OnCompleted` | `Action<string>?` | `null` | Invoked when generation finishes with the generated code string. |
| `OnCompletedArgs` | `Action<DesignToCodeCompletedEventArgs>?` | `null` | Invoked when generation finishes with code, design source, line count, and elapsed time. |
| `OnCopied` | `Action<string>?` | `null` | Invoked when the user copies the generated code. |
| `OnPhaseChanged` | `Action<DesignToCodePhase>?` | `null` | Invoked when `Phase` transitions. |
| `OnReady` | `Action<DesignToCode>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnTargetChanged` | `Action<DesignToCodeTarget>?` | `null` | Invoked when the user switches output framework target tabs. |
| `OnViewChanged` | `Action<DesignToCodeView>?` | `null` | Invoked when the active view toggles between `Code` and `Preview`. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node?>?` | `null` | Custom live preview renderer invoked when the `Preview` tab opens after a finished run. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Code` | `string` | `Read-only` | Read-only generated code currently displayed in the output pane. |
| `DetectedRegions` | `IReadOnlyList<DesignToCodeRegion>` | `Read-only` | Read-only list of layout regions detected in the current run. |
| `ErrorMessage` | `string?` | `Read-only` | Read-only error description when `Phase` is `Error` or validation fails. |
| `Phase` | `DesignToCodePhase` | `Read-only` | Read-only pipeline phase (`Empty`, `Ready`, `Analyzing`, `Writing`, `Done`, `Stopped`, `Error`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full scan line, fade-in regions, word-paced streaming, and crossfades. |
| `Reduced` | `1` | Reduced motion: no scan line; regions appear immediately and code arrives per part. |
| `Off` | `2` | Motion disabled: all phase transitions, code layers, and preview swaps snap immediately. |

### `DesignToCodeCompletedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | Full generated code string at completion. |
| `Design` | `DesignToCodeSource` | `—` | Design source passed into the completed run. |
| `LineCount` | `int` | `—` | Total number of lines in the generated code. |
| `Elapsed` | `TimeSpan` | `—` | Wall-clock duration of the generation run. |

### `DesignToCodeContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user stops, removes the design, or starts a replacement run. |

### `DesignToCodeLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Accessible name of the card region. |
| `Design` | `string` | `—` | Design pane heading and group label. |
| `Output` | `string` | `—` | Output pane accessible group label. |
| `Sample` | `string` | `—` | Tag badge shown beside the sample design's name. |
| `DesignFile` | `string` | `—` | Tag badge shown beside an imported design frame's name. |
| `DropTitle` | `string` | `—` | Drop zone heading text. |
| `DropHint` | `Func<string, string, string>` | `—` | Drop zone constraint hint formatted from accepted types and max size. |
| `ChooseFile` | `string` | `—` | Drop zone file picker button label. |
| `UseSample` | `string` | `—` | Drop zone sample restore button label. |
| `DropCover` | `string` | `—` | Overlay prompt displayed while dragging a file over the design pane. |
| `Remove` | `string` | `—` | Button label to remove the current design and return to the drop zone. |
| `Import` | `string` | `—` | Footer import button label (also used as `aria-label` in icon-only compact mode). |
| `Generate` | `string` | `—` | Primary action label in `Ready` phase. |
| `Stop` | `string` | `—` | Primary action label while `Analyzing` or `Writing`. |
| `Regenerate` | `string` | `—` | Primary action label after `Done` or `Stopped`. |
| `TryAgain` | `string` | `—` | Primary action label after `Error`. |
| `Code` | `string` | `—` | Label for the Code view toggle segment. |
| `Preview` | `string` | `—` | Label for the Preview view toggle segment. |
| `ViewToggle` | `string` | `—` | Accessible label for the Code / Preview segmented toggle. |
| `Copy` | `Func<string, string>` | `—` | Accessible label formatter for the copy button given `FileName`. |

### `DesignToCodeModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Model or agent name shown in the output header. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG glyph rendered beside `Name`. |
| `MarkColor` | `Color?` | `—` | Optional tint color for `Mark`. |

### `DesignToCodePhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No design loaded; the design pane shows the drop zone. |
| `Ready` | `1` | Design is loaded and ready to generate. |
| `Analyzing` | `2` | Scan line crosses the design and detected layout regions appear. |
| `Writing` | `3` | Syntax-highlighted code streams beside the design, linked region by region. |
| `Done` | `4` | Generation finished cleanly and `Preview` is available. |
| `Stopped` | `5` | Generation stopped early; partial streamed code is preserved. |
| `Error` | `6` | Generation or file validation failed; status describes the problem and fix. |

### `DesignToCodePricingPreview` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsYearly` | `bool` | `—` | Whether the Yearly billing option (`$19/month`) is active in the built-in preview. |
| `ShownPrice` | `int` | `—` | Currently displayed monthly dollar amount in the built-in preview. |
| `OnReady` | `Action<DesignToCodePricingPreview>?` | `—` | Optional callback fired when the preview mounts. |

### `DesignToCodeRegion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable region identifier linking boxes to code chunks. |
| `Label` | `string` | `—` | Short tag label rendered beside the region box (`"Price"`, `"Features"`). |
| `X` | `float` | `—` | Left coordinate (percentage `0..100` or normalized `0..1`). |
| `Y` | `float` | `—` | Top coordinate (percentage `0..100` or normalized `0..1`). |
| `W` | `float` | `—` | Region width in percentage or normalized units. |
| `H` | `float` | `—` | Region height in percentage or normalized units. |
| `IsPercent` | `bool?` | `—` | Explicit coordinate mode; `null` auto-detects (`<= 1` as normalized fraction, else percent). |
| `Width` | `float` | `—` | Alias for `W`. |
| `Height` | `float` | `—` | Alias for `H`. |

### `DesignToCodeSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Source` | `DesignToCodeSource?` | `—` | Design source (bitmap or `Sketch`) used by the simulation. |
| `Regions` | `IList<DesignToCodeRegion>?` | `—` | Layout regions revealed during the simulated `Analyzing` phase. |
| `Parts` | `IList<DesignToCodeSimulationPart>?` | `—` | Ordered code chunks tagged with optional `RegionId` links. |
| `Model` | `DesignToCodeModel?` | `—` | Credited model displayed in the output header during simulation. |
| `FileName` | `string?` | `—` | Simulated generated file name. |
| `Language` | `string?` | `—` | Syntax highlighting language for the simulated code. |
| `FrameName` | `string?` | `—` | Frame name applied when simulating **Import design file**. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `—` | Optional framework targets offered when `ShowTargetTabs` is `true`. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `—` | Preview factory used by the simulation's **Preview** tab. |
| `PreviewAction` | `Action<DesignToCodePricingPreview>?` | `—` | Optional action invoked during simulated autoplay preview holds. |

### `DesignToCodeSimulationPart` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Code fragment text streamed during simulation. |
| `RegionId` | `string?` | `—` | Optional `DesignToCodeRegion.Id` linking these lines to a box on the design. |

### `DesignToCodeSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | File or frame name shown in the design header (`"pricing-card.png"`). |
| `Kind` | `DesignToCodeSourceKind` | `—` | Origin of the design (`Sample`, `File`, or `DesignFile`). |
| `Image` | `Bitmap?` | `—` | Rendered design bitmap; `null` draws `Sketch` when provided. |
| `Sketch` | `DesignToCodeSketch?` | `—` | Theme-aware procedural sketch delegate drawn when `Image` is `null`. |
| `SketchSize` | `Size` | `—` | Natural sketch aspect size (`240 × 300` by default). |
| `FilePath` | `string?` | `—` | Optional source file path for host generators. |
| `Size` | `long?` | `—` | File size in bytes when known, validated against `MaxFileSize`. |

### `DesignToCodeSourceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sample` | `0` | Built-in or simulation sample design. |
| `File` | `1` | Image dropped onto the card or selected via file picker. |
| `DesignFile` | `2` | Frame imported from an external design tool. |

## Related

- [Code block](/arc/code-block): Standalone syntax-highlighted code viewer with copy action.
- [File upload](/arc/file-upload): General drag-and-drop file uploader without code generation.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DesignToCode.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
