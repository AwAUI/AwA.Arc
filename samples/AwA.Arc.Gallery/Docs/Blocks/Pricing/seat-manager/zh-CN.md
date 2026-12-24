---
title: "席位管理"
summary: "团队席位账单管理卡片，包含 AvatarGroup 成员头像组、UsageMeter 席位配额条、实时滚动折算当日差价与月度总额的步进器、行内确认栏以及支持撤销恢复的待接受邀请操作。"
---

<Demo name="Seat manager" />

## 何时使用

`SeatManager` 是工作区账单页面中的团队席位管理区块。它在顶部通过 `AvatarGroup` 与汇总副标题呈现活跃成员、待接受邀请与空余席位，使用 `UsageMeter` 展示席位分配比例，提供 `-` / `+` 步进器在扣款前实时通过 `AnimatedCounter` 滚动预览 `"Prorated charge today"`（按 `delta * PricePerSeatMonthly * ProrationFraction` 计算）与 `"New monthly total"`，并在 `effectiveDelta != 0` 时展开行内 `"Cancel"` / `"Confirm seat update"` 确认栏；同时支持在下方列表中单次重发（发送后禁用并显示 `"Sent ✓"`）或撤回（`"Revoke"`）待接受邀请，并附带支持多次连续撤销的后进先出（LIFO）`"Undo"` 恢复条。

- **周期中按比例增减席位**：让管理员在确认变更前清楚看到当期剩余比例折算的当日应付款（`ProrationFraction`）以及下月起的周期总费用。
- **已占席位下限保护**：当 `targetSeats <= usedSeats` 时，减少席位（`-`）按钮自动禁用，防止将已购买席位减少到低于当前成员与待接受邀请的总数。
- **可逐条撤销的邀请撤回**：撤回待接受邀请会立即释放空余席位并将其压入 LIFO 撤销栈，底部弹出 `"Revoked invite for {email}"`（多次撤回时附带 `"({count} revoked)"`）提示栏与 `"Undo"` 恢复按钮，可逐条还原。

## 何时不用

- **管理成员角色、搜索名单或移除正式成员**：成员名录与访问控制请使用 [团队成员](/arc/team-members)。
- **跨订阅套餐对比或切换**：需要比较不同档位的功能与价格时，请使用 [套餐对比](/arc/plan-comparison) 或 [定价计算器](/arc/pricing-calculator)。
- **按用量或预付额度计费**：消耗型计费场景请使用 [额度充值](/arc/credit-topup) 或 [用量账单](/arc/usage-billing)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<SeatManager PricePerSeatMonthly="29"
             ProrationFraction="0.45"
             Class="max-w-2xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var seats = new SeatManager
{
    PricePerSeatMonthly = 24.0,
    ProrationFraction = 0.5,
    Class = "max-w-2xl mx-auto",
};
```

### 结构

- **页头栏**：用户组图标、`"Seat manager"` 标题、实时汇总副标题（`"{active} active members · {pending} pending · {open} open"`）以及右侧的 `AvatarGroup`（`Max = 5`、`Size = ControlSize.Small`）。
- **席位分配条**：`UsageMeter` 对比 `usedSeats` 与 `targetSeats`（`Unit = "seats"`）。
- **套餐席位步进与报价卡片**：展示 `"{PricePerSeatMonthly} / seat / month"`、包裹目标席位数的 `-` / `+` 步进按钮、两个 `AnimatedCounter` 金额读数（`Format = "N2"` 的 `"Prorated charge today"` 与 `Format = "N0"` 的 `"New monthly total"`），以及当 `effectiveDelta != 0` 时出现的 `"Cancel"` / `"Confirm seat update"` 确认行。
- **待接受邀请卡片**：列出每条 `PendingSeatInvite` 的邮箱、角色、相对发送时间（重发后变为 `"Resent just now"`）、`"Resend"`（发送后禁用并显示 `"Sent ✓"`）与 `"Revoke"` 按钮，以及撤销栈非空时显示的 LIFO `"Undo"` 恢复条。

### 组合与外壳属性

`SeatManager` 使用共享的 `arc-block-card` 外壳包裹内容。通过 `Class` 限制最大宽度或居中对齐，通过 `Rest` 透传 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **滚动金额与席位配额条**：增减席位步进器时，`"Prorated charge today"` 与 `"New monthly total"` 两个 `AnimatedCounter` 同步滚动更新；`.arc-block-bar` 沿 `--ease-arc-smooth` 在 320 ms 内平滑过渡 `UsageMeter` 填充宽度。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`。`ArcMotionLevel.Reduced` 将卡片与进度条动效收敛为 120 ms 透明度渐变；`ArcMotionLevel.Off` 立即应用所有金额、进度条与邀请列表变化。

## 无障碍与键盘

- **实时状态播报**：确认更新席位、重发邀请、撤回邀请以及点击撤销恢复均会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **键盘导航与步进器无障碍标签**：按 `Tab` 可依次聚焦 `-`（`aria-label="Decrease seats"`）与 `+`（`aria-label="Increase seats"`）步进按钮、条件显示的 `"Cancel"` / `"Confirm seat update"` 按钮、每条待接受记录的 `"Resend"`（已重发后禁用）与 `"Revoke"` 按钮，以及可见时的 `"Undo"` 按钮。
- **下限禁用保护**：当 `targetSeats <= usedSeats` 时，`-` 按钮自动设为禁用态，防止将已购买席位调低至低于实际占用席位数。

## API 参考

`SeatManager` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PricePerSeatMonthly` | `double` | `29` | 每个席位的月单价，用于计算当日折算差价与新的月度总计。 |
| `ProrationFraction` | `double` | `0.45` | 当前计费周期的剩余比例系数，与 `delta * PricePerSeatMonthly` 相乘得到当日折算费用。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `PendingSeatInvite` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Email` | `string` | `—` | 待接受邀请列表中展示的受邀人邮箱地址。 |
| `Role` | `string` | `—` | 显示在发送时间旁边的分配角色名称。 |
| `SentAgo` | `string` | `—` | 描述原始邀请发出时间的相对时间文本。 |
| `Resent` | `bool` | `false` | 指示当前会话中是否已重新发送该邀请；为 `true` 时状态显示为 `"Resent just now"`。 |

## 相关组件

- [团队成员](/arc/team-members)：包含搜索、角色切换与成员移除确认的完整工作区成员列表。
- [套餐对比](/arc/plan-comparison)：带月付/年付切换的多档位套餐对比卡片。
- [定价计算器](/arc/pricing-calculator)：面向新团队的按席位滑块定价计算器。
- [用量账单](/arc/usage-billing)：追踪当前订阅周期计量消耗与配额的账单区块。
- [额度充值](/arc/credit-topup)：支持余额滚动更新与自动充值的预付额度卡片。
- [用量仪表](/arc/usage-meter)：用于展示已占席位与总席位比例的基础进度条组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/SeatManager.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
