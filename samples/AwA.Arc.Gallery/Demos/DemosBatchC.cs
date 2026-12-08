using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwA.Arc.Themes.Corners;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using Color = AwAUI.Color;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterBatchC(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterPickers(map);
        RegisterEditors(map);
        RegisterCharts(map);
        RegisterTables(map);
        RegisterActivity(map);
        RegisterMedia(map);
        RegisterTextEffects(map);
        RegisterDocs(map);
    }

    // -------------------------------------------------------------------------
    // Batch C playground knob helpers (prefixed to avoid partial-class collisions)
    // -------------------------------------------------------------------------

    private static string BatchCKnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is not null ? raw.ToString() ?? fallback : fallback;

    private static bool BatchCKnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static double BatchCKnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) && raw is not null
            ? Convert.ToDouble(raw, CultureInfo.InvariantCulture)
            : fallback;

    private static int BatchCKnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback)
        => (int)Math.Round(BatchCKnobDouble(values, key, fallback));

    private static string BatchCEscapeAttr(string value)
        => value.Replace("&", "&amp;", StringComparison.Ordinal)
                .Replace("\"", "&quot;", StringComparison.Ordinal)
                .Replace("<", "&lt;", StringComparison.Ordinal)
                .Replace(">", "&gt;", StringComparison.Ordinal);

    private static string BatchCEscapeCSharp(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal);

    private static ControlSize BatchCParseControlSize(string value) => value switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static ArcSpring BatchCParseSpring(string value) => value switch
    {
        "Snappy" => ArcSpring.Snappy,
        "Gentle" => ArcSpring.Gentle,
        "Responsive" => ArcSpring.Responsive,
        _ => ArcSpring.Smooth,
    };

    private static ArcAccentPreset BatchCParseAccentPreset(string value) => value switch
    {
        "Blue" => ArcAccentPreset.Blue,
        "Green" => ArcAccentPreset.Green,
        "Coral" => ArcAccentPreset.Coral,
        _ => ArcAccentPreset.Violet,
    };

    private static readonly Color[] s_batchCBrandSwatches =
    [
        Color.Parse("#0EA5E9"),
        Color.Parse("#14B8A6"),
        Color.Parse("#6366F1"),
        Color.Parse("#A855F7"),
        Color.Parse("#EC4899"),
        Color.Parse("#F59E0B"),
    ];

    private static readonly Color[] s_batchCWarmSwatches =
    [
        Color.Parse("#F97316"),
        Color.Parse("#EF4444"),
        Color.Parse("#EC4899"),
        Color.Parse("#F59E0B"),
        Color.Parse("#EAB308"),
        Color.Parse("#FB7185"),
    ];

    // -------------------------------------------------------------------------
    // 1. Pickers: calendar, date-picker, color-picker
    // -------------------------------------------------------------------------

    private static void RegisterPickers(Dictionary<string, ComponentPageSpec> map)
    {
        map["calendar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Single date",
                    "Browse dates in a clear, compact month grid with controlled selection, quick jump buttons, and today highlight.",
                    toasts => new BatchCCalendarDemo { Toasts = toasts },
                    """
                    var selected = DateOnly.FromDateTime(DateTime.Today);

                    new Calendar
                    {
                        SelectedDate = selected,
                        SelectedDateChanged = date => selected = date,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Calendar SelectedDate="@_selected.Value"
                              SelectedDateChanged="@(date => _selected.Value = date)" />

                    @code {
                        readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
                    }
                    """),
                new ComponentDemoSection(
                    "Uncontrolled default date",
                    "Provide DefaultDate for self-managed selection without wiring external state.",
                    _ => new Calendar
                    {
                        DefaultDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                    },
                    """
                    new Calendar
                    {
                        DefaultDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Calendar DefaultDate="@DateOnly.FromDateTime(DateTime.Today.AddDays(3))" />
                    """),
            ],
            [
                new("SelectedDate", "DateOnly?", "null", "Controlled selected date. Leave null for uncontrolled mode."),
                new("DefaultDate", "DateOnly?", "null", "Initial selected date when uncontrolled."),
                new("SelectedDateChanged", "Action<DateOnly>?", "null", "Invoked whenever the user picks a day."),
                new("DisplayMonth", "DateOnly?", "null", "Programmatically jumps the visible month grid."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the root container."),
            ],
            Guidance: "Use Calendar when the month grid is the primary surface on screen (booking pages, scheduling panels). For a compact form field that opens a calendar popup, use DatePicker.");

        var datePickerPlayground = new ComponentPlaygroundSpec(
            "DatePicker",
            [
                new PlaygroundKnob(
                    "Size",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Small", "Small"),
                        new("Medium", "Medium"),
                        new("Large", "Large"),
                    ]),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
                new PlaygroundKnob(
                    "Format",
                    PlaygroundKnobKind.Choice,
                    "yyyy-MM-dd",
                    Group: "Format & Copy",
                    Choices:
                    [
                        new("yyyy-MM-dd", "ISO"),
                        new("MMM dd, yyyy", "MMM dd"),
                        new("dd/MM/yyyy", "dd/MM"),
                    ]),
                new PlaygroundKnob(
                    "Placeholder",
                    PlaygroundKnobKind.Text,
                    "Select release date",
                    Group: "Format & Copy",
                    Presets: ["Select release date", "Pick invoice date", "Check-in date"]),
            ],
            (values, toasts) =>
            {
                var size = BatchCParseControlSize(BatchCKnobString(values, "Size", "Medium"));
                bool disabled = BatchCKnobBool(values, "Disabled", false);
                string format = BatchCKnobString(values, "Format", "yyyy-MM-dd");
                string placeholder = BatchCKnobString(values, "Placeholder", "Select release date");

                return new BatchCDatePickerDemo
                {
                    Size = size,
                    Disabled = disabled,
                    Format = format,
                    Placeholder = placeholder,
                    Toasts = toasts,
                };
            },
            values =>
            {
                string size = BatchCKnobString(values, "Size", "Medium");
                bool disabled = BatchCKnobBool(values, "Disabled", false);
                string format = BatchCKnobString(values, "Format", "yyyy-MM-dd");
                string placeholder = BatchCKnobString(values, "Placeholder", "Select release date");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<DatePicker");
                sb.Append($" Placeholder=\"{BatchCEscapeAttr(placeholder)}\"");
                if (format != "yyyy-MM-dd")
                {
                    sb.Append($" Format=\"{BatchCEscapeAttr(format)}\"");
                }
                if (size != "Medium")
                {
                    sb.Append($" Size=\"ControlSize.{size}\"");
                }
                if (disabled)
                {
                    sb.Append(" Disabled=\"true\"");
                }
                sb.Append(" SelectedDate=\"@_date.Value\"");
                sb.AppendLine(" SelectedDateChanged=\"@(d => _date.Value = d)\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                string size = BatchCKnobString(values, "Size", "Medium");
                bool disabled = BatchCKnobBool(values, "Disabled", false);
                string format = BatchCKnobString(values, "Format", "yyyy-MM-dd");
                string placeholder = BatchCKnobString(values, "Placeholder", "Select release date");

                var sb = new StringBuilder();
                sb.AppendLine("new DatePicker");
                sb.AppendLine("{");
                sb.AppendLine($"    Placeholder = \"{BatchCEscapeCSharp(placeholder)}\",");
                if (format != "yyyy-MM-dd")
                {
                    sb.AppendLine($"    Format = \"{BatchCEscapeCSharp(format)}\",");
                }
                if (size != "Medium")
                {
                    sb.AppendLine($"    Size = ControlSize.{size},");
                }
                if (disabled)
                {
                    sb.AppendLine("    Disabled = true,");
                }
                sb.AppendLine("    SelectedDateChanged = date => toasts.Show(\"Date updated\", date.ToString(\"D\")),");
                sb.Append("};");
                return sb.ToString();
            });

        map["date-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Date field",
                    "Formatted date trigger paired with an anchored Calendar popover and instant selection feedback.",
                    toasts => new BatchCDatePickerDemo { Toasts = toasts },
                    """
                    new DatePicker
                    {
                        Placeholder = "Select release date",
                        Format = "yyyy-MM-dd",
                        SelectedDateChanged = date => toasts.Show("Date selected", date.ToString("D")),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <DatePicker Placeholder="Select release date"
                                Format="yyyy-MM-dd"
                                SelectedDate="@_date.Value"
                                SelectedDateChanged="@(d => _date.Value = d)" />

                    @code {
                        readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
                    }
                    """,
                    Playground: datePickerPlayground),
                new ComponentDemoSection(
                    "Sizes & disabled state",
                    "Match form field density with Small, Medium, and Large triggers plus disabled state.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[320px] flex-col gap-3",
                        Children =
                        [
                            new DatePicker
                            {
                                Size = ControlSize.Small,
                                DefaultDate = DateOnly.FromDateTime(DateTime.Today),
                                Format = "MMM dd, yyyy",
                            },
                            new DatePicker
                            {
                                Size = ControlSize.Medium,
                                Placeholder = "Pick a deadline",
                                Format = "yyyy/MM/dd",
                            },
                            new DatePicker
                            {
                                Size = ControlSize.Large,
                                DefaultDate = DateOnly.FromDateTime(DateTime.Today.AddDays(14)),
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new DatePicker { Size = ControlSize.Small, Format = "MMM dd, yyyy" };
                    new DatePicker { Size = ControlSize.Medium, Placeholder = "Pick a deadline", Format = "yyyy/MM/dd" };
                    new DatePicker { Size = ControlSize.Large, Disabled = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex max-w-[320px] flex-col gap-3">
                        <DatePicker Size="ControlSize.Small" Format="MMM dd, yyyy" />
                        <DatePicker Size="ControlSize.Medium" Placeholder="Pick a deadline" Format="yyyy/MM/dd" />
                        <DatePicker Size="ControlSize.Large" Disabled="true" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Display formats",
                    "Switch between ISO 8601, month-name, and slash-separated display formats while storing a strongly typed DateOnly.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-3 gap-3",
                        Children =
                        [
                            new DatePicker { DefaultDate = new DateOnly(2026, 10, 21), Format = "yyyy-MM-dd" },
                            new DatePicker { DefaultDate = new DateOnly(2026, 10, 21), Format = "MMM dd, yyyy" },
                            new DatePicker { DefaultDate = new DateOnly(2026, 10, 21), Format = "dd/MM/yyyy" },
                        ],
                    },
                    """
                    var issueDate = new DateOnly(2026, 10, 21);
                    new DatePicker { DefaultDate = issueDate, Format = "yyyy-MM-dd" };
                    new DatePicker { DefaultDate = issueDate, Format = "MMM dd, yyyy" };
                    new DatePicker { DefaultDate = issueDate, Format = "dd/MM/yyyy" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                        <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="yyyy-MM-dd" />
                        <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="MMM dd, yyyy" />
                        <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="dd/MM/yyyy" />
                    </div>
                    """),
            ],
            [
                new("SelectedDate", "DateOnly?", "null", "Controlled selected date value."),
                new("DefaultDate", "DateOnly?", "null", "Initial date when uncontrolled."),
                new("SelectedDateChanged", "Action<DateOnly>?", "null", "Callback raised when a date is chosen from the popover."),
                new("Placeholder", "string", "\"Pick a date\"", "Placeholder label shown when no date is selected."),
                new("Format", "string", "\"yyyy-MM-dd\"", "DateOnly format pattern rendered inside the trigger."),
                new("Size", "ControlSize", "Medium", "Control height preset: Small, Medium, or Large."),
                new("Disabled", "bool", "false", "Disables the trigger and prevents opening the popover."),
            ],
            Guidance: "Use DatePicker inside forms for start dates, invoice dates, and deadlines so surrounding fields stay compact while the calendar opens in a popover.");

        var colorPickerPlayground = new ComponentPlaygroundSpec(
            "ColorPicker",
            [
                new PlaygroundKnob("ShowOklchInfo", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob(
                    "Palette",
                    PlaygroundKnobKind.Choice,
                    "Arc",
                    Group: "Display",
                    Choices:
                    [
                        new("Arc", "Arc 8"),
                        new("Brand", "Brand"),
                        new("Warm", "Warm"),
                    ]),
                new PlaygroundKnob(
                    "Seed",
                    PlaygroundKnobKind.Choice,
                    "Violet",
                    Group: "Accent",
                    Choices:
                    [
                        new("Violet", "Violet"),
                        new("Blue", "Blue"),
                        new("Green", "Green"),
                        new("Coral", "Coral"),
                    ]),
            ],
            (values, toasts) =>
            {
                bool showOklch = BatchCKnobBool(values, "ShowOklchInfo", true);
                string palette = BatchCKnobString(values, "Palette", "Arc");
                string seed = BatchCKnobString(values, "Seed", "Violet");
                IReadOnlyList<Color>? swatches = palette switch
                {
                    "Brand" => s_batchCBrandSwatches,
                    "Warm" => s_batchCWarmSwatches,
                    _ => null,
                };

                return new BatchCColorPickerDemo
                {
                    Key = $"{seed}-{palette}",
                    InitialColor = ArcPalette.GetSeed(BatchCParseAccentPreset(seed)),
                    Swatches = swatches,
                    ShowOklchInfo = showOklch,
                    Toasts = toasts,
                };
            },
            values =>
            {
                bool showOklch = BatchCKnobBool(values, "ShowOklchInfo", true);
                string palette = BatchCKnobString(values, "Palette", "Arc");
                string seed = BatchCKnobString(values, "Seed", "Violet");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append($"<ColorPicker DefaultColor=\"@ArcPalette.GetSeed(ArcAccentPreset.{seed})\"");
                if (!showOklch)
                {
                    sb.Append(" ShowOklchInfo=\"false\"");
                }
                if (palette != "Arc")
                {
                    sb.Append(" Swatches=\"@_swatches\"");
                }
                sb.AppendLine(" ColorChanged=\"@ApplyAccent\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                bool showOklch = BatchCKnobBool(values, "ShowOklchInfo", true);
                string palette = BatchCKnobString(values, "Palette", "Arc");
                string seed = BatchCKnobString(values, "Seed", "Violet");

                var sb = new StringBuilder();
                sb.AppendLine("new ColorPicker");
                sb.AppendLine("{");
                sb.AppendLine($"    DefaultColor = ArcPalette.GetSeed(ArcAccentPreset.{seed}),");
                sb.AppendLine($"    ShowOklchInfo = {(showOklch ? "true" : "false")},");
                if (palette == "Brand")
                {
                    sb.AppendLine("    Swatches = [Color.Parse(\"#0EA5E9\"), Color.Parse(\"#14B8A6\"), Color.Parse(\"#6366F1\")],");
                }
                else if (palette == "Warm")
                {
                    sb.AppendLine("    Swatches = [Color.Parse(\"#F97316\"), Color.Parse(\"#EF4444\"), Color.Parse(\"#F59E0B\")],");
                }
                sb.AppendLine("    ColorChanged = next => ArcTheme.Apply(t => t.Accent(next)),");
                sb.Append("};");
                return sb.ToString();
            });

        map["color-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Color field",
                    "Pick any Arc swatch or enter a custom hex value, inspect OKLCH lightness/chroma/hue, and apply it live as the application's accent theme.",
                    toasts => new BatchCColorPickerDemo { Toasts = toasts },
                    """
                    Color picked = ArcPalette.GetSeed(ArcAccentPreset.Violet);

                    new ColorPicker
                    {
                        Color = picked,
                        ColorChanged = next => picked = next,
                        ShowOklchInfo = true,
                    };

                    // Apply chosen color live across the entire app:
                    ArcTheme.Apply(t => t.Accent(picked));
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ColorPicker Color="@_picked.Value"
                                 ColorChanged="@(next => _picked.Value = next)"
                                 ShowOklchInfo="true" />

                    @code {
                        readonly State<Color> _picked = new(ArcPalette.GetSeed(ArcAccentPreset.Violet));
                    }
                    """,
                    Playground: colorPickerPlayground),
                new ComponentDemoSection(
                    "Saved brand swatches",
                    "Supply a custom Swatches array and hide the OKLCH readout for compact tenant brand color selection.",
                    _ => new ColorPicker
                    {
                        DefaultColor = Color.Parse("#0EA5E9"),
                        ShowOklchInfo = false,
                        Swatches = s_batchCBrandSwatches,
                    },
                    """
                    new ColorPicker
                    {
                        DefaultColor = Color.Parse("#0EA5E9"),
                        ShowOklchInfo = false,
                        Swatches = [Color.Parse("#0EA5E9"), Color.Parse("#14B8A6"), Color.Parse("#6366F1")],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ColorPicker DefaultColor="@Color.Parse("#0EA5E9")"
                                 ShowOklchInfo="false"
                                 Swatches="@_brandSwatches" />

                    @code {
                        static readonly Color[] _brandSwatches =
                        [
                            Color.Parse("#0EA5E9"),
                            Color.Parse("#14B8A6"),
                            Color.Parse("#6366F1"),
                            Color.Parse("#A855F7"),
                            Color.Parse("#EC4899"),
                            Color.Parse("#F59E0B"),
                        ];
                    }
                    """),
            ],
            [
                new("Color", "Color?", "null", "Controlled selected color. Leave null for uncontrolled mode."),
                new("DefaultColor", "Color?", "Blue seed", "Initial selected color when uncontrolled."),
                new("ColorChanged", "Action<Color>?", "null", "Invoked whenever a swatch or valid hex value is chosen."),
                new("Swatches", "IReadOnlyList<Color>?", "8 Arc presets", "Optional custom swatch palette."),
                new("ShowOklchInfo", "bool", "true", "Displays live OKLCH lightness (L), chroma (C), and hue (H)."),
            ],
            Guidance: "Keep ShowOklchInfo enabled when picking theme seeds so authors can compare perceptual lightness (L) and chroma (C) across presets.");
    }

    // -------------------------------------------------------------------------
    // 2. Editors: file-dropzone, signature-pad
    // -------------------------------------------------------------------------

    private static void RegisterEditors(Dictionary<string, ComponentPageSpec> map)
    {
        var fileDropzonePlayground = new ComponentPlaygroundSpec(
            "FileDropzone",
            [
                new PlaygroundKnob("Multiple", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("ShowBrowse", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob(
                    "Accept",
                    PlaygroundKnobKind.Text,
                    ".json, .webp, .svg, .pdf",
                    Group: "Copy & Filter",
                    Presets: [".json, .webp, .svg, .pdf", ".png, .jpg, .webp", ".pdf"]),
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Drop files here or click to browse",
                    Group: "Copy & Filter",
                    Presets: ["Drop files here or click to browse", "Upload expense receipts", "Attach signed contract"]),
            ],
            (values, toasts) => new BatchCFileDropzoneDemo
            {
                Multiple = BatchCKnobBool(values, "Multiple", true),
                ShowBrowse = BatchCKnobBool(values, "ShowBrowse", true),
                Accept = BatchCKnobString(values, "Accept", ".json, .webp, .svg, .pdf"),
                Title = BatchCKnobString(values, "Title", "Drop files here or click to browse"),
                Toasts = toasts,
            },
            values =>
            {
                bool multiple = BatchCKnobBool(values, "Multiple", true);
                bool showBrowse = BatchCKnobBool(values, "ShowBrowse", true);
                string accept = BatchCKnobString(values, "Accept", ".json, .webp, .svg, .pdf");
                string title = BatchCKnobString(values, "Title", "Drop files here or click to browse");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<FileDropzone Files=\"@_files.Value\" FilesChanged=\"@(next => _files.Value = next)\"");
                if (!multiple)
                {
                    sb.Append(" Multiple=\"false\"");
                }
                if (!string.IsNullOrWhiteSpace(accept))
                {
                    sb.Append($" Accept=\"{BatchCEscapeAttr(accept)}\"");
                }
                if (title != "Drop files here or click to browse")
                {
                    sb.Append($" Title=\"{BatchCEscapeAttr(title)}\"");
                }
                if (showBrowse)
                {
                    sb.Append(" OnBrowseClick=\"@AttachSampleFile\"");
                }
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                bool multiple = BatchCKnobBool(values, "Multiple", true);
                bool showBrowse = BatchCKnobBool(values, "ShowBrowse", true);
                string accept = BatchCKnobString(values, "Accept", ".json, .webp, .svg, .pdf");
                string title = BatchCKnobString(values, "Title", "Drop files here or click to browse");

                var sb = new StringBuilder();
                sb.AppendLine("new FileDropzone");
                sb.AppendLine("{");
                sb.AppendLine("    Files = files,");
                sb.AppendLine("    FilesChanged = next => files = next,");
                sb.AppendLine($"    Multiple = {(multiple ? "true" : "false")},");
                if (!string.IsNullOrWhiteSpace(accept))
                {
                    sb.AppendLine($"    Accept = \"{BatchCEscapeCSharp(accept)}\",");
                }
                if (title != "Drop files here or click to browse")
                {
                    sb.AppendLine($"    Title = \"{BatchCEscapeCSharp(title)}\",");
                }
                if (showBrowse)
                {
                    sb.AppendLine("    OnBrowseClick = () => AttachSampleFile(),");
                }
                sb.Append("};");
                return sb.ToString();
            });

        map["file-dropzone"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Upload",
                    "Drag-and-drop upload surface with browse handler, ArcFormatting.Bytes size display, and per-file removal.",
                    toasts => new BatchCFileDropzoneDemo { Toasts = toasts },
                    """
                    IReadOnlyList<DroppedFileInfo> files =
                    [
                        new("design-tokens.json", 18_420, "application/json"),
                        new("hero-preview.webp", 284_910, "image/webp"),
                    ];

                    new FileDropzone
                    {
                        Files = files,
                        FilesChanged = next => files = next,
                        Accept = ".json, .webp, .png, .pdf",
                        Multiple = true,
                        OnBrowseClick = () => AttachSampleFile(),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <FileDropzone Files="@_files.Value"
                                  FilesChanged="@(next => _files.Value = next)"
                                  Accept=".json, .webp, .svg, .pdf"
                                  Multiple="true"
                                  OnBrowseClick="@AttachSampleFile" />

                    @code {
                        readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
                            new DroppedFileInfo[]
                            {
                                new("design-tokens.json", 18_420, "application/json"),
                                new("hero-preview.webp", 284_910, "image/webp"),
                            });
                    }
                    """,
                    Playground: fileDropzonePlayground),
                new ComponentDemoSection(
                    "Single file",
                    "Set Multiple = false and custom heading copy for single-document uploads such as signed agreements.",
                    toasts => new Div
                    {
                        Class = "w-full max-w-[480px]",
                        Children =
                        [
                            new FileDropzone
                            {
                                Multiple = false,
                                Accept = ".pdf",
                                Title = "Upload signed agreement",
                                Subtitle = "Single PDF document up to 10 MB",
                                OnBrowseClick = () => toasts.Show("Browse triggered", "Select a single .pdf file.", ToastTone.Info),
                            },
                        ],
                    },
                    """
                    new FileDropzone
                    {
                        Multiple = false,
                        Accept = ".pdf",
                        Title = "Upload signed agreement",
                        Subtitle = "Single PDF document up to 10 MB",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <FileDropzone Multiple="false"
                                  Accept=".pdf"
                                  Title="Upload signed agreement"
                                  Subtitle="Single PDF document up to 10 MB" />
                    """),
            ],
            [
                new("Files", "IReadOnlyList<DroppedFileInfo>?", "null", "Controlled file list. Leave null for uncontrolled mode."),
                new("FilesChanged", "Action<IReadOnlyList<DroppedFileInfo>>?", "null", "Callback fired whenever files are dropped or removed."),
                new("Accept", "string?", "null", "Accepted file extensions or MIME filter shown in the hint."),
                new("Multiple", "bool", "true", "Allows accumulating multiple dropped files when true."),
                new("Title", "string?", "null", "Custom dropzone heading text."),
                new("Subtitle", "string?", "null", "Secondary hint line displayed beneath the heading."),
                new("OnBrowseClick", "Action?", "null", "Shows a Browse files button and handles drop area clicks."),
            ],
            Guidance: "State accepted formats and file limits in Accept or Subtitle up front so users know what the drop target expects before dragging.");

        var signaturePadPlayground = new ComponentPlaygroundSpec(
            "SignaturePad",
            [
                new PlaygroundKnob("StrokeWidth", PlaygroundKnobKind.Number, 2.5, Group: "Ink & Canvas", Min: 1.0, Max: 6.0, Step: 0.5),
                new PlaygroundKnob("Width", PlaygroundKnobKind.Number, 420, Group: "Ink & Canvas", Min: 280, Max: 480, Step: 20, IsInteger: true),
                new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 160, Group: "Ink & Canvas", Min: 120, Max: 220, Step: 20, IsInteger: true),
            ],
            (values, _) => new BatchCSignaturePadDemo
            {
                CanvasWidth = (float)BatchCKnobInt(values, "Width", 420),
                CanvasHeight = (float)BatchCKnobInt(values, "Height", 160),
                StrokeWidth = (float)BatchCKnobDouble(values, "StrokeWidth", 2.5),
            },
            values =>
            {
                int width = BatchCKnobInt(values, "Width", 420);
                int height = BatchCKnobInt(values, "Height", 160);
                double stroke = BatchCKnobDouble(values, "StrokeWidth", 2.5);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <SignaturePad Width="{0}" Height="{1}" StrokeWidth="{2:0.##}" OnChanged="@OnSignatureChanged" />
                    """,
                    width,
                    height,
                    stroke);
            },
            values =>
            {
                int width = BatchCKnobInt(values, "Width", 420);
                int height = BatchCKnobInt(values, "Height", 160);
                double stroke = BatchCKnobDouble(values, "StrokeWidth", 2.5);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new SignaturePad
                    {{
                        Width = {0}f,
                        Height = {1}f,
                        StrokeWidth = {2:0.##}f,
                        OnChanged = () => Console.WriteLine("Signature updated"),
                    }};
                    """,
                    width,
                    height,
                    stroke);
            });

        map["signature-pad"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Sign",
                    "Draw freehand quadratic-smoothed strokes directly on PaintSurface with Undo, Clear, and adjustable nib weight.",
                    _ => new BatchCSignaturePadDemo(),
                    """
                    new SignaturePad
                    {
                        Width = 420f,
                        Height = 160f,
                        StrokeWidth = 2.5f,
                        OnChanged = () => Console.WriteLine("Signature updated"),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <SignaturePad Width="420"
                                  Height="160"
                                  StrokeWidth="2.5"
                                  OnChanged="@OnSignatureChanged" />
                    """,
                    Playground: signaturePadPlayground),
                new ComponentDemoSection(
                    "Ink and compact approval pad",
                    "Adjust Width, Height, and StrokeWidth to embed a fine-nib signature field inside approval cards.",
                    _ => new SignaturePad
                    {
                        Width = 320f,
                        Height = 120f,
                        StrokeWidth = 1.8f,
                    },
                    """
                    new SignaturePad
                    {
                        Width = 320f,
                        Height = 120f,
                        StrokeWidth = 1.8f,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <SignaturePad Width="320" Height="120" StrokeWidth="1.8" />
                    """),
            ],
            [
                new("Width", "float", "420", "Canvas width in logical pixels."),
                new("Height", "float", "160", "Canvas height in logical pixels."),
                new("StrokeWidth", "float", "2.5", "Freehand ink stroke width in logical pixels."),
                new("OnChanged", "Action?", "null", "Invoked when strokes are drawn, undone, or cleared."),
                new("StrokeCount", "int", "0", "Read-only count of committed strokes."),
                new("IsEmpty", "bool", "true", "Read-only flag indicating whether the canvas has ink."),
            ],
            Guidance: "Keep the signature pad at least 320px wide so mouse, trackpad, and stylus strokes feel natural above the dashed signing baseline.");
    }

    // -------------------------------------------------------------------------
    // 3. Charts: animated-counter, sparkline, bar-chart, line-chart, donut-chart, gauge
    // -------------------------------------------------------------------------

    private static readonly ChartDatum[] s_batchCBarWeek =
    [
        new("Thu", 46),
        new("Fri", 62),
        new("Sat", 38),
        new("Sun", 31),
        new("Mon", 58),
        new("Tue", 74),
        new("Wed", 67),
    ];

    private static readonly ChartDatum[] s_batchCBarH1 =
    [
        new("Jan", 42),
        new("Feb", 68),
        new("Mar", 54),
        new("Apr", 86),
        new("May", 73),
        new("Jun", 94),
    ];

    private static readonly ChartDatum[] s_batchCBarQuarter =
    [
        new("Q1", 120),
        new("Q2", 185),
        new("Q3", 162),
        new("Q4", 240),
    ];

    private static readonly string[] s_batchCLineMonths = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"];

    private static readonly LineSeries[] s_batchCLineSeries =
    [
        new("Desktop", [34, 48, 44, 62, 59, 76, 84]),
        new("Mobile", [22, 31, 38, 45, 52, 60, 71]),
        new("API", [14, 18, 25, 29, 34, 42, 49]),
    ];

    private static readonly ChartDatum[] s_batchCDonutMonth =
    [
        new("Search", 4820),
        new("Direct", 2960),
        new("Social", 1840),
        new("Referral", 1210),
        new("Email", 260),
        new("Podcasts", 140),
    ];

    private static readonly ChartDatum[] s_batchCDonutQuarter =
    [
        new("Search", 13900),
        new("Direct", 9800),
        new("Social", 7200),
        new("Referral", 2600),
        new("Email", 1900),
        new("Podcasts", 420),
    ];

    private static readonly ChartDatum[] s_batchCDonutTeams =
    [
        new("Engineering", 420),
        new("Design", 185),
        new("Product", 140),
        new("Operations", 95),
    ];

    private static void RegisterCharts(Dictionary<string, ComponentPageSpec> map)
    {
        var animatedCounterPlayground = new ComponentPlaygroundSpec(
            "AnimatedCounter",
            [
                new PlaygroundKnob("UseRollingDigits", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob(
                    "Spring",
                    PlaygroundKnobKind.Choice,
                    "Smooth",
                    Group: "Motion",
                    Choices:
                    [
                        new("Smooth", "Smooth"),
                        new("Snappy", "Snappy"),
                        new("Gentle", "Gentle"),
                        new("Responsive", "Responsive"),
                    ]),
                new PlaygroundKnob("Compact", PlaygroundKnobKind.Switch, false, Group: "Motion"),
                new PlaygroundKnob(
                    "Prefix",
                    PlaygroundKnobKind.Text,
                    "$",
                    Group: "Formatting",
                    Presets: ["$", "€", ""]),
                new PlaygroundKnob(
                    "Format",
                    PlaygroundKnobKind.Choice,
                    "N0",
                    Group: "Formatting",
                    Choices:
                    [
                        new("N0", "N0"),
                        new("N2", "N2"),
                        new("0.0", "0.0"),
                    ]),
            ],
            (values, _) => new BatchCAnimatedCounterDemo
            {
                UseRollingDigits = BatchCKnobBool(values, "UseRollingDigits", true),
                Spring = BatchCParseSpring(BatchCKnobString(values, "Spring", "Smooth")),
                Compact = BatchCKnobBool(values, "Compact", false),
                Prefix = BatchCKnobString(values, "Prefix", "$"),
                Format = BatchCKnobString(values, "Format", "N0"),
            },
            values =>
            {
                bool rolling = BatchCKnobBool(values, "UseRollingDigits", true);
                string spring = BatchCKnobString(values, "Spring", "Smooth");
                bool compact = BatchCKnobBool(values, "Compact", false);
                string prefix = BatchCKnobString(values, "Prefix", "$");
                string format = BatchCKnobString(values, "Format", "N0");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<AnimatedCounter Value=\"@_value.Value\"");
                if (!string.IsNullOrEmpty(prefix))
                {
                    sb.Append($" Prefix=\"{BatchCEscapeAttr(prefix)}\"");
                }
                if (compact)
                {
                    sb.Append(" Compact=\"true\"");
                }
                else if (format != "N0")
                {
                    sb.Append($" Format=\"{BatchCEscapeAttr(format)}\"");
                }
                if (!rolling)
                {
                    sb.Append(" UseRollingDigits=\"false\"");
                }
                if (spring != "Smooth")
                {
                    sb.Append($" Spring=\"ArcSpring.{spring}\"");
                }
                sb.AppendLine(" Class=\"text-4xl font-bold tracking-tight\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                bool rolling = BatchCKnobBool(values, "UseRollingDigits", true);
                string spring = BatchCKnobString(values, "Spring", "Smooth");
                bool compact = BatchCKnobBool(values, "Compact", false);
                string prefix = BatchCKnobString(values, "Prefix", "$");
                string format = BatchCKnobString(values, "Format", "N0");

                var sb = new StringBuilder();
                sb.AppendLine("new AnimatedCounter");
                sb.AppendLine("{");
                sb.AppendLine("    Value = 48_250,");
                if (!string.IsNullOrEmpty(prefix))
                {
                    sb.AppendLine($"    Prefix = \"{BatchCEscapeCSharp(prefix)}\",");
                }
                if (compact)
                {
                    sb.AppendLine("    Compact = true,");
                }
                else if (format != "N0")
                {
                    sb.AppendLine($"    Format = \"{BatchCEscapeCSharp(format)}\",");
                }
                sb.AppendLine($"    UseRollingDigits = {(rolling ? "true" : "false")},");
                sb.AppendLine($"    Spring = ArcSpring.{spring},");
                sb.AppendLine("    Class = \"text-4xl font-bold tracking-tight\",");
                sb.Append("};");
                return sb.ToString();
            });

        map["animated-counter"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Rolling digits",
                    "Odometer-style tabular numeric counter powered by ArcRollingDigits and MotionValue. Click +125, +1,000, Randomize, or Reset to watch changed digit columns roll vertically.",
                    _ => new BatchCAnimatedCounterDemo(),
                    """
                    new AnimatedCounter
                    {
                        Value = 48_250,
                        Prefix = "$",
                        Format = "N0",
                        UseRollingDigits = true,
                        Spring = ArcSpring.Smooth,
                        Class = "text-4xl font-bold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <AnimatedCounter Value="@_value.Value"
                                         Prefix="$"
                                         Format="N0"
                                         UseRollingDigits="true"
                                         Class="text-4xl font-bold tracking-tight" />
                        <div class="flex items-center gap-2">
                            <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 1_000))">+1,000</Button>
                            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
                        </div>
                    </div>

                    @code {
                        readonly State<double> _value = new(48_250);
                    }
                    """,
                    Playground: animatedCounterPlayground),
                new ComponentDemoSection(
                    "Billing headline trio",
                    "Roll Revenue, Active users, and Conversion simultaneously while keeping tabular-nums column widths rock steady.",
                    _ => new BatchCRollingDigitsTrioDemo(),
                    """
                    new AnimatedCounter { Value = revenue, Prefix = "$", Format = "N0" };
                    new AnimatedCounter { Value = users, Format = "N0" };
                    new AnimatedCounter { Value = rate, Format = "0.00", Suffix = "%" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center justify-center gap-4">
                        <AnimatedCounter Value="@_revenue.Value" Prefix="$" Format="N0" Class="text-3xl font-bold" />
                        <AnimatedCounter Value="@_users.Value" Format="N0" Class="text-3xl font-bold" />
                        <AnimatedCounter Value="@_rate.Value" Format="0.00" Suffix="%" Class="text-3xl font-bold" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Compact & suffixed readouts",
                    "Enable Compact notation or attach semantic Suffix units for KPI tiles.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            MetricTile("Active users", new AnimatedCounter { Value = 148_200, Compact = true, Class = "text-2xl font-bold" }),
                            MetricTile("Uptime SLA", new AnimatedCounter { Value = 99.94, Format = "0.00", Suffix = "%", Class = "text-2xl font-bold" }),
                            MetricTile("Median P50", new AnimatedCounter { Value = 14.2, Format = "0.0", Suffix = " ms", Class = "text-2xl font-bold" }),
                        ],
                    },
                    """
                    new AnimatedCounter { Value = 148_200, Compact = true };
                    new AnimatedCounter { Value = 99.94, Format = "0.00", Suffix = "%" };
                    new AnimatedCounter { Value = 14.2, Format = "0.0", Suffix = " ms" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center justify-center gap-6">
                        <AnimatedCounter Value="148200" Compact="true" Class="text-2xl font-bold" />
                        <AnimatedCounter Value="99.94" Format="0.00" Suffix="%" Class="text-2xl font-bold" />
                        <AnimatedCounter Value="14.2" Format="0.0" Suffix=" ms" Class="text-2xl font-bold" />
                    </div>
                    """),
            ],
            [
                new("Value", "double", "0", "Target numeric value that rolls or interpolates smoothly on change."),
                new("Format", "string", "\"N0\"", "Standard .NET numeric format string used when Compact is false."),
                new("Prefix", "string?", "null", "Optional leading text rendered in secondary tone (e.g. \"$\")."),
                new("Suffix", "string?", "null", "Optional trailing unit rendered in secondary tone (e.g. \"%\")."),
                new("Compact", "bool", "false", "Formats large values via ArcFormatting.Compact (K/M/B)."),
                new("UseRollingDigits", "bool", "true", "Animates each changed digit vertically like an odometer via ArcRollingDigits."),
                new("Spring", "ArcSpring", "Smooth", "Spring preset controlling numeric interpolation when UseRollingDigits is false."),
            ],
            Guidance: "Use AnimatedCounter for headline KPIs that update on user action or live polling. Tabular numerals keep surrounding cards from jittering as digits roll.");

        var sparklinePlayground = new ComponentPlaygroundSpec(
            "Sparkline",
            [
                new PlaygroundKnob("ShowArea", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("ShowEndDot", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Series1",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Series1", "Accent"),
                        new("Success", "Success"),
                        new("Warning", "Warning"),
                        new("Danger", "Danger"),
                    ]),
                new PlaygroundKnob("Width", PlaygroundKnobKind.Number, 180, Group: "Dimensions", Min: 100, Max: 280, Step: 20, IsInteger: true),
                new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 44, Group: "Dimensions", Min: 28, Max: 72, Step: 4, IsInteger: true),
            ],
            (values, _) => new BatchCSparklinePlaygroundDemo
            {
                ShowArea = BatchCKnobBool(values, "ShowArea", true),
                ShowEndDot = BatchCKnobBool(values, "ShowEndDot", true),
                Tone = BatchCKnobString(values, "Tone", "Series1"),
                SparkWidth = (float)BatchCKnobInt(values, "Width", 180),
                SparkHeight = (float)BatchCKnobInt(values, "Height", 44),
            },
            values =>
            {
                bool showArea = BatchCKnobBool(values, "ShowArea", true);
                bool showEndDot = BatchCKnobBool(values, "ShowEndDot", true);
                string tone = BatchCKnobString(values, "Tone", "Series1");
                int width = BatchCKnobInt(values, "Width", 180);
                int height = BatchCKnobInt(values, "Height", 44);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append($"<Sparkline Values=\"@_values\" Width=\"{width}\" Height=\"{height}\"");
                if (tone != "Series1")
                {
                    sb.Append($" StrokeColor=\"@ArcTheme.Tokens.{tone}\"");
                }
                if (!showArea)
                {
                    sb.Append(" ShowArea=\"false\"");
                }
                if (!showEndDot)
                {
                    sb.Append(" ShowEndDot=\"false\"");
                }
                sb.Append(" AnimateOnMount=\"true\" />");
                return sb.ToString();
            },
            values =>
            {
                bool showArea = BatchCKnobBool(values, "ShowArea", true);
                bool showEndDot = BatchCKnobBool(values, "ShowEndDot", true);
                string tone = BatchCKnobString(values, "Tone", "Series1");
                int width = BatchCKnobInt(values, "Width", 180);
                int height = BatchCKnobInt(values, "Height", 44);

                var sb = new StringBuilder();
                sb.AppendLine("new Sparkline");
                sb.AppendLine("{");
                sb.AppendLine("    Values = [18, 24, 21, 32, 29, 41, 38, 52],");
                sb.AppendLine($"    Width = {width}f,");
                sb.AppendLine($"    Height = {height}f,");
                if (tone != "Series1")
                {
                    sb.AppendLine($"    StrokeColor = ArcTheme.Tokens.{tone},");
                }
                sb.AppendLine($"    ShowArea = {(showArea ? "true" : "false")},");
                sb.AppendLine($"    ShowEndDot = {(showEndDot ? "true" : "false")},");
                sb.AppendLine("    AnimateOnMount = true,");
                sb.Append("};");
                return sb.ToString();
            });

        map["sparkline"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live trend sparkline",
                    "Compact PaintSurface sparklines with translucent area fills, end-dot glow, mount draw animation, and live tick updates.",
                    _ => new BatchCSparklinePlaygroundDemo(),
                    """
                    new Sparkline
                    {
                        Values = [18, 24, 21, 32, 29, 41, 38, 52],
                        Width = 180f,
                        Height = 44f,
                        ShowArea = true,
                        ShowEndDot = true,
                        AnimateOnMount = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Sparkline Values="@(new double[] { 18, 24, 21, 32, 29, 41, 38, 52 })"
                               Width="180"
                               Height="44"
                               ShowArea="true"
                               ShowEndDot="true"
                               AnimateOnMount="true" />
                    """,
                    Playground: sparklinePlayground),
                new ComponentDemoSection(
                    "KPI cards",
                    "Pair semantic Sparkline strokes with headline figures and delta pills across Revenue, Churn, Latency, and Queue depth.",
                    _ => new BatchCSparklineDemo(),
                    """
                    var tokens = ArcTheme.Tokens;
                    new Sparkline { Values = revenueSeries, StrokeColor = tokens.Success, Width = 156f, Height = 36f };
                    new Sparkline { Values = churnSeries, StrokeColor = tokens.Danger, Width = 156f, Height = 36f };
                    new Sparkline { Values = latencySeries, StrokeColor = tokens.Series1, Width = 156f, Height = 36f };
                    new Sparkline { Values = queueSeries, StrokeColor = tokens.Warning, Width = 156f, Height = 36f };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        <Sparkline Values="@_revenue" StrokeColor="@ArcTheme.Tokens.Success" Width="156" Height="36" />
                        <Sparkline Values="@_churn" StrokeColor="@ArcTheme.Tokens.Danger" Width="156" Height="36" />
                        <Sparkline Values="@_latency" StrokeColor="@ArcTheme.Tokens.Series1" Width="156" Height="36" />
                        <Sparkline Values="@_queue" StrokeColor="@ArcTheme.Tokens.Warning" Width="156" Height="36" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Without headline",
                    "Disable area wash and end dot for ultra-clean inline trend strokes inside dense tables.",
                    _ => new Div
                    {
                        Class = "rounded-panel border border-border bg-surface px-5 py-4 shadow-resting",
                        Children =
                        [
                            new Sparkline
                            {
                                Values = [12, 19, 15, 27, 23, 35, 31, 44, 40, 56],
                                Width = 260f,
                                Height = 48f,
                                ShowArea = false,
                                ShowEndDot = false,
                            },
                        ],
                    },
                    """
                    new Sparkline
                    {
                        Values = [12, 19, 15, 27, 23, 35, 31, 44, 40, 56],
                        Width = 260f,
                        Height = 48f,
                        ShowArea = false,
                        ShowEndDot = false,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Sparkline Values="@(new double[] { 12, 19, 15, 27, 23, 35, 31, 44, 40, 56 })"
                               Width="260"
                               Height="48"
                               ShowArea="false"
                               ShowEndDot="false" />
                    """),
            ],
            [
                new("Values", "IReadOnlyList<double>", "Empty", "Ordered numeric points plotted along the X axis."),
                new("Width", "float", "140", "Canvas width in logical pixels."),
                new("Height", "float", "36", "Canvas height in logical pixels."),
                new("StrokeColor", "Color?", "Series1", "Optional stroke and area tint override; defaults to theme Series1."),
                new("ShowArea", "bool", "true", "Fills a soft translucent area under the polyline."),
                new("ShowEndDot", "bool", "true", "Renders a glowing accent marker on the final sample."),
                new("AnimateOnMount", "bool", "false", "Draws the stroke progressively from left to right on initial mount."),
            ],
            Guidance: "Show a Sparkline right next to its current reading so the eye sees direction and magnitude together without axes cluttering the card.");

        var barChartPlayground = new ComponentPlaygroundSpec(
            "BarChart",
            [
                new PlaygroundKnob(
                    "Range",
                    PlaygroundKnobKind.Choice,
                    "Week",
                    Group: "Dataset",
                    Choices:
                    [
                        new("Week", "Week"),
                        new("H1", "H1"),
                        new("Quarter", "Quarter"),
                    ]),
                new PlaygroundKnob("ShowGrid", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("ShowLabels", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 210, Group: "Display", Min: 140, Max: 260, Step: 20, IsInteger: true),
            ],
            (values, _) =>
            {
                string range = BatchCKnobString(values, "Range", "Week");
                bool showGrid = BatchCKnobBool(values, "ShowGrid", true);
                bool showLabels = BatchCKnobBool(values, "ShowLabels", true);
                float height = (float)BatchCKnobInt(values, "Height", 210);

                var data = range switch
                {
                    "H1" => s_batchCBarH1,
                    "Quarter" => s_batchCBarQuarter,
                    _ => s_batchCBarWeek,
                };

                return new BarChart
                {
                    Data = data,
                    Width = 440f,
                    Height = height,
                    ShowGrid = showGrid,
                    ShowLabels = showLabels,
                };
            },
            values =>
            {
                bool showGrid = BatchCKnobBool(values, "ShowGrid", true);
                bool showLabels = BatchCKnobBool(values, "ShowLabels", true);
                int height = BatchCKnobInt(values, "Height", 210);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <BarChart Data="@_data"
                              Width="440"
                              Height="{0}"
                              ShowGrid="{1}"
                              ShowLabels="{2}" />
                    """,
                    height,
                    showGrid ? "true" : "false",
                    showLabels ? "true" : "false");
            },
            values =>
            {
                string range = BatchCKnobString(values, "Range", "Week");
                bool showGrid = BatchCKnobBool(values, "ShowGrid", true);
                bool showLabels = BatchCKnobBool(values, "ShowLabels", true);
                int height = BatchCKnobInt(values, "Height", 210);
                string sample = range switch
                {
                    "H1" => "[new(\"Jan\", 42), new(\"Feb\", 68), new(\"Mar\", 54), new(\"Apr\", 86), new(\"May\", 73), new(\"Jun\", 94)]",
                    "Quarter" => "[new(\"Q1\", 120), new(\"Q2\", 185), new(\"Q3\", 162), new(\"Q4\", 240)]",
                    _ => "[new(\"Thu\", 46), new(\"Fri\", 62), new(\"Sat\", 38), new(\"Sun\", 31), new(\"Mon\", 58), new(\"Tue\", 74), new(\"Wed\", 67)]",
                };

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new BarChart
                    {{
                        Data = {0},
                        Width = 440f,
                        Height = {1}f,
                        ShowGrid = {2},
                        ShowLabels = {3},
                    }};
                    """,
                    sample,
                    height,
                    showGrid ? "true" : "false",
                    showLabels ? "true" : "false");
            });

        map["bar-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Week and month",
                    "Rounded-top bars colored reactively by Arc's OKLCH Series1-4 tokens with pointer hover callout pills.",
                    _ => new BatchCBarChartDemo(),
                    """
                    new BarChart
                    {
                        Data =
                        [
                            new("Thu", 46),
                            new("Fri", 62),
                            new("Sat", 38),
                            new("Sun", 31),
                            new("Mon", 58),
                            new("Tue", 74),
                            new("Wed", 67),
                        ],
                        Width = 440f,
                        Height = 210f,
                        ShowGrid = true,
                        ShowLabels = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <BarChart Data="@_weeklyData"
                              Width="440"
                              Height="210"
                              ShowGrid="true"
                              ShowLabels="true" />

                    @code {
                        static readonly ChartDatum[] _weeklyData =
                        [
                            new("Thu", 46),
                            new("Fri", 62),
                            new("Sat", 38),
                            new("Sun", 31),
                            new("Mon", 58),
                            new("Tue", 74),
                            new("Wed", 67),
                        ];
                    }
                    """,
                    Playground: barChartPlayground),
                new ComponentDemoSection(
                    "Compact gridless bars",
                    "Turn off horizontal gridlines for dense dashboard cards comparing quarterly totals.",
                    _ => new BarChart
                    {
                        Data = s_batchCBarQuarter,
                        Width = 340f,
                        Height = 150f,
                        ShowGrid = false,
                        ShowLabels = true,
                    },
                    """
                    new BarChart
                    {
                        Data = [new("Q1", 120), new("Q2", 185), new("Q3", 162), new("Q4", 240)],
                        Width = 340f,
                        Height = 150f,
                        ShowGrid = false,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <BarChart Data="@_quarterly" Width="340" Height="150" ShowGrid="false" ShowLabels="true" />

                    @code {
                        static readonly ChartDatum[] _quarterly =
                        [
                            new("Q1", 120), new("Q2", 185), new("Q3", 162), new("Q4", 240),
                        ];
                    }
                    """),
            ],
            [
                new("Data", "IReadOnlyList<ChartDatum>", "Empty", "Labeled bar values with optional per-bar Color overrides."),
                new("Width", "float", "440", "Plot surface width in logical pixels."),
                new("Height", "float", "220", "Plot surface height in logical pixels."),
                new("ShowGrid", "bool", "true", "Draws horizontal reference gridlines behind bars."),
                new("ShowLabels", "bool", "true", "Displays category labels beneath the baseline."),
            ],
            Guidance: "Hover any bar to focus its slot and read its exact value in the pinned callout pill without shifting the layout vertically.");

        var lineChartPlayground = new ComponentPlaygroundSpec(
            "LineChart",
            [
                new PlaygroundKnob("ShowArea", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("ShowDots", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 220, Group: "Dimensions", Min: 150, Max: 280, Step: 10, IsInteger: true),
            ],
            (values, _) => new LineChart
            {
                Labels = s_batchCLineMonths,
                Series = s_batchCLineSeries,
                Width = 460f,
                Height = (float)BatchCKnobInt(values, "Height", 220),
                ShowArea = BatchCKnobBool(values, "ShowArea", true),
                ShowDots = BatchCKnobBool(values, "ShowDots", true),
                ShowLegend = BatchCKnobBool(values, "ShowLegend", true),
            },
            values =>
            {
                bool showArea = BatchCKnobBool(values, "ShowArea", true);
                bool showDots = BatchCKnobBool(values, "ShowDots", true);
                bool showLegend = BatchCKnobBool(values, "ShowLegend", true);
                int height = BatchCKnobInt(values, "Height", 220);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <LineChart Labels="@_months"
                               Series="@_series"
                               Width="460"
                               Height="{0}"
                               ShowArea="{1}"
                               ShowDots="{2}"
                               ShowLegend="{3}" />
                    """,
                    height,
                    showArea ? "true" : "false",
                    showDots ? "true" : "false",
                    showLegend ? "true" : "false");
            },
            values =>
            {
                bool showArea = BatchCKnobBool(values, "ShowArea", true);
                bool showDots = BatchCKnobBool(values, "ShowDots", true);
                bool showLegend = BatchCKnobBool(values, "ShowLegend", true);
                int height = BatchCKnobInt(values, "Height", 220);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new LineChart
                    {{
                        Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"],
                        Series =
                        [
                            new("Desktop", [34, 48, 44, 62, 59, 76, 84]),
                            new("Mobile", [22, 31, 38, 45, 52, 60, 71]),
                            new("API", [14, 18, 25, 29, 34, 42, 49]),
                        ],
                        Width = 460f,
                        Height = {0}f,
                        ShowArea = {1},
                        ShowDots = {2},
                        ShowLegend = {3},
                    }};
                    """,
                    height,
                    showArea ? "true" : "false",
                    showDots ? "true" : "false",
                    showLegend ? "true" : "false");
            });

        map["line-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Multi-series trend",
                    "Multi-series line & area chart with crosshair hover readout and clickable legend pills to isolate series.",
                    _ => new BatchCLineChartDemo(),
                    """
                    new LineChart
                    {
                        Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"],
                        Series =
                        [
                            new("Desktop", [34, 48, 44, 62, 59, 76, 84]),
                            new("Mobile", [22, 31, 38, 45, 52, 60, 71]),
                            new("API", [14, 18, 25, 29, 34, 42, 49]),
                        ],
                        ShowArea = true,
                        ShowDots = true,
                        ShowLegend = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <LineChart Labels="@_months"
                               Series="@_series"
                               Width="460"
                               Height="220"
                               ShowArea="true"
                               ShowDots="true"
                               ShowLegend="true" />

                    @code {
                        static readonly string[] _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"];
                        static readonly LineSeries[] _series =
                        [
                            new("Desktop", [34, 48, 44, 62, 59, 76, 84]),
                            new("Mobile", [22, 31, 38, 45, 52, 60, 71]),
                            new("API", [14, 18, 25, 29, 34, 42, 49]),
                        ];
                    }
                    """,
                    Playground: lineChartPlayground),
                new ComponentDemoSection(
                    "Single series telemetry",
                    "Hide area fill, point markers, and legend for clean single-series throughput telemetry.",
                    _ => new LineChart
                    {
                        Labels = ["00:00", "04:00", "08:00", "12:00", "16:00", "20:00"],
                        Series = [new("Requests/s", [140, 118, 260, 410, 385, 290])],
                        Width = 420f,
                        Height = 170f,
                        ShowArea = false,
                        ShowDots = false,
                        ShowLegend = false,
                    },
                    """
                    new LineChart
                    {
                        Labels = ["00:00", "04:00", "08:00", "12:00", "16:00", "20:00"],
                        Series = [new("Requests/s", [140, 118, 260, 410, 385, 290])],
                        ShowArea = false,
                        ShowDots = false,
                        ShowLegend = false,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <LineChart Labels="@(new[] { "00:00", "04:00", "08:00", "12:00", "16:00", "20:00" })"
                               Series="@(new LineSeries[] { new("Requests/s", [140, 118, 260, 410, 385, 290]) })"
                               Width="420"
                               Height="170"
                               ShowArea="false"
                               ShowDots="false"
                               ShowLegend="false" />
                    """),
            ],
            [
                new("Series", "IReadOnlyList<LineSeries>", "Empty", "Named numeric series plotted with Series1-4 colors."),
                new("Labels", "IReadOnlyList<string>?", "null", "Optional X-axis labels aligned with sample indices."),
                new("Width", "float", "480", "Plot surface width in logical pixels."),
                new("Height", "float", "240", "Plot surface height in logical pixels."),
                new("ShowArea", "bool", "true", "Fills a soft translucent area wash beneath each series."),
                new("ShowDots", "bool", "true", "Draws circular data markers that enlarge on hover."),
                new("ShowLegend", "bool", "true", "Renders toggleable series legend pills along the footer."),
            ],
            Guidance: "Click any legend pill to hide or isolate individual series; the Y-axis automatically rescales to the remaining visible lines.");

        var donutChartPlayground = new ComponentPlaygroundSpec(
            "DonutChart",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "Month",
                    Group: "Data",
                    Choices:
                    [
                        new("Month", "Month"),
                        new("Quarter", "Quarter"),
                        new("Teams", "Teams"),
                    ]),
                new PlaygroundKnob("Thickness", PlaygroundKnobKind.Number, 24, Group: "Ring", Min: 10, Max: 36, Step: 2, IsInteger: true),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 180, Group: "Ring", Min: 140, Max: 220, Step: 10, IsInteger: true),
                new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Ring"),
            ],
            (values, _) =>
            {
                string dataset = BatchCKnobString(values, "Dataset", "Month");
                int thickness = BatchCKnobInt(values, "Thickness", 24);
                int size = BatchCKnobInt(values, "Size", 180);
                bool showLegend = BatchCKnobBool(values, "ShowLegend", true);

                var (data, label) = dataset switch
                {
                    "Quarter" => (s_batchCDonutQuarter, "Q3 visits"),
                    "Teams" => (s_batchCDonutTeams, "Total seats"),
                    _ => (s_batchCDonutMonth, "Monthly visits"),
                };

                return new DonutChart
                {
                    Data = data,
                    CenterLabel = label,
                    Size = size,
                    Thickness = thickness,
                    ShowLegend = showLegend,
                };
            },
            values =>
            {
                string dataset = BatchCKnobString(values, "Dataset", "Month");
                int thickness = BatchCKnobInt(values, "Thickness", 24);
                int size = BatchCKnobInt(values, "Size", 180);
                bool showLegend = BatchCKnobBool(values, "ShowLegend", true);
                string label = dataset switch
                {
                    "Quarter" => "Q3 visits",
                    "Teams" => "Total seats",
                    _ => "Monthly visits",
                };

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <DonutChart Data="@_segments"
                                CenterLabel="{0}"
                                Size="{1}"
                                Thickness="{2}"
                                ShowLegend="{3}" />
                    """,
                    label,
                    size,
                    thickness,
                    showLegend ? "true" : "false");
            },
            values =>
            {
                string dataset = BatchCKnobString(values, "Dataset", "Month");
                int thickness = BatchCKnobInt(values, "Thickness", 24);
                int size = BatchCKnobInt(values, "Size", 180);
                bool showLegend = BatchCKnobBool(values, "ShowLegend", true);
                string label = dataset switch
                {
                    "Quarter" => "Q3 visits",
                    "Teams" => "Total seats",
                    _ => "Monthly visits",
                };

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new DonutChart
                    {{
                        CenterLabel = "{0}",
                        Data =
                        [
                            new("Search", 4820),
                            new("Direct", 2960),
                            new("Social", 1840),
                            new("Referral", 1210),
                        ],
                        Size = {1}f,
                        Thickness = {2}f,
                        ShowLegend = {3},
                    }};
                    """,
                    label,
                    size,
                    thickness,
                    showLegend ? "true" : "false");
            });

        map["donut-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Toggle segments",
                    "Segmented ring chart dividing a whole into parts with a centered summary and interactive legend hover/click highlighting.",
                    _ => new BatchCDonutChartDemo(),
                    """
                    new DonutChart
                    {
                        CenterLabel = "Monthly visits",
                        Data =
                        [
                            new("Search", 4820),
                            new("Direct", 2960),
                            new("Social", 1840),
                            new("Referral", 1210),
                            new("Email", 260),
                            new("Podcasts", 140),
                        ],
                        Size = 180f,
                        Thickness = 24f,
                        ShowLegend = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <DonutChart CenterLabel="Monthly visits"
                                Data="@_month"
                                Size="180"
                                Thickness="24"
                                ShowLegend="true" />

                    @code {
                        static readonly ChartDatum[] _month =
                        [
                            new("Search", 4820),
                            new("Direct", 2960),
                            new("Social", 1840),
                            new("Referral", 1210),
                            new("Email", 260),
                            new("Podcasts", 140),
                        ];
                    }
                    """,
                    Playground: donutChartPlayground),
                new ComponentDemoSection(
                    "Ring only",
                    "Hide the legend and tune Thickness and CenterValue for compact quota indicators.",
                    _ => new DonutChart
                    {
                        Size = 150f,
                        Thickness = 14f,
                        CenterValue = "84%",
                        CenterLabel = "Allocated",
                        ShowLegend = false,
                        Data =
                        [
                            new("Used", 84),
                            new("Free", 16),
                        ],
                    },
                    """
                    new DonutChart
                    {
                        Size = 150f,
                        Thickness = 14f,
                        CenterValue = "84%",
                        CenterLabel = "Allocated",
                        ShowLegend = false,
                        Data = [new("Used", 84), new("Free", 16)],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <DonutChart Size="150"
                                Thickness="14"
                                CenterValue="84%"
                                CenterLabel="Allocated"
                                ShowLegend="false"
                                Data="@(new ChartDatum[] { new("Used", 84), new("Free", 16) })" />
                    """),
            ],
            [
                new("Data", "IReadOnlyList<ChartDatum>", "Empty", "Ring segments with labels, numeric values, and optional colors."),
                new("Size", "float", "180", "Outer square diameter in logical pixels."),
                new("Thickness", "float", "24", "Ring stroke thickness in logical pixels."),
                new("CenterLabel", "string?", "null", "Subtitle displayed under the center value."),
                new("CenterValue", "string?", "Compact sum", "Override for the centered figure when no segment is focused."),
                new("ShowLegend", "bool", "true", "Shows the interactive percentage legend beside the ring."),
            ],
            Guidance: "Keep DonutChart to two through six segments so every arc remains readable and hover highlighting stays clear.");

        var gaugePlayground = new ComponentPlaygroundSpec(
            "Gauge",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 72, Group: "Reading", Min: 0, Max: 100, Step: 1, IsInteger: true),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Threshold",
                    Group: "Reading",
                    Choices:
                    [
                        new("Threshold", "Auto"),
                        new("Series1", "Accent"),
                        new("Success", "Success"),
                        new("Warning", "Warning"),
                        new("Danger", "Danger"),
                    ]),
                new PlaygroundKnob(
                    "Label",
                    PlaygroundKnobKind.Text,
                    "Disk usage",
                    Group: "Labels & Geometry",
                    Presets: ["Disk usage", "Cluster Load", "Memory", "Health score"]),
                new PlaygroundKnob(
                    "Unit",
                    PlaygroundKnobKind.Text,
                    "%",
                    Group: "Labels & Geometry",
                    Presets: ["%", " ms", " GB", ""]),
                new PlaygroundKnob("StrokeWidth", PlaygroundKnobKind.Number, 14, Group: "Labels & Geometry", Min: 8, Max: 22, Step: 2, IsInteger: true),
            ],
            (values, _) => new BatchCGaugePlaygroundView
            {
                Value = BatchCKnobDouble(values, "Value", 72),
                Tone = BatchCKnobString(values, "Tone", "Threshold"),
                Label = BatchCKnobString(values, "Label", "Disk usage"),
                Unit = BatchCKnobString(values, "Unit", "%"),
                StrokeWidth = (float)BatchCKnobInt(values, "StrokeWidth", 14),
            },
            values =>
            {
                int val = BatchCKnobInt(values, "Value", 72);
                string tone = BatchCKnobString(values, "Tone", "Threshold");
                string label = BatchCKnobString(values, "Label", "Disk usage");
                string unit = BatchCKnobString(values, "Unit", "%");
                int stroke = BatchCKnobInt(values, "StrokeWidth", 14);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append($"<Gauge Value=\"{val}\" Min=\"0\" Max=\"100\"");
                if (!string.IsNullOrEmpty(label))
                {
                    sb.Append($" Label=\"{BatchCEscapeAttr(label)}\"");
                }
                if (!string.IsNullOrEmpty(unit))
                {
                    sb.Append($" Unit=\"{BatchCEscapeAttr(unit)}\"");
                }
                if (stroke != 14)
                {
                    sb.Append($" StrokeWidth=\"{stroke}\"");
                }
                if (tone is "Success" or "Warning" or "Danger")
                {
                    sb.Append($" FillColor=\"@ArcTheme.Tokens.{tone}\"");
                }
                else if (tone == "Threshold")
                {
                    string resolved = val >= 85 ? "Danger" : val >= 60 ? "Warning" : "Success";
                    sb.Append($" FillColor=\"@ArcTheme.Tokens.{resolved}\"");
                }
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                int val = BatchCKnobInt(values, "Value", 72);
                string tone = BatchCKnobString(values, "Tone", "Threshold");
                string label = BatchCKnobString(values, "Label", "Disk usage");
                string unit = BatchCKnobString(values, "Unit", "%");
                int stroke = BatchCKnobInt(values, "StrokeWidth", 14);

                var sb = new StringBuilder();
                sb.AppendLine("new Gauge");
                sb.AppendLine("{");
                sb.AppendLine($"    Value = {val},");
                sb.AppendLine("    Min = 0,");
                sb.AppendLine("    Max = 100,");
                if (!string.IsNullOrEmpty(label))
                {
                    sb.AppendLine($"    Label = \"{BatchCEscapeCSharp(label)}\",");
                }
                if (!string.IsNullOrEmpty(unit))
                {
                    sb.AppendLine($"    Unit = \"{BatchCEscapeCSharp(unit)}\",");
                }
                sb.AppendLine("    Size = 180f,");
                sb.AppendLine($"    StrokeWidth = {stroke}f,");
                if (tone is "Success" or "Warning" or "Danger")
                {
                    sb.AppendLine($"    FillColor = ArcTheme.Tokens.{tone},");
                }
                else if (tone == "Threshold")
                {
                    string resolved = val >= 85 ? "Danger" : val >= 60 ? "Warning" : "Success";
                    sb.AppendLine($"    FillColor = ArcTheme.Tokens.{resolved},");
                }
                sb.Append("};");
                return sb.ToString();
            });

        map["gauge"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Thresholds",
                    "220-degree radial arc gauge with MotionValue spring sweep. Drag the Value slider in the Playground to watch the arc and readout sweep live across Healthy, Filling up, and Critical bands.",
                    _ => new BatchCGaugeDemo(),
                    """
                    var tokens = ArcTheme.Tokens;
                    Color fill = value >= 85 ? tokens.Danger
                        : value >= 60 ? tokens.Warning
                        : tokens.Success;

                    new Gauge
                    {
                        Value = 72,
                        Min = 0,
                        Max = 100,
                        Label = "Disk usage",
                        Unit = "%",
                        Size = 180f,
                        StrokeWidth = 14f,
                        FillColor = fill,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Gauge Value="@_value.Value"
                           Min="0"
                           Max="100"
                           Label="Disk usage"
                           Unit="%"
                           Size="180"
                           StrokeWidth="14"
                           FillColor="@ResolveBand(_value.Value)" />

                    @code {
                        readonly State<double> _value = new(72);

                        static Color ResolveBand(double v) => v >= 85
                            ? ArcTheme.Tokens.Danger
                            : v >= 60 ? ArcTheme.Tokens.Warning : ArcTheme.Tokens.Success;
                    }
                    """,
                    Playground: gaugePlayground),
                new ComponentDemoSection(
                    "Custom range",
                    "Set Min and Max to map arbitrary bounded scores such as a 300–850 health score onto the full arc sweep.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-center gap-2",
                        Children =
                        [
                            new Gauge
                            {
                                Value = 640,
                                Min = 300,
                                Max = 850,
                                Label = "Health score",
                                Size = 180f,
                                StrokeWidth = 14f,
                            },
                            new UIText("640 of 850") { Class = "text-xs text-muted tabular-nums" },
                        ],
                    },
                    """
                    new Gauge
                    {
                        Label = "Health score",
                        Value = 640,
                        Min = 300,
                        Max = 850,
                        Size = 180f,
                        StrokeWidth = 14f,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Gauge Label="Health score"
                           Value="640"
                           Min="300"
                           Max="850"
                           Size="180"
                           StrokeWidth="14" />
                    """),
                new ComponentDemoSection(
                    "Multi-metric telemetry cluster",
                    "Combine multiple Gauge instances with semantic FillColor tokens and interactive threshold presets.",
                    _ => new BatchCGaugeClusterDemo(),
                    """
                    var tokens = ArcTheme.Tokens;
                    new Gauge { Value = 42, Max = 100, Label = "CPU", Unit = "%", Size = 140f, FillColor = tokens.Success };
                    new Gauge { Value = 78, Max = 100, Label = "Memory", Unit = "%", Size = 140f, FillColor = tokens.Warning };
                    new Gauge { Value = 184, Max = 250, Label = "P99 Latency", Unit = "ms", Size = 140f, FillColor = tokens.Series2 };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center justify-center gap-5">
                        <Gauge Value="42" Max="100" Label="CPU" Unit="%" Size="136" StrokeWidth="11" FillColor="@ArcTheme.Tokens.Success" />
                        <Gauge Value="78" Max="100" Label="Memory" Unit="%" Size="136" StrokeWidth="11" FillColor="@ArcTheme.Tokens.Warning" />
                        <Gauge Value="184" Max="250" Label="P99 Latency" Unit="ms" Size="136" StrokeWidth="11" FillColor="@ArcTheme.Tokens.Series2" />
                    </div>
                    """),
            ],
            [
                new("Value", "double", "0", "Current reading clamped between Min and Max; animates smoothly via MotionValue."),
                new("Min", "double", "0", "Minimum scale bound."),
                new("Max", "double", "100", "Maximum scale bound."),
                new("Label", "string?", "null", "Short caption centered below the value."),
                new("Unit", "string?", "null", "Unit suffix displayed inline beside the value."),
                new("Size", "float", "180", "Square bounding box size in logical pixels."),
                new("StrokeWidth", "float", "14", "Arc stroke thickness in logical pixels."),
                new("FillColor", "Color?", "Series1", "Optional progress arc color; defaults to theme Series1."),
            ],
            Guidance: "Pair Gauge with semantic Success / Warning / Danger thresholds whenever a bounded reading has operational limits such as disk, CPU, or quota usage.");
    }

    // -------------------------------------------------------------------------
    // 4. Tables: table, code-block, json-viewer, tree-view
    // -------------------------------------------------------------------------

    private const string BatchCCodeSnippetAwaui = """
        @using AwA.Arc

        <Card Elevated="true">
            <CardHeader>
                <CardTitle>Deployment telemetry</CardTitle>
                <CardDescription>Live OKLCH surfaces with harmonic spring motion.</CardDescription>
            </CardHeader>
            <CardContent>
                <Gauge Value="@_load.Value" Label="Disk usage" Unit="%" />
            </CardContent>
        </Card>
        """;

    private const string BatchCCodeSnippetCSharp = """
        using AwA.Arc;
        using AwA.Arc.Themes.Corners;

        ArcControls.Register();
        ArcTheme.Register();
        ArcTheme.Attach(root);

        ArcTheme.Apply(t => t
            .Dark()
            .Accent(ArcAccentPreset.Violet)
            .Corners(ArcCornerStyle.Half));
        """;

    private const string BatchCCodeSnippetBash = "dotnet add package AwA.Arc";

    private const string BatchCWebhookJson = """
        {
          "id": "evt_1Q2w3E4r5T",
          "type": "invoice.paid",
          "created": 1735689600,
          "livemode": false,
          "data": {
            "customer": {
              "id": "cus_9s8d7f6g",
              "name": "Ada Lovelace",
              "email": "ada@example.com",
              "tags": ["vip", "beta", "annual"]
            },
            "lines": [
              { "description": "Pro plan", "amount": 4800, "quantity": 1 },
              { "description": "Additional seats", "amount": 1200, "quantity": 4 }
            ],
            "total": 9600,
            "currency": "usd",
            "discount": null
          }
        }
        """;

    private const string BatchCTokensJson = """
        {
          "package": "AwA.Arc",
          "version": "0.1.0",
          "theme": {
            "appearance": "light",
            "accent": "violet",
            "oklch": { "l": 0.56, "c": 0.25, "h": 284 }
          },
          "series": ["#7747ff", "#3b82f6", "#0db879", "#f48120"],
          "motion": { "level": "full", "reducedFallback": true, "customEasing": null }
        }
        """;

    private const string BatchCDeployJson = """
        {
          "deploymentId": "dep_01J9ARC",
          "status": "succeeded",
          "durationMs": 4820,
          "regions": ["us-east-1", "eu-west-1", "ap-northeast-1"],
          "checks": { "a11y": true, "aot": true, "warnings": 0 }
        }
        """;

    private static readonly TreeNodeItem[] s_batchCDocsTree =
    [
        new("docs", "docs", ArcIcons.Folder,
        [
            new("getting-started", "getting-started.md", ArcIcons.FileText),
            new("tokens", "design-tokens.md", ArcIcons.FileText),
            new("components", "components", ArcIcons.Folder,
            [
                new("gauge-doc", "gauge.md", ArcIcons.FileText),
                new("table-doc", "table.md", ArcIcons.FileText),
                new("text-reveal-doc", "text-reveal.md", ArcIcons.FileText),
            ]),
        ]),
    ];

    private static void RegisterTables(Dictionary<string, ComponentPageSpec> map)
    {
        var tablePlayground = new ComponentPlaygroundSpec(
            "Table",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "Projects",
                    Group: "Data",
                    Choices:
                    [
                        new("Projects", "Projects"),
                        new("Services", "Services"),
                    ]),
                new PlaygroundKnob("Striped", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("Hoverable", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            ],
            (values, _) => new BatchCTableDemo
            {
                Dataset = BatchCKnobString(values, "Dataset", "Projects"),
                Striped = BatchCKnobBool(values, "Striped", true),
                Hoverable = BatchCKnobBool(values, "Hoverable", true),
            },
            values =>
            {
                bool striped = BatchCKnobBool(values, "Striped", true);
                bool hoverable = BatchCKnobBool(values, "Hoverable", true);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <Table Columns="@_columns"
                           Rows="@_rows"
                           Striped="{0}"
                           Hoverable="{1}"
                           SelectedIndex="@_selected.Value"
                           SelectedIndexChanged="@(i => _selected.Value = i)" />
                    """,
                    striped ? "true" : "false",
                    hoverable ? "true" : "false");
            },
            values =>
            {
                bool striped = BatchCKnobBool(values, "Striped", true);
                bool hoverable = BatchCKnobBool(values, "Hoverable", true);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new Table
                    {{
                        Striped = {0},
                        Hoverable = {1},
                        Columns =
                        [
                            new("Project", "project"),
                            new("Owner", "owner"),
                            new("Status", "status", Sortable: false),
                            new("Budget", "budget", AlignRight: true),
                        ],
                        Rows = rows,
                        SelectedIndex = selected,
                        SelectedIndexChanged = i => selected = i,
                    }};
                    """,
                    striped ? "true" : "false",
                    hoverable ? "true" : "false");
            });

        map["table"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Projects",
                    "Click any sortable header to cycle ascending/descending/none, or click a row to select it. Custom Badge pills slot directly into CellNodes.",
                    _ => new BatchCTableDemo(),
                    """
                    new Table
                    {
                        Striped = true,
                        Columns =
                        [
                            new("Project", "project"),
                            new("Owner", "owner"),
                            new("Status", "status", Sortable: false),
                            new("Budget", "budget", AlignRight: true),
                        ],
                        Rows =
                        [
                            new("atlas", new Dictionary<string, string>
                            {
                                ["project"] = "Atlas redesign",
                                ["owner"] = "Mina Park",
                                ["status"] = "Active",
                                ["budget"] = "42000",
                            }),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Table Columns="@_columns"
                           Rows="@_rows"
                           Striped="true"
                           Hoverable="true"
                           SelectedIndex="@_selected.Value"
                           SelectedIndexChanged="@(idx => _selected.Value = idx)" />

                    @code {
                        readonly State<int> _selected = new(0);
                    }
                    """,
                    Playground: tablePlayground),
                new ComponentDemoSection(
                    "Empty state",
                    "Customize EmptyText when a filtered query returns zero rows.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[560px]",
                        Children =
                        [
                            new Table
                            {
                                Columns =
                                [
                                    new("Deployment", "name"),
                                    new("Commit", "commit"),
                                    new("Duration", "duration", AlignRight: true),
                                ],
                                Rows = [],
                                EmptyText = "No deployments match the current filter.",
                            },
                        ],
                    },
                    """
                    new Table
                    {
                        Columns = [new("Deployment", "name"), new("Commit", "commit"), new("Duration", "duration", AlignRight: true)],
                        Rows = [],
                        EmptyText = "No deployments match the current filter.",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Table Columns="@_columns"
                           Rows="@Array.Empty<TableRow>()"
                           EmptyText="No deployments match the current filter." />
                    """),
            ],
            [
                new("Columns", "IReadOnlyList<TableColumn>", "Empty", "Column definitions specifying Header, Key, AlignRight, and Sortable."),
                new("Rows", "IReadOnlyList<TableRow>", "Empty", "Row data containing string Cells and optional custom CellNodes."),
                new("Striped", "bool", "false", "Applies subtle alternating surface tint to odd rows."),
                new("Hoverable", "bool", "true", "Highlights rows on pointer hover."),
                new("SelectedIndex", "int?", "null", "Controlled selected row index (based on original Rows order)."),
                new("SelectedIndexChanged", "Action<int>?", "null", "Invoked when a row is clicked."),
                new("EmptyText", "string", "\"No rows to display.\"", "Fallback message displayed when Rows is empty."),
            ],
            Guidance: "Right-align numeric columns with AlignRight = true so decimal points and magnitudes scan cleanly down the column.");

        var codeBlockPlayground = new ComponentPlaygroundSpec(
            "CodeBlock",
            [
                new PlaygroundKnob(
                    "Snippet",
                    PlaygroundKnobKind.Choice,
                    "Awaui",
                    Group: "Source",
                    Choices:
                    [
                        new("Awaui", ".awaui"),
                        new("CSharp", "C#"),
                        new("Bash", "Bash"),
                    ]),
                new PlaygroundKnob("ShowLineNumbers", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("ShowCopyButton", PlaygroundKnobKind.Switch, true, Group: "Display"),
            ],
            (values, toasts) =>
            {
                string snippetKey = BatchCKnobString(values, "Snippet", "Awaui");
                bool showLines = BatchCKnobBool(values, "ShowLineNumbers", true);
                bool showCopy = BatchCKnobBool(values, "ShowCopyButton", true);

                var (fileName, lang, code) = snippetKey switch
                {
                    "CSharp" => ("ArcSetup.cs", "csharp", BatchCCodeSnippetCSharp),
                    "Bash" => ((string?)null, "bash", BatchCCodeSnippetBash),
                    _ => ("TelemetryCard.awaui", "awaui", BatchCCodeSnippetAwaui),
                };

                return new Div
                {
                    Class = "w-full max-w-[620px]",
                    Children =
                    [
                        new CodeBlock
                        {
                            FileName = fileName,
                            Language = lang,
                            Code = code,
                            ShowLineNumbers = showLines,
                            ShowCopyButton = showCopy,
                            OnCopy = _ => toasts.Show("Code copied", $"{fileName ?? lang} copied to clipboard.", ToastTone.Success),
                        },
                    ],
                };
            },
            values =>
            {
                string snippetKey = BatchCKnobString(values, "Snippet", "Awaui");
                bool showLines = BatchCKnobBool(values, "ShowLineNumbers", true);
                bool showCopy = BatchCKnobBool(values, "ShowCopyButton", true);
                var (fileName, lang) = snippetKey switch
                {
                    "CSharp" => ("ArcSetup.cs", "csharp"),
                    "Bash" => ((string?)null, "bash"),
                    _ => ("TelemetryCard.awaui", "awaui"),
                };

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<CodeBlock");
                if (fileName is not null)
                {
                    sb.Append($" FileName=\"{fileName}\"");
                }
                sb.Append($" Language=\"{lang}\"");
                sb.Append($" ShowLineNumbers=\"{(showLines ? "true" : "false")}\"");
                sb.Append($" ShowCopyButton=\"{(showCopy ? "true" : "false")}\"");
                sb.Append(" Code=\"@_source\" />");
                return sb.ToString();
            },
            values =>
            {
                string snippetKey = BatchCKnobString(values, "Snippet", "Awaui");
                bool showLines = BatchCKnobBool(values, "ShowLineNumbers", true);
                bool showCopy = BatchCKnobBool(values, "ShowCopyButton", true);
                var (fileName, lang) = snippetKey switch
                {
                    "CSharp" => ("ArcSetup.cs", "csharp"),
                    "Bash" => ((string?)null, "bash"),
                    _ => ("TelemetryCard.awaui", "awaui"),
                };

                var sb = new StringBuilder();
                sb.AppendLine("new CodeBlock");
                sb.AppendLine("{");
                if (fileName is not null)
                {
                    sb.AppendLine($"    FileName = \"{fileName}\",");
                }
                sb.AppendLine($"    Language = \"{lang}\",");
                sb.AppendLine($"    ShowLineNumbers = {(showLines ? "true" : "false")},");
                sb.AppendLine($"    ShowCopyButton = {(showCopy ? "true" : "false")},");
                sb.AppendLine("    Code = source,");
                sb.AppendLine("    OnCopy = text => CopyToClipboard(text),");
                sb.Append("};");
                return sb.ToString();
            });

        map["code-block"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Framed monospace viewer with file badge, language pill, tabular line number gutter, and animated copy confirmation.",
                    toasts => new Div
                    {
                        Class = "w-full max-w-[640px]",
                        Children =
                        [
                            new CodeBlock
                            {
                                FileName = "ArcSetup.cs",
                                Language = "csharp",
                                ShowLineNumbers = true,
                                ShowCopyButton = true,
                                OnCopy = _ => toasts.Show("Code copied", "ArcSetup.cs copied to clipboard.", ToastTone.Success),
                                Code = BatchCCodeSnippetCSharp,
                            },
                        ],
                    },
                    """
                    new CodeBlock
                    {
                        FileName = "ArcSetup.cs",
                        Language = "csharp",
                        Code = "ArcTheme.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet));",
                        ShowLineNumbers = true,
                        ShowCopyButton = true,
                        OnCopy = text => CopyToClipboard(text),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <CodeBlock FileName="TelemetryCard.awaui"
                               Language="awaui"
                               ShowLineNumbers="true"
                               ShowCopyButton="true"
                               Code="@_source"
                               OnCopy="@HandleCopy" />
                    """,
                    Playground: codeBlockPlayground),
                new ComponentDemoSection(
                    "Minimal command bar",
                    "Disable line numbers for single-line CLI commands while preserving one-click copy feedback.",
                    toasts => new Div
                    {
                        Class = "w-full max-w-[520px]",
                        Children =
                        [
                            new CodeBlock
                            {
                                Language = "bash",
                                ShowLineNumbers = false,
                                ShowCopyButton = true,
                                Code = BatchCCodeSnippetBash,
                                OnCopy = _ => toasts.Show("Copied command", BatchCCodeSnippetBash, ToastTone.Info),
                            },
                        ],
                    },
                    """
                    new CodeBlock
                    {
                        Language = "bash",
                        ShowLineNumbers = false,
                        Code = "dotnet add package AwA.Arc",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <CodeBlock Language="bash"
                               ShowLineNumbers="false"
                               Code="dotnet add package AwA.Arc" />
                    """),
            ],
            [
                new("Code", "string", "\"\"", "Source code string split into monospace lines."),
                new("Language", "string?", "null", "Optional language badge displayed in the header bar."),
                new("FileName", "string?", "null", "Optional filename shown with a FileCode icon in the header."),
                new("ShowLineNumbers", "bool", "true", "Displays a tabular-nums line number gutter."),
                new("ShowCopyButton", "bool", "true", "Renders the Copy button with timed Copied confirmation."),
                new("OnCopy", "Action<string>?", "null", "Invoked with the Code payload when the user clicks Copy."),
            ],
            Guidance: "Include FileName for multi-line source files and turn off ShowLineNumbers for single-line shell install commands.");

        var jsonViewerPlayground = new ComponentPlaygroundSpec(
            "JsonViewer",
            [
                new PlaygroundKnob(
                    "Payload",
                    PlaygroundKnobKind.Choice,
                    "Webhook",
                    Group: "Data",
                    Choices:
                    [
                        new("Webhook", "Webhook"),
                        new("Tokens", "Tokens"),
                        new("Deploy", "Deploy"),
                    ]),
                new PlaygroundKnob("InitialExpandDepth", PlaygroundKnobKind.Number, 2, Group: "Tree", Min: 1, Max: 4, Step: 1, IsInteger: true),
            ],
            (values, _) =>
            {
                string payloadKey = BatchCKnobString(values, "Payload", "Webhook");
                int depth = BatchCKnobInt(values, "InitialExpandDepth", 2);
                string json = payloadKey switch
                {
                    "Tokens" => BatchCTokensJson,
                    "Deploy" => BatchCDeployJson,
                    _ => BatchCWebhookJson,
                };

                return new Div
                {
                    Class = "w-full max-w-[580px]",
                    Children =
                    [
                        new JsonViewer
                        {
                            Key = $"{payloadKey}-{depth}",
                            Json = json,
                            InitialExpandDepth = depth,
                        },
                    ],
                };
            },
            values =>
            {
                int depth = BatchCKnobInt(values, "InitialExpandDepth", 2);
                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <JsonViewer Json="@_webhookJson" InitialExpandDepth="{0}" />
                    """,
                    depth);
            },
            values =>
            {
                int depth = BatchCKnobInt(values, "InitialExpandDepth", 2);
                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new JsonViewer
                    {{
                        InitialExpandDepth = {0},
                        Json = webhookPayloadJson,
                    }};
                    """,
                    depth);
            });

        map["json-viewer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Webhook payload",
                    "Interactive JsonDocument inspector with collapsible nodes, item counts, and syntax-colored primitives.",
                    _ => new BatchCJsonViewerDemo(),
                    """"
                    new JsonViewer
                    {
                        InitialExpandDepth = 2,
                        Json = """
                            {
                              "id": "evt_1Q2w3E4r5T",
                              "type": "invoice.paid",
                              "data": {
                                "customer": { "name": "Ada Lovelace", "tags": ["vip", "beta"] },
                                "total": 9600,
                                "discount": null
                              }
                            }
                            """,
                    };
                    """",
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <JsonViewer Json="@_webhookJson" InitialExpandDepth="2" />
                    """,
                    Playground: jsonViewerPlayground),
                new ComponentDemoSection(
                    "Malformed JSON error state",
                    "Gracefully catches JsonException and displays an inline danger diagnostic.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[520px]",
                        Children =
                        [
                            new JsonViewer
                            {
                                Json = "{ \"accent\": \"blue\", \"broken\": [1, 2, }",
                            },
                        ],
                    },
                    """
                    new JsonViewer { Json = "{ \"broken\": [1, 2, }" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <JsonViewer Json="@("{ \"broken\": [1, 2, }")" />
                    """),
            ],
            [
                new("Json", "string", "\"{}\"", "Raw JSON string parsed via System.Text.Json.JsonDocument."),
                new("InitialExpandDepth", "int", "2", "Tree nesting depth expanded automatically on initial render."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the viewer surface."),
            ],
            Guidance: "Set InitialExpandDepth to 1 or 2 for large webhook payloads so top-level keys stay scannable on load.");

        map["tree-view"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "File tree",
                    "Collapsible hierarchical navigation tree with Lucide icons, rotating chevrons, and accent selection highlight.",
                    _ => new BatchCTreeViewDemo(),
                    """
                    new TreeView
                    {
                        DefaultExpandedIds = ["src", "pickers"],
                        SelectedId = "color-picker",
                        Items =
                        [
                            new("src", "src/AwA.Arc", ArcIcons.Folder,
                            [
                                new("pickers", "Pickers", ArcIcons.Folder,
                                [
                                    new("calendar", "Calendar.cs", ArcIcons.FileCode),
                                    new("color-picker", "ColorPicker.cs", ArcIcons.FileCode),
                                ]),
                            ]),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <TreeView Items="@_items"
                              DefaultExpandedIds="@(new[] { "root", "pickers", "charts" })"
                              SelectedId="@_selected.Value"
                              SelectedIdChanged="@(id => _selected.Value = id)" />

                    @code {
                        readonly State<string> _selected = new("color-picker");
                    }
                    """),
                new ComponentDemoSection(
                    "Docs repository browser",
                    "Use TreeView in uncontrolled mode by omitting SelectedId for lightweight documentation sidebars.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[340px]",
                        Children =
                        [
                            new TreeView
                            {
                                Items = s_batchCDocsTree,
                                DefaultExpandedIds = ["docs", "components"],
                            },
                        ],
                    },
                    """
                    new TreeView
                    {
                        Items = docsItems,
                        DefaultExpandedIds = ["docs", "components"],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <TreeView Items="@_docsTree" DefaultExpandedIds="@(new[] { "docs", "components" })" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<TreeNodeItem>", "Empty", "Root tree items supporting recursive Children and Lucide Icon."),
                new("SelectedId", "string?", "null", "Controlled selected item Id. Leave null for uncontrolled mode."),
                new("SelectedIdChanged", "Action<string>?", "null", "Callback fired whenever a tree node is clicked."),
                new("DefaultExpandedIds", "IReadOnlyCollection<string>?", "null", "Item Ids expanded on initial render."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the tree panel."),
            ],
            Guidance: "Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.");
    }

    // -------------------------------------------------------------------------
    // 5. Activity: timeline, comment-thread
    // -------------------------------------------------------------------------

    private static void RegisterActivity(Dictionary<string, ComponentPageSpec> map)
    {
        map["timeline"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live stream",
                    "Chronological activity feed with tone-colored icon badges, vertical rail connectors, and live incoming updates.",
                    _ => new BatchCTimelineDemo(),
                    """
                    new Timeline
                    {
                        Items =
                        [
                            new("Ana Ruiz merged Checkout redesign into main", "PR #212 · Zero-downtime rollout complete.", "2 min ago", TimelineTone.Success, ArcIcons.CircleCheck),
                            new("Latency spike mitigated", "Scaled eu-west-1 to 10 replicas.", "18 min ago", TimelineTone.Warning, ArcIcons.TriangleAlert),
                            new("Theo Walsh opened Pricing page copy review", "PR #219 · Requested feedback from design.", "1 hour ago", TimelineTone.Accent, ArcIcons.Sparkles),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Timeline Items="@_items.Value" />

                    @code {
                        readonly State<IReadOnlyList<TimelineItem>> _items = new(new TimelineItem[]
                        {
                            new("Ana Ruiz merged Checkout redesign into main", "PR #212 · Rolled out to all edge clusters.", "2 min ago", TimelineTone.Success, ArcIcons.CircleCheck),
                            new("Latency spike mitigated", "Autoscaler expanded eu-west-1 worker pool.", "18 min ago", TimelineTone.Warning, ArcIcons.TriangleAlert),
                            new("Theo Walsh opened Pricing page copy review", "PR #219 · Requested review from Mina Park.", "1 hour ago", TimelineTone.Accent, ArcIcons.Sparkles),
                        });
                    }
                    """),
                new ComponentDemoSection(
                    "Minimal dot rail",
                    "Omit Icon to render crisp tone-coded circular dots along the timeline rail.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[460px] rounded-panel border border-border bg-surface p-5 shadow-resting",
                        Children =
                        [
                            new Timeline
                            {
                                Items =
                                [
                                    new("Build queued", Timestamp: "10:02", Tone: TimelineTone.Default),
                                    new("Compilation succeeded", Timestamp: "10:03", Tone: TimelineTone.Accent),
                                    new("Smoke test failed on shard 2", Timestamp: "10:04", Tone: TimelineTone.Danger),
                                    new("Retry passed", Timestamp: "10:06", Tone: TimelineTone.Success),
                                ],
                            },
                        ],
                    },
                    """
                    new Timeline
                    {
                        Items =
                        [
                            new("Build queued", Timestamp: "10:02", Tone: TimelineTone.Default),
                            new("Smoke test failed on shard 2", Timestamp: "10:04", Tone: TimelineTone.Danger),
                            new("Retry passed", Timestamp: "10:06", Tone: TimelineTone.Success),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Timeline Items="@(new TimelineItem[]
                    {
                        new("Build queued", Timestamp: "10:02", Tone: TimelineTone.Default),
                        new("Compilation succeeded", Timestamp: "10:03", Tone: TimelineTone.Accent),
                        new("Smoke test failed on shard 2", Timestamp: "10:04", Tone: TimelineTone.Danger),
                        new("Retry passed", Timestamp: "10:06", Tone: TimelineTone.Success),
                    })" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<TimelineItem>", "Empty", "Ordered chronological entries with Title, Description, Timestamp, Tone, and optional Icon."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the timeline root."),
            ],
            Guidance: "Order Timeline items newest-first for incident and deployment feeds, reserving Warning and Danger tones for events that need immediate attention.");

        map["comment-thread"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Design review",
                    "Nested conversation feed with initials avatars and live inline reply composer. Click Reply on any comment to append a live response.",
                    toasts => new BatchCCommentThreadDemo { Toasts = toasts },
                    """
                    new CommentThread
                    {
                        Comments =
                        [
                            new("c1", "Mina Park", "2h", "The new headline reads well. Can we tighten the subhead to a single line on mobile?",
                                Replies:
                                [
                                    new("c2", "Theo Walsh", "1h", "Yes, trimming it to \"Ship calmer interfaces.\" Pushing in a few minutes."),
                                    new("c3", "Ana Ruiz", "45m", "Checked it at 375px, it fits on one line now."),
                                ]),
                        ],
                        OnReply = (parentId, body) => AppendReply(parentId, body),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <CommentThread Comments="@_comments.Value" OnReply="@HandleReply" />
                    """),
                new ComponentDemoSection(
                    "Settled thread",
                    "Compact review thread showing a resolved spacing discussion between two teammates.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[520px] rounded-panel border border-border bg-surface p-5 shadow-resting",
                        Children =
                        [
                            new CommentThread
                            {
                                Comments =
                                [
                                    new("r1", "Theo Walsh", "Sep 18", "The gap between plans feels tight at 1024px.",
                                        Replies:
                                        [
                                            new("r2", "Mina Park", "Sep 18", "Bumped it to 24px, take a look."),
                                        ]),
                                    new("r3", "Theo Walsh", "Sep 19", "Perfect, thanks!"),
                                ],
                            },
                        ],
                    },
                    """
                    new CommentThread
                    {
                        Comments =
                        [
                            new("r1", "Theo Walsh", "Sep 18", "The gap between plans feels tight at 1024px.",
                                Replies: [new("r2", "Mina Park", "Sep 18", "Bumped it to 24px, take a look.")]),
                            new("r3", "Theo Walsh", "Sep 19", "Perfect, thanks!"),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <CommentThread Comments="@_settledComments" />
                    """),
            ],
            [
                new("Comments", "IReadOnlyList<CommentItem>", "Empty", "Top-level comment items with recursive Replies lists."),
                new("OnReply", "Action<string, string>?", "null", "Invoked with (parentCommentId, replyBody) when a user submits an inline reply."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the thread container."),
            ],
            Guidance: "Keep nesting shallow (one reply level for most design reviews) so inline composers remain wide and legible.");
    }

    // -------------------------------------------------------------------------
    // 6. Media: carousel, image-compare
    // -------------------------------------------------------------------------

    private static void RegisterMedia(Dictionary<string, ComponentPageSpec> map)
    {
        var carouselPlayground = new ComponentPlaygroundSpec(
            "Carousel",
            [
                new PlaygroundKnob("ShowArrows", PlaygroundKnobKind.Switch, true, Group: "Navigation"),
                new PlaygroundKnob("ShowDots", PlaygroundKnobKind.Switch, true, Group: "Navigation"),
            ],
            (values, _) => new BatchCCarouselDemo
            {
                ShowArrows = BatchCKnobBool(values, "ShowArrows", true),
                ShowDots = BatchCKnobBool(values, "ShowDots", true),
            },
            values =>
            {
                bool showArrows = BatchCKnobBool(values, "ShowArrows", true);
                bool showDots = BatchCKnobBool(values, "ShowDots", true);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <Carousel ShowArrows="{0}"
                              ShowDots="{1}"
                              CurrentIndex="@_index.Value"
                              CurrentIndexChanged="@(i => _index.Value = i)"
                              Slides="@_slides" />
                    """,
                    showArrows ? "true" : "false",
                    showDots ? "true" : "false");
            },
            values =>
            {
                bool showArrows = BatchCKnobBool(values, "ShowArrows", true);
                bool showDots = BatchCKnobBool(values, "ShowDots", true);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new Carousel
                    {{
                        ShowArrows = {0},
                        ShowDots = {1},
                        Slides =
                        [
                            SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
                            SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
                            SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
                        ],
                    }};
                    """,
                    showArrows ? "true" : "false",
                    showDots ? "true" : "false");
            });

        map["carousel"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Slides",
                    "Slide viewport supporting prev/next circular buttons, pill dot indicators, and Left/Right arrow keyboard navigation.",
                    _ => new BatchCCarouselDemo(),
                    """
                    new Carousel
                    {
                        ShowArrows = true,
                        ShowDots = true,
                        Slides =
                        [
                            SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
                            SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
                            SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Carousel ShowArrows="true"
                              ShowDots="true"
                              CurrentIndex="@_index.Value"
                              CurrentIndexChanged="@(i => _index.Value = i)"
                              Slides="@_slides" />

                    @code {
                        readonly State<int> _index = new(0);
                    }
                    """,
                    Playground: carouselPlayground),
                new ComponentDemoSection(
                    "Dot-only slide switcher",
                    "Set ShowArrows = false for a cleaner card deck navigated via dots or keyboard arrows.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[460px]",
                        Children =
                        [
                            new Carousel
                            {
                                ShowArrows = false,
                                ShowDots = true,
                                Slides =
                                [
                                    CarouselSlide("01", "Light & Dark Surfaces", "Layered Background, Surface, SurfaceRaised, and SurfaceMuted planes.", ArcIcons.SunMoon),
                                    CarouselSlide("02", "Zero-Jank Motion", "Spring curves honor Full, Reduced, and Off motion preferences.", ArcIcons.Sparkles),
                                    CarouselSlide("03", "Tailwind v4 Tokens", "Direct CSS custom property binding across every Arc component.", ArcIcons.Layers),
                                ],
                            },
                        ],
                    },
                    """
                    new Carousel
                    {
                        ShowArrows = false,
                        ShowDots = true,
                        Slides = [slide1, slide2, slide3],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Carousel ShowArrows="false" ShowDots="true" Slides="@_slides" />
                    """),
            ],
            [
                new("Slides", "NodeList?", "null", "Collection of slide Nodes displayed one at a time."),
                new("CurrentIndex", "int?", "null", "Controlled active slide index. Leave null for uncontrolled mode."),
                new("DefaultIndex", "int", "0", "Initial slide index when uncontrolled."),
                new("CurrentIndexChanged", "Action<int>?", "null", "Callback fired whenever the slide changes."),
                new("ShowArrows", "bool", "true", "Displays floating previous/next circular chevron controls."),
                new("ShowDots", "bool", "true", "Displays pill progress indicators beneath the viewport."),
            ],
            Guidance: "Keep Carousel slides self-contained and focusable so Left/Right arrow navigation works smoothly without stealing scroll.");

        var imageComparePlayground = new ComponentPlaygroundSpec(
            "ImageCompare",
            [
                new PlaygroundKnob(
                    "BeforeLabel",
                    PlaygroundKnobKind.Text,
                    "Wireframe",
                    Group: "Labels",
                    Presets: ["Wireframe", "Original", "Before"]),
                new PlaygroundKnob(
                    "AfterLabel",
                    PlaygroundKnobKind.Text,
                    "Arc Surface",
                    Group: "Labels",
                    Presets: ["Arc Surface", "Enhanced", "After"]),
                new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 260, Group: "Frame", Min: 180, Max: 320, Step: 20, IsInteger: true),
            ],
            (values, _) =>
            {
                string beforeLabel = BatchCKnobString(values, "BeforeLabel", "Wireframe");
                string afterLabel = BatchCKnobString(values, "AfterLabel", "Arc Surface");
                float height = (float)BatchCKnobInt(values, "Height", 260);

                return new Div
                {
                    Class = "w-full max-w-[600px]",
                    Children =
                    [
                        new ImageCompare
                        {
                            BeforeLabel = beforeLabel,
                            AfterLabel = afterLabel,
                            InitialPosition = 0.52,
                            Height = height,
                            Before = BuildCompareWireframe(),
                            After = BuildCompareStyled(),
                        },
                    ],
                };
            },
            values =>
            {
                string beforeLabel = BatchCKnobString(values, "BeforeLabel", "Wireframe");
                string afterLabel = BatchCKnobString(values, "AfterLabel", "Arc Surface");
                int height = BatchCKnobInt(values, "Height", 260);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <ImageCompare BeforeLabel="{0}"
                                  AfterLabel="{1}"
                                  InitialPosition="0.52"
                                  Height="{2}"
                                  Before="@_wireframeNode"
                                  After="@_styledNode" />
                    """,
                    BatchCEscapeAttr(beforeLabel),
                    BatchCEscapeAttr(afterLabel),
                    height);
            },
            values =>
            {
                string beforeLabel = BatchCKnobString(values, "BeforeLabel", "Wireframe");
                string afterLabel = BatchCKnobString(values, "AfterLabel", "Arc Surface");
                int height = BatchCKnobInt(values, "Height", 260);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new ImageCompare
                    {{
                        BeforeLabel = "{0}",
                        AfterLabel = "{1}",
                        InitialPosition = 0.52,
                        Height = {2}f,
                        Before = wireframeNode,
                        After = styledNode,
                    }};
                    """,
                    BatchCEscapeCSharp(beforeLabel),
                    BatchCEscapeCSharp(afterLabel),
                    height);
            });

        map["image-compare"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Before and after",
                    "Drag the handle or focus and press Left/Right arrow keys to compare two layered UI panels seamlessly.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[600px]",
                        Children =
                        [
                            new ImageCompare
                            {
                                BeforeLabel = "Wireframe",
                                AfterLabel = "Arc Surface",
                                InitialPosition = 0.52,
                                Height = 260f,
                                Before = BuildCompareWireframe(),
                                After = BuildCompareStyled(),
                            },
                        ],
                    },
                    """
                    new ImageCompare
                    {
                        BeforeLabel = "Wireframe",
                        AfterLabel = "Arc Surface",
                        InitialPosition = 0.52,
                        Height = 260f,
                        Before = wireframeNode,
                        After = styledNode,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ImageCompare BeforeLabel="Wireframe"
                                  AfterLabel="Arc Surface"
                                  InitialPosition="0.52"
                                  Height="260"
                                  Before="@_wireframeNode"
                                  After="@_styledNode" />
                    """,
                    Playground: imageComparePlayground),
                new ComponentDemoSection(
                    "Light vs Dark contrast check",
                    "Compare fixed light and dark theme planes side-by-side in one split frame.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[600px]",
                        Children =
                        [
                            new ImageCompare
                            {
                                BeforeLabel = "Light Mode",
                                AfterLabel = "Dark Mode",
                                InitialPosition = 0.42,
                                Height = 190f,
                                Before = new Div
                                {
                                    Class = "flex h-full w-full items-center justify-center p-6",
                                    Style = "background-color: #FFFFFF; color: #0B0B0B;",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col items-center gap-2 rounded-[20px] border px-6 py-4",
                                            Style = "background-color: #F8F8F8; border-color: #E9E9E9;",
                                            Children =
                                            [
                                                new UIText("Crisp Daylight") { Class = "text-base font-semibold", Style = "color: #0B0B0B;" },
                                                new UIText("High-clarity surfaces with soft resting shadows") { Class = "text-xs", Style = "color: #585858;" },
                                            ],
                                        },
                                    ],
                                },
                                After = new Div
                                {
                                    Class = "flex h-full w-full items-center justify-center p-6",
                                    Style = "background-color: #141414; color: #F2F2F2;",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col items-center gap-2 rounded-[20px] border px-6 py-4",
                                            Style = "background-color: #1F1F1F; border-color: #2B2B2B;",
                                            Children =
                                            [
                                                new UIText("Low-Glare Dark") { Class = "text-base font-semibold", Style = "color: #F2F2F2;" },
                                                new UIText("Balanced OKLCH elevation with crisp dark borders") { Class = "text-xs", Style = "color: #B4B4B4;" },
                                            ],
                                        },
                                    ],
                                },
                            },
                        ],
                    },
                    """
                    new ImageCompare
                    {
                        BeforeLabel = "Light Mode",
                        AfterLabel = "Dark Mode",
                        InitialPosition = 0.42,
                        Height = 190f,
                        Before = lightPanel,
                        After = darkPanel,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ImageCompare BeforeLabel="Light Mode"
                                  AfterLabel="Dark Mode"
                                  InitialPosition="0.42"
                                  Height="190"
                                  Before="@_lightPanel"
                                  After="@_darkPanel" />
                    """),
            ],
            [
                new("Before", "Node?", "null", "Left-side clipped content node."),
                new("After", "Node?", "null", "Full-frame underlying right-side content node."),
                new("BeforeLabel", "string", "\"Before\"", "Corner pill badge text for the Before layer."),
                new("AfterLabel", "string", "\"After\"", "Corner pill badge text for the After layer."),
                new("InitialPosition", "double", "0.5", "Starting split ratio between 0.0 and 1.0."),
                new("Height", "float", "240", "Fixed frame height in logical pixels."),
            ],
            Guidance: "Give both Before and After identical framing and dimensions so dragging the divider reveals pixel-aligned differences.");
    }

    // -------------------------------------------------------------------------
    // 7. TextEffects: text-shimmer, text-reveal, text-morph
    // -------------------------------------------------------------------------

    private static void RegisterTextEffects(Dictionary<string, ComponentPageSpec> map)
    {
        var textShimmerPlayground = new ComponentPlaygroundSpec(
            "TextShimmer",
            [
                new PlaygroundKnob("IsActive", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob(
                    "Text",
                    PlaygroundKnobKind.Text,
                    "Reading 14 files...",
                    Group: "Content",
                    Presets:
                    [
                        "Reading 14 files...",
                        "Drafting a plan...",
                        "Synthesizing OKLCH palette...",
                        "Thinking through design constraints...",
                    ]),
                new PlaygroundKnob(
                    "Scale",
                    PlaygroundKnobKind.Choice,
                    "Heading",
                    Group: "Typography",
                    Choices:
                    [
                        new("Small", "Small"),
                        new("Body", "Body"),
                        new("Heading", "Heading"),
                        new("Display", "Display"),
                    ]),
            ],
            (values, _) =>
            {
                bool isActive = BatchCKnobBool(values, "IsActive", true);
                string text = BatchCKnobString(values, "Text", "Reading 14 files...");
                string scale = BatchCKnobString(values, "Scale", "Heading");
                string cls = scale switch
                {
                    "Small" => "text-xs font-medium",
                    "Body" => "text-sm font-medium",
                    "Display" => "text-2xl font-semibold tracking-tight",
                    _ => "text-lg font-semibold tracking-tight",
                };

                return new Div
                {
                    Class = "flex flex-col items-center gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2 shadow-resting",
                            Children =
                            [
                                new UISvg(isActive ? ArcIcons.Sparkles : ArcIcons.CircleCheck)
                                {
                                    Class = isActive
                                        ? "size-4 text-accent pointer-events-none shrink-0"
                                        : "size-4 text-success pointer-events-none shrink-0",
                                },
                                new TextShimmer { Text = text, IsActive = isActive, Class = cls },
                            ],
                        },
                        new UIText(isActive
                            ? "Automatically pauses when MotionLevel is Off"
                            : "Settled to steady foreground text (IsActive = false)")
                        {
                            Class = "text-xs text-muted",
                        },
                    ],
                };
            },
            values =>
            {
                bool isActive = BatchCKnobBool(values, "IsActive", true);
                string text = BatchCKnobString(values, "Text", "Reading 14 files...");
                string scale = BatchCKnobString(values, "Scale", "Heading");
                string cls = scale switch
                {
                    "Small" => "text-xs font-medium",
                    "Body" => "text-sm font-medium",
                    "Display" => "text-2xl font-semibold tracking-tight",
                    _ => "text-lg font-semibold tracking-tight",
                };
                string activeAttr = isActive ? string.Empty : " IsActive=\"false\"";

                return $"""
                    @using AwA.Arc

                    <TextShimmer Text="{BatchCEscapeAttr(text)}"{activeAttr} Class="{cls}" />
                    """;
            },
            values =>
            {
                bool isActive = BatchCKnobBool(values, "IsActive", true);
                string text = BatchCKnobString(values, "Text", "Reading 14 files...");
                string scale = BatchCKnobString(values, "Scale", "Heading");
                string cls = scale switch
                {
                    "Small" => "text-xs font-medium",
                    "Body" => "text-sm font-medium",
                    "Display" => "text-2xl font-semibold tracking-tight",
                    _ => "text-lg font-semibold tracking-tight",
                };

                var sb = new StringBuilder();
                sb.AppendLine("new TextShimmer");
                sb.AppendLine("{");
                sb.AppendLine($"    Text = \"{BatchCEscapeCSharp(text)}\",");
                if (!isActive)
                {
                    sb.AppendLine("    IsActive = false,");
                }
                sb.AppendLine($"    Class = \"{cls}\",");
                sb.Append("};");
                return sb.ToString();
            });

        map["text-shimmer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Status line",
                    "Show ongoing work with a calm light sweeping across the words. Automatically pauses when MotionLevel is Off.",
                    _ => new BatchCTextShimmerDemo(),
                    """
                    new TextShimmer
                    {
                        Text = "Reading 14 files...",
                        Class = "text-lg font-semibold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextShimmer Text="Reading 14 files..." Class="text-lg font-semibold tracking-tight" />
                    """,
                    Playground: textShimmerPlayground),
                new ComponentDemoSection(
                    "Changing and finishing",
                    "Advance through active agent steps with TextShimmer, then set IsActive = false to stop the sweeping highlight and settle to solid summary copy.",
                    _ => new BatchCTextShimmerDemo(),
                    """
                    new TextShimmer
                    {
                        Text = isFinished ? "Summary ready" : currentStep,
                        IsActive = !isFinished,
                        Class = "text-sm font-medium",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextShimmer Text="@(_finished.Value ? "Summary ready" : _steps[_index.Value])"
                                 IsActive="@(!_finished.Value)"
                                 Class="text-sm font-medium" />
                    """),
                new ComponentDemoSection(
                    "Typographic scale",
                    "Merge standard Tailwind typography classes via Class to adapt shimmer text to any slot.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Children =
                        [
                            new TextShimmer { Text = "Indexing workspace symbols...", Class = "text-xs text-secondary" },
                            new TextShimmer { Text = "Generating spring curves...", Class = "text-base font-medium" },
                            new TextShimmer { Text = "Building release bundle...", Class = "text-2xl font-semibold tracking-tight" },
                        ],
                    },
                    """
                    new TextShimmer { Text = "Indexing workspace symbols...", Class = "text-xs text-secondary" };
                    new TextShimmer { Text = "Building release bundle...", Class = "text-2xl font-semibold" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-3">
                        <TextShimmer Text="Indexing workspace symbols..." Class="text-xs text-secondary" />
                        <TextShimmer Text="Generating spring curves..." Class="text-base font-medium" />
                        <TextShimmer Text="Building release bundle..." Class="text-2xl font-semibold tracking-tight" />
                    </div>
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Text content rendered with the sweeping shimmer highlight."),
                new("IsActive", "bool", "true", "Runs the sweeping shimmer while true; settles to solid foreground text when false."),
                new("Class", "string?", "null", "Additional Tailwind classes for font size, weight, and tracking."),
            ],
            Guidance: "Keep shimmer status copy short and active ('Reading 14 files...', 'Drafting a plan...'), and swap back to steady text as soon as the task finishes.");

        var textRevealPlayground = new ComponentPlaygroundSpec(
            "TextReveal",
            [
                new PlaygroundKnob("StaggerMs", PlaygroundKnobKind.Number, 45, Group: "Timing", Min: 15, Max: 120, Step: 5, IsInteger: true),
                new PlaygroundKnob(
                    "Scale",
                    PlaygroundKnobKind.Choice,
                    "H1",
                    Group: "Typography",
                    Choices:
                    [
                        new("H1", "H1"),
                        new("H2", "H2"),
                        new("Paragraph", "Body"),
                    ]),
                new PlaygroundKnob(
                    "Text",
                    PlaygroundKnobKind.Text,
                    "Interfaces that feel considered from the first frame",
                    Group: "Content",
                    Presets:
                    [
                        "Interfaces that feel considered from the first frame",
                        "A paragraph reveals with a softer blur, word after word, and stays under half a second.",
                        "Calm typography enters with deliberate physical weight.",
                    ]),
            ],
            (values, _) => new BatchCTextRevealDemo
            {
                Text = BatchCKnobString(values, "Text", "Interfaces that feel considered from the first frame"),
                StaggerMs = BatchCKnobInt(values, "StaggerMs", 45),
                Scale = BatchCKnobString(values, "Scale", "H1"),
            },
            values =>
            {
                string text = BatchCKnobString(values, "Text", "Interfaces that feel considered from the first frame");
                int stagger = BatchCKnobInt(values, "StaggerMs", 45);
                string scale = BatchCKnobString(values, "Scale", "H1");
                string cls = scale switch
                {
                    "H2" => "text-xl font-semibold tracking-tight leading-snug",
                    "Paragraph" => "text-base font-normal leading-relaxed text-secondary",
                    _ => "text-2xl font-semibold tracking-tight leading-snug",
                };

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextReveal Text="{0}"
                                    ReplayKey="@_replay.Value"
                                    StaggerMs="{1}"
                                    Class="{2}" />
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _replay.Value++)">Replay</Button>
                    </div>
                    """,
                    BatchCEscapeAttr(text),
                    stagger,
                    cls);
            },
            values =>
            {
                string text = BatchCKnobString(values, "Text", "Interfaces that feel considered from the first frame");
                int stagger = BatchCKnobInt(values, "StaggerMs", 45);
                string scale = BatchCKnobString(values, "Scale", "H1");
                string cls = scale switch
                {
                    "H2" => "text-xl font-semibold tracking-tight leading-snug",
                    "Paragraph" => "text-base font-normal leading-relaxed text-secondary",
                    _ => "text-2xl font-semibold tracking-tight leading-snug",
                };

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new TextReveal
                    {{
                        Text = "{0}",
                        ReplayKey = replayCount,
                        StaggerMs = {1},
                        Class = "{2}",
                    }};
                    """,
                    BatchCEscapeCSharp(text),
                    stagger,
                    cls);
            });

        map["text-reveal"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Hero",
                    "Word-by-word 8px blur + rise stagger entrance driven by UIClock. Click Replay or adjust StaggerMs in the Playground to watch each word focus into place.",
                    _ => new BatchCTextRevealDemo(),
                    """
                    new TextReveal
                    {
                        Text = "Interfaces that feel considered from the first frame",
                        ReplayKey = replayCount,
                        StaggerMs = 45,
                        Class = "text-2xl font-semibold tracking-tight leading-snug",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextReveal Text="Interfaces that feel considered from the first frame"
                                    ReplayKey="@_replay.Value"
                                    StaggerMs="45"
                                    Class="text-2xl font-semibold tracking-tight leading-snug" />
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _replay.Value++)">Replay</Button>
                    </div>

                    @code {
                        readonly State<int> _replay = new(0);
                    }
                    """,
                    Playground: textRevealPlayground),
                new ComponentDemoSection(
                    "Paragraph",
                    "A paragraph reveals with a softer cadence, word after word, keeping the total stagger crisp and under half a second.",
                    _ => new BatchCTextRevealDemo
                    {
                        Text = "A paragraph reveals with a softer blur, word after word, and the whole stagger stays under half a second.",
                        StaggerMs = 28,
                        Scale = "Paragraph",
                    },
                    """
                    new TextReveal
                    {
                        Text = "A paragraph reveals with a softer blur, word after word, and the whole stagger stays under half a second.",
                        ReplayKey = replayCount,
                        StaggerMs = 28,
                        Class = "text-base font-normal leading-relaxed text-secondary",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextReveal Text="A paragraph reveals with a softer blur, word after word, and the whole stagger stays under half a second."
                                ReplayKey="@_replay.Value"
                                StaggerMs="28"
                                Class="text-base font-normal leading-relaxed text-secondary" />
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Copy tokenized by WordDiff and revealed word by word with 8px blur focus-in."),
                new("ReplayKey", "int", "0", "Increment this value to restart the word reveal animation."),
                new("StaggerMs", "int", "45", "Delay in milliseconds between consecutive revealed words (minimum 10)."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the wrapper."),
            ],
            Guidance: "Reserve TextReveal for hero headlines and onboarding leads that enter once. For status labels that update in place, use TextMorph.");

        map["text-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Status",
                    "Computes a word-level diff via WordDiff.Compute and softly highlights only inserted words in accent tint before settling.",
                    _ => new BatchCTextMorphDemo(),
                    """
                    new TextMorph
                    {
                        Text = currentHeadline,
                        Class = "text-2xl font-semibold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextMorph Text="@_statuses[_index.Value]" Class="text-2xl font-semibold tracking-tight" />
                        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@NextStatus">Next status</Button>
                    </div>

                    @code {
                        static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
                        readonly State<int> _index = new(0);
                        void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
                    }
                    """),
                new ComponentDemoSection(
                    "Prefix and suffix pricing",
                    "Keep the shared currency prefix and billing unit suffix pinned with Matching = TextMorphMatching.PrefixSuffix while only the price morphs in place.",
                    _ => new BatchCTextMorphPriceDemo(),
                    """
                    string[] prices = ["$12 / month", "$120 / year", "$10 / month"];

                    new TextMorph
                    {
                        Text = prices[index],
                        Matching = TextMorphMatching.PrefixSuffix,
                        Class = "text-2xl font-semibold tracking-tight tabular-nums",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-center gap-4">
                        <TextMorph Text="@_prices[_index.Value]"
                                   Matching="TextMorphMatching.PrefixSuffix"
                                   Class="text-2xl font-semibold tracking-tight tabular-nums" />
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@ChangePlan">Change plan</Button>
                    </div>

                    @code {
                        static readonly string[] _prices = ["$12 / month", "$120 / year", "$10 / month"];
                        readonly State<int> _index = new(0);
                        void ChangePlan(PointerEvent _) => _index.Update(v => (v + 1) % _prices.Length);
                    }
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Target string diffed against the previous value on update."),
                new("Matching", "TextMorphMatching", "Default", "Diff matching strategy; use PrefixSuffix to keep shared prefixes and suffixes pinned."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the text container."),
            ],
            Guidance: "Use TextMorph for concise single-line labels (deployment states, plan prices) that change while the user is watching.");
    }

    // -------------------------------------------------------------------------
    // 8. Docs pages: getting-started, design-tokens, motion-and-corners
    // -------------------------------------------------------------------------

    private static void RegisterDocs(Dictionary<string, ComponentPageSpec> map)
    {
        map["getting-started"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "AwA.Arc attaches computed OKLCH design tokens directly to your UIRoot. Try toggling live appearance, density, and toast feedback right here.",
                    toasts => new BatchCGettingStartedDemo { Toasts = toasts },
                    """
                    using AwA.Arc;
                    using AwAUI.UI;

                    public sealed class MyApp : Application
                    {
                        public override void Initialize()
                        {
                            ArcControls.Register();
                            ArcTheme.Register();
                        }

                        public override void OnFrameworkInitializationCompleted()
                        {
                            // Inside your root component:
                            // ArcTheme.Attach(Root);
                            // ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
                        }
                    }
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Card Elevated="true">
                        <CardHeader>
                            <CardTitle>Arc Runtime Connected</CardTitle>
                            <CardDescription>Every attached AwA.Arc component updates immediately when theme tokens change.</CardDescription>
                        </CardHeader>
                        <CardFooter>
                            <Button Variant="ButtonVariant.Primary" OnClick="@(_ => ArcTheme.Apply(t => t.Dark(!_isDark)))">
                                Toggle appearance
                            </Button>
                        </CardFooter>
                    </Card>
                    """),
                new ComponentDemoSection(
                    "Fluent theme presets",
                    "Apply coordinated light/dark mode, accent presets, compact density, and corner styles in a single ArcTheme.Apply call.",
                    _ => new BatchCThemePresetsDemo(),
                    """
                    // Switch theme anywhere at runtime:
                    ArcTheme.Apply(t => t
                        .Dark(true)
                        .Accent(ArcAccentPreset.Violet)
                        .Compact(false));
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-2">
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Violet)))">Violet</Button>
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue)))">Blue</Button>
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Green)))">Green</Button>
                    </div>
                    """),
            ],
            [
                new("ArcControls.Register()", "void", "Required", "Registers AwA.Arc's bundled Tailwind v4 utility and animation sheet."),
                new("ArcTheme.Register()", "void", "Required", "Ensures Arc theme stylesheet registration before mounting UI."),
                new("ArcTheme.Attach(UIRoot)", "void", "Required", "Binds a UIRoot so theme mutations push --arc-* CSS custom properties automatically."),
                new("ArcTheme.Apply(Action<ArcThemeBuilder>)", "ArcThemeState", "Default", "Updates appearance, accent preset/seed, density, motion, and corner factor globally."),
                new("ArcTheme.Tokens", "ArcDesignTokens", "Reactive", "Subscribes a Component's Build() to live computed colors, radii, and shadows."),
            ],
            Guidance: "Call ArcControls.Register() and ArcTheme.Register() inside Application.Initialize(), then attach your UIRoot once on mount.");

        map["design-tokens"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Live semantic OKLCH token swatches read reactively from ArcTheme.Tokens. Switch accents or light/dark mode below to watch every swatch recompute.",
                    _ => new BatchCDesignTokensDemo(),
                    """
                    // Inside any Component.Build() — automatically reactive:
                    ArcDesignTokens tokens = ArcTheme.Tokens;

                    Color bg = tokens.Background;
                    Color surface = tokens.Surface;
                    Color accent = tokens.Accent;
                    Color[] chartSeries = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
                    Color[] status = [tokens.Success, tokens.Warning, tokens.Danger];
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="rounded-panel border border-border bg-surface p-4 shadow-resting">
                        <span class="text-sm font-semibold text-foreground">Reactive OKLCH Surface</span>
                        <span class="text-xs text-accent">Accent: @Oklch.ToCssHex(ArcTheme.Tokens.Accent)</span>
                    </div>
                    """),
                new ComponentDemoSection(
                    "Density & geometry tokens",
                    "Comfortable and Compact densities adjust control heights, typography steps, and corner radii together.",
                    _ => new BatchCDensityTokensDemo(),
                    """
                    ArcTheme.Apply(t => t.Compact(true));
                    var tokens = ArcTheme.Tokens;
                    // tokens.ControlSizeMD -> 34px (Compact) vs 44px (Comfortable)
                    // tokens.RadiusControl -> 10px (Compact) vs 18px (Comfortable)
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <SegmentedControl Size="ControlSize.Small"
                                      Options="@_densityOptions"
                                      Value="@(ArcTheme.Tokens.Density == ArcDensity.Compact ? "compact" : "comfortable")"
                                      ValueChanged="@(v => ArcTheme.Apply(t => t.Compact(v == "compact")))" />
                    """),
            ],
            [
                new("Background / Surface", "--arc-background, --arc-surface", "Light/Dark", "Base canvas and elevated card surface planes."),
                new("Accent / AccentStrong / AccentSubtle", "--arc-accent*", "Neutral", "Primary brand tint derived from preset or custom OKLCH seed."),
                new("Series1 .. Series4", "--arc-series-1..4", "OKLCH", "Four perceptually balanced chart series hues derived from the active accent."),
                new("Success / Warning / Danger", "--arc-success, --arc-warning, --arc-danger", "Semantic", "Status foregrounds paired with *-subtle background tints."),
                new("RadiusControl / RadiusPanel / RadiusSurface", "--arc-radius-*", "18 / 26 / 34 px", "Geometry radii scaled automatically by Density and ArcCornerStyle."),
            ],
            Guidance: "Read ArcTheme.Tokens inside Build() or reference Tailwind token utilities (bg-surface, text-secondary, border-border) so components react automatically to theme changes.");

        map["motion-and-corners"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Switch corner geometry globally with AwA.Arc.Themes.Corners (Default, Half, or Square) without altering colors, borders, or shadows.",
                    _ => new BatchCCornersDemo(),
                    """
                    using AwA.Arc.Themes.Corners;

                    ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)); // 1.0x radii
                    ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half));    // 0.5x radii (pills stay round)
                    ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square));  // 0x sharp corners everywhere
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc
                    @using AwA.Arc.Themes.Corners

                    <div class="flex flex-wrap items-center gap-2">
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)))">Default (1.0×)</Button>
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half)))">Half (0.5×)</Button>
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square)))">Square (0×)</Button>
                    </div>
                    """),
                new ComponentDemoSection(
                    "Damped harmonic spring curves",
                    "Inspect all seven ArcMotionPresets spring curves plotted live via ArcSpringCurve, and test Full / Reduced / Off motion levels.",
                    _ => new BatchCSpringCurvesDemo(),
                    """
                    using AwA.Arc.Motion;

                    SpringSpec spec = ArcMotionPresets.Get(ArcSpring.Snappy);
                    ArcSpringCurve curve = ArcSpringCurve.For(ArcSpring.Snappy);
                    string cssLinear = spec.ToCssLinear();

                    ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Full));
                    """,
                    AwauiCode: """
                    @using AwA.Arc
                    @using AwA.Arc.Motion

                    <div class="flex items-center gap-3">
                        <AnimatedCounter Value="@_value.Value" Spring="ArcSpring.Snappy" Class="text-xl font-semibold" />
                        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Reduced)))">Reduced motion</Button>
                    </div>
                    """),
            ],
            [
                new("ArcCornerStyle.Default", "Factor = 1.0", "Default", "Ships Arc's signature 18 / 26 / 34 px and pill radii."),
                new("ArcCornerStyle.Half", "Factor = 0.5", "0.5x", "Halves control, panel, and surface radii while keeping pills round."),
                new("ArcCornerStyle.Square", "Factor = 0.0", "0px", "Flattens every corner including pills and badges to crisp 0px."),
                new("ArcSpring", "Enum (7 presets)", "Smooth", "Smooth, Snappy, Morph, Responsive, Gentle, Quick, Settle."),
                new("ArcSpringCurve.For(ArcSpring)", "ArcSpringCurve", "Cached", "Evaluates normalized 0..1 displacement with optional overshoot."),
                new("ArcMotionLevel", "Full | Reduced | Off", "Full", "Global accessibility preference honored by springs and CSS animations."),
            ],
            Guidance: "Prefer ArcSpring.Smooth for continuous values (Gauge, AnimatedCounter) and ArcSpring.Snappy for interactive triggers and popovers.");
    }

    // -------------------------------------------------------------------------
    // Shared small helpers
    // -------------------------------------------------------------------------

    private static Node MetricTile(string label, Node valueNode) => new Div
    {
        Class = "flex min-w-[150px] flex-col gap-1 rounded-panel border border-border bg-surface px-4 py-3 shadow-resting",
        Children =
        [
            new UIText(label) { Class = "text-xs font-medium text-muted" },
            valueNode,
        ],
    };

    private static Node CarouselSlide(string indexLabel, string title, string description, SvgDocument icon) => new Div
    {
        Class = "arc-aurora-hero flex min-h-[210px] w-full flex-col justify-between gap-4 p-8",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex size-10 items-center justify-center rounded-control border border-border bg-surface text-accent shadow-resting",
                        Children = [new UISvg(icon) { Class = "size-5 pointer-events-none" }],
                    },
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"Slide {indexLabel}")] },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new UIText(title) { Class = "text-xl font-semibold tracking-tight text-foreground" },
                    new UIText(description) { Class = "max-w-[440px] text-sm leading-relaxed text-secondary" },
                ],
            },
        ],
    };

    private static Node BuildCompareWireframe() => new Div
    {
        Class = "flex h-full w-full flex-col justify-between bg-surface-muted p-6",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between pt-6",
                Children =
                [
                    new Div { Class = "h-4 w-32 rounded border border-dashed border-border-strong bg-surface" },
                    new Div { Class = "h-6 w-20 rounded border border-dashed border-border-strong bg-surface" },
                ],
            },
            new Div
            {
                Class = "grid grid-cols-3 gap-3",
                Children =
                [
                    WireframeCard("Metric A"),
                    WireframeCard("Metric B"),
                    WireframeCard("Metric C"),
                ],
            },
            new Div { Class = "h-8 w-full rounded border border-dashed border-border-strong bg-surface" },
        ],
    };

    private static Node WireframeCard(string label) => new Div
    {
        Class = "flex flex-col gap-2 rounded border border-dashed border-border-strong bg-surface p-3",
        Children =
        [
            new UIText(label) { Class = "text-[11px] font-mono text-muted" },
            new Div { Class = "h-5 w-16 rounded bg-surface-muted" },
        ],
    };

    private static Node BuildCompareStyled() => new Div
    {
        Class = "arc-aurora-hero flex h-full w-full flex-col justify-between p-6",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between pt-6",
                Children =
                [
                    new UIText("Arc Telemetry") { Class = "text-sm font-semibold text-foreground" },
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Live")] },
                ],
            },
            new Div
            {
                Class = "grid grid-cols-3 gap-3",
                Children =
                [
                    StyledCompareCard("Requests", "42.8K"),
                    StyledCompareCard("Latency", "14 ms"),
                    StyledCompareCard("Uptime", "99.98%"),
                ],
            },
            new Div
            {
                Class = "flex items-center justify-between rounded-control border border-border bg-surface px-3.5 py-2 shadow-resting",
                Children =
                [
                    new UIText("All regions nominal") { Class = "text-xs font-medium text-foreground" },
                    new UIText("OKLCH · Springs") { Class = "text-xs text-accent font-medium" },
                ],
            },
        ],
    };

    private static Node StyledCompareCard(string label, string value) => new Div
    {
        Class = "flex flex-col gap-1 rounded-control border border-border bg-surface p-3 shadow-resting",
        Children =
        [
            new UIText(label) { Class = "text-[11px] text-muted" },
            new UIText(value) { Class = "text-base font-semibold tabular-nums text-foreground" },
        ],
    };
}

