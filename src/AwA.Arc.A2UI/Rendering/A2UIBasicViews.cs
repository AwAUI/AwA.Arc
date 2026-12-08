using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.A2UI;

/// <summary>The A2UI 1.0 basic catalog's 18 components rendered with AwA.Arc controls.</summary>
public static class A2UIBasicViews
{
    public static void RegisterAll(A2UIComponentRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        string id = A2UICatalogs.BasicCatalogId;
        registry.Register(id, "Text", BuildText)
                .Register(id, "Image", BuildImage)
                .Register(id, "Icon", BuildIcon)
                .Register(id, "Video", (n, c) => BuildMedia(n, c, isVideo: true))
                .Register(id, "AudioPlayer", (n, c) => BuildMedia(n, c, isVideo: false))
                .Register(id, "Row", (n, c) => BuildFlex(n, c, A2UIOrientation.Horizontal))
                .Register(id, "Column", (n, c) => BuildFlex(n, c, A2UIOrientation.Vertical))
                .Register(id, "List", BuildList)
                .Register(id, "Card", BuildCard)
                .Register(id, "Tabs", BuildTabs)
                .Register(id, "Modal", BuildModal)
                .Register(id, "Divider", BuildDivider)
                .Register(id, "Button", BuildButton)
                .Register(id, "TextField", BuildTextField)
                .Register(id, "CheckBox", BuildCheckBox)
                .Register(id, "ChoicePicker", BuildChoicePicker)
                .Register(id, "Slider", BuildSlider)
                .Register(id, "DateTimeInput", BuildDateTimeInput);
    }

    /// <summary>Compact error strip shown for unknown or cyclic components when error placeholders are enabled.</summary>
    public static Node ErrorStrip(A2UIFallbackInfo info)
    {
        string text = info.State == A2UINodeState.Cyclic
            ? $"'{info.ComponentId}' contains itself"
            : $"'{info.ComponentId}': unknown component {info.ComponentType}";

        var strip = new Div
        {
            Class = "rounded-control border border-danger bg-danger-subtle px-2.5 py-1 text-xs text-danger",
            Children = [new UIText(text)],
        };
        strip.Attributes["data-slot"] = "a2ui-error-strip";
        return strip;
    }

    internal static string? CheckMessage(A2UINode node)
        => node.Validation.FirstOrDefault(v => !v.Valid) is { } failed ? failed.Message ?? "Invalid value." : null;

    private static Node BuildText(A2UINode node, A2UIBuildContext context)
        => A2UIInlineMarkdown.BuildNode(node.GetString("text"), node.GetString("variant"));

    private static Node BuildImage(A2UINode node, A2UIBuildContext context)
    {
        var uri = context.Renderer.Options.UrlPolicy.ResolveMedia(node.GetString("url"), context.Renderer.Options.BaseUri);
        string variant = node.GetString("variant") ?? "mediumFeature";
        string? description = node.GetString("description");

        if (variant == "avatar")
        {
            return new Avatar
            {
                Name = description ?? "Avatar",
                Src = uri?.ToString(),
            };
        }

        string sizeStyle = variant switch
        {
            "icon" => "width: 24px; height: 24px;",
            "smallFeature" => "width: 64px; height: 64px;",
            "largeFeature" => "width: 100%; height: 280px;",
            "header" => "width: 100%; height: 200px;",
            _ => "width: 100%; height: 160px;",
        };

        string fitClass = node.GetString("fit") switch
        {
            "contain" or "scaleDown" => "object-contain",
            "cover" => "object-cover",
            "none" => "object-none",
            _ => "object-fill",
        };

        if (uri is null)
        {
            var placeholder = new Div
            {
                Class = "flex items-center justify-center rounded-control border border-border bg-surface-muted text-xs text-muted",
                Style = sizeStyle,
                Children = [new UIText(description ?? "Image")],
            };
            placeholder.Attributes["data-slot"] = "a2ui-image-placeholder";
            return placeholder;
        }

        var img = new UIImage
        {
            Source = uri.ToString(),
            Alt = description ?? string.Empty,
            Class = "rounded-control " + fitClass,
            Style = sizeStyle,
        };
        img.Attributes["data-slot"] = "a2ui-image";
        return img;
    }

