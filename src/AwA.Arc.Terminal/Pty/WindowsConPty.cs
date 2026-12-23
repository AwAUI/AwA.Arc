using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace AwA.Arc.Terminal;

/// <summary>
/// Native Windows ConPTY host built on <c>CreatePipe</c>, <c>CreatePseudoConsole</c>,
/// <c>ResizePseudoConsole</c>, <c>ClosePseudoConsole</c>, <c>CreateProcessW</c> with
/// <c>PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE</c>, and <c>ReadFile</c>/<c>WriteFile</c>.
/// 100% safe C# (no <c>unsafe</c> blocks) and NativeAOT/Trim-safe.
/// </summary>
internal sealed class WindowsConPty : ITerminalPty
{
    private const int ReadBufferSize = 4096;
    private const int ShutdownWaitMs = 2000;

    private const uint ExtendedStartupInfoPresent = 0x00080000;
    private const uint CreateUnicodeEnvironment = 0x00000400;
    private const int StartfUseStdHandles = 0x00000100;
    private const uint InfiniteWait = 0xFFFFFFFF;
    private static readonly IntPtr ProcThreadAttributePseudoConsole = new(0x00020016);
    private static readonly Lazy<bool> ConPtySupported = new(DetectConPtySupport);

    private readonly Lock _stateLock = new();
    private readonly Lock _ptyLock = new();
    private readonly Lock _writeLock = new();

    private readonly ManualResetEventSlim _readerDone = new(false);
    private readonly ManualResetEventSlim _processExitedEvent = new(false);

    private int _columns;
    private int _rows;
    private readonly int _childPid;
    private bool _hasExited;
    private int? _exitCode;

    private IntPtr _pseudoConsole;
    private IntPtr _processHandle;
    private IntPtr _inputWriteHandle;
    private IntPtr _outputReadHandle;

    private int _pseudoConsoleClosed;
    private int _childExitedFlag;
    private int _exitedEventRaised;
    private int _disposed;
    private int _handlesClosed;
    private int _activeThreads = 2;
    private long _lastOutputTickMs;

    private readonly Thread _readerThread;
    private readonly Thread _monitorThread;

    public static bool IsSupported => ConPtySupported.Value;

    private WindowsConPty(
        int columns,
        int rows,
        int childPid,
        IntPtr pseudoConsole,
        IntPtr processHandle,
        IntPtr inputWriteHandle,
        IntPtr outputReadHandle,
        EventHandler<byte[]>? initialOutputHandler,
        EventHandler<int>? initialExitedHandler)
    {
        _columns = columns;
        _rows = rows;
        _childPid = childPid;
        _pseudoConsole = pseudoConsole;
        _processHandle = processHandle;
        _inputWriteHandle = inputWriteHandle;
        _outputReadHandle = outputReadHandle;

        if (initialOutputHandler is not null) OutputReceived += initialOutputHandler;
        if (initialExitedHandler is not null) Exited += initialExitedHandler;

        _readerThread = new Thread(RunReadLoop)
        {
            IsBackground = true,
            Name = "AwA.Arc.Terminal.ConPty.Reader",
        };
        _monitorThread = new Thread(RunMonitorLoop)
        {
            IsBackground = true,
            Name = "AwA.Arc.Terminal.ConPty.Monitor",
        };

        _readerThread.Start();
        _monitorThread.Start();
    }

    public static WindowsConPty Start(
        TerminalPtyOptions options,
        EventHandler<byte[]>? initialOutputHandler = null,
        EventHandler<int>? initialExitedHandler = null)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException("Windows ConPTY (CreatePseudoConsole) requires Windows 10 version 1809 or later.");

        var cols = Math.Clamp(options.Columns, 1, short.MaxValue);
        var rows = Math.Clamp(options.Rows, 1, short.MaxValue);
        var workingDirectory = TerminalPty.ResolveWorkingDirectory(options.WorkingDirectory);
        var environment = TerminalPty.BuildEnvironment(options, ignoreCase: true);
        var shellPath = ResolveWindowsShell(options.FileName, environment);
        var args = options.Arguments ?? [];

