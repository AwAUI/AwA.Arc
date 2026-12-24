---
title: "弹出框"
summary: "锚定在触发元素旁的非模态浮动面板，支持边缘碰撞翻转、交叉轴对齐与方向性弹出动效。"
---

<Demo name="Small Form" />

## 何时使用

`Popover` 在触发控件旁展示一个紧凑的可交互浮动面板，默认采用非模态模式且不会阻塞页面其余区域。它会紧随触发器定位，并在视口空间不足时自动翻转，非常适合让用户在表格或画布旁直接修改筛选条件、切换配置或完成轻量选择。

- **列表工具栏筛选**：从工具栏“筛选”按钮展开状态或日期范围表单，调整条件时后方表格实时保留在视野中。
- **文档分享与快速设置**：在页眉操作按钮旁弹出权限设置或视图开关，无需跳转到独立设置页。
- **数据表格列配置**：通过“列设置”面板以复选框控制字段显隐。
- **画布或属性行内嵌编辑器**：围绕选中节点弹出紧凑的标签、颜色或参数编辑面板。

## 何时不用

- **悬停或聚焦时的单行只读文字提示**：请使用 [Tooltip](/arc/tooltip)。
- **悬停时展示人员或链接的只读预览**：请使用 [Hover card](/arc/hover-card)。
- **关键确认或不可逆操作**：请使用 [Dialog](/arc/dialog)，避免点击面板外部导致误关闭。
- **支持方向键上下导航的命令菜单**：请使用 [Dropdown menu](/arc/dropdown-menu) 或 [Context menu](/arc/context-menu)。
- **字段较多或需要长距离滚动的表单**：请使用 [Drawer](/arc/drawer) 或独立页面。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<Popover>
    <PopoverTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">筛选</Button>
    </PopoverTrigger>
    <PopoverContent Side="@Side.Bottom" Align="@PopperAlign.Center" class="w-72">
        <text class="text-sm font-semibold">状态</text>
        <Input Size="@ControlSize.Small" Placeholder="全部状态" />
        <Button Size="@ControlSize.Small" class="w-full">应用筛选</Button>
    </PopoverContent>
</Popover>
```

### C# 代码用法

```csharp
using AwA.Arc;

