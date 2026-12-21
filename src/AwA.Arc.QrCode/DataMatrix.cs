using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwA.Arc.Barcode;
using AwA.Arc.DataMatrix;
using AwA.Arc.Qr;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.QrCode;

/// <summary>
/// Generates and renders a scannable ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode using AwAUI's
/// retained vector <see cref="DrawingSurface"/>, supporting sizing, quiet zone, optional caption,
/// error state overlays, SVG export, and pure-.NET zero-dependency PNG export.
/// </summary>
public sealed partial class DataMatrix : Component
{
    private readonly Action<DrawingSurfacePaintContext> _drawMatrix;
    private string? _cachedValue;
    private DataMatrixEncodeResult _cachedEncode;
    private int _paintSig;
    private int _paintVersion;

    private DataMatrixSymbol? _paintSymbol;
    private int _paintQuiet = 2;
    private Color _paintFg = Color.Black;
    private Color _paintBg = Color.White;

    public DataMatrix()
    {
        _drawMatrix = PaintMatrix;
    }

    public string? Value { get; set; }
    public float Size { get; set; } = 160f;
    public int QuietZoneModules { get; set; } = 2;
    public QrCodeVariant Variant { get; set; } = QrCodeVariant.Bordered;
    public QrColorScheme ColorScheme { get; set; } = QrColorScheme.Scannable;
    public Color? ForegroundColor { get; set; }
    public Color? BackgroundColor { get; set; }
    public string? Caption { get; set; }
    public BarcodeTextAlignment CaptionAlignment { get; set; } = BarcodeTextAlignment.Center;
    public float CaptionScale { get; set; } = 1.0f;
    public QrCodeStatus Status { get; set; } = QrCodeStatus.Active;
    public string? ErrorMessage { get; set; }
    public Action? OnRefresh { get; set; }
    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Encodes the current <see cref="Value"/> into a Data Matrix ECC 200 symbol.</summary>
    public DataMatrixEncodeResult EncodeCurrent() => DataMatrixEncoder.TryEncode(Value);

