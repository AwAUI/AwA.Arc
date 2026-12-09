using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

internal enum WindowRangeTextAlign
{
    Left,
    Center,
    Right,
}

/// <summary>
/// Odometer rolling text engine for a single <see cref="WindowRange"/> readout (start, span, or end).
/// Mirrors <c>TKCode.Arc.Special/Sliders/WindowRange/WindowRangeReadout.cs</c> 1:1:
/// every digit is a slot paired from the right like an odometer, while non-digit runs ("Aug ", " days")
/// roll as one word on <see cref="WindowRangeTokens.RollSpring"/>.
/// </summary>
internal sealed class WindowRangeReadoutEngine
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly FontWeight _weight;
    private readonly WindowRangeTextAlign _align;
    private readonly Dictionary<string, TextLayout> _layouts = new(StringComparer.Ordinal);
    private TextEngine? _cachedEngine;
    private Slot[] _slots = [];
    private WindowRangeSpring _roll = new(1.0);
    private int _direction = 1;
    private string _text = "";

    private readonly record struct Run(string Text, bool Digits);

    private struct Slot
    {
        public string Text;
        public string? OldText;
    }

    public WindowRangeReadoutEngine(FontWeight weight, WindowRangeTextAlign align)
    {
        _weight = weight;
        _align = align;
    }

    public string Text => _text;
    public double RollProgress => _roll.Value;
    public bool IsAnimating => _roll.IsRunning;

    public bool SetText(string text, int direction, bool roll, bool canAnimate)
    {
        if (string.Equals(text, _text, StringComparison.Ordinal))
        {
            return false;
        }

        string previous = _text;
        _text = text;
        _direction = direction < 0 ? -1 : 1;
        bool shouldRoll = roll && canAnimate && previous.Length > 0;
        _slots = BuildSlots(text, shouldRoll ? previous : null);

        bool anyRolling = false;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].OldText is not null)
            {
                anyRolling = true;
                break;
            }
        }

        if (!anyRolling)
        {
            _roll.Jump(1.0);
            return false;
        }

        _roll.Jump(0.0);
        _roll.AnimateTo(1.0, WindowRangeTokens.RollSpring, canAnimate: true);
        return true;
    }

    public bool Step(double dtSeconds)
    {
        if (!_roll.IsRunning)
        {
            return false;
        }
        return _roll.Step(dtSeconds, restDelta: 0.001, restSpeed: 0.005);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect rowRect, Color color)
    {
        if (_slots.Length == 0)
        {
            return;
        }

        EnsureEngine(engine);

        float totalWidth = 0f;
        for (int i = 0; i < _slots.Length; i++)
        {
            totalWidth += GetLayout(engine, _slots[i].Text).Width;
        }

        float x = _align switch
        {
            WindowRangeTextAlign.Right => rowRect.Right - totalWidth,
            WindowRangeTextAlign.Center => rowRect.Left + (rowRect.Width - totalWidth) * 0.5f,
            _ => rowRect.Left,
        };

        double p = Math.Clamp(_roll.Value, 0.0, 1.2);
        bool rolling = _roll.IsRunning && p < 0.999;
        float travel = WindowRangeTokens.ReadoutLineHeight * (float)WindowRangeTokens.RollDistance;

        // Clip cleanly to readout row so rolling glyphs enter/exit inside the line box
        dc.Save();
        dc.ClipRect(new Rect(rowRect.Left - 2f, rowRect.Top - 2f, rowRect.Width + 4f, rowRect.Height + 4f));

        for (int i = 0; i < _slots.Length; i++)
        {
            ref readonly var slot = ref _slots[i];
            var curLayout = GetLayout(engine, slot.Text);
            float baseY = rowRect.Top + (rowRect.Height - curLayout.Height) * 0.5f;

            if (rolling && slot.OldText is { } oldText)
            {
                var oldLayout = GetLayout(engine, oldText);
                float oldAlpha = (float)Math.Clamp(1.0 - p, 0.0, 1.0);
                float newAlpha = (float)Math.Clamp(p, 0.0, 1.0);

                if (oldAlpha > 0.005f)
                {
                    float oldY = baseY - (float)(_direction * travel * p);
                    oldLayout.Paint(dc, new Point(x, oldY), new Paint(ArcSpecialParts.WithAlpha(color, color.A * oldAlpha)));
                }
                if (newAlpha > 0.005f)
                {
                    float newY = baseY + (float)(_direction * travel * (1.0 - p));
                    curLayout.Paint(dc, new Point(x, newY), new Paint(ArcSpecialParts.WithAlpha(color, color.A * newAlpha)));
                }
            }
            else
            {
                curLayout.Paint(dc, new Point(x, baseY), new Paint(color));
            }

            x += curLayout.Width;
        }

        dc.Restore();
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine))
        {
            return;
        }
        _cachedEngine = engine;
        _layouts.Clear();
    }

    private TextLayout GetLayout(TextEngine engine, string text)
    {
        if (_layouts.TryGetValue(text, out var layout))
        {
            return layout;
        }

        if (_layouts.Count > 192)
        {
            _layouts.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = WindowRangeTokens.ReadoutFontSize,
            FontWeight = _weight,
            LetterSpacing = -0.01f * WindowRangeTokens.ReadoutFontSize,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.Pre,
        };
        layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _layouts[text] = layout;
        return layout;
    }

    private static Slot[] BuildSlots(string text, string? previous)
    {
        var segments = Split(text);
        var oldSegments = previous is null ? null : Split(previous);
        int count = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            count += segments[i].Digits ? segments[i].Text.Length : 1;
        }

        var slots = new Slot[count];
        int index = 0;
        for (int s = 0; s < segments.Count; s++)
        {
            var segment = segments[s];
            Run? partner = oldSegments is not null && s < oldSegments.Count && oldSegments[s].Digits == segment.Digits
                ? oldSegments[s]
                : null;

            if (!segment.Digits)
            {
                slots[index++] = new Slot
                {
                    Text = segment.Text,
                    OldText = partner is { } p && !string.Equals(p.Text, segment.Text, StringComparison.Ordinal) ? p.Text : null,
                };
                continue;
            }

            int length = segment.Text.Length;
            for (int d = 0; d < length; d++)
            {
                string glyph = segment.Text.Substring(d, 1);
                string? old = null;
                if (partner is { } p)
                {
                    // Odometer pairing: the n-th digit from the right meets the n-th digit from the right.
                    int fromRight = length - 1 - d;
                    int oldIndex = p.Text.Length - 1 - fromRight;
                    if (oldIndex >= 0 && p.Text[oldIndex] != glyph[0])
                    {
                        old = p.Text.Substring(oldIndex, 1);
                    }
                }

                slots[index++] = new Slot { Text = glyph, OldText = old };
            }
        }

        return slots;
    }

    private static List<Run> Split(string text)
    {
        var segments = new List<Run>();
        int start = 0;
        for (int i = 1; i <= text.Length; i++)
        {
            if (i == text.Length || char.IsAsciiDigit(text[i]) != char.IsAsciiDigit(text[start]))
            {
                segments.Add(new Run(text[start..i], char.IsAsciiDigit(text[start])));
                start = i;
            }
        }
        return segments;
    }
}
