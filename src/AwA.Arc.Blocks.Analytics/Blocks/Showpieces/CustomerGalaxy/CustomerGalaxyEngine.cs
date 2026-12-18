using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.Blocks;

internal sealed class GalaxyGroupInfo
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public string Subtitle { get; init; } = "";
    public int Count;
    public double TotalMrr;
    public ShowpiecePoint Center;
    public double Radius;
}

internal sealed class GalaxyGroupSet
{
    public required string Key { get; init; }
    public required string Header { get; init; }
    public required GalaxyGroupInfo[] Groups { get; init; }
    public required int[] GroupOf { get; init; }
    public required double[] LocalX { get; init; }
    public required double[] LocalY { get; init; }
    public bool HasGeometry { get; init; }
    public ShowpieceRect ContentBounds { get; init; }
}

internal sealed class GalaxyModel
{
    public const uint Seed = 1729;

    public required IReadOnlyList<GalaxyCustomer> Customers { get; init; }
    public required double[] Radius { get; init; }
    public required double[] Rho { get; init; }
    public required double[] Theta { get; init; }
    public required double[] DriftRadius { get; init; }
    public required double[] DriftAngle { get; init; }
    public required double[] DriftRate { get; init; }
    public required double[] DriftPhase { get; init; }
    public required int[] HealthIndex { get; init; } // 0=Growing, 1=Steady, 2=Cooling, 3=At risk
    public required double CoreRadius { get; init; }
    public required double TotalMrr { get; init; }
    public required Dictionary<string, GalaxyGroupSet> Groupings { get; init; }

    public int Count => Customers.Count;
}

internal static class GalaxyLayoutMath
{
    public const double Squash = 0.677;
    public const double RotationSpeed = 0.028;
    public const double MinDotRadius = 0.74;
    public const double DotRadiusBase = 0.30;
    public const double DotRadiusPerRootMrr = 0.028;
    public const double ReferenceCoreRadius = 95;
    public const double ArmLength = 140;
    public static readonly double ArmTwist = 1.25 * Math.PI / 180;
    public const double DepthDivisor = 1500;
    public const double PackDensity = 0.58;
    public const double CoreDensity = 0.54;
    public const double MinCellRadius = 1.1;
    public const double CoreShare = 0.21;
    public const double HaloShare = 0.05;
    public const double AllFrameWidth = 391;
    public const double AllFrameHeight = 312.5;
    public const double LabelGap = 10;
    public const double LabelHeight = 37.4;
    public const double ClusterGap = 24;
    public const double LabelDiscGap = 8;
    public const double ArrangeScale = 0.85;
    public const double FlightFill = 0.75;
    public const double DimFactor = 0.16;

    public const double MorphOmega = 8.3;
    public const double MorphDamping = 0.85;
    public const double MorphSwirl = 0.35;
    public const double RadiusOmega = 8.3;
    public const double SwellSize = 0.3;
    public const double SwellSpeed = 900;
    public const double SpinDecayRate = 2.55;
    public const double SpinRecoverRate = 2.7;
    public const double DimRate = 15;
    public const double InitialAngle = 2.4;

    private static readonly double[] s_directions = [180, 0, 128, -57, -120, 52, 90, -90, 160, 20, -160, -20];

    public static double DotRadius(double mrr) =>
        Math.Max(MinDotRadius, DotRadiusBase + DotRadiusPerRootMrr * Math.Sqrt(Math.Max(0, mrr)));

    public static double DepthScale(double toward) => 1 + toward / DepthDivisor;

    public static int HealthToIndex(string health) => health.ToLowerInvariant() switch
    {
        "growing" or "healthy" => 0,
        "steady" => 1,
        "cooling" or "watch" => 2,
        _ => 3, // at-risk / At Risk
    };

    public static string HealthLabel(int index) => index switch
    {
        0 => "Growing",
        1 => "Steady",
        2 => "Cooling",
        _ => "At risk",
    };

    public static double AllFit(ShowpieceSize stage, double coreRadius)
    {
        double size = Math.Max(1e-3, coreRadius / ReferenceCoreRadius);
        double sx = (stage.Width - 55) / (AllFrameWidth * size);
        double sy = (stage.Height - 47.5) / (AllFrameHeight * size);
        return Math.Max(0.05, Math.Min(sx, sy));
    }

    public static ShowpieceRect AllContent(double coreRadius, double fit)
    {
        double size = coreRadius / ReferenceCoreRadius;
        double w = AllFrameWidth * size;
        double h = AllFrameHeight * size;
        double extra = (30.75 - 16.75) / Math.Max(1e-6, fit);
        return new ShowpieceRect(-w / 2, -h / 2, w, h + extra);
    }

    public static (ShowpiecePoint Center, double Scale) ClusterFlight(ShowpiecePoint center, double radius, ShowpieceSize stage)
    {
        double discH = Math.Max(12, radius * 2 + LabelGap + LabelHeight);
        double scale = Math.Min(stage.Width * 0.72 / Math.Max(12, radius * 2), stage.Height * FlightFill / discH);
        return (new ShowpiecePoint(center.X, center.Y - (LabelGap + LabelHeight) * 0.25), Math.Max(0.1, scale));
    }

