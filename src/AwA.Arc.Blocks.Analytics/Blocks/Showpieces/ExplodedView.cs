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

/// <summary>One architectural layer rendered in 3D perspective inside <see cref="ExplodedView"/>.</summary>
public sealed record ExplodedLayer(string Id, string Title, string Badge, string Description, int Index);

/// <summary>
/// 3D perspective exploded UI layer story matching official <c>uiarc.dev/components/blocks/exploded-view</c>:
/// a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered
/// through genuine 3D projective matrices (<c>perspective 2400</c>, <c>rotateX 60°·tilt</c>, <c>rotateZ −40°·tilt</c>,
/// <c>136px·spread</c> gap) on GPU perspective layers (<see cref="DrawingContext.PushPerspectiveLayer"/>),
/// driven by continuous progress <c>0..1</c> smoothed on the overdamped <c>ScrollFollow</c> spring (<c>k=330, c=60</c>),
/// with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout
/// tags &amp; leader lines, wheel/slider scrubbing, and 7 interactive story stops.
/// </summary>
public sealed partial class ExplodedView : Component
{
    private static readonly ShowpieceSize s_layerSize = new(280, 620);
    private static readonly string[] s_dayLetters = ["M", "T", "W", "T", "F", "S", "S"];
    private static readonly float[] s_baselines = [52f, 148f, 208f, 352f, 548f];
    private static readonly string[] s_tabIcons = ["⌂", "⚡", "◫", "◯"];
    private static readonly (string Name, string Initial, string Kind, Color Dot)[] s_sessions =
    [
        ("Harbor loop", "H", "Easy run", Color.FromRgb(78, 152, 232)),
        ("Hill repeats", "H", "Intervals", Color.FromRgb(234, 132, 86)),
        ("Long Sunday", "L", "Endurance", Color.FromRgb(78, 192, 138)),
    ];
    private static readonly ExplodedDemoWeek s_week = ExplodedViewGeometry.GenerateWeek();
    private static readonly int s_weekPeak = s_week.Bars.Max();
    private static readonly string s_totalKmStr = $"{s_week.TotalKm:0.0} km";
    private static readonly string s_changeStr = $"↗ {s_week.ChangePercent}% more than last week";
    private static readonly string[] s_sessionKmStrs =
    [
        $"{s_week.SessionKm[0]:0.0} km",
        $"{s_week.SessionKm[1]:0.0} km",
        $"{s_week.SessionKm[2]:0.0} km",
    ];
    private static readonly string s_goalSubtitle = BuildGoalSubtitle();
    private static readonly string[] s_layerTags = ["LAYER 01", "LAYER 02", "LAYER 03", "LAYER 04", "LAYER 05", "LAYER 06", "LAYER 07", "LAYER 08"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static string BuildGoalSubtitle()
    {
        double goal = Math.Max(5, Math.Floor((s_week.TotalKm - 0.1) / 5) * 5);
        return $"{goal:0} km target, {s_week.TotalKm - goal:0.0} km to spare";
    }

    private readonly State<int> _stop = new(3);
    private readonly State<int> _explodePercent = new(54);
    private readonly State<string?> _activeLayerId = new((string?)"data");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();
    private ShowpieceSpringChannel _progress = new(0.54, 1e-4, 1e-3);

    private readonly List<(Rect HitRect, int LayerIndex)> _calloutHits = new();
    private ShowpieceMatrix3x3[] _layerMatrices = [];
    private DisplayList?[] _layerStaticCaches = [];
    private bool _layerCacheIsDefault;
    private IReadOnlyList<ExplodedLayer>? _layerCacheSource;
    private Color _layerCacheBg, _layerCacheAccent, _layerCacheBorder;
    private Rect _stageBounds = new(0, 0, 720, 520);
    private static readonly Rect s_layerLocalBounds = new(-4f, -4f, (float)s_layerSize.Width + 8f, (float)s_layerSize.Height + 10f);
    private static readonly int[] s_sliderPresets = [0, 28, 54, 78, 100];
    private float _fitCacheW = -1f;
    private float _fitCacheH = -1f;
    private int _fitCacheCount = -1;
    private bool _fitCacheCompact;
    private ExplodedFit _fitCache;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;
    private bool _isDefaultScreen = true;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "Made of layers";
    public string Subtitle { get; set; } = "Lift the training screen apart. Every layer does one job, and together they stay quiet.";
    public IReadOnlyList<ExplodedLayer> Layers { get; set; } = DefaultLayers;
    public int InitialStop { get; set; } = 3;
    public bool ShowSlider { get; set; }
    public bool CompactLayout { get; set; }
    public Action<int>? OnStopChange { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ExplodedView>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public int ActiveStop => _stop.Peek();
    public int ActiveExplodePercent => _explodePercent.Peek();
    public string? ActiveLayerId => _activeLayerId.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Steps to a story stop (<c>0</c> Assembled, <c>1..N</c> focused layer, <c>N+1</c> Reassembled).</summary>
    public void SetStop(int stop)
    {
        var layers = EffectiveLayers();
        int maxStop = ExplodedViewProgress.StopCount(layers.Count) - 1;
        int clamped = Math.Clamp(stop, 0, maxStop);
        double targetProgress = ExplodedViewProgress.StopProgress(clamped, layers.Count);
        ApplyTargetProgress(targetProgress, clamped);
    }

    /// <summary>Sets the continuous progress (<c>0..100</c>) smoothly on the <c>ScrollFollow</c> spring.</summary>
    public void SetExplodePercent(int percent)
    {
        int clamped = Math.Clamp(percent, 0, 100);
        double target = clamped / 100.0;
        var layers = EffectiveLayers();
        int stop = ExplodedViewProgress.StopAt(target, layers.Count);
        _explodePercent.Value = clamped;
        _stop.Value = stop;
        int layerIdx = ExplodedViewProgress.LayerAt(stop, layers.Count);
        _activeLayerId.Value = layerIdx >= 0 && layerIdx < layers.Count ? layers[layerIdx].Id : null;
        OnStopChange?.Invoke(stop);

        if (Animates)
        {
            _progress.SpringTo(target, ShowpieceSprings.ScrollFollow);
            EnsureAnimationLoop();
        }
        else
        {
            _progress.Jump(target);
            InvalidateSurface();
        }
    }

    /// <summary>Focuses a layer by ID and expands to 75% if currently collapsed.</summary>
    public void SelectLayer(string id)
    {
        var layers = EffectiveLayers();
        int idx = -1;
        for (int i = 0; i < layers.Count; i++)
        {
            if (string.Equals(layers[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
        }
        _activeLayerId.Value = id;
        if (_explodePercent.Peek() < 28)
        {
            _explodePercent.Value = 75;
            double target = 0.75;
            int stop = idx >= 0 ? idx + 1 : ExplodedViewProgress.StopAt(target, layers.Count);
            _stop.Value = stop;
            if (Animates) { _progress.SpringTo(target, ShowpieceSprings.ScrollFollow); EnsureAnimationLoop(); }
            else { _progress.Jump(target); InvalidateSurface(); }
            OnStopChange?.Invoke(stop);
            return;
        }
        if (idx >= 0) SetStop(idx + 1);
    }

    private void ApplyTargetProgress(double target, int stop)
    {
        var layers = EffectiveLayers();
        int pct = (int)Math.Round(target * 100.0);
        _stop.Value = stop;
        _explodePercent.Value = pct;
        int layerIdx = ExplodedViewProgress.LayerAt(stop, layers.Count);
        _activeLayerId.Value = layerIdx >= 0 && layerIdx < layers.Count ? layers[layerIdx].Id : null;
        OnStopChange?.Invoke(stop);

        if (Animates)
        {
            _progress.SpringTo(target, ShowpieceSprings.ScrollFollow);
            EnsureAnimationLoop();
        }
        else
        {
            _progress.Jump(target);
            InvalidateSurface();
        }
    }

    private IReadOnlyList<ExplodedLayer> EffectiveLayers() => Layers is { Count: > 0 } ? Layers : DefaultLayers;

    protected override void OnMount()
    {
        base.OnMount();
        var layers = EffectiveLayers();
        _isDefaultScreen = ReferenceEquals(layers, DefaultLayers);
        int maxStop = ExplodedViewProgress.StopCount(layers.Count) - 1;
        int initStop = Math.Clamp(InitialStop, 0, maxStop);
        double initP = ExplodedViewProgress.StopProgress(initStop, layers.Count);
        _progress.Jump(initP);
        _stop.Value = initStop;
        _explodePercent.Value = (int)Math.Round(initP * 100.0);
        int lIdx = ExplodedViewProgress.LayerAt(initStop, layers.Count);
        _activeLayerId.Value = lIdx >= 0 && lIdx < layers.Count ? layers[lIdx].Id : null;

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
        bool moving = _progress.Step(dt);
        InvalidateSurface();
        if (moving) EnsureAnimationLoop();
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- 3D Perspective Layer Rendering ----

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        _stageBounds = bounds;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        var layers = EffectiveLayers();
        _isDefaultScreen = ReferenceEquals(layers, DefaultLayers);
        int count = layers.Count;
        if (_layerMatrices.Length != count) _layerMatrices = new ShowpieceMatrix3x3[count];

        var tokens = ArcThemeManager.PeekTokens();
        var te = ctx.TextEngine;
        dc.FillRect(bounds, tokens.Surface);

        bool discrete = !Animates;
        var (tilt, spread) = ExplodedViewProgress.Pose(_progress.Value, count, discrete);
        bool tall = bounds.Height > bounds.Width * 1.08;
        var comp = tall ? ExplodedComposition.Tall : ExplodedComposition.Wide;

        if (_fitCacheW != bounds.Width || _fitCacheH != bounds.Height || _fitCacheCount != count || _fitCacheCompact != CompactLayout)
        {
            var stageSize = new ShowpieceSize(bounds.Width, bounds.Height);
            double widestLabel = CompactLayout ? 105 : 155;
            var measured = ExplodedViewGeometry.MeasureExploded(s_layerSize, count, comp, ExplodedViewGeometry.DefaultPerspective, AnchorFromBottom);
            _fitCache = ExplodedViewGeometry.Fit(stageSize, s_layerSize, measured, widestLabel);
            _fitCacheW = bounds.Width;
            _fitCacheH = bounds.Height;
            _fitCacheCount = count;
            _fitCacheCompact = CompactLayout;
        }
        var fit = _fitCache;

        double tiltDeg = comp.Tilt * tilt;
        double turnDeg = comp.Turn * tilt;
        double scale = fit.ScaleAt(tilt);
        var stageCenter = new ShowpiecePoint(bounds.Width * 0.5, bounds.Height * 0.5);
        var offset = fit.OffsetAt(tilt);
        var origin = stageCenter + offset;

        int activeStop = ExplodedViewProgress.StopAt(_progress.Value, count);
        int focusedLayer = ExplodedViewProgress.LayerAt(activeStop, count);
        string? explicitId = _activeLayerId.Peek();
        // At rest the chosen layer wins: opening on a layer stops at 75%, which is another layer's stretch of the story.
        if ((focusedLayer < 0 || !_progress.IsMoving) && !string.IsNullOrEmpty(explicitId) && spread > 0.2)
        {
            for (int i = 0; i < count; i++)
                if (string.Equals(layers[i].Id, explicitId, StringComparison.OrdinalIgnoreCase)) { focusedLayer = i; break; }
        }

        // Ensure static per-layer DisplayList caches (rebuilt only on theme/layers change!)
        EnsureLayerStaticCaches(te, layers, tokens);

        // Paint layers bottom-to-top:
        // 1) Pure 2D affine fast path when flat (tilt == 0, Stops 0 & 6) -> ZERO PushPerspectiveLayer!
        // 2) True 3D perspective layers pass TIGHT s_layerLocalBounds (288x628 instead of full window!)
        // 3) Replays retained per-layer static DisplayList in O(1) (0 per-frame text/vector recording!)
        var sheetRect = new Rect(0, 0, (float)s_layerSize.Width, (float)s_layerSize.Height);
        var sheetRRect = new RoundRect(sheetRect, 40f);
        var customRRect = new RoundRect(sheetRect, 36f);

        for (int i = 0; i < count; i++)
        {
            double z = ExplodedViewProgress.LayerDepth(i, count, comp.Gap, spread);
            var m3 = ExplodedViewGeometry.LayerMatrix(s_layerSize, z, tiltDeg, turnDeg, ExplodedViewGeometry.DefaultPerspective, scale, origin);
            _layerMatrices[i] = m3;

            bool isFocused = focusedLayer == i;
            double dim = focusedLayer >= 0 && !isFocused ? 0.32 : 1.0;

            // Grid layer (index 1 in default screen) only fades in while layers separate
            double layerAlpha = (_isDefaultScreen && i == 1) ? Math.Clamp(spread * 1.4, 0, 1) * dim : dim;
            if (layerAlpha <= 0.01) continue;

            float fAlpha = (float)Math.Clamp(layerAlpha, 0, 1);
            var cachedLayer = _layerStaticCaches[i];

            if (TryToAffine2D(in m3, out var mat2d))
            {
                dc.Save();
                dc.Transform(in mat2d);
                if (fAlpha < 0.995f)
                {
                    dc.PushLayer(new LayerOptions(fAlpha, bounds: s_layerLocalBounds));
                    DrawCachedLayerWithDynamicChrome(dc, i, spread, isFocused, cachedLayer, in sheetRRect, in customRRect, tokens);
                    dc.PopLayer();
                }
                else
                {
                    DrawCachedLayerWithDynamicChrome(dc, i, spread, isFocused, cachedLayer, in sheetRRect, in customRRect, tokens);
                }
                dc.Restore();
            }
            else
            {
                var m4 = m3.ToPerspectiveMatrix4x4();
                float ctxScale = ctx.Scale;
                float projScale = EstimateLayerProjectedScale(in m3, (float)s_layerSize.Width, (float)s_layerSize.Height);
                if (ctxScale > 1.05f && projScale < 0.875f)
                {
                    // Quantize to 1/4 steps (0.50, 0.75) so AwAUI's exactSize offscreen RT pool hits 100% across frames!
                    float densityScale = Math.Clamp(MathF.Ceiling(projScale * 4f) * 0.25f, 1f / ctxScale, 1f);
                    if (densityScale < 0.99f)
                    {
                        var adjusted = ScalePerspectiveOutput(in m4, 1f / densityScale);
                        dc.Save();
                        dc.Transform(System.Numerics.Matrix3x2.CreateScale(densityScale));
                        dc.PushPerspectiveLayer(adjusted, new LayerOptions(fAlpha, bounds: s_layerLocalBounds), backfaceHidden: false);
                        DrawCachedLayerWithDynamicChrome(dc, i, spread, isFocused, cachedLayer, in sheetRRect, in customRRect, tokens);
                        dc.PopLayer();
                        dc.Restore();
                        continue;
                    }
                }
                dc.PushPerspectiveLayer(m4, new LayerOptions(fAlpha, bounds: s_layerLocalBounds), backfaceHidden: false);
                DrawCachedLayerWithDynamicChrome(dc, i, spread, isFocused, cachedLayer, in sheetRRect, in customRRect, tokens);
                dc.PopLayer();
            }
        }

        // Paint flat-space callout tags & animated horizontal leader lines on top (FillRect -> GPU FillSolidRectRun!)
        _calloutHits.Clear();
        if (spread > ExplodedViewProgress.LabelStart && te is not null)
        {
            double hw = s_layerSize.Width * 0.5;
            double hh = s_layerSize.Height * 0.5;

            for (int i = 0; i < count; i++)
            {
                double draw = ExplodedViewProgress.LabelDraw(i, count, spread);
                if (draw <= 0.01) continue;

                double z = ExplodedViewProgress.LayerDepth(i, count, comp.Gap, spread);
                var projAnchor = ExplodedViewGeometry.Project(hw, hh - AnchorFromBottom(i), z, tiltDeg, turnDeg, ExplodedViewGeometry.DefaultPerspective);
                var anchorPt = ExplodedViewGeometry.ToStage(projAnchor, stageCenter, fit, tilt);

                bool isFocused = focusedLayer == i;
                double alpha = draw * (focusedLayer >= 0 && !isFocused ? 0.35 : 1.0);
                float lineLen = (float)((CompactLayout ? 22 : 38) * draw);

                var p0 = anchorPt.ToPoint();
                var p1 = new Point(p0.X + lineLen, p0.Y);
                Color lineCol = ArcColor.WithOpacity(isFocused ? tokens.Accent : tokens.BorderStrong, alpha);
                float lineThick = isFocused ? 1.5f : 1f;
                dc.FillCircle(p0, isFocused ? 3.2f : 2.5f, ArcColor.WithOpacity(isFocused ? tokens.Accent : tokens.Foreground, alpha));
                if (lineLen > 0.5f)
                    dc.FillRect(new Rect(p0.X, p0.Y - lineThick * 0.5f, lineLen, lineThick), lineCol);

                float tx = p1.X + 7f;
                float ty = p1.Y - 11f;
                _text.Draw(dc, te, layers[i].Title, new Point(tx, ty),
                    ArcColor.WithOpacity(isFocused ? tokens.Accent : tokens.Foreground, alpha), 12f, FontWeight.SemiBold);
                _text.Draw(dc, te, layers[i].Badge, new Point(tx, ty + 14f),
                    ArcColor.WithOpacity(tokens.TextMuted, alpha), 10.5f, FontWeight.Normal);

                _calloutHits.Add((new Rect(tx - 6f, ty - 4f, 130f, 34f), i));
            }
        }
    }

    private static bool TryToAffine2D(in ShowpieceMatrix3x3 m, out System.Numerics.Matrix3x2 affine)
    {
        double absW = Math.Abs(m.M33);
        if (absW > 1e-6 && (Math.Abs(m.M13) * s_layerSize.Width + Math.Abs(m.M23) * s_layerSize.Height) < 1e-4 * absW)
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

    private static float EstimateLayerProjectedScale(in ShowpieceMatrix3x3 m, float w, float h)
    {
        var p0 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(0, 0));
        var p1 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(w, 0));
        var p2 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(w, h));
        var p3 = ShowpieceProjection.Apply(in m, new ShowpiecePoint(0, h));
        float top = EdgeLen(p1, p0);
        float bot = EdgeLen(p2, p3);
        float left = EdgeLen(p3, p0);
        float right = EdgeLen(p2, p1);
        return MathF.Max(MathF.Max(top, bot) / MathF.Max(1f, w), MathF.Max(left, right) / MathF.Max(1f, h));

        static float EdgeLen(in ShowpiecePoint a, in ShowpiecePoint b)
        {
            float dx = (float)(a.X - b.X), dy = (float)(a.Y - b.Y);
            return MathF.Sqrt(dx * dx + dy * dy);
        }
    }

    private static System.Numerics.Matrix4x4 ScalePerspectiveOutput(in System.Numerics.Matrix4x4 m, float invScale)
    {
        var r = m;
        r.M11 *= invScale; r.M21 *= invScale; r.M31 *= invScale; r.M41 *= invScale;
        r.M12 *= invScale; r.M22 *= invScale; r.M32 *= invScale; r.M42 *= invScale;
        return r;
    }

    private void DrawCachedLayerWithDynamicChrome(
        DrawingContext dc, int layerIndex, double spread, bool isFocused,
        DisplayList? cached, in RoundRect sheetRRect, in RoundRect customRRect, ArcDesignTokens tokens)
    {
        if (_isDefaultScreen)
        {
            if (layerIndex == 2 && spread > 0.1)
                dc.FillRoundRect(in sheetRRect, ArcColor.WithOpacity(tokens.Surface, 0.45 * spread));
            if (cached is not null) dc.DrawDisplayList(cached);
            if (spread > 0.04)
            {
                Color border = isFocused ? tokens.Accent : tokens.BorderStrong;
                dc.StrokeRoundRect(in sheetRRect, ArcColor.WithOpacity(border, ExplodedViewProgress.OutlineOpacity * spread),
                    isFocused ? ShowpieceCanvasText.Stroke2 : ShowpieceCanvasText.Stroke12);
            }
        }
        else
        {
            if (cached is not null) dc.DrawDisplayList(cached);
            dc.StrokeRoundRect(in customRRect, isFocused ? tokens.Accent : tokens.BorderStrong,
                isFocused ? ShowpieceCanvasText.Stroke22 : ShowpieceCanvasText.Stroke12);
        }
    }

    private void EnsureLayerStaticCaches(TextEngine? te, IReadOnlyList<ExplodedLayer> layers, ArcDesignTokens tokens)
    {
        int count = layers.Count;
        if (_layerStaticCaches.Length == count
            && _layerCacheIsDefault == _isDefaultScreen
            && ReferenceEquals(_layerCacheSource, layers)
            && _layerCacheBg == tokens.Background
            && _layerCacheAccent == tokens.Accent
            && _layerCacheBorder == tokens.Border)
        {
            return;
        }

        _layerStaticCaches = new DisplayList?[count];
        _layerCacheIsDefault = _isDefaultScreen;
        _layerCacheSource = layers;
        _layerCacheBg = tokens.Background;
        _layerCacheAccent = tokens.Accent;
        _layerCacheBorder = tokens.Border;

        for (int i = 0; i < count; i++)
        {
            var ldc = _text.BeginRetained(2048);
            if (_isDefaultScreen)
                RecordStrideLedgerStaticLayer(ldc, te, i, tokens);
            else
                RecordCustomStratumStaticLayer(ldc, te, layers[i], i, tokens);
            _layerStaticCaches[i] = _text.EndRetained();
        }
    }

    private static double AnchorFromBottom(int layerIndex) => 110 + layerIndex * 34;

    private void RecordStrideLedgerStaticLayer(DrawingContext dc, TextEngine? te, int layerIndex, ArcDesignTokens tokens)
    {
        var rect = new Rect(0, 0, (float)s_layerSize.Width, (float)s_layerSize.Height);
        var rrect = new RoundRect(rect, 40f);

        switch (layerIndex)
        {
            case 0: // Base plate + status bar
                dc.FillRoundRect(rrect, tokens.Background);
                dc.StrokeRoundRect(rrect, tokens.Border, ShowpieceCanvasText.Stroke15);
                // Status bar: 8:24, Dynamic Island, Wi-Fi + battery
                _text.Draw(dc, te, "8:24", new Point(24f, 16f), tokens.Foreground, 13f, FontWeight.Medium, true);
                dc.FillRoundRect(new RoundRect(new Rect(101f, 14f, 78f, 22f), 11f), tokens.Foreground);
                dc.StrokeRoundRect(new RoundRect(new Rect(234f, 19f, 22f, 11f), 3.5f), tokens.TextSecondary, ShowpieceCanvasText.Stroke1);
                dc.FillRoundRect(new RoundRect(new Rect(236f, 21f, 13f, 7f), 1.5f), tokens.Foreground);
                break;

            case 1: // Layout grid (4 accent columns + 8 vertical + 5 horizontal baselines -> batched FillRects, 0 MaskAtlas!)
            {
                Span<Rect> cols = stackalloc Rect[4];
                Span<Rect> vLines = stackalloc Rect[8];
                for (int col = 0; col < 4; col++)
                {
                    float x = 16f + col * 66f;
                    cols[col] = new Rect(x, 0, 50f, 620f);
                    vLines[col * 2] = new Rect(x - 0.5f, 0, 1f, 620f);
                    vLines[col * 2 + 1] = new Rect(x + 49.5f, 0, 1f, 620f);
                }
                dc.FillRects(cols, ArcColor.WithOpacity(tokens.Accent, 0.09));
                dc.FillRects(vLines, ArcColor.WithOpacity(tokens.Accent, 0.30));

                Span<Rect> hLines = stackalloc Rect[s_baselines.Length];
                for (int bi = 0; bi < s_baselines.Length; bi++)
                    hLines[bi] = new Rect(0, s_baselines[bi] - 0.5f, 280f, 1f);
                dc.FillRects(hLines, ArcColor.WithOpacity(tokens.Accent, 0.36));
                break;
            }

            case 2: // Data (headline km, 7 bars, 3 sessions)
            {
                _text.Draw(dc, te, "This week", new Point(16f, 52f), tokens.TextSecondary, 13f);
                _text.Draw(dc, te, "Oct 14–20", new Point(264f, 52f), tokens.TextMuted, 13f, FontWeight.Normal, false, float.PositiveInfinity, 1f, 0f);
                _text.Draw(dc, te, s_totalKmStr, new Point(16f, 74f), tokens.Foreground, 34f, FontWeight.Medium, true);
                _text.Draw(dc, te, s_changeStr, new Point(16f, 118f), tokens.TextSecondary, 12f);

                // 7 daily bars (y=208..328) batched via FillRoundRects
                float barSlot = 248f / 7f;
                Span<Rect> mutedBars = stackalloc Rect[7];
                int mutedCount = 0;
                Rect peakBar = default;
                bool hasPeak = false;
                for (int d = 0; d < 7; d++)
                {
                    float bw = barSlot - 8f;
                    float bx = 16f + d * barSlot + 4f;
                    float bh = s_week.Bars[d];
                    float by = 308f - bh;
                    var br = new Rect(bx, by, bw, bh);
                    if (s_week.Bars[d] == s_weekPeak) { peakBar = br; hasPeak = true; }
                    else mutedBars[mutedCount++] = br;
                    _text.Draw(dc, te, s_dayLetters[d], new Point(bx + bw * 0.5f, 314f), tokens.TextMuted, 11f, FontWeight.Normal, false, float.PositiveInfinity, 0.5f, 0f);
                }
                if (mutedCount > 0) dc.FillRoundRects(mutedBars[..mutedCount], 7f, tokens.SurfaceMuted);
                if (hasPeak) dc.FillRoundRect(new RoundRect(peakBar, 7f), tokens.Accent);

                // Sessions list
                _text.Draw(dc, te, "Sessions", new Point(16f, 352f), tokens.Foreground, 13f, FontWeight.Medium);
                _text.Draw(dc, te, "All", new Point(264f, 352f), tokens.TextMuted, 13f, FontWeight.Normal, false, float.PositiveInfinity, 1f, 0f);

                for (int s = 0; s < 3; s++)
                {
                    float ry = 384f + s * 52f;
                    if (s > 0) dc.FillRect(new Rect(16f, ry - 4.5f, 248f, 1f), tokens.BorderSubtle);
                    dc.FillCircle(new Point(32f, ry + 20f), 16f, s_sessions[s].Dot);
                    _text.Draw(dc, te, s_sessions[s].Initial, new Point(32f, ry + 20f), Color.White, 13f, FontWeight.SemiBold, false, float.PositiveInfinity, 0.5f, 0.5f);
                    _text.Draw(dc, te, s_sessions[s].Name, new Point(58f, ry + 5f), tokens.Foreground, 13f, FontWeight.Medium);
                    _text.Draw(dc, te, s_sessions[s].Kind, new Point(58f, ry + 22f), tokens.TextMuted, 11.5f);
                    _text.Draw(dc, te, s_sessionKmStrs[s], new Point(264f, ry + 13f), tokens.Foreground, 13f, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);
                }
                break;
            }

            case 3: // Controls (Day/Week/Month segmented + bottom tab bar)
                var segTrack = new Rect(16f, 148f, 248f, 36f);
                dc.FillRoundRect(new RoundRect(segTrack, 12f), tokens.SurfaceMuted);
                dc.StrokeRoundRect(new RoundRect(segTrack, 12f), tokens.Border, ShowpieceCanvasText.Stroke1);
                dc.FillRoundRect(new RoundRect(new Rect(100f, 151f, 80f, 30f), 9f), tokens.Surface);
                dc.StrokeRoundRect(new RoundRect(new Rect(100f, 151f, 80f, 30f), 9f), tokens.Border, ShowpieceCanvasText.Stroke1);
                _text.Draw(dc, te, "Day", new Point(58f, 166f), tokens.TextMuted, 12.5f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);
                _text.Draw(dc, te, "Week", new Point(140f, 166f), tokens.Foreground, 12.5f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);
                _text.Draw(dc, te, "Month", new Point(222f, 166f), tokens.TextMuted, 12.5f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);

                // Bottom tab bar
                var tabBar = new Rect(1f, 548f, 278f, 71f);
                dc.FillRoundRect(new RoundRect(tabBar, 38f), tokens.Background);
                dc.FillRect(new Rect(1f, 547.5f, 278f, 1f), tokens.BorderSubtle);
                for (int t = 0; t < 4; t++)
                {
                    float tx = 44f + t * 64f;
                    Color ic = t == 1 ? tokens.Accent : tokens.TextMuted;
                    if (t == 1) dc.FillRoundRect(new RoundRect(new Rect(tx - 20f, 560f, 40f, 36f), 12f), ArcColor.WithOpacity(tokens.Accent, 0.12));
                    _text.Draw(dc, te, s_tabIcons[t], new Point(tx, 578f), ic, 17f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0.5f);
                }
                break;

            case 4: // Overlay (floating notification toast with the ONLY shadow)
                var toast = new Rect(12f, 466f, 256f, 60f);
                dc.FillRoundRect(new RoundRect(new Rect(12f, 474f, 256f, 60f), 22f), Color.FromRgba(0, 0, 0, 38));
                dc.FillRoundRect(new RoundRect(toast, 22f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(toast, 22f), tokens.Border, ShowpieceCanvasText.Stroke1);
                dc.FillCircle(new Point(42f, 496f), 16f, ArcColor.WithOpacity(tokens.Success, 0.15));
                _text.Draw(dc, te, "✓", new Point(42f, 496f), tokens.Success, 14f, FontWeight.Bold, false, float.PositiveInfinity, 0.5f, 0.5f);
                _text.Draw(dc, te, "Weekly goal reached", new Point(68f, 480f), tokens.Foreground, 13f, FontWeight.Medium);
                _text.Draw(dc, te, "now", new Point(252f, 480f), tokens.TextMuted, 11f, FontWeight.Normal, false, float.PositiveInfinity, 1f, 0f);
                _text.Draw(dc, te, s_goalSubtitle, new Point(68f, 498f), tokens.TextSecondary, 11.5f);
                break;
        }
    }

    private void RecordCustomStratumStaticLayer(DrawingContext dc, TextEngine? te, ExplodedLayer layer, int i, ArcDesignTokens tokens)
    {
        var rect = new Rect(0, 0, (float)s_layerSize.Width, (float)s_layerSize.Height);
        var rrect = new RoundRect(rect, 36f);
        Color accent = (i % 5) switch
        {
            0 => tokens.TextSecondary,
            1 => tokens.Accent,
            2 => tokens.Accent,
            3 => tokens.Success,
            _ => tokens.Warning,
        };
        dc.FillRoundRect(new RoundRect(new Rect(0, 4f, rect.Width, rect.Height), 36f), Color.FromRgba(0, 0, 0, 18));
        dc.FillRoundRect(rrect, ArcColor.WithOpacity(tokens.SurfaceRaised, i == 0 ? 0.98 : 0.86));

        // Decorative architectural schematic inside stratum
        dc.FillRoundRect(new RoundRect(new Rect(24f, 28f, 76f, 24f), 12f), ArcColor.WithOpacity(accent, 0.16));
        string layerTag = (uint)i < (uint)s_layerTags.Length ? s_layerTags[i] : $"LAYER {i + 1:00}";
        _text.Draw(dc, te, layerTag, new Point(62f, 40f), accent, 11f, FontWeight.SemiBold, true, float.PositiveInfinity, 0.5f, 0.5f);
        _text.Draw(dc, te, layer.Title, new Point(24f, 70f), tokens.Foreground, 22f, FontWeight.SemiBold, false, 232f);
        _text.Draw(dc, te, layer.Badge, new Point(24f, 102f), tokens.TextMuted, 13f);

        // Clean visual grid blocks representing subsystem nodes
        for (int r = 0; r < 3; r++)
        {
            var block = new Rect(24f, 160f + r * 124f, 232f, 104f);
            dc.FillRoundRect(new RoundRect(block, 16f), ArcColor.WithOpacity(accent, 0.08 + r * 0.03));
            dc.StrokeRoundRect(new RoundRect(block, 16f), ArcColor.WithOpacity(accent, 0.28), ShowpieceCanvasText.Stroke1);
        }
    }

    // ---- Input ----

    private Point ToLocal(Point clientPos)
    {
        var el = _surfaceRef.Current;
        if (el is null) return clientPos;
        var r = el.GetBoundingClientRect();
        return new Point(clientPos.X - r.Left, clientPos.Y - r.Top);
    }

    private void OnStageWheel(WheelEvent e)
    {
        e.PreventDefault();
        double delta = e.DeltaY * 0.00085;
        double next = Math.Clamp(_progress.Target + delta, 0.0, 1.0);
        int pct = (int)Math.Round(next * 100.0);
        SetExplodePercent(pct);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var local = ToLocal(e.Position);
        _surfaceRef.Current?.Focus();

        // Hit callout tags first
        foreach (var (rect, idx) in _calloutHits)
        {
            if (rect.Contains(local))
            {
                SetStop(idx + 1);
                return;
            }
        }

        // Hit projected layers top-to-bottom
        var sp = ShowpiecePoint.FromPoint(local);
        for (int i = _layerMatrices.Length - 1; i >= 0; i--)
        {
            if (ShowpieceProjection.TryUnproject(_layerMatrices[i], sp, out var plane))
            {
                if (plane.X >= 0 && plane.X <= s_layerSize.Width && plane.Y >= 0 && plane.Y <= s_layerSize.Height)
                {
                    SetStop(i + 1);
                    return;
                }
            }
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        int cur = _stop.Peek();
        switch (e.Key)
        {
            case "ArrowDown": case "ArrowRight": SetStop(cur + 1); e.PreventDefault(); break;
            case "ArrowUp": case "ArrowLeft": SetStop(cur - 1); e.PreventDefault(); break;
            case "Home": SetStop(0); e.PreventDefault(); break;
            case "End": SetStop(ExplodedViewProgress.StopCount(EffectiveLayers().Count) - 1); e.PreventDefault(); break;
        }
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        var layers = EffectiveLayers();
        int stop = _stop.Value;
        int stopCount = ExplodedViewProgress.StopCount(layers.Count);

        // Story stops sidebar (0 = A single screen, 1..N = each layer, N+1 = Together again)
        var stopNodes = new NodeList();
        for (int s = 0; s < stopCount; s++)
        {
            int cs = s;
            bool active = stop == cs;
            string sTitle;
            string sSub;
            if (cs == 0)
            {
                sTitle = "A single screen";
                sSub = "Scroll or pick a stop to lift it apart, layer by layer.";
            }
            else if (cs <= layers.Count)
            {
                var layer = layers[cs - 1];
                sTitle = $"0{cs} · {layer.Title}";
                sSub = layer.Description;
            }
            else
            {
                sTitle = "Together again";
                sSub = $"{layers.Count} layers, one job each, read as one calm screen.";
            }

            var btn = new UIButton
            {
                Class = active
                    ? "w-full text-left items-start justify-start rounded-xl border border-accent/40 bg-surface-muted px-3 py-2 flex flex-col gap-0.5 cursor-pointer transition-colors"
                    : "w-full text-left items-start justify-start rounded-xl border border-transparent hover:bg-surface-muted/70 px-3 py-1.5 flex flex-col gap-0.5 cursor-pointer transition-colors",
                OnClick = _ => SetStop(cs),
                Children =
                [
                    new UIText(sTitle) { Class = active ? "w-full text-left text-[12.5px] font-semibold text-foreground" : "w-full text-left text-[12.5px] font-medium text-secondary" },
                    new UIText(sSub) { Class = "w-full text-left text-[11px] text-muted leading-snug whitespace-normal" },
                ],
            };
            btn.Attributes["type"] = "button";
            stopNodes.Add(btn);
        }

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-pointer select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnWheel = OnStageWheel,
            OnKeyDown = OnStageKeyDown,
        };
        surface.Attributes["tabindex"] = "0";

        var stageColChildren = new NodeList
        {
            new Div
            {
                Class = CompactLayout
                    ? "relative w-full h-[380px] rounded-xl overflow-hidden bg-surface"
                    : "relative w-full h-[500px] rounded-xl overflow-hidden bg-surface",
                Children = [surface],
            },
        };

        if (ShowSlider)
        {
            var presets = new NodeList();
            foreach (int pMark in s_sliderPresets)
            {
                int pm = pMark;
                var b = new UIButton
                {
                    BindClass = () => Math.Abs(_explodePercent.Value - pm) <= 5
                        ? "h-6 px-2 rounded-md bg-foreground text-background text-[11px] font-medium tabular-nums cursor-pointer"
                        : "h-6 px-2 rounded-md border border-border bg-surface text-secondary hover:bg-surface-muted text-[11px] tabular-nums cursor-pointer",
                    OnClick = _ => SetExplodePercent(pm),
                    Children = [new UIText($"{pm}%")],
                };
                b.Attributes["type"] = "button";
                presets.Add(b);
            }

            var progressText = UIText.Bind(() => $"Progress · {_explodePercent.Value}%");
            progressText.Class = "text-xs font-medium text-secondary tabular-nums";

            stageColChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-border",
                Children =
                [
                    progressText,
                    new Div
                    {
                        Class = "flex-1 min-w-[140px] h-1.5 rounded-full bg-surface-muted border border-border overflow-hidden mx-2",
                        Children = [new Div { Class = "h-full rounded-full bg-accent", BindStyle = () => $"width: {_explodePercent.Value}%;" }],
                    },
                    new Div { Class = "flex items-center gap-1", Children = presets },
                ],
            });
        }
        else
        {
            var stopSummary = UIText.Bind(() => $"Stop {stop + 1} / {stopCount} · {_explodePercent.Value}%");
            stopSummary.Class = "tabular-nums";
            stageColChildren.Add(new Div
            {
                Class = "flex items-center justify-between text-xs text-muted pt-2 border-t border-border",
                Children =
                [
                    stopSummary,
                    new UIText("Scroll over the stack or pick a layer stop") { Class = "text-muted" },
                ],
            });
        }

        var root = new Div
        {
            Class = BlockParts.Cn("rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4", Class),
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
                new Div
                {
                    Class = CompactLayout ? "flex flex-col gap-4" : "flex flex-row gap-5 items-stretch",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex-1 min-w-0 flex flex-col gap-2",
                            Children = stageColChildren,
                        },
                        new Div
                        {
                            Class = CompactLayout
                                ? "flex flex-col gap-1 pt-3 border-t border-border"
                                : "w-[260px] shrink-0 pl-4 border-l border-border flex flex-col gap-1 justify-center",
                            Children = stopNodes,
                        },
                    ],
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-exploded-view";
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    public static IReadOnlyList<ExplodedLayer> DefaultLayers { get; } =
    [
        new("base", "Base", "Two neutral tokens", "One quiet base layer. Every fill above it is a token, so the dark theme is a swap, not a rebuild.", 0),
        new("grid", "Grid", "4 columns, 8pt steps", "Columns and baselines line up the header, the chart and the tab bar on the same edges.", 1),
        new("data", "Data", "Fixed-width numbers", "Distance, the daily bars and the session log. Digits keep their width, so updates never shift a row.", 2),
        new("controls", "Controls", "Thumb-sized targets", "A range switch and the tab bar, each target at least 44 tall.", 3),
        new("overlay", "Overlay", "One shadow only", "Alerts sit above everything, so this is the only layer allowed to cast a shadow.", 4),
    ];
}
