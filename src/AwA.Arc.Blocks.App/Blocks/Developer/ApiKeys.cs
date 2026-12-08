using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>API key manager with in-place Create key form, one-time secret reveal + CopyButton, expandable usage details, and HoldToConfirm revoke.</summary>
public sealed partial class ApiKeys : Component
{
    public sealed record ApiKeyEntry(
        string Id,
        string Name,
        string Prefix,
        string Scope,
        string LastUsed,
        int Requests24h,
        double ErrorRatePct,
        string CreatedAt);

    private readonly State<List<ApiKeyEntry>> _keys = new(DefaultKeys());
    private readonly State<bool> _creating = new(false);
    private readonly State<string> _newName = new("");
    private readonly State<string> _newScope = new("read-write");
    private readonly State<string?> _revealedSecret = new((string?)null);
    private readonly State<string?> _expandedId = new("k1");
    private readonly State<string?> _notice = new((string?)null);
    private int _seq = 4;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<ApiKeyEntry> DefaultKeys() =>
    [
        new("k1", "Production Edge Worker", "arc_live_94f2", "Full access", "2m ago", 48_920, 0.08, "Jan 14, 2026"),
        new("k2", "CI/CD Release Pipeline", "arc_live_31c8", "Deployments", "1h ago", 1_420, 0.00, "Feb 03, 2026"),
        new("k3", "Analytics Sync (Read-only)", "arc_live_77b0", "Read-only", "5h ago", 12_310, 0.14, "Mar 19, 2026"),
    ];

