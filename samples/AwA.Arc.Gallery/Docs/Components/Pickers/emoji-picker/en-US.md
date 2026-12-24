---
title: "Emoji picker"
summary: "Searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents, and live preview footer."
---

<Demo name="Chat composer" />

## When to use

`EmojiPicker` is a `352px` raised panel for searching and selecting emoji from the full Unicode 16.0 + CLDR English catalog (`1,905` emoji across `9` groups) or a custom curated list. A top search field filters via an instant inverted index, a Fitzpatrick skin-tone selector adjusts people and hand glyphs across ZWJ/VS16 sequences, a category strip jumps through sections with a gliding spring indicator, and a virtualized `288px` grid renders only visible rows plus 2 overscan rows while an isolated `40px` footer previews the hovered or keyboard-focused emoji.

- **Chat composers and comment threads**: embed `EmojiPicker` inside a [Popover](/arc/popover) beside a message bar so users can insert reactions or replies without leaving the thread.
- **Channel icons, tags, and workspace badges**: let users assign an expressive symbol to a folder, project, or saved view while persisting their LRU `Recent` picks via `OnRecentChanged`.
- **Curated reaction palettes or localized apps**: pass a custom `Entries` list and localized `EmojiPickerLabels` to restrict choices to approved reactions or match the interface language.

## When not to use

- **A fixed handful of 3–6 quick reactions**: render inline reaction buttons directly rather than opening a full searchable catalog.
- **Consistent UI iconography across platforms**: emoji glyphs depend on the operating system's emoji font and look different across macOS, Windows, and Linux; use Arc vector icons when visual consistency matters.
- **Inline `@` mentions or structured text tokens**: use [Mention input](/arc/mention-input) or [Token text editor](/arc/token-text-editor) when tokens live inside editable prose.
- **A small fixed choice among themed options**: use [Segmented control](/arc/segmented-control) when users pick between a few predefined modes.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<EmojiPicker InitialRecent="@_recents"
             SkinTone="@_tone.Value"
             OnSkinToneChanged="@(t => _tone.Value = t)"
             OnEmojiSelected="@(info => InsertEmoji(info.Emoji))" />

@code {
    readonly string[] _recents = ["🚀", "✨", "👍", "🔥", "🎉", "✅"];
    readonly State<EmojiSkinTone> _tone = new(EmojiSkinTone.Default);
}
```

### C# usage

```csharp
using AwA.Arc.Pro;

