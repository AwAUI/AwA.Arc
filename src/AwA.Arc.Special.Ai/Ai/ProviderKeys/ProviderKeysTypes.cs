using System;
using System.Collections.Generic;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>Connection health of a stored API key in <see cref="ProviderKeys"/>.</summary>
public enum ProviderKeyStatus
{
    /// <summary>No key is stored for the provider: the row reads "Not set" and offers Add key.</summary>
    Unset = 0,

    /// <summary>The key passed its last test.</summary>
    Connected = 1,

    /// <summary>The provider rejected the key; <see cref="ProviderKey.Error"/> says why.</summary>
    Invalid = 2,
}

/// <summary>Real-time format validation outcome for a pasted key.</summary>
public enum ProviderKeyFormat
{
    /// <summary>Nothing typed yet.</summary>
    Empty = 0,

    /// <summary>The key does not start with the provider's prefix.</summary>
    WrongPrefix = 1,

    /// <summary>The key has characters a key never has (spaces, punctuation).</summary>
    BadCharacters = 2,

    /// <summary>The key is shorter than the provider's keys.</summary>
    TooShort = 3,

    /// <summary>The key looks right; only the connection test can tell more.</summary>
    Valid = 4,
}

/// <summary>Whether a saved key was added to an empty row or replaced an existing key.</summary>
public enum ProviderKeySaveMode
{
    /// <summary>The row had no key.</summary>
    Add = 0,

    /// <summary>The key replaced the one the row had (rotation).</summary>
    Rotate = 1,
}

/// <summary>What changed in <see cref="ProviderKeys.Keys"/>.</summary>
public enum ProviderKeysChange
{
    /// <summary>A key was added to an empty row and passed its test.</summary>
    Added = 0,

    /// <summary>A key was replaced by a new one that passed its test.</summary>
    Rotated = 1,

    /// <summary>A key was removed (Undo is still on screen).</summary>
    Removed = 2,

    /// <summary>A removed key was put back with Undo.</summary>
    Restored = 3,

    /// <summary>A stored key was tested again and its status updated.</summary>
    Retested = 4,
}

/// <summary>Where a row's inline form is.</summary>
internal enum ProviderKeysFormPhase
{
    /// <summary>The form is closed.</summary>
    Closed = 0,

    /// <summary>The person types; the format is checked on every change.</summary>
    Editing = 1,

    /// <summary>Save was pressed: Testing connection.</summary>
    Testing = 2,

    /// <summary>The key passed: Connected shows for a beat before the row updates and the form closes.</summary>
    Connected = 3,
}

/// <summary>
/// Provider definition describing id, name, key prefix, minimum length, and optional mark/monogram/tint.
/// </summary>
public sealed record ProviderKeyProvider(
    string Id,
    string Name,
    string KeyPrefix,
    int MinimumLength = 20)
{
    /// <summary>Optional SVG markup for a custom 24x24 mark; null shows <see cref="Monogram"/> in a tinted square.</summary>
    public string? MarkSvg { get; init; }

    /// <summary>Optional letters shown when there is no <see cref="MarkSvg"/>; null uses the first letter of <see cref="Name"/>.</summary>
    public string? Monogram { get; init; }

    /// <summary>Optional mark tint color; null uses the foreground/surface-muted palette.</summary>
    public Color? MarkColor { get; init; }

    /// <summary>Checks a pasted key against <see cref="KeyPrefix"/>, allowed characters, and <see cref="MinimumLength"/>.</summary>
    public ProviderKeyFormat CheckFormat(string? key)
    {
        string text = key?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return ProviderKeyFormat.Empty;
        }

        string prefix = KeyPrefix ?? string.Empty;
        if (prefix.Length > 0)
        {
            int typed = Math.Min(text.Length, prefix.Length);
            if (!string.Equals(text.Substring(0, typed), prefix.Substring(0, typed), StringComparison.Ordinal))
            {
                return ProviderKeyFormat.WrongPrefix;
            }
        }

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (!(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
            {
                return ProviderKeyFormat.BadCharacters;
            }
        }

        int minLen = Math.Max(MinimumLength, prefix.Length + 1);
        return text.Length < minLen ? ProviderKeyFormat.TooShort : ProviderKeyFormat.Valid;
    }

    /// <summary>Resolved monogram text when no custom SVG mark is supplied.</summary>
    internal string ResolvedMonogram =>
        !string.IsNullOrEmpty(Monogram)
            ? Monogram!
            : (Name.Length > 0 ? Name.Substring(0, 1).ToUpperInvariant() : "?");
}

