using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="TextReveal"/>, overriding <c>"text-reveal"</c>
/// with an interactive word/character Playground, side-by-side granularity comparison,
/// H1/H2/H3/Paragraph typography &amp; blur hierarchy, and CJK balanced wrapping + manual trigger.
/// </summary>
public static partial class TextRevealDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("text-reveal", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "TextReveal",
            [
                new PlaygroundKnob(
                    "Level",
                    PlaygroundKnobKind.Choice,
                    "H2",
                    Group: "Typography",
                    Choices:
                    [
                        new("H1", "H1"),
                        new("H2", "H2"),
                        new("H3", "H3"),
                        new("Paragraph", "Paragraph"),
                    ]),
                new PlaygroundKnob(
                    "RevealBy",
                    PlaygroundKnobKind.Choice,
                    "Word",
                    Group: "Motion",
                    Choices:
                    [
                        new("Word", "Word"),
                        new("Character", "Character"),
                    ]),
                new PlaygroundKnob("StaggerMs", PlaygroundKnobKind.Number, 40, Group: "Timing", Min: 12, Max: 120, Step: 4, IsInteger: true),
                new PlaygroundKnob("DelayMs", PlaygroundKnobKind.Number, 0, Group: "Timing", Min: 0, Max: 500, Step: 50, IsInteger: true),
                new PlaygroundKnob("BlurRadius", PlaygroundKnobKind.Number, 8, Group: "Visual", Min: 0, Max: 12, Step: 1, IsInteger: true),
                new PlaygroundKnob("MaxWidthInChars", PlaygroundKnobKind.Number, 24, Group: "Layout", Min: 0, Max: 48, Step: 4, IsInteger: true),
                new PlaygroundKnob("BalanceLines", PlaygroundKnobKind.Switch, true, Group: "Layout"),
                new PlaygroundKnob(
                    "Text",
                    PlaygroundKnobKind.Text,
                    "Interfaces that feel considered from the first frame",
                    Group: "Content",
                    Presets:
                    [
                        "Interfaces that feel considered from the first frame",
                        "One quiet line\nTwo balanced beats",
                        "交给 Arc，让文字在每一帧都恰如其分。",
                        "A paragraph reveals with a softer blur, word after word, and the whole stagger stays under half a second.",
                    ]),
            ],
            (values, _) => new InteractiveRevealPlaygroundDemo
            {
                Text = KnobString(values, "Text", "Interfaces that feel considered from the first frame"),
                Level = ParseLevel(KnobString(values, "Level", "H2")),
                RevealBy = ParseUnit(KnobString(values, "RevealBy", "Word")),
                StaggerMs = KnobInt(values, "StaggerMs", 40),
                DelayMs = KnobInt(values, "DelayMs", 0),
                BlurRadius = KnobInt(values, "BlurRadius", 8),
                MaxWidthInChars = KnobInt(values, "MaxWidthInChars", 24),
                BalanceLines = KnobBool(values, "BalanceLines", true),
            },
            values =>
            {
                string text = KnobString(values, "Text", "Interfaces that feel considered from the first frame");
                string level = KnobString(values, "Level", "H2");
                string revealBy = KnobString(values, "RevealBy", "Word");
                int staggerMs = KnobInt(values, "StaggerMs", 40);
                int delayMs = KnobInt(values, "DelayMs", 0);
                int blur = KnobInt(values, "BlurRadius", 8);
                int maxCh = KnobInt(values, "MaxWidthInChars", 24);
                bool balance = KnobBool(values, "BalanceLines", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append($"<TextReveal Text=\"{EscapeAttr(text)}\"");
                if (!string.Equals(level, "H2", StringComparison.Ordinal)) sb.Append($" Level=\"TextLevel.{level}\"");
                if (!string.Equals(revealBy, "Word", StringComparison.Ordinal)) sb.Append($" RevealBy=\"TextRevealUnit.{revealBy}\"");
                if (staggerMs != 40) sb.Append(CultureInfo.InvariantCulture, $" StaggerMs=\"{staggerMs}\"");
                if (delayMs > 0) sb.Append(CultureInfo.InvariantCulture, $" DelayMs=\"{delayMs}\"");
                if (blur != 8) sb.Append(CultureInfo.InvariantCulture, $" BlurRadius=\"{blur}\"");
                if (maxCh != 24) sb.Append(CultureInfo.InvariantCulture, $" MaxWidthInChars=\"{maxCh}\"");
                if (!balance) sb.Append(" BalanceLines=\"false\"");
                sb.AppendLine(" ReplayKey=\"@_replay.Value\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                string text = KnobString(values, "Text", "Interfaces that feel considered from the first frame");
                string level = KnobString(values, "Level", "H2");
                string revealBy = KnobString(values, "RevealBy", "Word");
                int staggerMs = KnobInt(values, "StaggerMs", 40);
                int delayMs = KnobInt(values, "DelayMs", 0);
                int blur = KnobInt(values, "BlurRadius", 8);
                int maxCh = KnobInt(values, "MaxWidthInChars", 24);
                bool balance = KnobBool(values, "BalanceLines", true);

                var sb = new StringBuilder();
                sb.AppendLine("new TextReveal");
                sb.AppendLine("{");
                sb.AppendLine($"    Text = \"{EscapeCSharp(text)}\",");
                if (!string.Equals(level, "H2", StringComparison.Ordinal)) sb.AppendLine($"    Level = TextLevel.{level},");
                if (!string.Equals(revealBy, "Word", StringComparison.Ordinal)) sb.AppendLine($"    RevealBy = TextRevealUnit.{revealBy},");
                if (staggerMs != 40) sb.AppendLine(CultureInfo.InvariantCulture, $"    StaggerMs = {staggerMs},");
                if (delayMs > 0) sb.AppendLine(CultureInfo.InvariantCulture, $"    DelayMs = {delayMs},");
                if (blur != 8) sb.AppendLine(CultureInfo.InvariantCulture, $"    BlurRadius = {blur},");
                if (maxCh != 24) sb.AppendLine(CultureInfo.InvariantCulture, $"    MaxWidthInChars = {maxCh},");
                if (!balance) sb.AppendLine("    BalanceLines = false,");
                sb.AppendLine("    ReplayKey = replayCount,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Feathered blur-rise headline reveal",
                    "Each word rises 0.62em out of a feathered bottom clip mask while sharpening from 8px Gaussian blur and fading in on cubic-bezier tracks (760ms rise · 440ms fade · 580ms focus). Rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.",
                    _ => new InteractiveRevealPlaygroundDemo(),
                    """
                    new TextReveal
                    {
                        Text = "Interfaces that feel considered from the first frame",
                        Level = TextLevel.H2,
                        MaxWidthInChars = 24,
                        ReplayKey = replayCount,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextReveal Text="Interfaces that feel considered from the first frame"
                                Level="TextLevel.H2"
                                MaxWidthInChars="24"
                                ReplayKey="@_replay.Value" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Word-by-word vs. character-by-character",
                    "Switch between TKCode.Arc's default word stagger (40ms capped under 480ms) and kerning-accurate character stagger (16ms).",
                    _ => new RevealGranularityComparisonDemo(),
                    """
                    new TextReveal { Text = "Crafted down to every subpixel", RevealBy = TextRevealUnit.Word };
                    new TextReveal { Text = "Crafted down to every subpixel", RevealBy = TextRevealUnit.Character };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextReveal Text="Crafted down to every subpixel" RevealBy="TextRevealUnit.Word" />
                    <TextReveal Text="Crafted down to every subpixel" RevealBy="TextRevealUnit.Character" />
                    """),
                new ComponentDemoSection(
                    "Typography levels & CJK balanced wrapping",
                    "Headings (H1–H3) use tight display tracking, 1.1 leading, and 8px blur; Paragraph switches to body type, 1.4 leading, and a softer 4px blur. CJK runs break per character while keeping punctuation glued cleanly.",
                    _ => new RevealHierarchyAndTriggerDemo(),
                    """
                    new TextReveal { Text = "A quieter way to ship", Level = TextLevel.H3 };
                    new TextReveal { Text = "交给 Arc，让文字在每一帧都恰如其分。", Level = TextLevel.Paragraph, MaxWidthInChars = 24 };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextReveal Text="A quieter way to ship" Level="TextLevel.H3" />
                    <TextReveal Text="交给 Arc，让文字在每一帧都恰如其分。" Level="TextLevel.Paragraph" />
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Headline or paragraph text; use \\n for deliberate line breaks."),
                new("Level", "TextLevel", "H2", "Heading level (H1–H3 set role='heading' & aria-level 1–3, 8px blur, 1.1 leading; Paragraph uses 4px blur, 1.4 leading)."),
                new("RevealBy", "TextRevealUnit", "Word", "Stagger granularity: Word (default, 40ms) or Character (16ms, kerning-preserved)."),
                new("StaggerMs", "int", "40", "Per-word stagger in milliseconds (automatically capped under 480ms when CapTotalStagger is true)."),
                new("CharStaggerMs", "int?", "null", "Optional explicit per-character stagger in milliseconds when RevealBy is Character."),
                new("DelayMs", "int", "0", "Initial wait in milliseconds before the first unit rises."),
                new("Delay", "TimeSpan?", "null", "Optional TimeSpan initial delay overriding DelayMs (1:1 TKCode.Arc)."),
                new("MaxWidthInChars", "double", "24", "Line length limit in '0' glyph widths (0 disables the limit)."),
                new("BalanceLines", "bool", "true", "Balances wrapped line widths evenly (CSS text-wrap: balance) with CJK punctuation rules."),
                new("BlurRadius", "double?", "null", "Starting Gaussian blur radius in px (defaults to 8px for headings, 4px for Paragraph)."),
                new("RiseDurationMs", "int", "760", "Vertical 0.62em rise duration in milliseconds on Enter cubic-bezier."),
                new("FadeDurationMs", "int", "440", "Opacity fade-in duration in milliseconds on Standard cubic-bezier."),
                new("FocusDurationMs", "int", "580", "Blur-to-crisp sharpen duration in milliseconds on Enter cubic-bezier."),
                new("IsTriggered", "bool", "true", "When false, waits hidden with clock stopped until set true or Trigger() is called."),
                new("ReplayKey", "int", "0", "Changing this key restarts the staggered entrance from frame 0."),
            ],
            Guidance: "Reserve TextReveal for hero headlines and onboarding leads that enter once. Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.");
    }

    private static TextLevel ParseLevel(string value) => value switch
    {
        "H1" => TextLevel.H1,
        "H3" => TextLevel.H3,
        "Paragraph" => TextLevel.Paragraph,
        _ => TextLevel.H2,
    };

    private static TextRevealUnit ParseUnit(string value) =>
        string.Equals(value, "Character", StringComparison.OrdinalIgnoreCase)
            ? TextRevealUnit.Character
            : TextRevealUnit.Word;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback)
    {
        if (!values.TryGetValue(key, out var raw) || raw is null) return fallback;
        return raw switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)Math.Round(f),
            _ => fallback,
        };
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static string EscapeAttr(string value) => value.Replace("\"", "&quot;", StringComparison.Ordinal);

    private static string EscapeCSharp(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
}