var popover = new Popover
{
    Children =
    [
        new PopoverTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["筛选"] }],
        },
        new PopoverContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            SideOffset = 6f,
            Class = "w-72",
            Children =
            [
                new Input { Size = ControlSize.Small, Placeholder = "全部状态" },
                new Button { Size = ControlSize.Small, Class = "w-full", Children = ["应用筛选"] },
            ],
        },
    ],
};
```

## 示例

### 弹出方向

`PopoverContent` 会按首选 `Side`（`Top`、`Bottom`、`Left` 或 `Right`）定位，并在启用 `AvoidCollisions` 时自动翻转或平移以避免超出视口边界。

<Demo name="Sides" />

## 结构与状态

1. **`Popover`**：根状态容器，管理 `Open` / `DefaultOpen`、`OpenChanged` / `OnOpenChange` 与可选的 `Modal` 模式（默认 `false`）。
2. **`PopoverTrigger`**：点击或键盘激活时切换面板开关（设置 `AsChild="true"` 可直接合并到子 `Button`）。
3. **`PopoverContent`**：通过 Portal 渲染凸起浮动表面（`min-w-[12rem]`、`max-w-[min(22rem,calc(100vw-20px))]`、`w-72`、`rounded-panel`、`p-4`、`shadow-floating`），内置视口碰撞处理与外部交互关闭钩子。

### 定位、对齐与模态开关

- 通过 `Side`（默认 `Side.Bottom`）与 `Align`（`PopperAlign.Start`、`Center`、`End`）控制相对位置；例如在页眉最右侧的按钮上使用 `Align = PopperAlign.End`，可防止浮层溢出右侧边界。
- 通过 `SideOffset`（默认 `6f`）与 `CollisionPadding`（默认 `8f`）调整触发器间距与视口安全留白。
- 仅在必须阻断外部点击穿透（例如强制二选一）时设置 `Modal="true"`。

### 最佳实践

- **保持面板精简**：控制在少数几个字段与一个清晰的主操作按钮内；较长内容请迁移至 [Drawer](/arc/drawer)。
- **使用明确的触发器文案**：使用“筛选订单”“列设置”等具体名称，避免模糊的“更多”。
- **操作完成后关闭面板**：受控模式下在应用筛选后将 `Open` 置为 `false`，让用户看到页面更新结果。
- **纯图标触发器务必提供 `aria-label`**：通过 `Rest` 补充无障碍标签。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 基于 `--aw-popper-transform-origin` 播放 `animate-arc-menu-in` 与 `animate-arc-menu-out` 动效，从实际落定的一侧边缘缩放并平滑就位。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放方向性缩放与位移动画；**Reduced** 退化为短时透明度淡入淡出；**Off** 立即完成显隐。

## 无障碍与键盘

- 打开时将焦点移入 `PopoverContent`（可通过 `OnOpenAutoFocus` 自定义）；通过 `Escape` 或外部交互关闭时，将焦点归还给 `PopoverTrigger`（可通过 `OnCloseAutoFocus` 自定义）。
- 默认 `Modal="false"` 时页面其余部分仍可访问；设置为 `Modal="true"` 时会锁定焦点并屏蔽外部指针交互。
- 可通过 `PopoverContent` 的 `OnEscapeKeyDown`、`OnPointerDownOutside`、`OnFocusOutside` 与 `OnInteractOutside` 拦截或阻止自动关闭。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 触发器上的 `Enter` / `Space` | 切换弹出框开闭，打开时把焦点移入面板内部。 |
| `Tab` / `Shift+Tab` | 在 `PopoverContent` 内部的可交互控件间移动焦点。 |
| `Escape` | 关闭弹出框并将焦点归还给 `PopoverTrigger`。 |

## API 参考

### `Popover`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | 非受控模式下的初始打开状态。 |
| `Modal` | `bool` | `false` | 为 `true` 时锁定焦点并屏蔽面板外指针事件。 |
| `Open` | `bool?` | `null` | 受控打开状态；搭配 `OpenChanged` 保持同步。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `Children` | `NodeList?` | `null` | 子组件（`PopoverTrigger`、`PopoverContent`）。 |

### `PopoverTrigger`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | 将触发属性与点击/键盘事件处理器直接合并到子元素上。 |
| `Class` | `string?` | `null` | 合并到触发元素的额外 Tailwind/Arc 工具类。 |
| `Children` | `NodeList?` | `null` | 触发文本或被包装的子元素。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至触发元素的其余未匹配属性。 |

### `PopoverContent`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Side` | `Side` | `Side.Bottom` | 相对 `PopoverTrigger` 的首选弹出边（`Top`、`Right`、`Bottom`、`Left`）。 |
| `SideOffset` | `float` | `6f` | 触发器与弹出框表面之间的像素距离。 |
| `Align` | `PopperAlign` | `PopperAlign.Center` | 交叉轴对齐方式（`Start`、`Center`、`End`）。 |
| `AlignOffset` | `float` | `0f` | 沿触发器边缘的交叉轴像素偏移量。 |
| `AvoidCollisions` | `bool` | `true` | 超出视口边界时自动翻转或平移以保持可见。 |
| `CollisionPadding` | `float` | `8f` | 碰撞检测时与视口边界保留的最小边距（像素）。 |
| `Sticky` | `PopperSticky` | `PopperSticky.Partial` | 滚动期间浮层跟随触发器保持可见的策略。 |
| `HideWhenDetached` | `bool` | `false` | 锚点完全滚出可视范围时是否隐藏面板。 |
| `ZOrder` | `int` | `0` | Portal 层级顺序覆盖值。 |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 打开时拦截或自定义初始自动聚焦行为。 |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 关闭时拦截或自定义焦点归还行为。 |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | 按下 `Escape` 时触发；调用 `PreventDefault()` 可取消关闭。 |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在面板外部按下指针时触发。 |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 焦点移出面板表面时触发。 |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在面板外部发生指针或焦点交互时触发。 |
| `Class` | `string?` | `null` | 合并到弹出表面的额外 Tailwind/Arc 工具类（默认 `w-72`）。 |
| `Children` | `NodeList?` | `null` | 渲染在弹出框内部的交互控件。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至表面元素的其余未匹配属性。 |

## 相关组件

- [Dialog](/arc/dialog)：居中模态对话框，带遮罩背板、Arc 表面圆角与弹簧入场。
- [Drawer](/arc/drawer)：边缘停靠滑动抽屉，支持 Left、Right、Top 与 Bottom 四个方向。
- [Bottom sheet](/arc/bottom-sheet)：底部停靠模态面板，支持拖动手柄与遮罩关闭。
- [Hover card](/arc/hover-card)：支持可配置打开/关闭延迟的悬停与聚焦预览卡片。
- [Tooltip](/arc/tooltip)：用于图标或短文本的高对比度气泡提示。
- [Dropdown menu](/arc/dropdown-menu)：支持方向键导航的锚定命令菜单。

## 源码

- `src/AwA.Arc.Primitives/Overlays/Popover.cs`
- NuGet 包：`AwAUI.Arc`
