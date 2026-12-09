using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Audio;

/// <summary>
/// Real audible macOS audio backend powered by Apple <c>AVFoundation.framework</c> (<c>AVAudioPlayer</c>)
/// using direct Objective-C runtime calls (NativeAOT-safe, zero reflection, zero temp files for memory buffers).
/// </summary>
public sealed class MacAvAudioBackend : IAudioBackend
{
    private static MacAvAudioBackend? s_instance;

    private MacAvAudioBackend() { }

    public string Name => "avfoundation";
    public bool IsAudible => true;

    public static MacAvAudioBackend? TryCreate()
    {
        if (!OperatingSystem.IsMacOS()) return null;
        if (!MacAudioObjC.EnsureLoaded()) return null;
        return s_instance ??= new MacAvAudioBackend();
    }

    public IAudioPlayer CreatePlayer() => new MacAvAudioPlayer();
}

internal sealed unsafe class MacAvAudioPlayer : AudioPlayerBase
{
    private readonly object _gate = new();
    private readonly Timer _pollTimer;
    private nint _avAudioPlayer;
    private TimeSpan _lastPosition;
    private bool _wasPlaying;

    public MacAvAudioPlayer()
    {
        _pollTimer = new Timer(_ => Poll(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public override TimeSpan Position
    {
        get
        {
            lock (_gate)
            {
                if (IsDisposed || _avAudioPlayer == 0) return _lastPosition;
                double sec = MacAudioObjC.SendDouble(_avAudioPlayer, MacAudioObjC.Sel("currentTime"));
                if (!double.IsFinite(sec) || sec < 0) sec = 0;
                var pos = TimeSpan.FromSeconds(sec);
                if (Duration > TimeSpan.Zero && pos > Duration) pos = Duration;
                _lastPosition = pos;
                return pos;
            }
        }
    }

    public override Task LoadAsync(AudioSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (IsDisposed) return Task.CompletedTask;
            StopPolling();
            ReleaseNativePlayer();
            _lastPosition = TimeSpan.Zero;
            _wasPlaying = false;
            SetState(AudioPlaybackState.Loading);

            nint pool = MacAudioObjC.objc_autoreleasePoolPush();
            try
            {
                nint player = 0;
                nint error = 0;

                if (source is BytesAudioSource bytes)
                {
                    var span = bytes.Data.Span;
                    if (span.IsEmpty)
                    {
                        Fail("Audio byte buffer is empty.");
                        return Task.CompletedTask;
                    }
                    fixed (byte* ptr = span)
                    {
                        nint nsData = MacAudioObjC.Send(
                            MacAudioObjC.Class("NSData"),
                            MacAudioObjC.Sel("dataWithBytes:length:"),
                            (nint)ptr,
                            (nint)span.Length);
                        nint alloc = MacAudioObjC.Send(MacAudioObjC.Class("AVAudioPlayer"), MacAudioObjC.Sel("alloc"));
                        player = MacAudioObjC.Send(alloc, MacAudioObjC.Sel("initWithData:error:"), nsData, (nint)(&error));
                    }
                }
                else if (source is UriAudioSource uriSrc)
                {
                    if (uriSrc.Uri.IsFile)
                    {
                        nint nsPath = MacAudioObjC.ToNSString(uriSrc.Uri.LocalPath);
                        nint nsUrl = MacAudioObjC.Send(MacAudioObjC.Class("NSURL"), MacAudioObjC.Sel("fileURLWithPath:"), nsPath);
                        nint alloc = MacAudioObjC.Send(MacAudioObjC.Class("AVAudioPlayer"), MacAudioObjC.Sel("alloc"));
                        player = MacAudioObjC.Send(alloc, MacAudioObjC.Sel("initWithContentsOfURL:error:"), nsUrl, (nint)(&error));
                    }
                    else
                    {
                        Fail($"AVAudioPlayer supports local files and memory buffers; remote URI '{uriSrc.Uri}' is not directly supported.");
                        return Task.CompletedTask;
                    }
                }

                if (player == 0)
                {
                    string errText = MacAudioObjC.DescribeError(error) ?? "Failed to initialize AVAudioPlayer.";
                    Fail(errText);
                    return Task.CompletedTask;
                }

                _avAudioPlayer = player;
                MacAudioObjC.SendVoidFloat(_avAudioPlayer, MacAudioObjC.Sel("setVolume:"), (float)EffectiveGain);
                MacAudioObjC.SendVoidLong(_avAudioPlayer, MacAudioObjC.Sel("setNumberOfLoops:"), IsLooping ? -1 : 0);
                MacAudioObjC.SendByte(_avAudioPlayer, MacAudioObjC.Sel("prepareToPlay"));

                double durSec = MacAudioObjC.SendDouble(_avAudioPlayer, MacAudioObjC.Sel("duration"));
                var dur = double.IsFinite(durSec) && durSec > 0 ? TimeSpan.FromSeconds(durSec) : TimeSpan.Zero;
                SetDuration(dur);
                SetState(AudioPlaybackState.Paused);
                RaisePositionChanged();
            }
            catch (Exception ex)
            {
                Fail(ex.Message, ex);
            }
            finally
            {
                MacAudioObjC.objc_autoreleasePoolPop(pool);
            }
        }

        return Task.CompletedTask;
    }

    public override void Play()
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0) return;
            if (State is AudioPlaybackState.Idle or AudioPlaybackState.Failed or AudioPlaybackState.Playing) return;

            if (State == AudioPlaybackState.Ended)
            {
                MacAudioObjC.SendVoidDouble(_avAudioPlayer, MacAudioObjC.Sel("setCurrentTime:"), 0.0);
                _lastPosition = TimeSpan.Zero;
            }

            MacAudioObjC.SendVoidFloat(_avAudioPlayer, MacAudioObjC.Sel("setVolume:"), (float)EffectiveGain);
            MacAudioObjC.SendVoidLong(_avAudioPlayer, MacAudioObjC.Sel("setNumberOfLoops:"), IsLooping ? -1 : 0);
            byte ok = MacAudioObjC.SendByte(_avAudioPlayer, MacAudioObjC.Sel("play"));
            if (ok != 0)
            {
                _wasPlaying = true;
                SetState(AudioPlaybackState.Playing);
                _pollTimer.Change(100, 100);
            }
        }
    }

    public override void Pause()
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0 || State != AudioPlaybackState.Playing) return;
            _wasPlaying = false;
            MacAudioObjC.SendVoid(_avAudioPlayer, MacAudioObjC.Sel("pause"));
            StopPolling();
            _ = Position;
            SetState(AudioPlaybackState.Paused);
            RaisePositionChanged();
        }
    }

    public override void Seek(TimeSpan position)
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0) return;
            if (State is AudioPlaybackState.Idle or AudioPlaybackState.Failed) return;

            var clamped = position < TimeSpan.Zero ? TimeSpan.Zero : (Duration > TimeSpan.Zero && position > Duration ? Duration : position);
            MacAudioObjC.SendVoidDouble(_avAudioPlayer, MacAudioObjC.Sel("setCurrentTime:"), clamped.TotalSeconds);
            _lastPosition = clamped;
            if (State == AudioPlaybackState.Ended && clamped < Duration)
            {
                SetState(AudioPlaybackState.Paused);
            }
            RaisePositionChanged();
        }
    }

    protected override void OnOutputGainChanged()
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0) return;
            MacAudioObjC.SendVoidFloat(_avAudioPlayer, MacAudioObjC.Sel("setVolume:"), (float)EffectiveGain);
        }
    }

    protected override void OnLoopingChanged()
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0) return;
            MacAudioObjC.SendVoidLong(_avAudioPlayer, MacAudioObjC.Sel("setNumberOfLoops:"), IsLooping ? -1 : 0);
        }
    }

    private void Poll()
    {
        lock (_gate)
        {
            if (IsDisposed || _avAudioPlayer == 0 || State != AudioPlaybackState.Playing)
            {
                StopPolling();
                return;
            }

            byte isPlaying = MacAudioObjC.SendByte(_avAudioPlayer, MacAudioObjC.Sel("isPlaying"));
            if (isPlaying == 0 && _wasPlaying)
            {
                _wasPlaying = false;
                StopPolling();
                _lastPosition = Duration;
                SetState(AudioPlaybackState.Ended);
                RaisePositionChanged();
                return;
            }

            RaisePositionChanged();
        }
    }

    private void StopPolling()
    {
        try { _pollTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch (ObjectDisposedException) { }
    }

    private void ReleaseNativePlayer()
    {
        if (_avAudioPlayer != 0)
        {
            MacAudioObjC.SendVoid(_avAudioPlayer, MacAudioObjC.Sel("stop"));
            MacAudioObjC.SendVoid(_avAudioPlayer, MacAudioObjC.Sel("release"));
            _avAudioPlayer = 0;
        }
    }

    protected override void Dispose(bool disposing)
    {
        lock (_gate)
        {
            StopPolling();
            ReleaseNativePlayer();
        }
        _pollTimer.Dispose();
    }
}

