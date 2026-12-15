using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AwA.Arc.Gallery.Catalog;

namespace AwA.Arc.AgentDocs;

public sealed record InventoryEntry(
    string Slug,
    string ClassName,
    string Title,
    string Summary,
    string Package,
    string SectionCode,
    string SectionTitle,
    string CategoryCode,
    string CategoryTitle,
    bool IsDoc,
    bool IsArcPort,
    string? UpstreamArcSlug,
    bool IsGroup,
    GalleryEntry? GalleryEntry,
    string? GroupSlug = null);

public static class InventoryFactory
{
    private static readonly (string Group, string Type, string Title)[] MobileItems =
    [
        ("mobile-shell", "Page", "Mobile page"),
        ("mobile-shell", "Navbar", "Mobile navbar"),
        ("mobile-shell", "Tabbar", "Mobile tabbar"),
        ("mobile-shell", "Toolbar", "Mobile toolbar"),
        ("mobile-shell", "NavigationStack", "Mobile navigation stack"),
        ("mobile-shell", "SideDrawer", "Mobile side drawer"),
        ("mobile-actions", "Button", "Mobile button"),
        ("mobile-actions", "IconButton", "Mobile icon button"),
        ("mobile-text-fields", "TextField", "Mobile text field"),
        ("mobile-text-fields", "TextArea", "Mobile text area"),
        ("mobile-text-fields", "Searchbar", "Mobile searchbar"),
        ("mobile-text-fields", "PinInput", "Mobile PIN input"),
        ("mobile-text-fields", "TextEditMenu", "Mobile text edit menu"),
        ("mobile-selection", "Checkbox", "Mobile checkbox"),
        ("mobile-selection", "Switch", "Mobile switch"),
        ("mobile-selection", "Radio", "Mobile radio"),
        ("mobile-selection", "RadioCards", "Mobile radio cards"),
        ("mobile-selection", "Segmented", "Mobile segmented control"),
        ("mobile-selection", "TouchSlider", "Mobile touch slider"),
        ("mobile-selection", "NumberStepper", "Mobile number stepper"),
        ("mobile-selection", "WheelPicker", "Mobile wheel picker"),
        ("mobile-selection", "DateWheelPicker", "Mobile date wheel picker"),
        ("mobile-selection", "Picker", "Mobile picker"),
        ("mobile-lists", "ListGroup", "Mobile list group"),
        ("mobile-lists", "ListCell", "Mobile list cell"),
        ("mobile-lists", "ListItem", "Mobile list item"),
        ("mobile-lists", "SwipeableRow", "Mobile swipeable row"),
        ("mobile-lists", "PullToRefresh", "Mobile pull to refresh"),
        ("mobile-lists", "InfiniteScroll", "Mobile infinite scroll"),
        ("mobile-lists", "CarouselPager", "Mobile carousel pager"),
        ("mobile-overlays", "ActionSheet", "Mobile action sheet"),
        ("mobile-overlays", "BannerNotification", "Mobile banner notification"),
        ("mobile-overlays", "Dialog", "Mobile dialog"),
        ("mobile-overlays", "ModalPage", "Mobile modal page"),
        ("mobile-overlays", "Sheet", "Mobile sheet"),
        ("mobile-overlays", "Toast", "Mobile toast"),
    ];

    public static IReadOnlyList<InventoryEntry> Create()
    {
        var entries = new List<InventoryEntry>();
        foreach (var doc in GalleryCatalog.Docs)
        {
            entries.Add(FromGallery(doc));
        }
        foreach (var entry in GalleryCatalog.Sections.SelectMany(s => s.Categories).SelectMany(c => c.Entries))
        {
            entries.Add(FromGallery(entry));
        }

        var familyTitles = entries
            .Where(e => e.CategoryCode == "Mobile")
            .ToDictionary(e => e.Slug, e => (e.Title, e.Summary), StringComparer.Ordinal);
        foreach (var mobile in MobileItems)
        {
            string slug = "mobile-" + ToKebabCase(mobile.Type);
            var family = familyTitles[mobile.Group];
            entries.Add(new InventoryEntry(
                slug,
                "AwA.Arc.Mobile." + mobile.Type,
                mobile.Title,
                family.Summary,
                "AwA.Arc.Mobile",
                "Components",
                "Components",
                "Mobile",
                "Mobile",
                false,
                false,
                null,
                false,
                null,
                mobile.Group));
        }
        return entries;
    }

