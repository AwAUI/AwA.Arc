---
title: "快捷控制中心"
summary: "紧凑的 360 × 396 快捷设置面板：磁贴可无缝形变展开为专注时段转盘或分频道通知详情，下方配有带橡胶拉伸手感的 28 段音量与字号调节条。"
---

<Demo name="ControlCenter" />

## 何时使用

`ControlCenter` 将工作区高频开关收拢在 `360 × 396` 紧凑控制面板中：上方为通栏 Focus 磁贴，中间为并排的 Notifications 与 Presenting 磁贴，底部是提示音音量与字号两条 28 段弹性刻度条。每个磁贴一键切换并实时显示语义状态（`"Until 12:13 PM"`、`"2 of 3 channels"`、`"Off"`）；点击 Focus 或 Notifications 右侧箭头按钮时，磁贴自身会平滑形变为铺满面板的二级详情视图，关闭后精准缩回原位。

- **状态栏或头像弹出菜单**：搭配 [Popover](/arc/popover) 使用，让用户一键开启专注倒计时、暂停通知或调整提示音。
- **可控专注时段设定**：在弹簧滑动模式栏中切换专注模式，通过 120 分钟旋转拨盘（每步 5 分钟）设置时长并启动、更新或结束会话。
- **双层级通知管理**：外层磁贴一键总控，下钻详情页则支持分频道开关以及 VIP 联系人放行列表（`People`）。
- **物理弹性滑条**：分段滑条 1:1 跟随拖拽，按住膨胀至 1.18 倍高度，在两端 `0` 与 `100` 处呈现柔韧拉伸阻力。

## 何时不用

