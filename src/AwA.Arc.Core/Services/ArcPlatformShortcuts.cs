using System;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Unified cross-platform keyboard shortcut helpers for primary modifier detection
/// (Command/<c>⌘</c> on Apple platforms, Control/<c>Ctrl</c> elsewhere) and display formatting.
/// </summary>
public static class ArcPlatformShortcuts
{
    /// <summary>
    /// True when running on macOS, iOS, or Mac Catalyst where Command (<see cref="KeyModifiers.Meta"/>)
    /// is the primary shortcut modifier.
    /// </summary>
    public static bool IsApplePlatform { get; } =
        OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst();

    /// <summary>Returns the primary shortcut modifier flag for the current (or overridden) platform.</summary>
    public static KeyModifiers PrimaryModifier(bool? isApple = null)
        => (isApple ?? IsApplePlatform) ? KeyModifiers.Meta : KeyModifiers.Control;

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="modifiers"/> contains the platform primary modifier
    /// (<see cref="KeyModifiers.Meta"/> on Apple platforms, <see cref="KeyModifiers.Control"/> elsewhere).
    /// </summary>
    public static bool HasPrimaryModifier(KeyModifiers modifiers, bool? isApple = null)
        => (modifiers & PrimaryModifier(isApple)) != 0;

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="keyEvent"/> carries the platform primary modifier.
    /// </summary>
    public static bool HasPrimaryModifier(KeyEvent keyEvent, bool? isApple = null)
    {
        ArgumentNullException.ThrowIfNull(keyEvent);
        return isApple.HasValue
            ? HasPrimaryModifier(keyEvent.Modifiers, isApple.Value)
            : keyEvent.HasPrimaryModifier;
    }

    /// <summary>Returns the compact display glyph/label for the primary modifier (<c>"⌘"</c> or <c>"Ctrl"</c>).</summary>
    public static string PrimaryModifierLabel(bool? isApple = null)
        => (isApple ?? IsApplePlatform) ? "⌘" : "Ctrl";

    /// <summary>Returns the screen-reader friendly name for the primary modifier (<c>"Command"</c> or <c>"Control"</c>).</summary>
    public static string PrimaryModifierAccessibleName(bool? isApple = null)
        => (isApple ?? IsApplePlatform) ? "Command" : "Control";

    /// <summary>
    /// Formats a primary-modifier shortcut chord for display (e.g. <c>"⌘⇧K"</c> on Apple platforms,
    /// <c>"Ctrl+Shift+K"</c> elsewhere).
    /// </summary>
    public static string FormatPrimaryShortcut(string key, bool shift = false, bool alt = false, bool? isApple = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        bool apple = isApple ?? IsApplePlatform;
        if (apple)
        {
            return string.Concat(alt ? "⌥" : string.Empty, shift ? "⇧" : string.Empty, "⌘", key);
        }
        return string.Concat(
            "Ctrl+",
            alt ? "Alt+" : string.Empty,
            shift ? "Shift+" : string.Empty,
            key);
    }
}
