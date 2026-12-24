---
title: "商品列表工作台"
summary: "面向电商运营与商品陈列的完整目录页面：支持分类/价格/色板/尺码多面筛选、状态标签、网格/列表切换、列表行拖拽排序、批量状态更新与撤销、CSV 导出，以及带 14 天销量图和分尺码库存步进器的滑出式商品检查器。"
---

<Demo name="Product listing" />

## 何时使用

`ProductListing` 是基于单块 60fps `DrawingSurface` 构建的整页 Oakmere 电商商品目录与后台运营工作台。它将商店侧边栏（含 `Online store`、`Instagram`、`TikTok Shop`、`Amazon` 四大销售渠道同步状态与实时在售计数）、状态标签页（`All`、`Active`、`Drafts`、`Low stock`、`Archived`）、多维度筛选器（集合、价格区间、颜色色板、尺码）、`Grid` / `List` 双视图切换、支持弹簧归位的列表拖拽重排、带撤销提示的批量操作、CSV 导出以及右侧滑出式商品检查器无缝融合在一起。

- **多品类目录检索与库存巡检**：按 `Seating`、`Lighting`、`Textiles`、`Tableware`、`Furniture` 分类、颜色、尺码或价格段过滤商品，快速定位低库存或售罄商品并勾选执行批量上架/草稿/归档操作，或调用 `ExportCsv` 导出当前视图。
- **拖拽重排商品展示顺序**：切换至 `Featured` 排序后在画布列表行上直接拖拽即可调整推荐位次，同时在网格卡片上实时切换色板预览与查看销量。
- **零跳页原地编辑 SKU 属性**：点击任意卡片或行即可在右侧滑出式检查器中内联修改名称与售价（`PatchProduct`）、步进调整各尺码库存（`SetProductStock`）、开关销售渠道（`SetProductChannel`），并查看 14 天每日销量柱状图。

## 何时不用

- **单品多仓库存调拨、变体毛利率计算与前台购物袋体验**：请使用 [Product detail](/arc/product-detail)。
- **B2B 客户开票与应收账款追踪**：请使用 [Invoice studio](/arc/invoice-studio)。
- **仅需独立的筛选工具栏或标签组**：可在自定义页面中使用 [Filter toolbar](/arc/filter-toolbar) 与 [Chip group](/arc/chip-group)。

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

