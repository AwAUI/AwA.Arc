using AwA.Arc.Editor;
using AwAUI;
using AwAUI.Render;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24FormulaEditor;

[Xunit.Collection("ArcTheme")]
public sealed class Issue24FormulaEditorTests
{
    private sealed class EditorTestHost : IDisposable
    {
        public UIRoot Root { get; }
        public RenderPipeline Pipeline { get; }
        public ManualUIClock Clock { get; }

        public EditorTestHost(float width = 960f, float height = 540f)
        {
            ArcControls.Register();
            ArcEditorControls.Register();
            ArcTheme.Register();
            ArcThemeManager.Apply(ArcThemeState.Default);
            Pipeline = new RenderPipeline(new TestTextEngine()) { IncludeAppStyleSheets = true };
            Pipeline.SetViewport(new Size(width, height), 1f);
            Clock = new ManualUIClock();
            Root = new UIRoot { Pipeline = Pipeline, Clock = Clock };
            ArcTheme.Attach(Root);
        }

        public void Mount(Node node)
        {
            Root.Mount(node);
            Frame();
        }

        public void Frame()
        {
            for (int i = 0; i < 16; i++)
            {
                Root.RunFrame();
                if (!Root.NeedsFrame) return;
            }
        }

        public List<Element> FindAllBySlot(string slot)
        {
            var result = new List<Element>();
            Walk(Root.RootElement, e => string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal), result);
            return result;
        }

        public Element? FindBySlot(string slot) => FindAllBySlot(slot).FirstOrDefault();

        private static void Walk(Element el, Func<Element, bool> predicate, List<Element> acc)
        {
            if (predicate(el)) acc.Add(el);
            foreach (var c in el.Children)
            {
                if (c is Element ce) Walk(ce, predicate, acc);
            }
        }

