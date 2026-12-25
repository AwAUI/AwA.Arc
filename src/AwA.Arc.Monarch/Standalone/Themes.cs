// Ported from vscode (src/vs/editor/standalone/common/themes.ts, commit b57d5c9e), MIT license.
//
// Differences: the color identifiers (editorBackground, ...) are written as the strings they register
// ('editor.background', ...), since the color registry is not ported; the data is otherwise the same.

namespace AwA.Arc.Editor.Standalone;

/// <summary>The built-in themes: vs, vs-dark, hc-black and hc-light.</summary>
internal static class Themes
{
    /// <summary>The <c>vs</c> theme.</summary>
    public static readonly StandaloneThemeData Vs = new(
        "vs",
        Inherit: false,
        Rules:
        [
            new("") { Foreground = "000000", Background = "fffffe" },
            new("invalid") { Foreground = "cd3131" },
            new("emphasis") { FontStyle = "italic" },
            new("strong") { FontStyle = "bold" },

            new("variable") { Foreground = "001188" },
            new("variable.predefined") { Foreground = "4864AA" },
            new("constant") { Foreground = "dd0000" },
            new("comment") { Foreground = "008000" },
            new("number") { Foreground = "098658" },
            new("number.hex") { Foreground = "3030c0" },
            new("regexp") { Foreground = "800000" },
            new("annotation") { Foreground = "808080" },
            new("type") { Foreground = "008080" },

            new("delimiter") { Foreground = "000000" },
            new("delimiter.html") { Foreground = "383838" },
            new("delimiter.xml") { Foreground = "0000FF" },

            new("tag") { Foreground = "800000" },
            new("tag.id.pug") { Foreground = "4F76AC" },
            new("tag.class.pug") { Foreground = "4F76AC" },
            new("meta.scss") { Foreground = "800000" },
            new("metatag") { Foreground = "e00000" },
            new("metatag.content.html") { Foreground = "FF0000" },
            new("metatag.html") { Foreground = "808080" },
            new("metatag.xml") { Foreground = "808080" },
            new("metatag.php") { FontStyle = "bold" },

            new("key") { Foreground = "863B00" },
            new("string.key.json") { Foreground = "A31515" },
            new("string.value.json") { Foreground = "0451A5" },

            new("attribute.name") { Foreground = "FF0000" },
            new("attribute.value") { Foreground = "0451A5" },
            new("attribute.value.number") { Foreground = "098658" },
            new("attribute.value.unit") { Foreground = "098658" },
            new("attribute.value.html") { Foreground = "0000FF" },
            new("attribute.value.xml") { Foreground = "0000FF" },

            new("string") { Foreground = "A31515" },
            new("string.html") { Foreground = "0000FF" },
            new("string.sql") { Foreground = "FF0000" },
            new("string.yaml") { Foreground = "0451A5" },

            new("keyword") { Foreground = "0000FF" },
            new("keyword.json") { Foreground = "0451A5" },
            new("keyword.flow") { Foreground = "AF00DB" },
            new("keyword.control") { Foreground = "AF00DB" },
            new("keyword.operator") { Foreground = "000000" },
            new("keyword.flow.scss") { Foreground = "0000FF" },

            // Standard TextMate scope mappings (VS Code Light Modern parity)
            new("storage") { Foreground = "0000FF" },
            new("storage.type") { Foreground = "0000FF" },
            new("storage.modifier") { Foreground = "0000FF" },
            new("constant.numeric") { Foreground = "098658" },
            new("constant.language") { Foreground = "0000FF" },
            new("constant.character.escape") { Foreground = "EE0000" },
            new("constant.other") { Foreground = "0070C1" },
            new("entity.name.function") { Foreground = "795E26" },
            new("entity.name.type") { Foreground = "267F99" },
            new("entity.name.class") { Foreground = "267F99" },
            new("entity.name.struct") { Foreground = "267F99" },
            new("entity.name.interface") { Foreground = "267F99" },
            new("entity.name.enum") { Foreground = "267F99" },
            new("entity.name.namespace") { Foreground = "267F99" },
            new("entity.name.tag") { Foreground = "800000" },
            new("entity.other.attribute-name") { Foreground = "E50000" },
            new("support.function") { Foreground = "795E26" },
            new("support.type") { Foreground = "267F99" },
            new("support.class") { Foreground = "267F99" },
            new("support.constant") { Foreground = "0451A5" },
            new("support.variable") { Foreground = "001080" },
            new("punctuation") { Foreground = "000000" },
            new("markup.heading") { Foreground = "800000", FontStyle = "bold" },
            new("markup.bold") { Foreground = "000080", FontStyle = "bold" },
            new("markup.italic") { FontStyle = "italic" },
            new("markup.inline.raw") { Foreground = "800000" },

            new("operator.scss") { Foreground = "666666" },
            new("operator.sql") { Foreground = "778899" },
            new("operator.swift") { Foreground = "666666" },
            new("predefined.sql") { Foreground = "C700C7" },
        ],
        Colors: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["editor.background"] = "#FFFFFE",
            ["editor.foreground"] = "#000000",
            ["editor.inactiveSelectionBackground"] = "#E5EBF1",
            ["editorIndentGuide.background1"] = "#D3D3D3",
            ["editorIndentGuide.activeBackground1"] = "#939393",
            ["editor.selectionHighlightBackground"] = "#ADD6FF4D",
        });

    /// <summary>The <c>vs-dark</c> theme (upgraded to VS Code Dark Modern + Dark+ token, semantic &amp; bracket palette).</summary>
    public static readonly StandaloneThemeData VsDark = new(
        "vs-dark",
        Inherit: false,
        Rules:
        [
            new("") { Foreground = "CCCCCC", Background = "1F1F1F" },
            new("invalid") { Foreground = "F44747" },
            new("emphasis") { FontStyle = "italic" },
            new("strong") { FontStyle = "bold" },
            new("*.deprecated") { FontStyle = "strikethrough" },

            // Variables, parameters, properties, fields & readonly/enum constants
            new("variable") { Foreground = "9CDCFE" },
            new("variable.predefined") { Foreground = "9CDCFE" },
            new("variable.parameter") { Foreground = "9CDCFE" },
            new("variable.readonly") { Foreground = "4FC1FF" },
            new("variable.constant") { Foreground = "4FC1FF" },
            new("parameter") { Foreground = "9CDCFE" },
            new("property") { Foreground = "9CDCFE" },
            new("property.readonly") { Foreground = "4FC1FF" },
            new("field") { Foreground = "9CDCFE" },
            new("field.readonly") { Foreground = "4FC1FF" },
            new("field.constant") { Foreground = "4FC1FF" },
            new("local") { Foreground = "9CDCFE" },
            new("constant") { Foreground = "569CD6" },
            new("constant.language") { Foreground = "569CD6" },
            new("constant.readonly") { Foreground = "4FC1FF" },
            new("enumMember") { Foreground = "4FC1FF" },

            // Comments & XML doc comments
            new("comment") { Foreground = "6A9955" },
            new("comment.doc") { Foreground = "6A9955" },
            new("comment.doc.tag") { Foreground = "808080" },
            new("xmlDocCommentDelimiter") { Foreground = "808080" },
            new("xmlDocCommentName") { Foreground = "808080" },
            new("xmlDocCommentText") { Foreground = "6A9955" },
            new("xmlDocCommentAttributeName") { Foreground = "9CDCFE" },
            new("xmlDocCommentAttributeValue") { Foreground = "CE9178" },

            // Numbers, regexes & decorators/annotations
            new("number") { Foreground = "B5CEA8" },
            new("number.hex") { Foreground = "B5CEA8" },
            new("regexp") { Foreground = "D16969" },
            new("regexp.escape") { Foreground = "D7BA7D" },
            new("regexp.escape.control") { Foreground = "D7BA7D" },
            new("annotation") { Foreground = "DCDCAA" },
            new("decorator") { Foreground = "DCDCAA" },
            new("attribute") { Foreground = "DCDCAA" },

            // Functions & methods
            new("function") { Foreground = "DCDCAA" },
            new("method") { Foreground = "DCDCAA" },
            new("identifier.function") { Foreground = "DCDCAA" },
            new("entity.name.function") { Foreground = "DCDCAA" },
            new("support.function") { Foreground = "DCDCAA" },
            new("member") { Foreground = "DCDCAA" },
            new("macro") { Foreground = "DCDCAA" },

            // Types, classes, structs, interfaces, enums, namespaces & type parameters
            new("type") { Foreground = "4EC9B0" },
            new("type.identifier") { Foreground = "4EC9B0" },
            new("class") { Foreground = "4EC9B0" },
            new("namespace") { Foreground = "4EC9B0" },
            new("struct") { Foreground = "86C691" },
            new("interface") { Foreground = "B8D7A3" },
            new("enum") { Foreground = "B8D7A3" },
            new("typeParameter") { Foreground = "4EC9B0" },
            new("delegate") { Foreground = "4EC9B0" },

            // Delimiters, operators & markup tags
            new("delimiter") { Foreground = "D4D4D4" },
            new("delimiter.html") { Foreground = "808080" },
            new("delimiter.xml") { Foreground = "808080" },
            new("operator") { Foreground = "D4D4D4" },

            new("tag") { Foreground = "569CD6" },
            new("tag.id.pug") { Foreground = "4F76AC" },
            new("tag.class.pug") { Foreground = "4F76AC" },
            new("meta.scss") { Foreground = "A79873" },
            new("meta.tag") { Foreground = "CE9178" },
            new("metatag") { Foreground = "DD6A6F" },
            new("metatag.content.html") { Foreground = "9CDCFE" },
            new("metatag.html") { Foreground = "569CD6" },
            new("metatag.xml") { Foreground = "569CD6" },
            new("metatag.php") { FontStyle = "bold" },

            // JSON / YAML / CSS keys & attributes
            new("key") { Foreground = "9CDCFE" },
            new("string.key.json") { Foreground = "9CDCFE" },
            new("string.value.json") { Foreground = "CE9178" },

            new("attribute.name") { Foreground = "9CDCFE" },
            new("attribute.value") { Foreground = "CE9178" },
            new("attribute.value.number.css") { Foreground = "B5CEA8" },
            new("attribute.value.unit.css") { Foreground = "B5CEA8" },
            new("attribute.value.hex.css") { Foreground = "D4D4D4" },

            // Strings & escapes
            new("string") { Foreground = "CE9178" },
            new("string.escape") { Foreground = "D7BA7D" },
            new("string.escape.invalid") { Foreground = "F44747" },
            new("string.invalid") { Foreground = "F44747" },
            new("stringEscapeCharacter") { Foreground = "D7BA7D" },
            new("escapeSequence") { Foreground = "D7BA7D" },
            new("string.sql") { Foreground = "CE9178" },

            // Declaration / modifier keywords (blue) & control-flow keywords (purple)
            new("keyword") { Foreground = "569CD6" },
            new("keyword.storage") { Foreground = "569CD6" },
            new("keyword.preprocessor") { Foreground = "C586C0" },
            new("preprocessorKeyword") { Foreground = "9B9B9B" },
            new("directive") { Foreground = "C586C0" },
            new("keyword.flow") { Foreground = "C586C0" },
            new("keyword.control") { Foreground = "C586C0" },
            new("controlKeyword") { Foreground = "C586C0" },
            new("keyword.return") { Foreground = "C586C0" },
            new("keyword.await") { Foreground = "C586C0" },
            new("keyword.yield") { Foreground = "C586C0" },
            new("keyword.if") { Foreground = "C586C0" },
            new("keyword.else") { Foreground = "C586C0" },
            new("keyword.elif") { Foreground = "C586C0" },
            new("keyword.switch") { Foreground = "C586C0" },
            new("keyword.case") { Foreground = "C586C0" },
            new("keyword.default") { Foreground = "C586C0" },
            new("keyword.for") { Foreground = "C586C0" },
            new("keyword.foreach") { Foreground = "C586C0" },
            new("keyword.while") { Foreground = "C586C0" },
            new("keyword.do") { Foreground = "C586C0" },
            new("keyword.break") { Foreground = "C586C0" },
            new("keyword.continue") { Foreground = "C586C0" },
            new("keyword.goto") { Foreground = "C586C0" },
            new("keyword.try") { Foreground = "C586C0" },
            new("keyword.catch") { Foreground = "C586C0" },
            new("keyword.finally") { Foreground = "C586C0" },
            new("keyword.throw") { Foreground = "C586C0" },
            new("keyword.raise") { Foreground = "C586C0" },
            new("keyword.except") { Foreground = "C586C0" },
            new("keyword.with") { Foreground = "C586C0" },
            new("keyword.as") { Foreground = "C586C0" },
            new("keyword.from") { Foreground = "C586C0" },
            new("keyword.import") { Foreground = "C586C0" },
            new("keyword.export") { Foreground = "C586C0" },
            new("keyword.when") { Foreground = "C586C0" },
            new("keyword.pass") { Foreground = "C586C0" },
            new("keyword.assert") { Foreground = "C586C0" },
            new("keyword.json") { Foreground = "CE9178" },
            new("keyword.operator") { Foreground = "D4D4D4" },
            new("keyword.flow.scss") { Foreground = "569CD6" },

            // Standard TextMate scope mappings (VS Code Dark Modern parity)
            new("storage") { Foreground = "569CD6" },
            new("storage.type") { Foreground = "569CD6" },
            new("storage.modifier") { Foreground = "569CD6" },
            new("constant.numeric") { Foreground = "B5CEA8" },
            new("constant.character.escape") { Foreground = "D7BA7D" },
            new("constant.other") { Foreground = "4FC1FF" },
            new("entity.name.type") { Foreground = "4EC9B0" },
            new("entity.name.class") { Foreground = "4EC9B0" },
            new("entity.name.struct") { Foreground = "86C691" },
            new("entity.name.interface") { Foreground = "B8D7A3" },
            new("entity.name.enum") { Foreground = "B8D7A3" },
            new("entity.name.namespace") { Foreground = "4EC9B0" },
            new("entity.name.tag") { Foreground = "569CD6" },
            new("entity.other.attribute-name") { Foreground = "9CDCFE" },
            new("support.type") { Foreground = "4EC9B0" },
            new("support.class") { Foreground = "4EC9B0" },
            new("support.constant") { Foreground = "4FC1FF" },
            new("support.variable") { Foreground = "9CDCFE" },
            new("punctuation") { Foreground = "D4D4D4" },
            new("markup.heading") { Foreground = "569CD6", FontStyle = "bold" },
            new("markup.bold") { Foreground = "569CD6", FontStyle = "bold" },
            new("markup.italic") { FontStyle = "italic" },
            new("markup.inline.raw") { Foreground = "CE9178" },

            // Markdown (VS Code Dark Modern parity)
            new("keyword.md") { Foreground = "569CD6", FontStyle = "bold" },
            new("keyword.list.md") { Foreground = "6796E6" },
            new("keyword.table.header.md") { Foreground = "569CD6", FontStyle = "bold" },
            new("variable.md") { Foreground = "CE9178" },
            new("variable.source.md") { Foreground = "CE9178" },
            new("strong.md") { Foreground = "569CD6", FontStyle = "bold" },
            new("emphasis.md") { FontStyle = "italic" },
            new("string.link.md") { Foreground = "CE9178" },
            new("comment.md") { Foreground = "6A9955" },
            new("meta.separator.md") { Foreground = "6796E6" },

            new("operator.scss") { Foreground = "909090" },
            new("operator.sql") { Foreground = "778899" },
            new("operator.swift") { Foreground = "909090" },
            new("predefined.sql") { Foreground = "FF00FF" },
        ],
        Colors: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["editor.background"] = "#1F1F1F",
            ["editor.foreground"] = "#CCCCCC",
            ["editor.selectionBackground"] = "#264F78",
            ["editor.inactiveSelectionBackground"] = "#3A3D41",
            ["editorIndentGuide.background1"] = "#404040",
            ["editorIndentGuide.activeBackground1"] = "#707070",
            ["editor.selectionHighlightBackground"] = "#ADD6FF26",
            [EditorColorRegistry.EditorBracketHighlightingForeground1] = "#FFD700",
            [EditorColorRegistry.EditorBracketHighlightingForeground2] = "#DA70D6",
            [EditorColorRegistry.EditorBracketHighlightingForeground3] = "#179FFF",
            [EditorColorRegistry.EditorBracketHighlightingForeground4] = "#FFD700",
            [EditorColorRegistry.EditorBracketHighlightingForeground5] = "#DA70D6",
            [EditorColorRegistry.EditorBracketHighlightingForeground6] = "#179FFF",
            [EditorColorRegistry.EditorBracketHighlightingUnexpectedBracketForeground] = "#FF1212CC",
        });

    /// <summary>The <c>hc-black</c> theme.</summary>
    public static readonly StandaloneThemeData HcBlack = new(
        "hc-black",
        Inherit: false,
        Rules:
        [
            new("") { Foreground = "FFFFFF", Background = "000000" },
            new("invalid") { Foreground = "f44747" },
            new("emphasis") { FontStyle = "italic" },
            new("strong") { FontStyle = "bold" },

            new("variable") { Foreground = "1AEBFF" },
            new("variable.parameter") { Foreground = "9CDCFE" },
            new("constant") { Foreground = "569CD6" },
            new("comment") { Foreground = "608B4E" },
            new("number") { Foreground = "FFFFFF" },
            new("regexp") { Foreground = "C0C0C0" },
            new("annotation") { Foreground = "569CD6" },
            new("type") { Foreground = "3DC9B0" },

            new("delimiter") { Foreground = "FFFF00" },
            new("delimiter.html") { Foreground = "FFFF00" },

            new("tag") { Foreground = "569CD6" },
            new("tag.id.pug") { Foreground = "4F76AC" },
            new("tag.class.pug") { Foreground = "4F76AC" },
            new("meta") { Foreground = "D4D4D4" },
            new("meta.tag") { Foreground = "CE9178" },
            new("metatag") { Foreground = "569CD6" },
            new("metatag.content.html") { Foreground = "1AEBFF" },
            new("metatag.html") { Foreground = "569CD6" },
            new("metatag.xml") { Foreground = "569CD6" },
            new("metatag.php") { FontStyle = "bold" },

            new("key") { Foreground = "9CDCFE" },
            new("string.key") { Foreground = "9CDCFE" },
            new("string.value") { Foreground = "CE9178" },

            new("attribute.name") { Foreground = "569CD6" },
            new("attribute.value") { Foreground = "3FF23F" },

            new("string") { Foreground = "CE9178" },
            new("string.sql") { Foreground = "FF0000" },

            new("keyword") { Foreground = "569CD6" },
            new("keyword.flow") { Foreground = "C586C0" },

            new("operator.sql") { Foreground = "778899" },
            new("operator.swift") { Foreground = "909090" },
            new("predefined.sql") { Foreground = "FF00FF" },
        ],
        Colors: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["editor.background"] = "#000000",
            ["editor.foreground"] = "#FFFFFF",
            ["editorIndentGuide.background1"] = "#FFFFFF",
            ["editorIndentGuide.activeBackground1"] = "#FFFFFF",
        });

    /// <summary>The <c>hc-light</c> theme.</summary>
    public static readonly StandaloneThemeData HcLight = new(
        "hc-light",
        Inherit: false,
        Rules:
        [
            new("") { Foreground = "292929", Background = "FFFFFF" },
            new("invalid") { Foreground = "B5200D" },
            new("emphasis") { FontStyle = "italic" },
            new("strong") { FontStyle = "bold" },

            new("variable") { Foreground = "264F70" },
            new("variable.predefined") { Foreground = "4864AA" },
            new("constant") { Foreground = "dd0000" },
            new("comment") { Foreground = "008000" },
            new("number") { Foreground = "098658" },
            new("number.hex") { Foreground = "3030c0" },
            new("regexp") { Foreground = "800000" },
            new("annotation") { Foreground = "808080" },
            new("type") { Foreground = "008080" },

            new("delimiter") { Foreground = "000000" },
            new("delimiter.html") { Foreground = "383838" },

            new("tag") { Foreground = "800000" },
            new("tag.id.pug") { Foreground = "4F76AC" },
            new("tag.class.pug") { Foreground = "4F76AC" },
            new("meta.scss") { Foreground = "800000" },
            new("metatag") { Foreground = "e00000" },
            new("metatag.content.html") { Foreground = "B5200D" },
            new("metatag.html") { Foreground = "808080" },
            new("metatag.xml") { Foreground = "808080" },
            new("metatag.php") { FontStyle = "bold" },

            new("key") { Foreground = "863B00" },
            new("string.key.json") { Foreground = "A31515" },
            new("string.value.json") { Foreground = "0451A5" },

            new("attribute.name") { Foreground = "264F78" },
            new("attribute.value") { Foreground = "0451A5" },

            new("string") { Foreground = "A31515" },
            new("string.sql") { Foreground = "B5200D" },

            new("keyword") { Foreground = "0000FF" },
            new("keyword.flow") { Foreground = "AF00DB" },

            new("operator.sql") { Foreground = "778899" },
            new("operator.swift") { Foreground = "666666" },
            new("predefined.sql") { Foreground = "C700C7" },
        ],
        Colors: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["editor.background"] = "#FFFFFF",
            ["editor.foreground"] = "#292929",
            ["editorIndentGuide.background1"] = "#292929",
            ["editorIndentGuide.activeBackground1"] = "#292929",
        });
}
