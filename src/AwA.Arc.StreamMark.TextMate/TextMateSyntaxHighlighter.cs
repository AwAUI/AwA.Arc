using System.Collections.Concurrent;
using StreamMark.Core.Highlighting;
using TextMateSharp.Grammars;

namespace StreamMark.Highlighting.TextMate;

/// <summary>
/// 基于 TextMateSharp（VS Code 同款 TextMate 语法与主题）的增量代码高亮器。
/// </summary>
public sealed class TextMateSyntaxHighlighter : ISyntaxHighlighter
{
    private const int MaxScopeCacheEntries = 1024;

    private static readonly Lazy<RegistryOptions> SharedOptions =
        new(() => new RegistryOptions(ThemeName.DarkPlus), LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly Lazy<ThemeContext> _dark;
    private readonly Lazy<ThemeContext> _light;
    private readonly ConcurrentDictionary<string, string?> _scopeCache = new(StringComparer.Ordinal);

    public TextMateSyntaxHighlighter(ThemeName darkTheme = ThemeName.DarkPlus, ThemeName lightTheme = ThemeName.LightPlus)
    {
        DarkTheme = darkTheme;
        LightTheme = lightTheme;
        _dark = new Lazy<ThemeContext>(() => new ThemeContext(SharedOptions.Value, darkTheme, HighlightThemeKind.Dark),
            LazyThreadSafetyMode.ExecutionAndPublication);
        _light = new Lazy<ThemeContext>(() => new ThemeContext(SharedOptions.Value, lightTheme, HighlightThemeKind.Light),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public ThemeName DarkTheme { get; }
    public ThemeName LightTheme { get; }

    public bool SupportsLanguage(string? language) => ResolveScope(language) is not null;

    public IHighlightSession CreateSession(string language, HighlightThemeKind theme)
    {
        string? scope = ResolveScope(language);
        return scope is null
            ? new TextMateHighlightSession(null, null)
            : new TextMateHighlightSession(GetContext(theme), scope);
    }

    public (uint Foreground, uint Background) GetThemeColors(HighlightThemeKind theme)
    {
        ThemeContext context = GetContext(theme);
        return (context.DefaultForeground, context.DefaultBackground);
    }

    public void Prewarm(params string[] languages)
    {
        _ = PrewarmAsync(HighlightThemeKind.Dark, languages);
        _ = PrewarmAsync(HighlightThemeKind.Light, languages);
    }

    public Task PrewarmAsync(HighlightThemeKind theme, params IEnumerable<string> languages)
    {
        ArgumentNullException.ThrowIfNull(languages);
        string[] scopes = languages.Select(ResolveScope).OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
        if (scopes.Length == 0)
        {
            return Task.CompletedTask;
        }

        return Task.Run(() =>
        {
            ThemeContext context = GetContext(theme);
            foreach (string scope in scopes)
            {
                lock (context.Gate)
                {
                    try
                    {
                        context.GetGrammarLocked(scope)?.TokenizeLine2("", null, TextMateHighlightSession.LineTimeLimit);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        });
    }

    internal string? ResolveScope(string? language)
    {
        string? name = LanguageAliases.Normalize(language);
        if (name is null) return null;
        if (_scopeCache.TryGetValue(name, out string? cached)) return cached;

        string? scope = ResolveScopeCore(name);
        if (scope is not null || _scopeCache.Count < MaxScopeCacheEntries)
        {
            _scopeCache.TryAdd(name, scope);
        }
        return scope;
    }

    private static string? ResolveScopeCore(string name)
    {
        if (LanguageAliases.IsPlain(name)) return null;

        RegistryOptions options = SharedOptions.Value;
        try
        {
            if (LanguageAliases.TryGetLanguageId(name, out string languageId))
            {
                return options.GetScopeByLanguageId(languageId);
            }

            return options.GetScopeByLanguageId(name) ?? options.GetScopeByExtension("." + name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private ThemeContext GetContext(HighlightThemeKind theme) =>
        theme == HighlightThemeKind.Light ? _light.Value : _dark.Value;
}
