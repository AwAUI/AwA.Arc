using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Interop;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Video;

public enum VideoStretchMode
{
    Contain,
    Cover,
    Fill,
}

public enum VideoRenderPath
{
    None,
    GpuZeroCopy,
    CpuBitmap,
    Simulated,
}

/// <summary>
/// Video presentation surface powered by AwAUI <see cref="GpuViewport"/>.
/// Imports zero-copy hardware GPU frames (such as macOS <c>IOSurface</c> from <see cref="MacAvVideoBackend"/>)
/// directly into AwAUI's Metal compositor without native airspace, and gracefully falls back to
/// CPU <see cref="Bitmap"/> presentation for software/simulated backends and poster frames.
/// </summary>
public sealed partial class VideoSurface : Component
{
    private readonly State<int> _revision = new(0);
    private readonly Ref<Element> _viewportRef = new();
    private readonly Queue<(VideoFrameLease Lease, ImportedGpuTexture Texture)> _inFlightGpu = new();

    private GpuViewportElement? _viewportElement;
    private GpuSurface? _surface;
    private GpuInteropFeature? _interop;
    private IVideoPlayer? _subscribed;
    private long _lastSequence;
    private bool _posterPresented;

    public IVideoPlayer? Player { get; set; }
    public Bitmap? Poster { get; set; }
    public VideoStretchMode Stretch { get; set; } = VideoStretchMode.Contain;
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 360f;
    public Color Background { get; set; } = Color.Black;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public VideoRenderPath RenderPath { get; private set; }

    protected override void OnUnmount()
    {
        Unsubscribe();
        _surface?.Clear();
        ReleaseAllGpuFrames();
        _viewportElement = null;
        _surface = null;
        _interop = null;
    }

    private void SyncSubscription(IVideoPlayer? player)
    {
        if (ReferenceEquals(_subscribed, player))
        {
            UpdateFrameTarget(player);
            return;
        }

        Unsubscribe();
        _subscribed = player;
        _lastSequence = 0;
        _posterPresented = false;

        if (player is not null)
        {
            player.FrameReady += OnPlayerFrameReady;
            player.StateChanged += OnPlayerStateChanged;
            UpdateFrameTarget(player);
        }
    }

    private void UpdateFrameTarget(IVideoPlayer? player)
    {
        if (player is null) return;
        bool canZeroCopy = _interop is { IsAvailable: true }
            && SupportsIoSurface(_interop)
            && player.Backend.SupportedFrames.HasFlag(VideoFrameKinds.Gpu);
        var kinds = canZeroCopy
            ? VideoFrameKinds.Gpu | VideoFrameKinds.CpuBgra | VideoFrameKinds.CpuRgba
            : VideoFrameKinds.CpuRgba | VideoFrameKinds.CpuBgra;

        var preferred = new PixelSize(
            (int)Math.Clamp(Width, 64f, 1920f),
            (int)Math.Clamp(Height, 36f, 1080f));

        if (player.FrameTarget is null || player.FrameTarget.SupportedKinds != kinds || player.FrameTarget.PreferredSize != preferred)
        {
            player.FrameTarget = new VideoFrameTarget(preferred, kinds);
        }
    }

    private static bool SupportsIoSurface(GpuInteropFeature interop)
    {
        for (int i = 0; i < interop.SupportedHandleKinds.Count; i++)
        {
            if (interop.SupportedHandleKinds[i] == ExternalGpuHandleKind.IOSurface) return true;
        }
        return false;
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
        {
            _subscribed.FrameReady -= OnPlayerFrameReady;
            _subscribed.StateChanged -= OnPlayerStateChanged;
            _subscribed = null;
        }
    }

    private void OnPlayerStateChanged(object? sender, EventArgs e)
    {
        _revision.Value = _revision.Peek() + 1;
        RequestFrameUpdate();
    }

    private void OnPlayerFrameReady(object? sender, EventArgs e)
    {
        RequestFrameUpdate();
    }