    private static string ToKebabCase(string pascal)
    {
        var chars = new List<char>(pascal.Length + 4);
        for (int i = 0; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (i > 0 && char.IsUpper(c))
            {
                chars.Add('-');
            }
            chars.Add(char.ToLowerInvariant(c));
        }
        return new string(chars.ToArray());
    }

    private static InventoryEntry FromGallery(GalleryEntry entry)
    {
        bool isMobileGroup = entry.CategoryCode == "Mobile" && entry.ClassName.StartsWith("Mobile.", StringComparison.Ordinal);
        return new InventoryEntry(
            entry.Slug,
            entry.ClassName,
            entry.Title,
            entry.Summary,
            entry.Package,
            entry.SectionCode,
            entry.SectionTitle,
            entry.CategoryCode,
            entry.CategoryTitle,
            entry.IsDoc,
            entry.IsArc,
            entry.ArcSlug,
            isMobileGroup,
            entry);
    }

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> MobileChildrenByGroup()
    {
        return MobileItems
            .GroupBy(item => item.Group, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(item => "mobile-" + ToKebabCase(item.Type)).ToArray(),
                StringComparer.Ordinal);
    }

    public static IReadOnlyList<Type> LoadArcTypes()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies().ToList();
        foreach (string file in Directory.GetFiles(AppContext.BaseDirectory, "AwA.Arc*.dll"))
        {
            try
            {
                var name = AssemblyName.GetAssemblyName(file);
                if (assemblies.All(a => !string.Equals(a.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    assemblies.Add(Assembly.Load(name));
                }
            }
            catch
            {
                // Native or malformed satellite files are irrelevant for metadata extraction.
            }
        }
        return assemblies.SelectMany(GetTypes).Where(IsArcComponentNamespace).ToArray();
    }

    private static IEnumerable<Type> GetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    private static bool IsArcComponentNamespace(Type type)
    {
        string? ns = type.Namespace;
        return ns is not null
            && ns.StartsWith("AwA.Arc", StringComparison.Ordinal)
            && !ns.StartsWith("AwA.Arc.Gallery", StringComparison.Ordinal);
    }

    public static Type? ResolveType(InventoryEntry entry, IReadOnlyList<Type> types)
    {
        if (entry.IsDoc || entry.IsGroup)
        {
            return null;
        }
        if (entry.ClassName.Contains('.', StringComparison.Ordinal))
        {
            string fullName = entry.ClassName.StartsWith("Mobile.", StringComparison.Ordinal)
                ? "AwA.Arc." + entry.ClassName
                : entry.ClassName;
            return types.FirstOrDefault(t => string.Equals(t.FullName, fullName, StringComparison.Ordinal));
        }
        var matches = types.Where(t => t.Name == entry.ClassName).ToArray();
        return matches
            .OrderBy(t => string.Equals(t.Assembly.GetName().Name, entry.Package, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(t => t.Namespace == "AwA.Arc" ? 0 : t.Namespace == "AwA.Arc.Blocks" ? 1 : 2)
            .ThenBy(t => t.Namespace?.Length ?? int.MaxValue)
            .FirstOrDefault();
    }

    public static ComponentPageSpec? GetUsefulSpec(InventoryEntry entry)
    {
        if (entry.GalleryEntry is null)
        {
            return null;
        }
        try
        {
            var spec = ComponentDemoRegistry.Get(entry.GalleryEntry);
            bool isFallback = spec.ApiProps.Count == 0
                && spec.Examples.Count == 1
                && spec.Examples[0].Title == "Preview"
                && spec.Examples[0].Description == entry.Summary;
            return isFallback ? null : spec;
        }
        catch
        {
            return null;
        }
    }
}
