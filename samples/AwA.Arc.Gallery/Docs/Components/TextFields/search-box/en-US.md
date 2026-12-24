---
title: "Search box"
summary: "Search input paired with a non-focus-stealing anchored popup surface for custom grouped results, filters, and previews."
---

<Demo name="Playground" />

## When to use

`SearchBox` pairs a `FieldFrame`-styled search input with an anchored `Popover` surface (`PopupContent`) that never steals keyboard focus while typing. Use it whenever search requires full control over the dropdown UI—such as tabbed result views, grouped workspace previews, inline filter chips, or custom empty states—while letting the user continue typing seamlessly.

- **Workspace and multi-entity search**: render tabs, recent searches, and categorized results inside `PopupContent` while keeping focus anchored in the input.
- **Auto-opening search drawers**: enable `OpenOnFocus="true"` or `OpenOnInput="true"` so the anchored panel appears the moment the user focuses or types a query.
- **Two-step Escape dismissal**: rely on `CloseOnEscape="true"` (default) so the first `Escape` closes the popup without wiping out the user's query, and a second `Escape` clears the text.

## When not to use

- **Filtering an already visible table, list, or grid in place**: use [Search field](/arc/search-field), which does not wrap results in a floating popup.
- **Compact toolbar icon that expands into a built-in ranked list**: use [Expanding search](/arc/expanding-search), which provides built-in `Items`, `Suggestions`, and four-tier ranking out of the box.
- **Picking and storing a form field value**: use [Combobox](/arc/combobox) or [Select](/arc/select).
- **Generic non-search anchored popups**: use [Popover](/arc/popover).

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

<SearchBox Value="@_query.Value"
           ValueChanged="v => _query.Value = v"
           OpenOnFocus="true"
           OpenOnInput="true"
           Placeholder="Search files, commands or people..."
           ShortcutHint="⌘K"
           OnSubmit="RunSearch">
    <PopupContent>
        <div class="flex flex-col gap-2">
            <span class="text-xs font-medium text-muted">Matching results</span>
            <span class="text-sm text-foreground">Query: @_query.Value</span>
        </div>
    </PopupContent>
</SearchBox>

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var query = new State<string>("");

new SearchBox
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    Placeholder = "Search files, commands or people...",
    ShortcutHint = "⌘K",
    OpenOnFocus = true,
    OpenOnInput = true,
    PopupContent = new Div
    {
        Class = "flex flex-col gap-2",
        Children =
        [
            new Text("Matching results") { Class = "text-xs font-medium text-muted" },
        ],
    },
};
```

### Sizes & disabled state

Match toolbar density with `ControlSize.Small` (36 px), `ControlSize.Medium` (44 px, default), or `ControlSize.Large` (50 px), or set `Disabled="true"` to prevent text entry and automatically close any open popup.

<Demo name="Sizes & disabled state" />

## Anatomy and states

### Anatomy

1. **Anchor `FieldFrame`** (`data-slot="arc-search-box"`): renders the leading 16 px `Search` icon, the inner `<input type="search">` (`data-slot="arc-search-box-input"`), and a trailing slot showing either a `Clear search` icon button (`data-slot="arc-search-box-clear"`) when non-empty and enabled, or a `Kbd` badge when `ShortcutHint` is set and the query is empty.
2. **Focus-preserving `Popover`** (`data-slot="arc-search-box-popup"`): anchored `6 px` below the frame (`Side.Bottom`, `Align = Start`, `min-w-[max(16rem,var(--aw-popper-anchor-width,0px))]`, `rounded-[20px]`, `shadow-floating`), preventing `OnOpenAutoFocus`, `OnCloseAutoFocus`, and outside-pointer dismissal when clicking inside the anchor frame.

### Interaction states

- **Controlled / uncontrolled query** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged`, or `DefaultValue` for internal state.
- **Controlled / uncontrolled popup** (`Open` vs. `DefaultOpen`): bind `Open` + `OpenChanged`, or enable `OpenOnFocus` / `OpenOnInput` with `DefaultOpen`.
- **Disabled** (`Disabled`): automatically closes the popup if open, hides the clear button, and dims the `FieldFrame`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- The anchored popup animates in and out via `animate-arc-menu-in` and `animate-arc-menu-out` anchored to `--aw-popper-transform-origin`.
- Honors `ArcThemeManager.MotionLevel` for popover transitions while keeping input focus and typing latency zero-overhead.

## Accessibility and keyboard

- The inner `<input>` exposes `role="combobox"`, `aria-expanded="true"` / `"false"`, and `aria-haspopup="dialog"`.
- Clicking the trailing `Clear search` button (`aria-label="Clear search"`) clears the value and returns focus straight back to the search input.
- Opening or closing the popup prevents auto-focus stealing so screen-reader and keyboard users remain inside the search box.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` (popup open, `CloseOnEscape = true`) | Closes the anchored popup without clearing `Value`. |
| `Escape` (popup closed or `CloseOnEscape = false`) | Clears non-empty query text. |
| `ArrowDown` (popup closed, `PopupContent` set) | Opens the anchored popup surface. |
| `Enter` | Invokes `OnSubmit` with the current query string. |

## API reference

Public properties and callbacks on `SearchBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseOnEscape` | `bool` | `true` | When `true`, first `Escape` closes the popup without clearing text; second `Escape` clears text. |
| `DefaultOpen` | `bool` | `false` | Initial popup open state when uncontrolled. |
| `DefaultValue` | `string` | `""` | Initial query text when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables input, hides clear button, and closes any open popup. |
| `Open` | `bool?` | `null` | Controlled popup open state. |
| `OpenOnFocus` | `bool` | `false` | Automatically opens the popup when focusing or clicking the search input. |
| `OpenOnInput` | `bool` | `false` | Automatically opens the popup when typing non-empty text. |
| `Placeholder` | `string?` | `"Search..."` | Hint text shown inside the empty search input. |
| `PopupClass` | `string?` | `null` | Optional Tailwind classes merged onto the popup surface. |
| `ShortcutHint` | `string?` | `null` | Optional trailing `Kbd` shortcut badge shown while query is empty (e.g., `"⌘K"`). |
| `Size` | `ControlSize` | `Medium` | Control height preset (`Small`, `Medium`, or `Large`). |
| `Value` | `string?` | `null` | Controlled query text. |
| `PopupContent` | `Node?` | `null` | Custom content rendered inside the anchored popup surface. |
| `OnSubmit` | `Action<string>?` | `null` | Callback invoked when pressing `Enter` in the input. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when popup open state changes. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked whenever the query text updates or clears. |
| `Class` | `string?` | `null` | Additional classes merged onto the outer `FieldFrame`. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the outer `FieldFrame` element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Default 44 px height (`--arc-control-md`) for standard search headers. |
| `Large` | `2` | Prominent 50 px height (`--arc-control-lg`) for primary page search bars. |

## Related

- [Search field](/arc/search-field): In-place search input without an anchored popup.
- [Expanding search](/arc/expanding-search): Compact circular icon button that morphs into a ranked, grouped search field.
- [Popover](/arc/popover): General-purpose anchored overlay primitive.
- [Combobox](/arc/combobox): Searchable form dropdown that binds to a selected option.

## Source

- `src/AwA.Arc.Primitives/TextFields/SearchBox.cs`
- NuGet package: `AwAUI.Arc`
