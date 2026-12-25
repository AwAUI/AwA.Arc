using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using EditorPosition = AwA.Arc.Editor.TextPosition;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class TextMateAndCustomLanguageTests
{
    private const string SasGrammarJson = """
    {
      "name": "SAS",
      "scopeName": "source.sas",
      "patterns": [
        { "include": "#strings-or-comments" },
        {
          "begin": "(?i)proc(\\s|/\\*.*?\\*/)*(sql|fedsql)\\b[^;]*;",
          "end": "(?i)(quit(\\s|/\\*.*?\\*/)*;|(?=(data|proc|%macro)\\b[^;]*;))",
          "name": "sas.proc.sql",
          "patterns": [
            {
              "begin": "\\G",
              "end": "(?i)(?=quit(\\s|/\\*.*?\\*/)*;|(data|proc|%macro)\\b[^;]*;)",
              "patterns": [
                { "include": "source.sassql" }
              ]
            }
          ]
        },
        {
          "begin": "(?i)data\\b.*?;",
          "end": "(?i)(?=(run|quit)(\\s|/\\*.*?\\*/)*;|(data|proc|%macro)\\b[^;]*;)",
          "name": "sas.data",
          "patterns": [
            { "include": "#strings-or-comments" }
          ]
        }
      ],
      "repository": {
        "strings-or-comments": {
          "patterns": [
            { "include": "#comment-block" },
            { "include": "#string" }
          ]
        },
        "comment-block": {
          "patterns": [
            { "name": "sas.commentblock", "begin": "(/\\*)", "end": "\\*/" }
          ]
        },
        "string": {
          "patterns": [
            { "name": "sas.string.quoted.double", "begin": "\"", "end": "\"|(?=\\n)" },
            { "name": "sas.string.quoted.single", "begin": "'", "end": "'|(?=\\n)" }
          ]
        }
      }
    }
    """;

    private const string SasSqlGrammarJson = """
    {
      "name": "SASSQL",
      "scopeName": "source.sassql",
      "patterns": [
        {
          "captures": {
            "1": { "name": "keyword.other.create.sql" },
            "2": { "name": "keyword.other.sql" },
            "4": { "name": "entity.name.function.sql" }
          },
          "match": "(?i:^\\s*(create)\\s+(table)\\s+)(['\"`]?)(\\w+)\\3",
          "name": "meta.create.sql"
        },
        {
          "match": "(?i:\\b(select(\\s+distinct)?|from|where|as|case|when|else|end)\\b)",
          "name": "keyword.other.DML.sql"
        },
        {
          "match": "\\b\\d+\\b",
          "name": "constant.numeric.sql"
        },
        {
          "name": "string.quoted.double.sql",
          "begin": "\"",
          "end": "\""
        }
      ]
    }
    """;

    private const string SamplePlistGrammar = """
    <?xml version="1.0" encoding="UTF-8"?>
    <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
    <plist version="1.0">
    <dict>
      <key>name</key>
      <string>DemoPlistLang</string>
      <key>scopeName</key>
      <string>source.demoplist</string>
      <key>patterns</key>
      <array>
        <dict>
          <key>match</key>
          <string>\b(let|return)\b</string>
          <key>name</key>
          <string>keyword.control.demoplist</string>
        </dict>
        <dict>
          <key>match</key>
          <string>\b[[:digit:]]+\b</string>
          <key>name</key>
          <string>constant.numeric.demoplist</string>
        </dict>
      </array>
    </dict>
    </plist>
    """;

    private sealed class DemoSasSemanticTokensProvider : ICodeEditorSemanticTokensProvider
    {
        public CodeEditorSemanticTokensLegend Legend { get; } = new(
            TokenTypes: ["keyword", "function", "variable"],
            TokenModifiers: []);

        public ValueTask<CodeEditorSemanticTokens?> ProvideDocumentSemanticTokensAsync(
            EditorDocument document,
            CancellationToken cancellationToken)
        {
            // Line 0: "proc fontreg msglevel=none;"
            // token 0: "proc" (line 0, col 0, len 4, keyword=0)
            // token 1: "fontreg" (deltaLine 0, deltaCol 5, len 7, function=1)
            return ValueTask.FromResult<CodeEditorSemanticTokens?>(
                new CodeEditorSemanticTokens([0, 0, 4, 0, 0, 0, 5, 7, 1, 0]));
        }
    }

    [Fact]
    public void TextMateGrammar_SasWithInjectedSasSql_HighlightsCommentsStringsAndEmbeddedSql()
    {
        const string sasCode =
            "proc fontreg msglevel=none;\n" +
            "fontpath 'C:\\Windows\\Fonts';\n" +
            "/* Response records */\n" +
            "data resp;\n" +
            "  where paramcd=\"OVRLRESP\";\n" +
            "run;\n" +
            "proc sql;\n" +
            "  create table swim0 as\n" +
            "    select distinct b.subjid\n" +
            "    where status = \"ONGOING\" and cnt = 7;\n" +
            "quit;\n";

        using var langReg = CodeEditorLanguages.RegisterLanguage(new CodeEditorLanguageRegistration(
            Id: "sas",
            Aliases: ["SAS"],
            Extensions: [".sas"],
            LanguageConfigurationJson: """{"comments":{"blockComment":["/*","*/"]},"brackets":[["(",")"]]}"""));
        using var sqlReg = CodeEditorLanguages.RegisterTextMateGrammar(new CodeEditorTextMateGrammarRegistration(
            ScopeName: "source.sassql",
            GrammarContent: SasSqlGrammarJson,
            InjectTo: ["source.sas"]));
        using var sasReg = CodeEditorLanguages.RegisterTextMateGrammar(new CodeEditorTextMateGrammarRegistration(
            ScopeName: "source.sas",
            LanguageId: "sas",
            GrammarContent: SasGrammarJson));

        using var doc = new EditorDocument(new Uri("file:///workspace/F1.sas"), sasCode, "sas");
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });
        host.Frame();

        Assert.NotNull(editor);
        Assert.Equal("sas", doc.LanguageId);

        // Line 2: single-quoted string 'C:\Windows\Fonts' must be highlighted (non-default color)
        var line2Spans = editor!.GetLineTokenSpans(2);
        var singleQuoteIdx = "fontpath 'C:\\Windows\\Fonts';".IndexOf('\'', StringComparison.Ordinal);
        Assert.Contains(line2Spans, s => s.StartOffset <= singleQuoteIdx && s.EndOffset > singleQuoteIdx && !s.IsDefaultForeground);

        // Line 3: block comment /* Response records */ must be highlighted in green comment color
        var line3Spans = editor.GetLineTokenSpans(3);
        Assert.Contains(line3Spans, static s => !s.IsDefaultForeground);

        // Line 5: double-quoted string "OVRLRESP" inside data block must be highlighted
        var line5Spans = editor.GetLineTokenSpans(5);
        var doubleQuoteIdx = "  where paramcd=\"OVRLRESP\";".IndexOf('"', StringComparison.Ordinal);
        Assert.Contains(line5Spans, s => s.StartOffset <= doubleQuoteIdx && s.EndOffset > doubleQuoteIdx && !s.IsDefaultForeground);

        // Line 8: inside `proc sql;` -> `\G` + `include: "source.sassql"` highlights `create`, `table`, `swim0`
        var line8Text = "  create table swim0 as";
        var line8Spans = editor.GetLineTokenSpans(8);
        var createIdx = line8Text.IndexOf("create", StringComparison.Ordinal);
        var swim0Idx = line8Text.IndexOf("swim0", StringComparison.Ordinal);
        Assert.Contains(line8Spans, s => s.StartOffset <= createIdx && s.EndOffset > createIdx && !s.IsDefaultForeground);
        Assert.Contains(line8Spans, s => s.StartOffset <= swim0Idx && s.EndOffset > swim0Idx && !s.IsDefaultForeground);

        // Line 9: `select distinct` highlighted as SQL keyword
        var line9Text = "    select distinct b.subjid";
        var line9Spans = editor.GetLineTokenSpans(9);
        var selectIdx = line9Text.IndexOf("select", StringComparison.Ordinal);
        Assert.Contains(line9Spans, s => s.StartOffset <= selectIdx && s.EndOffset > selectIdx && !s.IsDefaultForeground);

        // Line 10: numeric literal `7` and string `"ONGOING"` highlighted
        var line10Text = "    where status = \"ONGOING\" and cnt = 7;";
        var line10Spans = editor.GetLineTokenSpans(10);
        var numIdx = line10Text.IndexOf('7');
        Assert.Contains(line10Spans, s => s.StartOffset <= numIdx && s.EndOffset > numIdx && !s.IsDefaultForeground);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TextMateGrammar_PlistFormatAndLateRegistration_ReTokenizesOpenDocument()
    {
        using var doc = new EditorDocument(new Uri("file:///workspace/demo.dpl"), "let x = 42;\nreturn x;\n", "demoplist");
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });
        host.Frame();

        // Initially no grammar is registered -> default foreground only.
        var beforeSpans = editor!.GetLineTokenSpans(1);
        Assert.All(beforeSpans, static s => Assert.True(s.IsDefaultForeground));

        // Register Plist grammar AFTER document is already open -> triggers live re-tokenization.
        using var reg = CodeEditorLanguages.RegisterTextMateGrammar(new CodeEditorTextMateGrammarRegistration(
            ScopeName: "source.demoplist",
            LanguageId: "demoplist",
            GrammarContent: SamplePlistGrammar));
        host.Frame();

        var afterLine1 = editor.GetLineTokenSpans(1);
        var afterLine2 = editor.GetLineTokenSpans(2);
        Assert.Contains(afterLine1, static s => s.StartOffset == 0 && s.EndOffset >= 3 && !s.IsDefaultForeground);
        Assert.Contains(afterLine1, static s => s.StartOffset <= 8 && s.EndOffset > 8 && !s.IsDefaultForeground);
        Assert.Contains(afterLine2, static s => s.StartOffset == 0 && s.EndOffset >= 6 && !s.IsDefaultForeground);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task RegisterSemanticTokensProvider_OnCustomLanguageDocument_AppliesThemedColors()
    {
        using var doc = new EditorDocument(new Uri("file:///workspace/sem.sas"), "proc fontreg msglevel=none;\n", "sas");
        using var semReg = doc.RegisterSemanticTokensProvider(new DemoSasSemanticTokensProvider());

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });
        host.AdvanceClock(250);
        await Task.Delay(50);
        host.Frame();

        Assert.NotNull(editor);
        Assert.True(editor!.HasSemanticTokens);
        var spans = editor.GetLineTokenSpans(1);
        Assert.Contains(spans, static s => s.StartOffset == 0 && s.EndOffset == 4 && !s.IsDefaultForeground);
        Assert.Contains(spans, static s => s.StartOffset == 5 && s.EndOffset == 12 && !s.IsDefaultForeground);
        Assert.Empty(host.Diagnostics);
    }
}
