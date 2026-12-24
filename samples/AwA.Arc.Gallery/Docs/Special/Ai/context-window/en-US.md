---
title: "Context window"
summary: "A model's context window as a 200-cell OKLab waffle grid that fills part by part, with a compaction threshold, an interactive legend, and actions that show what still fits."
---

<Demo name="Interactive 200-cell context window" />

## When to use

`ContextWindow` visualizes what fills a language model's context window and how much room remains. The window is a fixed budget of 200 cells, so each cell represents one two-hundredth of the active model's capacity. Cells fill in reading order: system prompt, tool definitions, files and memory, the summary of earlier messages, and the live conversation, followed by free space—with the output reserve held back for the reply drawn as outlined cells at the end. A dashed line marks the compaction threshold. Above the grid, a 36 px rolling readout tracks used tokens alongside a model switcher pill; beside it, a seven-row interactive legend lists every category with its token count and share.

- **Developer tools and agent consoles**: display a session's token budget beside the transcript so users understand why long runs begin compacting older context and what a large attachment costs.
- **Coding agents that compact long sessions**: make automatic and manual folding visible—older conversation turns collapse into a single summary item, freed cells return in an OKLab wave, and the status line reports the exact savings.
- **In-context model switching**: let users switch between models with different window sizes (`Models`) and immediately see the 200-cell grid reflow or trigger compaction when a smaller window overflows.
- **Documentation and onboarding**: explain context windows, output reserves, and compaction mechanics with an interactive preset session (`InitialItems`, `Turns`, `Files`) that users can probe directly.

## When not to use

- **A single quota or plan allowance**: use [Progress](/arc/progress) or [Usage meter](/arc/usage-meter) when you only need one consumed value against a cap rather than a breakdown of what fills a session.
- **Choosing a primary chat model**: use [Model picker](/arc/model-picker) when users browse capabilities and pricing across models; the pill here only switches between the context budgets you pass in.
- **Spend or token volume over time**: use a chart or [Agent timeline](/arc/agent-timeline); `ContextWindow` represents a single point-in-time snapshot of one session.
- **Comparing dozens of sessions in a list**: use a compact table with a per-row bar; `ContextWindow` is designed as one focal card per screen.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<ContextWindow Models="@_models"
               Items="@_items"
               Turns="@_turns"
               Files="@_files"
               Threshold="0.80"
               AutoCompact="true"
               OnCompactedDetail="@HandleCompacted"
               OnItemsChanged="@HandleItemsChanged" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var window = new ContextWindow
{
    Models =
    [
        new ContextWindowModel("heron-2", "Heron 2", 256_000, 16_000),
        new ContextWindowModel("kestrel-s", "Kestrel S", 128_000, 8_000),
    ],
    Items =
    [
        new ContextWindowItem(ContextWindowCategory.System, "Style guide and instructions", 2_400),
        new ContextWindowItem(ContextWindowCategory.Files, "handbook/billing.md", 14_600),
        new ContextWindowItem(ContextWindowCategory.Messages, "Outline the refunds page", 8_200),
    ],
    Turns = [],
    Files = [],
    Summarizer = folded => Math.Max(2_000, folded.Sum(item => item.Tokens) / 20),
    OnItemsChanged = e => Log($"{e.Change}: {e.Items.Count} items"),
    OnCompactedDetail = e => Log($"Folded {e.FoldedCount} messages into {e.SummaryTokens} tokens ({e.Reason})"),
};

