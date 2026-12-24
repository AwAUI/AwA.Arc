---
title: "用量表"
summary: "随消耗比例自动在正常、警告与危险阈值间切换语义色调的配额用量条，支持紧凑数值与字节格式化。"
---

<Demo name="Storage" />

## 何时使用

`UsageMeter` 用于对比当前已用量与总配额（`Used` 与 `Total`），并在利用率达到 `WarningThreshold`（默认 `0.75`）和 `DangerThreshold`（默认 `0.90`）时自动切换语义色调。组件在头部行中组合了 `Label`、格式化后的 `Used / Total` 摘要以及由 `ArcRollingDigits` 驱动的百分比读数，下方衔接中等尺寸的 [Progress](/arc/progress) 轨道。

- **云存储与制品缓存**：开启 `FormatBytes="true"` 后，`Used` 与 `Total` 会通过 `ArcFormatting.Bytes` 自动格式化为 `KB`、`MB`、`GB` 或 `TB`。
- **API 调用与构建分钟数配额**：设置简短的 `Unit` 后缀（例如 `"req"` 或 `"min"`），数值会通过 `ArcFormatting.Compact` 紧凑格式化（如 `420K / 1M req`）。
- **套餐账单与租户配额页**：纵向排列多组 `UsageMeter`，帮助管理员一眼区分充裕（`Accent`）、即将占满（`Warning`）与接近上限（`Danger`）的资源。
- **提前预警高耗时扩容资源**：对于需要较长扩容周期的配额，可调低 `WarningThreshold`（例如 `0.60`）以更早提示升级。

## 何时不用

- **朝完成推进的任务进度**：上传、导入或构建等到达 `100%` 表示“已完成”的任务，请使用 [Progress](/arc/progress)。
- **无上限限制的分类对比**：各区域营收对比或流量构成比例请使用 [Bar chart](/arc/bar-chart) 或 [Donut chart](/arc/donut-chart)。
- **核心单一仪表盘指标**：可用率或准时率指标请使用 [Gauge](/arc/gauge) 或 [Metric card](/arc/metric-card)。
- **几十个细项的成本分摊明细**：多层级大类对比请使用 [Treemap](/arc/treemap) 或支持排序的 [Table](/arc/table)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<UsageMeter Label="云端存储"
            Used="@(62L * 1024 * 1024 * 1024)"
            Total="@(100L * 1024 * 1024 * 1024)"
            FormatBytes="true" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var apiQuota = new UsageMeter
{
    Label = "API 请求数",
    Used = 810_000,
    Total = 1_000_000,
    Unit = "req",
    WarningThreshold = 0.75,
    DangerThreshold = 0.90,
};
```

### 阈值分级示例

在正常区间（`ratio < WarningThreshold`）内，进度条与百分比采用 `Accent` 与次要文本色；当 `used / total >= WarningThreshold`（默认 `75%`）时自动切换为 `ProgressTone.Warning`（`text-warning`）；当达到 `>= DangerThreshold`（默认 `90%`）时切换为 `ProgressTone.Danger`（`text-danger`）。

<Demo name="Threshold Tiers" />

### 结构与格式化规则

1. **标题与读数行**：左侧显示 `Label`（`text-sm font-medium text-foreground`），右侧以 `tabular-nums` 对齐展示格式化后的 `Used / Total` 摘要及 `ArcRollingDigits` 百分比读数（`{0:0}%`）。
2. **数值格式化模式**：
   - `FormatBytes="true"`：将 `Used` 和 `Total` 四舍五入为字节整数并调用 `ArcFormatting.Bytes` 格式化。
   - `FormatBytes="false"`（默认）：调用 `ArcFormatting.Compact` 紧凑格式化并在非空时拼接 `Unit`。
3. **底层进度轨道**：复用 `Progress`（`Max = 100`、`Size = ControlSize.Medium`、`Tone = resolvedTone`），继承平滑宽度与色调过渡。
4. **根节点属性**：在根容器输出 `data-slot="arc-usage-meter"` 与 `data-tone="accent"|"warning"|"danger"`，并通过 `Class` 合并自定义样式。

### 最佳实践

- **保持 `Used` 与 `Total` 单位一致**：开启 `FormatBytes="true"` 时两者均传入字节数；否则两者均使用 `Unit` 所指的同一单位。
- **使用简短单位后缀**：如 `"req"`、`"min"`、`"seats"`，避免在窄卡片头部造成文字拥挤。
- **在危险阈值旁放置行动入口**：当指标触发 `DangerThreshold` 时，在旁边或卡片底部提供“升级套餐”或“清理缓存”等明确按钮。

## 动效

- **百分比数字滚动**：`Used` 或 `Total` 变化时，`ArcRollingDigits` 会平滑滚动百分比数字，并自动遵循 `ArcThemeManager.MotionLevel`。
- **填充与变色过渡**：底层 `Progress` 轨道在跨越 `WarningThreshold` 或 `DangerThreshold` 时，通过 `717 ms` `--ease-arc-smooth` 平滑过渡宽度与语义填充色。

## 无障碍与键盘

- **进度条语义**：内部 `Progress` 轨道自带 `role="progressbar"`、`aria-valuemin="0"`、`aria-valuemax="100"` 与计算后的 `aria-valuenow`。
- **非纯色区分**：除颜色外，头部同时提供精确的 `Used / Total` 数值与百分比文字（配合 `data-tone`），色弱或灰度浏览模式下依然清晰可辨。
- **只读非聚焦**：`UsageMeter` 本身不接受键盘焦点；套餐升级或配额管理按钮应放置在周围卡片的常规 `Tab` 顺序中。

## API 参考

`UsageMeter` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | 显示在顶部左侧的资源名称。 |
| `Used` | `double` | `0` | 当前已消耗量（小于 0 或 `NaN` 按 `0` 处理）。 |
| `Total` | `double` | `100` | 总可用配额上限（非正数时回退为 `1`）。 |
| `Unit` | `string?` | `null` | `FormatBytes` 为 `false` 时附加在数值后的单位后缀（例如 `"req"`、`"min"`）。 |
| `FormatBytes` | `bool` | `false` | 为 `true` 时使用 `ArcFormatting.Bytes` 将数值格式化为 `KB`、`MB`、`GB`。 |
| `WarningThreshold` | `double` | `0.75` | 触发警告色调（`Warning`）的利用率阈值（`0..1`）。 |
| `DangerThreshold` | `double` | `0.9` | 触发危险色调（`Danger`）的利用率阈值（`0..1`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/Arc 类名。 |

## 相关组件

- [Progress](/arc/progress)：用于已知总量任务的确定与不确定进度条。
- [Progress ring](/arc/progress-ring)：紧凑空间内的环形进度指示器。
- [Gauge](/arc/gauge)：带阈值区间的 270° 仪表盘刻度表。
- [Metric card](/arc/metric-card)：带趋势与变化量的核心指标卡片。
- [Bar chart](/arc/bar-chart)：横向或纵向对比无上限限制的多组分类数据。

## 源码

- `src/AwA.Arc.Primitives/Progress/UsageMeter.cs`
- NuGet 包：`AwAUI.Arc`
