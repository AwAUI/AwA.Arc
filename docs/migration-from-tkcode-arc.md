# Migrating from TKCode.Arc (Avalonia) to AwA.Arc (AwAUI)

This guide maps **TKCode.Arc** (Avalonia) packages, controls, and design tokens to their **AwA.Arc** (AwAUI) equivalents so teams migrating desktop and industrial applications can locate every component quickly.

---

## 1. NuGet Package IDs vs C# Namespaces

`AwA.Arc` uses **`AwAUI.Arc*`** for NuGet package IDs, while assembly names and C# namespaces stay **`AwA.Arc*`** (most core controls live in the flat `AwA.Arc` namespace for concise markup and C# authoring):

| NuGet Package ID | Assembly Name | Primary C# Namespace | Registrar (`Application.Initialize`) |
|---|---|---|---|
| `AwAUI.Arc` *(umbrella)* | `AwA.Arc` | `AwA.Arc` | `ArcControls.Register(); ArcTheme.Register();` |
| `AwAUI.Arc.Core` | `AwA.Arc.Core` | `AwA.Arc`, `AwA.Arc.Motion` | `ArcTheme.Register()` |
| `AwAUI.Arc.Primitives` | `AwA.Arc.Primitives` | `AwA.Arc` | `ArcControls.Register()` |
| `AwAUI.Arc.Tables` | `AwA.Arc.Tables` | `AwA.Arc` | Auto-registered via `ArcControls.Register()` |
| `AwAUI.Arc.Charts` | `AwA.Arc.Charts` | `AwA.Arc` | Auto-registered via `ArcControls.Register()` |
| `AwAUI.Arc.Extras` | `AwA.Arc.Extras` | `AwA.Arc` | Auto-registered via `ArcControls.Register()` |
| `AwAUI.Arc.DataGrid` | `AwA.Arc.DataGrid` | `AwA.Arc.DataGrid` | `ArcDataGridControls.Register()` |
| `AwAUI.Arc.Pro` | `AwA.Arc.Pro` | `AwA.Arc` | `ArcProControls.Register()` |
| `AwAUI.Arc.Dock` | `AwA.Arc.Dock` | `AwA.Arc.Dock` | `ArcDockControls.Register()` |
| `AwAUI.Arc.Ribbon` | `AwA.Arc.Ribbon` | `AwA.Arc.Ribbon` | `ArcRibbonControls.Register()` |
| `AwAUI.Arc.Workflow` | `AwA.Arc.Workflow` | `AwA.Arc.Workflow` | `ArcWorkflowControls.Register()` |

---

## 2. Control Mapping Table

### Windowing, Layout & High-Density Grids

| TKCode.Arc (Avalonia) | AwA.Arc (AwAUI) | Package | Notes |
|---|---|---|---|
| `ArcWindow` / `TitleBar` | `ArcWindow`, `TitleBar`, `WindowCaptionButtons` | `AwAUI.Arc.Primitives` | Native window chrome with caption buttons & theme integration. |
| `VirtualizingUniformWrapPanel` | `VirtualizingUniformWrapPanel` + `VirtualizingUniformWrapPanelController` | `AwAUI.Arc.Primitives` | Responsive columns (`MinItemWidth`, `MinColumns`, `MaxColumns`), `Virtualizer` row virtualization, O(1) slot recycling, and `ScrollToIndex`. |
| `TilePanel` / `WaterfallPanel` / `CyclicPanel` | `TilePanel`, `WaterfallPanel`, `CyclicPanel` | `AwAUI.Arc.Primitives` | Bento grid, masonry waterfall, and cyclic panels with 2D FLIP spring animation. |
| `Sticky` / `BackToTop` / `FullScreenPanel` | `Sticky`, `BackToTop`, `FullScreenPanel`, `ScrollArea`, `ResizablePanels` | `AwAUI.Arc.Primitives` | Scroll-aware containers and split panes. |

### Inputs, Forms & Industrial Parameter Fields