// =============================================================================
// Interactive Demo Components (Batch C)
// =============================================================================

internal sealed partial class BatchCCalendarDemo : Component
{
    private readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
    private readonly State<DateOnly?> _displayMonth = new((DateOnly?)null);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var current = _selected.Value;
        var today = DateOnly.FromDateTime(DateTime.Today);

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Calendar
                {
                    SelectedDate = current,
                    DisplayMonth = _displayMonth.Value,
                    SelectedDateChanged = picked =>
                    {
                        _selected.Value = picked;
                        Toasts?.Show("Date selected", picked.ToString("D", CultureInfo.CurrentCulture), ToastTone.Info);
                    },
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            Children = [new UIText(current.ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture))],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _selected.Value = today;
                                _displayMonth.Value = today;
                            },
                            Children = [new UIText("Today")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                var next = _selected.Peek().AddDays(7);
                                _selected.Value = next;
                                _displayMonth.Value = next;
                            },
                            Children = [new UIText("+7 days")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCDatePickerDemo : Component
{
    private readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));

    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string Format { get; set; } = "yyyy-MM-dd";
    public string Placeholder { get; set; } = "Select release date";
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var current = _date.Value;
        string summary = current.HasValue
            ? current.Value.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture)
            : "No date selected";

        return new Div
        {
            Class = "flex w-full max-w-[320px] flex-col gap-3",
            Children =
            [
                new DatePicker
                {
                    SelectedDate = current,
                    Size = Size,
                    Disabled = Disabled,
                    Placeholder = Placeholder,
                    Format = Format,
                    SelectedDateChanged = picked =>
                    {
                        _date.Value = picked;
                        Toasts?.Show("Date updated", picked.ToString("D", CultureInfo.CurrentCulture), ToastTone.Success);
                    },
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(summary) { Class = "text-xs text-secondary truncate" },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Disabled = Disabled,
                            OnClick = _ => _date.Value = DateOnly.FromDateTime(DateTime.Today),
                            Children = [new UIText("Today")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCColorPickerDemo : Component
{
    private readonly State<Color> _picked;

    public BatchCColorPickerDemo()
    {
        _picked = new State<Color>(() => InitialColor ?? ArcPalette.GetSeed(ArcAccentPreset.Violet));
    }

    public Color? InitialColor { get; set; }
    public IReadOnlyList<Color>? Swatches { get; set; }
    public bool ShowOklchInfo { get; set; } = true;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var chosen = _picked.Value;
        string hex = Oklch.ToCssHex(chosen);

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new ColorPicker
                {
                    Color = chosen,
                    ColorChanged = next => _picked.Value = next,
                    Swatches = Swatches,
                    ShowOklchInfo = ShowOklchInfo,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                var color = _picked.Peek();
                                ArcTheme.Apply(t => t.Accent(color));
                                Toasts?.Show("Live accent applied", $"Accent seed set to {Oklch.ToCssHex(color)}", ToastTone.Success);
                            },
                            Children =
                            [
                                new UISvg(ArcIcons.Palette) { Class = "size-3.5 pointer-events-none" },
                                new UIText($"Apply {hex} as accent"),
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Neutral));
                                Toasts?.Show("Accent reset", "Restored Neutral accent preset.", ToastTone.Info);
                            },
                            Children = [new UIText("Reset Neutral")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCFileDropzoneDemo : Component
{
    private static readonly DroppedFileInfo[] s_sampleQueue =
    [
        new("release-notes.md", 14_280, "text/markdown"),
        new("motion-curves.svg", 42_190, "image/svg+xml"),
        new("benchmark-results.csv", 128_640, "text/csv"),
        new("architecture-spec.pdf", 1_845_200, "application/pdf"),
    ];

    private readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(new DroppedFileInfo[]
    {
        new("design-tokens.json", 18_420, "application/json"),
        new("hero-preview.webp", 284_910, "image/webp"),
    });
    private readonly State<int> _sampleCursor = new(0);

    public bool Multiple { get; set; } = true;
    public bool ShowBrowse { get; set; } = true;
    public string? Accept { get; set; } = ".json, .webp, .svg, .pdf, .md";
    public string? Title { get; set; }
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var files = _files.Value;
        long totalBytes = 0;
        for (int i = 0; i < files.Count; i++)
        {
            totalBytes += files[i].SizeBytes;
        }

        Action? browseHandler = ShowBrowse
            ? () =>
            {
                int cursor = _sampleCursor.Peek();
                var sample = s_sampleQueue[cursor % s_sampleQueue.Length];
                _sampleCursor.Value = cursor + 1;
                var next = Multiple
                    ? new List<DroppedFileInfo>(_files.Peek()) { sample }
                    : new List<DroppedFileInfo> { sample };
                _files.Value = next;
                Toasts?.Show("File attached", $"{sample.Name} ({ArcFormatting.Bytes(sample.SizeBytes)})", ToastTone.Success);
            }
            : null;

        return new Div
        {
            Class = "flex w-full max-w-[520px] flex-col gap-3",
            Children =
            [
                new FileDropzone
                {
                    Files = files,
                    FilesChanged = next => _files.Value = next,
                    Accept = Accept,
                    Multiple = Multiple,
                    Title = Title,
                    OnBrowseClick = browseHandler,
                },
                new Div
                {
                    Class = "flex items-center justify-between text-xs text-muted",
                    Children =
                    [
                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0} file{1} · {2}", files.Count, files.Count == 1 ? "" : "s", ArcFormatting.Bytes(totalBytes)))
                        {
                            Class = "tabular-nums",
                        },
                        new UIText(ShowBrowse ? "Click Browse files to attach a sample" : "Drag files directly onto the target") { Class = "text-muted" },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCSignaturePadDemo : Component
{
    private readonly State<int> _updates = new(0);

    public float CanvasWidth { get; set; } = 420f;
    public float CanvasHeight { get; set; } = 160f;
    public float StrokeWidth { get; set; } = 2.5f;

    protected override Node Build()
    {
        int updates = _updates.Value;

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3 w-full",
                    Style = string.Format(CultureInfo.InvariantCulture, "max-width: {0:0}px;", CanvasWidth),
                    Children =
                    [
                        new UIText(string.Format(CultureInfo.InvariantCulture, "Nib {0:0.#} px", StrokeWidth))
                        {
                            Class = "font-mono text-xs text-muted tabular-nums",
                        },
                        new Badge
                        {
                            Variant = updates > 0 ? BadgeVariant.Success : BadgeVariant.Default,
                            ShowDot = true,
                            Children = [new UIText(updates > 0 ? $"Signed ({updates} edits)" : "Awaiting signature")],
                        },
                    ],
                },
                new SignaturePad
                {
                    Width = CanvasWidth,
                    Height = CanvasHeight,
                    StrokeWidth = StrokeWidth,
                    OnChanged = () => _updates.Update(v => v + 1),
                },
            ],
        };
    }
}

internal sealed partial class BatchCAnimatedCounterDemo : Component
{
    private readonly State<double> _value = new(48_250);
    private readonly State<int> _seed = new(1);

    public bool UseRollingDigits { get; set; } = true;
    public ArcSpring Spring { get; set; } = ArcSpring.Smooth;
    public bool Compact { get; set; }
    public string? Prefix { get; set; } = "$";
    public string Format { get; set; } = "N0";

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center gap-1.5 rounded-panel border border-border bg-surface px-8 py-5 shadow-resting",
                    Children =
                    [
                        new UIText("Monthly recurring revenue") { Class = "text-xs font-medium text-muted" },
                        new AnimatedCounter
                        {
                            Value = _value.Value,
                            Prefix = Prefix,
                            Format = Format,
                            Compact = Compact,
                            UseRollingDigits = UseRollingDigits,
                            Spring = Spring,
                            Class = "text-4xl font-bold tracking-tight",
                        },
                        new Badge
                        {
                            Variant = UseRollingDigits ? BadgeVariant.Secondary : BadgeVariant.Default,
                            Children = [new UIText(UseRollingDigits ? "ArcRollingDigits · Odometer" : $"MotionValue · {Spring}")],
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
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => _value.Update(v => v + 125),
                            Children = [new UIText("+125")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _value.Update(v => v + 1_000),
                            Children = [new UIText("+1,000")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                int s = _seed.Peek() + 1;
                                _seed.Value = s;
                                _value.Value = 12_000 + ((s * 37_913) % 85_000) + (Format == "N0" ? 0 : ((s * 17) % 100) / 100.0);
                            },
                            Children = [new UIText("Randomize")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _value.Value = 48_250,
                            Children = [new UIText("Reset")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCRollingDigitsTrioDemo : Component
{
    private readonly State<double> _revenue = new(48_250);
    private readonly State<double> _users = new(999);
    private readonly State<double> _rate = new(3.42);
    private readonly State<int> _step = new(1);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        KpiBox("Revenue", new AnimatedCounter { Value = _revenue.Value, Prefix = "$", Format = "N0", Class = "text-3xl font-bold tracking-tight" }),
                        KpiBox("Active users", new AnimatedCounter { Value = _users.Value, Format = "N0", Class = "text-3xl font-bold tracking-tight" }),
                        KpiBox("Conversion", new AnimatedCounter { Value = _rate.Value, Format = "0.00", Suffix = "%", Class = "text-3xl font-bold tracking-tight" }),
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
                            OnClick = _ => StepValues(1),
                            Children = [new UIText("Increase")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => StepValues(-1),
                            Children = [new UIText("Decrease")],
                        },
                    ],
                },
            ],
        };
    }

    private void StepValues(int sign)
    {
        int s = _step.Peek() + 1;
        _step.Value = s;
        double dRev = 350 + ((s * 977) % 3400);
        double dUsers = 7 + ((s * 19) % 31);
        double dRate = Math.Round(0.14 + ((s * 13) % 75) / 100.0, 2);

        _revenue.Update(v => Math.Max(0, v + sign * dRev));
        _users.Update(v => Math.Max(0, v + sign * dUsers));
        _rate.Update(v => Math.Max(0, Math.Round(v + sign * dRate, 2)));
    }

    private static Node KpiBox(string label, Node counter) => new Div
    {
        Class = "flex min-w-[168px] flex-col gap-1 rounded-panel border border-border bg-surface px-5 py-4 shadow-resting",
        Children =
        [
            new UIText(label) { Class = "text-xs font-medium text-muted" },
            counter,
        ],
    };
}

internal sealed partial class BatchCSparklinePlaygroundDemo : Component
{
    private readonly State<double[]> _series = new(new double[] { 18, 24, 21, 32, 29, 41, 38, 52 });
    private readonly State<int> _tick = new(0);
    private readonly State<int> _drawKey = new(0);

    public bool ShowArea { get; set; } = true;
    public bool ShowEndDot { get; set; } = true;
    public string Tone { get; set; } = "Series1";
    public float SparkWidth { get; set; } = 180f;
    public float SparkHeight { get; set; } = 44f;

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        var series = _series.Value;
        Color stroke = Tone switch
        {
            "Success" => tokens.Success,
            "Warning" => tokens.Warning,
            "Danger" => tokens.Danger,
            _ => tokens.Series1,
        };

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-5 rounded-panel border border-border bg-surface px-5 py-4 shadow-resting",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText("Live throughput") { Class = "text-xs text-muted" },
                                new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0} req/s", series[^1] * 10))
                                {
                                    Class = "text-xl font-semibold tabular-nums text-foreground",
                                },
                            ],
                        },
                        new Sparkline
                        {
                            Key = $"spark-{_drawKey.Value}",
                            Values = series,
                            Width = SparkWidth,
                            Height = SparkHeight,
                            StrokeColor = stroke,
                            ShowArea = ShowArea,
                            ShowEndDot = ShowEndDot,
                            AnimateOnMount = true,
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
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                int t = _tick.Peek() + 1;
                                _tick.Value = t;
                                var cur = _series.Peek();
                                var next = new double[cur.Length];
                                Array.Copy(cur, 1, next, 0, cur.Length - 1);
                                next[^1] = 16 + ((t * 17 + 11) % 44);
                                _series.Value = next;
                            },
                            Children = [new UIText("Simulate tick")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _drawKey.Update(k => k + 1),
                            Children =
                            [
                                new UISvg(ArcIcons.RotateCcw) { Class = "size-3.5 pointer-events-none" },
                                new UIText("Replay draw"),
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCSparklineDemo : Component
{
    private readonly State<double[]> _revenue = new(new double[] { 38, 41, 40, 44, 43, 46, 47, 48.2 });
    private readonly State<double[]> _churn = new(new double[] { 1.8, 1.9, 2.0, 1.9, 2.1, 2.2, 2.3, 2.4 });
    private readonly State<double[]> _latency = new(new double[] { 205, 198, 201, 194, 190, 188, 185, 182 });
    private readonly State<double[]> _queue = new(new double[] { 640, 720, 790, 860, 940, 1020, 1110, 1204 });
    private readonly State<int> _tick = new(0);

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        var rev = _revenue.Value;
        var churn = _churn.Value;
        var lat = _latency.Value;
        var queue = _queue.Value;

        return new Div
        {
            Class = "flex w-full max-w-[540px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                    Children =
                    [
                        SparkKpiCard("Revenue", string.Format(CultureInfo.InvariantCulture, "${0:0.0}K", rev[^1]), "+4.1%", BadgeVariant.Success, rev, tokens.Success),
                        SparkKpiCard("Churn", string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", churn[^1]), "+0.3 pts", BadgeVariant.Danger, churn, tokens.Danger),
                        SparkKpiCard("Latency", string.Format(CultureInfo.InvariantCulture, "{0:0} ms", lat[^1]), "−6 ms", BadgeVariant.Secondary, lat, tokens.Series1),
                        SparkKpiCard("Queue depth", string.Format(CultureInfo.InvariantCulture, "{0:N0}", queue[^1]), "Rising", BadgeVariant.Warning, queue, tokens.Warning),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-end",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => SimulateTick(),
                            Children = [new UIText("Simulate tick")],
                        },
                    ],
                },
            ],
        };
    }

    private void SimulateTick()
    {
        int t = _tick.Peek() + 1;
        _tick.Value = t;
        _revenue.Value = ShiftAppend(_revenue.Peek(), Math.Round(42 + ((t * 13) % 14) * 0.7, 1));
        _churn.Value = ShiftAppend(_churn.Peek(), Math.Round(1.8 + ((t * 7) % 12) * 0.1, 1));
        _latency.Value = ShiftAppend(_latency.Peek(), 168 + ((t * 11 + 5) % 34));
        _queue.Value = ShiftAppend(_queue.Peek(), 820 + ((t * 97 + 41) % 480));
    }

    private static double[] ShiftAppend(double[] source, double next)
    {
        var copy = new double[source.Length];
        Array.Copy(source, 1, copy, 0, source.Length - 1);
        copy[^1] = next;
        return copy;
    }

    private static Node SparkKpiCard(string title, string value, string delta, BadgeVariant badgeVariant, double[] series, Color color) => new Div
    {
        Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(title) { Class = "text-xs font-medium text-muted" },
                    new Badge { Variant = badgeVariant, Children = [new UIText(delta)] },
                ],
            },
            new Div
            {
                Class = "flex items-end justify-between gap-3",
                Children =
                [
                    new UIText(value) { Class = "text-lg font-semibold tabular-nums text-foreground" },
                    new Sparkline
                    {
                        Values = series,
                        Width = 112f,
                        Height = 32f,
                        StrokeColor = color,
                        ShowArea = true,
                        ShowEndDot = true,
                    },
                ],
            },
        ],
    };
}

