using AwA.Arc.Editor.Languages.BuiltIn;

namespace AwA.Arc.Tests;

public sealed class MonarchHighlightingTests
{
    [Fact]
    public void Monarch_ships_89_built_in_languages_and_highlighting_resolves_aliases()
    {
        Assert.Equal(21, BuiltInLanguages.Core.Count);
        MonarchExtraLanguages.Register();
        Assert.True(BuiltInLanguages.All.Count >= 89);

        ArcHighlighting.Enable();
        Assert.True(ArcHighlighting.IsEnabled);

        var h = CodeBlockHighlighter.Provider!;
        Assert.True(h.SupportsLanguage("cs"));
        Assert.True(h.SupportsLanguage("csharp"));
        Assert.True(h.SupportsLanguage("ts"));
        Assert.True(h.SupportsLanguage("tsx"));
        Assert.True(h.SupportsLanguage("json"));
        Assert.True(h.SupportsLanguage("xml"));
        Assert.True(h.SupportsLanguage("py"));
        Assert.True(h.SupportsLanguage("yaml"));
        Assert.True(h.SupportsLanguage("rust"));
        Assert.True(h.SupportsLanguage("go"));
        Assert.True(h.SupportsLanguage("sh"));
        Assert.True(h.SupportsLanguage("diff"));
        Assert.True(h.SupportsLanguage("toml"));
        Assert.True(h.SupportsLanguage("latex"));
        Assert.False(h.SupportsLanguage("plaintext"));
        Assert.False(h.SupportsLanguage("unknown-xyz-lang"));
    }

    [Fact]
    public void CSharp_and_JSON_and_Diff_classify_expected_roles_and_reuse_unchanged_lines()
    {
        ArcHighlighting.Enable();
        using var cs = CodeBlockHighlighter.CreateSession("csharp")!;
        const string line0 = "// greeting";
        const string line1 = "public static int Add(int a, int b) => a + b;";
        var first = cs.Update(line0 + "\n" + line1);

        Assert.Equal(2, first.Count);
        Assert.Contains(first[0], s => s.Kind == CodeBlockSyntaxKind.Comment);
        Assert.Contains(first[1], s => s.Kind == CodeBlockSyntaxKind.Keyword);
        Assert.Contains(first[1], s => s.Kind == CodeBlockSyntaxKind.Function);
        Assert.Contains(first[1], s => s.Kind == CodeBlockSyntaxKind.Punctuation);

        // Incremental append: line 0 keeps its exact ImmutableArray without re-tokenizing
        var second = cs.Update(line0 + "\n" + line1 + "\nvar s = \"hi\";");
        Assert.Equal(3, second.Count);
        Assert.Equal(first[0], second[0]);
        Assert.Contains(second[2], s => s.Kind == CodeBlockSyntaxKind.String);

        using var json = CodeBlockHighlighter.CreateSession("json")!;
        var jsonLines = json.Update("{\"port\": 5288, \"ok\": true}");
        Assert.Contains(jsonLines[0], s => s.Kind == CodeBlockSyntaxKind.Property);
        Assert.Contains(jsonLines[0], s => s.Kind == CodeBlockSyntaxKind.Number);
        Assert.Contains(jsonLines[0], s => s.Kind == CodeBlockSyntaxKind.Keyword);

        using var diff = CodeBlockHighlighter.CreateSession("diff")!;
        var diffLines = diff.Update("@@ -1,2 +1,2 @@\n-old\n+new\n context");
        Assert.Contains(diffLines[0], s => s.Kind == CodeBlockSyntaxKind.Punctuation);
        Assert.Contains(diffLines[1], s => s.Kind == CodeBlockSyntaxKind.Deleted);
        Assert.Contains(diffLines[2], s => s.Kind == CodeBlockSyntaxKind.Inserted);
        Assert.Empty(diffLines[3]);
    }
}
