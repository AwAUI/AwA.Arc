using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved link metadata card inside <see cref="LinkUnfurl"/> (Open Graph / oEmbed preview):
/// site, title, optional description, optional 1.91:1 share image or procedural artwork, and optional 16px favicon.
/// A preview without media shows a text-only card; one without a favicon draws the site's initial monogram.
/// </summary>
public sealed record LinkUnfurlPreview(
    string Address,
    string SiteName,
    string Title,
    string Description,
    int ArtKind = 0)
{
    /// <summary>Parameterless constructor for object-initializer usage.</summary>
    public LinkUnfurlPreview()
        : this(string.Empty, string.Empty, string.Empty, string.Empty, -1)
    {
    }

    /// <summary>Official 3-argument constructor matching <c>TKCode.Arc.LinkUnfurlPreview(url, site, title)</c>.</summary>
    public LinkUnfurlPreview(string url, string site, string title)
        : this(url, site, title, string.Empty, -1)
    {
    }

    /// <summary>Alias for <see cref="Address"/> matching official <c>TKCode.Arc.LinkUnfurlPreview.Url</c>.</summary>
    public string Url => Address;

    /// <summary>Alias for <see cref="SiteName"/> matching official <c>TKCode.Arc.LinkUnfurlPreview.Site</c>.</summary>
    public string Site => SiteName;

    /// <summary>Optional raster share image rendered cover-fitted at 1.91:1.</summary>
    public Bitmap? Image { get; init; }

    /// <summary>Accessible description of the preview image; null/empty marks it decorative.</summary>
    public string? ImageAlt { get; init; }

    /// <summary>Optional raster favicon drawn at 16px in inline chips and cards (14px on sample buttons).</summary>
    public Bitmap? Favicon { get; init; }

    /// <summary>Optional procedural vector painter for the 1.91:1 share media box.</summary>
    public Action<DrawingContext, Rect>? ArtworkPainter { get; init; }

    /// <summary>Optional procedural vector painter for the square favicon slot.</summary>
    public Action<DrawingContext, Rect>? FaviconPainter { get; init; }

    /// <summary>Whether this preview includes share media (raster bitmap, procedural artwork, or built-in <see cref="ArtKind"/> >= 0).</summary>
    public bool HasMedia => Image is not null || ArtworkPainter is not null || ArtKind >= 0;

    /// <summary>First letter or digit of <see cref="SiteName"/> in upper case (drawn when no favicon is supplied).</summary>
    public string Monogram
    {
        get
        {
            if (!string.IsNullOrEmpty(SiteName))
            {
                for (int i = 0; i < SiteName.Length; i++)
                {
                    char c = SiteName[i];
                    if (char.IsLetterOrDigit(c))
                    {
                        return char.ToUpperInvariant(c).ToString();
                    }
                }
            }
            return "?";
        }
    }
}

/// <summary>Lifecycle state of a link inside <see cref="LinkUnfurl"/>.</summary>
public enum LinkUnfurlStatus
{
    /// <summary>The preview is being fetched: the inline chip shows its short address under a loading sweep with a breathing globe.</summary>
    Loading,

    /// <summary>The preview resolved: the inline chip shows its favicon and title and can unfurl into its card.</summary>
    Ready,

    /// <summary>No preview could be found: the link keeps its short address, has no card, and retries when activated.</summary>
    Failed,
}

/// <summary>One link inside <see cref="LinkUnfurl"/>: its id, normalized URL, original address text, status, and preview.</summary>
public sealed class LinkUnfurlLink
{
    internal LinkUnfurlLink(string id, string url, string address)
    {
        Id = id;
        Url = url;
        Address = address;
    }

    /// <summary>The link's unique id within its composer.</summary>
    public string Id { get; }

    /// <summary>The normalized URL (<c>https://</c> added before bare <c>www.</c>).</summary>
    public string Url { get; }

    /// <summary>The address as it appears in the message text.</summary>
    public string Address { get; }

    /// <summary>Whether the preview is loading, ready, or failed.</summary>
    public LinkUnfurlStatus Status { get; internal set; }

    /// <summary>The resolved preview; null while loading or after failure.</summary>
    public LinkUnfurlPreview? Preview { get; internal set; }

