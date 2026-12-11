using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="CubeMascot"/> recreating the full official
/// <c>TKCode.Arc.CubeMascot</c> showcase: live status transitions with 420ms pose blending,
/// self-playing loop, all five expressive states, size &amp; compact (&lt;56px) geometry scale,
/// OKLab custom palettes, localized labels &amp; live announcements, reduced/off motion, and interactive Playground.
/// </summary>
public static partial class CubeMascotDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("cube-mascot", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-mascots",
            "CubeMascot",
            new SpecialDemoItem(
                "CubeMascot",
                "Orthographic 3D isometric cube companion with OKLab face shading, quarter-turn thinking, writing lines, done sparkle, and pointer gaze.",
                static () => new CubeMascotInteractiveHero()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "CubeMascot",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "SelfPlay",
                    Group: "Behavior",
                    Choices:
                    [
                        new("SelfPlay", "Self-play"),
                        new("Idle", "Idle"),
                        new("Thinking", "Thinking"),
                        new("Writing", "Writing"),
                        new("Done", "Done"),
                        new("Error", "Error"),
                    ]),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 96, Group: "Geometry", Min: 24, Max: 160, Step: 8, IsInteger: true),
                new PlaygroundKnob("ShowsGround", PlaygroundKnobKind.Switch, true, Group: "Geometry"),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
                new PlaygroundKnob("EnablePointerInteraction", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob(
                    "Palette",
                    PlaygroundKnobKind.Choice,
                    "Theme",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Theme", "Theme Accent"),
                        new("Cobalt", "Cobalt (#4F6BFF)"),
                        new("Emerald", "Emerald (#10B981)"),
                        new("Coral", "Coral (#F97316)"),
                        new("Violet", "Violet (#8B5CF6)"),
                    ]),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Accessibility",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                string statusStr = KnobString(values, "Status", "SelfPlay");
                int size = KnobInt(values, "Size", 96);
                bool showsGround = KnobBool(values, "ShowsGround", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                bool pointer = KnobBool(values, "EnablePointerInteraction", true);
                string palette = KnobString(values, "Palette", "Theme");
                string motion = KnobString(values, "Motion", "Full");

                return new Div
                {
                    Class = "flex flex-col items-center gap-3 py-2",
                    Children =
                    [
                        new CubeMascot
                        {
                            Status = ParseStatus(statusStr),
                            Size = size,
                            ShowsGround = showsGround,
                            IsPaused = isPaused,
                            EnablePointerInteraction = pointer,
                            BodyColor = ParsePaletteColor(palette),
                            FaceColor = palette == "Theme" ? null : Color.White,
                            SparkleColor = ParsePaletteColor(palette),
                            MotionLevelOverride = ParseMotion(motion),
                        },
                        new UIText(size < 56 ? $"{size}px compact mode (no mouth, shadow, or lines)" : $"{size}px full 3D mode — hover to gaze, click to tap")
                        {
                            Class = "text-xs text-muted",
                        },
                    ],
                };
            },
            values =>
            {
                string statusStr = KnobString(values, "Status", "SelfPlay");
                int size = KnobInt(values, "Size", 96);
                bool showsGround = KnobBool(values, "ShowsGround", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                string statusAttr = statusStr == "SelfPlay" ? "" : $" Status=\"CubeMascotStatus.{statusStr}\"";
                return $"<CubeMascot{statusAttr} Size=\"{size}\" ShowsGround=\"{(showsGround ? "true" : "false")}\" IsPaused=\"{(isPaused ? "true" : "false")}\" />";
            },
            values =>
            {
                string statusStr = KnobString(values, "Status", "SelfPlay");
                int size = KnobInt(values, "Size", 96);
                bool showsGround = KnobBool(values, "ShowsGround", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                string palette = KnobString(values, "Palette", "Theme");

                string statusLine = statusStr == "SelfPlay" ? "    // Status unset → loops through all 5 states" : $"    Status = CubeMascotStatus.{statusStr},";
                string colorLine = palette == "Theme" ? "" : $"\n    BodyColor = Color.FromHex(\"{PaletteHex(palette)}\"),\n    FaceColor = Color.White,";
                return $$"""
                    using AwA.Arc.Special.Ai;

                    new CubeMascot
                    {
                    {{statusLine}}
                        Size = {{size}}f,
                        ShowsGround = {{(showsGround ? "true" : "false")}},
                        IsPaused = {{(isPaused ? "true" : "false")}},{{colorLine}}
                    };
                    """;
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive states & 420ms pose blending",
                    "Switch between Idle, Thinking, Writing, Done, Error, and Self-play to see continuous 420ms cubic-eased pose blends, quarter-turn thinking with arriving faces, writing ground lines, done dip + sparkle, and damped error shake. Hover to guide its gaze or click for a playful tap impulse.",
                    _ => new CubeMascotInteractiveHero(),
                    """
                    using AwA.Arc.Special.Ai;

                    // Leave Status unset for the self-playing showcase loop, or bind to assistant state:
                    new CubeMascot
                    {
                        Status = CubeMascotStatus.Thinking,
                        Size = 112f,
                        AssistantName = "Atlas",
                        Announce = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "All five assistant states",
                    "Every state is computed from real orthographic 3D rotation, convex-hull silhouette clipping, OKLab three-anchor shading (Top, Front, Side), and a face projected through the active side's affine frame.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-7 py-2",
                        Children =
                        [
                            StateCard("Idle", "Float, sway & blink", CubeMascotStatus.Idle),
                            StateCard("Thinking", "Quarter turns", CubeMascotStatus.Thinking),
                            StateCard("Writing", "Nod & printed lines", CubeMascotStatus.Writing),
                            StateCard("Done", "Dip, squint & sparkle", CubeMascotStatus.Done),
                            StateCard("Error", "Shake & worried brows", CubeMascotStatus.Error),
                        ],
                    },
                    """
                    new CubeMascot { Status = CubeMascotStatus.Idle };
                    new CubeMascot { Status = CubeMascotStatus.Thinking };
                    new CubeMascot { Status = CubeMascotStatus.Writing };
                    new CubeMascot { Status = CubeMascotStatus.Done };
                    new CubeMascot { Status = CubeMascotStatus.Error };
                    """),
                new ComponentDemoSection(
                    "Size scale & compact drawing (< 56px)",
                    "From 24px inline beside a chat message up to 144px empty states. Below 56px the compact drawing takes over automatically: a larger cube in the frame, bolder eyes, and no mouth, shadow, or printed lines.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-6 py-2",
                        Children =
                        [
                            SizeCard(24f, "24px compact"),
                            SizeCard(36f, "36px compact"),
                            SizeCard(48f, "48px compact"),
                            SizeCard(56f, "56px full"),
                            SizeCard(96f, "96px default"),
                            SizeCard(136f, "136px hero"),
                        ],
                    },
                    """
                    // Inline compact mascot (< 56px)
                    new CubeMascot { Size = 24f, Status = CubeMascotStatus.Thinking };

                    // Standard 96px mascot with ground shadow and writing lines
                    new CubeMascot { Size = 96f, Status = CubeMascotStatus.Writing };
                    """),
                new ComponentDemoSection(
                    "OKLab custom palettes & reduced motion",
                    "Set BodyColor alone and top/side shading anchors derive automatically in OKLab space. Under Reduced or Off motion every state renders its crisp still pose with zero animation loop.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-7 py-2",
                        Children =
                        [
                            PaletteCard("Cobalt", Color.FromRgba(0x4F, 0x6B, 0xFF, 0xFF), CubeMascotStatus.Idle, ArcMotionLevel.Full),
                            PaletteCard("Emerald", Color.FromRgba(0x10, 0xB9, 0x81, 0xFF), CubeMascotStatus.Done, ArcMotionLevel.Full),
                            PaletteCard("Coral", Color.FromRgba(0xF9, 0x73, 0x16, 0xFF), CubeMascotStatus.Writing, ArcMotionLevel.Full),
                            PaletteCard("Reduced motion", null, CubeMascotStatus.Writing, ArcMotionLevel.Reduced),
                        ],
                    },
                    """
                    new CubeMascot
                    {
                        Status = CubeMascotStatus.Done,
                        BodyColor = Color.FromRgba(0x10, 0xB9, 0x81, 0xFF),
                        FaceColor = Color.White,
                        SparkleColor = Color.FromRgba(0x10, 0xB9, 0x81, 0xFF),
                    };

                    // Reduced motion: still pose with 3 resting writing lines, zero clock loop
                    new CubeMascot
                    {
                        Status = CubeMascotStatus.Writing,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Status", "CubeMascotStatus?", "null (self-play)", "Assistant state (Idle, Thinking, Writing, Done, Error). Null loops through all states."),
                new("Size", "float", "96", "Square width and height in px (24–160+). Below 56px switches to compact mode."),
                new("BodyColor", "Color?", "Theme Accent", "Base cube color; top and shaded side anchors mix automatically in OKLab."),
                new("FaceColor", "Color?", "Theme AccentForeground", "Color of eyes, worried brows, and mouth."),
                new("TopColor / FrontColor / SideColor", "Color?", "null (OKLab mixed)", "Optional explicit shading anchor overrides for top, front, and shaded side faces."),
                new("LineColor / ShadowColor / SparkleColor", "Color?", "Theme tokens", "Color overrides for writing ground lines, contact shadow, and done sparkle."),
                new("ShowsGround", "bool", "true", "Shows the contact shadow and writing lines (56px and up)."),
                new("IsPaused", "bool", "false", "Freezes the current frame and stops the UIClock loop."),
                new("EnablePointerInteraction", "bool", "true", "Enables smooth pointer gaze/tilt tracking and tap dip impulse."),
                new("AssistantName / AccessibleName", "string / string?", "\"Assistant\" / null", "Accessible name and optional full override for screen readers."),
                new("Announce", "bool", "false", "Sets aria-live=\"polite\" so status transitions announce to assistive tech."),
                new("Labels", "CubeMascotLabels?", "English defaults", "Localizable status words and LabelFormat (\"{0}, {1}\")."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null (theme)", "Optional per-instance motion override (Full, Reduced, Off)."),
                new("StatusChanged / OnStatusChanged", "event / Action", "null", "Raised when the self-playing loop moves to the next state."),
            ],
            Guidance: "Use Size = 24–40 for compact inline presence beside assistant replies, and Size = 88–128 with ShowsGround = true for dedicated empty or thinking states. Enable Announce on at most one status-carrying mascot per view.");
    }

    private static Node StateCard(string title, string subtitle, CubeMascotStatus status) => new Div
    {
        Class = "flex flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface/60 px-4 py-3",
        Children =
        [
            new CubeMascot { Status = status, Size = 88f },
            new UIText(title) { Class = "text-xs font-medium text-foreground" },
            new UIText(subtitle) { Class = "text-[11px] text-muted" },
        ],
    };

    private static Node SizeCard(float size, string label) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            new CubeMascot { Status = CubeMascotStatus.Writing, Size = size },
            new UIText(label) { Class = "text-[11px] text-muted" },
        ],
    };

    private static Node PaletteCard(string label, Color? body, CubeMascotStatus status, ArcMotionLevel motion) => new Div
    {
        Class = "flex flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface/60 px-4 py-3",
        Children =
        [
            new CubeMascot
            {
                Status = status,
                Size = 84f,
                BodyColor = body,
                FaceColor = body.HasValue ? Color.White : null,
                SparkleColor = body,
                MotionLevelOverride = motion,
            },
            new UIText(label) { Class = "text-xs font-medium text-foreground" },
        ],
    };

    private static CubeMascotStatus? ParseStatus(string name) => name switch
    {
        "Idle" => CubeMascotStatus.Idle,
        "Thinking" => CubeMascotStatus.Thinking,
        "Writing" => CubeMascotStatus.Writing,
        "Done" => CubeMascotStatus.Done,
        "Error" => CubeMascotStatus.Error,
        _ => null,
    };

    private static Color? ParsePaletteColor(string name) => name switch
    {
        "Cobalt" => Color.FromRgba(0x4F, 0x6B, 0xFF, 0xFF),
        "Emerald" => Color.FromRgba(0x10, 0xB9, 0x81, 0xFF),
        "Coral" => Color.FromRgba(0xF9, 0x73, 0x16, 0xFF),
        "Violet" => Color.FromRgba(0x8B, 0x5C, 0xF6, 0xFF),
        _ => null,
    };

    private static string PaletteHex(string name) => name switch
    {
        "Cobalt" => "#4F6BFF",
        "Emerald" => "#10B981",
        "Coral" => "#F97316",
        "Violet" => "#8B5CF6",
        _ => "#4F6BFF",
    };

    private static ArcMotionLevel ParseMotion(string name) => name switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    /// <summary>Interactive hero card allowing smooth 420ms status switching, self-play observation, and tap impulses.</summary>
    private sealed partial class CubeMascotInteractiveHero : Component
    {
        private readonly State<CubeMascotStatus?> _requested = new((CubeMascotStatus?)null);
        private readonly State<CubeMascotStatus> _observed = new(CubeMascotStatus.Idle);
        private readonly State<bool> _paused = new(false);

        protected override Node Build()
        {
            var requested = _requested.Value;
            var shown = requested ?? _observed.Value;
            bool paused = _paused.Value;

            return new Div
            {
                Class = "flex flex-col items-center gap-4 py-2",
                Children =
                [
                    new CubeMascot
                    {
                        Status = requested,
                        Size = 116f,
                        IsPaused = paused,
                        AssistantName = "Atlas",
                        Announce = true,
                        OnStatusChanged = next => _observed.Value = next,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-1.5",
                        Children =
                        [
                            StatusPill("Self-play", null, requested is null),
                            StatusPill("Idle", CubeMascotStatus.Idle, requested == CubeMascotStatus.Idle),
                            StatusPill("Thinking", CubeMascotStatus.Thinking, requested == CubeMascotStatus.Thinking),
                            StatusPill("Writing", CubeMascotStatus.Writing, requested == CubeMascotStatus.Writing),
                            StatusPill("Done", CubeMascotStatus.Done, requested == CubeMascotStatus.Done),
                            StatusPill("Error", CubeMascotStatus.Error, requested == CubeMascotStatus.Error),
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = paused ? ButtonVariant.Primary : ButtonVariant.Ghost,
                                OnClick = _ => _paused.Value = !_paused.Peek(),
                                Children = [new UIText(paused ? "Resume" : "Pause")],
                            },
                        ],
                    },
                    new UIText($"Active state: {shown} · Hover to steer gaze · Click cube for impulse")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
        }

        private Node StatusPill(string label, CubeMascotStatus? target, bool selected) => new ArcButton
        {
            Size = ControlSize.Small,
            Variant = selected ? ButtonVariant.Primary : ButtonVariant.Secondary,
            OnClick = _ =>
            {
                _requested.Value = target;
                if (target.HasValue)
                {
                    _observed.Value = target.Value;
                }
            },
            Children = [new UIText(label)],
        };
    }
}
