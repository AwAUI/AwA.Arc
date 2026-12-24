---
title: "In-view title"
summary: "Staggered word-by-word kinetic display title reveal."
---

<Demo name="Kinetic display title reveal" />

## When to use

`InViewTitle` — Staggered word-by-word kinetic display title reveal.

- Use when you need staggered word-by-word kinetic display title reveal.
- **AI generation and loading status**: signal active synthesis or streaming progress subtly without jarring spinners.
- **Editorial and hero moments**: add crisp typographic reveals or rolling odometer numbers to key announcements and metrics.
- **Live diff communication**: morph changed words cleanly when status summaries or live values update.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

<div class="flex flex-col items-start gap-4">
    <InViewTitle Text="Crafted for physical motion"
                 Variant="InViewTitleVariant.Blur"
                 Level="1"
                 IsReplayEnabled="true"
                 InView="@_inView.Value"
                 ReplayKey="@_replay.Value" />
    <div class="flex gap-2">
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _replay.Update(v => v + 1))">Replay</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _inView.Update(v => !v))">Toggle InView</Button>
    </div>
</div>

@code {
    readonly State<bool> _inView = new(true);
    readonly State<int> _replay = new(0);
}
```

## Examples

### All five reveal variants

Compare Blur (8px focus pull), Word (0.9em baseline clip rise), Line (explicit lines 80ms apart), Tracking (center-out letter spread), and Wipe (soft-edged 90° gradient mask) in sync.

<Demo name="All five reveal variants" />

### Editorial hierarchy & CJK balanced wrapping

Heading scales H1 through H4 share the same P20 stagger cadence, with automatic CJK tokenization and optional CSS text-wrap: balance line width equalization.

<Demo name="Editorial hierarchy & CJK balanced wrapping" />

## Anatomy and states

Use InViewTitle for hero and section display headlines. Under Reduced or Off motion it settles instantly without blur, movement, or masks.

`InViewTitle` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Kinetic display title ported 1:1 from official `AwA.Arc/TextEffects/InViewTitle` (Arc P18 + P20): opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving.
- Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.
- Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.
- Under Reduced or Off motion it settles instantly without blur, movement, or masks.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.
- **ARIA attributes**: `aria-hidden`, `aria-level`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.
- **Responsive**: Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.
- **Performance**: Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.

## API reference

Public properties and callbacks on `InViewTitle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Balance` | `bool` | `false` | Equalizes multi-line wrapping widths (CSS text-wrap: balance). |
| `BlurRadius` | `double` | `8.0` | Starting blur radius in px for the Blur variant. |
| `InView` | `bool` | `true` | Controls visibility trigger; set false to arm hidden and true to reveal. |
| `IsReplayEnabled` | `bool` | `false` | Plays a 180ms conceal fade when leaving view and replays on re-entry. |
| `Level` | `int` | `2` | Heading typography scale (1 = H1, 2 = H2, 3 = H3, 4 = paragraph/compact). |
| `ReplayKey` | `int` | `0` | Increment to restart the reveal sequence cleanly. |
| `SoftBlurRadius` | `double` | `4.0` | Starting blur radius in px for the Tracking variant. |
| `StaggerMs` | `int` | `60` | Base stagger delay between word units in ms (capped to 400ms total). |
| `Text` | `string` | `""` | Title text to reveal (also sets accessible name and sr-only content). |
| `Tracking` | `double` | `-0.025` | Display letter spacing in em. |
| `Variant` | `InViewTitleVariant` | `Blur` | Reveal choreography: Blur, Word, Line, Tracking, or Wipe. |
| `Lines` | `IReadOnlyList<string>?` | `null` | Explicit lines for the Line variant without automatic reflow. |
| `Leading` | `double` | `1.1` | Line height multiple (InViewTitleToken.TitleLeading). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the heading container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays strictly constant across all animation frames). |
| `CurrentProgress` | `double` | `not extracted` | Read-only current progress state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsRevealed` | `bool` | `not extracted` | Read-only is revealed state exposed by the component. |
| `LineCount` | `int` | `not extracted` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `RevealedCount` | `int` | `not extracted` | Read-only revealed count state exposed by the component. |
| `UnitCount` | `int` | `not extracted` | Read-only unit count state exposed by the component. |

## Supporting types

### `InViewTitleVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Word` | `0` | Each word rises 0.9em out of its own clip. |
| `Line` | `1` | Each line (see Lines) rises out of its clip, 80ms apart. |
| `Blur` | `2` | Words sharpen from an 8px blur while lifting 0.2em (default; suits most headings). |
| `Tracking` | `3` | Tight letter spacing opens up while each word clears a soft blur. |
| `Wipe` | `4` | A soft-edged mask uncovers the title from left to right. |

## Related

- [Text shimmer](/arc/text-shimmer): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](/arc/text-reveal): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](/arc/text-morph): Highlights and smoothly transitions changed words using WordDiff.
- [Slot text](/arc/slot-text): Odometer / slot-machine rolling glyph text readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover boost.

## Source

- `src/AwA.Arc.Primitives/TextEffects/InViewTitle.cs`
- NuGet package: `AwAUI.Arc`
