using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RadialMenu"/>, replicating every official demo section
/// (Preview, Sector 180° arc, Marking menu with gesture trail, Custom swatch content, and Commands &amp; MVVM)
/// alongside a live interactive Playground and full API reference table.
/// </summary>
public static partial class RadialMenuDemo
{
    private static readonly RadialMenuItem[] s_canvasTools =
    [
        new("select", "Select", ArcIcons.Move),
        new("pen", "Pen", ArcIcons.Pencil),
        new("text", "Text", ArcIcons.Type),
        new("shape", "Shape", ArcIcons.Square),
        new("image", "Image", ArcIcons.Image),
        new("comment", "Comment", ArcIcons.MessageSquare),
        new("duplicate", "Duplicate", ArcIcons.Copy),
        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
    ];

    private static readonly RadialMenuItem[] s_sectorItems =
    [
        new("photo", "Photo", ArcIcons.Image),
        new("camera", "Camera", ArcIcons.Camera),
        new("file", "File", ArcIcons.File),
        new("link", "Link", ArcIcons.Link),
        new("note", "Note", ArcIcons.SquarePen),
    ];

    private static readonly RadialMenuItem[] s_markingItems =
    [
        new("copy", "Copy", ArcIcons.Copy),
        new("redo", "Redo", ArcIcons.Redo2),
        new("paste", "Paste", ArcIcons.ClipboardPaste),
        new("undo", "Undo", ArcIcons.Undo2),
    ];

