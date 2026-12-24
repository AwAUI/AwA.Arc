---
title: "漏斗图"
summary: "多阶段转化漏斗图，展示分步留存率、总体转化率、弹簧分段拆分与真实流失粒子流。"
---

<Demo name="Signup funnel" />

## 何时使用

`FunnelChart` 用于呈现人群沿着有序步骤逐步缩减的过程，并突出流失最严重的环节。每个阶段都会标出数量、相对上一步的留存率、相对首步的总转化率以及流失人数，同时可选地让流动圆点按各步骤真实流失率离开色带。

- **注册与新手引导漏斗**：定位从访问落地页、创建账号、验证邮箱到完成首次操作之间流失最多的关键卡点。
- **结账与支付流程**：追踪从购物车、填写地址到完成支付的转化，并通过 `View`（`"total"`、`"split"` 或具体分组键）对比 `Search`、`Ads`、`Friends` 等渠道表现。
- **销售商机管道**：在一个统计周期内展示从线索、提案到成交的逐级推进数量。
- **课程完成度与客服闭环**：度量从报名到获证，或从发起咨询到完成评价的各步留存。

## 何时不用

- **步骤没有固定先后顺序或用户可从任意环节进入**：请使用 [柱状图（Bar chart）](/arc/bar-chart)。
- **单一时间点上的整体占比分布**：请使用 [环形图（Donut chart）](/arc/donut-chart) 或 [矩形树图（Treemap）](/arc/treemap)。
- **转化率随连续时间推移的变化趋势**：请使用 [折线图（Line chart）](/arc/line-chart)。
- **需要在大量分组与维度间精确查表对比**：请使用 [数据网格（Data grid）](/arc/data-grid)。
- **数值可能逐级递增的场景**（例如累计营收）：`FunnelChart` 会将每一步限制为不超过上一步，确保留存率处于 `0..100%`；此类场景请改用 [柱状图（Bar chart）](/arc/bar-chart)。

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

<FunnelChart Label="Quillpad signups this quarter"
             View="@_view"
             Orientation="FunnelOrientation.Auto"
             ShowControls="true"
             ShowLegend="true"
             Segments="@_segments"
             Stages="@_stages"
             OnActiveIndexChanged="@HandleActiveStageChanged"
             OnStageClick="@HandleStageClicked" />
