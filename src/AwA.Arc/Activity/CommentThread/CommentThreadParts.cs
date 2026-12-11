using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="DrawingSurface"/> vertical thread connector rail (<c>data-slot="arc-comment-rail"</c>).
/// Hovering highlights the rail via imperative <see cref="DrawingSurfaceElement.InvalidatePaint"/> with
/// ZERO DOM rebuilds; clicking collapses or expands the sub-thread.
/// </summary>
internal sealed partial class CommentThreadRail : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private bool _hovered;
    private int _buildCount;

    public Color RailColor { get; set; }
    public Color HoverColor { get; set; }
    public string AriaLabel { get; set; } = "Collapse replies";
    public Action? OnToggle { get; set; }

    internal int BuildCount => _buildCount;
    internal bool IsHovered => _hovered;

    protected override void OnUnmount()
    {
        _hovered = false;
    }

    protected override Node Build()
    {
        _buildCount++;
        _paintDelegate ??= PaintRail;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Class = "w-full h-full pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Class = "relative w-4 self-stretch shrink-0 flex items-stretch justify-center bg-transparent border-0 p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-sm",
            OnClick = _ => OnToggle?.Invoke(),
            OnPointerEnter = _ => SetHovered(true),
            OnPointerLeave = _ => SetHovered(false),
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-comment-rail";
        btn.Attributes["aria-label"] = AriaLabel;
        btn.Attributes["title"] = AriaLabel;
        return btn;
    }

    private void SetHovered(bool hovered)
    {
        if (_hovered == hovered)
        {
            return;
        }
        _hovered = hovered;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintRail(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 4f)
        {
            return;
        }

        float cx = box.X + box.Width * 0.5f;
        float top = box.Y + 2f;
        float bottom = Math.Max(top + 2f, box.Y + box.Height - 12f);
        float width = _hovered ? 2.25f : 1.5f;
        Color stroke = _hovered ? HoverColor : RailColor;

        var rect = new Rect(cx - width * 0.5f, top, width, bottom - top);
        ctx.DrawingContext.FillRoundRect(new RoundRect(rect, width * 0.5f), stroke);
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> 24px circular check badge for the resolved thread chip.
/// </summary>
internal sealed partial class CommentThreadResolvedBadge : Component
{
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    public Color BackgroundColor { get; set; }
    public Color CheckColor { get; set; }

    protected override Node Build()
    {
        _paintDelegate ??= PaintBadge;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Class = "size-6 shrink-0",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-slot"] = "arc-comment-resolved-icon";
        return surface;
    }

    private void PaintBadge(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        float r = Math.Min(box.Width, box.Height) * 0.5f;
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        ctx.DrawingContext.FillCircle(new Point(cx, cy), r, BackgroundColor);

        var stroke = new Stroke(1.85f, StrokeCap.Round, StrokeJoin.Round);
        float s = r / 12f;
        var p1 = new Point(cx - 4.2f * s, cy + 0.3f * s);
        var p2 = new Point(cx - 1.1f * s, cy + 3.4f * s);
        var p3 = new Point(cx + 4.6f * s, cy - 3.0f * s);
        ctx.DrawingContext.DrawLine(p1, p2, CheckColor, stroke);
        ctx.DrawingContext.DrawLine(p2, p3, CheckColor, stroke);
    }
}

/// <summary>Shared rendering helpers for deterministic OKLCH avatars, avatar stacks, and mention-highlighted bodies.</summary>
internal static class CommentThreadVisuals
{
    internal static Node RenderAvatar(CommentAuthor author, double diameter, bool isDark, string? extraClass = null)
    {
        bool hasImage = !string.IsNullOrWhiteSpace(author.Avatar);
        string sizeStyle = FormattableString.Invariant($"width:{diameter:0}px;height:{diameter:0}px;");
        int fontSize = diameter <= 18 ? 9 : diameter <= 22 ? 10 : 11;

        var avatar = new Div
        {
            Class = ArcParts.Cn(
                "relative inline-flex items-center justify-center rounded-pill font-semibold shrink-0 select-none overflow-hidden",
                extraClass),
            Role = Role.Image,
        };
        avatar.Attributes["aria-label"] = author.Name;
        avatar.Attributes["data-slot"] = "arc-comment-avatar";

        if (hasImage)
        {
            avatar.Attributes["style"] = sizeStyle;
            avatar.Children =
            [
                new UIImage
                {
                    Source = author.Avatar,
                    Alt = author.Name,
                    Class = "size-full rounded-pill object-cover",
                },
            ];
        }
        else
        {
            var (bg, fg) = CommentThreadTokens.ComputeAvatarColors(author.Name, isDark);
            avatar.Attributes["style"] = FormattableString.Invariant(
                $"{sizeStyle}background-color:{Oklch.ToCssHex(bg)};color:{Oklch.ToCssHex(fg)};font-size:{fontSize}px;");
            avatar.Children =
            [
                new UIText(CommentThreadTree.ExtractInitials(author.Name)) { Class = "leading-none tracking-tight" },
            ];
        }

        return avatar;
    }

    internal static Node RenderAvatarStack(IReadOnlyList<CommentAuthor> people, double diameter, bool isDark, int maxCount = 4)
    {
        int count = Math.Min(people.Count, maxCount);
        var nodes = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            var av = RenderAvatar(
                people[i],
                diameter,
                isDark,
                i > 0 ? "ring-2 ring-surface -ml-1.5" : "ring-2 ring-surface");
            nodes.Add(av);
        }

        var stack = new Div
        {
            Class = "inline-flex items-center pl-1 shrink-0",
            Children = nodes,
        };
        stack.Attributes["data-slot"] = "arc-comment-avatar-stack";
        return stack;
    }

    internal static Node RenderBody(string body, IReadOnlyList<CommentAuthor> mentionable, CommentThreadPalette palette)
    {
        var segments = CommentThreadTree.SplitMentions(body, mentionable);
        if (segments.Count == 1 && !segments[0].IsMention)
        {
            var plain = new UIText(body)
            {
                Class = "text-sm text-secondary leading-relaxed mt-0.5 break-words",
            };
            plain.Attributes["data-slot"] = "arc-comment-body";
            return plain;
        }

        string mentionStyle = FormattableString.Invariant(
            $"background-color:{Oklch.ToCssHex(palette.MentionBackground)};color:{Oklch.ToCssHex(palette.MentionForeground)};");

        var runs = new NodeList(segments.Count);
        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.IsMention)
            {
                var chip = new Span
                {
                    Class = "inline-flex items-center rounded px-1 py-0 text-sm font-medium",
                    Children = [new UIText(seg.Text)],
                };
                chip.Attributes["style"] = mentionStyle;
                chip.Attributes["data-slot"] = "arc-comment-mention";
                runs.Add(chip);
            }
            else
            {
                runs.Add(new Span { Children = [new UIText(seg.Text)] });
            }
        }

        var container = new Div
        {
            Class = "text-sm text-secondary leading-relaxed mt-0.5 break-words flex flex-wrap items-baseline",
            Children = runs,
        };
        container.Attributes["data-slot"] = "arc-comment-body";
        return container;
    }
}
