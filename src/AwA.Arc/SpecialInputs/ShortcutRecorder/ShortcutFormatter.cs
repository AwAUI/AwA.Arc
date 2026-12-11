using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>The keyboard conventions a <see cref="ShortcutRecorder"/> and <see cref="ShortcutFormatter"/> follow.</summary>
public enum ShortcutPlatform
{
    /// <summary>Apple keyboards: ⌃ ⌥ ⇧ ⌘ glyphs, and "mod" (the command modifier) is Command (<see cref="KeyModifiers.Meta"/>).</summary>
    Mac,

    /// <summary>Windows and Linux keyboards: Ctrl Alt Shift Win names, and "mod" is Ctrl (<see cref="KeyModifiers.Control"/>).</summary>
    Other,
}

/// <summary>One key cap of a shortcut, in display order.</summary>
/// <param name="Label">What the cap shows ("⌘", "Ctrl", "K", "↩").</param>
/// <param name="Id">The physical key id ("meta", "ctrl", "alt", "shift", "k", "enter", ...).</param>
/// <param name="Spoken">The name assistive technology reads ("Command", "Control", "K", "Return").</param>
public readonly record struct ShortcutKeyCap(string Label, string Id, string Spoken);

/// <summary>
/// A shortcut that is already in use, such as "Save" on ⌘S. A <see cref="ShortcutRecorder"/> asks before it takes one of
/// its <see cref="ShortcutRecorder.Bindings"/>.
/// </summary>
public sealed class ShortcutBinding
{
    /// <summary>Creates an empty binding.</summary>
    public ShortcutBinding()
    {
    }

    /// <summary>Creates a binding of <paramref name="gesture"/> to the action named <paramref name="label"/>.</summary>
    public ShortcutBinding(KeyGesture gesture, string label)
    {
        Gesture = gesture;
        Label = label ?? string.Empty;
    }

    /// <summary>Creates a binding by parsing Arc shortcut syntax (e.g. <c>"mod+s"</c>) for <paramref name="platform"/>.</summary>
    public ShortcutBinding(string shortcut, string label, ShortcutPlatform? platform = null)
    {
        Gesture = ShortcutFormatter.Parse(shortcut, platform ?? ShortcutFormatter.CurrentPlatform);
        Label = label ?? string.Empty;
    }

    /// <summary>The key combination.</summary>
    public KeyGesture? Gesture { get; set; }

    /// <summary>The action it runs, shown in the conflict message ("Already used by Save").</summary>
    public string Label { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString() => $"{Label}: {Gesture}";
}

/// <summary>Rich change payload for <see cref="ShortcutRecorder.OnValueChanged"/>, mirroring <c>TKCode.Arc.ShortcutRecorderValueChangedEventArgs</c>.</summary>
public sealed record ShortcutRecorderValueChange(
    KeyGesture? OldValue,
    KeyGesture? NewValue,
    string OldShortcut,
    string NewShortcut,
    ShortcutBinding? Replaced);

/// <summary>Performance and subtree telemetry snapshot for <see cref="ShortcutRecorder"/>.</summary>
public readonly record struct ShortcutRecorderSubtreeStats(
    int ActiveKeyCaps,
    bool IsRecording,
    bool HasPendingConflict,
    int ActiveAnimationTimers,
    int ImperativeFrames,
    int DomBuilds);

/// <summary>
/// Shortcut helpers of the shortcut recorder (1:1 port of official <c>TKCode.Arc.ShortcutFormatter</c>,
/// Arc's <c>formatShortcut</c>, <c>shortcutTokens</c>, and <c>matchesShortcut</c>).
/// Shortcuts are <see cref="KeyGesture"/>s with real modifiers: Arc's "mod" (⌘ on a Mac, Ctrl elsewhere)
/// is resolved when parsed (<see cref="Parse"/>) or recorded. Keys are read from <see cref="KeyEvent.PhysicalKey"/>,
/// so ⌥K is "Alt+K" rather than "˚", and numpad digits equal top-row digits.
/// </summary>
public static class ShortcutFormatter
{
    /// <summary>All four shortcut modifiers (excluding <see cref="KeyModifiers.AltGraph"/>).</summary>
    public const KeyModifiers AllModifiers =
        KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift | KeyModifiers.Meta;

