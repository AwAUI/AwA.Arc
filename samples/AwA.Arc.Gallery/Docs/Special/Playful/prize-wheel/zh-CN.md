---
title: "抽奖转盘"
summary: "带真实角动量物理的互动抽奖转盘：支持手势甩动、中心钮蓄力回拧、钉子拨动弹跳指针，以及升起可复制兑换码的奖励卡片。"
---

<Demo name="PrizeWheel" />

## 何时使用

`PrizeWheel` 把发放优惠或抽奖结果变成一段充满仪式感的物理体验。访客可以直接拨动轮盘甩出真实手速、按住金属质感中心钮（或按住 `Enter`/`Space`）蓄力回拧并填满强调色圆环，也可以通过 `Spin()` / `SpinTo(int)` 从代码发起抽奖。转盘按三次方曲线平稳减速，顶部锥形胶囊指针会与外圈每颗钉子碰撞弯曲并在高刚度阻尼弹簧上弹回抖动；停稳后中奖扇区切换为强调色，并升起带有一键复制兑换码与各档中奖率清单的奖励卡片。

- **上线发布与裂变拉新**：用折扣码或会员天数奖励新用户注册与分享邀请。
- **产品内里程碑时刻**：在用户完成新手任务或连续打卡后抽取多档权益之一。
- **展会与线下签到抽奖**：配合 `WinnerPicker` 与 `IsSingleSpin` 展示服务端审计抽选的单次抽奖结果。

## 何时不用

