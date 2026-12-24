---
title: "Emoji picker"
summary: "Searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer."
---

<Demo name="Chat composer" />

## When to use

`EmojiPicker` — Searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer.

- Use when you need searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer.
- **Scheduling and reporting ranges**: choose exact dates, fiscal periods, or multi-day windows with presets and draft confirmation.
- **Time and color configuration**: pick meeting times, theme accents, or visual swatch tokens with live preview readouts.
- **Expressive reactions and composers**: insert curated emoji or structured values quickly from a searchable popover.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pro` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<EmojiPicker
    InitialRecent="@recents"
    OnEmojiSelected="info => InsertEmoji(info.Emoji)" />
```

## Examples

### Interactive playground & version gating

Tune MaxEmojiVersion (13.0 through 16.0), SkinTone, MaxRecent, search bar, and preview footer visibility live. Notice how version gating filters both newer emoji (e.g. 🫠 Melting face in 14.0) and newer tone forms (e.g. 🤝 Handshake tones in 14.0).

<Demo name="Interactive playground & version gating" />

### Custom catalog & localized labels

Supply a curated Entries list alongside custom EmojiPickerLabels to tailor the picker for reaction bars, issue trackers, or localized interfaces.

<Demo name="Custom catalog & localized labels" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc Pro emoji picker 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 & version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Arc Pro emoji picker 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 & version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.
- **Semantic roles**: `grid`, `radiogroup`, `tablist`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Arc Pro emoji picker 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 & version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.
- **Performance**: Arc Pro emoji picker 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 & version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## API reference

Public properties and callbacks on `EmojiPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPreviewVisible` | `bool` | `true` | Shows or hides the 40px hover preview footer. |
| `IsSearchVisible` | `bool` | `true` | Shows or hides the search field and skin-tone selector row. |
| `Labels` | `EmojiPickerLabels` | `EmojiPickerLabels.Default` | Customizable labels for search, category titles, skin tones, empty state, and preview hint. |
| `MaxEmojiVersion` | `double` | `15.0` | Excludes emoji and skin-tone variants newer than this Unicode version. |
| `MaxRecent` | `int` | `24` | LRU recent cap; set to 0 to hide the Recently used section. |
| `SearchPlaceholder` | `string` | `"Search emoji..."` | Placeholder text inside the search field. |
| `SearchText` | `string?` | `null` | Optional controlled/initial search query. |
| `SkinTone` | `EmojiSkinTone` | `Default` | Active Fitzpatrick skin tone applied to all tone-supporting emoji including ZWJ/VS16 sequences. |
| `Entries` | `IReadOnlyList<EmojiEntry>?` | `Unicode 16.0 (1,905)` | Custom emoji dataset; defaults to the full official Unicode 16.0 + CLDR English catalog. |
| `InitialRecent` | `IReadOnlyList<string>?` | `null` | Optional initial recently-used emoji list (base or toned glyphs). |
| `OnEmojiSelected` | `Action<EmojiSelectedInfo>?` | `null` | Raised with rich selection metadata (toned emoji, base emoji, name, category, entry). |
| `OnRecentChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when the LRU recent list updates after picking an emoji. |
| `OnSearchTextChanged` | `Action<string>?` | `null` | Raised whenever the search query changes. |
| `OnSelect` | `Action<string, EmojiEntry>?` | `null` | Raised with the tone-adjusted glyph and descriptor when an emoji is picked. |
| `OnSkinToneChanged` | `Action<EmojiSkinTone>?` | `null` | Raised when the user switches skin tone. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCategory` | `EmojiCategory` | `not extracted` | Read-only active category state exposed by the component. |
| `CurrentSkinTone` | `EmojiSkinTone` | `not extracted` | Read-only current skin tone state exposed by the component. |
| `Recent` | `IReadOnlyList<string>` | `not extracted` | Read-only recent state exposed by the component. |
| `RenderedCellCount` | `int` | `not extracted` | Number of emoji cells currently materialized in the viewport DOM window. |
| `RenderedRowCount` | `int` | `not extracted` | Read-only rendered row count state exposed by the component. |
| `TotalEmojiCount` | `int` | `not extracted` | Read-only total emoji count state exposed by the component. |
| `TotalRowCount` | `int` | `not extracted` | Read-only total row count state exposed by the component. |

## Supporting types

### `EmojiCategory` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Recent` | `0` | The emoji picked most recently. |
| `Smileys` | `1` |  |
| `People` | `2` |  |
| `Nature` | `3` |  |
| `Food` | `4` |  |
| `Travel` | `5` |  |
| `Activities` | `6` |  |
| `Objects` | `7` |  |
| `Symbols` | `8` |  |
| `Flags` | `9` |  |
| `Gestures` | `10` | Backward-compatible category preserved for custom EmojiEntry catalogs. |

### `EmojiEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Glyph` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Category` | `EmojiCategory` | `—` | Display title of each category section. |
| `Keywords` | `string` | `—` | Text data supplied by the consuming application. |
| `SupportsSkinTone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `EmojiPickerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Search` | `string` | `—` | The search field's placeholder and accessible label. |
| `SearchResults` | `string` | `—` | The title of the search results section. |
| `NoResults` | `string` | `—` | Empty state text when no emoji match the query. |
| `ResultCount` | `Func<int, string>` | `—` | Match count announcement for screen readers, e.g. "12 emoji found". |
| `Categories` | `string` | `—` | Accessible name of the category strip. |
| `Grid` | `string` | `—` | Accessible name of the emoji grid. |
| `Category` | `Func<EmojiCategory, string>` | `—` | Display title of each category section. |
| `SkinTone` | `string` | `—` | Accessible label for the skin tone button. |
| `Tone` | `Func<EmojiSkinTone, string>` | `—` | Display name of each Fitzpatrick skin tone. |
| `PreviewHint` | `string` | `—` | Preview footer hint when no emoji is active. |
| `Position` | `Func<int, int, string>` | `—` | Position text for screen readers, e.g. "3 of 168". |

### `EmojiSelectedInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | Text data supplied by the consuming application. |
| `BaseEmoji` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Category` | `EmojiCategory` | `—` | Display title of each category section. |
| `Entry` | `EmojiEntry` | `—` | Structured data supplied by the consuming application. |

### `EmojiSkinTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | The default (yellow) form. |
| `Light` | `1` |  |
| `MediumLight` | `2` |  |
| `Medium` | `3` |  |
| `MediumDark` | `4` |  |
| `Dark` | `5` |  |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Source

- `src/AwA.Arc.Pro/Pickers/EmojiPicker.cs`
- NuGet package: `AwAUI.Arc.Pro`
