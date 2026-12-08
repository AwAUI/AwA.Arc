using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Connection health of a stored API key in <see cref="ProviderKeys"/>.</summary>
public enum ProviderKeyStatus
{
    Unset = 0,
    Connected = 1,
    Invalid = 2,
}

/// <summary>Real-time format validation outcome for a pasted key.</summary>
public enum ProviderKeyFormat
{
    Empty = 0,
    WrongPrefix = 1,
    BadCharacters = 2,
    TooShort = 3,
    Valid = 4,
}

/// <summary>Provider definition describing prefix and minimum key length.</summary>
public sealed record ProviderKeyProvider(
    string Id,
    string Name,
    string KeyPrefix,
    int MinimumLength = 20)
{
    public ProviderKeyFormat CheckFormat(string? key)
    {
        string text = key?.Trim() ?? "";
        if (text.Length == 0) return ProviderKeyFormat.Empty;
        if (!string.IsNullOrEmpty(KeyPrefix))
        {
            int checkLen = Math.Min(text.Length, KeyPrefix.Length);
            if (!string.Equals(text.Substring(0, checkLen), KeyPrefix.Substring(0, checkLen), StringComparison.Ordinal))
            {
                return ProviderKeyFormat.WrongPrefix;
            }
        }
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (!char.IsLetterOrDigit(c) && c is not '-' and not '_') return ProviderKeyFormat.BadCharacters;
        }
        if (text.Length < MinimumLength) return ProviderKeyFormat.TooShort;
        return ProviderKeyFormat.Valid;
    }
}

/// <summary>Stored provider key state displayed in <see cref="ProviderKeys"/>.</summary>
public sealed record ProviderKey(
    string Provider,
    ProviderKeyStatus Status,
    string? Value = null,
    string? Last4 = null,
    string? LastUsed = null,
    string? Error = null)
{
    public string DisplayLast4 => !string.IsNullOrEmpty(Last4)
        ? Last4
        : (Value is { Length: > 4 } v ? v.Substring(v.Length - 4) : Value ?? "");
}

/// <summary>
/// Bring-your-own-key settings card with masked keys, timed 5-second reveal, one-click copy,
/// inline Add/Rotate form with live format validation &amp; connection testing, and remove-with-undo.
/// </summary>
public sealed partial class ProviderKeys : Component
{
    private static readonly IReadOnlyList<ProviderKeyProvider> s_defaultProviders =
    [
        new("openai", "OpenAI", "sk-", 20),
        new("anthropic", "Anthropic", "sk-ant-", 22),
        new("google", "Google AI", "AIza", 18),
        new("groq", "Groq", "gsk_", 20),
    ];

    private static readonly IReadOnlyList<ProviderKey> s_defaultKeys =
    [
        new("openai", ProviderKeyStatus.Connected, "sk-proj-arc8f2a9c4d1e7b0934f2a", "4f2a", "2 min ago"),
        new("anthropic", ProviderKeyStatus.Connected, "sk-ant-api03-arc91d4e8c207a81c", "a81c", "14 min ago"),
        new("google", ProviderKeyStatus.Invalid, "AIzaSyArcOldKeyInvalid9912", "9912", "3 days ago", "401 Unauthorized"),
        new("groq", ProviderKeyStatus.Unset),
    ];

    private readonly State<int> _revision = new(0);
    private readonly State<string?> _editingProvider = new((string?)null);
    private readonly State<string> _draftKey = new("");
    private readonly State<string?> _testingProvider = new((string?)null);
    private readonly State<string?> _revealedProvider = new((string?)null);
    private readonly State<int> _revealSeconds = new(0);
    private readonly State<string?> _copiedProvider = new((string?)null);
    private readonly State<ProviderKey?> _removedForUndo = new((ProviderKey?)null);
    private readonly Dictionary<string, ProviderKey> _keys = new(StringComparer.OrdinalIgnoreCase);

    private IDisposable? _revealTimer;
    private IDisposable? _testTimer;
    private IDisposable? _copyTimer;
    private bool _initialized;

    /// <summary>Card heading.</summary>
    public string Title { get; set; } = "Provider API Keys";

    /// <summary>Subtitle text under the heading.</summary>
    public string Description { get; set; } = "Keys are encrypted at rest and verified before saving.";

    /// <summary>Provider catalog; defaults to OpenAI, Anthropic, Google AI, Groq.</summary>
    public IReadOnlyList<ProviderKeyProvider>? Providers { get; set; }

    /// <summary>Initial stored keys; defaults to sample connected/invalid/unset rows.</summary>
    public IReadOnlyList<ProviderKey>? Keys { get; set; }

