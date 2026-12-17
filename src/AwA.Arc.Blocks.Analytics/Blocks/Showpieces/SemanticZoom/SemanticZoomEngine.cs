using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Blocks;

internal enum SemanticZoomLayer
{
    TeamLine = 0,
    Tiles = 1,
    ProjectTitle = 2,
    ProjectStatus = 3,
    ProjectPeople = 4,
    TaskTitle = 5,
    TaskMeta = 6,
    TaskDetail = 7,
    Checklist = 8,
}

internal enum SemanticZoomNodeKind : byte
{
    Team,
    Project,
    Task,
}

internal sealed class SemanticChecklistEntry
{
    public SemanticChecklistEntry(string text, bool done) { Text = text; Done = done; }
    public string Text { get; }
    public bool Done { get; set; }
}

internal sealed class SemanticZoomTaskRuntime
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Assignee { get; init; }
    public required string Status { get; init; }
    public required int Points { get; init; }
    public required string DueLabel { get; init; }
    public required List<SemanticChecklistEntry> Checklist { get; init; }

    public byte StatusKind { get; private set; }
    public double ChipAlpha { get; private set; }
    public int DoneChecks { get; private set; }
    public bool IsDone { get; private set; }
    public string MetaLabel { get; private set; } = "";
    public string ChecklistTitle { get; private set; } = "";
    public string PointsDueLabel { get; private set; } = "";
    public string AssigneeLabel { get; private set; } = "";

    public void RefreshCache()
    {
        StatusKind = Status switch
        {
            "Done" or "done" => 0,
            "In Progress" or "in progress" => 1,
            "In Review" or "in review" => 2,
            "Blocked" or "blocked" => 3,
            _ => 4,
        };
        ChipAlpha = StatusKind switch { 0 => 0.16, 1 => 0.85, 2 => 0.45, 3 => 0.85, _ => 0.58 };
        int done = 0;
        for (int i = 0; i < Checklist.Count; i++) if (Checklist[i].Done) done++;
        DoneChecks = done;
        IsDone = StatusKind == 0 || (Checklist.Count > 0 && done == Checklist.Count);
        MetaLabel = $"{done}/{Checklist.Count} · {DueLabel}";
        ChecklistTitle = $"Checklist · {done}/{Checklist.Count}";
        if (PointsDueLabel.Length == 0) PointsDueLabel = $"{Points} pts · Due {DueLabel}";
        if (AssigneeLabel.Length == 0) AssigneeLabel = $"Assignee: {Assignee}";
    }
}

internal sealed class SemanticZoomProjectRuntime
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Owner { get; init; }
    public required string Description { get; init; }
    public required string Health { get; init; } // "On track", "At risk", "Off track"
    public required string DueLabel { get; init; }
    public required int InitialProgressPct { get; init; }
    public required SemanticZoomTaskRuntime[] Tasks { get; init; }
    public required string[] People { get; init; }

    public byte HealthKind { get; private set; }
    public int ProgressPct { get; private set; }
    public int OpenTasks { get; private set; }
    public string PercentLabel { get; private set; } = "";
    public string StatusDueLabel { get; private set; } = "";
    public string PeopleSummary { get; private set; } = "";

    public void RefreshCache()
    {
        HealthKind = string.Equals(Health, "On track", StringComparison.OrdinalIgnoreCase) ? (byte)0
            : string.Equals(Health, "At risk", StringComparison.OrdinalIgnoreCase) ? (byte)1 : (byte)2;
        int done = 0;
        for (int i = 0; i < Tasks.Length; i++)
        {
            Tasks[i].RefreshCache();
            if (Tasks[i].IsDone) done++;
        }
        OpenTasks = Tasks.Length - done;
        ProgressPct = Tasks.Length > 0 ? (int)Math.Round(100.0 * done / Tasks.Length) : InitialProgressPct;
        PercentLabel = $"{ProgressPct}%";
        if (StatusDueLabel.Length == 0) StatusDueLabel = $"{Health} · Due {DueLabel}";
        if (PeopleSummary.Length == 0 && People.Length > 0)
            PeopleSummary = People.Length > 1 ? $"{People[0]} +{People.Length - 1}" : People[0];
    }
}

