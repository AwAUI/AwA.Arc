---
title: "商品详情工作台"
summary: "集商户后台管理与前台商店详情页于一体的全功能工作台：包含概览媒体编辑、多仓库存与调拨入库、7/30/90 天销售趋势画布、右侧 SKU 变体价格与利润编辑器，以及带色板尺码切换、灯箱画廊、星级评价分布与购物袋抽屉的嵌入式前台 PDP。"
---

<Demo name="Product detail" />

## 何时使用

`ProductDetail` 是一个融合了商户后台编辑器与客户前台商店详情页（Storefront PDP）的整页 Fernhill 商品工作台（默认围绕 `Arch ceramic lamp` 构建）。商户侧涵盖 `Overview`、`Inventory`、`Analytics` 与停靠式 `Variant Editor` 面板，前台侧直接嵌入同一套颜色与尺码矩阵（`Clay`、`Oat`、`Charcoal` × `Small`、`Large`）；在后台调整售价、切换库存追踪或签收入库调拨单 `T-0193`，前台可售库存、缺货状态与购物袋小计会即时同步更新。

- **电商商品主数据与多仓库存运营**：集中管理商品标题、状态（`Active`、`Draft`、`Archived`）、画廊图片、销售渠道（`Online`、`Instagram`、`TikTok`、`Amazon`）、单品成本利润率（`ShowCost`），以及多个履约点（`Porto studio`、`Brooklyn warehouse`）的可用库存。
- **前后台同屏预览与验收**：切至 `Storefront` 标签（支持 `Desktop`/`Mobile` 视口切换），实时测试材质色板切换、低库存/售罄提示、可滑动摄影画廊与放大灯箱、心愿单收藏、到货提醒、星级评价筛选与滑出式购物袋抽屉。
- **单品经营数据分析**：在 60fps `DrawingSurface` 上按 `7`/`30`/`90` 天查看每日 `Revenue`、`Units` 与 `Views` 柱状图，并结合流量来源与近期订单进行复盘。

## 何时不用

- **浏览与筛选整个商品目录、执行批量改价/改状态**：请改用 [Product listing](/arc/product-listing)。
- **仅需独立的多图切换画廊**：无库存与价格编辑需求时请使用 [Product gallery](/arc/product-gallery) 或 [Carousel](/arc/carousel)。
- **仅需独立购物袋抽屉**：自行构建商店页面时可直接组合 [Cart drawer](/arc/cart-drawer)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Commerce 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ProductDetail Brand="Fernhill"
               ProductName="Arch ceramic lamp"
               Price="180"
               DefaultFinish="clay"
               DefaultSize="small"
               DefaultView="overview"
               MaxQuantity="9" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var productDetail = new ProductDetail
{
    Brand = "Fernhill",
    ProductName = "Arch ceramic lamp",
    Price = 180,
    DefaultFinish = "oat",
    DefaultSize = "large",
    DefaultView = "storefront",
    OnReady = pd =>
    {
        pd.SetView("overview");
    },
};
```

### 结构与状态

1. **商店侧边栏与脏状态页头**：列出最近编辑目录（`Recently edited`），追踪未保存修改次数（`IsDirty`、`DirtyChangeCount`）并提供 `Save`（`Cmd+S`/`Ctrl+S`）与 `Discard`，顶部标签切换 `Overview`、`Inventory`、`Analytics` 与 `Storefront`。
2. **概览与右侧 SKU 变体编辑器**：支持修改 `DraftName`、`DraftSummary`、`DraftStatus`、`DraftTags`、`DraftChannels` 及画廊照片；停靠右侧面板提供售价、划线价、成本利润率、分仓库存步进器、`Track`/`Oversell` 开关、SKU/条码及 30 天变体销量微图。
3. **库存调拨与分析 `DrawingSurface`**：可一键签收在途调拨单 `T-0193`（`TransferReceived`）并查看库存变更审计；`Analytics` 视图绘制支持悬停检视的 `Revenue`/`Units`/`Views` 柱状图、流量渠道分布（`DefaultTrafficSources`）与最近订单表。
4. **嵌入式前台商品详情页（Storefront PDP）**：完整呈现色板（`DefaultFinishes`）、带库存限制的尺码选择器（`DefaultSizes`）、带灯箱放大的图片轮播（`IsLightboxOpen`）、受限于 `MaxQuantity` 与可用库存的数量步进器、心愿单按钮（`IsWishlisted`）、可折叠详情手风琴、按星级筛选的买家评价（`ReviewStarFilter`、`ReviewSort`）以及滑出式购物袋抽屉（`BagItems`、`BagSubtotal`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 画廊切换、悬停高亮与分析柱状图在 60fps `DrawingSurface` 中平滑插值渲染，交互停止后立即关闭帧调度以保证零空转消耗。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放轮播滑移、抽屉与柱状图过渡，**Reduced** 改为温和淡入淡出，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：图片灯箱与购物袋抽屉具备 `dialog` 语义，开关、折叠面板与选择器设置 `aria-checked`、`aria-expanded`、`aria-pressed` 与 `aria-selected`；切换变体、保存修改、加入购物袋与收藏操作均通过 `role="status"`、`aria-live="polite"` 实时播报。
- **非纯色提示**：缺货尺码同时加删除线并显示 `"Out of stock"` 文字提示，颜色样本附带完整材质名称（`Clay`、`Oat`、`Charcoal`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Cmd+S` / `Ctrl+S` | 保存当前未提交的商户后台修改（清零 `DirtyChangeCount`）。 |
| `ArrowLeft` / `ArrowRight` | 在 `Storefront` 视图或灯箱打开时左右切换商品摄影图片。 |
| `J` / `K` | 在后台视图（`Overview`、`Inventory`、`Analytics`）中上/下切换编辑的 SKU 变体。 |
| `Escape` | 依次关闭照片灯箱、购物袋抽屉、窄屏变体/侧边栏抽屉或提示条。 |