- **所有用户领取相同兑换码**：无需营造随机感，直接呈现优惠券卡片与 [Copy button](/arc/copy-button) 即可。
- **严谨的支付与结账流程**：概率抽奖会干扰严肃交易路径。
- **超过十个以上的奖项**：过多扇区会导致轮盘文字拥挤，建议合并小额奖项或改用列表展示。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<PrizeWheel Label="Launch reward wheel"
            SizesByWeight="false"
            Segments="@_segments"
            OnSpinCompleted="@HandleWon" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var wheel = new PrizeWheel
{
    Label = "Conference giveaway",
    SizesByWeight = false,
    IsSingleSpin = true,
    Segments =
    [
        new("early", "Early entry", "CONF-EARLY", 40.0, "Skip the queue at the keynote"),
        new("tote", "Tote bag", "CONF-TOTE", 25.0, "Pick one up at the merch stand"),
        new("coffee", "Free coffee", "CONF-COFFEE", 20.0, "Any drink at the lounge bar"),
        new("vip", "VIP pass", "CONF-VIP", 1.0, "Speaker dinner and backstage tour", IsFeatured: true),
    ],
    WinnerPicker = _ => serverDrawnIndex,
    OnSpinCompleted = (index, segment) => announcedPrize.Value = segment.Label,
};
```

### 扇区权重与服务端开奖

- **扇区占比**：`Segments` 从 12 点方向顺时针排布。`SizesByWeight`（默认 `true`）使扇区角度与 `Weight` 成正比；设为 `false` 则各扇区等宽，但仍按 `Weight` 抽取并在概率表内展示真实占比。设置 `IsFeatured = true` 可用 `AccentColor` 突显稀有头奖。
- **服务端指定中奖者**：传入 `WinnerPicker`（`Func<IReadOnlyList<PrizeWheelSegment>, int>`）即可让手势甩动与中心钮蓄力最终准确停在服务端返回的奖项上。搭配 `IsSingleSpin = true`，中奖后中心钮变为 `ClaimedText` 且隐藏 `"Spin again"`，直至调用 `ClearResult()`。
- **纯转盘与程序化控制**：设置 `IsPanelVisible = false` 隐藏右侧/下方信息面板（可用 `WheelSize` 固定直径），设置 `IsInteractive = false` 禁用手势后即可通过 `Spin()` 或 `SpinTo(int)`（遵循 `Duration` 与 `Turns`）从外部控盘。

### 响应式布局

- 控件宽度达到 `736px` 及以上时，奖励面板与概率列表并排显示在转盘旁（默认转盘最大直径 `480px`，可通过 `WheelSize` 固定）；低于 `736px` 时面板堆叠到下方，并在空间允许时将概率列表排成两列。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **手势甩动与蓄力回拧**：拖拽最后 100 ms 的角速度决定抛出力度；低于 `260 deg/s` 的轻拨会缓速滑回待机漂移并提示 `WeakHintText`。按住中心钮将在 1.1 s 内蓄满圆环并把轮盘逆向拧紧 14°，蓄力越久抛出越快。
- **钉子碰撞指针与飞出卡片**：子步长 SDF 碰撞使顶部指针遇到外圈钉子时最多弯曲约 30° 并在越过后回弹抖动，同时在每次经过 12 点位时触发 `OnTicked`。三次方缓出停稳后，中奖扇区在 360 ms 内过渡为强调色，奖励卡片沿物理弹簧（`SpringSpec.FromPhysical(74, 15)`）飞出落位。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。在 **Reduced** 与 **Off** 模式下关闭待机漂移与指针抖动，旋转立即落至目标扇区并直接呈现奖励卡片。

## 无障碍与键盘

- 转盘暴露 `role="button"` 与 `Label` 名称，图像层列出全部奖项与中奖概率；礼貌型 `aria-live` 状态区在开转、落奖、逐字母播报兑换码以及复制结果时提供语音反馈。
- 中奖结果不仅靠颜色区分：奖励卡片明确写出奖品名称，概率表中对应行同步高亮，实时区也会播报完整内容。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在转盘中心钮、奖励卡片的复制按钮与再转一次按钮间移动焦点。 |
| `Enter` / `Space`（长按并松开） | 按住期间蓄力填满圆环，松开即按当前蓄力启动旋转。 |

## API 参考

`PrizeWheel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 覆盖指针、精选扇区、蓄力环与中奖高亮的强调色。 |
| `ClaimedText` | `string` | `"Claimed"` | 单次抽奖模式（`IsSingleSpin`）中奖后中心钮显示的文案。 |
| `CodeAnnouncement` | `string` | `"Your code is {0}."` | 中奖扇区含兑换码时附加的无障碍播报格式（`{0}` 为逐字拼读的代码）。 |
| `CopiedText` | `string` | `"Copied"` | 复制按钮在复制成功后的提示文案。 |
| `CopyFailedText` | `string` | `"Copy failed"` | 复制失败时按钮显示的提示文案。 |
| `CopyText` | `string` | `"Copy code"` | 复制按钮的默认文案。 |
| `Description` | `string` | `"Every slice is a reward you can use right away."` | 首次旋转前显示在 `Title` 下方的说明文案。 |
| `DriftSpeed` | `double` | `1` | 首次旋转前的待机缓慢漂移速度倍率（`0` 表示静止）。 |
| `Duration` | `TimeSpan` | `4.8 s` | 程序化调用 `Spin()` 或 `SpinTo()` 时的旋转总时长。 |
| `HintText` | `string` | `"Drag the wheel and let go, or press and hold the hub."` | 显示在说明下方的手势操作提示。 |
| `IsDriftPaused` | `bool` | `false` | 暂停待机漂移，但不影响手势或程序化旋转。 |
| `IsInteractive` | `bool` | `true` | 是否允许拨动转盘、长按中心钮、键盘触发及点击 `"Spin again"`。 |
| `IsOddsVisible` | `bool` | `true` | 是否在奖励面板中显示各奖项概率列表。 |
| `IsPanelVisible` | `bool` | `true` | 是否在转盘旁或下方显示信息面板、奖励卡片与概率表。 |
| `IsSingleSpin` | `bool` | `false` | 是否限制为单次抽奖；为 `true` 时中奖后锁定转盘直到调用 `ClearResult()`。 |
| `Label` | `string` | `"Prize wheel"` | 转盘的无障碍名称。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `OddsTitle` | `string` | `"Odds"` | 概率列表上方的小标题。 |
| `PointerLength` | `double` | `29` | 400 单位坐标系中指针的长度。 |
| `RimWidth` | `double` | `16` | 400 单位坐标系中金属外圈的宽度。 |
| `SizesByWeight` | `bool` | `true` | 扇区夹角是否按 `Weight` 等比分配（`false` 时各扇区等宽）。 |
| `SpinAgainText` | `string` | `"Spin again"` | 奖励卡片中重玩按钮的文案。 |
| `SpinText` | `string` | `"Spin"` | 空闲状态下中心钮显示的文案。 |
| `SpinningText` | `string` | `"Spinning"` | 旋转开始时播报的实时状态文本。 |
| `Title` | `string` | `"Try your luck"` | 首次中奖前显示在侧边面板的标题。 |
| `Turns` | `int` | `5` | 调用 `Spin()` 或 `SpinTo()` 时的最少完整旋转圈数。 |
| `WeakHintText` | `string` | `"Too gentle. Give it a quicker flick."` | 甩动速度低于 `260 deg/s` 时显示的提示文案。 |
| `WheelSize` | `double?` | `null` | 显式指定转盘直径（逻辑像素）；为 `null` 时自适应最大 `480px`。 |
| `WonAnnouncement` | `string` | `"You won {0}."` | 转盘停稳后的无障碍播报格式（`{0}` 为奖品名称）。 |
| `Segments` | `IReadOnlyList<PrizeWheelSegment>?` | `null` | 从 12 点钟位置顺时针排列的扇区数据（推荐 6–10 项）。 |
| `OnCodeCopied` | `Action<PrizeWheelSegment>?` | `null` | 点击奖励卡片复制兑换码时触发。 |
| `OnReady` | `Action<PrizeWheel>?` | `null` | 挂载后回传 `PrizeWheel` 实例，方便调用 `Spin`、`SpinTo` 或 `ClearResult`。 |
| `OnSelectionChanged` | `Action<int, PrizeWheelSegment?>?` | `null` | `Result` 改变时触发（中奖传入 `(index, segment)`，重置传入 `(-1, null)`）。 |
| `OnSpinCompleted` | `Action<int, PrizeWheelSegment>?` | `null` | 转盘完全停稳在中奖扇区时触发。 |
| `OnTicked` | `Action?` | `null` | 每当一颗外圈钉子经过顶部指针时触发。 |
| `RandomSource` | `Func<double>?` | `null` | 可选的 `[0, 1)` 确定性随机数源（默认使用 `Random.Shared`）。 |
| `WinnerPicker` | `Func<IReadOnlyList<PrizeWheelSegment>, int>?` | `null` | 用户触发旋转时决定中奖索引的可选回调（如服务端抽奖）。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `Style` | `string?` | `null` | 附加到组件根元素的内联 CSS 样式。 |
| `Charge` | `double` | `0` | 只读属性，长按中心钮蓄力时的进度（`0..1`）。 |
| `DisplayHint` | `string` | `"Drag the wheel..."` | 只读属性，当前显示的提示文案（`HintText` 或 `WeakHintText`）。 |
| `Flap` | `double` | `0` | 只读属性，当前指针偏转角度（度）。 |
| `Highlight` | `double` | `0` | 只读属性，中奖扇区高亮过渡进度（`0..1`）。 |
| `IsCharging` | `bool` | `false` | 只读属性，指示当前是否正在按住中心钮蓄力。 |
| `IsClaimed` | `bool` | `false` | 只读属性，指示单次抽奖转盘是否已被领取锁定。 |
| `IsSpinning` | `bool` | `false` | 只读属性，指示转盘是否正在旋转。 |
| `Result` | `PrizeWheelSegment?` | `null` | 只读属性，当前中奖的 `PrizeWheelSegment`（未中奖或清除后为 `null`）。 |
| `ResultIndex` | `int` | `-1` | 只读属性，当前中奖扇区索引，未中奖为 `-1`。 |
| `Rotation` | `double` | `0` | 只读属性，转盘当前累计旋转角度（度）。 |
| `Ticks` | `int` | `0` | 只读属性，累计经过指针的钉子碰撞次数。 |

