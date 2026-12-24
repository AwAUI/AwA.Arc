---
title: "分级统计地图探索器"
summary: "按分位数着色的区域地图与实时排行侧栏联动：可在美国与欧洲之间切换区域，在收入、同比增长与采用率之间切换指标，悬停时地图块与列表行同步高亮，点击任意区域还可下钻查看其下级城市与郡县。"
---

<Demo name="Choropleth explorer" />

## 何时使用

`ChoroplethExplorer` 将按分位数着色的地理画布与同步排序的右侧排行榜结合在一起，既能直观看出各区域的数值高低分布，又能直接读取精确指标并下钻到下一层级。点击地图区域或排行列表中的任意一行，画布都会切换展示该区域的下级都市圈或郡县，并重新按当前指标排序。

- **区域收入与增长复盘**：按 ARR（`$K`）、同比增长率（`%`）或产品采用率（`%`）为美国或欧洲各区域着色，一屏兼顾地理分布与排名梯队。
- **逐级地理下钻**：点击任意大区（如 `Pacific West`、`Northeast` 或 `DACH`）即可展开下属 4 个核心城市或郡县区块，并通过面包屑按钮一键返回总览地图。
- **地图与列表双向联动**：指针悬停在 `DrawingSurface` 地图多边形或右侧列表项上时，两者会同步高亮描边与背景，无需在地图上堆砌拥挤的数据表格。

## 何时不用

- **需要精确对比多列区域明细**：分位数着色会将连续数值归入五个色阶；若更关注多列数值的精确对比与排序，请使用 [数据表格](/arc/table) 或 [DataGrid](/arc/data-grid)。
- **非地理维度分类数据**：若对比对象是产品线、客户套餐或团队而非地理区域，请使用 [矩形树图](/arc/treemap) 或 [柱状图](/arc/bar-chart)。
- **3D 全球收入展示或办公地点打点**：全球视角请使用 [收入地球仪](/arc/revenue-globe)，散点位置标记请使用 [地理地图](/arc/geo-map) 或 [办公地点地图](/arc/offices-map)。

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

<ChoroplethExplorer Title="北美与欧洲区域市场分布"
                    Subtitle="支持在 ARR、同比增长与采用率间切换，点击任意大区即可下钻查看下级城市。"
                    Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var explorer = new ChoroplethExplorer
{
    Title = "北美与欧洲区域市场分布",
    Subtitle = "支持在 ARR、同比增长与采用率间切换，点击任意大区即可下钻查看下级城市。",
    Class = "w-full",
};
```

## 结构与状态

### 顶部切换器、地图画布与排行侧栏

1. **页眉栏**：包含 `Title`、`Subtitle` 与两组紧凑型 `SegmentedControl`：市场区域切换器（`United States` / `Europe`）与着色指标切换器（`Revenue` / `YoY Growth` / `Adoption`）。切换市场时会自动退出当前下钻状态并清除悬停高亮。
2. **保留绘图地图画布（`DrawingSurface`）**：在 `500f × 300f` 画布（`style="width: 100%; height: 300px;"`）上绘制区域多边形，并在各多边形质心位置叠加悬浮编码标签（下钻模式下显示下级区域名称）。
3. **五档分位数图例条**：使用 `ArcColor.LerpOklab` 在 `--arc-surface` 与当前指标主题色（Revenue 用 `--arc-series-1`、YoY Growth 用 `--arc-success`、Adoption 用 `--arc-series-2`）之间插值生成 5 级色块（强度 `0.16` 至 `1.0`），下方标注从 `minVal` 到 `maxVal` 的五个分段刻度值。
4. **联动排行侧栏**：在宽屏下固定为 `272px` 宽（窄屏自动折行至地图下方），按当前所选指标降序排列全部大区（或下钻后的 4 个下级区域），每行包含排名、名称、格式化数值及比例 `ProgressBar`。

### 分位数分档与下钻状态

- **分位数分档**：每个区域的归一化值 `(val - minVal) / (maxVal - minVal)` 会映射到 `0..4` 五个离散分档，并在 OKLab 色彩空间完成插值，保证浅色与深色主题下色阶过渡均匀清晰。
- **悬停双向联动**：在地图上移动指针会优先进行多边形命中测试（未命中时在阈值内匹配最近质心），而在侧栏行上移入/移出指针也会同步更新 `hoveredCode`，为对应地图区块描上 `2.4px` `--arc-foreground` 边框并高亮列表行。
- **下钻视图**：点击任意顶层大区后，地图区切换为 2×2 圆角矩形网格展示其下级城市/郡县，侧栏标题切换为 `{Region} counties`，地图上方出现 `"← All US/Europe regions"` 返回按钮与下级数量徽章。

### 组合与通用属性

`ChoroplethExplorer` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-2`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 侧栏排行项应用 `.arc-analytics-surface` 过渡类以呈现平滑的边框与背景悬停反馈；`DrawingSurface` 通过 `PaintVersion` 在切换市场、指标、下钻区域或悬停编码时即时重绘矢量路径。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用卡片表面与进度条过渡；**Reduced** 收敛为 `120ms` 透明度渐变；**Off** 立即应用所有视觉变更。

