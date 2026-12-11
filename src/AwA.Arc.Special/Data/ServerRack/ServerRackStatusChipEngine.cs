using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

internal enum ServerRackChipTone
{
    Ok,
    Warn,
    Busy,
}

/// <summary>
/// Allocation-light <see cref="TextLayout"/> cache shared by <see cref="ServerRackStageEngine"/> and
/// <see cref="ServerRackStatusChipEngine"/>. Layouts are color-independent because <see cref="TextLayout.Paint"/>
/// applies the ink color dynamically at draw time.
/// </summary>
internal sealed class ServerRackTextCache
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private readonly Dictionary<CacheKey, TextLayout> _cache = new(192);
    private TextEngine? _engine;

    private readonly record struct CacheKey(
        string Text,
        int SizeDeci,
        bool Medium,
        bool Tabular,
        int MaxWidthPx);

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        bool medium = false,
        bool tabular = false,
        float maxWidth = float.PositiveInfinity)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _cache.Clear();
            _engine = engine;
        }
        if (_cache.Count > 512)
        {
            _cache.Clear();
        }
        int widthKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Round(maxWidth)) : -1;
        var key = new CacheKey(text, (int)MathF.Round(fontSize * 10f), medium, tabular, widthKey);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = fontSize,
            FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            Ellipsis = widthKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, widthKey > 0 ? widthKey : float.PositiveInfinity);
        _cache[key] = layout;
        return layout;
    }

    public static void Paint(DrawingContext dc, TextLayout layout, float x, float y, Color color, float opacity = 1f)
    {
        if (opacity <= 0.001f || color.A <= 0f)
        {
            return;
        }
        Color effective = opacity >= 0.999f ? color : new Color(color.R, color.G, color.B, color.A * opacity);
        layout.Paint(dc, new Point(x, y), new Paint(effective));
    }

    public void Clear() => _cache.Clear();
}

/// <summary>
/// Header status pill + live kW power draw renderer for <see cref="ServerRack"/>.
/// Pairs a tone-colored Lucide icon with a tabular status count, animates width on text changes (580ms),
/// rises/fades updated text (480ms), pops with an expanding ring when all units recover (560ms / 800ms),
/// shakes when a fault is raised (420ms), spins the icon while restarting, and paints the live kW draw underneath —
/// all inside a single retained <see cref="AwAUI.UI.DrawingSurface"/> with zero DOM rebuilds.
/// </summary>
internal sealed class ServerRackStatusChipEngine
{
    private const float PillHeight = 28f;
    private const float PadLeft = 8f;
    private const float PadRight = 12f;
    private const float IconSize = 16f;
    private const float Gap = 6f;
    private const float DrawGap = 4f;
    private const float SurfaceHeight = 48f;

