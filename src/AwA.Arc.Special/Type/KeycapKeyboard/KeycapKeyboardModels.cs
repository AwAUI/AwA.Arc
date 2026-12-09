using System;
using AwAUI.Platform;

namespace AwA.Arc.Special;

/// <summary>Which labels a <see cref="KeycapKeyboard"/> prints on its modifier keys.</summary>
public enum KeycapPlatform
{
    /// <summary>Mac labels on macOS and iOS, Windows labels elsewhere.</summary>
    Auto,

    /// <summary>ctrl, win and alt, in that order from the left.</summary>
    Windows,

    /// <summary>ctrl, opt and cmd, in that order from the left.</summary>
    Mac,
}

/// <summary>Which real key presses a <see cref="KeycapKeyboard"/> hears.</summary>
public enum KeycapTracking
{
    /// <summary>None: the keyboard only reacts to the pointer, to Tab and Enter/Space on a key, and to <see cref="KeycapKeyboard.Shortcut"/>.</summary>
    None,

    /// <summary>Presses while the keyboard or one of its keys has keyboard focus (default).</summary>
    WhenFocused,

    /// <summary>
    /// Every press in the window, wherever the focus is. Presses are watched, never taken: a press meant for a text field
    /// still lights its key but types nothing, and shortcuts with Ctrl, Alt or the Command key pass through untouched.
    /// </summary>
    Window,
}

/// <summary>The built-in key layouts of a <see cref="KeycapKeyboard"/>.</summary>
public enum KeycapLayout
{
    /// <summary>A 60% board: numbers, letters, punctuation, Delete, Tab, Caps, Return, both Shifts and the modifiers (default).</summary>
    Compact,

    /// <summary>Three rows of letters with Shift and Delete, and a space bar.</summary>
    Letters,
}

/// <summary>
/// A shortcut shown on a <see cref="KeycapKeyboard"/>: while its modifiers are held, its key shows <see cref="Label"/>.
/// </summary>
public sealed class KeycapBinding
{
    /// <summary>Creates an empty binding.</summary>
    public KeycapBinding()
    {
    }

    /// <summary>Creates a binding with a shortcut <paramref name="gesture"/> and short <paramref name="label"/>.</summary>
    public KeycapBinding(string? gesture, string? label)
    {
        Gesture = gesture;
        Label = label;
    }

    /// <summary>The shortcut, such as "Ctrl+S", "Cmd+Shift+P" or "⌘K". A key with no modifiers shows when none are held.</summary>
    public string? Gesture { get; set; }

    /// <summary>What the shortcut does, in a word or two, printed small on its key.</summary>
    public string? Label { get; set; }

    /// <summary>The modifiers of <see cref="Gesture"/>; None when it has none or cannot be read.</summary>
    public KeyModifiers Modifiers => KeycapKeyboardLayout.TryParse(Gesture, out var modifiers, out _) ? modifiers : KeyModifiers.None;

    /// <summary>The key of <see cref="Gesture"/>; <see cref="PhysicalKey.Unknown"/> when it names no key or cannot be read.</summary>
    public PhysicalKey Key => KeycapKeyboardLayout.TryParse(Gesture, out _, out var key) ? key : PhysicalKey.Unknown;
}

/// <summary>
/// One row of a custom <see cref="KeycapKeyboard"/> board (<see cref="KeycapKeyboard.Rows"/>): its keys written as tokens
/// separated by spaces, such as "k e y backspace".
/// </summary>
public sealed class KeycapRow
{
    /// <summary>Creates an empty row; set <see cref="Keys"/>.</summary>
    public KeycapRow()
    {
    }

    /// <summary>Creates a row of the given keys, written as in <see cref="Keys"/>.</summary>
    public KeycapRow(string keys, bool isEnabled = true, bool isVisible = true)
    {
        Keys = keys;
        IsEnabled = isEnabled;
        IsVisible = isVisible;
    }

    /// <summary>
    /// The keys, left to right, separated by spaces: single characters, or "space", "backspace", "enter", "shift", "tab"
    /// and "caps". Unknown words are skipped.
    /// </summary>
    public string? Keys { get; set; }

