---
title: "Button"
summary: "The default button for one action, in primary, secondary, ghost, danger, and text weights, three sizes, and a width-preserving loading state."
---

<Demo name="Playground" />

## When to use

`Button` is the foundational trigger for a single action on a page, form, dialog, or toolbar. It provides five visual weights (`Primary`, `Secondary`, `Ghost`, `Danger`, and `Text`), three control heights (`Small`, `Medium`, `Large`), an asymmetric tactile press-scale spring, a width-preserving `IsLoading` spinner, and smooth label morphing when plain text content updates in place.

- **Saving a customer record or form**: place a single `Primary` button ("Save changes") at the end of the footer alongside a `Secondary` "Cancel" button at the same `Medium` height so the next step is unmistakable.
- **Dialog and modal footers**: pair "Create invoice" (`Primary`) with "Save as draft" (`Secondary`) and a low-emphasis "View history" (`Ghost`) button that navigates without competing for attention.
- **Short asynchronous operations**: set `IsLoading="true"` on an "Export report" button while the request runs; the label fades out in place so the surrounding layout never shifts and clicks are swallowed safely.
- **Destructive commands**: use `Variant="Danger"` for actions like "Delete project" or "Remove card", keeping them visually separated from the `Primary` commit action.

## When not to use

- **An async submit that should show a result word such as "Saved" or "Sent" on itself**: use [Action button](/arc/action-button), which manages idle, loading, success, and error states with automatic reset.
- **One default action paired with close menu alternatives**: use [Split button](/arc/split-button), keeping the primary command one click away and alternatives in the chevron menu.
- **A destructive action requiring deliberate hold or inline confirmation**: use [Confirm morph](/arc/confirm-morph) or [Hold to confirm](/arc/hold-to-confirm) so one accidental tap cannot delete data.
- **A choice that remains selected, such as a view mode or date range**: use [Segmented control](/arc/segmented-control); a button triggers an action once rather than holding selection state.
- **Several related actions joined on one surface**: use [Button group](/arc/button-group) instead of spacing separate buttons by hand.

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

<div class="flex flex-wrap items-center gap-2">
    <Button Variant="ButtonVariant.Ghost" OnClick="_ => Cancel()">Cancel</Button>
    <Button Variant="ButtonVariant.Secondary" OnClick="_ => SaveDraft()">Save draft</Button>
    <Button Variant="ButtonVariant.Primary"
            Size="ControlSize.Medium"
            IsLoading="@_saving.Value"
            OnClick="_ => SaveAsync()">Save changes</Button>