    private static readonly Stroke s_iconStroke = new(1.75f / (IconSize / 24f), StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new(1.5f);
    private static readonly double[] s_shakeKeys = [0, -3, 3, -2, 1, 0];

    private readonly ServerRackTextCache _textCache = new();
    private ServerRackChipTone _tone = ServerRackChipTone.Ok;
    private string _text = "All 8 healthy";
    private string _drawText = string.Empty;
    private int _lastDrawCentiKw = int.MinValue;

    private Color _successColor = Oklch.ToColor(0.62, 0.17, 145);
    private Color _warningColor = Oklch.ToColor(0.75, 0.16, 75);
    private Color _accentColor = Oklch.ToColor(0.60, 0.18, 255);
    private Color _foregroundColor = Color.Black;
    private Color _mutedColor = Oklch.ToColor(0.50, 0, 0);
    private float _fontSizeSM = 14f;
    private float _fontSizeXS = 12f;

    // Live animation state
    private Color _currentToneColor;
    private bool _toneInitialized;
    private double _currentTextWidth;
    private double _targetTextWidth;
    private double _widthStart;
    private double _widthElapsed = 1.0;
    private double _textEnterElapsed = 1.0;
    private double _popElapsed = -1.0;
    private double _ringElapsed = -1.0;
    private double _shakeElapsed = -1.0;
    private double _spinAngle;
    private bool _pendingWidthSync;

    public float Height => SurfaceHeight;
    public ServerRackChipTone Tone => _tone;
    public string StatusText => _text;
    public string PowerDrawText => _drawText;

    public bool Configure(
        ServerRackChipTone tone,
        string text,
        Color successColor,
        Color warningColor,
        Color accentColor,
        Color foregroundColor,
        Color mutedColor,
        float fontSizeSM,
        float fontSizeXS,
        bool animate,
        bool fullMotion)
    {
        var toneChanged = _toneInitialized && tone != _tone;
        var textChanged = !string.Equals(_text, text, StringComparison.Ordinal);

        _successColor = successColor;
        _warningColor = warningColor;
        _accentColor = accentColor;
        _foregroundColor = foregroundColor;
        _mutedColor = mutedColor;
        _fontSizeSM = fontSizeSM;
        _fontSizeXS = fontSizeXS;
        _tone = tone;
        _text = text;

        var doAnim = animate && fullMotion;

        if (!_toneInitialized)
        {
            _currentToneColor = TargetToneColor();
            _toneInitialized = true;
        }
        else if (!doAnim)
        {
            _currentToneColor = TargetToneColor();
        }

        if (textChanged)
        {
            _pendingWidthSync = true;
            if (doAnim)
            {
                _textEnterElapsed = 0.0;
            }
            else
            {
                _widthElapsed = 1.0;
                _textEnterElapsed = 1.0;
            }
        }

        if (toneChanged && doAnim)
        {
            if (tone == ServerRackChipTone.Ok)
            {
                _popElapsed = 0.0;
                _ringElapsed = 0.0;
                _shakeElapsed = -1.0;
            }
            else if (tone == ServerRackChipTone.Warn)
            {
                _shakeElapsed = 0.0;
                _popElapsed = -1.0;
                _ringElapsed = -1.0;
            }
        }
        else if (!doAnim)
        {
            _popElapsed = -1.0;
            _ringElapsed = -1.0;
            _shakeElapsed = -1.0;
        }

        return NeedsAnimation(fullMotion);
    }

    public bool UpdatePowerDraw(double kw)
    {
        if (kw < 0.0)
        {
            return false;
        }
        var centi = (int)Math.Round(kw * 100.0);
        if (centi == _lastDrawCentiKw)
        {
            return false;
        }
        _lastDrawCentiKw = centi;
        _drawText = string.Create(CultureInfo.InvariantCulture, $"{centi / 100.0:F2} kW");
        return true;
    }

    public bool NeedsAnimation(bool fullMotion)
    {
        if (!fullMotion)
        {
            return false;
        }
        return _tone == ServerRackChipTone.Busy
            || _popElapsed >= 0.0
            || _ringElapsed >= 0.0
            || _shakeElapsed >= 0.0
            || _widthElapsed < 1.0
            || _textEnterElapsed < 1.0
            || _currentToneColor != TargetToneColor();
    }

    public bool Step(double dt, bool fullMotion)
    {
        if (!fullMotion)
        {
            _currentToneColor = TargetToneColor();
            _widthElapsed = 1.0;
            _textEnterElapsed = 1.0;
            _currentTextWidth = _targetTextWidth;
            _popElapsed = -1.0;
            _ringElapsed = -1.0;
            _shakeElapsed = -1.0;
            return false;
        }

        dt = Math.Min(0.05, Math.Max(0.0, dt));
        var active = false;

        var target = TargetToneColor();
        if (_currentToneColor != target)
        {
            var alpha = 1.0 - Math.Exp(-dt / 0.08);
            _currentToneColor = Oklch.MixOklab(_currentToneColor, target, alpha);
            if (MathF.Abs(_currentToneColor.R - target.R) <= 0.005f
                && MathF.Abs(_currentToneColor.G - target.G) <= 0.005f
                && MathF.Abs(_currentToneColor.B - target.B) <= 0.005f)
            {
                _currentToneColor = target;
            }
            else
            {
                active = true;
            }
        }

        if (_widthElapsed < 1.0)
        {
            _widthElapsed = Math.Min(1.0, _widthElapsed + dt / 0.58);
            var eased = ServerRackMath.CubicBezier(0.22, 1.0, 0.36, 1.0, _widthElapsed);
            _currentTextWidth = _widthStart + (_targetTextWidth - _widthStart) * eased;
            active = true;
        }
        else if (_targetTextWidth > 0.0)
        {
            _currentTextWidth = _targetTextWidth;
        }

        if (_textEnterElapsed < 1.0)
        {
            _textEnterElapsed = Math.Min(1.0, _textEnterElapsed + dt / 0.48);
            active = true;
        }

        if (_popElapsed >= 0.0)
        {
            _popElapsed += dt;
            if (_popElapsed >= 0.56)
            {
                _popElapsed = -1.0;
            }
            else
            {
                active = true;
            }
        }

        if (_ringElapsed >= 0.0)
        {
            _ringElapsed += dt;
            if (_ringElapsed >= 0.80)
            {
                _ringElapsed = -1.0;
            }
            else
            {
                active = true;
            }
        }

        if (_shakeElapsed >= 0.0)
        {
            _shakeElapsed += dt;
            if (_shakeElapsed >= 0.42)
            {
                _shakeElapsed = -1.0;
            }
            else
            {
                active = true;
            }
        }

        if (_tone == ServerRackChipTone.Busy)
        {
            _spinAngle = (_spinAngle + 360.0 * dt) % 360.0;
            active = true;
        }

        return active;
    }

    public void Paint(DrawingContext dc, Rect bounds, TextEngine engine, bool fullMotion)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        var textLayout = _textCache.Get(engine, _text, _fontSizeSM, medium: true, tabular: true);
        double measuredW = textLayout.Width;

        if (_currentTextWidth <= 0.0)
        {
            _currentTextWidth = measuredW;
            _targetTextWidth = measuredW;
            _pendingWidthSync = false;
        }
        else if (_pendingWidthSync || Math.Abs(measuredW - _targetTextWidth) > 0.5)
        {
            _pendingWidthSync = false;
            if (fullMotion && Math.Abs(measuredW - _currentTextWidth) > 0.5)
            {
                _widthStart = _currentTextWidth;
                _targetTextWidth = measuredW;
                _widthElapsed = 0.0;
            }
            else
            {
                _currentTextWidth = measuredW;
                _targetTextWidth = measuredW;
                _widthElapsed = 1.0;
            }
        }

        float pillW = MathF.Min(bounds.Width, PadLeft + IconSize + Gap + MathF.Ceiling((float)_currentTextWidth) + PadRight);
        float pillX = MathF.Max(0f, bounds.Width - pillW);
        var rect = new Rect(pillX, 0f, pillW, PillHeight);
        float radius = PillHeight * 0.5f;
        var toneColor = _toneInitialized ? _currentToneColor : TargetToneColor();

        var chipMatrix = Matrix3x2.Identity;
        bool hasChipTransform = false;
        if (_popElapsed >= 0.0 && fullMotion)
        {
            var p = ServerRackMath.Clamp(_popElapsed / 0.56);
            double scale = p <= 0.3
                ? 1.0 + 0.07 * ServerRackMath.CubicBezier(0.22, 1.0, 0.36, 1.0, p / 0.3)
                : 1.07 - 0.07 * ServerRackMath.CubicBezier(0.22, 1.0, 0.36, 1.0, (p - 0.3) / 0.7);
            float cx = rect.X + rect.Width * 0.5f;
            float cy = rect.Y + rect.Height * 0.5f;
            chipMatrix = Matrix3x2.CreateScale((float)scale, (float)scale, new Vector2(cx, cy));
            hasChipTransform = true;
        }
        else if (_shakeElapsed >= 0.0 && fullMotion)
        {
            var p = ServerRackMath.Clamp(_shakeElapsed / 0.42);
            var seg = p * (s_shakeKeys.Length - 1);
            var idx = Math.Min(s_shakeKeys.Length - 2, (int)seg);
            var frac = seg - idx;
            var eased = ServerRackMath.CubicBezier(0.22, 1.0, 0.36, 1.0, frac);
            var dx = s_shakeKeys[idx] + (s_shakeKeys[idx + 1] - s_shakeKeys[idx]) * eased;
            chipMatrix = Matrix3x2.CreateTranslation((float)dx, 0f);
            hasChipTransform = true;
        }

        if (hasChipTransform)
        {
            dc.Save();
            dc.Transform(chipMatrix);
        }

        // Expanding recovery ring
        if (_ringElapsed >= 0.0 && fullMotion)
        {
            var rp = ServerRackMath.CubicBezier(0.16, 1.0, 0.3, 1.0, _ringElapsed / 0.80);
            float sx = (float)(1.0 + 0.35 * rp);
            float sy = (float)(1.0 + 0.80 * rp);
            float ringAlpha = (float)(0.7 * (1.0 - rp));
            if (ringAlpha > 0.01f)
            {
                var ringColor = new Color(toneColor.R, toneColor.G, toneColor.B, toneColor.A * ringAlpha);
                float cx = rect.X + rect.Width * 0.5f;
                float cy = rect.Y + rect.Height * 0.5f;
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale(sx, sy, new Vector2(cx, cy)));
                dc.StrokeRoundRect(new RoundRect(rect, radius), ringColor, s_ringStroke);
                dc.Restore();
            }
        }

