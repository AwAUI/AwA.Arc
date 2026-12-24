---
title: "社交证明通知堆叠 Social proof toast"
summary: "面向落地页与定价页的景深堆叠社交证明提示：每隔数秒从前方升起最新的试用、升级或已验证购买动态，指针悬停或键盘聚焦时暂停计时并展开以便阅读或关闭。"
---

<Demo name="Interactive Playground" />

## 何时使用

`SocialProofToast` 用于在营销页与转化页展示真实的实时客户动态——如新发起的 Pro 试用、团队席位升级或已验证购买。每隔 `Interval`（在 `InitialDelay` 之后），一条 64 px 高的新通知卡片从最前方升起，旧通知按层级向后退 `10 px` 并缩小 `5%`。当鼠标悬停或键盘焦点进入堆叠区时，停留倒计时自动暂停（保留剩余秒数），卡片组随之以 `8 px` 间距展开，方便访客阅读、点击（开启 `IsSelectable` 时）或关闭任意通知。

- **落地页与定价页**：展示近期真实用户的试用开启、付费升级或席位扩容动态。
- **新产品发布与候补名单页**：营造持续有团队加入的实时现场感。
- **结账侧边栏**：高亮来自企业或个人客户的已验证购买记录。

## 何时不用

- **对访客自身操作结果的即时反馈**（已保存、已复制、失败）：请使用 [Toast](/arc/toast)。
- **已登录工作区内的业务操作流**：请使用 [Activity feed](/arc/activity-feed)。
- **缺乏真实后端事件的页面**：捏造社交证明会损害用户信任，`Simulation` 仅限用于文档和设计预览。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与增长控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

将真实事件按时间从旧到新传给 `Events`，或者留空并在服务端 SSE/WebSocket 推送到达时调用 `Push(socialProofEvent)`。实际业务页面推荐将 `Position` 设为 `BottomLeft`、`BottomRight`、`TopLeft` 或 `TopRight`（顶部角落会向下堆叠），文档与流式布局预览则保留默认 `Inline`。

```xml
@using AwA.Arc.Special.Ai

<SocialProofToast Events="@_recentEvents"
                  Position="SocialProofToastPosition.BottomLeft"
                  MaxVisible="3"
                  IntervalMs="4000"
                  Limit="6"
                  IsSelectable="true"
                  OnSelect="@(ev => NavigateToCustomerStory(ev.Id))"
                  OnDismiss="@(ev => TrackDismiss(ev.Id))" />
```

```csharp
var stack = new SocialProofToast
{
    Events = recentSignups.Select(r => new SocialProofEvent(
        Id: r.Id,
        Name: r.FirstName,
        Action: r.Action,
        Meta: r.City,
        Time: r.CreatedAt,
        Actor: r.IsCompany ? SocialProofActor.Company : SocialProofActor.Person,
        IsVerified: r.IsPaid,
        VerifiedLabel: r.IsPaid ? "Verified purchase" : null)).ToList(),
    Position = SocialProofToastPosition.BottomRight,
    MaxVisible = 3,
    Interval = TimeSpan.FromSeconds(4.5),
    Limit = 8,
    OnShown = ev => analytics.Track("social_proof_impression", ev.Id),
    OnDismiss = ev => analytics.Track("social_proof_dismissed", ev.Id),
};

// 收到实时推送事件时立即推入牌堆最前方：
stack.Push(new SocialProofEvent("live-42", "Northwind Labs", "upgraded to 24 seats", "Team plan", "Just now", SocialProofActor.Company, true));
```

### 结构