internal sealed partial class BatchCBarChartDemo : Component
{
    private static readonly SegmentedOption[] s_datasetOptions =
    [
        new("revenue", "H1 Revenue"),
        new("active", "Weekly Active"),
    ];

    private static readonly ChartDatum[] s_revenueData =
    [
        new("Jan", 42),
        new("Feb", 68),
        new("Mar", 54),
        new("Apr", 86),
        new("May", 73),
        new("Jun", 94),
    ];

    private static readonly ChartDatum[] s_weeklyData =
    [
        new("Mon", 310),
        new("Tue", 425),
        new("Wed", 490),
        new("Thu", 460),
        new("Fri", 540),
        new("Sat", 280),
        new("Sun", 245),
    ];

    private readonly State<string> _dataset = new("revenue");
    private readonly State<bool> _showGrid = new(true);

    protected override Node Build()
    {
        var data = _dataset.Value == "active" ? s_weeklyData : s_revenueData;
        bool grid = _showGrid.Value;

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = s_datasetOptions,
                            Value = _dataset.Value,
                            ValueChanged = v => _dataset.Value = v,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _showGrid.Update(v => !v),
                            Children = [new UIText(grid ? "Grid: On" : "Grid: Off")],
                        },
                    ],
                },
                new BarChart
                {
                    Data = data,
                    Width = 440f,
                    Height = 210f,
                    ShowGrid = grid,
                    ShowLabels = true,
                },
            ],
        };
    }
}

