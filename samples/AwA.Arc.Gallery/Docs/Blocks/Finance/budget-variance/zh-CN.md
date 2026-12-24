---
title: "预算差异"
summary: "按部门对比预算与实际支出的子弹图分析表：所有行共享统一跨期比例刻度，带正负号差异、触发全表弹簧动画的期间切换、单开折叠预算明细以及顶部的总运营支出汇总行。"
---

<Demo name="Budget variance" />

## 何时使用

`BudgetVariance` 在一屏之内回答核心财务问题：哪些部门超出了预算、哪些部门有结余，以及各自偏差了多少。每一行都在同一个跨期共享比例刻度（`ScaleMax`）上绘制子弹图，使 `100%` 预算目标线从上到下垂直对齐，超支条目无需逐字核对数字即可一目了然：

- **月结与季度预算复盘。** 按部门对比计划与实际运营支出（内置 `Engineering`、`Sales`、`Marketing`、`Customer success`、`Product and design`、`Finance and legal`、`People`），点击任意部门行即可原地展开下属预算明细科目。
- **财务总监与经营分析看板。** 通过页头 `SegmentedControl` 在 `Month`、`Quarter` 与 `Year to date` 之间切换，所有子弹图柱条、超支危险段与数值均会同步以弹簧动画平滑过渡到新周期。
- **带容差阈值的支出管控。** 差异在 `OnPlanThreshold`（默认 `0.5%`）以内的行保持中性 `on plan`，低于预算显示绿色 `under`，超出目标刻度线的部分以红色 `over` 标出，并配有三段式容差背景区带（`Ranges`）。

## 何时不用