        public void Dispose()
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            Root.Unmount();
        }
    }

    [Fact]
    public void DiagnosticsApi_SetGetClearAndMultiOwnerIsolation_OnDocumentAndStandaloneEditor()
    {
        using var doc = new EditorDocument(new Uri("inmemory://diag/test.cs"), "var x = 1;\nvar y = 2;", "csharp");
        Assert.Empty(doc.GetDiagnostics());

        doc.SetDiagnostics([
            new CodeEditorDiagnostic(new TextRange(1, 5, 1, 6), "Unused variable x", CodeEditorDiagnosticSeverity.Warning, "CS0219", "analyzer"),
        ], owner: "lint-a");
        doc.SetDiagnostics([
            new CodeEditorDiagnostic(new TextRange(2, 5, 2, 6), "Type mismatch", CodeEditorDiagnosticSeverity.Error, "CS0029", "compiler"),
        ], owner: "lint-b");

        Assert.Equal(2, doc.GetDiagnostics().Count);
        Assert.Single(doc.GetDiagnostics("lint-a"));
        Assert.Equal("Unused variable x", doc.GetDiagnostics("lint-a")[0].Message);
        Assert.Equal(CodeEditorDiagnosticSeverity.Error, doc.GetDiagnostics("lint-b")[0].Severity);

        // Clearing one owner leaves the other intact
        doc.ClearDiagnostics("lint-a");
        Assert.Single(doc.GetDiagnostics());
        Assert.Equal("CS0029", doc.GetDiagnostics()[0].Code);

        // Clearing null removes all owners
        doc.ClearDiagnostics();
        Assert.Empty(doc.GetDiagnostics());

        // Standalone CodeEditor works identically without an external EditorDocument
        using var host = new EditorTestHost();
        var editor = new CodeEditor { Text = "a + b", LanguageId = "formula" };
        host.Mount(editor);

        editor.SetDiagnostics([
            new CodeEditorDiagnostic(new TextRange(1, 1, 1, 2), "Unknown identifier", CodeEditorDiagnosticSeverity.Error, "VAR001"),
        ]);
        Assert.Single(editor.GetDiagnostics());
        editor.ClearDiagnostics();
        Assert.Empty(editor.GetDiagnostics());
    }

    [Fact]
    public void FormulaEngine_EvaluatesAllCoreExcelFunctionsShortCircuitAndOperators()
    {
        var vars = new Dictionary<string, FormulaValue>(StringComparer.OrdinalIgnoreCase)
        {
            ["price"] = FormulaValue.FromNumber(25),
            ["qty"] = FormulaValue.FromNumber(4),
            ["zero"] = FormulaValue.FromNumber(0),
            ["name"] = FormulaValue.FromString("  Alice  "),
            ["empty"] = FormulaValue.Empty,
        };

        Assert.Equal(100, FormulaEngine.Evaluate("=price * qty", vars).Value.NumberValue);
        Assert.Equal(10, FormulaEngine.Evaluate("SUM(1, 2, 3, 4)").Value.NumberValue);
        Assert.Equal(20, FormulaEngine.Evaluate("AVG(10, 20, 30)").Value.NumberValue);
        Assert.Equal(20, FormulaEngine.Evaluate("AVERAGE(10, 20, 30)").Value.NumberValue);
        Assert.Equal(3, FormulaEngine.Evaluate("MIN(9, 3, 7)").Value.NumberValue);
        Assert.Equal(9, FormulaEngine.Evaluate("MAX(9, 3, 7)").Value.NumberValue);
        Assert.Equal(3, FormulaEngine.Evaluate("COUNT(1, empty, 2, \"x\")", vars).Value.NumberValue);
        Assert.Equal(5, FormulaEngine.Evaluate("ABS(-5)").Value.NumberValue);
        Assert.Equal(3.14, FormulaEngine.Evaluate("ROUND(3.14159, 2)").Value.NumberValue);
        Assert.Equal(3, FormulaEngine.Evaluate("FLOOR(3.9)").Value.NumberValue);
        Assert.Equal(4, FormulaEngine.Evaluate("CEIL(3.1)").Value.NumberValue);
        Assert.Equal(4, FormulaEngine.Evaluate("CEILING(3.1)").Value.NumberValue);
        Assert.Equal(4, FormulaEngine.Evaluate("SQRT(16)").Value.NumberValue);
        Assert.Equal(8, FormulaEngine.Evaluate("POW(2, 3)").Value.NumberValue);
        Assert.Equal(1, FormulaEngine.Evaluate("MOD(7, 3)").Value.NumberValue);
        Assert.Equal(9, FormulaEngine.Evaluate("1 + 2 * 2 ^ 2").Value.NumberValue);

        // Short-circuit logic: division by zero branch must NOT execute
        Assert.Equal(0, FormulaEngine.Evaluate("IF(zero = 0, 0, 10 / zero)", vars).Value.NumberValue);
        var andShort = FormulaEngine.Evaluate("AND(FALSE, 1 / 0 > 0)");
        Assert.True(andShort.Success);
        Assert.False(andShort.Value.BoolValue);
        var orShort = FormulaEngine.Evaluate("OR(TRUE, 1 / 0 > 0)");
        Assert.True(orShort.Success);
        Assert.True(orShort.Value.BoolValue);
        Assert.False(FormulaEngine.Evaluate("NOT(TRUE)").Value.BoolValue);
        Assert.Equal("fallback", FormulaEngine.Evaluate("COALESCE(empty, \"fallback\", \"later\")", vars).Value.AsString());
        var ifErr = FormulaEngine.Evaluate("IFERROR(1 / 0, 42)", vars);
        Assert.True(ifErr.Success);
        Assert.Equal(42, ifErr.Value.NumberValue);

        // Text functions
        Assert.Equal("ALICE", FormulaEngine.Evaluate("UPPER(TRIM(name))", vars).Value.AsString());
        Assert.Equal("alice", FormulaEngine.Evaluate("LOWER(TRIM(name))", vars).Value.AsString());
        Assert.Equal(5, FormulaEngine.Evaluate("LEN(TRIM(name))", vars).Value.NumberValue);
        Assert.Equal("Al", FormulaEngine.Evaluate("LEFT(TRIM(name), 2)", vars).Value.AsString());
        Assert.Equal("ce", FormulaEngine.Evaluate("RIGHT(TRIM(name), 2)", vars).Value.AsString());
        Assert.Equal("lic", FormulaEngine.Evaluate("MID(TRIM(name), 2, 3)", vars).Value.AsString());
        Assert.Equal("Hello Alice!", FormulaEngine.Evaluate("CONCAT(\"Hello \", TRIM(name), \"!\")", vars).Value.AsString());
        Assert.True(FormulaEngine.Evaluate("CONTAINS(name, \"lic\")", vars).Value.BoolValue);
        Assert.True(FormulaEngine.Evaluate("STARTSWITH(TRIM(name), \"al\")", vars).Value.BoolValue);
        Assert.True(FormulaEngine.Evaluate("ENDSWITH(TRIM(name), \"CE\")", vars).Value.BoolValue);
        Assert.Equal("Bob", FormulaEngine.Evaluate("REPLACE(TRIM(name), \"Alice\", \"Bob\")", vars).Value.AsString());
    }

    [Fact]
    public void FormulaEngine_TypeCheckingDiagnosticsBracketMatchingAndBounds()
    {
        var vars = new Dictionary<string, FormulaValue> { ["x"] = FormulaValue.FromNumber(10) };

        // Unknown function & unknown variable
        var bad = FormulaEngine.Evaluate("FOO(bar)", vars);
        Assert.False(bad.Success);
        Assert.Contains(bad.Diagnostics, d => d.Code == "FN001");
        Assert.Contains(bad.Diagnostics, d => d.Code == "VAR001");

        // Wrong argument count
        var argErr = FormulaEngine.Evaluate("ABS(1, 2)");
        Assert.False(argErr.Success);
        Assert.Contains(argErr.Diagnostics, d => d.Code == "ARG002");

        // Division by literal zero
        var divErr = FormulaEngine.Evaluate("10 / 0");
        Assert.False(divErr.Success);
        Assert.Contains(divErr.Diagnostics, d => d.Code == "DIV001");

        // Type mismatch warning
        var typeWarn = FormulaEngine.Evaluate("ABS(\"hello\")");
        Assert.Contains(typeWarn.Diagnostics, d => d.Code == "TYP003");

        // Unmatched bracket
        var parenErr = FormulaEngine.Evaluate("SUM(1, 2");
        Assert.False(parenErr.Success);
        Assert.Contains(parenErr.Diagnostics, d => d.Code == "SYN004");

        // Bounded depth protection
        string deep = new string('(', 80) + "1" + new string(')', 80);
        var deepRes = FormulaEngine.Evaluate(deep, maxDepth: 16);
        Assert.False(deepRes.Success);
        Assert.Contains(deepRes.Diagnostics, d => d.Code == "LIM001");

        // Bracket matching & active call signature help
        string expr = "ROUND(SUM(1, 2), 1)";
        var innerPair = FormulaEngine.FindMatchingBracket(expr, 9); // '(' of SUM
        Assert.NotNull(innerPair);
        Assert.Equal(9, innerPair!.Value.OpenIndex);
        Assert.Equal(14, innerPair.Value.CloseIndex);

        var activeCall = FormulaEngine.GetActiveCall(expr, 17); // at '1' (second param of ROUND)
        Assert.NotNull(activeCall);
        Assert.Equal("ROUND", activeCall!.Value.FunctionName);
        Assert.Equal(1, activeCall.Value.ActiveParameter);
    }

    [Fact]
    public void FormulaEditor_Component_WiresDiagnosticsAutocompleteSignatureHelpAndPreview()
    {
        using var host = new EditorTestHost();
        var vars = new List<FormulaVariable>
        {
            new("subtotal", FormulaValueKind.Number, "Order subtotal", FormulaValue.FromNumber(100)),
            new("taxRate", FormulaValueKind.Number, "Tax rate", FormulaValue.FromNumber(0.08)),
        };
        var samples = new Dictionary<string, FormulaValue>
        {
            ["subtotal"] = FormulaValue.FromNumber(100),
            ["taxRate"] = FormulaValue.FromNumber(0.08),
        };

        var fe = new FormulaEditor
        {
            DefaultValue = "ROUND(subtotal * (1 + taxRate), 2)",
            Variables = vars,
            SampleValues = samples,
            ShowPickerPanel = true,
            ShowPreviewBar = true,
        };
        host.Mount(fe);

        Assert.NotNull(host.FindBySlot("arc-formula-editor"));
        var preview = host.FindBySlot("arc-formula-preview")!;
        Assert.Equal("108", preview.GetAttribute("data-value"));
        Assert.Equal("number", preview.GetAttribute("data-type"));
        Assert.Null(host.FindBySlot("arc-formula-error-bar"));
        Assert.Empty(fe.Document!.GetDiagnostics());

        // Autocomplete includes both variables and functions
        var completions = fe.GetCompletionsAt(fe.CurrentText.Length);
        Assert.Contains(completions, c => c.Label == "subtotal" && c.Kind == CodeEditorCompletionKind.Variable);
        Assert.Contains(completions, c => c.Label == "ROUND" && c.Kind == CodeEditorCompletionKind.Function);

        // Signature help resolves ROUND at second parameter
        var sigHelp = fe.GetSignatureHelpAt(fe.CurrentText.Length - 2);
        Assert.NotNull(sigHelp);
        Assert.Contains("ROUND(", sigHelp!.Signatures[0].Label, StringComparison.Ordinal);
        Assert.Equal(1, sigHelp.ActiveParameter);

        // Inserting an invalid token updates diagnostics squiggles and error message bar live
        fe.InsertToken(" + unknownVar");
        host.Frame();
        Assert.NotEmpty(fe.Document!.GetDiagnostics());
        Assert.NotNull(host.FindBySlot("arc-formula-error-bar"));
        Assert.Equal("true", host.FindBySlot("arc-formula-editor")!.GetAttribute("aria-invalid"));
    }
}
