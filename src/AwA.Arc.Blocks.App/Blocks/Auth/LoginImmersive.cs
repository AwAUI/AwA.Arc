using System;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Atmospheric full-bleed backdrop sign-in layout with translucent glass card and live status feedback.</summary>
public sealed partial class LoginImmersive : Component
{
    private readonly State<string> _email = new("maya@acme.dev");
    private readonly State<string> _password = new("ArcDesign2026!");
    private readonly State<string?> _status = new((string?)null);
    private readonly State<bool> _isError = new(false);

    public string BrandName { get; set; } = "Arc Studio";
    public string Headline { get; set; } = "Step back into your workspace";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string? status = _status.Value;

        var cardChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent"),
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText(BrandName)] },
                        ],
                    },
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("All systems operational")] },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div { Class = "text-xl font-semibold tracking-tight text-foreground", Children = [new UIText(Headline)] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Passkey, SSO, or email credentials supported.")] },
                ],
            },
            AppBlockHelpers.FieldLabel("Email", new ArcInput
            {
                Value = _email.Value,
                ValueChanged = v => _email.Value = v,
                Placeholder = "you@company.com",
                InputType = "email",
            }),
            AppBlockHelpers.FieldLabel("Password", new PasswordField
            {
                Value = _password.Value,
                ValueChanged = v => _password.Value = v,
                Placeholder = "Enter password",
            }),
            new Div
            {
                Class = "flex items-center gap-2 pt-1",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        Class = "flex-1",
                        OnClick = _ =>
                        {
                            if (!_email.Value.Contains('@', StringComparison.Ordinal) || _password.Value.Length < 6)
                            {
                                _isError.Value = true;
                                _status.Value = "Please provide a valid email and password (6+ chars).";
                                return;
                            }
                            _isError.Value = false;
                            _status.Value = "Authenticated session started for " + _email.Value;
                        },
                        Children = [new UIText("Sign in")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Medium,
                        OnClick = _ =>
                        {
                            _isError.Value = false;
                            _status.Value = "Passkey challenge verified via Touch ID";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Fingerprint, "size-4"), new UIText("Passkey")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(status))
        {
            cardChildren.Add(new Alert
            {
                Tone = _isError.Value ? AlertTone.Danger : AlertTone.Success,
                Title = status,
            });
        }

        var glassCard = new Div
        {
            Class = "w-full max-w-md rounded-surface border border-border/80 bg-surface/90 p-7 shadow-floating backdrop-blur-md flex flex-col gap-4",
            Children = cardChildren,
        };

        var root = new Div
        {
            Children =
            [
                glassCard,
                new BlockAnnouncer { Message = status },
            ],
        };

        return BlockParts.Style(
            root,
            "arc-block-login-immersive",
            "arc-app-immersive-bg flex items-center justify-center rounded-surface border border-border p-10 min-h-[440px]",
            Class,
            Rest);
    }
}
