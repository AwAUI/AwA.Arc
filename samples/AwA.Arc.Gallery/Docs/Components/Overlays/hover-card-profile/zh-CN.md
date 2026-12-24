---
title: "悬停资料卡"
summary: "结构化的用户或工作区资料卡片，集成头像、在线状态、角色徽章、简介、指标统计与关注切换按钮。"
---

<Demo name="Team directory profile cards" />

## 何时使用

`HoverCardProfile` 为 [Hover card](/arc/hover-card) 或团队成员目录提供统一、结构化的人员与工作区名片布局。它整合了大尺寸 `Avatar`（支持在线状态点）、姓名、可选角色徽章、账号句柄、简介、元信息行、等宽数字统计指标，以及支持受控与非受控模式的关注/操作切换按钮。

- **行内提及预览**：将 `HoverCardProfile` 放入 `HoverCardContent` 中，使评论、提交记录或任务流里的 `@handle` 都呈现一致的人物名片。
- **团队通讯录与贡献者卡片**：在网格或列表卡片中独立渲染 `HoverCardProfile`，配合交互式关注按钮使用。
- **评审人与负责人摘要**：在同一卡片内紧凑展示职责简介、关键统计数字（如仓库数、评审数）与所在地/加入时间。

## 何时不用

- **当前登录用户的账户切换菜单**：请使用 [User menu](/arc/user-menu)，用于承载个人设置、工作区切换与退出登录操作。
- **完整成员资料页**：当需要展示多标签页动态流、详细经历或编辑资料时，请使用 [Profile page](/arc/profile-page)。
- **空间受限的协作者头像堆叠**：请使用 [Avatar group](/arc/avatar-group) 或 [Presence stack](/arc/presence-stack)。
- **仅需单行姓名或快捷键提示**：请使用 [Tooltip](/arc/tooltip)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<HoverCardProfile Name="Ada Lovelace"
                  Handle="@@ada"
                  RoleBadge="维护者"
                  Presence="@PresenceStatus.Online"
                  Bio="设计确定性弹簧动效与 OKLCH 色彩系统。"
                  Meta="苏黎世 · 2024 年加入"
                  ActionLabel="关注"
                  Stats="@_stats" />

