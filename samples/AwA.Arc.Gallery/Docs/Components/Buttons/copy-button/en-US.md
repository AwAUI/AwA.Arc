---
title: "Copy button"
summary: "Copies a value to the clipboard and morphs its glyph and optional label in place into a check confirmation without shifting layout."
---

<Demo name="Outline" />

## When to use

`CopyButton` writes `Text` directly to the system clipboard and confirms the copy in place: the copy icon (`ArcIcons.Copy`) swaps into a self-drawing `ArcStrokeDraw` check, `Label` morphs into `CopiedLabel` inside a fixed-width grid cell so neighboring controls never shift, and the button returns to idle after `ResetDelayMs` (`1900` ms default). It builds on Arc's [Button](/arc/button), so it supports keyboard activation, `Variant`, `Size`, and icon-only square sizing out of the box.

- **API keys, webhook secrets, and tokens**: place a `Secondary` outlined copy button next to a masked or monospace credential so developers never have to manually select text.
- **Install commands and onboarding snippets**: use `Variant="ButtonVariant.Ghost"` beside shell commands like `dotnet add package AwAUI.Arc` so the copy trigger stays unobtrusive.
- **Shareable links and order/invoice IDs**: embed a square icon-only `CopyButton` (omit both `Label` and `CopiedLabel`) inside dense table cells, breadcrumbs, or billing summaries without widening columns.
- **Exact identifiers and connection strings**: prevent partial selection mistakes on SKUs, UUIDs, or hex color codes.

## When not to use

- **Copying a value in multiple formats** (such as Copy link, Copy as Markdown, or Copy embed): use [Split button](/arc/split-button) so the default copy stays one click and alternate formats sit in the menu.
- **Complete multi-line code blocks**: use [Code block](/arc/code-block), which ships with its own built-in header copy action.
- **Read-only values the user may also inspect or partially select**: pair [Input](/arc/input) (`ReadOnly`) with an adjacent `CopyButton` for one-click full copy.
- **Actions that send or mutate server state**: use [Button](/arc/button) or [Action button](/arc/action-button) rather than a clipboard helper.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="dotnet add package AwAUI.Arc"
                Label="Copy"
                CopiedLabel="Copied"
                Variant="ButtonVariant.Secondary"
                Size="ControlSize.Small" />

    <CopyButton Text="https://arc.awaui.dev"
                Variant="ButtonVariant.Ghost"
                Size="ControlSize.Small"
                aria-label="Copy documentation URL" />
</div>
```

### Programmatic C# usage

```csharp
var copyKey = new CopyButton
{
    Text = apiKey,
    Label = "Copy key",
    CopiedLabel = "Key copied",
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Small,
    ResetDelayMs = 1900,
    OnCopy = value => statusText = $"Copied {value.Length} characters",
};
```

## Examples

### Plain

Use `ButtonVariant.Ghost` (with or without `Label`) for compact inline tokens, code lines, and dense table cells.

<Demo name="Plain" />

## Anatomy and states

### Anatomy

1. **Button shell**: wraps Arc [Button](/arc/button), inheriting `Variant` (default `ButtonVariant.Secondary` with `hover:border-border-strong`), `Size` (default `ControlSize.Small`), focus ring, and CSS press spring (`data-press-spring="css"`).
2. **Icon slot (`ArcBlurSwap`)**: swaps `ArcIcons.Copy` for a self-drawing `ArcStrokeDraw` check (`15px` at `Small`/`Medium`, `18px` at `Large`) colored with `tokens.Success` (or `tokens.Background` on `ButtonVariant.Primary`).
3. **Zero-shift label cell (`data-slot="arc-copy-label"`)**: stacks invisible sizer spans for both `Label` and `CopiedLabel` inside a single `inline-grid` cell (`aria-hidden="true"` on sizers) so `TextMorph` transitions cleanly without resizing the button.

### Icon-only mode and reset timing

- **Icon-only square sizing**: when both `Label` and `CopiedLabel` are null or empty, `CopyButton` automatically sizes to a square matching `Size` (`--arc-control-sm`, `--arc-control-md`, or `--arc-control-lg` with `px-0`). Always supply a specific `aria-label` via `Rest` (for example `aria-label="Copy order ID"`).
- **Clipboard & callback**: clicking writes `Text ?? ""` via `Root?.Input.Clipboard.SetTextAsync(value)`, invokes `OnCopy?.Invoke(value)`, sets `data-copied="true"`, and schedules a reset back to idle after `Math.Max(100, ResetDelayMs)` ms (default `1900` ms).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Glyph swap & check draw**: `ArcBlurSwap` (`ArcSwapMode.Pop`) transitions cleanly into `ArcStrokeDraw` (`ArcSpring.Snappy`) on copy and reverses cleanly back to `ArcIcons.Copy` after `ResetDelayMs`.
- **Per-character label morph**: `TextMorph` (`TextMorphMatching.PrefixSuffix`) glides shared prefix letters (such as `"Copy"` → `"Copied"`) while fading changed characters inside the reserved grid cell.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/stroke transitions, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Renders as a focusable `<button type="button">` via Arc [Button](/arc/button), activating on `Enter` or `Space` and respecting `Disabled`.
- Defaults `aria-label` to `"Copy"` when idle and `"Copied"` during confirmation unless you provide a domain-specific `aria-label` via `Rest` (recommended whenever the button is icon-only or repeated in a table).
- Invisible grid sizer elements carry `aria-hidden="true"` so screen readers never read duplicate label strings.

## API reference

Public properties and callbacks on `CopyButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CopiedLabel` | `string?` | `null` | Label shown during the confirmation window; omit alongside `Label` for an icon-only square button. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and dims contrast. |
| `Label` | `string?` | `null` | Idle label; omit alongside `CopiedLabel` for a square icon-only button. |
| `ResetDelayMs` | `int` | `1900` | Milliseconds before reverting from the check confirmation back to idle (`>= 100` ms). |
| `Size` | `ControlSize` | `ControlSize.Small` | Control height and icon scale (`Small`, `Medium`, `Large`). |
| `Text` | `string` | `""` | String payload written to the system clipboard on click. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Secondary` | Underlying Arc [Button](/arc/button) visual variant. |
| `OnCopy` | `Action<string>?` | `null` | Callback invoked on click with the copied string value. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the rendered button root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-contrast filled surface; renders the confirmation check in background ink. |
| `Secondary` | `1` | Default bordered surface with strong hover border and success-colored check. |
| `Ghost` | `2` | Borderless transparent trigger suited to inline code lines and dense tables. |
| `Danger` | `3` | Surface with danger text and hover border. |
| `Text` | `4` | Unpadded inline trigger without frame or minimum height. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Default `36px` height (and `36×36` square when icon-only) with `15px` check glyph. |
| `Medium` | `1` | Standard `44px` height with `15px` check glyph. |
| `Large` | `2` | Prominent `50px` height with `18px` check glyph. |

## Related

- [Button](/arc/button): General-purpose primary, secondary, ghost, danger, and text actions.
- [Action button](/arc/action-button): Stateful async submit trigger with loading, success, and error feedback.
- [Split button](/arc/split-button): Pairs a primary copy action with alternate formats in a dropdown menu.
- [Code block](/arc/code-block): Syntax-highlighted code container with an integrated copy control.
- [Input](/arc/input): Text input supporting read-only values paired with an external copy trigger.

## Source

- `src/AwA.Arc.Primitives/Buttons/CopyButton.cs`
- NuGet package: `AwAUI.Arc`
