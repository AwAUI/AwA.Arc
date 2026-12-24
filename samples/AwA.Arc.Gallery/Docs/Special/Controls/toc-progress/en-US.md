---
title: "ToC progress"
summary: "A scroll-linked table of contents whose stepped S-bend rail traces each heading level, fills in as you read, marks the active section, and rolls minutes left beside the title."
---

<Demo name="TocProgress" />

## When to use

`TocProgress` sits beside a long article, technical guide, or policy page and tracks the reader's progress section by section. A 1.5 px rail runs down the heading list and steps sideways into each heading depth (levels 1–3) with a 14 px cubic S-bend. The read portion fills in with a 2 px accent stroke led by a 7 px marker with a 2 px clear gap: reaching a heading highlights it as active, dims already-read rows as secondary, and keeps upcoming rows muted. Rolling minutes left (ending on `"Finished"` with a green checkmark) or read percentage sit beside the title, and choosing any heading smoothly glides the article there while the rail traces every section along the way.

- **Documentation, API guides, and release notes**: readers jump directly between sections and see where they stand at a glance.
- **Engineering write-ups and long-form posts**: showing estimated minutes remaining helps readers gauge commitment.
- **Articles inside a dedicated scroll container**: help panels, reader drawers, or modal documentation views.

## When not to use

- **Short pages with fewer than four headings**: a plain list of anchor links is clearer and lighter.
- **Mutually exclusive views rather than sections of one document**: use [Tabs](/arc/tabs).
- **Ordered sequential steps that the user must complete**: use [Stepper](/arc/stepper).
- **An overall progress readout without section navigation**: use [Progress](/arc/progress).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Connect `Target` to your article's `ScrollController` and mark headings inside the scrollable content with `data-arc-toc-heading` (and optional `data-arc-toc-level="2"` or `"3"`), or pass explicit `Entries`.

```xml
@using AwA.Arc.Special

<div class="grid gap-4" style="grid-template-columns: 1fr 224px; height: 400px;">
    <div ScrollController="@articleScroll" class="overflow-y-auto">
        <div class="flex flex-col gap-3">
            <text data-arc-toc-heading="Install" class="text-lg font-semibold">Install</text>
            <text class="text-secondary">Add the AwAUI.Arc.Special package to your project.</text>
            <text data-arc-toc-heading="Options" data-arc-toc-level="2" class="text-base font-medium">Options</text>
            <text class="text-secondary">Every option comes with a sensible default.</text>
        </div>
    </div>
    <TocProgress Target="@articleScroll"
                 ReadingOffset="28"
                 ReadingTime="5" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var articleScroll = new ScrollController();

var article = new Div
{
    ScrollController = articleScroll,
    Class = "flex-1 overflow-y-auto",
    Children =
    [
        TocProgress.Heading(new Text("Install") { Class = "text-lg font-semibold" }, "Install", level: 1),
        new Text("Add the package to your project."),
        TocProgress.Heading(new Text("Options") { Class = "text-base font-medium" }, "Options", level: 2),
        new Text("Every option has a sensible default."),
    ],
};

var toc = new TocProgress
{
    Target = articleScroll,
    ReadingOffset = 28,
    ReadingTime = 5,
    OnActiveIndexChanged = e => logger.Info($"Active section: {e.Entry?.Title}"),
};
```

### Reading line, pinning, and compact mode

A heading counts as reached when it crosses the reading line. Set `ReadingOffset` to the height of any sticky header plus breathing room (16–32 px) so clicked headings scroll precisely to that line. Leaving `ReadingOffset` as `double.NaN` places the reading line at `ActivationRatio` (25% of viewport height) and stops clicked headings `ScrollMargin` (16 px) below the top. Near the bottom of the article, the reading line eases down toward the viewport bottom so short trailing sections still activate when the scroll container bottoms out.

When `ReadingTime` is `double.NaN`, `TocProgress` counts words inside `Target.Element` at 230 words per minute (or defaults to 5 min in standalone mode). Set `ShowsTimeLeft="false"` to display `ShowsPercent` (`"42%"`) instead, or pass `Entries` directly when TOC labels should differ from the article headings.

`DisplayMode="TocProgressDisplayMode.Auto"` (default) shows the full stepped list on wide viewports and collapses into a 40 px compact pill button with a 20 px progress ring and current section title below 640 px (`Compact` opens the full list in an anchored popup; `List` always keeps the inline rail).

