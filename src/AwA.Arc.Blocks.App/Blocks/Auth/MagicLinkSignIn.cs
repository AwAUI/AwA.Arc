using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Passwordless email sign-in flow: enter email, check inbox with resend countdown, and expired-link refresh flow.</summary>
public sealed partial class MagicLinkSignIn : Component
{
    private readonly State<string> _stage = new("enter"); // enter, sent, expired, verified
    private readonly State<string> _email = new("maya@acme.dev");
    private readonly State<int> _resendCount = new(0);
    private readonly State<int> _cooldownSec = new(0);
    private readonly State<string?> _error = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string stage = _stage.Value;
        var body = new NodeList();

        if (string.Equals(stage, "enter", StringComparison.Ordinal))
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-4 p-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-10 items-center justify-center rounded-panel bg-accent-subtle text-accent",
                                Children = [BlockParts.Glyph(ArcIcons.Mail, "size-5")],
                            },
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText("Sign in with a magic link")] },
                                    new Span { Class = "text-xs text-secondary", Children = [new UIText("No password needed — we'll email a one-time link.")] },
                                ],
                            },
                        ],
                    },
                    AppBlockHelpers.FieldLabel("Work email", new ArcInput
                    {
                        Value = _email.Value,
                        ValueChanged = v => { _email.Value = v; _error.Value = null; },
                        Placeholder = "you@company.com",
                        InputType = "email",
                    }, error: _error.Value),
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        Class = "w-full",
                        OnClick = _ => SendLink(),
                        Children = [BlockParts.Glyph(ArcIcons.Send, "size-4"), new UIText("Send magic link")],
                    },
                ],
            });
        }
        else if (string.Equals(stage, "sent", StringComparison.Ordinal))
        {
            int cooldown = _cooldownSec.Value;
            body.Add(new Div
            {
                Class = "flex flex-col items-center gap-3.5 p-6 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-accent-subtle text-accent",
                        Children = [BlockParts.Glyph(ArcIcons.Inbox, "size-6")],
                    },
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Check your inbox")] },
                    new Div
                    {
                        Class = "text-xs text-secondary leading-relaxed",
                        Children = [new UIText("We sent a sign-in link to " + _email.Value + ". It expires in 15 minutes.")],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-center gap-2 flex-wrap pt-1",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => _stage.Value = "verified",
                                Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-3.5"), new UIText("Simulate link click")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _stage.Value = "expired",
                                Children = [BlockParts.Glyph(ArcIcons.Clock, "size-3.5"), new UIText("Simulate expired")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between w-full border-t border-border-subtle pt-3 text-xs",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _stage.Value = "enter",
                                Children = [new UIText("Use different email")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = cooldown > 0,
                                OnClick = _ =>
                                {
                                    _resendCount.Value++;
                                    _cooldownSec.Value = 30;
                                },
                                Children = [new UIText(cooldown > 0
                                    ? "Resent (" + cooldown.ToString(CultureInfo.InvariantCulture) + "s)"
                                    : _resendCount.Value > 0 ? "Resend again" : "Resend email")],
                            },
                        ],
                    },
                ],
            });
        }
        else if (string.Equals(stage, "expired", StringComparison.Ordinal))
        {
            body.Add(new Div
            {
                Class = "flex flex-col items-center gap-3.5 p-6 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-warning-subtle text-warning",
                        Children = [BlockParts.Glyph(ArcIcons.TriangleAlert, "size-6")],
                    },
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("That sign-in link expired")] },
                    new Div
                    {
                        Class = "text-xs text-secondary leading-relaxed",
                        Children = [new UIText("Magic links work once and expire after 15 minutes for security. Request a fresh one for " + _email.Value + ".")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        Class = "w-full",
                        OnClick = _ =>
                        {
                            _resendCount.Value++;
                            _cooldownSec.Value = 0;
                            _stage.Value = "sent";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-4"), new UIText("Send fresh link")],
                    },
                ],
            });
        }
        else
        {
            body.Add(new Div
            {
                Class = "flex flex-col items-center gap-3 p-6 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                        Children = [BlockParts.Glyph(ArcIcons.ShieldCheck, "size-6")],
                    },
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Signed in via magic link")] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Authenticated " + _email.Value + " without a password.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => { _stage.Value = "enter"; _cooldownSec.Value = 0; },
                        Children = [new UIText("Start over")],
                    },
                ],
            });
        }

        body.Add(new BlockAnnouncer { Message = "Magic link sign-in step: " + stage });

        return BlockParts.Shell("arc-block-magic-link-sign-in", Class, Rest, body, "max-w-sm w-full");
    }

    private void SendLink()
    {
        if (string.IsNullOrWhiteSpace(_email.Value) || !_email.Value.Contains('@', StringComparison.Ordinal))
        {
            _error.Value = "Enter a valid email address.";
            return;
        }
        _error.Value = null;
        _cooldownSec.Value = 0;
        _stage.Value = "sent";
    }
}
