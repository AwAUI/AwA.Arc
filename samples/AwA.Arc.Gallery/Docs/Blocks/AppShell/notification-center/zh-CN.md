---
title: "通知中心 (NotificationCenter)"
summary: "集中展示工作区更新的通知面板，支持全部/未读/提及筛选、时间分组、已读状态切换与行内详情展开。"
---

<Demo name="Notification center" />

## 何时使用

`NotificationCenter` 为需要稍后跟进的工作区动态提供集中收件箱。与几秒后自动消失的轻提示不同，它将 `NotificationEntry` 按时间分组（如 `"Today"`、`"Earlier"`）持久化呈现，提供带实时计数的 `All` / `Unread` / `Mentions` 胶囊筛选，支持单条或全部标为已读，并允许在原位展开单条通知的补充详情。

- **协作工具中的提及与评审请求**：通过 `IsUnread` 加粗对比、语义圆点与 `Mentions` 筛选标签，让团队成员第一时间定位 `@` 提及通知。
- **后台任务与上线通知**：使用 `Success` 或 `Warning` 语义色调呈现部署结果（如 `"Production deploy succeeded"`），将关键摘要放在列表、将耗时与区域详情收进可展开区块。
- **运维值班与系统提醒**：按 `"Today"` 与 `"Earlier"` 分组归档提醒，支持逐条展开检查上下文而无需跳离当前工作台。

## 何时不用

- **保存或复制操作后的瞬时确认**：请使用 [轻提示](/arc/toast)，它会在提示后自动消失，不占用通知列表。
- **当前页面必须立即修正的阻塞性错误**：请使用 [警告提示](/arc/alert)，直接固定在受影响的表单或面板附近。
- **需要挂在应用顶栏的铃铛弹出浮层**：请使用 [活动通知中心](/arc/activity-notification-center)，它提供带未读角标的 `NotificationCenterMode.Popover` 铃铛触发器。
- **带输入框与多轮回复的对话流**：请使用 [聊天线程](/arc/chat-thread)。
- **单条记录或故障的完整时间线历史**：请使用 [时间线](/arc/timeline) 或 [表格](/arc/table)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<NotificationCenter Items="@_notifications" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<NotificationCenter.NotificationEntry> items =
[
    new("n1", "Maya Lin 在 PR #418 中提到了你",
        "请在打 v2.4 标签前确认令牌刷新的边界情况。",
        "改动涉及 AuthTokenStore.cs 第 84-112 行，CI 已全部通过。",
        "Maya Lin", "6 分钟前", "今天",
        IsMention: true, IsUnread: true, BlockStatusTone.Accent, ArcIcons.AtSign),
    new("n2", "生产环境部署成功",
        "awaui-api v2.4.1 已零报错发布至 4 个区域。",
        "金丝雀发布耗时 3 分 12 秒，p95 延迟稳定在 38ms。",
        "Deploy Bot", "42 分钟前", "今天",
        IsMention: false, IsUnread: true, BlockStatusTone.Success, ArcIcons.CircleCheck),
];

