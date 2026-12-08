using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Model Context Protocol (MCP) tool server manager with live health badges, per-tool switches, error logs, and URL/command add form.</summary>
public sealed partial class McpServers : Component
{
    private enum ServerHealth { Connected, Degraded, Error }

    private sealed class McpToolEntry
    {
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public bool Enabled { get; set; } = true;
    }

    private sealed class McpServerEntry
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public string Transport { get; init; } = "URL";
        public string Endpoint { get; init; } = "";
        public ServerHealth Health { get; set; }
        public int LatencyMs { get; set; }
        public string? ErrorLog { get; set; }
        public List<McpToolEntry> Tools { get; init; } = [];
    }

    private readonly List<McpServerEntry> _servers =
    [
        new()
        {
            Id = "mcp-1",
            Name = "GitHub Enterprise",
            Transport = "URL",
            Endpoint = "https://mcp.internal.arc.dev/github",
            Health = ServerHealth.Connected,
            LatencyMs = 84,
            Tools =
            [
                new() { Name = "list_pull_requests", Description = "Search open & merged PRs", Enabled = true },
                new() { Name = "get_file_contents", Description = "Read files by ref", Enabled = true },
                new() { Name = "create_issue_comment", Description = "Post automated comments", Enabled = false },
            ],
        },
        new()
        {
            Id = "mcp-2",
            Name = "Postgres Read Replica",
            Transport = "Command",
            Endpoint = "npx -y @arc/mcp-postgres --readonly",
            Health = ServerHealth.Degraded,
            LatencyMs = 460,
            ErrorLog = "[WARN 14:21:08] Connection pool saturated (9/10); query latency elevated.",
            Tools =
            [
                new() { Name = "describe_schema", Description = "Inspect tables and indexes", Enabled = true },
                new() { Name = "run_readonly_query", Description = "Execute SELECT statements", Enabled = true },
            ],
        },
        new()
        {
            Id = "mcp-3",
            Name = "Linear Issue Tracker",
            Transport = "URL",
            Endpoint = "https://mcp.linear.app/sse",
            Health = ServerHealth.Error,
            LatencyMs = 0,
            ErrorLog = "[ERR 14:22:19] HTTP 401 Unauthorized — OAuth token expired 18m ago. Re-authenticate or rotate token.",
            Tools =
            [
                new() { Name = "search_issues", Description = "Find issues by team & label", Enabled = true },
                new() { Name = "update_issue_state", Description = "Move ticket state", Enabled = false },
            ],
        },
    ];

    private readonly State<bool> _showAddForm = new(false);
    private readonly State<string> _newName = new("");
    private readonly State<string> _newTransport = new("URL");
    private readonly State<string> _newEndpoint = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        bool showAdd = _showAddForm.Value;
        string transport = _newTransport.Value;

        int connectedCount = _servers.Count(s => s.Health == ServerHealth.Connected);

        var serverCards = new NodeList();
        foreach (var srv in _servers)
        {
            var badgeVar = srv.Health switch
            {
                ServerHealth.Connected => BadgeVariant.Success,
                ServerHealth.Degraded => BadgeVariant.Warning,
                _ => BadgeVariant.Danger,
            };

            var toolRows = new NodeList();
            foreach (var tool in srv.Tools)
            {
                var t = tool;
                toolRows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 rounded-control border border-border-subtle bg-surface px-3 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "font-mono text-xs font-medium text-foreground", Children = [new UIText(t.Name)] },
                                new Span { Class = "text-[11px] text-muted", Children = [new UIText(t.Description)] },
                            ],
                        },
                        new Switch
                        {
                            Key = srv.Id + "-" + t.Name,
                            Checked = t.Enabled,
                            CheckedChanged = val =>
                            {
                                t.Enabled = val;
                                _announcement.Value = $"{t.Name} {(val ? "enabled" : "disabled")}.";
                                _revision.Value = _revision.Peek() + 1;
                            },
                        },
                    ],
                });
            }

            var cardChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-start justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 flex-wrap",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(srv.Name)] },
                                        new Badge { Key = srv.Id + "-health", Variant = badgeVar, ShowDot = true, Children = [new UIText(srv.Health.ToString())] },
                                        new Badge { Key = srv.Id + "-tx", Variant = BadgeVariant.Outline, Children = [new UIText(srv.Transport)] },
                                    ],
                                },
                                new Span { Class = "font-mono text-[11px] text-secondary truncate", Children = [new UIText(srv.Endpoint)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                .. (srv.LatencyMs > 0
                                    ? new Node[] { new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText($"{srv.LatencyMs} ms")] } }
                                    : Array.Empty<Node>()),
                                .. (srv.Health != ServerHealth.Connected
                                    ? new Node[]
                                    {
                                        new ArcButton
                                        {
                                            Key = srv.Id + "-reconn",
                                            Variant = ButtonVariant.Secondary,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                srv.Health = ServerHealth.Connected;
                                                srv.LatencyMs = 92;
                                                srv.ErrorLog = null;
                                                _announcement.Value = $"Reconnected {srv.Name}.";
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5 mr-1"), new UIText("Reconnect")],
                                        },
                                    }
                                    : Array.Empty<Node>()),
                            ],
                        },
                    ],
                },
            };

            if (!string.IsNullOrEmpty(srv.ErrorLog))
            {
                cardChildren.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "rounded-control border px-3 py-2 font-mono text-[11px] leading-relaxed",
                        srv.Health == ServerHealth.Error
                            ? "border-danger/30 bg-danger-subtle text-danger"
                            : "border-warning/30 bg-warning-subtle text-warning"),
                    Children = [new UIText(srv.ErrorLog)],
                });
            }

            cardChildren.Add(new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-2", Children = toolRows });

            serverCards.Add(new Div
            {
                Class = "arc-ai-card flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children = cardChildren,
            });
        }

        var bodyChildren = new NodeList();
        if (showAdd)
        {
            bodyChildren.Add(new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-accent/40 bg-accent-subtle/20 p-4",
                Children =
                [
                    AiBlockParts.SectionHeading("Add MCP server", transport + " transport"),
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            BlockParts.PillButton("URL (SSE / HTTP)", transport == "URL", () => _newTransport.Value = "URL"),
                            BlockParts.PillButton("Command (stdio)", transport == "Command", () => _newTransport.Value = "Command"),
                        ],
                    },
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-2.5",
                        Children =
                        [
                            new Input
                            {
                                Value = _newName.Value,
                                ValueChanged = v => _newName.Value = v,
                                Placeholder = "Server name (e.g. Stripe MCP)",
                                Size = ControlSize.Small,
                            },
                            new Input
                            {
                                Value = _newEndpoint.Value,
                                ValueChanged = v => _newEndpoint.Value = v,
                                Placeholder = transport == "URL" ? "https://mcp.example.com/sse" : "npx -y @org/mcp-server",
                                Size = ControlSize.Small,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-end gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _showAddForm.Value = false,
                                Children = [new UIText("Cancel")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    string nm = string.IsNullOrWhiteSpace(_newName.Peek()) ? "Custom MCP Server" : _newName.Peek().Trim();
                                    string ep = string.IsNullOrWhiteSpace(_newEndpoint.Peek())
                                        ? (transport == "URL" ? "https://mcp.custom.dev/sse" : "npx -y @arc/mcp-custom")
                                        : _newEndpoint.Peek().Trim();
                                    _servers.Insert(0, new()
                                    {
                                        Id = BlockParts.NextId("mcp"),
                                        Name = nm,
                                        Transport = transport,
                                        Endpoint = ep,
                                        Health = ServerHealth.Connected,
                                        LatencyMs = 68,
                                        Tools = [new() { Name = "health_ping", Description = "Verify server connection", Enabled = true }],
                                    });
                                    _newName.Value = "";
                                    _newEndpoint.Value = "";
                                    _showAddForm.Value = false;
                                    _announcement.Value = $"Added MCP server {nm}.";
                                    _revision.Value = _revision.Peek() + 1;
                                },
                                Children = [new UIText("Connect server")],
                            },
                        ],
                    },
                ],
            });
        }

        foreach (var card in serverCards) bodyChildren.Add(card);

        return BlockParts.Shell(
            "arc-block-mcp-servers",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "MCP servers",
                    $"{connectedCount} of {_servers.Count} tool servers connected",
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => _showAddForm.Value = !showAdd,
                        Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5 mr-1"), new UIText("Add server")],
                    },
                    ArcIcons.Server),
                new Div { Class = "flex flex-col gap-3 p-5", Children = bodyChildren },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
