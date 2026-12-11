using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Focused landing hero with display headline, validated email waitlist signup confirming in place,
/// subtle dot-grid backdrop, and avatar social proof row.
/// </summary>
public sealed partial class HeroSignup : Component
{
    private static readonly (string Name, string? Src)[] WaitlistAvatars =
    [
        ("Maya Lin", null),
        ("Devon Brooks", null),
        ("Sora Takahashi", null),
        ("Elena Alvarez", null),
        ("Noah Patel", null),
    ];

    private readonly State<string> _email = new("");
    private readonly State<string?> _error = new((string?)null);
    private readonly State<bool> _joined = new(false);
    private readonly State<int> _waitlistCount = new(4280);
    private readonly State<string> _announcement = new("");

    public string Eyebrow { get; set; } = "EARLY ACCESS · FALL 2026";
    public string Headline { get; set; } = "Build native-speed apps with web-grade velocity";
    public string Subheadline { get; set; } = "Join engineering leaders getting first access to the AwA.Arc desktop & web component suite.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool joined = _joined.Value;
        string? error = _error.Value;
        int count = _waitlistCount.Value;
        var dotGrid = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 8f || bounds.Height <= 8f) return;
            Color dot = ArcColor.WithOpacity(ArcThemeManager.PeekTokens().BorderStrong, 0.45);
            for (float y = bounds.Top + 14f; y < bounds.Bottom; y += 22f)
            {
                for (float x = bounds.Left + 14f; x < bounds.Right; x += 22f)
                {
                    dc.FillCircle(new Point(x, y), 1.3f, dot);
                }
            }
        })
        {
            Width = 880f,
            Height = 360f,
            ClipToBounds = true,
            Class = "absolute inset-0 w-full h-full pointer-events-none opacity-60",
        };

        Node formArea;
        if (joined)
        {
            formArea = new Div
            {
                Class = "w-full max-w-md rounded-panel border border-success/40 bg-success-subtle px-4 py-3 flex items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 text-xs text-success font-medium",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"),
                            new UIText("You're on the list! Confirmation sent to " + _email.Value.Trim()),
                        ],
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _joined.Value = false;
                            _email.Value = "";
                        },
                        Children = [new UIText("Add another")],
                    },
                ],
            };
        }
        else
        {
            var boxChildren = new NodeList
            {
                new Div
                {
                    Class = "flex flex-col sm:flex-row gap-2 w-full",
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
                                    ValueChanged = v => { _email.Value = v; _error.Value = null; },
                                    Placeholder = "you@company.com",
                                    InputType = "email",
                                },
                            ],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Primary,
                            OnClick = _ => JoinWaitlist(),
                            Children = [new UIText("Join waitlist"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")],
                        },
                    ],
                },
            };

            if (!string.IsNullOrEmpty(error))
            {
                boxChildren.Add(new Div
                {
                    Class = "text-xs text-danger font-medium flex items-center gap-1.5",
                    Children = [BlockParts.Glyph(ArcIcons.CircleAlert, "size-3.5"), new UIText(error)],
                });
            }

            formArea = new Div { Class = "w-full max-w-md flex flex-col gap-2", Children = boxChildren };
        }

        var content = new Div
        {
            Class = "relative z-10 px-6 py-10 sm:py-12 flex flex-col items-center text-center gap-5",
            Children =
            [
                new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText(Eyebrow)] },
                new Div { Class = "text-3xl sm:text-4xl font-bold tracking-tight text-foreground max-w-2xl leading-tight", Children = [new UIText(Headline)] },
                new Div { Class = "text-sm sm:text-base text-secondary max-w-xl leading-relaxed", Children = [new UIText(Subheadline)] },
                formArea,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3 pt-2",
                    Children =
                    [
                        new AvatarGroup { Items = WaitlistAvatars, Max = 4, Size = ControlSize.Small },
                        new Span
                        {
                            Class = "text-xs text-secondary",
                            Children = [new UIText(count.ToString("N0", CultureInfo.InvariantCulture) + " engineers & designers waiting")],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Shell(
            "arc-block-hero-signup",
            Class,
            Rest,
            [
                new Div
                {
                    Class = "relative overflow-hidden bg-surface",
                    Children = [dotGrid, content],
                },
            ]);
    }

    private void JoinWaitlist()
    {
        string email = _email.Peek().Trim();
        int at = email.IndexOf('@');
        if (at <= 0 || at >= email.Length - 3 || !email[(at + 1)..].Contains('.'))
        {
            _error.Value = "Please enter a valid work or personal email address.";
            return;
        }
        _error.Value = null;
        _joined.Value = true;
        _waitlistCount.Value = _waitlistCount.Peek() + 1;
        _announcement.Value = "Waitlist spot reserved for " + email;
    }
}
