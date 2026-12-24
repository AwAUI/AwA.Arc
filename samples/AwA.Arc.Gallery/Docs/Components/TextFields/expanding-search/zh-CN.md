---
title: "展开式搜索 (ExpandingSearch)"
summary: "静止时为紧凑圆形图标按钮，点击后以物理弹簧展开为带建议项与分组高亮结果的搜索框。"
---

<Demo name="Console header search" />

## 何时使用

`ExpandingSearch` 适用于页眉、顶栏或工具栏空间紧张的场景。静止状态下它只占用一个 44 px 圆形图标按钮（`--arc-control-md`）；点击激活后，外壳通过 `ArcSpring.Morph` 平滑展开为搜索框并在下方弹出锚定结果面板，既不挤占周围导航与操作按钮，也不会产生逐帧 VDOM 重建。

- **SaaS 控制台页眉的项目与文档跳转**：将图标停靠在工作区切换器、通知铃铛和头像旁，用户敲击几个字符即可直达目标项目、仪表板或文档。
- **输入前展示最近访问项**：配置 `Suggestions` 与 `SuggestionsLabel`（默认 `"Recent"`），在字段展开且尚未输入时即刻呈现最近或置顶入口。
- **分析工具栏中的仪表板切换**：在不增加第二行工具栏的前提下，按标题、`Meta` 副标题和隐藏 `Keywords` 快速检索数十个报表与监控面板。
- **运维与客服工单定位**：通过可选 `Icon`、`Group` 分组标题与一行简短 `Meta` 元信息（如状态或负责人），快速区分名称相近的订单、工单或客户。

## 何时不用

- **对当前页面已有表格或列表进行原位筛选**：请使用[搜索框 (SearchField)](/arc/search-field)，它始终展示当前过滤词，避免筛选条件被收起后用户误以为列表完整。
- **需要完全自定义的下拉搜索面板（如标签页、过滤条件或复杂预览）**：请使用[搜索弹出框 (SearchBox)](/arc/search-box)，它支持任意 `PopupContent` 且输入时不抢占焦点。
- **执行全局快捷命令**：请使用[命令面板 (CommandPalette)](/arc/command-palette)；`ExpandingSearch` 专注于记录与页面跳转，而非命令调度。
- **在表单中选择并保存某个字段值**：请使用[组合框 (Combobox)](/arc/combobox) 或[选择器 (Select)](/arc/select)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ExpandingSearch Label="搜索项目与文档"
                 Placeholder="跳转到项目、文档或仪表板..."
                 Anchor="ExpandingSearchAnchor.End"
                 ExpandedWidth="360"
                 MaxResults="6"
                 SuggestionsLabel="最近访问"
                 Suggestions="@_recentItems"
                 Items="@_allItems"
                 OnSelect="item => NavigateTo(item.Id)" />
```

### C# 代码用法

```csharp
using AwA.Arc;

var items = new List<ExpandingSearchItem>
{
    new("atlas", "Atlas 设计改版", "项目 · 12 个待办任务", "项目", ArcIcons.Folder, ["roadmap", "design"]),
    new("q3", "第三季度报告", "文档 · 2 小时前更新", "文档", ArcIcons.FileText),
    new("latency", "边缘 P99 延迟", "仪表板 · 5 秒实时", "仪表板", ArcIcons.Activity),
};

