---
title: "座位图选座"
summary: "在场馆或客舱平面图上挑选座位：按票价档位着色的分区、已售座位状态、带价格的图例、支持上限控制的选座交互，以及含服务费和总价的订单摘要。"
---

<Demo name="Seat map" />

## 何时使用

`SeatMap` 让用户在带中央过道的分级座位图中直接挑选座位，并在右侧摘要面板实时查看票价图例、可移除的已选座位标签、单座服务费与合计金额，点击预订后即刻启动 10 分钟（`10:00`）实时锁座倒计时。默认将 `A`–`F` 排映射到三个票价档位（`Front Orchestra`、`Main Floor` 与 `Mezzanine`），已占座位自动禁用，初始预选座位（`B3`、`B4`）可随时切换或清空；也可通过 `Tiers` 与 `Seats` 传入自定义座位布局。

- **演出、音乐会与大会购票**：让用户直观对比不同排次的票价档位，并在单笔限购上限（`MaxSelection`）内连座选票。
- **主题演讲或剧院选座**：清晰区分可选、已选与已售座位，并在进入结算前透明列出场馆与服务费。
- **按排编号的礼堂或空间预订**：利用中央过道分隔左右区域，快速定位行列编号。

## 何时不用

- **不对号入座的通票或自由席**：使用数量选择器或 [Pricing calculator](/arc/pricing-calculator) 会更直接。
- **管理团队订阅席位数量**：请使用 [Seat manager](/arc/seat-manager) 调整团队账号席位，而非物理场地座位。
- **锁座后的支付与结算表单**：选座完成后应衔接 [Checkout summary](/arc/checkout-summary) 或 [Checkout live](/arc/checkout-live)。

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

<SeatMap VenueTitle="Arc Design Keynote · Main Hall"
         EventSubtitle="Fri, Nov 14 · 7:30 PM · Up to 6 seats per order"
         MaxSelection="6"
         ServiceFeePerSeat="12.5" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var seatMap = new SeatMap
{
    VenueTitle = "Symphony Hall · Evening Gala",
    EventSubtitle = "Sat, Dec 6 · 8:00 PM · Max 4 seats per order",
    MaxSelection = 4,
    ServiceFeePerSeat = 15.0,
    Class = "max-w-5xl",
};
```

### 结构与状态

1. **顶部标题栏**：显示 `VenueTitle`、`EventSubtitle` 以及高亮的 `"Interactive Map"` 徽章。
2. **图例与舞台条**：在胶囊形 `"Stage"` 舞台标志上方展示各 `SeatTier`（默认为 `Front Orchestra` $165、`Main Floor` $110、`Mezzanine` $72）与 `Taken` 图例色块。
3. **座位网格**：按声明顺序依据 `SeatItem.Row` 分组渲染（默认 `A`–`F` 排、每排 `1`–`8` 座），当单排座位数不少于 8 时在正中自动插入过道间距。
4. **座位三种状态**：
   - **可选**：呈现对应票价档位边框与底色（`aria-pressed="false"`）。
   - **已选**：切换为高对比前景反色并轻微放大（`scale-105`、`aria-pressed="true"`）。
   - **已售**：显示删除线文字、禁用光标并设置 `disabled="true"`。
5. **右侧摘要面板**：包含已选计数徽章（`count / MaxSelection`，达到上限时切换为 `BadgeVariant.Warning`）、可点击移除的座位标签（如 `B3 · $165`）、票价小计、`Venue & booking fees` 服务费、等宽对齐的 `Total` 合计、`"Reserve seats"` 锁座按钮（点击后通过 `Root.Clock.Schedule` 启动 `"Held N seat(s) for MM:SS."` 10 分钟每秒倒计时提示，改选或清空会取消锁定，超时后自动结束并播报过期）以及 `"Clear selection"` 清空按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- 可选座位的边框与底色支持平滑过渡，已选座位通过 `scale-105 transition-transform` 呈现微放大反馈。
- 操作按钮与状态徽章继承 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）全局动效设置。

## 无障碍与键盘

- **完整无障碍名称与按下状态**：每个座位均为 `<button type="button">`，设置 `aria-pressed`（`"true"` 或 `"false"`）与完整 `aria-label`（例如 `"Seat B3, Front Orchestra, Selected"` 或 `"Seat A3, Front Orchestra, Taken"`），已售座位同时设置 `disabled="true"`。
- **实时状态播报**：增删座位、触发 `MaxSelection` 上限、清空选座、点击预订或锁座倒计时结束（`"Seat hold expired."`）都会向 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）写入播报消息。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 可在可用座位按钮、摘要区移除标签、`"Reserve seats"` 与 `"Clear selection"` 间切换焦点，按 `Enter` 或 `Space` 确认操作。

## API 参考

`SeatMap` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `VenueTitle` | `string` | `"Arc Design Keynote · Main Hall"` | 显示在区块顶部标题栏的主场馆或活动名称。 |
| `EventSubtitle` | `string` | `"Fri, Nov 14 · 7:30 PM · Up to 6 seats per order"` | 展示在主标题下方的场次时间与限购提示。 |
| `Tiers` | `IReadOnlyList<SeatTier>?` | `null` | 自定义票价档位集合；为 `null` 或空时回退为 `Front Orchestra`（$165）、`Main Floor`（$110）与 `Mezzanine`（$72）。 |
| `Seats` | `IReadOnlyList<SeatItem>?` | `null` | 按 `Row` 声明顺序分组展示的自定义座位集合；为 `null` 或空时回退为内置 48 个座位（`A1`–`F8`）。 |
| `MaxSelection` | `int` | `6` | 单次最多允许同时选中的座位数（最小限制为 `1`）。 |
| `ServiceFeePerSeat` | `double` | `12.5` | 摘要面板中按座计算的场馆与订票服务费单价。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `SeatTier`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 票价档位标识符（`"vip"`、`"std"` 或 `"bal"`）。 |
| `Label` | `string` | `—` | 显示在图例和座位 `aria-label` 中的档位名称。 |
| `Price` | `double` | `—` | 该档位单张座位的票面价格。 |
| `SwatchClass` | `string` | `—` | 应用于图例色块和可选座位的 Tailwind/Arc 样式类。 |

### `SeatItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 由排字母与座号组成的座位编号（例如 `"B3"`）。 |
| `Row` | `string` | `—` | 排号字母（`"A"` 至 `"F"`）。 |
| `Number` | `int` | `—` | 排内从 `1` 开始的座位序号。 |
| `TierId` | `string` | `—` | 关联的 `SeatTier` 档位标识符。 |
| `Taken` | `bool` | `false` | 标记该座位是否已被占用并禁用选择。 |

## 相关组件

- [Seat manager](/arc/seat-manager)：用于管理团队订阅席位数量，而非场馆物理座位。
- [Checkout summary](/arc/checkout-summary)：锁座后用于展示账单与完成支付的结算摘要区块。
- [Wallet card](/arc/wallet-card)：支付卡组件，支持冻结结霜、卡号显隐复制与月度消费额度。
- [Delivery tracker](/arc/delivery-tracker)：五阶段订单物流追踪卡片与扫描历史。
- [Turntable viewer](/arc/turntable-viewer)：48 帧 360° 玻璃音箱旋转展示卡片。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/SeatMap.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
