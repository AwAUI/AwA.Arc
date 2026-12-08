using System.Collections.Immutable;
using System.Text;
using AwAUI;
using AwAUI.Graphics.Text;
using AwAUI.UI;
using StreamMark.AwAUI.Plugins;
using StreamMark.AwAUI.Selection;
using StreamMark.Core.Model;

namespace StreamMark.AwAUI.Rendering;

/// <summary>
/// 表格块视图：支持表头底色、列对齐、单元格自动换行与宽表横向滚动、悬停操作栏（复制为 Markdown、全屏预览、插件表格操作）与逐单元格选区。
/// </summary>
public sealed class TableBlockView : BlockView
{
    internal const double ActionBarHeight = 26;

    private sealed class RowEntry
    {
        public readonly List<TextSegmentView> Cells = [];
        public bool IsHeader;
    }

    private readonly List<RowEntry> _rows = [];
    private ImmutableArray<TableAlignment> _columns = [];
    private bool _hovered;
    private bool _copied;
    private IDisposable? _copiedTimer;

    protected override void OnUpdate(RenderContext context, MarkdownBlock? previous, MarkdownBlock block, int topKey, ref int segment, bool contextChanged)
    {
        var table = (TableBlock)block;
        _columns = table.Columns;
        var structureChanged = contextChanged || previous is null || _rows.Count != table.Rows.Length;

        for (var r = 0; r < table.Rows.Length; r++)
        {
            if (r >= _rows.Count)
            {
                _rows.Add(new RowEntry());
                structureChanged = true;
            }
            var row = table.Rows[r];
            var entry = _rows[r];
            entry.IsHeader = row.IsHeader;
            var cols = Math.Max(row.Cells.Length, table.Columns.Length);
            while (entry.Cells.Count < cols)
            {
                entry.Cells.Add(new TextSegmentView());
                structureChanged = true;
            }
            while (entry.Cells.Count > cols)
            {
                entry.Cells.RemoveAt(entry.Cells.Count - 1);
                structureChanged = true;
            }
            for (var c = 0; c < cols; c++)
            {
                var content = c < row.Cells.Length ? row.Cells[c] : InlineContent.Empty;
                var align = c < table.Columns.Length ? table.Columns[c] switch
                {
                    TableAlignment.Center => global::AwAUI.Text.TextAlign.Center,
                    TableAlignment.Right => global::AwAUI.Text.TextAlign.Right,
                    _ => global::AwAUI.Text.TextAlign.Left,
                } : global::AwAUI.Text.TextAlign.Left;
                entry.Cells[c].SetTracked(context, KeyFor(context, topKey, ref segment), content, context.Style.FontSize,
                    row.IsHeader ? FontWeight.SemiBold : FontWeight.Normal, alignment: align);
            }
        }
        while (_rows.Count > table.Rows.Length)
        {
            _rows.RemoveAt(_rows.Count - 1);
            structureChanged = true;
        }
        if (structureChanged) InvalidateStructure();
    }

    public static string ToMarkdown(TableBlock table)
    {
        var sb = new StringBuilder();
        var cols = table.Columns.Length;
        for (var r = 0; r < table.Rows.Length; r++)
        {
            var row = table.Rows[r];
            cols = Math.Max(cols, row.Cells.Length);
            sb.Append('|');
            for (var c = 0; c < cols; c++)
            {
                var text = c < row.Cells.Length ? BlockText.PlainText(row.Cells[c]).Replace("|", "\\|").Replace("\n", " ") : "";
                sb.Append(' ').Append(text).Append(" |");
            }
            sb.Append('\n');
            if (r == 0)
            {
                sb.Append('|');
                for (var c = 0; c < cols; c++)
                {
                    var align = c < table.Columns.Length ? table.Columns[c] : TableAlignment.None;
                    sb.Append(align switch
                    {
                        TableAlignment.Center => " :---: |",
                        TableAlignment.Right => " ---: |",
                        TableAlignment.Left => " :--- |",
                        _ => " --- |",
                    });
                }
                sb.Append('\n');
            }
        }
        return sb.ToString().TrimEnd();
    }

    private async Task CopyMarkdownAsync()
    {
        if (Root?.Input.Clipboard is not { } clipboard || Block is not TableBlock table) return;
        await clipboard.SetTextAsync(ToMarkdown(table));
        _copied = true;
        InvalidateStructure();
        _copiedTimer?.Dispose();
        _copiedTimer = Root.Clock?.Schedule(TimeSpan.FromSeconds(1.5), () =>
        {
            _copied = false;
            _copiedTimer = null;
            InvalidateStructure();
        });
    }

