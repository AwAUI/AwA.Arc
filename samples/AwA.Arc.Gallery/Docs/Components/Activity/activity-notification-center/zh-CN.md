---
title: "通知中心"
summary: "持久化的收件箱式通知中心，支持分类标签页、未读角标、铃铛弹出层模式、分页加载与批量已读操作。"
---

<Demo name="Inline inbox panel" />

## 何时使用

`AwA.Arc.NotificationCenter` 用于承接需要等待用户查看和处理的持久化更新。与几秒后自动消失的轻提示不同，通知中心会持续保留这些更新——提供分类筛选标签页、未读状态指示、批量勾选、分页加载，以及内联收件箱面板或带浮动弹出层的铃铛按钮两种形态。

- **提及与代码评审请求**：当你在处理其他工作时，同事在拉取请求中请求你评审或在讨论中提及你；更新会带着未读角标留在收件箱中，直到你点击查看或标为已读。
- **已完成的后台任务与 CI 流水线**：构建、数据导出或模型评估在用户离开当前页面期间完成；`"Build #412 passed"` 会连同时间戳和严重级别图标一并保留，方便随时回看。
- **系统与配额警告**：存储容量逼近上限、证书即将过期或构建缓存达到阈值时，通过 `NotificationSeverity.Warning` 或 `NotificationSeverity.Danger` 突出提示，与日常通知区分开。
- **应用外壳顶栏收件箱**：在导航栏中使用 `NotificationCenterMode.Popover`，让用户无需离开当前页面即可一眼看到未读数并打开收件箱进行清理。

## 何时不用

- **无需后续操作的简短确认**，例如“设置已保存”：请使用 [轻提示（Toast）](/arc/toast)，它会在短暂展示后自动消失。
- **用户必须立即处理的页面级故障**，例如结账页支付失败：请在出错位置附近使用 [警告提示（Alert）](/arc/alert)，确保问题解决前始终可见。
- **单条记录或发布流水线的有序事件历史**：请使用 [时间线（Timeline）](/arc/timeline) 沿导轨按时间顺序展示里程碑。
- **附着在文档或工单上的往复讨论与回复**：当需要行内回复框和表情回应时，请使用 [评论线程（Comment thread）](/arc/comment-thread) 或 [对话线程（Chat thread）](/arc/chat-thread)。
- **导航项上仅需展示一个数量或状态**：如果不需要通知列表，请直接使用 [徽标（Badge）](/arc/badge)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<NotificationCenter Title="收件箱"
                    Mode="NotificationCenterMode.Panel"
                    Items="@_notifications"
                    Categories="@_categories"
                    PageSize="5"
                    AllowBatchSelection="true"
                    OnItemClick="@HandleOpenNotification"
                    OnMarkAllRead="@HandleMarkAllRead" />
