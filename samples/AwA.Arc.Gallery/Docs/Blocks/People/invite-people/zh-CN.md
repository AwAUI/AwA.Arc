---
title: "邀请成员"
summary: "工作区邀请撰写区块，包含邮箱输入、角色选择、一键推荐标签、实时席位用量条，以及支持行内修改角色与撤回的待接受邀请列表。"
---

<Demo name="Invite people" />

## 何时使用

`InvitePeople` 是“邀请成员”流程背后的自包含协作面板：顶部是包含邮箱输入框、角色选择器和发送按钮的撰写行，下方搭配快速添加推荐标签、工作区席位用量条，以及实时更新的待接受邀请列表。点击推荐标签时，若仍有空余席位，会直接发出邀请并将标签标记为已邀请；每次邀请都会立即更新 `UsageMeter`，将新记录插入待接受列表顶部，并通过 `BlockAnnouncer` 向屏幕阅读器播报状态变更。

- **工作区引导与团队扩容**：管理员无需离开当前弹窗或设置卡片，即可通过输入邮箱或点选通讯录推荐成员来邀请协作者。
- **按席位上限计费的套餐**：`ActiveSeats` 加上实时待接受邀请数共同驱动顶部徽标与 `UsageMeter`。当 `totalUsed >= SeatLimit` 时，顶部徽标切换为 `BadgeVariant.Warning`，发送按钮禁用，推荐标签也不再继续添加新邀请。
- **就地管理尚未接受的邀请**：直接在待接受列表中修改受邀人的角色（`Admin`、`Editor`、`Viewer`），或撤回尚未接受的邀请。

## 何时不用

- **同时管理现有正式成员与待接受邀请**：需要可搜索的成员名录、角色筛选及行内移除确认时，请使用 [团队成员](/arc/team-members)。
- **配置各角色的具体权限范围**：需要按权限项勾选的角色矩阵时，请使用 [角色与权限](/arc/roles-permissions)。
- **普通的关键词或标签录入**：条目不涉及席位上限与待接受状态追踪时，请使用 [标签输入](/arc/tag-input)。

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

<InvitePeople ActiveSeats="9"
              SeatLimit="15"
              Suggestions="@_suggestedTeammates"
              Class="mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

