using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Task item visible at depth 3 inside <see cref="SemanticZoom"/>.</summary>
public sealed record SemanticTask(string Id, string Title, string Assignee, string Status, int Points);

/// <summary>Project node visible at depth 2 inside <see cref="SemanticZoom"/>.</summary>
public sealed record SemanticProject(string Id, string Name, string Lead, int ProgressPct, IReadOnlyList<SemanticTask> Tasks);

/// <summary>Organization team cluster visible at depth 1 inside <see cref="SemanticZoom"/>.</summary>
public sealed record SemanticTeam(string Id, string Name, string Mission, int Headcount, int Velocity, int ColorIndex, IReadOnlyList<SemanticProject> Projects);

/// <summary>
/// Multi-level organization map zooming across 3 semantic depths
/// (Organization/Teams → Projects → Tasks) with zoom slider &amp; step buttons,
/// breadcrumb trail, minimap overview, guided tour toggle, and live in-view metrics.
/// </summary>
public sealed partial class SemanticZoom : Component
{
    private readonly State<double> _zoomPct = new(24.0);
    private readonly State<string> _selectedTeamId = new("platform");
    private readonly State<string> _selectedProjectId = new("p-runtime");
    private readonly State<bool> _tourActive = new(false);
    private readonly State<int> _tourStep = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _minimapRef = new();
    private Action<DrawingSurfacePaintContext>? _minimapPaintDelegate;
    private IReadOnlyList<SemanticTeam> _lastTeams = Array.Empty<SemanticTeam>();
    private int _lastActiveTeamIdx;
    private int _lastDepth;
    private int _minimapPaintVersion;
    private IDisposable? _tourTimer;

    internal int MinimapPaintCount { get; private set; }

