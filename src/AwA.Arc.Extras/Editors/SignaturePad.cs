using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Freehand vector signature pad rendered on a retained <see cref="DrawingSurface"/> with smooth quadratic curves,
/// pen pressure-sensitive stroke width, Undo/Redo stacks, Disabled &amp; ReadOnly replay/echo modes,
/// stroke data import/export, and pure-C# SVG &amp; PNG export.
/// </summary>
public sealed partial class SignaturePad : Component
{
    private static readonly float[] s_guideDashes = [4f, 4f];
    private static readonly Stroke s_guideStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: s_guideDashes);
    private static readonly TimeSpan s_replayStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _placeholderRef = new();
    private readonly State<SignatureStroke[]> _strokes = new(Array.Empty<SignatureStroke>());
    private readonly State<SignatureStroke[]> _redoStack = new(Array.Empty<SignatureStroke>());
    private List<SignaturePoint>? _activeStroke;
    private bool _activeStrokeHasPressure;
    private long _activePointerId = -1;

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private int _paintVersion;
    private int _buildCount;
    private int _paintCount;

    // Replay playback state (zero DOM rebuilds while replaying)
    private IDisposable? _replaySchedule;
    private Action? _replayTick;
    private bool _isReplaying;
    private double _replayProgress = 1.0;
    private double _replayDurationMs = 900.0;
    private double _replayElapsedMs;
    private SignatureData? _lastDataProp;

    // Last rendered visual state for retained DrawingSurface
    private Color _inkColor;
    private Color _guideColor;
    private float _strokeWidth = 2.5f;
    private ArcDesignTokens? _lastTokens;
    private SignatureStroke[]? _lastBuiltStrokes;
    private float _lastBuiltStrokeWidth = float.NaN;

    // Cached VectorPaths for uniform completed strokes, active stroke & guide line (O(1) history replay on PointerMove)
    private SignatureStroke[]? _cachedStrokesRef;
    private float _cachedOx = float.NaN;
    private float _cachedOy = float.NaN;
    private readonly List<VectorPath?> _cachedStrokePaths = new();
    private VectorPath? _activeStrokePath;
    private int _activeStrokePathCount;
    private float _activeStrokePathOx = float.NaN;
    private float _activeStrokePathOy = float.NaN;
    private Rect _cachedGuideBox;
    private VectorPath? _cachedGuidePath;

    /// <summary>Canvas width in logical pixels (default 420).</summary>
    public float Width { get; set; } = 420;

    /// <summary>Canvas height in logical pixels (default 160).</summary>
    public float Height { get; set; } = 160;

    /// <summary>Freehand base ink stroke width in logical pixels (default 2.5).</summary>
    public float StrokeWidth { get; set; } = 2.5f;

    /// <summary>Enables pen pressure-sensitive stroke width modulation (default true).</summary>
    public bool PressureSensitive { get; set; } = true;

    /// <summary>Disables drawing and editing controls.</summary>
    public bool Disabled { get; set; }

    /// <summary>Read-only replay/echo mode that renders imported signature data without editing controls.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Optional signature data bound for declarative import / read-only replay.</summary>
    public SignatureData? Data { get; set; }

    /// <summary>Shows a Replay button in read-only mode when strokes are present (default true).</summary>
    public bool ShowReplayButton { get; set; } = true;

    /// <summary>Invoked whenever strokes are added, undone, redone, imported, or cleared.</summary>
    public Action? OnChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Number of committed freehand strokes currently recorded.</summary>
    public int StrokeCount => ActiveStrokesSnapshot().Length;

    /// <summary>Whether the signature pad currently has no ink.</summary>
    public bool IsEmpty => ActiveStrokesSnapshot().Length == 0 && (_activeStroke is null || _activeStroke.Count == 0);

    /// <summary>True when at least one stroke can be undone.</summary>
    public bool CanUndo => !Disabled && !ReadOnly && _strokes.Peek().Length > 0;

    /// <summary>True when at least one undone stroke can be redone.</summary>
    public bool CanRedo => !Disabled && !ReadOnly && _redoStack.Peek().Length > 0;

    /// <summary>True while stroke replay animation is running.</summary>
    public bool IsReplaying => _isReplaying;

    // Internal inspection hooks for zero-DOM-rebuild verification
    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;

    protected override void OnUnmount()
    {
        StopReplay();
        _activeStroke = null;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _cachedStrokePaths.Clear();
        _cachedGuidePath = null;
        _cachedStrokesRef = null;
        _lastBuiltStrokes = null;
        _lastTokens = null;
        _drawDelegate = null;
    }

    /// <summary>Clears all recorded strokes and the redo stack.</summary>
    public void Clear()
    {
        StopReplay();
        bool hadActive = _activeStroke is { Count: > 0 };
        _activeStroke = null;
        _activeStrokeHasPressure = false;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _activePointerId = -1;
        _cachedStrokePaths.Clear();
        _cachedStrokesRef = null;

        bool hadRedo = _redoStack.Peek().Length > 0;
        if (_strokes.Peek().Length == 0)
        {
            if (hadRedo)
            {
                _redoStack.Value = Array.Empty<SignatureStroke>();
            }
            if (hadActive)
            {
                _placeholderRef.Current?.SetStyleOverride("opacity", null);
                InvalidateSurfacePaint();
            }
            return;
        }
        _redoStack.Value = Array.Empty<SignatureStroke>();
        _strokes.Value = Array.Empty<SignatureStroke>();
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    /// <summary>Moves the most recently drawn stroke onto the redo stack.</summary>
    public void Undo()
    {
        if (Disabled || ReadOnly) return;
        StopReplay();
        var current = _strokes.Peek();
        if (current.Length == 0) return;

        var popped = current[current.Length - 1];
        SignatureStroke[] next;
        if (current.Length == 1)
        {
            next = Array.Empty<SignatureStroke>();
        }
        else
        {
            next = new SignatureStroke[current.Length - 1];
            Array.Copy(current, next, next.Length);
        }

        var prevRedo = _redoStack.Peek();
        var nextRedo = new SignatureStroke[prevRedo.Length + 1];
        Array.Copy(prevRedo, nextRedo, prevRedo.Length);
        nextRedo[prevRedo.Length] = popped;

        if (ReferenceEquals(_cachedStrokesRef, current) && _cachedStrokePaths.Count == current.Length)
        {
            _cachedStrokePaths.RemoveAt(_cachedStrokePaths.Count - 1);
            _cachedStrokesRef = next;
        }
        else
        {
            _cachedStrokePaths.Clear();
            _cachedStrokesRef = null;
        }

        _redoStack.Value = nextRedo;
        _strokes.Value = next;
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    /// <summary>Re-applies the most recently undone stroke from the redo stack.</summary>
    public void Redo()
    {
        if (Disabled || ReadOnly) return;
        StopReplay();
        var redo = _redoStack.Peek();
        if (redo.Length == 0) return;

        var restored = redo[redo.Length - 1];
        SignatureStroke[] nextRedo;
        if (redo.Length == 1)
        {
            nextRedo = Array.Empty<SignatureStroke>();
        }
        else
        {
            nextRedo = new SignatureStroke[redo.Length - 1];
            Array.Copy(redo, nextRedo, nextRedo.Length);
        }

        var current = _strokes.Peek();
        var next = new SignatureStroke[current.Length + 1];
        Array.Copy(current, next, current.Length);
        next[current.Length] = restored;

        _cachedStrokePaths.Clear();
        _cachedStrokesRef = null;

        _redoStack.Value = nextRedo;
        _strokes.Value = next;
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    /// <summary>Exports the current strokes as a portable <see cref="SignatureData"/> snapshot.</summary>
    public SignatureData ExportData()
    {
        var strokes = ActiveStrokesSnapshot();
        var copy = new SignatureStroke[strokes.Length];
        for (int i = 0; i < strokes.Length; i++)
        {
            var src = strokes[i];
            var pts = new SignaturePoint[src.Points.Count];
            for (int j = 0; j < src.Points.Count; j++) pts[j] = src.Points[j];
            copy[i] = new SignatureStroke(pts, src.BaseWidth, src.HasPressure);
        }
        return new SignatureData(
            Math.Max(80f, Width),
            Math.Max(60f, Height),
            Math.Max(0.5f, StrokeWidth),
            copy);
    }

    /// <summary>Imports <paramref name="data"/>, replacing current strokes and clearing the redo stack.</summary>
    public void ImportData(SignatureData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        StopReplay();
        var imported = CopyDataStrokes(data);
        _cachedStrokePaths.Clear();
        _cachedStrokesRef = null;
        _activeStroke = null;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _redoStack.Value = Array.Empty<SignatureStroke>();
        _strokes.Value = imported;
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    /// <summary>Starts animated playback of all current strokes (zero DOM rebuilds).</summary>
    public void Replay(int durationMs = 900)
    {
        var strokes = ActiveStrokesSnapshot();
        if (strokes.Length == 0 || durationMs <= 0 || !IsMounted || Root?.Clock is not { } clock || ArcThemeManager.MotionLevel == ArcMotionLevel.Off)
        {
            StopReplay();
            _replayProgress = 1.0;
            InvalidateSurfacePaint();
            return;
        }

        StopReplay();
        _isReplaying = true;
        _replayDurationMs = Math.Max(100.0, durationMs);
        _replayElapsedMs = 0.0;
        _replayProgress = 0.0;
        InvalidateSurfacePaint();

        _replayTick ??= OnReplayTick;
        _replaySchedule = clock.Schedule(s_replayStep, _replayTick);
    }

    /// <summary>Exports the current signature as a standalone SVG string.</summary>
    public string ToSvg(string? strokeColor = null, string? backgroundColor = null)
    {
        string color = strokeColor ?? FormatHexColor(_inkColor.A > 0 ? _inkColor : ArcThemeManager.PeekTokens().Foreground);
        return SignatureExport.ToSvg(ExportData(), color, backgroundColor);
    }

    /// <summary>Exports the current signature as an anti-aliased RGBA PNG byte array with zero external dependencies.</summary>
    public byte[] ToPng(Color? inkColor = null, Color? backgroundColor = null, int scale = 1)
    {
        var resolvedInk = inkColor ?? (_inkColor.A > 0 ? _inkColor : ArcThemeManager.PeekTokens().Foreground);
        return SignatureExport.ToPng(ExportData(), resolvedInk, backgroundColor, scale);
    }

    protected override Node Build()
    {
        _buildCount++;
        var internalStrokes = _strokes.Value;
        var redoStack = _redoStack.Value;

        // Track external Data prop cleanly without mutating State<T> inside Build (no AW1005)
        SignatureStroke[] strokes;
        if (Data is not null)
        {
            if (!ReferenceEquals(_lastDataProp, Data))
            {
                _lastDataProp = Data;
                _cachedStrokePaths.Clear();
                _cachedStrokesRef = null;
            }
            strokes = ReadOnly ? CopyDataStrokesCached(Data) : (internalStrokes.Length > 0 ? internalStrokes : CopyDataStrokesCached(Data));
        }
        else
        {
            _lastDataProp = null;
            strokes = internalStrokes;
        }

        var tokens = ArcThemeManager.Tokens;
        var inkColor = tokens.Foreground;
        var guideColor = tokens.BorderStrong;
        float strokeWidth = Math.Max(0.5f, StrokeWidth);
        float canvasW = Math.Max(80f, Width);
        float canvasH = Math.Max(60f, Height);

        _inkColor = inkColor;
        _guideColor = guideColor;
        _strokeWidth = strokeWidth;

        if (!ReferenceEquals(_lastTokens, tokens)
            || !ReferenceEquals(_lastBuiltStrokes, strokes)
            || !_lastBuiltStrokeWidth.Equals(strokeWidth))
        {
            _lastTokens = tokens;
            _lastBuiltStrokes = strokes;
            _lastBuiltStrokeWidth = strokeWidth;
            _paintVersion++;
        }

        bool hasActive = _activeStroke is { Count: > 0 };
        bool hasInk = strokes.Length > 0 || hasActive;
        bool interactive = !Disabled && !ReadOnly;

        _drawDelegate ??= PaintCanvas;
        var surface = new DrawingSurface(_drawDelegate)
        {
            Key = "signature-surface",
            Ref = _surfaceRef,
            Width = canvasW,
            Height = canvasH,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            ClipToBounds = true,
            AriaLabel = ReadOnly ? "Signature preview" : "Signature canvas",
            Class = ArcParts.Cn(
                "block select-none",
                interactive ? "cursor-crosshair" : "cursor-default"),
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0:0.##}px; height: {1:0.##}px;",
                canvasW,
                canvasH),
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerUp,
        };

        var canvasWrapperChildren = new NodeList { surface };
        if (strokes.Length == 0)
        {
            canvasWrapperChildren.Add(new Div
            {
                Key = "signature-placeholder",
                Ref = _placeholderRef,
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Style = hasActive ? "opacity: 0;" : null,
                Children =
                [
                    new UIText(ReadOnly ? "No signature" : "Sign here") { Class = "text-sm font-medium text-muted select-none" },
                ],
            });
        }

        var canvasWrapper = new Div
        {
            Class = ArcParts.Cn(
                "relative overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
                Disabled ? "opacity-55 pointer-events-none" : null),
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", canvasW),
            Children = canvasWrapperChildren,
        };
        canvasWrapper.Attributes["data-slot"] = "arc-signature-canvas";
        canvasWrapper.Attributes["aria-disabled"] = Disabled ? "true" : "false";
        canvasWrapper.Attributes["aria-readonly"] = ReadOnly ? "true" : "false";

        var buttonList = new NodeList(3);
        if (ReadOnly)
        {
            if (ShowReplayButton)
            {
                var replayButton = new UIButton
                {
                    Disabled = Disabled || !hasInk,
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
                    OnClick = _ => Replay(),
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.Play, "size-3.5 pointer-events-none"),
                        new UIText("Replay"),
                    ],
                };
                replayButton.Attributes["type"] = "button";
                replayButton.Attributes["data-slot"] = "arc-signature-replay";
                buttonList.Add(replayButton);
            }
        }
        else
        {
            var undoButton = new UIButton
            {
                Disabled = Disabled || internalStrokes.Length == 0,
                Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
                OnClick = _ => Undo(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Undo2, "size-3.5 pointer-events-none"),
                    new UIText("Undo"),
                ],
            };
            undoButton.Attributes["type"] = "button";
            undoButton.Attributes["data-slot"] = "arc-signature-undo";
            buttonList.Add(undoButton);

            var redoButton = new UIButton
            {
                Disabled = Disabled || redoStack.Length == 0,
                Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
                OnClick = _ => Redo(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Redo2, "size-3.5 pointer-events-none"),
                    new UIText("Redo"),
                ],
            };
            redoButton.Attributes["type"] = "button";
            redoButton.Attributes["data-slot"] = "arc-signature-redo";
            buttonList.Add(redoButton);

            var clearButton = new UIButton
            {
                Disabled = Disabled || !hasInk,
                Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
                OnClick = _ => Clear(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Eraser, "size-3.5 pointer-events-none"),
                    new UIText("Clear"),
                ],
            };
            clearButton.Attributes["type"] = "button";
            clearButton.Attributes["data-slot"] = "arc-signature-clear";
            buttonList.Add(clearButton);
        }

        int displayCount = strokes.Length + (hasActive ? 1 : 0);
        string statusText = hasInk
            ? string.Format(CultureInfo.InvariantCulture, "{0} stroke{1}", displayCount, displayCount == 1 ? "" : "s")
            : ReadOnly
                ? "Read-only signature"
                : "Draw with mouse, touch, or pen";

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", canvasW),
            Children =
            [
                new UIText(statusText) { Class = "text-xs text-muted tabular-nums" },
                new Div { Class = "flex items-center gap-2", Children = buttonList },
            ],
        };

        var root = new Div
        {
            Class = ArcParts.Cn("inline-flex flex-col gap-2.5", Class),
            Children = [canvasWrapper, toolbar],
        };
        root.Attributes["data-slot"] = "arc-signature-pad";
        if (Disabled) root.Attributes["data-disabled"] = "true";
        if (ReadOnly) root.Attributes["data-readonly"] = "true";
        return root;
    }

    private SignatureStroke[]? _cachedDataStrokes;
    private SignatureData? _cachedDataSource;

    private SignatureStroke[] CopyDataStrokesCached(SignatureData data)
    {
        if (!ReferenceEquals(_cachedDataSource, data) || _cachedDataStrokes is null)
        {
            _cachedDataSource = data;
            _cachedDataStrokes = CopyDataStrokes(data);
        }
        return _cachedDataStrokes;
    }

    private SignatureStroke[] ActiveStrokesSnapshot()
    {
        var internalStrokes = _strokes.Peek();
        if (Data is not null)
        {
            return ReadOnly ? CopyDataStrokesCached(Data) : (internalStrokes.Length > 0 ? internalStrokes : CopyDataStrokesCached(Data));
        }
        return internalStrokes;
    }

    private static SignatureStroke[] CopyDataStrokes(SignatureData data)
    {
        var src = data.Strokes;
        if (src is null || src.Count == 0) return Array.Empty<SignatureStroke>();
        var result = new SignatureStroke[src.Count];
        for (int i = 0; i < src.Count; i++)
        {
            result[i] = src[i];
        }
        return result;
    }

    private void StopReplay()
    {
        _replaySchedule?.Dispose();
        _replaySchedule = null;
        _isReplaying = false;
        _replayProgress = 1.0;
    }

    private void OnReplayTick()
    {
        _replaySchedule = null;
        if (!_isReplaying || !IsMounted)
        {
            StopReplay();
            return;
        }
        _replayElapsedMs += 16.0;
        double p = Math.Clamp(_replayElapsedMs / _replayDurationMs, 0.0, 1.0);
        _replayProgress = p;
        InvalidateSurfacePaint();
        if (p >= 1.0)
        {
            _isReplaying = false;
            return;
        }
        if (Root?.Clock is { } clock)
        {
            _replayTick ??= OnReplayTick;
            _replaySchedule = clock.Schedule(s_replayStep, _replayTick);
        }
        else
        {
            StopReplay();
        }
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (Disabled || ReadOnly) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;

        StopReplay();
        e.PreventDefault();
        _activePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);

        bool pressureActive = PressureSensitive && IsPressureInput(e);
        float pressure = pressureActive ? Math.Clamp(e.Pressure, 0f, 1f) : 0.5f;
        var pt = ToLocalPoint(e, pressure);
        _activeStroke = new List<SignaturePoint>(64) { pt };
        _activeStrokeHasPressure = pressureActive;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _placeholderRef.Current?.SetStyleOverride("opacity", "0");
        InvalidateSurfacePaint();
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_activeStroke is null || e.PointerId != _activePointerId || Disabled || ReadOnly) return;

        bool pressureActive = PressureSensitive && IsPressureInput(e);
        if (pressureActive)
        {
            _activeStrokeHasPressure = true;
        }
        float pressure = _activeStrokeHasPressure && e.Pressure > 0f ? Math.Clamp(e.Pressure, 0f, 1f) : 0.5f;
        var pt = ToLocalPoint(e, pressure);
        var last = _activeStroke[_activeStroke.Count - 1];
        float dx = pt.X - last.X;
        float dy = pt.Y - last.Y;
        if (dx * dx + dy * dy < 1.5f) return;

        _activeStroke.Add(pt);
        InvalidateSurfacePaint();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_activeStroke is null || e.PointerId != _activePointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);

        var finishedPts = _activeStroke.ToArray();
        bool hasPressure = _activeStrokeHasPressure;
        VectorPath? promotedPath = !hasPressure
            && _activeStrokePath is not null
            && _activeStrokePathCount == finishedPts.Length
            && _activeStrokePathOx.Equals(_cachedOx)
            && _activeStrokePathOy.Equals(_cachedOy)
            ? _activeStrokePath
            : null;

        _activeStroke = null;
        _activeStrokeHasPressure = false;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _activePointerId = -1;

        if (finishedPts.Length > 0)
        {
            var prev = _strokes.Peek();
            var stroke = new SignatureStroke(finishedPts, Math.Max(0.5f, StrokeWidth), hasPressure);
            var next = new SignatureStroke[prev.Length + 1];
            Array.Copy(prev, next, prev.Length);
            next[prev.Length] = stroke;

            if (ReferenceEquals(_cachedStrokesRef, prev) && _cachedStrokePaths.Count == prev.Length && !float.IsNaN(_cachedOx))
            {
                _cachedStrokePaths.Add(hasPressure
                    ? null
                    : (promotedPath ?? (finishedPts.Length >= 2 ? BuildStrokePath(_cachedOx, _cachedOy, finishedPts) : null)));
                _cachedStrokesRef = next;
            }
            else
            {
                _cachedStrokesRef = null;
            }

            if (_redoStack.Peek().Length > 0)
            {
                _redoStack.Value = Array.Empty<SignatureStroke>();
            }
            _strokes.Value = next;
            InvalidateSurfacePaint();
            OnChanged?.Invoke();
        }
    }

    private static bool IsPressureInput(PointerEvent e)
        => e.PointerType == PointerType.Pen
            || (e.Pressure > 0f && MathF.Abs(e.Pressure - 0.5f) > 0.01f);

    private SignaturePoint ToLocalPoint(PointerEvent e, float pressure)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return new SignaturePoint(e.Position.X, e.Position.Y, pressure);
        }
        var bounds = el.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0f)
        {
            bounds = el.GetBoundingClientRect();
        }
        float x = Math.Clamp(e.Position.X - bounds.Left, 0f, Math.Max(0f, bounds.Width));
        float y = Math.Clamp(e.Position.Y - bounds.Top, 0f, Math.Max(0f, bounds.Height));
        return new SignaturePoint(x, y, pressure);
    }

    private void PaintCanvas(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        var dc = ctx.DrawingContext;
        var contentBox = ctx.ContentBox;
        var strokes = ActiveStrokesSnapshot();
        var activeStroke = _activeStroke;
        var inkColor = _inkColor;
        var guideColor = _guideColor;
        float strokeWidth = _strokeWidth;

        // Baseline guide line (cached by contentBox)
        if (_cachedGuidePath is null || _cachedGuideBox != contentBox)
        {
            _cachedGuideBox = contentBox;
            float guideY = contentBox.Top + contentBox.Height * 0.78f;
            float marginX = Math.Min(24f, contentBox.Width * 0.08f);
            var guideBuilder = new PathBuilder();
            guideBuilder.MoveTo(contentBox.Left + marginX, guideY);
            guideBuilder.LineTo(contentBox.Right - marginX, guideY);
            _cachedGuidePath = guideBuilder.ToPath();
        }
        dc.StrokePath(_cachedGuidePath, ArcColor.WithOpacity(guideColor, 0.55), s_guideStroke);

        float ox = contentBox.Left;
        float oy = contentBox.Top;

        // Determine replay point budget when actively replaying
        int remainingReplayPts = int.MaxValue;
        if (_isReplaying)
        {
            int totalPts = 0;
            for (int i = 0; i < strokes.Length; i++) totalPts += strokes[i].Points.Count;
            remainingReplayPts = Math.Max(0, (int)Math.Ceiling(totalPts * _replayProgress));
        }

        // Cache completed uniform stroke VectorPaths so drawing a new stroke never re-tessellates history
        if (!ReferenceEquals(_cachedStrokesRef, strokes) || !_cachedOx.Equals(ox) || !_cachedOy.Equals(oy) || _cachedStrokePaths.Count != strokes.Length)
        {
            _cachedStrokesRef = strokes;
            _cachedOx = ox;
            _cachedOy = oy;
            _cachedStrokePaths.Clear();
            if (_cachedStrokePaths.Capacity < strokes.Length)
            {
                _cachedStrokePaths.Capacity = strokes.Length;
            }
            for (int i = 0; i < strokes.Length; i++)
            {
                var s = strokes[i];
                _cachedStrokePaths.Add(!s.HasPressure && s.Points.Count >= 2 ? BuildStrokePath(ox, oy, s.Points) : null);
            }
        }

        for (int i = 0; i < strokes.Length; i++)
        {
            if (remainingReplayPts <= 0) break;

            var s = strokes[i];
            var pts = s.Points;
            if (pts.Count == 0) continue;

            float baseW = s.BaseWidth > 0f ? s.BaseWidth : strokeWidth;
            bool partial = _isReplaying && remainingReplayPts < pts.Count;
            int drawCount = partial ? remainingReplayPts : pts.Count;
            remainingReplayPts -= drawCount;

            if (drawCount == 1)
            {
                float r = SignatureExport.ComputeStrokeWidth(baseW, pts[0].Pressure, s.HasPressure) * 0.5f;
                dc.FillCircle(new Point(ox + pts[0].X, oy + pts[0].Y), r, inkColor);
            }
            else if (s.HasPressure)
            {
                DrawPressureStroke(dc, ox, oy, pts, drawCount, baseW, inkColor);
            }
            else if (!partial && _cachedStrokePaths[i] is { } path)
            {
                dc.StrokePath(path, inkColor, new Stroke(baseW, StrokeCap.Round, StrokeJoin.Round));
            }
            else
            {
                var slicePath = BuildStrokePathCount(ox, oy, pts, drawCount);
                dc.StrokePath(slicePath, inkColor, new Stroke(baseW, StrokeCap.Round, StrokeJoin.Round));
            }
        }

        if (activeStroke is { Count: > 0 })
        {
            if (activeStroke.Count == 1)
            {
                float r = SignatureExport.ComputeStrokeWidth(strokeWidth, activeStroke[0].Pressure, _activeStrokeHasPressure) * 0.5f;
                dc.FillCircle(new Point(ox + activeStroke[0].X, oy + activeStroke[0].Y), r, inkColor);
            }
            else if (_activeStrokeHasPressure)
            {
                DrawPressureStroke(dc, ox, oy, activeStroke, activeStroke.Count, strokeWidth, inkColor);
            }
            else
            {
                if (_activeStrokePath is null
                    || _activeStrokePathCount != activeStroke.Count
                    || !_activeStrokePathOx.Equals(ox)
                    || !_activeStrokePathOy.Equals(oy))
                {
                    _activeStrokePath = BuildStrokePath(ox, oy, activeStroke);
                    _activeStrokePathCount = activeStroke.Count;
                    _activeStrokePathOx = ox;
                    _activeStrokePathOy = oy;
                }
                dc.StrokePath(_activeStrokePath, inkColor, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
            }
        }
    }

    private static void DrawPressureStroke(
        DrawingContext dc,
        float ox,
        float oy,
        IReadOnlyList<SignaturePoint> points,
        int count,
        float baseWidth,
        Color inkColor)
    {
        for (int i = 0; i < count - 1; i++)
        {
            var a = points[i];
            var b = points[i + 1];
            float avgP = (a.Pressure + b.Pressure) * 0.5f;
            float segW = SignatureExport.ComputeStrokeWidth(baseWidth, avgP, hasPressure: true);
            var pb = new PathBuilder();
            pb.MoveTo(ox + a.X, oy + a.Y);
            pb.LineTo(ox + b.X, oy + b.Y);
            var seg = pb.ToPath();
            dc.StrokePath(seg, inkColor, new Stroke(segW, StrokeCap.Round, StrokeJoin.Round));
        }
    }

    private static VectorPath BuildStrokePath(float ox, float oy, IReadOnlyList<SignaturePoint> points)
        => BuildStrokePathCount(ox, oy, points, points.Count);

    private static VectorPath BuildStrokePathCount(float ox, float oy, IReadOnlyList<SignaturePoint> points, int count)
    {
        var pb = new PathBuilder();
        pb.MoveTo(ox + points[0].X, oy + points[0].Y);

        if (count == 2)
        {
            pb.LineTo(ox + points[1].X, oy + points[1].Y);
        }
        else
        {
            for (int i = 1; i < count - 1; i++)
            {
                var curr = new Point(ox + points[i].X, oy + points[i].Y);
                var next = new Point(ox + points[i + 1].X, oy + points[i + 1].Y);
                var mid = new Point((curr.X + next.X) * 0.5f, (curr.Y + next.Y) * 0.5f);
                pb.QuadTo(curr, mid);
            }
            var last = points[count - 1];
            pb.LineTo(ox + last.X, oy + last.Y);
        }

        return pb.ToPath();
    }

    private static string FormatHexColor(Color c)
    {
        byte r = (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");
    }
}
