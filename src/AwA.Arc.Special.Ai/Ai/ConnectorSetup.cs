using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Connection lifecycle state for one app in <see cref="ConnectorSetup"/>.</summary>
public enum ConnectorPhase
{
    Idle,
    Redirecting,
    Authorizing,
    Syncing,
    Connected,
    Failed,
    Disconnecting,
}

/// <summary>Neutral icon category for a connector app in <see cref="ConnectorSetup"/>.</summary>
public enum ConnectorMarkKind
{
    Chat,
    Code,
    Docs,
    Database,
    Cloud,
    Analytics,
    Issues,
}

/// <summary>One external app or tool integration listed inside <see cref="ConnectorSetup"/>.</summary>
public sealed record ConnectorApp(
    string Id,
    string Name,
    string Description,
    ConnectorMarkKind Kind,
    string? Account = null,
    IReadOnlyList<string>? Scopes = null);

/// <summary>
/// Searchable AI connector onboarding list: filter workspace apps, run multi-step OAuth connect flows
/// (Redirecting → Authorizing → Syncing → Connected), inspect plain-language permissions, or disconnect.
/// </summary>
public sealed partial class ConnectorSetup : Component
{
    private static readonly TimeSpan StageDelay = TimeSpan.FromMilliseconds(550);

    private static readonly ConnectorApp[] s_defaultApps =
    [
        new("git", "Code Host", "Repositories, pull requests, and release tags", ConnectorMarkKind.Code, "org/northwind", ["Read repositories & diffs", "Open draft pull requests"]),
        new("db", "Analytics Warehouse", "Read-only SQL views and schema catalog", ConnectorMarkKind.Database, "prod-readonly", ["Inspect table schemas", "Run read-only queries"]),
        new("issues", "Issue Tracker", "Project sprints, bugs, and triage queues", ConnectorMarkKind.Issues, "northwind-eng", ["Read issues & comments", "Create & label tickets"]),
        new("cloud", "Cloud Deploy", "Preview deployments and edge logs", ConnectorMarkKind.Cloud, "us-east-1", ["Read deployment logs", "Trigger preview builds"]),
    ];

    private readonly State<Dictionary<string, ConnectorPhase>> _phases =
        new(() => new Dictionary<string, ConnectorPhase>(StringComparer.Ordinal) { ["git"] = ConnectorPhase.Connected });
    private readonly State<string> _search = new("");
    private readonly State<string?> _expandedId = new((string?)null);

    private IDisposable? _timer;

    public string Title { get; set; } = "Connect your tools";
    public string Description { get; set; } = "Grant read and action permissions so your assistant can work across your stack.";
    public IReadOnlyList<ConnectorApp>? Connectors { get; set; }
    public bool IsSearchable { get; set; } = true;
    public Action<ConnectorApp>? OnConnected { get; set; }
    public Action<ConnectorApp>? OnDisconnected { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SetPhase(string id, ConnectorPhase phase)
    {
        var map = new Dictionary<string, ConnectorPhase>(_phases.Peek(), StringComparer.Ordinal)
        {
            [id] = phase,
        };
        _phases.Value = map;
    }

    private void ConnectApp(ConnectorApp app)
    {
        StopTimer();
        SetPhase(app.Id, ConnectorPhase.Redirecting);
        if (Root?.Clock is not { } clock)
        {
            SetPhase(app.Id, ConnectorPhase.Connected);
            OnConnected?.Invoke(app);
            return;
        }

        _timer = clock.Schedule(StageDelay, () =>
        {
            _timer = null;
            if (!IsMounted) return;
            SetPhase(app.Id, ConnectorPhase.Authorizing);
            _timer = clock.Schedule(StageDelay, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                SetPhase(app.Id, ConnectorPhase.Syncing);
                _timer = clock.Schedule(StageDelay, () =>
                {
                    _timer = null;
                    if (!IsMounted) return;
                    SetPhase(app.Id, ConnectorPhase.Connected);
                    OnConnected?.Invoke(app);
                });
            });
        });
    }

    private void DisconnectApp(ConnectorApp app)
    {
        SetPhase(app.Id, ConnectorPhase.Idle);
        if (string.Equals(_expandedId.Peek(), app.Id, StringComparison.Ordinal))
        {
            _expandedId.Value = null;
        }
        OnDisconnected?.Invoke(app);
    }

