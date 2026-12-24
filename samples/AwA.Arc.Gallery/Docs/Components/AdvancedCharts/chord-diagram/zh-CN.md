---
title: "弦图"
summary: "环形双向流量矩阵图，采用二次贝塞尔弦带、聚光灯隔离高亮、环内平滑提示框与跨时期弹簧变形。"
---

<Demo name="Product team handoffs" />

## 何时使用

`ChordDiagram` 用于描绘封闭分组集合之间的双向流动关系。每个分组占据外环中与其总流出量成比例的一段圆弧，每对相连分组之间共享一条二次贝塞尔弯曲弦带，弦带两端的宽度分别代表各自方向的流量。所有分组排在同一圆环上，不对称流向与双向回路一目了然。

- **跨团队工作交接与升级流转**：追踪产品、设计、研发、平台与支持团队在不同季度（如 `Q1 · Redesign` 到 `Q2 · Launch`）的工作交接，通过共享弹簧变形看清协作重心迁移。
- **微服务 RPC 与事件调用流量**：开启 `ChordRibbonColorMode.Gradient` 以源到目标平滑渐变展示双边调用量，快速定位紧耦合链路与主要调用方。
- **区域贸易、迁移或资金往来**：展示 4 至 12 个地区或币种之间双向均具分析价值的流动规模。
- **套餐或产品层级切换**：直观呈现统计周期内用户在不同方案之间的双向迁移。

## 何时不用

- **沿有序阶段单向推进的流程**，例如获客 → 引导 → 转化：请使用 [桑基图（Sankey flow）](/arc/sankey-flow)。
- **父子层级结构与整体占比**：请使用 [旭日图（Sunburst）](/arc/sunburst-chart) 或 [矩形树图（Treemap）](/arc/treemap)。
- **分组数量超过约 12–15 个**：圆弧过窄、弦带过于密集会降低可读性；请将长尾归并为“其他”，或使用 [数据网格（Data grid）](/arc/data-grid) 展示矩阵。
- **需要精确并排比较单个数值大小**：弧长不如柱高容易精确目测，请使用 [柱状图（Bar chart）](/arc/bar-chart)。
- **跨大量连续时间步长的变化趋势**：请使用 [折线图（Line chart）](/arc/line-chart) 或 [流图（Streamgraph）](/arc/streamgraph)。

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

<ChordDiagram Label="Product team handoffs"
              RingSize="340"
              Categories="@_categories"
              Groups="@_groups"
              Matrix="@_matrix"
              ActiveGroupId="@_selectedGroupId"
              RibbonColorMode="ChordRibbonColorMode.Dominant"
              ShowLegend="true"
              ActiveGroupChanged="@HandleActiveGroupChanged" />
