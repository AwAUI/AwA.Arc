using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>OHLC candle bar rendered in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketCandle(string Label, double Open, double High, double Low, double Close, double Volume);

/// <summary>Watchlist instrument shown in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketWatchItem(
    string Symbol,
    string Name,
    double Price,
    double ChangePercent,
    double[] SparkPoints);

/// <summary>Open order item submitted in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketOrderEntry(
    string Id,
    string Symbol,
    string Side,
    string OrderType,
    int Quantity,
    double Price,
    string Status);

/// <summary>
/// Trading terminal screen featuring a live watchlist sidebar with ticker symbols, prices, % change, and <see cref="Sparkline"/>,
/// an interactive OHLC candlestick chart with timeframe zoom (1D/1W/1M/3M), and a Market/Limit Buy/Sell order ticket
/// submitting to a live Open Orders list.
/// </summary>
public sealed partial class MarketTerminal : Component
{
    private static readonly SegmentedOption[] TimeframeOptions =
    [
        new("1D", "1D"),
        new("1W", "1W"),
        new("1M", "1M"),
        new("3M", "3M"),
    ];

    private static readonly SegmentedOption[] SideOptions =
    [
        new("Buy", "Buy"),
        new("Sell", "Sell"),
    ];

    private static readonly SegmentedOption[] OrderTypeOptions =
    [
        new("Market", "Market"),
        new("Limit", "Limit"),
    ];

    private readonly State<List<MarketWatchItem>> _watchlist = new(CreateDefaultWatchlist);
    private readonly State<string> _selectedSymbol = new("ARCA");
    private readonly State<string> _timeframe = new("1M");
    private readonly State<string> _orderSide = new("Buy");
    private readonly State<string> _orderType = new("Limit");
    private readonly State<string> _quantityText = new("25");
    private readonly State<string> _limitPriceText = new("184.50");
    private readonly State<List<MarketOrderEntry>> _orders = new(CreateDefaultOrders);
    private readonly State<int> _tickVersion = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _chartRef = new();
    private readonly Ref<Element> _ohlcLabelRef = new();
    private readonly Ref<Element> _ohlcValuesRef = new();

    private Action<DrawingSurfacePaintContext>? _chartPaintDelegate;
    private List<MarketCandle> _lastCandles = new();
    private int _hoveredCandleIdx = -1;
    private int _chartPaintVersion;

    internal int BuildCount { get; private set; }
    internal int ChartPaintCount { get; private set; }
    internal int HoveredCandleIndex => _hoveredCandleIdx;

