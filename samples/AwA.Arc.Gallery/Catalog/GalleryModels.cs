using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Catalog;

/// <summary>Top-level gallery route kind matching ArcGallery.</summary>
public enum GalleryRouteKind
{
    Home,
    ComponentsIndex,
    Component,
    Docs
}

/// <summary>Route value object representing the current gallery page.</summary>
public sealed record GalleryRoute(GalleryRouteKind Kind, string? Slug = null)
{
    public static GalleryRoute Home { get; } = new(GalleryRouteKind.Home);
    public static GalleryRoute ComponentsIndex { get; } = new(GalleryRouteKind.ComponentsIndex);
    public static GalleryRoute ForComponent(string slug) => new(GalleryRouteKind.Component, slug);
    public static GalleryRoute ForDoc(string slug) => new(GalleryRouteKind.Docs, slug);
}

/// <summary>One row in a component page's API Reference table.</summary>
public sealed record ApiPropSpec(string Name, string Type, string Default, string Description);

/// <summary>Editor kind for a live playground property knob (matches ArcGallery's .knobs spec).</summary>
public enum PlaygroundKnobKind
{
    Switch,
    Choice,
    Number,
    Text
}

/// <summary>One choice option for a <see cref="PlaygroundKnobKind.Choice"/> knob.</summary>
public sealed record PlaygroundChoice(string Value, string Label);

/// <summary>
/// One editable property in a Hero demo's Playground panel, matching ArcGallery's <c>Playground.knobs</c>.
/// </summary>
public sealed record PlaygroundKnob(
    string Name,
    PlaygroundKnobKind Kind,
    object DefaultValue,
    string? Group = null,
    IReadOnlyList<PlaygroundChoice>? Choices = null,
    IReadOnlyList<string>? Presets = null,
    double Min = 0,
    double Max = 100,
    double Step = 1,
    bool IsInteger = false);

/// <summary>
/// Interactive Hero Playground specification: live knobs beside the Hero stage with live .awaui and C# snippets.
/// </summary>
public sealed record ComponentPlaygroundSpec(
    string ComponentTag,
    IReadOnlyList<PlaygroundKnob> Knobs,
    Func<IReadOnlyDictionary<string, object>, ToastStore, Node> CreatePreview,
    Func<IReadOnlyDictionary<string, object>, string> BuildAwaui,
    Func<IReadOnlyDictionary<string, object>, string> BuildCSharp);

/// <summary>One live example section (Preview + Code tabs) on a component page.</summary>
public sealed record ComponentDemoSection(
    string Title,
    string Description,
    Func<ToastStore, Node> CreatePreview,
    string Code,
    bool IsHero = false,
    string? AwauiCode = null,
    ComponentPlaygroundSpec? Playground = null);

/// <summary>Full demo & documentation payload for a single component or doc page.</summary>
public sealed record ComponentPageSpec(
    IReadOnlyList<ComponentDemoSection> Examples,
    IReadOnlyList<ApiPropSpec> ApiProps,
    string? Guidance = null);

/// <summary>One entry in the gallery catalog (a component, block, screen, special component, or docs page).</summary>
public sealed record GalleryEntry(
    string Slug,
    string ClassName,
    string Title,
    string CategoryCode,
    string CategoryTitle,
    string Summary,
    string Package = "AwA.Arc",
    bool IsDoc = false,
    bool Implemented = true,
    bool IsArc = true,
    string? ArcSlug = null,
    bool IsPro = false,
    string SectionCode = "Components",
    string SectionTitle = "Components");

/// <summary>One sidebar subcategory group inside a top-level <see cref="GallerySection"/>.</summary>
public sealed record GalleryCategory(
    string Code,
    string Title,
    string AtlasGroup,
    IReadOnlyList<GalleryEntry> Entries,
    string SectionCode = "Components",
    string SectionTitle = "Components");

/// <summary>One top-level sidebar section matching uiarc.dev (Components, Blocks, Screens, Special components, Mobile).</summary>
public sealed record GallerySection(
    string Code,
    string Title,
    IReadOnlyList<GalleryCategory> Categories);