        IntPtr ptyInRead = IntPtr.Zero;
        IntPtr ptyInWrite = IntPtr.Zero;
        IntPtr ptyOutRead = IntPtr.Zero;
        IntPtr ptyOutWrite = IntPtr.Zero;
        IntPtr hPc = IntPtr.Zero;
        IntPtr attrList = IntPtr.Zero;
        bool attrListInitialized = false;
        IntPtr hProcess = IntPtr.Zero;
        IntPtr hThread = IntPtr.Zero;
        GCHandle envPin = default;

        try
        {
            if (!CreatePipe(out ptyInRead, out ptyInWrite, IntPtr.Zero, 0))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CreatePipe (ConPTY input) failed.");

            if (!CreatePipe(out ptyOutRead, out ptyOutWrite, IntPtr.Zero, 0))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CreatePipe (ConPTY output) failed.");

            var size = new COORD
            {
                X = (short)cols,
                Y = (short)rows,
            };

            var hr = CreatePseudoConsole(size, ptyInRead, ptyOutWrite, 0, out hPc);
            if (hr != 0 || hPc == IntPtr.Zero)
                throw new Win32Exception(hr, $"CreatePseudoConsole failed (HRESULT 0x{hr:X8}).");

            nuint attrListSize = 0;
            _ = InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref attrListSize);
            if (attrListSize == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "InitializeProcThreadAttributeList size query failed.");