公开方法：`Spin()`、`SpinTo(int winnerIndex)`、`ClearResult()`、`SpinMedium()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整运行惯性旋转、钉子指针弹跳与奖励卡片飞出弹簧动画。 |
| `Reduced` | `1` | 减弱动效：关闭待机漂移与指针抖动，旋转立即停稳并原地淡入奖励卡。 |
| `Off` | `2` | 关闭全部动效，中奖状态立即切换到位。 |

### `PrizeWheelSegment`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 扇区的稳定标识符。 |
| `Label` | `string` | `—` | 沿扇区径向绘制并展示于概率表的简短奖项名称。 |
| `Code` | `string?` | `null` | 可选的可复制兑换码，显示在奖励卡片中。 |
| `Weight` | `double` | `1` | 相对中奖权重（设为 `0` 时永不中奖）。 |
| `Description` | `string?` | `null` | 显示在奖励卡片内的可选详细说明。 |
| `Color` | `Color?` | `null` | 可选的扇区自定义填充色。 |
| `IsFeatured` | `bool` | `false` | 是否使用 `AccentColor` 突出显示为头奖并在概率表中标注。 |
| `Foreground` | `Color?` | `null` | 可选的扇区文字颜色覆盖。 |
| `Detail` | `string?` | `null` | `Description` 属性的别名。 |
| `Fill` | `Color?` | `null` | `Color` 属性的别名。 |

## 相关组件

- [Slot text](/arc/slot-text)：用于揭晓数字与文案的老虎机滚动文本。
- [Copy button](/arc/copy-button)：无需抽奖、直接向用户提供统一直领兑换码的复制按钮。
- [Ticket tear](/arc/ticket-tear)：沿齿孔撕下票根完成核销的拟物门票。
- [Orbit logos](/arc/orbit-logos)：双层反向旋转的品牌徽章轨道与详情卡片。
- [Spoiler dust](/arc/spoiler-dust)：星尘遮挡点击吹散揭晓的剧透遮罩。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/PrizeWheel.cs`
- NuGet 包：`AwAUI.Arc.Special`
