---
title: "团队通讯录"
summary: "集成实时搜索、多维度团队/办公区/状态筛选、网格/列表切换、支持拖拽调整汇报关系的组织架构图、四周休假审批时间线以及滑出式成员详情面板的公司通讯录工作台。"
---

<Demo name="Team directory" />

## 何时使用

`TeamDirectory` 是面向公司内部协作的 Saltmarsh 整页团队通讯录工作台，在一块 60fps `DrawingSurface` 上整合了三大视图：**People**（分组卡片网格或可排序人员表格）、**Org chart**（正交汇报关系树，支持鼠标拖拽变更直属主管）与 **Time off**（四周日历时间线与待审批队列）。点击任意成员即可呼出滑出式详情面板，查看与当前登录者的工作时间重叠图、直连消息输入区、主管改派选择器、下属快速跳转及一键复制邮箱按钮。

- **全公司人员检索与跨时区协作**：按部门（`Engineering`、`Design`、`Go-to-market`、`Operations`）、办公地点（`Zürich`、`London`、`New York`、`Remote`）和实时在线状态（`Available`、`In a meeting`、`Offline`、`Out of office`、`Starting soon`）过滤成员，并在侧边栏实时查看各地办公区当前时间。
- **可视化组织架构调整**：在 `Org chart` 页面查看完整汇报树，直接拖拽成员卡片到新主管节点完成改派（内置防循环校验，并触发 `OnManagerChange` 与可撤销通知条）。
- **休假审批与成员邀请**：在 `Time off` 视图中审批或拒绝请假申请（`OnTimeOffDecision`），或通过顶部 `+ Invite` 弹层发出团队邀请（`OnInvite`）。

## 何时不用

