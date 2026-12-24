---
title: "按钮组"
summary: "将相关按钮沿水平或垂直方向组合在同一表面内，支持融合边框圆角、静止外框与零重建滑动悬停高亮。"
---

<Demo name="Document actions" />

## 何时使用

`ButtonGroup` 将作用于同一对象的 2 到 5 个相关 [按钮](/arc/button) 组合在统一的容器中。当 `Attached` 为 `true`（默认）时，子按钮共享同一个圆角边框与表面容器，悬停高亮会在按钮之间零重建平滑跟随；当 `Attached` 为 `false` 时，各按钮按 `gap-2`（`8px`）保持清晰间距排列。

- **文档与文件页头**：在演示文稿或合同页头右上角组合“分享”“复制”和“归档”，直观表达这些操作共同作用于当前文档。
- **缩放与视口控制**：将“缩小”、显示当前比例且可点击重置的“100%”以及“放大”连成一排，让数值紧邻调节按钮。
- **客服工单与回复操作栏**：在会话线程底部把“回复”“全部回复”和“转发”组织为一组连贯的操作条。
- **紧凑工具栏与侧边插入栏**：将 `Orientation` 设为 `Orientation.Vertical`，在画布或富文本编辑器旁纵向排列一组操作按钮。

## 何时不用

- **需要保持选中状态的选项（如视图模式或计费周期）**：请使用 [分段控制器](/arc/segmented-control) 或 [切换组](/arc/toggle-group)；`ButtonGroup` 中的按钮每次点击只执行动作，不记录选中状态。
- **一个主操作加上多个收纳在菜单中的备选项**：请使用 [分割按钮](/arc/split-button)，让最常用的默认动作始终突出。
- **在多个内容面板或视图之间切换**：请使用 [标签页](/arc/tabs)，它带有与面板联动的激活指示器。
- **需要悬浮在画布上、带快捷键提示或悬停展开文字的图标组**：请使用 [浮动按钮组](/arc/floating-button-group) 或 [展开式按钮组](/arc/expanding-button-group)。
- **过长的命令列表**：超过五个以上的动作会显得拥挤，请收纳进 [下拉菜单](/arc/dropdown-menu)。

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

<ButtonGroup Attached="true" Orientation="Orientation.Horizontal" aria-label="文档操作">
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Share()">分享</Button>
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Duplicate()">复制</Button>
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Archive()">归档</Button>
</ButtonGroup>
```

### 命令式 C# 用法

```csharp
var group = new ButtonGroup
{
    Orientation = Orientation.Horizontal,
    Attached = true,
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("分享")] },
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("复制")] },
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("归档")] },
    ],
};
```

## 示例

### 垂直布局与分离模式

将 `Orientation` 设为 `Orientation.Vertical` 可纵向堆叠按钮，或设置 `Attached="false"` 让各按钮以 `gap-2` 间距分离排列。

<Demo name="Vertical & Detached" />

## 结构与状态

### 结构组成

1. **容器节点**：`Attached` 为 `true` 时渲染为带 `rounded-control`、`border-border`、`bg-surface` 与 `shadow-resting` 的 `role="group"` 容器；为 `false` 时渲染为带 `gap-2` 间距的弹性容器。
2. **滑动高亮（`data-slot="arc-button-group-highlight"`）**：`Attached` 模式下，一个不拦截指针的 `Span`（`rounded-[14px] bg-surface-muted`）内缩 `3px` 贴合当前悬停按钮，并在 `OnPointerMove` 时通过直接样式覆写更新 `transform`、`width`、`height` 与 `opacity`，全程不触发组件重绘。
3. **子按钮**：放入标准的 Arc [按钮](/arc/button)（常用 `Ghost` 或 `Secondary` 搭配 `Small` / `Medium`），按 `flex-row` 或 `flex-col` 排列，并在键盘聚焦时通过 `focus-visible:z-20` 提升层级避免焦点环被遮挡。

### 方向与拼接模式

- **`Attached="true"`**（默认）：将相邻按钮整合进统一边框表面（`overflow-hidden rounded-control border`），并启用悬停滑动高亮。
- **`Attached="false"`**：移除公共外框与滑动高亮，各按钮以 `gap-2`（`8px`）间距独立排布。
- **`Orientation`**：`Orientation.Horizontal` 为横向行布局，`Orientation.Vertical` 为纵向列布局。

### 组合与通用属性

`Class` 将额外的 Tailwind/Arc 工具类合并到容器根元素，`Rest` 透传未匹配属性（如 `aria-label`），`Children` 接收任意按钮节点列表。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **零重建滑动高亮**：在 `Attached` 模式下，指针在子按钮间移动时直接通过元素样式覆写定位 `3px` 内缩的高亮层，不会增加 `BuildCount` 或重建 DOM；指针离开容器时 `opacity` 平滑回落为 `0`。
- **静止外框**：内部按钮各自响应按压反馈，而共享的按钮组外框保持稳定不动。

## 无障碍与键盘

- 默认设置 `role="group"`（除非通过 `Rest` 显式覆盖），并附带 `data-orientation` 与 `data-attached` 属性。
- 建议始终在 `ButtonGroup` 上提供清晰的 `aria-label`（如 `aria-label="文档操作"`），让屏幕阅读器在朗读单个按钮前先说明所属分组语义。
- 高亮层带有 `aria-hidden="true"`，不会对辅助技术造成干扰。
- 每个子 [按钮](/arc/button) 均保留在 `Tab` 顺序中，支持 `Enter` / `Space` 激活并显示独立的 `focus-visible` 焦点环。

## API 参考

`ButtonGroup` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Attached` | `bool` | `true` | 为 `true` 时在共享带边框表面中拼接按钮并启用滑动悬停高亮；为 `false` 时以 `gap-2` 分离排列。 |
| `Orientation` | `Orientation` | `Orientation.Horizontal` | 按钮组的排列方向（`Horizontal` 水平或 `Vertical` 垂直）。 |
| `Children` | `NodeList?` | `null` | 放置在按钮组内的子按钮节点列表。 |
| `Class` | `string?` | `null` | 合并到容器根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典（如 `aria-label`）。 |

## 配套类型

### `Orientation`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Horizontal` | `0` | 将子按钮沿水平方向并排排列。 |
| `Vertical` | `1` | 将子按钮沿垂直方向纵向堆叠。 |

## 相关组件

- [按钮](/arc/button)：支持五种视觉层级、按压弹簧缩放与加载状态的基础按钮。
- [浮动按钮组](/arc/floating-button-group)：带共享滑动高亮与快捷键提示的悬浮工具栏托盘。
- [展开式按钮组](/arc/expanding-button-group)：悬停或聚焦时在原位展开标签并确认的紧凑图标胶囊。
- [分割按钮](/arc/split-button)：主操作搭配下拉菜单以收纳相近备选命令。
- [分段控制器](/arc/segmented-control)：带滑动激活胶囊指示器的互斥选项选择器。
- [切换组](/arc/toggle-group)：支持单选或多选状态的连接式切换按钮组。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ButtonGroup.cs`
- NuGet 包：`AwAUI.Arc`