```

### 命令式 C# 用法

```csharp
var diagram = new ChordDiagram
{
    Label = "Product team handoffs",
    RingSize = 340,
    PadAngle = 0.04,
    RibbonColorMode = ChordRibbonColorMode.Dominant,
    Categories =
    [
        new ChordCategory("product", "Product"),
        new ChordCategory("engineering", "Engineering"),
    ],
    Groups =
    [
        new ChordGroup("design", "Design", "product"),
        new ChordGroup("frontend", "Frontend", "engineering"),
        new ChordGroup("backend", "Backend", "engineering"),
    ],
    Matrix =
    [
        [0, 58, 10],
        [34, 0, 38],
        [6, 44, 0],
    ],
    ValueFormatter = v => $"{v:N0} handoffs",
    ActiveGroupChanged = e => UpdateSelection(e.GroupId, e.ChangeSource),
};
```

## 示例

### 微服务 RPC 流量（渐变弦带）

启用 `ChordRibbonColorMode.Gradient` 让每条双向弦带从源服务色相平滑渐变至目标服务色相，并搭配更大的 `PadAngle` 弧段间距突出集群分离感。

<Demo name="Microservice RPC traffic (gradient ribbons)" />

### 区域贸易与空状态

未提供 `Categories` 时，各分组会自动循环使用 `Series1..4` 色相。当 `Matrix` 全为零（或 `Groups` 为空）时，`ChordDiagram` 会绘制居中的柔和空环并显示 `EmptyLabel`，同时自动隐藏图例。

<Demo name="Regional trade & empty state" />

## 结构与状态

### 结构

1. **外环分组弧**：圆环外周的圆角弧段（由 `ArcThickness`、`ArcCornerRadius` 与 `PadAngle` 控制），弧度与该分组的总流出量成比例。
2. **双向弦带**：内缩于圆环内部（`RibbonInset`）的逆循环非交叉二次贝塞尔弦带，支持主导发送方纯色（`ChordRibbonColorMode.Dominant`）或源到目标线性渐变（`ChordRibbonColorMode.Gradient`）。
3. **切向弧标签**：绘制在外环外侧 `LabelGap` 像素处，仅当弧段宽度足以清晰容纳文字时显示；较窄弧段仍可在交互图例与提示框中查看。
4. **环内滑行提示框**：在圆环内部沿敏捷弹簧平滑移动，展示分组的流出/流入与占比，或弦带的双向数值及总流量。
5. **交互式图例（`IsLegendVisible` / `ShowLegend`）**：列出每个分组的流出总量（配置 `Categories` 时顶部附带最多四种分类色条），与悬停隔离和点击锁定同步联动。

### 隔离锁定、变形与命令式控制

- 悬停外弧、弦带或图例行会淡退无关弦带；点击则将隔离锁定到 `ActiveGroupId`（或调用 `SetActiveGroup(id, source)`）。再次点击已锁定分组或点击圆环内部空白区即可解除隔离。
- 跨时期切换数据时为每个 `ChordGroup` 保留稳定的 `Id`，使 `Matrix` 变更时所有匹配弧段与弦带在同一根保留速度的弹簧上平滑变形。
- 调用 `PlayReveal(animate)` 可重新播放两段式入场编排，并可读取 `Model`、`Summary`、`FlowTable`、`CurrentActiveGroupId`、`IsMotionRunning`、`IsMorphing`、`TooltipLines` 与 `BuildCount` 用于检查或自动化测试。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将 `Groups` 数量控制在 4–12 个之间；条目过多时应将长尾小分组聚合为 `"Other"`，保证弦带清晰可辨。
- 始终传入 N×N 方阵 `Matrix`，其中 `Matrix[i][j]` 表示从 `Groups[i]` 流向 `Groups[j]` 的数值（对角线自环会被自动忽略）。
- 配置带有清晰单位的 `ValueFormatter`（或 `FormatValue`，如 `"58 handoffs"` 或 `"48k/min"`），它将统一用于提示框、图例总计、`Summary` 与 `FlowTable`。
- 将 `ChordDiagram` 嵌入现有仪表板卡片或分析面板时，可设置 `Frameless = true` 去掉默认卡片边框与阴影。

## 动效

- **两段式显现**：外环分组弧先顺时针扫掠展开，`140 ms` 后弦带倾泻入环。
- **保留速度变形**：更新 `Matrix` 或 `Groups` 时，所有匹配的弧与弦带在单根弹簧上同步变形，快速切换时自然延续当前运动速度。
- **零每帧 DOM 重建**：所有几何绘制、淡退与提示框滑行均由 AwAUI 的 `UIClock` 驱动并在 `DrawingSurface` 原生渲染。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放展开扫掠、变形弹簧与提示框滑行；**Reduced** 与 **Off** 立即落定布局与隔离状态。

## 无障碍与键盘

- **语义角色**：圆环暴露 `role="img"`，以 `Label`（或 `Title`）作为 `aria-label`，并提供 `Summary` 与制表符分隔的 `FlowTable` 供屏幕阅读器查阅。
- **图例按钮**：每个图例行都是可聚焦切换按钮，暴露 `aria-pressed` 与格式化后的流出总量。
- **非纯色提示**：隔离同时结合透明度淡退、焦点弧框与提示框读数，绝不只靠色相区分高亮链路。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦圆环（高亮已锁定或首个活跃分组），随后依次经过各图例行。 |
| `ArrowLeft` / `ArrowRight` | 沿圆环顺时针或逆时针切换焦点分组并聚光隔离其弦带。 |
| `Home` / `End` | 跳转到圆环上的第一个或最后一个分组。 |
| `ArrowUp` / `ArrowDown` | 按总流量从大到小遍历当前聚焦分组相连的弦带。 |
| `Enter` 或 `Space` | 锁定或清除当前聚焦分组（或图例行）的隔离（`ActiveGroupId`）。 |
| `Escape` | 从弦带焦点退回到所属分组，或清除当前激活的隔离。 |

## API 参考

`ChordDiagram` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveGroupId` | `string?` | `null` | 受控隔离分组 ID；设为 `null` 清除隔离，未传时为非受控模式。 |
| `ArcCornerRadius` | `double` | `3` | 每个外环分组弧的圆角半径（逻辑像素）。 |
| `ArcThickness` | `double` | `14` | 每个外环分组弧的径向厚度（逻辑像素）。 |
| `DefaultActiveGroupId` | `string?` | `null` | 非受控模式下的初始隔离分组 ID。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题说明。 |
| `EmptyLabel` | `string` | `"No flows yet"` | 所有流量均为零时居中显示在空环内的提示文案。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略默认卡片边框、背景与阴影，便于无缝嵌入自定义布局。 |
| `IsLegendVisible` | `bool?` | `null` | `ShowLegend` 的官方 Arc 别名。 |
| `Label` | `string?` | `null` | 面向辅助技术的图表无障碍名称（回退至 `Title` 或 `"Chord diagram"`）。 |
| `LabelGap` | `double` | `8` | 外环边缘与切向弧标签之间的径向像素间距。 |
| `PadAngle` | `double` | `0.04` | 相邻外环分组弧之间的弧度间隙。 |
| `RibbonColorMode` | `ChordRibbonColorMode` | `Dominant` | `Dominant`（主导发送方颜色）或 `Gradient`（源到目标平滑线性渐变）。 |
| `RibbonInset` | `double` | `3` | 外环内缘与弦带端点之间的径向像素间距。 |
| `RingSize` | `double?` | `null` | `Size` 的官方 Arc 别名（圆环直径，逻辑像素）。 |
| `ShowLegend` | `bool` | `true` | 是否显示交互式分组图例；设置 `IsLegendVisible` 时优先使用后者。 |
| `Size` | `float` | `340` | 圆环直径（逻辑像素）；设置 `RingSize` 时优先使用后者。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `Categories` | `IReadOnlyList<ChordCategory>?` | `null` | 将相关分组映射至 `Series1..4` 共享色相并显示分类条的可选分类定义。 |
| `Groups` | `IReadOnlyList<ChordGroup>` | `[]` | 按顺时针排列在外环上的分组列表；稳定的 `Id` 支持跨数据集弹簧变形。 |
| `Matrix` | `IReadOnlyList<IReadOnlyList<double>>` | `[]` | N×N 方阵，`Matrix[i][j]` 表示从 `Groups[i]` 流向 `Groups[j]` 的流量（忽略对角线）。 |
| `ActiveGroupChanged` | `Action<ChordActiveGroupChangedEventArgs>?` | `null` | 隔离状态变化时触发，携带完整的 `ChordActiveGroupChangedEventArgs`。 |
| `FormatValue` | `Func<double, string>?` | `null` | 格式化提示框、图例行与无障碍读数中的流量及总计数值。 |
| `OnActiveGroupChanged` | `Action<string?, ChordGroup?>?` | `null` | 隔离状态变化时的兼容回调，参数为 `(groupId, group)`。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | `FormatValue` 的官方 Arc 别名。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CurrentActiveGroupId` | `string?` | `null` | 当前隔离分组 ID（无隔离时为 `null`）。 |
| `DimValue` | `double` | `0` | 只读的无关弦带淡退进度（`0..1`）。 |
| `EffectiveHighlightedGroup` | `int` | `-1` | 只读的当前高亮分组索引（悬停、焦点或锁定）。 |
| `EffectiveLockedGroupIndex` | `int` | `-1` | 只读的当前锁定隔离分组索引（未锁定时为 `-1`）。 |
| `FlowTable` | `string` | `""` | 供辅助技术逐格查阅的制表符分隔流量矩阵字符串。 |
| `HoveredGroup` | `int` | `-1` | 当前指针悬停的外环分组弧索引（无则为 `-1`）。 |
| `HoveredRibbon` | `int` | `-1` | 当前指针悬停的弦带索引（无则为 `-1`）。 |
| `IsMorphing` | `bool` | `false` | 只读标志，指示圆弧、弦带或显现弹簧是否正在动画中。 |
| `IsMotionRunning` | `bool` | `false` | 只读标志，指示 `UIClock` 动画循环是否处于激活状态。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示环内提示框当前是否可见。 |
| `KeyGroup` | `int` | `-1` | 当前键盘聚焦的分组索引。 |
| `KeyRibbon` | `int` | `-1` | 当前键盘聚焦的弦带索引。 |
| `Model` | `ChordLayoutModel` | `Empty` | 只读的分组与弦带几何布局计算模型。 |
| `RibbonRevealValue` | `double` | `1` | 只读的弦带入场显现归一化进度（`0..1`）。 |
| `RingRevealValue` | `double` | `1` | 只读的外环入场显现归一化进度（`0..1`）。 |
| `Summary` | `string` | `""` | 包含分组数、弦带数、总量与各分组进出总计的只读无障碍摘要。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框文本行列表。 |
| `TooltipRect` | `Rect` | `default` | 只读的环内提示框包围盒矩形。 |

## 配套类型

### `ChordActiveGroupChangeSource` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Code` | `0` | 通过代码或绑定修改了 `ActiveGroupId` 或调用了 `SetActiveGroup`。 |
| `Arc` | `1` | 点击或轻触了外环上的分组弧。 |
| `Ribbon` | `2` | 点击或轻触了某条弦带。 |
| `Legend` | `3` | 点击、轻触或键盘激活了图例行。 |
| `Keyboard` | `4` | 通过键盘导航锁定或清除了隔离状态。 |

