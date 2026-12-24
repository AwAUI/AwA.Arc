---
title: "撕票存根"
summary: "带真实齿孔撕线的活动门票：向下或向外拉动副券会逐孔撕出锯齿纸缘与纤维毛边，10 段弯曲纸片随之卷起并在撕下后旋落消失。"
---

<Demo name="TicketTear" />

## 何时使用

`TicketTear` 将一次性核销或入场检票转化为具有明确"不可逆定局感"的实体手势。向下或向右拖拽副券时，撕口沿着真实 `EvenOdd` 镂空齿孔逐孔撕裂并露出预设锯齿纸缘与松散纸纤维，已撕开部分利用副券实时快照渲染为 10 段式弯曲翻片。由于撕裂只能单向推进而无法拉回复原，这一手势本身就能传递不可撤销的核销语义，并在完全扯断后弹出、旋转下坠并淡出。

- **活动门票与登机牌**：演唱会门票、会议入场券与需要现场核销的通行证。
- **一次性优惠券与兑换卡**：通过实体撕票动作提升核销瞬间的惊喜感与仪式感。
- **不可逆签到确认**：撕下副券即触发后端核销或状态变更（`OnTorn` / `IsTorn`）。

## 何时不用

- **删除数据或大额付款等高风险操作**：危险操作需要清晰可读的确认说明，请使用 [Dialog](/arc/dialog) 或 [Hold to confirm](/arc/hold-to-confirm)。
- **仅作信息展示的票据摘要**：若不存在核销或一次性消费动作，普通的 [Card](/arc/card) 更加简洁。
- **需要频繁撤销重做的交互**：单向撕孔手势天然暗示动作不可回退。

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
@using AwAUI.UI

<TicketTear Label="Tear off stub to check in"
            StubWidth="104"
            OnTorn="@HandleCheckIn">
    <Body>
        <Div Class="flex flex-col gap-1">
            <Text Class="text-base font-semibold">Night of Paper Boats</Text>
            <Text Class="text-xs text-muted">OCT 24 · NORDIC HALL</Text>
        </Div>
    </Body>
    <Stub>
        <Text Class="font-mono text-xs font-semibold">BENCH 7C</Text>
    </Stub>
