---
title: "Morph select"
summary: "Compact trigger that expands into a grouped option surface with icons, trailing metadata, and automatic search."
---

<Demo name="Grouped AI model selector" />

## When to use

`MorphSelect` is a single-value picker designed for known, structured option lists in property panels, AI model switchers, and dense toolbars. Its compact trigger sizes to its content (`w-fit min-w-[160px]`) and opens into a configurable floating panel (`PanelWidth`) with grouped headings, leading icons, right-aligned metadata, and automatic search once the list exceeds eight options.

- **AI model and provider pickers**: group models by provider (`Anthropic`, `OpenAI`, `Google`) and show context window or latency details in `Meta`.
- **Deployment region and environment controls**: organize cloud regions under geographic headers (`Americas`, `Europe`, `Asia Pacific`) with zone codes in `Meta`.
- **Right-aligned toolbar selectors**: set `PanelAlignment = MorphSelectAlignment.End` and `Size = ControlSize.Small` so the expanded list opens cleanly inward from the right edge of an editor bar.
- **Settings and property inspectors**: pair an optional `Label` above the trigger with smooth blur-swap text transitions when the chosen value changes.

## When not to use

- **Full-width searchable form fields with descriptions**: use [Combobox](/arc/combobox) when options need two-line `Description` subtitles and an input-style field trigger.
- **Selecting multiple values**: use [Multi select](/arc/multi-select) when users pick a set of chips.
- **Action commands rather than a persisted value**: use [Dropdown menu](/arc/dropdown-menu) for commands like Rename, Duplicate, or Delete.
- **2–4 options that should stay visible at all times**: use [Segmented control](/arc/segmented-control) or [Chip group](/arc/chip-group).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc

<MorphSelect Label="Model"
             Options="_models"
             Value="@_model.Value"
             ValueChanged="v => _model.Value = v"
             Placeholder="Choose a model"
             PanelWidth="300" />

@code {
    readonly State<string> _model = new("claude-sonnet");
    readonly MorphSelectOption[] _models =
    [
        new("claude-sonnet", "Claude Sonnet", Group: "Anthropic", Meta: "200k", Icon: ArcIcons.Sparkles),
        new("gpt-4o", "GPT-4o", Group: "OpenAI", Meta: "128k", Icon: ArcIcons.Bot),
        new("gemini-pro", "Gemini Pro", Group: "Google", Meta: "1M", Icon: ArcIcons.Cpu),
    ];
}
```

### Programmatic C#

```csharp
var regionPicker = new MorphSelect
{
    Label = "Region",
    DefaultValue = "us-east-1",
    SearchMode = MorphSelectSearchMode.On,
    SearchPlaceholder = "Find a region...",
    PanelAlignment = MorphSelectAlignment.End,
    PanelWidth = 280,
    Size = ControlSize.Small,
    Options =
    [
        new("us-east-1", "US East (Virginia)", Group: "Americas", Meta: "12 ms", Icon: ArcIcons.Globe),
        new("eu-central-1", "EU Central (Frankfurt)", Group: "Europe", Meta: "28 ms", Icon: ArcIcons.Server),
        new("ap-northeast-1", "Tokyo (Maintenance)", Group: "Asia Pacific", Meta: "—", IsEnabled: false),
    ],
    ValueChanged = next => DeployToRegion(next),
};
```

### Anatomy

1. **Optional label** (`Label`): A `13px` medium-weight heading rendered above the trigger when non-empty.
2. **Trigger**: A `w-fit min-w-[160px]` `role="combobox"` button with `ArcBlurSwap` value transitions, optional leading icon, and a `ChevronsUpDown` indicator.
3. **Expanded panel**: A `rounded-[22px]` popover sized to `PanelWidth` (default `272` px, clamped above `160` px) and anchored to `Start` or `End` via `PanelAlignment`.
4. **Search header** (`SearchMode`): Appears automatically when `Options.Count > 8` (`Auto`), always (`On`), or never (`Off`), filtering across `Label`, `Value`, `Group`, and `Meta`.
5. **Grouped option list**: Uppercase section headings inserted whenever `Group` changes, followed by `min-h-[36px]` option rows (`Icon`, `Label`, `Meta`, and active `Check` glyph) with an `ArcListHighlight` glider.

### Compact toolbar alignment

Use `Size = ControlSize.Small` and `PanelAlignment = MorphSelectAlignment.End` when placing `MorphSelect` at the right edge of a dense editor or status bar so the floating panel opens leftward into available viewport space instead of clipping against the window edge.

<Demo name="Compact toolbar alignment" />

### Forced search & disabled

Set `SearchMode = MorphSelectSearchMode.On` to expose the filter input even on short lists, or `SearchMode = MorphSelectSearchMode.Off` when preserving a strict rank order matters more than filtering. Set `Disabled = true` to lock the trigger at 50% opacity, or `IsEnabled = false` on individual `MorphSelectOption` records to skip unavailable options.

<Demo name="Forced search & disabled" />

### Sizes and state ownership

- **`ControlSize`**: `Small` (`--arc-control-sm`), `Medium` (`--arc-control-md`, default), and `Large` (`--arc-control-lg`).
- **Controlled vs. uncontrolled**: pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed state.

## Motion

- Selecting a new option swaps the trigger text with `ArcBlurSwap` (`ArcSwapMode.BlurSwap`), blending out the outgoing label and revealing the new choice smoothly.
- The floating panel enters with `animate-arc-menu-in` and exits with `animate-arc-menu-out`, while `ArcListHighlight` glides smoothly across hovered or keyboard-focused rows.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs blur swaps, glider tracking, and panel transitions, **Reduced** falls back to short fades, and **Off** snaps immediately.

## Accessibility and keyboard

- The trigger renders with `role="combobox"`, `aria-haspopup="listbox"`, `aria-expanded`, and `data-state`.
- The option list carries `role="listbox"`, and each row carries `role="option"`, `aria-selected`, and `data-highlighted`, skipping disabled options on arrow navigation.
- When `Label` is omitted in a compact toolbar, pass a descriptive `aria-label` via `Rest`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` (trigger) | Opens the option surface with the current selection highlighted. |
| `ArrowDown` / `ArrowUp` (open) | Moves the active highlight to the next or previous enabled option, wrapping around ends. |
| `Home` / `End` (open) | Jumps to the first or last option in the filtered list. |
| `Enter` (open) | Selects the highlighted enabled option and closes the panel. |
| `Escape` (open) | Closes the panel without changing the selection and clears the search query. |

