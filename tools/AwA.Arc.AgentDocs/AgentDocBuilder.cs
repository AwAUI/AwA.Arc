using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AwA.Arc.Gallery.Catalog;

namespace AwA.Arc.AgentDocs;

public static partial class AgentDocBuilder
{
    public static IReadOnlyList<AgentDocItem> Build(string repoRoot, string baseUrl)
    {
        baseUrl = baseUrl.TrimEnd('/');
        var inventory = InventoryFactory.Create();
        var types = InventoryFactory.LoadArcTypes();
        var sourceDocs = SourceInspector.Scan(repoRoot);
        var mobileChildren = InventoryFactory.MobileChildrenByGroup();
        var catalogTypes = inventory
            .Select(entry => InventoryFactory.ResolveType(entry, types))
            .Where(type => type is not null)
            .Cast<Type>()
            .ToHashSet();
        var items = new List<AgentDocItem>();

        foreach (var entry in inventory)
        {
            var type = InventoryFactory.ResolveType(entry, types);
            var spec = InventoryFactory.GetUsefulSpec(entry);
            SourceTypeDoc? sourceDoc = null;
            if (type is not null)
            {
                if (!sourceDocs.TryGetValue(type.FullName ?? type.Name, out sourceDoc))
                {
                    sourceDocs.TryGetValue(type.Name, out sourceDoc);
                }
            }

            var manualApi = spec?.ApiProps.Select(p => new ApiPropSpecShim(p.Name, p.Type, p.Default, p.Description)).ToArray()
                ?? Array.Empty<ApiPropSpecShim>();
            InspectedApi? api = type is null ? null : ReflectionInspector.Inspect(type, manualApi, sourceDoc, sourceDocs);
            string? registrar = api?.Registrar;
            if (registrar is null)
            {
                var packageAssembly = types.FirstOrDefault(t => string.Equals(t.Assembly.GetName().Name, entry.Package, StringComparison.Ordinal))?.Assembly;
                registrar = packageAssembly is null ? null : ReflectionInspector.FindRegistrar(packageAssembly);
            }
            string kind = entry.SectionCode switch
            {
                "Blocks" => "block",
                "Screens" => "screen",
                "Docs" => "doc",
                _ => "component",
            };
            string folder = kind switch
            {
                "block" => "blocks",
                "screen" => "screens",
                "doc" => "docs",
                _ => "components",
            };
            string markdownUrl = $"{baseUrl}/{folder}/{entry.Slug}.md";
            string galleryUrl = GalleryUrl(baseUrl, entry);
            var examples = spec?.Examples.Select(example => new ExampleDoc(
                    example.Title,
                    example.Description,
                    NormalizeCode(example.Code),
                    example.AwauiCode is null ? null : NormalizeCode(example.AwauiCode),
                    example.IsHero))
                .ToArray() ?? Array.Empty<ExampleDoc>();

            bool hasCurated = Curation.Items.TryGetValue(entry.Slug, out var curated);
            string behaviorText = string.Join('\n', new[] { entry.Summary, sourceDoc?.Summary, spec?.Guidance }.Where(s => !string.IsNullOrWhiteSpace(s))!);
            string[] accessibility = curated?.Accessibility?.ToArray() ?? ExtractBehavior(behaviorText, "accessibility", "keyboard", "focus", "aria", "screen reader", "assistive", "touch target");
            string[] motion = curated?.Motion?.ToArray() ?? ExtractBehavior(behaviorText, "motion", "spring", "animate", "animated", "animation", "morph", "transition", "reduced motion", "blur", "fade", "glid");
            string[] responsive = curated?.Responsive?.ToArray() ?? ExtractBehavior(behaviorText, "responsive", "mobile", "touch", "breakpoint", "hover", "pointer", "resize", "layout", "viewport");
            string[] performance = curated?.Performance?.ToArray() ?? ExtractBehavior(behaviorText, "performance", "allocation", "cache", "virtual", "expensive", "fps", "render", "gc", "memory");
            string[] whenToUse = curated?.WhenToUse?.ToArray() ?? InferWhenToUse(entry);
            string[] whenNotToUse = curated?.WhenNotToUse?.ToArray() ?? InferWhenNotToUse(entry);
            string[] aiNotes = BuildAiNotes(entry, kind, examples, curated);
            string[] keywords = BuildKeywords(entry, type, curated);
            string[] related = BuildRelated(entry, inventory, mobileChildren);
            string[] children = entry.IsGroup && mobileChildren.TryGetValue(entry.Slug, out var groupChildren)
                ? groupChildren.ToArray()
                : Array.Empty<string>();
            var supportingComponents = ExtractSupportingComponents(type, examples, types, sourceDocs, catalogTypes);

            items.Add(new AgentDocItem(
                entry.Slug,
                kind,
                entry.Title,
                entry.Summary,
                entry.SectionTitle,
                entry.CategoryTitle,
                api?.TypeName,
                api?.Namespace,
                NuGetPackageId(entry.Package),
                api?.ImplementationPackage,
                registrar,
                BundleFor(entry),
                galleryUrl,
                markdownUrl,
                entry.IsGroup,
                entry.IsArcPort,
                entry.UpstreamArcSlug,
                keywords,
                whenToUse,
                whenNotToUse,
                accessibility,
                motion,
                responsive,
                performance,
                aiNotes,
                related,
                children,
                sourceDoc?.Summary,
                spec?.Guidance,
                api?.Properties ?? Array.Empty<ApiPropertyDoc>(),
                supportingComponents,
                api?.Models ?? Array.Empty<ApiModelDoc>(),
                examples,
                sourceDoc is null ? api?.SourceFiles ?? Array.Empty<string>() : [sourceDoc.File]));
        }
        return items;
    }

