using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public sealed record SpecialDemoItem(string Name, string Description, Func<Node> Factory);

/// <summary>
/// Registry mapping every <see cref="GalleryEntry.Slug"/> to its live preview demos, copyable C# snippets,
/// and API reference table. Populated across partial files in <c>Demos/</c>.
/// </summary>
public static partial class ComponentDemoRegistry
{
    // Per-batch WeakReference caches: only the batch owning the requested page is built on demand,
    // and inactive batches can be reclaimed by GC instead of pinning all specs forever.
    private static readonly object s_gate = new();
    private static readonly Dictionary<string, Func<ComponentPageSpec>> s_componentOverrides = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, WeakReference<ComponentPageSpec>> s_overrideCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Dictionary<string, SpecialDemoItem>> s_specialItemOverrides = new(StringComparer.OrdinalIgnoreCase);
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchPro;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchEditors;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchTrack3;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchApplications;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchSpecial;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchBlocksAndMobile;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchA;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchB;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchC;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchTrack1;
    private static WeakReference<Dictionary<string, ComponentPageSpec>>? s_batchTrack2;

    private static Dictionary<string, ComponentPageSpec> GetOrBuildBatch(
        ref WeakReference<Dictionary<string, ComponentPageSpec>>? slot,
        Action<Dictionary<string, ComponentPageSpec>> register)
    {
        if (slot is not null && slot.TryGetTarget(out var cached))
        {
            return cached;
        }
        var map = new Dictionary<string, ComponentPageSpec>(StringComparer.OrdinalIgnoreCase);
        register(map);
        slot = new WeakReference<Dictionary<string, ComponentPageSpec>>(map);
        return map;
    }

