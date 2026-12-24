---
title: "Toast & stack"
summary: "FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons."
---

<Demo name="From Anywhere" />

## When to use

`ToastStack` renders a depth-stacked, viewport-anchored queue of floating notifications driven by a reactive `ToastStore`. Newest entries sit at the front while older entries tuck behind cleanly; hovering or focusing the stack fans all visible cards out and pauses their `UIClock`-driven auto-dismiss timers.

- **Background job completions**: report `"Export ready"` or `"Sync failed"` from async services or toolbar callbacks without interrupting what the user is typing.
- **Reversible actions with inline undo**: trigger `"Conversation archived"` with an `"Undo"` button (`ActionLabel` / `OnAction`) that restores the item and shows a follow-up confirmation.
- **In-place loading updates**: pass an explicit `Id` to `ToastStore.Show(new ToastOptions { Id = "upload", Tone = ToastTone.Loading, DurationMs = 0 })` and call `Show` again with the same `Id` when the upload succeeds or fails.
- **Multi-source app notifications**: funnel success, warning, info, and error results into one consistent corner or centered edge via a shared `ToastStore`.

## When not to use

- **A single standalone card outside a global queue**: use [Toast](/arc/toast-card) directly in inline previews or custom hosts.
- **Persistent messages that must stay until resolved** (such as a failed payment or quota warning): use [Alert](/arc/alert), because stacked toasts auto-dismiss and older ones tuck behind newer cards.
- **Blocking decisions that require immediate user confirmation**: use [Dialog](/arc/dialog).
- **Site-wide top banners for release news or maintenance**: use [Announcement bar](/arc/announcement-bar).
- **Dedicated undo toast component**: see [Undo toast](/arc/undo-toast) when you want a specialized undo confirmation pill.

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

Mount a single `<ToastStack>` near your application root, pass a shared `ToastStore`, and call `Show`, `Dismiss`, or `Clear` from any feature or callback.

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">Success</Button>
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">Info</Button>
    <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">With Undo</Button>
</div>

<ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" VisibleToasts="3" />

@code {
    readonly ToastStore _toasts = new();

    void NotifySuccess() => _toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
    void NotifyInfo() => _toasts.Show("Update available", "AwA.Arc v0.2.0 is ready.", ToastTone.Info);
    void NotifyUndo() => _toasts.Show(new ToastOptions
    {
        Title = "Conversation archived",
        Description = "Moved to Archive folder.",
        ActionLabel = "Undo",
        DurationMs = 6000,
        OnAction = () => _toasts.Show("Restored", tone: ToastTone.Success),
    });
}
```

### C# composition & in-place updates

```csharp
var toasts = new ToastStore();

// Mount once near your root:
new ToastStack
{
    Store = toasts,
    Position = ToastPosition.BottomRight,
    VisibleToasts = 3,
};

// Show a persistent loading toast and update it in place with the same Id:
string id = toasts.Show(new ToastOptions
{
    Id = "csv-export",
    Title = "Exporting invoices",
    Description = "Preparing 412 records...",
    Tone = ToastTone.Loading,
    DurationMs = 0, // <= 0 disables auto-dismiss until updated
});