1. **景深卡片堆**：最多同时展示 `MaxVisible`（`1..5`，默认 `3`）张 64 px 卡片，全部绘制在单个保留式 `DrawingSurface` 上；后方卡片逐层后退 `10 px`、缩小 `5%` 并用 `160 ms` 淡出被遮挡文本。
2. **行动者标识**：`SocialProofActor.Person` 显示为 36 px 圆形头像（首字母或底色），`SocialProofActor.Company` 显示为带 24 × 24 `Logo` 或首字母的圆角方块。
3. **单行主体句**：中等字重 `Name` 拼接 `Action`，超长以省略号截断。
4. **附加信息、时间与认证徽章**：展示 `Meta`、相对 `Time`（`Just now`、`4 min ago`、`2 h ago`）或原样 `TimeText`，以及对勾认证徽章（`IsVerified` / `VerifiedLabel`）。
5. **关闭按钮与底部停留进度线**：24 px 关闭按钮（悬停/聚焦时显示，触屏设备始终可见），以及最前方卡片底部细微的停留进度线（`ShowDwellHairline`）。

### 实时推送与命令式控制

调用 `Push(...)` 可立即将最新计费或注册事件置入牌堆最前方并重置停留计时；切换 `IsPaused` 可保留 `Remaining` 剩余时间暂停/恢复；调用 `Restart()` 可重置状态并从头重新播放动态流。

<Demo name="Live Push & Imperative Controls" />

### 模拟模式、本地化与设计 Token

离线预览可配置 `Simulation`（`SocialProofToastSimulation`），每条 `SocialProofToastSimulationEvent` 通过 `Ago` 偏移量在每轮循环开始时重新计算相对时间，避免时间文案随停留漂移。替换 `Labels` 为自定义的 `SocialProofToastLabels` 即可本地化区域名称、`"Verified"`、相对时间格式函数及关闭播报。

`SocialProofToast` 支持 `Class` 与 `Rest`，其保留式绘制面消费 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

`SocialProofToast` 将整组堆叠卡片绘制于单一保留式 `DrawingSurface`，由一个 `UIClock` 循环统一驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 新通知入场 | 向上升起 `16 px` 并淡入；后方卡片以无回弹 `MoveSpring`（`0.24 s`）后退 `10 px` 并缩小 `5%` | 淡入；后方卡片立即就位 | 立即切换 |
| 被遮挡的后方卡片文字 | `160 ms` 内淡出，防止文字重叠 | 相同 `160 ms` 淡出 | 立即切换 |
| 悬停 / 聚焦展开 | 以同一 `0.24 s` 无回弹弹簧按 `8 px` 间距展开 | 立即切换 | 立即切换 |
| 关闭与超出上限退出 | `160 ms` 淡出并微缩；其余卡片通过弹簧补齐空位 | 淡出；其余立即就位 | 立即切换 |

## 无障碍与键盘

- **非打扰区域**：堆叠容器暴露带名称的 `role="region"`（`"Recent activity"`）；新通知到达时不会每隔几秒打断读屏，仅在用户主动关闭某条通知时通过 `aria-live="polite"` 确认播报。
- **精准关闭命名与暂停保护**：每个关闭按钮都包含对应通知语句（如 `"Dismiss: Sofia started a Pro trial"`）；鼠标悬停或键盘聚焦在堆叠内时自动暂停轮播并展开卡片，确保阅读或操作时画面静止。
- **非纯色认证标识**：已验证购买始终以对勾图标配合文本标签展示，不依赖颜色区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过每条可见通知的关闭按钮（当 `IsSelectable="true"` 时也会经过卡片本身），焦点停留在内部期间轮播自动暂停。 |
| `ArrowUp` / `ArrowDown` | 在堆叠的多条通知之间移动焦点。 |
| `Enter` / `Space` | 在关闭按钮上关闭对应通知，或在开启 `IsSelectable` 的通知上触发 `OnSelect`。 |
| `Escape` | 关闭当前聚焦的通知（或最前方通知）并礼貌播报确认。 |

## API 参考

