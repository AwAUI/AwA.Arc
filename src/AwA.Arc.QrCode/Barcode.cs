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

/// <summary>
/// Renders a scannable 1D linear barcode (Code 128 Auto/B/C, Code 39, EAN-13, EAN-8, UPC-A, ITF, Codabar)
/// using AwAUI's retained vector <see cref="DrawingSurface"/>, with configurable human-readable text,
/// font scaling, alignment, error state overlay, SVG export, and pure-.NET zero-dependency PNG export.
/// </summary>
public sealed partial class Barcode : Component
{
    private readonly Action<DrawingSurfacePaintContext> _drawBarcode;
    private string? _cachedValue;
    private BarcodeSymbology _cachedSymbology;
    private BarcodeEncodeResult _cachedEncode;
    private int _paintSig;
    private int _paintVersion;

    private BarcodeData? _paintData;
    private int _paintQuiet = 10;
    private Color _paintFg = Color.Black;
    private Color _paintBg = Color.White;

    public Barcode()
    {
        _drawBarcode = PaintBarcode;
    }

    public string? Value { get; set; }
    public BarcodeSymbology Symbology { get; set; } = BarcodeSymbology.Code128;
    public float Width { get; set; } = 260f;
    public float Height { get; set; } = 84f;
    public int QuietZoneModules { get; set; } = 10;
    public QrCodeVariant Variant { get; set; } = QrCodeVariant.Bordered;
    public QrColorScheme ColorScheme { get; set; } = QrColorScheme.Scannable;
    public Color? ForegroundColor { get; set; }
    public Color? BackgroundColor { get; set; }

    /// <summary>Shows human-readable text beneath the barcode bars (default: true).</summary>
    public bool ShowText { get; set; } = true;
    /// <summary>Optional text override beneath the bars. Defaults to <see cref="BarcodeData.DisplayText"/>.</summary>
    public string? Text { get; set; }
    /// <summary>Horizontal alignment of human-readable text beneath the bars.</summary>
    public BarcodeTextAlignment TextAlignment { get; set; } = BarcodeTextAlignment.Center;
    /// <summary>Font scale multiplier for the human-readable text (clamped 0.6..2.0).</summary>
    public float TextScale { get; set; } = 1.0f;

    public QrCodeStatus Status { get; set; } = QrCodeStatus.Active;
    public string? ErrorMessage { get; set; }
    public Action? OnRefresh { get; set; }
    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Encodes the current <see cref="Value"/> using <see cref="Symbology"/>.</summary>
    public BarcodeEncodeResult EncodeCurrent() => BarcodeEncoder.TryEncode(Value, Symbology);

