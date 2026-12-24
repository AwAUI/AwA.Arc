using System;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Two-column split sign-in layout pairing product highlights and customer proof beside the auth form.</summary>
public sealed partial class LoginSplit : Component
{
    private readonly State<string?> _signedInUser = new((string?)null);

    public string BrandName { get; set; } = "Arc Platform";
    public string Quote { get; set; } = "\"Switching our developer console to Arc cut our onboarding setup time from three days to fifteen minutes.\"";
    public string QuoteAuthor { get; set; } = "Elena Vance";
    public string QuoteRole { get; set; } = "VP of Engineering, Northstar";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var leftPanel = new Div
        {
            Class = "flex flex-col justify-between gap-6 bg-foreground p-7 text-background",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-8 items-center justify-center rounded-control bg-accent text-accent-foreground",
                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-4")],
                        },
                        new Span { Class = "text-sm font-semibold tracking-tight", Children = [new UIText(BrandName)] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-4",
                    Children =
                    [
                        new Div { Class = "text-lg font-semibold leading-snug tracking-tight", Children = [new UIText("Ship reliable interfaces faster with built-in telemetry and auth.")] },
                        HighlightRow(ArcIcons.ShieldCheck, "SOC 2 Type II & SAML SSO ready out of the box"),
                        HighlightRow(ArcIcons.Zap, "Sub-40ms edge deployments across 24 global regions"),
                        HighlightRow(ArcIcons.Users, "Fine-grained RBAC roles and audit trails"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-background/15 bg-background/5 p-4",
                    Children =
                    [
                        new Div { Class = "text-xs leading-relaxed text-background/90", Children = [new UIText(Quote)] },
                        new Div
                        {
                            Class = "flex items-center gap-2.5 pt-1",
                            Children =
                            [
                                new Avatar { Name = QuoteAuthor, Size = ControlSize.Small },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold", Children = [new UIText(QuoteAuthor)] },
                                        new Span { Class = "text-[11px] text-background/70", Children = [new UIText(QuoteRole)] },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        var rightChildren = new NodeList
        {
            new SignIn
            {
                Title = "Welcome back",
                Subtitle = "Sign in to manage projects, keys, and deployments.",
                Class = "border-0 shadow-none max-w-none",
                OnSignedIn = email => _signedInUser.Value = email,
                OnSignedOut = () => _signedInUser.Value = null,
            },
        };

        if (!string.IsNullOrEmpty(_signedInUser.Value))
        {
            rightChildren.Add(new Badge
            {
                Variant = BadgeVariant.Success,
                ShowDot = true,
                Class = "self-center",
                Children = [new UIText("Session active: " + _signedInUser.Value)],
            });
        }

        var rightPanel = new Div
        {
            Class = "flex flex-col items-center justify-center bg-surface p-6",
            Children = rightChildren,
        };

        return BlockParts.Shell(
            "arc-block-login-split",
            Class,
            Rest,
            [
                new Div
                {
                    Class = "grid grid-cols-1 md:grid-cols-2 min-h-[440px]",
                    Children = [leftPanel, rightPanel],
                },
            ]);
    }

    private static Div HighlightRow(AwAUI.Svg.SvgDocument icon, string text) =>
        new Div
        {
            Class = "flex items-center gap-2.5 text-xs text-background/85",
            Children =
            [
                BlockParts.Glyph(icon, "size-4 text-accent shrink-0"),
                new UIText(text),
            ],
        };
}
