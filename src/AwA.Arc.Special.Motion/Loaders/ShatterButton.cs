using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>
/// Context a <see cref="Shatter"/> provides to its descendants so a nested <see cref="ShatterButton"/> can break it
/// from the exact point where it was pressed.
/// </summary>
internal sealed class ShatterScope
{
    private readonly Shatter _owner;

    internal ShatterScope(Shatter owner) => _owner = owner;

    /// <summary>Breaks the owning <see cref="Shatter"/> from a point in window client coordinates.</summary>
    internal void BreakFrom(Point clientPoint) => _owner.BreakFromClientPoint(clientPoint);
}

/// <summary>
/// Wraps a row, card, or any block that can be deleted. On shatter, cracks run out from the point of impact, the content
/// breaks into glass shards cut along those cracks, the shards tumble away under gravity and fade, and the gap closes.
/// Restoring plays the fall in reverse.
/// <para>
/// Shards are clipped copies of the rendered content (an isolated subtree snapshot taken once per break), cut into
/// impact-weighted Voronoi cells by half-plane clipping. Cracks draw outward from the press point for 140 ms while the
/// content shivers; shards near the impact fly first and fastest, each tumbling in 3D (perspective layer) under gravity
/// with a flat sheen that flickers as it turns, and fading. The height closes on a critically damped spring while shards
/// still fall over the rows below. Restore replays the same trajectories backwards on an ease out and is interruptible
/// from either direction. Reduced motion drops the shards: the content fades and the gap closes.
/// </para>
/// <para>Work only runs while breaking or restoring: one timeline value drives every shard; there is no idle loop.</para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer and snapshot bitmap are disposed in Component.OnUnmount.")]
public sealed partial class Shatter : Component
{
    private const double CrackSec = 0.14;
    private const double FallSec = 0.9;
    private const double TotalSec = CrackSec + FallSec;
    private const double MaxDelaySec = 0.1;
    private const double RestoreSec = 0.64;
    private const double ReducedFadeSec = 0.2;
    private const float Gravity = 1500f;
    private const float PerspectiveDistance = 900f;
    private const float MaxCanvasReach = 1400f;
    private const long PendingImpactMaxAgeMs = 1500;
    private static readonly SpringSpec s_heightSpring = SpringSpec.FromVisual(0.42, 0.0); // ζ = 1: critically damped
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Vector3 s_sheenHalfVector = Vector3.Normalize(Vector3.Normalize(new Vector3(0.55f, -0.85f, 0.35f)) + Vector3.UnitZ);

    private enum AnimMode
    {
        None,
        Full,
        Fade,
    }

    private sealed class ShardPiece
    {
        public required Point[] Polygon;
        public required bool[] InteriorEdge;
        public required VectorPath Path;
        public Rect LocalBounds;
        public Vector2 Centroid;
        public float DistanceNorm;
        public float Delay;
        public Vector3 Velocity;
        public Vector3 Spin;
    }

    private readonly struct CrackEdge
    {
        public CrackEdge(Point near, Point far, float dNear, float dFar)
        {
            Near = near;
            Far = far;
            DNear = dNear;
            DFar = dFar;
        }

        public Point Near { get; }
        public Point Far { get; }
        public float DNear { get; }
        public float DFar { get; }
    }

    private State<bool>? _uncontrolled;
    private readonly State<int> _rev = new(0);
    private readonly Ref<Element> _wrapperRef = new();
    private readonly Ref<Element> _hostRef = new();
    private readonly Ref<Element> _innerRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly Action<DrawingSurfacePaintContext> _drawDelegate;
    private readonly Action _tickDelegate;
    private readonly ShatterScope _scope;

    // Settled (non-animating) visual state; flipped at the end of each transition.
    private bool _initialized;
    private bool _settledShattered;
    private bool _overlayOn;
    private int _paintVersion;

    // Effect bookkeeping.
    private bool _effectInitialized;
    private bool _lastTarget;

    // Impact recorded by a ShatterButton press, consumed by the next break.
    private Point? _pendingImpact;
    private long _pendingImpactAt;

    // Animation state: one timeline value (_tau, seconds along the forward break) drives every shard.
    private AnimMode _mode;
    private int _direction;
    private double _tau;
    private double _revFrom;
    private double _revU;
    private double _revDuration;
    private double _fade = 1.0;
    private double _height;
    private double _heightVel;
    private bool _heightActive;

    // Geometry measured from the rendered content.
    private float _width;
    private float _contentHeight;
    private float _offsetX;
    private float _offsetY;
    private Point _impact;
    private float _impactReach;
    private Rect _canvasRect;
    private List<ShardPiece> _shards = [];
    private List<CrackEdge> _cracks = [];
    private Bitmap? _snapshot;

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    public Shatter()
    {
        _drawDelegate = DrawOverlay;
        _tickDelegate = OnTick;
        _scope = new ShatterScope(this);
    }

    /// <summary>The content that breaks (single node). Shards are clipped copies of it, so text, images, and controls all break as they look.</summary>
    public Node? Child { get; set; }

    /// <summary>The content that breaks (multiple nodes).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Controlled state. Set it back to false to reassemble (undo). Null leaves the component uncontrolled.</summary>
    public bool? Shattered { get; set; }

    /// <summary>Initial state when uncontrolled (default false).</summary>
    public bool DefaultShattered { get; set; }