- **解释单一总额如何从期初演变为期末。** 展示起始值到结束值的增减桥接关系时，请使用 [MRR 瀑布图](/arc/mrr-waterfall)。
- **跨多个历史周期的连续走势。** 本区块每次聚焦对比一个统计窗口；多期趋势分析请使用 [折线图](/arc/line-chart) 或 [柱状图](/arc/bar-chart)。
- **以“越高越好”为目标的收入指标。** 区块将数值按支出语义解读（低于预算视为有利，超出视为不利）。
- **需要排序筛选的数十个成本中心。** 当列排序、多条件筛选或导出比对齐图形更重要时，请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与 Analytics 区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在挂载 UIRoot 时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-6xl p-6">
    <BudgetVariance Title="Operating budget vs actual"
                    Currency="$"
                    DefaultPeriod="month"
                    DefaultExpanded="engineering"
                    OnPlanThreshold="0.005"
                    Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using System.Collections.Generic;
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class FinanceVarianceView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-6xl p-6",
        Children =
        [
            new BudgetVariance
            {
                Title = "Budget vs actual",
                Currency = "$",
                DefaultPeriod = "quarter",
                DefaultExpanded = "eng",
                Ranges = (0.90, 1.10),
                OnPlanThreshold = 0.005,
                Periods =
                [
                    new BudgetPeriod("month", "Month", "September 2026", "in September"),
                    new BudgetPeriod("quarter", "Quarter", "Q3 2026, July to September", "in the third quarter"),
                ],
                Departments =
                [
                    new BudgetDepartment(
                        "eng",
                        "Engineering",
                        new BudgetOwner("Nathan Cole"),
                        [
                            new BudgetLineItem(
                                "cloud",
                                "Cloud infrastructure",
                                new Dictionary<string, double> { ["month"] = 182_000, ["quarter"] = 546_000 },
                                new Dictionary<string, double> { ["month"] = 216_600, ["quarter"] = 631_500 }),
                            new BudgetLineItem(
                                "tools",
                                "Software and tools",
                                new Dictionary<string, double> { ["month"] = 48_000, ["quarter"] = 144_000 },
                                new Dictionary<string, double> { ["month"] = 50_880, ["quarter"] = 150_240 }),
                        ]),
                ],
                OnPeriodChange = periodId => System.Console.WriteLine($"Period: {periodId}"),
                OnDepartmentToggle = (deptId, isOpen) => System.Console.WriteLine($"{deptId}: {isOpen}"),
            },
        ],
    };
}
```

### 结构与子弹图语义

`BudgetVariance` 将整张图表表格绘制在单个保留式 `DrawingSurface` 上，配合缓存的 `TextLayout` 实例实现零逐帧 VDOM 重建：

- **页头区**：显示 `Title`、当前期间的 `Description`（或自定义 `Description` 覆盖文本），并在 `Periods` 超过一项时渲染期间切换 `SegmentedControl`（`PeriodSwitchLeaf`）。
- **刻度轴与列标题**：在共享比例尺上方对齐绘制 `0%`、`50%` 与 `100%` 刻度标签；在宽屏布局（`>= 720 px`）下显示 `Department`、`Actual`、`Budget` 和 `Variance` 列标题。
- **顶部总支出汇总行**：自动汇总所有部门的预算与实际支出作为 `"Total operating spend"` 行，附带部门数量副标题与底部分隔线。
- **部门行与单开折叠面板**：每个部门行显示基于负责人姓名确定性生成 OKLCH 色相的头像、部门与负责人名称、子弹图、紧凑等宽金额（如 `$1.35M`、`$240.0k`）、带正负号差异（`+2.4% over`、`−4.1% under`、`0.2% on plan`）及旋转箭头。展开一个部门会自动收起先前展开的部门并显示其 `BudgetLineItem` 明细。
- **容差区带与超支分段**：实际支出条背后依次铺设三段半透明容差带（`0` 到 `Ranges.Lower`、`Ranges.Lower` 到 `Ranges.Upper` 及超出部分），超过 `100%` 目标刻度线的支出段使用危险色绘制；底部图例清晰标注各图形元素的含义。

### 响应式布局与编程控制

- **宽屏模式（`>= 720 px`）**：呈现 6 列对齐表格（部门、子弹图、实际值、预算值、差异、展开箭头）。
- **堆叠模式（`< 720 px`）**：将部门名称、`"Actual of Budget"` 摘要与差异排在上方，子弹图在下方占满整行宽度；当宽度 `<= 528 px`（`CompactBreakpoint`）时水平内边距由 `12 px` 收紧为 `8 px`，低于 `420 px` 时底部图例自动折为两行。
- 可通过 `SetPeriod(periodId)` 与 `ToggleDepartment(departmentId)` 从代码驱动状态切换，或调用 `BudgetVariance.FormatCompactMoney` 与 `BudgetVariance.FormatVarianceShare` 复用一致的金额与百分比格式化逻辑。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到外层卡片容器（`max-w-[1100px]`），`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 切换统计期间、展开或收起部门以及行悬停/聚焦时，启动由 `ArcMotionPresets.Smooth` 弹簧驱动的 60Hz `DrawingSurface` 动画循环，静止后自动停止定时器，无空闲计时器开销。
- 收起展开部门采用 200 毫秒三次缓出曲线（ease-out cubic），所有动画均可在中途平滑打断并从当前位置衔接。
- 遵循 `ArcThemeManager.MotionLevel`（并支持通过实例属性 `MotionLevel` 局部覆盖）：**Full** 为柱条、数值、颜色过渡与折叠高度运行完整弹簧物理效果；**Reduced** 与 **Off** 立即跳转至目标值。

## 无障碍与键盘

- `DrawingSurface` 具备 `Role.Region`、`TabIndex = 0` 与 `AriaLabel = Title`，并在键盘导航（`BlockFocusModality`）时为当前聚焦的部门行绘制键盘焦点环。
- 切换期间或展开/收起部门会更新礼貌型实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），输出完整语义摘要（如 `"Showing Q3 2026, July to September. Total operating spend: ..."` 或 `"Expanded Engineering budget lines."`）。
- 差异表达从不单纯依赖颜色：金额自带 `+` 或 Unicode 减号（`−`），百分比固定带有 `"over"`、`"under"` 或 `"on plan"` 后缀。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 在页头期间切换 `SegmentedControl` 与部门列表 `DrawingSurface` 之间移动焦点。 |
| `ArrowDown` | 将键盘焦点移至下一行部门。 |
| `ArrowUp` | 将键盘焦点移至上一行部门。 |
| `Home` | 将键盘焦点跳至第一行部门。 |
| `End` | 将键盘焦点跳至最后一行部门。 |
| `Enter` / `Space` | 展开或收起当前获得焦点的部门行。 |

## API 参考