    private static GalaxyModel? s_defaultModel;

    public static GalaxyModel GetOrBuildModel(IReadOnlyList<GalaxyCustomer> input, IReadOnlyList<GalaxyCustomer> defaultCustomers)
    {
        if (ReferenceEquals(input, defaultCustomers))
            return s_defaultModel ??= BuildModel(input);
        return BuildModel(input);
    }

    public static GalaxyModel BuildModel(IReadOnlyList<GalaxyCustomer> input)
    {
        // Sort largest MRR first (copy so input isn't mutated)
        var sorted = input.OrderByDescending(c => c.MrrUsd).ToArray();
        int n = sorted.Length;
        var radius = new double[n];
        var rho = new double[n];
        var theta = new double[n];
        var driftR = new double[n];
        var driftA = new double[n];
        var driftRate = new double[n];
        var driftPhase = new double[n];
        var healthIdx = new int[n];
        double totalMrr = 0;

        for (int i = 0; i < n; i++)
        {
            double mrr = sorted[i].MrrUsd;
            totalMrr += mrr;
            radius[i] = DotRadius(mrr);
            healthIdx[i] = HealthToIndex(sorted[i].HealthBand);
        }

        var seed = new ShowpieceSeed(GalaxyModel.Seed);
        double core = LayoutSpiral(radius, seed, rho, theta, driftR, driftA, driftRate, driftPhase);

        var groupings = new Dictionary<string, GalaxyGroupSet>(StringComparer.OrdinalIgnoreCase)
        {
            ["plan"] = BuildGroupSet("plan", "Plan", sorted, radius, c => c.Tier, c => c.Tier, new ShowpieceSeed(GalaxyModel.Seed + 101)),
            ["region"] = BuildGroupSet("region", "Region", sorted, radius, c => c.Region, c => c.Region, new ShowpieceSeed(GalaxyModel.Seed + 202)),
            ["health"] = BuildGroupSet("health", "Health", sorted, radius,
                c => HealthLabel(HealthToIndex(c.HealthBand)),
                c => HealthLabel(HealthToIndex(c.HealthBand)),
                new ShowpieceSeed(GalaxyModel.Seed + 303)),
            ["industry"] = BuildGroupSet("industry", "Industry", sorted, radius, c => c.Industry, c => c.Industry, new ShowpieceSeed(GalaxyModel.Seed + 404)),
        };

        return new GalaxyModel
        {
            Customers = sorted,
            Radius = radius,
            Rho = rho,
            Theta = theta,
            DriftRadius = driftR,
            DriftAngle = driftA,
            DriftRate = driftRate,
            DriftPhase = driftPhase,
            HealthIndex = healthIdx,
            CoreRadius = core,
            TotalMrr = totalMrr,
            Groupings = groupings,
        };
    }

    private static double LayoutSpiral(
        ReadOnlySpan<double> radii, ShowpieceSeed seed,
        Span<double> rho, Span<double> theta,
        Span<double> driftRadius, Span<double> driftAngle, Span<double> driftRate, Span<double> driftPhase)
    {
        int n = radii.Length;
        if (n == 0) return ReferenceCoreRadius;
        int coreCount = n <= 24 ? n : Math.Min(n, Math.Max(24, (int)Math.Round(n * CoreShare)));
        double golden = Math.PI * (3 - Math.Sqrt(5));
        double jitterAngle = 5 * Math.PI / 180;
        double area = 0;

        for (int i = 0; i < coreCount; i++)
        {
            double cell = Math.Max(radii[i], MinCellRadius);
            double a = cell * cell;
            double r = i == 0 ? 0 : Math.Sqrt((area + a * 0.5) / CoreDensity);
            area += a;
            r = Math.Max(0, r + seed.NextRange(-0.8, 0.8));
            rho[i] = r;
            theta[i] = i * golden + seed.NextRange(-jitterAngle, jitterAngle);
        }

        double core = Math.Max(4, Math.Sqrt(area / CoreDensity));
        double size = core / ReferenceCoreRadius;
        int rest = n - coreCount;
        for (int j = 0; j < rest; j++)
        {
            int i = coreCount + j;
            double q = rest > 1 ? j / (double)(rest - 1) : 0;
            if (seed.NextDouble() < HaloShare)
            {
                rho[i] = (120 + 140 * seed.NextDouble()) * size;
                theta[i] = seed.NextDouble() * 2 * Math.PI;
                continue;
            }
            int arm = seed.NextDouble() < 0.5 ? 0 : 1;
            double u = Math.Pow(Math.Clamp(0.5 * q + 0.5 * seed.NextDouble(), 0, 1), 1.9);
            double along = ArmLength * u;
            double r0 = core + along * size;
            double t0 = arm * Math.PI - ArmTwist * along;
            double spread = (4 + 6 * u) * size * seed.NextGaussian();
            double c = Math.Cos(t0), s = Math.Sin(t0);
            double k = ArmTwist / Math.Max(1e-6, size);
            double tx = c + r0 * k * s;
            double ty = s - r0 * k * c;
            double tl = Math.Sqrt(tx * tx + ty * ty);
            double px = r0 * c + spread * -ty / tl;
            double py = r0 * s + spread * tx / tl;
            rho[i] = Math.Sqrt(px * px + py * py);
            theta[i] = Math.Atan2(py, px);
        }

        double outer = 255 * size;
        for (int i = 0; i < n; i++)
        {
            double reach = Math.Clamp(rho[i] / Math.Max(1, outer), 0, 1.2);
            driftRadius[i] = (3 + 12 * reach) * (0.6 + 0.4 * seed.NextDouble()) * size;
            driftAngle[i] = (1 + 2 * seed.NextDouble()) * Math.PI / 180;
            driftRate[i] = 2 * Math.PI / (120 + 120 * seed.NextDouble());
            driftPhase[i] = seed.NextDouble() * 2 * Math.PI;
        }

        return core;
    }

