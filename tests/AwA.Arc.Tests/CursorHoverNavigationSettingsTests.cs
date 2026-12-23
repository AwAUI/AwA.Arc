using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CursorHoverNavigationSettingsTests
{
    private static KeyModifiers PrimaryGoToModifier =>
        OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private static PhysicalKey PrimaryGoToPhysicalKey =>
        OperatingSystem.IsMacOS() ? PhysicalKey.MetaLeft : PhysicalKey.ControlLeft;

    private sealed class DemoHoverAndCodeActionProvider : IHoverProvider, ICodeActionProvider
    {
        public int HoverCallCount { get; private set; }

        public Task<Hover?> ProvideHover(TextModel model, EditorPosition pos, CancellationToken ct, HoverContext? ctx = null)
        {
            HoverCallCount++;
            return Task.FromResult<Hover?>(new Hover(
            [
                new MarkdownString("```csharp\nint ComputeTotal(int count)\n```\nReturns the computed total."),
            ]));
        }

        public Task<CodeActionList?> ProvideCodeActions(TextModel model, EditorRange range, CodeActionContext ctx, CancellationToken ct) =>
            Task.FromResult<CodeActionList?>(new CodeActionList(
            [
                new CodeAction("Fix undefined symbol")
                {
                    Kind = "quickfix",
                    IsPreferred = true,
                },
            ]));
    }

    private sealed class DemoMultiNavProvider : IDefinitionProvider, IDeclarationProvider, ITypeDefinitionProvider, IImplementationProvider, IReferenceProvider
    {
        private readonly Uri _externalUri;

        public DemoMultiNavProvider(Uri externalUri) => _externalUri = externalUri;

        public Task<IReadOnlyList<LocationLink>?> ProvideDefinition(TextModel model, EditorPosition pos, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LocationLink>?>(
            [
                new LocationLink(_externalUri, new EditorRange(12, 5, 12, 17))
                {
                    TargetSelectionRange = new EditorRange(12, 5, 12, 17),
                },
            ]);

        public Task<IReadOnlyList<LocationLink>?> ProvideDeclaration(TextModel model, EditorPosition pos, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LocationLink>?>(
            [
                new LocationLink(model.Uri, new EditorRange(2, 1, 2, 10)),
            ]);

        public Task<IReadOnlyList<LocationLink>?> ProvideTypeDefinition(TextModel model, EditorPosition pos, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LocationLink>?>(
            [
                new LocationLink(_externalUri, new EditorRange(3, 1, 3, 20)),
            ]);

        public Task<IReadOnlyList<LocationLink>?> ProvideImplementation(TextModel model, EditorPosition pos, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LocationLink>?>(
            [
                new LocationLink(_externalUri, new EditorRange(24, 1, 24, 25)),
            ]);

        public Task<IReadOnlyList<Location>?> ProvideReferences(TextModel model, EditorPosition pos, ReferenceContext ctx, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Location>?>(
            [
                new Location(model.Uri, new EditorRange(1, 5, 1, 17)),
                new Location(_externalUri, new EditorRange(12, 5, 12, 17)),
            ]);
    }

    private sealed class DemoSuggestProvider : ICompletionItemProvider
    {
        public IReadOnlyList<string> TriggerCharacters => ["."];

        public Task<CompletionList?> ProvideCompletionItems(TextModel model, EditorPosition pos, CompletionContext ctx, CancellationToken ct)
        {
            var word = WorkspaceEditApplier.GetWordUntil(model, pos);
            var startCol = Math.Max(1, pos.Column - word.Length);
            var range = new EditorRange(pos.LineNumber, startCol, pos.LineNumber, pos.Column);
            return Task.FromResult<CompletionList?>(new CompletionList(
            [
                new CompletionItem
                {
                    Label = "CalculateTotal",
                    Kind = CompletionItemKind.Method,
                    InsertText = "CalculateTotal",
                    Range = range,
                },
                new CompletionItem
                {
                    Label = "CreateSnippet",
                    Kind = CompletionItemKind.Snippet,
                    InsertText = "CreateSnippet(${1:arg})$0",
                    InsertTextRules = CompletionItemInsertTextRule.InsertAsSnippet,
                    Range = range,
                },
            ]));
        }
    }

    [Fact]
    public void CursorSmoothCaretAnimation_OffExplicitOn_InterpolatesAndSnapsCorrectly()
    {
        var lines = string.Join("\n", Enumerable.Range(1, 20).Select(i => $"var line_{i:D2} = {i} * 10;"));
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 500f);
        host.Mount(new CodeEditor
        {
            Text = lines,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            CursorSmoothCaretAnimation = "off",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.FocusEditor();
        host.Frame();
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var rect = editorEl.GetBoundingClientRect();

        // 1. "off": clicking line 3 col 10 snaps immediately (no animation)
        var clickLine3 = new Point(
            (float)(rect.X + editor.Surface.GetX(3, 10)),
            (float)(rect.Y + editor.Surface.GetY(3) + editor.Surface.LineHeight * 0.5));
        host.ClickAt(clickLine3);
        Assert.False(editor.Surface.IsCaretAnimating);

        // 2. "explicit": clicking line 6 col 12 animates smoothly over ~90ms
        editor.CursorSmoothCaretAnimation = "explicit";
        var startPos = editor.Surface.PrimaryCaretContentPosition!.Value;
        var clickLine6 = new Point(
            (float)(rect.X + editor.Surface.GetX(6, 12)),
            (float)(rect.Y + editor.Surface.GetY(6) + editor.Surface.LineHeight * 0.5));
        host.ClickAt(clickLine6);
        Assert.True(editor.Surface.IsCaretAnimating);

        host.AdvanceClock(32);
        var midPos = editor.Surface.PrimaryCaretContentPosition!.Value;
        Assert.True(midPos.Y > startPos.Y && midPos.Y < editor.ViewModel!.ViewLayout.GetVerticalOffsetForLineNumber(6),
            $"Expected smoothly interpolated Y between {startPos.Y} and target, got {midPos.Y}");

        host.AdvanceClock(80);
        Assert.False(editor.Surface.IsCaretAnimating);

        // 2b. "explicit": typing snaps immediately without starting animation
        editor.TypeText("keyboard", "a");
        Assert.False(editor.Surface.IsCaretAnimating);

        // 2c. "explicit": jumping > 8 lines snaps immediately
        var clickLine18 = new Point(
            (float)(rect.X + editor.Surface.GetX(18, 5)),
            (float)(rect.Y + editor.Surface.GetY(18) + editor.Surface.LineHeight * 0.5));
        host.ClickAt(clickLine18);
        Assert.False(editor.Surface.IsCaretAnimating);

        // 3. "on": typing DOES animate smoothly!
        editor.CursorSmoothCaretAnimation = "on";
        var beforeType = editor.Surface.PrimaryCaretContentPosition!.Value;
        editor.TypeText("keyboard", "x");
        Assert.True(editor.Surface.IsCaretAnimating);
        host.AdvanceClock(32);
        var duringType = editor.Surface.PrimaryCaretContentPosition!.Value;
        Assert.True(duringType.X > beforeType.X);
        host.AdvanceClock(80);
        Assert.False(editor.Surface.IsCaretAnimating);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CursorBlinking_All5Modes_ProduceDistinctAnimatedOpacityAndHeightStates()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 300f);
        host.Mount(new CodeEditor
        {
            Text = "var x = 1;",
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.FocusEditor();
        host.Frame();

        // 1. solid: never blinks off
        editor.CursorBlinking = "solid";
        host.AdvanceClock(600);
        Assert.Equal(1f, editor.Surface.CursorOpacity);
        Assert.Equal(1f, editor.Surface.CursorHeightScale);

        // 2. blink: crisp binary on/off at 530ms
        editor.CursorBlinking = "blink";
        Assert.Equal(1f, editor.Surface.CursorOpacity);
        host.AdvanceClock(540);
        Assert.Equal(0f, editor.Surface.CursorOpacity);
        Assert.Equal(1f, editor.Surface.CursorHeightScale);
        host.AdvanceClock(540);
        Assert.Equal(1f, editor.Surface.CursorOpacity);

        // 3. smooth: ease-in-out fade 1.0 -> intermediate -> ~0.0 at 500ms
        editor.CursorBlinking = "smooth";
        host.AdvanceClock(240);
        var smoothMid = editor.Surface.CursorOpacity;
        Assert.True(smoothMid is > 0.05f and < 0.95f, $"Expected smooth intermediate opacity at ~240ms, got {smoothMid}");
        host.AdvanceClock(260);
        var smoothTrough = editor.Surface.CursorOpacity;
        Assert.True(smoothTrough < 0.08f, $"Expected smooth fade trough near 0 at ~500ms, got {smoothTrough}");
        Assert.Equal(1f, editor.Surface.CursorHeightScale);

        // 4. phase: sinusoidal pulse 0.15 <-> 1.0 (never drops below 0.15)
        editor.CursorBlinking = "phase";
        host.AdvanceClock(500);
        var phaseTrough = editor.Surface.CursorOpacity;
        Assert.True(phaseTrough is >= 0.149f and < 0.28f, $"Expected phase trough near 0.15 at 500ms, got {phaseTrough}");
        Assert.Equal(1f, editor.Surface.CursorHeightScale);

        // 5. expand: full opacity while height scales vertically 1.0 -> ~0.0 -> 1.0
        editor.CursorBlinking = "expand";
        host.AdvanceClock(240);
        var expandMid = editor.Surface.CursorHeightScale;
        Assert.Equal(1f, editor.Surface.CursorOpacity);
        Assert.True(expandMid is > 0.05f and < 0.95f, $"Expected expand intermediate height scale, got {expandMid}");
        host.AdvanceClock(260);
        Assert.True(editor.Surface.CursorHeightScale < 0.15f, $"Expected expand collapsed near 0 at 500ms, got {editor.Surface.CursorHeightScale}");

        // Typing immediately resets blink phase to full visibility
        editor.TypeText("keyboard", " ");
        Assert.Equal(1f, editor.Surface.CursorOpacity);
        Assert.Equal(1f, editor.Surface.CursorHeightScale);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void EditorSettings_RelativeLineNumbers_LineHeightPx_BracketPairColorization_And_AccessibilityPageSize()
    {
        const string sample = """
            public class Demo
            {
                public int Calc(int a)
                {
                    return ((a + 1) * 2);
                }
            }
            """;

        var lineNumbersMode = new State<string>("relative");
        var lineHeightPx = new State<double>(30);
        var bracketColors = new State<bool>(true);
        var pageSize = new State<int>(250);
        CodeEditor? editor = null;

        using var host = new ArcTestHost(width: 900f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(() => new CodeEditor
        {
            Text = sample,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            LineNumbersMode = lineNumbersMode.Value,
            LineHeightPx = lineHeightPx.Value,
            BracketPairColorizationEnabled = bracketColors.Value,
            AccessibilityPageSize = pageSize.Value,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal("relative", editor!.LineNumbersMode);
        Assert.True(editor.ShowLineNumbers);
        Assert.Equal(30, editor.Surface.LineHeight);
        Assert.Equal(250, editor.AccessibilityPageSize);

        // Relative line numbers: cursor on line 4 -> line 4 displays 4, line 1 displays 3, line 3 displays 1, line 6 displays 2
        editor.SetPosition(new EditorPosition(4, 1));
        host.Frame();
        Assert.Equal(3, editor.Surface.ComputeDisplayedLineNumber(1, 4));
        Assert.Equal(1, editor.Surface.ComputeDisplayedLineNumber(3, 4));
        Assert.Equal(4, editor.Surface.ComputeDisplayedLineNumber(4, 4));
        Assert.Equal(2, editor.Surface.ComputeDisplayedLineNumber(6, 4));

        // Switching to "off" hides line numbers and syncs ShowLineNumbers
        lineNumbersMode.Value = "off";
        host.Frame();
        Assert.Equal("off", editor.LineNumbersMode);
        Assert.False(editor.ShowLineNumbers);

        lineNumbersMode.Value = "on";
        host.Frame();
        Assert.Equal("on", editor.LineNumbersMode);
        Assert.True(editor.ShowLineNumbers);
        Assert.Equal(1, editor.Surface.ComputeDisplayedLineNumber(1, 4));

        // Explicit LineHeightPx clamping & reset to 0 (auto)
        lineHeightPx.Value = 200;
        host.Frame();
        Assert.Equal(120, editor.LineHeightPx);
        Assert.Equal(120, editor.Surface.LineHeight);

        lineHeightPx.Value = 0;
        host.Frame();
        Assert.Equal(0, editor.LineHeightPx);
        Assert.True(editor.Surface.LineHeight < 30);

        // BracketPairColorizationEnabled toggles rainbow bracket overrides immediately
        editor.Model.Tokenization.ForceTokenization(5);
        host.AdvanceClock(50);
        host.Frame();
        Assert.True(editor.Surface.HasBracketColorOverrideForTesting(5));

        bracketColors.Value = false;
        host.Frame();
        Assert.False(editor.BracketPairColorizationEnabled);
        Assert.False(editor.Surface.HasBracketColorOverrideForTesting(5));

        bracketColors.Value = true;
        host.Frame();
        Assert.True(editor.Surface.HasBracketColorOverrideForTesting(5));

        // AccessibilityPageSize clamping
        pageSize.Value = 50000;
        host.Frame();
        Assert.Equal(10000, editor.AccessibilityPageSize);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task InteractiveHover_HonorsSettings_WordSpanStability_CardPersistence_DiagnosticsQuickFix_And_Placement()
    {
        var lines = new List<string> { "var topWord = 1;" };
        for (var i = 2; i <= 10; i++) lines.Add($"var item_{i} = ComputeTotal({i});");
        var text = string.Join("\n", lines);

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = text,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            HoverEnabled = false,
            HoverDelayMs = 200,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var provider = new DemoHoverAndCodeActionProvider();
        editor!.LanguageFeatures.HoverProvider.Register((LanguageSelector)"csharp", provider);
        editor.LanguageFeatures.CodeActionProvider.Register((LanguageSelector)"csharp", provider);
        editor.MarkerService.ChangeOne("roslyn", editor.Model.Uri,
        [
            new MarkerData
            {
                Severity = MarkerSeverity.Error,
                Code = "CS0103",
                Source = "C#",
                Message = "The name 'ComputeTotal' does not exist in the current context",
                StartLineNumber = 8,
                StartColumn = 14,
                EndLineNumber = 8,
                EndColumn = 26,
            },
        ]);

        var hover = editor.GetContribution<ContentHoverController>(ContentHoverController.Id)!;
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();

        // Notice editor is NOT focused — mouse hover works unfocused, but HoverEnabled=false blocks mouse hover
        Assert.False(editor.IsTextFocused);
        var wordStartPoint = new Point(
            (float)(editorRect.X + editor.Surface.GetX(8, 16)),
            (float)(editorRect.Y + editor.Surface.GetY(8) + editor.Surface.LineHeight * 0.5));
        host.MoveTo(wordStartPoint);
        host.AdvanceClock(500);
        Assert.False(hover.IsOpen);

        // Manual ShowHoverAsync STILL works when HoverEnabled=false
        await editor.ShowHoverAsync(new EditorPosition(8, 16));
        host.Frame();
        Assert.True(hover.IsOpen);
        hover.Hide();
        host.Frame();

        // Enable mouse hover with 200ms delay (still unfocused!)
        editor.HoverEnabled = true;
        host.MoveTo(wordStartPoint);
        Assert.True(hover.HasPendingHoverTimer);

        // Moving to an adjacent column inside the SAME word ("ComputeTotal") at 100ms must NOT reset the timer!
        host.AdvanceClock(100);
        var wordMidPoint = new Point(
            (float)(editorRect.X + editor.Surface.GetX(8, 22)),
            (float)(editorRect.Y + editor.Surface.GetY(8) + editor.Surface.LineHeight * 0.5));
        host.MoveTo(wordMidPoint);
        host.AdvanceClock(120);
        await Task.Delay(25);
        host.Frame();

        Assert.True(hover.IsOpen);
        Assert.Contains("ComputeTotal", hover.ContentMarkdown, StringComparison.Ordinal);
        var hoverCallsAfterOpen = provider.HoverCallCount;

        // Moving within the same word while open does NOT close or re-query hover
        host.MoveTo(new Point(
            (float)(editorRect.X + editor.Surface.GetX(8, 18)),
            (float)(editorRect.Y + editor.Surface.GetY(8) + editor.Surface.LineHeight * 0.5)));
        host.AdvanceClock(300);
        Assert.True(hover.IsOpen);
        Assert.Equal(hoverCallsAfterOpen, provider.HoverCallCount);

        // Verify Dark Modern #252526 card styling, diagnostic banner, Quick Fix button, and ABOVE placement (never covering line 8!)
        var hoverEl = host.FindBySlot("code-editor-hover");
        Assert.NotNull(hoverEl);
        Assert.Contains("#252526", hoverEl!.InlineStyle ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("above", hoverEl.GetAttribute("data-placement"));
        var hoverRect = hoverEl.GetBoundingClientRect();
        var line8TopY = editorRect.Y + (float)editor.Surface.GetY(8);
        Assert.True(hoverRect.Bottom <= line8TopY + 1f,
            $"Hover card placed above must not overlap line 8 (bottom={hoverRect.Bottom}, line8Top={line8TopY})");

        var diagEl = host.FindBySlot("code-editor-hover-diagnostic");
        Assert.NotNull(diagEl);

        // Moving pointer INTO the hover card keeps it open even past the 150ms leave grace period
        host.MoveTo(hoverEl);
        Assert.True(hover.IsPointerInsideOverlay);
        host.AdvanceClock(400);
        Assert.True(hover.IsOpen);

        // Clicking the localized Quick Fix button inside the hover card triggers CodeActionController
        var quickFixBtn = host.FindBySlot("code-editor-hover-quickfix");
        Assert.NotNull(quickFixBtn);
        string defaultBtnText = CollectText(quickFixBtn!);
        Assert.Equal($"Quick Fix ({ArcPlatformShortcuts.FormatPrimaryShortcut(".")})", defaultBtnText);
        host.Click(quickFixBtn!);
        await Task.Delay(25);
        host.Frame();
        Assert.False(hover.IsOpen);
        Assert.True(editor.IsCodeActionOpen);
        editor.HideCodeAction();
        host.Frame();

        // Hover near top of viewport (line 1) flips BELOW line 1 so it never clips off top or covers line 1
        await editor.ShowHoverAsync(new EditorPosition(1, 6));
        host.Frame();
        var topHoverEl = host.FindBySlot("code-editor-hover");
        Assert.NotNull(topHoverEl);
        Assert.Equal("below", topHoverEl!.GetAttribute("data-placement"));
        var topHoverRect = topHoverEl.GetBoundingClientRect();
        var line1Bottom = editorRect.Y + (float)(editor.Surface.GetY(1) + editor.Surface.LineHeight);
        Assert.True(topHoverRect.Y >= line1Bottom - 1f,
            $"Hover card on line 1 must flip below line 1 (top={topHoverRect.Y}, line1Bottom={line1Bottom})");

        // Leaving hover card closes after ~150ms grace
        host.MoveTo(topHoverEl);
        Assert.True(hover.IsPointerInsideOverlay);
        host.MoveTo(new Point(editorRect.X + 4f, editorRect.Y + 4f));
        Assert.False(hover.IsPointerInsideOverlay);
        host.AdvanceClock(200);
        Assert.False(hover.IsOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task NavigationHooks_CmdClickGoToDefinition_HoverUnderline_References_And_JumpToMatchingBracket()
    {
        const string sample = """
            public class Consumer
            {
                public int Run(int value)
                {
                    var arr = new[] { (value + 1), [2] };
                    return ComputeTotal(value);
                }
            }
            """;

        var externalUri = new Uri("file:///workspace/Services/Calculator.cs");
        var navigatedLocations = new List<CodeEditorLocationLink>();
        string? referencesTitle = null;
        IReadOnlyList<CodeEditorLocationLink>? referencesList = null;
        var handleNavigation = true;
        CodeEditor? editor = null;

        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = sample,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            OnNavigateLocation = loc =>
            {
                navigatedLocations.Add(loc);
                return Task.FromResult(handleNavigation);
            },
            OnShowReferences = (title, locs) =>
            {
                referencesTitle = title;
                referencesList = locs;
                return Task.FromResult(true);
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var navProvider = new DemoMultiNavProvider(externalUri);
        var lf = editor!.LanguageFeatures;
        LanguageSelector sel = "csharp";
        lf.DefinitionProvider.Register(sel, navProvider);
        lf.DeclarationProvider.Register(sel, navProvider);
        lf.TypeDefinitionProvider.Register(sel, navProvider);
        lf.ImplementationProvider.Register(sel, navProvider);
        lf.ReferenceProvider.Register(sel, navProvider);

        var navCtrl = editor.GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)!;
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();

        // 1. Holding Cmd (macOS) / Ctrl (other) while hovering over `ComputeTotal` applies blue link underline & pointer cursor
        var symbolPoint = new Point(
            (float)(editorRect.X + editor.Surface.GetX(6, 18)),
            (float)(editorRect.Y + editor.Surface.GetY(6) + editor.Surface.LineHeight * 0.5));

        host.PointerMove(symbolPoint, PointerButtons.None, PrimaryGoToModifier);
        Assert.NotNull(navCtrl.ActiveHoverLinkRange);
        Assert.Equal(6, navCtrl.ActiveHoverLinkRange!.Value.StartLineNumber);
        Assert.Equal("ComputeTotal", editor.Model.GetValueInRange(navCtrl.ActiveHoverLinkRange.Value));
        Assert.Contains("cursor-pointer", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // Releasing modifier clears underline immediately
        host.PointerMove(symbolPoint, PointerButtons.None, KeyModifiers.None);
        Assert.Null(navCtrl.ActiveHoverLinkRange);
        Assert.Contains("cursor-text", editorEl.ClassName ?? string.Empty, StringComparison.Ordinal);

        // Pressing modifier key while already hovered shows underline, KeyUp clears it
        editor.FocusEditor();
        host.Frame();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PrimaryGoToPhysicalKey, PrimaryGoToModifier, false, 0, TimeSpan.FromMilliseconds(16), "Meta"));
        host.Frame();
        Assert.NotNull(navCtrl.ActiveHoverLinkRange);
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PrimaryGoToPhysicalKey, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(32), "Meta"));
        host.Frame();
        Assert.Null(navCtrl.ActiveHoverLinkRange);

        // 2. Cmd/Ctrl+Click on `ComputeTotal` moves caret and invokes GoToDefinition -> OnNavigateLocation (NO multi-cursor!)
        host.PointerDown(symbolPoint, PointerButtons.Left, PrimaryGoToModifier);
        host.PointerUp(symbolPoint, PointerButtons.Left, PrimaryGoToModifier);
        await Task.Delay(25);
        host.Frame();

        Assert.Single(editor.GetSelections());
        Assert.Single(navigatedLocations);
        Assert.Equal(externalUri, navigatedLocations[0].Uri);
        Assert.Equal(12, navigatedLocations[0].Range.StartLineNumber);

        // Alt+Click STILL creates secondary cursor (multi-cursor preserved!)
        var line3Point = new Point(
            (float)(editorRect.X + editor.Surface.GetX(3, 8)),
            (float)(editorRect.Y + editor.Surface.GetY(3) + editor.Surface.LineHeight * 0.5));
        host.PointerDown(line3Point, PointerButtons.Left, KeyModifiers.Alt);
        host.PointerUp(line3Point, PointerButtons.Left, KeyModifiers.Alt);
        Assert.Equal(2, editor.GetSelections().Count);

        // 3. Convenience methods: TypeDefinition, Implementation, Declaration (with false fallback to same-file!), FindReferences
        editor.SetPosition(new EditorPosition(6, 18));
        await editor.GoToTypeDefinitionAsync();
        Assert.Equal(3, navigatedLocations[^1].Range.StartLineNumber);

        await editor.GoToImplementationAsync();
        Assert.Equal(24, navigatedLocations[^1].Range.StartLineNumber);

        handleNavigation = false; // falls back to same-file navigation for Declaration (line 2)
        await editor.GoToDeclarationAsync();
        Assert.Equal(2, editor.GetPosition()?.LineNumber);

        handleNavigation = true;
        await editor.FindReferencesAsync();
        host.Frame();
        Assert.Equal("References", referencesTitle);
        Assert.NotNull(referencesList);
        Assert.Equal(2, referencesList!.Count);
        Assert.True(navCtrl.IsPeekOpen);

        // Jumping to a Peek row routes through OnNavigateLocation
        var countBeforePeekJump = navigatedLocations.Count;
        navCtrl.JumpTo(1);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(countBeforePeekJump + 1, navigatedLocations.Count);
        Assert.Equal(externalUri, navigatedLocations[^1].Uri);
        Assert.False(navCtrl.IsPeekOpen);

        // 4. JumpToMatchingBracket works reliably on {}, (), []
        editor.SetPosition(new EditorPosition(2, 1)); // '{' of class Consumer
        editor.JumpToMatchingBracket();
        Assert.Equal(8, editor.GetPosition()?.LineNumber);

        editor.JumpToMatchingBracket(); // back to opening '{'
        Assert.Equal(2, editor.GetPosition()?.LineNumber);

        var openParenCol = editor.Model.GetLineContent(5).IndexOf('(') + 1;
        var closeParenCol = editor.Model.GetLineContent(5).IndexOf(')') + 1;
        editor.SetPosition(new EditorPosition(5, openParenCol));
        editor.JumpToMatchingBracket();
        Assert.Equal(new EditorPosition(5, closeParenCol), editor.GetPosition());

        var openBracketCol = editor.Model.GetLineContent(5).IndexOf("[2]", StringComparison.Ordinal) + 1;
        editor.SetPosition(new EditorPosition(5, openBracketCol));
        editor.JumpToMatchingBracket();
        Assert.Equal(new EditorPosition(5, openBracketCol + 2), editor.GetPosition());

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task SuggestAndFindSettings_EnforcedDirectlyInControllers()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 420f);
        host.Mount(new CodeEditor
        {
            Text = "foo bar foo\nsecond foo line\nthird foo line",
            LanguageId = "csharp",
            QuickSuggestions = false,
            SuggestOnTriggerCharacters = false,
            AcceptSuggestionOnEnter = "off",
            FindSeedSearchStringFromSelection = "never",
            FindAutoFindInSelection = "multiline",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.FocusEditor();
        host.Frame();

        editor.LanguageFeatures.CompletionProvider.Register((LanguageSelector)"csharp", new DemoSuggestProvider());
        var suggest = editor.GetContribution<SuggestController>(SuggestController.Id)!;
        var editorEl = host.FindBySlot("arc-code-editor")!;

        // 1. QuickSuggestions = false & SuggestOnTriggerCharacters = false suppress auto-open
        editor.SetText("Calc");
        editor.SetPosition(new EditorPosition(1, 5));
        editor.TypeText("keyboard", "u");
        await Task.Delay(25);
        Assert.False(suggest.IsOpen);

        editor.TypeText("keyboard", ".");
        await Task.Delay(25);
        Assert.False(suggest.IsOpen);

        // Enabling SuggestOnTriggerCharacters opens on '.'
        editor.SuggestOnTriggerCharacters = true;
        editor.TypeText("keyboard", ".");
        await Task.Delay(25);
        Assert.True(suggest.IsOpen);
        suggest.Hide();

        // Enabling QuickSuggestions opens while typing identifier
        editor.QuickSuggestions = true;
        editor.SetText("Calc");
        editor.SetPosition(new EditorPosition(1, 5));
        editor.TypeText("keyboard", "u");
        await Task.Delay(25);
        Assert.True(suggest.IsOpen);

        // 2. AcceptSuggestionOnEnter = "off": Enter inserts newline instead of accepting
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter");
        Assert.False(suggest.IsOpen);
        Assert.Contains("\n", editor.GetText(), StringComparison.Ordinal);

        // AcceptSuggestionOnEnter = "smart": declines snippet on Enter (inserts newline), accepts normal completion
        editor.AcceptSuggestionOnEnter = "smart";
        editor.SetText("CreateSni");
        editor.SetPosition(new EditorPosition(1, 10));
        await suggest.TriggerAsync(CompletionTriggerKind.Invoke, null);
        Assert.True(suggest.IsOpen);
        Assert.Equal("CreateSnippet", suggest.SelectedItem?.Label.Label);
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter");
        Assert.Contains("\n", editor.GetText(), StringComparison.Ordinal);

        editor.SetText("Calcu");
        editor.SetPosition(new EditorPosition(1, 6));
        await suggest.TriggerAsync(CompletionTriggerKind.Invoke, null);
        Assert.True(suggest.IsOpen);
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter");
        Assert.Equal("CalculateTotal", editor.GetText());

        // AcceptSuggestionOnEnter = "on": accepts snippet on Enter
        editor.AcceptSuggestionOnEnter = "on";
        editor.SetText("CreateSni");
        editor.SetPosition(new EditorPosition(1, 10));
        await suggest.TriggerAsync(CompletionTriggerKind.Invoke, null);
        Assert.True(suggest.IsOpen);
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter");
        Assert.Equal("CreateSnippet(arg)", editor.GetText());

        // 3. FindSeedSearchStringFromSelection & FindAutoFindInSelection
        editor.SetText("alpha beta alpha\ngamma alpha delta\nepsilon alpha zeta");
        var find = editor.GetContribution<FindController>(FindController.Id)!;
        find.SetQuery("existing");

        // "never": does NOT overwrite existing query
        editor.SetSelection(new EditorSelection(1, 1, 1, 6)); // "alpha"
        find.Open(replace: false);
        Assert.Equal("existing", find.Query);
        Assert.False(find.FindInSelection); // single-line selection with "multiline" mode
        find.Close();

        // "selection": seeds from selection, NOT from bare caret word
        editor.FindSeedSearchStringFromSelection = "selection";
        editor.SetPosition(new EditorPosition(1, 8)); // inside "beta"
        find.Open(replace: false);
        Assert.Equal("existing", find.Query);
        find.Close();

        editor.SetSelection(new EditorSelection(1, 7, 1, 11)); // "beta"
        find.Open(replace: false);
        Assert.Equal("beta", find.Query);
        find.Close();

        // "always": seeds from word under caret even when selection is empty
        editor.FindSeedSearchStringFromSelection = "always";
        editor.SetPosition(new EditorPosition(2, 3)); // inside "gamma"
        find.Open(replace: false);
        Assert.Equal("gamma", find.Query);
        find.Close();

        // FindAutoFindInSelection = "multiline": scopes search strictly to lines 1..2 (3 "alpha" matches instead of 4)
        editor.FindSeedSearchStringFromSelection = "never";
        find.SetQuery("alpha");
        editor.SetSelection(new EditorSelection(1, 1, 2, 18));
        find.Open(replace: false);
        Assert.True(find.FindInSelection);
        Assert.Equal(3, find.MatchCount);
        find.Close();

        // FindAutoFindInSelection = "always": scopes even single-line selection
        editor.FindAutoFindInSelection = "always";
        editor.SetSelection(new EditorSelection(1, 1, 1, 10)); // "alpha bet" -> 1 match of "alpha"
        find.Open(replace: false);
        Assert.True(find.FindInSelection);
        Assert.Equal(1, find.MatchCount);
        find.Close();

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task HoverQuickFixButton_LocalizesByCulture_And_UsesPlatformShortcut()
    {
        const string source = "int broken = ;";
        string expectedShortcut = ArcPlatformShortcuts.FormatPrimaryShortcut(".");

        // 1. Default (no LocalizationProvider): English fallback, never hardcoded Chinese
        using (var host = new ArcTestHost(width: 720f, height: 320f))
        {
            CodeEditor? editor = null;
            host.Mount(new CodeEditor
            {
                Text = source,
                LanguageId = "csharp",
                OnReady = e => editor = e,
            });
            Assert.NotNull(editor);
            editor!.MarkerService.ChangeOne("test", editor.Model.Uri,
            [
                new MarkerData
                {
                    Severity = MarkerSeverity.Error,
                    Code = "PAR001",
                    Source = "SQL",
                    Message = "Unexpected token",
                    StartLineNumber = 1,
                    StartColumn = 5,
                    EndLineNumber = 1,
                    EndColumn = 11,
                },
            ]);
            await editor.ShowHoverAsync(new EditorPosition(1, 7));
            host.Frame();

            var btn = host.FindBySlot("code-editor-hover-quickfix");
            Assert.NotNull(btn);
            Assert.Equal($"Quick Fix ({expectedShortcut})", CollectText(btn!));
            Assert.Empty(host.Diagnostics);
        }

        // 2. zh-Hans LocalizationProvider: localized Chinese label + platform shortcut
        using (var host = new ArcTestHost(width: 720f, height: 320f))
        {
            var manager = ArcLocalization.CreateManager(
                ArcLocalization.GetCulture("zh-Hans"),
                ArcLocalization.GetCulture("en"),
                typeof(CodeEditor).Assembly);

            CodeEditor? editor = null;
            host.Mount(new LocalizationProvider
            {
                Manager = manager,
                Children =
                [
                    new CodeEditor
                    {
                        Text = source,
                        LanguageId = "csharp",
                        OnReady = e => editor = e,
                    },
                ],
            });
            Assert.NotNull(editor);
            editor!.MarkerService.ChangeOne("test", editor.Model.Uri,
            [
                new MarkerData
                {
                    Severity = MarkerSeverity.Error,
                    Code = "PAR001",
                    Source = "SQL",
                    Message = "Unexpected token",
                    StartLineNumber = 1,
                    StartColumn = 5,
                    EndLineNumber = 1,
                    EndColumn = 11,
                },
            ]);
            await editor.ShowHoverAsync(new EditorPosition(1, 7));
            host.Frame();

            var btn = host.FindBySlot("code-editor-hover-quickfix");
            Assert.NotNull(btn);
            Assert.Equal($"快速修复 ({expectedShortcut})", CollectText(btn!));
            Assert.Empty(host.Diagnostics);
        }
    }

    private static string CollectText(Element element)
    {
        var sb = new System.Text.StringBuilder();
        Collect(element, sb);
        return sb.ToString();

        static void Collect(Element el, System.Text.StringBuilder acc)
        {
            if (el is TextElement t && !string.IsNullOrEmpty(t.Content))
            {
                acc.Append(t.Content);
            }
            for (int i = 0; i < el.Children.Count; i++)
            {
                Collect(el.Children[i], acc);
            }
        }
    }
}