    /// <summary>Called with true when a <see cref="ShatterButton"/> inside confirms.</summary>
    public Action<bool>? OnShatteredChange { get; set; }

    /// <summary>Number of shards (default 16, clamped to 3..48). Seeds cluster near the impact, so shards are small there and large at the edges.</summary>
    public int Pieces { get; set; } = 16;

    /// <summary>Close the gap after breaking, and reopen it on restore (default true).</summary>
    public bool Collapse { get; set; } = true;

    /// <summary>Called once the shards have fallen and the gap has closed.</summary>
    public Action? OnShatterEnd { get; set; }

    /// <summary>Called once the content is whole and interactive again.</summary>
    public Action? OnRestoreEnd { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the theme's motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Extra Tailwind classes on the root.</summary>
    public string? Class { get; set; }

    /// <summary>Inline CSS styles on the root.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Inspection hooks for tests.
    internal bool IsAnimating => _mode != AnimMode.None;
    internal double Timeline => _tau;
    internal int ShardCount => _shards.Count;
    internal bool IsSettledShattered => _settledShattered;

    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    protected override void OnUnmount()
    {
        StopTimer();
        DisposeSnapshot();
        _shards.Clear();
        _cracks.Clear();
        _mode = AnimMode.None;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        _uncontrolled ??= new State<bool>(DefaultShattered);
        bool isShattered = Shattered ?? _uncontrolled.Value;
        if (!_initialized)
        {
            _initialized = true;
            _settledShattered = isShattered;
        }

        UseEffect(() =>
        {
            OnTargetChanged(isShattered);
            return null;
        }, isShattered);

        var contentChildren = new NodeList();
        if (Child is not null) contentChildren.Add(Child);
        if (Children is not null) contentChildren.AddRange(Children);

        // Inner: the block that is snapshotted and cut. Host: carries opacity / shiver so the snapshot stays clean.
        var inner = new Div { Ref = _innerRef, Class = "w-full", Children = contentChildren };
        var host = new Div
        {
            Ref = _hostRef,
            Class = "w-full",
            Style = _settledShattered ? "opacity: 0; pointer-events: none;" : null,
            Children = [inner],
        };
        host.Attributes["data-slot"] = "arc-shatter-content";
        if (isShattered || _settledShattered)
        {
            host.Attributes["inert"] = "";
            host.Attributes["aria-hidden"] = "true";
        }

        var wrapperChildren = new NodeList { host };
        if (_overlayOn)
        {
            var canvas = new DrawingSurface(_drawDelegate)
            {
                Ref = _canvasRef,
                ClipToBounds = false,
                PaintVersion = _paintVersion,
                Class = "pointer-events-none absolute z-30",
                Style = string.Create(CultureInfo.InvariantCulture,
                    $"left: {_offsetX + _canvasRect.X:0.##}px; top: {_offsetY + _canvasRect.Y:0.##}px; width: {_canvasRect.Width:0.##}px; height: {_canvasRect.Height:0.##}px;"),
            };
            canvas.Attributes["aria-hidden"] = "true";
            canvas.Attributes["data-slot"] = "arc-shatter-shards";
            wrapperChildren.Add(canvas);
        }

        var root = ArcSpecialParts.Style(
            new Div { Ref = _wrapperRef, Children = wrapperChildren },
            "arc-shatter",
            "relative w-full",
            Class,
            Rest);
        root.Attributes["data-shattered"] = isShattered ? "true" : "false";

        string? settledStyle = _settledShattered && Collapse ? "height: 0px; overflow: hidden;" : null;
        string? combined = (Style, settledStyle) switch
        {
            (null or "", null) => null,
            (null or "", _) => settledStyle,
            (_, null) => Style,
            _ => Style!.TrimEnd().TrimEnd(';') + "; " + settledStyle,
        };
        if (combined is not null) root.Style = combined;

        return Provide(_scope, root);
    }

    // ------------------------------------------------------------------ Triggers

    internal void BreakFromClientPoint(Point clientPoint)
    {
        if (_innerRef.Current is { } inner)
        {
            var box = inner.GetBoundingClientRect();
            _pendingImpact = new Point(clientPoint.X - box.X, clientPoint.Y - box.Y);
            _pendingImpactAt = Environment.TickCount64;
        }

        if (Shattered is null && _uncontrolled is not null)
        {
            _uncontrolled.Value = true;
        }
        OnShatteredChange?.Invoke(true);
    }

    private void OnTargetChanged(bool shattered)
    {
        if (!_effectInitialized)
        {
            _effectInitialized = true;
            _lastTarget = shattered;
            return;
        }
        if (_lastTarget == shattered) return;
        _lastTarget = shattered;
        if (shattered) BeginShatter();
        else BeginRestore();
    }

    private Point? ConsumePendingImpact()
    {
        var p = _pendingImpact;
        _pendingImpact = null;
        if (p is null || Environment.TickCount64 - _pendingImpactAt > PendingImpactMaxAgeMs) return null;
        return p;
    }

    private void BeginShatter()
    {
        var pending = ConsumePendingImpact();

        // Interrupting a restore: run the same timeline forward again from where it is.
        if (_mode != AnimMode.None)
        {
            _direction = 1;
            StartTimer();
            return;
        }
        if (_settledShattered) return;

        var motion = EffectiveMotion;
        if (motion == ArcMotionLevel.Off || !MeasureContent())
        {
            FinishShatter();
            return;
        }

        if (motion == ArcMotionLevel.Reduced)
        {
            _mode = AnimMode.Fade;
            _direction = 1;
            _fade = 1.0;
            _height = _contentHeight;
            _heightVel = 0;
            _heightActive = Collapse;
            StartTimer();
            return;
        }

        var impact = pending ?? new Point(_width * 0.5f, _contentHeight * 0.5f);
        _impact = new Point(Math.Clamp(impact.X, 0f, _width), Math.Clamp(impact.Y, 0f, _contentHeight));
        CaptureSnapshot();
        BuildShards();

        _mode = AnimMode.Full;
        _direction = 1;
        _tau = 0;
        _height = _contentHeight;
        _heightVel = 0;
        _heightActive = false;
        SetOverlay(true);
        StartTimer();
    }

    private void BeginRestore()
    {
        _pendingImpact = null;

        // Interrupting a break: replay backwards from the current point on an ease out.
        if (_mode == AnimMode.Full)
        {
            if (_direction > 0) BeginReverseFrom(_tau);
            StartTimer();
            return;
        }
        if (_mode == AnimMode.Fade)
        {
            _direction = -1;
            _heightActive = Collapse;
            StartTimer();
            return;
        }
        if (!_settledShattered) return;

        var motion = EffectiveMotion;
        if (motion == ArcMotionLevel.Off || !MeasureContent())
        {
            FinishRestore();
            return;
        }

        var wrap = _wrapperRef.Current;
        var host = _hostRef.Current;
        host?.SetStyleOverride("opacity", "0");
        if (Collapse) wrap?.SetStyleOverride("height", "0px");
        _height = Collapse ? 0.0 : _contentHeight;
        _heightVel = 0;
        _heightActive = Collapse;

        if (motion == ArcMotionLevel.Reduced)
        {
            wrap?.SetStyleOverride("overflow", "hidden");
            _mode = AnimMode.Fade;
            _direction = -1;
            _fade = 0.0;
            StartTimer();
            return;
        }

        wrap?.SetStyleOverride("overflow", "visible");
        // Same trajectories as the break when the geometry still matches; otherwise cut fresh ones from the centre.
        bool reuse = _shards.Count > 0 && _impactReach > 0
            && MathF.Abs(_shardsWidth - _width) < 0.5f && MathF.Abs(_shardsHeight - _contentHeight) < 0.5f;
        if (!reuse)
        {
            _impact = new Point(_width * 0.5f, _contentHeight * 0.5f);
        }
        CaptureSnapshot();
        if (!reuse) BuildShards();

        _mode = AnimMode.Full;
        BeginReverseFrom(TotalSec);
        SetOverlay(true);
        StartTimer();
    }

    private void BeginReverseFrom(double tau)
    {
        _direction = -1;
        _revFrom = Math.Clamp(tau, 0.0, TotalSec);
        _revU = 0;
        _revDuration = RestoreSec * Math.Clamp(_revFrom / TotalSec, 0.3, 1.0);
        _heightActive = Collapse;
    }

    private void FinishShatter()
    {
        StopTimer();
        _mode = AnimMode.None;
        _settledShattered = true;
        _overlayOn = false;
        DisposeSnapshot();
        ClearOverrides();
        _rev.Value++;
        OnShatterEnd?.Invoke();
    }

    private void FinishRestore()
    {
        StopTimer();
        _mode = AnimMode.None;
        _settledShattered = false;
        _overlayOn = false;
        DisposeSnapshot();
        ClearOverrides();
        _rev.Value++;
        OnRestoreEnd?.Invoke();
    }

    private void SetOverlay(bool on)
    {
        _paintVersion++;
        if (_overlayOn == on) return;
        _overlayOn = on;
        _rev.Value++;
    }

    private void ClearOverrides()
    {
        if (_hostRef.Current is { } host)
        {
            host.SetStyleOverride("opacity", null);
            host.SetStyleOverride("transform", null);
        }
        if (_wrapperRef.Current is { } wrap)
        {
            wrap.SetStyleOverride("height", null);
            wrap.SetStyleOverride("overflow", null);
        }
    }

    // ------------------------------------------------------------------ Measurement & snapshot

    private float _shardsWidth;
    private float _shardsHeight;

    private bool MeasureContent()
    {
        if (_innerRef.Current is not { } inner) return false;
        var box = inner.BoundingRect;
        if (!(box.Width >= 1f) || !(box.Height >= 1f)) return false;
        _width = box.Width;
        _contentHeight = box.Height;
        if (_wrapperRef.Current is { } wrap)
        {
            var w = wrap.BoundingRect;
            _offsetX = box.X - w.X;
            _offsetY = box.Y - w.Y;
        }
        return true;
    }

    private void CaptureSnapshot()
    {
        DisposeSnapshot();
        if (_innerRef.Current is not { } inner) return;
        try
        {
            // Isolated subtree render at device scale, transparent background: the content exactly as it looks.
            _snapshot = inner.CaptureSubtreeSnapshot();
        }
        catch (InvalidOperationException)
        {
            _snapshot = null;
        }
    }

    private void DisposeSnapshot()
    {
        _snapshot?.Dispose();
        _snapshot = null;
    }

    // ------------------------------------------------------------------ Timeline

    private void StartTimer()
    {
        if (_timer is not null || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (_mode == AnimMode.None || !IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : 1.0 / 60.0;
        _lastClock = clock.Now;
        _hasClock = true;
        dt = Math.Clamp(dt, 0.0, 0.05);

        bool done = _mode == AnimMode.Full ? StepFull(dt) : StepFade(dt);
        if (done)
        {
            if (_direction > 0) FinishShatter();
            else FinishRestore();
            return;
        }

        _timer = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private bool StepFull(double dt)
    {
        if (_direction > 0)
        {
            _tau = Math.Min(TotalSec, _tau + dt);
        }
        else
        {
            _revU = Math.Min(1.0, _revU + dt / _revDuration);
            _tau = _revFrom * (1.0 - EaseOutCubic(_revU));
        }

        bool separated = _tau >= CrackSec;
        var host = _hostRef.Current;
        var wrap = _wrapperRef.Current;
        if (separated)
        {
            host?.SetStyleOverride("opacity", "0");
            host?.SetStyleOverride("transform", null);
        }
        else
        {
            var (sx, sy) = Shiver(_tau);
            host?.SetStyleOverride("opacity", "1");
            host?.SetStyleOverride("transform", _tau > 0
                ? string.Create(CultureInfo.InvariantCulture, $"translate({sx:0.###}px, {sy:0.###}px)")
                : null);
        }

        // The gap closes once the pieces separate (critically damped), and reopens immediately on restore.
        if (_direction > 0 && separated) _heightActive = Collapse;
        bool heightSettled = true;
        if (Collapse && _heightActive)
        {
            double target = _direction > 0 && separated ? 0.0 : _contentHeight;
            heightSettled = !ArcSpecialParts.StepSpring(ref _height, ref _heightVel, target, dt, s_heightSpring)
                || (Math.Abs(_height - target) < 0.5 && Math.Abs(_heightVel) < 4.0);
            if (heightSettled)
            {
                _height = target;
                _heightVel = 0;
            }
            wrap?.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0.0, _height):0.##}px"));
            // Whole content visible again while the row is still opening: keep it inside the row.
            wrap?.SetStyleOverride("overflow", !separated && _height < _contentHeight - 0.5 ? "hidden" : "visible");
        }
        else if (Collapse && _direction > 0)
        {
            heightSettled = false;
        }

        _paintVersion++;
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        return _direction > 0
            ? _tau >= TotalSec && heightSettled
            : _revU >= 1.0 && heightSettled;
    }

    private bool StepFade(double dt)
    {
        _fade = Math.Clamp(_fade - _direction * dt / ReducedFadeSec, 0.0, 1.0);
        var host = _hostRef.Current;
        var wrap = _wrapperRef.Current;
        host?.SetStyleOverride("opacity", _fade.ToString("0.###", CultureInfo.InvariantCulture));
        wrap?.SetStyleOverride("overflow", "hidden");

        bool heightSettled = true;
        if (Collapse && _heightActive)
        {
            double target = _direction > 0 ? 0.0 : _contentHeight;
            heightSettled = !ArcSpecialParts.StepSpring(ref _height, ref _heightVel, target, dt, s_heightSpring)
                || (Math.Abs(_height - target) < 0.5 && Math.Abs(_heightVel) < 4.0);
            if (heightSettled)
            {
                _height = target;
                _heightVel = 0;
            }
            wrap?.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0.0, _height):0.##}px"));
        }

        bool fadeDone = _direction > 0 ? _fade <= 0.0 : _fade >= 1.0;
        return fadeDone && heightSettled;
    }

    /// <summary>High-frequency tremor that builds while the cracks run (px offsets, deterministic in time).</summary>
    private static (double X, double Y) Shiver(double tau)
    {
        double u = Math.Clamp(tau / CrackSec, 0.0, 1.0);
        double amp = 1.7 * (0.35 + 0.65 * u);
        return (amp * Math.Sin(tau * Math.PI * 2.0 * 43.0), amp * 0.55 * Math.Sin(tau * Math.PI * 2.0 * 61.0 + 1.3));
    }

    // ------------------------------------------------------------------ Shard kinematics

    /// <summary>
    /// The 4×4 world transform of a shard at its own fall time <paramref name="t"/>: tumble about its centroid,
    /// ballistic flight under gravity, then a shared perspective centred on the content.
    /// </summary>
    private Matrix4x4 ShardTransform(ShardPiece s, float t, out Matrix4x4 rotation)
    {
        var c = s.Centroid;
        rotation = Matrix4x4.CreateRotationX(s.Spin.X * t)
            * Matrix4x4.CreateRotationY(s.Spin.Y * t)
            * Matrix4x4.CreateRotationZ(s.Spin.Z * t);
        float dx = s.Velocity.X * t;
        float dy = s.Velocity.Y * t + 0.5f * Gravity * t * t;
        float dz = MathF.Min(s.Velocity.Z * t, PerspectiveDistance * 0.45f);

        var persp = Matrix4x4.Identity;
        persp.M34 = -1f / PerspectiveDistance;
        float ox = _width * 0.5f;
        float oy = _contentHeight * 0.5f;

        return Matrix4x4.CreateTranslation(-c.X, -c.Y, 0f)
            * rotation
            * Matrix4x4.CreateTranslation(c.X + dx, c.Y + dy, dz)
            * Matrix4x4.CreateTranslation(-ox, -oy, 0f)
            * persp
            * Matrix4x4.CreateTranslation(ox, oy, 0f);
    }

    private static float ShardOpacity(ShardPiece s, float t)
    {
        float life = (float)(FallSec - s.Delay);
        float x = Math.Clamp(t / MathF.Max(0.05f, life), 0f, 1f);
        float fade = SmoothStep(0.3f, 1f, x);
        return 1f - fade;
    }

    private static float ShardTime(ShardPiece s, double tau)
        => (float)Math.Max(0.0, tau - CrackSec - s.Delay);

    private static Point Project(in Matrix4x4 m, Point p)
    {
        float x = p.X * m.M11 + p.Y * m.M21 + m.M41;
        float y = p.X * m.M12 + p.Y * m.M22 + m.M42;
        float w = p.X * m.M14 + p.Y * m.M24 + m.M44;
        if (w < 0.05f) w = 0.05f;
        return new Point(x / w, y / w);
    }

    // ------------------------------------------------------------------ Voronoi

    private void BuildShards()
    {
        _shards = [];
        _cracks = [];
        float width = _width;
        float height = _contentHeight;
        _shardsWidth = width;
        _shardsHeight = height;
        if (width < 2f || height < 2f) return;

        int count = Math.Clamp(Pieces, 3, 48);
        var impact = _impact;
        var rng = new Random(HashCode.Combine((int)MathF.Round(width), (int)MathF.Round(height), (int)MathF.Round(impact.X), (int)MathF.Round(impact.Y), count));

        float reach = 0f;
        reach = MathF.Max(reach, Distance(impact, new Point(0, 0)));
        reach = MathF.Max(reach, Distance(impact, new Point(width, 0)));
        reach = MathF.Max(reach, Distance(impact, new Point(0, height)));
        reach = MathF.Max(reach, Distance(impact, new Point(width, height)));
        _impactReach = MathF.Max(1f, reach);

        // Impact-weighted seeds. A jittered ring around the impact makes radial cracks that meet at the press point
        // (bisectors of equidistant seeds pass through the centre); the rest cluster towards the impact with a power
        // falloff, so shards are small near the impact and large at the edges.
        var seeds = new List<Vector2>(count);
        int ring = Math.Clamp(count / 3, 3, 6);
        float ringRadius = Math.Clamp(MathF.Min(width, height) * 0.22f, 5f, 26f);
        double phase = rng.NextDouble() * Math.PI * 2.0;
        for (int i = 0; i < ring; i++)
        {
            double a = phase + (i + (rng.NextDouble() - 0.5) * 0.5) * Math.PI * 2.0 / ring;
            float r = ringRadius * (0.9f + 0.2f * (float)rng.NextDouble());
            TryAddSeed(seeds, new Vector2(impact.X + MathF.Cos((float)a) * r, impact.Y + MathF.Sin((float)a) * r), width, height, 2.5f);
        }

        int attempts = 0;
        float inner = ringRadius * 1.7f;
        while (seeds.Count < count && attempts < count * 60)
        {
            attempts++;
            float u = (float)rng.NextDouble();
            float r = inner + (_impactReach - inner) * MathF.Pow(u, 1.8f);
            float a = (float)(rng.NextDouble() * Math.PI * 2.0);
            var p = new Vector2(impact.X + MathF.Cos(a) * r, impact.Y + MathF.Sin(a) * r);
            if (p.X <= 0.5f || p.X >= width - 0.5f || p.Y <= 0.5f || p.Y >= height - 0.5f) continue;
            float minGap = 3f + 0.12f * (r - inner) * MathF.Sqrt(16f / count);
            TryAddSeed(seeds, p, width, height, minGap);
        }
        while (seeds.Count < count && attempts < count * 120)
        {
            attempts++;
            TryAddSeed(seeds, new Vector2((float)rng.NextDouble() * width, (float)rng.NextDouble() * height), width, height, 2f);
        }

        Point[] box = [new(0, 0), new(width, 0), new(width, height), new(0, height)];
        var crackKeys = new HashSet<(int, int, int, int)>();
        float maxDist = _impactReach;

        for (int i = 0; i < seeds.Count; i++)
        {
            var cell = new List<Point>(box);
            var si = seeds[i];
            for (int j = 0; j < seeds.Count && cell.Count >= 3; j++)
            {
                if (i != j) cell = ClipHalfPlane(cell, si, seeds[j]);
            }
            if (cell.Count < 3) continue;

            var poly = cell.ToArray();
            var centroid = PolygonCentroid(poly);
            var interior = new bool[poly.Length];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int e = 0; e < poly.Length; e++)
            {
                var a = poly[e];
                var b = poly[(e + 1) % poly.Length];
                minX = MathF.Min(minX, a.X); minY = MathF.Min(minY, a.Y);
                maxX = MathF.Max(maxX, a.X); maxY = MathF.Max(maxY, a.Y);
                bool onBorder = (MathF.Abs(a.X) < 0.5f && MathF.Abs(b.X) < 0.5f)
                    || (MathF.Abs(a.X - width) < 0.5f && MathF.Abs(b.X - width) < 0.5f)
                    || (MathF.Abs(a.Y) < 0.5f && MathF.Abs(b.Y) < 0.5f)
                    || (MathF.Abs(a.Y - height) < 0.5f && MathF.Abs(b.Y - height) < 0.5f);
                bool degenerate = Distance(a, b) < 0.25f;
                interior[e] = !onBorder && !degenerate;
                if (!interior[e]) continue;

                // Each crack is shared by two cells: register it once, oriented from the impact outward.
                var ka = ((int)MathF.Round(a.X * 2f), (int)MathF.Round(a.Y * 2f));
                var kb = ((int)MathF.Round(b.X * 2f), (int)MathF.Round(b.Y * 2f));
                var key = ka.CompareTo(kb) <= 0 ? (ka.Item1, ka.Item2, kb.Item1, kb.Item2) : (kb.Item1, kb.Item2, ka.Item1, ka.Item2);
                if (!crackKeys.Add(key)) continue;
                float da = Distance(impact, a);
                float db = Distance(impact, b);
                _cracks.Add(da <= db ? new CrackEdge(a, b, da, db) : new CrackEdge(b, a, db, da));
            }

            var toCentroid = centroid - new Vector2(impact.X, impact.Y);
            float dist = toCentroid.Length();
            float distNorm = Math.Clamp(dist / MathF.Max(1f, maxDist), 0f, 1f);
            var dir = dist > 0.5f
                ? toCentroid / dist
                : Vector2.Normalize(new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) + new Vector2(0.001f, 0f));
            float near = 1f - distNorm;

            // Near the impact: first and fastest, kicked up and towards the viewer; far shards mostly drop.
            float speed = 70f + 300f * near * near + (float)rng.NextDouble() * 50f;
            var velocity = new Vector3(
                dir.X * speed + ((float)rng.NextDouble() - 0.5f) * 50f,
                dir.Y * speed * 0.55f - (30f + 170f * near) * (0.75f + 0.5f * (float)rng.NextDouble()),
                (40f + 220f * near) * (0.5f + 0.5f * (float)rng.NextDouble()));
            float spinScale = 0.6f + 1.1f * near;
            var spin = new Vector3(
                RandomSigned(rng, 2.5f, 7.5f) * spinScale,
                RandomSigned(rng, 2.5f, 7.5f) * spinScale,
                RandomSigned(rng, 0.8f, 3.6f) * spinScale);

            _shards.Add(new ShardPiece
            {
                Polygon = poly,
                InteriorEdge = interior,
                Path = BuildPolygonPath(poly),
                LocalBounds = Rect.FromLTRB(minX, minY, maxX, maxY).Inflate(2f),
                Centroid = centroid,
                DistanceNorm = distNorm,
                Delay = (float)(distNorm * MaxDelaySec),
                Velocity = velocity,
                Spin = spin,
            });
        }

        // Far shards first, so the pieces flying towards the viewer from the impact draw on top.
        _shards.Sort((a, b) => b.DistanceNorm.CompareTo(a.DistanceNorm));
        ComputeCanvasRect();
    }

