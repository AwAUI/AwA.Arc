using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>Hover target inside the <see cref="LinkUnfurl"/> interactive stage.</summary>
internal enum LinkUnfurlHitKind
{
    None,
    Chip,
    CardHeader,
    CardBody,
    CardTitle,
    CardCollapse,
    CardRemove,
}

/// <summary>Hit-test result inside the <see cref="LinkUnfurl"/> stage.</summary>
internal readonly record struct LinkUnfurlHit(LinkUnfurlHitKind Kind, LinkUnfurlEntryState? Entry);

/// <summary>Reusable scalar tween with exact Arc cubic-bezier easing (zero allocations per frame).</summary>
internal struct LinkUnfurlTween
{
    public double Value;
    public double Start;
    public double Target;
    public double Elapsed;
    public double Duration;
    public double Delay;
    public bool Active;
    public byte Curve; // 0 = Enter, 1 = Exit, 2 = Standard, 3 = InOut

    public void Jump(double value)
    {
        Value = value;
        Start = value;
        Target = value;
        Elapsed = 0.0;
        Duration = 0.0;
        Delay = 0.0;
        Active = false;
    }

    public void AnimateTo(double target, double durationSec, byte curve, double delaySec = 0.0)
    {
        if (durationSec <= 1e-6 || (Math.Abs(Value - target) < 1e-4 && delaySec <= 0.0))
        {
            Jump(target);
            return;
        }
        Start = Value;
        Target = target;
        Elapsed = 0.0;
        Duration = durationSec;
        Delay = Math.Max(0.0, delaySec);
        Curve = curve;
        Active = true;
    }

    public bool Step(double dt)
    {
        if (!Active) return false;
        Elapsed += dt;
        if (Elapsed < Delay)
        {
            Value = Start;
            return true;
        }
        double u = Math.Clamp((Elapsed - Delay) / Math.Max(1e-6, Duration), 0.0, 1.0);
        double eased = Curve switch
        {
            0 => LinkUnfurlEasings.Enter(u),
            1 => LinkUnfurlEasings.Exit(u),
            3 => LinkUnfurlEasings.InOut(u),
            _ => LinkUnfurlEasings.Standard(u),
        };
        Value = Start + (Target - Start) * eased;
        if (u >= 1.0)
        {
            Value = Target;
            Active = false;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Per-link state & continuous motion scalars matching official <c>TKCode.Arc.LinkUnfurlEntry</c>.
/// Mutated directly in the 60fps animation tick so animations cause zero DOM rebuilds.
/// </summary>
internal sealed class LinkUnfurlEntryState : IDisposable
{
    public LinkUnfurlEntryState(LinkUnfurlLink link)
    {
        Link = link;
        Label = LinkUnfurlAddress.ShortForm(link.Url);
        Width.Jump(double.NaN);
        Reveal.Jump(1.0);
        Pop.Jump(1.0);
        Hot.Jump(0.0);
        Exit.Jump(1.0);
        Progress = 0.0;
        ProgressTarget = 0.0;
    }

    public LinkUnfurlLink Link { get; }

    public string Id => Link.Id;

    public CancellationTokenSource? Fetch { get; set; }

    public string Label { get; set; }

    public double ShownWidth { get; set; } = double.NaN;

    public double TargetWidth { get; set; } = double.NaN;

    public LinkUnfurlTween Width;
    public LinkUnfurlTween Reveal;
    public LinkUnfurlTween Pop;
    public LinkUnfurlTween Hot;
    public LinkUnfurlTween Exit;

    // Continuous spring progress (0 = folded into chip, 1 = resting open card)
    public double Progress;
    public double ProgressVelocity;
    public double ProgressTarget;
    public bool ProgressAnimating;
    public bool UsingFoldSpring;

    public bool HasCard;
    public bool CardShown;
    public bool IsRemoved;
    public bool IsLeaving;
    public bool PendingExitAfterFold;
    public bool PendingDeleteAfterExit;
    public bool PendingDropAfterFold;
    public bool IsDragging;
    public bool FoldsInPlace;

    // Last laid-out rects in stage coordinates (for morph alignment, hit-testing, and hover)
    public Rect ChipPillRect;
    public bool HasChipRect;
    public Rect CardSlotRect;
    public Rect CardPlateRect;
    public Rect HeaderRect;
    public Rect TitleRect;
    public Rect CollapseHitRect;
    public Rect CollapseVisualRect;
    public Rect RemoveHitRect;
    public Rect RemoveVisualRect;

    public void JumpProgress(double value)
    {
        Progress = Math.Clamp(value, 0.0, 1.0);
        ProgressTarget = Progress;
        ProgressVelocity = 0.0;
        ProgressAnimating = false;
    }

    public void StartProgressSpring(double target, double? initialVelocity, bool useFoldSpring, bool instant)
    {
        ProgressTarget = Math.Clamp(target, 0.0, 1.0);
        UsingFoldSpring = useFoldSpring;
        if (instant)
        {
            JumpProgress(ProgressTarget);
            return;
        }
        if (initialVelocity.HasValue)
        {
            ProgressVelocity = initialVelocity.Value;
        }
        ProgressAnimating = true;
    }

    public void Dispose()
    {
        Fetch?.Cancel();
        Fetch?.Dispose();
        Fetch = null;
    }
}

/// <summary>Snapshot of composer geometry, layout, and visual state passed to <see cref="LinkUnfurlCanvasPainter"/>.</summary>
internal sealed class LinkUnfurlStageModel
{
    public const float ComposerMaxWidth = 576f;
    public const float ComposerRadius = 26f;
    public const float CompactBreakpoint = 560f;
    public const float TightBreakpoint = 360f;
    public const float EditorLineHeight = 26f;
    public const float EditorFontSize = 16f;
    public const float EditorLetterSpacing = -0.16f;
    public const int MinLines = 2;
    public const int MaxLines = 12;

    public const float ChipHeight = 26f;
    public const float ChipMaxWidth = 224f;
    public const float ChipMargin = 1f;
    public const float ChipPadLeft = 5f;
    public const float ChipPadRight = 10f;
    public const float ChipSlot = 16f;
    public const float ChipGap = 6f;
    public const float ChipLabelSize = 14f;
    public const float ChipLabelSpacing = -0.14f;
    public const double SweepPeriod = 1.15;
    public const float SweepBand = 0.55f;

    public const float CardMaxWidth = 440f;
    public const float CardGap = 10f;
    public const float MediaRatio = 1.91f;

    public string Text = string.Empty;
    public string Placeholder = "Write a message";
    public readonly List<TokenSpan> Tokens = new();
    public readonly List<LinkUnfurlEntryState> Entries = new();

    public int CaretIndex;
    public int SelectionAnchor;
    public bool IsFocused;
    public bool CaretVisible = true;
    public bool IsSending;
    public bool IsSweeping;
    public double SweepPhase;
    public Color? LinkAccent;
    public bool IsCompact;

    // Send exit & height settle
    public double ContentExit;
    public bool ContentExitingOut;
    public bool ContentShiftEnabled = true;
    public double? HeightSettleFrom;
    public double HeightSettleProgress = 1.0;

    // Hover state
    public LinkUnfurlHit HoveredHit;

    // Cached editor layout for pointer hit-testing & caret queries
    public TextLayout? EditorLayout;
    public float EditorOriginX;
    public float EditorOriginY;
    public float EditorContentWidth;
    public float EditorHeight;
    public float LastSurfaceWidth = ComposerMaxWidth;
    public float LastMeasuredHeight = 84f;
}

/// <summary>
/// Measures and paints the unified <see cref="LinkUnfurl"/> editor + inline chips + continuous morph card lane,
/// plus the 36px circular Send button face (arrow / spinner / success check).
/// </summary>
internal static class LinkUnfurlCanvasPainter
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    public static float MeasureChipNaturalWidth(TextEngine engine, string label)
    {
        if (string.IsNullOrEmpty(label))
        {
            return LinkUnfurlStageModel.ChipPadLeft + LinkUnfurlStageModel.ChipSlot + LinkUnfurlStageModel.ChipGap + LinkUnfurlStageModel.ChipPadRight;
        }
        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = LinkUnfurlStageModel.ChipLabelSize,
                FontWeight = FontWeight.Normal,
                LetterSpacing = LinkUnfurlStageModel.ChipLabelSpacing,
                Color = Color.Black,
            },
        };
        var layout = engine.CreateLayout(label, style, float.PositiveInfinity);
        float w = LinkUnfurlStageModel.ChipPadLeft + LinkUnfurlStageModel.ChipSlot + LinkUnfurlStageModel.ChipGap + MathF.Ceiling(layout.Width) + LinkUnfurlStageModel.ChipPadRight;
        return MathF.Min(LinkUnfurlStageModel.ChipMaxWidth, w);
    }

