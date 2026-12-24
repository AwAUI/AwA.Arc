---
title: "Gesture onboarding"
summary: "交互式手势教学轮播：在可实操的 10:9 迷你界面上配合动态手势教练，手把手练习左滑归档、长按预览、双击点赞与下拉刷新。"
---

<Demo name="GestureOnboarding" />

## 何时使用

`GestureOnboarding` 让用户在引导卡片内亲手练习隐藏的触控与指针手势。每一页都将一个真实可交互的 10:9 迷你界面（左滑归档的收件箱行、长按弹出的相册预览、双击点赞的图文动态、下拉刷新的动态信息流）与半透明动态手势教练配对，无缝循环演示手势轨迹。一旦用户触碰或点击练习舞台，手势教练立刻避让；手势完成后自动勾选当前步骤、推进进度环，并在开启自动翻页时滑向下一页，最终以完成总结页收尾。

- **重度依赖触控、平板或触控板的应用首次引导**：直观教会左滑归档、长按预览等非显性交互。
- **新功能发现卡片与版本导览**：用可上手实操的微型界面替代静态图文说明。
- **设置中的手势帮助页**：让用户可以随时按自己的节奏重放与练习核心手势。

## 何时不用

- **纯图文功能公告或营销轮播**：请使用[轮播 (Carousel)](/arc/carousel)或[对话框 (Dialog)](/arc/dialog)。
- **多字段初始化向导**（账号注册、权限配置、成员邀请）：请使用[向导 (Wizard)](/arc/wizard)或[表单 (Form)](/arc/form)。
- **所有操作均为显性按钮的界面**：没有隐藏手势时不要用引导页阻断首次使用流程。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

不传 `Steps` 直接放置 `GestureOnboarding`，即可开箱获得全部四页精选手势引导。

```xml
@using AwA.Arc.Special

<GestureOnboarding Label="工作区手势导览"
                   AutoAdvance="true"
                   ShowSkip="true"
                   OnStepCompleted="@HandleStepCompleted"
                   OnCompleted="@HandleTourCompleted" />
```

### C# 代码用法与自定义步骤

当 `Steps` 为 `null` 或空集合时，控件调用 `GestureOnboarding.CreateDefaultSteps()`。你也可以传入自定义 `GestureOnboardingStep` 列表，仅保留产品真实支持的手势、重排顺序或自定义文案。通过 `OnReady` 拿到实例后，可调用 `Next()`、`Previous()`、`GoTo(index)`、`CompleteCurrentStep()`、`Skip()` 或 `Reset()`。

```csharp
using AwA.Arc.Special;

var onboarding = new GestureOnboarding
{
    Label = "工作区手势导览",
    AutoAdvance = true,
    ShowSkip = true,
    Steps =
    [
        new GestureOnboardingStep(
            Id: "archive",
            Gesture: GestureKind.Swipe,
            Title: "左滑归档",
            Description: "将未读消息向左拖过阈值即可归档并平滑收拢列表。",
            Hint: "向左滑动未读消息",
            CompletedLabel: "已归档",
            Label: "左滑"),
        new GestureOnboardingStep(
            Id: "refresh",
            Gesture: GestureKind.PullToRefresh,
            Title: "下拉刷新",
            Description: "顶着橡皮筋阻力向下拉动信息流直到圆环就绪，然后松手。",
            Hint: "向下拉动动态列表",
            CompletedLabel: "已刷新",
            Label: "下拉刷新"),
    ],
    OnStepCompleted = (step, index) => analytics.Track("gesture_learned", step.Id),
    OnSkipped = () => preferences.MarkSkipped(),
    OnCompleted = () => preferences.MarkOnboardingSeen(),
};
```

### 内置手势与教练调节

| 手势（`GestureKind`） | 迷你交互界面 | 完成方式 |
| --- | --- | --- |
| `Swipe` | 收件箱消息列表 | 将未读消息向左拖过阈值（或向左轻甩） |
| `PressAndHold` | 相册图片网格 | 按住高亮照片 600 ms 直至径向圆环填满 |
| `DoubleTap` | 图文动态卡片 | 在卡片任意位置 450 ms 内连续点击两次 |
| `PullToRefresh` | 动态信息流 | 顶着橡皮筋阻力向下拉过触发点后松手 |