`SocialProofToast` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 是否自动按间隔轮播事件流（默认 `true`）。 |
| `ExpandOnHover` | `bool` | `true` | 鼠标悬停或持有键盘焦点时是否将堆叠卡片展开（默认 `true`）。 |
| `InitialDelay` | `TimeSpan` | `800ms` | 当 `Prefill` 为 `0` 时首条通知出现前的初始等待延迟。 |
| `Interval` | `TimeSpan` | `3.6s` | 两条通知之间的停留间隔；悬停或聚焦暂停期间保留剩余时间。 |
| `IntervalMs` | `int` | `3600` | 以毫秒计的通知间隔（与 `Interval` 双向同步）。 |
| `IsPaused` | `bool` | `false` | 从外部暂停轮播（例如打开模态框或 Cookie 横幅期间）。 |
| `IsSelectable` | `bool` | `false` | 是否允许点击每条通知卡片以触发 `OnSelect`。 |
| `Labels` | `SocialProofToastLabels` | `Default` | 区域名称、相对时间格式与关闭播报的完整本地化表。 |
| `Limit` | `int?` | `null` | 单次会话展示到指定数量后停止继续轮播（`null` 表示不限制）。 |
| `Loop` | `bool` | `true` | 播放到 `Events` 末尾后是否从头循环（默认 `true`）。 |
| `MaxVisible` | `int` | `3` | 屏幕上最多同时堆叠的通知数量（`1..5`，默认 `3`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `Position` | `SocialProofToastPosition` | `Inline` | 内联排版（`Inline`）或固定到视口四角（`BottomLeft`、`BottomRight`、`TopLeft`、`TopRight`）。 |
| `Prefill` | `int` | `0` | 挂载时无入场动画直接预先展示的通知条数。 |
| `ShowDwellHairline` | `bool` | `true` | 是否在最前方通知底部显示细微的停留倒计时进度线。 |
| `Simulation` | `SocialProofToastSimulation?` | `null` | 每次循环自动重算相对时间的模拟动态流。 |
| `Events` | `IReadOnlyList<SocialProofEvent>?` | `Default feed` | 按从旧到新排列的有序事件流；非空时优先于 `Simulation`。 |
| `OnDismiss` | `Action<SocialProofEvent>?` | `null` | 访客关闭某条通知时触发。 |
| `OnReady` | `Action<SocialProofToast>?` | `null` | 组件挂载后回调，返回当前实例以便命令式控制。 |
| `OnSelect` | `Action<SocialProofEvent>?` | `null` | 当 `IsSelectable` 为 `true` 且访客点击通知时触发。 |
| `OnShown` | `Action<SocialProofEvent>?` | `null` | 每条通知到达牌堆最前方时触发（用于曝光埋点统计）。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `IsCycling` | `bool` | `true` | 只读属性，指示当前停留计时器是否正在推进。 |
| `IsFanned` | `bool` | `false` | 只读属性，指示堆叠当前是否因悬停或聚焦处于展开状态。 |
| `IsHovered` | `bool` | `false` | 只读属性，指示鼠标指针当前是否悬停在堆叠上。 |
| `Remaining` | `double` | `0.8` | 只读属性，返回距离下一条通知切换的剩余秒数。 |
| `ShownCount` | `int` | `0` | 只读属性，返回本会话已展示的预填充与轮播通知总数。 |
| `VisibleEvents` | `IReadOnlyList<SocialProofEvent>` | `Empty` | 只读属性，按最前方优先返回当前在屏事件列表（不含正在退出的卡片）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 0.24 秒无回弹入场、景深退后、展开弹簧与 160 ms 淡入淡出。 |
| `Reduced` | `1` | 减弱动效：短时透明度淡化，禁用入场升起与弹簧位移。 |
| `Off` | `2` | 关闭动效：新卡片、展开与关闭操作立即到位。 |

### `SocialProofActor` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Person` | `0` | 个人用户：渲染为带姓名首字母或 `AvatarTint` 的圆形头像。 |
| `Company` | `1` | 企业或团队：渲染为带 `Logo` 或首字母徽标的圆角方块。 |

