---
title: "Lists & gestures"
summary: "Seven touch-native mobile list and gesture controls: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll, and CarouselPager."
---

<Demo name="Lists, Swipe & Paging (7 controls)" />

## When to use

The `Mobile.Lists` family covers grouped settings lists, two-line feed rows, horizontal swipe-action trays, pull-to-refresh wrappers, paginated feed loaders, and horizontal snap carousels. Every interactive row and indicator honors the `44 px` minimum hit target (`data-touch-target="44"`) and coordinates rubber-band drag physics with `Haptics` cues.

- **Mobile settings & preferences screens**: combine `ListGroup` (`Inset = true` with `Header` and `Footer` captions) and `ListCell` key-value rows (`Title`, `Value`, `ShowChevron`).
- **Selectable message or notification feeds**: use `ListItem` (`Title`, `Description`, `Selected` checkmark, `ShowChevron`) wrapped inside `SwipeableRow` for quick Pin, Archive, or Delete gestures.
- **Live activity streams**: wrap a feed in `PullToRefresh` (`OnRefreshAsync`, `PullThreshold = 64`) and append `InfiniteScroll` (`OnLoadMoreAsync`, `HasMore`, `HasError`) at the bottom for seamless pagination with retry support.
- **Onboarding decks and photo cards**: use `CarouselPager` (`Loop`, `ShowIndicators`, `GoTo(index)`) for horizontal swipe paging with tappable `44 × 44` dot indicators and arrow-key support.

## When not to use

- **Desktop multi-column tables or sortable grids**: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Desktop swipe-action rows or stretch-refresh headers**: use [Swipe actions](/arc/swipe-actions) or [Stretch refresh](/arc/stretch-refresh).
- **Full-width desktop media slideshows**: use [Carousel](/arc/carousel).
- **Selecting a single value from a list or wheel**: use [Mobile selection](/arc/mobile-selection) (`Radio`, `RadioCards`, `Picker`, `WheelPicker`).

## Usage

Install `AwAUI.Arc.Mobile` and register Arc theme tokens and mobile controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Mobile

<PullToRefresh OnRefreshAsync="RefreshFeedAsync">
    <ListGroup Header="Connectivity" Footer="Grouped 44px touch rows">
        <ListCell Title="Wi-Fi" Value="ArcNet-5G" ShowChevron="true" OnClick="_ => OpenWifi()" />
        <ListItem Title="Notifications"
                  Description="Banners, badges &amp; haptics"
                  ShowChevron="true"
                  OnClick="_ => OpenNotifications()" />
    </ListGroup>
</PullToRefresh>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;

var row = new SwipeableRow
{
    LeadingActions = [new SwipeRowAction("Pin", ArcIcons.Pin, Primary: true)],
    TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
    OnActionInvoked = (action, side) => HandleSwipeAction(action, side),
    Children = [new ListItem { Title = "Design Review", Description = "Swipe left or right" }],
};

