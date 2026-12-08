using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcProgress = AwA.Arc.Progress;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Security settings panel: checkup score, inline password change with PasswordStrength, 2FA toggle, and signed-in sessions list.</summary>
public sealed partial class SecuritySettings : Component
{
    public sealed record SessionEntry(string Id, string Device, string Location, string LastSeen, bool Current);

    private readonly State<bool> _twoFactorEnabled = new(true);
    private readonly State<bool> _changingPassword = new(false);
    private readonly State<string> _newPassword = new("");
    private readonly State<bool> _passwordUpdated = new(false);
    private readonly State<List<SessionEntry>> _sessions = new(
    [
        new("s1", "MacBook Pro · macOS 15", "San Francisco, US", "Active now", true),
        new("s2", "iPhone 16 Pro · Arc Mobile", "San Francisco, US", "18m ago", false),
        new("s3", "Linux Workstation · Firefox", "Seattle, US", "2d ago", false),
    ]);
    private readonly State<string?> _notice = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool twoFa = _twoFactorEnabled.Value;
        var sessions = _sessions.Value;
        int score = 45 + (twoFa ? 35 : 0) + (_passwordUpdated.Value ? 10 : 5) + (sessions.Count <= 2 ? 10 : 5);
        score = Math.Clamp(score, 0, 100);

        var header = BlockParts.HeaderBar(
            "Security settings",
            "Review account posture, credentials, and active device sessions",
            new Badge
            {
                Variant = score >= 85 ? BadgeVariant.Success : BadgeVariant.Warning,
                ShowDot = true,
                Children = [new UIText("Score " + score.ToString(CultureInfo.InvariantCulture) + "/100")],
            },
            ArcIcons.ShieldCheck);

        // Checkup score bar
        var checkup = new Div
        {
            Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children =
            [
                new ArcProgress
                {
                    Value = score,
                    Max = 100,
                    Tone = score >= 85 ? ProgressTone.Success : ProgressTone.Warning,
                    ShowLabel = true,
                    Label = score >= 85 ? "Strong account protection" : "Enable 2FA to reach recommended security",
                },
            ],
        };

        // Password row
        var pwdSection = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Password")] },
                            new Span { Class = "text-xs text-secondary", Children = [new UIText(_passwordUpdated.Value ? "Updated just now" : "Last changed 64 days ago")] },
                        ],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _changingPassword.Value = !_changingPassword.Value,
                        Children = [new UIText(_changingPassword.Value ? "Close" : "Change password")],
                    },
                ],
            },
        };

        if (_changingPassword.Value)
        {
            pwdSection.Add(new Div
            {
                Class = "mt-3 flex flex-col gap-2.5 rounded-panel border border-border bg-surface-muted/40 p-4",
                Children =
                [
                    AppBlockHelpers.FieldLabel("New password", new PasswordField
                    {
                        Value = _newPassword.Value,
                        ValueChanged = v => _newPassword.Value = v,
                        Placeholder = "Enter a strong password",
                    }),
                    new PasswordStrength { Password = _newPassword.Value, ShowLabel = true },
                    new Div
                    {
                        Class = "flex justify-end",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                Disabled = _newPassword.Value.Length < 8,
                                OnClick = _ =>
                                {
                                    _passwordUpdated.Value = true;
                                    _changingPassword.Value = false;
                                    _newPassword.Value = "";
                                    _notice.Value = "Password updated successfully";
                                },
                                Children = [new UIText("Save new password")],
                            },
                        ],
                    },
                ],
            });
        }

        // 2FA row
        var twoFaRow = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-4 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Two-factor authentication")] },
                                new Badge { Variant = twoFa ? BadgeVariant.Success : BadgeVariant.Warning, Children = [new UIText(twoFa ? "Enabled" : "Off")] },
                            ],
                        },
                        new Span { Class = "text-xs text-secondary", Children = [new UIText("Require a TOTP authenticator code when signing in from unrecognized devices.")] },
                    ],
                },
                new Switch
                {
                    Checked = twoFa,
                    CheckedChanged = v =>
                    {
                        _twoFactorEnabled.Value = v;
                        _notice.Value = v ? "Two-factor authentication enabled" : "Two-factor authentication disabled";
                    },
                },
            ],
        };

        // Active sessions
        var sessionRows = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2 pb-2",
                Children =
                [
                    new Span { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Signed-in sessions (" + sessions.Count.ToString(CultureInfo.InvariantCulture) + ")")] },
                    sessions.Count > 1
                        ? new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _sessions.Value = sessions.Where(s => s.Current).ToList();
                                _notice.Value = "Signed out of all other devices";
                            },
                            Children = [new UIText("Sign out others")],
                        }
                        : new Span(),
                ],
            },
        };

        foreach (var sess in sessions)
        {
            string sid = sess.Id;
            sessionRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border-subtle py-2.5 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5",
                        Children =
                        [
                            BlockParts.Glyph(sess.Device.Contains("iPhone", StringComparison.Ordinal) ? ArcIcons.Smartphone : ArcIcons.Laptop, "size-4 text-secondary"),
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2",
                                        Children =
                                        [
                                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(sess.Device)] },
                                            sess.Current ? new Badge { Key = "cur-" + sid, Variant = BadgeVariant.Success, Children = [new UIText("Current")] } : new Span(),
                                        ],
                                    },
                                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(sess.Location + " · " + sess.LastSeen)] },
                                ],
                            },
                        ],
                    },
                    !sess.Current
                        ? new ArcButton
                        {
                            Key = "so-" + sid,
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _sessions.Value = sessions.Where(x => !string.Equals(x.Id, sid, StringComparison.Ordinal)).ToList();
                                _notice.Value = "Signed out " + sess.Device;
                            },
                            Children = [BlockParts.Glyph(ArcIcons.LogOut, "size-3.5"), new UIText("Sign out")],
                        }
                        : new Span(),
                ],
            });
        }

        var body = new NodeList
        {
            header,
            checkup,
            new Div { Class = "border-b border-border-subtle px-5 py-4", Children = pwdSection },
            twoFaRow,
            new Div { Class = "px-5 py-4 flex flex-col", Children = sessionRows },
        };

        if (!string.IsNullOrEmpty(_notice.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-secondary",
                Children = [new UIText(_notice.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-security-settings", Class, Rest, body);
    }
}
