using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Presentation mode of <see cref="SheetStack"/>.</summary>
public enum SheetStackMode
{
    Auto,
    Dialog,
    Sheet,
}

/// <summary>One nested modal level inside <see cref="SheetStack"/>.</summary>
public sealed record SheetStackSheet(
    string Id,
    string Title,
    string Subtitle,
    string? NextSheetId = null,
    string? NextActionLabel = null);

/// <summary>
/// Nested modal sheet stack for drill-down flows (Account -> Profile -> Avatar): each pushed level
/// stacks cleanly on top while levels below scale down by 5% per depth and peek along the top edge.
/// </summary>
public sealed partial class SheetStack : Component
{
    private static readonly IReadOnlyList<SheetStackSheet> s_defaultSheets =
    [
        new("account", "Account settings", "Mira Rautio · Field researcher · Atlas crew", "profile", "Edit profile"),
        new("profile", "Edit profile", "Update display name, team role, and workspace bio", "avatar", "Choose avatar"),
        new("avatar", "Pick avatar", "Select a monogram color or geometric emblem for your profile"),
    ];

    private static readonly (string Id, string Label, string Initials, int ColorIdx)[] s_avatars =
    [
        ("ridge", "Ridge", "MR", 0),
        ("pine", "Pine", "MR", 1),
        ("amber", "Amber", "MR", 2),
        ("cobalt", "Cobalt", "MR", 3),
    ];

    private readonly State<string[]> _stack = new(["account"]);
    private readonly State<string> _selectedAvatar = new("ridge");
    private readonly State<bool> _spellCheck = new(true);

    public IReadOnlyList<SheetStackSheet>? Sheets { get; set; }
    public SheetStackMode Mode { get; set; } = SheetStackMode.Auto;
    public Action<IReadOnlyList<string>>? OnStackChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public void Push(string id)
    {
        var cur = _stack.Peek();
        for (int i = 0; i < cur.Length; i++)
        {
            if (string.Equals(cur[i], id, StringComparison.Ordinal)) return;
        }
        var next = new string[cur.Length + 1];
        Array.Copy(cur, next, cur.Length);
        next[^1] = id;
        _stack.Value = next;
        OnStackChanged?.Invoke(next);
    }

    public void Pop()
    {
        var cur = _stack.Peek();
        if (cur.Length == 0) return;
        var next = new string[cur.Length - 1];
        Array.Copy(cur, next, cur.Length - 1);
        _stack.Value = next;
        OnStackChanged?.Invoke(next);
    }

