---
title: "透视表构建器"
summary: "交互式透视矩阵构建区块：将地区、套餐、渠道或季度分配为行或列维度，一键交换行列轴，自由组合收入、成单数或毛利率指标与求和、均值、计数、最大值聚合方式，实时重算行列小计与总计。"
---

<Demo name="Pivot builder" />

## 何时使用

`PivotBuilder` 让业务人员无需编写查询语句或导出 CSV，即可在界面中直接对 `PivotFactRow` 事实记录进行多维交叉汇总。点击调整行维度、列维度、度量指标与聚合方式时，矩阵会即时重新分组并计算每行小计、每列小计与右下角总计。

- **临时销售与营收交叉分析**：在 `Region`、`Plan`、`Channel` 与 `Quarter` 四个维度间任意组合行与列，快速查看 `Revenue`、`Deals` 或 `Margin %` 分布。
- **一键转置防冲突**：点击页眉的 `Swap axes` 按钮即可互换行列维度；当把当前列维度选为行维度（或反之）时，系统也会自动对调两个轴，避免出现行列重复。
- **多聚合口径切换**：在 `Sum`、`Avg`、`Count` 与 `Max` 之间切换，既能看总量规模，也能检视平均单产、记录条数或峰值毛利。

## 何时不用

- **固定列结构的数据列表浏览**：当不需要动态重排维度而只需排序、筛选或行选择时，请使用 [数据表格](/arc/table)。
- **需要列冻结、行内编辑或大规模虚拟化的电子表格**：请使用 [透视网格](/arc/pivot-grid) 或 [DataGrid](/arc/data-grid)。
- **分析连续时间序列趋势**：请使用 [指标探索器](/arc/metric-explorer) 或 [收入探索器](/arc/revenue-explorer)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<PivotBuilder Title="销售管线与毛利透视分析"
              Subtitle="自由组合地区、套餐、渠道与季度维度，实时计算交叉矩阵与汇总合计。"
              Facts="@_factRows" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var pivot = new PivotBuilder
{
    Title = "销售管线与毛利透视分析",
    Subtitle = "自由组合地区、套餐、渠道与季度维度，实时计算交叉矩阵与汇总合计。",
    Facts =
    [
        new PivotFactRow("Americas", "Enterprise", "Direct", "Q1", 184_000, 12, 81.2),
        new PivotFactRow("Americas", "Business", "Self-Serve", "Q1", 96_000, 38, 84.5),
        new PivotFactRow("EMEA", "Enterprise", "Partner", "Q2", 168_000, 11, 78.2),
        new PivotFactRow("APAC", "Starter", "Self-Serve", "Q2", 24_000, 58, 86.2),
    ],
};
```

## 结构与状态

### 构建配置区与实时透视矩阵

1. **页眉栏**：显示 `Title`、`Subtitle` 以及右侧带 `ArcIcons.ArrowUpDown` 图标的 `Swap axes` 按钮，用于互换当前 `_rowField` 与 `_colField`。
2. **三栏配置面板**（`grid-cols-1 lg:grid-cols-3`）：
   - **Rows field**：`Region`、`Plan`、`Channel`、`Quarter` 胶囊按钮；若选中当前已分配给列的维度，会自动与原行维度互换。
   - **Columns field**：对应的列维度胶囊按钮组，同样支持自动互斥交换。
   - **Values & aggregation**：两组 `SegmentedControl`，分别切换度量值（`Revenue`、`Deals`、`Margin %`）与聚合函数（`Sum`、`Avg`、`Count`、`Max`）。
3. **实时透视表矩阵**：横向可滚动矩阵（`min-w-[560px]`），左上角展示 `{RowField} \ {ColField}`，表头与行首按字母排序去重生成，无匹配记录的交叉单元格显示 `—`，右侧附带 `Row Total` 列，底部附带 `Column Total` 行，右下角总计单元格以 `bg-accent-subtle/40 text-accent` 强调显示。

### 数值格式化规则

- 当聚合方式为 `Count` 时，单元格与合计行统一格式化为 `{N} rows`。
- 其余聚合方式下，`Revenue` 通过 `BlockParts.FormatCurrency` 格式化为美元金额（如 `$184,000`），`Deals` 格式化为数值计数，`Margin %` 保留一位小数并附带 `%`。

### 组合与通用属性

`PivotBuilder` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-secondary`

## 动效

- 维度分配胶囊与 `Swap axes` 按钮应用 `.arc-block-pill` 过渡类，提供流畅的选中态与悬停反馈。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮与控件状态过渡；**Reduced** 收敛为简短透明度渐变；**Off** 立即应用更新。

## 无障碍与键盘

- `Rows field`、`Columns field` 的每个维度胶囊以及 `Swap axes` 按钮均渲染为原生 `<button type="button">`，带有 `aria-pressed` 状态与 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。
- 度量与聚合两个 `SegmentedControl` 均支持左右方向键切换选项。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在重新分配行/列维度、切换度量/聚合方式或交换行列轴时向屏幕阅读器播报当前操作。

## API 参考

`PivotBuilder` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Interactive pivot builder"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Assign dimensions to Rows or Columns and choose an aggregation to recompute the matrix live."` | 显示在主标题下方的辅助说明文本。 |
| `Facts` | `IReadOnlyList<PivotFactRow>` | `15 items` | 用于按选定行/列维度实时聚合计算的事实行数据集。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `PivotFactRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | 地理区域维度值（如 `"Americas"`、`"EMEA"`、`"APAC"`）。 |
| `Plan` | `string` | `—` | 订阅套餐维度值（如 `"Enterprise"`、`"Business"`、`"Starter"`）。 |
| `Channel` | `string` | `—` | 销售或获客渠道维度值（如 `"Direct"`、`"Partner"`、`"Self-Serve"`）。 |
| `Quarter` | `string` | `—` | 财务季度维度值（如 `"Q1"`、`"Q2"`）。 |
| `Revenue` | `double` | `—` | 美元收入金额，供 `Revenue` 度量聚合。 |
| `Deals` | `int` | `—` | 成交单数，供 `Deals` 度量聚合。 |
| `MarginPct` | `double` | `—` | 毛利率百分比，供 `Margin %` 度量聚合。 |

## 相关组件

- [透视网格](/arc/pivot-grid)：面向结构化分析表格的多层级专用透视网格组件。
- [数据表格](/arc/table)：支持排序、过滤、行选择与虚拟化滚动的通用数据表格。
- [DataGrid](/arc/data-grid)：支持单元格编辑的电子表格级数据网格控件。
- [KPI 下钻](/arc/kpi-drilldown)：带趋势图与维度拆解的核心 KPI 卡片组。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/PivotBuilder.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
