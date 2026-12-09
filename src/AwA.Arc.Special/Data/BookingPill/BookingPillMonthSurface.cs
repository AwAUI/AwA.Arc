using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-allocation <see cref="DrawingSurface"/> renderer for the one-month calendar grid inside
/// <see cref="BookingPill"/>, ported 1:1 from <c>TKCode.Arc.BookingPillMonth</c>:
/// weekday initials, pickable/faded day numerals, continuous rounded stay band (plus live hover preview band),
/// accent check-in/check-out discs, today dot, and keyboard focus-visible cursor ring.
/// </summary>
internal sealed class BookingPillMonthRenderer
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_focusStroke = new(2f);

    private readonly TextLayout?[] _dayLayouts = new TextLayout?[31];
    private readonly TextLayout?[] _weekdayLayouts = new TextLayout?[7];

    private TextEngine? _lastTextEngine;
    private string? _lastCultureName;
    private float _lastDayFontSize = float.NaN;
    private float _lastWeekdayFontSize = float.NaN;

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required CultureInfo Culture { get; init; }
        public required DateOnly Month { get; init; }
        public required DateOnly? CheckIn { get; init; }
        public required DateOnly? CheckOut { get; init; }
        public required DateOnly? MinDate { get; init; }
        public required DateOnly? HoverDay { get; init; }
        public required DateOnly CursorDay { get; init; }
        public required DateOnly Today { get; init; }
        public required double DayCellSize { get; init; }
        public required bool IsFocused { get; init; }
        public required bool FocusVisible { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 14f || bounds.Height <= 14f)
        {
            return;
        }

        var tokens = state.Tokens;
        var culture = state.Culture;
        float dayFontSize = (float)tokens.TypeSM;
        float weekdayFontSize = (float)tokens.TypeXS;

        EnsureLayouts(textEngine, culture, dayFontSize, weekdayFontSize);

        float cellWidth = bounds.Width / 7f;
        float cellHeight = (float)state.DayCellSize;
        float headerHeight = (float)BookingPillMath.MonthHeaderHeight(state.DayCellSize);

        // 1. Weekday header initials
        var mutedPaint = new Paint(tokens.TextMuted);
        for (int i = 0; i < 7; i++)
        {
            if (_weekdayLayouts[i] is { } wd)
            {
                float wx = i * cellWidth + (cellWidth - wd.Width) * 0.5f;
                float wy = (headerHeight - wd.Height) * 0.5f;
                wd.Paint(dc, new Point(wx, wy), mutedPaint);
            }
        }

        var firstDay = culture.DateTimeFormat.FirstDayOfWeek;
        var start = BookingPillMath.GridStart(state.Month, firstDay);
        var checkIn = state.CheckIn;
        var checkOut = state.CheckOut;

        // Live preview band while check-out is being chosen and pointer hovers a later pickable day
        DateOnly? bandEnd = checkOut ?? (checkIn is { } from && state.HoverDay is { } h && h > from && BookingPillMath.CanPickDay(h, state.MinDate) ? h : null);
        bool isPreview = checkOut is null;
        Color bandColor = isPreview ? tokens.SurfaceMuted : tokens.AccentSubtle;
        Color endFill = tokens.Accent;
        Color hoverFill = tokens.SurfaceMuted;
        Color todayDot = tokens.Accent;
        Color disabledDayColor = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.IsDark ? 0.42f : 0.48f);

        var normalPaint = new Paint(tokens.Foreground);
        var disabledPaint = new Paint(disabledDayColor);
        var endTextPaint = new Paint(tokens.AccentForeground);

        float radius = MathF.Max(6f, MathF.Min(cellWidth, cellHeight) * 0.5f - 2f);

        // 2. Continuous stay range band per week row (single merged rect per row -> zero seams & zero alpha double-blending)
        if (checkIn is { } a && bandEnd is { } b && a != b)
        {
            for (int row = 0; row < BookingPillMath.MonthRows; row++)
            {
                float rowLeft = float.MaxValue;
                float rowRight = float.MinValue;
                float cy = headerHeight + row * cellHeight + cellHeight * 0.5f;

                for (int col = 0; col < 7; col++)
                {
                    var day = start.AddDays(row * 7 + col);
                    if (day.Month != state.Month.Month || day < a || day > b)
                    {
                        continue;
                    }
                    float rx = col * cellWidth;
                    float cx = rx + cellWidth * 0.5f;
                    float left = day == a ? cx : rx;
                    float right = day == b ? cx : rx + cellWidth;
                    if (left < rowLeft) rowLeft = left;
                    if (right > rowRight) rowRight = right;
                }

                if (rowRight > rowLeft + 0.1f)
                {
                    dc.FillRect(new Rect(rowLeft, cy - radius, rowRight - rowLeft, radius * 2f), bandColor);
                }
            }
        }

        for (int index = 0; index < BookingPillMath.MonthRows * 7; index++)
        {
            var day = start.AddDays(index);
            if (day.Month != state.Month.Month)
            {
                continue;
            }

            int col = index % 7;
            int row = index / 7;
            float rx = col * cellWidth;
            float ry = headerHeight + row * cellHeight;
            float cx = rx + cellWidth * 0.5f;
            float cy = ry + cellHeight * 0.5f;

            bool canPick = BookingPillMath.CanPickDay(day, state.MinDate);
            bool isIn = checkIn.HasValue && day == checkIn.Value;
            bool isOut = checkOut.HasValue && day == checkOut.Value;

            // 3. Endpoint disc (Accent) or hover disc (SurfaceMuted)
            if (isIn || isOut)
            {
                ArcSpecialParts.DrawCircle(dc, cx, cy, radius, endFill);
            }
            else if (state.HoverDay.HasValue && day == state.HoverDay.Value && canPick)
            {
                ArcSpecialParts.DrawCircle(dc, cx, cy, radius, hoverFill);
            }

            // 4. Day numeral
            if (_dayLayouts[day.Day - 1] is { } dayLayout)
            {
                var paint = (isIn || isOut) ? endTextPaint : canPick ? normalPaint : disabledPaint;
                dayLayout.Paint(dc, new Point(cx - dayLayout.Width * 0.5f, cy - dayLayout.Height * 0.5f), paint);
            }

            // 5. Today indicator dot (radius 1.75px at cy + radius - 4)
            if (day == state.Today && !isIn && !isOut)
            {
                ArcSpecialParts.DrawCircle(dc, cx, cy + radius - 4f, 1.75f, todayDot);
            }

            // 6. Keyboard focus cursor ring (radius + 2, 2px FocusRing stroke)
            if (day == state.CursorDay && state.IsFocused && state.FocusVisible)
            {
                ArcSpecialParts.StrokeCircle(dc, cx, cy, radius + 2f, tokens.FocusRing, s_focusStroke);
            }
        }
    }

    private void EnsureLayouts(TextEngine engine, CultureInfo culture, float dayFontSize, float weekdayFontSize)
    {
        bool dirty = !ReferenceEquals(_lastTextEngine, engine)
            || !string.Equals(_lastCultureName, culture.Name, StringComparison.Ordinal)
            || MathF.Abs(_lastDayFontSize - dayFontSize) > 0.05f
            || MathF.Abs(_lastWeekdayFontSize - weekdayFontSize) > 0.05f;

        if (!dirty)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastCultureName = culture.Name;
        _lastDayFontSize = dayFontSize;
        _lastWeekdayFontSize = weekdayFontSize;

        var dayStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = dayFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var dayPara = new ParagraphStyle { TextStyle = dayStyle, MaxLines = 1 };
        for (int i = 0; i < 31; i++)
        {
            string text = (i + 1).ToString(culture);
            _dayLayouts[i] = engine.CreateLayout(text, dayPara, float.PositiveInfinity);
        }

        var wdStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = weekdayFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var wdPara = new ParagraphStyle { TextStyle = wdStyle, MaxLines = 1 };
        var names = culture.DateTimeFormat.ShortestDayNames;
        int first = (int)culture.DateTimeFormat.FirstDayOfWeek;
        for (int i = 0; i < 7; i++)
        {
            _weekdayLayouts[i] = engine.CreateLayout(names[(first + i) % 7], wdPara, float.PositiveInfinity);
        }
    }
}
