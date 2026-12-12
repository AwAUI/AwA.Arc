using System.Runtime.CompilerServices;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;

namespace AwA.Arc.Editor.Languages.BuiltIn;

/// <summary>Registers the 68 extended Monarch language grammars bundled in <c>AwA.Arc.Monarch.Languages.Extra</c>.</summary>
public static class MonarchExtraLanguages
{
    private static readonly BuiltInLanguage[] s_extra =
    [
        AbapLanguage.Definition,
        AesLanguage.Definition,
        ApexLanguage.Definition,
        AzcliLanguage.Definition,
        BatLanguage.Definition,
        BicepLanguage.Definition,
        CameligoLanguage.Definition,
        ClojureLanguage.Definition,
        CoffeescriptLanguage.Definition,
        CspLanguage.Definition,
        CypherLanguage.Definition,
        DartLanguage.Definition,
        EclLanguage.Definition,
        ElixirLanguage.Definition,
        Flow9Language.Definition,
        Freemarker2Language.Definition,
        Freemarker2TagAngleInterpolationBracketLanguage.Definition,
        Freemarker2TagAngleInterpolationDollarLanguage.Definition,
        Freemarker2TagAutoInterpolationBracketLanguage.Definition,
        Freemarker2TagAutoInterpolationDollarLanguage.Definition,
        Freemarker2TagBracketInterpolationBracketLanguage.Definition,
        Freemarker2TagBracketInterpolationDollarLanguage.Definition,
        FsharpLanguage.Definition,
        HandlebarsLanguage.Definition,
        HclLanguage.Definition,
        JuliaLanguage.Definition,
        KotlinLanguage.Definition,
        LessLanguage.Definition,
        LexonLanguage.Definition,
        LiquidLanguage.Definition,
        LuaLanguage.Definition,
        M3Language.Definition,
        MdxLanguage.Definition,
        MipsLanguage.Definition,
        MsdaxLanguage.Definition,
        MysqlLanguage.Definition,
        ObjectiveCLanguage.Definition,
        PascalLanguage.Definition,
        PascaligoLanguage.Definition,
        PerlLanguage.Definition,
        PgsqlLanguage.Definition,
        PhpLanguage.Definition,
        PlaLanguage.Definition,
        PostiatsLanguage.Definition,
        PowerqueryLanguage.Definition,
        PowershellLanguage.Definition,
        ProtoLanguage.Definition,
        PugLanguage.Definition,
        QsharpLanguage.Definition,
        RLanguage.Definition,
        RedisLanguage.Definition,
        RedshiftLanguage.Definition,
        RestructuredtextLanguage.Definition,
        RubyLanguage.Definition,
        SbLanguage.Definition,
        ScalaLanguage.Definition,
        SchemeLanguage.Definition,
        SolLanguage.Definition,
        SparqlLanguage.Definition,
        StLanguage.Definition,
        SwiftLanguage.Definition,
        SystemverilogLanguage.Definition,
        TclLanguage.Definition,
        TwigLanguage.Definition,
        TypespecLanguage.Definition,
        VbLanguage.Definition,
        VerilogLanguage.Definition,
        WgslLanguage.Definition,
    ];

    /// <summary>Number of extended grammars shipped in this package.</summary>
    public static int Count => s_extra.Length;

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize() => Register();

    /// <summary>Idempotently registers all extended grammars into <see cref="BuiltInLanguages"/>.</summary>
    public static void Register() => BuiltInLanguages.RegisterExtra(s_extra);
}
