using System;
using System.Collections.Generic;
using AwA.Arc.Gallery.Catalog;

namespace AwA.Arc.Gallery.Docs;

/// <summary>Supported documentation locales in AwA.Arc.Gallery.</summary>
public static class GalleryDocLanguages
{
    public const string EnUs = "en-US";
    public const string ZhCn = "zh-CN";

    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return EnUs;
        }
        if (language.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return ZhCn;
        }
        return EnUs;
    }

    public static string DisplayCode(string? language)
        => Normalize(language) == ZhCn ? "中文" : "EN";

    public static string Toggle(string? language)
        => Normalize(language) == ZhCn ? EnUs : ZhCn;
}

/// <summary>Localized UI labels used by the documentation shell.</summary>
public sealed record GalleryDocUiText(
    string OnThisPage,
    string BackToTop,
    string CopyPage,
    string CopyCode,
    string Copied,
    string CopiedPageTitle,
    string Ready,
    string Guide,
    string DocsCrumb,
    string ComponentsCrumb,
    string PreviewLabel,
    string ApiReferenceTitle,
    string ApiReferenceSubtitleFormat,
    string UntranslatedNotice,
    string LoadingText);

public static class GalleryDocText
{
    private static readonly GalleryDocUiText s_en = new(
        OnThisPage: "On this page",
        BackToTop: "Back to top",
        CopyPage: "Copy page",
        CopyCode: "Copy code",
        Copied: "Copied",
        CopiedPageTitle: "Copied full page markdown",
        Ready: "Ready",
        Guide: "Guide",
        DocsCrumb: "Docs",
        ComponentsCrumb: "Components",
        PreviewLabel: "Preview",
        ApiReferenceTitle: "API reference",
        ApiReferenceSubtitleFormat: "Public properties and callbacks on {0}.",
        UntranslatedNotice: "This page has not been translated into Simplified Chinese yet; showing the English original.",
        LoadingText: "Loading documentation…");

    private static readonly GalleryDocUiText s_zh = new(
        OnThisPage: "本页目录",
        BackToTop: "返回顶部",
        CopyPage: "复制整页",
        CopyCode: "复制代码",
        Copied: "已复制",
        CopiedPageTitle: "已复制整页 Markdown 文档",
        Ready: "就绪",
        Guide: "指南",
        DocsCrumb: "文档",
        ComponentsCrumb: "组件",
        PreviewLabel: "预览",
        ApiReferenceTitle: "API 参考",
        ApiReferenceSubtitleFormat: "{0} 的公开属性与回调。",
        UntranslatedNotice: "此页面尚未提供简体中文译本，当前显示英文原文。",
        LoadingText: "正在加载文档…");

    public static GalleryDocUiText For(string? language)
        => GalleryDocLanguages.Normalize(language) == GalleryDocLanguages.ZhCn ? s_zh : s_en;
}

/// <summary>Structured Markdown block AST parsed once per loaded page (zero external dependencies, AOT-safe).</summary>
public abstract record GalleryDocBlock;

public sealed record DocHeadingBlock(int Level, string Text, string AnchorId) : GalleryDocBlock;
public sealed record DocParagraphBlock(string Text) : GalleryDocBlock;
public sealed record DocQuoteBlock(string Text) : GalleryDocBlock;
public sealed record DocListBlock(bool Ordered, IReadOnlyList<string> Items) : GalleryDocBlock;
public sealed record DocCodeFenceBlock(string Language, string Code) : GalleryDocBlock;
public sealed record DocTableBlock(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows) : GalleryDocBlock;
public sealed record DocDemoBlock(string Name, bool IsHero) : GalleryDocBlock;
public sealed record DocApiDirectiveBlock(string Target) : GalleryDocBlock;
public sealed record DocRuleBlock() : GalleryDocBlock;

/// <summary>One parsed TOC entry corresponding to a rendered section anchor.</summary>
public sealed record GalleryDocTocItem(string Title, string AnchorId);

/// <summary>
/// Loaded and parsed documentation page for one <see cref="GalleryEntry"/> in one language.
/// </summary>
public sealed class GalleryDocPage
{
    public required string Slug { get; init; }
    public required string RequestedLanguage { get; init; }
    public required string ActualLanguage { get; init; }
    public required string RelativePath { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public required string BodyMarkdown { get; init; }
    public required IReadOnlyList<GalleryDocBlock> Blocks { get; init; }
    public required IReadOnlyList<GalleryDocTocItem> TocItems { get; init; }
    public required bool HasDemoTags { get; init; }
    public required bool HasApiDirective { get; init; }
    public bool IsFallback => !string.Equals(ActualLanguage, RequestedLanguage, StringComparison.OrdinalIgnoreCase);

    /// <summary>Builds self-contained Markdown for the "Copy page" action, expanding embedded live demos.</summary>
    public string BuildCopyMarkdown(GalleryEntry entry, ComponentPageSpec spec)
        => GalleryDocs.BuildCopyMarkdown(this, entry, spec);
}