var picker = new EmojiPicker
{
    InitialRecent = ["🚀", "✨", "👍", "🔥", "🎉", "✅"],
    MaxEmojiVersion = 15.0,
    MaxRecent = 24,
    OnEmojiSelected = info => composerText += info.Emoji,
    OnRecentChanged = recents => SaveRecentEmoji(recents),
};
```

### Anatomy

1. **Search bar & skin-tone trigger** (`IsSearchVisible = true`): an inverted-index search input (`data-slot="arc-emoji-search"`) with an inline clear button when non-empty, paired with a `32px` hand trigger (`data-slot="arc-emoji-tone-trigger"`) that expands a 6-tone Fitzpatrick `radiogroup` strip (`Default`, `Light`, `MediumLight`, `Medium`, `MediumDark`, `Dark`).
2. **Category tab strip** (`data-slot="arc-emoji-tabs"`): one icon tab per active section (`Recent`, `Smileys`, `People`, `Nature`, `Food`, `Travel`, `Activities`, `Objects`, `Symbols`, `Flags`) with a spring-animated `2px` accent indicator bar (`data-slot="arc-emoji-tab-indicator"`). While searching, the strip dims to `50%` opacity.
3. **Virtualized emoji grid & pinned header** (`data-slot="arc-emoji-grid-host"`): a `288px`-tall scrollable `9`-column × `36px`-cell viewport (`EmojiVirtualGrid`) paired with a sticky pinned section header (`EmojiPinnedHeader`) that smoothly pushes off as the next section arrives.
4. **Hover & focus preview footer** (`IsPreviewVisible = true`, `data-slot="arc-emoji-preview"`): an isolated `40px` footer showing the enlarged `24px` glyph, `DisplayName`, shortcode, and active skin tone or keywords—or `Labels.PreviewHint` when idle.

### Version gating and skin tones

Emoji data follows Unicode 16.0, while rendered glyphs rely on the host platform's emoji font. `MaxEmojiVersion` defaults to `15.0` so emoji and tone combinations introduced in newer Unicode releases (such as Unicode 16.0 additions, or Unicode 14.0 handshake tone sequences when lowering to `13.0`) are filtered out automatically where fonts may lack support. Raise `MaxEmojiVersion` to `16.0` when targeting up-to-date platforms.

`SkinTone` applies across all tone-capable emoji—including complex ZWJ and VS16 sequences—and fires `OnSkinToneChanged` when switched from the tone strip.

### Recently used & LRU tracking

Every selection prepends the base emoji to the internal LRU list (up to `MaxRecent`, `24` by default) and raises `OnRecentChanged`. Pass `InitialRecent` to hydrate saved user recents on mount, or set `MaxRecent = 0` to hide the `Recently used` section.

### Programmatic helpers

- **`FocusSearch()`**: focuses the search input (or the scrollable grid if `IsSearchVisible` is `false`).
- **`ScrollToCategory(EmojiCategory)`**: clears any active search query, activates the target tab, and scrolls the grid smoothly to that section.
- **`EmojiPicker.SearchCatalog(query, maxEmojiVersion)`** & **`EmojiPicker.ApplySkinTone(glyph, tone, maxEmojiVersion)`**: static helpers exposing the built-in inverted index and tone composer outside the component UI.

## Examples

### Interactive playground & version gating

Tune `MaxEmojiVersion` (`13.0` through `16.0`), `SkinTone`, `MaxRecent`, search bar, and preview footer visibility live. Notice how version gating filters both newer emoji (e.g. `🫠` Melting face in `14.0`) and newer tone forms (e.g. `🤝` Handshake tones in `14.0`).

<Demo name="Interactive playground & version gating" />

### Custom catalog & localized labels

Supply a curated `Entries` list alongside custom `EmojiPickerLabels` to tailor the picker for reaction bars, issue trackers, or localized interfaces.

<Demo name="Custom catalog & localized labels" />

### Best practices

- **Seed `InitialRecent` from user preferences**: persisting `OnRecentChanged` gives frequent communicators immediate one-click access to their top reactions.
- **Avoid rebuilding on hover**: `EmojiPreviewFooter`, `EmojiCategoryTabsView`, `EmojiPinnedHeader`, and `EmojiVirtualGrid` subscribe to isolated revision ticks so hovering cells or scrolling never rebuilds the outer `EmojiPicker`.
- **Replace `Labels` as a whole object**: when localizing, supply a complete `EmojiPickerLabels` instance (or rely on `ArcLocalization` catalogs) so search placeholders, category titles, skin tone names, and screen-reader announcements stay in the same language.

## Motion

- **Category scroll & tab bar**: clicking a category tab scrolls the grid via `EmojiSpringDriver` (`ArcSpring.Smooth`) and glides the `2px` bottom indicator bar with `ArcSpring.Snappy`; mouse wheel scrolling stops programmatic springs immediately.
- **Skin-tone strip reveal**: expanding the 6-tone selector animates opacity, vertical offset, and scale via `ArcSpring.Snappy`.
- **Motion levels**: honors `ArcThemeManager.MotionLevel` (`Full` plays springs; `Reduced` and `Off` jump scroll position and indicator transforms immediately).

## Accessibility and keyboard

- **Semantic roles**: the category strip exposes `role="tablist"` (`aria-label = Labels.Categories`), the skin-tone strip exposes `role="radiogroup"` with `aria-pressed` tone buttons, and the virtualized grid viewport exposes `role="grid"` (`aria-label = Labels.Grid`) with accessible `aria-label` names on every cell.
- **Read-only telemetry**: `TotalEmojiCount`, `TotalRowCount`, `RenderedRowCount`, and `RenderedCellCount` expose live catalog and virtualization window metrics.

| Key | Where | Action |
| --- | --- | --- |
| `ArrowDown` | Search input | Moves focus into the grid and highlights the first cell if none is active. |
| `Enter` | Search input | Picks the active matching emoji when a search query is entered. |
| `Escape` | Search input / Grid | Closes the skin-tone strip if open, or clears the active search query. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Grid | Moves the active selection across emoji cells and section boundaries. |
| `Home` / `End` | Grid | Jumps to the first or last emoji in the current row (`Ctrl` / `Cmd` jumps to the first or last emoji overall). |
| `PageUp` / `PageDown` | Grid | Scrolls and moves selection by one viewport height of rows. |
| `Enter` / `Space` | Grid | Picks the active emoji and updates recents. |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | Category tabs / Tone strip | Moves between category tabs (jumping the grid) or skin tones (`Enter`/`Space` confirms, `Escape` closes). |

## Responsive and performance notes

- **Virtualized grid**: only visible rows inside the `288px` viewport plus `2` overscan rows are materialized in the DOM at any time (`RenderedRowCount` / `RenderedCellCount`), keeping all `1,905` Unicode 16.0 emoji scrolling smoothly with minimal DOM nodes.
- **Isolated sub-components**: scroll virtualization, sticky header push-off transforms, tab indicator gliding, and hover preview updates bypass full-panel rebuilds.

## API reference

Public properties, callbacks, and read-only telemetry on `EmojiPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Entries` | `IReadOnlyList<EmojiEntry>?` | `Unicode 16.0 (1,905)` | Custom emoji dataset; defaults to the built-in Unicode 16.0 + CLDR English catalog. |
| `SkinTone` | `EmojiSkinTone` | `EmojiSkinTone.Default` | Active Fitzpatrick skin tone applied to all tone-supporting emoji including ZWJ/VS16 sequences. |
| `OnSkinToneChanged` | `Action<EmojiSkinTone>?` | `null` | Raised when the user switches skin tone. |
| `MaxEmojiVersion` | `double` | `15.0` | Excludes emoji and skin-tone variants newer than this Unicode version. |
| `MaxRecent` | `int` | `24` | LRU recent cap; set to `0` to hide the Recently used section. |
| `InitialRecent` | `IReadOnlyList<string>?` | `null` | Optional initial recently-used emoji list (base or toned glyphs, newest first). |
| `OnRecentChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when the LRU recent list updates after picking an emoji. |
| `SearchText` | `string?` | `null` | Optional controlled/initial search query. |
| `OnSearchTextChanged` | `Action<string>?` | `null` | Raised whenever the search query changes. |
| `SearchPlaceholder` | `string` | `"Search emoji..."` | Placeholder text inside the search field. |
| `IsSearchVisible` | `bool` | `true` | Shows or hides the search field and skin-tone selector row. |
| `IsPreviewVisible` | `bool` | `true` | Shows or hides the `40px` hover preview footer. |
| `Labels` | `EmojiPickerLabels` | `EmojiPickerLabels.Default` | Customizable labels for search, category titles, skin tones, empty state, and preview hint. |
| `OnSelect` | `Action<string, EmojiEntry>?` | `null` | Raised with the tone-adjusted glyph and descriptor when an emoji is picked. |
| `OnEmojiSelected` | `Action<EmojiSelectedInfo>?` | `null` | Raised with rich selection metadata (`Emoji`, `BaseEmoji`, `Name`, `Category`, `Entry`). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer `352px` panel. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched HTML/ARIA attributes forwarded to the rendered root element. |
| `ActiveCategory` | `EmojiCategory` | Read-only | Currently active category tab. |
| `CurrentSkinTone` | `EmojiSkinTone` | Read-only | Currently active Fitzpatrick skin tone. |
| `Recent` | `IReadOnlyList<string>` | Read-only | Current LRU recently-used base glyphs (newest first). |
| `TotalEmojiCount` | `int` | Read-only | Total emoji currently indexed across all active sections. |
| `TotalRowCount` | `int` | Read-only | Total virtual rows (headers + 9-column emoji rows) in the current layout. |
| `RenderedRowCount` | `int` | Read-only | Number of virtual rows currently materialized in the viewport DOM window. |
| `RenderedCellCount` | `int` | Read-only | Number of emoji cells currently materialized in the viewport DOM window. |

