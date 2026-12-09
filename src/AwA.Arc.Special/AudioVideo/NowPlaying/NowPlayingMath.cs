using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// The two layouts of <see cref="NowPlaying"/> matching official Arc <c>NowPlayingLayout</c> 1:1:
/// the 64 px mini bar and the 410.8 px full player inside a shell at most 336 px wide.
/// Rectangles are in the shell's inner coordinates (inside its 1 px border), so the mini artwork sits at
/// (10, 10) and the full artwork at (12, 11). Both layouts are computed at once so shared parts
/// (artwork, play, next) fly cleanly between them.
/// </summary>
internal readonly record struct NowPlayingLayout(
    double ShellWidth,
    bool IsCompact,
    double MiniHeight,
    double FullHeight,
    Rect MiniArt,
    Rect MiniMain,
    Rect MiniLevels,
    Rect MiniPlay,
    Rect MiniNext,
    Rect MiniProgress,
    Rect FullArt,
    Rect Collapse,
    Rect Info,
    Rect Wave,
    Rect Times,
    Rect Previous,
    Rect FullPlay,
    Rect FullNext)
{
    public const double MaxShellWidth = 336;
    public const double MiniShellHeight = 64;
    public const double MiniPadding = 10;
    public const double MiniGap = 10;
    public const double MiniArtSize = 44;
    public const double MiniButtonSize = 40;
    public const double LevelsWidth = 13;
    public const double LevelsHeight = 14;
    public const double LevelsMarginRight = 4;
    public const double FullPaddingX = 12;
    public const double FullPaddingTop = 11;
    public const double FullPaddingBottom = 14;
    public const double FullRowGap = 12;
    public const double FullArtHeight = 192;
    public const double InfoHeight = 46;
    public const double TextInset = 4;
    public const double WaveHeight = 36;
    public const double TimesGap = 6;
    public const double TimesHeight = 16.8;
    public const double CollapseSize = 34;
    public const double CollapseInset = 10;
    public const double PlaySize = 52;
    public const double SkipSize = 44;
    public const double ControlsGap = 28;
    public const double MiniRadius = 22;
    public const double FullRadius = 30;
    public const double MiniClipRadius = 21;
    public const double FullClipRadius = 29;
    public const double MiniArtRadius = 12;
    public const double FullArtRadius = 20;
    public const double ArtInset = 10;
    public const double Border = 1;
    public const double CompactViewport = 360;

    /// <summary>The shell width for the room available: 336 or less (<c>min(100%, 21rem)</c>).</summary>
    public static double ShellWidthFor(double available) =>
        double.IsFinite(available) ? Math.Max(0, Math.Min(available, MaxShellWidth)) : MaxShellWidth;

    /// <summary>Computes both layouts for <paramref name="shellWidth"/>; compact drops the mini next button.</summary>
    public static NowPlayingLayout Compute(double shellWidth, bool compact)
    {
        double w = Math.Max(0, shellWidth - 2 * Border);

        // Mini: 44 | 1fr | levels (13 + 4) | 40 | 40, gap 10, padding 10; compact drops the last column.
        var miniArt = R(MiniPadding, MiniPadding, MiniArtSize, MiniArtSize);
        double buttonY = MiniPadding + (MiniArtSize - MiniButtonSize) / 2.0;
        double nextX = w - MiniPadding - MiniButtonSize;
        double playX = compact ? nextX : nextX - MiniGap - MiniButtonSize;
        var miniNext = compact ? default : R(nextX, buttonY, MiniButtonSize, MiniButtonSize);
        var miniPlay = R(playX, buttonY, MiniButtonSize, MiniButtonSize);
        double levelsX = playX - MiniGap - (LevelsWidth + LevelsMarginRight);
        var miniLevels = R(levelsX, MiniPadding + (MiniArtSize - LevelsHeight) / 2.0, LevelsWidth, LevelsHeight);
        double mainX = miniArt.Right + MiniGap;
        var miniMain = R(mainX, MiniPadding, Math.Max(0, levelsX - MiniGap - mainX), MiniArtSize);
        // Progress line sits at the bottom of the inner box (62..64), clipped at rest and revealed during morph.
        var miniProgress = R(18, MiniShellHeight - 2, Math.Max(0, w - 36), 2);

        // Full: artwork, info, waveform with times, controls; 12 between rows.
        double artWidth = Math.Max(0, w - 2 * FullPaddingX);
        var fullArt = R(FullPaddingX, FullPaddingTop, artWidth, FullArtHeight);
        var collapse = R(fullArt.Right - CollapseInset - CollapseSize, fullArt.Y + CollapseInset, CollapseSize, CollapseSize);
        double textX = FullPaddingX + TextInset;
        double textWidth = Math.Max(0, artWidth - 2 * TextInset);
        var info = R(textX, fullArt.Bottom + FullRowGap, textWidth, InfoHeight);
        var wave = R(textX, info.Bottom + FullRowGap, textWidth, WaveHeight);
        var times = R(textX, wave.Bottom + TimesGap, textWidth, TimesHeight);
        double rowY = wave.Y + WaveHeight + TimesGap + TimesHeight + FullRowGap;
        double cluster = 2 * SkipSize + PlaySize + 2 * ControlsGap;
        double startX = FullPaddingX + (artWidth - cluster) / 2.0;
        double skipY = rowY + (PlaySize - SkipSize) / 2.0;
        var previous = R(startX, skipY, SkipSize, SkipSize);
        var fullPlay = R(previous.Right + ControlsGap, rowY, PlaySize, PlaySize);
        var fullNext = R(fullPlay.Right + ControlsGap, skipY, SkipSize, SkipSize);
        double fullHeight = Border + rowY + PlaySize + FullPaddingBottom;

        return new NowPlayingLayout(
            shellWidth, compact, MiniShellHeight, fullHeight,
            miniArt, miniMain, miniLevels, miniPlay, miniNext, miniProgress,
            fullArt, collapse, info, wave, times, previous, fullPlay, fullNext);
    }

    /// <summary>The morph progress for a shell height: 0 at mini bar, 1 at full player (overshoot passes through).</summary>
    public double Progress(double height)
    {
        double span = FullHeight - MiniHeight;
        return span > 0 ? (height - MiniHeight) / span : 0;
    }

    /// <summary>The shell's corner radius at progress <paramref name="p"/>: 22 to 30.</summary>
    public static double RadiusAt(double p) => Math.Max(0, MiniRadius + (FullRadius - MiniRadius) * p);

    /// <summary>The inner clip radius at progress <paramref name="p"/>: 21 to 29.</summary>
    public static double ClipRadiusAt(double p) => Math.Max(0, MiniClipRadius + (FullClipRadius - MiniClipRadius) * p);

    /// <summary>The artwork corner radius at progress <paramref name="p"/>: 12 to 20.</summary>
    public static double ArtRadiusAt(double p) => Math.Max(0, MiniArtRadius + (FullArtRadius - MiniArtRadius) * p);

    /// <summary>Linear interpolation of two rectangles.</summary>
    public static Rect Lerp(Rect a, Rect b, double p) => R(
        a.X + (b.X - a.X) * p,
        a.Y + (b.Y - a.Y) * p,
        Math.Max(0, a.Width + (b.Width - a.Width) * p),
        Math.Max(0, a.Height + (b.Height - a.Height) * p));

    private static Rect R(double x, double y, double w, double h) => new((float)x, (float)y, (float)w, (float)h);
}