new ExpandingSearch
{
    Label = "搜索项目与文档",
    Anchor = ExpandingSearchAnchor.End,
    ExpandedWidth = 340,
    MaxResults = 6,
    SuggestionsLabel = "最近访问",
    Suggestions = [items[0], items[1]],
    Items = items,
    OnSelect = item => OpenItem(item),
};
```

### 锚定在起始端

将 `Anchor` 设为 `ExpandingSearchAnchor.Start`，可将收起的圆形按钮固定在左侧边缘，使搜索框向右展开到工具栏可用空间中。请确保父级容器通道足够容纳 `ExpandedWidth`；控件自身会通过 `max-w-full` 限制宽度，不会溢出容器。

<Demo name="Anchored at start" />

### 受控查询与禁用状态

绑定 `Expanded` / `ExpandedChanged` 与 `Query` / `QueryChanged` 可由外部状态或快捷键控制展开与输入；在索引重建或权限加载期间，可设置 `Disabled="true"` 锁定搜索。

<Demo name="Controlled query & disabled state" />

## 结构与状态

### 结构组成

1. **折叠触发按钮**（`data-slot="arc-expanding-search-trigger"`）：44 px 圆形按钮（`--arc-control-md`），展示搜索图标，并将 `AriaLabel` 设为 `Label`。
2. **形变外壳**（`data-slot="arc-expanding-search-shell"` / `arc-expanding-search-field`）：宽度与圆角从 `rounded-pill` 平滑过渡到 `rounded-control`，内部依次包含搜索图标、`<input type="search">` 以及尾部按钮（有文本时为 `Clear search` 清空按钮，为空时为 `Close search` 收起按钮）。
3. **锚定结果面板**（`data-slot="arc-expanding-search-panel"`）：圆角 `20px`、带 `shadow-floating` 的浮层，按 `Anchor` 自动对齐 `Start` 或 `End`，内置跟随高亮行的 `ArcListHighlight` 滑块。
4. **分组标题与结果行**（`data-slot="arc-expanding-search-group"`、`arc-expanding-search-item`）：弱化大写分组标题，以及包含可选 `Icon`、匹配片段加粗高亮的 `Title` 和可选 `Meta` 副标题的结果项。
5. **空状态**（`data-slot="arc-expanding-search-empty"`）：当非空查询无匹配时显示 `No matches for "{query}"` 与 `EmptyHint` 引导文案。

### 排序与分组规则

每次输入变更时，`ExpandingSearch` 会对裁剪首尾空白后的查询词执行不区分大小写的四级匹配排序，同一层级内保持原列表顺序：

| 层级 | 匹配规则 | 搜索 `"report"` 示例 |
| --- | --- | --- |
| 0 | `Title` 开头前缀匹配 | `"Report automation"` |
| 1 | `Title` 中单词边界起始匹配（非字母数字字符之后） | `"Quarterly report"` |
| 2 | `Title` 内部子串匹配 | `"Subreport tools"` |
| 3 | `Meta` 或 `Keywords` 列表中的子串匹配 | `Title = "Revenue"`、`Meta = "Monthly report"` |

排序完成后按 `MaxResults`（默认 `6`）截断，再按各 `Group` 在前排匹配结果中首次出现的顺序聚簇展示。

### 交互状态

- **受控 / 非受控展开**：传入 `Expanded` + `ExpandedChanged` 由外部掌控状态，或使用 `DefaultExpanded` 交由组件内部管理。
- **受控 / 非受控查询**：传入 `Query` + `QueryChanged`，或使用 `DefaultQuery` 设置初始查询词。
- **禁用状态**（`Disabled`）：阻止触发器点击并收起已展开状态，同时降低控件透明度（`opacity-50`）。

### 文案规范与最佳实践

- 将 `Label` 命名为具体可搜索的对象（例如 `"搜索项目与文档"`），它会同时作为图标按钮和输入框的无障碍名称以及默认 `Placeholder`。
- 尽量提供 `Suggestions`（如最近访问记录），让用户点开搜索框即可立刻看到高频入口。
- 保持 `MaxResults` 精简（`5`–`8` 条）；对于大规模目录，请在传入 `Items` 前先按权限过滤，因为每次按键都会在内存中扫描列表。

### 组合与通用属性

`Class` 会合并到外层对齐通道容器（`arc-expanding-search`），`Rest` 会将未匹配属性透传至该通道根元素。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 展开与收起通过 `MotionValue` 与 `ArcSpring.Morph` 直接驱动外壳宽度插值，无需逐帧重建 VDOM。
- 结果面板通过 `animate-arc-menu-in` / `animate-arc-menu-out` 进出，当前高亮行使用 `ArcListHighlight` 平滑滑动切换。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧形变与滑块动画；**Reduced** 与 **Off** 立即跳转宽度并保持清晰的状态切换。

## 无障碍与键盘

- 收起时的触发按钮带有 `aria-label="{Label}"`，并在键盘聚焦时显示 `focus-visible` 焦点环。
- 展开后的输入框带有 `aria-label="{Label}"` 与 `type="search"`。
- 结果行使用 `role="option"` 与 `aria-selected="true"` / `"false"` 反映当前键盘或指针高亮项。
- 弹出层打开与关闭时阻止自动抢占焦点（禁用 `OnOpenAutoFocus` / `OnCloseAutoFocus`），确保输入过程不被打断。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 触发按钮上按 `Enter` / `Space` | 展开搜索框并将焦点移入输入框。 |
| `ArrowDown` | 将高亮移至下一条建议或结果（到末尾时循环至首项）。 |
| `ArrowUp` | 将高亮移至上一条建议或结果（到开头时循环至末项）。 |
| 输入框中按 `Enter` | 选中当前高亮项、收起搜索框、清空查询并触发 `OnSelect`。 |
| `Escape` | 清空查询并将搜索框折叠回圆形图标按钮。 |

## API 参考

`ExpandingSearch` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Anchor` | `ExpandingSearchAnchor` | `End` | 收起时图标按钮停靠的边缘（`Start` 或 `End`）。 |
| `DefaultExpanded` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `DefaultQuery` | `string` | `""` | 非受控模式下的初始查询文本。 |
| `Disabled` | `bool` | `false` | 禁用交互并自动收起已展开面板。 |
| `EmptyHint` | `string` | `"Try a shorter word or check the spelling."` | 空状态标题下方显示的引导提示文案。 |
| `Expanded` | `bool?` | `null` | 受控模式下的展开状态。 |
| `ExpandedWidth` | `double` | `340` | 展开后搜索框的目标宽度（逻辑像素，需大于 140）。 |
| `Label` | `string` | `"Search"` | 触发按钮与搜索框的无障碍名称，同时作为 `Placeholder` 的回退值。 |
| `MaxResults` | `int` | `6` | 排序后最多显示的结果数量（最小为 1）。 |
| `Placeholder` | `string?` | `null` | 展开后输入框内的占位提示文字；未设置时回退为 `Label`。 |
| `Query` | `string?` | `null` | 受控模式下的查询文本。 |
| `SuggestionsLabel` | `string` | `"Recent"` | 未输入查询词时显示在 `Suggestions` 上方的分组标题。 |
| `Items` | `IReadOnlyList<ExpandingSearchItem>` | `[]` | 参与匹配排序并按 `Group` 分组的可搜索条目集合。 |
| `Suggestions` | `IReadOnlyList<ExpandingSearchItem>?` | `null` | 展开且查询为空时展示的最近或推荐条目。 |
| `ExpandedChanged` | `Action<bool>?` | `null` | 展开状态变更时触发的回调。 |
| `OnSelect` | `Action<ExpandingSearchItem>?` | `null` | 通过点击或 `Enter` 选中建议或结果时触发的回调。 |
| `QueryChanged` | `Action<string>?` | `null` | 查询文本变更时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层通道容器上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至外层通道元素的未匹配属性字典。 |