internal sealed partial class BatchCLineChartDemo : Component
{
    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"];

    private static readonly LineSeries[] s_series =
    [
        new("Desktop", [34, 48, 44, 62, 59, 76, 84]),
        new("Mobile", [22, 31, 38, 45, 52, 60, 71]),
        new("API", [14, 18, 25, 29, 34, 42, 49]),
    ];

    private readonly State<bool> _showArea = new(true);
    private readonly State<bool> _showDots = new(true);

    protected override Node Build()
    {
        bool area = _showArea.Value;
        bool dots = _showDots.Value;

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = area ? ButtonVariant.Primary : ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _showArea.Update(v => !v),
                            Children = [new UIText(area ? "Area: On" : "Area: Off")],
                        },
                        new ArcButton
                        {
                            Variant = dots ? ButtonVariant.Primary : ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _showDots.Update(v => !v),
                            Children = [new UIText(dots ? "Dots: On" : "Dots: Off")],
                        },
                    ],
                },
                new LineChart
                {
                    Labels = s_months,
                    Series = s_series,
                    Width = 460f,
                    Height = 220f,
                    ShowArea = area,
                    ShowDots = dots,
                    ShowLegend = true,
                },
            ],
        };
    }
}

internal sealed partial class BatchCDonutChartDemo : Component
{
    private static readonly SegmentedOption[] s_modeOptions =
    [
        new("teams", "Team Seats"),
        new("storage", "Storage GB"),
    ];

