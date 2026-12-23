using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Cookie preference category shown inside <see cref="CookieConsent"/>.</summary>
public sealed record CookieConsentCategory(
    string Id,
    string Title,
    string Description,
    bool Required = false,
    bool DefaultEnabled = false);

/// <summary>
/// Privacy &amp; cookie consent banner offering Accept all, Reject optional, and an expandable
/// granular preferences panel with per-category toggles.
/// </summary>
public sealed partial class CookieConsent : Component
{
    public static readonly IReadOnlyList<CookieConsentCategory> DefaultCategories =
    [
        new("necessary", "Strictly necessary", "Required for core session security and page navigation.", Required: true, DefaultEnabled: true),
        new("analytics", "Analytics", "Helps us understand usage patterns and improve performance.", Required: false, DefaultEnabled: true),
        new("marketing", "Personalization", "Remembers preferences and tailors product announcements.", Required: false, DefaultEnabled: false),
    ];

    private ControllableState<bool> _open => field ??= new();
    private State<bool> _customizing => field ??= new(false);
    private State<Dictionary<string, bool>> _choices => field ??= new(() => new Dictionary<string, bool>(StringComparer.Ordinal));

    /// <summary>Banner title.</summary>
    public string Title { get; set; } = "We value your privacy";

    /// <summary>Supporting explanation copy.</summary>
    public string Description { get; set; } = "We use essential cookies to keep this app running smoothly and optional cookies to measure reliability.";

    /// <summary>Cookie categories configurable in Customize mode.</summary>
    public IReadOnlyList<CookieConsentCategory> Categories { get; set; } = DefaultCategories;

    /// <summary>Controlled visibility of the consent banner.</summary>
    public bool? Open { get; set; }

    /// <summary>Initial uncontrolled visibility (default true).</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Invoked when visibility changes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Label for the primary accept-all CTA.</summary>
    public string AcceptAllLabel { get; set; } = "Accept all";

    /// <summary>Label for the reject-optional CTA.</summary>
    public string RejectOptionalLabel { get; set; } = "Reject optional";

    /// <summary>Label for the customize preferences toggle.</summary>
    public string CustomizeLabel { get; set; } = "Customize";

    /// <summary>Label for the save custom preferences button.</summary>
    public string SaveLabel { get; set; } = "Save preferences";

    /// <summary>Invoked with the final category-to-enabled map whenever the user saves, accepts all, or rejects optional.</summary>
    public Action<IReadOnlyDictionary<string, bool>>? OnConsentSaved { get; set; }

    /// <summary>Additional Tailwind classes merged onto the consent card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _choices.Peek().Clear();

    protected override Node Build()
    {
        bool open = _open.Sync(Open, DefaultOpen, OpenChanged);
        if (!open) return new Fragment();

        var categories = Categories is { Count: > 0 } ? Categories : DefaultCategories;
        bool customizing = _customizing.Value;
        var overrides = _choices.Value;

        var header = new Div
        {
            Class = "flex items-start gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-panel bg-accent-subtle text-accent",
                    Children = [ArcParts.Glyph(ArcIcons.Cookie, "size-4.5 pointer-events-none")],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-1",
                    Children =
                    [
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(Description) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                },
            ],
        };

        var cardChildren = new NodeList(3) { header };