    /// <summary>The overlay covers every point any shard reaches while visible, so nothing is drawn outside its box.</summary>
    private void ComputeCanvasRect()
    {
        float minX = 0f, minY = 0f, maxX = _width, maxY = _contentHeight;
        const int Samples = 28;
        foreach (var s in _shards)
        {
            float life = (float)(FallSec - s.Delay);
            for (int k = 1; k <= Samples; k++)
            {
                float t = life * k / Samples;
                if (ShardOpacity(s, t) <= 0.01f) break;
                var m = ShardTransform(s, t, out _);
                foreach (var p in s.Polygon)
                {
                    var q = Project(m, p);
                    minX = MathF.Min(minX, q.X); minY = MathF.Min(minY, q.Y);
                    maxX = MathF.Max(maxX, q.X); maxY = MathF.Max(maxY, q.Y);
                }
            }
        }
        minX = MathF.Max(minX, -MaxCanvasReach) - 4f;
        minY = MathF.Max(minY, -MaxCanvasReach) - 4f;
        maxX = MathF.Min(maxX, _width + MaxCanvasReach) + 4f;
        maxY = MathF.Min(maxY, _contentHeight + MaxCanvasReach) + 4f;
        _canvasRect = Rect.FromLTRB(MathF.Floor(minX), MathF.Floor(minY), MathF.Ceiling(maxX), MathF.Ceiling(maxY));
    }

