using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Health state of a region in <see cref="MultiRegionFailover"/>.</summary>
public enum RegionHealth
{
    Healthy,
    Degraded,
    Down,
    Recovering,
}

/// <summary>Every visible word of a <see cref="MultiRegionFailover"/> (override for another language or domain).</summary>
public sealed class MultiRegionFailoverLabels
{
    public string Users { get; init; } = "Users";
    public string UsersDetail { get; init; } = "worldwide";
    public string Balancer { get; init; } = "Load balancer";
    public string BalancerDetail { get; init; } = "health checks";
    public string App { get; init; } = "App";
    public string AppDetail { get; init; } = "3 instances";
    public string Database { get; init; } = "Database";
    public string Primary { get; init; } = "primary";
    public string Replica { get; init; } = "replica";
    public string CatchingUp { get; init; } = "catching up";
    public string Unavailable { get; init; } = "unavailable";
    public string Healthy { get; init; } = "healthy";
    public string Degraded { get; init; } = "degraded";
    public string Down { get; init; } = "down";
    public string Recovering { get; init; } = "recovering";
    public string FailingOver { get; init; } = "Failing over";
    public string Promoted { get; init; } = "Promoted";
    public Func<string, string> ServedBy { get; init; } = static region => $"→ {region}";
    public Func<double, string> FailoverTime { get; init; } = static seconds => $"failover in {seconds:0.0} s";
    public Func<string, string> Steady { get; init; } = static region => $"Traffic is served from {region}; data replicates to the standby regions";
    public Func<string, string> Failing { get; init; } = static region => $"{region} fails its health checks";
    public Func<string, string> Shifted { get; init; } = static region => $"The load balancer shifts traffic to {region}";
    public Func<string, string> PromotedStep { get; init; } = static region => $"The {region} database is promoted to primary";
    public Func<string, string> Recovered { get; init; } = static region => $"{region} recovers and catches up as a replica";
    public Func<string, string> Failback { get; init; } = static region => $"Planned failback to {region}";
    public string Summary { get; init; } = "A global load balancer serves users from a healthy region and fails over to a standby region, whose database is promoted, when the primary region goes down";
}

/// <summary>
/// An animated multi-region deployment matching official <c>TKCode.Arc.MultiRegionFailover</c> 1:1:
/// a global load balancer routes users to the active region while its primary database replicates to
/// standby regions. Failing a region degrades health checks, shifts traffic, promotes a standby database,
/// and supports recovery catch-up and planned failback. Click any region frame or use <see cref="FailRegion"/> /
/// <see cref="RecoverRegion"/> to drive drills interactively.
/// </summary>
public sealed partial class MultiRegionFailover : Illustration
{
    /// <summary>The regions shown when <see cref="Regions"/> is not set.</summary>
    public static readonly IReadOnlyList<string> DefaultRegions = ["us-east-1", "eu-west-1", "ap-southeast-1"];

    private const double SceneW = 844.0;
    private const double SceneH = 356.0;
    private const double ReplicationHop = 0.7;

    private sealed class Region(
        string name,
        IllustrationGroup group,
        IllustrationNode app,
        IllustrationNode db,
        IllustrationEdge fromBalancer,
        IllustrationEdge appToDb)
    {
        public string Name { get; } = name;
        public IllustrationGroup Group { get; } = group;
        public IllustrationNode App { get; } = app;
        public IllustrationNode Db { get; } = db;
        public IllustrationEdge FromBalancer { get; } = fromBalancer;
        public IllustrationEdge AppToDb { get; } = appToDb;
        public RegionHealth Health { get; set; }
    }

    private readonly Ref<Element> _simBtnSurfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintSimBtnDelegate;

    private MultiRegionFailoverLabels _labels = new();
    private IReadOnlyList<string>? _lastRegionsRef;
    private int _lastRegionsCount = -1;
    private bool _lastIsAutomatic = true;
    private MultiRegionFailoverLabels? _lastLabelsRef;

    private readonly List<Region> _regions = new();
    private readonly List<IllustrationEdge> _links = new();
    private IllustrationNode _users = null!;
    private IllustrationNode _balancer = null!;
    private IllustrationEdge _toBalancer = null!;
    private IllustrationLabel _served = null!;
    private IllustrationLabel _failover = null!;
    private int _primary;
    private int _traffic;
    private double _trafficClock;
    private double _replicationClock;
    private double _failingSince = double.NaN;
    private int _requests;