    private static IReadOnlyList<ShortcutBinding>? s_reservedMac;
    private static IReadOnlyList<ShortcutBinding>? s_reservedOther;

    /// <summary>The platform of this process: <see cref="ShortcutPlatform.Mac"/> on macOS and iOS.</summary>
    public static ShortcutPlatform CurrentPlatform =>
        OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() ? ShortcutPlatform.Mac : ShortcutPlatform.Other;

    /// <summary>Arc's "mod": Command (<see cref="KeyModifiers.Meta"/>) on a Mac, Ctrl elsewhere.</summary>
    public static KeyModifiers CommandModifier(ShortcutPlatform platform) =>
        platform == ShortcutPlatform.Mac ? KeyModifiers.Meta : KeyModifiers.Control;

    /// <summary>"⌘⇧K" on a Mac, "Ctrl+Shift+K" elsewhere, plus the spoken form ("Command Shift K").</summary>
    public static (string Text, string Spoken) Format(KeyGesture gesture, ShortcutPlatform platform)
    {
        var caps = Tokens(gesture, platform);
        if (caps.Count == 0)
        {
            return (string.Empty, string.Empty);
        }

        string[] labels = new string[caps.Count];
        string[] spoken = new string[caps.Count];
        for (int i = 0; i < caps.Count; i++)
        {
            labels[i] = caps[i].Label;
            spoken[i] = caps[i].Spoken;
        }

        return (
            string.Join(platform == ShortcutPlatform.Mac ? string.Empty : "+", labels),
            string.Join(" ", spoken));
    }

    /// <summary>
    /// Formats <paramref name="gesture"/> into the portable <c>"Cmd+Shift+K"</c> / <c>"Ctrl+Shift+K"</c>
    /// string form used by the backward-compatible <see cref="ShortcutRecorder.Shortcut"/> API.
    /// </summary>
    public static string FormatCanonical(KeyGesture? gesture, ShortcutPlatform platform)
    {
        if (gesture is not { } g || g.Key == PhysicalKey.Unknown)
        {
            return string.Empty;
        }

        var mods = EffectiveModifiers(g, platform);
        var parts = new List<string>(5);
        if (platform == ShortcutPlatform.Mac)
        {
            if ((mods & KeyModifiers.Meta) != 0) parts.Add("Cmd");
            if ((mods & KeyModifiers.Control) != 0) parts.Add("Ctrl");
            if ((mods & KeyModifiers.Alt) != 0) parts.Add("Alt");
            if ((mods & KeyModifiers.Shift) != 0) parts.Add("Shift");
        }
        else
        {
            if ((mods & KeyModifiers.Control) != 0) parts.Add("Ctrl");
            if ((mods & KeyModifiers.Alt) != 0) parts.Add("Alt");
            if ((mods & KeyModifiers.Shift) != 0) parts.Add("Shift");
            if ((mods & KeyModifiers.Meta) != 0) parts.Add("Win");
        }

        parts.Add(CanonicalKeyName(g.Key));
        return string.Join('+', parts);
    }

    /// <summary>The key caps of <paramref name="gesture"/> in platform order: ⌃ ⌥ ⇧ ⌘ on a Mac, Ctrl Alt Shift Win elsewhere, then the key.</summary>
    public static IReadOnlyList<ShortcutKeyCap> Tokens(KeyGesture gesture, ShortcutPlatform platform)
        => Tokens(EffectiveModifiers(gesture, platform), gesture.Key, platform);