// Later, when export completes:
toasts.Show(new ToastOptions
{
    Id = id,
    Title = "Export ready",
    Description = "412 invoices, 1.8 MB.",
    Tone = ToastTone.Success,
    ActionLabel = "Download",
    DurationMs = 5000,
    OnAction = () => OpenExportFile(),
});
```

## Anatomy and states

1. **Portal region** (`data-slot="arc-toast-stack"`): mounted inside a `Portal` (`OverlayZOrder.Toast`) with `Role.Region` (`aria-label="Notifications"`), `w-[360px] max-w-[calc(100vw-2rem)]`, and anchored to `Position` (`TopRight`, `BottomRight`, `TopCenter`, or `BottomCenter`).
2. **Depth-stacked cards** (`data-slot="arc-toast"`): at rest, the newest toast sits at `depth = 0` (`bg-surface-raised shadow-floating`) while up to `VisibleToasts - 1` older cards tuck behind it (`14px` vertical step, `-0.05` scale per layer, `bg-surface-muted shadow-raised`).
3. **Expanded fan-out**: hovering or moving keyboard focus into the stack sets `data-expanded="true"` and `data-paused="true"`, fanning all queued cards out with a `10px` gap based on measured heights and pausing all active `UIClock` timers until pointer and focus leave.
4. **Card content**: `18px` semantic glyph (or animated `ArcSpinner` for `ToastTone.Loading`), `Title`, optional `Description`, optional inline `ActionLabel` pill button (clicking invokes `OnAction` and dismisses that entry), and optional `Dismissible` close button (`"Dismiss notification"`).
5. **Swipe-to-dismiss**: dragging a dismissible card horizontally (`>= 88px` distance or flick velocity `>= 420 px/s` with `>= 24px` travel) dismisses it immediately without triggering DOM rebuilds during the drag.

### Content guidelines and best practices

- Keep `Title` to a short past-tense statement (`"Release published"`, `"Draft saved"`) and reserve `Description` for counts, destinations, or next steps.
- Always update or dismiss `ToastTone.Loading` toasts (`DurationMs <= 0`) when the async operation settles so loading spinners never remain stuck on screen.
- Choose `ToastTone` semantically: `Default` for neutral saves, `Info` for updates, `Success` for completions, `Warning` for approaching limits, `Danger` for failures, and `Loading` for active background tasks.
- Avoid firing a new toast on every poll tick or keystroke; batch updates or replace the same toast by passing a stable `Id`.

### Composition and design tokens

`Class` merges additional Tailwind/Arc classes onto the fixed stack container. Time-based auto-dismissal runs on AwAUI's `UIClock`, keeping timing deterministic across desktop, headless tests, and browser frames.

Tokens referenced by this component: `--arc-accent`, `--arc-border`, `--arc-border-strong`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-secondary`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`.

## Motion

- Honors `ArcThemeManager.MotionLevel`: cards enter with `animate-arc-toast-in`, tuck behind the front toast (`14px` offset and `-0.05` scale per depth), and fan out smoothly on hover/focus; horizontal swipe gestures track pointer velocity directly on the element style layer.

## Accessibility and keyboard

- **ARIA roles**: the stack container renders with `Role.Region` (`aria-label="Notifications"`). Individual cards automatically select `Role.Alert` for `ToastTone.Warning` and `ToastTone.Danger`, and `Role.Status` for `Default`, `Info`, `Success`, and `Loading`.
- **Keyboard**: `Tab` / `Shift+Tab` moves focus into the stack's action and close buttons, automatically expanding the stack and pausing all auto-dismiss timers while focus remains inside; `Enter` or `Space` activates the focused action or close button.

## API reference

Public properties on `ToastStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Store` | `ToastStore?` | `null` | Reactive store managing active `ToastEntry` items and dismissal. |
| `Position` | `ToastPosition` | `ToastPosition.BottomRight` | Viewport anchor corner or center edge. |
| `VisibleToasts` | `int` | `3` | Maximum number of stacked layers visible when collapsed; hover or focus fans out all entries. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the stack container. |

## Supporting types

### `ToastStore` (class)

| Member | Signature / Type | Description |
| --- | --- | --- |
| `Entries` | `ToastEntry[]` | Reactive snapshot of active toast entries (reading inside `Build()` subscribes to updates). |
| `Peek()` | `IReadOnlyList<ToastEntry>` | Returns current toast entries without registering a reactive dependency. |
| `Show(ToastOptions)` | `string` | Enqueues a new toast (or replaces an existing entry with the same `Id`) and returns its `Id`. |
| `Show(string, string?, ToastTone, int)` | `string` | Convenience overload accepting `title`, optional `description`, `tone` (`Default`), and `durationMs` (`5000`). |
| `Dismiss(string)` | `void` | Removes the toast matching the given `Id` if present. |
| `Clear()` | `void` | Clears all active toast entries from the store. |

### `ToastOptions` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional explicit identifier; auto-generated when omitted, or reused to update an active toast in place. |
| `Title` | `string?` | `null` | Primary toast heading text. |
| `Description` | `string?` | `null` | Optional supporting description beneath the title. |
| `Tone` | `ToastTone` | `ToastTone.Default` | Semantic visual tone and default icon. |
| `ActionLabel` | `string?` | `null` | Optional inline action button label rendered inside the card. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is clicked (also dismisses the toast). |
| `DurationMs` | `int` | `5000` | Auto-dismiss delay in milliseconds; values `<= 0` disable auto-dismiss. |
| `Dismissible` | `bool` | `true` | Controls whether a close button and swipe-to-dismiss are enabled. |

### `ToastEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Resolved unique identifier of the toast entry. |
| `Title` | `string?` | `—` | Primary toast heading. |
| `Description` | `string?` | `—` | Optional supporting description. |
| `Tone` | `ToastTone` | `—` | Semantic tone applied to the icon and ARIA role. |
| `ActionLabel` | `string?` | `—` | Optional inline action button label. |
| `OnAction` | `Action?` | `—` | Callback invoked when the inline action button is clicked. |
| `DurationMs` | `int` | `—` | Configured auto-dismiss timeout in milliseconds (`<= 0` disables timer). |
| `Dismissible` | `bool` | `—` | Whether the close button and swipe-to-dismiss gesture are active. |
| `CreatedAt` | `DateTimeOffset` | `—` | UTC timestamp recorded when the entry was created or replaced. |

### `ToastPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TopRight` | `0` | Anchors the stack `24px` from the top-right corner of the viewport. |
| `BottomRight` | `1` | Anchors the stack `24px` from the bottom-right corner of the viewport (default). |
| `TopCenter` | `2` | Horizontally centers the stack `24px` from the top edge of the viewport. |
| `BottomCenter` | `3` | Horizontally centers the stack `24px` from the bottom edge of the viewport. |

### `ToastTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Neutral toast without a default icon (`Role.Status`). |
| `Success` | `1` | Confirmation toast with a `CircleCheck` icon in `text-success`. |
| `Warning` | `2` | Cautionary toast with a `TriangleAlert` icon in `text-warning` (`Role.Alert`). |
| `Danger` | `3` | Error toast with a `CircleAlert` icon in `text-danger` (`Role.Alert`). |
| `Info` | `4` | Informational toast with an `Info` icon in `text-accent`. |
| `Loading` | `5` | In-progress toast rendering an animated `ArcSpinner` (`LoaderCircle`). |

## Related

- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Alert](/arc/alert): Semantic inline status banner for persistent notices inside page content.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent badge, CTA link, and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional, and category toggles.
- [Undo toast](/arc/undo-toast): Specialized undo confirmation bar with countdown indicator.

## Source

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet package: `AwAUI.Arc`
