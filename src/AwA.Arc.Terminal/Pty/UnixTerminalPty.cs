using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace AwA.Arc.Terminal;

/// <summary>
/// Native POSIX pseudo-terminal host for macOS (<c>libSystem.dylib</c>) and Linux (<c>libc</c> / <c>libutil.so.1</c>).
/// Built on <c>openpty</c> + <c>posix_spawn</c> (<c>POSIX_SPAWN_SETSID</c>) so multithreaded .NET host locks
/// can never deadlock across <c>fork()</c>. 100% safe C# (no <c>unsafe</c> blocks) and NativeAOT/Trim-safe.
/// </summary>
internal sealed class UnixTerminalPty : ITerminalPty
{
    private const string MacLibSystem = "libSystem.dylib";
    private const string LinuxLibC = "libc";
    private const string LinuxLibUtil = "libutil.so.1";

    private const int ReadBufferSize = 4096;
    private const int PostExitDrainIdleTimeoutMs = 250;
    private const int GracefulKillWaitMs = 500;
    private const int ForceKillWaitMs = 2000;

    private const int SpawnStructBufferBytes = 512;
    private const int SigSetBufferBytes = 128;
    private const int SigInfoBufferBytes = 256;
    private const int TermiosBufferBytes = 128;

    private const int F_GETFD = 1;
    private const int F_SETFD = 2;
    private const int F_GETFL = 3;
    private const int F_SETFL = 4;
    private const int FD_CLOEXEC = 1;

    private const int O_RDWR = 0x0002;
    private static int O_NONBLOCK => OperatingSystem.IsMacOS() ? 0x0004 : 0x0800;

    internal static ulong TIOCSWINSZ => OperatingSystem.IsMacOS() ? 0x80087467UL : 0x5414UL;
    internal static ulong TIOCSCTTY => OperatingSystem.IsMacOS() ? 0x20007461UL : 0x540EUL;

    private const short POLLIN = 0x0001;
    private const short POLLOUT = 0x0004;
    private const short POLLERR = 0x0008;
    private const short POLLHUP = 0x0010;
    private const short POLLNVAL = 0x0020;

    private const int EINTR = 4;
    private const int EIO = 5;
    private const int EBADF = 9;
    private const int EPIPE = 32;
    private static int EAGAIN => OperatingSystem.IsMacOS() ? 35 : 11;
    private static int ENOSYS => OperatingSystem.IsMacOS() ? 78 : 38;

    private const int SIGHUP = 1;
    private const int SIGKILL = 9;
    private const int SIGTERM = 15;

    private const int WNOHANG = 1;
    private const int P_PID = 1;
    private const int WEXITED = 0x4;
    private static int WNOWAIT => OperatingSystem.IsMacOS() ? 0x20 : 0x01000000;

    private const int X_OK = 1;
    private const uint IUTF8 = 0x4000;
    private const int TCSANOW = 0;

    private const short PosixSpawnSetSigDef = 0x0004;
    private const short PosixSpawnSetSigMask = 0x0008;
    private const short MacPosixSpawnSetSid = 0x0400;
    private const short MacPosixSpawnCloexecDefault = 0x4000;
    private const short LinuxPosixSpawnSetSid = 0x0080;

    [StructLayout(LayoutKind.Sequential)]
    private struct Winsize
    {
        public ushort Row;
        public ushort Col;
        public ushort XPixel;
        public ushort YPixel;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PollFd
    {
        public int Fd;
        public short Events;
        public short Revents;
    }

    private readonly Lock _stateLock = new();
    private readonly Lock _fdLock = new();
    private readonly Lock _writeLock = new();
    private readonly PollFd[] _writePollFds = new PollFd[2];
    private readonly Lock _processSignalLock = new();

    private readonly ManualResetEventSlim _readerDone = new(false);
    private readonly ManualResetEventSlim _reapedEvent = new(false);

    private int _columns;
    private int _rows;
    private readonly int _childPid;
    private bool _hasExited;
    private int? _exitCode;
    private bool _processReaped;

    private int _masterFd;
    private int _slaveFd;
    private int _wakeReadFd;
    private int _wakeWriteFd;
    private bool _fdsClosed;

    private int _childExitedFlag;
    private int _exitedEventRaised;
    private int _shutdownRequested;
    private int _disposed;
    private int _activeThreads = 2;

    private readonly Thread _readerThread;
    private readonly Thread _monitorThread;

    private UnixTerminalPty(
        int columns,
        int rows,
        int childPid,
        int masterFd,
        int slaveFd,
        int wakeReadFd,
        int wakeWriteFd,
        EventHandler<byte[]>? initialOutputHandler,
        EventHandler<int>? initialExitedHandler)
    {
        _columns = columns;
        _rows = rows;
        _childPid = childPid;
        _masterFd = masterFd;
        _slaveFd = slaveFd;
        _wakeReadFd = wakeReadFd;
        _wakeWriteFd = wakeWriteFd;

        if (initialOutputHandler is not null) OutputReceived += initialOutputHandler;
        if (initialExitedHandler is not null) Exited += initialExitedHandler;

        _readerThread = new Thread(RunReadLoop)
        {
            IsBackground = true,
            Name = "AwA.Arc.Terminal.UnixPty.Reader",
        };
        _monitorThread = new Thread(RunProcessMonitorLoop)
        {
            IsBackground = true,
            Name = "AwA.Arc.Terminal.UnixPty.Monitor",
        };

        _readerThread.Start();
        _monitorThread.Start();
    }

