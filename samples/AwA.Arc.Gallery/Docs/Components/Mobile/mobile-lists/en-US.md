---
title: "Lists & gestures"
summary: "7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager."
---

<Demo name="Lists, Swipe & Paging (7 controls)" />

## When to use

`Mobile.Lists` — 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

- Use this family overview to choose among the individual Lists & gestures controls listed in Children items.
- **Touch-first mobile layouts**: build 44 px minimum tap-target flows framed cleanly for iOS and Android ergonomics.
- **Native mobile navigation**: combine navbars, tabbars, stacks, side drawers, sheets, and wheel pickers with smooth gestures.

## When not to use

- Do not instantiate this family overview as a component; choose one of its child mobile controls.

## Usage

Install `AwAUI.Arc.Mobile` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile list group`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Inset` | `bool` | `true` | Controls the inset behavior or state. |
| `Footer` | `string?` | `null` | Content slot for footer. |
| `Header` | `string?` | `null` | Content slot for header. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile list cell`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `ShowChevron` | `bool` | `false` | Controls whether the chevron is visible. |
| `Subtitle` | `string?` | `null` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile list item`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Selected` | `bool` | `false` | Controls the selected behavior or state. |
| `ShowChevron` | `bool` | `false` | Controls whether the chevron is visible. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile swipeable row`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionWidth` | `double` | `76` | Controls the action width setting. |
| `AllowFullSwipe` | `bool` | `true` | Controls the allow full swipe behavior or state. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `LeadingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | Collection or structured leading actions data consumed by the component. |
| `TrailingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | Collection or structured trailing actions data consumed by the component. |
| `OnActionInvoked` | `Action<SwipeRowAction, SwipeRowSide>?` | `null` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `RevealedSide` | `SwipeRowSide` | `not extracted` | Read-only revealed side state exposed by the component. |
| `SwipeOffset` | `double` | `not extracted` | Read-only swipe offset state exposed by the component. |

### `Mobile pull to refresh`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultIsRefreshing` | `bool` | `false` | Controls the default is refreshing behavior or state. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `IsRefreshing` | `bool?` | `null` | Controls the is refreshing setting. |
| `PullThreshold` | `double` | `64` | Controls the pull threshold setting. |
| `PullingText` | `string` | `"Pull to refresh"` | Text value controlling the component's pulling text content. |
| `ReadyText` | `string` | `"Release to refresh"` | Text value controlling the component's ready text content. |
| `RefreshingText` | `string` | `"Refreshing…"` | Text value controlling the component's refreshing text content. |
| `IsRefreshingChanged` | `Action<bool>?` | `null` | Invoked after is refreshing changes; inspect the delegate signature for the updated value or event payload. |
| `OnRefresh` | `Action?` | `null` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `OnRefreshAsync` | `Func<Task>?` | `null` | Invoked when the refresh async event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `PullDistance` | `double` | `not extracted` | Read-only pull distance state exposed by the component. |
| `State` | `PullToRefreshState` | `not extracted` | Current refresh lifecycle state. |

### `Mobile infinite scroll`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultIsLoading` | `bool` | `false` | Controls the default is loading behavior or state. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `EndText` | `string` | `"No more items"` | Text value controlling the component's end text content. |
| `ErrorText` | `string` | `"Failed to load. Tap to retry."` | Text value controlling the component's error text content. |
| `HasError` | `bool` | `false` | Controls the has error behavior or state. |
| `HasMore` | `bool` | `true` | Controls the has more behavior or state. |
| `IsLoading` | `bool?` | `null` | Shows the component's loading state and suppresses normal activation while loading. |
| `LoadMoreText` | `string` | `"Load more"` | Text value controlling the component's load more text content. |
| `LoadingText` | `string` | `"Loading more…"` | Text value controlling the component's loading text content. |
| `IsLoadingChanged` | `Action<bool>?` | `null` | Invoked after is loading changes; inspect the delegate signature for the updated value or event payload. |
| `OnLoadMore` | `Action?` | `null` | Invoked when the load more event occurs; inspect the delegate signature for its event payload. |
| `OnLoadMoreAsync` | `Func<Task>?` | `null` | Invoked when the load more async event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile carousel pager`

7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultSelectedIndex` | `int` | `0` | Controls the default selected index setting. |
| `Loop` | `bool` | `false` | Controls the loop behavior or state. |
| `SelectedIndex` | `int?` | `null` | Controls the selected index setting. |
| `ShowIndicators` | `bool` | `true` | Controls whether the indicators is visible. |
| `Items` | `IReadOnlyList<Node>?` | `null` | Items rendered or managed by the component. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Invoked after selected index changes; inspect the delegate signature for the updated value or event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `PageCount` | `int` | `not extracted` | Read-only page count state exposed by the component. |
