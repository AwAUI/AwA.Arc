using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>Which end of a <see cref="SlotText"/> its reels are matched from when the length changes.</summary>
public enum SlotTextAlign
{
    /// <summary>Reels are matched from the first character; new ones grow on the right.</summary>
    Start = 0,

    /// <summary>Reels are matched from the last character; new ones grow on the left, so 999 to 1,000 keeps the ones.</summary>
    End = 1,
}

/// <summary>
/// High-performance 1:1 port of official <c>TKCode.Arc/TextEffects/SlotText</c> reel engine:
/// grapheme-aware reels, leading-symbol prefix keying, aligned-end reel matching, deterministic LCG letter
/// shuffles, directional digit wheels, exact cubic-bezier <c>(0.12, 0.8, 0.16, 1)</c> landing curves with
/// analytical velocity blur, and closed-form <see cref="SpringSolver"/> width growth/shrink morphing.
/// </summary>
internal sealed class SlotTextEngine
{
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    internal const double MaxFrameDt = 0.05;

    private const string Digits = "0123456789";
    private const string Lower = "abcdefghijklmnopqrstuvwxyz";
    private const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly string[] s_digitStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private static readonly string[] s_lowerStrings = BuildCharTable(Lower);
    private static readonly string[] s_upperStrings = BuildCharTable(Upper);
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly SpringSpec s_exitWidthSpring = SpringSpec.FromVisual(0.35, 0.0);

    private const double WidthRestDelta = 0.05;
    private const double WidthRestVelocity = 0.2;
    private const double MaxSpringSeconds = 4.0;

    private static string[] BuildCharTable(string source)
    {
        var table = new string[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            table[i] = source[i].ToString();
        }
        return table;
    }

    /// <summary>A reel's identity across values: a leading symbol by position, the rest from the aligned end.</summary>
    internal readonly record struct ReelKey(char Kind, int Index);

    /// <summary>Zero-allocation cubic-bezier landing tween track with analytical velocity.</summary>
    internal struct LandingTrack
    {
        public double Value;
        public double Velocity;

        private double _from;
        private double _to;
        private double _duration;
        private double _elapsed;
        private bool _running;

        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            Value = value;
            Velocity = 0.0;
            _from = value;
            _to = value;
            _duration = 0.0;
            _elapsed = 0.0;
            _running = false;
        }

        public void Start(double from, double to, double durationSeconds)
        {
            Value = from;
            _from = from;
            _to = to;
            _duration = durationSeconds;
            _elapsed = 0.0;

            if (durationSeconds <= 1e-6 || Math.Abs(to - from) < 1e-9)
            {
                Jump(to);
                return;
            }

            _running = true;
            // Initial velocity at t = 0
            Velocity = (_to - _from) * LandingCurveDerivative(0.0) / _duration;
        }

