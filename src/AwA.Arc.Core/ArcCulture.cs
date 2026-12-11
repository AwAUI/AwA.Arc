using System;
using System.Globalization;

namespace AwA.Arc;

/// <summary>
/// Culture lookup helper that is safe under <c>InvariantGlobalization=true</c> (such as NetWasm
/// and minimal NativeAOT containers without ICU data), falling back to <see cref="CultureInfo.InvariantCulture"/>
/// instead of throwing <see cref="CultureNotFoundException"/>.
/// </summary>
public static class ArcCulture
{
    public static CultureInfo EnUs { get; } = Get("en-US");

    public static CultureInfo Get(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CultureInfo.InvariantCulture;
        }
        try
        {
            return CultureInfo.GetCultureInfo(name.Trim());
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
        catch (ArgumentException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
