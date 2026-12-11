using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Single architectural stratum rendered in <see cref="ExplodedView"/>.</summary>
public sealed record ExplodedLayer(string Id, string Name, string Tagline, string Caption, IReadOnlyList<string> Highlights, int ColorIndex);

/// <summary>
/// Layered 3D product architecture explorer (1:1 port of official <c>TKCode.Arc/Blocks/Showpieces/ExplodedView</c>):
/// <para>
/// Projects parallel architecture strata through a true 3D perspective camera (<c>perspective = 2400</c>,
/// <c>rotateX(60°) rotateZ(-40°)</c>) on a retained <see cref="DrawingSurface"/> with 60Hz spring-interpolated
/// explosion &amp; per-layer lift, direct canvas quad hit-testing (hover &amp; click any layer), drag-to-orbit tilt/turn,
/// callout anchor connectors, and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class ExplodedView : Component
{
    private const double DefaultPerspective = 2400.0;
    private const double DefaultTiltDeg = 58.0;
    private const double DefaultTurnDeg = -36.0;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<double> _explodePct = new(72.0);
    private readonly State<string> _selectedLayerId = new("motion");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly PathBuilder _planePath = new();
    private readonly PathBuilder _shadowPath = new();

    // Imperative 60Hz spring state (0 DOM rebuilds during explode/hover/orbit!)
    private float _currentExplode = 0.72f;
    private float _targetExplode = 0.72f;
    private float _explodeVel;
    private float _turnOffsetDeg;
    private float _tiltOffsetDeg;
    private bool _dragging;
    private Point _lastPointer;
    private int _hoveredLayerIdx = -1;
    private Point[,] _projectedQuads = new Point[0, 4];
    private IReadOnlyList<ExplodedLayer> _lastLayers = Array.Empty<ExplodedLayer>();
    private int _lastSelIdx;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private int _paintVersion;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int HoveredLayerIndex => _hoveredLayerIdx;

    public string Title { get; set; } = "Exploded architecture stack";
    public string Subtitle { get; set; } = "Drag the explode slider to separate system layers and inspect each stratum's responsibilities.";
    public IReadOnlyList<ExplodedLayer> Layers { get; set; } = DefaultLayers;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ExplodedView>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public double ActiveExplodePercent => _explodePct.Peek();
    public string ActiveLayerId => _selectedLayerId.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Animates the stack to a target explosion percentage (0–100).</summary>
    public void SetExplodePercent(double pct)
    {
        double clamped = Math.Clamp(pct, 0, 100);
        _explodePct.Value = clamped;
        _targetExplode = (float)(clamped / 100.0);
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentExplode = _targetExplode;
            _explodeVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Selects a layer by ID and smoothly expands the stack if collapsed.</summary>
    public void SelectLayer(string id)
    {
        _selectedLayerId.Value = id;
        var layers = Layers ?? Array.Empty<ExplodedLayer>();
        for (int i = 0; i < layers.Count; i++)
        {
            if (string.Equals(layers[i].Id, id, StringComparison.Ordinal))
            {
                _announcement.Value = "Focused layer " + layers[i].Name;
                break;
            }
        }
        if (_explodePct.Peek() < 35)
        {
            SetExplodePercent(75);
        }
        else
        {
            InvalidateSurface();
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var layers = Layers ?? Array.Empty<ExplodedLayer>();
        _lastLayers = layers;
        if (layers.Count == 0)
        {
            return BlockParts.Shell("arc-block-exploded-view", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        double pct = Math.Clamp(_explodePct.Value, 0, 100);
        _targetExplode = (float)(pct / 100.0);
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentExplode = _targetExplode;
            _explodeVel = 0f;
        }

        string selId = _selectedLayerId.Value;
        int selIdx = 0;
        for (int i = 0; i < layers.Count; i++)
        {
            if (string.Equals(layers[i].Id, selId, StringComparison.Ordinal)) { selIdx = i; break; }
        }
        _lastSelIdx = selIdx;
        var active = layers[selIdx];

        if (_projectedQuads.GetLength(0) != layers.Count)
        {
            _projectedQuads = new Point[layers.Count, 4];
        }

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            if (MathF.Abs(_targetExplode - _currentExplode) > 0.002f)
            {
                EnsureAnimationLoop();
            }
            return StopAnimationLoop;
        });

        var presets = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BlockParts.PillButton("Collapsed", pct <= 5, () =>
                {
                    SetExplodePercent(0);
                    _announcement.Value = "Collapsed architecture stack.";
                }),
                BlockParts.PillButton("Exploded", pct >= 85, () =>
                {
                    SetExplodePercent(100);
                    _announcement.Value = "Fully exploded architecture stack.";
                }),
            ],
        };

        // True 3D perspective layer stack on retained DrawingSurface (0 DOM rebuilds!)
        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 310f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 310px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-exploded-view-surface";

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-control cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children = [surface],
        };
        stage.Attributes["data-slot"] = "arc-exploded-view-stage";

        // Layer picker list (sidebar)
        var layerButtons = new NodeList(layers.Count);
        for (int i = 0; i < layers.Count; i++)
        {
            var l = layers[i];
            string lid = l.Id;
            bool isSel = i == selIdx;
            Color swatch = BlockParts.SeriesColor(l.ColorIndex);

            var btn = new UIButton
            {
                Key = lid,
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex items-center justify-between gap-2.5 rounded-control border px-3 py-2.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/40" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectLayer(lid),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(swatch) + ";" },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(l.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(l.Tagline) { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    new Span("L" + (layers.Count - i).ToString(CultureInfo.InvariantCulture)) { Class = "text-[10px] font-semibold text-muted tabular-nums" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isSel ? "true" : "false";
            layerButtons.Add(btn);
        }

        // Focused layer caption card
        var highlightChips = new NodeList(active.Highlights.Count);
        for (int i = 0; i < active.Highlights.Count; i++)
        {
            highlightChips.Add(new Badge
            {
                Key = active.Id + "-hl-" + i.ToString(CultureInfo.InvariantCulture),
                Variant = BadgeVariant.Outline,
                Children = [new UIText(active.Highlights[i])],
            });
        }

        var captionCard = new Div
        {
            Class = "flex flex-col gap-2 rounded-panel border border-accent/40 bg-accent-subtle/25 p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(active.Name) { Class = "text-sm font-semibold text-foreground" },
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Tagline)] },
                    ],
                },
                new UIText(active.Caption) { Class = "text-xs text-secondary leading-relaxed" },
                new Div { Class = "flex items-center gap-1.5 flex-wrap pt-1", Children = highlightChips },
            ],
        };

        var sliderBar = new Div
        {
            Class = "flex items-center gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new UIText("Explosion") { Class = "text-xs font-semibold text-foreground shrink-0" },
                new Div
                {
                    Class = "flex-1",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = pct,
                            ValueChanged = SetExplodePercent,
                        },
                    ],
                },
                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(pct.ToString("0", CultureInfo.InvariantCulture) + "%")] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-exploded-view",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, presets, ArcIcons.Layers),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-1 flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 min-w-0",
                                    Children = [stage, sliderBar],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-2 w-full lg:w-[290px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        new UIText("Architecture layers") { Class = "text-xs font-semibold text-foreground pb-1 border-b border-border-subtle" },
                                        new Div { Class = "flex flex-col gap-1.5", Children = layerButtons },
                                    ],
                                },
                            ],
                        },
                        captionCard,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- 3D Perspective Projection, Hit-Testing & 60Hz Spring Loop ----

    private static Point Project3D(double x, double y, double z, double tiltDeg, double turnDeg, double perspective, float cx, float cy)
    {
        double turn = turnDeg * (Math.PI / 180.0);
        double tilt = tiltDeg * (Math.PI / 180.0);
        double cosB = Math.Cos(turn), sinB = Math.Sin(turn);
        double cosA = Math.Cos(tilt), sinA = Math.Sin(tilt);

        double x1 = x * cosB - y * sinB;
        double y1 = x * sinB + y * cosB;
        double y2 = y1 * cosA - z * sinA;
        double z2 = y1 * sinA + z * cosA;

        double f = perspective / Math.Max(200.0, perspective - z2);
        return new Point(cx + (float)(x1 * f), cy + (float)(y2 * f));
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private int HitTestLayer(Point pt)
    {
        int n = _projectedQuads.GetLength(0);
        // Test top-to-bottom (index 0 is topmost visually)
        for (int i = 0; i < n; i++)
        {
            if (PointInQuad(pt, _projectedQuads[i, 0], _projectedQuads[i, 1], _projectedQuads[i, 2], _projectedQuads[i, 3]))
            {
                return i;
            }
        }
        return -1;
    }

    private static bool PointInQuad(Point p, Point a, Point b, Point c, Point d)
    {
        static float Cross(Point o, Point u, Point v) => (u.X - o.X) * (v.Y - o.Y) - (u.Y - o.Y) * (v.X - o.X);
        float c1 = Cross(a, b, p);
        float c2 = Cross(b, c, p);
        float c3 = Cross(c, d, p);
        float c4 = Cross(d, a, p);
        bool allPos = c1 >= 0 && c2 >= 0 && c3 >= 0 && c4 >= 0;
        bool allNeg = c1 <= 0 && c2 <= 0 && c3 <= 0 && c4 <= 0;
        return allPos || allNeg;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        int hit = HitTestLayer(pt);
        if (hit >= 0 && hit < _lastLayers.Count)
        {
            SelectLayer(_lastLayers[hit].Id);
            return;
        }
        _dragging = true;
        _lastPointer = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (_dragging)
        {
            _turnOffsetDeg = Math.Clamp(_turnOffsetDeg + (pt.X - _lastPointer.X) * 0.25f, -24f, 24f);
            _tiltOffsetDeg = Math.Clamp(_tiltOffsetDeg + (pt.Y - _lastPointer.Y) * 0.18f, -14f, 14f);
            _lastPointer = pt;
            InvalidateSurface();
            return;
        }

        int hit = HitTestLayer(pt);
        if (hit != _hoveredLayerIdx)
        {
            _hoveredLayerIdx = hit;
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        _dragging = false;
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

        FrameTickCount++;
        const float dt = 1f / 60f;
        const float omega = 14.0f;
        const float zeta = 0.90f;

        float disp = _currentExplode - _targetExplode;
        float acc = -(omega * omega) * disp - (2f * zeta * omega) * _explodeVel;
        _explodeVel += acc * dt;
        _currentExplode += _explodeVel * dt;

        bool moving = MathF.Abs(_currentExplode - _targetExplode) > 0.0015f || MathF.Abs(_explodeVel) > 0.005f;
        if (!moving)
        {
            _currentExplode = _targetExplode;
            _explodeVel = 0f;
        }

        InvalidateSurface();
        if (moving)
        {
            EnsureAnimationLoop();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 4f || bounds.Height <= 4f || _lastLayers.Count == 0) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        int n = _lastLayers.Count;
        float t = Math.Clamp(_currentExplode, 0f, 1f);

        dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.45));

        float cx = bounds.Left + bounds.Width * 0.46f;
        float cy = bounds.Top + bounds.Height * 0.52f;
        double hw = Math.Min(bounds.Width * 0.27, 132.0);
        double hh = Math.Min(bounds.Height * 0.25, 72.0);
        double tiltDeg = (DefaultTiltDeg + _tiltOffsetDeg) * t;
        double turnDeg = (DefaultTurnDeg + _turnOffsetDeg) * t;
        double gap = 46.0 * t;

        // Paint bottom-to-top (index n-1 farthest, index 0 closest)
        for (int i = n - 1; i >= 0; i--)
        {
            bool isSel = i == _lastSelIdx;
            bool isHov = i == _hoveredLayerIdx;
            double z = (((n - 1) * 0.5) - i) * gap + (isSel && t > 0.12f ? 10.0 : isHov && t > 0.12f ? 5.0 : 0.0);

            Point p0 = Project3D(-hw, -hh, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
            Point p1 = Project3D(hw, -hh, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
            Point p2 = Project3D(hw, hh, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
            Point p3 = Project3D(-hw, hh, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);

            if (i < _projectedQuads.GetLength(0))
            {
                _projectedQuads[i, 0] = p0;
                _projectedQuads[i, 1] = p1;
                _projectedQuads[i, 2] = p2;
                _projectedQuads[i, 3] = p3;
            }

            Color accent = BlockParts.SeriesColor(_lastLayers[i].ColorIndex);

            // Grounded drop shadow
            _shadowPath.Clear();
            _shadowPath.MoveTo(p0.X, p0.Y + 6f);
            _shadowPath.LineTo(p1.X, p1.Y + 6f);
            _shadowPath.LineTo(p2.X, p2.Y + 6f);
            _shadowPath.LineTo(p3.X, p3.Y + 6f);
            _shadowPath.Close();
            dc.FillPath(_shadowPath.ToPathShared(), ArcColor.WithOpacity(tokens.Foreground, isSel ? 0.16 : 0.08));

            // Projected 3D layer plane
            _planePath.Clear();
            _planePath.MoveTo(p0);
            _planePath.LineTo(p1);
            _planePath.LineTo(p2);
            _planePath.LineTo(p3);
            _planePath.Close();
            var path = _planePath.ToPathShared();
            dc.FillPath(path, ArcColor.LerpOklab(tokens.Surface, accent, isSel ? 0.24 : isHov ? 0.16 : 0.09));
            dc.StrokePath(path, isSel || isHov ? accent : tokens.BorderStrong, new Stroke(isSel ? 2.4f : 1.25f, StrokeCap.Round, StrokeJoin.Round));

            // Projected schematic accent bar inside the stratum
            Point b0 = Project3D(-hw * 0.72, 0, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
            Point b1 = Project3D(hw * 0.56, 0, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
            dc.DrawLine(b0, b1, ArcColor.WithOpacity(accent, isSel ? 0.88 : 0.48), new Stroke(3.2f, StrokeCap.Round));

            // Callout connector line to right anchor when exploded
            if (t > 0.18f)
            {
                Point edgePt = Project3D(hw, 0, z, tiltDeg, turnDeg, DefaultPerspective, cx, cy);
                var targetPt = new Point(bounds.Right - 22f, edgePt.Y);
                dc.DrawLine(edgePt, targetPt, ArcColor.WithOpacity(isSel ? accent : tokens.BorderStrong, isSel ? 0.85 : 0.55), new Stroke(1.2f));
                dc.FillCircle(edgePt, isSel ? 4.0f : 3.2f, accent);
            }
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static readonly ExplodedLayer[] DefaultLayers =
    [
        new("ui", "UI Chrome", "Design tokens & shells", "Declarative AwAUI component tree styled with semantic Arc tokens, accessible focus rings, and zero-flicker dark/light polarity.", ["OKLCH tokens", "Keyboard a11y", "Tailwind v4"], 0),
        new("motion", "State & Motion", "Signals & springs", "Reactive State<T> signals coupled with critically damped spring choreography that degrades cleanly under reduced motion.", ["ArcSpring physics", "MotionValue", "Reduced-motion safe"], 1),
        new("data", "Data Graph", "Typed projections", "Normalized client cache and AOT-friendly records feeding tables, charts, and drilldown facets without reflection.", ["AOT safe", "Incremental diff", "Zero reflection"], 2),
        new("edge", "API Edge", "Low-latency gateway", "Global edge routing with streaming responses, rate limits, and real-time event fanout under 45 ms p95.", ["HTTP/3 edge", "SSE streams", "TLS termination"], 3),
        new("storage", "Storage", "Durable ledger", "Multi-region replicated storage engine with point-in-time recovery, columnar analytics snapshots, and audit logs.", ["PITR snapshots", "Columnar parquet", "AES-256"], 4),
    ];
}