    private static IReadOnlyList<SupportingComponentDoc> ExtractSupportingComponents(
        Type? rootType,
        IReadOnlyList<ExampleDoc> examples,
        IReadOnlyList<Type> types,
        IReadOnlyDictionary<string, SourceTypeDoc> sourceDocs,
        HashSet<Type> catalogTypes)
    {
        if (rootType is null)
        {
            return [];
        }

        var candidateTypes = new List<Type>();
        void AddCandidate(Type candidate)
        {
            if (candidate == rootType
                || !candidate.IsPublic
                || candidate.IsAbstract
                || !IsAwauiComponent(candidate)
                || catalogTypes.Contains(candidate)
                || candidateTypes.Contains(candidate))
            {
                return;
            }
            candidateTypes.Add(candidate);
        }

        if (examples.Count != 0)
        {
            var identifiers = new List<string>();
            foreach (var example in examples)
            {
                string code = example.CSharp + "\n" + example.Awaui;
                foreach (Match match in Regex.Matches(code, "new\\s+([A-Z][A-Za-z0-9_]*)"))
                {
                    identifiers.Add(match.Groups[1].Value);
                }
                foreach (Match match in Regex.Matches(code, "</?([A-Z][A-Za-z0-9_]*)"))
                {
                    identifiers.Add(match.Groups[1].Value);
                }
            }

            foreach (string identifier in identifiers.Distinct(StringComparer.Ordinal))
            {
                if (identifier == rootType.Name)
                {
                    continue;
                }
                var candidate = types
                    .Where(type => type.Name == identifier
                        && type.IsPublic
                        && !type.IsAbstract
                        && IsAwauiComponent(type)
                        && !catalogTypes.Contains(type))
                    .OrderBy(type => type.Assembly == rootType.Assembly ? 0 : 1)
                    .ThenBy(type => type.Namespace == rootType.Namespace ? 0 : 1)
                    .ThenBy(type => type.Namespace?.Length ?? int.MaxValue)
                    .FirstOrDefault();
                if (candidate is not null)
                {
                    AddCandidate(candidate);
                }
            }
        }

        foreach (var property in rootType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            AddCandidate(property.PropertyType);
            foreach (var argument in property.PropertyType.GetGenericArguments())
            {
                AddCandidate(argument);
            }
        }

        var result = new List<SupportingComponentDoc>();
        foreach (var candidate in candidateTypes)
        {
            SourceTypeDoc? partSourceDoc = null;
            if (!sourceDocs.TryGetValue(candidate.FullName ?? candidate.Name, out partSourceDoc))
            {
                sourceDocs.TryGetValue(candidate.Name, out partSourceDoc);
            }
            var inspected = ReflectionInspector.Inspect(candidate, Array.Empty<ApiPropSpecShim>(), partSourceDoc, sourceDocs);
            result.Add(new SupportingComponentDoc(
                candidate.Name,
                candidate.FullName ?? candidate.Name,
                partSourceDoc?.Summary,
                inspected.Properties,
                inspected.Models));
        }
        return result
            .OrderBy(part => part.Name, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool IsAwauiComponent(Type type)
    {
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == "AwAUI.UI.Component")
            {
                return true;
            }
        }
        return false;
    }

    private static string GalleryUrl(string baseUrl, InventoryEntry entry)
    {
        if (entry.IsDoc)
        {
            return $"{baseUrl}/docs/{entry.Slug}";
        }
        return $"{baseUrl}/{BundleFor(entry)}/{entry.GroupSlug ?? entry.Slug}";
    }

    private static string BundleFor(InventoryEntry entry)
    {
        if (entry.IsDoc)
        {
            return "core";
        }
        string pkg = entry.Package;
        if (pkg is "AwA.Arc.Special" or "AwA.Arc.Special.Ai")
        {
            return "ai";
        }
        if (pkg.StartsWith("AwA.Arc.Blocks", StringComparison.Ordinal) || pkg == "AwA.Arc.Mobile")
        {
            return "blocks";
        }
        if (pkg.StartsWith("AwA.Arc.Editor", StringComparison.Ordinal)
            || pkg is "AwA.Arc.Monarch" or "AwA.Arc.Highlighting" or "AwA.Arc.Markdown" or "AwA.Arc.Chat" or "AwA.Arc.A2UI"
                or "AwA.Arc.RichTextEditor" or "AwA.Arc.Graphics3D" or "AwA.Arc.Video" or "AwA.Arc.Audio" or "AwA.Arc.Pdf"
                or "AwA.Arc.Terminal" or "AwA.Arc.Dock" or "AwA.Arc.Ribbon" or "AwA.Arc.Workflow"
                or "AwA.Arc.Spreadsheet" or "AwA.Arc.Reporting" or "AwA.Arc.Planning"
            || pkg.StartsWith("AwA.Arc.StreamMark", StringComparison.Ordinal))
        {
            return "studio";
        }
        return "core";
    }

