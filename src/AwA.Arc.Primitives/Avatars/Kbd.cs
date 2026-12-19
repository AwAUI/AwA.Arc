using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Which symbols <see cref="Kbd"/> draws for modifier and special keys.</summary>
public enum KbdPlatform
{
    /// <summary>Apple symbols on macOS, PC key names elsewhere (follows <see cref="Shortcuts.UseMacConventions"/>).</summary>
    Auto,
    /// <summary>Apple symbols (<c>⌘</c>, <c>⌥</c>, <c>⇧</c>, <c>⌃</c>, <c>↵</c>).</summary>
    Mac,
    /// <summary>Windows/Linux labels (<c>Ctrl</c>, <c>Alt</c>, <c>Shift</c>, <c>Enter</c>).</summary>
    Pc,
}

/// <summary>
/// Resolves <see cref="KbdPlatform.Auto"/> to <see cref="KbdPlatform.Mac"/> or <see cref="KbdPlatform.Pc"/> exactly
/// the way <see cref="Kbd"/> does (Arc's <c>useKbdPlatform</c>), so menus and hints can share one platform choice.
/// </summary>
public static class KbdPlatformHelper
{
    /// <summary>Returns <paramref name="platform"/> unchanged unless it is <see cref="KbdPlatform.Auto"/>.</summary>
    public static KbdPlatform Resolve(KbdPlatform platform = KbdPlatform.Auto) => platform switch
    {
        KbdPlatform.Mac => KbdPlatform.Mac,
        KbdPlatform.Pc => KbdPlatform.Pc,
        _ => Shortcuts.UseMacConventions ? KbdPlatform.Mac : KbdPlatform.Pc,
    };
}

/// <summary>
/// Keyboard keys and shortcuts drawn as crisp key caps (native <c>&lt;kbd&gt;</c>), <c>⌘</c> or <c>Ctrl</c> by platform.
/// Each cap rests on a hairline ledge; with <see cref="Listen"/> a cap sinks onto it while its key is held anywhere in the
/// window and springs back on release. <see cref="OnTrigger"/> binds the shortcut in the same place it is shown.
/// </summary>
/// <remarks>
/// AwAUI reports key-down globally (<see cref="InputManager.PreviewKeyDown"/>) but has no window-level key-up hook, so
/// caps lift on their own shortly after the last key-down (the same 170ms fallback Arc uses for macOS Command chords),
/// and every cap is released when the window deactivates or the app goes to the background.
/// </remarks>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Release timer is disposed in Component.OnUnmount.")]
public sealed partial class Kbd : Component
{
    /// <summary>Caps lift on their own this long after the last key-down (macOS drops key-up while Command is held).</summary>
    private static readonly TimeSpan s_releaseAfterKeyDown = TimeSpan.FromMilliseconds(170);

    /// <summary>A modifier pressed on its own stays down a little longer so the cap does not flicker before the chord key.</summary>
    private static readonly TimeSpan s_modifierOnlyHold = TimeSpan.FromMilliseconds(420);

    private const KeyModifiers ChordModifierMask = KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta;

    private sealed record KbdToken(string Canonical, string Display, string SpokenName, bool IsModifier);

    private readonly State<HashSet<string>> _held = new(() => new HashSet<string>(StringComparer.Ordinal));
    private IReadOnlyList<KbdToken> _listenTokens = Array.Empty<KbdToken>();
    private IDisposable? _releaseTimer;

    public Kbd() { }

    public Kbd(string text)
    {
        Text = text;
    }

    /// <summary>
    /// The shortcut as a chord string such as <c>"mod+shift+p"</c>. Names are case insensitive: <c>mod</c>, <c>cmd</c>,
    /// <c>ctrl</c>, <c>alt</c>/<c>option</c>, <c>shift</c>, <c>enter</c>, <c>esc</c>, <c>tab</c>, <c>backspace</c>,
    /// <c>delete</c>, <c>space</c>, <c>up</c>, <c>down</c>, <c>left</c>, <c>right</c>, <c>pageup</c>, <c>pagedown</c>,
    /// <c>home</c>, <c>end</c>, <c>plus</c>, <c>capslock</c>, <c>f1</c>–<c>f24</c>, letters, digits and any single character.
    /// </summary>
    public string? Keys { get; set; }

