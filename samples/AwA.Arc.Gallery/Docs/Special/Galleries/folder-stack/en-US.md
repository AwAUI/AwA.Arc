---
title: "Folder stack"
summary: "Interactive layered folder preview fanning cards on hover/click."
---

<Demo name="FolderStack" />

## When to use

`FolderStack` — Interactive layered folder preview fanning cards on hover/click.

- Use when you need interactive layered folder preview fanning cards on hover/click.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`FolderStack` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.
- All per-frame spring physics and 3D flap perspective paint directly on a DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Interactive layered folder preview fanning cards on hover/click.
- **Responsive**: Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.

## API reference

Public properties and callbacks on `FolderStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseLabel` | `string` | `"Close preview"` | Accessible label for the preview close button (default "Close preview"). |
| `CountFormat` | `string` | `"{0} files"` | Format string for the total file count shown under the folder (default "{0} files"). |
| `DefaultIsOpen` | `bool` | `false` | Initial open state when uncontrolled (default false). |
| `IsOpen` | `bool?` | `null` | Controlled open state; when null, the folder manages open/close internally starting from DefaultIsOpen. |
| `Label` | `string` | `"Folder"` | Folder name displayed under the folder and used for its accessible name (default "Folder"). |
| `MaxVisible` | `int` | `5` | Maximum number of visible files fanned at once (default 5; clamped to 1–12). The label counts all visible files. |
| `OpenOnHover` | `bool` | `true` | Whether hovering a mouse pointer over the folder opens it and leaving the stage closes it, unless pinned open by a click (default true). Touch and keyboard always toggle via click/activation. |
| `PreviewLabelFormat` | `string` | `"Preview {0}"` | Accessible name format for each file card; {0} is the file title (default "Preview {0}"). |
| `ReduceTransparency` | `bool` | `false` | When true, disables backdrop blur on the front flap and preview scrim and renders opaque surfaces. |
| `SelectedItem` | `FolderStackItem?` | `null` | Controlled file currently open in the fly-out preview, or null when unmanaged/closed. |
| `StageHeight` | `float` | `400` | Fixed height of the folder stack stage in px (default 400). |
| `Items` | `IReadOnlyList<FolderStackItem>?` | `null` | Files inside the folder; defaults to the seven official ArcGallery Moodboard files when null or empty. |
| `OnItemInvoked` | `Action<FolderStackItem, int>?` | `null` | Raised when the user activates an enabled file card via click, tap, Enter or Space. |
| `OnOpenChange` | `Action<bool>?` | `null` | Raised whenever the open state changes (by hover, click, keyboard or code). |
| `OnSelectionChanged` | `Action<FolderStackItem, FolderStackItem>?` | `null` | Raised whenever the previewed file changes (old item, new item). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentIsOpen` | `bool` | `not extracted` | Read-only current is open state exposed by the component. |
| `CurrentSelectedItem` | `FolderStackItem?` | `not extracted` | Read-only current selected item state exposed by the component. |

## Supporting types

### `FolderStackItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional stable identifier for the file. |
| `Title` | `string` | `—` | Short file name or title shown under the fly-out preview and announced by assistive technology. |
| `Caption` | `string?` | `—` | Optional secondary caption or metadata (preserved for backwards compatibility). |
| `Alt` | `string?` | `—` | Accessible description of the image, also used as fallback caption when Title is empty. |
| `Image` | `Bitmap?` | `—` | Optional bitmap displayed on the card with UniformToFill cropping. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter for procedural card artwork. |
| `SceneIndex` | `int?` | `—` | Optional built-in ArcGallery landscape scene index (0–11) rendered natively in vector space. |
| `AccentColor` | `Color?` | `—` | Optional accent tint for the built-in OKLab placeholder artwork when no image/scene is supplied. |
| `IsEnabled` | `bool` | `—` | Whether the file card can be focused, hovered for lift, and opened in preview (default true). |
| `IsVisible` | `bool` | `—` | Whether the file is counted and eligible to be fanned from the folder (default true). |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](/arc/photo-grid): Responsive masonry/bento photographic gallery layout.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/FolderStack.cs`
- NuGet package: `AwAUI.Arc.Special`
