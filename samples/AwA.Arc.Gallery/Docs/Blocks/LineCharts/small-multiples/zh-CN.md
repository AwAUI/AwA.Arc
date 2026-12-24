---
title: "小倍数折线图"
summary: "一组同步的小型折线图网格，每个分组一张子图：共享一根横跨所有面板的十字准线，支持独立/共享 Y 轴切换、按数值/增长/名称排序，以及一键淡化平缓分组。"
---

<Demo name="Small multiples" />

## 何时使用

当需要同时对比多个区域、客户分层或产品线的走势，又不希望八条曲线在同一张坐标系里交叉缠绕时，`SmallMultiples` 能给出清晰的全局视角。每个 `SmallMultipleGroup` 拥有各自的小面板与统一时间步长，并共用一根十字准线 `Slider`，让读者一眼掌握所有分组的趋势与变化幅度。

- **同一指标跨多分组对比**：横向比较各区域 MRR（`North America`、`DACH & Nordics`、`United Kingdom`、`Asia-Pacific`、`France & Benelux`、`Latin America`）、各套餐注册量或各节点延迟。
- **快速筛选高增长与平缓分组**：按 `Value`、`Growth` 或 `Name` 重排网格，并开启 `"Fade flat groups (< 8%)"` 将波动较小的分组降暗（`opacity-40`），让显著增长或下滑的分组脱颖而出。
- **兼顾趋势形状与绝对体量**：在 `Independent Y`（独立纵轴，看各自趋势形态）和 `Shared Y`（共享纵轴，比绝对规模大小）之间即时切换。

## 何时不用

