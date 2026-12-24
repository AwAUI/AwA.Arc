---
title: "Field & frame"
summary: "Shared Arc Field layout and FieldFrame chrome shell with top/left labels, prefix/suffix slots, and validation alerts."
---

<Demo name="Playground" />

## When to use

`Field` and `FieldFrame` provide the shared structural foundation used across Arc's text fields, special inputs, pickers, and select triggers. `Field` arranges an accessible label, required marker, editor slot, helper description, and validation alert; `FieldFrame` renders the 1 px Arc border shell (`Outline` or `Ghost`), size preset, `Prefix`/`Suffix` affix slots, and hover/focus/invalid/disabled/read-only visual states.

- **Custom composite inputs with affixes**: wrap a bare `AwAUI.UI.Input`, currency badge, protocol prefix (`https://`), or domain suffix (`.awaui.dev`) inside `FieldFrame` inside `Field` so it matches `Input` pixel-for-pixel.
- **Compact settings inspectors and horizontal forms**: switch `LabelPlacement` to `FieldLabelPlacement.Left` with a shared `LabelWidth` so labels align in a fixed left column while descriptions and errors remain tucked neatly under the editor.
- **Accessible wrappers around custom pickers or triggers**: wrap custom controls in `Field` so clicking the `<label>` automatically calls `FocusFirstEditor()` on the first focusable descendant and non-empty `ErrorMessage` renders a `role="alert"` row.

## When not to use

- **Standard single-line text input without custom frame composition**: use [Input](/arc/input), which already combines `FieldVariant` chrome, sizes, and `Leading`/`Trailing` slots in one component.
- **Single-field forms needing reserved-line message swaps, `Success` state, or live `MaxLength` counters**: use [Form field](/arc/form-field), which animates message swaps without layout shift and tracks character counts automatically.
- **Multi-field forms with unified Enter/submit handling**: use [Form & item](/arc/form) (`Form` + `FormItem`) to orchestrate form-wide submission alongside field-level errors.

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
@using UIInput = AwAUI.UI.Input

<Field Label="Workspace slug"
       For="workspace-slug"
       Description="Used in your team's public URL."
       Required="true">
    <FieldFrame Size="ControlSize.Medium" Variant="FieldVariant.Outline">
        <Prefix>
            <span class="text-xs text-muted">https://</span>
        </Prefix>
        <UIInput Id="workspace-slug"
                 Placeholder="studio-core"
                 Class="h-full w-full border-0 bg-transparent text-sm text-foreground outline-none" />
        <Suffix>
            <span class="text-xs text-muted">.awaui.dev</span>
        </Suffix>
    </FieldFrame>
</Field>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