## Supporting types

### `EmojiCategory` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Recent` | `0` | Recently picked emoji (LRU order). |
| `Smileys` | `1` | Smileys and emotion group. |
| `People` | `2` | People and body group (including skin-tone-capable gestures). |
| `Nature` | `3` | Animals and nature group. |
| `Food` | `4` | Food and drink group. |
| `Travel` | `5` | Travel and places group. |
| `Activities` | `6` | Activities and sports group. |
| `Objects` | `7` | Objects and tools group. |
| `Symbols` | `8` | Symbols, arrows, and geometric icons group. |
| `Flags` | `9` | Country and regional flags group. |
| `Gestures` | `10` | Backward-compatible category preserved for custom `EmojiEntry` catalogs. |

### `EmojiEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Glyph` | `string` | `—` | Base emoji glyph string (before skin-tone composition). |
| `Name` | `string` | `—` | Primary searchable CLDR name for the emoji. |
| `Category` | `EmojiCategory` | `—` | Section category used to group the emoji in the grid. |
| `Keywords` | `string` | `""` | Space-separated search keywords indexed alongside `Name`. |
| `SupportsSkinTone` | `bool` | `false` | Whether Fitzpatrick skin-tone modifiers apply to this entry. |

### `EmojiPickerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Search` | `string` | `"Search emoji"` | Search field accessible label and fallback placeholder. |
| `SearchResults` | `string` | `"Search results"` | Section heading shown when a search query is active. |
| `NoResults` | `string` | `"No emoji found"` | Empty state text when no emoji match the search query. |
| `ResultCount` | `Func<int, string>` | `"N emoji found"` | Screen-reader announcement formatting the number of search hits. |
| `Categories` | `string` | `"Emoji categories"` | Accessible name (`aria-label`) of the category `tablist`. |
| `Grid` | `string` | `"Emoji"` | Accessible name (`aria-label`) of the virtualized emoji grid. |
| `Category` | `Func<EmojiCategory, string>` | English group names | Display title resolver for each `EmojiCategory` section. |
| `SkinTone` | `string` | `"Skin tone"` | Accessible label prefix for the skin-tone selector button and `radiogroup`. |
| `Tone` | `Func<EmojiSkinTone, string>` | English tone names | Display name resolver for each `EmojiSkinTone` option. |
| `PreviewHint` | `string` | `"Pick an emoji"` | Footer hint shown when no emoji is hovered or keyboard-active. |
| `Position` | `Func<int, int, string>` | `"{0} of {1}"` | Position announcement formatter for assistive technologies. |

