---
title: "矩形树图"
summary: "方形化层级矩形树图，支持单弹簧仿射缩放下钻、面包屑导航轨迹、5 阶 OKLab 着色与原地指标形变。"
---

<Demo name="Revenue by region" />

## 何时使用

`Treemap` 基于 Bruls–Huizing–van Wijk 方形化算法以嵌套矩形展示层级构成数据。矩形面积代表节点 `Value`，可选第二指标（`ColorLabel` + `ColorValue`）驱动 5 阶 OKLab 色彩深浅变化，点击或按 `Enter` 可平滑仿射下钻到任意顶层分支，并通过顶部面包屑随时返回上级。

- **按地区、国家与套餐拆分的营收树**：用面积映射营收或席位数，用颜色深浅映射同比增长率；保持 `TreemapNode.Id` 稳定时，在 `"Revenue ($K)"` 与 `"Seats"` 指标间切换会使每个色块原地平滑缩放形变。
- **文件夹存储占用分布**：不传 `ColorLabel` 直接传入扁平顶层 `Items`（`"One-level flat items"`），或通过 `FocusedNodeId` 下钻到子目录。
- **季度财务增长评审**：在固定色域（`ColorDomainMinimum` / `ColorDomainMaximum`）上同时呈现正负增长（`-2%` 至 `+44%`），窄小色块隐藏内部文字但仍可通过悬浮表格提示卡精确读数。
- **云成本或故障归因**：将数十项子服务归类到不超过 4 个顶层分支下，使 `Series1–4` 分支色相保持清晰可辨。

## 何时不用

