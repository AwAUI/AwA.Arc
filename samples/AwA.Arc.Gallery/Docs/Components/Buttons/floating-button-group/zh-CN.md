---
title: "浮动按钮组"
summary: "静谧半透明或悬浮阴影样式的独立按钮托盘，带零重建共享滑动高亮、按压状态按钮与自动快捷键提示。"
---

<Demo name="Muted & Floating Trays" />

## 何时使用

`FloatingButtonGroup` 将画布、文档、图表或地图上的悬浮操作收拢在一个紧凑托盘中（支持 `Muted` 半透明静谧表面或 `Floating` 浮起阴影表面）。每个 `FloatingButtonItem` 保持各自独立的按钮形态，同时底部共享一个滑动高亮层（`data-slot="arc-floating-highlight"`）在悬停或聚焦项之间平滑移动并在按下时收缩为 `0.965x`。仅图标项以及带 `Shortcut` 的项会自动包裹 Arc [文字提示](/arc/tooltip)。

- **白板与设计工具画布工具栏**：在画板上悬浮撤销、重做、分隔线与分享操作，开启 `IsIconOnly="true"` 并设置 `Shortcut`（`"⌘Z"`、`"⇧⌘Z"`）保持托盘窄小精炼。
- **文档选区浮动工具条**：设置 `Variant="FloatingButtonGroupVariant.Floating"` 呈现带 `shadow-floating` 的浮起托盘，悬浮于选中文本上方承载加粗、斜体、链接与评论操作。
- **侧边纵向工具栏**：设置 `Orientation="Orientation.Vertical"` 靠在图表或地图边缘；未指定 `TooltipPlacement` 时提示默认自动向右侧（`Side.Right`）展开。
- **保持开启的模式按钮**：在 `FloatingButtonItem` 上设置 `Pressed="true"`（如“演示”或“显示网格”），呈现柔和的 `bg-control-on-subtle` 高亮并向辅助技术暴露 `aria-pressed="true"`。

## 何时不用

- **互斥的单选切换（如视图模式或文本对齐）**：请使用 [分段控制器](/arc/segmented-control)，清晰标示当前选中的唯一一项。
- **超过六七个以上的大量操作**：溢出操作请放入 [下拉菜单](/arc/dropdown-menu)，避免单排托盘在窄屏幕上拥挤或换行。
- **页头或页脚中共享外边框的拼接操作组**：请使用 [按钮组](/arc/button-group)。
- **悬停或聚焦时就地展开文字标签的紧凑图标组**：请使用 [展开式按钮组](/arc/expanding-button-group)。
- **单一独立操作**：直接使用 [按钮](/arc/button)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<FloatingButtonGroup Label="画布操作"
                     Variant="FloatingButtonGroupVariant.Floating"
                     Size="ControlSize.Medium"
                     Orientation="Orientation.Horizontal"
                     Items="@_items"
                     OnAction="item => HandleTool(item)" />