internal sealed class SemanticZoomTeamRuntime
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Lead { get; init; }
    public required SemanticZoomProjectRuntime[] Projects { get; init; }

    public int OpenTasks { get; private set; }
    public int ProgressPct { get; private set; }
    public string PercentLabel { get; private set; } = "";
    public string MetaLine { get; private set; } = "";

    public void RefreshCache()
    {
        int totalTasks = 0;
        int doneTasks = 0;
        int openTasks = 0;
        for (int i = 0; i < Projects.Length; i++)
        {
            Projects[i].RefreshCache();
            totalTasks += Projects[i].Tasks.Length;
            openTasks += Projects[i].OpenTasks;
            doneTasks += Projects[i].Tasks.Length - Projects[i].OpenTasks;
        }
        OpenTasks = openTasks;
        if (totalTasks > 0)
        {
            ProgressPct = (int)Math.Round(100.0 * doneTasks / totalTasks);
        }
        else if (Projects.Length > 0)
        {
            int sum = 0;
            for (int i = 0; i < Projects.Length; i++) sum += Projects[i].ProgressPct;
            ProgressPct = (int)Math.Round((double)sum / Projects.Length);
        }
        else ProgressPct = 0;
        PercentLabel = $"{ProgressPct}%";
        MetaLine = $"{Lead} · {Projects.Length} projects · {openTasks} open";
    }
}

internal readonly struct SemanticZoomBox
{
    public SemanticZoomBox(SemanticZoomNodeKind kind, int parent, ShowpieceRect rect, int firstChild, int childCount, int indexInParent, int entityIndex)
    {
        Kind = kind;
        Parent = parent;
        Rect = rect;
        FirstChild = firstChild;
        ChildCount = childCount;
        IndexInParent = indexInParent;
        EntityIndex = entityIndex;
    }

    public SemanticZoomNodeKind Kind { get; }
    public int Parent { get; }
    public ShowpieceRect Rect { get; }
    public int FirstChild { get; }
    public int ChildCount { get; }
    public int IndexInParent { get; }
    public int EntityIndex { get; }
}

internal static class SemanticZoomLod
{
    public const int LayerCount = 9;
    public const double TeamZoom = 1.08;
    public const double ProjectZoom = 2.35;
    public const double TaskZoom = 18.3;
    public const double TeamDim = 0.42;
    public const double ProjectDim = 0.50;
    public const double DotSpacing = 96;
    public const double DotPeak = 0.55;
    public const double DotSize = 1.5;

    public static (double Start, double End) Window(SemanticZoomLayer layer) => layer switch
    {
        SemanticZoomLayer.TeamLine => (0.58, 0.70),
        SemanticZoomLayer.Tiles => (0.85, 1.50),
        SemanticZoomLayer.ProjectTitle => (1.01, 1.22),
        SemanticZoomLayer.ProjectStatus => (1.27, 1.53),
        SemanticZoomLayer.ProjectPeople => (1.33, 1.60),
        SemanticZoomLayer.TaskTitle => (1.72, 2.37),
        SemanticZoomLayer.TaskMeta => (2.55, 3.30),
        SemanticZoomLayer.TaskDetail => (7.25, 9.9),
        SemanticZoomLayer.Checklist => (10.8, 11.9),
        _ => (0, 0),
    };

    public static double Smoothstep(double e0, double e1, double x)
    {
        if (e1 <= e0) return x >= e1 ? 1 : 0;
        double t = Math.Clamp((x - e0) / (e1 - e0), 0, 1);
        return t * t * (3 - 2 * t);
    }

    public static double Alpha(SemanticZoomLayer layer, double k)
    {
        var (s, e) = Window(layer);
        double a = Smoothstep(s, e, k);
        if (layer == SemanticZoomLayer.TaskMeta) a *= 1 - Alpha(SemanticZoomLayer.TaskDetail, k);
        return a;
    }

    public static void Targets(double k, Span<double> target)
    {
        for (int i = 0; i < LayerCount; i++) target[i] = Alpha((SemanticZoomLayer)i, k);
    }

