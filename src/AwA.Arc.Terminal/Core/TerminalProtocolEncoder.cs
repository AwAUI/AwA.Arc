using System;
using System.Buffers;
using System.Buffers.Text;
using System.Globalization;
using System.Text;
using AwAUI.Platform;

namespace AwA.Arc.Terminal;

public static partial class TerminalInputEncoder
{
    /// <summary>
    /// Encodes a keyboard event using the highest-priority active terminal input protocol:
    /// ConPTY <c>win32-input-mode</c>, Kitty Keyboard Protocol, xterm <c>modifyOtherKeys</c>, or legacy VT/xterm.
    /// </summary>
    public static byte[] EncodeKey(TerminalKeyEvent keyEvent, in TerminalInputModeState modes)
    {
        if (modes.Win32InputMode)
        {
            return EncodeWin32Input(keyEvent);
        }

        if (modes.KittyKeyboard != KittyKeyboardFlags.None)
        {
            return EncodeKittyKeyboard(keyEvent, modes.KittyKeyboard, modes.ApplicationCursorKeys);
        }

        if (modes.ModifyOtherKeysLevel > 0)
        {
            return EncodeModifyOtherKeys(keyEvent, modes.ModifyOtherKeysLevel, modes.ApplicationCursorKeys);
        }

        if (keyEvent.Kind == TerminalKeyEventKind.Release)
        {
            return [];
        }

        return EncodeKey(keyEvent, modes.ApplicationCursorKeys);
    }

    /// <summary>Encodes a mouse event according to active DECSET mouse tracking and coordinate encoding modes.</summary>
    public static byte[] EncodeMouse(TerminalMouseEvent mouseEvent, in TerminalInputModeState modes)
    {
        switch (modes.MouseTracking)
        {
            case TerminalMouseTrackingMode.None:
                return [];

            case TerminalMouseTrackingMode.X10:
                if (mouseEvent.Kind != TerminalMouseEventKind.Press ||
                    mouseEvent.Button is not (TerminalMouseButton.Left or TerminalMouseButton.Middle or TerminalMouseButton.Right))
                {
                    return [];
                }
                break;

            case TerminalMouseTrackingMode.Normal:
                if (mouseEvent.Kind == TerminalMouseEventKind.Move)
                {
                    return [];
                }
                break;

            case TerminalMouseTrackingMode.ButtonEvent:
                if (mouseEvent.Kind == TerminalMouseEventKind.Move && mouseEvent.Button == TerminalMouseButton.None)
                {
                    return [];
                }
                break;

            case TerminalMouseTrackingMode.AnyEvent:
                break;

            default:
                return [];
        }

        int cb = mouseEvent.Kind switch
        {
            TerminalMouseEventKind.WheelUp => 64,
            TerminalMouseEventKind.WheelDown => 65,
            TerminalMouseEventKind.WheelLeft => 66,
            TerminalMouseEventKind.WheelRight => 67,
            TerminalMouseEventKind.Release when modes.MouseEncoding != TerminalMouseEncoding.Sgr => 3,
            _ => mouseEvent.Button switch
            {
                TerminalMouseButton.Left => 0,
                TerminalMouseButton.Middle => 1,
                TerminalMouseButton.Right => 2,
                _ => 3,
            },
        };

        if (mouseEvent.Kind == TerminalMouseEventKind.Move)
        {
            cb |= 32;
        }

        if (modes.MouseTracking != TerminalMouseTrackingMode.X10)
        {
            if ((mouseEvent.Modifiers & TerminalKeyModifiers.Shift) != 0) cb += 4;
            if ((mouseEvent.Modifiers & TerminalKeyModifiers.Alt) != 0) cb += 8;
            if ((mouseEvent.Modifiers & TerminalKeyModifiers.Control) != 0) cb += 16;
        }

        int x = Math.Max(1, mouseEvent.Column + 1);
        int y = Math.Max(1, mouseEvent.Row + 1);

        switch (modes.MouseEncoding)
        {
            case TerminalMouseEncoding.Sgr:
            {
                Span<byte> buf = stackalloc byte[32];
                buf[0] = 0x1B;
                buf[1] = (byte)'[';
                buf[2] = (byte)'<';
                int len = 3;
                Utf8Formatter.TryFormat(cb, buf[len..], out int w);
                len += w;
                buf[len++] = (byte)';';
                Utf8Formatter.TryFormat(x, buf[len..], out w);
                len += w;
                buf[len++] = (byte)';';
                Utf8Formatter.TryFormat(y, buf[len..], out w);
                len += w;
                buf[len++] = mouseEvent.Kind == TerminalMouseEventKind.Release ? (byte)'m' : (byte)'M';
                return buf[..len].ToArray();
            }

            case TerminalMouseEncoding.Utf8:
            {
                int cx = Math.Min(x, 2015);
                int cy = Math.Min(y, 2015);
                Span<byte> buffer = stackalloc byte[12];
                buffer[0] = 0x1B;
                buffer[1] = (byte)'[';
                buffer[2] = (byte)'M';
                int len = 3;
                len += new Rune(cb + 32).EncodeToUtf8(buffer[len..]);
                len += new Rune(cx + 32).EncodeToUtf8(buffer[len..]);
                len += new Rune(cy + 32).EncodeToUtf8(buffer[len..]);
                return buffer[..len].ToArray();
            }

            default:
            {
                int cx = Math.Min(x, 223);
                int cy = Math.Min(y, 223);
                int legacyCb = mouseEvent.Kind == TerminalMouseEventKind.Release ? ((cb & ~3) | 3) : cb;
                return
                [
                    0x1B,
                    (byte)'[',
                    (byte)'M',
                    (byte)(legacyCb + 32),
                    (byte)(cx + 32),
                    (byte)(cy + 32),
                ];
            }
        }
    }

