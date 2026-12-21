using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace AwA.Arc.Terminal;

/// <summary>
/// Configuration options for spawning a pseudo-terminal (PTY) process via <see cref="TerminalPty.Start"/>.
/// </summary>
public sealed class TerminalPtyOptions
{
    /// <summary>
    /// Executable or shell to launch. When <see langword="null"/> or empty, defaults to
    /// <c>$SHELL</c> (falling back to <c>/bin/zsh</c>, <c>/bin/bash</c>, or <c>/bin/sh</c>) on Unix,
    /// and <c>pwsh.exe</c> / <c>powershell.exe</c> / <c>cmd.exe</c> on Windows.
    /// </summary>
    public string? FileName { get; set; }

    /// <summary>Command-line arguments passed to the spawned process.</summary>
    public IReadOnlyList<string> Arguments { get; set; } = [];

    /// <summary>Initial working directory for the child process. Defaults to <see cref="Environment.CurrentDirectory"/>.</summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>
    /// Additional environment variable overrides applied on top of the inherited process environment.
    /// Setting a variable value to <see langword="null"/> removes it from the child environment.
    /// </summary>
    public IReadOnlyDictionary<string, string?>? Environment { get; set; }

    /// <summary>Initial terminal width in columns (clamped to &gt;= 1). Defaults to 80.</summary>
    public int Columns { get; set; } = 80;

    /// <summary>Initial terminal height in rows (clamped to &gt;= 1). Defaults to 24.</summary>
    public int Rows { get; set; } = 24;

    /// <summary>Value for the <c>TERM</c> environment variable. Defaults to <c>xterm-256color</c>.</summary>
    public string Term { get; set; } = "xterm-256color";
}

/// <summary>
/// Cross-platform OS pseudo-terminal (PTY) host abstraction backed by POSIX PTY (<c>openpty</c>/<c>posix_spawn</c>)
/// on macOS/Linux and Windows ConPTY (<c>CreatePseudoConsole</c>) on Windows.
/// </summary>
public interface ITerminalPty : IDisposable
{
    int Columns { get; }
    int Rows { get; }
    int? ProcessId { get; }
    bool HasExited { get; }
    int? ExitCode { get; }

    event EventHandler<byte[]>? OutputReceived;
    event EventHandler<int>? Exited;

    void Write(ReadOnlySpan<byte> data);
    void Write(string text);
    void Resize(int columns, int rows);
    void Kill();
}

/// <summary>
/// Factory for starting native OS pseudo-terminal hosts across macOS, Linux, and Windows.
/// </summary>
public static class TerminalPty
{
    /// <summary>
    /// Returns <see langword="true"/> when running on a desktop OS with built-in PTY support
    /// (macOS, Linux, or Windows; returns <see langword="false"/> on Browser/Wasm).
    /// </summary>
    public static bool IsSupported =>
        !OperatingSystem.IsBrowser() &&
        (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows());

    /// <summary>
    /// Starts a new native PTY process using the provided <paramref name="options"/>.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">Thrown when invoked on an unsupported platform such as Browser/Wasm.</exception>
    public static ITerminalPty Start(TerminalPtyOptions? options = null)
        => Start(options, onOutput: null, onExited: null);

    /// <summary>
    /// Starts a new native PTY process and attaches <paramref name="onOutput"/> and <paramref name="onExited"/>
    /// before background reader/monitor threads begin, eliminating early-output races for short-lived commands.
    /// </summary>
    public static ITerminalPty Start(
        TerminalPtyOptions? options,
        EventHandler<byte[]>? onOutput,
        EventHandler<int>? onExited = null)
    {
        if (OperatingSystem.IsBrowser())
            throw new PlatformNotSupportedException("Native PTY processes are not supported on Browser/WebAssembly.");

        var opts = options ?? new TerminalPtyOptions();

        if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
            return UnixTerminalPty.Start(opts, onOutput, onExited);

        if (OperatingSystem.IsWindows())
            return WindowsConPty.Start(opts, onOutput, onExited);

        throw new PlatformNotSupportedException("Native PTY processes are only supported on macOS, Linux, and Windows.");
    }

    internal static int ClampColumns(int columns) => Math.Clamp(columns, 1, ushort.MaxValue);

    internal static int ClampRows(int rows) => Math.Clamp(rows, 1, ushort.MaxValue);

    internal static string ResolveWorkingDirectory(string? workingDirectory)
    {
        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            var fullPath = Path.GetFullPath(workingDirectory);
            if (!Directory.Exists(fullPath))
                throw new DirectoryNotFoundException($"Working directory '{fullPath}' does not exist.");
            return fullPath;
        }

        try
        {
            var current = System.Environment.CurrentDirectory;
            if (!string.IsNullOrEmpty(current) && Directory.Exists(current))
                return current;
        }
        catch
        {
            // Fall through to user profile / root fallback.
        }

        var home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(home) && Directory.Exists(home))
            return home;

        return OperatingSystem.IsWindows() ? Path.GetPathRoot(System.Environment.SystemDirectory) ?? "C:\\" : "/";
    }

    internal static Dictionary<string, string> BuildEnvironment(TerminalPtyOptions options, bool ignoreCase)
    {
        var comparer = ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var env = new Dictionary<string, string>(comparer);

        foreach (DictionaryEntry entry in System.Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key && entry.Value is string value && key.Length > 0)
                env[key] = value;
        }

        var term = string.IsNullOrWhiteSpace(options.Term) ? "xterm-256color" : options.Term;
        env["TERM"] = term;
        if (!env.ContainsKey("COLORTERM"))
            env["COLORTERM"] = "truecolor";

        if (options.Environment is not null)
        {
            foreach (var kv in options.Environment)
            {
                if (string.IsNullOrEmpty(kv.Key))
                    continue;

                if (kv.Value is null)
                    env.Remove(kv.Key);
                else
                    env[kv.Key] = kv.Value;
            }
        }

        return env;
    }
}

