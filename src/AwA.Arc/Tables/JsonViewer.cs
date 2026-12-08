using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Interactive collapsible JSON inspector parsed via <see cref="JsonDocument"/> with syntax-colored
/// keys, strings, numbers, booleans, nulls, and collapsed item counts.
/// </summary>
public sealed partial class JsonViewer : Component
{
    private readonly State<Dictionary<string, bool>> _overrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private string? _lastJson;
    private string? _parsedJson;
    private JsonDocument? _parsedDoc;
    private string? _parseError;

    public string Json { get; set; } = "{}";
    public int InitialExpandDepth { get; set; } = 2;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _parsedDoc?.Dispose();
        _parsedDoc = null;
        _parsedJson = null;
        _lastJson = null;
        _parseError = null;
    }

    protected override Node Build()
    {
        string raw = Json ?? "";

        UseEffect(() =>
        {
            if (_lastJson is not null && !string.Equals(_lastJson, raw, StringComparison.Ordinal))
            {
                _overrides.Value = new Dictionary<string, bool>(StringComparer.Ordinal);
            }
            _lastJson = raw;
            return null;
        }, raw);

        if (!string.Equals(_parsedJson, raw, StringComparison.Ordinal))
        {
            _parsedDoc?.Dispose();
            _parsedDoc = null;
            _parseError = null;
            _parsedJson = raw;
            try
            {
                _parsedDoc = JsonDocument.Parse(raw);
            }
            catch (JsonException ex)
            {
                _parseError = ex.Message;
            }
        }

        var overrides = _overrides.Value;
        Node content = _parsedDoc is not null
            ? RenderElement(_parsedDoc.RootElement, "$", propertyName: null, depth: 0, overrides)
            : new Div
            {
                Class = "rounded-control border border-danger/30 bg-danger-subtle px-3 py-2 text-xs text-danger",
                Children = [new UIText("Invalid JSON: " + _parseError)],
            };

        return ArcParts.Style(
            new Div { Children = [content] },
            "arc-json-viewer",
            "w-full text-left rounded-panel border border-border bg-surface p-4 font-mono text-[13px] leading-6 shadow-resting overflow-x-auto",
            Class,
            Rest);
    }

    private Node RenderElement(JsonElement element, string path, string? propertyName, int depth, Dictionary<string, bool> overrides)
    {
        if (element.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            bool isObject = element.ValueKind == JsonValueKind.Object;
            int count = isObject ? CountProperties(element) : element.GetArrayLength();
            bool expanded = overrides.TryGetValue(path, out bool custom) ? custom : depth < InitialExpandDepth;

            string openToken = isObject ? "{" : "[";
            string closeToken = isObject ? "}" : "]";

            var headerChildren = new NodeList(5);
            headerChildren.Add(ArcParts.Glyph(
                ArcIcons.ChevronRight,
                ArcParts.Cn("size-3.5 text-muted shrink-0 arc-chevron pointer-events-none", expanded ? "rotate-90" : null)));

            if (propertyName is not null)
            {
                headerChildren.Add(new UIText("\"" + propertyName + "\"") { Class = "text-foreground font-medium" });
                headerChildren.Add(new UIText(":") { Class = "text-muted mr-1" });
            }

            if (expanded && count > 0)
            {
                headerChildren.Add(new UIText(openToken) { Class = "text-secondary" });
                headerChildren.Add(new UIText(FormatCount(count, isObject)) { Class = "text-[11px] text-muted ml-1.5" });
            }
            else if (count == 0)
            {
                headerChildren.Add(new UIText(openToken + closeToken) { Class = "text-muted" });
            }
            else
            {
                headerChildren.Add(new UIText(openToken + " " + FormatCount(count, isObject) + " " + closeToken)
                {
                    Class = "text-muted",
                });
            }

            string togglePath = path;
            bool nextState = !expanded;
            var toggleBtn = new UIButton
            {
                Class = "inline-flex self-start items-center justify-start gap-1 rounded px-1 py-0.5 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => SetExpanded(togglePath, nextState),
                Children = headerChildren,
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";

            if (!expanded || count == 0)
            {
                return new Div { Class = "flex flex-col", Children = [toggleBtn] };
            }

            var childList = new NodeList(count);
            if (isObject)
            {
                foreach (var prop in element.EnumerateObject())
                {
                    string childPath = path + "." + prop.Name;
                    childList.Add(RenderElement(prop.Value, childPath, prop.Name, depth + 1, overrides));
                }
            }
            else
            {
                int idx = 0;
                foreach (var item in element.EnumerateArray())
                {
                    string childPath = path + "[" + idx.ToString(CultureInfo.InvariantCulture) + "]";
                    childList.Add(RenderElement(item, childPath, propertyName: null, depth + 1, overrides));
                    idx++;
                }
            }

            return new Div
            {
                Class = "flex flex-col",
                Children =
                [
                    toggleBtn,
                    new Div
                    {
                        Class = "ml-2.5 pl-4 border-l border-border-subtle flex flex-col animate-arc-menu-item-in",
                        Children = childList,
                    },
                    new UIText(closeToken) { Class = "pl-5 text-secondary" },
                ],
            };
        }

        // Primitive leaf
        var rowChildren = new NodeList(4);
        if (propertyName is not null)
        {
            rowChildren.Add(new UIText("\"" + propertyName + "\"") { Class = "text-foreground font-medium" });
            rowChildren.Add(new UIText(":") { Class = "text-muted mr-1.5" });
        }

        var (text, valueClass) = FormatPrimitive(element);
        rowChildren.Add(new UIText(text) { Class = valueClass });

        return new Div
        {
            Class = "flex items-baseline pl-5 py-0.5",
            Children = rowChildren,
        };
    }

    private void SetExpanded(string path, bool expanded)
    {
        var next = new Dictionary<string, bool>(_overrides.Peek(), StringComparer.Ordinal)
        {
            [path] = expanded,
        };
        _overrides.Value = next;
    }

    private static int CountProperties(JsonElement obj)
    {
        int n = 0;
        foreach (var _ in obj.EnumerateObject())
        {
            n++;
        }
        return n;
    }

    private static string FormatCount(int count, bool isObject)
    {
        string noun = isObject ? (count == 1 ? "key" : "keys") : (count == 1 ? "item" : "items");
        return count.ToString(CultureInfo.InvariantCulture) + " " + noun;
    }

    private static (string Text, string ClassName) FormatPrimitive(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => ("\"" + (element.GetString() ?? "") + "\"", "text-success break-all"),
        JsonValueKind.Number => (element.GetRawText(), "text-series-1 tabular-nums"),
        JsonValueKind.True => ("true", "text-series-2 font-medium"),
        JsonValueKind.False => ("false", "text-series-2 font-medium"),
        JsonValueKind.Null => ("null", "text-muted italic"),
        _ => (element.GetRawText(), "text-secondary"),
    };
}
