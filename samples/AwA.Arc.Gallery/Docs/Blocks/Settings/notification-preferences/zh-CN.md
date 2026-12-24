---
title: "通知偏好"
summary: "按事件与投递渠道划分的通知路由矩阵，支持列头级联涟漪切换、单行静音、带保存对勾与撤销的自动保存、项目覆盖抽屉以及各启用渠道的实时预览。"
---

<Demo name="Notification preferences" />

## 何时使用

`NotificationPreferences` 提供完整的事件-渠道通知路由矩阵，并配有实时多渠道预览面板与项目级覆盖抽屉。通知事件按分类分组（默认包含 `Activity`、`Releases`、`Security`），渠道以紧凑复选框列呈现（`Email`、`Push`、`Slack`、`InApp`）。每次编辑都会进入约 `380ms` 的防抖自动保存流程，完成时在变更单元格右上角弹出绿色对勾，同时支持 `Ctrl+Z` / `Cmd+Z` 撤销提示与完整的键盘网格导航。

- **工作区或个人通知设置页**：让用户逐事件决定哪些通知发送到邮件、推送、Slack 或应用内消息，并在右侧（或窄屏下方）实时查看每个已启用渠道的真实预览卡片。
- **合规锁定的安全提醒**：通过 `LockedChannels` 与 `LockReason` 强制开启特定渠道（如 `"New sign-in"` 强制发送邮件），并通过 `UnmutableReason` 禁止静音关键安全事件。
- **按项目覆盖默认规则**：团队负责人在响应式 `Drawer`（宽屏右侧滑出、宽度小于 `560px` 时底部滑出）中为指定 `Projects` 覆盖全局默认路由，并支持单行或整项目一键还原。
- **带失败重试的乐观自动保存**：通过 `OnChange` 异步回调对接后端 API，自动驱动 `"Saving…"` → `"Saved"`（或 `"Couldn't save"` + `"Retry"` 重试）状态与多步撤销栈。

## 何时不用

