---
title: "团队成员"
summary: "工作区成员名录区块，集成滚动席位计数徽标、快速邮箱邀请栏、实时搜索与角色筛选、行内角色切换、待接受邀请列表以及两步移除确认。"
---

<Demo name="Team members" />

## 何时使用

`TeamMembers` 是工作区设置页面的核心成员管理区块：将快速邀请工具栏、按姓名或邮箱的实时搜索、角色筛选（`All`、`Owner`、`Admin`、`Editor`、`Viewer`）、带 `PresenceStatus` 头像的成员行、行内角色切换、两步移除确认以及独立的待接受邀请列表整合在同一视图中。页头内置的 `AnimatedCounter` 徽标实时统计已占席位（正式成员 + 待接受邀请）与 `SeatLimit` 的对比。

- **工作区访问权限管理**：查看每位成员的姓名、邮箱、在线状态点与当前角色，同时将 `Owner` 徽标保持为只读状态，防止所有者权限被误降级或移除。
- **快速邀请与席位上限控制**：在快速邀请输入框中输入邮箱并点击 `"Invite"`（或按 `Enter`），即可添加一条默认角色为 `Editor` 的待接受邀请，并滚动更新页头席位数；格式无效或工作区内已存在的邮箱会在输入框下方显示 `text-danger` 校验提示并播报错误，而不会占用席位。当 `all.Count >= SeatLimit` 时，`"Invite"` 按钮会自动禁用且不再响应 `Enter` 提交。
- **安全的成员移除确认**：点击垃圾桶按钮会在当前行原地切换为 `"Confirm remove"` 与 `"Cancel"` 按钮，无需弹出模态对话框即可防止误删。

## 何时不用

- **专注于批量推荐邀请的弹窗或卡片**：需要联系人推荐胶囊与 `UsageMeter` 用量条而不展示完整成员名录时，请使用 [邀请成员](/arc/invite-people)。
- **编辑各角色的具体权限**：需要勾选配置每个角色的操作权限时，请使用 [角色与权限](/arc/roles-permissions)。
- **面向浏览的部门通讯录**：侧重浏览同事职位、部门与联系方式而非席位访问控制时，请使用 [团队通讯录](/arc/team-directory)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<TeamMembers SeatLimit="12" Class="max-w-4xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var members = new TeamMembers
{
    SeatLimit = 20,
    Class = "max-w-4xl mx-auto",
};
```

### 结构

- **页头栏**：用户组图标、`"Team members"` 标题、副标题，以及内嵌 `AnimatedCounter` 与 `"/ {SeatLimit} seats"` 的次要样式 `Badge`。
- **工具栏**：左侧为快速邀请 `Input`（占位文本 `"Quick invite by email..."`，未达上限时支持 `Enter` 提交，并可在下方渲染错误提示）与 `"Invite"` 按钮；右侧为 `SearchField` 搜索框与角色筛选 `Select`。
- **正式成员列表**：每行显示带 `PresenceStatus` 的小号 `Avatar`、姓名、邮箱以及右侧操作区——所有者显示描边 `"Owner"` 徽标；普通成员显示行内角色 `Select` 与删除图标按钮，触发删除后原地切换为 `"Confirm remove"` / `"Cancel"` 按钮组。
- **待接受邀请区**：存在至少一条待接受邀请时渲染，展示受邀人 `Avatar`、邮箱、`"Invited as {Role}"` 说明以及幽灵样式 `"Revoke"` 按钮。

### 筛选与实时更新

搜索会结合当前选中的角色筛选条件，对成员姓名与邮箱执行不区分大小写的匹配。快速邀请会校验基础邮箱格式（不含空格的 `local@domain.tld`），并拦截与现有成员重复的邮箱（不区分大小写），显示内联错误提示（`"Enter a valid email address to invite."` 或 `"{email} is already in this workspace."`），并在下次输入时清除错误状态。有效邀请、角色变更、移除成员与撤回待接受邀请均会立即刷新列表，并向 `BlockAnnouncer` 发送状态通知。

### 组合与外壳属性

`TeamMembers` 使用共享的 `arc-block-card` 外壳包裹内容。可通过 `Class` 向外层容器合并 Tailwind/Arc 工具类，并通过 `Rest` 转发 `id`、`data-*` 或 `aria-*` 等属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **滚动席位计数**：发送快速邀请或移除成员/待接受邀请时，页头的 `AnimatedCounter` 会逐位滚动至最新数字。
- **卡片与状态过渡**：遵循 `ArcThemeManager.MotionLevel`。在 `ArcMotionLevel.Reduced` 下，`.arc-block-card` 与计数器会跳过空间滑动与滚动效果；在 `ArcMotionLevel.Off` 下，所有数字与行列表更新立即完成。

## 无障碍与键盘

- **实时状态播报**：邀请同事、邀请校验/重复错误、变更成员角色、移除成员以及撤回待接受邀请均会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **键盘导航**：按 `Tab` 可依次聚焦快速邀请 `Input`（有余位时按 `Enter` 提交）、`"Invite"` 按钮、`SearchField`、角色筛选 `Select`、每个成员行的角色 `Select` 与移除按钮（或 `"Confirm remove"` / `"Cancel"`），以及待接受行中的 `"Revoke"` 按钮。
- **两步确认保护与图标标签**：垃圾桶图标按钮内置 `aria-label="Remove {Name}"`，点击后会在原地切换确认操作，为键盘和指针用户提供明确的取消路径，避免误触发不可逆移除。

## API 参考

`TeamMembers` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SeatLimit` | `int` | `12` | 工作区席位上限；当正式成员与待接受邀请总数达到或超过该值时，快速邀请按钮会被禁用。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [邀请成员](/arc/invite-people)：专注邀请流程的区块，提供推荐联系人标签与席位计量条。
- [角色与权限](/arc/roles-permissions)：定义工作区各个角色操作权限的矩阵。
- [个人资料页](/arc/profile-page)：展示单个成员的简介、统计指标、动态与项目标签页。
- [团队通讯录](/arc/team-directory)：按部门与联系方式浏览团队成员。
- [动态计数器](/arc/animated-counter)：驱动页头席位徽标数字滚动的基础组件。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/People/TeamMembers.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