/// <summary>
/// Stored provider key state displayed in <see cref="ProviderKeys"/>. Pass <see cref="Value"/> to enable reveal and copy,
/// or only <see cref="Last4"/> when your server never returns full keys (the row then shows the masked key and disables both).
/// </summary>
public sealed record ProviderKey(
    string Provider,
    ProviderKeyStatus Status,
    string? Value = null,
    string? Last4 = null,
    string? LastUsed = null,
    string? Error = null)
{
    /// <summary>When the key was last used for a request; null falls back to <see cref="LastUsed"/> or "Never used".</summary>
    public DateTimeOffset? LastUsedAt { get; init; }

    /// <summary>When the key was last tested.</summary>
    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>The last four characters on screen: <see cref="Last4"/>, else the end of <see cref="Value"/>.</summary>
    public string DisplayLast4 =>
        !string.IsNullOrEmpty(Last4)
            ? Last4!
            : (Value is { Length: > 4 } v ? v.Substring(v.Length - 4) : Value ?? string.Empty);

    /// <summary>The masked key: the prefix, four dots and the last four characters (<c>sk-••••4f2a</c>).</summary>
    internal static string Mask(ProviderKey key, ProviderKeyProvider provider)
    {
        string prefix = provider.KeyPrefix ?? string.Empty;
        if (key.Value is { } value && prefix.Length > 0 && !value.StartsWith(prefix, StringComparison.Ordinal))
        {
            prefix = value.Length > 8 ? value.Substring(0, 3) : string.Empty;
        }
        return prefix + "••••" + key.DisplayLast4;
    }
}

/// <summary>What <see cref="ProviderKeys.TestKey"/> is asked to test.</summary>
public sealed class ProviderKeyTestRequest
{
    public ProviderKeyTestRequest(string provider, string? key, CancellationToken cancellationToken)
    {
        Provider = provider;
        Key = key;
        CancellationToken = cancellationToken;
    }

    /// <summary>The provider's id.</summary>
    public string Provider { get; }

    /// <summary>The pasted key when adding or rotating; null when retesting the stored key (test it on your server by provider).</summary>
    public string? Key { get; }

    /// <summary>Cancelled when the form closes or the card leaves the screen.</summary>
    public CancellationToken CancellationToken { get; }
}

/// <summary>The outcome of a key test.</summary>
public sealed class ProviderKeyTestResult
{
    public ProviderKeyTestResult(bool isOk, string? detail = null, string? error = null)
    {
        IsOk = isOk;
        Detail = detail;
        Error = error;
    }

    /// <summary>Whether the provider accepted the key.</summary>
    public bool IsOk { get; }

    /// <summary>An optional note on success ("12 models available").</summary>
    public string? Detail { get; }

    /// <summary>Why the key was rejected ("401 Unauthorized").</summary>
    public string? Error { get; }

    /// <summary>An accepted key.</summary>
    public static ProviderKeyTestResult Ok(string? detail = null) => new(true, detail);

    /// <summary>A rejected key.</summary>
    public static ProviderKeyTestResult Fail(string error) => new(false, error: error);
}

/// <summary>Arguments of <see cref="ProviderKeys.OnKeysChanged"/>.</summary>
public sealed record ProviderKeysChangedEventArgs(
    IReadOnlyList<ProviderKey> Keys,
    string Provider,
    ProviderKeysChange Change);

/// <summary>Arguments of <see cref="ProviderKeys.OnKeySavedDetail"/>.</summary>
public sealed record ProviderKeySavedEventArgs(
    string Provider,
    string Key,
    ProviderKeySaveMode Mode);

/// <summary>Arguments for key removal and copy notifications.</summary>
public sealed record ProviderKeyEventArgs(string Provider);

/// <summary>Built-in presets for <see cref="ProviderKeys"/> demos and defaults.</summary>
public static class ProviderKeysPresets
{
    public static IReadOnlyList<ProviderKeyProvider> DefaultProviders { get; } =
    [
        new("openai", "OpenAI", "sk-", 20)
        {
            Monogram = "OA",
            MarkColor = Color.FromRgb(16, 163, 127),
        },
        new("anthropic", "Anthropic", "sk-ant-", 22)
        {
            Monogram = "AN",
            MarkColor = Color.FromRgb(217, 119, 87),
        },
        new("google", "Google AI", "AIza", 18)
        {
            Monogram = "G",
            MarkColor = Color.FromRgb(66, 133, 244),
        },
        new("groq", "Groq", "gsk_", 20)
        {
            Monogram = "GQ",
            MarkColor = Color.FromRgb(245, 80, 54),
        },
    ];

    public static IReadOnlyList<ProviderKey> DefaultKeys { get; } =
    [
        new("openai", ProviderKeyStatus.Connected, "sk-proj-arc8f2a9c4d1e7b0934f2a", "4f2a", "Used 2 min ago"),
        new("anthropic", ProviderKeyStatus.Connected, "sk-ant-api03-arc91d4e8c207a81c", "a81c", "Used 14 min ago"),
        new("google", ProviderKeyStatus.Invalid, "AIzaSyArcOldKeyInvalid9912", "9912", "Used 3 days ago", "401 Unauthorized"),
        new("groq", ProviderKeyStatus.Unset),
    ];

    public static IReadOnlyList<ProviderKey> ServerOnlyKeys { get; } =
    [
        new("openai", ProviderKeyStatus.Connected, Value: null, Last4: "4f2a", LastUsed: "Used 4 min ago"),
        new("anthropic", ProviderKeyStatus.Connected, Value: null, Last4: "a81c", LastUsed: "Used 1 h ago"),
        new("google", ProviderKeyStatus.Invalid, Value: null, Last4: "9912", LastUsed: "Used 3 days ago", Error: "401 Unauthorized"),
        new("groq", ProviderKeyStatus.Unset),
    ];
}
