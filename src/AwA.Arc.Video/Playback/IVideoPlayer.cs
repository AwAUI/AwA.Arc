using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;

namespace AwA.Arc.Video;

public enum VideoPlaybackState
{
    Idle,
    Loading,
    Paused,
    Playing,
    Buffering,
    Ended,
    Failed,
}

public enum VideoErrorKind
{
    Aborted,
    Network,
    Decode,
    Unsupported,
    BackendUnavailable,
}

public enum VideoSeekMode
{
    Accurate,
    Fast,
}

public enum VideoSupport
{
    No,
    Maybe,
    Probably,
}

[Flags]
public enum VideoFrameKinds
{
    None = 0,
    CpuRgba = 1,
    CpuBgra = 2,
    Gpu = 4,
}

public readonly record struct VideoTimeRange(TimeSpan Start, TimeSpan End);

public sealed class VideoErrorEventArgs(VideoErrorKind kind, string message, Exception? exception = null) : EventArgs
{
    public VideoErrorKind Kind { get; } = kind;
    public string Message { get; } = message;
    public Exception? Exception { get; } = exception;
}

/// <summary>One video stream that can be loaded, played, paused, sought, and sampled for frames.</summary>
public interface IVideoPlayer : IDisposable
{
    IVideoBackend Backend { get; }
    VideoPlaybackState State { get; }
    TimeSpan Position { get; }
    TimeSpan Duration { get; }
    PixelSize NaturalSize { get; }
    IReadOnlyList<VideoTimeRange> Buffered { get; }
    bool IsSeekable { get; }
    double Volume { get; set; }
    bool IsMuted { get; set; }
    bool IsLooping { get; set; }
    double PlaybackRate { get; set; }
    VideoFrameTarget? FrameTarget { get; set; }

    Task LoadAsync(VideoSource source, CancellationToken cancellationToken = default);
    void Play();
    void Pause();
    void Seek(TimeSpan position, VideoSeekMode mode = VideoSeekMode.Accurate);
    bool TryAcquireFrame(in VideoFrameRequest request, out VideoFrameLease? lease);

    event EventHandler? StateChanged;
    event EventHandler? PositionChanged;
    event EventHandler? DurationChanged;
    event EventHandler? NaturalSizeChanged;
    event EventHandler? FrameReady;
    event EventHandler<VideoErrorEventArgs>? Failed;
}

/// <summary>Optional GPU timeline semaphore synchronization hook implemented by hardware video backends.</summary>
public interface IVideoTimelineSync
{
    bool TryGetTimelineSync(long gpuImageId, out string semaphoreDescriptor, out ulong waitValue, out ulong signalValue);
}

/// <summary>Optional embedded text track provider implemented by container-aware video backends.</summary>
public interface IVideoEmbeddedTextTracks
{
    IReadOnlyList<VideoTextTrack> EmbeddedTextTracks { get; }
    event EventHandler? EmbeddedTextTracksChanged;
}

/// <summary>Creates <see cref="IVideoPlayer"/> instances for one platform.</summary>
public interface IVideoBackend
{
    string Name { get; }
    bool IsReal { get; }
    VideoFrameKinds SupportedFrames { get; }
    VideoSupport CanPlayType(string mediaType);
    IVideoPlayer CreatePlayer();
}

/// <summary>Process-wide video backend registry; defaults to <see cref="SimulatedVideoBackend"/>.</summary>
public static class ArcVideo
{
    private static IVideoBackend s_backend = SimulatedVideoBackend.Instance;

    public static IVideoBackend Backend
    {
        get => s_backend;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, s_backend)) return;
            s_backend = value;
            BackendChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static event EventHandler? BackendChanged;

    public static IVideoPlayer CreatePlayer() => s_backend.CreatePlayer();

    /// <summary>
    /// Installs the best native hardware-decoded video backend available on the current OS (e.g. AVFoundation on macOS).
    /// Returns true if a real video backend was installed; otherwise keeps the current backend.
    /// </summary>
    public static bool UseNativeBackend()
    {
        if (OperatingSystem.IsMacOS() && MacAvVideoBackend.TryCreate() is { } mac)
        {
            Backend = mac;
            return true;
        }
        return s_backend.IsReal;
    }
}
