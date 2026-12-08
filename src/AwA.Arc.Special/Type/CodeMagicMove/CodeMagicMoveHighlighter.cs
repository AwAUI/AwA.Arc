using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>Syntax role of a highlighted word, matching Arc's <c>CodeBlockSyntaxKind</c> OKLCH palette.</summary>
internal enum CodeMagicMoveSyntaxKind : byte
{
    None,
    Comment,
    String,
    Number,
    Keyword,
    Type,
    Function,
    Property,
    Tag,
    Punctuation,
    Inserted,
    Deleted,
}

/// <summary>
/// Built-in, AOT-safe multi-language syntax tokenizer and Arc OKLCH role color resolver for <see cref="CodeMagicMove"/>.
/// Supports TSX/JSX/TypeScript/JavaScript, C#, JSON/JSONC, Python, Rust, Go, CSS, HTML/XML, SQL, Shell, YAML, and Diff,
/// producing per-word roles matching Arc's exact light and dark OKLCH syntax palette.
/// </summary>
internal static class CodeMagicMoveHighlighter
{
    private static readonly HashSet<string> s_tsKeywords = new(StringComparer.Ordinal)
    {
        "import", "export", "from", "default", "function", "const", "let", "var", "return", "if", "else",
        "for", "while", "do", "switch", "case", "break", "continue", "try", "catch", "finally", "throw",
        "async", "await", "yield", "new", "delete", "typeof", "instanceof", "in", "of", "as", "is",
        "class", "extends", "implements", "interface", "type", "enum", "namespace", "declare", "readonly",
        "public", "private", "protected", "static", "abstract", "override", "get", "set", "super", "this",
        "true", "false", "null", "undefined", "void", "never", "unknown", "any", "keyof", "satisfies",
    };

    private static readonly HashSet<string> s_csKeywords = new(StringComparer.Ordinal)
    {
        "public", "private", "protected", "internal", "static", "readonly", "sealed", "abstract", "virtual",
        "override", "partial", "async", "await", "class", "struct", "record", "interface", "enum", "namespace",
        "using", "var", "new", "return", "if", "else", "switch", "case", "default", "for", "foreach", "while",
        "do", "break", "continue", "try", "catch", "finally", "throw", "in", "out", "ref", "params", "is", "as",
        "not", "and", "or", "with", "init", "get", "set", "where", "yield", "lock", "fixed", "unsafe", "checked",
        "unchecked", "nameof", "typeof", "sizeof", "default", "true", "false", "null", "this", "base", "void",
        "bool", "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "float", "double", "decimal",
        "char", "string", "object", "dynamic", "nint", "nuint", "required", "file", "scoped",
    };

    private static readonly HashSet<string> s_pyKeywords = new(StringComparer.Ordinal)
    {
        "def", "class", "return", "if", "elif", "else", "for", "while", "break", "continue", "pass", "import",
        "from", "as", "with", "try", "except", "finally", "raise", "async", "await", "yield", "lambda", "and",
        "or", "not", "in", "is", "None", "True", "False", "global", "nonlocal", "del", "assert", "match", "case",
    };

    private static readonly HashSet<string> s_rustKeywords = new(StringComparer.Ordinal)
    {
        "fn", "let", "mut", "const", "static", "pub", "struct", "enum", "trait", "impl", "for", "in", "while",
        "loop", "if", "else", "match", "return", "break", "continue", "use", "mod", "crate", "super", "self",
        "Self", "async", "await", "move", "ref", "type", "where", "unsafe", "extern", "true", "false", "as", "dyn",
    };

    private static readonly HashSet<string> s_goKeywords = new(StringComparer.Ordinal)
    {
        "package", "import", "func", "var", "const", "type", "struct", "interface", "map", "chan", "return",
        "if", "else", "for", "range", "switch", "case", "default", "break", "continue", "defer", "go", "select",
        "true", "false", "nil", "iota", "make", "new", "len", "cap", "append",
    };