    /// <summary>Caps for modifiers plus an optional key (<see cref="PhysicalKey.Unknown"/>: modifiers only, the live caps while recording).</summary>
    public static IReadOnlyList<ShortcutKeyCap> Tokens(KeyModifiers modifiers, PhysicalKey key, ShortcutPlatform platform)
    {
        modifiers &= AllModifiers;
        var caps = new List<ShortcutKeyCap>(5);
        if (platform == ShortcutPlatform.Mac)
        {
            if ((modifiers & KeyModifiers.Control) != 0)
            {
                caps.Add(new ShortcutKeyCap("⌃", "ctrl", "Control"));
            }
            if ((modifiers & KeyModifiers.Alt) != 0)
            {
                caps.Add(new ShortcutKeyCap("⌥", "alt", "Option"));
            }
            if ((modifiers & KeyModifiers.Shift) != 0)
            {
                caps.Add(new ShortcutKeyCap("⇧", "shift", "Shift"));
            }
            if ((modifiers & KeyModifiers.Meta) != 0)
            {
                caps.Add(new ShortcutKeyCap("⌘", "meta", "Command"));
            }
        }
        else
        {
            if ((modifiers & KeyModifiers.Control) != 0)
            {
                caps.Add(new ShortcutKeyCap("Ctrl", "ctrl", "Control"));
            }
            if ((modifiers & KeyModifiers.Alt) != 0)
            {
                caps.Add(new ShortcutKeyCap("Alt", "alt", "Alt"));
            }
            if ((modifiers & KeyModifiers.Shift) != 0)
            {
                caps.Add(new ShortcutKeyCap("Shift", "shift", "Shift"));
            }
            if ((modifiers & KeyModifiers.Meta) != 0)
            {
                caps.Add(new ShortcutKeyCap("Win", "meta", "Windows"));
            }
        }

        if (key != PhysicalKey.Unknown)
        {
            caps.Add(KeyCap(key, platform));
        }
        return caps;
    }

    /// <summary>
    /// True when the key event is <paramref name="gesture"/>: the physical key and the exact modifiers.
    /// </summary>
    public static bool Matches(KeyEvent e, KeyGesture gesture, ShortcutPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(e);
        return FromKeyEvent(e) is { } pressed && AreEquivalent(pressed, gesture, platform);
    }

    /// <summary>
    /// Reads a key-down as a shortcut, the way the recorder does: the physical key with the modifiers held.
    /// Null while only modifiers are down and for keys that never make a shortcut (Caps Lock, dead keys, IME, media keys).
    /// </summary>
    public static KeyGesture? FromKeyEvent(KeyEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var key = KeyOf(e);
        return key is { } k ? new KeyGesture(k, e.Modifiers & AllModifiers) : null;
    }

    /// <summary>
    /// Parses Arc's shortcut syntax ("mod+shift+k", "Cmd+K", "alt+f4", "ctrl+/"): "mod" is <see cref="CommandModifier"/> of
    /// <paramref name="platform"/>; also accepts ctrl / control, alt / option / opt, shift, meta / cmd / command / win / super,
    /// and the key names space, enter / return, escape / esc, backspace, delete / del, tab, up, down, left, right, home, end,
    /// pageup, pagedown, f1–f24, letters, digits, and , . / ; ' [ ] \ - = `.
    /// </summary>
    /// <exception cref="FormatException">The text is not a shortcut with exactly one key.</exception>
    public static KeyGesture Parse(string shortcut, ShortcutPlatform platform)
    {
        if (TryParse(shortcut, platform, out var gesture))
        {
            return gesture;
        }
        throw new FormatException($"'{shortcut}' is not a shortcut such as \"mod+shift+k\".");
    }

    /// <summary>Like <see cref="Parse"/>, without throwing.</summary>
    public static bool TryParse(string? shortcut, ShortcutPlatform platform, out KeyGesture gesture)
    {
        gesture = default;
        if (string.IsNullOrWhiteSpace(shortcut))
        {
            return false;
        }

        var modifiers = KeyModifiers.None;
        PhysicalKey? key = null;
        string[] segments = shortcut.Split('+');
        for (int i = 0; i < segments.Length; i++)
        {
            string part = segments[i].Trim().ToLowerInvariant();
            if (part.Length == 0)
            {
                continue;
            }

            switch (part)
            {
                case "mod":
                    modifiers |= CommandModifier(platform);
                    continue;
                case "ctrl" or "control" or "⌃":
                    modifiers |= KeyModifiers.Control;
                    continue;
                case "alt" or "option" or "opt" or "⌥":
                    modifiers |= KeyModifiers.Alt;
                    continue;
                case "shift" or "⇧":
                    modifiers |= KeyModifiers.Shift;
                    continue;
                case "meta" or "cmd" or "command" or "win" or "super" or "⌘":
                    modifiers |= KeyModifiers.Meta;
                    continue;
            }

            var parsed = KeyFromId(part);
            if (parsed is null)
            {
                return false;
            }
            key = parsed;
        }

        if (key is not { } k)
        {
            return false;
        }

        gesture = new KeyGesture(k, modifiers);
        return true;
    }

