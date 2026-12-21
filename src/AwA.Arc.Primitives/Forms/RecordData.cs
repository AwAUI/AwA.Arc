using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>
/// Reflection-free, NativeAOT-safe key/value accessor used by <see cref="CalculatedFieldsEngine"/>
/// and <see cref="RecordEditor"/> to bind ordinary objects or dictionaries without ORM coupling.
/// </summary>
public interface IRecordData
{
    /// <summary>Ordered field keys exposed by this record.</summary>
    IReadOnlyList<string> Keys { get; }

    /// <summary>Reads the field value for <paramref name="key"/>, or null when unset.</summary>
    object? GetValue(string key);

    /// <summary>Writes the field value for <paramref name="key"/>.</summary>
    void SetValue(string key, object? value);

    /// <summary>Captures a shallow value snapshot for dirty comparison and rollback.</summary>
    IReadOnlyDictionary<string, object?> CreateSnapshot();

    /// <summary>Restores field values from a previously captured snapshot.</summary>
    void RestoreSnapshot(IReadOnlyDictionary<string, object?> snapshot);
}

/// <summary>Reflection-free <see cref="IRecordData"/> backed by an <see cref="IDictionary{TKey, TValue}"/>.</summary>
public sealed class DictionaryRecordData : IRecordData
{
    private readonly IDictionary<string, object?> _values;

    public DictionaryRecordData(IDictionary<string, object?>? values = null)
    {
        _values = values ?? new Dictionary<string, object?>(StringComparer.Ordinal);
    }

    /// <summary>Underlying dictionary instance.</summary>
    public IDictionary<string, object?> BackingDictionary => _values;

    /// <inheritdoc />
    public IReadOnlyList<string> Keys
    {
        get
        {
            var keys = new string[_values.Count];
            int idx = 0;
            foreach (var key in _values.Keys) keys[idx++] = key;
            return keys;
        }
    }

    /// <inheritdoc />
    public object? GetValue(string key)
        => _values.TryGetValue(key, out var val) ? val : null;

    /// <inheritdoc />
    public void SetValue(string key, object? value)
        => _values[key] = value;

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> CreateSnapshot()
    {
        var copy = new Dictionary<string, object?>(_values.Count, StringComparer.Ordinal);
        foreach (var kv in _values) copy[kv.Key] = kv.Value;
        return copy;
    }

    /// <inheritdoc />
    public void RestoreSnapshot(IReadOnlyDictionary<string, object?> snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _values.Clear();
        foreach (var kv in snapshot) _values[kv.Key] = kv.Value;
    }

    /// <summary>Creates a deep copy of the dictionary record (shallow field clone).</summary>
    public DictionaryRecordData Clone()
    {
        var copy = new Dictionary<string, object?>(_values.Count, StringComparer.Ordinal);
        foreach (var kv in _values) copy[kv.Key] = kv.Value;
        return new DictionaryRecordData(copy);
    }
}

/// <summary>Typed getter/setter descriptor for binding a property of <typeparamref name="T"/> without reflection.</summary>
public sealed record RecordFieldAccessor<T>(
    string Key,
    Func<T, object?> Getter,
    Action<T, object?>? Setter = null);

/// <summary>Reflection-free <see cref="IRecordData"/> adapter wrapping an ordinary object instance via typed delegates.</summary>
public sealed class ObjectRecordData<T> : IRecordData
{
    private readonly T _target;
    private readonly Dictionary<string, RecordFieldAccessor<T>> _map;
    private readonly string[] _keys;

    public ObjectRecordData(T target, IReadOnlyList<RecordFieldAccessor<T>> accessors)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(accessors);
        _target = target;
        _map = new Dictionary<string, RecordFieldAccessor<T>>(accessors.Count, StringComparer.Ordinal);
        _keys = new string[accessors.Count];
        for (int i = 0; i < accessors.Count; i++)
        {
            var acc = accessors[i];
            _map[acc.Key] = acc;
            _keys[i] = acc.Key;
        }
    }

    /// <summary>Wrapped target object instance.</summary>
    public T Target => _target;

    /// <inheritdoc />
    public IReadOnlyList<string> Keys => _keys;

    /// <inheritdoc />
    public object? GetValue(string key)
        => _map.TryGetValue(key, out var acc) ? acc.Getter(_target) : null;

    /// <inheritdoc />
    public void SetValue(string key, object? value)
    {
        if (_map.TryGetValue(key, out var acc) && acc.Setter is { } setter)
        {
            setter(_target, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> CreateSnapshot()
    {
        var copy = new Dictionary<string, object?>(_keys.Length, StringComparer.Ordinal);
        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            copy[key] = _map[key].Getter(_target);
        }
        return copy;
    }

    /// <inheritdoc />
    public void RestoreSnapshot(IReadOnlyDictionary<string, object?> snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            if (_map[key].Setter is { } setter && snapshot.TryGetValue(key, out var value))
            {
                setter(_target, value);
            }
        }
    }
}

/// <summary>Reflection-free builder for registering typed accessors on <see cref="ObjectRecordData{T}"/>.</summary>
public sealed class RecordSchemaBuilder<T>
{
    private readonly List<RecordFieldAccessor<T>> _accessors = new();

