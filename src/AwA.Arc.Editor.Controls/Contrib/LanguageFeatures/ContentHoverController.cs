using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Threading;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco Content Hover controller (mouse hover debounce + Ctrl+K Ctrl+I): queries all registered
/// <see cref="IHoverProvider"/>s plus active <see cref="MarkerService"/> diagnostics at the hovered position and
/// renders rich VS Code Dark Modern Markdown hover cards with word-span stability, hover-card pointer persistence,
/// smart above/below placement, and clickable Quick Fix actions.
/// </summary>
internal sealed class ContentHoverController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.hover";
    private const double LeaveGraceMs = 150.0;
    internal static readonly RawContextKey<bool> HoverVisibleKey = new("hoverVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new ContentHoverController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction ShowHoverAction { get; } = EditorAction.Create(
        "editor.action.showHover", "Show Hover", null,
        static (e, _) =>
        {
            if (e.GetPosition() is { } pos)
                return e.GetContribution<ContentHoverController>(Id)?.ShowAtAsync(pos, fromMouse: false) ?? Task.CompletedTask;
            return Task.CompletedTask;
        },
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyI)));

    public static EditorCommand HideHoverCommand { get; } = EditorCommand.Create(
        "editor.action.hideHover", HoverVisibleKey,
        static (e, _) => e.GetContribution<ContentHoverController>(Id)?.Hide(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 15 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private IDispatcher? _uiDispatcher;
    private CancellationTokenSource? _cts;
    private long _requestGeneration;
    private bool _disposed;
    private IDisposable? _hoverTimer;
    private IDisposable? _leaveGraceTimer;
    private TextPosition? _anchorPos;
    private TextRange? _hoveredWordRange;
    private TextRange? _pendingHoverRange;
    private string _markdownContent = string.Empty;
    private List<Marker> _markers = [];
    private bool _isOpen;
    private bool _openedByMouse;
    private bool _pointerInsideOverlay;

    private ContentHoverController(CodeEditor editor)
    {
        _editor = editor;
        CaptureUiDispatcher();
        _visibleKey = HoverVisibleKey.BindTo(editor.ContextKeyService);
        _editor.MouseDown += OnMouseDown;
        _editor.MouseMove += OnMouseMove;
        _editor.MouseLeave += OnMouseLeave;
        _editor.DidScrollChange += OnScroll;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.DidChangeConfiguration += OnConfigurationChanged;
        _editor.DidChangeTheme += OnThemeChanged;
    }

    private void CaptureUiDispatcher()
    {
        var resolved = _editor.Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
        if (resolved is not null) _uiDispatcher = resolved;
        else _uiDispatcher ??= Reactive.DefaultDispatcher;
    }

    public bool IsOpen => _isOpen;
    public string ContentMarkdown => _markdownContent;
    internal TextRange? HoveredWordRange => _hoveredWordRange;
    internal bool IsPointerInsideOverlay => _pointerInsideOverlay;
    internal bool HasPendingHoverTimer => _hoverTimer is not null;

    private void CancelAndDisposeCurrentRequest()
    {
        var previous = Interlocked.Exchange(ref _cts, null);
        if (previous is null) return;
        try { previous.Cancel(); }
        catch (ObjectDisposedException) { }
        finally { previous.Dispose(); }
    }

    private void CancelHoverTimer()
    {
        _hoverTimer?.Dispose();
        _hoverTimer = null;
        _pendingHoverRange = null;
    }

    private void CancelLeaveGraceTimer()
    {
        _leaveGraceTimer?.Dispose();
        _leaveGraceTimer = null;
    }

    public Task ShowAtAsync(TextPosition pos) => ShowAtAsync(pos, fromMouse: false);

    public async Task ShowAtAsync(TextPosition pos, bool fromMouse)
    {
        if (_disposed || _editor.Model.IsDisposed()) return;
        if (fromMouse && !_editor.HoverEnabled) return;
        CaptureUiDispatcher();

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
        var seenParts = new HashSet<string>(StringComparer.Ordinal);
        TextRange? providerRange = null;
        foreach (var provider in _editor.LanguageFeatures.HoverProvider.Ordered(model))
        {
            if (_disposed || ct.IsCancellationRequested || Volatile.Read(ref _requestGeneration) != requestGen)
                return;
            try
            {
                var hover = await provider.ProvideHover(model, pos, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || hover is null) continue;
                providerRange ??= hover.Range;
                foreach (var c in hover.Contents)
                {
                    var trimmed = c.Value?.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && seenParts.Add(trimmed))
                    {
                        mdParts.Add(trimmed);
                    }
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
            if (model.IsDisposed() || model.GetVersionId() != version || (fromMouse && !_editor.HoverEnabled))
            {
                Hide();
                return;
            }
            if (string.IsNullOrEmpty(combined) && markers.Count == 0)
            {
                if (!_pointerInsideOverlay) Hide();
                return;
            }

            CancelLeaveGraceTimer();
            _anchorPos = pos;
            _hoveredWordRange = ComputeHoverRange(pos, markers, providerRange);
            _markdownContent = combined;
            _markers = markers;
            _openedByMouse = fromMouse;
            _isOpen = true;
            _visibleKey.Set(true);
            _editor.SetOverlay(Id, BuildOverlay);
        });
    }

    public void Hide()
    {
        CancelHoverTimer();
        CancelLeaveGraceTimer();
        _pointerInsideOverlay = false;
        Interlocked.Increment(ref _requestGeneration);
        CancelAndDisposeCurrentRequest();
        if (!_isOpen) return;
        _isOpen = false;
        _openedByMouse = false;
        _visibleKey.Set(false);
        _markdownContent = string.Empty;
        _markers.Clear();
        _anchorPos = null;
        _hoveredWordRange = null;
        _editor.SetOverlay(Id, null);
    }

    private void ScheduleLeaveGraceHide()
    {
        if (!_isOpen || _pointerInsideOverlay) return;
        if (_leaveGraceTimer is not null) return;
        if (_editor.Root?.Clock is { } clock)
        {
            _leaveGraceTimer = clock.Schedule(TimeSpan.FromMilliseconds(LeaveGraceMs), () =>
            {
                _leaveGraceTimer = null;
                if (!_disposed && _isOpen && !_pointerInsideOverlay)
                {
                    Hide();
                }
            });
        }
        else
        {
            Hide();
        }
    }

    private void OnOverlayPointerEnter()
    {
        _pointerInsideOverlay = true;
        CancelLeaveGraceTimer();
        CancelHoverTimer();
    }

    private void OnOverlayPointerLeave()
    {
        _pointerInsideOverlay = false;
        ScheduleLeaveGraceHide();
    }

    private void OnMouseMove(CodeEditorMouseEvent e)
    {
        CaptureUiDispatcher();
        if (!_editor.HoverEnabled)
        {
            CancelHoverTimer();
            return;
        }

        if (_pointerInsideOverlay) return;

        if (e.Target.Type != CodeEditorMouseTargetType.ContentText || e.Target.Position is not { } pos)
        {
            CancelHoverTimer();
            if (_isOpen) ScheduleLeaveGraceHide();
            return;
        }

        // Staying inside the currently hovered word/marker span keeps the open card steady with zero flicker.
        if (_isOpen && _hoveredWordRange is { } activeRange && activeRange.ContainsPosition(pos))
        {
            CancelLeaveGraceTimer();
            CancelHoverTimer();
            return;
        }

        // Moving to adjacent columns within the same pending word does NOT restart the hover debounce timer.
        if (_hoverTimer is not null && _pendingHoverRange is { } pendingRange && pendingRange.ContainsPosition(pos))
        {
            return;
        }

        // Left the open hover word: start leave grace so moving diagonally up into the hover card keeps it alive.
        if (_isOpen)
        {
            ScheduleLeaveGraceHide();
        }

        CancelHoverTimer();
        _pendingHoverRange = ComputeHoverRange(pos, null, null);
        var delayMs = Math.Clamp(_editor.HoverDelayMs, 0, 2000);
        if (_editor.Root?.Clock is { } clock)
        {
            var capturedPos = pos;
            _hoverTimer = clock.Schedule(TimeSpan.FromMilliseconds(Math.Max(1, delayMs)), () =>
            {
                _hoverTimer = null;
                _pendingHoverRange = null;
                if (!_disposed && _editor.HoverEnabled && !_pointerInsideOverlay)
                {
                    _ = ShowAtAsync(capturedPos, fromMouse: true);
                }
            });
        }
        else if (delayMs == 0)
        {
            _pendingHoverRange = null;
            _ = ShowAtAsync(pos, fromMouse: true);
        }
    }

    private TextRange ComputeHoverRange(TextPosition pos, IReadOnlyList<Marker>? matchedMarkers, TextRange? providerRange)
    {
        if (providerRange is { } pr && pr.ContainsPosition(pos))
        {
            return pr;
        }

        if (matchedMarkers is { Count: > 0 })
        {
            var r = matchedMarkers[0].Range;
            for (var i = 1; i < matchedMarkers.Count; i++)
            {
                var mr = matchedMarkers[i].Range;
                var s = mr.Start < r.Start ? mr.Start : r.Start;
                var e = mr.End > r.End ? mr.End : r.End;
                r = new TextRange(s.LineNumber, s.Column, e.LineNumber, e.Column);
            }
            return r;
        }

        if (!_editor.Model.IsDisposed())
        {
            var markers = _editor.MarkerService.Read(new MarkerReadOptions { Resource = _editor.Model.Uri });
            for (var i = 0; i < markers.Count; i++)
            {
                if (markers[i].Range.ContainsPosition(pos))
                {
                    return markers[i].Range;
                }
            }

            if (WorkspaceEditApplier.GetWordAt(_editor.Model, pos) is { } word)
            {
                return new TextRange(pos.LineNumber, word.StartColumn, pos.LineNumber, word.EndColumn);
            }
        }

        return new TextRange(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column + 1);
    }

    private void OnConfigurationChanged(object? _)
    {
        if (!_editor.HoverEnabled)
        {
            CancelHoverTimer();
            if (_isOpen && _openedByMouse) Hide();
        }
    }

    private void OnThemeChanged(object? _)
    {
        if (_isOpen) _editor.InvalidateOverlays();
    }

    private void OnMouseDown(CodeEditorMouseEvent _) => Hide();

    private void OnMouseLeave(PointerEvent _)
    {
        CancelHoverTimer();
        if (_isOpen && !_pointerInsideOverlay)
        {
            ScheduleLeaveGraceHide();
        }
    }

    private void OnScroll(AwA.Arc.Editor.ViewModel.ScrollChangedEvent _) => Hide();
    private void OnContentChanged(AwA.Arc.Editor.Model.ModelContentChangedEvent _) => Hide();

    private Node? BuildOverlay()
    {
        if (!_isOpen || _anchorPos is not { } pos || _editor.ViewModel is not { } vm) return null;

        var surface = _editor.Surface;
        var palette = surface.Palette;
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(pos);
        var anchorStartCol = _hoveredWordRange is { } wr && wr.StartLineNumber == pos.LineNumber
            ? vm.CoordinatesConverter.ConvertModelPositionToViewPosition(wr.Start).Column
            : vPos.Column;
        var effectiveContentW = Math.Max(220.0, surface.ViewportWidth - surface.MinimapWidth - surface.OverviewWidth);
        var maxCardW = Math.Min(480.0, Math.Max(220.0, effectiveContentW - 16.0));
        var x = Math.Clamp(surface.GetX(vPos.LineNumber, anchorStartCol), 8.0, Math.Max(8.0, effectiveContentW - maxCardW - 8.0));

        var stickyHeight = _editor.GetContribution<StickyScrollController>(StickyScrollController.Id)?.VisibleHeight ?? 0.0;
        var lineY = surface.GetY(vPos.LineNumber);
        var lineBottom = lineY + surface.LineHeight;
        var vpH = Math.Max(120.0, surface.ViewportHeight);
        var topSafeY = stickyHeight + 6.0;
        var spaceAbove = Math.Max(0.0, lineY - topSafeY);
        var spaceBelow = Math.Max(0.0, vpH - Math.Max(topSafeY, lineBottom) - 4.0);
        var placeAbove = spaceAbove >= 120.0 || (spaceAbove >= spaceBelow && spaceAbove >= 64.0);
        var maxCardH = Math.Clamp(placeAbove ? spaceAbove - 4.0 : spaceBelow - 4.0, 64.0, 320.0);

        var verticalCss = placeAbove
            ? string.Create(CultureInfo.InvariantCulture, $"bottom:{Math.Max(4.0, vpH - lineY + 4.0):0.#}px;")
            : string.Create(CultureInfo.InvariantCulture, $"top:{Math.Max(topSafeY, lineBottom + 4.0):0.#}px;");

        var cardSurfaceCss = palette.IsDark
            ? "background-color:#252526;border:1px solid #454545;border-radius:4px;box-shadow:0 4px 16px rgba(0,0,0,0.48);color:#CCCCCC;"
            : "background-color:#F3F3F3;border:1px solid #C8C8C8;border-radius:4px;box-shadow:0 4px 12px rgba(0,0,0,0.16);color:#1F1F1F;";

        var bodyChildren = new NodeList(_markers.Count + 1);
        foreach (var m in _markers)
        {
            var (accentHex, bannerBgCss) = m.Severity switch
            {
                MarkerSeverity.Error => palette.IsDark
                    ? ("#F14C4C", "background-color:rgba(241,76,76,0.12);border-left:2px solid #F14C4C;")
                    : ("#D32F2F", "background-color:rgba(211,47,47,0.08);border-left:2px solid #D32F2F;"),
                MarkerSeverity.Warning => palette.IsDark
                    ? ("#CCA700", "background-color:rgba(204,167,0,0.12);border-left:2px solid #CCA700;")
                    : ("#B26A00", "background-color:rgba(178,106,0,0.08);border-left:2px solid #B26A00;"),
                _ => palette.IsDark
                    ? ("#3794FF", "background-color:rgba(55,148,255,0.12);border-left:2px solid #3794FF;")
                    : ("#0066BF", "background-color:rgba(0,102,191,0.08);border-left:2px solid #0066BF;"),
            };

            var suffix = !string.IsNullOrWhiteSpace(m.Source) && !string.IsNullOrWhiteSpace(m.Code)
                ? $"  {m.Source}({m.Code})"
                : !string.IsNullOrWhiteSpace(m.Code)
                    ? $"  ({m.Code})"
                    : !string.IsNullOrWhiteSpace(m.Source)
                        ? $"  [{m.Source}]"
                        : string.Empty;

            var rowChildren = new NodeList(2)
            {
                new UIText(m.Message) { Style = $"color:{(palette.IsDark ? "#E6E6E6" : "#1F1F1F")};font-size:12px;line-height:17px;min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;" },
            };
            if (suffix.Length > 0)
            {
                rowChildren.Add(new UIText(suffix) { Style = $"color:{accentHex};font-size:11px;line-height:17px;opacity:0.9;min-width:0;max-width:100%;overflow-wrap:anywhere;word-break:break-word;" });
            }

            var banner = new Div
            {
                Style = $"{bannerBgCss}padding:4px 8px;border-radius:3px;margin-bottom:6px;display:flex;flex-direction:column;gap:2px;min-width:0;max-width:100%;overflow-wrap:anywhere;word-break:break-word;",
                Children = rowChildren,
            };
            banner.Attributes["data-slot"] = "code-editor-hover-diagnostic";
            bodyChildren.Add(banner);
        }

        if (!string.IsNullOrEmpty(_markdownContent))
        {
            bodyChildren.Add(BuildHoverMarkdownNode(_markdownContent, palette.IsDark, _editor.EffectiveFontFamilies));
        }

        var hasFooter = _markers.Count > 0 && !_editor.IsEffectiveReadOnly;
        var bodyMaxH = hasFooter ? Math.Max(40.0, maxCardH - 34.0) : maxCardH;
        var bodyStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"flex:0 1 auto;height:auto;min-height:0;max-height:{bodyMaxH:0.#}px;overflow-y:auto;overflow-x:hidden;padding:8px 10px;");

        var overlayChildren = new NodeList(2)
        {
            new Div
            {
                Style = bodyStyle,
                Children = bodyChildren,
            },
        };

        if (hasFooter)
        {
            var targetPos = pos;
            var quickFixDivider = palette.IsDark ? "#3C3C3C" : "#D4D4D4";
            var footerBg = palette.IsDark ? "#2C2C2D" : "#EAEAEA";
            var linkHex = palette.IsDark ? "#3794FF" : "#0066BF";
            var quickFixLabel = ArcLocalization.Text(_editor, "arc.CodeEditor.QuickFix", "Quick Fix");
            var quickFixBtn = new UIButton
            {
                Style = $"background:transparent;border:none;padding:2px 0;margin:0;color:{linkHex};font-size:11.5px;cursor:pointer;text-align:left;",
                OnClick = e =>
                {
                    e.StopPropagation();
                    Hide();
                    _editor.SetPosition(targetPos, "hover.quickFix");
                    _ = _editor.TriggerCodeActionAsync();
                },
                Children = [new UIText($"{quickFixLabel} ({ArcPlatformShortcuts.FormatPrimaryShortcut(".")})")],
            };
            quickFixBtn.Attributes["data-slot"] = "code-editor-hover-quickfix";
            overlayChildren.Add(new Div
            {
                Style = $"flex-shrink:0;padding:5px 10px;border-top:1px solid {quickFixDivider};background-color:{footerBg};display:flex;align-items:center;gap:10px;",
                Children = [quickFixBtn],
            });
        }

        var overlayStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"position:absolute;left:{x:0.#}px;{verticalCss}z-index:60;width:auto;min-width:140px;max-width:{maxCardW:0.#}px;height:auto;max-height:{maxCardH:0.#}px;overflow:hidden;display:flex;flex-direction:column;{cardSurfaceCss}");

        var overlay = new Div
        {
            Style = overlayStyle,
            OnPointerDown = e => e.StopPropagation(),
            OnPointerEnter = _ => OnOverlayPointerEnter(),
            OnPointerLeave = _ => OnOverlayPointerLeave(),
            Children = overlayChildren,
        };
        overlay.Attributes["data-slot"] = "code-editor-hover";
        overlay.Attributes["data-placement"] = placeAbove ? "above" : "below";
        return overlay;
    }

    private static Node BuildHoverMarkdownNode(string markdown, bool isDark, IReadOnlyList<string> monoFamilies)
    {
        var fontCss = FormatMonoFontFamily(monoFamilies);
        var textColor = isDark ? "#CCCCCC" : "#1F1F1F";
        var strongColor = isDark ? "#E6E6E6" : "#111111";
        var codeBlockBg = isDark ? "#1E1E1E" : "#EAEAEA";
        var codeBlockBorder = isDark ? "#3C3C3C" : "#D4D4D4";
        var codeTextColor = isDark ? "#D4D4D4" : "#1E1E1E";
        var inlineCodeBg = isDark ? "rgba(255,255,255,0.08)" : "rgba(0,0,0,0.06)";
        var inlineCodeColor = isDark ? "#CE9178" : "#A31515";
        var dividerColor = isDark ? "#3C3C3C" : "#D4D4D4";

        var blocks = new NodeList();
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var i = 0;
        while (i < lines.Length)
        {
            var raw = lines[i];
            var trimmed = raw.Trim();

            if (trimmed.Length == 0)
            {
                i++;
                continue;
            }

            // Horizontal section divider (`---`, `***`, `___`)
            if (trimmed is "---" or "***" or "___")
            {
                blocks.Add(new Div
                {
                    Style = $"height:1px;width:100%;background-color:{dividerColor};margin:4px 0;",
                });
                i++;
                continue;
            }

            // Fenced code block (```lang ... ```)
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var sb = new StringBuilder();
                i++;
                while (i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal))
                {
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(lines[i]);
                    i++;
                }
                if (i < lines.Length) i++; // skip closing fence

                var codeBlock = new Div
                {
                    Style = $"background-color:{codeBlockBg};border:1px solid {codeBlockBorder};border-radius:3px;padding:5px 8px;margin:2px 0;min-width:0;max-width:100%;overflow-x:auto;overflow-wrap:anywhere;word-break:break-word;",
                    Children =
                    [
                        new UIText(sb.ToString())
                        {
                            Style = $"font-family:{fontCss};font-size:11.5px;line-height:16px;color:{codeTextColor};min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;",
                        },
                    ],
                };
                codeBlock.Attributes["data-slot"] = "code-editor-hover-codeblock";
                blocks.Add(codeBlock);
                continue;
            }

            // Markdown headings (# / ## / ###)
            if (trimmed.StartsWith("### ", StringComparison.Ordinal)
                || trimmed.StartsWith("## ", StringComparison.Ordinal)
                || trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                var hashEnd = 0;
                while (hashEnd < trimmed.Length && trimmed[hashEnd] == '#') hashEnd++;
                var headingText = trimmed[hashEnd..].Trim();
                blocks.Add(BuildInlineLine(
                    headingText,
                    fontCss,
                    strongColor,
                    strongColor,
                    inlineCodeBg,
                    inlineCodeColor,
                    baseWeight: "font-weight:600;"));
                i++;
                continue;
            }

            // Bullet items (`- ` / `* `)
            if ((trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal)) && trimmed.Length > 2)
            {
                var bulletBody = new Div
                {
                    Style = "flex:0 1 auto;min-width:0;max-width:100%;overflow-wrap:anywhere;word-break:break-word;",
                    Children =
                    [
                        BuildInlineLine(trimmed[2..], fontCss, textColor, strongColor, inlineCodeBg, inlineCodeColor, baseWeight: string.Empty),
                    ],
                };
                var bulletRow = new Div
                {
                    Style = "display:flex;flex-direction:row;align-items:flex-start;gap:6px;padding-left:2px;min-width:0;max-width:100%;",
                    Children =
                    [
                        new UIText("•") { Style = $"color:{textColor};font-size:12px;line-height:17px;flex-shrink:0;" },
                        bulletBody,
                    ],
                };
                blocks.Add(bulletRow);
                i++;
                continue;
            }

            // Regular prose or indented preview line
            blocks.Add(BuildInlineLine(raw, fontCss, textColor, strongColor, inlineCodeBg, inlineCodeColor, baseWeight: string.Empty));
            i++;
        }

        var container = new Div
        {
            Style = $"display:flex;flex-direction:column;gap:4px;min-width:0;max-width:100%;overflow-wrap:anywhere;word-break:break-word;font-size:12px;line-height:17px;color:{textColor};",
            Children = blocks,
        };
        container.Attributes["data-slot"] = "code-editor-hover-markdown";
        return container;
    }

    private static Node BuildInlineLine(
        string text,
        string fontCss,
        string textColor,
        string strongColor,
        string inlineCodeBg,
        string inlineCodeColor,
        string baseWeight)
    {
        if (!text.Contains("**", StringComparison.Ordinal) && !text.Contains('`'))
        {
            return new UIText(text)
            {
                Style = $"color:{textColor};font-size:12px;line-height:17px;{baseWeight}min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;",
            };
        }

        var parts = new NodeList();
        var i = 0;
        var plainStart = 0;

        void FlushPlain(int end)
        {
            if (end <= plainStart) return;
            parts.Add(new UIText(text[plainStart..end])
            {
                Style = $"color:{textColor};font-size:12px;line-height:17px;{baseWeight}min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;",
            });
        }

        while (i < text.Length)
        {
            if (text[i] == '`')
            {
                var close = text.IndexOf('`', i + 1);
                if (close > i + 1)
                {
                    FlushPlain(i);
                    parts.Add(new UIText(text[(i + 1)..close])
                    {
                        Style = $"font-family:{fontCss};font-size:11.5px;line-height:16px;color:{inlineCodeColor};background-color:{inlineCodeBg};padding:0 3px;border-radius:2px;min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;",
                    });
                    i = close + 1;
                    plainStart = i;
                    continue;
                }
            }
            else if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                var close = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (close > i + 2)
                {
                    FlushPlain(i);
                    parts.Add(new UIText(text[(i + 2)..close])
                    {
                        Style = $"color:{strongColor};font-size:12px;line-height:17px;font-weight:600;min-width:0;max-width:100%;white-space:pre-wrap;overflow-wrap:anywhere;word-break:break-word;",
                    });
                    i = close + 2;
                    plainStart = i;
                    continue;
                }
            }
            i++;
        }

        FlushPlain(text.Length);
        return new Div
        {
            Style = "display:flex;flex-direction:row;flex-wrap:wrap;align-items:baseline;gap:0;min-width:0;max-width:100%;overflow-wrap:anywhere;word-break:break-word;",
            Children = parts,
        };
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
        _editor.MouseDown -= OnMouseDown;
        _editor.MouseMove -= OnMouseMove;
        _editor.MouseLeave -= OnMouseLeave;
        _editor.DidScrollChange -= OnScroll;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.DidChangeConfiguration -= OnConfigurationChanged;
        _editor.DidChangeTheme -= OnThemeChanged;
        Hide();
        _visibleKey.Reset();
    }
}
