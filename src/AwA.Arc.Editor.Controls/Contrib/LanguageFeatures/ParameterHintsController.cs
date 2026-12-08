using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Parameter Hints (Signature Help) controller &amp; floating overlay (Ctrl+Shift+Space &amp; trigger chars):
/// overload pager (1/N), bold/accent active parameter highlight, and Markdown documentation.
/// </summary>
internal sealed class ParameterHintsController : ICodeEditorContribution
{
    public const string Id = "editor.controller.parameterHints";
    internal static readonly RawContextKey<bool> ParameterHintsVisibleKey = new("parameterHintsVisible", false);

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

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private CancellationTokenSource? _cts;
    private SignatureHelp? _active;
    private int _activeSignature;
    private bool _isOpen;

    private ParameterHintsController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = ParameterHintsVisibleKey.BindTo(editor.ContextKeyService);
        _editor.DidType += OnDidType;
    }

    public bool IsOpen => _isOpen;
    public SignatureHelp? ActiveSignatureHelp => _active;

    public async Task TriggerAsync(SignatureHelpTriggerKind kind, string? triggerChar)
    {
        if (_editor.GetPosition() is not { } pos) return;
        var providers = _editor.LanguageFeatures.SignatureHelpProvider.Ordered(_editor.Model);
        if (providers.Count == 0) { Hide(); return; }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var ctx = new SignatureHelpContext(kind, _isOpen) { TriggerCharacter = triggerChar, ActiveSignatureHelp = _active };

        SignatureHelp? found = null;
        foreach (var provider in providers)
        {
            try
            {
                var res = await provider.ProvideSignatureHelp(_editor.Model, pos, ct, ctx).ConfigureAwait(false);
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

        if (ct.IsCancellationRequested) return;
        RunOnUi(() =>
        {
            if (found is null) { Hide(); return; }
            _active = found;
            _activeSignature = Math.Clamp(found.ActiveSignature, 0, found.Signatures.Count - 1);
            _isOpen = true;
            _visibleKey.Set(true);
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
        _cts?.Cancel();
        if (!_isOpen) return;
        _isOpen = false;
        _active = null;
        _visibleKey.Set(false);
        _editor.SetOverlay(Id, null);
    }

    private void OnDidType(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        var ch = text[^1].ToString();
        if (ch == ")" && _isOpen) { Hide(); return; }
        var providers = _editor.LanguageFeatures.SignatureHelpProvider.Ordered(_editor.Model);
        if (providers.Any(p => (p.SignatureHelpTriggerCharacters?.Contains(ch, StringComparer.Ordinal) == true)
            || (_isOpen && p.SignatureHelpRetriggerCharacters?.Contains(ch, StringComparer.Ordinal) == true)))
        {
            _ = TriggerAsync(SignatureHelpTriggerKind.TriggerCharacter, ch);
        }
    }

    private Node? BuildOverlay()
    {
        if (!_isOpen || _active is null || _active.Signatures.Count == 0 || _editor.ViewModel is not { } vm) return null;
        var pos = _editor.GetPosition() ?? new TextPosition(1, 1);
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 360));
        var lineY = _editor.Surface.GetY(vPos.LineNumber);
        var y = lineY > 72 ? lineY - 64 : lineY + _editor.Surface.LineHeight + 4;

        var sig = _active.Signatures[_activeSignature];
        var paramIdx = sig.ActiveParameter ?? _active.ActiveParameter;
        var sigNodes = BuildHighlightedSignature(sig, paramIdx);

        var headerChildren = new NodeList(2);
        if (_active.Signatures.Count > 1)
        {
            headerChildren.Add(new Div
            {
                Class = "flex items-center gap-1 mr-2 text-[11px] text-muted shrink-0",
                Children =
                [
                    new UIButton { Class = "px-1 hover:bg-surface-muted rounded cursor-pointer", OnClick = _ => CycleOverload(-1), Children = [new UIText("↑")] },
                    new UIText($"{_activeSignature + 1}/{_active.Signatures.Count}"),
                    new UIButton { Class = "px-1 hover:bg-surface-muted rounded cursor-pointer", OnClick = _ => CycleOverload(1), Children = [new UIText("↓")] },
                ],
            });
        }
        headerChildren.Add(new Div { Class = "flex flex-wrap items-center font-mono text-xs text-foreground", Children = sigNodes });

        var body = new NodeList(3)
        {
            new Div { Class = "flex items-center", Children = headerChildren },
        };

        if (paramIdx >= 0 && paramIdx < sig.Parameters.Count && sig.Parameters[paramIdx].Documentation is { } pDoc && !string.IsNullOrEmpty(pDoc.Content))
        {
            body.Add(new Markdown { Text = pDoc.Content, Class = "text-xs mt-1.5 border-t border-border pt-1.5" });
        }
        else if (sig.Documentation is { } sDoc && !string.IsNullOrEmpty(sDoc.Content))
        {
            body.Add(new Markdown { Text = sDoc.Content, Class = "text-xs mt-1.5 border-t border-border pt-1.5" });
        }

        return new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:49;",
            Class = "max-w-[440px] rounded-panel border border-border bg-surface-raised p-2 shadow-floating",
            OnPointerDown = e => e.StopPropagation(),
            Children = body,
        };
    }

    private static NodeList BuildHighlightedSignature(SignatureInformation sig, int paramIdx)
    {
        var label = sig.Label;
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
                return
                [
                    new UIText(label[..start]),
                    new UIText(label[start..end]) { Class = "font-bold text-accent-strong underline" },
                    new UIText(label[end..]),
                ];
            }
        }
        return [new UIText(label)];
    }

    private void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _editor.DidType -= OnDidType;
        Hide();
        _cts?.Dispose();
        _visibleKey.Reset();
    }
}