    /// <summary>Whether the row's keys can be pressed with the pointer or by keyboard focus. Real key presses still light them.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Whether the row is shown. A hidden row takes no space and its keys do not light up.</summary>
    public bool IsVisible { get; set; } = true;
}

/// <summary>Event data for key invocations on <see cref="KeycapKeyboard"/>.</summary>
public sealed class KeycapKeyInvokedEventArgs : EventArgs
{
    public KeycapKeyInvokedEventArgs(PhysicalKey key, string name, KeyModifiers modifiers, KeycapBinding? binding)
    {
        Key = key;
        KeyName = name;
        Modifiers = modifiers;
        Binding = binding;
    }

    /// <summary>The key, by its place on a US keyboard (<see cref="PhysicalKey.Unknown"/> for a custom key with no place on it).</summary>
    public PhysicalKey Key { get; }

    /// <summary>The key as it is printed or read: "K", "Return", "Space".</summary>
    public string KeyName { get; }

    /// <summary>The modifiers held with it.</summary>
    public KeyModifiers Modifiers { get; }

    /// <summary>The shortcut in <see cref="KeycapKeyboard.Bindings"/> that the key and modifiers make, or null.</summary>
    public KeycapBinding? Binding { get; }
}

/// <summary>Event data for value changes on <see cref="KeycapKeyboard"/>.</summary>
public sealed class KeycapKeyboardValueChangedEventArgs : EventArgs
{
    public KeycapKeyboardValueChangedEventArgs(string oldValue, string newValue)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The text before the change.</summary>
    public string OldValue { get; }

    /// <summary>The text after the change.</summary>
    public string NewValue { get; }
}

/// <summary>What a keycap does when pressed, and how its legend is printed.</summary>
internal enum KeycapKind
{
    /// <summary>Types its character; legend centered.</summary>
    Character,

    /// <summary>Types a space; no legend.</summary>
    Space,

    /// <summary>Deletes the last character; icon in the corner.</summary>
    Backspace,

    /// <summary>Starts a new line; icon in the corner.</summary>
    Enter,

    /// <summary>Shift: a click latches it for the next character; icon in the corner.</summary>
    Shift,

    /// <summary>Tab: lights only; word in the corner.</summary>
    Tab,

    /// <summary>Caps lock: lights only; word in the corner.</summary>
    Caps,

    /// <summary>Control, Option/Alt or Command/Windows: lights only; word in the corner.</summary>
    Modifier,

    /// <summary>Esc and F1 to F12 of the function row: lights only; word in the corner.</summary>
    Function,
}

/// <summary>The glyph a keycap prints instead of a word.</summary>
internal enum KeycapIcon
{
    None,
    Backspace,
    Enter,
    Shift,
}

/// <summary>
/// One keycap: its physical key, legend, place (row and left edge in key units), width in key units, what it types and
/// how it looks.
/// </summary>
internal sealed record KeycapKeyboardKey(
    PhysicalKey Physical,
    string Label,
    int Row,
    double X,
    double Width,
    KeycapKind Kind,
    KeyModifiers Modifier = KeyModifiers.None,
    string? Text = null,
    string? ShiftText = null,
    string? Name = null)
{
    /// <summary>True for Ctrl, Shift, Alt and the Windows or Command key.</summary>
    public bool IsModifier => Modifier != KeyModifiers.None;

    /// <summary>Whether the legend sits small in the bottom-left corner of the face (special keys) rather than centered.</summary>
    public bool IsCorner => Kind is not (KeycapKind.Character or KeycapKind.Space);

    /// <summary>The glyph printed instead of a word, if any.</summary>
    public KeycapIcon Icon => Kind switch
    {
        KeycapKind.Backspace => KeycapIcon.Backspace,
        KeycapKind.Enter => KeycapIcon.Enter,
        KeycapKind.Shift => KeycapIcon.Shift,
        _ => KeycapIcon.None,
    };

    /// <summary>The key's name for assistive technology.</summary>
    public string AccessibleName => Name ?? Label;
}

/// <summary>A built board: its keys, row count, widest row in key units and the index of the accent key.</summary>
internal sealed record KeycapBoard(KeycapKeyboardKey[] Keys, int Rows, double Units, int AccentIndex)
{
    public static readonly KeycapBoard Empty = new([], 0, 0, -1);
}
