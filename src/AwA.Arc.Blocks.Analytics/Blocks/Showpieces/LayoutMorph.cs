using System;
using System.Collections.Generic;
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

/// <summary>One curated card item rendered across all 6 spatial layouts in <see cref="LayoutMorph"/>.</summary>
public sealed record MorphCardItem(
    string Id,
    string Title,
    string Category,
    string Metric,
    string Detail,
    int PaletteIndex,
    double AspectRatio = 1.15,
    string VisualKind = "cover",
    string ActionText = "Inspect");

/// <summary>
/// Multi-layout 3D spatial gallery matching official <c>uiarc.dev/components/blocks/layout-morph</c>:
/// 24 cards flying on staggered 3D perspective springs (<c>MorphProgress k=100, c=20</c>, distance stagger 330ms,
/// flight arc lift <c>0.1·D</c> + lateral tilt <c>6.2e-5 rad/px</c>) across Grid, Masonry, List, Fan (Stack),
/// Carousel, and 3D Helix layouts using GPU perspective layers (<see cref="DrawingContext.PushPerspectiveLayer"/>),
/// drag-to-spin Carousel &amp; Helix with velocity-projected snap (<c>MorphSnap k=110, c=19.5</c>), hover lift/pull
/// (<c>MorphLift k=500, c=49</c>), and smooth open-to-detail card morphing (<c>MorphOpen k=130, c=26</c>).
/// </summary>
public sealed partial class LayoutMorph : Component
{
    private static readonly SegmentedOption[] s_modeOptions =
    [
        new("grid", "Grid"),
        new("masonry", "Masonry"),
        new("list", "List"),
        new("stack", "Stack"),
        new("carousel", "Carousel"),
        new("helix", "Helix"),
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _mode = new("grid");
    private readonly State<int> _openIndex = new(-1);
    private State<int> _activeIndex = new(2);
    private readonly State<string> _actionMessage = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();

    // Per-card spring animation state
    private IReadOnlyList<MorphCardItem> _items = DefaultItems;
    private LayoutMorphPose[] _fromPoses = [];
    private LayoutMorphPose[] _targetPoses = [];
    private LayoutMorphPose?[] _homePoses = [];
    private LayoutMorphPose[] _currentPoses = [];
    private ShowpieceSpringChannel[] _progress = [];
    private ShowpieceSpringChannel[] _lift = [];
    private double[] _delays = [];
    private double[] _travel = [];
    private double[] _travelDx = [];
    private ShowpieceMatrix3x3[] _screenMatrices = [];
    private int[] _drawOrder = [];
    private double[] _drawDepths = [];
    private double[] _aspectsScratch = [];
    private ShowpiecePoint[] _startsScratch = [];
    private LayoutMorphPose[] _arrangedScratch = [];

    // Retained per-card local DisplayList cache (eliminates re-shaping/re-recording during spin/hover/flat draws!)
    private struct CardCacheEntry
    {
        public DisplayList? List;
        public int Wq, Hq, RadQ, Mwq, Mhq;
        public LayoutMorphCaption Caption;
        public bool Hovered, IsOpen;
        public Color Surface, Border;
    }
    private CardCacheEntry[] _cardCaches = [];
    private string? _cachedUpperCatSrc;
    private string _cachedUpperCat = "";

    private LayoutMorphCamera _fromCamera;
    private LayoutMorphCamera _targetCamera;
    private LayoutMorphCamera _currentCamera;
    private ShowpieceSpringChannel _cameraProgress = new(1, 1e-4, 1e-3);
    private ShowpieceSpringChannel _front = new(2, 1e-4, 1e-3);
    private ShowpieceSpringChannel _recede = new(0, 0.2, 1.0);
    private ShowpieceSpringChannel _openDim = new(1, 0.005, 0.02);

    private bool _initialized;
    private double _scrollY;
    private double _scrollRange;
    private int _hovered = -1;
    private int _opened = -1;
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPos;
    private double _rawFront;
    private double _dragVelPx;
    private DateTime _lastMoveUtc;
    private Rect _stageBounds = new(0, 0, 820, 560);

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "One shelf, six ways to look";
    public string Subtitle { get; set; } = "The Harbor Lane spring edit: 14 desk pieces from 10 designers. Choose a view and every card glides to its new spot.";
    public IReadOnlyList<MorphCardItem> Items { get; set; } = DefaultItems;
    public string InitialMode { get; set; } = "grid";
    public bool Framed { get; set; } = true;
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<LayoutMorph>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveMode => _mode.Peek();
    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    private static LayoutMorphMode ParseMode(string? mode) => (mode ?? "grid").ToLowerInvariant() switch
    {
        "masonry" => LayoutMorphMode.Masonry,
        "list" => LayoutMorphMode.List,
        "fan" or "stack" => LayoutMorphMode.Stack,
        "carousel" => LayoutMorphMode.Carousel,
        "helix" => LayoutMorphMode.Helix,
        _ => LayoutMorphMode.Grid,
    };

    private static string ModeKey(LayoutMorphMode m) => m switch
    {
        LayoutMorphMode.Masonry => "masonry",
        LayoutMorphMode.List => "list",
        LayoutMorphMode.Stack => "stack",
        LayoutMorphMode.Carousel => "carousel",
        LayoutMorphMode.Helix => "helix",
        _ => "grid",
    };

    /// <summary>Morphs all cards on staggered 3D springs to the target layout mode.</summary>
    public void SetMode(string mode)
    {
        var next = ParseMode(mode);
        string key = ModeKey(next);
        EnsureInitialized();
        if (_opened >= 0) CloseCard();
        if (string.Equals(_mode.Peek(), key, StringComparison.Ordinal)) return;

        _mode.Value = key;
        _scrollY = 0;
        int defFront = LayoutMorphEngine.DefaultFront(next, _items.Count);
        _front.Jump(defFront);
        _activeIndex.Value = defFront;

        BeginLayoutTransition(next, animate: Animates);
    }

    /// <summary>Selects a card by ID and optionally morphs it open into its detail sheet.</summary>
    public void SelectCardById(string id, bool openDetail = false)
    {
        EnsureInitialized();
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                _activeIndex.Value = i;
                var m = ParseMode(_mode.Peek());
                if (m is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
                {
                    if (Animates) _front.SpringTo(i, ShowpieceSprings.MorphSnap);
                    else _front.Jump(i);
                }
                if (openDetail) OpenCard(i);
                else StartOrInvalidate();
                return;
            }
        }
    }

