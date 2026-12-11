using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Video;

/// <summary>
/// Default pure-managed simulated video backend generating animated SMPTE-style test frames
/// and advancing playback with a deterministic clock so VideoSurface and VideoPlayer run identically in CI.
/// </summary>
public sealed class SimulatedVideoBackend : IVideoBackend
{
    public static SimulatedVideoBackend Instance { get; } = new();
    public static TimeSpan DefaultDuration { get; set; } = TimeSpan.FromSeconds(60);
    public static PixelSize DefaultNaturalSize { get; set; } = new(640, 360);

    public string Name => "simulated";
    public bool IsReal => false;
    public VideoFrameKinds SupportedFrames => VideoFrameKinds.CpuRgba;

    public VideoSupport CanPlayType(string mediaType)
        => !string.IsNullOrWhiteSpace(mediaType) && mediaType.StartsWith("video/", StringComparison.OrdinalIgnoreCase)
            ? VideoSupport.Maybe
            : VideoSupport.No;

    public IVideoPlayer CreatePlayer() => new SimulatedVideoPlayer(this);
}

public sealed class SimulatedVideoPlayer : VideoPlayerBase, IVideoTimelineSync
{
    private readonly Stopwatch _clock = new();
    private CancellationTokenSource? _tickCts;
    private TimeSpan _origin;
    private long _sequence;
    private Bitmap? _frameBitmap;

    public SimulatedVideoPlayer(IVideoBackend? backend = null)
        : base(ResolveBackend(backend))
    {
    }

    private static IVideoBackend ResolveBackend(IVideoBackend? backend)
        => backend ?? SimulatedVideoBackend.Instance;

    private async Task RunTickLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(100, token).ConfigureAwait(false);
                OnTick();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public override TimeSpan Position
    {
        get
        {
            var elapsed = TimeSpan.FromTicks((long)(_clock.Elapsed.Ticks * PlaybackRate));
            var pos = _origin + elapsed;
            if (Duration <= TimeSpan.Zero) return TimeSpan.Zero;
            if (IsLooping) return TimeSpan.FromTicks(pos.Ticks % Duration.Ticks);
            return pos < Duration ? pos : Duration;
        }
    }

    public override Task LoadAsync(VideoSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();
        StopClock();
        _origin = TimeSpan.Zero;
        SetNaturalSize(SimulatedVideoBackend.DefaultNaturalSize);
        SetDuration(SimulatedVideoBackend.DefaultDuration);
        SetState(VideoPlaybackState.Paused);
        _sequence++;
        RaisePositionChanged();
        RaiseFrameReady();
        return Task.CompletedTask;
    }

    public override void Play()
    {
        if (State is VideoPlaybackState.Idle or VideoPlaybackState.Failed or VideoPlaybackState.Playing) return;
        if (State == VideoPlaybackState.Ended) _origin = TimeSpan.Zero;
        _clock.Restart();
        StopTickLoop();
        _tickCts = new CancellationTokenSource();
        _ = RunTickLoopAsync(_tickCts.Token);
        SetState(VideoPlaybackState.Playing);
    }

    public override void Pause()
    {
        if (State != VideoPlaybackState.Playing) return;
        _origin = Position;
        StopClock();
        SetState(VideoPlaybackState.Paused);
        RaisePositionChanged();
    }

    public override void Seek(TimeSpan position, VideoSeekMode mode = VideoSeekMode.Accurate)
    {
        if (State is VideoPlaybackState.Idle or VideoPlaybackState.Failed) return;
        _origin = position < TimeSpan.Zero ? TimeSpan.Zero : position > Duration ? Duration : position;
        if (State == VideoPlaybackState.Playing) _clock.Restart();
        else if (State == VideoPlaybackState.Ended && _origin < Duration) SetState(VideoPlaybackState.Paused);
        _sequence++;
        RaisePositionChanged();
        RaiseFrameReady();
    }

    public override bool TryAcquireFrame(in VideoFrameRequest request, out VideoFrameLease? lease)
    {
        if (State is VideoPlaybackState.Idle or VideoPlaybackState.Failed)
        {
            lease = null;
            return false;
        }

        int w = FrameTarget?.PreferredSize.Width is > 32 and <= 1280 ? FrameTarget.PreferredSize.Width : 320;
        int h = FrameTarget?.PreferredSize.Height is > 32 and <= 720 ? FrameTarget.PreferredSize.Height : 180;
        if (_frameBitmap is null || _frameBitmap.IsDisposed || _frameBitmap.Width != w || _frameBitmap.Height != h)
        {
            _frameBitmap?.Dispose();
            _frameBitmap = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);
        }

        var pos = Position;
        double frac = Duration.TotalSeconds > 0 ? Math.Clamp(pos.TotalSeconds / Duration.TotalSeconds, 0.0, 1.0) : 0.0;
        RenderSimulatedFrame(_frameBitmap, frac);
        long seq = Math.Max(_sequence, request.LastSequence + 1);
        _sequence = seq;
        lease = new VideoFrameLease(seq, pos, _frameBitmap);
        return true;
    }

    public bool TryGetTimelineSync(long gpuImageId, out string semaphoreDescriptor, out ulong waitValue, out ulong signalValue)
    {
        semaphoreDescriptor = string.Empty;
        waitValue = 0;
        signalValue = 0;
        return false;
    }

    private void OnTick()
    {
        if (IsDisposed || State != VideoPlaybackState.Playing) return;
        if (!IsLooping && Position >= Duration)
        {
            _origin = Duration;
            StopClock();
            SetState(VideoPlaybackState.Ended);
        }
        _sequence++;
        RaisePositionChanged();
        RaiseFrameReady();
    }

    private void StopTickLoop()
    {
        var cts = Interlocked.Exchange(ref _tickCts, null);
        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void StopClock()
    {
        _clock.Reset();
        StopTickLoop();
    }

    private static void RenderSimulatedFrame(Bitmap bmp, double progress)
    {
        (byte R, byte G, byte B)[] bars =
        [
            (220, 220, 220),
            (234, 198, 48),
            (46, 204, 214),
            (54, 196, 108),
            (186, 86, 224),
            (224, 68, 76),
            (58, 114, 232),
        ];

        int w = bmp.Width;
        int h = bmp.Height;
        int barH = (int)(h * 0.72);
        int markerX = (int)(progress * Math.Max(1, w - 16));

        for (int y = 0; y < h; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < w; x++)
            {
                byte r, g, b;
                if (y < barH)
                {
                    int band = Math.Clamp(x * bars.Length / w, 0, bars.Length - 1);
                    (r, g, b) = bars[band];
                }
                else
                {
                    r = 22; g = 24; b = 30;
                    if (y >= barH + 10 && y < barH + 22 && x >= markerX && x < markerX + 16)
                    {
                        r = 250; g = 250; b = 250;
                    }
                }

                int i = x * 4;
                row[i] = r;
                row[i + 1] = g;
                row[i + 2] = b;
                row[i + 3] = 255;
            }
        }
        bmp.Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        StopTickLoop();
        _frameBitmap?.Dispose();
        _frameBitmap = null;
    }
}
