---
title: "工具坞"
summary: "绘制在一体圆角带与托盘表面上的浮动编辑器工具栏：当前选中工具附着弹簧滑动的强调色底片，悬停通过暖窗机制弹出带快捷键徽章的浮动提示胶囊，支持嵌套工具组托盘、滚动角标与拖拽排序。"
---

<Demo name="ToolDock" />

## 何时使用

`ToolDock` 是面向画布、图表或创意编辑器的浮动工具栏，用于承载选择、平移、形状、文字、便签、批注等工作期间保持选中的持久化工具与模式。切换工具时，强调色选中底片保持外形在弹簧上滑至新槽位；悬停或聚焦槽位时上方出现反色浮动标签胶囊，展示 `Label` 与可选 `Shortcut` 快捷键键帽。嵌套 `Members` 的条目会自动成为工具组（角上带有 5 × 5 px L 形角标），点击可在工具栏上方（或 `Vertical` 方向下的右侧）一体升起同材质圆角托盘，选中子工具后图标通过双层 2 px 模糊变形切换并记忆上次所选成员。

- **画布与图形编辑器**：指针工具、几何图形组、绘图笔刷与批注工具切换。
- **持久化工作模式**：某一时刻有且仅有一个工具处于激活态直到切换至下一项。
- **支持用户自定义排序的工具栏**：开启 `CanReorder` 后可直接沿工具栏拖拽重排或使用 `Alt + 方向键` 调整位置。

## 何时不用

- **卡片或表单头部的两到四个行内选项**：请使用更轻量的 [Segmented control](/arc/segmented-control)。
- **执行完即结束的单次命令**（如撤销、保存或导出）：请使用 [Button](/arc/button) 或 [Action button](/arc/action-button)。
- **应用级一级分区导航**：请使用 [Tabs](/arc/tabs) 或 [Liquid tab bar](/arc/liquid-tab-bar)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<ToolDock Label="画布工具"
          SelectedValue="select"
          CanReorder="true"
          Orientation="ToolDockOrientation.Horizontal"
          Items="@(new ToolDockItem[]
          {
              new() { Value = "select", Label = "选择", Shortcut = "V", Glyph = ArcIcons.Move },
              new()
              {
                  Value = "shapes",
                  Label = "形状",
                  Glyph = ArcIcons.Square,
                  Members =
                  [
                      new() { Value = "rectangle", Label = "矩形", Shortcut = "R", Glyph = ArcIcons.Square },
                      new() { Value = "ellipse", Label = "椭圆", Shortcut = "O", Glyph = ArcIcons.Circle }
                  ]
              },
              new() { Value = "text", Label = "文字", Shortcut = "T", Glyph = ArcIcons.Type },
              new() { Value = "comment", Label = "批注", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 2 }
          })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var dock = new ToolDock
{
    Label = "Tools",
    SelectedValue = _activeTool,
    CanReorder = true,
    OnSelect = item => Console.WriteLine($"激活工具：{item.Value}"),
    OnSelectionChanged = (oldVal, newVal) =>
    {
        _activeTool = newVal;
        Console.WriteLine($"工具切换：{oldVal} -> {newVal}");
    },
    OnReordered = (item, oldIdx, newIdx) => Console.WriteLine($"移动槽位 {item.Value}：{oldIdx} -> {newIdx}"),
};
```

### 工具组托盘、拖拽重排与滚动徽标

- **工具组与一体托盘**：为 `ToolDockItem.Members` 提供子成员即成为工具组。点击工具组会激活其上次选中的成员（首次为第一项）并升起托盘；在托盘中选定某成员后随即激活、收起托盘（也可调用公开方法 `CloseTray()`）并将槽位图标切换为该成员图标。
- **拖拽与键盘重排**：开启 `CanReorder="true"` 后，沿工具栏方向横向（`Vertical` 模式下纵向）拖拽槽位可使其抬升至 `112%`，邻近槽位通过 FLIP 弹簧让位，实时更新 `OrderedItems` 并触发 `OnReorder` / `OnReordered`；键盘聚焦时可用 `Alt + 方向键` 移动位置。
- **滚动数字徽标**：设置 `Badge > 0` 会在槽位角落绘制带 `2 px` 镂空外环的危险色数字徽标，计数变更时通过等宽数字轮滚动过渡，归零时自动弹隐。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 单张 `DrawingSurface` 统一绘制圆角连体条带与托盘外轮廓、0.5 px 细描边、抬升阴影、速度无缝交接的弹簧滑动选中底色、90 ms 按压下沉 / 580 ms 回弹、双层 2 px 模糊变形组图标切换、滚动数字徽标与浮动提示胶囊，每帧零 DOM 重建。
- 提示胶囊首次显示前会短暂等待（鼠标 `400 ms`、键盘 `200 ms`），在 `800 ms` 暖窗期内切换到相邻工具时会直接滑行跟随并以轻微模糊切换文字。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevel`）：**Full** 启用全部弹簧、FLIP 邻位滑动、模糊图标切换、滚动徽标与提示胶囊滑行；**Reduced** 改为原地淡入淡出且选中底片与托盘直接就位；**Off** 立即切换。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 选中强调底色 | 带速度交接的弹簧滑行 | 直接跳至目标槽位 | 直接跳至目标槽位 |
| 浮动提示胶囊 | 升起、暖窗期内滑行并模糊切字 | 原地淡入，工具间直接跳转 | 立即显示 |
| 工具组托盘 | 平滑长出与沉回，成员错峰 `35 ms` 进场 | 立即打开与收起 | 立即打开与收起 |
| 组图标切换 | 双层 `2 px` 模糊变形过渡 | 交叉淡化 | 立即替换 |
| 按下、拖拽与重排 | 90 ms 下沉、112% 抬起与邻位 FLIP 弹簧 | 无缩位移，邻位直接到位 | 无 |
| 徽标计数 | 数字滚动，胶囊弹入弹出 | 数字直接跳变，胶囊淡入淡出 | 立即更新 |

