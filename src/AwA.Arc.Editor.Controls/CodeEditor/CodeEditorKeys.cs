using AwAUI.Platform;
using AwAUI.UI;
using EditorKeyCode = AwA.Arc.Editor.KeyCode;
using EditorKeyCodeChord = AwA.Arc.Editor.KeyCodeChord;

namespace AwA.Arc;

/// <summary>
/// Maps AwAUI <see cref="KeyEvent"/> (<see cref="PhysicalKey"/> / W3C <see cref="KeyEvent.Key"/> / <see cref="KeyModifiers"/>)
/// onto <see cref="AwA.Arc.Editor.KeyCode"/> and <see cref="AwA.Arc.Editor.KeyCodeChord"/> so Monaco's keybinding resolver
/// handles every shortcut identically across platforms.
/// </summary>
internal static class CodeEditorKeys
{
    public static EditorKeyCode ToKeyCode(KeyEvent e)
    {
        var pk = FromPhysicalKey(e.PhysicalKey);
        if (pk != EditorKeyCode.Unknown) return pk;
        return FromLogicalKey(e.Key);
    }

    public static EditorKeyCodeChord ToChord(KeyEvent e)
    {
        var code = ToKeyCode(e);
        var mods = e.Modifiers;
        return new EditorKeyCodeChord(
            ctrlKey: (mods & KeyModifiers.Control) != 0,
            shiftKey: (mods & KeyModifiers.Shift) != 0,
            altKey: (mods & KeyModifiers.Alt) != 0,
            metaKey: (mods & KeyModifiers.Meta) != 0,
            keyCode: code);
    }

    public static bool IsModifier(KeyEvent e) => ToKeyCode(e) is
        EditorKeyCode.Shift or EditorKeyCode.Ctrl or EditorKeyCode.Alt or EditorKeyCode.Meta;

    private static EditorKeyCode FromPhysicalKey(PhysicalKey key)
    {
        if (key is >= PhysicalKey.KeyA and <= PhysicalKey.KeyZ)
        {
            return EditorKeyCode.KeyA + (key - PhysicalKey.KeyA);
        }
        if (key is >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9)
        {
            return EditorKeyCode.Digit0 + (key - PhysicalKey.Digit0);
        }
        if (key is >= PhysicalKey.Numpad0 and <= PhysicalKey.Numpad9)
        {
            return EditorKeyCode.Numpad0 + (key - PhysicalKey.Numpad0);
        }
        if (key is >= PhysicalKey.F1 and <= PhysicalKey.F12)
        {
            return EditorKeyCode.F1 + (key - PhysicalKey.F1);
        }
        return key switch
        {
            PhysicalKey.Backspace => EditorKeyCode.Backspace,
            PhysicalKey.Tab => EditorKeyCode.Tab,
            PhysicalKey.Enter or PhysicalKey.NumpadEnter => EditorKeyCode.Enter,
            PhysicalKey.ShiftLeft or PhysicalKey.ShiftRight => EditorKeyCode.Shift,
            PhysicalKey.ControlLeft or PhysicalKey.ControlRight => EditorKeyCode.Ctrl,
            PhysicalKey.AltLeft or PhysicalKey.AltRight => EditorKeyCode.Alt,
            PhysicalKey.MetaLeft or PhysicalKey.MetaRight => EditorKeyCode.Meta,
            PhysicalKey.Pause => EditorKeyCode.PauseBreak,
            PhysicalKey.CapsLock => EditorKeyCode.CapsLock,
            PhysicalKey.Escape => EditorKeyCode.Escape,
            PhysicalKey.Space => EditorKeyCode.Space,
            PhysicalKey.PageUp => EditorKeyCode.PageUp,
            PhysicalKey.PageDown => EditorKeyCode.PageDown,
            PhysicalKey.End => EditorKeyCode.End,
            PhysicalKey.Home => EditorKeyCode.Home,
            PhysicalKey.ArrowLeft => EditorKeyCode.LeftArrow,
            PhysicalKey.ArrowUp => EditorKeyCode.UpArrow,
            PhysicalKey.ArrowRight => EditorKeyCode.RightArrow,
            PhysicalKey.ArrowDown => EditorKeyCode.DownArrow,
            PhysicalKey.Insert => EditorKeyCode.Insert,
            PhysicalKey.Delete => EditorKeyCode.Delete,
            PhysicalKey.ContextMenu => EditorKeyCode.ContextMenu,
            PhysicalKey.NumLock => EditorKeyCode.NumLock,
            PhysicalKey.ScrollLock => EditorKeyCode.ScrollLock,
            PhysicalKey.Semicolon => EditorKeyCode.Semicolon,
            PhysicalKey.Equal => EditorKeyCode.Equal,
            PhysicalKey.Comma => EditorKeyCode.Comma,
            PhysicalKey.Minus => EditorKeyCode.Minus,
            PhysicalKey.Period => EditorKeyCode.Period,
            PhysicalKey.Slash => EditorKeyCode.Slash,
            PhysicalKey.Backquote => EditorKeyCode.Backquote,
            PhysicalKey.BracketLeft => EditorKeyCode.BracketLeft,
            PhysicalKey.Backslash => EditorKeyCode.Backslash,
            PhysicalKey.BracketRight => EditorKeyCode.BracketRight,
            PhysicalKey.Quote => EditorKeyCode.Quote,
            PhysicalKey.IntlBackslash => EditorKeyCode.IntlBackslash,
            _ => EditorKeyCode.Unknown,
        };
    }

