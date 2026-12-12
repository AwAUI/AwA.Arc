using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Renders the status chip of <see cref="ArmingSwitch"/> (Arc Arming switch, design reference):
/// 28 px tall pill, padding 0 10 0 8, gap 6, 16 px icon, 13 px text, fixed width matching the widest of the six
/// status labels so it never shifts layout. Animates OKLab tone crossfade (200 ms), outgoing fade/turn/shrink (150 ms),
/// incoming rise + icon settle (440 ms critically damped), and spinning loader (400°/s) while running.
/// </summary>
internal sealed class ArmingSwitchChipRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private const float ChipHeight = 28f;
    private const float PadLeft = 8f;
    private const float PadRight = 10f;
    private const float IconSize = 16f;
    private const float Gap = 6f;
    private const float TextSize = 13f;
    private const double SwapSeconds = 0.44;

    private static readonly SvgDocument s_shieldAlert = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z M12 8v4 M12 16h.01\"/></svg>");

    private readonly string[] _texts = ["Safe", "Cover up", "Armed", "Running", "Done", "Failed"];
    private readonly TextLayout?[] _layouts = new TextLayout?[6];
    private TextEngine? _cachedEngine;
    private float _maxTextWidth;

    private ArmingSwitchStatus _status = ArmingSwitchStatus.Safe;
    private ArmingSwitchStatus _previous = ArmingSwitchStatus.Safe;
    private double _swap = 1.0;
    private double _spin;

    public ArmingSwitchStatus Status => _status;
    public bool IsAnimating => _swap < 1.0 || _status == ArmingSwitchStatus.Running;

    public bool SetTexts(string safe, string open, string armed, string running, string done, string failed)
    {
        bool changed = false;
        changed |= Put(0, safe);
        changed |= Put(1, open);
        changed |= Put(2, armed);
        changed |= Put(3, running);
        changed |= Put(4, done);
        changed |= Put(5, failed);
        if (changed)
        {
            InvalidateLayouts();
        }
        return changed;
    }

    private bool Put(int i, string? text)
    {
        text ??= string.Empty;
        if (string.Equals(_texts[i], text, StringComparison.Ordinal)) return false;
        _texts[i] = text;
        return true;
    }

    public void SetStatus(ArmingSwitchStatus status, bool animate, ArcMotionLevel motionLevel)
    {
        if (status == _status) return;
        _previous = _status;
        _status = status;
        _swap = animate && motionLevel != ArcMotionLevel.Off ? 0.0 : 1.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsAnimating) return false;
        double clampedDt = Math.Min(dt, 0.05);
        bool reduced = motionLevel != ArcMotionLevel.Full;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _swap = 1.0;
        }
        else
        {
            _swap = Math.Min(1.0, _swap + (clampedDt / (reduced ? 0.2 : SwapSeconds)));
        }
        if (_status == ArmingSwitchStatus.Running || (_previous == ArmingSwitchStatus.Running && _swap < 1.0))
        {
            if (motionLevel != ArcMotionLevel.Off)
            {
                _spin = (_spin + (clampedDt * 400.0)) % 360.0;
            }
        }
        return IsAnimating;
    }

    private void InvalidateLayouts()
    {
        for (int i = 0; i < _layouts.Length; i++)
        {
            _layouts[i] = null;
        }
        _maxTextWidth = 0f;
    }

    private void EnsureLayouts(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine) && _layouts[0] is not null)
        {
            return;
        }
        _cachedEngine = engine;
        _maxTextWidth = 0f;
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = TextSize,
            FontWeight = FontWeight.Normal,
            Color = Color.White,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        for (int i = 0; i < 6; i++)
        {
            var layout = engine.CreateLayout(_texts[i], para, float.PositiveInfinity);
            _layouts[i] = layout;
            if (layout.Width > _maxTextWidth)
            {
                _maxTextWidth = layout.Width;
            }
        }
    }

    public Size Measure(TextEngine engine)
    {
        EnsureLayouts(engine);
        return new Size(MathF.Ceiling(PadLeft + IconSize + Gap + _maxTextWidth + PadRight), ChipHeight);
    }

    public void Render(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        EnsureLayouts(engine);
        bool full = motionLevel == ArcMotionLevel.Full;
        double u = Math.Clamp(_swap, 0.0, 1.0);
        double toneMix = Math.Clamp(u / 0.45, 0.0, 1.0);
        Color prevTone = ToneOf(_previous, tokens);
        Color currTone = ToneOf(_status, tokens);
        Color tone = ArcColor.LerpOklab(prevTone, currTone, Ease(toneMix));

        var pill = new RoundRect(bounds, bounds.Height * 0.5f);
        dc.FillRoundRect(pill, Oklch.WithAlpha(tone, 0.11 * tone.A));

        double ms = u * SwapSeconds * 1000.0;
        if (u < 1.0)
        {
            double outFade = 1.0 - Math.Clamp(ms / 150.0, 0.0, 1.0);
            if (outFade > 0.001)
            {
                DrawContent(dc, bounds, _previous, tokens, outFade,
                    full ? -40.0 * (1.0 - outFade) : 0.0,
                    full ? 1.0 - (0.3 * (1.0 - outFade)) : 1.0,
                    full ? -5.0 * (1.0 - outFade) : 0.0,
                    outFade);
            }
        }

        double iconIn = Math.Clamp((ms - 60.0) / 150.0, 0.0, 1.0);
        double textIn = Math.Clamp((ms - 40.0) / 150.0, 0.0, 1.0);
        double settle = full ? Settle(Math.Clamp((ms - 50.0) / 440.0, 0.0, 1.0)) : 1.0;
        DrawContent(dc, bounds, _status, tokens,
            u >= 1.0 ? 1.0 : Math.Min(iconIn, 1.0),
            full ? -40.0 * (1.0 - settle) : 0.0,
            full ? 0.7 + (0.3 * settle) : 1.0,
            full ? 5.0 * (1.0 - settle) : 0.0,
            u >= 1.0 ? 1.0 : textIn);
    }

    private void DrawContent(
        DrawingContext dc,
        Rect bounds,
        ArmingSwitchStatus status,
        ArcDesignTokens tokens,
        double iconOpacity,
        double turnDeg,
        double scale,
        double rise,
        double textOpacity)
    {
        Color tone = ToneOf(status, tokens);
        float cy = bounds.Y + (bounds.Height * 0.5f);
        float iconCx = bounds.X + PadLeft + (IconSize * 0.5f);

        if (iconOpacity > 0.001)
        {
            double spin = status == ArmingSwitchStatus.Running ? _spin : 0.0;
            dc.Save();
            var m = Matrix3x2.CreateTranslation(-IconSize * 0.5f, -IconSize * 0.5f)
                * Matrix3x2.CreateScale((float)scale, (float)scale)
                * Matrix3x2.CreateRotation((float)((turnDeg + spin) * Math.PI / 180.0))
                * Matrix3x2.CreateTranslation(iconCx, cy);
            dc.Transform(m);
            IconOf(status).Draw(
                dc,
                new Rect(0f, 0f, IconSize, IconSize),
                new SvgRenderOptions { CurrentColor = ArcColor.WithOpacity(tone, iconOpacity), ClipToViewport = false });
            dc.Restore();
        }

        if (textOpacity > 0.001 && _layouts[(int)status] is { } layout)
        {
            float tx = bounds.X + PadLeft + IconSize + Gap;
            float ty = cy - (layout.Height * 0.5f) + (float)rise;
            Color fg = ArcColor.WithOpacity(tokens.Foreground, textOpacity);
            layout.Paint(dc, new Point(tx, ty), new Paint(fg));
        }
    }

    private static Color ToneOf(ArmingSwitchStatus status, ArcDesignTokens tokens) => status switch
    {
        ArmingSwitchStatus.Open => tokens.TextSecondary,
        ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running => tokens.Warning,
        ArmingSwitchStatus.Done => tokens.Success,
        ArmingSwitchStatus.Failed => tokens.Danger,
        _ => tokens.TextMuted,
    };

    private static SvgDocument IconOf(ArmingSwitchStatus status) => status switch
    {
        ArmingSwitchStatus.Open => s_shieldAlert,
        ArmingSwitchStatus.Armed => ArcIcons.Zap,
        ArmingSwitchStatus.Running => ArcIcons.LoaderCircle,
        ArmingSwitchStatus.Done => ArcIcons.CircleCheck,
        ArmingSwitchStatus.Failed => ArcIcons.TriangleAlert,
        _ => ArcIcons.ShieldCheck,
    };

    private static double Ease(double t) => 1.0 - Math.Pow(1.0 - t, 3.0);

    private static double Settle(double t) => 1.0 - ((1.0 + (7.0 * t)) * Math.Exp(-7.0 * t));
}

