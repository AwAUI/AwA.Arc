---
title: "展开式按钮组"
summary: "紧凑的图标胶囊组：静止时展示默认项标签，指针悬停或键盘聚焦时对应按钮沿 Morph 弹簧平滑展开文字并推开邻居，支持原地异步加载与对勾确认。"
---

<Demo name="Message & File Actions" />

## 何时使用

`ExpandingButtonGroup` 将三到六个相关的图标操作收纳在一个紧凑胶囊中。静止状态下，由 `DefaultExpandedId`（或自动回退到第一个未禁用项）展开展示文字，其余操作以纯图标形式呈现；当指针悬停或键盘焦点移动过去时，当前项通过 `ArcSpring.Morph` 弹簧平滑展开标签并顺滑推开相邻按钮。配置了 `DoneLabel` 的项还会在执行完成后原地绘制 `ArcStrokeDraw` 对勾并保持 `ConfirmDurationMs`（默认 `1400` ms）。

- **消息与工单操作栏**：在客服工单或团队消息下方放置回复、归档（`DoneLabel: "已归档"`）与删除（`IsDanger: true`），默认展开最常用的“回复”以直接提示交互意图。
- **紧凑文件列表与表格行工具栏**：设置 `Size="ControlSize.Small"`（`28px` 高度）放置下载、分享与删除等高频操作，契合密集表格行高。
- **卡片快捷操作条**：在动态帖子或看板任务卡片上提供一组图标操作，悬停或聚焦时即时展示说明文字，平时保持极简占地。
- **异步原地确认**：为 `ExpandingButtonItem` 传入返回 `Task<bool>` 的 `OnSelectAsync`；返回 `true` 时触发 `DoneLabel` 成功确认，返回 `false` 或抛出异常则跳过确认。

## 何时不用

- **需要保持选中状态的选择项（如列表 / 看板视图切换）**：请使用 [分段控制器](/arc/segmented-control) 或 [切换组](/arc/toggle-group)。
- **空间充裕的一两个独立操作**：直接使用带文字的 [按钮](/arc/button)，无需悬停探索标签。
- **超过六个以上的操作**：请收纳进 [下拉菜单](/arc/dropdown-menu)，避免胶囊横向过长或拥挤。
- **需要所有按钮始终同时显示标签或带快捷键提示托盘**：请使用 [按钮组](/arc/button-group) 或 [浮动按钮组](/arc/floating-button-group)。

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

<ExpandingButtonGroup Label="消息操作"
                      DefaultExpandedId="reply"
                      Size="ControlSize.Medium"
                      ConfirmDurationMs="1400"
                      Items="@_items"
                      OnAction="item => lastAction = item.Label" />