var pager = new CarouselPager
{
    Loop = true,
    Items = [slide1, slide2, slide3],
};
```

### Anatomy and gesture physics

- **`ListGroup`**: renders an optional uppercase `Header`, an inset rounded card (`rounded-[16px] border bg-surface shadow-resting`, or edge-to-edge `border-y` when `Inset = false`) with `1 px` `ml-4` dividers inserted automatically between `Children`, and an optional `Footer`.
- **`ListCell` & `ListItem`**: `ListCell` pairs `Title` / `Subtitle` with a trailing `Value` readout (`ShowChevron`, `Leading`, `Trailing`); `ListItem` pairs `Title` / `Description` with `Selected` checkmark feedback (`bg-accent-subtle/40` + `ArcIcons.Check`). Both render as interactive `<button>` elements when `OnClick` is set (or always on `ListItem`).
- **`SwipeableRow`**: tracks horizontal drag past `8 px` slop, reveals `LeadingActions` / `TrailingActions` trays (`ActionWidth = 76` minimum `44`), applies `RubberBand` overscroll past tray width, and arms full-swipe auto-invocation (`AllowFullSwipe = true`, `FullSwipeExtra = 48`) with `HapticKind.Medium`.
- **`PullToRefresh`**: pulls down when ancestor scroll offset is at `0`, stretches via `RubberBand`, rotates `ArcIcons.ArrowDown` toward `180°`, triggers `HapticKind.Medium` at `PullThreshold` (`64 px`), and swaps to `ArcSpinner` while `IsRefreshing` or `OnRefreshAsync` runs.
- **`InfiniteScroll`**: renders `Children` above a `44 px+` footer sentinel switching cleanly across `"idle"` (`LoadMoreText` button), `"loading"` (`ArcSpinner` + `LoadingText`), `"error"` (retry button with `ErrorText`), and `"finished"` (`EndText`).
- **`CarouselPager`**: horizontally translates slides via `translateX(-N * 100%)` with `40 px` swipe commit threshold, `Next()` / `Previous()` / `GoTo(int)` methods, and `44 × 44` accessible dot indicator buttons.

## Motion

- **Direct-DOM drag updates**: `SwipeableRow`, `PullToRefresh`, and `CarouselPager` apply live drag offsets directly via `SetStyleOverrides` (`transform`, `opacity`, `height`) without triggering VDOM rebuilds mid-gesture, then restore CSS transitions on pointer release.
- **Reduced motion**: when `ArcThemeManager.MotionLevel != ArcMotionLevel.Full` (`MobileParts.IsReducedMotion`), `CarouselPager` and `SwipeableRow` omit `transition-transform` durations and snap immediately.

## Accessibility and keyboard

- **List semantics**: `ListGroup` sets `role="list"` on its card; `ListItem` exposes `role="listitem"` and `aria-selected`.
- **Live status regions**: `PullToRefresh` and `InfiniteScroll` loading footers expose `role="status"` and `aria-live="polite"` so assistive technology announces refresh and loading progress.
- **Carousel navigation**: `CarouselPager` marks its root `role="region"` and `aria-roledescription="carousel"`, marks inactive slides `aria-hidden="true"`, labels each `44 × 44` indicator dot `"Go to page N"` with `aria-current="true"`, and supports keyboard navigation on the focusable viewport.

### Keyboard interaction

| Key | Control | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | All | Moves focus across interactive `ListCell`, `ListItem`, swipe action buttons, `InfiniteScroll` retry/load-more buttons, and `CarouselPager` viewport/dots. |
| `ArrowLeft` / `ArrowRight` | `CarouselPager` | Moves to the previous or next slide (respecting `Loop`). |
| `Home` / `End` | `CarouselPager` | Jumps to the first or last slide. |
| `Enter` / `Space` | Rows / Footers | Activates the focused list row, swipe action, or load-more/retry button. |

## API reference

### `ListGroup`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Header` | `string?` | `null` | Optional uppercase section caption rendered above the card. |
| `Footer` | `string?` | `null` | Optional helper caption rendered below the card. |
| `Inset` | `bool` | `true` | Renders rounded inset card with `px-4` outer margins when `true`, or full-bleed `border-y` card when `false`. |
| `Children` | `NodeList?` | `null` | List rows separated automatically by inset `1 px` dividers. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the group root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `ListCell`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Primary single-line title text. |
| `Subtitle` | `string?` | `null` | Secondary single-line subtitle beneath `Title`. |
| `Value` | `string?` | `null` | Trailing value text displayed before `Trailing` and chevron. |
| `Icon` | `SvgDocument?` | `null` | Optional `18 px` icon inside a `32 × 32` muted badge when `Leading` is null. |
| `Leading` | `Node?` | `null` | Custom leading content replacing `Icon`. |
| `Trailing` | `Node?` | `null` | Custom trailing accessory node (for example a `Switch` or `Badge`). |
| `ShowChevron` | `bool` | `false` | Displays a trailing `ChevronRight` disclosure indicator. |
| `Disabled` | `bool` | `false` | Disables click activation and lowers opacity to `45%`. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Converts the cell into an interactive `<button>` and invokes on tap with `HapticKind.Selection`. |
| `Children` | `NodeList?` | `null` | Optional custom middle content inside the row. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the cell root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `ListItem`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Primary row title. |
| `Description` | `string?` | `null` | Secondary description text beneath `Title`. |
| `Icon` | `SvgDocument?` | `null` | Optional `18 px` icon inside a `32 × 32` muted badge when `Leading` is null. |
| `Leading` | `Node?` | `null` | Custom leading content replacing `Icon`. |
| `Trailing` | `Node?` | `null` | Custom trailing accessory node rendered before selection check and chevron. |
| `Selected` | `bool` | `false` | Highlights the row (`bg-accent-subtle/40`), renders `ArcIcons.Check`, and sets `aria-selected="true"`. |
| `ShowChevron` | `bool` | `false` | Displays a trailing `ChevronRight` disclosure indicator. |
| `Disabled` | `bool` | `false` | Disables click activation and applies `45%` opacity. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Callback invoked on tap with `HapticKind.Selection`. |
| `Children` | `NodeList?` | `null` | Optional custom middle content inside the row. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the item button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

