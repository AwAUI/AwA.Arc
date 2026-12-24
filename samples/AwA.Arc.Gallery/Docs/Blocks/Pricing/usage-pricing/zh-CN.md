---
title: "用量定价"
summary: "双滑块智能套餐推荐区块，根据团队席位与月请求流量自动匹配最适合的方案（Starter、Growth 或 Enterprise），通过 AnimatedCounter 滚动更新月费预估并联动更新行动按钮。"
---

<Demo name="Usage pricing" />

## 何时使用

`UsagePricing` 帮助访客在不翻阅复杂费率表的情况下快速估算“席位 + 流量”混合计费的月度支出。左侧提供团队席位 `Slider`（`1`–`100` 席，默认 `12`）与月请求流量 `Slider`（`0.5M`–`25.0M` 请求，步长 `0.5M`，默认 `2.5M`）以及流量容量 `UsageMeter`；每当任意滑块移动时，区块会自动挑选匹配的最高性价比档位（`Starter` 覆盖 `<= 5` 席且 `<= 1.5M` 流量，`Growth` 覆盖 `<= 30` 席且 `<= 10.0M` 流量，超出则推荐 `Enterprise`），并同步更新套餐名称、说明、包含权益、`AnimatedCounter` 月费估算及行动按钮文案（`"Start Starter free"`、`"Start Growth trial"` 或 `"Talk to Enterprise sales"`）。

- **席位加流量的混合定价页面**：在双栏估算布局（`grid-cols-1 lg:grid-cols-2`）中将人头费与调用量计量结合呈现。
- **自动档位匹配引导**：无需让访客在多列之间自行比对上限，直接以 `"Best fit"` 推荐卡片呈现匹配方案，并在页头徽标中同步展示当前档位名称。
- **报价确认反馈**：点击推荐卡片底部主按钮后，按钮切换为 `"{tierName} quote saved ✓"` 确认状态；再次拖动任意滑块会自动重置为对应新档位的行动按钮。

## 何时不用

- **并排比较多个固定档位**：需要同时展示所有套餐价格与功能对比矩阵时，请使用 [套餐对比](/arc/plan-comparison)。
- **仅按团队席位计价**：价格仅由人数和月付/年付周期决定、不涉及流量计量时，请使用 [定价计算器](/arc/pricing-calculator)。
- **查看已有客户当前周期用量与费用**：账单消费追踪与趋势预测请使用 [用量账单](/arc/usage-billing) 或 [用量预测](/arc/usage-forecast)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<UsagePricing Heading="We'll pick the right plan for your scale"
              Subheading="Adjust seats and monthly request volume to calculate your best-fit tier."
              Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var usagePricing = new UsagePricing
{
    Heading = "按业务规模估算月度费用",
    Subheading = "调节席位数与月请求量，实时匹配最佳订阅方案。",
    Class = "max-w-5xl mx-auto",
};
```

### 结构

- **页头栏**：仪表盘图标、可自定义的 `Heading` 与 `Subheading`，以及展示当前 `tierName` 的强调色 `Badge`。
- **左栏 —— 双滑块与容量计量条**：
  - **团队席位**：带 `"Team seats"` 标签与 `"{seats} seats"` 强调色 `Badge` 的 `Slider`（`Min = 1`、`Max = 100`、`Step = 1`）。
  - **月请求流量**：带 `"Monthly traffic"` 标签与 `"{trafficM}M requests"` 次要 `Badge` 的 `Slider`（`Min = 0.5`、`Max = 25.0`、`Step = 0.5`）。
  - **容量占用条**：`UsageMeter` 展示 `"Traffic capacity utilization"` 相对于 `25.0M` 上限的占比。
- **右栏 —— 最佳匹配推荐卡片**：使用强调色边框与浅底（`border-accent bg-accent-subtle/20 shadow-raised`），包含 `"Best fit"` 圆点 `Badge`、`"Estimated monthly"` 标签、档位名称与描述、`AnimatedCounter` 月度预估总价（`"/ month"`）、特性对勾列表以及全宽行动按钮。

### 组合与外壳属性

`UsagePricing` 使用共享的 `arc-block-card` 外壳包裹内容。通过 `Class` 限制最大宽度或居中对齐，通过 `Rest` 透传 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **滚动估算总额与容量条**：拖动任意 `Slider` 时，`AnimatedCounter` 会平滑滚动到新的月度预估金额，同时 `.arc-block-bar` 沿 `--ease-arc-smooth` 在 320 ms 内过渡 `UsageMeter` 的填充宽度。
- **减弱与关闭模式**：受 `ArcThemeManager.MotionLevel` 控制。`ArcMotionLevel.Reduced` 将容量条与数字滚动收敛为简短透明度渐变；`ArcMotionLevel.Off` 立即应用所有金额、进度条与推荐档位变更。

## 无障碍与键盘

- **键盘控制**：按 `Tab` 可从 `"Team seats"` `Slider` 依次移至 `"Monthly traffic"` `Slider` 与推荐卡片底部的行动按钮。在每个 `Slider` 上按 `Left`/`Right` 或 `Up`/`Down` 可按 `1` 席位或 `0.5M` 请求量精确微调，按 `Home`/`End` 跳至最小或最大值。
- **清晰视觉层级**：当前推荐档位名称同时呈现在页头 `Badge` 与推荐卡片的 `text-2xl` 标题中，并通过 OKLCH 语义令牌保证浅色与深色主题下的对比度。

## API 参考

`UsagePricing` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"We'll pick the right plan for your scale"` | 页头栏展示的主标题。 |
| `Subheading` | `string` | `"Adjust seats and monthly request volume to calculate your best-fit tier."` | 展示在主标题下方的副标题说明。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：带可折叠功能对比矩阵的三档位套餐卡片。
- [定价计算器](/arc/pricing-calculator)：跨三张档位卡片实时计算按席位月费的滑块计算器。
- [用量账单](/arc/usage-billing)：追踪已开通账号当前计量消耗与支出告警的账单区块。
- [用量预测](/arc/usage-forecast)：面向现有订阅的未来用量趋势预测区块。
- [滑块](/arc/slider)：驱动席位数量与月请求流量输入的基础滑块组件。
- [用量仪表](/arc/usage-meter)：展示月度流量容量占比的基础计量条组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/UsagePricing.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
