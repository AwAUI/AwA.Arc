using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.TextMate;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;

namespace AwA.Arc;

/// <summary>
/// Public registration payload for a custom or extension-contributed language (mirroring VS Code's
/// <c>contributes.languages</c> plus optional <c>language-configuration.json</c>).
/// </summary>
public sealed record CodeEditorLanguageRegistration(
    string Id,
    IReadOnlyList<string>? Aliases = null,
    IReadOnlyList<string>? Extensions = null,
    IReadOnlyList<string>? Filenames = null,
    string? LanguageConfigurationJson = null);

/// <summary>
/// Public registration payload for a VS Code TextMate grammar (<c>.tmLanguage.json</c> or XML Plist <c>.tmLanguage</c>),
/// supporting both primary language grammars and <c>injectTo</c> injection grammars.
/// </summary>
public sealed record CodeEditorTextMateGrammarRegistration(
    string ScopeName,
    string GrammarContent,
    string? LanguageId = null,
    bool? IsPlist = null,
    IReadOnlyList<string>? InjectTo = null,
    IReadOnlyDictionary<string, string>? EmbeddedLanguages = null,
    bool OverrideBuiltIn = false);

/// <summary>
/// Process-wide registry of custom languages and TextMate grammars consumed automatically by
/// <see cref="EditorDocument"/> and <see cref="CodeEditor"/>.
/// 100% reflection-free and NativeAOT-compatible.
/// </summary>
public static class CodeEditorLanguages
{
    private sealed class LanguageEntry(object token, CodeEditorLanguageRegistration registration, LanguageConfiguration? configuration)
    {
        public object Token { get; } = token;
        public CodeEditorLanguageRegistration Registration { get; } = registration;
        public LanguageConfiguration? Configuration { get; } = configuration;
    }

    private sealed class GrammarEntry(
        object token,
        string scopeName,
        string? languageId,
        TextMateGrammar grammar,
        IReadOnlyList<string> injectTo,
        bool overrideBuiltIn)
    {
        public object Token { get; } = token;
        public string ScopeName { get; } = scopeName;
        public string? LanguageId { get; } = languageId;
        public TextMateGrammar Grammar { get; } = grammar;
        public IReadOnlyList<string> InjectTo { get; } = injectTo;
        public bool OverrideBuiltIn { get; } = overrideBuiltIn;
    }

    private sealed class GlobalGrammarLocator : ITextMateGrammarLocator
    {
        public static GlobalGrammarLocator Instance { get; } = new();

        public TextMateGrammar? TryGetGrammar(string scopeName)
        {
            if (string.IsNullOrWhiteSpace(scopeName))
                return null;
            lock (s_sync)
            {
                return s_grammarsByScope.TryGetValue(scopeName.Trim(), out var list) && list.Count > 0
                    ? list[^1].Grammar
                    : null;
            }
        }

        public IReadOnlyList<TextMateGrammar> GetInjectionsForScope(string scopeName)
        {
            if (string.IsNullOrWhiteSpace(scopeName))
                return Array.Empty<TextMateGrammar>();
            lock (s_sync)
            {
                if (!s_injectionsByTargetScope.TryGetValue(scopeName.Trim(), out var list) || list.Count == 0)
                    return Array.Empty<TextMateGrammar>();
                var result = new TextMateGrammar[list.Count];
                for (int i = 0; i < list.Count; i++)
                    result[i] = list[i].Grammar;
                return result;
            }
        }
    }

    private static readonly Lock s_sync = new();
    private static readonly Dictionary<string, List<LanguageEntry>> s_languagesById = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, List<GrammarEntry>> s_grammarsByScope = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, List<GrammarEntry>> s_grammarsByLanguageId = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, List<GrammarEntry>> s_injectionsByTargetScope = new(StringComparer.Ordinal);