    /// <summary>One spelling per combination: numpad digits read as top-row digits.</summary>
    public static bool AreEquivalent(KeyGesture? a, KeyGesture? b, ShortcutPlatform? platform = null)
    {
        if (a is null || b is null)
        {
            return a is null && b is null;
        }

        var p = platform ?? CurrentPlatform;
        return Canonical(a.Value.Key) == Canonical(b.Value.Key)
            && EffectiveModifiers(a.Value, p) == EffectiveModifiers(b.Value, p);
    }

    /// <summary>Arc's reserved list: combinations browsers and systems keep, with "mod" resolved for <paramref name="platform"/>.</summary>
    public static IReadOnlyList<ShortcutBinding> ReservedBindings(ShortcutPlatform platform)
    {
        ref var cache = ref (platform == ShortcutPlatform.Mac ? ref s_reservedMac : ref s_reservedOther);
        if (cache is not null)
        {
            return cache;
        }

        var mod = CommandModifier(platform);
        ShortcutBinding B(PhysicalKey key, string label, KeyModifiers extra = KeyModifiers.None)
            => new(new KeyGesture(key, mod | extra), label);

        cache = Array.AsReadOnly(
        [
            B(PhysicalKey.KeyW, "Close tab"),
            B(PhysicalKey.KeyT, "New tab"),
            B(PhysicalKey.KeyN, "New window"),
            B(PhysicalKey.KeyQ, "Quit"),
            B(PhysicalKey.KeyL, "Address bar"),
            B(PhysicalKey.KeyR, "Reload"),
            B(PhysicalKey.KeyT, "Reopen tab", KeyModifiers.Shift),
            B(PhysicalKey.KeyC, "Copy"),
            B(PhysicalKey.KeyV, "Paste"),
            B(PhysicalKey.KeyX, "Cut"),
            B(PhysicalKey.KeyZ, "Undo"),
            B(PhysicalKey.KeyA, "Select all"),
        ]);
        return cache;
    }

    // ---- Internals shared with ShortcutRecorder ------------------------------------------------

    internal static KeyModifiers EffectiveModifiers(KeyGesture gesture, ShortcutPlatform platform)
    {
        var mods = gesture.Modifiers & AllModifiers;
        if (gesture.UsesPrimaryModifier)
        {
            mods |= CommandModifier(platform);
        }
        return mods;
    }

    internal static PhysicalKey Canonical(PhysicalKey key)
    {
        if (key is >= PhysicalKey.Numpad0 and <= PhysicalKey.Numpad9)
        {
            return (PhysicalKey)((int)PhysicalKey.Digit0 + (key - PhysicalKey.Numpad0));
        }
        if (key == PhysicalKey.NumpadEnter)
        {
            return PhysicalKey.Enter;
        }
        return key;
    }

    internal static bool IsFunctionKey(PhysicalKey key)
        => (key is >= PhysicalKey.F1 and <= PhysicalKey.F12)
        || (key is >= PhysicalKey.F13 and <= PhysicalKey.F24);

    /// <summary>The modifier a modifier key holds, or None for other keys.</summary>
    internal static KeyModifiers ModifierOf(KeyEvent e)
    {
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ShiftLeft or PhysicalKey.ShiftRight:
                return KeyModifiers.Shift;
            case PhysicalKey.ControlLeft or PhysicalKey.ControlRight:
                return KeyModifiers.Control;
            case PhysicalKey.AltLeft or PhysicalKey.AltRight:
                return KeyModifiers.Alt;
            case PhysicalKey.MetaLeft or PhysicalKey.MetaRight:
                return KeyModifiers.Meta;
        }

        return e.Key switch
        {
            "Shift" => KeyModifiers.Shift,
            "Control" => KeyModifiers.Control,
            "Alt" => KeyModifiers.Alt,
            "Meta" or "OS" or "Super" => KeyModifiers.Meta,
            _ => KeyModifiers.None,
        };
    }