    public void Clear()
    {
        _stack.Value = [];
        OnStackChanged?.Invoke(Array.Empty<string>());
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var sheets = Sheets is { Count: > 0 } ? Sheets : s_defaultSheets;
        var stack = _stack.Value;
        string avatarId = _selectedAvatar.Value;
        bool spellCheck = _spellCheck.Value;

        var sheetMap = new Dictionary<string, SheetStackSheet>(StringComparer.Ordinal);
        for (int i = 0; i < sheets.Count; i++) sheetMap[sheets[i].Id] = sheets[i];

        var openRootBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control bg-accent px-3.5 py-2 text-xs font-semibold text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => Push(sheets[0].Id),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Layers, "size-3.5"), new UIText("Open " + sheets[0].Title)],
        };
        openRootBtn.Attributes["type"] = "button";
        openRootBtn.Attributes["data-slot"] = "arc-sheet-stack-open";

        if (stack.Length == 0)
        {
            return ArcSpecialParts.Style(
                new Div
                {
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center justify-center gap-3 py-10 text-center",
                            Children =
                            [
                                new UIText("Sheet stack closed") { Class = "text-sm font-semibold text-foreground" },
                                new UIText("Push nested levels to preview depth scaling and top-edge stacking.") { Class = "text-xs text-muted" },
                                openRootBtn,
                            ],
                        },
                    ],
                },
                "arc-sheet-stack",
                "relative flex w-full max-w-lg flex-col rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
                Class,
                Rest);
        }

        var layerNodes = new NodeList(stack.Length);
        for (int i = 0; i < stack.Length; i++)
        {
            string id = stack[i];
            if (!sheetMap.TryGetValue(id, out var sheet)) continue;
            int depthFromTop = stack.Length - 1 - i;
            bool isTop = depthFromTop == 0;
            double scale = Math.Pow(0.95, depthFromTop);
            double offsetY = i * 14.0;
            double opacity = Math.Max(0.55, 1.0 - depthFromTop * 0.16);

            var bodyNodes = new NodeList(3)
            {
                new UIText(sheet.Subtitle) { Class = "text-xs text-secondary" },
            };

            if (string.Equals(sheet.Id, "account", StringComparison.Ordinal))
            {
                var toggleBtn = new UIButton
                {
                    Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs cursor-pointer hover:bg-surface-muted",
                    OnClick = _ => _spellCheck.Value = !spellCheck,
                    Children =
                    [
                        new UIText("Spell check in notes") { Class = "font-medium text-foreground" },
                        new Span(spellCheck ? "On" : "Off")
                        {
                            Class = ArcSpecialParts.Cn("rounded-pill px-2 py-0.5 text-[10px] font-semibold", spellCheck ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted"),
                        },
                    ],
                };
                toggleBtn.Attributes["type"] = "button";
                bodyNodes.Add(toggleBtn);
            }
            else if (string.Equals(sheet.Id, "avatar", StringComparison.Ordinal))
            {
                var avGrid = new NodeList(s_avatars.Length);
                for (int a = 0; a < s_avatars.Length; a++)
                {
                    var av = s_avatars[a];
                    bool sel = string.Equals(av.Id, avatarId, StringComparison.Ordinal);
                    var col = ArcSpecialParts.SeriesColor(tokens, av.ColorIdx);
                    var avBtn = new UIButton
                    {
                        Key = av.Id,
                        Class = ArcSpecialParts.Cn(
                            "flex flex-col items-center gap-1 rounded-control border p-2 text-xs cursor-pointer",
                            sel ? "border-accent bg-accent-subtle/40" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                        OnClick = _ => _selectedAvatar.Value = av.Id,
                        Children =
                        [
                            new Span(av.Initials)
                            {
                                Class = "flex size-9 items-center justify-center rounded-pill text-xs font-bold text-accent-foreground",
                                Style = "background: " + ArcSpecialParts.CssColor(col) + ";",
                            },
                            new UIText(av.Label) { Class = "text-[11px] font-medium" },
                        ],
                    };
                    avBtn.Attributes["type"] = "button";
                    avGrid.Add(avBtn);
                }
                bodyNodes.Add(new Div { Class = "grid grid-cols-4 gap-2", Children = avGrid });
            }

            if (sheet.NextSheetId is not null)
            {
                string nextId = sheet.NextSheetId;
                var nextBtn = new UIButton
                {
                    Class = "inline-flex items-center justify-between rounded-control bg-accent px-3 py-2 text-xs font-semibold text-accent-foreground hover:opacity-90 cursor-pointer",
                    OnClick = _ => Push(nextId),
                    Children =
                    [
                        new UIText(sheet.NextActionLabel ?? "Continue"),
                        ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5"),
                    ],
                };
                nextBtn.Attributes["type"] = "button";
                nextBtn.Attributes["data-slot"] = "arc-sheet-stack-push";
                bodyNodes.Add(nextBtn);
            }

            var backBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => Pop(),
                Children =
                [
                    ArcSpecialParts.Glyph(i > 0 ? ArcIcons.ChevronLeft : ArcIcons.X, "size-3"),
                    new UIText(i > 0 ? "Back" : "Close"),
                ],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["data-slot"] = "arc-sheet-stack-pop";

            var card = new Div
            {
                Key = sheet.Id,
                Class = ArcSpecialParts.Cn(
                    "absolute inset-x-0 flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 shadow-floating transition-transform",
                    isTop ? "z-20" : "z-10 pointer-events-none"),
                Style = FormattableString.Invariant(
                    $"top: {offsetY:0.#}px; transform: scale({scale:0.###}); opacity: {opacity:0.##};"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Span(FormattableString.Invariant($"L{i + 1}"))
                                    {
                                        Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-bold text-accent",
                                    },
                                    new UIText(sheet.Title) { Class = "text-sm font-semibold text-foreground" },
                                ],
                            },
                            backBtn,
                        ],
                    },
                    new Div { Class = "flex flex-col gap-2.5", Children = bodyNodes },
                ],
            };
            card.Attributes["data-slot"] = "arc-sheet-stack-sheet";
            layerNodes.Add(card);
        }

        var stage = new Div
        {
            TabIndex = 0,
            Class = "relative w-full outline-none",
            Style = FormattableString.Invariant($"min-height: {195 + stack.Length * 16}px;"),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Pop();
                }
            },
            Children = layerNodes,
        };

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs text-muted",
                        Children =
                        [
                            new UIText(FormattableString.Invariant($"Depth {stack.Length} / {sheets.Count} · {Mode} mode")),
                            new UIButton
                            {
                                Class = "text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                                OnClick = _ => Clear(),
                                Children = [new UIText("Dismiss all")],
                            },
                        ],
                    },
                    stage,
                ],
            },
            "arc-sheet-stack",
            "flex w-full max-w-lg flex-col gap-3 rounded-surface border border-border bg-surface-muted/45 p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }
}
