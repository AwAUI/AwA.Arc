using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Keycap legend convention for <see cref="KeycapKeyboard"/>.</summary>
public enum KeycapPlatform
{
    Mac,
    Windows,
}

/// <summary>
/// Interactive tactile mechanical keycap keyboard: responds to mouse clicks and physical keyboard
/// presses with 3D depressed keycap states, shortcut highlighting, and an integrated live text display.
/// </summary>
public sealed partial class KeycapKeyboard : Component
{
    private static readonly string[] s_fnKeys = ["ESC", "F1", "F2", "F3", "F4", "F5"];

    private static readonly string[][] s_rows =
    [
        ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"],
        ["A", "S", "D", "F", "G", "H", "J", "K", "L"],
        ["Z", "X", "C", "V", "B", "N", "M", "⌫"],
    ];

    private readonly State<string> _value = new("ARC");
    private readonly State<string?> _pressedKey = new((string?)null);
    private readonly State<string?> _lastInvoked = new((string?)null);

    public string Label { get; set; } = "Interactive keyboard";
    public string Placeholder { get; set; } = "Type or click keycaps...";
    public string? Value { get; set; }
    public string? Shortcut { get; set; } = "CMD+K";
    public int MaxLength { get; set; } = 32;
    public bool ShowsText { get; set; } = true;
    public bool ShowsFunctionRow { get; set; }
    public KeycapPlatform Platform { get; set; } = KeycapPlatform.Mac;
    public Action<string>? OnKeyInvoked { get; set; }
    public Action<string>? OnValueChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private void TriggerKey(string legend)
    {
        _pressedKey.Value = legend;
        _lastInvoked.Value = legend;
        string cur = Value ?? _value.Peek();
        string next = cur;

        if (string.Equals(legend, "⌫", StringComparison.Ordinal) || string.Equals(legend, "Backspace", StringComparison.OrdinalIgnoreCase))
        {
            if (cur.Length > 0) next = cur[..^1];
        }
        else if (string.Equals(legend, "SPACE", StringComparison.Ordinal))
        {
            if (cur.Length < MaxLength) next = cur + " ";
        }
        else if (string.Equals(legend, "ENTER", StringComparison.Ordinal))
        {
            next = "";
        }
        else if (legend.Length == 1 && cur.Length < MaxLength)
        {
            next = cur + legend;
        }

        if (!string.Equals(next, cur, StringComparison.Ordinal))
        {
            _value.Value = next;
            OnValueChanged?.Invoke(next);
        }
        OnKeyInvoked?.Invoke(legend);
    }

    private bool IsShortcutKey(string legend)
    {
        if (string.IsNullOrWhiteSpace(Shortcut)) return false;
        var parts = Shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (string.Equals(parts[i].Trim(), legend, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    protected override Node Build()
    {
        string text = Value ?? _value.Value;
        string? pressed = _pressedKey.Value;
        string? lastKey = _lastInvoked.Value;

        var rowsNodes = new NodeList(5);

        if (ShowsFunctionRow)
        {
            var fnKeys = new NodeList(s_fnKeys.Length);
            for (int i = 0; i < s_fnKeys.Length; i++) fnKeys.Add(BuildKey(s_fnKeys[i], pressed, "w-11 h-7 text-[10px]"));
            rowsNodes.Add(new Div { Class = "flex items-center justify-center gap-1.5", Children = fnKeys });
        }

        for (int r = 0; r < s_rows.Length; r++)
        {
            var rowKeys = new NodeList(s_rows[r].Length);
            for (int k = 0; k < s_rows[r].Length; k++)
            {
                string legend = s_rows[r][k];
                string widthCls = string.Equals(legend, "⌫", StringComparison.Ordinal) ? "w-14 h-10 text-xs" : "w-10 h-10 text-xs";
                rowKeys.Add(BuildKey(legend, pressed, widthCls));
            }
            rowsNodes.Add(new Div { Class = "flex items-center justify-center gap-1.5", Children = rowKeys });
        }

        string modLegend = Platform == KeycapPlatform.Mac ? "CMD" : "CTRL";
        rowsNodes.Add(new Div
        {
            Class = "flex items-center justify-center gap-1.5",
            Children =
            [
                BuildKey(modLegend, pressed, "w-16 h-10 text-[10px]"),
                BuildKey("SPACE", pressed, "w-44 h-10 text-[10px]"),
                BuildKey("ENTER", pressed, "w-16 h-10 text-[10px]"),
            ],
        });

        var children = new NodeList(3);
        if (ShowsText)
        {
            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-panel border border-border-subtle bg-surface-raised px-3.5 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Keyboard, "size-4 text-accent"),
                            new UIText(string.IsNullOrEmpty(text) ? Placeholder : text)
                            {
                                Class = ArcSpecialParts.Cn("font-mono text-sm tracking-wider", string.IsNullOrEmpty(text) ? "text-muted" : "font-semibold text-foreground"),
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            !string.IsNullOrEmpty(Shortcut)
                                ? new Span("Hint: " + Shortcut) { Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent" }
                                : new Span(),
                            !string.IsNullOrEmpty(lastKey)
                                ? new Span(lastKey) { Class = "rounded-control border border-border bg-surface px-1.5 py-0.5 font-mono text-[10px] text-secondary" }
                                : new Span(),
                        ],
                    },
                ],
            });
        }

        children.Add(new Div
        {
            Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface-muted/50 p-3",
            Children = rowsNodes,
        });

        var root = new Div
        {
            TabIndex = 0,
            OnKeyDown = e =>
            {
                string key = e.Key;
                if (string.Equals(key, "Backspace", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    TriggerKey("⌫");
                }
                else if (string.Equals(key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    TriggerKey("SPACE");
                }
                else if (string.Equals(key, "Enter", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    TriggerKey("ENTER");
                }
                else if (key.Length == 1 && char.IsLetterOrDigit(key[0]))
                {
                    TriggerKey(key.ToUpperInvariant());
                }
            },
            OnKeyUp = _ => _pressedKey.Value = null,
            Children = children,
        };
        root.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(
            root,
            "arc-keycap-keyboard",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring select-none",
            Class,
            Rest);
    }

    private Node BuildKey(string legend, string? pressed, string sizeCls)
    {
        bool isDown = string.Equals(pressed, legend, StringComparison.Ordinal);
        bool isHint = IsShortcutKey(legend);
        var btn = new UIButton
        {
            Key = "key-" + legend,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center justify-center rounded-control border font-mono font-bold transition-transform cursor-pointer",
                sizeCls,
                isDown
                    ? "translate-y-[2px] border-accent bg-accent text-accent-foreground shadow-none"
                    : (isHint
                        ? "border-accent/60 bg-accent-subtle text-accent shadow-[0_3px_0_0_var(--arc-border-strong)] hover:bg-accent hover:text-accent-foreground"
                        : "border-border bg-surface-raised text-foreground shadow-[0_3px_0_0_var(--arc-border-strong)] hover:bg-surface-muted")),
            OnPointerDown = _ => TriggerKey(legend),
            OnPointerUp = _ => _pressedKey.Value = null,
            OnPointerLeave = _ =>
            {
                if (string.Equals(_pressedKey.Peek(), legend, StringComparison.Ordinal)) _pressedKey.Value = null;
            },
            Children = [new UIText(legend)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-keycap-keyboard-key";
        return btn;
    }
}