    static partial void RegisterBatchA(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterBatchB(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterBatchC(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterPro(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterMarkdownAndEditor(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterTrack1(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterTrack2(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterTrack3(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterApplications(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterSpecial(Dictionary<string, ComponentPageSpec> map);
    static partial void RegisterBlocksAndMobile(Dictionary<string, ComponentPageSpec> map);

    /// <summary>
    /// Registers an isolated, per-component page specification (typically from a <c>[ModuleInitializer]</c>
    /// in <c>Demos/Components/&lt;Name&gt;Demo.cs</c>). Takes precedence over batch registries.
    /// </summary>
    public static void RegisterComponent(string slug, Func<ComponentPageSpec> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentNullException.ThrowIfNull(factory);
        lock (s_gate)
        {
            s_componentOverrides[slug] = factory;
            s_overrideCache.Remove(slug);
        }
    }

    /// <summary>
    /// Registers an isolated, per-component showcase item inside a Special / Special.Ai group page
    /// (typically from a <c>[ModuleInitializer]</c> in <c>Demos/Components/&lt;Name&gt;Demo.cs</c>).
    /// </summary>
    public static void RegisterSpecialItem(string groupSlug, string itemName, SpecialDemoItem item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupSlug);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemName);
        ArgumentNullException.ThrowIfNull(item);
        lock (s_gate)
        {
            if (!s_specialItemOverrides.TryGetValue(groupSlug, out var group))
            {
                group = new Dictionary<string, SpecialDemoItem>(StringComparer.OrdinalIgnoreCase);
                s_specialItemOverrides[groupSlug] = group;
            }
            group[itemName] = item;
        }
    }

    internal static SpecialDemoItem ResolveSpecialItem(string groupSlug, SpecialDemoItem fallback)
    {
        lock (s_gate)
        {
            if (s_specialItemOverrides.TryGetValue(groupSlug, out var group)
                && group.TryGetValue(fallback.Name, out var overridden))
            {
                return overridden;
            }
        }
        return fallback;
    }

    public static ComponentPageSpec Get(GalleryEntry entry)
    {
        lock (s_gate)
        {
            if (s_componentOverrides.TryGetValue(entry.Slug, out var overrideFactory))
            {
                if (s_overrideCache.TryGetValue(entry.Slug, out var cachedRef) && cachedRef.TryGetTarget(out var cachedSpec))
                {
                    return cachedSpec;
                }
                var built = overrideFactory();
                s_overrideCache[entry.Slug] = new WeakReference<ComponentPageSpec>(built);
                return built;
            }

            // Fast path: Track 1 slugs (avoid falling through and building BatchA+B+C first)
            if (entry.Slug is "field" or "search-box" or "expanding-search" or "toggle-group" or "enum-selector"
                or "billing-price" or "date-range-picker" or "time-picker" or "multi-select" or "tree-select"
                or "cascader" or "morph-select" or "transfer-box" or "money-input" or "phone-input"
                or "mention-input" or "scrub-input" or "token-text-editor" or "on-screen-keyboard")
            {
                if (GetOrBuildBatch(ref s_batchTrack1, static m => RegisterTrack1(m)).TryGetValue(entry.Slug, out var t1Spec))
                {
                    return t1Spec;
                }
            }

            // Fast path: Track 2 slugs (avoid falling through and building BatchA+B+C+Track1+Pro first)
            if (entry.Slug is "tree-table" or "reorderable-list" or "filter-toolbar" or "text-filter-box"
                or "number-filter-box" or "property-grid" or "progress-ring" or "onboarding-checklist"
                or "lens-range" or "range-histogram-slider" or "ruler-slider" or "back-to-top"
                or "cyclic-panel" or "full-screen-panel" or "sticky" or "tile-panel" or "waterfall-panel"
                or "arc-window" or "title-bar" or "window-caption-buttons" or "metric-ticker"
                or "expandable-content" or "swipe-actions" or "card-stack" or "page-viewer"
                or "radial-menu" or "cookie-consent" or "toast-card" or "fluid-tab-control"
                or "splash-screen" or "hover-card-profile" or "in-view-title" or "slot-text"
                or "wave-text" or "illustration" or "data-flow" or "multi-region-failover"
                or "payment-flow" or "vector-search")
            {
                if (GetOrBuildBatch(ref s_batchTrack2, static m => RegisterTrack2(m)).TryGetValue(entry.Slug, out var t2Spec))
                {
                    return t2Spec;
                }
            }

            // Fast path: Applications & Media/3D batch (11 packages)
            if (entry.CategoryCode is "Applications" or "MediaAnd3D")
            {
                if (GetOrBuildBatch(ref s_batchApplications, static m => RegisterApplications(m)).TryGetValue(entry.Slug, out var appSpec))
                {
                    return appSpec;
                }
            }

            // Fast path: Special & Special AI batch (121 components across 17 pages)
            if (entry.SectionCode is "Special")
            {
                if (GetOrBuildBatch(ref s_batchSpecial, static m => RegisterSpecial(m)).TryGetValue(entry.Slug, out var spSpec))
                {
                    return spSpec;
                }
            }

            // Fast path: Blocks & Screens + Mobile batch (153 blocks/screens + 36 mobile controls)
            if (entry.SectionCode is "Blocks" or "Screens" || entry.CategoryCode is "Mobile")
            {
                if (GetOrBuildBatch(ref s_batchBlocksAndMobile, static m => RegisterBlocksAndMobile(m)).TryGetValue(entry.Slug, out var bmSpec))
                {
                    return bmSpec;
                }
            }

            // Fast path: check Track 3 charts & standalone packages batch
            if (entry.Slug is "activity-heatmap" or "brush-chart" or "ridgeline" or "slope-chart" or "streamgraph"
                or "treemap" or "waffle-chart" or "beeswarm" or "chord-diagram" or "wind-rose-chart"
                or "qr-code" or "gradient-mesh" or "pixel-theme")
            {
                if (GetOrBuildBatch(ref s_batchTrack3, static m => RegisterTrack3(m)).TryGetValue(entry.Slug, out var t3Spec))
                {
                    return t3Spec;
                }
            }

            // Fast path: check extended interactive & charts batch directly for AwA.Arc.Pro / AwA.Arc.AdvancedCharts
            if (entry.Package is "AwA.Arc.Pro" or "AwA.Arc.AdvancedCharts")
            {
                if (GetOrBuildBatch(ref s_batchPro, static m => RegisterPro(m)).TryGetValue(entry.Slug, out var proSpec))
                {
                    return proSpec;
                }
            }

            // Fast path: check optional Markdown/Chat/Monaco batch for matching slugs
            if (entry.Slug is "markdown" or "chat-thread" or "code-editor" or "diff-editor")
            {
                if (GetOrBuildBatch(ref s_batchEditors, static m => RegisterMarkdownAndEditor(m)).TryGetValue(entry.Slug, out var edSpec))
                {
                    return edSpec;
                }
            }

            // Probe any already-alive batches first before building a new one
            if (s_batchA is not null && s_batchA.TryGetTarget(out var a) && a.TryGetValue(entry.Slug, out var sa)) return sa;
            if (s_batchB is not null && s_batchB.TryGetTarget(out var b) && b.TryGetValue(entry.Slug, out var sb)) return sb;
            if (s_batchC is not null && s_batchC.TryGetTarget(out var c) && c.TryGetValue(entry.Slug, out var sc)) return sc;
            if (s_batchPro is not null && s_batchPro.TryGetTarget(out var p) && p.TryGetValue(entry.Slug, out var sp)) return sp;
            if (s_batchTrack1 is not null && s_batchTrack1.TryGetTarget(out var t1) && t1.TryGetValue(entry.Slug, out var st1)) return st1;
            if (s_batchTrack2 is not null && s_batchTrack2.TryGetTarget(out var t2) && t2.TryGetValue(entry.Slug, out var st2)) return st2;
            if (s_batchApplications is not null && s_batchApplications.TryGetTarget(out var ap) && ap.TryGetValue(entry.Slug, out var sap)) return sap;
            if (s_batchSpecial is not null && s_batchSpecial.TryGetTarget(out var spp) && spp.TryGetValue(entry.Slug, out var sspp)) return sspp;
            if (s_batchBlocksAndMobile is not null && s_batchBlocksAndMobile.TryGetTarget(out var bm) && bm.TryGetValue(entry.Slug, out var sbm)) return sbm;

            // Hint batch order by category so visiting a late category (e.g. Tables/Charts) doesn't JIT BatchA+B unnecessarily
            bool preferC = entry.CategoryCode is "Tables" or "Charts" or "Overlays" or "Messages" or "Progress" or "Media" or "Avatars" or "TextEffects" or "Forms";
            bool preferB = entry.CategoryCode is "Inputs" or "TextFields" or "SpecialInputs" or "Sliders" or "Selects" or "Pickers" or "Editors" or "Menus";

            if (preferC)
            {
                if (GetOrBuildBatch(ref s_batchC, static m => RegisterBatchC(m)).TryGetValue(entry.Slug, out var s)) return s;
                if (GetOrBuildBatch(ref s_batchB, static m => RegisterBatchB(m)).TryGetValue(entry.Slug, out s)) return s;
                if (GetOrBuildBatch(ref s_batchA, static m => RegisterBatchA(m)).TryGetValue(entry.Slug, out s)) return s;
            }
            else if (preferB)
            {
                if (GetOrBuildBatch(ref s_batchB, static m => RegisterBatchB(m)).TryGetValue(entry.Slug, out var s)) return s;
                if (GetOrBuildBatch(ref s_batchA, static m => RegisterBatchA(m)).TryGetValue(entry.Slug, out s)) return s;
                if (GetOrBuildBatch(ref s_batchC, static m => RegisterBatchC(m)).TryGetValue(entry.Slug, out s)) return s;
            }
            else
            {
                if (GetOrBuildBatch(ref s_batchA, static m => RegisterBatchA(m)).TryGetValue(entry.Slug, out var s)) return s;
                if (GetOrBuildBatch(ref s_batchB, static m => RegisterBatchB(m)).TryGetValue(entry.Slug, out s)) return s;
                if (GetOrBuildBatch(ref s_batchC, static m => RegisterBatchC(m)).TryGetValue(entry.Slug, out s)) return s;
            }

            if (GetOrBuildBatch(ref s_batchTrack1, static m => RegisterTrack1(m)).TryGetValue(entry.Slug, out var fallbackTrack1))
            {
                return fallbackTrack1;
            }

            if (GetOrBuildBatch(ref s_batchPro, static m => RegisterPro(m)).TryGetValue(entry.Slug, out var fallbackPro))
            {
                return fallbackPro;
            }

            if (GetOrBuildBatch(ref s_batchTrack2, static m => RegisterTrack2(m)).TryGetValue(entry.Slug, out var track2Spec))
            {
                return track2Spec;
            }
        }

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    entry.Summary,
                    _ => new UIText($"Preview for {entry.Title}") { Class = "text-sm text-secondary" },
                    $"// {entry.ClassName} example\nnew {entry.ClassName}();",
                    IsHero: true),
            ],
            []);
    }
}