## Anatomy and states

1. **Header**: 13 px medium `Title` (`"On this page"`) alongside 12 px muted tabular figures for remaining minutes (`"4 min left"`, `"Finished"` with a green checkmark) or read percentage.
2. **Stepped S-bend rail**: 1.5 px track with one lane per heading level (12 px spacing) connected by 14 px cubic S-bends whenever level changes; the filled segment renders at 2 px in accent color with a 7 px marker and 2 px clear gap at its tip.
3. **Section rows**: 13 px titles with 4 px padding indented by 22 px at level 1 plus 12 px per deeper level; upcoming rows stay muted, read rows turn secondary, and the active row renders in full foreground contrast.

### Content guidelines

Stick to two heading levels for most documents and at most three—alternating levels on every consecutive row causes frequent zigzags. Keep titles concise so multi-line wrapping stays compact, and pass an explicit `ReadingTime` when your article includes heavy code blocks that skew automatic word counts.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Reading position spring**: tracks continuous section index + intra-section fraction along a critically damped spring (~100 ms halfway, ~0.4 s settle) so discrete wheel notches glide smoothly without overshooting past the active section.
- **Scroll-to-section glide**: selecting a heading glides `Target` on `ArcMotionPresets.Smooth` while tracing every intermediate section along the rail; any user wheel or scrollbar input interrupts and takes over immediately.
- **Row & readout transitions**: row text colors crossfade over 240 ms, and minutes left roll vertically over 8 px with a short blur into `"Finished"`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring tracking, scroll gliding, and rolling countdowns; **Reduced** tracks scroll directly, jumps on heading click, and crossfades header readouts; **Off** updates immediately.

## Accessibility and keyboard

- Renders as a navigation landmark named by `Title` (`"On this page"`), with each section row exposing `aria-current` when active and descriptive read/current status labels alongside visual contrast differences.
- Decorative rail lines, markers, and progress rings are hidden from assistive technology; minutes left is static text that does not spam live regions on every tick.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through section heading links (or compact pill button) |
| `ArrowUp` / `ArrowDown` | Moves focus to the previous or next heading row |
| `Home` / `End` | Jumps focus to the first or last heading row |
| `Enter` / `Space` | Scrolls the target article to the focused heading (or opens/closes the compact popup) |
| `Escape` | Closes the compact popup and restores focus to its pill button |

## API reference

Public properties and callbacks on `TocProgress`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActivationRatio` | `double` | `0.25` | Viewport-height fraction from the top where the reading line sits (`0..1`), used when `ReadingOffset` is `NaN`. |
| `ActiveIndex` | `int?` | `null` | Optional controlled active section index (standalone mode when `Target` is `null`). |
| `DisplayMode` | `TocProgressDisplayMode` | `TocProgressDisplayMode.Auto` | Presentation mode: `Auto` (640 px breakpoint), `List` / `Sidebar`, or `Compact`. |
| `Labels` | `TocProgressLabels` | `TocProgressLabels` | Localized labels and accessible strings. |
| `Progress` | `double?` | `null` | Optional controlled overall progress (`0..1`) in standalone mode. |
| `ReadingOffset` | `double` | `NaN` | Pixel offset below the viewport top for the reading line (`NaN` uses `ActivationRatio`). |
| `ReadingTime` | `double` | `NaN` | Total reading time in minutes; `NaN` estimates at 230 wpm from `Target.Element` (or 5 min standalone). |
| `ScrollMargin` | `double` | `16` | Margin left above a heading when jumping to it while `ReadingOffset` is `NaN`. |
| `ShowsPercent` | `bool` | `true` | Shows read percentage beside the title when `ShowsTimeLeft` is `false`. |
| `ShowsTimeLeft` | `bool` | `true` | Shows rolling minutes remaining beside the title (ending on `"Finished"`). |
| `Target` | `ScrollController?` | `null` | Scrolled article's `ScrollController` tracked and scrolled by the TOC. |
| `Title` | `string` | `"On this page"` | Heading above the list and accessible name of the navigation landmark. |
| `Entries` | `IReadOnlyList<TocProgressEntry>?` | `null` | Explicit sections in order; `null` auto-discovers headings marked via `TocProgress.Heading(...)`. |
| `OnActiveChanged` | `Action<int, TocProgressEntry>?` | `null` | Callback fired with index and entry when the active section changes. |
| `OnActiveIndexChanged` | `Action<TocProgressActiveChangedArgs>?` | `null` | Full active section change callback carrying old index, new index, and nullable entry. |
| `OnReady` | `Action<TocProgress>?` | `null` | Invoked once mounted for calling `ScrollTo(index)`, `Refresh()`, `ToggleCompactPopup()`, or `CloseCompactPopup()`. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveIndex` | `int` | `read-only` | Currently active section index (`-1` before the first section). |
| `CurrentProgress` | `double` | `read-only` | Overall scroll/reading progress (`0..1`). |
| `CurrentReading` | `double` | `read-only` | Continuous reading position along the stepped rail (index + fraction). |
| `DisplayedHeaderText` | `string` | `read-only` | Current header readout (`"4 min left"`, `"Finished"`, `"42%"`). |
| `IsCompact` | `bool` | `read-only` | `true` when rendering the compact pill trigger instead of the inline list. |
| `IsFinished` | `bool` | `read-only` | `true` when the article has reached the finished state. |
| `IsPopupOpen` | `bool` | `read-only` | `true` when the compact mode popup is open. |
| `LineLength` | `double` | `read-only` | Flattened arc length of the stepped rail in logical pixels. |
| `MarkerDistance` | `double` | `read-only` | Arc-length distance along the rail to the current marker. |
| `MarkerPoint` | `Point` | `read-only` | Current 2D marker coordinates in list space. |
| `Sections` | `IReadOnlyList<TocProgressEntry>` | `read-only` | Effective resolved list of tracked sections. |
| `TotalMinutes` | `double` | `read-only` | Effective total reading time in minutes (`ReadingTime` or word-count estimate). |