/// <summary>Time text formatting matching official Arc <c>NowPlayingFormat</c>: m:ss without leading zero.</summary>
internal static class NowPlayingFormat
{
    public static string Clock(int seconds)
    {
        seconds = Math.Max(0, seconds);
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    public static string Elapsed(double position) => Clock(Floor(position));

    public static string Remaining(double position, double duration, string sign) =>
        sign + Clock(Floor(duration) - Floor(position));

    public static string ValueText(double position, double duration, string pattern) =>
        NowPlayingLabels.Format(pattern, Elapsed(position), Clock(Floor(duration)));

    public static int Floor(double seconds) => double.IsFinite(seconds) ? (int)Math.Floor(Math.Max(0, seconds)) : 0;
}

/// <summary>
/// Deterministic waveform peak generator matching official Arc <c>NowPlayingPeaks</c> 1:1:
/// 54 bars from 0.16 to 0.98 seeded by FNV-1a + mulberry32, 3-tap smoothed with a soft-ended envelope,
/// plus linear resampling for caller-supplied peak lists.
/// </summary>
internal static class NowPlayingPeaks
{
    public const int DefaultCount = 54;

    public static double[] Generate(string id, int count = DefaultCount)
    {
        count = Math.Max(1, count);
        uint state = Hash(id);
        var random = new double[count];
        for (int i = 0; i < count; i++)
        {
            random[i] = Next(ref state);
        }
        var peaks = new double[count];
        for (int i = 0; i < count; i++)
        {
            double smooth = (random[Math.Max(0, i - 1)] + 2.0 * random[i] + random[Math.Min(count - 1, i + 1)]) / 4.0;
            double factor = 0.5 + 1.0 * smooth;
            double envelope = 0.17 + 0.55 * Math.Pow(Math.Sin(Math.PI * (i + 0.5) / count), 0.8);
            peaks[i] = Math.Clamp(envelope * factor, 0.16, 0.98);
        }
        return peaks;
    }