    private static string NuGetPackageId(string package)
        => package.StartsWith("AwA.Arc", StringComparison.Ordinal)
            ? "AwAUI.Arc" + package["AwA.Arc".Length..]
            : package;

    private static string NormalizeCode(string code)
    {
        string normalized = code.Replace("\r\n", "\n", StringComparison.Ordinal).Trim('\n', ' ');
        return normalized.Length == 0 ? normalized : normalized + "\n";
    }

    private static string[] ExtractBehavior(string text, params string[] terms)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }
        var sentences = Regex.Split(text.Replace('\n', ' '), "(?<=[.!?])\\s+")
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToArray();
        var matches = sentences
            .Where(sentence => terms.Any(term => sentence.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Distinct(StringComparer.Ordinal)
            .Take(4)
            .ToArray();
        if (matches.Length > 0)
        {
            return matches;
        }
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => terms.Any(term => line.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Take(3)
            .ToArray();
    }

    private static string[] InferWhenToUse(InventoryEntry entry)
    {
        if (entry.IsGroup)
        {
            return [$"Use this family overview to choose among the individual {entry.Title} controls listed in Children items."];
        }
        if (entry.IsDoc)
        {
            return ["Use this guide before composing components when the topic affects registration, theme tokens, motion, or visual setup."];
        }
        string summary = entry.Summary.Trim().TrimEnd('.');
        if (summary.Length == 0)
        {
            return [$"Use when the requested UI matches {entry.Title}."];
        }
        string phrase = summary.Length > 1 && char.IsUpper(summary[1])
            ? summary
            : char.ToLowerInvariant(summary[0]) + summary[1..];
        return [$"Use when you need {phrase}."];
    }

    private static string[] InferWhenNotToUse(InventoryEntry entry)
    {
        if (entry.IsGroup)
        {
            return ["Do not instantiate this family overview as a component; choose one of its child mobile controls."];
        }
        if (entry.IsDoc)
        {
            return [];
        }
        return ["Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent."];
    }

    private static string[] BuildAiNotes(InventoryEntry entry, string kind, IReadOnlyList<ExampleDoc> examples, CuratedAgentDoc? curated)
    {
        var notes = new List<string>
        {
            "Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.",
            "Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens."
        };
        if (examples.Any(e => e.Awaui is not null))
        {
            notes.Add("This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.");
        }
        if (kind is "block" or "screen")
        {
            notes.Add("Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.");
        }
        if (entry.IsGroup)
        {
            notes.Add("This is a family overview, not a concrete control; follow the child item links before writing code.");
        }
        if (curated?.AiNotes is not null)
        {
            notes.AddRange(curated.AiNotes);
        }
        return notes.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static string[] BuildKeywords(InventoryEntry entry, Type? type, CuratedAgentDoc? curated)
    {
        var words = new List<string>
        {
            "awaui arc",
            "csharp " + entry.Title.ToLowerInvariant(),
            entry.Title.ToLowerInvariant(),
            entry.CategoryTitle.ToLowerInvariant(),
            entry.SectionTitle.ToLowerInvariant(),
        };
        if (type is not null)
        {
            words.Add(type.Name.ToLowerInvariant());
            words.Add("awaui " + type.Name.ToLowerInvariant());
        }
        if (entry.UpstreamArcSlug is not null)
        {
            words.Add("react arc " + entry.UpstreamArcSlug);
        }
        if (curated?.Keywords is not null)
        {
            words.AddRange(curated.Keywords);
        }
        return words.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static string[] BuildRelated(
        InventoryEntry entry,
        IReadOnlyList<InventoryEntry> inventory,
        IReadOnlyDictionary<string, IReadOnlyList<string>> mobileChildren)
    {
        var related = new List<string>();
        if (entry.GroupSlug is not null)
        {
            related.Add(entry.GroupSlug);
            if (mobileChildren.TryGetValue(entry.GroupSlug, out var siblings))
            {
                related.AddRange(siblings.Where(slug => slug != entry.Slug).Take(4));
            }
        }
        if (entry.IsGroup && mobileChildren.TryGetValue(entry.Slug, out var children))
        {
            related.AddRange(children);
        }
        related.AddRange(inventory
            .Where(other => other.Slug != entry.Slug
                && other.SectionCode == entry.SectionCode
                && other.CategoryCode == entry.CategoryCode
                && other.CategoryCode != "Mobile")
            .Select(other => other.Slug)
            .Take(5));
        return related.Distinct(StringComparer.Ordinal).Take(6).ToArray();
    }
}
