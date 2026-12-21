using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AwA.Arc.Dock;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> ensuring 100% NativeAOT and trimming-safe
/// serialization for <see cref="DockWorkspace"/> layouts.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(DockLayoutSnapshot))]
[JsonSerializable(typeof(DockNodeSnapshot))]
[JsonSerializable(typeof(DockFloatSnapshot))]
[JsonSerializable(typeof(DockAutoHideSnapshot))]
[JsonSerializable(typeof(DockMdiWindowSnapshot))]
[JsonSerializable(typeof(List<DockNodeSnapshot>))]
[JsonSerializable(typeof(List<DockFloatSnapshot>))]
[JsonSerializable(typeof(List<DockAutoHideSnapshot>))]
[JsonSerializable(typeof(List<DockMdiWindowSnapshot>))]
[JsonSerializable(typeof(List<string>))]
public sealed partial class DockJsonContext : JsonSerializerContext
{
}