- `AutoAdvance`（默认 `true`）会在手势完成后停顿 1.3 s 自动切换下一页；设为 `false` 可停留在成功状态由用户手动推进。
- `CoachDelay`（默认 2.4 s）控制一次未完成的尝试结束后，手势教练再次浮现前的等待时间。
- `Speed`（默认 `1.0`）调节教练动画速率；设为 `0` 或开启 `IsPaused="true"` 可将教练定格在经典关键姿态，同时保留完整手势练习功能。

## 结构与状态

1. **交互练习舞台**（`DrawingSurface`）：10:9 纵横比舞台画布（400 × 360 设计坐标系），手势完成时顶部居中浮出完成标签胶囊。
2. **步骤眉标与进度环**：顶部展示步骤序号（`"STEP 1 OF 4"` / `"COMPLETE"`）与 20 px 进度环，下方为标题、描述与提示徽章。
3. **步骤导航**：宽屏（`≥ 600 px`）右侧显示带编号的垂直步骤标签列；窄屏（`< 600 px` 或 `Compact="true"`）自动切换为水平延展圆点指示条。
4. **底部操作栏**：上一步按钮、可选跳过按钮（`ShowSkip="true"`）、下一步/完成按钮，以及总结页的重放按钮。

### 内容准则

只收录产品中真正存在的核心手势（通常 2–3 页效果最佳）；保持 `ShowSkip="true"` 让老用户随时跳过，并同时监听 `OnSkipped` 与 `OnCompleted` 持久化引导状态。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 单一 `UIClock` 仿真循环零每帧 DOM 重建地驱动所有物理效果：保留释放速度的左滑抛出与列表缝隙收拢、长按填环与欠阻尼预览浮起、以点击位置为中心的桃心爆发、带旋转刷新弧线的橡皮筋下拉阻力，以及带运动拖尾与同心触控涟漪的手势教练。
- 用户开始操作的瞬间教练立刻淡出让位；若未完成就松手，则在等待 `CoachDelay` 后重新出现；完成全部步骤后总结页绘制对勾徽章。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevel`）与 `IsPaused`：**Full** 播放全部教练轨迹、涟漪与舞台物理；**Reduced** 或 `IsPaused="true"` 时教练停在静态关键姿态且切换直接到位，所有练习手势仍可正常触发完成；**Off** 立即切换所有状态。

## 无障碍与键盘

- 外层容器为以 `Label` 命名的 `role="group"`；练习舞台为可聚焦的 `role="button"`，说明当前手势与等效键盘操作；步骤列表与圆点条采用 `role="tablist"` / `role="tab"` 并维护 `aria-selected`。
- 切换幻灯片、完成单步与完成全部引导均通过隐藏的礼貌型 `aria-live` 区域自动播报。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在练习舞台、步骤列表/圆点与上一步 / 跳过 / 下一步 / 重放按钮间移动焦点 |
| `ArrowLeft` / `Delete` / `Backspace`（左滑页） | 归档未读消息 |
| 长按 `Space` / `Enter`（长按页） | 填满长按圆环打开快速预览（`Escape` 关闭） |
| 连按两次 `Enter` / `Space`（双击页） | 触发桃心爆发并点赞动态 |
| `ArrowDown` / `Enter` / `Space`（下拉刷新页） | 触发刷新并滑入最新动态行 |
| 方向键 / `Home` / `End`（步骤标签上） | 在已启用的步骤页之间切换 |
| `Escape` | 若快速预览已打开则关闭它，否则在 `ShowSkip` 为 `true` 时跳过当前步骤 |

## API 参考

`GestureOnboarding` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 覆盖水波纹、轨迹、进度环、归档底托、点赞桃心与完成标记的强调色。 |
| `AutoAdvance` | `bool` | `true` | 手势完成后是否等待 1.3 s 自动滑向下一页。 |
| `CoachDelay` | `TimeSpan` | `2.4s` | 用户停止交互后动态手势教练重新出现前的等待时长。 |
| `Compact` | `bool?` | `null` | 布局模式覆盖；为 `null` 时在 600 px 宽度以下自动切换为上下堆叠紧凑布局。 |
| `CurrentIndex` | `int?` | `null` | 可选受控当前幻灯片索引。 |
| `IsCompleted` | `bool?` | `null` | 可选受控全部引导完成状态。 |
| `IsPaused` | `bool` | `false` | 将动态手势教练定格在经典关键姿态，同时保持交互练习可用。 |
| `Label` | `string` | `"Gesture onboarding"` | 引导轮播组的无障碍名称。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `ShowProgress` | `bool` | `true` | 是否显示步骤列表/圆点条与 20 px 完成进度环。 |
| `ShowSkip` | `bool` | `true` | 是否在未完成页面显示跳过按钮。 |
| `Speed` | `double` | `1` | 动态手势教练播放速度倍率（设为 `0` 时保持关键姿态静止）。 |
| `Steps` | `IReadOnlyList<GestureOnboardingStep>?` | `null` | 自定义手势幻灯片列表；默认使用四个内置手势步骤。 |
| `OnCompleted` | `Action?` | `null` | 整套引导完成时触发。 |
| `OnReady` | `Action<GestureOnboarding>?` | `null` | 挂载后触发，便于调用 `Next()`、`Previous()`、`GoTo()`、`CompleteCurrentStep()`、`Skip()` 或 `Reset()`。 |
| `OnSelectionChanged` | `Action<int>?` | `null` | 当前幻灯片索引变化时触发。 |
| `OnSkipped` | `Action?` | `null` | 点击跳过或按 `Escape` 跳过步骤时触发。 |
| `OnStepCompleted` | `Action<GestureOnboardingStep, int>?` | `null` | 单个手势步骤练习完成时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根容器的内联 CSS 样式。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整手势教练轨迹、触控涟漪与舞台弹簧物理效果。 |
| `Reduced` | `1` | 教练定格于静态关键姿态且过渡直接到位，所有手势仍可交互完成。 |
| `Off` | `2` | 关闭所有动效，舞台与教练状态立即切换。 |

### `GestureKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Swipe` | `0` | 横向拖动收件箱消息行超过阈值以触发归档。 |
| `PressAndHold` | `1` | 按住相册图块等待径向圆环填满以打开快速预览。 |
| `DoubleTap` | `2` | 双击媒体卡片在点击位置弹出弹簧桃心。 |
| `PullToRefresh` | `3` | 顶着橡皮筋阻力下拉动态列表触发旋转刷新并加载新行。 |

### `GestureOnboardingStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪步骤完成状态的唯一标识。 |
| `Gesture` | `GestureKind` | `—` | 该页面舞台所演示的交互手势类型。 |
| `Title` | `string` | `—` | 展示在舞台旁或下方的步骤标题。 |
| `Description` | `string` | `—` | 说明该手势用途的描述文案。 |
| `Hint` | `string` | `—` | 完成手势前展示的操作引导徽章文本。 |
| `CompletedLabel` | `string` | `—` | 手势完成后在徽章与舞台浮动胶囊中显示的完成标签。 |
| `Label` | `string?` | `null` | 简短步骤标签名称；省略时回退为 `Title`。 |
| `IsEnabled` | `bool` | `true` | 是否允许选中与练习该步骤。 |
| `IsVisible` | `bool` | `true` | 是否在轮播中显示该步骤。 |

## 相关组件

- [拉伸刷新 (Stretch refresh)](/arc/stretch-refresh)：用于真实动态信息流的生产级下拉刷新容器。
- [滑动确认 (Slide to confirm)](/arc/slide-to-confirm)：单次横向滑动确认控件。
- [轨迹画板 (Cursor trail draw)](/arc/cursor-trail-draw)：支持图形吸附的交互式手绘白板。
- [轮播 (Carousel)](/arc/carousel)：通用媒体与卡片轮播组件。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/GestureOnboarding.cs`
- NuGet 包：`AwAUI.Arc.Special`
