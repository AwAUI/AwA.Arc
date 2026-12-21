using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace AwA.Arc.Terminal;

/// <summary>Immutable snapshot of one terminal screen frame decoupled from the underlying VT backend.</summary>
public sealed class FrameSnapshot
{
    public required long Generation { get; init; }
    public required int Columns { get; init; }
    public required RowSnapshot[] Rows { get; init; }
    public required CursorState Cursor { get; init; }
    public required TerminalPalette Palette { get; init; }
    public required ScrollbarState Scrollbar { get; init; }
    public CellSpan[] Selection { get; init; } = [];
    public SearchHighlights? Search { get; init; }
    public IReadOnlyList<string> Links { get; init; } = [];
    public IReadOnlyList<TerminalImagePlacement> Images { get; init; } = [];
    public bool RenderHeld { get; init; }

    public string? LinkOf(in ResolvedStyle style)
        => style.HyperlinkId > 0 && style.HyperlinkId <= Links.Count ? Links[style.HyperlinkId - 1] : null;
}

public sealed class RowSnapshot
{
    public required ulong RowId { get; init; }
    public required int Version { get; init; }
    public required ulong ContentHash { get; init; }
    public required ulong[] Cells { get; init; }
    public required ResolvedStyle[] Styles { get; init; }
    public required IReadOnlyDictionary<int, int[]>? Graphemes { get; init; }
    public required RowFlags Flags { get; init; }

    public string? TextAt(int column)
    {
        if ((uint)column >= (uint)Cells.Length) return null;
        ulong cell = Cells[column];
        uint cp = TCell.Codepoint(cell);
        if (cp == 0) return null;
        if (!TCell.HasGrapheme(cell) || Graphemes is null || !Graphemes.TryGetValue(column, out var extra))
        {
            return char.ConvertFromUtf32((int)cp);
        }

        var sb = new StringBuilder(char.ConvertFromUtf32((int)cp));
        foreach (int e in extra)
        {
            sb.Append(char.ConvertFromUtf32(e));
        }

        return sb.ToString();
    }

    public string GetPlainText()
    {
        var sb = new StringBuilder(Cells.Length);
        int lastNonSpace = -1;
        for (int i = 0; i < Cells.Length; i++)
        {
            ulong cell = Cells[i];
            if (TCell.Width(cell) == CellWidth.SpacerTail) continue;
            uint cp = TCell.Codepoint(cell);
            if (cp == 0 || cp == ' ')
            {
                sb.Append(' ');
            }
            else
            {
                sb.Append(TextAt(i));
                lastNonSpace = sb.Length - 1;
            }
        }

        return lastNonSpace < 0 ? string.Empty : sb.ToString(0, lastNonSpace + 1);
    }
}

[Flags]
public enum RowFlags : byte
{
    None = 0,
    SoftWrapped = 1,
    WrapContinuation = 2,
    PromptLine = 4,
    HasHyperlink = 8,
    KittyPlaceholder = 16,
}

/// <summary>Packed 64-bit terminal cell: codepoint (0..20), width (21..22), grapheme (23), style index (24..39), semantic (40..41), hyperlink (42).</summary>
public static class TCell
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong Pack(uint codepoint, CellWidth width, bool grapheme, int styleIndex, SemanticContent semantic, bool hyperlink, bool kittyPlaceholder = false)
        => (codepoint & 0x1FFFFFUL)
           | ((ulong)width << 21)
           | (grapheme ? 1UL << 23 : 0UL)
           | ((ulong)(ushort)styleIndex << 24)
           | ((ulong)semantic << 40)
           | (hyperlink ? 1UL << 42 : 0UL)
           | (kittyPlaceholder ? 1UL << 43 : 0UL);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Codepoint(ulong cell) => (uint)(cell & 0x1FFFFF);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CellWidth Width(ulong cell) => (CellWidth)((cell >> 21) & 3);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool HasGrapheme(ulong cell) => ((cell >> 23) & 1) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int StyleIndex(ulong cell) => (int)((cell >> 24) & 0xFFFF);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SemanticContent Semantic(ulong cell) => (SemanticContent)((cell >> 40) & 3);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Hyperlink(ulong cell) => ((cell >> 42) & 1) != 0;
}

public enum CellWidth : byte
{
    Narrow = 0,
    Wide = 1,
    SpacerTail = 2,
    SpacerHead = 3,
}

public enum SemanticContent : byte
{
    Output = 0,
    Input = 1,
    Prompt = 2,
}

public readonly record struct TerminalRgb(byte R, byte G, byte B);