## 配套类型

### `ExpandingSearchAnchor` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 将图标按钮固定在起始端（左侧），展开时向右延伸。 |
| `End` | `1` | 将图标按钮固定在末端（右侧），展开时向左延伸（默认）。 |

### `ExpandingSearchItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一标识符，用于行键与选中识别。 |
| `Title` | `string` | `—` | 结果行主标题，在匹配排序中权重最高。 |
| `Meta` | `string?` | `null` | 可选副标题（如类型、状态、负责人），显示在标题下方并参与匹配。 |
| `Group` | `string?` | `null` | 可选分组标题，用于聚簇同类结果。 |
| `Icon` | `SvgDocument?` | `null` | 可选 16 px SVG 图标，显示在结果行起始位置。 |
| `Keywords` | `IReadOnlyList<string>?` | `null` | 不显示在界面上的隐藏搜索关键词，在第三层级参与匹配。 |
| `Tag` | `object?` | `null` | 附加在条目上的自定义业务对象，供路由或业务处理使用。 |

## 相关组件

- [搜索框 (SearchField)](/arc/search-field)：常驻显示的搜索输入框，适合原位筛选表格或列表。
- [搜索弹出框 (SearchBox)](/arc/search-box)：带不抢占焦点的自定义弹出面板的搜索输入框。
- [命令面板 (CommandPalette)](/arc/command-palette)：面向键盘快捷键与全局命令执行的模态命令面板。
- [组合框 (Combobox)](/arc/combobox)：可搜索的下拉选择器，用于将选定值保存在表单中。

## 源码

- `src/AwA.Arc.Primitives/TextFields/ExpandingSearch.cs`
- NuGet 包：`AwAUI.Arc`