    private static readonly ChartDatum[] s_teamData =
    [
        new("Engineering", 420),
        new("Design", 185),
        new("Product", 140),
        new("Operations", 95),
    ];

    private static readonly ChartDatum[] s_storageData =
    [
        new("Media Assets", 540),
        new("Vector Builds", 230),
        new("Snapshots", 160),
        new("Logs", 70),
    ];

    private readonly State<string> _mode = new("teams");

    protected override Node Build()
    {
        bool isStorage = _mode.Value == "storage";

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = s_modeOptions,
                    Value = _mode.Value,
                    ValueChanged = v => _mode.Value = v,
                },
                new DonutChart
                {
                    Data = isStorage ? s_storageData : s_teamData,
                    CenterLabel = isStorage ? "Total GB" : "Total seats",
                    Size = 180f,
                    Thickness = 24f,
                    ShowLegend = true,
                },
            ],
        };
    }
}

internal sealed partial class BatchCGaugePlaygroundView : Component
{
    public double Value { get; set; } = 72;
    public string Tone { get; set; } = "Threshold";
    public string Label { get; set; } = "Disk usage";
    public string Unit { get; set; } = "%";
    public float StrokeWidth { get; set; } = 14f;

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        double val = Value;

        Color fill = Tone switch
        {
            "Success" => tokens.Success,
            "Warning" => tokens.Warning,
            "Danger" => tokens.Danger,
            "Series1" => tokens.Series1,
            _ => val >= 85
                ? tokens.Danger
                : val >= 60
                    ? tokens.Warning
                    : tokens.Success,
        };