@code {
    IReadOnlyList<HoverCardProfileStat> _stats =>
    [
        new("仓库", "42"),
        new("关注者", "3.8k"),
    ];
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var profile = new HoverCardProfile
{
    Name = "Ada Lovelace",
    Handle = "@ada",
    RoleBadge = "维护者",
    Presence = PresenceStatus.Online,
    Bio = "设计确定性弹簧动效与 OKLCH 色彩系统。",
    Meta = "苏黎世 · 2024 年加入",
    ActionLabel = "关注",
    ActiveActionLabel = "已关注",
    Stats = [new("仓库", "42"), new("关注者", "3.8k")],
    FollowingChanged = following => SaveFollowState(following),
};
```

## 示例

### 嵌入 HoverCard 中触发

悬停或聚焦行内提及文本，即可在浮动的 `HoverCard` 表面中展示 `HoverCardProfile`。

<Demo name="Triggered inside HoverCard" />

## 结构与状态

1. **顶部行**：左侧为大号 `Avatar`（`ControlSize.Large`），显示 `Name`、可选 `Initials` 覆盖与 `Presence` 状态点；当 `ActionLabel` 非空时，右侧渲染切换操作按钮。
2. **身份信息块**：单行截断的 `Name`（`text-sm font-semibold`）、可选 `RoleBadge` 徽章（`bg-accent-subtle text-accent`）以及可选 `Handle` 行（`text-xs text-muted`）。
3. **个人简介（`Bio`）**：可选的多行摘要文字（`text-xs text-secondary`）。
4. **元信息行（`Meta`）**：可选的底部信息行，左侧带日历图标，用于展示地区或加入时间。
5. **指标栏（`Stats`）**：可选的带顶部分隔线（`border-border-subtle`）的弹性换行区，以等宽数字（`tabular-nums`）展示 `HoverCardProfileStat` 键值指标。

### 受控与非受控切换状态

- 传入 `Following`（`bool?`）与 `FollowingChanged` 可由外部状态管理关注状态；省略 `Following` 时则使用 `DefaultFollowing` 进行内部非受控切换。
- 无论处于哪种模式，每次点击操作按钮都会触发 `OnAction` 回调。
- 根元素会同步输出 `data-following="true|false"` 属性，操作按钮则会设置 `aria-pressed`。

### 最佳实践

- **将 `Stats` 控制在两到三项**：避免在 `HoverCardContent`（默认 `w-72`）内垂直溢出或遮挡过多页面内容。
- **保持 `Name` 简洁并将 `@handle` 放在 `Handle`**：过长姓名会自动省略截断（`truncate`），确保右侧 `RoleBadge` 始终清晰可见。
- **交互按钮的适用边界**：在 `HoverCard` 中，鼠标移入卡片可点击 `ActionLabel` 按钮；但若按钮是键盘用户的核心交互目标，建议独立展示 `HoverCardProfile` 或放在 [Popover](/arc/popover) 中。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 可选的关注/操作按钮带有 `arc-press-96` 按压微缩放反馈，并在强调填充态（`bg-accent`）与激活描边态（`bg-surface border-border`）之间进行平滑颜色过渡（`transition-colors`）。

## 无障碍与键盘

- 操作按钮带有 `type="button"`、`aria-pressed="true|false"` 以及 `focus-visible:ring-2 focus-visible:ring-focus-ring` 键盘焦点环。
- 装饰性图标（如 `Meta` 旁的日历图标）设置了 `pointer-events-none`。
- 在目录网格等独立场景中使用时，键盘用户可通过 `Tab` 直接聚焦到操作按钮，并通过 `Enter` 或 `Space` 切换状态。

## API 参考

`HoverCardProfile` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | 可选的主操作按钮文案（如 `"Follow"`）。 |
| `ActiveActionLabel` | `string` | `"Following"` | 当 `Following` 为 `true` 时按钮显示的文案。 |
| `Bio` | `string?` | `null` | 可选的个人或工作区简介文本。 |
| `DefaultFollowing` | `bool` | `false` | 非受控模式下的初始切换状态。 |
| `Following` | `bool?` | `null` | 受控模式下的操作按钮切换状态。 |
| `Handle` | `string?` | `null` | 可选的账号句柄或邮箱（如 `"@ada"`）。 |
| `Initials` | `string?` | `null` | 可选的头像首字母缩写覆盖文本。 |
| `Meta` | `string?` | `null` | 可选的底部元信息文本（如所在地或加入日期）。 |
| `Name` | `string` | `""` | 人员或实体的显示名称。 |
| `Presence` | `PresenceStatus` | `PresenceStatus.None` | 头像上展示的在线状态（`None`、`Online`、`Away`、`Busy`、`Offline`）。 |
| `RoleBadge` | `string?` | `null` | 可选的角色或认证胶囊徽章文案。 |
| `Stats` | `IReadOnlyList<HoverCardProfileStat>?` | `null` | 底部指标标签/数值对列表。 |
| `FollowingChanged` | `Action<bool>?` | `null` | 操作/关注按钮切换状态时触发的回调。 |
| `OnAction` | `Action?` | `null` | 每次点击操作按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到资料卡容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的其余未匹配属性。 |

## 配套类型

### `HoverCardProfileStat`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 指标名称标签（如 `"Repos"`）。 |
| `Value` | `string` | `—` | 以等宽数字样式呈现的指标值（如 `"42"`）。 |

### `PresenceStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示头像在线状态点。 |
| `Online` | `1` | 显示在线状态指示点。 |
| `Away` | `2` | 显示离开/空闲状态指示点。 |
| `Busy` | `3` | 显示忙碌/请勿打扰状态指示点。 |
| `Offline` | `4` | 显示离线状态指示点。 |

## 相关组件

- [Hover card](/arc/hover-card)：支持可配置打开/关闭延迟的悬停与聚焦预览卡片。
- [Avatar](/arc/avatar)：支持首字母回退与在线状态标识的圆形头像组件。
- [Avatar group](/arc/avatar-group)：紧凑重叠的团队成员头像组。
- [Popover](/arc/popover)：适用于点击触发且包含完整交互操作面板的锚定浮层。
- [Profile page](/arc/profile-page)：完整页面的个人资料视图与动态展示。

## 源码

- `src/AwA.Arc.Primitives/Overlays/HoverCardProfile.cs`
- NuGet 包：`AwAUI.Arc`
