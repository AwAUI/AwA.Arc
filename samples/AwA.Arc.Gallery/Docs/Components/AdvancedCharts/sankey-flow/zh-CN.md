---
title: "桑基流向图"
summary: "三次贝塞尔渐变流向图，支持交互式上下游比例追踪、粒子流动画、自动列排布与自适应竖向堆叠。"
---

<Demo name="Trial journey" />

## 何时使用

`SankeyFlow` 用于展示守恒数量如何在多个有序阶段之间拆分、流转并重新汇合——例如获客渠道经新手引导流向最终订阅方案、财政收入经部门流向具体支出，或能源供给经储能流向终端消耗。悬停或聚焦任意节点或连线时，系统会以强调色按比例点亮其完整的上下游路径，同时淡退无关链路。

- **产品转化旅程**：追踪用户从各获客渠道（`Search ads`、`Community forum`、`Newsletter`）经引导里程碑到最终方案（`Starter`、`Pro`、`Team` 或 `Lapsed`）的真实分布。
- **财政与成本分摊**：完全省略 `Nodes`、只提供带权重的 `Links`，让所有端点自动成为以 ID 命名的节点，并经 Sugiyama 重心扫描与 8 轮按值松弛自动排序。
- **能源、供应链与物料平衡**：在 `SankeyNode` 上显式指定 `Column` 列索引，使跨列流量（如 `Rooftop solar → House`）顺滑跨越中间节点（如 `Home battery`）。
- **客服工单流转**：直观呈现不同来源渠道如何分流至各处理团队及结案结果。

## 何时不用

- **只有单线收窄、不存在分支与合流的漏斗**：请使用 [漏斗图（Funnel chart）](/arc/funnel-chart) 或 [柱状图（Bar chart）](/arc/bar-chart)。
- **同一封闭集合内的对等双向往来**：请使用 [弦图（Chord diagram）](/arc/chord-diagram)。
- **纯父子层级占比且无跨分支合流**：请使用 [旭日图（Sunburst）](/arc/sunburst-chart) 或 [矩形树图（Treemap）](/arc/treemap)。
- **连续时间维度的演变趋势**：请使用 [折线图（Line chart）](/arc/line-chart) 或 [流图（Streamgraph）](/arc/streamgraph)。
- **只表达流程拓扑而没有流量数值**：请使用 [工作流画布（Workflow canvas）](/arc/workflow-canvas)。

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

<SankeyFlow Label="Trial journey"
            Unit=" trials"
            TotalLabel="all trials"
            Columns="@_columns"
            Nodes="@_nodes"
            Links="@_links"
            IsParticlesEnabled="@_particlesEnabled"
            ShowParticleToggle="true"
            OnNodeClick="@HandleNodeClick" />