    protected override Node Build()
    {
        var apps = Connectors is { Count: > 0 } c ? c : s_defaultApps;
        var phases = _phases.Value;
        string search = _search.Value;
        string? expandedId = _expandedId.Value;

        int connectedCount = 0;
        for (int i = 0; i < apps.Count; i++)
        {
            if (phases.TryGetValue(apps[i].Id, out var p) && p == ConnectorPhase.Connected) connectedCount++;
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-start justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5 min-w-0",
                    Children =
                    [
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(Description) { Class = "text-xs text-muted" },
                    ],
                },
                new Span(FormattableString.Invariant($"{connectedCount}/{apps.Count} connected"))
                {
                    Class = "rounded-pill bg-surface-muted px-2.5 py-0.5 text-[11px] font-medium text-secondary tabular-nums shrink-0",
                },
            ],
        };

        var rootChildren = new NodeList { header };

        if (IsSearchable)
        {
            var searchInput = new UIInput
            {
                Value = search,
                Placeholder = "Filter integrations...",
                Class = "h-8 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => _search.Value = e.Value,
            };
            searchInput.Attributes["data-slot"] = "arc-connector-setup-search";

            rootChildren.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-border bg-surface-muted/35 px-2.5",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0"),
                    searchInput,
                ],
            });
        }

        string q = search.Trim();
        var rowNodes = new NodeList(apps.Count);
        for (int i = 0; i < apps.Count; i++)
        {
            var app = apps[i];
            if (q.Length > 0
                && !app.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !app.Description.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var phase = phases.TryGetValue(app.Id, out var p) ? p : ConnectorPhase.Idle;
            bool isConnected = phase == ConnectorPhase.Connected;
            bool isBusy = phase is ConnectorPhase.Redirecting or ConnectorPhase.Authorizing or ConnectorPhase.Syncing;
            bool isExpanded = isConnected && string.Equals(expandedId, app.Id, StringComparison.Ordinal);

            var iconGlyph = app.Kind switch
            {
                ConnectorMarkKind.Code => ArcIcons.GitBranch,
                ConnectorMarkKind.Database => ArcIcons.Database,
                ConnectorMarkKind.Cloud => ArcIcons.Cloud,
                ConnectorMarkKind.Analytics => ArcIcons.ChartBar,
                ConnectorMarkKind.Issues => ArcIcons.CircleDot,
                ConnectorMarkKind.Docs => ArcIcons.Layers,
                _ => ArcIcons.Link,
            };

            string subtitle = phase switch
            {
                ConnectorPhase.Redirecting => "Opening sign-in window...",
                ConnectorPhase.Authorizing => "Waiting for OAuth approval...",
                ConnectorPhase.Syncing => "Syncing metadata...",
                ConnectorPhase.Connected => !string.IsNullOrEmpty(app.Account) ? "Connected · " + app.Account : "Connected",
                ConnectorPhase.Failed => "Connection failed · Try again",
                _ => app.Description,
            };

            var rightNodes = new NodeList();
            if (isConnected)
            {
                var scopesBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-success/30 bg-success-subtle px-2.5 text-[11px] font-medium text-success cursor-pointer",
                    OnClick = _ => _expandedId.Value = isExpanded ? null : app.Id,
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3"),
                        new UIText("Connected"),
                        ArcSpecialAiParts.Glyph(isExpanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3"),
                    ],
                };
                scopesBtn.Attributes["type"] = "button";
                scopesBtn.Attributes["data-slot"] = "arc-connector-setup-connected";
                rightNodes.Add(scopesBtn);
            }
            else if (isBusy)
            {
                rightNodes.Add(new Span
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-pill bg-accent-subtle px-2.5 text-[11px] font-medium text-accent arc-ai-pulse",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle, "size-3"), new UIText(phase.ToString())],
                });
            }
            else
            {
                var connBtn = new UIButton("Connect")
                {
                    Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                    OnClick = _ => ConnectApp(app),
                };
                connBtn.Attributes["type"] = "button";
                connBtn.Attributes["data-slot"] = "arc-connector-setup-connect";
                rightNodes.Add(connBtn);
            }

            var itemChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex size-8 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface text-secondary",
                                    Children = [ArcSpecialAiParts.Glyph(iconGlyph, "size-4")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new UIText(app.Name) { Class = "truncate text-xs font-semibold text-foreground" },
                                        new UIText(subtitle)
                                        {
                                            Class = ArcSpecialAiParts.Cn("truncate text-[11px]", isBusy ? "text-accent" : "text-muted"),
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 shrink-0", Children = rightNodes },
                    ],
                },
            };

            if (isExpanded)
            {
                var scopeList = new NodeList();
                if (app.Scopes is { Count: > 0 } scopes)
                {
                    for (int s = 0; s < scopes.Count; s++)
                    {
                        scopeList.Add(new Div
                        {
                            Key = "sc-" + s.ToString(CultureInfo.InvariantCulture),
                            Class = "flex items-center gap-1.5 text-[11px] text-secondary",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Key, "size-3 text-muted"), new UIText(scopes[s])],
                        });
                    }
                }
                var discBtn = new UIButton("Disconnect")
                {
                    Class = "mt-2 self-start rounded-control border border-danger/30 bg-danger-subtle px-2.5 py-1 text-[11px] font-medium text-danger hover:bg-danger hover:text-accent-foreground transition-colors cursor-pointer",
                    OnClick = _ => DisconnectApp(app),
                };
                discBtn.Attributes["type"] = "button";
                discBtn.Attributes["data-slot"] = "arc-connector-setup-disconnect";

                itemChildren.Add(new Div
                {
                    Class = "mt-2 flex flex-col gap-1 border-t border-border-subtle pt-2",
                    Children =
                    [
                        new UIText("Granted permissions") { Class = "text-[10px] font-semibold uppercase tracking-wider text-muted" },
                        new Div { Class = "flex flex-col gap-1", Children = scopeList },
                        discBtn,
                    ],
                });
            }

            var row = new Div
            {
                Key = app.Id,
                Class = "flex flex-col rounded-panel border border-border-subtle bg-surface-muted/30 px-3 py-2.5",
                Children = itemChildren,
            };
            row.Attributes["data-slot"] = "arc-connector-setup-row";
            rowNodes.Add(row);
        }

        rootChildren.Add(new Div { Class = "flex flex-col gap-2", Children = rowNodes });

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-connector-setup",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }
}
