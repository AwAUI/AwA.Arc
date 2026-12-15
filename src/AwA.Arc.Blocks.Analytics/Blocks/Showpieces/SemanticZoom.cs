using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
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
/// Infinite-zoom semantic organization canvas (1:1 port of official <c>uiarc.dev/components/blocks/semantic-zoom</c>):
/// <para>
/// Renders a continuous world-space company map on a retained <see cref="DrawingSurface"/> where Teams → Projects →
/// Tasks &amp; People smoothly fade in with level-of-detail (LOD) crossfading as the camera zooms in. Features 60Hz
/// spring fly-to camera transitions, drag-to-pan, click-to-fly-in, breadcrumbs, a synchronized interactive minimap,
/// guided tour playback, and a live in-view metrics &amp; people inspector panel with zero text overlap.
/// </para>
/// </summary>
public sealed partial class SemanticZoom : Component
{
    private const float WorldW = 1080f;
    private const float WorldH = 620f;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly struct TeamWorldLayout
    {
        public readonly int TeamIndex;
        public readonly Rect Rect;
        public readonly ProjectWorldLayout[] Projects;

        public TeamWorldLayout(int teamIndex, Rect rect, ProjectWorldLayout[] projects)
        {
            TeamIndex = teamIndex;
            Rect = rect;
            Projects = projects;
        }
    }

    private readonly struct ProjectWorldLayout
    {
        public readonly int ProjectIndex;
        public readonly Rect Rect;
        public readonly Rect[] TaskRects;

        public ProjectWorldLayout(int projectIndex, Rect rect, Rect[] taskRects)
        {
            ProjectIndex = projectIndex;
            Rect = rect;
            TaskRects = taskRects;
        }
    }

    private readonly State<double> _zoomPct = new(0.0);
    private readonly State<string> _selectedTeamId = new("platform");
    private readonly State<string> _selectedProjectId = new("p-runtime");
    private readonly State<string?> _selectedTaskId = new((string?)null);
    private readonly State<bool> _tourActive = new(false);
    private readonly State<int> _tourStep = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _minimapRef = new();
    private readonly ShowpieceCanvasText _text = new();

    private Action<DrawingSurfacePaintContext>? _stagePaintDelegate;
    private Action<DrawingSurfacePaintContext>? _minimapPaintDelegate;
    private IReadOnlyList<SemanticTeam> _lastTeams = Array.Empty<SemanticTeam>();
    private TeamWorldLayout[] _worldLayout = Array.Empty<TeamWorldLayout>();

    // Continuous world camera (center in world coords + zoom multiplier relative to fit-all)
    private float _camX = WorldW * 0.5f;
    private float _camY = WorldH * 0.5f;
    private float _camZoom = 1.0f;
    private float _targetCamX = WorldW * 0.5f;
    private float _targetCamY = WorldH * 0.5f;
    private float _targetCamZoom = 1.0f;
    private float _vx, _vy, _vz;

    private Rect _stageBounds = new(0, 0, 620, 380);
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPos;
    private string? _hoveredId;

    private int _stagePaintVersion;
    private int _minimapPaintVersion;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private IDisposable? _tourTimer;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int StagePaintCount { get; private set; }
    internal int MinimapPaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "Semantic organization zoom";
    public string Subtitle { get; set; } = "Zoom smoothly across an infinite canvas map: Organization → Teams → Projects → Tasks & People.";
    public IReadOnlyList<SemanticTeam> Teams { get; set; } = DefaultTeams;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SemanticZoom>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Smoothly flies the camera to the whole organization overview (Level 1).</summary>
    public void FitAll()
    {
        _tourActive.Value = false;
        _selectedTaskId.Value = null;
        FlyCameraTo(WorldW * 0.5f, WorldH * 0.5f, 1.0f);
        _zoomPct.Value = 0.0;
        _announcement.Value = "Fit entire organization map in view.";
    }

    /// <summary>Smoothly flies the camera into a specific team (Level 2).</summary>
    public void FlyToTeam(string teamId)
    {
        EnsureWorldLayout(_lastTeams.Count > 0 ? _lastTeams : (Teams ?? Array.Empty<SemanticTeam>()));
        for (int i = 0; i < _worldLayout.Length && i < _lastTeams.Count; i++)
        {
            if (string.Equals(_lastTeams[i].Id, teamId, StringComparison.Ordinal))
            {
                var r = _worldLayout[i].Rect;
                _selectedTeamId.Value = teamId;
                if (_lastTeams[i].Projects.Count > 0) _selectedProjectId.Value = _lastTeams[i].Projects[0].Id;
                _selectedTaskId.Value = null;
                float z = Math.Clamp(MathF.Min(WorldW / (r.Width * 1.12f), WorldH / (r.Height * 1.12f)), 1.5f, 2.6f);
                FlyCameraTo(r.Left + r.Width * 0.5f, r.Top + r.Height * 0.5f, z);
                _zoomPct.Value = ZoomToPct(z);
                _announcement.Value = "Flew into team " + _lastTeams[i].Name;
                return;
            }
        }
    }

    /// <summary>Smoothly flies the camera into a specific project (Level 3).</summary>
    public void FlyToProject(string teamId, string projectId)
    {
        EnsureWorldLayout(_lastTeams.Count > 0 ? _lastTeams : (Teams ?? Array.Empty<SemanticTeam>()));
        for (int ti = 0; ti < _worldLayout.Length && ti < _lastTeams.Count; ti++)
        {
            if (!string.Equals(_lastTeams[ti].Id, teamId, StringComparison.Ordinal)) continue;
            var team = _lastTeams[ti];
            for (int pi = 0; pi < _worldLayout[ti].Projects.Length && pi < team.Projects.Count; pi++)
            {
                if (!string.Equals(team.Projects[pi].Id, projectId, StringComparison.Ordinal)) continue;
                var r = _worldLayout[ti].Projects[pi].Rect;
                _selectedTeamId.Value = teamId;
                _selectedProjectId.Value = projectId;
                _selectedTaskId.Value = null;
                float z = Math.Clamp(MathF.Min(WorldW / (r.Width * 1.15f), WorldH / (r.Height * 1.15f)), 2.6f, 4.8f);
                FlyCameraTo(r.Left + r.Width * 0.5f, r.Top + r.Height * 0.5f, z);
                _zoomPct.Value = ZoomToPct(z);
                _announcement.Value = "Flew into project " + team.Projects[pi].Name;
                return;
            }
        }
    }