    /// <summary>The modifiers held after this event (the event's own modifier key counted as down or up).</summary>
    internal static KeyModifiers LiveModifiers(KeyEvent e, bool down)
    {
        var modifiers = e.Modifiers & AllModifiers;
        var own = ModifierOf(e);
        return down ? (modifiers | own) : (modifiers & ~own);
    }

    /// <summary>The shortcut key of an event (Arc's <c>keyId</c>): physical first, then logical key; null for modifiers and unsupported keys.</summary>
    internal static PhysicalKey? KeyOf(KeyEvent e)
    {
        if (ModifierOf(e) != KeyModifiers.None)
        {
            return null;
        }

        if (e.PhysicalKey != PhysicalKey.Unknown)
        {
            var canonical = Canonical(e.PhysicalKey);
            return IdOf(canonical) is not null ? canonical : null;
        }

        // Fallback when PhysicalKey was not provided (e.g. synthetic logical-only key event)
        if (string.IsNullOrEmpty(e.Key))
        {
            return null;
        }
        if (e.Key is "AltGraph" or "CapsLock" or "NumLock" or "ScrollLock" or "Dead" or "Process" or "Unidentified")
        {
            return null;
        }
        if (string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            return PhysicalKey.Space;
        }

        return KeyFromId(e.Key.ToLowerInvariant());
    }

    /// <summary>Arc's key id for a key ("k", "1", "f5", "enter", ","), or null for keys Arc never records.</summary>
    internal static string? IdOf(PhysicalKey key)
    {
        key = Canonical(key);
        if (key is >= PhysicalKey.KeyA and <= PhysicalKey.KeyZ)
        {
            return ((char)('a' + (key - PhysicalKey.KeyA))).ToString();
        }
        if (key is >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9)
        {
            return ((char)('0' + (key - PhysicalKey.Digit0))).ToString();
        }
        if (key is >= PhysicalKey.F1 and <= PhysicalKey.F12)
        {
            return "f" + (key - PhysicalKey.F1 + 1).ToString(CultureInfo.InvariantCulture);
        }
        if (key is >= PhysicalKey.F13 and <= PhysicalKey.F24)
        {
            return "f" + (key - PhysicalKey.F13 + 13).ToString(CultureInfo.InvariantCulture);
        }

        return key switch
        {
            PhysicalKey.Comma => ",",
            PhysicalKey.Period => ".",
            PhysicalKey.Slash => "/",
            PhysicalKey.Semicolon => ";",
            PhysicalKey.Quote => "'",
            PhysicalKey.BracketLeft => "[",
            PhysicalKey.BracketRight => "]",
            PhysicalKey.Backslash => "\\",
            PhysicalKey.Minus => "-",
            PhysicalKey.Equal => "=",
            PhysicalKey.Backquote => "`",
            PhysicalKey.Space => "space",
            PhysicalKey.Enter => "enter",
            PhysicalKey.Escape => "escape",
            PhysicalKey.Backspace => "backspace",
            PhysicalKey.Delete => "delete",
            PhysicalKey.Tab => "tab",
            PhysicalKey.ArrowUp => "up",
            PhysicalKey.ArrowDown => "down",
            PhysicalKey.ArrowLeft => "left",
            PhysicalKey.ArrowRight => "right",
            PhysicalKey.Home => "home",
            PhysicalKey.End => "end",
            PhysicalKey.PageUp => "pageup",
            PhysicalKey.PageDown => "pagedown",
            _ => null,
        };
    }