@code {
    readonly FloatingButtonItem[] _items =
    [
        new("undo", "撤销", ArcIcons.Undo2, IsIconOnly: true, Shortcut: "⌘Z"),
        new("redo", "重做", ArcIcons.Redo2, IsIconOnly: true, Shortcut: "⇧⌘Z"),
        FloatingButtonItem.Separator("sep-1"),
        new("present", "演示", ArcIcons.Monitor, Pressed: true),
    ];

    void HandleTool(FloatingButtonItem item) { }
}
```

### 命令式 C# 用法

```csharp
var rail = new FloatingButtonGroup
{
    Label = "地图工具",
    Variant = FloatingButtonGroupVariant.Muted,
    Size = ControlSize.Small,
    Orientation = Orientation.Vertical,
    IsIconOnly = true,
    TooltipPlacement = Side.Right,
    Items =
    [
        new FloatingButtonItem("select", "选择", ArcIcons.MousePointer, Shortcut: "V"),
        new FloatingButtonItem("zoom-in", "放大", ArcIcons.Plus, Shortcut: "+"),
        FloatingButtonItem.Separator(),
        new FloatingButtonItem("share", "分享", ArcIcons.Share2, IsIconOnly: false),
    ],
};
```

## 结构与状态

### 结构组成

1. **托盘容器（`role="toolbar"`）**：圆角容器（`rounded-[16px] p-1 gap-0.5`），`Muted` 变体呈 `bg-foreground/[0.045]` 半透明浅底，`Floating` 变体呈 `border border-border bg-surface-raised shadow-floating` 浮起面板。
2. **共享滑动高亮（`data-slot="arc-floating-highlight"`）**：位于按钮下层的单个不拦截指针 `Span`（`rounded-[12px]`），直接通过样式覆写更新 `transform`、`width`、`height` 与 `opacity`，全程不重建组件。
3. **工具栏按钮（`data-slot="arc-floating-item"`）**：`Medium` 高 `36px`（`Small` 高 `30px`）；当最终解析为纯图标（`FloatingButtonItem.IsIconOnly ?? group.IsIconOnly`）时渲染为正方形，否则渲染图标与标签。
4. **分隔线（`role="separator"`）**：通过 `FloatingButtonItem.Separator()`（或 `IsSeparator: true`）创建，横向托盘中渲染为 `1px` 竖线，纵向工具栏中渲染为 `1px` 横线。
5. **自动 [文字提示](/arc/tooltip)**：纯图标项或设置了 `Shortcut` 的项会自动包裹在 `Tooltip` 中，展示 `"{Label}  {Shortcut}"`（或 `Label`）。

### 变体、尺寸与状态

- **`FloatingButtonGroupVariant`**：`Muted`（默认半透明表面，适合放在内容旁）与 `Floating`（带阴影与边框的浮层托盘，适合浮在内容上方）。
- **`ControlSize`**：`Small`（`30px` 高度、`14px` 图标）与 `Medium`（`36px` 高度、`16px` 图标；`Large` 沿用 `Medium` 比例）。
- **按压态与禁用态**：`Pressed="true"` 添加 `bg-control-on-subtle text-foreground`、`aria-pressed="true"` 与 `data-pressed="true"`；`Disabled="true"` 降至 `40%` 不透明度并阻止高亮追踪与点击。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **零重建滑动高亮**：在未禁用项之间移动指针或键盘焦点时，通过 `ApplyHighlightImperatively()` 直接更新共享高亮的位置与尺寸（首个目标落位后标记 `data-glide="true"`），不触发 `Build()` 重绘。
- **按压收缩反馈**：按下按钮时，底层高亮收缩至 `0.965x`（`data-pressing="true"`），而按钮本身与图标保持静止不抖动。
- **出现与隐藏**：首次悬停或聚焦时高亮从 `0.94x` 放大至 `1.0x`；指针与焦点离开托盘后 `opacity` 淡出归 `0`。

## 无障碍与键盘

- 容器自动设置 `role="toolbar"`、源自 `Label` 的 `aria-label` 以及 `aria-orientation`（`horizontal` / `vertical`）。
- 每个操作渲染为原生 `<button type="button">`，设置 `aria-label` 为 `item.Label`（确保纯图标按钮可读）、`Pressed` 为 `true` 时设置 `aria-pressed="true"`，并带 `focus-visible:ring-2` 焦点环。
- `FloatingButtonItem.Shortcut` 仅用于提示展示；若需在托盘未聚焦时响应全局快捷键，请在页面或窗口层注册对应键盘事件。

## API 参考

`FloatingButtonGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | 当单项未单独覆盖 `FloatingButtonItem.IsIconOnly` 时默认是否以纯图标显示。 |
| `Items` | `IReadOnlyList<FloatingButtonItem>` | `[]` | 托盘内的按钮项与分隔线（`FloatingButtonItem.Separator()`）列表。 |
| `Label` | `string` | `"Actions"` | 分配给根工具栏 `aria-label` 的无障碍名称。 |
| `Orientation` | `Orientation` | `Orientation.Horizontal` | 排列方向（`Horizontal` 水平行或 `Vertical` 垂直列）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 按钮高度规格（`Small` 为 `30px`，`Medium` 为 `36px`，`Large` 同 `Medium`）。 |
| `TooltipPlacement` | `Side?` | `null` | 覆写所有项的自动提示弹出方向（`null` 时水平默认 `Top`，垂直默认 `Right`）。 |
| `Variant` | `FloatingButtonGroupVariant` | `FloatingButtonGroupVariant.Muted` | 托盘外观变体（`Muted` 半透明浅底或 `Floating` 悬浮阴影面板）。 |
| `OnAction` | `Action<FloatingButtonItem>?` | `null` | 任意未禁用项被点击时触发的回调（在 `item.OnSelect` 之后调用）。 |
| `Class` | `string?` | `null` | 合并到托盘根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `FloatingButtonItem`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪元素引用与悬停/聚焦高亮映射的稳定标识。 |
| `Label` | `string` | `—` | 可见文字（非纯图标时）、提示标题以及按钮的 `aria-label`。 |
| `Icon` | `SvgDocument?` | `null` | 可选图标，`Medium` 下渲染为 `16px`，`Small` 下为 `14px`。 |
| `OnSelect` | `Action?` | `null` | 单项级别的点击回调（先于 `FloatingButtonGroup.OnAction` 执行）。 |
| `IsIconOnly` | `bool?` | `null` | 单项级纯图标覆写（`null` 时继承 `FloatingButtonGroup.IsIconOnly`）。 |
| `Disabled` | `bool` | `false` | 禁用点击、降低透明度并跳过悬停高亮定位。 |
| `Pressed` | `bool` | `false` | 标记为激活状态的切换项（设置 `aria-pressed="true"` 并显示柔和底色）。 |
| `Shortcut` | `string?` | `null` | 可选快捷键提示文案，自动附加在 [文字提示](/arc/tooltip) 中展示。 |
| `IsSeparator` | `bool` | `false` | 设为 `true` 时渲染为 `role="separator"` 分隔线（可通过 `FloatingButtonItem.Separator()` 快捷构造）。 |

