using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>How a rolling digit glyph fades as it rolls away from the reading line (1:1 with TKCode.Arc).</summary>
public enum RollingDigitsFalloff
{
    /// <summary>Opacity falls linearly with distance: <c>1 - d</c>.</summary>
    Linear = 0,

    /// <summary>Arc's number-field wheel: stays solid longer, then fades (<c>max(0, 1 - 1.1 * d^1.5)</c>).</summary>
    Eased = 1,

    /// <summary>
    /// No fade: glyphs stay solid and are clipped strictly to the line box, like a CSS digit strip with
    /// <c>overflow: hidden</c>.
    /// </summary>
    None = 2,
}

/// <summary>
/// High-performance analytical spring/tween odometer &amp; numeric counter engine for <see cref="AnimatedCounter"/>,
/// ported 1:1 from official <c>TKCode.Arc/Charts/AnimatedCounter</c> and <c>TKCode.Arc.Core/Primitives/RollingDigits</c>.
/// Tracks place-value-keyed digit columns, directional rolling turns, column width presence morphing on
/// <see cref="ArcSpring.Morph"/>, staggered zero-to-value first reveal (<c>SpringSpec.FromVisual(0.48, 0)</c>),
/// and smooth continuous numeric spring counting — all with zero per-frame DOM rebuilds or Task allocations.
/// </summary>
internal sealed class AnimatedCounterEngine
{
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    internal const double MaxFrameDt = 0.05;
    internal const double LabelMarginBottom = 8.0; // AnimatedCounterToken.LabelMargin (0, 0, 0, 8)
    internal static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(0.48, 0.0);
    internal const double RevealStaggerStepSeconds = 0.035;
    internal const double RevealStaggerCapSeconds = 0.25;

    private const double PositionRestDelta = 0.0005;
    private const double PositionRestVelocity = 0.005;
    private const double MaxSpringSeconds = 8.0;

    /// <summary>
    /// Analytical closed-form scalar motion track supporting velocity-preserving springs, staggered delays,
    /// and timed easing tweens with zero heap allocations per frame.
    /// </summary>
    internal struct ScalarTrack
    {
        public double Current;
        public double Velocity;
        public double Target;

        private SpringSpec _spec;
        private double _x0;
        private double _v0;
        private double _elapsed;
        private double _delay;
        private double _tweenStart;
        private double _tweenDuration;
        private Func<double, double>? _tweenEasing;
        private byte _mode; // 0 = idle, 1 = spring, 2 = tween

        public readonly bool IsRunning => _mode != 0;

        public void Jump(double value)
        {
            Current = value;
            Target = value;
            Velocity = 0.0;
            _elapsed = 0.0;
            _delay = 0.0;
            _tweenEasing = null;
            _mode = 0;
        }

        public void StartSpring(double target, in SpringSpec spec, double delaySeconds = 0.0)
        {
            Target = target;
            double dx = Current - target;
            if (delaySeconds <= 0.0 && Math.Abs(dx) < PositionRestDelta && Math.Abs(Velocity) < PositionRestVelocity)
            {
                Jump(target);
                return;
            }

            _spec = spec;
            _x0 = dx;
            _v0 = delaySeconds > 0.0 ? 0.0 : Velocity;
            _elapsed = 0.0;
            _delay = Math.Max(0.0, delaySeconds);
            _tweenEasing = null;
            _mode = 1;
        }

        public void StartTween(double target, double durationSeconds, Func<double, double>? easing, double delaySeconds = 0.0)
        {
            Target = target;
            if (durationSeconds <= 0.0 || (delaySeconds <= 0.0 && Math.Abs(Current - target) < 1e-6))
            {
                Jump(target);
                return;
            }

            _tweenStart = Current;
            _tweenDuration = durationSeconds;
            _tweenEasing = easing;
            _elapsed = 0.0;
            _delay = Math.Max(0.0, delaySeconds);
            Velocity = 0.0;
            _mode = 2;
        }

        public bool Step(double dt)
        {
            if (_mode == 0)
            {
                return false;
            }

            _elapsed += dt;
            double active = _elapsed - _delay;
            if (active <= 0.0)
            {
                return true;
            }

            if (_mode == 1)
            {
                var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, active);
                Current = Target + dx;
                Velocity = v;

                if ((Math.Abs(dx) < PositionRestDelta && Math.Abs(v) < PositionRestVelocity) || active >= MaxSpringSeconds)
                {
                    Jump(Target);
                    return false;
                }
                return true;
            }
            else
            {
                double t = active / _tweenDuration;
                if (t >= 1.0)
                {
                    Jump(Target);
                    return false;
                }

                double eased = _tweenEasing is not null ? _tweenEasing(t) : DefaultCubicOut(t);
                double next = _tweenStart + (Target - _tweenStart) * eased;
                Velocity = dt > 1e-6 ? (next - Current) / dt : 0.0;
                Current = next;
                return true;
            }
        }

