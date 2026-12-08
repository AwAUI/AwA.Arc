using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.GradientMesh;

/// <summary>
/// Interactive linear-light mesh gradient surface control supporting <see cref="GradientMeshMode.Editor"/>
/// (draggable point handles, floating palette inspector, spread/grain/animate/randomize controls, CSS/PNG export)
/// and <see cref="GradientMeshMode.Background"/> (edge-to-edge live ambient mesh surface).
/// </summary>
public sealed partial class GradientMesh : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);

    private readonly State<int> _revision = new(0);
    private readonly State<int> _selectedIndex = new(0);
    private readonly Ref<Element> _surfaceRef = new();

    private List<GradientMeshPoint> _workingPoints = new();
    private Color _workingBaseColor = GradientMeshDefaults.DefaultBaseColor;
    private double _workingGrain = GradientMeshDefaults.DefaultGrain;
    private bool _workingAnimated;
    private bool _initialized;
    private int _draggingIndex = -1;
    private int _lastSchemeIndex = -1;
    private double _phase;
    private IDisposable? _timer;
    private TimeSpan _lastTime;
    private bool _hasLastTime;
    private Bitmap? _bitmap;

    public GradientMeshMode Mode { get; set; } = GradientMeshMode.Editor;
    public Color BaseColor { get; set; } = GradientMeshDefaults.DefaultBaseColor;
    public IReadOnlyList<GradientMeshPoint>? Points { get; set; }
    public IReadOnlyList<GradientMeshSwatch>? Palette { get; set; }
    public double Grain { get; set; } = GradientMeshDefaults.DefaultGrain;
    public bool IsAnimated { get; set; }
    public double Speed { get; set; } = GradientMeshDefaults.DefaultSpeed;
    public int MaxPoints { get; set; } = GradientMeshDefaults.DefaultMaxPoints;
    public float Width { get; set; } = 520f;
    public float Height { get; set; } = 320f;
    public Action<GradientMeshValue>? OnChanged { get; set; }
    public Action<GradientMeshExportFormat, string?, byte[]?>? OnExported { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        _bitmap?.Dispose();
        _bitmap = null;
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        _workingBaseColor = BaseColor;
        _workingGrain = Math.Clamp(Grain, 0.0, 1.0);
        _workingAnimated = IsAnimated;
        var src = Points is { Count: > 0 } ? Points : GradientMeshDefaults.CreateDefaultPoints();
        _workingPoints = new List<GradientMeshPoint>(src.Count);
        for (int i = 0; i < src.Count; i++) _workingPoints.Add(src[i].Clone());
    }

    /// <summary>Returns an immutable snapshot of the current mesh design.</summary>
    public GradientMeshValue GetSnapshot()
    {
        EnsureInitialized();
        var copy = new GradientMeshPoint[_workingPoints.Count];
        for (int i = 0; i < _workingPoints.Count; i++) copy[i] = _workingPoints[i].Clone();
        return new GradientMeshValue(_workingBaseColor, _workingGrain, _workingAnimated, copy);
    }

    /// <summary>Generates CSS reproducing the current mesh gradient, optional drift keyframes, and film grain.</summary>
    public string ExportCss()
    {
        EnsureInitialized();
        string css = GradientMeshExporter.GenerateCss(_workingBaseColor, _workingPoints, _workingGrain, _workingAnimated, Speed);
        OnExported?.Invoke(GradientMeshExportFormat.Css, css, null);
        return css;
    }

    /// <summary>Renders and encodes the current mesh gradient into a valid 24-bit RGB PNG byte array.</summary>
    public byte[] ExportPngBytes(int width = 800, int height = 500)
    {
        EnsureInitialized();
        var renderPts = BuildRenderPoints();
        byte[] bytes = GradientMeshExporter.EncodePng(width, height, _workingBaseColor, renderPts, (float)_workingGrain);
        OnExported?.Invoke(GradientMeshExportFormat.Png, null, bytes);
        return bytes;
    }

    /// <summary>Replaces the current mesh with a curated, OKLCH-jittered random composition.</summary>
    public void Randomize(Random? random = null)
    {
        EnsureInitialized();
        var (baseC, pts, grain, scheme) = GradientMeshDefaults.GenerateRandomDesign(MaxPoints, _lastSchemeIndex, Palette, random);
        _lastSchemeIndex = scheme;
        _workingBaseColor = baseC;
        _workingPoints = pts;
        _workingGrain = grain;
        _selectedIndex.Value = 0;
        BumpAndNotify();
    }

    /// <summary>Adds a color point at normalized (<paramref name="x"/>, <paramref name="y"/>) if under <see cref="MaxPoints"/>.</summary>
    public bool AddPoint(double x, double y, Color? color = null)
    {
        EnsureInitialized();
        int max = Math.Clamp(MaxPoints, GradientMeshDefaults.MinPoints, GradientMeshDefaults.DefaultMaxPoints);
        if (_workingPoints.Count >= max) return false;
        var palette = Palette is { Count: > 0 } ? Palette : GradientMeshDefaults.DefaultPalette;
        var c = color ?? palette[_workingPoints.Count % palette.Count].Color;
        _workingPoints.Add(new GradientMeshPoint(c, x, y, 0.56, GradientMeshDefaults.ResolveName(c, palette)));
        _selectedIndex.Value = _workingPoints.Count - 1;
        BumpAndNotify();
        return true;
    }

    /// <summary>Removes the point at <paramref name="index"/> when more than <see cref="GradientMeshDefaults.MinPoints"/> remain.</summary>
    public bool RemovePoint(int index)
    {
        EnsureInitialized();
        if (_workingPoints.Count <= GradientMeshDefaults.MinPoints || (uint)index >= (uint)_workingPoints.Count) return false;
        _workingPoints.RemoveAt(index);
        _selectedIndex.Value = Math.Clamp(_selectedIndex.Peek(), 0, _workingPoints.Count - 1);
        BumpAndNotify();
        return true;
    }

    protected override Node Build()
    {
        EnsureInitialized();
        _ = _revision.Value;
        var tokens = ArcThemeManager.Tokens;
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (_workingAnimated && fullMotion && Speed > 0) EnsureLoop();
        else StopLoop();

        float width = Math.Clamp(Width, 120f, 1600f);
        float height = Math.Clamp(Height, 90f, 1200f);
        bool isEditor = Mode == GradientMeshMode.Editor;
        int selected = Math.Clamp(_selectedIndex.Value, 0, Math.Max(0, _workingPoints.Count - 1));

        // Rasterize into reusable offscreen low-res mesh bitmap (crisp linear upscale is super fast and silk-smooth)
        int texW = Math.Clamp((int)(width * 0.45f), 96, 360);
        int texH = Math.Clamp((int)(height * 0.45f), 64, 240);
        if (_bitmap is null || _bitmap.IsDisposed || _bitmap.Width != texW || _bitmap.Height != texH)
        {
            _bitmap?.Dispose();
            _bitmap = new Bitmap(new PixelSize(texW, texH), PixelFormat.Rgba8888);
        }

        var renderPts = BuildRenderPoints();
        GradientMeshMath.RenderToBitmap(_bitmap, _workingBaseColor, renderPts, (float)_workingGrain);
        var bmp = _bitmap;

        var surface = new PaintSurface((dc, bounds) => DrawSurface(dc, bounds, bmp, renderPts, isEditor, selected, tokens))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = isEditor ? "block cursor-grab" : "block pointer-events-none",
            OnPointerDown = isEditor ? OnSurfaceDown : null,
            OnPointerMove = isEditor ? OnSurfaceMove : null,
            OnPointerUp = isEditor ? _ => _draggingIndex = -1 : null,
            OnPointerLeave = isEditor ? _ => _draggingIndex = -1 : null,
        };

        if (!isEditor)
        {
            var bgRoot = new Div
            {
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
                Children = [surface],
            };
            bgRoot.Attributes["data-slot"] = "arc-gradient-mesh";
            bgRoot.Attributes["data-mode"] = "background";
            bgRoot.Attributes["aria-hidden"] = "true";
            if (Rest is { Count: > 0 }) bgRoot.MergeAttributes(Rest);
            bgRoot.Class = TailwindMerge.Cn("relative overflow-hidden", bgRoot.Class.Text, Class);
            return bgRoot;
        }

        var palette = Palette is { Count: > 0 } ? Palette : GradientMeshDefaults.DefaultPalette;
        var selectedPt = _workingPoints.Count > 0 ? _workingPoints[selected] : null;

        var swatches = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        for (int i = 0; i < palette.Count; i++)
        {
            var sw = palette[i];
            bool activeSwatch = selectedPt is not null && GradientMeshDefaults.SameRgb(selectedPt.Color, sw.Color);
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "size-5 rounded-pill border transition-transform cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    activeSwatch ? "border-foreground scale-115" : "border-border-subtle hover:scale-110"),
                Style = "background-color: " + sw.Hex + ";",
                OnClick = _ =>
                {
                    if ((uint)selected < (uint)_workingPoints.Count)
                    {
                        _workingPoints[selected].Color = sw.Color;
                        _workingPoints[selected].Name = sw.Name;
                        BumpAndNotify();
                    }
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = sw.Name;
            swatches.Children.Add(btn);
        }

        var actions = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        actions.Children.Add(ActionPill(_workingAnimated ? "Pause" : "Animate", () =>
        {
            _workingAnimated = !_workingAnimated;
            BumpAndNotify();
        }));
        actions.Children.Add(ActionPill("Randomize", () => Randomize()));
        actions.Children.Add(ActionPill("+ Point", () => AddPoint(0.5, 0.5)));
        if (_workingPoints.Count > GradientMeshDefaults.MinPoints)
        {
            actions.Children.Add(ActionPill("Remove", () => RemovePoint(selected)));
        }
        actions.Children.Add(ActionPill("Export CSS", () => _ = ExportCss()));

        var inspector = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 mt-3 pt-2.5 border-t border-border-subtle",
            Children = [swatches, actions],
        };

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "relative overflow-hidden rounded-control border border-border-subtle",
                    Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
                    Children = [surface],
                },
                inspector,
            ],
        };
        root.Attributes["data-slot"] = "arc-gradient-mesh";
        root.Attributes["data-mode"] = "editor";
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("inline-flex flex-col rounded-panel border border-border bg-surface p-3 shadow-resting", root.Class.Text, Class);
        return root;
    }

    private static UIButton ActionPill(string label, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "rounded-control border border-border bg-surface-muted/70 px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private GradientMeshRenderPoint[] BuildRenderPoints()
    {
        var arr = new GradientMeshRenderPoint[_workingPoints.Count];
        double drift = _workingAnimated ? 1.0 : 0.0;
        for (int i = 0; i < _workingPoints.Count; i++)
        {
            var pt = _workingPoints[i];
            GradientMeshMath.EvaluateOrbit(i, _phase, drift, out double ox, out double oy, out double sc);
            arr[i] = GradientMeshRenderPoint.Create(
                GradientMeshPoint.ClampCoordinate(pt.X) + ox,
                GradientMeshPoint.ClampCoordinate(pt.Y) + oy,
                GradientMeshPoint.ClampSpread(pt.Spread) * sc,
                1.0,
                pt.Color);
        }
        return arr;
    }

    private void OnSurfaceDown(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.Left;
        float ly = e.Position.Y - rect.Top;

        int hit = -1;
        float bestDistSq = 22f * 22f;
        for (int i = 0; i < _workingPoints.Count; i++)
        {
            float px = (float)_workingPoints[i].X * rect.Width;
            float py = (float)_workingPoints[i].Y * rect.Height;
            float dx = lx - px, dy = ly - py;
            float d2 = dx * dx + dy * dy;
            if (d2 <= bestDistSq)
            {
                bestDistSq = d2;
                hit = i;
            }
        }

        if (hit >= 0)
        {
            _selectedIndex.Value = hit;
            _draggingIndex = hit;
        }
    }

    private void OnSurfaceMove(PointerEvent e)
    {
        if (_draggingIndex < 0 || _draggingIndex >= _workingPoints.Count || _surfaceRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f) rect = el.GetBoundingClientRect();
        double nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        _workingPoints[_draggingIndex].X = nx;
        _workingPoints[_draggingIndex].Y = ny;
        BumpAndNotify();
    }

    private void BumpAndNotify()
    {
        _revision.Value = _revision.Peek() + 1;
        OnChanged?.Invoke(GetSnapshot());
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastTime = clock.Now;
        _hasLastTime = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);
        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || !_workingAnimated || Root?.Clock is not { } clk) return;
            double dt = _hasLastTime ? (clk.Now - _lastTime).TotalSeconds : 0.033;
            _lastTime = clk.Now;
            _hasLastTime = true;
            if (dt <= 0.0005 || dt > 0.2) dt = 0.033;
            _phase = (_phase + dt * Math.Max(0.05, Speed) / GradientMeshDefaults.LoopSeconds) % 1.0;
            _revision.Value = _revision.Peek() + 1;
            ScheduleNext();
        }
        ScheduleNext();
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastTime = false;
    }

    private static void DrawSurface(
        DrawingContext dc,
        Rect bounds,
        Bitmap bitmap,
        GradientMeshRenderPoint[] renderPts,
        bool isEditor,
        int selectedIndex,
        ArcDesignTokens tokens)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        dc.DrawImage(bitmap, bounds, ImageSampling.Linear, 1f);

        if (!isEditor) return;
        for (int i = 0; i < renderPts.Length; i++)
        {
            var pt = renderPts[i];
            var c = new Point(bounds.Left + pt.X * bounds.Width, bounds.Top + pt.Y * bounds.Height);
            bool selected = i == selectedIndex;
            float r = selected ? 9f : 7f;
            dc.FillCircle(c, r + 2.5f, new Color(0f, 0f, 0f, 0.25f));
            dc.FillCircle(c, r + 1.5f, Color.White);
            dc.FillCircle(c, r - 1.5f, pt.Color);
            if (selected)
            {
                var ring = new PathBuilder();
                ring.AddCircle(c, r + 4.5f);
                dc.StrokePath(ring.ToPath(), tokens.FocusRing, new Stroke(2f));
            }
        }
    }
}
