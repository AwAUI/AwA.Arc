using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Imperative gliding highlight driver for the <see cref="MoneyInput"/> currency menu listbox,
/// mirroring <c>TKCode.Arc.MoneyInputCurrencyHighlight</c> (GLIDE spring: <c>physical(0.28, 0.08)</c>).
/// Updates ONLY <see cref="Element.SetStyleOverride"/> on the highlight overlay — ZERO per-frame DOM rebuilds.
/// </summary>
internal sealed class MoneyInputHighlightDriver : IDisposable
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private const double RowPitchPx = MoneyInputTokens.OptionMinHeight + MoneyInputTokens.OptionSpacing; // 36 + 2 = 38px

    private readonly Ref<Element> _highlightRef = new();
    private IDisposable? _timer;
    private TimeSpan _startTime;
    private double _currentY;
    private double _targetY;
    private double _startY;
    private double _startVelocity;
    private bool _hasPosition;
    private int _imperativeFrames;
    private Action? _tickCallback;
    private Func<bool>? _isMounted;
    private Func<UIClock?>? _getClock;

    public Ref<Element> HighlightRef => _highlightRef;
    public int ActiveTimers => _timer is not null ? 1 : 0;
    public int ImperativeFrames => _imperativeFrames;
    public double CurrentY => _currentY;

    public void MoveToIndex(
        int index,
        ArcMotionLevel motion,
        Func<bool> isMounted,
        Func<UIClock?> getClock)
    {
        _isMounted = isMounted;
        _getClock = getClock;

        if (index < 0)
        {
            Hide();
            return;
        }

        double nextY = index * RowPitchPx;
        if (!_hasPosition || motion != ArcMotionLevel.Full || getClock() is not { } clock)
        {
            StopTimer();
            _hasPosition = true;
            _currentY = nextY;
            _targetY = nextY;
            _startVelocity = 0.0;
            ApplyY(nextY, visible: true);
            return;
        }

        if (Math.Abs(_targetY - nextY) < 0.01)
        {
            ApplyY(_currentY, visible: true);
            return;
        }

        double elapsed = _timer is not null ? Math.Max(0.0, (clock.Now - _startTime).TotalSeconds) : 0.0;
        if (_timer is not null)
        {
            var (disp, vel) = SpringSolver.Evaluate(MoneyInputTokens.GlideSpring, _startY - _targetY, _startVelocity, elapsed);
            _currentY = _targetY + disp;
            _startVelocity = vel;
        }
        else
        {
            _startVelocity = 0.0;
        }

        _startY = _currentY;
        _targetY = nextY;
        _startTime = clock.Now;
        StopTimer();
        ApplyY(_currentY, visible: true);
        _tickCallback ??= Tick;
        _timer = clock.Schedule(s_frameStep, _tickCallback);
    }

    public void Hide()
    {
        StopTimer();
        _hasPosition = false;
        if (_highlightRef.Current is { } el)
        {
            el.SetStyleOverride("opacity", "0");
        }
    }

    private void Tick()
    {
        _timer = null;
        if (_isMounted is null || !_isMounted() || _getClock is null || _getClock() is not { } clock)
        {
            StopTimer();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _startTime).TotalSeconds);
        var (disp, vel) = SpringSolver.Evaluate(MoneyInputTokens.GlideSpring, _startY - _targetY, _startVelocity, elapsed);
        _currentY = _targetY + disp;
        _imperativeFrames++;

        if ((Math.Abs(disp) < 0.1 && Math.Abs(vel) < 1.0) || elapsed > 1.5)
        {
            _currentY = _targetY;
            _startVelocity = 0.0;
            ApplyY(_currentY, visible: true);
            return;
        }

        ApplyY(_currentY, visible: true);
        _timer = clock.Schedule(s_frameStep, _tickCallback!);
    }

    private void ApplyY(double y, bool visible)
    {
        if (_highlightRef.Current is { } el)
        {
            el.SetStyleOverride("opacity", visible ? "1" : "0");
            el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({y:0.##}px)"));
        }
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => StopTimer();
}

/// <summary>
/// Interactive searchable currency menu builder &amp; filter helper for <see cref="MoneyInput"/>,
/// 1:1 with official <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputCurrencyMenu.cs</c>.
/// </summary>
internal static class MoneyInputCurrencyMenuHelper
{
    /// <summary>Normalizes and deduplicates the currency code list.</summary>
    public static List<string> NormalizeCodes(IReadOnlyList<string> raw)
    {
        var list = new List<string>(raw.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < raw.Count; i++)
        {
            string? code = raw[i];
            if (string.IsNullOrWhiteSpace(code)) continue;
            string norm = MoneyCurrencies.Lookup(code).Code;
            if (seen.Add(norm))
            {
                list.Add(norm);
            }
        }
        return list;
    }

    /// <summary>Filters normalized currency codes by search query (matches ISO code, English display name, or symbol).</summary>
    public static List<MoneyInputCurrencyInfo> Filter(IReadOnlyList<string> codes, string? query, CultureInfo culture)
    {
        string trimmed = string.IsNullOrWhiteSpace(query) ? string.Empty : query.Trim();
        var results = new List<MoneyInputCurrencyInfo>(codes.Count);
        for (int i = 0; i < codes.Count; i++)
        {
            var info = MoneyInputCurrencyInfo.Get(codes[i], culture);
            if (trimmed.Length == 0 ||
                info.Code.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                info.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                info.Symbol.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(info);
            }
        }
        return results;
    }

    /// <summary>Finds the first currency matching a typeahead prefix (code or name).</summary>
    public static string? FindTypeahead(IReadOnlyList<MoneyInputCurrencyInfo> items, string prefix)
    {
        if (string.IsNullOrEmpty(prefix)) return null;
        for (int i = 0; i < items.Count; i++)
        {
            var info = items[i];
            if (info.Code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                info.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return info.Code;
            }
        }
        return null;
    }

    /// <summary>Builds the searchable currency picker menu panel (only called when the menu is open).</summary>
    public static Node BuildMenuContent(
        MoneyInputCurrencyInfo activeCurrency,
        IReadOnlyList<MoneyInputCurrencyInfo> filtered,
        string activeCode,
        string searchQuery,
        bool searchable,
        MoneyInputPalette palette,
        MoneyInputHighlightDriver highlight,
        Ref<Element> searchRef,
        Action<string> onSearchInput,
        Action<string, int> onHoverOption,
        Action<string> onSelectOption,
        Action<KeyEvent> onMenuKeyDown,
        Func<string, Ref<Element>>? registerOptionRef = null)
    {
        var menuChildren = new NodeList();

        if (searchable)
        {
            var searchInput = new UIInput
            {
                Ref = searchRef,
                Value = searchQuery,
                Placeholder = "Search currency...",
                Class = "h-8 w-full min-w-0 rounded-[10px] border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-foreground",
                OnInput = e => onSearchInput(e.Value),
                OnKeyDown = onMenuKeyDown,
            };
            searchInput.Attributes["data-slot"] = "arc-money-currency-search";
            searchInput.Attributes["aria-label"] = "Search currency";

            var searchWrap = new Div
            {
                Class = "pb-1.5",
                Children = [searchInput],
            };
            menuChildren.Add(searchWrap);
        }

        int activeIndex = -1;
        for (int i = 0; i < filtered.Count; i++)
        {
            if (string.Equals(filtered[i].Code, activeCode, StringComparison.OrdinalIgnoreCase))
            {
                activeIndex = i;
                break;
            }
        }

        var listChildren = new NodeList();

        // Gliding highlight backdrop (imperative translateY, zero DOM rebuilds)
        var highlightNode = new Div
        {
            Ref = highlight.HighlightRef,
            Class = "pointer-events-none absolute inset-x-0 top-0 h-[36px] rounded-[14px]",
        };
        highlightNode.Attributes["data-slot"] = "arc-money-currency-highlight";
        highlightNode.Attributes["aria-hidden"] = "true";
        string highlightStyle = activeIndex >= 0
            ? FormattableString.Invariant(
                $"background-color:{Oklch.ToCssHex(palette.HighlightFill)};opacity:1;transform:translateY({activeIndex * (MoneyInputTokens.OptionMinHeight + MoneyInputTokens.OptionSpacing):0.##}px);")
            : FormattableString.Invariant(
                $"background-color:{Oklch.ToCssHex(palette.HighlightFill)};opacity:0;");
        highlightNode.Style = highlightStyle;
        listChildren.Add(highlightNode);

        if (filtered.Count == 0)
        {
            var empty = new Div
            {
                Class = "px-3 py-4 text-center text-xs text-muted",
                Children = [new UIText("No matching currencies")],
            };
            empty.Attributes["data-slot"] = "arc-money-currency-empty";
            listChildren.Add(empty);
        }
        else
        {
            for (int i = 0; i < filtered.Count; i++)
            {
                var entry = filtered[i];
                int rowIndex = i;
                string code = entry.Code;
                bool isSelected = string.Equals(code, activeCurrency.Code, StringComparison.OrdinalIgnoreCase);
                bool isActive = string.Equals(code, activeCode, StringComparison.OrdinalIgnoreCase);

                var symbolSpan = new Span(entry.Symbol)
                {
                    Class = "inline-flex w-[22px] shrink-0 items-center justify-center text-xs font-medium text-muted",
                };

                var codeSpan = new Span(entry.Code)
                {
                    Class = "shrink-0 text-xs font-semibold tabular-nums",
                };

                var nameSpan = new UIText(entry.Name)
                {
                    Class = "min-w-0 flex-1 truncate text-xs text-muted",
                };

                var rowChildren = new NodeList
                {
                    symbolSpan,
                    codeSpan,
                    nameSpan,
                };

                if (isSelected)
                {
                    var check = ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-foreground pointer-events-none");
                    check.Attributes["data-slot"] = "arc-money-currency-check";
                    rowChildren.Add(check);
                }

                var itemBtn = new UIButton
                {
                    Key = code,
                    Ref = registerOptionRef?.Invoke(code),
                    Class = ArcParts.Cn(
                        "relative z-10 flex min-h-[36px] w-full items-center gap-[10px] rounded-[14px] px-[10px] text-left transition-colors outline-none cursor-pointer",
                        isSelected ? "text-foreground font-medium" : "text-secondary hover:text-foreground"),
                    OnPointerEnter = _ => onHoverOption(code, rowIndex),
                    OnClick = _ => onSelectOption(code),
                    Children = rowChildren,
                };
                itemBtn.Attributes["type"] = "button";
                itemBtn.Attributes["role"] = "option";
                itemBtn.Attributes["data-slot"] = "arc-money-currency-option";
                itemBtn.Attributes["data-currency-code"] = code;
                itemBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                if (isActive) itemBtn.Attributes["data-active"] = "true";
                if (isSelected) itemBtn.Attributes["data-selected"] = "true";
                listChildren.Add(itemBtn);
            }
        }

        var list = new Div
        {
            Class = "relative flex max-h-[288px] flex-col gap-[2px] overflow-y-auto outline-none",
            OnKeyDown = onMenuKeyDown,
            Children = listChildren,
        };
        list.Attributes["role"] = "listbox";
        list.Attributes["aria-label"] = "Currency";
        list.Attributes["tabindex"] = "0";
        list.Attributes["data-slot"] = "arc-money-currency-list";
        menuChildren.Add(list);

        var menu = new Div
        {
            Class = "flex w-[256px] flex-col p-[6px]",
            Children = menuChildren,
        };
        menu.Attributes["data-slot"] = "arc-money-currency-menu";
        return menu;
    }
}