    private static void TryAddSeed(List<Vector2> seeds, Vector2 p, float width, float height, float minGap)
    {
        p = new Vector2(Math.Clamp(p.X, 0.5f, width - 0.5f), Math.Clamp(p.Y, 0.5f, height - 0.5f));
        float gap2 = minGap * minGap;
        foreach (var s in seeds)
        {
            if (Vector2.DistanceSquared(s, p) < gap2) return;
        }
        seeds.Add(p);
    }

    /// <summary>Half-plane clip (Sutherland–Hodgman) keeping the side closer to <paramref name="a"/> than <paramref name="b"/>.</summary>
    private static List<Point> ClipHalfPlane(List<Point> poly, Vector2 a, Vector2 b)
    {
        var output = new List<Point>(poly.Count + 1);
        float mx = (a.X + b.X) * 0.5f;
        float my = (a.Y + b.Y) * 0.5f;
        float nx = a.X - b.X;
        float ny = a.Y - b.Y;

        for (int i = 0; i < poly.Count; i++)
        {
            var cur = poly[i];
            var prev = poly[(i + poly.Count - 1) % poly.Count];
            float dCur = (cur.X - mx) * nx + (cur.Y - my) * ny;
            float dPrev = (prev.X - mx) * nx + (prev.Y - my) * ny;

            if (dCur >= 0f)
            {
                if (dPrev < 0f)
                {
                    float t = dPrev / (dPrev - dCur);
                    output.Add(new Point(prev.X + (cur.X - prev.X) * t, prev.Y + (cur.Y - prev.Y) * t));
                }
                output.Add(cur);
            }
            else if (dPrev >= 0f)
            {
                float t = dPrev / (dPrev - dCur);
                output.Add(new Point(prev.X + (cur.X - prev.X) * t, prev.Y + (cur.Y - prev.Y) * t));
            }
        }
        return output;
    }

