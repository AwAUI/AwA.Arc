using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Threading;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Parameter Hints (Signature Help) controller &amp; floating overlay (Ctrl+Shift+Space &amp; trigger chars):
/// overload pager (1/N) with ↑/↓ keyboard navigation, bold/accent active parameter highlight, and rich documentation.
/// </summary>
internal sealed class ParameterHintsController : ICodeEditorContribution
{
    public const string Id = "editor.controller.parameterHints";
    internal static readonly RawContextKey<bool> ParameterHintsVisibleKey = new("parameterHintsVisible", false);
    internal static readonly RawContextKey<bool> ParameterHintsMultipleSignaturesKey = new("parameterHintsMultipleSignatures", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new ParameterHintsController(e), EditorContributionInstantiation.BeforeFirstInteraction);

    public static EditorAction TriggerAction { get; } = EditorAction.Create(
        "editor.action.triggerParameterHints", "Trigger Parameter Hints", null,
        static (e, _) => e.GetContribution<ParameterHintsController>(Id)?.TriggerAsync(SignatureHelpTriggerKind.Invoke, null) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.Space));

    public static EditorCommand CloseCommand { get; } = EditorCommand.Create(
        "closeParameterHints", ParameterHintsVisibleKey,
        static (e, _) => e.GetContribution<ParameterHintsController>(Id)?.Hide(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 18 });

    public static EditorCommand PrevOverloadCommand { get; } = EditorCommand.Create(
        "showPrevParameterHint",
        ContextKeyExpr.And(ParameterHintsVisibleKey, ParameterHintsMultipleSignaturesKey),
        static (e, _) => e.GetContribution<ParameterHintsController>(Id)?.CycleOverload(-1),
        new EditorKeybinding((int)KeyCode.UpArrow) { Weight = KeybindingWeight.EditorContrib + 18 });

    public static EditorCommand NextOverloadCommand { get; } = EditorCommand.Create(
        "showNextParameterHint",
        ContextKeyExpr.And(ParameterHintsVisibleKey, ParameterHintsMultipleSignaturesKey),
        static (e, _) => e.GetContribution<ParameterHintsController>(Id)?.CycleOverload(1),
        new EditorKeybinding((int)KeyCode.DownArrow) { Weight = KeybindingWeight.EditorContrib + 18 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private readonly IContextKey<bool> _multipleSignaturesKey;
    private IDispatcher? _uiDispatcher;
    private CancellationTokenSource? _cts;
    private long _requestGeneration;
    private bool _disposed;
    private SignatureHelp? _active;
    private int _activeSignature;
    private bool _isOpen;

    private ParameterHintsController(CodeEditor editor)
    {
        _editor = editor;
        CaptureUiDispatcher();
        _visibleKey = ParameterHintsVisibleKey.BindTo(editor.ContextKeyService);
        _multipleSignaturesKey = ParameterHintsMultipleSignaturesKey.BindTo(editor.ContextKeyService);
        _editor.DidType += OnDidType;
        _editor.DidChangeTheme += OnThemeChanged;
    }

    public bool IsOpen => _isOpen;
    public SignatureHelp? ActiveSignatureHelp => _active;
    internal int ActiveSignatureIndex => _activeSignature;

    private void CaptureUiDispatcher()
    {
        var resolved = _editor.Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
        if (resolved is not null) _uiDispatcher = resolved;
        else _uiDispatcher ??= Reactive.DefaultDispatcher;
    }

    private void CancelAndDisposeCurrentRequest()
    {
        var previous = Interlocked.Exchange(ref _cts, null);
        if (previous is null) return;
        try { previous.Cancel(); }
        catch (ObjectDisposedException) { }
        finally { previous.Dispose(); }
    }

    public async Task TriggerAsync(SignatureHelpTriggerKind kind, string? triggerChar)
    {
        if (_disposed || _editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        CaptureUiDispatcher();

        var model = _editor.Model;
        var providers = _editor.LanguageFeatures.SignatureHelpProvider.Ordered(model);
        if (providers.Count == 0)
        {
            Hide();
            return;
        }

        var requestGen = Interlocked.Increment(ref _requestGeneration);
        var requestCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _cts, requestCts);
        if (previousCts is not null)
        {
            try { previousCts.Cancel(); }
            catch (ObjectDisposedException) { }
            finally { previousCts.Dispose(); }
        }
        var ct = requestCts.Token;
        var ctx = new SignatureHelpContext(kind, _isOpen) { TriggerCharacter = triggerChar, ActiveSignatureHelp = _active };

        SignatureHelp? found = null;
        foreach (var provider in providers)
        {
            if (_disposed || ct.IsCancellationRequested || Volatile.Read(ref _requestGeneration) != requestGen)
                return;
            try
            {
                var res = await provider.ProvideSignatureHelp(model, pos, ct, ctx).ConfigureAwait(false);
                if (ct.IsCancellationRequested) return;
                if (res is { Value.Signatures.Count: > 0 })
                {
                    found = res.Value;
                    break;
                }
            }
            catch (OperationCanceledException) { return; }
            catch { }
        }

        if (_disposed
            || ct.IsCancellationRequested
            || Volatile.Read(ref _requestGeneration) != requestGen
            || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
            || model.IsDisposed())
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_disposed
                || ct.IsCancellationRequested
                || Volatile.Read(ref _requestGeneration) != requestGen
                || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
                || model.IsDisposed())
            {
                return;
            }
            if (found is null)
            {
                Hide();
                return;
            }
            _active = found;
            _activeSignature = Math.Clamp(found.ActiveSignature, 0, found.Signatures.Count - 1);
            _isOpen = true;
            _visibleKey.Set(true);
            _multipleSignaturesKey.Set(found.Signatures.Count > 1);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    public void CycleOverload(int delta)
    {
        if (!_isOpen || _active is null || _active.Signatures.Count <= 1) return;
        _activeSignature = (_activeSignature + delta + _active.Signatures.Count) % _active.Signatures.Count;
        _editor.InvalidateOverlays();
    }

    public void Hide()
    {
        Interlocked.Increment(ref _requestGeneration);
        CancelAndDisposeCurrentRequest();
        if (!_isOpen) return;
        _isOpen = false;
        _active = null;
        _activeSignature = 0;
        _visibleKey.Set(false);
        _multipleSignaturesKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private void OnDidType(string text)
    {
        CaptureUiDispatcher();
        if (string.IsNullOrEmpty(text) || _editor.Model.IsDisposed()) return;
        var ch = text[^1].ToString();
        if (ch == ")" && _isOpen)
        {
            Hide();
            return;
        }
        var providers = _editor.LanguageFeatures.SignatureHelpProvider.Ordered(_editor.Model);
        if (providers.Any(p => (p.SignatureHelpTriggerCharacters?.Contains(ch, StringComparer.Ordinal) == true)
            || (_isOpen && p.SignatureHelpRetriggerCharacters?.Contains(ch, StringComparer.Ordinal) == true)))
        {
            _ = TriggerAsync(SignatureHelpTriggerKind.TriggerCharacter, ch);
        }
    }

    private void OnThemeChanged(object? _)
    {
        if (_isOpen) _editor.InvalidateOverlays();
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _active is null || _active.Signatures.Count == 0 || _editor.ViewModel is not { } vm) return null;

        var surface = _editor.Surface;
        var palette = surface.Palette;
        var pos = _editor.GetPosition() ?? new TextPosition(1, 1);
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var maxCardW = Math.Min(460.0, Math.Max(240.0, surface.ViewportWidth - 16.0));
        var x = Math.Clamp(surface.GetX(vPos.LineNumber, vPos.Column), 8.0, Math.Max(8.0, surface.ViewportWidth - maxCardW - 8.0));

        var lineY = surface.GetY(vPos.LineNumber);
        var lineBottom = lineY + surface.LineHeight;
        var vpH = Math.Max(120.0, surface.ViewportHeight);
        var spaceAbove = Math.Max(0.0, lineY - 4.0);
        var spaceBelow = Math.Max(0.0, vpH - lineBottom - 4.0);
        var placeAbove = spaceAbove >= 64.0 || (spaceAbove >= spaceBelow && spaceAbove >= 40.0);
        var maxCardH = Math.Clamp(placeAbove ? spaceAbove - 4.0 : spaceBelow - 4.0, 48.0, 220.0);

        var verticalCss = placeAbove
            ? string.Create(CultureInfo.InvariantCulture, $"bottom:{Math.Max(4.0, vpH - lineY + 4.0):0.#}px;")
            : string.Create(CultureInfo.InvariantCulture, $"top:{Math.Max(4.0, lineBottom + 4.0):0.#}px;");

        var isDark = palette.IsDark;
        var fontCss = FormatMonoFontFamily(_editor.EffectiveFontFamilies);
        var cardSurfaceCss = isDark
            ? "background-color:#252526;border:1px solid #454545;border-radius:4px;box-shadow:0 4px 16px rgba(0,0,0,0.48);color:#CCCCCC;"
            : "background-color:#F3F3F3;border:1px solid #C8C8C8;border-radius:4px;box-shadow:0 4px 12px rgba(0,0,0,0.16);color:#1F1F1F;";
        var sigTextColor = isDark ? "#D4D4D4" : "#1F1F1F";
        var activeParamColor = isDark ? "#3794FF" : "#0066BF";
        var mutedColor = isDark ? "#9D9D9D" : "#616161";
        var dividerColor = isDark ? "#3C3C3C" : "#D4D4D4";

        var sig = _active.Signatures[_activeSignature];
        var paramIdx = sig.ActiveParameter ?? _active.ActiveParameter;
        var sigNodes = BuildHighlightedSignature(sig, paramIdx, fontCss, sigTextColor, activeParamColor);

        var headerChildren = new NodeList(2);
        if (_active.Signatures.Count > 1)
        {
            var prevBtn = new UIButton
            {
                Style = $"background:transparent;border:none;padding:0 3px;margin:0;color:{mutedColor};font-size:11px;cursor:pointer;",
                OnClick = _ => CycleOverload(-1),
                Children = [new UIText("↑")],
            };
            prevBtn.Attributes["data-slot"] = "code-editor-parameter-hints-prev";

            var nextBtn = new UIButton
            {
                Style = $"background:transparent;border:none;padding:0 3px;margin:0;color:{mutedColor};font-size:11px;cursor:pointer;",
                OnClick = _ => CycleOverload(1),
                Children = [new UIText("↓")],
            };
            nextBtn.Attributes["data-slot"] = "code-editor-parameter-hints-next";

            var pager = new Div
            {
                Style = $"display:flex;flex-direction:row;align-items:center;gap:2px;margin-right:8px;padding-right:8px;border-right:1px solid {dividerColor};color:{mutedColor};font-size:11px;flex-shrink:0;",
                Children =
                [
                    prevBtn,
                    new UIText($"{_activeSignature + 1}/{_active.Signatures.Count}") { Style = $"color:{mutedColor};font-size:11px;" },
                    nextBtn,
                ],
            };
            pager.Attributes["data-slot"] = "code-editor-parameter-hints-pager";
            headerChildren.Add(pager);
        }

        headerChildren.Add(new Div
        {
            Style = $"display:flex;flex-direction:row;flex-wrap:wrap;align-items:baseline;font-family:{fontCss};font-size:12px;line-height:17px;color:{sigTextColor};",
            Children = sigNodes,
        });

        var body = new NodeList(3)
        {
            new Div
            {
                Style = "display:flex;flex-direction:row;align-items:flex-start;",
                Children = headerChildren,
            },
        };

        string? docText = null;
        if (paramIdx >= 0 && paramIdx < sig.Parameters.Count && sig.Parameters[paramIdx].Documentation is { } pDoc && !string.IsNullOrWhiteSpace(pDoc.Content))
        {
            docText = pDoc.Content.Trim();
        }
        else if (sig.Documentation is { } sDoc && !string.IsNullOrWhiteSpace(sDoc.Content))
        {
            docText = sDoc.Content.Trim();
        }

        if (!string.IsNullOrEmpty(docText))
        {
            var docNode = new Div
            {
                Style = $"margin-top:6px;padding-top:6px;border-top:1px solid {dividerColor};color:{(isDark ? "#CCCCCC" : "#333333")};font-size:12px;line-height:17px;white-space:pre-wrap;word-break:break-word;",
                Children = [new UIText(docText) { Style = $"color:{(isDark ? "#CCCCCC" : "#333333")};font-size:12px;line-height:17px;white-space:pre-wrap;word-break:break-word;" }],
            };
            docNode.Attributes["data-slot"] = "code-editor-parameter-hints-doc";
            body.Add(docNode);
        }

        var overlayStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"position:absolute;left:{x:0.#}px;{verticalCss}z-index:49;max-width:{maxCardW:0.#}px;max-height:{maxCardH:0.#}px;overflow-y:auto;padding:7px 10px;display:flex;flex-direction:column;{cardSurfaceCss}");

        var overlay = new Div
        {
            Style = overlayStyle,
            OnPointerDown = e => e.StopPropagation(),
            Children = body,
        };
        overlay.Attributes["data-slot"] = "code-editor-parameter-hints";
        overlay.Attributes["data-placement"] = placeAbove ? "above" : "below";
        return overlay;
    }

    private static NodeList BuildHighlightedSignature(
        SignatureInformation sig,
        int paramIdx,
        string fontCss,
        string normalColor,
        string activeColor)
    {
        var label = sig.Label;
        var baseStyle = $"font-family:{fontCss};font-size:12px;line-height:17px;color:{normalColor};white-space:pre-wrap;";
        var activeStyle = $"font-family:{fontCss};font-size:12px;line-height:17px;font-weight:700;color:{activeColor};text-decoration:underline;white-space:pre-wrap;";

        if (paramIdx >= 0 && paramIdx < sig.Parameters.Count)
        {
            var p = sig.Parameters[paramIdx];
            int start = -1, end = -1;
            if (p.LabelOffsets is { } off)
            {
                start = Math.Clamp(off.Start, 0, label.Length);
                end = Math.Clamp(off.End, start, label.Length);
            }
            else if (!string.IsNullOrEmpty(p.Label))
            {
                var idx = label.IndexOf(p.Label, StringComparison.Ordinal);
                if (idx >= 0) { start = idx; end = idx + p.Label.Length; }
            }
            if (start >= 0 && end > start)
            {
                var activeSpan = new UIText(label[start..end]) { Style = activeStyle };
                activeSpan.Attributes["data-slot"] = "code-editor-parameter-hints-active-param";
                var nodes = new NodeList(3);
                if (start > 0) nodes.Add(new UIText(label[..start]) { Style = baseStyle });
                nodes.Add(activeSpan);
                if (end < label.Length) nodes.Add(new UIText(label[end..]) { Style = baseStyle });
                return nodes;
            }
        }
        return [new UIText(label) { Style = baseStyle }];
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

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _editor.DidType -= OnDidType;
        _editor.DidChangeTheme -= OnThemeChanged;
        Hide();
        _visibleKey.Reset();
        _multipleSignaturesKey.Reset();
    }
}