    /// <summary>Invoked when a key is added or rotated and verified.</summary>
    public Action<ProviderKey>? OnKeySaved { get; set; }

    /// <summary>Invoked when a key is removed.</summary>
    public Action<string>? OnKeyRemoved { get; set; }

    /// <summary>Invoked when a key is copied.</summary>
    public Action<string>? OnKeyCopied { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _revealTimer?.Dispose();
        _revealTimer = null;
        _testTimer?.Dispose();
        _testTimer = null;
        _copyTimer?.Dispose();
        _copyTimer = null;
    }

    private void EnsureSeeded()
    {
        if (_initialized) return;
        _initialized = true;
        var src = Keys is { Count: > 0 } ? Keys : s_defaultKeys;
        foreach (var k in src)
        {
            _keys[k.Provider] = k;
        }
    }

    private void StartReveal(string providerId)
    {
        _revealTimer?.Dispose();
        _revealTimer = null;
        if (string.Equals(_revealedProvider.Peek(), providerId, StringComparison.Ordinal))
        {
            _revealedProvider.Value = null;
            _revealSeconds.Value = 0;
            return;
        }

        _revealedProvider.Value = providerId;
        _revealSeconds.Value = 5;

        if (Root?.Clock is not { } clock) return;

        void Tick()
        {
            _revealTimer = null;
            if (!IsMounted) return;
            int next = _revealSeconds.Peek() - 1;
            if (next <= 0)
            {
                _revealedProvider.Value = null;
                _revealSeconds.Value = 0;
                return;
            }
            _revealSeconds.Value = next;
            _revealTimer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
        }

        _revealTimer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
    }

    private void SaveAndTest(ProviderKeyProvider provider, string rawKey)
    {
        string trimmed = rawKey.Trim();
        if (provider.CheckFormat(trimmed) != ProviderKeyFormat.Valid) return;

        _testTimer?.Dispose();
        _testTimer = null;
        _testingProvider.Value = provider.Id;

        void Commit()
        {
            string last4 = trimmed.Length >= 4 ? trimmed.Substring(trimmed.Length - 4) : trimmed;
            var saved = new ProviderKey(provider.Id, ProviderKeyStatus.Connected, trimmed, last4, "just now", null);
            _keys[provider.Id] = saved;
            _testingProvider.Value = null;
            _editingProvider.Value = null;
            _draftKey.Value = "";
            _revision.Value = _revision.Peek() + 1;
            OnKeySaved?.Invoke(saved);
        }

        if (Root?.Clock is not { } clock)
        {
            Commit();
            return;
        }

        _testTimer = clock.Schedule(TimeSpan.FromMilliseconds(520), () =>
        {
            _testTimer = null;
            if (IsMounted) Commit();
        });
    }

    private void RetestExisting(ProviderKeyProvider provider, ProviderKey existing)
    {
        _testTimer?.Dispose();
        _testTimer = null;
        _testingProvider.Value = provider.Id;

        void Finish()
        {
            var next = existing with { Status = ProviderKeyStatus.Connected, LastUsed = "just now", Error = null };
            _keys[provider.Id] = next;
            _testingProvider.Value = null;
            _revision.Value = _revision.Peek() + 1;
            OnKeySaved?.Invoke(next);
        }

        if (Root?.Clock is not { } clock)
        {
            Finish();
            return;
        }

        _testTimer = clock.Schedule(TimeSpan.FromMilliseconds(500), () =>
        {
            _testTimer = null;
            if (IsMounted) Finish();
        });
    }