// Push live turns from your host session:
window.AddItem(new ContextWindowItem(ContextWindowCategory.Messages, "Summarize open tickets", 9_400));
```

Without any data (`Models`, `Items`, `Turns`, and `Files` unset or empty), the card opens cleanly with every cell free, no model pill, and no Send message or Attach file buttons. Passing `null` for `Models`, `InitialItems`, `Turns`, or `Files` loads the built-in preset session (`Atlas 1` 1M, `Cirrus M` 512K, `Kestrel S` 400K); passing empty lists (`[]`) for `Turns` or `Files` hides those simulation buttons so your host app drives the window via `Items` and `AddItem`.

### Anatomy

1. **Readout**: a 36 px tabular rolling token count, `"of 1M tokens"` baseline-aligned beside it, and below them the whole-number percentage used (which can exceed 100% on overflow with warning or critical tinting), `"used"`, a separator dot, and free tokens remaining.
2. **Model pill**: displays the active model's optional 24 × 24 SVG `Mark`, its `Name`, its window size in muted figures, and a spring-rotating chevron that opens a keyboard-navigable radio menu. Hides automatically when `Models` is empty.
3. **Budget meter & 200-cell grid**: an optional 5 px proportional segmented bar (`ShowBudgetBar`) above a 20 × 10 waffle grid filled in order—`System`, `Tools`, `Files`, `Summary`, `Messages`, `Free`, and outlined `Reserve`. Free cells past the threshold appear slightly lighter.
4. **Threshold line & caption**: a dashed line placed on the row boundary nearest `Threshold` (after row 8 at `0.80`), with `"Each cell is …"` on the left and `"Compacts at 80%"` on the right.
5. **Interactive legend**: seven rows (`System prompt`, `Tools`, `Files & memory`, `Summary`, `Conversation`, `Free`, `Output reserve`) with color swatches, rolling token counts, and percentages separated by a stronger divider between used and remaining space. Hovering or clicking a row isolates its cells (`0.28` dim on other cells, `0.45` on other rows).
6. **Footer actions & status line**: **Send message** (primary), **Attach file** (secondary), optional **Trim oldest** (`ShowTrimAction`) and **Clear** (`ShowClearAction`), and **Compact now** (ghost), paired with a crossfading icon-and-text status line below.

### How cells are counted and formatted

The active model's `WindowTokens` is divided into 200 cells, so each cell represents `WindowTokens / 200` tokens (e.g. `5K` on a 1M window, `2.6K` on 512K, `2K` on 400K). Categories are mapped using cumulative half-away-from-zero rounding: running token totals are accumulated in category order and rounded to whole cell boundaries, and each part receives the cells between consecutive boundaries so the total used cell count always stays faithful even for small categories. The output reserve is rounded separately and counted backward from cell 200; on overflow, earlier categories stop before the reserve while the outlined reserve cells remain protected.

Token counts format as `"996"` below 1,000, one decimal without trailing `.0` below 10K (`"4.1K"`, `"2K"`), whole thousands below 1M (`"509K"`), and `"1M"` / `"1.2M"` from 1M upward. Percentages format with one decimal below 10% (`"0.4%"`, `"1.0%"`) and whole integers from 10% upward (`"29%"`).

## Examples

### Trim, Compact & Clear context controls

Enable `ShowTrimAction` and `ShowClearAction` to expose direct **Trim oldest** and **Clear** actions alongside **Send message**, **Attach file**, and **Compact now**. Every mutation reflows the 200-cell grid in OKLab space (`Append` 9 ms/cell, `Insert` 3 ms/cell, `Relayout` 1.4 ms/cell) and smoothly rolls all 8 tabular counters.

<Demo name="Trim, Compact & Clear context controls" />

### Near-threshold & Overflow protection

Warnings begin at 85% of `Threshold` (`68%` at the default `0.80` threshold). With `AutoCompact="true"`, crossing the threshold triggers automatic folding after 540 ms (or 600 ms after switching to a smaller model), preserving `KeepRecentMessages` (default `2`) while folding older `Messages` into `Summary` (`Summarizer`, defaulting to 6% clamped to 4K–24K). Files are never folded; when `AutoCompact` is disabled or only recent messages remain, usage can exceed 100% while the outlined `Reserve` cells stay protected at the end of the grid.

<Demo name="Near-threshold & Overflow protection" />

### Responsive breakpoints (640 px stacked & 420 px compact header)

Breakpoints follow the card's content width (card width minus 48 px horizontal padding, or overridden via `ContainerWidthOverride`). At `<= 640 px` (`IsStacked`), the legend moves beneath the grid and cells tighten from 3 px gap/radius to 2 px; at `<= 420 px` (`IsCompactHeader`), the model pill stacks below the readout and action buttons wrap cleanly.

<Demo name="Responsive breakpoints (640 px stacked & 420 px compact header)" />

### Custom labels & Reduced motion

Every visible phrase, category label, token/cell formatter, and live-region announcement can be localized via `Labels` (`ContextWindowLabels`). Under `ArcMotionLevel.Reduced` or `ArcMotionLevel.Off` (or `MotionLevelOverride`), cell recolors, number rolls, hover dims, and compaction phases settle immediately without idle timers while preserving all status announcements.

<Demo name="Custom labels & Reduced motion" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCompacted`, `OnCompactedDetail`, `OnItemsChanged`, `OnModelChanged`, `OnReady`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`ContextWindow` drives all retained `DrawingSurface` layers through a single `UIClock` loop with zero per-frame DOM rebuilds and zero idle timers when settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Grid cell recolor | OKLab premultiplied wave (9 ms/cell append, 3 ms/cell insert/compact, 1.4 ms/cell model switch, capped at 360 ms; 240 ms per-cell blend) | Snaps immediately | Snaps immediately |
| Readout & legend numbers | 400 ms ease-out cubic roll from current displayed value | Snaps immediately | Snaps immediately |
| Compaction fold | 720 ms oldest-to-newest dim sweep (0.35 → 0.5) before landing | Lands immediately | Lands immediately |
| Auto-compaction delay | 540 ms after threshold crossing, 600 ms after smaller-model switch | Triggers immediately | Triggers immediately |
| Status line | Crossfades in place (100 ms out, 160 ms in + 3 px rise) | Replaces immediately | Replaces immediately |
| Legend hover isolation | 160 ms fade (other cells `0.28`, other rows `0.45`) | Snaps immediately | Snaps immediately |

