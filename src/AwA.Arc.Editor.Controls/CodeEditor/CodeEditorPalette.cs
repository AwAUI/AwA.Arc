using AwAUI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.Tokens;

namespace AwA.Arc;

/// <summary>
/// Resolves every semantic color of <see cref="CodeEditor"/> and <see cref="DiffEditor"/> from
/// <see cref="ArcDesignTokens"/> and the active <see cref="StandaloneTheme"/>.
/// </summary>
internal sealed record CodeEditorPalette
{
    public bool IsDark { get; init; }
    public Color Background { get; init; }
    public Color Foreground { get; init; }
    public Color GutterBackground { get; init; }
    public Color GutterBorder { get; init; }
    public Color LineNumber { get; init; }
    public Color ActiveLineNumber { get; init; }
    public Color CurrentLineBackground { get; init; }
    public Color SelectionBackground { get; init; }
    public Color InactiveSelectionBackground { get; init; }
    public Color CursorColor { get; init; }
    public Color IndentGuide { get; init; }
    public Color ActiveIndentGuide { get; init; }
    public Color ScrollbarThumb { get; init; }
    public Color ScrollbarThumbHover { get; init; }
    public Color MinimapSlider { get; init; }

    // Decoration theme colors
    public Color Error { get; init; }
    public Color Warning { get; init; }
    public Color Info { get; init; }
    public Color Hint { get; init; }
    public Color Muted { get; init; }
    public Color FindMatch { get; init; }
    public Color FindMatchHighlight { get; init; }
    public Color FindRangeHighlight { get; init; }
    public Color WordHighlight { get; init; }
    public Color WordHighlightStrong { get; init; }
    public Color SelectionHighlight { get; init; }
    public Color BracketMatch { get; init; }
    public Color BracketMatchBorder { get; init; }
    public Color LinkedEditing { get; init; }
    public Color RangeHighlight { get; init; }
    public Color InlayHintForeground { get; init; }
    public Color InlayHintBackground { get; init; }
    public Color GutterGlyph { get; init; }
    public Color FoldBackground { get; init; }
    public Color Link { get; init; }
    public Color SnippetTabstopHighlight { get; init; }
    public Color SnippetFinalTabstopHighlightBorder { get; init; }
    public Color ColorDecoratorBorder { get; init; }
    public Color DropTarget { get; init; }
    public Color SelectionAnchor { get; init; }

    // Diff colors
    public Color DiffInsertedLine { get; init; }
    public Color DiffRemovedLine { get; init; }
    public Color DiffInsertedText { get; init; }
    public Color DiffRemovedText { get; init; }
    public Color DiffMovedBlock { get; init; }
    public Color DiffEmptyLines { get; init; }

    public Color ResolveThemeColor(CodeEditorThemeColor kind) => kind switch
    {
        CodeEditorThemeColor.Error => Error,
        CodeEditorThemeColor.Warning => Warning,
        CodeEditorThemeColor.Info => Info,
        CodeEditorThemeColor.Hint => Hint,
        CodeEditorThemeColor.Muted => Muted,
        CodeEditorThemeColor.FindMatch => FindMatch,
        CodeEditorThemeColor.FindMatchHighlight => FindMatchHighlight,
        CodeEditorThemeColor.FindRangeHighlight => FindRangeHighlight,
        CodeEditorThemeColor.WordHighlight => WordHighlight,
        CodeEditorThemeColor.WordHighlightStrong => WordHighlightStrong,
        CodeEditorThemeColor.SelectionHighlight => SelectionHighlight,
        CodeEditorThemeColor.BracketMatch => BracketMatch,
        CodeEditorThemeColor.BracketMatchBorder => BracketMatchBorder,
        CodeEditorThemeColor.LinkedEditing => LinkedEditing,
        CodeEditorThemeColor.RangeHighlight => RangeHighlight,
        CodeEditorThemeColor.InlayHintForeground => InlayHintForeground,
        CodeEditorThemeColor.InlayHintBackground => InlayHintBackground,
        CodeEditorThemeColor.GutterGlyph => GutterGlyph,
        CodeEditorThemeColor.FoldBackground => FoldBackground,
        CodeEditorThemeColor.Link => Link,
        CodeEditorThemeColor.SnippetTabstopHighlight => SnippetTabstopHighlight,
        CodeEditorThemeColor.SnippetFinalTabstopHighlightBorder => SnippetFinalTabstopHighlightBorder,
        CodeEditorThemeColor.ColorDecoratorBorder => ColorDecoratorBorder,
        CodeEditorThemeColor.DropTarget => DropTarget,
        CodeEditorThemeColor.SelectionAnchor => SelectionAnchor,
        CodeEditorThemeColor.DiffInsertedLine => DiffInsertedLine,
        CodeEditorThemeColor.DiffRemovedLine => DiffRemovedLine,
        CodeEditorThemeColor.DiffInsertedText => DiffInsertedText,
        CodeEditorThemeColor.DiffRemovedText => DiffRemovedText,
        _ => Foreground,
    };