    /// <summary>The regions (2 or 3 names); defaults to us-east-1, eu-west-1 and ap-southeast-1.</summary>
    public IReadOnlyList<string>? Regions { get; set; }

    /// <summary>Plays the failure and recovery story automatically (default true); false waits for interactive drills.</summary>
    public bool IsAutomatic { get; set; } = true;

    /// <summary>Node titles, badges and caption text of the diagram.</summary>
    public MultiRegionFailoverLabels Labels
    {
        get => _labels;
        set => _labels = value ?? new MultiRegionFailoverLabels();
    }

    /// <summary>Invoked with the newly promoted primary region name when another region's database becomes primary.</summary>
    public Action<string>? PrimaryRegionChanged { get; set; }

    /// <summary>Raised with the 0-based region index when another region's database becomes the primary.</summary>
    public event EventHandler<int>? PrimaryRegionIndexChanged;

    /// <summary>The 0-based index of the region whose database is currently primary.</summary>
    public int PrimaryRegion => _primary;

    /// <summary>The 0-based index of the region the load balancer currently serves traffic from.</summary>
    public int TrafficRegion => _traffic;

    /// <summary>Returns the current health state of region <paramref name="index"/>.</summary>
    public RegionHealth GetRegionHealth(int index)
        => index >= 0 && index < _regions.Count ? _regions[index].Health : RegionHealth.Healthy;

    public override int StepCount => 6;

    protected override string SlotName => "arc-illustration-failover";

    protected override string DefaultAccessibleLabel => "Multi-region failover illustration";

    protected override string EffectiveTitle => Title ?? "Multi-region failover";

    protected override bool HasDynamicBadge => true;

    protected override string? DynamicBadgeText
    {
        get
        {
            if (!string.IsNullOrEmpty(Badge)) return Badge;
            var regions = EffectiveRegions;
            int idx = Math.Clamp(_primary, 0, regions.Count - 1);
            return "Primary: " + regions[idx];
        }
    }

    internal override bool UsesSceneGraph => true;

    internal override double SceneWidth => SceneW;

    internal override double SceneHeight => SceneH;

    private IReadOnlyList<string> EffectiveRegions
    {
        get
        {
            var regions = Regions is { Count: >= 2 } list ? list : DefaultRegions;
            if (regions.Count <= 3) return regions;
            return [regions[0], regions[1], regions[2]];
        }
    }

    protected override void SyncSubclassProps()
    {
        int count = Regions?.Count ?? -1;
        bool needRebuild = _lastLabelsRef is not null
            && (!ReferenceEquals(_lastRegionsRef, Regions)
                || _lastRegionsCount != count
                || _lastIsAutomatic != IsAutomatic
                || !ReferenceEquals(_lastLabelsRef, _labels));

        _lastRegionsRef = Regions;
        _lastRegionsCount = count;
        _lastIsAutomatic = IsAutomatic;
        _lastLabelsRef = _labels;

        if (needRebuild)
        {
            RebuildScene();
        }
    }