    private static Vector2 PolygonCentroid(Point[] poly)
    {
        double area = 0, cx = 0, cy = 0;
        for (int i = 0; i < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % poly.Length];
            double cross = (double)a.X * b.Y - (double)b.X * a.Y;
            area += cross;
            cx += (a.X + b.X) * cross;
            cy += (a.Y + b.Y) * cross;
        }
        if (Math.Abs(area) < 1e-6)
        {
            float sx = 0, sy = 0;
            foreach (var p in poly) { sx += p.X; sy += p.Y; }
            return new Vector2(sx / poly.Length, sy / poly.Length);
        }
        area *= 0.5;
        return new Vector2((float)(cx / (6 * area)), (float)(cy / (6 * area)));
    }

    private static VectorPath BuildPolygonPath(Point[] poly)
    {
        var pb = new PathBuilder();
        pb.MoveTo(poly[0].X, poly[0].Y);
        for (int i = 1; i < poly.Length; i++) pb.LineTo(poly[i].X, poly[i].Y);
        pb.Close();
        return pb.ToPath();
    }

    // ------------------------------------------------------------------ Painting

    private void DrawOverlay(DrawingSurfacePaintContext ctx)
    {
        if (_mode != AnimMode.Full || _shards.Count == 0) return;
        var dc = ctx.DrawingContext;
        bool dark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        var (hiColor, coreColor) = CrackColors(dark);

        dc.Save();
        // Canvas-local → content coordinates.
        dc.Translate(-_canvasRect.X, -_canvasRect.Y);

        double tau = _tau;
        if (tau < CrackSec)
        {
            // Cracks run outward from the impact over 140 ms, riding the same shiver as the content beneath.
            if (tau > 0)
            {
                var (sx, sy) = Shiver(tau);
                dc.Translate((float)sx, (float)sy);
                float reach = _impactReach * (float)EaseOutCubic(tau / CrackSec);
                foreach (var edge in _cracks)
                {
                    if (edge.DNear >= reach) continue;
                    float f = Math.Clamp((reach - edge.DNear) / MathF.Max(0.001f, edge.DFar - edge.DNear), 0f, 1f);
                    var end = new Point(edge.Near.X + (edge.Far.X - edge.Near.X) * f, edge.Near.Y + (edge.Far.Y - edge.Near.Y) * f);
                    dc.DrawLine(edge.Near, end, hiColor, new Stroke(3f));
                    dc.DrawLine(edge.Near, end, coreColor, new Stroke(1.2f));
                }
            }
            dc.Restore();
            return;
        }

        var surfaceTint = ArcThemeManager.PeekTokens().SurfaceRaised;
        var contentRect = new Rect(0, 0, _width, _contentHeight);
        foreach (var s in _shards)
        {
            float t = ShardTime(s, tau);
            float opacity = ShardOpacity(s, t);
            if (opacity <= 0.01f) continue;

            var m = ShardTransform(s, t, out var rotation);
            dc.PushPerspectiveLayer(m, new LayerOptions(opacity, BlendMode.SrcOver, s.LocalBounds));
            dc.ClipPath(s.Path);

            if (_snapshot is { IsDisposed: false } snap)
            {
                dc.DrawImage(snap, contentRect, ImageSampling.Linear, 1f);
            }
            else
            {
                dc.FillPath(s.Path, ArcSpecialParts.WithAlpha(surfaceTint, 0.92f));
            }

            // Flat sheen: the whole face lights up as its normal swings through the light's half vector.
            var normal = Vector3.TransformNormal(Vector3.UnitZ, rotation);
            float facing = MathF.Abs(Vector3.Dot(normal, s_sheenHalfVector));
            float sheen = MathF.Pow(facing, 14f) * 0.62f * SmoothStep(0f, 0.06f, t);
            if (sheen > 0.015f)
            {
                dc.FillPath(s.Path, new Color(1f, 1f, 1f, sheen));
            }

            // Crack faces: stroked on the clip so each side keeps half, matching the crack lines exactly at the hand-off.
            var poly = s.Polygon;
            for (int e = 0; e < poly.Length; e++)
            {
                if (!s.InteriorEdge[e]) continue;
                var a = poly[e];
                var b = poly[(e + 1) % poly.Length];
                dc.DrawLine(a, b, hiColor, new Stroke(3f));
                dc.DrawLine(a, b, coreColor, new Stroke(1.2f));
            }

            dc.PopLayer();
        }

        dc.Restore();
    }

    private static (Color Hi, Color Core) CrackColors(bool dark) => dark
        ? (new Color(0f, 0f, 0f, 0.4f), new Color(1f, 1f, 1f, 0.62f))
        : (new Color(1f, 1f, 1f, 0.78f), new Color(0.06f, 0.09f, 0.16f, 0.46f));

    // ------------------------------------------------------------------ Math helpers

    private static float RandomSigned(Random rng, float min, float max)
    {
        float v = min + (max - min) * (float)rng.NextDouble();
        return rng.NextDouble() < 0.5 ? -v : v;
    }

    private static float Distance(Point a, Point b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static double EaseOutCubic(double x)
    {
        double inv = 1.0 - Math.Clamp(x, 0.0, 1.0);
        return 1.0 - inv * inv * inv;
    }
}

