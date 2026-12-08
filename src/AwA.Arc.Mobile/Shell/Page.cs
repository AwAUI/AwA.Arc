using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Observable soft-keyboard inset source that notifies hosted <see cref="Page"/> controls
/// when the on-screen keyboard height changes.
/// </summary>
public sealed class KeyboardInsetSource
{
    /// <summary>Current keyboard occlusion height at the bottom edge in pixels (0 when hidden).</summary>
    public double InsetHeight { get; private set; }

    /// <summary>Raised whenever <see cref="Set"/> updates <see cref="InsetHeight"/>.</summary>
    public event Action<double>? InsetChanged;

    /// <summary>Updates <see cref="InsetHeight"/> (clamped to &gt;= 0) and notifies subscribers.</summary>
    public void Set(double height)
    {
        double clamped = double.IsFinite(height) ? Math.Max(0, height) : 0;
        if (Math.Abs(clamped - InsetHeight) < 1e-6)
        {
            return;
        }
        InsetHeight = clamped;
        InsetChanged?.Invoke(clamped);
    }
}

/// <summary>
/// Mobile screen shell providing safe-area top/bottom padding, soft-keyboard bottom avoidance,
/// optional <see cref="Header"/>, scrollable body, <see cref="Footer"/>, and <see cref="Overlay"/> slot.
/// </summary>
public sealed partial class Page : Component
{
    private readonly State<double> _sourceInset = new(0);
    private KeyboardInsetSource? _subscribedSource;

    public string? Title { get; set; }
    public Node? Header { get; set; }
    public Node? Footer { get; set; }
    public Node? Overlay { get; set; }
    public double SafeAreaTop { get; set; }
    public double SafeAreaBottom { get; set; }
    public double KeyboardInset { get; set; }
    public KeyboardInsetSource? KeyboardSource { get; set; }
    public bool Scrollable { get; set; } = true;
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        UnsubscribeSource();
    }

    private void UnsubscribeSource()
    {
        if (_subscribedSource is not null)
        {
            _subscribedSource.InsetChanged -= OnSourceInsetChanged;
            _subscribedSource = null;
        }
    }

    private void OnSourceInsetChanged(double height)
    {
        _sourceInset.Value = height;
    }

    protected override Node Build()
    {
        var source = KeyboardSource;
        UseEffect(() =>
        {
            UnsubscribeSource();
            if (source is not null)
            {
                _subscribedSource = source;
                source.InsetChanged += OnSourceInsetChanged;
                if (Math.Abs(_sourceInset.Peek() - source.InsetHeight) > 1e-6)
                {
                    _sourceInset.Value = source.InsetHeight;
                }
            }
            return UnsubscribeSource;
        }, source);

        double safeTop = Math.Max(0, SafeAreaTop);
        double safeBottom = Math.Max(0, SafeAreaBottom);
        double keyboard = Math.Max(0, Math.Max(KeyboardInset, source?.InsetHeight ?? _sourceInset.Value));
        double bottomInset = Math.Max(safeBottom, keyboard);

        var layoutChildren = new NodeList();

        if (Header is not null)
        {
            var headerWrap = new Div
            {
                Class = "shrink-0",
                Style = safeTop > 0 ? "padding-top: " + safeTop.ToString("0.##", CultureInfo.InvariantCulture) + "px" : "",
                Children = [Header],
            };
            headerWrap.Attributes["data-slot"] = "arc-mobile-page-header";
            layoutChildren.Add(headerWrap);
        }
        else if (!string.IsNullOrEmpty(Title))
        {
            var autoHeader = new Navbar
            {
                Title = Title,
            };
            var headerWrap = new Div
            {
                Class = "shrink-0",
                Style = safeTop > 0 ? "padding-top: " + safeTop.ToString("0.##", CultureInfo.InvariantCulture) + "px" : "",
                Children = [autoHeader],
            };
            headerWrap.Attributes["data-slot"] = "arc-mobile-page-header";
            layoutChildren.Add(headerWrap);
        }

        var body = new Div
        {
            Class = MobileParts.Cn(
                "flex min-h-0 flex-1 flex-col",
                Scrollable ? "overflow-y-auto" : "overflow-hidden"),
            Style = Header is null && string.IsNullOrEmpty(Title) && safeTop > 0
                ? "padding-top: " + safeTop.ToString("0.##", CultureInfo.InvariantCulture) + "px"
                : "",
            Children = Children ?? new NodeList(),
        };
        body.Attributes["data-slot"] = "arc-mobile-page-body";
        layoutChildren.Add(body);

        if (Footer is not null)
        {
            var footerWrap = new Div
            {
                Class = "shrink-0",
                Style = bottomInset > 0 ? "padding-bottom: " + bottomInset.ToString("0.##", CultureInfo.InvariantCulture) + "px" : "",
                Children = [Footer],
            };
            footerWrap.Attributes["data-slot"] = "arc-mobile-page-footer";
            layoutChildren.Add(footerWrap);
        }
        else if (bottomInset > 0)
        {
            var bottomSpacer = new Div
            {
                Class = "shrink-0",
                Style = "height: " + bottomInset.ToString("0.##", CultureInfo.InvariantCulture) + "px",
            };
            bottomSpacer.Attributes["data-slot"] = "arc-mobile-page-safe-bottom";
            bottomSpacer.Attributes["aria-hidden"] = "true";
            layoutChildren.Add(bottomSpacer);
        }

        if (Overlay is not null)
        {
            var overlayWrap = new Div
            {
                Class = "pointer-events-none absolute inset-0 z-40",
                Children = [Overlay],
            };
            overlayWrap.Attributes["data-slot"] = "arc-mobile-page-overlay";
            layoutChildren.Add(overlayWrap);
        }

        var root = new Div { Children = layoutChildren };
        root.Attributes["data-safe-top"] = safeTop.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-safe-bottom"] = safeBottom.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-keyboard-inset"] = keyboard.ToString("0.##", CultureInfo.InvariantCulture);
        if (!string.IsNullOrEmpty(Title))
        {
            root.Attributes["data-title"] = Title;
        }

        return MobileParts.Style(
            root,
            "arc-mobile-page",
            "relative flex h-full w-full flex-col overflow-hidden bg-background text-foreground",
            Class,
            Rest);
    }
}