`BudgetVariance` 的公开属性与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Currency` | `string` | `"$"` | 金额前缀货币符号。 |
| `DefaultExpanded` | `string?` | `"engineering"` | 初始展开的部门 ID（单开手风琴模式）。 |
| `DefaultPeriod` | `string?` | `null` | 初始统计期间 ID；为 `null` 时回退为 `Periods` 的第一项。 |
| `Description` | `string?` | `null` | 可选副标题覆盖文本；为 `null` 时自动显示当前期间的 `Description`。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖设置，便于测试或局部控制。 |
| `Ranges` | `(double Lower, double Upper)` | `(0.9, 1.1)` | 以预算比例表示的三段式容差带边界（默认 `0.9` 与 `1.1`）。 |
| `Title` | `string` | `"Budget vs actual"` | 区块页头栏展示的标题。 |
| `Departments` | `IReadOnlyList<BudgetDepartment>` | `7 items` | 部门集合及其下属预算明细科目列表。 |
| `Periods` | `IReadOnlyList<BudgetPeriod>` | `3 items` | 页头分段切换器中展示的可选统计期间。 |
| `OnDepartmentToggle` | `Action<string, bool>?` | `null` | 部门行展开或收起时触发（参数为 `(departmentId, isOpen)`）。 |
| `OnPeriodChange` | `Action<string>?` | `null` | 当前统计期间变更时触发。 |
| `OnPlanThreshold` | `double` | `0.005` | 判定为“符合计划（on plan）”的绝对比例阈值（默认 `0.005` 即 `0.5%`）。 |
| `OnReady` | `Action<BudgetVariance>?` | `null` | 组件首次挂载完成时触发，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到外层卡片根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |
| `ActivePeriod` | `string` | `只读` | 当前激活的统计期间 ID。 |
| `ExpandedDepartmentId` | `string?` | `只读` | 当前展开的部门 ID；全部收起时为 `null`。 |
| `ScaleMax` | `double` | `只读` | 跨所有明细科目与统计期间计算得到的统一刻度上限。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：省略空间弹簧位移，数值与柱条直接到达目标状态。 |
| `Off` | `2` | 关闭所有动画与过渡，所有状态变更立即生效。 |

### `BudgetVarianceTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Plan` | `0` | 差异在 `OnPlanThreshold` 容差范围内，以中性次要文本色显示。 |
| `Over` | `1` | 实际支出超出预算并超过 `OnPlanThreshold`，以危险色显示。 |
| `Under` | `2` | 实际支出低于预算并超过 `OnPlanThreshold`，以成功色显示。 |

### `BudgetDepartment` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 部门行的唯一标识符。 |
| `Name` | `string` | `—` | 显示在部门行及无障碍摘要中的部门名称。 |
| `Owner` | `BudgetOwner` | `—` | 部门负责人信息，用于副标题与首字母头像。 |
| `Lines` | `IReadOnlyList<BudgetLineItem>` | `—` | 部门下属的预算明细条目集合，汇总得出部门总额并在展开时展示。 |

### `BudgetLineItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 明细预算科目的唯一标识符。 |
| `Name` | `string` | `—` | 费用科目名称（例如 `Cloud infrastructure`）。 |
| `Budget` | `IReadOnlyDictionary<string, double>` | `—` | 按 `BudgetPeriod.Id` 索引的计划预算金额映射。 |
| `Actual` | `IReadOnlyDictionary<string, double>` | `—` | 按 `BudgetPeriod.Id` 索引的实际支出金额映射。 |

### `BudgetOwner` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 部门负责人全名，用于文本展示及确定性头像色相/首字母计算。 |
| `Avatar` | `string?` | `null` | 可选的头像 URL 或覆盖标识。 |

### `BudgetPeriod` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `BudgetLineItem.Budget` 和 `Actual` 键匹配的期间标识符。 |
| `Label` | `string` | `—` | 显示在页头 `SegmentedControl` 中的简短标签（例如 `Month`）。 |
| `Description` | `string` | `—` | 当 `BudgetVariance.Description` 为空时显示在标题下方的期间说明。 |
| `Phrase` | `string` | `—` | 用于无障碍实时播报句子的自然语言期间短语。 |

## 相关组件

- [Market terminal](/arc/market-terminal)：实时行情与金融遥测工作台区块。
- [MRR waterfall](/arc/mrr-waterfall)：展示月度经常性收入从期初到期末构成变化的瀑布图。
- [Segmented control](/arc/segmented-control)：用于页头统计期间切换的分段选择器控件。
- [Progress](/arc/progress)：用于展示单项指标达成目标进度的进度条控件。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Finance/BudgetVariance.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