/// <summary>
/// A destructive button that asks once, then breaks the surrounding <see cref="Shatter"/> from the exact point where it
/// was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button).
/// Outside a <see cref="Shatter"/> it is a plain two-step confirm button. Unmatched attributes (for example
/// <c>aria-label</c>) are passed to the native button.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Disarm timeout timer is disposed in Component.OnUnmount.")]
public sealed partial class ShatterButton : Component
{
    private const string ArmedAnnouncement = "Press again to confirm.";

    private readonly State<bool> _armed = new(false);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _btnRef = new();
    private IDisposable? _disarmTimer;
    private ShatterScope? _scope;

    /// <summary>Resting label (default <c>"Delete"</c>). Strings convert implicitly.</summary>
    public Node? Child { get; set; }

    /// <summary>Label while waiting for the second press (default <c>"Confirm"</c>). Both labels share one grid cell, so the width never jumps.</summary>
    public Node? ConfirmLabel { get; set; }

    /// <summary>Ask for a second press first (default true). Set false to break on the first press.</summary>
    public bool Confirm { get; set; } = true;

    /// <summary>Milliseconds before an unconfirmed press resets (default 3000).</summary>
    public int TimeoutMs { get; set; } = 3000;

    /// <summary>Called when the action is confirmed, just before the content breaks.</summary>
    public Action? OnConfirm { get; set; }

