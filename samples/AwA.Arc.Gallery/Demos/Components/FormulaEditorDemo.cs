using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Editor;
using AwA.Arc.Gallery.Catalog;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class FormulaEditorDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("formula-editor", BuildSpec);

    private static readonly FormulaVariable[] s_variables =
    [
        new("subtotal", FormulaValueKind.Number, "Order subtotal before tax", FormulaValue.FromNumber(1200)),
        new("discount", FormulaValueKind.Number, "Flat discount amount", FormulaValue.FromNumber(150)),
        new("taxRate", FormulaValueKind.Number, "Tax percentage as decimal", FormulaValue.FromNumber(0.08)),
    ];

    private static readonly Dictionary<string, FormulaValue> s_samples = new(StringComparer.OrdinalIgnoreCase)
    {
        ["subtotal"] = FormulaValue.FromNumber(1200),
        ["discount"] = FormulaValue.FromNumber(150),
        ["taxRate"] = FormulaValue.FromNumber(0.08),
    };

    public static ComponentPageSpec BuildSpec()
    {
        ArcEditorControls.Register();
        return new(
            [
                new(
                    "Excel-style formula editor",
                    "Powered by CodeEditor with live evaluation preview, variable/function insertion picker, diagnostics squiggles, autocomplete, and signature help.",
                    _ => new FormulaEditor
                    {
                        Class = "w-full max-w-2xl",
                        DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
                        Variables = s_variables,
                        SampleValues = s_samples,
                        ShowPickerPanel = true,
                        ShowPreviewBar = true,
                        ShowErrorBar = true,
                    },
                    """
                    using AwA.Arc.Editor;

                    ArcEditorControls.Register();
                    new FormulaEditor
                    {
                        DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
                        Variables = variables,
                        SampleValues = sampleValues,
                        ShowPickerPanel = true,
                        ShowPreviewBar = true,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value / DefaultValue", "string?", "null", "Controlled or initial formula expression text."),
                new("Variables", "IReadOnlyList<FormulaVariable>?", "null", "Declared identifiers exposed in picker and autocomplete."),
                new("SampleValues", "IReadOnlyDictionary<string, FormulaValue>?", "null", "Sample values used for live preview evaluation."),
                new("ShowPickerPanel", "bool", "true", "Shows the variable & function insertion panel."),
                new("ShowPreviewBar", "bool", "true", "Displays live evaluated result and type."),
                new("ShowErrorBar", "bool", "true", "Displays parser/semantic diagnostics below the editor."),
                new("AllowUnknownVariables", "bool", "false", "Suppresses errors for undeclared variable names."),
            ]);
    }
}