### `FloatingButtonGroupVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Muted` | `0` | 静谧半透明浅底（`bg-foreground/[0.045]`），适合置于内容旁的固定托盘。 |
| `Floating` | `1` | 带边框与 `shadow-floating` 阴影的浮起面板，适合悬浮在内容之上。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `30px` 紧凑按钮高度与 `14px` 图标尺寸。 |
| `Medium` | `1` | `36px` 标准按钮高度与 `16px` 图标尺寸。 |
| `Large` | `2` | 沿用 `Medium` 的 `36px` 托盘尺寸比例。 |

### `Orientation`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Horizontal` | `0` | 水平排列按钮，搭配竖向分隔线，提示默认向上方展开。 |
| `Vertical` | `1` | 垂直堆叠按钮，搭配横向分隔线，提示默认向右侧展开。 |

### `Side`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Top` | `0` | 将自动生成的工具提示显示在托盘上方。 |
| `Right` | `1` | 将自动生成的工具提示显示在托盘右侧。 |
| `Bottom` | `2` | 将自动生成的工具提示显示在托盘下方。 |
| `Left` | `3` | 将自动生成的工具提示显示在托盘左侧。 |

## 相关组件

- [按钮组](/arc/button-group)：沿共用边框拼接相关操作按钮并带滑动高亮。
- [展开式按钮组](/arc/expanding-button-group)：悬停或聚焦时在原位展开标签并确认的紧凑图标胶囊。
- [分段控制器](/arc/segmented-control)：带滑动选中胶囊指示器的互斥选项选择器。
- [文字提示](/arc/tooltip)：纯图标与带快捷键按钮自动绑定的悬浮提示气泡。
- [下拉菜单](/arc/dropdown-menu)：超出六七个操作项时用于收纳溢出命令的下拉菜单。

## 源码

- `src/AwA.Arc.Primitives/Buttons/FloatingButtonGroup.cs`
- NuGet 包：`AwAUI.Arc`
