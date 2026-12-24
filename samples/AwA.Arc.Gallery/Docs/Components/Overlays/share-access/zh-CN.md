---
title: "共享与权限"
summary: "协作共享面板，集成多邮箱标签校验、通讯录分级补全、成员角色菜单、行内撤销与通用链接访问控制。"
---

<Demo name="Preview" />

## 何时使用

`ShareAccess` 为文档、看板或项目文件提供完整的协作共享界面。顶部邮箱标签输入框支持格式校验与排序通讯录自动补全，旁侧角色选择器可指定新邀请成员的权限；下方展示带有头像、状态徽章与逐行角色切换菜单（支持移除后行内撤销恢复）的协作者列表；底部则提供通用链接访问范围切换、链接权限选择器及零布局抖动的“复制链接”按钮。

- **文档、看板与设计文件共享**：按邮箱批量邀请同事或外部协作者，灵活调整 Viewer、Commenter、Editor 与 Admin 权限并一键复制链接。
- **企业或组织工作区**：配置 `OrganizationName` 与 `ShareLinkScope.Workspace`，允许同工作区已登录成员直接打开链接而无需完全公开。
- **服务端校验的异步邀请流**：挂载 `InviteHandler` 后，点击邀请将自动展示加载状态并在接口报错时保留已输入邮箱标签以便重试。
- **嵌入对话框或设置页**：可直接放入 [Dialog](/arc/dialog)、[Popover](/arc/popover) 或设置卡片中使用，宽度低于 `460 px` 时自动切换为紧凑堆叠布局。

## 何时不用

- **系统级分享或社交推广分享**：请使用 [Share sheet](/arc/share-sheet) 或 [Referral card](/arc/referral-card)。
- **整个工作区的成员席位与账单管理**：请使用完整的成员管理表格，而非单个资源的共享面板。
- **仅需展示并复制只读链接**：在只读输入框旁使用 [Copy button](/arc/copy-button) 即可。

## 用法

安装 `AwAUI.Arc.Pro`，并在应用启动时注册一次 Arc 主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Pro

<ShareAccess Title="Share “Q3 launch plan”"
             OrganizationName="Fieldwork"
             SelfId="m1"
             ShareUrl="https://uiarc.dev/files/q3-launch-plan"
             DefaultScope="@ShareLinkScope.Restricted"
             DefaultMembers="@_members"
             Directory="@_directory"
             OnDone="@CloseDialog" />
```

### C# 代码用法

```csharp
using AwA.Arc.Pro;

