---
title: "在线成员堆叠"
summary: "实时协作头像堆叠组件，配备确定性 2 px 身份色环、零重建滑动姓名活动胶囊、720 ms 新成员入场脉冲环、滚动 +N 溢出徽标与按活动状态分组的展开成员花名册。"
---

<Demo name="Preview" />

## 何时使用

`PresenceStack` 用于实时展示此刻正在查看、编辑、输入或处于空闲状态的协作成员。它专为 60 fps 弹簧动效且零逐帧 DOM 重建而设计（悬停滑动和弹簧动画期间 `BuildCount` 保持不变）：每位协作者拥有确定性着色的 2 px 身份色环，新加入成员伴随扩散脉冲环放大入场，单个浮动姓名与活动胶囊在头像上方平滑滑动而不挤压相邻头像，溢出成员则会收拢到滚动的 `+N` 花名册弹窗中。

- **多人协同文档、白板与工作流编辑器**：在文档顶部栏展示正在编辑与输入的成员，通过 `SelfId` 标注 `" (you)"` 并通过 `OnUserClick` 支持点击跟随视角。
- **实时故障控制台与工单协作**：让值班人员知道此刻还有谁在查看同一条故障或工单，区分正在编辑与 `Idle`（降暗为 `0.45` 透明度）的观察者。
- **实时演示与评审会话**：在头像堆叠旁搭配滚动的 `"N viewing"` 计数胶囊（`ShowCount` + `CountLabel`）以及按 `PresenceActivity` 分组的 `"Here now"` 成员列表。

## 何时不用

- **无实时在线状态的固定团队或经办人列表**：请使用 [头像组](/arc/avatar-group)。
- **仅展示单个人物或智能体身份**：请使用 [头像](/arc/avatar)。
- **统计全球或地理维度上的匿名访客总量**：请使用 [实时访客](/arc/live-visitors)。
- **在画布中追踪每个人的精确光标坐标**：请配合使用 [智能体光标](/arc/agent-cursor) 或画布光标覆盖层。

## 用法

安装 `AwAUI.Arc.Pro`，并在应用启动时注册 Arc 主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Pro

<PresenceStack MaxVisible="4"
               SelfId="u1"
               Heading="Here now"
               CountLabel="viewing"
               Users="@_collaborators"
               OnUserClick="@FollowCollaborator" />
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Pro;

var collaborators = new List<PresenceUser>
{
    new("u1", "Mira Holt", "Editing Pricing", PresenceActivity.Editing),
    new("u2", "Tobias Brandt", "Typing in Summary...", PresenceActivity.Typing),
    new("u3", "Chloe Nguyen", "Viewing Roadmap", PresenceActivity.Viewing),
    new("u4", "Daniel Kim", "Idle · 4m ago", PresenceActivity.Idle),
    new("u5", "Samira Patel", "Reviewing Copy", PresenceActivity.Viewing),
};