    /// <summary>Whether the link's preview card is currently expanded (or expanding).</summary>
    public bool IsExpanded { get; internal set; }
}

/// <summary>Payload sent by <see cref="LinkUnfurl"/>: plain text with link addresses and resolved previews in document order.</summary>
public sealed class LinkUnfurlMessage
{
    public LinkUnfurlMessage(string text, IReadOnlyList<LinkUnfurlPreview> previews)
    {
        Text = text;
        Previews = previews;
    }

    /// <summary>The message text with every link written out as its address.</summary>
    public string Text { get; }

    /// <summary>The resolved previews in the order their links appear.</summary>
    public IReadOnlyList<LinkUnfurlPreview> Previews { get; }
}

/// <summary>Event arguments for <see cref="LinkUnfurl"/> link lifecycle events.</summary>
public sealed class LinkUnfurlLinkEventArgs : EventArgs
{
    public LinkUnfurlLinkEventArgs(LinkUnfurlLink link)
    {
        Link = link;
    }

    /// <summary>The link in its new state.</summary>
    public LinkUnfurlLink Link { get; }
}

/// <summary>
/// Event arguments for <see cref="LinkUnfurl.SendRequested"/>. Set <see cref="Pending"/> to hold the composer
/// while an asynchronous send runs, or set <see cref="Cancel"/> to keep the message in place.
/// </summary>
public sealed class LinkUnfurlSendRequestedEventArgs : EventArgs
{
    public LinkUnfurlSendRequestedEventArgs(LinkUnfurlMessage message)
    {
        Message = message;
    }

    /// <summary>The message being sent.</summary>
    public LinkUnfurlMessage Message { get; }

    /// <summary>Optional async work to await before clearing and showing confirmation.</summary>
    public Task? Pending { get; set; }

    /// <summary>Set to true to cancel sending and keep the message in the composer.</summary>
    public bool Cancel { get; set; }
}

/// <summary>
/// Customizable UI labels and accessible announcements for <see cref="LinkUnfurl"/> (English by default).
/// </summary>
public sealed class LinkUnfurlLabels
{
    public static LinkUnfurlLabels Default { get; } = new();

    public string KeyHint { get; set; } =
        "Paste a link to preview it. Alt+Enter shows or folds the preview of the link before the caret. Enter sends, Shift+Enter starts a new line.";

    public string Send { get; set; } = "Send message";

    public string Sending { get; set; } = "Sending message";

    public string Try { get; set; } = "Try";

    public string SamplesGroup { get; set; } = "Sample links";

    public Func<string, string> SamplePaste { get; set; } = static site => $"Add the {site} sample";

    public Func<string, string> SampleLoading { get; set; } = static site => $"{site} sample still loading";

    public Func<string, string> SampleCollapse { get; set; } = static site => $"Fold the {site} card";

    public Func<string, string> SampleShow { get; set; } = static site => $"Open the {site} card";

    public Func<string, string> LinkLoading { get; set; } = static address => $"{address}, preview on its way";

    public Func<string, string, string> LinkReady { get; set; } = static (title, site) => $"Link to {site}: {title}";

    public Func<string, string> LinkFailed { get; set; } = static address => $"{address}, no preview, select to try again";

    public Func<string, string, string> Card { get; set; } = static (site, title) => $"{title} on {site}";

    public Func<string, string> CollapsePreview { get; set; } = static title => $"Fold card: {title}";

    public Func<string, string> RemoveLink { get; set; } = static title => $"Remove link: {title}";

    public Func<string, string> AnnounceAdded { get; set; } = static host => $"{host} link added, preview on its way.";

    public Func<string, string, string> AnnounceShown { get; set; } = static (site, title) => $"{title} from {site}, card open.";

    public Func<string, string, string> AnnounceReady { get; set; } = static (site, title) => $"{title} from {site}, card ready.";

    public Func<string, string> AnnounceCollapsed { get; set; } = static title => $"{title}, card folded.";

    public Func<string?, string> AnnounceRemoved { get; set; } = static title => title is null ? "Link removed." : $"Link removed. {title}.";

    public Func<string, string> AnnounceFailed { get; set; } = static host => $"No preview for {host}. The link stays as text.";

    public string AnnounceSent { get; set; } = "Message sent.";

    public string SendFailed { get; set; } = "The message could not be sent. Try again.";
}
