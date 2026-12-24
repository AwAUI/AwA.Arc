---
title: "Context window"
summary: "Token budget meter visualizing system, prompt and history usage."
---

<Demo name="Interactive 200-cell context window" />

## When to use

`ContextWindow` — Token budget meter visualizing system, prompt and history usage.

- Use when you need token budget meter visualizing system, prompt and history usage.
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
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Trim, Compact & Clear context controls

Enable ShowTrimAction and ShowClearAction to expose direct Trim oldest and Clear actions alongside Send message, Attach file, and Compact now — every action reflows the 200-cell grid in OKLab space and smoothly rolls all 8 tabular counters.

<Demo name="Trim, Compact & Clear context controls" />

### Near-threshold & Overflow protection

On a compact 400K Kestrel S window with large attached files and AutoCompact disabled, usage pushes past 100% (112% used, 0 free) while the outlined output reserve stays protected at the end of the 200-cell grid and warning/critical tinting activates.

<Demo name="Near-threshold & Overflow protection" />

### Responsive breakpoints (640 px stacked & 420 px compact header)

Breakpoints follow card content width (card width minus 48 px padding): at ≤ 640 px the legend stacks below the grid and cells tighten from 3 px to 2 px gap/radius; at ≤ 420 px the model pill moves below the readout.

<Demo name="Responsive breakpoints (640 px stacked & 420 px compact header)" />

### Custom labels & Reduced motion

Every displayed sentence, legend row, caption, and screen-reader announcement can be localized via ContextWindowLabels. Under Reduced or Off motion, all cell recolors, number rolls, hover dims, and compaction phases settle immediately without idle timers.

<Demo name="Custom labels & Reduced motion" />

## Anatomy and states

`ContextWindow` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive LLM context-window token budget visualizer built on retained DrawingSurface layers driven by a single UIClock frame loop with 0 per-frame DOM rebuilds and 0 idle timers: Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size, used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu.
- Send message, Attach file, Compact now (plus optional Trim oldest & Clear actions) with automatic threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line, responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive LLM context-window token budget visualizer built on retained DrawingSurface layers driven by a single UIClock frame loop with 0 per-frame DOM rebuilds and 0 idle timers: Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size, used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu.
- **Semantic roles**: `list`, `menu`, `menuitemradio`, `region`, `text`.
- **ARIA attributes**: `aria-checked`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Proportional 5 px segmented token-budget meter bar + 200-cell (20×10) OKLab waffle grid with dashed compaction threshold line on row boundary, cumulative half-away-from-zero rounding, Append (9 ms/cell), Insert (3 ms/cell), and Relayout (1.4 ms/cell) OKLab premultiplied recolor waves, and 720 ms fold sweep.
- **Responsive**: 7-row interactive breakdown legend (System prompt, Tools, Files & memory, Summary, Conversation, Free, Output reserve) with rolling tabular counts & percentages, 160 ms hover/click category isolation (cells 0.28, rows 0.45), and crisp floating OKLCH cell hover tooltip.
- **Responsive**: Send message, Attach file, Compact now (plus optional Trim oldest & Clear actions) with automatic threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line, responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- **Performance**: 7-row interactive breakdown legend (System prompt, Tools, Files & memory, Summary, Conversation, Free, Output reserve) with rolling tabular counts & percentages, 160 ms hover/click category isolation (cells 0.28, rows 0.45), and crisp floating OKLCH cell hover tooltip.

## API reference