var shareAccess = new ShareAccess
{
    Title = "Share “Q3 launch plan”",
    OrganizationName = "Fieldwork",
    SelfId = "m1",
    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
    DefaultScope = ShareLinkScope.Restricted,
    DefaultMembers = members,
    Directory = workspaceDirectory,
    InviteHandler = async (emails, role, ct) => await api.SendInvitesAsync(emails, role, ct),
    OnPeopleInvited = (added, role) => SaveInvites(added, role),
    OnRoleChange = (member, role) => SaveRole(member.Id, role),
    OnRemoveMember = member => RevokeAccess(member.Id),
    OnUndoRemove = (member, index) => RestoreAccess(member, index),
    OnScopeChange = (scope, role) => SaveLinkPolicy(scope, role),
    OnDone = () => CloseDialog(),
};
```

## 示例

### 窄尺寸布局与本地化

当面板宽度低于 `460 px`（`ShareAccessTokens.NarrowWidth`）时，内边距自动由 `24 px` 收窄为 `16 px`，邀请角色选择器与“Invite”按钮会自动换行堆叠至邮箱输入框下方。传入 `ShareAccessLabels` 即可本地化所有可见文本、错误提示与屏幕阅读器实时播报。

<Demo name="Narrow dialog & localization" />

### 减弱与关闭动效

可通过实例属性 `MotionLevel` 单独指定（或继承 `ArcThemeManager.MotionLevel`）。在 **Reduced** 模式下，协作者人数滚动、新邀请行高亮、范围图标形变与复制勾选动画均退化为短时交叉淡入，无位移动画或拒绝抖动；在 **Off** 模式下所有状态立即切换且不保留活动计时器。

<Demo name="Reduced & Off motion" />

## 结构与状态

1. **页头（Header）**：渲染 `Title`（当 `Title` 保持默认值且设置了 `DocumentName` 时，通过 `Labels.Title` 自动格式化标题）及可选 `Description`。
2. **邀请输入区**：多邮箱标签输入控件（支持逗号、`Enter`、`Space`、`Tab` 提交，多邮箱粘贴拆分，并通过 `ShareAccessEmail` 规范化 `"Name <email>"` 格式），配合 `136 px` 邀请角色选择器与 `Invite` 按钮。
3. **通讯录自动补全浮层**：自动排除现有成员和待发送标签，按匹配相关性从高到低排序（姓名首字前缀 > 词首前缀 > 邮箱前缀 > 姓名子串 > 邮箱子串）。
4. **协作者列表**：超过 `260 px` 自动滚动（单行 `52 px`），包含确定性 OKLCH 头像、`(you)` 标识（匹配 `SelfId` 或忽略大小写的 `CurrentUserEmail`）、`Pending` 成员的 `Invite sent` 胶囊标签、不可变的 `Owner` 标识以及逐行角色菜单（`Viewer`、`Commenter`、`Editor`、`Admin` 及破坏性的 `Remove access`）。
5. **行内撤销条（Undo）**：移除成员后显示可自动消失的提示条（默认 `UndoTimeoutMs = 6000 ms`），点击 `Undo` 可将该成员恢复至原列表索引位置。
6. **通用访问与页脚**：包含基于 `DrawingSurface` 的 `36 px` 范围图标徽章（在锁、团队与地球图标间平滑形变）、访问范围选择器、条件显示的链接角色选择器（`Viewer`、`Commenter`、`Editor`）、固定宽度的 `Copy link` 按钮（保持 `1900 ms` 成功状态）以及 `Done` 按钮。

### 命令式编程控制

除回调事件外，`ShareAccess` 还提供 `InviteAsync`、`ChangeRole`、`RemoveMember`、`UndoRemove`、`SetLinkScope`、`SetLinkRole` 与 `CopyLink` 方法，并暴露只读运行时快照（`Members`、`Chips`、`CurrentScope`、`CurrentLinkRole`、`CurrentInviteRole`、`IsInviting`、`IsNarrow`、`LastAnnouncement`）。

### 最佳实践

- **配置 `SelfId` 或 `CurrentUserEmail`**：让当前登录用户在协作者列表中清晰看到 `(you)` 标识。
- **通过 `InviteHandler` 接入服务端校验**：异步任务抛出异常时，组件会自动停止按钮加载动画、在输入框下方显示错误并保留所有已输入标签，避免用户重复输入。
- **保持 `OrganizationName` 简短**：例如 `"Fieldwork"`，因为它会直接拼接到 `"Anyone at {OrganizationName}"` 文案中。
- **安全禁用链接复制**：当资源暂不支持链接分享时，将 `ShareUrl` 设为 `null` 或空字符串即可禁用复制按钮。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 内置零重渲染的 `ShareAccessAnimator` 引擎，直接更新元素样式与保留式 `DrawingSurface` 画布，动效期间不触发组件 `Build()` 重建（`BuildCount` 保持稳定，静止时 `HasActiveAnimationTimer` 为 `false`）。
- **Full 模式**：阻尼滚动数字计数（`RollSpring`）、非法/重复邮箱硬弹簧拒绝抖动（`ShakeSpring`，`k=961, c=62`）、`DrawingSurface` 图标形变弹簧（`IconPopSpring`）以及 `1.10 s` 新成员行高亮淡出。
- **Reduced / Off 模式**：遵循 `MotionLevel ?? ArcThemeManager.MotionLevel`；**Reduced** 退化为无抖动无位移的短淡入淡出（`0.14 s` / `0.45 s` 高亮），**Off** 立即完成状态切换。

## 无障碍与键盘

- **语义角色**：行内邮箱错误使用 `alert`，屏幕阅读器实时播报区域使用 `status` 与 `aria-live="polite"`（涵盖邀请、角色变更、移除、恢复与链接复制），通讯录补全使用 `listbox` / `option`，角色与范围菜单使用 `menu` / `menuitemradio` / `menuitem`。
- **ARIA 属性**：`aria-autocomplete`、`aria-checked`、`aria-expanded`、`aria-haspopup`、`aria-hidden`、`aria-label`、`aria-live` 与 `aria-selected`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 邮箱输入框中按 `Comma`、`Enter`、`Space` 或 `Tab` | 校验并提交当前输入的邮箱为标签，或选中高亮的通讯录联系人。 |
| 空邮箱输入框中按 `Backspace` | 移除队列中最后一个邮箱标签。 |
| `ArrowUp` / `ArrowDown` | 在通讯录补全列表或已打开的角色/范围弹出菜单中上下导航。 |
| 空输入框或已有标签时按 `Enter` | 未激活自动补全项时提交邀请队列。 |
| `Escape` | 关闭当前展开的自动补全列表或角色/范围菜单。 |
| `Tab` / `Shift+Tab` | 在标签输入框、邀请角色选择器、Invite 按钮、成员角色按钮、链接访问选择器、Copy link 与 Done 间移动焦点。 |

## API 参考

`ShareAccess` 的公开属性、回调与运行时只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentUserEmail` | `string?` | `null` | 当前用户邮箱（用于大小写不敏感地匹配 `(you)` 徽章）。 |
| `DefaultInviteRole` | `ShareRole` | `ShareRole.Editor` | 新邀请的默认角色。 |
| `DefaultLinkRole` | `ShareRole` | `ShareRole.Viewer` | 链接范围非 `Restricted` 时的默认链接权限角色。 |
| `DefaultScope` | `ShareLinkScope` | `ShareLinkScope.Restricted` | 通用链接访问范围的初始值。 |
| `Description` | `string?` | `null` | 显示在面板标题下方的可选副标题。 |
| `DocumentName` | `string?` | `null` | 文档名称；当 `Title` 保持默认值时通过 `Labels.Title` 自动格式化标题。 |
| `Labels` | `ShareAccessLabels` | `英文默认值` | 本地化所有界面文案、校验提示与无障碍实时播报内容。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效策略覆盖（`null` 时继承主题设置）。 |
| `OrganizationName` | `string` | `""` | 在 `Workspace` 链接范围中展示的组织或工作区名称。 |
| `SelfId` | `string?` | `null` | 当前用户的成员 `Id`，对应行会显示 `(you)` 徽章。 |
| `ShareUrl` | `string` | `"https://uiarc.dev/files/q3-launch-plan"` | 点击复制链接按钮时写入剪贴板的 URL；为 `null` 或空串时禁用按钮。 |
| `Title` | `string` | `"Share “Q3 launch plan”"` | 面板主标题。 |
| `UndoTimeoutMs` | `int` | `6000` | 行内移除撤销横幅的自动关闭毫秒数（`0` 表示不自动关闭）。 |
| `DefaultMembers` | `IReadOnlyList<ShareMember>?` | `null` | 初始协作者列表。 |
| `Directory` | `IReadOnlyList<ShareContact>?` | `null` | 输入时用于排序自动补全提示的工作区通讯录联系人。 |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | 可选的剪贴板复制覆盖委托（适用于无头测试或自定义平台）。 |
| `InviteHandler` | `Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>?` | `null` | 可选异步邀请钩子；执行期间按钮转圈，失败时保留邮箱标签并显示错误。 |
| `OnCopyLink` | `Action<string>?` | `null` | 复制共享链接后触发。 |
| `OnDone` | `Action?` | `null` | 点击 Done 按钮时触发。 |
| `OnInvite` | `Action<ShareMember>?` | `null` | 每位新邀请协作者添加后触发一次。 |
| `OnPeopleInvited` | `Action<IReadOnlyList<ShareMember>, ShareRole>?` | `null` | 每次批量邀请完成后触发，返回新增成员集合与所选角色。 |
| `OnReady` | `Action<ShareAccess>?` | `null` | 组件挂载完成时触发，传入当前 `ShareAccess` 实例。 |
| `OnRemoveMember` | `Action<ShareMember>?` | `null` | 移除协作者访问权限后触发。 |
| `OnRoleChange` | `Action<ShareMember, ShareRole>?` | `null` | 更新协作者角色后触发。 |
| `OnScopeChange` | `Action<ShareLinkScope, ShareRole>?` | `null` | 修改通用链接访问范围或链接角色后触发。 |
| `OnUndoRemove` | `Action<ShareMember, int>?` | `null` | 通过行内 Undo 按钮恢复被移除协作者后触发。 |
| `Class` | `string?` | `null` | 合并到根面板上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的其余未匹配属性。 |
| `BuildCount` | `int` | `只读` | 当前组件实例累计执行的 `Build()` 次数。 |
| `Chips` | `IReadOnlyList<string>` | `只读` | 当前待发送的邮箱标签快照。 |
| `CurrentInviteRole` | `ShareRole` | `只读` | 当前选中的新邀请角色。 |
| `CurrentLinkRole` | `ShareRole` | `只读` | 当前选中的通用链接权限角色。 |
| `CurrentScope` | `ShareLinkScope` | `只读` | 当前选中的通用链接访问范围。 |
| `CurrentScopeMorphProgress` | `double` | `只读` | 范围图标形变动画的当前进度（`0..1`）。 |
| `CurrentShakeX` | `double` | `只读` | 当前拒绝抖动的水平位移像素值。 |
| `HasActiveAnimationTimer` | `bool` | `只读` | 微动效帧计时器处于激活状态时为 `true`，静止时为 `false`。 |
| `IsInviting` | `bool` | `只读` | `InviteHandler` 正在异步执行时为 `true`。 |
| `IsNarrow` | `bool` | `只读` | 面板宽度低于 `460 px` 时为 `true`。 |
| `IsScopeMorphActive` | `bool` | `只读` | 锁 / 团队 / 地球范围图标形变动画运行中为 `true`。 |
| `LastAnnouncement` | `string` | `只读` | 最近一次无障碍实时区域播报的文本。 |
| `Members` | `IReadOnlyList<ShareMember>` | `只读` | 当前协作者列表快照。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用完整弹簧物理、拒绝抖动、数字滚动与图标形变动效。 |
| `Reduced` | `1` | 减弱动效：仅保留短时淡入淡出，禁用缩放、抖动与位移。 |
| `Off` | `2` | 完全关闭动效，所有状态变化立即生效。 |