<ProductListing StoreName="Oakmere"
                Title="Products"
                DefaultSort="featured"
                DefaultView="grid" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var catalog = new ProductListing
{
    StoreName = "Oakmere",
    Title = "Products",
    DefaultSort = "best-selling",
    DefaultView = "list",
    OnProductChange = product => Console.WriteLine($"Updated {product.Name}: ${product.Price}"),
};
```

### 结构与状态

1. **工作区与销售渠道侧边栏**：切换 `Home`、`Orders`、`Products`、`Inventory`（带低库存实时徽章）、`Customers`、`Discounts` 与 `Analytics`，并在下方按 `Online store`、`Instagram`、`TikTok Shop`、`Amazon` 渠道过滤商品。
2. **页头、状态标签与多面筛选栏**：提供 CSV 导出、`+ Add product` 新建草稿（带撤销）、状态标签页（`All`、`Active`、`Drafts`、`Low stock`、`Archived`）、搜索框、集合/价格/颜色/尺码弹出筛选、排序下拉与 `Grid`/`List` 分段切换。
3. **目录 `DrawingSurface` 画布**：在保留画布上以缓存 `DisplayList` 渲染程序化矢量商品摄影图、颜色圆点切换、划线原价、库存进度条、销售渠道标志、批量复选框与拖拽排序手柄，全程零根组件重建。
4. **浮动批量操作栏与撤销提示**：勾选商品（`SelectedProductIds`）后弹出批量改状态栏（`Active`、`Draft`、`Archived`）；新建、批量修改或编辑操作均触发可撤销通知条（`NoticeText`）。
5. **滑出式商品检查器抽屉**：展示棚拍/场景图切换、内联改名与调价、状态开关、可悬停检视的 14 天销量柱状图、分尺码库存步进器、渠道开关以及操作日志。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 列表拖拽重排、滚动与悬停/选中高亮均在 60fps `DrawingSurface` 中运行并带弹簧归位效果，动画收敛后自动停止帧调度。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放行重排弹簧、检查器滑出与通知条动画，**Reduced** 退化为温和淡入淡出，**Off** 立即到位。

## 无障碍与键盘

- **角色与实时播报**：状态标签与布局开关使用 `aria-current` 与 `aria-pressed`，筛选触发按钮设置 `aria-expanded`；过滤变更、批量选择、新建商品、库存调整与导出 CSV 均通过 `role="status"`、`aria-live="polite"` 播报结果。
- **非纯色区分**：低库存与缺货状态除颜色指示外均附带明确库存数字、状态标签（`Active`、`Draft`、`Archived`）及渠道图标。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 在网格或列表视图中将焦点移动到上一个或下一个商品。 |
| `ArrowUp` / `ArrowDown` | 按行上下移动焦点（网格视图按当前列数步进，列表视图按 `1` 步进）。 |
| `Home` / `End` | 跳至当前可见商品列表的第一项或最后一项。 |
| `Enter` | 为当前聚焦的商品打开右侧滑出式检查器。 |
| `X` | 切换当前聚焦商品的批量选择复选框。 |
| `J` / `K` | 在检查器打开时向前或向后切换查看相邻商品。 |
| `Escape` | 依次取消进行中的行拖拽、清空批量勾选、收起窄屏侧边栏或关闭商品检查器。 |

## API 参考

`ProductListing` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Products"` | 商品目录工作区主标题。 |
| `StoreName` | `string` | `"Oakmere"` | 显示在侧边栏切换器与页头面包屑中的商店名称。 |
| `DefaultSort` | `string` | `"featured"` | 初始排序方式（`"featured"`、`"best-selling"`、`"newest"`、`"stock-asc"`、`"price-asc"` 或 `"price-desc"`）。 |
| `DefaultView` | `string` | `"grid"` | 初始展示布局模式（`"grid"` 或 `"list"`）。 |
| `InitialProducts` | `IReadOnlyList<CatalogProduct>?` | `null` | 可选的自定义商品数据集；为 `null` 时加载默认 14 件 Oakmere 示例商品。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnProductChange` | `Action<CatalogProduct>?` | `null` | 商品名称、价格、状态、库存或渠道变更后触发。 |
| `OnReady` | `Action<ProductListing>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveNav` | `string` | `not extracted` | 只读当前激活的侧边栏栏目或销售渠道 ID。 |
| `ActiveStatusTab` | `string` | `not extracted` | 只读当前激活的状态标签（`"all"`、`"active"`、`"draft"`、`"low"` 或 `"archived"`）。 |
| `ActiveViewMode` | `string` | `not extracted` | 只读当前展示模式（`"grid"` 或 `"list"`）。 |
| `HasActiveFilters` | `bool` | `not extracted` | 只读标志，指示当前是否启用了分类、价格、颜色、尺码或搜索筛选。 |
| `InspectedProductId` | `string?` | `not extracted` | 只读当前在检查器抽屉中打开的商品 ID，未打开时为 `null`。 |
| `IsDraggingRow` | `bool` | `not extracted` | 只读标志，指示当前是否正在拖拽列表行调整顺序。 |
| `IsInspectorOpen` | `bool` | `not extracted` | 只读标志，指示右侧商品检查器抽屉是否打开。 |
| `LastExportCsv` | `string` | `not extracted` | 只读最近一次调用 `ExportCsv` 生成的 CSV 字符串。 |
| `NoticeText` | `string?` | `not extracted` | 只读当前底部通知/撤销条文案，无通知时为 `null`。 |
| `Products` | `IReadOnlyList<CatalogProduct>` | `not extracted` | 只读目录中全部商品集合。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索筛选文本。 |
| `SelectedProductIds` | `IReadOnlyCollection<string>` | `not extracted` | 只读当前勾选用于批量操作的商品 ID 集合。 |
| `ShowSales` | `bool` | `not extracted` | 只读标志，指示卡片与列表行是否显示近 30 天销量数据。 |
| `SortBy` | `string` | `not extracted` | 只读当前排序键。 |
| `VisibleProducts` | `IReadOnlyList<CatalogProduct>` | `not extracted` | 只读经过筛选与排序后当前绘制在画布上的商品列表。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `CatalogProduct`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 商品稳定唯一标识符。 |
| `Name` | `string` | `—` | 显示在卡片、表格行与检查器页头的商品标题。 |
| `Detail` | `string` | `—` | 简短材质或副标题描述（例如 `"Oak and paper cord"`）。 |
| `Price` | `int` | `—` | 当前单价（美元）。 |
| `CompareAt` | `int?` | `null` | 可选的划线原价，打折商品上显示在现价旁。 |
| `ArtKind` | `string` | `—` | 程序化矢量商品插画键（例如 `"lounge-chair"` 或 `"table-lamp"`）。 |
| `Colors` | `IReadOnlyList<string>` | `—` | 对应 `DefaultColors` 的可选颜色 ID 列表（`"oat"`、`"clay"`、`"sage"`、`"charcoal"`、`"chalk"`）。 |
| `Sizes` | `IReadOnlyList<string>` | `—` | 可选尺码列表（`"S"`、`"M"`、`"L"`）。 |
| `Sku` | `string` | `—` | 展示在列表与检查器中的基础 SKU 编码。 |
| `Category` | `string` | `—` | 所属商品集合分类（`"Seating"`、`"Lighting"`、`"Textiles"`、`"Tableware"`、`"Furniture"`）。 |
| `Status` | `string` | `—` | 运营状态（`"active"`、`"draft"` 或 `"archived"`）。 |
| `Stock` | `IReadOnlyDictionary<string, int>` | `—` | 按尺码编码索引的可用库存字典。 |
| `Sold30` | `int` | `—` | 近 30 天累计销量。 |
| `Sales14` | `IReadOnlyList<int>` | `—` | 绘制在检查器柱状图中的近 14 天每日销量数组。 |
| `Channels` | `IReadOnlyList<string>` | `—` | 已上架销售渠道 ID 列表（`"online"`、`"instagram"`、`"tiktok"`、`"amazon"`）。 |
| `Updated` | `string` | `—` | 格式化的最近更新日期文本。 |
| `Badge` | `string?` | `null` | 可选的营销角标文字（例如 `"New"`）。 |
| `Added` | `int` | `—` | 用于 `Newest` 排序的相对上新序号。 |
| `Rank` | `int` | `—` | 用于 `Featured` 默认排序的推荐位次。 |
| `Activity` | `IReadOnlyList<ProductActivityItem>` | `—` | 展示在检查器抽屉中的商品变更历史。 |

### `ProductActivityItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 商品活动日志条目的稳定唯一 ID。 |
| `PersonId` | `string` | `—` | 执行本次操作的人员 ID。 |
| `PersonName` | `string` | `—` | 显示在检查器活动流中的人员姓名。 |
| `Text` | `string` | `—` | 库存、定价或渠道变更说明文案。 |
| `When` | `string` | `—` | 格式化的相对或短日期时间标签。 |

## 相关组件

- [Product detail](/arc/product-detail)：单品多仓 SKU 编辑器与嵌入式前台商店详情页。
- [Invoice studio](/arc/invoice-studio)：多发票开票与应收账款跟踪工作台。
- [Filter toolbar](/arc/filter-toolbar)：可独立复用的多面筛选工具栏。
- [Chip group](/arc/chip-group)：独立使用的交互式筛选标签组组件。

## 源码

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductListing.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
