using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class OrbitMenuDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "OrbitMenu",
            new SpecialDemoItem(
                "OrbitMenu",
                "Quick actions arrayed on an arc around a round trigger: press-drag-release in an angular sector or tap to keep open, with staggered swirling launch, magnetic pull, an arc-gliding selection lens, morphing trigger glyph, and frosted-glass label pill.",
                static () => new OrbitMenuShowcase()));
    }
}

/// <summary>
/// Official ArcGallery OrbitMenu showcase recreating <c>Demos/Navigation/OrbitMenu/Preview.axaml</c>,
/// <c>Preview.axaml.cs</c>, and <c>Placement.axaml</c> 1:1 plus a full-ring (360°) tab.
/// </summary>
internal sealed partial class OrbitMenuShowcase : Component
{
    private const int BaseLikes = 212;

    private static readonly IReadOnlyList<OrbitMenuAction> s_photoActions =
    [
        new OrbitMenuAction { Id = "like", Label = "Like", DoneText = "Liked", Glyph = ArcIcons.Heart },
        new OrbitMenuAction { Id = "album", Label = "Add to album", DoneText = "Added to Weekend hikes", Glyph = ArcIcons.Folder },
        new OrbitMenuAction { Id = "send", Label = "Send to Theo", DoneText = "Sent", Glyph = ArcIcons.Send },
        new OrbitMenuAction { Id = "save", Label = "Download", DoneText = "Saved", Glyph = ArcIcons.Download },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private static readonly IReadOnlyList<OrbitMenuAction> s_noteActions =
    [
        new OrbitMenuAction { Id = "pin", Label = "Pin", DoneText = "Pinned", Glyph = ArcIcons.Pin },
        new OrbitMenuAction { Id = "duplicate", Label = "Duplicate", DoneText = "Duplicated", Glyph = ArcIcons.Copy },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private static readonly IReadOnlyList<OrbitMenuAction> s_createActions =
    [
        new OrbitMenuAction { Id = "photo", Label = "Photo", DoneText = "Camera ready", Glyph = ArcIcons.Camera },
        new OrbitMenuAction { Id = "voice", Label = "Voice note", DoneText = "Recording", Glyph = ArcIcons.Mic },
        new OrbitMenuAction { Id = "note", Label = "Text note", DoneText = "New note", Glyph = ArcIcons.PenLine },
    ];

    private static readonly IReadOnlyList<OrbitMenuAction> s_fullRingActions =
    [
        new OrbitMenuAction { Id = "like", Label = "Favorite", DoneText = "Favorited", Glyph = ArcIcons.Heart },
        new OrbitMenuAction { Id = "share", Label = "Share", DoneText = "Shared", Glyph = ArcIcons.Share2 },
        new OrbitMenuAction { Id = "copy", Label = "Copy link", DoneText = "Copied", Glyph = ArcIcons.Copy },
        new OrbitMenuAction { Id = "pin", Label = "Pin", DoneText = "Pinned", Glyph = ArcIcons.Pin },
        new OrbitMenuAction { Id = "edit", Label = "Edit", DoneText = "Editing", Glyph = ArcIcons.PenLine },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private readonly State<string> _demoTab = new("preview");
    private readonly State<bool> _menuOpen = new(false);
    private readonly State<bool> _liked = new(false);
    private readonly State<bool> _inAlbum = new(false);
    private readonly State<bool> _sent = new(false);
    private readonly State<bool> _saved = new(false);
    private readonly State<bool> _deleted = new(false);
    private readonly State<string> _fullRingStatus = new("Press and drag in any direction around the 360° ring.");

    protected override Node Build()
    {
        string activeTab = _demoTab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildDemoTab("preview", "Preview", activeTab == "preview"),
                BuildDemoTab("placement", "Placement", activeTab == "placement"),
                BuildDemoTab("full-ring", "Full ring", activeTab == "full-ring"),
            ],
        };
        tabs.Attributes["data-slot"] = "orbit-menu-demo-tabs";

        Node stage = activeTab switch
        {
            "placement" => BuildPlacementDemo(),
            "full-ring" => BuildFullRingDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildDemoTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _demoTab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"orbit-menu-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of official ArcGallery <c>Demos/Navigation/OrbitMenu/Preview.axaml</c> and <c>Preview.axaml.cs</c>.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        bool open = _menuOpen.Value;
        bool liked = _liked.Value;
        bool inAlbum = _inAlbum.Value;
        bool sent = _sent.Value;
        bool saved = _saved.Value;
        bool deleted = _deleted.Value;
        bool hasAnyChange = liked || inAlbum || sent || saved || deleted;

        Node cardContent = deleted
            ? BuildDeletedPlaceholder()
            : BuildPhotoCard(liked, inAlbum, sent, saved);

        var cardHost = new Div
        {
            Class = "transition-all duration-200",
            Style = open
                ? "opacity: 0.55; transform: scale(0.97);"
                : "opacity: 1; transform: scale(1);",
            Children = [cardContent],
        };
        cardHost.Attributes["data-slot"] = "orbit-menu-demo-card-host";

        var menu = new OrbitMenu
        {
            Label = "Photo actions",
            Actions = s_photoActions,
            IsDisabled = deleted,
            OnOpenChange = next => _menuOpen.Value = next,
            OnActionInvoked = (action, _) =>
            {
                switch (action.Id)
                {
                    case "like": _liked.Value = true; break;
                    case "album": _inAlbum.Value = true; break;
                    case "send": _sent.Value = true; break;
                    case "save": _saved.Value = true; break;
                    case "delete": _deleted.Value = true; break;
                }
            },
        };

        var stage = new Div
        {
            Class = "flex w-full flex-col items-center rounded-surface border border-border bg-surface-muted",
            Style = "height: 440px; max-width: 640px; padding: 24px 16px 0 16px; gap: 22px; overflow: visible;",
            Children = [cardHost, menu],
        };

        var resetIcon = new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-3.5 shrink-0 pointer-events-none" };
        resetIcon.Attributes["aria-hidden"] = "true";

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Disabled = !hasAnyChange,
            OnClick = _ => ResetPhoto(),
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center gap-1.5",
                    Children = [resetIcon, new UIText("Start over")],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3.5",
            Style = "max-width: 640px;",
            Children =
            [
                stage,
                new Div { Class = "flex items-center", Children = [resetBtn] },
            ],
        };
    }

    private Node BuildPhotoCard(bool liked, bool inAlbum, bool sent, bool saved)
    {
        var chips = new NodeList(4);
        if (liked) chips.Add(BuildChip(ArcIcons.Heart, $"Liked by you and {BaseLikes}"));
        if (inAlbum) chips.Add(BuildChip(ArcIcons.Folder, "Weekend hikes"));
        if (sent) chips.Add(BuildChip(null, "Theo Marsh"));
        if (saved) chips.Add(BuildChip(ArcIcons.Download, "Saved"));

        var photoSurface = new DrawingSurface(PaintPineValleyScene)
        {
            Width = 360f,
            Height = 200f,
            Class = "block w-full",
            Style = "width: 360px; height: 200px;",
        };

        var avatar = new DrawingSurface(PaintWarmAvatar)
        {
            Width = 28f,
            Height = 28f,
            Class = "block shrink-0",
            Style = "width: 28px; height: 28px;",
        };

        var authorRow = new Div
        {
            Class = "flex items-center",
            Style = "gap: 10px;",
            Children =
            [
                avatar,
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 1px;",
                    Children =
                    [
                        new UIText("Fire lookout above Alder Lake")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size: 16px; line-height: 1.25;",
                        },
                        new UIText("Mira Okafor, Cedar Range")
                        {
                            Class = "text-xs text-secondary",
                        },
                    ],
                },
            ],
        };

