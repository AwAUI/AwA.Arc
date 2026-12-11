namespace AwA.Arc;

/// <summary>Where a <see cref="MoneyInput"/> amount change came from.</summary>
public enum MoneyInputChangeSource
{
    /// <summary>Value was set by code or controlled prop.</summary>
    Programmatic,

    /// <summary>Typing or deleting in the editor (Backspace, Delete, cut, raw input).</summary>
    Type,

    /// <summary>A paste into the editor.</summary>
    Paste,

    /// <summary>ArrowUp / ArrowDown / PageUp / PageDown.</summary>
    Key,

    /// <summary>A quick-add chip.</summary>
    Chip,

    /// <summary>The user chose another currency and the amount was carried across (<see cref="MoneyInputDraft.Convert"/>).</summary>
    Currency,

    /// <summary>An assistive technology or programmatic automation helper set the value.</summary>
    Automation,
}

/// <summary>Where a <see cref="MoneyInput"/> currency change came from.</summary>
public enum MoneyInputCurrencyChangeSource
{
    /// <summary>Currency was set by code or controlled prop.</summary>
    Programmatic,

    /// <summary>The user chose a currency in the menu.</summary>
    Menu,
}

/// <summary>
/// Rich change payload for <see cref="MoneyInput.OnValueChanged"/>, mirroring official
/// <c>TKCode.Arc.MoneyInputValueChangedEventArgs</c>.
/// </summary>
public sealed record MoneyInputValueChange(
    decimal? OldValue,
    decimal? NewValue,
    string Currency,
    long? MinorUnits,
    string Formatted,
    MoneyInputChangeSource ChangeSource);

/// <summary>
/// Rich change payload for <see cref="MoneyInput.OnCurrencyChanged"/>, mirroring official
/// <c>TKCode.Arc.MoneyInputCurrencyChangedEventArgs</c>.
/// </summary>
public sealed record MoneyInputCurrencyChange(
    string OldCurrency,
    string NewCurrency,
    MoneyInputCurrencyChangeSource ChangeSource);

/// <summary>
/// Performance and subtree telemetry snapshot for <see cref="MoneyInput"/> (lazy menu options,
/// active animation timers, imperative animation frames, and DOM build count).
/// </summary>
public readonly record struct MoneyInputSubtreeStats(
    int MountedOptions,
    bool IsMenuOpen,
    int ActiveAnimationTimers,
    int ImperativeFrames,
    int DomBuilds);
