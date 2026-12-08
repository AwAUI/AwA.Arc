using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>App integrations directory with search, counted category filters, Connect/Connected/Retry pills, and inspector panel.</summary>
public sealed partial class Integrations : Component
{
    public enum IntegrationStatus { Disconnected, Connected, Error }

    public sealed record IntegrationApp(
        string Id,
        string Name,
        string Category,
        string Description,
        IntegrationStatus Status,
        string SyncFrequency,
        string[] Permissions,
        SvgDocument Icon);

    private readonly State<List<IntegrationApp>> _apps = new(DefaultApps());
    private readonly State<string> _query = new("");
    private readonly State<string> _category = new("All");
    private readonly State<string?> _inspectId = new("github");
    private readonly State<string?> _notice = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<IntegrationApp> DefaultApps() =>
    [
        new("github", "GitHub", "Developer", "Sync pull requests, commit checks, and release tags.", IntegrationStatus.Connected, "Real-time", ["repo:status", "pull_requests:read", "deployments:write"], ArcIcons.GitBranch),
        new("slack", "Slack", "Messaging", "Route alerts, approvals, and digests into team channels.", IntegrationStatus.Connected, "Real-time", ["chat:write", "channels:read"], ArcIcons.MessageSquare),
        new("stripe", "Stripe", "Billing", "Streamline subscriptions, invoices, and usage overages.", IntegrationStatus.Error, "Every 15m", ["invoices:read", "customers:read"], ArcIcons.CreditCard),
        new("linear", "Linear", "Productivity", "Two-way issue linking and sprint status sync.", IntegrationStatus.Disconnected, "Every 5m", ["issues:write", "projects:read"], ArcIcons.Layers),
        new("datadog", "Datadog", "Monitoring", "Forward latency metrics and uptime monitors.", IntegrationStatus.Disconnected, "Every 1m", ["metrics:write", "events:write"], ArcIcons.Activity),
        new("postgres", "Postgres Warehouse", "Data", "Mirror workspace analytics tables on a schedule.", IntegrationStatus.Connected, "Hourly", ["warehouse:write"], ArcIcons.Database),
    ];

