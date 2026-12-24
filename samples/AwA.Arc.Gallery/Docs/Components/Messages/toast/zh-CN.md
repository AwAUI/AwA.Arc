---
title: "轻提示堆叠"
summary: "带自动计时关闭、语义色调与行内操作按钮的 FIFO 响应式通知堆叠队列。"
---

<Demo name="From Anywhere" />

## 何时使用

`ToastStack` 渲染由响应式 `ToastStore` 驱动、锚定在视口边缘的景深堆叠通知队列。最新到达的通知始终位于最前方，较早的卡片整齐收拢在后方；当指针悬停或键盘焦点进入堆叠时，所有可见卡片会平滑展开成列表，并暂停由 `UIClock` 驱动的自动关闭计时器。

- **后台任务完成通知**：在异步导出、构建或同步完成后播报“导出已就绪”或“同步失败”，不抢占用户正在输入的工作焦点。
- **带行内撤销的可逆操作**：发送“会话已归档”并附带“撤销”按钮（`ActionLabel` / `OnAction`），用户点击后即可恢复并弹出后续确认。
- **原位更新加载状态**：传入显式 `Id` 调用 `ToastStore.Show(new ToastOptions { Id = "upload", Tone = ToastTone.Loading, DurationMs = 0 })`，任务完成后再用相同 `Id` 调用 `Show` 原位替换为成功或失败结果。
- **多来源统一通知中心**：将来自各模块与命令回调的成功、提示、警告和错误统一汇入应用根部的同一个 `ToastStore`。

## 何时不用

- **无需队列的独立内联通知卡片**：请直接使用 [轻提示](/arc/toast-card)。
- **必须长期留在页面上直至问题解决的消息**（如扣款失败或配额超限）：请使用 [警告提示](/arc/alert)，因为堆叠通知会自动定时关闭并将旧消息折叠到后方。
- **必须阻断流程并等待用户确认的决策**：请使用 [对话框](/arc/dialog)。
- **固定在全站顶部的发布或维护公告条**：请使用 [公告栏](/arc/announcement-bar)。
- **专用带倒计时撤销条**：需要专门的撤销交互条时可参考 [撤销轻提示](/arc/undo-toast)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

在应用根节点附近挂载单个 `<ToastStack>` 并传入共享的 `ToastStore`，即可在任意功能或回调中调用 `Show`、`Dismiss` 或 `Clear`。

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">成功</Button>
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">信息</Button>
    <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">带撤销</Button>
</div>

<ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" VisibleToasts="3" />

@code {
    readonly ToastStore _toasts = new();

    void NotifySuccess() => _toasts.Show("版本已发布", "构建 #418 已上线。", ToastTone.Success);
    void NotifyInfo() => _toasts.Show("有可用更新", "AwA.Arc v0.2.0 已准备就绪。", ToastTone.Info);
    void NotifyUndo() => _toasts.Show(new ToastOptions
    {
        Title = "会话已归档",
        Description = "已移至归档文件夹。",
        ActionLabel = "撤销",
        DurationMs = 6000,
        OnAction = () => _toasts.Show("已恢复", tone: ToastTone.Success),
    });
}
```

### C# 组合与原位更新用法

```csharp
var toasts = new ToastStore();

// 在应用根部挂载一次：
new ToastStack
{
    Store = toasts,
    Position = ToastPosition.BottomRight,
    VisibleToasts = 3,
};

// 发送持续存在的加载提示，并在完成后通过同一 Id 原位替换：
string id = toasts.Show(new ToastOptions
{
    Id = "csv-export",
    Title = "正在导出发票",
    Description = "正在整理 412 条记录...",
    Tone = ToastTone.Loading,
    DurationMs = 0, // <= 0 表示禁用自动关闭，直到被更新或手动关闭
});