## Supporting types

### `TocProgressActiveChangedArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Previously active section index (`-1` if none). |
| `NewIndex` | `int` | `—` | Newly active section index (`-1` if before the first heading). |
| `Entry` | `TocProgressEntry?` | `null` | Active `TocProgressEntry`, or `null` when `NewIndex < 0`. |

### `TocProgressDisplayMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Shows the full stepped list on wide viewports and switches to the compact pill below 640 px. |
| `List` | `1` | Always renders the full inline list with its stepped S-bend rail. |
| `Compact` | `2` | Always renders a compact pill button with a 20 px progress ring that opens the list in a popup. |
| `Sidebar` | `1` | Backwards-compatible alias for `List`. |

### `TocProgressEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the heading entry. |
| `Title` | `string` | `—` | Section heading text displayed in the table of contents. |
| `Level` | `int` | `1` | Heading depth (`1`–`3`) controlling rail lane indentation. |
| `Position` | `double` | `0.0` | Normalized scroll position (`0..1`) used in standalone mode without `Target`. |
| `Target` | `Ref<Element>?` | `null` | Optional `Ref<Element>` pointing to the heading element inside `Target`. |
| `TargetId` | `string?` | `null` | Optional element `id` of the heading inside `Target`. |
| `ClampedLevel` | `int` | `computed` | Heading depth clamped to the valid `1..3` range. |

### `TocProgressLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"On this page"` | Default list heading and navigation landmark accessible name. |
| `Percent` | `Func<int, string>` | `"{0}%"` | Formatter for read percentage when `ShowsTimeLeft` is `false`. |
| `Current` | `string` | `"current section"` | Accessible status label for the active section row. |
| `Read` | `string` | `"read"` | Accessible status label for already-read section rows. |
| `CompactName` | `Func<string?, int, string>` | `"Contents, {0}, {1}% read"` | Compact button accessible name format. |
| `CompactIdle` | `string` | `"Contents"` | Compact button label before reaching the first section. |
| `TimeLeft` | `Func<int, string>` | `"{0} min left"` | Formatter for rolling remaining minutes beside the title. |
| `Finished` | `string` | `"Finished"` | Label shown beside the green checkmark once the article is completed. |

## Related

- [Progress](/arc/progress): Plain linear progress bar without heading navigation.
- [Stepper](/arc/stepper): Ordered step indicator for multi-step workflows.
- [Scroll area](/arc/scroll-area): Custom scrollbar container for long-form articles.
- [Tabs](/arc/tabs): Peer view switcher rather than intra-document navigation.

## Source

- `src/AwA.Arc.Special.Surfaces/Navigation/TocProgress.cs`
- NuGet package: `AwAUI.Arc.Special`