/// <summary>
/// Convenience binder that connects an <see cref="ITerminalPty"/> to an <see cref="ITerminalBackend"/>
/// and exposes ready-to-wire <see cref="InputHandler"/> and <see cref="ResizeHandler"/> delegates
/// for <see cref="TerminalView.OnData"/> and <see cref="TerminalView.OnViewportSizeChanged"/>.
/// </summary>
public sealed class TerminalPtySession : IDisposable
{
    private readonly bool _disposeBackend;
    private readonly Action<Action>? _dispatchToUi;
    private readonly EventHandler<byte[]> _outputHandler;
    private int _disposed;

    public ITerminalPty Pty { get; }
    public ITerminalBackend Backend { get; }

    /// <summary>Input callback suitable for wiring directly to <see cref="TerminalView.OnData"/>.</summary>
    public Action<byte[]> InputHandler { get; }

    /// <summary>Resize callback suitable for wiring directly to <see cref="TerminalView.OnViewportSizeChanged"/>.</summary>
    public Action<int, int> ResizeHandler { get; }

    public TerminalPtySession(
        ITerminalPty pty,
        ITerminalBackend backend,
        bool disposeBackend = false,
        Action<Action>? dispatchToUi = null)
        : this(pty, backend, disposeBackend, dispatchToUi, preSubscribedOutputHandler: null)
    {
    }

    private TerminalPtySession(
        ITerminalPty pty,
        ITerminalBackend backend,
        bool disposeBackend,
        Action<Action>? dispatchToUi,
        EventHandler<byte[]>? preSubscribedOutputHandler)
    {
        ArgumentNullException.ThrowIfNull(pty);
        ArgumentNullException.ThrowIfNull(backend);

        Pty = pty;
        Backend = backend;
        _disposeBackend = disposeBackend;
        _dispatchToUi = dispatchToUi;

        InputHandler = HandleInput;
        ResizeHandler = Resize;

        if (preSubscribedOutputHandler is not null)
        {
            _outputHandler = preSubscribedOutputHandler;
        }
        else
        {
            _outputHandler = OnPtyOutputReceived;
            Pty.OutputReceived += _outputHandler;
        }
        Backend.OutputReady += OnBackendOutputReady;
    }

    /// <summary>
    /// Starts a new <see cref="ITerminalPty"/> and binds it to <paramref name="backend"/>
    /// (creating a new <see cref="ManagedVtBackend"/> if none is supplied). Output and optional exit handlers
    /// are attached before PTY reader/monitor threads start so short-lived processes never lose early output.
    /// </summary>
    public static TerminalPtySession Start(
        TerminalPtyOptions? options = null,
        ITerminalBackend? backend = null,
        Action<Action>? dispatchToUi = null,
        EventHandler<int>? onExited = null)
    {
        var effectiveOptions = options ?? new TerminalPtyOptions
        {
            Columns = backend?.Columns ?? 80,
            Rows = backend?.Rows ?? 24,
        };

        var ownsBackend = backend is null;
        var targetBackend = backend ?? new ManagedVtBackend(
            Math.Max(2, effectiveOptions.Columns),
            Math.Max(1, effectiveOptions.Rows));

        TerminalPtySession? session = null;
        EventHandler<byte[]> outputHandler = (_, bytes) =>
        {
            if (bytes.Length == 0) return;
            var current = Volatile.Read(ref session);
            if (current is not null && Volatile.Read(ref current._disposed) != 0) return;
            if (dispatchToUi is not null)
            {
                dispatchToUi(() =>
                {
                    var s = Volatile.Read(ref session);
                    if (s is null || Volatile.Read(ref s._disposed) == 0)
                        targetBackend.Feed(bytes);
                });
            }
            else
            {
                targetBackend.Feed(bytes);
            }
        };

        ITerminalPty pty;
        try
        {
            pty = TerminalPty.Start(effectiveOptions, outputHandler, onExited);
        }
        catch
        {
            if (ownsBackend)
                targetBackend.Dispose();
            throw;
        }

        var created = new TerminalPtySession(
            pty, targetBackend, disposeBackend: ownsBackend, dispatchToUi: dispatchToUi,
            preSubscribedOutputHandler: outputHandler);
        Volatile.Write(ref session, created);
        return created;
    }

    /// <summary>Resizes both the terminal emulation backend and the underlying OS PTY.</summary>
    public void Resize(int cols, int rows)
    {
        if (Volatile.Read(ref _disposed) != 0 || cols <= 0 || rows <= 0)
            return;

        Backend.Resize(cols, rows);
        Pty.Resize(cols, rows);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        Pty.OutputReceived -= _outputHandler;
        Backend.OutputReady -= OnBackendOutputReady;

        Pty.Dispose();
        if (_disposeBackend)
            Backend.Dispose();
    }

    private void HandleInput(byte[] data)
    {
        if (Volatile.Read(ref _disposed) != 0 || data is null || data.Length == 0)
            return;

        Pty.Write(data);
    }

    private void OnPtyOutputReceived(object? sender, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0 || bytes.Length == 0)
            return;

        var dispatch = _dispatchToUi;
        if (dispatch is not null)
        {
            dispatch(() =>
            {
                if (Volatile.Read(ref _disposed) == 0)
                    Backend.Feed(bytes);
            });
        }
        else
        {
            Backend.Feed(bytes);
        }
    }

    private void OnBackendOutputReady(object? sender, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0 || bytes.Length == 0)
            return;

        Pty.Write(bytes);
    }
}
