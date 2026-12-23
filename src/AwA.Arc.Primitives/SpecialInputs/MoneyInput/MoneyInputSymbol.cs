using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Imperative animated currency symbol swap controller for <see cref="MoneyInput"/>,
/// mirroring official <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputSymbol.cs</c>.
/// Drives enter rise (0.4em → 0 on Snappy spring) and exit lift (0 → -0.3em on instant)
/// purely via <see cref="Element.SetStyleOverride"/> — ZERO per-frame <see cref="State{T}"/> DOM rebuilds,
/// and disposes its <see cref="UIClock"/> timer immediately on settle or unmount.
/// </summary>
internal sealed class MoneyInputSymbolController : IDisposable
{
    private const double EnterOpacityDurationSec = 0.16;
    private const double ExitDurationSec = 0.11;
    private const double ReducedDurationSec = 0.11;
    private const double BaseEmPx = 22.0;

    private static readonly double s_snappySettleSec = MoneyInputTokens.SnappySpring.EstimateSettle().TotalSeconds;

    private readonly Ref<Element> _inRef = new();
    private readonly Ref<Element> _outRef = new();

    private string? _currentSymbol;
    private string? _leavingSymbol;
    private IDisposable? _timer;
    private TimeSpan _startTime;
    private double _settleDurationSec;
    private bool _reduced;
    private bool _animating;
    private int _imperativeFrames;
    private Action? _tickCallback;
    private Func<bool>? _isMounted;
    private Func<UIClock?>? _getClock;

    public Ref<Element> InRef => _inRef;
    public Ref<Element> OutRef => _outRef;
    public string? LeavingSymbol => _animating ? _leavingSymbol : null;
    public bool IsAnimating => _animating;
    public int ActiveTimers => _timer is not null ? 1 : 0;
    public int ImperativeFrames => _imperativeFrames;

    /// <summary>
    /// Synchronizes the symbol string. When the symbol changes after initial mount, starts an imperative
    /// swap animation according to <paramref name="motion"/> without scheduling any <see cref="State{T}"/> writes.
    /// </summary>
    public void Sync(
        string symbol,
        ArcMotionLevel motion,
        Func<bool> isMounted,
        Func<UIClock?> getClock)
    {
        _isMounted = isMounted;
        _getClock = getClock;

        if (_currentSymbol is null)
        {
            _currentSymbol = symbol;
            _leavingSymbol = null;
            return;
        }

        if (string.Equals(_currentSymbol, symbol, StringComparison.Ordinal))
        {
            return;
        }

        string previous = _currentSymbol;
        _currentSymbol = symbol;

        StopTimer();

        if (motion == ArcMotionLevel.Off || getClock() is not { } clock)
        {
            _leavingSymbol = null;
            _animating = false;
            ClearOverrides();
            return;
        }

        _leavingSymbol = previous;
        _reduced = motion == ArcMotionLevel.Reduced;
        _startTime = clock.Now;
        _settleDurationSec = _reduced
            ? ReducedDurationSec
            : Math.Max(s_snappySettleSec, EnterOpacityDurationSec);
        _animating = true;

        ApplyFrame(0.0);
        _tickCallback ??= Tick;
        _timer = clock.ScheduleFrame(_tickCallback);
    }

    /// <summary>Builds the currency symbol slot node (prefix or suffix) with zero-rebuild imperative swap refs.</summary>
    public Node BuildSlot(string symbol, bool isSuffix, ControlSize size)
    {
        string textSizeClass = size switch
        {
            ControlSize.Small => "text-base",
            ControlSize.Large => "text-[26px]",
            _ => "text-[22px]",
        };
        string marginClass = isSuffix ? "ml-1.5" : "mr-1";

        var inSpan = new Span(symbol)
        {
            Ref = _inRef,
            Class = ArcParts.Cn("inline-block font-semibold leading-none text-secondary select-none", textSizeClass),
        };
        inSpan.Attributes["data-slot"] = "arc-money-symbol-current";

        var children = new NodeList { inSpan };
        if (_animating && !string.IsNullOrEmpty(_leavingSymbol))
        {
            var outSpan = new Span(_leavingSymbol)
            {
                Ref = _outRef,
                Class = ArcParts.Cn(
                    "pointer-events-none absolute inset-0 inline-flex items-center font-semibold leading-none text-secondary select-none",
                    textSizeClass),
            };
            outSpan.Attributes["data-slot"] = "arc-money-symbol-leaving";
            outSpan.Attributes["aria-hidden"] = "true";
            children.Add(outSpan);
        }

        var container = new Span
        {
            Class = ArcParts.Cn("relative inline-flex shrink-0 items-center overflow-hidden select-none", marginClass),
            Children = children,
        };
        container.Attributes["data-slot"] = "arc-money-symbol";
        container.Attributes["data-placement"] = isSuffix ? "suffix" : "prefix";
        return container;
    }

    private void Tick()
    {
        _timer = null;
        if (_isMounted is null || !_isMounted() || _getClock is null || _getClock() is not { } clock)
        {
            Stop();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _startTime).TotalSeconds);
        if (elapsed >= _settleDurationSec)
        {
            _animating = false;
            _leavingSymbol = null;
            ClearOverrides();
            return;
        }

        ApplyFrame(elapsed);
        _imperativeFrames++;
        _timer = clock.ScheduleFrame(_tickCallback!);
    }

    private void ApplyFrame(double elapsedSec)
    {
        if (_inRef.Current is { } inEl)
        {
            var props = VisualProps.Identity;
            if (_reduced)
            {
                props.Opacity = (float)Math.Clamp(elapsedSec / ReducedDurationSec, 0.0, 1.0);
            }
            else
            {
                var (disp, _) = SpringSolver.Evaluate(MoneyInputTokens.SnappySpring, MoneyInputTokens.SymbolEnterRiseEm, 0.0, elapsedSec);
                props.TranslateY = (float)(disp * BaseEmPx);
                props.Opacity = (float)Math.Clamp(elapsedSec / EnterOpacityDurationSec, 0.0, 1.0);
            }
            inEl.SetVisualOverride(in props);
        }

        if (_outRef.Current is { } outEl)
        {
            double exitP = Math.Clamp(elapsedSec / ExitDurationSec, 0.0, 1.0);
            outEl.SetVisualOverride(new VisualProps
            {
                TranslateY = _reduced ? 0f : (float)(MoneyInputTokens.SymbolExitRiseEm * exitP * BaseEmPx),
                Opacity = (float)(1.0 - exitP),
            });
        }
    }

    private void ClearOverrides()
    {
        _inRef.Current?.ClearVisualOverride();
        // The leaving glyph stays mounted (but hidden) until the next rebuild drops it
        _outRef.Current?.SetVisualOverride(new VisualProps { Opacity = 0f });
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Stop()
    {
        StopTimer();
        _animating = false;
        _leavingSymbol = null;
        ClearOverrides();
    }

    public void Dispose() => Stop();
}