    protected override Node Build()
    {
        EnsureSeeded();
        _ = _revision.Value;
        var providers = Providers is { Count: > 0 } ? Providers : s_defaultProviders;
        string? editingId = _editingProvider.Value;
        string draft = _draftKey.Value;
        string? testingId = _testingProvider.Value;
        string? revealedId = _revealedProvider.Value;
        int revealSec = _revealSeconds.Value;
        string? copiedId = _copiedProvider.Value;
        var removed = _removedForUndo.Value;

        var rows = new NodeList();
        foreach (var p in providers)
        {
            var key = _keys.TryGetValue(p.Id, out var stored) ? stored : new ProviderKey(p.Id, ProviderKeyStatus.Unset);
            bool hasKey = key.Status != ProviderKeyStatus.Unset;
            bool isEditing = string.Equals(editingId, p.Id, StringComparison.Ordinal);
            bool isTesting = string.Equals(testingId, p.Id, StringComparison.Ordinal);
            bool isRevealed = string.Equals(revealedId, p.Id, StringComparison.Ordinal);
            bool isCopied = string.Equals(copiedId, p.Id, StringComparison.Ordinal);

            string maskedText = !hasKey
                ? "Not configured"
                : (isRevealed && !string.IsNullOrEmpty(key.Value)
                    ? key.Value
                    : FormattableString.Invariant($"{p.KeyPrefix}••••{key.DisplayLast4}"));

            string statusLabel = isTesting ? "Testing..." : key.Status switch
            {
                ProviderKeyStatus.Connected => "Connected",
                ProviderKeyStatus.Invalid => key.Error ?? "Invalid",
                _ => "Not set",
            };
            string statusClass = isTesting ? "bg-accent-subtle text-accent arc-ai-pulse" : key.Status switch
            {
                ProviderKeyStatus.Connected => "bg-success-subtle text-success",
                ProviderKeyStatus.Invalid => "bg-danger-subtle text-danger cursor-pointer",
                _ => "bg-surface-muted text-muted",
            };

            var statusPill = new UIButton
            {
                Disabled = !hasKey || isTesting,
                Class = ArcSpecialAiParts.Cn("inline-flex items-center gap-1 rounded-pill px-2 py-0.5 text-[11px] font-medium", statusClass),
                OnClick = _ =>
                {
                    if (hasKey && !isTesting) RetestExisting(p, key);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(
                        key.Status == ProviderKeyStatus.Connected ? ArcIcons.CircleCheck :
                        key.Status == ProviderKeyStatus.Invalid ? ArcIcons.CircleAlert : ArcIcons.Lock,
                        "size-3 shrink-0"),
                    new UIText(statusLabel),
                ],
            };
            statusPill.Attributes["data-slot"] = "arc-provider-keys-status";

            var actions = new NodeList();
            if (hasKey)
            {
                if (!string.IsNullOrEmpty(key.Value))
                {
                    var revBtn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] text-secondary hover:text-foreground cursor-pointer tabular-nums",
                        OnClick = _ => StartReveal(p.Id),
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(isRevealed ? ArcIcons.EyeOff : ArcIcons.Eye, "size-3 shrink-0"),
                            new UIText(isRevealed ? FormattableString.Invariant($"{revealSec}s") : "Reveal"),
                        ],
                    };
                    revBtn.Attributes["data-slot"] = "arc-provider-keys-reveal";
                    actions.Add(revBtn);

                    var cpBtn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] text-secondary hover:text-foreground cursor-pointer",
                        OnClick = _ev =>
                        {
                            if (Root?.Input.Clipboard is { } cb) _ = cb.SetTextAsync(key.Value);
                            _copiedProvider.Value = p.Id;
                            OnKeyCopied?.Invoke(p.Id);
                            _copyTimer?.Dispose();
                            if (Root?.Clock is { } clk)
                            {
                                _copyTimer = clk.Schedule(TimeSpan.FromMilliseconds(1500), () =>
                                {
                                    _copyTimer = null;
                                    if (IsMounted) _copiedProvider.Value = null;
                                });
                            }
                        },
                        Children = [ArcSpecialAiParts.Glyph(isCopied ? ArcIcons.CopyCheck : ArcIcons.Copy, "size-3 shrink-0")],
                    };
                    cpBtn.Attributes["data-slot"] = "arc-provider-keys-copy";
                    actions.Add(cpBtn);
                }

                var rotBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        _editingProvider.Value = isEditing ? null : p.Id;
                        _draftKey.Value = "";
                    },
                    Children = [new UIText(isEditing ? "Cancel" : "Rotate")],
                };
                rotBtn.Attributes["data-slot"] = "arc-provider-keys-rotate";
                actions.Add(rotBtn);

                var remBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] text-muted hover:text-danger cursor-pointer",
                    OnClick = _ =>
                    {
                        _removedForUndo.Value = key;
                        _keys[p.Id] = new ProviderKey(p.Id, ProviderKeyStatus.Unset);
                        _revision.Value = _revision.Peek() + 1;
                        OnKeyRemoved?.Invoke(p.Id);
                    },
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Trash2, "size-3 shrink-0")],
                };
                remBtn.Attributes["data-slot"] = "arc-provider-keys-remove";
                actions.Add(remBtn);
            }
            else
            {
                var addBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-pill bg-accent px-2.5 text-[11px] font-medium text-accent-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        _editingProvider.Value = isEditing ? null : p.Id;
                        _draftKey.Value = p.KeyPrefix;
                    },
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3 shrink-0"),
                        new UIText(isEditing ? "Cancel" : "Add key"),
                    ],
                };
                addBtn.Attributes["data-slot"] = "arc-provider-keys-add";
                actions.Add(addBtn);
            }

            var rowChildren = new NodeList
            {
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Span
                                {
                                    Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control bg-surface-muted text-xs font-bold text-foreground",
                                    Children = [new UIText(p.Name.Substring(0, 1).ToUpperInvariant())],
                                },
                                new Div
                                {
                                    Class = "flex min-w-0 flex-col",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2",
                                            Children = [new UIText(p.Name) { Class = "text-xs font-semibold text-foreground" }, statusPill],
                                        },
                                        new UIText(key.LastUsed is not null ? FormattableString.Invariant($"{maskedText} · {key.LastUsed}") : maskedText)
                                        {
                                            Class = "truncate font-mono text-[11px] text-muted",
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = actions },
                    ],
                },
            };

            if (isEditing)
            {
                var fmt = p.CheckFormat(draft);
                string fmtHint = fmt switch
                {
                    ProviderKeyFormat.WrongPrefix => FormattableString.Invariant($"Must start with \"{p.KeyPrefix}\""),
                    ProviderKeyFormat.BadCharacters => "Only letters, digits, hyphens, and underscores allowed",
                    ProviderKeyFormat.TooShort => FormattableString.Invariant($"At least {p.MinimumLength} characters required"),
                    ProviderKeyFormat.Valid => "Format valid — ready to verify connection",
                    _ => FormattableString.Invariant($"Paste your {p.Name} API key ({p.KeyPrefix}...)"),
                };

                var keyInput = new UIInput
                {
                    Value = draft,
                    Placeholder = p.KeyPrefix + "xxxxxxxxxxxxxxxxxxxx",
                    Class = "min-w-0 flex-1 rounded-control border border-border bg-background px-2.5 py-1.5 font-mono text-xs text-foreground outline-none",
                    OnInput = e => _draftKey.Value = e.Value,
                    OnSubmit = _ => SaveAndTest(p, _draftKey.Peek()),
                };
                keyInput.Attributes["data-slot"] = "arc-provider-keys-input";

                var saveBtn = new UIButton
                {
                    Disabled = fmt != ProviderKeyFormat.Valid || isTesting,
                    Class = "inline-flex h-8 items-center rounded-pill bg-accent px-3 text-xs font-medium text-accent-foreground disabled:opacity-40 cursor-pointer",
                    OnClick = _ => SaveAndTest(p, _draftKey.Peek()),
                    Children = [new UIText(isTesting ? "Testing..." : "Verify & save")],
                };
                saveBtn.Attributes["data-slot"] = "arc-provider-keys-save";

                rowChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/50 p-2.5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2", Children = [keyInput, saveBtn] },
                        new UIText(fmtHint)
                        {
                            Class = fmt == ProviderKeyFormat.Valid ? "text-[11px] text-success" :
                                    fmt == ProviderKeyFormat.Empty ? "text-[11px] text-muted" : "text-[11px] text-danger",
                        },
                    ],
                });
            }

            rows.Add(new Div
            {
                Class = "flex flex-col gap-2 border-b border-border-subtle/70 py-3 last:border-b-0",
                Children = rowChildren,
            });
        }

        var cardChildren = new NodeList
        {
            new Div
            {
                Class = "flex flex-col gap-0.5 border-b border-border-subtle pb-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Key, "size-4 shrink-0 text-accent"),
                            new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        ],
                    },
                    new UIText(Description) { Class = "text-xs text-muted" },
                ],
            },
            new Div { Class = "flex flex-col", Children = rows },
        };

        if (removed is not null)
        {
            var undoBtn = new UIButton
            {
                Class = "rounded-pill bg-accent px-2.5 py-0.5 text-[11px] font-medium text-accent-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _keys[removed.Provider] = removed;
                    _removedForUndo.Value = null;
                    _revision.Value = _revision.Peek() + 1;
                },
                Children = [new UIText("Undo")],
            };
            undoBtn.Attributes["data-slot"] = "arc-provider-keys-undo";

            cardChildren.Add(new Div
            {
                Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted px-3 py-2 text-xs text-secondary",
                Children =
                [
                    new UIText(FormattableString.Invariant($"Removed {removed.Provider} key (••••{removed.DisplayLast4})")),
                    undoBtn,
                ],
            });
        }

        var root = new Div { Children = cardChildren };
        return ArcSpecialAiParts.Style(
            root,
            "arc-provider-keys",
            "flex w-full max-w-2xl flex-col gap-2 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
