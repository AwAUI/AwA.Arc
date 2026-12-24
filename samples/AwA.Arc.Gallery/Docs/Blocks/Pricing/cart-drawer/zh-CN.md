---
title: "购物车抽屉"
summary: "商品目录网格与可展开侧边购物车面板组合区块，支持滚动件数与小计计数器、行内数量步进器、免运费进度条及即时结账确认状态。"
---

<Demo name="Cart drawer" />

## 何时使用

`CartDrawer` 在单个商店区块中将响应式商品目录网格与可收起的购物车面板结合在一起。点击商品卡片加入购物车时，会自动展开右侧购物车面板，累加页头购物车徽标与 `AnimatedCounter` 件数、推进免运费进度条（`BlockParts.ProgressBar`），并实时滚动更新小计金额，随后切换为已下单确认状态。

- **多商品店铺列表**：让用户浏览 `Catalog` 中的 `CartCatalogItem` 商品卡片、多次添加数量，并同屏核对各商品行金额与小计。
- **免运费门槛激励**：当 `FreeShippingThreshold` 大于 0 时，购物车面板实时计算距免邮还差的金额；一旦 `subtotal >= FreeShippingThreshold`，进度条与文案自动切换为绿色成功状态（`--arc-success`）。
- **页内侧边购物车**：通过页头的 `"Open cart"` / `"Hide cart"` 按钮随时切换购物车面板显隐，在大屏（`lg:flex-row`）下与商品网格并排展示。

## 何时不用

- **仅需展示单品订单摘要与优惠码**：数量固定且重点在优惠码校验与税费拆解时，请使用 [结账摘要](/arc/checkout-summary)。
- **需要选择订阅套餐、计费周期与附加项**：SaaS 订阅结账流程请使用 [实时结账](/arc/checkout-live)。
- **通用的非电商侧边浮层**：需要承载任意自定义内容的窗口级侧边抽屉时，请使用 [抽屉](/arc/drawer)。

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

<CartDrawer FreeShippingThreshold="150"
            Catalog="@_storeItems"
            Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var store = new CartDrawer
{
    FreeShippingThreshold = 200.0,
    Catalog =
    [
        new("k1", "Arc Mechanical Keycap Set", "Hardware", 68, "Bestseller"),
        new("k2", "Studio Desk Mat", "Workspace", 42, "In stock"),
        new("k3", "CNC Aluminum Rotary Dial", "Hardware", 125, "Limited"),
        new("k4", "Typography Specimen Book", "Print", 34, "New"),
    ],
};
```

### 结构

- **页头栏**：包含包裹图标、`"Arc Studio Store"` 标题、副标题，以及带总件数 `Badge` 的 `"Hide cart"` / `"Open cart"` 切换按钮。
- **商品目录网格**：`grid-cols-1 sm:grid-cols-2` 响应式卡片网格（`.arc-mkt-card`）。每张卡片展示分类与状态徽标、商品名称、等宽对齐的价格，以及全宽按钮（`"Add to cart"`，加入后变为 `"Add another (N)"`）。
- **购物车面板（`w-full lg:w-80`）**：窄屏时堆叠于网格下方，`lg` 及以上断点并排停靠在右侧。包含 `"Your cart"` 标题与 `AnimatedCounter`（`Suffix = " items"`）、免运费进度卡片、带 `-` / `+` 数量步进器的商品行、滚动小计 `AnimatedCounter`，以及 `"Checkout now"` 按钮（空车时禁用）或 `"Order placed! Receipt emailed."` 确认横幅。

### 组合与外壳属性

`CartDrawer` 使用共享的 `arc-block-card` 外壳。通过 `Class` 控制容器宽度或外边距，通过 `Rest` 向根容器透传 `id` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **滚动计数与免邮进度条**：件数与小计 `AnimatedCounter` 在变动时平滑滚动数字，`.arc-block-bar` 沿 `--ease-arc-smooth` 在 320 ms 内过渡进度条宽度，`.arc-mkt-card` 在 180–220 ms 内过渡边框与阴影。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`（`ArcMotionLevel.Reduced` 将卡片与进度条位移收敛为 120 ms 透明度渐变；`ArcMotionLevel.Off` 立即应用所有数值、宽度与卡片状态变化）。

## 无障碍与键盘

- **实时购物车播报**：加入商品、增减数量及完成结账均会向 `BlockAnnouncer` 发送状态播报（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **键盘导航**：按 `Tab` 可依次聚焦页头购物车切换按钮、各商品卡片的添加按钮、购物车面板内每行的 `-` / `+` 步进按钮以及 `"Checkout now"` 按钮。
- **禁用状态与图标控件**：`totalItems == 0` 时 `"Checkout now"` 处于明确禁用态，步进按钮内的加减图标通过 `BlockParts.Glyph` 设置了 `aria-hidden="true"`。

## API 参考

`CartDrawer` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FreeShippingThreshold` | `double` | `150` | 触发免运费进度条达成状态的订单小计门槛金额。 |
| `Catalog` | `IReadOnlyList<CartCatalogItem>?` | `null` | 自定义商品目录；为 `null` 或空集合时回退为内置的 4 件默认商品。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `CartCatalogItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于在购物车字典中追踪数量的唯一商品标识符。 |
| `Name` | `string` | `—` | 显示在商品卡片与购物车行中的商品名称。 |
| `Category` | `string` | `—` | 渲染在卡片描边徽标中的商品分类名称。 |
| `Price` | `double` | `—` | 用于计算行金额与购物车小计的商品单价。 |
| `BadgeText` | `string` | `—` | 展示在分类旁的亮点标签文本（如 `"Bestseller"`、`"New"`）。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：支持月付/年付切换与功能对比矩阵的多档位套餐卡片。
- [定价计算器](/arc/pricing-calculator)：带席位滑块与动态推荐徽标的按席位计费卡片。
- [用量定价](/arc/usage-pricing)：由席位与月流量滑块自动匹配推荐套餐与预估月费的计算器。
- [结账摘要](/arc/checkout-summary)：支持优惠码（`SAVE20` / `ARC10`）、税费明细与支付状态切换的订单摘要。
- [实时结账](/arc/checkout-live)：包含附加项、账单信息与收据视图的完整订阅结账流程。
- [抽屉](/arc/drawer)：适用于非购物车场景的窗口级侧边滑动面板基础组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CartDrawer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