    /// <summary>Exports the current barcode as an SVG document string, or null when empty/invalid.</summary>
    public string? ToSvg(BarcodeSvgOptions? options = null)
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Data is null) return null;
        if (options is not null) return encoded.Data.ToSvg(options);

        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg) = ResolveColors(tokens);
        return encoded.Data.ToSvg(new BarcodeSvgOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 64),
            BarHeight = Math.Clamp((int)MathF.Round(Height), 8, 512),
            ForegroundColor = Oklch.ToCssHex(fg),
            BackgroundColor = Oklch.ToCssHex(bg),
            IncludeText = ShowText,
            TextAlignment = TextAlignment,
            TextScale = Math.Clamp(TextScale, 0.6f, 2.0f),
        });
    }

    /// <summary>Exports the current barcode to pure-.NET PNG bytes, or null when empty/invalid.</summary>
    public byte[]? ToPng(BarcodePngOptions? options = null)
    {
        var encoded = EncodeCurrent();
        if (!encoded.IsSuccess || encoded.Data is null) return null;
        if (options is not null) return encoded.Data.ToPng(options);

        var tokens = ArcThemeManager.PeekTokens();
        var (fg, bg) = ResolveColors(tokens);
        return encoded.Data.ToPng(new BarcodePngOptions
        {
            QuietZoneModules = Math.Clamp(QuietZoneModules, 0, 64),
            BarHeight = Math.Clamp((int)MathF.Round(Height), 8, 1024),
            IncludeText = ShowText,
            ForegroundRgba = QrCode.ColorToRgba(fg),
            BackgroundRgba = QrCode.ColorToRgba(bg),
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float width = Math.Clamp(Width, 96f, 960f);
        float height = Math.Clamp(Height, 32f, 360f);
        int quiet = Math.Clamp(QuietZoneModules, 0, 64);
        var encoded = GetCachedEncode();
        var data = encoded.Data;
        var (fg, bg) = ResolveColors(tokens);

        var sig = new HashCode();
        sig.Add(data);
        sig.Add(quiet);
        sig.Add(fg);
        sig.Add(bg);
        sig.Add(MathF.Round(width * 10f));
        sig.Add(MathF.Round(height * 10f));
        int nextSig = sig.ToHashCode();
        if (_paintVersion == 0 || nextSig != _paintSig)
        {
            _paintSig = nextSig;
            _paintVersion++;
        }

        _paintData = data;
        _paintQuiet = quiet;
        _paintFg = fg;
        _paintBg = bg;

        var surface = new DrawingSurface(_drawBarcode)
        {
            Key = "__arc-barcode-surface",
            Width = width,
            Height = height,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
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
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children = stageChildren,
        };

        var rootChildren = new NodeList(2) { stage };
        string? labelText = Text ?? data?.DisplayText ?? (string.IsNullOrEmpty(Value) ? null : Value);
        if (ShowText && !string.IsNullOrEmpty(labelText) && effectiveStatus == QrCodeStatus.Active)
        {
            float scale = Math.Clamp(TextScale, 0.6f, 2.0f);
            string alignClass = TextAlignment switch
            {
                BarcodeTextAlignment.Left => "text-left",
                BarcodeTextAlignment.Right => "text-right",
                _ => "text-center",
            };
            var textNode = new UIText(labelText!)
            {
                Class = TailwindMerge.Cn("mt-1.5 w-full truncate font-mono tracking-wider text-foreground", alignClass),
                Style = string.Format(CultureInfo.InvariantCulture, "max-width: {0:0.##}px; font-size: {1:0.##}px;", width, 12f * scale),
            };
            textNode.Attributes["data-slot"] = "arc-barcode-text";
            textNode.Attributes["data-align"] = TextAlignment.ToString().ToLowerInvariant();
            rootChildren.Add(textNode);
        }

        string chrome = Variant == QrCodeVariant.Bordered
            ? "inline-flex flex-col items-center justify-center rounded-panel border border-border bg-surface p-3 shadow-resting"
            : "inline-flex flex-col items-center justify-center";

        var root = new Div { Children = rootChildren };
        root.Attributes["data-slot"] = "arc-barcode";
        root.Attributes["data-symbology"] = Symbology.ToString().ToLowerInvariant();
        root.Attributes["data-status"] = effectiveStatus.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(AccessibleLabel ?? labelText))
        {
            root.Attributes["aria-label"] = AccessibleLabel ?? $"{Symbology} barcode {labelText}";
        }
        if (Rest is { Count: > 0 })
        {
            root.MergeAttributes(Rest);
        }
        root.Class = TailwindMerge.Cn(chrome, root.Class.Text, Class);
        return root;
    }

    private BarcodeEncodeResult GetCachedEncode()
    {
        if (_cachedEncode.Data is not null
            && string.Equals(_cachedValue, Value, StringComparison.Ordinal)
            && _cachedSymbology == Symbology)
        {
            return _cachedEncode;
        }
        var result = EncodeCurrent();
        _cachedValue = Value;
        _cachedSymbology = Symbology;
        _cachedEncode = result;
        return result;
    }

    private void PaintBarcode(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        dc.FillRect(bounds, _paintBg);
        var data = _paintData;
        if (data is null || data.ModuleCount == 0) return;

        int quiet = _paintQuiet;
        int totalModules = data.ModuleCount + quiet * 2;
        float modW = bounds.Width / totalModules;
        if (modW <= 0f || !float.IsFinite(modW)) return;

        var modules = data.RawModules;
        var rects = t_barScratch ??= new List<Rect>(modules.Length / 2);
        rects.Clear();

        int x = 0;
        while (x < modules.Length)
        {
            if (modules[x] == 0) { x++; continue; }
            int start = x;
            while (x < modules.Length && modules[x] != 0) x++;
            float px = bounds.Left + (start + quiet) * modW;
            float pw = (x - start) * modW;
            rects.Add(new Rect(px, bounds.Top, pw, bounds.Height));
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
                content.Add(new UIText(string.IsNullOrWhiteSpace(message) ? "Invalid barcode" : message!)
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
        overlay.Attributes["data-slot"] = "arc-barcode-overlay";
        return overlay;
    }

    [ThreadStatic]
    private static List<Rect>? t_barScratch;
}
