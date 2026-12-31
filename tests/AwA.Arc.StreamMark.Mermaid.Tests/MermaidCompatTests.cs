using AwAUI;
using AwAUI.Svg;
using StreamMark.AwAUI.Extensions;
using StreamMark.Mermaid;

namespace AwA.Arc.StreamMark.Mermaid.Tests;

/// <summary>
/// Compatibility tests verifying that <c>AwA.Arc.StreamMark.Mermaid</c> type-forwards seamlessly to
/// <c>AwAUI.Markdown.Mermaid</c> on <c>net10.0</c>. Full 24-diagram engine tests now live in
/// <c>AwAUI.Markdown.Mermaid.UnitTests</c>.
/// </summary>
public sealed class MermaidCompatTests
{
    [Fact]
    public void MermaidTypes_ForwardToAwAUIMarkdownMermaid()
    {
        Assert.Equal("AwAUI.Markdown.Mermaid", typeof(MermaidPlugin).Assembly.GetName().Name);
        Assert.Equal("AwAUI.Markdown.Mermaid", typeof(MermaidRenderer).Assembly.GetName().Name);
        Assert.Equal("AwAUI.Markdown.Mermaid", typeof(MermaidDiagramRenderer).Assembly.GetName().Name);
    }

    [Fact]
    public async Task MermaidRenderer_AndPlugin_RenderValidSvgThroughCompatShim()
    {
        const string diagram = """
            flowchart LR
                A[AwAUI.Markdown] --> B[AwAUI.Markdown.Mermaid]
                B --> C[AwA.Arc.StreamMark.Mermaid]
            """;

        string svg = MermaidRenderer.RenderSvg(diagram, new MermaidRenderOptions
        {
            Theme = MermaidTheme.Native,
            IsDark = false,
            RoundedEdges = true,
        });

        var parsed = SvgDocument.Parse(svg);
        Assert.True(parsed.IntrinsicSize.Width > 0 && parsed.IntrinsicSize.Height > 0);

        var renderer = new MermaidDiagramRenderer();
        Assert.True(renderer.CanRender("mermaid"));
        using var result = await renderer.RenderAsync(
            "mermaid",
            diagram,
            new DiagramRenderContext(false, Color.Black, Color.White, Color.FromRgb(0x25, 0x63, 0xEB), "Inter", 14),
            default);
        Assert.NotNull(result);
        Assert.IsType<SvgDiagramResult>(result);
    }
}