```

### 命令式 C# 用法

```csharp
var flow = new SankeyFlow
{
    Label = "Trial journey",
    Unit = " trials",
    TotalLabel = "all trials",
    Columns = ["Channel", "Onboarding", "Outcome"],
    Nodes =
    [
        new SankeyNode("search", "Search ads"),
        new SankeyNode("setup", "Finished setup"),
        new SankeyNode("pro", "Pro plan"),
        new SankeyNode("lapsed", "Lapsed"),
    ],
    Links =
    [
        new SankeyLink("search", "setup", 610),
        new SankeyLink("setup", "pro", 360),
        new SankeyLink("setup", "lapsed", 450),
    ],
    IsParticlesEnabled = true,
    OnNodeClick = node => InspectStage(node),
};
```

## 示例

### 城市预算（隐式节点与格式化器）

完全省略 `Nodes` 而仅传入带权重的 `Links`——每条边的端点都会自动生成同名节点，经重心扫描与松弛求解器自动排列，并配合自定义 `ValueFormatter` 格式化货币金额。

<Demo name="City budget (implicit nodes & formatter)" />

### 家庭能源（关闭粒子与显式列号）

在 `SankeyNode` 上显式固定 `Column` 索引让跨列流量顺滑越过中间阶段，同时通过 `IsParticlesEnabled = false` 与 `IsParticleToggleVisible = false` 关闭漂移粒子与开关控件。

<Demo name="Home energy (particles off & explicit columns)" />

### 空状态

未提供正流量数据时，`SankeyFlow` 会在画布中央安静展示 `EmptyLabel`（`"No flows yet"`），并自动隐藏粒子开关。

<Demo name="Empty state" />

## 结构与状态

### 结构

1. **阶段标题栏（`Columns`）**：水平模式下绘制在每一列上方，窄屏（`<420 px`）切换为竖向堆叠时绘制在每一行上方。
2. **节点柱条**：矩形节点（`NodeThickness = 12 px`、`NodeRadius = 3 px`）长度取流入与流出总量的较大值，整张图共享同一比例尺。
3. **三次贝塞尔流向条带**：从源阶段色相平滑渐变至目标阶段色相，带宽与 `Value` 成正比。同向重复边自动求和，自环与非正值自动忽略。
4. **漂移粒子流（`Particles` / `IsParticlesEnabled`）**：60 fps 粒子按条带流量比例沿路径漂移，并自动避让文字标签防遮挡区域，可通过 `ShowParticleToggle` / `IsParticleToggleVisible` 开关切换。
5. **交互式上下游比例追踪与提示框（`ShowTooltip`）**：悬停、轻触或键盘聚焦节点或条带时，以强调色按比例注满上下游关联路径并淡退其余路径，同时弹出表格提示框。

### 命令式检查与数据集变形

- 跨时期切换数据时保留稳定的 `SankeyNode.Id`，使替换 `Links` 后所有节点高度、位置与条带路径在同一根弹簧上平滑变形。
- 可读取 `Model`、`Placement`、`ActiveTrace`、`Traced`、`Summary`、`Reading`、`IsUpright`、`IsDrawingParticles` 与 `BuildCount` 用于诊断或测试。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 除明确的流失或净增节点外，尽量保持中间节点的流入与流出守恒，使各阶段占比汇总直观准确。
- 当微小流量条带细至 1–2 px 以下时，将其归并入 `"Other"` 节点。
- 将阶段列数控制在 2–5 列以内；宽度低于 `420 px` 时，`SankeyFlow` 会自动转为竖向堆叠布局（`IsUpright`）。

## 动效

- **逐列展开与数据集变形**：首次显现时节点与条带逐列展开；更新 `Links` 或 `Nodes` 时在共享弹簧上平滑变形。
- **比例强调注入与漂移粒子**：追踪路径时强调色沿上下游条带渐进注入；粒子由 `UIClock` 驱动并直接绘制在 `DrawingSurface` 上，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用展开、变形、注入追踪与粒子；**Reduced** 与 **Off** 立即落定终态并隐藏粒子及粒子开关。

## 无障碍与键盘

- **语义角色**：图表画布暴露 `role="img"`，通过 `aria-label` 组合 `Label`（或 `Title`）与当前追踪读数（`Reading` / `Summary`），同时对屏幕阅读器隐藏纯装饰性绘制层（`aria-hidden`）。
- **非纯色追踪**：追踪同时结合渐进强调色填充、其余路径淡退、焦点轮廓与提示框份额读数（`TotalLabel`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦图表并追踪首个节点（空图时跳过），随后移至可见的粒子开关。 |
| `ArrowUp` / `ArrowDown` | 在当前列中移动至上一个或下一个节点（竖向布局下为上一行/下一行）。 |
| `ArrowLeft` / `ArrowRight` | 移动至前一列或后一列中最近的节点（竖向布局下为同行左右节点）。 |
| `Home` / `End` | 跳转至首列或末列的第一个节点。 |
| `Enter` 或 `Space` | 为当前聚焦节点触发 `OnNodeClick`，或切换焦点中的粒子开关。 |
| `Escape` | 清除当前路径追踪高亮与提示框。 |

## API 参考

`SankeyFlow` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No flows yet"` | 没有正流量数据时居中展示的空状态提示文案。 |
| `FigureGap` | `double` | `10` | 标题与绘图区、绘图区与粒子开关之间的逻辑像素间距。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略外层卡片边框、背景与阴影以便无缝嵌入。 |
| `Height` | `float` | `340` | 绘图区逻辑像素高度（设置 `PlotHeight` 时优先后者）。 |
| `IsParticleToggleVisible` | `bool?` | `null` | `ShowParticleToggle` 的官方 Arc 别名（减弱/关闭动效下隐藏）。 |
| `IsParticlesEnabled` | `bool?` | `null` | `Particles` 的官方 Arc 别名（减弱/关闭动效下不绘制）。 |
| `Label` | `string?` | `null` | 面向辅助技术的无障碍图表名称（回退至 `Title` 或 `"Flow chart"`）。 |
| `NodeGap` | `double` | `14` | 同列相邻节点之间的垂直逻辑像素间距。 |
| `NodeRadius` | `double` | `3` | 节点柱条的圆角逻辑像素半径。 |
| `NodeThickness` | `double` | `12` | 节点柱条沿流向方向的逻辑像素厚度。 |
| `ParticleRadius` | `double` | `1.75` | 每颗漂移粒子的逻辑像素半径。 |
| `ParticleToggleLabel` | `string` | `"Particles"` | 粒子开关的可见与无障碍文本标签。 |
| `Particles` | `bool` | `true` | 是否沿流向条带绘制漂移粒子（设置 `IsParticlesEnabled` 时优先后者）。 |
| `PlotHeight` | `double?` | `null` | `Height` 的官方 Arc 别名（绘图区逻辑像素高度）。 |
| `ShowLegend` | `bool` | `false` | 是否在流向图下方显示紧凑节点图例条。 |
| `ShowParticleToggle` | `bool` | `true` | 是否显示控制漂移粒子的开关（设置 `IsParticleToggleVisible` 时优先后者）。 |
| `ShowTooltip` | `bool` | `true` | 追踪节点或条带时是否显示浮动表格提示框。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `TotalLabel` | `string` | `"the total"` | 提示框与无障碍占比读数中对整体的称谓（如 `"all trials"`）。 |
| `Unit` | `string?` | `null` | 追加在格式化数值后的单位后缀（如 `" trials"`、`" kWh"` 或 `"k"`）。 |
| `Columns` | `IReadOnlyList<string>?` | `null` | 各列上方的阶段标题（宽度低于 `420 px` 时位于各行上方）。 |
| `Links` | `IReadOnlyList<SankeyLink>?` | `[]` | 有向带权流量边；未知端点自动成为以其 ID 命名的隐式节点。 |
| `Nodes` | `IReadOnlyList<SankeyNode>?` | `[]` | 阶段节点列表，含稳定 `Id`、`Label`、可选显式 `Column` 与可选 `Color`。 |
| `OnNodeClick` | `Action<SankeyNode>?` | `null` | 点击节点或按 `Enter` / `Space` 激活节点时触发。 |
| `ParticlesChanged` | `Action<SankeyFlowParticlesChangedEventArgs>?` | `null` | 切换粒子流开关状态时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 覆盖默认千分位数字加 `Unit` 格式的自定义格式化委托。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `ActiveTrace` | `SankeyFlowTrace?` | `null` | 只读的当前激活上下游比例追踪结果。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CurrentParticlesEnabled` | `bool` | `true` | 只读的当前实际生效粒子流状态。 |
| `DimValue` | `double` | `0` | 只读的未追踪路径归一化淡退进度（`0..1`）。 |
| `IsDrawingParticles` | `bool` | `false` | 只读标志，指示当前是否正在绘制漂移粒子。 |
| `IsMorphing` | `bool` | `false` | 只读标志，指示节点或条带弹簧是否正在动画中。 |
| `IsMotionRunning` | `bool` | `false` | 只读标志，指示 `UIClock` 动画循环是否处于运行状态。 |
| `IsToggleShown` | `bool` | `false` | 只读标志，指示粒子开关当前是否可见。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示浮动提示框当前是否打开。 |
| `IsUpright` | `bool` | `false` | 只读标志，指示窄屏竖向堆叠布局（`<420 px`）是否生效。 |
| `KeyNode` | `int` | `-1` | 只读的当前键盘聚焦节点索引（无则为 `-1`）。 |
| `Model` | `SankeyFlowModel` | `—` | 只读的解析图模型，包含节点、边、列划分与入口总量。 |
| `ParticleClock` | `double` | `0` | 只读的驱动粒子沿路径漂移的模拟时钟。 |
| `ParticleKeepOutCount` | `int` | `0` | 只读的保护标签不被粒子遮挡的避让区域计数。 |
| `Placement` | `SankeyFlowPlacement?` | `null` | 只读的计算后节点与条带几何位姿布局。 |
| `PourValue` | `double` | `0` | 只读的追踪路径强调色渐进注入归一化进度（`0..1`）。 |
| `ProgressValue` | `double` | `1` | 只读的初始逐列展开归一化进度（`0..1`）。 |
| `Reading` | `string?` | `null` | 只读的当前追踪节点或条带的无障碍读数文本。 |
| `Summary` | `string` | `""` | 只读的包含总流量及每个节点数值与占比的无障碍摘要。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框文本行列表。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |
| `TooltipRect` | `Rect` | `default` | 只读的浮动提示框包围盒矩形。 |
| `Traced` | `SankeyTraceTarget?` | `null` | 只读的当前被追踪节点或连线目标。 |

## 配套类型

### `SankeyFlowModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<SankeyFlowModelNode>` | `[]` | 包含列分配与进出流量总计的解析节点模型集合。 |
| `Links` | `IReadOnlyList<SankeyFlowModelLink>` | `[]` | 合并平行边后的解析有向边集合。 |
| `ColumnCount` | `int` | `0` | 布局总列数。 |
| `Total` | `double` | `0` | 进入旅程的总流量（无非回边流入的源节点流出量之和）。 |
| `Columns` | `int[][]` | `[]` | 经 Sugiyama 重心扫描排序后的每列节点索引数组。 |
| `IsEmpty` | `bool` | `true` | 没有正流量连线时为 `true`。 |

### `SankeyFlowModelLink` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 在 `SankeyFlowModel.Links` 中的零基索引。 |
| `Source` | `int` | `0` | 源节点的零基索引。 |
| `Target` | `int` | `0` | 目标节点的零基索引。 |
| `Key` | `string` | `—` | 跨数据集匹配 `(SourceId, TargetId)` 的规范配对键。 |
| `Value` | `double` | `0` | 该条带上汇总后的正流量值。 |
| `IsBack` | `bool` | `false` | 该边反向跨列或构成环路时为 `true`。 |

### `SankeyFlowModelNode` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 在 `SankeyFlowModel.Nodes` 中的零基索引。 |
| `Id` | `string` | `—` | 稳定的节点唯一标识。 |
| `Label` | `string` | `—` | 显示在节点柱条旁的标签文本。 |
| `ExplicitColumn` | `int?` | `null` | 用户显式指定的列索引；为 `null` 时使用最长路径自动分列。 |
| `ExplicitColor` | `Color?` | `null` | 可选的节点显式颜色覆盖。 |
| `SourceNode` | `SankeyNode?` | `null` | 原始 `SankeyNode` 记录（由边隐式生成的节点为 `null`）。 |
| `Column` | `int` | `0` | 解析后的零基列索引。 |
| `In` | `double` | `0` | 流入该节点的总流量。 |
| `Out` | `double` | `0` | 流出该节点的总流量。 |
| `Seed` | `double` | `0` | 初始重心排序种子值。 |
| `InLinks` | `List<int>` | `[]` | 流入边索引列表。 |
| `OutLinks` | `List<int>` | `[]` | 流出边索引列表。 |
| `Value` | `double` | `0` | 节点有效流量规模（`max(In, Out)`）。 |

### `SankeyFlowParticlesChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `false` | 启用漂移粒子流时为 `true`，关闭时为 `false`。 |