    public static UnixTerminalPty Start(
        TerminalPtyOptions options,
        EventHandler<byte[]>? initialOutputHandler = null,
        EventHandler<int>? initialExitedHandler = null)
    {
        if (!OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("UnixTerminalPty is only supported on macOS and Linux.");

        var cols = TerminalPty.ClampColumns(options.Columns);
        var rows = TerminalPty.ClampRows(options.Rows);
        var workingDirectory = TerminalPty.ResolveWorkingDirectory(options.WorkingDirectory);
        var environment = TerminalPty.BuildEnvironment(options, ignoreCase: false);
        var executablePath = ResolveUnixExecutable(options.FileName, workingDirectory, environment, out var searchPath);
        var args = options.Arguments ?? [];

        var masterFd = -1;
        var slaveFd = -1;
        var wakeReadFd = -1;
        var wakeWriteFd = -1;

        try
        {
            OpenPty(cols, rows, out masterFd, out slaveFd, out var slavePath);
            CreateWakePipe(out wakeReadFd, out wakeWriteFd);

            // Keep parent's slaveFd (FD_CLOEXEC) open until RunReadLoop drains buffered output
            // after child exit: on macOS (Darwin XNU), closing the final slave fd invokes
            // ttyclose/ttyflush, discarding unread bytes from t_outq.
            var pid = SpawnProcessInPty(
                executablePath,
                searchPath,
                args,
                workingDirectory,
                environment,
                slavePath,
                masterFd,
                slaveFd);

            var pty = new UnixTerminalPty(
                cols, rows, pid, masterFd, slaveFd, wakeReadFd, wakeWriteFd,
                initialOutputHandler, initialExitedHandler);
            masterFd = -1;
            slaveFd = -1;
            wakeReadFd = -1;
            wakeWriteFd = -1;
            return pty;
        }
        catch
        {
            CloseSafe(ref slaveFd);
            CloseSafe(ref masterFd);
            CloseSafe(ref wakeReadFd);
            CloseSafe(ref wakeWriteFd);
            throw;
        }
    }

    public int Columns
    {
        get
        {
            lock (_fdLock)
                return _columns;
        }
    }

    public int Rows
    {
        get
        {
            lock (_fdLock)
                return _rows;
        }
    }

    public int? ProcessId => _childPid > 0 ? _childPid : null;

    public bool HasExited
    {
        get
        {
            lock (_stateLock)
                return _hasExited;
        }
    }

    public int? ExitCode
    {
        get
        {
            lock (_stateLock)
                return _exitCode;
        }
    }

    public event EventHandler<byte[]>? OutputReceived;

    public event EventHandler<int>? Exited;

    public void Write(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty || Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _childExitedFlag) != 0)
            return;

