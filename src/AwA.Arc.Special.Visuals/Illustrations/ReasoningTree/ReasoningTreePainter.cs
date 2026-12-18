using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Bounded per-<see cref="TextEngine"/> layout cache for <see cref="ReasoningTreePainter"/> so steady-state
/// animation frames allocate zero text layouts. Mirrors <c>TKCode.Arc.ReasoningTreeTextCache</c>.
/// </summary>
internal sealed class ReasoningTreeTextCache
{
    public const int Capacity = 768;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct Key(
        string Text,
        int SizeTenths,
        FontWeight Weight,
        int WidthPx,
        int MaxLines,
        int LineHeightTenths,
        TextAlign Align,
        int LetterSpacingHundredths,
        bool Tabular);

    private TextEngine? _engine;
    private readonly Dictionary<Key, TextLayout> _layouts = new(128);

    public int Misses { get; private set; }

    public void EnsureEngine(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine))
        {
            return;
        }
        _engine = engine;
        _layouts.Clear();
    }

    public TextLayout Get(
        TextEngine engine,
        string text,
        float size,
        FontWeight weight,
        float maxWidth,
        int maxLines = 1,
        float lineHeight = float.NaN,
        TextAlign alignment = TextAlign.Left,
        float letterSpacing = 0f,
        bool tabular = false)
    {
        EnsureEngine(engine);
        float width = float.IsFinite(maxWidth) ? MathF.Max(1f, MathF.Floor(maxWidth)) : float.PositiveInfinity;
        int widthPx = float.IsFinite(width) ? (int)width : -1;
        int sizeTenths = (int)MathF.Round(size * 10f);
        int lhTenths = float.IsNaN(lineHeight) ? -1 : (int)MathF.Round(lineHeight * 10f);
        int lsHundredths = (int)MathF.Round(letterSpacing * 100f);

        var key = new Key(text, sizeTenths, weight, widthPx, maxLines, lhTenths, alignment, lsHundredths, tabular);
        if (_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_layouts.Count >= Capacity)
        {
            _layouts.Clear();
        }

        var textStyle = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = size,
            FontWeight = weight,
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            Features = tabular ? s_tabularFeatures : [],
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = textStyle,
            TextAlign = alignment,
            MaxLines = maxLines,
            WhiteSpace = maxLines == 1 ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = float.IsFinite(width) ? ParagraphStyle.HorizontalEllipsis : null,
            LineHeight = float.IsNaN(lineHeight) ? LineHeight.Normal : LineHeight.Pixels(lineHeight),
        };
        var layout = engine.CreateLayout(text, paraStyle, width);
        _layouts[key] = layout;
        Misses++;
        return layout;
    }
}

/// <summary>
/// High-craft <see cref="DrawingSurface"/> renderer and stage geometry manager for <see cref="ReasoningTree"/>,
/// faithfully porting official <c>ReasoningTreeStage</c>, <c>ReasoningTreeNode</c>, <c>ReasoningTreeTag</c>,
/// <c>ReasoningTreeStatus</c>, and <c>ReasoningTreePalette</c> with OKLab color mixes and zero DOM rebuilds.
/// </summary>
internal sealed class ReasoningTreePainter
{
    // Node geometry (exact official ReasoningTreeNode constants)
    private const float CardRadius = 12f;
    private const float WidePadding = 12f;
    private const float NarrowPadding = 10f;
    private const float LabelLine = 16f;
    private const float ScoreLine = 14f;
    private const float RowGap = 7f;
    private const float DigitsWidth = 26f;
    private const float DigitsGap = 8f;
    private const float CheckSize = 14f;
    private const float CheckGap = 6f;
    private const float TrackHeight = 3f;
    private const float NarrowTrackHeight = 2f;
    private const float NarrowTrackBottom = 8f;
    private const float NarrowBottomPadding = 6f;
    private const float FocusOffset = 3f;

    // Floating inspection tag geometry (exact official ReasoningTreeTag constants)
    private const float MaxBubbleWidth = 264f;
    private const float TagPadX = 10f;
    private const float TagPadTop = 7f;
    private const float TagPadBottom = 8f;
    private const float TagRadius = 10f;
    private const float TagBodyLine = 17.4f;
    private const float TagMetaLine = 16.8f;
    private const float TagLineGap = 2f;
    private const float TagMetaOpacity = 0.68f;
    private const float TagOffset = 8f;
    private const float TagRise = 3f;
    private const double TagEnterSeconds = 0.16;

    // Narrow stage height transition (480ms)
    private const double HeightTweenSeconds = 0.48;

    // Header status quiet swap (old fades 100ms, new rises 2px in 160ms)
    private const double StatusOutSeconds = 0.10;
    private const double StatusInSeconds = 0.16;

    private static readonly Stroke s_cardBorderStroke = new(1f);
    private static readonly Stroke s_edgeStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pathStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_sheenStroke = new(2.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2f);

    private readonly ReasoningTreeTextCache _texts = new();
    private readonly ReasoningTreePath _bestPath = new();

    private ReasoningTreeModel? _model;
    private ReasoningTreeResult? _result;
    private ReasoningTreeLabels _labels = new();
    private ReasoningTreeLabels? _cachedLabels;
    private string[] _digits = [];
    private string[] _columns = [];

    private Rect[] _rects = [];
    private ReasoningTreePath[] _edges = [];
    private ReasoningTreeChannel[] _y = [];
    private bool[] _wasShown = [];
    private int[] _order = [];
    private ReasoningTreeChannel _height;
    private double _wideHeight = ReasoningTreeLayout.ContentTop + ReasoningTreeLayout.RootHeight;
    private double _layoutWidth = -1.0;
    private bool _layoutDirty = true;
    private bool _heightSet;