    private static readonly HashSet<string> s_sqlKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "SELECT", "FROM", "WHERE", "JOIN", "INNER", "LEFT", "RIGHT", "OUTER", "ON", "AS", "ORDER", "BY",
        "GROUP", "HAVING", "LIMIT", "OFFSET", "INSERT", "INTO", "VALUES", "UPDATE", "SET", "DELETE", "CREATE",
        "TABLE", "INDEX", "ALTER", "DROP", "AND", "OR", "NOT", "IN", "IS", "NULL", "TRUE", "FALSE", "DISTINCT",
        "COUNT", "SUM", "AVG", "MIN", "MAX", "CASE", "WHEN", "THEN", "ELSE", "END", "ASC", "DESC", "WITH",
    };

    private static readonly HashSet<string> s_shellKeywords = new(StringComparer.Ordinal)
    {
        "if", "then", "else", "elif", "fi", "for", "in", "do", "done", "while", "until", "case", "esac",
        "function", "return", "exit", "export", "local", "readonly", "echo", "printf", "cd", "set", "unset",
        "true", "false",
    };

    private static readonly HashSet<string> s_tsBuiltinTypes = new(StringComparer.Ordinal)
    {
        "string", "number", "boolean", "bigint", "symbol", "object", "Record", "Promise", "Array", "Map", "Set",
        "Readonly", "Partial", "Required", "Pick", "Omit", "HTMLElement", "ReactNode", "FC", "JSX",
    };

    /// <summary>Resolves the effective language key from explicit <paramref name="language"/> and optional <paramref name="fileName"/>.</summary>
    public static string ResolveLanguage(string? language, string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(language))
        {
            string norm = language.Trim().ToLowerInvariant();
            if (norm.StartsWith('.')) norm = norm[1..];
            return norm;
        }
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            int dot = fileName.LastIndexOf('.');
            if (dot >= 0 && dot + 1 < fileName.Length)
            {
                return fileName[(dot + 1)..].ToLowerInvariant();
            }
        }
        return string.Empty;
    }

    /// <summary>
    /// Classifies every word in <paramref name="source"/> into an Arc syntax role using the resolved language grammar.
    /// </summary>
    public static CodeMagicMoveSyntaxKind[] Classify(CodeMagicMoveSource source, string? language, string? fileName = null)
    {
        CodeMagicMoveWord[] words = source.Words;
        var kinds = new CodeMagicMoveSyntaxKind[words.Length];
        if (words.Length == 0)
        {
            return kinds;
        }

        string lang = ResolveLanguage(language, fileName);
        if (string.IsNullOrEmpty(lang) || lang is "text" or "plaintext" or "plain" or "txt")
        {
            return kinds;
        }

        if (lang is "json" or "jsonc")
        {
            ClassifyJson(words, kinds);
            return kinds;
        }

        if (lang is "diff" or "patch")
        {
            ClassifyDiff(source, kinds);
            return kinds;
        }

        bool isTsx = lang is "tsx" or "jsx" or "ts" or "typescript" or "js" or "javascript" or "mjs" or "cjs";
        bool isCSharp = lang is "csharp" or "cs" or "c#";
        bool isPython = lang is "py" or "python";
        bool isRust = lang is "rs" or "rust";
        bool isGo = lang is "go" or "golang";
        bool isHtml = lang is "html" or "xml" or "xaml" or "axaml" or "svg";
        bool isCss = lang is "css" or "scss" or "less";
        bool isSql = lang is "sql";
        bool isShell = lang is "sh" or "bash" or "zsh" or "shell";
        bool isYaml = lang is "yaml" or "yml";

        HashSet<string>? keywords = isTsx ? s_tsKeywords
            : isCSharp ? s_csKeywords
            : isPython ? s_pyKeywords
            : isRust ? s_rustKeywords
            : isGo ? s_goKeywords
            : isSql ? s_sqlKeywords
            : isShell ? s_shellKeywords
            : null;

        bool inBlockComment = false;
        bool inTagOpen = false;
        int tagOpenLine = -1;

        for (int i = 0; i < words.Length; i++)
        {
            CodeMagicMoveWord w = words[i];
            string text = w.Text;
            char first = text[0];

            // Handle C-style block comments spanning words/lines.
            if (inBlockComment)
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Comment;
                if (first == '*' && i + 1 < words.Length && words[i + 1].Line == w.Line && words[i + 1].Column == w.End && words[i + 1].Text == "/")
                {
                    kinds[i + 1] = CodeMagicMoveSyntaxKind.Comment;
                    i++;
                    inBlockComment = false;
                }
                continue;
            }

            if (first == '/' && i + 1 < words.Length && words[i + 1].Line == w.Line && words[i + 1].Column == w.End && words[i + 1].Text == "*")
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Comment;
                kinds[i + 1] = CodeMagicMoveSyntaxKind.Comment;
                i++;
                inBlockComment = true;
                continue;
            }

            // Line comments (// for C-like, # for Python/Shell/YAML, -- for SQL).
            if (text.StartsWith("//", StringComparison.Ordinal))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Comment;
                continue;
            }
            if ((isPython || isShell || isYaml) && first == '#')
            {
                MarkRestOfLine(words, kinds, i, CodeMagicMoveSyntaxKind.Comment);
                while (i + 1 < words.Length && words[i + 1].Line == w.Line) i++;
                continue;
            }
            if (isSql && first == '-' && i + 1 < words.Length && words[i + 1].Line == w.Line && words[i + 1].Column == w.End && words[i + 1].Text == "-")
            {
                MarkRestOfLine(words, kinds, i, CodeMagicMoveSyntaxKind.Comment);
                while (i + 1 < words.Length && words[i + 1].Line == w.Line) i++;
                continue;
            }

            // String literals.
            if (first is '"' or '\'' or '`')
            {
                kinds[i] = CodeMagicMoveSyntaxKind.String;
                continue;
            }

            // Numeric literals.
            if (char.IsDigit(first))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Number;
                continue;
            }

            // Punctuation and JSX/HTML tag state tracking.
            if (!CodeMagicMoveSource.IsWordChar(first))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Punctuation;
                if ((isTsx || isHtml) && first == '<')
                {
                    // Distinguish JSX/HTML tag from less-than operator: `<tag` or `</tag`
                    bool nextIsSlash = i + 1 < words.Length && words[i + 1].Line == w.Line && words[i + 1].Column == w.End && words[i + 1].Text == "/";
                    int nameIdx = nextIsSlash ? i + 2 : i + 1;
                    if (nameIdx < words.Length && words[nameIdx].Line == w.Line && CodeMagicMoveSource.IsWordChar(words[nameIdx].Text[0]))
                    {
                        inTagOpen = true;
                        tagOpenLine = w.Line;
                    }
                }
                else if (first == '>')
                {
                    inTagOpen = false;
                }
                else if (first == '{')
                {
                    // Inside JSX attribute expression `{flip}` we are back to JS expressions until `}`
                }
                continue;
            }

            CodeMagicMoveWord? prev = i > 0 ? words[i - 1] : null;
            CodeMagicMoveWord? next = i + 1 < words.Length ? words[i + 1] : null;
            bool prevSameLine = prev is { } p0 && p0.Line == w.Line;
            bool nextSameLine = next is { } n0 && n0.Line == w.Line;

            // JSX / HTML tag names and attribute names.
            if (isTsx || isHtml)
            {
                bool afterOpenTag = prevSameLine && prev!.Value.Text == "<" && prev.Value.End == w.Column;
                bool afterCloseTag = prevSameLine && prev!.Value.Text == "/" && prev.Value.End == w.Column
                    && i >= 2 && words[i - 2].Line == w.Line && words[i - 2].Text == "<";
                if (afterOpenTag || afterCloseTag)
                {
                    kinds[i] = char.IsUpper(first) ? CodeMagicMoveSyntaxKind.Type : CodeMagicMoveSyntaxKind.Tag;
                    continue;
                }

                // Multi-word hyphenated JSX/HTML attributes like `aria-pressed={dark}` or `onClick={flip}`
                if (inTagOpen)
                {
                    bool nextIsEq = nextSameLine && next!.Value.Text == "=";
                    bool nextIsHyphen = nextSameLine && next!.Value.Text == "-" && next.Value.End == w.End;
                    bool prevIsHyphen = prevSameLine && prev!.Value.Text == "-" && prev.Value.End == w.Column;
                    if (nextIsEq || nextIsHyphen || prevIsHyphen)
                    {
                        kinds[i] = CodeMagicMoveSyntaxKind.Property;
                        continue;
                    }
                }

                // Keep multi-line JSX opening tags active across indented attribute lines.
                if (inTagOpen && tagOpenLine != w.Line && nextSameLine && (next!.Value.Text == "=" || next.Value.Text == "-"))
                {
                    kinds[i] = CodeMagicMoveSyntaxKind.Property;
                    continue;
                }
            }

            // CSS property names before `:`
            if (isCss && nextSameLine && next!.Value.Text == ":")
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Property;
                continue;
            }

            // YAML keys before `:`
            if (isYaml && nextSameLine && next!.Value.Text == ":")
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Property;
                continue;
            }

            // Language keywords.
            if (keywords is not null && keywords.Contains(text))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Keyword;
                continue;
            }

            // Built-in TS types.
            if (isTsx && s_tsBuiltinTypes.Contains(text))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Type;
                continue;
            }

            // Function declaration or invocation: `name(` or `name<...>(`, or after `function` / `def` / `fn` / `func`
            bool afterFuncKeyword = prevSameLine && prev!.Value.Text is "function" or "def" or "fn" or "func";
            bool beforeCallParen = nextSameLine && next!.Value.Text == "(" && next.Value.Column == w.End;
            if (afterFuncKeyword || beforeCallParen)
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Function;
                continue;
            }

            // Object literal / named parameter property: `key: value`
            if ((isTsx || isCSharp) && nextSameLine && next!.Value.Text == ":" && next.Value.Column == w.End)
            {
                // Avoid coloring ternary `cond ? a : b` where `:` has a space before it (handled by Column == w.End).
                kinds[i] = CodeMagicMoveSyntaxKind.Property;
                continue;
            }

            // Member access `.prop` (when not a method call, which was already caught above).
            if (prevSameLine && prev!.Value.Text == "." && prev.Value.End == w.Column)
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Property;
                continue;
            }

            // PascalCase identifiers are types/components in C#, TS/TSX, Rust, Go (except JSX text between `>` and `<`).
            bool isJsxText = isTsx && prevSameLine && prev!.Value.Text == ">" && nextSameLine && next!.Value.Text == "<";
            if (!isJsxText && (isCSharp || isTsx || isRust || isGo) && char.IsUpper(first) && HasLowerChar(text))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Type;
                continue;
            }

            // Default plain identifier.
            kinds[i] = CodeMagicMoveSyntaxKind.None;
        }

        return kinds;
    }

    private static void ClassifyJson(CodeMagicMoveWord[] words, CodeMagicMoveSyntaxKind[] kinds)
    {
        for (int i = 0; i < words.Length; i++)
        {
            CodeMagicMoveWord w = words[i];
            string text = w.Text;
            char first = text[0];

            if (text.StartsWith("//", StringComparison.Ordinal))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Comment;
            }
            else if (first == '"')
            {
                bool isKey = i + 1 < words.Length && words[i + 1].Line == w.Line && words[i + 1].Text == ":";
                kinds[i] = isKey ? CodeMagicMoveSyntaxKind.Property : CodeMagicMoveSyntaxKind.String;
            }
            else if (char.IsDigit(first) || (first == '-' && i + 1 < words.Length && char.IsDigit(words[i + 1].Text[0])))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Number;
            }
            else if (text is "true" or "false" or "null")
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Keyword;
            }
            else if (!CodeMagicMoveSource.IsWordChar(first))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Punctuation;
            }
        }
    }

    private static void ClassifyDiff(CodeMagicMoveSource source, CodeMagicMoveSyntaxKind[] kinds)
    {
        for (int i = 0; i < source.Words.Length; i++)
        {
            string line = source.Lines[source.Words[i].Line];
            if (line.StartsWith("+", StringComparison.Ordinal) && !line.StartsWith("+++", StringComparison.Ordinal))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Inserted;
            }
            else if (line.StartsWith("-", StringComparison.Ordinal) && !line.StartsWith("---", StringComparison.Ordinal))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Deleted;
            }
            else if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                kinds[i] = CodeMagicMoveSyntaxKind.Keyword;
            }
        }
    }

    private static void MarkRestOfLine(CodeMagicMoveWord[] words, CodeMagicMoveSyntaxKind[] kinds, int startIndex, CodeMagicMoveSyntaxKind kind)
    {
        int line = words[startIndex].Line;
        for (int j = startIndex; j < words.Length && words[j].Line == line; j++)
        {
            kinds[j] = kind;
        }
    }

    private static bool HasLowerChar(string text)
    {
        for (int i = 1; i < text.Length; i++)
        {
            if (char.IsLower(text[i])) return true;
        }
        return false;
    }

    /// <summary>
    /// Exact Arc OKLCH syntax role color palette (mirrors <c>CodeBlockSyntaxColors.Get</c> in <c>AwA.Arc</c>).
    /// </summary>
    public static Color GetColor(CodeMagicMoveSyntaxKind kind, bool isDarkMode, Color fallbackForeground)
    {
        var n = ArcPalette.Neutrals(isDarkMode);
        return kind switch
        {
            CodeMagicMoveSyntaxKind.Comment => n.TextMuted,
            CodeMagicMoveSyntaxKind.Punctuation => n.TextSecondary,
            CodeMagicMoveSyntaxKind.Inserted => n.Success,
            CodeMagicMoveSyntaxKind.Deleted => n.Danger,
            CodeMagicMoveSyntaxKind.String => isDarkMode ? Oklch.ToColor(0.77, 0.15, 150) : Oklch.ToColor(0.46, 0.13, 150),
            CodeMagicMoveSyntaxKind.Number => isDarkMode ? Oklch.ToColor(0.80, 0.14, 75) : Oklch.ToColor(0.50, 0.14, 55),
            CodeMagicMoveSyntaxKind.Keyword => isDarkMode ? Oklch.ToColor(0.78, 0.16, 285) : Oklch.ToColor(0.48, 0.15, 285),
            CodeMagicMoveSyntaxKind.Type => isDarkMode ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            CodeMagicMoveSyntaxKind.Function => isDarkMode ? Oklch.ToColor(0.80, 0.13, 25) : Oklch.ToColor(0.43, 0.12, 25),
            CodeMagicMoveSyntaxKind.Property => isDarkMode ? Oklch.ToColor(0.79, 0.12, 85) : Oklch.ToColor(0.44, 0.12, 85),
            CodeMagicMoveSyntaxKind.Tag => isDarkMode ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            _ => fallbackForeground,
        };
    }
}