    /// <summary>Disables the button.</summary>
    public bool Disabled { get; set; }

    /// <summary>Accessible name of the button (e.g. <c>"Remove Ada Lovelace"</c>).</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Extra Tailwind classes on the button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal bool IsArmed => _armed.Peek();

    protected override void OnUnmount()
    {
        _disarmTimer?.Dispose();
        _disarmTimer = null;
    }

    protected override Node Build()
    {
        _scope = TryUse<ShatterScope>(out var scope) ? scope : null;
        bool armed = _armed.Value;

        var labels = new Span
        {
            Class = "grid place-items-center",
            Children =
            [
                LabelCell(Child ?? "Delete", active: !armed),
                LabelCell(ConfirmLabel ?? "Confirm", active: armed),
            ],
        };

        var btn = new UIButton
        {
            Ref = _btnRef,
            Disabled = Disabled,
            Class = ArcSpecialParts.Cn(
                "inline-flex h-8 items-center justify-center rounded-[9px] border px-3 text-[13px] font-medium cursor-pointer select-none transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-danger/40",
                armed
                    ? "border-danger bg-danger text-white shadow-resting hover:opacity-95"
                    : "border-border bg-surface text-secondary hover:border-danger/40 hover:bg-danger/8 hover:text-danger",
                Disabled ? "opacity-50 pointer-events-none" : null,
                Class),
            OnClick = HandlePress,
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && _armed.Peek())
                {
                    e.PreventDefault();
                    Disarm();
                }
            },
            OnBlur = _ =>
            {
                if (_armed.Peek()) Disarm();
            },
            Children = [labels],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-shatter-button";
        btn.Attributes["data-armed"] = armed ? "true" : "false";
        if (!string.IsNullOrEmpty(AriaLabel))
        {
            btn.Attributes["aria-label"] = AriaLabel;
        }
        if (Rest is not null)
        {
            btn.MergeAttributes(Rest);
        }

