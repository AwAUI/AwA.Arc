using AwAUI;
using AwAUI.Graphics;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Services;
using AwA.Arc.Editor.Standalone;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class DarkModernSyntaxHighlightTests
{
    private static readonly Color PurpleControl = Color.FromRgba(0xC5, 0x86, 0xC0, 0xFF);
    private static readonly Color BlueKeyword = Color.FromRgba(0x56, 0x9C, 0xD6, 0xFF);
    private static readonly Color BlueListMarker = Color.FromRgba(0x67, 0x96, 0xE6, 0xFF);
    private static readonly Color TealType = Color.FromRgba(0x4E, 0xC9, 0xB0, 0xFF);
    private static readonly Color StructGreen = Color.FromRgba(0x86, 0xC6, 0x91, 0xFF);
    private static readonly Color InterfaceGreen = Color.FromRgba(0xB8, 0xD7, 0xA3, 0xFF);
    private static readonly Color YellowFunction = Color.FromRgba(0xDC, 0xDC, 0xAA, 0xFF);
    private static readonly Color LightBlueVariable = Color.FromRgba(0x9C, 0xDC, 0xFE, 0xFF);
    private static readonly Color CyanReadonly = Color.FromRgba(0x4F, 0xC1, 0xFF, 0xFF);
    private static readonly Color OrangeString = Color.FromRgba(0xCE, 0x91, 0x78, 0xFF);
    private static readonly Color GreenNumber = Color.FromRgba(0xB5, 0xCE, 0xA8, 0xFF);
    private static readonly Color GreenComment = Color.FromRgba(0x6A, 0x99, 0x55, 0xFF);
    private static readonly Color GrayDocTag = Color.FromRgba(0x80, 0x80, 0x80, 0xFF);
    private static readonly Color DarkModernBg = Color.FromRgba(0x1F, 0x1F, 0x1F, 0xFF);

    [Fact]
    public void CSharp_DarkModern_HighlightsControlFlowKeywordsTypesFunctionsXmlDocAndColoredBrackets()
    {
        const string sample = """
            namespace AwA.Arc.Gallery;

            /// <summary>Determines whether media backend is required.</summary>
            public static class GalleryModules
            {
                private static Func<Task<bool>>? s_mediaBackend;

                public static async Task<bool> NeedsMediaBackend(GalleryEntry entry, int retries = 3)
                {
                    if (entry is null)
                    {
                        return false;
                    }
                    var msg = $"entry:{entry.Name}";
                    return await s_mediaBackend!() && GalleryCatalog.All.Contains(entry);
                }
            }
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 520f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = sample,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);

        // Colored bracket pairs palette populated (>= 3 distinct levels: gold, purple, blue)
        Assert.True(editor!.Surface.BracketColorCount >= 3,
            $"Expected >= 3 bracket pair highlight colors, got {editor.Surface.BracketColorCount}");

        // Line 1: namespace AwA.Arc.Gallery;
        AssertTokenColor(editor, 1, "namespace", BlueKeyword);
        AssertTokenColor(editor, 1, "Gallery", TealType);

        // Line 3: /// <summary>Determines whether media backend is required.</summary>
        AssertTokenColor(editor, 3, "///", GreenComment);
        AssertTokenColor(editor, 3, "<summary>", GrayDocTag);
        AssertTokenColor(editor, 3, "Determines", GreenComment);
        AssertTokenColor(editor, 3, "</summary>", GrayDocTag);

        // Line 4: public static class GalleryModules
        AssertTokenColor(editor, 4, "public", BlueKeyword);
        AssertTokenColor(editor, 4, "static", BlueKeyword);
        AssertTokenColor(editor, 4, "class", BlueKeyword);
        AssertTokenColor(editor, 4, "GalleryModules", TealType);

        // Line 6: private static Func<Task<bool>>? s_mediaBackend;
        AssertTokenColor(editor, 6, "private", BlueKeyword);
        AssertTokenColor(editor, 6, "Func", TealType);
        AssertTokenColor(editor, 6, "Task", TealType);
        AssertTokenColor(editor, 6, "bool", BlueKeyword);
        AssertTokenColor(editor, 6, "s_mediaBackend", LightBlueVariable);

        // Line 8: public static async Task<bool> NeedsMediaBackend(GalleryEntry entry, int retries = 3)
        AssertTokenColor(editor, 8, "async", BlueKeyword);
        AssertTokenColor(editor, 8, "Task", TealType);
        AssertTokenColor(editor, 8, "bool", BlueKeyword);
        AssertTokenColor(editor, 8, "NeedsMediaBackend", YellowFunction);
        AssertTokenColor(editor, 8, "GalleryEntry", TealType);
        AssertTokenColor(editor, 8, "entry", LightBlueVariable);
        AssertTokenColor(editor, 8, "3", GreenNumber);

        // Line 10 & 12: if / return control flow purple
        AssertTokenColor(editor, 10, "if", PurpleControl);
        AssertTokenColor(editor, 10, "null", BlueKeyword);
        AssertTokenColor(editor, 12, "return", PurpleControl);
        AssertTokenColor(editor, 12, "false", BlueKeyword);

        // Line 14: interpolated string
        AssertTokenColor(editor, 14, "var", BlueKeyword);
        AssertTokenColor(editor, 14, "entry:", OrangeString);

        // Line 15: return await s_mediaBackend!() && GalleryCatalog.All.Contains(entry);
        AssertTokenColor(editor, 15, "return", PurpleControl);
        AssertTokenColor(editor, 15, "await", PurpleControl);
        AssertTokenColor(editor, 15, "GalleryCatalog", TealType);
        AssertTokenColor(editor, 15, "All", LightBlueVariable);
        AssertTokenColor(editor, 15, "Contains", YellowFunction);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Markdown_DarkModern_HighlightsBoldBlueHeadingsListMarkersAndUnbrokenOrangeInlineCode()
    {
        const string sample = """
            # ArcGallery agent guide

            - `gallery/TKCode.Arc.Gallery` hosts `Components/<Category>/Page.cs`
            - Use **Dark Modern** with *italic* and [docs](https://awaui.com)
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = sample,
            LanguageId = "markdown",
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);

        // Heading: bold #569CD6
        var headingSpan = FindTokenSpan(editor!, 1, "# ArcGallery agent guide");
        AssertColorEqual(BlueKeyword, headingSpan.Foreground);
        Assert.True(headingSpan.Bold, "Expected Markdown heading to be bold");

        // List marker: #6796E6
        AssertTokenColor(editor, 3, "-", BlueListMarker);

        // Inline code: entire backtick span (including slashes and <Category>) is unbroken #CE9178
        AssertEntireSubstringColor(editor, 3, "`gallery/TKCode.Arc.Gallery`", OrangeString);
        AssertEntireSubstringColor(editor, 3, "`Components/<Category>/Page.cs`", OrangeString);

        // Bold, italic & link
        var strongSpan = FindTokenSpan(editor, 4, "**Dark Modern**");
        AssertColorEqual(BlueKeyword, strongSpan.Foreground);
        Assert.True(strongSpan.Bold, "Expected Markdown bold span to be bold");

        var emSpan = FindTokenSpan(editor, 4, "*italic*");
        Assert.True(emSpan.Italic, "Expected Markdown emphasis span to be italic");

        AssertTokenColor(editor, 4, "[docs]", OrangeString);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TypeScript_And_Python_DarkModern_HighlightControlFlowFunctionsTypesStringsAndDecorators()
    {
        const string tsSample = """
            import { format } from "./fmt";

            export async function compute(count: number, label: string): Promise<CalculationResult> {
                if (count <= 0) {
                    return await format("empty");
                }
                return new CalculationResult(count, label);
            }
            """;

        CodeEditor? tsEditor = null;
        using (var host = new ArcTestHost(width: 960f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor
            {
                Text = tsSample,
                LanguageId = "typescript",
                UseVsCodeDarkModernPalette = true,
                OnReady = e => tsEditor = e,
            });

            Assert.NotNull(tsEditor);
            AssertTokenColor(tsEditor!, 1, "import", PurpleControl);
            AssertTokenColor(tsEditor, 1, "from", PurpleControl);
            AssertTokenColor(tsEditor, 1, "\"./fmt\"", OrangeString);

            AssertTokenColor(tsEditor, 3, "export", PurpleControl);
            AssertTokenColor(tsEditor, 3, "async", BlueKeyword);
            AssertTokenColor(tsEditor, 3, "function", BlueKeyword);
            AssertTokenColor(tsEditor, 3, "compute", YellowFunction);
            AssertTokenColor(tsEditor, 3, "number", TealType);
            AssertTokenColor(tsEditor, 3, "string", TealType);
            AssertTokenColor(tsEditor, 3, "Promise", TealType);
            AssertTokenColor(tsEditor, 3, "CalculationResult", TealType);

            AssertTokenColor(tsEditor, 4, "if", PurpleControl);
            AssertTokenColor(tsEditor, 5, "return", PurpleControl);
            AssertTokenColor(tsEditor, 5, "await", PurpleControl);
            AssertTokenColor(tsEditor, 5, "format", YellowFunction);
            AssertTokenColor(tsEditor, 5, "\"empty\"", OrangeString);
            Assert.Empty(host.Diagnostics);
        }

        const string pySample = """
            from dataclasses import dataclass

            @dataclass
            class CalculationResult:
                total: int
                label: str

            def compute(items: list[int]) -> CalculationResult:
                if not items:
                    return CalculationResult(0, "empty")
                return CalculationResult(sum(items), "ok")
            """;

        CodeEditor? pyEditor = null;
        using (var host = new ArcTestHost(width: 960f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor
            {
                Text = pySample,
                LanguageId = "python",
                UseVsCodeDarkModernPalette = true,
                OnReady = e => pyEditor = e,
            });

            Assert.NotNull(pyEditor);
            AssertTokenColor(pyEditor!, 1, "from", PurpleControl);
            AssertTokenColor(pyEditor, 1, "import", PurpleControl);
            AssertTokenColor(pyEditor, 3, "@dataclass", YellowFunction);
            AssertTokenColor(pyEditor, 4, "class", BlueKeyword);
            AssertTokenColor(pyEditor, 4, "CalculationResult", TealType);
            AssertTokenColor(pyEditor, 5, "int", TealType);
            AssertTokenColor(pyEditor, 6, "str", TealType);
            AssertTokenColor(pyEditor, 8, "def", BlueKeyword);
            AssertTokenColor(pyEditor, 8, "compute", YellowFunction);
            AssertTokenColor(pyEditor, 8, "list", TealType);
            AssertTokenColor(pyEditor, 9, "if", PurpleControl);
            AssertTokenColor(pyEditor, 9, "not", BlueKeyword);
            AssertTokenColor(pyEditor, 10, "return", PurpleControl);
            AssertTokenColor(pyEditor, 10, "CalculationResult", TealType);
            AssertTokenColor(pyEditor, 10, "\"empty\"", OrangeString);
            AssertTokenColor(pyEditor, 11, "sum", YellowFunction);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void SemanticTokens_StandaloneTheme_AndLiveCodeEditorOverlay_ResolveDarkModernColors()
    {
        // 1. Direct StandaloneSemanticTokensTheme resolution against Themes.VsDark
        var themeService = new StandaloneThemeService();
        themeService.SetTheme(StandaloneTheme.VsDarkThemeName);
        var colorMap = themeService.GetColorMap();
        var semTheme = new StandaloneSemanticTokensTheme(themeService.GetColorTheme(), semanticHighlighting: true);

        void AssertSemanticColor(string type, string[] modifiers, Color expected)
        {
            var style = semTheme.GetTokenStyleMetadata(type, modifiers, "csharp");
            Assert.NotNull(style);
            Assert.NotNull(style!.Foreground);
            var actual = CodeEditorPalette.FromRgba(colorMap[style.Foreground!.Value]);
            AssertColorEqual(expected, actual, $"semantic token '{type}' [{string.Join(',', modifiers)}]");
        }

        AssertSemanticColor("class", [], TealType);
        AssertSemanticColor("struct", [], StructGreen);
        AssertSemanticColor("interface", [], InterfaceGreen);
        AssertSemanticColor("enum", [], InterfaceGreen);
        AssertSemanticColor("namespace", [], TealType);
        AssertSemanticColor("typeParameter", [], TealType);
        AssertSemanticColor("method", [], YellowFunction);
        AssertSemanticColor("function", [], YellowFunction);
        AssertSemanticColor("property", [], LightBlueVariable);
        AssertSemanticColor("field", [], LightBlueVariable);
        AssertSemanticColor("parameter", [], LightBlueVariable);
        AssertSemanticColor("variable", [], LightBlueVariable);
        AssertSemanticColor("variable", ["readonly"], CyanReadonly);
        AssertSemanticColor("enumMember", [], CyanReadonly);
        AssertSemanticColor("controlKeyword", [], PurpleControl);

        // 2. End-to-end live CodeEditor overlay via DocumentSemanticTokensFeature
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = "alpha beta gamma",
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        using var reg = editor!.LanguageFeatures.DocumentSemanticTokensProvider.Register(
            "csharp",
            new StaticSemanticTokensProvider());

        host.AdvanceClock(400);
        host.Frame();

        Assert.True(editor.HasSemanticTokens, "Expected DocumentSemanticTokensFeature to populate semantic tokens on the model");
        AssertTokenColor(editor, 1, "alpha", InterfaceGreen); // interface
        AssertTokenColor(editor, 1, "beta", CyanReadonly);    // variable.readonly
        AssertTokenColor(editor, 1, "gamma", YellowFunction); // method
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void UseVsCodeDarkModernPalette_AndBorderless_ConfigureSurfaceColorsAndRemoveOuterFrame()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 820f, height: 320f);
        // Intentionally start in Light default theme to prove UseVsCodeDarkModernPalette forces Dark Modern surface + tokens
        host.Mount(new CodeEditor
        {
            Text = "return Compute();",
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            Borderless = true,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var palette = editor!.Surface.Palette;
        Assert.True(palette.IsDark);
        AssertColorEqual(DarkModernBg, palette.Background);
        AssertColorEqual(DarkModernBg, palette.GutterBackground);
        Assert.Equal(0f, palette.GutterBorder.A);
        AssertColorEqual(Color.FromRgba(0x6E, 0x76, 0x81, 0xFF), palette.LineNumber);
        AssertColorEqual(Color.FromRgba(0xCC, 0xCC, 0xCC, 0xFF), palette.ActiveLineNumber);
        AssertColorEqual(Color.FromRgba(0x26, 0x4F, 0x78, 0xFF), palette.SelectionBackground);
        AssertColorEqual(Color.FromRgba(0x3A, 0x3D, 0x41, 0xFF), palette.InactiveSelectionBackground);
        AssertColorEqual(Color.FromRgba(0x40, 0x40, 0x40, 0xFF), palette.IndentGuide);
        AssertColorEqual(Color.FromRgba(0x70, 0x70, 0x70, 0xFF), palette.ActiveIndentGuide);

        // Dark token theme active even when host ArcThemeManager is Light
        AssertTokenColor(editor, 1, "return", PurpleControl);
        AssertTokenColor(editor, 1, "Compute", YellowFunction);

        // Borderless removes outer panel border, rounded corners, and bg-surface frame
        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var classes = editorEl!.GetAttribute("class") ?? string.Empty;
        Assert.DoesNotContain("rounded-panel", classes, StringComparison.Ordinal);
        Assert.DoesNotContain("border-border", classes, StringComparison.Ordinal);
        Assert.DoesNotContain("bg-surface", classes, StringComparison.Ordinal);

        // Rendered editor background pixels match #1F1F1F
        using var bmp = host.RenderBitmap(Color.White);
        var rect = editorEl.GetBoundingClientRect();
        var sampleX = Math.Clamp((int)(rect.X + rect.Width - 30), 0, bmp.Width - 1);
        var sampleY = Math.Clamp((int)(rect.Y + rect.Height - 30), 0, bmp.Height - 1);
        var row = bmp.GetRow(sampleY);
        var idx = sampleX * 4;
        var r = bmp.Format == PixelFormat.Bgra8888 ? row[idx + 2] : row[idx];
        var g = row[idx + 1];
        var b = bmp.Format == PixelFormat.Bgra8888 ? row[idx] : row[idx + 2];
        Assert.InRange(r, 0x1D, 0x21);
        Assert.InRange(g, 0x1D, 0x21);
        Assert.InRange(b, 0x1D, 0x21);
        Assert.Empty(host.Diagnostics);
    }

    private static CodeEditorTokenSpan FindTokenSpan(CodeEditor editor, int lineNumber, string substring)
    {
        var line = editor.Model.GetLineContent(lineNumber);
        var offset = line.IndexOf(substring, StringComparison.Ordinal);
        Assert.True(offset >= 0, $"Substring '{substring}' not found on line {lineNumber}: '{line}'");
        var spans = editor.GetLineTokenSpans(lineNumber, forceTokenization: true);
        foreach (var span in spans)
        {
            if (span.StartOffset <= offset && span.EndOffset > offset)
            {
                return span;
            }
        }
        throw new Xunit.Sdk.XunitException($"No token span covered offset {offset} ('{substring}') on line {lineNumber}: '{line}'");
    }

    private static void AssertTokenColor(CodeEditor editor, int lineNumber, string substring, Color expected)
    {
        var span = FindTokenSpan(editor, lineNumber, substring);
        AssertColorEqual(expected, span.Foreground, $"line {lineNumber} '{substring}'");
    }

    private static void AssertEntireSubstringColor(CodeEditor editor, int lineNumber, string substring, Color expected)
    {
        var line = editor.Model.GetLineContent(lineNumber);
        var start = line.IndexOf(substring, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Substring '{substring}' not found on line {lineNumber}: '{line}'");
        var end = start + substring.Length;
        var spans = editor.GetLineTokenSpans(lineNumber, forceTokenization: true);

        var covered = 0;
        foreach (var span in spans)
        {
            if (span.EndOffset <= start || span.StartOffset >= end) continue;
            AssertColorEqual(expected, span.Foreground, $"line {lineNumber} '{substring}' span [{span.StartOffset}..{span.EndOffset})");
            covered += Math.Min(span.EndOffset, end) - Math.Max(span.StartOffset, start);
        }
        Assert.Equal(substring.Length, covered);
    }

    private static void AssertColorEqual(Color expected, Color actual, string? context = null)
    {
        static string Hex(Color c) =>
            $"#{(int)MathF.Round(c.R * 255f):X2}{(int)MathF.Round(c.G * 255f):X2}{(int)MathF.Round(c.B * 255f):X2}";

        Assert.True(
            Math.Abs(expected.R - actual.R) < 0.01f
            && Math.Abs(expected.G - actual.G) < 0.01f
            && Math.Abs(expected.B - actual.B) < 0.01f,
            $"Color mismatch{(context is null ? "" : " for " + context)}: expected {Hex(expected)}, actual {Hex(actual)}");
    }

    private sealed class StaticSemanticTokensProvider : IDocumentSemanticTokensProvider
    {
        private static readonly SemanticTokensLegend s_legend = new(
            ["interface", "variable", "method"],
            ["readonly"]);

        public event Action? DidChange { add { } remove { } }

        public SemanticTokensLegend GetLegend() => s_legend;

        public Task<SemanticTokensOrEdits?> ProvideDocumentSemanticTokens(TextModel model, string? lastResultId, CancellationToken token)
        {
            // "alpha beta gamma" -> alpha (0, len 5, interface), beta (6, len 4, variable.readonly), gamma (11, len 5, method)
            uint[] data =
            [
                0u, 0u, 5u, 0u, 0u,
                0u, 6u, 4u, 1u, 1u,
                0u, 5u, 5u, 2u, 0u,
            ];
            return Task.FromResult<SemanticTokensOrEdits?>(new SemanticTokens(data));
        }

        public void ReleaseDocumentSemanticTokens(string? resultId) { }
    }
}
