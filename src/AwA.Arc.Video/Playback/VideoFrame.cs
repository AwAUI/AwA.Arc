using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Interop;

namespace AwA.Arc.Video;

/// <summary>Target surface hints passed to an <see cref="IVideoPlayer"/>.</summary>
public sealed record VideoFrameTarget(
    PixelSize PreferredSize,
    VideoFrameKinds SupportedKinds = VideoFrameKinds.CpuRgba);

/// <summary>Parameters passed when acquiring the current frame from an <see cref="IVideoPlayer"/>.</summary>
public readonly record struct VideoFrameRequest(TimeSpan HostTime, long LastSequence = 0);

/// <summary>Leased decoded video frame owned until disposed.</summary>
public sealed class VideoFrameLease : IDisposable
{
    private Action? _onDispose;
    private bool _disposed;

    public VideoFrameLease(
        long sequence,
        TimeSpan presentationTime,
        Bitmap? cpuBitmap)
    {
        Sequence = sequence;
        PresentationTime = presentationTime;
        CpuBitmap = cpuBitmap;
        GpuFormat = ExternalGpuPixelFormat.Bgra8Unorm;
        TopLeftOrigin = true;
    }

    public VideoFrameLease(
        long sequence,
        TimeSpan presentationTime,
        Bitmap? cpuBitmap,
        long gpuImageId,
        Action? onDispose = null,
        ExternalGpuHandleKind gpuHandleKind = ExternalGpuHandleKind.None,
        nint gpuHandle = 0,
        PixelSize gpuSize = default,
        ExternalGpuPixelFormat gpuFormat = ExternalGpuPixelFormat.Bgra8Unorm,
        bool topLeftOrigin = true)
    {
        Sequence = sequence;
        PresentationTime = presentationTime;
        CpuBitmap = cpuBitmap;
        if (gpuImageId != 0)
        {
            GpuImageId = gpuImageId;
        }
        else
        {
            GpuImageId = (long)gpuHandle;
        }
        GpuHandleKind = gpuHandleKind;
        GpuHandle = gpuHandle;
        GpuSize = gpuSize;
        GpuFormat = gpuFormat;
        TopLeftOrigin = topLeftOrigin;
        _onDispose = onDispose;
    }

    public long Sequence { get; }
    public TimeSpan PresentationTime { get; }
    public Bitmap? CpuBitmap { get; }
    public long GpuImageId { get; }
    public ExternalGpuHandleKind GpuHandleKind { get; }
    public nint GpuHandle { get; }
    public PixelSize GpuSize { get; }
    public ExternalGpuPixelFormat GpuFormat { get; }
    public bool TopLeftOrigin { get; }
    public bool IsGpu => GpuImageId != 0 || (GpuHandle != 0 && GpuHandleKind != ExternalGpuHandleKind.None);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _onDispose?.Invoke();
        _onDispose = null;
    }
}