```

### 命令式 C# 用法

```csharp
var chart = new FunnelChart
{
    Label = "Quillpad signups this quarter",
    View = "total",
    Segments =
    [
        new FunnelSegment("search", "Search"),
        new FunnelSegment("ads", "Ads"),
        new FunnelSegment("friends", "Friends"),
    ],
    Stages =
    [
        new FunnelStage("landing", "Opened the landing page", 5200, 3100, 1540),
        new FunnelStage("account", "Created an account", 3120, 1420, 1110),
        new FunnelStage("verified", "Verified their email", 1690, 640, 790),
        new FunnelStage("notebook", "Wrote a first note", 860, 260, 520),
        new FunnelStage("invite", "Invited a teammate", 410, 96, 332),
    ],
    ValueFormatter = v => v >= 1000 ? $"{v / 1000:0.#}k" : $"{v:0}",
    OnActiveIndexChanged = e => UpdateStageReadout(e),
};
```

## 示例

### 单一系列

未配置 `Segments` 时，漏斗仅渲染一条收窄色带，可搭配 `Unit` 单位后缀（如 `"chats"`）和自定义 `BandHeight`（如 `160 px`）呈现紧凑效果。

<Demo name="Single series" />

### 垂直方向

自上而下排布各阶段，将阶段标签、数量、留存率与流失读数对齐在每条色带行旁。`FunnelOrientation.Auto` 在宽度低于 `420 px` 时会自动切换为垂直布局。

<Demo name="Vertical orientation" />

## 结构与状态

### 结构

1. **可选内置控制栏（`ShowControls`）**：在图表上方渲染视图切换（`Total` / `Split` / 各细分键）与粒子流开关胶囊。
2. **收窄转化色带**：沿有序 `Stages` 平滑收窄；配置 `Segments` 后，`View = "split"` 会以 `SplitGap` 分离各分组色带，指定细分键则将该分组独立放大铺满带宽。
3. **流失粒子流（`IsFlowEnabled` / `Flow`）**：通过 `FunnelFlowSim` 维护最多 40 个池化 `FunnelDot` 粒子流经色带，并按每步真实流失比例离场。
4. **阶段标签、留存率与流失读数**：展示每个阶段的 `Label`、格式化数量、相对上一步的留存百分比，以及带向下箭头的流失增量。
5. **滑行高亮与提示框（`ShowTooltip`）**：悬停或键盘聚焦阶段时，圆角高亮柱（`HighlightRadius`）与浮动表格提示框平滑滑行，展示数量、步间留存率、相对首步留存率与流失数（拆分视图下还会列出各分组明细）。

### 数据规则、空状态与格式化

- 后续步骤数值不能大于上一步：超出值会自动截断为上一步数值（配置分组时按分组独立截断），负数或非有限数值计为 `0`。
- 当 `Stages` 为空或当前视图首步数量为 `0` 时，图表居中显示 `EmptyLabel`（`"No data"`）并跳过键盘 Tab 顺序。
- 设置 `ValueFormatter` 可统一覆盖所有数字显示格式；仅在使用默认格式化器时追加 `Unit` 后缀。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将阶段数控制在 3–6 个有序步骤，并为每个阶段提供稳定的 `Key` / `Id`，保证视图切换时平滑变形。
- 将 `Segments` 控制在 4 个以内，使拆分视图中的系列色相保持清晰易辨。
- 保持 `Orientation` 为 `FunnelOrientation.Auto`，让窄侧栏与移动端视口在低于 `420 px` 时自动切换为垂直排布。

## 动效

- **色带变形与展开**：切换 `View` 或更新 `Stages` 时，色带与 `SplitGap` 在闭式物理弹簧上同步形变，数字沿增减方向滚动切换；设置 `AnimateReveal = true` 可在挂载时从中心线向外张开（`0.9 s`）。
- **粒子流与滑行高亮**：`FunnelFlowSim` 粒子池、列高亮与浮动提示框由 `UIClock` 驱动并直接绘制在 `DrawingSurface` 上，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧形变、数字滚动与粒子流；**Reduced** 停用粒子流与位移动画；**Off** 立即落定。

## 无障碍与键盘

- **语义角色**：图表区域使用 `role="group"`，通过 `aria-label` 组合 `Label` 与当前步骤读数，并以 `aria-live="polite"` 礼貌播报 `Summary` 与 `Reading`。
- **非纯色提示**：流失量使用向下箭头与明确数值，留存使用百分比文字，不依赖颜色单独传递转化结论。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦漏斗图并读取首个阶段（图表为空时自动跳过）。 |
| `ArrowRight` / `ArrowDown` | 移至下一个漏斗阶段并更新 `Reading`。 |
| `ArrowLeft` / `ArrowUp` | 移至上一个漏斗阶段。 |
| `Home` / `End` | 跳转至第一个或最后一个漏斗阶段。 |
| `Enter` 或 `Space` | 为当前聚焦阶段触发 `OnStageClick`。 |
| `Escape` | 清除当前阶段高亮与提示框。 |

## API 参考

`FunnelChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | 受控激活步骤索引；为 `null` 时由悬停与键盘控制。 |
| `AnimateReveal` | `bool` | `false` | 首次挂载时是否从中心线向外展开色带（`0.9 s` 物理弹簧）。 |
| `BandHeight` | `float?` | `null` | 水平模式下首步色带的像素厚度（默认 `200`）。 |
| `DefaultView` | `string` | `"total"` | 非受控模式下初始视图（`"total"`、`"split"` 或细分键）。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选卡片副标题。 |
| `DotRadius` | `float` | `2.5` | 流失流动粒子的像素半径。 |
| `EmptyLabel` | `string` | `"No data"` | 无阶段或首步数量为零时居中的空状态文案。 |
| `Flow` | `bool` | `true` | `IsFlowEnabled` 的兼容别名。 |
| `HeaderGap` | `float` | `10` | 阶段标签与色带之间的像素间距。 |
| `Height` | `float` | `200` | 色带高度的兼容别名。 |
| `HighlightRadius` | `float` | `12` | 滑行柱状高亮的圆角像素半径。 |
| `IsFlowEnabled` | `bool?` | `null` | 是否让粒子按每步真实流失率穿过并离开色带（减弱动效下关闭）。 |
| `Label` | `string?` | `null` | 描述漏斗度量的无障碍图表名称。 |
| `Orientation` | `FunnelOrientation` | `Auto` | 方向模式：`Auto`（低于 `420 px` 转垂直）、`Horizontal` 或 `Vertical`。 |
| `ShowControls` | `bool` | `false` | 是否在图表上方渲染内置视图切换与粒子流开关胶囊。 |
| `ShowLegend` | `bool` | `false` | 配置 `Segments` 时是否在漏斗下方显示细分图例。 |
| `ShowTooltip` | `bool` | `true` | 悬停或聚焦阶段时是否显示浮动表格提示框。 |
| `SplitGap` | `float` | `6` | `"split"` 视图中相邻细分色带之间的像素间隙。 |
| `Title` | `string?` | `null` | 显示在漏斗上方的可选卡片标题。 |
| `Unit` | `string?` | `null` | 追加在格式化数量后的可选单位（如 `"chats"` 或 `"sessions"`）。 |
| `VerticalRowHeight` | `float` | `100` | 垂直模式下每个阶段行的像素高度。 |
| `View` | `string?` | `"total"` | `"total"`、`"split"`（分组拆分），或具体细分键以独立放大该分组。 |
| `Width` | `float` | `0` | 可选固定逻辑像素宽度（`0` 表示自适应铺满容器）。 |
| `Segments` | `IReadOnlyList<FunnelSegment>?` | `null` | 可选受众细分列表（如 Search、Ads、Friends），支持拆分或单独查看。 |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | 从头到尾有序排列的阶段列表，含 `Key`/`Id`、`Label`、`Value` 与可选分值。 |
| `OnActiveIndexChanged` | `Action<FunnelActiveIndexChangedEventArgs>?` | `null` | 聚焦或悬停阶段变更时触发。 |
| `OnStageClick` | `Action<FunnelStage>?` | `null` | 点击或按 `Enter` / `Space` 激活阶段时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 覆盖默认分组数字格式的可选自定义格式化委托。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CurrentActiveIndex` | `int?` | `null` | 只读的当前激活阶段索引（无则为 `null`）。 |
| `FlowSim` | `FunnelFlowSim` | `—` | 只读的驱动粒子流的池化粒子模拟器实例。 |
| `HighlightAt` | `double` | `0` | 只读的激活高亮插值位置。 |
| `HighlightOpacity` | `double` | `0` | 只读的激活柱高亮透明度（`0..1`）。 |
| `IsEmptyView` | `bool` | `true` | 只读标志，指示当前视图是否无阶段或首步为零。 |
| `IsFlowRunning` | `bool` | `false` | 只读标志，指示粒子流动画循环是否正在运行。 |
| `IsHighlightShown` | `bool` | `false` | 只读标志，指示阶段高亮当前是否可见。 |
| `IsMorphing` | `bool` | `false` | 只读标志，指示色带或拆分弹簧是否正在形变。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示浮动提示框当前是否打开。 |
| `IsVertical` | `bool` | `false` | 只读的解析方向标志（垂直布局激活时为 `true`）。 |
| `Model` | `FunnelModel` | `—` | 只读的解析漏斗几何与阶段/细分模型。 |
| `Reading` | `string?` | `null` | 只读的当前激活阶段无障碍读数字符串（无则为 `null`）。 |
| `ResolvedView` | `string` | `"total"` | 只读的生效视图字符串（`"total"`、`"split"` 或匹配的细分键）。 |
| `SplitAmount` | `double` | `0` | 只读的总计与拆分色带布局之间的归一化弹簧进度（`0..1`）。 |
| `Summary` | `string` | `""` | 只读的无障碍摘要，包含每一步的数量和两种留存率。 |
| `TooltipBox` | `Rect?` | `null` | 只读的浮动提示框包围盒（打开时有效）。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |

## 配套类型

### `FunnelActiveIndexChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int?` | `null` | 当前聚焦阶段的零基索引；清除时为 `null`。 |
| `Stage` | `FunnelStage?` | `null` | 当前聚焦的 `FunnelStage`；清除时为 `null`。 |
| `Count` | `double` | `0` | 该阶段在当前 `ResolvedView` 中的数量（清除时为 `0`）。 |
| `RetentionFromPrevious` | `double` | `0` | 从上一步进入该步骤的留存比例（`0..1`；首步为 `1`）。 |
| `RetentionFromFirst` | `double` | `0` | 从第一步进入该步骤的总留存比例（`0..1`）。 |

### `FunnelDot` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsAlive` | `bool` | `false` | 该池化粒子槽位在漏斗流中处于活跃状态时为 `true`。 |
| `Layer` | `int` | `0` | 粒子所属的细分图层零基索引。 |
| `ExitAt` | `int` | `0` | 粒子离开色带以表达流失的阶段索引。 |
| `Along` | `double` | `0` | 沿漏斗各阶段推进的连续进度（`0..StageCount`）。 |
| `Lane` | `double` | `0` | 粒子在其图层内的归一化横向通道位置（`0..1`）。 |
| `Speed` | `double` | `0` | 单颗粒子的归一化行进速度。 |
| `Leaving` | `double` | `-1` | 粒子开始离开色带后的已流逝秒数（仍在带内时为负数）。 |