    public string Title { get; set; } = "Semantic organization zoom";
    public string Subtitle { get; set; } = "Zoom smoothly through three semantic levels of detail: Teams → Projects → Tasks.";
    public IReadOnlyList<SemanticTeam> Teams { get; set; } = DefaultTeams;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTour();
    }

    private void StopTour()
    {
        _tourTimer?.Dispose();
        _tourTimer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var teams = Teams ?? Array.Empty<SemanticTeam>();
        if (teams.Count == 0)
        {
            return BlockParts.Shell("arc-block-semantic-zoom", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        double zoom = Math.Clamp(_zoomPct.Value, 0, 100);
        int depth = zoom < 38 ? 0 : (zoom < 72 ? 1 : 2);
        var activeTeam = teams.FirstOrDefault(t => string.Equals(t.Id, _selectedTeamId.Value, StringComparison.Ordinal)) ?? teams[0];
        var activeProject = activeTeam.Projects.FirstOrDefault(p => string.Equals(p.Id, _selectedProjectId.Value, StringComparison.Ordinal)) ?? activeTeam.Projects[0];
        bool tour = _tourActive.Value;

        UseEffect(() =>
        {
            StopTour();
            if (!tour || Root?.Clock is not { } clock) return null;

            void StepTour()
            {
                _tourTimer = clock.Schedule(TimeSpan.FromMilliseconds(1600), () =>
                {
                    _tourTimer = null;
                    if (!IsMounted || !_tourActive.Peek()) return;
                    int next = (_tourStep.Peek() + 1) % 3;
                    _tourStep.Value = next;
                    _zoomPct.Value = next switch { 0 => 20, 1 => 56, _ => 90 };
                    _announcement.Value = "Guided tour moved to " + DepthLabel(next);
                    StepTour();
                });
            }

            StepTour();
            return StopTour;
        }, tour);

        // Compute live in-view metrics for the current semantic depth
        int inViewTeams = depth == 0 ? teams.Count : 1;
        int inViewProjects = depth == 0 ? teams.Sum(t => t.Projects.Count) : (depth == 1 ? activeTeam.Projects.Count : 1);
        int inViewTasks = depth == 0
            ? teams.Sum(t => t.Projects.Sum(p => p.Tasks.Count))
            : (depth == 1 ? activeTeam.Projects.Sum(p => p.Tasks.Count) : activeProject.Tasks.Count);

        var trailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                BlockParts.PillButton(tour ? "Stop tour" : "Guided tour", tour, () =>
                {
                    _tourActive.Value = !tour;
                    _announcement.Value = !tour ? "Started semantic zoom guided tour." : "Stopped guided tour.";
                }, icon: tour ? ArcIcons.Pause : ArcIcons.Play),
                BlockParts.PillButton("−", false, () =>
                {
                    _tourActive.Value = false;
                    _zoomPct.Value = Math.Clamp(_zoomPct.Peek() - 34, 0, 100);
                }, icon: ArcIcons.ZoomOut),
                BlockParts.PillButton("+", false, () =>
                {
                    _tourActive.Value = false;
                    _zoomPct.Value = Math.Clamp(_zoomPct.Peek() + 34, 0, 100);
                }, icon: ArcIcons.ZoomIn),
            ],
        };

        // Breadcrumb trail
        var crumbs = new NodeList
        {
            BlockParts.PillButton("Organization", depth == 0, () =>
            {
                _tourActive.Value = false;
                _zoomPct.Value = 20;
            }),
        };
        if (depth >= 1)
        {
            crumbs.Add(new UIText("/") { Class = "text-xs text-muted" });
            crumbs.Add(BlockParts.PillButton(activeTeam.Name, depth == 1, () =>
            {
                _tourActive.Value = false;
                _zoomPct.Value = 56;
            }));
        }
        if (depth >= 2)
        {
            crumbs.Add(new UIText("/") { Class = "text-xs text-muted" });
            crumbs.Add(BlockParts.PillButton(activeProject.Name, true, () =>
            {
                _tourActive.Value = false;
                _zoomPct.Value = 90;
            }));
        }

        // Main semantic stage depending on zoom depth
        Node stageContent = depth switch
        {
            0 => BuildTeamsLevel(teams, activeTeam.Id),
            1 => BuildProjectsLevel(activeTeam, activeProject.Id),
            _ => BuildTasksLevel(activeTeam, activeProject),
        };

        // Minimap overview on retained DrawingSurface (clickable team selection, 0 PaintSurface!)
        int activeTeamIdx = 0;
        for (int i = 0; i < teams.Count; i++)
        {
            if (string.Equals(teams[i].Id, activeTeam.Id, StringComparison.Ordinal)) { activeTeamIdx = i; break; }
        }
        _lastTeams = teams;
        _lastActiveTeamIdx = activeTeamIdx;
        _lastDepth = depth;
        _minimapPaintVersion++;

        _minimapPaintDelegate ??= PaintMinimap;
        var minimapSurface = new DrawingSurface(_minimapPaintDelegate)
        {
            Ref = _minimapRef,
            Width = 220f,
            Height = 76f,
            PaintVersion = _minimapPaintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 76px;",
            Class = "block select-none",
        };
        minimapSurface.Attributes["data-slot"] = "arc-semantic-zoom-minimap";

        var minimap = new Div
        {
            Class = "w-full cursor-pointer select-none",
            OnPointerDown = OnMinimapPointerDown,
            Children = [minimapSurface],
        };

        var zoomFooter = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-[1fr_240px] items-center gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 text-xs",
                            Children =
                            [
                                new UIText("Zoom depth: " + DepthLabel(depth)) { Class = "font-semibold text-foreground" },
                                new UIText(zoom.ToString("0", CultureInfo.InvariantCulture) + "%") { Class = "text-secondary tabular-nums" },
                            ],
                        },
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = zoom,
                            ValueChanged = v =>
                            {
                                _tourActive.Value = false;
                                _zoomPct.Value = v;
                            },
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between text-[11px] text-muted",
                            Children = [new UIText("L1 · Teams"), new UIText("L2 · Projects"), new UIText("L3 · Tasks")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText("Minimap viewport") { Class = "text-[11px] font-medium text-secondary" },
                        minimap,
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-semantic-zoom",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Expand),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("Teams in view", inViewTeams.ToString(CultureInfo.InvariantCulture), DepthLabel(depth), null),
                                BlockParts.KpiTile("Projects in view", inViewProjects.ToString(CultureInfo.InvariantCulture), "Active initiatives", true),
                                BlockParts.KpiTile("Tasks in view", inViewTasks.ToString(CultureInfo.InvariantCulture), "Click any card to zoom deeper", null),
                            ],
                        },
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = crumbs },
                        stageContent,
                        zoomFooter,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private Node BuildTeamsLevel(IReadOnlyList<SemanticTeam> teams, string activeTeamId)
    {
        var cards = new NodeList(teams.Count);
        for (int i = 0; i < teams.Count; i++)
        {
            var t = teams[i];
            bool isSel = string.Equals(t.Id, activeTeamId, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(t.ColorIndex);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex flex-col gap-3 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _tourActive.Value = false;
                    _selectedTeamId.Value = t.Id;
                    _selectedProjectId.Value = t.Projects[0].Id;
                    _zoomPct.Value = 56;
                    _announcement.Value = "Zoomed into team " + t.Name;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Div { Class = "size-2.5 rounded-pill", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                                    new UIText(t.Name) { Class = "text-sm font-semibold text-foreground" },
                                ],
                            },
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText(t.Headcount.ToString(CultureInfo.InvariantCulture) + " people")] },
                        ],
                    },
                    new UIText(t.Mission) { Class = "text-xs text-secondary leading-relaxed" },
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] text-muted pt-1 border-t border-border-subtle",
                        Children =
                        [
                            new UIText(t.Projects.Count.ToString(CultureInfo.InvariantCulture) + " projects"),
                            new UIText("Velocity " + t.Velocity.ToString(CultureInfo.InvariantCulture) + " pts/wk"),
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            cards.Add(btn);
        }

        return new Div { Class = "grid grid-cols-1 md:grid-cols-3 gap-3", Children = cards };
    }

    private Node BuildProjectsLevel(SemanticTeam team, string activeProjectId)
    {
        var cards = new NodeList(team.Projects.Count);
        for (int i = 0; i < team.Projects.Count; i++)
        {
            var p = team.Projects[i];
            bool isSel = string.Equals(p.Id, activeProjectId, StringComparison.Ordinal);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex flex-col gap-2.5 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _tourActive.Value = false;
                    _selectedProjectId.Value = p.Id;
                    _zoomPct.Value = 90;
                    _announcement.Value = "Zoomed into project " + p.Name;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(p.Name) { Class = "text-sm font-semibold text-foreground" },
                            new Badge { Variant = p.ProgressPct >= 75 ? BadgeVariant.Success : BadgeVariant.Secondary, Children = [new UIText(p.ProgressPct.ToString(CultureInfo.InvariantCulture) + "%")] },
                        ],
                    },
                    new UIText("Lead: " + p.Lead + " · " + p.Tasks.Count.ToString(CultureInfo.InvariantCulture) + " active tasks") { Class = "text-xs text-secondary" },
                    BlockParts.ProgressBar(p.ProgressPct / 100.0, p.ProgressPct >= 75 ? "bg-success" : "bg-accent", "h-2"),
                ],
            };
            btn.Attributes["type"] = "button";
            cards.Add(btn);
        }

        return new Div { Class = "grid grid-cols-1 md:grid-cols-2 gap-3", Children = cards };
    }

    private Node BuildTasksLevel(SemanticTeam team, SemanticProject project)
    {
        var rows = new NodeList(project.Tasks.Count);
        for (int i = 0; i < project.Tasks.Count; i++)
        {
            var task = project.Tasks[i];
            BadgeVariant variant = task.Status switch
            {
                "Done" => BadgeVariant.Success,
                "In Review" => BadgeVariant.Warning,
                _ => BadgeVariant.Secondary,
            };

            rows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 rounded-control border border-border bg-surface px-3.5 py-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new UIText(task.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(task.Assignee + " · " + task.Points.ToString(CultureInfo.InvariantCulture) + " pts") { Class = "text-[11px] text-muted" },
                        ],
                    },
                    new Badge { Variant = variant, Children = [new UIText(task.Status)] },
                ],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-accent/40 bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap border-b border-border-subtle pb-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(project.Name) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(team.Name + " · Lead: " + project.Lead) { Class = "text-xs text-secondary" },
                            ],
                        },
                        new Badge { Variant = BadgeVariant.Success, Children = [new UIText(project.ProgressPct.ToString(CultureInfo.InvariantCulture) + "% complete")] },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = rows },
            ],
        };
    }

    private void OnMinimapPointerDown(PointerEvent e)
    {
        if (_lastTeams.Count == 0 || _minimapRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 16f) return;
        float relX = e.Position.X - rect.Left - 8f;
        float cellW = (rect.Width - 16f) / _lastTeams.Count;
        int idx = Math.Clamp((int)(relX / MathF.Max(1f, cellW)), 0, _lastTeams.Count - 1);
        var chosen = _lastTeams[idx];
        _tourActive.Value = false;
        _selectedTeamId.Value = chosen.Id;
        if (chosen.Projects.Count > 0) _selectedProjectId.Value = chosen.Projects[0].Id;
        if (_zoomPct.Peek() < 38) _zoomPct.Value = 54;
        _announcement.Value = "Selected " + chosen.Name + " from minimap.";
    }

    private void PaintMinimap(DrawingSurfacePaintContext ctx)
    {
        MinimapPaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 8f || bounds.Height <= 8f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var teams = _lastTeams;
        int activeTeamIdx = _lastActiveTeamIdx;
        int depth = _lastDepth;

        dc.FillRoundRect(new RoundRect(bounds, 8f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.7));
        int cols = teams.Count;
        float cellW = (bounds.Width - 16f) / Math.Max(1, cols);
        for (int i = 0; i < cols; i++)
        {
            float x = bounds.Left + 8f + i * cellW + 2f;
            var rect = new Rect(x, bounds.Top + 10f, MathF.Max(10f, cellW - 4f), bounds.Height - 20f);
            Color col = BlockParts.SeriesColor(teams[i].ColorIndex);
            dc.FillRoundRect(new RoundRect(rect, 4f), ArcColor.WithOpacity(col, i == activeTeamIdx ? 0.55 : 0.22));
            dc.StrokeRoundRect(new RoundRect(rect, 4f), tokens.Border, new Stroke(1f));
        }

        Rect viewRect = depth switch
        {
            0 => new Rect(bounds.Left + 4f, bounds.Top + 4f, bounds.Width - 8f, bounds.Height - 8f),
            1 => new Rect(bounds.Left + 8f + activeTeamIdx * cellW, bounds.Top + 6f, cellW, bounds.Height - 12f),
            _ => new Rect(bounds.Left + 11f + activeTeamIdx * cellW, bounds.Top + 14f, MathF.Max(12f, cellW - 6f), (bounds.Height - 28f) * 0.6f),
        };
        dc.StrokeRoundRect(new RoundRect(viewRect, 5f), tokens.Accent, new Stroke(2f));
    }

    private static string DepthLabel(int depth) => depth switch
    {
        0 => "Level 1 · Organization & Teams",
        1 => "Level 2 · Team Projects",
        _ => "Level 3 · Project Tasks",
    };

    private static readonly SemanticTeam[] DefaultTeams =
    [
        new("platform", "Core Platform", "Rendering engine, state signals, and cross-platform layout runtime.", 14, 68, 0,
        [
            new("p-runtime", "AOT Graphics Pipeline", "Elena Rostova", 82,
            [
                new("t1", "Zero-alloc display list batching", "Elena R.", "Done", 8),
                new("t2", "Subpixel glyph atlas caching", "Marcus K.", "In Review", 5),
                new("t3", "GPU scissor clip fast-path", "Devon C.", "In Progress", 8),
            ]),
            new("p-motion", "Spring Motion Engine", "Liam Chen", 64,
            [
                new("t4", "Reduced-motion fallback verifier", "Liam C.", "Done", 3),
                new("t5", "Interruptible gesture handoff", "Nadia P.", "In Progress", 5),
            ]),
        ]),
        new("analytics", "Analytics & Data", "Interactive charts, query federation, and semantic drilldowns.", 11, 54, 1,
        [
            new("p-charts", "Arc Advanced Charts", "Priya Nair", 78,
            [
                new("t6", "Sankey end-to-end cohort trace", "Priya N.", "Done", 8),
                new("t7", "Synchronized small-multiples crosshair", "Samir H.", "In Review", 5),
                new("t8", "Quantile choropleth drilldown", "Avery W.", "In Progress", 5),
            ]),
            new("p-pivot", "Pivot Aggregation Engine", "Omar Farid", 58,
            [
                new("t9", "Rollup & subtotal cache", "Omar F.", "In Progress", 8),
                new("t10", "CSV export streaming", "Chloe B.", "In Progress", 3),
            ]),
        ]),
        new("growth", "Growth & Revenue", "Checkout conversion, usage metering, and enterprise expansion.", 9, 46, 2,
        [
            new("p-billing", "Metered Usage Alerts", "Hannah Park", 88,
            [
                new("t11", "Real-time budget threshold webhook", "Hannah P.", "Done", 5),
                new("t12", "Overage forecast confidence band", "Noah T.", "Done", 5),
            ]),
            new("p-onboard", "Self-Serve Onboarding", "Mei Lin", 71,
            [
                new("t13", "Interactive template starter", "Mei L.", "In Review", 5),
                new("t14", "Workspace seat invite flow", "Jordan S.", "In Progress", 3),
            ]),
        ]),
    ];
}
