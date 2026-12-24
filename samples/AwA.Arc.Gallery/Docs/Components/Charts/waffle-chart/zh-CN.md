---
title: "华夫图"
summary: "基于最大余数法分配单位方格的比例华夫图，支持无色差形状双通道与交互式图例隔离。"
---

<Demo name="Electricity generation mix" />

## 何时使用

`WaffleChart`（华夫图）将整体渲染为一组离散、可逐格计数的单位网格，让读者一眼看清每个类别占据了多少个单元。默认 `10×10` 网格中每个方格代表 `1%`，底层采用汉密尔顿（Hamilton）最大余数法分配整数格数，确保各类别方格总和严格等于网格总格数，并配有可悬停、可点击固定与键盘导航的交互式图例。

- **账单摘要中的发票状态**：在账户概览卡片中展示本月已付款、待处理、逾期和失败发票的构成占比，读者通过数方格块比比较细窄饼图扇区更直观。
- **运营仪表板中的工单队列构成**：按优先级或渠道展示未处理工单分布，即使只有 `4%` 的紧急工单，也能呈现为清晰可见的色块，而不会被压缩成细缝。
- **跨周期的能源或预算构成对比**：对比不同年份的发电来源或部门预算分配。保持相同 `Key` 的方格会在数据集切换时尽量留在原位，只有变更份额的方格会错落飞往新区块。
- **管理控制台中的席位与配额占用**：将网格设为 `5×20` 或 `10×50`，使每个方格直接代表一个席位、许可证或配额单位，比纯百分比更贴合资源计数场景。
- **产品调研中的问卷结果分布**：展示“是 / 否 / 不确定”等少数选项的占比拆分，并配合 `Decimals="1"` 在图例与提示框中显示一位小数，无需额外坐标轴。

## 何时不用

- **随时间推移而变化的占比趋势**：趋势折线请使用 [Line chart](/arc/line-chart)，多组占比随时间同步演变请使用 [Streamgraph](/arc/streamgraph)；华夫图只适合呈现单一时刻的快照。
- **类别较多且需要精确对比大小**：请使用 [Bar chart](/arc/bar-chart)。超过 6 个类别后，小分组的方格数过少且调色板与形状通道会开始重复。
- **带下钻需求的嵌套层级结构**：当整体内部还包含多层子分类时，请使用 [Treemap](/arc/treemap)。
- **需在圆环中心突出总量的单一占比视图**：在较窄空间内需要中心汇总数字时，请使用 [Donut chart](/arc/donut-chart)。
- **单一任务进度或单项配额相对上限的消耗**：任务完成度请使用 [Progress](/arc/progress)，套餐配额监控请使用 [Usage meter](/arc/usage-meter)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与图表控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<WaffleChart Label="Electricity generation, 2023"
             Title="发电量构成"
             Description="每个单位方格代表 1%（汉密尔顿最大余数法分配）"
             Unit="TWh"
             Categories="@_mix"
             AccentKey="coal"
             OnActiveChanged="@HandleActiveChanged" />