/// <summary>
/// Smooth zero-DOM-rebuild BlurSwap hint renderer for the guidance/refusal line under the <see cref="ArmingSwitch"/> header/stage.
/// </summary>
internal sealed class ArmingSwitchHintRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private const float FontSize = 13f;
    private const float LineHeight = 18.2f;
    private const double SwapSeconds = 0.24;

    private string _current = string.Empty;
    private bool _currentRefusal;
    private string _previous = string.Empty;
    private bool _previousRefusal;
    private double _progress = 1.0;

    private TextEngine? _cachedEngine;
    private float _cachedMaxWidth = -1f;
    private TextLayout? _currLayout;
    private TextLayout? _prevLayout;

    public bool IsAnimating => _progress < 1.0;
    public string Text => _current;

    public bool SetHint(string text, bool isRefusal, bool animate, ArcMotionLevel motionLevel)
    {
        text ??= string.Empty;
        if (string.Equals(_current, text, StringComparison.Ordinal) && _currentRefusal == isRefusal)
        {
            return false;
        }
        _previous = _current;
        _previousRefusal = _currentRefusal;
        _prevLayout = _currLayout;
        _current = text;
        _currentRefusal = isRefusal;
        _currLayout = null;
        _progress = animate && motionLevel != ArcMotionLevel.Off ? 0.0 : 1.0;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsAnimating) return false;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _progress = 1.0;
            return false;
        }
        double dur = motionLevel == ArcMotionLevel.Full ? SwapSeconds : 0.14;
        _progress = Math.Min(1.0, _progress + (Math.Min(dt, 0.05) / dur));
        return IsAnimating;
    }

    private void EnsureLayouts(TextEngine engine, float maxWidth)
    {
        float avail = MathF.Max(80f, float.IsInfinity(maxWidth) ? 320f : maxWidth);
        if (!ReferenceEquals(_cachedEngine, engine) || MathF.Abs(_cachedMaxWidth - avail) > 1f)
        {
            _cachedEngine = engine;
            _cachedMaxWidth = avail;
            _currLayout = null;
            _prevLayout = null;
        }
        if (_currLayout is null)
        {
            _currLayout = BuildLayout(engine, _current, avail);
        }
        if (_progress < 1.0 && _prevLayout is null && _previous.Length > 0)
        {
            _prevLayout = BuildLayout(engine, _previous, avail);
        }
    }

    private static TextLayout BuildLayout(TextEngine engine, string text, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.White,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, LineHeight = AwAUI.Text.LineHeight.Pixels(LineHeight) }, maxWidth);
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureLayouts(engine, availableWidth);
        float w = float.IsInfinity(availableWidth) ? (_currLayout?.Width ?? 200f) : availableWidth;
        float h = MathF.Max(LineHeight * 2f, _currLayout?.Height ?? LineHeight);
        return new Size(w, MathF.Ceiling(h));
    }

    public void Render(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        EnsureLayouts(engine, bounds.Width);
        bool full = motionLevel == ArcMotionLevel.Full;
        double u = Math.Clamp(_progress, 0.0, 1.0);

        if (u < 1.0 && _prevLayout is not null)
        {
            double outT = Math.Clamp(u / 0.55, 0.0, 1.0);
            double outOp = 1.0 - outT;
            if (outOp > 0.005)
            {
                float dy = full ? (float)(-3.0 * outT) : 0f;
                Color c = _previousRefusal ? tokens.Foreground : tokens.TextSecondary;
                _prevLayout.Paint(dc, new Point(bounds.X, bounds.Y + dy), new Paint(ArcColor.WithOpacity(c, outOp)));
            }
        }

        if (_currLayout is not null)
        {
            double inT = u >= 1.0 ? 1.0 : Math.Clamp((u - 0.25) / 0.75, 0.0, 1.0);
            double eased = 1.0 - Math.Pow(1.0 - inT, 3.0);
            if (eased > 0.005)
            {
                float dy = full ? (float)(4.0 * (1.0 - eased)) : 0f;
                Color c = _currentRefusal ? tokens.Foreground : tokens.TextSecondary;
                _currLayout.Paint(dc, new Point(bounds.X, bounds.Y + dy), new Paint(ArcColor.WithOpacity(c, eased)));
            }
        }
    }
}