        var (bandText, bandVariant) = val >= 85
            ? ("Critical", BadgeVariant.Danger)
            : val >= 60
                ? ("Filling up", BadgeVariant.Warning)
                : ("Healthy", BadgeVariant.Success);

        var children = new NodeList(2)
        {
            new Gauge
            {
                Value = val,
                Min = 0,
                Max = 100,
                Label = Label,
                Unit = Unit,
                Size = 188f,
                StrokeWidth = StrokeWidth,
                FillColor = fill,
            },
        };

        if (Tone == "Threshold")
        {
            children.Add(new Badge
            {
                Variant = bandVariant,
                ShowDot = true,
                Children = [new UIText(bandText)],
            });
        }

        return new Div
        {
            Class = "flex flex-col items-center gap-3",
            Children = children,
        };
    }
}

internal sealed partial class BatchCGaugeDemo : Component
{
    private readonly State<double> _value = new(72);

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        double val = _value.Value;
        Color fill = val >= 85
            ? tokens.Danger
            : val >= 60
                ? tokens.Warning
                : tokens.Success;

        return new Div
        {
            Class = "flex w-full max-w-[340px] flex-col items-center gap-4",
            Children =
            [
                new Gauge
                {
                    Value = val,
                    Min = 0,
                    Max = 100,
                    Label = "Disk usage",
                    Unit = "%",
                    Size = 184f,
                    StrokeWidth = 14f,
                    FillColor = fill,
                },
                new Slider
                {
                    Value = val,
                    Min = 0,
                    Max = 100,
                    Step = 1,
                    ShowValue = true,
                    ValueChanged = next => _value.Value = next,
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
                            OnClick = _ => _value.Value = 32,
                            Children = [new UIText("Healthy (32%)")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _value.Value = 72,
                            Children = [new UIText("Filling up (72%)")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _value.Value = 94,
                            Children = [new UIText("Critical (94%)")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCGaugeClusterDemo : Component
{
    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-5",
            Children =
            [
                new Gauge { Value = 42, Max = 100, Label = "CPU", Unit = "%", Size = 136f, StrokeWidth = 11f, FillColor = tokens.Success },
                new Gauge { Value = 78, Max = 100, Label = "Memory", Unit = "%", Size = 136f, StrokeWidth = 11f, FillColor = tokens.Warning },
                new Gauge { Value = 184, Max = 250, Label = "P99 Latency", Unit = "ms", Size = 136f, StrokeWidth = 11f, FillColor = tokens.Series2 },
            ],
        };
    }
}

internal sealed partial class BatchCTableDemo : Component
{
    private static readonly TableColumn[] s_projectColumns =
    [
        new("Project", "project"),
        new("Owner", "owner"),
        new("Status", "status", Sortable: false),
        new("Budget ($)", "budget", AlignRight: true),
    ];

    private readonly record struct ProjectSeed(string Id, string Project, string Owner, string Status, BadgeVariant Variant, string Budget);
    private readonly record struct ServiceSeed(string Id, string Service, string Region, string Status, BadgeVariant Variant, string Latency);

    private static readonly ProjectSeed[] s_projectSeeds =
    [
        new("atlas", "Atlas redesign", "Mina Park", "Active", BadgeVariant.Success, "42000"),
        new("billing", "Billing migration", "Theo Walsh", "Review", BadgeVariant.Secondary, "18500"),
        new("checkout", "Checkout v3", "Ana Ruiz", "Active", BadgeVariant.Success, "126000"),
        new("docs", "Docs search", "Kai Moreno", "Paused", BadgeVariant.Warning, "9600"),
        new("edge", "Edge caching", "Lee Chen", "Done", BadgeVariant.Default, "31250"),
        new("field", "Field reports", "Ivy Brooks", "Active", BadgeVariant.Success, "57800"),
    ];

    private static readonly TableColumn[] s_serviceColumns =
    [
        new("Service", "service"),
        new("Region", "region"),
        new("Status", "status", Sortable: false),
        new("P95 (ms)", "latency", AlignRight: true),
    ];

    private static readonly ServiceSeed[] s_serviceSeeds =
    [
        new("edge", "Edge Gateway", "us-east-1", "Healthy", BadgeVariant.Success, "18"),
        new("auth", "Token Service", "eu-west-1", "Healthy", BadgeVariant.Success, "24"),
        new("render", "GPU Compositor", "us-west-2", "Degraded", BadgeVariant.Warning, "92"),
        new("sync", "State Relay", "ap-northeast-1", "Healthy", BadgeVariant.Success, "31"),
        new("ingest", "Telemetry Bus", "eu-central-1", "Incident", BadgeVariant.Danger, "184"),
    ];

    private readonly State<int> _selected = new(0);

    public string Dataset { get; set; } = "Projects";
    public bool Striped { get; set; } = true;
    public bool Hoverable { get; set; } = true;

    protected override Node Build()
    {
        bool isServices = string.Equals(Dataset, "Services", StringComparison.Ordinal);
        var columns = isServices ? s_serviceColumns : s_projectColumns;
        var rows = isServices ? BuildServiceRows() : BuildProjectRows();
        string primaryKey = isServices ? "service" : "project";

        int selected = _selected.Value;
        if (selected >= rows.Length)
        {
            selected = 0;
        }
        string selectedName = selected >= 0 && selected < rows.Length
            ? rows[selected].Cells[primaryKey]
            : "None";

        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 px-1",
                    Children =
                    [
                        new UIText($"Selected: {selectedName}") { Class = "text-xs font-medium text-secondary" },
                        new UIText("Click any sortable column header") { Class = "text-xs text-muted" },
                    ],
                },
                new Table
                {
                    Key = Dataset,
                    Columns = columns,
                    Rows = rows,
                    Striped = Striped,
                    Hoverable = Hoverable,
                    SelectedIndex = selected,
                    SelectedIndexChanged = idx => _selected.Value = idx,
                },
            ],
        };
    }

    private static TableRow[] BuildProjectRows()
    {
        var rows = new TableRow[s_projectSeeds.Length];
        for (int i = 0; i < s_projectSeeds.Length; i++)
        {
            var s = s_projectSeeds[i];
            rows[i] = MakeProjectRow(s.Id, s.Project, s.Owner, s.Status, s.Variant, s.Budget);
        }
        return rows;
    }

    private static TableRow[] BuildServiceRows()
    {
        var rows = new TableRow[s_serviceSeeds.Length];
        for (int i = 0; i < s_serviceSeeds.Length; i++)
        {
            var s = s_serviceSeeds[i];
            rows[i] = MakeServiceRow(s.Id, s.Service, s.Region, s.Status, s.Variant, s.Latency);
        }
        return rows;
    }

    private static TableRow MakeProjectRow(string id, string project, string owner, string status, BadgeVariant badgeVariant, string budget)
    {
        var cells = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["project"] = project,
            ["owner"] = owner,
            ["status"] = status,
            ["budget"] = budget,
        };
        var cellNodes = new Dictionary<string, Node>(StringComparer.Ordinal)
        {
            ["status"] = new Badge
            {
                Variant = badgeVariant,
                ShowDot = true,
                Children = [new UIText(status)],
            },
        };
        return new TableRow(id, cells, cellNodes);
    }

    private static TableRow MakeServiceRow(string id, string service, string region, string status, BadgeVariant badgeVariant, string latency)
    {
        var cells = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["service"] = service,
            ["region"] = region,
            ["status"] = status,
            ["latency"] = latency,
        };
        var cellNodes = new Dictionary<string, Node>(StringComparer.Ordinal)
        {
            ["status"] = new Badge
            {
                Variant = badgeVariant,
                ShowDot = true,
                Children = [new UIText(status)],
            },
        };
        return new TableRow(id, cells, cellNodes);
    }
}

