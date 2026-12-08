using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc styled keycap badge (&lt;kbd&gt;) for displaying keyboard shortcuts.</summary>
public sealed partial class Kbd : Component
{
    private const string BaseClass =
        "pointer-events-none inline-flex h-5 min-w-5 items-center justify-center rounded-[6px] " +
        "border border-border bg-surface-muted px-1.5 font-mono text-[11px] font-medium text-secondary shadow-resting select-none";

    public string? Text { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new KbdElement();
        if (!string.IsNullOrEmpty(Text))
        {
            node.Children.Add(Text);
        }
        if (Children is not null)
        {
            node.Children.AddRange(Children);
        }
        return ArcParts.Style(node, "arc-kbd", BaseClass, Class, Rest);
    }

    private sealed class KbdElement : ElementNode
    {
        protected override Element CreateElement() => new Element("kbd");
    }
}

/// <summary>Interactive keyboard shortcut recorder that captures key combinations and renders them as Arc keycaps.</summary>
public sealed partial class ShortcutRecorder : Component
{
    private readonly ControllableState<string> _shortcut = new(StringComparer.Ordinal);
    private readonly State<bool> _recording = new(false);
    private readonly Ref<Element> _hostRef = new();

    public string? Shortcut { get; set; }
    public string DefaultShortcut { get; set; } = "";
    public Action<string>? ShortcutChanged { get; set; }
    public string? Placeholder { get; set; } = "Click to record shortcut";
    public bool Disabled { get; set; }
    public string? Class { get; set; }

    protected override Node Build()
    {
        string current = _shortcut.Sync(Shortcut is not null, Shortcut ?? "", DefaultShortcut, ShortcutChanged);
        bool recording = _recording.Value && !Disabled;

        var content = new Div { Class = "flex min-w-0 flex-1 items-center gap-1.5" };
        if (recording)
        {
            content.Children.Add(new Div { Class = "size-2 shrink-0 rounded-pill bg-danger animate-pulse" });
            content.Children.Add(new UIText("Press keys...") { Class = "truncate text-sm font-medium text-foreground" });
        }
        else if (!string.IsNullOrEmpty(current))
        {
            string[] keys = current.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int i = 0; i < keys.Length; i++)
            {
                content.Children.Add(new Kbd { Text = keys[i] });
            }
        }
        else
        {
            content.Children.Add(ArcParts.Glyph(ArcIcons.Keyboard, "size-4 shrink-0 text-muted pointer-events-none"));
            content.Children.Add(new UIText(Placeholder ?? "") { Class = "truncate text-sm text-muted" });
        }

        var host = new Div
        {
            Ref = _hostRef,
            Role = Role.Button,
            TabIndex = Disabled ? -1 : 0,
            Class = ArcParts.Cn(
                "inline-flex h-[var(--arc-control-md)] w-full min-w-0 items-center justify-between gap-2 rounded-control border px-3.5 shadow-resting " +
                "transition-[border-color,background-color,box-shadow] outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                recording
                    ? "border-accent bg-accent-subtle/40 ring-2 ring-focus-ring"
                    : "border-border bg-surface hover:border-border-strong",
                Disabled ? "pointer-events-none opacity-50" : null,
                Class),
            OnClick = _ =>
            {
                if (Disabled) return;
                _recording.Value = !_recording.Peek();
                _hostRef.Current?.Focus();
            },
            OnBlur = _ =>
            {
                if (_recording.Peek()) _recording.Value = false;
            },
            OnKeyDown = e => HandleKeyDown(e),
            Children = [content],
        };
        host.Attributes["data-slot"] = "arc-shortcut-recorder";
        host.Attributes["data-recording"] = recording ? "true" : "false";
        if (Disabled) host.Attributes["data-disabled"] = "true";

        if (!recording && !string.IsNullOrEmpty(current) && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear shortcut",
                e =>
                {
                    e.StopPropagation();
                    _shortcut.Set("");
                },
                "size-6 -mr-1 rounded-pill",
                Disabled);
            clearBtn.Attributes["data-slot"] = "arc-shortcut-clear";
            host.Children.Add(clearBtn);
        }

        return host;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (Disabled) return;

        if (!_recording.Peek())
        {
            if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) ||
                string.Equals(e.Key, " ", StringComparison.Ordinal))
            {
                e.PreventDefault();
                _recording.Value = true;
            }
            return;
        }

        e.PreventDefault();
        e.StopPropagation();

        if (e.Modifiers == KeyModifiers.None)
        {
            if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
            {
                _recording.Value = false;
                return;
            }
            if (string.Equals(e.Key, "Backspace", StringComparison.Ordinal) ||
                string.Equals(e.Key, "Delete", StringComparison.Ordinal))
            {
                _shortcut.Set("");
                _recording.Value = false;
                return;
            }
        }

        if (IsModifierOnly(e.Key))
        {
            return;
        }

        string formatted = FormatShortcut(e);
        if (formatted.Length > 0)
        {
            _shortcut.Set(formatted);
            _recording.Value = false;
        }
    }

    private static bool IsModifierOnly(string key) => key switch
    {
        "Control" or "Shift" or "Alt" or "Meta" or "AltGraph" or "OS" or "Super" or "CapsLock" or "" => true,
        _ => false,
    };

    private static string FormatShortcut(KeyEvent e)
    {
        var parts = new List<string>(4);
        if ((e.Modifiers & KeyModifiers.Meta) != 0) parts.Add("Cmd");
        if ((e.Modifiers & KeyModifiers.Control) != 0) parts.Add("Ctrl");
        if ((e.Modifiers & KeyModifiers.Alt) != 0) parts.Add("Alt");
        if ((e.Modifiers & KeyModifiers.Shift) != 0) parts.Add("Shift");

        string keyName = NormalizeKeyName(e.Key);
        if (keyName.Length == 0) return "";
        parts.Add(keyName);
        return string.Join('+', parts);
    }

    private static string NormalizeKeyName(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (string.Equals(key, " ", StringComparison.Ordinal)) return "Space";
        if (key.Length == 1) return new string(char.ToUpperInvariant(key[0]), 1);
        return key;
    }
}
