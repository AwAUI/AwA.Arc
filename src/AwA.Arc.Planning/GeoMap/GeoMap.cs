using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// 2D Web Mercator map control featuring pluggable tile providers (<see cref="IGeoTileProvider"/>)
/// with clean offline graticule fallback, pan/zoom/<see cref="FitBounds"/>, distance-based marker clustering,
/// polylines, polygons, AOT-safe GeoJSON parsing, toggleable layers, and click/hover callbacks.
/// </summary>
public sealed partial class GeoMap : Component
{
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_axisStroke = new(1.4f);

    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;

    private readonly Dictionary<PlanningParts.TextCacheKey, TextLayout> _textCache = new();
    private readonly HashSet<string> _hiddenLayers = new(StringComparer.Ordinal);
    private readonly Dictionary<GeoTileIndex, Bitmap> _tileBitmaps = new();
    private readonly HashSet<GeoTileIndex> _pendingTiles = new();
    private readonly PathBuilder _pathBuilder = new();
    private TextEngine? _lastTextEngine;

    private List<GeoCluster> _lastClusters = [];
    private List<(GeoPolygon Poly, List<Point> Outer)> _lastPolyHits = [];
    private List<(GeoPolyline Line, List<Point> ScreenPts)> _lastLineHits = [];

    private GeoCoordinate _center = new(20.0, 0.0);
    private double _zoom = 2.0;
    private float _surfaceW = 860f;
    private float _surfaceH = 440f;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _panning;
    private long _panPointerId;
    private Point _panStart;
    private GeoCoordinate _panStartCenter;
    private string? _hoveredMarkerId;

    // ---- Public Controlled API ----
    public GeoCoordinate Center { get; set; } = new(20.0, 0.0);
    public double Zoom { get; set; } = 2.0;
    public double MinZoom { get; set; } = 1.0;
    public double MaxZoom { get; set; } = 18.0;
    public bool EnableClustering { get; set; } = true;
    public double ClusterRadiusPx { get; set; } = 42.0;
    public IGeoTileProvider? TileProvider { get; set; }
    public IReadOnlyList<GeoLayer>? Layers { get; set; }
    public IReadOnlyList<GeoMarker>? Markers { get; set; }
    public IReadOnlyList<GeoPolyline>? Polylines { get; set; }
    public IReadOnlyList<GeoPolygon>? Polygons { get; set; }
    public string? GeoJson { get; set; }
    public double Height { get; set; } = 460.0;
    public string AriaLabel { get; set; } = "Geographic map";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<GeoMarker>? OnMarkerClick { get; set; }
    public Action<GeoMarker?>? OnMarkerHover { get; set; }
    public Action<GeoCluster>? OnClusterClick { get; set; }
    public Action<GeoCoordinate>? OnMapClick { get; set; }
    public Action<GeoCoordinate, double>? OnViewportChange { get; set; }
    public Action<string, bool>? OnLayerToggle { get; set; }

    public GeoCoordinate CurrentCenter => _center;
    public double CurrentZoom => _zoom;
    public IReadOnlyList<GeoCluster> CurrentClusters => _lastClusters;

    public GeoMap()
    {
        _paintDelegate = Paint;
        _measureDelegate = Measure;
        _pointerDownDelegate = OnPointerDown;
        _pointerMoveDelegate = OnPointerMove;
        _pointerUpDelegate = OnPointerUp;
        _pointerCancelDelegate = OnPointerCancel;
        _wheelDelegate = OnWheel;
        _keyDownDelegate = OnKeyDown;
        _themeChangedDelegate = _ => InvalidatePaint();
    }

    // ---- Public Commands ----

    public void SetViewport(GeoCoordinate center, double zoom)
    {
        _center = new GeoCoordinate(center.ClampedLatitude, GeoMapEngine.NormalizeLongitude(center.Longitude));
        _zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        OnViewportChange?.Invoke(_center, _zoom);
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidatePaint();
    }

    public void ZoomBy(double delta) => SetViewport(_center, _zoom + delta);