        private static double DefaultCubicOut(double t)
        {
            double inv = 1.0 - t;
            return 1.0 - inv * inv * inv;
        }
    }

    /// <summary>
    /// Column identity preserved across updates:
    /// <list type="bullet">
    /// <item><c>'i'</c> integer digit keyed by place value (ones = 0, tens = 1, ...)</item>
    /// <item><c>'f'</c> fractional digit keyed by position after decimal (tenths = 0, ...)</item>
    /// <item><c>'d'</c> decimal separator</item>
    /// <item><c>'g'</c> group separator keyed by the integer place it precedes</item>
    /// <item><c>'s'</c> leading sign character</item>
    /// <item><c>'l'</c> any other literal character</item>
    /// </list>
    /// </summary>
    internal readonly record struct ColumnKey(char Kind, int Index, char Text);

    internal sealed class Column
    {
        public required ColumnKey Key { get; init; }
        public bool IsDigit { get; init; }
        public string Text { get; set; } = string.Empty;
        public int Digit { get; set; }
        public double Target { get; set; }
        public bool Revealed { get; set; }
        public int Order { get; set; }
        public ScalarTrack Position;
        public ScalarTrack Presence;
        public bool Leaving { get; set; }
        public bool Claimed { get; set; }
    }

    private List<Column> _columns = new(16);
    private List<Column> _nextColumns = new(16);
    private ScalarTrack _numericTrack;

    private double _targetValue;
    private double _previousValue = double.NaN;
    private int _direction = 1;
    private bool _hasInitialized;
    private bool _armed;

    // Formatting configuration
    private string _cultureName = "en-US";
    private CultureInfo _culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private string _format = "N0";
    private int? _decimals;
    private bool _useGrouping = true;
    private bool _compact;
    private Func<double, string>? _valueFormatter;
    private string? _prefix;
    private string? _suffix;
    private string _resolvedFormat = "N0";
    private bool _resolvedFormatDirty = true;

    // Motion configuration
    private bool _useRollingDigits = true;
    private ArcSpring _wheelSpring = ArcSpring.Smooth;
    private SpringSpec? _wheelSpringSpec;
    private TimeSpan? _wheelTweenDuration;
    private Func<double, double>? _wheelTweenEasing;
    private bool _isShortestTurn;
    private bool _isInstant;

    // Cached strings (allocated only on change, never during steady paint)
    private string _formattedTarget = "0";
    private string _formattedLive = "0";
    private string? _displayTextCache;

    // Reusable read-only snapshot buffers for diagnostics
    private readonly List<double> _wheelTargetsScratch = new(16);
    private readonly List<double> _wheelPositionsScratch = new(16);
    private readonly List<double> _columnPresencesScratch = new(16);

    internal IReadOnlyList<Column> Columns => _columns;
    internal double TargetValue => _targetValue;
    internal double CurrentNumericValue => _useRollingDigits ? _targetValue : _numericTrack.Current;
    internal int Direction => _direction;
    internal bool IsArmed => _armed;
    internal bool UseRollingDigits => _useRollingDigits;
    internal string? Prefix => _prefix;
    internal string? Suffix => _suffix;
    internal CultureInfo Culture => _culture;
    internal string FormattedValue => _formattedTarget;
    internal string LiveFormattedValue => _useRollingDigits ? _formattedTarget : _formattedLive;

    internal string DisplayText => _displayTextCache ??= string.Concat(_prefix ?? string.Empty, _formattedTarget, _suffix ?? string.Empty);

    internal int ActiveColumnCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (!_columns[i].Leaving) count++;
            }
            return count;
        }
    }

    internal int LeavingColumnCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].Leaving) count++;
            }
            return count;
        }
    }

    internal bool IsMoving
    {
        get
        {
            if (!_useRollingDigits)
            {
                return _numericTrack.IsRunning;
            }
            for (int i = 0; i < _columns.Count; i++)
            {
                var c = _columns[i];
                if (c.Position.IsRunning || c.Presence.IsRunning)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Opacity of a glyph <paramref name="distance"/> wheel steps from the reading line.</summary>
    internal static double GlyphOpacity(RollingDigitsFalloff falloff, double distance) => falloff switch
    {
        RollingDigitsFalloff.Eased => Math.Max(0.0, 1.0 - Math.Pow(distance, 1.5) * 1.1),
        RollingDigitsFalloff.None => 1.0,
        _ => Math.Max(0.0, 1.0 - distance),
    };

    /// <summary>How many wheel steps from the reading line a glyph remains visible.</summary>
    internal static double GlyphReach(RollingDigitsFalloff falloff, double lineHeight, double pitch)
        => falloff == RollingDigitsFalloff.None && pitch > 0.0 ? Math.Max(1.0, lineHeight / pitch) : 1.0;

    internal IReadOnlyList<double> GetWheelTargets()
    {
        _wheelTargetsScratch.Clear();
        for (int i = 0; i < _columns.Count; i++)
        {
            var c = _columns[i];
            if (c.IsDigit && !c.Leaving)
            {
                _wheelTargetsScratch.Add(c.Target);
            }
        }
        return _wheelTargetsScratch.ToArray();
    }

    internal IReadOnlyList<double> GetWheelPositions()
    {
        _wheelPositionsScratch.Clear();
        for (int i = 0; i < _columns.Count; i++)
        {
            var c = _columns[i];
            if (c.IsDigit && !c.Leaving)
            {
                _wheelPositionsScratch.Add(c.Position.Current);
            }
        }
        return _wheelPositionsScratch.ToArray();
    }

    internal IReadOnlyList<double> GetColumnPresences()
    {
        _columnPresencesScratch.Clear();
        for (int i = 0; i < _columns.Count; i++)
        {
            var c = _columns[i];
            if (!c.Leaving)
            {
                _columnPresencesScratch.Add(c.Presence.Current);
            }
        }
        return _columnPresencesScratch.ToArray();
    }

    internal void Configure(
        string? prefix,
        string? suffix,
        string format,
        int? decimals,
        bool compact,
        Func<double, string>? valueFormatter,
        string cultureName,
        bool useGrouping,
        bool useRollingDigits,
        ArcSpring wheelSpring,
        SpringSpec? wheelSpringSpec,
        TimeSpan? wheelTweenDuration,
        Func<double, double>? wheelTweenEasing,
        bool isShortestTurn,
        bool isInstant)
    {
        string safeCulture = string.IsNullOrEmpty(cultureName) ? "en-US" : cultureName;
        if (!string.Equals(_cultureName, safeCulture, StringComparison.Ordinal))
        {
            _cultureName = safeCulture;
            _culture = ResolveCulture(safeCulture);
            _displayTextCache = null;
        }

        string safeFormat = string.IsNullOrEmpty(format) ? "N0" : format;
        if (!string.Equals(_format, safeFormat, StringComparison.Ordinal) ||
            _decimals != decimals ||
            _useGrouping != useGrouping)
        {
            _format = safeFormat;
            _decimals = decimals;
            _useGrouping = useGrouping;
            _resolvedFormatDirty = true;
        }

        if (!string.Equals(_prefix, prefix, StringComparison.Ordinal) ||
            !string.Equals(_suffix, suffix, StringComparison.Ordinal))
        {
            _prefix = prefix;
            _suffix = suffix;
            _displayTextCache = null;
        }

        _compact = compact;
        _valueFormatter = valueFormatter;
        _useRollingDigits = useRollingDigits;
        _wheelSpring = wheelSpring;
        _wheelSpringSpec = wheelSpringSpec;
        _wheelTweenDuration = wheelTweenDuration;
        _wheelTweenEasing = wheelTweenEasing;
        _isShortestTurn = isShortestTurn;
        _isInstant = isInstant;
    }

    /// <summary>
    /// Synchronizes target value and formatting state. Returns <c>true</c> if column structure or layout width changed.
    /// </summary>
    internal bool SyncValue(
        double value,
        ArcMotionLevel motionLevel,
        bool isArmed,
        bool animateOnFirstMount,
        out bool visualChanged)
    {
        if (!double.IsFinite(value))
        {
            value = 0.0;
        }

        bool isFirst = !_hasInitialized;
        bool wasArmed = _armed;
        _armed = isArmed;

        if (!double.IsNaN(_previousValue) && value != _previousValue)
        {
            _direction = value > _previousValue ? 1 : -1;
        }

        _previousValue = value;
        _targetValue = value;
        _hasInitialized = true;

        string formatted = FormatNumber(value);
        bool textChanged = !string.Equals(_formattedTarget, formatted, StringComparison.Ordinal);
        _formattedTarget = formatted;
        if (textChanged)
        {
            _displayTextCache = null;
        }

        bool reduced = motionLevel != ArcMotionLevel.Full;
        bool canAnimate = !reduced && !_isInstant;

        if (!_useRollingDigits)
        {
            // Keep rolling columns in sync (snapped) in case mode toggles later
            RebuildColumns(formatted, animate: false, reduced: true, startAtZero: false, out _);

            if (isFirst)
            {
                if (isArmed)
                {
                    _numericTrack.Jump(0.0);
                    _formattedLive = FormatNumber(0.0);
                }
                else if (animateOnFirstMount && canAnimate && Math.Abs(value) > 1e-9)
                {
                    _numericTrack.Jump(0.0);
                    _formattedLive = FormatNumber(0.0);
                    StartNumericMotion(value, isFirstReveal: true);
                }
                else
                {
                    _numericTrack.Jump(value);
                    _formattedLive = formatted;
                }
            }
            else if (wasArmed && !isArmed)
            {
                if (canAnimate)
                {
                    StartNumericMotion(value, isFirstReveal: true);
                }
                else
                {
                    _numericTrack.Jump(value);
                    _formattedLive = formatted;
                }
            }
            else if (isArmed)
            {
                _numericTrack.Jump(0.0);
                _formattedLive = FormatNumber(0.0);
            }
            else if (canAnimate)
            {
                if (Math.Abs(_numericTrack.Target - value) > 1e-9 || (_numericTrack.IsRunning && Math.Abs(_numericTrack.Current - value) > 1e-9))
                {
                    StartNumericMotion(value, isFirstReveal: false);
                }
                else
                {
                    _formattedLive = formatted;
                }
            }
            else
            {
                _numericTrack.Jump(value);
                _formattedLive = formatted;
            }

            visualChanged = true;
            return true;
        }

        // Rolling odometer mode
        _numericTrack.Jump(value);
        _formattedLive = formatted;

        if (isFirst)
        {
            bool startAtZero = isArmed || (animateOnFirstMount && canAnimate);
            RebuildColumns(formatted, animate: false, reduced: reduced, startAtZero: startAtZero, out bool structureChanged);
            if (!isArmed && animateOnFirstMount && canAnimate)
            {
                Reveal(motionLevel);
            }
            visualChanged = true;
            return structureChanged || true;
        }

        RebuildColumns(formatted, animate: canAnimate, reduced: reduced, startAtZero: isArmed, out bool colsChanged);

        if (wasArmed && !isArmed)
        {
            Reveal(motionLevel);
        }

        visualChanged = textChanged || colsChanged || (wasArmed != isArmed) || IsMoving;
        return colsChanged;
    }

    /// <summary>Replays the official TKCode.Arc staggered zero-to-value first reveal.</summary>
    internal void PlayReveal(ArcMotionLevel motionLevel)
    {
        bool reduced = motionLevel != ArcMotionLevel.Full || _isInstant;
        _armed = false;

        if (!_useRollingDigits)
        {
            if (reduced)
            {
                _numericTrack.Jump(_targetValue);
                _formattedLive = _formattedTarget;
            }
            else
            {
                _numericTrack.Jump(0.0);
                _formattedLive = FormatNumber(0.0);
                StartNumericMotion(_targetValue, isFirstReveal: true);
            }
            return;
        }

        // Remove any leaving columns cleanly and reset digit wheels to 0
        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var col = _columns[i];
            if (col.Leaving)
            {
                _columns.RemoveAt(i);
                continue;
            }
            col.Presence.Jump(1.0);
            if (col.IsDigit)
            {
                col.Revealed = false;
                col.Target = 0.0;
                col.Position.Jump(0.0);
            }
        }

        Reveal(motionLevel);
    }

    /// <summary>Reveals any unrevealed columns from zero with the staggered 0.48s critically damped spring.</summary>
    internal void Reveal(ArcMotionLevel motionLevel)
    {
        bool reduced = motionLevel != ArcMotionLevel.Full || _isInstant;
        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            if (!col.IsDigit || col.Revealed || col.Leaving)
            {
                continue;
            }
            col.Target = col.Digit;
            if (reduced)
            {
                col.Position.Jump(col.Target);
            }
            else
            {
                double delay = Math.Min(col.Order * RevealStaggerStepSeconds, RevealStaggerCapSeconds);
                col.Position.StartSpring(col.Target, RevealSpring, delay);
            }
            col.Revealed = true;
        }
    }

    /// <summary>Snaps all running tracks immediately (used when MotionLevel drops to Reduced/Off).</summary>
    internal bool SettleAll()
    {
        bool layoutChanged = false;
        if (_numericTrack.IsRunning)
        {
            _numericTrack.Jump(_targetValue);
            _formattedLive = _formattedTarget;
            layoutChanged = true;
        }

        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var col = _columns[i];
            if (col.Leaving)
            {
                _columns.RemoveAt(i);
                layoutChanged = true;
                continue;
            }
            if (col.Position.IsRunning)
            {
                col.Position.Jump(col.Target);
            }
            if (col.Presence.IsRunning)
            {
                col.Presence.Jump(1.0);
                layoutChanged = true;
            }
        }
        return layoutChanged;
    }

    /// <summary>Advances all active springs/tweens by <paramref name="dt"/> seconds.</summary>
    internal bool Step(double dt, out bool layoutChanged)
    {
        layoutChanged = false;

        if (!_useRollingDigits)
        {
            if (!_numericTrack.IsRunning)
            {
                return false;
            }
            bool running = _numericTrack.Step(dt);
            string prev = _formattedLive;
            _formattedLive = running ? FormatNumber(_numericTrack.Current) : _formattedTarget;
            if (prev.Length != _formattedLive.Length)
            {
                layoutChanged = true;
            }
            return running;
        }

        bool anyMoving = false;
        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var col = _columns[i];
            if (col.Position.IsRunning)
            {
                if (col.Position.Step(dt))
                {
                    anyMoving = true;
                }
            }

            if (col.Presence.IsRunning)
            {
                bool presenceMoving = col.Presence.Step(dt);
                layoutChanged = true;
                if (presenceMoving)
                {
                    anyMoving = true;
                }
                else if (col.Leaving)
                {
                    _columns.RemoveAt(i);
                }
            }
            else if (col.Leaving)
            {
                _columns.RemoveAt(i);
                layoutChanged = true;
            }
        }

        return anyMoving;
    }

    internal string FormatNumber(double value)
    {
        if (_valueFormatter is not null)
        {
            return _valueFormatter(value) ?? string.Empty;
        }

        if (_compact)
        {
            return ArcFormatting.Compact(value, _culture);
        }

        string fmt = GetResolvedFormat();
        return value.ToString(fmt, _culture);
    }

    private string GetResolvedFormat()
    {
        if (!_resolvedFormatDirty)
        {
            return _resolvedFormat;
        }

        _resolvedFormatDirty = false;
        if (_decimals.HasValue)
        {
            int dec = Math.Max(0, _decimals.Value);
            _resolvedFormat = (_useGrouping ? "N" : "F") + dec.ToString(CultureInfo.InvariantCulture);
            return _resolvedFormat;
        }

        if (!_useGrouping && string.Equals(_format, "N0", StringComparison.Ordinal))
        {
            _resolvedFormat = "F0";
            return _resolvedFormat;
        }

        _resolvedFormat = string.IsNullOrEmpty(_format) ? "N0" : _format;
        return _resolvedFormat;
    }

    private void StartNumericMotion(double target, bool isFirstReveal)
    {
        if (isFirstReveal)
        {
            _numericTrack.StartSpring(target, RevealSpring);
            return;
        }

        if (_wheelTweenDuration is { } dur && dur > TimeSpan.Zero)
        {
            _numericTrack.StartTween(target, dur.TotalSeconds, _wheelTweenEasing);
        }
        else
        {
            var spec = _wheelSpringSpec ?? ArcMotionPresets.Get(_wheelSpring);
            _numericTrack.StartSpring(target, spec);
        }
    }

    private void RebuildColumns(string formatted, bool animate, bool reduced, bool startAtZero, out bool structureChanged)
    {
        var numberFormat = _culture.NumberFormat;

        int integerDigits = 0;
        bool seenDecimal = false;
        for (int i = 0; i < formatted.Length; i++)
        {
            var kind = ClassifyChar(formatted[i], numberFormat);
            if (kind == FormattedPartKind.Decimal)
            {
                seenDecimal = true;
            }
            else if (kind == FormattedPartKind.Digit && !seenDecimal)
            {
                integerDigits++;
            }
        }

        structureChanged = false;
        var columns = _columns;
        for (int i = 0; i < columns.Count; i++)
        {
            columns[i].Claimed = false;
        }

        var next = _nextColumns;
        next.Clear();

        int place = integerDigits;
        int fraction = 0;
        int order = 0;
        bool seenAnyDigit = false;
        seenDecimal = false;

        for (int i = 0; i < formatted.Length; i++)
        {
            char c = formatted[i];
            var kind = ClassifyChar(c, numberFormat);
            ColumnKey key;
            bool isDigit = false;
            int digit = 0;
            int columnOrder = 0;

            switch (kind)
            {
                case FormattedPartKind.Digit when !seenDecimal:
                    key = new ColumnKey('i', --place, '\0');
                    isDigit = true;
                    digit = c - '0';
                    columnOrder = order++;
                    seenAnyDigit = true;
                    break;

                case FormattedPartKind.Digit:
                    key = new ColumnKey('f', fraction++, '\0');
                    isDigit = true;
                    digit = c - '0';
                    columnOrder = order++;
                    seenAnyDigit = true;
                    break;

                case FormattedPartKind.Decimal:
                    seenDecimal = true;
                    key = new ColumnKey('d', 0, '\0');
                    break;

                case FormattedPartKind.Group:
                    key = new ColumnKey('g', place, '\0');
                    break;

                default:
                    if (!seenAnyDigit && (c == '-' || c == '+' || c == '\u2212'))
                    {
                        key = new ColumnKey('s', 0, c);
                    }
                    else
                    {
                        key = new ColumnKey('l', next.Count, c);
                    }
                    break;
            }

            var existing = FindUnclaimed(columns, key);
            if (existing is not null)
            {
                existing.Claimed = true;
                existing.Order = columnOrder;
                if (existing.IsDigit)
                {
                    if (existing.Digit != digit)
                    {
                        TurnTo(existing, digit, reduced);
                    }
                }
                else if (existing.Text.Length != 1 || existing.Text[0] != c)
                {
                    // A separator keeps its column when the culture changes its character.
                    existing.Text = c.ToString();
                }
                next.Add(existing);
            }
            else
            {
                structureChanged = true;
                var column = new Column
                {
                    Key = key,
                    IsDigit = isDigit,
                    Text = isDigit ? string.Empty : c.ToString(),
                    Digit = digit,
                    Order = columnOrder,
                    Claimed = true,
                    Revealed = !startAtZero,
                };
                column.Target = startAtZero ? 0.0 : digit;
                column.Position.Jump(column.Target);
                if (animate)
                {
                    column.Presence.Jump(0.0);
                    column.Presence.StartSpring(1.0, ArcMotionPresets.Morph);
                }
                else
                {
                    column.Presence.Jump(1.0);
                }
                next.Add(column);
            }
        }

        // Columns that disappeared shrink away on Morph spring, then are removed.
        for (int index = 0; index < columns.Count; index++)
        {
            var gone = columns[index];
            if (gone.Claimed)
            {
                continue;
            }

            if (gone.Leaving)
            {
                if (animate && gone.Presence.IsRunning)
                {
                    next.Insert(Math.Min(index, next.Count), gone);
                }
                else
                {
                    structureChanged = true;
                }
                continue;
            }

            structureChanged = true;
            gone.Leaving = true;
            if (animate)
            {
                gone.Presence.StartSpring(0.0, ArcMotionPresets.Morph);
                next.Insert(Math.Min(index, next.Count), gone);
            }
        }

        _nextColumns = columns;
        _columns = next;
    }

    private void TurnTo(Column column, int digit, bool reduced)
    {
        int delta = _direction < 0 && column.Revealed
            ? -((column.Digit - digit + 10) % 10)
            : (digit - column.Digit + 10) % 10;

        if (_isShortestTurn && Math.Abs(delta) > 5)
        {
            delta -= Math.Sign(delta) * 10;
        }

        column.Target += delta;
        column.Digit = digit;

        if (_armed)
        {
            return;
        }

        if (reduced || _isInstant)
        {
            column.Position.Jump(column.Target);
        }
        else if (!column.Revealed)
        {
            double delay = Math.Min(column.Order * RevealStaggerStepSeconds, RevealStaggerCapSeconds);
            column.Position.StartSpring(column.Target, RevealSpring, delay);
        }
        else if (_wheelTweenDuration is { } dur && dur > TimeSpan.Zero)
        {
            column.Position.StartTween(column.Target, dur.TotalSeconds, _wheelTweenEasing);
        }
        else
        {
            var spec = _wheelSpringSpec ?? ArcMotionPresets.Get(_wheelSpring);
            column.Position.StartSpring(column.Target, spec);
        }

        column.Revealed = true;
    }

    private static Column? FindUnclaimed(List<Column> columns, ColumnKey key)
    {
        for (int i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            if (!column.Leaving && !column.Claimed && column.Key == key)
            {
                return column;
            }
        }
        return null;
    }

    internal static FormattedPartKind ClassifyChar(char c, NumberFormatInfo format)
    {
        if (c is >= '0' and <= '9') return FormattedPartKind.Digit;
        if (MatchesSeparator(c, format.NumberGroupSeparator) || MatchesSeparator(c, format.CurrencyGroupSeparator))
            return FormattedPartKind.Group;
        if (MatchesSeparator(c, format.NumberDecimalSeparator) || MatchesSeparator(c, format.CurrencyDecimalSeparator))
            return FormattedPartKind.Decimal;
        return FormattedPartKind.Literal;
    }

    private static bool MatchesSeparator(char c, string token) => token.Length == 1 && c == token[0];

    private static CultureInfo ResolveCulture(string cultureName)
    {
        try
        {
            return global::AwA.Arc.ArcCulture.Get(cultureName);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}

/// <summary>
/// Retained glyph-caching renderer for <see cref="AnimatedCounter"/> on AwAUI's <see cref="DrawingSurface"/>.
/// Caches tabular digit <see cref="TextLayout"/>s (0..9), separator/literal glyphs, and prefix/suffix layouts
/// per font signature so rolling and counting frames perform zero glyph relayout and near-zero allocations.
/// </summary>
internal sealed class AnimatedCounterRenderer
{
    private static readonly string[] s_defaultFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_digitStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private readonly Dictionary<string, TextLayout> _textLayouts = new(16, StringComparer.Ordinal);
    private readonly Dictionary<char, TextLayout> _charLayouts = new(16);

    private string? _prefixText;
    private TextLayout? _prefixLayout;
    private string? _suffixText;
    private TextLayout? _suffixLayout;

    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private float _lastFontSize = float.NaN;
    private int _lastFontWeight = -1;
    private float _lastLetterSpacing = float.NaN;
    private IReadOnlyList<string> _cachedFamilies = s_defaultFonts;
    private ParagraphStyle? _cachedParaStyle;

    private float _cellWidth = 10f;
    private float _lineHeight = 20f;
    private float _baseline = 16f;

    internal float CellWidth => _cellWidth;
    internal float LineHeight => _lineHeight;
    internal float Baseline => _baseline;

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        AnimatedCounterEngine engine)
    {
        EnsureGlyphs(textEngine, style, tokens);

        float width = 0f;
        if (!string.IsNullOrEmpty(engine.Prefix))
        {
            width += GetPrefixLayout(textEngine, engine.Prefix).Width;
        }

        if (engine.UseRollingDigits)
        {
            var cols = engine.Columns;
            for (int i = 0; i < cols.Count; i++)
            {
                width += ColumnWidth(textEngine, cols[i]);
            }
        }
        else
        {
            string live = engine.LiveFormattedValue;
            for (int i = 0; i < live.Length; i++)
            {
                char c = live[i];
                if (c is >= '0' and <= '9')
                {
                    width += _cellWidth;
                }
                else
                {
                    width += GetCharLayout(textEngine, c).Width;
                }
            }
        }

        if (!string.IsNullOrEmpty(engine.Suffix))
        {
            width += GetSuffixLayout(textEngine, engine.Suffix).Width;
        }

        return new Size(MathF.Max(1f, MathF.Ceiling(width)), MathF.Max(1f, MathF.Ceiling(_lineHeight)));
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        AnimatedCounterEngine engine,
        RollingDigitsFalloff falloff,
        double glyphPitch)
    {
        if (contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        EnsureGlyphs(textEngine, style, tokens);

        Color digitColor = ResolveForeground(style, tokens);
        Color affixColor = ResolveAffixColor(digitColor, tokens);

        float originX = contentBox.X;
        float originY = contentBox.Y + MathF.Max(0f, (contentBox.Height - _lineHeight) * 0.5f);
        float x = originX;

        if (!string.IsNullOrEmpty(engine.Prefix))
        {
            var prefix = GetPrefixLayout(textEngine, engine.Prefix);
            prefix.Paint(dc, new Point(x, originY), new Paint(affixColor));
            x += prefix.Width;
        }

        if (engine.UseRollingDigits)
        {
            PaintRollingColumns(dc, textEngine, engine, x, originY, digitColor, affixColor, falloff, glyphPitch, out x);
        }
        else
        {
            PaintCountingText(dc, textEngine, engine, x, originY, digitColor, affixColor, out x);
        }

        if (!string.IsNullOrEmpty(engine.Suffix))
        {
            var suffix = GetSuffixLayout(textEngine, engine.Suffix);
            suffix.Paint(dc, new Point(x, originY), new Paint(affixColor));
        }
    }

    private void PaintRollingColumns(
        DrawingContext dc,
        TextEngine textEngine,
        AnimatedCounterEngine engine,
        float startX,
        float originY,
        Color digitColor,
        Color affixColor,
        RollingDigitsFalloff falloff,
        double glyphPitch,
        out float endX)
    {
        float x = startX;
        float fontSize = _lastFontSize > 0f ? _lastFontSize : 16f;
        float feather = fontSize * 0.16f;
        double pitch = fontSize * Math.Max(0.1, glyphPitch);
        double reach = AnimatedCounterEngine.GlyphReach(falloff, _lineHeight, pitch);

        var cols = engine.Columns;
        for (int i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            double presence = Math.Clamp(col.Presence.Current, 0.0, 1.0);
            float colWidth = ColumnWidth(textEngine, col);
            if (colWidth <= 0.01f || presence <= 0.001)
            {
                continue;
            }

            Rect clip = falloff == RollingDigitsFalloff.None
                ? new Rect(x, originY, colWidth, _lineHeight)
                : new Rect(x, originY - feather, colWidth, _lineHeight + 2f * feather);

            dc.Save();
            dc.ClipRect(clip);

            if (col.IsDigit)
            {
                double position = col.Position.Current;
                float cellX = x + (colWidth - _cellWidth) * 0.5f;

                for (int d = 0; d < 10; d++)
                {
                    double offset = ((((d - position) % 10.0) + 15.0) % 10.0) - 5.0;
                    double abs = Math.Abs(offset);
                    if (abs >= reach)
                    {
                        continue;
                    }

                    double combinedOpacity = presence * AnimatedCounterEngine.GlyphOpacity(falloff, abs);
                    if (combinedOpacity <= 0.001)
                    {
                        continue;
                    }

                    var glyph = _digitLayouts[d]!;
                    float gx = cellX + (_cellWidth - glyph.Width) * 0.5f;
                    float gy = originY + (float)(offset * pitch);
                    Color c = combinedOpacity >= 0.999
                        ? digitColor
                        : WithAlphaScale(digitColor, combinedOpacity);
                    glyph.Paint(dc, new Point(gx, gy), new Paint(c));
                }
            }
            else
            {
                var textGlyph = GetTextLayout(textEngine, col.Text);
                Color baseColor = col.Key.Kind is 'g' or 'd' ? affixColor : digitColor;
                Color c = presence >= 0.999 ? baseColor : WithAlphaScale(baseColor, presence);
                textGlyph.Paint(dc, new Point(x, originY), new Paint(c));
            }

            dc.Restore();
            x += colWidth;
        }

        endX = x;
    }

    private void PaintCountingText(
        DrawingContext dc,
        TextEngine textEngine,
        AnimatedCounterEngine engine,
        float startX,
        float originY,
        Color digitColor,
        Color affixColor,
        out float endX)
    {
        float x = startX;
        string live = engine.LiveFormattedValue;
        var numberFormat = engine.Culture.NumberFormat;

        for (int i = 0; i < live.Length; i++)
        {
            char c = live[i];
            if (c is >= '0' and <= '9')
            {
                var glyph = _digitLayouts[c - '0']!;
                float gx = x + (_cellWidth - glyph.Width) * 0.5f;
                glyph.Paint(dc, new Point(gx, originY), new Paint(digitColor));
                x += _cellWidth;
            }
            else
            {
                var kind = AnimatedCounterEngine.ClassifyChar(c, numberFormat);
                var glyph = GetCharLayout(textEngine, c);
                Color color = kind is FormattedPartKind.Group or FormattedPartKind.Decimal ? affixColor : digitColor;
                glyph.Paint(dc, new Point(x, originY), new Paint(color));
                x += glyph.Width;
            }
        }

        endX = x;
    }

    private float ColumnWidth(TextEngine textEngine, AnimatedCounterEngine.Column column)
    {
        float baseWidth = column.IsDigit
            ? _cellWidth
            : GetTextLayout(textEngine, column.Text).Width;
        return baseWidth * (float)Math.Clamp(column.Presence.Current, 0.0, 1.0);
    }

    private void EnsureGlyphs(TextEngine engine, ComputedStyle? style, ArcDesignTokens tokens)
    {
        float fontSize = style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f
            ? style.FontSize
            : (float)tokens.TypeBase;

        int fontWeightVal = style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f
            ? (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f))
            : 600;

        float letterSpacing = style is not null && float.IsFinite(style.LetterSpacing)
            ? style.LetterSpacing
            : 0f;

        object? fontGroup = style?.FontGroup;

        if (ReferenceEquals(_lastTextEngine, engine) &&
            ReferenceEquals(_lastFontGroup, fontGroup) &&
            MathF.Abs(_lastFontSize - fontSize) <= 0.05f &&
            _lastFontWeight == fontWeightVal &&
            MathF.Abs(_lastLetterSpacing - letterSpacing) <= 0.01f &&
            _digitLayouts[0] is not null)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeightVal;
        _lastLetterSpacing = letterSpacing;

        _cachedFamilies = ExtractFontFamilies(style);

        var textStyle = new TextStyle
        {
            FontFamilies = _cachedFamilies,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeightVal),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            Features = s_tabularFeatures,
        };
        _cachedParaStyle = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };

        _textLayouts.Clear();
        _charLayouts.Clear();
        _prefixLayout = null;
        _prefixText = null;
        _suffixLayout = null;
        _suffixText = null;

        float maxW = 0f;
        float maxH = 0f;
        float baseline = 0f;

        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(s_digitStrings[d], _cachedParaStyle, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
            if (d == 0) baseline = layout.FirstBaseline;
        }

        _cellWidth = MathF.Max(4f, maxW);
        _lineHeight = MathF.Max(fontSize, maxH);
        _baseline = float.IsFinite(baseline) && baseline > 0f ? baseline : _lineHeight * 0.8f;
    }

    private TextLayout GetTextLayout(TextEngine engine, string text)
    {
        if (!_textLayouts.TryGetValue(text, out var layout))
        {
            if (_textLayouts.Count >= 32)
            {
                _textLayouts.Clear();
            }
            layout = engine.CreateLayout(text, _cachedParaStyle!, float.PositiveInfinity);
            _textLayouts[text] = layout;
        }
        return layout;
    }

    private TextLayout GetCharLayout(TextEngine engine, char c)
    {
        if (!_charLayouts.TryGetValue(c, out var layout))
        {
            if (_charLayouts.Count >= 32)
            {
                _charLayouts.Clear();
            }
            layout = engine.CreateLayout(c.ToString(), _cachedParaStyle!, float.PositiveInfinity);
            _charLayouts[c] = layout;
        }
        return layout;
    }

    private TextLayout GetPrefixLayout(TextEngine engine, string prefix)
    {
        if (_prefixLayout is null || !string.Equals(_prefixText, prefix, StringComparison.Ordinal))
        {
            _prefixLayout = engine.CreateLayout(prefix, _cachedParaStyle!, float.PositiveInfinity);
            _prefixText = prefix;
        }
        return _prefixLayout;
    }

    private TextLayout GetSuffixLayout(TextEngine engine, string suffix)
    {
        if (_suffixLayout is null || !string.Equals(_suffixText, suffix, StringComparison.Ordinal))
        {
            _suffixLayout = engine.CreateLayout(suffix, _cachedParaStyle!, float.PositiveInfinity);
            _suffixText = suffix;
        }
        return _suffixLayout;
    }

    private static IReadOnlyList<string> ExtractFontFamilies(ComputedStyle? style)
    {
        if (style is null)
        {
            return s_defaultFonts;
        }
        var families = style.FontFamily.Families;
        if (families.Count == 0)
        {
            return s_defaultFonts;
        }
        var names = new string[families.Count];
        for (int i = 0; i < families.Count; i++)
        {
            names[i] = families[i].Name;
        }
        return names;
    }

    private static Color ResolveForeground(ComputedStyle? style, ArcDesignTokens tokens)
    {
        if (style is not null)
        {
            var resolved = style.ResolveColor(style.WebkitTextFillColor);
            if (resolved.A > 0)
            {
                return resolved;
            }
        }
        return tokens.Foreground;
    }

    private static Color ResolveAffixColor(Color digitColor, ArcDesignTokens tokens)
    {
        // When using the default foreground token, render prefix/suffix/separators in the Arc secondary token.
        // When the caller applied a custom color utility (e.g. text-emerald-600), keep a harmonious 78% tint.
        var fg = tokens.Foreground;
        if (MathF.Abs(digitColor.R - fg.R) < 0.015f &&
            MathF.Abs(digitColor.G - fg.G) < 0.015f &&
            MathF.Abs(digitColor.B - fg.B) < 0.015f &&
            MathF.Abs(digitColor.A - fg.A) < 0.015f)
        {
            return tokens.TextSecondary;
        }
        return WithAlphaScale(digitColor, 0.78);
    }

    private static Color WithAlphaScale(Color color, double factor)
    {
        float alpha = (float)Math.Clamp(color.A * Math.Clamp(factor, 0.0, 1.0), 0.0, 1.0);
        return color.WithAlpha(alpha);
    }
}