internal sealed partial class InteractiveRevealPlaygroundDemo : Component
{
    private readonly State<int> _replay = new(0);

    public string Text { get; set; } = "Interfaces that feel considered from the first frame";
    public TextLevel Level { get; set; } = TextLevel.H2;
    public TextRevealUnit RevealBy { get; set; } = TextRevealUnit.Word;
    public int StaggerMs { get; set; } = 40;
    public int DelayMs { get; set; }
    public int BlurRadius { get; set; } = 8;
    public int MaxWidthInChars { get; set; } = 24;
    public bool BalanceLines { get; set; } = true;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-start gap-5 w-full max-w-[560px]",
            Children =
            [
                new TextReveal
                {
                    Text = Text,
                    Level = Level,
                    RevealBy = RevealBy,
                    StaggerMs = StaggerMs,
                    DelayMs = DelayMs,
                    BlurRadius = BlurRadius,
                    MaxWidthInChars = MaxWidthInChars,
                    BalanceLines = BalanceLines,
                    ReplayKey = _replay.Value,
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _replay.Update(v => v + 1),
                            Children = ["Replay entrance"],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class RevealGranularityComparisonDemo : Component
{
    private readonly State<int> _replay = new(0);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col gap-5 w-full max-w-[560px]",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface p-4",
                    Children =
                    [
                        new UIText("Word-by-word (40ms stagger, 480ms cap)") { Class = "text-[11px] font-medium text-muted" },
                        new TextReveal
                        {
                            Text = "Crafted down to every subpixel",
                            Level = TextLevel.H3,
                            RevealBy = TextRevealUnit.Word,
                            ReplayKey = _replay.Value,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface p-4",
                    Children =
                    [
                        new UIText("Character-by-character (16ms stagger, kerning-preserved)") { Class = "text-[11px] font-medium text-muted" },
                        new TextReveal
                        {
                            Text = "Crafted down to every subpixel",
                            Level = TextLevel.H3,
                            RevealBy = TextRevealUnit.Character,
                            ReplayKey = _replay.Value,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _replay.Update(v => v + 1),
                            Children = ["Replay both"],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class RevealHierarchyAndTriggerDemo : Component
{
    private readonly State<int> _replay = new(0);
    private readonly State<bool> _triggered = new(true);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-start gap-4 w-full max-w-[560px]",
            Children =
            [
                new TextReveal
                {
                    Text = "A quieter way to ship",
                    Level = TextLevel.H3,
                    IsTriggered = _triggered.Value,
                    ReplayKey = _replay.Value,
                },
                new TextReveal
                {
                    Text = "交给 Arc，让文字在每一帧都恰如其分。",
                    Level = TextLevel.Paragraph,
                    DelayMs = 140,
                    IsTriggered = _triggered.Value,
                    ReplayKey = _replay.Value,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2 pt-1",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _triggered.Value = true;
                                _replay.Update(v => v + 1);
                            },
                            Children = ["Replay sequence"],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _triggered.Update(t => !t),
                            Children = [_triggered.Value ? "Arm hidden (IsTriggered = false)" : "Trigger reveal"],
                        },
                    ],
                },
            ],
        };
    }
}