## API 参考

`ProductDetail` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Brand` | `string` | `"Fernhill"` | 显示在页头与侧边栏中的品牌/商店名称。 |
| `ProductName` | `string` | `"Arch ceramic lamp"` | 加载到后台草稿编辑器与前台详情页的初始商品标题。 |
| `Price` | `double` | `180` | 默认小号规格的基础售价。 |
| `CompareAtPrice` | `double` | `0` | 可选的对比原价，大于 `Price` 时显示为删除线原价。 |
| `DefaultFinish` | `string` | `"clay"` | 初始选中的材质/颜色 ID（`"clay"`、`"oat"` 或 `"charcoal"`）。 |
| `DefaultSize` | `string` | `"small"` | 初始选中的尺码 ID（`"small"` 或 `"large"`）。 |
| `DefaultView` | `string` | `"overview"` | 初始激活的商品工作区标签页（`"overview"`、`"inventory"`、`"analytics"` 或 `"storefront"`）。 |
| `MaxQuantity` | `int` | `9` | 前台单次加入购物袋允许的最大数量上限。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<ProductDetail>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveNav` | `string` | `not extracted` | 只读侧边栏当前激活导航项 ID。 |
| `ActiveOverviewPhotoId` | `string` | `not extracted` | 只读 Overview 媒体网格中当前高亮的照片 ID。 |
| `ActiveView` | `string` | `not extracted` | 只读当前激活的商品标签页。 |
| `Activity` | `IReadOnlyList<ProductActivityRecord>` | `not extracted` | 只读商品与库存操作审计历史记录列表。 |
| `AnalyticsMetric` | `string` | `not extracted` | 只读分析柱状图当前绘制的指标（`"revenue"`、`"units"` 或 `"views"`）。 |
| `AnalyticsRangeDays` | `int` | `not extracted` | 只读分析视图统计天数窗口（`7`、`30` 或 `90`）。 |
| `BagItemCount` | `int` | `not extracted` | 只读当前前台购物袋内的商品总件数。 |
| `BagItems` | `IReadOnlyList<StorefrontBagItem>` | `not extracted` | 只读当前前台购物袋中的商品条目列表。 |
| `BagSubtotal` | `int` | `not extracted` | 只读购物袋内商品小计金额。 |
| `DirtyChangeCount` | `int` | `not extracted` | 只读尚未保存的商户后台修改次数。 |
| `DraftChannels` | `IReadOnlyList<string>` | `not extracted` | 只读当前已启用的销售渠道 ID 列表（`"online"`、`"instagram"`、`"tiktok"`、`"amazon"`）。 |
| `DraftImages` | `IReadOnlyList<ProductPhotoSpec>` | `not extracted` | 只读当前商品草稿有序图片列表。 |
| `DraftName` | `string` | `not extracted` | 只读当前草稿商品名称。 |
| `DraftStatus` | `string` | `not extracted` | 只读当前草稿发布状态（`"active"`、`"draft"` 或 `"archived"`）。 |
| `DraftSummary` | `string` | `not extracted` | 只读当前草稿商品简介文案。 |
| `DraftTags` | `IReadOnlyList<string>` | `not extracted` | 只读商品标签集合。 |
| `HoveredAnalyticsBarIndex` | `int?` | `not extracted` | 只读分析柱状图中当前悬停的日期柱索引，无悬停时为 `null`。 |
| `IsBagOpen` | `bool` | `not extracted` | 只读标志，指示前台购物袋抽屉是否处于打开状态。 |
| `IsDirty` | `bool` | `not extracted` | 只读标志，指示是否存在未保存的后台修改。 |
| `IsLightboxOpen` | `bool` | `not extracted` | 只读标志，指示摄影放大灯箱是否打开。 |
| `IsWishlisted` | `bool` | `not extracted` | 只读标志，指示当前商品是否已加入心愿单。 |
| `LowOrOutVariantCount` | `int` | `not extracted` | 只读处于低库存或零库存状态的 `finish:size` 变体数量。 |
| `ReviewSort` | `string` | `not extracted` | 只读买家评价排序方式（`"helpful"`、`"newest"` 或 `"highest"`）。 |
| `ReviewStarFilter` | `int?` | `not extracted` | 只读当前星级过滤值（`1`–`5`），查看全部时为 `null`。 |
| `SelectedVariantKey` | `string` | `not extracted` | 只读右侧变体编辑器当前选中的 `finish:size` 键（例如 `"clay:small"`）。 |
| `ShowCost` | `bool` | `not extracted` | 只读标志，指示是否在变体编辑器中显示成本与毛利率。 |
| `StorefrontDevice` | `string` | `not extracted` | 只读前台预览设备模式（`"desktop"` 或 `"mobile"`）。 |
| `StorefrontFinishId` | `string` | `not extracted` | 只读前台详情页当前选中的颜色 ID。 |
| `StorefrontQuantity` | `int` | `not extracted` | 只读前台详情页步进器中的加购数量。 |
| `StorefrontSizeId` | `string` | `not extracted` | 只读前台详情页当前选中的尺码 ID。 |
| `StorefrontSlideIndex` | `int` | `not extracted` | 只读前台轮播当前展示的图片索引。 |
| `ToastMessage` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `TotalAvailable` | `int` | `not extracted` | 只读所有变体与仓库的可用库存总和。 |
| `TotalCommitted` | `int` | `not extracted` | 只读已锁定于待发货订单的库存总和。 |
| `TotalIncoming` | `int` | `not extracted` | 只读待入库调拨单的在途库存总和。 |
| `TotalOnHand` | `int` | `not extracted` | 只读所有仓库的实物在手库存总和。 |
| `TransferReceived` | `bool` | `not extracted` | 只读标志，指示在途调拨单 `T-0193` 是否已确认收货。 |
| `UpdatedLabel` | `string` | `not extracted` | 只读最近一次保存或更新的时间标签。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `ProductActivityRecord`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 商品或库存审计记录稳定唯一 ID。 |
| `PersonId` | `string` | `—` | 执行该操作的团队成员标识。 |
| `Text` | `string` | `—` | 描述调价、库存变更、加图或渠道上架的摘要文案。 |
| `When` | `string` | `—` | 展示在活动流中的时间戳文本。 |