## 无障碍与键盘

- 右侧排行列表的每一行均渲染为可聚焦的 `<button type="button">`，带有 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环；键盘用户可直接通过排行列表浏览所有区域数值，并按 `Enter` 或 `Space` 下钻，无需依赖地图指针悬停。
- 页眉两组 `SegmentedControl` 均支持方向键切换选项；下钻后出现的返回总览按钮同样可通过 `Tab` 聚焦并激活。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换市场、指标、下钻进入子区域以及返回总览时播报当前上下文。

## API 参考

`ChoroplethExplorer` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Regional market choropleth"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Quantile-shaded regions linked to a live rank list. Click any region to drill into sub-regions."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `ChoroplethRegion` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | 区域简码，用于地图质心徽章显示及悬停/下钻标识匹配。 |
| `Name` | `string` | `—` | 区域显示名称，用于排行列表与下钻徽章。 |
| `RevenueK` | `double` | `—` | 区域年度经常性收入（单位：千美元 `$K`）。 |
| `GrowthPct` | `double` | `—` | 带符号的同比增长百分比。 |
| `AdoptionPct` | `double` | `—` | 产品采用率百分比（`0–100`）。 |
| `Polygon` | `IReadOnlyList<(float X, float Y)>` | `—` | 归一化（`0–1`）多边形顶点坐标列表，用于在 `DrawingSurface` 上绘制区域轮廓。 |
| `SubRegions` | `IReadOnlyList<ChoroplethSubRegion>` | `—` | 下钻进入该大区后展示的下级城市或郡县列表。 |

### `ChoroplethSubRegion` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | 下级区域的简短编码。 |
| `Name` | `string` | `—` | 下级城市或郡县的显示名称。 |
| `RevenueK` | `double` | `—` | 下级区域年度经常性收入（单位：千美元 `$K`）。 |
| `GrowthPct` | `double` | `—` | 下级区域带符号同比增长百分比。 |
| `AdoptionPct` | `double` | `—` | 下级区域产品采用率百分比。 |

## 相关组件

- [收入地球仪](/arc/revenue-globe)：用于展示全球业务收入分布的 3D 交互地球仪。
- [地理地图](/arc/geo-map)：支持区域着色与标点的通用地理地图基础组件。
- [KPI 下钻](/arc/kpi-drilldown)：可原地展开趋势图与维度拆解的核心 KPI 卡片组。
- [指标探索器](/arc/metric-explorer)：支持多指标切换、时间窗口调整与上期对比的分析面板。
- [队列留存](/arc/cohort-retention)：支持分段筛选与热力/曲线双视图切换的留存分析区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/ChoroplethExplorer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