    private void RequestFrameUpdate()
    {
        if (_viewportElement is { } el)
        {
            if (el.Root?.Host is not null)
            {
                el.RequestRender();
            }
            else if (_surface is { IsDisposed: false } s)
            {
                PresentCurrentFrame(s);
            }
        }
        else
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    private void OnInteropReady(GpuViewportReadyEventArgs e)
    {
        _viewportElement = e.Element;
        _surface = e.Surface;
        _interop = e.Interop;
        UpdateFrameTarget(Player);
        PresentCurrentFrame(e.Surface);
    }

    private void OnRenderTick(GpuViewportFrameEventArgs e)
    {
        _surface = e.Surface;
        PresentCurrentFrame(e.Surface);
    }

    private void OnContextLost()
    {
        ReleaseAllGpuFrames();
    }

    private void PresentCurrentFrame(GpuSurface surface)
    {
        if (surface.IsDisposed) return;

        var player = Player;
        if (player is not null && player.TryAcquireFrame(new VideoFrameRequest(TimeSpan.Zero, _lastSequence), out var lease) && lease is not null)
        {
            _lastSequence = lease.Sequence;
            _posterPresented = false;

            if (lease.IsGpu && lease.GpuHandle != 0 && _interop is { IsAvailable: true } interop && SupportsIoSurface(interop))
            {
                try
                {
                    var imported = interop.ImportTexture(new ExternalGpuTextureDesc
                    {
                        HandleKind = lease.GpuHandleKind,
                        Handle = lease.GpuHandle,
                        Width = lease.GpuSize.Width,
                        Height = lease.GpuSize.Height,
                        Format = lease.GpuFormat,
                        TopLeftOrigin = lease.TopLeftOrigin,
                        IsPremultiplied = true,
                        OwnsHandle = false,
                    });

                    surface.Present(imported);
                    _inFlightGpu.Enqueue((lease, imported));
                    // Retain up to 3 in-flight Metal frames before releasing older leases/textures.
                    while (_inFlightGpu.Count > 3)
                    {
                        var old = _inFlightGpu.Dequeue();
                        old.Texture.Dispose();
                        old.Lease.Dispose();
                    }

                    RenderPath = VideoRenderPath.GpuZeroCopy;
                    return;
                }
                catch
                {
                    lease.Dispose();
                }
            }
            else
            {
                using (lease)
                {
                    if (lease.CpuBitmap is { IsDisposed: false } bmp)
                    {
                        surface.PresentSoftwareFallback(bmp);
                        RenderPath = player.Backend.IsReal ? VideoRenderPath.CpuBitmap : VideoRenderPath.Simulated;
                        return;
                    }
                }
            }
        }

        // No decoded video frame yet: present poster bitmap if provided.
        if (Poster is { IsDisposed: false } poster && !_posterPresented)
        {
            _posterPresented = true;
            surface.PresentSoftwareFallback(poster);
        }
    }

    private void ReleaseAllGpuFrames()
    {
        while (_inFlightGpu.Count > 0)
        {
            var old = _inFlightGpu.Dequeue();
            old.Texture.Dispose();
            old.Lease.Dispose();
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var player = Player;
        SyncSubscription(player);

        float w = Math.Clamp(Width, 120f, 2560f);
        float h = Math.Clamp(Height, 80f, 1440f);
        string objectFit = Stretch switch
        {
            VideoStretchMode.Cover => "cover",
            VideoStretchMode.Fill => "fill",
            _ => "contain",
        };
        bool continuous = player?.State == VideoPlaybackState.Playing;

        if (_viewportElement is { Root.Host: null } && _surface is { IsDisposed: false } s)
        {
            PresentCurrentFrame(s);
        }

        var gpuViewport = new GpuViewport
        {
            Ref = _viewportRef,
            Width = w,
            Height = h,
            Sampling = ImageSampling.Linear,
            ContinuousRendering = continuous,
            OnInteropReady = OnInteropReady,
            OnRenderTick = OnRenderTick,
            OnContextLost = OnContextLost,
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0:0.##}px; height: {1:0.##}px; object-fit: {2};",
                w, h, objectFit),
            Class = "block h-full w-full",
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            Children = [gpuViewport],
        };
        root.Attributes["data-slot"] = "arc-video-surface";
        root.Attributes["data-render-path"] = RenderPath.ToString().ToLowerInvariant();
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
