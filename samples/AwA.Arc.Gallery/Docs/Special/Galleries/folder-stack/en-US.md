---
title: "Folder stack"
summary: "Interactive layered folder pocket with a 3D-hinged frosted glass flap that fans cards out like a hand of cards and launches a fly-out preview."
---

<Demo name="FolderStack" />

## When to use

`FolderStack` renders a tactile folder pocket with visual cards peeking above its frosted glass front flap. Hovering or clicking swings the front flap open in 3D perspective while the files fan out in an arc like a hand of cards. Hovering or focusing any card lifts it and nudges neighboring cards apart; clicking a card flies it to the center into a blurred backdrop preview while the remaining cards tuck back into the folder.

- **Hero showcases and empty states**: show what a folder, album, or workspace holds at a glance without consuming an entire grid.
- **Attachment previews**: give a compact set of image attachments or design deliverables a tactile, playful reveal.
- **Portfolios and moodboards**: present a curated bundle of visual studies in a tight card footprint.

## When not to use

- **Dense file management**: when users need to sort, filter, or scan many files, use [Table](/arc/table), [Data grid](/arc/data-grid), or [Photo grid](/arc/photo-grid).
- **Large collections**: fanning more than about seven visible cards crowds the arc; use [Lightbox gallery](/arc/lightbox-gallery) or [Photo grid](/arc/photo-grid) instead.
- **Non-visual file lists**: cards are designed for photographic thumbnails or custom `Painter` artwork rather than text-only filenames.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special visuals controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<FolderStack Label="Moodboard"
             StageHeight="400"
             MaxVisible="5"
             OpenOnHover="true"
             Items="@moodboardFiles" />
```

### C#

```csharp
using AwA.Arc.Special;

var files = new[]
{
    new FolderStackItem { Id = "chair", Title = "lounge-chair.jpg", Alt = "Oak lounge chair", SceneIndex = 0 },
    new FolderStackItem { Id = "lamp", Title = "ceramic-lamp.jpg", Alt = "Ceramic lamp", SceneIndex = 1 },
    new FolderStackItem { Id = "throw", Title = "linen-throw.jpg", Alt = "Linen throws", SceneIndex = 3 },
};

var folder = new FolderStack
{
    Label = "Moodboard",
    StageHeight = 400f,
    MaxVisible = 5,
    OpenOnHover = true,
    Items = files,
    OnOpenChange = isOpen => Console.WriteLine($"Folder open: {isOpen}"),
    OnSelectionChanged = (_, item) => Console.WriteLine($"Previewing: {item?.Title ?? "none"}"),
};
```

### Hover, pinning, and imperative control

- `OpenOnHover` (default `true`) opens the folder when a mouse pointer enters the pocket and closes it when the pointer leaves the stage, unless the folder was pinned open by a click. Touch and keyboard always toggle via tap or activation.
- `MaxVisible` (default `5`, clamped `1..12`) controls how many visible files fan out simultaneously, while the label beneath the folder counts all items with `IsVisible = true`.
- Set `IsOpen` and `SelectedItem` for controlled state, or drive the folder imperatively via `Open()`, `Close()`, `Toggle()`, `OpenPreview(item)`, and `ClosePreview()`.
- Set `ReduceTransparency = true` to replace the frosted glass flap and blurred preview scrim with opaque raised surfaces.

### Best practices

- Keep `MaxVisible` between `3` and `7` so fanned cards remain easy to target and read.
- Supply `Title` and `Alt` on every `FolderStackItem` so the fly-out caption and screen-reader announcements stay descriptive.
- Ensure at least `360px`–`400px` of `StageHeight` when cards will expand into the centered fly-out preview.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **3D flap & staggered fan**: The frosted front flap hinges open in 3D perspective on a spring while cards fan outward from center to edge with staggered timing; hovering or focusing a card lifts it and nudges adjacent cards apart.
- **Fly-out preview**: Activating a card morphs it to the center above a blurred scrim while remaining cards tuck back into the pocket; closing reverses smoothly from any mid-flight pose.
- **DrawingSurface rendering**: All flap perspective, spring physics, and card transforms paint on a `DrawingSurface` with zero per-frame DOM rebuilds, honoring `ArcThemeManager.MotionLevel` (**Full** springs, **Reduced** quick fades without spatial flight, **Off** snaps immediately).

## Accessibility and keyboard

- The root container exposes `role="group"` with `aria-label` from `Label`.
- The folder trigger exposes `aria-expanded` and an accessible label combining `Label` and the formatted file count (`CountFormat`).
- Opening a card preview updates `aria-hidden="false"` on the preview chrome and labels the dismiss button via `CloseLabel`; pressing `Escape` closes the preview first, and pressing `Escape` again closes the open folder.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` | On the folder trigger, opens or closes the folder; on a fanned card, launches the fly-out preview. |
| `ArrowLeft` / `ArrowUp` | Moves focus to the previous enabled card in the fanned hand. |
| `ArrowRight` / `ArrowDown` | Moves focus to the next enabled card in the fanned hand. |
| `Escape` | Closes the active fly-out preview, or closes the open folder if no preview is active. |