    /// <summary>Encodes focus gained/lost reports (DECSET 1004).</summary>
    public static byte[] EncodeFocus(bool focused, bool focusReporting)
    {
        if (!focusReporting)
        {
            return [];
        }

        return focused
            ? [0x1B, (byte)'[', (byte)'I']
            : [0x1B, (byte)'[', (byte)'O'];
    }

    /// <summary>Encodes wheel scroll deltas as Up/Down cursor key sequences for DECSET 1007 alternate scroll mode.</summary>
    public static byte[] EncodeAlternateScroll(int deltaLines, bool applicationCursorKeys)
    {
        if (deltaLines == 0)
        {
            return [];
        }

        int count = deltaLines == int.MinValue ? 64 : Math.Min(Math.Abs(deltaLines), 64);
        byte prefix = applicationCursorKeys ? (byte)'O' : (byte)'[';
        byte direction = deltaLines < 0 ? (byte)'A' : (byte)'B';

        byte[] result = new byte[count * 3];
        for (int i = 0; i < count; i++)
        {
            int offset = i * 3;
            result[offset] = 0x1B;
            result[offset + 1] = prefix;
            result[offset + 2] = direction;
        }

        return result;
    }

    /// <summary>Maps an <see cref="AwAUI.Platform.PhysicalKey"/> (with logical key fallback) to Windows virtual-key and XT/AT scan codes.</summary>
    public static bool TryMapPhysicalKeyToWin32(
        PhysicalKey physicalKey,
        string? logicalKey,
        out ushort virtualKey,
        out ushort scanCode)
    {
        if (physicalKey != PhysicalKey.Unknown && TryMapPhysicalKeyCore(physicalKey, out virtualKey, out scanCode))
        {
            return true;
        }

        return TryMapLogicalKeyToWin32(logicalKey, null, out virtualKey, out scanCode);
    }