```

### C# 命令式用法

```csharp
var chart = new WaffleChart
{
    Label = "Browser share",
    Title = "浏览器占比",
    AccentKey = WaffleChart.NoAccent,
    Decimals = 1,
    Categories =
    [
        new("chrome", "Chrome", 65.4),
        new("safari", "Safari", 18.6),
        new("other", "其他", 16.0),
    ],
    OnActiveChanged = (key, category) =>
    {
        Console.WriteLine($"已固定：{category?.Label ?? "无"}");
    },
};
```

`WaffleChart` 通过 AwAUI 的两个保留式 `DrawingSurface`（`arc-waffle-grid` 网格画布与 `arc-waffle-legend` 图例画布）直接绘制几何图形与排版文字，并在图例行上叠加透明语义 `<button>` 覆盖层，在动画与交互期间实现零 DOM 重建，同时保持完整的键盘与读屏可访问性。

### 结构组成

1. **可选卡片标题区**（`Title`、`Description`）：设置后会在图表上方渲染主标题与弱化副标题。外层容器默认带有 Arc 面板边框、背景与阴影；若需嵌入已有卡片，可设置 `Frameless="true"` 去掉外框。
2. **单位网格**（`Rows` × `Columns`）：由逻辑像素尺寸 `CellSize`（默认 `20` px）与间距 `CellGap`（默认 `3` px）构成的离散单元网格，默认 `10×10` 共 100 个方格。
3. **无色差形状通道**（`ShowShapeChannel`）：默认开启（`true`）。强调类别固定使用 `Square`（22% 圆角），其余非强调类别依次循环使用 `Square`、`Round`（圆形）与 `Framed`（带 `0.75` px 表面色内框的圆角方格），确保在灰度或色觉障碍场景下仍可清晰区分相邻类别。
4. **交互式图例**（`ShowLegend` / `IsLegendVisible`）：每行展示 `10` px 形状匹配的色块、类别名称（超长时自动省略，完整名称保留在提示框与无障碍标签中）以及等宽滚动百分比。每行高度不少于 `36` px，行距 `2` px，容器较窄时自动换行至网格下方。
5. **光标高亮环**：指针悬停或键盘聚焦单元格时，在单元格外围绘制 `2` px 表面色间隙与 `1.5` px 前景色（55% 不透明度）描边环。
6. **弹簧跟随悬浮提示框**：第一行显示色块、类别名与占比，第二行显示格式化后的原始数值与 `Unit`，优先锚定在单元格上方并在顶部空间不足时自动翻转到下方。
7. **空状态占位**（`EmptyLabel`）：无有效正值数据时，在 `160` px 高的网格区域居中显示弱化文本，同时隐藏图例。

### 网格尺寸与分配方式

网格共包含 `Rows * Columns` 个单位方格。`WaffleAllocator.Allocate` 使用汉密尔顿最大余数法按正有限值比例分配整数格数（余数相同时按原始类别顺序优先），确保分配之和严格等于网格总格数。

| 使用场景 | 网格（`Rows` × `Columns`） | 原因 |
| --- | --- | --- |
| 常规整体占比 | `10` × `10`（默认） | 共 100 格，每格恰好代表 `1%`，最便于直接计数。 |
| 紧凑仪表板卡片 | `5` × `10` | 共 50 格（每格 `2%`），大幅压缩纵向占位。 |
| 席位或配额占用 | `5` × `20` 或 `10` × `50` | 每格直接对应 1 个席位或 1 个配额单位。 |
| 接近的调研选项拆分 | `10` × `10` 配合 `Decimals="1"` | 保留 `1%` 网格视觉的同时，在图例和提示框展示一位小数。 |

请传入原始非负有限数值（数量、电量、金额），而非预先四舍五入的百分比；图表会自动基于正有限值总和计算占比，负值与非有限值按 `0` 处理。

### 强调色聚焦与中性形状通道

默认情况下（`AccentKey = null`），第一个类别使用 `Series1`（`Square`）。将 `AccentKey` 指定为特定键（如 `"wind"` 或 `"overdue"`）可突出显示该重点类别；其余前三个非强调类别依次取 `Series2`–`Series4`，第 4 个及之后的非强调类别使用前景色混合表面色的 OKLab 中性色阶（`40%`、`20%`、`30%`、`14%`）。若传入 `WaffleChart.NoAccent`（`""`），则关闭 `Series1` 强调，让对等类别直接从 `Series2`–`Series4` 起排并循环使用 `Square` / `Round` / `Framed` 形状通道。任何设置了显式 `Color` 的 `WaffleCategory` 都会保留其自定义颜色。

<Demo name="Accent spotlight vs. neutral shape channel" />

### 紧凑型 5×10 条形网格

通过组合 `Columns`、`Rows`、`CellSize`、`CellGap` 与 `FillOrientation`，可将图表配置为紧凑的 50 格条形卡片。`FillOrientation` 默认为 `WaffleFillOrientation.ColumnBottomUp`（从左下角起按列向上填充），也可切换为 `RowBottomUp`、`RowTopDown` 或 `ColumnTopDown`。

<Demo name="Compact 5×10 strip grid" />

### 数据集切换与类别固定

切换数据时请替换 `Categories` 集合并保持各类别的 `Key` 稳定不变。保留在数据集中的类别会尽可能在原位保留其已有单元格，仅由变化的部分迁往新位置。

点击网格单元或图例行可固定或释放 `ActiveKey`（支持通过 `ActiveKey` 与 `OnActiveChanged` 受控同步），此时非聚焦类别在网格中淡化为 `0.26` 不透明度，图例对应行不透明度降低 `0.50`。代码侧也可直接调用 `Select(string? key)`、`SetPreview(string? key)` 与 `PlayReveal()` 控制状态或重播入场动画。

### 空状态

当 `Categories` 为空或所有数值均非正有限值时，`WaffleChart` 会在 `160` px 高的网格区域中央渲染 `EmptyLabel`，隐藏图例，移除网格的 `TabIndex`，并在根节点设置 `data-empty="true"`。

<Demo name="Empty state" />

### 文案与实践建议

- **控制类别数量在 2–6 个**：超过 8 个类别后颜色会开始循环，小份额也难以通过数格分辨；请将零散小项归并为 `"其他"`。
- **跨数据集保持 `Key` 稳定**：使用 `"coal"` 而非 `"Coal (2023)"` 作为键，才能让未变动的单元保持不动，清楚体现份额增减流向。
- **提供清晰的 `Label`**：为辅助技术提供简洁、语意完整的 `Label`（或 `Title`），说明图表统计的整体范围。
- **按区域习惯格式化数值**：默认数值与百分比采用 `en-US` 千分位与小数格式；需要本地化货币或特殊单位格式时，请提供 `ValueFormatter`（接收数值与 `WaffleCategory`）或 `FormatValue`。

### 组合与通用属性

所有 AwA.Arc 控件均支持 AwAUI 通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`；事件统一采用标准 C# 委托回调（`Action<string?, WaffleCategory?>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`WaffleChart` 通过 AwAUI 的 `UIClock`（约 `60 fps` 帧间隔、最大帧步长限制 `0.05 s`）以零堆分配、零 DOM 重建的方式驱动全部动画轨道，并遵循 `ArcThemeManager.MotionLevel`：

