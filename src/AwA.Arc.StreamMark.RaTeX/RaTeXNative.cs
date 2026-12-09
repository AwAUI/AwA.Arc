using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;

namespace StreamMark.RaTeX;

/// <summary>RaTeX C ABI。</summary>
internal static unsafe partial class RaTeXNative
{
    private const string Library = "ratex_ffi";

    static RaTeXNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(RaTeXNative).Assembly, ResolveLibrary);
    }

    private static IntPtr ResolveLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!string.Equals(libraryName, Library, StringComparison.Ordinal))
        {
            return IntPtr.Zero;
        }

        if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out var defaultHandle))
        {
            return defaultHandle;
        }

        var fileName = GetNativeFileName();
        var rids = GetCandidateRids();
        var baseDirs = GetCandidateBaseDirectories(assembly);

        foreach (var baseDir in baseDirs)
        {
            var direct = Path.Combine(baseDir, fileName);
            if (File.Exists(direct) && NativeLibrary.TryLoad(direct, out var directHandle))
            {
                return directHandle;
            }

            foreach (var rid in rids)
            {
                var candidate = Path.Combine(baseDir, "runtimes", rid, "native", fileName);
                if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out var ridHandle))
                {
                    return ridHandle;
                }
            }
        }

        return IntPtr.Zero;
    }

    private static string GetNativeFileName()
    {
        if (OperatingSystem.IsMacOS()) return "libratex_ffi.dylib";
        if (OperatingSystem.IsWindows()) return "ratex_ffi.dll";
        return "libratex_ffi.so";
    }

    private static IReadOnlyList<string> GetCandidateRids()
    {
        var list = new List<string>(4);
        var current = RuntimeInformation.RuntimeIdentifier;
        if (!string.IsNullOrEmpty(current))
        {
            list.Add(current);
        }

        var arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.Arm64 => "arm64",
            Architecture.X64 => "x64",
            Architecture.X86 => "x86",
            Architecture.Arm => "arm",
            _ => null,
        };

        string? os = OperatingSystem.IsMacOS() ? "osx"
            : OperatingSystem.IsWindows() ? "win"
            : OperatingSystem.IsLinux() ? "linux"
            : null;

        if (os is not null && arch is not null)
        {
            var portable = $"{os}-{arch}";
            if (!list.Contains(portable, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(portable);
            }
        }

        if (os is not null && !list.Contains(os, StringComparer.OrdinalIgnoreCase))
        {
            list.Add(os);
        }

        return list;
    }

    [UnconditionalSuppressMessage("SingleFile", "IL3000:Avoid accessing Assembly file path when publishing as a single file",
        Justification = "Assembly.Location is only used as an optional fallback and empty values are skipped.")]
    private static IReadOnlyList<string> GetCandidateBaseDirectories(Assembly assembly)
    {
        var list = new List<string>(2);
        var appBase = AppContext.BaseDirectory;
        if (!string.IsNullOrEmpty(appBase))
        {
            list.Add(appBase);
        }

#pragma warning disable IL3000 // Single-file / NativeAOT returns empty string for Assembly.Location; safely skipped below.
        var asmLoc = assembly.Location;
#pragma warning restore IL3000
        if (!string.IsNullOrEmpty(asmLoc))
        {
            var asmDir = Path.GetDirectoryName(asmLoc);
            if (!string.IsNullOrEmpty(asmDir) && !list.Contains(asmDir, StringComparer.Ordinal))
            {
                list.Add(asmDir);
            }
        }

        return list;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RatexColor
    {
        public float R, G, B, A;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RatexOptions
    {
        public nuint StructSize;
        public int DisplayMode;
        public RatexColor* Color;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RatexResult
    {
        public byte* Data;
        public int ErrorCode;
    }

    [LibraryImport(Library, EntryPoint = "ratex_parse_and_layout", StringMarshalling = StringMarshalling.Utf8)]
    public static partial RatexResult ParseAndLayout(string latex, RatexOptions* options);

    [LibraryImport(Library, EntryPoint = "ratex_free_display_list")]
    public static partial void FreeDisplayList(byte* json);

    [LibraryImport(Library, EntryPoint = "ratex_get_last_error")]
    public static partial byte* GetLastError();
}
