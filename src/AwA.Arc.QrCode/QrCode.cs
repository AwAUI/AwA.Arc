using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwA.Arc.Barcode;
using AwA.Arc.Qr;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.QrCode;

/// <summary>Container framing appearance of a <see cref="QrCode"/>.</summary>
public enum QrCodeVariant
{
    Bordered = 0,
    Borderless = 1,
}

/// <summary>Operational lifecycle status of a <see cref="QrCode"/>.</summary>
public enum QrCodeStatus
{
    Active = 0,
    Loading = 1,
    Expired = 2,
    Scanned = 3,
    Error = 4,
}

/// <summary>Default color behavior across light and dark themes.</summary>
public enum QrColorScheme
{
    /// <summary>High-contrast dark modules on a white surface in both light and dark themes.</summary>
    Scannable = 0,
    /// <summary>Follows active theme Foreground and Surface tokens.</summary>
    Adaptive = 1,
}

/// <summary>
/// Generates and renders a scannable ISO/IEC 18004 QR Code using AwAUI's retained vector <see cref="DrawingSurface"/>,
/// supporting Square/Rounded/Dots modules, custom finder eye geometry, centered logo excavation,
/// lifecycle status overlays (Loading/Expired/Scanned/Error), and vector SVG export.
/// </summary>
public sealed partial class QrCode : Component
{
    private const double MinIconScale = 0.10;
    private const double MaxIconScale = 0.30;

    private readonly Action<DrawingSurfacePaintContext> _drawQr;
    private string? _cachedValue;
    private QrErrorCorrectionLevel _cachedEcc;
    private bool _cachedBoost;
    private int _cachedMinVer;
    private int _cachedMaxVer;
    private QrEncodeResult? _cachedEncode;
    private int _paintSig;
    private int _paintVersion;

    // Paint snapshot read by retained DrawingSurface delegate
    private QrMatrix? _paintMatrix;
    private int _paintQuiet = 4;
    private Color _paintFg = Color.Black;
    private Color _paintBg = Color.White;
    private Color _paintFinder = Color.Black;
    private QrModuleShape _paintModuleShape;
    private QrFinderShape _paintFinderShape;
    private bool _paintHasCenter;
    private double _paintIconScale = 0.22;

    public QrCode()
    {
        _drawQr = PaintQr;
    }

    public string? Value { get; set; }
    public QrErrorCorrectionLevel ErrorCorrectionLevel { get; set; } = QrErrorCorrectionLevel.Medium;
    public bool BoostErrorCorrection { get; set; } = true;
    public int MinVersion { get; set; } = QrEncoder.MinVersion;
    public int MaxVersion { get; set; } = QrEncoder.MaxVersion;
    public int QuietZoneModules { get; set; } = 4;
    public float Size { get; set; } = 180f;
    public QrCodeVariant Variant { get; set; } = QrCodeVariant.Bordered;
    public QrModuleShape ModuleShape { get; set; } = QrModuleShape.Square;
    public QrFinderShape FinderShape { get; set; } = QrFinderShape.Auto;
    public QrColorScheme ColorScheme { get; set; } = QrColorScheme.Scannable;
    public Color? ForegroundColor { get; set; }
    public Color? BackgroundColor { get; set; }
    public Color? FinderColor { get; set; }
    public Node? CenterContent { get; set; }
    public double IconScale { get; set; } = 0.22;
    public QrCodeStatus Status { get; set; } = QrCodeStatus.Active;
    public Action? OnRefresh { get; set; }
    /// <summary>Optional human-readable caption rendered beneath the QR code.</summary>
    public string? Caption { get; set; }
    /// <summary>Horizontal alignment of <see cref="Caption"/>.</summary>
    public BarcodeTextAlignment CaptionAlignment { get; set; } = BarcodeTextAlignment.Center;
    /// <summary>Font scale multiplier for <see cref="Caption"/> (clamped 0.6..2.0).</summary>
    public float CaptionScale { get; set; } = 1.0f;
    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Encodes the current <see cref="Value"/> and returns the result.</summary>
    public QrEncodeResult EncodeCurrent()
    {
        var ecc = ErrorCorrectionLevel;
        if (CenterContent is not null && BoostErrorCorrection && ecc < QrErrorCorrectionLevel.High)
        {
            ecc = QrErrorCorrectionLevel.High;
        }
        return QrEncoder.TryEncode(Value, ecc, new QrEncodeOptions
        {
            MinVersion = MinVersion,
            MaxVersion = MaxVersion,
            BoostErrorCorrection = BoostErrorCorrection,
        });
    }

