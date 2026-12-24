---
title: "Smart form fill"
summary: "AI auto-fill preview populating structured form fields."
---

<Demo name="Paste-to-fill AI contact card" />

## When to use

`SmartFormFill` — AI auto-fill preview populating structured form fields.

- Use when you need AI auto-fill preview populating structured form fields.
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
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Invoice & billing extraction

Custom field schemas work seamlessly with the same extraction, confidence review, and source highlight pipeline. Click any sample pill or paste your own text and press Fill (or Cmd/Ctrl+Enter).

<Demo name="Invoice & billing extraction" />

### Stacked & narrow responsive layouts

Below 720 px content width the paste well stacks above the 2-column form grid; below 440 px every field spans full width and the footer stacks cleanly.

<Demo name="Stacked & narrow responsive layouts" />

## Anatomy and states

`SmartFormFill` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 1:1 fidelity rebuild of official `AwA.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide ≥720 px, Stacked <720 px, SingleColumn <440 px), and footer with animated status & Undo / Reset / Submit actions.
- Retained DrawingSurface rendering + imperative `SetValue`/`SetStyleOverride`/`SetAttributeOverride` driven by a unified UIClock frame loop so BuildCount stays strictly constant across 150+ animation frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-atomic`, `aria-description`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: 1:1 fidelity rebuild of official `AwA.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide ≥720 px, Stacked <720 px, SingleColumn <440 px), and footer with animated status & Undo / Reset / Submit actions.
- **Performance**: 1:1 fidelity rebuild of official `AwA.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide ≥720 px, Stacked <720 px, SingleColumn <440 px), and footer with animated status & Undo / Reset / Submit actions.
- **Performance**: Retained DrawingSurface rendering + imperative `SetValue`/`SetStyleOverride`/`SetAttributeOverride` driven by a unified UIClock frame loop so BuildCount stays strictly constant across 150+ animation frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `SmartFormFill`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Loops paste, fill, review, undo, and clear until user interaction. |
| `Description` | `string` | `"Paste a signature or notes..."` | Subtitle under the title; empty hides it. |
| `Labels` | `SmartFormFillLabels` | `SmartFormFillLabels.Default` | Localization strings and formatters. |
| `LayoutOverride` | `SmartFormFillLayout?` | `null` | Overrides responsive layout (SideBySide, Stacked, SingleColumn). |
| `ModelMark` | `SvgDocument?` | `null` | Model icon shown beside ModelName (defaults to Sparkles). |
| `ModelName` | `string?` | `"Claude Sonnet 4"` | Model name shown beside the paste well. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `ReviewThreshold` | `double` | `0.80` | Confidence threshold below which a field asks for review and blocks Save. |
| `Simulation` | `SmartFormFillSimulation?` | `null` | Built-in simulation preset played when no extractor is wired. |
| `SubmitLabel` | `string` | `"Save contact"` | Primary action button label. |
| `Text` | `string?` | `null` | Optional initial source text. |
| `Title` | `string` | `"New contact"` | Card title (falls back to Simulation.Title when not explicitly set). |
| `DefaultValues` | `IReadOnlyDictionary<string, string>?` | `null` | Optional starting field values keyed by field id. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `ContactFields()` | Form field schema with Kind, Placeholder, and FullSpan. |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `DefaultContactSamples()` | Sample paste snippets shown as pills and cycled by Try sample. |
| `ExtractAsync` | `Func<string, CancellationToken, Task<SmartFormFillResult>>?` | `null` | Async extractor with cancellation support (Stop/Escape cancels). |
| `Extractor` | `Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>?` | `null` | Synchronous extractor callback. |
| `OnFilled` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired when extraction completes. |
| `OnFilledDetailed` | `Action<SmartFormFillResult, int, int>?` | `null` | Detailed fill callback matching `AwA.Arc.SmartFormFillFilledEventArgs`. |
| `OnReady` | `Action<SmartFormFill>?` | `null` | Invoked once mounted with this component instance for imperative control. |
| `OnSubmitted` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired when the form is saved. |
| `OnUndone` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired after Undo restores prior values. |
| `OnValuesChanged` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Invoked whenever field values change (typed, filled, undone, or cleared). |
| `SubmitAsyncHandler` | `Func<IReadOnlyDictionary<string, string>, Task>?` | `null` | Optional async submit handler. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | Read-only current text state exposed by the component. |
| `Phase` | `SmartFormFillPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `ReviewCount` | `int` | `not extracted` | Read-only review count state exposed by the component. |
| `ShowingSource` | `bool` | `not extracted` | Read-only showing source state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |
| `Values` | `IReadOnlyDictionary<string, string>` | `not extracted` | Read-only values state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SmartFormFillField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Kind` | `SmartFormFillFieldKind` | `—` | Structured data supplied by the consuming application. |
| `Placeholder` | `string?` | `—` | Text data supplied by the consuming application. |
| `FullSpan` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Span` | `SmartFormFillSpan` | `—` | Structured data supplied by the consuming application. |

### `SmartFormFillFieldKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Plain text (a name, a job title, an address). |
| `Email` | `1` | An email address. |
| `Phone` | `2` | A phone number. |
| `Url` | `3` | A web address. |
| `Company` | `4` | A company name, with its logo (or a monogram) at the start of the input. |

