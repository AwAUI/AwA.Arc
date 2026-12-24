using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Searchable settings command list: filter live, flip toggles, cycle enum choices, and trigger actions directly in place.</summary>
public sealed partial class SettingsCommand : Component
{
    public enum SettingKind { Toggle, Choice, Action }

    public sealed record SettingItem(
        string Id,
        string Title,
        string Category,
        string Description,
        SettingKind Kind,
        SvgDocument Icon,
        bool BoolValue = false,
        string[]? Choices = null,
        int ChoiceIndex = 0,
        string? ActionLabel = null);

    private readonly State<string> _query = new("");
    private readonly State<List<SettingItem>> _items = new(DefaultItems());
    private readonly State<string?> _status = new((string?)null);
    private readonly Ref<Element> _rootRef = new();

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<SettingItem> DefaultItems() =>
    [
        new("theme", "Color theme", "Appearance", "Cycle interface palette mode", SettingKind.Choice, ArcIcons.SunMoon, Choices: ["System", "Light", "Dark"], ChoiceIndex: 0),
        new("density", "Interface density", "Appearance", "Control spacing across tables and lists", SettingKind.Choice, ArcIcons.SlidersHorizontal, Choices: ["Comfortable", "Compact", "Spacious"], ChoiceIndex: 0),
        new("motion", "Reduced motion", "Accessibility", "Simplify spring transitions to quick fades", SettingKind.Toggle, ArcIcons.Activity, BoolValue: false),
        new("desktop-notif", "Desktop notifications", "Notifications", "Alert when mentioned or assigned", SettingKind.Toggle, ArcIcons.Bell, BoolValue: true),
        new("digest", "Email digest cadence", "Notifications", "Frequency of workspace activity summaries", SettingKind.Choice, ArcIcons.Mail, Choices: ["Daily", "Weekly", "Never"], ChoiceIndex: 1),
        new("export", "Export workspace data", "Data", "Generate a signed JSON & CSV archive", SettingKind.Action, ArcIcons.Download, ActionLabel: "Export"),
        new("cache", "Clear local cache", "Advanced", "Reset offline query cache and reload tokens", SettingKind.Action, ArcIcons.RefreshCw, ActionLabel: "Clear"),
    ];

    protected override Node Build()
    {
        var all = _items.Value;
        string q = _query.Value.Trim();

        var filtered = string.IsNullOrEmpty(q)
            ? all
            : all.Where(s =>
                s.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.Category.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.Description.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        var header = BlockParts.HeaderBar(
            "Quick settings",
            "Find and adjust any preference without leaving your workflow",
            new SearchField
            {
                Value = _query.Value,
                ValueChanged = v => _query.Value = v,
                Placeholder = "Filter settings...",
                Size = ControlSize.Small,
                ShortcutHint = "⌘,",
                Class = "w-56",
            },
            ArcIcons.Settings);

        var rows = new NodeList();
        if (filtered.Count == 0)
        {
            rows.Add(new EmptyState
            {
                Icon = ArcIcons.Search,
                Title = "No matching settings",
                Description = "Try \"theme\", \"motion\", or \"export\".",
                Class = "py-8",
            });
        }
        else
        {
            foreach (var item in filtered)
            {
                string sid = item.Id;
                Node control = item.Kind switch
                {
                    SettingKind.Toggle => new Switch
                    {
                        Key = "sw-" + sid,
                        Checked = item.BoolValue,
                        CheckedChanged = v =>
                        {
                            _items.Value = all.Select(x => string.Equals(x.Id, sid, StringComparison.Ordinal) ? x with { BoolValue = v } : x).ToList();
                            _status.Value = item.Title + " set to " + (v ? "On" : "Off");
                        },
                    },
                    SettingKind.Choice => new ArcButton
                    {
                        Key = "ch-" + sid,
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            int len = item.Choices?.Length ?? 1;
                            int nextIdx = (item.ChoiceIndex + 1) % Math.Max(1, len);
                            string label = item.Choices is not null && nextIdx < item.Choices.Length ? item.Choices[nextIdx] : "";
                            _items.Value = all.Select(x => string.Equals(x.Id, sid, StringComparison.Ordinal) ? x with { ChoiceIndex = nextIdx } : x).ToList();
                            _status.Value = item.Title + " cycled to " + label;
                        },
                        Children =
                        [
                            new UIText(item.Choices is not null && item.ChoiceIndex < item.Choices.Length ? item.Choices[item.ChoiceIndex] : ""),
                            BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3 text-muted"),
                        ],
                    },
                    _ => new ArcButton
                    {
                        Key = "ac-" + sid,
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _status.Value = "Triggered: " + item.Title,
                        Children = [new UIText(item.ActionLabel ?? "Run")],
                    },
                };

                rows.Add(new Div
                {
                    Class = "arc-app-row flex items-center justify-between gap-4 border-b border-border-subtle px-5 py-3 last:border-b-0 hover:bg-surface-muted/30 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3 min-w-0 flex-1",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex size-8 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface-muted text-secondary",
                                    Children = [BlockParts.Glyph(item.Icon, "size-4")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2",
                                            Children =
                                            [
                                                new Span { Class = "text-sm font-medium text-foreground", Children = [AppBlockHelpers.HighlightText(item.Title, q)] },
                                                new Badge { Key = "cat-" + sid, Variant = BadgeVariant.Default, Class = "min-h-0 px-1.5 py-0 text-[10px]", Children = [new UIText(item.Category)] },
                                            ],
                                        },
                                        new Span { Class = "text-xs text-secondary truncate", Children = [AppBlockHelpers.HighlightText(item.Description, q)] },
                                    ],
                                },
                            ],
                        },
                        control,
                    ],
                });
            }
        }

        var body = new NodeList
        {
            header,
            new Div { Class = "flex flex-col", Children = rows },
            new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-secondary",
                Children =
                [
                    new UIText(_status.Value ?? (filtered.Count.ToString(CultureInfo.InvariantCulture) + " settings shown")),
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText("Changes apply immediately")] },
                ],
            },
            new BlockAnnouncer { Message = _status.Value },
        };

        var root = BlockParts.Shell("arc-block-settings-command", Class, Rest, body, "max-w-2xl w-full");
        root.Ref = _rootRef;
        root.OnKeyDown = HandleKeyDown;
        return root;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        bool primary = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;
        if (primary && (string.Equals(e.Key, ",", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.Comma))
        {
            if (_rootRef.Current is { } rootEl && FindSearchInput(rootEl) is { } input)
            {
                e.PreventDefault();
                e.StopPropagation();
                input.Focus();
            }
        }
    }

    private static Element? FindSearchInput(Element el)
    {
        if (el is InputElement) return el;
        foreach (var child in el.Children)
        {
            var found = FindSearchInput(child);
            if (found is not null) return found;
        }
        return null;
    }
}