    private static GalaxyGroupSet BuildGroupSet(
        string key, string header, GalaxyCustomer[] sorted, double[] radii,
        Func<GalaxyCustomer, string> keyOf, Func<GalaxyCustomer, string> labelOf, ShowpieceSeed seed)
    {
        int n = sorted.Length;
        var buckets = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < n; i++)
        {
            string gk = string.IsNullOrWhiteSpace(keyOf(sorted[i])) ? "Other" : keyOf(sorted[i]);
            if (!buckets.TryGetValue(gk, out var list))
            {
                list = new List<int>();
                buckets[gk] = list;
                labels[gk] = string.IsNullOrWhiteSpace(labelOf(sorted[i])) ? gk : labelOf(sorted[i]);
            }
            list.Add(i);
        }

        // Order clusters by total MRR descending
        var ordered = buckets
            .Select(kv => (Key: kv.Key, Label: labels[kv.Key], Indices: kv.Value, TotalMrr: kv.Value.Sum(idx => sorted[idx].MrrUsd)))
            .OrderByDescending(g => g.TotalMrr)
            .ToArray();

        int gc = ordered.Length;
        var groups = new GalaxyGroupInfo[gc];
        var groupOf = new int[n];
        var localX = new double[n];
        var localY = new double[n];
        var clusterRadii = new double[gc];
        var labelSizes = new ShowpieceSize[gc];

        for (int g = 0; g < gc; g++)
        {
            var item = ordered[g];
            int cnt = item.Indices.Count;
            var mRadii = new double[cnt];
            var mx = new double[cnt];
            var my = new double[cnt];
            for (int k = 0; k < cnt; k++) mRadii[k] = radii[item.Indices[k]];
            double rad = PackCluster(mRadii, seed, mx, my);
            for (int k = 0; k < cnt; k++)
            {
                int idx = item.Indices[k];
                groupOf[idx] = g;
                localX[idx] = mx[k];
                localY[idx] = my[k];
            }
            clusterRadii[g] = rad;
            labelSizes[g] = new ShowpieceSize(Math.Max(78, item.Label.Length * 8.5) / ArrangeScale, LabelHeight / ArrangeScale);
            groups[g] = new GalaxyGroupInfo
            {
                Key = item.Key,
                Label = item.Label,
                Subtitle = $"{ShowpieceFormat.CompactCurrency(item.TotalMrr)} · {ShowpieceFormat.Grouped(cnt)}",
                Count = cnt,
                TotalMrr = item.TotalMrr,
                Radius = rad,
            };
        }

        Span<ShowpiecePoint> centers = stackalloc ShowpiecePoint[gc];
        ArrangeClusters(clusterRadii, labelSizes, LabelGap / ArrangeScale, ClusterGap / ArrangeScale, LabelDiscGap / ArrangeScale, centers);

        double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        for (int g = 0; g < gc; g++)
        {
            groups[g].Center = centers[g];
            double r = clusterRadii[g];
            double lw = labelSizes[g].Width * 0.5;
            double lh = LabelGap / ArrangeScale + labelSizes[g].Height;
            minX = Math.Min(minX, Math.Min(centers[g].X - r, centers[g].X - lw));
            maxX = Math.Max(maxX, Math.Max(centers[g].X + r, centers[g].X + lw));
            minY = Math.Min(minY, centers[g].Y - r - lh);
            maxY = Math.Max(maxY, centers[g].Y + r);
        }