    public static Color FromRgba(RgbaColor c) => Color.FromRgba(c.R, c.G, c.B, c.A);

    public static Color WithAlpha(Color c, float alpha) => new(c.R, c.G, c.B, Math.Clamp(alpha, 0f, 1f));

    public static CodeEditorPalette FromTokens(ArcDesignTokens tokens)
    {
        var dark = tokens.IsDark;
        return new CodeEditorPalette
        {
            IsDark = dark,
            Background = tokens.Surface,
            Foreground = tokens.Foreground,
            GutterBackground = tokens.Surface,
            GutterBorder = WithAlpha(tokens.Border, 0.7f),
            LineNumber = tokens.TextMuted,
            ActiveLineNumber = tokens.Foreground,
            CurrentLineBackground = WithAlpha(tokens.Foreground, dark ? 0.055f : 0.04f),
            SelectionBackground = WithAlpha(tokens.Accent, dark ? 0.34f : 0.24f),
            InactiveSelectionBackground = WithAlpha(tokens.Accent, dark ? 0.18f : 0.12f),
            CursorColor = tokens.Accent,
            IndentGuide = WithAlpha(tokens.Border, dark ? 0.55f : 0.65f),
            ActiveIndentGuide = WithAlpha(tokens.Foreground, dark ? 0.40f : 0.35f),
            ScrollbarThumb = WithAlpha(tokens.Foreground, dark ? 0.22f : 0.20f),
            ScrollbarThumbHover = WithAlpha(tokens.Foreground, dark ? 0.38f : 0.34f),
            MinimapSlider = WithAlpha(tokens.Foreground, dark ? 0.12f : 0.10f),

            Error = tokens.Danger,
            Warning = tokens.Warning,
            Info = tokens.AccentStrong,
            Hint = tokens.TextMuted,
            Muted = tokens.TextMuted,
            FindMatch = dark ? Color.FromRgba(0xEA, 0x7A, 0x1A, 0x80) : Color.FromRgba(0xEA, 0x8C, 0x00, 0x66),
            FindMatchHighlight = dark ? Color.FromRgba(0xEA, 0xB3, 0x08, 0x40) : Color.FromRgba(0xFA, 0xCC, 0x15, 0x55),
            FindRangeHighlight = WithAlpha(tokens.Accent, 0.12f),
            WordHighlight = WithAlpha(tokens.Foreground, dark ? 0.13f : 0.10f),
            WordHighlightStrong = WithAlpha(tokens.Accent, dark ? 0.24f : 0.18f),
            SelectionHighlight = WithAlpha(tokens.Accent, dark ? 0.16f : 0.12f),
            BracketMatch = WithAlpha(tokens.Accent, dark ? 0.18f : 0.14f),
            BracketMatchBorder = WithAlpha(tokens.Accent, dark ? 0.55f : 0.45f),
            LinkedEditing = WithAlpha(tokens.Danger, dark ? 0.24f : 0.18f),
            RangeHighlight = WithAlpha(tokens.Accent, dark ? 0.16f : 0.12f),
            InlayHintForeground = tokens.TextSecondary,
            InlayHintBackground = WithAlpha(tokens.SurfaceMuted, 0.9f),
            GutterGlyph = tokens.TextMuted,
            FoldBackground = WithAlpha(tokens.Accent, dark ? 0.10f : 0.08f),
            Link = tokens.AccentStrong,
            SnippetTabstopHighlight = WithAlpha(tokens.Accent, dark ? 0.22f : 0.16f),
            SnippetFinalTabstopHighlightBorder = WithAlpha(tokens.Accent, 0.7f),
            ColorDecoratorBorder = WithAlpha(tokens.Foreground, 0.45f),
            DropTarget = tokens.Accent,
            SelectionAnchor = WithAlpha(tokens.Accent, 0.55f),

            DiffInsertedLine = WithAlpha(tokens.Success, dark ? 0.18f : 0.14f),
            DiffRemovedLine = WithAlpha(tokens.Danger, dark ? 0.18f : 0.14f),
            DiffInsertedText = WithAlpha(tokens.Success, dark ? 0.36f : 0.28f),
            DiffRemovedText = WithAlpha(tokens.Danger, dark ? 0.36f : 0.28f),
            DiffMovedBlock = WithAlpha(tokens.Accent, dark ? 0.32f : 0.24f),
            DiffEmptyLines = WithAlpha(tokens.Foreground, dark ? 0.06f : 0.05f),
        };
    }
}
