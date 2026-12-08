using System.Globalization;
using StreamMark.Core.Highlighting;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace StreamMark.Highlighting.TextMate;

internal sealed class ThemeContext
{
    private readonly Registry _registry;
    private readonly Theme _theme;
    private readonly Dictionary<string, IGrammar?> _grammars = new(StringComparer.Ordinal);

    private uint[] _colors = new uint[64];
    private bool[] _colorResolved = new bool[64];

    private const int DefaultTokenColorId = 1;

    public ThemeContext(RegistryOptions options, ThemeName themeName, HighlightThemeKind kind)
    {
        _registry = new Registry(new ThemedRegistryOptions(options, themeName));
        _theme = _registry.GetTheme();

        var gui = _theme.GetGuiColorDictionary();
        uint fallbackFg = kind == HighlightThemeKind.Dark ? 0xFFD4D4D4u : 0xFF000000u;
        uint fallbackBg = kind == HighlightThemeKind.Dark ? 0xFF1E1E1Eu : 0xFFFFFFFFu;
        DefaultForeground = gui.TryGetValue("editor.foreground", out string? fg) && TryParseColor(fg, out uint f) ? f : fallbackFg;
        DefaultBackground = gui.TryGetValue("editor.background", out string? bg) && TryParseColor(bg, out uint b) ? b : fallbackBg;
    }

    public object Gate { get; } = new();
    public uint DefaultForeground { get; }
    public uint DefaultBackground { get; }

    public IGrammar? GetGrammarLocked(string scopeName)
    {
        if (!_grammars.TryGetValue(scopeName, out IGrammar? grammar))
        {
            try
            {
                grammar = _registry.LoadGrammar(scopeName);
            }
            catch (Exception)
            {
                grammar = null;
            }

            _grammars[scopeName] = grammar;
        }

        return grammar;
    }

    public uint ResolveForegroundLocked(int colorId)
    {
        if (colorId <= DefaultTokenColorId)
        {
            return 0;
        }

        if (colorId >= _colors.Length)
        {
            int size = Math.Max(colorId + 1, _colors.Length * 2);
            Array.Resize(ref _colors, size);
            Array.Resize(ref _colorResolved, size);
        }

        if (!_colorResolved[colorId])
        {
            uint argb = 0;
            try
            {
                string? text = _theme.GetColor(colorId);
                if (text is not null && TryParseColor(text, out uint parsed) && parsed != DefaultForeground)
                {
                    argb = parsed;
                }
            }
            catch (Exception)
            {
                argb = 0;
            }

            _colors[colorId] = argb;
            _colorResolved[colorId] = true;
        }

        return _colors[colorId];
    }

    internal static bool TryParseColor(string? text, out uint argb)
    {
        argb = 0;
        if (string.IsNullOrEmpty(text) || text[0] != '#')
        {
            return false;
        }

        ReadOnlySpan<char> hex = text.AsSpan(1);
        if (!uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint v))
        {
            return false;
        }

        switch (hex.Length)
        {
            case 3:
            {
                uint r = (v >> 8) & 0xF, g = (v >> 4) & 0xF, b = v & 0xF;
                argb = 0xFF000000u | (r * 0x11) << 16 | (g * 0x11) << 8 | (b * 0x11);
                return true;
            }
            case 4:
            {
                uint r = (v >> 12) & 0xF, g = (v >> 8) & 0xF, b = (v >> 4) & 0xF, a = v & 0xF;
                argb = (a * 0x11) << 24 | (r * 0x11) << 16 | (g * 0x11) << 8 | (b * 0x11);
                return true;
            }
            case 6:
                argb = 0xFF000000u | v;
                return true;
            case 8:
                argb = (v & 0xFF) << 24 | (v >> 8);
                return true;
            default:
                return false;
        }
    }

    internal sealed class ThemedRegistryOptions(RegistryOptions inner, ThemeName theme) : IRegistryOptions
    {
        internal const string MarkdownScope = "text.html.markdown";

        public IRawTheme GetTheme(string scopeName) => inner.GetTheme(scopeName);

        public IRawGrammar GetGrammar(string scopeName)
        {
            IRawGrammar grammar = inner.GetGrammar(scopeName);
            if (grammar is not null && !string.Equals(scopeName, MarkdownScope, StringComparison.Ordinal))
            {
                RemoveMarkdownIncludes(grammar);
            }

            return grammar!;
        }

        private static void RemoveMarkdownIncludes(object? node)
        {
            switch (node)
            {
                case IDictionary<string, object> rule:
                    foreach (object value in rule.Values)
                    {
                        RemoveMarkdownIncludes(value);
                    }

                    break;
                case System.Collections.IList list:
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        if (IsMarkdownInclude(list[i]))
                        {
                            list.RemoveAt(i);
                        }
                        else
                        {
                            RemoveMarkdownIncludes(list[i]);
                        }
                    }

                    break;
            }
        }

        private static bool IsMarkdownInclude(object? node) =>
            node is IDictionary<string, object> rule && rule.TryGetValue("include", out object? include) && include is string target &&
            (string.Equals(target, MarkdownScope, StringComparison.Ordinal) ||
             target.StartsWith(MarkdownScope + "#", StringComparison.Ordinal));

        public ICollection<string> GetInjections(string scopeName) => inner.GetInjections(scopeName);

        public IRawTheme GetDefaultTheme() => inner.LoadTheme(theme);
    }
}