    private static EditorKeyCode FromLogicalKey(string? key)
    {
        if (string.IsNullOrEmpty(key)) return EditorKeyCode.Unknown;
        if (key.Length == 1)
        {
            var ch = key[0];
            if (ch is >= 'a' and <= 'z') return EditorKeyCode.KeyA + (ch - 'a');
            if (ch is >= 'A' and <= 'Z') return EditorKeyCode.KeyA + (ch - 'A');
            if (ch is >= '0' and <= '9') return EditorKeyCode.Digit0 + (ch - '0');
            return ch switch
            {
                ' ' => EditorKeyCode.Space,
                ';' or ':' => EditorKeyCode.Semicolon,
                '=' or '+' => EditorKeyCode.Equal,
                ',' or '<' => EditorKeyCode.Comma,
                '-' or '_' => EditorKeyCode.Minus,
                '.' or '>' => EditorKeyCode.Period,
                '/' or '?' => EditorKeyCode.Slash,
                '`' or '~' => EditorKeyCode.Backquote,
                '[' or '{' => EditorKeyCode.BracketLeft,
                '\\' or '|' => EditorKeyCode.Backslash,
                ']' or '}' => EditorKeyCode.BracketRight,
                '\'' or '"' => EditorKeyCode.Quote,
                _ => EditorKeyCode.Unknown,
            };
        }
        return key switch
        {
            "Backspace" => EditorKeyCode.Backspace,
            "Tab" => EditorKeyCode.Tab,
            "Enter" => EditorKeyCode.Enter,
            "Shift" => EditorKeyCode.Shift,
            "Control" => EditorKeyCode.Ctrl,
            "Alt" => EditorKeyCode.Alt,
            "Meta" => EditorKeyCode.Meta,
            "Escape" => EditorKeyCode.Escape,
            "PageUp" => EditorKeyCode.PageUp,
            "PageDown" => EditorKeyCode.PageDown,
            "End" => EditorKeyCode.End,
            "Home" => EditorKeyCode.Home,
            "ArrowLeft" => EditorKeyCode.LeftArrow,
            "ArrowUp" => EditorKeyCode.UpArrow,
            "ArrowRight" => EditorKeyCode.RightArrow,
            "ArrowDown" => EditorKeyCode.DownArrow,
            "Insert" => EditorKeyCode.Insert,
            "Delete" => EditorKeyCode.Delete,
            "F1" => EditorKeyCode.F1,
            "F2" => EditorKeyCode.F2,
            "F3" => EditorKeyCode.F3,
            "F4" => EditorKeyCode.F4,
            "F5" => EditorKeyCode.F5,
            "F6" => EditorKeyCode.F6,
            "F7" => EditorKeyCode.F7,
            "F8" => EditorKeyCode.F8,
            "F9" => EditorKeyCode.F9,
            "F10" => EditorKeyCode.F10,
            "F11" => EditorKeyCode.F11,
            "F12" => EditorKeyCode.F12,
            _ => EditorKeyCode.Unknown,
        };
    }
}