    public static double TeamTitleSize(double k) => Math.Clamp(21 * k, 11, 22);
    public static double TeamPercentSize(double k) => Math.Clamp(15 * k, 11, 15);
    public static double TeamLineSize(double k) => Math.Clamp(15 * k, 11, 13);
    public static double ProjectTitleSize(double k) => Math.Clamp(9.75 * k, 12, 20);
    public static double ProjectSmallSize(double k) => Math.Clamp(7.12 * k, 11, 13);
    public static double TaskTitleSize(double k) => Math.Clamp(3.45 * k, 11, 14);
    public static double TaskMetaSize(double k) => Math.Clamp(3.04 * k, 11, 12.32);
    public static double DetailTitleSize(double k) => Math.Min(28, 14 + 0.69 * Math.Max(0, k - 7.2));

    public static double TeamRadius(double k) => Math.Clamp(13.5 * k, 6, 30);
    public static double CardRadius(double k) => Math.Min(9 * k, 26);
    public static double TileRadius(double k) => Math.Clamp(3 * k, 1.5, 20);
    public static double BarHeight(double k) => Math.Clamp(2.2 * k, 1.5, 6);

    public static double DotAlpha(double spacing) =>
        DotPeak * Smoothstep(14, 30, spacing) * (1 - Smoothstep(150, 420, spacing));

    public static int FirstDotLayer(double k) =>
        (int)Math.Ceiling(Math.Log(14.0 / (DotSpacing * Math.Max(1e-9, k)), 4.0));

    public static double ChipAlpha(string status) => status.ToLowerInvariant() switch
    {
        "done" => 0.16,
        "in progress" => 0.85,
        "in review" => 0.45,
        "blocked" => 0.85,
        _ => 0.58,
    };
}

internal sealed class SemanticZoomLayoutEngine
{
    public const double CardWidth = 150;
    public const double CardGap = 12;
    public const double PanelPadding = 15;
    public const double HeaderHeight = 63;
    public const double TeamGap = 24;
    public const double TileHeight = 21;
    public const double TileGap = 3;
    public const int TileColumns = 3;
    public const double TilesTop = 45;
    public const double CardInset = 9;
    public const double CardFooter = 25.5;
    public const int ProjectsPerCardRow = 4;
    public const double TargetAspect = 1.75;

    public SemanticZoomTeamRuntime[] Teams { get; }
    public SemanticZoomProjectRuntime[] Projects { get; }
    public SemanticZoomTaskRuntime[] Tasks { get; }
    public SemanticZoomBox[] Boxes { get; }
    public int TeamCount => Teams.Length;
    public int ProjectCount => Projects.Length;
    public int TaskCount => Tasks.Length;
    public int FirstProject => TeamCount;
    public int FirstTask => TeamCount + ProjectCount;
    public ShowpieceRect ContentBounds { get; }

    private SemanticZoomLayoutEngine(
        SemanticZoomTeamRuntime[] teams, SemanticZoomProjectRuntime[] projects, SemanticZoomTaskRuntime[] tasks,
        SemanticZoomBox[] boxes, ShowpieceRect contentBounds)
    {
        Teams = teams;
        Projects = projects;
        Tasks = tasks;
        Boxes = boxes;
        ContentBounds = contentBounds;
    }

    public static double CardHeightFor(int taskRows) =>
        TilesTop + Math.Max(1, taskRows) * (TileHeight + TileGap) - TileGap + CardFooter;

    public static ShowpieceRect TileRect(ShowpieceRect card, int indexInProject)
    {
        double tileW = (card.Width - 2 * CardInset - (TileColumns - 1) * TileGap) / TileColumns;
        int col = indexInProject % TileColumns;
        int row = indexInProject / TileColumns;
        return new ShowpieceRect(
            card.X + CardInset + col * (tileW + TileGap),
            card.Y + TilesTop + row * (TileHeight + TileGap),
            tileW, TileHeight);
    }

