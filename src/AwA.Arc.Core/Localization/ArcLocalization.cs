using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using AwAUI.Localization;
using AwAUI.Localization.Json;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Bridge between AwA.Arc components and the <see cref="AwAUI.Localization"/> runtime.
/// <para>
/// Each Arc package embeds its own <c>en</c> and <c>zh-Hans</c> catalog (<c>AwA.Arc.Localization.{culture}.json</c>).
/// Register the packages a host uses with <see cref="AddArcLocalization(LocalizationManager, Assembly[])"/> so unused
/// package catalogs are never loaded or embedded in a single core payload.
/// </para>
/// </summary>
public static class ArcLocalization
{
    /// <summary>Manifest resource name pattern of each Arc package's built-in catalogs.</summary>
    public const string ResourcePattern = "AwA.Arc.Localization.{culture}.json";

    private static readonly ConditionalWeakTable<LocalizationManager, ManagerState> s_states = new();
    private static readonly ConcurrentDictionary<string, CultureInfo> s_cultures = new(StringComparer.OrdinalIgnoreCase);

    private sealed class ManagerState
    {
        public readonly object Gate = new();
        public readonly HashSet<Assembly> Assemblies = new();
        public readonly Dictionary<(Type Type, string Culture), object> Cache = new();
        public int CacheVersion = -1;
        public int SourcesVersion = -1;
        public bool HasSources;
    }

    /// <summary>
    /// Gets or creates a <see cref="CultureInfo"/> for <paramref name="name"/>. Under
    /// <c>InvariantGlobalization=true</c> (for example NetWasm), named cultures cannot be created by .NET;
    /// this helper returns a lightweight named culture with a fallback parent chain so catalog lookup still works.
    /// </summary>
    public static CultureInfo GetCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CultureInfo.InvariantCulture;
        string normalized = LocalizationSource.NormalizeCultureName(name);
        try
        {
            return CultureInfo.GetCultureInfo(normalized);
        }
        catch (CultureNotFoundException)
        {
        }
        catch (ArgumentException)
        {
        }
        return s_cultures.GetOrAdd(normalized, static n => CreateInvariantNamedCulture(n));
    }

    private static CultureInfo CreateInvariantNamedCulture(string name)
    {
        if (string.Equals(name, "en", StringComparison.OrdinalIgnoreCase))
        {
            return new NamedCulture("en", CultureInfo.InvariantCulture);
        }
        // Called only after GetCulture's s_cultures.GetOrAdd; normalize zh aliases to zh-Hans and fall back to en.
        if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return s_cultures.GetOrAdd("zh-Hans", static _ => new NamedCulture("zh-Hans", GetCulture("en")));
        }
        return s_cultures.GetOrAdd("en", static _ => new NamedCulture("en", CultureInfo.InvariantCulture));
    }

    private sealed class NamedCulture : CultureInfo
    {
        private readonly string _name;
        private readonly CultureInfo _parent;

        public NamedCulture(string name, CultureInfo parent)
            : base(string.Empty, useUserOverride: false)
        {
            _name = name;
            _parent = parent;
        }

        public override string Name => _name;

        public override CultureInfo Parent => _parent;

        public override string ToString() => _name;
    }

    /// <summary>Switches culture using <see cref="GetCulture"/>, safe under <c>InvariantGlobalization=true</c>.</summary>
    public static void SetArcCulture(this LocalizationManager manager, string? cultureName)
    {
        ArgumentNullException.ThrowIfNull(manager);
        manager.SetCulture(GetCulture(cultureName));
    }

    /// <summary>Creates a manager with the given culture/fallback culture, optionally pre-registering Arc catalogs.</summary>
    public static LocalizationManager CreateManager(
        CultureInfo? culture = null,
        CultureInfo? fallbackCulture = null,
        params Assembly[] assemblies)
    {
        var manager = new LocalizationManager(culture, fallbackCulture);
        if (assemblies is { Length: > 0 })
        {
            manager.AddArcLocalization(assemblies);
        }
        return manager;
    }

    /// <summary>
    /// Registers Arc package catalogs on <paramref name="manager"/> for the given assemblies. Register the packages a
    /// host uses (for example <c>typeof(WalletStack).Assembly</c>); registration is idempotent per manager/assembly.
    /// </summary>
    public static LocalizationManager AddArcLocalization(this LocalizationManager manager, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(manager);
        if (assemblies is not null)
        {
            for (int i = 0; i < assemblies.Length; i++)
            {
                EnsureCatalogs(manager, assemblies[i] ?? throw new ArgumentNullException(nameof(assemblies)));
            }
        }
        return manager;
    }

    private static readonly LocalizationManager s_untouchedManager =
        new(CultureInfo.InvariantCulture, CultureInfo.InvariantCulture);

    /// <summary>
    /// Resolves the localization manager that applies to <paramref name="component"/>. When there is no
    /// <see cref="LocalizationProvider"/> and <see cref="LocalizationManager.Default"/> has not been configured,
    /// labels keep their built-in English defaults (backward-compatible behavior).
    /// </summary>
    public static LocalizationManager ResolveManager(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        var manager = component.UseLocalization();
        if (ReferenceEquals(manager, LocalizationManager.Default)
            && !HasSources(manager)
            && string.Equals(manager.Culture.Name, CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase))
        {
            return s_untouchedManager;
        }
        return manager;
    }

    private static bool HasSources(LocalizationManager manager)
    {
        int version = manager.Version.Value;
        var state = s_states.GetValue(manager, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (state.SourcesVersion != version)
            {
                state.HasSources = manager.Sources.Count > 0;
                state.SourcesVersion = version;
            }
            return state.HasSources;
        }
    }

    /// <summary>
    /// Returns a cached labels instance for <typeparamref name="T"/> keyed by manager, culture name and data version,
    /// and tracks the current culture/version so callers inside <c>Build()</c> rebuild reactively.
    /// </summary>
    public static T GetLabels<T>(LocalizationManager localization, Func<LocalizationManager, T> factory)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(factory);

        CultureInfo culture = localization.Culture;
        int version = localization.Version.Value;
        var state = s_states.GetValue(localization, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (state.CacheVersion != version)
            {
                state.Cache.Clear();
                state.CacheVersion = version;
            }
            var key = (typeof(T), culture.Name);
            if (state.Cache.TryGetValue(key, out object? cached))
            {
                return (T)cached;
            }
            T value = factory(localization);
            state.Cache[key] = value;
            return value;
        }
    }

    private static void EnsureCatalogs(LocalizationManager manager, Assembly assembly)
    {
        var state = s_states.GetValue(manager, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (!state.Assemblies.Add(assembly)) return;
        }
        if (!HasCatalogResource(assembly)) return;
        var source = JsonLocalizationSource.FromEmbeddedResources(assembly, ResourcePattern);
        source.Name = "arc:" + assembly.GetName().Name;
        manager.AddSource(source);
    }

    private static bool HasCatalogResource(Assembly assembly)
    {
        if (assembly.IsDynamic) return false;
        string[] names = assembly.GetManifestResourceNames();
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i].StartsWith("AwA.Arc.Localization.", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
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
}
