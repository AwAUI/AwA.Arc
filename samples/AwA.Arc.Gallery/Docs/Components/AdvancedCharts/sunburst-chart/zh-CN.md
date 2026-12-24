---
title: "旭日图"
summary: "多层级同心圆环旭日图，支持弹簧下钻缩放、路径面包屑返回、祖先链聚光灯高亮与滚动总计。"
---

<Demo name="Annual cost breakdown" />

## 何时使用

`SunburstChart` 用于在同一个圆环上同时呈现总量在 2 到 4 个层级间的分配关系。每一圈同心圆环代表树的一个深度层级，每个扇区的圆心角代表它在中心节点中的占比。读者既能直观看到顶层分支与嵌套子项的构成，又能悬停点亮根到叶的祖先路径，并点击任意分支或图例平滑下钻缩放，配合面包屑随时返回上一层。

- **年度预算与成本拆解**：内环展示部门，第二环展示费用类别，外环展示具体明细或供应商（`Annual cost breakdown`）。
- **存储空间与配额树**：文件夹层层嵌套，中心里程表随着下钻动态滚动显示当前目录总用量（`Custom depth, inline nodes & empty state`）。
- **分类目录、库存或工单归因**：配合 `FocusedId` 与 `FocusedIdChanged` 联动外部导航按钮（`Controlled focus`），使面包屑、扇区、中心环与图例始终保持同步。
- **云资源费用透视**：按账号、服务与区域透视多级占比，同时在交互图例中保留精确数字。

## 何时不用