    public static SemanticZoomLayoutEngine Build(SemanticZoomTeamRuntime[] teams)
    {
        int tc = teams.Length;
        if (tc == 0)
            return new SemanticZoomLayoutEngine([], [], [], [], new ShowpieceRect(0, 0, 800, 460));

        var allProjects = new List<SemanticZoomProjectRuntime>();
        var allTasks = new List<SemanticZoomTaskRuntime>();
        var counts = new int[tc];
        int maxTasks = 1;

        for (int t = 0; t < tc; t++)
        {
            counts[t] = teams[t].Projects.Length;
            foreach (var p in teams[t].Projects)
            {
                allProjects.Add(p);
                if (p.Tasks.Length > maxTasks) maxTasks = p.Tasks.Length;
                foreach (var tk in p.Tasks) allTasks.Add(tk);
            }
        }

        double cardHeight = CardHeightFor((int)Math.Ceiling(Math.Max(1, maxTasks) / (double)TileColumns));
        int[] rowOf = PackRows(counts);
        int rowCount = rowOf[^1] + 1;

        var cardRows = new int[rowCount];
        for (int t = 0; t < tc; t++)
            cardRows[rowOf[t]] = Math.Max(cardRows[rowOf[t]], CardRowsFor(counts[t]));

        var columns = new int[tc];
        var rowCols = new int[rowCount];
        var rowTeams = new int[rowCount];
        for (int t = 0; t < tc; t++)
        {
            columns[t] = ColumnsFor(counts[t], cardRows[rowOf[t]]);
            rowCols[rowOf[t]] += columns[t];
            rowTeams[rowOf[t]]++;
        }

        var rowConst = new double[rowCount];
        for (int r = 0; r < rowCount; r++) rowConst[r] = (rowTeams[r] - 1) * TeamGap;
        for (int t = 0; t < tc; t++) rowConst[rowOf[t]] += (columns[t] - 1) * CardGap + 2 * PanelPadding;

        double maxWidth = 0;
        for (int r = 0; r < rowCount; r++)
            maxWidth = Math.Max(maxWidth, rowCols[r] * CardWidth + rowConst[r]);

        var boxes = new SemanticZoomBox[tc + allProjects.Count + allTasks.Count];
        int pIdx = tc;
        int kIdx = tc + allProjects.Count;
        int pEnt = 0;
        int kEnt = 0;
        double y = 0;
        int t0 = 0;

        for (int r = 0; r < rowCount; r++)
        {
            double cardW = rowCols[r] > 0 ? (maxWidth - rowConst[r]) / rowCols[r] : CardWidth;
            double teamH = TeamHeight(cardRows[r], cardHeight);
            double x = 0;
            for (int t = t0; t < tc && rowOf[t] == r; t++)
            {
                var team = teams[t];
                double w = TeamWidth(columns[t], cardW);
                var panel = new ShowpieceRect(x, y, w, teamH);
                boxes[t] = new SemanticZoomBox(SemanticZoomNodeKind.Team, -1, panel, pIdx, team.Projects.Length, t, t);

                for (int p = 0; p < team.Projects.Length; p++)
                {
                    var proj = team.Projects[p];
                    int col = p % columns[t];
                    int row = p / columns[t];
                    var card = new ShowpieceRect(
                        x + PanelPadding + col * (cardW + CardGap),
                        y + HeaderHeight + row * (cardHeight + CardGap),
                        cardW, cardHeight);
                    boxes[pIdx] = new SemanticZoomBox(SemanticZoomNodeKind.Project, t, card, kIdx, proj.Tasks.Length, p, pEnt++);

                    for (int k = 0; k < proj.Tasks.Length; k++)
                    {
                        boxes[kIdx] = new SemanticZoomBox(SemanticZoomNodeKind.Task, pIdx, TileRect(card, k), -1, 0, k, kEnt++);
                        kIdx++;
                    }
                    pIdx++;
                }

                x += w + TeamGap;
                t0 = t + 1;
            }
            y += teamH + TeamGap;
        }

        return new SemanticZoomLayoutEngine(teams, allProjects.ToArray(), allTasks.ToArray(), boxes,
            new ShowpieceRect(0, 0, maxWidth, Math.Max(1, y - TeamGap)));
    }

    private static int CardRowsFor(int projects) => Math.Max(1, (int)Math.Ceiling(Math.Max(1, projects) / (double)ProjectsPerCardRow));
    private static int ColumnsFor(int projects, int cardRows) => Math.Max(1, (int)Math.Ceiling(Math.Max(1, projects) / (double)Math.Max(1, cardRows)));
    private static double TeamWidth(int cols, double cardW) => cols * cardW + (cols - 1) * CardGap + 2 * PanelPadding;
    private static double TeamHeight(int cardRows, double cardH) => HeaderHeight + cardRows * cardH + (cardRows - 1) * CardGap + PanelPadding;