    protected override Node? BuildHeaderExtra()
    {
        _paintSimBtnDelegate ??= PaintSimulateButton;
        var labelSurface = new DrawingSurface(_paintSimBtnDelegate)
        {
            Ref = _simBtnSurfaceRef,
            Width = 108f,
            Height = 16f,
            Class = "block pointer-events-none",
            Style = "width: 108px; height: 16px;",
        };

        var btn = new UIButton
        {
            Class = "inline-flex h-7 items-center justify-center rounded-pill border border-border bg-surface px-2.5 text-[11px] font-medium hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SimulateFailoverDrill(),
            Children = [labelSurface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = "Simulate primary region failover or recovery";
        btn.Attributes["data-slot"] = "arc-failover-simulate";
        return btn;
    }

    private void PaintSimulateButton(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        RendererPalette.Capture(tokens, ctx.TextEngine);

        var regions = EffectiveRegions;
        bool primaryDown = _regions.Count > 0 && _regions[0].Health is RegionHealth.Down or RegionHealth.Degraded;
        string text = primaryDown ? "Recover " + regions[0] : "Fail " + regions[0];
        var ink = primaryDown ? IllustrationInk.Success : IllustrationInk.Danger;

        var layout = RendererPalette.GetText(ctx.TextEngine, text, small: true, medium: true, mono: false, maxWidth: box.Width);
        if (layout is not null)
        {
            RendererPalette.DrawText(
                dc,
                layout,
                new Point(box.Center.X - layout.Width * 0.5f, box.Center.Y - layout.Height * 0.5f),
                ink);
        }
    }

    private void InvalidateSimButton()
        => (_simBtnSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    internal override void BuildScene()
    {
        var labels = _labels;
        var names = EffectiveRegions;
        _regions.Clear();
        _links.Clear();

        const float w = 150f;
        const float h = 52f;
        _users = AddNode(new IllustrationNode("users", new Rect(14f, 20f, w, h), ArcIcons.Users, labels.Users, labels.UsersDetail));
        _balancer = AddNode(new IllustrationNode("balancer", new Rect((float)(SceneW * 0.5 - 85.0), 20f, 170f, h), ArcIcons.Globe, labels.Balancer, labels.BalancerDetail));
        _toBalancer = AddEdge(new IllustrationEdge(_users, _balancer, IllustrationEdge.Curve(_users.Right, _balancer.Left), curved: true));

        _served = AddLabel(new IllustrationLabel(new Point(_balancer.Bounds.Right + 16f, _balancer.Center.Y - 16f), string.Empty, IllustrationInk.Secondary)
        {
            IsMono = true,
        });
        _failover = AddLabel(new IllustrationLabel(new Point(_balancer.Bounds.Right + 16f, _balancer.Center.Y + 2f), string.Empty, IllustrationInk.Accent)
        {
            IsMono = true,
        });

        const float top = 104f;
        const float gap = 16f;
        float frameWidth = ((float)SceneW - 28f - gap * (names.Count - 1)) / names.Count;
        for (int i = 0; i < names.Count; i++)
        {
            var frame = new Rect(14f + i * (frameWidth + gap), top, frameWidth, (float)SceneH - top - 12f);
            var group = AddGroup(new IllustrationGroup(frame, names[i]));
            var app = AddNode(new IllustrationNode($"app{i}", new Rect(frame.Center.X - w * 0.5f, frame.Y + 44f, w, h), ArcIcons.Server, labels.App, labels.AppDetail));
            var db = AddNode(new IllustrationNode($"db{i}", new Rect(frame.Center.X - w * 0.5f, frame.Y + 134f, w, h), ArcIcons.Database, labels.Database, labels.Replica));
            var fromBalancer = AddEdge(new IllustrationEdge(_balancer, app, IllustrationEdge.Curve(_balancer.Bottom, app.Top, vertical: true), curved: true));
            var appToDb = AddEdge(new IllustrationEdge(app, db, IllustrationEdge.Curve(app.Bottom, db.Top, vertical: true), curved: true));
            _regions.Add(new Region(names[i], group, app, db, fromBalancer, appToDb));
        }

        for (int i = 0; i < _regions.Count - 1; i++)
        {
            var a = _regions[i].Db;
            var b = _regions[i + 1].Db;
            _links.Add(AddEdge(new IllustrationEdge(a, b, IllustrationEdge.Curve(a.Right, b.Left), curved: true, dashed: true)));
        }
    }

    internal override void BuildScript(IllustrationScript script)
    {
        script.At(0.0, () => SetStep(0, _labels.Steady(_regions[_traffic].Name)));
        if (!IsAutomatic)
        {
            return;
        }
        script.At(3.0, () => FailRegion(0));
        script.At(8.6, () => RecoverRegion(0));
        script.At(11.8, () => FailBack(0));
        script.At(14.4, static () => { });
        script.Length = 14.4;
    }

    internal override void OnRestart()
    {
        _primary = 0;
        _traffic = 0;
        _trafficClock = 0.0;
        _replicationClock = 0.0;
        _failingSince = double.NaN;
        _requests = 0;
        for (int i = 0; i < _regions.Count; i++)
        {
            var region = _regions[i];
            region.Health = RegionHealth.Healthy;
            region.Group.Status = _labels.Healthy;
            region.Db.Subtitle = i == _primary ? _labels.Primary : _labels.Replica;
        }
        for (int i = 0; i < _links.Count; i++)
        {
            _links[i].ActiveTone = IllustrationTone.Accent;
            _links[i].Active.Jump(0.35);
        }
        ApplyTraffic(animate: false);
        _failover.Text = string.Empty;
        InvalidateBadgeSurface();
        InvalidateSimButton();
    }

    internal override void ApplyPoster()
    {
        SetStep(0, _labels.Summary);
        _toBalancer.Active.Jump(0.7);
        Spawn(_toBalancer, 1.0, delay: -0.5);
        if (_regions.Count > 0)
        {
            Spawn(_regions[0].FromBalancer, 1.0, delay: -0.5);
            ShowBadge(_regions[0].Db, _labels.Primary, IllustrationTone.Success, ArcIcons.Check, below: true);
        }
        for (int i = 0; i < _links.Count; i++)
        {
            Spawn(_links[i], 1.0, delay: -0.5);
        }
    }

    // ---- State Machine ------------------------------------------------------------------------

    /// <summary>Takes region <paramref name="index"/> down: health checks fail, traffic shifts, and the next database is promoted.</summary>
    public void FailRegion(int index)
    {
        if (index < 0 || index >= _regions.Count || _regions[index].Health is RegionHealth.Down or RegionHealth.Degraded)
        {
            return;
        }
        var region = _regions[index];
        var labels = _labels;
        region.Health = RegionHealth.Degraded;
        region.Group.SetTone(IllustrationTone.Warning, Now);
        region.Group.Status = labels.Degraded;
        _failingSince = Now;
        SetStep(1, labels.Failing(region.Name));
        InvalidateSimButton();

        Then(0.8, () =>
        {
            MarkRegionDown(index, animate: true);
            if (_traffic != index && _primary != index)
            {
                return;
            }
            int next = NextHealthy(index);
            if (next < 0)
            {
                return;
            }
            ShowBadge(_balancer, labels.FailingOver, IllustrationTone.Accent, ArcIcons.RefreshCw, below: true);
            Then(0.5, () =>
            {
                if (_traffic == index)
                {
                    _traffic = next;
                    ApplyTraffic(animate: true);
                    _failover.Text = labels.FailoverTime(double.IsNaN(_failingSince) ? 0.0 : Now - _failingSince);
                    SetStep(2, labels.Shifted(_regions[next].Name));
                }
                Then(0.7, () =>
                {
                    HideBadge(_balancer);
                    if (_primary == index)
                    {
                        Promote(next, labels.Promoted);
                        SetStep(3, labels.PromotedStep(_regions[next].Name));
                    }
                });
            });
        });
        NotifySceneMutated();
    }

    /// <summary>Brings region <paramref name="index"/> back; it catches up as a replica of the current primary.</summary>
    public void RecoverRegion(int index)
    {
        if (index < 0 || index >= _regions.Count || _regions[index].Health is RegionHealth.Healthy or RegionHealth.Recovering)
        {
            return;
        }
        var region = _regions[index];
        var labels = _labels;
        region.Health = RegionHealth.Recovering;
        region.Group.SetTone(IllustrationTone.Warning, Now);
        region.Group.Status = labels.Recovering;
        region.Group.Alarm.Tween(0.0, Now, 0.4);
        region.App.Muted.Tween(0.0, Now, 0.4);
        region.Db.Muted.Tween(0.0, Now, 0.4);
        region.Db.Subtitle = $"{labels.Replica} · {labels.CatchingUp}";
        for (int i = 0; i < _links.Count; i++)
        {
            var link = _links[i];
            if (ReferenceEquals(link.From, region.Db) || ReferenceEquals(link.To, region.Db))
            {
                link.Dim.Tween(0.0, Now, 0.4);
            }
        }
        SetStep(4, labels.Recovered(region.Name));
        for (int k = 0; k < 5; k++)
        {
            Replicate(_primary, index, delay: k * 0.16, force: true);
        }
        Then(1.6, () =>
        {
            region.Health = RegionHealth.Healthy;
            region.Group.SetTone(IllustrationTone.Success, Now);
            region.Group.Status = labels.Healthy;
            region.Db.Subtitle = index == _primary ? labels.Primary : labels.Replica;
            InvalidateSimButton();
            NotifySceneMutated();
        });
        InvalidateSimButton();
        NotifySceneMutated();
    }

    /// <summary>Interactive header drill button: immediately fails over region 0 (promoting next healthy) or recovers it.</summary>
    private void SimulateFailoverDrill()
    {
        if (_regions.Count == 0) return;
        bool primaryDown = _regions[0].Health is RegionHealth.Down or RegionHealth.Degraded;
        if (primaryDown)
        {
            RecoverRegion(0);
            if (IsPoster || !IsAutomatic)
            {
                var r0 = _regions[0];
                r0.Health = RegionHealth.Healthy;
                r0.Group.SetTone(IllustrationTone.Success, Now);
                r0.Group.Status = _labels.Healthy;
                FailBack(0);
            }
            InvalidateSimButton();
            NotifySceneMutated();
            return;
        }

        // Immediate interactive drill: mark region 0 down, shift traffic, and promote next healthy synchronously.
        CancelPending();
        MarkRegionDown(0, animate: !IsPoster);
        int next = NextHealthy(0);
        if (next >= 0)
        {
            _traffic = next;
            ApplyTraffic(animate: !IsPoster);
            _failover.Text = _labels.FailoverTime(1.3);
            Promote(next, _labels.Promoted);
            SetStep(3, _labels.PromotedStep(_regions[next].Name));
        }
        InvalidateSimButton();
        NotifySceneMutated();
    }

    private void MarkRegionDown(int index, bool animate)
    {
        var region = _regions[index];
        var labels = _labels;
        region.Health = RegionHealth.Down;
        region.Group.SetTone(IllustrationTone.Danger, Now, animate);
        region.Group.Status = labels.Down;
        if (animate)
        {
            region.Group.Alarm.Tween(1.0, Now, 0.3);
            region.App.Muted.Tween(1.0, Now, 0.3);
            region.Db.Muted.Tween(1.0, Now, 0.3);
        }
        else
        {
            region.Group.Alarm.Jump(1.0);
            region.App.Muted.Jump(1.0);
            region.Db.Muted.Jump(1.0);
        }
        region.Db.Subtitle = labels.Unavailable;
        HideBadge(region.Db);
        DropPackets(region.FromBalancer);
        DropPackets(region.AppToDb);
        for (int i = 0; i < _links.Count; i++)
        {
            var link = _links[i];
            if (ReferenceEquals(link.From, region.Db) || ReferenceEquals(link.To, region.Db))
            {
                DropPackets(link);
                if (animate) link.Dim.Tween(1.0, Now, 0.3);
                else link.Dim.Jump(1.0);
            }
        }
    }

    private void FailBack(int index)
    {
        if (index < 0 || index >= _regions.Count || _regions[index].Health != RegionHealth.Healthy)
        {
            return;
        }
        var labels = _labels;
        SetStep(5, labels.Failback(_regions[index].Name));
        _traffic = index;
        ApplyTraffic(animate: !IsPoster);
        _failover.Text = string.Empty;
        if (_primary != index)
        {
            Promote(index, labels.Primary);
        }
    }

    private void Promote(int index, string badge)
    {
        var labels = _labels;
        if (_primary >= 0 && _primary < _regions.Count && _primary != index)
        {
            var old = _regions[_primary];
            old.Db.Subtitle = old.Health == RegionHealth.Down ? labels.Unavailable : labels.Replica;
            HideBadge(old.Db);
        }
        _primary = index;
        _regions[index].Db.Subtitle = labels.Primary;
        _regions[index].Db.SetTone(IllustrationTone.Success, Now, !IsPoster);
        ShowBadge(_regions[index].Db, badge, IllustrationTone.Success, ArcIcons.Check, below: true);
        Then(1.6, () =>
        {
            for (int i = 0; i < _regions.Count; i++)
            {
                _regions[i].Db.SetTone(IllustrationTone.Neutral, Now);
            }
        });
        InvalidateBadgeSurface();
        PrimaryRegionChanged?.Invoke(_regions[index].Name);
        PrimaryRegionIndexChanged?.Invoke(this, index);
    }

    private int NextHealthy(int from)
    {
        for (int step = 1; step < _regions.Count; step++)
        {
            int candidate = (from + step) % _regions.Count;
            if (_regions[candidate].Health == RegionHealth.Healthy)
            {
                return candidate;
            }
        }
        return -1;
    }

    private void ApplyTraffic(bool animate)
    {
        for (int i = 0; i < _regions.Count; i++)
        {
            var edge = _regions[i].FromBalancer;
            double target = i == _traffic ? 0.8 : 0.0;
            double dim = _regions[i].Health == RegionHealth.Down ? 1.0 : 0.0;
            if (animate)
            {
                edge.Active.Tween(target, Now, 0.4);
                edge.Dim.Tween(dim, Now, 0.4);
            }
            else
            {
                edge.Active.Jump(target);
                edge.Dim.Jump(dim);
            }
            _regions[i].AppToDb.Active.Jump(i == _traffic ? 0.5 : 0.0);
        }
        _toBalancer.Active.Jump(0.7);
        _served.Text = _labels.ServedBy(_regions[_traffic].Name);
    }

    private void Then(double seconds, Action action)
    {
        if (IsPoster)
        {
            action();
        }
        else
        {
            After(seconds, action);
        }
    }

    // ---- Traffic, Replication & Canvas Click Interaction --------------------------------------

    internal override void OnSceneTick(double dt)
    {
        _trafficClock += dt;
        while (_trafficClock >= 0.3)
        {
            _trafficClock -= 0.3;
            Spawn(_toBalancer, 0.6, tag: 1);
        }
        _replicationClock += dt;
        if (_replicationClock >= 0.9)
        {
            _replicationClock -= 0.9;
            for (int i = 0; i < _regions.Count; i++)
            {
                if (i != _primary && _regions[i].Health == RegionHealth.Healthy)
                {
                    Replicate(_primary, i, delay: 0.0, force: false);
                }
            }
        }
    }

    private void Replicate(int from, int to, double delay, bool force)
    {
        if (from == to || from < 0 || from >= _regions.Count || _regions[from].Health == RegionHealth.Down)
        {
            return;
        }
        int step = to > from ? 1 : -1;
        int hop = 0;
        for (int i = from; i != to; i += step)
        {
            int next = i + step;
            if (!force && next != to && _regions[next].Health != RegionHealth.Healthy)
            {
                return;
            }
            var link = _links[Math.Min(i, next)];
            Spawn(link, ReplicationHop, IllustrationTone.Success, reverse: step < 0, delay: delay + hop * ReplicationHop);
            hop++;
        }
    }

    internal override void OnPacketArrived(IllustrationEdge edge, int tag, IllustrationTone tone)
    {
        if (ReferenceEquals(edge, _toBalancer))
        {
            var target = _regions[_traffic];
            if (target.Health != RegionHealth.Down)
            {
                Spawn(target.FromBalancer, 0.7, tag: 2);
            }
        }
        else if (tag == 2)
        {
            _requests++;
            for (int i = 0; i < _regions.Count; i++)
            {
                var region = _regions[i];
                if (ReferenceEquals(region.FromBalancer, edge) && region.Health != RegionHealth.Down && _requests % 2 == 0)
                {
                    Spawn(region.AppToDb, 0.35);
                }
            }
        }
    }

    internal override bool IsScenePointInteractive(Point scenePoint, IllustrationNode? hitNode)
    {
        if (hitNode is not null) return true;
        for (int i = 0; i < _regions.Count; i++)
        {
            if (_regions[i].Group.Bounds.Contains(scenePoint)) return true;
        }
        return false;
    }

    internal override void OnSceneClick(Point scenePoint, IllustrationNode? hitNode)
    {
        for (int i = 0; i < _regions.Count; i++)
        {
            if (_regions[i].Group.Bounds.Contains(scenePoint))
            {
                if (_regions[i].Health is RegionHealth.Down or RegionHealth.Degraded)
                {
                    RecoverRegion(i);
                }
                else
                {
                    FailRegion(i);
                }
                return;
            }
        }
    }
}
