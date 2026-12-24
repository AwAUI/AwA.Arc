---
title: "Toast & stack"
summary: "FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons."
---

<Demo name="From Anywhere" />

## When to use

`ToastStack` — FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.

- Use for transient status feedback that does not require immediate action.
- **Inline status communication**: highlight warnings, tips, maintenance notices, or validation summaries inside the page flow.
- **Transient action feedback**: confirm saves, copies, and background completions automatically without stealing focus.
- **Global announcements and consent**: present release highlights or privacy preferences clearly without obscuring primary workflows.

## When not to use

- Use alert for persistent contextual status, dialog for required acknowledgement, and undo-toast when a destructive action needs an undo affordance.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

<div class="flex flex-wrap items-center gap-2.5">
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">Success</Button>
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">Info</Button>
    <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">With Undo</Button>
</div>

<ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" />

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

## Anatomy and states

Mount a single ToastStack at your application root and pass its ToastStore down to features or callbacks.

### Variants and sizes

- **`ToastTone`**: `Default`, `Success`, `Warning`, `Danger`, `Info`, `Loading`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.
- **Performance**: Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

## API reference

Public properties and callbacks on `ToastStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Position` | `ToastPosition` | `BottomRight` | Viewport anchor: TopRight, BottomRight, TopCenter, or BottomCenter. |
| `Store` | `ToastStore?` | `null` | Reactive store managing active toast entries and dismissal. |
| `VisibleToasts` | `int` | `3` | Number of visible stacked layers when collapsed; hover or focus fans out all entries and pauses timers. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the stack container. |

## Supporting types

### `ToastEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional explicit identifier; generated automatically when omitted. |
| `Title` | `string?` | `—` | Primary toast heading. |
| `Description` | `string?` | `—` | Optional supporting description. |
| `Tone` | `ToastTone` | `—` | Visual tone of the toast. |
| `ActionLabel` | `string?` | `—` | Optional inline action button label. |
| `OnAction` | `Action?` | `—` | Callback invoked when the inline action button is clicked. |
| `DurationMs` | `int` | `—` | Auto-dismiss timeout in milliseconds. Values <= 0 disable auto-dismiss. |
| `Dismissible` | `bool` | `—` | Whether a close button is rendered on the toast. |
| `CreatedAt` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |

### `ToastPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TopRight` | `0` |  |
| `BottomRight` | `1` |  |
| `TopCenter` | `2` |  |
| `BottomCenter` | `3` |  |

### `ToastStore` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Entries` | `ToastEntry[]` | `—` | Collection data supplied by the consuming application. |

### `ToastTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` |  |
| `Success` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |
| `Info` | `4` |  |
| `Loading` | `5` |  |

## Related

- [Alert](/arc/alert): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet package: `AwAUI.Arc`