    private static readonly JsonDocumentOptions s_configJsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
        MaxDepth = 32,
    };

    /// <summary>
    /// Raised whenever a language or TextMate grammar is registered or unregistered.
    /// Argument is the affected language ID, or <c>null</c> when an injection/shared scope changed.
    /// </summary>
    internal static event Action<string?>? Changed;

    /// <summary>
    /// Registers a custom language descriptor (and optional VS Code <c>language-configuration.json</c>).
    /// Dispose the returned handle to unregister cleanly.
    /// </summary>
    public static IDisposable RegisterLanguage(CodeEditorLanguageRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        if (string.IsNullOrWhiteSpace(registration.Id))
            throw new ArgumentException("Language ID is required.", nameof(registration));

        var id = registration.Id.Trim();
        var config = !string.IsNullOrWhiteSpace(registration.LanguageConfigurationJson)
            ? TryParseLanguageConfiguration(registration.LanguageConfigurationJson)
            : null;
        var token = new object();
        var entry = new LanguageEntry(token, registration with { Id = id }, config);

        lock (s_sync)
        {
            if (!s_languagesById.TryGetValue(id, out var list))
            {
                list = [];
                s_languagesById[id] = list;
            }
            list.Add(entry);
        }

        NotifyChanged(id);
        return RegistrationDisposable.ToDisposable(() =>
        {
            lock (s_sync)
            {
                if (s_languagesById.TryGetValue(id, out var list))
                {
                    list.RemoveAll(e => ReferenceEquals(e.Token, token));
                    if (list.Count == 0) s_languagesById.Remove(id);
                }
            }
            NotifyChanged(id);
        });
    }

    /// <summary>
    /// Parses and registers a TextMate grammar (<c>.tmLanguage.json</c> or XML Plist <c>.tmLanguage</c>).
    /// Returns a no-op disposable if the grammar cannot be parsed.
    /// </summary>
    public static IDisposable RegisterTextMateGrammar(CodeEditorTextMateGrammarRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        if (string.IsNullOrWhiteSpace(registration.ScopeName) || string.IsNullOrWhiteSpace(registration.GrammarContent))
            return RegistrationDisposable.ToDisposable(static () => { });

        var parsed = TextMateGrammarParser.TryParse(registration.GrammarContent, registration.IsPlist);
        if (parsed is null)
            return RegistrationDisposable.ToDisposable(static () => { });

        var scopeName = registration.ScopeName.Trim();
        var langId = string.IsNullOrWhiteSpace(registration.LanguageId) ? null : registration.LanguageId.Trim();
        var injectTargets = NormalizeScopeList(registration.InjectTo);
        var token = new object();
        var entry = new GrammarEntry(token, scopeName, langId, parsed, injectTargets, registration.OverrideBuiltIn);

        lock (s_sync)
        {
            if (!s_grammarsByScope.TryGetValue(scopeName, out var scopeList))
            {
                scopeList = [];
                s_grammarsByScope[scopeName] = scopeList;
            }
            scopeList.Add(entry);

            if (langId is not null)
            {
                if (!s_grammarsByLanguageId.TryGetValue(langId, out var langList))
                {
                    langList = [];
                    s_grammarsByLanguageId[langId] = langList;
                }
                langList.Add(entry);
            }

            for (int i = 0; i < injectTargets.Count; i++)
            {
                var target = injectTargets[i];
                if (!s_injectionsByTargetScope.TryGetValue(target, out var injList))
                {
                    injList = [];
                    s_injectionsByTargetScope[target] = injList;
                }
                injList.Add(entry);
            }
        }

        // Notify specific language if bound, or broadcast null if injection/embedded scope can affect existing grammars.
        NotifyChanged(injectTargets.Count > 0 || langId is null ? null : langId);

        return RegistrationDisposable.ToDisposable(() =>
        {
            lock (s_sync)
            {
                if (s_grammarsByScope.TryGetValue(scopeName, out var scopeList))
                {
                    scopeList.RemoveAll(e => ReferenceEquals(e.Token, token));
                    if (scopeList.Count == 0) s_grammarsByScope.Remove(scopeName);
                }

                if (langId is not null && s_grammarsByLanguageId.TryGetValue(langId, out var langList))
                {
                    langList.RemoveAll(e => ReferenceEquals(e.Token, token));
                    if (langList.Count == 0) s_grammarsByLanguageId.Remove(langId);
                }

                for (int i = 0; i < injectTargets.Count; i++)
                {
                    var target = injectTargets[i];
                    if (s_injectionsByTargetScope.TryGetValue(target, out var injList))
                    {
                        injList.RemoveAll(e => ReferenceEquals(e.Token, token));
                        if (injList.Count == 0) s_injectionsByTargetScope.Remove(target);
                    }
                }
            }

            NotifyChanged(injectTargets.Count > 0 || langId is null ? null : langId);
        });
    }

    /// <summary>Returns whether a custom language or TextMate grammar is registered for <paramref name="languageId"/>.</summary>
    public static bool HasCustomRegistration(string? languageId)
    {
        if (string.IsNullOrWhiteSpace(languageId)) return false;
        var key = languageId.Trim();
        lock (s_sync)
        {
            return s_languagesById.ContainsKey(key) || s_grammarsByLanguageId.ContainsKey(key);
        }
    }

    internal static bool ShouldOverrideBuiltIn(string languageId)
    {
        if (string.IsNullOrWhiteSpace(languageId)) return false;
        lock (s_sync)
        {
            return s_grammarsByLanguageId.TryGetValue(languageId.Trim(), out var list)
                && list.Count > 0
                && list[^1].OverrideBuiltIn;
        }
    }

    internal static bool TryResolveAliasToId(string? idOrAlias, out string resolvedId)
    {
        resolvedId = string.Empty;
        if (string.IsNullOrWhiteSpace(idOrAlias))
            return false;

        var needle = idOrAlias.Trim();
        lock (s_sync)
        {
            if (s_languagesById.TryGetValue(needle, out var direct) && direct.Count > 0)
            {
                resolvedId = direct[^1].Registration.Id;
                return true;
            }
            if (s_grammarsByLanguageId.TryGetValue(needle, out var directGram) && directGram.Count > 0)
            {
                resolvedId = directGram[^1].LanguageId!;
                return true;
            }
            foreach (var list in s_languagesById.Values)
            {
                if (list.Count == 0) continue;
                var reg = list[^1].Registration;
                if (reg.Aliases is null) continue;
                for (int i = 0; i < reg.Aliases.Count; i++)
                {
                    if (string.Equals(reg.Aliases[i], needle, StringComparison.OrdinalIgnoreCase))
                    {
                        resolvedId = reg.Id;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    internal static bool TryApplyTo(LanguageServices services, HashSet<string> registered, string languageId, bool forceRebind = false)
    {
        if (string.IsNullOrWhiteSpace(languageId))
            return false;

        LanguageEntry? langEntry;
        GrammarEntry? grammarEntry;
        lock (s_sync)
        {
            langEntry = s_languagesById.TryGetValue(languageId, out var lList) && lList.Count > 0 ? lList[^1] : null;
            grammarEntry = s_grammarsByLanguageId.TryGetValue(languageId, out var gList) && gList.Count > 0 ? gList[^1] : null;
        }

        if (langEntry is null && grammarEntry is null)
            return false;

        var canonicalId = langEntry?.Registration.Id ?? grammarEntry?.LanguageId ?? languageId;
        if (!forceRebind && !registered.Add(canonicalId))
            return true;

        registered.Add(canonicalId);

        var extPoint = new LanguageExtensionPoint(canonicalId)
        {
            Aliases = langEntry?.Registration.Aliases is { Count: > 0 } aliases ? [.. aliases] : [canonicalId],
            Extensions = langEntry?.Registration.Extensions is { Count: > 0 } exts ? [.. exts] : null,
            Filenames = langEntry?.Registration.Filenames is { Count: > 0 } names ? [.. names] : null,
        };
        if (!services.LanguageService.IsRegisteredLanguageId(canonicalId))
        {
            services.LanguageService.RegisterLanguage(extPoint);
        }
        services.LanguageService.Codec.Register(canonicalId);

        if (langEntry?.Configuration is { } config)
        {
            services.LanguageConfigurationService.Register(canonicalId, config);
        }

        if (grammarEntry is not null)
        {
            var capturedGrammar = grammarEntry.Grammar;
            var factory = new LazyTokenizationSupport<ITokenizationSupport>(() =>
            {
                ITokenizationSupport tokenizer = new TextMateTokenizer(
                    services.LanguageService,
                    services.ThemeService,
                    canonicalId,
                    capturedGrammar,
                    GlobalGrammarLocator.Instance);
                return Task.FromResult<ITokenizationSupport?>(tokenizer);
            });
            services.TokenizationRegistry.RegisterFactory(canonicalId, factory);
        }

        return true;
    }

    internal static LanguageConfiguration? TryParseLanguageConfiguration(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, s_configJsonOptions);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;

            CommentRule? comments = null;
            if (root.TryGetProperty("comments", out var commentsEl) && commentsEl.ValueKind == JsonValueKind.Object)
            {
                LineCommentConfig? lineComment = null;
                if (commentsEl.TryGetProperty("lineComment", out var lcEl))
                {
                    if (lcEl.ValueKind == JsonValueKind.String)
                        lineComment = lcEl.GetString();
                    else if (lcEl.ValueKind == JsonValueKind.Object &&
                             lcEl.TryGetProperty("comment", out var cEl) &&
                             cEl.ValueKind == JsonValueKind.String)
                    {
                        var commentStr = cEl.GetString();
                        if (!string.IsNullOrEmpty(commentStr))
                        {
                            bool? noIndent = lcEl.TryGetProperty("noIndent", out var niEl) && niEl.ValueKind is JsonValueKind.True or JsonValueKind.False
                                ? niEl.GetBoolean()
                                : null;
                            lineComment = new LineCommentConfig(commentStr) { NoIndent = noIndent };
                        }
                    }
                }

                CharacterPair? blockComment = null;
                if (commentsEl.TryGetProperty("blockComment", out var bcEl) && TryReadPair(bcEl, out var bcPair))
                {
                    blockComment = bcPair;
                }

                if (lineComment is not null || blockComment is not null)
                {
                    comments = new CommentRule { LineComment = lineComment, BlockComment = blockComment };
                }
            }

            List<CharacterPair>? brackets = null;
            if (root.TryGetProperty("brackets", out var bracketsEl) && bracketsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in bracketsEl.EnumerateArray())
                {
                    if (TryReadPair(item, out var pair))
                    {
                        brackets ??= [];
                        brackets.Add(pair);
                    }
                }
            }

            List<IAutoClosingPairConditional>? autoClosing = null;
            if (root.TryGetProperty("autoClosingPairs", out var acEl) && acEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in acEl.EnumerateArray())
                {
                    if (TryReadPair(item, out var pair))
                    {
                        autoClosing ??= [];
                        autoClosing.Add(new AutoClosingPairConditional(pair.Open, pair.Close));
                    }
                    else if (item.ValueKind == JsonValueKind.Object &&
                             item.TryGetProperty("open", out var oEl) && oEl.ValueKind == JsonValueKind.String &&
                             item.TryGetProperty("close", out var clEl) && clEl.ValueKind == JsonValueKind.String)
                    {
                        var open = oEl.GetString();
                        var close = clEl.GetString();
                        if (!string.IsNullOrEmpty(open) && !string.IsNullOrEmpty(close))
                        {
                            List<string>? notIn = null;
                            if (item.TryGetProperty("notIn", out var notInEl) && notInEl.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var n in notInEl.EnumerateArray())
                                {
                                    if (n.ValueKind == JsonValueKind.String && n.GetString() is { Length: > 0 } ns)
                                    {
                                        notIn ??= [];
                                        notIn.Add(ns);
                                    }
                                }
                            }
                            autoClosing ??= [];
                            autoClosing.Add(new AutoClosingPairConditional(open, close) { NotIn = notIn });
                        }
                    }
                }
            }

            List<IAutoClosingPair>? surrounding = null;
            if (root.TryGetProperty("surroundingPairs", out var spEl) && spEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in spEl.EnumerateArray())
                {
                    if (TryReadPair(item, out var pair))
                    {
                        surrounding ??= [];
                        surrounding.Add(new AutoClosingPair(pair.Open, pair.Close));
                    }
                    else if (item.ValueKind == JsonValueKind.Object &&
                             item.TryGetProperty("open", out var oEl) && oEl.ValueKind == JsonValueKind.String &&
                             item.TryGetProperty("close", out var clEl) && clEl.ValueKind == JsonValueKind.String)
                    {
                        var open = oEl.GetString();
                        var close = clEl.GetString();
                        if (!string.IsNullOrEmpty(open) && !string.IsNullOrEmpty(close))
                        {
                            surrounding ??= [];
                            surrounding.Add(new AutoClosingPair(open, close));
                        }
                    }
                }
            }

            FoldingRules? folding = null;
            if (root.TryGetProperty("folding", out var foldEl) && foldEl.ValueKind == JsonValueKind.Object)
            {
                bool? offSide = foldEl.TryGetProperty("offSide", out var osEl) && osEl.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? osEl.GetBoolean()
                    : null;
                FoldingMarkers? markers = null;
                if (foldEl.TryGetProperty("markers", out var mEl) && mEl.ValueKind == JsonValueKind.Object &&
                    mEl.TryGetProperty("start", out var msEl) && msEl.ValueKind == JsonValueKind.String &&
                    mEl.TryGetProperty("end", out var meEl) && meEl.ValueKind == JsonValueKind.String)
                {
                    var startRx = TextMateRegexTranslator.TryCompile(msEl.GetString() ?? string.Empty);
                    var endRx = TextMateRegexTranslator.TryCompile(meEl.GetString() ?? string.Empty);
                    if (startRx is not null && endRx is not null)
                        markers = new FoldingMarkers(startRx, endRx);
                }

                if (offSide is not null || markers is not null)
                    folding = new FoldingRules { OffSide = offSide, Markers = markers };
            }

            return new LanguageConfiguration
            {
                Comments = comments,
                Brackets = brackets,
                AutoClosingPairs = autoClosing,
                SurroundingPairs = surrounding,
                Folding = folding,
            };
        }
        catch
        {
            return null;
        }
    }

    private static bool TryReadPair(JsonElement el, out CharacterPair pair)
    {
        pair = default;
        if (el.ValueKind != JsonValueKind.Array || el.GetArrayLength() != 2)
            return false;

        var first = el[0];
        var second = el[1];
        if (first.ValueKind != JsonValueKind.String || second.ValueKind != JsonValueKind.String)
            return false;

        var open = first.GetString();
        var close = second.GetString();
        if (string.IsNullOrEmpty(open) || string.IsNullOrEmpty(close))
            return false;

        pair = new CharacterPair(open, close);
        return true;
    }

    private static IReadOnlyList<string> NormalizeScopeList(IReadOnlyList<string>? scopes)
    {
        if (scopes is null || scopes.Count == 0)
            return Array.Empty<string>();

        var result = new List<string>(scopes.Count);
        for (int i = 0; i < scopes.Count; i++)
        {
            var s = scopes[i]?.Trim();
            if (!string.IsNullOrEmpty(s))
                result.Add(s);
        }
        return result;
    }

    private static void NotifyChanged(string? languageId)
    {
        var handler = Changed;
        if (handler is null) return;
        foreach (Action<string?> subscriber in handler.GetInvocationList())
        {
            try { subscriber(languageId); }
            catch { }
        }
    }
}