/// <summary>32-bit terminal color: high byte tag (0=Default, 1=Palette, 2=RGB), low 24 bits payload.</summary>
public readonly record struct TerminalColor(uint Raw)
{
    public static readonly TerminalColor Default = new(0);

    public static TerminalColor Palette(byte index) => new((1u << 24) | index);

    public static TerminalColor Rgb(byte r, byte g, byte b) => new((2u << 24) | ((uint)r << 16) | ((uint)g << 8) | b);

    public bool IsDefault => Raw >> 24 == 0;
    public bool IsPalette => Raw >> 24 == 1;
    public bool IsRgb => Raw >> 24 == 2;
    public byte PaletteIndex => (byte)Raw;
    public TerminalRgb ToRgb() => new((byte)(Raw >> 16), (byte)(Raw >> 8), (byte)Raw);
}

[Flags]
public enum StyleFlags : byte
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Faint = 4,
    Blink = 8,
    Inverse = 16,
    Invisible = 32,
    Strikethrough = 64,
    Overline = 128,
}

public enum UnderlineStyle : byte
{
    None = 0,
    Single = 1,
    Double = 2,
    Curly = 3,
    Dotted = 4,
    Dashed = 5,
}

public readonly record struct ResolvedStyle(
    TerminalColor Foreground,
    TerminalColor Background,
    TerminalColor UnderlineColor,
    StyleFlags Flags,
    UnderlineStyle Underline,
    int HyperlinkId = 0)
{
    public static readonly ResolvedStyle Default = new(
        TerminalColor.Default,
        TerminalColor.Default,
        TerminalColor.Default,
        StyleFlags.None,
        UnderlineStyle.None,
        0);
}

public enum CursorStyle : byte
{
    Block = 0,
    Bar = 1,
    Underline = 2,
}

public readonly record struct CursorState(
    int Column,
    int Row,
    bool Visible,
    bool Blinking,
    CursorStyle Style,
    bool WideTail = false);

public readonly record struct ScrollbarState(long TotalRows, long Offset, int VisibleRows)
{
    public bool IsAtBottom => Offset + VisibleRows >= TotalRows;
}

public sealed class TerminalPalette
{
    public TerminalRgb Foreground { get; init; } = new(228, 228, 231);
    public TerminalRgb Background { get; init; } = new(20, 22, 27);
    public TerminalRgb Cursor { get; init; } = new(244, 244, 245);
    public TerminalRgb SelectionBackground { get; init; } = new(59, 130, 246);
    public TerminalRgb[] Colors { get; init; } = CreateDefault256();

    public static TerminalPalette DefaultDark { get; } = new();

    public static TerminalPalette DefaultLight { get; } = new()
    {
        Foreground = new(24, 24, 27),
        Background = new(250, 250, 252),
        Cursor = new(24, 24, 27),
        SelectionBackground = new(147, 197, 253),
        Colors = CreateDefault256(),
    };

    public TerminalRgb Resolve(TerminalColor color, bool isForeground)
    {
        if (color.IsDefault) return isForeground ? Foreground : Background;
        if (color.IsRgb) return color.ToRgb();
        int idx = color.PaletteIndex;
        return (uint)idx < (uint)Colors.Length ? Colors[idx] : Foreground;
    }

    public static TerminalRgb[] CreateDefault256()
    {
        var p = new TerminalRgb[256];
        // Standard 16 ANSI colors
        p[0] = new(24, 24, 27);
        p[1] = new(239, 68, 68);
        p[2] = new(34, 197, 94);
        p[3] = new(234, 179, 8);
        p[4] = new(59, 130, 246);
        p[5] = new(168, 85, 247);
        p[6] = new(6, 182, 212);
        p[7] = new(212, 212, 216);
        p[8] = new(113, 113, 122);
        p[9] = new(248, 113, 113);
        p[10] = new(74, 222, 128);
        p[11] = new(250, 204, 21);
        p[12] = new(96, 165, 250);
        p[13] = new(192, 132, 252);
        p[14] = new(34, 211, 238);
        p[15] = new(250, 250, 250);

        // 216-color 6x6x6 cube (16..231)
        byte[] steps = [0, 95, 135, 175, 215, 255];
        for (int i = 0; i < 216; i++)
        {
            int r = i / 36;
            int g = (i / 6) % 6;
            int b = i % 6;
            p[16 + i] = new(steps[r], steps[g], steps[b]);
        }

        // 24 grayscale steps (232..255)
        for (int i = 0; i < 24; i++)
        {
            byte v = (byte)(8 + i * 10);
            p[232 + i] = new(v, v, v);
        }

        return p;
    }
}