### `ShareAccessLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `"Share “{0}”"` | 使用 `DocumentName` 时的标题格式化函数。 |
| `InviteField` | `string` | `"Add people by email"` | 邮箱标签输入框的无障碍名称。 |
| `InvitePlaceholder` | `string` | `"Add people by name or email..."` | 无邮箱标签时的输入框占位提示。 |
| `InviteAnotherPlaceholder` | `string` | `"Add another..."` | 至少存在一个标签时的输入框占位提示。 |
| `InviteRole` | `string` | `"Role for new people"` | 邀请角色选择器的无障碍名称。 |
| `Invite` | `string` | `"Invite"` | 邀请提交按钮文本。 |
| `People` | `string` | `"People with access"` | 协作者列表区块标题。 |
| `General` | `string` | `"General access"` | 通用访问控制区块标题。 |
| `Role` | `Func<ShareRole, string>` | 英文角色名 | 角色在选择器、菜单与播报中的显示名称。 |
| `RoleDescription` | `Func<ShareRole, string>` | 英文说明 | 角色弹出菜单中展示的简短权限说明。 |
| `Owner` | `string` | `"Owner"` | 文档所有者行展示的静态标签。 |
| `Scope` | `Func<ShareLinkScope, string, string>` | 英文范围名 | 链接访问范围名称（传入 `OrganizationName`）。 |
| `ScopeDescription` | `Func<ShareLinkScope, string, string>` | 英文说明 | 链接范围下方的权限解释文本（传入 `OrganizationName`）。 |
| `ScopePicker` | `string` | `"Who can open the link"` | 链接访问范围选择器的无障碍名称。 |
| `LinkRolePicker` | `string` | `"What people with the link can do"` | 链接角色选择器的无障碍名称。 |
| `Remove` | `string` | `"Remove access"` | 角色菜单末尾移除协作者权限的菜单项文本。 |
| `RoleButton` | `Func<string, string, string>` | `"Role of {0}: {1}"` | 成员角色按钮的无障碍名称格式化函数。 |
| `You` | `string` | `"(you)"` | 显示在当前用户姓名旁的徽章文案。 |
| `Pending` | `string` | `"Invite sent"` | 待接受邀请成员的状态胶囊文案。 |
| `CopyLink` | `string` | `"Copy link"` | 复制链接按钮默认文案。 |
| `Copied` | `string` | `"Link copied"` | 复制成功后的确认文案。 |
| `Done` | `string` | `"Done"` | 页脚完成按钮文案。 |
| `Undo` | `string` | `"Undo"` | 行内移除横幅中的撤销按钮文案。 |
| `RemovedBanner` | `Func<string, string>` | `"Removed {0}"` | 移除提示横幅文本格式化函数。 |
| `ChangesSaved` | `string` | `"Changes save automatically"` | 未设置 `OnDone` 时页脚默认显示的状态提示。 |
| `NotAnEmail` | `Func<string, string>` | `"“{0}” is not an email address"` | 邮箱格式非法时的校验提示。 |
| `AlreadyShared` | `Func<string, string>` | `"{0} already has access"` | 该邮箱已存在于协作者列表时的校验提示。 |
| `DuplicateChip` | `Func<string, string>` | `"{0} is already added"` | 该邮箱已在待发送标签队列中的校验提示。 |
| `InvitedAnnouncement` | `Func<int, string, string>` | 英文摘要 | 邀请成功后的无障碍实时播报文本。 |
| `RoleAnnouncement` | `Func<string, string, string>` | `"{0} is now {1}"` | 成员角色更新后的无障碍实时播报文本。 |
| `RemovedAnnouncement` | `Func<string, string>` | `"Removed access for {0}"` | 移除成员后的无障碍实时播报文本。 |
| `RestoredAnnouncement` | `Func<string, string>` | `"Restored access for {0}"` | 撤销移除并恢复成员后的无障碍实时播报文本。 |
| `LinkCopiedAnnouncement` | `string` | `"Link copied to clipboard"` | 复制链接后的无障碍实时播报文本。 |
| `InviteFailed` | `Func<string, string>` | `"Could not send the invite. {0}"` | `InviteHandler` 抛出异常时的错误提示与实时播报。 |