    // Tag animation state
    private int _activeTag = -1;
    private double _tagShownAt = double.NegativeInfinity;

    // Header status swap state
    private ReasoningTreeStatusSnapshot _currentStatus = new("Ready", ReasoningTreeStatusIcon.None, ReasoningTreeStatusTone.Neutral, 14f, false);
    private ReasoningTreeStatusSnapshot _prevStatus = new("Ready", ReasoningTreeStatusIcon.None, ReasoningTreeStatusTone.Neutral, 14f, false);
    private double _statusChangedAt = double.NegativeInfinity;
    private bool _hasStatus;

    public bool IsWide { get; private set; } = true;
    public double WideHeight => _wideHeight;
    public double StageWidth => _layoutWidth > 0 ? _layoutWidth : 694.0;
    public int[] OutlineOrder => _order;
    public int TextCacheMisses => _texts.Misses;

    public Rect RectOf(int index) => index >= 0 && index < _rects.Length ? _rects[index] : default;

    public double CurrentTop(int index, double now) =>
        index >= 0 && index < _rects.Length ? (IsWide ? _rects[index].Y : _y[index].Value(now)) : 0.0;

    public Rect CurrentRect(int index, double now)
    {
        if (index < 0 || index >= _rects.Length) return default;
        var r = _rects[index];
        if (IsWide || index >= _y.Length) return r;
        return new Rect(r.X, (float)_y[index].Value(now), r.Width, r.Height);
    }

    public double DesiredHeight(double width, double now)
    {
        EnsureLayout(width, now, animate: false);
        return IsWide ? _wideHeight : Math.Max(ReasoningTreeLayout.NarrowRootHeight, _height.Value(now));
    }

    public void SetLabels(ReasoningTreeLabels labels) => _labels = labels;

    public void SetModel(
        ReasoningTreeModel model,
        IReadOnlyList<ReasoningTreeResult> allResults,
        ReasoningTreeResult result,
        ReasoningTreeLabels labels,
        double now,
        bool animate)
    {
        bool treeChanged = !ReferenceEquals(model, _model);
        bool resultChanged = !ReferenceEquals(result, _result);
        _model = model;
        _result = result;
        _labels = labels;
        EnsureTexts();

        if (treeChanged)
        {
            int count = model.Nodes.Count;
            _rects = new Rect[count];
            _y = new ReasoningTreeChannel[count];
            _wasShown = new bool[count];
            _edges = new ReasoningTreePath[count];
            for (int i = 0; i < count; i++)
            {
                _edges[i] = new ReasoningTreePath();
            }
            _wideHeight = ReasoningTreeLayout.WideHeight(model, allResults);
            _activeTag = -1;
        }

        if (treeChanged || resultChanged)
        {
            _order = ReasoningTreeLayout.OutlineOrder(model, result);
            double target = ReasoningTreeLayout.NarrowHeight(result);
            if (!_heightSet || !animate || IsWide)
            {
                _height.Jump(target);
                _heightSet = true;
            }
            else if (Math.Abs(_height.Target - target) > 0.5)
            {
                _height.Tween(target, now, HeightTweenSeconds, ReasoningTreeEase.Standard);
            }
            _layoutDirty = true;
        }
    }

    public void SetActiveTag(int nodeIndex, double now)
    {
        if (nodeIndex == _activeTag) return;
        _activeTag = nodeIndex;
        _tagShownAt = now;
    }

    public void SetStatus(ReasoningTreeStatusSnapshot next, double now, bool animate)
    {
        if (!_hasStatus)
        {
            _currentStatus = next;
            _prevStatus = next;
            _statusChangedAt = double.NegativeInfinity;
            _hasStatus = true;
            return;
        }
        if (next == _currentStatus)
        {
            return;
        }
        _prevStatus = _currentStatus;
        _currentStatus = next;
        _statusChangedAt = animate ? now : double.NegativeInfinity;
    }

    public void SyncAfterBeat(ReasoningTreeScene scene, double now, bool animate)
    {
        if (_model is null || _result is null) return;
        if (_layoutWidth > 0)
        {
            EnsureLayout(_layoutWidth, now, animate);
        }
        if (!IsWide)
        {
            UpdateNarrowTargets(scene, now, animate, rebuild: false);
        }
        BuildBestPath(scene);
    }

    public double RemainingAnimationSeconds(ReasoningTreeScene scene, double now, bool animate)
    {
        double rem = Math.Max(0.0, scene.BusyUntil - now);
        if (!IsWide)
        {
            if (_height.IsMoving(now))
            {
                rem = Math.Max(rem, 0.12);
            }
            for (int i = 1; i < _y.Length; i++)
            {
                if (_y[i].IsMoving(now))
                {
                    rem = Math.Max(rem, 0.12);
                    break;
                }
            }
        }
        if (_activeTag >= 0 && animate)
        {
            double tagRem = (_tagShownAt + TagEnterSeconds + 0.02) - now;
            if (tagRem > 0) rem = Math.Max(rem, tagRem);
        }
        if (animate && !double.IsNegativeInfinity(_statusChangedAt))
        {
            double statusRem = (_statusChangedAt + StatusInSeconds + 0.02) - now;
            if (statusRem > 0) rem = Math.Max(rem, statusRem);
        }
        foreach (var state in scene.Nodes)
        {
            if (!state.IsShown && now < state.CollapseAt)
            {
                rem = Math.Max(rem, state.CollapseAt - now);
            }
        }
        return rem;
    }

