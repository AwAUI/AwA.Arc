using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcQrCode = AwA.Arc.QrCode.QrCode;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Two-factor authentication setup: choose Authenticator App vs SMS, scan real QR code + manual secret copy, confirm 6-digit code, and save backup codes.</summary>
public sealed partial class TwoFactorSetup : Component
{
    private readonly State<string> _method = new("totp"); // totp, sms
    private readonly State<int> _step = new(0); // 0=configure, 1=confirm, 2=recovery
    private readonly State<string> _phone = new("+1 (415) 555-0192");
    private readonly State<string> _code = new("");
    private readonly State<string?> _error = new((string?)null);
    private readonly State<bool> _savedCodes = new(false);
    private readonly State<bool> _done = new(false);

    public string AccountEmail { get; set; } = "maya@acme.dev";
    public string Issuer { get; set; } = "ArcCloud";
    public string TotpSecret { get; set; } = "JBSW Y3DP EHPK 3PXP";
    public IReadOnlyList<string> RecoveryCodes { get; set; } =
    [
        "ARC4-91KD", "ARC7-38MX", "ARC2-55QT", "ARC9-10PL",
        "ARC6-72VN", "ARC1-44RW", "ARC8-63ZB", "ARC5-29HY",
    ];
    /// <summary>Invoked from Done, once the recovery codes are confirmed as saved.</summary>
    public Action? OnDone { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string method = _method.Value;
        int step = _step.Value;
        string secretNoSpaces = TotpSecret.Replace(" ", "", StringComparison.Ordinal);
        string otpUri = "otpauth://totp/" + Issuer + ":" + AccountEmail + "?secret=" + secretNoSpaces + "&issuer=" + Issuer;

        var steps = new StepItem[]
        {
            new("Method", "App or SMS", step > 0 ? StepStatus.Completed : StepStatus.Active),
            new("Confirm", "6-digit code", step > 1 ? StepStatus.Completed : step == 1 ? StepStatus.Active : StepStatus.Pending),
            new("Backup codes", "Save recovery", step == 2 ? StepStatus.Completed : StepStatus.Pending),
        };

        var header = BlockParts.HeaderBar(
            "Two-factor authentication",
            "Protect " + AccountEmail + " with a second verification factor",
            new Badge { Variant = step == 2 ? BadgeVariant.Success : BadgeVariant.Secondary, ShowDot = true, Children = [new UIText(step == 2 ? "2FA Enabled" : "Setup")] },
            ArcIcons.ShieldCheck);

        var body = new NodeList
        {
            header,
            new Div
            {
                Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-3.5",
                Children = [new Stepper { Steps = steps, ActiveIndex = step }],
            },
        };

        if (step == 0)
        {
            var methodSwitch = new SegmentedControl
            {
                Value = method,
                ValueChanged = v => _method.Value = v,
                Size = ControlSize.Small,
                Options =
                [
                    new("totp", "Authenticator app", ArcIcons.Smartphone),
                    new("sms", "SMS message", ArcIcons.Phone),
                ],
            };

            Node methodBody;
            if (string.Equals(method, "totp", StringComparison.Ordinal))
            {
                methodBody = new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-2 gap-4 items-center rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2",
                            Children =
                            [
                                new ArcQrCode
                                {
                                    Value = otpUri,
                                    Size = 156f,
                                    AccessibleLabel = "Authenticator app QR code for " + AccountEmail,
                                },
                                new Span { Class = "text-[11px] text-muted", Children = [new UIText("Scan with 1Password, Authy, or Google Authenticator")] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-3",
                            Children =
                            [
                                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Can't scan the code?")] },
                                new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText("Enter this manual setup key in your authenticator app:")] },
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2 rounded-control border border-border bg-surface-muted px-3 py-2",
                                    Children =
                                    [
                                        new Span { Class = "font-mono text-xs font-semibold text-foreground tracking-wider", Children = [new UIText(TotpSecret)] },
                                        new CopyButton { Text = secretNoSpaces, Label = "Copy", CopiedLabel = "Copied" },
                                    ],
                                },
                            ],
                        },
                    ],
                };
            }
            else
            {
                methodBody = new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Mobile phone number", new ArcInput
                        {
                            Value = _phone.Value,
                            ValueChanged = v => _phone.Value = v,
                            Placeholder = "+1 (415) 555-0192",
                        }, hint: "We'll send a 6-digit SMS code whenever you sign in from a new device."),
                    ],
                };
            }

            body.Add(new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    methodSwitch,
                    methodBody,
                    new Div
                    {
                        Class = "flex justify-end",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => { _error.Value = null; _step.Value = 1; },
                                Children = [new UIText("Continue to verify"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                            },
                        ],
                    },
                ],
            });
        }
        else if (step == 1)
        {
            var confirmNodes = new NodeList
            {
                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Confirm your 6-digit code")] },
                new Div
                {
                    Class = "text-xs text-secondary",
                    Children = [new UIText(string.Equals(method, "totp", StringComparison.Ordinal)
                        ? "Enter the 6-digit code shown in your authenticator app."
                        : "Enter the 6-digit code sent to " + _phone.Value + ".")],
                },
                AppBlockHelpers.FieldLabel("Verification code", new ArcInput
                {
                    Value = _code.Value,
                    ValueChanged = v => { _code.Value = v; _error.Value = null; },
                    Placeholder = "123456",
                    Class = "max-w-xs font-mono",
                }, error: _error.Value),
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-2 flex-wrap",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _step.Value = 0,
                            Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back")],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => { _code.Value = "654321"; _error.Value = null; },
                                    Children = [new UIText("Fill demo code")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        string entered = _code.Value.Trim();
                                        if (entered.Length != 6 || !entered.All(char.IsAsciiDigit))
                                        {
                                            _error.Value = "Enter a 6-digit confirmation code.";
                                            return;
                                        }
                                        _error.Value = null;
                                        _step.Value = 2;
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Verify & enable")],
                                },
                            ],
                        },
                    ],
                },
            };

            body.Add(new Div { Class = "flex flex-col gap-3 p-5", Children = confirmNodes });
        }
        else
        {
            var codes = RecoveryCodes ?? Array.Empty<string>();
            var grid = new NodeList();
            for (int i = 0; i < codes.Count; i++)
            {
                grid.Add(new Div
                {
                    Class = "rounded-control border border-border bg-surface-muted px-3 py-1.5 font-mono text-xs font-medium text-foreground text-center",
                    Children = [new UIText(codes[i])],
                });
            }

            string allCodes = string.Join("\n", codes);
            body.Add(new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    new Alert
                    {
                        Tone = AlertTone.Success,
                        Title = "Two-factor authentication is active",
                        Description = "Store these single-use recovery codes somewhere safe in case you lose access to your device.",
                    },
                    new Div { Class = "grid grid-cols-2 sm:grid-cols-4 gap-2", Children = grid },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 flex-wrap pt-1",
                        Children =
                        [
                            new Checkbox
                            {
                                Checked = _savedCodes.Value,
                                CheckedChanged = v => _savedCodes.Value = v,
                                Label = "I have saved my recovery codes",
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new CopyButton { Text = allCodes, Label = "Copy all", CopiedLabel = "Copied all" },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        OnClick = _ => { _step.Value = 0; _code.Value = ""; _savedCodes.Value = false; _done.Value = false; },
                                        Children = [new UIText("Reconfigure")],
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Primary,
                                        Size = ControlSize.Small,
                                        Disabled = !_savedCodes.Value || _done.Value,
                                        OnClick = _ => { _done.Value = true; OnDone?.Invoke(); },
                                        Children = [new UIText(_done.Value ? "All set" : "Done")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            });
        }

        body.Add(new BlockAnnouncer { Message = _error.Value ?? (step == 2 ? "Two-factor authentication enabled" : null) });

        return BlockParts.Shell("arc-block-two-factor-setup", Class, Rest, body, "max-w-xl w-full");
    }
}