- **面向外部销售客户、商机阶段与沟通时间线**：请改用 [CRM contacts](/arc/crm-contacts)。
- **精细化账号权限矩阵与角色管理**：管理安全权限时请使用 [Roles & permissions](/arc/roles-permissions) 或 [Team members](/arc/team-members)。
- **仅需独立的树状组织图组件**：无需员工列表与休假队列时请使用 [Org chart](/arc/org-chart)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Commerce 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<TeamDirectory WorkspaceName="Saltmarsh"
               ViewerId="diane-foster"
               DefaultPage="people"
               DefaultView="grid"
               DefaultSelectedId="marcus-johnson" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var directory = new TeamDirectory
{
    WorkspaceName = "Saltmarsh",
    ViewerId = "diane-foster",
    DefaultPage = "people",
    DefaultProfileOpen = true,
    OnPersonSelect = (id, name, team) => Console.WriteLine($"Selected {name} ({team})"),
    OnManagerChange = (personId, managerId) => Console.WriteLine($"{personId} now reports to {managerId}"),
    OnTimeOffDecision = (reqId, decision) => Console.WriteLine($"Time off {reqId}: {decision}"),
};
```

### 结构与状态

1. **工作区侧边栏**：在 `People`、`Org chart` 与 `Time off`（附带待审批徽章）之间切换，展示各 `TeamDirectoryOffice` 的实时本地时钟（点击可按办公区过滤），列出星标收藏同事（`Favorites`），并提供当前查看者的离开模式开关（`ViewerAway`）。
2. **页头筛选与邀请栏**：集成 `/` 搜索框、部门与状态筛选下拉菜单、`Grid`/`List` 布局切换开关、带撤销按钮的全局提示条（`NoticeText` / `HasNoticeUndo`）以及 `+ Invite` 邀请弹层（`PendingInvites`）。
3. **通讯录 `DrawingSurface` 画布**：在 `People` 页渲染分组网格卡片或支持按 `name`、`team`、`office`、`started` 排序的表格；在 `Org chart` 页渲染正交连接线汇报树并支持拖拽重设主管；在 `Time off` 页绘制四周排班甘特时间线与审批按钮。
4. **滑出式成员详情面板**：展示实时可用状态、个人简介、技能标签、与 `ViewerId` 的工时重叠对比条、快捷消息发送框、主管变更下拉、直属下属列表以及一键复制邮箱/电话操作。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在保留画布 `DrawingSurface` 中，选中项高亮（`_selAnimCur`）与工时脉冲指示（`_barPulseCur`）以 60fps 弹簧平滑过渡，静止后自动停止帧循环。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放选中弹簧与详情抽屉过渡，**Reduced** 改为无位移淡入淡出，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：页面切换、视图切换、团队/状态过滤、人员选择、主管改派、邀请发送及休假审批都会向 `role="status"`、`aria-live="polite"` 实时播报区发送状态更新。
- **非纯色状态区分**：所有在线/离开/会议中/休假状态除彩色圆点外均附带完整文字状态标签。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `/` | 从工作区任意位置聚焦通讯录搜索框。 |
| `ArrowDown` / `ArrowRight` | 将画布焦点与选中状态移动到下一位成员。 |
| `ArrowUp` / `ArrowLeft` | 将画布焦点与选中状态移动到上一位成员。 |
| `Home` / `End` | 跳转至当前可见列表的第一位或最后一位成员。 |
| `Enter` / `Space` | 为当前聚焦的成员打开右侧详情面板。 |
| `Escape` | 依次关闭顶部筛选菜单、邀请弹层或右侧成员详情面板。 |

## API 参考

`TeamDirectory` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Team directory"` | 保留用于无障碍名称与宿主集成的屏幕标题。 |
| `WorkspaceName` | `string` | `"Saltmarsh"` | 显示在侧边栏与顶部面包屑中的工作区名称。 |
| `ViewerId` | `string` | `"diane-foster"` | 当前登录查看者 ID，用于计算工作时间重叠与离开模式状态。 |
| `DefaultPage` | `string` | `"people"` | 初始激活页面（`"people"`、`"org"` 或 `"timeoff"`）。 |
| `DefaultView` | `string` | `"grid"` | People 页的初始布局模式（`"grid"` 或 `"list"`）。 |
| `DefaultSelectedId` | `string` | `"marcus-johnson"` | 挂载时默认选中的成员 ID。 |
| `DefaultProfileOpen` | `bool` | `false` | 挂载时右侧成员详情抽屉是否默认展开。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnPersonSelect` | `Action<string, string, string>?` | `null` | 选中某位成员时触发（`(id, name, team)`）。 |
| `OnInvite` | `Action<string, string>?` | `null` | 发送新的工作区邀请时触发（`(email, team)`）。 |
| `OnManagerChange` | `Action<string, string>?` | `null` | 通过详情或组织架构图变更直属主管时触发（`(personId, newManagerId)`）。 |
| `OnTimeOffDecision` | `Action<string, string>?` | `null` | 批准或拒绝休假申请时触发（`(requestId, decision)`）。 |
| `OnReady` | `Action<TeamDirectory>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到外层根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActivePage` | `string` | `not extracted` | 只读当前激活页面（`"people"`、`"org"` 或 `"timeoff"`）。 |
| `ActiveView` | `string` | `not extracted` | 只读 People 视图当前布局（`"grid"` 或 `"list"`）。 |
| `Favorites` | `IReadOnlyCollection<string>` | `not extracted` | 只读侧边栏星标收藏的成员 ID 集合。 |
| `HasNoticeUndo` | `bool` | `not extracted` | 只读标志，指示当前全局通知条是否提供撤销操作。 |
| `InviteOpen` | `bool` | `not extracted` | 只读标志，指示邀请弹窗是否处于打开状态。 |
| `NoticeText` | `string?` | `not extracted` | 只读当前通知条文本，无通知时为 `null`。 |
| `OfficeFilter` | `string` | `not extracted` | 只读当前办公区筛选条件（`"all"` 或办公区 ID）。 |
| `PendingInvites` | `IReadOnlyList<TeamDirectoryInvite>` | `not extracted` | 只读待接受的工作区邀请列表。 |
| `People` | `IReadOnlyList<TeamDirectoryPerson>` | `not extracted` | 只读通讯录全部成员列表。 |
| `ProfileOpen` | `bool` | `not extracted` | 只读标志，指示右侧成员详情抽屉是否打开。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索过滤关键字。 |
| `SelectedPersonId` | `string` | `not extracted` | 只读当前选中的成员 ID。 |
| `SortDir` | `int` | `not extracted` | 只读列表视图排序方向（`1` 升序，`-1` 降序）。 |
| `SortKey` | `string` | `not extracted` | 只读列表视图排序字段（`"name"`、`"team"`、`"office"` 或 `"started"`）。 |
| `StatusFilter` | `string` | `not extracted` | 只读当前状态筛选条件（`"any"`、`"available"`、`"meeting"`、`"offline"`、`"out"` 或 `"joining"`）。 |
| `TeamFilter` | `string` | `not extracted` | 只读当前部门筛选条件（`"all"` 或部门名称）。 |
| `TimeOffRequests` | `IReadOnlyList<TeamDirectoryTimeOff>` | `not extracted` | 只读展示在 `Time off` 页面的休假申请列表。 |
| `ViewerAway` | `bool` | `not extracted` | 只读当前登录查看者的离开模式状态。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `TeamDirectoryInvite`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 待接受邀请的稳定唯一 ID。 |
| `Email` | `string` | `—` | 受邀同事的邮箱地址。 |
| `Team` | `string` | `—` | 为受邀同事分配的目标部门。 |

### `TeamDirectoryPerson`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 成员稳定唯一标识符。 |
| `Name` | `string` | `—` | 成员显示全名。 |
| `Role` | `string` | `—` | 显示在卡片、表格行与详情顶部的职位头衔。 |
| `Team` | `string` | `—` | 所属部门名称（`"Engineering"`、`"Design"`、`"Go-to-market"`、`"Operations"`）。 |
| `Office` | `string` | `—` | 办公地点标识（`"Zürich"`、`"London"`、`"New York"` 或 `"Remote"`）。 |
| `City` | `string?` | `null` | 可选的远程或地区成员具体所在城市。 |
| `UtcOffset` | `int` | `—` | 用于计算当地时间与工时重叠图的整小时 UTC 偏移量。 |
| `HoursStart` | `int` | `—` | 当地标准工作时间起始小时（`0`–`23`）。 |
| `HoursEnd` | `int` | `—` | 当地标准工作时间结束小时（`0`–`23`）。 |
| `ManagerId` | `string?` | `null` | 可选的直属主管 `Id`，用于构建组织架构树。 |
| `Email` | `string` | `—` | 支持在详情面板一键复制的工作邮箱。 |
| `Phone` | `string?` | `null` | 可选的工作电话号码。 |
| `Pronouns` | `string?` | `null` | 可选的个人代词标签。 |
| `Started` | `string` | `—` | 入职日期文本，用于司龄展示与按 `started` 排序。 |
| `About` | `string?` | `null` | 可选的个人简介文案。 |
| `Skills` | `IReadOnlyList<string>` | `—` | 展示在详情面板中的技能标签列表。 |
| `GitHub` | `string?` | `null` | 可选的 GitHub 账号名。 |
| `LinkedIn` | `string?` | `null` | 可选的 LinkedIn 账号名。 |
| `StatusKind` | `string?` | `null` | 可选的实时状态覆盖（`"available"`、`"meeting"`、`"offline"`、`"out"`、`"joining"`）。 |
| `StatusDetail` | `string?` | `null` | 可选的状态补充说明（如会议或休假返岗日期）。 |

### `TeamDirectoryTimeOff`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 休假申请记录稳定唯一 ID。 |
| `PersonId` | `string` | `—` | 申请休假的 `TeamDirectoryPerson` 成员 ID。 |
| `Kind` | `string` | `—` | 假期类型（例如 `"Vacation"`、`"Sick"` 或 `"Conference"`）。 |
| `From` | `string` | `—` | 包含端点的开始 ISO 日期（`yyyy-MM-dd`）。 |
| `To` | `string` | `—` | 包含端点的结束 ISO 日期（`yyyy-MM-dd`）。 |
| `Days` | `int` | `—` | 申请的休假总天数。 |
| `Status` | `string` | `—` | 审批状态（`"pending"`、`"approved"` 或 `"declined"`）。 |
| `Note` | `string?` | `null` | 可选的休假申请说明备注。 |

## 相关组件

- [CRM contacts](/arc/crm-contacts)：面向外部客户、商机管道与互动时间线的 CRM 工作台。
- [Org chart](/arc/org-chart)：独立使用的交互式组织架构树组件。
- [Team members](/arc/team-members)：团队账号成员与角色管理表格。
- [Roles & permissions](/arc/roles-permissions)：面向工作区权限矩阵的角色配置区块。

## 源码

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/TeamDirectory.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