- **查看并处理已投递的通知收件箱**：请使用 [Notification center](/arc/activity-notification-center) 或应用外壳中的 [Notification center](/arc/notification-center) 区块。
- **包含个人资料、外观、账单与危险区的完整设置外壳**：请将 `NotificationPreferences` 嵌入 [Settings page](/arc/settings-page) 的某个分区，或直接使用 [Settings page](/arc/settings-page)。
- **通过关键词快速搜索并切换扁平设置项**：请使用 [Settings command](/arc/settings-command)。
- **配置工作区角色与权限矩阵**：RBAC 权限网格请使用 [Roles and permissions](/arc/roles-permissions)。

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

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<NotificationPreferences Title="Workspace notifications"
                         Description="Choose how each event reaches you. Changes autosave."
                         DefaultEvent="mentions"
                         OnChange="@SavePreferencesAsync" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var prefs = new NotificationPreferences
{
    Title = "Workspace notifications",
    Recipient = new NotificationRecipient("Nadia Sato", "nadia@northwind.dev", "Northwind"),
    Categories =
    [
        new("activity", "Activity",
        [
            new("mentions", "Mentions & replies",
                new(
                    EmailSubject: "Noah mentioned you in Launch Checklist",
                    EmailPreheader: "\"@nadia can you verify the migration notes?\"",
                    PushTitle: "Noah Lin mentioned you",
                    PushBody: "Can you verify the migration notes?",
                    SlackLead: "Noah Lin mentioned you in #product-launch",
                    SlackDetail: "\"@nadia can you verify the migration notes?\"",
                    InAppText: "Noah Lin mentioned you in Launch Checklist",
                    InAppContext: "Just now · Core Platform"),
                ActorName: "Noah Lin",
                ActorInitials: "NL"),
        ]),
    ],
    Muted = ["status"],
    OnChange = async state =>
    {
        await api.SaveNotificationStateAsync(state);
    },
};
```

### 结构与交互流程

1. **顶部标题栏（`BlockParts.HeaderBar`）**：包含 `ArcIcons.Bell` 图标、`Title`、可选 `Description`、固定宽度的自动保存状态指示器（通过 `ArcBlurSwap` 在 `"Autosave on"`、`"Saving…"`、`"Saved"`、`"Couldn't save"` 间切换）以及带覆盖计数胶囊（`overrideCount`）的 `"Project overrides"` 按钮。
2. **路由矩阵（`role="grid"`，`aria-label="Notification routing"`）**：
   - **三态列头**：点击任意渠道列头可批量开启或关闭该列全部未锁定事件；部分开启时标记 `aria-checked="mixed"`，在 `Full` 动效下逐行触发延迟涟漪环。
   - **分类行组与滑动选中条**：按分类标题分组排列事件；选中某行时，背景高亮条（`__selected-bar`）会沿弹簧平滑滑至当前行，并交叉淡变右侧预览区。
   - **渠道复选框与单行静音**：点击未锁定单元格会切换开关、触发 `380ms` 防抖保存并在保存成功后显示绿色对勾（`arc-notif-saved-tick`）；行尾静音按钮可切换整行静音（设置 `UnmutableReason` 时禁用并播报原因）。
3. **实时预览面板（`role="region"`）**：通过 `ArcSpringDisclosure` 叠放当前事件所有已启用渠道（`Email`、`Push`、`Slack`、`InApp`）的拟真通知卡片，收件人信息取自 `Recipient`；若整行静音或所有渠道均关闭，则展示对应空状态卡片。
4. **项目覆盖抽屉（`Drawer`）**：支持通过 `Select` 切换 `NotificationProjectDef`，以警告色圆点与淡色底标出偏离工作区默认值的单元格，并支持单行重置与整项目重置。
5. **底部提示条与撤销栈**：每次变更均显示含 `"Undo"` 按钮（支持 `Ctrl+Z` / `Cmd+Z`）的操作提示；若 `OnChange` 抛出异常则显示 `"Couldn't save changes"` 与 `"Retry"` 重试按钮。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 严格遵循 `ArcThemeManager.MotionLevel`：
  - **Full**：选中行高亮条使用 `--ease-arc-morph`（`733ms`）滑动；列头全选触发 `45ms` 错峰弹簧涟漪；复选框填充与已保存对勾使用 `467ms`–`717ms` 弹簧缩放；提示条上下滑动（`467ms`）；预览切换交叉淡变（`180ms`–`240ms`）并由 `ArcSpringDisclosure`（`ArcSpring.Smooth`）展开/收起各渠道预览卡。
  - **Reduced**：将位移、涟漪与缩放弹簧统一简化为 `120ms` 淡入淡出。
  - **Off**：所有高亮、勾选、预览与提示状态立即到位，无过渡动画。

## 无障碍与键盘

- **完整网格 ARIA 语义**：矩阵使用 `role="grid"`、`role="rowgroup"`、`role="row"`、`role="columnheader"`、`role="rowheader"` 与 `role="gridcell"`；列头与单元格使用三态/二态 `role="checkbox"`，锁定单元格设置 `aria-disabled="true"` 并附带 `LockReason`，静音按钮设置 `aria-pressed`。
- **游动 Tab 索引与实时播报**：网格内维护单一游动 `TabIndex = 0` 焦点位置；`BlockAnnouncer`（`role="status"`、`aria-live="polite"`）与底部提示条同步播报开关变化、锁定/不可静音提示、撤销操作及保存失败通知。
- **抽屉焦点还原**：关闭项目覆盖抽屉时，通过 `OnCloseAutoFocus` 自动将键盘焦点归还至 `"Project overrides"` 触发按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 在当前行各列之间（或第 0 行各渠道列头之间）移动焦点。 |
| `ArrowUp` / `ArrowDown` | 在各事件行及列头行之间上下移动焦点。 |
| `Home` / `End` | 跳至当前行首/行尾单元格（`Ctrl+Home` / `Cmd+Home` 与 `Ctrl+End` / `Cmd+End` 跳至整表首/尾单元格）。 |
| `Enter` / `Space` | 选中聚焦事件进行预览、切换聚焦的渠道/列头复选框，或切换单行静音。 |
| `Ctrl+Z` / `Cmd+Z` | 在主矩阵或项目覆盖抽屉内随时撤销最近一次路由、静音或项目覆盖修改。 |

## API 参考

`NotificationPreferences` 的公开属性与回调（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Notifications"` | 显示在顶部标题栏的主标题。 |
| `Description` | `string` | `"Choose where each event reaches you. Changes save as you go."` | 标题下方的副标题；传入空字符串可隐藏。 |
| `Categories` | `IReadOnlyList<NotificationCategoryDef>?` | `null` | 按展示顺序排列的事件分组集合；为 `null` 或空时使用内置 `Activity`、`Releases` 与 `Security` 分组。 |
| `Channels` | `IReadOnlyList<NotificationChannelDef>?` | `null` | 投递渠道列定义（默认为 `Email`、`Push`、`Slack`、`In-app`）。 |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>?` | `null` | 初始工作区默认路由映射（按事件 ID 与渠道 ID 索引）。 |
| `Muted` | `IReadOnlyList<string>?` | `null` | 初始处于静音状态的事件 ID 列表（默认为 `["status"]`）。静音事件保留渠道勾选但抑制发送。 |
| `Projects` | `IReadOnlyList<NotificationProjectDef>?` | `null` | 可在覆盖抽屉中选择的项目列表，每项包含 ID、名称与负责人。 |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>?` | `null` | 初始项目覆盖映射（项目 ID → 事件 ID → 渠道 ID）。仅与默认路由不同的单元格计为覆盖。 |
| `Recipient` | `NotificationRecipient` | `new("Emma Collins", "emma@northwind.co", "Northwind")` | 实时预览卡片中使用的收件人姓名、邮箱与工作区发件名称。 |
| `DefaultEvent` | `string?` | `null` | 首次渲染时在预览区展示的事件 ID；默认选中首个事件。 |
| `OnChange` | `Func<NotificationPreferencesState, Task?>?` | `null` | 变更防抖（约 `380ms`）后调用，传入完整 `NotificationPreferencesState`。返回 `Task` 以驱动 `"Saving…"`、`"Saved"` 或 `"Couldn't save"` 状态（返回 `null` 视作立即成功；未设置时模拟 `520ms` 保存）。 |
| `Class` | `string?` | `null` | 合并到组件根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 配套类型