## 无障碍与键盘

- 根容器暴露 `role="toolbar"` 与来自 `Label` 的 `aria-label`（默认 `"Tools"`），采用单一漫游 `tabindex` 停靠点（激活槽位为 `"0"`，其余为 `"-1"`）。
- 单个工具暴露 `aria-pressed`，工具组暴露 `aria-expanded`，其托盘暴露为 `role="group"`。每个槽位的 `aria-label` 自动附带 `Shortcut` 与 `Badge` 计数（如 `"Comment, C, 2"`），工具组格式为 `"{Group}: {Member}, {Shortcut}"`。
- 仅键盘导航时绘制焦点环；触屏点击绝不触发悬停提示胶囊。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在当前停靠槽位进入或离开工具栏；焦点离开时自动收起已展开的托盘。 |
| `ArrowLeft` / `ArrowRight`（`Vertical` 下为 `ArrowUp` / `ArrowDown`） | 在工具栏槽位间步进（首尾循环），或移动展开托盘中的成员焦点。 |
| `Home` / `End` | 跳到第一个或最后一个槽位（或托盘成员）。 |
| `Enter` / `Space` | 选中当前聚焦工具、切换工具组托盘，或在托盘内选定成员并归还焦点至所属组。 |
| `ArrowUp`（水平组） / `ArrowRight`（垂直组） | 展开工具组托盘并将焦点移入当前可见成员。 |
| `ArrowDown`（水平托盘） / `ArrowLeft`（垂直托盘） | 关闭托盘并将焦点返回所属工具组。 |
| `Alt + 方向键`（`CanReorder="true"`） | 将当前聚焦槽位向前或向后移动一个位置。 |
| `Escape` | 关闭已打开的托盘并将焦点返回所属工具组。 |

## 响应式表现

- 每个槽位在任意视口宽度下均保持 `40 × 40 px` 的舒适触控尺寸，工具栏按槽位数量自然计算总宽而不压缩或换行。
- 请在水平工具栏上方（或垂直工具栏右侧）预留足够空间以容纳展开托盘与浮动提示胶囊；竖向触屏滑动会正常透传滚动页面，开启 `CanReorder` 后仅横向（或垂直模式下纵向）拖拽触发重排。