</div>
```

### Programmatic C# usage

```csharp
var saveButton = new Button
{
    Variant = ButtonVariant.Primary,
    Size = ControlSize.Medium,
    IsLoading = isSaving,
    OnClick = _ => HandleSave(),
    Children = [new Text("Save changes")],
};
```

## Examples

### Variants

Five visual weights: `Primary` for the single main call to action, `Secondary` beside it, `Ghost` for low-emphasis toolbars, `Danger` for destructive commands, and `Text` for unpadded inline triggers.

<Demo name="Variants" />

### Sizes

Three control heights: `Small` (`36px` via `--arc-control-sm`), `Medium` (`44px` via `--arc-control-md`, default), and `Large` (`50px` via `--arc-control-lg`).

<Demo name="Sizes" />

### Loading morph

Click to activate `IsLoading`, displaying the centered `ArcSpinner` while keeping the button's exact width, then morphing the label cleanly via `ArcSpringWidth` when the label updates.

<Demo name="Loading morph" />

### Disabled

Disabled state dims contrast and prevents pointer or keyboard activation across `Primary`, `Secondary`, `Ghost`, and `Danger` weights while preserving button geometry.

<Demo name="Disabled" />

## Anatomy and states

### Variants

| Variant | Fill & border | Text ink | Typical role |
| --- | --- | --- | --- |
| `Primary` | Foreground fill and border | Background | The single main call to action on a surface ("Save changes", "Create invoice") |
| `Secondary` | Surface fill with standard border | Foreground | Supporting alternative beside the primary action ("Cancel", "Save draft") |
| `Ghost` | Transparent, borderless; muted fill on hover | Secondary text, foreground on hover | Low-emphasis toolbar, header, and icon actions |
| `Danger` | Surface fill with border; danger border on hover | Danger | Destructive actions ("Delete project", "Remove card") |
| `Text` | None (no fill, border, padding, or min-height) | Secondary text, foreground on hover | Inline text or icon-only triggers inside structured rows |

### Sizes

- **`Small`**: `--arc-control-sm` (`36px` min height), `--arc-btn-px-sm` inline padding, `13px` font, `14px` icon/spinner box.
- **`Medium`** (default): `--arc-control-md` (`44px` min height), `--arc-btn-px-md` inline padding, `14px` (`text-sm`) font, `16px` icon/spinner box.
- **`Large`**: `--arc-control-lg` (`50px` min height), `--arc-btn-px-lg` inline padding, `15px` font, `18px` icon/spinner box.
- Note: `ButtonVariant.Text` overrides padding and minimum height to `0` so the trigger hugs its content tightly.

### Interaction states and `AsChild`

- **Loading (`IsLoading`)**: fades the label slot (`opacity-0`) while keeping its measured box width, overlays a centered `ArcSpinner`, sets `cursor-progress`, `aria-busy="true"`, and `aria-disabled="true"`, and swallows `OnClick` without dropping keyboard focus.
- **Disabled (`Disabled`)**: sets the native disabled state (`cursor-not-allowed`), dims visual contrast, and removes the button from the `Tab` order.
- **Slot merging (`AsChild`)**: set `AsChild="true"` (or pass `Button` into `SlottableComponent` parents) to merge `Button`'s variant classes, attributes, and `OnClick` directly onto a single child element instead of wrapping it in an extra `<button>`.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes via `ArcParts.Cn`, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts any `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-lg`, `--arc-btn-px-md`, `--arc-btn-px-sm`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-danger-disabled`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Adaptive press scale**: measures rendered width after layout to classify `data-width-tier` (`narrow` at `<= 48px` for icon buttons, standard, or `wide` at `> 220px`) and drives an asymmetric spring press/release when `IsPressScaleEnabled` is `true` and not loading. Set `IsPressScaleEnabled="false"` when a button anchors a menu or popover.
- **Label morphing**: simple single-text labels automatically wrap in `ArcSpringWidth` (`ArcSpring.Morph`) with crossfading swap content when the text changes.
- **Spinner exit transition**: turning off `IsLoading` plays a `150ms` exit animation (`animate-arc-spinner-out` in `Full`, `animate-arc-fade-out` in `Reduced`) before unmounting the spinner overlay.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** uses short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Renders a native `<button type="button">` (unless merged via `AsChild`) with `Tab` / `Shift+Tab` navigation, `focus-visible:ring-2` keyboard focus ring, and `Enter` / `Space` activation.
- Applies `aria-busy="true"` and `aria-disabled="true"` when `IsLoading` is `true`, and `aria-hidden="true"` on the decorative spinner overlay.
- Provide a descriptive `aria-label` via `Rest` whenever a button renders an icon without visible text (for example, `aria-label="Close"`).

## API reference

Public properties and callbacks on `Button`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | Merges button styling, attributes, and `OnClick` onto the single child element instead of rendering an outer `<button>`. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims contrast. |
| `IsLoading` | `bool` | `false` | Overlays a centered `ArcSpinner` while keeping the label's width and swallowing clicks. |
| `IsPressScaleEnabled` | `bool` | `true` | Enables Arc's tactile spring press-scale animation (disable when anchoring menus/popovers). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height and inline padding preset (`Small`, `Medium`, `Large`). |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | Visual hierarchy (`Primary`, `Secondary`, `Ghost`, `Danger`, `Text`). |
| `OnClick` | `Action<PointerEvent>?` | `null` | Click handler invoked on activation (suppressed while `IsLoading` is `true`). |
| `Children` | `NodeList?` | `null` | Label text, icons, or custom slot content rendered inside the button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the mounted root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-contrast foreground fill for the single primary call to action on a surface. |
| `Secondary` | `1` | Bordered surface style for secondary actions alongside a primary button. |
| `Ghost` | `2` | Transparent surface with muted hover fill for low-emphasis toolbars and headers. |
| `Danger` | `3` | Surface with danger ink and hover border warning before destructive activation. |
| `Text` | `4` | Frameless, unpadded inline trigger that sizes directly to its content. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | 36 px minimum height suited to compact toolbars and table rows. |
| `Medium` | `1` | 44 px default height suited to forms, dialogs, and cards. |
| `Large` | `2` | 50 px prominent height suited to hero sections and sign-in pages. |

## Related

- [Action button](/arc/action-button): Stateful async submit trigger that transitions through idle, loading, success, and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width and async spinner fold.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with a gliding hover highlight.
- [Split button](/arc/split-button): Primary action paired with a secondary chevron menu for alternate commands.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold, and countdown modes.
- [Copy button](/arc/copy-button): Copies text to the clipboard and morphs its glyph into an inline check confirmation.

## Source

- `src/AwA.Arc.Primitives/Buttons/Button.cs`
- NuGet package: `AwAUI.Arc`
