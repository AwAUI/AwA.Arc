using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AiCommandPalette"/>,
/// overriding <c>"ai-command-palette"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AiCommandPaletteDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-command-palette", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "AiCommandPalette",
            new SpecialDemoItem(
                "AiCommandPalette",
                "1:1 Arc dual-mode Search & Ask AI command palette: ranked fuzzy/word-prefix search with match highlights, gliding active highlight bar & mode pill, fixed-height crossfading views, OKLCH thinking shimmer, numbered source chips with bidirectional [n] citation lighting, word-paced streaming answers, and animated follow-up actions.",
                static () => new AiCommandPalette
                {
                    Simulation = AiCommandPaletteSimulation.CreateDefault(),
                    AutoPlay = true,
                }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AiCommandPalette",
            [
                new PlaygroundKnob(
                    "DefaultMode",
                    PlaygroundKnobKind.Choice,
                    "Search",
                    Group: "Mode",
                    Choices:
                    [
                        new("Search", "Search"),
                        new("Ask", "Ask AI"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("IsElevated", PlaygroundKnobKind.Switch, false, Group: "Surface"),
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
            (values, _) =>
            {
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var mode = string.Equals(modeStr, "Ask", StringComparison.OrdinalIgnoreCase)
                    ? AiCommandPaletteMode.Ask
                    : AiCommandPaletteMode.Search;

                return new AiCommandPalette
                {
                    Key = FormattableString.Invariant($"acp-pg-{mode}-{autoPlay}-{elevated}-{motion}"),
                    Simulation = AiCommandPaletteSimulation.CreateDefault(),
                    DefaultMode = mode,
                    AutoPlay = autoPlay,
                    IsElevated = elevated,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AiCommandPalette");
                sb.AppendLine("    Simulation=\"AiCommandPaletteSimulation.CreateDefault()\"");
                if (modeStr != "Search") sb.AppendLine($"    DefaultMode=\"AiCommandPaletteMode.{modeStr}\"");
                if (autoPlay) sb.AppendLine("    AutoPlay=\"true\"");
                if (elevated) sb.AppendLine("    IsElevated=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AiCommandPalette");
                sb.AppendLine("{");
                sb.AppendLine("    Simulation = AiCommandPaletteSimulation.CreateDefault(),");
                if (modeStr != "Search") sb.AppendLine($"    DefaultMode = AiCommandPaletteMode.{modeStr},");
                if (autoPlay) sb.AppendLine("    AutoPlay = true,");
                if (elevated) sb.AppendLine("    IsElevated = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Search & Ask AI command palette",
                    "Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with strictly 0 per-frame DOM rebuilds: ranked fuzzy/word-prefix search with match highlights, 130 ms gliding active row highlight, 160 ms gliding Search / Ask AI mode pill, fixed 392 px crossfading results stage, 1.4 s OKLCH thinking shimmer, numbered source chips with bidirectional [n] citation lighting, word-paced streaming (140 ms per-batch fades), Copy → Check & Regenerate controls, and animated follow-up actions.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new AiCommandPalette
                                    {
                                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                                        AutoPlay = true,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                        AutoPlay = true,
                        OnItemInvoked = item => Console.WriteLine($"Invoked: {item.Label}"),
                        OnActionCompletedDetail = (act, res) => Console.WriteLine($"{act.Label} -> {res}"),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Ask AI mode with suggested questions",
                    "Starting directly in Ask AI mode displays curated workspace questions. Press Enter or click any suggestion to stream a cited answer with interactive [n] citations and one-click follow-up actions.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new AiCommandPalette
                                    {
                                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                                        DefaultMode = AiCommandPaletteMode.Ask,
                                        AutoPlay = false,
                                        IsElevated = true,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                        DefaultMode = AiCommandPaletteMode.Ask,
                        IsElevated = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact width & Reduced motion",
                    "Below 540 px the footer automatically hides the ↑ ↓ Navigate hint to keep keyboard hints legible. Under Reduced motion, streaming reveals in large 24-word steps without per-chunk fades.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[460px]",
                                Children =
                                [
                                    new AiCommandPalette
                                    {
                                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                                        ResultsHeight = 320f,
                                        MotionLevelOverride = ArcMotionLevel.Reduced,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                        ResultsHeight = 320f,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Items", "IReadOnlyList<AiCommandPaletteItem>?", "null", "Searchable command & navigation items; falls back to Simulation or default items."),
                new ApiPropSpec("SuggestedQuestions", "IReadOnlyList<string>?", "null", "Questions shown when Ask AI is open and empty."),
                new ApiPropSpec("DefaultMode", "AiCommandPaletteMode", "Search", "Initial palette mode (Search or Ask)."),
                new ApiPropSpec("Responder", "Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer?>>?", "null", "Async streaming responder with SetSources/Append and follow-up actions."),
                new ApiPropSpec("Simulation", "AiCommandPaletteSimulation?", "null", "Deterministic simulated workspace for demos, prototypes, and tests."),
                new ApiPropSpec("AutoPlay", "bool?", "null", "Plays a looping walkthrough under Full motion until first user input."),
                new ApiPropSpec("ResultsHeight", "float", "392", "Fixed results viewport height in px; never resizes while typing or streaming."),
                new ApiPropSpec("IsElevated", "bool", "false", "Applies floating elevation shadow for dialog/popover presentation."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("OnModeChanged", "Action<AiCommandPaletteMode>?", "null", "Raised when switching between Search and Ask AI."),
                new ApiPropSpec("OnItemInvoked", "Action<AiCommandPaletteItem>?", "null", "Raised when a command row is activated."),
                new ApiPropSpec("OnActionCompleted", "Action<AiCommandPaletteAction>?", "null", "Raised when a suggested follow-up action completes."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