var stack = new PresenceStack
{
    MaxVisible = 4,
    SelfId = "u1",
    Heading = "Here now",
    Users = collaborators,
    OnUserClick = user => FollowCollaborator(user.Id),
    OnRosterOpenChange = open => LogRosterToggle(open),
};
```

## 示例

### 尺寸、身份色环与计数格式

`Size` 支持 `ControlSize.Small`（32 px）、`ControlSize.Medium`（40 px，默认）和 `ControlSize.Large`（48 px）三种直径预设，并自动使用基于 FNV-1a 哈希的确定性色环（或自定义 `PresenceUser.RingColor`），当状态为 `PresenceActivity.Idle` 时自动降暗。设置 `CountLabel`（如 `"viewing"`）可自定义右侧滚动计数后缀。

<Demo name="Sizes, ring identities & count formats" />

### 减弱与关闭动效

`MotionLevel`（或全局 `ArcThemeManager.MotionLevel`）会协同调整所有动画层：**Reduced** 下悬停抬升、入场脉冲环、胶囊横向滑动与三点输入波形全部退化为短暂淡入淡出；**Off** 下所有状态变化立即就位且不启动任何定时器。

<Demo name="Reduced & Off motion" />

## 结构与状态

1. **重叠头像堆叠**：按 `MaxVisible`（限制在 `1..12`，默认 `4`）渲染带 2 px 身份色环的圆形头像（开启 `IsNewestFirst` 时最新加入者排在最前且位于顶层）。
2. **脉冲与输入动画绘制层**：每个头像独立的 `DrawingSurface` 在挂载后新成员加入时绘制 720 ms 扩散脉冲环，并在 `Activity == PresenceActivity.Typing` 时播放三点波浪动画。
3. **滑动姓名与活动胶囊**：悬浮在堆叠上方的单一浮标胶囊，随着指针悬停或键盘焦点移动平滑插值 X 坐标、宽度、抬升高度与透明度（`CurrentLabelX`、`CurrentLabelWidth`），同时保证相邻头像零位移。
4. **滚动 `+N` 溢出徽标与计数胶囊**：将超出人员收进 `+N` 芯片，并在开启 `ShowCount` 时显示实时人数统计。
5. **可展开花名册弹窗**：点击 `+N` 芯片（或调用 `OpenRoster()` / `ToggleRoster()`）打开弹窗，默认按 `GroupRosterByActivity`（`Typing → Editing → Viewing → Idle`）分组排序展示在 `Heading` 下，点击行可触发 `OnUserClick`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 类名合并到根容器上，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其主题样式引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`PresenceStack` 借助保留元素的 `Element.SetStyleOverrides` 与 `PresenceStackAnimator` 以 60 fps 驱动内部视觉抬升（`-2 px`、`1.03×` 缩放）、层级提升、新成员放大与 720 ms 脉冲环、水平重排滑动以及平滑胶囊过渡（静止且无人输入时 `HasActiveTimers` 降为 `false`）。遵循 `ArcThemeManager.MotionLevel` 或实例级 `MotionLevel`：**Full** 完整播放弹簧物理与打字点波形，**Reduced** 退化为无空间位移的轻柔淡入淡出，**Off** 立即跳变。

## 无障碍与键盘

- **语义角色与 ARIA**：堆叠与花名册弹窗使用 `region`、`group`、`dialog`、`menuitem` 与 `status` 角色，并配置 `aria-label`（`Label`）、`aria-expanded`、`aria-haspopup`、`aria-hidden` 与 `aria-atomic`。
- **礼貌加入/离开播报**：当 `AnnouncesChanges` 为 `true` 时，挂载后的成员加入与离开会通过 `aria-live="polite"` 实时播报（记录于 `LastAnnouncement` / `AnnouncementHistory`）。
- **显式空闲文本**：`IdleText`（默认 `"Idle"`）确保离开状态不仅通过降低透明度传达，也会明确出现在读屏标签与花名册徽标中。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowDown` | 在可见头像与 `+N` 溢出按钮之间向后移动焦点（花名册打开时在成员行间下移）。 |
| `ArrowLeft` / `ArrowUp` | 在可见头像与 `+N` 溢出按钮之间向前移动焦点（花名册打开时在成员行间上移）。 |
| `Home` / `End` | 跳转到头像堆叠或展开花名册的第一项或最后一项。 |
| `Enter` / `Space` | 在 `+N` 按钮上打开/关闭花名册弹窗，或在花名册行上触发 `OnUserClick`。 |
| `Escape` | 关闭展开的花名册弹窗并将焦点归还触发按钮。 |

## 响应式与性能说明

- **零重建悬停与弹簧动画**：指针在头像间滑动仅更新保留元素样式覆写与隔离的 `PresencePillChannel`，60 fps 动画帧期间 `BuildCount` 保持为零增量。
- **静止零定时器**：当所有弹簧落定且无成员处于 `PresenceActivity.Typing` 状态时，组件会彻底销毁帧定时器（`HasActiveTimers == false`）。

## API 参考