        Node footer = chips.Count > 0
            ? new Div
            {
                Class = "flex flex-wrap items-center",
                Style = "gap: 8px;",
                Children = chips,
            }
            : new UIText("Shot at first light · nothing done with it yet")
            {
                Class = "text-xs text-muted",
            };

        return new Div
        {
            Class = "flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-raised",
            Style = "width: 360px;",
            Children =
            [
                photoSurface,
                new Div
                {
                    Class = "flex flex-col",
                    Style = "padding: 14px 16px 16px 16px; gap: 12px;",
                    Children = [authorRow, footer],
                },
            ],
        };
    }

    private Node BuildDeletedPlaceholder()
    {
        var restoreIcon = new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-3.5 shrink-0 pointer-events-none" };
        restoreIcon.Attributes["aria-hidden"] = "true";

        return new Div
        {
            Class = "flex flex-col items-center justify-center text-center",
            Style = "width: 360px; height: 200px; border-radius: 26px; border: 1px dashed var(--arc-border-strong); padding: 0 24px; gap: 8px;",
            Children =
            [
                new UIText("Photo deleted")
                {
                    Class = "font-medium text-foreground",
                    Style = "font-size: 16px;",
                },
                new UIText("Fire lookout above Alder Lake waits in Trash for 30 days.")
                {
                    Class = "text-sm text-secondary",
                },
                new Div
                {
                    Style = "margin-top: 6px;",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => ResetPhoto(),
                            Children =
                            [
                                new Div
                                {
                                    Class = "inline-flex items-center gap-1.5",
                                    Children = [restoreIcon, new UIText("Restore photo")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildChip(SvgDocument? glyph, string text)
    {
        Node leading;
        if (glyph is not null)
        {
            var svg = new AwAUI.UI.Svg(glyph)
            {
                Class = "shrink-0 text-secondary pointer-events-none",
                Style = "width: 13px; height: 13px;",
            };
            svg.Attributes["aria-hidden"] = "true";
            leading = svg;
        }
        else
        {
            leading = new DrawingSurface(PaintCoolAvatar)
            {
                Width = 14f,
                Height = 14f,
                Class = "block shrink-0",
                Style = "width: 14px; height: 14px;",
            };
        }

        return new Div
        {
            Class = "inline-flex items-center rounded-pill border border-border-subtle bg-surface-muted text-xs font-medium text-secondary",
            Style = "height: 26px; padding: 0 10px; gap: 5px;",
            Children = [leading, new UIText(text)],
        };
    }

    private void ResetPhoto()
    {
        _liked.Value = false;
        _inAlbum.Value = false;
        _sent.Value = false;
        _saved.Value = false;
        _deleted.Value = false;
    }

    /// <summary>
    /// Faithful 1:1 recreation of official ArcGallery <c>Demos/Navigation/OrbitMenu/Placement.axaml</c>.
    /// </summary>
    private static Node BuildPlacementDemo()
    {
        var leftCard = new Div
        {
            Class = "relative flex items-center rounded-panel bg-surface-muted",
            Style = "width: 300px; height: 240px; padding-left: 32px; overflow: visible;",
            Children =
            [
                new OrbitMenu
                {
                    Label = "Note actions",
                    DirectionDegrees = 0.0,
                    SpreadDegrees = 120.0,
                    Radius = 88f,
                    Actions = s_noteActions,
                },
            ],
        };

        var rightCard = new Div
        {
            Class = "relative flex items-end justify-end rounded-panel bg-surface-muted",
            Style = "width: 300px; height: 240px; padding-right: 28px; padding-bottom: 28px; overflow: visible;",
            Children =
            [
                new OrbitMenu
                {
                    Label = "Create",
                    DirectionDegrees = -135.0,
                    SpreadDegrees = 90.0,
                    Radius = 96f,
                    Actions = s_createActions,
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 16px; max-width: 640px;",
            Children = [leftCard, rightCard],
        };
    }

    private Node BuildFullRingDemo()
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center rounded-surface border border-border bg-surface-muted",
            Style = "height: 360px; max-width: 640px; overflow: visible;",
            Children =
            [
                new UIText(_fullRingStatus.Value)
                {
                    Class = "absolute left-4 top-4 text-xs font-medium text-secondary",
                },
                new OrbitMenu
                {
                    Label = "Command ring",
                    DirectionDegrees = -90.0,
                    SpreadDegrees = 360.0,
                    Radius = 104f,
                    DefaultOpen = true,
                    CloseOnOutsideClick = false,
                    Actions = s_fullRingActions,
                    OnActionInvoked = (a, _) => _fullRingStatus.Value = $"Invoked: {a.Label} ({a.DoneText ?? a.Label})",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 port of <c>PhotosDemoArt.Scene(2, ...)</c> ("Pine valley"):
    /// sky gradient (#BFE0E4 → #EEF6EC), white sun with soft halo, three pine-green mountain ridges,
    /// forest floor, and 16 deterministic pine trees.
    /// </summary>
    internal static void PaintPineValleyScene(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w < 2f || h < 2f)
        {
            return;
        }

        const int seed = 2;
        Color skyTop = Color.FromRgb(0xBF, 0xE0, 0xE4);
        Color skyBottom = Color.FromRgb(0xEE, 0xF6, 0xEC);
        Color sun = Color.White;
        Color farRidge = Color.FromRgb(0x9C, 0xC3, 0xB6);
        Color midRidge = Color.FromRgb(0x5E, 0x94, 0x81);
        Color nearRidge = Color.FromRgb(0x2F, 0x61, 0x52);
        Color ground = Color.FromRgb(0x1F, 0x42, 0x37);

        float horizon = h * 0.62f;
        // Paint smooth vertical sky gradient via solid strips (consistent across both GPU and ARM64 software rasterizer).
        const int skyBands = 32;
        float skyH = horizon + 2f;
        for (int b = 0; b < skyBands; b++)
        {
            float t = b / (float)(skyBands - 1);
            Color bandColor = LerpColor(skyTop, skyBottom, t);
            float y0 = skyH * b / skyBands;
            float y1 = skyH * (b + 1) / skyBands + 0.6f;
            dc.FillRect(new Rect(0f, y0, w, y1 - y0), bandColor);
        }

        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point((float)(w * (0.28 + Noise(seed, 7) * 0.44)), h * 0.32f);
        dc.FillCircle(sunCenter, sunRadius * 1.9f, new Color(sun.R, sun.G, sun.B, 0.28f));
        dc.FillCircle(sunCenter, sunRadius, sun);

        PaintRidge(dc, w, horizon, h * 0.26f, farRidge, seed, 0, 9);
        PaintRidge(dc, w, horizon + h * 0.04f, h * 0.20f, midRidge, seed, 1, 7);
        PaintRidge(dc, w, horizon + h * 0.12f, h * 0.16f, nearRidge, seed, 2, 5);
        dc.FillRect(new Rect(0f, horizon + h * 0.24f, w, h), ground);

        // 16 deterministic pine trees along the valley floor
        for (int i = 0; i < 16; i++)
        {
            float tx = (float)(Noise(seed, i + 40) * w);
            float baseY = (float)(horizon + h * (0.20 + Noise(seed, i + 80) * 0.18));
            float tall = (float)(h * (0.08 + Noise(seed, i + 120) * 0.10));
            var pb = new PathBuilder();
            pb.MoveTo(tx, baseY - tall);
            pb.LineTo(tx + tall * 0.32f, baseY);
            pb.LineTo(tx - tall * 0.32f, baseY);
            pb.Close();
            dc.FillPath(pb.ToPath(), ground);
        }
    }

    private static void PaintRidge(DrawingContext dc, float w, float baseY, float amplitude, Color color, int seed, int layer, int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float x = w * i / peaks;
            float y = (float)(baseY - amplitude * (0.25 + Noise(seed * 7 + layer, i) * 0.75) * (i % 2 == 0 ? 1.0 : 0.55));
            pb.LineTo(x, y);
        }
        pb.LineTo(w, baseY + amplitude * 3f);
        pb.LineTo(0f, baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static void PaintWarmAvatar(DrawingSurfacePaintContext ctx)
        => PaintGradientDisc(ctx, Color.FromRgb(0xF6, 0xB2, 0x6B), Color.FromRgb(0xE0, 0x56, 0x7A));

    private static void PaintCoolAvatar(DrawingSurfacePaintContext ctx)
        => PaintGradientDisc(ctx, Color.FromRgb(0x7F, 0xD6, 0xB4), Color.FromRgb(0x4C, 0x8D, 0xF0));

    private static void PaintGradientDisc(DrawingSurfacePaintContext ctx, Color start, Color end)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 1f) return;
        float r = size * 0.5f;
        var rr = new RoundRect(new Rect(0f, 0f, size, size), r);
        dc.Save();
        dc.ClipRoundRect(rr);
        const int strips = 16;
        for (int i = 0; i < strips; i++)
        {
            float t = i / (float)(strips - 1);
            float y0 = size * i / strips;
            float y1 = size * (i + 1) / strips + 0.6f;
            dc.FillRect(new Rect(0f, y0, size, y1 - y0), LerpColor(start, end, t));
        }
        dc.Restore();
    }

    private static Color LerpColor(Color a, Color b, float t) =>
        new(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }
}