var inviteBlock = new InvitePeople
{
    ActiveSeats = 6,
    SeatLimit = 10,
    Suggestions =
    [
        new("s1", "Nadia Patel", "Staff Designer", "nadia@acme.dev", "Design", "NP", PresenceStatus.Online),
        new("s2", "Liam O'Connor", "Backend Engineer", "liam@acme.dev", "Platform", "LO", PresenceStatus.Away),
        new("s3", "Hana Sato", "QA Lead", "hana@acme.dev", "Quality", "HS", PresenceStatus.Online),
    ],
};
```

### 结构

- **页头栏**：显示用户组图标、标题（"Invite teammates"）、副标题以及实时席位徽标（`{totalUsed} / {SeatLimit} seats`），达到上限时由 `BadgeVariant.Secondary` 切换为 `BadgeVariant.Warning`。
- **邀请撰写行**：自适应换行的行布局，包含带标签的邮箱 `Input`（占位文本 `"teammate@company.com"`）、角色 `Select` 下拉框（`Admin`、`Editor`、`Viewer`，默认为 `Editor`）和主按钮 `"Send invite"`。
- **推荐标签区**：为 `Suggestions` 中的每位 `BlockPerson` 渲染一个胶囊按钮。已在待接受列表中的邮箱会显示 `"Invited"` 并保持激活态，防止重复邀请。
- **席位用量条**：使用 `UsageMeter` 展示 `"Workspace seats (active + pending)"` 与 `SeatLimit` 的占用比例。
- **待接受邀请卡片**：按最新优先列出每条待接受邀请，展示 `Avatar`、显示名称、邮箱与发送时间、行内角色 `Select` 和幽灵样式 `"Revoke"` 按钮；全部撤回后显示空状态提示。

### 校验与席位统计

提交邮箱时（点击 **Send invite** 或在邮箱 `Input` 中按回车提交）会去除首尾空白，校验包含有效的本地部分、`@`、带 `.` 的域名且不含空格，同时检查是否已存在同邮箱的待接受邀请。若格式无效或重复邀请，邮箱 `Input` 会设置 `Invalid = true` 并展示行内错误（`"Enter a valid email address to invite."` 或 `"{email} already has a pending invite."`），保留当前输入并通过 `BlockAnnouncer` 播报提示。校验通过的邀请会从邮箱前缀提取默认显示名称（通过推荐标签触发时则使用联系人姓名），以 `"Just now"` 插入待接受列表顶部，清空输入框并更新实时席位数。

### 组合与外壳属性

`InvitePeople` 使用共享的 `arc-block-card` 外壳（`max-w-xl w-full`）。可通过 `Class` 向根节点合并 Tailwind/Arc 工具类，也可通过 `Rest` 传入 `id` 或 `aria-label` 等透传属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **卡片、胶囊按钮与席位条**：过渡效果遵循 `ArcThemeManager.MotionLevel`（定义于 `arc-blocks.css`）。在 `ArcMotionLevel.Full` 下，`.arc-block-card` 在 160 ms 内平滑过渡边框与阴影，`.arc-block-pill` 在 150 ms 内过渡背景和边框颜色，`UsageMeter` 进度条沿 `--ease-arc-smooth` 在 320 ms 内伸缩宽度。
- **减弱与关闭模式**：`ArcMotionLevel.Reduced` 将卡片与进度条过渡收敛为 120 ms 的透明度渐变；`ArcMotionLevel.Off` 则立即应用所有状态变更，不播放动画。

## 无障碍与键盘

- **实时状态播报**：每次成功发出邀请、邮箱格式错误提示及撤回操作都会更新内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **键盘导航**：按 `Tab` 可依次聚焦邮箱 `Input`、角色 `Select`、`"Send invite"` 按钮、各个推荐胶囊按钮（附带 `aria-pressed`）以及每条待接受记录中的角色 `Select` 与 `"Revoke"` 按钮。
- **对比度与焦点环**：语义化 OKLCH 令牌确保浅色与深色主题下的可读对比度，可交互按钮与胶囊在键盘聚焦时显示 `focus-visible:ring-2` 焦点环。若同一页面放置多个邀请面板，建议通过 `Rest` 传入具象化的 `aria-label`。

## API 参考

`InvitePeople` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveSeats` | `int` | `9` | 已占用的正式席位数，将与待接受邀请数合计并与 `SeatLimit` 比较。 |
| `SeatLimit` | `int` | `15` | 工作区席位上限；达到或超出该值时禁用发送按钮，并将页头徽标切换为警告样式。 |
| `Suggestions` | `IReadOnlyList<BlockPerson>` | `3 items` | 展示在撰写行下方的一键推荐联系人集合。 |
| `Class` | `string?` | `null` | 合并到组件根节点（`max-w-xl w-full`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `BlockPerson` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 推荐联系人的稳定标识符。 |
| `Name` | `string` | `—` | 显示在推荐标签与头像上的姓名。 |
| `Role` | `string` | `—` | 联系人的职位或工作区角色说明。 |
| `Email` | `string` | `—` | 用于校验是否已邀请及发送邀请的邮箱地址。 |
| `Team` | `string?` | `—` | 可选的所属部门或团队名称。 |
| `Initials` | `string?` | `—` | 无头像图片时显式指定的手写首字母缩写。 |
| `Status` | `PresenceStatus` | `PresenceStatus.Online` | 联系人的在线状态。 |

### `PresenceStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示在线状态圆点。 |
| `Online` | `1` | 在线且当前可联系。 |
| `Away` | `2` | 暂时离开或空闲。 |
| `Busy` | `3` | 忙碌或请勿打扰状态。 |
| `Offline` | `4` | 已离线或不可达。 |

## 相关组件

- [团队成员](/arc/team-members)：包含成员搜索、角色筛选、快速邀请与行内移除确认的完整成员管理视图。
- [角色与权限](/arc/roles-permissions)：带锁定所有者权限与未保存更改审阅栏的角色权限矩阵。
- [个人资料页](/arc/profile-page)：含封面横幅、统计指标、动态/项目标签页及行内编辑模式的个人主页区块。
- [用量仪表](/arc/usage-meter)：用于追踪席位配额的独立进度计量组件。
- [标签输入](/arc/tag-input)：适用于普通自由文本标签的轻量级标签输入框。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/People/InvitePeople.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
