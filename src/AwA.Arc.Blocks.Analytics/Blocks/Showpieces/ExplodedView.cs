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

/// <summary>One stratum in the 3D layered UI stack rendered by <see cref="ExplodedView"/>.</summary>
public sealed record ExplodedLayer(string Id, string Name, string Role, string Description, int ColorIndex);

/// <summary>
/// Layered 3D exploded UI product view (1:1 port of official <c>uiarc.dev/components/blocks/exploded-view</c>):
/// <para>
/// Renders a live 5-layer Tally budgeting phone screen (<c>Surface</c>, <c>Layout Grid</c>, <c>Content</c>,
/// <c>Controls</c>, <c>Floating Overlay</c>) in true 3D perspective projection on a retained <see cref="DrawingSurface"/>.
/// As the stack explodes, the phone screen tilts back, all five strata separate cleanly with realistic 3D UI
/// artwork and drop shadows, flat-space callout labels with leader lines follow each layer, and 7 story stops
/// (Assembled → 5 layers → Reassembled) take each layer into focus with zero per-frame DOM rebuilds and zero idle timers.
/// </para>
/// </summary>
public sealed partial class ExplodedView : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<double> _explodePct = new(68.0);
    private readonly State<string> _activeLayerId = new("content");
    private readonly State<int> _stopIndex = new(3); // 0=Assembled, 1..5=Layers bottom..top, 6=Reassembled
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();

    // Imperative 60Hz spring state (0 DOM rebuilds during explode/orbit/focus!)
    private float _currentExplode = 0.68f;
    private float _targetExplode = 0.68f;
    private float _explodeVel;
    private const float DefaultYaw = -30f;
    private const float DefaultPitch = 56f;

    private float _yawDeg = DefaultYaw;
    private float _targetYaw = DefaultYaw;
    private float _pitchDeg = DefaultPitch;
    private float _targetPitch = DefaultPitch;

    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPointer;
    private string? _hoveredLayerId;
    private readonly Point[][] _projectedQuads = new Point[8][];
    private IReadOnlyList<ExplodedLayer> _lastLayers = Array.Empty<ExplodedLayer>();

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
    internal string? HoveredLayerId => _hoveredLayerId;

    public string Title { get; set; } = "Built in layers";
    public string Subtitle { get; set; } = "Take the Tally home screen apart. Five 3D layers separate with callout labels, take turns in focus, and close into one calm surface.";
    public IReadOnlyList<ExplodedLayer> Layers { get; set; } = DefaultLayers;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ExplodedView>? OnReady { get; set; }
    public Action<int>? OnStopChange { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public double ActiveExplodePercent => _explodePct.Peek();
    public string ActiveLayerId => _activeLayerId.Peek();
    public int ActiveStopIndex => _stopIndex.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Smoothly springs the 3D stack separation to <paramref name="percent"/> (0 = flat assembled screen, 100 = fully exploded).</summary>
    public void SetExplodePercent(double percent)
    {
        double clamped = Math.Clamp(percent, 0.0, 100.0);
        _explodePct.Value = clamped;
        _targetExplode = (float)(clamped / 100.0);
        if (clamped <= 2.0)
        {
            _targetYaw = 0f;
            _targetPitch = 0f;
            if (_stopIndex.Peek() is > 0 and < 6) _stopIndex.Value = 0;
        }
        else
        {
            if (MathF.Abs(_targetYaw) < 8f) _targetYaw = DefaultYaw;
            if (_targetPitch < 14f) _targetPitch = DefaultPitch;
        }

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentExplode = _targetExplode;
            _explodeVel = 0f;
            _yawDeg = _targetYaw;
            _pitchDeg = _targetPitch;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Jumps to one of the 7 story stops (0 = Assembled, 1..5 = Layers bottom-to-top, 6 = Reassembled).</summary>
    public void SetStop(int stop)
    {
        var layers = Layers ?? Array.Empty<ExplodedLayer>();
        int clamped = Math.Clamp(stop, 0, Math.Max(1, layers.Count + 1));
        _stopIndex.Value = clamped;
        OnStopChange?.Invoke(clamped);

        if (clamped == 0 || clamped > layers.Count)
        {
            SetExplodePercent(0);
            _announcement.Value = clamped == 0 ? "Assembled phone screen." : "Reassembled into one calm surface.";
            return;
        }

        var layer = layers[clamped - 1];
        _activeLayerId.Value = layer.Id;
        _targetYaw = DefaultYaw + (clamped - 3) * 3.5f;
        _targetPitch = DefaultPitch;
        SetExplodePercent(82);
        _announcement.Value = "Focused layer " + layer.Name + ": " + layer.Role;
    }

    /// <summary>Selects a layer by ID (auto-explodes to 75% if currently collapsed).</summary>
    public void SelectLayer(string id)
    {
        _activeLayerId.Value = id;
        var layers = Layers ?? Array.Empty<ExplodedLayer>();
        int matchedIdx = -1;
        for (int i = 0; i < layers.Count; i++)
        {
            if (string.Equals(layers[i].Id, id, StringComparison.Ordinal))
            {
                matchedIdx = i;
                break;
            }
        }
        if (matchedIdx >= 0)
        {
            _stopIndex.Value = matchedIdx + 1;
            OnStopChange?.Invoke(matchedIdx + 1);
            _announcement.Value = "Inspecting layer " + layers[matchedIdx].Name + ": " + layers[matchedIdx].Role;
        }
        else
        {
            _announcement.Value = "Inspecting layer " + id + ".";
        }

        if (_explodePct.Peek() < 30.0)
        {
            SetExplodePercent(75.0);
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
        if (layers.Count == 0)
        {
            return BlockParts.Shell("arc-block-exploded-view", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        _lastLayers = layers;
        double explodePct = Math.Clamp(_explodePct.Value, 0, 100);
        _targetExplode = (float)(explodePct / 100.0);
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentExplode = _targetExplode;
            _explodeVel = 0f;
            _yawDeg = _targetYaw;
            _pitchDeg = _targetPitch;
        }

        string activeId = _activeLayerId.Value;
        int stop = Math.Clamp(_stopIndex.Value, 0, layers.Count + 1);
        var active = layers.FirstOrDefault(l => string.Equals(l.Id, activeId, StringComparison.Ordinal)) ?? layers[^1];

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            return StopAnimationLoop;
        });

        var trailing = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton("Assembled", explodePct < 10, () => SetStop(0)),
                BlockParts.PillButton("Exploded", explodePct >= 60, () =>
                {
                    if (stop == 0 || stop > layers.Count) SetStop(Math.Min(3, layers.Count));
                    else SetExplodePercent(82);
                }),
                BlockParts.PillButton("←", false, () => SetStop((stop - 1 + (layers.Count + 2)) % (layers.Count + 2))),
                BlockParts.PillButton("→", false, () => SetStop((stop + 1) % (layers.Count + 2))),
            ],
        };

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 396f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 396px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-exploded-view-surface";

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-panel border border-border bg-surface-raised cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children =
            [
                surface,
                new Div
                {
                    Class = "flex items-center gap-3 border-t border-border-subtle bg-surface px-4 py-2.5",
                    Children =
                    [
                        new UIText("Separation") { Class = "text-xs font-medium text-secondary shrink-0" },
                        new Div
                        {
                            Class = "flex-1 min-w-[100px]",
                            Children =
                            [
                                new Slider
                                {
                                    Min = 0,
                                    Max = 100,
                                    Step = 2,
                                    Value = explodePct,
                                    ValueChanged = SetExplodePercent,
                                },
                            ],
                        },
                        new UIText(explodePct.ToString("0", CultureInfo.InvariantCulture) + "%") { Class = "text-xs font-semibold text-foreground tabular-nums w-9 text-right shrink-0" },
                    ],
                },
            ],
        };
        stage.Attributes["data-slot"] = "arc-exploded-view-stage";

        // 7-stop narrative stepper bar (0 Assembled, 1..5 Layers, 6 Reassembled)
        var stopButtons = new NodeList(layers.Count + 2);
        for (int s = 0; s <= layers.Count + 1; s++)
        {
            int capturedStop = s;
            bool isCurrent = s == stop;
            string sLabel = s == 0 ? "0 · Flat" : (s > layers.Count ? "6 · Done" : "L" + s.ToString(CultureInfo.InvariantCulture));
            var sb = new UIButton
            {
                Key = "stop-" + s.ToString(CultureInfo.InvariantCulture),
                Class = BlockParts.Cn(
                    "inline-flex h-7 items-center justify-center rounded-pill border px-2.5 text-[11px] font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isCurrent ? "border-accent bg-accent text-accent-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => SetStop(capturedStop),
                Children = [new UIText(sLabel)],
            };
            sb.Attributes["type"] = "button";
            if (isCurrent) sb.Attributes["aria-current"] = "step";
            stopButtons.Add(sb);
        }

        // Focused stop narrative caption
        (string capTitle, string capTag, string capBody) = stop == 0
            ? ("Assembled screen", "Stop 0 / 6", "At rest, all five strata lock together into one calm budgeting screen with zero visible seams.")
            : stop > layers.Count
                ? ("Back into one surface", "Stop 6 / 6", "Every layer glides back to z = 0, restoring the unified Tally home screen.")
                : (active.Name, "L" + stop.ToString(CultureInfo.InvariantCulture) + " · " + active.Role, active.Description);

        var captionCard = new Div
        {
            Class = "flex flex-col gap-1.5 rounded-panel border border-accent/40 bg-accent-subtle/20 px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(capTitle) { Class = "text-sm font-semibold text-foreground" },
                        new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(capTag)] },
                    ],
                },
                new UIText(capBody) { Class = "text-xs text-secondary leading-relaxed" },
            ],
        };

        // Layer stack selector (top to bottom: L5 .. L1)
        var layerButtons = new NodeList(layers.Count);
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            var layer = layers[i];
            string lid = layer.Id;
            bool isSel = stop > 0 && stop <= layers.Count && string.Equals(layer.Id, active.Id, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(layer.ColorIndex);

            var btn = new UIButton
            {
                Key = lid,
                Class = BlockParts.Cn(
                    "arc-analytics-layer w-full min-w-0 flex items-center justify-between gap-2.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isSel ? "border-accent bg-accent-subtle/35" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectLayer(lid),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0 flex-1",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(layer.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(layer.Role) { Class = "text-[11px] text-secondary truncate" },
                                ],
                            },
                        ],
                    },
                    new UIText("L" + (i + 1).ToString(CultureInfo.InvariantCulture)) { Class = "text-[11px] font-semibold text-muted tabular-nums shrink-0" },
                ],
            };
            btn.Attributes["type"] = "button";
            layerButtons.Add(btn);
        }

        return BlockParts.Shell(
            "arc-block-exploded-view",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Layers),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 lg:grid-cols-[1.2fr_1fr] gap-4 items-start",
                            Children =
                            [
                                stage,
                                new Div
                                {
                                    Class = "flex flex-col gap-3 min-w-0",
                                    Children =
                                    [
                                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = stopButtons },
                                        captionCard,
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                                            Children =
                                            [
                                                new Div
                                                {
                                                    Class = "flex items-center justify-between gap-2",
                                                    Children =
                                                    [
                                                        new UIText("Screen strata (top → bottom)") { Class = "text-xs font-semibold text-foreground" },
                                                        new UIText("Click to focus") { Class = "text-[11px] text-muted" },
                                                    ],
                                                },
                                                new Div { Class = "flex flex-col gap-1.5", Children = layerButtons },
                                            ],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- Retained 3D Perspective Stage, Hit-Testing & 60Hz Spring (0 DOM rebuilds!) ----

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private string? HitTestLayer(Point pt)
    {
        // Hit-test top-to-bottom (highest Z layer first)
        for (int i = _lastLayers.Count - 1; i >= 0; i--)
        {
            if (i < _projectedQuads.Length && _projectedQuads[i] is { Length: 4 } q && PointInQuad(pt, q))
            {
                return _lastLayers[i].Id;
            }
        }
        return null;
    }

    private static bool PointInQuad(Point p, Point[] q)
    {
        bool inside = false;
        for (int i = 0, j = 3; i < 4; j = i++)
        {
            if (((q[i].Y > p.Y) != (q[j].Y > p.Y))
                && (p.X < (q[j].X - q[i].X) * (p.Y - q[i].Y) / ((q[j].Y - q[i].Y) + 1e-6f) + q[i].X))
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        _dragging = true;
        _dragMoved = false;
        _downPos = pt;
        _lastPointer = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (_dragging)
        {
            if (!_dragMoved && (MathF.Abs(pt.X - _downPos.X) > 4f || MathF.Abs(pt.Y - _downPos.Y) > 4f))
            {
                _dragMoved = true;
            }
            if (_dragMoved)
            {
                _yawDeg = Math.Clamp(_yawDeg + (pt.X - _lastPointer.X) * 0.42f, -68f, 68f);
                _pitchDeg = Math.Clamp(_pitchDeg + (pt.Y - _lastPointer.Y) * 0.34f, 8f, 74f);
                _targetYaw = _yawDeg;
                _targetPitch = _pitchDeg;
                InvalidateSurface();
            }
            _lastPointer = pt;
            return;
        }

        string? hit = HitTestLayer(pt);
        if (!string.Equals(hit, _hoveredLayerId, StringComparison.Ordinal))
        {
            _hoveredLayerId = hit;
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (!_dragMoved && HitTestLayer(ToLocal(e)) is { } hit)
        {
            SelectLayer(hit);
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

        FrameTickCount++;
        const float dt = 1f / 60f;
        const float omega = 14f;
        const float zeta = 0.92f;
        bool moving = false;

        float diff = _currentExplode - _targetExplode;
        if (MathF.Abs(diff) > 0.002f || MathF.Abs(_explodeVel) > 0.01f)
        {
            float acc = -(omega * omega) * diff - (2f * zeta * omega) * _explodeVel;
            _explodeVel += acc * dt;
            _currentExplode = Math.Clamp(_currentExplode + _explodeVel * dt, 0f, 1.05f);
            if (MathF.Abs(_currentExplode - _targetExplode) <= 0.002f && MathF.Abs(_explodeVel) <= 0.01f)
            {
                _currentExplode = _targetExplode;
                _explodeVel = 0f;
            }
            else moving = true;
        }

        if (MathF.Abs(_yawDeg - _targetYaw) > 0.15f)
        {
            _yawDeg += (_targetYaw - _yawDeg) * MathF.Min(1f, dt * 11f);
            moving = true;
        }
        else _yawDeg = _targetYaw;

        if (MathF.Abs(_pitchDeg - _targetPitch) > 0.15f)
        {
            _pitchDeg += (_targetPitch - _pitchDeg) * MathF.Min(1f, dt * 11f);
            moving = true;
        }
        else _pitchDeg = _targetPitch;

        InvalidateSurface();
        if (moving) EnsureAnimationLoop();
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 12f || bounds.Height <= 12f) return;

        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        var layers = _lastLayers;
        if (layers.Count == 0) return;

        // Subtle studio backdrop
        dc.FillRect(bounds, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.45));

        float explode = Math.Clamp(_currentExplode, 0f, 1f);
        // The upright phone screen lies back (pitch about X) and turns (yaw about vertical) as it explodes,
        // so every stratum separates along the true vertical axis with clean, readable gaps.
        // Tilt leads separation (full lie-back by ~50%), like the scroll timeline in Arc's exploded view.
        float tiltT = Math.Clamp(explode / 0.5f, 0f, 1f);
        float tilt = tiltT * (2f - tiltT);
        float effYaw = (_yawDeg * tilt) * (MathF.PI / 180f);
        float effPitch = (_pitchDeg * tilt) * (MathF.PI / 180f);
        float cosY = MathF.Cos(effYaw), sinY = MathF.Sin(effYaw);
        float cosP = MathF.Cos(effPitch), sinP = MathF.Sin(effPitch);

        // Fit phone + separated stack inside the stage (labels reserve the right column)
        bool narrow = bounds.Width < 440f;
        float labelColumn = narrow ? 112f : 150f;
        float layerSpacing = explode * MathF.Min(46f, bounds.Height * 0.115f);
        float stackRise = layerSpacing * (layers.Count - 1) * sinP;
        float maxPhoneHalfH = (bounds.Height - 44f - stackRise) / (2f * MathF.Max(0.42f, cosP + 0.18f * sinP));
        float phoneHalfW = MathF.Min(MathF.Min((bounds.Width - labelColumn) * 0.24f, 92f), maxPhoneHalfH / 1.9f);
        phoneHalfW = MathF.Max(36f, phoneHalfW);
        float phoneHalfH = phoneHalfW * 1.9f;
        float cx = bounds.Left + MathF.Max(phoneHalfW + 24f, (bounds.Width - labelColumn * explode) * 0.5f);
        float cy = bounds.Top + bounds.Height * 0.5f - 6f;
        const float focal = 900f;

        // Project normalized phone coordinates u in [-1..1] (x), v in [-1..1] (y, -1=top, +1=bottom), z (layer height toward viewer)
        Point ProjectPhone(float u, float v, float zHeight)
        {
            float x = u * phoneHalfW;
            float y = -v * phoneHalfH; // world Y up
            float z = zHeight;

            // Lie back about X: top recedes, layer normal swings up
            float y1 = y * cosP + z * sinP;
            float z1 = -y * sinP + z * cosP;

            // Turn about vertical axis
            float x2 = x * cosY + z1 * sinY;
            float z2 = -x * sinY + z1 * cosY;

            float persp = focal / MathF.Max(300f, focal - z2);
            return new Point(cx + x2 * persp, cy - y1 * persp);
        }

        // Precompute de-collided callout label rows (min 17px apart, bottom layer lowest)
        Span<float> labelY = stackalloc float[Math.Min(8, layers.Count)];
        Span<Point> labelAnchor = stackalloc Point[labelY.Length];
        float centerIdxPre = (layers.Count - 1) * 0.5f;
        for (int i = 0; i < labelY.Length; i++)
        {
            float zi = (i - centerIdxPre) * layerSpacing;
            labelAnchor[i] = ProjectPhone(1f, 0f, zi);
            labelY[i] = labelAnchor[i].Y;
        }
        for (int i = 1; i < labelY.Length; i++)
        {
            if (labelY[i] > labelY[i - 1] - 17f) labelY[i] = labelY[i - 1] - 17f;
        }

        string activeId = _activeLayerId.Peek();
        int stop = _stopIndex.Peek();
        bool hasSingleFocus = stop > 0 && stop <= layers.Count && explode > 0.15f;
        float centerIdx = (layers.Count - 1) * 0.5f;

        // Paint layers bottom-to-top (L1 Surface .. L5 Floating)
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            bool isSel = hasSingleFocus && string.Equals(layer.Id, activeId, StringComparison.Ordinal);
            bool isHov = string.Equals(layer.Id, _hoveredLayerId, StringComparison.Ordinal);
            Color col = BlockParts.SeriesColor(layer.ColorIndex);

            float focusLift = isSel ? 9f * explode : (isHov ? 5f * explode : 0f);
            float z = (i - centerIdx) * layerSpacing + focusLift;
            double dimMul = (hasSingleFocus && !isSel && !isHov) ? 0.62 : 1.0;

            var p0 = ProjectPhone(-1f, -1f, z);
            var p1 = ProjectPhone(1f, -1f, z);
            var p2 = ProjectPhone(1f, 1f, z);
            var p3 = ProjectPhone(-1f, 1f, z);
            if (i < _projectedQuads.Length) _projectedQuads[i] = [p0, p1, p2, p3];

            // Soft drop shadow cast below each plane (independent VectorPath!)
            if (explode > 0.04f || i == 0)
            {
                float shZ = z - 8f - (i == 0 ? 6f : 0f);
                var s0 = ProjectPhone(-0.98f, -0.98f, shZ);
                var s1 = ProjectPhone(0.98f, -0.98f, shZ);
                var s2 = ProjectPhone(0.98f, 0.98f, shZ);
                var s3 = ProjectPhone(-0.98f, 0.98f, shZ);
                byte shAlpha = (byte)(Math.Clamp((i == 0 ? 34 : 18) * dimMul, 4, 42));
                ShowpieceCanvasText.FillQuad(dc, s0, s1, s2, s3, Color.FromRgba(0, 0, 0, shAlpha));
            }

            // Base plane surface (Layer 0 is opaque phone screen; upper layers are translucent glass strata when exploded)
            double planeOpacity = i == 0
                ? 0.98 * dimMul
                : (explode < 0.05f ? 0.0 : (isSel ? 0.88 : 0.72) * dimMul);

            if (planeOpacity > 0.01)
            {
                Color baseFill = i == 0
                    ? tokens.Surface
                    : Oklch.MixOklab(tokens.Surface, col, isSel ? 0.14 : 0.05);
                Color strokeCol = isSel
                    ? tokens.Accent
                    : (isHov ? col : ArcColor.WithOpacity(tokens.BorderStrong, i == 0 ? 0.9 : 0.7));
                ShowpieceCanvasText.FillQuad(
                    dc, p0, p1, p2, p3,
                    ArcColor.WithOpacity(baseFill, planeOpacity),
                    ArcColor.WithOpacity(strokeCol, dimMul),
                    isSel ? 2.0f : (i == 0 ? 1.5f : 1.0f));
            }

            // Render authentic 3D-projected Tally budgeting phone screen art for each stratum!
            PaintPhoneLayerArtwork(dc, i, z, explode, dimMul, col, tokens, ProjectPhone);

            // Flat-space callout leader line + crisp readable label anchored to the right edge of each stratum!
            if (explode > 0.12f)
            {
                double labelAlpha = Math.Clamp((explode - 0.12f) / 0.25f, 0f, 1f) * (isSel || isHov ? 1.0 : 0.78);
                var anchor = ProjectPhone(1f, 0f, z);
                float rowY = i < labelY.Length ? labelY[i] - (z - (i - centerIdx) * layerSpacing) * sinP : anchor.Y;
                float elbowX = MathF.Min(bounds.Right - labelColumn + 4f, MathF.Max(anchor.X + 18f, cx + phoneHalfW + 26f));
                var knee = new Point(elbowX - 10f, rowY);
                var elbow = new Point(elbowX, rowY);

                Color lineCol = isSel ? tokens.Accent : (isHov ? col : ArcColor.WithOpacity(tokens.BorderStrong, 0.85));
                var lineStroke = new Stroke(isSel ? 1.7f : 1.1f);
                dc.DrawLine(anchor, knee, ArcColor.WithOpacity(lineCol, labelAlpha), lineStroke);
                dc.DrawLine(knee, elbow, ArcColor.WithOpacity(lineCol, labelAlpha), lineStroke);
                dc.FillCircle(anchor, isSel ? 3.4f : 2.5f, ArcColor.WithOpacity(isSel ? tokens.Accent : col, labelAlpha));

                // Layer tag in crisp flat 2D space (never skewed!); names only on narrow stages
                string tag = narrow ? layer.Name : "L" + (i + 1).ToString(CultureInfo.InvariantCulture) + " · " + layer.Name;
                _text.Draw(
                    dc, te, tag,
                    new Point(elbow.X + 7f, elbow.Y - 1f),
                    ArcColor.WithOpacity(isSel ? tokens.Accent : tokens.Foreground, labelAlpha),
                    isSel ? 11f : 10f,
                    isSel ? FontWeight.SemiBold : FontWeight.Medium,
                    maxWidth: MathF.Max(60f, bounds.Right - elbow.X - 12f),
                    alignY: 0.5f);
            }
        }

        // Subtle interactive hint in bottom-left
        _text.DrawHintPill(
            dc, te, bounds,
            explode < 0.08f ? "Assembled Tally screen · Click Exploded or drag slider" : "Drag to orbit 3D stack · Click any stratum to focus",
            tokens);
    }

    private static void PaintPhoneLayerArtwork(
        DrawingContext dc,
        int layerIndex,
        float z,
        float explode,
        double dimMul,
        Color layerColor,
        ArcDesignTokens tokens,
        Func<float, float, float, Point> proj)
    {
        void Quad(float u0, float v0, float u1, float v1, Color fill, Color? stroke = null, float sw = 0.8f)
        {
            ShowpieceCanvasText.FillQuad(
                dc,
                proj(u0, v0, z), proj(u1, v0, z), proj(u1, v1, z), proj(u0, v1, z),
                ArcColor.WithOpacity(fill, dimMul),
                stroke.HasValue ? ArcColor.WithOpacity(stroke.Value, dimMul) : null,
                sw);
        }

        switch (layerIndex)
        {
            case 0: // L1 · Surface (Phone frame bezel, Dynamic Island, subtle ambient gradient card)
                Quad(-0.92f, -0.96f, 0.92f, 0.96f, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.52));
                // Dynamic Island pill
                Quad(-0.24f, -0.955f, 0.24f, -0.905f, tokens.Foreground);
                // Bottom home indicator
                Quad(-0.30f, 0.905f, 0.30f, 0.93f, ArcColor.WithOpacity(tokens.Foreground, 0.45));
                break;

            case 1: // L2 · Layout Grid (4-column grid guides & safe-area rhythm — visible when exploding)
                double gridVis = Math.Clamp((explode - 0.05f) / 0.25f, 0f, 1f) * dimMul;
                if (gridVis > 0.02)
                {
                    var gFill = ArcColor.WithOpacity(layerColor, 0.14 * gridVis);
                    var gLine = ArcColor.WithOpacity(layerColor, 0.45 * gridVis);
                    for (int col = 0; col < 4; col++)
                    {
                        float u0 = -0.84f + col * 0.44f;
                        Quad(u0, -0.86f, u0 + 0.36f, 0.86f, gFill, gLine, 0.7f);
                    }
                }
                break;

            case 2: // L3 · Content (Tally balance hero card + progress bar + 3 expense rows)
                // Balance summary card
                Quad(-0.84f, -0.46f, 0.84f, -0.06f, tokens.Surface, tokens.Border, 0.9f);
                Quad(-0.72f, -0.38f, -0.10f, -0.33f, ArcColor.WithOpacity(tokens.TextMuted, 0.55));
                Quad(-0.72f, -0.27f, 0.24f, -0.17f, ArcColor.WithOpacity(tokens.Foreground, 0.82));
                // Budget utilization bar
                Quad(-0.72f, -0.125f, 0.72f, -0.095f, tokens.SurfaceMuted);
                Quad(-0.72f, -0.125f, 0.28f, -0.095f, tokens.Accent);

                // 3 Transaction rows
                for (int r = 0; r < 3; r++)
                {
                    float vt = 0.0f + r * 0.21f;
                    Quad(-0.84f, vt, 0.84f, vt + 0.17f, tokens.Surface, tokens.Border, 0.8f);
                    Color rowDot = BlockParts.SeriesColor(r);
                    Quad(-0.74f, vt + 0.045f, -0.60f, vt + 0.125f, rowDot);
                    Quad(-0.50f, vt + 0.045f, 0.18f, vt + 0.09f, ArcColor.WithOpacity(tokens.Foreground, 0.75));
                    Quad(-0.50f, vt + 0.11f, -0.05f, vt + 0.14f, ArcColor.WithOpacity(tokens.TextMuted, 0.45));
                    Quad(0.42f, vt + 0.055f, 0.74f, vt + 0.115f, ArcColor.WithOpacity(tokens.Foreground, 0.65));
                }
                break;

            case 3: // L4 · Controls (Segmented filter bar + primary CTA + bottom tab dock)
                // Segmented tabs below the floating toast zone
                Quad(-0.84f, -0.62f, 0.84f, -0.52f, tokens.SurfaceMuted, tokens.Border, 0.8f);
                Quad(-0.80f, -0.605f, -0.24f, -0.535f, tokens.Surface, tokens.BorderStrong, 0.9f);

                // Primary CTA pill button
                Quad(-0.84f, 0.66f, 0.84f, 0.77f, tokens.Accent);
                Quad(-0.28f, 0.70f, 0.28f, 0.73f, Color.White);

                // Bottom navigation bar indicators
                Quad(-0.84f, 0.80f, 0.84f, 0.87f, ArcColor.WithOpacity(tokens.Surface, 0.88), tokens.Border, 0.7f);
                break;

            default: // L5 · Floating Overlay (Elevated notification toast card)
                // Cast subtle shadow just below toast
                Quad(-0.74f, -0.83f, 0.78f, -0.66f, Color.FromRgba(0, 0, 0, 24));
                Quad(-0.76f, -0.86f, 0.76f, -0.69f, tokens.Surface, tokens.Accent, 1.3f);
                Quad(-0.66f, -0.815f, -0.52f, -0.735f, tokens.Success);
                Quad(-0.42f, -0.82f, 0.34f, -0.78f, ArcColor.WithOpacity(tokens.Foreground, 0.82));
                Quad(-0.42f, -0.755f, 0.56f, -0.725f, ArcColor.WithOpacity(tokens.TextSecondary, 0.6));
                break;
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static readonly ExplodedLayer[] DefaultLayers =
    [
        new("surface", "Surface", "Base canvas & hardware chrome", "The foundation canvas, OKLCH surface elevation, status bar and home indicator framing the viewport.", 0),
        new("grid", "Layout Grid", "4-column spacing rhythm", "Responsive 4-column guides and safe-area insets that anchor every card and control cleanly.", 1),
        new("content", "Content", "Budget readout & transactions", "Live monthly balance, utilization bar, and itemized recent spending rows with tabular numerals.", 2),
        new("controls", "Controls", "Tabs, CTA & navigation dock", "Segmented view switcher, primary expense action button, and touch-sized bottom navigation bar.", 3),
        new("floating", "Floating", "Toast & overlay notifications", "Elevated real-time pace alerts floating above the screen with soft depth shadows and accent rings.", 4),
    ];
}
