---
title: "Market terminal"
summary: "A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list."
---

<Demo name="Market terminal" />

## When to use

`MarketTerminal` — A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

- Use when you need a trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`MarketTerminal` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page Kestrel brokerage market terminal screen (1:1 port of official `uiarc.dev/components/screens/market-terminal`): Features account switching (`Individual` / `Roth IRA`), 4 navigation views (`Trade`, `Positions`, `Orders`, `Activity`), switchable & reorderable watchlists across 13 official equities with crisp vector brand marks, a single retained 60fps DrawingSurface OHLC candlestick + volume + MA 20/MA 50 + limit-line + scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket with buying-power & position validation, open orders queue, sortable Positions table with allocation bars and slide-over Position Details Drawer (including tax lots), Orders & Activity filters, and Sign-out overlay.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Performance**: Full-page Kestrel brokerage market terminal screen (1:1 port of official `uiarc.dev/components/screens/market-terminal`): Features account switching (`Individual` / `Roth IRA`), 4 navigation views (`Trade`, `Positions`, `Orders`, `Activity`), switchable & reorderable watchlists across 13 official equities with crisp vector brand marks, a single retained 60fps DrawingSurface OHLC candlestick + volume + MA 20/MA 50 + limit-line + scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket with buying-power & position validation, open orders queue, sortable Positions table with allocation bars and slide-over Position Details Drawer (including tax lots), Orders & Activity filters, and Sign-out overlay.

## API reference

Public properties and callbacks on `MarketTerminal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultPage` | `string` | `"trade"` | Text value controlling the component's default page content. |
| `DefaultRange` | `string` | `"6M"` | Text value controlling the component's default range content. |
| `DefaultTicker` | `string` | `"NVDA"` | Text value controlling the component's default ticker content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Title` | `string` | `"Market terminal"` | Primary title displayed by the component. |
| `OnReady` | `Action<MarketTerminal>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAccountId` | `string` | `not extracted` | Read-only active account id state exposed by the component. |
| `ActiveBarCount` | `int` | `not extracted` | Read-only active bar count state exposed by the component. |
| `ActiveBuyingPower` | `double` | `not extracted` | Read-only active buying power state exposed by the component. |
| `ActiveHoldingCount` | `int` | `not extracted` | Read-only active holding count state exposed by the component. |
| `ActiveOrderCount` | `int` | `not extracted` | Read-only active order count state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | Read-only active page state exposed by the component. |
| `ActivePrice` | `double` | `not extracted` | Read-only active price state exposed by the component. |
| `ActiveRangeId` | `string` | `not extracted` | Read-only active range id state exposed by the component. |
| `ActiveTicker` | `string` | `not extracted` | Read-only active ticker state exposed by the component. |
| `ActiveWatchlistId` | `string` | `not extracted` | Read-only active watchlist id state exposed by the component. |
| `InspectedPositionTicker` | `string?` | `not extracted` | Read-only inspected position ticker state exposed by the component. |
| `IsLivePaused` | `bool` | `not extracted` | Read-only is live paused state exposed by the component. |
| `IsSignedOut` | `bool` | `not extracted` | Read-only is signed out state exposed by the component. |
| `OrderShares` | `int` | `not extracted` | Read-only order shares state exposed by the component. |
| `OrderSide` | `string` | `not extracted` | Read-only order side state exposed by the component. |
| `OrderType` | `string` | `not extracted` | Read-only order type state exposed by the component. |
| `ShowMa20` | `bool` | `not extracted` | Read-only show ma20 state exposed by the component. |
| `ShowMa50` | `bool` | `not extracted` | Read-only show ma50 state exposed by the component. |
| `VisibleSpan` | `double` | `not extracted` | Read-only visible span state exposed by the component. |
| `WorkingOrderCount` | `int` | `not extracted` | Read-only working order count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Metrics dashboard](/arc/metrics-dashboard): A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MarketTerminal.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
