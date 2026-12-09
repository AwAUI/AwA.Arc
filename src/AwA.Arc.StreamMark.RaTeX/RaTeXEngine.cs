using System.Runtime.InteropServices;
using System.Text.Json;

namespace StreamMark.RaTeX;

public readonly record struct MathLayoutResult(DisplayList? DisplayList, string? Error)
{
    public bool IsSuccess => DisplayList is not null;
}

/// <summary>RaTeX 排版入口。线程安全：原生库的错误状态是线程局部的。</summary>
public static class RaTeXEngine
{
    private static volatile string? s_nativeLoadError;

    public static MathLayoutResult Layout(string latex, bool displayMode) => Layout(latex, displayMode, null);

    public static unsafe MathLayoutResult Layout(string latex, bool displayMode, DisplayColor? defaultColor)
    {
        ArgumentNullException.ThrowIfNull(latex);
        if (s_nativeLoadError is { } loadError)
        {
            return new MathLayoutResult(null, loadError);
        }

        RaTeXNative.RatexColor color = default;
        if (defaultColor is { } c)
        {
            color = new RaTeXNative.RatexColor { R = c.R, G = c.G, B = c.B, A = c.A };
        }
        var options = new RaTeXNative.RatexOptions
        {
            StructSize = (nuint)sizeof(RaTeXNative.RatexOptions),
            DisplayMode = displayMode ? 1 : 0,
            Color = defaultColor is null ? null : &color,
        };
        RaTeXNative.RatexResult result;
        try
        {
            result = RaTeXNative.ParseAndLayout(latex, &options);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            s_nativeLoadError = ex.Message;
            return new MathLayoutResult(null, ex.Message);
        }
        if (result.ErrorCode != 0 || result.Data is null)
        {
            var error = Marshal.PtrToStringUTF8((nint)RaTeXNative.GetLastError());
            return new MathLayoutResult(null, error ?? $"RaTeX error {result.ErrorCode}");
        }
        try
        {
            var json = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(result.Data);
            var list = JsonSerializer.Deserialize(json, DisplayListJsonContext.Default.DisplayList);
            return list is null ? new MathLayoutResult(null, "Empty display list") : new MathLayoutResult(list, null);
        }
        finally
        {
            RaTeXNative.FreeDisplayList(result.Data);
        }
    }
}