    private static readonly RadialMenuItem[] s_swatchItems =
    [
        new("coral", "Coral", SwatchColor: Color.FromRgb(0xF2, 0x66, 0x5A)),
        new("amber", "Amber", SwatchColor: Color.FromRgb(0xF5, 0xA5, 0x24)),
        new("lime", "Lime", SwatchColor: Color.FromRgb(0x7C, 0xC2, 0x3D)),
        new("teal", "Teal", SwatchColor: Color.FromRgb(0x14, 0xA3, 0x9A)),
        new("sky", "Sky", SwatchColor: Color.FromRgb(0x2E, 0x9B, 0xEA)),
        new("indigo", "Indigo", SwatchColor: Color.FromRgb(0x5B, 0x5B, 0xD6)),
        new("violet", "Violet", SwatchColor: Color.FromRgb(0x9A, 0x55, 0xE0)),
        new("rose", "Rose", SwatchColor: Color.FromRgb(0xE5, 0x48, 0x7D)),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("radial-menu", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Canvas tools",
                "Commands arranged in a 360° ring around a central dead-zone hub. Hover or press sectors, drag from the hub as a marking gesture, or use Arrow keys, type-ahead letters, Enter, and Escape.",
                _ => new PreviewDemo(),
                """
                new RadialMenu
                {
                    Label = "Canvas tools",
                    CenterLabel = "Tools",
                    Items =
                    [
                        new("select", "Select", ArcIcons.Move),
                        new("pen", "Pen", ArcIcons.Pencil),
                        new("text", "Text", ArcIcons.Type),
                        new("shape", "Shape", ArcIcons.Square),
                        new("image", "Image", ArcIcons.Image),
                        new("comment", "Comment", ArcIcons.MessageSquare),
                        new("duplicate", "Duplicate", ArcIcons.Copy),
                        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
                    ],
                    OnItemSelected = item => status = $"Tool: {item.Label}",
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Sector layout",
                "Set StartAngle = -90 and SweepAngle = 180 for a half-ring sector above a bottom action button. The plate becomes a rounded annular band with a drop shadow plus a small centre disc.",
                _ => new SectorDemo(),
                """
                new RadialMenu
                {
                    Label = "Add to note",
                    CenterLabel = "Add",
                    StartAngle = -90,
                    SweepAngle = 180,
                    Items =
                    [
                        new("photo", "Photo", ArcIcons.Image),
                        new("camera", "Camera", ArcIcons.Camera),
                        new("file", "File", ArcIcons.File),
                        new("link", "Link", ArcIcons.Link),
                        new("note", "Note", ArcIcons.SquarePen),
                    ],
                    OnItemSelected = item => status = $"Added: {item.Label}",
                };
                """),
            new ComponentDemoSection(
                "Marking menus",
                "Right-press or press and hold anywhere on the board, flick toward a compass direction (up Copy, right Redo, down Paste, left Undo) and let go. Direction chooses even past the ring; returning to the centre cancels.",
                _ => new MarkingMenuDemo(),
                """
                new RadialMenuTriggerZone
                {
                    Label = "Edit",
                    Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
                    DrawGestureTrail = true,
                    Items =
                    [
                        new("copy", "Copy", ArcIcons.Copy),
                        new("redo", "Redo", ArcIcons.Redo2),
                        new("paste", "Paste", ArcIcons.ClipboardPaste),
                        new("undo", "Undo", ArcIcons.Undo2),
                    ],
                    OnItemSelected = item => status = $"{item.Label} ({++count} so far)",
                };
                """),
            new ComponentDemoSection(
                "Custom item content",
                "Use SwatchColor with IsItemLabelVisible = false to display color swatches inside each sector while the centre hub announces the highlighted swatch name.",
                _ => new CustomTemplateDemo(),
                """
                new RadialMenu
                {
                    Label = "Highlight color",
                    IsItemLabelVisible = false,
                    SelectedId = selectedId,
                    Items = swatches,
                    OnItemSelected = item => selected = item,
                };
                """),
            new ComponentDemoSection(
                "Commands and dynamic tools",
                "Dynamically add or remove tools while the ring re-divides its sectors automatically, or lock the canvas to disable the Delete command sector.",
                _ => new MvvmDemo(),
                """
                new RadialMenu
                {
                    Label = "Tools",
                    CenterLabel = currentTool,
                    Items = dynamicTools, // Delete sets Disabled: isLocked
                    OnItemSelected = item => ActivateAndRemember(item),
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<RadialMenuItem>", "[]", "Command slices with Id, Label, Icon, Disabled, Danger, OnInvoke, SwatchColor, and Visible."),
            new("InnerRadius", "double", "44", "Radius of the centre dead zone and label area in logical px."),
            new("OuterRadius / Radius", "double / float", "124", "Outer radius of the sector band in logical px (default ring diameter is 260 px including plate)."),
            new("StartAngle", "double", "0", "Where items start in degrees clockwise from 12 o'clock (centred on first item in full circle, leading edge in sector)."),
            new("SweepAngle", "double", "360", "Angular arc shared by items in degrees: 360 for a full circle, less for a sector."),
            new("SectorGap", "double", "4", "Constant-width parallel gap between neighbouring sectors in logical px."),
            new("PlatePadding", "double", "6", "Distance the raised plate extends past the sector band."),
            new("Open / IsOpen", "bool?", "null", "Controlled open state (omit for uncontrolled mode with DefaultOpen)."),
            new("DefaultOpen", "bool", "true", "Initial uncontrolled open state."),
            new("CloseOnSelect", "bool", "false", "Automatically closes the ring after choosing a slice."),
            new("SelectedId", "string?", "null", "Controlled or initial selected/highlighted item ID."),
            new("CenterLabel", "string", "\"Menu\"", "Fallback text shown in the centre while no item is highlighted."),
            new("IsItemLabelVisible", "bool", "true", "Shows each sector's text label below its icon; disable for icon-only or swatch rings."),
            new("IsCenterLabelVisible", "bool", "true", "Shows the highlighted item's full label in the centre dead zone."),
            new("ShowCollapsedHub", "bool", "true", "Displays a compact toggle hub disc when an inline menu is closed."),
            new("ShowGestureTrail", "bool", "false", "Renders an accent trail during press-drag-release marking gestures."),
            new("OnItemSelected", "Action<RadialMenuItem>?", "null", "Raised when an item is chosen via click, marking gesture, or keyboard."),
            new("OnSelectionChanged", "Action<RadialMenuItem?>?", "null", "Raised whenever the highlighted item changes."),
            new("OpenChanged / OnOpened / OnClosed", "Action<bool>? / Action?", "null", "Lifecycle callbacks for open/close state transitions."),
            new("RadialMenuTriggerZone", "Component", "—", "Floating trigger host with RightPress, 400 ms Hold, Click, edge-avoidance shifting, and gesture trail."),
        ],
        Guidance: "Use RadialMenu for 4 to 8 frequently switched commands (drawing tools, canvas edits, quick insert arcs) where directional muscle memory speeds up selection. Keep item order stable so marking gestures stay predictable, and use Sector layouts (SweepAngle < 360) near screen edges.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RadialMenu",
        [
            new PlaygroundKnob("SweepAngle", PlaygroundKnobKind.Number, 360.0, Group: "Geometry", Min: 90, Max: 360, Step: 30, IsInteger: true),
            new PlaygroundKnob("StartAngle", PlaygroundKnobKind.Number, 0.0, Group: "Geometry", Min: -180, Max: 180, Step: 15, IsInteger: true),
            new PlaygroundKnob("InnerRadius", PlaygroundKnobKind.Number, 44.0, Group: "Geometry", Min: 28, Max: 64, Step: 4, IsInteger: true),
            new PlaygroundKnob("OuterRadius", PlaygroundKnobKind.Number, 124.0, Group: "Geometry", Min: 96, Max: 156, Step: 4, IsInteger: true),
            new PlaygroundKnob("SectorGap", PlaygroundKnobKind.Number, 4.0, Group: "Geometry", Min: 0, Max: 12, Step: 1, IsInteger: true),
            new PlaygroundKnob("IsItemLabelVisible", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("IsCenterLabelVisible", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("CloseOnSelect", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
        ],
        (knobs, _) =>
        {
            double sweep = knobs.TryGetValue("SweepAngle", out var sw) ? Convert.ToDouble(sw, CultureInfo.InvariantCulture) : 360.0;
            double start = knobs.TryGetValue("StartAngle", out var sa) ? Convert.ToDouble(sa, CultureInfo.InvariantCulture) : 0.0;
            double inner = knobs.TryGetValue("InnerRadius", out var ir) ? Convert.ToDouble(ir, CultureInfo.InvariantCulture) : 44.0;
            double outer = knobs.TryGetValue("OuterRadius", out var orv) ? Convert.ToDouble(orv, CultureInfo.InvariantCulture) : 124.0;
            double gap = knobs.TryGetValue("SectorGap", out var sg) ? Convert.ToDouble(sg, CultureInfo.InvariantCulture) : 4.0;
            bool itemLabels = !knobs.TryGetValue("IsItemLabelVisible", out var il) || Convert.ToBoolean(il, CultureInfo.InvariantCulture);
            bool centerLabel = !knobs.TryGetValue("IsCenterLabelVisible", out var cl) || Convert.ToBoolean(cl, CultureInfo.InvariantCulture);
            bool closeOnSelect = knobs.TryGetValue("CloseOnSelect", out var cos) && Convert.ToBoolean(cos, CultureInfo.InvariantCulture);

            return new PreviewDemo
            {
                SweepAngle = sweep,
                StartAngle = start,
                InnerRadius = inner,
                OuterRadius = outer,
                SectorGap = gap,
                IsItemLabelVisible = itemLabels,
                IsCenterLabelVisible = centerLabel,
                CloseOnSelect = closeOnSelect,
            };
        },
        knobs =>
        {
            double sweep = knobs.TryGetValue("SweepAngle", out var sw) ? Convert.ToDouble(sw, CultureInfo.InvariantCulture) : 360.0;
            double start = knobs.TryGetValue("StartAngle", out var sa) ? Convert.ToDouble(sa, CultureInfo.InvariantCulture) : 0.0;
            double inner = knobs.TryGetValue("InnerRadius", out var ir) ? Convert.ToDouble(ir, CultureInfo.InvariantCulture) : 44.0;
            double outer = knobs.TryGetValue("OuterRadius", out var orv) ? Convert.ToDouble(orv, CultureInfo.InvariantCulture) : 124.0;
            double gap = knobs.TryGetValue("SectorGap", out var sg) ? Convert.ToDouble(sg, CultureInfo.InvariantCulture) : 4.0;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RadialMenu InnerRadius=\"{inner:0}\" OuterRadius=\"{outer:0}\" StartAngle=\"{start:0}\" SweepAngle=\"{sweep:0}\" SectorGap=\"{gap:0}\" />");
        },
        knobs =>
        {
            double sweep = knobs.TryGetValue("SweepAngle", out var sw) ? Convert.ToDouble(sw, CultureInfo.InvariantCulture) : 360.0;
            double start = knobs.TryGetValue("StartAngle", out var sa) ? Convert.ToDouble(sa, CultureInfo.InvariantCulture) : 0.0;
            double inner = knobs.TryGetValue("InnerRadius", out var ir) ? Convert.ToDouble(ir, CultureInfo.InvariantCulture) : 44.0;
            double outer = knobs.TryGetValue("OuterRadius", out var orv) ? Convert.ToDouble(orv, CultureInfo.InvariantCulture) : 124.0;
            double gap = knobs.TryGetValue("SectorGap", out var sg) ? Convert.ToDouble(sg, CultureInfo.InvariantCulture) : 4.0;
            bool itemLabels = !knobs.TryGetValue("IsItemLabelVisible", out var il) || Convert.ToBoolean(il, CultureInfo.InvariantCulture);
            bool centerLabel = !knobs.TryGetValue("IsCenterLabelVisible", out var cl) || Convert.ToBoolean(cl, CultureInfo.InvariantCulture);
            bool closeOnSelect = knobs.TryGetValue("CloseOnSelect", out var cos) && Convert.ToBoolean(cos, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new RadialMenu
                {
                    Label = "Canvas tools",
                    CenterLabel = "Tools",
                    InnerRadius = {{inner:0}},
                    OuterRadius = {{outer:0}},
                    StartAngle = {{start:0}},
                    SweepAngle = {{sweep:0}},
                    SectorGap = {{gap:0}},
                    IsItemLabelVisible = {{(itemLabels ? "true" : "false")}},
                    IsCenterLabelVisible = {{(centerLabel ? "true" : "false")}},
                    CloseOnSelect = {{(closeOnSelect ? "true" : "false")}},
                    Items = canvasTools,
                };
                """);
        });

    /// <summary>Official ArcGallery Preview.axaml demo: 8 canvas tools radial ring + live status.</summary>
    public sealed partial class PreviewDemo : Component
    {
        private readonly State<string> _status = new("No tool chosen yet.");
        private readonly State<string?> _selectedId = new((string?)null);

        public double InnerRadius { get; set; } = 44.0;
        public double OuterRadius { get; set; } = 124.0;
        public double StartAngle { get; set; }
        public double SweepAngle { get; set; } = 360.0;
        public double SectorGap { get; set; } = 4.0;
        public bool IsItemLabelVisible { get; set; } = true;
        public bool IsCenterLabelVisible { get; set; } = true;
        public bool CloseOnSelect { get; set; }

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex min-h-[320px] w-full flex-col items-center justify-center rounded-[18px] border border-border bg-surface-muted p-6",
                    Children =
                    [
                        new RadialMenu
                        {
                            Label = "Canvas tools",
                            CenterLabel = "Tools",
                            InnerRadius = InnerRadius,
                            OuterRadius = OuterRadius,
                            StartAngle = StartAngle,
                            SweepAngle = SweepAngle,
                            SectorGap = SectorGap,
                            IsItemLabelVisible = IsItemLabelVisible,
                            IsCenterLabelVisible = IsCenterLabelVisible,
                            CloseOnSelect = CloseOnSelect,
                            SelectedId = _selectedId.Value,
                            Items = s_canvasTools,
                            OnItemSelected = item =>
                            {
                                _selectedId.Value = item.Id;
                                _status.Value = $"Tool: {item.Label}";
                            },
                        },
                    ],
                },
                new UIText(_status.Value)
                {
                    Class = "text-center text-sm text-secondary",
                },
            ],
        };
    }

    /// <summary>Official ArcGallery Sector.axaml demo: 180° upward arc above a primary + button.</summary>
    public sealed partial class SectorDemo : Component
    {
        private readonly State<bool> _open = new(true);
        private readonly State<string> _status = new("Nothing added yet.");

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "relative flex min-h-[280px] w-full flex-col items-center justify-end overflow-visible rounded-[18px] border border-border bg-surface-muted px-6 pb-5 pt-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center justify-center",
                            Children =
                            [
                                new RadialMenu
                                {
                                    Label = "Add to note",
                                    CenterLabel = "Add",
                                    StartAngle = -90,
                                    SweepAngle = 180,
                                    InnerRadius = 44,
                                    OuterRadius = 124,
                                    Open = _open.Value,
                                    ShowCollapsedHub = false,
                                    CloseOnSelect = false,
                                    OpenChanged = next => _open.Value = next,
                                    Items = s_sectorItems,
                                    OnItemSelected = item => _status.Value = $"Added: {item.Label}",
                                },
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            Class = "-mt-10 z-10",
                            OnClick = _ => _open.Value = !_open.Peek(),
                            Children =
                            [
                                new AwAUI.UI.Svg(ArcIcons.Plus) { Class = "size-4 pointer-events-none" },
                                new UIText(_open.Value ? "Hide sector" : "Add to note"),
                            ],
                        },
                    ],
                },
                new UIText(_status.Value)
                {
                    Class = "text-center text-sm text-secondary",
                },
            ],
        };
    }

    /// <summary>Official ArcGallery MarkingMenu.axaml demo: 4-direction compass flick board with live accent gesture trail.</summary>
    public sealed partial class MarkingMenuDemo : Component
    {
        private readonly State<string> _status = new("No command yet.");
        private int _count;

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-3",
            Children =
            [
                new RadialMenuTriggerZone
                {
                    Label = "Edit",
                    CenterLabel = "Edit",
                    Class = "flex h-[300px] w-full items-center justify-center p-8",
                    Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
                    DrawGestureTrail = true,
                    Items = s_markingItems,
                    OnItemSelected = item =>
                    {
                        _count++;
                        _status.Value = string.Create(CultureInfo.InvariantCulture, $"{item.Label} ({_count} so far)");
                    },
                    Children =
                    [
                        new UIText("Right-press (or press and hold 400 ms), flick toward a command and let go: up copies, right redoes, down pastes, left undoes")
                        {
                            Class = "max-w-[440px] text-center text-sm text-secondary pointer-events-none",
                        },
                    ],
                },
                new UIText(_status.Value)
                {
                    Class = "text-center text-sm text-secondary",
                },
            ],
        };
    }

    /// <summary>Official ArcGallery CustomTemplate.axaml demo: 8 color swatches with center label readout.</summary>
    public sealed partial class CustomTemplateDemo : Component
    {
        private readonly State<RadialMenuItem> _selected = new(s_swatchItems[4]); // Sky

        protected override Node Build()
        {
            var current = _selected.Value;
            var swatchColor = current.SwatchColor ?? Color.FromRgb(0x2E, 0x9B, 0xEA);
            string hex = Oklch.ToCssHex(swatchColor);

            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-h-[320px] w-full flex-col items-center justify-center gap-4 rounded-[18px] border border-border bg-surface-muted p-6",
                        Children =
                        [
                            new RadialMenu
                            {
                                Label = "Highlight color",
                                CenterLabel = current.Label,
                                IsItemLabelVisible = false,
                                SelectedId = current.Id,
                                Items = s_swatchItems,
                                OnItemSelected = item => _selected.Value = item,
                            },
                            new Div
                            {
                                Class = "inline-flex items-center gap-2 rounded-pill border border-border bg-surface px-3.5 py-1.5 text-sm font-medium text-foreground",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "size-3.5 rounded-pill",
                                        Style = $"background-color: {hex};",
                                    },
                                    new UIText($"Highlight: {current.Label}"),
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery Mvvm.axaml demo: add/remove tools dynamically and lock canvas to disable Delete.</summary>
    public sealed partial class MvvmDemo : Component
    {
        private static readonly (string Id, string Label, SvgDocument Icon)[] s_extraTools =
        [
            ("comment", "Comment", ArcIcons.MessageSquare),
            ("image", "Image", ArcIcons.Image),
            ("link", "Link", ArcIcons.Link),
            ("eraser", "Eraser", ArcIcons.Eraser),
        ];

        private readonly State<int> _extraCount = new(0);
        private readonly State<bool> _isLocked = new(false);
        private readonly State<string> _currentTool = new("Select");
        private readonly State<string> _recentText = new("No tools used yet.");
        private readonly List<string> _recent = new();

        private IReadOnlyList<RadialMenuItem> BuildToolList(int extra, bool locked)
        {
            var list = new List<RadialMenuItem>(5 + extra)
            {
                new("select", "Select", ArcIcons.Move),
                new("pen", "Pen", ArcIcons.Pencil),
                new("text", "Text", ArcIcons.Type),
                new("shape", "Shape", ArcIcons.Square),
            };
            int clamped = Math.Clamp(extra, 0, s_extraTools.Length);
            for (int i = 0; i < clamped; i++)
            {
                var t = s_extraTools[i];
                list.Add(new RadialMenuItem(t.Id, t.Label, t.Icon));
            }
            list.Add(new RadialMenuItem("delete", "Delete", ArcIcons.Trash2, Disabled: locked, Danger: true));
            return list;
        }

        private void RecordRecent(string name)
        {
            _recent.Remove(name);
            _recent.Insert(0, name);
            if (_recent.Count > 3)
            {
                _recent.RemoveAt(3);
            }
            _recentText.Value = "Recently used: " + string.Join(", ", _recent);
        }

        protected override Node Build()
        {
            int extra = _extraCount.Value;
            bool locked = _isLocked.Value;
            var tools = BuildToolList(extra, locked);

            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-h-[310px] w-full flex-col items-center justify-center rounded-[18px] border border-border bg-surface-muted p-6",
                        Children =
                        [
                            new RadialMenu
                            {
                                Label = "Tools",
                                CenterLabel = _currentTool.Value,
                                Items = tools,
                                OnItemSelected = item =>
                                {
                                    _currentTool.Value = item.Id == "delete" ? "Deleted" : item.Label;
                                    RecordRecent(item.Label);
                                },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Disabled = extra >= s_extraTools.Length,
                                Children = [new UIText("Add a tool")],
                                OnClick = _ =>
                                {
                                    if (_extraCount.Peek() < s_extraTools.Length)
                                    {
                                        _extraCount.Value = _extraCount.Peek() + 1;
                                    }
                                },
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = extra <= 0,
                                Children = [new UIText("Remove a tool")],
                                OnClick = _ =>
                                {
                                    if (_extraCount.Peek() > 0)
                                    {
                                        _extraCount.Value = _extraCount.Peek() - 1;
                                    }
                                },
                            },
                            new Switch
                            {
                                Label = "Lock the canvas",
                                Checked = locked,
                                CheckedChanged = next => _isLocked.Value = next,
                            },
                        ],
                    },
                    new UIText(_recentText.Value)
                    {
                        Class = "text-center text-sm text-secondary",
                    },
                ],
            };
        }
    }
}
