---
title: "分段控件"
summary: "带凸起滑动滑块的紧凑胶囊/圆角模式选择器。"
---

<Demo name="Preview" />

## 何时使用

`SegmentedControl` 在凹陷的轨道上以单行呈现两到五个互斥视图或筛选模式，并在当前激活分段下方渲染一块凸起滑动的滑块（`arc-segmented-thumb`）。适合在不跳转页面的前提下，让用户原地切换同一组数据的不同呈现方式。

- **工作区视图切换**：在页面或面板顶部切换 `"Overview"`、`"Analytics"` 与 `"Settings"`（可搭配 Lucide `ArcIcons` 图标）。
- **图表时间跨度筛选**：在图表上方使用紧凑的 `ControlSize.Small` 控件切换 `"24H"`、`"7D"`、`"30D"` 与 `"1Y"`。
- **等宽面板切换**：在侧栏或检视面板中开启 `FullWidth="true"`，让 `"Preview"`、`"Code"`、`"Tokens"` 均分整行宽度。
- **环境或状态切换**：切换 `"All"`、`"Open"`、`"Resolved"` 等列表状态，让当前上下文始终保持清晰可见。

## 何时不用

- **按月/按年计费切换**：需要配合折扣徽标与 [计费价格](/arc/billing-price) 联动时，请使用 [计费切换](/arc/billing-toggle)。
- **工具栏格式化或多选切换**：需要扁平工具栏按钮或 `Mode="Multiple"` 连续融合多选时，请使用 [切换按钮组](/arc/toggle-group)。
- **需要详细说明或纵向排列的选项**：请使用 [单选组](/arc/radio-group) 或 [单选卡片](/arc/radio-cards)。
- **带有独立面板内容区域的标签页导航**：请使用 [选项卡](/arc/tabs)。
- **单一布尔开/关设置**：请使用 [开关](/arc/switch)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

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

<SegmentedControl Options="_views"
                  Value="@_view.Value"
                  ValueChanged="v => _view.Value = v" />