        if (customizing)
        {
            var catNodes = new NodeList(categories.Count);
            for (int i = 0; i < categories.Count; i++)
            {
                var cat = categories[i];
                bool enabled = cat.Required || (overrides.TryGetValue(cat.Id, out bool custom) ? custom : cat.DefaultEnabled);
                string catId = cat.Id;

                var toggle = new UIButton
                {
                    Role = Role.Switch,
                    Disabled = cat.Required,
                    Class = ArcParts.Cn(
                        "relative inline-flex h-5 w-9 shrink-0 items-center rounded-pill border border-transparent transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        enabled ? "bg-control-on" : "bg-control-track",
                        cat.Required ? "opacity-60 cursor-default" : "cursor-pointer"),
                    OnClick = _ => SetChoice(catId, !enabled),
                    Children =
                    [
                        new Div
                        {
                            Class = "size-4 rounded-pill bg-control-thumb shadow-thumb transition-transform",
                            Style = enabled ? "transform: translateX(16px);" : "transform: translateX(2px);",
                        },
                    ],
                };
                toggle.Attributes["type"] = "button";
                toggle.Attributes["aria-checked"] = enabled ? "true" : "false";
                toggle.Attributes["aria-label"] = cat.Title;
                toggle.Attributes["data-slot"] = "arc-cookie-category-toggle";
                toggle.Attributes["data-category-id"] = cat.Id;

                var titleRow = new NodeList(2)
                {
                    new UIText(cat.Title) { Class = "text-xs font-medium text-foreground" },
                };
                if (cat.Required)
                {
                    titleRow.Add(new Span("Required") { Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-muted" });
                }

                catNodes.Add(new Div
                {
                    Key = cat.Id,
                    Class = "flex items-start justify-between gap-3 rounded-control border border-border-subtle bg-surface-muted/40 px-3 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                            Children =
                            [
                                new Div { Class = "flex items-center gap-1.5", Children = titleRow },
                                new UIText(cat.Description) { Class = "text-[11px] leading-relaxed text-secondary" },
                            ],
                        },
                        toggle,
                    ],
                });
            }

            var panel = new Div
            {
                Class = "mt-3 flex flex-col gap-2",
                Children = catNodes,
            };
            panel.Attributes["data-slot"] = "arc-cookie-preferences";
            cardChildren.Add(panel);
        }

        var customizeBtn = new UIButton(customizing ? "Hide options" : CustomizeLabel)
        {
            Class = "inline-flex h-8 items-center rounded-pill px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => _customizing.Update(v => !v),
        };
        customizeBtn.Attributes["type"] = "button";
        customizeBtn.Attributes["data-slot"] = "arc-cookie-customize";

        var rejectBtn = new UIButton(RejectOptionalLabel)
        {
            Class = "inline-flex h-8 items-center rounded-pill border border-border bg-surface px-3.5 text-xs font-medium text-foreground hover:bg-surface-muted arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SaveAll(categories, acceptOptional: false),
        };
        rejectBtn.Attributes["type"] = "button";
        rejectBtn.Attributes["data-slot"] = "arc-cookie-reject";

        var primaryBtn = new UIButton(customizing ? SaveLabel : AcceptAllLabel)
        {
            Class = "inline-flex h-8 items-center rounded-pill bg-accent px-4 text-xs font-medium text-accent-foreground hover:bg-accent-strong arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                if (customizing) SaveCurrent(categories, overrides);
                else SaveAll(categories, acceptOptional: true);
            },
        };
        primaryBtn.Attributes["type"] = "button";
        primaryBtn.Attributes["data-slot"] = customizing ? "arc-cookie-save" : "arc-cookie-accept";

        cardChildren.Add(new Div
        {
            Class = "mt-4 flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                customizeBtn,
                new Div { Class = "flex items-center gap-2", Children = [rejectBtn, primaryBtn] },
            ],
        });

        var root = new Div
        {
            Role = Role.Dialog,
            AriaLabel = Title,
            Children = cardChildren,
        };
        root.Attributes["data-customizing"] = customizing ? "true" : "false";

        return ArcParts.Style(
            root,
            "arc-cookie-consent",
            "flex w-full max-w-[520px] flex-col rounded-surface border border-border bg-surface-raised p-4 shadow-floating",
            Class,
            Rest);
    }

    private void SetChoice(string id, bool enabled)
    {
        var next = new Dictionary<string, bool>(_choices.Peek(), StringComparer.Ordinal)
        {
            [id] = enabled,
        };
        _choices.Value = next;
    }

    private void SaveAll(IReadOnlyList<CookieConsentCategory> categories, bool acceptOptional)
    {
        var map = new Dictionary<string, bool>(StringComparer.Ordinal);
        for (int i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            map[c.Id] = c.Required || acceptOptional;
        }
        _choices.Value = map;
        OnConsentSaved?.Invoke(map);
        _open.Set(false);
    }

    private void SaveCurrent(IReadOnlyList<CookieConsentCategory> categories, Dictionary<string, bool> overrides)
    {
        var map = new Dictionary<string, bool>(StringComparer.Ordinal);
        for (int i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            map[c.Id] = c.Required || (overrides.TryGetValue(c.Id, out bool custom) ? custom : c.DefaultEnabled);
        }
        OnConsentSaved?.Invoke(map);
        _open.Set(false);
    }
}