### `SankeyFlowPlacement` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Nodes` | `SankeyNodePose[]` | `[]` | 所有节点的计算布局位姿数组。 |
| `Links` | `SankeyLinkPose[]` | `[]` | 所有条带的计算布局位姿数组。 |
| `Columns` | `int[][]` | `[]` | 每列的有序节点索引数组。 |
| `Scale` | `double` | `1` | 全图所有列共享的每单位像素比例因子。 |

### `SankeyFlowTrace` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Amount` | `double` | `0` | 当前被追踪节点或条带承载的总流量。 |
| `NodeFlow` | `double[]` | `[]` | 按比例流经每个节点的追踪流量数组。 |
| `NodeHop` | `int[]` | `[]` | 每个节点距离追踪起点的图跳数。 |
| `LinkFlow` | `double[]` | `[]` | 按比例流经每条条带的追踪流量数组。 |
| `LinkHop` | `int[]` | `[]` | 每条条带距离追踪起点的图跳数。 |
| `LinkUpstream` | `bool[]` | `[]` | 位于追踪目标上游的条带为 `true`，下游为 `false`。 |
| `MaxHop` | `int` | `0` | 此次追踪覆盖的最大图跳数。 |

### `SankeyLink` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SourceId` | `string` | `—` | 源节点标识。 |
| `TargetId` | `string` | `—` | 目标节点标识。 |
| `Value` | `double` | `0` | 从源节点流向目标节点的有向正流量值。 |