@code {
    readonly State<string> _view = new("overview");
    readonly SegmentedOption[] _views =
    [
        new("overview", "Overview", ArcIcons.LayoutGrid),
        new("analytics", "Analytics", ArcIcons.ChartLine),
        new("settings", "Settings", ArcIcons.Settings),
    ];
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var view = new State<string>("overview");

new SegmentedControl
{
    Value = view.Value,
    ValueChanged = v => view.Value = v,
    Options =
    [
        new SegmentedOption("overview", "Overview", ArcIcons.LayoutGrid),
        new SegmentedOption("analytics", "Analytics", ArcIcons.ChartLine),
        new SegmentedOption("settings", "Settings", ArcIcons.Settings),
    ],
};
```

### 文案建议

- **标签保持简短**：每个分段使用一到两个简短词语（如 `"24H"`、`"Overview"`、`"Code"`），配合 `whitespace-nowrap` 防止折行破坏轨道平衡。
- **按需使用 `FullWidth`**：在固定宽度的侧栏或卡片内开启 `FullWidth="true"`，使各个等权分段以 `flex-1` 均分整行。

## 示例

### 尺寸与铺满宽度

对比 `Small` 与 `Medium` 轨道尺寸，以及 `FullWidth="true"` 均分整行宽度的布局效果。

<Demo name="Sizes & Full width" />

## 结构与状态

### 结构

1. **轨道容器（`arc-segmented-control`）**：带 `rounded-control border border-border bg-surface-muted p-[3px]` 的凹陷轨道，默认随内容自适应宽度（`w-fit`），开启 `FullWidth` 时撑满容器（`w-full`）。
2. **滑动滑块（`arc-segmented-thumb`）**：位于激活分段下方的凸起表面（`bg-surface border-border shadow-resting`），由 `ArcLayoutWatch` 测量几何位置后平滑定位。
3. **分段按钮（`arc-segmented-item`）**：包含可选 `SvgDocument` 图标（`ArcParts.Glyph`）与 `Label` 文本的 `Role.Radio` 按钮。

### 变体与尺寸

- **`ControlSize.Small`**：`min-h-[30px] px-2.5 text-xs`，搭配 `14px`（`size-3.5`）图标。
- **`ControlSize.Medium`**（默认）：`min-h-[var(--arc-control-sm)] px-3 text-sm`，搭配 `16px`（`size-4`）图标。
- **`ControlSize.Large`**：`min-h-[42px] px-4 text-sm`，搭配 `18px`（`size-[18px]`）图标。

### 交互状态

- **激活态（`data-state="active"`）**：文字呈现 `text-foreground`，位于凸起的 `arc-segmented-thumb` 之上（在首次布局测量完成前自动回退为内联激活样式，避免布局闪烁）。
- **未激活态（`data-state="inactive"`）**：使用弱化文字色 `text-muted`，悬停时高亮为 `text-foreground`。
- **禁用态（`Disabled` 或 `option.IsEnabled == false`）**：降低不透明度（`disabled:opacity-45`）并拦截点击；所有分段均预留 `1px` 透明边框，确保挂载切换时不产生像素抖动。
- **受控与非受控**：传入 `Value` + `ValueChanged`（或 `OnValueChange`）由外部接管状态；省略 `Value` 并使用 `DefaultValue`（空时默认选中首项）可自管理状态。

### 组合与通用属性

`SegmentedControl` 支持 `Class`（合并到轨道根节点）以及 `Rest`（向 `radiogroup` 根节点透传未匹配属性，如 `aria-label`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-surface-muted`, `--arc-surface`, `--arc-border`, `--arc-foreground`, `--arc-muted`, `--arc-radius-control`, `--arc-control-sm`, `--arc-focus-ring`

## 动效

- **零重建滑块位移动效**：`SegmentedControl` 通过 `ArcLayoutWatch` 监听容器与激活项几何变化，并直接调用 `SetStyleOverrides` 更新 `arc-segmented-thumb` 的位移与宽度，避免多余的组件树重建。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放滑块平滑位移，**Reduced** 减弱空间移动，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：轨道容器设置 `role="radiogroup"` 与 `data-orientation="horizontal"`，每个分段渲染为 `Role.Radio` 按钮。
- **ARIA 属性**：每个分段维护 `aria-checked="true"|"false"` 与 `data-state="active"|"inactive"`；滑动滑块标记 `aria-hidden="true"`。若控件上方无可见标题，建议通过 `Rest` 提供 `aria-label`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 在可用分段之间移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 激活聚焦项。

## API 参考

`SegmentedControl` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值（为空时默认选中第一个选项）。 |
| `Disabled` | `bool` | `false` | 禁用控件中的所有分段选项。 |
| `FullWidth` | `bool` | `false` | 让所有分段等宽铺满（`flex-1`）父容器宽度。 |
| `Size` | `ControlSize` | `Medium` | 分段高度与文字/图标尺寸规格（`Small`、`Medium`、`Large`）。 |
| `Value` | `string?` | `null` | 受控激活分段值。 |
| `Options` | `IReadOnlyList<SegmentedOption>?` | `null` | 分段选项集合（`Value`、`Label`、`Icon`、`IsEnabled`）。 |
| `OnValueChange` | `Action<string>?` | `null` | 选中值变化后触发的别名回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 切换选中分段时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑 `30px` 最小高度，搭配 `text-xs` 文字与 `14px` 图标。 |
| `Medium` | `1` | 默认 `--arc-control-sm` 最小高度，搭配 `text-sm` 文字与 `16px` 图标。 |
| `Large` | `2` | 宽松 `42px` 最小高度，搭配 `text-sm` 文字与 `18px` 图标。 |

### `SegmentedOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 该分段被选中时返回的唯一标识符。 |
| `Label` | `string` | `—` | 分段内显示的文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 显示在 `Label` 前方的可选前置图标。 |
| `IsEnabled` | `bool` | `true` | 控制该单独分段是否允许被选中。 |

## 相关组件

- [切换按钮组](/arc/toggle-group)：支持单选滑动高亮与多选融合胶囊的扁平切换行。
- [计费切换](/arc/billing-toggle)：按月与按年计费周期切换器，附带内联节省徽标。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [选项卡](/arc/tabs)：带有可切换内容面板的标签页导航组件。

## 源码

- `src/AwA.Arc.Primitives/Toggles/SegmentedControl.cs`
- NuGet 包：`AwAUI.Arc`