    /// <summary>Exports the current Data Matrix symbol to SVG, or null when empty/invalid.</summary>
    public string? ToSvg(DataMatrixSvgOptions? options = null)
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Symbol is null) return null;
        if (options is not null) return encoded.Symbol.ToSvg(options);

        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg) = ResolveColors(tokens);
        return encoded.Symbol.ToSvg(new DataMatrixSvgOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 16),
            ForegroundColor = Oklch.ToCssHex(fg),
            BackgroundColor = Oklch.ToCssHex(bg),
        });
    }

    /// <summary>Exports the current Data Matrix symbol to pure-.NET PNG bytes, or null when empty/invalid.</summary>
    public byte[]? ToPng(DataMatrixPngOptions? options = null)
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Symbol is null) return null;
        if (options is not null) return encoded.Symbol.ToPng(options);

        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg) = ResolveColors(tokens);
        return encoded.Symbol.ToPng(new DataMatrixPngOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 16),
            ForegroundRgba = QrCode.ColorToRgba(fg),
            BackgroundRgba = QrCode.ColorToRgba(bg),
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float size = Math.Clamp(Size, 64f, 640f);
        int quiet = Math.Clamp(QuietZoneModules, 0, 16);
        var encoded = GetCachedEncode();
        var symbol = encoded.Symbol;
        var (fg, bg) = ResolveColors(tokens);

        var sig = new HashCode();
        sig.Add(symbol);
        sig.Add(quiet);
        sig.Add(fg);
        sig.Add(bg);
        sig.Add(MathF.Round(size * 10f));
        int nextSig = sig.ToHashCode();
        if (_paintVersion == 0 || nextSig != _paintSig)
        {
            _paintSig = nextSig;
            _paintVersion++;
        }

        _paintSymbol = symbol;
        _paintQuiet = quiet;
        _paintFg = fg;
        _paintBg = bg;

        var surface = new DrawingSurface(_drawMatrix)
        {
            Key = "__arc-datamatrix-surface",
            Width = size,
            Height = size,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Class = "block",
        };

        var effectiveStatus = Status;
        string? overlayMsg = ErrorMessage;
        if (effectiveStatus == QrCodeStatus.Active && !encoded.IsSuccess && !string.IsNullOrEmpty(Value))
        {
            effectiveStatus = QrCodeStatus.Error;
            overlayMsg ??= encoded.ErrorMessage;
        }

        var stageChildren = new NodeList(2) { surface };
        if (effectiveStatus != QrCodeStatus.Active)
        {
            stageChildren.Add(BuildStatusOverlay(effectiveStatus, overlayMsg));
        }

        var stage = new Div
        {
            Class = "relative overflow-hidden rounded-control",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Children = stageChildren,
        };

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
            captionNode.Attributes["data-slot"] = "arc-datamatrix-caption";
            rootChildren.Add(captionNode);
        }

        string chrome = Variant == QrCodeVariant.Bordered
            ? "inline-flex flex-col items-center justify-center rounded-panel border border-border bg-surface p-3 shadow-resting"
            : "inline-flex flex-col items-center justify-center";

        var root = new Div { Children = rootChildren };
        root.Attributes["data-slot"] = "arc-datamatrix";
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

    private DataMatrixEncodeResult GetCachedEncode()
    {
        if (_cachedEncode.Symbol is not null && string.Equals(_cachedValue, Value, StringComparison.Ordinal))
        {
            return _cachedEncode;
        }
        var result = EncodeCurrent();
        _cachedValue = Value;
        _cachedEncode = result;
        return result;
    }

    private void PaintMatrix(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        dc.FillRect(bounds, _paintBg);

        var symbol = _paintSymbol;
        if (symbol is null) return;

        int quiet = _paintQuiet;
        int totalW = symbol.Width + quiet * 2;
        int totalH = symbol.Height + quiet * 2;
        float mod = MathF.Min(bounds.Width / totalW, bounds.Height / totalH);
        if (mod <= 0f || !float.IsFinite(mod)) return;

        float ox = bounds.Left + (bounds.Width - totalW * mod) * 0.5f;
        float oy = bounds.Top + (bounds.Height - totalH * mod) * 0.5f;

        var rects = t_cellScratch ??= new List<Rect>(symbol.Width * symbol.Height / 2);
        rects.Clear();
        var cells = symbol.RawCells;
        float drawSize = mod + 0.2f;
        for (int y = 0; y < symbol.Height; y++)
        {
            int row = y * symbol.Width;
            float py = oy + (y + quiet) * mod;
            for (int x = 0; x < symbol.Width; x++)
            {
                if (cells[row + x] == 0) continue;
                rects.Add(new Rect(ox + (x + quiet) * mod, py, drawSize, drawSize));
            }
        }
        if (rects.Count > 0)
        {
            dc.FillRects(CollectionsMarshal.AsSpan(rects), _paintFg);
        }
    }

    private (Color Fg, Color Bg) ResolveColors(ArcDesignTokens tokens)
    {
        Color defaultFg = ColorScheme == QrColorScheme.Scannable ? Color.Parse("#0F172A") : tokens.Foreground;
        Color defaultBg = ColorScheme == QrColorScheme.Scannable ? Color.White : tokens.Surface;
        return (ForegroundColor ?? defaultFg, BackgroundColor ?? defaultBg);
    }

    private Node BuildStatusOverlay(QrCodeStatus status, string? message)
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
            default:
                content.Add(new UIText(string.IsNullOrWhiteSpace(message) ? "Unable to encode" : message!)
                {
                    Class = "text-xs font-medium text-danger",
                });
                if (OnRefresh is not null)
                {
                    var btn = new UIButton
                    {
                        Class = "mt-1.5 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => OnRefresh(),
                        Children = [new UIText("Retry")],
                    };
                    btn.Attributes["type"] = "button";
                    content.Add(btn);
                }
                break;
        }

        var overlay = new Div
        {
            Class = "absolute inset-0 flex flex-col items-center justify-center bg-surface/94 px-3 py-2 text-center",
            Children = content,
        };
        overlay.Attributes["data-slot"] = "arc-datamatrix-overlay";
        return overlay;
    }

    [ThreadStatic]
    private static List<Rect>? t_cellScratch;
}