        var bounds = gc > 0 ? new ShowpieceRect(minX, minY, maxX - minX, maxY - minY) : new ShowpieceRect(-150, -120, 300, 240);
        return new GalaxyGroupSet
        {
            Key = key,
            Header = header,
            Groups = groups,
            GroupOf = groupOf,
            LocalX = localX,
            LocalY = localY,
            HasGeometry = true,
            ContentBounds = bounds,
        };
    }

    private static double PackCluster(ReadOnlySpan<double> radii, ShowpieceSeed seed, Span<double> x, Span<double> y)
    {
        double golden = Math.PI * (3 - Math.Sqrt(5));
        double jitter = 6 * Math.PI / 180;
        double area = 0;
        double outer = 0;
        for (int i = 0; i < radii.Length; i++)
        {
            double cell = Math.Max(radii[i], MinCellRadius);
            double a = cell * cell;
            double r = i == 0 ? 0 : Math.Sqrt((area + a * 0.5) / PackDensity);
            area += a;
            r = Math.Max(0, r + seed.NextRange(-0.45, 0.45) * cell);
            double angle = i * golden + seed.NextRange(-jitter, jitter);
            x[i] = r * Math.Cos(angle);
            y[i] = r * Math.Sin(angle);
            outer = Math.Max(outer, r + radii[i]);
        }
        return Math.Max(outer, radii.Length > 0 ? radii[0] : 1);
    }

    private static void ArrangeClusters(
        ReadOnlySpan<double> radii, ReadOnlySpan<ShowpieceSize> labels,
        double labelGap, double gap, double labelDiscGap, Span<ShowpiecePoint> centers)
    {
        if (radii.Length == 0) return;
        centers[0] = default;
        double golden = 180 * (3 - Math.Sqrt(5));
        for (int k = 1; k < radii.Length; k++)
        {
            double degrees = k - 1 < s_directions.Length ? s_directions[k - 1] : s_directions[^1] + golden * (k - s_directions.Length);
            double angle = degrees * Math.PI / 180;
            double dx = Math.Cos(angle), dy = Math.Sin(angle);
            double t = Math.Max(0, radii[0] * 0.5);
            double step = Math.Max(0.5, radii[k] * 0.05);
            for (int guard = 0; guard < 3500; guard++)
            {
                var cand = new ShowpiecePoint(dx * t, dy * t);
                if (IsClear(cand, k, radii, labels, labelGap, gap, labelDiscGap, centers))
                {
                    centers[k] = cand;
                    break;
                }
                t += step;
                centers[k] = cand;
            }
        }
    }

    private static bool IsClear(
        ShowpiecePoint c, int k, ReadOnlySpan<double> radii, ReadOnlySpan<ShowpieceSize> labels,
        double labelGap, double gap, double labelDiscGap, ReadOnlySpan<ShowpiecePoint> centers)
    {
        var rect = LabelRect(c, radii[k], labels[k], labelGap);
        for (int j = 0; j < k; j++)
        {
            var other = centers[j];
            var otherRect = LabelRect(other, radii[j], labels[j], labelGap);
            if ((c - other).Length < radii[k] + radii[j] + gap) return false;
            if (RectDist(rect, otherRect) < gap) return false;
            if (CircleRectDist(c, radii[k], otherRect) < labelDiscGap || CircleRectDist(other, radii[j], rect) < labelDiscGap) return false;
        }
        return true;
    }

    private static ShowpieceRect LabelRect(ShowpiecePoint center, double radius, ShowpieceSize label, double labelGap) =>
        new(center.X - label.Width * 0.5, center.Y - radius - labelGap - label.Height, label.Width, label.Height);

    private static double RectDist(ShowpieceRect a, ShowpieceRect b)
    {
        double dx = Math.Max(0, Math.Max(a.Left - b.Right, b.Left - a.Right));
        double dy = Math.Max(0, Math.Max(a.Top - b.Bottom, b.Top - a.Bottom));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double CircleRectDist(ShowpiecePoint c, double r, ShowpieceRect rect)
    {
        double nx = Math.Clamp(c.X, rect.Left, rect.Right);
        double ny = Math.Clamp(c.Y, rect.Top, rect.Bottom);
        return Math.Max(0, ShowpieceHelpers.Hypot(c.X - nx, c.Y - ny) - r);
    }

    /// <summary>Creates the official 2,400-account seeded dataset (seed 1729, ~$6M MRR across 4 plans, 4 regions, 6 industries, 4 health states).</summary>
    public static IReadOnlyList<GalaxyCustomer> CreateSeededCustomers(uint seed = GalaxyModel.Seed)
    {
        string[] prefixes =
        [
            "Alder", "Birchline", "Cobalt", "Driftwood", "Everly", "Fernhill", "Glasshouse", "Halcyon", "Ironvale", "Juniper",
            "Kestrel", "Lanternfield", "Mossgate", "Northwind", "Opaline", "Pinecrest", "Quillstone", "Ridgeway", "Saltmarsh",
            "Tamarack", "Umberly", "Vantage", "Willowmere", "Yarrow", "Zephyr", "Ashgrove", "Brightwater", "Copperleaf",
            "Duneview", "Emberly"
        ];
        string[] firstNames = ["Ada", "Bruno", "Celia", "Dario", "Elin", "Farah", "Gideon", "Hana", "Ivo", "Jonah", "Kaia", "Lior", "Mira", "Nils", "Odette", "Pavel", "Rhea", "Soren", "Talia", "Viktor"];
        string[] lastNames = ["Abernathy", "Bellweather", "Castellan", "Dunmore", "Eastbrook", "Fairholm", "Greaves", "Hollins", "Ingram", "Jessop", "Kirkwood", "Lindqvist", "Marchetti", "Northcott", "Okafor", "Penhallow", "Quarles", "Rosales", "Silvermane", "Thornbury"];
        (string Key, string Label, int Count, double Median, double Sigma, double Low, double High)[] plans =
        [
            ("solo", "Solo", 1350, 140, 0.55, 25, 480),
            ("team", "Team", 690, 1250, 0.6, 400, 3600),
            ("business", "Business", 290, 6200, 0.5, 2200, 16000),
            ("corporate", "Corporate", 70, 36500, 0.55, 9000, 95000),
        ];
        (string Label, double Weight)[] regions = [("Aurora", 1000), ("Meridian", 780), ("Harbor", 420), ("Highlands", 200)];
        (string Label, string Suffix, double Weight, double CorpWeight)[] industries =
        [
            ("Analytics", "Labs", 30, 36),
            ("Banking", "Bank", 16, 30),
            ("Biotech", "Clinic", 17, 12),
            ("Commerce", "Market", 13, 9),
            ("Gaming", "Games", 11, 6),
            ("Shipping", "Freight", 13, 7),
        ];
        string[] altSuffixes = ["Systems", "Works", "Studio", "Group"];
        string[][] notes =
        [
            ["Seats up this quarter", "Added a new workspace", "Upgrade call booked", "Second team onboarded"],
            ["Usage steady", "Renewal on track", "Quarterly review done", "No open tickets"],
            ["Logins down this month", "Champion changed roles", "Fewer active seats"],
            ["Renewal in 12 days, no reply", "Open escalation", "Evaluating alternatives", "Payment failed twice"],
        ];

        var rng = new ShowpieceSeed(seed);
        var list = new List<GalaxyCustomer>(2400);
        var names = new HashSet<string>(StringComparer.Ordinal);
        double[] regWeights = [1000, 780, 420, 200];
        double[] indWeights = [30, 16, 17, 13, 11, 13];
        double[] corpIndWeights = [36, 30, 12, 9, 6, 7];

        int num = 0;
        foreach (var plan in plans)
        {
            for (int i = 0; i < plan.Count; i++)
            {
                double raw = Math.Exp(Math.Log(plan.Median) + plan.Sigma * rng.NextGaussian());
                double mrr = Math.Clamp(raw, plan.Low, plan.High);
                mrr = mrr >= 1000 ? Math.Round(mrr / 50) * 50 : mrr >= 100 ? Math.Round(mrr / 10) * 10 : Math.Round(mrr);

                var region = regions[rng.PickWeighted(regWeights)];
                bool corp = plan.Key == "corporate";
                var ind = industries[rng.PickWeighted(corp ? corpIndWeights : indWeights)];

                double growth = plan.Key switch { "corporate" => 0.16, "business" => 0.13, "team" => 0.09, _ => 0.07 };
                double risk = plan.Key switch { "corporate" => 0.07, "solo" => 0.11, _ => 0.10 };
                int hIdx = rng.PickWeighted([growth, 0.70, 0.11, risk]);
                string health = HealthLabel(hIdx);

                string prefix = prefixes[rng.Next(prefixes.Length)];
                string suffix = rng.NextDouble() < 0.7 ? ind.Suffix : altSuffixes[rng.Next(altSuffixes.Length)];
                string name = $"{prefix} {suffix}";
                for (int dup = 2; !names.Add(name); dup++) name = $"{prefix} {suffix} {dup}";

                bool selfServe = plan.Key == "solo" || (plan.Key == "team" && rng.NextDouble() < 0.4);
                string owner = selfServe ? "Self-serve" : $"{firstNames[rng.Next(firstNames.Length)]} {lastNames[rng.Next(lastNames.Length)]}";
                string note = notes[hIdx][rng.Next(notes[hIdx].Length)];
                int seats = Math.Max(1, (int)Math.Round(mrr / 45.0));

                list.Add(new GalaxyCustomer(
                    $"acct-{++num:D4}", name, plan.Label, health, mrr * 12.0, seats, 0, 0,
                    Region: region.Label, Industry: ind.Label, Owner: owner, Note: note));
            }
        }
        list.Sort(static (a, b) => b.ArrUsd.CompareTo(a.ArrUsd));
        return list;
    }
}

