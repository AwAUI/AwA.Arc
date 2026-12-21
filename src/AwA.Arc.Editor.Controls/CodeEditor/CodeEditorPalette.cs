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
    public Color ChromeDivider { get; init; }
    public Color LineNumber { get; init; }
    public Color ActiveLineNumber { get; init; }
    public Color CurrentLineBackground { get; init; }
    public Color CurrentLineBorder { get; init; }
    public Color SelectionBackground { get; init; }
    public Color InactiveSelectionBackground { get; init; }
    public Color CursorColor { get; init; }
    public Color IndentGuide { get; init; }
    public Color ActiveIndentGuide { get; init; }
    public Color ScrollbarThumb { get; init; }
    public Color ScrollbarThumbHover { get; init; }
    public Color MinimapSlider { get; init; }
    public Color MinimapSliderHover { get; init; }
    public Color CodeLensForeground { get; init; }

    // Decoration theme colors
    public Color Error { get; init; }
    public Color Warning { get; init; }
    public Color Info { get; init; }
    public Color Hint { get; init; }
    public Color Muted { get; init; }
    public Color FindMatch { get; init; }
    public Color FindMatchBorder { get; init; }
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
        CodeEditorThemeColor.FindMatchBorder => FindMatchBorder,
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

    public static CodeEditorPalette FromTokens(ArcDesignTokens tokens, bool useVsCodeDarkModernPalette = false)
    {
        if (useVsCodeDarkModernPalette)
        {
            return CreateVsCodeDarkModern();
        }

        var dark = tokens.IsDark;
        var divider = WithAlpha(tokens.Border, 0.7f);
        return new CodeEditorPalette
        {
            IsDark = dark,
            Background = tokens.Surface,
            Foreground = tokens.Foreground,
            GutterBackground = tokens.Surface,
            GutterBorder = divider,
            ChromeDivider = divider,
            LineNumber = tokens.TextMuted,
            ActiveLineNumber = tokens.Foreground,
            CurrentLineBackground = WithAlpha(tokens.Foreground, dark ? 0.055f : 0.04f),
            CurrentLineBorder = Color.Transparent,
            SelectionBackground = WithAlpha(tokens.Accent, dark ? 0.34f : 0.24f),
            InactiveSelectionBackground = WithAlpha(tokens.Accent, dark ? 0.18f : 0.12f),
            CursorColor = tokens.Accent,
            IndentGuide = WithAlpha(tokens.Border, dark ? 0.55f : 0.65f),
            ActiveIndentGuide = WithAlpha(tokens.Foreground, dark ? 0.40f : 0.35f),
            ScrollbarThumb = WithAlpha(tokens.Foreground, dark ? 0.22f : 0.20f),
            ScrollbarThumbHover = WithAlpha(tokens.Foreground, dark ? 0.38f : 0.34f),
            MinimapSlider = WithAlpha(tokens.Foreground, dark ? 0.22f : 0.16f),
            MinimapSliderHover = WithAlpha(tokens.Foreground, dark ? 0.38f : 0.30f),
            CodeLensForeground = dark ? Color.FromRgba(0x99, 0x99, 0x99, 0xFF) : Color.FromRgba(0x6E, 0x6E, 0x6E, 0xFF),

            Error = tokens.Danger,
            Warning = tokens.Warning,
            Info = tokens.AccentStrong,
            Hint = tokens.TextMuted,
            Muted = tokens.TextMuted,
            FindMatch = dark ? Color.FromRgba(0xF5, 0x82, 0x16, 0xC4) : Color.FromRgba(0xF5, 0x82, 0x16, 0xB8),
            FindMatchBorder = dark ? Color.FromRgba(0xFF, 0xC8, 0x57, 0xFF) : Color.FromRgba(0xC2, 0x41, 0x0C, 0xFF),
            FindMatchHighlight = dark ? Color.FromRgba(0xEA, 0x5C, 0x00, 0x3D) : Color.FromRgba(0xEA, 0x5C, 0x00, 0x2B),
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

    /// <summary>Authentic VS Code Dark Modern editor surface palette (<c>#1F1F1F</c> seamless canvas).</summary>
    public static CodeEditorPalette CreateVsCodeDarkModern() =>
        new()
        {
            IsDark = true,
            Background = Color.FromRgba(0x1F, 0x1F, 0x1F, 0xFF),
            Foreground = Color.FromRgba(0xCC, 0xCC, 0xCC, 0xFF),
            GutterBackground = Color.FromRgba(0x1F, 0x1F, 0x1F, 0xFF),
            GutterBorder = Color.Transparent,
            ChromeDivider = Color.FromRgba(0x2B, 0x2B, 0x2B, 0xFF),
            LineNumber = Color.FromRgba(0x6E, 0x76, 0x81, 0xFF),
            ActiveLineNumber = Color.FromRgba(0xCC, 0xCC, 0xCC, 0xFF),
            CurrentLineBackground = Color.FromRgba(0x28, 0x28, 0x28, 0x59),
            CurrentLineBorder = Color.FromRgba(0x28, 0x28, 0x28, 0xFF),
            SelectionBackground = Color.FromRgba(0x26, 0x4F, 0x78, 0xB8),
            InactiveSelectionBackground = Color.FromRgba(0x3A, 0x3D, 0x41, 0x99),
            CursorColor = Color.FromRgba(0xAE, 0xAF, 0xAD, 0xFF),
            IndentGuide = Color.FromRgba(0x40, 0x40, 0x40, 0xFF),
            ActiveIndentGuide = Color.FromRgba(0x70, 0x70, 0x70, 0xFF),
            ScrollbarThumb = Color.FromRgba(0x79, 0x79, 0x79, 0x66),
            ScrollbarThumbHover = Color.FromRgba(0x64, 0x64, 0x64, 0xB3),
            MinimapSlider = Color.FromRgba(0x79, 0x79, 0x79, 0x3D),
            MinimapSliderHover = Color.FromRgba(0x79, 0x79, 0x79, 0x66),
            CodeLensForeground = Color.FromRgba(0x99, 0x99, 0x99, 0xFF),

            Error = Color.FromRgba(0xF1, 0x4C, 0x4C, 0xFF),
            Warning = Color.FromRgba(0xCC, 0xA7, 0x00, 0xFF),
            Info = Color.FromRgba(0x37, 0x94, 0xFF, 0xFF),
            Hint = Color.FromRgba(0xEE, 0xEE, 0xEE, 0xB3),
            Muted = Color.FromRgba(0x8B, 0x94, 0x9E, 0xFF),
            FindMatch = Color.FromRgba(0xF5, 0x82, 0x16, 0xCC),
            FindMatchBorder = Color.FromRgba(0xFF, 0xC8, 0x57, 0xFF),
            FindMatchHighlight = Color.FromRgba(0xEA, 0x5C, 0x00, 0x3D),
            FindRangeHighlight = Color.FromRgba(0x3A, 0x3D, 0x41, 0x66),
            WordHighlight = Color.FromRgba(0x57, 0x57, 0x57, 0xB8),
            WordHighlightStrong = Color.FromRgba(0x00, 0x49, 0x72, 0xB8),
            SelectionHighlight = Color.FromRgba(0xAD, 0xD6, 0xFF, 0x26),
            BracketMatch = Color.FromRgba(0x00, 0x64, 0x00, 0x1A),
            BracketMatchBorder = Color.FromRgba(0x88, 0x88, 0x88, 0xFF),
            LinkedEditing = Color.FromRgba(0xFF, 0x00, 0x00, 0x4D),
            RangeHighlight = Color.FromRgba(0xFF, 0xFF, 0xFF, 0x0B),
            InlayHintForeground = Color.FromRgba(0x96, 0x96, 0x96, 0xFF),
            InlayHintBackground = Color.FromRgba(0x2D, 0x2D, 0x2D, 0xCC),
            GutterGlyph = Color.FromRgba(0xC5, 0xC5, 0xC5, 0xFF),
            FoldBackground = Color.FromRgba(0x26, 0x4F, 0x78, 0x4D),
            Link = Color.FromRgba(0x37, 0x94, 0xFF, 0xFF),
            SnippetTabstopHighlight = Color.FromRgba(0x7C, 0x7C, 0x7C, 0x4D),
            SnippetFinalTabstopHighlightBorder = Color.FromRgba(0x52, 0x52, 0x52, 0xAA),
            ColorDecoratorBorder = Color.FromRgba(0xCC, 0xCC, 0xCC, 0x73),
            DropTarget = Color.FromRgba(0x00, 0x78, 0xD4, 0xFF),
            SelectionAnchor = Color.FromRgba(0x37, 0x94, 0xFF, 0x8C),

            DiffInsertedLine = Color.FromRgba(0x9C, 0xCC, 0x2C, 0x33),
            DiffRemovedLine = Color.FromRgba(0xFF, 0x00, 0x00, 0x33),
            DiffInsertedText = Color.FromRgba(0x9C, 0xCC, 0x2C, 0x55),
            DiffRemovedText = Color.FromRgba(0xFF, 0x00, 0x00, 0x55),
            DiffMovedBlock = Color.FromRgba(0x37, 0x94, 0xFF, 0x44),
            DiffEmptyLines = Color.FromRgba(0xFF, 0xFF, 0xFF, 0x0D),
        };
}