    protected override Node Build()
    {
        var keys = _keys.Value;
        bool creating = _creating.Value;
        string? secret = _revealedSecret.Value;
        string? expanded = _expandedId.Value;

        var header = BlockParts.HeaderBar(
            "API keys",
            keys.Count.ToString(CultureInfo.InvariantCulture) + " active tokens · Scoped per environment",
            new ArcButton
            {
                Variant = creating ? ButtonVariant.Secondary : ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => _creating.Value = !creating,
                Children = [BlockParts.Glyph(creating ? ArcIcons.X : ArcIcons.Plus, "size-3.5"), new UIText(creating ? "Close" : "Create key")],
            },
            ArcIcons.Key);

        var body = new NodeList { header };

        // In-place Create Key form
        if (creating)
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-3 border-b border-border-subtle bg-surface-muted/40 p-5",
                Children =
                [
                    new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("New API key")] },
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-3 gap-3 items-end",
                        Children =
                        [
                            new Div
                            {
                                Class = "sm:col-span-2",
                                Children =
                                [
                                    AppBlockHelpers.FieldLabel("Key name", new ArcInput
                                    {
                                        Value = _newName.Value,
                                        ValueChanged = v => _newName.Value = v,
                                        Placeholder = "e.g. Staging Webhook Worker",
                                        Size = ControlSize.Small,
                                    }),
                                ],
                            },
                            AppBlockHelpers.FieldLabel("Scope", new ArcSelect
                            {
                                Value = _newScope.Value,
                                ValueChanged = v => _newScope.Value = v,
                                Size = ControlSize.Small,
                                Options =
                                [
                                    new("read-write", "Full access"),
                                    new("read-only", "Read-only"),
                                    new("deploy", "Deployments"),
                                ],
                            }),
                        ],
                    },
                    new Div
                    {
                        Class = "flex justify-end gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _creating.Value = false,
                                Children = [new UIText("Cancel")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => CreateKey(),
                                Children = [BlockParts.Glyph(ArcIcons.Key, "size-3.5"), new UIText("Generate secret")],
                            },
                        ],
                    },
                ],
            });
        }

        // One-time secret reveal banner
        if (!string.IsNullOrEmpty(secret))
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-2.5 border-b border-border-subtle bg-warning-subtle/40 px-5 py-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 text-xs font-semibold text-warning",
                                Children = [BlockParts.Glyph(ArcIcons.TriangleAlert, "size-4"), new UIText("Copy your new secret now — it will not be shown again")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _revealedSecret.Value = null,
                                Children = [new UIText("Dismiss")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 rounded-control border border-border bg-surface px-3 py-2 flex-wrap",
                        Children =
                        [
                            new Span { Class = "font-mono text-xs font-semibold text-foreground break-all", Children = [new UIText(secret)] },
                            new CopyButton { Text = secret, Label = "Copy secret", CopiedLabel = "Copied" },
                        ],
                    },
                ],
            });
        }

        // Key rows
        var rows = new NodeList();
        if (keys.Count == 0)
        {
            rows.Add(new EmptyState
            {
                Icon = ArcIcons.Key,
                Title = "No API keys",
                Description = "Generate an API key to authenticate backend requests.",
                ActionLabel = "Create key",
                OnAction = () => _creating.Value = true,
                Class = "py-8",
            });
        }
        else
        {
            foreach (var k in keys)
            {
                string kid = k.Id;
                bool isExpanded = string.Equals(expanded, kid, StringComparison.Ordinal);

                var topRow = new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3 min-w-0 flex-1",
                            Children =
                            [
                                new UIButton
                                {
                                    Class = "inline-flex size-7 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                                    OnClick = _ => _expandedId.Value = isExpanded ? null : kid,
                                    Children = [BlockParts.Glyph(isExpanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-4")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2 flex-wrap",
                                            Children =
                                            [
                                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(k.Name)] },
                                                new Badge { Key = "scope-" + kid, Variant = BadgeVariant.Default, Children = [new UIText(k.Scope)] },
                                            ],
                                        },
                                        new Span
                                        {
                                            Class = "font-mono text-xs text-muted",
                                            Children = [new UIText(k.Prefix + "•••••••• · Last used " + k.LastUsed)],
                                        },
                                    ],
                                },
                            ],
                        },
                        new HoldToConfirm
                        {
                            Key = "revoke-" + kid,
                            Label = "Hold to revoke",
                            ConfirmingLabel = "Revoking...",
                            ConfirmedLabel = "Revoked",
                            Variant = ButtonVariant.Danger,
                            Size = ControlSize.Small,
                            Icon = ArcIcons.Trash2,
                            OnConfirm = () =>
                            {
                                _keys.Value = keys.Where(x => !string.Equals(x.Id, kid, StringComparison.Ordinal)).ToList();
                                _notice.Value = "Revoked key \"" + k.Name + "\"";
                            },
                        },
                    ],
                };

                var rowChildren = new NodeList { topRow };
                if (isExpanded)
                {
                    rowChildren.Add(new Div
                    {
                        Class = "mt-3 ml-10 grid grid-cols-1 sm:grid-cols-3 gap-2.5",
                        Children =
                        [
                            BlockParts.KpiTile("Requests (24h)", AppBlockHelpers.FormatInt(k.Requests24h)),
                            BlockParts.KpiTile("Error rate", k.ErrorRatePct.ToString("0.00", CultureInfo.InvariantCulture) + "%", positive: k.ErrorRatePct < 0.5),
                            BlockParts.KpiTile("Created", k.CreatedAt),
                        ],
                    });
                }

                rows.Add(new Div
                {
                    Class = "border-b border-border-subtle px-5 py-3.5 last:border-b-0",
                    Children = rowChildren,
                });
            }
        }

        body.Add(new Div { Class = "flex flex-col", Children = rows });

        if (!string.IsNullOrEmpty(_notice.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-secondary",
                Children = [new UIText(_notice.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-api-keys", Class, Rest, body);
    }

    private void CreateKey()
    {
        string name = string.IsNullOrWhiteSpace(_newName.Value) ? "Untitled API Key" : _newName.Value.Trim();
        string scopeLabel = _newScope.Value switch
        {
            "read-only" => "Read-only",
            "deploy" => "Deployments",
            _ => "Full access",
        };
        int idNum = ++_seq;
        string suffix = (1000 + idNum * 137).ToString("x4", CultureInfo.InvariantCulture);
        string prefix = "arc_live_" + suffix;
        string fullSecret = prefix + "_9f2a8c4e1b7d6035a2f9";

        var entry = new ApiKeyEntry("k" + idNum.ToString(CultureInfo.InvariantCulture), name, prefix, scopeLabel, "Just now", 0, 0.0, "Today");
        var next = new List<ApiKeyEntry>(_keys.Value.Count + 1) { entry };
        next.AddRange(_keys.Value);
        _keys.Value = next;
        _revealedSecret.Value = fullSecret;
        _expandedId.Value = entry.Id;
        _newName.Value = "";
        _creating.Value = false;
        _notice.Value = "Created API key \"" + name + "\"";
    }
}