### `FunnelFlowSim` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Dots` | `ReadOnlySpan<FunnelDot>` | `—` | 容量固定为 40 颗粒子的池化流失模拟器数组切片。 |
| `AliveCount` | `int` | `0` | 当前池中处于活跃状态的粒子数量。 |

### `FunnelModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | 模型中保存的有序阶段列表。 |
| `Segments` | `IReadOnlyList<FunnelSegment>` | `[]` | 模型中保存的受众细分列表。 |
| `StageCount` | `int` | `0` | 漏斗阶段总数。 |
| `LayerCount` | `int` | `1` | 渲染的色带层数（有细分时每组一层，无细分时为 `1`）。 |
| `SpringLength` | `int` | `0` | 色带形变弹簧数组追踪的标量槽位总数。 |

### `FunnelOrientation` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 宽度高于 `420 px` 时水平排布，低于 `420 px` 时自动转为垂直排布。 |
| `Horizontal` | `1` | 始终从左到右排布，阶段标签位于色带上方。 |
| `Vertical` | `2` | 始终从上到下排布，阶段标签对齐在各行右侧。 |

### `FunnelSegment` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 与 `View` 及 `FunnelStage.SegmentValues` 匹配的唯一细分标识。 |
| `Label` | `string` | `—` | 显示在图例、切换控件与拆分提示框中的名称。 |
| `Color` | `Color?` | `null` | 覆盖默认 `Series1..4` 调色板的可选显式颜色。 |