## Accessibility and keyboard

- The card renders as a labeled `region` (`"Context window"`), with an accessible grid description summarizing the active model, used/window tokens, each category's count, and the compaction threshold (updated on discrete changes rather than animation frames).
- The legend uses a `list` role whose rows announce category name, token count, and percentage share so no information depends on color alone; hovering or clicking a row isolates its cells without hiding numbers.
- The model switcher exposes `aria-haspopup="menu"`, `aria-expanded`, and `menu` / `menuitemradio` items with `aria-checked`.
- A polite live region (`aria-live="polite"`) announces sends, attachments, model switches, warnings, and compaction outcomes; during `Summarizing`, keyboard focus is held safely on an off-screen status holder and restored to the previously focused button (or Send message) once compaction finishes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the model switcher pill, Send message, Attach file, optional Trim/Clear actions, and Compact now. |
| `Enter` / `Space` | Opens the model menu when on the pill, selects the highlighted model in the menu, or activates the focused footer action. |
| `ArrowUp` / `ArrowDown` | Opens the model menu from the pill or moves between model radio items with wrap-around. |
| `Escape` | Closes the model menu and returns focus to the model pill. |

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
| `ShowClearAction` | `bool` | `false` | Shows the optional "Clear" button in the footer. |
| `ShowTrimAction` | `bool` | `false` | Shows the optional "Trim oldest" button in the footer. |
| `Threshold` | `double` | `0.80` | Share of window (`0.01..1.0`) where the dashed line sits and auto-compaction fires. |
| `Files` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Files added by Attach file (`null` uses built-in 3 files; empty hides Attach file). |
| `InitialItems` | `IReadOnlyList<ContextWindowItem>?` | `null` | Initial items seed. When `null` and `Items` is `null`, loads the default session. |
| `Items` | `IReadOnlyList<ContextWindowItem>?` | `null` | Items in the window. Takes precedence over `InitialItems` when set. |
| `Models` | `IReadOnlyList<ContextWindowModel>?` | `Atlas 1 / Cirrus M / Kestrel S` | Selectable model budgets with window size, output reserve, and optional SVG mark. |
| `Turns` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Turns added by Send message (`null` uses built-in 5 turns; empty hides Send message). |
| `OnCompacted` | `Action<long>?` | `null` | Invoked when compaction finishes with the resulting summary token count. |
| `OnCompactedDetail` | `Action<ContextWindowCompactedEventArgs>?` | `null` | Invoked when compaction finishes with full folded counts, before/after totals, and reason. |
| `OnItemsChanged` | `Action<ContextWindowItemsChangedEventArgs>?` | `null` | Invoked after `Items` changes via send, attach, add, trim, clear, reset, or compaction. |
| `OnModelChanged` | `Action<ContextWindowModel>?` | `null` | Invoked after the active model changes via the pill or `SelectModel`. |
| `OnReady` | `Action<ContextWindow>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Summarizer` | `Func<IReadOnlyList<ContextWindowItem>, long>?` | `6% (4K..24K)` | Optional custom summary token estimator for folded messages. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveModel` | `ContextWindowModel?` | `Read-only` | Read-only active model resolved from `SelectedModel` and `Models`. |
| `CanCompact` | `bool` | `Read-only` | Read-only indicator of whether foldable messages exceed `KeepRecentMessages`. |
| `FreeTokens` | `long` | `Read-only` | Read-only remaining free token count after used items and output reserve. |
| `IsCompactHeader` | `bool` | `Read-only` | Read-only flag indicating whether the compact header breakpoint (`<= 420 px`) is active. |
| `IsOver` | `bool` | `Read-only` | Read-only flag indicating whether usage has reached or exceeded the window or threshold. |
| `IsStacked` | `bool` | `Read-only` | Read-only flag indicating whether the stacked legend breakpoint (`<= 640 px`) is active. |
| `IsWarning` | `bool` | `Read-only` | Read-only flag indicating whether usage has entered the near-threshold warning zone (85% of `Threshold`). |
| `Phase` | `ContextWindowPhase` | `Read-only` | Read-only current compaction phase (`Idle` or `Summarizing`). |
| `UsedTokens` | `long` | `Read-only` | Read-only sum of tokens across all current items. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, OKLab waves, and rolling transitions. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial waves or rolling sweeps. |
| `Off` | `2` | Motion disabled: all cell recolors, counters, and phases settle immediately. |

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
| `Added` | `2` | Code added an item with `AddItem`. |
| `Compacted` | `3` | Compaction folded older messages into the summary. |
| `Trimmed` | `4` | Trim removed the oldest removable item. |
| `Cleared` | `5` | Clear removed conversation messages and summary. |
| `Reset` | `6` | Reset restored the initial items. |

### `ContextWindowCompactReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Manual` | `0` | User clicked Compact now or code called `Compact()`. |
| `Threshold` | `1` | A message, file, or added item crossed the compaction threshold. |
| `ModelSwitch` | `2` | Switching to a smaller model left the window past its threshold. |

### `ContextWindowCompactedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FoldedItems` | `IReadOnlyList<ContextWindowItem>` | `—` | Conversation items folded during this compaction pass. |
| `FoldedCount` | `int` | `—` | Number of conversation messages folded. |
| `FoldedTokens` | `long` | `—` | Total tokens removed from folded conversation messages. |
| `SummaryTokens` | `long` | `—` | Tokens added to the summary item for the folded messages. |
| `Before` | `long` | `—` | Total used tokens before compaction. |
| `After` | `long` | `—` | Total used tokens after compaction. |
| `Reason` | `ContextWindowCompactReason` | `—` | Trigger reason (`Manual`, `Threshold`, or `ModelSwitch`). |
| `IsAutomatic` | `bool` | `—` | Whether compaction ran automatically (`Threshold` or `ModelSwitch`). |
| `SavedTokens` | `long` | `—` | Net tokens reclaimed (`Before - After`). |

### `ContextWindowItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the budget item. |
| `Label` | `string` | `—` | Short label shown in status lines and accessibility descriptions. |
| `Category` | `ContextWindowCategory` | `—` | Budget category controlling grid placement and compaction eligibility. |
| `Tokens` | `long` | `—` | Token count consumed by this item. |

