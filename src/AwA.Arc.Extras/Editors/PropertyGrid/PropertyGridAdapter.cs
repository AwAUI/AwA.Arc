using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace AwA.Arc;

/// <summary>
/// Reflection-free, NativeAOT-safe property source adapter for <see cref="PropertyGrid"/>.
/// Implement directly or construct via <see cref="PropertyGridObjectBinding{T}"/> with typed lambdas.
/// </summary>
public interface IPropertyGridSource
{
    /// <summary>Returns the current property descriptors and values.</summary>
    IReadOnlyList<PropertyGridItem> GetItems();

    /// <summary>Applies an updated value for <paramref name="key"/>.</summary>
    void SetValue(string key, object? value);

    /// <summary>Resets <paramref name="key"/> to its default value, if supported.</summary>
    void ResetValue(string key);

    /// <summary>Raised when the underlying source mutates externally (e.g. via <see cref="INotifyPropertyChanged"/>).</summary>
    event EventHandler? SourceChanged;
}

/// <summary>Typed, reflection-free descriptor binding one property on <typeparamref name="T"/>.</summary>
public sealed class PropertyGridPropertyBinding<T>
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required PropertyGridKind Kind { get; init; }
    public required Func<T, object?> Getter { get; init; }
    public Action<T, object?>? Setter { get; init; }
    public string Category { get; init; } = "General";
    public string? Description { get; init; }
    public object? DefaultValue { get; init; }
    public IReadOnlyList<string>? Choices { get; init; }
    public double Min { get; init; }
    public double Max { get; init; } = 100;
    public double Step { get; init; } = 1;
    public string? Unit { get; init; }
    public bool ReadOnly { get; init; }
    public string? TypeName { get; init; }
    public string? EditorKey { get; init; }
    public int Order { get; init; }
    public Func<object?, string?>? Validate { get; init; }
    public Func<T, IReadOnlyList<PropertyGridItem>?>? ChildrenProvider { get; init; }
    public string? PropertyName { get; init; }
    public bool DefaultExpanded { get; init; }
    public string? FileFilter { get; init; }
    public Func<string?, string?>? OnBrowse { get; init; }
}

/// <summary>
/// Typed, zero-reflection object binding implementing <see cref="IPropertyGridSource"/> for <see cref="PropertyGrid"/>.
/// Automatically subscribes to <see cref="INotifyPropertyChanged"/> when <typeparamref name="T"/> implements it,
/// and unsubscribes cleanly on <see cref="Dispose"/>.
/// </summary>
public sealed class PropertyGridObjectBinding<T> : IPropertyGridSource, IDisposable
{
    private readonly T _target;
    private readonly IReadOnlyList<PropertyGridPropertyBinding<T>> _bindings;
    private readonly Dictionary<string, PropertyGridPropertyBinding<T>> _byKey;
    private readonly HashSet<string>? _watchedNames;
    private INotifyPropertyChanged? _notifier;
    private bool _disposed;

    public PropertyGridObjectBinding(T target, IReadOnlyList<PropertyGridPropertyBinding<T>> bindings)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(bindings);

        _target = target;
        _bindings = bindings;
        _byKey = new Dictionary<string, PropertyGridPropertyBinding<T>>(bindings.Count, StringComparer.Ordinal);

        HashSet<string>? watched = null;
        for (int i = 0; i < bindings.Count; i++)
        {
            var b = bindings[i];
            _byKey[b.Key] = b;
            if (!string.IsNullOrEmpty(b.PropertyName))
            {
                watched ??= new HashSet<string>(StringComparer.Ordinal);
                watched.Add(b.PropertyName);
            }
        }
        _watchedNames = watched;

        if (target is INotifyPropertyChanged inpc)
        {
            _notifier = inpc;
            inpc.PropertyChanged += OnTargetPropertyChanged;
        }
    }

    /// <summary>The bound target instance.</summary>
    public T Target => _target;

    /// <inheritdoc />
    public event EventHandler? SourceChanged;

    /// <inheritdoc />
    public IReadOnlyList<PropertyGridItem> GetItems()
    {
        var items = new PropertyGridItem[_bindings.Count];
        for (int i = 0; i < _bindings.Count; i++)
        {
            var b = _bindings[i];
            items[i] = new PropertyGridItem(
                Key: b.Key,
                Label: b.Label,
                Kind: b.Kind,
                Value: b.Getter(_target),
                Category: b.Category,
                Description: b.Description,
                DefaultValue: b.DefaultValue,
                Choices: b.Choices,
                Min: b.Min,
                Max: b.Max,
                Step: b.Step,
                Unit: b.Unit,
                ReadOnly: b.ReadOnly || b.Setter is null)
            {
                TypeName = b.TypeName,
                EditorKey = b.EditorKey,
                Order = b.Order,
                Validate = b.Validate,
                Children = b.ChildrenProvider?.Invoke(_target),
                DefaultExpanded = b.DefaultExpanded,
                FileFilter = b.FileFilter,
                OnBrowse = b.OnBrowse,
            };
        }
        return items;
    }

    /// <inheritdoc />
    public void SetValue(string key, object? value)
    {
        if (_disposed) return;
        if (_byKey.TryGetValue(key, out var binding) && binding.Setter is not null && !binding.ReadOnly)
        {
            binding.Setter(_target, value);
            SourceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public void ResetValue(string key)
    {
        if (_disposed) return;
        if (_byKey.TryGetValue(key, out var binding) && binding.Setter is not null && !binding.ReadOnly && binding.DefaultValue is not null)
        {
            binding.Setter(_target, binding.DefaultValue);
            SourceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnTargetPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_disposed) return;
        if (_watchedNames is null || string.IsNullOrEmpty(e.PropertyName) || _watchedNames.Contains(e.PropertyName))
        {
            SourceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_notifier is not null)
        {
            _notifier.PropertyChanged -= OnTargetPropertyChanged;
            _notifier = null;
        }
        SourceChanged = null;
    }
}
