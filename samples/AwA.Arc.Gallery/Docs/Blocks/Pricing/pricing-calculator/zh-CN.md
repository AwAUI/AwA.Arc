---
title: "定价计算器"
summary: "按席位计费的定价计算器，结合 1–100 团队席位 Slider、月付/年付 BillingToggle、三档方案的实时 AnimatedCounter 月费总额，以及随规模动态切换的 Recommended 推荐徽标。"
---

<Demo name="Pricing calculator" />

## 何时使用

`PricingCalculator` 会在访客拖动团队规模 `Slider`（`1`–`100` 席位，默认 `14`）及切换 `BillingPeriod`（月付或享 8 折的年付）时实时计算各档位月费。当席位数跨越阈值（`1–8` 席位推荐 `Starter`、`9–30` 推荐 `Growth`、`31–100` 推荐 `Enterprise`）时，`"Recommended"` 强调徽标与卡片高亮样式（`border-accent bg-accent-subtle/25 shadow-raised`）会动态切换至最匹配的档位，同时三张卡片中的 `AnimatedCounter` 同步滚动更新月度总价。

- **按席位计费的 SaaS 定价页**：让潜在客户直接拉动人数滑块，立即看到各档位的月度总价（折前单价分别为 `Starter` $18/席、`Growth` $29/席、`Enterprise` $42/席），免去心算成本。
- **动态档位引导与席位上限保护**：三张卡片均展示描边形式的席位单价徽标，最契合当前规模的卡片会在其旁额外显示 `"Recommended"` 圆点徽标。当 `seats` 超出某一档位的 `MaxRecommendedSeats`（`Starter` 为 `8`、`Growth` 为 `30`、`Enterprise` 为 `200`）时，该卡片会降暗为 `opacity-70`、禁用按钮并显示 `"{Tier} (max {N} seats)"`，同时自动清除该档位的已选状态。
- **交互式方案预选**：点击可用方案的 `"Choose {Tier}"` 可将该卡片标记为 `"Selected ✓"`，方便客户在对比估算价格后确认意向方案。

## 何时不用

- **静态功能对比矩阵**：访客主要关注各档位包含哪些功能项时，请使用 [套餐对比](/arc/plan-comparison)。
- **除席位外还依赖用量流量推荐套餐**：需要结合席位数与月请求量自动匹配方案时，请使用 [用量定价](/arc/usage-pricing)。
- **调整现有付费工作区的席位数量**：需要按周期剩余天数折算当日补差价并管理待接受邀请时，请使用 [席位管理](/arc/seat-manager)。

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

<PricingCalculator Heading="Estimate your team's investment"
                   Subheading="Slide your seat count to watch per-tier pricing and the recommended plan update live."
                   Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var calculator = new PricingCalculator
{
    Heading = "估算你的团队方案费用",
    Subheading = "调节席位数与计费周期，实时查看各档位月度总价。",
    Class = "max-w-5xl mx-auto",
};
```

### 结构

- **页头栏**：滑块图标以及可自定义的 `Heading` 和 `Subheading`。
- **控制栏**：左侧为 `"Team seats"` `Slider`（`Min = 1`、`Max = 100`、`Step = 1`）与实时席位徽标；右侧为带 `"Save 20%"` 的 `BillingToggle`。
- **三张套餐卡片（`grid-cols-1 md:grid-cols-3`）**：对应 `Starter`（上限 `8` 席）、`Growth`（上限 `30` 席）与 `Enterprise`（上限 `200` 席）的 `.arc-mkt-card` 卡片。每张卡片均在标题旁展示席位单价描边徽标（`"${perSeat}/seat"`），当前推荐档位额外附加 `"Recommended"` 圆点徽标（`BadgeVariant.Accent`）与主按钮；超出建议上限的卡片会显示 `opacity-70` 并禁用按钮为 `"{Name} (max {MaxRecommendedSeats} seats)"`，若拖动滑块使已选档位超限则自动取消选中。每张卡片均使用 `AnimatedCounter` 配合 `"/ mo ({seats} seats)"` 展示月度总价。

### 组合与外壳属性

`PricingCalculator` 使用共享的 `arc-block-card` 外壳包裹内容。通过 `Class` 限制最大宽度或对齐方式，通过 `Rest` 透传 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **实时滚动总价与卡片高亮过渡**：拖动 `Slider` 或切换 `BillingToggle` 时，三张卡片的 `AnimatedCounter` 同步滚动更新；随着推荐档位切换，`.arc-mkt-card` 在 180–220 ms 内平滑过渡边框、底色与阴影。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`。`ArcMotionLevel.Reduced` 将卡片过渡收敛为 120 ms 透明度渐变；`ArcMotionLevel.Off` 立即应用所有价格、徽标与切换滑块变化。

## 无障碍与键盘

- **键盘操作**：按 `Tab` 可依次聚焦团队席位 `Slider`、`BillingToggle`（通过 `Left` / `Right` 方向键切换月付/年付）以及每张卡片的 `"Choose ..."` 按钮；在 `Slider` 上使用 `Left`/`Right` 或 `Up`/`Down` 按 1 个席位步进，使用 `Home`/`End` 跳至 `1` 或 `100` 席位。
- **非纯颜色推荐标识**：推荐档位同时通过强调色边框、`"Recommended"` 徽标文本与主按钮样式表明推荐状态，并在浅色与深色主题下保持清晰的 OKLCH 对比度。

## API 参考

`PricingCalculator` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Estimate your team's investment"` | 页头栏展示的主标题。 |
| `Subheading` | `string` | `"Slide your seat count to watch per-tier pricing and the recommended plan update live."` | 展示在主标题下方的副标题说明。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：带有可折叠功能对比矩阵的三档位套餐卡片。
- [用量定价](/arc/usage-pricing)：由席位与月请求量滑块自动推荐最佳档位的计算器。
- [席位管理](/arc/seat-manager)：现有工作区席位步进器，支持折算当日差价与待接受邀请管理。
- [购物车抽屉](/arc/cart-drawer)：带侧边抽屉与免运费进度条的多商品购物网格。
- [实时结账](/arc/checkout-live)：包含套餐选择、附加项与收据视图的完整订阅结账流。
- [滑块](/arc/slider)：控制团队席位数的基础滑动条组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/PricingCalculator.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
