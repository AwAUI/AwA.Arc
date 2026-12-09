using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Interop;

namespace AwA.Arc.Video;

/// <summary>
/// Real hardware-decoded macOS video backend powered by Apple <c>AVFoundation</c> (<c>AVPlayer</c> +
/// <c>AVPlayerItemVideoOutput</c> + <c>AVAssetImageGenerator</c>) and <c>CoreVideo</c> (<c>CVPixelBuffer</c> / <c>IOSurface</c>).
/// Delivers zero-copy <c>IOSurface</c> frames for Metal compositing during playback without native airspace,
/// plus instant accurate frame decoding while paused/scrubbing and CPU BGRA bitmap readback for software/headless rendering.
/// </summary>
public sealed class MacAvVideoBackend : IVideoBackend
{
    private static MacAvVideoBackend? s_instance;

    private MacAvVideoBackend() { }

    public string Name => "avfoundation";
    public bool IsReal => true;
    public VideoFrameKinds SupportedFrames => VideoFrameKinds.Gpu | VideoFrameKinds.CpuBgra;

    public static MacAvVideoBackend? TryCreate()
    {
        if (!OperatingSystem.IsMacOS()) return null;
        if (!MacVideoObjC.EnsureLoaded()) return null;
        return s_instance ??= new MacAvVideoBackend();
    }

    public VideoSupport CanPlayType(string mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType)) return VideoSupport.No;
        string lower = mediaType.ToLowerInvariant();
        if (lower.Contains("mp4") || lower.Contains("quicktime") || lower.Contains("m4v") || lower.Contains("avc1") || lower.Contains("hvc1"))
        {
            return VideoSupport.Probably;
        }
        if (lower.Contains("webm") || lower.Contains("vp9") || lower.Contains("ogg"))
        {
            return VideoSupport.No;
        }
        return lower.StartsWith("video/", StringComparison.Ordinal) ? VideoSupport.Maybe : VideoSupport.No;
    }

    public IVideoPlayer CreatePlayer() => new MacAvVideoPlayer(this);
}

internal sealed unsafe class MacAvVideoPlayer : VideoPlayerBase
{
    private const long AvPlayerItemStatusReadyToPlay = 1;
    private const long AvPlayerItemStatusFailed = 2;
    private const long AvPlayerTimeControlPaused = 0;
    private const uint CvPixelFormat32Bgra = 0x42475241; // 'BGRA'
    private const ulong CvPixelBufferLockReadOnly = 1;
    // kCGImageAlphaPremultipliedFirst (2) | kCGBitmapByteOrder32Little (2 << 12 = 8192) => BGRA8888 premultiplied
    private const uint CgBitmapInfoBgraPremul = 2u | (2u << 12);

    private readonly object _gate = new();
    private readonly Timer _pollTimer;

    private nint _player;
    private nint _asset;
    private nint _item;
    private nint _videoOutput;
    private nint _imageGenerator;
    private nint _latestPixelBuffer;
    private Bitmap? _cpuBitmap;
    private string? _tempFile;

    private long _sequence;
    private bool _playingRequested;
    private bool _ready;
    private TimeSpan _lastPosition;
    private TimeSpan _lastStillTime = TimeSpan.MinValue;
    private int _loadGeneration;