| 变化场景 | `Full`（完整动效） | `Reduced`（减弱动效） | `Off`（关闭动效） |
| --- | --- | --- | --- |
| 首次挂载入场（`AnimateOnMount`） | 在 `320 ms` 错落窗口内从 `0.4` 比例按 `Snappy` 弹簧放大并伴随 `Standard` 淡入。 | 统一平滑淡入，不产生空间缩放弹跳。 | 立即静止渲染。 |
| 数据集替换 | 保留类别的方格留在原位；迁移方格按 `Morph` 弹簧飞行，并在 `0.62 s` 内于 `42%` 处下探至 `0.62` 缩放比例。 | 方格原地平滑交叉淡变颜色与透明度。 | 立即切换至新分布。 |
| 图例百分比计数 | 使用临界阻尼 `ArcMotionPresets.Smooth` 弹簧平滑滚动计数。 | 直接更新百分比文本。 | 立即更新。 |
| 悬停、聚焦与固定高亮 | 非聚焦网格单元按 `Standard` 时长淡化至 `0.26` 不透明度；图例行按 `Fast` 切换背景；聚焦格轻微放大。 | 仅保留平滑不透明度过渡，取消缩放弹跳。 | 立即切换视觉状态。 |
| 悬浮提示框 | 位置以 `SpringSpec(520, 44)` 弹簧平滑跟随，显隐伴随 `0.96 → 1.0` 缩放过渡。 | 在目标位置淡入淡出，取消位移弹簧跟随。 | 立即出现或隐藏。 |

## 无障碍与键盘

- **语义角色与标签**：网格表面设置 `role="grid"`、`aria-roledescription="waffle chart"`，并在 `aria-label` 中包含图表名称、总格数与方向键/翻页键导航提示。图例容器设置 `role="list"`，每行均使用语义化 `<button type="button">` 暴露 `aria-label` 与 `aria-pressed`。
- **空状态跳过焦点**：当 `IsEmpty` 为 `true` 时移除网格的 `TabIndex`，避免键盘焦点落入无数据占位区。
- **实时读数与完整摘要**：`Reading` 按 `"{Label}, {Share}, {FormattedValue}"` 格式输出当前单元格读数（如 `"Coal, 35%, 35 TWh"`），`Summary` 提供完整图表摘要文本。

### 键盘交互