`PresenceStack` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnnouncesChanges` | `bool` | `true` | 为挂载后的成员加入与离开开启礼貌的 `aria-live` 实时播报。 |
| `CountLabel` | `string?` | `null` | 滚动人数后的可选后缀文案（如 `"viewing"`）；为 `null` 时使用默认内置文案。 |
| `GroupRosterByActivity` | `bool` | `true` | 按实时活动状态对花名册分组并排序（`Typing` → `Editing` → `Viewing` → `Idle`）。 |
| `Heading` | `string` | `"Here now"` | 可展开花名册弹窗顶部的标题文案。 |
| `IdleText` | `string` | `"Idle"` | 用于空闲状态协作者的徽标、提示与无障碍描述文本。 |
| `IsNewestFirst` | `bool` | `false` | 为 `true` 时将最新到达的协作者排在最前面与最上层。 |
| `Label` | `string` | `"Viewing now"` | 堆叠区域的无障碍地标名称。 |
| `MaxVisible` | `int` | `4` | 折叠进滚动 `+N` 芯片前最多显示的头像数量（限制在 `1..12`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选实例级动效级别覆写（`Full`、`Reduced`、`Off`）；为 `null` 时继承主题动效。 |
| `SelfId` | `string?` | `null` | 当前用户的协作者 `Id`，在浮动胶囊、花名册与无障碍标签中附加 `" (you)"` 标记。 |
| `ShowCount` | `bool` | `true` | 是否在头像堆叠旁显示滚动协作者人数胶囊。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 头像直径预设：`Small`（32 px）、`Medium`（40 px）或 `Large`（48 px）。 |
| `Users` | `IReadOnlyList<PresenceUser>` | `[]` | 在线协作者列表，包含 `Activity`、`ActivityDetail`、可选 `AvatarSrc` 与 `RingColor`。 |
| `OnHoverChange` | `Action<PresenceUser?>?` | `null` | 悬停或聚焦的头像发生变化时触发（离开时传入 `null`）。 |
| `OnReady` | `Action<PresenceStack>?` | `null` | 组件首次挂载完成时传入自身实例的可选回调。 |
| `OnRosterOpenChange` | `Action<bool>?` | `null` | 可展开花名册弹窗打开或关闭时触发的回调。 |
| `OnUserClick` | `Action<PresenceUser>?` | `null` | 点击花名册中的协作者行时触发（例如点击跟随其光标）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `[]` | 只读属性，记录所有 `aria-live` 加入/离开播报历史。 |
| `BuildCount` | `int` | `0` | 只读属性，`Build()` 累计执行次数（悬停滑动和动画帧期间不会增加）。 |
| `CurrentLabelLiftY` | `double` | `0` | 只读属性，滑动姓名胶囊当前的垂直抬升偏移（像素）。 |
| `CurrentLabelOpacity` | `double` | `0` | 只读属性，滑动姓名胶囊当前的不透明度（`0..1`）。 |
| `CurrentLabelWidth` | `double` | `0` | 只读属性，滑动姓名胶囊当前的动画宽度（像素）。 |
| `CurrentLabelX` | `double` | `0` | 只读属性，滑动姓名胶囊中心在堆叠坐标系下的当前横坐标。 |
| `HasActiveTimers` | `bool` | `false` | 只读属性，当前是否有动画帧定时器正在运行。 |
| `HasTypingAnimation` | `bool` | `false` | 只读属性，三点打字指示波浪动画当前是否在运行。 |
| `HoveredIndex` | `int` | `-1` | 只读属性，当前悬停或聚焦的可见头像索引（无则为 `-1`）。 |
| `HoveredUser` | `PresenceUser?` | `null` | 只读属性，当前悬停或聚焦的 `PresenceUser`（无则为 `null`）。 |
| `IsAnimating` | `bool` | `false` | 只读属性，当前是否有弹簧、淡入淡出、脉冲或打字动画正在步进。 |
| `IsRosterOpen` | `bool` | `false` | 只读属性，指示可展开花名册弹窗当前是否打开。 |
| `LastAnnouncement` | `string` | `""` | 只读属性，最近一次 `aria-live` 播报文本。 |
| `LastHoveredUser` | `PresenceUser?` | `null` | 只读属性，滑动胶囊中展示的最近一位协作者（淡出期间仍保留）。 |
| `OrderedUsers` | `IReadOnlyList<PresenceUser>` | `[]` | 只读属性，按显示顺序去重排列后的协作者集合。 |
| `OverflowCount` | `int` | `0` | 只读属性，折叠进 `+N` 芯片的协作者人数。 |
| `TargetLabelWidth` | `double` | `0` | 只读属性，滑动姓名胶囊的目标收敛宽度。 |
| `TargetLabelX` | `double` | `0` | 只读属性，滑动姓名胶囊的目标收敛中心横坐标。 |
| `ViewerCount` | `int` | `0` | 只读属性，去重后的在线协作者总人数。 |
| `VisibleCount` | `int` | `0` | 只读属性，当前渲染的可见头像槽位数量。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用弹簧物理、脉冲环、滑动胶囊与三点输入波形动画。 |
| `Reduced` | `1` | 将空间位移与脉冲替换为短暂透明淡入淡出。 |
| `Off` | `2` | 禁用全部动效，状态更新立即生效且不开启定时器。 |

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 32 px 紧凑头像槽位，适合密集顶栏与工具栏。 |
| `Medium` | `1` | 40 px 标准头像槽位（默认）。 |
| `Large` | `2` | 48 px 醒目头像槽位，适合详情页头部展示。 |

### `PresenceActivity`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Editing` | `0` | 协作者当前正在编辑内容。 |
| `Viewing` | `1` | 协作者当前正在查看页面或文档。 |
| `Typing` | `2` | 协作者正在输入，显示三点波浪动画指示器。 |
| `Idle` | `3` | 协作者保持连接但处于空闲，头像变淡并标注 `IdleText`。 |

### `PresenceUser`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 协作者唯一标识符，用于去重、增量对比及 `SelfId` 匹配。 |
| `Name` | `string` | `—` | 显示姓名，用于首字母回退、浮动胶囊、花名册与 `aria-label`。 |
| `ActivityDetail` | `string?` | `null` | 可选的活动详情文案（例如 `"Editing Pricing"` 或 `"Idle · 4m ago"`）。 |
| `Activity` | `PresenceActivity` | `PresenceActivity.Viewing` | 当前实时活动状态（`Editing`、`Viewing`、`Typing`、`Idle`）。 |
| `AvatarSrc` | `string?` | `null` | 可选头像图片地址或路径；为空时显示姓名首字母。 |
| `RingColor` | `Color?` | `null` | 可选的显式身份色环颜色；为 `null` 时按 FNV-1a 哈希分配确定性色板色。 |

## 相关组件

- [头像组](/arc/avatar-group)：用于展示无实时花名册弹窗的固定团队或经办人堆叠。
- [头像](/arc/avatar)：展示单个人员或智能体的圆形身份标识。
- [实时访客](/arc/live-visitors)：汇总展示匿名访客计数与地理分布的实时组件。
- [状态点](/arc/status-dot)：带几何形态变形与同步呼吸光晕的紧凑状态标记。
- [徽标](/arc/badge)：支持 7 种语义变体与可选状态圆点的紧凑药丸标签。

## 源码

- `src/AwA.Arc.Pro/Avatars/PresenceStack.cs`
- NuGet 包：`AwAUI.Arc.Pro`