internal sealed class CustomerGalaxyField
{
    private const byte Settled = 0;
    private const byte Holding = 1;
    private const byte Wandering = 2;
    private const byte Springing = 3;

    private GalaxyModel? _model;
    private GalaxyGroupSet? _layout;
    private GalaxyGroupSet? _dimSet;

    public double[] X { get; private set; } = [];
    public double[] Y { get; private set; } = [];
    public double[] R { get; private set; } = [];
    private double[] _dx = [];
    private double[] _dy = [];
    private double[] _vx = [];
    private double[] _vy = [];
    private double[] _dr = [];
    private double[] _vr = [];
    private double[] _swell = [];
    private double[] _launch = [];
    private double[] _wanderEnd = [];
    private double[] _wx = [];
    private double[] _wy = [];
    private byte[] _phase = [];
    private double[] _dim = [];
    private double[] _dimTarget = [];
    private int _moving;
    private double _morphClock;
    private uint _morphCount;
    private int _version;

    public double Angle { get; set; } = GalaxyLayoutMath.InitialAngle;
    public double Spin { get; set; } = 1;
    public double DriftClock { get; set; }
    public GalaxyModel? Model => _model;
    public GalaxyGroupSet? Layout => _layout;
    public GalaxyGroupSet? DimSet => _dimSet;
    public int Count => _model?.Count ?? 0;
    public int Version => _version;
    public bool IsMorphing => _moving > 0;

