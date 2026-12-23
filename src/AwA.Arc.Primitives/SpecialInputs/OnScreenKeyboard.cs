using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Built-in keyboard layout presets for <see cref="OnScreenKeyboard"/>.</summary>
public enum OnScreenKeyboardPreset
{
    Qwerty,
    Numeric,
    SignedNumeric,
    Digits,
}

/// <summary>Action kind performed by a key in <see cref="OnScreenKeyboard"/>.</summary>
public enum OnScreenKeyboardKeyKind
{
    Text,
    Space,
    Backspace,
    Enter,
    Tab,
    Shift,
    Left,
    Right,
    Page,
    Hide,
    Custom,
    Spacer,
}

/// <summary>Shift / Caps Lock state of <see cref="OnScreenKeyboard"/>.</summary>
public enum OnScreenKeyboardShiftState
{
    Off,
    On,
    Locked,
}

/// <summary>Definition of a single key on an <see cref="OnScreenKeyboardPage"/>.</summary>
public sealed record OnScreenKeyboardKey(
    OnScreenKeyboardKeyKind Kind,
    string Label,
    string? Text = null,
    string? ShiftText = null,
    string? TargetPage = null,
    double Width = 1.0,
    bool IsAccent = false)
{
    public static OnScreenKeyboardKey Char(string ch, string? shift = null, double width = 1.0)
        => new(OnScreenKeyboardKeyKind.Text, ch, ch, shift, Width: width);
}

/// <summary>A named page of rows inside an <see cref="OnScreenKeyboardLayout"/>.</summary>
public sealed record OnScreenKeyboardPage(string Name, IReadOnlyList<IReadOnlyList<OnScreenKeyboardKey>> Rows);

/// <summary>Multi-page key layout for <see cref="OnScreenKeyboard"/>.</summary>
public sealed record OnScreenKeyboardLayout(IReadOnlyList<OnScreenKeyboardPage> Pages)
{
    public static OnScreenKeyboardLayout FromPreset(OnScreenKeyboardPreset preset) => preset switch
    {
        OnScreenKeyboardPreset.Numeric => CreateNumeric(signed: false),
        OnScreenKeyboardPreset.SignedNumeric => CreateNumeric(signed: true),
        OnScreenKeyboardPreset.Digits => CreateDigits(),
        _ => CreateQwerty(),
    };