- **仅两三条需要直接叠放对比的曲线**：请使用 [折线图（Line chart）](/arc/line-chart)。
- **需要按时间顺序回放单条序列并解锁事件里程碑**：请使用 [折线回放（Line replay）](/arc/line-replay)。
- **嵌入表格单元格或 KPI 卡片中的迷你趋势线**：请使用 [迷你折线图（Sparkline）](/arc/sparkline)。
- **需要精确查阅大量列数值**：请使用 [表格（Table）](/arc/table) 或 [数据网格（Data grid）](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册一次 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<SmallMultiples Title="Regional MRR small multiples"
                Subtitle="Compare growth trajectories side-by-side with a single synchronized crosshair across every panel."
                Groups="@_regionalGroups" />
```

### 命令式 C# 用法

```csharp
var grid = new SmallMultiples
{
    Title = "Weekly active teams by plan",
    Subtitle = "Synchronized 12-period trajectories across customer tiers.",
    Groups =
    [
        new SmallMultipleGroup("Enterprise", "Annual contracts", [42, 46, 51, 55, 62, 68], UnitPrefix: "", UnitSuffix: "k"),
        new SmallMultipleGroup("Pro", "Self-serve teams", [118, 121, 124, 126, 127, 129], UnitPrefix: "", UnitSuffix: "k"),
        new SmallMultipleGroup("Starter", "Free trials", [210, 198, 205, 214, 222, 238], UnitPrefix: "", UnitSuffix: "k"),
    ],
};
```

## 结构与状态

### 结构组成

1. **顶部栏（`BlockParts.HeaderBar`）**：展示 `Title`、`Subtitle` 以及两组 `SegmentedControl`——Y 轴缩放模式（`"Shared Y"` / `"Independent Y"`）与排序方式（`"Value"` / `"Growth"` / `"Name"`）。
2. **准线与筛选工具栏**：包含 `"Crosshair: {period}"` 当前周期徽标、控制全部子图同步准线的 `Slider`（`0` 到 `maxPoints - 1`），以及 `"Fade flat groups (< 8%)"` `Switch`。
3. **响应式子图网格（`grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`）**：每个 `SmallMultipleGroup` 面板包含：
   - 标题 `Name`、副标题 `Subtitle` 与带符号增长率 `Badge`（`>= +15%` 为成功色，`< 0%` 为危险色，其余为默认样式）。
   - `92 px` 高的 `DrawingSurface` 迷你折线图，含水平中线、半透明面积填充、`2 px` 圆角描边、虚线十字准线与当前采样点圆点。
   - 底部读数行，以等宽数字展示当前选中月份（`Aug`–`Jul` 或 `M{n}`）及带 `UnitPrefix` / `UnitSuffix` 的数值。

### 刻度模式、排序与平缓淡化

- **刻度模式**：`"shared"` 依据全部分组的最小值（`× 0.85`）与最大值（`× 1.06`）统一纵轴范围；`"independent"` 按每组自身的 `0.9 × min` 至 `1.06 × max` 各自缩放。
- **排序逻辑**：`"value"` 按最新观测值（`Values[^1]`）降序，`"growth"` 按首尾增幅百分比降序，`"name"` 按名称字典序（`StringComparer.Ordinal`）升序。
- **平缓分组淡化**：开启开关后，增长率绝对值小于 `8%` 的面板会变为 `opacity-40`，同时保留完整的边界与百分比徽标。

### 组合与外壳属性

`SmallMultiples` 支持 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-small-multiples`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **全局准线同步重绘**：拖动准线 `Slider` 或切换 `"Shared Y"` / `"Independent Y"` 时，所有子图 `DrawingSurface` 的 `PaintVersion` 同步递增，即时重绘虚线准线与采样圆点。
- **即时排序与淡化**：切换排序维度或 `"Fade flat groups (< 8%)"` 时，面板顺序与 `opacity-40` 状态立即更新，无额外布局抖动。

## 无障碍与键盘

- **实时播报区**：通过 `BlockAnnouncer` 在切换 Y 轴模式（`"Switched Y-axis scale to independent"`）及重新排序（`"Sorted panels by growth"`）时向屏幕阅读器播报变化。
- **多重视觉编码**：面板不只依赖颜色或透明度表达趋势，还配有带正负号的百分比 `Badge` 与具体数值读数。
- **触控与键盘友好**：通过 `Slider` 即可遍历所有时间点的准线数值，无需依赖鼠标在迷你图上精确悬停。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 Y 轴切换、排序 `SegmentedControl`、十字准线 `Slider` 与 `"Fade flat groups (< 8%)"` 开关之间移动焦点。 |
| `Left` / `Right` | 在 `Slider` 上逐期移动所有面板的同步准线，或在聚焦的 `SegmentedControl` 中切换选项。 |
| `Enter` / `Space` | 切换 `"Fade flat groups (< 8%)"` 开关状态。 |

## API 参考

`SmallMultiples` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Regional MRR small multiples"` | 区块顶部栏显示的主标题。 |
| `Subtitle` | `string` | `"Compare growth trajectories side-by-side with a single synchronized crosshair across every panel."` | 主标题下方的说明文本。 |
| `Groups` | `IReadOnlyList<SmallMultipleGroup>` | `DefaultGroups`（6 项） | 网格中每个小型折线图面板对应的数据分组集合。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `SmallMultipleGroup` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 子图面板主标题（如区域、产品线或分组名称）。 |
| `Subtitle` | `string` | `—` | 显示在主标题下方的辅助说明文字。 |
| `Values` | `IReadOnlyList<double>` | `—` | 按时间顺序排列的数值序列，用于绘制面积折线图。 |
| `UnitPrefix` | `string` | `"$"` | 格式化底部读数时添加在数值前的单位前缀。 |
| `UnitSuffix` | `string` | `"K"` | 格式化底部读数时附加在数值后的单位后缀（如 `"K"`、`"M"`、`"%"`）。 |

## 相关组件

- [折线回放（Line replay）](/arc/line-replay)：带播放控制、倍速切换与里程碑卡片解锁的时序折线回放区块。
- [折线图（Line chart）](/arc/line-chart)：在共享坐标系中直接对比多条折线序列的基础图表组件。
- [迷你折线图（Sparkline）](/arc/sparkline)：适合嵌入 KPI 磁贴或表格行内的紧凑趋势线。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/SmallMultiples.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