    public bool IsDimming
    {
        get
        {
            for (int g = 0; g < _dim.Length; g++)
                if (_dim[g] != _dimTarget[g]) return true;
            return false;
        }
    }

    public bool HasActiveDim
    {
        get
        {
            for (int g = 0; g < _dim.Length; g++)
                if (_dim[g] < 0.995 || _dimTarget[g] < 0.995) return true;
            return false;
        }
    }

    public double CurrentDimValue
    {
        get
        {
            double min = 1.0;
            for (int g = 0; g < _dim.Length; g++)
                if (_dim[g] < min) min = _dim[g];
            return min;
        }
    }

    public double DimOf(int dotIndex)
    {
        if (_dimSet is null || (uint)dotIndex >= (uint)_dimSet.GroupOf.Length) return 1.0;
        int g = _dimSet.GroupOf[dotIndex];
        return (uint)g < (uint)_dim.Length ? _dim[g] : 1.0;
    }

    public void Load(GalaxyModel model, GalaxyGroupSet? layout)
    {
        _model = model;
        int n = model.Count;
        if (X.Length != n)
        {
            X = new double[n]; Y = new double[n]; R = new double[n];
            _dx = new double[n]; _dy = new double[n]; _vx = new double[n]; _vy = new double[n];
            _dr = new double[n]; _vr = new double[n]; _swell = new double[n];
            _launch = new double[n]; _wanderEnd = new double[n]; _wx = new double[n]; _wy = new double[n];
            _phase = new byte[n];
        }
        else
        {
            Array.Clear(_phase);
            Array.Clear(_swell);
        }
        _layout = layout;
        SetDimSet(layout ?? model.Groupings["health"]);
        _moving = 0;
        var (sinA, cosA) = Math.SinCos(Angle);
        for (int i = 0; i < n; i++) TargetWithTrig(i, cosA, sinA, out X[i], out Y[i], out R[i]);
        _version++;
    }

    public void MorphTo(GalaxyGroupSet? layout, bool animate)
    {
        if (_model is null) return;
        _layout = layout;
        SetDimSet(layout ?? _model.Groupings["health"]);
        int n = _model.Count;
        if (!animate)
        {
            _moving = 0;
            var (sinA0, cosA0) = Math.SinCos(Angle);
            for (int i = 0; i < n; i++)
            {
                _phase[i] = Settled;
                _swell[i] = 0;
                TargetWithTrig(i, cosA0, sinA0, out X[i], out Y[i], out R[i]);
            }
            _version++;
            return;
        }

        _morphClock = 0;
        _morphCount++;
        var seed = new ShowpieceSeed(GalaxyModel.Seed + _morphCount * 7919u);
        _moving = n;
        var (sinA, cosA) = Math.SinCos(Angle);
        for (int i = 0; i < n; i++)
        {
            TargetWithTrig(i, cosA, sinA, out double tx, out double ty, out double tr);
            bool flying = _phase[i] == Springing && (_vx[i] * _vx[i] + _vy[i] * _vy[i]) > 2500;
            _dx[i] = X[i];
            _dy[i] = Y[i];
            _dr[i] = R[i] - tr;
            _vr[i] = flying ? _vr[i] : 0;
            double lag = seed.NextDouble() < 0.7 ? 0 : 0.08 + 0.10 * seed.NextDouble();
            double wander = 0.08 + 0.10 * seed.NextDouble();
            double speed = 30 + 70 * seed.NextDouble();
            double heading = seed.NextDouble() * 2 * Math.PI;
            if (flying)
            {
                _launch[i] = 0;
                _wanderEnd[i] = 0;
                _dx[i] = X[i] - tx;
                _dy[i] = Y[i] - ty;
                _phase[i] = Springing;
                continue;
            }
            _launch[i] = lag;
            _wanderEnd[i] = lag + wander;
            var (sinH, cosH) = Math.SinCos(heading);
            _wx[i] = speed * cosH;
            _wy[i] = speed * sinH;
            _vx[i] = 0;
            _vy[i] = 0;
            _phase[i] = Holding;
        }
        _version++;
    }

    private void SetDimSet(GalaxyGroupSet set)
    {
        if (ReferenceEquals(_dimSet, set)) return;
        _dimSet = set;
        _dim = new double[set.Groups.Length];
        _dimTarget = new double[set.Groups.Length];
        Array.Fill(_dim, 1.0);
        Array.Fill(_dimTarget, 1.0);
    }

    public void DimAllBut(int keep, bool animate)
    {
        for (int g = 0; g < _dimTarget.Length; g++)
        {
            double target = keep < 0 || g == keep ? 1.0 : GalaxyLayoutMath.DimFactor;
            _dimTarget[g] = target;
            if (!animate) _dim[g] = target;
        }
        _version++;
    }

    public void Target(int i, out double x, out double y, out double r)
    {
        var (sinA, cosA) = Math.SinCos(Angle);
        TargetWithTrig(i, cosA, sinA, out x, out y, out r);
    }