    private static Node BuildIcon(A2UINode node, A2UIBuildContext context)
    {
        string name = node.GetString("name") ?? "circle";
        string glyph = name switch
        {
            "check" or "checkCircle" => "✓",
            "close" or "cancel" => "✕",
            "add" or "plus" => "+",
            "remove" or "minus" => "−",
            "search" => "⌕",
            "star" => "★",
            "favorite" or "heart" => "♥",
            "warning" or "error" => "!",
            "info" => "i",
            "arrowBack" => "←",
            "arrowForward" => "→",
            "mail" => "✉",
            "phone" => "☎",
            "calendarToday" => "📅",
            "settings" => "⚙",
            "home" => "⌂",
            "person" or "accountCircle" => "☺",
            "play" => "▶",
            "pause" => "⏸",
            "volumeUp" => "🔊",
            _ => "•",
        };

        var badge = new Span
        {
            Class = "inline-flex size-6 items-center justify-center rounded-control text-sm text-foreground",
            Children = [new UIText(glyph)],
        };
        badge.Attributes["data-slot"] = "a2ui-icon";
        badge.Attributes["data-icon"] = name;
        badge.Attributes["aria-label"] = name;
        return badge;
    }

    private static Node BuildMedia(A2UINode node, A2UIBuildContext context, bool isVideo)
    {
        var uri = context.Renderer.Options.UrlPolicy.ResolveMedia(node.GetString("url"), context.Renderer.Options.BaseUri);
        string title = node.GetString("description") ?? (isVideo ? "Video" : "Audio");
        var panel = new Div
        {
            Class = "flex items-center justify-between gap-3 rounded-control border border-border bg-surface-muted/60 px-3 py-2 text-xs text-foreground",
            Children =
            [
                new Span { Class = "font-medium", Children = [new UIText((isVideo ? "▶ " : "♪ ") + title)] },
                new Span { Class = "truncate text-muted", Children = [new UIText(uri?.ToString() ?? "No media source")] },
            ],
        };
        panel.Attributes["data-slot"] = isVideo ? "a2ui-video" : "a2ui-audio";
        return panel;
    }

    private static Node BuildFlex(A2UINode node, A2UIBuildContext context, A2UIOrientation orientation)
    {
        return new A2UIFlexPanel
        {
            Orientation = orientation,
            Gap = 8.0,
            Justify = A2UIFlexPanel.ParseJustify(node.GetString("justify")),
            Align = A2UIFlexPanel.ParseAlign(node.GetString("align")),
            Children = context.BuildChildren(node.GetChildren()),
        };
    }

    private static Node BuildList(A2UINode node, A2UIBuildContext context)
    {
        var orientation = node.GetString("direction") == "horizontal"
            ? A2UIOrientation.Horizontal
            : A2UIOrientation.Vertical;
        return new A2UIFlexPanel
        {
            Orientation = orientation,
            Gap = 8.0,
            Align = A2UIFlexPanel.ParseAlign(node.GetString("align")),
            Children = context.BuildChildren(node.GetChildren()),
        };
    }

    private static Node BuildCard(A2UINode node, A2UIBuildContext context)
    {
        var child = node.GetChild("child");
        var children = new NodeList(1);
        if (child is not null)
        {
            children.Add(context.BuildChild(child));
        }

        return new Card
        {
            Class = "p-4",
            Children = children,
        };
    }