### `NotificationChannelId`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Email` | `0` | 电子邮件投递渠道，预览中展示发件/收件人信息、主题与摘要正文。 |
| `Push` | `1` | 桌面/移动端推送渠道，预览中呈现紧凑的系统推送卡片。 |
| `Slack` | `2` | Slack 工作区集成渠道，预览中呈现应用徽章、引导文案与引用细节栏。 |
| `InApp` | `3` | 应用内消息流渠道，预览中呈现触发者 `Avatar`（或工作区徽标）与未读圆点。 |

### `NotificationChannelDef`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `NotificationChannelId` | `—` | 作为路由字典键的渠道枚举标识。 |
| `Label` | `string` | `—` | 用于宽屏表头、预览卡片与无障碍标签的完整渠道名称。 |
| `ShortLabel` | `string` | `—` | 用于窄屏（`<= 560px`）表头及覆盖抽屉中的缩写渠道名称。 |

### `NotificationPreviewCopy`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EmailSubject` | `string` | `—` | 邮件预览卡片中的邮件主题行。 |
| `EmailPreheader` | `string` | `—` | 显示在邮件主题下方的摘要文本。 |
| `PushTitle` | `string` | `—` | 推送通知预览卡片的主标题。 |
| `PushBody` | `string` | `—` | 推送通知标题下方的正文内容。 |
| `SlackLead` | `string` | `—` | Slack 预览卡片中的加粗引导消息。 |
| `SlackDetail` | `string` | `—` | Slack 预览中带竖线引用条的详细说明文本。 |
| `InAppText` | `string` | `—` | 应用内消息预览的主通知文本。 |
| `InAppContext` | `string` | `—` | 显示在 `InAppText` 下方的时间与所属项目上下文。 |

### `NotificationEventDef`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于 `Routing`、`Muted`、`Overrides` 与 `DefaultEvent` 的唯一事件标识。 |
| `Label` | `string` | `—` | 显示在行头与预览标题栏的可读事件名称。 |
| `Preview` | `NotificationPreviewCopy` | `—` | 选中该事件时在实时预览面板中展示的各渠道示例文案。 |
| `ActorName` | `string?` | `null` | 可选触发者姓名，用于应用内预览头像（为 `null` 时回退显示工作区首字母徽标）。 |
| `ActorInitials` | `string?` | `null` | 未提供 `ActorPhoto` 时传给 `Avatar` 的姓名首字母缩写。 |
| `LockedChannels` | `IReadOnlySet<NotificationChannelId>?` | `null` | 该事件强制开启且不可关闭的渠道集合（显示锁图标并设置 `aria-disabled="true"`）。 |
| `LockReason` | `string?` | `null` | 用户点击被锁定渠道单元格时播报的原因说明。 |
| `UnmutableReason` | `string?` | `null` | 非 `null` 时禁用该行的静音按钮，并播报禁止静音的原因。 |
| `ActorPhoto` | `string?` | `null` | 可选头像图片地址，用于应用内预览的 `Avatar.Src`。 |

### `NotificationCategoryDef`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于行组 `Key` 的稳定分类标识。 |
| `Title` | `string` | `—` | 渲染在分组事件行上方的大写分类标题。 |
| `Events` | `IReadOnlyList<NotificationEventDef>` | `—` | 属于该分类的有序可路由事件列表。 |

### `NotificationProjectDef`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 作为 `Overrides` 外层字典键的稳定项目标识。 |
| `Name` | `string` | `—` | 显示在覆盖抽屉 `Select` 与摘要文案中的项目名称。 |
| `Lead` | `string` | `—` | 显示在 `Select` 选项描述与头像中的项目负责人姓名。 |

### `NotificationRecipient`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在邮件预览 `To` 栏中的收件人姓名。 |
| `Email` | `string` | `—` | 显示在邮件预览 `To` 栏中的收件人邮箱地址。 |
| `Workspace` | `string` | `—` | 在邮件、推送、Slack 与系统应用内预览中展示的工作区发件名称及首字母徽标。 |

### `NotificationPreferencesState`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>` | `—` | 当前工作区默认路由矩阵（按事件 ID 与渠道 ID 索引）。 |
| `Muted` | `IReadOnlyList<string>` | `—` | 当前被用户静音的事件 ID 列表。 |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>` | `—` | 当前项目级覆盖映射，仅包含与 `Routing` 不同的单元格。 |

## 相关组件

- [Settings page](/arc/settings-page)：多分区设置页外壳，常用于承载通知偏好分区。
- [Settings command](/arc/settings-command)：用于关键词快速过滤和原地切换开关的设置命令面板。
- [Security settings](/arc/security-settings)：账户安全评分、在线改密、两步验证与活跃会话管理。
- [Notification center](/arc/activity-notification-center)：用于查看和处理已送达通知的收件箱面板与铃铛浮层。
- [Drawer](/arc/drawer)：承载项目覆盖矩阵的滑出式抽屉容器原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/NotificationPreferences.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
