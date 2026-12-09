using System;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Default activity feed row for <see cref="StretchRefresh"/> (1:1 port of official StretchRefreshActivityRow):
/// a [32, 1fr, 8] layout with 12 px column gaps, 32 px seeded OKLCH avatar or 20 px status glyph,
/// sentence with Actor and Target in Medium Foreground weight, optional quote and 4:3 seeded landscape photo,
/// tabular-nums meta line, and an 8 px Accent unread dot 7.2 px down.
/// </summary>
public sealed partial class StretchRefreshActivityRow : Component
{
    public StretchRefreshActivity? Activity { get; set; }

    public string UnreadLabel { get; set; } = "New.";

    public ArcMotionLevel? MotionLevelOverride { get; set; }

    public string? Class { get; set; }

    protected override Node Build()
    {
        var a = Activity;
        if (a is null)
        {
            return new Div { Class = Class ?? "" };
        }

        // Leading 32×32 slot: seeded OKLCH avatar for Person, or 20px vector glyph for Success/Danger/Neutral
        Node leadSurface = a.Tone == StretchRefreshActivityTone.Person
            ? new DrawingSurface(ctx => StretchRefreshPainter.DrawAvatar(ctx.DrawingContext, ctx.ContentBox, a.AvatarSeed))
            {
                Width = 32f,
                Height = 32f,
                Style = "width: 32px; height: 32px; flex-shrink: 0;",
                Class = "block",
            }
            : new DrawingSurface(ctx => StretchRefreshPainter.DrawToneGlyph(ctx.DrawingContext, ctx.ContentBox, a.Tone, ArcThemeManager.PeekTokens()))
            {
                Width = 32f,
                Height = 32f,
                Style = "width: 32px; height: 32px; flex-shrink: 0;",
                Class = "block",
            };

        var leadWrap = new Div
        {
            Class = "shrink-0",
            Style = "width: 32px; height: 32px; align-self: flex-start;",
            Children = [leadSurface],
        };

        // Sentence: Actor (Medium Foreground) + Action (TextSecondary) + Target (Medium Foreground) flowing inline
        var sentenceInlines = new NodeList(3)
        {
            new Span(a.Actor)
            {
                Class = "font-medium text-foreground",
            },
            new Span(string.IsNullOrEmpty(a.Target) ? " " + a.Action : " " + a.Action + " ")
            {
                Class = "text-secondary",
            },
        };
        if (!string.IsNullOrEmpty(a.Target))
        {
            sentenceInlines.Add(new Span(a.Target)
            {
                Class = "font-medium text-foreground",
            });
        }

        var bodyItems = new NodeList(4)
        {
            new UIText
            {
                Class = "text-sm text-secondary",
                Style = "font-size: 14px; line-height: 19.6px; overflow-wrap: break-word;",
                Children = sentenceInlines,
            },
        };

        if (!string.IsNullOrEmpty(a.Quote))
        {
            bodyItems.Add(new UIText(FormattableString.Invariant($"“{a.Quote}”"))
            {
                Class = "text-sm text-secondary",
                Style = "font-size: 14px; line-height: 19.6px; overflow-wrap: break-word;",
            });
        }

        if (a.PhotoSeed is { } photoSeed)
        {
            bodyItems.Add(new DrawingSurface(ctx =>
            {
                var tokens = ArcThemeManager.PeekTokens();
                StretchRefreshPainter.DrawPhoto(ctx.DrawingContext, ctx.ContentBox, photoSeed, tokens.Foreground, corner: 12f);
            })
            {
                Width = 240f,
                Height = 180f,
                Style = "width: 100%; max-width: 240px; aspect-ratio: 4 / 3; margin: 6px 0 2px 0; display: block;",
                Class = "block",
            });
        }

        if (!string.IsNullOrEmpty(a.Meta))
        {
            bodyItems.Add(new UIText(a.Meta)
            {
                Class = "text-xs text-muted",
                Style = "font-size: 12px; line-height: 16.8px; font-variant-numeric: tabular-nums;",
            });
        }

        var bodyColumn = new Div
        {
            Class = "flex flex-col flex-1 min-w-0",
            Style = "gap: 2px;",
            Children = bodyItems,
        };

        // Unread 8 px accent dot 7.2 px down; fades (240 ms) and scales (0.4 <-> 1) when read
        var level = MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
        string dotTransition = level switch
        {
            ArcMotionLevel.Full => "transition: opacity 240ms cubic-bezier(0.22, 1, 0.36, 1), transform 580ms cubic-bezier(0.22, 1, 0.36, 1);",
            ArcMotionLevel.Reduced => "transition: opacity 240ms cubic-bezier(0.22, 1, 0.36, 1);",
            _ => "",
        };

        var dot = new Div
        {
            Class = "shrink-0 rounded-pill bg-accent",
            Style = FormattableString.Invariant(
                $"width: 8px; height: 8px; margin-top: 7.2px; align-self: flex-start; opacity: {(a.IsUnread ? "1" : "0")}; transform: scale({(a.IsUnread ? "1" : "0.4")}); {dotTransition}"),
        };
        dot.Attributes["data-slot"] = "arc-stretch-refresh-unread-dot";
        dot.Attributes["data-unread"] = a.IsUnread ? "true" : "false";

        var row = new Div
        {
            Class = ArcSpecialParts.Cn("flex flex-row items-start w-full", Class),
            Style = "gap: 12px;",
            Children = [leadWrap, bodyColumn, dot],
        };
        row.Attributes["data-slot"] = "arc-stretch-refresh-activity-row";
        row.Attributes["data-unread"] = a.IsUnread ? "true" : "false";
        return row;
    }
}