new Field
{
    Label = "Workspace slug",
    For = "workspace-slug",
    Required = true,
    Description = "Used in your team's public URL.",
    Children =
    [
        new FieldFrame
        {
            Prefix = new Span("https://") { Class = "text-xs text-muted" },
            Suffix = new Span(".awaui.dev") { Class = "text-xs text-muted" },
            Children =
            [
                new AwAUI.UI.Input
                {
                    Id = "workspace-slug",
                    Placeholder = "studio-core",
                    Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none",
                },
            ],
        },
    ],
};
```

### Horizontal label alignment

Set `LabelPlacement="FieldLabelPlacement.Left"` with a consistent `LabelWidth` (in logical pixels) for compact inspector panels and settings rows. The label aligns beside the editor with `pt-2.5` top padding, while `Description` and `ErrorMessage` stay aligned in the editor column below.

<Demo name="Horizontal label alignment" />

### FieldFrame variants, sizes & states

`FieldFrame` supports `Outline` and `Ghost` variants, `Small` (36 px), `Medium` (44 px), and `Large` (50 px) minimum heights, and `ReadOnly`, `Invalid`, `FocusActive`, and `Disabled` visual states.

<Demo name="FieldFrame variants, sizes & states" />

## Anatomy and states

### Anatomy

1. **Label** (`data-slot="arc-field-label"`): a `<label>` sized by `Size` (`12px` for `Small`, `13px` for `Medium`, `15px` for `Large`). Setting `LabelVisible="false"` applies `sr-only` so assistive technology still reads it. Clicking the label focuses the target or first enabled focusable `<input>`, `<textarea>`, or `<button>` inside the editor column.
2. **Required indicator**: when `Required` and `LabelVisible` are `true`, renders a red `*` marked `aria-hidden="true"`.
3. **Editor column** (`data-slot="arc-field-content"`): hosts `Field.Children` above the description and error rows.
4. **Description** (`data-slot="arc-field-description"`): muted `text-xs text-secondary` helper copy below the editor.
5. **Error row** (`data-slot="arc-field-error"`, `role="alert"`): displays `CircleAlert` alongside `ErrorMessage` in `text-xs font-medium text-danger`; any non-empty `ErrorMessage` automatically puts `Field` into the invalid state (`data-invalid="true"`).
6. **FieldFrame shell** (`data-slot="arc-field-frame"`): `Outline` (`border-border-strong bg-surface`) or `Ghost` (`border-transparent bg-transparent`) container with `arc-field-frame-prefix`, `arc-field-frame-content`, and `arc-field-frame-suffix` slots.

### Best practices

- Pair `Field.For` with the inner control's `Id` so native browser label association works alongside the `OnClick` fallback.
- Use `FieldFrame.FocusActive="true"` when building custom popup triggers (like `SearchBox` or `Select`) that should keep the focused border active while their popup is open.
- Keep `Prefix` and `Suffix` visually muted (`text-secondary` or `text-muted`) so user-entered values remain the primary focal point.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- `FieldFrame` smoothly transitions `border-color`, `background-color`, and `box-shadow` across rest, hover, focus-within, and invalid states.
- `Field` mounts description and `role="alert"` error rows immediately without shifting vertical spacing when static.

## Accessibility and keyboard

- Setting `LabelVisible="false"` keeps the `<label>` in the DOM with `sr-only` so screen readers still announce the field name.
- The decorative `*` required marker carries `aria-hidden="true"`; pair the inner input with `aria-required="true"` or `aria-invalid="true"` when needed.
- Error rows carry `role="alert"` so validation failures are announced when rendered.
- Clicking the label calls `FocusFirstEditor()`, focusing the first enabled `<input>`, `<textarea>`, or `<button>` inside the field.

## API reference

Public properties on `Field`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Helper text rendered below the editor. |
| `ErrorMessage` | `string?` | `null` | Error message rendered below the editor; non-empty implies `Invalid`. |
| `For` | `string?` | `null` | Optional target input `Id` associated with the `<label for="...">`. |
| `Invalid` | `bool` | `false` | Marks the field invalid (`data-invalid="true"`, danger label) even when `ErrorMessage` is empty. |
| `Label` | `string?` | `null` | Visible label (and accessible name) for the field. |
| `LabelPlacement` | `FieldLabelPlacement` | `Top` | Label layout relative to the editor (`Top` or `Left`). |
| `LabelVisible` | `bool` | `true` | When `false`, visually hides the label (`sr-only`) while keeping it accessible. |
| `LabelWidth` | `double?` | `null` | Optional explicit label column width in pixels when `LabelPlacement` is `Left`. |
| `Required` | `bool` | `false` | Displays a decorative `*` required indicator next to the visible label. |
| `Size` | `ControlSize` | `Medium` | Label typography scale (`Small` 12 px, `Medium` 13 px, `Large` 15 px). |
| `Children` | `NodeList?` | `null` | Editor control(s) hosted by the field. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the field container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public properties and callbacks on `FieldFrame`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Prefix` | `Node?` | `null` | Optional content rendered before the main editor (icon, currency, protocol). |
| `Suffix` | `Node?` | `null` | Optional content rendered after the main editor (unit, clear button, chevron). |
| `Size` | `ControlSize` | `Medium` | Control minimum height preset (`Small` 36 px, `Medium` 44 px, `Large` 50 px). |
| `Variant` | `FieldVariant` | `Outline` | Visual chrome variant (`Outline` or `Ghost`). |
| `Invalid` | `bool` | `false` | Highlights the frame border with `--arc-danger` and sets `data-invalid="true"`. |
| `Disabled` | `bool` | `false` | Dims the frame (`opacity-50`) and disables pointer interaction. |
| `ReadOnly` | `bool` | `false` | Marks the frame read-only (`data-readonly="true"`) and suppresses hover border darkening. |
| `FocusActive` | `bool` | `false` | Explicitly keeps the active foreground border when focus is managed externally. |
| `Children` | `NodeList?` | `null` | Main editor content rendered inside the frame. |
| `Ref` | `Ref<Element>?` | `null` | Optional element reference forwarded to the frame container. |
| `OnPointerDown` | `Action<PointerEvent>?` | `null` | Optional pointer-down handler on the frame container. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the frame container. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px control height (`--arc-control-sm`) and 12 px `Field` label. |
| `Medium` | `1` | Default 44 px control height (`--arc-control-md`) and 13 px `Field` label. |
| `Large` | `2` | Prominent 50 px control height (`--arc-control-lg`) and 15 px `Field` label. |

### `FieldLabelPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Top` | `0` | Label sits above the editor column (default). |
| `Left` | `1` | Label sits in a column to the left of the editor, with description and error below the editor. |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` | Standard bordered surface chrome with hover and focus border emphasis. |
| `Ghost` | `1` | Borderless transparent chrome that reveals a muted surface on hover and a border on focus. |

## Related

- [Form field](/arc/form-field): Single-field wrapper with reserved message line, automatic `aria-describedby`, `Success` state, and live `MaxLength` count.
- [Form & item](/arc/form): Form-wide submit orchestration (`Form`) and field grouping (`FormItem`).
- [Input](/arc/input): Ready-to-use single-line text field with `Leading` and `Trailing` slots.
- [Search box](/arc/search-box): Built on `FieldFrame` with an anchored non-focus-stealing popup panel.

## Source

- `src/AwA.Arc.Primitives/TextFields/Field.cs`
- `src/AwA.Arc.Primitives/TextFields/FieldFrame.cs`
- NuGet package: `AwAUI.Arc`