### `ProductPhotoSpec`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 对应程序化矢量摄影资产的图片键。 |
| `Alt` | `string` | `—` | 用于无障碍读屏的摄影场景替代描述文本。 |

### `StorefrontBagItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `VariantKey` | `string` | `—` | 组合变体键 `finish:size`（例如 `"clay:small"`）。 |
| `ProductName` | `string` | `—` | 展示在购物袋抽屉中的商品名称。 |
| `FinishName` | `string` | `—` | 所选材质/颜色显示名称（例如 `"Clay"`）。 |
| `SizeName` | `string` | `—` | 所选尺码显示名称（例如 `"Small"`）。 |
| `SwatchHex` | `string` | `—` | 变体色板十六进制颜色值。 |
| `ImageId` | `string` | `—` | 显示在购物袋明细旁的缩略图 ID。 |
| `UnitPrice` | `int` | `—` | 该变体的单价（美元）。 |
| `Quantity` | `int` | `—` | 加入购物袋的购买数量。 |

## 相关组件

- [Product listing](/arc/product-listing)：支持多面筛选与批量操作的电商商品列表工作台。
- [Invoice studio](/arc/invoice-studio)：多发票开票编辑器与应收账款跟踪工作台。
- [Product gallery](/arc/product-gallery)：独立使用的多图缩略图商品画廊。
- [Cart drawer](/arc/cart-drawer)：滑出式购物车抽屉区块。

## 源码

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductDetail.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