- **完整的系统设置页面**：需要搜索过滤、分组导航与长段说明的多项配置请使用 [Switch](/arc/switch)、[Slider](/arc/slider) 与常规表单页。
- **单个独立开关选项**：仅需控制单一布尔项时直接使用 [Switch](/arc/switch)。
- **高精度数值输入**：需要输入精确小数或大范围数值时请使用带输入框的 [Slider](/arc/slider) 或 [Number field](/arc/number-field)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<ControlCenter Title="Studio controls"
               Volume="64"
               TextSize="100"
               AreNotificationsOn="true"
               IsPresenting="false"
               OnStateChange="@HandleStateChange" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var center = new ControlCenter
{
    Title = "Studio controls",
    Volume = 64,
    TextSize = 100,
    AreNotificationsOn = true,
    FocusModes =
    [
        new("drafting", "Drafting", "Long stretches for writing and sketching", 50),
        new("recharge", "Recharge", "Step back for a short break", 20),
    ],
    Channels =
    [
        new("comments", "Comments", "Mentions and replies", DefaultOn: true),
        new("builds", "Deployments", "Release and CI alerts", DefaultOn: true),
    ],
    People =
    [
        new("mara", "Mara Lind"),
        new("devon", "Devon Park"),
    ],
    OnStateChange = (state, reason) =>
    {
        appPrefs.Save(state, reason);
    },
};
```

### 结构与二级详情视图

1. **主控制磁贴网格**：`Focus` 占满整行（高 `84px`），展示模式图标、标题、实时状态与详情箭头；第二行为 `Notifications` 与 `Presenting`（高 `104px`）；底部两条 28 段刻度条分别调节 `Alert volume`（`0..100`）与 `Text size`（`85..130`，步长 `5`）。
2. **Focus 专注详情**：磁贴形变展开后提供 `FocusModes` 模式胶囊栏、120 分钟旋转拨盘（`5..120` 分钟，相对角度拖拽并吸附至 5 分钟刻度）、由 `TimeProvider` 计算的结束时间预览以及 `Start session` / `Update session` / `End session` 操作按钮。详情内调整均作为草稿编辑，点击关闭或按 `Escape` 会丢弃未应用的草稿。
3. **Notifications 通知详情**：顶部提供总开关，下方列出可独立切换的频道列表（总开关关闭时列表自动淡化至 `0.45` 不透明度但仍保持可交互），底栏展示重叠头像与始终放行的联系人摘要（传入空列表可隐藏）。
4. **紧凑与贴边模式**：当 `PanelWidth <= 312px` 或处于窄视口时收紧内边距并将转盘缩至 `150px`；设置 `IsFlush = true` 或在窄屏视口下可移除外框阴影与描边。

### 命令式方法与事件

- 可随时调用 `GetState()` 获取 `ControlCenterState` 完整快照，调用 `OpenDetail(ControlCenterDetail)` / `CloseDetail()` 从代码切换详情页，或调用 `StartFocus(modeId, minutes)` / `EndFocus()` 编程控制专注时段。
- 监听 `OnStateChanged` 或 `OnStateChange`（附带 `ControlCenterChangeReason`）、`OnDetailOpened` 与 `OnDetailClosed` 响应状态变化；所有文本均支持通过 `ControlCenterLabels` 本地化。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **磁贴到详情形变**：打开详情时磁贴边界盒沿无过冲弹簧（约 `0.75 s`）扩展至全面板大小，内容按最终尺寸排版避免拉伸变形，图标与标题平滑飞入详情页眉；关闭时即使中途打断也能保留速度优雅退回。
- **图标模糊弹出与状态滚动**：切换磁贴时图标和状态文字以方向性模糊交换过渡；按住刻度条时轨道膨胀至 `1.18×` 高度并在两端产生柔和弹性拉伸。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。**Reduced** 模式下详情改用原地淡入淡出并取消刻度条膨胀与按下缩放；**Off** 模式下所有状态立即切换到位。

## 无障碍与键盘

- 面板容器通过 `Title` / `Labels.PanelName` 命名；每个磁贴作为切换按钮播报标题与实时状态（如 `"Notifications, 2 of 3 channels"`）；展开详情时底层磁贴退出 Tab 顺序与交互树。
- 模式栏暴露 `role="radiogroup"`（`aria-checked`），转盘与刻度条均暴露完整滑块语义（`aria-valuenow`、`aria-valuemin`、`aria-valuemax`、`aria-valuetext`）。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在各磁贴、详情箭头与刻度条间切换，或在打开的详情面板内循环导航。 |
| `Enter` / `Space` | 切换当前磁贴、进入对应详情面板或激活详情按钮。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 在模式栏切换专注模式、以 `5 分钟`步进调节转盘，或按 `1%`/`5%` 步进调节刻度条。 |
| `PageUp` / `PageDown` | 以 `15 分钟`步进调节转盘，或按 4 个步长调节刻度条。 |
| `Home` / `End` | 跳至首尾模式、转盘 `5`/`120` 分钟极限或刻度条最小/最大值。 |
| `Escape` | 关闭当前详情面板，并将焦点归还至对应的箭头按钮。 |

## API 参考

`ControlCenter` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveDetail` | `ControlCenterDetail` | `None` | 当前展开的面板详情（`None`、`Focus` 或 `Notifications`）。 |
| `AreNotificationsOn` | `bool` | `true` | 通知总开关初始或受控状态。 |
| `FocusSession` | `ControlCenterFocusSession?` | `null` | 当前正在进行的专注时段对象，空闲时为 `null`。 |
| `InitialFocusMinutes` | `int?` | `null` | 指定 `InitialFocusModeId` 时可选的初始专注时长（分钟）。 |
| `InitialFocusModeId` | `string?` | `null` | 首次挂载时自动开启专注时段的模式 `Id`。 |
| `IsFlush` | `bool?` | `null` | 显式开启贴边无框模式（移除外边框、圆角、阴影与背景填充）。 |
| `IsPresenting` | `bool` | `false` | 是否处于演示模式（`"Popups held back"`）。 |
| `Labels` | `ControlCenterLabels` | `Default` | 可本地化与自定义的文案、时间格式及无障碍名称集合。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `PanelWidth` | `double?` | `null` | 显式面板宽度（上限 `360px`；`<= 312px` 进入紧凑间距模式）。 |
| `TextSize` | `int` | `100` | 文字缩放百分比（`85..130`，步长 `5`）。 |
| `TimeProvider` | `TimeProvider?` | `null` | 计算专注结束时间的时钟源（默认使用 `TimeProvider.System`）。 |
| `Title` | `string` | `"Studio controls"` | 面板无障碍名称（未显式传入 `Labels` 时生效）。 |
| `Volume` | `int` | `64` | 提示音音量百分比（`0..100`）。 |
| `Channels` | `IReadOnlyList<ControlCenterChannel>?` | `null` | 通知详情内展示的频道列表（默认使用 3 个内置示例频道）。 |
| `FocusModes` | `IReadOnlyList<ControlCenterFocusMode>?` | `null` | 专注详情模式栏展示的模式列表（默认使用 3 个内置示例模式）。 |
| `People` | `IReadOnlyList<ControlCenterPerson>?` | `null` | 通知详情底部展示的放行联系人列表（传入空列表可隐藏该行）。 |
| `OnDetailClosed` | `Action<ControlCenterDetail>?` | `null` | 详情面板开始关闭时触发。 |
| `OnDetailOpened` | `Action<ControlCenterDetail>?` | `null` | 详情面板开始展开时触发。 |
| `OnStateChange` | `Action<ControlCenterState, ControlCenterChangeReason>?` | `null` | 任意设置变更后触发，同时传入状态快照与变更原因 `ControlCenterChangeReason`。 |
| `OnStateChanged` | `Action<ControlCenterState>?` | `null` | 任意设置变更后触发，传入完整 `ControlCenterState` 快照。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |

