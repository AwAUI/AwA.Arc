using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>Developer product metadata displayed across the <see cref="DocsSite"/> chrome, endpoint bar, and footer.</summary>
public sealed record DocsProduct(
    string Name,
    string BaseUrl,
    string? Repo = null,
    string? StatusText = null);

/// <summary>API version option rendered in the <see cref="DocsSite"/> top-bar version switcher pill.</summary>
public sealed record DocsVersion(
    string Id,
    string Label,
    string? Detail = null);

/// <summary>HTTP endpoint specification rendered in the endpoint bar and as a monospace method tag in the sidebar.</summary>
public sealed record DocsEndpoint(
    string Method,
    string Path,
    string? RateLimit = null,
    bool Idempotent = false,
    string? Auth = null);

/// <summary>Single parameter specification rendered inside a <see cref="DocsBlock.Params"/> block.</summary>
public sealed record DocsParam(
    string Name,
    string Type,
    bool Required,
    string Description,
    string? DefaultValue = null);

/// <summary>Language-tabbed code sample rendered inside a <see cref="DocsBlock.Code"/> block.</summary>
public sealed record DocsCodeSample(
    string Language,
    string Label,
    string Code,
    IReadOnlyList<int>? HighlightLines = null);

/// <summary>Closed union of structured article content blocks rendered inside a <see cref="DocsPage"/>.</summary>
public closed record DocsBlock
{
    private DocsBlock() { }

    /// <summary>Section heading (<c>Level</c> 2 or 3) that populates the right-hand "On this page" outline.</summary>
    public sealed record Heading(string Id, string Text, int Level) : DocsBlock;

    /// <summary>Prose paragraph supporting inline <c>`code`</c> spans and <c>[label](page-id#heading-id)</c> links.</summary>
    public sealed record Paragraph(string Text) : DocsBlock;

    /// <summary>Unordered or ordered list supporting inline formatting in each item.</summary>
    public sealed record List(IReadOnlyList<string> Items, bool Ordered = false) : DocsBlock;

    /// <summary>Semantic callout note (<c>"note"</c>, <c>"warning"</c>, or <c>"tip"</c>) with icon, title, and body.</summary>
    public sealed record Callout(string Tone, string Title, string Body) : DocsBlock;

    /// <summary>Tabbed code sample block with syntax highlighting, <c>{{version}}</c> substitution, line highlights, and copy.</summary>
    public sealed record Code(string? Filename, IReadOnlyList<DocsCodeSample> Samples) : DocsBlock;

    /// <summary>Stacked parameter reference list with type, required badge, optional default value, and description.</summary>
    public sealed record Params(string? Title, IReadOnlyList<DocsParam> Items) : DocsBlock;
}

/// <summary>Documentation or API reference page with optional nested children and endpoint metadata.</summary>
public sealed record DocsPage(
    string Id,
    string Title,
    string Description,
    string Updated,
    IReadOnlyList<DocsBlock> Blocks,
    string? NavLabel = null,
    string? UpdatedBy = null,
    DocsEndpoint? Endpoint = null,
    string? AddedIn = null,
    string? Source = null,
    IReadOnlyList<DocsPage>? Children = null);

/// <summary>Top-level navigation section in <see cref="DocsSite"/>.</summary>
public sealed record DocsSection(
    string Id,
    string Label,
    IReadOnlyList<DocsPage> Pages);

/// <summary>Reader helpfulness feedback payload emitted by <see cref="DocsSite.OnFeedback"/>.</summary>
public sealed record DocsFeedback(
    string PageId,
    bool Helpful,
    string? Comment = null);