    private void OpenCard(int index)
    {
        EnsureInitialized();
        if ((uint)index >= (uint)_items.Count) return;
        if (_opened == index) { CloseCard(); return; }

        _opened = index;
        _openIndex.Value = index;
        _activeIndex.Value = index;

        var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
        bool hero = _items[index].VisualKind is "lamp" or "chair" or "pourover" or "desk" or "print";
        var baked = LayoutMorphEngine.Bake(_currentPoses[index], _currentCamera, _scrollY, _recede.Value);
        var openPose = LayoutMorphEngine.OpenPose(metrics, hero, out _);

        _fromPoses[index] = baked;
        _targetPoses[index] = openPose;
        _homePoses[index] = null;
        _delays[index] = 0;
        _travel[index] = 0;
        _travelDx[index] = 0;

        if (Animates)
        {
            _progress[index].Jump(0);
            _progress[index].SpringTo(1, ShowpieceSprings.MorphOpen);
            _recede.SpringTo(LayoutMorphEngine.OpenRecede, ShowpieceSprings.MorphOpen);
            _openDim.SpringTo(LayoutMorphEngine.OpenDimOpacity, ShowpieceSprings.MorphCaptionOut);
            EnsureAnimationLoop();
        }
        else
        {
            _progress[index].Jump(1);
            _currentPoses[index] = openPose;
            _recede.Jump(LayoutMorphEngine.OpenRecede);
            _openDim.Jump(LayoutMorphEngine.OpenDimOpacity);
            InvalidateSurface();
        }
    }

    private void CloseCard()
    {
        if (_opened < 0 || _opened >= _items.Count) return;
        int idx = _opened;
        _opened = -1;
        _openIndex.Value = -1;

        var mode = ParseMode(_mode.Peek());
        var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
        int n = _items.Count;
        var aspects = _aspectsScratch;
        for (int i = 0; i < n; i++) aspects[i] = _items[i].AspectRatio;
        LayoutMorphEngine.Arrange(mode, metrics, aspects.AsSpan(0, n), _front.Value, _arrangedScratch.AsSpan(0, n), out _, out _);

        _fromPoses[idx] = _currentPoses[idx];
        _targetPoses[idx] = LayoutMorphEngine.Bake(_arrangedScratch[idx], _currentCamera, _scrollY, 0);
        _homePoses[idx] = Animates ? _arrangedScratch[idx] : null;
        _delays[idx] = 0;
        _travel[idx] = 0;
        _travelDx[idx] = 0;

        if (Animates)
        {
            _progress[idx].Jump(0);
            _progress[idx].SpringTo(1, ShowpieceSprings.MorphOpen);
            _recede.SpringTo(0, ShowpieceSprings.MorphOpen);
            _openDim.SpringTo(1, ShowpieceSprings.MorphCaptionIn);
            EnsureAnimationLoop();
        }
        else
        {
            _progress[idx].Jump(1);
            _targetPoses[idx] = _arrangedScratch[idx];
            _currentPoses[idx] = _arrangedScratch[idx];
            _recede.Jump(0);
            _openDim.Jump(1);
            InvalidateSurface();
        }
    }