### `ContextWindowItemsChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ContextWindowItem>` | `—` | Updated list of items currently in the window. |
| `Change` | `ContextWindowChange` | `—` | Operation that produced the item update. |
| `Item` | `ContextWindowItem?` | `—` | Added, trimmed, or summary item associated with the change, when applicable. |

### `ContextWindowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | Accessible name of the card's outer region. |
| `OfTokens` | `Func<string, string>` | `—` | Formats the window-size suffix next to the readout (e.g. `"of 1M tokens"`). |
| `Used` | `string` | `—` | Word placed after the used percentage. |
| `FreeTokens` | `Func<string, string>` | `—` | Formats the remaining free tokens label (e.g. `"532K free"`). |
| `CellSize` | `Func<string, string>` | `—` | Formats the per-cell token caption below the grid. |
| `CompactsAt` | `Func<int, string>` | `—` | Formats the threshold caption (e.g. `"Compacts at 80%"`). |
| `SystemPrompt` | `string` | `—` | Legend label for `ContextWindowCategory.System`. |
| `Tools` | `string` | `—` | Legend label for `ContextWindowCategory.Tools`. |
| `Files` | `string` | `—` | Legend label for `ContextWindowCategory.Files`. |
| `Summary` | `string` | `—` | Legend label for `ContextWindowCategory.Summary`. |
| `Messages` | `string` | `—` | Legend label for `ContextWindowCategory.Messages`. |
| `Free` | `string` | `—` | Legend label for unallocated free space. |
| `Reserve` | `string` | `—` | Legend label for the output reserve. |
| `NoSummary` | `string` | `—` | Placeholder text shown in the Summary legend row before any compaction. |
| `SummaryItem` | `string` | `—` | Label assigned to the generated summary `ContextWindowItem`. |
| `Legend` | `string` | `—` | Accessible name of the breakdown legend list. |
| `LegendRow` | `Func<string, string, string, string>` | `—` | Formats a legend row for screen readers from category, tokens, and share. |
| `Send` | `string` | `—` | Label for the Send message button. |
| `Attach` | `string` | `—` | Label for the Attach file button. |
| `Compact` | `string` | `—` | Label for the Compact now button. |

