---
title: "收入探索器"
summary: "将月度经常性收入按新增、扩展与流失三层堆叠展示的分析区块：配有三项核心汇总指标、3M / 6M / 12M / All 时间窗口预设、可切换图层胶囊、上期净收入虚线基准以及逐月十字准线游标。"
---

<Demo name="Revenue explorer" />

## 何时使用

`RevenueExplorer` 以零基线为界，将订阅业务每月的经常性收入变动直观拆解为三层：`New MRR`（`--arc-series-1`）与 `Expansion`（`--arc-success`）堆叠在零基线上方，`Churn`（`--arc-danger`）向下延伸至零基线下方。顶部三张核心磁贴实时汇总当前时间窗口内的净新增 MRR、扩展占比与毛流失额，底部游标可逐月检视精确数值。

- **订阅制营收月度复盘**：在 `3M`、`6M`、`12M` 与 `All` 之间切换时间窗口，即时核对净新增 MRR（`New + Expansion - Churn`）、扩购收入占比与总流失规模。
- **单图层隔离与基准对照**：点击 `New MRR`、`Expansion` 或 `Churn` 图层开关可动态隐藏或恢复对应层并重算坐标比例；切换 `Previous period` 开关可将 `PriorNetMrr` 作为虚线参考叠加在图上。
- **逐月十字线读数**：拖动底部 `Slider` 移动垂直虚线十字准线，在等宽数字栏中读取任意月份的 `Net`、`New +`、`Exp +` 与 `Churn -` 明细。

## 何时不用

- **查看单期从期初到期末的收入桥接拆解与背后客户**：请使用 [MRR 瀑布图](/arc/mrr-waterfall)。
- **对比非收入类产品指标或需要维度贡献拆解**：请使用 [指标探索器](/arc/metric-explorer) 或 [KPI 下钻](/arc/kpi-drilldown)。
- **查看按地理区域分布的 3D 或地图收入视图**：请使用 [收入地球仪](/arc/revenue-globe) 或 [分级统计地图探索器](/arc/choropleth-explorer)。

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

<RevenueExplorer Title="SaaS MRR 月度构成"
                 Subtitle="切换 3M–All 时间窗口与图层开关，对比新增、扩展、流失与上期基准。"
                 Data="@_revenueMonths" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var explorer = new RevenueExplorer
{
    Title = "SaaS MRR 月度构成",
    Subtitle = "切换 3M–All 时间窗口与图层开关，对比新增、扩展、流失与上期基准。",
    Data =
    [
        new RevenueMonth("Apr 26", 69_800, 41_600, 11_900, 71_000),
        new RevenueMonth("May 26", 73_200, 44_100, 10_600, 74_500),
        new RevenueMonth("Jun 26", 76_400, 46_800, 11_200, 78_200),
        new RevenueMonth("Jul 26", 81_000, 49_500, 10_400, 82_100),
    ],
};
```

## 结构与状态

### 预设范围、汇总磁贴与堆叠层画布

1. **页眉栏**：显示 `Title`、`Subtitle` 与右上角 `SegmentedControl`（`3M`、`6M`、`12M`、`All`，默认 `12M`），截取 `Data` 尾部对应月数并钳制游标位置。
2. **汇总 KPI 行**：三张 `KpiTile` 实时计算当前窗口统计值：
   - `Net MRR added (<RANGE>)`：窗口内 `New + Expansion - Churn` 净新增总额及相对 `PriorNetMrr` 的变化百分比。
   - `Expansion share`：`Expansion / (New + Expansion)` 占新增毛收入的百分比及扩展金额。
   - `Gross churn`：窗口内总流失额（负值展示）与所跨月数。
3. **图层控制栏**：左侧为 `New MRR`、`Expansion`、`Churn` 三个独立切换胶囊，右侧为控制是否绘制 `PriorNetMrr` 虚线的 `Previous period` 开关 `Switch`。
4. **保留绘图画布（`DrawingSurface`）**（`640f × 250f`，`style="width: 100%; height: 250px;"`）：显示 `Churn` 层时按 `maxPos / (maxPos + maxNeg)` 动态定位零基线 `zeroY`（隐藏 `Churn` 时零基线贴底），依次绘制各可见层的填充面积与边界线、可选虚线对比基准，并在选中月份绘制垂直虚线十字准线与圆点。
5. **游标读数栏**：展示当前月份 `Badge`、`Net`、`New +`、`Exp +`、`Churn -` 等宽数值及全窗口 `Slider`。

### 空数据集兜底

当 `Data` 为空集合时，`RevenueExplorer` 仅安全渲染页眉栏与 `BlockParts.Shell` 外壳，避免空引用异常。

### 组合与通用属性

`RevenueExplorer` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 图层切换胶囊使用 `.arc-block-pill` 过渡类，`DrawingSurface` 在切换图层可见性、时间范围或拖动月份游标时通过 `PaintVersion` 即时重绘堆叠路径、零基线与十字准线。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮与开关过渡；**Reduced** 收敛为简短透明度渐变；**Off** 立即完成更新。

## 无障碍与键盘

- `New MRR`、`Expansion` 与 `Churn` 三个图层开关均渲染为原生 `<button type="button">` 并维护 `aria-pressed` 状态，`Previous period` 开关支持键盘 `Space` / `Enter` 操作。
- 页眉时间范围 `SegmentedControl` 支持左右方向键切换预设，底部 `Slider` 支持键盘逐月移动十字准线。
- 读数栏通过明确标签与正负号区分 `New +`、`Exp +` 与 `Churn -`，不单纯依赖红绿色彩表达正负流向。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在变更时间范围预设时播报更新提示。

## API 参考

`RevenueExplorer` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Revenue explorer"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Monthly recurring revenue broken into New, Expansion, and Churn layers with prior-period benchmark."` | 显示在主标题下方的辅助说明文本。 |
| `Data` | `IReadOnlyList<RevenueMonth>` | `18 items` | 按时间顺序排列的月度经常性收入构成记录列表。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `RevenueMonth` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Month` | `string` | `—` | 显示在底部游标徽章中的月份标签（如 `"Jul 26"`）。 |
| `NewMrr` | `double` | `—` | 当月新客带来的经常性收入（绘制在正向堆叠底层）。 |
| `ExpansionMrr` | `double` | `—` | 当月老客增购与升级带来的经常性收入（堆叠在 `NewMrr` 上方）。 |
| `ChurnMrr` | `double` | `—` | 当月流失的经常性收入正数绝对值（向下绘制在零基线下方）。 |
| `PriorNetMrr` | `double` | `—` | 开启 `Previous period` 时绘制为虚线基准的上期净 MRR 数值。 |

## 相关组件

- [MRR 瀑布图](/arc/mrr-waterfall)：展示单期期初到期末收入桥接步骤及背后贡献账户的瀑布图。
- [指标探索器](/arc/metric-explorer)：支持时间窗口预设与上期对比的多指标分析面板。
- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度拆解的核心 KPI 卡片组。
- [用量预测](/arc/usage-forecast)：结合实测用量、预测区间与可调预算上限的用量预测区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/RevenueExplorer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