    public string Title { get; set; } = "Market terminal";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        BuildCount++;
        var watchlist = _watchlist.Value;
        var active = watchlist.FirstOrDefault(w => string.Equals(w.Symbol, _selectedSymbol.Value, StringComparison.Ordinal))
            ?? watchlist[0];
        string timeframe = _timeframe.Value;
        var candles = BuildCandles(active, timeframe, _tickVersion.Value);
        _lastCandles = candles;
        int hoveredIdx = _hoveredCandleIdx >= 0 && _hoveredCandleIdx < candles.Count ? _hoveredCandleIdx : candles.Count - 1;
        var focusCandle = candles[hoveredIdx];

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = TimeframeOptions,
                    Value = timeframe,
                    ValueChanged = tf =>
                    {
                        _timeframe.Value = tf;
                        _hoveredCandleIdx = -1;
                        _announcement.Value = "Switched chart timeframe to " + tf;
                    },
                    Size = ControlSize.Small,
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => SimulateTick(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5"),
                        new UIText("Simulate tick"),
                    ],
                },
            ],
        };

        var sidebar = BuildWatchlistSidebar(watchlist, active.Symbol);
        var chartPanel = BuildCandlestickPanel(active, focusCandle, candles, timeframe);
        var orderTicket = BuildOrderTicket(active);
        var openOrders = BuildOpenOrdersList(_orders.Value);

        var mainGrid = new Div
        {
            Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_310px] gap-5 items-start",
            Children =
            [
                new Div { Class = "flex flex-col gap-4 min-w-0", Children = [chartPanel, openOrders] },
                orderTicket,
            ],
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "OHLC candlestick workspace, live watchlist, and order execution",
            Icon = ArcIcons.TrendingUp,
            Actions = actions,
            Sidebar = sidebar,
            Children = [mainGrid],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-market-terminal", "w-full", Class, Rest);
    }

    private Div BuildWatchlistSidebar(List<MarketWatchItem> watchlist, string activeSymbol)
    {
        var tokens = ArcThemeManager.Tokens;
        var rows = new NodeList();
        for (int i = 0; i < watchlist.Count; i++)
        {
            var item = watchlist[i];
            string sym = item.Symbol;
            bool selected = string.Equals(sym, activeSymbol, StringComparison.Ordinal);
            bool up = item.ChangePercent >= 0;

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex w-full items-center justify-between gap-2 rounded-control border px-2.5 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/35" : "border-border-subtle bg-surface hover:border-border-strong"),
                OnClick = _ => SelectSymbol(item),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(item.Symbol)] },
                            new Span { Class = "text-[10px] text-muted truncate", Children = [new UIText(item.Name)] },
                        ],
                    },
                    new Sparkline
                    {
                        Values = item.SparkPoints,
                        Width = 54f,
                        Height = 22f,
                        StrokeColor = up ? tokens.Success : tokens.Danger,
                        ShowArea = false,
                        ShowEndDot = false,
                    },
                    new Div
                    {
                        Class = "flex flex-col items-end tabular-nums shrink-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(BlockParts.FormatCurrency(item.Price, decimals: 2))] },
                            new Span
                            {
                                Class = BlockParts.Cn("text-[10px] font-medium", up ? "text-success" : "text-danger"),
                                Children = [new UIText(BlockParts.FormatSignedPercent(item.ChangePercent))],
                            },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            rows.Add(btn);
        }

        return new Div
        {
            Class = "flex flex-col gap-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Watchlist")] },
                        new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Live")] },
                    ],
                },
                new Div { Class = "flex flex-col gap-1.5", Children = rows },
            ],
        };
    }

    private Div BuildCandlestickPanel(MarketWatchItem active, MarketCandle focus, List<MarketCandle> candles, string timeframe)
    {
        bool up = active.ChangePercent >= 0;
        const float chartW = 540f;
        const float chartH = 240f;

        _chartPaintVersion++;
        _chartPaintDelegate ??= PaintCandlestickSurface;
        var surface = new DrawingSurface(_chartPaintDelegate)
        {
            Ref = _chartRef,
            Width = chartW,
            Height = chartH,
            PaintVersion = _chartPaintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 240px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-market-terminal-chart";

        var chartWrap = new Div
        {
            Class = "overflow-hidden rounded-control border border-border-subtle bg-surface p-2 cursor-crosshair select-none",
            OnPointerMove = e => UpdateCandleHoverImperative(e),
            OnPointerLeave = _ => SetHoveredCandleImperative(-1),
            Children = [surface],
        };

        return new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Span { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText(active.Symbol)] },
                                        new Span { Class = "text-xs text-secondary", Children = [new UIText(active.Name)] },
                                        new Badge { Variant = BadgeVariant.Default, Children = [new UIText(timeframe)] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-baseline gap-2 tabular-nums",
                                    Children =
                                    [
                                        new Span { Class = "text-2xl font-semibold text-foreground", Children = [new UIText(BlockParts.FormatCurrency(active.Price, decimals: 2))] },
                                        new Badge
                                        {
                                            Variant = up ? BadgeVariant.Success : BadgeVariant.Danger,
                                            Children = [new UIText(BlockParts.FormatSignedPercent(active.ChangePercent))],
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-3 rounded-control border border-border-subtle bg-surface px-3 py-1.5 text-[11px] text-secondary tabular-nums flex-wrap",
                            Children =
                            [
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText(focus.Label) { Ref = _ohlcLabelRef }] },
                                new UIText(FormatOhlc(focus)) { Ref = _ohlcValuesRef },
                            ],
                        },
                    ],
                },
                chartWrap,
            ],
        };
    }

    private Div BuildOrderTicket(MarketWatchItem active)
    {
        bool isLimit = string.Equals(_orderType.Value, "Limit", StringComparison.Ordinal);
        bool isBuy = string.Equals(_orderSide.Value, "Buy", StringComparison.Ordinal);
        int qty = Math.Max(1, int.TryParse(_quantityText.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int q) ? q : 1);
        double execPrice = isLimit && double.TryParse(_limitPriceText.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double lp) && lp > 0
            ? lp
            : active.Price;
        double estNotional = qty * execPrice;

        var fields = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between border-b border-border-subtle pb-2.5",
                Children =
                [
                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Order ticket · " + active.Symbol)] },
                    new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(active.Price, decimals: 2))] },
                ],
            },
            new SegmentedControl
            {
                Options = SideOptions,
                Value = _orderSide.Value,
                ValueChanged = v => _orderSide.Value = v,
                Size = ControlSize.Small,
            },
            new SegmentedControl
            {
                Options = OrderTypeOptions,
                Value = _orderType.Value,
                ValueChanged = v => _orderType.Value = v,
                Size = ControlSize.Small,
            },
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Quantity (shares)")] },
                    new Input
                    {
                        Value = _quantityText.Value,
                        ValueChanged = v => _quantityText.Value = v,
                        Size = ControlSize.Small,
                        Placeholder = "25",
                    },
                ],
            },
        };

        if (isLimit)
        {
            fields.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Limit price (USD)")] },
                    new Input
                    {
                        Value = _limitPriceText.Value,
                        ValueChanged = v => _limitPriceText.Value = v,
                        Size = ControlSize.Small,
                        Placeholder = active.Price.ToString("0.00", CultureInfo.InvariantCulture),
                    },
                ],
            });
        }

        fields.Add(new Div
        {
            Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface p-3 text-xs",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText("Est. execution")] },
                        new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(execPrice, decimals: 2))] },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText("Est. notional")] },
                        new Span { Class = "font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(estNotional, decimals: 2))] },
                    ],
                },
            ],
        });

        fields.Add(new ArcButton
        {
            Variant = isBuy ? ButtonVariant.Primary : ButtonVariant.Danger,
            Class = "w-full",
            OnClick = _ => SubmitOrder(active, qty, execPrice),
            Children =
            [
                new UIText((isBuy ? "Buy " : "Sell ") + qty.ToString(CultureInfo.InvariantCulture) + " " + active.Symbol + " (" + _orderType.Value + ")"),
            ],
        });

        return new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children = fields,
        };
    }

    private Div BuildOpenOrdersList(List<MarketOrderEntry> orders)
    {
        var rows = new NodeList();
        if (orders.Count == 0)
        {
            rows.Add(new Div
            {
                Class = "py-4 text-center text-xs text-muted",
                Children = [new UIText("No open orders. Submit a ticket to queue an order.")],
            });
        }
        else
        {
            for (int i = 0; i < orders.Count; i++)
            {
                var o = orders[i];
                string orderId = o.Id;
                bool isBuy = string.Equals(o.Side, "Buy", StringComparison.Ordinal);
                rows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 border-t border-border-subtle py-2.5 text-xs flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Badge { Variant = isBuy ? BadgeVariant.Success : BadgeVariant.Danger, Children = [new UIText(o.Side)] },
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText(o.Symbol)] },
                                new Span { Class = "text-secondary tabular-nums", Children = [new UIText(o.Quantity.ToString(CultureInfo.InvariantCulture) + " @ " + BlockParts.FormatCurrency(o.Price, decimals: 2))] },
                                new Badge { Variant = BadgeVariant.Default, Children = [new UIText(o.OrderType + " · " + o.Status)] },
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => CancelOrder(orderId),
                            Children = [BlockParts.Glyph(ArcIcons.X, "size-3"), new UIText("Cancel")],
                        },
                    ],
                });
            }
        }

        return new Div
        {
            Class = "flex flex-col rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "mb-2 flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Open orders")] },
                        new Badge { Variant = BadgeVariant.Default, Children = [new UIText(orders.Count.ToString(CultureInfo.InvariantCulture) + " active")] },
                    ],
                },
                new Div { Class = "flex flex-col", Children = rows },
            ],
        };
    }

    private void SelectSymbol(MarketWatchItem item)
    {
        _selectedSymbol.Value = item.Symbol;
        _limitPriceText.Value = item.Price.ToString("0.00", CultureInfo.InvariantCulture);
        _hoveredCandleIdx = -1;
        _announcement.Value = "Selected " + item.Symbol + " at " + BlockParts.FormatCurrency(item.Price, decimals: 2);
    }

    private void SimulateTick()
    {
        int nextTick = _tickVersion.Peek() + 1;
        var current = _watchlist.Peek();
        var updated = new List<MarketWatchItem>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            var item = current[i];
            double wave = Math.Sin((nextTick + i) * 1.37) * 0.0085;
            double nextPrice = Math.Max(1.0, Math.Round(item.Price * (1.0 + wave), 2));
            double nextChange = Math.Round(item.ChangePercent + wave * 100.0, 2);
            double[] spark = [.. item.SparkPoints.Skip(1), nextPrice];
            updated.Add(item with { Price = nextPrice, ChangePercent = nextChange, SparkPoints = spark });
        }
        _watchlist.Value = updated;
        _tickVersion.Value = nextTick;
        _announcement.Value = "Updated market prices";
    }

    private void SubmitOrder(MarketWatchItem active, int qty, double price)
    {
        string side = _orderSide.Peek();
        string type = _orderType.Peek();
        string status = string.Equals(type, "Market", StringComparison.Ordinal) ? "Filled" : "Working";
        var next = new List<MarketOrderEntry>(_orders.Peek());
        next.Insert(0, new MarketOrderEntry(BlockParts.NextId("ord"), active.Symbol, side, type, qty, price, status));
        _orders.Value = next;
        _announcement.Value = "Submitted " + side + " " + qty.ToString(CultureInfo.InvariantCulture) + " " + active.Symbol + " (" + status + ")";
    }

    private void CancelOrder(string orderId)
    {
        _orders.Value = _orders.Peek().Where(o => !string.Equals(o.Id, orderId, StringComparison.Ordinal)).ToList();
        _announcement.Value = "Cancelled order";
    }

    private void UpdateCandleHoverImperative(PointerEvent e)
    {
        int count = _lastCandles.Count;
        if (count <= 0 || _chartRef.Current is not { } el)
        {
            SetHoveredCandleImperative(-1);
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float pad = 12f;
        float plotW = MathF.Max(1f, rect.Width - pad * 2f);
        float localX = e.Position.X - rect.Left - pad;
        if (localX < 0 || localX > plotW)
        {
            SetHoveredCandleImperative(-1);
            return;
        }
        SetHoveredCandleImperative(Math.Clamp((int)(localX / (plotW / count)), 0, count - 1));
    }

    internal void SetHoveredCandleImperative(int next)
    {
        if (next == _hoveredCandleIdx) return;
        _hoveredCandleIdx = next;
        _chartPaintVersion++;
        (_chartRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (_lastCandles.Count > 0)
        {
            int idx = next >= 0 && next < _lastCandles.Count ? next : _lastCandles.Count - 1;
            var focus = _lastCandles[idx];
            _chartRef.Current?.SetAttributeOverride("data-hovered-candle", idx.ToString(CultureInfo.InvariantCulture));
            _chartRef.Current?.SetAttributeOverride("data-ohlc", focus.Label + " " + FormatOhlc(focus));
        }
    }

    private void PaintCandlestickSurface(DrawingSurfacePaintContext ctx)
    {
        ChartPaintCount++;
        var tokens = ArcThemeManager.PeekTokens();
        DrawCandles(ctx.DrawingContext, ctx.ContentBox, _lastCandles, _hoveredCandleIdx,
            tokens.Success, tokens.Danger, tokens.BorderSubtle, tokens.Border, tokens.Accent);
    }

    private static string FormatOhlc(MarketCandle focus) =>
        string.Format(CultureInfo.InvariantCulture, "O {0:0.00}   H {1:0.00}   L {2:0.00}   C {3:0.00}",
            focus.Open, focus.High, focus.Low, focus.Close);

    private static void DrawCandles(
        DrawingContext dc,
        Rect bounds,
        List<MarketCandle> candles,
        int hovered,
        Color upColor,
        Color downColor,
        Color gridColor,
        Color axisColor,
        Color guideColor)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || candles.Count == 0) return;

        float left = bounds.Left + 12f;
        float right = bounds.Right - 12f;
        float top = bounds.Top + 12f;
        float bottom = bounds.Bottom - 16f;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);

        var gridStroke = new Stroke(1f);
        for (int g = 0; g < 4; g++)
        {
            float y = top + plotH * (g / 4f);
            dc.DrawLine(new Point(left, y), new Point(right, y), gridColor, gridStroke);
        }
        dc.DrawLine(new Point(left, bottom), new Point(right, bottom), axisColor, gridStroke);

        double minLow = double.PositiveInfinity;
        double maxHigh = double.NegativeInfinity;
        for (int i = 0; i < candles.Count; i++)
        {
            if (candles[i].Low < minLow) minLow = candles[i].Low;
            if (candles[i].High > maxHigh) maxHigh = candles[i].High;
        }
        double range = Math.Max(0.01, maxHigh - minLow);
        minLow -= range * 0.08;
        maxHigh += range * 0.08;
        range = maxHigh - minLow;

        float slotW = plotW / candles.Count;
        float bodyW = MathF.Max(4f, slotW * 0.56f);
        var wickStroke = new Stroke(1.5f);

        for (int i = 0; i < candles.Count; i++)
        {
            var c = candles[i];
            float cx = left + (i + 0.5f) * slotW;
            float yHigh = bottom - (float)((c.High - minLow) / range) * plotH;
            float yLow = bottom - (float)((c.Low - minLow) / range) * plotH;
            float yOpen = bottom - (float)((c.Open - minLow) / range) * plotH;
            float yClose = bottom - (float)((c.Close - minLow) / range) * plotH;

            Color candleColor = c.Close >= c.Open ? upColor : downColor;
            if (i == hovered)
            {
                dc.DrawLine(new Point(cx, top), new Point(cx, bottom), ArcColor.WithOpacity(guideColor, 0.45), gridStroke);
            }

            dc.DrawLine(new Point(cx, yHigh), new Point(cx, yLow), candleColor, wickStroke);

            float bodyTop = MathF.Min(yOpen, yClose);
            float bodyH = MathF.Max(2.5f, MathF.Abs(yClose - yOpen));
            var bodyRect = new Rect(cx - bodyW * 0.5f, bodyTop, bodyW, bodyH);
            dc.FillRoundRect(new RoundRect(bodyRect, 2f), candleColor);
        }
    }

    private static List<MarketCandle> BuildCandles(MarketWatchItem active, string timeframe, int tick)
    {
        int count = timeframe switch
        {
            "1D" => 16,
            "1W" => 20,
            "3M" => 28,
            _ => 24,
        };
        double volScale = timeframe switch
        {
            "1D" => 0.008,
            "1W" => 0.015,
            "3M" => 0.032,
            _ => 0.022,
        };

        int seed = 17;
        for (int i = 0; i < active.Symbol.Length; i++)
        {
            seed = seed * 31 + active.Symbol[i];
        }

        var list = new List<MarketCandle>(count);
        double cursor = active.Price * (1.0 - volScale * 1.4);
        for (int i = 0; i < count; i++)
        {
            double angle = (i + 1) * 0.78 + (seed % 11) * 0.41 + tick * 0.25;
            double delta = Math.Sin(angle) * active.Price * volScale * 0.55 + (active.Price - cursor) * 0.14;
            double open = cursor;
            double close = i == count - 1 ? active.Price : Math.Max(1.0, open + delta);
            double wickUp = Math.Abs(Math.Cos(angle * 1.3)) * active.Price * volScale * 0.42;
            double wickDown = Math.Abs(Math.Sin(angle * 1.7)) * active.Price * volScale * 0.42;
            double high = Math.Max(open, close) + wickUp;
            double low = Math.Max(0.5, Math.Min(open, close) - wickDown);
            double volume = 120 + Math.Abs(Math.Sin(angle * 2.1)) * 420;
            list.Add(new MarketCandle(timeframe + " #" + (i + 1).ToString(CultureInfo.InvariantCulture), open, high, low, close, volume));
            cursor = close;
        }
        return list;
    }

    private static List<MarketWatchItem> CreateDefaultWatchlist() =>
    [
        new("ARCA", "Arc Systems", 184.50, 2.4, [174, 176, 175, 179, 181, 180, 183, 184.5]),
        new("NVDA", "Northstar Silicon", 132.15, 1.8, [126, 128, 127, 129, 130, 131, 130.5, 132.15]),
        new("AAPL", "Orchard Devices", 228.40, -0.6, [231, 230, 232, 230.5, 229, 229.8, 228.9, 228.4]),
        new("MSFT", "CloudForge Corp", 419.80, 0.9, [412, 414, 413, 416, 415, 417, 418.5, 419.8]),
        new("SOLX", "Solstice Energy", 64.25, -1.9, [67, 66.8, 66, 65.5, 65.9, 65.1, 64.7, 64.25]),
    ];

    private static List<MarketOrderEntry> CreateDefaultOrders() =>
    [
        new("ord-1", "ARCA", "Buy", "Limit", 20, 182.00, "Working"),
        new("ord-2", "NVDA", "Sell", "Limit", 15, 135.50, "Working"),
    ];
}