            attrList = Marshal.AllocHGlobal((nint)attrListSize);
            if (!InitializeProcThreadAttributeList(attrList, 1, 0, ref attrListSize))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "InitializeProcThreadAttributeList failed.");
            attrListInitialized = true;

            // MSDN ConPTY requirement: pass hPC directly as lpValue (not a pointer to hPC).
            if (!UpdateProcThreadAttribute(
                    attrList,
                    0,
                    ProcThreadAttributePseudoConsole,
                    hPc,
                    (nuint)IntPtr.Size,
                    IntPtr.Zero,
                    IntPtr.Zero))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "UpdateProcThreadAttribute (PSEUDOCONSOLE) failed.");
            }

            // Explicitly specify STARTF_USESTDHANDLES with null handles so CreateProcessW binds
            // the child's stdin/stdout/stderr to the attached ConPTY instead of inheriting redirected
            // pipes from a non-console parent (e.g. GUI hosts or headless CI test runners).
            var startupInfo = new STARTUPINFOEXW
            {
                StartupInfo = new STARTUPINFOW
                {
                    cb = Unsafe.SizeOf<STARTUPINFOEXW>(),
                    dwFlags = StartfUseStdHandles,
                    hStdInput = IntPtr.Zero,
                    hStdOutput = IntPtr.Zero,
                    hStdError = IntPtr.Zero,
                },
                lpAttributeList = attrList,
            };

            var commandLineChars = BuildCommandLine(shellPath, args);
            var envBlockChars = BuildUnicodeEnvironmentBlock(environment);
            envPin = GCHandle.Alloc(envBlockChars, GCHandleType.Pinned);

            if (!CreateProcessW(
                    lpApplicationName: null,
                    lpCommandLine: commandLineChars,
                    lpProcessAttributes: IntPtr.Zero,
                    lpThreadAttributes: IntPtr.Zero,
                    bInheritHandles: false,
                    dwCreationFlags: ExtendedStartupInfoPresent | CreateUnicodeEnvironment,
                    lpEnvironment: envPin.AddrOfPinnedObject(),
                    lpCurrentDirectory: workingDirectory,
                    lpStartupInfo: ref startupInfo,
                    lpProcessInformation: out var procInfo))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"CreateProcessW failed for '{shellPath}'.");
            }

            hProcess = procInfo.hProcess;
            hThread = procInfo.hThread;
            var childPid = procInfo.dwProcessId;

            CloseHandleIfValid(ref hThread);

            // Close ConPTY-owned pipe ends in the parent right after spawn so closing hPC triggers clean EOF.
            CloseHandleIfValid(ref ptyInRead);
            CloseHandleIfValid(ref ptyOutWrite);

            var pty = new WindowsConPty(
                cols, rows, childPid, hPc, hProcess, ptyInWrite, ptyOutRead,
                initialOutputHandler, initialExitedHandler);
            hPc = IntPtr.Zero;
            hProcess = IntPtr.Zero;
            ptyInWrite = IntPtr.Zero;
            ptyOutRead = IntPtr.Zero;
            return pty;
        }
        catch
        {
            CloseHandleIfValid(ref hThread);
            if (hProcess != IntPtr.Zero)
            {
                _ = TerminateProcess(hProcess, 1);
                CloseHandleIfValid(ref hProcess);
            }
            if (hPc != IntPtr.Zero)
            {
                ClosePseudoConsole(hPc);
                hPc = IntPtr.Zero;
            }
            CloseHandleIfValid(ref ptyInRead);
            CloseHandleIfValid(ref ptyInWrite);
            CloseHandleIfValid(ref ptyOutRead);
            CloseHandleIfValid(ref ptyOutWrite);
            throw;
        }
        finally
        {
            if (envPin.IsAllocated)
                envPin.Free();
            if (attrListInitialized)
                DeleteProcThreadAttributeList(attrList);
            if (attrList != IntPtr.Zero)
                Marshal.FreeHGlobal(attrList);
        }
    }

    public int Columns
    {
        get
        {
            lock (_ptyLock)
                return _columns;
        }
    }

    public int Rows
    {
        get
        {
            lock (_ptyLock)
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

        var clampedCols = Math.Clamp(columns, 1, short.MaxValue);
        var clampedRows = Math.Clamp(rows, 1, short.MaxValue);

        lock (_ptyLock)
        {
            if (_pseudoConsole == IntPtr.Zero || Volatile.Read(ref _pseudoConsoleClosed) != 0)
                return;

            if (_columns == clampedCols && _rows == clampedRows)
                return;

            _columns = clampedCols;
            _rows = clampedRows;

            var coord = new COORD
            {
                X = (short)clampedCols,
                Y = (short)clampedRows,
            };
            _ = ResizePseudoConsole(_pseudoConsole, coord);
        }
    }

    public void Kill()
    {
        if (Volatile.Read(ref _childExitedFlag) != 0)
            return;

        IntPtr hProc;
        lock (_stateLock)
            hProc = _processHandle;

        TryTerminateProcessTree(_childPid, hProc);
        TriggerClosePseudoConsoleSafe();
        _ = _processExitedEvent.Wait(ShutdownWaitMs);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        IntPtr hProc;
        lock (_stateLock)
            hProc = _processHandle;

        TryTerminateProcessTree(_childPid, hProc);

        // ClosePseudoConsole while reader thread is still draining output pipe so conhost.exe cannot deadlock
        // and any stalled WriteFile unblocks with ERROR_BROKEN_PIPE before we take _writeLock.
        TriggerClosePseudoConsoleSafe();

        lock (_writeLock)
            CloseHandleIfValid(ref _inputWriteHandle);

        var currentThreadId = Environment.CurrentManagedThreadId;
        if (_readerThread.ManagedThreadId != currentThreadId)
            _readerThread.Join(ShutdownWaitMs);

        if (_monitorThread.ManagedThreadId != currentThreadId)
            _monitorThread.Join(ShutdownWaitMs);

        TryCloseHandlesIfIdle();
    }

    private void WriteBuffer(byte[] buffer, int length)
    {
        lock (_writeLock)
        {
            var handle = _inputWriteHandle;
            if (handle == IntPtr.Zero ||
                Volatile.Read(ref _disposed) != 0 ||
                Volatile.Read(ref _childExitedFlag) != 0)
            {
                return;
            }

            var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                var basePtr = pin.AddrOfPinnedObject();
                var offset = 0;
                while (offset < length &&
                       Volatile.Read(ref _disposed) == 0 &&
                       Volatile.Read(ref _childExitedFlag) == 0)
                {
                    var ok = WriteFile(
                        handle,
                        IntPtr.Add(basePtr, offset),
                        checked((uint)(length - offset)),
                        out var written,
                        IntPtr.Zero);

                    if (!ok || written == 0)
                        return;

                    offset += checked((int)written);
                }
            }
            finally
            {
                pin.Free();
            }
        }
    }

    private void RunReadLoop()
    {
        var buffer = new byte[ReadBufferSize];
        var readHandle = _outputReadHandle;

        try
        {
            while (readHandle != IntPtr.Zero)
            {
                var ok = ReadFile(readHandle, buffer, (uint)buffer.Length, out var bytesRead, IntPtr.Zero);
                if (!ok || bytesRead == 0)
                    break;

                var count = checked((int)bytesRead);
                Volatile.Write(ref _lastOutputTickMs, Environment.TickCount64);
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
            }
        }
        catch
        {
            // Prevent unhandled background thread exceptions from crashing the host process.
        }
        finally
        {
            _readerDone.Set();
            OnBackgroundThreadExiting();
        }
    }

    private void RunMonitorLoop()
    {
        var resolvedExitCode = -1;
        var hProc = _processHandle;

        try
        {
            if (hProc != IntPtr.Zero)
            {
                _ = WaitForSingleObject(hProc, InfiniteWait);
                if (GetExitCodeProcess(hProc, out var code))
                    resolvedExitCode = unchecked((int)code);
            }
        }
        catch
        {
            // Keep cleanup deterministic even if wait fails unexpectedly.
        }
        finally
        {
            Volatile.Write(ref _childExitedFlag, 1);
            _processExitedEvent.Set();
            // On Windows ConPTY, conhost.exe renders VT output asynchronously; wait briefly for
            // pending output to flush after a short-lived child exits before ClosePseudoConsole tears it down.
            if (Volatile.Read(ref _disposed) == 0)
            {
                long exitTick = Environment.TickCount64;
                long deadline = exitTick + 300;
                while (Volatile.Read(ref _disposed) == 0 && Environment.TickCount64 < deadline)
                {
                    long lastOut = Volatile.Read(ref _lastOutputTickMs);
                    if (lastOut > 0 && Environment.TickCount64 - lastOut >= 50)
                        break;
                    Thread.Sleep(15);
                }
            }
            // Closing ConPTY after process exit signals EOF on the output pipe so reader finishes cleanly.
            ClosePseudoConsoleOnce();
        }

        _ = _readerDone.Wait(ShutdownWaitMs);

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
        TryCloseHandlesIfIdle();
    }

    private void TriggerClosePseudoConsoleSafe()
    {
        if (Environment.CurrentManagedThreadId == _readerThread.ManagedThreadId)
        {
            // Never block the reader thread inside ClosePseudoConsole, as conhost.exe may wait for the pipe to drain.
            ThreadPool.QueueUserWorkItem(static state => ((WindowsConPty)state!).ClosePseudoConsoleOnce(), this);
        }
        else
        {
            ClosePseudoConsoleOnce();
        }
    }

    private void ClosePseudoConsoleOnce()
    {
        if (Interlocked.Exchange(ref _pseudoConsoleClosed, 1) != 0)
            return;

        IntPtr hPc;
        lock (_ptyLock)
        {
            hPc = _pseudoConsole;
            _pseudoConsole = IntPtr.Zero;
        }

        if (hPc != IntPtr.Zero)
        {
            try
            {
                ClosePseudoConsole(hPc);
            }
            catch
            {
            }
        }
    }

    private void TryCloseHandlesIfIdle()
    {
        if (Volatile.Read(ref _disposed) == 0 || Volatile.Read(ref _activeThreads) > 0)
            return;

        if (Interlocked.Exchange(ref _handlesClosed, 1) != 0)
            return;

        lock (_writeLock)
            CloseHandleIfValid(ref _inputWriteHandle);

        CloseHandleIfValid(ref _outputReadHandle);

        lock (_stateLock)
            CloseHandleIfValid(ref _processHandle);
    }

    private static void TryTerminateProcessTree(int pid, IntPtr hProcess)
    {
        if (pid > 0)
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                if (!proc.HasExited)
                    proc.Kill(entireProcessTree: true);
                return;
            }
            catch
            {
            }
        }

        if (hProcess != IntPtr.Zero)
        {
            try
            {
                _ = TerminateProcess(hProcess, 1);
            }
            catch
            {
            }
        }
    }

    private static string ResolveWindowsShell(string? fileName, IReadOnlyDictionary<string, string> environment)
    {
        if (!string.IsNullOrWhiteSpace(fileName))
            return fileName.Trim();

        ReadOnlySpan<string> preferred = ["pwsh.exe", "powershell.exe", "cmd.exe"];
        for (int i = 0; i < preferred.Length; i++)
        {
            if (TryFindInWindowsPath(preferred[i], environment, out var found))
                return found;
        }

        if (environment.TryGetValue("COMSPEC", out var comspec) && !string.IsNullOrWhiteSpace(comspec) && File.Exists(comspec))
            return comspec;

        var systemDir = Environment.SystemDirectory;
        if (!string.IsNullOrEmpty(systemDir))
        {
            var psPath = Path.Combine(systemDir, "WindowsPowerShell", "v1.0", "powershell.exe");
            if (File.Exists(psPath))
                return psPath;

            var cmdPath = Path.Combine(systemDir, "cmd.exe");
            if (File.Exists(cmdPath))
                return cmdPath;
        }

        return "cmd.exe";
    }

    private static bool TryFindInWindowsPath(
        string executableName,
        IReadOnlyDictionary<string, string> environment,
        out string fullPath)
    {
        if (!environment.TryGetValue("PATH", out var pathValue) || string.IsNullOrEmpty(pathValue))
            pathValue = Environment.GetEnvironmentVariable("PATH");

        if (!string.IsNullOrEmpty(pathValue))
        {
            var segments = pathValue.Split(';');
            for (int i = 0; i < segments.Length; i++)
            {
                var dir = segments[i].Trim().Trim('"');
                if (string.IsNullOrEmpty(dir))
                    continue;

                try
                {
                    var candidate = Path.Combine(dir, executableName);
                    if (File.Exists(candidate))
                    {
                        fullPath = candidate;
                        return true;
                    }
                }
                catch
                {
                    // Skip malformed PATH entries.
                }
            }
        }

        fullPath = string.Empty;
        return false;
    }

    private static bool DetectConPtySupport()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            return false;

        try
        {
            if (!NativeLibrary.TryLoad("kernel32.dll", out var lib))
                return false;

            return NativeLibrary.TryGetExport(lib, "CreatePseudoConsole", out _)
                && NativeLibrary.TryGetExport(lib, "ResizePseudoConsole", out _)
                && NativeLibrary.TryGetExport(lib, "ClosePseudoConsole", out _);
        }
        catch
        {
            return false;
        }
    }

    private static char[] BuildCommandLine(string shellPath, IReadOnlyList<string> args)
    {
        var sb = new StringBuilder(shellPath.Length + 64);
        AppendWindowsArgument(sb, shellPath);
        for (int i = 0; i < args.Count; i++)
        {
            sb.Append(' ');
            AppendWindowsArgument(sb, args[i]);
        }

        sb.Append('\0');
        var chars = new char[sb.Length];
        sb.CopyTo(0, chars, 0, sb.Length);
        return chars;
    }

    private static void AppendWindowsArgument(StringBuilder sb, string arg)
    {
        if (arg.Length == 0)
        {
            sb.Append("\"\"");
            return;
        }

        bool needsQuotes = false;
        for (int i = 0; i < arg.Length; i++)
        {
            char c = arg[i];
            if (char.IsWhiteSpace(c) || c == '"')
            {
                needsQuotes = true;
                break;
            }
        }

        if (!needsQuotes)
        {
            sb.Append(arg);
            return;
        }

        sb.Append('"');
        int backslashes = 0;
        for (int i = 0; i < arg.Length; i++)
        {
            char c = arg[i];
            if (c == '\\')
            {
                backslashes++;
            }
            else if (c == '"')
            {
                sb.Append('\\', backslashes * 2 + 1);
                sb.Append('"');
                backslashes = 0;
            }
            else
            {
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }
                sb.Append(c);
            }
        }

        if (backslashes > 0)
            sb.Append('\\', backslashes * 2);

        sb.Append('"');
    }

    private static char[] BuildUnicodeEnvironmentBlock(IReadOnlyDictionary<string, string> environment)
    {
        var sorted = new List<KeyValuePair<string, string>>(environment.Count);
        foreach (var kv in environment)
            sorted.Add(kv);
        sorted.Sort(static (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Key, b.Key));

        int totalChars = 1; // Final terminating NUL
        for (int i = 0; i < sorted.Count; i++)
            totalChars += sorted[i].Key.Length + 1 + sorted[i].Value.Length + 1;

        var block = new char[Math.Max(2, totalChars)];
        int offset = 0;
        for (int i = 0; i < sorted.Count; i++)
        {
            var k = sorted[i].Key;
            var v = sorted[i].Value;
            k.CopyTo(0, block, offset, k.Length);
            offset += k.Length;
            block[offset++] = '=';
            v.CopyTo(0, block, offset, v.Length);
            offset += v.Length;
            block[offset++] = '\0';
        }

        block[offset] = '\0';
        return block;
    }

    private static void CloseHandleIfValid(ref IntPtr handle)
    {
        var value = handle;
        if (value == IntPtr.Zero)
            return;
        handle = IntPtr.Zero;
        _ = CloseHandle(value);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct COORD
    {
        public short X;
        public short Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct STARTUPINFOW
    {
        public int cb;
        public IntPtr lpReserved;
        public IntPtr lpDesktop;
        public IntPtr lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct STARTUPINFOEXW
    {
        public STARTUPINFOW StartupInfo;
        public IntPtr lpAttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreatePipe(out IntPtr hReadPipe, out IntPtr hWritePipe, IntPtr lpPipeAttributes, uint nSize);

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern int CreatePseudoConsole(COORD size, IntPtr hInput, IntPtr hOutput, uint dwFlags, out IntPtr phPC);

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern int ResizePseudoConsole(IntPtr hPC, COORD size);

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern void ClosePseudoConsole(IntPtr hPC);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr lpAttributeList, int dwAttributeCount, int dwFlags, ref nuint lpSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateProcThreadAttribute(
        IntPtr lpAttributeList,
        uint dwFlags,
        IntPtr attribute,
        IntPtr lpValue,
        nuint cbSize,
        IntPtr lpPreviousValue,
        IntPtr lpReturnSize);

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern void DeleteProcThreadAttributeList(IntPtr lpAttributeList);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(
        string? lpApplicationName,
        [In, Out] char[] lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFOEXW lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadFile(
        IntPtr hFile,
        [Out] byte[] lpBuffer,
        uint nNumberOfBytesToRead,
        out uint lpNumberOfBytesRead,
        IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteFile(
        IntPtr hFile,
        IntPtr lpBuffer,
        uint nNumberOfBytesToWrite,
        out uint lpNumberOfBytesWritten,
        IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);
}