    /// <summary>Registers a strongly-typed field getter and optional setter.</summary>
    public RecordSchemaBuilder<T> Field<TValue>(
        string key,
        Func<T, TValue> getter,
        Action<T, TValue>? setter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(getter);
        _accessors.Add(new RecordFieldAccessor<T>(
            key,
            target => getter(target),
            setter is null ? null : (target, raw) => setter(target, RecordValueConvert.ConvertTo<TValue>(raw))));
        return this;
    }

    /// <summary>Returns the immutable accessor list for reuse across multiple <see cref="ObjectRecordData{T}"/> instances.</summary>
    public IReadOnlyList<RecordFieldAccessor<T>> Build() => _accessors.ToArray();

    /// <summary>Binds a concrete <paramref name="instance"/> using the registered accessors.</summary>
    public ObjectRecordData<T> Bind(T instance) => new(instance, _accessors.ToArray());
}

/// <summary>AOT-safe primitive value conversion helpers (zero reflection).</summary>
public static class RecordValueConvert
{
    /// <summary>Converts an untyped field value to <see cref="decimal"/>, returning <paramref name="fallback"/> if empty or invalid.</summary>
    public static decimal ReadDecimal(IRecordData data, string key, decimal fallback = 0m)
    {
        ArgumentNullException.ThrowIfNull(data);
        return ToDecimal(data.GetValue(key)) ?? fallback;
    }

    /// <summary>Converts an untyped object to <see cref="decimal"/>? without reflection.</summary>
    public static decimal? ToDecimal(object? value) => value switch
    {
        null => null,
        decimal d => d,
        int i => i,
        long l => l,
        short s => s,
        byte b => b,
        double db when double.IsFinite(db) => (decimal)db,
        float f when float.IsFinite(f) => (decimal)f,
        string str when decimal.TryParse(str.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) => parsed,
        _ => null,
    };

    /// <summary>Converts an untyped object to <see cref="double"/>? without reflection.</summary>
    public static double? ToDouble(object? value) => value switch
    {
        null => null,
        double db => double.IsFinite(db) ? db : null,
        float f => float.IsFinite(f) ? f : null,
        decimal d => (double)d,
        int i => i,
        long l => l,
        string str when double.TryParse(str.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed) && double.IsFinite(parsed) => parsed,
        _ => null,
    };

    /// <summary>Converts an untyped object to <see cref="DateOnly"/>? without reflection.</summary>
    public static DateOnly? ToDateOnly(object? value) => value switch
    {
        null => null,
        DateOnly d => d,
        DateTime dt => DateOnly.FromDateTime(dt),
        DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
        string str when DateOnly.TryParse(str.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
        _ => null,
    };

    /// <summary>Converts an untyped object to <see cref="bool"/> without reflection.</summary>
    public static bool ToBoolean(object? value) => value switch
    {
        bool b => b,
        int i => i != 0,
        string str when bool.TryParse(str.Trim(), out var parsed) => parsed,
        _ => false,
    };

    /// <summary>Formats an untyped object using invariant culture.</summary>
    public static string ToDisplayString(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    /// <summary>Compares two record field values with numeric normalization (e.g. 10m == 10.0m, 10 == 10m).</summary>
    public static bool ValuesEqual(object? a, object? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a is string sa && b is string sb) return string.Equals(sa, sb, StringComparison.Ordinal);
        if (ToDecimal(a) is { } da && ToDecimal(b) is { } db && a is not string && b is not string)
        {
            return da == db;
        }
        return Equals(a, b);
    }

    /// <summary>Converts <paramref name="raw"/> to <typeparamref name="TValue"/> using explicit AOT-safe checks.</summary>
    internal static TValue ConvertTo<TValue>(object? raw)
    {
        if (raw is TValue typed) return typed;
        if (raw is null) return default!;

        var t = typeof(TValue);
        if (t == typeof(string)) return (TValue)(object)ToDisplayString(raw);
        if (t == typeof(decimal) || t == typeof(decimal?))
        {
            var dec = ToDecimal(raw);
            if (dec.HasValue) return (TValue)(object)dec.Value;
            return default!;
        }
        if (t == typeof(double) || t == typeof(double?))
        {
            var db = ToDouble(raw);
            if (db.HasValue) return (TValue)(object)db.Value;
            return default!;
        }
        if (t == typeof(int) || t == typeof(int?))
        {
            var dec = ToDecimal(raw);
            if (dec.HasValue) return (TValue)(object)(int)Math.Round(dec.Value, 0, MidpointRounding.AwayFromZero);
            return default!;
        }
        if (t == typeof(long) || t == typeof(long?))
        {
            var dec = ToDecimal(raw);
            if (dec.HasValue) return (TValue)(object)(long)Math.Round(dec.Value, 0, MidpointRounding.AwayFromZero);
            return default!;
        }
        if (t == typeof(bool) || t == typeof(bool?))
        {
            return (TValue)(object)ToBoolean(raw);
        }
        if (t == typeof(DateOnly) || t == typeof(DateOnly?))
        {
            var dt = ToDateOnly(raw);
            if (dt.HasValue) return (TValue)(object)dt.Value;
            return default!;
        }

        return default!;
    }
}