## API 参考

`ToolDock` 的公开属性、回调与状态属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ToolDockItem>?` | `null` | 工具槽位与可展开工具组集合；为 null 或空时默认渲染 6 项画布工具示例。 |
| `SelectedValue` | `string?` | `null` | 受控的当前选中工具或组成员 `Value`；省略则由组件内部托管。 |
| `CanReorder` | `bool` | `false` | 是否允许拖拽槽位或使用 `Alt + 方向键` 重新排序。 |
| `Label` | `string` | `"Tools"` | 工具栏 `toolbar` 的无障碍名称。 |
| `Orientation` | `ToolDockOrientation` | `ToolDockOrientation.Horizontal` | 工具栏方向（`Horizontal` 向上展开托盘；`Vertical` 向右展开托盘）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的单实例动效等级覆盖。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击工具栏外部时是否自动关闭已打开的工具组托盘。 |
| `OnSelect` | `Action<ToolDockItem>?` | `null` | 通过指针或键盘点选工具或组成员时触发（即使该项已被选中）。 |
| `OnSelectionChanged` | `Action<string?, string?>?` | `null` | 有效选中值发生变更时触发（`oldValue`, `newValue`）。 |
| `OnReorder` | `Action<int, int>?` | `null` | 槽位从 `oldIndex` 移动到 `newIndex` 时触发。 |
| `OnReordered` | `Action<ToolDockItem, int, int>?` | `null` | 槽位重排时触发，传入被移动的 `item`、`oldIndex` 与 `newIndex`。 |
| `OrderedItems` | `IReadOnlyList<ToolDockItem>` | `—` | 反映拖拽或键盘重排后的当前槽位顺序列表（只读）。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ToolDockItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 工具或工具组的唯一值标识符。 |
| `Label` | `string` | `""` | 显示在浮动提示胶囊与无障碍标签中的名称。 |
| `Glyph` | `SvgDocument?` | `null` | 绘制在槽位或托盘格内的 24 × 24 描边矢量图标。 |
| `Shortcut` | `string?` | `null` | 可选快捷键字符串，以键帽形式显示在浮动提示胶囊中。 |
| `Badge` | `int` | `0` | 可选的数字角标计数，显示在槽位右上角（为 `0` 时隐藏）。 |
| `Disabled` | `bool` | `false` | 禁用交互并降低槽位或托盘成员对比度。 |
| `Members` | `IReadOnlyList<ToolDockItem>` | `[]` | 嵌套工具变体集合，非空时使该槽位成为可展开的工具组。 |
| `IsGroup` | `bool` | `—` | 计算属性，当 `Members.Count > 0` 时返回 `true`。 |

### `ToolDockOrientation`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Horizontal` | `0` | 水平排列工具栏，工具组托盘与浮动提示胶囊向工具栏上方展开。 |
| `Vertical` | `1` | 垂直排列工具栏，工具组托盘与浮动提示胶囊向工具栏右侧展开。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧底片滑行、FLIP 重排动画、模糊图标切换、滚动角标与暖窗提示滑行。 |
| `Reduced` | `1` | 减弱动效：图标与提示原地淡入淡出，选中底色与槽位位置直接跳变。 |
| `Off` | `2` | 关闭动效：立即跳至目标状态，无弹簧、模糊或淡入淡出。 |

## 相关组件

- [Magnify dock](/arc/magnify-dock)：指针划过时按升余弦钟形放大的桌面应用启动坞。
- [Liquid tab bar](/arc/liquid-tab-bar)：带滑动反色透镜的一级应用分区标签栏。
- [Segmented control](/arc/segmented-control)：适合 2–4 个行内视图选项的分段切换控件。
- [Button](/arc/button)：适合单次触发且不保留选中态的标准命令按钮。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ToolDock.cs`
- NuGet 包：`AwAUI.Arc.Special`