internal sealed partial class BatchCJsonViewerDemo : Component
{
    private static readonly SegmentedOption[] s_payloadOptions =
    [
        new("tokens", "Theme Tokens"),
        new("deploy", "Deploy Event"),
    ];

    private const string TokensJson = """
        {
          "package": "AwA.Arc",
          "version": "0.1.0",
          "theme": {
            "appearance": "light",
            "accent": "violet",
            "oklch": { "l": 0.56, "c": 0.25, "h": 284 }
          },
          "series": ["#7747ff", "#3b82f6", "#0db879", "#f48120"],
          "motion": { "level": "full", "reducedFallback": true, "customEasing": null }
        }
        """;

    private const string DeployJson = """
        {
          "deploymentId": "dep_01J9ARC",
          "status": "succeeded",
          "durationMs": 4820,
          "regions": ["us-east-1", "eu-west-1", "ap-northeast-1"],
          "checks": { "a11y": true, "aot": true, "warnings": 0 }
        }
        """;

    private readonly State<string> _payload = new("tokens");
    private readonly State<int> _depth = new(2);

    protected override Node Build()
    {
        string json = _payload.Value == "deploy" ? DeployJson : TokensJson;
        int depth = _depth.Value;

        return new Div
        {
            Class = "flex w-full max-w-[580px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = s_payloadOptions,
                            Value = _payload.Value,
                            ValueChanged = v => _payload.Value = v,
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                DepthButton(1, depth),
                                DepthButton(2, depth),
                                DepthButton(3, depth),
                            ],
                        },
                    ],
                },
                new JsonViewer
                {
                    Key = $"{_payload.Value}-{depth}",
                    Json = json,
                    InitialExpandDepth = depth,
                },
            ],
        };
    }

    private Node DepthButton(int level, int current) => new ArcButton
    {
        Variant = level == current ? ButtonVariant.Primary : ButtonVariant.Secondary,
        Size = ControlSize.Small,
        OnClick = _ => _depth.Value = level,
        Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "Depth {0}", level))],
    };
}

internal sealed partial class BatchCTreeViewDemo : Component
{
    private static readonly string[] s_defaultExpanded = ["root", "pickers", "charts"];

    private static readonly TreeNodeItem[] s_items =
    [
        new("root", "src/AwA.Arc", ArcIcons.Folder,
        [
            new("pickers", "Pickers", ArcIcons.Folder,
            [
                new("calendar", "Calendar.cs", ArcIcons.FileCode),
                new("date-picker", "DatePicker.cs", ArcIcons.FileCode),
                new("color-picker", "ColorPicker.cs", ArcIcons.FileCode),
            ]),
            new("charts", "Charts", ArcIcons.Folder,
            [
                new("bar-chart", "BarChart.cs", ArcIcons.FileCode),
                new("line-chart", "LineChart.cs", ArcIcons.FileCode),
                new("donut-chart", "DonutChart.cs", ArcIcons.FileCode),
                new("gauge", "Gauge.cs", ArcIcons.FileCode),
            ]),
            new("tables", "Tables", ArcIcons.Folder,
            [
                new("table", "Table.cs", ArcIcons.FileCode),
                new("json-viewer", "JsonViewer.cs", ArcIcons.FileCode),
                new("tree-view", "TreeView.cs", ArcIcons.FileCode),
            ]),
            new("readme", "README.md", ArcIcons.FileText),
        ]),
    ];

    private readonly State<string> _selected = new("color-picker");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full max-w-[380px] flex-col gap-3",
            Children =
            [
                new TreeView
                {
                    Items = s_items,
                    DefaultExpandedIds = s_defaultExpanded,
                    SelectedId = _selected.Value,
                    SelectedIdChanged = id => _selected.Value = id,
                },
                new Div
                {
                    Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs",
                    Children =
                    [
                        new UIText("Selected node") { Class = "text-muted" },
                        new UIText(_selected.Value) { Class = "font-mono font-medium text-accent" },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCTimelineDemo : Component
{
    private static readonly TimelineItem[] s_incoming =
    [
        new("Kai Moreno approved Billing migration", "PR #207 · Ready for staged rollout.", "Just now", TimelineTone.Success, ArcIcons.CircleCheck),
        new("Lee Chen pushed 3 commits to feature/search", "a41c9e2 · Added instant token filtering.", "Just now", TimelineTone.Accent, ArcIcons.GitBranch),
        new("Nightly backup completed", "Storage · Verified checksums across 3 regions.", "Just now", TimelineTone.Success, ArcIcons.Check),
        new("Ivy Brooks closed Flaky e2e test on Safari", "Issue #91 · Stabilized animation timing.", "Just now", TimelineTone.Default, ArcIcons.Sparkles),
    ];

    private readonly State<IReadOnlyList<TimelineItem>> _items = new(new TimelineItem[]
    {
        new("Ana Ruiz merged Checkout redesign into main",
            "PR #212 · Rolled out to 100% of production edge clusters with zero dropped frames.",
            "2 min ago",
            TimelineTone.Success,
            ArcIcons.CircleCheck),
        new("Latency spike mitigated",
            "Autoscaler expanded eu-west-1 worker pool from 6 to 10 replicas.",
            "18 min ago",
            TimelineTone.Warning,
            ArcIcons.TriangleAlert),
        new("Theo Walsh opened Pricing page copy review",
            "PR #219 · Requested review from Mina Park and Ana Ruiz.",
            "1 hour ago",
            TimelineTone.Accent,
            ArcIcons.Sparkles),
        new("Mina Park commented on Onboarding flow",
            "Issue #88 · Trimmed headline to a single line on mobile viewports.",
            "3 hours ago",
            TimelineTone.Default,
            ArcIcons.GitBranch),
    });

    private readonly State<int> _cursor = new(0);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full max-w-[560px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 px-1",
                    Children =
                    [
                        new UIText("Activity feed · Newest first") { Class = "text-xs font-medium text-muted" },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                int idx = _cursor.Peek();
                                _cursor.Value = idx + 1;
                                var incoming = s_incoming[idx % s_incoming.Length];
                                var current = _items.Peek();
                                var next = new List<TimelineItem>(Math.Min(current.Count + 1, 7)) { incoming };
                                for (int i = 0; i < current.Count && next.Count < 7; i++)
                                {
                                    next.Add(current[i]);
                                }
                                _items.Value = next;
                            },
                            Children =
                            [
                                new UISvg(ArcIcons.Plus) { Class = "size-3.5 pointer-events-none" },
                                new UIText("Post update"),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border bg-surface p-6 shadow-resting",
                    Children = [new Timeline { Items = _items.Value }],
                },
            ],
        };
    }
}

internal sealed partial class BatchCCommentThreadDemo : Component
{
    private readonly State<IReadOnlyList<CommentItem>> _comments = new(new CommentItem[]
    {
        new("c-1", "Mina Park", "2h",
            "The new headline reads well. @Theo Walsh can we tighten the subhead to a single line on mobile?",
            Replies:
            [
                new("c-2", "Theo Walsh", "1h",
                    "Yes, trimming it to \"Ship calmer interfaces.\" Pushing in a few minutes."),
                new("c-3", "Ana Ruiz", "45m",
                    "Checked it at 375px, it fits on one line now."),
            ]),
        new("c-4", "Kai Moreno", "20m",
            "Should the primary button say \"Start free\" or \"Get started\"? Click Reply to append a live response."),
    });
    private readonly State<int> _nextId = new(5);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new Div
        {
            Class = "w-full max-w-[560px] rounded-panel border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                new CommentThread
                {
                    Comments = _comments.Value,
                    OnReply = (parentId, body) =>
                    {
                        int id = _nextId.Peek();
                        _nextId.Value = id + 1;
                        var reply = new CommentItem($"c-{id}", "You", "Just now", body);
                        _comments.Value = AppendReply(_comments.Peek(), parentId, reply);
                        Toasts?.Show("Reply posted", body, ToastTone.Success);
                    },
                },
            ],
        };
    }