```

### 命令式 C# 用法

```csharp
var center = new NotificationCenter
{
    Title = "通知",
    Mode = NotificationCenterMode.Popover,
    PopoverSide = Side.Bottom,
    PopoverAlign = PopperAlign.End,
    MaxBadgeCount = 99,
    Items = notifications,
    Categories =
    [
        new NotificationCategory("ci", "CI"),
        new NotificationCategory("review", "评审"),
        new NotificationCategory("system", "系统"),
    ],
    ReadIds = readIds,
    ReadIdsChanged = next => UpdateReadState(next),
    OnItemClick = item => NavigateTo(item.TargetUrl),
    OnClearRead = () => ArchiveReadItems(),
};
```

## 示例

### 铃铛弹出触发器

将 `Mode` 设为 `NotificationCenterMode.Popover`，即可渲染为紧凑的铃铛图标按钮及实时未读数角标（超过 `MaxBadgeCount` 时显示为 `"99+"` 或 `"9+"`）。点击铃铛后，完整的通知收件箱会在由 `PopoverSide` 与 `PopoverAlign` 定位的浮动 `Popover` 中展开。

<Demo name="Bell popover trigger" />

## 结构与状态

### 结构

1. **铃铛触发按钮（`Mode = Popover`）**：36 px 方形按钮（`arc-notification-trigger`），内含铃铛图标以及在未读数大于 0 时显示的危险色胶囊角标（`arc-notification-badge`）。
2. **顶部标题栏**：显示 `Title`、未读数胶囊、“All status / Unread”切换按钮（`arc-notification-unread-toggle`）、“Mark all read”以及“Clear read”。
3. **分类标签页**：当存在多个分类时，根据 `Categories` 或从 `Items` 自动提取生成标签页，并在每个标签旁展示该分类的未读数。
4. **批量操作栏**：当 `AllowBatchSelection` 为 `true` 且选中了一行或多行时出现，提供“Mark read”（标记所选未读项）和“Cancel”（清空选择）。
5. **通知行**：包含可选的多选复选框、按严重级别着色的图标胶囊（或自定义 `Icon`）、标题与未读圆点、可选 `Body`、元信息（`Actor`、`Timestamp`、`ActionLabel`），以及每行右侧的快捷已读按钮。
6. **底部分页**：当客户端 `PageSize` 截断仍有剩余项或 `HasMore` 为 `true` 时，展示“Load more”按钮。

### 受控与非受控状态

- **已读状态（`ReadIds` / `ReadIdsChanged`）**：将 `ReadIds` 保留为 `null` 时，`NotificationCenter` 会在内部维护已读与已清除集合（初始值来自每个 `NotificationItem.IsRead`）。传入受控的 `ReadIds` 并监听 `ReadIdsChanged`、`OnMarkRead`、`OnMarkBatchRead`、`OnMarkAllRead` 与 `OnClearRead`，即可将状态变更持久化到服务端或本地存储。
- **弹出层展开状态（`Open` / `DefaultOpen` / `OpenChanged`）**：在 `NotificationCenterMode.Popover` 模式下同时支持受控（`Open`）与非受控（`DefaultOpen`）生命周期。
- **异步加载与错误状态**：设置 `IsLoading` 可展示加载指示（`role="status"`、`aria-busy="true"`）；设置 `ErrorMessage` 与 `OnRetry` 可展示带重试按钮的错误警告（`role="alert"`）；设置 `EmptyText` 可自定义筛选为空时的提示文案。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 为每一条 `NotificationItem` 提供稳定且唯一的 `Id`，确保刷新列表时勾选状态、已读状态与键值复用保持一致。
- 保持 `Title` 简短明确、突出结果（例如 `"Build #412 passed"`），将次要上下文放在 `Body`、`Actor` 和 `Timestamp` 中。
- 中等规模的本地列表可使用 `PageSize` 客户端分页；服务端增量列表可结合 `HasMore`、`LoadingMore` 与 `OnLoadMore`。
- 使用 `Popover` 模式时，请在铃铛按钮右上角预留足够边距，避免未读角标被外层 `overflow-hidden` 容器裁切。

## 动效

- 按钮、分类标签与通知行的悬停、聚焦和选中态采用平滑的颜色过渡，避免产生布局抖动。
- 在 `Popover` 模式下，浮动面板的展开与收起由 Arc 的 [弹出层（Popover）](/arc/popover) 驱动，并遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 与 **Off**）。

## 无障碍与键盘

- **语义角色**：面板使用 `role="region"` 并以 `Title` 作为 `aria-label`；分类栏使用 `role="tablist"` 与带 `aria-selected` 的 `role="tab"`；列表使用 `role="list"` 与 `role="listitem"`；复选框使用 `role="checkbox"` 与 `aria-checked`；加载态使用 `role="status"`（`aria-busy="true"`），错误态使用 `role="alert"`。
- **实时播报**：未读角标带有 `aria-live="polite"`，辅助技术会在未读数变化时温和播报而不会抢占焦点。
- **触发器命名**：在 `Popover` 模式下，铃铛按钮会自动生成 `"Notifications (N unread)"` 或 `"Notifications"` 的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在铃铛按钮、顶部操作按钮、分类标签、行复选框、通知行与“Load more”按钮之间顺序移动焦点。 |
| `Enter` 或 `Space` | 激活当前聚焦的按钮、切换复选框或未读筛选，或在聚焦通知行时触发 `OnItemClick`（并自动标为已读）。 |
| `Escape` | 在 `NotificationCenterMode.Popover` 模式下关闭已打开的弹出层并将焦点归还铃铛按钮。 |

## API 参考

`AwA.Arc.NotificationCenter` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowBatchSelection` | `bool` | `true` | 是否显示多选复选框以支持批量标记已读。 |
| `AutoMarkReadOnClick` | `bool` | `true` | 点击通知行时是否自动标记为已读。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下弹出层的初始展开状态。 |
| `EmptyText` | `string` | `"You're all caught up."` | 当前筛选下没有通知时显示的空状态文案。 |
| `ErrorMessage` | `string?` | `null` | 可选错误提示文本，非空时渲染错误状态与重试入口。 |
| `HasMore` | `bool` | `false` | 受控标志，指示服务端是否还有更多通知可加载。 |
| `IsLoading` | `bool` | `false` | 是否显示初始加载状态。 |
| `LoadingMore` | `bool` | `false` | 通过 `OnLoadMore` 加载下一页时的忙碌状态。 |
| `MaxBadgeCount` | `int` | `99` | 未读角标上限，超出后显示为 `"N+"`。 |
| `Mode` | `NotificationCenterMode` | `Panel` | 展示模式：内联 `Panel` 或铃铛 `Popover`。 |
| `Open` | `bool?` | `null` | `Mode` 为 `Popover` 时的受控展开状态。 |
| `PageSize` | `int` | `0` | 客户端每页展示条数（`0` 表示全部展示，除非设置了 `HasMore`）。 |
| `PopoverAlign` | `PopperAlign` | `PopperAlign.End` | `Mode` 为 `Popover` 时弹出层的对齐方式。 |
| `PopoverSide` | `Side` | `Side.Bottom` | `Mode` 为 `Popover` 时弹出层的弹出方向。 |
| `Title` | `string` | `"Notifications"` | 面板标题文本及区域无障碍名称。 |
| `Categories` | `IReadOnlyList<NotificationCategory>?` | `Auto` | 可选分类筛选标签；为 `null` 时从 `Items` 自动提取。 |
| `Items` | `IReadOnlyList<NotificationItem>` | `[]` | 要展示的通知记录列表（建议最新在前）。 |
| `ReadIds` | `IReadOnlyCollection<string>?` | `null` | 受控已读通知 ID 集合；留 `null` 则由组件内部维护。 |
| `OnClearRead` | `Action?` | `null` | 点击“Clear read”时触发。 |
| `OnItemClick` | `Action<NotificationItem>?` | `null` | 点击某条通知行时触发。 |
| `OnLoadMore` | `Action?` | `null` | 点击“Load more”时触发。 |
| `OnMarkAllRead` | `Action?` | `null` | 点击“Mark all read”时触发。 |
| `OnMarkBatchRead` | `Action<IReadOnlyList<string>>?` | `null` | 批量标记所选通知为已读时触发。 |
| `OnMarkRead` | `Action<string>?` | `null` | 单条通知被标记为已读时触发。 |
| `OnRetry` | `Action?` | `null` | 在错误状态点击重试按钮时触发。 |
| `OpenChanged` | `Action<bool>?` | `null` | 弹出层展开状态变化时触发。 |
| `ReadIdsChanged` | `Action<IReadOnlySet<string>>?` | `null` | 已读 ID 集合发生变化时携带最新集合触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |

