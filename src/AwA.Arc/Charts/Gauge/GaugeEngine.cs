using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Retained zero-allocation simulation engine for <see cref="Gauge"/>, porting official
/// <c>TKCode.Arc/Charts/Gauge</c> spring sweep, rolling-digit count, live threshold-crossing
/// OKLab color interpolation, BlurSwap status/caption lines, and interactive hover inspection.
/// </summary>
internal sealed class GaugeEngine
{
    private static readonly string[] s_percentStrings = CreatePercentStrings();

    private readonly List<GaugeThreshold> _bands = new(8);
    private readonly GaugeMath.DigitDrumState _digitDrum = new();

    private GaugeMath.ScalarSpring _sweep = new(0.0);
    private GaugeMath.ScalarSpring _count = new(0.0);
    private GaugeMath.OklabColorTween _ringColor;
    private GaugeMath.OklabColorTween _textColor;
    private GaugeMath.BlurSwapLine _statusSwap = new(string.Empty);
    private GaugeMath.BlurSwapLine _labelSwap = new(string.Empty);
    private GaugeMath.BlurSwapLine _detailSwap = new(string.Empty);
    private GaugeMath.ScalarTween _hoverAlpha = new(0.0);
    private GaugeMath.ScalarSpring _hoverFraction = new(0.0);

    private double _value;
    private double _min;
    private double _max = 100.0;
    private double _safeMax = 100.0;
    private double _fraction;
    private int _targetPercent;
    private int _lastDirection = 1;
    private int _shownPercent;

    private GaugeTone _tone = GaugeTone.Accent;
    private Color? _fillColor;
    private bool _showAsPercent = true;
    private string _effectiveUnit = "%";
    private Func<double, string>? _valueFormatter;
    private ArcMotionLevel _motionLevel = ArcMotionLevel.Full;

    private GaugeThreshold? _liveBand;
    private bool _filled;
    private bool _toneInitialized;
    private bool _initialized;
    private int _bandsVersion;

    // Interactive pointer hover inspection state
    private bool _isHovered;
    private double _hoveredFraction;
    private Point _hoveredRingPoint;
    private GaugeInspectInfo? _hoveredInfo;
    private string _hoverPillText = string.Empty;