### `ChordActiveGroupChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `GroupId` | `string?` | `null` | 当前隔离的分组 ID；清除隔离时为 `null`。 |
| `PreviousGroupId` | `string?` | `null` | 此前隔离的分组 ID；无则为 `null`。 |
| `Group` | `ChordGroup?` | `null` | 被隔离的 `ChordGroup` 实例；清除或未匹配时为 `null`。 |
| `ChangeSource` | `ChordActiveGroupChangeSource` | `Code` | 触发此次隔离变更的交互来源。 |

### `ChordCategory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `ChordGroup.Category` 引用的稳定分类标识。 |
| `Label` | `string` | `—` | 图例分类条上展示的标签文本。 |
| `Color` | `Color?` | `null` | 覆盖默认 `Series1..4` 色相的可选显式颜色。 |

### `ChordGroup` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定分组标识，用于跨矩阵更新保留圆弧变形动画。 |
| `Label` | `string` | `—` | 沿外环切向与图例展示的分组名称。 |
| `Category` | `string?` | `null` | 可选的 `ChordCategory.Id`，使相关分组共享同一色相。 |
| `Color` | `Color?` | `null` | 可选的显式颜色覆盖，作用于该分组圆弧与主导弦带。 |

### `ChordLayoutModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Groups` | `IReadOnlyList<ChordModelGroup>` | `[]` | 计算后的外环弧段几何与进出流量总计列表。 |
| `Categories` | `IReadOnlyList<ChordCategory>` | `[]` | 模型中解析出的实际分类集合。 |
| `Ribbons` | `IReadOnlyList<ChordModelRibbon>` | `[]` | 按非交叉顺序排列的双向弦带模型列表。 |
| `Total` | `double` | `0` | 矩阵中所有非对角线有向流量的总和。 |
| `HasCategories` | `bool` | `false` | 至少有一个分组关联了已定义分类时为 `true`。 |
| `IsEmpty` | `bool` | `true` | 没有分组或矩阵流量全为零时为 `true`。 |