    private static OnScreenKeyboardLayout CreateQwerty()
    {
        var letters = new OnScreenKeyboardPage("letters",
        [
            RowChars("q", "w", "e", "r", "t", "y", "u", "i", "o", "p"),
            RowChars("a", "s", "d", "f", "g", "h", "j", "k", "l"),
            [
                new(OnScreenKeyboardKeyKind.Shift, "Shift", Width: 1.5),
                OnScreenKeyboardKey.Char("z"), OnScreenKeyboardKey.Char("x"), OnScreenKeyboardKey.Char("c"),
                OnScreenKeyboardKey.Char("v"), OnScreenKeyboardKey.Char("b"), OnScreenKeyboardKey.Char("n"),
                OnScreenKeyboardKey.Char("m"),
                new(OnScreenKeyboardKeyKind.Backspace, "⌫", Width: 1.5),
            ],
            [
                new(OnScreenKeyboardKeyKind.Page, "123", TargetPage: "symbols", Width: 1.4),
                OnScreenKeyboardKey.Char(",", "<", width: 1.0),
                new(OnScreenKeyboardKeyKind.Space, "space", Text: " ", Width: 4.2),
                OnScreenKeyboardKey.Char(".", ">", width: 1.0),
                new(OnScreenKeyboardKeyKind.Enter, "Return", Width: 1.6, IsAccent: true),
                new(OnScreenKeyboardKeyKind.Hide, "Hide", Width: 1.0),
            ],
        ]);

        var symbols = new OnScreenKeyboardPage("symbols",
        [
            RowChars("1", "2", "3", "4", "5", "6", "7", "8", "9", "0"),
            RowChars("-", "/", ":", ";", "(", ")", "$", "&", "@", "\""),
            [
                new(OnScreenKeyboardKeyKind.Page, "#+=", TargetPage: "more", Width: 1.5),
                OnScreenKeyboardKey.Char("."), OnScreenKeyboardKey.Char(","), OnScreenKeyboardKey.Char("?"),
                OnScreenKeyboardKey.Char("!"), OnScreenKeyboardKey.Char("'"),
                new(OnScreenKeyboardKeyKind.Backspace, "⌫", Width: 1.5),
            ],
            [
                new(OnScreenKeyboardKeyKind.Page, "ABC", TargetPage: "letters", Width: 1.4),
                new(OnScreenKeyboardKeyKind.Space, "space", Text: " ", Width: 5.0),
                new(OnScreenKeyboardKeyKind.Enter, "Return", Width: 1.8, IsAccent: true),
                new(OnScreenKeyboardKeyKind.Hide, "Hide", Width: 1.0),
            ],
        ]);

        var more = new OnScreenKeyboardPage("more",
        [
            RowChars("[", "]", "{", "}", "#", "%", "^", "*", "+", "="),
            RowChars("_", "\\", "|", "~", "<", ">", "€", "£", "¥", "•"),
            [
                new(OnScreenKeyboardKeyKind.Page, "123", TargetPage: "symbols", Width: 1.5),
                OnScreenKeyboardKey.Char("."), OnScreenKeyboardKey.Char(","), OnScreenKeyboardKey.Char("?"),
                OnScreenKeyboardKey.Char("!"), OnScreenKeyboardKey.Char("'"),
                new(OnScreenKeyboardKeyKind.Backspace, "⌫", Width: 1.5),
            ],
            [
                new(OnScreenKeyboardKeyKind.Page, "ABC", TargetPage: "letters", Width: 1.4),
                new(OnScreenKeyboardKeyKind.Space, "space", Text: " ", Width: 5.0),
                new(OnScreenKeyboardKeyKind.Enter, "Return", Width: 1.8, IsAccent: true),
                new(OnScreenKeyboardKeyKind.Hide, "Hide", Width: 1.0),
            ],
        ]);

        return new OnScreenKeyboardLayout([letters, symbols, more]);
    }

    private static OnScreenKeyboardLayout CreateNumeric(bool signed)
    {
        var bottomRow = signed
            ? new OnScreenKeyboardKey[]
            {
                OnScreenKeyboardKey.Char("-"),
                OnScreenKeyboardKey.Char("0"),
                OnScreenKeyboardKey.Char("."),
                new(OnScreenKeyboardKeyKind.Enter, "Enter", IsAccent: true),
            }
            : new OnScreenKeyboardKey[]
            {
                OnScreenKeyboardKey.Char("."),
                OnScreenKeyboardKey.Char("0"),
                new(OnScreenKeyboardKeyKind.Backspace, "⌫"),
                new(OnScreenKeyboardKeyKind.Enter, "Enter", IsAccent: true),
            };

        var rows = new List<IReadOnlyList<OnScreenKeyboardKey>>
        {
            new[] { OnScreenKeyboardKey.Char("1"), OnScreenKeyboardKey.Char("2"), OnScreenKeyboardKey.Char("3"), new OnScreenKeyboardKey(OnScreenKeyboardKeyKind.Backspace, "⌫") },
            new[] { OnScreenKeyboardKey.Char("4"), OnScreenKeyboardKey.Char("5"), OnScreenKeyboardKey.Char("6"), new OnScreenKeyboardKey(OnScreenKeyboardKeyKind.Left, "←") },
            new[] { OnScreenKeyboardKey.Char("7"), OnScreenKeyboardKey.Char("8"), OnScreenKeyboardKey.Char("9"), new OnScreenKeyboardKey(OnScreenKeyboardKeyKind.Right, "→") },
            bottomRow,
        };
        return new OnScreenKeyboardLayout([new OnScreenKeyboardPage("numeric", rows)]);
    }