    /// <summary>Fits <paramref name="source"/> to <paramref name="count"/> bars via linear resampling clamped to 0..1.</summary>
    public static double[] Resample(IReadOnlyList<double> source, int count)
    {
        count = Math.Max(1, count);
        var result = new double[count];
        if (source.Count == 0)
        {
            return result;
        }
        for (int i = 0; i < count; i++)
        {
            double at = count == 1 ? 0.0 : i * (source.Count - 1) / (double)(count - 1);
            int lo = (int)Math.Floor(at);
            int hi = Math.Min(source.Count - 1, lo + 1);
            double f = at - lo;
            double v = source[lo] + (source[hi] - source[lo]) * f;
            result[i] = double.IsFinite(v) ? Math.Clamp(v, 0.0, 1.0) : 0.0;
        }
        return result;
    }

    /// <summary>FNV-1a hash over UTF-16 code units.</summary>
    internal static uint Hash(string id)
    {
        uint h = 2166136261u;
        if (id is not null)
        {
            for (int i = 0; i < id.Length; i++)
            {
                h ^= id[i];
                h *= 16777619u;
            }
        }
        return h;
    }

    /// <summary>mulberry32 PRNG matching official Arc bit-for-bit.</summary>
    private static double Next(ref uint state)
    {
        unchecked
        {
            state += 0x6D2B79F5u;
            uint t = state;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}

/// <summary>
/// Pull-to-collapse gesture physics on the full player's artwork matching official Arc <c>NowPlayingPull</c> 1:1.
/// </summary>
internal static class NowPlayingPull
{
    public const double Follow = 0.6;
    public const double UpDimension = 200;
    public const double UpFactor = 0.2;
    public const double CloseOffset = 70;
    public const double CloseVelocity = 600;

    /// <summary>The spring back to rest (ω 13.1, ζ 0.75; overshoot about 3%).</summary>
    public static readonly SpringSpec ReturnSpring = SpringSpec.FromVisual(0.4, 0.25);

    public static double Offset(double dy) =>
        dy >= 0 ? Follow * dy : -RubberBand.Apply(-dy, UpDimension, UpFactor);

    public static bool ShouldClose(double offset, double velocityY) =>
        offset > CloseOffset || (offset > 0 && velocityY >= CloseVelocity);
}

/// <summary>
/// Built-in playback clock matching official Arc <c>NowPlayingClock</c> 1:1.
/// Moves 1 s/s while playing, accepts host <see cref="Correct"/> updates unless frozen by a scrub,
/// and reports end-of-track transitions.
/// </summary>
internal sealed class NowPlayingClock
{
    private double _position;
    private double _duration;

    public double Position => _position;

    public double Duration => _duration;

    public bool IsFrozen { get; set; }

    public void Load(double duration)
    {
        _duration = double.IsFinite(duration) ? Math.Max(0, duration) : 0;
        _position = 0;
    }

    public bool Advance(double dt)
    {
        if (IsFrozen || _duration <= 0 || !(dt > 0))
        {
            return false;
        }
        double before = _position;
        _position = Math.Min(_duration, _position + dt);
        return before < _duration && _position >= _duration;
    }

    public void Seek(double seconds) =>
        _position = double.IsFinite(seconds) ? Math.Clamp(seconds, 0, _duration) : _position;

    public bool Correct(double seconds)
    {
        if (IsFrozen)
        {
            return false;
        }
        Seek(seconds);
        return true;
    }
}

/// <summary>Official Arc <c>NowPlayingMotion</c> springs, durations, and exact cubic-bezier easings.</summary>
internal static class NowPlayingMotion
{
    /// <summary>Shell opening spring (ω 11.34, ζ 0.9; 0.15% overshoot).</summary>
    public static readonly SpringSpec Expand = SpringSpec.FromVisual(0.46, 0.1);

    /// <summary>Shell folding spring (ω 11.3, ζ 1).</summary>
    public static readonly SpringSpec Collapse = SpringSpec.FromVisual(0.46, 0);

    /// <summary>k=400, c=40 (ω=20, ζ=1): incoming play/pause glyph and waveform scrub stretch.</summary>
    public static readonly SpringSpec Firm = SpringSpec.FromPhysical(400, 40);

    /// <summary>Smooth spring (visual 0.4, bounce 0): artwork slide, pull close return, restart glide.</summary>
    public static readonly SpringSpec Smooth = ArcMotionPresets.Smooth;

    public const double ReducedShellSec = 0.16;
    public const double ExitSec = 0.10;
    public const double ReducedExitSec = 0.12;
    public const double EnterSec = 0.24;
    public const double FadeSec = 0.24;
    public const double GlyphOutSec = 0.12;

    /// <summary>CSS <c>ease-out</c> (0, 0, 0.58, 1).</summary>
    public static double EaseOut(double t) => CubicBezier(0.0, 0.0, 0.58, 1.0, t);

    /// <summary>CSS <c>ease-in-out</c> (0.42, 0, 0.58, 1).</summary>
    public static double EaseInOut(double t) => CubicBezier(0.42, 0.0, 0.58, 1.0, t);

    /// <summary><c>ArcEasings.Enter</c> (0.16, 1, 0.3, 1).</summary>
    public static double EnterEase(double t) => CubicBezier(0.16, 1.0, 0.30, 1.0, t);

    /// <summary><c>ArcEasings.Exit</c> (0.7, 0, 0.84, 0).</summary>
    public static double ExitEase(double t) => CubicBezier(0.70, 0.0, 0.84, 0.0, t);

    /// <summary><c>ArcEasings.Standard</c> (0.22, 1, 0.36, 1).</summary>
    public static double StandardEase(double t) => CubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Solves 1D cubic Bézier easing with Newton-Raphson + bisection fallback.</summary>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;

        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double xt = ((ax * t + bx) * t + cx) * t - x;
            if (Math.Abs(xt) < 1e-6) break;
            double dxt = (3.0 * ax * t + 2.0 * bx) * t + cx;
            if (Math.Abs(dxt) < 1e-6) break;
            t -= xt / dxt;
        }

        if (t < 0.0 || t > 1.0)
        {
            double lo = 0.0, hi = 1.0;
            t = x;
            for (int i = 0; i < 16; i++)
            {
                double xt = ((ax * t + bx) * t + cx) * t;
                if (Math.Abs(xt - x) < 1e-6) break;
                if (x > xt) lo = t;
                else hi = t;
                t = 0.5 * (lo + hi);
            }
        }

        return ((ay * t + by) * t + cy) * t;
    }
}

/// <summary>Accent-independent OKLCH colors matching official Arc <c>NowPlayingToken</c>.</summary>
internal static class NowPlayingColors
{
    public static readonly Color CollapseFill = Oklch.ToColor(0.15, 0, 0, 0.42);
    public static readonly Color CollapseHoverFill = Oklch.ToColor(0.15, 0, 0, 0.56);
    public static readonly Color CollapseGlyph = Oklch.ToColor(0.98, 0, 0, 1);

    public static Color WaveUnplayed(ArcDesignTokens tokens) => Oklch.WithAlpha(tokens.Foreground, 0.16);

    public static Color PlayPressed(ArcDesignTokens tokens) => Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14);
}
