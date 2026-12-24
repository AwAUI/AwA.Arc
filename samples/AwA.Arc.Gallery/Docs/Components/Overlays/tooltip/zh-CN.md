---
title: "文字提示"
summary: "在指针悬停或键盘聚焦时展示的高对比度胶囊提示气泡，用于简短解释控件用途或快捷键。"
---

<Demo name="Preview" />

## 何时使用

`Tooltip` 包裹一个触发控件，在鼠标悬停或键盘聚焦时弹出简短、高对比度的反色提示气泡。它适合用来补充本身没有完整文字标签的控件说明——例如纯图标工具栏按钮、快捷键提示或被省略号截断的单元格文本——并在移开指针、失去焦点或按下控件时立即消失。

- **纯图标工具栏操作**：为排版、打印或归档等图标按钮标注操作名称与快捷键（如 `"Bold (⌘B)"`），避免用户盲点。
- **表格或卡片中被截断的文本**：当列宽受限时，悬停显示完整订单备注或长标识符。
- **控件旁的简短规则说明**：用简练短语补充说明限制条件，不占用表单原有布局空间。

## 何时不用

- **包含可点击按钮、链接或输入框的浮层**：请使用 [Popover](/arc/popover)，因为 `Tooltip` 设置了 `pointer-events-none` 且不可获取焦点。
- **多行结构化的人员或链接预览卡片**：请使用 [Hover card](/arc/hover-card) 搭配 [Hover card profile](/arc/hover-card-profile)。
- **触屏用户必须阅读的关键指引**：请直接展示在页面文案中，因为触屏设备无法可靠触发指针悬停。
- **表单字段校验错误信息**：请使用 [Input](/arc/input) 自带的错误提示行，不要依赖点击即消失的提示气泡。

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

<Tooltip Content="复制链接" Side="@Side.Top" DelayMs="150">
    <Button Variant="@ButtonVariant.Secondary">悬停或聚焦查看提示</Button>
</Tooltip>
```

### C# 代码用法

```csharp
using AwA.Arc;

var tooltip = new Tooltip
{
    Content = "复制链接",
    Side = Side.Top,
    SideOffset = 8f,
    DelayMs = 150,
    CloseDelayMs = 100,
    Children =
    [
        new Button
        {
            Variant = ButtonVariant.Secondary,
            Children = ["悬停或聚焦查看提示"],
        },
    ],
};
```

## 示例

### 弹出方向

通过 `Side` 设置气泡相对触发器的方向（`Top`、`Bottom`、`Left` 或 `Right`）；`Tooltip` 默认开启 `AvoidCollisions`，当空间不足时会自动翻转至视口内可见一侧。

<Demo name="Sides" />

### 图标工具栏

为 `ButtonVariant.Ghost` 紧凑纯图标按钮搭配简洁的快捷键提示（如 `"Bold (⌘B)"`、`"Italic (⌘I)"`、`"Underline (⌘U)"`），兼顾工具栏密度与可发现性。

<Demo name="Icon Toolbar" />

## 结构与状态

1. **触发包装容器（`data-slot="arc-tooltip-trigger"`）**：包裹 `Children` 的行内容器，统一监听指针悬停、键盘聚焦（`FocusOrigin != Pointer`）以及按压关闭（`OnPointerDown` 会立即隐藏气泡，避免遮挡随后打开的菜单或对话框）。
2. **提示气泡（`data-slot="arc-tooltip-content"`）**：非交互式高对比度反色胶囊（最大宽度 `15rem` / `240 px`、`bg-foreground text-background`、`border-background/15`、`rounded-control`、`px-3.5 py-2`、`shadow-raised`、`pointer-events-none select-none`）。
3. **时序协调器（`ArcHoverInteraction`）**：非触屏指针悬停时等待 `DelayMs`（默认 `250 ms`）后显示，键盘聚焦时立即显示，指针离开时等待 `CloseDelayMs`（默认 `100 ms`）后隐藏。

当 `Content` 为 `null` 或空字符串时，即使处于悬停或聚焦状态也不会弹出提示气泡。

### 最佳实践

- **保持文案简练**：气泡最大宽度为 `240 px`（`max-w-[15rem]`），建议控制在 1–5 个词或简短快捷键说明以内。
- **避免重复按钮自身文案**：不要给已经写明“复制”的文字按钮再加内容为“复制”的提示。
- **同一工具栏保持方向一致**：水平工具栏统一使用 `Top` 或 `Bottom`，垂直边栏统一使用 `Left` 或 `Right`。
- **纯图标按钮仍需提供 `aria-label`**：提示气泡（`aria-describedby`）用于补充辅助描述，不能替代控件自身的无障碍名称。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 使用 AwAUI 的 `UIClock` 调度显示与隐藏延迟，保证桌面端、浏览器与无头测试中的触发时序完全一致。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放 `animate-arc-tooltip-in` 与 `animate-arc-tooltip-out` 进出场动画；**Reduced** 退化为无位移的短时透明度淡入淡出；**Off** 立即完成显隐。

## 无障碍与键盘

- **语义角色**：气泡通过 `PopperContent` Portal 渲染并设置 `Role.Tooltip`（视口碰撞安全边距 `CollisionPadding = 8f`）。
- **ARIA 属性**：打开时在触发包装容器上设置指向气泡 `ContentId` 的 `aria-describedby`；关闭时在气泡节点上设置 `aria-hidden="true"`。
- 自动忽略触屏指针的进入/离开事件（`PointerType.Touch`），且按下触发器时立即关闭气泡。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` 聚焦到触发器 | 通过键盘导航聚焦时立即打开提示气泡（`FocusOrigin != Pointer`）。 |
| `Tab` 移离触发器 | 焦点离开触发器子树时关闭提示气泡。 |
| `Escape` | 通过 `DismissableLayer` 立即关闭当前提示气泡。 |

## API 参考

`Tooltip` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `100` | 指针离开后隐藏气泡前的延迟时间（毫秒）。 |
| `DelayMs` | `int` | `250` | 指针悬停后显示气泡前的等待延迟（毫秒）。 |
| `Side` | `Side` | `Side.Top` | 相对包裹触发器的首选弹出方向（`Top`、`Right`、`Bottom`、`Left`）。 |
| `SideOffset` | `float` | `8f` | 触发器与提示气泡之间的像素间距。 |
| `Content` | `string?` | `null` | 显示在高对比度胶囊气泡内的简短纯文本；为空时不展示。 |
| `Children` | `NodeList?` | `null` | 被提示包装的触发子元素集合。 |
| `Class` | `string?` | `null` | 合并到提示气泡表面的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至提示气泡根元素的其余未匹配属性。 |

## 相关组件

- [Popover](/arc/popover)：用于承载按钮、表单等交互式内容的锚定浮层。
- [Hover card](/arc/hover-card)：支持可配置打开/关闭延迟的悬停与聚焦预览卡片。
- [Button](/arc/button)：在紧凑工具栏中最常与 `Tooltip` 搭配使用的触发按钮。
- [Input](/arc/input)：自带行内辅助说明与错误提示行的文本输入框。

## 源码

- `src/AwA.Arc.Primitives/Overlays/Tooltip.cs`
- NuGet 包：`AwAUI.Arc`