### `ChordModelGroup` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 沿外环顺时针排列的零基索引。 |
| `Id` | `string` | `—` | 对应 `ChordGroup.Id` 的分组标识。 |
| `Label` | `string` | `—` | 对应 `ChordGroup.Label` 的显示名称。 |
| `Source` | `ChordGroup` | `—` | 原始 `ChordGroup` 记录。 |
| `CategoryId` | `string?` | `null` | 解析后的分类标识（未分类时为 `null`）。 |
| `CategoryIndex` | `int` | `-1` | 解析后的分类索引（未分类时为 `-1`）。 |
| `Sent` | `double` | `0` | 总流出量（排除对角线的矩阵行和）。 |
| `Received` | `double` | `0` | 总流入量（排除对角线的矩阵列和）。 |
| `SentShare` | `double` | `0` | 流出量占总流量的比例（`0..1`）。 |
| `ReceivedShare` | `double` | `0` | 流入量占总流量的比例（`0..1`）。 |
| `StartAngle` | `double` | `0` | 从 12 点钟方向顺时针计算的起始弧度。 |
| `EndAngle` | `double` | `0` | 从 12 点钟方向顺时针计算的结束弧度。 |
| `MidAngle` | `double` | `0` | 外环弧段的中点弧度。 |
| `SweepAngle` | `double` | `0` | 弧段跨越角度（`EndAngle - StartAngle`）。 |
| `RibbonIndices` | `int[]` | `[]` | 所连弦带索引，按总流量从大到小排列。 |