公开方法：`GetState()`、`OpenDetail(ControlCenterDetail detail)`、`CloseDetail()`、`StartFocus(string? modeId = null, int? minutes = null)`、`EndFocus()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用磁贴形变弹簧、图标模糊弹出、刻度条膨胀与边界弹性拉伸。 |
| `Reduced` | `1` | 减弱动效：详情原地交叉淡入淡出，取消刻度条膨胀与磁贴按压缩放。 |
| `Off` | `2` | 关闭全部动效，详情与刻度条切换立即到位。 |

### `ControlCenterChangeReason`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `FocusStarted` | `0` | 通过磁贴或 `"Start session"` 启动专注时段。 |
| `FocusUpdated` | `1` | 通过 `"Update session"` 更新了进行中专注时段的模式或时长。 |
| `FocusEnded` | `2` | 通过磁贴或 `"End session"` 结束当前专注时段。 |
| `NotificationsToggled` | `3` | 通过磁贴或详情总开关切换了通知状态。 |
| `ChannelToggled` | `4` | 切换了某个通知频道的独立开关。 |
| `PresentingToggled` | `5` | 切换了演示模式磁贴状态。 |
| `VolumeChanged` | `6` | 提示音音量发生变更（拖拽时每经过 1 个整数格触发一次）。 |
| `TextSizeChanged` | `7` | 文字大小发生变更（拖拽时每经过 5% 步长触发一次）。 |

### `ControlCenterDetail`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 显示主磁贴网格与刻度条视图。 |
| `Focus` | `1` | 显示专注详情视图（模式切换、120 分钟转盘与时段控制按钮）。 |
| `Notifications` | `2` | 显示通知详情视图（总开关、频道列表与放行联系人行）。 |

### `ControlCenterChannel`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在 `ControlCenterState.Channels` 中索引频道的稳定标识符。 |
| `Label` | `string` | `—` | 频道行主标题。 |
| `Description` | `string?` | `null` | 显示在频道标题下方的可选投递说明。 |
| `DefaultOn` | `bool` | `true` | 频道开关的初始开启状态。 |

### `ControlCenterFocusMode`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 被 `ControlCenterFocusSession.ModeId` 引用的模式标识符。 |
| `Label` | `string` | `—` | 展示在模式栏与 Focus 磁贴上的简短模式名称。 |
| `Description` | `string` | `—` | 滚入模式栏下方的一句话模式说明。 |
| `DefaultMinutes` | `int` | `—` | 切换到该模式时转盘预选的默认专注分钟数。 |
| `Icon` | `SvgDocument?` | `null` | 显示在 Focus 磁贴与详情页眉的可选自定义 SVG 图标。 |

### `ControlCenterFocusSession`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ModeId` | `string` | `—` | 当前运行中的 `ControlCenterFocusMode` 标识符。 |
| `Minutes` | `int` | `—` | 设定的专注总时长（分钟，范围 `5..120`）。 |
| `Until` | `DateTimeOffset` | `—` | 计算出的结束时间戳，用于在 Focus 磁贴显示 `"Until ..."`。 |