var center = new NotificationCenter
{
    Items = items,
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏**：通过 `BlockParts.HeaderBar` 展示 `Bell` 图标、`"Notifications"` 标题、动态未读数副标题（`"<N> unread updates"` 或 `"All caught up"`），以及无未读项时自动禁用的 `"Mark all read"` 幽灵按钮。
2. **视图筛选栏**：提供 `All`、`Unread` 与 `Mentions` 三个 `BlockParts.PillButton` 切换胶囊，各自附带实时计数。
3. **分组通知列表**：按 `NotificationEntry.Group`（如 `"Today"`、`"Earlier"`）分组展示。每行会在 `Avatar` 右下角显示 `16px` 语义色调图标角标（`NotificationEntry.Icon`）；未读行带有浅强调底色（`bg-accent-subtle/20`）、加粗标题以及标题旁的 `8px` 语义圆点（`ToneDotClass`）。
4. **行操作与展开详情**：每行右侧提供 `"Mark read"` / `"Unread"` 切换按钮与折叠箭头按钮；同一时间只展开一条通知的 `Detail` 详情框。
5. **空视图状态**：当当前筛选视图无匹配项时，居中显示 `EmptyState`（`BellOff` 图标与 `"No notifications here"`）。

### 最佳实践

- **确保 `Id` 唯一且稳定**：每条通知的初始未读状态由 `NotificationEntry.IsUnread` 决定，用户通过 `"Mark read"`、`"Unread"` 或 `"Mark all read"` 触发的状态覆盖与行展开状态均按 `NotificationEntry.Id` 追踪。
- **让 `Title` 与 `Summary` 一眼可读**：将版本号、耗时或文件路径等辅助排查细节放入 `Detail`，在需要时再展开阅读。
- **一致地分配 `Tone` 语义色**：`@` 提及用 `Accent`，上线成功用 `Success`，配额预警用 `Warning`，故障失败用 `Danger`。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-notification-center` 卡片根容器（默认 `max-w-2xl w-full`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 通知行通过 `.arc-app-row` 在背景色与边框切换时执行 `140ms`（`--ease-arc-standard`）平滑过渡，响应悬停与已读状态变更。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放标准过渡；**Reduced** 简化为 `120ms` 透明度渐隐；**Off** 立即切换至目标状态。

## 无障碍与键盘

- 筛选胶囊（`All`、`Unread`、`Mentions`）维护 `aria-pressed="true" | "false"`，无未读通知时 `"Mark all read"` 按钮进入原生禁用状态，每行右侧详情折叠按钮自动设置 `type="button"`、`aria-label="Details for {Title}"` 与 `aria-expanded="true" | "false"`。
- 内置 `BlockAnnouncer` 实时区域（`role="status"`、`aria-live="polite"`）会在操作后播报 `"Marked all notifications as read"`、`"Marked read"` 或 `"Marked unread"`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `"Mark all read"`、筛选胶囊、各行 `"Mark read"` / `"Unread"` 与展开按钮间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的筛选胶囊、已读切换按钮或详情展开按钮。 |

## API 参考

`NotificationCenter` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<NotificationEntry>` | `5 items` | 按 `Group` 分组展示的通知条目集合，支持 `All` / `Unread` / `Mentions` 筛选与详情展开。 |
| `Class` | `string?` | `null` | 合并到组件根容器（默认 `max-w-2xl w-full`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `BlockStatusTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 中性灰圆点，用于常规系统后台更新。 |
| `Accent` | `1` | 品牌强调色圆点，突出显示 `@` 提及或共享资源动态。 |
| `Success` | `2` | 成功绿色圆点，用于发布完成、任务通过等正向通知。 |
| `Warning` | `3` | 警告琥珀色圆点，提示阈值预警或待确认事项。 |
| `Danger` | `4` | 危险红色圆点，保留给失败操作或紧急故障告警。 |

### `NotificationEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 通知唯一标识符，用于追踪已读状态与展开状态。 |
| `Title` | `string` | `—` | 主标题文案，未读时加粗显示，已读后转为中等字重。 |
| `Summary` | `string` | `—` | 显示在标题下方的简短摘要内容。 |
| `Detail` | `string` | `—` | 展开该行后在缩进提示框中展示的完整上下文详情。 |
| `Actor` | `string` | `—` | 触发通知的人员或机器人名称，用于生成左侧 `Avatar` 与元信息行。 |
| `Timestamp` | `string` | `—` | 与 `Actor` 并排展示的时间标签（如 `"6m ago"`、`"Yesterday"`）。 |
| `Group` | `string` | `—` | 分组标题（如 `"Today"`、`"Earlier"`）。 |
| `IsMention` | `bool` | `—` | 为 `true` 时将条目计入 `Mentions` 筛选视图及计数。 |
| `IsUnread` | `bool` | `—` | 标识通知初始未读状态的模型字段。 |
| `Tone` | `BlockStatusTone` | `—` | 应用于未读状态圆点的语义色调。 |
| `Icon` | `SvgDocument` | `—` | 与通知类别关联的图标。 |

## 相关组件

- [活动通知中心](/arc/activity-notification-center)：同时支持内联面板与顶栏铃铛弹出层的核心组件版本。
- [轻提示](/arc/toast)：操作完成后自动消失的瞬时反馈横幅。
- [警告提示](/arc/alert)：固定在页面内容旁、需要用户关注的局部错误或警告栏。
- [收件箱侧边栏](/arc/inbox-sidebar)：带文件夹、未读数与彩色标签的邮件导航侧边栏。
- [时间线](/arc/timeline)：按时间顺序展示单条记录或故障的事件流。
- [聊天线程](/arc/chat-thread)：包含输入编辑区与多轮回复的对话组件。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/NotificationCenter.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
