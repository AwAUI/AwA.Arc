using System;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Centered sign-in card with OAuth provider buttons, email/password form, and magic-link toggle.</summary>
public sealed partial class LoginCentered : Component
{
    private readonly State<bool> _magicLink = new(false);
    private readonly State<string> _email = new("maya@acme.dev");
    private readonly State<string> _password = new("ArcDesign2026!");
    private readonly State<string?> _status = new((string?)null);

    public string BrandName { get; set; } = "Arc Cloud";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool magic = _magicLink.Value;
        string? status = _status.Value;

        var cardBody = new NodeList
        {
            new Div
            {
                Class = "flex flex-col items-center gap-2 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-10 items-center justify-center rounded-panel bg-foreground text-background",
                        Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-5")],
                    },
                    new Div { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText("Sign in to " + BrandName)] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Continue with SSO or your workspace email.")] },
                ],
            },
            new Div
            {
                Class = "grid grid-cols-2 gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _status.Value = "Signed in with GitHub SSO",
                        Children = [BlockParts.Glyph(ArcIcons.GitBranch, "size-3.5"), new UIText("GitHub")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _status.Value = "Signed in with Google Workspace",
                        Children = [BlockParts.Glyph(ArcIcons.Globe, "size-3.5"), new UIText("Google")],
                    },
                ],
            },
            new Div
            {
                Class = "flex items-center gap-3 text-[11px] uppercase tracking-wide text-muted",
                Children =
                [
                    new Div { Class = "h-px flex-1 bg-border-subtle" },
                    new UIText("or continue with email"),
                    new Div { Class = "h-px flex-1 bg-border-subtle" },
                ],
            },
            AppBlockHelpers.FieldLabel("Email address", new ArcInput
            {
                Value = _email.Value,
                ValueChanged = v => _email.Value = v,
                Placeholder = "you@company.com",
                InputType = "email",
            }),
        };

        if (!magic)
        {
            cardBody.Add(AppBlockHelpers.FieldLabel("Password", new PasswordField
            {
                Value = _password.Value,
                ValueChanged = v => _password.Value = v,
                Placeholder = "••••••••",
            }));
        }

        cardBody.Add(new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Medium,
            Class = "w-full",
            OnClick = _ =>
            {
                if (string.IsNullOrWhiteSpace(_email.Value) || !_email.Value.Contains('@', StringComparison.Ordinal))
                {
                    _status.Value = "Enter a valid email address first.";
                    return;
                }
                _status.Value = magic
                    ? "Magic sign-in link sent to " + _email.Value
                    : "Signed in as " + _email.Value;
            },
            Children =
            [
                BlockParts.Glyph(magic ? ArcIcons.Mail : ArcIcons.ArrowRight, "size-4"),
                new UIText(magic ? "Email magic link" : "Continue"),
            ],
        });

        cardBody.Add(new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "w-full",
            OnClick = _ =>
            {
                _magicLink.Value = !magic;
                _status.Value = null;
            },
            Children = [new UIText(magic ? "Use password instead" : "Sign in with a magic link instead")],
        });

        if (!string.IsNullOrEmpty(status))
        {
            cardBody.Add(new Alert
            {
                Tone = status.Contains("valid", StringComparison.OrdinalIgnoreCase) ? AlertTone.Danger : AlertTone.Success,
                Title = status,
            });
        }

        var card = new Div
        {
            Class = "w-full max-w-sm rounded-surface border border-border bg-surface p-6 shadow-raised flex flex-col gap-4",
            Children = cardBody,
        };

        var root = new Div
        {
            Children =
            [
                card,
                new BlockAnnouncer { Message = status },
            ],
        };

        return BlockParts.Style(
            root,
            "arc-block-login-centered",
            "flex items-center justify-center rounded-surface border border-border bg-surface-muted/40 p-8",
            Class,
            Rest);
    }
}