| 按键 | 作用区域 | 行为 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | 图表整体 | 依次将焦点移入网格（从 `0` 号格开始读数）以及各图例行按钮。 |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 网格 | 按视觉方向逐格移动当前单元格光标与读数。 |
| `PageDown` / `PageUp` | 网格 | 跳至下一个或上一个类别区块的首格（在类别中间按 `PageUp` 会先回到当前类别首格）。 |
| `Home` / `End` | 网格 | 跳至第一个单元格（`0`）或最后一个已填充单元格。 |
| `Enter` / `Space` | 网格或图例 | 固定或取消固定当前光标所在或聚焦的类别（触发 `OnActiveChanged`）。 |
| `ArrowDown` / `ArrowRight` / `ArrowUp` / `ArrowLeft` | 图例 | 在图例行之间循环切换焦点，并在网格上实时预览对应类别。 |
| `Home` / `End` | 图例 | 跳至第一行或最后一行图例。 |
| `Escape` | 网格或图例 | 优先清除当前单元格光标或图例预览；再次按下可取消已固定的 `ActiveKey`。 |

## API 参考

`WaffleChart` 的公开属性、回调、常量与只读诊断成员：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `NoAccent` | `const string` | `""` | 传给 `AccentKey` 的哨兵值，用于关闭 `Series1` 强调并将所有类别保持在次要/中性色阶。 |
| `AccentKey` | `string?` | `null` | 指定使用 `Series1`（`Square`）强调显示的类别键；为 `null` 时默认强调第一个类别，传入 `WaffleChart.NoAccent` 时全部使用中性/次要色阶。 |
| `ActiveKey` | `string?` | `null` | 受控或初始固定的类别键；高亮期间其他非聚焦类别淡化为 `0.26` 不透明度。 |
| `AnimateOnMount` | `bool` | `true` | 为 `true` 且 `ArcThemeManager.MotionLevel` 为 `Full` 时，在挂载后播放错落弹簧入场动画。 |
| `Categories` | `IReadOnlyList<WaffleCategory>` | `[]` | 类别列表，按汉密尔顿最大余数法分配至离散单位方格。 |
| `CellGap` | `float` | `3` | 相邻方格间距（逻辑像素，范围限制为 `1`–`12`）。 |
| `CellSize` | `float` | `20` | 单个单位方格边长（逻辑像素，范围限制为 `6`–`40`）。 |
| `Columns` | `int` | `10` | 网格列数（范围限制为 `1`–`30`）。 |
| `Decimals` | `int` | `0` | 占比百分比的小数位数（范围限制为 `0`–`4`）。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data"` | 无有效正值数据时在网格中央显示的提示文本。 |
| `FillOrientation` | `WaffleFillOrientation` | `ColumnBottomUp` | 方格填充顺序（`ColumnBottomUp`、`RowBottomUp`、`RowTopDown` 或 `ColumnTopDown`）。 |
| `FormatValue` | `Func<double, string>?` | `null` | 自定义数值格式化回调，用于工具提示与读数。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略默认的外层面板边框、背景与阴影。 |
| `IsLegendVisible` | `bool` | `true` | `ShowLegend` 的别名，控制交互式图例的显隐。 |
| `Label` | `string?` | `null` | 图表的无障碍名称（回退到 `Title` 或 `"Waffle chart"`）。 |
| `OnActiveChanged` | `Action<string?, WaffleCategory?>?` | `null` | 通过点击、键盘或 `Select` 固定或释放类别时触发的回调。 |
| `Rows` | `int` | `10` | 网格行数（范围限制为 `1`–`30`；`Rows * Columns` 构成网格总格数）。 |
| `ShowLegend` | `bool` | `true` | 是否显示带有滚动百分比的交互式图例。 |
| `ShowShapeChannel` | `bool` | `true` | 是否启用 `Square` / `Round` / `Framed` 无色差形状第二通道。 |
| `Title` | `string?` | `null` | 显示在图表顶部的可选卡片主标题。 |
| `Unit` | `string?` | `null` | 追加在提示框和读数原始数值后的单位文本（如 `"TWh"`）。 |
| `ValueFormatter` | `Func<double, WaffleCategory, string>?` | `null` | 接收原始数值与 `WaffleCategory` 的自定义格式化函数（优先级高于 `FormatValue`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配附加属性。 |
| `BuildCount` | `int` | `只读` | `Build` 方法执行次数（在入场、变形、悬停与固定操作期间保持不变）。 |
| `CellCount` | `int` | `只读` | 网格总格数（`Rows * Columns`）。 |
| `CellCounts` | `IReadOnlyList<int>` | `只读` | 经最大余数法分配给各类别的整数方格数量列表。 |
| `CurrentActiveKey` | `string?` | `只读` | 当前固定的类别键，未固定时为 `null`。 |
| `CurrentFocusKey` | `string?` | `只读` | 当前聚焦的类别键（按指针/键盘光标 → 图例预览 → 固定 `ActiveKey` 优先级解析）。 |
| `IsAnimating` | `bool` | `只读` | 动画时钟或任一方格、图例、提示框通道处于运动状态时为 `true`。 |
| `IsEmpty` | `bool` | `只读` | 无类别或正值总和为零时为 `true`。 |
| `IsTooltipOpen` | `bool` | `只读` | 悬浮提示框当前处于打开状态时为 `true`。 |
| `LegendPaintCount` | `int` | `只读` | 图例 `DrawingSurface` 的累计绘制次数。 |
| `PaintCount` | `int` | `只读` | 网格 `DrawingSurface` 的累计绘制次数。 |
| `PointerKey` | `string?` | `只读` | 当前指针或键盘光标所在单元格的类别键，未命中时为 `null`。 |
| `PointerSlot` | `int?` | `只读` | 当前指针或键盘光标所在的逻辑填充槽位索引，未命中时为 `null`。 |
| `Reading` | `string?` | `只读` | 当前光标单元格的无障碍读数字符串，未选中时为 `null`。 |
| `Summary` | `string` | `只读` | 包含图表名称与各类别占比的完整无障碍摘要字符串。 |
| `TooltipPosition` | `Point` | `只读` | 悬浮提示框左上角在网格局部坐标系下的当前动画坐标。 |
| `TooltipPresence` | `double` | `只读` | 悬浮提示框当前的显隐动画进度（`0`–`1`）。 |
| `Total` | `double` | `只读` | 所有非负有限类别数值之和。 |