    private static int[] PackRows(int[] counts)
    {
        int n = counts.Length;
        var best = new int[n];
        if (n <= 1) return best;
        if (n > 14)
        {
            int rows = Math.Max(1, (int)Math.Round(Math.Sqrt(n / TargetAspect)));
            int per = (int)Math.Ceiling(n / (double)rows);
            for (int i = 0; i < n; i++) best[i] = i / per;
            return best;
        }

        double bestScore = double.PositiveInfinity;
        var rowOf = new int[n];
        int masks = 1 << (n - 1);
        for (int mask = 0; mask < masks; mask++)
        {
            int r = 0;
            rowOf[0] = 0;
            for (int i = 1; i < n; i++)
            {
                if ((mask & (1 << (i - 1))) != 0) r++;
                rowOf[i] = r;
            }
            double sc = Score(counts, rowOf, r + 1);
            if (sc < bestScore - 1e-9)
            {
                bestScore = sc;
                Array.Copy(rowOf, best, n);
            }
        }
        return best;
    }

    private static double Score(int[] counts, int[] rowOf, int rows)
    {
        Span<double> widths = stackalloc double[rows];
        Span<int> cardRows = stackalloc int[rows];
        Span<int> teams = stackalloc int[rows];
        for (int i = 0; i < counts.Length; i++)
            cardRows[rowOf[i]] = Math.Max(cardRows[rowOf[i]], CardRowsFor(counts[i]));
        for (int i = 0; i < counts.Length; i++)
        {
            int r = rowOf[i];
            int cols = ColumnsFor(counts[i], cardRows[r]);
            widths[r] += TeamWidth(cols, CardWidth) + (teams[r] > 0 ? TeamGap : 0);
            teams[r]++;
        }
        double maxW = 0, total = 0, height = 0;
        for (int r = 0; r < rows; r++)
        {
            maxW = Math.Max(maxW, widths[r]);
            total += widths[r];
            height += TeamHeight(cardRows[r], CardHeightFor(4)) + (r > 0 ? TeamGap : 0);
        }
        double fill = total / (rows * Math.Max(1, maxW));
        double aspect = maxW / Math.Max(1, height);
        return Math.Abs(Math.Log(aspect / TargetAspect)) + 2 * (1 - fill);
    }