    private static OnScreenKeyboardLayout CreateDigits()
    {
        return new OnScreenKeyboardLayout([new OnScreenKeyboardPage("digits",
        [
            [OnScreenKeyboardKey.Char("1"), OnScreenKeyboardKey.Char("2"), OnScreenKeyboardKey.Char("3")],
            [OnScreenKeyboardKey.Char("4"), OnScreenKeyboardKey.Char("5"), OnScreenKeyboardKey.Char("6")],
            [OnScreenKeyboardKey.Char("7"), OnScreenKeyboardKey.Char("8"), OnScreenKeyboardKey.Char("9")],
            [
                new(OnScreenKeyboardKeyKind.Backspace, "⌫"),
                OnScreenKeyboardKey.Char("0"),
                new(OnScreenKeyboardKeyKind.Enter, "Enter", IsAccent: true),
            ],
        ])]);
    }

    private static IReadOnlyList<OnScreenKeyboardKey> RowChars(params string[] chars)
    {
        var row = new OnScreenKeyboardKey[chars.Length];
        for (int i = 0; i < chars.Length; i++) row[i] = OnScreenKeyboardKey.Char(chars[i]);
        return row;
    }
}

/// <summary>
/// Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets
/// as well as custom multi-page layouts. Never steals keyboard focus from the active input; dispatches text and
/// control keys to the focused element (or <see cref="Target"/>) and notifies <see cref="OnKeyInvoked"/>.
/// </summary>
public sealed partial class OnScreenKeyboard : Component
{
    private ControllableState<string> _currentPage => field ??= new(StringComparer.Ordinal);
    private ControllableState<OnScreenKeyboardShiftState> _shift => field ??= new();
    private DateTimeOffset? _lastShiftTap;

    /// <summary>Built-in preset used when <see cref="Layout"/> is null (default Qwerty).</summary>
    public OnScreenKeyboardPreset Preset { get; set; } = OnScreenKeyboardPreset.Qwerty;

    /// <summary>Optional custom layout overriding <see cref="Preset"/>.</summary>
    public OnScreenKeyboardLayout? Layout { get; set; }

    /// <summary>Controlled active page name.</summary>
    public string? CurrentPage { get; set; }

    /// <summary>Callback invoked when active page changes.</summary>
    public Action<string>? CurrentPageChanged { get; set; }

    /// <summary>Controlled Shift / CapsLock state.</summary>
    public OnScreenKeyboardShiftState? ShiftState { get; set; }

    /// <summary>Callback invoked when Shift state changes.</summary>
    public Action<OnScreenKeyboardShiftState>? ShiftStateChanged { get; set; }

    /// <summary>Optional explicit target element ref receiving synthesized text and key events.</summary>
    public Ref<Element>? Target { get; set; }

    /// <summary>Optional explicit target element instance receiving synthesized text and key events.</summary>
    public Element? TargetElement { get; set; }

    /// <summary>Callback invoked on every key press with the pressed key and resolved text (if any).</summary>
    public Action<OnScreenKeyboardKey, string?>? OnKeyInvoked { get; set; }

    /// <summary>Callback invoked immediately after a key event has been dispatched to the target element.</summary>
    public Action<OnScreenKeyboardKey, string?>? OnKeyDispatched { get; set; }

    /// <summary>Callback invoked when the Hide key is pressed.</summary>
    public Action? OnHideRequested { get; set; }

    /// <summary>Disables all keys.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the keyboard panel.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var layout = Layout ?? OnScreenKeyboardLayout.FromPreset(Preset);
        string defaultPage = layout.Pages.Count > 0 ? layout.Pages[0].Name : "letters";
        string pageName = _currentPage.Sync(CurrentPage is not null, CurrentPage ?? defaultPage, defaultPage, CurrentPageChanged);
        var shiftState = _shift.Sync(ShiftState.HasValue, ShiftState ?? OnScreenKeyboardShiftState.Off, OnScreenKeyboardShiftState.Off, ShiftStateChanged);

        var page = FindPage(layout, pageName) ?? (layout.Pages.Count > 0 ? layout.Pages[0] : null);
        bool shifted = shiftState != OnScreenKeyboardShiftState.Off;