    public void FitBounds(GeoBounds bounds, double paddingPx = 32.0)
    {
        var (center, zoom) = GeoMapEngine.FitBounds(bounds, _surfaceW, _surfaceH, paddingPx, MinZoom, MaxZoom);
        SetViewport(center, zoom);
        _announcement.Value = "Fitted map to bounds";
    }

    public void FitAll()
    {
        var pts = CollectAllCoordinates();
        if (pts.Count == 0) return;
        FitBounds(GeoBounds.FromPoints(pts));
    }

    public void ToggleLayer(string layerId)
    {
        bool hidden = _hiddenLayers.Add(layerId);
        if (!hidden) _hiddenLayers.Remove(layerId);
        OnLayerToggle?.Invoke(layerId, !hidden);
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidatePaint();
    }

    public bool IsLayerVisible(string? layerId)
    {
        if (string.IsNullOrEmpty(layerId)) return true;
        return !_hiddenLayers.Contains(layerId);
    }

    public List<GeoTileIndex> GetVisibleTiles()
        => GeoMapEngine.GetVisibleTiles(_center, _zoom, _surfaceW, _surfaceH);

    // ---- Lifecycle ----
    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
        foreach (var bmp in _tileBitmaps.Values) bmp.Dispose();
        _tileBitmaps.Clear();
    }

    protected override Node Build()
    {
        if (!_initialized)
        {
            _initialized = true;
            _center = Center;
            _zoom = Math.Clamp(Zoom, MinZoom, MaxZoom);
            if (Layers is not null)
            {
                for (int i = 0; i < Layers.Count; i++)
                {
                    if (!Layers[i].Visible) _hiddenLayers.Add(Layers[i].Id);
                }
            }
        }

        var toolbar = new GeoToolbarLeaf { Owner = this, Version = _toolbarVersion };

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 min-h-0 select-none outline-none cursor-grab",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = AriaLabel,
            OnPointerDown = _pointerDownDelegate,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
        };
        surface.Attributes["data-slot"] = "arc-geomap-surface";

        var body = new Div
        {
            Class = "relative flex flex-1 min-h-0 min-w-0 flex-col overflow-hidden",
            Style = string.Create(CultureInfo.InvariantCulture, $"height: {Math.Max(200, Height):0}px;"),
            Children = [surface],
        };

        var root = new Div
        {
            Children = [toolbar, body, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-geomap",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private (List<GeoMarker> Markers, List<GeoPolyline> Lines, List<GeoPolygon> Polys) GatherVisibleGeometry()
    {
        var markers = new List<GeoMarker>();
        var lines = new List<GeoPolyline>();
        var polys = new List<GeoPolygon>();

        if (Markers is not null)
        {
            for (int i = 0; i < Markers.Count; i++) if (IsLayerVisible(Markers[i].LayerId)) markers.Add(Markers[i]);
        }
        if (Polylines is not null)
        {
            for (int i = 0; i < Polylines.Count; i++) if (IsLayerVisible(Polylines[i].LayerId)) lines.Add(Polylines[i]);
        }
        if (Polygons is not null)
        {
            for (int i = 0; i < Polygons.Count; i++) if (IsLayerVisible(Polygons[i].LayerId)) polys.Add(Polygons[i]);
        }
        if (!string.IsNullOrWhiteSpace(GeoJson))
        {
            var parsed = GeoJsonParser.Parse(GeoJson);
            markers.AddRange(parsed.Markers);
            lines.AddRange(parsed.Polylines);
            polys.AddRange(parsed.Polygons);
        }
        return (markers, lines, polys);
    }

    private List<GeoCoordinate> CollectAllCoordinates()
    {
        var (markers, lines, polys) = GatherVisibleGeometry();
        var pts = new List<GeoCoordinate>();
        for (int i = 0; i < markers.Count; i++) pts.Add(markers[i].Position);
        for (int i = 0; i < lines.Count; i++) pts.AddRange(lines[i].Points);
        for (int i = 0; i < polys.Count; i++)
        {
            for (int r = 0; r < polys[i].Rings.Count; r++) pts.AddRange(polys[i].Rings[r]);
        }
        return pts;
    }

    private Size Measure(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 860f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0 ? ctx.AvailableHeight : (float)Math.Max(200, Height);
        _surfaceW = w;
        _surfaceH = h;
        return new Size(w, h);
    }

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }

        _surfaceW = MathF.Max(120f, bounds.Width);
        _surfaceH = MathF.Max(120f, bounds.Height);
        var tokens = ArcThemeManager.PeekTokens();

        dc.Save();
        dc.ClipRect(bounds, antiAlias: false);

        // 1. Offline ocean/graticule base background
        dc.FillRect(bounds, tokens.SurfaceMuted);
        PaintGraticule(dc, engine, bounds, tokens);

        // 2. Optional pluggable tile provider overlay
        if (TileProvider is { } provider)
        {
            PaintTiles(dc, bounds, provider);
        }

        var (markers, lines, polys) = GatherVisibleGeometry();
        _lastPolyHits.Clear();
        _lastLineHits.Clear();

        // 3. Polygons
        for (int i = 0; i < polys.Count; i++)
        {
            var pg = polys[i];
            if (pg.Rings.Count == 0 || pg.Rings[0].Count < 3) continue;
            var outer = new List<Point>(pg.Rings[0].Count);
            _pathBuilder.Clear();
            for (int r = 0; r < pg.Rings.Count; r++)
            {
                var ring = pg.Rings[r];
                if (ring.Count < 3) continue;
                for (int k = 0; k < ring.Count; k++)
                {
                    var sp = GeoMapEngine.LatLonToScreen(ring[k], _center, _zoom, _surfaceW, _surfaceH);
                    if (r == 0) outer.Add(sp);
                    if (k == 0) _pathBuilder.MoveTo(bounds.Left + sp.X, bounds.Top + sp.Y);
                    else _pathBuilder.LineTo(bounds.Left + sp.X, bounds.Top + sp.Y);
                }
                _pathBuilder.Close();
            }
            var path = _pathBuilder.ToPath();
            var fill = pg.FillColor ?? ArcColor.WithOpacity(tokens.Accent, 0.20);
            var stroke = pg.StrokeColor ?? tokens.Accent;
            dc.FillPath(path, fill);
            dc.StrokePath(path, stroke, new Stroke(pg.StrokeWidth, StrokeCap.Round, StrokeJoin.Round));
            _lastPolyHits.Add((pg, outer));
        }

        // 4. Polylines
        for (int i = 0; i < lines.Count; i++)
        {
            var pl = lines[i];
            if (pl.Points.Count < 2) continue;
            var spts = new List<Point>(pl.Points.Count);
            _pathBuilder.Clear();
            for (int k = 0; k < pl.Points.Count; k++)
            {
                var sp = GeoMapEngine.LatLonToScreen(pl.Points[k], _center, _zoom, _surfaceW, _surfaceH);
                spts.Add(sp);
                if (k == 0) _pathBuilder.MoveTo(bounds.Left + sp.X, bounds.Top + sp.Y);
                else _pathBuilder.LineTo(bounds.Left + sp.X, bounds.Top + sp.Y);
            }
            dc.StrokePath(_pathBuilder.ToPath(), pl.StrokeColor ?? tokens.Series2, new Stroke(pl.StrokeWidth, StrokeCap.Round, StrokeJoin.Round));
            _lastLineHits.Add((pl, spts));
        }

        // 5. Markers & distance-based clusters
        _lastClusters = GeoMapEngine.ClusterMarkers(
            markers, _center, _zoom, _surfaceW, _surfaceH, EnableClustering ? ClusterRadiusPx : 0.0);

        var fgPaint = new Paint(tokens.Foreground);
        var bgPaint = new Paint(tokens.Background);
        for (int i = 0; i < _lastClusters.Count; i++)
        {
            var cl = _lastClusters[i];
            float sx = bounds.Left + cl.ScreenPoint.X;
            float sy = bounds.Top + cl.ScreenPoint.Y;
            if (sx < bounds.Left - 30f || sx > bounds.Right + 30f || sy < bounds.Top - 30f || sy > bounds.Bottom + 30f) continue;

            if (cl.IsCluster)
            {
                float rad = MathF.Min(22f, 12f + MathF.Sqrt(cl.Count) * 2.5f);
                dc.FillCircle(new Point(sx, sy), rad, ArcColor.WithOpacity(tokens.Accent, 0.25));
                dc.FillCircle(new Point(sx, sy), rad - 3f, tokens.Accent);
                var countLbl = PlanningParts.GetText(_textCache, engine, cl.Count.ToString(CultureInfo.InvariantCulture), 11f, FontWeight.Bold, true, 32f);
                countLbl.Paint(dc, new Point(sx - countLbl.Width * 0.5f, sy - countLbl.Height * 0.5f), new Paint(tokens.AccentForeground));
            }
            else
            {
                var m = cl.Members[0];
                bool hovered = string.Equals(_hoveredMarkerId, m.Id, StringComparison.Ordinal);
                Color mc = m.Color ?? tokens.Accent;
                float mr = hovered ? m.Radius + 2.5f : m.Radius;
                dc.FillCircle(new Point(sx, sy), mr, mc);
                _pathBuilder.Clear();
                _pathBuilder.AddCircle(new Point(sx, sy), mr);
                dc.StrokePath(_pathBuilder.ToPath(), tokens.Surface, s_axisStroke);
                if (!string.IsNullOrEmpty(m.Label))
                {
                    var tl = PlanningParts.GetText(_textCache, engine, m.Label, 11f, FontWeight.Medium, false, 140f, ellipsis: true);
                    dc.FillRoundRect(new RoundRect(new Rect(sx + m.Radius + 4f, sy - tl.Height * 0.5f - 2f, tl.Width + 8f, tl.Height + 4f), 4f), ArcColor.WithOpacity(tokens.Surface, 0.88));
                    tl.Paint(dc, new Point(sx + m.Radius + 8f, sy - tl.Height * 0.5f), fgPaint);
                }
            }
        }

        // 6. Attribution footer (when tile provider supplies one)
        if (TileProvider is { Attribution.Length: > 0 } tp)
        {
            var att = PlanningParts.GetText(_textCache, engine, tp.Attribution, 9.5f, FontWeight.Normal, false, _surfaceW - 20f, ellipsis: true);
            dc.FillRect(new Rect(bounds.Right - att.Width - 12f, bounds.Bottom - att.Height - 6f, att.Width + 12f, att.Height + 6f), ArcColor.WithOpacity(tokens.Surface, 0.82));
            att.Paint(dc, new Point(bounds.Right - att.Width - 6f, bounds.Bottom - att.Height - 3f), new Paint(tokens.TextMuted));
        }

        _ = bgPaint;
        dc.Restore();
    }

    private void PaintGraticule(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        double step = _zoom switch
        {
            < 2.5 => 30.0,
            < 4.5 => 15.0,
            < 6.5 => 5.0,
            < 9.0 => 1.0,
            < 12.0 => 0.25,
            _ => 0.05,
        };
        var muted = new Paint(tokens.TextMuted);

        for (double lon = -180.0; lon <= 180.0; lon += step)
        {
            var p = GeoMapEngine.LatLonToScreen(new GeoCoordinate(0, lon), _center, _zoom, _surfaceW, _surfaceH);
            float sx = bounds.Left + p.X;
            if (sx < bounds.Left || sx > bounds.Right) continue;
            bool isPrime = Math.Abs(lon) < 1e-6;
            dc.DrawLine(new Point(sx, bounds.Top), new Point(sx, bounds.Bottom), isPrime ? tokens.BorderStrong : tokens.Border, isPrime ? s_axisStroke : s_gridStroke);
            string lbl = string.Create(CultureInfo.InvariantCulture, $"{lon:0.##}°");
            var tl = PlanningParts.GetText(_textCache, engine, lbl, 9.5f, FontWeight.Normal, true, 48f);
            tl.Paint(dc, new Point(sx + 3f, bounds.Top + 4f), muted);
        }
        for (double lat = -75.0; lat <= 75.0; lat += step)
        {
            var p = GeoMapEngine.LatLonToScreen(new GeoCoordinate(lat, 0), _center, _zoom, _surfaceW, _surfaceH);
            float sy = bounds.Top + p.Y;
            if (sy < bounds.Top || sy > bounds.Bottom) continue;
            bool isEq = Math.Abs(lat) < 1e-6;
            dc.DrawLine(new Point(bounds.Left, sy), new Point(bounds.Right, sy), isEq ? tokens.BorderStrong : tokens.Border, isEq ? s_axisStroke : s_gridStroke);
            string lbl = string.Create(CultureInfo.InvariantCulture, $"{lat:0.##}°");
            var tl = PlanningParts.GetText(_textCache, engine, lbl, 9.5f, FontWeight.Normal, true, 48f);
            tl.Paint(dc, new Point(bounds.Left + 4f, sy + 2f), muted);
        }
    }

    private void PaintTiles(DrawingContext dc, Rect bounds, IGeoTileProvider provider)
    {
        var tiles = GeoMapEngine.GetVisibleTiles(_center, _zoom, _surfaceW, _surfaceH);
        int z = tiles.Count > 0 ? tiles[0].Z : (int)Math.Floor(_zoom);
        double scale = Math.Pow(2.0, _zoom - z);
        float tilePx = (float)(GeoMapEngine.TileSize * scale);
        var (cx, cy) = GeoMapEngine.Project(_center, _zoom);

        for (int i = 0; i < tiles.Count; i++)
        {
            var ti = tiles[i];
            if (_tileBitmaps.TryGetValue(ti, out var bmp) && !bmp.IsDisposed)
            {
                float tx = bounds.Left + (float)(ti.X * tilePx - cx + _surfaceW * 0.5);
                float ty = bounds.Top + (float)(ti.Y * tilePx - cy + _surfaceH * 0.5);
                dc.DrawImage(bmp, new Rect(tx, ty, tilePx, tilePx));
            }
            else if (_pendingTiles.Add(ti))
            {
                _ = LoadTileAsync(provider, ti);
            }
        }
    }

    private async Task LoadTileAsync(IGeoTileProvider provider, GeoTileIndex ti)
    {
        try
        {
            var bmp = await provider.LoadTileAsync(ti.Z, ti.X, ti.Y, CancellationToken.None);
            if (bmp is not null && !bmp.IsDisposed)
            {
                _tileBitmaps[ti] = bmp;
                InvalidatePaint();
            }
        }
        catch (Exception)
        {
            // Keep graticule fallback cleanly on offline / failed tile load.
        }
        finally
        {
            _pendingTiles.Remove(ti);
        }
    }

    // ---- Pointer & Keyboard Interaction ----
    private void OnPointerDown(PointerEvent e)
    {
        _panning = true;
        _panPointerId = e.PointerId;
        _panStart = e.Position;
        _panStartCenter = _center;
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnPointerMove(PointerEvent e)
    {
        if (_panning && e.PointerId == _panPointerId)
        {
            var (cx, cy) = GeoMapEngine.Project(_panStartCenter, _zoom);
            double nx = cx - (e.Position.X - _panStart.X);
            double ny = cy - (e.Position.Y - _panStart.Y);
            _center = GeoMapEngine.Unproject(nx, ny, _zoom);
            OnViewportChange?.Invoke(_center, _zoom);
            InvalidatePaint();
            return;
        }

        string? hovered = HitTestMarker(e.Position)?.Id;
        if (!string.Equals(_hoveredMarkerId, hovered, StringComparison.Ordinal))
        {
            _hoveredMarkerId = hovered;
            OnMarkerHover?.Invoke(hovered is not null ? FindMarkerById(hovered) : null);
            InvalidatePaint();
        }
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (!_panning || e.PointerId != _panPointerId) return;
        _panning = false;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);

        double dist = Math.Sqrt(Math.Pow(e.Position.X - _panStart.X, 2) + Math.Pow(e.Position.Y - _panStart.Y, 2));
        if (dist < 4.0)
        {
            // Check clusters/markers first
            for (int i = _lastClusters.Count - 1; i >= 0; i--)
            {
                var cl = _lastClusters[i];
                double dx = e.Position.X - cl.ScreenPoint.X;
                double dy = e.Position.Y - cl.ScreenPoint.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (cl.IsCluster && d <= 20.0)
                {
                    OnClusterClick?.Invoke(cl);
                    SetViewport(cl.Center, Math.Min(MaxZoom, _zoom + 2.0));
                    return;
                }
                if (!cl.IsCluster && d <= Math.Max(10.0, cl.Members[0].Radius + 4.0))
                {
                    OnMarkerClick?.Invoke(cl.Members[0]);
                    return;
                }
            }
            OnMapClick?.Invoke(GeoMapEngine.ScreenToLatLon(e.Position, _center, _zoom, _surfaceW, _surfaceH));
        }
    }

    private void OnPointerCancel(PointerEvent e)
    {
        if (_panning && e.PointerId == _panPointerId)
        {
            _panning = false;
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        }
    }

    private void OnWheel(WheelEvent e) => ZoomBy(e.DeltaY < 0 ? 0.5 : -0.5);

    private void OnKeyDown(KeyEvent e)
    {
        double panStep = 60.0;
        var (cx, cy) = GeoMapEngine.Project(_center, _zoom);
        switch (e.Key)
        {
            case "ArrowLeft": SetViewport(GeoMapEngine.Unproject(cx - panStep, cy, _zoom), _zoom); break;
            case "ArrowRight": SetViewport(GeoMapEngine.Unproject(cx + panStep, cy, _zoom), _zoom); break;
            case "ArrowUp": SetViewport(GeoMapEngine.Unproject(cx, cy - panStep, _zoom), _zoom); break;
            case "ArrowDown": SetViewport(GeoMapEngine.Unproject(cx, cy + panStep, _zoom), _zoom); break;
            case "+":
            case "=": ZoomBy(1.0); break;
            case "-": ZoomBy(-1.0); break;
            case "0": FitAll(); break;
        }
    }

    private GeoMarker? HitTestMarker(Point pt)
    {
        for (int i = _lastClusters.Count - 1; i >= 0; i--)
        {
            var cl = _lastClusters[i];
            if (cl.IsCluster) continue;
            var m = cl.Members[0];
            double dx = pt.X - cl.ScreenPoint.X;
            double dy = pt.Y - cl.ScreenPoint.Y;
            if (Math.Sqrt(dx * dx + dy * dy) <= m.Radius + 4.0) return m;
        }
        return null;
    }

    private GeoMarker? FindMarkerById(string id)
    {
        for (int i = 0; i < _lastClusters.Count; i++)
        {
            var members = _lastClusters[i].Members;
            for (int k = 0; k < members.Count; k++)
            {
                if (string.Equals(members[k].Id, id, StringComparison.Ordinal)) return members[k];
            }
        }
        return null;
    }

    private void InvalidatePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private sealed partial class GeoToolbarLeaf : Component
    {
        public required GeoMap Owner { get; set; }
        public required State<int> Version { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var left = new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap",
                Children =
                [
                    PlanningParts.ToolbarButton("−", () => Owner.ZoomBy(-1.0), ariaLabel: "Zoom out"),
                    new UIText(string.Create(CultureInfo.InvariantCulture, $"z{Owner._zoom:0.0}")) { Class = "text-xs font-medium tabular-nums text-secondary w-9 text-center" },
                    PlanningParts.ToolbarButton("+", () => Owner.ZoomBy(1.0), ariaLabel: "Zoom in"),
                    PlanningParts.ToolbarButton("Fit", Owner.FitAll, ArcIcons.Maximize2, ariaLabel: "Fit all features"),
                ],
            };

            var right = new Div { Class = "flex items-center gap-1.5 flex-wrap" };
            if (Owner.Layers is { Count: > 0 } layers)
            {
                for (int i = 0; i < layers.Count; i++)
                {
                    var layer = layers[i];
                    bool vis = Owner.IsLayerVisible(layer.Id);
                    right.Children.Add(PlanningParts.ToolbarButton(
                        layer.Name,
                        () => Owner.ToggleLayer(layer.Id),
                        vis ? ArcIcons.Eye : ArcIcons.EyeOff,
                        active: vis,
                        slot: "arc-geomap-layer-toggle"));
                }
            }

            return new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border bg-surface-raised px-3 py-2 flex-wrap",
                Children = [left, right],
            };
        }
    }
}
