using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Website footer with link columns, inline newsletter signup form,
/// Full / Minimal layout toggle, and oversized faded brand wordmark.
/// </summary>
public sealed partial class SiteFooter : Component
{
    private readonly State<bool> _minimal = new(false);
    private readonly State<string> _email = new("");
    private readonly State<bool> _subscribed = new(false);

    public string BrandName { get; set; } = "AwA.Arc";
    public string Tagline { get; set; } = "Design-engineered UI primitives and blocks for modern .NET applications.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool minimal = _minimal.Value;
        bool subscribed = _subscribed.Value;

        var layoutToggle = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BlockParts.PillButton("Full", !minimal, () => _minimal.Value = false),
                BlockParts.PillButton("Minimal", minimal, () => _minimal.Value = true),
            ],
        };

        var rootChildren = new NodeList
        {
            BlockParts.HeaderBar("Site footer", "Structured navigation, inline newsletter, and brand mark", layoutToggle, ArcIcons.LayoutTemplate),
        };

        if (minimal)
        {
            rootChildren.Add(new Div
            {
                Class = "px-6 py-5 flex flex-wrap items-center justify-between gap-4 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 font-semibold text-foreground",
                        Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent"), new UIText(BrandName)],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-5 text-secondary",
                        Children =
                        [
                            new Span { Class = "cursor-pointer hover:text-foreground", Children = [new UIText("Docs")] },
                            new Span { Class = "cursor-pointer hover:text-foreground", Children = [new UIText("Blocks")] },
                            new Span { Class = "cursor-pointer hover:text-foreground", Children = [new UIText("Pricing")] },
                            new Span { Class = "cursor-pointer hover:text-foreground", Children = [new UIText("Status")] },
                            new Span { Class = "cursor-pointer hover:text-foreground", Children = [new UIText("Privacy")] },
                        ],
                    },
                    new Span { Class = "text-muted", Children = [new UIText("© 2026 " + BrandName)] },
                ],
            });
        }
        else
        {
            var newsletterBox = subscribed
                ? new Div
                {
                    Class = "rounded-control border border-success/40 bg-success-subtle px-3 py-2 text-xs text-success font-medium flex items-center gap-2",
                    Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"), new UIText("Subscribed to release updates.")],
                }
                : new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex-1 min-w-0",
                            Children =
                            [
                                new Input
                                {
                                    Value = _email.Value,
                                    ValueChanged = v => _email.Value = v,
                                    Placeholder = "you@team.dev",
                                    Size = ControlSize.Small,
                                },
                            ],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                if (_email.Peek().Contains('@')) _subscribed.Value = true;
                            },
                            Children = [new UIText("Join")],
                        },
                    ],
                };

            rootChildren.Add(new Div
            {
                Class = "p-6 grid grid-cols-1 md:grid-cols-12 gap-6 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "md:col-span-4 flex flex-col gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 text-base font-semibold text-foreground",
                                Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent"), new UIText(BrandName)],
                            },
                            new Div { Class = "text-secondary leading-relaxed", Children = [new UIText(Tagline)] },
                            newsletterBox,
                        ],
                    },
                    FooterCol("md:col-span-2", "Product", ["Components", "Marketing", "Analytics", "AI & Agents"]),
                    FooterCol("md:col-span-2", "Resources", ["Documentation", "Migration Guide", "Figma Tokens", "Examples"]),
                    FooterCol("md:col-span-2", "Company", ["About", "Blog", "Careers", "Press"]),
                    FooterCol("md:col-span-2", "Legal", ["MIT License", "Privacy", "Terms", "Security"]),
                ],
            });

            rootChildren.Add(new Div
            {
                Class = "px-6 pt-2 pb-4 border-t border-border-subtle flex flex-col gap-2 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 text-[11px] text-muted",
                        Children =
                        [
                            new UIText("© 2026 " + BrandName + " Inc. All rights reserved."),
                            new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("All systems operational")] },
                        ],
                    },
                    new Div
                    {
                        Class = "text-5xl sm:text-7xl font-bold tracking-tighter text-foreground/10 select-none leading-none pt-2",
                        Children = [new UIText(BrandName.ToUpperInvariant())],
                    },
                ],
            });
        }

        return BlockParts.Shell("arc-block-site-footer", Class, Rest, rootChildren);
    }

    private static Div FooterCol(string spanClass, string title, string[] links)
    {
        var list = new NodeList
        {
            new Span { Class = "font-semibold text-foreground mb-1", Children = [new UIText(title)] },
        };
        for (int i = 0; i < links.Length; i++)
        {
            list.Add(new Span { Class = "text-secondary hover:text-foreground cursor-pointer", Children = [new UIText(links[i])] });
        }
        return new Div { Class = BlockParts.Cn("flex flex-col gap-1.5", spanClass), Children = list };
    }
}
