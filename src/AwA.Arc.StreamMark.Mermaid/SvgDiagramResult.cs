using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;

namespace StreamMark.Mermaid;

/// <summary>
/// 原生矢量 Mermaid 图表结果：通过 Wave 0 扩展的 <see cref="SvgDocument"/>（支持 <c>&lt;marker&gt;</c> 箭头与
/// <see cref="TextEngineSvgTextRenderer"/> 文本渲染）直接绘制到 AwAUI <see cref="DrawingContext"/>，零 Skia 依赖。
/// </summary>
public sealed class SvgDiagramResult : DiagramResult
{
    private static readonly Lazy<SvgTextRenderer> s_textRenderer = new(() =>
        new TextEngineSvgTextRenderer(new DefaultTextEngine(SystemFonts.CreateCollection())));

    private readonly SvgDocument _document;
    private readonly Size _size;
    private readonly string? _warning;

    internal SvgDiagramResult(SvgDocument document, Size size, string svg, string? warning = null)
    {
        _document = document;
        _size = size;
        Svg = svg;
        _warning = warning;
    }

    /// <summary>渲染后经过主题展开的标准 SVG 源码。</summary>
    public string Svg { get; }

    public override Size Size => _size;
    public override string? Warning => _warning;

    public override void Draw(DrawingContext context, Rect destination)
    {
        if (destination.Width <= 0 || destination.Height <= 0) return;
        _document.Draw(context, destination, new SvgRenderOptions
        {
            TextRenderer = s_textRenderer.Value,
        });
    }
}