    private static Node BuildTabs(A2UINode node, A2UIBuildContext context)
    {
        var rawTabs = node.Get("tabs") as JsonArray ?? new JsonArray();
        var childNodes = node.GetChildren("tabs");
        var triggers = new NodeList(rawTabs.Count);
        var contents = new NodeList(rawTabs.Count);
        string firstValue = "tab-0";

        for (int i = 0; i < rawTabs.Count; i++)
        {
            string val = "tab-" + i.ToString(CultureInfo.InvariantCulture);
            if (i == 0) firstValue = val;
            string title = rawTabs[i] is JsonObject obj
                ? A2UIJson.ToDisplayString(obj["title"])
                : $"Tab {i + 1}";

            triggers.Add(new TabsTrigger { Value = val, Children = [new UIText(title)] });
            Node body = i < childNodes.Count ? context.BuildChild(childNodes[i]) : new Div();
            contents.Add(new TabsContent { Value = val, Children = [body] });
        }

        var tabChildren = new NodeList(1 + contents.Count)
        {
            new TabsList { Children = triggers },
        };
        foreach (var c in contents)
        {
            tabChildren.Add(c);
        }

        return new Tabs
        {
            DefaultValue = firstValue,
            Children = tabChildren,
        };
    }

    private static Node BuildModal(A2UINode node, A2UIBuildContext context)
    {
        var triggerNode = node.GetChild("trigger");
        var contentNode = node.GetChild("content");

        var triggerChild = triggerNode is not null
            ? context.BuildChild(triggerNode)
            : new Button { Children = [new UIText("Open")] };
        var bodyChild = contentNode is not null ? context.BuildChild(contentNode) : new Div();

        return new Dialog
        {
            Children =
            [
                new DialogTrigger { Children = [triggerChild] },
                new DialogContent { Children = [bodyChild] },
            ],
        };
    }

    private static Node BuildDivider(A2UINode node, A2UIBuildContext context)
    {
        bool vertical = node.GetString("axis") == "vertical";
        var div = new Div
        {
            Class = vertical ? "w-px self-stretch bg-border" : "h-px w-full bg-border my-1",
        };
        div.Attributes["data-slot"] = "a2ui-divider";
        div.Attributes["role"] = "separator";
        return div;
    }

    private static Node BuildButton(A2UINode node, A2UIBuildContext context)
    {
        var child = node.GetChild("child");
        string variant = node.GetString("variant") ?? "default";
        ButtonVariant arcVariant = variant switch
        {
            "primary" => ButtonVariant.Primary,
            "borderless" => ButtonVariant.Ghost,
            _ => ButtonVariant.Secondary,
        };

        var children = new NodeList(1);
        if (child is not null)
        {
            children.Add(context.BuildChild(child));
        }
        else
        {
            children.Add(new UIText("Action"));
        }

        return new Button
        {
            Variant = arcVariant,
            Disabled = !node.IsValid,
            OnClick = _ => node.InvokeAction(),
            Children = children,
        };
    }

    private static Node BuildTextField(A2UINode node, A2UIBuildContext context)
    {
        string? label = node.GetString("label");
        string value = node.GetString("value") ?? string.Empty;
        string variant = node.GetString("variant") ?? "shortText";
        string? error = CheckMessage(node);

        Node editor;
        if (variant == "longText")
        {
            editor = new Textarea
            {
                Value = value,
                Invalid = error is not null,
                ValueChanged = text => node.Write("value", JsonValue.Create(text)),
            };
        }
        else
        {
            editor = new Input
            {
                Value = value,
                Invalid = error is not null,
                InputType = variant switch
                {
                    "obscured" => "password",
                    "number" => "number",
                    _ => "text",
                },
                ValueChanged = text => node.Write("value", JsonValue.Create(text)),
            };
        }

        return WrapField(label, editor, error);
    }

    private static Node BuildCheckBox(A2UINode node, A2UIBuildContext context)
    {
        string? label = node.GetString("label");
        bool isChecked = node.GetBoolean("value") == true;
        string? error = CheckMessage(node);

        var cb = new Checkbox
        {
            Checked = isChecked,
            Label = label,
            CheckedChanged = v => node.Write("value", JsonValue.Create(v)),
        };

        return error is null ? cb : WrapField(null, cb, error);
    }