    private static string[] CreatePercentStrings()
    {
        var arr = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            arr[i] = i.ToString(CultureInfo.InvariantCulture);
        }
        return arr;
    }

    // ---- Read-only state for Gauge & GaugeRenderer -------------------------------------------

    public IReadOnlyList<GaugeThreshold> SortedBands => _bands;
    public int BandsVersion => _bandsVersion;

    public double Value => _value;
    public double Min => _min;
    public double Max => _max;
    public double SafeMax => _safeMax;
    public double Fraction => _fraction;
    public int Percent => _targetPercent;
    public bool ShowAsPercent => _showAsPercent;
    public string EffectiveUnit => _effectiveUnit;
    public bool IsFilled => _filled;

    /// <summary>Current animated ring sweep in [0, 1] (may briefly overshoot slightly on Morph spring).</summary>
    public double DrawnSweep => _sweep.Value;

    /// <summary>Current animated percentage count in [0, 100].</summary>
    public double LiveCountPercent => _count.Value;

    /// <summary>Current animated display value in gauge value units.</summary>
    public double LiveDisplayValue => _min + (Math.Clamp(_count.Value, 0.0, 100.0) / 100.0) * (_safeMax - _min);

    public Color CurrentRingColor => _ringColor.Value;
    public Color CurrentTextColor => _textColor.Value;

    public GaugeThreshold? CurrentThreshold => BandAt(_value);
    public GaugeThreshold? LiveThreshold => _liveBand;

    public GaugeMath.DigitDrumState DigitDrum => _digitDrum;
    public string DigitsText => _digitDrum.Text;
    public string StatusText => _statusSwap.CurrentText;
    public string LabelText => _labelSwap.CurrentText;
    public string DetailText => _detailSwap.CurrentText;

    public ref readonly GaugeMath.BlurSwapLine StatusSwap => ref _statusSwap;
    public ref readonly GaugeMath.BlurSwapLine LabelSwap => ref _labelSwap;
    public ref readonly GaugeMath.BlurSwapLine DetailSwap => ref _detailSwap;

    public bool IsHovered => _isHovered;
    public double HoverAlpha => _hoverAlpha.Value;
    public double AnimatedHoverFraction => _hoverFraction.Value;
    public Point HoveredRingPoint => _hoveredRingPoint;
    public GaugeInspectInfo? HoveredInfo => _hoveredInfo;
    public string HoverPillText => _hoverPillText;

    /// <summary>Accessible value text matching TKCode.Arc (e.g. "72%, Filling up" or "184 ms").</summary>
    public string ValueText
    {
        get
        {
            string reading = _showAsPercent
                ? $"{_targetPercent}{_effectiveUnit}"
                : FormatDisplayReading(Math.Clamp(_value, _min, _safeMax)) + (string.IsNullOrEmpty(_effectiveUnit) ? string.Empty : _effectiveUnit);
            return CurrentThreshold is { Label.Length: > 0 } band
                ? $"{reading}, {band.Label}"
                : reading;
        }
    }

    public bool IsMoving => _sweep.IsAnimating
        || _count.IsAnimating
        || _ringColor.IsAnimating
        || _textColor.IsAnimating
        || _statusSwap.IsAnimating
        || _labelSwap.IsAnimating
        || _detailSwap.IsAnimating
        || _digitDrum.IsAnimating
        || _hoverAlpha.IsAnimating
        || _hoverFraction.IsAnimating;

    // ---- Synchronization ---------------------------------------------------------------------

    public void SyncThresholds(IList<GaugeThreshold>? thresholds)
    {
        _bands.Clear();
        if (thresholds is not null)
        {
            for (int i = 0; i < thresholds.Count; i++)
            {
                var t = thresholds[i];
                if (t is not null)
                {
                    _bands.Add(t);
                }
            }
        }
        if (_bands.Count > 1)
        {
            // Insertion sort in-place (zero allocation, typically 2-6 bands)
            for (int i = 1; i < _bands.Count; i++)
            {
                var key = _bands[i];
                int j = i - 1;
                while (j >= 0 && _bands[j].From > key.From)
                {
                    _bands[j + 1] = _bands[j];
                    j--;
                }
                _bands[j + 1] = key;
            }
        }
        _bandsVersion++;
    }

    public void Sync(
        double value,
        double min,
        double max,
        GaugeTone tone,
        Color? fillColor,
        string? label,
        string? detail,
        string? unit,
        bool? showAsPercent,
        Func<double, string>? valueFormatter,
        ArcDesignTokens tokens,
        ArcMotionLevel motion,
        bool animateOnMount,
        bool isMounted,
        bool thresholdsChanged,
        bool themeChanged)
    {
        _motionLevel = motion;
        _tone = tone;
        _fillColor = fillColor;
        _valueFormatter = valueFormatter;

        // Resolve readout mode:
        // - explicit ShowAsPercent wins
        // - otherwise Unit == null or "%" => TKCode.Arc percentage mode (0..100%)
        // - explicit custom unit (e.g., "ms", " GB", "") => raw value mode
        bool asPercent = showAsPercent ?? (unit is null || string.Equals(unit, "%", StringComparison.Ordinal));
        _showAsPercent = asPercent;
        _effectiveUnit = asPercent ? (unit ?? "%") : (unit ?? string.Empty);

        double cleanMin = double.IsFinite(min) ? min : 0.0;
        double cleanMax = double.IsFinite(max) ? max : cleanMin + 100.0;
        double safeMax = cleanMax > cleanMin ? cleanMax : cleanMin + 1.0;
        double cleanVal = double.IsFinite(value) ? value : cleanMin;
        double clamped = Math.Clamp(cleanVal, cleanMin, safeMax);
        double fraction = Math.Clamp((clamped - cleanMin) / (safeMax - cleanMin), 0.0, 1.0);
        int percent = (int)Math.Round(fraction * 100.0, MidpointRounding.AwayFromZero);

        bool firstSync = !_initialized;
        bool rangeOrValueChanged = firstSync
            || Math.Abs(cleanVal - _value) > 1e-9
            || Math.Abs(cleanMin - _min) > 1e-9
            || Math.Abs(cleanMax - _max) > 1e-9;

        int direction = percent < _shownPercent ? -1 : 1;
        if (rangeOrValueChanged && !firstSync)
        {
            _lastDirection = cleanVal < _value ? -1 : 1;
        }
        _shownPercent = percent;

        _value = cleanVal;
        _min = cleanMin;
        _max = cleanMax;
        _safeMax = safeMax;
        _fraction = fraction;
        _targetPercent = percent;

        bool canAnimate = motion == ArcMotionLevel.Full;

        // Sync label & detail with BlurSwap on runtime changes
        _labelSwap.Set(label ?? string.Empty, direction, animate: !firstSync && canAnimate && isMounted);
        _detailSwap.Set(detail ?? string.Empty, direction, animate: !firstSync && canAnimate && isMounted);

        if (firstSync)
        {
            _initialized = true;
            if (canAnimate && animateOnMount)
            {
                _sweep.Jump(0.0);
                _count.Jump(0.0);
                _filled = fraction <= 0.0005;
                _liveBand = BandAt(clamped);
                UpdateDigitsFromCount(0.0, direction: 1, animate: false);
                if (fraction > 0.0005)
                {
                    _sweep.AnimateTo(fraction, GaugeMath.RevealSpring, restDelta: 0.0004);
                    _count.AnimateTo(fraction * 100.0, GaugeMath.RevealSpring, restDelta: 0.04);
                }
                UpdateState(tokens, animate: false, motion);
            }
            else
            {
                _sweep.Jump(fraction);
                _count.Jump(fraction * 100.0);
                _filled = true;
                _liveBand = BandAt(clamped);
                UpdateDigitsFromCount(fraction * 100.0, direction: 1, animate: false);
                UpdateState(tokens, animate: false, motion);
            }
            return;
        }

        if (!canAnimate)
        {
            _sweep.Jump(fraction);
            _count.Jump(fraction * 100.0);
            _filled = true;
            _liveBand = BandAt(clamped);
            UpdateDigitsFromCount(fraction * 100.0, direction, animate: false);
            UpdateState(tokens, animate: false, motion);
            _hoverAlpha.Jump(_isHovered ? 1.0 : 0.0);
            _hoverFraction.Jump(_hoveredFraction);
            return;
        }

        if (rangeOrValueChanged)
        {
            var sweepSpec = _filled ? GaugeMath.SweepUpdateSpring : GaugeMath.RevealSpring;
            var countSpec = _filled ? GaugeMath.CountUpdateSpring : GaugeMath.RevealSpring;
            _sweep.AnimateTo(fraction, sweepSpec, restDelta: 0.0004);
            _count.AnimateTo(fraction * 100.0, countSpec, restDelta: 0.04);
            if (!_count.IsAnimating)
            {
                // Already at target
                _liveBand = BandAt(clamped);
                _filled = true;
                UpdateDigitsFromCount(_count.Value, _lastDirection, animate: false);
                UpdateState(tokens, animate: true, motion);
            }
        }
        else if (thresholdsChanged)
        {
            if (_filled)
            {
                _liveBand = BandAt(_min + (_count.Value / 100.0) * (_safeMax - _min));
            }
            UpdateState(tokens, animate: false, motion);
        }
        else if (themeChanged)
        {
            // Theme switched: snap resting colors cleanly
            UpdateState(tokens, animate: false, motion);
        }
        else
        {
            // Tone or FillColor may have changed: smoothly interpolate in OKLab
            UpdateState(tokens, animate: isMounted, motion);
        }

        // Refresh digits immediately if readout mode / formatter / unit changed while idle
        if (!_count.IsAnimating)
        {
            UpdateDigitsFromCount(_count.Value, _lastDirection, animate: false);
        }
    }

    /// <summary>Updates value directly without rebuilding the component DOM tree.</summary>
    public void SetValueLive(double nextValue, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        _motionLevel = motion;
        double cleanVal = double.IsFinite(nextValue) ? nextValue : _min;
        double clamped = Math.Clamp(cleanVal, _min, _safeMax);
        double fraction = Math.Clamp((clamped - _min) / (_safeMax - _min), 0.0, 1.0);
        int percent = (int)Math.Round(fraction * 100.0, MidpointRounding.AwayFromZero);

        if (Math.Abs(cleanVal - _value) <= 1e-9)
        {
            return;
        }

        _lastDirection = cleanVal < _value ? -1 : 1;
        _shownPercent = percent;
        _value = cleanVal;
        _fraction = fraction;
        _targetPercent = percent;

        if (motion != ArcMotionLevel.Full)
        {
            _sweep.Jump(fraction);
            _count.Jump(fraction * 100.0);
            _filled = true;
            _liveBand = BandAt(clamped);
            UpdateDigitsFromCount(fraction * 100.0, _lastDirection, animate: false);
            UpdateState(tokens, animate: false, motion);
            return;
        }

        var sweepSpec = _filled ? GaugeMath.SweepUpdateSpring : GaugeMath.RevealSpring;
        var countSpec = _filled ? GaugeMath.CountUpdateSpring : GaugeMath.RevealSpring;
        _sweep.AnimateTo(fraction, sweepSpec, restDelta: 0.0004);
        _count.AnimateTo(fraction * 100.0, countSpec, restDelta: 0.04);
    }

    /// <summary>Replays the official first-view fill reveal animation from 0.</summary>
    public void PlayReveal(ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        _motionLevel = motion;
        double clamped = Math.Clamp(_value, _min, _safeMax);
        if (motion != ArcMotionLevel.Full)
        {
            _sweep.Jump(_fraction);
            _count.Jump(_fraction * 100.0);
            _filled = true;
            _liveBand = BandAt(clamped);
            UpdateDigitsFromCount(_fraction * 100.0, 1, animate: false);
            UpdateState(tokens, animate: false, motion);
            return;
        }

        _sweep.Jump(0.0);
        _count.Jump(0.0);
        _filled = _fraction <= 0.0005;
        _liveBand = BandAt(clamped);
        _lastDirection = 1;
        UpdateDigitsFromCount(0.0, 1, animate: false);
        if (_fraction > 0.0005)
        {
            _sweep.AnimateTo(_fraction, GaugeMath.RevealSpring, restDelta: 0.0004);
            _count.AnimateTo(_fraction * 100.0, GaugeMath.RevealSpring, restDelta: 0.04);
        }
        UpdateState(tokens, animate: false, motion);
    }

    /// <summary>Immediately settles all active springs and tweens (e.g., when switching to Reduced/Off motion).</summary>
    public void SettleAll(ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        _motionLevel = motion;
        double clamped = Math.Clamp(_value, _min, _safeMax);
        _sweep.Jump(_fraction);
        _count.Jump(_fraction * 100.0);
        _filled = true;
        _liveBand = BandAt(clamped);
        UpdateDigitsFromCount(_fraction * 100.0, _lastDirection, animate: false);
        _digitDrum.Settle();
        _labelSwap.Settle();
        _detailSwap.Settle();
        UpdateState(tokens, animate: false, motion);
        _statusSwap.Settle();
        _hoverAlpha.Jump(_isHovered ? 1.0 : 0.0);
        _hoverFraction.Jump(_hoveredFraction);
    }

    // ---- Interactive Pointer Hover Inspection ------------------------------------------------

    public bool UpdateHover(double fraction, Point ringPoint, ArcMotionLevel motion)
    {
        double clampedFrac = Math.Clamp(fraction, 0.0, 1.0);
        double hoveredVal = _min + clampedFrac * (_safeMax - _min);
        int hoveredPct = (int)Math.Round(clampedFrac * 100.0, MidpointRounding.AwayFromZero);
        var band = BandAt(hoveredVal);

        bool wasHovered = _isHovered;
        bool changed = !wasHovered || Math.Abs(clampedFrac - _hoveredFraction) > 0.002;

        _isHovered = true;
        _hoveredFraction = clampedFrac;
        _hoveredRingPoint = ringPoint;
        _hoveredInfo = new GaugeInspectInfo(hoveredVal, clampedFrac, hoveredPct, band, ringPoint);

        // Format compact inspection pill text only when integer reading or band changes
        string nextPill = FormatInspectPill(hoveredVal, hoveredPct, band);
        if (!string.Equals(_hoverPillText, nextPill, StringComparison.Ordinal))
        {
            _hoverPillText = nextPill;
            changed = true;
        }

        if (motion == ArcMotionLevel.Full)
        {
            _hoverAlpha.AnimateTo(1.0, GaugeMath.HoverTweenSeconds);
            if (!wasHovered)
            {
                _hoverFraction.Jump(clampedFrac);
            }
            else
            {
                _hoverFraction.AnimateTo(clampedFrac, GaugeMath.HoverTrackSpring, restDelta: 0.0005);
            }
        }
        else
        {
            _hoverAlpha.Jump(1.0);
            _hoverFraction.Jump(clampedFrac);
        }

        return changed;
    }

    public bool ClearHover(ArcMotionLevel motion)
    {
        if (!_isHovered && _hoverAlpha.Value <= 0.001 && !_hoverAlpha.IsAnimating)
        {
            return false;
        }
        _isHovered = false;
        _hoveredInfo = null;
        if (motion == ArcMotionLevel.Full)
        {
            _hoverAlpha.AnimateTo(0.0, GaugeMath.HoverTweenSeconds);
        }
        else
        {
            _hoverAlpha.Jump(0.0);
        }
        return true;
    }

    // ---- Per-Frame Simulation Step (Zero Allocations!) ---------------------------------------

    public bool Step(double dt, ArcDesignTokens tokens, out bool stateChanged)
    {
        stateChanged = false;
        bool moving = false;

        if (_sweep.Step(dt))
        {
            moving = true;
        }

        bool countWasAnimating = _count.IsAnimating;
        if (_count.Step(dt))
        {
            moving = true;
        }

        if (countWasAnimating)
        {
            double current = _count.Value;
            UpdateDigitsFromCount(current, _lastDirection, animate: _motionLevel == ArcMotionLevel.Full);

            double liveValue = _min + (current / 100.0) * (_safeMax - _min);
            var nextBand = BandAt(liveValue);
            if (_filled)
            {
                if (!ReferenceEquals(nextBand, _liveBand))
                {
                    _liveBand = nextBand;
                    UpdateState(tokens, animate: true, _motionLevel);
                    stateChanged = true;
                }
            }
            else if (Math.Abs(current - _fraction * 100.0) < 1.0 || !_count.IsAnimating)
            {
                _liveBand = nextBand;
                _filled = true;
                UpdateState(tokens, animate: true, _motionLevel);
                stateChanged = true;
            }
        }

        if (_ringColor.Step(dt)) moving = true;
        if (_textColor.Step(dt)) moving = true;
        if (_statusSwap.Step(dt)) moving = true;
        if (_labelSwap.Step(dt)) moving = true;
        if (_detailSwap.Step(dt)) moving = true;
        if (_digitDrum.Step(dt)) moving = true;
        if (_hoverAlpha.Step(dt)) moving = true;
        if (_hoverFraction.Step(dt)) moving = true;

        return moving;
    }

    // ---- Internal Helpers --------------------------------------------------------------------

    public GaugeThreshold? BandAt(double at)
    {
        GaugeThreshold? found = null;
        for (int i = 0; i < _bands.Count; i++)
        {
            var band = _bands[i];
            if (at >= band.From - 1e-6)
            {
                found = band;
            }
        }
        return found;
    }

    public Color ResolveBandColor(GaugeThreshold? band, ArcDesignTokens tokens)
    {
        if (band?.Color is { } explicitColor)
        {
            return explicitColor;
        }
        var tone = band?.Tone ?? _tone;
        return GaugeMath.ResolveToneColor(tone, tokens);
    }

    private void UpdateState(ArcDesignTokens tokens, bool animate, ArcMotionLevel motion)
    {
        var shown = motion != ArcMotionLevel.Full || !_filled ? BandAt(_value) : _liveBand;
        var tone = shown?.Tone ?? _tone;

        Color ring;
        if (_fillColor.HasValue)
        {
            ring = _fillColor.Value;
        }
        else if (shown?.Color is { } bandColor)
        {
            ring = bandColor;
        }
        else
        {
            ring = GaugeMath.ResolveToneColor(tone, tokens);
        }

        Color text = _fillColor.HasValue
            ? ring
            : shown?.Color is { } explicitText
                ? explicitText
                : GaugeMath.ResolveTextColor(tone, ring, tokens);

        if (animate && _toneInitialized && motion == ArcMotionLevel.Full)
        {
            _ringColor.AnimateTo(ring, GaugeMath.StandardTweenSeconds);
            _textColor.AnimateTo(text, GaugeMath.StandardTweenSeconds);
        }
        else
        {
            _ringColor.Jump(ring);
            _textColor.Jump(text);
        }
        _toneInitialized = true;

        string status = _bands.Count == 0
            ? string.Empty
            : _filled
                ? shown?.Label ?? string.Empty
                : string.Empty;

        _statusSwap.Set(status, _lastDirection, animate: animate && motion == ArcMotionLevel.Full);
    }

    private void UpdateDigitsFromCount(double countPercent, int direction, bool animate)
    {
        if (_showAsPercent && _valueFormatter is null)
        {
            int pct = Math.Clamp((int)Math.Round(countPercent, MidpointRounding.AwayFromZero), 0, 100);
            _digitDrum.SetText(s_percentStrings[pct], direction, animate);
            return;
        }

        double liveVal = _min + (Math.Clamp(countPercent, 0.0, 100.0) / 100.0) * (_safeMax - _min);
        string formatted = FormatDisplayReading(liveVal);
        _digitDrum.SetText(formatted, direction, animate);
    }

    private string FormatDisplayReading(double value)
    {
        if (_valueFormatter is not null)
        {
            return _valueFormatter(value) ?? string.Empty;
        }
        if (_showAsPercent)
        {
            double frac = Math.Clamp((value - _min) / (_safeMax - _min), 0.0, 1.0);
            int pct = Math.Clamp((int)Math.Round(frac * 100.0, MidpointRounding.AwayFromZero), 0, 100);
            return s_percentStrings[pct];
        }
        return GaugeMath.FormatRawValue(value);
    }

    private string FormatInspectPill(double hoveredVal, int hoveredPct, GaugeThreshold? band)
    {
        string reading = _showAsPercent
            ? $"{s_percentStrings[Math.Clamp(hoveredPct, 0, 100)]}{_effectiveUnit}"
            : $"{FormatDisplayReading(hoveredVal)}{_effectiveUnit}";
        return band is { Label.Length: > 0 } ? $"{reading} · {band.Label}" : reading;
    }
}
