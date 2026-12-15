using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace AwA.Arc.AgentDocs;

public sealed record InspectedApi(
    string TypeName,
    string Namespace,
    string AssemblyName,
    string ImplementationPackage,
    string? Registrar,
    IReadOnlyList<ApiPropertyDoc> Properties,
    IReadOnlyList<ApiModelDoc> Models,
    IReadOnlyList<string> SourceFiles);

public static class ReflectionInspector
{
    private static readonly HashSet<string> SharedNames = new(StringComparer.Ordinal)
    {
        "Class", "Style", "Rest", "Ref", "Children", "AsChild", "Key"
    };

    private static readonly IReadOnlyDictionary<string, string> WellKnownPropertyDescriptions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Title"] = "Primary title displayed by the component.",
        ["Subtitle"] = "Secondary descriptive text displayed beneath or beside the title.",
        ["Heading"] = "Primary heading displayed by the component.",
        ["Subheading"] = "Secondary heading displayed beneath the primary heading.",
        ["Headline"] = "Primary headline copy displayed by the component.",
        ["Subheadline"] = "Secondary headline copy displayed beneath the primary headline.",
        ["Description"] = "Descriptive text explaining the content, state, or purpose of the component.",
        ["Label"] = "Visible label text rendered by the control.",
        ["Message"] = "Message text rendered by the component.",
        ["Caption"] = "Caption text rendered with the component.",
        ["Eyebrow"] = "Small leading text shown above the primary headline.",
        ["Badge"] = "Short badge text rendered by the component.",
        ["BrandName"] = "Product or brand name rendered by the component.",
        ["AriaLabel"] = "Accessible name exposed to assistive technology when visible text is insufficient.",
        ["Placeholder"] = "Placeholder text displayed while the input value is empty.",
        ["SearchPlaceholder"] = "Placeholder text displayed in the search input.",
        ["Id"] = "Stable identifier used by the component or host application.",
        ["Value"] = "Current value controlled by the component.",
        ["DefaultValue"] = "Initial value used before the host application or user changes it.",
        ["DefaultOpen"] = "Initial open state used before user interaction changes it.",
        ["Open"] = "Controlled open state; combine with the corresponding change callback to keep state synchronized.",
        ["OpenChanged"] = "Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature.",
        ["OnOpenChange"] = "Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature.",
        ["Disabled"] = "Disables user interaction and applies the component's disabled visual semantics.",
        ["ReadOnly"] = "Prevents editing while preserving normal readability and selection behavior.",
        ["IsLoading"] = "Shows the component's loading state and suppresses normal activation while loading.",
        ["FullWidth"] = "Expands the control to fill the available horizontal space.",
        ["Destructive"] = "Applies destructive-action styling and interaction semantics.",
        ["Icon"] = "Optional icon rendered by the control.",
        ["Variant"] = "Selects the visual or behavioral variant exposed by the component.",
        ["Size"] = "Selects the component size and spacing scale.",
        ["Width"] = "Width of the component or drawing surface, in device-independent units.",
        ["Height"] = "Height of the component or drawing surface, in device-independent units.",
        ["Min"] = "Minimum value accepted by the control.",
        ["Max"] = "Maximum value accepted by the control.",
        ["MotionLevel"] = "Overrides or selects the Arc motion intensity used by this component.",
        ["MotionLevelOverride"] = "Optional per-component override for Arc motion intensity.",
        ["Items"] = "Items rendered or managed by the component.",
        ["Models"] = "Model descriptors rendered or managed by the component.",
        ["Options"] = "Selectable options rendered by the component.",
        ["Labels"] = "Label and localization strings consumed by the component.",
        ["OnClick"] = "Invoked when the user activates the control.",
        ["OnAction"] = "Invoked when the control's primary action is triggered.",
        ["OnSubmit"] = "Invoked when the user submits the current value.",
        ["OnRetry"] = "Invoked when the user requests a retry.",
        ["OnReady"] = "Invoked when the component has completed initialization and is ready for host interaction.",
    };

    private static readonly IReadOnlyDictionary<string, string> WellKnownModelMemberDescriptions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Id"] = "Stable identifier for the model instance.",
        ["Label"] = "Display label shown in the UI.",
        ["Title"] = "Display title shown in the UI.",
        ["Name"] = "Display or lookup name for the model instance.",
        ["Description"] = "Human-readable descriptive text.",
        ["Value"] = "Primary value carried by the model.",
        ["FormattedValue"] = "Display-ready formatted value shown in the UI.",
        ["DeltaPct"] = "Percentage change relative to the comparison period, expressed as a signed percent value.",
        ["ShareFraction"] = "Fraction of the total represented by this item, normally in the range 0 to 1.",
        ["UnitPrefix"] = "Text rendered before formatted numeric values.",
        ["UnitSuffix"] = "Text rendered after formatted numeric values.",
        ["PeriodLabels"] = "Labels corresponding to positions in the time-series data.",
        ["CurrentSeries"] = "Values for the current period or primary series.",
        ["PriorSeries"] = "Values for the comparison or prior-period series.",
        ["Breakdown"] = "Dimension breakdown values associated with the parent model.",
        ["OnClick"] = "Callback invoked when the item is activated.",
        ["OnSelected"] = "Callback invoked when the item is selected.",
    };

    private static readonly NullabilityInfoContext Nullability = new();

    public static InspectedApi Inspect(Type type, IReadOnlyList<ApiPropSpecShim> manualApi, SourceTypeDoc? sourceDoc, IReadOnlyDictionary<string, SourceTypeDoc> sourceDocs)
    {
        object? instance = null;
        try
        {
            if (type.GetConstructor(Type.EmptyTypes) is not null)
            {
                instance = Activator.CreateInstance(type);
            }
        }
        catch
        {
            instance = null;
        }

        var manual = manualApi.ToDictionary(p => p.Name, StringComparer.Ordinal);
        var rows = new List<ApiPropertyDoc>();
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length != 0)
            {
                continue;
            }
            string? declaringNamespace = property.DeclaringType?.Namespace;
            if (declaringNamespace is null || !declaringNamespace.StartsWith("AwA.Arc", StringComparison.Ordinal))
            {
                continue;
            }

            bool writable = property.SetMethod?.IsPublic == true;
            string typeName = PrettyType(property);
            string kind = Classify(property, writable);
            string defaultValue;
            string description;
            if (manual.TryGetValue(property.Name, out var manualProp))
            {
                defaultValue = manualProp.Default;
                description = manualProp.Description;
            }
            else
            {
                defaultValue = instance is null || !writable ? "not extracted" : FormatDefault(SafeGetValue(instance, property));
                description = sourceDoc is not null && sourceDoc.PropertyDocs.TryGetValue(property.Name, out var xmlDoc)
                    ? xmlDoc
                    : FallbackDescription(property, kind);
            }

            rows.Add(new ApiPropertyDoc(
                property.Name,
                typeName,
                defaultValue,
                writable ? "set" : "get",
                kind,
                description));
        }

        string assemblyName = type.Assembly.GetName().Name ?? type.Namespace ?? "AwA.Arc";
        return new InspectedApi(
            type.Name,
            type.Namespace ?? "AwA.Arc",
            assemblyName,
            PackageIdForAssembly(assemblyName),
            FindRegistrar(type.Assembly),
            OrderProperties(rows),
            InspectModels(type, sourceDocs),
            SourceFilesFor(type));
    }

    private static object? SafeGetValue(object instance, PropertyInfo property)
    {
        try
        {
            return property.GetValue(instance);
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyList<ApiPropertyDoc> OrderProperties(List<ApiPropertyDoc> rows)
    {
        static int Rank(ApiPropertyDoc p) => p.Kind switch
        {
            "configuration" => 0,
            "data" => 1,
            "slot" => 2,
            "callback" => 3,
            "shared" => 4,
            _ => 5,
        };
        return rows.OrderBy(Rank).ThenBy(p => p.Name, StringComparer.Ordinal).ToArray();
    }

    private static string Classify(PropertyInfo property, bool writable)
    {
        if (SharedNames.Contains(property.Name))
        {
            return "shared";
        }
        if (!writable)
        {
            return "read-only";
        }
        if (typeof(Delegate).IsAssignableFrom(property.PropertyType) || property.Name.StartsWith("On", StringComparison.Ordinal))
        {
            return "callback";
        }
        if (property.Name is "Children" or "Leading" or "Trailing" or "Header" or "Footer" or "Content" or "ChildContent"
            || property.PropertyType.FullName?.Contains("AwAUI.UI.Node", StringComparison.Ordinal) == true)
        {
            return "slot";
        }
        if (property.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(property.PropertyType))
        {
            return "data";
        }
        return "configuration";
    }

    private static string FallbackDescription(PropertyInfo property, string kind)
    {
        string human = Humanize(property.Name);
        if (WellKnownPropertyDescriptions.TryGetValue(property.Name, out string? wellKnown))
        {
            return wellKnown;
        }
        if (kind == "shared")
        {
            return property.Name switch
            {
                "Class" => "Additional Tailwind/Arc utility classes merged onto the component root.",
                "Style" => "Additional inline style declarations applied to the component root.",
                "Rest" => "Captured unmatched attributes forwarded to the rendered root element.",
                "Ref" => "Element reference used to measure, focus, or otherwise access the rendered root.",
                "Children" => "Child content rendered inside the component.",
                "AsChild" => "Uses the child element as the interactive root instead of rendering an additional wrapper.",
                _ => "Shared component shell property.",
            };
        }
        if (kind == "callback")
        {
            string eventName = property.Name.StartsWith("On", StringComparison.Ordinal) ? Humanize(property.Name[2..]) : human;
            string lowerEvent = eventName.ToLowerInvariant();
            if (lowerEvent.EndsWith(" changed", StringComparison.Ordinal))
            {
                string subject = lowerEvent[..^" changed".Length];
                return $"Invoked after {subject} changes; inspect the delegate signature for the updated value or event payload.";
            }
            if (lowerEvent.EndsWith(" change", StringComparison.Ordinal))
            {
                string subject = lowerEvent[..^" change".Length];
                return $"Invoked after {subject} changes; inspect the delegate signature for the updated value or event payload.";
            }
            return $"Invoked when the {lowerEvent} event occurs; inspect the delegate signature for its event payload.";
        }
        if (kind == "slot")
        {
            return $"Content slot for {human.ToLowerInvariant()}.";
        }
        if (kind == "data")
        {
            return $"Collection or structured {human.ToLowerInvariant()} data consumed by the component.";
        }
        if (property.SetMethod?.IsPublic != true)
        {
            return $"Read-only {human.ToLowerInvariant()} state exposed by the component.";
        }
        if (property.PropertyType == typeof(bool))
        {
            if (property.Name.StartsWith("Show", StringComparison.Ordinal))
            {
                return $"Controls whether the {Humanize(property.Name[4..]).ToLowerInvariant()} is visible.";
            }
            if (property.Name.StartsWith("Is", StringComparison.Ordinal) && property.Name.Length > 2)
            {
                return $"Controls whether the component is in the {Humanize(property.Name[2..]).ToLowerInvariant()} state.";
            }
            if (property.Name.StartsWith("Enable", StringComparison.Ordinal) && property.Name.Length > 6)
            {
                return $"Enables the {Humanize(property.Name[6..]).ToLowerInvariant()} behavior when true.";
            }
            return $"Controls the {human.ToLowerInvariant()} behavior or state.";
        }
        if (property.PropertyType == typeof(string))
        {
            if (property.Name.EndsWith("Label", StringComparison.Ordinal))
            {
                return $"Text used for the {human[..^" label".Length]} label.";
            }
            if (property.Name.EndsWith("Placeholder", StringComparison.Ordinal))
            {
                return "Placeholder text displayed while the input value is empty.";
            }
            return $"Text value controlling the component's {human.ToLowerInvariant()} content.";
        }
        if (property.PropertyType.IsEnum)
        {
            return $"Selects the {human.ToLowerInvariant()} mode or option.";
        }
        return $"Controls the {human.ToLowerInvariant()} setting.";
    }

    private static string Humanize(string name)
    {
        var chars = new List<char>(name.Length + 8);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (i > 0 && char.IsUpper(c) && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                chars.Add(' ');
            }
            chars.Add(char.ToLowerInvariant(c));
        }
        return new string(chars.ToArray());
    }

    private static string PrettyType(PropertyInfo property)
    {
        var info = Nullability.Create(property);
        return PrettyType(property.PropertyType, info);
    }

    private static string PrettyType(Type type, NullabilityInfo? nullability = null)
    {
        if (type.IsGenericParameter)
        {
            return type.Name;
        }
        Type? nullableUnderlying = Nullable.GetUnderlyingType(type);
        if (nullableUnderlying is not null)
        {
            return PrettyType(nullableUnderlying) + "?";
        }
        string result;
        if (type.IsArray)
        {
            result = PrettyType(type.GetElementType()!) + "[]";
        }
        else if (type.IsGenericType)
        {
            string name = type.Name;
            int tick = name.IndexOf('`', StringComparison.Ordinal);
            if (tick >= 0)
            {
                name = name[..tick];
            }
            var args = type.GetGenericArguments().Select(t => PrettyType(t));
            result = $"{name}<{string.Join(", ", args)}>";
        }
        else
        {
            result = type.FullName switch
            {
                "System.String" => "string",
                "System.Boolean" => "bool",
                "System.Byte" => "byte",
                "System.SByte" => "sbyte",
                "System.Int16" => "short",
                "System.UInt16" => "ushort",
                "System.Int32" => "int",
                "System.UInt32" => "uint",
                "System.Int64" => "long",
                "System.UInt64" => "ulong",
                "System.Single" => "float",
                "System.Double" => "double",
                "System.Decimal" => "decimal",
                "System.Object" => "object",
                _ => type.Name,
            };
        }
        if (!type.IsValueType && nullability?.ReadState == NullabilityState.Nullable && !result.EndsWith('?'))
        {
            result += "?";
        }
        return result;
    }

    private static string FormatDefault(object? value)
    {
        if (value is null)
        {
            return "null";
        }
        return value switch
        {
            bool b => b ? "true" : "false",
            string s => $"\"{s}\"",
            char c => $"'{c}'",
            Enum e => $"{e.GetType().Name}.{e}",
            float f => f.ToString("0.###", CultureInfo.InvariantCulture),
            double d => d.ToString("0.###", CultureInfo.InvariantCulture),
            decimal m => m.ToString("0.###", CultureInfo.InvariantCulture),
            int or long or short or byte or uint or ulong or ushort or sbyte => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0",
            string[] { Length: 0 } => "[]",
            IEnumerable collection when value is not string => FormatCollectionDefault(collection),
            _ => value.GetType().Name,
        };
    }

    private static string FormatCollectionDefault(IEnumerable collection)
    {
        if (collection is ICollection known)
        {
            return known.Count == 0 ? "[]" : $"{known.Count.ToString(CultureInfo.InvariantCulture)} items";
        }
        int count = 0;
        var enumerator = collection.GetEnumerator();
        while (enumerator.MoveNext() && count < 4)
        {
            count++;
        }
        return count == 0 ? "[]" : $"{count}+ items";
    }

    private static IReadOnlyList<ApiModelDoc> InspectModels(Type rootType, IReadOnlyDictionary<string, SourceTypeDoc> sourceDocs)
    {
        var found = new Dictionary<string, Type>(StringComparer.Ordinal);
        var visiting = new HashSet<Type>();
        foreach (var property in rootType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            string? declaringNamespace = property.DeclaringType?.Namespace;
            if (declaringNamespace is null || !declaringNamespace.StartsWith("AwA.Arc", StringComparison.Ordinal))
            {
                continue;
            }
            CollectModelType(property.PropertyType, rootType, found, visiting, depth: 0);
        }
        return found.Values
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Take(48)
            .Select(t => DescribeModel(t, sourceDocs))
            .ToArray();
    }

    private static void CollectModelType(Type type, Type rootType, Dictionary<string, Type> found, HashSet<Type> visiting, int depth)
    {
        if (depth > 3)
        {
            return;
        }
        Type? nullableUnderlying = Nullable.GetUnderlyingType(type);
        if (nullableUnderlying is not null)
        {
            CollectModelType(nullableUnderlying, rootType, found, visiting, depth);
            return;
        }
        if (type.IsArray)
        {
            CollectModelType(type.GetElementType()!, rootType, found, visiting, depth + 1);
            return;
        }
        if (type.IsGenericType)
        {
            if (IsArcModelType(type, rootType))
            {
                AddModelType(type, rootType, found, visiting, depth);
            }
            foreach (var argument in type.GetGenericArguments())
            {
                CollectModelType(argument, rootType, found, visiting, depth + 1);
            }
            return;
        }
        if (IsArcModelType(type, rootType))
        {
            AddModelType(type, rootType, found, visiting, depth);
        }
    }

    private static bool IsArcModelType(Type type, Type rootType)
    {
        string? ns = type.Namespace;
        if (type == rootType || ns is null || !ns.StartsWith("AwA.Arc", StringComparison.Ordinal) || ns.StartsWith("AwA.Arc.Gallery", StringComparison.Ordinal))
        {
            return false;
        }
        if (typeof(Delegate).IsAssignableFrom(type) || type is { IsAbstract: true, IsSealed: true })
        {
            return false;
        }
        if (type.Name.EndsWith("Renderer", StringComparison.Ordinal) || type.Name.EndsWith("Engine", StringComparison.Ordinal) || type.Name.EndsWith("Controls", StringComparison.Ordinal))
        {
            return false;
        }
        return type.IsEnum || type.IsValueType || type.IsClass;
    }

    private static void AddModelType(Type type, Type rootType, Dictionary<string, Type> found, HashSet<Type> visiting, int depth)
    {
        string key = type.FullName ?? type.Name;
        if (!found.TryAdd(key, type) || !visiting.Add(type))
        {
            return;
        }
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            CollectModelType(property.PropertyType, rootType, found, visiting, depth + 1);
        }
        visiting.Remove(type);
    }

    private static string FallbackModelMemberDescription(PropertyInfo property)
    {
        if (WellKnownModelMemberDescriptions.TryGetValue(property.Name, out string? wellKnown))
        {
            return wellKnown;
        }
        if (typeof(Delegate).IsAssignableFrom(property.PropertyType))
        {
            return "Callback supplied by the consuming application; inspect the delegate signature for its payload.";
        }
        if (property.PropertyType == typeof(string))
        {
            return "Text data supplied by the consuming application.";
        }
        if (property.PropertyType == typeof(bool))
        {
            return "Boolean state or feature flag supplied by the consuming application.";
        }
        if (property.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(property.PropertyType))
        {
            return "Collection data supplied by the consuming application.";
        }
        if (property.PropertyType.IsPrimitive || property.PropertyType == typeof(decimal))
        {
            return "Numeric value supplied by the consuming application.";
        }
        return "Structured data supplied by the consuming application.";
    }

    private static ApiModelDoc DescribeModel(Type type, IReadOnlyDictionary<string, SourceTypeDoc> sourceDocs)
    {
        SourceTypeDoc? sourceDoc = null;
        string fullName = (type.FullName ?? type.Name).Replace('+', '.');
        if (!sourceDocs.TryGetValue(fullName, out sourceDoc))
        {
            sourceDocs.TryGetValue(type.Name, out sourceDoc);
        }
        string kind = type.IsEnum ? "enum" : type.IsValueType ? "struct" : type.IsClass && type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Any(m => m.Name == "PrintMembers") ? "record" : "class";
        var members = new List<ApiModelMemberDoc>();
        if (type.IsEnum)
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                object? raw = field.GetRawConstantValue();
                members.Add(new ApiModelMemberDoc(field.Name, "", sourceDoc?.PropertyDocs.GetValueOrDefault(field.Name) ?? "", raw is null ? null : Convert.ToString(raw, CultureInfo.InvariantCulture)));
            }
        }
        else
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (property.GetIndexParameters().Length != 0)
                {
                    continue;
                }
                members.Add(new ApiModelMemberDoc(
                    property.Name,
                    PrettyType(property),
                    sourceDoc is not null && sourceDoc.PropertyDocs.TryGetValue(property.Name, out var xmlDoc)
                        ? xmlDoc
                        : FallbackModelMemberDescription(property),
                    null));
            }
        }
        return new ApiModelDoc(
            type.Name,
            kind,
            sourceDoc?.Summary ?? $"Public {kind} used by the component API.",
            members);
    }

    private static string PackageIdForAssembly(string assemblyName)
        => assemblyName.StartsWith("AwA.Arc", StringComparison.Ordinal)
            ? "AwAUI.Arc" + assemblyName["AwA.Arc".Length..]
            : assemblyName;

    internal static string? FindRegistrar(Assembly assembly)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray();
        }
        return types
            .Where(t => t is { IsAbstract: true, IsSealed: true, IsPublic: true } && t.Name.EndsWith("Controls", StringComparison.Ordinal))
            .Where(t => t.GetMethod("Register", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is not null)
            .OrderBy(t => t.Name == "ArcControls" ? 0 : 1)
            .ThenBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => $"{t.FullName}.Register()")
            .FirstOrDefault();
    }

    private static IReadOnlyList<string> SourceFilesFor(Type type)
    {
        // PDB document information is intentionally not relied on. The source scanner supplies precise files;
        // this fallback remains useful when a type is only available through the compiled assembly.
        return [$"src/{type.Assembly.GetName().Name}/**/{type.Name}.cs"];
    }
}

public sealed record ApiPropSpecShim(string Name, string Type, string Default, string Description);
