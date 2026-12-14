using System.Text;
using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Content Hover controller (mouse hover debounce + Ctrl+K Ctrl+I): queries all registered
/// <see cref="IHoverProvider"/>s plus active <see cref="MarkerService"/> diagnostics at the hovered position and
/// renders rich Markdown hover cards using <see cref="Markdown"/>.
/// </summary>
internal sealed class ContentHoverController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.hover";
    internal static readonly RawContextKey<bool> HoverVisibleKey = new("hoverVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new ContentHoverController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction ShowHoverAction { get; } = EditorAction.Create(
        "editor.action.showHover", "Show Hover", null,
        static (e, _) =>
        {
            if (e.GetPosition() is { } pos)
                return e.GetContribution<ContentHoverController>(Id)?.ShowAtAsync(pos) ?? Task.CompletedTask;
            return Task.CompletedTask;
        },
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyI)));

    public static EditorCommand HideHoverCommand { get; } = EditorCommand.Create(
        "editor.action.hideHover", HoverVisibleKey,
        static (e, _) => e.GetContribution<ContentHoverController>(Id)?.Hide(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 15 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private CancellationTokenSource? _cts;
    private long _requestGeneration;
    private bool _disposed;
    private IDisposable? _hoverTimer;
    private TextPosition? _anchorPos;
    private string _markdownContent = string.Empty;
    private List<Marker> _markers = [];
    private bool _isOpen;

    private ContentHoverController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = HoverVisibleKey.BindTo(editor.ContextKeyService);
        _editor.MouseDown += OnMouseDown;
        _editor.MouseMove += OnMouseMove;
        _editor.MouseLeave += OnMouseLeave;
        _editor.DidScrollChange += OnScroll;
        _editor.DidChangeModelContent += OnContentChanged;
    }

    public bool IsOpen => _isOpen;
    public string ContentMarkdown => _markdownContent;

    private void CancelAndDisposeCurrentRequest()
    {
        var previous = Interlocked.Exchange(ref _cts, null);
        if (previous is null) return;
        try { previous.Cancel(); }
        catch (ObjectDisposedException) { }
        finally { previous.Dispose(); }
    }

    public async Task ShowAtAsync(TextPosition pos)
    {
        if (_disposed) return;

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
        var model = _editor.Model;
        var version = model.GetVersionId();

        var markers = _editor.MarkerService.Read(new MarkerReadOptions { Resource = model.Uri })
            .Where(m => pos.LineNumber >= m.StartLineNumber && pos.LineNumber <= m.EndLineNumber
                && (pos.LineNumber != m.StartLineNumber || pos.Column >= m.StartColumn)
                && (pos.LineNumber != m.EndLineNumber || pos.Column <= m.EndColumn))
            .ToList();

        var mdParts = new List<string>();
        foreach (var provider in _editor.LanguageFeatures.HoverProvider.Ordered(model))
        {
            if (_disposed || ct.IsCancellationRequested || Volatile.Read(ref _requestGeneration) != requestGen)
                return;
            try
            {
                var hover = await provider.ProvideHover(model, pos, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || hover is null) continue;
                foreach (var c in hover.Contents)
                {
                    if (!string.IsNullOrWhiteSpace(c.Value)) mdParts.Add(c.Value);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
            }
        }

        if (_disposed
            || ct.IsCancellationRequested
            || Volatile.Read(ref _requestGeneration) != requestGen
            || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
            || model.IsDisposed()
            || model.GetVersionId() != version)
        {
            return;
        }

        var combined = string.Join("\n\n---\n\n", mdParts);
        RunOnUi(() =>
        {
            if (_disposed
                || Volatile.Read(ref _requestGeneration) != requestGen
                || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
                || ct.IsCancellationRequested)
            {
                return;
            }
            if (model.IsDisposed() || model.GetVersionId() != version)
            {
                Hide();
                return;
            }
            if (string.IsNullOrEmpty(combined) && markers.Count == 0)
            {
                Hide();
                return;
            }
            _anchorPos = pos;
            _markdownContent = combined;
            _markers = markers;
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    public void Hide()
    {
        _hoverTimer?.Dispose();
        _hoverTimer = null;
        Interlocked.Increment(ref _requestGeneration);
        CancelAndDisposeCurrentRequest();
        if (!_isOpen) return;
        _isOpen = false;
        _visibleKey.Set(false);
        _markdownContent = string.Empty;
        _markers.Clear();
        _anchorPos = null;
        _editor.SetOverlay(Id, null);
    }

    private void OnMouseMove(CodeEditorMouseEvent e)
    {
        _hoverTimer?.Dispose();
        _hoverTimer = null;
        if (e.Target.Type != CodeEditorMouseTargetType.ContentText || e.Target.Position is not { } pos)
        {
            if (_isOpen) Hide();
            return;
        }
        if (_isOpen && _anchorPos == pos) return;
        if (_editor.Root?.Clock is { } clock)
        {
            _hoverTimer = clock.Schedule(TimeSpan.FromMilliseconds(320), () => _ = ShowAtAsync(pos));
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent _) => Hide();
    private void OnMouseLeave(PointerEvent _) => Hide();
    private void OnScroll(AwA.Arc.Editor.ViewModel.ScrollChangedEvent _) => Hide();
    private void OnContentChanged(AwA.Arc.Editor.Model.ModelContentChangedEvent _) => Hide();

    private Node? BuildOverlay()
    {
        if (!_isOpen || _anchorPos is not { } pos || _editor.ViewModel is not { } vm) return null;
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 380));
        var lineY = _editor.Surface.GetY(vPos.LineNumber);
        var y = lineY > 140 ? Math.Max(6, lineY - 120) : lineY + _editor.Surface.LineHeight + 4;

        var children = new NodeList(_markers.Count + 1);
        foreach (var m in _markers)
        {
            var colorCls = m.Severity switch
            {
                MarkerSeverity.Error => "text-danger-strong border-danger/40 bg-danger-subtle",
                MarkerSeverity.Warning => "text-warning-strong border-warning/40 bg-warning-subtle",
                _ => "text-info-strong border-info/40 bg-info-subtle",
            };
            children.Add(new Div
            {
                Class = ArcParts.Cn("rounded px-2 py-1 text-xs border mb-1.5", colorCls),
                Children = [new UIText(m.Message)],
            });
        }
        if (!string.IsNullOrEmpty(_markdownContent))
        {
            children.Add(ArcMarkdownRenderer.Render(_markdownContent, "text-xs"));
        }

        var overlay = new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{y:F0}px;z-index:48;",
            Class = "max-w-[420px] max-h-[260px] overflow-y-auto rounded-panel border border-border bg-surface-raised p-2.5 shadow-floating",
            OnPointerDown = e => e.StopPropagation(),
            Children = children,
        };
        overlay.Attributes["data-slot"] = "code-editor-hover";
        return overlay;
    }

    private void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _editor.MouseDown -= OnMouseDown;
        _editor.MouseMove -= OnMouseMove;
        _editor.MouseLeave -= OnMouseLeave;
        _editor.DidScrollChange -= OnScroll;
        _editor.DidChangeModelContent -= OnContentChanged;
        Hide();
        _visibleKey.Reset();
    }
}