    public static Size MeasureStage(LinkUnfurlStageModel model, TextEngine engine, float availableWidth)
    {
        float width = float.IsFinite(availableWidth) && availableWidth > 1f
            ? availableWidth
            : LinkUnfurlStageModel.ComposerMaxWidth;
        model.LastSurfaceWidth = width;
        bool compact = width < LinkUnfurlStageModel.CompactBreakpoint;
        model.IsCompact = compact;

        float padLeft = compact ? 18f : 22f;
        float padRight = compact ? 18f : 22f;
        float padTop = compact ? 16f : 18f;
        float padBottom = compact ? 12f : 14f;
        float contentWidth = MathF.Max(40f, width - padLeft - padRight);

        // Initialize any unmeasured chip widths
        for (int i = 0; i < model.Entries.Count; i++)
        {
            var entry = model.Entries[i];
            if (double.IsNaN(entry.ShownWidth))
            {
                float nat = MeasureChipNaturalWidth(engine, entry.Label);
                entry.ShownWidth = nat;
                entry.TargetWidth = nat;
                entry.Width.Jump(nat);
            }
        }

        // Build inline paragraph with placeholder boxes for link tokens
        var tokens = model.Tokens;
        var editorLayout = BuildEditorLayout(model, engine, contentWidth, Color.Black);
        model.EditorLayout = editorLayout;
        model.EditorOriginX = padLeft;
        model.EditorOriginY = padTop;
        model.EditorContentWidth = contentWidth;

        int lineCount = Math.Max(1, editorLayout.LineCount);
        if (model.Text.Length > 0 && model.Text[^1] == '\n')
        {
            lineCount = Math.Max(lineCount, editorLayout.LineCount + 1);
        }
        int visibleLines = Math.Clamp(lineCount, LinkUnfurlStageModel.MinLines, LinkUnfurlStageModel.MaxLines);
        float editorTextH = MathF.Max(visibleLines * LinkUnfurlStageModel.EditorLineHeight,
            MathF.Min(LinkUnfurlStageModel.MaxLines * LinkUnfurlStageModel.EditorLineHeight, editorLayout.Height));
        float editorHeight = padTop + editorTextH + padBottom;
        model.EditorHeight = editorHeight;

        // Record inline chip pill rects from placeholder boxes
        for (int i = 0; i < model.Entries.Count; i++)
        {
            model.Entries[i].HasChipRect = false;
        }
        int phIndex = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            var tok = tokens[i];
            var entry = FindEntry(model.Entries, tok.Id);
            if (entry is null) continue;
            if (phIndex < editorLayout.PlaceholderCount)
            {
                var ph = editorLayout.GetPlaceholderRect(phIndex);
                float centerY = padTop + ph.Y + ph.Height * 0.5f;
                entry.ChipPillRect = new Rect(
                    padLeft + ph.X + LinkUnfurlStageModel.ChipMargin,
                    centerY - LinkUnfurlStageModel.ChipHeight * 0.5f,
                    MathF.Max(0f, ph.Width - 2f * LinkUnfurlStageModel.ChipMargin),
                    LinkUnfurlStageModel.ChipHeight);
                entry.HasChipRect = true;
            }
            phIndex++;
        }