## API reference

Public properties and callbacks on `MorphSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<MorphSelectOption>` | `[]` | Option records supporting `Group`, `Meta`, `Icon`, and `IsEnabled`. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected value changes. |
| `Label` | `string?` | `null` | Optional label displayed above the trigger. |
| `Placeholder` | `string` | `"Select"` | Placeholder text shown when nothing is selected. |
| `SearchMode` | `MorphSelectSearchMode` | `MorphSelectSearchMode.Auto` | Controls inline search visibility (`Auto` > 8 items, `On`, or `Off`). |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text inside the panel search input. |
| `PanelWidth` | `double` | `272` | Minimum width of the expanded panel in logical pixels. |
| `PanelAlignment` | `MorphSelectAlignment` | `MorphSelectAlignment.Start` | Horizontal edge alignment (`Start` or `End`) of the expanded panel. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `MorphSelectAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Aligns the expanded panel's leading edge with the trigger's leading edge. |
| `End` | `1` | Aligns the expanded panel's trailing edge with the trigger's trailing edge. |

### `MorphSelectSearchMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Shows the search input automatically when `Options.Count > 8`. |
| `On` | `1` | Always displays the search input inside the expanded panel. |
| `Off` | `2` | Never displays the search input, regardless of option count. |

### `MorphSelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique option identifier emitted to `ValueChanged`. |
| `Label` | `string` | `—` | Primary display label shown in the trigger and option row. |
| `Group` | `string?` | `null` | Optional group heading inserted above consecutive options sharing the same group. |
| `Meta` | `string?` | `null` | Optional trailing metadata (such as region code, context size, or price) shown in muted text. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered in the trigger and option row. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting this option. |

## Related

- [Select](/arc/select): Classic full-width form select with outline/ghost trigger chrome and descriptions.
- [Combobox](/arc/combobox): Searchable dropdown picker for long ungrouped lists with descriptions.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips and `+N` overflow folding.
- [Dropdown menu](/arc/dropdown-menu): Action menu for executing commands rather than selecting a value.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.

## Source

- `src/AwA.Arc.Primitives/Selects/MorphSelect.cs`
- NuGet package: `AwAUI.Arc`
