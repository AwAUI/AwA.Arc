---
title: "Market terminal"
summary: "A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list."
---

<Demo name="Market terminal" />

## When to use

`MarketTerminal` is a full-page Kestrel brokerage workspace built around a single live symbol at a time, uniting an interactive OHLC candlestick chart, switchable and reorderable watchlists, a validated Market/Limit Buy/Sell order ticket, and portfolio pages (`Trade`, `Positions`, `Orders`, `Activity`). Live simulated ticks update the header price, watchlist rows, chart candle, moving averages, and order ticket calculations together without rebuilding the root component.

- **Retail brokerage and investing workspaces**: let users pick any of the 13 supported equities (`NVDA`, `AAPL`, `MSFT`, `AMZN`, `GOOGL`, `META`, `NFLX`, `PLTR`, `AMD`, `AVGO`, `TSLA`, `COIN`, `JPM`), inspect intraday or multi-month candles, and submit market or limit orders against buying power and share holdings.
- **Paper trading and financial training tools**: demonstrate account switching (`Individual` vs. `Roth IRA`), limit order working queues, tax-lot position inspection drawers, and order/activity filtering in a self-contained local simulation.
- **Market research dashboards**: scrub individual bars via pointer or keyboard crosshair, toggle 20- and 50-bar moving averages, and pan or zoom seamlessly across `1D`, `5D`, `1M`, `6M`, and `1Y` intervals.

## When not to use

- **Order-book depth and Level-2 ladders**: the terminal tracks a single live quote per ticker rather than bid/ask depth ladders.
- **Business or product KPI analytics**: metrics like visitors, signups, and bounce rates have no OHLC candles; use [Metrics dashboard](/arc/metrics-dashboard), [Line chart](/arc/line-chart), or [Bar chart](/arc/bar-chart).
- **Many mini-charts in a dense grid**: embed [Sparkline](/arc/sparkline) cells inside a [Table](/arc/table) or [Data grid](/arc/data-grid) when comparing dozens of series at once.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and workspace screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<MarketTerminal Title="Kestrel Terminal"
                DefaultTicker="NVDA"
                DefaultRange="6M"
                DefaultPage="trade" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var terminal = new MarketTerminal
{
    Title = "Equities Desk",
    DefaultTicker = "AAPL",
    DefaultRange = "1M",
    DefaultPage = "trade",
    OnReady = t =>
    {
        t.SelectAccount("roth");
        t.ToggleMovingAverage("ma50");
    },
};
```

### Anatomy and states

1. **Workspace sidebar and account switcher**: Switches between `Individual` and `Roth IRA` accounts, navigates across `Trade`, `Positions`, `Orders`, and `Activity`, and manages switchable/reorderable watchlists (`Tech leaders`, `Momentum`, `Dividend income`, or newly created lists) with sparklines and live prices.
2. **Header and quote bar**: Displays ticker symbol, company mark, exchange, live price, day change, open/high/low/volume readouts, watchlist star toggle, and the `Live` stream pause/resume toggle.
3. **Chart toolbar and retained `DrawingSurface`**: Lets users switch intervals (`1D`, `5D`, `1M`, `6M`, `1Y`), toggle `MA 20` and `MA 50` overlays, zoom in/out, or reset the viewport. The canvas caches static gridlines and candlestick layers in `DisplayList`s so crosshair scrubbing runs without re-looping bars.
4. **Order ticket and side pane**: Supports `Buy` / `Sell`, `Market` / `Limit`, share count validation against `ActiveBuyingPower` or current share holdings, live limit-line preview on the chart, and the working orders list.
5. **Secondary portfolio pages and position drawer**: `Positions` presents a sortable holdings table with allocation bars that open a slide-over Position Details Drawer (including tax lots); `Orders` and `Activity` provide segmented status/kind filters.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Chart zoom, pan, and live candle price glides interpolate smoothly toward their targets (`SmoothTauSec = 0.085` s) at 60fps via `_frameSchedule`, while chart layer transitions fade cleanly via `_chartAlpha`.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` property): **Full** animates zoom/pan glides and live price transitions, **Reduced** snaps viewport changes without momentum glides, and **Off** applies all updates immediately.