    public MacAvVideoPlayer(IVideoBackend backend)
        : base(backend)
    {
        nint pool = MacVideoObjC.objc_autoreleasePoolPush();
        try
        {
            _player = MacVideoObjC.Send(MacVideoObjC.Send(MacVideoObjC.Class("AVPlayer"), MacVideoObjC.Sel("alloc")), MacVideoObjC.Sel("init"));
        }
        finally
        {
            MacVideoObjC.objc_autoreleasePoolPop(pool);
        }

        _pollTimer = new Timer(_ => PollTick(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public override TimeSpan Position
    {
        get
        {
            lock (_gate)
            {
                if (IsDisposed || _player == 0 || _item == 0) return _lastPosition;
                if (_playingRequested)
                {
                    var ct = MacVideoObjC.SendCMTime(_player, MacVideoObjC.Sel("currentTime"));
                    if (ct.IsNumeric)
                    {
                        var pos = ct.ToTimeSpan();
                        if (Duration > TimeSpan.Zero && pos > Duration) pos = Duration;
                        _lastPosition = pos;
                    }
                }
                return _lastPosition;
            }
        }
    }

    public override async Task LoadAsync(VideoSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();

        int gen;
        bool hasLocalAssetMetadata = false;

        lock (_gate)
        {
            if (IsDisposed) return;
            gen = ++_loadGeneration;
            StopPolling();
            _playingRequested = false;
            _ready = false;
            _lastPosition = TimeSpan.Zero;
            _lastStillTime = TimeSpan.MinValue;
            ReleaseCurrentItemLocked();
            SetState(VideoPlaybackState.Loading);

            nint pool = MacVideoObjC.objc_autoreleasePoolPush();
            try
            {
                nint nsUrl = ResolveUrlLocked(source);
                if (nsUrl == 0)
                {
                    Fail(VideoErrorKind.Unsupported, $"Cannot resolve video source '{source.DisplayName}'.");
                    return;
                }

                nint asset = MacVideoObjC.Send(MacVideoObjC.Class("AVURLAsset"), MacVideoObjC.Sel("URLAssetWithURL:options:"), nsUrl, 0);
                nint item = MacVideoObjC.Send(MacVideoObjC.Class("AVPlayerItem"), MacVideoObjC.Sel("playerItemWithAsset:"), asset);
                if (asset == 0 || item == 0)
                {
                    Fail(VideoErrorKind.Decode, "AVPlayerItem creation failed.");
                    return;
                }

                // Configure BGRA + IOSurface-backed pixel buffers for zero-copy Metal presentation.
                nint fmtNum = MacVideoObjC.SendUInt(MacVideoObjC.Class("NSNumber"), MacVideoObjC.Sel("numberWithUnsignedInt:"), CvPixelFormat32Bgra);
                nint emptyDict = MacVideoObjC.Send(MacVideoObjC.Class("NSDictionary"), MacVideoObjC.Sel("dictionary"));
                nint attrs = MacVideoObjC.Send(MacVideoObjC.Class("NSMutableDictionary"), MacVideoObjC.Sel("dictionary"));
                MacVideoObjC.SendVoid(attrs, MacVideoObjC.Sel("setObject:forKey:"), fmtNum, MacVideoObjC.ToNSString("PixelFormatType"));
                MacVideoObjC.SendVoid(attrs, MacVideoObjC.Sel("setObject:forKey:"), emptyDict, MacVideoObjC.ToNSString("IOSurfaceProperties"));

                nint outputAlloc = MacVideoObjC.Send(MacVideoObjC.Class("AVPlayerItemVideoOutput"), MacVideoObjC.Sel("alloc"));
                nint output = MacVideoObjC.Send(outputAlloc, MacVideoObjC.Sel("initWithPixelBufferAttributes:"), attrs);
                if (output != 0)
                {
                    MacVideoObjC.SendVoid(item, MacVideoObjC.Sel("addOutput:"), output);
                }

                nint generator = MacVideoObjC.Send(MacVideoObjC.Class("AVAssetImageGenerator"), MacVideoObjC.Sel("assetImageGeneratorWithAsset:"), asset);
                if (generator != 0)
                {
                    MacVideoObjC.Retain(generator);
                    MacVideoObjC.SendVoidBool(generator, MacVideoObjC.Sel("setAppliesPreferredTrackTransform:"), 1);
                    MacVideoObjC.SendVoidSingleCMTime(generator, MacVideoObjC.Sel("setRequestedTimeToleranceBefore:"), CMTime.Zero);
                    MacVideoObjC.SendVoidSingleCMTime(generator, MacVideoObjC.Sel("setRequestedTimeToleranceAfter:"), CMTime.Zero);
                }

                MacVideoObjC.Retain(asset);
                MacVideoObjC.Retain(item);
                _asset = asset;
                _item = item;
                _videoOutput = output;
                _imageGenerator = generator;

                // Read local asset duration & natural video track dimensions immediately (no RunLoop required).
                var assetDur = MacVideoObjC.SendCMTime(asset, MacVideoObjC.Sel("duration")).ToTimeSpan();
                if (assetDur > TimeSpan.Zero)
                {
                    SetDuration(assetDur);
                    hasLocalAssetMetadata = true;
                }

                nint tracks = MacVideoObjC.Send(asset, MacVideoObjC.Sel("tracksWithMediaType:"), MacVideoObjC.ToNSString("vide"));
                if (tracks != 0 && MacVideoObjC.SendLong(tracks, MacVideoObjC.Sel("count")) > 0)
                {
                    nint videoTrack = MacVideoObjC.SendLongArg(tracks, MacVideoObjC.Sel("objectAtIndex:"), 0);
                    if (videoTrack != 0)
                    {
                        var sz = MacVideoObjC.SendCGSize(videoTrack, MacVideoObjC.Sel("naturalSize"));
                        if (sz.Width > 0 && sz.Height > 0)
                        {
                            SetNaturalSize(new PixelSize((int)Math.Round(sz.Width), (int)Math.Round(sz.Height)));
                        }
                    }
                }

                MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("replaceCurrentItemWithPlayerItem:"), item);
                MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setVolume:"), (float)(IsMuted ? 0.0 : Volume));
                MacVideoObjC.SendVoidBool(_player, MacVideoObjC.Sel("setMuted:"), IsMuted ? (byte)1 : (byte)0);
            }
            catch (Exception ex)
            {
                Fail(VideoErrorKind.Decode, ex.Message, ex);
                return;
            }
            finally
            {
                MacVideoObjC.objc_autoreleasePoolPop(pool);
            }
        }

        // Wait briefly for AVPlayerItem readiness (finishes in ~50-100ms when Cocoa main RunLoop is active).
        int maxAttempts = hasLocalAssetMetadata ? 12 : 160;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            bool readyNow = false;
            bool failed = false;
            string? errMsg = null;

            lock (_gate)
            {
                if (IsDisposed || gen != _loadGeneration || _item == 0) return;
                long status = MacVideoObjC.SendLong(_item, MacVideoObjC.Sel("status"));
                if (status == AvPlayerItemStatusReadyToPlay)
                {
                    var dur = MacVideoObjC.SendCMTime(_item, MacVideoObjC.Sel("duration")).ToTimeSpan();
                    var sz = MacVideoObjC.SendCGSize(_item, MacVideoObjC.Sel("presentationSize"));
                    if (dur > TimeSpan.Zero) SetDuration(dur);
                    if (sz.Width > 0 && sz.Height > 0)
                    {
                        SetNaturalSize(new PixelSize((int)Math.Round(sz.Width), (int)Math.Round(sz.Height)));
                    }
                    readyNow = true;
                }
                else if (status == AvPlayerItemStatusFailed)
                {
                    nint pool = MacVideoObjC.objc_autoreleasePoolPush();
                    try
                    {
                        nint err = MacVideoObjC.Send(_item, MacVideoObjC.Sel("error"));
                        errMsg = MacVideoObjC.DescribeError(err) ?? "AVPlayerItem failed to load.";
                    }
                    finally
                    {
                        MacVideoObjC.objc_autoreleasePoolPop(pool);
                    }
                    failed = true;
                }
            }

            if (failed)
            {
                Fail(VideoErrorKind.Decode, errMsg ?? "Video failed to load.");
                return;
            }

            if (readyNow)
            {
                break;
            }

            await Task.Delay(25, cancellationToken).ConfigureAwait(false);
        }

        lock (_gate)
        {
            if (IsDisposed || gen != _loadGeneration || _item == 0) return;
            if (Duration <= TimeSpan.Zero && !hasLocalAssetMetadata)
            {
                Fail(VideoErrorKind.Network, "Timed out waiting for AVPlayerItem to become ready.");
                return;
            }

            _ready = true;
            SetState(VideoPlaybackState.Paused);
            RaisePositionChanged();
            RaiseFrameReady();
        }
    }

    public override void Play()
    {
        lock (_gate)
        {
            if (IsDisposed || _player == 0 || !_ready) return;
            if (State == VideoPlaybackState.Ended)
            {
                MacVideoObjC.SendVoidCMTime(_player, MacVideoObjC.Sel("seekToTime:toleranceBefore:toleranceAfter:"), CMTime.Zero, CMTime.Zero, CMTime.Zero);
                _lastPosition = TimeSpan.Zero;
            }

            _playingRequested = true;
            MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setVolume:"), (float)(IsMuted ? 0.0 : Volume));
            MacVideoObjC.SendVoidBool(_player, MacVideoObjC.Sel("setMuted:"), IsMuted ? (byte)1 : (byte)0);
            MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("play"));
            if (Math.Abs(PlaybackRate - 1.0) > 0.001)
            {
                MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setRate:"), (float)PlaybackRate);
            }
            SetState(VideoPlaybackState.Playing);
            _pollTimer.Change(40, 40);
        }
    }