### `ChordModelRibbon` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 在 `ChordLayoutModel.Ribbons` 中的零基索引。 |
| `Key` | `string` | `—` | 与顺序无关的规范配对键，用于跨数据集匹配变形。 |
| `GroupA` | `int` | `0` | 第一个端点分组的索引。 |
| `GroupB` | `int` | `0` | 第二个端点分组的索引。 |
| `GroupAId` | `string` | `—` | `GroupA` 的分组标识。 |
| `GroupBId` | `string` | `—` | `GroupB` 的分组标识。 |
| `ValueAB` | `double` | `0` | 从 `GroupA` 流向 `GroupB` 的有向流量。 |
| `ValueBA` | `double` | `0` | 从 `GroupB` 流向 `GroupA` 的有向流量。 |
| `Total` | `double` | `0` | 双向合计流量（`ValueAB + ValueBA`）。 |
| `DominantGroup` | `int` | `0` | 弦带上流出量占主导的一端分组索引。 |
| `SourceStartAngle` | `double` | `0` | 在 `GroupA` 上的子弧段起始弧度（12 点钟顺时针）。 |
| `SourceEndAngle` | `double` | `0` | 在 `GroupA` 上的子弧段结束弧度（12 点钟顺时针）。 |
| `TargetStartAngle` | `double` | `0` | 在 `GroupB` 上的子弧段起始弧度（12 点钟顺时针）。 |
| `TargetEndAngle` | `double` | `0` | 在 `GroupB` 上的子弧段结束弧度（12 点钟顺时针）。 |

### `ChordRibbonColorMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Dominant` | `0` | 官方默认模式：每条弦带采用主导发送方的颜色。 |
| `Gradient` | `1` | 从源分组到目标分组平滑过渡的线性渐变弦带。 |

## 相关组件

- [桑基图（Sankey flow）](/arc/sankey-flow)：展示从起点经过多阶段流向终点的单向流向带。
- [旭日图（Sunburst）](/arc/sunburst-chart)：支持下钻聚焦的多层同心圆环层级占比图。
- [雷达图（Radar chart）](/arc/radar-chart)：跨多数值维度对比多个系列的多边形蛛网图。
- [数据网格（Data grid）](/arc/data-grid)：用于精确排序、筛选与查阅多对多流量矩阵的电子表格。

## 源码

- `src/AwA.Arc.AdvancedCharts/ChordDiagram.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