    private static IReadOnlyList<CommentItem> AppendReply(IReadOnlyList<CommentItem> list, string parentId, CommentItem reply)
    {
        var updated = new List<CommentItem>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (string.Equals(item.Id, parentId, StringComparison.Ordinal))
            {
                var nextReplies = item.Replies is { Count: > 0 } existing
                    ? new List<CommentItem>(existing) { reply }
                    : new List<CommentItem> { reply };
                updated.Add(item with { Replies = nextReplies });
            }
            else if (item.Replies is { Count: > 0 } existingReplies)
            {
                updated.Add(item with { Replies = AppendReply(existingReplies, parentId, reply) });
            }
            else
            {
                updated.Add(item);
            }
        }
        return updated;
    }
}

internal sealed partial class BatchCCarouselDemo : Component
{
    private readonly State<int> _index = new(0);

    public bool ShowArrows { get; set; } = true;
    public bool ShowDots { get; set; } = true;

    protected override Node Build()
    {
        int idx = _index.Value;

        var slides = new NodeList
        {
            Slide("01", "OKLCH Color Engine", "Perceptually uniform accent ramps and WCAG-checked foreground contrast.", ArcIcons.Palette),
            Slide("02", "Harmonic Spring Physics", "Damped harmonic oscillators that settle cleanly without stiff easing.", ArcIcons.Activity),
            Slide("03", "Adaptive Corner System", "Scale every radius globally between Default, Half, and Square geometry.", ArcIcons.Layers),
            Slide("04", "Vector-Native Charts", "PaintSurface bar, line, donut, sparkline, and gauge visualizations.", ArcIcons.ChartLine),
        };

        return new Div
        {
            Class = "flex w-full max-w-[540px] flex-col gap-3",
            Children =
            [
                new Carousel
                {
                    CurrentIndex = idx,
                    CurrentIndexChanged = next => _index.Value = next,
                    ShowArrows = ShowArrows,
                    ShowDots = ShowDots,
                    Slides = slides,
                },
                new Div
                {
                    Class = "flex items-center justify-between text-xs text-muted px-1",
                    Children =
                    [
                        new UIText(string.Format(CultureInfo.InvariantCulture, "Slide {0} of {1}", idx + 1, slides.Count)) { Class = "tabular-nums font-medium" },
                        new UIText("Tip: Focus carousel & press Left / Right keys"),
                    ],
                },
            ],
        };
    }

    private static Node Slide(string num, string title, string subtitle, SvgDocument icon) => new Div
    {
        Class = "arc-aurora-hero flex min-h-[210px] w-full flex-col justify-between gap-4 px-14 py-8",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex size-10 items-center justify-center rounded-control border border-border bg-surface text-accent shadow-resting",
                        Children = [new UISvg(icon) { Class = "size-5 pointer-events-none" }],
                    },
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"Feature {num}")] },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText(title) { Class = "text-xl font-semibold tracking-tight text-foreground" },
                    new UIText(subtitle) { Class = "text-sm leading-relaxed text-secondary" },
                ],
            },
        ],
    };
}

internal sealed partial class BatchCTextShimmerDemo : Component
{
    private static readonly string[] s_steps =
    [
        "Reading 14 files",
        "Drafting a plan",
        "Writing the summary",
    ];

    private readonly State<int> _index = new(0);
    private readonly State<bool> _finished = new(false);

    protected override Node Build()
    {
        bool finished = _finished.Value;
        string current = s_steps[_index.Value % s_steps.Length];

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2 shadow-resting",
                    Children =
                    [
                        new UISvg(finished ? ArcIcons.CircleCheck : ArcIcons.Sparkles)
                        {
                            Class = finished ? "size-4 text-success pointer-events-none" : "size-4 text-accent pointer-events-none",
                        },
                        new TextShimmer
                        {
                            Text = finished ? "Summary ready" : current,
                            IsActive = !finished,
                            Class = "text-sm font-medium",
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
                            OnClick = _ =>
                            {
                                _finished.Value = false;
                                _index.Update(v => (v + 1) % s_steps.Length);
                            },
                            Children = [new UIText("Next step")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _finished.Value = true,
                            Children = [new UIText("Finish")],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCTextRevealDemo : Component
{
    private readonly State<int> _replay = new(0);

    public string Text { get; set; } = "Interfaces that feel considered from the first frame";
    public int StaggerMs { get; set; } = 45;
    public string Scale { get; set; } = "H1";

    protected override Node Build()
    {
        string textClass = Scale switch
        {
            "H2" => "justify-center text-xl font-semibold tracking-tight leading-snug",
            "Paragraph" => "justify-center text-base font-normal leading-relaxed text-secondary",
            _ => "justify-center text-2xl font-semibold tracking-tight leading-snug",
        };

        return new Div
        {
            Class = "flex w-full max-w-[540px] flex-col items-center gap-5 text-center",
            Children =
            [
                new Div
                {
                    Class = "min-h-[84px] flex w-full items-center justify-center rounded-panel border border-border bg-surface px-6 py-5 shadow-resting",
                    Children =
                    [
                        new TextReveal
                        {
                            Text = Text,
                            ReplayKey = _replay.Value,
                            StaggerMs = StaggerMs,
                            Class = textClass,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => _replay.Update(v => v + 1),
                            Children =
                            [
                                new UISvg(ArcIcons.RotateCcw) { Class = "size-3.5 pointer-events-none" },
                                new UIText("Replay reveal"),
                            ],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0}ms stagger · 8px blur", StaggerMs))],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCTextMorphDemo : Component
{
    private static readonly string[] s_statuses =
    [
        "Deploy",
        "Deploying",
        "Deployed",
        "Rolled back",
    ];

    private readonly State<int> _index = new(0);

    protected override Node Build()
    {
        int idx = _index.Value;

        return new Div
        {
            Class = "flex w-full max-w-[460px] flex-col items-center gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex min-h-[76px] w-full items-center justify-center rounded-panel border border-border bg-surface px-6 py-4 text-center shadow-resting",
                    Children =
                    [
                        new TextMorph
                        {
                            Text = s_statuses[idx],
                            Class = "text-3xl font-semibold tracking-tight",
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
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => _index.Update(v => (v + 1) % s_statuses.Length),
                            Children =
                            [
                                new UISvg(ArcIcons.RefreshCw) { Class = "size-3.5 pointer-events-none" },
                                new UIText("Next status"),
                            ],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Default,
                            Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "State {0} / {1}", idx + 1, s_statuses.Length))],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCTextMorphPriceDemo : Component
{
    private static readonly string[] s_prices =
    [
        "$12 / month",
        "$120 / year",
        "$10 / month",
    ];

    private readonly State<int> _index = new(0);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-[240px] items-center justify-center rounded-panel border border-border bg-surface px-6 py-4 shadow-resting",
                    Children =
                    [
                        new TextMorph
                        {
                            Text = s_prices[_index.Value],
                            Matching = TextMorphMatching.PrefixSuffix,
                            Class = "text-2xl font-semibold tracking-tight tabular-nums",
                        },
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _index.Update(v => (v + 1) % s_prices.Length),
                    Children = [new UIText("Change plan")],
                },
            ],
        };
    }
}

// =============================================================================
// Docs Interactive Components (getting-started, design-tokens, motion-and-corners)
// =============================================================================

internal sealed partial class BatchCGettingStartedDemo : Component
{
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        bool isDark = theme.Appearance == ArcAppearance.Dark;
        bool compact = theme.Density == ArcDensity.Compact;

        return new Div
        {
            Class = "w-full max-w-[580px]",
            Children =
            [
                new Card
                {
                    Elevated = true,
                    Children =
                    [
                        new CardHeader
                        {
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2",
                                    Children =
                                    [
                                        new CardTitle { Children = [new UIText("Arc Runtime Connected")] },
                                        new Badge
                                        {
                                            Variant = BadgeVariant.Success,
                                            ShowDot = true,
                                            Children = [new UIText(isDark ? "Dark" : "Light")],
                                        },
                                    ],
                                },
                                new CardDescription
                                {
                                    Children = [new UIText("Toggle live theme properties below — every attached AwA.Arc component updates immediately without restarting.")],
                                },
                            ],
                        },
                        new CardContent
                        {
                            Children =
                            [
                                new Div
                                {
                                    Class = "grid grid-cols-3 gap-3",
                                    Children =
                                    [
                                        StatusPill("Appearance", isDark ? "Dark" : "Light"),
                                        StatusPill("Accent", ArcTheme.Tokens.AccentPreset),
                                        StatusPill("Density", compact ? "Compact" : "Comfortable"),
                                    ],
                                },
                            ],
                        },
                        new CardFooter
                        {
                            Class = "flex-wrap",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => ArcTheme.Apply(t => t.Dark(!isDark)),
                                    Children = [new UIText(isDark ? "Switch to Light" : "Switch to Dark")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => ArcTheme.Apply(t => t.Compact(!compact)),
                                    Children = [new UIText(compact ? "Comfortable density" : "Compact density")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => Toasts?.Show("AwA.Arc ready", "Theme tokens and ToastStack are active.", ToastTone.Success),
                                    Children = [new UIText("Trigger toast")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node StatusPill(string label, string value) => new Div
    {
        Class = "flex flex-col gap-0.5 rounded-control border border-border-subtle bg-surface-muted px-3 py-2",
        Children =
        [
            new UIText(label) { Class = "text-[11px] text-muted" },
            new UIText(value) { Class = "text-xs font-semibold text-foreground capitalize" },
        ],
    };
}

internal sealed partial class BatchCThemePresetsDemo : Component
{
    private static readonly ArcAccentPreset[] s_featured =
    [
        ArcAccentPreset.Neutral,
        ArcAccentPreset.Violet,
        ArcAccentPreset.Blue,
        ArcAccentPreset.Green,
        ArcAccentPreset.Coral,
    ];

    protected override Node Build()
    {
        var current = ArcThemeManager.Current;
        var buttons = new NodeList(s_featured.Length);

        for (int i = 0; i < s_featured.Length; i++)
        {
            var preset = s_featured[i];
            bool active = !current.AccentSeed.HasValue && current.AccentPreset == preset;
            buttons.Add(new ArcButton
            {
                Key = preset.ToString(),
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => ArcTheme.Apply(t => t.Accent(preset)),
                Children = [new UIText(preset.ToString())],
            });
        }

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-2",
            Children = buttons,
        };
    }
}

internal sealed partial class BatchCDesignTokensDemo : Component
{
    private static readonly ArcAccentPreset[] s_presets = Enum.GetValues<ArcAccentPreset>();

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        var tokens = ArcTheme.Tokens;
        bool isDark = theme.Appearance == ArcAppearance.Dark;

        var accentDots = new NodeList(s_presets.Length);
        for (int i = 0; i < s_presets.Length; i++)
        {
            var preset = s_presets[i];
            bool selected = !theme.AccentSeed.HasValue && theme.AccentPreset == preset;
            string hex = Oklch.ToCssHex(ArcPalette.Resolve(preset, isDark).Accent);

            var dotBtn = new UIButton
            {
                Key = preset.ToString(),
                AriaLabel = $"Accent {preset}",
                Class = selected
                    ? "inline-flex size-7 items-center justify-center rounded-pill border-2 border-foreground cursor-pointer outline-none"
                    : "inline-flex size-7 items-center justify-center rounded-pill border border-border hover:scale-110 transition-transform cursor-pointer outline-none",
                Style = "background-color: " + hex + ";",
                OnClick = _ => ArcTheme.Apply(t => t.Accent(preset)),
            };
            dotBtn.Attributes["type"] = "button";
            accentDots.Add(dotBtn);
        }

        return new Div
        {
            Class = "flex w-full max-w-[740px] flex-col gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3 rounded-panel border border-border bg-surface px-4 py-3 shadow-resting",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-2",
                            Children = accentDots,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => ArcTheme.Apply(t => t.Dark(!isDark)),
                            Children =
                            [
                                new UISvg(isDark ? ArcIcons.Sun : ArcIcons.Moon) { Class = "size-3.5 pointer-events-none" },
                                new UIText(isDark ? "Light mode" : "Dark mode"),
                            ],
                        },
                    ],
                },
                TokenGroup("Surfaces & Accent",
                [
                    SwatchCard("Background", "--arc-background", tokens.Background),
                    SwatchCard("Surface", "--arc-surface", tokens.Surface),
                    SwatchCard("SurfaceMuted", "--arc-surface-muted", tokens.SurfaceMuted),
                    SwatchCard("Accent", "--arc-accent", tokens.Accent),
                ]),
                TokenGroup("Chart Series (OKLCH derived)",
                [
                    SwatchCard("Series1", "--arc-series-1", tokens.Series1),
                    SwatchCard("Series2", "--arc-series-2", tokens.Series2),
                    SwatchCard("Series3", "--arc-series-3", tokens.Series3),
                    SwatchCard("Series4", "--arc-series-4", tokens.Series4),
                ]),
                TokenGroup("Semantic Status",
                [
                    SwatchCard("Success", "--arc-success", tokens.Success),
                    SwatchCard("Warning", "--arc-warning", tokens.Warning),
                    SwatchCard("Danger", "--arc-danger", tokens.Danger),
                ]),
            ],
        };
    }

    private static Node TokenGroup(string title, NodeList cards) => new Div
    {
        Class = "flex flex-col gap-2",
        Children =
        [
            new UIText(title) { Class = "text-xs font-semibold uppercase tracking-wider text-muted" },
            new Div
            {
                Class = "grid grid-cols-2 sm:grid-cols-4 gap-3",
                Children = cards,
            },
        ],
    };

    private static Node SwatchCard(string name, string cssVar, Color color)
    {
        string hex = Oklch.ToCssHex(color);
        var (l, c, h) = Oklch.FromColor(color);

        return new Div
        {
            Class = "flex flex-col overflow-hidden rounded-control border border-border bg-surface shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "h-12 w-full border-b border-border-subtle",
                    Style = "background-color: " + hex + ";",
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5 p-2.5",
                    Children =
                    [
                        new UIText(name) { Class = "text-xs font-semibold text-foreground truncate" },
                        new UIText(hex) { Class = "font-mono text-[11px] text-secondary tabular-nums" },
                        new UIText(string.Format(CultureInfo.InvariantCulture, "L {0:0.00} · C {1:0.00} · H {2:0}°", l, c, h))
                        {
                            Class = "font-mono text-[10px] text-muted tabular-nums truncate",
                        },
                        new UIText(cssVar) { Class = "font-mono text-[10px] text-muted truncate" },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchCDensityTokensDemo : Component
{
    private static readonly SegmentedOption[] s_densityOptions =
    [
        new("comfortable", "Comfortable"),
        new("compact", "Compact"),
    ];

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        bool compact = tokens.Density == ArcDensity.Compact;

        return new Div
        {
            Class = "flex w-full max-w-[560px] flex-col items-center gap-4",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = s_densityOptions,
                    Value = compact ? "compact" : "comfortable",
                    ValueChanged = v => ArcTheme.Apply(t => t.Compact(v == "compact")),
                },
                new Div
                {
                    Class = "grid w-full grid-cols-3 gap-3",
                    Children =
                    [
                        GeometryTile("Control SM / MD / LG", string.Format(CultureInfo.InvariantCulture, "{0:0} / {1:0} / {2:0} px", tokens.ControlSizeSM, tokens.ControlSizeMD, tokens.ControlSizeLG)),
                        GeometryTile("Radius Control", string.Format(CultureInfo.InvariantCulture, "{0:0.##} px", tokens.RadiusControl)),
                        GeometryTile("Radius Panel", string.Format(CultureInfo.InvariantCulture, "{0:0.##} px", tokens.RadiusPanel)),
                    ],
                },
            ],
        };
    }

    private static Node GeometryTile(string label, string value) => new Div
    {
        Class = "flex flex-col gap-1 rounded-panel border border-border bg-surface px-4 py-3 shadow-resting",
        Children =
        [
            new UIText(label) { Class = "text-[11px] text-muted" },
            new UIText(value) { Class = "font-mono text-sm font-semibold tabular-nums text-foreground" },
        ],
    };
}

internal sealed partial class BatchCCornersDemo : Component
{
    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        var tokens = ArcTheme.Tokens;
        string activeCorner = theme.CornerFactor switch
        {
            0 => "square",
            double f when f > 0 && f < 1 => "half",
            _ => "default",
        };

        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        CornerButton("Default (1.0×)", activeCorner == "default", ArcCornerStyle.Default),
                        CornerButton("Half (0.5×)", activeCorner == "half", ArcCornerStyle.Half),
                        CornerButton("Square (0×)", activeCorner == "square", ArcCornerStyle.Square),
                    ],
                },
                new Div
                {
                    Class = "grid w-full grid-cols-2 sm:grid-cols-4 gap-3",
                    Children =
                    [
                        RadiusSample("Control", "rounded-control", tokens.RadiusControl),
                        RadiusSample("Panel", "rounded-panel", tokens.RadiusPanel),
                        RadiusSample("Surface", "rounded-surface", tokens.RadiusSurface),
                        RadiusSample("Pill", "rounded-pill", tokens.RadiusPill),
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcButton { Variant = ButtonVariant.Primary, Size = ControlSize.Medium, Children = [new UIText("Primary Action")] },
                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Medium, Children = [new UIText("Secondary")] },
                        new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("Live Radius")] },
                    ],
                },
            ],
        };
    }

    private static Node CornerButton(string label, bool active, ArcCornerStyle style) => new ArcButton
    {
        Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
        Size = ControlSize.Small,
        OnClick = _ => ArcTheme.Apply(t => t.Corners(style)),
        Children = [new UIText(label)],
    };

    private static Node RadiusSample(string label, string radiusClass, double px) => new Div
    {
        Class = "flex flex-col items-center justify-center gap-1.5 border border-border bg-surface p-4 shadow-resting " + radiusClass,
        Children =
        [
            new UIText(label) { Class = "text-xs font-semibold text-foreground" },
            new UIText(px >= 9999 ? "9999 px" : string.Format(CultureInfo.InvariantCulture, "{0:0.##} px", px))
            {
                Class = "font-mono text-[11px] text-muted tabular-nums",
            },
        ],
    };
}

internal sealed partial class BatchCSpringCurvesDemo : Component
{
    private static readonly ArcSpring[] s_springs = Enum.GetValues<ArcSpring>();
    private static readonly float[] s_targetDash = [4f, 4f];

    private static readonly SegmentedOption[] s_motionOptions =
    [
        new("full", "Full"),
        new("reduced", "Reduced"),
        new("off", "Off"),
    ];

    private readonly State<ArcSpring> _selectedSpring = new(ArcSpring.Snappy);
    private readonly State<double> _demoCounter = new(100);

    protected override Node Build()
    {
        var tokens = ArcTheme.Tokens;
        var currentMotion = ArcThemeManager.Current.MotionLevel;
        var spring = _selectedSpring.Value;
        var spec = ArcMotionPresets.Get(spring);
        var curve = ArcSpringCurve.For(spring);

        string motionVal = currentMotion switch
        {
            ArcMotionLevel.Reduced => "reduced",
            ArcMotionLevel.Off => "off",
            _ => "full",
        };

        var springButtons = new NodeList(s_springs.Length);
        for (int i = 0; i < s_springs.Length; i++)
        {
            var candidate = s_springs[i];
            bool active = candidate == spring;
            springButtons.Add(new ArcButton
            {
                Key = candidate.ToString(),
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _selectedSpring.Value = candidate;
                    _demoCounter.Update(v => v >= 500 ? 100 : v + 250);
                },
                Children = [new UIText(candidate.ToString())],
            });
        }

        Color strokeColor = tokens.Accent;
        Color gridColor = tokens.BorderSubtle;
        Color targetLineColor = tokens.BorderStrong;

        var surface = new PaintSurface((dc, bounds) => DrawSpringCurve(dc, bounds, curve, strokeColor, gridColor, targetLineColor))
        {
            Width = 460f,
            Height = 160f,
            Style = "width: 460px; height: 160px;",
            Class = "block",
        };

        return new Div
        {
            Class = "flex w-full max-w-[620px] flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = springButtons,
                },
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
                    Children =
                    [
                        surface,
                        new Div
                        {
                            Class = "flex flex-wrap items-center justify-between gap-3 border-t border-border-subtle pt-3 text-xs tabular-nums",
                            Children =
                            [
                                new UIText(string.Format(CultureInfo.InvariantCulture, "Stiffness {0:0} · Damping {1:0.0} · ζ {2:0.00}", spec.Stiffness, spec.Damping, spec.DampingRatio))
                                {
                                    Class = "font-mono text-secondary",
                                },
                                new UIText(string.Format(CultureInfo.InvariantCulture, "Settles in {0:0} ms", curve.SettleDuration.TotalMilliseconds))
                                {
                                    Class = "font-mono font-semibold text-accent",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = s_motionOptions,
                            Value = motionVal,
                            ValueChanged = v => ArcTheme.Apply(t => t.Motion(v switch
                            {
                                "reduced" => ArcMotionLevel.Reduced,
                                "off" => ArcMotionLevel.Off,
                                _ => ArcMotionLevel.Full,
                            })),
                        },
                        new Div
                        {
                            Class = "inline-flex items-center gap-2 rounded-control border border-border bg-surface px-3 py-1.5 shadow-resting",
                            Children =
                            [
                                new UIText("Spring readout:") { Class = "text-xs text-muted" },
                                new AnimatedCounter
                                {
                                    Value = _demoCounter.Value,
                                    Spring = spring,
                                    Class = "text-sm font-semibold text-foreground",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static void DrawSpringCurve(
        DrawingContext dc,
        Rect bounds,
        ArcSpringCurve curve,
        Color strokeColor,
        Color gridColor,
        Color targetLineColor)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        const float padX = 14f;
        const float padTop = 18f;
        const float padBottom = 14f;

        float left = bounds.Left + padX;
        float right = bounds.Right - padX;
        float top = bounds.Top + padTop;
        float bottom = bounds.Bottom - padBottom;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);

        // Map y in [0, 1.25] so bouncy overshoot above 1.0 stays cleanly inside the plot.
        const float maxY = 1.25f;
        float targetY = bottom - (1.0f / maxY) * plotH;

        var gridStroke = new Stroke(1f);
        dc.DrawLine(new Point(left, bottom), new Point(right, bottom), gridColor, gridStroke);
        dc.DrawLine(new Point(left, top), new Point(left, bottom), gridColor, gridStroke);

        var targetPath = new PathBuilder();
        targetPath.MoveTo(left, targetY);
        targetPath.LineTo(right, targetY);
        dc.StrokePath(targetPath.ToPath(), ArcColor.WithOpacity(targetLineColor, 0.7), new Stroke(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: s_targetDash));

        const int samples = 80;
        var line = new PathBuilder();
        var area = new PathBuilder();

        for (int i = 0; i <= samples; i++)
        {
            float t = (float)i / samples;
            float val = (float)curve.Evaluate(t);
            float x = left + t * plotW;
            float y = bottom - (Math.Clamp(val, -0.1f, maxY) / maxY) * plotH;
            var pt = new Point(x, y);

            if (i == 0)
            {
                line.MoveTo(pt);
                area.MoveTo(pt);
            }
            else
            {
                line.LineTo(pt);
                area.LineTo(pt);
            }
        }

        area.LineTo(right, bottom);
        area.LineTo(left, bottom);
        area.Close();

        dc.FillPath(area.ToPath(), ArcColor.WithOpacity(strokeColor, 0.14));
        dc.StrokePath(line.ToPath(), strokeColor, new Stroke(2.5f, StrokeCap.Round, StrokeJoin.Round));
        dc.FillCircle(new Point(right, targetY), 3.5f, strokeColor);
    }
}
