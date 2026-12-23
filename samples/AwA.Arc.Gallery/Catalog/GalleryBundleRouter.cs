using System;

namespace AwA.Arc.Gallery.Catalog;

/// <summary>
/// Maps each <see cref="GalleryEntry"/> to its split NetWasm bundle (<c>core</c>, <c>ai</c>, <c>blocks</c>, <c>editor</c>, <c>studio</c>, <c>office</c>)
/// so multi-bundle WebAssembly hosts only download the active feature domain on demand.
/// Desktop and full builds compile with <see cref="CurrentBundle"/> == <c>"all"</c>.
/// </summary>
public static class GalleryBundleRouter
{
    public const string CurrentBundle =
#if ARC_BUNDLE_CORE
        "core";
#elif ARC_BUNDLE_AI
        "ai";
#elif ARC_BUNDLE_BLOCKS
        "blocks";
#elif ARC_BUNDLE_EDITOR
        "editor";
#elif ARC_BUNDLE_MARKDOWN
        "markdown";
#elif ARC_BUNDLE_STUDIO
        "studio";
#elif ARC_BUNDLE_OFFICE
        "office";
#else
        "all";
#endif

    /// <summary>
    /// Optional host callback invoked when the user navigates to a component owned by a different WASM bundle:
    /// <c>(targetBundle, slug, isDark)</c>. Returns true if the host handled the bundle switch.
    /// </summary>
    public static Func<string, string, bool, bool>? SwitchBundleHandler { get; set; }

    /// <summary>
    /// Optional host callback invoked on in-bundle navigation so browser hosts can push clean URL paths
    /// (e.g. <c>/arc/components</c>, <c>/arc/ai/server-rack</c>, <c>/arc/docs/getting-started</c>).
    /// </summary>
    public static Action<string>? PushPathHandler { get; set; }

    public static string PathForRoute(GalleryRoute route)
    {
        return route.Kind switch
        {
            GalleryRouteKind.Home => "/arc",
            GalleryRouteKind.ComponentsIndex => "/arc/components",
            GalleryRouteKind.Docs when !string.IsNullOrEmpty(route.Slug) => $"/arc/docs/{route.Slug}",
            GalleryRouteKind.Component when !string.IsNullOrEmpty(route.Slug) =>
                GalleryCatalog.FindBySlug(route.Slug) is { } entry
                    ? $"/arc/{BundleForEntry(entry)}/{entry.Slug}"
                    : $"/arc/core/{route.Slug}",
            _ => "/arc",
        };
    }

    public static string BundleForEntry(GalleryEntry entry)
    {
        if (entry.IsDoc) return CurrentBundle == "all" ? "all" : CurrentBundle;

        string pkg = entry.Package;
        if (string.Equals(pkg, "AwA.Arc.Special", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Special.Ai", StringComparison.OrdinalIgnoreCase))
        {
            return "ai";
        }

        if (pkg.StartsWith("AwA.Arc.Blocks", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Mobile", StringComparison.OrdinalIgnoreCase))
        {
            return "blocks";
        }

        if (pkg.StartsWith("AwA.Arc.Editor", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Monarch", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Highlighting", StringComparison.OrdinalIgnoreCase))
        {
            return "editor";
        }

        if (string.Equals(pkg, "AwA.Arc.Markdown", StringComparison.OrdinalIgnoreCase)
            || pkg.StartsWith("AwA.Arc.StreamMark", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Chat", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.A2UI", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.RichTextEditor", StringComparison.OrdinalIgnoreCase))
        {
            return "markdown";
        }

        if (string.Equals(pkg, "AwA.Arc.Spreadsheet", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Reporting", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Planning", StringComparison.OrdinalIgnoreCase))
        {
            return "office";
        }

        if (string.Equals(pkg, "AwA.Arc.Graphics3D", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Video", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Audio", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Pdf", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Terminal", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Dock", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Ribbon", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.Workflow", StringComparison.OrdinalIgnoreCase)
            || string.Equals(pkg, "AwA.Arc.DataGrid", StringComparison.OrdinalIgnoreCase))
        {
            return "studio";
        }

        return "core";
    }

    public static bool TrySwitchForSlug(string slug, bool isDark)
    {
        if (CurrentBundle == "all" || SwitchBundleHandler is null)
        {
            return false;
        }
        var entry = GalleryCatalog.FindBySlug(slug);
        if (entry is null || entry.IsDoc)
        {
            return false;
        }
        string target = BundleForEntry(entry);
        if (string.Equals(target, CurrentBundle, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return SwitchBundleHandler(target, entry.Slug, isDark);
    }
}
