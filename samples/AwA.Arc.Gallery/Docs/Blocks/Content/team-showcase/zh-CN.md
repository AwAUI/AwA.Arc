---
title: "团队风采"
summary: "带部门筛选胶囊（含人数统计）、头像与在线状态卡片，以及点击即可展开个人简介的团队成员展示区块。"
---

<Demo name="Team showcase" />

## 何时使用

`TeamShowcase` 用于在关于我们、招聘介绍或团队致谢页面上展示产品背后的核心成员。顶部根据成员所属部门自动生成带人数统计的筛选胶囊，下方以响应式三栏网格排列成员卡片；每张卡片展示带 `PresenceStatus` 状态点的 `Avatar` 头像、部门徽章、姓名、职位与所在城市，点击卡片即可在原位展开 `Bio` 个人简介并高亮当前卡片边框。

- **公司关于页**：展示设计、工程与产品团队架构及成员专长。
- **招聘介绍页**：按部门（如 `Design`、`Engineering`、`Product`）筛选，让候选人提前了解未来共事的团队。
- **项目或工作室致谢页**：集中呈现核心贡献者及其工作地点与职责方向。

## 何时不用

- **需要按关键词搜索邮箱、工号或查看完整员工名录**：请使用 [Team directory](/arc/team-directory)。
- **在应用后台邀请成员、分配席位或修改角色权限**：请使用 [Team members](/arc/team-members) 或 [Roles & permissions](/arc/roles-permissions)。
- **展示外部客户评价或媒体引语**：请使用 [Studio perspectives](/arc/studio-perspectives)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<TeamShowcase Heading="The people behind Northwind"
              Subheading="Select any card to read their bio and focus area." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

var showcase = new TeamShowcase
{
    Heading = "The people behind Northwind",
    Subheading = "Filter by department or click any portrait card to read their bio.",
    Members =
    [
        new("m1", "Mara Okonjo", "Head of Design", "Design", "Lisbon", "Draws the first version of everything on paper.", PresenceStatus.Online),
        new("m2", "Teo Lindgren", "Staff Engineer", "Engineering", "Stockholm", "Owns the real-time sync engine.", PresenceStatus.Away),
        new("m3", "Elena Alvarez", "Accessibility Lead", "Engineering", "London", "Owns roving keyboard focus and ARIA contracts.", PresenceStatus.Online),
    ],
};
```

### 结构与交互状态

1. **顶部标题栏**：显示用户组图标、`Heading`、`Subheading`，以及右侧人数汇总徽章（`"{filtered.Count} of {members.Count} members"`）。
2. **部门筛选胶囊栏**：自动汇总 `"All"` 及 `Members` 中出现的所有不重复 `Department`，并在每个胶囊旁显示该部门人数。
3. **响应式三栏网格（`grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`）**：
   - **默认卡片**：展示大号 `Avatar`（带 `PresenceStatus` 在线状态点）、描边部门徽章、`Name`、`Role`、定位图标加 `Location`，以及强调色提示 `"Click to reveal bio"`。
   - **展开卡片**：点击卡片切换展开状态（默认初始展开 `"m1"`），卡片边框变为 `border-accent bg-accent-subtle/25 shadow-resting`，部门徽章切换为 `BadgeVariant.Accent`，并在细分隔线下方显示 `Bio` 个人简介。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 成员卡片应用 `.arc-mkt-card`，在展开与收起简介时通过 `180ms var(--ease-arc-standard)` 平滑过渡边框、底色与阴影。
- 筛选胶囊、`Badge` 与 `Avatar` 遵循全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）；在 **Reduced** 模式下卡片过渡缩短为 `120ms` 透明度渐变，**Off** 模式下立即完成状态切换。

## 无障碍与键盘

- **显式文本与触屏友好**：成员职位、部门、所在城市与展开后的简介均以清晰文本渲染，不依赖鼠标悬停浮层，在触屏与桌面端均可直接点击阅读。
- **高对比展开态与无障碍状态**：每张成员卡片均渲染为带 `aria-expanded`（`"true"` / `"false"`）与 `focus-visible:ring-2` 的 `<button type="button">`，展开后通过强调色边框、淡底色以及分隔线体现状态变化。
- **键盘导航**：`Tab` / `Shift+Tab` 可依次遍历顶部的部门筛选 `PillButton` 与每张成员卡片按钮；按 `Enter` 或 `Space` 可应用部门过滤或展开/收起对应成员简介。

## API 参考

`TeamShowcase` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Meet the people behind Arc"` | 显示在区块顶部标题栏的主标题。 |
| `Subheading` | `string` | `"Click any portrait card to read their bio and focus area."` | 显示在主标题下方的副标题说明。 |
| `Members` | `IReadOnlyList<TeamMemberProfile>?` | `null` | 展示在网格中的团队成员资料列表；为 `null` 或空时使用内置 6 名示例成员。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `PresenceStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 隐藏成员 `Avatar` 上的在线状态指示点。 |
| `Online` | `1` | 显示绿色在线状态圆点，表示当前活跃可用。 |
| `Away` | `2` | 显示琥珀色离开状态圆点，表示成员暂时离开。 |
| `Busy` | `3` | 显示红色忙碌/勿扰状态圆点。 |
| `Offline` | `4` | 显示中性灰离线状态圆点，表示当前不在线。 |

### `TeamMemberProfile`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 成员唯一标识符，用于追踪当前展开简介的卡片。 |
| `Name` | `string` | `—` | 成员姓名，同时用于生成 `Avatar` 首字母缩写与配色。 |
| `Role` | `string` | `—` | 显示在姓名下方的职位头衔。 |
| `Department` | `string` | `—` | 所属部门名称，用于卡片徽章及自动生成部门筛选胶囊。 |
| `Location` | `string` | `—` | 定位图标旁展示的城市或办公地点。 |
| `Bio` | `string` | `—` | 点击卡片后在分隔线下方展开的个人简介。 |
| `Status` | `PresenceStatus` | `PresenceStatus.Online` | 渲染在成员 `Avatar` 角标上的在线状态。 |

## 相关组件

- [Team directory](/arc/team-directory)：支持搜索、查看联系方式的完整团队成员名录。
- [Team members](/arc/team-members)：用于管理团队席位、邀请与成员列表的应用管理区块。
- [Offices map](/arc/offices-map)：带日光晨昏线和当地时间的全球工作室分布图。
- [Studio perspectives](/arc/studio-perspectives)：用于展示客户评价与团队观点的引语展示区块。
- [Avatar](/arc/avatar)：每张成员卡片中使用的带在线状态点头像原语。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/TeamShowcase.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