        // Pill background (11% tint)
        var bgColor = Oklch.WithAlpha(toneColor, 0.11);
        dc.FillRoundRect(new RoundRect(rect, radius), bgColor);

        // Lucide status icon (16x16 in 24x24 viewBox)
        float iconX = rect.X + PadLeft;
        float iconY = rect.Y + (PillHeight - IconSize) * 0.5f;
        var glyph = _tone switch
        {
            ServerRackChipTone.Warn => ServerRackRenderCache.WarnGlyph,
            ServerRackChipTone.Busy => ServerRackRenderCache.CycleGlyph,
            _ => ServerRackRenderCache.OkGlyph,
        };

        const float iconScale = IconSize / 24f;
        dc.Save();
        if (_tone == ServerRackChipTone.Busy && fullMotion)
        {
            float icx = iconX + IconSize * 0.5f;
            float icy = iconY + IconSize * 0.5f;
            dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0), new Vector2(icx, icy)));
        }
        dc.Translate(iconX, iconY);
        dc.Transform(Matrix3x2.CreateScale(iconScale, iconScale));
        dc.StrokePath(glyph, toneColor, s_iconStroke);
        dc.Restore();

        // Clipped text slot with rise + fade enter
        float slotX = rect.X + PadLeft + IconSize + Gap;
        float slotW = MathF.Max(0f, rect.Right - slotX - PadRight);
        dc.Save();
        dc.ClipRect(new Rect(slotX - 1f, rect.Y, slotW + 2f, PillHeight));
        var enterEased = _textEnterElapsed >= 1.0 || !fullMotion
            ? 1.0
            : ServerRackMath.CubicBezier(0.16, 1.0, 0.3, 1.0, _textEnterElapsed);
        float offsetY = (float)((1.0 - enterEased) * 5.0);
        float textY = rect.Y + (PillHeight - textLayout.Height) * 0.5f + offsetY;
        ServerRackTextCache.Paint(dc, textLayout, slotX, textY, _foregroundColor, (float)enterEased);
        dc.Restore();

        if (hasChipTransform)
        {
            dc.Restore();
        }

        // Live kW power draw readout right-aligned directly below the chip
        if (!string.IsNullOrEmpty(_drawText))
        {
            var drawLayout = _textCache.Get(engine, _drawText, _fontSizeXS, medium: false, tabular: true);
            float drawX = MathF.Max(0f, bounds.Width - drawLayout.Width);
            float drawY = PillHeight + DrawGap;
            ServerRackTextCache.Paint(dc, drawLayout, drawX, drawY, _mutedColor);
        }
    }

    private Color TargetToneColor() => _tone switch
    {
        ServerRackChipTone.Warn => _warningColor,
        ServerRackChipTone.Busy => _accentColor,
        _ => _successColor,
    };
}