| TKCode.Arc (Avalonia) | AwA.Arc (AwAUI) | Package | Notes |
|---|---|---|---|
| `LazyValueField` | `LazyValueField` + `LazyValueFieldController` | `AwAUI.Arc.Primitives` | Zero-editor idle fast path for 500+ polled tags; lazy editor mount on activation; `IsEditing`, `IsReadOnly`, `CommitOnBlur`, validation/dirty state, `EditStarted`/`Committed`/`Canceled`. |
| `InlineEdit` | `InlineEdit` | `AwAUI.Arc.Primitives` | Lightweight single-item click-to-edit text field. |
| `OnScreenKeyboard` | `OnScreenKeyboard` | `AwAUI.Arc.Primitives` | Built-in `Qwerty`, `Numeric`, `SignedNumeric`, `Digits` presets; non-focus-stealing key dispatch. |
| Touch keyboard popup host / behaviors | `OnScreenKeyboardHost` + `OnScreenKeyboardInput` + `OnScreenKeyboardHostController` | `AwAUI.Arc.Primitives` | `TouchOnly` / `Always` / `Manual` activation, non-focus-stealing bottom-docked portal, numeric range & live validation bar, and automatic viewport avoidance. |
| `TextBox` / `Input` / `PasswordBox` / `Textarea` | `Input`, `PasswordField`, `PasswordStrength`, `Textarea`, `SearchBox`, `SearchField`, `ExpandingSearch` | `AwAUI.Arc.Primitives` | All accept `Rest = OnScreenKeyboardInput.Attributes(...)` for touch keypad metadata. |
| `NumericUpDown` / `NumberBox` | `NumberField`, `ScrubInput`, `MoneyInput` | `AwAUI.Arc.Primitives` | `NumberField` automatically exposes `aria-valuemin`/`aria-valuemax` and `InputMode="decimal"` to `OnScreenKeyboardHost`. |
| `SignaturePad` / `PropertyGrid` / `FileDropzone` | `SignaturePad`, `PropertyGrid`, `FileDropzone` | `AwAUI.Arc.Extras` | Included in umbrella `AwAUI.Arc`. |
| `TagInput` / `MentionInput` / `PhoneInput` / `ShortcutRecorder` | `TagInput`, `MentionInput`, `PhoneInput`, `ShortcutRecorder`, `TokenTextEditor` | `AwAUI.Arc.Primitives` | Specialized inputs under `SpecialInputs/`. |

### Selection, Navigation, Overlays & Feedback

| TKCode.Arc (Avalonia) | AwA.Arc (AwAUI) | Package | Notes |
|---|---|---|---|
| `Select` / `ComboBox` / `MultiSelect` | `Select`, `Combobox`, `MultiSelect`, `MorphSelect`, `Cascader`, `TransferBox`, `ChipGroup` | `AwAUI.Arc.Primitives` | Full keyboard navigation and filtering. |
| `TreeSelect` | `TreeSelect` | `AwAUI.Arc.Primitives` | Hierarchical dropdown selector. |
| `Toast` / `ToastStack` / `Message` | `Toast`, `ToastStack`, `ToastStore`, `Alert`, `AnnouncementBar` | `AwAUI.Arc.Primitives` | Imperative `ToastStore` with spring stacking. |
| `Dialog` / `Drawer` / `BottomSheet` / `Popover` / `Tooltip` | `Dialog`, `Drawer`, `BottomSheet`, `Popover`, `Tooltip`, `HoverCard`, `SplashScreen` | `AwAUI.Arc.Primitives` | Portal-hosted overlays with focus management. |
| `Tabs` / `Breadcrumb` / `Pagination` | `Tabs`, `FluidTabControl`, `Breadcrumb`, `Pagination`, `Stepper` | `AwAUI.Arc.Primitives` | Shared-element indicator animations. |
| `DatePicker` / `TimePicker` / `ColorPicker` | `Calendar`, `DatePicker`, `DateRangePicker`, `TimePicker`, `ColorPicker` | `AwAUI.Arc.Primitives` | Native popovers & OKLCH color picking. |
| `Button` / `Switch` / `Checkbox` / `Slider` | `Button`, `SplitButton`, `ButtonGroup`, `Switch`, `Checkbox`, `RadioGroup`, `RadioCards`, `SegmentedControl`, `ToggleGroup`, `Slider`, `ElasticSlider`, `RulerSlider` | `AwAUI.Arc.Primitives` | CVA-styled interactive controls. |

### Tables & Data Grids

| TKCode.Arc (Avalonia) | AwA.Arc (AwAUI) | Package | Notes |
|---|---|---|---|
| `Table` / `DataTable` | `Table` (`AwA.Arc.Table`), `TreeTable`, `TreeView`, `ReorderableList`, `FilterToolbar`, `TextFilterBox`, `NumberFilterBox`, `JsonViewer` | `AwAUI.Arc.Tables` | Lightweight structured data tables with sorting, filtering, and virtualization. |
| Spreadsheet / high-density editable `DataGrid` | `AwA.Arc.DataGrid.DataGrid` | `AwAUI.Arc.DataGrid` | Range selection, inline edit sessions, fill series handle, find controller, undo/redo, and TSV/CSV clipboard. |

---

## 3. Design Token Mapping (`ArcDesignTokenKind` / `DynamicResource` → `--arc-*` & Tailwind v4)

In Avalonia / `TKCode.Arc`, styles reference tokens via `{DynamicResource ...}` or `ArcDesignTokenKind`. In **AwA.Arc**, `ArcTheme.Attach(root)` projects `ArcDesignTokens` directly into CSS custom properties (`--arc-*`), which are bound to compiled Tailwind v4 theme utilities in `Styles/arc.css`:

### Colors & Surfaces