    private void TargetWithTrig(int i, double cosA, double sinA, out double x, out double y, out double r)
    {
        var model = _model!;
        if (_layout is { HasGeometry: true } layout)
        {
            int g = layout.GroupOf[i];
            double lx = layout.LocalX[i], ly = layout.LocalY[i];
            var center = layout.Groups[g].Center;
            x = center.X + lx * cosA - ly * sinA;
            y = center.Y + lx * sinA + ly * cosA;
            r = model.Radius[i];
            return;
        }
        double driftRate = model.DriftRate[i];
        double driftPhase = model.DriftPhase[i];
        double rho = model.Rho[i] + model.DriftRadius[i] * Math.Sin(driftRate * DriftClock + driftPhase);
        double theta = model.Theta[i] + Angle +
                       model.DriftAngle[i] * Math.Sin(driftRate * 0.83 * DriftClock + driftPhase * 1.7);
        var (sinT, cosT) = Math.SinCos(theta);
        double toward = rho * sinT;
        x = rho * cosT;
        y = GalaxyLayoutMath.Squash * toward;
        r = model.Radius[i] * GalaxyLayoutMath.DepthScale(toward);
    }

    public bool Step(double dt, bool animate, bool rotate, double spinTarget)
    {
        if (_model is null || !(dt > 0)) return false;
        dt = Math.Min(dt, 0.1);
        bool moving = false;
        bool layoutMoves = false;

        if (rotate)
        {
            double rate = spinTarget > Spin ? GalaxyLayoutMath.SpinRecoverRate : GalaxyLayoutMath.SpinDecayRate;
            Spin = ShowpieceInertia.Approach(Spin, spinTarget, 1.0 / rate, dt, 1e-3);
            if (Spin > 0)
            {
                Angle += GalaxyLayoutMath.RotationSpeed * Spin * dt;
                DriftClock += Spin * dt;
                layoutMoves = true;
                moving = true;
            }
        }

        if (_moving > 0)
        {
            StepMorph(dt);
            moving = true;
        }
        else if (layoutMoves)
        {
            int n = _model.Count;
            var (sinA, cosA) = Math.SinCos(Angle);
            if (_layout is { HasGeometry: true } layout)
            {
                var groupOf = layout.GroupOf;
                var localX = layout.LocalX;
                var localY = layout.LocalY;
                var groups = layout.Groups;
                var rad = _model.Radius;
                for (int i = 0; i < n; i++)
                {
                    var center = groups[groupOf[i]].Center;
                    double lx = localX[i], ly = localY[i];
                    X[i] = center.X + lx * cosA - ly * sinA;
                    Y[i] = center.Y + lx * sinA + ly * cosA;
                    R[i] = rad[i];
                }
            }
            else
            {
                var rhos = _model.Rho;
                var thetas = _model.Theta;
                var dR = _model.DriftRadius;
                var dA = _model.DriftAngle;
                var dRate = _model.DriftRate;
                var dPhase = _model.DriftPhase;
                var rad = _model.Radius;
                var xs = X;
                var ys = Y;
                var rs = R;
                float clock = (float)DriftClock;
                float clock83 = clock * 0.83f;
                float angle = (float)Angle;
                const float squash = (float)GalaxyLayoutMath.Squash;
                const float invDepthDiv = (float)(1.0 / GalaxyLayoutMath.DepthDivisor);
                for (int i = 0; i < n; i++)
                {
                    float rate = (float)dRate[i];
                    float phase = (float)dPhase[i];
                    float rho = (float)rhos[i] + (float)dR[i] * MathF.Sin(rate * clock + phase);
                    float theta = (float)thetas[i] + angle + (float)dA[i] * MathF.Sin(rate * clock83 + phase * 1.7f);
                    var (sinT, cosT) = MathF.SinCos(theta);
                    float toward = rho * sinT;
                    xs[i] = rho * cosT;
                    ys[i] = squash * toward;
                    rs[i] = rad[i] * (1.0 + toward * invDepthDiv);
                }
            }
        }

        double dimDecay = Math.Exp(-dt * GalaxyLayoutMath.DimRate);
        for (int g = 0; g < _dim.Length; g++)
        {
            if (_dim[g] == _dimTarget[g]) continue;
            _dim[g] = animate ? ShowpieceInertia.ApproachWithDecay(_dim[g], _dimTarget[g], dimDecay, 2e-3) : _dimTarget[g];
            moving = true;
        }

        if (moving) _version++;
        return moving;
    }