    /// <summary>The shortcut as ordered key names such as <c>["mod", "enter"]</c> (wins over <see cref="Keys"/>).</summary>
    public IReadOnlyList<string>? KeyList { get; set; }

    /// <summary>One custom cap drawn verbatim when no keys are set, e.g. <c>"Esc"</c>. Also works with <see cref="Listen"/>.</summary>
    public string? Text { get; set; }

    /// <summary>Custom content for one cap when no keys are set.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Cap height: Small 18px (running text), Medium 22px (menus, lists), Large 28px (hero hints). Default Medium.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Which symbols to draw. Default <see cref="KbdPlatform.Auto"/>.</summary>
    public new KbdPlatform Platform { get; set; } = KbdPlatform.Auto;

    /// <summary>
    /// Press each cap while its key is held anywhere in the window. Plain keys without a command modifier stay quiet while
    /// focus is in a text field. Default false.
    /// </summary>
    public bool Listen { get; set; }

    /// <summary>Press every cap, for example for 150ms after the same action runs from a click. Default false.</summary>
    public bool Pressed { get; set; }

    /// <summary>
    /// Called on key-down when the whole shortcut matches with exactly its modifiers while <see cref="Listen"/> is on.
    /// The default action is prevented and key repeats are ignored.
    /// </summary>
    public Action<KeyEvent>? OnTrigger { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the theme's motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Classes merged onto the outer <c>&lt;kbd&gt;</c> element.</summary>
    public string? Class { get; set; }

    /// <summary>Inline styles on the outer <c>&lt;kbd&gt;</c> element.</summary>
    public string? Style { get; set; }

    /// <summary>Other attributes pass through to the outer <c>&lt;kbd&gt;</c> element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _releaseTimer?.Dispose();
        _releaseTimer = null;
    }

    protected override Node Build()
    {
        var platform = KbdPlatformHelper.Resolve(Platform);
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        var tokens = ResolveTokens(platform);

        // A plain-string custom cap (Text) still listens for the key it names.
        bool customCap = tokens.Count == 0;
        _listenTokens = customCap
            ? (!string.IsNullOrWhiteSpace(Text) && Children is null ? [ParseToken(Text.Trim(), platform)] : Array.Empty<KbdToken>())
            : tokens;

        bool listen = Listen;
        UseEffect(() => listen ? Subscribe() : null, listen);

        var held = _held.Value;
        int ledgePx = Size == ControlSize.Large ? 2 : 1;

        if (customCap)
        {
            bool down = Pressed || (_listenTokens.Count == 1 && held.Contains(_listenTokens[0].Canonical));
            var cap = new KbdElement();
            if (!string.IsNullOrEmpty(Text)) cap.Children.Add(new Span(Text));
            if (Children is not null) cap.Children.AddRange(Children);
            ApplyCap(cap, down, ledgePx, motion);
            var styled = ArcParts.Style(cap, "arc-kbd", null, Class, Rest);
            ApplyRootStyle(styled, platform, down);
            return styled;
        }

        if (tokens.Count == 1)
        {
            // A single key is one kbd; only combinations nest one kbd per key inside an outer kbd.
            var tok = tokens[0];
            bool down = Pressed || held.Contains(tok.Canonical);
            var cap = BuildCap(tok, down, ledgePx, motion);
            var styled = ArcParts.Style(cap, "arc-kbd", null, Class, Rest);
            ApplyRootStyle(styled, platform, down);
            return styled;
        }

        var caps = new NodeList(tokens.Count);
        bool anyDown = Pressed;
        for (int i = 0; i < tokens.Count; i++)
        {
            var tok = tokens[i];
            bool down = Pressed || held.Contains(tok.Canonical);
            anyDown |= down;
            var cap = BuildCap(tok, down, ledgePx, motion);
            cap.Key = FormattableString.Invariant($"{i}-{tok.Canonical}");
            cap.Attributes["data-slot"] = "arc-kbd-cap";
            caps.Add(cap);
        }

        var outer = ArcParts.Style(
            new KbdElement { Children = caps },
            "arc-kbd",
            "inline-flex flex-nowrap items-baseline gap-[3px] whitespace-nowrap align-baseline select-none pointer-events-none",
            Class,
            Rest);
        ApplyRootStyle(outer, platform, anyDown);
        return outer;
    }

