---
title: "分页"
summary: "带有上一页/下一页按钮、智能省略号折叠及滑动强调胶囊指示器的页码导航控件。"
---

<Demo name="Default" />

## 何时使用

`Pagination` 用于让用户在按页加载的集合中逐页浏览，例如计费控制台的发票列表、门店后台的订单表或 CRM 的搜索结果。它维护从 1 开始的当前页码（`Page` 或 `DefaultPage`），渲染上一页/下一页按钮与页码窗口，并在跨度较大时自动用省略号折叠中间页码，通过 `PageChanged` 将翻页请求交由应用处理。

- **计费控制台中的发票与账单**：以每页 10 条分页加载数百张发票，在页脚配合页码摘要（如 `第 12 页，共 25 页`）并用受控 `Page` 保持刷新后的位置。
- **后台订单与退换货表格**：在服务端分页查询结果间精确跳转，方便客服或运营定位具体页码。
- **长度受限的搜索结果**：将已知总数的长结果集拆分为可预测的分页请求，避免页面无限拉长。
- **审计日志与事件列表**：当后端返回总记录数时，直观呈现集合边界与首尾页入口。

## 何时不用

- **浏览产品图集或引导卡片幻灯片**：请使用[轮播](/arc/carousel)逐张切换内容。
- **随滚动持续加载的信息流或实时日志**：请在[滚动区域](/arc/scroll-area)内使用[时间轴](/arc/timeline)，避免页码打断阅读流。
- **展示当前页面在层级结构中的位置**：请使用[面包屑](/arc/breadcrumb)。
- **在同一对象的并列视图间切换**：请使用[标签页](/arc/tabs)或[流式标签页](/arc/fluid-tab-control)。
- **选取日期区间或数值范围**：请使用[日期范围选择器](/arc/date-range-picker)或[滑块](/arc/slider)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<Pagination Page="@_page.Value"
            TotalPages="12"
            SiblingCount="1"
            PageChanged="next => _page.Value = next" />