## Accessibility and keyboard

- **Roles and live announcements**: The candlestick canvas exposes `Role.Image` with a ticker-specific `aria-label` (for example `"NVDA interactive market chart"`), active tabs expose `aria-current`, toggles expose `aria-pressed`, and account, page, watchlist, and order updates announce via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Price deltas pair color with explicit `+`/`-` signs and directional indicators, and order statuses (`Working`, `Filled`, `Canceled`) are rendered as explicit text labels.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves the chart crosshair left or right by 1 candle (`Shift` steps by 10 candles). |
| `Home` / `End` | Jumps the crosshair to the first or latest visible candle. |
| `+` / `-` | Zooms the chart in (`0.8×`) or out (`1.25×`) around the active viewport. |
| `0` | Resets chart zoom and pan to the default range span. |
| `Escape` | Clears the active chart crosshair inspection. |

## API reference

Public properties and callbacks on `MarketTerminal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Market terminal"` | Primary title and root workspace label. |
| `DefaultTicker` | `string` | `"NVDA"` | Initial equity ticker selected on mount. |
| `DefaultRange` | `string` | `"6M"` | Initial chart range (`"1D"`, `"5D"`, `"1M"`, `"6M"`, or `"1Y"`). |
| `DefaultPage` | `string` | `"trade"` | Initial navigation page (`"trade"`, `"positions"`, `"orders"`, or `"activity"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<MarketTerminal>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAccountId` | `string` | `not extracted` | Read-only active brokerage account ID (`"individual"` or `"roth"`). |
| `ActiveBarCount` | `int` | `not extracted` | Read-only count of OHLC bars in the currently loaded range. |
| `ActiveBuyingPower` | `double` | `not extracted` | Read-only available buying power for the active account. |
| `ActiveHoldingCount` | `int` | `not extracted` | Read-only number of distinct equity holdings in the active account. |
| `ActiveOrderCount` | `int` | `not extracted` | Read-only total number of orders in the active account. |
| `ActivePage` | `string` | `not extracted` | Read-only active navigation page ID. |
| `ActivePrice` | `double` | `not extracted` | Read-only current live price of `ActiveTicker`. |
| `ActiveRangeId` | `string` | `not extracted` | Read-only active chart range identifier (`"1D"`–`"1Y"`). |
| `ActiveTicker` | `string` | `not extracted` | Read-only ticker currently charted and staged in the order ticket. |
| `ActiveWatchlistId` | `string` | `not extracted` | Read-only active watchlist ID (`"tech"`, `"momentum"`, `"income"`, or custom). |
| `InspectedPositionTicker` | `string?` | `not extracted` | Read-only ticker open in the Position Details Drawer, or `null`. |
| `IsLivePaused` | `bool` | `not extracted` | Read-only flag indicating whether live price ticks are paused. |
| `IsSignedOut` | `bool` | `not extracted` | Read-only flag indicating whether the Sign-out overlay is active. |
| `OrderShares` | `int` | `not extracted` | Read-only share quantity staged in the order ticket. |
| `OrderSide` | `string` | `not extracted` | Read-only staged order side (`"buy"` or `"sell"`). |
| `OrderType` | `string` | `not extracted` | Read-only staged order type (`"market"` or `"limit"`). |
| `ShowMa20` | `bool` | `not extracted` | Read-only visibility state of the 20-bar moving average overlay. |
| `ShowMa50` | `bool` | `not extracted` | Read-only visibility state of the 50-bar moving average overlay. |
| `VisibleSpan` | `double` | `not extracted` | Read-only target candle span currently visible in the chart viewport. |
| `WorkingOrderCount` | `int` | `not extracted` | Read-only count of open working limit orders in the active account. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

## Related

- [Metrics dashboard](/arc/metrics-dashboard): Multi-site analytics dashboard with KPI spline charts and dimension breakdowns.
- [Budget variance](/arc/budget-variance): Financial planned-vs-actual variance comparison block.
- [Sparkline](/arc/sparkline): Inline trend line primitive suitable for compact watchlist tables.
- [Line chart](/arc/line-chart): Multi-series time-series chart for non-OHLC metrics.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MarketTerminal.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