        var rowsNodes = new NodeList();
        if (page is not null)
        {
            for (int r = 0; r < page.Rows.Count; r++)
            {
                var rowKeys = page.Rows[r];
                var rowDiv = new Div { Class = "flex w-full items-stretch gap-1.5" };
                rowDiv.Attributes["data-slot"] = "arc-osk-row";

                for (int k = 0; k < rowKeys.Count; k++)
                {
                    var key = rowKeys[k];
                    string flexStyle = "flex-grow: " + key.Width.ToString("0.##", CultureInfo.InvariantCulture) + "; flex-basis: 0px;";

                    if (key.Kind == OnScreenKeyboardKeyKind.Spacer)
                    {
                        rowDiv.Children.Add(new Div { Style = flexStyle });
                        continue;
                    }

                    string displayLabel = ResolveDisplayLabel(key, shifted);
                    bool isShiftKey = key.Kind == OnScreenKeyboardKeyKind.Shift;
                    bool isShiftActive = isShiftKey && shifted;

                    string keyClass = ArcParts.Cn(
                        "inline-flex h-11 min-w-[32px] items-center justify-center rounded-[10px] border px-2 text-sm font-medium transition-colors outline-none select-none cursor-pointer " +
                        "active:scale-95 disabled:pointer-events-none disabled:opacity-40",
                        key.IsAccent
                            ? "border-accent bg-accent text-accent-foreground hover:bg-accent-strong"
                            : isShiftActive
                                ? "border-accent bg-accent-subtle text-accent"
                                : key.Kind is OnScreenKeyboardKeyKind.Text or OnScreenKeyboardKeyKind.Space
                                    ? "border-border bg-surface text-foreground shadow-resting hover:bg-surface-muted"
                                    : "border-border bg-surface-muted text-secondary hover:text-foreground");

                    var capturedKey = key;
                    var btn = new UIButton
                    {
                        Key = r.ToString(CultureInfo.InvariantCulture) + "-" + k.ToString(CultureInfo.InvariantCulture) + "-" + key.Label,
                        Disabled = Disabled,
                        TabIndex = -1,
                        Class = keyClass,
                        Style = flexStyle,
                        OnPointerDown = e => e.PreventDefault(),
                        OnClick = _ => InvokeKey(capturedKey, shiftState),
                        Children = [BuildKeyContent(key, displayLabel, shiftState)],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-osk-key";
                    btn.Attributes["data-kind"] = key.Kind.ToString().ToLowerInvariant();
                    if (isShiftKey)
                    {
                        btn.Attributes["aria-pressed"] = isShiftActive ? "true" : "false";
                        btn.Attributes["data-shift"] = shiftState.ToString().ToLowerInvariant();
                    }
                    rowDiv.Children.Add(btn);
                }

                rowsNodes.Add(rowDiv);
            }
        }

        var root = ArcParts.Style(
            new Div { Children = rowsNodes },
            "arc-on-screen-keyboard",
            "flex w-full flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-2.5 shadow-resting select-none",
            Class,
            Rest);
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = "On-screen keyboard";
        root.Attributes["data-page"] = page?.Name ?? "";
        root.Attributes["data-shift"] = shiftState.ToString().ToLowerInvariant();
        return root;
    }

    private static Node BuildKeyContent(OnScreenKeyboardKey key, string label, OnScreenKeyboardShiftState shift)
    {
        return key.Kind switch
        {
            OnScreenKeyboardKeyKind.Shift => new Span(shift == OnScreenKeyboardShiftState.Locked ? "⇪" : "⇧") { Class = "text-base leading-none" },
            OnScreenKeyboardKeyKind.Hide => ArcParts.Glyph(ArcIcons.Keyboard, "size-4 pointer-events-none"),
            _ => new UIText(label),
        };
    }