    private void ApplyRootStyle(KbdElement root, KbdPlatform platform, bool down)
    {
        root.Attributes["data-platform"] = platform == KbdPlatform.Mac ? "mac" : "pc";
        root.Attributes["data-pressed"] = down ? "true" : "false";
        if (!string.IsNullOrEmpty(Style))
        {
            string? existing = root.Style.Text;
            root.Style = string.IsNullOrEmpty(existing) ? Style : existing + " " + Style;
        }
    }

    private KbdElement BuildCap(KbdToken tok, bool down, int ledgePx, ArcMotionLevel motion)
    {
        // The symbol is hidden from assistive tech; a visually hidden name is read instead (⌘ ⇧ P → "Command Shift P").
        var symbol = new Span(tok.Display);
        symbol.Attributes["aria-hidden"] = "true";
        var spoken = new Span(tok.SpokenName) { Class = "sr-only" };

        var cap = new KbdElement { Children = [symbol, spoken] };
        cap.Attributes["data-key"] = tok.Canonical;
        ApplyCap(cap, down, ledgePx, motion);
        return cap;
    }

    private void ApplyCap(KbdElement cap, bool down, int ledgePx, ArcMotionLevel motion)
    {
        string sizeClass = Size switch
        {
            ControlSize.Small => "h-[18px] min-w-[18px] rounded-[4px] px-1 text-[10px]",
            ControlSize.Large => "h-[28px] min-w-[28px] rounded-[7px] px-2 text-[13px]",
            _ => "h-[22px] min-w-[22px] rounded-[5px] px-1.5 text-[11px]",
        };

        cap.Class = ArcParts.Cn(
            "relative inline-flex shrink-0 items-center justify-center whitespace-nowrap border border-border bg-surface-muted " +
            "font-sans font-medium leading-none tabular-nums align-baseline select-none pointer-events-none",
            sizeClass,
            down ? "border-border-strong text-foreground" : "text-secondary",
            cap.Class.Text);

        cap.Attributes["data-pressed"] = down ? "true" : "false";
        cap.Style = CapStyle(down, ledgePx, motion);
    }

    /// <summary>
    /// A press drops the cap onto its ledge in 50ms (travel = ledge height, ledge shadow closes, face darkens a step);
    /// release springs back over 260ms on the shared spring curve. Transform and box-shadow only, no layout work.
    /// Reduced motion keeps the color and ledge change and drops the travel; Off changes state instantly.
    /// </summary>
    private static string CapStyle(bool down, int ledgePx, ArcMotionLevel motion)
    {
        string ledge = down
            ? "box-shadow: 0 0px 0 0 var(--arc-border-strong);"
            : FormattableString.Invariant($"box-shadow: 0 {ledgePx}px 0 0 var(--arc-border-strong);");
        string face = down ? " background-color: color-mix(in srgb, var(--arc-surface-muted), black 8%);" : "";
        string travel = motion == ArcMotionLevel.Full && down
            ? FormattableString.Invariant($" transform: translateY({ledgePx}px);")
            : " transform: translateY(0px);";

        string transition = (motion, down) switch
        {
            (ArcMotionLevel.Off, _) => " transition: none;",
            (ArcMotionLevel.Reduced, true) => " transition: box-shadow 50ms ease-out, background-color 50ms ease-out, border-color 50ms ease-out;",
            (ArcMotionLevel.Reduced, false) => " transition: box-shadow 260ms var(--ease-arc-standard), background-color 260ms var(--ease-arc-standard), border-color 260ms var(--ease-arc-standard);",
            (_, true) => " transition: transform 50ms ease-out, box-shadow 50ms ease-out, background-color 50ms ease-out, border-color 50ms ease-out;",
            _ => " transition: transform 260ms var(--ease-arc-spring), box-shadow 260ms var(--ease-arc-spring), background-color 260ms var(--ease-arc-standard), border-color 260ms var(--ease-arc-standard);",
        };

        return ledge + face + travel + transition;
    }