### `ControlCenterPerson`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 联系人稳定标识符。 |
| `Name` | `string` | `—` | 用于生成头像首字母及底部放行摘要句的完整姓名。 |
| `Avatar` | `Bitmap?` | `null` | 可选头像位图（为 `null` 时在渐变背景上渲染姓名首字母）。 |

### `ControlCenterLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PanelName` | `string` | `"Quick settings"` | 显式传入 `Labels` 时面板使用的无障碍名称。 |
| `FocusTitle` | `string` | `"Focus"` | Focus 磁贴空闲标题及 Focus 详情页标题。 |
| `NotificationsTitle` | `string` | `"Notifications"` | Notifications 磁贴与详情页标题。 |
| `PresentingTitle` | `string` | `"Presenting"` | Presenting 磁贴标题。 |
| `Off` | `string` | `"Off"` | Focus 或 Presenting 关闭时显示的状态文案。 |
| `NotificationsPaused` | `string` | `"Paused"` | 通知总开关关闭时磁贴显示的状态文案。 |
| `PresentingOn` | `string` | `"Popups held back"` | 演示模式开启时磁贴显示的状态文案。 |
| `VolumeLabel` | `string` | `"Alert volume"` | 28 段提示音音量条上方的标签。 |
| `TextSizeLabel` | `string` | `"Text size"` | 28 段文字大小调节条上方的标签。 |
| `TextPreview` | `string` | `"Aa"` | 随 `TextSize` 实时缩放大小的示例字符。 |
| `FocusSettingsName` | `string` | `"Focus session settings"` | Focus 详情箭头按钮的无障碍名称。 |
| `ChannelSettingsName` | `string` | `"Notification channels"` | Notifications 详情箭头按钮的无障碍名称。 |
| `Close` | `string` | `"Close"` | 详情视图关闭按钮的无障碍名称。 |
| `ModeGroupName` | `string` | `"Mode"` | 专注模式单选分组的无障碍名称。 |
| `SessionLengthName` | `string` | `"Session length"` | 120 分钟专注转盘的无障碍名称。 |
| `MinutesUnit` | `string` | `"min"` | 转盘分钟数字后显示的单位文本。 |
| `StartSession` | `string` | `"Start session"` | 启动新专注时段的按钮文案。 |
| `UpdateSession` | `string` | `"Update session"` | 将草稿更改应用到运行中专注时段的按钮文案。 |
| `EndSession` | `string` | `"End session"` | 结束当前专注时段的按钮文案。 |
| `AllNotifications` | `string` | `"Every notification"` | Notifications 详情顶部总开关的标签文本。 |

### `ControlCenterState`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Volume` | `int` | `—` | 当前提示音音量（`0..100`）。 |
| `TextSize` | `int` | `—` | 当前文字大小百分比（`85..130`）。 |
| `AreNotificationsOn` | `bool` | `—` | 通知总开关当前是否开启。 |
| `IsPresenting` | `bool` | `—` | 演示模式当前是否处于开启状态。 |
| `ActiveFocusModeId` | `string?` | `null` | 当前活跃的专注模式 `Id`，未开启时为 `null`。 |
| `Focus` | `ControlCenterFocusSession?` | `null` | 当前专注时段详情，未开启时为 `null`。 |
| `Channels` | `IReadOnlyDictionary<string, bool>?` | `null` | 各频道 `Id` 及其当前开关状态的字典。 |
| `NotificationsOn` | `bool` | `—` | `AreNotificationsOn` 属性的别名。 |
| `Presenting` | `bool` | `—` | `IsPresenting` 属性的别名。 |

## 相关组件

- [Switch](/arc/switch)：用于单个带标签选项的标准开关原语。
- [Slider](/arc/slider)：适用于精确数值输入与步进调节的滑块控件。
- [Segmented control](/arc/segmented-control)：用于页面或工具栏内单选切换的分段控制器。
- [Popover](/arc/popover)：适合承载 `ControlCenter` 的点击弹出浮层容器。
- [Sheet stack](/arc/sheet-stack)：需要多层级下钻导航时使用的层叠弹层栈。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/ControlCenter.cs`
- NuGet 包：`AwAUI.Arc.Special`