        public bool Step(double dt)
        {
            if (!_running)
            {
                return false;
            }

            _elapsed += dt;
            double t = _elapsed / _duration;
            if (t >= 1.0)
            {
                Jump(_to);
                return false;
            }

            EvaluateLandingCurve(t, out double eased, out double slope);
            Value = _from + (_to - _from) * eased;
            Velocity = (_to - _from) * slope / _duration;
            return true;
        }
    }

    /// <summary>Zero-allocation closed-form spring width track for entering, retargeted, and exiting reels.</summary>
    internal struct WidthSpringTrack
    {
        public double Value;
        public double Velocity;
        public double Target;

        private SpringSpec _spec;
        private double _x0;
        private double _v0;
        private double _elapsed;
        private bool _running;
        private bool _hasValue;

        public readonly bool IsRunning => _running;
        public readonly bool HasValue => _hasValue;

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            _elapsed = 0.0;
            _running = false;
            _hasValue = true;
        }

        public void Clear()
        {
            Value = 0.0;
            Target = 0.0;
            Velocity = 0.0;
            _elapsed = 0.0;
            _running = false;
            _hasValue = false;
        }

        public void Start(double from, double to, in SpringSpec spec)
        {
            Value = from;
            Target = to;
            _hasValue = true;
            double dx = from - to;
            if (Math.Abs(dx) < WidthRestDelta && Math.Abs(Velocity) < WidthRestVelocity)
            {
                Jump(to);
                return;
            }

            _spec = spec;
            _x0 = dx;
            _v0 = _running ? Velocity : 0.0;
            _elapsed = 0.0;
            _running = true;
        }

        public void Retarget(double to, in SpringSpec spec)
        {
            Target = to;
            _hasValue = true;
            double dx = Value - to;
            if (Math.Abs(dx) < WidthRestDelta && Math.Abs(Velocity) < WidthRestVelocity)
            {
                Jump(to);
                return;
            }

            _spec = spec;
            _x0 = dx;
            _v0 = _running ? Velocity : 0.0;
            _elapsed = 0.0;
            _running = true;
        }

        public bool Step(double dt)
        {
            if (!_running)
            {
                return false;
            }

            _elapsed += dt;
            var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
            Value = Target + dx;
            Velocity = v;

            if ((Math.Abs(dx) < WidthRestDelta && Math.Abs(v) < WidthRestVelocity) || _elapsed >= MaxSpringSeconds)
            {
                Jump(Target);
                return false;
            }

            return true;
        }
    }

    internal sealed class Reel
    {
        public required ReelKey Key { get; init; }
        public required string Char { get; set; }
        public required string[] Strip { get; set; }
        public LandingTrack Position;
        public WidthSpringTrack Width;
        public bool Exiting { get; set; }
        public bool Matched { get; set; }
    }

    private List<Reel> _reels = new(16);
    private List<Reel> _nextReels = new(16);
    private readonly HashSet<ReelKey> _initialKeys = new();
    private readonly List<string> _charScratch = new(32);

    private string _text = string.Empty;
    private object? _lastRawValue;
    private bool _hasLastRawValue;
    private bool _rising = true;
    private bool _built;

    // Effective configuration
    private Func<double, string>? _format;
    private double _durationSeconds = 0.9;
    private double _staggerSeconds = 0.07;
    private int _spins = 1;
    private SlotTextAlign? _align;

    internal IReadOnlyList<Reel> Reels => _reels;
    internal string Text => _text;
    internal bool Rising => _rising;

    internal bool IsMoving
    {
        get
        {
            for (int i = 0; i < _reels.Count; i++)
            {
                var r = _reels[i];
                if (r.Position.IsRunning || r.Width.IsRunning)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal bool HasAnimatingWidth
    {
        get
        {
            for (int i = 0; i < _reels.Count; i++)
            {
                if (_reels[i].Width.IsRunning)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal void Configure(
        Func<double, string>? format,
        TimeSpan duration,
        TimeSpan stagger,
        int spins,
        SlotTextAlign? align)
    {
        _format = format;
        _durationSeconds = Math.Max(0.0, duration.TotalSeconds);
        _staggerSeconds = Math.Max(0.0, stagger.TotalSeconds);
        _spins = Math.Max(0, spins);
        _align = align;
    }

    internal static bool IsNumber(object? value) =>
        value is double or float or decimal or int or long or short or byte or uint or ulong or ushort or sbyte;

    internal string FormatValue(object? value, string? fallbackText)
        => FormatValueStatic(value, fallbackText, _format);

    internal static string FormatValueStatic(object? value, string? fallbackText, Func<double, string>? format)
    {
        if (value is not null)
        {
            if (IsNumber(value))
            {
                double number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return format is not null ? format(number) : number.ToString("#,##0.###", s_enUs);
            }
            return value as string ?? value.ToString() ?? string.Empty;
        }
        return fallbackText ?? string.Empty;
    }

    /// <summary>Synchronizes the displayed value/text and updates reel strips. Returns true when layout width changed.</summary>
    internal bool Sync(
        object? value,
        string? fallbackText,
        bool isMounted,
        ArcMotionLevel motionLevel,
        Func<string, double> measureGlyphWidth,
        out bool visualChanged)
    {
        string text = FormatValue(value, fallbackText);
        object? effectiveRaw = value is not null ? value : text;

        if (!_hasLastRawValue || !Equals(effectiveRaw, _lastRawValue))
        {
            _rising = ComputeDirection(value, effectiveRaw, _lastRawValue);
            _lastRawValue = effectiveRaw;
            _hasLastRawValue = true;
        }

        bool textChanged = !string.Equals(_text, text, StringComparison.Ordinal);
        _text = text;

        bool animate = isMounted && motionLevel == ArcMotionLevel.Full;
        // Until the control is mounted every value counts as the first one: nothing enters, nothing spins.
        bool initial = !_built || !isMounted;
        if (initial)
        {
            _initialKeys.Clear();
        }
        _built = true;

        ExtractCharacters(text, _charScratch);

        bool valueIsNumeric = value is not null
            ? IsNumber(value)
            : TryParseLooseNumber(text, out _);
        bool fromEnd = (_align ?? (valueIsNumeric ? SlotTextAlign.End : SlotTextAlign.Start)) == SlotTextAlign.End;

        int prefix = 0;
        if (fromEnd)
        {
            while (prefix < _charScratch.Count && !IsLetterOrNumber(_charScratch[prefix]))
            {
                prefix++;
            }
        }

        var reels = _reels;
        for (int i = 0; i < reels.Count; i++)
        {
            reels[i].Matched = false;
        }

        var next = _nextReels;
        next.Clear();
        bool structureChanged = false;

        for (int order = 0; order < _charScratch.Count; order++)
        {
            string ch = _charScratch[order];
            var key = order < prefix
                ? new ReelKey('p', order)
                : fromEnd ? new ReelKey('e', _charScratch.Count - 1 - order) : new ReelKey('s', order);

            if (initial)
            {
                _initialKeys.Add(key);
            }

            var reel = FindUnmatched(reels, key);
            if (reel is null)
            {
                reel = CreateReel(key, ch, order, animate, measureGlyphWidth);
                structureChanged = true;
            }
            else
            {
                if (Retarget(reel, ch, order, animate, measureGlyphWidth))
                {
                    structureChanged = true;
                }
            }

            reel.Matched = true;
            next.Add(reel);
        }

        // Reels with no character left shrink away where they stood, then are removed.
        for (int index = 0; index < reels.Count; index++)
        {
            var gone = reels[index];
            if (gone.Matched)
            {
                continue;
            }

            if (!animate)
            {
                structureChanged = true;
                continue;
            }

            next.Insert(Math.Min(index, next.Count), gone);
            if (!gone.Exiting)
            {
                gone.Exiting = true;
                double curW = gone.Width.HasValue ? Math.Max(0.0, gone.Width.Value) : measureGlyphWidth(gone.Char);
                gone.Width.Start(curW, 0.0, s_exitWidthSpring);
                structureChanged = true;
            }
        }

        _nextReels = reels;
        _reels = next;
        visualChanged = textChanged || structureChanged || IsMoving;
        return structureChanged || HasAnimatingWidth;
    }

    /// <summary>Replays a full spin on all active reels from their current visible glyph back to their target.</summary>
    internal bool Replay(ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full || _reels.Count == 0)
        {
            return false;
        }

        int activeOrder = 0;
        int replaySpins = Math.Max(1, _spins);
        for (int i = 0; i < _reels.Count; i++)
        {
            var reel = _reels[i];
            if (reel.Exiting)
            {
                continue;
            }

            string ch = reel.Char;
            if (ch.Length == 0 || ch == " ")
            {
                activeOrder++;
                continue;
            }

            double current = reel.Position.Value;
            int idx = Math.Clamp((int)Math.Round(current, MidpointRounding.AwayFromZero), 0, reel.Strip.Length - 1);
            string visible = reel.Strip[idx];
            int seed = (ch[0] * 31) + (visible.Length > 0 ? visible[0] * 7 : 1) + activeOrder + reel.Strip.Length + 17;
            reel.Strip = BuildReplayStrip(visible, ch, replaySpins, _rising, seed);
            Spin(reel, current - idx, activeOrder);
            activeOrder++;
        }

        return IsMoving;
    }

    /// <summary>Snaps every reel to rest immediately (Reduced/Off motion). Returns true if layout changed.</summary>
    internal bool SettleAll()
    {
        bool layoutChanged = false;
        for (int i = _reels.Count - 1; i >= 0; i--)
        {
            var reel = _reels[i];
            if (reel.Exiting)
            {
                _reels.RemoveAt(i);
                layoutChanged = true;
                continue;
            }

            if (reel.Width.IsRunning)
            {
                layoutChanged = true;
            }
            reel.Strip = [reel.Char];
            reel.Position.Jump(0.0);
            reel.Width.Clear();
        }
        return layoutChanged;
    }

    /// <summary>Advances all reel landing tweens and width springs by <paramref name="dt"/> seconds.</summary>
    internal bool Step(double dt, out bool layoutChanged)
    {
        layoutChanged = false;
        bool anyMoving = false;

        for (int i = _reels.Count - 1; i >= 0; i--)
        {
            var reel = _reels[i];

            if (reel.Position.IsRunning)
            {
                if (reel.Position.Step(dt))
                {
                    anyMoving = true;
                }
            }

            if (reel.Width.IsRunning)
            {
                layoutChanged = true;
                if (reel.Width.Step(dt))
                {
                    anyMoving = true;
                }
                else if (reel.Exiting)
                {
                    _reels.RemoveAt(i);
                }
            }
            else if (reel.Exiting)
            {
                _reels.RemoveAt(i);
                layoutChanged = true;
            }
        }

        return anyMoving;
    }

    internal double SlotWidth(Reel reel, Func<string, double> measureGlyphWidth)
    {
        if (reel.Width.HasValue && (reel.Width.IsRunning || reel.Exiting))
        {
            return Math.Max(0.0, reel.Width.Value);
        }
        return measureGlyphWidth(reel.Char);
    }

    internal IReadOnlyList<string> GetReelCharacters()
    {
        var list = new string[_reels.Count];
        for (int i = 0; i < _reels.Count; i++)
        {
            list[i] = _reels[i].Char;
        }
        return list;
    }

    private Reel CreateReel(ReelKey key, string character, int order, bool animate, Func<string, double> measureGlyphWidth)
    {
        if (!animate || _initialKeys.Contains(key))
        {
            return new Reel { Key = key, Char = character, Strip = [character] };
        }

        int seed = character.Length > 0 ? character[0] + order : 1 + order;
        var strip = BuildStrip(string.Empty, character, _spins, _rising, seed);
        var reel = new Reel { Key = key, Char = character, Strip = strip };
        Spin(reel, 0.0, order);
        // A new reel grows from nothing.
        double targetW = measureGlyphWidth(character);
        reel.Width.Start(0.0, targetW, WidthSpec(order));
        return reel;
    }

    private bool Retarget(Reel reel, string character, int order, bool animate, Func<string, double> measureGlyphWidth)
    {
        bool wasExiting = reel.Exiting;
        reel.Exiting = false;

        if (string.Equals(reel.Char, character, StringComparison.Ordinal))
        {
            if (wasExiting && reel.Width.HasValue)
            {
                reel.Width.Retarget(measureGlyphWidth(character), WidthSpec(order));
                return true;
            }
            return false;
        }

        if (!animate)
        {
            reel.Char = character;
            reel.Strip = [character];
            reel.Position.Jump(0.0);
            reel.Width.Clear();
            return true;
        }

        double oldWidth = SlotWidth(reel, measureGlyphWidth);
        double current = reel.Position.Value;
        int index = Math.Clamp((int)Math.Round(current, MidpointRounding.AwayFromZero), 0, reel.Strip.Length - 1);
        string visible = reel.Strip[index];
        // Arc's seed: a blank first cell gives NaN there, which its generator turns into 1.
        int seed = visible.Length == 0 || character.Length == 0
            ? 1
            : character[0] * 31 + visible[0] * 7 + order + reel.Strip.Length;

        reel.Char = character;
        reel.Strip = BuildStrip(visible, character, _spins, _rising, seed);
        Spin(reel, current - index, order);

        double width = measureGlyphWidth(character);
        if (Math.Abs(width - oldWidth) > 0.01 || reel.Width.IsRunning)
        {
            if (reel.Width.HasValue)
            {
                if (!reel.Width.IsRunning)
                {
                    reel.Width.Jump(oldWidth);
                }
                reel.Width.Retarget(width, WidthSpec(order));
            }
            else
            {
                reel.Width.Start(oldWidth, width, WidthSpec(order));
            }
            return true;
        }

        return false;
    }

    private void Spin(Reel reel, double from, int order)
    {
        int last = reel.Strip.Length - 1;
        double duration = last == 0 ? 0.2 : SpinTimeSeconds(order);
        reel.Position.Start(from, last, duration);
    }

    private double SpinTimeSeconds(int order) => _durationSeconds + order * _staggerSeconds;

    private SpringSpec WidthSpec(int order)
        => SpringSpec.FromVisual(Math.Max(0.05, Math.Min(SpinTimeSeconds(order), 0.6)), 0.0);

    private static Reel? FindUnmatched(List<Reel> reels, ReelKey key)
    {
        for (int i = 0; i < reels.Count; i++)
        {
            var reel = reels[i];
            if (!reel.Matched && reel.Key == key)
            {
                return reel;
            }
        }
        return null;
    }

    private static bool ComputeDirection(object? rawValue, object? currentEffective, object? previousEffective)
    {
        if (rawValue is not null)
        {
            if (!IsNumber(rawValue) || !IsNumber(previousEffective))
            {
                return true;
            }
            return Convert.ToDouble(rawValue, CultureInfo.InvariantCulture) >=
                   Convert.ToDouble(previousEffective, CultureInfo.InvariantCulture);
        }

        if (currentEffective is string curStr && previousEffective is string prevStr &&
            TryParseLooseNumber(curStr, out double curNum) && TryParseLooseNumber(prevStr, out double prevNum))
        {
            return curNum >= prevNum;
        }

        return true;
    }

    private static bool TryParseLooseNumber(string text, out double number)
    {
        number = 0.0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        Span<char> buf = stackalloc char[Math.Min(text.Length, 64)];
        int len = 0;
        bool hasDigit = false;
        bool hasDot = false;
        for (int i = 0; i < text.Length && len < buf.Length; i++)
        {
            char c = text[i];
            if (c is >= '0' and <= '9')
            {
                buf[len++] = c;
                hasDigit = true;
            }
            else if (c == '.' && !hasDot)
            {
                buf[len++] = c;
                hasDot = true;
            }
            else if (c == '-' && len == 0)
            {
                buf[len++] = c;
            }
            else if (c is ',' or '$' or '€' or '£' or '¥' or '+' or '%' or ' ')
            {
                continue;
            }
            else
            {
                return false;
            }
        }

        return hasDigit && double.TryParse(buf[..len], NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }

    private static void ExtractCharacters(string text, List<string> target)
    {
        target.Clear();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            target.Add(elements.GetTextElement());
        }
    }

    private static bool IsLetterOrNumber(string character)
        => Rune.DecodeFromUtf16(character, out var rune, out _) == OperationStatus.Done &&
           (Rune.IsLetter(rune) || Rune.IsNumber(rune));

    private static string? ClassOf(string character)
    {
        if (character.Length == 0)
        {
            // Arc's includes("") is true, so a blank cell counts as a digit: a new digit reel rolls up from 0.
            return Digits;
        }
        if (character.Length != 1)
        {
            return null;
        }
        char c = character[0];
        return c is >= '0' and <= '9' ? Digits
             : c is >= 'a' and <= 'z' ? Lower
             : c is >= 'A' and <= 'Z' ? Upper
             : null;
    }

    /// <summary>The reel's cells, from what is visible now to the target (exact 1:1 with TKCode.Arc).</summary>
    internal static string[] BuildStrip(string from, string to, int spins, bool rising, int seed)
    {
        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return [to];
        }

        // The target chooses the set; a blank is only ever a starting cell.
        var set = to.Length == 0 ? null : ClassOf(to);
        if (set is null)
        {
            return [from, to];
        }

        if (ReferenceEquals(set, Digits) && ReferenceEquals(ClassOf(from), Digits))
        {
            int a = from.Length == 0 ? 0 : from[0] - '0';
            int b = to[0] - '0';
            int steps = spins * 10 + (rising ? (b - a + 10) % 10 : (a - b + 10) % 10);
            var digits = new string[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                int idx = (((a + (rising ? i : -i)) % 10) + 10) % 10;
                digits[i] = s_digitStrings[idx];
            }
            return digits;
        }

        // Deterministic shuffle, so the same change always spins the same letters.
        uint state = unchecked((uint)seed);
        if (state == 0)
        {
            state = 1;
        }
        int count = Math.Max(2, spins * 5 + 2);
        var strip = new string[count + 2];
        var table = ReferenceEquals(set, Lower) ? s_lowerStrings
                  : ReferenceEquals(set, Upper) ? s_upperStrings
                  : s_digitStrings;
        strip[0] = from;
        for (int i = 0; i < count; i++)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            strip[i + 1] = table[(int)(state / 4294967296.0 * set.Length)];
        }
        strip[count + 1] = to;
        return strip;
    }

    private static string[] BuildReplayStrip(string from, string to, int spins, bool rising, int seed)
    {
        var set = to.Length == 0 ? null : ClassOf(to);
        if (set is null)
        {
            return [from, to];
        }

        if (ReferenceEquals(set, Digits) && ReferenceEquals(ClassOf(from), Digits))
        {
            int a = from.Length == 0 ? 0 : from[0] - '0';
            int b = to[0] - '0';
            int delta = rising ? (b - a + 10) % 10 : (a - b + 10) % 10;
            int steps = Math.Max(1, spins) * 10 + delta;
            var digits = new string[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                int idx = (((a + (rising ? i : -i)) % 10) + 10) % 10;
                digits[i] = s_digitStrings[idx];
            }
            return digits;
        }

        uint state = unchecked((uint)seed);
        if (state == 0)
        {
            state = 1;
        }
        int count = Math.Max(2, Math.Max(1, spins) * 5 + 2);
        var strip = new string[count + 2];
        var table = ReferenceEquals(set, Lower) ? s_lowerStrings
                  : ReferenceEquals(set, Upper) ? s_upperStrings
                  : s_digitStrings;
        strip[0] = from;
        for (int i = 0; i < count; i++)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            strip[i + 1] = table[(int)(state / 4294967296.0 * set.Length)];
        }
        strip[count + 1] = to;
        return strip;
    }

    /// <summary>The motion blur of a reel at <paramref name="velocity"/> cells per second (Arc: 0.05 px per cell/s, at most 2.4 px).</summary>
    internal static double BlurFor(double velocity)
    {
        double amount = Math.Min(Math.Abs(velocity) * 0.05, 2.4);
        return amount < 0.15 ? 0.0 : amount;
    }

    // ---- Exact cubic-bezier(0.12, 0.8, 0.16, 1.0) landing curve --------------------------------

    private const double Bx1 = 0.12;
    private const double By1 = 0.80;
    private const double Bx2 = 0.16;
    private const double By2 = 1.00;

    private const double Ax = 1.0 - 3.0 * Bx2 + 3.0 * Bx1;
    private const double Bx = 3.0 * Bx2 - 6.0 * Bx1;
    private const double Cx = 3.0 * Bx1;

    private const double Ay = 1.0 - 3.0 * By2 + 3.0 * By1;
    private const double By = 3.0 * By2 - 6.0 * By1;
    private const double Cy = 3.0 * By1;

    internal static double EvaluateLanding(double t)
    {
        EvaluateLandingCurve(t, out double eased, out _);
        return eased;
    }

    private static double LandingCurveDerivative(double t)
    {
        EvaluateLandingCurve(t, out _, out double slope);
        return slope;
    }

    private static void EvaluateLandingCurve(double t, out double eased, out double slope)
    {
        if (t <= 0.0)
        {
            eased = 0.0;
            slope = Cy / Cx;
            return;
        }
        if (t >= 1.0)
        {
            eased = 1.0;
            slope = 0.0;
            return;
        }

        double lo = 0.0;
        double hi = 1.0;
        double u = t;

        for (int i = 0; i < 8; i++)
        {
            double x = ((Ax * u + Bx) * u + Cx) * u - t;
            if (Math.Abs(x) < 1e-7)
            {
                break;
            }
            if (x < 0.0) lo = u;
            else hi = u;

            double dx = (3.0 * Ax * u + 2.0 * Bx) * u + Cx;
            if (Math.Abs(dx) < 1e-6)
            {
                u = 0.5 * (lo + hi);
            }
            else
            {
                double next = u - x / dx;
                u = (next > lo && next < hi) ? next : 0.5 * (lo + hi);
            }
        }

        eased = ((Ay * u + By) * u + Cy) * u;
        if (eased < 0.0) eased = 0.0;
        else if (eased > 1.0) eased = 1.0;

        double dxdu = (3.0 * Ax * u + 2.0 * Bx) * u + Cx;
        double dydu = (3.0 * Ay * u + 2.0 * By) * u + Cy;
        slope = dxdu > 1e-6 ? Math.Max(0.0, dydu / dxdu) : 0.0;
    }
}

/// <summary>
/// Zero-allocation per-frame retained <see cref="DrawingSurface"/> renderer for <see cref="SlotText"/>,
/// caching single-glyph <see cref="TextLayout"/> instances, quantized motion-blur <see cref="Filter"/>
/// buckets, and the vertical edge-fade <see cref="LinearGradientBrush"/> mask.
/// </summary>
internal sealed class SlotTextRenderer
{
    private const string NoBreakSpace = "\u00A0";
    private const int BlurBucketCount = 24;

    private static readonly string[] s_defaultFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Filter[] s_blurBuckets = BuildBlurBuckets();

    private readonly Dictionary<string, TextLayout> _glyphs = new(32, StringComparer.Ordinal);
    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private float _lastFontSize = float.NaN;
    private int _lastFontWeight;
    private float _lastLetterSpacing = float.NaN;
    private bool _lastTabular = true;
    private IReadOnlyList<string> _cachedFamilies = s_defaultFonts;
    private ParagraphStyle? _cachedParaStyle;
    private float _baseline;

    // Cached vertical DstIn opacity mask for moving reels (rebuilt only when geometry changes)
    private Paint _maskPaint;
    private bool _hasMaskPaint;
    private float _maskTop = float.NaN;
    private float _maskBottom = float.NaN;
    private float _maskEdge = float.NaN;

    internal float Baseline => _baseline;

    private static Filter[] BuildBlurBuckets()
    {
        var buckets = new Filter[BlurBucketCount];
        for (int i = 0; i < BlurBucketCount; i++)
        {
            // Buckets represent blur amounts 0.15..2.4 px (sigma = radius)
            float radius = 0.15f + (i / (float)(BlurBucketCount - 1)) * (2.4f - 0.15f);
            buckets[i] = new Filter(FilterOperation.Blur(radius));
        }
        return buckets;
    }

    private static Filter? GetBlurFilter(double blur)
    {
        if (blur < 0.15)
        {
            return null;
        }
        double norm = Math.Clamp((blur - 0.15) / (2.4 - 0.15), 0.0, 1.0);
        int idx = Math.Clamp((int)Math.Round(norm * (BlurBucketCount - 1)), 0, BlurBucketCount - 1);
        return s_blurBuckets[idx];
    }

    internal double MeasureGlyphWidthCached(string cell)
    {
        if (string.IsNullOrEmpty(cell))
        {
            return 0.0;
        }
        if (_lastTextEngine is not null && _cachedParaStyle is not null)
        {
            return GetGlyph(_lastTextEngine, cell).Width;
        }
        float fallbackEm = float.IsFinite(_lastFontSize) && _lastFontSize > 0.5f ? _lastFontSize : 16f;
        return fallbackEm * 0.6;
    }

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        SlotTextEngine engine,
        bool tabular,
        double lineHeightEm)
    {
        EnsureStyle(textEngine, style, tokens, tabular);

        float em = _lastFontSize;
        float lineHeight = (float)(Math.Max(0.5, lineHeightEm) * em);
        double totalWidth = 0.0;

        var reels = engine.Reels;
        for (int i = 0; i < reels.Count; i++)
        {
            totalWidth += SlotWidth(textEngine, reels[i]);
        }

        return new Size(MathF.Max(1f, MathF.Ceiling((float)totalWidth)), MathF.Max(1f, MathF.Ceiling(lineHeight)));
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        SlotTextEngine engine,
        bool tabular,
        double lineHeightEm,
        double cellPitchEm,
        double windowInsetYEm,
        double windowInsetXEm,
        double edgeFadeEm)
    {
        if (contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        EnsureStyle(textEngine, style, tokens, tabular);

        Color fg = ResolveForeground(style, tokens);
        var fgPaint = new Paint(fg);

        float em = _lastFontSize;
        float line = (float)(Math.Max(0.5, lineHeightEm) * em);
        float pitch = (float)(Math.Max(0.5, cellPitchEm) * em);
        float insetX = (float)(Math.Max(0.0, windowInsetXEm) * em);
        float insetY = (float)(Math.Max(0.0, windowInsetYEm) * em);

        float originX = contentBox.X;
        float originY = contentBox.Y + MathF.Max(0f, (contentBox.Height - line) * 0.5f);
        float x = originX;

        var reels = engine.Reels;
        for (int i = 0; i < reels.Count; i++)
        {
            var reel = reels[i];
            float width = (float)SlotWidth(textEngine, reel);
            if (width > 0.01f)
            {
                var window = new Rect(x - insetX, originY - insetY, width + 2f * insetX, line + 2f * insetY);
                dc.Save();
                dc.ClipRect(window);

                if (reel.Position.IsRunning)
                {
                    // Fade and motion blur exist only while a reel moves; settled reels pay zero layer cost.
                    EnsureMaskPaint(window.Top, window.Bottom, lineHeightEm, windowInsetYEm, edgeFadeEm);
                    var blurFilter = GetBlurFilter(SlotTextEngine.BlurFor(reel.Position.Velocity));

                    dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, window, blurFilter));
                    DrawCells(dc, textEngine, reel, reel.Position.Value, x, width, originY, line, pitch, insetY, fgPaint);
                    if (_hasMaskPaint)
                    {
                        dc.PushLayer(new LayerOptions(1f, BlendMode.DstIn, window));
                        dc.FillRect(window, _maskPaint);
                        dc.PopLayer();
                    }
                    dc.PopLayer();
                }
                else
                {
                    DrawCells(dc, textEngine, reel, reel.Position.Value, x, width, originY, line, pitch, insetY, fgPaint);
                }

                dc.Restore();
            }

            x += width;
        }
    }

    private void DrawCells(
        DrawingContext dc,
        TextEngine textEngine,
        SlotTextEngine.Reel reel,
        double position,
        float x,
        float width,
        float originY,
        float line,
        float pitch,
        float insetY,
        in Paint fgPaint)
    {
        var strip = reel.Strip;
        int low = Math.Max(0, (int)Math.Floor(position) - 1);
        int high = Math.Min(strip.Length - 1, (int)Math.Ceiling(position) + 1);

        for (int index = low; index <= high; index++)
        {
            string cell = strip[index];
            if (cell.Length == 0)
            {
                continue;
            }

            var glyph = GetGlyph(textEngine, cell);
            float top = originY + (float)((index - position) * pitch) + (line - glyph.Height) * 0.5f;
            if (top + glyph.Height < originY - insetY || top > originY + line + insetY)
            {
                continue;
            }

            float left = x + (width - glyph.Width) * 0.5f;
            glyph.Paint(dc, new Point(left, top), fgPaint);
        }
    }

    private double SlotWidth(TextEngine textEngine, SlotTextEngine.Reel reel)
    {
        if (reel.Width.HasValue && (reel.Width.IsRunning || reel.Exiting))
        {
            return Math.Max(0.0, reel.Width.Value);
        }
        return reel.Char.Length == 0 ? 0.0 : GetGlyph(textEngine, reel.Char).Width;
    }

    private void EnsureMaskPaint(float top, float bottom, double lineHeightEm, double windowInsetYEm, double edgeFadeEm)
    {
        float edge = (float)Math.Clamp(edgeFadeEm / Math.Max(0.01, lineHeightEm + 2.0 * windowInsetYEm), 0.0, 0.5);
        if (_hasMaskPaint &&
            MathF.Abs(_maskTop - top) <= 0.05f &&
            MathF.Abs(_maskBottom - bottom) <= 0.05f &&
            MathF.Abs(_maskEdge - edge) <= 0.001f)
        {
            return;
        }

        _maskTop = top;
        _maskBottom = bottom;
        _maskEdge = edge;

        if (edge <= 0.001f)
        {
            _hasMaskPaint = false;
            return;
        }

        var transparent = Color.FromRgba(0, 0, 0, 0);
        var opaque = Color.Black;
        var stops = new GradientStop[]
        {
            new(0f, transparent),
            new(edge, opaque),
            new(1f - edge, opaque),
            new(1f, transparent),
        };
        var brush = new LinearGradientBrush(new Point(0f, top), new Point(0f, bottom), stops);
        _maskPaint = new Paint(brush);
        _hasMaskPaint = true;
    }

    private void EnsureStyle(TextEngine engine, ComputedStyle? style, ArcDesignTokens tokens, bool tabular)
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
            _lastTabular == tabular &&
            _cachedParaStyle is not null)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeightVal;
        _lastLetterSpacing = letterSpacing;
        _lastTabular = tabular;

        _cachedFamilies = ExtractFontFamilies(style);

        var textStyle = new TextStyle
        {
            FontFamilies = _cachedFamilies,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeightVal),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            Features = tabular ? s_tabularFeatures : null,
        };
        _cachedParaStyle = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };
        _glyphs.Clear();

        var sample = GetGlyph(engine, "0");
        _baseline = float.IsFinite(sample.FirstBaseline) && sample.FirstBaseline > 0f
            ? sample.FirstBaseline
            : fontSize * 0.85f;
    }

    private TextLayout GetGlyph(TextEngine engine, string cell)
    {
        string key = cell == " " ? NoBreakSpace : cell;
        if (!_glyphs.TryGetValue(key, out var glyph))
        {
            if (_glyphs.Count >= 128)
            {
                _glyphs.Clear();
            }
            glyph = engine.CreateLayout(key, _cachedParaStyle!, float.PositiveInfinity);
            _glyphs[key] = glyph;
        }
        return glyph;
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
            if (resolved.A > 0f)
            {
                return resolved;
            }
        }
        return tokens.Foreground;
    }
}