    /// <summary>Hit-tests visible nodes at stage-local coordinates, returning node index or -1.</summary>
    public int HitTestNode(Point localPoint, ReasoningTreeScene scene, double now)
    {
        if (_model is null) return -1;
        for (int i = _rects.Length - 1; i >= 0; i--)
        {
            if (i > 0 && i < scene.Nodes.Length && !scene.Nodes[i].IsShown)
            {
                continue;
            }
            var rect = CurrentRect(i, now);
            if (rect.Contains(localPoint))
            {
                return i;
            }
        }
        return -1;
    }

    public string DigitText(int hundredths)
    {
        EnsureTexts();
        return _digits[Math.Clamp(hundredths, 0, 99)];
    }

    public string ColumnName(int column)
    {
        EnsureTexts();
        return _columns[Math.Clamp(column, 0, _columns.Length - 1)];
    }

    public string MetaOf(int index, ReasoningTreeScene scene)
    {
        if (_model is null || index < 0 || index >= _model.Nodes.Count || index >= scene.Nodes.Length)
        {
            return string.Empty;
        }
        if (index == 0)
        {
            return _labels.QuestionMeta;
        }
        var data = _model.Nodes[index];
        var state = scene.Nodes[index];
        string? fate = state.Fate switch
        {
            ReasoningThoughtFate.Scored => _labels.FateScored,
            ReasoningThoughtFate.Kept => _labels.FateKept,
            ReasoningThoughtFate.Pruned => _labels.FatePruned,
            ReasoningThoughtFate.OnPath => _labels.FateOnPath,
            ReasoningThoughtFate.Answer => _labels.FateAnswer,
            _ => null,
        };
        return fate is null ? _labels.NotScored : _labels.ScoreMeta(DigitText(data.Hundredths), fate);
    }

    private void EnsureTexts()
    {
        if (ReferenceEquals(_cachedLabels, _labels) && _digits.Length == 100)
        {
            return;
        }
        _cachedLabels = _labels;
        _digits = new string[100];
        for (int i = 0; i < 100; i++)
        {
            _digits[i] = _labels.FormatScore(i / 100.0);
        }
        _columns = new string[ReasoningTreeScene.ColumnCount];
        for (int c = 0; c < _columns.Length; c++)
        {
            _columns[c] = c == 0 ? _labels.QuestionColumn : _labels.DepthColumn(c);
        }
    }

    private void EnsureLayout(double width, double now, bool animate, ReasoningTreeScene? scene = null)
    {
        width = Math.Max(120.0, width);
        bool wide = ReasoningTreeLayout.IsWide(width);
        if (!_layoutDirty && Math.Abs(width - _layoutWidth) <= 0.5 && wide == IsWide)
        {
            return;
        }
        bool modeChanged = wide != IsWide;
        _layoutDirty = false;
        _layoutWidth = width;
        IsWide = wide;

        if (_model is null || _result is null)
        {
            return;
        }

        if (wide)
        {
            _rects = ReasoningTreeLayout.Wide(_model, _result, width, _wideHeight);
            for (int i = 1; i < _rects.Length; i++)
            {
                int parent = _model.Nodes[i].Parent;
                ReasoningTreeLayout.WideEdge(_edges[i], _rects[parent], _rects[i]);
            }
            for (int i = 0; i < _y.Length && i < _rects.Length; i++)
            {
                _y[i].Jump(_rects[i].Y);
            }
        }
        else
        {
            if (modeChanged)
            {
                _height.Jump(ReasoningTreeLayout.NarrowHeight(_result));
            }
            if (scene is not null)
            {
                UpdateNarrowTargets(scene, now, animate: false, rebuild: true);
            }
            else
            {
                // Initial layout before scene sync: position nodes along outline order
                int row = 0;
                for (int k = 0; k < _order.Length; k++)
                {
                    int idx = _order[k];
                    var data = _model.Nodes[idx];
                    _rects[idx] = ReasoningTreeLayout.NarrowRect(data, idx == 0 ? 0 : row, width);
                    _y[idx].Jump(_rects[idx].Y);
                    if (idx > 0) row++;
                }
            }
        }

        if (scene is not null)
        {
            BuildBestPath(scene);
        }
    }

    private void UpdateNarrowTargets(ReasoningTreeScene scene, double now, bool animate, bool rebuild)
    {
        if (_model is null || _result is null) return;
        double width = _layoutWidth > 0 ? _layoutWidth : 400.0;
        int row = 0;
        bool[] placed = new bool[_model.Nodes.Count];
        var settleSpring = ArcMotionPresets.Get(ArcSpring.Settle);

        foreach (int index in _order)
        {
            var data = _model.Nodes[index];
            placed[index] = true;
            if (index == 0)
            {
                _rects[0] = ReasoningTreeLayout.NarrowRect(data, 0, width);
                _y[0].Jump(0.0);
                continue;
            }
            bool shown = index < scene.Nodes.Length && scene.Nodes[index].IsShown;
            var rect = ReasoningTreeLayout.NarrowRect(data, row, width);
            if (shown)
            {
                row++;
            }
            if (Math.Abs(rect.Y - _y[index].Target) > 0.01 || rebuild)
            {
                if (animate && shown && _wasShown[index] && !rebuild)
                {
                    _y[index].Spring(rect.Y, now, settleSpring);
                }
                else
                {
                    _y[index].Jump(rect.Y);
                }
            }
            else if (!shown || !_wasShown[index])
            {
                _y[index].Jump(rect.Y);
            }
            _rects[index] = rect;
            _wasShown[index] = shown;
        }

        for (int i = 1; i < placed.Length; i++)
        {
            if (!placed[i])
            {
                _rects[i] = ReasoningTreeLayout.NarrowRect(_model.Nodes[i], row, width);
                _y[i].Jump(_rects[i].Y);
                _wasShown[i] = false;
            }
        }
    }

