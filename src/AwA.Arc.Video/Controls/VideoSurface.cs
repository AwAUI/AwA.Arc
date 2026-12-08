using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Video;

public enum VideoStretchMode
{
    Contain,
    Cover,
    Fill,
}

/// <summary>
/// Video-only presentation surface rendering frames acquired from an <see cref="IVideoPlayer"/>
/// onto an AwAUI <see cref="DrawingSurface"/>, supporting letterbox/cover scaling and timeline synchronization hooks.
/// </summary>
public sealed partial class VideoSurface : Component
{
    private readonly State<int> _revision = new(0);
    private readonly Ref<Element> _surfaceRef = new();
    private IVideoPlayer? _subscribed;
    private long _lastSequence;
    private int _paintVersion;

    public IVideoPlayer? Player { get; set; }
    public VideoStretchMode Stretch { get; set; } = VideoStretchMode.Contain;
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 360f;
    public Color Background { get; set; } = Color.Black;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        Unsubscribe();
    }

    private void SyncSubscription(IVideoPlayer? player)
    {
        if (ReferenceEquals(_subscribed, player)) return;
        Unsubscribe();
        _subscribed = player;
        if (player is not null)
        {
            player.FrameReady += OnFrameReady;
            player.StateChanged += OnFrameReady;
            player.FrameTarget = new VideoFrameTarget(
                new PixelSize((int)Math.Clamp(Width, 64, 1280), (int)Math.Clamp(Height, 36, 720)),
                VideoFrameKinds.CpuRgba);
        }
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
        {
            _subscribed.FrameReady -= OnFrameReady;
            _subscribed.StateChanged -= OnFrameReady;
            _subscribed = null;
        }
    }

    private void OnFrameReady(object? sender, EventArgs e)
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surfaceEl)
        {
            surfaceEl.InvalidatePaint();
        }
        else
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var player = Player;
        SyncSubscription(player);

        float w = Math.Clamp(Width, 120f, 2560f);
        float h = Math.Clamp(Height, 80f, 1440f);
        var bg = Background;
        var stretch = Stretch;
        _paintVersion++;

        var surface = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            dc.FillRect(bounds, bg);
            if (player is null) return;
            if (!player.TryAcquireFrame(new VideoFrameRequest(TimeSpan.Zero, _lastSequence), out var lease) || lease is null)
            {
                return;
            }

            using (lease)
            {
                _lastSequence = lease.Sequence;
                if (lease.IsGpu && player is IVideoTimelineSync sync)
                {
                    sync.TryGetTimelineSync(lease.GpuImageId, out _, out _, out _);
                }

                if (lease.CpuBitmap is { IsDisposed: false } bmp)
                {
                    var dest = ComputeDestinationRect(bounds, bmp.Width, bmp.Height, stretch);
                    dc.DrawImage(bmp, dest);
                }
            }
        })
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            PaintVersion = _paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            Class = "block",
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            Children = [surface],
        };
        root.Attributes["data-slot"] = "arc-video-surface";
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("relative overflow-hidden bg-black", root.Class.Text, Class);
        return root;
    }

    internal static Rect ComputeDestinationRect(Rect bounds, int srcW, int srcH, VideoStretchMode stretch)
    {
        if (srcW <= 0 || srcH <= 0 || stretch == VideoStretchMode.Fill) return bounds;
        float scaleX = bounds.Width / srcW;
        float scaleY = bounds.Height / srcH;
        float scale = stretch == VideoStretchMode.Cover ? MathF.Max(scaleX, scaleY) : MathF.Min(scaleX, scaleY);
        float dw = srcW * scale;
        float dh = srcH * scale;
        float dx = bounds.Left + (bounds.Width - dw) * 0.5f;
        float dy = bounds.Top + (bounds.Height - dh) * 0.5f;
        return new Rect(dx, dy, dw, dh);
    }
}