        var rented = ArrayPool<byte>.Shared.Rent(data.Length);
        try
        {
            data.CopyTo(rented);
            WriteBuffer(rented, data.Length);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    public void Write(string text)
    {
        if (string.IsNullOrEmpty(text) || Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _childExitedFlag) != 0)
            return;

        var maxBytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        var rented = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            var written = Encoding.UTF8.GetBytes(text, rented);
            if (written > 0)
                WriteBuffer(rented, written);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    public void Resize(int columns, int rows)
    {
        if (columns <= 0 || rows <= 0 || Volatile.Read(ref _disposed) != 0)
            return;

        var clampedCols = TerminalPty.ClampColumns(columns);
        var clampedRows = TerminalPty.ClampRows(rows);

        lock (_fdLock)
        {
            if (_fdsClosed || _masterFd < 0 || Volatile.Read(ref _childExitedFlag) != 0)
                return;

            if (_columns == clampedCols && _rows == clampedRows)
                return;

            _columns = clampedCols;
            _rows = clampedRows;
            _ = SetWindowSize(_masterFd, clampedCols, clampedRows);
        }
    }

    public void Kill()
    {
        if (_childPid <= 0 || _reapedEvent.IsSet)
            return;

        SignalSessionProcessGroups(_childPid, SIGHUP, SIGTERM);

        if (_reapedEvent.Wait(GracefulKillWaitMs))
            return;

        SignalSessionProcessGroups(_childPid, SIGKILL);
        _ = _reapedEvent.Wait(ForceKillWaitMs);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        Volatile.Write(ref _shutdownRequested, 1);
        SignalWakePipe();

        Kill();

        var currentThreadId = Environment.CurrentManagedThreadId;
        if (_readerThread.ManagedThreadId != currentThreadId)
            _readerThread.Join(ForceKillWaitMs);

        if (_monitorThread.ManagedThreadId != currentThreadId)
            _monitorThread.Join(ForceKillWaitMs);

        TryCloseFdsIfIdle();
    }

    private void WriteBuffer(byte[] buffer, int length)
    {
        lock (_writeLock)
        {
            int localMaster;
            int localWakeRead;
            lock (_fdLock)
            {
                if (_fdsClosed || _masterFd < 0)
                    return;
                localMaster = _masterFd;
                localWakeRead = _wakeReadFd;
            }

            var pollFds = _writePollFds;
            var offset = 0;

            while (offset < length &&
                   Volatile.Read(ref _shutdownRequested) == 0 &&
                   Volatile.Read(ref _childExitedFlag) == 0)
            {
                var written = WriteNative(localMaster, buffer, offset, length - offset, out var writeErr);
                if (written > 0)
                {
                    offset += checked((int)written);
                    continue;
                }

                if (written < 0 && writeErr == EINTR)
                    continue;

                if (written < 0 && writeErr == EAGAIN)
                {
                    pollFds[0] = new PollFd { Fd = localMaster, Events = POLLOUT, Revents = 0 };
                    pollFds[1] = new PollFd { Fd = localWakeRead, Events = POLLIN, Revents = 0 };
                    var pr = Poll(pollFds, 2, 1000, out var pollErr);
                    if (pr < 0)
                    {
                        if (pollErr == EINTR)
                            continue;
                        return;
                    }

                    if ((pollFds[1].Revents & POLLIN) != 0)
                    {
                        if (Volatile.Read(ref _shutdownRequested) != 0 || Volatile.Read(ref _childExitedFlag) != 0)
                            return;
                    }

                    if ((pollFds[0].Revents & (POLLERR | POLLHUP | POLLNVAL)) != 0)
                        return;

                    continue;
                }

                if (writeErr is EIO or EBADF or EPIPE)
                    return;

                return;
            }
        }
    }

    private enum DrainResult
    {
        WouldBlock = 0,
        EndOfStream = 1,
        Cancelled = 2,
    }

    private void RunReadLoop()
    {
        var buffer = new byte[ReadBufferSize];
        var pollFds = new PollFd[2];
        var slaveReleasedAfterExit = false;

        int localMaster;
        int localWakeRead;
        lock (_fdLock)
        {
            localMaster = _masterFd;
            localWakeRead = _wakeReadFd;
        }

        try
        {
            // Proactively drain any bytes already buffered before entering poll().
            var initialDrain = DrainMasterAvailableBytes(localMaster, buffer, out _);
            if (initialDrain != DrainResult.WouldBlock)
                return;

            while (Volatile.Read(ref _shutdownRequested) == 0)
            {
                var childExited = Volatile.Read(ref _childExitedFlag) != 0;
                if (childExited && !slaveReleasedAfterExit)
                {
                    // Drain kernel-buffered output BEFORE closing parent's slave fd reference
                    // so macOS Darwin ttyclose/ttyflush cannot discard unread t_outq bytes.
                    var preCloseDrain = DrainMasterAvailableBytes(localMaster, buffer, out _);
                    CloseSlaveFd();
                    slaveReleasedAfterExit = true;

                    if (preCloseDrain != DrainResult.WouldBlock)
                        break;

                    var postCloseDrain = DrainMasterAvailableBytes(localMaster, buffer, out _);
                    if (postCloseDrain != DrainResult.WouldBlock)
                        break;
                }

                var timeoutMs = childExited ? PostExitDrainIdleTimeoutMs : -1;

                pollFds[0] = new PollFd { Fd = localMaster, Events = POLLIN, Revents = 0 };
                pollFds[1] = new PollFd { Fd = localWakeRead, Events = POLLIN, Revents = 0 };

                var pr = Poll(pollFds, 2, timeoutMs, out var pollErr);
                if (pr < 0)
                {
                    if (pollErr == EINTR)
                        continue;
                    _ = DrainMasterAvailableBytes(localMaster, buffer, out _);
                    break;
                }

                if (pr == 0)
                {
                    var timeoutDrain = DrainMasterAvailableBytes(localMaster, buffer, out var readAny);
                    if (timeoutDrain != DrainResult.WouldBlock)
                        break;

                    if (readAny)
                        continue;

                    if (Volatile.Read(ref _childExitedFlag) != 0 && slaveReleasedAfterExit)
                        break;

                    continue;
                }

                var wakeTriggered = (pollFds[1].Revents & POLLIN) != 0;
                if (wakeTriggered)
                {
                    // Never drain wake pipe during shutdown so concurrent writers stay woken.
                    if (Volatile.Read(ref _shutdownRequested) != 0)
                        break;
                    DrainWakePipe(localWakeRead);
                }

                var masterRevents = pollFds[0].Revents;
                if ((masterRevents & POLLNVAL) != 0)
                    break;

                if (wakeTriggered || (masterRevents & (POLLIN | POLLHUP | POLLERR)) != 0)
                {
                    var drainResult = DrainMasterAvailableBytes(localMaster, buffer, out _);
                    if (drainResult != DrainResult.WouldBlock)
                        break;

                    if ((masterRevents & POLLHUP) != 0 &&
                        Volatile.Read(ref _childExitedFlag) != 0 &&
                        slaveReleasedAfterExit)
                    {
                        break;
                    }
                }
            }
        }
        catch
        {
            // Prevent unhandled background thread exceptions from crashing the host process.
        }
        finally
        {
            CloseSlaveFd();
            _readerDone.Set();
            OnBackgroundThreadExiting();
        }
    }

    private DrainResult DrainMasterAvailableBytes(int localMaster, byte[] buffer, out bool readAnyBytes)
    {
        readAnyBytes = false;
        while (Volatile.Read(ref _shutdownRequested) == 0)
        {
            var bytesRead = ReadNative(localMaster, buffer, buffer.Length, out var readErr);
            if (bytesRead > 0)
            {
                readAnyBytes = true;
                var count = checked((int)bytesRead);
                var chunk = new byte[count];
                Buffer.BlockCopy(buffer, 0, chunk, 0, count);

                var handler = OutputReceived;
                if (handler is not null)
                {
                    try
                    {
                        handler(this, chunk);
                    }
                    catch
                    {
                        // Isolate subscriber exceptions on background reader thread.
                    }
                }

                continue;
            }

            if (bytesRead == 0)
                return DrainResult.EndOfStream;

            if (readErr == EINTR)
                continue;

            if (readErr == EAGAIN)
                return DrainResult.WouldBlock;

            return DrainResult.EndOfStream;
        }

        return DrainResult.Cancelled;
    }

    private void RunProcessMonitorLoop()
    {
        var resolvedExitCode = -1;
        try
        {
            var waitIdRc = WaitForExitNoReap(_childPid, out var waitIdErr);

            int waitStatus = 0;
            int reapedPid;
            if (waitIdRc < 0 && waitIdErr == ENOSYS)
            {
                // Fallback for restricted containers where waitid(2) is filtered by seccomp.
                reapedPid = WaitPid(_childPid, out waitStatus, 0, out _);
                lock (_processSignalLock)
                    _processReaped = true;
            }
            else
            {
                lock (_processSignalLock)
                {
                    _processReaped = true;
                    reapedPid = WaitPid(_childPid, out waitStatus, WNOHANG, out _);
                    if (reapedPid == 0)
                        reapedPid = WaitPid(_childPid, out waitStatus, 0, out _);
                }
            }

            if (reapedPid == _childPid)
                resolvedExitCode = DecodeExitCode(waitStatus);
        }
        catch
        {
            // Keep cleanup deterministic even if wait fails unexpectedly.
        }
        finally
        {
            Volatile.Write(ref _childExitedFlag, 1);
            SignalWakePipe();
            _reapedEvent.Set();
        }

        // Wait for reader thread to finish draining all buffered PTY output before raising Exited.
        _readerDone.Wait();

        lock (_stateLock)
        {
            _exitCode = resolvedExitCode;
            _hasExited = true;
        }

        if (Interlocked.Exchange(ref _exitedEventRaised, 1) == 0)
        {
            var handler = Exited;
            if (handler is not null)
            {
                try
                {
                    handler(this, resolvedExitCode);
                }
                catch
                {
                    // Isolate subscriber exceptions on background monitor thread.
                }
            }
        }

        OnBackgroundThreadExiting();
    }

    private void OnBackgroundThreadExiting()
    {
        Interlocked.Decrement(ref _activeThreads);
        TryCloseFdsIfIdle();
    }

    private void TryCloseFdsIfIdle()
    {
        if (Volatile.Read(ref _disposed) == 0 || Volatile.Read(ref _activeThreads) > 0)
            return;

        lock (_writeLock)
        {
            lock (_fdLock)
            {
                if (_fdsClosed)
                    return;

                _fdsClosed = true;
                CloseSafe(ref _slaveFd);
                CloseSafe(ref _masterFd);
                CloseSafe(ref _wakeReadFd);
                CloseSafe(ref _wakeWriteFd);
            }
        }
    }

    private void CloseSlaveFd()
    {
        lock (_fdLock)
            CloseSafe(ref _slaveFd);
    }

    private void SignalWakePipe()
    {
        lock (_fdLock)
        {
            if (!_fdsClosed && _wakeWriteFd >= 0)
                WriteWakeByte(_wakeWriteFd);
        }
    }

    private void SignalSessionProcessGroups(int pid, params int[] signals)
    {
        var fgPgrp = -1;
        lock (_fdLock)
        {
            if (!_fdsClosed && _masterFd >= 0)
            {
                var candidate = TryGetForegroundProcessGroup(_masterFd);
                // Verify the foreground process group actually belongs to our PTY session (sid == pid).
                if (candidate > 0 && candidate != pid && TryGetSessionId(candidate) == pid)
                    fgPgrp = candidate;
            }
        }

        lock (_processSignalLock)
        {
            if (_processReaped)
                return;

            for (int i = 0; i < signals.Length; i++)
            {
                var sig = signals[i];
                if (fgPgrp > 0)
                    _ = KillNative(-fgPgrp, sig);

                _ = KillNative(-pid, sig);
                _ = KillNative(pid, sig);
            }
        }
    }

    private static string ResolveUnixExecutable(
        string? fileName,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment,
        out bool useSearchPath)
    {
        useSearchPath = false;

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var trimmed = fileName.Trim();
            if (trimmed.Contains('/'))
                return Path.IsPathRooted(trimmed) ? trimmed : Path.GetFullPath(trimmed, workingDirectory);

            if (TryFindInPath(trimmed, environment, out var resolved))
                return resolved;

            useSearchPath = true;
            return trimmed;
        }

        if (environment.TryGetValue("SHELL", out var envShell) &&
            !string.IsNullOrWhiteSpace(envShell) &&
            IsExecutable(envShell))
        {
            return envShell;
        }

        var hostShell = Environment.GetEnvironmentVariable("SHELL");
        if (!string.IsNullOrWhiteSpace(hostShell) && IsExecutable(hostShell))
            return hostShell;

        ReadOnlySpan<string> candidates = OperatingSystem.IsMacOS()
            ? ["/bin/zsh", "/bin/bash", "/bin/sh"]
            : ["/bin/bash", "/bin/zsh", "/bin/sh"];

        for (int i = 0; i < candidates.Length; i++)
        {
            if (IsExecutable(candidates[i]))
                return candidates[i];
        }

        return "/bin/sh";
    }