    private void InvokeKey(OnScreenKeyboardKey key, OnScreenKeyboardShiftState currentShift)
    {
        if (Disabled) return;

        bool shifted = currentShift != OnScreenKeyboardShiftState.Off;
        string? resolvedText = ResolveOutputText(key, shifted);
        OnKeyInvoked?.Invoke(key, resolvedText);

        switch (key.Kind)
        {
            case OnScreenKeyboardKeyKind.Shift:
                HandleShiftTap(currentShift);
                return;
            case OnScreenKeyboardKeyKind.Page:
                if (!string.IsNullOrEmpty(key.TargetPage))
                {
                    _currentPage.Set(key.TargetPage);
                    if (currentShift == OnScreenKeyboardShiftState.On)
                    {
                        _shift.Set(OnScreenKeyboardShiftState.Off);
                    }
                }
                return;
            case OnScreenKeyboardKeyKind.Hide:
                OnHideRequested?.Invoke();
                return;
            case OnScreenKeyboardKeyKind.Custom:
                return;
        }

        EnsureTargetFocused();
        if (Root is { } root)
        {
            if (resolvedText is not null)
            {
                root.Input.DispatchTextInput(resolvedText);
            }
            else
            {
                var (phys, logical) = MapControlKey(key.Kind);
                if (phys != PhysicalKey.Unknown)
                {
                    var mods = shifted ? KeyModifiers.Shift : KeyModifiers.None;
                    var now = root.Clock?.Now ?? TimeSpan.Zero;
                    root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, phys, mods, false, 0, now, logical));
                    root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, phys, mods, false, 0, now, logical));
                }
            }
        }

        if (currentShift == OnScreenKeyboardShiftState.On)
        {
            _shift.Set(OnScreenKeyboardShiftState.Off);
        }

        OnKeyDispatched?.Invoke(key, resolvedText);
    }

    private void HandleShiftTap(OnScreenKeyboardShiftState current)
    {
        var now = DateTimeOffset.UtcNow;
        if (current == OnScreenKeyboardShiftState.Off)
        {
            _lastShiftTap = now;
            _shift.Set(OnScreenKeyboardShiftState.On);
        }
        else if (current == OnScreenKeyboardShiftState.On)
        {
            if (_lastShiftTap.HasValue && (now - _lastShiftTap.Value).TotalMilliseconds <= 450)
            {
                _lastShiftTap = null;
                _shift.Set(OnScreenKeyboardShiftState.Locked);
            }
            else
            {
                _lastShiftTap = null;
                _shift.Set(OnScreenKeyboardShiftState.Off);
            }
        }
        else
        {
            _lastShiftTap = null;
            _shift.Set(OnScreenKeyboardShiftState.Off);
        }
    }

    private void EnsureTargetFocused()
    {
        var explicitTarget = TargetElement ?? Target?.Current;
        if (explicitTarget is { IsAttached: true } && Root is { } root && !ReferenceEquals(root.FocusManager.FocusedElement, explicitTarget))
        {
            explicitTarget.Focus(new FocusOptions { PreventScroll = true });
        }
    }

    private static string ResolveDisplayLabel(OnScreenKeyboardKey key, bool shifted)
    {
        if (key.Kind != OnScreenKeyboardKeyKind.Text) return key.Label;
        if (!shifted) return key.Label;
        return key.ShiftText ?? key.Label.ToUpper(CultureInfo.CurrentCulture);
    }

    private static string? ResolveOutputText(OnScreenKeyboardKey key, bool shifted)
    {
        if (key.Kind == OnScreenKeyboardKeyKind.Space) return " ";
        if (key.Kind != OnScreenKeyboardKeyKind.Text) return null;
        string raw = key.Text ?? key.Label;
        if (!shifted) return raw;
        return key.ShiftText ?? raw.ToUpper(CultureInfo.CurrentCulture);
    }

    private static (PhysicalKey Physical, string Logical) MapControlKey(OnScreenKeyboardKeyKind kind) => kind switch
    {
        OnScreenKeyboardKeyKind.Backspace => (PhysicalKey.Backspace, "Backspace"),
        OnScreenKeyboardKeyKind.Enter => (PhysicalKey.Enter, "Enter"),
        OnScreenKeyboardKeyKind.Tab => (PhysicalKey.Tab, "Tab"),
        OnScreenKeyboardKeyKind.Left => (PhysicalKey.ArrowLeft, "ArrowLeft"),
        OnScreenKeyboardKeyKind.Right => (PhysicalKey.ArrowRight, "ArrowRight"),
        _ => (PhysicalKey.Unknown, ""),
    };

    private static OnScreenKeyboardPage? FindPage(OnScreenKeyboardLayout layout, string name)
    {
        for (int i = 0; i < layout.Pages.Count; i++)
        {
            if (string.Equals(layout.Pages[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return layout.Pages[i];
            }
        }
        return null;
    }
}
