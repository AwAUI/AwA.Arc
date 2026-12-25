using AwAUI;
using AwAUI.Graphics;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using TokenFontStyle = AwA.Arc.Editor.Tokens.FontStyle;

namespace AwA.Arc;

internal enum CodeEditorThemeColor
{
    Error,
    Warning,
    Info,
    Hint,
    Muted,
    FindMatch,
    FindMatchBorder,
    FindMatchHighlight,
    FindRangeHighlight,
    WordHighlight,
    WordHighlightStrong,
    SelectionHighlight,
    BracketMatch,
    BracketMatchBorder,
    LinkedEditing,
    RangeHighlight,
    InlayHintForeground,
    InlayHintBackground,
    GutterGlyph,
    FoldBackground,
    Link,
    SnippetTabstopHighlight,
    SnippetFinalTabstopHighlightBorder,
    ColorDecoratorBorder,
    DropTarget,
    SelectionAnchor,
    DiffInsertedLine,
    DiffRemovedLine,
    DiffInsertedText,
    DiffRemovedText,
}

internal readonly record struct DecorationBrush
{
    private DecorationBrush(Color? color, CodeEditorThemeColor? themeColor)
    {
        FixedColor = color;
        ThemeColor = themeColor;
    }

    public Color? FixedColor { get; }
    public CodeEditorThemeColor? ThemeColor { get; }
    public bool IsEmpty => FixedColor is null && ThemeColor is null;

    public Color? Resolve(CodeEditorPalette palette) =>
        FixedColor ?? (ThemeColor is { } tc ? palette.ResolveThemeColor(tc) : null);

    public static implicit operator DecorationBrush(CodeEditorThemeColor color) => new(null, color);
    public static DecorationBrush From(Color color) => new(color, null);
}

internal enum DecorationUnderlineKind
{
    None,
    Solid,
    Squiggly,
    Dotted,
    Dashed,
}

internal sealed record CodeEditorDecorationStyle
{
    public DecorationBrush Background { get; init; }
    public DecorationBrush Border { get; init; }
    public double BorderThickness { get; init; } = 1;
    public DecorationBrush Foreground { get; init; }
    public TokenFontStyle FontStyle { get; init; }
    public double Opacity { get; init; } = 1;
    public DecorationUnderlineKind Underline { get; init; }
    public DecorationBrush UnderlineBrush { get; init; }
    public VectorPath? Glyph { get; init; }
    public DecorationBrush GlyphBrush { get; init; }
    public DecorationBrush MarginBackground { get; init; }
    public double MarginWidth { get; init; }
    public DecorationBrush InlineBackground { get; init; }
    public double InlineCornerRadius { get; init; }
    public double InlineHorizontalPadding { get; init; }
    public double InlineVerticalInset { get; init; }
    public double InlineBoxSize { get; init; }
    public string? ContentText { get; init; }
    public double ContentMarginEm { get; init; }
    public double CollapsedWidth { get; init; }
}

internal sealed class CodeEditorDecorationStyles
{
    public const string InlayHintClass = "arc-inlay-hint";
    public const string InlayHintPaddingClass = "arc-inlay-hint-pad";

    private readonly Dictionary<string, List<(object Token, CodeEditorDecorationStyle Style, CodeEditorDecorationStyle[] Single)>> _styles = new(StringComparer.Ordinal);
    private int _batchDepth;
    private bool _batchDirty;

    public CodeEditorDecorationStyles()
    {
        using (Batch())
        {
            Register(DecorationClassNames.EditorErrorDecoration, new CodeEditorDecorationStyle { Underline = DecorationUnderlineKind.Squiggly, UnderlineBrush = CodeEditorThemeColor.Error });
            Register(DecorationClassNames.EditorWarningDecoration, new CodeEditorDecorationStyle { Underline = DecorationUnderlineKind.Squiggly, UnderlineBrush = CodeEditorThemeColor.Warning });
            Register(DecorationClassNames.EditorInfoDecoration, new CodeEditorDecorationStyle { Underline = DecorationUnderlineKind.Squiggly, UnderlineBrush = CodeEditorThemeColor.Info });
            Register(DecorationClassNames.EditorHintDecoration, new CodeEditorDecorationStyle { Underline = DecorationUnderlineKind.Dotted, UnderlineBrush = CodeEditorThemeColor.Hint });
            Register(DecorationClassNames.EditorUnnecessaryDecoration, new CodeEditorDecorationStyle());
            Register(DecorationClassNames.EditorUnnecessaryInlineDecoration, new CodeEditorDecorationStyle { Opacity = 0.67 });
            Register(DecorationClassNames.EditorDeprecatedInlineDecoration, new CodeEditorDecorationStyle { FontStyle = TokenFontStyle.Strikethrough });
            Register(InlayHintClass, new CodeEditorDecorationStyle
            {
                InlineBackground = CodeEditorThemeColor.InlayHintBackground,
                Foreground = CodeEditorThemeColor.InlayHintForeground,
                InlineCornerRadius = 3,
                InlineHorizontalPadding = 2,
                InlineVerticalInset = 2,
            });
            Register(InlayHintPaddingClass, new CodeEditorDecorationStyle());
        }
    }

    public event Action? Changed;

    /// <summary>Coalesces all <see cref="Changed"/> notifications raised until the returned handle is disposed.</summary>
    public IDisposable Batch()
    {
        _batchDepth++;
        return RegistrationDisposable.ToDisposable(() =>
        {
            if (_batchDepth > 0 && --_batchDepth == 0 && _batchDirty)
            {
                _batchDirty = false;
                Changed?.Invoke();
            }
        });
    }

    private void NotifyChanged()
    {
        if (_batchDepth > 0) _batchDirty = true;
        else Changed?.Invoke();
    }

    public IDisposable Register(string className, CodeEditorDecorationStyle style)
    {
        var token = new object();
        if (!_styles.TryGetValue(className, out var list))
        {
            list = [];
            _styles[className] = list;
        }

        list.Add((token, style, [style]));
        NotifyChanged();
        return RegistrationDisposable.ToDisposable(() =>
        {
            if (_styles.TryGetValue(className, out var current))
            {
                current.RemoveAll(entry => ReferenceEquals(entry.Token, token));
                if (current.Count == 0) _styles.Remove(className);
                NotifyChanged();
            }
        });
    }

    public CodeEditorDecorationStyle? Get(string? className) =>
        className is not null && _styles.TryGetValue(className, out var list) && list.Count > 0 ? list[^1].Style : null;

    public IReadOnlyList<CodeEditorDecorationStyle> GetAll(string? className)
    {
        if (string.IsNullOrEmpty(className)) return [];
        if (_styles.TryGetValue(className, out var list) && list.Count > 0) return list[^1].Single;
        if (!className.Contains(' ')) return [];

        var result = new List<CodeEditorDecorationStyle>();
        foreach (var name in className.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Get(name) is { } part) result.Add(part);
        }
        return result;
    }
}