    private static bool TryFindInPath(
        string executableName,
        IReadOnlyDictionary<string, string> environment,
        out string fullPath)
    {
        if (!environment.TryGetValue("PATH", out var pathValue) || string.IsNullOrEmpty(pathValue))
            pathValue = Environment.GetEnvironmentVariable("PATH");

        if (string.IsNullOrEmpty(pathValue))
            pathValue = "/usr/local/bin:/usr/bin:/bin";

        var segments = pathValue.Split(':');
        for (int i = 0; i < segments.Length; i++)
        {
            var dir = segments[i];
            if (string.IsNullOrEmpty(dir))
                continue;

            var candidate = Path.Combine(dir, executableName);
            if (IsExecutable(candidate))
            {
                fullPath = candidate;
                return true;
            }
        }

        fullPath = string.Empty;
        return false;
    }

    private static bool IsExecutable(string path)
    {
        var pathPtr = AllocUtf8String(path);
        try
        {
            var rc = OperatingSystem.IsMacOS()
                ? MacAccess(pathPtr, X_OK)
                : LinuxAccess(pathPtr, X_OK);
            return rc == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(pathPtr);
        }
    }

    private static void OpenPty(
        int columns,
        int rows,
        out int masterFd,
        out int slaveFd,
        out string slavePath)
    {
        masterFd = -1;
        slaveFd = -1;
        slavePath = string.Empty;

        var ws = CreateWinsize(columns, rows);
        var rc = OperatingSystem.IsMacOS()
            ? MacOpenPty(out masterFd, out slaveFd, IntPtr.Zero, IntPtr.Zero, ref ws)
            : LinuxOpenPtyWithFallback(out masterFd, out slaveFd, IntPtr.Zero, IntPtr.Zero, ref ws);

        if (rc != 0)
        {
            var errno = Marshal.GetLastPInvokeError();
            throw new Win32Exception(errno, $"openpty failed with errno {errno}.");
        }

        try
        {
            SetCloseOnExec(masterFd);
            SetCloseOnExec(slaveFd);
            TryEnableUtf8InputMode(slaveFd);
            slavePath = GetSlavePath(masterFd);
            SetNonBlocking(masterFd);
        }
        catch
        {
            CloseSafe(ref slaveFd);
            CloseSafe(ref masterFd);
            throw;
        }
    }

    private static void CreateWakePipe(out int readFd, out int writeFd)
    {
        var fds = new int[2];
        var rc = OperatingSystem.IsMacOS() ? MacPipe(fds) : LinuxPipe(fds);
        if (rc != 0)
        {
            var errno = Marshal.GetLastPInvokeError();
            throw new Win32Exception(errno, $"pipe failed with errno {errno}.");
        }

        readFd = fds[0];
        writeFd = fds[1];
        try
        {
            SetCloseOnExec(readFd);
            SetCloseOnExec(writeFd);
            SetNonBlocking(readFd);
            SetNonBlocking(writeFd);
        }
        catch
        {
            CloseSafe(ref readFd);
            CloseSafe(ref writeFd);
            throw;
        }
    }

    private static int SetWindowSize(int masterFd, int columns, int rows)
    {
        var ws = CreateWinsize(columns, rows);
        int rc;
        if (OperatingSystem.IsMacOS())
        {
            rc = RuntimeInformation.ProcessArchitecture == Architecture.Arm64
                ? MacArm64IoctlWinsize(masterFd, TIOCSWINSZ, 0, 0, 0, 0, 0, 0, ref ws)
                : MacIoctlWinsize(masterFd, TIOCSWINSZ, ref ws);
        }
        else
        {
            rc = LinuxIoctlWinsize(masterFd, TIOCSWINSZ, ref ws);
        }

        return rc == 0 ? 0 : Marshal.GetLastPInvokeError();
    }

