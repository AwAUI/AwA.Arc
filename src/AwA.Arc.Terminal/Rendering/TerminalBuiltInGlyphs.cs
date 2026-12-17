using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Terminal;

/// <summary>
/// Vector box-drawing/block-element renderer (U+2500..U+259F) and crisp software-safe bitmap glyph painter
/// so TerminalView renders legibly in both GPU and headless SoftwareRenderBackend environments.
/// </summary>
internal static class TerminalBuiltInGlyphs
{
    public static bool TryAppendCustomGlyph(uint cp, Rect cell, List<LineSegment> lines, List<Rect> solidRects)
    {
        float x = cell.Left;
        float y = cell.Top;
        float w = cell.Width;
        float h = cell.Height;
        if (!cell.IsFinite || w <= 0f || h <= 0f) return false;
        float cx = x + w * 0.5f;
        float cy = y + h * 0.5f;

        switch (cp)
        {
            case 0x2500: // ─
                lines.Add(new LineSegment(new Point(x, cy), new Point(x + w, cy)));
                return true;
            case 0x2502: // │
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, y + h)));
                return true;
            case 0x250C: // ┌
                lines.Add(new LineSegment(new Point(cx, cy), new Point(x + w, cy)));
                lines.Add(new LineSegment(new Point(cx, cy), new Point(cx, y + h)));
                return true;
            case 0x2510: // ┐
                lines.Add(new LineSegment(new Point(x, cy), new Point(cx, cy)));
                lines.Add(new LineSegment(new Point(cx, cy), new Point(cx, y + h)));
                return true;
            case 0x2514: // └
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, cy)));
                lines.Add(new LineSegment(new Point(cx, cy), new Point(x + w, cy)));
                return true;
            case 0x2518: // ┘
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, cy)));
                lines.Add(new LineSegment(new Point(x, cy), new Point(cx, cy)));
                return true;
            case 0x251C: // ├
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, y + h)));
                lines.Add(new LineSegment(new Point(cx, cy), new Point(x + w, cy)));
                return true;
            case 0x2524: // ┤
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, y + h)));
                lines.Add(new LineSegment(new Point(x, cy), new Point(cx, cy)));
                return true;
            case 0x252C: // ┬
                lines.Add(new LineSegment(new Point(x, cy), new Point(x + w, cy)));
                lines.Add(new LineSegment(new Point(cx, cy), new Point(cx, y + h)));
                return true;
            case 0x2534: // ┴
                lines.Add(new LineSegment(new Point(x, cy), new Point(x + w, cy)));
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, cy)));
                return true;
            case 0x253C: // ┼
                lines.Add(new LineSegment(new Point(x, cy), new Point(x + w, cy)));
                lines.Add(new LineSegment(new Point(cx, y), new Point(cx, y + h)));
                return true;
            case 0x2580: // ▀
                solidRects.Add(new Rect(x, y, w, h * 0.5f));
                return true;
            case 0x2584: // ▄
                solidRects.Add(new Rect(x, y + h * 0.5f, w, h * 0.5f));
                return true;
            case 0x2588: // █
                solidRects.Add(cell);
                return true;
            case 0x258C: // ▌
                solidRects.Add(new Rect(x, y, w * 0.5f, h));
                return true;
            case 0x2590: // ▐
                solidRects.Add(new Rect(x + w * 0.5f, y, w * 0.5f, h));
                return true;
            default:
                return false;
        }
    }

    public static bool TryDrawCustomGlyph(DrawingContext dc, uint cp, Rect cell, Color color, float strokeWidth)
    {
        float x = cell.Left;
        float y = cell.Top;
        float w = cell.Width;
        float h = cell.Height;
        float cx = x + w * 0.5f;
        float cy = y + h * 0.5f;
        var stroke = new Stroke(MathF.Max(1f, strokeWidth));

        switch (cp)
        {
            case 0x2500: // ─
                dc.DrawLine(new Point(x, cy), new Point(x + w, cy), color, stroke);
                return true;
            case 0x2502: // │
                dc.DrawLine(new Point(cx, y), new Point(cx, y + h), color, stroke);
                return true;
            case 0x250C: // ┌
                dc.DrawLine(new Point(cx, cy), new Point(x + w, cy), color, stroke);
                dc.DrawLine(new Point(cx, cy), new Point(cx, y + h), color, stroke);
                return true;
            case 0x2510: // ┐
                dc.DrawLine(new Point(x, cy), new Point(cx, cy), color, stroke);
                dc.DrawLine(new Point(cx, cy), new Point(cx, y + h), color, stroke);
                return true;
            case 0x2514: // └
                dc.DrawLine(new Point(cx, y), new Point(cx, cy), color, stroke);
                dc.DrawLine(new Point(cx, cy), new Point(x + w, cy), color, stroke);
                return true;
            case 0x2518: // ┘
                dc.DrawLine(new Point(cx, y), new Point(cx, cy), color, stroke);
                dc.DrawLine(new Point(x, cy), new Point(cx, cy), color, stroke);
                return true;
            case 0x251C: // ├
                dc.DrawLine(new Point(cx, y), new Point(cx, y + h), color, stroke);
                dc.DrawLine(new Point(cx, cy), new Point(x + w, cy), color, stroke);
                return true;
            case 0x2524: // ┤
                dc.DrawLine(new Point(cx, y), new Point(cx, y + h), color, stroke);
                dc.DrawLine(new Point(x, cy), new Point(cx, cy), color, stroke);
                return true;
            case 0x252C: // ┬
                dc.DrawLine(new Point(x, cy), new Point(x + w, cy), color, stroke);
                dc.DrawLine(new Point(cx, cy), new Point(cx, y + h), color, stroke);
                return true;
            case 0x2534: // ┴
                dc.DrawLine(new Point(x, cy), new Point(x + w, cy), color, stroke);
                dc.DrawLine(new Point(cx, y), new Point(cx, cy), color, stroke);
                return true;
            case 0x253C: // ┼
                dc.DrawLine(new Point(x, cy), new Point(x + w, cy), color, stroke);
                dc.DrawLine(new Point(cx, y), new Point(cx, y + h), color, stroke);
                return true;
            case 0x2580: // ▀
                dc.FillRect(new Rect(x, y, w, h * 0.5f), color);
                return true;
            case 0x2584: // ▄
                dc.FillRect(new Rect(x, y + h * 0.5f, w, h * 0.5f), color);
                return true;
            case 0x2588: // █
                dc.FillRect(cell, color);
                return true;
            case 0x258C: // ▌
                dc.FillRect(new Rect(x, y, w * 0.5f, h), color);
                return true;
            case 0x2590: // ▐
                dc.FillRect(new Rect(x + w * 0.5f, y, w * 0.5f, h), color);
                return true;
            case 0x2591: // ░
                dc.FillRect(cell, new Color(color.R, color.G, color.B, color.A * 0.25f));
                return true;
            case 0x2592: // ▒
                dc.FillRect(cell, new Color(color.R, color.G, color.B, color.A * 0.50f));
                return true;
            case 0x2593: // ▓
                dc.FillRect(cell, new Color(color.R, color.G, color.B, color.A * 0.75f));
                return true;
            default:
                return false;
        }
    }

    /// <summary>Draws a crisp 5x7 dot-matrix glyph for printable ASCII/Unicode characters in headless software mode.</summary>
    public static void DrawFallbackGlyph(DrawingContext dc, uint cp, Rect cell, Color color, bool bold, bool italic)
    {
        if (cp <= 0x20) return;

        float padX = cell.Width * 0.14f;
        float padY = cell.Height * 0.18f;
        float gw = MathF.Max(2f, cell.Width - padX * 2f);
        float gh = MathF.Max(4f, cell.Height - padY * 2f);
        float px = gw / 5f;
        float py = gh / 7f;
        float dotW = bold ? MathF.Max(1.2f, px * 1.15f) : MathF.Max(1f, px * 0.92f);
        float dotH = MathF.Max(1f, py * 0.92f);

        ReadOnlySpan<byte> rows = Get5x7Pattern(cp);
        for (int r = 0; r < 7; r++)
        {
            byte mask = rows[r];
            if (mask == 0) continue;
            float skew = italic ? (3 - r) * px * 0.18f : 0f;
            float ry = cell.Top + padY + r * py;
            for (int c = 0; c < 5; c++)
            {
                if (((mask >> (4 - c)) & 1) != 0)
                {
                    dc.FillRect(new Rect(cell.Left + padX + c * px + skew, ry, dotW, dotH), color);
                }
            }
        }
    }

    private static ReadOnlySpan<byte> Get5x7Pattern(uint cp)
    {
        if (cp >= 'a' && cp <= 'z') cp = cp - 'a' + 'A';
        return cp switch
        {
            'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
            'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
            'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
            'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
            'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
            'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
            'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
            'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
            'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
            'J' => [0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C],
            'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
            'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
            'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
            'N' => [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
            'O' => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
            'P' => [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
            'Q' => [0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D],
            'R' => [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
            'S' => [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
            'T' => [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
            'U' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
            'V' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
            'W' => [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
            'X' => [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
            'Y' => [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
            'Z' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
            '0' => [0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E],
            '1' => [0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E],
            '2' => [0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F],
            '3' => [0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E],
            '4' => [0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02],
            '5' => [0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E],
            '6' => [0x0E, 0x10, 0x1E, 0x11, 0x11, 0x11, 0x0E],
            '7' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08],
            '8' => [0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E],
            '9' => [0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C],
            '$' => [0x04, 0x0F, 0x14, 0x0E, 0x05, 0x1E, 0x04],
            '>' => [0x10, 0x08, 0x04, 0x02, 0x04, 0x08, 0x10],
            '<' => [0x02, 0x04, 0x08, 0x10, 0x08, 0x04, 0x02],
            '-' => [0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00],
            '_' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1F],
            '.' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C],
            ':' => [0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00],
            '/' => [0x01, 0x02, 0x04, 0x08, 0x10, 0x00, 0x00],
            '!' => [0x04, 0x04, 0x04, 0x04, 0x04, 0x00, 0x04],
            '?' => [0x0E, 0x11, 0x02, 0x04, 0x04, 0x00, 0x04],
            _ => [0x1F, 0x11, 0x15, 0x15, 0x11, 0x1F, 0x00],
        };
    }
}
