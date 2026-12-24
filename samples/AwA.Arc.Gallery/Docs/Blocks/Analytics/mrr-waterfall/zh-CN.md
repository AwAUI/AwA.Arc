---
title: "MRR 瀑布图"
summary: "从期初 MRR 到期末 MRR 的经常性收入桥接分析区块：展示七个阶梯悬浮柱（期初、新增、扩展、重新激活、收缩、流失、期末），支持周期与单位（美元 / 占期初百分比）切换，并在侧边面板列出所选柱背后的贡献账户明细。"
---

<Demo name="MRR waterfall" />

## 何时使用

`MrrWaterfall` 直观拆解一个统计周期内经常性收入（MRR）的增减来源。期初与期末总柱从零基线出发（`--arc-series-1`），中间各变动柱则从上一步终点逐级悬浮衔接——`New`、`Expansion` 与 `Reactivation` 以 `--arc-success` 向上累加，`Contraction` 与 `Churn` 以 `--arc-danger` 向下扣减；点击任意步骤，右侧明细面板即刻列出对应客户账户及变动原因。

- **董事会与财务经营报告**：将 `Starting MRR`、`Net movement`、`Ending MRR` 三张摘要卡与 7 步收入桥接图结合，让每一笔增减都有具体客户可循。
- **跨周期与相对占比对比**：在 `Q2 2026`、`Q1 2026` 与 `Trailing 12M` 之间切换统计周期，并可在 `$ USD` 与 `% of Start` 两种单位间切换，消除体量差异以对比结构变化。
- **客户成功与 RevOps 复盘**：选中 `Churn` 或 `Contraction` 查看流失与缩减客户原因，或选中 `Expansion` 检视增购席位与升级套餐的标杆客户。

## 何时不用

- **观察多个月份连续堆叠走势**：若需按月浏览 3 到 18 个月的新增、扩展与流失趋势，请使用 [收入探索器](/arc/revenue-explorer)。
- **诊断单一客户账户的续约健康度**：请使用 [账户健康度](/arc/account-health)。
- **按任意行列维度自由透视汇总销售数据**：请使用 [透视表构建器](/arc/pivot-builder)。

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

<MrrWaterfall Title="季度经常性收入桥接"
              Subtitle="切换周期或计量单位，点击任意阶梯柱即可查看背后的贡献客户列表。"
              Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var waterfall = new MrrWaterfall
{
    Title = "季度经常性收入桥接",
    Subtitle = "切换周期或计量单位，点击任意阶梯柱即可查看背后的贡献客户列表。",
    Class = "w-full",
};
```

## 结构与状态

### 切换器、悬浮桥接柱与账户明细侧栏

1. **页眉栏**：显示 `Title`、`Subtitle` 与两组 `SegmentedControl`：周期切换（`Q2 2026`、`Q1 2026`、`Trailing 12M`）与单位切换（`$ USD`、`% of Start`）。
2. **摘要 KPI 行**：三张 `KpiTile` 分别呈现 `Starting MRR`、带符号金额与百分比的 `Net movement`，以及 `Ending MRR`。
3. **瀑布图画布（`DrawingSurface`）**（`540f × 230f`，`style="width: 100%; height: 230px;"`）：计算 7 个步骤的累计区间 `(Low, High)`，绘制水平参考网格线与步骤间的虚线连接线；总计柱使用 `--arc-series-1`，正向增长使用 `--arc-success`，负向流失使用 `--arc-danger`，选中柱叠加 `2px` 的 `--arc-foreground` 描边高亮。指针直接悬停在画布柱子上会将其不透明度从 `0.72` 提升至 `0.90`，点击画布中的任意柱子同样会选中对应步骤并通过 `BlockAnnouncer` 播报。
4. **阶梯步骤选择行**：图表下方 7 个按钮（`grid-cols-2 sm:grid-cols-4 xl:grid-cols-7`）显示每一步名称及当前单位下的数值，同步支持点击或键盘切换选中项。
5. **贡献账户侧边面板**（`w-full lg:w-[290px]`）：展示当前选中步骤对应的全部 `MrrWaterfallAccount` 列表，包含账户名称、套餐与说明摘要，以及按正负着色的金额变化 `Badge`。

### 组合与通用属性

`MrrWaterfall` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 步骤选择按钮应用 `.arc-analytics-surface` 过渡类以提供边框与背景状态反馈；`DrawingSurface` 在选中步骤、悬停柱子、统计周期或单位切换时通过 `PaintVersion` 即时重绘。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮与表面状态过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即完成更新。

## 无障碍与键盘

- 图表下方的每个步骤选择按钮均为原生 `<button type="button">`，维护 `aria-pressed` 状态并具备 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。
- 页眉周期与单位两个 `SegmentedControl` 均支持方向键快捷切换。
- 正负变动均在步骤数值与账户徽章中明确附带 `+`/`-` 符号，不单纯依赖红绿色彩区分增减。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换统计周期或选中新阶梯柱时播报步骤名称与数值。

## API 参考

`MrrWaterfall` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"MRR waterfall"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Bridge from starting MRR to ending MRR. Select any bar to inspect contributing accounts."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `MrrWaterfallStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 步骤唯一标识（`"start"`、`"new"`、`"expansion"`、`"reactivation"`、`"contraction"`、`"churn"`、`"end"`）。 |
| `Label` | `string` | `—` | 显示在步骤按钮和侧边面板标题中的名称。 |
| `AmountUsd` | `double` | `—` | 该步骤的美元金额（总计与流入为正，收缩与流失为负）。 |
| `IsTotal` | `bool` | `—` | 为 `true` 时柱子从零基线起绘（`Starting` 与 `Ending`），否则从上一步终点悬浮起绘。 |
| `Accounts` | `IReadOnlyList<MrrWaterfallAccount>` | `—` | 选中该步骤时在右侧面板展示的贡献账户明细列表。 |

### `MrrWaterfallAccount` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Account` | `string` | `—` | 客户账户名称或分组摘要名称。 |
| `Plan` | `string` | `—` | 订阅套餐或账户数量副标题（如 `"Enterprise"`）。 |
| `DeltaUsd` | `double` | `—` | 归因于该账户的带符号 MRR 美元变化额。 |
| `Note` | `string` | `—` | 扩展、收缩或流失事件的简短说明。 |

## 相关组件

- [收入探索器](/arc/revenue-explorer)：按新增、扩展与流失三层堆叠展示月度经常性收入的探索器。
- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度占比明细的核心 KPI 卡片组。
- [指标探索器](/arc/metric-explorer)：支持时间窗口切换与上期对比的指标分析面板。
- [账户健康度](/arc/account-health)：整合健康仪表盘、风险标记与挽留行动的客户健康卡片。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/MrrWaterfall.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