@code {
    string lastAction = "";

    readonly ExpandingButtonItem[] _items =
    [
        new("reply", "回复", ArcIcons.Reply, OnSelect: () => { }),
        new("archive", "归档", ArcIcons.Archive, OnSelectAsync: async () => { await Task.Delay(350); return true; }, DoneLabel: "已归档"),
        new("delete", "删除", ArcIcons.Trash2, DoneLabel: "已删除", IsDanger: true),
    ];
}
```

### 命令式 C# 用法

```csharp
var group = new ExpandingButtonGroup
{
    Label = "文件操作",
    Size = ControlSize.Small,
    DefaultExpandedId = "download",
    Items =
    [
        new ExpandingButtonItem("download", "下载", ArcIcons.Download),
        new ExpandingButtonItem("share", "分享", ArcIcons.Share2, DoneLabel: "已复制"),
        new ExpandingButtonItem("delete", "删除", ArcIcons.Trash2, DoneLabel: "已删除", IsDanger: true),
    ],
};
```

## 结构与状态

### 结构组成

1. **工具栏胶囊（`role="toolbar"`）**：带圆角边框的表面容器（`rounded-pill border border-border bg-surface p-1 shadow-resting`），通过 `aria-label` 绑定 `Label`。
2. **分段按钮（`data-slot="arc-expanding-item"`）**：`36px` 高（`Size == ControlSize.Small` 时为 `28px`），内部含 `ArcBlurSwap` 图标槽（`16px` / `14px`），在 `item.Icon`、异步加载 `ArcSpinner` 与完成 `ArcStrokeDraw` 对勾之间平滑切换。
3. **动态宽度标签裁剪槽**：内部通过 `inline-grid` 同时测量 `item.Label` 与 `item.DoneLabel` 的最大宽度确保确认时不改变段宽，再由 `MotionValue` 驱动容器宽度在 `0` 与 `_naturalLabelWidth` 之间平滑过渡。

### 展开优先级与状态

- **展开优先级**：`busyId ?? doneId ?? hovered ?? focused ?? restId` —— 正在异步执行或展示 `DoneLabel` 的项优先保持展开，其次是指针悬停项、键盘聚焦项，最后回退到 `DefaultExpandedId`（或首个未禁用项）。
- **危险与确认色调**：`IsDanger="true"` 的项在展开时呈 `bg-danger-subtle text-danger`；确认完成态切换为 `bg-success-subtle text-success`。
- **禁用项**：设置 `Disabled="true"` 后该项不透明度降至 `45%` 并阻止点击激活，同时保持结构完整。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **Morph 宽度弹簧**：每个分段通过 `MotionValue.AnimateTo(..., ArcSpring.Morph)` 直接更新裁剪槽宽度与不透明度，平滑推开邻居而不触发父组件整树重绘。
- **图标与文案过渡**：`ArcBlurSwap`（`ArcSwapMode.Pop`）切换常规图标、加载环与 `ArcStrokeDraw`（`ArcSpring.Snappy`）对勾；文案通过 `ArcSwapMode.BlurSwap` 在 `Label` 与 `DoneLabel` 之间交叉过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧展开与描边动画，**Reduced** 与 **Off** 立即将标签宽度跳转到目标值而不播放弹簧过渡。

## 无障碍与键盘

- 根容器暴露 `role="toolbar"` 与源自 `Label` 的 `aria-label`，并附带 `data-expanded` 属性记录当前展开项 `Id`。
- 每个分段渲染为 `<button type="button">`，其 `aria-label` 始终为 `item.Label`，而动态展开的视觉标签容器带有 `aria-hidden="true"`，防止展开收起时屏幕阅读器重复朗读。
- 所有未禁用分段均支持 `Tab` / `Shift+Tab` 聚焦（带 `focus-visible:ring-2`）以及 `Enter` / `Space` 激活。

## API 参考

`ExpandingButtonGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ConfirmDurationMs` | `int` | `1400` | 原地 `ArcStrokeDraw` 对勾与 `DoneLabel` 保持显示的毫秒数。 |
| `DefaultExpandedId` | `string?` | `null` | 静止时默认展开的项 `Id`；未指定时自动取第一个未禁用项。 |
| `Items` | `IReadOnlyList<ExpandingButtonItem>` | `[]` | 渲染在胶囊中的图标操作项列表。 |
| `Label` | `string` | `"Actions"` | 分配给根工具栏 `aria-label` 的无障碍名称。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 胶囊分段高度规格（`Small` 为 `28px`，`Medium` 为 `36px`，`Large` 同 `Medium`）。 |
| `OnAction` | `Action<ExpandingButtonItem>?` | `null` | 任意未禁用项被激活时触发的回调（先于单项自身的 `OnSelect` / `OnSelectAsync`）。 |
| `Class` | `string?` | `null` | 合并到工具栏根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ExpandingButtonItem`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪悬停、聚焦、默认展开与确认状态的唯一标识。 |
| `Label` | `string` | `—` | 展开时显示的文字以及按钮的 `aria-label` 无障碍名称。 |
| `Icon` | `SvgDocument` | `—` | 分段图标，在 `Medium` 下渲染为 `16px`，`Small` 下为 `14px`。 |
| `OnSelect` | `Action?` | `null` | 未配置 `OnSelectAsync` 时点击触发的同步回调。 |
| `OnSelectAsync` | `Func<Task<bool>>?` | `null` | 异步执行回调；返回 `true` 时显示 `DoneLabel` 确认，返回 `false` 或异常则跳过确认。 |
| `DoneLabel` | `string?` | `null` | 操作成功后配合绿色对勾显示的可选完成文案（通常为过去式）。 |
| `IsDanger` | `bool` | `false` | 展开时使用危险色文字与浅红底色以提示破坏性后果。 |
| `Disabled` | `bool` | `false` | 禁用该分段点击并降低视觉透明度。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `28px` 紧凑分段高度与 `14px` 图标，适合密集表格行。 |
| `Medium` | `1` | `36px` 标准分段高度与 `16px` 图标，适合卡片与消息线程。 |
| `Large` | `2` | 沿用 `Medium` 的 `36px` 胶囊分段比例。 |

## 相关组件

- [浮动按钮组](/arc/floating-button-group)：带共享滑动高亮与快捷键提示的独立按钮悬浮托盘。
- [按钮组](/arc/button-group)：标签始终可见的拼接式带边框相关操作组。
- [操作按钮](/arc/action-button)：带加载、成功与错误反馈的单次异步提交按钮。
- [分段控制器](/arc/segmented-control)：用于视图模式与筛选条件的持久单选控制器。
- [下拉菜单](/arc/dropdown-menu)：需要收纳六个以上操作项时的弹出命令菜单。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ExpandingButtonGroup.cs`
- NuGet 包：`AwAUI.Arc`