    /// <summary>Creates the official "Harbor Line Transit" dataset: 5 teams, 22 projects, ~150 tasks with checklists (seed 20261022).</summary>
    public static IReadOnlyList<SemanticTeam> CreateHarborLineTransit()
    {
        (string Team, string Desc, (string Name, string Pitch, string[] Nouns)[] Projects)[] spec =
        [
            ("Operations", "Keeps buses, drivers and depots running to plan.",
            [
                ("Night bus pilot", "Three late routes run through the night for twelve weeks.", ["route 14 timetable", "driver briefing pack", "stop signage", "fare gate settings", "pilot survey", "cost estimate", "late-shift rota", "safety walk"]),
                ("Driver roster tool", "Drivers see and swap their shifts on their phones.", ["shift rules", "leave calendar", "swap requests", "payroll export", "rota templates", "union feedback", "login flow", "overtime report"]),
                ("Incident hotline", "One number for every disruption, answered around the clock.", ["call scripts", "escalation tree", "on-call rota", "hotline number", "incident log", "response targets", "weekend cover"]),
                ("Depot shift handover", "Nothing gets lost between early and late shifts.", ["handover checklist", "key cabinet", "vehicle board", "defect notes", "handover times", "radio channel"]),
                ("Weather response plan", "Service keeps moving through snow, floods and heat.", ["snow routes", "gritting contract", "flood diversions", "heat checklist", "rider alerts", "depot sandbags"]),
                ("Fare inspection audits", "Inspections go where fare evasion actually happens.", ["inspection rounds", "evasion sample", "ticket scanners", "audit report", "inspector rota", "hotspot map"]),
            ]),
            ("Fleet", "Vehicles, charging and everything that wears out.",
            [
                ("Depot charging bays", "Forty electric buses charge overnight at the north depot.", ["charger order", "grid connection", "bay layout", "cable trays", "charging schedule", "fire plan", "power meters"]),
                ("Brake wear telemetry", "Brakes report wear before they need a workshop.", ["sensor kit", "data feed", "wear thresholds", "alert rules", "pilot buses", "fleet dashboard"]),
                ("Spare parts forecast", "Right parts on the shelf before a bus waits for them.", ["parts catalogue", "demand model", "reorder points", "supplier list", "stock count", "lead times"]),
                ("Tram refurbishment", "Oldest trams get new interiors and another decade.", ["seat covers", "interior lighting", "door seals", "paint scheme", "test run", "wheel profiles"]),
                ("Cleaning cycle upgrade", "Every vehicle cleaned on a cycle riders notice.", ["cleaning rota", "wash bay", "supplies order", "quality checks", "night crew", "deep clean plan"]),
            ]),
            ("Stations", "Stops, platforms and the spaces around them.",
            [
                ("Accessible boarding", "Step-free boarding at the fifty busiest stops.", ["ramp prototype", "kerb heights", "stop shortlist", "wheelchair trial", "ramp supplier", "install plan"]),
                ("Platform signage", "Riders find their platform without asking anyone.", ["sign templates", "wayfinding audit", "braille tiles", "sign schedule", "print order", "platform numbers"]),
                ("Bike parking expansion", "Covered bike parking at every rail interchange.", ["rack locations", "cycle counts", "shelter design", "planning permit", "rack order", "lighting plan"]),
                ("Lighting retrofit", "Brighter, cheaper station lighting on timers.", ["fixture survey", "LED order", "timer settings", "power baseline", "night photos", "savings report"]),
            ]),
            ("Rider experience", "Information riders see before and during a trip.",
            [
                ("Timetable redesign", "Printed and online timetables readable in seconds.", ["grid layout", "route colours", "print proofs", "rider testing", "stop index", "map legend"]),
                ("Live arrival boards", "Real arrival times on screens at busiest stops.", ["board hardware", "arrivals feed", "display rules", "outage message", "install sites", "brightness test"]),
                ("Lost property desk", "Lost items find their owners within a week.", ["intake form", "storage shelves", "item database", "return process", "desk hours", "staff guide"]),
                ("Multilingual audio", "Key announcements in the five most spoken languages.", ["language list", "voice recordings", "glossary", "audio levels", "stop names", "rollout plan"]),
            ]),
            ("Planning", "Studies that decide where service goes next.",
            [
                ("Route 12 realignment", "Route 12 runs closer to the new hospital.", ["route options", "stop changes", "travel times", "public meeting", "traffic study", "driver trial"]),
                ("Ridership survey", "A yearly picture of who rides, where and why.", ["questionnaire", "sample plan", "survey tablets", "fieldwork rota", "data cleaning", "results deck"]),
                ("Transfer hub study", "Where a new hub shortens the most journeys.", ["site options", "walking times", "transfer counts", "cost model", "concept sketches", "final report"]),
            ]),
        ];

        string[] people =
        [
            "Mara Ostrov", "Tobias Reyes", "Linh Pham", "Kofi Mensah", "Ines Carvalho",
            "Rustam Aliyev", "Hana Sato", "Noor Haddad", "Elio Bianchi", "Zainab Okoye",
            "Pavel Novak", "Sunniva Berg", "Mateus Lima", "Aroha Tane", "Yusuf Demir",
            "Greta Lindqvist", "Tariq Rahman", "Odile Martin", "Kenji Arai", "Priya Nair",
            "Lucas Weber", "Amara Diallo", "Soren Holm", "Camille Fournier"
        ];
        string[] verbs = ["Draft", "Review", "Measure", "Order", "Test", "Publish", "Survey", "Install", "Calibrate", "Schedule", "Document", "Train", "Prototype", "Audit"];
        string[] statuses = ["Done", "In Progress", "In Review", "To Do", "Blocked"];
        double[] statusWeights = [0.44, 0.20, 0.10, 0.18, 0.06];
        int[] pts = [1, 2, 3, 5, 8];

        var rng = new ShowpieceSeed(20261022);
        var teams = new List<SemanticTeam>(spec.Length);
        int pCursor = 0;

        for (int ti = 0; ti < spec.Length; ti++)
        {
            var tSpec = spec[ti];
            var teamPool = new List<string>(5);
            for (int k = 0; k < 5 && pCursor < people.Length; k++) teamPool.Add(people[pCursor++]);
            if (teamPool.Count == 0) teamPool.Add(people[ti % people.Length]);

            var projects = new List<SemanticProject>(tSpec.Projects.Length);
            int openCount = 0;
            int doneCount = 0;
            int totalCount = 0;

            for (int pi = 0; pi < tSpec.Projects.Length; pi++)
            {
                var pSpec = tSpec.Projects[pi];
                string lead = teamPool[rng.Next(teamPool.Count)];
                var tasks = new List<SemanticTask>(pSpec.Nouns.Length);
                int blocked = 0;

                for (int ki = 0; ki < pSpec.Nouns.Length; ki++)
                {
                    int sIdx = rng.PickWeighted(statusWeights);
                    string st = statuses[sIdx];
                    if (st == "Blocked" && ++blocked > 2) st = "To Do";
                    string verb = verbs[rng.Next(verbs.Length)];
                    string assignee = teamPool[rng.Next(teamPool.Count)];
                    int p = pts[rng.Next(pts.Length)];
                    tasks.Add(new SemanticTask($"t-{ti}-{pi}-{ki}", $"{verb} {pSpec.Nouns[ki]}", assignee, st, p));
                    totalCount++;
                    if (st == "Done") doneCount++;
                    else openCount++;
                }

                // Order Done -> In Review -> In Progress -> Blocked -> To Do
                tasks.Sort(static (a, b) => StatusRank(a.Status).CompareTo(StatusRank(b.Status)));
                int pct = tasks.Count > 0 ? (int)Math.Round(100.0 * tasks.Count(t => t.Status == "Done") / tasks.Count) : 0;
                projects.Add(new SemanticProject($"p-{ti}-{pi}", pSpec.Name, lead, pct, tasks, pSpec.Pitch));
            }

            int teamPct = totalCount > 0 ? (int)Math.Round(100.0 * doneCount / totalCount) : 0;
            teams.Add(new SemanticTeam($"team-{ti}", tSpec.Team, tSpec.Desc, teamPool.Count, teamPct, openCount, projects, teamPool[0]));
        }

        return teams;
    }

