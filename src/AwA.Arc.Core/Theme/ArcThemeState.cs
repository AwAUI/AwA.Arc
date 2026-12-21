using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using AwAUI;

namespace AwA.Arc;

/// <summary>Immutable theme configuration for an Arc application or scope.</summary>
public sealed record ArcThemeState
{
    public static ArcThemeState Default { get; } = new();

    public ArcAppearance Appearance { get; init; } = ArcAppearance.Light;
    public ArcAccentPreset AccentPreset { get; init; } = ArcAccentPreset.Neutral;
    public Color? AccentSeed { get; init; }
    public ArcDensity Density { get; init; } = ArcDensity.Comfortable;
    public ArcMotionLevel MotionLevel { get; init; } = ArcMotionLevel.Full;
    public ArcContrastMode ContrastMode { get; init; } = ArcContrastMode.Standard;
    public ArcTextDirection Direction { get; init; } = ArcTextDirection.Auto;
    public double? CornerFactor { get; init; }
    public ImmutableDictionary<string, string> CssOverrides { get; init; } = ImmutableDictionary<string, string>.Empty;

    private readonly record struct TokenCacheKey(
        ArcAppearance Appearance,
        ArcAccentPreset AccentPreset,
        Color? AccentSeed,
        ArcDensity Density,
        ArcContrastMode ContrastMode,
        double? CornerFactor);

    private static readonly ConcurrentDictionary<TokenCacheKey, ArcDesignTokens> s_tokenCache = new();

    /// <summary>Computes (or returns cached) semantic Arc tokens for this state.</summary>
    public ArcDesignTokens ResolveTokens()
    {
        var key = new TokenCacheKey(Appearance, AccentPreset, AccentSeed, Density, ContrastMode, CornerFactor);
        if (s_tokenCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var computed = ArcDesignTokens.Compute(this);
        if (s_tokenCache.Count > 64)
        {
            s_tokenCache.Clear();
        }
        s_tokenCache[key] = computed;
        return computed;
    }
}

/// <summary>Fluent builder for mutating an <see cref="ArcThemeState"/>.</summary>
public sealed class ArcThemeBuilder
{
    private ArcAppearance _appearance;
    private ArcAccentPreset _accentPreset;
    private Color? _accentSeed;
    private ArcDensity _density;
    private ArcMotionLevel _motionLevel;
    private ArcContrastMode _contrastMode;
    private ArcTextDirection _direction;
    private double? _cornerFactor;
    private readonly Dictionary<string, string> _overrides;

    public ArcThemeBuilder(ArcThemeState? initial = null)
    {
        var s = initial ?? ArcThemeState.Default;
        _appearance = s.Appearance;
        _accentPreset = s.AccentPreset;
        _accentSeed = s.AccentSeed;
        _density = s.Density;
        _motionLevel = s.MotionLevel;
        _contrastMode = s.ContrastMode;
        _direction = s.Direction;
        _cornerFactor = s.CornerFactor;
        _overrides = new Dictionary<string, string>(s.CssOverrides, StringComparer.Ordinal);
    }

    public ArcThemeBuilder Appearance(ArcAppearance appearance) { _appearance = appearance; return this; }
    public ArcThemeBuilder Dark(bool isDark = true) => Appearance(isDark ? ArcAppearance.Dark : ArcAppearance.Light);
    public ArcThemeBuilder Light() => Appearance(ArcAppearance.Light);

    public ArcThemeBuilder Accent(ArcAccentPreset preset)
    {
        _accentPreset = preset;
        _accentSeed = null;
        return this;
    }

    public ArcThemeBuilder Accent(Color customSeed)
    {
        _accentSeed = customSeed;
        return this;
    }

    public ArcThemeBuilder Accent(string hex) => Accent(Color.Parse(hex));

    public ArcThemeBuilder Density(ArcDensity density) { _density = density; return this; }
    public ArcThemeBuilder Compact(bool compact = true) => Density(compact ? ArcDensity.Compact : ArcDensity.Comfortable);

    public ArcThemeBuilder Motion(ArcMotionLevel level) { _motionLevel = level; return this; }

    /// <summary>Sets the contrast mode (<see cref="ArcContrastMode.Standard"/> or <see cref="ArcContrastMode.High"/>).</summary>
    public ArcThemeBuilder Contrast(ArcContrastMode mode) { _contrastMode = mode; return this; }

    /// <summary>Enables or disables global high-contrast mode.</summary>
    public ArcThemeBuilder HighContrast(bool highContrast = true)
        => Contrast(highContrast ? ArcContrastMode.High : ArcContrastMode.Standard);

    /// <summary>Sets the text direction override (<see cref="ArcTextDirection.Auto"/>, <see cref="ArcTextDirection.Ltr"/>, or <see cref="ArcTextDirection.Rtl"/>).</summary>
    public ArcThemeBuilder Direction(ArcTextDirection direction) { _direction = direction; return this; }

    /// <summary>Switches between RTL (<see langword="true"/>) and LTR (<see langword="false"/>) text direction.</summary>
    public ArcThemeBuilder Rtl(bool rtl = true)
        => Direction(rtl ? ArcTextDirection.Rtl : ArcTextDirection.Ltr);

    public ArcThemeBuilder CornerScale(double? factor)
    {
        if (factor.HasValue && (!double.IsFinite(factor.Value) || factor.Value < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(factor), "Corner scale factor must be finite and non-negative.");
        }
        _cornerFactor = factor;
        return this;
    }

    public ArcThemeBuilder CssVariable(string name, string value)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("CSS variable name cannot be empty.", nameof(name));
        }
        _overrides[name.StartsWith("--", StringComparison.Ordinal) ? name : "--" + name] = value;
        return this;
    }

    public ArcThemeBuilder ClearCssVariables()
    {
        _overrides.Clear();
        return this;
    }

    public ArcThemeState Build() => new()
    {
        Appearance = _appearance,
        AccentPreset = _accentPreset,
        AccentSeed = _accentSeed,
        Density = _density,
        MotionLevel = _motionLevel,
        ContrastMode = _contrastMode,
        Direction = _direction,
        CornerFactor = _cornerFactor,
        CssOverrides = _overrides.ToImmutableDictionary(StringComparer.Ordinal),
    };
}
