using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.GradientMesh;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using GradientMeshControl = AwA.Arc.GradientMesh.GradientMesh;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="GradientMeshControl"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// Mirrors <c>Preview.axaml</c> and <c>BackgroundMode.axaml</c> / <c>.axaml.cs</c> from official <c>TKCode.Arc.Gallery</c>,
/// plus curated presets, interactive handle editing, and live CSS/PNG export.
/// </summary>
public static partial class GradientMeshDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("gradient-mesh", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Drag color points directly on the canvas to sculpt the linear-light blend, double-click empty space to add a point, scroll over a handle to adjust its spread, or use the floating frosted-glass inspector to pick swatches, tune film grain, toggle 20-second Lissajous drift, randomize schemes, or export CSS and a 2400px PNG.",
                _ => new Div
                {
                    Class = "w-full max-w-[780px]",
                    Children =
                    [
                        new GradientMeshControl
                        {
                            Label = "Interactive gradient mesh",
                        },
                    ],
                },
                """
                using AwA.Arc.GradientMesh;

                new GradientMesh
                {
                    Label = "Interactive gradient mesh",
                    BaseColor = Color.Parse("#F8EFE4"),
                    Grain = 0.3,
                    IsAnimated = true,
                    Speed = 1.0,
                    MaxPoints = 8,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Background mode",
                "Mode=\"Background\" fills its container edge-to-edge with no handles, border, or inspector, ignores pointer input, hides from assistive technology, and morphs points smoothly in OKLab when you switch palettes.",
                _ => new BackgroundModeDemo(),
                """
                using AwA.Arc.GradientMesh;

                new Div
                {
                    Class = "relative w-full max-w-[780px] min-h-[360px] overflow-hidden rounded-panel border border-border shadow-resting",
                    Children =
                    [
                        new GradientMesh
                        {
                            Mode = GradientMeshMode.Background,
                            BaseColor = baseColor,
                            Points = points,
                            Grain = 0.26,
                            IsAnimated = true,
                            Speed = 0.7,
                            Class = "absolute inset-0 w-full h-full",
                        },
                        heroOverlay,
                    ],
                };
                """),
            new ComponentDemoSection(
                "Curated presets & live export",
                "Explore all eight official curated color schemes (Warm Editorial, Aurora, Sunset, Ocean, Velvet, Botanical Silk, Kyoto Dawn, Cobalt Atelier) with OKLab slot morphing, interactive handle sculpting, and live CSS & 24-bit RGB PNG export inspection.",
                toasts => new PresetsAndExportDemo { Toasts = toasts },
                """
                var aurora = GradientMeshDefaults.FindPreset("aurora")!;
                mesh.ApplyPreset(aurora);

                string css = mesh.ExportCss();
                byte[] png = mesh.ExportPngBytes(width: 2400, height: 1600);
                """),
        ],
        [
            new("Mode", "GradientMeshMode", "Editor", "Interactive Editor with draggable handles & floating glass inspector, or edge-to-edge Background mode."),
            new("Points", "IReadOnlyList<GradientMeshPoint>?", "5 default points", "Ordered bottom-to-top color lobes (Ink, Iris, Vermillion, Apricot, Rose) blended in linear light."),
            new("BaseColor", "Color", "#F8EFE4", "Base background color painted behind all radial lobes."),
            new("Palette", "IReadOnlyList<GradientMeshSwatch>?", "9 default swatches", "Named color swatches offered in the inspector bar (Vermillion through Cream)."),
            new("Grain", "double", "0.3", "Deterministic triangular-PDF film grain intensity from 0 (none) to 1 (strongest)."),
            new("IsAnimated / IsPaused / Speed", "bool / bool / double", "true / false / 1.0", "Controls the seamless 20-second Lissajous drift loop (automatically disabled under Reduced/Off motion)."),
            new("MaxPoints", "int", "8", "Maximum number of points allowed in the mesh, clamped between 2 and 8."),
            new("SelectedPointIndex", "int?", "0", "Selected point index (0..N-1) or -1 to target BaseColor."),
            new("AccentColor", "Color?", "Theme Accent", "Color used for the selection ring on active point handles and swatches."),
            new("Hint / Label", "string / string", "Default hint / \"Gradient mesh\"", "Canvas onboarding hint pill (dismisses on first edit) and accessible group name."),
            new("OnChanged / OnExported", "Delegates", "null", "Notified with an immutable GradientMeshValue snapshot on edits or CSS/PNG payloads on export."),
        ],
        Guidance: "Use GradientMesh for creative theme studios, hero banners, and state-reactive ambient surfaces. Keep Points between 3 and 6 well-separated lobes so linear-light blends stay luminous, and adapt Background palettes to light and dark modes for legible foreground copy.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "GradientMesh",
        [
            new PlaygroundKnob("Mode", PlaygroundKnobKind.Choice, "Editor", Group: "Layout", Choices: [new("Editor", "Editor"), new("Background", "Background")]),
            new PlaygroundKnob("Preset", PlaygroundKnobKind.Choice, "editorial", Group: "Palette", Choices:
            [
                new("editorial", "Warm Editorial"),
                new("aurora", "Aurora"),
                new("sunset", "Sunset"),
                new("ocean", "Ocean"),
                new("velvet", "Velvet"),
                new("botanical", "Botanical Silk"),
            ]),
            new PlaygroundKnob("Grain", PlaygroundKnobKind.Number, 0.30d, Group: "Appearance", Min: 0.0, Max: 1.0, Step: 0.05),
            new PlaygroundKnob("IsAnimated", PlaygroundKnobKind.Switch, true, Group: "Motion"),
            new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0d, Group: "Motion", Min: 0.0, Max: 3.0, Step: 0.25),
            new PlaygroundKnob("ShowHint", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Editor" : "Editor";
            string presetId = knobs.TryGetValue("Preset", out var pv) ? Convert.ToString(pv, CultureInfo.InvariantCulture) ?? "editorial" : "editorial";
            double grain = knobs.TryGetValue("Grain", out var gv) ? Convert.ToDouble(gv, CultureInfo.InvariantCulture) : 0.30;
            bool animated = !knobs.TryGetValue("IsAnimated", out var av) || Convert.ToBoolean(av, CultureInfo.InvariantCulture);
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            bool showHint = !knobs.TryGetValue("ShowHint", out var hv) || Convert.ToBoolean(hv, CultureInfo.InvariantCulture);

            var preset = GradientMeshDefaults.FindPreset(presetId) ?? GradientMeshDefaults.Presets[0];
            var mode = string.Equals(modeStr, "Background", StringComparison.Ordinal) ? GradientMeshMode.Background : GradientMeshMode.Editor;

            if (mode == GradientMeshMode.Background)
            {
                return new Div
                {
                    Class = "relative w-full max-w-[780px] overflow-hidden rounded-panel border border-border shadow-resting",
                    Style = "height: 360px;",
                    Children =
                    [
                        new GradientMeshControl
                        {
                            Mode = GradientMeshMode.Background,
                            BaseColor = preset.BaseColor,
                            Points = preset.ClonePoints(),
                            Grain = grain,
                            IsAnimated = animated,
                            Speed = speed,
                            Class = "w-full h-full",
                        },
                    ],
                };
            }

            return new Div
            {
                Class = "w-full max-w-[780px]",
                Children =
                [
                    new GradientMeshControl
                    {
                        Mode = GradientMeshMode.Editor,
                        BaseColor = preset.BaseColor,
                        Points = preset.ClonePoints(),
                        Grain = grain,
                        IsAnimated = animated,
                        Speed = speed,
                        Hint = showHint ? GradientMeshDefaults.DefaultHint : string.Empty,
                    },
                ],
            };
        },
        knobs =>
        {
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Editor" : "Editor";
            double grain = knobs.TryGetValue("Grain", out var gv) ? Convert.ToDouble(gv, CultureInfo.InvariantCulture) : 0.30;
            bool animated = !knobs.TryGetValue("IsAnimated", out var av) || Convert.ToBoolean(av, CultureInfo.InvariantCulture);
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"@using AwA.Arc.GradientMesh\n\n<GradientMesh Mode=\"GradientMeshMode.{modeStr}\" Grain=\"{grain:0.##}\" IsAnimated=\"{(animated ? "true" : "false")}\" Speed=\"{speed:0.##}\" />");
        },
        knobs =>
        {
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Editor" : "Editor";
            double grain = knobs.TryGetValue("Grain", out var gv) ? Convert.ToDouble(gv, CultureInfo.InvariantCulture) : 0.30;
            bool animated = !knobs.TryGetValue("IsAnimated", out var av) || Convert.ToBoolean(av, CultureInfo.InvariantCulture);
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"new GradientMesh\n{{\n    Mode = GradientMeshMode.{modeStr},\n    Grain = {grain:0.##},\n    IsAnimated = {(animated ? "true" : "false")},\n    Speed = {speed:0.##},\n}};");
        });

    /// <summary>
    /// Faithful 1:1 recreation of official ArcGallery <c>Demos/Galleries/GradientMesh/BackgroundMode.axaml</c> &amp; <c>.axaml.cs</c>.
    /// </summary>
    public sealed partial class BackgroundModeDemo : Component
    {
        private readonly State<int> _moodIndex = new(0);

        public int InitialMood { get; set; }
        private bool _appliedInitial;

        protected override Node Build()
        {
            if (!_appliedInitial)
            {
                _appliedInitial = true;
                if (InitialMood != 0) _moodIndex.Value = InitialMood;
            }
            int mood = _moodIndex.Value;
            bool dark = ArcThemeManager.Tokens.IsDark;
            var (baseColor, grain, points) = CreateMood(mood, dark);

            var badge = new Div
            {
                Class = "inline-flex items-center rounded-pill border border-border bg-surface-raised px-3 py-1 shadow-resting",
                Style = "opacity: 0.92;",
                Children =
                [
                    new UIText("Background mode") { Class = "text-xs font-medium text-secondary" },
                ],
            };

            var buttons = new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = mood == 0 ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _moodIndex.Value = 0,
                        Children = [new UIText("Warm dawn")],
                    },
                    new ArcButton
                    {
                        Variant = mood == 1 ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _moodIndex.Value = 1,
                        Children = [new UIText("Aurora drift")],
                    },
                    new ArcButton
                    {
                        Variant = mood == 2 ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _moodIndex.Value = 2,
                        Children = [new UIText("Botanical mist")],
                    },
                ],
            };

            var overlay = new Div
            {
                Class = "relative z-10 flex w-full max-w-[560px] flex-col items-center justify-center gap-4 text-center",
                Style = "padding: 36px 28px;",
                Children =
                [
                    badge,
                    new UIText("Atmosphere that moves with your layout.")
                    {
                        Class = "font-medium text-foreground",
                        Style = "font-size: 30px; line-height: 1.18; letter-spacing: -0.02em;",
                    },
                    new UIText("GradientMesh drops its handles, border, and inspector in Background mode, ignores pointer input, and smoothly blends live palette updates behind ordinary controls.")
                    {
                        Class = "text-sm text-secondary leading-relaxed",
                    },
                    buttons,
                ],
            };

            return new Div
            {
                Class = "relative flex w-full max-w-[780px] items-center justify-center overflow-hidden rounded-panel border border-border shadow-resting",
                Style = "min-height: 360px;",
                Children =
                [
                    new Div
                    {
                        Class = "pointer-events-none absolute inset-0",
                        Children =
                        [
                            new GradientMeshControl
                            {
                                Mode = GradientMeshMode.Background,
                                BaseColor = baseColor,
                                Points = points,
                                Grain = grain,
                                IsAnimated = true,
                                Speed = 0.7,
                                Class = "w-full h-full",
                            },
                        ],
                    },
                    overlay,
                ],
            };
        }

        public static (Color BaseColor, double Grain, IReadOnlyList<GradientMeshPoint> Points) CreateMood(int index, bool dark)
        {
            if (dark)
            {
                if (index == 1)
                {
                    return (
                        Color.Parse("#0B1026"),
                        0.28,
                        [
                            new GradientMeshPoint(Color.Parse("#1D4ED8"), 0.14, 0.20, 0.72, "Cobalt"),
                            new GradientMeshPoint(Color.Parse("#0F766E"), 0.86, 0.18, 0.66, "Teal"),
                            new GradientMeshPoint(Color.Parse("#6D28D9"), 0.82, 0.84, 0.62, "Violet"),
                            new GradientMeshPoint(Color.Parse("#0369A1"), 0.18, 0.84, 0.62, "Ocean"),
                        ]);
                }
                if (index == 2)
                {
                    return (
                        Color.Parse("#0B1C1A"),
                        0.24,
                        [
                            new GradientMeshPoint(Color.Parse("#047857"), 0.16, 0.22, 0.70, "Emerald"),
                            new GradientMeshPoint(Color.Parse("#0F766E"), 0.86, 0.20, 0.64, "Pine"),
                            new GradientMeshPoint(Color.Parse("#1E3A8A"), 0.82, 0.84, 0.60, "Indigo"),
                            new GradientMeshPoint(Color.Parse("#166534"), 0.18, 0.82, 0.62, "Moss"),
                        ]);
                }
                return (
                    Color.Parse("#1A1124"),
                    0.30,
                    [
                        new GradientMeshPoint(Color.Parse("#6D28D9"), 0.14, 0.18, 0.68, "Plum"),
                        new GradientMeshPoint(Color.Parse("#C2410C"), 0.86, 0.22, 0.60, "Ember"),
                        new GradientMeshPoint(Color.Parse("#BE185D"), 0.82, 0.86, 0.58, "Rose"),
                        new GradientMeshPoint(Color.Parse("#3730A3"), 0.16, 0.84, 0.62, "Indigo"),
                    ]);
            }

            if (index == 1)
            {
                return (
                    Color.Parse("#EFF5FC"),
                    0.22,
                    [
                        new GradientMeshPoint(Color.Parse("#8CD3FF"), 0.14, 0.20, 0.64, "Sky"),
                        new GradientMeshPoint(Color.Parse("#A8B2FF"), 0.86, 0.18, 0.60, "Iris"),
                        new GradientMeshPoint(Color.Parse("#86E6C6"), 0.82, 0.84, 0.58, "Mint"),
                        new GradientMeshPoint(Color.Parse("#CBB2FF"), 0.18, 0.84, 0.56, "Lilac"),
                    ]);
            }
            if (index == 2)
            {
                return (
                    Color.Parse("#F2F8F4"),
                    0.20,
                    [
                        new GradientMeshPoint(Color.Parse("#8CE0B8"), 0.16, 0.22, 0.64, "Sage"),
                        new GradientMeshPoint(Color.Parse("#7AD9D0"), 0.86, 0.20, 0.58, "Seafoam"),
                        new GradientMeshPoint(Color.Parse("#F7CE8B"), 0.82, 0.84, 0.56, "Sand"),
                        new GradientMeshPoint(Color.Parse("#9EC5E8"), 0.18, 0.82, 0.58, "Mist"),
                    ]);
            }
            return (
                Color.Parse("#FAF3E8"),
                0.24,
                [
                    new GradientMeshPoint(Color.Parse("#FFB978"), 0.14, 0.18, 0.62, "Apricot"),
                    new GradientMeshPoint(Color.Parse("#F7A1C4"), 0.86, 0.22, 0.58, "Rose"),
                    new GradientMeshPoint(Color.Parse("#FF8E6E"), 0.82, 0.86, 0.56, "Coral"),
                    new GradientMeshPoint(Color.Parse("#B4BCFF"), 0.16, 0.84, 0.58, "Periwinkle"),
                ]);
        }
    }

    private sealed partial class PresetsAndExportDemo : Component
    {
        private readonly State<string> _presetId = new("aurora");
        private readonly State<string> _lastExport = new(string.Empty);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string activeId = _presetId.Value;
            var preset = GradientMeshDefaults.FindPreset(activeId) ?? GradientMeshDefaults.Presets[0];

            var presetStrip = new Div { Class = "flex flex-wrap items-center gap-1.5" };
            for (int i = 0; i < GradientMeshDefaults.Presets.Count; i++)
            {
                var p = GradientMeshDefaults.Presets[i];
                bool active = string.Equals(p.Id, preset.Id, StringComparison.Ordinal);
                presetStrip.Children.Add(new ArcButton
                {
                    Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _presetId.Value = p.Id,
                    Children = [new UIText(p.Name)],
                });
            }

            var mesh = new GradientMeshControl
            {
                Mode = GradientMeshMode.Editor,
                BaseColor = preset.BaseColor,
                Points = preset.ClonePoints(),
                Grain = preset.Grain,
                IsAnimated = true,
                Hint = string.Empty,
                OnExported = (fmt, css, png) =>
                {
                    string summary = fmt == GradientMeshExportFormat.Css
                        ? $"Exported CSS ({css?.Length ?? 0:N0} chars)"
                        : $"Encoded 24-bit RGB PNG ({png?.Length ?? 0:N0} bytes)";
                    _lastExport.Value = summary;
                    Toasts?.Show("GradientMesh export", summary, ToastTone.Success, 2000);
                },
            };

            var children = new NodeList { presetStrip, mesh };
            if (!string.IsNullOrEmpty(_lastExport.Value))
            {
                children.Add(new UIText(_lastExport.Value) { Class = "font-mono text-xs text-secondary" });
            }

            return new Div
            {
                Class = "flex w-full max-w-[780px] flex-col gap-3",
                Children = children,
            };
        }
    }
}