        // Layout the card lane directly underneath the editor
        float lanePad = compact ? 12f : 16f;
        float laneWidth = MathF.Max(0f, width - 2f * lanePad);
        float cardWidth = MathF.Min(LinkUnfurlStageModel.CardMaxWidth, laneWidth);
        float laneY = 0f;

        for (int i = 0; i < model.Entries.Count; i++)
        {
            var entry = model.Entries[i];
            if (!entry.HasCard || entry.Link.Preview is not { } preview) continue;

            float cardH = MeasureCardHeight(engine, preview, cardWidth);
            var slot = new Rect(lanePad, editorHeight + laneY, cardWidth, cardH);
            entry.CardSlotRect = slot;

            if (entry.CardShown || entry.Progress > 0.0005 || entry.IsDragging)
            {
                double p = Math.Clamp(entry.Progress, 0.0, 1.0);
                laneY += (cardH + LinkUnfurlStageModel.CardGap) * (float)LinkUnfurlMorph.Deep(p);
                UpdateCardHitRects(entry, engine, preview, slot, p);
            }
            else
            {
                entry.CardPlateRect = default;
                entry.HeaderRect = default;
                entry.TitleRect = default;
                entry.CollapseHitRect = default;
                entry.CollapseVisualRect = default;
                entry.RemoveHitRect = default;
                entry.RemoveVisualRect = default;
            }
        }

        float naturalHeight = editorHeight + laneY;
        float finalHeight = naturalHeight;
        if (model.HeightSettleFrom is { } fromH)
        {
            double t = Math.Clamp(model.HeightSettleProgress, 0.0, 1.0);
            finalHeight = MathF.Max(0f, (float)(fromH + (naturalHeight - fromH) * t));
        }

