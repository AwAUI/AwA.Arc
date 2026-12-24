---
title: "Pagination"
summary: "Page navigation control with previous/next buttons, smart ellipsis collapsing, and a gliding active-page accent pill."
---

<Demo name="Default" />

## When to use

`Pagination` lets users step through a collection loaded one page at a time—such as invoice lists in a billing console, order tables in a store back office, or search results in a CRM. It tracks the 1-based current page (`Page` or `DefaultPage`), renders previous/next controls alongside a smart sliding window of page buttons, collapses large gaps with ellipsis icons, and lets your application handle data fetching via `PageChanged`.

- **Invoices and payments in a billing console**: paginate 248 invoices 10 rows at a time with a footer readout (`Page 12 of 25`) and controlled `Page` state so refreshes preserve the user's position.
- **Orders and returns tables**: step cleanly through server-side query pages where support agents reference exact page numbers.
- **Long search result sets**: divide large result counts into predictable server requests instead of infinitely lengthening the page.
- **Audit logs and event streams with a known total**: expose the full page range upfront when the backend returns a total count.

## When not to use

- **Browsing a slideshow of cards or product photos**: use [Carousel](/arc/carousel) to step through items one slide at a time.
- **Reading a continuously growing activity feed or log**: use [Timeline](/arc/timeline) inside a [Scroll area](/arc/scroll-area) so page buttons do not interrupt reading flow.
- **Showing where a page sits inside a hierarchy**: use [Breadcrumb](/arc/breadcrumb).
- **Switching between peer views of one object**: use [Tabs](/arc/tabs) or [Fluid tab control](/arc/fluid-tab-control).
- **Choosing a range of dates or numbers**: use [Date range picker](/arc/date-range-picker) or [Slider](/arc/slider).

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

<Pagination Page="@_page.Value"
            TotalPages="12"
            SiblingCount="1"
            PageChanged="next => _page.Value = next" />

@code {
    readonly State<int> _page = new(3);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var pagination = new Pagination
{
    Page = currentPage,
    TotalPages = 12,
    SiblingCount = 1,
    PageChanged = next => LoadPage(next),
};
```

### Anatomy

1. **Navigation landmark** (`role="navigation"`, `data-slot="arc-pagination"`): `aria-label` defaults to `"Pagination"` and can be overridden via `Rest` when multiple paginators share a screen.
2. **Previous button** (`data-slot="arc-pagination-prev"`): `36px × 36px` (`size-9`) pill button with `ArcIcons.ChevronLeft` (`aria-label="Previous page"`), automatically disabled at `40%` opacity on page `1`.
3. **Page number buttons** (`data-slot="arc-pagination-page"`): `min-w-9 h-9` pill buttons displaying 1-based page indices. Always includes page `1` and `TotalPages` (when `TotalPages > 1`) plus `SiblingCount` neighbors on each side of the current page.
4. **Gliding active-page pill** (`data-slot="arc-pagination-indicator"`): a `bg-accent shadow-resting` pill measured via `ArcLayoutWatch` that glides smoothly across page buttons (`733ms` `--ease-arc-morph`) via direct `SetStyleOverrides` mutations.
5. **Smart ellipsis markers** (`data-slot="arc-pagination-ellipsis"`): renders `ArcIcons.Ellipsis` (`aria-hidden="true"`) whenever skipped ranges exceed one page (single-page gaps render the missing number directly instead of an ellipsis).
6. **Next button** (`data-slot="arc-pagination-next"`): mirrors the previous button with `ArcIcons.ChevronRight` (`aria-label="Next page"`), disabled when on the final page.

### Controlled vs. uncontrolled paging

- **Controlled**: bind `Page` and `PageChanged` to keep the active page synchronized with your view model or query parameters. When `TotalPages` shrinks below the current `Page` after filtering, clamp your stored page state to `TotalPages` so the application state stays aligned with the rendered indicator.
- **Uncontrolled**: set `DefaultPage` (clamped between `1` and `TotalPages`) and optionally listen to `PageChanged` when the component owns its own page state.

### Windowing and `SiblingCount`

`TotalPages` is clamped to `>= 1` and `SiblingCount` to `>= 0`. When `TotalPages <= 1`, only page `1` is rendered and both previous and next arrows are disabled. Increasing `SiblingCount` widens the visible window around the active page before collapsing distant pages behind ellipses.

## Examples

### Boundary Pages

Increase `SiblingCount` (for example `SiblingCount="2"` on a 20-page dataset) to reveal more neighboring page numbers around the active page while keeping first and last boundary pages one click away.

<Demo name="Boundary Pages" />

```xml
@using AwA.Arc

<Pagination DefaultPage="8" TotalPages="20" SiblingCount="2" />
```

```csharp
new Pagination
{
    DefaultPage = 8,
    TotalPages = 20,
    SiblingCount = 2,
};
```

## Motion

- **Gliding accent pill**: once mounted and measured, moving between page buttons animates the accent pill's `transform` and `width` over `733ms` on `--ease-arc-morph` via `SetStyleOverrides` without rebuilding the indicator element.
- **Tactile press feedback**: previous, next, and page buttons apply `arc-press-96` subtle scale compression while pressed.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the gliding morph transition and press scale, **Reduced** minimizes spatial motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Landmark & labels**: root carries `role="navigation"` (`aria-label="Pagination"` by default; override via `Rest` such as `aria-label="Invoice pages"`). Previous and next buttons expose `aria-label="Previous page"` and `aria-label="Next page"`.
- **Current page state**: the active page button sets `aria-current="page"` and `data-active="true"`.
- **Hidden decorative elements**: ellipsis markers and the gliding indicator element are marked `aria-hidden="true"` so screen readers announce only navigable page numbers and directional controls.
- **Disabled state**: boundary arrow buttons set `Disabled = true` (`disabled:pointer-events-none disabled:opacity-40`) at the first and last pages so keyboard focus skips inactive controls.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between enabled Previous button, visible page number buttons, and enabled Next button. |
| `Enter` / `Space` | Activates the focused page or directional button and invokes `PageChanged`. |

## API reference

Public properties and callbacks on `Pagination`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Page` | `int?` | `null` | Controlled 1-based active page number; pair with `PageChanged` to manage state externally. |
| `DefaultPage` | `int` | `1` | Initial 1-based page number when uncontrolled (clamped between `1` and `TotalPages`). |
| `PageChanged` | `Action<int>?` | `null` | Callback invoked with the newly selected 1-based page number when a different page is chosen. |
| `TotalPages` | `int` | `1` | Total number of available pages (clamped to `>= 1`). |
| `SiblingCount` | `int` | `1` | Number of adjacent page buttons displayed on each side of the current page before ellipsis collapsing. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root navigation element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element (such as a custom `aria-label`). |

## Related

- [Table](/arc/table): Structured data table commonly paired with a `Pagination` footer.
- [Data grid](/arc/data-grid): High-density grid for large datasets.
- [Tabs](/arc/tabs): Switch between peer views of a single object rather than pages of a collection.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail showing location within nested routes.
- [Carousel](/arc/carousel): Slide-by-slide horizontal media and card browser.

## Source

- `src/AwA.Arc.Primitives/Navigation/Pagination.cs`
- NuGet package: `AwAUI.Arc`
