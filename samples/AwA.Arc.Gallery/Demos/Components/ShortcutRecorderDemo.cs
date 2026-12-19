using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="ShortcutRecorder"/>, overriding <c>"shortcut-recorder"</c>
/// with an interactive Playground (macOS / Windows-Linux platform keycaps, live held-modifier preview,
/// pulsing recording indicator, reserved &amp; binding conflict resolution with refusal shake, Reset-to-default,
/// and Full/Reduced/Off motion compliance) plus a live multi-binding keymap studio.
/// </summary>
public static partial class ShortcutRecorderDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("shortcut-recorder", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "ShortcutRecorder",
            [
                new PlaygroundKnob(
                    "Platform",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "Conventions",
                    Choices:
                    [
                        new("Auto", "Auto"),
                        new("Mac", "macOS (⌘ ⇧ ⌥ ⌃)"),
                        new("Other", "Windows / Linux (Ctrl+Shift)"),
                    ]),
                new PlaygroundKnob("RequireModifier", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("WarnReserved", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, toasts) => new PlaygroundHost
            {
                Platform = ParsePlatform(KnobString(values, "Platform", "Auto")),
                RequireModifier = KnobBool(values, "RequireModifier", true),
                WarnReserved = KnobBool(values, "WarnReserved", true),
                Disabled = KnobBool(values, "Disabled", false),
                Motion = ParseMotion(KnobString(values, "Motion", "Full")),
                Toasts = toasts,
            },
            values =>
            {
                string platform = KnobString(values, "Platform", "Auto");
                bool reqMod = KnobBool(values, "RequireModifier", true);
                bool warnRes = KnobBool(values, "WarnReserved", true);
                bool disabled = KnobBool(values, "Disabled", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<ShortcutRecorder Label=\"Command palette\" DefaultShortcut=\"mod+k\" ResetShortcut=\"mod+k\"");
                if (!string.Equals(platform, "Auto", StringComparison.Ordinal)) sb.Append($" Platform=\"ShortcutPlatform.{platform}\"");
                if (!reqMod) sb.Append(" IsModifierRequired=\"false\"");
                if (!warnRes) sb.Append(" IsReservedWarningEnabled=\"false\"");
                if (disabled) sb.Append(" Disabled=\"true\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string platform = KnobString(values, "Platform", "Auto");
                bool reqMod = KnobBool(values, "RequireModifier", true);
                bool warnRes = KnobBool(values, "WarnReserved", true);
                bool disabled = KnobBool(values, "Disabled", false);

                var sb = new StringBuilder();
                sb.AppendLine("new ShortcutRecorder");
                sb.AppendLine("{");
                sb.AppendLine("    Label = \"Command palette\",");
                sb.AppendLine("    DefaultShortcut = \"mod+k\",");
                sb.AppendLine("    ResetShortcut = \"mod+k\",");
                if (!string.Equals(platform, "Auto", StringComparison.Ordinal)) sb.AppendLine($"    Platform = ShortcutPlatform.{platform},");
                if (!reqMod) sb.AppendLine("    IsModifierRequired = false,");
                if (!warnRes) sb.AppendLine("    IsReservedWarningEnabled = false,");
                if (disabled) sb.AppendLine("    Disabled = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive ShortcutRecorder",
                    "Click the pill or press Enter/Space to record. Held modifiers light up live as keycaps, Esc cancels, Backspace/Delete clears, bare keys trigger a refusal shake when a modifier is required, and conflicts with existing bindings or browser/system shortcuts (⌘W, ⌘C, Ctrl+S) prompt with Use anyway / Cancel — driven with 0 per-frame DOM rebuilds.",
                    toasts => new PlaygroundHost { Toasts = toasts },
                    """
                    new ShortcutRecorder
                    {
                        Label = "Command palette",
                        DefaultShortcut = "mod+k",
                        ResetShortcut = "mod+k",
                        Bindings = [new ShortcutBinding("mod+s", "Save"), new ShortcutBinding("mod+p", "Quick open")],
                        Description = "Press Enter or click to record a new shortcut.",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    <ShortcutRecorder Label="Command palette" DefaultShortcut="mod+k" ResetShortcut="mod+k" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Keybindings settings studio",
                    "Multiple coordinated shortcuts sharing a live bindings table. Reassigning one action to another action's shortcut prompts to confirm and automatically unbinds the replaced action via OnValueChanged.Replaced.",
                    toasts => new KeymapStudioHost { Toasts = toasts },
                    """
                    new ShortcutRecorder
                    {
                        Label = "Global search",
                        Value = _search.Value,
                        ResetValue = ShortcutFormatter.Parse("mod+shift+f", platform),
                        Bindings = otherBindings,
                        OnValueChanged = change => HandleChange(change),
                    };
                    """),
                new ComponentDemoSection(
                    "Platform keycap conventions",
                    "Compare macOS glyph keycaps (⌃ ⌥ ⇧ ⌘ ↩ ⌫ ⇥) against Windows/Linux text keycaps (Ctrl+Alt+Shift+Win+Enter) side by side.",
                    _ => new PlatformComparisonHost(),
                    """
                    new ShortcutRecorder { Label = "macOS", Platform = ShortcutPlatform.Mac, DefaultShortcut = "ctrl+alt+shift+cmd+enter" };
                    new ShortcutRecorder { Label = "Windows / Linux", Platform = ShortcutPlatform.Other, DefaultShortcut = "ctrl+alt+shift+enter" };
                    """),
            ],
            [
                new("Value", "KeyGesture?", "null", "Controlled typed shortcut gesture."),
                new("DefaultValue", "KeyGesture?", "null", "Initial typed gesture when uncontrolled."),
                new("Shortcut", "string?", "null", "Backward-compatible controlled shortcut string (e.g. \"Cmd+K\")."),
                new("DefaultShortcut", "string", "\"\"", "Initial shortcut string when uncontrolled."),
                new("ResetValue / ResetShortcut", "KeyGesture? / string?", "null", "Target restored by the Reset button when current value differs."),
                new("Bindings", "IReadOnlyList<ShortcutBinding>?", "null", "Shortcuts already in use; recording one prompts Use anyway / Cancel."),
                new("IsReservedWarningEnabled", "bool", "true", "Warns on browser/system reserved shortcuts (mod+W, mod+C, mod+V, etc.)."),
                new("IsModifierRequired", "bool", "true", "Requires ⌘, Ctrl, or ⌥/Alt (function keys F1–F24 always allowed)."),
                new("Platform", "ShortcutPlatform?", "null", "Overrides keycap conventions (Mac vs Other); null auto-detects."),
                new("OnValueChanged", "Action<ShortcutRecorderValueChange>?", "null", "Rich change event including OldValue, NewValue, and Replaced binding."),
                new("MotionLevel", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
            ]);
    }

    private static ShortcutPlatform? ParsePlatform(string value) => value switch
    {
        "Mac" => ShortcutPlatform.Mac,
        "Other" => ShortcutPlatform.Other,
        _ => null,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private sealed partial class PlaygroundHost : Component
    {
        private readonly State<string> _lastLog = new("Ready — click the recorder or press Enter.");
        private readonly State<string> _formatted = new("");
        private readonly State<string> _spoken = new("");

        public new ShortcutPlatform? Platform { get; set; }
        public bool RequireModifier { get; set; } = true;
        public bool WarnReserved { get; set; } = true;
        public bool Disabled { get; set; }
        public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var effectivePlatform = Platform ?? ShortcutFormatter.CurrentPlatform;
            var bindings = new ShortcutBinding[]
            {
                new("mod+s", "Save", effectivePlatform),
                new("mod+p", "Quick open", effectivePlatform),
                new("mod+shift+f", "Find in files", effectivePlatform),
            };

            return new Div
            {
                Class = "flex w-full max-w-md flex-col gap-3",
                Children =
                [
                    new ShortcutRecorder
                    {
                        Label = "Command palette",
                        Description = "Existing bindings: Save (mod+S), Quick open (mod+P), Find (mod+Shift+F).",
                        DefaultShortcut = "mod+k",
                        ResetShortcut = "mod+k",
                        Platform = Platform,
                        IsModifierRequired = RequireModifier,
                        IsReservedWarningEnabled = WarnReserved,
                        Disabled = Disabled,
                        MotionLevel = Motion,
                        Bindings = bindings,
                        OnValueChanged = change =>
                        {
                            var p = Platform ?? ShortcutFormatter.CurrentPlatform;
                            if (change.NewValue is { } g)
                            {
                                var (text, spoken) = ShortcutFormatter.Format(g, p);
                                _formatted.Value = text;
                                _spoken.Value = spoken;
                                string msg = change.Replaced is { } rep
                                    ? $"Set to {text} (replaced {rep.Label})"
                                    : $"Set to {text}";
                                _lastLog.Value = msg;
                                Toasts?.Show("Shortcut updated", msg, ToastTone.Success, 1600);
                            }
                            else
                            {
                                _formatted.Value = "(none)";
                                _spoken.Value = "None";
                                _lastLog.Value = "Cleared shortcut";
                            }
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 rounded-control border border-border bg-surface-muted/40 px-3 py-2 text-xs text-secondary",
                        Children =
                        [
                            new UIText(_lastLog.Value) { Class = "font-medium text-foreground" },
                            new UIText(string.IsNullOrEmpty(_spoken.Value) ? "Spoken: Command K / Ctrl K" : $"Spoken: {_spoken.Value}")
                            {
                                Class = "text-muted",
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class KeymapStudioHost : Component
    {
        private readonly State<KeyGesture?> _palette = new((KeyGesture?)ShortcutFormatter.Parse("mod+k", ShortcutFormatter.CurrentPlatform));
        private readonly State<KeyGesture?> _search = new((KeyGesture?)ShortcutFormatter.Parse("mod+shift+f", ShortcutFormatter.CurrentPlatform));
        private readonly State<KeyGesture?> _sidebar = new((KeyGesture?)ShortcutFormatter.Parse("mod+b", ShortcutFormatter.CurrentPlatform));

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var p = ShortcutFormatter.CurrentPlatform;
            var entries = new (string Id, string Label, State<KeyGesture?> State, string DefaultExpr)[]
            {
                ("palette", "Command palette", _palette, "mod+k"),
                ("search", "Global search", _search, "mod+shift+f"),
                ("sidebar", "Toggle sidebar", _sidebar, "mod+b"),
            };

            var rows = new NodeList();
            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var others = new List<ShortcutBinding>(entries.Length - 1);
                for (int j = 0; j < entries.Length; j++)
                {
                    if (j == i) continue;
                    if (entries[j].State.Value is { } otherGesture)
                    {
                        others.Add(new ShortcutBinding(otherGesture, entries[j].Label));
                    }
                }

                var currentEntry = entry;
                rows.Add(new ShortcutRecorder
                {
                    Key = "km-" + currentEntry.Id,
                    Label = currentEntry.Label,
                    Value = currentEntry.State.Value,
                    ResetValue = ShortcutFormatter.Parse(currentEntry.DefaultExpr, p),
                    Bindings = others,
                    ValueChanged = g => currentEntry.State.Value = g,
                    OnValueChanged = change =>
                    {
                        if (change.Replaced is { } rep)
                        {
                            for (int k = 0; k < entries.Length; k++)
                            {
                                if (string.Equals(entries[k].Label, rep.Label, StringComparison.Ordinal))
                                {
                                    entries[k].State.Value = null;
                                    Toasts?.Show("Reassigned", $"Unbound {rep.Label}", ToastTone.Info, 1600);
                                }
                            }
                        }
                    },
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-md flex-col gap-3",
                Children = rows,
            };
        }
    }

    private sealed partial class PlatformComparisonHost : Component
    {
        protected override Node Build()
            => new Div
            {
                Class = "grid w-full max-w-2xl grid-cols-1 gap-4 sm:grid-cols-2",
                Children =
                [
                    new ShortcutRecorder
                    {
                        Label = "macOS keycaps",
                        Platform = ShortcutPlatform.Mac,
                        DefaultShortcut = "ctrl+alt+shift+cmd+enter",
                        ResetShortcut = "ctrl+alt+shift+cmd+enter",
                        Description = "Displays ⌃ ⌥ ⇧ ⌘ ↩ symbols.",
                    },
                    new ShortcutRecorder
                    {
                        Label = "Windows / Linux keycaps",
                        Platform = ShortcutPlatform.Other,
                        DefaultShortcut = "ctrl+alt+shift+enter",
                        ResetShortcut = "ctrl+alt+shift+enter",
                        Description = "Displays Ctrl Alt Shift Enter labels.",
                    },
                ],
            };
    }
}
