namespace AwA.Arc;

/// <summary>
/// Entry point for the optional <c>AwA.Arc.Highlighting</c> package. Installs the pure-.NET Monarch tokenizer
/// (89 Monaco built-in languages plus JSX/TSX, JSON, TOML, Makefile, LaTeX, BibTeX, ShaderLab, Assembly, AsciiDoc,
/// Typst, Ignore and Log) for <see cref="CodeBlock"/> and <c>AwA.Arc.Markdown</c> fenced code blocks.
/// </summary>
public static class ArcHighlighting
{
    /// <summary>Installs Monarch syntax highlighting globally for AwA.Arc components.</summary>
    public static void Enable()
    {
        CodeBlockHighlighter.Provider = MonarchCodeHighlighter.Shared;
    }

    /// <summary>Whether Monarch syntax highlighting is currently installed.</summary>
    public static bool IsEnabled => ReferenceEquals(CodeBlockHighlighter.Provider, MonarchCodeHighlighter.Shared);

    /// <summary>Prewarms the specified language grammars on a background thread; unknown names are ignored.</summary>
    public static Task PrewarmAsync(IEnumerable<string> languages)
    {
        Enable();
        return MonarchCodeHighlighter.Shared.PrewarmAsync(languages);
    }

    /// <summary>Prewarms the specified language grammars on a background thread; unknown names are ignored.</summary>
    public static Task PrewarmAsync(params string[] languages) => PrewarmAsync((IEnumerable<string>)languages);
}