    public override void Pause()
    {
        lock (_gate)
        {
            if (IsDisposed || _player == 0 || State != VideoPlaybackState.Playing) return;
            var pos = MacVideoObjC.SendCMTime(_player, MacVideoObjC.Sel("currentTime")).ToTimeSpan();
            if (Duration > TimeSpan.Zero && pos > Duration) pos = Duration;
            _lastPosition = pos;
            _playingRequested = false;
            MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("pause"));
            StopPolling();
            PullLatestPixelBufferLocked(forceCurrentItemTime: true);
            SetState(VideoPlaybackState.Paused);
            RaisePositionChanged();
            RaiseFrameReady();
        }
    }

    public override void Seek(TimeSpan position, VideoSeekMode mode = VideoSeekMode.Accurate)
    {
        lock (_gate)
        {
            if (IsDisposed || _player == 0 || !_ready) return;
            var clamped = position < TimeSpan.Zero ? TimeSpan.Zero : (Duration > TimeSpan.Zero && position > Duration ? Duration : position);
            var target = CMTime.FromTimeSpan(clamped);
            var tol = mode == VideoSeekMode.Fast ? CMTime.FromTimeSpan(TimeSpan.FromMilliseconds(250)) : CMTime.Zero;
            MacVideoObjC.SendVoidCMTime(_player, MacVideoObjC.Sel("seekToTime:toleranceBefore:toleranceAfter:"), target, tol, tol);
            _lastPosition = clamped;
            _lastStillTime = TimeSpan.MinValue;
            // Clear stale playback buffer so paused scrub renders the exact sought frame immediately.
            if (!_playingRequested && _latestPixelBuffer != 0)
            {
                MacVideoObjC.CVPixelBufferRelease(_latestPixelBuffer);
                _latestPixelBuffer = 0;
            }
            if (State == VideoPlaybackState.Ended && clamped < Duration)
            {
                SetState(VideoPlaybackState.Paused);
            }
            _sequence++;
            RaisePositionChanged();
            RaiseFrameReady();
        }
    }

    protected override void OnVolumeChanged(double volume, bool muted)
    {
        lock (_gate)
        {
            if (IsDisposed || _player == 0) return;
            MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setVolume:"), (float)(muted ? 0.0 : volume));
            MacVideoObjC.SendVoidBool(_player, MacVideoObjC.Sel("setMuted:"), muted ? (byte)1 : (byte)0);
        }
    }

    protected override void OnPlaybackRateChanged(double rate)
    {
        lock (_gate)
        {
            if (IsDisposed || _player == 0 || !_playingRequested) return;
            MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setRate:"), (float)rate);
        }
    }

    public override bool TryAcquireFrame(in VideoFrameRequest request, out VideoFrameLease? lease)
    {
        lock (_gate)
        {
            lease = null;
            if (IsDisposed || !_ready || _item == 0) return false;

            PullLatestPixelBufferLocked(forceCurrentItemTime: !_playingRequested);
            nint pb = _latestPixelBuffer;
            var pos = _lastPosition;

            if (pb != 0)
            {
                bool preferGpu = (FrameTarget?.SupportedKinds ?? VideoFrameKinds.CpuRgba).HasFlag(VideoFrameKinds.Gpu);
                if (preferGpu)
                {
                    nint ioSurface = MacVideoObjC.CVPixelBufferGetIOSurface(pb);
                    if (ioSurface != 0)
                    {
                        int w = (int)MacVideoObjC.CVPixelBufferGetWidth(pb);
                        int h = (int)MacVideoObjC.CVPixelBufferGetHeight(pb);
                        if (w > 0 && h > 0)
                        {
                            MacVideoObjC.CVPixelBufferRetain(pb);
                            nint retainedPb = pb;
                            lease = new VideoFrameLease(
                                _sequence,
                                pos,
                                cpuBitmap: null,
                                gpuImageId: (long)ioSurface,
                                onDispose: () => MacVideoObjC.CVPixelBufferRelease(retainedPb),
                                gpuHandleKind: ExternalGpuHandleKind.IOSurface,
                                gpuHandle: ioSurface,
                                gpuSize: new PixelSize(w, h),
                                gpuFormat: ExternalGpuPixelFormat.Bgra8Unorm,
                                topLeftOrigin: true);
                            return true;
                        }
                    }
                }

                if (CopyPixelBufferToBitmapLocked(pb))
                {
                    lease = new VideoFrameLease(_sequence, pos, _cpuBitmap);
                    return true;
                }
            }

            // Paused / initial / headless frame decode via AVAssetImageGenerator (works without main RunLoop).
            if (DecodeStillFrameAtPositionLocked(pos))
            {
                lease = new VideoFrameLease(_sequence, pos, _cpuBitmap);
                return true;
            }

            return false;
        }
    }

    private bool CopyPixelBufferToBitmapLocked(nint pb)
    {
        if (MacVideoObjC.CVPixelBufferLockBaseAddress(pb, CvPixelBufferLockReadOnly) != 0)
        {
            return false;
        }
        try
        {
            int w = (int)MacVideoObjC.CVPixelBufferGetWidth(pb);
            int h = (int)MacVideoObjC.CVPixelBufferGetHeight(pb);
            nint srcBase = MacVideoObjC.CVPixelBufferGetBaseAddress(pb);
            int srcStride = (int)MacVideoObjC.CVPixelBufferGetBytesPerRow(pb);
            if (w <= 0 || h <= 0 || srcBase == 0) return false;

            EnsureCpuBitmapLocked(w, h);
            int rowBytes = w * 4;
            for (int y = 0; y < h; y++)
            {
                var dst = _cpuBitmap!.GetRow(y);
                var src = new ReadOnlySpan<byte>((byte*)srcBase + (long)y * srcStride, rowBytes);
                src.CopyTo(dst);
            }
            _cpuBitmap!.Invalidate();
            return true;
        }
        finally
        {
            MacVideoObjC.CVPixelBufferUnlockBaseAddress(pb, CvPixelBufferLockReadOnly);
        }
    }

    private bool DecodeStillFrameAtPositionLocked(TimeSpan position)
    {
        if (_imageGenerator == 0) return false;
        if (_cpuBitmap is { IsDisposed: false } && Math.Abs((position - _lastStillTime).TotalMilliseconds) < 15.0)
        {
            return true;
        }

        nint pool = MacVideoObjC.objc_autoreleasePoolPush();
        try
        {
            var reqTime = CMTime.FromTimeSpan(position);
            CMTime actualTime = default;
            nint error = 0;
            nint cgImage = MacVideoObjC.SendCopyCgImage(
                _imageGenerator,
                MacVideoObjC.Sel("copyCGImageAtTime:actualTime:error:"),
                reqTime,
                &actualTime,
                &error);
            if (cgImage == 0) return false;

            try
            {
                int w = (int)MacVideoObjC.CGImageGetWidth(cgImage);
                int h = (int)MacVideoObjC.CGImageGetHeight(cgImage);
                if (w <= 0 || h <= 0) return false;

                EnsureCpuBitmapLocked(w, h);
                nint colorSpace = MacVideoObjC.CGColorSpaceCreateDeviceRGB();
                if (colorSpace == 0) return false;
                try
                {
                    nint ctx = MacVideoObjC.CGBitmapContextCreate(
                        _cpuBitmap!.Address,
                        (nuint)w,
                        (nuint)h,
                        8,
                        (nuint)_cpuBitmap.RowBytes,
                        colorSpace,
                        CgBitmapInfoBgraPremul);
                    if (ctx == 0) return false;
                    try
                    {
                        MacVideoObjC.CGContextDrawImage(ctx, new CGRect(0, 0, w, h), cgImage);
                    }
                    finally
                    {
                        MacVideoObjC.CGContextRelease(ctx);
                    }
                }
                finally
                {
                    MacVideoObjC.CGColorSpaceRelease(colorSpace);
                }

                GC.KeepAlive(_cpuBitmap);
                _cpuBitmap!.Invalidate();
                _lastStillTime = position;
                _sequence++;
                return true;
            }
            finally
            {
                MacVideoObjC.CGImageRelease(cgImage);
            }
        }
        finally
        {
            MacVideoObjC.objc_autoreleasePoolPop(pool);
        }
    }

    private void EnsureCpuBitmapLocked(int w, int h)
    {
        if (_cpuBitmap is null || _cpuBitmap.IsDisposed || _cpuBitmap.Width != w || _cpuBitmap.Height != h)
        {
            _cpuBitmap?.Dispose();
            _cpuBitmap = new Bitmap(new PixelSize(w, h), PixelFormat.Bgra8888);
        }
    }

    private bool PullLatestPixelBufferLocked(bool forceCurrentItemTime)
    {
        if (_videoOutput == 0 || _item == 0) return false;

        CMTime targetTime;
        if (!forceCurrentItemTime && _playingRequested)
        {
            double hostTime = MacVideoObjC.CACurrentMediaTime();
            targetTime = MacVideoObjC.SendCMTimeFromDouble(_videoOutput, MacVideoObjC.Sel("itemTimeForHostTime:"), hostTime);
        }
        else
        {
            targetTime = MacVideoObjC.SendCMTime(_item, MacVideoObjC.Sel("currentTime"));
        }

        if (!targetTime.IsNumeric)
        {
            targetTime = MacVideoObjC.SendCMTime(_item, MacVideoObjC.Sel("currentTime"));
        }

        if (!targetTime.IsNumeric) return false;

        byte hasNew = MacVideoObjC.SendByteWithCMTime(_videoOutput, MacVideoObjC.Sel("hasNewPixelBufferForItemTime:"), targetTime);
        if (hasNew == 0 && _latestPixelBuffer != 0)
        {
            return false;
        }

        CMTime displayTime = default;
        nint pb = MacVideoObjC.SendCopyPixelBuffer(_videoOutput, MacVideoObjC.Sel("copyPixelBufferForItemTime:itemTimeForDisplay:"), targetTime, &displayTime);
        if (pb == 0) return false;

        if (_latestPixelBuffer != 0)
        {
            MacVideoObjC.CVPixelBufferRelease(_latestPixelBuffer);
        }
        _latestPixelBuffer = pb;
        _sequence++;
        if (displayTime.IsNumeric)
        {
            _lastPosition = displayTime.ToTimeSpan();
        }
        return true;
    }

    private void PollTick()
    {
        bool raisePos = false;
        bool raiseFrame = false;

        lock (_gate)
        {
            if (IsDisposed || !_ready || _player == 0 || _item == 0)
            {
                StopPolling();
                return;
            }

            if (_playingRequested)
            {
                var pos = MacVideoObjC.SendCMTime(_player, MacVideoObjC.Sel("currentTime")).ToTimeSpan();
                if (Duration > TimeSpan.Zero && pos > Duration) pos = Duration;
                if (Math.Abs((pos - _lastPosition).TotalMilliseconds) >= 30)
                {
                    _lastPosition = pos;
                    raisePos = true;
                }

                if (PullLatestPixelBufferLocked(forceCurrentItemTime: false))
                {
                    raiseFrame = true;
                }

                long tcStatus = MacVideoObjC.SendLong(_player, MacVideoObjC.Sel("timeControlStatus"));
                if (tcStatus == AvPlayerTimeControlPaused && Duration > TimeSpan.Zero && pos >= Duration - TimeSpan.FromMilliseconds(80))
                {
                    if (IsLooping)
                    {
                        MacVideoObjC.SendVoidCMTime(_player, MacVideoObjC.Sel("seekToTime:toleranceBefore:toleranceAfter:"), CMTime.Zero, CMTime.Zero, CMTime.Zero);
                        MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("play"));
                        if (Math.Abs(PlaybackRate - 1.0) > 0.001)
                        {
                            MacVideoObjC.SendVoidFloat(_player, MacVideoObjC.Sel("setRate:"), (float)PlaybackRate);
                        }
                        _lastPosition = TimeSpan.Zero;
                        raisePos = true;
                    }
                    else
                    {
                        _playingRequested = false;
                        StopPolling();
                        _lastPosition = Duration;
                        SetState(VideoPlaybackState.Ended);
                        raisePos = true;
                    }
                }
            }
            else
            {
                StopPolling();
            }
        }

        if (raisePos) RaisePositionChanged();
        if (raiseFrame) RaiseFrameReady();
    }

    private nint ResolveUrlLocked(VideoSource source)
    {
        if (source is UriVideoSource uriSrc)
        {
            if (uriSrc.Uri.IsFile)
            {
                return MacVideoObjC.Send(MacVideoObjC.Class("NSURL"), MacVideoObjC.Sel("fileURLWithPath:"), MacVideoObjC.ToNSString(uriSrc.Uri.LocalPath));
            }
            return MacVideoObjC.Send(MacVideoObjC.Class("NSURL"), MacVideoObjC.Sel("URLWithString:"), MacVideoObjC.ToNSString(uriSrc.Uri.AbsoluteUri));
        }

        if (source is BytesVideoSource bytesSrc)
        {
            string ext = bytesSrc.MediaType.Contains("webm", StringComparison.OrdinalIgnoreCase) ? ".webm" : ".mp4";
            string tempPath = Path.Combine(Path.GetTempPath(), $"awa-arc-video-{Guid.NewGuid():N}{ext}");
            File.WriteAllBytes(tempPath, bytesSrc.Data.ToArray());
            _tempFile = tempPath;
            return MacVideoObjC.Send(MacVideoObjC.Class("NSURL"), MacVideoObjC.Sel("fileURLWithPath:"), MacVideoObjC.ToNSString(tempPath));
        }

        return 0;
    }

    private void StopPolling()
    {
        try { _pollTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch (ObjectDisposedException) { }
    }

    private void ReleaseCurrentItemLocked()
    {
        if (_latestPixelBuffer != 0)
        {
            MacVideoObjC.CVPixelBufferRelease(_latestPixelBuffer);
            _latestPixelBuffer = 0;
        }
        if (_imageGenerator != 0)
        {
            MacVideoObjC.Release(_imageGenerator);
            _imageGenerator = 0;
        }
        if (_item != 0 && _videoOutput != 0)
        {
            MacVideoObjC.SendVoid(_item, MacVideoObjC.Sel("removeOutput:"), _videoOutput);
        }
        if (_videoOutput != 0)
        {
            MacVideoObjC.Release(_videoOutput);
            _videoOutput = 0;
        }
        if (_item != 0)
        {
            MacVideoObjC.Release(_item);
            _item = 0;
        }
        if (_asset != 0)
        {
            MacVideoObjC.Release(_asset);
            _asset = 0;
        }
        if (_tempFile is not null)
        {
            try { File.Delete(_tempFile); } catch { }
            _tempFile = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        lock (_gate)
        {
            StopPolling();
            if (_player != 0)
            {
                MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("pause"));
                MacVideoObjC.SendVoid(_player, MacVideoObjC.Sel("replaceCurrentItemWithPlayerItem:"), 0);
            }
            ReleaseCurrentItemLocked();
            if (_player != 0)
            {
                MacVideoObjC.Release(_player);
                _player = 0;
            }
            _cpuBitmap?.Dispose();
            _cpuBitmap = null;
        }
        _pollTimer.Dispose();
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct CMTime
{
    public const uint FlagValid = 1u << 0;
    public const uint FlagPositiveInfinity = 1u << 2;
    public const uint FlagNegativeInfinity = 1u << 3;
    public const uint FlagIndefinite = 1u << 4;

    public long Value;
    public int Timescale;
    public uint Flags;
    public long Epoch;

    public bool IsNumeric => (Flags & FlagValid) != 0 && (Flags & (FlagPositiveInfinity | FlagNegativeInfinity | FlagIndefinite)) == 0 && Timescale > 0;

    public static CMTime Zero => new() { Value = 0, Timescale = 600, Flags = FlagValid, Epoch = 0 };

    public static CMTime FromTimeSpan(TimeSpan ts)
    {
        double sec = ts <= TimeSpan.Zero ? 0.0 : ts.TotalSeconds;
        return new CMTime { Value = (long)Math.Round(sec * 600.0), Timescale = 600, Flags = FlagValid, Epoch = 0 };
    }

    public TimeSpan ToTimeSpan()
    {
        if (!IsNumeric) return TimeSpan.Zero;
        double sec = (double)Value / Timescale;
        return double.IsFinite(sec) && sec > 0 ? TimeSpan.FromSeconds(sec) : TimeSpan.Zero;
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct CGPoint { public double X, Y; }

[StructLayout(LayoutKind.Sequential)]
internal struct CGSize { public double Width, Height; }

[StructLayout(LayoutKind.Sequential)]
internal struct CGRect
{
    public CGPoint Origin;
    public CGSize Size;

    public CGRect(double x, double y, double w, double h)
    {
        Origin = new CGPoint { X = x, Y = y };
        Size = new CGSize { Width = w, Height = h };
    }
}

internal static unsafe class MacVideoObjC
{
    private const string LibObjC = "/usr/lib/libobjc.A.dylib";
    private const string LibSystem = "/usr/lib/libSystem.B.dylib";
    private const string CoreVideoPath = "/System/Library/Frameworks/CoreVideo.framework/CoreVideo";
    private const string CoreGraphicsPath = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string QuartzCorePath = "/System/Library/Frameworks/QuartzCore.framework/QuartzCore";
    private const int RtldLazyGlobal = 0x1 | 0x8;

    private static readonly ConcurrentDictionary<string, nint> s_classes = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, nint> s_sels = new(StringComparer.Ordinal);
    private static readonly object s_gate = new();
    private static bool s_loaded;

    [DllImport(LibSystem, EntryPoint = "dlopen")] private static extern nint DlOpen(byte* path, int mode);
    [DllImport(LibObjC)] private static extern nint objc_getClass(byte* name);
    [DllImport(LibObjC)] private static extern nint sel_registerName(byte* name);
    [DllImport(LibObjC)] public static extern nint objc_autoreleasePoolPush();
    [DllImport(LibObjC)] public static extern void objc_autoreleasePoolPop(nint pool);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, nint a);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, nint a, nint b);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, byte* utf8);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint SendUInt(nint self, nint sel, uint val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint SendLongArg(nint self, nint sel, nint index);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoid(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoid(nint self, nint sel, nint a);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoid(nint self, nint sel, nint a, nint b);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidFloat(nint self, nint sel, float val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidBool(nint self, nint sel, byte val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidSingleCMTime(nint self, nint sel, CMTime t);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidCMTime(nint self, nint sel, CMTime t, CMTime tolBefore, CMTime tolAfter);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern long SendLong(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern byte SendByteWithCMTime(nint self, nint sel, CMTime t);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint SendCopyPixelBuffer(nint self, nint sel, CMTime t, CMTime* outDisplayTime);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint SendCopyCgImage(nint self, nint sel, CMTime t, CMTime* outActualTime, nint* outError);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern CGSize SendCGSize(nint self, nint sel);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] private static extern CMTime SendCMTimeArm64(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend_stret")] private static extern void SendCMTimeX64(out CMTime result, nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] private static extern CMTime SendCMTimeDoubleArm64(nint self, nint sel, double val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend_stret")] private static extern void SendCMTimeDoubleX64(out CMTime result, nint self, nint sel, double val);

    [DllImport(QuartzCorePath)] public static extern double CACurrentMediaTime();
    [DllImport(CoreVideoPath)] public static extern nint CVPixelBufferGetIOSurface(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern nint CVPixelBufferRetain(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern void CVPixelBufferRelease(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern int CVPixelBufferLockBaseAddress(nint pixelBuffer, ulong flags);
    [DllImport(CoreVideoPath)] public static extern int CVPixelBufferUnlockBaseAddress(nint pixelBuffer, ulong flags);
    [DllImport(CoreVideoPath)] public static extern nint CVPixelBufferGetBaseAddress(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern nuint CVPixelBufferGetWidth(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern nuint CVPixelBufferGetHeight(nint pixelBuffer);
    [DllImport(CoreVideoPath)] public static extern nuint CVPixelBufferGetBytesPerRow(nint pixelBuffer);

    [DllImport(CoreGraphicsPath)] public static extern nuint CGImageGetWidth(nint image);
    [DllImport(CoreGraphicsPath)] public static extern nuint CGImageGetHeight(nint image);
    [DllImport(CoreGraphicsPath)] public static extern void CGImageRelease(nint image);
    [DllImport(CoreGraphicsPath)] public static extern nint CGColorSpaceCreateDeviceRGB();
    [DllImport(CoreGraphicsPath)] public static extern void CGColorSpaceRelease(nint colorSpace);
    [DllImport(CoreGraphicsPath)] public static extern nint CGBitmapContextCreate(nint data, nuint width, nuint height, nuint bitsPerComponent, nuint bytesPerRow, nint space, uint bitmapInfo);
    [DllImport(CoreGraphicsPath)] public static extern void CGContextDrawImage(nint context, CGRect rect, nint image);
    [DllImport(CoreGraphicsPath)] public static extern void CGContextRelease(nint context);

    public static CMTime SendCMTime(nint self, nint sel)
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            SendCMTimeX64(out var res, self, sel);
            return res;
        }
        return SendCMTimeArm64(self, sel);
    }

    public static CMTime SendCMTimeFromDouble(nint self, nint sel, double val)
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            SendCMTimeDoubleX64(out var res, self, sel, val);
            return res;
        }
        return SendCMTimeDoubleArm64(self, sel, val);
    }

    public static void Retain(nint obj) { if (obj != 0) Send(obj, Sel("retain")); }
    public static void Release(nint obj) { if (obj != 0) SendVoid(obj, Sel("release")); }

    public static bool EnsureLoaded()
    {
        if (s_loaded) return true;
        lock (s_gate)
        {
            if (s_loaded) return true;
            nint cm = LoadPath("/System/Library/Frameworks/CoreMedia.framework/CoreMedia");
            nint cv = LoadPath(CoreVideoPath);
            nint cg = LoadPath(CoreGraphicsPath);
            nint qc = LoadPath(QuartzCorePath);
            nint av = LoadPath("/System/Library/Frameworks/AVFoundation.framework/AVFoundation");
            s_loaded = cm != 0 && cv != 0 && cg != 0 && qc != 0 && av != 0
                && Class("AVPlayer") != 0 && Class("AVPlayerItemVideoOutput") != 0;
            return s_loaded;
        }
    }

    private static nint LoadPath(string path)
    {
        var bytes = Encoding.UTF8.GetBytes(path + "\0");
        fixed (byte* p = bytes) return DlOpen(p, RtldLazyGlobal);
    }

    public static nint Class(string name) => s_classes.GetOrAdd(name, static n =>
    {
        var bytes = Encoding.UTF8.GetBytes(n + "\0");
        fixed (byte* p = bytes) return objc_getClass(p);
    });

    public static nint Sel(string name) => s_sels.GetOrAdd(name, static n =>
    {
        var bytes = Encoding.UTF8.GetBytes(n + "\0");
        fixed (byte* p = bytes) return sel_registerName(p);
    });

    public static nint ToNSString(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        fixed (byte* p = bytes) return Send(Class("NSString"), Sel("stringWithUTF8String:"), p);
    }

    public static string? DescribeError(nint nsError)
    {
        if (nsError == 0) return null;
        nint desc = Send(nsError, Sel("localizedDescription"));
        if (desc == 0) return null;
        nint utf8 = Send(desc, Sel("UTF8String"));
        return utf8 != 0 ? Marshal.PtrToStringUTF8(utf8) : null;
    }
}