### `ContextWindowModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model option. |
| `Name` | `string` | `—` | Display name shown in the model pill and dropdown menu. |
| `WindowTokens` | `long` | `—` | Total context window capacity in tokens. |
| `ReserveTokens` | `long` | `—` | Tokens reserved at the end of the window for the model's reply. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark rendered in the pill and menu. |
| `MarkColor` | `Color?` | `—` | Optional tint color applied to `Mark`. |
| `Window` | `long` | `—` | Alias for `WindowTokens`. |
| `Reserve` | `long` | `—` | Alias for `ReserveTokens`. |

### `ContextWindowPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Idle; actions and model switcher are available. |
| `Summarizing` | `1` | Older messages are being folded into a summary; actions and model switcher are disabled. |

### `ContextWindowTurn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in status announcements when added. |
| `Tokens` | `long` | `—` | Token count added by this turn or attachment. |

## Related

- [Progress](/arc/progress): Single linear progress bar for a simple quota or allowance.
- [Prompt cache](/arc/prompt-cache): Prefix-reuse visualizer for cached prompt segments.
- [Agent loop](/arc/agent-loop): Step-by-step visualization of how an agent gathers context.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Model picker](/arc/model-picker): Full model selector with capabilities, context limits, and pricing.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ContextWindow.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