### `ShareContact`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 用于通讯录自动补全匹配的联系人姓名。 |
| `Email` | `string` | `—` | 选中联系人后自动提交为标签的邮箱地址。 |

### `ShareLinkScope`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Restricted` | `0` | 仅协作者列表内已授权成员可通过链接访问。 |
| `Workspace` | `1` | 所属 `OrganizationName`（或工作区）内已登录成员均可访问。 |
| `AnyoneWithLink` | `2` | 互联网上拥有该链接的任何人均可访问。 |

### `ShareMember`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 协作者行的稳定唯一标识符。 |
| `Name` | `string` | `—` | 协作者显示名称。 |
| `Email` | `string` | `—` | 协作者邮箱地址。 |
| `Role` | `ShareRole` | `—` | 当前分配的权限角色。 |
| `IsOwner` | `bool` | `false` | 标记是否为资源所有者；所有者行不可修改角色或移除。 |
| `Pending` | `bool` | `false` | 是否显示 `"Invite sent"` 待接收胶囊标签。 |

### `ShareRole`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Viewer` | `0` | 只读权限（`"Can open and read"`）。 |
| `Commenter` | `1` | 查看与评论权限（`"Can read and leave comments"`）。 |
| `Editor` | `2` | 编辑与共享权限（`"Can edit and share"`）。 |
| `Admin` | `3` | 完整权限与设置管理（`"Full access and settings"`，仅限成员行）。 |

## 相关组件

- [Dialog](/arc/dialog)：常用于承载 `ShareAccess` 的居中模态对话框。
- [Popover](/arc/popover)：用于轻量级、非模态的锚定共享面板。
- [Tag input](/arc/tag-input)：独立的多值标签输入控件。
- [Select](/arc/select)：用于角色与范围选择模式的选择器控件。
- [Avatar group](/arc/avatar-group)：紧凑重叠展示已有访问权限的成员头像组。
- [Copy button](/arc/copy-button)：带剪贴板反馈状态的独立复制按钮。

## 源码

- `src/AwA.Arc.Pro/Overlays/ShareAccess.cs`
- NuGet 包：`AwAUI.Arc.Pro`