// 导出完成后原位更新：
toasts.Show(new ToastOptions
{
    Id = id,
    Title = "导出已就绪",
    Description = "共 412 张发票，1.8 MB。",
    Tone = ToastTone.Success,
    ActionLabel = "下载",
    DurationMs = 5000,
    OnAction = () => OpenExportFile(),
});
```

## 结构与状态

1. **浮层区域**（`data-slot="arc-toast-stack"`）：挂载在 `Portal`（`OverlayZOrder.Toast`）内，角色为 `Role.Region`（`aria-label="Notifications"`），宽 `360px`（`max-w-[calc(100vw-2rem)]`），通过 `Position` 锚定在视口四角或上下居中位置。
2. **景深堆叠卡片**（`data-slot="arc-toast"`）：收起时最新卡片位于最前（`depth = 0`，`bg-surface-raised shadow-floating`），最多 `VisibleToasts - 1` 张较早卡片按每层 `14px` 纵向错位与 `-0.05` 缩放叠放在后方（`bg-surface-muted shadow-raised`）。
3. **悬停/聚焦展开**：当指针移入或焦点进入堆叠时，设置 `data-expanded="true"` 与 `data-paused="true"`，依据实测高度按 `10px` 间距展开所有卡片，并暂停所有 `UIClock` 自动关闭计时器，直到指针和焦点离开。
4. **卡片内容**：包含 `18px` 语义图标（`ToastTone.Loading` 时显示旋转 `ArcSpinner`）、`Title`、可选 `Description`、可选行内 `ActionLabel` 按钮（点击后执行 `OnAction` 并关闭该条）以及可选 `Dismissible` 关闭按钮（`"Dismiss notification"`）。
5. **滑动关闭**：水平拖动可关闭卡片（位移 `>= 88px`，或滑动速度 `>= 420 px/s` 且位移 `>= 24px`）即可直接移除该条，拖动过程不触发 DOM 重建。

### 文案规范与最佳实践

- `Title` 使用简短的过去时陈述（如“版本已发布”“草稿已保存”），将数量、去向或后续步骤放入 `Description`。
- 使用 `ToastTone.Loading`（`DurationMs <= 0`）时，务必在异步任务结束（成功或失败）后通过相同 `Id` 更新或 `Dismiss`，避免加载动画常驻屏幕。
- 按语义选择 `ToastTone`：`Default` 用于常规保存，`Info` 用于更新提示，`Success` 用于完成确认，`Warning` 用于容量告警，`Danger` 用于失败通知，`Loading` 用于进行中任务。
- 避免在每次轮询或每次按键时高频弹出新卡片；可传入稳定 `Id` 原位更新同一条通知。

### 组合属性与设计令牌

`Class` 可将额外的 Tailwind/Arc 类合并到固定定位的堆叠容器上。所有定时关闭均由 AwAUI 的 `UIClock` 驱动，确保桌面端、无头测试与浏览器渲染帧之间的时间行为完全一致。

本组件引用的令牌：`--arc-accent`、`--arc-border`、`--arc-border-strong`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-secondary`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：新卡片通过 `animate-arc-toast-in` 进入，旧卡片按每层 `14px` 偏移与 `-0.05` 缩放退居后方，悬停或聚焦时平滑展开为列表；水平滑动手势直接作用于元素样式层以跟手响应速度。

## 无障碍与键盘

- **ARIA 角色**：堆叠容器使用 `Role.Region`（`aria-label="Notifications"`）。各卡片会根据语气自动分配角色：`ToastTone.Warning` 与 `ToastTone.Danger` 使用 `Role.Alert`，其余（`Default`、`Info`、`Success`、`Loading`）使用 `Role.Status`。
- **键盘导航**：`Tab` / `Shift+Tab` 可将焦点移入卡片的操作按钮与关闭按钮，焦点位于堆叠内时自动展开列表并暂停计时器；按 `Enter` 或 `Space` 激活当前聚焦按钮。

## API 参考