Public properties and callbacks on `ContextWindow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoCompact` | `bool` | `true` | Automatically folds older messages 540 ms after crossing threshold or 600 ms after switching to a smaller model. |
| `ContainerWidthOverride` | `double?` | `null` | Fixed width override for deterministic 640 px stacked and 420 px compact header layouts. |
| `KeepRecentMessages` | `int` | `2` | Number of newest conversation messages preserved during compaction. |
| `Labels` | `ContextWindowLabels` | `Default` | All visible strings, formatters, and screen-reader labels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides Full / Reduced / Off motion compliance. |
| `SelectedModel` | `ContextWindowModel?` | `First model` | Active model shown in the pill and driving the 200-cell budget arithmetic. |
| `ShowBudgetBar` | `bool` | `true` | Shows the proportional 5 px segmented token-budget meter bar above the 200-cell grid. |
| `ShowClearAction` | `bool` | `false` | Shows the optional "Clear" button in the footer (default false). |
| `ShowTrimAction` | `bool` | `false` | Shows the optional "Trim oldest" button in the footer (default false). |
| `Threshold` | `double` | `0.80` | Share of window (0.01..1.0) where the dashed line sits and auto-compaction fires. |
| `Files` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Files added by Attach file (null uses built-in 3 files; empty hides Attach file). |
| `InitialItems` | `IReadOnlyList<ContextWindowItem>?` | `null` | Initial items seed (backward-compatible AwA.Arc API). When null and Items is null, loads default session. |
| `Items` | `IReadOnlyList<ContextWindowItem>?` | `null` | Items in the window (AwA.Arc API). Takes precedence over InitialItems when set. |
| `Models` | `IReadOnlyList<ContextWindowModel>?` | `Atlas 1 / Cirrus M / Kestrel S` | Selectable model budgets with window size, output reserve, and optional SVG mark. |
| `Turns` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Turns added by Send message (null uses built-in 5 turns; empty hides Send message). |
| `OnCompacted` | `Action<long>?` | `null` | Invoked when the compacted event occurs; inspect the delegate signature for its event payload. |
| `OnCompactedDetail` | `Action<ContextWindowCompactedEventArgs>?` | `null` | Invoked when the compacted detail event occurs; inspect the delegate signature for its event payload. |
| `OnItemsChanged` | `Action<ContextWindowItemsChangedEventArgs>?` | `null` | Invoked after items changes; inspect the delegate signature for the updated value or event payload. |
| `OnModelChanged` | `Action<ContextWindowModel>?` | `null` | Invoked after model changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ContextWindow>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Summarizer` | `Func<IReadOnlyList<ContextWindowItem>, long>?` | `6% (4K..24K)` | Optional custom summary token estimator for folded messages. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveModel` | `ContextWindowModel?` | `not extracted` | Read-only active model state exposed by the component. |
| `CanCompact` | `bool` | `not extracted` | Read-only can compact state exposed by the component. |
| `FreeTokens` | `long` | `not extracted` | Read-only free tokens state exposed by the component. |
| `IsCompactHeader` | `bool` | `not extracted` | Read-only is compact header state exposed by the component. |
| `IsOver` | `bool` | `not extracted` | Read-only is over state exposed by the component. |
| `IsStacked` | `bool` | `not extracted` | Read-only is stacked state exposed by the component. |
| `IsWarning` | `bool` | `not extracted` | Read-only is warning state exposed by the component. |
| `Phase` | `ContextWindowPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `UsedTokens` | `long` | `not extracted` | Read-only used tokens state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ContextWindowCategory` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `System` | `0` | The system prompt and other fixed instructions. |
| `Tools` | `1` | Tool definitions (function schemas, connected servers). |
| `Files` | `2` | Attached files and memory. Compaction never folds them. |
| `Summary` | `3` | The summary written in place of folded messages. Never folded again. |
| `Messages` | `4` | Conversation turns (messages, tool results, replies). Compaction folds older ones. |

### `ContextWindowChange` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sent` | `0` | Send message added the next turn. |
| `Attached` | `1` | Attach file added the next file. |
| `Added` | `2` | Code added an item with AddItem. |
| `Compacted` | `3` | Compaction folded older messages into the summary. |
| `Trimmed` | `4` | Trim removed the oldest removable item. |
| `Cleared` | `5` | Clear removed conversation messages and summary. |
| `Reset` | `6` | Reset restored the initial items. |

### `ContextWindowCompactReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Manual` | `0` | User clicked Compact now or code called Compact. |
| `Threshold` | `1` | A message, file, or added item crossed the compaction threshold. |
| `ModelSwitch` | `2` | Switching to a smaller model left the window past its threshold. |

### `ContextWindowCompactedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FoldedItems` | `IReadOnlyList<ContextWindowItem>` | `—` | Collection data supplied by the consuming application. |
| `FoldedCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `FoldedTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `SummaryTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Before` | `long` | `—` | Numeric value supplied by the consuming application. |
| `After` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Reason` | `ContextWindowCompactReason` | `—` | Structured data supplied by the consuming application. |
| `IsAutomatic` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SavedTokens` | `long` | `—` | Numeric value supplied by the consuming application. |

### `ContextWindowItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Category` | `ContextWindowCategory` | `—` | Structured data supplied by the consuming application. |
| `Tokens` | `long` | `—` | Numeric value supplied by the consuming application. |

### `ContextWindowItemsChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ContextWindowItem>` | `—` | Collection data supplied by the consuming application. |
| `Change` | `ContextWindowChange` | `—` | Structured data supplied by the consuming application. |
| `Item` | `ContextWindowItem?` | `—` | Structured data supplied by the consuming application. |

### `ContextWindowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | Text data supplied by the consuming application. |
| `OfTokens` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Used` | `string` | `—` | Text data supplied by the consuming application. |
| `FreeTokens` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CellSize` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CompactsAt` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SystemPrompt` | `string` | `—` | Text data supplied by the consuming application. |
| `Tools` | `string` | `—` | Tool definitions (function schemas, connected servers). |
| `Files` | `string` | `—` | Attached files and memory. Compaction never folds them. |
| `Summary` | `string` | `—` | The summary written in place of folded messages. Never folded again. |
| `Messages` | `string` | `—` | Conversation turns (messages, tool results, replies). Compaction folds older ones. |
| `Free` | `string` | `—` | Text data supplied by the consuming application. |
| `Reserve` | `string` | `—` | Text data supplied by the consuming application. |
| `NoSummary` | `string` | `—` | Text data supplied by the consuming application. |
| `SummaryItem` | `string` | `—` | Text data supplied by the consuming application. |
| `Legend` | `string` | `—` | Text data supplied by the consuming application. |
| `LegendRow` | `Func<string, string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `Attach` | `string` | `—` | Text data supplied by the consuming application. |
| `Compact` | `string` | `—` | Text data supplied by the consuming application. |

### `ContextWindowModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `WindowTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `ReserveTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Window` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Reserve` | `long` | `—` | Numeric value supplied by the consuming application. |

### `ContextWindowPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Idle; actions and model switcher are available. |
| `Summarizing` | `1` | Older messages are being folded into a summary; actions and model switcher are disabled. |

### `ContextWindowTurn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Tokens` | `long` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ContextWindow.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