    private static Node BuildChoicePicker(A2UINode node, A2UIBuildContext context)
    {
        string? label = node.GetString("label");
        bool multi = node.GetString("variant") == "multipleSelection";
        var selected = new HashSet<string>(node.GetStringList("value") ?? [], StringComparer.Ordinal);
        var options = (node.Get("options") as JsonArray ?? new JsonArray()).OfType<JsonObject>().ToList();
        string? error = CheckMessage(node);

        var list = new NodeList(options.Count);
        foreach (var opt in options)
        {
            string val = A2UIJson.AsString(opt["value"]) ?? string.Empty;
            string optLabel = A2UIJson.ToDisplayString(opt["label"]);
            if (string.IsNullOrEmpty(optLabel)) optLabel = val;
            bool isSelected = selected.Contains(val);

            var btn = new UIButton
            {
                Class = isSelected
                    ? "rounded-control border border-accent bg-accent px-2.5 py-1 text-xs font-medium text-accent-foreground cursor-pointer"
                    : "rounded-control border border-border bg-surface px-2.5 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    var next = new JsonArray();
                    if (multi)
                    {
                        var updated = new HashSet<string>(selected, StringComparer.Ordinal);
                        if (!updated.Add(val)) updated.Remove(val);
                        foreach (var item in updated) next.Add((JsonNode?)JsonValue.Create(item));
                    }
                    else
                    {
                        next.Add((JsonNode?)JsonValue.Create(val));
                    }

                    node.Write("value", next);
                },
                Children = [new UIText(optLabel)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-selected"] = isSelected ? "true" : "false";
            list.Add(btn);
        }

        var group = new Div
        {
            Class = "flex flex-wrap gap-1.5",
            Children = list,
        };
        group.Attributes["data-slot"] = "a2ui-choice-picker";
        return WrapField(label, group, error);
    }

    private static Node BuildSlider(A2UINode node, A2UIBuildContext context)
    {
        string? label = node.GetString("label");
        double min = node.GetNumber("min") ?? 0;
        double max = node.GetNumber("max") ?? 100;
        if (max <= min) max = min + 1;
        double value = Math.Clamp(node.GetNumber("value") ?? min, min, max);
        string? error = CheckMessage(node);

        var slider = new Slider
        {
            Min = min,
            Max = max,
            Value = value,
            ShowValue = true,
            ValueChanged = v => node.Write("value", JsonValue.Create(v)),
        };

        return WrapField(label, slider, error);
    }

    private static Node BuildDateTimeInput(A2UINode node, A2UIBuildContext context)
    {
        string? label = node.GetString("label");
        string value = node.GetString("value") ?? string.Empty;
        bool enableDate = node.GetBoolean("enableDate") ?? true;
        bool enableTime = node.GetBoolean("enableTime") ?? false;
        string? error = CheckMessage(node);

        string placeholder = (enableDate, enableTime) switch
        {
            (true, true) => "YYYY-MM-DDTHH:mm",
            (false, true) => "HH:mm",
            _ => "YYYY-MM-DD",
        };

        var input = new Input
        {
            Value = value,
            Placeholder = placeholder,
            Invalid = error is not null,
            ValueChanged = text => node.Write("value", JsonValue.Create(text)),
        };

        return WrapField(label, input, error);
    }

    private static Node WrapField(string? label, Node control, string? error)
    {
        var items = new NodeList(3);
        if (!string.IsNullOrWhiteSpace(label))
        {
            items.Add(new Span
            {
                Class = "text-xs font-medium text-secondary",
                Children = [new UIText(label)],
            });
        }

        items.Add(control);

        if (!string.IsNullOrWhiteSpace(error))
        {
            var errNode = new Span
            {
                Class = "text-xs text-danger",
                Children = [new UIText(error)],
            };
            errNode.Attributes["data-slot"] = "a2ui-validation-error";
            items.Add(errNode);
        }

        return new Div
        {
            Class = "flex flex-col gap-1 min-w-0",
            Children = items,
        };
    }
}
