using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

namespace AwA.Arc.Audio;

/// <summary>
/// The default backend: players keep time with a clock and make no sound, so a player's UI works the same on every platform
/// (and in tests). The length comes from a WAVE file's header, else <see cref="SimulatedAudioBackend.FallbackDuration"/>.
/// </summary>
public sealed class SimulatedAudioBackend : IAudioBackend
{
    /// <summary>The shared instance.</summary>
    public static SimulatedAudioBackend Instance { get; } = new();

    /// <summary>The length reported for audio whose length cannot be read without decoding it.</summary>
    public static TimeSpan FallbackDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public string Name => "simulated";

    /// <inheritdoc />
    public bool IsAudible => false;

    /// <inheritdoc />
    public IAudioPlayer CreatePlayer() => new SimulatedAudioPlayer();
}

/// <summary>A silent <see cref="IAudioPlayer"/> driven by a stopwatch; reports the position every 250 ms while playing.</summary>
public sealed class SimulatedAudioPlayer : AudioPlayerBase
{
    private static readonly TimeSpan s_tick = TimeSpan.FromMilliseconds(250);
    private readonly Stopwatch _clock = new();
    private CancellationTokenSource? _tickCts;
    private TimeSpan _origin;

    /// <summary>Creates a player; events are raised on the current synchronization context.</summary>
    public SimulatedAudioPlayer()
    {
    }

    private async Task RunTickLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(s_tick, token).ConfigureAwait(false);
                OnTick();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <inheritdoc />
    public override TimeSpan Position
    {
        get
        {
            var position = _origin + _clock.Elapsed;
            if (Duration <= TimeSpan.Zero)
            {
                return TimeSpan.Zero;
            }
            if (IsLooping)
            {
                return TimeSpan.FromTicks(position.Ticks % Duration.Ticks);
            }
            return position < Duration ? position : Duration;
        }
    }

    /// <inheritdoc />
    public override Task LoadAsync(AudioSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();
        StopClock();
        _origin = TimeSpan.Zero;
        var duration = source is BytesAudioSource bytes ? WavFile.TryGetDuration(bytes.Data.Span) : null;
        SetDuration(duration ?? SimulatedAudioBackend.FallbackDuration);
        SetState(AudioPlaybackState.Paused);
        RaisePositionChanged();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override void Play()
    {
        if (State is AudioPlaybackState.Idle or AudioPlaybackState.Failed or AudioPlaybackState.Playing)
        {
            return;
        }
        if (State == AudioPlaybackState.Ended)
        {
            _origin = TimeSpan.Zero;
        }
        _clock.Restart();
        StopTickLoop();
        _tickCts = new CancellationTokenSource();
        _ = RunTickLoopAsync(_tickCts.Token);
        SetState(AudioPlaybackState.Playing);
    }

    /// <inheritdoc />
    public override void Pause()
    {
        if (State != AudioPlaybackState.Playing)
        {
            return;
        }
        _origin = Position;
        StopClock();
        SetState(AudioPlaybackState.Paused);
        RaisePositionChanged();
    }

    /// <inheritdoc />
    public override void Seek(TimeSpan position)
    {
        if (State is AudioPlaybackState.Idle or AudioPlaybackState.Failed)
        {
            return;
        }
        _origin = position < TimeSpan.Zero ? TimeSpan.Zero : position > Duration ? Duration : position;
        if (State == AudioPlaybackState.Playing)
        {
            _clock.Restart();
        }
        else if (State == AudioPlaybackState.Ended && _origin < Duration)
        {
            SetState(AudioPlaybackState.Paused);
        }
        RaisePositionChanged();
    }

    private void OnTick()
    {
        if (IsDisposed || State != AudioPlaybackState.Playing)
        {
            return;
        }
        if (!IsLooping && _origin + _clock.Elapsed >= Duration)
        {
            _origin = Duration;
            StopClock();
            SetState(AudioPlaybackState.Ended);
        }
        RaisePositionChanged();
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

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        StopTickLoop();
    }
}