        var live = new Span(_announcement.Value) { Class = "sr-only" };
        live.Attributes["role"] = "status";
        live.Attributes["aria-live"] = "polite";
        live.Attributes["aria-atomic"] = "true";

        return new Fragment([btn, live]);
    }

    private static Span LabelCell(Node content, bool active)
    {
        var cell = new Span
        {
            Class = ArcSpecialParts.Cn(
                "col-start-1 row-start-1 inline-flex items-center justify-center gap-1.5 whitespace-nowrap leading-none transition-all duration-150 ease-out",
                active ? "opacity-100 translate-y-0 scale-100" : "opacity-0 translate-y-1 scale-95 pointer-events-none"),
            Children = [content],
        };
        if (!active) cell.Attributes["aria-hidden"] = "true";
        return cell;
    }

    private void HandlePress(PointerEvent e)
    {
        if (Disabled) return;

        if (Confirm && !_armed.Peek())
        {
            _armed.Value = true;
            _announcement.Value = ArmedAnnouncement;
            _disarmTimer?.Dispose();
            _disarmTimer = TimeoutMs > 0 && Root?.Clock is { } clock
                ? clock.Schedule(TimeSpan.FromMilliseconds(TimeoutMs), Disarm)
                : null;
            return;
        }

        Disarm();
        OnConfirm?.Invoke();

        if (_scope is { } scope)
        {
            // Pointer and touch presses break from the press point; keyboard (synthetic) presses from the button's middle.
            Point origin;
            if (!e.IsSynthetic && e.PointerId >= 0)
            {
                origin = e.Position;
            }
            else if (_btnRef.Current is { } el)
            {
                origin = el.GetBoundingClientRect().Center;
            }
            else
            {
                origin = e.Position;
            }
            scope.BreakFrom(origin);
        }
    }

    private void Disarm()
    {
        _disarmTimer?.Dispose();
        _disarmTimer = null;
        if (_armed.Peek())
        {
            _armed.Value = false;
            _announcement.Value = "";
        }
    }
}