    /// <summary>Exports the current QR code to an SVG document string, or null when empty/invalid.</summary>
    public string? ToSvg()
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Matrix is null) return null;
        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg, finder) = ResolveColors(tokens);
        return encoded.Matrix.ToSvg(new QrSvgOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 8),
            ForegroundColor = Oklch.ToCssHex(fg),
            BackgroundColor = Oklch.ToCssHex(bg),
            FinderColor = FinderColor.HasValue ? Oklch.ToCssHex(finder) : null,
            ModuleShape = ModuleShape,
            FinderShape = FinderShape,
        });
    }

    /// <summary>Exports the current QR code to a pure-.NET zero-dependency PNG byte array, or null when empty/invalid.</summary>
    public byte[]? ToPng(QrPngOptions? options = null)
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Matrix is null) return null;
        if (options is not null) return encoded.Matrix.ToPng(options);

        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg, _) = ResolveColors(tokens);
        return encoded.Matrix.ToPng(new QrPngOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 8),
            ForegroundRgba = ColorToRgba(fg),
            BackgroundRgba = ColorToRgba(bg),
        });
    }

    internal static uint ColorToRgba(Color c)
        => PngEncoder.PackRgba(
            (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255));

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float size = Math.Clamp(Size, 64f, 640f);
        int quiet = Math.Clamp(QuietZoneModules, 0, 8);
        var encoded = GetCachedEncode();
        var matrix = encoded.Matrix;

        var (fg, bg, finderColor) = ResolveColors(tokens);
        var moduleShape = ModuleShape;
        var finderShape = QrSvgExporter.ResolveFinderShape(FinderShape, moduleShape);
        bool hasCenter = CenterContent is not null;
        double iconScale = Math.Clamp(IconScale, MinIconScale, MaxIconScale);

        var sig = new HashCode();
        sig.Add(matrix);
        sig.Add(quiet);
        sig.Add(fg);
        sig.Add(bg);
        sig.Add(finderColor);
        sig.Add(moduleShape);
        sig.Add(finderShape);
        sig.Add(hasCenter);
        sig.Add(Math.Round(iconScale * 1000.0));
        sig.Add(MathF.Round(size * 10f));
        int nextSig = sig.ToHashCode();
        if (_paintVersion == 0 || nextSig != _paintSig)
        {
            _paintSig = nextSig;
            _paintVersion++;
        }

        _paintMatrix = matrix;
        _paintQuiet = quiet;
        _paintFg = fg;
        _paintBg = bg;
        _paintFinder = finderColor;
        _paintModuleShape = moduleShape;
        _paintFinderShape = finderShape;
        _paintHasCenter = hasCenter;
        _paintIconScale = iconScale;

        var surface = new DrawingSurface(_drawQr)
        {
            Key = "__arc-qr-surface",
            Width = size,
            Height = size,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Class = "block",
        };

        var stageChildren = new NodeList(3) { surface };

        if (hasCenter && matrix is not null && Status == QrCodeStatus.Active)
        {
            float badgeSize = size * (float)iconScale;
            stageChildren.Add(new Div
            {
                Class = "pointer-events-none absolute flex items-center justify-center rounded-control",
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "left: 50%; top: 50%; width: {0:0.##}px; height: {0:0.##}px; transform: translate(-50%, -50%); background-color: {1}; padding: 3px;",
                    badgeSize,
                    Oklch.ToCssHex(bg)),
                Children = [CenterContent!],
            });
        }

        var effectiveStatus = Status;
        if (effectiveStatus == QrCodeStatus.Active && !encoded.IsSuccess && !string.IsNullOrEmpty(Value))
        {
            effectiveStatus = QrCodeStatus.Error;
        }

        if (effectiveStatus != QrCodeStatus.Active)
        {
            stageChildren.Add(BuildStatusOverlay(effectiveStatus));
        }

        var stage = new Div
        {
            Class = "relative overflow-hidden rounded-control",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Children = stageChildren,
        };

        string chrome = Variant == QrCodeVariant.Bordered
            ? "inline-flex flex-col items-center justify-center rounded-panel border border-border bg-surface p-3 shadow-resting"
            : "inline-flex flex-col items-center justify-center";

        var rootChildren = new NodeList(2) { stage };
        if (!string.IsNullOrEmpty(Caption))
        {
            float scale = Math.Clamp(CaptionScale, 0.6f, 2.0f);
            string alignClass = CaptionAlignment switch
            {
                BarcodeTextAlignment.Left => "text-left",
                BarcodeTextAlignment.Right => "text-right",
                _ => "text-center",
            };
            var captionNode = new UIText(Caption!)
            {
                Class = TailwindMerge.Cn("mt-2 w-full truncate font-mono text-secondary", alignClass),
                Style = string.Format(CultureInfo.InvariantCulture, "max-width: {0:0.##}px; font-size: {1:0.##}px;", size, 12f * scale),
            };
            captionNode.Attributes["data-slot"] = "arc-qr-caption";
            rootChildren.Add(captionNode);
        }

        var root = new Div { Children = rootChildren };
        root.Attributes["data-slot"] = "arc-qr-code";
        root.Attributes["data-status"] = effectiveStatus.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(AccessibleLabel))
        {
            root.Attributes["aria-label"] = AccessibleLabel;
        }
        if (Rest is { Count: > 0 })
        {
            root.MergeAttributes(Rest);
        }
        root.Class = TailwindMerge.Cn(chrome, root.Class.Text, Class);
        return root;
    }

    private QrEncodeResult GetCachedEncode()
    {
        var ecc = ErrorCorrectionLevel;
        if (CenterContent is not null && BoostErrorCorrection && ecc < QrErrorCorrectionLevel.High)
        {
            ecc = QrErrorCorrectionLevel.High;
        }
        if (_cachedEncode is { } cached
            && string.Equals(_cachedValue, Value, StringComparison.Ordinal)
            && _cachedEcc == ecc
            && _cachedBoost == BoostErrorCorrection
            && _cachedMinVer == MinVersion
            && _cachedMaxVer == MaxVersion)
        {
            return cached;
        }
        var result = EncodeCurrent();
        _cachedValue = Value;
        _cachedEcc = ecc;
        _cachedBoost = BoostErrorCorrection;
        _cachedMinVer = MinVersion;
        _cachedMaxVer = MaxVersion;
        _cachedEncode = result;
        return result;
    }

    private void PaintQr(DrawingSurfacePaintContext ctx)
    {
        DrawQr(
            ctx.DrawingContext,
            ctx.ContentBox,
            _paintMatrix,
            _paintQuiet,
            _paintFg,
            _paintBg,
            _paintFinder,
            _paintModuleShape,
            _paintFinderShape,
            _paintHasCenter,
            _paintIconScale);
    }

    private (Color Fg, Color Bg, Color Finder) ResolveColors(ArcDesignTokens tokens)
    {
        Color defaultFg = ColorScheme == QrColorScheme.Scannable ? Color.Parse("#0F172A") : tokens.Foreground;
        Color defaultBg = ColorScheme == QrColorScheme.Scannable ? Color.White : tokens.Surface;
        Color fg = ForegroundColor ?? defaultFg;
        Color bg = BackgroundColor ?? defaultBg;
        Color finder = FinderColor ?? fg;
        return (fg, bg, finder);
    }

    private Node BuildStatusOverlay(QrCodeStatus status)
    {
        var content = new NodeList(2);
        switch (status)
        {
            case QrCodeStatus.Loading:
                content.Add(new UIText("Loading…") { Class = "text-xs font-medium text-foreground" });
                break;
            case QrCodeStatus.Scanned:
                content.Add(new UIText("✓ Scanned") { Class = "text-xs font-semibold text-success" });
                break;
            case QrCodeStatus.Expired:
            case QrCodeStatus.Error:
                content.Add(new UIText(status == QrCodeStatus.Expired ? "QR code expired" : "Unable to encode")
                {
                    Class = "text-xs font-semibold text-foreground",
                });
                if (OnRefresh is not null)
                {
                    var btn = new UIButton
                    {
                        Class = "mt-1.5 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => OnRefresh(),
                        Children = [new UIText(status == QrCodeStatus.Expired ? "Refresh" : "Retry")],
                    };
                    btn.Attributes["type"] = "button";
                    content.Add(btn);
                }
                break;
        }

        return new Div
        {
            Class = "absolute inset-0 flex flex-col items-center justify-center bg-surface/92 text-center p-3",
            Children = content,
        };
    }

    private static void DrawQr(
        DrawingContext dc,
        Rect bounds,
        QrMatrix? matrix,
        int quiet,
        Color fg,
        Color bg,
        Color finderColor,
        QrModuleShape moduleShape,
        QrFinderShape finderShape,
        bool excavateCenter,
        double iconScale)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        dc.FillRect(bounds, bg);
        if (matrix is null) return;

        int size = matrix.Size;
        int total = size + quiet * 2;
        float side = MathF.Min(bounds.Width, bounds.Height);
        float mod = side / total;
        float ox = bounds.Left + (bounds.Width - side) * 0.5f;
        float oy = bounds.Top + (bounds.Height - side) * 0.5f;

        // Center excavation bounds in module coordinates
        float excMin = -1f, excMax = -1f;
        if (excavateCenter)
        {
            float excModules = size * (float)iconScale * 1.06f;
            float half = excModules * 0.5f;
            float mid = size * 0.5f;
            excMin = mid - half;
            excMax = mid + half;
        }

        // Data & function modules (excluding finders)
        var cells = matrix.RawCells;
        if (mod > 0f && float.IsFinite(mod))
        {
            if (moduleShape == QrModuleShape.Dots)
            {
                var centers = t_dotScratch ??= new List<Point>(size * size / 2);
                centers.Clear();
                float halfMod = mod * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    int row = y * size;
                    float cy = oy + (y + quiet) * mod + halfMod;
                    for (int x = 0; x < size; x++)
                    {
                        byte cell = cells[row + x];
                        if (!QrMatrix.IsDarkCell(cell) || QrMatrix.IsFinderCell(cell)) continue;
                        if (excavateCenter && x + 0.5f >= excMin && x + 0.5f <= excMax && y + 0.5f >= excMin && y + 0.5f <= excMax)
                            continue;
                        centers.Add(new Point(ox + (x + quiet) * mod + halfMod, cy));
                    }
                }
                if (centers.Count > 0)
                    dc.FillCircles(CollectionsMarshal.AsSpan(centers), mod * 0.43f, fg);
            }
            else
            {
                var rects = t_rectScratch ??= new List<Rect>(size * size / 2);
                rects.Clear();
                float pad = moduleShape == QrModuleShape.Rounded ? mod * 0.05f : 0f;
                float rectSize = moduleShape == QrModuleShape.Rounded ? mod - pad * 2f : mod + 0.25f;
                for (int y = 0; y < size; y++)
                {
                    int row = y * size;
                    float py = oy + (y + quiet) * mod + pad;
                    for (int x = 0; x < size; x++)
                    {
                        byte cell = cells[row + x];
                        if (!QrMatrix.IsDarkCell(cell) || QrMatrix.IsFinderCell(cell)) continue;
                        if (excavateCenter && x + 0.5f >= excMin && x + 0.5f <= excMax && y + 0.5f >= excMin && y + 0.5f <= excMax)
                            continue;
                        rects.Add(new Rect(ox + (x + quiet) * mod + pad, py, rectSize, rectSize));
                    }
                }
                if (rects.Count > 0)
                {
                    var span = CollectionsMarshal.AsSpan(rects);
                    if (moduleShape == QrModuleShape.Rounded)
                        dc.FillRoundRects(span, mod * 0.28f, fg);
                    else
                        dc.FillRects(span, fg);
                }
            }
        }

        // Three 7x7 finder patterns
        DrawFinder(dc, ox + quiet * mod, oy + quiet * mod, mod, finderColor, bg, finderShape);
        DrawFinder(dc, ox + (quiet + size - 7) * mod, oy + quiet * mod, mod, finderColor, bg, finderShape);
        DrawFinder(dc, ox + quiet * mod, oy + (quiet + size - 7) * mod, mod, finderColor, bg, finderShape);
    }

    private static void DrawFinder(DrawingContext dc, float x, float y, float mod, Color fg, Color bg, QrFinderShape shape)
    {
        float outer = 7f * mod;
        float mid = 5f * mod;
        float inner = 3f * mod;

        switch (shape)
        {
            case QrFinderShape.Circle:
            {
                var c = new Point(x + outer * 0.5f, y + outer * 0.5f);
                dc.FillCircle(c, 3.5f * mod, fg);
                dc.FillCircle(c, 2.5f * mod, bg);
                dc.FillCircle(c, 1.5f * mod, fg);
                break;
            }
            case QrFinderShape.Rounded:
                dc.FillRoundRect(new RoundRect(new Rect(x, y, outer, outer), 1.6f * mod), fg);
                dc.FillRoundRect(new RoundRect(new Rect(x + mod, y + mod, mid, mid), 1.0f * mod), bg);
                dc.FillRoundRect(new RoundRect(new Rect(x + 2f * mod, y + 2f * mod, inner, inner), 0.75f * mod), fg);
                break;
            default:
                dc.FillRect(new Rect(x, y, outer, outer), fg);
                dc.FillRect(new Rect(x + mod, y + mod, mid, mid), bg);
                dc.FillRect(new Rect(x + 2f * mod, y + 2f * mod, inner, inner), fg);
                break;
        }
    }

    [ThreadStatic]
    private static List<Point>? t_dotScratch;

    [ThreadStatic]
    private static List<Rect>? t_rectScratch;
}