    private void StepMorph(double dt)
    {
        double start = _morphClock;
        _morphClock += dt;
        double clock = _morphClock;
        var model = _model!;
        int n = model.Count;
        int steps = Math.Max(1, (int)Math.Ceiling(dt * 120));
        double h = dt / steps;
        double w2 = GalaxyLayoutMath.MorphOmega * GalaxyLayoutMath.MorphOmega;
        double damping = 2 * GalaxyLayoutMath.MorphDamping * GalaxyLayoutMath.MorphOmega;
        double r2 = GalaxyLayoutMath.RadiusOmega * GalaxyLayoutMath.RadiusOmega;
        double rDamping = 2 * GalaxyLayoutMath.RadiusOmega;
        double swellDecay = 1 - Math.Exp(-dt / 0.12);
        const double invSwellSpeed = 1.0 / GalaxyLayoutMath.SwellSpeed;
        const double swellSpeedSq = GalaxyLayoutMath.SwellSpeed * GalaxyLayoutMath.SwellSpeed;
        var (sinA, cosA) = Math.SinCos(Angle);

        var layout = _layout is { HasGeometry: true } l ? l : null;
        var groupOf = layout?.GroupOf;
        var localX = layout?.LocalX;
        var localY = layout?.LocalY;
        var groups = layout?.Groups;

        var rhos = model.Rho;
        var thetas = model.Theta;
        var dR = model.DriftRadius;
        var dA = model.DriftAngle;
        var dRate = model.DriftRate;
        var dPhase = model.DriftPhase;
        var rad = model.Radius;
        float fClock = (float)DriftClock;
        float fClock83 = fClock * 0.83f;
        float fAngle = (float)Angle;
        const float squash = (float)GalaxyLayoutMath.Squash;
        const float invDepthDiv = (float)(1.0 / GalaxyLayoutMath.DepthDivisor);

        var xs = X; var ys = Y; var rs = R;
        var phaseArr = _phase;
        var dxArr = _dx; var dyArr = _dy; var vxArr = _vx; var vyArr = _vy;
        var drArr = _dr; var vrArr = _vr; var swellArr = _swell;
        var launchArr = _launch; var wanderEndArr = _wanderEnd; var wxArr = _wx; var wyArr = _wy;

        int moving = 0;
        for (int i = 0; i < n; i++)
        {
            double tx, ty, tr;
            if (layout is not null)
            {
                var center = groups![groupOf![i]].Center;
                double lx = localX![i], ly = localY![i];
                tx = center.X + lx * cosA - ly * sinA;
                ty = center.Y + lx * sinA + ly * cosA;
                tr = rad[i];
            }
            else
            {
                float rate = (float)dRate[i];
                float ph = (float)dPhase[i];
                float rho = (float)rhos[i] + (float)dR[i] * MathF.Sin(rate * fClock + ph);
                float theta = (float)thetas[i] + fAngle + (float)dA[i] * MathF.Sin(rate * fClock83 + ph * 1.7f);
                var (sinT, cosT) = MathF.SinCos(theta);
                float toward = rho * sinT;
                tx = rho * cosT;
                ty = squash * toward;
                tr = rad[i] * (1.0 + toward * invDepthDiv);
            }

            byte phase = phaseArr[i];
            if (phase == Settled)
            {
                xs[i] = tx; ys[i] = ty; rs[i] = tr;
                continue;
            }

            if (phase == Holding || phase == Wandering)
            {
                if (clock > launchArr[i])
                {
                    double from = Math.Max(start, launchArr[i]);
                    double to = Math.Min(clock, wanderEndArr[i]);
                    if (to > from)
                    {
                        double span = to - from;
                        dxArr[i] += wxArr[i] * span;
                        dyArr[i] += wyArr[i] * span;
                    }
                    phase = Wandering;
                }
                if (clock >= wanderEndArr[i])
                {
                    dxArr[i] -= tx;
                    dyArr[i] -= ty;
                    vxArr[i] = wxArr[i];
                    vyArr[i] = wyArr[i];
                    phase = Springing;
                }
                else
                {
                    phaseArr[i] = phase;
                    xs[i] = dxArr[i];
                    ys[i] = dyArr[i];
                    rs[i] = tr + drArr[i];
                    moving++;
                    continue;
                }
            }

            double dx = dxArr[i], dy = dyArr[i], vx = vxArr[i], vy = vyArr[i], dr = drArr[i], vr = vrArr[i];
            for (int s = 0; s < steps; s++)
            {
                double ax = -w2 * (dx + GalaxyLayoutMath.MorphSwirl * dy) - damping * vx;
                double ay = -w2 * (dy - GalaxyLayoutMath.MorphSwirl * dx) - damping * vy;
                vx += ax * h; vy += ay * h;
                dx += vx * h; dy += vy * h;
                double ar = -r2 * dr - rDamping * vr;
                vr += ar * h;
                dr += vr * h;
            }

            double speedSq = vx * vx + vy * vy;
            double swellTarget = speedSq >= swellSpeedSq ? 1.0 : Math.Sqrt(speedSq) * invSwellSpeed;
            double swell = swellArr[i] + (swellTarget - swellArr[i]) * swellDecay;
            if (Math.Abs(dx) < 0.65 && Math.Abs(dy) < 0.65 && speedSq < 20.25 && Math.Abs(dr) < 0.06 && swell < 0.05)
            {
                phaseArr[i] = Settled;
                swellArr[i] = 0;
                xs[i] = tx; ys[i] = ty; rs[i] = tr;
                continue;
            }
            phaseArr[i] = Springing;
            dxArr[i] = dx; dyArr[i] = dy; vxArr[i] = vx; vyArr[i] = vy;
            drArr[i] = dr; vrArr[i] = vr; swellArr[i] = swell;
            xs[i] = tx + dx;
            ys[i] = ty + dy;
            rs[i] = Math.Max(0.05, tr + dr + GalaxyLayoutMath.SwellSize * swell);
            moving++;
        }
        _moving = moving;
    }
}