| `ArcDesignTokens` (C#) / TKCode Token | CSS Custom Property | Tailwind v4 Utility |
|---|---|---|
| `Background` | `--arc-background` | `bg-background` |
| `Surface` | `--arc-surface` | `bg-surface` |
| `SurfaceRaised` | `--arc-surface-raised` | `bg-surface-raised` |
| `SurfaceMuted` | `--arc-surface-muted` | `bg-surface-muted` |
| `Scrim` | `--arc-scrim` | `bg-scrim` |
| `Foreground` | `--arc-foreground` | `text-foreground` |
| `TextSecondary` | `--arc-text-secondary` | `text-secondary` |
| `TextMuted` | `--arc-text-muted` | `text-muted` |
| `Border` / `BorderSubtle` / `BorderStrong` | `--arc-border`, `--arc-border-subtle`, `--arc-border-strong` | `border-border`, `border-border-subtle`, `border-border-strong` |
| `Accent` / `AccentStrong` / `AccentSubtle` / `AccentForeground` | `--arc-accent`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-accent-foreground` | `bg-accent`, `bg-accent-strong`, `bg-accent-subtle`, `text-accent`, `text-accent-foreground` |
| `FocusRing` | `--arc-focus-ring` | `ring-focus-ring` |
| `Success` / `Warning` / `Danger` | `--arc-success`, `--arc-warning`, `--arc-danger` | `text-success`, `bg-success`, `text-warning`, `text-danger`, `border-danger` |
| `SuccessSubtle` / `WarningSubtle` / `DangerSubtle` | `--arc-success-subtle`, `--arc-warning-subtle`, `--arc-danger-subtle` | `bg-success-subtle`, `bg-warning-subtle`, `bg-danger-subtle` |
| `Series1` .. `Series4` | `--arc-series-1` .. `--arc-series-4` | `bg-series-1` .. `bg-series-4` |

### Geometry, Sizing & Elevation

| `ArcDesignTokens` (C#) | CSS Custom Property | Tailwind v4 Utility |
|---|---|---|
| `RadiusControl` / `RadiusPanel` / `RadiusSurface` / `RadiusPill` | `--arc-radius-control`, `--arc-radius-panel`, `--arc-radius-surface`, `--arc-radius-pill` | `rounded-control`, `rounded-panel`, `rounded-surface`, `rounded-pill` |
| `ControlSizeSM` / `ControlSizeMD` / `ControlSizeLG` | `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg` | `h-[var(--arc-control-sm)]`, `h-[var(--arc-control-md)]`, `h-[var(--arc-control-lg)]` |
| `GlyphSizeSM` / `GlyphSizeMD` / `GlyphSizeLG` | `--arc-glyph-sm`, `--arc-glyph-md`, `--arc-glyph-lg` | `size-[var(--arc-glyph-sm)]`, `size-[var(--arc-glyph-md)]`, `size-[var(--arc-glyph-lg)]` |
| `TypeXS` / `TypeSM` / `TypeBase` / `TypeLG` / `TypeXL` | `--arc-type-xs` .. `--arc-type-xl` | `text-[length:var(--arc-type-sm)]` or standard `text-xs`/`text-sm`/`text-base` |
| `ShadowResting` / `ShadowRaised` / `ShadowFloating` | `--arc-shadow-resting`, `--arc-shadow-raised`, `--arc-shadow-floating` | `shadow-resting`, `shadow-raised`, `shadow-floating` |

### Runtime Theme Switching

```csharp
// Attach once to UIRoot (or any scoped Element)
ArcTheme.Attach(root);

// Switch Light/Dark, Accent, Density, Corners, and Motion live without reloading XAML dictionaries
ArcTheme.Apply(t => t
    .Dark()
    .Accent(ArcAccentPreset.Blue)
    .Compact()
    .Motion(ArcMotionLevel.Reduced));
```

---

## 4. Industrial Touchscreen Parameter Grid Example

Combining `OnScreenKeyboardHost`, `VirtualizingUniformWrapPanel`, and `LazyValueField` gives a drop-in replacement for Avalonia industrial HMI parameter screens:

```csharp
using AwA.Arc;
using AwAUI.UI;

public sealed partial class PlcParameterScreen : Component
{
    private readonly VirtualizingUniformWrapPanelController _grid = new();
    private readonly OnScreenKeyboardHostController _osk = new();

    protected override Node Build() =>
        new OnScreenKeyboardHost
        {
            ActivationMode = OnScreenKeyboardActivationMode.TouchOnly,
            AvoidanceMode = OnScreenKeyboardAvoidanceMode.Auto,
            Controller = _osk,
            Children =
            [
                new VirtualizingUniformWrapPanel
                {
                    ItemCount = 1000,
                    MinItemWidth = 220,
                    ItemHeight = 84,
                    MinColumns = 2,
                    MaxColumns = 8,
                    Gap = 12,
                    RecycleElements = true,
                    Controller = _grid,
                    ItemBuilder = index => new Div
                    {
                        Class = "flex h-full flex-col justify-between rounded-panel border border-border bg-surface p-2.5",
                        Children =
                        [
                            new Text($"PLC_TAG_{index:D4}") { Class = "text-xs font-medium text-secondary" },
                            new LazyValueField
                            {
                                DefaultValue = "42.5",
                                EditKind = LazyValueFieldEditKind.Numeric,
                                Min = 0,
                                Max = 100,
                                Unit = "°C",
                                Label = $"PLC_TAG_{index:D4}",
                                CommitOnBlur = true,
                            },
                        ],
                    },
                },
            ],
        };
}
```