    private static int SpawnProcessInPty(
        string executablePath,
        bool useSearchPath,
        IReadOnlyList<string> args,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment,
        string slavePath,
        int masterFd,
        int slaveFd)
    {
        var actionsPtr = AllocZeroed(SpawnStructBufferBytes);
        var attrPtr = AllocZeroed(SpawnStructBufferBytes);
        var emptySigSet = AllocZeroed(SigSetBufferBytes);
        var fullSigSet = AllocZeroed(SigSetBufferBytes);
        var actionsInit = false;
        var attrInit = false;

        var nativeStrings = new List<IntPtr>(args.Count + environment.Count + 4);
        var argvPtr = IntPtr.Zero;
        var envpPtr = IntPtr.Zero;

        try
        {
            CheckSpawnRc(
                OperatingSystem.IsMacOS() ? MacSpawnFileActionsInit(actionsPtr) : LinuxSpawnFileActionsInit(actionsPtr),
                "posix_spawn_file_actions_init");
            actionsInit = true;

            var slavePathPtr = TrackUtf8(slavePath, nativeStrings);
            var chdirPtr = TrackUtf8(workingDirectory, nativeStrings);
            var execPathPtr = TrackUtf8(executablePath, nativeStrings);

            // Open the PTY slave path as fd 0 WITHOUT O_NOCTTY after POSIX_SPAWN_SETSID:
            // per POSIX rules, opening a terminal device in a new session leader automatically
            // assigns it as the controlling terminal (equivalent to setsid + ioctl(TIOCSCTTY)).
            CheckSpawnRc(
                OperatingSystem.IsMacOS()
                    ? MacSpawnFileActionsAddOpen(actionsPtr, 0, slavePathPtr, O_RDWR, 0)
                    : LinuxSpawnFileActionsAddOpen(actionsPtr, 0, slavePathPtr, O_RDWR, 0),
                "posix_spawn_file_actions_addopen");

            CheckSpawnRc(
                OperatingSystem.IsMacOS()
                    ? MacSpawnFileActionsAddDup2(actionsPtr, 0, 1)
                    : LinuxSpawnFileActionsAddDup2(actionsPtr, 0, 1),
                "posix_spawn_file_actions_adddup2(stdout)");

            CheckSpawnRc(
                OperatingSystem.IsMacOS()
                    ? MacSpawnFileActionsAddDup2(actionsPtr, 0, 2)
                    : LinuxSpawnFileActionsAddDup2(actionsPtr, 0, 2),
                "posix_spawn_file_actions_adddup2(stderr)");

            if (masterFd > 2)
            {
                CheckSpawnRc(
                    OperatingSystem.IsMacOS()
                        ? MacSpawnFileActionsAddClose(actionsPtr, masterFd)
                        : LinuxSpawnFileActionsAddClose(actionsPtr, masterFd),
                    "posix_spawn_file_actions_addclose(master)");
            }

            if (slaveFd > 2 && slaveFd != masterFd)
            {
                CheckSpawnRc(
                    OperatingSystem.IsMacOS()
                        ? MacSpawnFileActionsAddClose(actionsPtr, slaveFd)
                        : LinuxSpawnFileActionsAddClose(actionsPtr, slaveFd),
                    "posix_spawn_file_actions_addclose(slave)");
            }

            var chdirRc = AddChdirFileAction(actionsPtr, chdirPtr);
            if (chdirRc != 0)
                CheckSpawnRc(chdirRc, "posix_spawn_file_actions_addchdir_np");

            CheckSpawnRc(
                OperatingSystem.IsMacOS() ? MacSpawnAttrInit(attrPtr) : LinuxSpawnAttrInit(attrPtr),
                "posix_spawnattr_init");
            attrInit = true;

            short flags = OperatingSystem.IsMacOS()
                ? (short)(MacPosixSpawnSetSid | MacPosixSpawnCloexecDefault | PosixSpawnSetSigDef | PosixSpawnSetSigMask)
                : (short)(LinuxPosixSpawnSetSid | PosixSpawnSetSigDef | PosixSpawnSetSigMask);

            CheckSpawnRc(
                OperatingSystem.IsMacOS() ? MacSpawnAttrSetFlags(attrPtr, flags) : LinuxSpawnAttrSetFlags(attrPtr, flags),
                "posix_spawnattr_setflags");

            var emptyRc = OperatingSystem.IsMacOS() ? MacSigEmptySet(emptySigSet) : LinuxSigEmptySet(emptySigSet);
            if (emptyRc != 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "sigemptyset failed.");

            var fillRc = OperatingSystem.IsMacOS() ? MacSigFillSet(fullSigSet) : LinuxSigFillSet(fullSigSet);
            if (fillRc != 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "sigfillset failed.");

            CheckSpawnRc(
                OperatingSystem.IsMacOS()
                    ? MacSpawnAttrSetSigMask(attrPtr, emptySigSet)
                    : LinuxSpawnAttrSetSigMask(attrPtr, emptySigSet),
                "posix_spawnattr_setsigmask");

            CheckSpawnRc(
                OperatingSystem.IsMacOS()
                    ? MacSpawnAttrSetSigDefault(attrPtr, fullSigSet)
                    : LinuxSpawnAttrSetSigDefault(attrPtr, fullSigSet),
                "posix_spawnattr_setsigdefault");

            argvPtr = BuildPointerArray(args.Count + 1, i => i == 0 ? execPathPtr : TrackUtf8(args[i - 1], nativeStrings));

            var envPairs = new List<string>(environment.Count);
            foreach (var kv in environment)
                envPairs.Add($"{kv.Key}={kv.Value}");

            envpPtr = BuildPointerArray(envPairs.Count, i => TrackUtf8(envPairs[i], nativeStrings));

            int pid;
            int spawnRc;
            if (OperatingSystem.IsMacOS())
            {
                spawnRc = useSearchPath
                    ? MacPosixSpawnP(out pid, execPathPtr, actionsPtr, attrPtr, argvPtr, envpPtr)
                    : MacPosixSpawn(out pid, execPathPtr, actionsPtr, attrPtr, argvPtr, envpPtr);
            }
            else
            {
                spawnRc = useSearchPath
                    ? LinuxPosixSpawnP(out pid, execPathPtr, actionsPtr, attrPtr, argvPtr, envpPtr)
                    : LinuxPosixSpawn(out pid, execPathPtr, actionsPtr, attrPtr, argvPtr, envpPtr);
            }

            CheckSpawnRc(spawnRc, useSearchPath ? "posix_spawnp" : "posix_spawn");
            return pid;
        }
        finally
        {
            if (actionsInit)
            {
                _ = OperatingSystem.IsMacOS()
                    ? MacSpawnFileActionsDestroy(actionsPtr)
                    : LinuxSpawnFileActionsDestroy(actionsPtr);
            }

            if (attrInit)
            {
                _ = OperatingSystem.IsMacOS()
                    ? MacSpawnAttrDestroy(attrPtr)
                    : LinuxSpawnAttrDestroy(attrPtr);
            }

            if (argvPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(argvPtr);
            if (envpPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(envpPtr);

            for (int i = 0; i < nativeStrings.Count; i++)
                Marshal.FreeHGlobal(nativeStrings[i]);

            Marshal.FreeHGlobal(actionsPtr);
            Marshal.FreeHGlobal(attrPtr);
            Marshal.FreeHGlobal(emptySigSet);
            Marshal.FreeHGlobal(fullSigSet);
        }
    }

    private static int Poll(PollFd[] fds, int count, int timeoutMs, out int errno)
    {
        var rc = OperatingSystem.IsMacOS()
            ? MacPoll(fds, (uint)count, timeoutMs)
            : LinuxPoll(fds, (nuint)count, timeoutMs);

        errno = rc < 0 ? Marshal.GetLastPInvokeError() : 0;
        return rc;
    }

    private static nint ReadNative(int fd, byte[] buffer, int count, out int errno)
    {
        var rc = OperatingSystem.IsMacOS()
            ? MacRead(fd, buffer, (nuint)count)
            : LinuxRead(fd, buffer, (nuint)count);

        errno = rc < 0 ? Marshal.GetLastPInvokeError() : 0;
        return rc;
    }

    private static nint WriteNative(int fd, byte[] buffer, int offset, int count, out int errno)
    {
        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            var ptr = IntPtr.Add(handle.AddrOfPinnedObject(), offset);
            var rc = OperatingSystem.IsMacOS()
                ? MacWrite(fd, ptr, (nuint)count)
                : LinuxWrite(fd, ptr, (nuint)count);

            errno = rc < 0 ? Marshal.GetLastPInvokeError() : 0;
            return rc;
        }
        finally
        {
            handle.Free();
        }
    }

    private static void WriteWakeByte(int writeFd)
    {
        if (writeFd < 0)
            return;

        byte[] one = [1];
        _ = WriteNative(writeFd, one, 0, 1, out _);
    }

    private static void DrainWakePipe(int readFd)
    {
        if (readFd < 0)
            return;

        var buf = new byte[64];
        while (true)
        {
            var n = ReadNative(readFd, buf, buf.Length, out var errno);
            if (n > 0)
                continue;
            if (n < 0 && errno == EINTR)
                continue;
            break;
        }
    }

    private static void CloseSafe(ref int fd)
    {
        var value = fd;
        if (value < 0)
            return;
        fd = -1;
        _ = OperatingSystem.IsMacOS() ? MacClose(value) : LinuxClose(value);
    }

    private static int WaitForExitNoReap(int pid, out int errno)
    {
        var sigInfoPtr = AllocZeroed(SigInfoBufferBytes);
        try
        {
            while (true)
            {
                var rc = OperatingSystem.IsMacOS()
                    ? MacWaitId(P_PID, (uint)pid, sigInfoPtr, WEXITED | WNOWAIT)
                    : LinuxWaitId(P_PID, (uint)pid, sigInfoPtr, WEXITED | WNOWAIT);

                if (rc == 0)
                {
                    errno = 0;
                    return 0;
                }

                var err = Marshal.GetLastPInvokeError();
                if (err == EINTR)
                    continue;

                errno = err;
                return rc;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(sigInfoPtr);
        }
    }

    private static int WaitPid(int pid, out int status, int options, out int errno)
    {
        while (true)
        {
            var rc = OperatingSystem.IsMacOS()
                ? MacWaitPid(pid, out status, options)
                : LinuxWaitPid(pid, out status, options);

            if (rc >= 0)
            {
                errno = 0;
                return rc;
            }

            var err = Marshal.GetLastPInvokeError();
            if (err == EINTR)
                continue;

            errno = err;
            return rc;
        }
    }

    private static int DecodeExitCode(int waitStatus)
    {
        var sig = waitStatus & 0x7F;
        if (sig == 0)
            return (waitStatus >> 8) & 0xFF;

        if (sig != 0x7F)
            return 128 + sig;

        return -1;
    }

    private static int KillNative(int pidOrNegPgrp, int signal) =>
        OperatingSystem.IsMacOS()
            ? MacKill(pidOrNegPgrp, signal)
            : LinuxKill(pidOrNegPgrp, signal);

    private static int TryGetForegroundProcessGroup(int masterFd) =>
        masterFd < 0
            ? -1
            : (OperatingSystem.IsMacOS() ? MacTcGetPgrp(masterFd) : LinuxTcGetPgrp(masterFd));

    private static int TryGetSessionId(int pid) =>
        pid <= 0
            ? -1
            : (OperatingSystem.IsMacOS() ? MacGetSid(pid) : LinuxGetSid(pid));

    private static void SetCloseOnExec(int fd)
    {
        var flags = OperatingSystem.IsMacOS() ? MacFcntlNoArg(fd, F_GETFD) : LinuxFcntlNoArg(fd, F_GETFD);
        if (flags < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "fcntl(F_GETFD) failed.");

        var rc = SetFcntlInt(fd, F_SETFD, flags | FD_CLOEXEC);
        if (rc < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "fcntl(F_SETFD, FD_CLOEXEC) failed.");
    }

    private static void SetNonBlocking(int fd)
    {
        var flags = OperatingSystem.IsMacOS() ? MacFcntlNoArg(fd, F_GETFL) : LinuxFcntlNoArg(fd, F_GETFL);
        if (flags < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "fcntl(F_GETFL) failed.");

        var rc = SetFcntlInt(fd, F_SETFL, flags | O_NONBLOCK);
        if (rc < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "fcntl(F_SETFL, O_NONBLOCK) failed.");
    }

    private static int SetFcntlInt(int fd, int cmd, int arg)
    {
        if (OperatingSystem.IsMacOS())
        {
            return RuntimeInformation.ProcessArchitecture == Architecture.Arm64
                ? MacArm64FcntlInt(fd, cmd, 0, 0, 0, 0, 0, 0, arg)
                : MacFcntlInt(fd, cmd, arg);
        }

        return LinuxFcntlInt(fd, cmd, arg);
    }

    private static void TryEnableUtf8InputMode(int slaveFd)
    {
        var termiosPtr = AllocZeroed(TermiosBufferBytes);
        try
        {
            var getRc = OperatingSystem.IsMacOS()
                ? MacTcGetAttr(slaveFd, termiosPtr)
                : LinuxTcGetAttr(slaveFd, termiosPtr);
            if (getRc != 0)
                return;

            if (OperatingSystem.IsMacOS())
            {
                // On macOS, tcflag_t is 64-bit unsigned long at offset 0 (c_iflag).
                var iflag = (ulong)Marshal.ReadInt64(termiosPtr, 0);
                iflag |= IUTF8;
                Marshal.WriteInt64(termiosPtr, 0, (long)iflag);
                _ = MacTcSetAttr(slaveFd, TCSANOW, termiosPtr);
            }
            else
            {
                // On Linux, tcflag_t is 32-bit unsigned int at offset 0 (c_iflag).
                var iflag = (uint)Marshal.ReadInt32(termiosPtr, 0);
                iflag |= IUTF8;
                Marshal.WriteInt32(termiosPtr, 0, (int)iflag);
                _ = LinuxTcSetAttr(slaveFd, TCSANOW, termiosPtr);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(termiosPtr);
        }
    }

    private static string GetSlavePath(int masterFd)
    {
        var buffer = new byte[256];
        var rc = OperatingSystem.IsMacOS()
            ? MacPtsNameR(masterFd, buffer, (nuint)buffer.Length)
            : LinuxPtsNameR(masterFd, buffer, (nuint)buffer.Length);

        if (rc != 0)
            throw new Win32Exception(rc, $"ptsname_r failed with error {rc}.");

        var zeroIndex = Array.IndexOf(buffer, (byte)0);
        if (zeroIndex <= 0)
            throw new IOException("ptsname_r returned an empty PTY slave device path.");

        return Encoding.UTF8.GetString(buffer, 0, zeroIndex);
    }

    private static int AddChdirFileAction(IntPtr actionsPtr, IntPtr pathPtr)
    {
        if (OperatingSystem.IsMacOS())
        {
            try
            {
                return MacSpawnFileActionsAddChdirNp(actionsPtr, pathPtr);
            }
            catch (EntryPointNotFoundException)
            {
                return MacSpawnFileActionsAddChdir(actionsPtr, pathPtr);
            }
        }

        try
        {
            return LinuxSpawnFileActionsAddChdirNp(actionsPtr, pathPtr);
        }
        catch (EntryPointNotFoundException)
        {
            return 0;
        }
    }

    private static int LinuxOpenPtyWithFallback(
        out int masterFd,
        out int slaveFd,
        IntPtr name,
        IntPtr termp,
        ref Winsize winp)
    {
        try
        {
            return LinuxLibCOpenPty(out masterFd, out slaveFd, name, termp, ref winp);
        }
        catch (EntryPointNotFoundException)
        {
            return LinuxLibUtilOpenPty(out masterFd, out slaveFd, name, termp, ref winp);
        }
        catch (DllNotFoundException)
        {
            return LinuxLibUtilOpenPty(out masterFd, out slaveFd, name, termp, ref winp);
        }
    }

    private static Winsize CreateWinsize(int columns, int rows) =>
        new()
        {
            Row = checked((ushort)TerminalPty.ClampRows(rows)),
            Col = checked((ushort)TerminalPty.ClampColumns(columns)),
            XPixel = 0,
            YPixel = 0,
        };

    private static void CheckSpawnRc(int rc, string operation)
    {
        if (rc != 0)
            throw new Win32Exception(rc, $"{operation} failed with error {rc}.");
    }

    private static IntPtr AllocZeroed(int byteCount)
    {
        var ptr = Marshal.AllocHGlobal(byteCount);
        for (int i = 0; i < byteCount; i++)
            Marshal.WriteByte(ptr, i, 0);
        return ptr;
    }

    private static IntPtr AllocUtf8String(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var ptr = Marshal.AllocHGlobal(bytes.Length + 1);
        Marshal.Copy(bytes, 0, ptr, bytes.Length);
        Marshal.WriteByte(ptr, bytes.Length, 0);
        return ptr;
    }

    private static IntPtr TrackUtf8(string value, List<IntPtr> tracker)
    {
        var ptr = AllocUtf8String(value);
        tracker.Add(ptr);
        return ptr;
    }

    private static IntPtr BuildPointerArray(int count, Func<int, IntPtr> elementFactory)
    {
        var arrayPtr = Marshal.AllocHGlobal((count + 1) * IntPtr.Size);
        for (int i = 0; i < count; i++)
            Marshal.WriteIntPtr(arrayPtr, i * IntPtr.Size, elementFactory(i));
        Marshal.WriteIntPtr(arrayPtr, count * IntPtr.Size, IntPtr.Zero);
        return arrayPtr;
    }

    // ---- macOS (libSystem.dylib) P/Invokes ----

    [DllImport(MacLibSystem, EntryPoint = "openpty", SetLastError = true)]
    private static extern int MacOpenPty(out int amaster, out int aslave, IntPtr name, IntPtr termp, ref Winsize winp);

    [DllImport(MacLibSystem, EntryPoint = "ptsname_r", SetLastError = false)]
    private static extern int MacPtsNameR(int fd, byte[] buf, nuint buflen);

    [DllImport(MacLibSystem, EntryPoint = "ioctl", SetLastError = true)]
    private static extern int MacIoctlWinsize(int fd, ulong request, ref Winsize winsize);

    [DllImport(MacLibSystem, EntryPoint = "ioctl", SetLastError = true)]
    private static extern int MacArm64IoctlWinsize(
        int fd,
        ulong request,
        nint r2,
        nint r3,
        nint r4,
        nint r5,
        nint r6,
        nint r7,
        ref Winsize winsize);

    [DllImport(MacLibSystem, EntryPoint = "fcntl", SetLastError = true)]
    private static extern int MacFcntlNoArg(int fd, int cmd);

    [DllImport(MacLibSystem, EntryPoint = "fcntl", SetLastError = true)]
    private static extern int MacFcntlInt(int fd, int cmd, int arg);

    [DllImport(MacLibSystem, EntryPoint = "fcntl", SetLastError = true)]
    private static extern int MacArm64FcntlInt(
        int fd,
        int cmd,
        nint r2,
        nint r3,
        nint r4,
        nint r5,
        nint r6,
        nint r7,
        int arg);

    [DllImport(MacLibSystem, EntryPoint = "pipe", SetLastError = true)]
    private static extern int MacPipe(int[] fds);

    [DllImport(MacLibSystem, EntryPoint = "poll", SetLastError = true)]
    private static extern int MacPoll([In, Out] PollFd[] fds, uint nfds, int timeout);

    [DllImport(MacLibSystem, EntryPoint = "read", SetLastError = true)]
    private static extern nint MacRead(int fd, [Out] byte[] buf, nuint count);

    [DllImport(MacLibSystem, EntryPoint = "write", SetLastError = true)]
    private static extern nint MacWrite(int fd, IntPtr buf, nuint count);

    [DllImport(MacLibSystem, EntryPoint = "close", SetLastError = true)]
    private static extern int MacClose(int fd);

    [DllImport(MacLibSystem, EntryPoint = "access", SetLastError = true)]
    private static extern int MacAccess(IntPtr path, int mode);

    [DllImport(MacLibSystem, EntryPoint = "waitid", SetLastError = true)]
    private static extern int MacWaitId(int idtype, uint id, IntPtr infop, int options);

    [DllImport(MacLibSystem, EntryPoint = "waitpid", SetLastError = true)]
    private static extern int MacWaitPid(int pid, out int status, int options);

    [DllImport(MacLibSystem, EntryPoint = "kill", SetLastError = true)]
    private static extern int MacKill(int pid, int sig);

    [DllImport(MacLibSystem, EntryPoint = "tcgetpgrp", SetLastError = true)]
    private static extern int MacTcGetPgrp(int fd);

    [DllImport(MacLibSystem, EntryPoint = "getsid", SetLastError = true)]
    private static extern int MacGetSid(int pid);

    [DllImport(MacLibSystem, EntryPoint = "tcgetattr", SetLastError = true)]
    private static extern int MacTcGetAttr(int fd, IntPtr termios);

    [DllImport(MacLibSystem, EntryPoint = "tcsetattr", SetLastError = true)]
    private static extern int MacTcSetAttr(int fd, int optionalActions, IntPtr termios);

    [DllImport(MacLibSystem, EntryPoint = "sigemptyset", SetLastError = true)]
    private static extern int MacSigEmptySet(IntPtr sigset);

    [DllImport(MacLibSystem, EntryPoint = "sigfillset", SetLastError = true)]
    private static extern int MacSigFillSet(IntPtr sigset);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int MacSpawnFileActionsInit(IntPtr actions);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int MacSpawnFileActionsDestroy(IntPtr actions);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_addopen")]
    private static extern int MacSpawnFileActionsAddOpen(IntPtr actions, int fildes, IntPtr path, int oflag, ushort mode);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static extern int MacSpawnFileActionsAddDup2(IntPtr actions, int fildes, int newfildes);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_addclose")]
    private static extern int MacSpawnFileActionsAddClose(IntPtr actions, int fildes);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_addchdir_np")]
    private static extern int MacSpawnFileActionsAddChdirNp(IntPtr actions, IntPtr path);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn_file_actions_addchdir")]
    private static extern int MacSpawnFileActionsAddChdir(IntPtr actions, IntPtr path);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnattr_init")]
    private static extern int MacSpawnAttrInit(IntPtr attr);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnattr_destroy")]
    private static extern int MacSpawnAttrDestroy(IntPtr attr);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnattr_setflags")]
    private static extern int MacSpawnAttrSetFlags(IntPtr attr, short flags);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnattr_setsigmask")]
    private static extern int MacSpawnAttrSetSigMask(IntPtr attr, IntPtr sigmask);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int MacSpawnAttrSetSigDefault(IntPtr attr, IntPtr sigdefault);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawn")]
    private static extern int MacPosixSpawn(
        out int pid,
        IntPtr path,
        IntPtr fileActions,
        IntPtr attrp,
        IntPtr argv,
        IntPtr envp);

    [DllImport(MacLibSystem, EntryPoint = "posix_spawnp")]
    private static extern int MacPosixSpawnP(
        out int pid,
        IntPtr file,
        IntPtr fileActions,
        IntPtr attrp,
        IntPtr argv,
        IntPtr envp);

    // ---- Linux (libc / libutil.so.1) P/Invokes ----

    [DllImport(LinuxLibC, EntryPoint = "openpty", SetLastError = true)]
    private static extern int LinuxLibCOpenPty(out int amaster, out int aslave, IntPtr name, IntPtr termp, ref Winsize winp);

    [DllImport(LinuxLibUtil, EntryPoint = "openpty", SetLastError = true)]
    private static extern int LinuxLibUtilOpenPty(out int amaster, out int aslave, IntPtr name, IntPtr termp, ref Winsize winp);

    [DllImport(LinuxLibC, EntryPoint = "ptsname_r", SetLastError = false)]
    private static extern int LinuxPtsNameR(int fd, byte[] buf, nuint buflen);

    [DllImport(LinuxLibC, EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LinuxIoctlWinsize(int fd, ulong request, ref Winsize winsize);

    [DllImport(LinuxLibC, EntryPoint = "fcntl", SetLastError = true)]
    private static extern int LinuxFcntlNoArg(int fd, int cmd);

    [DllImport(LinuxLibC, EntryPoint = "fcntl", SetLastError = true)]
    private static extern int LinuxFcntlInt(int fd, int cmd, int arg);

    [DllImport(LinuxLibC, EntryPoint = "pipe", SetLastError = true)]
    private static extern int LinuxPipe(int[] fds);

    [DllImport(LinuxLibC, EntryPoint = "poll", SetLastError = true)]
    private static extern int LinuxPoll([In, Out] PollFd[] fds, nuint nfds, int timeout);

    [DllImport(LinuxLibC, EntryPoint = "read", SetLastError = true)]
    private static extern nint LinuxRead(int fd, [Out] byte[] buf, nuint count);

    [DllImport(LinuxLibC, EntryPoint = "write", SetLastError = true)]
    private static extern nint LinuxWrite(int fd, IntPtr buf, nuint count);

    [DllImport(LinuxLibC, EntryPoint = "close", SetLastError = true)]
    private static extern int LinuxClose(int fd);

    [DllImport(LinuxLibC, EntryPoint = "access", SetLastError = true)]
    private static extern int LinuxAccess(IntPtr path, int mode);

    [DllImport(LinuxLibC, EntryPoint = "waitid", SetLastError = true)]
    private static extern int LinuxWaitId(int idtype, uint id, IntPtr infop, int options);

    [DllImport(LinuxLibC, EntryPoint = "waitpid", SetLastError = true)]
    private static extern int LinuxWaitPid(int pid, out int status, int options);

    [DllImport(LinuxLibC, EntryPoint = "kill", SetLastError = true)]
    private static extern int LinuxKill(int pid, int sig);

    [DllImport(LinuxLibC, EntryPoint = "tcgetpgrp", SetLastError = true)]
    private static extern int LinuxTcGetPgrp(int fd);

    [DllImport(LinuxLibC, EntryPoint = "getsid", SetLastError = true)]
    private static extern int LinuxGetSid(int pid);

    [DllImport(LinuxLibC, EntryPoint = "tcgetattr", SetLastError = true)]
    private static extern int LinuxTcGetAttr(int fd, IntPtr termios);

    [DllImport(LinuxLibC, EntryPoint = "tcsetattr", SetLastError = true)]
    private static extern int LinuxTcSetAttr(int fd, int optionalActions, IntPtr termios);

    [DllImport(LinuxLibC, EntryPoint = "sigemptyset", SetLastError = true)]
    private static extern int LinuxSigEmptySet(IntPtr sigset);

    [DllImport(LinuxLibC, EntryPoint = "sigfillset", SetLastError = true)]
    private static extern int LinuxSigFillSet(IntPtr sigset);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int LinuxSpawnFileActionsInit(IntPtr actions);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int LinuxSpawnFileActionsDestroy(IntPtr actions);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_addopen")]
    private static extern int LinuxSpawnFileActionsAddOpen(IntPtr actions, int fildes, IntPtr path, int oflag, uint mode);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static extern int LinuxSpawnFileActionsAddDup2(IntPtr actions, int fildes, int newfildes);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_addclose")]
    private static extern int LinuxSpawnFileActionsAddClose(IntPtr actions, int fildes);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn_file_actions_addchdir_np")]
    private static extern int LinuxSpawnFileActionsAddChdirNp(IntPtr actions, IntPtr path);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnattr_init")]
    private static extern int LinuxSpawnAttrInit(IntPtr attr);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnattr_destroy")]
    private static extern int LinuxSpawnAttrDestroy(IntPtr attr);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnattr_setflags")]
    private static extern int LinuxSpawnAttrSetFlags(IntPtr attr, short flags);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnattr_setsigmask")]
    private static extern int LinuxSpawnAttrSetSigMask(IntPtr attr, IntPtr sigmask);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int LinuxSpawnAttrSetSigDefault(IntPtr attr, IntPtr sigdefault);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawn")]
    private static extern int LinuxPosixSpawn(
        out int pid,
        IntPtr path,
        IntPtr fileActions,
        IntPtr attrp,
        IntPtr argv,
        IntPtr envp);

    [DllImport(LinuxLibC, EntryPoint = "posix_spawnp")]
    private static extern int LinuxPosixSpawnP(
        out int pid,
        IntPtr file,
        IntPtr fileActions,
        IntPtr attrp,
        IntPtr argv,
        IntPtr envp);
}
