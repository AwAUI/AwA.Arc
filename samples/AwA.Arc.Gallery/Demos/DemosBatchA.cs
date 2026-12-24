using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using AwA.Arc;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using Orientation = AwAUI.Controls.Primitives.Orientation;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static readonly PlaygroundChoice[] s_buttonVariantChoices =
    [
        new("Primary", "Primary"),
        new("Secondary", "Secondary"),
        new("Ghost", "Ghost"),
        new("Danger", "Danger"),
        new("Text", "Text"),
    ];

    private static readonly PlaygroundChoice[] s_controlSizeChoices =
    [
        new("Small", "Small"),
        new("Medium", "Medium"),
        new("Large", "Large"),
    ];

    private static readonly PlaygroundChoice[] s_themeTransitionChoices =
    [
        new("Reveal", "Reveal"),
        new("Eclipse", "Eclipse"),
        new("Split", "Split"),
        new("Rise", "Rise"),
    ];

    private static readonly PlaygroundChoice[] s_themeButtonVariantChoices =
    [
        new("Secondary", "Secondary"),
        new("Ghost", "Ghost"),
        new("Primary", "Primary"),
    ];

    private static readonly string[] s_buttonContentPresets =
    [
        "Save changes",
        "Delete project",
        "Export report",
    ];

    private static readonly string[] s_themeTextPresets =
    [
        "Switch theme",
        "Toggle appearance",
        "Theme",
    ];

    private static readonly string[] s_switchLabelPresets =
    [
        "Email notifications",
        "Weekly digest",
        "Product updates",
    ];

    private static readonly string[] s_inputLabelPresets =
    [
        "Email",
        "Full name",
        "Company",
    ];

    private static readonly string[] s_inputPlaceholderPresets =
    [
        "you@example.com",
        "Search customers",
    ];

    private static readonly string[] s_inputDescriptionPresets =
    [
        "We never share it.",
        "Shown on your invoice.",
    ];

    private static readonly string[] s_inputErrorPresets =
    [
        "Enter a valid email address.",
    ];

    private static readonly string[] s_selectLabelPresets =
    [
        "Region",
        "Plan",
        "Time zone",
    ];

    private static readonly string[] s_selectDescriptionPresets =
    [
        "Where your workspace data is stored.",
        "You can change this later.",
    ];

    private static readonly string[] s_selectPlaceholderPresets =
    [
        "Select a region",
        "Choose one",
    ];

    private static readonly SelectOption[] s_playgroundRegions =
    [
        new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
        new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
        new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
    ];

    private static readonly SelectOption[] s_sortOrderOptions =
    [
        new("newest", "Newest first"),
        new("oldest", "Oldest first"),
        new("az", "Name, A to Z"),
    ];

    private static readonly SelectOption[] s_billingCycleOptions =
    [
        new("monthly", "Monthly"),
        new("annual", "Annual, billed up front"),
    ];

    private static readonly SelectOption[] s_themeModeOptions =
    [
        new("light", "Light"),
        new("dark", "Dark"),
        new("system", "System"),
    ];

    private static readonly SelectOption[] s_planDisabledOptions =
    [
        new("free", "Free"),
        new("pro", "Pro"),
        new("team", "Team"),
    ];

    static partial void RegisterBatchA(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterButtonsDemos(map);
        RegisterGesturesDemos(map);
        RegisterTogglesDemos(map);
        RegisterSlidersDemos(map);
        RegisterTextFieldsDemos(map);
        RegisterSpecialInputsDemos(map);
        RegisterSelectsDemos(map);
        RegisterFormsDemos(map);
    }

    private static Node BatchAGlyph(SvgDocument doc, string className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    // -------------------------------------------------------------------------
    // Playground Helpers (ArcGallery GalleryPlaygroundSnippet conventions)
    // -------------------------------------------------------------------------

    private static string GetKnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is not null ? raw.ToString() ?? fallback : fallback;

    private static bool GetKnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static double GetKnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) && raw is not null
            ? Convert.ToDouble(raw, CultureInfo.InvariantCulture)
            : fallback;

    private static ButtonVariant ParseButtonVariant(string name) => name switch
    {
        "Secondary" => ButtonVariant.Secondary,
        "Ghost" => ButtonVariant.Ghost,
        "Danger" => ButtonVariant.Danger,
        "Text" => ButtonVariant.Text,
        _ => ButtonVariant.Primary,
    };

    private static ControlSize ParseControlSize(string name) => name switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static ThemeSwitcherVariant ParseThemeTransition(string name) => name switch
    {
        "Eclipse" => ThemeSwitcherVariant.Eclipse,
        "Split" => ThemeSwitcherVariant.Split,
        "Rise" => ThemeSwitcherVariant.Rise,
        _ => ThemeSwitcherVariant.Reveal,
    };

    private static string FormatNumber(double value)
        => value.ToString("0.######", CultureInfo.InvariantCulture);

    private static string EscapeAttr(string value)
        => value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    private static string EscapeText(string value)
        => value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    private static string EscapeCSharp(string value)
        => value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);

    private static string FormatAwauiElement(
        string tag,
        List<(string Name, string Value)> attrs,
        string? inlineText = null,
        string? innerBlock = null)
    {
        const int wrapAt = 44;
        bool selfClosing = inlineText is null && innerBlock is null;
        string close = selfClosing ? " />" : ">";

        var inline = new StringBuilder("<").Append(tag);
        for (int i = 0; i < attrs.Count; i++)
        {
            inline.Append(' ').Append(attrs[i].Name).Append("=\"").Append(EscapeAttr(attrs[i].Value)).Append('"');
        }
        inline.Append(close);

        string head = inline.ToString();
        bool wrapped = inline.Length > wrapAt && attrs.Count >= 2;
        if (wrapped)
        {
            var sb = new StringBuilder("<").Append(tag);
            for (int i = 0; i < attrs.Count; i++)
            {
                sb.Append("\n    ").Append(attrs[i].Name).Append("=\"").Append(EscapeAttr(attrs[i].Value)).Append('"');
            }
            head = sb.Append(close).ToString();
        }

        if (selfClosing)
        {
            return head;
        }

        if (innerBlock is not null)
        {
            var sb = new StringBuilder(head).Append('\n');
            string[] lines = innerBlock.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                sb.Append("    ").Append(lines[i]).Append('\n');
            }
            return sb.Append("</").Append(tag).Append('>').ToString();
        }

        string safeText = EscapeText(inlineText ?? "");
        if (!wrapped && head.Length + safeText.Length + tag.Length + 3 <= 68)
        {
            return head + safeText + "</" + tag + ">";
        }

        return head + "\n    " + safeText + "\n</" + tag + ">";
    }

    private static string FormatCSharpInitializer(string typeName, List<(string Name, string Expr)> props)
    {
        if (props.Count == 0)
        {
            return "new " + typeName + "();";
        }

        if (props.Count == 1)
        {
            string single = "new " + typeName + " { " + props[0].Name + " = " + props[0].Expr + " };";
            if (single.Length <= 64 && !props[0].Expr.Contains('\n', StringComparison.Ordinal))
            {
                return single;
            }
        }

        var sb = new StringBuilder();
        sb.Append("new ").Append(typeName).AppendLine();
        sb.AppendLine("{");
        for (int i = 0; i < props.Count; i++)
        {
            sb.Append("    ").Append(props[i].Name).Append(" = ").Append(props[i].Expr).AppendLine(",");
        }
        sb.Append("};");
        return sb.ToString();
    }

    private static string IndentLines(string text, string prefix)
    {
        string[] lines = text.Split('\n');
        var sb = new StringBuilder(text.Length + lines.Length * prefix.Length);
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append(prefix).Append(lines[i]);
        }
        return sb.ToString();
    }

    // -------------------------------------------------------------------------
    // 1. Buttons (7)
    // -------------------------------------------------------------------------

    private static void RegisterButtonsDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var buttonPlayground = new ComponentPlaygroundSpec(
            "Button",
            [
                new PlaygroundKnob("Variant", PlaygroundKnobKind.Choice, "Primary", Group: "Appearance", Choices: s_buttonVariantChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("Content", PlaygroundKnobKind.Text, "Save changes", Group: "Appearance", Presets: s_buttonContentPresets),
                new PlaygroundKnob("IsLoading", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, toasts) =>
            {
                string variantName = GetKnobString(values, "Variant", "Primary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                string content = GetKnobString(values, "Content", "Save changes");
                bool isLoading = GetKnobBool(values, "IsLoading", false);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var variant = ParseButtonVariant(variantName);
                var size = ParseControlSize(sizeName);

                return new Div
                {
                    Class = "flex flex-col items-center gap-3",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = variant,
                            Size = size,
                            IsLoading = isLoading,
                            Disabled = !isEnabled,
                            OnClick = _ => toasts.Show(
                                string.IsNullOrEmpty(content) ? "Button clicked" : content,
                                variantName + " · " + sizeName,
                                variant == ButtonVariant.Danger ? ToastTone.Danger : ToastTone.Info,
                                2000),
                            Children = [new UIText(content)],
                        },
                    ],
                };
            },
            values =>
            {
                string variantName = GetKnobString(values, "Variant", "Primary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                string content = GetKnobString(values, "Content", "Save changes");
                bool isLoading = GetKnobBool(values, "IsLoading", false);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var attrs = new List<(string, string)>();
                if (!string.Equals(variantName, "Primary", StringComparison.Ordinal))
                {
                    attrs.Add(("Variant", "ButtonVariant." + variantName));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    attrs.Add(("Size", "ControlSize." + sizeName));
                }
                if (isLoading)
                {
                    attrs.Add(("IsLoading", "true"));
                }
                if (!isEnabled)
                {
                    attrs.Add(("Disabled", "true"));
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("Button", attrs, inlineText: content);
            },
            values =>
            {
                string variantName = GetKnobString(values, "Variant", "Primary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                string content = GetKnobString(values, "Content", "Save changes");
                bool isLoading = GetKnobBool(values, "IsLoading", false);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var props = new List<(string, string)>();
                if (!string.Equals(variantName, "Primary", StringComparison.Ordinal))
                {
                    props.Add(("Variant", "ButtonVariant." + variantName));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    props.Add(("Size", "ControlSize." + sizeName));
                }
                if (isLoading)
                {
                    props.Add(("IsLoading", "true"));
                }
                if (!isEnabled)
                {
                    props.Add(("Disabled", "true"));
                }
                props.Add(("Children", "[new Text(\"" + EscapeCSharp(content) + "\")]"));

                return FormatCSharpInitializer("Button", props);
            });

        map["button"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "The default button for one action, in primary, secondary, ghost, danger, and text weights, three sizes, and a loading state that keeps its width.",
                    _ => new ArcButton { Variant = ButtonVariant.Primary, Children = [new UIText("Save changes")] },
                    """
                    new Button
                    {
                        Variant = ButtonVariant.Primary,
                        Children = [new Text("Save changes")],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Button Variant="ButtonVariant.Primary">Save changes</Button>
                    """,
                    Playground: buttonPlayground),
                new ComponentDemoSection(
                    "Variants",
                    "Five visual weights: Primary for the single main action, Secondary beside it, Ghost for low-emphasis toolbars, Danger for destructive commands, and Text for inline links.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => toasts.Show("Changes saved", "Primary call to action triggered.", ToastTone.Success, 2000),
                                Children = [new UIText("Save changes")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => toasts.Show("Cancelled", "Secondary companion action clicked.", ToastTone.Default, 2000),
                                Children = [new UIText("Cancel")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => toasts.Show("Learn more", "Low-emphasis ghost button clicked.", ToastTone.Info, 2000),
                                Children = [new UIText("Learn more")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Danger,
                                OnClick = _ => toasts.Show("Delete project", "Destructive action warns before press.", ToastTone.Danger, 2200),
                                Children = [new UIText("Delete project")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Text,
                                OnClick = _ => toasts.Show("Edit", "Borderless inline text action clicked.", ToastTone.Default, 2000),
                                Children = [new UIText("Edit")],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new Button { Variant = ButtonVariant.Primary, Children = [new Text("Save changes")] },
                            new Button { Variant = ButtonVariant.Secondary, Children = [new Text("Cancel")] },
                            new Button { Variant = ButtonVariant.Ghost, Children = [new Text("Learn more")] },
                            new Button { Variant = ButtonVariant.Danger, Children = [new Text("Delete project")] },
                            new Button { Variant = ButtonVariant.Text, Children = [new Text("Edit")] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <Button Variant="ButtonVariant.Primary">Save changes</Button>
                        <Button Variant="ButtonVariant.Secondary">Cancel</Button>
                        <Button Variant="ButtonVariant.Ghost">Learn more</Button>
                        <Button Variant="ButtonVariant.Danger">Delete project</Button>
                        <Button Variant="ButtonVariant.Text">Edit</Button>
                    </div>
                    """),
                new ComponentDemoSection(
                    "Sizes",
                    "Three control heights: Small (36px), Medium (44px, default), and Large (50px).",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, Children = [new UIText("Small")] },
                            new ArcButton { Size = ControlSize.Medium, Variant = ButtonVariant.Secondary, Children = [new UIText("Medium")] },
                            new ArcButton { Size = ControlSize.Large, Variant = ButtonVariant.Secondary, Children = [new UIText("Large")] },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new Button { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, Children = [new Text("Small")] },
                            new Button { Size = ControlSize.Medium, Variant = ButtonVariant.Secondary, Children = [new Text("Medium")] },
                            new Button { Size = ControlSize.Large, Variant = ButtonVariant.Secondary, Children = [new Text("Large")] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary">Small</Button>
                        <Button Size="ControlSize.Medium" Variant="ButtonVariant.Secondary">Medium</Button>
                        <Button Size="ControlSize.Large" Variant="ButtonVariant.Secondary">Large</Button>
                    </div>
                    """),
                new ComponentDemoSection(
                    "Loading morph",
                    "Click Save to morph into the centered loading spinner while keeping the label's exact width, then settle on Saved and return to idle.",
                    _ => new ButtonLoadingMorphDemo(),
                    """
                    // Clicking Save sets IsLoading = true for 900ms, shows "Saved" for 1600ms, then resets.
                    new Button
                    {
                        Variant = ButtonVariant.Primary,
                        IsLoading = isLoading.Value,
                        OnClick = _ => TriggerSave(),
                        Children = [new Text(label.Value)],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Button Variant="ButtonVariant.Primary"
                            IsLoading="@_loading.Value"
                            OnClick="_ => Save()">
                        @_label.Value
                    </Button>

                    @code {
                        readonly State<bool> _loading = new(false);
                        readonly State<string> _label = new("Save");

                        void Save()
                        {
                            if (_loading.Peek()) return;
                            _loading.Value = true;
                            Root?.Clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
                            {
                                _loading.Value = false;
                                _label.Value = "Saved";
                                Root?.Clock.Schedule(TimeSpan.FromMilliseconds(1600), () => _label.Value = "Save");
                            });
                        }
                    }
                    """),
                new ComponentDemoSection(
                    "Disabled",
                    "Disabled state dims opacity and prevents pointer activation across Primary, Secondary, Ghost, and Danger weights.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcButton { Variant = ButtonVariant.Primary, Disabled = true, Children = [new UIText("Primary")] },
                            new ArcButton { Variant = ButtonVariant.Secondary, Disabled = true, Children = [new UIText("Secondary")] },
                            new ArcButton { Variant = ButtonVariant.Ghost, Disabled = true, Children = [new UIText("Ghost")] },
                            new ArcButton { Variant = ButtonVariant.Danger, Disabled = true, Children = [new UIText("Danger")] },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new Button { Variant = ButtonVariant.Primary, Disabled = true, Children = [new Text("Primary")] },
                            new Button { Variant = ButtonVariant.Secondary, Disabled = true, Children = [new Text("Secondary")] },
                            new Button { Variant = ButtonVariant.Ghost, Disabled = true, Children = [new Text("Ghost")] },
                            new Button { Variant = ButtonVariant.Danger, Disabled = true, Children = [new Text("Danger")] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <Button Disabled="true">Primary</Button>
                        <Button Variant="ButtonVariant.Secondary" Disabled="true">Secondary</Button>
                        <Button Variant="ButtonVariant.Ghost" Disabled="true">Ghost</Button>
                        <Button Variant="ButtonVariant.Danger" Disabled="true">Danger</Button>
                    </div>
                    """),
            ],
            [
                new("Variant", "ButtonVariant", "Primary", "Visual hierarchy: Primary, Secondary, Ghost, Danger, or Text."),
                new("Size", "ControlSize", "Medium", "Control height and padding scale: Small, Medium, or Large."),
                new("IsLoading", "bool", "false", "Shows a centered spinner while keeping the label's width and swallowing clicks."),
                new("IsPressScaleEnabled", "bool", "true", "Enables Arc's tactile spring press-scale animation."),
                new("Disabled", "bool", "false", "Disables interaction and reduces button opacity."),
                new("OnClick", "Action<PointerEvent>?", "null", "Click handler invoked on pointer activation."),
            ],
            "Use a single Primary button per section for the main call to action, pairing it with Secondary or Ghost buttons for supporting actions.");

        map["action-button"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "A submit button that shows work on itself: a pending label and spinner while running, a success check, or an error state before returning to idle.",
                    toasts => new ActionButtonDemo { Toasts = toasts },
                    """
                    new ActionButton
                    {
                        Label = "Deploy release",
                        LoadingLabel = "Deploying...",
                        SuccessLabel = "Deployed",
                        Icon = ArcIcons.Send,
                        OnActionAsync = () => Task.Delay(850),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ActionButton Label="Deploy release"
                                  LoadingLabel="Deploying..."
                                  SuccessLabel="Deployed"
                                  Icon="ArcIcons.Send"
                                  OnActionAsync="() => Task.Delay(850)" />
                    """),
                new ComponentDemoSection(
                    "Labels & Sizes",
                    "Custom pending and success labels across Small, Medium, and Large heights.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ActionButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                Icon = ArcIcons.RefreshCw,
                                Label = "Refresh",
                                SuccessLabel = "Fresh",
                                OnAction = () => { },
                            },
                            new ActionButton
                            {
                                Size = ControlSize.Medium,
                                Variant = ButtonVariant.Secondary,
                                Icon = ArcIcons.Download,
                                Label = "Export CSV",
                                SuccessLabel = "Exported",
                                OnAction = () => { },
                            },
                            new ActionButton
                            {
                                Size = ControlSize.Large,
                                Variant = ButtonVariant.Primary,
                                Icon = ArcIcons.Sparkles,
                                Label = "Publish build",
                                LoadingLabel = "Publishing...",
                                SuccessLabel = "Published",
                                OnActionAsync = () => Task.Delay(750),
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new ActionButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, Icon = ArcIcons.RefreshCw, Label = "Refresh", SuccessLabel = "Fresh", OnAction = RefreshCache },
                            new ActionButton { Size = ControlSize.Medium, Variant = ButtonVariant.Secondary, Icon = ArcIcons.Download, Label = "Export CSV", SuccessLabel = "Exported", OnAction = ExportCsv },
                            new ActionButton { Size = ControlSize.Large, Variant = ButtonVariant.Primary, Icon = ArcIcons.Sparkles, Label = "Publish build", LoadingLabel = "Publishing...", SuccessLabel = "Published", OnActionAsync = PublishAsync },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <ActionButton Size="ControlSize.Small" Variant="ButtonVariant.Secondary" Icon="ArcIcons.RefreshCw" Label="Refresh" SuccessLabel="Fresh" OnAction="RefreshCache" />
                        <ActionButton Variant="ButtonVariant.Secondary" Icon="ArcIcons.Download" Label="Export CSV" SuccessLabel="Exported" OnAction="ExportCsv" />
                        <ActionButton Size="ControlSize.Large" Icon="ArcIcons.Sparkles" Label="Publish build" LoadingLabel="Publishing..." SuccessLabel="Published" OnActionAsync="PublishAsync" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Disabled",
                    "Prevents triggering the async lifecycle while disabled.",
                    _ => new ActionButton
                    {
                        Label = "Save",
                        Disabled = true,
                    },
                    """
                    new ActionButton { Label = "Save", Disabled = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ActionButton Label="Save" Disabled="true" />
                    """),
            ],
            [
                new("Label", "string?", "null", "Idle label displayed before activation."),
                new("LoadingLabel", "string?", "null", "Text displayed while OnActionAsync is awaiting completion."),
                new("SuccessLabel", "string?", "null", "Text paired with a check glyph after completion."),
                new("ErrorLabel", "string?", "null", "Text paired with an alert glyph when the action throws."),
                new("OnActionAsync", "Func<Task>?", "null", "Asynchronous action driving loading -> success/error transitions."),
                new("FeedbackDurationMs", "int", "1600", "Milliseconds to show success/error feedback before resetting to Idle."),
            ]);

        map["button-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Document actions",
                    "Joins related actions along a shared horizontal seam with merged inner border radii and live toggle state.",
                    _ => new ButtonGroupDemo(),
                    """
                    new ButtonGroup
                    {
                        Orientation = Orientation.Horizontal,
                        Attached = true,
                        Children =
                        [
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Day")] },
                            new Button { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new Text("Week")] },
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Month")] },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ButtonGroup Attached="true">
                        <Button Variant="@VariantFor("day")" Size="ControlSize.Small" OnClick="_ => Select("day")">Day</Button>
                        <Button Variant="@VariantFor("week")" Size="ControlSize.Small" OnClick="_ => Select("week")">Week</Button>
                        <Button Variant="@VariantFor("month")" Size="ControlSize.Small" OnClick="_ => Select("month")">Month</Button>
                    </ButtonGroup>

                    @code {
                        readonly State<string> _range = new("week");

                        ButtonVariant VariantFor(string key) => _range.Value == key ? ButtonVariant.Primary : ButtonVariant.Secondary;
                        void Select(string key) => _range.Value = key;
                    }
                    """),
                new ComponentDemoSection(
                    "Vertical & Detached",
                    "Switch to vertical stacking or set Attached = false for spaced button clusters.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-start justify-center gap-8",
                        Children =
                        [
                            new ButtonGroup
                            {
                                Orientation = Orientation.Vertical,
                                Attached = true,
                                Children =
                                [
                                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [BatchAGlyph(ArcIcons.ZoomIn), new UIText("Zoom in")] },
                                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("100%")] },
                                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [BatchAGlyph(ArcIcons.ZoomOut), new UIText("Zoom out")] },
                                ],
                            },
                            new ButtonGroup
                            {
                                Orientation = Orientation.Horizontal,
                                Attached = false,
                                Children =
                                [
                                    new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("Cancel")] },
                                    new ArcButton { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new UIText("Save changes")] },
                                ],
                            },
                        ],
                    },
                    """
                    new ButtonGroup
                    {
                        Orientation = Orientation.Vertical,
                        Attached = true,
                        Children =
                        [
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Zoom in")] },
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("100%")] },
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Zoom out")] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-start gap-8">
                        <ButtonGroup Orientation="Orientation.Vertical" Attached="true">
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Zoom in</Button>
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">100%</Button>
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Zoom out</Button>
                        </ButtonGroup>

                        <ButtonGroup Attached="false">
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Cancel</Button>
                            <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small">Save changes</Button>
                        </ButtonGroup>
                    </div>
                    """),
            ],
            [
                new("Orientation", "Orientation", "Horizontal", "Arranges grouped buttons horizontally or vertically."),
                new("Attached", "bool", "true", "Merges touching borders and corner radii when true; uses gap-2 when false."),
                new("Class", "string?", "null", "Additional Tailwind utility classes merged onto the container."),
                new("Children", "NodeList?", "null", "Button elements placed inside the group."),
            ]);

        map["copy-button"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Outline",
                    "Copies text to the system clipboard and draws an animated green check confirmation before resetting.",
                    toasts => new Div
                    {
                        Class = "flex flex-col gap-4 max-w-md w-full",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-3 rounded-control border border-border bg-surface-muted px-3.5 py-2",
                                Children =
                                [
                                    new UIText("dotnet add package AwAUI.Arc") { Class = "font-mono text-xs text-foreground truncate" },
                                    new CopyButton
                                    {
                                        Text = "dotnet add package AwAUI.Arc",
                                        Variant = ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnCopy = text => toasts.Show("Copied command", text, ToastTone.Success, 2500),
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-center gap-3",
                                Children =
                                [
                                    new CopyButton
                                    {
                                        Text = "dotnet add package AwAUI.Arc",
                                        Label = "Copy",
                                        CopiedLabel = "Copied",
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Medium,
                                        OnCopy = text => toasts.Show("Copied", text, ToastTone.Success, 2200),
                                    },
                                    new CopyButton
                                    {
                                        Text = "sk_live_51H...",
                                        Label = "Copy key",
                                        CopiedLabel = "Key copied",
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Medium,
                                        OnCopy = _ => toasts.Show("API key copied", "Ready to paste in your .env file.", ToastTone.Info, 2200),
                                    },
                                    new CopyButton
                                    {
                                        Text = "https://arc.awaui.dev",
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Medium,
                                        OnCopy = text => toasts.Show("URL copied", text, ToastTone.Success, 2200),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new CopyButton { Text = "dotnet add package AwAUI.Arc", Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Medium },
                            new CopyButton { Text = "sk_live_51H...", Label = "Copy key", CopiedLabel = "Key copied", Size = ControlSize.Medium },
                            new CopyButton { Text = "https://arc.awaui.dev", Size = ControlSize.Medium },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <CopyButton Text="dotnet add package AwAUI.Arc" Label="Copy" CopiedLabel="Copied" Size="ControlSize.Medium" />
                        <CopyButton Text="sk_live_51H..." Label="Copy key" CopiedLabel="Key copied" Size="ControlSize.Medium" />
                        <CopyButton Text="https://arc.awaui.dev" Size="ControlSize.Medium" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Plain",
                    "Use Ghost chrome for compact inline color tokens, code lines, and table cells.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new CopyButton
                            {
                                Text = "#7C5CFF",
                                Label = "Copy hex",
                                CopiedLabel = "Copied",
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Medium,
                                OnCopy = hex => toasts.Show("Copied color", hex, ToastTone.Success, 2000),
                            },
                            new CopyButton
                            {
                                Text = "rgb(124 92 255)",
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Medium,
                                OnCopy = rgb => toasts.Show("Copied color", rgb, ToastTone.Success, 2000),
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new CopyButton { Text = "#7C5CFF", Label = "Copy hex", CopiedLabel = "Copied", Variant = ButtonVariant.Ghost, Size = ControlSize.Medium },
                            new CopyButton { Text = "rgb(124 92 255)", Variant = ButtonVariant.Ghost, Size = ControlSize.Medium },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <CopyButton Text="#7C5CFF" Label="Copy hex" CopiedLabel="Copied" Variant="ButtonVariant.Ghost" Size="ControlSize.Medium" />
                        <CopyButton Text="rgb(124 92 255)" Variant="ButtonVariant.Ghost" Size="ControlSize.Medium" />
                    </div>
                    """),
            ],
            [
                new("Text", "string", "\"\"", "String payload written to the clipboard on click."),
                new("Label", "string?", "null", "Optional idle label; omit for a square icon-only button."),
                new("CopiedLabel", "string?", "null", "Optional label shown during the confirmation window."),
                new("ResetDelayMs", "int", "1800", "Duration in milliseconds before reverting back to the copy icon."),
                new("Variant", "ButtonVariant", "Secondary", "Underlying Arc Button visual variant."),
                new("OnCopy", "Action<string>?", "null", "Callback invoked with the copied string."),
            ]);

        map["icon-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Eight pairs",
                    "Geometrically interpolates aligned vector contours between two ArcIcons glyphs on ArcSpring.Morph—click any tile to morph.",
                    _ => new IconMorphDemo(),
                    """
                    new IconMorph
                    {
                        Icon = ArcIcons.Play,
                        SecondaryIcon = ArcIcons.Pause,
                        IsToggled = isPlaying.Value,
                        AriaLabel = "Toggle playback",
                        OnClick = _ => isPlaying.Value = !isPlaying.Peek(),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <IconMorph Icon="ArcIcons.Play"
                               SecondaryIcon="ArcIcons.Pause"
                               IsToggled="@_playing.Value"
                               AriaLabel="Toggle playback"
                               OnClick="_ => _playing.Value = !_playing.Peek()" />

                    @code {
                        readonly State<bool> _playing = new(false);
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes",
                    "Small (16px), Medium (20px), and Large (24px) morphing glyph scales.",
                    _ => new IconMorphSizesDemo(),
                    """
                    new Div
                    {
                        Class = "flex items-center gap-4",
                        Children =
                        [
                            new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Small, OnClick = _ => Toggle() },
                            new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Medium, OnClick = _ => Toggle() },
                            new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Large, OnClick = _ => Toggle() },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex items-center gap-4">
                        <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Small" OnClick="_ => Toggle()" />
                        <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Medium" OnClick="_ => Toggle()" />
                        <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Large" OnClick="_ => Toggle()" />
                    </div>

                    @code {
                        readonly State<bool> _open = new(false);
                        void Toggle() => _open.Value = !_open.Peek();
                    }
                    """),
            ],
            [
                new("Icon", "SvgDocument?", "null", "Primary SVG glyph shown when IsToggled is false."),
                new("SecondaryIcon", "SvgDocument?", "null", "Secondary SVG glyph shown when IsToggled is true."),
                new("IsToggled", "bool", "false", "Controls which icon layer is visible and drives P16 path morphing."),
                new("Size", "ControlSize", "Medium", "Icon box and button dimensions (Small, Medium, Large)."),
                new("OnClick", "Action<PointerEvent>?", "null", "When provided, wraps the morphing icon in an accessible button."),
                new("AriaLabel", "string?", "null", "Accessible label announced by screen readers."),
            ]);

        map["split-button"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Merge strategies",
                    "Pairs a primary action trigger with an attached chevron opening nearby alternatives.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new SplitButton
                            {
                                Label = "Publish",
                                Icon = ArcIcons.Send,
                                Variant = ButtonVariant.Primary,
                                OnPrimaryClick = _ => toasts.Show("Published", "Changes are now live.", ToastTone.Success, 2400),
                                Items =
                                [
                                    new SplitButtonItem("Schedule for tomorrow", () => toasts.Show("Release scheduled", "Queued for 09:00 UTC.", ToastTone.Info, 2200), ArcIcons.Clock),
                                    new SplitButtonItem("Save as draft", () => toasts.Show("Draft saved", "You can resume editing anytime."), ArcIcons.FileText),
                                    new SplitButtonItem("Archive release", () => toasts.Show("Release archived", "Moved to archived releases.", ToastTone.Danger, 2400), ArcIcons.Archive, IsDanger: true),
                                ],
                            },
                            new SplitButton
                            {
                                Label = "Squash and merge",
                                Icon = ArcIcons.GitBranch,
                                Variant = ButtonVariant.Primary,
                                OnPrimaryClick = _ => toasts.Show("Pull request merged", "Commits squashed into main.", ToastTone.Success, 2400),
                                Items =
                                [
                                    new SplitButtonItem("Create a merge commit", () => toasts.Show("Merge commit created", "Preserved full branch history.", ToastTone.Info, 2200), ArcIcons.GitBranch),
                                    new SplitButtonItem("Rebase and merge", () => toasts.Show("Rebased and merged", "Replayed commits cleanly onto main.", ToastTone.Info, 2200), ArcIcons.GitCompareArrows),
                                    new SplitButtonItem("Close without merging", () => toasts.Show("Pull request closed", "No changes were merged.", ToastTone.Danger, 2400), ArcIcons.Trash2, IsDanger: true),
                                ],
                            },
                        ],
                    },
                    """
                    new SplitButton
                    {
                        Label = "Squash and merge",
                        Icon = ArcIcons.GitBranch,
                        OnPrimaryClick = _ => SquashAndMerge(),
                        Items =
                        [
                            new SplitButtonItem("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
                            new SplitButtonItem("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
                            new SplitButtonItem("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <SplitButton Label="Squash and merge"
                                 Icon="ArcIcons.GitBranch"
                                 OnPrimaryClick="_ => SquashAndMerge()"
                                 Items="_mergeItems" />

                    @code {
                        readonly SplitButtonItem[] _mergeItems =
                        [
                            new("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
                            new("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
                            new("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
                        ];
                    }
                    """),
                new ComponentDemoSection(
                    "Secondary & Disabled",
                    "Use Secondary for supporting toolbars or set Disabled = true when the command is unavailable.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new SplitButton
                            {
                                Label = "Export",
                                Icon = ArcIcons.Download,
                                Variant = ButtonVariant.Secondary,
                                OnPrimaryClick = _ => toasts.Show("Export started", "Downloading PNG bundle."),
                                Items =
                                [
                                    new SplitButtonItem("Export as SVG", () => toasts.Show("Exported SVG", "Vector file saved.")),
                                    new SplitButtonItem("Export tokens JSON", () => toasts.Show("Exported JSON", "Design tokens copied.")),
                                    new SplitButtonItem("Export PDF (Pro)", null, Disabled: true),
                                ],
                            },
                            new SplitButton
                            {
                                Label = "Deploy",
                                Icon = ArcIcons.Send,
                                Variant = ButtonVariant.Secondary,
                                Disabled = true,
                                Items = [new SplitButtonItem("Deploy to staging")],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new SplitButton
                            {
                                Label = "Export",
                                Icon = ArcIcons.Download,
                                Variant = ButtonVariant.Secondary,
                                OnPrimaryClick = _ => ExportPng(),
                                Items =
                                [
                                    new SplitButtonItem("Export as SVG", ExportSvg),
                                    new SplitButtonItem("Export tokens JSON", ExportJson),
                                    new SplitButtonItem("Export PDF (Pro)", null, Disabled: true),
                                ],
                            },
                            new SplitButton { Label = "Deploy", Variant = ButtonVariant.Secondary, Disabled = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-4">
                        <SplitButton Label="Export"
                                     Icon="ArcIcons.Download"
                                     Variant="ButtonVariant.Secondary"
                                     OnPrimaryClick="_ => ExportPng()"
                                     Items="_exportItems" />
                        <SplitButton Label="Deploy"
                                     Icon="ArcIcons.Send"
                                     Variant="ButtonVariant.Secondary"
                                     Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Label", "string", "\"\"", "Text displayed on the primary button half."),
                new("Icon", "SvgDocument?", "null", "Optional leading Lucide glyph inside the primary button."),
                new("OnPrimaryClick", "Action<PointerEvent>?", "null", "Handler invoked when the primary button half is clicked."),
                new("Items", "IReadOnlyList<SplitButtonItem>?", "null", "Secondary menu actions displayed in the chevron popover."),
                new("Variant", "ButtonVariant", "Primary", "Visual style shared across both button halves."),
                new("Size", "ControlSize", "Medium", "Control height scale for the split button."),
            ]);

        var themeSwitcherPlayground = new ComponentPlaygroundSpec(
            "ThemeSwitcher",
            [
                new PlaygroundKnob("Transition", PlaygroundKnobKind.Choice, "Reveal", Group: "Transition", Choices: s_themeTransitionChoices),
                new PlaygroundKnob("Variant", PlaygroundKnobKind.Choice, "Secondary", Group: "Appearance", Choices: s_themeButtonVariantChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("IsIconOnly", PlaygroundKnobKind.Switch, false, Group: "Content"),
                new PlaygroundKnob("Text", PlaygroundKnobKind.Text, "Switch theme", Group: "Content", Presets: s_themeTextPresets),
            ],
            (values, toasts) =>
            {
                string transitionName = GetKnobString(values, "Transition", "Reveal");
                string variantName = GetKnobString(values, "Variant", "Secondary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isIconOnly = GetKnobBool(values, "IsIconOnly", false);
                string text = GetKnobString(values, "Text", "Switch theme");

                var selectedTransition = ParseThemeTransition(transitionName);
                var variant = ParseButtonVariant(variantName);
                var size = ParseControlSize(sizeName);

                static Node TransitionCard(
                    string name,
                    ThemeSwitcherVariant transition,
                    bool isSelected,
                    ButtonVariant btnVariant,
                    ControlSize btnSize,
                    string labelText,
                    ToastStore toastStore)
                    => new Div
                    {
                        Class = isSelected
                            ? "flex flex-col items-center gap-2.5 rounded-panel border border-border-strong bg-surface px-4 py-3.5 shadow-resting"
                            : "flex flex-col items-center gap-2.5 rounded-panel border border-border-subtle bg-surface/75 px-4 py-3.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-center gap-2",
                                Children =
                                [
                                    new ThemeSwitcher
                                    {
                                        Transition = transition,
                                        Variant = btnVariant,
                                        Size = btnSize,
                                        Text = labelText,
                                        OnToggle = dark => toastStore.Show(
                                            (dark ? "Dark" : "Light") + " · " + name,
                                            "Full-window " + name + " transition applied.",
                                            ToastTone.Info,
                                            2000),
                                    },
                                    new ThemeSwitcher
                                    {
                                        Transition = transition,
                                        Variant = btnVariant,
                                        Size = btnSize,
                                        IsIconOnly = true,
                                        OnToggle = dark => toastStore.Show(
                                            (dark ? "Dark" : "Light") + " · " + name,
                                            "Full-window " + name + " transition applied.",
                                            ToastTone.Info,
                                            2000),
                                    },
                                ],
                            },
                            new UIText(name) { Class = isSelected ? "text-xs font-semibold text-foreground" : "text-xs text-muted" },
                        ],
                    };

                return new Div
                {
                    Class = "flex flex-col items-center gap-5 w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-2 gap-3 w-full max-w-xl",
                            Children =
                            [
                                TransitionCard("Reveal", ThemeSwitcherVariant.Reveal, selectedTransition == ThemeSwitcherVariant.Reveal, variant, size, text, toasts),
                                TransitionCard("Eclipse", ThemeSwitcherVariant.Eclipse, selectedTransition == ThemeSwitcherVariant.Eclipse, variant, size, text, toasts),
                                TransitionCard("Split", ThemeSwitcherVariant.Split, selectedTransition == ThemeSwitcherVariant.Split, variant, size, text, toasts),
                                TransitionCard("Rise", ThemeSwitcherVariant.Rise, selectedTransition == ThemeSwitcherVariant.Rise, variant, size, text, toasts),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface px-4 py-2.5",
                            Children =
                            [
                                new UIText("Active playground trigger:") { Class = "text-xs text-secondary" },
                                new ThemeSwitcher
                                {
                                    Transition = selectedTransition,
                                    Variant = variant,
                                    Size = size,
                                    IsIconOnly = isIconOnly,
                                    Text = text,
                                    OnToggle = dark => toasts.Show(
                                        (dark ? "Dark" : "Light") + " · " + transitionName,
                                        "Triggered from Playground preview.",
                                        ToastTone.Info,
                                        2000),
                                },
                            ],
                        },
                    ],
                };
            },
            values =>
            {
                string transitionName = GetKnobString(values, "Transition", "Reveal");
                string variantName = GetKnobString(values, "Variant", "Secondary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isIconOnly = GetKnobBool(values, "IsIconOnly", false);
                string text = GetKnobString(values, "Text", "Switch theme");

                var attrs = new List<(string, string)>();
                if (!string.Equals(transitionName, "Reveal", StringComparison.Ordinal))
                {
                    attrs.Add(("Transition", "ThemeSwitcherVariant." + transitionName));
                }
                if (!string.Equals(variantName, "Secondary", StringComparison.Ordinal))
                {
                    attrs.Add(("Variant", "ButtonVariant." + variantName));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    attrs.Add(("Size", "ControlSize." + sizeName));
                }
                if (isIconOnly)
                {
                    attrs.Add(("IsIconOnly", "true"));
                }
                else if (!string.Equals(text, "Switch theme", StringComparison.Ordinal))
                {
                    attrs.Add(("Text", text));
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("ThemeSwitcher", attrs);
            },
            values =>
            {
                string transitionName = GetKnobString(values, "Transition", "Reveal");
                string variantName = GetKnobString(values, "Variant", "Secondary");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isIconOnly = GetKnobBool(values, "IsIconOnly", false);
                string text = GetKnobString(values, "Text", "Switch theme");

                var props = new List<(string, string)>();
                if (!string.Equals(transitionName, "Reveal", StringComparison.Ordinal))
                {
                    props.Add(("Transition", "ThemeSwitcherVariant." + transitionName));
                }
                if (!string.Equals(variantName, "Secondary", StringComparison.Ordinal))
                {
                    props.Add(("Variant", "ButtonVariant." + variantName));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    props.Add(("Size", "ControlSize." + sizeName));
                }
                if (isIconOnly)
                {
                    props.Add(("IsIconOnly", "true"));
                }
                else if (!string.Equals(text, "Switch theme", StringComparison.Ordinal))
                {
                    props.Add(("Text", "\"" + EscapeCSharp(text) + "\""));
                }

                return FormatCSharpInitializer("ThemeSwitcher", props);
            });

        map["theme-switcher"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Variants",
                    "Click any pair (labeled or icon-only) to trigger all four full-window Arc viewport reveal transitions: Reveal, Eclipse, Split, and Rise.",
                    _ => new ThemeSwitcher
                    {
                        Transition = ThemeSwitcherVariant.Reveal,
                        Variant = ButtonVariant.Secondary,
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal, IsIconOnly = true },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse, IsIconOnly = true },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split, IsIconOnly = true },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise },
                            new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise, IsIconOnly = true },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" IsIconOnly="true" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" IsIconOnly="true" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" />
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" />
                    </div>
                    """,
                    Playground: themeSwitcherPlayground),
                new ComponentDemoSection(
                    "Handling the toggle",
                    "Listen to OnToggle to persist the user's light/dark preference or synchronize external chrome.",
                    _ => new ThemeSwitcherCallbackDemo(),
                    """
                    new ThemeSwitcher
                    {
                        Transition = ThemeSwitcherVariant.Rise,
                        Text = "",
                        ShowLabel = true,
                        OnToggle = isDark => status.Value = isDark ? "Applied Dark appearance" : "Applied Light appearance",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise"
                                       Text=""
                                       ShowLabel="true"
                                       OnToggle="HandleToggle" />
                        <text class="text-sm text-secondary">@_status.Value</text>
                    </div>

                    @code {
                        readonly State<string> _status = new("Click to persist appearance");

                        void HandleToggle(bool isDark) =>
                            _status.Value = isDark ? "Applied Dark appearance" : "Applied Light appearance";
                    }
                    """),
            ],
            [
                new("Transition", "ThemeSwitcherVariant", "Reveal", "Full-viewport snapshot transition: Reveal, Eclipse, Split, or Rise."),
                new("IsIconOnly", "bool", "false", "Renders a square icon-only sun/moon button when true (and ShowLabel is false)."),
                new("Text", "string", "\"Switch theme\"", "Button label text; set to empty string to display dynamic 'Light' / 'Dark' text."),
                new("ShowLabel", "bool", "false", "Forces the label to remain visible even when IsIconOnly is set."),
                new("Variant", "ButtonVariant", "Secondary", "Arc Button style variant for the trigger."),
                new("Size", "ControlSize", "Medium", "Control size scale (Small, Medium, Large)."),
                new("OnToggle", "Action<bool>?", "null", "Invoked with true when switching to Dark mode, false for Light."),
            ]);

        map["action-swap"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Follow & Send Cycles",
                    "Morphs smoothly through ordered states with spring width, per-character TextMorph, async spinner fold, and auto-advancing confirmations.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new ActionSwap
                            {
                                States =
                                [
                                    new("follow", "Follow", ArcIcons.Heart, ActionSwapTone.Neutral),
                                    new("following", "Following", ArcIcons.Check, ActionSwapTone.Quiet),
                                ],
                                ValueChanged = (id, state) => toasts.Show(state.Label, "ActionSwap state: " + id, ToastTone.Default, 1800),
                            },
                            new ActionSwap
                            {
                                States =
                                [
                                    new("send", "Send invite", ArcIcons.Send, ActionSwapTone.Accent),
                                    new("sent", "Sent", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "Sending", HoldForMs: 1800),
                                ],
                                OnActionAsync = (next, _) => next.Id == "sent" ? Task.Delay(750) : null,
                            },
                            new ActionSwap
                            {
                                States =
                                [
                                    new("save", "Bookmark", ArcIcons.Bookmark, ActionSwapTone.Quiet),
                                    new("saved", "Saved", ArcIcons.Check, ActionSwapTone.Success),
                                ],
                                OnActionAsync = (next, _) => next.Id == "saved" ? Task.Delay(650) : null,
                            },
                        ],
                    },
                    """
                    new ActionSwap
                    {
                        States =
                        [
                            new("send", "Send invite", ArcIcons.Send, ActionSwapTone.Accent),
                            new("sent", "Sent", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "Sending", HoldForMs: 1800),
                        ],
                        OnActionAsync = (next, _) => next.Id == "sent" ? Task.Delay(750) : null,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ActionSwap States="@_states" OnActionAsync="HandleSwapAsync" />
                    """),
            ],
            [
                new("States", "IReadOnlyList<ActionSwapItem>", "[]", "Ordered list of states cycled on press."),
                new("Value", "string?", "null", "Controlled active state Id."),
                new("OnActionAsync", "Func<ActionSwapItem, ActionSwapItem, Task?>?", "null", "Optional async handler; returns Task to show 450ms+ working phase."),
                new("FailureLabel", "string", "\"Try again\"", "Label shown for 1.8s when OnActionAsync throws."),
                new("Size", "ControlSize", "Medium", "Control height preset: Small, Medium, or Large."),
            ]);

        map["confirm-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Press, Hold & Countdown",
                    "Danger confirmation pill that morphs in place without a modal dialog, supporting one-tap confirm with 280ms arming guard, hold-to-fill, and cancellable countdown with Undo.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new ConfirmMorph
                            {
                                Label = "Delete project",
                                Prompt = "Delete project?",
                                ConfirmMode = ConfirmMorphMode.Press,
                                ConfirmAction = () => Task.Delay(650),
                                UndoAction = () => Task.Delay(500),
                                StateChanged = s =>
                                {
                                    if (s == ConfirmMorphState.Done)
                                        toasts.Show("Project deleted", "Click Undo on the pill to restore.", ToastTone.Danger, 2400);
                                },
                            },
                            new ConfirmMorph
                            {
                                Label = "Revoke key",
                                Prompt = "Hold to revoke?",
                                ConfirmLabel = "Hold",
                                DoneLabel = "Revoked",
                                ConfirmMode = ConfirmMorphMode.Hold,
                                HoldDurationMs = 900,
                                OnConfirm = () => toasts.Show("Key revoked", "API key invalidated immediately.", ToastTone.Warning, 2200),
                            },
                            new ConfirmMorph
                            {
                                Label = "Archive workspace",
                                Prompt = "Archive?",
                                ConfirmLabel = "Archive",
                                DoneLabel = "Archived",
                                Tone = ConfirmMorphTone.Neutral,
                                ConfirmMode = ConfirmMorphMode.Countdown,
                                CountdownSeconds = 3,
                                OnConfirm = () => toasts.Show("Workspace archived", null, ToastTone.Info, 2200),
                            },
                        ],
                    },
                    """
                    new ConfirmMorph
                    {
                        Label = "Delete project",
                        Prompt = "Delete project?",
                        ConfirmMode = ConfirmMorphMode.Press,
                        ConfirmAction = () => Task.Delay(650),
                        UndoAction = () => Task.Delay(500),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ConfirmMorph Label="Delete project"
                                  Prompt="Delete project?"
                                  ConfirmMode="ConfirmMorphMode.Press" />
                    """),
            ],
            [
                new("Label", "string", "\"Delete project\"", "Resting trigger label."),
                new("Prompt", "string?", "null", "Inline question shown in Confirming state; defaults to Label + '?'."),
                new("ConfirmMode", "ConfirmMorphMode", "Press", "Confirmation mode: Press, Hold, or Countdown."),
                new("Tone", "ConfirmMorphTone", "Danger", "Danger or Neutral tone for the confirmation button."),
                new("ConfirmAction", "Func<Task>?", "null", "Async action showing Pending spinner before Done/Error."),
                new("UndoAction", "Func<Task>?", "null", "Optional async Undo action displayed on Done face."),
            ]);

        map["floating-button-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Muted & Floating Trays",
                    "Canvas and editor toolbars with a single P7 morphing highlight gliding between items, deepening to 0.965x on press while buttons stay still.",
                    toasts => new Div
                    {
                        Class = "flex flex-col items-center gap-5",
                        Children =
                        [
                            new FloatingButtonGroup
                            {
                                Label = "Canvas actions",
                                Variant = FloatingButtonGroupVariant.Muted,
                                Items =
                                [
                                    new("undo", "Undo", ArcIcons.Undo2, Shortcut: "⌘Z"),
                                    new("redo", "Redo", ArcIcons.Redo2, Shortcut: "⇧⌘Z"),
                                    FloatingButtonItem.Separator("s1"),
                                    new("share", "Share", ArcIcons.Share2),
                                    new("present", "Present", ArcIcons.Play),
                                ],
                                OnAction = item => toasts.Show(item.Label, "Triggered from muted toolbar", ToastTone.Default, 1800),
                            },
                            new FloatingButtonGroup
                            {
                                Label = "Formatting toolbar",
                                Variant = FloatingButtonGroupVariant.Floating,
                                IsIconOnly = true,
                                Items =
                                [
                                    new("bold", "Bold", ArcIcons.Bold, Pressed: true, Shortcut: "⌘B"),
                                    new("italic", "Italic", ArcIcons.Italic, Shortcut: "⌘I"),
                                    new("underline", "Underline", ArcIcons.Underline, Shortcut: "⌘U"),
                                    FloatingButtonItem.Separator("s2"),
                                    new("link", "Insert link", ArcIcons.Link, Shortcut: "⌘K"),
                                ],
                                OnAction = item => toasts.Show(item.Label, "Floating selection action", ToastTone.Info, 1800),
                            },
                        ],
                    },
                    """
                    new FloatingButtonGroup
                    {
                        Label = "Canvas actions",
                        Variant = FloatingButtonGroupVariant.Floating,
                        Items =
                        [
                            new("undo", "Undo", ArcIcons.Undo2, Shortcut: "⌘Z"),
                            new("redo", "Redo", ArcIcons.Redo2, Shortcut: "⇧⌘Z"),
                            FloatingButtonItem.Separator(),
                            new("share", "Share", ArcIcons.Share2),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <FloatingButtonGroup Label="Canvas actions" Items="@_items" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<FloatingButtonItem>", "[]", "Toolbar action items and separators."),
                new("Variant", "FloatingButtonGroupVariant", "Muted", "Muted translucent tray or Floating raised overlay."),
                new("Size", "ControlSize", "Medium", "Small (30px) or Medium (36px) button height."),
                new("Orientation", "Orientation", "Horizontal", "Horizontal row or Vertical column layout."),
                new("IsIconOnly", "bool", "false", "Renders every button as icon-only with automatic Arc Tooltips."),
            ]);

        map["expanding-button-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Message & File Actions",
                    "Hover or focus an icon to glide its label open on a Morph spring while neighbors slide aside; click to confirm in place with an animated check.",
                    toasts => new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Children =
                        [
                            new ExpandingButtonGroup
                            {
                                Label = "Message actions",
                                DefaultExpandedId = "reply",
                                Items =
                                [
                                    new("reply", "Reply", ArcIcons.Reply, DoneLabel: "Replied"),
                                    new("copy", "Copy", ArcIcons.Copy, DoneLabel: "Copied"),
                                    new("pin", "Pin", ArcIcons.Pin, DoneLabel: "Pinned"),
                                    new("archive", "Archive", ArcIcons.Archive, DoneLabel: "Archived"),
                                    new("delete", "Delete", ArcIcons.Trash2, DoneLabel: "Deleted", IsDanger: true),
                                ],
                                OnAction = item => toasts.Show(item.DoneLabel ?? item.Label, "In-place confirmation triggered", ToastTone.Success, 1800),
                            },
                            new ExpandingButtonGroup
                            {
                                Label = "Compact actions",
                                Size = ControlSize.Small,
                                DefaultExpandedId = "share",
                                Items =
                                [
                                    new("share", "Share", ArcIcons.Share2, DoneLabel: "Shared"),
                                    new("bookmark", "Save", ArcIcons.Bookmark, DoneLabel: "Saved"),
                                    new("notify", "Mute", ArcIcons.Bell, DoneLabel: "Muted"),
                                ],
                            },
                        ],
                    },
                    """
                    new ExpandingButtonGroup
                    {
                        Label = "Message actions",
                        DefaultExpandedId = "reply",
                        Items =
                        [
                            new("reply", "Reply", ArcIcons.Reply, DoneLabel: "Replied"),
                            new("copy", "Copy", ArcIcons.Copy, DoneLabel: "Copied"),
                            new("archive", "Archive", ArcIcons.Archive, DoneLabel: "Archived"),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ExpandingButtonGroup Label="Message actions"
                                          DefaultExpandedId="reply"
                                          Items="@_items" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<ExpandingButtonItem>", "[]", "Icon actions with optional DoneLabel and async handlers."),
                new("DefaultExpandedId", "string?", "null", "Item id expanded at rest; defaults to first enabled item."),
                new("Size", "ControlSize", "Medium", "Small (28px) or Medium (36px) pill height."),
                new("ConfirmDurationMs", "int", "1400", "Milliseconds the in-place check + DoneLabel stay visible."),
                new("OnAction", "Action<ExpandingButtonItem>?", "null", "Callback raised when an item is activated."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 2. Gestures (2)
    // -------------------------------------------------------------------------

    private static void RegisterGesturesDemos(Dictionary<string, ComponentPageSpec> map)
    {
        map["hold-to-confirm"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Confirm a destructive action by pressing and holding to sweep the progress fill to 100%; releasing early cancels safely.",
                    toasts => new HoldToConfirmDemo { Toasts = toasts },
                    """
                    new HoldToConfirm
                    {
                        Label = "Hold to delete project",
                        ConfirmingLabel = "Keep holding...",
                        ConfirmedLabel = "Deleted",
                        HoldDurationMs = 1000,
                        Variant = ButtonVariant.Danger,
                        OnConfirm = () => toasts.Show("Confirmed", "Project removed.", ToastTone.Danger),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <HoldToConfirm Label="Hold to delete project"
                                   ConfirmingLabel="Keep holding..."
                                   ConfirmedLabel="Deleted"
                                   HoldDurationMs="1000"
                                   Variant="ButtonVariant.Danger"
                                   OnConfirm="DeleteProject" />
                    """),
                new ComponentDemoSection(
                    "Variants & Disabled",
                    "Compare Danger, Secondary, and Primary hold variants, longer durations, and disabled state.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new HoldToConfirm
                            {
                                Label = "Hold to delete",
                                ConfirmedLabel = "Deleted",
                                Variant = ButtonVariant.Danger,
                                OnConfirm = () => toasts.Show("Deleted", "Resource removed.", ToastTone.Danger, 2200),
                            },
                            new HoldToConfirm
                            {
                                Label = "Hold to archive",
                                ConfirmedLabel = "Archived",
                                Variant = ButtonVariant.Secondary,
                                OnConfirm = () => toasts.Show("Archived", "Moved to archive.", ToastTone.Info, 2200),
                            },
                            new HoldToConfirm
                            {
                                Label = "Hold 2s to revoke",
                                ConfirmingLabel = "Revoking key...",
                                ConfirmedLabel = "Revoked",
                                HoldDurationMs = 2000,
                                Variant = ButtonVariant.Danger,
                                OnConfirm = () => toasts.Show("Key revoked", "API token invalidated.", ToastTone.Warning, 2400),
                            },
                            new HoldToConfirm
                            {
                                Label = "Hold to delete",
                                Variant = ButtonVariant.Danger,
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new HoldToConfirm { Label = "Hold to delete", ConfirmedLabel = "Deleted", Variant = ButtonVariant.Danger },
                            new HoldToConfirm { Label = "Hold to archive", ConfirmedLabel = "Archived", Variant = ButtonVariant.Secondary },
                            new HoldToConfirm { Label = "Hold 2s to revoke", HoldDurationMs = 2000, ConfirmedLabel = "Revoked", Variant = ButtonVariant.Danger },
                            new HoldToConfirm { Label = "Hold to delete", Disabled = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <HoldToConfirm Label="Hold to delete" ConfirmedLabel="Deleted" Variant="ButtonVariant.Danger" />
                        <HoldToConfirm Label="Hold to archive" ConfirmedLabel="Archived" Variant="ButtonVariant.Secondary" />
                        <HoldToConfirm Label="Hold 2s to revoke" HoldDurationMs="2000" ConfirmedLabel="Revoked" />
                        <HoldToConfirm Label="Hold to delete" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Label", "string", "\"Hold to confirm\"", "Idle label before the user starts pressing."),
                new("ConfirmingLabel", "string?", "null", "Optional label shown while progress is filling."),
                new("ConfirmedLabel", "string?", "null", "Optional label paired with a check icon upon completion."),
                new("HoldDurationMs", "int", "900", "Required continuous press duration in milliseconds."),
                new("Variant", "ButtonVariant", "Danger", "Button and progress fill styling variant."),
                new("OnConfirm", "Action?", "null", "Invoked once the hold gesture reaches 100%."),
            ]);

        map["reactions"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Acknowledge a post in one tap with interactive reaction pills that toggle active accent styling and adjust counts immediately.",
                    _ => new ReactionsDemo(),
                    """
                    new Reactions
                    {
                        Items =
                        [
                            new ReactionItem("fire", "🔥", "Ship it", Count: 12, Reacted: true),
                            new ReactionItem("heart", "❤️", "Love", Count: 8),
                            new ReactionItem("rocket", "🚀", "Fast", Count: 5),
                            new ReactionItem("eyes", "👀", "Watching", Count: 3),
                        ],
                        OnToggle = updated => Console.WriteLine($"{updated.Id}: {updated.Count}"),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Reactions Items="_items" OnToggle="HandleToggle" />

                    @code {
                        readonly ReactionItem[] _items =
                        [
                            new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
                            new("heart", "❤️", "Love", Count: 8),
                            new("rocket", "🚀", "Fast", Count: 5),
                            new("eyes", "👀", "Watching", Count: 3),
                        ];

                        void HandleToggle(ReactionItem updated) => Console.WriteLine($"{updated.Id}: {updated.Count}");
                    }
                    """),
                new ComponentDemoSection(
                    "Disabled",
                    "Read-only or locked threads disable reaction toggling while keeping counts visible.",
                    _ => new Reactions
                    {
                        Disabled = true,
                        Items =
                        [
                            new ReactionItem("thumbs", "👍", "Approved", Count: 14, Reacted: true),
                            new ReactionItem("party", "🎉", "Celebrated", Count: 9),
                        ],
                    },
                    """
                    new Reactions
                    {
                        Disabled = true,
                        Items =
                        [
                            new ReactionItem("thumbs", "👍", "Approved", Count: 14, Reacted: true),
                            new ReactionItem("party", "🎉", "Celebrated", Count: 9),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Reactions Disabled="true" Items="_lockedItems" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<ReactionItem>?", "null", "Reaction pill descriptors (Id, Emoji, Label, Count, Reacted)."),
                new("OnToggle", "Action<ReactionItem>?", "null", "Invoked with the updated ReactionItem record after a chip toggles."),
                new("Disabled", "bool", "false", "Disables all reaction chips in the group."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the group container."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 3. Toggles (7)
    // -------------------------------------------------------------------------

    private static void RegisterTogglesDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var switchPlayground = new ComponentPlaygroundSpec(
            "Switch",
            [
                new PlaygroundKnob("Checked", PlaygroundKnobKind.Switch, true, Group: "State"),
                new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Email notifications", Group: "Content", Presets: s_switchLabelPresets),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, _) =>
            {
                bool isChecked = GetKnobBool(values, "Checked", true);
                string label = GetKnobString(values, "Label", "Email notifications");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                return new SwitchPlaygroundPreview
                {
                    Key = "switch-pg",
                    KnobChecked = isChecked,
                    Label = label,
                    Disabled = !isEnabled,
                };
            },
            values =>
            {
                bool isChecked = GetKnobBool(values, "Checked", true);
                string label = GetKnobString(values, "Label", "Email notifications");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var attrs = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    attrs.Add(("Label", label));
                }
                if (isChecked)
                {
                    attrs.Add(("DefaultChecked", "true"));
                }
                if (!isEnabled)
                {
                    attrs.Add(("Disabled", "true"));
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("Switch", attrs);
            },
            values =>
            {
                bool isChecked = GetKnobBool(values, "Checked", true);
                string label = GetKnobString(values, "Label", "Email notifications");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var props = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    props.Add(("Label", "\"" + EscapeCSharp(label) + "\""));
                }
                if (isChecked)
                {
                    props.Add(("DefaultChecked", "true"));
                }
                if (!isEnabled)
                {
                    props.Add(("Disabled", "true"));
                }

                return FormatCSharpInitializer("Switch", props);
            });

        map["switch"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Tactile pill switch with spring thumb glide and clickable inline label.",
                    _ => new Switch { Label = "Email notifications", DefaultChecked = true },
                    """
                    new Switch
                    {
                        Label = "Email notifications",
                        DefaultChecked = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Switch Label="Email notifications" DefaultChecked="true" />
                    """,
                    Playground: switchPlayground),
                new ComponentDemoSection(
                    "Preferences group",
                    "Multiple controlled switches updating live summary state.",
                    _ => new SwitchDemo(),
                    """
                    new Switch
                    {
                        Label = "Auto-save drafts every 30s",
                        Checked = autoSave.Value,
                        CheckedChanged = v => autoSave.Value = v,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3.5">
                        <Switch Label="Auto-save drafts every 30s" Checked="@_autoSave.Value" CheckedChanged="v => _autoSave.Value = v" />
                        <Switch Label="Desktop release notifications" Checked="@_notifications.Value" CheckedChanged="v => _notifications.Value = v" />
                        <Switch Label="Reduce motion springs" Checked="@_reducedMotion.Value" CheckedChanged="v => _reducedMotion.Value = v" />
                    </div>

                    @code {
                        readonly State<bool> _autoSave = new(true);
                        readonly State<bool> _notifications = new(true);
                        readonly State<bool> _reducedMotion = new(false);
                    }
                    """),
                new ComponentDemoSection(
                    "States",
                    "Unchecked, checked, and disabled switch states.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            new Switch { Label = "Off by default" },
                            new Switch { Label = "On by default", DefaultChecked = true },
                            new Switch { Label = "Disabled off", Disabled = true },
                            new Switch { Label = "Disabled on", DefaultChecked = true, Disabled = true },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new Switch { Label = "Off by default" },
                            new Switch { Label = "On by default", DefaultChecked = true },
                            new Switch { Label = "Disabled off", Disabled = true },
                            new Switch { Label = "Disabled on", DefaultChecked = true, Disabled = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-6">
                        <Switch Label="Off by default" />
                        <Switch Label="On by default" DefaultChecked="true" />
                        <Switch Label="Disabled off" Disabled="true" />
                        <Switch Label="Disabled on" DefaultChecked="true" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Checked", "bool?", "null", "Controlled checked state; omit for uncontrolled behavior."),
                new("DefaultChecked", "bool", "false", "Initial state when uncontrolled."),
                new("CheckedChanged", "Action<bool>?", "null", "Callback fired whenever the switch toggles."),
                new("OnCheckedChange", "Action<bool>?", "null", "Alias callback composed with CheckedChanged."),
                new("Label", "string?", "null", "Optional interactive label placed next to the switch."),
                new("Disabled", "bool", "false", "Prevents toggling and dims the control."),
            ]);

        map["checkbox"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Supports unchecked, checked, and mixed indeterminate states—try toggling individual items below.",
                    _ => new CheckboxDemo(),
                    """
                    new Checkbox
                    {
                        Label = "Include all Arc modules",
                        Checked = allSelected,
                        Indeterminate = someSelected && !allSelected,
                        CheckedChanged = next => SetAll(next),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-2.5">
                        <Checkbox Label="Include all Arc modules"
                                  Checked="@AllSelected"
                                  Indeterminate="@(SomeSelected && !AllSelected)"
                                  CheckedChanged="SetAll" />
                        <div class="ml-6 flex flex-col gap-2 border-l border-border pl-4">
                            <Checkbox Label="Design tokens (OKLCH ramps)" Checked="@_tokens.Value" CheckedChanged="v => _tokens.Value = v" />
                            <Checkbox Label="Physical spring motion" Checked="@_springs.Value" CheckedChanged="v => _springs.Value = v" />
                            <Checkbox Label="Corner shape themes" Checked="@_corners.Value" CheckedChanged="v => _corners.Value = v" />
                        </div>
                    </div>

                    @code {
                        readonly State<bool> _tokens = new(true);
                        readonly State<bool> _springs = new(true);
                        readonly State<bool> _corners = new(false);
                        bool AllSelected => _tokens.Value && _springs.Value && _corners.Value;
                        bool SomeSelected => _tokens.Value || _springs.Value || _corners.Value;
                        void SetAll(bool next) { _tokens.Value = next; _springs.Value = next; _corners.Value = next; }
                    }
                    """),
                new ComponentDemoSection(
                    "States",
                    "Static overview of unchecked, checked, indeterminate, and disabled checkboxes.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            new Checkbox { Label = "Unchecked" },
                            new Checkbox { Label = "Checked", DefaultChecked = true },
                            new Checkbox { Label = "Indeterminate", Indeterminate = true },
                            new Checkbox { Label = "Disabled", DefaultChecked = true, Disabled = true },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new Checkbox { Label = "Unchecked" },
                            new Checkbox { Label = "Checked", DefaultChecked = true },
                            new Checkbox { Label = "Indeterminate", Indeterminate = true },
                            new Checkbox { Label = "Disabled", DefaultChecked = true, Disabled = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-6">
                        <Checkbox Label="Unchecked" />
                        <Checkbox Label="Checked" DefaultChecked="true" />
                        <Checkbox Label="Indeterminate" Indeterminate="true" />
                        <Checkbox Label="Disabled" DefaultChecked="true" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Checked", "bool?", "null", "Controlled checked value."),
                new("DefaultChecked", "bool", "false", "Initial checked value when uncontrolled."),
                new("Indeterminate", "bool", "false", "Renders the mixed dash indicator and aria-checked='mixed'."),
                new("IndeterminateChanged", "Action<bool>?", "null", "Invoked with false when an indeterminate box is clicked."),
                new("CheckedChanged", "Action<bool>?", "null", "Callback invoked when checked state changes."),
                new("Label", "string?", "null", "Optional clickable label adjacent to the checkbox."),
            ]);

        map["radio-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Mutually exclusive choices with crisp accent indicator dots and optional supporting descriptions.",
                    _ => new RadioGroupDemo(),
                    """
                    new RadioGroup
                    {
                        Value = mode.Value,
                        ValueChanged = v => mode.Value = v,
                        Children =
                        [
                            new RadioGroupItem { Value = "instant", Label = "Instant", Description = "Snappy 120Hz spring response for desktop precision." },
                            new RadioGroupItem { Value = "balanced", Label = "Balanced", Description = "Arc's default physical damping curve." },
                            new RadioGroupItem { Value = "reduced", Label = "Reduced motion", Description = "Gentle opacity crossfades without overshoot." },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <RadioGroup Value="@_mode.Value" ValueChanged="v => _mode.Value = v">
                        <RadioGroupItem Value="instant" Label="Instant" Description="Snappy 120Hz spring response for desktop precision." />
                        <RadioGroupItem Value="balanced" Label="Balanced" Description="Arc's default physical damping curve." />
                        <RadioGroupItem Value="reduced" Label="Reduced motion" Description="Gentle opacity crossfades without overshoot." />
                    </RadioGroup>

                    @code {
                        readonly State<string> _mode = new("balanced");
                    }
                    """),
                new ComponentDemoSection(
                    "Horizontal layout",
                    "Set Orientation = Orientation.Horizontal for compact inline option rows.",
                    _ => new RadioGroup
                    {
                        Orientation = Orientation.Horizontal,
                        DefaultValue = "comfortable",
                        Children =
                        [
                            new RadioGroupItem { Value = "compact", Label = "Compact" },
                            new RadioGroupItem { Value = "comfortable", Label = "Comfortable" },
                            new RadioGroupItem { Value = "spacious", Label = "Spacious" },
                            new RadioGroupItem { Value = "custom", Label = "Custom (Locked)", Disabled = true },
                        ],
                    },
                    """
                    new RadioGroup
                    {
                        Orientation = Orientation.Horizontal,
                        DefaultValue = "comfortable",
                        Children =
                        [
                            new RadioGroupItem { Value = "compact", Label = "Compact" },
                            new RadioGroupItem { Value = "comfortable", Label = "Comfortable" },
                            new RadioGroupItem { Value = "spacious", Label = "Spacious" },
                            new RadioGroupItem { Value = "custom", Label = "Custom (Locked)", Disabled = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <RadioGroup Orientation="Orientation.Horizontal" DefaultValue="comfortable">
                        <RadioGroupItem Value="compact" Label="Compact" />
                        <RadioGroupItem Value="comfortable" Label="Comfortable" />
                        <RadioGroupItem Value="spacious" Label="Spacious" />
                        <RadioGroupItem Value="custom" Label="Custom (Locked)" Disabled="true" />
                    </RadioGroup>
                    """),
            ],
            [
                new("Value", "string?", "null", "Controlled selected item value."),
                new("DefaultValue", "string", "\"\"", "Initial selected value when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Callback invoked with the newly selected item's Value."),
                new("Orientation", "Orientation", "Vertical", "Layout direction for RadioGroupItem children."),
                new("Disabled", "bool", "false", "Disables all radio items in the group."),
            ]);

        map["radio-cards"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Selectable bordered option cards with Lucide icons, badges, descriptions, and active accent rings.",
                    _ => new RadioCardsDemo(),
                    """
                    new RadioCards
                    {
                        Columns = 3,
                        Value = plan.Value,
                        ValueChanged = v => plan.Value = v,
                        Options =
                        [
                            new RadioCardOption("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
                            new RadioCardOption("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
                            new RadioCardOption("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <RadioCards Columns="3"
                                Options="_plans"
                                Value="@_plan.Value"
                                ValueChanged="v => _plan.Value = v" />

                    @code {
                        readonly State<string> _plan = new("pro");
                        readonly RadioCardOption[] _plans =
                        [
                            new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
                            new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
                            new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
                        ];
                    }
                    """),
            ],
            [
                new("Options", "IReadOnlyList<RadioCardOption>?", "null", "Card option records (Value, Title, Description, Badge, Icon, IsEnabled)."),
                new("Value", "string?", "null", "Controlled active card value."),
                new("DefaultValue", "string", "\"\"", "Initial active card value when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Invoked when a different card is selected."),
                new("Columns", "int", "2", "Number of grid columns used to lay out the cards."),
                new("Disabled", "bool", "false", "Disables all cards in the group."),
            ]);

        map["segmented-control"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Compact pill mode selector with an elevated active thumb surface and optional icons.",
                    _ => new SegmentedControlDemo(),
                    """
                    new SegmentedControl
                    {
                        Value = view.Value,
                        ValueChanged = v => view.Value = v,
                        Options =
                        [
                            new SegmentedOption("overview", "Overview", ArcIcons.LayoutGrid),
                            new SegmentedOption("analytics", "Analytics", ArcIcons.ChartLine),
                            new SegmentedOption("settings", "Settings", ArcIcons.Settings),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <SegmentedControl Options="_views"
                                      Value="@_view.Value"
                                      ValueChanged="v => _view.Value = v" />

                    @code {
                        readonly State<string> _view = new("overview");
                        readonly SegmentedOption[] _views =
                        [
                            new("overview", "Overview", ArcIcons.LayoutGrid),
                            new("analytics", "Analytics", ArcIcons.ChartLine),
                            new("settings", "Settings", ArcIcons.Settings),
                        ];
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes & Full width",
                    "Small, Medium, and Large tracks plus stretched FullWidth mode.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3 w-full max-w-md",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                DefaultValue = "1d",
                                Options =
                                [
                                    new SegmentedOption("1d", "24H"),
                                    new SegmentedOption("7d", "7D"),
                                    new SegmentedOption("30d", "30D"),
                                    new SegmentedOption("1y", "1Y"),
                                ],
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Medium,
                                FullWidth = true,
                                DefaultValue = "preview",
                                Options =
                                [
                                    new SegmentedOption("preview", "Preview"),
                                    new SegmentedOption("code", "Code"),
                                    new SegmentedOption("tokens", "Tokens"),
                                ],
                            },
                        ],
                    },
                    """
                    new SegmentedControl
                    {
                        Size = ControlSize.Medium,
                        FullWidth = true,
                        DefaultValue = "preview",
                        Options =
                        [
                            new SegmentedOption("preview", "Preview"),
                            new SegmentedOption("code", "Code"),
                            new SegmentedOption("tokens", "Tokens"),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3 w-full max-w-md">
                        <SegmentedControl Size="ControlSize.Small" DefaultValue="1d" Options="_ranges" />
                        <SegmentedControl FullWidth="true" DefaultValue="preview" Options="_tabs" />
                    </div>
                    """),
            ],
            [
                new("Options", "IReadOnlyList<SegmentedOption>?", "null", "Segment items (Value, Label, Icon, IsEnabled)."),
                new("Value", "string?", "null", "Controlled active segment value."),
                new("DefaultValue", "string", "\"\"", "Initial selected value (defaults to first option)."),
                new("ValueChanged", "Action<string>?", "null", "Callback fired when selection changes."),
                new("Size", "ControlSize", "Medium", "Segment height and text size scale."),
                new("FullWidth", "bool", "false", "Stretches segments equally across the full container width."),
            ]);

        map["billing-toggle"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Monthly vs. annual cadence switcher with an inline savings pill that updates live pricing.",
                    _ => new BillingToggleDemo(),
                    """
                    new BillingToggle
                    {
                        Period = period.Value,
                        PeriodChanged = p => period.Value = p,
                        SavingsBadge = "Save 20%",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <BillingToggle Period="@_period.Value"
                                   PeriodChanged="p => _period.Value = p"
                                   SavingsBadge="Save 20%" />

                    @code {
                        readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
                    }
                    """),
            ],
            [
                new("Period", "BillingPeriod?", "null", "Controlled cadence (BillingPeriod.Monthly or BillingPeriod.Annual)."),
                new("DefaultPeriod", "BillingPeriod", "Monthly", "Initial billing cadence when uncontrolled."),
                new("PeriodChanged", "Action<BillingPeriod>?", "null", "Callback invoked when the user switches billing cadence."),
                new("MonthlyLabel", "string", "\"Monthly\"", "Label text for the monthly option."),
                new("AnnualLabel", "string", "\"Annual\"", "Label text for the annual option."),
                new("SavingsBadge", "string?", "\"Save 20%\"", "Optional green pill rendered next to the annual label."),
            ]);

        map["rating"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Interactive star rating with pointer hover preview and Left/Right arrow keyboard stepping.",
                    _ => new RatingDemo(),
                    """
                    new Rating
                    {
                        Value = score.Value,
                        ValueChanged = v => score.Value = v,
                        Max = 5,
                        Size = ControlSize.Large,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex items-center gap-3">
                        <Rating Value="@_score.Value"
                                ValueChanged="v => _score.Value = v"
                                Max="5"
                                Size="ControlSize.Large" />
                        <Badge>@_score.Value / 5</Badge>
                    </div>

                    @code {
                        readonly State<int> _score = new(4);
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes & Read-only",
                    "Small, Medium, and Large star scales alongside a non-interactive read-only display.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new Div { Class = "flex items-center gap-3", Children = [new UIText("Small") { Class = "w-20 text-xs text-secondary" }, new Rating { Size = ControlSize.Small, DefaultValue = 3 }] },
                            new Div { Class = "flex items-center gap-3", Children = [new UIText("Medium") { Class = "w-20 text-xs text-secondary" }, new Rating { Size = ControlSize.Medium, DefaultValue = 4 }] },
                            new Div { Class = "flex items-center gap-3", Children = [new UIText("Large") { Class = "w-20 text-xs text-secondary" }, new Rating { Size = ControlSize.Large, DefaultValue = 5 }] },
                            new Div { Class = "flex items-center gap-3", Children = [new UIText("Read-only") { Class = "w-20 text-xs text-secondary" }, new Rating { DefaultValue = 4, ReadOnly = true }] },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new Rating { Size = ControlSize.Small, DefaultValue = 3 },
                            new Rating { Size = ControlSize.Medium, DefaultValue = 4 },
                            new Rating { Size = ControlSize.Large, DefaultValue = 5 },
                            new Rating { DefaultValue = 4, ReadOnly = true },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3">
                        <Rating Size="ControlSize.Small" DefaultValue="3" />
                        <Rating Size="ControlSize.Medium" DefaultValue="4" />
                        <Rating Size="ControlSize.Large" DefaultValue="5" />
                        <Rating DefaultValue="4" ReadOnly="true" />
                    </div>
                    """),
            ],
            [
                new("Value", "int?", "null", "Controlled star rating between 0 and Max."),
                new("DefaultValue", "int", "0", "Initial rating when uncontrolled."),
                new("ValueChanged", "Action<int>?", "null", "Callback fired when a star is clicked or stepped via keyboard."),
                new("Max", "int", "5", "Total number of stars rendered."),
                new("ReadOnly", "bool", "false", "Displays filled stars without hover or click interaction."),
                new("Size", "ControlSize", "Medium", "Star glyph size: Small, Medium, or Large."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 4. Sliders (2)
    // -------------------------------------------------------------------------

    private static void RegisterSlidersDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var sliderPlayground = new ComponentPlaygroundSpec(
            "Slider",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 64, Group: "Value", Min: 0, Max: 100, Step: 1, IsInteger: true),
                new PlaygroundKnob("Max", PlaygroundKnobKind.Number, 100, Group: "Value", Min: 10, Max: 200, Step: 10, IsInteger: true),
                new PlaygroundKnob("Step", PlaygroundKnobKind.Number, 1, Group: "Value", Min: 1, Max: 25, Step: 1, IsInteger: true),
                new PlaygroundKnob("ShowValue", PlaygroundKnobKind.Switch, true, Group: "Value"),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, _) =>
            {
                double val = GetKnobDouble(values, "Value", 64);
                double max = Math.Max(10, GetKnobDouble(values, "Max", 100));
                double step = Math.Max(1, GetKnobDouble(values, "Step", 1));
                bool showValue = GetKnobBool(values, "ShowValue", true);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                return new SliderPlaygroundPreview
                {
                    Key = "slider-pg",
                    KnobValue = Math.Clamp(val, 0, max),
                    Max = max,
                    Step = step,
                    ShowValue = showValue,
                    Disabled = !isEnabled,
                };
            },
            values =>
            {
                double val = GetKnobDouble(values, "Value", 64);
                double max = Math.Max(10, GetKnobDouble(values, "Max", 100));
                double step = Math.Max(1, GetKnobDouble(values, "Step", 1));
                bool showValue = GetKnobBool(values, "ShowValue", true);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var attrs = new List<(string, string)>
                {
                    ("DefaultValue", FormatNumber(Math.Clamp(val, 0, max))),
                };
                if (Math.Abs(max - 100) > 1e-6)
                {
                    attrs.Add(("Max", FormatNumber(max)));
                }
                if (Math.Abs(step - 1) > 1e-6)
                {
                    attrs.Add(("Step", FormatNumber(step)));
                }
                if (showValue)
                {
                    attrs.Add(("ShowValue", "true"));
                }
                if (!isEnabled)
                {
                    attrs.Add(("Disabled", "true"));
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("Slider", attrs);
            },
            values =>
            {
                double val = GetKnobDouble(values, "Value", 64);
                double max = Math.Max(10, GetKnobDouble(values, "Max", 100));
                double step = Math.Max(1, GetKnobDouble(values, "Step", 1));
                bool showValue = GetKnobBool(values, "ShowValue", true);
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var props = new List<(string, string)>
                {
                    ("DefaultValue", FormatNumber(Math.Clamp(val, 0, max))),
                };
                if (Math.Abs(max - 100) > 1e-6)
                {
                    props.Add(("Max", FormatNumber(max)));
                }
                if (Math.Abs(step - 1) > 1e-6)
                {
                    props.Add(("Step", FormatNumber(step)));
                }
                if (showValue)
                {
                    props.Add(("ShowValue", "true"));
                }
                if (!isEnabled)
                {
                    props.Add(("Disabled", "true"));
                }

                return FormatCSharpInitializer("Slider", props);
            });

        map["slider"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Pointer-captured range slider with keyboard stepping and optional tabular value readout.",
                    _ => new Slider { DefaultValue = 64, Min = 0, Max = 100, ShowValue = true },
                    """
                    new Slider
                    {
                        DefaultValue = 64,
                        ShowValue = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Slider DefaultValue="64" ShowValue="true" />
                    """,
                    Playground: sliderPlayground),
                new ComponentDemoSection(
                    "Presets & Readout",
                    "Bind Value and ValueChanged to pair a slider with quick preset buttons.",
                    _ => new SliderDemo(),
                    """
                    new Slider
                    {
                        Value = volume.Value,
                        ValueChanged = v => volume.Value = v,
                        Min = 0,
                        Max = 100,
                        Step = 1,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3 w-full max-w-md">
                        <div class="flex items-center justify-between">
                            <text class="text-sm font-medium">Output gain</text>
                            <Badge Variant="BadgeVariant.Secondary">@Math.Round(_gain.Value)%</Badge>
                        </div>
                        <Slider Value="@_gain.Value" ValueChanged="v => _gain.Value = v" Min="0" Max="100" Step="1" />
                    </div>

                    @code {
                        readonly State<double> _gain = new(65);
                    }
                    """),
                new ComponentDemoSection(
                    "Stepped & Disabled",
                    "Custom negative-to-positive stepped ranges and disabled state.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-4 w-full max-w-md",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText("Balance (-50 to +50, step 10)") { Class = "text-xs font-medium text-secondary" },
                                    new Slider { Min = -50, Max = 50, Step = 10, DefaultValue = 10, ShowValue = true },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText("Disabled slider") { Class = "text-xs font-medium text-muted" },
                                    new Slider { Min = 0, Max = 100, DefaultValue = 40, ShowValue = true, Disabled = true },
                                ],
                            },
                        ],
                    },
                    """
                    new Slider { Min = -50, Max = 50, Step = 10, DefaultValue = 10, ShowValue = true };
                    new Slider { DefaultValue = 40, ShowValue = true, Disabled = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-4 w-full max-w-md">
                        <Slider Min="-50" Max="50" Step="10" DefaultValue="10" ShowValue="true" />
                        <Slider DefaultValue="40" ShowValue="true" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Value", "double?", "null", "Controlled numeric value clamped to [Min, Max]."),
                new("DefaultValue", "double?", "null", "Initial value when uncontrolled (defaults to Min)."),
                new("ValueChanged", "Action<double>?", "null", "Callback fired as the thumb drags or steps."),
                new("Min / Max", "double", "0 / 100", "Inclusive lower and upper bounds."),
                new("Step", "double", "1", "Snap increment for pointer drag and arrow keys."),
                new("ShowValue", "bool", "false", "Displays a tabular-nums value label beside the track."),
            ]);

        map["elastic-slider"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Signature Arc slider: drag past either end to experience RubberBand overscroll and snappy MotionValue spring return.",
                    _ => new ElasticSliderDemo(),
                    """
                    new ElasticSlider
                    {
                        Value = brightness.Value,
                        ValueChanged = v => brightness.Value = v,
                        Min = 0,
                        Max = 100,
                        LeadingIcon = ArcIcons.Moon,
                        TrailingIcon = ArcIcons.Sun,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-5 w-full max-w-md">
                        <ElasticSlider Value="@_volume.Value"
                                       ValueChanged="v => _volume.Value = v"
                                       LeadingIcon="ArcIcons.Minus"
                                       TrailingIcon="ArcIcons.Volume2" />
                        <ElasticSlider Value="@_brightness.Value"
                                       ValueChanged="v => _brightness.Value = v"
                                       LeadingIcon="ArcIcons.Moon"
                                       TrailingIcon="ArcIcons.Sun" />
                    </div>

                    @code {
                        readonly State<double> _volume = new(72);
                        readonly State<double> _brightness = new(54);
                    }
                    """),
            ],
            [
                new("Value", "double?", "null", "Controlled numeric slider value."),
                new("DefaultValue", "double?", "null", "Initial value when uncontrolled."),
                new("ValueChanged", "Action<double>?", "null", "Callback invoked on drag or keyboard changes."),
                new("Min / Max / Step", "double", "0 / 100 / 1", "Range limits and snapping increment."),
                new("LeadingIcon", "SvgDocument?", "null", "Icon placed left of the track that nudges with left overscroll."),
                new("TrailingIcon", "SvgDocument?", "null", "Icon placed right of the track that nudges with right overscroll."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 5. TextFields (6)
    // -------------------------------------------------------------------------

    private static void RegisterTextFieldsDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var inputPlayground = new ComponentPlaygroundSpec(
            "Input",
            [
                new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Email", Group: "Content", Presets: s_inputLabelPresets),
                new PlaygroundKnob("Placeholder", PlaygroundKnobKind.Text, "you@example.com", Group: "Content", Presets: s_inputPlaceholderPresets),
                new PlaygroundKnob("Description", PlaygroundKnobKind.Text, "", Group: "Content", Presets: s_inputDescriptionPresets),
                new PlaygroundKnob("Value", PlaygroundKnobKind.Text, "", Group: "Content"),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
                new PlaygroundKnob("ReadOnly", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("IsInvalid", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("ErrorMessage", PlaygroundKnobKind.Text, "", Group: "State", Presets: s_inputErrorPresets),
            ],
            (values, _) =>
            {
                string label = GetKnobString(values, "Label", "Email");
                string placeholder = GetKnobString(values, "Placeholder", "you@example.com");
                string description = GetKnobString(values, "Description", "");
                string val = GetKnobString(values, "Value", "");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);
                bool readOnly = GetKnobBool(values, "ReadOnly", false);
                bool isInvalid = GetKnobBool(values, "IsInvalid", false);
                string errorMessage = GetKnobString(values, "ErrorMessage", "");

                return new InputPlaygroundPreview
                {
                    Key = "input-pg",
                    Label = label,
                    Placeholder = placeholder,
                    Description = description,
                    KnobValue = val,
                    Size = ParseControlSize(sizeName),
                    Disabled = !isEnabled,
                    ReadOnly = readOnly,
                    Invalid = isInvalid || !string.IsNullOrEmpty(errorMessage),
                    ErrorMessage = errorMessage,
                };
            },
            values =>
            {
                string label = GetKnobString(values, "Label", "Email");
                string placeholder = GetKnobString(values, "Placeholder", "you@example.com");
                string description = GetKnobString(values, "Description", "");
                string val = GetKnobString(values, "Value", "");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);
                bool readOnly = GetKnobBool(values, "ReadOnly", false);
                bool isInvalid = GetKnobBool(values, "IsInvalid", false);
                string errorMessage = GetKnobString(values, "ErrorMessage", "");
                bool effectiveInvalid = isInvalid || !string.IsNullOrEmpty(errorMessage);

                var inputAttrs = new List<(string, string)>();
                if (!string.IsNullOrEmpty(val))
                {
                    inputAttrs.Add(("Value", val));
                }
                if (!string.IsNullOrEmpty(placeholder))
                {
                    inputAttrs.Add(("Placeholder", placeholder));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    inputAttrs.Add(("Size", "ControlSize." + sizeName));
                }
                if (effectiveInvalid)
                {
                    inputAttrs.Add(("Invalid", "true"));
                }
                if (readOnly)
                {
                    inputAttrs.Add(("ReadOnly", "true"));
                }
                if (!isEnabled)
                {
                    inputAttrs.Add(("Disabled", "true"));
                }

                string inputTag = FormatAwauiElement("Input", inputAttrs);

                var formAttrs = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    formAttrs.Add(("Label", label));
                }
                if (!string.IsNullOrEmpty(description))
                {
                    formAttrs.Add(("Description", description));
                }
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    formAttrs.Add(("Error", errorMessage));
                }

                if (formAttrs.Count == 0)
                {
                    return "@using AwA.Arc\n\n" + inputTag;
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("FormItem", formAttrs, innerBlock: inputTag);
            },
            values =>
            {
                string label = GetKnobString(values, "Label", "Email");
                string placeholder = GetKnobString(values, "Placeholder", "you@example.com");
                string description = GetKnobString(values, "Description", "");
                string val = GetKnobString(values, "Value", "");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);
                bool readOnly = GetKnobBool(values, "ReadOnly", false);
                bool isInvalid = GetKnobBool(values, "IsInvalid", false);
                string errorMessage = GetKnobString(values, "ErrorMessage", "");
                bool effectiveInvalid = isInvalid || !string.IsNullOrEmpty(errorMessage);

                var inputProps = new List<(string, string)>();
                if (!string.IsNullOrEmpty(val))
                {
                    inputProps.Add(("Value", "\"" + EscapeCSharp(val) + "\""));
                }
                if (!string.IsNullOrEmpty(placeholder))
                {
                    inputProps.Add(("Placeholder", "\"" + EscapeCSharp(placeholder) + "\""));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    inputProps.Add(("Size", "ControlSize." + sizeName));
                }
                if (effectiveInvalid)
                {
                    inputProps.Add(("Invalid", "true"));
                }
                if (readOnly)
                {
                    inputProps.Add(("ReadOnly", "true"));
                }
                if (!isEnabled)
                {
                    inputProps.Add(("Disabled", "true"));
                }

                string inputInit = FormatCSharpInitializer("Input", inputProps).TrimEnd(';');

                var formProps = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    formProps.Add(("Label", "\"" + EscapeCSharp(label) + "\""));
                }
                if (!string.IsNullOrEmpty(description))
                {
                    formProps.Add(("Description", "\"" + EscapeCSharp(description) + "\""));
                }
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    formProps.Add(("Error", "\"" + EscapeCSharp(errorMessage) + "\""));
                }

                if (formProps.Count == 0)
                {
                    return inputInit + ";";
                }

                formProps.Add(("Children", "[\n" + IndentLines(inputInit, "        ") + "\n    ]"));
                return FormatCSharpInitializer("FormItem", formProps);
            });

        map["input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Single-line text field paired with FormItem labels, descriptions, validation errors, and live controlled state.",
                    _ => new FormItem
                    {
                        Label = "Email",
                        Class = "w-full max-w-[360px]",
                        Children = [new ArcInput { Placeholder = "you@example.com" }],
                    },
                    """
                    new FormItem
                    {
                        Label = "Email",
                        Children = [new Input { Placeholder = "you@example.com" }],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <FormItem Label="Email">
                        <Input Placeholder="you@example.com" />
                    </FormItem>
                    """,
                    Playground: inputPlayground),
                new ComponentDemoSection(
                    "Sizes",
                    "Small (36px), Medium (44px, default), and Large (50px) field heights.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-4 w-full max-w-[360px]",
                        Children =
                        [
                            new FormItem { Label = "Small", Children = [new ArcInput { Size = ControlSize.Small, Placeholder = "36px tall" }] },
                            new FormItem { Label = "Medium", Children = [new ArcInput { Size = ControlSize.Medium, Placeholder = "44px tall (default)" }] },
                            new FormItem { Label = "Large", Children = [new ArcInput { Size = ControlSize.Large, Placeholder = "50px tall" }] },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-col gap-4 max-w-[360px]",
                        Children =
                        [
                            new FormItem { Label = "Small", Children = [new Input { Size = ControlSize.Small, Placeholder = "36px tall" }] },
                            new FormItem { Label = "Medium", Children = [new Input { Placeholder = "44px tall (default)" }] },
                            new FormItem { Label = "Large", Children = [new Input { Size = ControlSize.Large, Placeholder = "50px tall" }] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-4 max-w-[360px]">
                        <FormItem Label="Small">
                            <Input Size="ControlSize.Small" Placeholder="36px tall" />
                        </FormItem>
                        <FormItem Label="Medium">
                            <Input Placeholder="44px tall (default)" />
                        </FormItem>
                        <FormItem Label="Large">
                            <Input Size="ControlSize.Large" Placeholder="50px tall" />
                        </FormItem>
                    </div>
                    """),
                new ComponentDemoSection(
                    "Variants & Slots",
                    "Leading icons, trailing keycaps, and borderless Ghost chrome that appears on hover or focus.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-4 w-full max-w-[360px]",
                        Children =
                        [
                            new InputDemo(),
                            new ArcInput { Variant = FieldVariant.Ghost, Placeholder = "Ghost variant — blends until hovered or focused" },
                        ],
                    },
                    """
                    new Input
                    {
                        Value = email.Value,
                        ValueChanged = v => email.Value = v,
                        Placeholder = "you@company.com",
                        Leading = new AwAUI.UI.Svg(ArcIcons.Mail) { Class = "size-4 text-muted" },
                        Trailing = new Kbd { Text = "@" },
                    };
                    new Input { Variant = FieldVariant.Ghost, Placeholder = "Ghost variant" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-4 max-w-[360px]">
                        <Input Value="@_email.Value"
                               ValueChanged="v => _email.Value = v"
                               Placeholder="you@company.com"
                               Leading="_mailIcon"
                               Trailing="_atBadge" />
                        <Input Variant="FieldVariant.Ghost" Placeholder="Ghost variant — blends until hovered or focused" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Validation & States",
                    "Invalid danger ring paired with an alert message, read-only text selection, and disabled chrome.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-4 w-full max-w-[360px]",
                        Children =
                        [
                            new FormItem
                            {
                                Label = "Work email",
                                Error = "Enter a valid email address.",
                                Children = [new ArcInput { Value = "invalid-email", Invalid = true }],
                            },
                            new FormItem
                            {
                                Label = "Workspace ID",
                                Children = [new ArcInput { Value = "ws_01JX9ARC2026", ReadOnly = true }],
                            },
                            new FormItem
                            {
                                Label = "Locked field",
                                Children = [new ArcInput { Value = "Disabled field", Disabled = true }],
                            },
                        ],
                    },
                    """
                    new FormItem
                    {
                        Label = "Work email",
                        Error = "Enter a valid email address.",
                        Children = [new Input { Value = "invalid-email", Invalid = true }],
                    };
                    new Input { Value = "ws_01JX9ARC2026", ReadOnly = true };
                    new Input { Value = "Disabled field", Disabled = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-4 max-w-[360px]">
                        <FormItem Label="Work email" Error="Enter a valid email address.">
                            <Input Value="invalid-email" Invalid="true" />
                        </FormItem>
                        <FormItem Label="Workspace ID">
                            <Input Value="ws_01JX9ARC2026" ReadOnly="true" />
                        </FormItem>
                        <FormItem Label="Locked field">
                            <Input Value="Disabled field" Disabled="true" />
                        </FormItem>
                    </div>
                    """),
            ],
            [
                new("Value", "string?", "null", "Current text value of the input."),
                new("ValueChanged", "Action<string>?", "null", "Invoked on every input event with the latest text."),
                new("Placeholder", "string?", "null", "Muted hint text displayed when empty."),
                new("Size", "ControlSize", "Medium", "Control height and padding: Small, Medium, or Large."),
                new("Variant", "FieldVariant", "Outline", "Outline bordered chrome or borderless Ghost chrome."),
                new("Invalid", "bool", "false", "Applies danger border/focus ring and aria-invalid='true'."),
                new("ReadOnly", "bool", "false", "Allows focus and copying while preventing edits."),
                new("Disabled", "bool", "false", "Disables interaction and dims opacity."),
                new("Leading / Trailing", "Node?", "null", "Optional decorative or interactive slot nodes inside the field."),
            ]);

        map["textarea"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Multi-line text editor with automatic max-length clamping and a live tabular character counter.",
                    _ => new TextareaDemo(),
                    """
                    new Textarea
                    {
                        Value = notes.Value,
                        ValueChanged = v => notes.Value = v,
                        Placeholder = "Write release notes...",
                        Rows = 4,
                        MaxLength = 200,
                        ShowCount = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Textarea Value="@_notes.Value"
                              ValueChanged="v => _notes.Value = v"
                              Placeholder="Write release notes..."
                              Rows="4"
                              MaxLength="200"
                              ShowCount="true" />

                    @code {
                        readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
                    }
                    """),
                new ComponentDemoSection(
                    "States",
                    "Invalid validation styling and disabled state.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3 w-full max-w-md",
                        Children =
                        [
                            new Textarea { Rows = 2, Invalid = true, Value = "Release notes cannot be blank when publishing.", Placeholder = "Required summary" },
                            new Textarea { Rows = 2, Disabled = true, Value = "Archived changelog entry (read-only)." },
                        ],
                    },
                    """
                    new Textarea { Rows = 2, Invalid = true, Value = "Release notes cannot be blank when publishing." };
                    new Textarea { Rows = 2, Disabled = true, Value = "Archived changelog entry (read-only)." };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3 max-w-md">
                        <Textarea Rows="2" Invalid="true" Value="Release notes cannot be blank when publishing." />
                        <Textarea Rows="2" Disabled="true" Value="Archived changelog entry (read-only)." />
                    </div>
                    """),
            ],
            [
                new("Value", "string?", "null", "Controlled multi-line text value."),
                new("ValueChanged", "Action<string>?", "null", "Callback fired as the user edits text."),
                new("Rows", "int", "4", "Visible minimum line count determining initial height."),
                new("MaxLength", "int?", "null", "Optional maximum character count enforced on input."),
                new("ShowCount", "bool", "false", "Renders a live character count (or 'n / MaxLength') below the editor."),
                new("Invalid", "bool", "false", "Highlights the border with the danger semantic color."),
            ]);

        map["password-field"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Masked credential field with an inline accessible eye toggle to reveal or conceal the secret.",
                    _ => new PasswordFieldDemo(),
                    """
                    new PasswordField
                    {
                        Value = secret.Value,
                        ValueChanged = v => secret.Value = v,
                        Placeholder = "Enter password...",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <PasswordField Value="@_password.Value"
                                   ValueChanged="v => _password.Value = v"
                                   Placeholder="Enter password..." />

                    @code {
                        readonly State<string> _password = new("ArcSpring#2026");
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes & States",
                    "Compact Small height, Invalid ring, and Disabled state.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3 w-full max-w-sm",
                        Children =
                        [
                            new PasswordField { Size = ControlSize.Small, Placeholder = "Small password field" },
                            new PasswordField { Value = "short", Invalid = true, Placeholder = "Password too short" },
                            new PasswordField { Value = "locked-secret", Disabled = true },
                        ],
                    },
                    """
                    new PasswordField { Size = ControlSize.Small, Placeholder = "Small password field" };
                    new PasswordField { Invalid = true, Value = "short" };
                    new PasswordField { Disabled = true, Value = "locked-secret" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3 max-w-sm">
                        <PasswordField Size="ControlSize.Small" Placeholder="Small password field" />
                        <PasswordField Value="short" Invalid="true" />
                        <PasswordField Value="locked-secret" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Value", "string?", "null", "Current password string."),
                new("ValueChanged", "Action<string>?", "null", "Callback fired when the password changes."),
                new("Placeholder", "string?", "null", "Hint text shown when empty."),
                new("Size", "ControlSize", "Medium", "Control height scale: Small, Medium, or Large."),
                new("Invalid", "bool", "false", "Applies danger border and aria-invalid attribute."),
                new("Disabled", "bool", "false", "Disables both the text input and reveal toggle button."),
            ]);

        map["password-strength"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Type in the password field or click a sample tier to watch the 4-bar complexity meter react live.",
                    _ => new PasswordStrengthDemo(),
                    """
                    new Div
                    {
                        Class = "flex flex-col gap-2.5 max-w-sm",
                        Children =
                        [
                            new PasswordField { Value = pw.Value, ValueChanged = v => pw.Value = v, Placeholder = "Create a strong password" },
                            new PasswordStrength { Password = pw.Value, ShowLabel = true },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-2.5 max-w-sm">
                        <PasswordField Value="@_password.Value"
                                       ValueChanged="v => _password.Value = v"
                                       Placeholder="Create a strong password" />
                        <PasswordStrength Password="@_password.Value" ShowLabel="true" />
                    </div>

                    @code {
                        readonly State<string> _password = new("Arc2026!");
                    }
                    """),
            ],
            [
                new("Password", "string?", "null", "Password string scored on length, case mix, digits, and symbols (0..4)."),
                new("ShowLabel", "bool", "true", "Displays the semantic status label (Weak, Fair, Good, Strong)."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the container."),
                new("EvaluateScore(string?)", "static int", "0..4", "Pure helper returning the 0..4 complexity score for custom validation."),
            ]);

        map["search-field"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Filter list",
                    "Search input with leading magnifying glass, shortcut keycap badge when empty, and one-click clear button.",
                    toasts => new SearchFieldDemo { Toasts = toasts },
                    """
                    new SearchField
                    {
                        Value = query.Value,
                        ValueChanged = v => query.Value = v,
                        OnSubmit = q => RunSearch(q),
                        Placeholder = "Filter components...",
                        ShortcutHint = "⌘K",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <SearchField Value="@_query.Value"
                                 ValueChanged="v => _query.Value = v"
                                 OnSubmit="RunSearch"
                                 Placeholder="Filter components..."
                                 ShortcutHint="⌘K" />

                    @code {
                        readonly State<string> _query = new("");
                        void RunSearch(string term) => Console.WriteLine(term);
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes",
                    "Small, Medium, and Large search field heights.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3 w-full max-w-sm",
                        Children =
                        [
                            new SearchField { Size = ControlSize.Small, Placeholder = "Small search..." },
                            new SearchField { Size = ControlSize.Medium, Placeholder = "Medium search (default)...", ShortcutHint = "⌘K" },
                            new SearchField { Size = ControlSize.Large, Placeholder = "Large search..." },
                        ],
                    },
                    """
                    new SearchField { Size = ControlSize.Small, Placeholder = "Small search..." };
                    new SearchField { Size = ControlSize.Medium, Placeholder = "Medium search...", ShortcutHint = "⌘K" };
                    new SearchField { Size = ControlSize.Large, Placeholder = "Large search..." };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3 max-w-sm">
                        <SearchField Size="ControlSize.Small" Placeholder="Small search..." />
                        <SearchField Placeholder="Medium search..." ShortcutHint="⌘K" />
                        <SearchField Size="ControlSize.Large" Placeholder="Large search..." />
                    </div>
                    """),
            ],
            [
                new("Value", "string?", "null", "Controlled search query string."),
                new("ValueChanged", "Action<string>?", "null", "Callback fired as the query updates or clears."),
                new("OnSubmit", "Action<string>?", "null", "Invoked when the user presses Enter in the search field."),
                new("Placeholder", "string?", "\"Search...\"", "Hint displayed when the field is empty."),
                new("ShortcutHint", "string?", "null", "Optional Kbd badge displayed while the query is empty."),
                new("Size", "ControlSize", "Medium", "Control height scale: Small, Medium, or Large."),
            ]);

        map["inline-edit"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Rename in place",
                    "Click any text below to edit inline without shifting layout. Press Enter or blur to commit, or Escape to discard.",
                    _ => new InlineEditDemo(),
                    """
                    new InlineEdit
                    {
                        Value = title.Value,
                        ValueChanged = v => title.Value = v,
                        Placeholder = "Untitled project",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-2 max-w-md rounded-panel border border-border bg-surface p-4">
                        <InlineEdit Value="@_title.Value"
                                    ValueChanged="v => _title.Value = v"
                                    Placeholder="Untitled project"
                                    Class="font-semibold" />
                        <InlineEdit Value="@_subtitle.Value"
                                    ValueChanged="v => _subtitle.Value = v"
                                    Placeholder="Add a short tagline..." />
                    </div>

                    @code {
                        readonly State<string> _title = new("AwA.Arc Design System");
                        readonly State<string> _subtitle = new("OKLCH tokens + physical springs");
                    }
                    """),
            ],
            [
                new("Value", "string?", "null", "Controlled committed text value."),
                new("DefaultValue", "string", "\"\"", "Initial value when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Invoked only when an edit is committed via Enter or blur."),
                new("Placeholder", "string?", "\"Click to edit...\"", "Fallback muted text displayed when empty."),
                new("Disabled", "bool", "false", "Prevents entering edit mode."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 6. SpecialInputs (3)
    // -------------------------------------------------------------------------

    private static void RegisterSpecialInputsDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var numberFieldPlayground = new ComponentPlaygroundSpec(
            "NumberField",
            [
                new PlaygroundKnob("Min", PlaygroundKnobKind.Number, 0, Group: "Bounds", Min: -50, Max: 50, Step: 1, IsInteger: true),
                new PlaygroundKnob("Max", PlaygroundKnobKind.Number, 10, Group: "Bounds", Min: 1, Max: 100, Step: 1, IsInteger: true),
                new PlaygroundKnob("Step", PlaygroundKnobKind.Number, 1.0, Group: "Bounds", Min: 0.5, Max: 10.0, Step: 0.5, IsInteger: false),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, _) =>
            {
                double min = GetKnobDouble(values, "Min", 0);
                double max = Math.Max(min, GetKnobDouble(values, "Max", 10));
                double step = Math.Max(0.5, GetKnobDouble(values, "Step", 1.0));
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                return new NumberFieldPlaygroundPreview
                {
                    Key = "number-field-pg",
                    Min = min,
                    Max = max,
                    Step = step,
                    Size = ParseControlSize(sizeName),
                    Disabled = !isEnabled,
                };
            },
            values =>
            {
                double min = GetKnobDouble(values, "Min", 0);
                double max = Math.Max(min, GetKnobDouble(values, "Max", 10));
                double step = Math.Max(0.5, GetKnobDouble(values, "Step", 1.0));
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var attrs = new List<(string, string)>
                {
                    ("DefaultValue", FormatNumber(Math.Clamp(8, min, max))),
                    ("Min", FormatNumber(min)),
                    ("Max", FormatNumber(max)),
                };
                if (Math.Abs(step - 1.0) > 1e-6)
                {
                    attrs.Add(("Step", FormatNumber(step)));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    attrs.Add(("Size", "ControlSize." + sizeName));
                }
                if (!isEnabled)
                {
                    attrs.Add(("Disabled", "true"));
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("NumberField", attrs);
            },
            values =>
            {
                double min = GetKnobDouble(values, "Min", 0);
                double max = Math.Max(min, GetKnobDouble(values, "Max", 10));
                double step = Math.Max(0.5, GetKnobDouble(values, "Step", 1.0));
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var props = new List<(string, string)>
                {
                    ("DefaultValue", FormatNumber(Math.Clamp(8, min, max))),
                    ("Min", FormatNumber(min)),
                    ("Max", FormatNumber(max)),
                };
                if (Math.Abs(step - 1.0) > 1e-6)
                {
                    props.Add(("Step", FormatNumber(step)));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    props.Add(("Size", "ControlSize." + sizeName));
                }
                if (!isEnabled)
                {
                    props.Add(("Disabled", "true"));
                }

                return FormatCSharpInitializer("NumberField", props);
            });

        map["number-field"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Bounded numeric stepper with P13 limit shake: step past Min or Max with +/- or Up/Down arrows to feel the physical bound bounce.",
                    _ => new NumberField { DefaultValue = 8, Min = 0, Max = 10, Step = 1 },
                    """
                    new NumberField
                    {
                        DefaultValue = 8,
                        Min = 0,
                        Max = 10,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <NumberField DefaultValue="8" Min="0" Max="10" />
                    """,
                    Playground: numberFieldPlayground),
                new ComponentDemoSection(
                    "Price & Negative range",
                    "Combine decimal formatting and live totals, or allow negative values below zero.",
                    _ => new NumberFieldDemo(),
                    """
                    new NumberField
                    {
                        Value = price.Value,
                        ValueChanged = v => price.Value = v,
                        Min = 5.0,
                        Max = 99.0,
                        Step = 0.5,
                        Format = "0.00",
                    };
                    new NumberField { DefaultValue = 21, Min = -20, Max = 40, Step = 1 };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid grid-cols-2 gap-3 max-w-md">
                        <FormItem Label="Team seats">
                            <NumberField Value="@_seats.Value" ValueChanged="v => _seats.Value = v" Min="1" Max="50" Step="1" />
                        </FormItem>
                        <FormItem Label="Rate ($/seat)">
                            <NumberField Value="@_price.Value" ValueChanged="v => _price.Value = v" Min="5" Max="99" Step="0.5" Format="0.00" />
                        </FormItem>
                    </div>

                    @code {
                        readonly State<double> _seats = new(4);
                        readonly State<double> _price = new(19.0);
                    }
                    """),
                new ComponentDemoSection(
                    "Sizes & Disabled",
                    "Small, Medium, and Large stepper sizes plus disabled state.",
                    _ => new Div
                    {
                        Class = "grid grid-cols-1 gap-3 w-full max-w-xs",
                        Children =
                        [
                            new NumberField { Size = ControlSize.Small, DefaultValue = 4, Min = 0, Max = 10 },
                            new NumberField { Size = ControlSize.Medium, DefaultValue = 12, Min = 0, Max = 100 },
                            new NumberField { Size = ControlSize.Large, DefaultValue = 1.5, Step = 0.5, Format = "0.0", Min = 0, Max = 10 },
                            new NumberField { DefaultValue = 8, Disabled = true },
                        ],
                    },
                    """
                    new NumberField { Size = ControlSize.Small, DefaultValue = 4, Min = 0, Max = 10 };
                    new NumberField { Size = ControlSize.Medium, DefaultValue = 12, Min = 0, Max = 100 };
                    new NumberField { Size = ControlSize.Large, DefaultValue = 1.5, Step = 0.5, Format = "0.0", Min = 0, Max = 10 };
                    new NumberField { DefaultValue = 8, Disabled = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid grid-cols-1 gap-3 max-w-xs">
                        <NumberField Size="ControlSize.Small" DefaultValue="4" Min="0" Max="10" />
                        <NumberField Size="ControlSize.Medium" DefaultValue="12" Min="0" Max="100" />
                        <NumberField Size="ControlSize.Large" DefaultValue="1.5" Step="0.5" Format="0.0" Min="0" Max="10" />
                        <NumberField DefaultValue="8" Disabled="true" />
                    </div>
                    """),
            ],
            [
                new("Value", "double?", "null", "Controlled numeric value."),
                new("DefaultValue", "double", "0", "Initial value when uncontrolled."),
                new("ValueChanged", "Action<double>?", "null", "Callback fired on step or valid input commit."),
                new("Min / Max", "double?", "null", "Optional inclusive clamping bounds that trigger P13 limit shake when exceeded."),
                new("Step", "double", "1", "Increment applied by buttons and arrow keys."),
                new("Format", "string?", "null", "Standard numeric format string (e.g. '0.00') for display."),
            ]);

        map["tag-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Multi-value token editor: type a tag and press Enter or comma to add, or press Backspace to remove the last pill.",
                    _ => new TagInputDemo(),
                    """
                    new TagInput
                    {
                        Tags = tags.Value,
                        TagsChanged = next => tags.Value = next,
                        Placeholder = "Type tag and press Enter...",
                        MaxTags = 6,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <TagInput Tags="@_tags.Value"
                              TagsChanged="next => _tags.Value = next"
                              Placeholder="Type tag and press Enter..."
                              MaxTags="6" />

                    @code {
                        readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
                    }
                    """),
            ],
            [
                new("Tags", "IReadOnlyList<string>?", "null", "Controlled list of tag strings."),
                new("DefaultTags", "IReadOnlyList<string>?", "null", "Initial tags when uncontrolled."),
                new("TagsChanged", "Action<IReadOnlyList<string>>?", "null", "Callback invoked whenever a tag is added or removed."),
                new("MaxTags", "int?", "null", "Optional maximum tag count; hides the inline input when reached."),
                new("AllowDuplicates", "bool", "false", "Allows case-insensitive duplicate tags when true."),
                new("Placeholder", "string?", "\"Add tag...\"", "Placeholder text shown when no tags are present."),
            ]);

        map["shortcut-recorder"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Click a recorder and press any modifier + key combination (or Escape to cancel, Backspace to clear).",
                    _ => new ShortcutRecorderDemo(),
                    """
                    new ShortcutRecorder
                    {
                        Shortcut = commandPaletteKey.Value,
                        ShortcutChanged = s => commandPaletteKey.Value = s,
                        Placeholder = "Click to record shortcut",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <FormItem Label="Command palette">
                        <ShortcutRecorder Shortcut="@_shortcut.Value"
                                          ShortcutChanged="s => _shortcut.Value = s"
                                          Placeholder="Click to record shortcut" />
                    </FormItem>

                    @code {
                        readonly State<string> _shortcut = new("Cmd+K");
                    }
                    """),
            ],
            [
                new("Shortcut", "string?", "null", "Controlled shortcut string formatted with '+' (e.g. 'Cmd+K')."),
                new("DefaultShortcut", "string", "\"\"", "Initial shortcut binding when uncontrolled."),
                new("ShortcutChanged", "Action<string>?", "null", "Callback invoked with the newly captured or cleared shortcut."),
                new("Placeholder", "string?", "\"Click to record shortcut\"", "Hint displayed when no shortcut is assigned."),
                new("Disabled", "bool", "false", "Prevents recording and hides the clear button."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 7. Selects (3)
    // -------------------------------------------------------------------------

    private static void RegisterSelectsDemos(Dictionary<string, ComponentPageSpec> map)
    {
        var selectPlayground = new ComponentPlaygroundSpec(
            "Select",
            [
                new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Region", Group: "Content", Presets: s_selectLabelPresets),
                new PlaygroundKnob("Description", PlaygroundKnobKind.Text, "Where your workspace data is stored.", Group: "Content", Presets: s_selectDescriptionPresets),
                new PlaygroundKnob("Placeholder", PlaygroundKnobKind.Text, "Select a region", Group: "Content", Presets: s_selectPlaceholderPresets),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_controlSizeChoices),
                new PlaygroundKnob("IsEnabled", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, _) =>
            {
                string label = GetKnobString(values, "Label", "Region");
                string description = GetKnobString(values, "Description", "Where your workspace data is stored.");
                string placeholder = GetKnobString(values, "Placeholder", "Select a region");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                return new SelectPlaygroundPreview
                {
                    Key = "select-pg",
                    Label = label,
                    Description = description,
                    Placeholder = placeholder,
                    Size = ParseControlSize(sizeName),
                    Disabled = !isEnabled,
                };
            },
            values =>
            {
                string label = GetKnobString(values, "Label", "Region");
                string description = GetKnobString(values, "Description", "Where your workspace data is stored.");
                string placeholder = GetKnobString(values, "Placeholder", "Select a region");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var selectAttrs = new List<(string, string)>
                {
                    ("Options", "_regions"),
                };
                if (!string.IsNullOrEmpty(placeholder) && !string.Equals(placeholder, "Select an option...", StringComparison.Ordinal))
                {
                    selectAttrs.Add(("Placeholder", placeholder));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    selectAttrs.Add(("Size", "ControlSize." + sizeName));
                }
                if (!isEnabled)
                {
                    selectAttrs.Add(("Disabled", "true"));
                }

                string selectTag = FormatAwauiElement("Select", selectAttrs);

                var formAttrs = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    formAttrs.Add(("Label", label));
                }
                if (!string.IsNullOrEmpty(description))
                {
                    formAttrs.Add(("Description", description));
                }

                if (formAttrs.Count == 0)
                {
                    return "@using AwA.Arc\n\n" + selectTag;
                }

                return "@using AwA.Arc\n\n" + FormatAwauiElement("FormItem", formAttrs, innerBlock: selectTag);
            },
            values =>
            {
                string label = GetKnobString(values, "Label", "Region");
                string description = GetKnobString(values, "Description", "Where your workspace data is stored.");
                string placeholder = GetKnobString(values, "Placeholder", "Select a region");
                string sizeName = GetKnobString(values, "Size", "Medium");
                bool isEnabled = GetKnobBool(values, "IsEnabled", true);

                var selectProps = new List<(string, string)>
                {
                    ("Options", "regions"),
                };
                if (!string.IsNullOrEmpty(placeholder) && !string.Equals(placeholder, "Select an option...", StringComparison.Ordinal))
                {
                    selectProps.Add(("Placeholder", "\"" + EscapeCSharp(placeholder) + "\""));
                }
                if (!string.Equals(sizeName, "Medium", StringComparison.Ordinal))
                {
                    selectProps.Add(("Size", "ControlSize." + sizeName));
                }
                if (!isEnabled)
                {
                    selectProps.Add(("Disabled", "true"));
                }

                string selectInit = FormatCSharpInitializer("Select", selectProps).TrimEnd(';');

                var formProps = new List<(string, string)>();
                if (!string.IsNullOrEmpty(label))
                {
                    formProps.Add(("Label", "\"" + EscapeCSharp(label) + "\""));
                }
                if (!string.IsNullOrEmpty(description))
                {
                    formProps.Add(("Description", "\"" + EscapeCSharp(description) + "\""));
                }

                if (formProps.Count == 0)
                {
                    return selectInit + ";";
                }

                formProps.Add(("Children", "[\n" + IndentLines(selectInit, "        ") + "\n    ]"));
                return FormatCSharpInitializer("FormItem", formProps);
            });

        map["select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Dropdown field for one value from a short, fixed list, with icons, descriptions, checkmarks, and keyboard navigation.",
                    _ => new SelectDemo(),
                    """
                    new FormItem
                    {
                        Label = "Region",
                        Description = "Where your workspace data is stored.",
                        Children =
                        [
                            new Select
                            {
                                Placeholder = "Select a region",
                                Options =
                                [
                                    new SelectOption("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
                                    new SelectOption("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
                                    new SelectOption("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
                                ],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <FormItem Label="Region" Description="Where your workspace data is stored.">
                        <Select Options="_regions" Placeholder="Select a region" />
                    </FormItem>

                    @code {
                        readonly SelectOption[] _regions =
                        [
                            new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
                            new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
                            new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
                        ];
                    }
                    """,
                    Playground: selectPlayground),
                new ComponentDemoSection(
                    "Variant",
                    "Borderless Ghost triggers sit quietly inside table headers and filter toolbars until hovered or opened.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            new Select
                            {
                                Variant = FieldVariant.Ghost,
                                DefaultValue = "newest",
                                Class = "w-44",
                                Options = s_sortOrderOptions,
                            },
                            new Select
                            {
                                Variant = FieldVariant.Ghost,
                                DefaultValue = "annual",
                                Class = "w-52",
                                Options = s_billingCycleOptions,
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new Select { Variant = FieldVariant.Ghost, DefaultValue = "newest", Options = sortOptions },
                            new Select { Variant = FieldVariant.Ghost, DefaultValue = "annual", Options = billingOptions },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-6">
                        <Select Variant="FieldVariant.Ghost" DefaultValue="newest" Options="_sortOptions" />
                        <Select Variant="FieldVariant.Ghost" DefaultValue="annual" Options="_billingOptions" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Sizes & Disabled",
                    "Small, Medium, and Large heights alongside a locked disabled Select and disabled option rows.",
                    _ => new Div
                    {
                        Class = "grid grid-cols-1 gap-3 w-full max-w-xs",
                        Children =
                        [
                            new Select { Size = ControlSize.Small, DefaultValue = "light", Options = s_themeModeOptions },
                            new SelectDemo(),
                            new FormItem
                            {
                                Label = "Plan",
                                Children =
                                [
                                    new Select
                                    {
                                        DefaultValue = "pro",
                                        Disabled = true,
                                        Options = s_planDisabledOptions,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Select { Size = ControlSize.Small, DefaultValue = "light", Options = themeOptions };
                    new Select { DefaultValue = "pro", Disabled = true, Options = planOptions };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid grid-cols-1 gap-3 max-w-xs">
                        <Select Size="ControlSize.Small" DefaultValue="light" Options="_themeOptions" />
                        <FormItem Label="Plan">
                            <Select DefaultValue="pro" Disabled="true" Options="_planOptions" />
                        </FormItem>
                    </div>
                    """),
            ],
            [
                new("Options", "IReadOnlyList<SelectOption>", "[]", "Option records with Value, Label, Description, Icon, and IsEnabled."),
                new("Value", "string?", "null", "Controlled selected option value."),
                new("DefaultValue", "string", "\"\"", "Initial selected value when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Callback fired when the user picks an option."),
                new("Placeholder", "string?", "\"Select an option...\"", "Muted trigger hint shown when no option is selected."),
                new("Variant", "FieldVariant", "Outline", "Trigger chrome: Outline or Ghost."),
                new("Size", "ControlSize", "Medium", "Trigger height and typography scale."),
                new("Disabled", "bool", "false", "Disables opening the dropdown and dims the trigger."),
            ]);

        map["combobox"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Searchable",
                    "Search and select from a list without leaving the field, filtering across labels, values, and descriptions.",
                    _ => new ComboboxDemo(),
                    """
                    new Combobox
                    {
                        Value = selected.Value,
                        ValueChanged = v => selected.Value = v,
                        Placeholder = "Select stack layer...",
                        SearchPlaceholder = "Filter stack...",
                        EmptyText = "No matching layer.",
                        Options = runtimeOptions,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Combobox Options="_frameworks"
                              Value="@_selected.Value"
                              ValueChanged="v => _selected.Value = v"
                              Placeholder="Select stack layer..."
                              SearchPlaceholder="Filter stack..."
                              EmptyText="No matching layer." />

                    @code {
                        readonly State<string> _selected = new("arc");
                    }
                    """),
            ],
            [
                new("Options", "IReadOnlyList<SelectOption>", "[]", "Searchable option list (matched by Label, Value, and Description)."),
                new("Value", "string?", "null", "Controlled selected option value."),
                new("DefaultValue", "string", "\"\"", "Initial selected value when uncontrolled."),
                new("ValueChanged", "Action<string>?", "null", "Callback invoked on option selection."),
                new("SearchPlaceholder", "string?", "\"Search...\"", "Placeholder inside the popover filter input."),
                new("EmptyText", "string?", "\"No results found.\"", "Message shown when no options match the filter query."),
            ]);

        map["chip-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Filter chips",
                    "Multi-select Arc filter pills with Lucide icons and crisp active accent fill.",
                    _ => new ChipGroupDemo(),
                    """
                    new ChipGroup
                    {
                        Multiple = true,
                        Values = selected.Value,
                        ValuesChanged = next => selected.Value = next,
                        Options =
                        [
                            new ChipOption("ui", "Components", ArcIcons.Layers),
                            new ChipOption("motion", "Motion", ArcIcons.Sparkles),
                            new ChipOption("tokens", "Tokens", ArcIcons.Palette),
                            new ChipOption("charts", "Charts", ArcIcons.ChartBar),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ChipGroup Multiple="true"
                               Options="_categories"
                               Values="@_selected.Value"
                               ValuesChanged="next => _selected.Value = next" />

                    @code {
                        readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
                        readonly ChipOption[] _categories =
                        [
                            new("ui", "Components", ArcIcons.Layers),
                            new("motion", "Motion", ArcIcons.Sparkles),
                            new("tokens", "Tokens", ArcIcons.Palette),
                            new("charts", "Charts", ArcIcons.ChartBar),
                        ];
                    }
                    """),
                new ComponentDemoSection(
                    "Single choice",
                    "Set Multiple = false for exclusive status filtering.",
                    _ => new ChipGroupSingleDemo(),
                    """
                    new ChipGroup
                    {
                        Multiple = false,
                        Value = status.Value,
                        ValueChanged = next => status.Value = next,
                        Options =
                        [
                            new ChipOption("all", "All"),
                            new ChipOption("active", "Active"),
                            new ChipOption("draft", "Draft"),
                            new ChipOption("archived", "Archived"),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ChipGroup Multiple="false"
                               Options="_statuses"
                               Value="@_status.Value"
                               ValueChanged="next => _status.Value = next" />

                    @code {
                        readonly State<string> _status = new("active");
                        readonly ChipOption[] _statuses =
                        [
                            new("all", "All"),
                            new("active", "Active"),
                            new("draft", "Draft"),
                            new("archived", "Archived"),
                        ];
                    }
                    """),
            ],
            [
                new("Options", "IReadOnlyList<ChipOption>", "[]", "Pill descriptors (Value, Label, Icon, IsEnabled)."),
                new("Multiple", "bool", "false", "Enables multi-selection via Values/ValuesChanged when true."),
                new("Value / ValueChanged", "string? / Action<string>?", "null", "Controlled selection for single-select mode."),
                new("Values / ValuesChanged", "IReadOnlyList<string>? / Action", "null", "Controlled selections for multi-select mode."),
                new("Class", "string?", "null", "Additional Tailwind classes merged onto the chip container."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 8. Forms (1)
    // -------------------------------------------------------------------------

    private static void RegisterFormsDemos(Dictionary<string, ComponentPageSpec> map)
    {
        map["form"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Structured Form and FormItem wrappers with required markers, inline validation errors, and live Toast submission.",
                    toasts => new FormDemo { Toasts = toasts },
                    """
                    new Form
                    {
                        OnSubmit = HandleSubmit,
                        Children =
                        [
                            new FormItem
                            {
                                Label = "Full name",
                                For = "demo-name",
                                Required = true,
                                Error = nameError,
                                Children = [new Input { Id = "demo-name", Value = name.Value, ValueChanged = v => name.Value = v }],
                            },
                            new FormItem
                            {
                                Label = "Work email",
                                For = "demo-email",
                                Required = true,
                                Description = "We'll only send release announcements here.",
                                Error = emailError,
                                Children = [new Input { Id = "demo-email", Value = email.Value, ValueChanged = v => email.Value = v }],
                            },
                            new Button { Variant = ButtonVariant.Primary, OnClick = _ => HandleSubmit(), Children = [new Text("Save profile")] },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Form OnSubmit="HandleSubmit">
                        <FormItem Label="Full name" For="demo-name" Required="true" Error="@_nameError.Value">
                            <Input Id="demo-name" Value="@_name.Value" ValueChanged="v => _name.Value = v" />
                        </FormItem>

                        <FormItem Label="Work email"
                                  For="demo-email"
                                  Required="true"
                                  Description="Used for build notifications and release digests."
                                  Error="@_emailError.Value">
                            <Input Id="demo-email" Value="@_email.Value" ValueChanged="v => _email.Value = v" />
                        </FormItem>

                        <div class="flex items-center gap-2.5 pt-1">
                            <Button Variant="ButtonVariant.Primary" OnClick="_ => HandleSubmit()">Save profile</Button>
                            <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">Clear</Button>
                        </div>
                    </Form>
                    """),
            ],
            [
                new("Form.OnSubmit", "Action?", "null", "Dispatched when a submit button is clicked or Enter is pressed in an input."),
                new("FormItem.Label", "string?", "null", "Field label rendered above the control."),
                new("FormItem.For", "string?", "null", "Associates the label with the child control's Id."),
                new("FormItem.Required", "bool", "false", "Appends a semantic danger asterisk beside the label."),
                new("FormItem.Description", "string?", "null", "Secondary helper text rendered below the control."),
                new("FormItem.Error", "string?", "null", "Validation message rendered as role='alert' with danger styling."),
            ],
            "Pair FormItem.For with the child control's Id and clear FormItem.Error as soon as the user corrects an invalid field.");
    }

    // =========================================================================
    // Interactive Stateful Demo & Playground Helpers
    // =========================================================================

    [SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer is disposed in Component.OnUnmount.")]
    private sealed partial class ButtonLoadingMorphDemo : Component
    {
        private readonly State<bool> _loading = new(false);
        private readonly State<string> _label = new("Save");
        private IDisposable? _timer;

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        protected override Node Build()
            => new Div
            {
                Class = "w-full flex flex-col items-center gap-2.5",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        IsLoading = _loading.Value,
                        OnClick = _ => TriggerSave(),
                        Children = [new UIText(_label.Value)],
                    },
                    new UIText(_loading.Value ? "Saving… width stays locked while the spinner turns." : "Click Save to watch the button morph in place.")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };

        private void TriggerSave()
        {
            if (_loading.Peek())
            {
                return;
            }

            _timer?.Dispose();
            _timer = null;
            _loading.Value = true;

            var clock = Root?.Clock;
            if (clock is null)
            {
                _loading.Value = false;
                _label.Value = "Saved";
                return;
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _loading.Value = false;
                _label.Value = "Saved";
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(1600), () =>
                {
                    _timer = null;
                    _label.Value = "Save";
                });
            });
        }
    }

    private sealed partial class ThemeSwitcherCallbackDemo : Component
    {
        private readonly State<string> _status = new("Click to flip appearance and inspect callback output.");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-3",
                Children =
                [
                    new ThemeSwitcher
                    {
                        Transition = ThemeSwitcherVariant.Rise,
                        Text = "",
                        ShowLabel = true,
                        OnToggle = isDark => _status.Value = isDark
                            ? "OnToggle(true) → Dark appearance applied with Rise transition."
                            : "OnToggle(false) → Light appearance applied with Rise transition.",
                    },
                    new UIText(_status.Value) { Class = "text-xs text-secondary" },
                ],
            };
    }

    private sealed partial class SwitchPlaygroundPreview : Component
    {
        private readonly State<bool> _checked = new(true);

        public bool KnobChecked { get; set; } = true;
        public string Label { get; set; } = "Email notifications";
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            bool target = KnobChecked;
            UseEffect(() =>
            {
                _checked.Value = target;
                return null;
            }, target);

            return new Switch
            {
                Label = Label,
                Checked = _checked.Value,
                Disabled = Disabled,
                CheckedChanged = v => _checked.Value = v,
            };
        }
    }

    private sealed partial class SliderPlaygroundPreview : Component
    {
        private readonly State<double> _value = new(64d);

        public double KnobValue { get; set; } = 64d;
        public double Max { get; set; } = 100d;
        public double Step { get; set; } = 1d;
        public bool ShowValue { get; set; } = true;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            double max = Math.Max(10d, Max);
            double clamped = Math.Clamp(KnobValue, 0d, max);
            UseEffect(() =>
            {
                _value.Value = clamped;
                return null;
            }, clamped, max);

            return new Div
            {
                Class = "w-full max-w-[360px]",
                Children =
                [
                    new Slider
                    {
                        Value = Math.Clamp(_value.Value, 0d, max),
                        ValueChanged = v => _value.Value = v,
                        Min = 0,
                        Max = max,
                        Step = Step,
                        ShowValue = ShowValue,
                        Disabled = Disabled,
                    },
                ],
            };
        }
    }

    private sealed partial class InputPlaygroundPreview : Component
    {
        private readonly State<string> _value = new("");

        public string Label { get; set; } = "Email";
        public string Placeholder { get; set; } = "you@example.com";
        public string Description { get; set; } = "";
        public string KnobValue { get; set; } = "";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }
        public bool ReadOnly { get; set; }
        public bool Invalid { get; set; }
        public string ErrorMessage { get; set; } = "";

        protected override Node Build()
        {
            string knobVal = KnobValue;
            UseEffect(() =>
            {
                _value.Value = knobVal;
                return null;
            }, knobVal);

            var input = new ArcInput
            {
                Value = _value.Value,
                ValueChanged = v => _value.Value = v,
                Placeholder = Placeholder,
                Size = Size,
                Disabled = Disabled,
                ReadOnly = ReadOnly,
                Invalid = Invalid,
            };

            bool hasWrapper = !string.IsNullOrEmpty(Label) || !string.IsNullOrEmpty(Description) || !string.IsNullOrEmpty(ErrorMessage);
            Node content = hasWrapper
                ? new FormItem
                {
                    Label = string.IsNullOrEmpty(Label) ? null : Label,
                    Description = string.IsNullOrEmpty(Description) ? null : Description,
                    Error = string.IsNullOrEmpty(ErrorMessage) ? null : ErrorMessage,
                    Children = [input],
                }
                : input;

            return new Div
            {
                Class = "w-full max-w-[360px]",
                Children = [content],
            };
        }
    }

    private sealed partial class SelectPlaygroundPreview : Component
    {
        private readonly State<string> _selected = new("");

        public string Label { get; set; } = "Region";
        public string Description { get; set; } = "Where your workspace data is stored.";
        public string Placeholder { get; set; } = "Select a region";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            var select = new Select
            {
                Options = s_playgroundRegions,
                Value = _selected.Value,
                ValueChanged = v => _selected.Value = v,
                Placeholder = Placeholder,
                Size = Size,
                Disabled = Disabled,
            };

            bool hasWrapper = !string.IsNullOrEmpty(Label) || !string.IsNullOrEmpty(Description);
            Node content = hasWrapper
                ? new FormItem
                {
                    Label = string.IsNullOrEmpty(Label) ? null : Label,
                    Description = string.IsNullOrEmpty(Description) ? null : Description,
                    Children = [select],
                }
                : select;

            return new Div
            {
                Class = "w-full max-w-[280px]",
                Children = [content],
            };
        }
    }

    private sealed partial class NumberFieldPlaygroundPreview : Component
    {
        private readonly State<double> _value = new(8d);

        public double Min { get; set; }
        public double Max { get; set; } = 10d;
        public double Step { get; set; } = 1d;
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            double min = Min;
            double max = Math.Max(min, Max);
            double step = Step > 0 ? Step : 1d;

            UseEffect(() =>
            {
                double cur = _value.Peek();
                double clamped = Math.Clamp(cur, min, max);
                if (Math.Abs(clamped - cur) > 1e-6)
                {
                    _value.Value = clamped;
                }
                return null;
            }, min, max);

            double current = Math.Clamp(_value.Value, min, max);
            bool atBound = Math.Abs(current - min) < 1e-6 || Math.Abs(current - max) < 1e-6;
            string boundsText = "Bounds [" + FormatNumber(min) + ", " + FormatNumber(max) + "] · step " + FormatNumber(step);

            return new Div
            {
                Class = "flex flex-col items-center gap-3 w-full max-w-[260px]",
                Children =
                [
                    new FormItem
                    {
                        Label = "Guests",
                        Description = atBound
                            ? "At bound — click +/- or press Up/Down to feel P13 limit shake."
                            : "Step to " + FormatNumber(min) + " or " + FormatNumber(max) + " to test P13 limit shake.",
                        Children =
                        [
                            new NumberField
                            {
                                Value = current,
                                ValueChanged = v => _value.Value = v,
                                Min = min,
                                Max = max,
                                Step = step,
                                Size = Size,
                                Disabled = Disabled,
                            },
                        ],
                    },
                    new Badge
                    {
                        Variant = atBound ? BadgeVariant.Warning : BadgeVariant.Secondary,
                        Children = [new UIText(boundsText)],
                    },
                ],
            };
        }
    }

    private sealed partial class ActionButtonDemo : Component
    {
        private readonly State<int> _deploys = new(0);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            int deploys = _deploys.Value;

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new ActionButton
                            {
                                Variant = ButtonVariant.Primary,
                                Icon = ArcIcons.Send,
                                Label = "Deploy release",
                                LoadingLabel = "Deploying...",
                                SuccessLabel = "Deployed",
                                OnActionAsync = () => Task.Delay(850),
                                StateChanged = state =>
                                {
                                    if (state == ActionButtonState.Success)
                                    {
                                        int next = _deploys.Peek() + 1;
                                        _deploys.Value = next;
                                        Toasts?.Show(
                                            "Release deployed",
                                            "Completed deployment #" + next.ToString(CultureInfo.InvariantCulture) + ".",
                                            ToastTone.Success,
                                            2600);
                                    }
                                },
                            },
                            new ActionButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Icon = ArcIcons.CircleAlert,
                                Label = "Simulate error",
                                LoadingLabel = "Connecting...",
                                ErrorLabel = "Failed to connect",
                                OnActionAsync = async () =>
                                {
                                    await Task.Delay(600).ConfigureAwait(false);
                                    throw new InvalidOperationException("Simulated network timeout.");
                                },
                            },
                        ],
                    },
                    new UIText("Completed deployments: " + deploys.ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "text-xs tabular-nums text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class ButtonGroupDemo : Component
    {
        private readonly State<string> _range = new("week");
        private readonly State<bool> _bold = new(true);
        private readonly State<bool> _italic = new(false);
        private readonly State<bool> _underline = new(false);

        protected override Node Build()
        {
            string range = _range.Value;
            bool bold = _bold.Value;
            bool italic = _italic.Value;
            bool underline = _underline.Value;

            return new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-4",
                Children =
                [
                    new ButtonGroup
                    {
                        Orientation = Orientation.Horizontal,
                        Attached = true,
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = range == "day" ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _range.Value = "day",
                                Children = [new UIText("Day")],
                            },
                            new ArcButton
                            {
                                Variant = range == "week" ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _range.Value = "week",
                                Children = [new UIText("Week")],
                            },
                            new ArcButton
                            {
                                Variant = range == "month" ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _range.Value = "month",
                                Children = [new UIText("Month")],
                            },
                        ],
                    },
                    new ButtonGroup
                    {
                        Orientation = Orientation.Horizontal,
                        Attached = true,
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = bold ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _bold.Value = !_bold.Peek(),
                                Children = [BatchAGlyph(ArcIcons.Bold, "size-3.5 pointer-events-none")],
                            },
                            new ArcButton
                            {
                                Variant = italic ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _italic.Value = !_italic.Peek(),
                                Children = [BatchAGlyph(ArcIcons.Italic, "size-3.5 pointer-events-none")],
                            },
                            new ArcButton
                            {
                                Variant = underline ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _underline.Value = !_underline.Peek(),
                                Children = [BatchAGlyph(ArcIcons.Underline, "size-3.5 pointer-events-none")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class IconMorphDemo : Component
    {
        private readonly State<bool> _menuOpen = new(false);
        private readonly State<bool> _playing = new(false);
        private readonly State<bool> _added = new(false);
        private readonly State<bool> _copied = new(false);
        private readonly State<bool> _muted = new(false);
        private readonly State<bool> _unlocked = new(false);
        private readonly State<bool> _hidden = new(false);
        private readonly State<bool> _saved = new(false);

        protected override Node Build()
        {
            bool menuOpen = _menuOpen.Value;
            bool playing = _playing.Value;
            bool added = _added.Value;
            bool copied = _copied.Value;
            bool muted = _muted.Value;
            bool unlocked = _unlocked.Value;
            bool hidden = _hidden.Value;
            bool saved = _saved.Value;

            return new Div
            {
                Class = "grid grid-cols-2 sm:grid-cols-4 gap-3",
                Children =
                [
                    MorphTile(ArcIcons.Menu, ArcIcons.X, menuOpen, menuOpen ? "Close" : "Menu", () => _menuOpen.Value = !_menuOpen.Peek()),
                    MorphTile(ArcIcons.Play, ArcIcons.Pause, playing, playing ? "Pause" : "Play", () => _playing.Value = !_playing.Peek()),
                    MorphTile(ArcIcons.Plus, ArcIcons.Check, added, added ? "Added" : "Plus", () => _added.Value = !_added.Peek()),
                    MorphTile(ArcIcons.Copy, ArcIcons.Check, copied, copied ? "Copied" : "Copy", () => _copied.Value = !_copied.Peek()),
                    MorphTile(ArcIcons.Bell, ArcIcons.BellOff, muted, muted ? "Muted" : "Bell", () => _muted.Value = !_muted.Peek()),
                    MorphTile(ArcIcons.Lock, ArcIcons.LockOpen, unlocked, unlocked ? "Open" : "Lock", () => _unlocked.Value = !_unlocked.Peek()),
                    MorphTile(ArcIcons.Eye, ArcIcons.EyeOff, hidden, hidden ? "Hidden" : "Eye", () => _hidden.Value = !_hidden.Peek()),
                    MorphTile(ArcIcons.Heart, ArcIcons.Bookmark, saved, saved ? "Saved" : "Like", () => _saved.Value = !_saved.Peek()),
                ],
            };
        }

        private static Node MorphTile(SvgDocument primary, SvgDocument secondary, bool toggled, string caption, Action toggle)
            => new Div
            {
                Class = "flex flex-col items-center gap-1.5 rounded-panel border border-border bg-surface px-4 py-3 min-w-[92px]",
                Children =
                [
                    new IconMorph
                    {
                        Icon = primary,
                        SecondaryIcon = secondary,
                        IsToggled = toggled,
                        Size = ControlSize.Medium,
                        AriaLabel = caption,
                        OnClick = _ => toggle(),
                    },
                    new UIText(caption) { Class = "text-xs text-secondary" },
                ],
            };
    }

    private sealed partial class IconMorphSizesDemo : Component
    {
        private readonly State<bool> _toggled = new(false);

        protected override Node Build()
        {
            bool toggled = _toggled.Value;

            return new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-6",
                Children =
                [
                    SizeItem("Small (16px)", ControlSize.Small, toggled),
                    SizeItem("Medium (20px)", ControlSize.Medium, toggled),
                    SizeItem("Large (24px)", ControlSize.Large, toggled),
                ],
            };
        }

        private Node SizeItem(string label, ControlSize size, bool toggled)
            => new Div
            {
                Class = "flex flex-col items-center gap-1.5",
                Children =
                [
                    new IconMorph
                    {
                        Icon = ArcIcons.Menu,
                        SecondaryIcon = ArcIcons.X,
                        IsToggled = toggled,
                        Size = size,
                        AriaLabel = label,
                        OnClick = _ => _toggled.Value = !_toggled.Peek(),
                    },
                    new UIText(label) { Class = "text-xs text-muted" },
                ],
            };
    }

    private sealed partial class HoldToConfirmDemo : Component
    {
        private readonly State<int> _confirmedCount = new(0);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            int count = _confirmedCount.Value;

            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new HoldToConfirm
                            {
                                Label = "Hold to delete project",
                                ConfirmingLabel = "Keep holding...",
                                ConfirmedLabel = "Deleted",
                                HoldDurationMs = 1000,
                                Variant = ButtonVariant.Danger,
                                OnConfirm = () =>
                                {
                                    int next = _confirmedCount.Peek() + 1;
                                    _confirmedCount.Value = next;
                                    Toasts?.Show("Destructive action confirmed", "Hold gesture reached 100%.", ToastTone.Danger, 2800);
                                },
                            },
                            new HoldToConfirm
                            {
                                Label = "Hold to deploy",
                                ConfirmingLabel = "Arming release...",
                                ConfirmedLabel = "Launched!",
                                HoldDurationMs = 800,
                                Variant = ButtonVariant.Primary,
                                OnConfirm = () =>
                                {
                                    int next = _confirmedCount.Peek() + 1;
                                    _confirmedCount.Value = next;
                                    Toasts?.Show("Deployment armed", "Release pipeline started.", ToastTone.Success, 2800);
                                },
                            },
                        ],
                    },
                    new UIText("Confirmed gestures: " + count.ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "text-xs tabular-nums text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class ReactionsDemo : Component
    {
        private static readonly ReactionItem[] s_initial =
        [
            new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
            new("heart", "❤️", "Love", Count: 8, Reacted: false),
            new("rocket", "🚀", "Fast", Count: 5, Reacted: false),
            new("eyes", "👀", "Watching", Count: 3, Reacted: false),
            new("clap", "👏", "Nice", Count: 6, Reacted: false),
        ];

        private readonly State<string> _lastEvent = new("Click any reaction pill to toggle");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Reactions
                    {
                        Items = s_initial,
                        OnToggle = updated =>
                        {
                            string verb = updated.Reacted ? "Added" : "Removed";
                            _lastEvent.Value = verb + " " + updated.Emoji + " (" + updated.Count.ToString(CultureInfo.InvariantCulture) + " total)";
                        },
                    },
                    new UIText(_lastEvent.Value) { Class = "text-xs text-secondary" },
                ],
            };
    }

    private sealed partial class SwitchDemo : Component
    {
        private readonly State<bool> _autoSave = new(true);
        private readonly State<bool> _reducedMotion = new(false);
        private readonly State<bool> _notifications = new(true);

        protected override Node Build()
        {
            int enabled = (_autoSave.Value ? 1 : 0) + (_reducedMotion.Value ? 1 : 0) + (_notifications.Value ? 1 : 0);

            return new Div
            {
                Class = "flex flex-col gap-3.5",
                Children =
                [
                    new Switch { Label = "Auto-save drafts every 30s", Checked = _autoSave.Value, CheckedChanged = v => _autoSave.Value = v },
                    new Switch { Label = "Desktop release notifications", Checked = _notifications.Value, CheckedChanged = v => _notifications.Value = v },
                    new Switch { Label = "Reduce motion springs", Checked = _reducedMotion.Value, CheckedChanged = v => _reducedMotion.Value = v },
                    new Badge
                    {
                        Variant = BadgeVariant.Secondary,
                        Class = "w-fit",
                        Children = [new UIText(enabled.ToString(CultureInfo.InvariantCulture) + " of 3 preferences enabled")],
                    },
                ],
            };
        }
    }

    private sealed partial class CheckboxDemo : Component
    {
        private readonly State<bool> _tokens = new(true);
        private readonly State<bool> _springs = new(true);
        private readonly State<bool> _corners = new(false);

        protected override Node Build()
        {
            bool t = _tokens.Value;
            bool s = _springs.Value;
            bool c = _corners.Value;
            bool all = t && s && c;
            bool some = t || s || c;
            bool indeterminate = some && !all;

            return new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Checkbox
                    {
                        Label = "Include all Arc modules",
                        Checked = all,
                        Indeterminate = indeterminate,
                        CheckedChanged = next =>
                        {
                            _tokens.Value = next;
                            _springs.Value = next;
                            _corners.Value = next;
                        },
                    },
                    new Div
                    {
                        Class = "ml-6 flex flex-col gap-2 border-l border-border pl-4",
                        Children =
                        [
                            new Checkbox { Label = "Design tokens (OKLCH ramps)", Checked = t, CheckedChanged = v => _tokens.Value = v },
                            new Checkbox { Label = "Physical spring motion", Checked = s, CheckedChanged = v => _springs.Value = v },
                            new Checkbox { Label = "Corner shape themes", Checked = c, CheckedChanged = v => _corners.Value = v },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class RadioGroupDemo : Component
    {
        private readonly State<string> _mode = new("balanced");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    new RadioGroup
                    {
                        Value = _mode.Value,
                        ValueChanged = v => _mode.Value = v,
                        Children =
                        [
                            new RadioGroupItem { Value = "instant", Label = "Instant", Description = "Snappy 120Hz spring response for desktop precision." },
                            new RadioGroupItem { Value = "balanced", Label = "Balanced", Description = "Arc's default physical damping curve." },
                            new RadioGroupItem { Value = "reduced", Label = "Reduced motion", Description = "Gentle opacity crossfades without overshoot." },
                        ],
                    },
                    new Badge
                    {
                        Variant = BadgeVariant.Default,
                        Class = "w-fit",
                        Children = [new UIText("Selected: " + _mode.Value)],
                    },
                ],
            };
    }

    private sealed partial class RadioCardsDemo : Component
    {
        private static readonly RadioCardOption[] s_plans =
        [
            new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
            new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
            new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
        ];

        private readonly State<string> _plan = new("pro");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-3 w-full",
                Children =
                [
                    new RadioCards
                    {
                        Columns = 3,
                        Options = s_plans,
                        Value = _plan.Value,
                        ValueChanged = v => _plan.Value = v,
                    },
                    new UIText("Active tier: " + _plan.Value) { Class = "text-xs text-secondary" },
                ],
            };
    }

    private sealed partial class SegmentedControlDemo : Component
    {
        private static readonly SegmentedOption[] s_views =
        [
            new("overview", "Overview", ArcIcons.LayoutGrid),
            new("analytics", "Analytics", ArcIcons.ChartLine),
            new("settings", "Settings", ArcIcons.Settings),
        ];

        private readonly State<string> _active = new("overview");

        protected override Node Build()
        {
            string active = _active.Value;
            string caption = active switch
            {
                "analytics" => "Showing 30-day interactive telemetry and conversion cohorts.",
                "settings" => "Configure workspace tokens, accent presets, and motion levels.",
                _ => "Workspace overview: 67 components active across 23 categories.",
            };

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_views,
                        Value = active,
                        ValueChanged = v => _active.Value = v,
                    },
                    new Div
                    {
                        Class = "rounded-control border border-border-subtle bg-surface-muted px-3.5 py-2.5 text-xs text-secondary",
                        Children = [new UIText(caption)],
                    },
                ],
            };
        }
    }

    private sealed partial class BillingToggleDemo : Component
    {
        private readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);

        protected override Node Build()
        {
            bool annual = _period.Value == BillingPeriod.Annual;
            string price = annual ? "$19" : "$24";
            string sub = annual ? "per seat / month · billed annually ($228/yr)" : "per seat / month · billed monthly";

            return new Div
            {
                Class = "flex flex-col items-start gap-4",
                Children =
                [
                    new BillingToggle
                    {
                        Period = _period.Value,
                        PeriodChanged = p => _period.Value = p,
                        SavingsBadge = "Save 20%",
                    },
                    new Div
                    {
                        Class = "flex items-baseline gap-2 rounded-panel border border-border bg-surface px-4 py-3",
                        Children =
                        [
                            new UIText(price) { Class = "text-2xl font-semibold tabular-nums text-foreground" },
                            new UIText(sub) { Class = "text-xs text-secondary" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class RatingDemo : Component
    {
        private readonly State<int> _rating = new(4);

        protected override Node Build()
        {
            int score = _rating.Value;
            string sentiment = score switch
            {
                1 => "Needs work",
                2 => "Fair",
                3 => "Good",
                4 => "Great",
                5 => "Exceptional",
                _ => "Unrated",
            };

            return new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    new Rating
                    {
                        Value = score,
                        ValueChanged = v => _rating.Value = v,
                        Max = 5,
                        Size = ControlSize.Large,
                    },
                    new Badge
                    {
                        Variant = score >= 4 ? BadgeVariant.Success : score >= 3 ? BadgeVariant.Default : BadgeVariant.Warning,
                        Children = [new UIText(score.ToString(CultureInfo.InvariantCulture) + " / 5 · " + sentiment)],
                    },
                ],
            };
        }
    }

    private sealed partial class SliderDemo : Component
    {
        private readonly State<double> _value = new(65d);

        protected override Node Build()
        {
            double val = _value.Value;

            return new Div
            {
                Class = "flex flex-col gap-3 w-full max-w-md",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new UIText("Output gain") { Class = "text-sm font-medium text-foreground" },
                            new Badge
                            {
                                Variant = BadgeVariant.Secondary,
                                Children = [new UIText(Math.Round(val).ToString("0", CultureInfo.InvariantCulture) + "%")],
                            },
                        ],
                    },
                    new Slider
                    {
                        Value = val,
                        ValueChanged = v => _value.Value = v,
                        Min = 0,
                        Max = 100,
                        Step = 1,
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            PresetButton("25%", 25d),
                            PresetButton("50%", 50d),
                            PresetButton("75%", 75d),
                            PresetButton("100%", 100d),
                        ],
                    },
                ],
            };
        }

        private Node PresetButton(string label, double target)
            => new ArcButton
            {
                Size = ControlSize.Small,
                Variant = Math.Abs(_value.Value - target) < 0.5 ? ButtonVariant.Primary : ButtonVariant.Ghost,
                OnClick = _ => _value.Value = target,
                Children = [new UIText(label)],
            };
    }

    private sealed partial class ElasticSliderDemo : Component
    {
        private readonly State<double> _volume = new(72d);
        private readonly State<double> _brightness = new(54d);

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-5 w-full max-w-md",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between",
                                Children =
                                [
                                    new UIText("Volume") { Class = "text-xs font-medium text-secondary" },
                                    new UIText(Math.Round(_volume.Value).ToString("0", CultureInfo.InvariantCulture) + "%") { Class = "text-xs font-medium tabular-nums text-foreground" },
                                ],
                            },
                            new ElasticSlider
                            {
                                Value = _volume.Value,
                                ValueChanged = v => _volume.Value = v,
                                Min = 0,
                                Max = 100,
                                LeadingIcon = ArcIcons.Minus,
                                TrailingIcon = ArcIcons.Volume2,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between",
                                Children =
                                [
                                    new UIText("Display brightness") { Class = "text-xs font-medium text-secondary" },
                                    new UIText(Math.Round(_brightness.Value).ToString("0", CultureInfo.InvariantCulture) + "%") { Class = "text-xs font-medium tabular-nums text-foreground" },
                                ],
                            },
                            new ElasticSlider
                            {
                                Value = _brightness.Value,
                                ValueChanged = v => _brightness.Value = v,
                                Min = 0,
                                Max = 100,
                                LeadingIcon = ArcIcons.Moon,
                                TrailingIcon = ArcIcons.Sun,
                            },
                        ],
                    },
                    new UIText("Tip: drag past 0% or 100% and release to feel the rubber-band spring snap back.")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
    }

    private sealed partial class InputDemo : Component
    {
        private readonly State<string> _email = new("alex@awaui.dev");

        protected override Node Build()
        {
            string val = _email.Value;

            return new Div
            {
                Class = "flex flex-col gap-2 w-full",
                Children =
                [
                    new ArcInput
                    {
                        Value = val,
                        ValueChanged = v => _email.Value = v,
                        Placeholder = "you@company.com",
                        Leading = BatchAGlyph(ArcIcons.Mail, "size-4 shrink-0 text-muted pointer-events-none"),
                        Trailing = new Kbd { Text = "@" },
                    },
                    new UIText("Current value: " + (val.Length == 0 ? "(empty)" : val))
                    {
                        Class = "text-xs text-secondary truncate",
                    },
                ],
            };
        }
    }

    private sealed partial class TextareaDemo : Component
    {
        private readonly State<string> _notes = new("AwA.Arc brings tactile spring physics, OKLCH design tokens, and 67 cohesive controls to AwAUI.");

        protected override Node Build()
            => new Div
            {
                Class = "w-full max-w-md",
                Children =
                [
                    new Textarea
                    {
                        Value = _notes.Value,
                        ValueChanged = v => _notes.Value = v,
                        Placeholder = "Write release notes...",
                        Rows = 4,
                        MaxLength = 200,
                        ShowCount = true,
                    },
                ],
            };
    }

    private sealed partial class PasswordFieldDemo : Component
    {
        private readonly State<string> _password = new("ArcSpring#2026");

        protected override Node Build()
        {
            string pw = _password.Value;

            return new Div
            {
                Class = "flex flex-col gap-2 w-full max-w-sm",
                Children =
                [
                    new PasswordField
                    {
                        Value = pw,
                        ValueChanged = v => _password.Value = v,
                        Placeholder = "Enter password...",
                    },
                    new UIText("Length: " + pw.Length.ToString(CultureInfo.InvariantCulture) + " characters")
                    {
                        Class = "text-xs tabular-nums text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class PasswordStrengthDemo : Component
    {
        private readonly State<string> _password = new("Arc2026!");

        protected override Node Build()
        {
            string pw = _password.Value;
            int score = PasswordStrength.EvaluateScore(pw);

            return new Div
            {
                Class = "flex flex-col gap-3 w-full max-w-sm",
                Children =
                [
                    new PasswordField
                    {
                        Value = pw,
                        ValueChanged = v => _password.Value = v,
                        Placeholder = "Type to evaluate strength...",
                    },
                    new PasswordStrength
                    {
                        Password = pw,
                        ShowLabel = true,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 pt-1",
                        Children =
                        [
                            SampleButton("Weak", "abc"),
                            SampleButton("Fair", "Arc12"),
                            SampleButton("Good", "ArcDesign9"),
                            SampleButton("Strong", "ArcDesign#2026!"),
                            new Badge
                            {
                                Variant = BadgeVariant.Outline,
                                Class = "ml-auto",
                                Children = [new UIText("Score " + score.ToString(CultureInfo.InvariantCulture) + "/4")],
                            },
                        ],
                    },
                ],
            };
        }

        private Node SampleButton(string label, string sample)
            => new ArcButton
            {
                Size = ControlSize.Small,
                Variant = ButtonVariant.Ghost,
                OnClick = _ => _password.Value = sample,
                Children = [new UIText(label)],
            };
    }

    private sealed partial class SearchFieldDemo : Component
    {
        private static readonly string[] s_catalog =
        [
            "ActionButton",
            "BillingToggle",
            "Button",
            "ChipGroup",
            "Combobox",
            "ElasticSlider",
            "HoldToConfirm",
            "PasswordStrength",
            "RadioCards",
            "SegmentedControl",
            "ShortcutRecorder",
            "TagInput",
        ];

        private readonly State<string> _query = new("");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string q = _query.Value.Trim();
            var matches = new NodeList();
            int matchCount = 0;

            for (int i = 0; i < s_catalog.Length; i++)
            {
                string item = s_catalog[i];
                if (q.Length == 0 || item.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    matchCount++;
                    if (matches.Count < 6)
                    {
                        matches.Add(new Badge
                        {
                            Key = item,
                            Variant = BadgeVariant.Default,
                            Children = [new UIText(item)],
                        });
                    }
                }
            }

            return new Div
            {
                Class = "flex flex-col gap-3 w-full max-w-md",
                Children =
                [
                    new SearchField
                    {
                        Value = _query.Value,
                        ValueChanged = v => _query.Value = v,
                        OnSubmit = term => Toasts?.Show("Search submitted", term.Length == 0 ? "Empty query" : "Query: " + term, ToastTone.Info, 2200),
                        Placeholder = "Filter components...",
                        ShortcutHint = "⌘K",
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 min-h-7",
                        Children = matchCount > 0
                            ? matches
                            : [new UIText("No components match \"" + q + "\".") { Class = "text-xs text-muted" }],
                    },
                ],
            };
        }
    }

    private sealed partial class InlineEditDemo : Component
    {
        private readonly State<string> _title = new("AwA.Arc Design System");
        private readonly State<string> _subtitle = new("OKLCH tokens + physical springs");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-2 w-full max-w-md rounded-panel border border-border bg-surface p-4",
                Children =
                [
                    new UIText("Project title") { Class = "text-[11px] font-medium uppercase tracking-wide text-muted px-2.5" },
                    new InlineEdit
                    {
                        Value = _title.Value,
                        ValueChanged = v => _title.Value = v,
                        Placeholder = "Untitled project",
                        Class = "font-semibold",
                    },
                    new UIText("Tagline") { Class = "mt-1 text-[11px] font-medium uppercase tracking-wide text-muted px-2.5" },
                    new InlineEdit
                    {
                        Value = _subtitle.Value,
                        ValueChanged = v => _subtitle.Value = v,
                        Placeholder = "Add a short tagline...",
                    },
                ],
            };
    }

    private sealed partial class NumberFieldDemo : Component
    {
        private readonly State<double> _seats = new(4d);
        private readonly State<double> _price = new(19.0d);
        private readonly State<double> _temp = new(21d);

        protected override Node Build()
        {
            double seats = _seats.Value;
            double price = _price.Value;
            double total = seats * price;

            return new Div
            {
                Class = "flex flex-col gap-4 w-full max-w-md",
                Children =
                [
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1.5",
                                Children =
                                [
                                    new UIText("Team seats") { Class = "text-xs font-medium text-secondary" },
                                    new NumberField
                                    {
                                        Value = seats,
                                        ValueChanged = v => _seats.Value = v,
                                        Min = 1,
                                        Max = 50,
                                        Step = 1,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1.5",
                                Children =
                                [
                                    new UIText("Rate ($/seat)") { Class = "text-xs font-medium text-secondary" },
                                    new NumberField
                                    {
                                        Value = price,
                                        ValueChanged = v => _price.Value = v,
                                        Min = 5.0,
                                        Max = 99.0,
                                        Step = 0.5,
                                        Format = "0.00",
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1.5",
                                Children =
                                [
                                    new UIText("Temperature (°C)") { Class = "text-xs font-medium text-secondary" },
                                    new NumberField
                                    {
                                        Value = _temp.Value,
                                        ValueChanged = v => _temp.Value = v,
                                        Min = -20,
                                        Max = 40,
                                        Step = 1,
                                    },
                                ],
                            },
                        ],
                    },
                    new Badge
                    {
                        Variant = BadgeVariant.Secondary,
                        Class = "w-fit",
                        Children = [new UIText("Monthly estimate: $" + total.ToString("0.00", CultureInfo.InvariantCulture))],
                    },
                ],
            };
        }
    }

    private sealed partial class TagInputDemo : Component
    {
        private readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);

        protected override Node Build()
        {
            var current = _tags.Value;

            return new Div
            {
                Class = "flex flex-col gap-2 w-full max-w-md",
                Children =
                [
                    new TagInput
                    {
                        Tags = current,
                        TagsChanged = next => _tags.Value = next,
                        Placeholder = "Type tag and press Enter...",
                        MaxTags = 6,
                    },
                    new UIText(current.Count.ToString(CultureInfo.InvariantCulture) + " / 6 tags · Press Enter or comma to add, Backspace to remove")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
        }
    }

    private sealed partial class ShortcutRecorderDemo : Component
    {
        private readonly State<string> _commandKey = new("Cmd+K");
        private readonly State<string> _searchKey = new("Ctrl+Shift+F");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-3 w-full max-w-sm",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new UIText("Command palette") { Class = "text-xs font-medium text-secondary" },
                            new ShortcutRecorder
                            {
                                Shortcut = _commandKey.Value,
                                ShortcutChanged = s => _commandKey.Value = s,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new UIText("Global search") { Class = "text-xs font-medium text-secondary" },
                            new ShortcutRecorder
                            {
                                Shortcut = _searchKey.Value,
                                ShortcutChanged = s => _searchKey.Value = s,
                            },
                        ],
                    },
                ],
            };
    }

    private sealed partial class SelectDemo : Component
    {
        private static readonly SelectOption[] s_regions =
        [
            new("us-east", "US East (Virginia)", "12 ms · Primary cluster", ArcIcons.Globe),
            new("eu-central", "EU Central (Frankfurt)", "28 ms · GDPR compliant", ArcIcons.Server),
            new("ap-northeast", "Asia Pacific (Tokyo)", "64 ms · Edge replica", ArcIcons.Cloud),
            new("sa-east", "South America (São Paulo)", "Maintenance window", ArcIcons.Database, IsEnabled: false),
        ];

        private readonly State<string> _region = new("us-east");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-2.5 w-full max-w-xs",
                Children =
                [
                    new Select
                    {
                        Options = s_regions,
                        Value = _region.Value,
                        ValueChanged = v => _region.Value = v,
                        Placeholder = "Select deployment region...",
                    },
                    new UIText("Selected region key: " + _region.Value)
                    {
                        Class = "text-xs font-mono text-secondary",
                    },
                ],
            };
    }

    private sealed partial class ComboboxDemo : Component
    {
        private static readonly SelectOption[] s_frameworks =
        [
            new("awaui", "AwAUI", "Retained-mode C# UI + Tailwind v4", ArcIcons.Sparkles),
            new("arc", "AwA.Arc", "67 tactile components with springs", ArcIcons.Layers),
            new("dotnet", ".NET 11", "Native AOT & cross-platform runtime", ArcIcons.Cpu),
            new("skia", "Skia / Vector", "Hardware-accelerated 2D rendering", ArcIcons.Palette),
            new("lucide", "Lucide Icons", "Crisp 24×24 stroked SVG glyphs", ArcIcons.Code),
            new("tailwind", "Tailwind v4", "CSS custom property design tokens", ArcIcons.SlidersHorizontal),
        ];

        private readonly State<string> _selected = new("arc");

        protected override Node Build()
            => new Div
            {
                Class = "flex flex-col gap-2.5 w-full max-w-xs",
                Children =
                [
                    new Combobox
                    {
                        Options = s_frameworks,
                        Value = _selected.Value,
                        ValueChanged = v => _selected.Value = v,
                        Placeholder = "Select stack layer...",
                        SearchPlaceholder = "Filter stack...",
                        EmptyText = "No matching layer.",
                    },
                    new UIText("Active value: " + _selected.Value)
                    {
                        Class = "text-xs font-mono text-secondary",
                    },
                ],
            };
    }

    private sealed partial class ChipGroupDemo : Component
    {
        private static readonly ChipOption[] s_categories =
        [
            new("ui", "Components", ArcIcons.Layers),
            new("motion", "Motion", ArcIcons.Sparkles),
            new("tokens", "Tokens", ArcIcons.Palette),
            new("charts", "Charts", ArcIcons.ChartBar),
            new("overlays", "Overlays", ArcIcons.Filter),
        ];

        private readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);

        protected override Node Build()
        {
            var current = _selected.Value;
            string summary = current.Count == 0 ? "None selected" : string.Join(", ", current);

            return new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new ChipGroup
                    {
                        Multiple = true,
                        Options = s_categories,
                        Values = current,
                        ValuesChanged = next => _selected.Value = next,
                    },
                    new UIText("Active filters (" + current.Count.ToString(CultureInfo.InvariantCulture) + "): " + summary)
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class ChipGroupSingleDemo : Component
    {
        private static readonly ChipOption[] s_statuses =
        [
            new("all", "All"),
            new("active", "Active"),
            new("draft", "Draft"),
            new("archived", "Archived"),
        ];

        private readonly State<string> _status = new("active");

        protected override Node Build()
            => new ChipGroup
            {
                Multiple = false,
                Options = s_statuses,
                Value = _status.Value,
                ValueChanged = next => _status.Value = next,
            };
    }

    private sealed partial class FormDemo : Component
    {
        private static readonly SelectOption[] s_roles =
        [
            new("design", "Design Engineer", "Tokens, typography & motion"),
            new("frontend", "UI Developer", "Components & interactive views"),
            new("lead", "Tech Lead", "Architecture & platform"),
        ];

        private readonly State<string> _name = new("Alex Rivera");
        private readonly State<string> _email = new("alex@awaui.dev");
        private readonly State<string> _role = new("design");
        private readonly State<string> _bio = new("Building fluid desktop and mobile experiences with AwA.Arc.");
        private readonly State<bool> _updates = new(true);
        private readonly State<string?> _nameError = new((string?)null);
        private readonly State<string?> _emailError = new((string?)null);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
            => new Div
            {
                Class = "w-full max-w-md",
                Children =
                [
                    new Form
                    {
                        OnSubmit = HandleSubmit,
                        Children =
                        [
                            new FormItem
                            {
                                Label = "Full name",
                                For = "gallery-form-name",
                                Required = true,
                                Error = _nameError.Value,
                                Children =
                                [
                                    new ArcInput
                                    {
                                        Id = "gallery-form-name",
                                        Value = _name.Value,
                                        Invalid = !string.IsNullOrEmpty(_nameError.Value),
                                        Placeholder = "Enter your full name",
                                        ValueChanged = v =>
                                        {
                                            _name.Value = v;
                                            if (_nameError.Peek() is not null) _nameError.Value = null;
                                        },
                                    },
                                ],
                            },
                            new FormItem
                            {
                                Label = "Work email",
                                For = "gallery-form-email",
                                Required = true,
                                Description = "Used for build notifications and release digests.",
                                Error = _emailError.Value,
                                Children =
                                [
                                    new ArcInput
                                    {
                                        Id = "gallery-form-email",
                                        Value = _email.Value,
                                        Invalid = !string.IsNullOrEmpty(_emailError.Value),
                                        Placeholder = "you@company.com",
                                        Leading = BatchAGlyph(ArcIcons.Mail, "size-4 shrink-0 text-muted pointer-events-none"),
                                        ValueChanged = v =>
                                        {
                                            _email.Value = v;
                                            if (_emailError.Peek() is not null) _emailError.Value = null;
                                        },
                                    },
                                ],
                            },
                            new FormItem
                            {
                                Label = "Role",
                                Description = "Tailors default templates for your workflow.",
                                Children =
                                [
                                    new Select
                                    {
                                        Options = s_roles,
                                        Value = _role.Value,
                                        ValueChanged = v => _role.Value = v,
                                    },
                                ],
                            },
                            new FormItem
                            {
                                Label = "Short bio",
                                For = "gallery-form-bio",
                                Children =
                                [
                                    new Textarea
                                    {
                                        Id = "gallery-form-bio",
                                        Value = _bio.Value,
                                        ValueChanged = v => _bio.Value = v,
                                        Rows = 3,
                                        MaxLength = 140,
                                        ShowCount = true,
                                    },
                                ],
                            },
                            new FormItem
                            {
                                Children =
                                [
                                    new Switch
                                    {
                                        Label = "Subscribe to weekly AwA.Arc release notes",
                                        Checked = _updates.Value,
                                        CheckedChanged = v => _updates.Value = v,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2.5 pt-1",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Primary,
                                        OnClick = _ => HandleSubmit(),
                                        Children = [BatchAGlyph(ArcIcons.Check), new UIText("Save profile")],
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        OnClick = _ => ResetForm(),
                                        Children = [new UIText("Clear")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };

        private void HandleSubmit()
        {
            string name = _name.Peek().Trim();
            string email = _email.Peek().Trim();

            string? nameErr = name.Length == 0 ? "Please enter your name." : null;
            string? emailErr = email.Length == 0 || !email.Contains('@', StringComparison.Ordinal)
                ? "Please provide a valid email address."
                : null;

            _nameError.Value = nameErr;
            _emailError.Value = emailErr;

            if (nameErr is not null || emailErr is not null)
            {
                Toasts?.Show("Validation required", "Fix the highlighted form fields before submitting.", ToastTone.Warning, 3000);
                return;
            }

            Toasts?.Show(
                "Profile saved",
                name + " (" + email + ") · role: " + _role.Peek(),
                ToastTone.Success,
                3500);
        }

        private void ResetForm()
        {
            _name.Value = "";
            _email.Value = "";
            _bio.Value = "";
            _nameError.Value = null;
            _emailError.Value = null;
        }
    }
}