    private void BuildBestPath(ReasoningTreeScene scene)
    {
        if (_result is null || !scene.HasPath || _rects.Length == 0)
        {
            _bestPath.Clear();
            return;
        }
        var chain = new List<Rect>(_result.Path.Length + 1) { _rects[0] };
        foreach (int index in _result.Path)
        {
            if (index >= 0 && index < _rects.Length)
            {
                chain.Add(_rects[index]);
            }
        }
        if (IsWide)
        {
            ReasoningTreeLayout.WidePath(_bestPath, chain);
        }
        else
        {
            ReasoningTreeLayout.NarrowPath(_bestPath, chain);
        }
    }

    // ------------------------------------------------------------------ Header Status Painting

    public void PaintStatus(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        double now,
        bool animate)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        double elapsed = now - _statusChangedAt;
        bool swapping = animate && !double.IsNegativeInfinity(_statusChangedAt) && elapsed < StatusInSeconds && _prevStatus != _currentStatus;
        if (swapping)
        {
            double outT = Math.Clamp(elapsed / StatusOutSeconds, 0.0, 1.0);
            float outOpacity = (float)(1.0 - ReasoningTreeEasings.Evaluate(ReasoningTreeEase.Standard, outT));
            if (outOpacity > 0.01f)
            {
                PaintStatusEntry(dc, bounds, textEngine, tokens, _prevStatus, now, animate, outOpacity, dy: 0f);
            }
            double inT = Math.Clamp(elapsed / StatusInSeconds, 0.0, 1.0);
            double eased = ReasoningTreeEasings.Evaluate(ReasoningTreeEase.Standard, inT);
            float inOpacity = (float)eased;
            float riseY = (float)(2.0 * (1.0 - eased));
            if (inOpacity > 0.01f)
            {
                PaintStatusEntry(dc, bounds, textEngine, tokens, _currentStatus, now, animate, inOpacity, dy: riseY);
            }
        }
        else
        {
            PaintStatusEntry(dc, bounds, textEngine, tokens, _currentStatus, now, animate, 1f, dy: 0f);
        }
    }

    private void PaintStatusEntry(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        ReasoningTreeStatusSnapshot entry,
        double now,
        bool animate,
        float opacity,
        float dy)
    {
        if (string.IsNullOrEmpty(entry.Text)) return;

        var layout = _texts.Get(textEngine, entry.Text, 14f, FontWeight.Normal, float.PositiveInfinity, maxLines: 1, lineHeight: 20f);
        bool hasIcon = entry.Icon != ReasoningTreeStatusIcon.None;
        float iconW = hasIcon ? entry.IconSize : 0f;
        float gap = hasIcon ? 6f : 0f;
        float totalW = iconW + gap + layout.Width;
        float startX = bounds.Right - totalW;
        float centerY = bounds.Y + bounds.Height * 0.5f + dy;

        bool needLayer = opacity < 0.995f;
        if (needLayer)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, bounds.Inflate(4f)));
        }

        if (hasIcon)
        {
            Color iconColor = entry.Tone switch
            {
                ReasoningTreeStatusTone.Success => tokens.Success,
                ReasoningTreeStatusTone.Muted => tokens.TextMuted,
                _ => tokens.TextSecondary,
            };
            var iconDoc = entry.Icon == ReasoningTreeStatusIcon.CircleCheck ? ArcIcons.CircleCheck : ArcIcons.Pause;
            iconDoc.Draw(dc, new Rect(startX, centerY - iconW * 0.5f, iconW, iconW),
                new SvgRenderOptions { CurrentColor = iconColor, ClipToViewport = false });
        }

        var textOrigin = new Point(startX + iconW + gap, centerY - layout.Height * 0.5f);
        if (entry.IsBusy && animate)
        {
            PaintShimmerText(dc, layout, textOrigin, tokens.TextSecondary, tokens.Foreground, now);
        }
        else
        {
            layout.Paint(dc, textOrigin, new Paint(tokens.TextSecondary));
        }

        if (needLayer)
        {
            dc.PopLayer();
        }
    }

    // ------------------------------------------------------------------ Main Tree Stage Painting

    public double PaintStage(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        ReasoningTreeScene scene,
        ArcDesignTokens tokens,
        Color? accentOverride,
        int focusedNode,
        bool showFocusRing,
        double now,
        bool animate)
    {
        if (_model is null || _result is null || bounds.Width <= 8f)
        {
            return _wideHeight;
        }

        EnsureTexts();
        EnsureLayout(bounds.Width, now, animate, scene);

        // Derived OKLab palette (exact match to TKCode.Arc.ReasoningTreePalette.Capture)
        Color surface = tokens.Surface;
        Color surfaceMuted = tokens.SurfaceMuted;
        Color border = tokens.Border;
        Color borderStrong = tokens.BorderStrong;
        Color foreground = tokens.Foreground;
        Color secondary = tokens.TextSecondary;
        Color muted = tokens.TextMuted;
        Color success = tokens.Success;
        Color accent = accentOverride ?? tokens.Series1;
        Color focusRing = tokens.FocusRing;
        Color background = tokens.Background;
        bool isDark = tokens.IsDark;

        Color pathBorder = Oklch.MixOklab(border, accent, 0.6);
        Color answerFill = Oklch.MixOklab(surface, success, 0.07);
        Color answerBorder = Oklch.MixOklab(border, success, 0.55);
        Color sheenColor = isDark
            ? Oklch.MixOklab(foreground, accent, 0.3)
            : Oklch.MixOklab(Color.White, accent, 0.28);

        // 1. Headers & Edges (below cards)
        if (IsWide)
        {
            DrawHeaders(dc, textEngine, scene, bounds.Width, foreground, muted, now);
            DrawWideEdges(dc, scene, borderStrong, now);
        }
        else
        {
            DrawNarrowEdges(dc, scene, borderStrong, now);
        }

        // 2. Winning Path & Luminous Sheen (runs behind cards, exact z-order of official ReasoningTreeStage)
        DrawBestPath(dc, scene, accent, sheenColor, now);

        // 3. Node Cards (root + shown or fading-out thoughts)
        for (int i = 0; i < _model.Nodes.Count && i < scene.Nodes.Length && i < _rects.Length; i++)
        {
            var state = scene.Nodes[i];
            if (i > 0 && !state.IsShown && !(now < state.CollapseAt))
            {
                continue;
            }
            var rect = CurrentRect(i, now);
            bool hasKeyboardFocus = showFocusRing && focusedNode == i;
            DrawNodeCard(
                dc,
                textEngine,
                _model.Nodes[i],
                state,
                rect,
                surface,
                surfaceMuted,
                border,
                borderStrong,
                foreground,
                secondary,
                muted,
                success,
                accent,
                pathBorder,
                answerFill,
                answerBorder,
                focusRing,
                hasKeyboardFocus,
                now);
        }

        // 4. Floating Inspection Tag above all cards
        if (_activeTag >= 0 && _activeTag < _model.Nodes.Count && _activeTag < scene.Nodes.Length)
        {
            if (_activeTag == 0 || scene.Nodes[_activeTag].IsShown)
            {
                DrawTag(dc, textEngine, _activeTag, scene, bounds.Width, foreground, background, now, animate);
            }
        }

        return IsWide ? _wideHeight : Math.Max(ReasoningTreeLayout.NarrowRootHeight, _height.Value(now));
    }

    private void DrawHeaders(
        DrawingContext dc,
        TextEngine textEngine,
        ReasoningTreeScene scene,
        float stageWidth,
        Color foreground,
        Color muted,
        double now)
    {
        for (int c = 0; c < ReasoningTreeScene.ColumnCount; c++)
        {
            var (x, w) = ReasoningTreeLayout.Column(c, stageWidth);
            string name = ColumnName(c);
            double active = Math.Clamp(scene.ColumnActive[c].Value(now), 0.0, 1.0);
            Color titleColor = ArcSpecialParts.LerpColor(muted, foreground, (float)active);
            var titleLayout = _texts.Get(
                textEngine,
                name,
                12f,
                FontWeight.Medium,
                (float)(w * 0.6),
                maxLines: 1,
                lineHeight: (float)ReasoningTreeLayout.HeaderHeight,
                letterSpacing: -0.12f);
            titleLayout.Paint(dc, new Point((float)x, 0f), new Paint(titleColor));

            string? count = scene.CountText[c];
            double countOp = Math.Clamp(scene.CountOpacity[c].Value(now), 0.0, 1.0);
            if (count is not null && countOp > 0.005)
            {
                float slot = (float)(w * 0.55);
                var countLayout = _texts.Get(
                    textEngine,
                    count,
                    12f,
                    FontWeight.Normal,
                    slot,
                    maxLines: 1,
                    lineHeight: (float)ReasoningTreeLayout.HeaderHeight,
                    alignment: TextAlign.Left,
                    tabular: true);
                Color countColor = ArcSpecialParts.WithAlpha(muted, muted.A * (float)countOp);
                float rightX = (float)(x + w) - countLayout.Width;
                countLayout.Paint(dc, new Point(MathF.Max((float)(x + w - slot), rightX), 0f), new Paint(countColor));
            }
        }
    }

    private void DrawWideEdges(DrawingContext dc, ReasoningTreeScene scene, Color borderStrong, double now)
    {
        for (int i = 1; i < _edges.Length && i < scene.Nodes.Length; i++)
        {
            var state = scene.Nodes[i];
            if (!state.IsShown && !(now < state.CollapseAt))
            {
                continue;
            }
            double v = Math.Clamp(state.Edge.Value(now), 0.0, 1.0);
            if (v <= 0.002)
            {
                continue;
            }
            if (v >= 0.998)
            {
                dc.StrokePath(_edges[i].FullPath, borderStrong, s_edgeStroke);
            }
            else if (_edges[i].Slice(0.0, v * _edges[i].Length) is { } partial)
            {
                dc.StrokePath(partial, borderStrong, s_edgeStroke);
            }
        }
    }

    private void DrawNarrowEdges(DrawingContext dc, ReasoningTreeScene scene, Color borderStrong, double now)
    {
        if (_model is null) return;
        for (int i = 1; i < _model.Nodes.Count && i < scene.Nodes.Length && i < _rects.Length; i++)
        {
            var state = scene.Nodes[i];
            if (!state.IsShown && !(now < state.CollapseAt))
            {
                continue;
            }
            double v = Math.Clamp(state.Edge.Value(now), 0.0, 1.0);
            if (v <= 0.002)
            {
                continue;
            }
            int parent = _model.Nodes[i].Parent;
            double px = _rects[parent].X + ReasoningTreeLayout.ElbowInset;
            double top = _y[parent].Value(now) + _rects[parent].Height;
            double cy = _y[i].Value(now) + _rects[i].Height / 2.0;
            DrawElbow(dc, borderStrong, px, top, cy, _rects[i].X, v);
        }
    }

    private static void DrawElbow(DrawingContext dc, Color color, double x, double top, double cy, double end, double fraction)
    {
        double r = Math.Min(ReasoningTreeLayout.ElbowRadius, Math.Max(0.0, Math.Min(cy - top, end - x)));
        double down = Math.Max(0.0, cy - r - top);
        double corner = Math.PI * r / 2.0;
        double across = Math.Max(0.0, end - x - r);
        double total = down + corner + across;
        if (total <= 0.01) return;

        double left = fraction * total;
        var pb = new PathBuilder();
        pb.MoveTo((float)x, (float)top);

        double d = Math.Min(left, down);
        pb.LineTo((float)x, (float)(top + d));
        left -= d;

        if (left > 0.0)
        {
            const int pieces = 4;
            var prev = new Point((float)x, (float)(cy - r));
            for (int k = 1; k <= pieces && left > 0.0; k++)
            {
                double angle = Math.PI / 2.0 * k / pieces;
                var pt = new Point((float)(x + r - r * Math.Cos(angle)), (float)(cy - r + r * Math.Sin(angle)));
                double piece = corner / pieces;
                if (left < piece)
                {
                    double t = piece > 1e-6 ? left / piece : 1.0;
                    pt = new Point((float)(prev.X + (pt.X - prev.X) * t), (float)(prev.Y + (pt.Y - prev.Y) * t));
                }
                pb.LineTo(pt.X, pt.Y);
                left -= piece;
                prev = pt;
            }
        }

        if (left > 0.0)
        {
            pb.LineTo((float)(x + r + Math.Min(left, across)), (float)cy);
        }

        dc.StrokePath(pb.ToPath(), color, s_edgeStroke);
    }

    private void DrawBestPath(DrawingContext dc, ReasoningTreeScene scene, Color accent, Color sheenColor, double now)
    {
        if (!scene.HasPath || _bestPath.Length <= 0.01)
        {
            return;
        }
        double v = Math.Clamp(scene.PathDrawn.Value(now), 0.0, 1.0);
        if (v > 0.002)
        {
            if (v >= 0.999)
            {
                dc.StrokePath(_bestPath.FullPath, accent, s_pathStroke);
            }
            else if (_bestPath.Slice(0.0, v * _bestPath.Length) is { } partial)
            {
                dc.StrokePath(partial, accent, s_pathStroke);
            }
        }
        double sheenOp = Math.Clamp(scene.SheenOpacity.Value(now), 0.0, 1.0);
        if (sheenOp > 0.005 && v > 0.002)
        {
            double from = Math.Max(0.0, (v - ReasoningTreeScene.SheenLength) * _bestPath.Length);
            double to = v * _bestPath.Length;
            if (_bestPath.Slice(from, to) is { } sheenSlice)
            {
                Color c = ArcSpecialParts.WithAlpha(sheenColor, sheenColor.A * (float)sheenOp);
                dc.StrokePath(sheenSlice, c, s_sheenStroke);
            }
        }
    }

    private void DrawNodeCard(
        DrawingContext dc,
        TextEngine textEngine,
        ReasoningTreeNodeData data,
        ReasoningTreeNodeState state,
        Rect rect,
        Color surface,
        Color surfaceMuted,
        Color border,
        Color borderStrong,
        Color foreground,
        Color secondary,
        Color muted,
        Color success,
        Color accent,
        Color pathBorder,
        Color answerFill,
        Color answerBorder,
        Color focusRing,
        bool hasKeyboardFocus,
        double now)
    {
        bool isQuestion = data.Index == 0;
        double hover = Math.Clamp(state.Hover.Value(now), 0.0, 1.0);
        double opacity = Math.Clamp(state.Opacity.Value(now), 0.0, 1.0);
        if (state.Fate == ReasoningThoughtFate.Pruned)
        {
            opacity += hover * Math.Max(0.0, 0.8 - opacity);
        }
        if (opacity <= 0.005)
        {
            return;
        }

        double press = ReasoningTreeScene.Press(state, now);
        bool hasScale = Math.Abs(press - 1.0) > 0.0005;
        bool needLayer = opacity < 0.995;

        if (needLayer)
        {
            dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, rect.Inflate(8f)));
        }
        else if (hasScale)
        {
            dc.Save();
        }

        if (hasScale)
        {
            var m = Matrix3x2.CreateScale((float)press, (float)press, new Vector2(rect.Center.X, rect.Center.Y));
            dc.Transform(in m);
        }

        double answer = Math.Clamp(state.AnswerMix.Value(now), 0.0, 1.0);
        double path = Math.Clamp(state.Path.Value(now), 0.0, 1.0);
        Color fill = ArcSpecialParts.LerpColor(isQuestion ? surfaceMuted : surface, answerFill, (float)answer);
        Color cardBorder = ArcSpecialParts.LerpColor(border, borderStrong, (float)(hover * (1.0 - path) * (1.0 - answer)));
        cardBorder = ArcSpecialParts.LerpColor(cardBorder, pathBorder, (float)path);
        cardBorder = ArcSpecialParts.LerpColor(cardBorder, answerBorder, (float)answer);

        var cardShape = new RoundRect(
            new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f)),
            CardRadius - 0.5f);
        dc.FillRoundRect(cardShape, fill);
        dc.StrokeRoundRect(cardShape, cardBorder, s_cardBorderStroke);

        if (isQuestion)
        {
            DrawQuestionContent(dc, textEngine, data, rect, foreground);
        }
        else if (IsWide)
        {
            DrawWideThoughtContent(dc, textEngine, data, state, rect, border, borderStrong, foreground, secondary, muted, success, accent, now);
        }
        else
        {
            DrawNarrowThoughtContent(dc, textEngine, data, state, rect, border, borderStrong, foreground, secondary, muted, success, accent, now);
        }

        if (needLayer)
        {
            dc.PopLayer();
        }
        else if (hasScale)
        {
            dc.Restore();
        }

        if (hasKeyboardFocus)
        {
            var focusRect = new Rect(
                rect.X - FocusOffset,
                rect.Y - FocusOffset,
                rect.Width + 2f * FocusOffset,
                rect.Height + 2f * FocusOffset);
            dc.StrokeRoundRect(new RoundRect(focusRect, CardRadius + FocusOffset), focusRing, s_focusStroke);
        }
    }

    private void DrawQuestionContent(DrawingContext dc, TextEngine textEngine, ReasoningTreeNodeData data, Rect rect, Color foreground)
    {
        float innerW = MathF.Max(16f, rect.Width - 2f * WidePadding);
        var layout = _texts.Get(
            textEngine,
            data.Label,
            14f,
            FontWeight.Medium,
            innerW,
            maxLines: IsWide ? 3 : 1,
            lineHeight: 20f,
            letterSpacing: -0.14f);
        float y = rect.Y + MathF.Round((rect.Height - layout.Height) * 0.5f);
        layout.Paint(dc, new Point(rect.X + WidePadding, y), new Paint(foreground));
    }

    private void DrawWideThoughtContent(
        DrawingContext dc,
        TextEngine textEngine,
        ReasoningTreeNodeData data,
        ReasoningTreeNodeState state,
        Rect rect,
        Color border,
        Color borderStrong,
        Color foreground,
        Color secondary,
        Color muted,
        Color success,
        Color accent,
        double now)
    {
        float inner = MathF.Max(16f, rect.Width - 2f * WidePadding);
        float top = rect.Y + (rect.Height - (LabelLine + RowGap + ScoreLine)) * 0.5f;
        float reserve = data.Depth == ReasoningTreeModel.MaxDepth ? CheckSize + CheckGap : 0f;

        var label = _texts.Get(
            textEngine,
            data.Label,
            12f,
            FontWeight.Medium,
            MathF.Max(8f, inner - reserve),
            maxLines: 1,
            lineHeight: LabelLine,
            letterSpacing: -0.12f);
        label.Paint(dc, new Point(rect.X + WidePadding, top), new Paint(foreground));

        DrawCheck(dc, state, rect.Right - WidePadding - CheckSize * 0.5f, top + LabelLine * 0.5f, success, now);

        float rowTop = top + LabelLine + RowGap;
        float trackWidth = MathF.Max(0f, inner - DigitsGap - DigitsWidth);
        float trackY = rowTop + (ScoreLine - TrackHeight) * 0.5f;
        DrawScoreBar(dc, state, new Rect(rect.X + WidePadding, trackY, trackWidth, TrackHeight), border, borderStrong, muted, accent, success, now);
        DrawScoreDigits(dc, textEngine, state, rect.Right - WidePadding - DigitsWidth, rowTop, muted, secondary, now);
    }

    private void DrawNarrowThoughtContent(
        DrawingContext dc,
        TextEngine textEngine,
        ReasoningTreeNodeData data,
        ReasoningTreeNodeState state,
        Rect rect,
        Color border,
        Color borderStrong,
        Color foreground,
        Color secondary,
        Color muted,
        Color success,
        Color accent,
        double now)
    {
        float rowCenter = rect.Y + (rect.Height - NarrowBottomPadding) * 0.5f;
        float digitsX = rect.Right - NarrowPadding - DigitsWidth;
        bool isAnswer = state.Fate == ReasoningThoughtFate.Answer;
        float reserve = isAnswer ? CheckSize + CheckGap : 0f;
        float labelWidth = MathF.Max(8f, digitsX - DigitsGap - reserve - (rect.X + NarrowPadding));

        var label = _texts.Get(
            textEngine,
            data.Label,
            12f,
            FontWeight.Medium,
            labelWidth,
            maxLines: 1,
            lineHeight: LabelLine,
            letterSpacing: -0.12f);
        label.Paint(dc, new Point(rect.X + NarrowPadding, rowCenter - LabelLine * 0.5f), new Paint(foreground));

        if (isAnswer)
        {
            DrawCheck(dc, state, digitsX - DigitsGap - CheckSize * 0.5f, rowCenter, success, now);
        }

        DrawScoreDigits(dc, textEngine, state, digitsX, rowCenter - ScoreLine * 0.5f, muted, secondary, now);

        float trackY = rect.Bottom - NarrowTrackBottom - NarrowTrackHeight;
        DrawScoreBar(
            dc,
            state,
            new Rect(rect.X + NarrowPadding, trackY, MathF.Max(0f, rect.Width - 2f * NarrowPadding), NarrowTrackHeight),
            border,
            borderStrong,
            muted,
            accent,
            success,
            now);
    }

    private static void DrawScoreBar(
        DrawingContext dc,
        ReasoningTreeNodeState state,
        Rect track,
        Color border,
        Color borderStrong,
        Color muted,
        Color accent,
        Color success,
        double now)
    {
        if (track.Width <= 0.5f) return;
        float radius = track.Height * 0.5f;
        dc.FillRoundRect(new RoundRect(track, radius), border);

        float fillW = (float)Math.Clamp(state.Fill.Value(now), 0.0, 1.0) * track.Width;
        if (fillW <= 0.25f) return;

        Color barColor = ArcSpecialParts.LerpColor(muted, accent, (float)Math.Clamp(state.Kept.Value(now), 0.0, 1.0));
        barColor = ArcSpecialParts.LerpColor(barColor, borderStrong, (float)Math.Clamp(state.Pruned.Value(now), 0.0, 1.0));
        barColor = ArcSpecialParts.LerpColor(barColor, success, (float)Math.Clamp(state.AnswerBar.Value(now), 0.0, 1.0));
        dc.FillRoundRect(new RoundRect(new Rect(track.X, track.Y, fillW, track.Height), radius), barColor);
    }

    private void DrawScoreDigits(
        DrawingContext dc,
        TextEngine textEngine,
        ReasoningTreeNodeState state,
        float slotX,
        float y,
        Color muted,
        Color secondary,
        double now)
    {
        double opacity = Math.Clamp(state.Digits.Value(now), 0.0, 1.0);
        if (opacity <= 0.005) return;

        string text = DigitText(ReasoningTreeSearch.Hundredths(state.Count.Value(now)));
        double emphasis = Math.Clamp(Math.Max(state.Kept.Value(now), state.AnswerBar.Value(now)), 0.0, 1.0);
        Color color = ArcSpecialParts.LerpColor(muted, secondary, (float)emphasis);
        color = ArcSpecialParts.WithAlpha(color, color.A * (float)opacity);

        var layout = _texts.Get(
            textEngine,
            text,
            12f,
            FontWeight.Normal,
            float.PositiveInfinity,
            maxLines: 1,
            lineHeight: ScoreLine,
            tabular: true);
        float right = slotX + DigitsWidth;
        layout.Paint(dc, new Point(right - layout.Width, y), new Paint(color));
    }

    private static void DrawCheck(DrawingContext dc, ReasoningTreeNodeState state, float cx, float cy, Color success, double now)
    {
        double opacity = Math.Clamp(state.Check.Value(now), 0.0, 1.0);
        if (opacity <= 0.005) return;

        float scale = (float)Math.Clamp(state.CheckScale.Value(now), 0.1, 2.0);
        float size = CheckSize * scale;
        Color c = ArcSpecialParts.WithAlpha(success, success.A * (float)opacity);
        ArcIcons.CircleCheck.Draw(
            dc,
            new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size),
            new SvgRenderOptions { CurrentColor = c, ClipToViewport = false });
    }

    private void DrawTag(
        DrawingContext dc,
        TextEngine textEngine,
        int anchor,
        ReasoningTreeScene scene,
        float stageWidth,
        Color foreground,
        Color background,
        double now,
        bool animate)
    {
        if (_model is null) return;
        var data = _model.Nodes[anchor];
        string bodyText = data.Text;
        string metaText = MetaOf(anchor, scene);

        float maxInner = MaxBubbleWidth - 2f * TagPadX;
        var body = _texts.Get(textEngine, bodyText, 12f, FontWeight.Normal, maxInner, maxLines: 8, lineHeight: TagBodyLine);
        var meta = _texts.Get(textEngine, metaText, 12f, FontWeight.Normal, maxInner, maxLines: 2, lineHeight: TagMetaLine);

        float bubbleW = MathF.Ceiling(MathF.Max(body.Width, meta.Width) + 2f * TagPadX);
        float bubbleH = MathF.Ceiling(TagPadTop + body.Height + TagLineGap + meta.Height + TagPadBottom);

        var nodeRect = CurrentRect(anchor, now);
        float y = nodeRect.Y - TagOffset - bubbleH;
        bool isBelow = y < 0f;
        if (isBelow)
        {
            y = nodeRect.Bottom + TagOffset;
        }

        float x;
        if (!IsWide || data.Depth == 0)
        {
            x = nodeRect.X;
        }
        else if (data.Depth == ReasoningTreeModel.MaxDepth)
        {
            x = nodeRect.Right - bubbleW;
        }
        else
        {
            x = nodeRect.Center.X - bubbleW * 0.5f;
        }
        x = Math.Clamp(x, 0f, MathF.Max(0f, stageWidth - bubbleW));

        double progress = !animate
            ? 1.0
            : ReasoningTreeEasings.Evaluate(ReasoningTreeEase.Standard, Math.Clamp((now - _tagShownAt) / TagEnterSeconds, 0.0, 1.0));
        if (progress <= 0.005) return;

        float rise = (float)((isBelow ? -TagRise : TagRise) * (1.0 - progress));
        var bubbleRect = new Rect(x, y + rise, bubbleW, bubbleH);
        var bubbleShape = new RoundRect(bubbleRect, TagRadius);

        bool needLayer = progress < 0.995;
        if (needLayer)
        {
            dc.PushLayer(new LayerOptions((float)progress, BlendMode.SrcOver, bubbleRect.Inflate(10f)));
        }

        dc.DrawBoxShadow(bubbleShape, new BoxShadow(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.16f)));
        dc.FillRoundRect(bubbleShape, foreground);
        body.Paint(dc, new Point(bubbleRect.X + TagPadX, bubbleRect.Y + TagPadTop), new Paint(background));
        meta.Paint(
            dc,
            new Point(bubbleRect.X + TagPadX, bubbleRect.Y + TagPadTop + body.Height + TagLineGap),
            new Paint(ArcSpecialParts.WithAlpha(background, background.A * TagMetaOpacity)));

        if (needLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintShimmerText(
        DrawingContext dc,
        TextLayout layout,
        Point origin,
        Color baseColor,
        Color highlightColor,
        double wall)
    {
        float w = MathF.Max(12f, layout.Width);
        double cycle = (wall % 2.15) / 1.80;
        if (cycle >= 1.0)
        {
            layout.Paint(dc, origin, new Paint(baseColor));
            return;
        }
        float bandCenter = (float)(-0.25 * w + cycle * 1.50 * w);
        float bandHalf = MathF.Max(18f, w * 0.28f);
        var brush = new LinearGradientBrush(
            new Point(origin.X + bandCenter - bandHalf, origin.Y),
            new Point(origin.X + bandCenter + bandHalf, origin.Y),
            [
                new GradientStop(0f, baseColor),
                new GradientStop(0.5f, highlightColor),
                new GradientStop(1f, baseColor),
            ]);
        layout.Paint(dc, origin, new Paint(brush));
    }
}