## 配套类型

### `NotificationCategory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的分类标识符，与 `NotificationItem.Category` 匹配。 |
| `Label` | `string` | `—` | 展示在分类筛选标签页上的文本。 |

### `NotificationCenterMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Panel` | `0` | 将收件箱面板直接内联渲染在当前布局中。 |
| `Popover` | `1` | 渲染带未读角标的铃铛触发按钮，点击后在浮动 `Popover` 中打开收件箱。 |

### `NotificationItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于已读追踪、多选与列表键值复用的稳定唯一标识。 |
| `Title` | `string` | `—` | 通知行展示的主标题。 |
| `Body` | `string?` | `null` | 显示在标题下方的可选正文补充说明。 |
| `Category` | `string` | `"general"` | 用于分类标签页筛选与未读统计的分类键。 |
| `Timestamp` | `string?` | `null` | 预格式化的相对或绝对时间文本（如 `"2m ago"`）。 |
| `IsRead` | `bool` | `false` | 非受控模式下的初始已读状态。 |
| `Severity` | `NotificationSeverity` | `Info` | 决定默认图标与颜色语气的语义严重级别。 |
| `TargetUrl` | `string?` | `null` | 可选跳转目标地址，供 `OnItemClick` 处理程序读取。 |
| `ActionLabel` | `string?` | `null` | 显示在元信息行中的可选操作提示文本。 |
| `Icon` | `SvgDocument?` | `null` | 覆盖默认严重级别图标的自定义 SVG 图标。 |
| `Actor` | `string?` | `null` | 显示在元信息行中的可选触发人或服务名称。 |

### `NotificationSeverity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Info` | `0` | 常规信息更新，使用强调色与信息图标。 |
| `Success` | `1` | 成功或已完成结果，使用成功色与勾选圆圈图标。 |
| `Warning` | `2` | 阈值提醒或待关注事项，使用警告色与三角感叹号图标。 |
| `Danger` | `3` | 错误或严重告警，使用危险色与错误圆圈图标。 |

## 相关组件

- [时间线（Timeline）](/arc/timeline)：带有语义色里程碑节点、连接导轨与时间戳的纵向活动流。
- [评论线程（Comment thread）](/arc/comment-thread)：支持头像、时间戳与行内回复框的嵌套讨论串。
- [弹出层（Popover）](/arc/popover)：`NotificationCenterMode.Popover` 所使用的浮动锚定容器。
- [轻提示（Toast）](/arc/toast)：用于无需持久化保留的瞬时操作反馈。

## 源码

- `src/AwA.Arc.Extras/Activity/NotificationCenter.cs`
- NuGet 包：`AwAUI.Arc`