    private void OpenFullscreen()
    {
        if (Context is null || Block is not TableBlock) return;
        var style = Context.Style;
        var bg = MarkdownStyle.ToCss(style.CodeBackgroundColor);
        var border = MarkdownStyle.ToCss(style.CodeBorderColor);
        var closeBtn = MarkdownActionButton.Build(MarkdownIcons.Close, "Close", style.SecondaryForegroundColor, style.HoverBackgroundColor, false, () => Context.SetOverlay?.Invoke(null));
        Context.SetOverlay?.Invoke(new Portal
        {
            ZOrder = 850,
            Children =
            [
                new Div
                {
                    TabIndex = 0,
                    Style = "position:fixed;inset:0;background:rgba(0,0,0,0.65);display:flex;align-items:center;justify-content:center;padding:32px;",
                    OnClick = _ => Context.SetOverlay?.Invoke(null),
                    OnKeyDown = e => { if (e.Key == "Escape") { e.PreventDefault(); Context.SetOverlay?.Invoke(null); } },
                    Children =
                    [
                        new Div
                        {
                            Style = $"max-width:92vw;max-height:86vh;overflow:auto;background:{bg};border:1px solid {border};border-radius:10px;padding:16px;display:flex;flex-direction:column;gap:12px;",
                            OnClick = e => e.StopPropagation(),
                            Children =
                            [
                                new Div { Style = "display:flex;justify-content:flex-end;", Children = [closeBtn] },
                                BuildGridNode(style),
                            ],
                        },
                    ],
                },
            ],
        });
    }

    protected override void OnDetachedFromTree()
    {
        base.OnDetachedFromTree();
        _copiedTimer?.Dispose();
        _copiedTimer = null;
    }

    public override Node BuildNode()
    {
        if (Context is null || Block is not TableBlock table) return new Div();
        var style = Context.Style;
        var actions = new NodeList(4);
        MarkdownActionButton.AddPluginActions(actions, Context, BlockActionTargets.Table, table, this);
        actions.Add(MarkdownActionButton.Build(MarkdownIcons.Expand, "Fullscreen", style.SecondaryForegroundColor, style.HoverBackgroundColor, false, OpenFullscreen));
        actions.Add(MarkdownActionButton.Build(_copied ? MarkdownIcons.Check : MarkdownIcons.Copy, _copied ? "Copied" : "Copy as Markdown", style.SecondaryForegroundColor, style.HoverBackgroundColor, false, () => _ = CopyMarkdownAsync()));

        return new Div
        {
            Style = "display:flex;flex-direction:column;width:100%;",
            OnPointerEnter = _ => { if (!_hovered) { _hovered = true; InvalidateStructure(); } },
            OnPointerLeave = _ => { if (_hovered) { _hovered = false; InvalidateStructure(); } },
            Children =
            [
                new Div
                {
                    Style = FormattableString.Invariant($"display:flex;justify-content:flex-end;align-items:center;gap:2px;height:{ActionBarHeight:F0}px;opacity:{(_hovered || _copied ? "1" : "0")};"),
                    Children = actions,
                },
                new Div
                {
                    Style = "display:block;width:100%;overflow-x:auto;",
                    Children = [BuildGridNode(style)],
                },
            ],
        };
    }

    private Node BuildGridNode(MarkdownStyle style)
    {
        var border = MarkdownStyle.ToCss(style.TableBorderColor);
        var headerBg = MarkdownStyle.ToCss(style.TableHeaderBackgroundColor);
        var rowNodes = new NodeList(_rows.Count);
        for (var r = 0; r < _rows.Count; r++)
        {
            var row = _rows[r];
            var cellNodes = new NodeList(row.Cells.Count);
            for (var c = 0; c < row.Cells.Count; c++)
            {
                var rightBorder = c < row.Cells.Count - 1 ? $"border-right:1px solid {border};" : "";
                cellNodes.Add(new Div
                {
                    Style = $"flex:1 1 0;min-width:64px;padding:6px 10px;{rightBorder}",
                    Children = [new TextSegmentViewHost { View = row.Cells[c] }],
                });
            }
            var bottomBorder = r < _rows.Count - 1 ? $"border-bottom:1px solid {border};" : "";
            var rowBg = row.IsHeader ? $"background:{headerBg};" : "";
            rowNodes.Add(new Div
            {
                Style = $"display:flex;flex-direction:row;align-items:stretch;width:100%;{rowBg}{bottomBorder}",
                Children = cellNodes,
            });
        }
        return new Div
        {
            Style = FormattableString.Invariant($"display:flex;flex-direction:column;width:100%;border:1px solid {border};border-radius:{style.CornerRadius:F0}px;overflow:hidden;"),
            Children = rowNodes,
        };
    }

    public override TextSegmentView? LastSegment() =>
        _rows.Count > 0 && _rows[^1].Cells.Count > 0 ? _rows[^1].Cells[^1] : null;

    public override IEnumerable<ISelectableSegment> Segments()
    {
        for (var r = 0; r < _rows.Count; r++)
        {
            for (var c = 0; c < _rows[r].Cells.Count; c++)
            {
                yield return _rows[r].Cells[c];
            }
        }
    }
}