### `SmartFormFillLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PasteHeading` | `string` | `—` | The heading of the paste well. |
| `PastePlaceholder` | `string` | `—` | The hint in the empty paste area. |
| `PastedText` | `string` | `—` | The accessible name of the paste area and of the pasted text view. |
| `ReadBy` | `Func<string, string>` | `—` | The model chip beside the paste well: "Read by" and the name (empty without one). |
| `TrySample` | `string` | `—` | The button that pastes the next sample. |
| `TrySampleNamed` | `Func<string, string>` | `—` | The accessible name of Try sample, from the sample's label: "Try sample: Email signature". |
| `Fill` | `string` | `—` | The button that reads the text. |
| `Stop` | `string` | `—` | The button that stops a read. |
| `EditText` | `string` | `—` | The button that returns from the pasted text view to the paste area. |
| `Undo` | `string` | `—` | The Undo button. |
| `Reset` | `string` | `—` | The Reset button. |
| `Review` | `string` | `—` | The badge of a field that asks for review. |
| `Checked` | `string` | `—` | The badge of a field the user confirmed. |
| `Edited` | `string` | `—` | The badge of a filled field the user changed. |
| `Confidence` | `Func<double, string>` | `—` | The badge of a confident field, from the confidence 0 to 1: "94%". |
| `CheckField` | `Func<string, string>` | `—` | The accessible name of a field's check button: "Mark Phone as checked". |
| `ClearField` | `Func<string, string>` | `—` | The accessible name of a field's clear button: "Clear Phone". |
| `ConfidenceDescription` | `Func<double, string>` | `—` | The input's description for a confident field: "Filled by AI, 94% confident". |
| `ReviewDescription` | `Func<double, string, string>` | `—` | The input's description for a field that needs review. |
| `ReviewNote` | `string` | `—` | The note under a field that needs review when the reader gave no reason. |

### `SmartFormFillLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `SideBySide` | `0` | Content width >= 720 px: paste well left (5*), form grid right (7*). |
| `Stacked` | `1` | 440 px <= content width < 720 px: paste well stacked on top of 2-column form grid. |
| `SingleColumn` | `2` | Content width < 440 px: paste well stacked on top of 1-column form grid, footer stacked. |

### `SmartFormFillPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting for text; the form can be typed in. |
| `Reading` | `1` | The pasted text is being read; Stop or Escape cancels and nothing changes. |
| `Filling` | `2` | The read values are flowing into the fields one by one. |
| `Filled` | `3` | A read has filled the form; low-confidence fields may ask for review and Undo can restore the old values. |
| `Saving` | `4` | The form is being saved. |
| `Saved` | `5` | The form was saved. |
| `Failed` | `6` | A read or a save failed; the status says which. |

### `SmartFormFillResult` (class)

### `SmartFormFillSample` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Text` | `string` | `—` | Plain text (a name, a job title, an address). |
| `Extracted` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | Collection data supplied by the consuming application. |
| `Result` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | Collection data supplied by the consuming application. |

### `SmartFormFillSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `—` | The texts behind Try sample / sample pills, cycled in order. |
| `ModelName` | `string?` | `—` | The model named beside the paste area when ModelName is unset. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `—` | Optional field schema override for this simulation preset. |
| `Title` | `string?` | `—` | Optional card title for this preset. |
| `Description` | `string?` | `—` | Optional card description for this preset. |
| `SubmitLabel` | `string?` | `—` | Optional primary action label for this preset. |

### `SmartFormFillSpan` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Half` | `0` | Half the row; two half fields share a row. Under 440 px every field takes the full row. |
| `Full` | `1` | The full row. |

### `SmartFormFillValue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Confidence` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Note` | `string?` | `—` | Text data supplied by the consuming application. |
| `Source` | `string?` | `—` | Text data supplied by the consuming application. |
| `ClampedConfidence` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/SmartFormFill.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