### `SankeyLinkPose` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reach` | `double` | `0` | 条带路径的归一化延伸进度因子。 |

### `SankeyNode` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `SankeyLink.SourceId` 及 `TargetId` 匹配的稳定节点标识。 |
| `Label` | `string` | `—` | 绘制在节点柱条旁的显示标签。 |
| `Column` | `int?` | `null` | 可选的显式零基列索引（`null` 表示自动按最长路径分配列）。 |
| `Color` | `Color?` | `null` | 覆盖默认阶段调色板色相的可选显式颜色。 |

### `SankeyNodePose` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CrossCenter` | `double` | `0` | 节点在垂直于流向轴上的中心逻辑像素坐标。 |

### `SankeyTraceTarget` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Node` | `int` | `-1` | 被追踪节点的索引（追踪连线或未追踪时为 `-1`）。 |
| `Link` | `int` | `-1` | 被追踪连线的索引（追踪节点或未追踪时为 `-1`）。 |
| `IsNode` | `bool` | `false` | 当前追踪目标为节点时为 `true`。 |
| `IsLink` | `bool` | `false` | 当前追踪目标为条带连线时为 `true`。 |

## 相关组件

- [弦图（Chord diagram）](/arc/chord-diagram)：环形展示封闭分组集合间的双向往来流量。
- [漏斗图（Funnel chart）](/arc/funnel-chart)：无跨阶段合流的单线逐级转化漏斗。
- [旭日图（Sunburst）](/arc/sunburst-chart)：多层级同心圆环整体与部分分解图。
- [矩形树图（Treemap）](/arc/treemap)：面积填充式嵌套层级占比图。
- [工作流画布（Workflow canvas）](/arc/workflow-canvas)：面向无流量数值的流程节点拓扑编辑器。

## 源码

- `src/AwA.Arc.AdvancedCharts/SankeyFlow.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
