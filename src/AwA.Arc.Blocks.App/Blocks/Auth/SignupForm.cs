using System;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Standalone sign-up form with full name, work email, password + PasswordStrength meter, terms acceptance, validation, and created state.</summary>
public sealed partial class SignupForm : Component
{
    private readonly State<string> _fullName = new("Jordan Rivera");
    private readonly State<string> _email = new("jordan@northstar.dev");
    private readonly State<string> _password = new("N0rthstar!2026");
    private readonly State<bool> _acceptedTerms = new(true);
    private readonly State<bool> _created = new(false);
    private readonly State<string?> _error = new((string?)null);

    public string Title { get; set; } = "Create your workspace account";
    public string Subtitle { get; set; } = "Start with a 14-day Pro trial. No credit card required.";
    public Action<string, string>? OnAccountCreated { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (_created.Value)
        {
            return BlockParts.Shell(
                "arc-block-signup-form",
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
                                Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-6")],
                            },
                            new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Account created")] },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText("Welcome aboard, " + _fullName.Value + "! Verification sent to " + _email.Value + ".")] },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _created.Value = false,
                                Children = [new UIText("Create another")],
                            },
                        ],
                    },
                    new BlockAnnouncer { Message = "Account created for " + _fullName.Value },
                ],
                "max-w-sm w-full");
        }

        string? err = _error.Value;
        var fields = new NodeList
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
            AppBlockHelpers.FieldLabel("Full name", new ArcInput
            {
                Value = _fullName.Value,
                ValueChanged = v => { _fullName.Value = v; _error.Value = null; },
                Placeholder = "Ada Lovelace",
            }),
            AppBlockHelpers.FieldLabel("Work email", new ArcInput
            {
                Value = _email.Value,
                ValueChanged = v => { _email.Value = v; _error.Value = null; },
                Placeholder = "ada@company.com",
                InputType = "email",
            }),
            new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    AppBlockHelpers.FieldLabel("Password", new PasswordField
                    {
                        Value = _password.Value,
                        ValueChanged = v => { _password.Value = v; _error.Value = null; },
                        Placeholder = "At least 8 characters",
                    }),
                    new PasswordStrength { Password = _password.Value, ShowLabel = true },
                ],
            },
            new Checkbox
            {
                Checked = _acceptedTerms.Value,
                CheckedChanged = v => { _acceptedTerms.Value = v; _error.Value = null; },
                Label = "I agree to the Terms of Service and Privacy Policy",
            },
        };

        if (!string.IsNullOrEmpty(err))
        {
            fields.Add(new Alert { Tone = AlertTone.Danger, Title = err });
        }

        fields.Add(new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Medium,
            Class = "w-full",
            OnClick = _ => Submit(),
            Children = [new UIText("Create account")],
        });

        return BlockParts.Shell(
            "arc-block-signup-form",
            Class,
            Rest,
            [
                new Div { Class = "flex flex-col gap-3.5 p-6", Children = fields },
                new BlockAnnouncer { Message = err },
            ],
            "max-w-sm w-full");
    }

    private void Submit()
    {
        if (string.IsNullOrWhiteSpace(_fullName.Value))
        {
            _error.Value = "Please enter your name.";
            return;
        }
        if (string.IsNullOrWhiteSpace(_email.Value) || !_email.Value.Contains('@', StringComparison.Ordinal))
        {
            _error.Value = "Please enter a valid work email.";
            return;
        }
        if (_password.Value.Length < 8)
        {
            _error.Value = "Password must be at least 8 characters.";
            return;
        }
        if (!_acceptedTerms.Value)
        {
            _error.Value = "You must accept the terms to continue.";
            return;
        }
        _error.Value = null;
        _created.Value = true;
        OnAccountCreated?.Invoke(_fullName.Value.Trim(), _email.Value.Trim());
    }
}