    protected override void OnMount()
    {
        base.OnMount();
        var init = ParseMode(InitialMode);
        _mode.Value = ModeKey(init);
        EnsureInitialized();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void EnsureInitialized(bool building = false)
    {
        var src = Items is { Count: > 0 } ? Items : DefaultItems;
        if (_initialized && ReferenceEquals(_items, src)) return;

        _items = src;
        int n = src.Count;
        _fromPoses = new LayoutMorphPose[n];
        _targetPoses = new LayoutMorphPose[n];
        _homePoses = new LayoutMorphPose?[n];
        _currentPoses = new LayoutMorphPose[n];
        _progress = new ShowpieceSpringChannel[n];
        _lift = new ShowpieceSpringChannel[n];
        _delays = new double[n];
        _travel = new double[n];
        _travelDx = new double[n];
        _screenMatrices = new ShowpieceMatrix3x3[n];
        _drawOrder = new int[n];
        _drawDepths = new double[n];
        _aspectsScratch = new double[n];
        _startsScratch = new ShowpiecePoint[n];
        _arrangedScratch = new LayoutMorphPose[n];
        _cardCaches = new CardCacheEntry[n];

        for (int i = 0; i < n; i++)
        {
            _progress[i] = new ShowpieceSpringChannel(1, 1e-4, 1e-3);
            _lift[i] = new ShowpieceSpringChannel(0, 1e-3, 1e-2);
            _drawOrder[i] = i;
        }

        var mode = ParseMode(_mode.Peek());
        int defFront = LayoutMorphEngine.DefaultFront(mode, n);
        _front.Jump(defFront);
        if (building) _activeIndex = new(defFront);
        else _activeIndex.Value = defFront;

        ArrangeImmediate(mode);
        _initialized = true;
    }

    private void ArrangeImmediate(LayoutMorphMode mode)
    {
        int n = _items.Count;
        var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
        for (int i = 0; i < n; i++) _aspectsScratch[i] = _items[i].AspectRatio;

        LayoutMorphEngine.Arrange(mode, metrics, _aspectsScratch.AsSpan(0, n), _front.Value, _targetPoses, out _targetCamera, out _scrollRange);
        _currentCamera = _targetCamera;
        _fromCamera = _targetCamera;
        _cameraProgress.Jump(1);
        for (int i = 0; i < n; i++)
        {
            _fromPoses[i] = _targetPoses[i];
            _currentPoses[i] = _targetPoses[i];
            _progress[i].Jump(1);
            _delays[i] = 0;
        }
    }

    private void BeginLayoutTransition(LayoutMorphMode mode, bool animate)
    {
        int n = _items.Count;
        var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
        for (int i = 0; i < n; i++)
        {
            _aspectsScratch[i] = _items[i].AspectRatio;
            _fromPoses[i] = _currentPoses[i];
            _startsScratch[i] = _currentPoses[i].Center;
        }
        _fromCamera = _currentCamera;
        Array.Clear(_homePoses);

        LayoutMorphEngine.Arrange(mode, metrics, _aspectsScratch.AsSpan(0, n), _front.Value, _targetPoses, out _targetCamera, out _scrollRange);

        if (!animate)
        {
            _currentCamera = _targetCamera;
            _cameraProgress.Jump(1);
            for (int i = 0; i < n; i++)
            {
                _currentPoses[i] = _targetPoses[i];
                _progress[i].Jump(1);
                _delays[i] = 0;
            }
            InvalidateSurface();
            return;
        }

        // Distance stagger from top-left / origin
        LayoutMorphEngine.StaggerDelays(_startsScratch.AsSpan(0, n), new ShowpiecePoint(-metrics.Width * 0.4, -metrics.Height * 0.4), LayoutMorphEngine.DefaultStaggerSeconds, _delays);

        _cameraProgress.Jump(0);
        _cameraProgress.SpringTo(1, ShowpieceSprings.MorphProgress);

        for (int i = 0; i < n; i++)
        {
            double dx = _targetPoses[i].X - _fromPoses[i].X;
            double dy = _targetPoses[i].Y - _fromPoses[i].Y;
            _travelDx[i] = dx;
            _travel[i] = ShowpieceHelpers.Hypot(dx, dy);
            _progress[i].Jump(0);
            if (_delays[i] <= 0) _progress[i].SpringTo(1, ShowpieceSprings.MorphProgress);
        }
        EnsureAnimationLoop();
    }

    private void StartOrInvalidate()
    {
        if (Animates) EnsureAnimationLoop();
        else InvalidateSurface();
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { InvalidateSurface(); return; }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        const double dt = 1.0 / 60.0;
        bool moving = false;
        var mode = ParseMode(_mode.Peek());
        int n = _items.Count;

        // Carousel / Helix front spin spring
        if (_front.Step(dt))
        {
            moving = true;
            if (mode is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
            {
                UpdateRingPoses(mode, _front.Value);
            }
        }

        if (_cameraProgress.Step(dt))
        {
            moving = true;
            _currentCamera = LayoutMorphCamera.Lerp(_fromCamera, _targetCamera, _cameraProgress.Value);
        }

        moving |= _recede.Step(dt);
        moving |= _openDim.Step(dt);

        for (int i = 0; i < n; i++)
        {
            double step = dt;
            if (_delays[i] > 0)
            {
                _delays[i] -= dt;
                if (_delays[i] > 0) { moving = true; continue; }
                step = -_delays[i];
                _delays[i] = 0;
                _progress[i].SpringTo(1, ShowpieceSprings.MorphProgress);
            }

            if (_progress[i].Step(step))
            {
                moving = true;
                _currentPoses[i] = LayoutMorphPose.Lerp(_fromPoses[i], _targetPoses[i], _progress[i].Value);
            }
            else if (_progress[i].Value >= 1.0 && _opened != i && _homePoses[i] is { } home)
            {
                // The return flight ends on a camera-baked pose; resting on it would apply the camera twice.
                _targetPoses[i] = home;
                _currentPoses[i] = home;
                _homePoses[i] = null;
            }
            else if (_progress[i].Value >= 1.0 && _opened != i && !_currentPoses[i].UsesCamera)
            {
                // Card finished returning from open detail back to world
                _currentPoses[i] = _targetPoses[i];
                _currentPoses[i].UsesCamera = true;
            }

            moving |= _lift[i].Step(dt);
        }

        InvalidateSurface();
        if (moving) EnsureAnimationLoop();
    }

    private void UpdateRingPoses(LayoutMorphMode mode, double front)
    {
        int n = _items.Count;
        var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
        for (int i = 0; i < n; i++) _aspectsScratch[i] = _items[i].AspectRatio;

        LayoutMorphEngine.Arrange(mode, metrics, _aspectsScratch.AsSpan(0, n), front, _targetPoses, out _targetCamera, out _scrollRange);
        Array.Clear(_homePoses);
        _currentCamera = _targetCamera;
        for (int i = 0; i < n; i++)
        {
            if (i == _opened) continue;
            if (!_progress[i].IsMoving && _delays[i] <= 0)
                _currentPoses[i] = _targetPoses[i];
        }
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- 3D Perspective Rendering ----

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureInitialized();
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (Math.Abs(bounds.Width - _stageBounds.Width) > 2f || Math.Abs(bounds.Height - _stageBounds.Height) > 2f)
        {
            _stageBounds = bounds;
            if (_opened < 0) ArrangeImmediate(ParseMode(_mode.Peek()));
        }

        var tokens = ArcThemeManager.PeekTokens();
        var te = ctx.TextEngine;
        var stageSize = new ShowpieceSize(bounds.Width, bounds.Height);
        var metrics = new LayoutMorphMetrics(bounds.Width, bounds.Height);
        int n = _items.Count;

        dc.FillRect(bounds, tokens.Surface);

        // Compute 3D plane transforms & sort back-to-front by world Z
        for (int i = 0; i < n; i++)
        {
            double vel = _progress[i].Velocity;
            double fLift = LayoutMorphEngine.FlightLift(_travel[i], vel);
            double fTilt = LayoutMorphEngine.FlightTilt(_travelDx[i], vel);
            var plane = LayoutMorphEngine.CardTransform(_currentPoses[i], _lift[i].Value, fLift, fTilt, _currentCamera, _scrollY, _recede.Value);
            _screenMatrices[i] = LayoutMorphEngine.ScreenMatrix(plane, metrics.Perspective, stageSize);

            var center3 = plane.Transform(_currentPoses[i].Width * 0.5, _currentPoses[i].Height * 0.5, 0);
            _drawOrder[i] = i;
            // Opened card always draws last (on top); hovered stack card gets slight boost
            _drawDepths[i] = i == _opened ? 1e9 : center3.Z + (i == _hovered ? 40.0 : 0.0) + i * 1e-5;
        }
        Array.Sort(_drawDepths, _drawOrder);

        // Draw cards in painter's order:
        // 1) CPU frustum cull offscreen cards
        // 2) Pure 2D affine cards (Grid/Masonry/List/settled Stack) bypass PushPerspectiveLayer completely!
        // 3) True 3D perspective cards pass TIGHT LayerOptions.Bounds (20-50x smaller offscreen textures!)
        // 4) Retained per-card DisplayList cache eliminates re-recording during spin/hover/flat frames!
        for (int k = 0; k < n; k++)
        {
            int i = _drawOrder[k];
            ref readonly var pose = ref _currentPoses[i];
            double opacity = pose.Opacity * (i == _opened ? 1.0 : _openDim.Value);
            if (opacity <= 0.015) continue;

            ref readonly var sm = ref _screenMatrices[i];
            float w = (float)pose.Width;
            float h = (float)pose.Height;
            if (!TryGetCardScreenMetrics(in sm, w, h, bounds, out float projScale)) continue;

            bool hovered = i == _hovered;
            bool isOpen = i == _opened;
            float fOpacity = (float)Math.Clamp(opacity, 0, 1);
            var localBounds = new Rect(-2f, -2f, w + 4f, h + (isOpen ? 14f : 7f));
            bool sizeSettled = !_progress[i].IsMoving && _delays[i] <= 0;
            DisplayList? cardList = sizeSettled
                ? GetOrBuildCardDisplayList(i, te, _items[i], in pose, hovered, isOpen, in metrics, tokens)
                : null;

            if (TryToAffine2D(in sm, w, h, out var mat2d))
            {
                // Zero-offscreen 2D affine fast path (Grid, Masonry, List, settled Stack!)
                dc.Save();
                dc.Transform(in mat2d);
                if (fOpacity < 0.995f)
                {
                    dc.PushLayer(new LayerOptions(fOpacity, bounds: localBounds));
                    if (cardList is not null) dc.DrawDisplayList(cardList);
                    else DrawCardLocal(dc, te, _items[i], in pose, hovered, isOpen, in metrics, tokens);
                    dc.PopLayer();
                }
                else
                {
                    if (cardList is not null) dc.DrawDisplayList(cardList);
                    else DrawCardLocal(dc, te, _items[i], in pose, hovered, isOpen, in metrics, tokens);
                }
                dc.Restore();
            }
            else
            {
                // True 3D perspective layer with tight card-sized bounds + adaptive offscreen pixel density:
                // when projected screen scale < 1 on HiDPI, pre-scale outer CTM so AwAUI allocates the
                // offscreen RT at native 1:1 projected density instead of oversampled full DPI (2-3.5x fewer pixels!).
                var m4 = sm.ToPerspectiveMatrix4x4();
                float ctxScale = ctx.Scale;
                if (ctxScale > 1.05f && projScale < 0.875f)
                {
                    // Quantize to 1/4 steps (0.50, 0.75) so PushPerspectiveLayer's exactSize RT pool hits 100% across frames!
                    float densityScale = Math.Clamp(MathF.Ceiling(projScale * 4f) * 0.25f, 1f / ctxScale, 1f);
                    if (densityScale < 0.99f)
                    {
                        var adjusted = ScalePerspectiveOutput(in m4, 1f / densityScale);
                        dc.Save();
                        dc.Transform(System.Numerics.Matrix3x2.CreateScale(densityScale));
                        dc.PushPerspectiveLayer(adjusted, new LayerOptions(fOpacity, bounds: localBounds), backfaceHidden: false);
                        if (cardList is not null) dc.DrawDisplayList(cardList);
                        else DrawCardLocal(dc, te, _items[i], in pose, hovered, isOpen, in metrics, tokens);
                        dc.PopLayer();
                        dc.Restore();
                        continue;
                    }
                }
                dc.PushPerspectiveLayer(m4, new LayerOptions(fOpacity, bounds: localBounds), backfaceHidden: false);
                if (cardList is not null) dc.DrawDisplayList(cardList);
                else DrawCardLocal(dc, te, _items[i], in pose, hovered, isOpen, in metrics, tokens);
                dc.PopLayer();
            }
        }
    }

    private static bool TryToAffine2D(in ShowpieceMatrix3x3 m, float w, float h, out System.Numerics.Matrix3x2 affine)
    {
        double absW = Math.Abs(m.M33);
        if (absW > 1e-6 && (Math.Abs(m.M13) * w + Math.Abs(m.M23) * h) < 1e-4 * absW)
        {
            double invW = 1.0 / m.M33;
            affine = new System.Numerics.Matrix3x2(
                (float)(m.M11 * invW), (float)(m.M12 * invW),
                (float)(m.M21 * invW), (float)(m.M22 * invW),
                (float)(m.M31 * invW), (float)(m.M32 * invW));
            return true;
        }
        affine = default;
        return false;
    }

    private static System.Numerics.Matrix4x4 ScalePerspectiveOutput(in System.Numerics.Matrix4x4 m, float invScale)
    {
        var r = m;
        r.M11 *= invScale; r.M21 *= invScale; r.M31 *= invScale; r.M41 *= invScale;
        r.M12 *= invScale; r.M22 *= invScale; r.M32 *= invScale; r.M42 *= invScale;
        return r;
    }

    private static bool TryGetCardScreenMetrics(in ShowpieceMatrix3x3 m, float w, float h, Rect bounds, out float projScale)
    {
        var p0 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(0, 0));
        var p1 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(w, 0));
        var p2 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(w, h));
        var p3 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(0, h));
        double minX = Math.Min(Math.Min(p0.X, p1.X), Math.Min(p2.X, p3.X));
        double maxX = Math.Max(Math.Max(p0.X, p1.X), Math.Max(p2.X, p3.X));
        double minY = Math.Min(Math.Min(p0.Y, p1.Y), Math.Min(p2.Y, p3.Y));
        double maxY = Math.Max(Math.Max(p0.Y, p1.Y), Math.Max(p2.Y, p3.Y));
        if (maxX < bounds.Left - 12 || minX > bounds.Right + 12 || maxY < bounds.Top - 12 || minY > bounds.Bottom + 12)
        {
            projScale = 0f;
            return false;
        }
        float top = EdgeLen(p1, p0);
        float bot = EdgeLen(p2, p3);
        float left = EdgeLen(p3, p0);
        float right = EdgeLen(p2, p1);
        projScale = MathF.Max(MathF.Max(top, bot) / MathF.Max(1f, w), MathF.Max(left, right) / MathF.Max(1f, h));
        return true;

        static float EdgeLen(in ShowpiecePoint a, in ShowpiecePoint b)
        {
            float dx = (float)(a.X - b.X), dy = (float)(a.Y - b.Y);
            return MathF.Sqrt(dx * dx + dy * dy);
        }
    }

    private DisplayList GetOrBuildCardDisplayList(
        int index, TextEngine? te, MorphCardItem item, in LayoutMorphPose pose,
        bool hovered, bool isOpen, in LayoutMorphMetrics metrics, ArcDesignTokens tokens)
    {
        int wq = (int)Math.Round(pose.Width * 4.0);
        int hq = (int)Math.Round(pose.Height * 4.0);
        int rq = (int)Math.Round(pose.Radius * 4.0);
        int mwq = (int)Math.Round(pose.MediaWidth * 4.0);
        int mhq = (int)Math.Round(pose.MediaHeight * 4.0);

        ref var entry = ref _cardCaches[index];
        if (entry.List is not null
            && entry.Wq == wq && entry.Hq == hq && entry.RadQ == rq
            && entry.Mwq == mwq && entry.Mhq == mhq
            && entry.Caption == pose.Caption
            && entry.Hovered == hovered && entry.IsOpen == isOpen
            && entry.Surface == tokens.SurfaceRaised && entry.Border == tokens.Border)
        {
            return entry.List;
        }

        var cardDc = _text.BeginRetained(1024);
        DrawCardLocal(cardDc, te, item, in pose, hovered, isOpen, in metrics, tokens);
        var built = _text.EndRetained();
        entry = new CardCacheEntry
        {
            List = built,
            Wq = wq, Hq = hq, RadQ = rq, Mwq = mwq, Mhq = mhq,
            Caption = pose.Caption,
            Hovered = hovered, IsOpen = isOpen,
            Surface = tokens.SurfaceRaised, Border = tokens.Border,
        };
        return built;
    }

    private void DrawCardLocal(
        DrawingContext dc, TextEngine? te, MorphCardItem item, in LayoutMorphPose pose,
        bool hovered, bool isOpen, in LayoutMorphMetrics metrics, ArcDesignTokens tokens)
    {
        float w = (float)pose.Width;
        float h = (float)pose.Height;
        float rad = (float)pose.Radius;
        var cardRect = new Rect(0, 0, w, h);

        // Soft drop shadow
        dc.FillRoundRect(new RoundRect(new Rect(0, isOpen ? 10f : 3f, w, h), rad),
            Color.FromRgba(0, 0, 0, (byte)(isOpen ? 36 : hovered ? 26 : 14)));

        // Card shell
        dc.FillRoundRect(new RoundRect(cardRect, rad), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(cardRect, rad),
            hovered || isOpen ? tokens.BorderStrong : tokens.Border, ShowpieceCanvasText.Stroke1);

        // Media artwork box
        var mediaRect = new Rect((float)pose.MediaX, (float)pose.MediaY, (float)pose.MediaWidth, (float)pose.MediaHeight);
        if (mediaRect.Width > 2f && mediaRect.Height > 2f)
        {
            DrawArtwork(dc, te, item, mediaRect, (float)pose.MediaRadius, tokens);
        }

        // Caption layers depending on layout
        if (pose.Caption == LayoutMorphCaption.Compact && te is not null)
        {
            float cy = mediaRect.Bottom + 6f;
            _text.Draw(dc, te, item.Title, new Point(8f, cy), tokens.Foreground, 11.5f, FontWeight.Medium, false, w - 16f);
            _text.Draw(dc, te, item.Metric, new Point(8f, cy + 15f), tokens.TextMuted, 10.5f, FontWeight.Normal, true, w - 16f);
        }
        else if (pose.Caption == LayoutMorphCaption.Row && te is not null)
        {
            float tx = mediaRect.Right + 10f;
            float maxW = MathF.Max(40f, w - tx - 68f);
            _text.Draw(dc, te, item.Title, new Point(tx, 11f), tokens.Foreground, 13f, FontWeight.Medium, false, maxW);
            _text.Draw(dc, te, item.Category, new Point(tx, 29f), tokens.TextMuted, 11.5f, FontWeight.Normal, false, maxW);
            _text.Draw(dc, te, item.Metric, new Point(w - 12f, 19f), tokens.TextSecondary, 12.5f, FontWeight.Medium, true, float.PositiveInfinity, 1f, 0f);
        }
        else if (pose.Caption == LayoutMorphCaption.Detail && te is not null)
        {
            float cy = mediaRect.Bottom + 12f;
            _text.Draw(dc, te, item.Title, new Point(14f, cy), tokens.Foreground, 14f, FontWeight.Medium, false, w - 92f);
            _text.Draw(dc, te, item.Metric, new Point(w - 14f, cy + 1f), tokens.Foreground, 13.5f, FontWeight.Medium, true, float.PositiveInfinity, 1f, 0f);
            _text.Draw(dc, te, item.Category, new Point(14f, cy + 22f), tokens.TextMuted, 12f, FontWeight.Normal, false, w - 28f);
        }
        else if (pose.Caption == LayoutMorphCaption.Sheet && te is not null)
        {
            bool hero = item.VisualKind is "lamp" or "chair" or "pourover" or "desk" or "print";
            LayoutMorphEngine.OpenPose(metrics, hero, out var sheet);
            float sx = (float)sheet.Left;
            float sy = (float)sheet.Top;
            float sw = MathF.Max(80f, w - sx - (float)sheet.Right);

            if (!ReferenceEquals(_cachedUpperCatSrc, item.Category))
            {
                _cachedUpperCatSrc = item.Category;
                _cachedUpperCat = item.Category.ToUpperInvariant();
            }
            _text.Draw(dc, te, _cachedUpperCat, new Point(sx, sy), tokens.TextMuted, 10.5f, FontWeight.Medium);
            _text.Draw(dc, te, item.Title, new Point(sx, sy + 18f), tokens.Foreground, 20f, FontWeight.SemiBold, false, sw);
            _text.Draw(dc, te, item.Metric, new Point(sx, sy + 48f), tokens.Accent, 16f, FontWeight.Medium, true);

            // Description lines (cached per open item & width)
            float dy = sy + 80f;
            foreach (string line in GetWrappedDetail(item.Detail, Math.Max(22, (int)(sw / 7.2f))))
            {
                _text.Draw(dc, te, line, new Point(sx, dy), tokens.TextSecondary, 13f, FontWeight.Normal, false, sw);
                dy += 19f;
            }

            // Action pill + Close hint at bottom
            var actRect = new Rect(sx, h - 54f, 116f, 34f);
            dc.FillRoundRect(new RoundRect(actRect, 10f), tokens.Foreground);
            _text.Draw(dc, te, item.ActionText, new Point(actRect.Left + actRect.Width * 0.5f, actRect.Top + 17f),
                tokens.Background, 12.5f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);

            var closeRect = new Rect(w - 40f, 14f, 26f, 26f);
            dc.FillRoundRect(new RoundRect(closeRect, 13f), tokens.SurfaceMuted);
            _text.Draw(dc, te, "✕", new Point(closeRect.Left + 13f, closeRect.Top + 13f), tokens.TextSecondary, 11f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);
        }
    }

    private void DrawArtwork(DrawingContext dc, TextEngine? te, MorphCardItem item, Rect r, float rad, ArcDesignTokens tokens)
    {
        (Color Top, Color Bottom, Color Shape) pal = (item.PaletteIndex % 6) switch
        {
            0 => (Color.FromRgb(233, 224, 212), Color.FromRgb(198, 184, 166), Color.FromRgb(84, 72, 60)),
            1 => (Color.FromRgb(212, 224, 236), Color.FromRgb(166, 188, 210), Color.FromRgb(56, 76, 98)),
            2 => (Color.FromRgb(210, 228, 218), Color.FromRgb(164, 194, 178), Color.FromRgb(52, 82, 68)),
            3 => (Color.FromRgb(234, 216, 206), Color.FromRgb(198, 166, 152), Color.FromRgb(94, 62, 52)),
            4 => (Color.FromRgb(224, 216, 236), Color.FromRgb(182, 170, 204), Color.FromRgb(74, 64, 96)),
            _ => (Color.FromRgb(228, 224, 206), Color.FromRgb(192, 186, 154), Color.FromRgb(82, 78, 56)),
        };

        float cx = r.Left + r.Width * 0.5f;
        float cy = r.Top + r.Height * 0.5f;
        float s = MathF.Min(r.Width, r.Height);
        var lower = new Rect(r.Left, r.Top + r.Height * 0.55f, r.Width, r.Height * 0.45f);
        bool isPortrait = item.VisualKind == "portrait";
        bool isObject = !isPortrait && item.VisualKind is "lamp" or "chair" or "pourover" or "desk" or "print";

        if (!isPortrait && !isObject)
        {
            // Fast clip-free cover card: decorative orb & text are strictly inside r, so skip ClipRoundRect
            // mask/stencil allocation completely while keeping exact rounded corners!
            var botRad = new Size(rad, rad);
            dc.FillRoundRect(new RoundRect(r, rad), pal.Top);
            dc.FillRoundRect(new RoundRect(lower, default, default, botRad, botRad), ArcColor.WithOpacity(pal.Bottom, 0.72));
            dc.FillCircle(new Point(r.Right - s * 0.22f, r.Top + s * 0.24f), s * 0.16f, ArcColor.WithOpacity(pal.Shape, 0.14));
            if (te is not null && r.Width >= 60f)
            {
                float pad = MathF.Max(7f, s * 0.11f);
                float tsz = Math.Clamp(s * 0.125f, 10f, 18f);
                _text.Draw(dc, te, item.Title, new Point(r.Left + pad, r.Top + pad), pal.Shape, tsz, FontWeight.SemiBold, false, r.Width - pad * 2f);
                _text.Draw(dc, te, item.Metric, new Point(r.Left + pad, r.Bottom - pad - tsz * 0.9f), ArcColor.WithOpacity(pal.Shape, 0.78), tsz * 0.88f, FontWeight.Medium, true);
            }
            return;
        }

        // Ground fill (portrait/object silhouettes overlap media edge -> clip cleanly via ClipRoundRect)
        dc.Save();
        dc.ClipRoundRect(new RoundRect(r, rad));
        dc.FillRect(r, pal.Top);
        dc.FillRect(lower, ArcColor.WithOpacity(pal.Bottom, 0.72));

        if (isPortrait)
        {
            // Abstract designer portrait (matches LayoutMorphDemoData.DrawPortrait)
            dc.FillCircle(new Point(cx, r.Top + r.Height * 0.88f), s * 0.36f, ArcColor.WithOpacity(pal.Shape, 0.78));
            dc.FillCircle(new Point(cx, r.Top + r.Height * 0.40f), s * 0.17f, Color.FromRgb(198, 188, 176));
            dc.FillCircle(new Point(cx, r.Top + r.Height * 0.35f), s * 0.175f, ArcColor.WithOpacity(pal.Shape, 0.90));
            dc.FillCircle(new Point(cx, r.Top + r.Height * 0.42f), s * 0.155f, Color.FromRgb(210, 200, 188));
        }
        else
        {
            // Soft sunlit orb + dark table band + clean object silhouette
            dc.FillCircle(new Point(r.Left + r.Width * 0.35f, r.Top + r.Height * 0.28f), s * 0.34f, Color.FromRgba(255, 250, 238, 110));
            dc.FillRect(new Rect(r.Left, r.Top + r.Height * 0.72f, r.Width, r.Height * 0.28f), ArcColor.WithOpacity(pal.Shape, 0.85));
            if (item.VisualKind == "lamp")
            {
                dc.FillRect(new Rect(cx - s * 0.02f, r.Top + r.Height * 0.26f, s * 0.04f, r.Height * 0.46f), pal.Shape);
                dc.FillRoundRect(new RoundRect(new Rect(cx - s * 0.20f, r.Top + r.Height * 0.20f, s * 0.40f, s * 0.14f), s * 0.07f), pal.Shape);
            }
            else if (item.VisualKind == "print")
            {
                var frame = new Rect(r.Left + r.Width * 0.18f, r.Top + r.Height * 0.14f, r.Width * 0.64f, r.Height * 0.52f);
                dc.FillRoundRect(new RoundRect(frame, 4f), Color.FromRgb(248, 246, 242));
                dc.FillCircle(new Point(frame.Left + frame.Width * 0.5f, frame.Top + frame.Height * 0.44f), s * 0.11f, Color.FromRgb(244, 212, 166));
            }
            else
            {
                dc.FillRoundRect(new RoundRect(new Rect(cx - s * 0.24f, r.Top + r.Height * 0.44f, s * 0.48f, r.Height * 0.28f), 6f), pal.Shape);
            }
        }
        dc.Restore();
    }

    private string? _wrapCacheText;
    private int _wrapCacheCols;
    private List<string> _wrapCacheLines = [];

    private List<string> GetWrappedDetail(string text, int maxChars)
    {
        if (string.Equals(_wrapCacheText, text, StringComparison.Ordinal) && _wrapCacheCols == maxChars)
            return _wrapCacheLines;
        _wrapCacheText = text;
        _wrapCacheCols = maxChars;
        _wrapCacheLines = WrapText(text, maxChars);
        return _wrapCacheLines;
    }

    private static List<string> WrapText(string text, int maxChars)
    {
        var lines = new List<string>();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string cur = "";
        foreach (var w in words)
        {
            if (cur.Length + w.Length + 1 > maxChars && cur.Length > 0)
            {
                lines.Add(cur);
                cur = w;
            }
            else cur = cur.Length == 0 ? w : $"{cur} {w}";
        }
        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }

    // ---- Input & Hit-testing via projective unprojection ----

    private int HitTestCard(Point local)
    {
        var sp = ShowpiecePoint.FromPoint(local);
        for (int k = _drawOrder.Length - 1; k >= 0; k--)
        {
            int i = _drawOrder[k];
            ref readonly var pose = ref _currentPoses[i];
            if (pose.Opacity <= 0.05) continue;
            if (ShowpieceProjection.TryUnproject(_screenMatrices[i], sp, out var planePt))
            {
                if (planePt.X >= 0 && planePt.X <= pose.Width && planePt.Y >= 0 && planePt.Y <= pose.Height)
                    return i;
            }
        }
        return -1;
    }

    private Point ToLocal(Point clientPos)
    {
        var el = _surfaceRef.Current;
        if (el is null) return clientPos;
        var r = el.GetBoundingClientRect();
        return new Point(clientPos.X - r.Left, clientPos.Y - r.Top);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _dragging = true;
        _dragMoved = false;
        _downPos = e.Position;
        _lastPos = e.Position;
        _rawFront = _front.Value;
        _dragVelPx = 0;
        _lastMoveUtc = DateTime.UtcNow;
        _surfaceRef.Current?.Focus();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var local = ToLocal(e.Position);
        var mode = ParseMode(_mode.Peek());

        if (_dragging && _opened < 0 && mode is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
        {
            double dx = e.Position.X - _lastPos.X;
            double dy = e.Position.Y - _lastPos.Y;
            if (!_dragMoved && ShowpieceHelpers.Hypot(e.Position.X - _downPos.X, e.Position.Y - _downPos.Y) > 5.0)
                _dragMoved = true;

            var now = DateTime.UtcNow;
            double dt = Math.Max(0.004, (now - _lastMoveUtc).TotalSeconds);
            _lastMoveUtc = now;
            _lastPos = e.Position;

            if (_dragMoved)
            {
                double deltaPx = mode == LayoutMorphMode.Helix ? (dx - dy * 0.4) : dx;
                _dragVelPx = _dragVelPx * 0.4 + (deltaPx / dt) * 0.6;
                var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
                double arc = Math.Max(1.0, LayoutMorphEngine.ArcPerCard(mode, metrics));
                _rawFront -= deltaPx / arc;
                double stretched = LayoutMorphEngine.StretchFront(_rawFront, _items.Count, arc, metrics.InnerHeight);
                _front.Jump(stretched);
                UpdateRingPoses(mode, stretched);
                InvalidateSurface();
            }
            return;
        }

        if (!_dragging && _opened < 0)
        {
            int hit = HitTestCard(local);
            SetHovered(hit);
        }
    }

    private void OnStagePointerLeave(PointerEvent e) => SetHovered(-1);

    private void SetHovered(int hit)
    {
        if (hit == _hovered) return;
        if (_hovered >= 0 && _hovered < _lift.Length)
        {
            if (Animates) _lift[_hovered].SpringTo(0, ShowpieceSprings.MorphLift);
            else _lift[_hovered].Jump(0);
        }
        _hovered = hit;
        if (_hovered >= 0 && _hovered < _lift.Length)
        {
            if (Animates) _lift[_hovered].SpringTo(1, ShowpieceSprings.MorphLift);
            else _lift[_hovered].Jump(1);
        }
        StartOrInvalidate();
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        var mode = ParseMode(_mode.Peek());

        if (_dragMoved && mode is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
        {
            var metrics = new LayoutMorphMetrics(_stageBounds.Width, _stageBounds.Height);
            double arc = Math.Max(1.0, LayoutMorphEngine.ArcPerCard(mode, metrics));
            double snapped = Math.Clamp(LayoutMorphEngine.SnapFront(_front.Value, _dragVelPx, arc), 0, Math.Max(0, _items.Count - 1));
            _activeIndex.Value = (int)snapped;
            if (Animates) _front.SpringTo(snapped, ShowpieceSprings.MorphSnap, -_dragVelPx / arc);
            else { _front.Jump(snapped); UpdateRingPoses(mode, snapped); }
            StartOrInvalidate();
            return;
        }

        var local = ToLocal(e.Position);
        if (_opened >= 0)
        {
            int hitOpen = HitTestCard(local);
            if (hitOpen != _opened)
            {
                CloseCard();
                return;
            }
            // Check close button top-right or action button bottom-left inside opened card
            if (ShowpieceProjection.TryUnproject(_screenMatrices[_opened], ShowpiecePoint.FromPoint(local), out var p))
            {
                var pose = _currentPoses[_opened];
                if (p.X >= pose.Width - 46 && p.Y <= 46) { CloseCard(); return; }
                if (p.Y >= pose.Height - 62)
                {
                    _actionMessage.Value = $"{_items[_opened].Title}: {_items[_opened].ActionText} ✓";
                    return;
                }
            }
            return;
        }

        int hit = HitTestCard(local);
        if (hit >= 0) OpenCard(hit);
    }

    private void OnStageWheel(WheelEvent e)
    {
        var mode = ParseMode(_mode.Peek());
        if (_opened >= 0) return;

        if (mode is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
        {
            e.PreventDefault();
            double step = Math.Sign(e.DeltaY + e.DeltaX);
            if (step == 0) return;
            double next = Math.Clamp(Math.Round(_front.Target + step), 0, Math.Max(0, _items.Count - 1));
            _activeIndex.Value = (int)next;
            if (Animates) _front.SpringTo(next, ShowpieceSprings.MorphSnap);
            else { _front.Jump(next); UpdateRingPoses(mode, next); }
            StartOrInvalidate();
        }
        else if (mode == LayoutMorphMode.List && _scrollRange > 0)
        {
            e.PreventDefault();
            _scrollY = Math.Clamp(_scrollY - e.DeltaY * 0.6, -_scrollRange, 0);
            InvalidateSurface();
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        var mode = ParseMode(_mode.Peek());
        if (e.Key == "Escape" && _opened >= 0) { CloseCard(); e.PreventDefault(); return; }
        if (mode is LayoutMorphMode.Carousel or LayoutMorphMode.Helix)
        {
            if (e.Key is "ArrowLeft" or "ArrowUp")
            {
                double next = Math.Clamp(Math.Round(_front.Target - 1), 0, Math.Max(0, _items.Count - 1));
                _activeIndex.Value = (int)next;
                if (Animates) _front.SpringTo(next, ShowpieceSprings.MorphSnap);
                else { _front.Jump(next); UpdateRingPoses(mode, next); }
                StartOrInvalidate();
                e.PreventDefault();
            }
            else if (e.Key is "ArrowRight" or "ArrowDown")
            {
                double next = Math.Clamp(Math.Round(_front.Target + 1), 0, Math.Max(0, _items.Count - 1));
                _activeIndex.Value = (int)next;
                if (Animates) _front.SpringTo(next, ShowpieceSprings.MorphSnap);
                else { _front.Jump(next); UpdateRingPoses(mode, next); }
                StartOrInvalidate();
                e.PreventDefault();
            }
        }
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized(building: true);
        string activeMode = _mode.Value;
        int openIdx = _openIndex.Value;
        int activeIdx = Math.Clamp(_activeIndex.Value, 0, Math.Max(0, _items.Count - 1));
        string actMsg = _actionMessage.Value;

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-pointer select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerLeave = OnStagePointerLeave,
            OnWheel = OnStageWheel,
            OnKeyDown = OnStageKeyDown,
        };
        surface.Attributes["tabindex"] = "0";
        surface.Attributes["data-slot"] = "arc-layout-morph-surface";

        var currentItem = _items.Count > 0 ? _items[openIdx >= 0 ? openIdx : activeIdx] : null;
        string hint = activeMode is "carousel" or "helix"
            ? "Drag or scroll to spin · Click any card to inspect"
            : "Click any card to open detail · Hover stack cards to lift";

        var stageFrame = new Div
        {
            Class = CompactLayout
                ? "relative w-full h-[460px] rounded-xl overflow-hidden bg-surface"
                : "relative w-full h-[540px] rounded-xl overflow-hidden bg-surface",
            Children = [surface],
        };

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-border text-xs text-muted",
            Children =
            [
                new UIText(string.IsNullOrEmpty(actMsg)
                    ? (currentItem is not null ? $"{_items.Count} items · {currentItem.Title} ({currentItem.Metric})" : $"{_items.Count} items")
                    : actMsg)
                { Class = "text-xs text-secondary font-medium" },
                new UIText(hint) { Class = "text-xs text-muted" },
            ],
        };

        var root = new Div
        {
            Class = BlockParts.Cn(
                Framed
                    ? "rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4"
                    : "flex flex-col gap-4",
                Class),
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(Title) { Class = "text-[16px] leading-[18px] font-medium tracking-tight text-foreground" },
                                new UIText(Subtitle) { Class = "text-[13px] leading-[18px] text-secondary" },
                            ],
                        },
                        new SegmentedControl
                        {
                            Options = s_modeOptions,
                            Value = activeMode,
                            OnValueChange = SetMode,
                        },
                    ],
                },
                stageFrame,
                footer,
            ],
        };
        root.Attributes["data-slot"] = "arc-block-layout-morph";
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    public static IReadOnlyList<MorphCardItem> DefaultItems { get; } = LayoutMorphEngine.CreateHarborLaneSpringEdit();

    /// <summary>Returns the 14 Harbor Lane desk pieces for catalogue views.</summary>
    public static IReadOnlyList<MorphCardItem> CreatePieces() => LayoutMorphEngine.CreatePieces();

    /// <summary>Returns the 10 Harbor Lane designers for team views.</summary>
    public static IReadOnlyList<MorphCardItem> CreateDesigners() => LayoutMorphEngine.CreateDesigners();
}
