using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AwA.Arc.AgentDocs;

public sealed record ApiPropertyDoc(
    string Name,
    string Type,
    string DefaultValue,
    string Access,
    string Kind,
    string Description);

public sealed record ApiModelMemberDoc(
    string Name,
    string Type,
    string Description,
    string? Value);

public sealed record ApiModelDoc(
    string Name,
    string Kind,
    string Description,
    IReadOnlyList<ApiModelMemberDoc> Members);

public sealed record ExampleDoc(
    string Title,
    string Description,
    string CSharp,
    string? Awaui,
    bool IsHero);

public sealed record SupportingComponentDoc(
    string Name,
    string FullName,
    string? Description,
    IReadOnlyList<ApiPropertyDoc> Properties,
    IReadOnlyList<ApiModelDoc> Models);

public sealed record AgentDocItem(
    string Slug,
    string Kind,
    string Title,
    string Description,
    string Section,
    string Category,
    string? ClassName,
    string? Namespace,
    string? InstallPackage,
    string? ImplementationPackage,
    string? Registrar,
    string Bundle,
    string GalleryUrl,
    string MarkdownUrl,
    bool IsGroup,
    bool IsArcPort,
    string? UpstreamArcSlug,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<string> WhenToUse,
    IReadOnlyList<string> WhenNotToUse,
    IReadOnlyList<string> Accessibility,
    IReadOnlyList<string> Motion,
    IReadOnlyList<string> Responsive,
    IReadOnlyList<string> Performance,
    IReadOnlyList<string> AiNotes,
    IReadOnlyList<string> Related,
    IReadOnlyList<string> ChildrenItems,
    string? ImplementationNotes,
    string? Guidance,
    IReadOnlyList<ApiPropertyDoc> Api,
    IReadOnlyList<SupportingComponentDoc> SupportingComponents,
    IReadOnlyList<ApiModelDoc> Models,
    IReadOnlyList<ExampleDoc> Examples,
    IReadOnlyList<string> SourceFiles);

public sealed record AgentCatalog(
    string Name,
    string Homepage,
    string GeneratedAt,
    string Version,
    string Description,
    string Install,
    string Llms,
    string LlmsSmall,
    string LlmsFull,
    IReadOnlyList<AgentDocItem> Items);

[JsonSerializable(typeof(AgentCatalog))]
[JsonSourceGenerationOptions(WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class AgentDocsJsonContext : JsonSerializerContext
{
}
