using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;
using AwAUI.Localization.Json;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Bridge between AwA.Arc components and the <see cref="AwAUI.Localization"/> runtime.
/// <para>
/// Built-in Arc catalogs (<c>en</c> and <c>zh-Hans</c>) are embedded in this assembly; call
/// <see cref="AddArcLocalization"/> on an application's <see cref="LocalizationManager"/> (or
/// <see cref="CreateManager"/>) to register them. Every helper accepts an English default pattern,
/// so components keep rendering their built-in English copy when no catalog/source is registered.
/// </para>
/// </summary>
public static class ArcLocalization
{
    /// <summary>Manifest resource name pattern of the built-in Arc catalogs.</summary>
    public const string ResourcePattern = "AwA.Arc.Core.Localization.{culture}.json";

    private static readonly string[] s_partAreas =
    [
        "ExtrasPro", "Agents", "MultiModal", "OpsA", "OpsB", "WritingA", "WritingB",
        "GrowthA", "MotionSurfaces", "VisualsA", "VisualsB",
    ];

    /// <summary>Creates a source that loads the built-in Arc catalogs embedded in this assembly.</summary>
    public static JsonLocalizationSource CreateDefaultSource()
    {
        var source = JsonLocalizationSource.FromEmbeddedResources(typeof(ArcLocalization).Assembly, ResourcePattern);
        source.Name = "arc:builtin";
        return source;
    }

    private static JsonLocalizationSource CreatePartSource(string area)
    {
        var source = JsonLocalizationSource.FromEmbeddedResources(
            typeof(ArcLocalization).Assembly, "AwA.Arc.Core.Localization.Parts.{culture}." + area + ".json");
        source.Name = "arc:builtin:" + area;
        return source;
    }

    /// <summary>
    /// Registers the built-in Arc catalogs on <paramref name="manager"/>. Add custom sources after this call
    /// so application overrides win over Arc's default translations.
    /// </summary>
    public static LocalizationManager AddArcLocalization(this LocalizationManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        manager.AddSource(CreateDefaultSource());
        for (int i = 0; i < s_partAreas.Length; i++)
        {
            manager.AddSource(CreatePartSource(s_partAreas[i]));
        }
        return manager;
    }

    /// <summary>Creates a manager preloaded with the built-in Arc catalogs.</summary>
    public static LocalizationManager CreateManager(CultureInfo? culture = null, CultureInfo? fallbackCulture = null) =>
        new LocalizationManager(culture, fallbackCulture).AddArcLocalization();

    /// <summary>Resolves the localization manager that applies to <paramref name="component"/>.</summary>
    public static LocalizationManager ResolveManager(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return component.UseLocalization();
    }

    /// <summary>Translates <paramref name="key"/> using the manager that applies to <paramref name="component"/>.</summary>
    public static string Text(Component component, string key, string englishDefault, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args));

    /// <summary>Translates <paramref name="key"/> with named arguments.</summary>
    public static string Text(Component component, string key, string englishDefault, IReadOnlyDictionary<string, object?> namedArgs) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(null, namedArgs));

    /// <summary>Translates <paramref name="key"/> using a manager (used by <c>*Labels</c> factories).</summary>
    public static string Text(LocalizationManager manager, string key, string englishDefault, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args));
    }

    /// <summary>Translates <paramref name="key"/> with named arguments using a manager.</summary>
    public static string Text(LocalizationManager manager, string key, string englishDefault, IReadOnlyDictionary<string, object?> namedArgs)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(null, namedArgs));
    }

    /// <summary>Plural translation (integral count).</summary>
    public static string Plural(Component component, string key, string englishDefault, long count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation (fractional count).</summary>
    public static string Plural(Component component, string key, string englishDefault, double count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation (decimal count preserving visible decimals).</summary>
    public static string Plural(Component component, string key, string englishDefault, decimal count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation using a manager.</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, long count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }

    /// <summary>Plural translation using a manager (fractional count).</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, double count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }

    /// <summary>Plural translation using a manager (decimal count).</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, decimal count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }

    /// <summary>
    /// Resolves the culture used for number/date formatting: an explicit component override wins, otherwise
    /// the active localization manager's culture is used.
    /// </summary>
    public static CultureInfo ResolveCulture(Component component, CultureInfo? explicitCulture) =>
        explicitCulture ?? ResolveManager(component).Culture;

    /// <summary>Whether the active localization culture is written right-to-left.</summary>
    public static bool IsRightToLeft(Component component) => ResolveManager(component).IsRightToLeft.Value;
}