### `EmojiSelectedInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | Final selected glyph with active `SkinTone` applied. |
| `BaseEmoji` | `string` | `—` | Base untoned glyph stored in LRU `Recent` history. |
| `Name` | `string` | `—` | Human-readable CLDR name of the picked emoji. |
| `Category` | `EmojiCategory` | `—` | Category of the picked emoji. |
| `Entry` | `EmojiEntry` | `—` | Full underlying `EmojiEntry` descriptor. |

### `EmojiSkinTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Default untoned yellow form. |
| `Light` | `1` | Fitzpatrick Type 1–2 light skin tone (`🏻`). |
| `MediumLight` | `2` | Fitzpatrick Type 3 medium-light skin tone (`🏼`). |
| `Medium` | `3` | Fitzpatrick Type 4 medium skin tone (`🏽`). |
| `MediumDark` | `4` | Fitzpatrick Type 5 medium-dark skin tone (`🏾`). |
| `Dark` | `5` | Fitzpatrick Type 6 dark skin tone (`🏿`). |

## Related

- [Popover](/arc/popover): Anchored floating container for opening `EmojiPicker` from a composer icon button.
- [Mention input](/arc/mention-input): Text input supporting `@` trigger popups and inline mention tokens.
- [Token text editor](/arc/token-text-editor): Rich token editor for composing inline chips alongside text.
- [Segmented control](/arc/segmented-control): Pill switcher for a small fixed set of named choices.
- [Calendar](/arc/calendar): Interactive month grid with month navigation and accent selection.

## Source

- `src/AwA.Arc.Pro/Pickers/EmojiPicker.cs`
- NuGet package: `AwAUI.Arc.Pro`