    protected override void OnUnmount()
    {
        StopTour();
        StopAnimationLoop();
    }

    private void StopTour()
    {
        _tourTimer?.Dispose();
        _tourTimer = null;
    }

    protected override Node Build()
    {
        BuildCount++;
        var teams = Teams ?? Array.Empty<SemanticTeam>();
        if (teams.Count == 0)
        {
            return BlockParts.Shell("arc-block-semantic-zoom", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        EnsureWorldLayout(teams);

        double zoomPct = Math.Clamp(_zoomPct.Value, 0, 100);
        int depth = zoomPct < 36 ? 0 : (zoomPct < 68 ? 1 : 2);
        var activeTeam = teams.FirstOrDefault(t => string.Equals(t.Id, _selectedTeamId.Value, StringComparison.Ordinal)) ?? teams[0];
        var activeProject = activeTeam.Projects.FirstOrDefault(p => string.Equals(p.Id, _selectedProjectId.Value, StringComparison.Ordinal)) ?? activeTeam.Projects[0];
        string? activeTaskId = _selectedTaskId.Value;
        bool tour = _tourActive.Value;

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            return () =>
            {
                StopTour();
                StopAnimationLoop();
            };
        });

        UseEffect(() =>
        {
            StopTour();
            if (!tour || Root?.Clock is not { } clock) return null;

            void StepTour()
            {
                _tourTimer = clock.Schedule(TimeSpan.FromMilliseconds(1900), () =>
                {
                    _tourTimer = null;
                    if (!IsMounted || !_tourActive.Peek()) return;
                    int next = (_tourStep.Peek() + 1) % 4;
                    _tourStep.Value = next;
                    if (next == 0) FitAll();
                    else if (next == 1) FlyToTeam(teams[0].Id);
                    else if (next == 2 && teams[0].Projects.Count > 0) FlyToProject(teams[0].Id, teams[0].Projects[0].Id);
                    else if (teams.Count > 1) FlyToTeam(teams[1].Id);
                    StepTour();
                });
            }

            StepTour();
            return StopTour;
        }, tour);

        int inViewTeams = depth == 0 ? teams.Count : 1;
        int inViewProjects = depth == 0 ? teams.Sum(t => t.Projects.Count) : (depth == 1 ? activeTeam.Projects.Count : 1);
        int inViewTasks = depth == 0
            ? teams.Sum(t => t.Projects.Sum(p => p.Tasks.Count))
            : (depth == 1 ? activeTeam.Projects.Sum(p => p.Tasks.Count) : activeProject.Tasks.Count);

        var trailing = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton(tour ? "Stop tour" : "Guided tour", tour, () =>
                {
                    _tourActive.Value = !tour;
                    _announcement.Value = !tour ? "Started semantic zoom guided tour." : "Stopped guided tour.";
                }, icon: tour ? ArcIcons.Pause : ArcIcons.Play),
                BlockParts.PillButton("−", false, () => StepZoom(-28)),
                BlockParts.PillButton("+", false, () => StepZoom(28)),
                BlockParts.PillButton("Fit", depth == 0, FitAll),
            ],
        };

        // Breadcrumb bar
        var crumbs = new NodeList
        {
            BlockParts.PillButton("Organization", depth == 0, FitAll),
        };
        if (depth >= 1)
        {
            crumbs.Add(new UIText("/") { Class = "text-xs text-muted" });
            crumbs.Add(BlockParts.PillButton(activeTeam.Name, depth == 1, () =>
            {
                _tourActive.Value = false;
                FlyToTeam(activeTeam.Id);
            }));
        }
        if (depth >= 2)
        {
            crumbs.Add(new UIText("/") { Class = "text-xs text-muted" });
            crumbs.Add(BlockParts.PillButton(activeProject.Name, true, () =>
            {
                _tourActive.Value = false;
                FlyToProject(activeTeam.Id, activeProject.Id);
            }));
        }

        // Main infinite-zoom canvas stage
        _stagePaintVersion++;
        _stagePaintDelegate ??= PaintStage;
        var stageSurface = new DrawingSurface(_stagePaintDelegate)
        {
            Ref = _stageRef,
            Width = 620f,
            Height = 384f,
            PaintVersion = _stagePaintVersion,
            ClipToBounds = true,
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 8f && box.Height > 8f)
                {
                    _stageBounds = box;
                    InvalidateSurfaces();
                }
            },
            Style = "width: 100%; height: 384px;",
            Class = "block select-none",
        };
        stageSurface.Attributes["data-slot"] = "arc-semantic-zoom-stage";

        var stageFrame = new Div
        {
            Class = "flex w-full lg:flex-1 flex-col overflow-hidden rounded-panel border border-border bg-surface-raised min-w-0",
            Children =
            [
                new Div
                {
                    Class = "relative w-full cursor-grab active:cursor-grabbing select-none",
                    OnPointerDown = OnStagePointerDown,
                    OnPointerMove = OnStagePointerMove,
                    OnPointerUp = OnStagePointerUp,
                    Children = [stageSurface],
                },
                new Div
                {
                    Class = "flex flex-col gap-2 border-t border-border-subtle bg-surface px-4 py-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 text-xs",
                            Children =
                            [
                                new UIText(DepthLabel(depth)) { Class = "font-semibold text-foreground truncate" },
                                new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0.0}× · {1:0}%", _targetCamZoom, zoomPct)) { Class = "text-secondary tabular-nums shrink-0" },
                            ],
                        },
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = zoomPct,
                            ValueChanged = v => ApplyZoomPercent(v),
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between text-[10px] text-muted",
                            Children = [new UIText("L1 · Organization"), new UIText("L2 · Projects"), new UIText("L3 · Tasks & People")],
                        },
                    ],
                },
            ],
        };

        // Minimap retained DrawingSurface
        _minimapPaintVersion++;
        _minimapPaintDelegate ??= PaintMinimap;
        var minimapSurface = new DrawingSurface(_minimapPaintDelegate)
        {
            Ref = _minimapRef,
            Width = 240f,
            Height = 96f,
            PaintVersion = _minimapPaintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 96px;",
            Class = "block select-none",
        };
        minimapSurface.Attributes["data-slot"] = "arc-semantic-zoom-minimap";

        var minimapCard = new Div
        {
            Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-[11px]",
                    Children =
                    [
                        new UIText("Minimap viewport") { Class = "font-semibold text-foreground" },
                        new UIText("Click to jump") { Class = "text-muted" },
                    ],
                },
                new Div
                {
                    Class = "w-full cursor-pointer select-none overflow-hidden rounded-control",
                    OnPointerDown = OnMinimapPointerDown,
                    Children = [minimapSurface],
                },
            ],
        };

        // Context-aware inspector card (zero overlap, clean truncation at all widths!)
        Node focusInspector = BuildFocusInspector(teams, activeTeam, activeProject, activeTaskId, depth);

        var sidePanel = new Div
        {
            Class = "flex flex-col gap-3 w-full lg:w-[276px] shrink-0 min-w-0",
            Children =
            [
                new Div
                {
                    Class = "grid grid-cols-3 gap-2",
                    Children =
                    [
                        CompactStat("Teams", inViewTeams.ToString(CultureInfo.InvariantCulture)),
                        CompactStat("Projects", inViewProjects.ToString(CultureInfo.InvariantCulture)),
                        CompactStat("Tasks", inViewTasks.ToString(CultureInfo.InvariantCulture)),
                    ],
                },
                focusInspector,
                minimapCard,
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
                    Class = "flex flex-col gap-3.5 p-5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = crumbs },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children = [stageFrame, sidePanel],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static Div CompactStat(string label, string value) => new()
    {
        Class = "flex flex-col gap-0.5 rounded-control border border-border bg-surface-raised px-2.5 py-2 min-w-0",
        Children =
        [
            new UIText(label) { Class = "text-[10px] font-medium text-muted truncate" },
            new UIText(value) { Class = "text-base font-semibold text-foreground tabular-nums" },
        ],
    };

    private Node BuildFocusInspector(
        IReadOnlyList<SemanticTeam> teams,
        SemanticTeam activeTeam,
        SemanticProject activeProject,
        string? activeTaskId,
        int depth)
    {
        if (depth == 0)
        {
            var teamRows = new NodeList(teams.Count);
            for (int i = 0; i < teams.Count; i++)
            {
                var t = teams[i];
                Color dot = BlockParts.SeriesColor(t.ColorIndex);
                var btn = new UIButton
                {
                    Key = "ins-t-" + t.Id,
                    Class = "w-full min-w-0 flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-2.5 py-2 text-left hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => { _tourActive.Value = false; FlyToTeam(t.Id); },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0 flex-1",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new UIText(t.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0} people · {1} pts/wk", t.Headcount, t.Velocity)) { Class = "text-[10px] text-muted truncate" },
                                    ],
                                },
                            ],
                        },
                        new UIText("→") { Class = "text-xs text-muted shrink-0" },
                    ],
                };
                btn.Attributes["type"] = "button";
                teamRows.Add(btn);
            }

            return new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5 min-w-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Teams on map") { Class = "text-xs font-semibold text-foreground" },
                            new UIText("Click to fly in") { Class = "text-[11px] text-muted" },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1.5", Children = teamRows },
                ],
            };
        }

        if (depth == 1)
        {
            var projRows = new NodeList(activeTeam.Projects.Count);
            for (int i = 0; i < activeTeam.Projects.Count; i++)
            {
                var p = activeTeam.Projects[i];
                bool isSel = string.Equals(p.Id, activeProject.Id, StringComparison.Ordinal);
                var btn = new UIButton
                {
                    Key = "ins-p-" + p.Id,
                    Class = BlockParts.Cn(
                        "w-full min-w-0 flex flex-col gap-1.5 rounded-control border px-2.5 py-2 text-left cursor-pointer outline-none",
                        isSel ? "border-accent bg-accent-subtle/35" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                    OnClick = _ => { _tourActive.Value = false; FlyToProject(activeTeam.Id, p.Id); },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 w-full min-w-0",
                            Children =
                            [
                                new UIText(p.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                new UIText(p.ProgressPct.ToString(CultureInfo.InvariantCulture) + "%") { Class = "text-[11px] font-semibold text-accent tabular-nums shrink-0" },
                            ],
                        },
                        new UIText("Lead: " + p.Lead) { Class = "text-[10px] text-muted truncate" },
                        BlockParts.ProgressBar(p.ProgressPct / 100.0, p.ProgressPct >= 75 ? "bg-success" : "bg-accent", "h-1"),
                    ],
                };
                btn.Attributes["type"] = "button";
                projRows.Add(btn);
            }

            return new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5 min-w-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(activeTeam.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText(activeTeam.Headcount.ToString(CultureInfo.InvariantCulture) + " ppl")] },
                        ],
                    },
                    new UIText(activeTeam.Mission) { Class = "text-[11px] text-secondary leading-snug" },
                    new Div { Class = "flex flex-col gap-1.5 pt-1", Children = projRows },
                ],
            };
        }

        // Depth 2: Project tasks & people
        var taskRows = new NodeList(activeProject.Tasks.Count);
        for (int i = 0; i < activeProject.Tasks.Count; i++)
        {
            var tk = activeProject.Tasks[i];
            bool isSel = string.Equals(tk.Id, activeTaskId, StringComparison.Ordinal);
            BadgeVariant v = tk.Status == "Done" ? BadgeVariant.Success : (tk.Status == "In Review" ? BadgeVariant.Warning : BadgeVariant.Secondary);
            taskRows.Add(new Div
            {
                Key = "ins-tk-" + tk.Id,
                Class = BlockParts.Cn(
                    "flex items-center justify-between gap-2 rounded-control border px-2.5 py-2 min-w-0 cursor-pointer",
                    isSel ? "border-accent bg-accent-subtle/35" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => { _selectedTaskId.Value = tk.Id; InvalidateSurfaces(); },
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0 flex-1",
                        Children =
                        [
                            new UIText(tk.Title) { Class = "text-[11px] font-semibold text-foreground truncate" },
                            new UIText(tk.Assignee + " · " + tk.Points.ToString(CultureInfo.InvariantCulture) + " pts") { Class = "text-[10px] text-muted truncate" },
                        ],
                    },
                    new Badge { Variant = v, Children = [new UIText(tk.Status)] },
                ],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5 min-w-0",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(activeProject.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                        new Badge { Variant = BadgeVariant.Success, Children = [new UIText(activeProject.ProgressPct.ToString(CultureInfo.InvariantCulture) + "%")] },
                    ],
                },
                new UIText(activeTeam.Name + " · Lead: " + activeProject.Lead) { Class = "text-[11px] text-secondary truncate" },
                new Div { Class = "flex flex-col gap-1.5 pt-1", Children = taskRows },
            ],
        };
    }

    // ---- Spatial World Layout & Infinite-Zoom Canvas Painting ----

    private void EnsureWorldLayout(IReadOnlyList<SemanticTeam> teams)
    {
        if (ReferenceEquals(_lastTeams, teams) && _worldLayout.Length == teams.Count) return;
        _lastTeams = teams;

        int n = teams.Count;
        int cols = n <= 1 ? 1 : 2;
        int rows = (n + cols - 1) / Math.Max(1, cols);
        float marginX = 36f;
        float marginY = 54f;
        float gap = 24f;
        float teamW = (WorldW - marginX * 2f - gap * (cols - 1)) / Math.Max(1, cols);
        float teamH = (WorldH - marginY - 36f - gap * (rows - 1)) / Math.Max(1, rows);

        var layouts = new TeamWorldLayout[n];
        for (int ti = 0; ti < n; ti++)
        {
            int col = ti % cols;
            int row = ti / cols;
            // Center an incomplete last row so the organization map stays balanced
            int itemsInRow = Math.Min(cols, n - row * cols);
            float rowOffset = (cols - itemsInRow) * (teamW + gap) * 0.5f;
            var tRect = new Rect(marginX + rowOffset + col * (teamW + gap), marginY + row * (teamH + gap), teamW, teamH);

            // Projects sit side by side inside each wide team territory (matches the stage aspect when flown into)
            var team = teams[ti];
            int pCount = team.Projects.Count;
            var pLayouts = new ProjectWorldLayout[pCount];
            float pPad = 14f;
            float pHeaderH = 64f;
            float pGap = 12f;
            float projW = (tRect.Width - pPad * 2f - pGap * Math.Max(0, pCount - 1)) / Math.Max(1, pCount);
            float projH = MathF.Max(40f, tRect.Height - pHeaderH - pPad);

            for (int pi = 0; pi < pCount; pi++)
            {
                var pRect = new Rect(tRect.Left + pPad + pi * (projW + pGap), tRect.Top + pHeaderH, projW, projH);
                var proj = team.Projects[pi];
                int tkCount = proj.Tasks.Count;
                var tkRects = new Rect[tkCount];
                float tkTop = pRect.Top + 40f;
                float tkPad = 8f;
                float tkGap = 5f;
                float availH = MathF.Max(20f, pRect.Bottom - tkPad - tkTop);
                float tkH = MathF.Min(42f, (availH - tkGap * Math.Max(0, tkCount - 1)) / Math.Max(1, tkCount));

                for (int k = 0; k < tkCount; k++)
                {
                    tkRects[k] = new Rect(pRect.Left + tkPad, tkTop + k * (tkH + tkGap), pRect.Width - tkPad * 2f, MathF.Max(14f, tkH));
                }
                pLayouts[pi] = new ProjectWorldLayout(pi, pRect, tkRects);
            }

            layouts[ti] = new TeamWorldLayout(ti, tRect, pLayouts);
        }
        _worldLayout = layouts;
    }

    private float ComputeBaseScale(Rect bounds)
        => MathF.Min((bounds.Width - 24f) / WorldW, (bounds.Height - 24f) / WorldH);

    private Point WorldToScreen(Point w, Rect bounds)
    {
        float s = ComputeBaseScale(bounds) * _camZoom;
        float sx = bounds.Left + bounds.Width * 0.5f + (w.X - _camX) * s;
        float sy = bounds.Top + bounds.Height * 0.5f + (w.Y - _camY) * s;
        return new Point(sx, sy);
    }

    private Rect WorldToScreen(Rect wr, Rect bounds)
    {
        float s = ComputeBaseScale(bounds) * _camZoom;
        float sx = bounds.Left + bounds.Width * 0.5f + (wr.Left - _camX) * s;
        float sy = bounds.Top + bounds.Height * 0.5f + (wr.Top - _camY) * s;
        return new Rect(sx, sy, wr.Width * s, wr.Height * s);
    }

    private Point ScreenToWorld(Point sp, Rect bounds)
    {
        float s = MathF.Max(0.01f, ComputeBaseScale(bounds) * _camZoom);
        float wx = _camX + (sp.X - (bounds.Left + bounds.Width * 0.5f)) / s;
        float wy = _camY + (sp.Y - (bounds.Top + bounds.Height * 0.5f)) / s;
        return new Point(wx, wy);
    }

    private void StepZoom(double deltaPct)
    {
        _tourActive.Value = false;
        ApplyZoomPercent(Math.Clamp(_zoomPct.Peek() + deltaPct, 0, 100));
    }

    private void ApplyZoomPercent(double pct)
    {
        double clamped = Math.Clamp(pct, 0, 100);
        _tourActive.Value = false;
        _zoomPct.Value = clamped;
        float targetZ = PctToZoom(clamped);

        if (clamped < 8)
        {
            FlyCameraTo(WorldW * 0.5f, WorldH * 0.5f, targetZ);
        }
        else
        {
            FlyCameraTo(_targetCamX, _targetCamY, targetZ);
        }
    }

    // Logarithmic zoom scale: 0% = fit organization (1×), 100% = 4.8× task detail.
    private const double MaxZoom = 4.8;
    private static float PctToZoom(double pct) => (float)Math.Pow(MaxZoom, Math.Clamp(pct, 0, 100) / 100.0);
    private static double ZoomToPct(float z) => Math.Clamp(Math.Log(Math.Max(1.0, z)) / Math.Log(MaxZoom) * 100.0, 0.0, 100.0);

    private void FlyCameraTo(float wx, float wy, float zoom)
    {
        _targetCamX = Math.Clamp(wx, 60f, WorldW - 60f);
        _targetCamY = Math.Clamp(wy, 40f, WorldH - 40f);
        _targetCamZoom = Math.Clamp(zoom, 0.9f, 5.4f);

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _camX = _targetCamX;
            _camY = _targetCamY;
            _camZoom = _targetCamZoom;
            _vx = _vy = _vz = 0f;
            InvalidateSurfaces();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        const float dt = 1f / 60f;
        const float omega = 11.5f;
        const float zeta = 0.92f;
        bool moving = false;

        moving |= StepSpring(ref _camX, _targetCamX, ref _vx, omega, zeta, dt, 0.4f, 0.5f);
        moving |= StepSpring(ref _camY, _targetCamY, ref _vy, omega, zeta, dt, 0.4f, 0.5f);
        moving |= StepSpring(ref _camZoom, _targetCamZoom, ref _vz, omega, zeta, dt, 0.004f, 0.01f);

        InvalidateSurfaces();
        if (moving)
        {
            EnsureAnimationLoop();
        }
    }

    private static bool StepSpring(ref float v, float target, ref float vel, float omega, float zeta, float dt, float epsV, float epsVel)
    {
        float d = v - target;
        if (MathF.Abs(d) <= epsV && MathF.Abs(vel) <= epsVel)
        {
            v = target;
            vel = 0f;
            return false;
        }
        float acc = -(omega * omega) * d - (2f * zeta * omega) * vel;
        vel += acc * dt;
        v += vel * dt;
        if (MathF.Abs(v - target) <= epsV && MathF.Abs(vel) <= epsVel)
        {
            v = target;
            vel = 0f;
            return false;
        }
        return true;
    }

    private Point ToStageLocal(PointerEvent e)
    {
        if (_stageRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToStageLocal(e);
        _dragging = true;
        _dragMoved = false;
        _downPos = pt;
        _lastPos = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToStageLocal(e);
        if (_dragging)
        {
            if (!_dragMoved && (MathF.Abs(pt.X - _downPos.X) > 4f || MathF.Abs(pt.Y - _downPos.Y) > 4f))
            {
                _dragMoved = true;
            }
            if (_dragMoved)
            {
                float s = MathF.Max(0.05f, ComputeBaseScale(_stageBounds) * _camZoom);
                _camX = Math.Clamp(_camX - (pt.X - _lastPos.X) / s, 40f, WorldW - 40f);
                _camY = Math.Clamp(_camY - (pt.Y - _lastPos.Y) / s, 40f, WorldH - 40f);
                _targetCamX = _camX;
                _targetCamY = _camY;
                InvalidateSurfaces();
            }
            _lastPos = pt;
            return;
        }

        string? hit = HitTestWorldId(ScreenToWorld(pt, _stageBounds));
        if (!string.Equals(hit, _hoveredId, StringComparison.Ordinal))
        {
            _hoveredId = hit;
            InvalidateSurfaces();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (_dragMoved) return;

        var wp = ScreenToWorld(ToStageLocal(e), _stageBounds);
        for (int ti = 0; ti < _worldLayout.Length && ti < _lastTeams.Count; ti++)
        {
            var tl = _worldLayout[ti];
            if (!tl.Rect.Contains(wp)) continue;
            var team = _lastTeams[ti];

            // If already zoomed into team/project level, check deeper targets
            if (_camZoom >= 1.4f)
            {
                for (int pi = 0; pi < tl.Projects.Length && pi < team.Projects.Count; pi++)
                {
                    var pl = tl.Projects[pi];
                    if (!pl.Rect.Contains(wp)) continue;
                    var proj = team.Projects[pi];

                    if (_camZoom >= 2.5f)
                    {
                        for (int k = 0; k < pl.TaskRects.Length && k < proj.Tasks.Count; k++)
                        {
                            if (pl.TaskRects[k].Contains(wp))
                            {
                                _selectedTeamId.Value = team.Id;
                                _selectedProjectId.Value = proj.Id;
                                _selectedTaskId.Value = proj.Tasks[k].Id;
                                _announcement.Value = "Selected task " + proj.Tasks[k].Title;
                                InvalidateSurfaces();
                                return;
                            }
                        }
                    }

                    _tourActive.Value = false;
                    FlyToProject(team.Id, proj.Id);
                    return;
                }
            }

            _tourActive.Value = false;
            FlyToTeam(team.Id);
            return;
        }
    }

    private string? HitTestWorldId(Point wp)
    {
        for (int ti = 0; ti < _worldLayout.Length && ti < _lastTeams.Count; ti++)
        {
            var tl = _worldLayout[ti];
            if (!tl.Rect.Contains(wp)) continue;
            var team = _lastTeams[ti];
            if (_camZoom >= 1.4f)
            {
                for (int pi = 0; pi < tl.Projects.Length && pi < team.Projects.Count; pi++)
                {
                    var pl = tl.Projects[pi];
                    if (!pl.Rect.Contains(wp)) continue;
                    var proj = team.Projects[pi];
                    if (_camZoom >= 2.5f)
                    {
                        for (int k = 0; k < pl.TaskRects.Length && k < proj.Tasks.Count; k++)
                        {
                            if (pl.TaskRects[k].Contains(wp)) return proj.Tasks[k].Id;
                        }
                    }
                    return proj.Id;
                }
            }
            return team.Id;
        }
        return null;
    }

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        StagePaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 8f || bounds.Height <= 8f) return;
        _stageBounds = bounds;

        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        var teams = _lastTeams;
        EnsureWorldLayout(teams);

        // 1. Canvas background + subtle architectural dot grid in world space
        dc.FillRect(bounds, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.5));
        float scale = ComputeBaseScale(bounds) * _camZoom;
        float gridStepW = 48f;
        float gridStepPx = gridStepW * scale;
        if (gridStepPx >= 12f)
        {
            var topLeftW = ScreenToWorld(new Point(bounds.Left, bounds.Top), bounds);
            var botRightW = ScreenToWorld(new Point(bounds.Right, bounds.Bottom), bounds);
            float startX = MathF.Floor(topLeftW.X / gridStepW) * gridStepW;
            float startY = MathF.Floor(topLeftW.Y / gridStepW) * gridStepW;
            var dotCol = ArcColor.WithOpacity(tokens.BorderStrong, 0.34);
            for (float gx = startX; gx <= botRightW.X; gx += gridStepW)
            {
                for (float gy = startY; gy <= botRightW.Y; gy += gridStepW)
                {
                    var sp = WorldToScreen(new Point(gx, gy), bounds);
                    dc.FillCircle(sp, 1.1f, dotCol);
                }
            }
        }

        // Organization outer frame & title header
        var orgRect = WorldToScreen(new Rect(14f, 14f, WorldW - 28f, WorldH - 28f), bounds);
        dc.FillRoundRect(new RoundRect(orgRect, 14f), ArcColor.WithOpacity(tokens.Surface, 0.55));
        dc.StrokeRoundRect(new RoundRect(orgRect, 14f), ArcColor.WithOpacity(tokens.Border, 0.75), new Stroke(1f));

        float orgTitleAlpha = Math.Clamp(1.6f - (_camZoom - 1.0f) * 0.9f, 0.25f, 1f);
        var orgHeaderPt = WorldToScreen(new Point(36f, 26f), bounds);
        _text.Draw(dc, te, "ACME ENGINEERING · ORGANIZATION MAP", orgHeaderPt, ArcColor.WithOpacity(tokens.TextMuted, orgTitleAlpha), Math.Clamp(10f * MathF.Sqrt(_camZoom), 9.5f, 13f), FontWeight.SemiBold);

        // Semantic LOD crossfade curves
        float projectDetailAlpha = Math.Clamp((_camZoom - 1.3f) / 0.5f, 0f, 1f);
        float taskDetailAlpha = Math.Clamp((_camZoom - 2.3f) / 0.6f, 0f, 1f);

        string selTeamId = _selectedTeamId.Peek();
        string selProjId = _selectedProjectId.Peek();
        string? selTaskId = _selectedTaskId.Peek();

        for (int ti = 0; ti < _worldLayout.Length && ti < teams.Count; ti++)
        {
            var tl = _worldLayout[ti];
            var team = teams[ti];
            var tr = WorldToScreen(tl.Rect, bounds);
            if (tr.Right < bounds.Left - 20f || tr.Left > bounds.Right + 20f || tr.Bottom < bounds.Top - 20f || tr.Top > bounds.Bottom + 20f)
                continue;

            Color teamCol = BlockParts.SeriesColor(team.ColorIndex);
            bool isTeamHov = string.Equals(_hoveredId, team.Id, StringComparison.Ordinal);
            bool isTeamSel = string.Equals(selTeamId, team.Id, StringComparison.Ordinal);

            // Team card container
            dc.FillRoundRect(new RoundRect(tr, 12f), ArcColor.WithOpacity(tokens.Surface, 0.94));
            dc.FillRoundRect(new RoundRect(tr, 12f), ArcColor.WithOpacity(teamCol, isTeamHov ? 0.11 : 0.06));
            dc.StrokeRoundRect(new RoundRect(tr, 12f), isTeamHov || isTeamSel ? ArcColor.WithOpacity(teamCol, 0.9) : ArcColor.WithOpacity(tokens.Border, 0.9), new Stroke(isTeamHov ? 1.8f : 1.15f));

            // Team header strip (always cleanly bounded to tr.Width)
            float pad = Math.Clamp(10f * MathF.Sqrt(_camZoom), 8f, 18f);
            float titleSize = Math.Clamp(11.5f * MathF.Sqrt(_camZoom), 10.5f, 16f);
            dc.FillCircle(new Point(tr.Left + pad + 4f, tr.Top + pad + titleSize * 0.55f), 4f, teamCol);
            _text.Draw(dc, te, team.Name, new Point(tr.Left + pad + 13f, tr.Top + pad), tokens.Foreground, titleSize, FontWeight.SemiBold, maxWidth: MathF.Max(40f, tr.Width - pad * 2f - 58f));

            // Headcount badge aligned right inside team card (never collides!)
            if (tr.Width > 120f)
            {
                string pplText = team.Headcount.ToString(CultureInfo.InvariantCulture) + " ppl";
                var pplLayout = _text.Get(te, pplText, 9.5f, FontWeight.SemiBold, tabular: true);
                if (pplLayout is not null)
                {
                    float bw = pplLayout.Width + 10f;
                    var badgeRect = new Rect(tr.Right - pad - bw, tr.Top + pad - 1f, bw, 16f);
                    dc.FillRoundRect(new RoundRect(badgeRect, 8f), ArcColor.WithOpacity(teamCol, 0.15));
                    pplLayout.Paint(dc, new Point(badgeRect.Left + 5f, badgeRect.Top + (16f - pplLayout.Height) * 0.5f), new Paint(teamCol));
                }
            }

            // Team mission subtitle & velocity only when it fits above the project row (64 world px header)
            float subSize = Math.Clamp(9.5f * MathF.Sqrt(_camZoom), 9f, 12f);
            if (pad + titleSize + 4f + subSize + 4f <= 64f * scale - 2f)
            {
                _text.Draw(
                    dc, te,
                    string.Format(CultureInfo.InvariantCulture, "{0} projects · {1} pts/wk", team.Projects.Count, team.Velocity),
                    new Point(tr.Left + pad + 13f, tr.Top + pad + titleSize + 4f),
                    tokens.TextSecondary, Math.Clamp(9.5f * MathF.Sqrt(_camZoom), 9f, 12f), FontWeight.Normal, tabular: true,
                    maxWidth: MathF.Max(40f, tr.Width - pad * 2f - 16f));
            }

            // Projects nested inside Team territory
            for (int pi = 0; pi < tl.Projects.Length && pi < team.Projects.Count; pi++)
            {
                var pl = tl.Projects[pi];
                var proj = team.Projects[pi];
                var pr = WorldToScreen(pl.Rect, bounds);
                if (pr.Right < bounds.Left || pr.Left > bounds.Right || pr.Bottom < bounds.Top || pr.Top > bounds.Bottom)
                    continue;

                bool isProjHov = string.Equals(_hoveredId, proj.Id, StringComparison.Ordinal);
                bool isProjSel = string.Equals(selProjId, proj.Id, StringComparison.Ordinal) && _camZoom >= 1.4f;

                dc.FillRoundRect(new RoundRect(pr, 8f), ArcColor.WithOpacity(tokens.SurfaceRaised, 0.94));
                dc.StrokeRoundRect(new RoundRect(pr, 8f), isProjHov || isProjSel ? tokens.Accent : ArcColor.WithOpacity(tokens.Border, 0.8), new Stroke(isProjHov || isProjSel ? 1.5f : 0.9f));

                float pPad = Math.Clamp(7f * MathF.Sqrt(_camZoom), 6f, 14f);
                if (pr.Height >= 22f)
                {
                    float pTitleSize = Math.Clamp(9.5f * MathF.Sqrt(_camZoom), 9f, 14f);
                    _text.Draw(dc, te, proj.Name, new Point(pr.Left + pPad, pr.Top + pPad), tokens.Foreground, pTitleSize, FontWeight.SemiBold, maxWidth: MathF.Max(30f, pr.Width - pPad * 2f - 36f));
                    _text.Draw(dc, te, proj.ProgressPct.ToString(CultureInfo.InvariantCulture) + "%", new Point(pr.Right - pPad, pr.Top + pPad), proj.ProgressPct >= 75 ? tokens.Success : tokens.Accent, Math.Clamp(9f * MathF.Sqrt(_camZoom), 8.5f, 12.5f), FontWeight.SemiBold, tabular: true, alignX: 1f);

                    // Project progress bar
                    float barY = pr.Top + pPad + pTitleSize + 5f;
                    if (barY + 5f < pr.Bottom)
                    {
                        float barW = MathF.Max(16f, pr.Width - pPad * 2f);
                        dc.FillRoundRect(new RoundRect(new Rect(pr.Left + pPad, barY, barW, 4f), 2f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.95));
                        dc.FillRoundRect(new RoundRect(new Rect(pr.Left + pPad, barY, barW * (proj.ProgressPct / 100f), 4f), 2f), proj.ProgressPct >= 75 ? tokens.Success : teamCol);
                    }

                    // Level 2 detail: Project lead + task summary fades in smoothly
                    if (projectDetailAlpha > 0.05f && pr.Height >= 56f)
                    {
                        _text.Draw(
                            dc, te,
                            string.Format(CultureInfo.InvariantCulture, "Lead: {0} · {1} tasks", proj.Lead, proj.Tasks.Count),
                            new Point(pr.Left + pPad, barY + 8f),
                            ArcColor.WithOpacity(tokens.TextSecondary, projectDetailAlpha),
                            Math.Clamp(8.5f * MathF.Sqrt(_camZoom), 8.5f, 11.5f),
                            FontWeight.Normal,
                            maxWidth: MathF.Max(30f, pr.Width - pPad * 2f));
                    }
                }

                // Level 3 detail: Tasks & People cards fade in smoothly inside each Project!
                if (taskDetailAlpha > 0.05f)
                {
                    for (int k = 0; k < pl.TaskRects.Length && k < proj.Tasks.Count; k++)
                    {
                        var task = proj.Tasks[k];
                        var kr = WorldToScreen(pl.TaskRects[k], bounds);
                        if (kr.Height < 14f || kr.Right < bounds.Left || kr.Left > bounds.Right || kr.Bottom < bounds.Top || kr.Top > bounds.Bottom)
                            continue;

                        bool isTkSel = string.Equals(selTaskId, task.Id, StringComparison.Ordinal);
                        bool isTkHov = string.Equals(_hoveredId, task.Id, StringComparison.Ordinal);
                        Color statusCol = task.Status == "Done" ? tokens.Success : (task.Status == "In Review" ? tokens.Warning : tokens.Accent);

                        dc.FillRoundRect(new RoundRect(kr, 6f), ArcColor.WithOpacity(tokens.Surface, taskDetailAlpha * 0.96));
                        dc.StrokeRoundRect(new RoundRect(kr, 6f), ArcColor.WithOpacity(isTkSel || isTkHov ? tokens.Accent : tokens.Border, taskDetailAlpha), new Stroke(isTkSel ? 1.5f : 0.9f));

                        // Assignee initials avatar circle
                        float avR = Math.Clamp(kr.Height * 0.28f, 7f, 11f);
                        var avCenter = new Point(kr.Left + avR + 8f, kr.Top + kr.Height * 0.5f);
                        dc.FillCircle(avCenter, avR, ArcColor.WithOpacity(teamCol, taskDetailAlpha * 0.22));
                        _text.Draw(dc, te, BlockParts.InitialsOf(task.Assignee), avCenter, ArcColor.WithOpacity(teamCol, taskDetailAlpha), Math.Clamp(avR * 0.85f, 7.5f, 10f), FontWeight.SemiBold, alignX: 0.5f, alignY: 0.5f);

                        // Task title & assignee
                        float textX = avCenter.X + avR + 8f;
                        float textMaxW = MathF.Max(30f, kr.Right - textX - 68f);
                        _text.Draw(dc, te, task.Title, new Point(textX, kr.Top + kr.Height * 0.24f), ArcColor.WithOpacity(tokens.Foreground, taskDetailAlpha), Math.Clamp(10.5f, 9f, 12f), FontWeight.SemiBold, maxWidth: textMaxW);
                        if (kr.Height >= 30f)
                        {
                            _text.Draw(dc, te, task.Assignee + " · " + task.Points.ToString(CultureInfo.InvariantCulture) + " pts", new Point(textX, kr.Top + kr.Height * 0.56f), ArcColor.WithOpacity(tokens.TextMuted, taskDetailAlpha), 9.5f, FontWeight.Normal, tabular: true, maxWidth: textMaxW);
                        }

                        // Status pill on right
                        var stLayout = _text.Get(te, task.Status, 9f, FontWeight.SemiBold);
                        if (stLayout is not null && kr.Width > 140f)
                        {
                            float sw = stLayout.Width + 10f;
                            var pillR = new Rect(kr.Right - sw - 7f, kr.Top + (kr.Height - 16f) * 0.5f, sw, 16f);
                            dc.FillRoundRect(new RoundRect(pillR, 8f), ArcColor.WithOpacity(statusCol, taskDetailAlpha * 0.16));
                            stLayout.Paint(dc, new Point(pillR.Left + 5f, pillR.Top + (16f - stLayout.Height) * 0.5f), new Paint(ArcColor.WithOpacity(statusCol, taskDetailAlpha)));
                        }
                    }
                }
            }
        }

        // Subtle interactive hint pill in bottom-left
        _text.DrawHintPill(dc, te, bounds, "Drag to pan · Click any team or project to fly in", tokens);
    }

    private void OnMinimapPointerDown(PointerEvent e)
    {
        if (_lastTeams.Count == 0 || _minimapRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 16f || rect.Height <= 16f) return;

        float nx = Math.Clamp((e.Position.X - rect.Left - 6f) / MathF.Max(1f, rect.Width - 12f), 0f, 1f);
        float ny = Math.Clamp((e.Position.Y - rect.Top - 6f) / MathF.Max(1f, rect.Height - 12f), 0f, 1f);
        var wp = new Point(nx * WorldW, ny * WorldH);

        for (int ti = 0; ti < _worldLayout.Length && ti < _lastTeams.Count; ti++)
        {
            if (_worldLayout[ti].Rect.Contains(wp))
            {
                _tourActive.Value = false;
                FlyToTeam(_lastTeams[ti].Id);
                return;
            }
        }

        FlyCameraTo(wp.X, wp.Y, MathF.Max(1.6f, _targetCamZoom));
    }

    private void PaintMinimap(DrawingSurfacePaintContext ctx)
    {
        MinimapPaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 8f || bounds.Height <= 8f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var teams = _lastTeams;
        EnsureWorldLayout(teams);

        dc.FillRoundRect(new RoundRect(bounds, 8f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.75));
        float pad = 6f;
        float mapW = MathF.Max(10f, bounds.Width - pad * 2f);
        float mapH = MathF.Max(10f, bounds.Height - pad * 2f);
        float sx = mapW / WorldW;
        float sy = mapH / WorldH;

        for (int i = 0; i < _worldLayout.Length && i < teams.Count; i++)
        {
            var r = _worldLayout[i].Rect;
            var mr = new Rect(bounds.Left + pad + r.Left * sx, bounds.Top + pad + r.Top * sy, r.Width * sx, r.Height * sy);
            Color col = BlockParts.SeriesColor(teams[i].ColorIndex);
            dc.FillRoundRect(new RoundRect(mr, 3f), ArcColor.WithOpacity(col, 0.35));
            dc.StrokeRoundRect(new RoundRect(mr, 3f), ArcColor.WithOpacity(col, 0.7), new Stroke(0.9f));
        }

        // Exact live camera frustum rectangle in minimap coordinates!
        var tl = ScreenToWorld(new Point(_stageBounds.Left, _stageBounds.Top), _stageBounds);
        var br = ScreenToWorld(new Point(_stageBounds.Right, _stageBounds.Bottom), _stageBounds);
        float vx0 = Math.Clamp(tl.X, 0f, WorldW);
        float vy0 = Math.Clamp(tl.Y, 0f, WorldH);
        float vx1 = Math.Clamp(br.X, 0f, WorldW);
        float vy1 = Math.Clamp(br.Y, 0f, WorldH);

        var viewRect = new Rect(
            bounds.Left + pad + vx0 * sx,
            bounds.Top + pad + vy0 * sy,
            MathF.Max(10f, (vx1 - vx0) * sx),
            MathF.Max(8f, (vy1 - vy0) * sy));
        dc.FillRoundRect(new RoundRect(viewRect, 4f), ArcColor.WithOpacity(tokens.Accent, 0.14));
        dc.StrokeRoundRect(new RoundRect(viewRect, 4f), tokens.Accent, new Stroke(1.8f));
    }

    private void InvalidateSurfaces()
    {
        _stagePaintVersion++;
        _minimapPaintVersion++;
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_minimapRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static string DepthLabel(int depth) => depth switch
    {
        0 => "Level 1 · Organization & Teams",
        1 => "Level 2 · Team Projects",
        _ => "Level 3 · Tasks & People",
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
