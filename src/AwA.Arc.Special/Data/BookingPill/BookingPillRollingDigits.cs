using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Place-value-keyed rolling odometer digit counter rendered directly on a <see cref="DrawingSurface"/>,
/// ported 1:1 from <c>TKCode.Arc.Primitives.RollingDigits</c> for <see cref="BookingPill"/> guest steppers.
/// Supports 1 or 2 integer digits (0..99) with independent <see cref="ArcSpring.Smooth"/> wheels, directional
/// roll, linear distance opacity falloff, and zero DOM rebuilds during animation.
/// </summary>
internal sealed class BookingPillRollingCounter
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private TextEngine? _lastTextEngine;
    private float _lastFontSize = float.NaN;
    private float _cellWidth = 10f;
    private float _lineHeight = 19f;

    // Place-value keyed wheels: index 0 = ones, index 1 = tens
    private double _onesPos;
    private double _onesVel;
    private double _onesTarget;

    private double _tensPos;
    private double _tensVel;
    private double _tensTarget;
    private double _tensPresence;
    private double _tensPresenceVel;
    private double _tensPresenceTarget;

    private int _value;
    private bool _initialized;

    public int Value => _value;

    /// <summary>Current fractional wheel position of the ones column (for testing/verification).</summary>
    public double OnesWheelPosition => _onesPos;

    /// <summary>True while any digit wheel or column-width spring is still moving.</summary>
    public bool IsAnimating =>
        Math.Abs(_onesPos - _onesTarget) >= 0.002 || Math.Abs(_onesVel) >= 0.01 ||
        Math.Abs(_tensPos - _tensTarget) >= 0.002 || Math.Abs(_tensVel) >= 0.01 ||
        Math.Abs(_tensPresence - _tensPresenceTarget) >= 0.002 || Math.Abs(_tensPresenceVel) >= 0.01;

    /// <summary>Sets the counter value, animating wheels in the direction of change when <paramref name="animate"/> is true.</summary>
    public bool SetValue(int nextValue, bool animate)
    {
        nextValue = Math.Clamp(nextValue, 0, 99);
        if (!_initialized)
        {
            _initialized = true;
            _value = nextValue;
            _onesPos = _onesTarget = nextValue % 10;
            _onesVel = 0.0;
            bool hasTens = nextValue >= 10;
            _tensPos = _tensTarget = hasTens ? nextValue / 10 : 0;
            _tensVel = 0.0;
            _tensPresence = _tensPresenceTarget = hasTens ? 1.0 : 0.0;
            _tensPresenceVel = 0.0;
            return false;
        }

        if (nextValue == _value)
        {
            return false;
        }

        int direction = nextValue > _value ? 1 : -1;
        _value = nextValue;

        int nextOnes = nextValue % 10;
        bool nextHasTens = nextValue >= 10;
        int nextTens = nextHasTens ? nextValue / 10 : 0;

        if (!animate)
        {
            _onesPos = _onesTarget = nextOnes;
            _onesVel = 0.0;
            _tensPos = _tensTarget = nextTens;
            _tensVel = 0.0;
            _tensPresence = _tensPresenceTarget = nextHasTens ? 1.0 : 0.0;
            _tensPresenceVel = 0.0;
            return false;
        }

        _onesTarget = AdvanceTarget(_onesTarget, nextOnes, direction);
        if (nextHasTens)
        {
            if (_tensPresenceTarget < 0.5)
            {
                // Entering tens column starts at its digit immediately while expanding presence on Morph spring
                _tensPos = nextTens;
                _tensTarget = nextTens;
                _tensVel = 0.0;
            }
            else
            {
                _tensTarget = AdvanceTarget(_tensTarget, nextTens, direction);
            }
            _tensPresenceTarget = 1.0;
        }
        else
        {
            _tensPresenceTarget = 0.0;
        }

        return true;
    }

    /// <summary>Advances all active springs by <paramref name="dt"/> seconds; returns true if still animating.</summary>
    public bool Step(double dt)
    {
        bool moving = false;
        moving |= ArcSpecialParts.StepSpring(ref _onesPos, ref _onesVel, _onesTarget, dt, ArcMotionPresets.Smooth);
        moving |= ArcSpecialParts.StepSpring(ref _tensPos, ref _tensVel, _tensTarget, dt, ArcMotionPresets.Smooth);
        moving |= ArcSpecialParts.StepSpring(ref _tensPresence, ref _tensPresenceVel, _tensPresenceTarget, dt, ArcMotionPresets.Morph);
        return moving;
    }

    /// <summary>Snaps all wheels immediately to their targets (used when motion level drops to Reduced/Off).</summary>
    public void Snap()
    {
        _onesPos = _onesTarget;
        _onesVel = 0.0;
        _tensPos = _tensTarget;
        _tensVel = 0.0;
        _tensPresence = _tensPresenceTarget;
        _tensPresenceVel = 0.0;
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, ArcDesignTokens tokens)
    {
        float fontSize = (float)tokens.TypeBase;
        EnsureGlyphs(textEngine, fontSize);

        float tensFrac = (float)Math.Clamp(_tensPresence, 0.0, 1.0);
        float totalWidth = _cellWidth * (1f + tensFrac);
        float startX = (bounds.Width - totalWidth) * 0.5f;
        float centerY = bounds.Height * 0.5f;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        float x = startX;
        if (tensFrac > 0.01f)
        {
            DrawWheel(dc, x, centerY, _tensPos, tokens.Foreground, tensFrac);
            x += _cellWidth * tensFrac;
        }
        DrawWheel(dc, x, centerY, _onesPos, tokens.Foreground, 1f);

        dc.Restore();
    }

    private void DrawWheel(DrawingContext dc, float x, float centerY, double position, Color fg, float columnAlpha)
    {
        double pitch = _lineHeight * 1.05;
        int centerIndex = (int)Math.Floor(position);
        for (int offset = -1; offset <= 2; offset++)
        {
            int slot = centerIndex + offset;
            double dist = slot - position;
            double falloff = 1.0 - Math.Abs(dist);
            if (falloff <= 0.01)
            {
                continue;
            }
            int digit = ((slot % 10) + 10) % 10;
            if (_digitLayouts[digit] is not { } layout)
            {
                continue;
            }
            float alpha = (float)Math.Clamp(falloff * columnAlpha, 0.0, 1.0);
            float dy = (float)(dist * pitch);
            float lx = x + (_cellWidth - layout.Width) * 0.5f;
            float ly = centerY - layout.Height * 0.5f + dy;
            layout.Paint(dc, new Point(lx, ly), new Paint(ArcSpecialParts.WithAlpha(fg, fg.A * alpha)));
        }
    }

    private static double AdvanceTarget(double currentTarget, int nextDigit, int direction)
    {
        int currentMod = (((int)Math.Round(currentTarget) % 10) + 10) % 10;
        if (currentMod == nextDigit)
        {
            return currentTarget;
        }
        if (direction >= 0)
        {
            int delta = (nextDigit - currentMod + 10) % 10;
            return currentTarget + delta;
        }
        else
        {
            int delta = (currentMod - nextDigit + 10) % 10;
            return currentTarget - delta;
        }
    }

    private void EnsureGlyphs(TextEngine engine, float fontSize)
    {
        if (ReferenceEquals(_lastTextEngine, engine) && MathF.Abs(_lastFontSize - fontSize) <= 0.05f && _digitLayouts[0] is not null)
        {
            return;
        }
        _lastTextEngine = engine;
        _lastFontSize = fontSize;

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.SemiBold,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
        }
        _cellWidth = MathF.Max(8f, MathF.Ceiling(maxW));
        _lineHeight = MathF.Max(14f, maxH);
    }
}