### `SwipeableRow`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `LeadingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | Actions revealed when swiping right (`SwipeRowSide.Leading`). |
| `TrailingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | Actions revealed when swiping left (`SwipeRowSide.Trailing`). |
| `AllowFullSwipe` | `bool` | `true` | Automatically invokes the first enabled action when swiping `48 px` past tray width. |
| `ActionWidth` | `double` | `76` | Width per revealed action button in pixels (clamped to `>= 44`). |
| `Disabled` | `bool` | `false` | Disables horizontal swipe dragging. |
| `OnActionInvoked` | `Action<SwipeRowAction, SwipeRowSide>?` | `null` | Invoked whenever any revealed or full-swipe action executes. |
| `Children` | `NodeList?` | `null` | Foreground row content rendered above the action trays. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the row container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `RevealedSide` | `SwipeRowSide` | `SwipeRowSide.None` | Read-only currently revealed tray side (`None`, `Leading`, or `Trailing`). |
| `SwipeOffset` | `double` | `0` | Read-only current horizontal content offset in pixels. |

Imperative methods: `OpenLeading()`, `OpenTrailing()`, `Close()`.

### `PullToRefresh`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsRefreshing` | `bool?` | `null` | Controlled refreshing state. |
| `DefaultIsRefreshing` | `bool` | `false` | Initial uncontrolled refreshing state. |
| `IsRefreshingChanged` | `Action<bool>?` | `null` | Callback invoked when refreshing state changes. |
| `PullThreshold` | `double` | `64` | Vertical pull distance in pixels required to arm refresh release. |
| `OnRefresh` | `Action?` | `null` | Synchronous callback invoked when a refresh cycle begins. |
| `OnRefreshAsync` | `Func<Task>?` | `null` | Asynchronous refresh handler; automatically clears uncontrolled `IsRefreshing` on completion. |
| `PullingText` | `string` | `"Pull to refresh"` | Status copy shown while pulling below `PullThreshold`. |
| `ReadyText` | `string` | `"Release to refresh"` | Status copy shown once `PullThreshold` is reached. |
| `RefreshingText` | `string` | `"Refreshing…"` | Status copy shown alongside `ArcSpinner` while refreshing. |
| `Disabled` | `bool` | `false` | Disables pull gesture and programmatic `TriggerRefresh()`. |
| `Children` | `NodeList?` | `null` | Scrollable feed content wrapped by the container. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the container root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `PullDistance` | `double` | `0` | Read-only current active pull distance in pixels. |
| `State` | `PullToRefreshState` | `Idle` | Read-only refresh lifecycle phase (`Idle`, `Pulling`, `Ready`, `Refreshing`). |

Imperative method: `TriggerRefresh()`.

### `InfiniteScroll`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsLoading` | `bool?` | `null` | Controlled loading state; suppresses duplicate `TryLoadMore()` calls while `true`. |
| `DefaultIsLoading` | `bool` | `false` | Initial uncontrolled loading state. |
| `IsLoadingChanged` | `Action<bool>?` | `null` | Callback invoked when loading state changes. |
| `HasMore` | `bool` | `true` | Indicates more pages are available (`false` renders `EndText`). |
| `HasError` | `bool` | `false` | Displays a danger retry button with `ErrorText` when not loading. |
| `LoadingText` | `string` | `"Loading more…"` | Text rendered beside `ArcSpinner` while loading. |
| `EndText` | `string` | `"No more items"` | Caption rendered when `HasMore` is `false`. |
| `LoadMoreText` | `string` | `"Load more"` | Button label rendered when idle with `HasMore = true`. |
| `ErrorText` | `string` | `"Failed to load. Tap to retry."` | Retry button label rendered when `HasError = true`. |
| `OnLoadMore` | `Action?` | `null` | Synchronous callback invoked when loading the next batch starts. |
| `OnLoadMoreAsync` | `Func<Task>?` | `null` | Asynchronous loader; automatically resets uncontrolled `IsLoading` when finished. |
| `Disabled` | `bool` | `false` | Disables load-more and retry triggers. |
| `Children` | `NodeList?` | `null` | Feed items rendered above the sentinel/status footer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the container root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Imperative method: `TryLoadMore()` (returns `bool`).