    // ---- Token parsing ------------------------------------------------------------------------

    private List<KbdToken> ResolveTokens(KbdPlatform platform)
    {
        var result = new List<KbdToken>();
        if (KeyList is { Count: > 0 })
        {
            for (int i = 0; i < KeyList.Count; i++)
            {
                string part = KeyList[i] ?? "";
                // " " is the space key; everything else is trimmed.
                if (part == " ") result.Add(ParseToken(part, platform));
                else if (part.Trim().Length > 0) result.Add(ParseToken(part.Trim(), platform));
            }
        }
        else if (!string.IsNullOrWhiteSpace(Keys))
        {
            foreach (var part in SplitChord(Keys))
            {
                result.Add(ParseToken(part, platform));
            }
        }
        return result;
    }

    /// <summary>Splits <c>"mod+shift+p"</c>; a literal plus is written <c>"mod++"</c>, <c>"+"</c> or <c>"mod+plus"</c>.</summary>
    private static List<string> SplitChord(string chord)
    {
        var parts = new List<string>();
        string s = chord.Trim();
        int start = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] != '+') continue;
            if (i == start)
            {
                // A '+' with nothing before it is the plus key itself.
                parts.Add("+");
                start = i + 1;
                if (start < s.Length && s[start] == '+') start++;
                i = start - 1;
                continue;
            }
            parts.Add(s.Substring(start, i - start).Trim());
            start = i + 1;
        }
        if (start < s.Length) parts.Add(s.Substring(start).Trim());
        parts.RemoveAll(static p => p.Length == 0);
        return parts;
    }

    private static KbdToken ParseToken(string raw, KbdPlatform platform)
    {
        bool mac = platform == KbdPlatform.Mac;
        string lower = raw == " " ? " " : raw.Trim().ToLowerInvariant();
        return lower switch
        {
            "mod" => mac ? new("meta", "⌘", "Command", true) : new("control", "Ctrl", "Control", true),
            "cmd" or "command" or "meta" or "⌘" or "win" or "super" => mac
                ? new("meta", "⌘", "Command", true)
                : new("meta", "Win", "Windows", true),
            "ctrl" or "control" or "⌃" => mac ? new("control", "⌃", "Control", true) : new("control", "Ctrl", "Control", true),
            "alt" or "option" or "opt" or "⌥" => mac ? new("alt", "⌥", "Option", true) : new("alt", "Alt", "Alt", true),
            "shift" or "⇧" => mac ? new("shift", "⇧", "Shift", true) : new("shift", "Shift", "Shift", true),
            "enter" or "return" or "↵" or "⏎" => mac ? new("enter", "↵", "Return", false) : new("enter", "Enter", "Enter", false),
            "esc" or "escape" => new("escape", "Esc", "Escape", false),
            "tab" or "⇥" => mac ? new("tab", "⇥", "Tab", false) : new("tab", "Tab", "Tab", false),
            "backspace" or "⌫" => mac ? new("backspace", "⌫", "Delete", false) : new("backspace", "Backspace", "Backspace", false),
            "delete" or "del" or "⌦" => mac ? new("delete", "⌦", "Forward Delete", false) : new("delete", "Del", "Delete", false),
            "space" or " " or "spacebar" => new(" ", "Space", "Space", false),
            "up" or "arrowup" or "↑" => new("arrowup", "↑", "Up Arrow", false),
            "down" or "arrowdown" or "↓" => new("arrowdown", "↓", "Down Arrow", false),
            "left" or "arrowleft" or "←" => new("arrowleft", "←", "Left Arrow", false),
            "right" or "arrowright" or "→" => new("arrowright", "→", "Right Arrow", false),
            "pageup" or "pgup" => mac ? new("pageup", "⇞", "Page Up", false) : new("pageup", "PgUp", "Page Up", false),
            "pagedown" or "pgdn" => mac ? new("pagedown", "⇟", "Page Down", false) : new("pagedown", "PgDn", "Page Down", false),
            "home" => mac ? new("home", "↖", "Home", false) : new("home", "Home", "Home", false),
            "end" => mac ? new("end", "↘", "End", false) : new("end", "End", "End", false),
            "plus" or "+" => new("+", "+", "Plus", false),
            "capslock" or "caps" or "⇪" => mac ? new("capslock", "⇪", "Caps Lock", false) : new("capslock", "Caps", "Caps Lock", false),
            _ when lower.Length >= 2 && lower[0] == 'f'
                && int.TryParse(lower.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int fn) && fn is >= 1 and <= 24
                => new(lower, FormattableString.Invariant($"F{fn}"), FormattableString.Invariant($"F{fn}"), false),
            _ when raw.Length == 1 => new(lower, raw.ToUpperInvariant(), SpokenCharacter(raw[0]), false),
            _ => new(lower, raw, raw, false),
        };
    }

    private static string SpokenCharacter(char c) => c switch
    {
        '/' => "Slash",
        '\\' => "Backslash",
        '.' => "Period",
        ',' => "Comma",
        ';' => "Semicolon",
        '\'' => "Quote",
        '`' => "Backtick",
        '-' => "Minus",
        '=' => "Equals",
        '[' => "Left Bracket",
        ']' => "Right Bracket",
        '?' => "Question Mark",
        _ => char.ToUpperInvariant(c).ToString(),
    };

    // ---- Listening ----------------------------------------------------------------------------

    private Action? Subscribe()
    {
        if (Root is not { } root) return null;
        var host = root.Host;
        root.Input.PreviewKeyDown += OnPreviewKeyDown;
        if (host is not null)
        {
            host.WindowActivated += OnWindowActivated;
            host.LifecycleChanged += OnLifecycleChanged;
        }

        return () =>
        {
            root.Input.PreviewKeyDown -= OnPreviewKeyDown;
            if (host is not null)
            {
                host.WindowActivated -= OnWindowActivated;
                host.LifecycleChanged -= OnLifecycleChanged;
            }
            _releaseTimer?.Dispose();
            _releaseTimer = null;
            ReleaseAll();
        };
    }

    private void OnWindowActivated(bool active)
    {
        if (!active) ReleaseAll();
    }

    private void OnLifecycleChanged(AppLifecycle lifecycle)
    {
        if (lifecycle is AppLifecycle.Inactive or AppLifecycle.Background) ReleaseAll();
    }

    private void OnPreviewKeyDown(KeyEvent e)
    {
        var tokens = _listenTokens;
        if (tokens.Count == 0 || !IsMounted) return;

        bool hasCommandModifier = false;
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].Canonical is "meta" or "control" or "alt")
            {
                hasCommandModifier = true;
                break;
            }
        }

        // Plain keys never fire (or press) while someone types in an input, textarea, select or contenteditable.
        if (!hasCommandModifier && IsEditableTarget(e.Target)) return;

        var mods = e.Modifiers & ChordModifierMask;
        string keyName = NormalizeEventKey(e.Key);
        string? physicalName = PhysicalName(e.PhysicalKey);

        var next = new HashSet<string>(StringComparer.Ordinal);
        KbdToken? mainMatched = null;
        for (int i = 0; i < tokens.Count; i++)
        {
            var tok = tokens[i];
            bool isDown = tok.Canonical switch
            {
                "meta" => (mods & KeyModifiers.Meta) != 0,
                "control" => (mods & KeyModifiers.Control) != 0,
                "alt" => (mods & KeyModifiers.Alt) != 0,
                "shift" => (mods & KeyModifiers.Shift) != 0,
                _ => string.Equals(tok.Canonical, keyName, StringComparison.Ordinal)
                     || (physicalName is not null && string.Equals(tok.Canonical, physicalName, StringComparison.Ordinal)),
            };
            if (!isDown) continue;
            next.Add(tok.Canonical);
            if (!tok.IsModifier) mainMatched = tok;
        }

        // The pressed key itself is a modifier (e.g. Meta) – it is reflected in the modifier flags already.
        bool keyIsModifier = keyName is "meta" or "control" or "alt" or "shift";

        if (next.Count == tokens.Count && OnTrigger is { } trigger && !e.IsRepeat && (mainMatched is not null || keyIsModifier))
        {
            var expected = KeyModifiers.None;
            for (int i = 0; i < tokens.Count; i++)
            {
                expected |= tokens[i].Canonical switch
                {
                    "meta" => KeyModifiers.Meta,
                    "control" => KeyModifiers.Control,
                    "alt" => KeyModifiers.Alt,
                    "shift" => KeyModifiers.Shift,
                    _ => KeyModifiers.None,
                };
            }

            // Symbols typed with Shift ("?" on US layouts) match without listing shift explicitly.
            var actual = mods;
            if ((expected & KeyModifiers.Shift) == 0 && mainMatched is { } main && main.Canonical.Length == 1
                && !char.IsLetterOrDigit(main.Canonical[0]))
            {
                actual &= ~KeyModifiers.Shift;
            }

            if (actual == expected)
            {
                e.PreventDefault();
                trigger(e);
            }
        }

        var current = _held.Peek();
        if (!current.SetEquals(next))
        {
            _held.Value = next;
        }

        _releaseTimer?.Dispose();
        _releaseTimer = null;
        if (next.Count > 0 && Root?.Clock is { } clock)
        {
            bool modifiersOnly = mainMatched is null;
            _releaseTimer = clock.Schedule(modifiersOnly ? s_modifierOnlyHold : s_releaseAfterKeyDown, () =>
            {
                _releaseTimer = null;
                ReleaseAll();
            });
        }
    }

    private void ReleaseAll()
    {
        if (!IsMounted) return;
        if (_held.Peek().Count > 0)
        {
            _held.Value = new HashSet<string>(StringComparer.Ordinal);
        }
    }

    private static string NormalizeEventKey(string? key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        if (key == " ") return " ";
        string lower = key.ToLowerInvariant();
        return lower switch
        {
            "meta" or "os" or "super" or "command" => "meta",
            "control" or "ctrl" => "control",
            "alt" or "option" or "altgraph" => "alt",
            "shift" => "shift",
            "return" => "enter",
            "esc" => "escape",
            "spacebar" or "space" => " ",
            "del" => "delete",
            "up" => "arrowup",
            "down" => "arrowdown",
            "left" => "arrowleft",
            "right" => "arrowright",
            _ => lower,
        };
    }

    /// <summary>Layout-independent fallback so Option/Shift-altered letters and digits still match (<c>KeyP</c> → <c>p</c>).</summary>
    private static string? PhysicalName(PhysicalKey key)
    {
        if (key is >= PhysicalKey.KeyA and <= PhysicalKey.KeyZ)
        {
            return ((char)('a' + (key - PhysicalKey.KeyA))).ToString();
        }
        if (key is >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9)
        {
            return ((char)('0' + (key - PhysicalKey.Digit0))).ToString();
        }
        return null;
    }

    private static bool IsEditableTarget(Element? target)
    {
        for (var el = target; el is not null; el = el.Parent)
        {
            if (el is InputElement) return true;
            if (string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(el.Tag, "select", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string? editable = el.GetAttribute("contenteditable");
            if (editable is not null && !string.Equals(editable, "false", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private sealed class KbdElement : ElementNode
    {
        protected override Element CreateElement() => new Element("kbd");
    }
}