- **数值接近且需要精确比较大小**：人眼对长度的比较远比矩形面积准确，请使用[柱状图](/arc/bar-chart)。
- **只有 2 至 6 个扁平部分构成单一整体**：请使用[环形图](/arc/donut-chart)或[分段条形图](/arc/split-bar)。
- **展示指标沿时间轴的连续变化**：请使用[折线图](/arc/line-chart)或[河流图](/arc/streamgraph)。
- **图表之外的独立页面路径导航**：请使用[面包屑](/arc/breadcrumb)。
- **需要逐行检索或排序数千个节点**：请使用[树形视图](/arc/tree-view)或[数据网格](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次主题令牌与图表控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<Treemap Label="Revenue ($K)"
         ColorLabel="YoY growth (%)"
         PlotHeight="360"
         Root="@_root"
         FocusedNodeId="@_focusedId.Value"
         ValueFormatter="@(v => $"${v:#,##0}K")"
         ColorFormatter="@(g => $"{(g >= 0 ? "+" : "")}{g:0}%")"
         OnFocusedNodeChanged="@((id, node) => _focusedId.Value = id == "all" ? null : id)" />

@code {
    readonly TreemapNode _root = TreemapDemo.BuildRevenueByRegionTree(seats: false);
    readonly State<string?> _focusedId = new(null);
}
```

### C# 代码用法

```csharp
var treemap = new Treemap
{
    Label = "Storage",
    PlotHeight = 300,
    Items =
    [
        new TreemapNode("video", "Video", 112),
        new TreemapNode("apps", "Applications", 64),
        new TreemapNode("photos", "Photos", 48),
        new TreemapNode("music", "Music", 26),
        new TreemapNode("docs", "Documents", 12),
    ],
};
```

## 示例

### 一级扁平条目

未设置 `ColorLabel` 时，所有叶子节点以统一的 34% OKLab 比例混入 `Surface` 绘制；前四个条目依次取 `Series1–4` 颜色，第五、六个保持中性色而不重复色相。

<Demo name="One-level flat items" />

### 2026 年第二季度财务评审

二级季度评审树图，面积代表营收（`$K`），色阶代表同比增长（`%`）。负增长（如 `United Kingdom, −2%`）落在色阶浅端清晰可辨；过窄区块自动隐藏内联标签，但仍可通过悬浮提示卡完整检视。

<Demo name="Q2 2026 finance review" />

## 结构与状态

`Treemap` 基于保留式 `DrawingSurface` 绘制，缩放与悬停期间零 DOM 重建：

1. **面包屑导航栏**：显示从根节点（`Label` 或 `Root.Label`）到 `FocusedNodeId` 的完整路径及右侧滚动总计；点击任意上级面包屑即可平滑缩放返回。
2. **矩形舞台区**（`PlotHeight` / `Height` 默认 420 px、`StageRadius` 默认 12 px）：圆角裁剪舞台内按方形化布局排列所有嵌套矩形（间隔 2 px，父分支保留 22 px 标题条与 3 px 内边距）。
3. **对比度自适应标签**：仅当矩形尺寸足以容纳文字时显示节点名与格式化数值；更小矩形省略内联文字，但悬浮提示卡仍完整展示父级路径、数值与占比。
4. **5 阶 OKLab 色阶图例**（`ColorLabel`、`ShowLegend`）：当启用着色通道时，在舞台下方 `FigureGap`（12 px）处显示指标名称与 5 档色阶停靠条。

### 数据输入与树语义

可通过 `Root`（`TreemapNode`）传入完整树结构，或通过 `Items` 传入扁平顶层节点列表（自动包裹在以 `Label` 命名的合成根节点下）。分支节点的 `Value` 自动由其下所有正值叶子节点累加得到，`ColorValue` 自动按面积加权平均计算。跨指标切换时请保持 `TreemapNode.Id` 唯一且稳定，以便色块原地平滑形变。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateReveal = true` 时，色块按面积从大到小在 0.9 秒内波浪渐现。
- **下钻放大与返回**：点击色块或按 `Enter` 时，通过 0.62 秒单弹簧仿射变换放大选中分支，同级分支飞出视口、子节点在内部顺滑展开。
- **指标与数据形变**：在营收与席位等不同度量间切换时，每个色块的位置、面积与 OKLab 颜色原地平滑形变，面包屑总计同步滚动。
- **悬停聚光与提示框**：悬停时柔和淡化其余同级色块，表格风格提示框沿灵敏弹簧滑移跟随。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放入场波浪、0.62 秒仿射缩放与物理弹簧；**Reduced** 与 **Off** 立即跳转至目标色块位置与面包屑层级。

## 无障碍与键盘

- 舞台区暴露 `aria-live="polite"` 与操作指引 `aria-label`（提示使用方向键移动、`Enter` 放大、`Escape` 缩小）；面包屑栏作为导航地标，当前层级标记 `aria-current="page"`，分隔符标记 `aria-hidden="true"`。
- 颜色深浅始终与悬浮提示及实时朗读中的具体数值相伴，确保不单纯依赖颜色区分大小或涨跌。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在色块舞台与面包屑导航栏之间移动焦点。 |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 在舞台上：向对应方向移动至最近的矩形色块。在面包屑栏：在各级路径间左右切换。 |
| `Home` / `End` | 跳至第一个或最后一个色块（或在面包屑中跳至根节点与当前层级）。 |
| `Enter` / `Space` | 在舞台上：下钻进入当前聚焦分支（触发 `OnFocusedNodeChanged`）。在面包屑栏：缩放返回至选中的面包屑层级。 |
| `Escape` / `Backspace` | 返回上一级树节点（在根节点时清除聚焦）。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应容器宽度；窄小色块内的文字自动裁剪或隐藏，同时完整信息仍保留在悬浮提示框与无障碍播报中。
- **性能**：Bruls–Huizing–van Wijk 方形化布局仅在 `Root`/`Items`、`FocusedNodeId` 或容器尺寸变化时重算，仿射缩放与悬停淡化全程在 `DrawingSurface.PaintSurface` 内以 60 fps 运行且零 DOM 重建。

## API 参考

`Treemap` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | 为 true 时首次挂载播放 0.9 秒由大到小的波浪渐现动画。 |
| `ColorDomainMaximum` | `double` | `NaN` | 着色值域的可选显式上限（`NaN` 表示由叶子节点自动推导）。 |
| `ColorDomainMinimum` | `double` | `NaN` | 着色值域的可选显式下限（`NaN` 表示由叶子节点自动推导）。 |
| `ColorLabel` | `string?` | `null` | 启用 5 阶 OKLab 着色通道并在舞台下方显示色阶图例。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data yet"` | 当树中没有正值叶子节点时居中显示的提示文本。 |
| `FigureGap` | `float` | `12` | 面包屑栏、舞台与色阶图例之间的垂直间距（逻辑像素）。 |
| `FocusedNodeId` | `string?` | `null` | 当前铺满视口的分支节点 `Id`（`null` 表示根节点）。 |
| `Height` | `float` | `420` | `PlotHeight` 的向后兼容别名。 |
| `Label` | `string?` | `null` | 面向辅助技术的度量名称；使用 `Items` 时亦作为首级面包屑名称。 |
| `PlotHeight` | `float` | `420` | 矩形舞台区高度（逻辑像素）。 |
| `Root` | `TreemapNode?` | `null` | 层级树根节点（优先级高于 `RootNode` 与 `Items`）。 |
| `RootNode` | `TreemapNode?` | `null` | `Root` 的向后兼容别名。 |
| `ShowFrame` | `bool?` | `null` | 是否渲染外层带边框卡片容器（设置 `Title`/`Description` 时默认 `true`）。 |
| `ShowLegend` | `bool` | `true` | 启用 `ColorLabel` 时是否显示底部 5 阶 OKLab 色阶图例。 |
| `ShowTooltip` | `bool` | `true` | 悬停或聚焦矩形色块时是否显示悬浮表格提示卡。 |
| `StageRadius` | `float` | `12` | 矩形舞台圆角半径（逻辑像素）。 |
| `Title` | `string?` | `null` | 显示在面包屑栏上方的可选可见标题。 |
| `Width` | `float` | `0 (auto)` | 可选固定舞台宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `Items` | `IReadOnlyList<TreemapNode>?` | `null` | 内联顶层节点列表；当 `Root` 未设置时自动包裹在以 `Label` 命名的合成根节点下。 |
| `ColorFormatter` | `Func<double, string>?` | `null` | 提示框与底部色阶中着色指标的格式化委托。 |
| `FormatValue` | `Func<double, string>?` | `null` | `ValueFormatter` 的向后兼容别名。 |
| `OnFocusedNodeChanged` | `Action<string, TreemapNode>?` | `null` | 点击下钻、面包屑返回或键盘缩放切换当前视口节点时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 矩形数值格式化委托（未设置时回退到 `FormatValue` 或 `en-US` 千分位格式）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `TreemapNode`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨数据更新与下钻期间保持色块身份的唯一稳定标识。 |
| `Label` | `string` | `—` | 显示在色块、面包屑与提示卡中的节点名称。 |
| `Value` | `double?` | `—` | 叶子节点的正数值大小（分支节点自动累加其子节点）。 |
| `ColorValue` | `double?` | `—` | 启用 `ColorLabel` 时驱动 5 阶 OKLab 着色的可选数值。 |
| `Children` | `IReadOnlyList<TreemapNode>?` | `—` | 属于当前分支的子节点列表。 |
| `Color` | `Color?` | `—` | 可选显式色块颜色，覆盖默认分支色相与 OKLab 着色。 |

## 相关组件

- [柱状图](/arc/bar-chart)：当各条目数值接近且需要精确比较大小时使用。
- [环形图](/arc/donut-chart)：展示 2 至 6 个扁平部分构成整体的占比关系。
- [分段条形图](/arc/split-bar)：44 px 高单行 100% 比例构成条。
- [数据网格](/arc/data-grid)：支持跨数百行层级数据排序、筛选与精确查阅。
- [面包屑](/arc/breadcrumb)：用于非图表场景下的独立路径导航。

## 源码

- `src/AwA.Arc.Charts/Charts/Treemap.cs`
- NuGet 包：`AwAUI.Arc`
