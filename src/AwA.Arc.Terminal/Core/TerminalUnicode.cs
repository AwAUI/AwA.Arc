using System.Globalization;
using System.Text;

namespace AwA.Arc.Terminal;

/// <summary>Unicode cell width, combining mark, and box-drawing classification helpers.</summary>
public static class TerminalUnicode
{
    public static bool IsCombining(int codepoint)
    {
        if (codepoint < 0x0300) return false;
        if (codepoint is >= 0x0300 and <= 0x036F) return true;
        if (codepoint is >= 0x1AB0 and <= 0x1AFF) return true;
        if (codepoint is >= 0x1DC0 and <= 0x1DFF) return true;
        if (codepoint is >= 0x20D0 and <= 0x20FF) return true;
        if (codepoint is >= 0xFE00 and <= 0xFE0F) return true;
        if (codepoint is >= 0xFE20 and <= 0xFE2F) return true;
        var cat = Rune.GetUnicodeCategory(new Rune(codepoint));
        return cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;
    }

    public static bool IsWide(int codepoint)
    {
        if (codepoint < 0x1100) return false;
        return codepoint is
            (>= 0x1100 and <= 0x115F) or
            0x2329 or 0x232A or
            (>= 0x2E80 and <= 0x303E) or
            (>= 0x3040 and <= 0xA4CF) or
            (>= 0xAC00 and <= 0xD7A3) or
            (>= 0xF900 and <= 0xFAFF) or
            (>= 0xFE10 and <= 0xFE19) or
            (>= 0xFE30 and <= 0xFE6F) or
            (>= 0xFF00 and <= 0xFF60) or
            (>= 0xFFE0 and <= 0xFFE6) or
            (>= 0x1F300 and <= 0x1FAFF) or
            (>= 0x20000 and <= 0x2FFFD) or
            (>= 0x30000 and <= 0x3FFFD);
    }

    public static bool IsBoxOrBlockGlyph(uint codepoint)
        => codepoint is (>= 0x2500 and <= 0x259F) or (>= 0xE0B0 and <= 0xE0B4);

    public static bool IsWordChar(uint codepoint)
    {
        if (codepoint == 0) return false;
        if (codepoint <= 0x7F)
        {
            char c = (char)codepoint;
            return char.IsLetterOrDigit(c) || c is '_' or '-' or '.' or '/';
        }

        return true;
    }
}