        model.LastMeasuredHeight = finalHeight;
        return new Size(width, finalHeight);
    }

    public static void PaintStage(
        DrawingContext dc,
        Rect contentBox,
        TextEngine engine,
        LinkUnfurlStageModel model,
        ArcDesignTokens tokens)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f) return;

        // Re-sync layout if surface width changed since Measure
        if (model.EditorLayout is null || MathF.Abs(model.LastSurfaceWidth - contentBox.Width) > 0.5f)
        {
            MeasureStage(model, engine, contentBox.Width);
        }

        float contentOpacity = (float)Math.Clamp(1.0 - model.ContentExit, 0.0, 1.0);
        if (contentOpacity <= 0.002f) return;

        float exitShiftY = model.ContentExitingOut && model.ContentShiftEnabled
            ? (float)(-8.0 * model.ContentExit)
            : 0f;

        bool pushedExitLayer = contentOpacity < 0.998f;
        if (pushedExitLayer)
        {
            dc.PushLayer(new LayerOptions(contentOpacity));
        }
        dc.Save();
        if (MathF.Abs(exitShiftY) > 0.01f)
        {
            dc.Translate(0f, exitShiftY);
        }

        PaintEditorTextAndChips(dc, engine, model, tokens);
        PaintCardsLane(dc, engine, model, tokens);

        dc.Restore();
        if (pushedExitLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintEditorTextAndChips(
        DrawingContext dc,
        TextEngine engine,
        LinkUnfurlStageModel model,
        ArcDesignTokens tokens)
    {
        float originX = model.EditorOriginX;
        float originY = model.EditorOriginY;
        float contentW = model.EditorContentWidth;

        if (string.IsNullOrEmpty(model.Text))
        {
            if (!string.IsNullOrEmpty(model.Placeholder))
            {
                var phStyle = new ParagraphStyle
                {
                    TextAlign = TextAlign.Left,
                    MaxLines = 1,
                    Ellipsis = "…",
                    LineHeight = LineHeight.Pixels(LinkUnfurlStageModel.EditorLineHeight),
                    TextStyle = new TextStyle
                    {
                        FontFamilies = s_fonts,
                        FontSize = LinkUnfurlStageModel.EditorFontSize,
                        FontWeight = FontWeight.Normal,
                        LetterSpacing = LinkUnfurlStageModel.EditorLetterSpacing,
                        Color = tokens.TextMuted,
                    },
                };
                var phLayout = engine.CreateLayout(model.Placeholder, phStyle, contentW);
                phLayout.Paint(dc, new Point(originX, originY), new Paint(tokens.TextMuted));
            }
        }
        else if (model.EditorLayout is { } layout)
        {
            // Paint selection highlight if active
            if (model.IsFocused && model.SelectionAnchor != model.CaretIndex)
            {
                int docA = Math.Min(model.SelectionAnchor, model.CaretIndex);
                int docB = Math.Max(model.SelectionAnchor, model.CaretIndex);
                int dispA = DocToDisplay(docA, model.Tokens);
                int dispB = DocToDisplay(docB, model.Tokens);
                if (dispB > dispA)
                {
                    var selRects = new List<Rect>();
                    layout.GetSelectionRects(new TextRange(dispA, dispB), selRects);
                    Color selBg = ArcSpecialParts.WithAlpha(tokens.Accent, tokens.IsDark ? 0.30f : 0.20f);
                    for (int i = 0; i < selRects.Count; i++)
                    {
                        var sr = selRects[i];
                        dc.FillRoundRect(new RoundRect(new Rect(originX + sr.X, originY + sr.Y, sr.Width, sr.Height), 3f), selBg);
                    }
                }
            }

            layout.Paint(dc, new Point(originX, originY), new Paint(tokens.Foreground));
        }

        // Paint inline link chips
        Color accent = model.LinkAccent ?? tokens.Accent;
        float accentFillAmt = tokens.IsDark ? 0.20f : 0.11f;
        float accentRingAmt = tokens.IsDark ? 0.48f : 0.34f;
        Color sweepColor = ArcSpecialParts.WithAlpha(tokens.Foreground, 0.09f);

        for (int i = 0; i < model.Entries.Count; i++)
        {
            var entry = model.Entries[i];
            if (!entry.HasChipRect) continue;
            PaintChip(dc, engine, entry, entry.ChipPillRect, model.IsSweeping, model.SweepPhase, tokens, accent, accentFillAmt, accentRingAmt, sweepColor);
        }

        // Paint blinking caret when focused and not sending
        if (model.IsFocused && model.CaretVisible && !model.IsSending)
        {
            Rect caret = ComputeCaretRect(model);
            dc.FillRoundRect(new RoundRect(caret, 0.75f), tokens.Foreground);
        }
    }

    private static void PaintChip(
        DrawingContext dc,
        TextEngine engine,
        LinkUnfurlEntryState entry,
        Rect pill,
        bool sweeping,
        double sweepPhase,
        ArcDesignTokens tokens,
        Color accent,
        float accentFillAmt,
        float accentRingAmt,
        Color sweepColor)
    {
        float exit = (float)Math.Clamp(entry.Exit.Value, 0.0, 1.0);
        if (exit <= 0.001f || pill.Width <= 1f || pill.Height <= 1f) return;

        bool pushedExit = exit < 0.998f;
        if (pushedExit)
        {
            dc.PushLayer(new LayerOptions(exit));
        }

        dc.Save();
        if (exit < 0.998f)
        {
            float scale = 0.9f + 0.1f * exit;
            float cx = pill.X + pill.Width * 0.5f;
            float cy = pill.Y + pill.Height * 0.5f;
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-cx, -cy);
        }

        var status = entry.Link.Status;
        float hot = (float)Math.Clamp(entry.Hot.Value, 0.0, 1.0);
        float radius = LinkUnfurlStageModel.ChipHeight * 0.5f;

        Color accentOverSurface = Over(tokens.Surface, ArcSpecialParts.WithAlpha(accent, accentFillAmt));
        Color fill = ArcSpecialParts.LerpColor(tokens.SurfaceMuted, accentOverSurface, hot);
        Color baseRing = status == LinkUnfurlStatus.Ready ? ArcSpecialParts.WithAlpha(tokens.BorderSubtle, 0f) : tokens.BorderSubtle;
        Color ring = ArcSpecialParts.LerpColor(baseRing, ArcSpecialParts.WithAlpha(accent, accentRingAmt), hot);

        var pillRR = new RoundRect(pill, radius);
        dc.FillRoundRect(pillRR, fill);
        if (ring.A > 0.004f)
        {
            dc.StrokeRoundRect(new RoundRect(pill.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), ring, new Stroke(1f));
        }

        dc.Save();
        dc.ClipRoundRect(pillRR);

        // Loading sweep shimmer (55% band width, -110% -> +210% across pill in 1.15s InOut)
        if (status == LinkUnfurlStatus.Loading && sweeping)
        {
            float band = pill.Width * LinkUnfurlStageModel.SweepBand;
            double eased = LinkUnfurlEasings.InOut(sweepPhase);
            float sx = pill.X + (float)((-1.1 + 3.2 * eased) * band);
            var sweepBrush = new LinearGradientBrush(
                new Point(sx, pill.Y + pill.Height * 0.5f),
                new Point(sx + band, pill.Y + pill.Height * 0.5f),
                [
                    new GradientStop(0f, Color.Transparent),
                    new GradientStop(0.5f, sweepColor),
                    new GradientStop(1f, Color.Transparent),
                ]);
            dc.FillRect(new Rect(sx, pill.Y, band, pill.Height), new Paint(sweepBrush));
        }

        // Favicon slot (16x16 at PadLeft=5, vertically centered)
        var slot = new Rect(
            pill.X + LinkUnfurlStageModel.ChipPadLeft,
            pill.Y + (LinkUnfurlStageModel.ChipHeight - LinkUnfurlStageModel.ChipSlot) * 0.5f,
            LinkUnfurlStageModel.ChipSlot,
            LinkUnfurlStageModel.ChipSlot);

        if (status != LinkUnfurlStatus.Ready || entry.Link.Preview is not { } preview)
        {
            // Breathing 14px Lucide Globe (1 -> 0.45 -> 1 over SweepPeriod)
            float breath = 1f;
            if (status == LinkUnfurlStatus.Loading && sweeping)
            {
                breath = sweepPhase < 0.5
                    ? (float)(1.0 - 0.55 * LinkUnfurlEasings.InOut(sweepPhase * 2.0))
                    : (float)(0.45 + 0.55 * LinkUnfurlEasings.InOut((sweepPhase - 0.5) * 2.0));
            }
            LinkUnfurlArt.PaintGlobe(dc, slot, 14f, ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * breath));
        }
        else
        {
            float pop = (float)Math.Clamp(entry.Pop.Value, 0.0, 1.0);
            if (pop > 0.002f)
            {
                bool pushedPop = pop < 0.998f;
                if (pushedPop) dc.PushLayer(new LayerOptions(pop));
                dc.Save();
                if (pop < 0.998f)
                {
                    float s = 0.6f + 0.4f * pop;
                    float scx = slot.X + slot.Width * 0.5f;
                    float scy = slot.Y + slot.Height * 0.5f;
                    dc.Translate(scx, scy);
                    dc.Transform(Matrix3x2.CreateScale(s, s));
                    dc.Translate(-scx, -scy);
                }
                LinkUnfurlArt.PaintFavicon(dc, slot, preview, engine, tokens.Foreground, tokens.Surface);
                dc.Restore();
                if (pushedPop) dc.PopLayer();
            }
        }

        // Chip label (14px, -0.14 tracking, rolls up 5px during reveal)
        float labelX = pill.X + LinkUnfurlStageModel.ChipPadLeft + LinkUnfurlStageModel.ChipSlot + LinkUnfurlStageModel.ChipGap;
        float targetW = double.IsNaN(entry.TargetWidth) ? pill.Width : (float)entry.TargetWidth;
        float room = MathF.Max(1f, targetW - LinkUnfurlStageModel.ChipPadLeft - LinkUnfurlStageModel.ChipSlot - LinkUnfurlStageModel.ChipGap - LinkUnfurlStageModel.ChipPadRight);
        bool ready = status == LinkUnfurlStatus.Ready;
        Color labelColor = ready ? tokens.Foreground : tokens.TextSecondary;
        float reveal = ready ? (float)Math.Clamp(entry.Reveal.Value, 0.0, 1.0) : 1f;

        var labelStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = "…",
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = LinkUnfurlStageModel.ChipLabelSize,
                FontWeight = FontWeight.Normal,
                LetterSpacing = LinkUnfurlStageModel.ChipLabelSpacing,
                Color = labelColor,
            },
        };
        var labelLayout = engine.CreateLayout(entry.Label, labelStyle, room);
        float labelY = pill.Y + (LinkUnfurlStageModel.ChipHeight - labelLayout.Height) * 0.5f + 5f * (1f - reveal);
        labelLayout.Paint(dc, new Point(labelX, labelY), new Paint(ArcSpecialParts.WithAlpha(labelColor, labelColor.A * reveal)));

        dc.Restore(); // chip clip
        dc.Restore(); // chip exit scale
        if (pushedExit)
        {
            dc.PopLayer();
        }
    }

    private static void PaintCardsLane(
        DrawingContext dc,
        TextEngine engine,
        LinkUnfurlStageModel model,
        ArcDesignTokens tokens)
    {
        for (int i = 0; i < model.Entries.Count; i++)
        {
            var entry = model.Entries[i];
            if (!entry.HasCard || entry.Link.Preview is not { } preview) continue;
            if (!entry.CardShown && entry.Progress <= 0.0005 && !entry.IsDragging) continue;

            double p = Math.Clamp(entry.Progress, 0.0, 1.0);
            if (p <= 0.0005 && !entry.IsDragging) continue;

            var slot = entry.CardSlotRect;
            Rect chip = !entry.FoldsInPlace && entry.HasChipRect
                ? entry.ChipPillRect
                : new Rect(slot.X, slot.Y, 132f, (float)LinkUnfurlMorph.LinkHeight);

            var frame = LinkUnfurlMorph.Compute(chip, slot, p);
            bool resting = p >= 0.9999 && !entry.IsDragging && !entry.ProgressAnimating;
            var plate = resting ? slot : frame.Visible;
            if (plate.Width <= 0.5f || plate.Height <= 0.5f) continue;

            float radius = MathF.Min((float)frame.Radius, MathF.Min(plate.Width, plate.Height) * 0.5f);
            var plateRR = new RoundRect(plate, radius);
            float cardAlpha = (float)Math.Clamp(frame.Opacity, 0.0, 1.0);
            if (cardAlpha <= 0.002f) continue;

            bool pushedCardOpacity = cardAlpha < 0.998f;
            if (pushedCardOpacity)
            {
                dc.PushLayer(new LayerOptions(cardAlpha));
            }

            // 1. Flight lift shadow (only while in flight, opacity = sin(pi * p))
            float lift = resting ? 0f : (float)Math.Clamp(frame.Lift, 0.0, 1.0);
            if (lift > 0.002f)
            {
                if (tokens.IsDark)
                {
                    dc.DrawBoxShadow(plateRR, new BoxShadow(0f, 18f, 40f, -16f, ArcSpecialParts.WithAlpha(tokens.Background, 0.90f * lift)));
                    dc.DrawBoxShadow(plateRR, new BoxShadow(0f, 4f, 12f, -6f, ArcSpecialParts.WithAlpha(tokens.Background, 0.70f * lift)));
                }
                else
                {
                    dc.DrawBoxShadow(plateRR, new BoxShadow(0f, 18f, 40f, -18f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.32f * lift)));
                    dc.DrawBoxShadow(plateRR, new BoxShadow(0f, 4f, 12f, -6f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.18f * lift)));
                }
            }

            // 2. Plate background & 1px inset border
            dc.FillRoundRect(plateRR, tokens.SurfaceRaised);
            dc.StrokeRoundRect(new RoundRect(plate.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), tokens.Border, new Stroke(1f));

            // 3. Card interior clipped to plate while morphing, positioned to keep favicon locked on chip favicon
            dc.Save();
            dc.ClipRoundRect(plateRR);
            float cardX = resting ? slot.X : (float)(slot.X + frame.OffsetX);
            float cardY = resting ? slot.Y : (float)(slot.Y + frame.OffsetY);
            PaintCardInterior(dc, engine, entry, preview, cardX, cardY, slot.Width, (float)frame.BodyOpacity, (float)frame.ImageScale, model.HoveredHit, tokens);
            dc.Restore();

            if (pushedCardOpacity)
            {
                dc.PopLayer();
            }
        }
    }

    private static void PaintCardInterior(
        DrawingContext dc,
        TextEngine engine,
        LinkUnfurlEntryState entry,
        LinkUnfurlPreview preview,
        float cardX,
        float cardY,
        float cardWidth,
        float bodyOpacity,
        float imageScale,
        LinkUnfurlHit hoveredHit,
        ArcDesignTokens tokens)
    {
        // Header: padding 8 all around, left margin 7 -> favicon at (+15, +15), height 30
        float headerX = cardX + 15f;
        float headerY = cardY + 8f;
        float headerRight = cardX + cardWidth - 8f;

        // Favicon 16x16
        var favRect = new Rect(headerX, headerY + 7f, 16f, 16f);
        LinkUnfurlArt.PaintFavicon(dc, favRect, preview, engine, tokens.Foreground, tokens.Surface);

        // Action buttons (30x30 round icons on right edge of header)
        var removeVisual = new Rect(headerRight - 30f, headerY, 30f, 30f);
        var collapseVisual = new Rect(headerRight - 60f, headerY, 30f, 30f);

        bool collapseHover = hoveredHit.Kind == LinkUnfurlHitKind.CardCollapse && ReferenceEquals(hoveredHit.Entry, entry);
        bool removeHover = hoveredHit.Kind == LinkUnfurlHitKind.CardRemove && ReferenceEquals(hoveredHit.Entry, entry);

        if (collapseHover)
        {
            dc.FillRoundRect(new RoundRect(collapseVisual, 15f), tokens.SurfaceMuted);
        }
        LinkUnfurlArt.PaintChevronUp(dc, collapseVisual, 16f, collapseHover ? tokens.Foreground : tokens.TextMuted);

        if (removeHover)
        {
            dc.FillRoundRect(new RoundRect(removeVisual, 15f), tokens.SurfaceMuted);
        }
        LinkUnfurlArt.PaintX(dc, removeVisual, 16f, removeHover ? tokens.Foreground : tokens.TextMuted);

        // Site name (12px secondary, line-height 16.8, margin 8 left/right)
        float siteX = headerX + 16f + 8f;
        float siteMaxW = MathF.Max(10f, collapseVisual.X - 8f - siteX);
        var siteStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = "…",
            LineHeight = LineHeight.Pixels(16.8f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
            },
        };
        var siteLayout = engine.CreateLayout(preview.SiteName, siteStyle, siteMaxW);
        siteLayout.Paint(dc, new Point(siteX, headerY + (30f - siteLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));

        // Body (fades in over p 0.27..0.77)
        float bAlpha = Math.Clamp(bodyOpacity, 0f, 1f);
        if (bAlpha <= 0.002f) return;

        bool pushedBody = bAlpha < 0.998f;
        if (pushedBody)
        {
            dc.PushLayer(new LayerOptions(bAlpha));
        }

        // Body stack: margin (6, 2, 6, 0) inside 8px card padding -> textX = cardX + 14, textW = cardWidth - 28
        float textX = cardX + 14f;
        float textW = MathF.Max(20f, cardWidth - 28f);
        float y = cardY + 8f + 30f + 2f;

        bool titleHover = hoveredHit.Kind == LinkUnfurlHitKind.CardTitle && ReferenceEquals(hoveredHit.Entry, entry);
        var titleStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(22.4f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = 16f,
                FontWeight = FontWeight.Medium,
                Color = tokens.Foreground,
                Decoration = titleHover ? TextDecorationLine.Underline : TextDecorationLine.None,
            },
        };
        var titleLayout = engine.CreateLayout(preview.Title, titleStyle, textW);
        titleLayout.Paint(dc, new Point(textX, y), new Paint(tokens.Foreground));
        y += titleLayout.Height;

        if (!string.IsNullOrEmpty(preview.Description))
        {
            y += 2f;
            var descStyle = new ParagraphStyle
            {
                TextAlign = TextAlign.Left,
                MaxLines = 2,
                Ellipsis = "…",
                LineHeight = LineHeight.Pixels(19.6f),
                TextStyle = new TextStyle
                {
                    FontFamilies = s_fonts,
                    FontSize = 14f,
                    FontWeight = FontWeight.Normal,
                    Color = tokens.TextSecondary,
                },
            };
            var descLayout = engine.CreateLayout(preview.Description, descStyle, textW);
            descLayout.Paint(dc, new Point(textX, y), new Paint(tokens.TextSecondary));
            y += descLayout.Height;
        }

        if (preview.HasMedia)
        {
            // Media margin (-6, 8, -6, 0) + 2px stack spacing -> spans cardX + 8 .. cardX + cardWidth - 8
            y += 10f;
            float mediaX = cardX + 8f;
            float mediaW = MathF.Max(20f, cardWidth - 16f);
            float mediaH = MathF.Round(mediaW / LinkUnfurlStageModel.MediaRatio);
            var mediaRect = new Rect(mediaX, y, mediaW, mediaH);
            var mediaRR = new RoundRect(mediaRect, 10f);

            dc.Save();
            dc.ClipRoundRect(mediaRR);
            dc.FillRect(mediaRect, tokens.SurfaceMuted);

            float scale = MathF.Max(1f, imageScale);
            if (preview.Image is { } bmp && bmp.Width > 0 && bmp.Height > 0)
            {
                float fit = MathF.Max(mediaW / bmp.Width, mediaH / bmp.Height) * scale;
                float dw = bmp.Width * fit;
                float dh = bmp.Height * fit;
                var dest = new Rect(mediaX + (mediaW - dw) * 0.5f, y + (mediaH - dh) * 0.5f, dw, dh);
                dc.DrawImage(bmp, new Rect(0f, 0f, bmp.Width, bmp.Height), dest);
            }
            else
            {
                float dw = mediaW * scale;
                float dh = mediaH * scale;
                var dest = new Rect(mediaX + (mediaW - dw) * 0.5f, y + (mediaH - dh) * 0.5f, dw, dh);
                if (preview.ArtworkPainter is { } painter)
                {
                    painter(dc, dest);
                }
                else
                {
                    LinkUnfurlArt.PaintArtworkByKind(dc, dest, preview.ArtKind);
                }
            }
            dc.Restore();

            // 1px inset border-subtle ring
            dc.StrokeRoundRect(new RoundRect(mediaRect.Inflate(-0.5f), 9.5f), tokens.BorderSubtle, new Stroke(1f));
        }

        if (pushedBody)
        {
            dc.PopLayer();
        }
    }

    public static float MeasureCardHeight(TextEngine engine, LinkUnfurlPreview preview, float cardWidth)
    {
        float textW = MathF.Max(20f, cardWidth - 28f);
        float y = 8f + 30f + 2f;

        var titleStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(22.4f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = 16f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            },
        };
        var titleLayout = engine.CreateLayout(preview.Title, titleStyle, textW);
        y += titleLayout.Height;

        if (!string.IsNullOrEmpty(preview.Description))
        {
            y += 2f;
            var descStyle = new ParagraphStyle
            {
                TextAlign = TextAlign.Left,
                MaxLines = 2,
                Ellipsis = "…",
                LineHeight = LineHeight.Pixels(19.6f),
                TextStyle = new TextStyle
                {
                    FontFamilies = s_fonts,
                    FontSize = 14f,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                },
            };
            var descLayout = engine.CreateLayout(preview.Description, descStyle, textW);
            y += descLayout.Height;
        }

        if (preview.HasMedia)
        {
            float mediaW = MathF.Max(20f, cardWidth - 16f);
            float mediaH = MathF.Round(mediaW / LinkUnfurlStageModel.MediaRatio);
            y += 10f + mediaH;
        }

        return y + 8f;
    }

    private static void UpdateCardHitRects(
        LinkUnfurlEntryState entry,
        TextEngine engine,
        LinkUnfurlPreview preview,
        Rect slot,
        double p)
    {
        Rect chip = !entry.FoldsInPlace && entry.HasChipRect
            ? entry.ChipPillRect
            : new Rect(slot.X, slot.Y, 132f, (float)LinkUnfurlMorph.LinkHeight);
        var frame = LinkUnfurlMorph.Compute(chip, slot, p);
        bool resting = p >= 0.9999 && !entry.IsDragging && !entry.ProgressAnimating;
        var plate = resting ? slot : frame.Visible;
        entry.CardPlateRect = plate;

        float cardX = resting ? slot.X : (float)(slot.X + frame.OffsetX);
        float cardY = resting ? slot.Y : (float)(slot.Y + frame.OffsetY);
        float headerY = cardY + 8f;
        float headerRight = cardX + slot.Width - 8f;

        entry.HeaderRect = new Rect(cardX + 8f, headerY, MathF.Max(0f, slot.Width - 16f), 30f);
        entry.RemoveVisualRect = new Rect(headerRight - 30f, headerY, 30f, 30f);
        entry.CollapseVisualRect = new Rect(headerRight - 60f, headerY, 30f, 30f);
        // 44px touch/click target (7px expansion around 30px circle, clipped to prevent overlap)
        entry.CollapseHitRect = new Rect(entry.CollapseVisualRect.X - 7f, entry.CollapseVisualRect.Y - 7f, 37f, 44f);
        entry.RemoveHitRect = new Rect(entry.RemoveVisualRect.X, entry.RemoveVisualRect.Y - 7f, 37f, 44f);

        float textW = MathF.Max(20f, slot.Width - 28f);
        var titleStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(22.4f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = 16f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            },
        };
        var titleLayout = engine.CreateLayout(preview.Title, titleStyle, textW);
        entry.TitleRect = new Rect(cardX + 14f, cardY + 40f, MathF.Min(textW, titleLayout.Width + 4f), titleLayout.Height);
    }

    public static LinkUnfurlHit HitTest(LinkUnfurlStageModel model, Point p)
    {
        // 1. Expanded/visible cards (top-most first)
        for (int i = model.Entries.Count - 1; i >= 0; i--)
        {
            var entry = model.Entries[i];
            if (!entry.CardShown || entry.Progress < 0.25) continue;
            if (!entry.CardPlateRect.Contains(p)) continue;

            if (entry.RemoveHitRect.Contains(p))
            {
                return new LinkUnfurlHit(LinkUnfurlHitKind.CardRemove, entry);
            }
            if (entry.CollapseHitRect.Contains(p))
            {
                return new LinkUnfurlHit(LinkUnfurlHitKind.CardCollapse, entry);
            }
            if (entry.TitleRect.Contains(p))
            {
                return new LinkUnfurlHit(LinkUnfurlHitKind.CardTitle, entry);
            }
            if (entry.HeaderRect.Contains(p))
            {
                return new LinkUnfurlHit(LinkUnfurlHitKind.CardHeader, entry);
            }
            return new LinkUnfurlHit(LinkUnfurlHitKind.CardBody, entry);
        }

        // 2. Inline link chips
        for (int i = 0; i < model.Entries.Count; i++)
        {
            var entry = model.Entries[i];
            if (entry.HasChipRect && entry.Exit.Value > 0.05 && entry.ChipPillRect.Contains(p))
            {
                return new LinkUnfurlHit(LinkUnfurlHitKind.Chip, entry);
            }
        }

        return new LinkUnfurlHit(LinkUnfurlHitKind.None, null);
    }

    public static int HitTestCaretDocOffset(LinkUnfurlStageModel model, Point p)
    {
        if (string.IsNullOrEmpty(model.Text) || model.EditorLayout is null)
        {
            return 0;
        }
        var local = new Point(p.X - model.EditorOriginX, p.Y - model.EditorOriginY);
        var pos = model.EditorLayout.HitTest(local);
        return DisplayToDoc(pos.Offset, model.Tokens, model.Text.Length);
    }

    public static Rect ComputeCaretRect(LinkUnfurlStageModel model)
    {
        float originX = model.EditorOriginX;
        float originY = model.EditorOriginY;
        if (string.IsNullOrEmpty(model.Text) || model.EditorLayout is null)
        {
            return new Rect(originX, originY + 3f, 1.5f, 20f);
        }
        int disp = DocToDisplay(Math.Clamp(model.CaretIndex, 0, model.Text.Length), model.Tokens);
        var cr = model.EditorLayout.GetCaretRect(new TextPosition(disp, TextAffinity.Downstream));
        float cy = originY + cr.Y + MathF.Max(0f, (cr.Height - 20f) * 0.5f);
        return new Rect(originX + cr.X, cy, 1.5f, 20f);
    }

    /// <summary>Paints the 36px circular Send button (Foreground circle + ArrowUp -> Spinner / Success + Check).</summary>
    public static void PaintSendButton(
        DrawingContext dc,
        Rect box,
        ArcDesignTokens tokens,
        bool isSending,
        double sentAmount,
        float spinnerAngleRad,
        bool fullMotion)
    {
        if (box.Width <= 0f || box.Height <= 0f) return;
        float r = MathF.Min(box.Width, box.Height) * 0.5f;
        float sent = (float)Math.Clamp(sentAmount, 0.0, 1.0);
        Color bg = ArcSpecialParts.LerpColor(tokens.Foreground, tokens.Success, sent);
        Color fg = tokens.Background;

        dc.FillRoundRect(new RoundRect(box, r), bg);

        if (isSending)
        {
            LinkUnfurlArt.PaintSpinner(dc, box, 16f, spinnerAngleRad, fg);
            return;
        }

        // ArrowUp fades & scales 1 -> 0.6 as sent goes 0 -> 1
        float arrowAlpha = 1f - sent;
        if (arrowAlpha > 0.01f)
        {
            dc.Save();
            if (fullMotion && sent > 0.001f)
            {
                float s = 1f - 0.4f * sent;
                float cx = box.X + box.Width * 0.5f;
                float cy = box.Y + box.Height * 0.5f;
                dc.Translate(cx, cy);
                dc.Transform(Matrix3x2.CreateScale(s, s));
                dc.Translate(-cx, -cy);
            }
            LinkUnfurlArt.PaintArrowUp(dc, box, 18f, ArcSpecialParts.WithAlpha(fg, fg.A * arrowAlpha));
            dc.Restore();
        }

        // Check fades & scales 0.6 -> 1 as sent goes 0 -> 1
        if (sent > 0.01f)
        {
            dc.Save();
            if (fullMotion && sent < 0.999f)
            {
                float s = 0.6f + 0.4f * sent;
                float cx = box.X + box.Width * 0.5f;
                float cy = box.Y + box.Height * 0.5f;
                dc.Translate(cx, cy);
                dc.Transform(Matrix3x2.CreateScale(s, s));
                dc.Translate(-cx, -cy);
            }
            LinkUnfurlArt.PaintCheck(dc, box, 18f, ArcSpecialParts.WithAlpha(fg, fg.A * sent));
            dc.Restore();
        }
    }

    public static int DocToDisplay(int docOffset, IReadOnlyList<TokenSpan> tokens)
    {
        int shrink = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (docOffset <= t.Start) break;
            if (docOffset < t.End)
            {
                return t.Start - shrink;
            }
            shrink += Math.Max(0, t.Length - 1);
        }
        return Math.Max(0, docOffset - shrink);
    }

    public static int DisplayToDoc(int displayOffset, IReadOnlyList<TokenSpan> tokens, int docLength)
    {
        int shrink = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            int dispStart = t.Start - shrink;
            if (displayOffset <= dispStart)
            {
                return Math.Clamp(displayOffset + shrink, 0, docLength);
            }
            if (displayOffset == dispStart + 1)
            {
                return Math.Clamp(t.End, 0, docLength);
            }
            shrink += Math.Max(0, t.Length - 1);
        }
        return Math.Clamp(displayOffset + shrink, 0, docLength);
    }

    private static TextLayout BuildEditorLayout(LinkUnfurlStageModel model, TextEngine engine, float contentWidth, Color fg)
    {
        var paraStyle = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            LineHeight = LineHeight.Pixels(LinkUnfurlStageModel.EditorLineHeight),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = LinkUnfurlStageModel.EditorFontSize,
                FontWeight = FontWeight.Normal,
                LetterSpacing = LinkUnfurlStageModel.EditorLetterSpacing,
                Color = fg,
            },
        };

        var pb = new ParagraphBuilder(paraStyle, engine);
        string text = model.Text;
        int cursor = 0;

        for (int i = 0; i < model.Tokens.Count; i++)
        {
            var tok = model.Tokens[i];
            int start = Math.Clamp(tok.Start, cursor, text.Length);
            int end = Math.Clamp(tok.End, start, text.Length);
            if (start > cursor)
            {
                pb.AddText(text.AsSpan(cursor, start - cursor));
            }
            var entry = FindEntry(model.Entries, tok.Id);
            float chipW = entry is not null && !double.IsNaN(entry.ShownWidth)
                ? (float)entry.ShownWidth
                : LinkUnfurlStageModel.ChipMaxWidth;
            pb.AddPlaceholder(new PlaceholderStyle(
                chipW + 2f * LinkUnfurlStageModel.ChipMargin,
                LinkUnfurlStageModel.ChipHeight,
                PlaceholderAlignment.Middle));
            cursor = end;
        }

        if (cursor < text.Length)
        {
            pb.AddText(text.AsSpan(cursor));
        }

        var layout = pb.Build();
        layout.Layout(contentWidth);
        return layout;
    }

    internal static LinkUnfurlEntryState? FindEntry(IReadOnlyList<LinkUnfurlEntryState> entries, string id)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].Id, id, StringComparison.Ordinal))
            {
                return entries[i];
            }
        }
        return null;
    }

    internal static Color Over(Color bottom, Color top)
    {
        float a = Math.Clamp(top.A, 0f, 1f);
        return new Color(
            bottom.R + (top.R - bottom.R) * a,
            bottom.G + (top.G - bottom.G) * a,
            bottom.B + (top.B - bottom.B) * a,
            bottom.A);
    }
}
