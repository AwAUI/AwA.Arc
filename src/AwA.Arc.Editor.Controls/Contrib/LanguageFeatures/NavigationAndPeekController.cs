using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco GoTo Symbol + Peek View controller: Go to Definition (F12 / Cmd+Click / Ctrl+Click), Declaration,
/// Type Definition, Implementation, Cmd/Ctrl+Hover blue link underline, cross-file host navigation hooks,
/// and Find/Peek References (Shift+F12 / Alt+F12) with an inline interactive Peek panel.
/// </summary>
internal sealed class NavigationAndPeekController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.gotoController";
    private const string GoToHoverLinkClass = "arc-goto-hover-link";
    internal static readonly RawContextKey<bool> PeekVisibleKey = new("referenceSearchVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new NavigationAndPeekController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction RevealDefinitionAction { get; } = EditorAction.Create(
        "editor.action.revealDefinition", "Go to Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDefinitionAsync(peek: false) ?? Task.CompletedTask,
        new EditorKeybinding((int)KeyCode.F12));

    public static EditorAction PeekDefinitionAction { get; } = EditorAction.Create(
        "editor.action.peekDefinition", "Peek Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDefinitionAsync(peek: true) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.F12));

    public static EditorAction GoToDeclarationAction { get; } = EditorAction.Create(
        "editor.action.revealDeclaration", "Go to Declaration", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToDeclarationAsync() ?? Task.CompletedTask);

    public static EditorAction GoToTypeDefinitionAction { get; } = EditorAction.Create(
        "editor.action.goToTypeDefinition", "Go to Type Definition", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToTypeDefinitionAsync() ?? Task.CompletedTask);

    public static EditorAction GoToImplementationAction { get; } = EditorAction.Create(
        "editor.action.goToImplementation", "Go to Implementation", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.GoToImplementationAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.F12));

    public static EditorAction ReferenceSearchAction { get; } = EditorAction.Create(
        "editor.action.referenceSearch.trigger", "Peek References", null,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.FindReferencesAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Shift | (int)KeyCode.F12));

    public static EditorCommand ClosePeekCommand { get; } = EditorCommand.Create(
        "closeReferenceSearch", PeekVisibleKey,
        static (e, _) => e.GetContribution<NavigationAndPeekController>(Id)?.ClosePeek(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 20 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _peekVisibleKey;
    private readonly IDisposable _hoverLinkStyleReg;
    private IDispatcher? _uiDispatcher;
    private string _peekTitle = string.Empty;
    private List<LocationLink> _peekLocations = [];
    private int _selectedIndex;
    private bool _isOpen;
    private string[] _hoverLinkDecorationIds = [];
    private TextRange? _hoverLinkRange;
    private TextPosition? _lastHoverPos;
    private CodeEditorMouseTargetType _lastHoverTargetType = CodeEditorMouseTargetType.Unknown;

    private NavigationAndPeekController(CodeEditor editor)
    {
        _editor = editor;
        CaptureUiDispatcher();
        _peekVisibleKey = PeekVisibleKey.BindTo(editor.ContextKeyService);
        _hoverLinkStyleReg = editor.DecorationStyles.Register(GoToHoverLinkClass, new CodeEditorDecorationStyle
        {
            Underline = DecorationUnderlineKind.Solid,
            UnderlineBrush = CodeEditorThemeColor.Link,
        });
        _editor.MouseMove += OnMouseMove;
        _editor.MouseDown += OnMouseDown;
        _editor.MouseLeave += OnMouseLeave;
        _editor.EditorKeyDown += OnKeyDown;
        _editor.EditorKeyUp += OnKeyUp;
        _editor.DidScrollChange += OnScrollChanged;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.DidChangeTextFocus += OnFocusChanged;
        _editor.DidChangeTheme += OnThemeChanged;
    }

    public bool IsPeekOpen => _isOpen;
    public IReadOnlyList<LocationLink> PeekLocations => _peekLocations;
    internal int SelectedIndex => _selectedIndex;
    internal TextRange? ActiveHoverLinkRange => _hoverLinkRange;

    public async Task GoToDefinitionAsync(bool peek)
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DefinitionProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Definitions", pos, results, forcePeek: peek).ConfigureAwait(false);
    }

    public async Task GoToDeclarationAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.DeclarationProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideDeclaration(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Declarations", pos, results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task GoToTypeDefinitionAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.TypeDefinitionProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideTypeDefinition(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Type Definitions", pos, results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task GoToImplementationAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        foreach (var p in _editor.LanguageFeatures.ImplementationProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideImplementation(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r);
            }
            catch
            {
            }
        }
        await HandleLocationsAsync("Implementations", pos, results, forcePeek: false).ConfigureAwait(false);
    }

    public async Task FindReferencesAsync()
    {
        CaptureUiDispatcher();
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var results = new List<LocationLink>();
        var ctx = new ReferenceContext(IncludeDeclaration: true);
        foreach (var p in _editor.LanguageFeatures.ReferenceProvider.Ordered(_editor.Model))
        {
            try
            {
                var r = await p.ProvideReferences(_editor.Model, pos, ctx, CancellationToken.None).ConfigureAwait(false);
                if (r is not null) results.AddRange(r.Select(static l => (LocationLink)l));
            }
            catch
            {
            }
        }

        if (results.Count > 0 && _editor.OnShowReferences is { } onShowRefs)
        {
            var publicResults = new CodeEditorLocationLink[results.Count];
            for (var i = 0; i < results.Count; i++)
            {
                publicResults[i] = ToPublicLocationLink(results[i]);
            }
            try
            {
                await InvokeOnUiAsync(() => onShowRefs("References", publicResults)).ConfigureAwait(false);
            }
            catch
            {
            }
        }

        await HandleLocationsAsync("References", pos, results, forcePeek: true).ConfigureAwait(false);
    }

    public void SelectIndex(int index)
    {
        if (!_isOpen || index < 0 || index >= _peekLocations.Count || index == _selectedIndex) return;
        _selectedIndex = index;
        _editor.InvalidateOverlays();
    }

    private void MoveSelection(int delta)
    {
        if (!_isOpen || _peekLocations.Count <= 1) return;
        var next = (_selectedIndex + delta) % _peekLocations.Count;
        if (next < 0) next += _peekLocations.Count;
        SelectIndex(next);
    }

    public void JumpTo(int index)
    {
        if (index < 0 || index >= _peekLocations.Count) return;
        var loc = _peekLocations[index];
        if (_editor.OnNavigateLocation is not null)
        {
            _ = NavigateToLocationAsync(loc);
            return;
        }
        ApplyLocalNavigation(loc);
    }

    public void ClosePeek()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _peekLocations.Clear();
        _peekVisibleKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private async Task HandleLocationsAsync(string title, TextPosition anchorPos, List<LocationLink> locations, bool forcePeek)
    {
        if (locations.Count == 0) return;

        if (locations.Count > 1)
        {
            var deduped = new List<LocationLink>(locations.Count);
            var seen = new HashSet<(string Uri, int StartLine, int StartCol)>();
            for (var i = 0; i < locations.Count; i++)
            {
                var loc = locations[i];
                var sel = loc.TargetSelectionRange ?? loc.Range;
                var uriKey = loc.Uri is null ? string.Empty : (loc.Uri.IsAbsoluteUri ? loc.Uri.AbsoluteUri : loc.Uri.OriginalString);
                if (seen.Add((uriKey, sel.StartLineNumber, sel.StartColumn)))
                {
                    deduped.Add(loc);
                }
            }
            locations = deduped;
            if (locations.Count == 0) return;
        }

        if (!forcePeek && locations.Count == 1)
        {
            await NavigateToLocationAsync(locations[0]).ConfigureAwait(false);
            return;
        }

        if (_editor.OnPeekLocations is { } onPeek)
        {
            var publicResults = new CodeEditorLocationLink[locations.Count];
            for (var i = 0; i < locations.Count; i++)
            {
                publicResults[i] = ToPublicLocationLink(locations[i]);
            }

            bool handled;
            try
            {
                handled = await InvokeOnUiAsync(() => onPeek(title, anchorPos, publicResults)).ConfigureAwait(false);
            }
            catch
            {
                handled = false;
            }

            if (handled)
            {
                RunOnUi(ClosePeek);
                return;
            }
        }

        RunOnUi(() =>
        {
            if (_editor.Model.IsDisposed()) return;
            _peekTitle = $"{title} ({locations.Count})";
            _peekLocations = locations;
            _selectedIndex = 0;
            _isOpen = true;
            _peekVisibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    private async Task NavigateToLocationAsync(LocationLink loc)
    {
        if (_editor.OnNavigateLocation is { } handler)
        {
            bool handled;
            try
            {
                var publicLink = ToPublicLocationLink(loc);
                handled = await InvokeOnUiAsync(() => handler(publicLink)).ConfigureAwait(false);
            }
            catch
            {
                handled = false;
            }

            if (handled)
            {
                RunOnUi(ClosePeek);
                return;
            }
        }

        RunOnUi(() => ApplyLocalNavigation(loc));
    }

    private void ApplyLocalNavigation(LocationLink loc)
    {
        if (!_editor.Model.IsDisposed() && loc.Uri == _editor.Model.Uri)
        {
            var target = loc.TargetSelectionRange ?? loc.Range;
            _editor.SetSelections(
                [new TextSelection(target.StartLineNumber, target.StartColumn, target.EndLineNumber, target.EndColumn)],
                "goto",
                CursorChangeReason.Explicit);
            _editor.RevealRangeInCenter(target);
        }
        ClosePeek();
    }

    private static CodeEditorLocationLink ToPublicLocationLink(LocationLink loc) =>
        new(loc.Uri, loc.Range, loc.OriginSelectionRange, loc.TargetSelectionRange);

    private static bool IsGoToModifierHeld(KeyModifiers mods)
    {
        if ((mods & KeyModifiers.Alt) != 0) return false;
        return OperatingSystem.IsMacOS()
            ? (mods & KeyModifiers.Meta) != 0
            : (mods & KeyModifiers.Control) != 0;
    }

    private static bool IsGoToModifierKey(KeyEvent e)
    {
        var code = CodeEditorKeys.ToKeyCode(e);
        return OperatingSystem.IsMacOS() ? code == KeyCode.Meta : code == KeyCode.Ctrl;
    }

    private void OnMouseMove(CodeEditorMouseEvent e)
    {
        CaptureUiDispatcher();
        _lastHoverTargetType = e.Target.Type;
        _lastHoverPos = e.Target.Position;
        if (IsGoToModifierHeld(e.Event.Modifiers)
            && e.Target.Type == CodeEditorMouseTargetType.ContentText
            && e.Target.Position is { } pos)
        {
            UpdateHoverLink(pos);
        }
        else
        {
            ClearHoverLink();
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent e)
    {
        CaptureUiDispatcher();
        ClearHoverLink();
        if (e.Handled) return;
        if (!IsGoToModifierHeld(e.Event.Modifiers) || (e.Event.Modifiers & KeyModifiers.Shift) != 0) return;
        if (e.Event.PointerType == PointerType.Mouse && e.Event.Button != PointerButtons.None && e.Event.Button != PointerButtons.Left) return;
        if (e.Target.Type != CodeEditorMouseTargetType.ContentText || e.Target.Position is not { } pos) return;
        if (_editor.Model.IsDisposed() || !_editor.LanguageFeatures.DefinitionProvider.Has(_editor.Model)) return;

        e.Handled = true;
        e.Event.StopPropagation();
        _editor.SetSelections([new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column)], "mouse", CursorChangeReason.Explicit);
        _ = GoToDefinitionAsync(peek: false);
    }

    private void OnMouseLeave(PointerEvent _)
    {
        _lastHoverPos = null;
        _lastHoverTargetType = CodeEditorMouseTargetType.Unknown;
        ClearHoverLink();
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (_lastHoverTargetType == CodeEditorMouseTargetType.ContentText
            && _lastHoverPos is { } pos
            && (IsGoToModifierHeld(e.Modifiers) || IsGoToModifierKey(e))
            && (e.Modifiers & KeyModifiers.Alt) == 0)
        {
            UpdateHoverLink(pos);
        }
    }

    private void OnKeyUp(KeyEvent e)
    {
        if (!IsGoToModifierHeld(e.Modifiers) || IsGoToModifierKey(e))
        {
            ClearHoverLink();
        }
    }

    private void OnScrollChanged(AwA.Arc.Editor.ViewModel.ScrollChangedEvent _) => ClearHoverLink();
    private void OnContentChanged(ModelContentChangedEvent _) => ClearHoverLink();
    private void OnFocusChanged(bool focused) { if (!focused) ClearHoverLink(); }
    private void OnThemeChanged(object? _) { if (_isOpen) _editor.InvalidateOverlays(); }

    private void UpdateHoverLink(TextPosition pos)
    {
        if (_editor.Model.IsDisposed() || !_editor.LanguageFeatures.DefinitionProvider.Has(_editor.Model))
        {
            ClearHoverLink();
            return;
        }

        if (WorkspaceEditApplier.GetWordAt(_editor.Model, pos) is not { Word.Length: > 0 } word)
        {
            ClearHoverLink();
            return;
        }

        var range = new TextRange(pos.LineNumber, word.StartColumn, pos.LineNumber, word.EndColumn);
        if (_hoverLinkRange == range && _hoverLinkDecorationIds.Length > 0) return;

        _hoverLinkRange = range;
        _hoverLinkDecorationIds = [.. _editor.Model.DeltaDecorations(
            _hoverLinkDecorationIds,
            [new ModelDeltaDecoration(range, new ModelDecorationOptions("goto-hover-link") { ClassName = GoToHoverLinkClass })])];
        _editor.SetHoverPointerCursor(true);
    }

    private void ClearHoverLink()
    {
        if (_hoverLinkRange is null && _hoverLinkDecorationIds.Length == 0) return;
        _hoverLinkRange = null;
        if (_hoverLinkDecorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_hoverLinkDecorationIds, []);
            _hoverLinkDecorationIds = [];
        }
        _editor.SetHoverPointerCursor(false);
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _peekLocations.Count == 0 || _editor.Model.IsDisposed()) return null;

        var selectedIdx = Math.Clamp(_selectedIndex, 0, _peekLocations.Count - 1);
        var selectedLoc = _peekLocations[selectedIdx];
        var surface = _editor.Surface;
        var isDark = surface.Palette.IsDark;
        var fontCss = FormatMonoFontFamily(_editor.EffectiveFontFamilies);

        var accentHex = isDark ? "#3794FF" : "#007ACC";
        var borderHex = isDark ? "#3C3C3C" : "#C8C8C8";
        var headerBg = isDark ? "#252526" : "#F3F3F3";
        var previewBg = isDark ? "#1E1E1E" : "#FFFFFF";
        var listBg = isDark ? "#252526" : "#F3F3F3";
        var fgHex = isDark ? "#E6E6E6" : "#1F1F1F";
        var codeFgHex = isDark ? "#D4D4D4" : "#1E1E1E";
        var mutedHex = isDark ? "#9D9D9D" : "#616161";
        var lineNumHex = isDark ? "#6E7681" : "#6E7681";
        var highlightBg = isDark ? "rgba(55,148,255,0.20)" : "rgba(0,122,204,0.14)";
        var selectedRowBg = isDark ? "#04395E" : "#CCE8FF";
        var selectedRowFg = isDark ? "#FFFFFF" : "#111111";
        var badgeBg = isDark ? "#3C3C3C" : "#DFDFDF";
        var badgeFg = isDark ? "#CCCCCC" : "#333333";
        var hoverRowClass = isDark ? "hover:bg-[#2A2D2E]" : "hover:bg-[#E8E8E8]";

        var rightInset = surface.MinimapWidth + surface.OverviewWidth + 12.0;
        var availableW = Math.Max(320.0, surface.ViewportWidth - rightInset - 16.0);
        var panelHeight = Math.Clamp(surface.ViewportHeight * 0.55, 168.0, 260.0);
        var listPaneW = Math.Clamp(availableW * 0.34, 170.0, 280.0);

        // Build left pane: code snippet preview around selected line
        var previewChildren = new NodeList();
        var selectedRange = selectedLoc.TargetSelectionRange ?? selectedLoc.Range;
        var selectedFileName = ExtractFileName(selectedLoc.Uri);
        var selectedDirPath = ExtractDirectoryPath(selectedLoc.Uri);

        if (selectedLoc.Uri == _editor.Model.Uri)
        {
            var totalLines = Math.Max(1, _editor.Model.GetLineCount());
            var targetLine = Math.Clamp(selectedRange.StartLineNumber, 1, totalLines);
            var startLine = Math.Max(1, targetLine - 3);
            var endLine = Math.Min(totalLines, targetLine + 5);

            for (var ln = startLine; ln <= endLine; ln++)
            {
                var isTarget = ln == targetLine;
                var lineText = _editor.Model.GetLineContent(ln);
                var rowBg = isTarget ? $"background-color:{highlightBg};border-left:2px solid {accentHex};" : "border-left:2px solid transparent;";
                var capturedIdx = selectedIdx;
                var snippetRow = new Div
                {
                    Key = $"pk-prev-{ln}",
                    Style = $"display:flex;flex-direction:row;align-items:baseline;padding:1px 8px 1px 4px;min-height:18px;cursor:pointer;{rowBg}",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        JumpTo(capturedIdx);
                    },
                    Children =
                    [
                        new UIText(ln.ToString(CultureInfo.InvariantCulture))
                        {
                            Style = $"width:38px;flex-shrink:0;text-align:right;padding-right:10px;color:{(isTarget ? fgHex : lineNumHex)};font-family:{fontCss};font-size:11.5px;line-height:17px;user-select:none;",
                        },
                        new UIText(lineText.Length == 0 ? " " : lineText)
                        {
                            Style = $"flex:1;min-width:0;color:{codeFgHex};font-family:{fontCss};font-size:12px;line-height:17px;white-space:pre;",
                        },
                    ],
                };
                if (isTarget)
                {
                    snippetRow.Attributes["data-slot"] = "code-editor-peek-preview-active-line";
                }
                previewChildren.Add(snippetRow);
            }
        }
        else
        {
            var capturedIdx = selectedIdx;
            var openTargetBtn = new UIButton
            {
                Style = $"align-self:flex-start;margin-top:6px;padding:4px 10px;border-radius:3px;border:1px solid {accentHex};background-color:{highlightBg};color:{fgHex};font-size:11.5px;cursor:pointer;",
                OnClick = e =>
                {
                    e.StopPropagation();
                    JumpTo(capturedIdx);
                },
                Children = [new UIText($"Open {selectedFileName}:{selectedRange.StartLineNumber}")],
            };
            openTargetBtn.Attributes["data-slot"] = "code-editor-peek-open-external";

            previewChildren.Add(new Div
            {
                Style = "display:flex;flex-direction:column;gap:4px;padding:12px 14px;",
                Children =
                [
                    new UIText(selectedFileName)
                    {
                        Style = $"color:{fgHex};font-size:12.5px;font-weight:600;line-height:18px;",
                    },
                    new UIText(selectedLoc.Uri.AbsolutePath)
                    {
                        Style = $"color:{mutedHex};font-family:{fontCss};font-size:11px;line-height:16px;overflow-wrap:anywhere;word-break:break-word;",
                    },
                    new UIText(string.Create(CultureInfo.InvariantCulture, $"Line {selectedRange.StartLineNumber}, Column {selectedRange.StartColumn}"))
                    {
                        Style = $"color:{accentHex};font-family:{fontCss};font-size:11.5px;line-height:17px;",
                    },
                    openTargetBtn,
                ],
            });
        }

        var previewPane = new Div
        {
            Style = $"flex:1;min-width:0;height:100%;background-color:{previewBg};overflow-y:auto;overflow-x:auto;padding:4px 0;",
            Children = previewChildren,
        };
        previewPane.Attributes["data-slot"] = "code-editor-peek-preview";

        // Group locations by file URI preserving first-seen order
        var groupOrder = new List<Uri>();
        var groups = new Dictionary<Uri, List<int>>();
        for (var i = 0; i < _peekLocations.Count; i++)
        {
            var uri = _peekLocations[i].Uri;
            if (!groups.TryGetValue(uri, out var indices))
            {
                indices = [];
                groups[uri] = indices;
                groupOrder.Add(uri);
            }
            indices.Add(i);
        }

        // Build right pane: file-grouped list with count badges
        var listChildren = new NodeList(_peekLocations.Count + groupOrder.Count);
        for (var g = 0; g < groupOrder.Count; g++)
        {
            var groupUri = groupOrder[g];
            var indices = groups[groupUri];
            var fileName = ExtractFileName(groupUri);

            var countBadge = new UIText(indices.Count.ToString(CultureInfo.InvariantCulture))
            {
                Style = $"flex-shrink:0;padding:0 6px;border-radius:9px;background-color:{badgeBg};color:{badgeFg};font-size:10.5px;line-height:16px;font-weight:600;",
            };
            countBadge.Attributes["data-slot"] = "code-editor-peek-count-badge";

            var fileGroupHeader = new Div
            {
                Key = $"pk-grp-{g}",
                Style = $"display:flex;flex-direction:row;align-items:center;justify-content:space-between;gap:6px;padding:4px 8px;margin-top:{(g == 0 ? 0 : 4)}px;",
                Children =
                [
                    new UIText(fileName)
                    {
                        Style = $"flex:1;min-width:0;color:{fgHex};font-size:11.5px;font-weight:600;line-height:16px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;",
                    },
                    countBadge,
                ],
            };
            fileGroupHeader.Attributes["data-slot"] = "code-editor-peek-file-group";
            listChildren.Add(fileGroupHeader);

            for (var k = 0; k < indices.Count; k++)
            {
                var idx = indices[k];
                var loc = _peekLocations[idx];
                var locRange = loc.TargetSelectionRange ?? loc.Range;
                var isSelected = idx == selectedIdx;
                var lineNo = Math.Clamp(locRange.StartLineNumber, 1, Math.Max(1, _editor.Model.GetLineCount()));
                var snippet = loc.Uri == _editor.Model.Uri
                    ? _editor.Model.GetLineContent(lineNo).Trim()
                    : ExtractDirectoryPath(loc.Uri);
                if (string.IsNullOrEmpty(snippet))
                {
                    snippet = string.Create(CultureInfo.InvariantCulture, $"Line {locRange.StartLineNumber}");
                }

                var itemBtn = new UIButton
                {
                    Key = $"pk-{idx}",
                    Class = isSelected ? null : hoverRowClass,
                    Style = $"width:100%;display:flex;flex-direction:row;align-items:center;justify-content:flex-start;gap:6px;padding:3px 8px 3px 16px;margin:0;border:none;border-radius:0;text-align:left;cursor:pointer;background-color:{(isSelected ? selectedRowBg : "transparent")};color:{(isSelected ? selectedRowFg : codeFgHex)};",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        if (idx == _selectedIndex) JumpTo(idx);
                        else SelectIndex(idx);
                    },
                    Children =
                    [
                        new UIText(string.Create(CultureInfo.InvariantCulture, $"L{locRange.StartLineNumber}:{locRange.StartColumn}"))
                        {
                            Style = $"flex-shrink:0;width:46px;font-family:{fontCss};font-size:10.5px;line-height:16px;color:{(isSelected ? selectedRowFg : accentHex)};",
                        },
                        new UIText(snippet)
                        {
                            Style = $"flex:1;min-width:0;font-family:{fontCss};font-size:11px;line-height:16px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;color:{(isSelected ? selectedRowFg : mutedHex)};",
                        },
                    ],
                };
                itemBtn.Attributes["data-slot"] = "code-editor-peek-item";
                listChildren.Add(itemBtn);
            }
        }

        var listPane = new Div
        {
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"width:{listPaneW:0.#}px;flex-shrink:0;height:100%;background-color:{listBg};border-left:1px solid {borderHex};overflow-y:auto;overflow-x:hidden;padding:4px 0;display:flex;flex-direction:column;"),
            Children = listChildren,
        };
        listPane.Attributes["data-slot"] = "code-editor-peek-list";

        var headerBtnStyle = $"background:transparent;border:none;padding:2px 6px;margin:0;color:{mutedHex};font-size:12px;line-height:16px;cursor:pointer;border-radius:3px;";
        var headerLeftChildren = new NodeList(3)
        {
            new UIText(selectedFileName)
            {
                Style = $"color:{fgHex};font-size:12px;font-weight:600;line-height:18px;flex-shrink:0;",
            },
        };
        if (!string.IsNullOrEmpty(selectedDirPath))
        {
            headerLeftChildren.Add(new UIText(selectedDirPath)
            {
                Style = $"color:{mutedHex};font-size:11px;line-height:18px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;min-width:0;",
            });
        }
        headerLeftChildren.Add(new UIText(_peekTitle)
        {
            Style = $"flex-shrink:0;padding:0 6px;border-radius:3px;background-color:{badgeBg};color:{badgeFg};font-size:11px;line-height:16px;",
        });

        var headerBar = new Div
        {
            Style = $"flex-shrink:0;display:flex;flex-direction:row;align-items:center;justify-content:space-between;gap:8px;padding:4px 10px;background-color:{headerBg};border-bottom:1px solid {borderHex};",
            Children =
            [
                new Div
                {
                    Style = "display:flex;flex-direction:row;align-items:center;gap:8px;min-width:0;flex:1;overflow:hidden;",
                    Children = headerLeftChildren,
                },
                new Div
                {
                    Style = "display:flex;flex-direction:row;align-items:center;gap:2px;flex-shrink:0;",
                    Children =
                    [
                        new UIButton
                        {
                            Style = headerBtnStyle,
                            OnClick = e => { e.StopPropagation(); MoveSelection(-1); },
                            Children = [new UIText("↑")],
                        },
                        new UIButton
                        {
                            Style = headerBtnStyle,
                            OnClick = e => { e.StopPropagation(); MoveSelection(1); },
                            Children = [new UIText("↓")],
                        },
                        new UIButton
                        {
                            Style = headerBtnStyle,
                            OnClick = e => { e.StopPropagation(); JumpTo(selectedIdx); },
                            Children = [new UIText("↗")],
                        },
                        new UIButton
                        {
                            Style = headerBtnStyle,
                            OnClick = e => { e.StopPropagation(); ClosePeek(); },
                            Children = [new UIText("×")],
                        },
                    ],
                },
            ],
        };
        headerBar.Attributes["data-slot"] = "code-editor-peek-header";

        var splitBody = new Div
        {
            Style = "flex:1;min-height:0;display:flex;flex-direction:row;overflow:hidden;",
            Children = [previewPane, listPane],
        };

        var rootStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"position:absolute;left:16px;right:{rightInset:0.#}px;bottom:14px;height:{panelHeight:0.#}px;z-index:52;display:flex;flex-direction:column;overflow:hidden;border-radius:4px;border:1px solid {borderHex};border-top:2px solid {accentHex};background-color:{headerBg};box-shadow:0 6px 20px rgba(0,0,0,0.42);");

        var root = new Div
        {
            Style = rootStyle,
            OnPointerDown = e => e.StopPropagation(),
            Children = [headerBar, splitBody],
        };
        root.Attributes["data-slot"] = "code-editor-peek";
        return root;
    }

    private static string ExtractFileName(Uri uri)
    {
        var path = uri.AbsolutePath;
        if (string.IsNullOrEmpty(path)) return uri.ToString();
        var slash = path.LastIndexOf('/');
        return slash >= 0 && slash + 1 < path.Length ? path[(slash + 1)..] : path;
    }

    private static string ExtractDirectoryPath(Uri uri)
    {
        var path = uri.AbsolutePath;
        if (string.IsNullOrEmpty(path)) return string.Empty;
        var slash = path.LastIndexOf('/');
        return slash > 0 ? path[..slash] : string.Empty;
    }

    private static string FormatMonoFontFamily(IReadOnlyList<string> families)
    {
        if (families.Count == 0) return "monospace";
        var sb = new StringBuilder();
        for (var i = 0; i < families.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var f = families[i];
            if (f.Contains(' ')) sb.Append('\'').Append(f).Append('\'');
            else sb.Append(f);
        }
        return sb.ToString();
    }

    private void CaptureUiDispatcher()
    {
        var resolved = _editor.Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
        if (resolved is not null) _uiDispatcher = resolved;
        else _uiDispatcher ??= Reactive.DefaultDispatcher;
    }

    private void RunOnUi(Action action)
    {
        var disp = _editor.Root?.Host?.Dispatcher ?? _uiDispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null)
        {
            if (disp.CheckAccess()) action();
            else disp.Post(action);
        }
        else
        {
            action();
        }
    }

    private Task<TResult> InvokeOnUiAsync<TResult>(Func<Task<TResult>> callback)
    {
        var disp = _editor.Root?.Host?.Dispatcher ?? _uiDispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is null || disp.CheckAccess())
        {
            return callback();
        }

        var tcs = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        disp.Post(() =>
        {
            try
            {
                var task = callback();
                if (task.IsCompleted)
                {
                    if (task.IsFaulted) tcs.TrySetException(task.Exception!.InnerExceptions);
                    else if (task.IsCanceled) tcs.TrySetCanceled();
                    else tcs.TrySetResult(task.Result);
                    return;
                }
                task.ContinueWith(
                    static (t, state) =>
                    {
                        var completion = (TaskCompletionSource<TResult>)state!;
                        if (t.IsFaulted) completion.TrySetException(t.Exception!.InnerExceptions);
                        else if (t.IsCanceled) completion.TrySetCanceled();
                        else completion.TrySetResult(t.Result);
                    },
                    tcs,
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }

    public void Dispose()
    {
        _editor.MouseMove -= OnMouseMove;
        _editor.MouseDown -= OnMouseDown;
        _editor.MouseLeave -= OnMouseLeave;
        _editor.EditorKeyDown -= OnKeyDown;
        _editor.EditorKeyUp -= OnKeyUp;
        _editor.DidScrollChange -= OnScrollChanged;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.DidChangeTextFocus -= OnFocusChanged;
        _editor.DidChangeTheme -= OnThemeChanged;
        ClearHoverLink();
        _hoverLinkStyleReg.Dispose();
        ClosePeek();
        _peekVisibleKey.Reset();
    }
}
