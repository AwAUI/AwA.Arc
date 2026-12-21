using System;
using System.Text;

namespace AwA.Arc.Terminal;

[Flags]
public enum TerminalKeyModifiers : byte
{
    None = 0,
    Shift = 1,
    Alt = 2,
    Control = 4,
    Meta = 8,
}

public readonly record struct TerminalKeyEvent(
    string Key,
    TerminalKeyModifiers Modifiers = TerminalKeyModifiers.None,
    string? Text = null)
{
    public TerminalKeyEventKind Kind { get; init; } = TerminalKeyEventKind.Press;
    public ushort VirtualKey { get; init; }
    public ushort ScanCode { get; init; }
    public char BaseLayoutChar { get; init; }
}

/// <summary>Encodes keyboard events, IME committed text, and bracketed paste into VT/xterm byte sequences.</summary>
public static partial class TerminalInputEncoder
{
    public static byte[] EncodeKey(TerminalKeyEvent keyEvent, bool applicationCursorKeys = false)
    {
        int modParam = ComputeXtermModifier(keyEvent.Modifiers);
        string key = keyEvent.Key ?? string.Empty;

        string? seq = key switch
        {
            "Enter" or "Return" => "\r",
            "Tab" => (keyEvent.Modifiers & TerminalKeyModifiers.Shift) != 0 ? "\x1b[Z" : "\t",
            "Backspace" => (keyEvent.Modifiers & TerminalKeyModifiers.Alt) != 0 ? "\x1b\x7f" : "\x7f",
            "Escape" => "\x1b",
            "ArrowUp" or "Up" => EncodeCursorKey('A', modParam, applicationCursorKeys),
            "ArrowDown" or "Down" => EncodeCursorKey('B', modParam, applicationCursorKeys),
            "ArrowRight" or "Right" => EncodeCursorKey('C', modParam, applicationCursorKeys),
            "ArrowLeft" or "Left" => EncodeCursorKey('D', modParam, applicationCursorKeys),
            "Home" => EncodeCursorKey('H', modParam, applicationCursorKeys),
            "End" => EncodeCursorKey('F', modParam, applicationCursorKeys),
            "Insert" => EncodeTildeKey(2, modParam),
            "Delete" => EncodeTildeKey(3, modParam),
            "PageUp" => EncodeTildeKey(5, modParam),
            "PageDown" => EncodeTildeKey(6, modParam),
            "F1" => modParam > 1 ? $"\x1b[1;{modParam}P" : "\x1bOP",
            "F2" => modParam > 1 ? $"\x1b[1;{modParam}Q" : "\x1bOQ",
            "F3" => modParam > 1 ? $"\x1b[1;{modParam}R" : "\x1bOR",
            "F4" => modParam > 1 ? $"\x1b[1;{modParam}S" : "\x1bOS",
            "F5" => EncodeTildeKey(15, modParam),
            "F6" => EncodeTildeKey(17, modParam),
            "F7" => EncodeTildeKey(18, modParam),
            "F8" => EncodeTildeKey(19, modParam),
            "F9" => EncodeTildeKey(20, modParam),
            "F10" => EncodeTildeKey(21, modParam),
            "F11" => EncodeTildeKey(23, modParam),
            "F12" => EncodeTildeKey(24, modParam),
            _ => null,
        };

        if (seq is not null)
        {
            return Encoding.UTF8.GetBytes(seq);
        }

        // Ctrl+A .. Ctrl+Z
        if ((keyEvent.Modifiers & TerminalKeyModifiers.Control) != 0 && key.Length == 1)
        {
            char c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z')
            {
                byte ctrl = (byte)(c - 'A' + 1);
                return (keyEvent.Modifiers & TerminalKeyModifiers.Alt) != 0 ? [(byte)0x1b, ctrl] : [ctrl];
            }
            if (c == '[') return [0x1b];
            if (c == '\\') return [0x1c];
            if (c == ']') return [0x1d];
        }

        string text = !string.IsNullOrEmpty(keyEvent.Text) ? keyEvent.Text : (key.Length == 1 ? key : string.Empty);
        if (text.Length == 0)
        {
            return [];
        }

        if ((keyEvent.Modifiers & TerminalKeyModifiers.Alt) != 0)
        {
            return Encoding.UTF8.GetBytes("\x1b" + text);
        }

        return Encoding.UTF8.GetBytes(text);
    }

    public static byte[] EncodePaste(string text, bool bracketedPasteMode)
    {
        if (string.IsNullOrEmpty(text)) return [];
        if (!bracketedPasteMode) return Encoding.UTF8.GetBytes(text);
        string sanitized = text.Replace("\x1b[201~", string.Empty, StringComparison.Ordinal);
        return Encoding.UTF8.GetBytes("\x1b[200~" + sanitized + "\x1b[201~");
    }

    private static int ComputeXtermModifier(TerminalKeyModifiers m)
    {
        int v = 1;
        if ((m & TerminalKeyModifiers.Shift) != 0) v += 1;
        if ((m & TerminalKeyModifiers.Alt) != 0) v += 2;
        if ((m & TerminalKeyModifiers.Control) != 0) v += 4;
        return v;
    }

    private static string EncodeCursorKey(char code, int modParam, bool appMode)
    {
        if (modParam > 1) return $"\x1b[1;{modParam}{code}";
        return appMode ? $"\x1bO{code}" : $"\x1b[{code}";
    }

    private static string EncodeTildeKey(int num, int modParam)
        => modParam > 1 ? $"\x1b[{num};{modParam}~" : $"\x1b[{num}~";
}