@code {
    readonly State<int> _page = new(3);
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var pagination = new Pagination
{
    Page = currentPage,
    TotalPages = 12,
    SiblingCount = 1,
    PageChanged = next => LoadPage(next),
};
```

### 结构剖析

1. **导航地标**（`role="navigation"`，`data-slot="arc-pagination"`）：`aria-label` 默认为 `"Pagination"`，当同一画面有多个分页控件时可通过 `Rest` 自定义名称。
2. **上一页按钮**（`data-slot="arc-pagination-prev"`）：`36px × 36px`（`size-9`）胶囊按钮，内含 `ArcIcons.ChevronLeft`（`aria-label="Previous page"`），位于第 `1` 页时自动禁用并降至 `40%` 不透明度。
3. **页码按钮**（`data-slot="arc-pagination-page"`）：`min-w-9 h-9` 胶囊按钮，展示从 1 开始的页码。当 `TotalPages > 1` 时始终保留首页 `1` 与末页 `TotalPages`，并在当前页左右各保留 `SiblingCount` 个相邻页。
4. **滑动激活胶囊**（`data-slot="arc-pagination-indicator"`）：通过 `ArcLayoutWatch` 测量激活页按钮位置，在翻页时通过 `SetStyleOverrides` 直接驱动 `733ms`（`--ease-arc-morph`）的强调色胶囊滑动。
5. **智能省略号**（`data-slot="arc-pagination-ellipsis"`）：仅当被跳过的页码跨度大于 1 时渲染 `ArcIcons.Ellipsis`（`aria-hidden="true"`）；若只相隔 1 页，则直接显示该页码数字而非省略号。
6. **下一页按钮**（`data-slot="arc-pagination-next"`）：与上一页按钮对称，内含 `ArcIcons.ChevronRight`（`aria-label="Next page"`），位于末页时禁用。

### 受控与非受控模式

- **受控模式**：同时传入 `Page` 与 `PageChanged`，将页码状态交由视图模型或路由参数维护。筛选条件收窄导致 `TotalPages` 小于当前 `Page` 时，请在外部状态中同步将页码钳制到 `TotalPages`。
- **非受控模式**：设置 `DefaultPage`（自动钳制在 `1` 到 `TotalPages` 之间），需要监听变化时可选绑定 `PageChanged`。

### 窗口与 `SiblingCount`

`TotalPages` 会自动钳制为 `>= 1`，`SiblingCount` 钳制为 `>= 0`。当 `TotalPages <= 1` 时，仅显示第 `1` 页且左右翻页按钮均禁用。增大 `SiblingCount` 可在当前页两侧展开更多相邻页码，同时保留首尾页一键直达。

## 示例

### 边界页与更多相邻页

增大 `SiblingCount`（例如在 20 页数据集中设置 `SiblingCount="2"`），可在当前页两侧展开更多相邻页码，同时保持首页与末页通过省略号一键到达。

<Demo name="Boundary Pages" />

```xml
@using AwA.Arc

<Pagination DefaultPage="8" TotalPages="20" SiblingCount="2" />
```

```csharp
new Pagination
{
    DefaultPage = 8,
    TotalPages = 20,
    SiblingCount = 2,
};
```

## 动效

- **平滑强调胶囊滑动**：组件挂载测量完成后，切换页码会通过 `SetStyleOverrides` 更新胶囊指示器的 `transform` 与 `width`（`733ms`、`--ease-arc-morph`），不会重建指示器元素。
- **按压缩放反馈**：上一页、下一页及页码按钮在按压时应用 `arc-press-96` 微缩放反馈。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放滑动与按压反馈，**Reduced** 减弱空间位移动效，**Off** 立即完成切换。

## 无障碍与键盘

- **地标与按钮名称**：根节点具备 `role="navigation"`（默认 `aria-label="Pagination"`，可通过 `Rest` 覆写为如 `"发票分页"`）；上一页与下一页按钮分别具有 `aria-label="Previous page"` 与 `aria-label="Next page"`。
- **当前页语义**：当前页码按钮设置 `aria-current="page"` 与 `data-active="true"`。
- **隐藏装饰元素**：省略号占位符与滑动背景胶囊均带有 `aria-hidden="true"`，确保辅助技术只朗读可操作的页码与翻页控件。
- **边界禁用**：到达首页或末页时，对应方向按钮设置 `Disabled = true`（`disabled:pointer-events-none disabled:opacity-40`），键盘 Tab 会自动跳过。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在可用的上一页按钮、可见页码按钮与可用的下一页按钮之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的页码或翻页按钮，并触发 `PageChanged`。 |

## API 参考

`Pagination` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Page` | `int?` | `null` | 受控模式下的当前页码（从 1 开始）；需配合 `PageChanged` 使用。 |
| `DefaultPage` | `int` | `1` | 非受控模式下的初始页码（自动钳制在 `1` 至 `TotalPages` 之间）。 |
| `PageChanged` | `Action<int>?` | `null` | 选择不同页码时触发的回调，传入新的页码整数。 |
| `TotalPages` | `int` | `1` | 总页数（自动钳制为 `>= 1`）。 |
| `SiblingCount` | `int` | `1` | 当前页左右两侧显示的相邻页码数量，超出部分以省略号折叠。 |
| `Class` | `string?` | `null` | 合并到根导航元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性（如自定义 `aria-label`）。 |

## 相关组件

- [表格](/arc/table)：常在页脚搭配 `Pagination` 使用的结构化数据表格。
- [数据网格](/arc/data-grid)：面向大规模数据集的高密度网格视图。
- [标签页](/arc/tabs)：用于同一对象的并列视图切换，而非集合翻页。
- [面包屑](/arc/breadcrumb)：用于展示页面在多级路径中的位置。
- [轮播](/arc/carousel)：逐张横向切换媒体与卡片的浏览组件。

## 源码

- `src/AwA.Arc.Primitives/Navigation/Pagination.cs`
- NuGet 包：`AwAUI.Arc`