- **需要精确比较数值相近的条目**：人眼判断柱条长度比判断圆心角更精准；请使用 [柱状图（Bar chart）](/arc/bar-chart)。
- **只有单层结构**：无需下钻层级时，请使用 [环形图（Donut chart）](/arc/donut-chart)。
- **大量微小叶子节点都需要展示名称**：矩形比窄圆弧更易容纳标签；请使用 [矩形树图（Treemap）](/arc/treemap)。
- **连续时间维度的变化趋势**：请使用 [折线图（Line chart）](/arc/line-chart) 或 [流图（Streamgraph）](/arc/streamgraph)。
- **逐条浏览深层树结构**：请使用 [树形视图（Tree view）](/arc/tree-view) 或 [数据网格（Data grid）](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.AdvancedCharts`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.AdvancedCharts

<SunburstChart Label="Annual costs"
               Root="@_costRoot"
               FocusedId="@_focusedId"
               Depth="3"
               HoleRatio="0.30"
               ShowLegend="true"
               ShowTooltip="true"
               FocusedIdChanged="@HandleFocusChanged" />
```

### 命令式 C# 用法

```csharp
var chart = new SunburstChart
{
    Label = "Annual costs",
    Depth = 3,
    ValueFormatter = v => $"${v:#,0}K",
    Root = new SunburstNode("all", "All costs", children:
    [
        new SunburstNode("people", "People", children:
        [
            new SunburstNode("crew", "Crew", 2060),
            new SunburstNode("shore", "Shore staff", 430),
        ]),
        new SunburstNode("fleet", "Fleet", 2975),
    ]),
    FocusedIdChanged = e => UpdateBreadcrumbStatus(e.Id, e.ChangeSource),
};
```

## 示例

### 受控焦点

绑定 `FocusedId` 并监听 `FocusedIdChanged`，即可从外部按钮在分支间跳转，并与扇区、中心环、面包屑及图例点击（`SunburstFocusChangeSource`）保持双向同步。

<Demo name="Controlled focus" />

### 自定义深度、内联节点与空状态

设置 `Depth = 2` 可一次展示两层圆环（下钻时自动扩展填满圆环）；直接传入 `Items` 与 `Label` 即可省略显式 `Root`；设置 `IsLegendVisible = false` 将全宽留给圆环。当总值为零时，居中展示 `EmptyLabel`。

<Demo name="Custom depth, inline nodes & empty state" />

## 结构与状态

### 结构

1. **交互式面包屑（`role="navigation"`）**：展示从 `Root`（或 `RootLabel`）到当前中心节点的完整路径（当前层带有 `aria-current`）；点击任意上级面包屑即可平滑缩放返回。
2. **同心扇形圆环（`Depth`、`SegmentGap`、`SegmentCorner`）**：最多展示中心以下 `Depth` 层圆环，子级在 OKLab 色彩空间中沿所属顶层分支色相逐层浅化。
3. **中心缩回圆盘（`HoleRatio`）**：展示当前中心节点名称及滚动数字总计（`ValueFormatter`）；点击或轻触中心即可向上缩回一层。
4. **自适应切向/径向弧标签**：在宽度充足的扇区内部自动沿切向或径向排布标签；过窄扇区保留在提示框与图例中查看。
5. **同步子级图例（`ShowLegend` / `IsLegendVisible`）**：列出当前中心节点的所有直接子级及其格式化数值与占比，支持悬停聚光与点击下钻。
6. **浮动三行提示框（`ShowTooltip`）**：展示悬停或聚焦扇区的路径、格式化数值以及相对父节点的占比。

### 受控焦点与数据规则

- 将 `FocusedId` 设为 `null` 表示聚焦根节点；传入叶子节点 ID 时会聚焦其父节点（叶子没有可展开的子层）；未知 ID 会回退到根节点。
- 为每个 `SunburstNode` 分配唯一且稳定的 `Id`，使替换 `Root` 时保留节点在弹簧上平滑过渡到新角度。负数或非有限叶值计为 `0`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将可见 `Depth` 控制在 2–4 层，确保各环扇区有足够点击区域与标签空间。
- 配置带单位的 `ValueFormatter`（或 `FormatValue`），中心里程表会自动滚动其中的数字部分而保持前后单位静止。
- 当分支包含大量窄小叶节点（弧标签自动隐藏）时，保持 `ShowLegend = true`。

## 动效

- **角度与半径弹簧缩放**：所有扇形在共享弹簧数组上同步插值角度与内外半径（下钻约 `0.62 s`，首次展开约 `0.9 s`），中途连续点击仍保留当前角速度。
- **滚动里程表与祖先链聚光**：中心总计采用滚动数字动画，悬停时平滑淡退非祖先分支；所有动画由 `UIClock` 驱动并在 `DrawingSurface` 上直接绘制，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧展开、下钻缩放与数字滚动；**Reduced** 直接切换圆环位置并保留标签淡入；**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：圆环画布使用 `role="img"`，配合 `aria-label`、`aria-roledescription` 与实时 `Reading` 播报（如 `"People, Crew, $2,060K, 82.7% of People"`）；面包屑栏使用 `role="navigation"` 并在当前节点设置 `aria-current`。
- **非纯色提示**：弧标签、中心总计、面包屑与图例行共同表达层级与占比，不单纯依赖颜色区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 在面包屑链接、旭日图圆环（聚焦首个扇区）与图例行之间顺序移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 在同级兄弟扇区之间循环切换。 |
| `Home` / `End` | 跳转至当前环的第一个或最后一个兄弟扇区。 |
| `ArrowDown` | 向外环进入首个子节点（超出 `Depth` 时自动向下钻取）。 |
| `ArrowUp` | 返回父节点，或在最内环时向上缩回一层。 |
| `Enter` 或 `Space` | 钻取进入当前聚焦的分支扇区（并聚焦其首个子节点），或激活面包屑/图例项。 |
| `Escape` 或 `Backspace` | 向上缩回一层；已在根节点时清除当前扇区高亮。 |

## API 参考

`SunburstChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultFocusedId` | `string?` | `null` | 非受控模式下初始聚焦的中心节点 ID。 |
| `Depth` | `int` | `3` | 同时展示的最大同心圆环层数（至少为 `1`）。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题说明。 |
| `EmptyLabel` | `string` | `"No data yet"` | 总值为零时居中显示在空环内的提示文案。 |
| `FocusedId` | `string?` | `null` | 受控中心节点 ID（`null` 表示根节点；叶子回退至父节点；未知 ID 回退至根节点）。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略默认卡片边框、背景与阴影以便无缝嵌入。 |
| `HoleRatio` | `double` | `0.30` | 中心留空圆半径占外环半径的比例。 |
| `IsLegendVisible` | `bool?` | `null` | `ShowLegend` 的官方 Arc 别名。 |
| `Label` | `string?` | `null` | 图表无障碍名称，以及使用内联 `Items` 时的首个面包屑名称。 |
| `Root` | `SunburstNode?` | `null` | 层级树根节点；其 `Label` 作为首级面包屑名称（优先于 `Items`）。 |
| `RootLabel` | `string` | `"All teams"` | 未设置 `Root` 与 `Label` 时的默认根面包屑名称。 |
| `SegmentCorner` | `double` | `3.0` | 每个扇形圆环块的圆角像素半径。 |
| `SegmentGap` | `double` | `2.0` | 相邻扇区在径向与角度方向上的平行像素间隙。 |
| `ShowLegend` | `bool` | `true` | 是否显示当前中心节点子级的同步图例（设置 `IsLegendVisible` 时优先后者）。 |
| `ShowTooltip` | `bool` | `true` | 悬停或聚焦扇区时是否显示浮动三行提示框。 |
| `Size` | `float` | `340` | 圆环直径（逻辑像素，限制在 `[120, 640]`）。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `Unit` | `string?` | `null` | 保留用于向后兼容的可选单位后缀。 |
| `Items` | `IReadOnlyList<SunburstNode>` | `[]` | 当 `Root` 为 `null` 时自动包裹在以 `Label`/`RootLabel` 命名的虚拟根节点下的顶层节点集合。 |
| `FocusedIdChanged` | `Action<SunburstFocusedIdChangedEventArgs>?` | `null` | 中心节点每次变更时触发，携带 `Id`、`PreviousId`、`Node` 与 `ChangeSource`。 |
| `FormatValue` | `Func<double, string>?` | `null` | 中心、图例、提示框与无障碍读数使用的旧版数值格式化委托。 |
| `OnFocusedIdChanged` | `Action<string?, SunburstNode>?` | `null` | 焦点变化时的便捷回调，参数为 `(focusedIdOrNull, centerNode)`。 |
| `OnNodeClick` | `Action<SunburstNode>?` | `null` | 点击扇区或图例行时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | `FormatValue` 的官方 Arc 别名。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `ActiveNodeId` | `string?` | `null` | 只读的当前悬停或键盘聚焦扇区 ID。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CenterPoint` | `Point` | `default` | 只读的旭日图圆环中心逻辑像素坐标。 |
| `CurrentCenterNode` | `SunburstNode` | `—` | 只读的当前锚定在中心的 `SunburstNode`。 |
| `CurrentFocusedId` | `string?` | `null` | 只读的当前聚焦中心节点 ID（位于根节点时为 `null`）。 |
| `DimValue` | `double` | `0` | 只读的祖先链聚光高亮时的归一化淡退进度（`0..1`）。 |
| `IsAnimating` | `bool` | `false` | 只读标志，指示展开、缩放或提示框弹簧是否正在运行。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示浮动提示框当前是否打开。 |
| `LabelFadeValue` | `double` | `1` | 只读的缩放过渡期间弧标签归一化透明度。 |
| `Reading` | `string` | `""` | 只读的当前激活扇区或中心节点的无障碍读数文本。 |
| `RingRadius` | `double` | `0` | 只读的计算后外环逻辑像素半径。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框文本行列表。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |

## 配套类型

### `SunburstFocusChangeSource` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Code` | `0` | 通过代码或声明式绑定更新了 `FocusedId`。 |
| `Segment` | `1` | 点击、轻触或通过键盘导航进入了某个分支扇区。 |
| `Breadcrumb` | `2` | 点击或激活了面包屑层级项。 |
| `Legend` | `3` | 点击或激活了子级图例行。 |
| `Center` | `4` | 点击/轻触中心圆环，或按 `Escape`/`Backspace` 向上缩回。 |

### `SunburstFocusedIdChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 当前位于中心的节点标识（处于根节点时为根节点自身 ID）。 |
| `PreviousId` | `string` | `—` | 变更前位于中心的节点标识。 |
| `Node` | `SunburstNode` | `—` | 当前位于中心的 `SunburstNode` 实例。 |
| `ChangeSource` | `SunburstFocusChangeSource` | `Code` | 触发此次中心变更的交互来源。 |

### `SunburstNode` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于弹簧变形与 `FocusedId` 匹配的唯一节点标识。 |
| `Label` | `string` | `—` | 显示在弧标签、面包屑、图例与提示框中的名称。 |
| `Value` | `double` | `0` | 叶节点数值（分支节点总值自动由 `Children` 求和）。 |
| `Color` | `Color?` | `null` | 覆盖自动分支浅化配色的可选显式颜色。 |
| `Children` | `IReadOnlyList<SunburstNode>?` | `null` | 嵌套子节点集合；叶节点省略或传入 `null`。 |

## 相关组件

- [矩形树图（Treemap）](/arc/treemap)：当大量小叶子节点均需展示清晰标签时的空间填充式层级图。
- [环形图（Donut chart）](/arc/donut-chart)：单层级的圆形整体与部分占比图。
- [桑基图（Sankey flow）](/arc/sankey-flow)：展示跨阶段分支与合流的有向流向带。
- [树形视图（Tree view）](/arc/tree-view)：逐项展开与浏览深层树节点的列表控件。
- [数据网格（Data grid）](/arc/data-grid)：以表格形式查阅每个层级的精确数值。

## 源码

- `src/AwA.Arc.AdvancedCharts/SunburstChart.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
