using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One file card inside a <see cref="FolderStack"/>.</summary>
public sealed class FolderStackItem
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Caption { get; set; }
    public Color? AccentColor { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Interactive folder stack: clicking or hovering fans document/photo cards out of a tactile folder pocket
/// on a physical spring, with individual card lift and an inline preview sheet on selection.
/// </summary>
public sealed partial class FolderStack : Component
{
    private static readonly IReadOnlyList<FolderStackItem> s_defaultItems =
    [
        new FolderStackItem { Id = "hero", Title = "Hero Concepts", Caption = "Editorial layout frames · 14.2 MB" },
        new FolderStackItem { Id = "motion", Title = "Motion Curves", Caption = "Spring specs & transitions · 4.8 MB" },
        new FolderStackItem { Id = "color", Title = "Color Study", Caption = "OKLCH light & dark tokens · 8.1 MB" },
        new FolderStackItem { Id = "icons", Title = "Icon Grid", Caption = "24px stroked Lucide set · 3.4 MB" },
        new FolderStackItem { Id = "type", Title = "Type Scale", Caption = "Optical display metrics · 2.6 MB" },
    ];

    private readonly State<bool> _isOpen = new(false);
    private readonly State<int> _hoveredCard = new(-1);
    private readonly State<int> _selectedCard = new(-1);
    private readonly Ref<Element> _surfaceRef = new();

    private double _fanVal;
    private double _fanVel;
    private double _fanTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<FolderStackItem>? Items { get; set; }
    public string Label { get; set; } = "Brand Kit";
    public bool OpenOnHover { get; set; }
    public int MaxVisible { get; set; } = 4;
    public Action<bool>? OnOpenChange { get; set; }
    public Action<FolderStackItem, int>? OnItemInvoked { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        int visibleCount = Math.Clamp(MaxVisible, 1, Math.Min(5, items.Count));
        bool open = _isOpen.Value;
        int hovered = _hoveredCard.Value;
        int selected = _selectedCard.Value;
        var tokens = ArcThemeManager.Tokens;

        const float stageW = 300f;
        const float stageH = 216f;

        var surface = new DrawingSurface(PaintFolderSurface)
        {
            Ref = _surfaceRef,
            Width = stageW,
            Height = stageH,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
        };

        var stageChildren = new NodeList(visibleCount + 2);
        stageChildren.Add(surface);

        // Interactive card hit buttons when fanned open
        if (open)
        {
            for (int i = 0; i < visibleCount; i++)
            {
                int idx = i;
                var item = items[i];
                var (cx, cy, _) = ComputeCardPose(i, visibleCount, 1.0, hovered == i);
                var hit = new UIButton
                {
                    Style = FormattableString.Invariant($"left: {cx - 38f:0.##}px; top: {cy - 44f:0.##}px; width: 76px; height: 88px;"),
                    Disabled = !item.IsEnabled,
                    Class = "absolute rounded-xl bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnPointerEnter = _ =>
                    {
                        _hoveredCard.Value = idx;
                        InvalidateSurface();
                    },
                    OnPointerLeave = _ =>
                    {
                        if (_hoveredCard.Peek() == idx)
                        {
                            _hoveredCard.Value = -1;
                            InvalidateSurface();
                        }
                    },
                    OnClick = _ =>
                    {
                        _selectedCard.Value = idx;
                        InvalidateSurface();
                        OnItemInvoked?.Invoke(item, idx);
                    },
                };
                hit.Attributes["type"] = "button";
                hit.Attributes["aria-label"] = item.Title;
                hit.Attributes["data-slot"] = "arc-folder-stack-card";
                stageChildren.Add(hit);
            }
        }

        // Folder front pocket toggle button
        var pocketBtn = new UIButton
        {
            Style = "left: 72px; top: 108px; width: 156px; height: 92px;",
            Class = "absolute flex flex-col items-center justify-end pb-3 rounded-2xl bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleOpen(),
            Children =
            [
                new UIText(Label) { Class = "text-xs font-semibold text-foreground" },
                new UIText(FormattableString.Invariant($"{items.Count} files")) { Class = "text-[11px] text-muted" },
            ],
        };
        pocketBtn.Attributes["type"] = "button";
        pocketBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        pocketBtn.Attributes["data-slot"] = "arc-folder-stack-trigger";
        stageChildren.Add(pocketBtn);

        var stage = new Div
        {
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = "relative select-none",
            OnPointerEnter = _ =>
            {
                if (OpenOnHover && !_isOpen.Peek()) SetOpen(true);
            },
            OnPointerLeave = _ =>
            {
                if (OpenOnHover && _isOpen.Peek() && _selectedCard.Peek() < 0) SetOpen(false);
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    if (_selectedCard.Peek() >= 0) _selectedCard.Value = -1;
                    else if (_isOpen.Peek()) SetOpen(false);
                }
            },
            Children = stageChildren,
        };

        var rootChildren = new NodeList(2);
        rootChildren.Add(stage);

        if (selected >= 0 && selected < items.Count)
        {
            var item = items[selected];
            Color accent = ArcSpecialParts.SeriesColor(tokens, selected, item.AccentColor);
            var preview = new Div
            {
                Class = "flex w-[300px] items-center justify-between gap-3 rounded-panel border border-border-strong bg-surface-raised p-3 shadow-raised",
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"background-color: {ArcSpecialParts.CssColor(accent)};"),
                        Class = "flex size-9 shrink-0 items-center justify-center rounded-control text-accent-foreground",
                        Children = [ArcSpecialParts.Glyph(ArcIcons.FileImage, "size-4 pointer-events-none")],
                    },
                    new Div
                    {
                        Class = "flex flex-col min-w-0 flex-1",
                        Children =
                        [
                            new UIText(item.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(item.Caption ?? "Preview ready") { Class = "text-[11px] text-muted truncate" },
                        ],
                    },
                    BuildClosePreviewBtn(),
                ],
            };
            preview.Attributes["data-slot"] = "arc-folder-stack-preview";
            rootChildren.Add(preview);
        }

        var root = ArcSpecialParts.Style(
            new Div { Class = "inline-flex flex-col items-center gap-2", Children = rootChildren },
            "arc-folder-stack",
            "relative inline-flex flex-col items-center",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        return root;
    }

    private UIButton BuildClosePreviewBtn()
    {
        var btn = new UIButton
        {
            Class = "flex size-7 shrink-0 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
            OnClick = _ => _selectedCard.Value = -1,
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = "Close preview";
        return btn;
    }

    private void ToggleOpen() => SetOpen(!_isOpen.Peek());

    private void SetOpen(bool open)
    {
        _isOpen.Value = open;
        if (!open)
        {
            _hoveredCard.Value = -1;
            _selectedCard.Value = -1;
        }
        StartSpring(open ? 1.0 : 0.0);
        OnOpenChange?.Invoke(open);
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartSpring(double target)
    {
        _fanTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _fanVal = target;
            _fanVel = 0;
            InvalidateSurface();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _fanVal, ref _fanVel, _fanTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            InvalidateSurface();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintFolderSurface(DrawingSurfacePaintContext ctx)
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        int visibleCount = Math.Clamp(MaxVisible, 1, Math.Min(5, items.Count));
        PaintFolderAndCards(
            ctx.DrawingContext,
            ctx.ContentBox,
            items,
            visibleCount,
            Math.Clamp(_fanVal, 0.0, 1.12),
            _hoveredCard.Peek(),
            _selectedCard.Peek(),
            ArcThemeManager.Tokens);
    }

    private static (float Cx, float Cy, float AngleRad) ComputeCardPose(int idx, int count, double fan, bool hovered)
    {
        float t = count <= 1 ? 0f : (idx / (float)(count - 1)) * 2f - 1f;
        float spreadX = t * 88f * (float)fan;
        float liftY = (54f + (1f - MathF.Abs(t)) * 18f) * (float)fan + (hovered ? 12f : 0f);
        float angle = t * (0.28f * (float)fan + 0.05f);
        return (150f + spreadX, 134f - liftY, angle);
    }

    private static void PaintFolderAndCards(
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<FolderStackItem> items,
        int visibleCount,
        double fan,
        int hovered,
        int selected,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;

        // Back folder plate with top-left tab
        var backTab = new Rect(78f, 94f, 62f, 22f);
        var backBody = new Rect(72f, 106f, 156f, 94f);
        Color backFill = ArcSpecialParts.LerpColor(tokens.SurfaceMuted, tokens.Accent, 0.14f);
        dc.FillRoundRect(new RoundRect(backTab, 8f), backFill);
        dc.FillRoundRect(new RoundRect(backBody, 16f), backFill);
        dc.StrokeRoundRect(new RoundRect(backBody.Inflate(-0.5f), 16f), tokens.BorderStrong, new Stroke(1f));

        // Fanned file cards
        for (int i = 0; i < visibleCount; i++)
        {
            var (cx, cy, ang) = ComputeCardPose(i, visibleCount, fan, hovered == i);
            Color c1 = ArcSpecialParts.SeriesColor(tokens, i, items[i].AccentColor);
            Color c2 = ArcSpecialParts.SeriesColor(tokens, i + 2);
            bool isHighlighted = hovered == i || selected == i;

            dc.Save();
            dc.Transform(Matrix3x2.CreateRotation(ang, new Vector2(cx, cy)));
            var cardRect = new Rect(cx - 38f, cy - 44f, 76f, 88f);
            dc.FillRoundRect(new RoundRect(cardRect.Offset(0f, 3f), 10f), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.12f));
            var grad = new LinearGradientBrush(
                cardRect.TopLeft,
                cardRect.BottomRight,
                [new GradientStop(0f, c1), new GradientStop(1f, c2)]);
            dc.FillRoundRect(new RoundRect(cardRect, 10f), new Paint(grad));
            ArcSpecialParts.DrawCircle(dc, cx - 10f, cy - 10f, 15f, ArcSpecialParts.WithAlpha(tokens.Background, 0.25f));
            dc.FillRect(new Rect(cardRect.X + 10f, cardRect.Bottom - 20f, 44f, 4f), ArcSpecialParts.WithAlpha(tokens.Background, 0.6f));
            dc.FillRect(new Rect(cardRect.X + 10f, cardRect.Bottom - 12f, 28f, 3f), ArcSpecialParts.WithAlpha(tokens.Background, 0.35f));
            dc.StrokeRoundRect(
                new RoundRect(cardRect.Inflate(-0.5f), 10f),
                isHighlighted ? tokens.Accent : ArcSpecialParts.WithAlpha(tokens.Background, 0.65f),
                new Stroke(isHighlighted ? 2f : 1f));
            dc.Restore();
        }

        // Front translucent folder pocket
        float pocketY = 126f + (float)(fan * 6.0);
        var pocket = new Rect(70f, pocketY, 160f, 76f);
        var pocketGrad = new LinearGradientBrush(
            pocket.TopLeft,
            pocket.BottomLeft,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.94f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Surface, 0.98f)),
            ]);
        dc.FillRoundRect(new RoundRect(pocket, 16f), new Paint(pocketGrad));
        dc.StrokeRoundRect(new RoundRect(pocket.Inflate(-0.5f), 16f), tokens.BorderStrong, new Stroke(1.2f));
    }
}
