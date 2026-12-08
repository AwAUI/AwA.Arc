using System;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Graphics3D;

/// <summary>
/// Interactive 3D scene viewport control for AwAUI rendering a <see cref="Scene"/> and <see cref="Camera"/>
/// through <see cref="SoftwareRenderer3D"/> (works in headless CI and software/GPU hosts alike),
/// with integrated <see cref="OrbitControls"/> pointer interaction and click raycasting (<see cref="OnPick"/>).
/// </summary>
public sealed partial class Viewport3D : Component
{
    private readonly State<int> _revision = new(0);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly SoftwareRenderer3D _renderer = new();
    private readonly Raycaster _raycaster = new();
    private Bitmap? _framebuffer;
    private int _paintVersion;
    private bool _dragging;
    private float _downX;
    private float _downY;

    public Scene? Scene { get; set; }
    public Camera? Camera { get; set; }
    public OrbitControls? Orbit { get; set; }
    public bool Wireframe { get; set; }
    public float Exposure { get; set; } = 1.0f;
    public ColorF? Background { get; set; }
    public float Width { get; set; } = 560f;
    public float Height { get; set; } = 360f;
    public float RenderScale { get; set; } = 0.5f;
    public Action<RayHit?>? OnPick { get; set; }
    public Action<SoftwareRenderStats>? OnRendered { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public SoftwareRenderStats LastStats { get; private set; }

    protected override void OnUnmount()
    {
        _framebuffer?.Dispose();
        _framebuffer = null;
    }

    public void RequestRender()
    {
        RenderFrame();
        if (_surfaceRef.Current is DrawingSurfaceElement surfaceEl)
        {
            surfaceEl.InvalidatePaint();
        }
        else
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    private void RenderFrame()
    {
        float width = Math.Clamp(Width, 120f, 2048f);
        float height = Math.Clamp(Height, 90f, 1536f);
        float scale = Math.Clamp(RenderScale, 0.25f, 1.0f);
        int fbW = Math.Clamp((int)MathF.Round(width * scale), 64, 1024);
        int fbH = Math.Clamp((int)MathF.Round(height * scale), 48, 768);

        if (Camera is PerspectiveCamera persp)
        {
            persp.Aspect = width / MathF.Max(1f, height);
        }

        if (_framebuffer is null || _framebuffer.IsDisposed || _framebuffer.Width != fbW || _framebuffer.Height != fbH)
        {
            _framebuffer?.Dispose();
            _framebuffer = new Bitmap(new PixelSize(fbW, fbH), PixelFormat.Rgba8888);
        }

        _renderer.Wireframe = Wireframe;
        _renderer.Exposure = Exposure;
        if (Background.HasValue) _renderer.ClearColor = Background.Value;

        if (Scene is not null && Camera is not null)
        {
            Orbit?.Update(1f / 60f);
            LastStats = _renderer.Render(Scene, Camera, _framebuffer);
            OnRendered?.Invoke(LastStats);
        }
    }

    /// <summary>Casts a ray at viewport-local pixel coordinates and returns the nearest hit, if any.</summary>
    public RayHit? Pick(float localX, float localY)
    {
        if (Scene is null || Camera is null) return null;
        float w = Math.Clamp(Width, 64f, 2048f);
        float h = Math.Clamp(Height, 64f, 2048f);
        _raycaster.SetFromCamera(localX, localY, w, h, Camera);
        return _raycaster.IntersectFirst(Scene, out var hit) ? hit : null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        float width = Math.Clamp(Width, 120f, 2048f);
        float height = Math.Clamp(Height, 90f, 1536f);

        RenderFrame();
        _paintVersion++;

        var surface = new DrawingSurface(ctx =>
        {
            var bmp = _framebuffer;
            if (bmp is { IsDisposed: false })
            {
                ctx.DrawingContext.DrawImage(bmp, ctx.ContentBox);
            }
        })
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            PaintVersion = _paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-grab select-none",
            OnPointerDown = OnSurfaceDown,
            OnPointerMove = OnSurfaceMove,
            OnPointerUp = OnSurfaceUp,
            OnWheel = OnSurfaceWheel,
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children = [surface],
        };
        root.Attributes["data-slot"] = "arc-viewport-3d";
        root.Attributes["data-triangles"] = LastStats.TrianglesDrawn.ToString(CultureInfo.InvariantCulture);
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("relative overflow-hidden rounded-control bg-black", root.Class.Text, Class);
        return root;
    }

    private (float X, float Y) ToLocal(PointerEvent e)
    {
        float lx = e.Position.X;
        float ly = e.Position.Y;
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            lx -= rect.Left;
            ly -= rect.Top;
        }
        return (lx, ly);
    }

    private void OnSurfaceDown(PointerEvent e)
    {
        var (lx, ly) = ToLocal(e);
        _dragging = true;
        _downX = lx;
        _downY = ly;
        Orbit?.PointerDown(1, lx, ly, PointerButton.Left);
    }

    private void OnSurfaceMove(PointerEvent e)
    {
        if (!_dragging || Orbit is null) return;
        var (lx, ly) = ToLocal(e);
        Orbit.PointerMove(1, lx, ly);
        Orbit.Update(1f / 60f);
        RequestRender();
    }

    private void OnSurfaceUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        var (lx, ly) = ToLocal(e);
        Orbit?.PointerUp(1);
        float dx = lx - _downX;
        float dy = ly - _downY;
        if (dx * dx + dy * dy <= 16f && OnPick is not null)
        {
            OnPick(Pick(lx, ly));
        }
    }

    private void OnSurfaceWheel(WheelEvent e)
    {
        if (Orbit is null) return;
        Orbit.Wheel(e.DeltaY, 0f, 0f);
        Orbit.Update(1f / 60f);
        RequestRender();
    }
}