    private static int StatusRank(string s) => s switch
    {
        "Done" => 0,
        "In Review" => 1,
        "In Progress" => 2,
        "Blocked" => 3,
        _ => 4,
    };
}

internal sealed class SemanticZoomTourClock
{
    public const double ReducedDwellSeconds = 2.4;
    public const double FinishDelaySeconds = 0.2;

    private enum Phase { Idle, Travelling, Dwelling, Finishing }

    private Phase _phase = Phase.Idle;
    private double _remaining;
    private int _stops;

    public int StopIndex { get; private set; } = -1;
    public bool IsPlaying => _phase != Phase.Idle;
    public double DwellSeconds { get; set; } = 1.5;
    public bool IsReduced { get; set; }

    public int Start(int stopCount)
    {
        if (stopCount <= 0) { Stop(); return -1; }
        _stops = stopCount;
        StopIndex = 0;
        _phase = Phase.Travelling;
        _remaining = 0;
        return 0;
    }

    public void Stop()
    {
        _phase = Phase.Idle;
        StopIndex = -1;
        _remaining = 0;
    }

    /// <summary>Returns next stop index to fly to, -2 if finished, or -1 for no action.</summary>
    public int Advance(double dt, bool cameraMoving)
    {
        switch (_phase)
        {
            case Phase.Travelling:
                if (cameraMoving) return -1;
                if (StopIndex >= _stops - 1) { _phase = Phase.Finishing; _remaining = FinishDelaySeconds; }
                else { _phase = Phase.Dwelling; _remaining = IsReduced ? ReducedDwellSeconds : DwellSeconds; }
                return -1;
            case Phase.Dwelling:
                _remaining -= dt;
                if (_remaining > 0) return -1;
                StopIndex++;
                _phase = Phase.Travelling;
                return StopIndex;
            case Phase.Finishing:
                _remaining -= dt;
                if (_remaining > 0) return -1;
                Stop();
                return -2;
            default:
                return -1;
        }
    }
}