## API reference

Public properties, methods, and callbacks on `FolderStack`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<FolderStackItem>?` | `null` | Files inside the folder; defaults to seven built-in moodboard files when null or empty. |
| `IsOpen` | `bool?` | `null` | Controlled open state; when null, managed internally starting from `DefaultIsOpen`. |
| `DefaultIsOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `SelectedItem` | `FolderStackItem?` | `null` | Controlled file currently open in the fly-out preview, or null when closed. |
| `MaxVisible` | `int` | `5` | Maximum number of visible files fanned simultaneously (clamped `1..12`). |
| `OpenOnHover` | `bool` | `true` | Opens on mouse hover and closes on leave unless pinned open by a click. |
| `StageHeight` | `float` | `400` | Fixed height of the folder stack stage in px. |
| `Label` | `string` | `"Folder"` | Folder name displayed underneath and exposed as `aria-label`. |
| `CountFormat` | `string` | `"{0} files"` | Format string for the visible file count below the folder. |
| `PreviewLabelFormat` | `string` | `"Preview {0}"` | Accessible name format for each fanned card (`{0}` = file title). |
| `CloseLabel` | `string` | `"Close preview"` | Accessible label for the preview dismiss button. |
| `ReduceTransparency` | `bool` | `false` | Disables backdrop blur on the front flap and preview scrim and renders opaque surfaces. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked whenever the open state changes. |
| `OnSelectionChanged` | `Action<FolderStackItem, FolderStackItem>?` | `null` | Invoked when the previewed file changes (`oldItem`, `newItem`). |
| `OnItemInvoked` | `Action<FolderStackItem, int>?` | `null` | Invoked when an enabled file card is activated. |
| `CurrentIsOpen` | `bool` | `false` | Read-only current open state. |
| `CurrentSelectedItem` | `FolderStackItem?` | `null` | Read-only currently previewed file item. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Open()` / `Close()` / `Toggle()` | `void` | `—` | Imperatively open, close, or toggle the folder fan. |
| `OpenPreview(item)` / `ClosePreview()` | `void` | `—` | Imperatively open or dismiss the centered fly-out preview for a specific item. |

## Supporting types

### `FolderStackItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Optional stable identifier for the file. |
| `Title` | `string` | `""` | Short file name shown under the fly-out preview and read by assistive technology. |
| `Caption` | `string?` | `null` | Optional secondary caption or metadata. |
| `Alt` | `string?` | `null` | Accessible description of the image; also used as fallback caption when `Title` is empty. |
| `Image` | `Bitmap?` | `null` | Optional bitmap displayed on the card with `UniformToFill` cropping. |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for procedural card artwork. |
| `SceneIndex` | `int?` | `null` | Optional built-in landscape scene index (`0..11`) rendered in vector space. |
| `AccentColor` | `Color?` | `null` | Optional accent tint for placeholder artwork when no image or scene is supplied. |
| `IsEnabled` | `bool` | `true` | Whether the card can be focused, hovered for lift, and opened in preview. |
| `IsVisible` | `bool` | `true` | Whether the file is counted and eligible to fan out from the folder. |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable 2D spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused full-viewport lightbox.
- [Photo grid](/arc/photo-grid): Responsive justified or masonry photographic gallery layout.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and hover zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/FolderStack.cs`
- NuGet package: `AwAUI.Arc.Special`
