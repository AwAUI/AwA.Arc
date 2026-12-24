using System;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Standalone sign-in form with email, password, remember-me checkbox, forgot password toggle, validation, and signed-in state.</summary>
public sealed partial class SignIn : Component
{
    private readonly State<string> _email = new("maya@acme.dev");
    private readonly State<string> _password = new("ArcDesign2026!");
    private readonly State<bool> _rememberMe = new(true);
    private readonly State<bool> _forgotMode = new(false);
    private readonly State<bool> _resetSent = new(false);
    private readonly State<bool> _signedIn = new(false);
    private readonly State<string?> _error = new((string?)null);

    public string Title { get; set; } = "Sign in to your account";
    public string Subtitle { get; set; } = "Enter your workspace credentials to continue.";
    public Action<string>? OnSignedIn { get; set; }
    public Action? OnSignedOut { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (_signedIn.Value)
        {
            return BlockParts.Shell(
                "arc-block-sign-in",
                Class,
                Rest,
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3 p-6 text-center",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                                Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-6")],
                            },
                            new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Signed in")] },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText("Welcome back, " + _email.Value + ".")] },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _signedIn.Value = false;
                                    OnSignedOut?.Invoke();
                                },
                                Children = [BlockParts.Glyph(ArcIcons.LogOut, "size-3.5"), new UIText("Sign out")],
                            },
                        ],
                    },
                    new BlockAnnouncer { Message = "Signed in as " + _email.Value },
                ],
                "max-w-sm w-full");
        }

        if (_forgotMode.Value)
        {
            var forgotBody = new NodeList
            {
                new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Reset your password")] },
                new Div { Class = "text-xs text-secondary", Children = [new UIText("We will email a secure reset link to your workspace address.")] },
                AppBlockHelpers.FieldLabel("Work email", new ArcInput
                {
                    Value = _email.Value,
                    ValueChanged = v => _email.Value = v,
                    Placeholder = "you@company.com",
                    InputType = "email",
                }),
            };

            if (_resetSent.Value)
            {
                forgotBody.Add(new Alert
                {
                    Tone = AlertTone.Success,
                    Title = "Reset link sent",
                    Description = "Check " + _email.Value + " for instructions.",
                });
            }

            forgotBody.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 pt-1",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _forgotMode.Value = false;
                            _resetSent.Value = false;
                        },
                        Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back to sign in")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            if (string.IsNullOrWhiteSpace(_email.Value) || !_email.Value.Contains('@', StringComparison.Ordinal))
                            {
                                _error.Value = "Enter a valid email address.";
                                return;
                            }
                            _error.Value = null;
                            _resetSent.Value = true;
                        },
                        Children = [new UIText("Send reset link")],
                    },
                ],
            });

            if (!string.IsNullOrEmpty(_error.Value))
            {
                forgotBody.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(_error.Value)] });
            }

            return BlockParts.Shell(
                "arc-block-sign-in",
                Class,
                Rest,
                [new Div { Class = "flex flex-col gap-3.5 p-6", Children = forgotBody }],
                "max-w-sm w-full");
        }

        string? err = _error.Value;
        var formChildren = new NodeList
        {
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div { Class = "text-base font-semibold tracking-tight text-foreground", Children = [new UIText(Title)] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText(Subtitle)] },
                ],
            },
            AppBlockHelpers.FieldLabel("Email", new ArcInput
            {
                Value = _email.Value,
                ValueChanged = v =>
                {
                    _email.Value = v;
                    _error.Value = null;
                },
                Placeholder = "you@company.com",
                InputType = "email",
                Invalid = !string.IsNullOrEmpty(err) && !_email.Value.Contains('@', StringComparison.Ordinal),
            }),
            AppBlockHelpers.FieldLabel("Password", new PasswordField
            {
                Value = _password.Value,
                ValueChanged = v =>
                {
                    _password.Value = v;
                    _error.Value = null;
                },
                Placeholder = "Enter your password",
                Invalid = !string.IsNullOrEmpty(err) && _password.Value.Length < 6,
            }),
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Checkbox
                    {
                        Checked = _rememberMe.Value,
                        CheckedChanged = v => _rememberMe.Value = v,
                        Label = "Remember me",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Text,
                        Size = ControlSize.Small,
                        OnClick = _ => _forgotMode.Value = true,
                        Children = [new UIText("Forgot password?")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(err))
        {
            formChildren.Add(new Alert { Tone = AlertTone.Danger, Title = err });
        }

        formChildren.Add(new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Medium,
            Class = "w-full",
            OnClick = _ => Submit(),
            Children = [BlockParts.Glyph(ArcIcons.LockOpen, "size-4"), new UIText("Sign in")],
        });

        return BlockParts.Shell(
            "arc-block-sign-in",
            Class,
            Rest,
            [
                new Div { Class = "flex flex-col gap-4 p-6", Children = formChildren },
                new BlockAnnouncer { Message = err },
            ],
            "max-w-sm w-full");
    }

    private void Submit()
    {
        string email = _email.Value.Trim();
        if (string.IsNullOrEmpty(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            _error.Value = "Please enter a valid work email address.";
            return;
        }
        if (_password.Value.Length < 6)
        {
            _error.Value = "Password must be at least 6 characters.";
            return;
        }
        _error.Value = null;
        _signedIn.Value = true;
        OnSignedIn?.Invoke(email);
    }
}