`ToastStack` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Store` | `ToastStore?` | `null` | 管理当前活跃 `ToastEntry` 列表与关闭状态的响应式存储。 |
| `Position` | `ToastPosition` | `ToastPosition.BottomRight` | 视口锚定位置（右上、右下、顶部居中或底部居中）。 |
| `VisibleToasts` | `int` | `3` | 收起状态下可见的最大堆叠层数；悬停或聚焦时会展开全部条目。 |
| `Class` | `string?` | `null` | 合并到堆叠容器上的额外 Tailwind/Arc 工具类。 |

## 配套类型

### `ToastStore` (class)

| 成员 | 签名 / 类型 | 说明 |
| --- | --- | --- |
| `Entries` | `ToastEntry[]` | 活跃轻提示条目的响应式快照（在 `Build()` 中读取会自动订阅变更）。 |
| `Peek()` | `IReadOnlyList<ToastEntry>` | 无副作用读取当前条目列表，不注册响应式依赖。 |
| `Show(ToastOptions)` | `string` | 入队新轻提示（若 `Id` 已存在则原地替换该条目），并返回其 `Id`。 |
| `Show(string, string?, ToastTone, int)` | `string` | 便捷重载：接收 `title`、可选 `description`、`tone`（默认 `Default`）与 `durationMs`（默认 `5000`）。 |
| `Dismiss(string)` | `void` | 移除与指定 `Id` 匹配的轻提示条目。 |
| `Clear()` | `void` | 清空存储中的所有活跃轻提示。 |

### `ToastOptions` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 可选显式标识符；省略时自动生成，复用同一 `Id` 可原地更新既有轻提示。 |
| `Title` | `string?` | `null` | 轻提示主标题文本。 |
| `Description` | `string?` | `null` | 标题下方的可选辅助描述。 |
| `Tone` | `ToastTone` | `ToastTone.Default` | 决定图标与边框/文字着色的语义色调。 |
| `ActionLabel` | `string?` | `null` | 渲染在卡片内的可选行内操作按钮文本。 |
| `OnAction` | `Action?` | `null` | 点击行内操作按钮时执行的回调（同时关闭该轻提示）。 |
| `DurationMs` | `int` | `5000` | 自动关闭延迟（毫秒）；小于等于 `0` 时禁用自动关闭。 |
| `Dismissible` | `bool` | `true` | 控制是否显示关闭按钮以及是否允许水平滑动关闭。 |

### `ToastEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 已解析的轻提示条目唯一标识符。 |
| `Title` | `string?` | `—` | 轻提示主标题。 |
| `Description` | `string?` | `—` | 可选辅助描述文本。 |
| `Tone` | `ToastTone` | `—` | 应用于图标与 ARIA 角色的语义色调。 |
| `ActionLabel` | `string?` | `—` | 可选行内操作按钮标签。 |
| `OnAction` | `Action?` | `—` | 点击行内操作按钮时触发的回调。 |
| `DurationMs` | `int` | `—` | 自动关闭超时毫秒数（`<= 0` 表示不自动关闭）。 |
| `Dismissible` | `bool` | `—` | 是否启用关闭按钮与滑动关闭手势。 |
| `CreatedAt` | `DateTimeOffset` | `—` | 创建或原地替换该条目时记录的 UTC 时间戳。 |

### `ToastPosition` (enum)

| 成员 | 数值 | 说明 |
| --- | --- | --- |
| `TopRight` | `0` | 锚定在视口右上角 `24px` 处。 |
| `BottomRight` | `1` | 锚定在视口右下角 `24px` 处（默认值）。 |
| `TopCenter` | `2` | 水平居中锚定在视口顶部 `24px` 处。 |
| `BottomCenter` | `3` | 水平居中锚定在视口底部 `24px` 处。 |

### `ToastTone` (enum)

| 成员 | 数值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 无默认图标的中性轻提示（`Role.Status`）。 |
| `Success` | `1` | 带 `text-success` 着色 `CircleCheck` 图标的成功提示。 |
| `Warning` | `2` | 带 `text-warning` 着色 `TriangleAlert` 图标的警示提示（`Role.Alert`）。 |
| `Danger` | `3` | 带 `text-danger` 着色 `CircleAlert` 图标的错误提示（`Role.Alert`）。 |
| `Info` | `4` | 带 `text-accent` 着色 `Info` 图标的信息提示。 |
| `Loading` | `5` | 渲染旋转 `ArcSpinner`（`LoaderCircle`）的进行中提示。 |

## 相关组件

- [轻提示](/arc/toast-card)：可独立使用的展示型与可关闭 Arc 轻提示卡片。
- [警告提示](/arc/alert)：适用于页面内容流中持久提示的语义横幅。
- [公告栏](/arc/announcement-bar)：带强调徽标、行动链接与关闭按钮的顶部全局公告条。
- [Cookie 同意](/arc/cookie-consent)：支持全部接受、拒绝可选项及分项开关的隐私同意横幅。
- [撤销轻提示](/arc/undo-toast)：带倒计时指示的专用撤销确认条。

## 源码

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet 包：`AwAUI.Arc`