</TicketTear>
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var ticket = new TicketTear
{
    Label = "Tear off stub to board",
    StubWidth = 104.0,
    IsTorn = isCheckedIn.Value,
    Body = new Div
    {
        Class = "flex flex-col gap-1",
        Children =
        [
            new Text("Night of Paper Boats") { Class = "text-base font-semibold" },
            new Text("OCT 24 · NORDIC HALL") { Class = "text-xs text-muted" },
        ],
    },
    Stub = new Text("BENCH 7C") { Class = "font-mono text-xs font-semibold" },
    OnIsTornChanged = torn => isCheckedIn.Value = torn,
    OnTorn = () => auditLog.Add("Stub torn and validated"),
};
```

### 齿孔几何、纸张配色与受控状态

- **票身与副券排版**：票身通过 `Children` 或 `Body` 传入，副券通过 `Stub` 传入（省略时使用内置 `EventTitle`、`EventDate`、`Venue`、`Seat`、`StubCode` 默认内容）。副券宽度默认为 `104px`（`StubWidth`），内部文案宜简短精炼；票券最小高度由 `MinHeight`（默认 `148px`）保证。
- **纸张外观参数**：可分别配置 `Background`、`Foreground`、`StubBackground`（默认采用高对比 Oklab 混合色）、`StubForeground`、`BorderColor`、`BorderThickness`、`CornerRadius`、`NotchRadius`、`HoleRadius`、`HolePitch` 与 `PerforationInset`。齿孔与上下半圆缺口均为真实镂空，会透出门票下方的背景内容。
- **受控 `IsTorn` 与命令式方法**：副券脱落时触发一次 `OnTorn`，状态变化时触发 `OnIsTornChanged`。挂载时即传入 `IsTorn = true` 会直接呈现已撕票身且不触发动画与事件；由 `false` 变为 `true` 会自动撕下副券，由 `true` 变为 `false` 则重新附上一张新副券。也可通过 `Tear()` 与 `Reset()` 命令式驱动。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **单向逐孔撕裂**：向下或向外拖拽沿阻力较大一侧推进撕口，穿过每个齿孔中心并呈现出固定粗细双尺度锯齿边与纤维毛刺；提前松手时 10 段弯曲纸片会借助弹簧回弹大半距离，并保留已撕开的进度。
- **快甩与脱落物理**：以 `>= 700 px/s` 速度甩手、拖穿底边、按下 `Enter`/`Space` 或将 `IsTorn` 设为 `true`，剩余齿孔会加速连贯撕开；脱离后副券微微弹起、受重力下落、弹簧自旋并在 `500ms` 内在门票边界之外淡出。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。**Full** 运行 10 段弯曲翻片与下落物理；**Reduced** 以简洁裂缝跟随手指并在原地 `160ms` 淡出；**Off** 立即切换至 `Gone` 或 `Attached`。

## 无障碍与键盘

- 门票主体标记为 `role="group"`，可交互副券标记为 `role="button"` 并以 `Label` 命名；弯曲翻片截图标记为 `aria-hidden="true"`，确保读屏器仅朗读一次副券。
- 当副券在持有焦点状态下撕落时，焦点会自动转移回门票根容器而不丢失；同时 `aria-live="polite"` 实时区播报 `"Stub torn off"`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 聚焦可撕副券按钮（撕下后跳过）。 |
| `Enter` / `Space` | 自动撕下剩余副券并触发 `OnTorn`。 |

## API 参考

`TicketTear` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Background` | `Color?` | `null` | 票身纸张填充色（默认使用 `--arc-surface-raised`）。 |
| `BodyPadding` | `string?` | `null` | 票身内容区的 CSS 内边距字符串（默认 `"24px 25px"`）。 |
| `BorderColor` | `Color?` | `null` | 裁剪在纸张轮廓内的可选描边颜色。 |
| `BorderThickness` | `double` | `0` | 纸张边缘描边粗细（逻辑像素）。 |
| `CornerRadius` | `double` | `0` | 门票外轮廓圆角半径（逻辑像素）。 |
| `EventDate` | `string` | `"OCT 24 · 19:30"` | 未提供自定义 `Body`/`Children` 时展示的默认日期文案。 |
| `EventTitle` | `string` | `"Arc Design Systems Summit"` | 未提供自定义 `Body`/`Children` 时展示的默认活动标题。 |
| `Foreground` | `Color?` | `null` | 票身文字前景色（默认使用 `--arc-foreground`）。 |
| `HolePitch` | `double` | `10` | 相邻齿孔圆心的目标间距（像素）。 |
| `HoleRadius` | `double` | `2` | 单个圆形齿孔的半径（像素）。 |
| `IsTorn` | `bool?` | `null` | 受控撕离状态（初始 `true` 直接无副券；`false -> true` 撕开；`true -> false` 重置）。 |
| `Label` | `string` | `"Tear off stub"` | 可交互副券按钮的无障碍名称。 |
| `MinHeight` | `double` | `148` | 门票最小高度（像素），确保纵向容纳完整一排齿孔。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `NotchRadius` | `double` | `8` | 齿孔两端顶部与底部半圆缺口的半径。 |
| `PerforationInset` | `double` | `4.5` | 齿孔撕线距离副券左边缘的内缩距离。 |
| `Seat` | `string` | `"ROW 04 · SEAT 12"` | 未提供自定义 `Body`/`Children` 时展示的默认座位信息。 |
| `ShowActionFooter` | `bool?` | `null` | 是否显示门票下方的传统操作底栏（`null` 表示仅在默认示例模式下自动显示）。 |
| `StubBackground` | `Color?` | `null` | 副券纸张填充色（默认使用前景色与背景色的 Oklab 高对比混合色）。 |
| `StubCode` | `string` | `"ADMIT ONE · #4092"` | 省略 `Stub` 时打印的默认副券编号。 |
| `StubForeground` | `Color?` | `null` | 副券文字前景色（默认使用 `--arc-background`）。 |
| `StubPadding` | `string?` | `null` | 副券内容区的 CSS 内边距字符串（默认 `"12px 10px 12px 14px"`）。 |
| `StubWidth` | `double` | `104` | 可撕副券的宽度（逻辑像素）。 |
| `Venue` | `string` | `"Nordic Hall, Stage A"` | 未提供自定义 `Body`/`Children` 时展示的默认场馆名称。 |
| `Body` | `Node?` | `null` | 未使用 `Children` 时票身内容的单节点属性。 |
| `Stub` | `Node?` | `null` | 印在可撕副券上的内容节点（建议简短以适配约 104 px 宽度）。 |
| `OnIsTornChanged` | `Action<bool>?` | `null` | 撕离状态变更时触发（撕下传 `true`，重置传 `false`）。 |
| `OnTorn` | `Action?` | `null` | 副券从门票撕离脱手时触发一次。 |
| `Children` | `NodeList?` | `null` | 票身区域的自定义 AwAUI 子节点列表（优先级高于默认文案字段）。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `Style` | `string?` | `null` | 附加到门票根元素的可选内联 CSS 样式。 |
| `EffectiveIsTorn` | `bool` | `false` | 只读属性，当前实际生效的已撕离状态。 |
| `FlapAngle` | `double` | `0` | 只读属性，弯曲翻片当前的偏转弧度。 |
| `HolesTorn` | `int` | `0` | 只读属性，迄今已被撕开的齿孔数量。 |
| `Phase` | `TicketTearPhase` | `Attached` | 只读属性，副券当前所处的生命周期阶段。 |
| `ShowsFlap` | `bool` | `false` | 只读属性，指示已撕开部分是否正作为弯曲或下落翻片渲染。 |
| `TearProgress` | `double` | `0` | 只读属性，单调递增的撕离进度（`0..1`）。 |

公开方法：`Tear()`、`Reset()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用 10 段弯曲翻片、锯齿撕线与重力下落旋转退场动画。 |
| `Reduced` | `1` | 减弱动效：以简洁裂缝跟随拖拽并在原地 `160ms` 淡出。 |
| `Off` | `2` | 关闭全部动效，副券状态立即切换。 |

### `TicketTearPhase`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Attached` | `0` | 副券附着于票身且处于静止状态（可能保留早先部分撕开的进度）。 |
| `Held` | `1` | 指针正在主动拉动副券沿齿孔撕开。 |
| `Ripping` | `2` | 剩余齿孔正加速自动撕裂完成。 |
| `Falling` | `3` | 副券已脱落，正在弹起、受重力下坠、旋转并淡出。 |
| `Gone` | `4` | 副券已完全离开门票。 |

## 相关组件

- [Sticker peel](/arc/sticker-peel)：支持翘角撕揭与纸质背衬的模切贴纸墙。
- [Page curl](/arc/page-curl)：支持抓角折叠并实时渲染背面的翻页预览书册。
- [Hold to confirm](/arc/hold-to-confirm)：适合需要明确文字提示的高风险长按确认按钮。
- [Prize wheel](/arc/prize-wheel)：带真实惯性与指针拨动弹性的抽奖转盘。
- [Card](/arc/card)：适合只读票据与摘要展示的基础卡片容器。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/TicketTear.cs`
- NuGet 包：`AwAUI.Arc.Special`