    protected override Node Build()
    {
        var apps = _apps.Value;
        string query = _query.Value.Trim();
        string category = _category.Value;

        var queryMatched = apps.Where(a =>
            string.IsNullOrEmpty(query) ||
            a.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            a.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            a.Category.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        var filtered = queryMatched
            .Where(a => string.Equals(category, "All", StringComparison.Ordinal) || string.Equals(a.Category, category, StringComparison.Ordinal))
            .ToList();

        var inspected = apps.FirstOrDefault(a => string.Equals(a.Id, _inspectId.Value, StringComparison.Ordinal));

        var header = BlockParts.HeaderBar(
            "Integrations",
            apps.Count(a => a.Status == IntegrationStatus.Connected).ToString(CultureInfo.InvariantCulture) + " connected · Extend your workspace with external apps",
            new SearchField
            {
                Value = _query.Value,
                ValueChanged = v => _query.Value = v,
                Placeholder = "Search apps...",
                Size = ControlSize.Small,
                Class = "w-56",
            },
            ArcIcons.Layers3);

        string[] cats = ["All", "Developer", "Messaging", "Billing", "Productivity", "Monitoring", "Data"];
        var catPills = new NodeList();
        foreach (string c in cats)
        {
            string cat = c;
            int cnt = string.Equals(cat, "All", StringComparison.Ordinal)
                ? queryMatched.Count
                : queryMatched.Count(a => string.Equals(a.Category, cat, StringComparison.Ordinal));
            catPills.Add(BlockParts.PillButton(cat, string.Equals(category, cat, StringComparison.Ordinal), () => _category.Value = cat, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        var cards = new NodeList();
        foreach (var app in filtered)
        {
            string aid = app.Id;
            bool isSelected = inspected is not null && string.Equals(inspected.Id, aid, StringComparison.Ordinal);

            string btnLabel = app.Status switch
            {
                IntegrationStatus.Connected => "Connected",
                IntegrationStatus.Error => "Retry",
                _ => "Connect",
            };
            var btnVariant = app.Status switch
            {
                IntegrationStatus.Connected => ButtonVariant.Secondary,
                IntegrationStatus.Error => ButtonVariant.Danger,
                _ => ButtonVariant.Primary,
            };

            cards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex flex-col justify-between gap-3 rounded-panel border p-4 cursor-pointer",
                    isSelected ? "border-accent bg-accent-subtle/20" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _inspectId.Value = aid,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2.5",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex size-9 items-center justify-center rounded-control border border-border bg-surface-muted text-foreground",
                                        Children = [BlockParts.Glyph(app.Icon, "size-4")],
                                    },
                                    new Div
                                    {
                                        Class = "flex flex-col",
                                        Children =
                                        [
                                            new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(app.Name)] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(app.Category)] },
                                        ],
                                    },
                                ],
                            },
                            new ArcButton
                            {
                                Key = "act-" + aid,
                                Variant = btnVariant,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _inspectId.Value = aid;
                                    if (app.Status != IntegrationStatus.Connected)
                                    {
                                        UpdateStatus(aid, IntegrationStatus.Connected);
                                        _notice.Value = "Connected " + app.Name;
                                    }
                                },
                                Children = [new UIText(btnLabel)],
                            },
                        ],
                    },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(app.Description)] },
                ],
            });
        }

        Node inspector = inspected is null
            ? new Div { Class = "rounded-panel border border-dashed border-border p-6 text-xs text-muted text-center", Children = [new UIText("Select an integration to configure.")] }
            : BuildInspector(inspected);

        var grid = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-5 gap-4 p-5",
            Children =
            [
                new Div { Class = "lg:col-span-3 grid grid-cols-1 sm:grid-cols-2 gap-3 content-start", Children = cards },
                new Div { Class = "lg:col-span-2", Children = [inspector] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-integrations",
            Class,
            Rest,
            [
                header,
                new Div { Class = "flex items-center gap-1.5 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3", Children = catPills },
                grid,
                new BlockAnnouncer { Message = _notice.Value },
            ]);
    }

    private Div BuildInspector(IntegrationApp app)
    {
        string aid = app.Id;
        var permNodes = new NodeList();
        for (int i = 0; i < app.Permissions.Length; i++)
        {
            permNodes.Add(new Badge
            {
                Key = "perm-" + aid + "-" + i.ToString(CultureInfo.InvariantCulture),
                Variant = BadgeVariant.Default,
                Children = [new Span { Class = "font-mono text-[11px]", Children = [new UIText(app.Permissions[i])] }],
            });
        }

        var statusBadge = app.Status switch
        {
            IntegrationStatus.Connected => new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Connected")] },
            IntegrationStatus.Error => new Badge { Variant = BadgeVariant.Danger, ShowDot = true, Children = [new UIText("Sync error")] },
            _ => new Badge { Variant = BadgeVariant.Default, Children = [new UIText("Not connected")] },
        };

        var children = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children = [BlockParts.Glyph(app.Icon, "size-4 text-accent"), new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(app.Name)] }],
                    },
                    statusBadge,
                ],
            },
            new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(app.Description)] },
            AppBlockHelpers.FieldLabel("Sync frequency", new ArcSelect
            {
                Value = app.SyncFrequency,
                ValueChanged = v =>
                {
                    _apps.Value = _apps.Value.Select(a => string.Equals(a.Id, aid, StringComparison.Ordinal) ? a with { SyncFrequency = v } : a).ToList();
                    _notice.Value = app.Name + " sync set to " + v;
                },
                Size = ControlSize.Small,
                Options =
                [
                    new("Real-time", "Real-time webhook"),
                    new("Every 1m", "Every 1 minute"),
                    new("Every 5m", "Every 5 minutes"),
                    new("Every 15m", "Every 15 minutes"),
                    new("Hourly", "Hourly"),
                ],
            }),
            new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Granted scopes")] },
                    new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = permNodes },
                ],
            },
        };

        if (app.Status == IntegrationStatus.Connected)
        {
            children.Add(new Div
            {
                Class = "pt-2 border-t border-border-subtle flex justify-end",
                Children =
                [
                    new HoldToConfirm
                    {
                        Label = "Hold to disconnect",
                        ConfirmingLabel = "Disconnecting...",
                        ConfirmedLabel = "Disconnected",
                        Variant = ButtonVariant.Danger,
                        Size = ControlSize.Small,
                        OnConfirm = () =>
                        {
                            UpdateStatus(aid, IntegrationStatus.Disconnected);
                            _notice.Value = "Disconnected " + app.Name;
                        },
                    },
                ],
            });
        }
        else
        {
            children.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                Class = "w-full",
                OnClick = _ =>
                {
                    UpdateStatus(aid, IntegrationStatus.Connected);
                    _notice.Value = "Connected " + app.Name;
                },
                Children = [new UIText(app.Status == IntegrationStatus.Error ? "Reconnect " + app.Name : "Connect " + app.Name)],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-3.5 rounded-panel border border-border bg-surface-raised p-4",
            Children = children,
        };
    }

    private void UpdateStatus(string aid, IntegrationStatus status)
    {
        _apps.Value = _apps.Value.Select(a => string.Equals(a.Id, aid, StringComparison.Ordinal) ? a with { Status = status } : a).ToList();
    }
}
