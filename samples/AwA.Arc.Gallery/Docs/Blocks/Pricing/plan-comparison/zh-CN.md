---
title: "套餐对比"
summary: "三档 SaaS 订阅套餐卡片（Starter、高亮 Pro、Enterprise），搭配月付/年付 BillingToggle 开关、AnimatedCounter 滚动席位单价，以及可折叠的功能对比矩阵。"
---

<Demo name="Plan comparison" />

## 何时使用

`PlanComparison` 将三个订阅档位（`Starter`、`Pro` 与 `Enterprise`）并排呈现在可折叠功能对比矩阵上方。切换页头的 `BillingToggle`（月付或享 8 折的年付 `"Save 20%"`）时，每张卡片的席位单价都会通过 `AnimatedCounter` 平滑滚动更新；点击卡片按钮会标记当前所选方案（`"Selected · {Name}"`），点击 `"Hide matrix"` / `"Expand matrix"` 可折叠或展开下方的 12 列能力对比矩阵。

- **固定档位的产品定价页**：在响应式三栏网格（`grid-cols-1 md:grid-cols-3`）中并排呈现 `Starter`（$24/月 或 $19/年均月价）、`Pro`（$79/月 或 $64/年均月价，带 `"Most popular"` 高亮徽标）与 `Enterprise`（$240/月 或 $192/年均月价）。
- **月付与年付优惠对比**：切换 `BillingPeriod` 即可实时联动所有卡片的 `AnimatedCounter` 价格读数。
- **卡片摘要与细节矩阵分层**：每张套餐卡片保持 4 条核心亮点，将更细粒度的能力对比（如 `NativeAOT & trim-safe packages`、`Support SLA` 等）收进可折叠矩阵中。

## 何时不用

- **价格随团队席位数动态变化**：需要用户拖动席位滑块查看团队总价并自动高亮推荐档位时，请使用 [定价计算器](/arc/pricing-calculator)。
- **需同时按席位与请求流量推荐套餐**：需要双滑块驱动方案推荐与预估月费时，请使用 [用量定价](/arc/usage-pricing)。
- **订阅降级或取消挽留流程**：需要收集取消原因并提供挽留方案时，请使用 [取消流程](/arc/cancel-flow)。
- **仅需独立的计费周期切换器**：只需要月付/年付胶囊开关本身时，请使用 [计费周期切换](/arc/billing-toggle)。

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

<PlanComparison Heading="Simple, predictable pricing"
                Subheading="Switch between monthly and annual billing to compare per-seat savings."
                Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var plans = new PlanComparison
{
    Heading = "选择适合团队的订阅方案",
    Subheading = "所有档位均包含语义化 OKLCH 主题与完整键盘无障碍支持。",
    Class = "max-w-5xl mx-auto",
};
```

### 结构

- **页头栏**：美元图标、可自定义的 `Heading` 与 `Subheading`，以及右侧带 `"Save 20%"` 徽标的 `BillingToggle`。
- **套餐卡片（`grid-cols-1 md:grid-cols-3`）**：三张 `.arc-mkt-card` 档位卡片（`Starter`、`Pro`、`Enterprise`）。`Pro` 默认使用 `border-accent`、`bg-accent-subtle/20`、`shadow-raised` 与强调色 `"Most popular"` 徽标。每张卡片包含 `AnimatedCounter` 价格（`"/ seat / mo"`）、带对勾的特性列表以及全宽选择按钮。
- **矩阵切换栏**：`"Feature comparison"` 标题与带上下箭头图标的幽灵样式 `"Hide matrix"` / `"Expand matrix"` 按钮。
- **能力对比矩阵**：12 列网格表格（`col-span-6` 能力名称，各档位占 `col-span-2`），其中 `Pro` 列以 `text-accent` 突出显示。

### 组合与外壳属性

`PlanComparison` 使用共享的 `arc-block-card` 外壳包裹内容。通过 `Class` 控制容器最大宽度或外边距，通过 `Rest` 透传 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **价格滚动与切换滑块**：切换 `Monthly` 与 `Annual` 时，`BillingToggle` 胶囊滑块沿 Arc 弹簧曲线滑动，各档位的 `AnimatedCounter` 平滑滚动到折算后的席位单价；`.arc-mkt-card` 在 180 ms 内过渡边框与背景色。
- **减弱与关闭模式**：受 `ArcThemeManager.MotionLevel` 控制。`ArcMotionLevel.Reduced` 将卡片过渡收敛为 120 ms 透明度渐变；`ArcMotionLevel.Off` 立即应用价格数字、滑块位置与矩阵展开/折叠状态。

## 无障碍与键盘

- **键盘导航**：按 `Tab` 可从页头 `BillingToggle`（支持 `Left` / `Right` 方向键切换 `Monthly` 与 `Annual`）依次移至三张套餐卡片的选择按钮（按 `Enter` 或 `Space` 选中），再到下方的 `"Hide matrix"` / `"Expand matrix"` 切换按钮。
- **语义对比度与装饰图标**：对勾与折叠箭头图标均设置了 `aria-hidden="true"`，强调色列与正文文本采用 OKLCH 语义令牌以保证浅色与深色模式下的清晰对比度。

## API 参考

`PlanComparison` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Simple, predictable pricing"` | 页头栏展示的主标题。 |
| `Subheading` | `string` | `"Switch between monthly and annual billing to compare per-seat savings."` | 展示在主标题下方的副标题说明。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [定价计算器](/arc/pricing-calculator)：带团队席位滑块与动态推荐徽标的费用估算卡片。
- [用量定价](/arc/usage-pricing)：由席位与月流量滑块自动匹配推荐档位的计算器。
- [购物车抽屉](/arc/cart-drawer)：带侧边抽屉与免运费进度条的多商品购物网格。
- [结账摘要](/arc/checkout-summary)：支持优惠码、税费明细与支付状态流转的订单摘要。
- [实时结账](/arc/checkout-live)：包含套餐选择、附加项与收据视图的完整订阅结账流。
- [计费周期切换](/arc/billing-toggle)：嵌入在页头的月付/年付胶囊开关基础组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/PlanComparison.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