    private static byte[] EncodeWin32Input(TerminalKeyEvent keyEvent)
    {
        string key = keyEvent.Key ?? string.Empty;
        int kd = keyEvent.Kind == TerminalKeyEventKind.Release ? 0 : 1;
        int cs = 0;
        if ((keyEvent.Modifiers & TerminalKeyModifiers.Shift) != 0) cs |= 0x10;
        if ((keyEvent.Modifiers & TerminalKeyModifiers.Control) != 0) cs |= 0x08;
        if ((keyEvent.Modifiers & TerminalKeyModifiers.Alt) != 0) cs |= 0x02;

        ushort vk = keyEvent.VirtualKey;
        ushort sc = keyEvent.ScanCode;
        if (vk == 0 || sc == 0)
        {
            TryMapLogicalKeyToWin32(key, keyEvent.Text, out ushort mappedVk, out ushort mappedSc);
            if (vk == 0) vk = mappedVk;
            if (sc == 0) sc = mappedSc;
        }

        if (IsWin32NonCharKey(key))
        {
            return FormatWin32KeyEvent(vk, sc, 0, kd, cs);
        }

        int specialUc = key switch
        {
            "Enter" or "Return" => 0x0D,
            "Tab" => 0x09,
            "Backspace" => 0x08,
            "Escape" => 0x1B,
            "Space" or " " => 0x20,
            _ => -1,
        };

        if (specialUc >= 0)
        {
            return FormatWin32KeyEvent(vk, sc, specialUc, kd, cs);
        }

        if (!string.IsNullOrEmpty(keyEvent.Text))
        {
            if (keyEvent.Text.Length == 1)
            {
                int uc = ResolveWin32CharCode(keyEvent.Text[0], keyEvent.Modifiers, fromText: true);
                return FormatWin32KeyEvent(vk, sc, uc, kd, cs);
            }

            var sb = new StringBuilder(keyEvent.Text.Length * 20);
            for (int i = 0; i < keyEvent.Text.Length; i++)
            {
                ushort charVk = i == 0 ? vk : (ushort)0;
                ushort charSc = i == 0 ? sc : (ushort)0;
                sb.Append(CultureInfo.InvariantCulture, $"\x1b[{charVk};{charSc};{(int)keyEvent.Text[i]};{kd};{cs};1_");
            }

            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        if (key.Length == 1)
        {
            int uc = ResolveWin32CharCode(key[0], keyEvent.Modifiers, fromText: false);
            return FormatWin32KeyEvent(vk, sc, uc, kd, cs);
        }

        return FormatWin32KeyEvent(vk, sc, 0, kd, cs);
    }

    private static byte[] FormatWin32KeyEvent(ushort vk, ushort sc, int uc, int kd, int cs)
    {
        Span<byte> buf = stackalloc byte[48];
        buf[0] = 0x1B;
        buf[1] = (byte)'[';
        int len = 2;
        Utf8Formatter.TryFormat(vk, buf[len..], out int w);
        len += w;
        buf[len++] = (byte)';';
        Utf8Formatter.TryFormat(sc, buf[len..], out w);
        len += w;
        buf[len++] = (byte)';';
        Utf8Formatter.TryFormat(uc, buf[len..], out w);
        len += w;
        buf[len++] = (byte)';';
        Utf8Formatter.TryFormat(kd, buf[len..], out w);
        len += w;
        buf[len++] = (byte)';';
        Utf8Formatter.TryFormat(cs, buf[len..], out w);
        len += w;
        buf[len++] = (byte)';';
        buf[len++] = (byte)'1';
        buf[len++] = (byte)'_';
        return buf[..len].ToArray();
    }

    private static int ResolveWin32CharCode(char c, TerminalKeyModifiers modifiers, bool fromText)
    {
        if ((modifiers & TerminalKeyModifiers.Control) != 0)
        {
            if (c < 0x20)
            {
                return c;
            }

            char upper = char.ToUpperInvariant(c);
            if (upper is >= 'A' and <= 'Z')
            {
                return upper - 'A' + 1;
            }

            if (upper == '[') return 0x1B;
            if (upper == '\\') return 0x1C;
            if (upper == ']') return 0x1D;
            return c;
        }

        if (!fromText && (modifiers & TerminalKeyModifiers.Shift) != 0 && c is >= 'a' and <= 'z')
        {
            return char.ToUpperInvariant(c);
        }

        return c;
    }

    private static bool IsWin32NonCharKey(string key) => key switch
    {
        "ArrowUp" or "Up" or "ArrowDown" or "Down" or "ArrowLeft" or "Left" or "ArrowRight" or "Right"
            or "Home" or "End" or "Insert" or "Delete" or "PageUp" or "PageDown"
            or "F1" or "F2" or "F3" or "F4" or "F5" or "F6" or "F7" or "F8" or "F9" or "F10" or "F11" or "F12"
            or "F13" or "F14" or "F15" or "F16" or "F17" or "F18" or "F19" or "F20" or "F21" or "F22" or "F23" or "F24"
            or "Shift" or "ShiftLeft" or "ShiftRight"
            or "Control" or "ControlLeft" or "ControlRight"
            or "Alt" or "AltLeft" or "AltRight"
            or "Meta" or "MetaLeft" or "MetaRight" or "Super" or "SuperLeft" or "SuperRight"
            or "CapsLock" or "NumLock" or "ScrollLock" or "PrintScreen" or "Pause" or "ContextMenu" => true,
        _ => false,
    };

    private static byte[] EncodeKittyKeyboard(
        TerminalKeyEvent keyEvent,
        KittyKeyboardFlags flags,
        bool applicationCursorKeys)
    {
        TerminalKeyEventKind kind = keyEvent.Kind == 0 ? TerminalKeyEventKind.Press : keyEvent.Kind;
        bool reportEvents = (flags & KittyKeyboardFlags.ReportEventTypes) != 0;
        if (kind == TerminalKeyEventKind.Release && !reportEvents)
        {
            return [];
        }

        bool disambiguate = (flags & KittyKeyboardFlags.DisambiguateEscapeCodes) != 0;
        bool reportAlternate = (flags & KittyKeyboardFlags.ReportAlternateKeys) != 0;
        bool reportAll = (flags & KittyKeyboardFlags.ReportAllKeysAsEscapeCodes) != 0;
        bool reportText = (flags & KittyKeyboardFlags.ReportAssociatedText) != 0;

        int mod = ComputeKittyModifier(keyEvent.Modifiers);
        bool needEventSuffix = reportEvents && kind != TerminalKeyEventKind.Press;
        int eventType = (int)kind;
        string key = keyEvent.Key ?? string.Empty;

        // 1. Functional CSI letter keys: Arrows, Home, End, F1-F4
        char csiLetter = key switch
        {
            "ArrowUp" or "Up" => 'A',
            "ArrowDown" or "Down" => 'B',
            "ArrowRight" or "Right" => 'C',
            "ArrowLeft" or "Left" => 'D',
            "Home" => 'H',
            "End" => 'F',
            "F1" => 'P',
            "F2" => 'Q',
            "F3" => 'R',
            "F4" => 'S',
            _ => '\0',
        };

        if (csiLetter != '\0')
        {
            if (disambiguate || reportAll || mod > 1 || needEventSuffix)
            {
                return FormatKittyCsiLetter(csiLetter, mod, needEventSuffix, eventType);
            }

            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        // 2. Functional CSI tilde keys: Insert, Delete, PageUp, PageDown, F5-F12
        int tildeNum = key switch
        {
            "Insert" => 2,
            "Delete" => 3,
            "PageUp" => 5,
            "PageDown" => 6,
            "F5" => 15,
            "F6" => 17,
            "F7" => 18,
            "F8" => 19,
            "F9" => 20,
            "F10" => 21,
            "F11" => 23,
            "F12" => 24,
            _ => 0,
        };

        if (tildeNum != 0)
        {
            return FormatKittyCsiTilde(tildeNum, mod, needEventSuffix, eventType);
        }

        // 3. Escape
        if (key == "Escape")
        {
            if (disambiguate || reportAll || mod > 1 || needEventSuffix)
            {
                return FormatKittyCsiU(27, 0, 0, mod, needEventSuffix, eventType, associatedText: null);
            }

            return [0x1B];
        }

        // 4. Enter, Tab, Backspace
        int controlKeyCode = key switch
        {
            "Enter" or "Return" => 13,
            "Tab" => 9,
            "Backspace" => 127,
            _ => 0,
        };

        if (controlKeyCode != 0)
        {
            if (reportAll || needEventSuffix || (mod > 1 && disambiguate))
            {
                return FormatKittyCsiU(controlKeyCode, 0, 0, mod, needEventSuffix, eventType, associatedText: null);
            }

            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        // 5. Modifier-only and lock keys
        int kittyModifierKeyCode = key switch
        {
            "CapsLock" => 57358,
            "ScrollLock" => 57359,
            "NumLock" => 57360,
            "PrintScreen" => 57361,
            "Pause" => 57362,
            "ContextMenu" or "Menu" => 57363,
            "Shift" or "ShiftLeft" => 57441,
            "Control" or "ControlLeft" => 57442,
            "Alt" or "AltLeft" => 57443,
            "Meta" or "MetaLeft" or "Super" or "SuperLeft" => 57444,
            "ShiftRight" => 57447,
            "ControlRight" => 57448,
            "AltRight" => 57449,
            "MetaRight" or "SuperRight" => 57450,
            _ => 0,
        };

        if (kittyModifierKeyCode != 0)
        {
            return reportAll
                ? FormatKittyCsiU(kittyModifierKeyCode, 0, 0, mod, needEventSuffix, eventType, associatedText: null)
                : [];
        }

        // 6. Space and printable characters
        bool hasShift = (keyEvent.Modifiers & TerminalKeyModifiers.Shift) != 0;
        bool hasNonShiftMod = (keyEvent.Modifiers & (TerminalKeyModifiers.Alt | TerminalKeyModifiers.Control | TerminalKeyModifiers.Meta)) != 0;

        string producedText;
        if (!string.IsNullOrEmpty(keyEvent.Text))
        {
            producedText = keyEvent.Text;
        }
        else if (key == "Space")
        {
            producedText = " ";
        }
        else if (TryDecodeSingleRune(key, out Rune singleKeyRune))
        {
            producedText = hasShift && singleKeyRune.Value is >= 'a' and <= 'z'
                ? ((char)(singleKeyRune.Value - 32)).ToString()
                : key;
        }
        else
        {
            producedText = string.Empty;
        }

        bool hasKeyRune;
        Rune keyRune;
        if (key == "Space")
        {
            hasKeyRune = true;
            keyRune = new Rune(' ');
        }
        else if (TryDecodeSingleRune(key, out keyRune))
        {
            hasKeyRune = true;
        }
        else if (TryDecodeSingleRune(producedText, out keyRune))
        {
            hasKeyRune = true;
        }
        else
        {
            hasKeyRune = false;
            keyRune = default;
        }

        if (!hasKeyRune)
        {
            if (producedText.Length > 0 && kind != TerminalKeyEventKind.Release)
            {
                return Encoding.UTF8.GetBytes(producedText);
            }

            return [];
        }

        bool shouldEncodeCsiU = reportAll || needEventSuffix || (hasNonShiftMod && disambiguate);
        if (!shouldEncodeCsiU)
        {
            if (!hasNonShiftMod && producedText.Length > 0)
            {
                return Encoding.UTF8.GetBytes(producedText);
            }

            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        int baseCp;
        int shiftedCp = 0;
        int baseLayoutCp = 0;

        if (hasShift)
        {
            int shiftedCandidate = TryDecodeSingleRune(producedText, out Rune prodRune)
                ? prodRune.Value
                : (keyRune.Value is >= 'a' and <= 'z' ? keyRune.Value - 32 : keyRune.Value);

            if (keyEvent.BaseLayoutChar != '\0')
            {
                baseCp = char.ToLowerInvariant(keyEvent.BaseLayoutChar);
            }
            else if (Rune.IsUpper(keyRune))
            {
                baseCp = Rune.ToLowerInvariant(keyRune).Value;
            }
            else
            {
                baseCp = keyRune.Value;
            }

            if (reportAlternate && shiftedCandidate != baseCp)
            {
                shiftedCp = shiftedCandidate;
            }
        }
        else
        {
            baseCp = Rune.IsUpper(keyRune) ? Rune.ToLowerInvariant(keyRune).Value : keyRune.Value;
        }

        if (reportAlternate && keyEvent.BaseLayoutChar != '\0')
        {
            int layoutCp = char.ToLowerInvariant(keyEvent.BaseLayoutChar);
            if (layoutCp != baseCp)
            {
                baseLayoutCp = layoutCp;
            }
        }

        string? associatedText = reportText && kind != TerminalKeyEventKind.Release && !hasNonShiftMod && producedText.Length > 0
            ? producedText
            : null;

        return FormatKittyCsiU(baseCp, shiftedCp, baseLayoutCp, mod, needEventSuffix, eventType, associatedText);
    }

    private static int ComputeKittyModifier(TerminalKeyModifiers m)
    {
        int v = 1;
        if ((m & TerminalKeyModifiers.Shift) != 0) v += 1;
        if ((m & TerminalKeyModifiers.Alt) != 0) v += 2;
        if ((m & TerminalKeyModifiers.Control) != 0) v += 4;
        if ((m & TerminalKeyModifiers.Meta) != 0) v += 8;
        return v;
    }

    private static byte[] FormatKittyCsiLetter(char letter, int mod, bool needEventSuffix, int eventType)
    {
        if (needEventSuffix)
        {
            string seq = string.Create(CultureInfo.InvariantCulture, $"\x1b[1;{mod}:{eventType}{letter}");
            return Encoding.ASCII.GetBytes(seq);
        }

        if (mod > 1)
        {
            string seq = string.Create(CultureInfo.InvariantCulture, $"\x1b[1;{mod}{letter}");
            return Encoding.ASCII.GetBytes(seq);
        }

        return [0x1B, (byte)'[', (byte)letter];
    }

    private static byte[] FormatKittyCsiTilde(int num, int mod, bool needEventSuffix, int eventType)
    {
        if (needEventSuffix)
        {
            string seq = string.Create(CultureInfo.InvariantCulture, $"\x1b[{num};{mod}:{eventType}~");
            return Encoding.ASCII.GetBytes(seq);
        }

        if (mod > 1)
        {
            string seq = string.Create(CultureInfo.InvariantCulture, $"\x1b[{num};{mod}~");
            return Encoding.ASCII.GetBytes(seq);
        }

        string plain = string.Create(CultureInfo.InvariantCulture, $"\x1b[{num}~");
        return Encoding.ASCII.GetBytes(plain);
    }

    private static byte[] FormatKittyCsiU(
        int baseCp,
        int shiftedCp,
        int baseLayoutCp,
        int mod,
        bool needEventSuffix,
        int eventType,
        string? associatedText)
    {
        var sb = new StringBuilder(32);
        sb.Append("\x1b[");
        sb.Append(baseCp.ToString(CultureInfo.InvariantCulture));

        if (shiftedCp != 0)
        {
            sb.Append(':');
            sb.Append(shiftedCp.ToString(CultureInfo.InvariantCulture));
            if (baseLayoutCp != 0)
            {
                sb.Append(':');
                sb.Append(baseLayoutCp.ToString(CultureInfo.InvariantCulture));
            }
        }
        else if (baseLayoutCp != 0)
        {
            sb.Append("::");
            sb.Append(baseLayoutCp.ToString(CultureInfo.InvariantCulture));
        }

        bool hasModField = mod > 1 || needEventSuffix;
        bool hasTextField = false;
        StringBuilder? textCodes = null;

        if (!string.IsNullOrEmpty(associatedText))
        {
            foreach (Rune r in associatedText.EnumerateRunes())
            {
                if (r.Value < 0x20 || r.Value == 0x7F)
                {
                    continue;
                }

                textCodes ??= new StringBuilder(16);
                if (hasTextField)
                {
                    textCodes.Append(':');
                }

                textCodes.Append(r.Value.ToString(CultureInfo.InvariantCulture));
                hasTextField = true;
            }
        }

        if (hasModField || hasTextField)
        {
            sb.Append(';');
            if (hasModField)
            {
                sb.Append(mod.ToString(CultureInfo.InvariantCulture));
                if (needEventSuffix)
                {
                    sb.Append(':');
                    sb.Append(eventType.ToString(CultureInfo.InvariantCulture));
                }
            }

            if (hasTextField && textCodes is not null)
            {
                sb.Append(';');
                sb.Append(textCodes);
            }
        }

        sb.Append('u');
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static byte[] EncodeModifyOtherKeys(
        TerminalKeyEvent keyEvent,
        int level,
        bool applicationCursorKeys)
    {
        if (keyEvent.Kind == TerminalKeyEventKind.Release)
        {
            return [];
        }

        int mod = ComputeKittyModifier(keyEvent.Modifiers);
        if (mod <= 1)
        {
            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        string key = keyEvent.Key ?? string.Empty;
        TerminalKeyModifiers m = keyEvent.Modifiers;
        bool hasShift = (m & TerminalKeyModifiers.Shift) != 0;
        bool hasCtrl = (m & TerminalKeyModifiers.Control) != 0;
        bool hasMeta = (m & TerminalKeyModifiers.Meta) != 0;

        switch (key)
        {
            case "Enter":
            case "Return":
                return FormatModifyOtherKey(mod, 13);

            case "Tab":
                if (level == 1 && m == TerminalKeyModifiers.Shift)
                {
                    return EncodeKey(keyEvent, applicationCursorKeys);
                }
                return FormatModifyOtherKey(mod, 9);

            case "Backspace":
                if (level == 1 && m == TerminalKeyModifiers.Alt)
                {
                    return EncodeKey(keyEvent, applicationCursorKeys);
                }
                return FormatModifyOtherKey(mod, 127);

            case "Escape":
                return FormatModifyOtherKey(mod, 27);

            case "Space":
            case " ":
                if (level == 1 && m == TerminalKeyModifiers.Alt)
                {
                    return EncodeKey(keyEvent, applicationCursorKeys);
                }
                return FormatModifyOtherKey(mod, 32);
        }

        // Functional keys always use standard xterm legacy CSI forms
        if (IsWin32NonCharKey(key))
        {
            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        // Printable characters
        int codepoint = ResolveModifyOtherKeyCodepoint(keyEvent, key, hasShift);
        if (codepoint <= 0)
        {
            return EncodeKey(keyEvent, applicationCursorKeys);
        }

        if (level >= 2)
        {
            return FormatModifyOtherKey(mod, codepoint);
        }

        // Level 1: only keys without distinct legacy encodings
        if (hasMeta)
        {
            return FormatModifyOtherKey(mod, codepoint);
        }

        if (hasCtrl && hasShift)
        {
            return FormatModifyOtherKey(mod, codepoint);
        }

        if (hasCtrl && !hasShift)
        {
            bool hasLegacyCtrl = codepoint is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '[' or '\\' or ']';
            if (!hasLegacyCtrl)
            {
                return FormatModifyOtherKey(mod, codepoint);
            }
        }

        return EncodeKey(keyEvent, applicationCursorKeys);
    }

    private static int ResolveModifyOtherKeyCodepoint(TerminalKeyEvent keyEvent, string key, bool hasShift)
    {
        if (!string.IsNullOrEmpty(keyEvent.Text) &&
            TryDecodeSingleRune(keyEvent.Text, out Rune textRune) &&
            textRune.Value >= 0x20 &&
            textRune.Value != 0x7F)
        {
            if (hasShift && textRune.Value is >= 'a' and <= 'z')
            {
                return textRune.Value - 32;
            }

            if (!hasShift && textRune.Value is >= 'A' and <= 'Z')
            {
                return textRune.Value + 32;
            }

            return textRune.Value;
        }

        if (TryDecodeSingleRune(key, out Rune keyRune) &&
            keyRune.Value >= 0x20 &&
            keyRune.Value != 0x7F)
        {
            if (hasShift && keyRune.Value is >= 'a' and <= 'z')
            {
                return keyRune.Value - 32;
            }

            if (!hasShift && keyRune.Value is >= 'A' and <= 'Z')
            {
                return keyRune.Value + 32;
            }

            return keyRune.Value;
        }

        return 0;
    }

    private static byte[] FormatModifyOtherKey(int mod, int codepoint)
    {
        string seq = string.Create(CultureInfo.InvariantCulture, $"\x1b[27;{mod};{codepoint}~");
        return Encoding.ASCII.GetBytes(seq);
    }

    private static bool TryDecodeSingleRune(string? text, out Rune rune)
    {
        rune = default;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return Rune.DecodeFromUtf16(text.AsSpan(), out rune, out int charsConsumed) == OperationStatus.Done &&
               charsConsumed == text.Length;
    }

    private static bool TryMapPhysicalKeyCore(PhysicalKey physicalKey, out ushort virtualKey, out ushort scanCode)
    {
        (int vk, int sc) = physicalKey switch
        {
            PhysicalKey.KeyA => (0x41, 0x1E),
            PhysicalKey.KeyB => (0x42, 0x30),
            PhysicalKey.KeyC => (0x43, 0x2E),
            PhysicalKey.KeyD => (0x44, 0x20),
            PhysicalKey.KeyE => (0x45, 0x12),
            PhysicalKey.KeyF => (0x46, 0x21),
            PhysicalKey.KeyG => (0x47, 0x22),
            PhysicalKey.KeyH => (0x48, 0x23),
            PhysicalKey.KeyI => (0x49, 0x17),
            PhysicalKey.KeyJ => (0x4A, 0x24),
            PhysicalKey.KeyK => (0x4B, 0x25),
            PhysicalKey.KeyL => (0x4C, 0x26),
            PhysicalKey.KeyM => (0x4D, 0x32),
            PhysicalKey.KeyN => (0x4E, 0x31),
            PhysicalKey.KeyO => (0x4F, 0x18),
            PhysicalKey.KeyP => (0x50, 0x19),
            PhysicalKey.KeyQ => (0x51, 0x10),
            PhysicalKey.KeyR => (0x52, 0x13),
            PhysicalKey.KeyS => (0x53, 0x1F),
            PhysicalKey.KeyT => (0x54, 0x14),
            PhysicalKey.KeyU => (0x55, 0x16),
            PhysicalKey.KeyV => (0x56, 0x2F),
            PhysicalKey.KeyW => (0x57, 0x11),
            PhysicalKey.KeyX => (0x58, 0x2D),
            PhysicalKey.KeyY => (0x59, 0x15),
            PhysicalKey.KeyZ => (0x5A, 0x2C),

            PhysicalKey.Digit0 => (0x30, 0x0B),
            PhysicalKey.Digit1 => (0x31, 0x02),
            PhysicalKey.Digit2 => (0x32, 0x03),
            PhysicalKey.Digit3 => (0x33, 0x04),
            PhysicalKey.Digit4 => (0x34, 0x05),
            PhysicalKey.Digit5 => (0x35, 0x06),
            PhysicalKey.Digit6 => (0x36, 0x07),
            PhysicalKey.Digit7 => (0x37, 0x08),
            PhysicalKey.Digit8 => (0x38, 0x09),
            PhysicalKey.Digit9 => (0x39, 0x0A),

            PhysicalKey.Enter => (0x0D, 0x1C),
            PhysicalKey.Escape => (0x1B, 0x01),
            PhysicalKey.Backspace => (0x08, 0x0E),
            PhysicalKey.Tab => (0x09, 0x0F),
            PhysicalKey.Space => (0x20, 0x39),

            PhysicalKey.Minus => (0xBD, 0x0C),
            PhysicalKey.Equal => (0xBB, 0x0D),
            PhysicalKey.BracketLeft => (0xDB, 0x1A),
            PhysicalKey.BracketRight => (0xDD, 0x1B),
            PhysicalKey.Backslash => (0xDC, 0x2B),
            PhysicalKey.Semicolon => (0xBA, 0x27),
            PhysicalKey.Quote => (0xDE, 0x28),
            PhysicalKey.Backquote => (0xC0, 0x29),
            PhysicalKey.Comma => (0xBC, 0x33),
            PhysicalKey.Period => (0xBE, 0x34),
            PhysicalKey.Slash => (0xBF, 0x35),
            PhysicalKey.CapsLock => (0x14, 0x3A),

            PhysicalKey.F1 => (0x70, 0x3B),
            PhysicalKey.F2 => (0x71, 0x3C),
            PhysicalKey.F3 => (0x72, 0x3D),
            PhysicalKey.F4 => (0x73, 0x3E),
            PhysicalKey.F5 => (0x74, 0x3F),
            PhysicalKey.F6 => (0x75, 0x40),
            PhysicalKey.F7 => (0x76, 0x41),
            PhysicalKey.F8 => (0x77, 0x42),
            PhysicalKey.F9 => (0x78, 0x43),
            PhysicalKey.F10 => (0x79, 0x44),
            PhysicalKey.F11 => (0x7A, 0x57),
            PhysicalKey.F12 => (0x7B, 0x58),
            PhysicalKey.F13 => (0x7C, 0x64),
            PhysicalKey.F14 => (0x7D, 0x65),
            PhysicalKey.F15 => (0x7E, 0x66),
            PhysicalKey.F16 => (0x7F, 0x67),
            PhysicalKey.F17 => (0x80, 0x68),
            PhysicalKey.F18 => (0x81, 0x69),
            PhysicalKey.F19 => (0x82, 0x6A),
            PhysicalKey.F20 => (0x83, 0x6B),
            PhysicalKey.F21 => (0x84, 0x6C),
            PhysicalKey.F22 => (0x85, 0x6D),
            PhysicalKey.F23 => (0x86, 0x6E),
            PhysicalKey.F24 => (0x87, 0x6F),

            PhysicalKey.Insert => (0x2D, 0x52),
            PhysicalKey.Delete => (0x2E, 0x53),
            PhysicalKey.Home => (0x24, 0x47),
            PhysicalKey.End => (0x23, 0x4F),
            PhysicalKey.PageUp => (0x21, 0x49),
            PhysicalKey.PageDown => (0x22, 0x51),
            PhysicalKey.ArrowLeft => (0x25, 0x4B),
            PhysicalKey.ArrowUp => (0x26, 0x48),
            PhysicalKey.ArrowRight => (0x27, 0x4D),
            PhysicalKey.ArrowDown => (0x28, 0x50),

            PhysicalKey.ShiftLeft => (0xA0, 0x2A),
            PhysicalKey.ShiftRight => (0xA1, 0x36),
            PhysicalKey.ControlLeft => (0xA2, 0x1D),
            PhysicalKey.ControlRight => (0xA3, 0x1D),
            PhysicalKey.AltLeft => (0xA4, 0x38),
            PhysicalKey.AltRight => (0xA5, 0x38),
            PhysicalKey.MetaLeft => (0x5B, 0x5B),
            PhysicalKey.MetaRight => (0x5C, 0x5C),
            PhysicalKey.ContextMenu => (0x5D, 0x5D),

            PhysicalKey.NumLock => (0x90, 0x45),
            PhysicalKey.Numpad0 => (0x60, 0x52),
            PhysicalKey.Numpad1 => (0x61, 0x4F),
            PhysicalKey.Numpad2 => (0x62, 0x50),
            PhysicalKey.Numpad3 => (0x63, 0x51),
            PhysicalKey.Numpad4 => (0x64, 0x4B),
            PhysicalKey.Numpad5 => (0x65, 0x4C),
            PhysicalKey.Numpad6 => (0x66, 0x4D),
            PhysicalKey.Numpad7 => (0x67, 0x47),
            PhysicalKey.Numpad8 => (0x68, 0x48),
            PhysicalKey.Numpad9 => (0x69, 0x49),
            PhysicalKey.NumpadAdd => (0x6B, 0x4E),
            PhysicalKey.NumpadSubtract => (0x6D, 0x4A),
            PhysicalKey.NumpadMultiply => (0x6A, 0x37),
            PhysicalKey.NumpadDivide => (0x6F, 0x35),
            PhysicalKey.NumpadDecimal => (0x6E, 0x53),
            PhysicalKey.NumpadEnter => (0x0D, 0x1C),
            PhysicalKey.NumpadEqual => (0xBB, 0x59),
            PhysicalKey.NumpadComma => (0x6C, 0x7E),

            PhysicalKey.IntlBackslash => (0xE2, 0x56),
            PhysicalKey.IntlRo => (0xC1, 0x73),
            PhysicalKey.IntlYen => (0xFF, 0x7D),

            PhysicalKey.PrintScreen => (0x2C, 0x37),
            PhysicalKey.ScrollLock => (0x91, 0x46),
            PhysicalKey.Pause => (0x13, 0x45),

            _ => (0, 0),
        };

        virtualKey = (ushort)vk;
        scanCode = (ushort)sc;
        return virtualKey != 0;
    }

    private static bool TryMapLogicalKeyToWin32(
        string? logicalKey,
        string? text,
        out ushort virtualKey,
        out ushort scanCode)
    {
        if (!string.IsNullOrEmpty(logicalKey) && TryMapLogicalNameOrChar(logicalKey, out virtualKey, out scanCode))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(text) && text.Length == 1 && TryMapAsciiCharToWin32(text[0], out virtualKey, out scanCode))
        {
            return true;
        }

        virtualKey = 0;
        scanCode = 0;
        return false;
    }

    private static bool TryMapLogicalNameOrChar(string key, out ushort virtualKey, out ushort scanCode)
    {
        if (key.Length == 1)
        {
            return TryMapAsciiCharToWin32(key[0], out virtualKey, out scanCode);
        }

        (int vk, int sc) = key switch
        {
            "Enter" or "Return" => (0x0D, 0x1C),
            "Tab" => (0x09, 0x0F),
            "Backspace" => (0x08, 0x0E),
            "Escape" => (0x1B, 0x01),
            "Space" => (0x20, 0x39),

            "ArrowLeft" or "Left" => (0x25, 0x4B),
            "ArrowUp" or "Up" => (0x26, 0x48),
            "ArrowRight" or "Right" => (0x27, 0x4D),
            "ArrowDown" or "Down" => (0x28, 0x50),

            "PageUp" => (0x21, 0x49),
            "PageDown" => (0x22, 0x51),
            "End" => (0x23, 0x4F),
            "Home" => (0x24, 0x47),
            "Insert" => (0x2D, 0x52),
            "Delete" => (0x2E, 0x53),

            "F1" => (0x70, 0x3B),
            "F2" => (0x71, 0x3C),
            "F3" => (0x72, 0x3D),
            "F4" => (0x73, 0x3E),
            "F5" => (0x74, 0x3F),
            "F6" => (0x75, 0x40),
            "F7" => (0x76, 0x41),
            "F8" => (0x77, 0x42),
            "F9" => (0x78, 0x43),
            "F10" => (0x79, 0x44),
            "F11" => (0x7A, 0x57),
            "F12" => (0x7B, 0x58),
            "F13" => (0x7C, 0x64),
            "F14" => (0x7D, 0x65),
            "F15" => (0x7E, 0x66),
            "F16" => (0x7F, 0x67),
            "F17" => (0x80, 0x68),
            "F18" => (0x81, 0x69),
            "F19" => (0x82, 0x6A),
            "F20" => (0x83, 0x6B),
            "F21" => (0x84, 0x6C),
            "F22" => (0x85, 0x6D),
            "F23" => (0x86, 0x6E),
            "F24" => (0x87, 0x6F),

            "Shift" or "ShiftLeft" => (0xA0, 0x2A),
            "ShiftRight" => (0xA1, 0x36),
            "Control" or "ControlLeft" => (0xA2, 0x1D),
            "ControlRight" => (0xA3, 0x1D),
            "Alt" or "AltLeft" => (0xA4, 0x38),
            "AltRight" => (0xA5, 0x38),
            "Meta" or "MetaLeft" or "Super" or "SuperLeft" => (0x5B, 0x5B),
            "MetaRight" or "SuperRight" => (0x5C, 0x5C),
            "ContextMenu" => (0x5D, 0x5D),
            "CapsLock" => (0x14, 0x3A),
            "NumLock" => (0x90, 0x45),
            "ScrollLock" => (0x91, 0x46),
            "PrintScreen" => (0x2C, 0x37),
            "Pause" => (0x13, 0x45),

            _ => (0, 0),
        };

        virtualKey = (ushort)vk;
        scanCode = (ushort)sc;
        return virtualKey != 0;
    }

    private static bool TryMapAsciiCharToWin32(char c, out ushort virtualKey, out ushort scanCode)
    {
        char upper = char.ToUpperInvariant(c);
        (int vk, int sc) = upper switch
        {
            'A' => (0x41, 0x1E),
            'B' => (0x42, 0x30),
            'C' => (0x43, 0x2E),
            'D' => (0x44, 0x20),
            'E' => (0x45, 0x12),
            'F' => (0x46, 0x21),
            'G' => (0x47, 0x22),
            'H' => (0x48, 0x23),
            'I' => (0x49, 0x17),
            'J' => (0x4A, 0x24),
            'K' => (0x4B, 0x25),
            'L' => (0x4C, 0x26),
            'M' => (0x4D, 0x32),
            'N' => (0x4E, 0x31),
            'O' => (0x4F, 0x18),
            'P' => (0x50, 0x19),
            'Q' => (0x51, 0x10),
            'R' => (0x52, 0x13),
            'S' => (0x53, 0x1F),
            'T' => (0x54, 0x14),
            'U' => (0x55, 0x16),
            'V' => (0x56, 0x2F),
            'W' => (0x57, 0x11),
            'X' => (0x58, 0x2D),
            'Y' => (0x59, 0x15),
            'Z' => (0x5A, 0x2C),

            '0' or ')' => (0x30, 0x0B),
            '1' or '!' => (0x31, 0x02),
            '2' or '@' => (0x32, 0x03),
            '3' or '#' => (0x33, 0x04),
            '4' or '$' => (0x34, 0x05),
            '5' or '%' => (0x35, 0x06),
            '6' or '^' => (0x36, 0x07),
            '7' or '&' => (0x37, 0x08),
            '8' or '*' => (0x38, 0x09),
            '9' or '(' => (0x39, 0x0A),

            ' ' => (0x20, 0x39),
            '\r' or '\n' => (0x0D, 0x1C),
            '\t' => (0x09, 0x0F),
            '\b' => (0x08, 0x0E),
            '\x1b' => (0x1B, 0x01),

            '-' or '_' => (0xBD, 0x0C),
            '=' or '+' => (0xBB, 0x0D),
            '[' or '{' => (0xDB, 0x1A),
            ']' or '}' => (0xDD, 0x1B),
            '\\' or '|' => (0xDC, 0x2B),
            ';' or ':' => (0xBA, 0x27),
            '\'' or '"' => (0xDE, 0x28),
            '`' or '~' => (0xC0, 0x29),
            ',' or '<' => (0xBC, 0x33),
            '.' or '>' => (0xBE, 0x34),
            '/' or '?' => (0xBF, 0x35),

            _ => (0, 0),
        };

        virtualKey = (ushort)vk;
        scanCode = (ushort)sc;
        return virtualKey != 0;
    }
}