### `SocialProofEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 社交证明事件的唯一标识。 |
| `Name` | `string` | `—` | 以中等字重显示的个人名字或公司名称。 |
| `Action` | `string` | `—` | 简短具体的动作描述（如 `"started a Pro trial"`）。 |
| `Meta` | `string?` | `—` | 可选的单项上下文信息（如城市名或席位数）。 |
| `TimeText` | `string?` | `—` | 未设置 `Time` 时按原样显示的预格式化时间文本。 |
| `Actor` | `SocialProofActor` | `—` | 指定行动者渲染为 `Person`（圆形）或 `Company`（圆角方块）。 |
| `IsVerified` | `bool` | `—` | 是否在时间旁显示已验证对勾徽章。 |
| `VerifiedLabel` | `string?` | `—` | 覆盖 `Labels.Verified` 的自定义认证标签（如 `"Verified purchase"`）。 |
| `Time` | `DateTimeOffset?` | `—` | 事件发生时间戳，动态格式化为 `"Just now"`、`"4 min ago"` 等。 |
| `Logo` | `SvgDocument?` | `—` | 当 `Actor` 为 `Company` 时绘制的可选 24 × 24 描边 SVG 标志。 |
| `AvatarTint` | `Color?` | `—` | 头像或首字母方块的可选自定义背景底色。 |
| `ShowsVerified` | `bool` | `—` | 当 `IsVerified` 为 `true` 或 `VerifiedLabel` 非空时为 `true` 的计算属性。 |
| `Sentence` | `string` | `—` | 用于界面展示与无障碍播报的拼接单行文本（`"{Name} {Action}"`）。 |

### `SocialProofToastLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | 通知堆叠容器的 `aria-label` 无障碍区域名称。 |
| `Verified` | `string` | `—` | 未提供自定义 `VerifiedLabel` 时的默认认证徽章文案。 |
| `Separator` | `string` | `—` | `Meta` 与时间戳之间的分隔符号。 |
| `JustNow` | `string` | `—` | 一分钟以内事件的相对时间文案。 |
| `MinutesAgo` | `Func<long, string>` | `—` | 分钟前时间戳格式化函数（如 `"4 min ago"`）。 |
| `HoursAgo` | `Func<long, string>` | `—` | 小时前时间戳格式化函数（如 `"2 h ago"`）。 |
| `DaysAgo` | `Func<long, string>` | `—` | 天前时间戳格式化函数（如 `"3 d ago"`）。 |
| `Dismiss` | `Func<string, string>` | `—` | 关闭按钮的无障碍名称格式化函数（`"Dismiss: {sentence}"`）。 |
| `DismissedStatus` | `Func<string, string>` | `—` | 关闭一条通知后礼貌实时播报的格式化函数。 |

### `SocialProofToastPosition` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Inline` | `0` | 保持在文档排版流内并填满容器宽度（适合文档与预览展示）。 |
| `BottomLeft` | `1` | 固定于视口左下角，距边缘 24 px。 |
| `BottomRight` | `2` | 固定于视口右下角，距边缘 24 px。 |
| `TopLeft` | `3` | 固定于视口左上角，距边缘 24 px；卡片向下堆叠。 |
| `TopRight` | `4` | 固定于视口右上角，距边缘 24 px；卡片向下堆叠。 |

### `SocialProofToastSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SocialProofToastSimulationEvent>` | `—` | 按从旧到新排列、带相对 `Ago` 偏移的模拟事件列表。 |

### `SocialProofToastSimulationEvent` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Event` | `SocialProofEvent?` | `—` | 事件模板，每轮循环会将其 `Time` 重算为当前时间减去 `Ago`。 |
| `Ago` | `TimeSpan` | `—` | 距离每轮开始的时间偏移量，确保 `"14 min ago"` 等文案不会漂移。 |

## 相关组件

- [Toast](/arc/toast)：用于响应访客自身即时操作的轻量通知提示。
- [Activity feed](/arc/activity-feed)：已登录工作区内的按时间顺序排列的活动动态列表。
- [Avatar](/arc/avatar)：圆形用户头像或首字母徽标。
- [Referral card](/arc/referral-card)：带漏斗统计与里程碑进度的推荐奖励卡片。
- [Live visitors](/arc/live-visitors)：紧凑的实时在线访客数指示组件。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/SocialProofToast.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