## 配套类型

### `WaffleCategory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `必填` | 稳定的类别唯一标识符，用于跨数据集匹配持久方格以及关联 `ActiveKey` / `AccentKey`。 |
| `Label` | `string` | `必填` | 显示在图例、提示框和无障碍读数中的类别名称。 |
| `Value` | `double` | `必填` | 用于计算占比和分配整数方格的非负有限数值。 |
| `Color` | `Color?` | `null` | 可选的显式填充颜色，设置后将覆盖默认的系列/中性色板分配。 |

### `WaffleFillOrientation` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `ColumnBottomUp` | `0` | 从左下角开始逐列向上填充，如同注水过程（默认值）。 |
| `RowBottomUp` | `1` | 从左下角开始逐行向上填充。 |
| `RowTopDown` | `2` | 从左上角开始逐行向下填充。 |
| `ColumnTopDown` | `3` | 从左上角开始逐列向右填充。 |

### `WaffleSwatchShape` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Square` | `0` | 圆角方形（方格圆角占边长 `22%`，`10 px` 图例色块圆角为 `3 px`）。 |
| `Round` | `1` | 圆形圆盘（圆角占边长 `50%`）。 |
| `Framed` | `2` | 带有表面色细内边框的圆角方形。 |

## 相关组件

- [Donut chart](/arc/donut-chart)：中心带指标摘要和图例的分段圆环图。
- [Bar chart](/arc/bar-chart)：支持主题响应式 Series1–4 配色与悬停标注的圆角柱状图。
- [Line chart](/arc/line-chart)：支持交互式图例切换与悬停读数的多系列折线/面积图。
- [Treemap](/arc/treemap)：用于嵌套类别层级面积占比展示的矩形树图。
- [Progress](/arc/progress)：支持确定进度与不确定态的单一任务进度条。
- [Usage meter](/arc/usage-meter)：用于对照套餐上限展示资源消耗的配额计量条。

## 源码

- `src/AwA.Arc.Charts/Charts/WaffleChart.cs`
- NuGet 包：`AwAUI.Arc`