### `FunnelStage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于跨数据更新匹配弹簧的稳定阶段标识。 |
| `Label` | `string` | `—` | 显示在图表及提示框中的阶段名称。 |
| `Value` | `double` | `0` | 未使用 `Segments` 时的阶段总数量。 |
| `Color` | `Color?` | `null` | 该阶段的可选显式颜色覆盖。 |
| `SegmentValues` | `IReadOnlyDictionary<string, double>?` | `null` | 按 `FunnelSegment.Key` 索引的可选分渠道数值字典。 |
| `Values` | `IReadOnlyList<double>?` | `null` | 按 `Segments` 顺序排列的可选分渠道数值列表（支持 `params double[]` 构造）。 |
| `Key` | `string` | `—` | 与 `Id` 对应的规范查找键。 |

## 相关组件

- [柱状图（Bar chart）](/arc/bar-chart)：适用于没有固定先后顺序的分类对比。
- [环形图（Donut chart）](/arc/donut-chart)：展示单一时间点下的整体占比构成。
- [桑基图（Sankey flow）](/arc/sankey-flow)：展示跨阶段分支与合流的多路径流量。
- [折线图（Line chart）](/arc/line-chart)：追踪转化率或关键指标随时间推移的走势。
- [数据网格（Data grid）](/arc/data-grid)：以表格形式精确查看各阶段与各渠道明细数据。

## 源码

- `src/AwA.Arc.AdvancedCharts/FunnelChart.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