internal static unsafe class MacAudioObjC
{
    private const string LibObjC = "/usr/lib/libobjc.A.dylib";
    private const string LibSystem = "/usr/lib/libSystem.B.dylib";
    private const int RtldLazyGlobal = 0x1 | 0x8;

    private static readonly ConcurrentDictionary<string, nint> s_classes = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, nint> s_sels = new(StringComparer.Ordinal);
    private static readonly object s_gate = new();
    private static nint s_avfHandle;

    [DllImport(LibSystem, EntryPoint = "dlopen")] private static extern nint DlOpen(byte* path, int mode);
    [DllImport(LibObjC)] private static extern nint objc_getClass(byte* name);
    [DllImport(LibObjC)] private static extern nint sel_registerName(byte* name);
    [DllImport(LibObjC)] public static extern nint objc_autoreleasePoolPush();
    [DllImport(LibObjC)] public static extern void objc_autoreleasePoolPop(nint pool);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, nint a);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, nint a, nint b);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern nint Send(nint self, nint sel, byte* utf8);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoid(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidFloat(nint self, nint sel, float val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidDouble(nint self, nint sel, double val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern void SendVoidLong(nint self, nint sel, nint val);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] public static extern byte SendByte(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")] private static extern double SendDoubleArm64(nint self, nint sel);
    [DllImport(LibObjC, EntryPoint = "objc_msgSend_fpret")] private static extern double SendDoubleX64(nint self, nint sel);

    public static double SendDouble(nint self, nint sel)
        => RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? SendDoubleX64(self, sel)
            : SendDoubleArm64(self, sel);

    public static bool EnsureLoaded()
    {
        if (s_avfHandle != 0) return true;
        lock (s_gate)
        {
            if (s_avfHandle != 0) return true;
            var path = Encoding.UTF8.GetBytes("/System/Library/Frameworks/AVFoundation.framework/AVFoundation\0");
            fixed (byte* p = path) s_avfHandle = DlOpen(p, RtldLazyGlobal);
            return s_avfHandle != 0 && Class("AVAudioPlayer") != 0;
        }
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