### `CarouselPager`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedIndex` | `int?` | `null` | Controlled zero-based active slide index. |
| `DefaultSelectedIndex` | `int` | `0` | Initial zero-based slide index when uncontrolled. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Callback invoked when the active slide index changes. |
| `ShowIndicators` | `bool` | `true` | Displays `44 × 44` tappable pagination dots below the viewport when more than one slide exists. |
| `Loop` | `bool` | `false` | Wraps `Next()` / `Previous()` and swipe gestures across first and last slides. |
| `Items` | `IReadOnlyList<Node>?` | `null` | Slide nodes rendered inside the pager track (takes precedence over `Children`). |
| `Children` | `NodeList?` | `null` | Slide nodes used when `Items` is `null`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the pager container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `PageCount` | `int` | `0` | Read-only total number of slides currently available. |

Imperative methods: `Next()`, `Previous()`, `GoTo(int index)`.

## Supporting types

### `SwipeRowAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Short label rendered beneath the icon inside the swipe action tile. |
| `Icon` | `SvgDocument?` | `null` | Optional `20 px` icon displayed above `Label`. |
| `Destructive` | `bool` | `false` | Applies `bg-danger` styling and `HapticKind.Warning` feedback. |
| `OnInvoke` | `Action?` | `null` | Action-specific callback invoked when tapped or full-swiped. |
| `Primary` | `bool` | `false` | Highlights non-destructive primary actions with `bg-accent`. |
| `ClosesOnInvoke` | `bool` | `true` | Automatically snaps the `SwipeableRow` closed after invocation when `true`. |
| `Disabled` | `bool` | `false` | Prevents tapping or auto-invoking this action via full swipe. |

### `SwipeRowSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No action tray is currently revealed; row sits at rest (`0 px`). |
| `Leading` | `1` | Left-side `LeadingActions` tray is revealed via right swipe. |
| `Trailing` | `2` | Right-side `TrailingActions` tray is revealed via left swipe. |

### `PullToRefreshState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest; pull indicator is collapsed (`height: 0px`). |
| `Pulling` | `1` | User is dragging downward below `PullThreshold`. |
| `Ready` | `2` | Drag distance has reached `PullThreshold`; releasing triggers refresh. |
| `Refreshing` | `3` | Active refresh cycle in progress with `ArcSpinner` visible. |

## Related

- [Shell & navigation](/arc/mobile-shell): Mobile `Page`, `Navbar`, `Tabbar`, and `NavigationStack` containers that host lists.
- [Selection & wheels](/arc/mobile-selection): `Switch`, `Checkbox`, `Radio`, and `Picker` accessories paired inside `ListCell` rows.
- [Swipe actions](/arc/swipe-actions): General `AwAUI.Arc.Special` swipe-action row primitive.
- [Stretch refresh](/arc/stretch-refresh): Elastic pull-to-refresh component for general web/desktop surfaces.

## Source

- `src/AwA.Arc.Mobile/Lists/ListGroup.cs`
- `src/AwA.Arc.Mobile/Lists/ListCell.cs`
- `src/AwA.Arc.Mobile/Lists/ListItem.cs`
- `src/AwA.Arc.Mobile/Lists/SwipeableRow.cs`
- `src/AwA.Arc.Mobile/Lists/PullToRefresh.cs`
- `src/AwA.Arc.Mobile/Lists/InfiniteScroll.cs`
- `src/AwA.Arc.Mobile/Lists/CarouselPager.cs`
- NuGet package: `AwAUI.Arc.Mobile`