    private static PhysicalKey? KeyFromId(string id)
    {
        if (id.Length == 1)
        {
            char c = id[0];
            if (c is >= 'a' and <= 'z')
            {
                return (PhysicalKey)((int)PhysicalKey.KeyA + (c - 'a'));
            }
            if (c is >= '0' and <= '9')
            {
                return (PhysicalKey)((int)PhysicalKey.Digit0 + (c - '0'));
            }
        }

        if (id.Length is 2 or 3 && id[0] == 'f'
            && int.TryParse(id.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int f))
        {
            if (f is >= 1 and <= 12)
            {
                return (PhysicalKey)((int)PhysicalKey.F1 + (f - 1));
            }
            if (f is >= 13 and <= 24)
            {
                return (PhysicalKey)((int)PhysicalKey.F13 + (f - 13));
            }
        }

        return id switch
        {
            "," => PhysicalKey.Comma,
            "." => PhysicalKey.Period,
            "/" => PhysicalKey.Slash,
            ";" => PhysicalKey.Semicolon,
            "'" => PhysicalKey.Quote,
            "[" => PhysicalKey.BracketLeft,
            "]" => PhysicalKey.BracketRight,
            "\\" => PhysicalKey.Backslash,
            "-" => PhysicalKey.Minus,
            "=" => PhysicalKey.Equal,
            "`" => PhysicalKey.Backquote,
            "space" or " " => PhysicalKey.Space,
            "enter" or "return" => PhysicalKey.Enter,
            "escape" or "esc" => PhysicalKey.Escape,
            "backspace" or "back" => PhysicalKey.Backspace,
            "delete" or "del" => PhysicalKey.Delete,
            "tab" => PhysicalKey.Tab,
            "up" or "arrowup" => PhysicalKey.ArrowUp,
            "down" or "arrowdown" => PhysicalKey.ArrowDown,
            "left" or "arrowleft" => PhysicalKey.ArrowLeft,
            "right" or "arrowright" => PhysicalKey.ArrowRight,
            "home" => PhysicalKey.Home,
            "end" => PhysicalKey.End,
            "pageup" or "pgup" => PhysicalKey.PageUp,
            "pagedown" or "pgdn" => PhysicalKey.PageDown,
            _ => null,
        };
    }

    private static ShortcutKeyCap KeyCap(PhysicalKey key, ShortcutPlatform platform)
    {
        string? id = IdOf(key);
        if (id is null)
        {
            string name = key.ToString();
            return new ShortcutKeyCap(name, name.ToLowerInvariant(), name);
        }

        if (platform == ShortcutPlatform.Mac)
        {
            switch (id)
            {
                case "enter": return new ShortcutKeyCap("↩", id, "Return");
                case "backspace": return new ShortcutKeyCap("⌫", id, "Delete");
                case "delete": return new ShortcutKeyCap("⌦", id, "Forward delete");
                case "tab": return new ShortcutKeyCap("⇥", id, "Tab");
                case "escape": return new ShortcutKeyCap("esc", id, "Escape");
            }
        }

        (string label, string spoken) = id switch
        {
            "space" => ("Space", "Space"),
            "enter" => ("Enter", "Enter"),
            "escape" => ("Esc", "Escape"),
            "backspace" => ("Backspace", "Backspace"),
            "delete" => ("Del", "Delete"),
            "tab" => ("Tab", "Tab"),
            "up" => ("↑", "Up arrow"),
            "down" => ("↓", "Down arrow"),
            "left" => ("←", "Left arrow"),
            "right" => ("→", "Right arrow"),
            "home" => ("Home", "Home"),
            "end" => ("End", "End"),
            "pageup" => ("PgUp", "Page up"),
            "pagedown" => ("PgDn", "Page down"),
            "," => (",", "Comma"),
            "." => (".", "Period"),
            "/" => ("/", "Slash"),
            ";" => (";", "Semicolon"),
            "'" => ("'", "Quote"),
            "[" => ("[", "Left bracket"),
            "]" => ("]", "Right bracket"),
            "\\" => ("\\", "Backslash"),
            "-" => ("-", "Minus"),
            "=" => ("=", "Equals"),
            "`" => ("`", "Backtick"),
            _ => (id.ToUpperInvariant(), id.ToUpperInvariant()),
        };

        return new ShortcutKeyCap(label, id, spoken);
    }

    private static string CanonicalKeyName(PhysicalKey key)
    {
        string? id = IdOf(key);
        if (id is null) return key.ToString();
        return id switch
        {
            "space" => "Space",
            "enter" => "Enter",
            "escape" => "Escape",
            "backspace" => "Backspace",
            "delete" => "Delete",
            "tab" => "Tab",
            "up" => "ArrowUp",
            "down" => "ArrowDown",
            "left" => "ArrowLeft",
            "right" => "ArrowRight",
            "home" => "Home",
            "end" => "End",
            "pageup" => "PageUp",
            "pagedown" => "PageDown",
            _ => id.ToUpperInvariant(),
        };
    }
}
