using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;

namespace AwA.Arc.Video;

/// <summary>Base implementation of <see cref="IVideoPlayer"/> handling state, volume/rate clamping, and SynchronizationContext marshalling.</summary>
public abstract class VideoPlayerBase : IVideoPlayer
{
    private readonly SynchronizationContext? _syncContext = SynchronizationContext.Current;
    private double _volume = 1.0;
    private bool _isMuted;
    private bool _isLooping;
    private double _playbackRate = 1.0;
    private bool _disposed;

    protected VideoPlayerBase(IVideoBackend backend)
    {
        Backend = backend ?? throw new ArgumentNullException(nameof(backend));
    }

    public IVideoBackend Backend { get; }
    public VideoPlaybackState State { get; private set; } = VideoPlaybackState.Idle;
    public abstract TimeSpan Position { get; }
    public TimeSpan Duration { get; private set; } = TimeSpan.Zero;
    public PixelSize NaturalSize { get; private set; } = new(0, 0);
    public IReadOnlyList<VideoTimeRange> Buffered { get; protected set; } = [];
    public virtual bool IsSeekable => Duration > TimeSpan.Zero;
    public bool IsDisposed => _disposed;
    public VideoFrameTarget? FrameTarget { get; set; }

    public double Volume
    {
        get => _volume;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 1.0;
            if (Math.Abs(clamped - _volume) > 1e-6)
            {
                _volume = clamped;
                OnVolumeChanged(_volume, _isMuted);
            }
        }
    }

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (_isMuted != value)
            {
                _isMuted = value;
                OnVolumeChanged(_volume, _isMuted);
            }
        }
    }

    public bool IsLooping
    {
        get => _isLooping;
        set => _isLooping = value;
    }

    public double PlaybackRate
    {
        get => _playbackRate;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Clamp(value, 0.25, 4.0) : 1.0;
            if (Math.Abs(clamped - _playbackRate) > 1e-6)
            {
                _playbackRate = clamped;
                OnPlaybackRateChanged(_playbackRate);
            }
        }
    }

    public event EventHandler? StateChanged;
    public event EventHandler? PositionChanged;
    public event EventHandler? DurationChanged;
    public event EventHandler? NaturalSizeChanged;
    public event EventHandler? FrameReady;
    public event EventHandler<VideoErrorEventArgs>? Failed;

    public abstract Task LoadAsync(VideoSource source, CancellationToken cancellationToken = default);
    public abstract void Play();
    public abstract void Pause();
    public abstract void Seek(TimeSpan position, VideoSeekMode mode = VideoSeekMode.Accurate);
    public abstract bool TryAcquireFrame(in VideoFrameRequest request, out VideoFrameLease? lease);

    protected virtual void OnVolumeChanged(double volume, bool muted) { }
    protected virtual void OnPlaybackRateChanged(double rate) { }

    protected void SetState(VideoPlaybackState state)
    {
        if (State == state) return;
        State = state;
        Dispatch(() => StateChanged?.Invoke(this, EventArgs.Empty));
    }

    protected void SetDuration(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero) duration = TimeSpan.Zero;
        if (Duration == duration) return;
        Duration = duration;
        Buffered = duration > TimeSpan.Zero ? [new VideoTimeRange(TimeSpan.Zero, duration)] : [];
        Dispatch(() => DurationChanged?.Invoke(this, EventArgs.Empty));
    }

    protected void SetNaturalSize(PixelSize size)
    {
        if (NaturalSize == size) return;
        NaturalSize = size;
        Dispatch(() => NaturalSizeChanged?.Invoke(this, EventArgs.Empty));
    }

    protected void RaisePositionChanged() => Dispatch(() => PositionChanged?.Invoke(this, EventArgs.Empty));
    protected void RaiseFrameReady() => Dispatch(() => FrameReady?.Invoke(this, EventArgs.Empty));

    protected void Fail(VideoErrorKind kind, string message, Exception? exception = null)
    {
        SetState(VideoPlaybackState.Failed);
        Dispatch(() => Failed?.Invoke(this, new VideoErrorEventArgs(kind, message, exception)));
    }

    private void Dispatch(Action action)
    {
        if (_disposed) return;
        if (_syncContext is not null && SynchronizationContext.Current != _syncContext)
        {
            _syncContext.Post(static state => ((Action)state!)(), action);
        }
        else
        {
            action();
        }
    }

    protected virtual void Dispose(bool disposing) { }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
