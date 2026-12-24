---
title: "消费预警"
summary: "带阈值提醒的预算管理面板：展示当前支出与预算及周期走势、带阈值刻度的进度条、预算滑块与规则编辑器，以及越线自动横幅。"
---

<Demo name="Spend alert" />

## 何时使用

`SpendAlert` 在 `BlockParts.Shell` 卡片（`arc-block-spend-alert`）中提供交互式月度预算监控与提醒配置。它将三项关键指标卡（**Current spend**、**Monthly budget**、**Projected cycle**）与带阈值刻度的进度条、实时预算 `Slider`（`$500`–`$3,000`）、越线自动提示 `Alert` 横幅以及可增删启停的 `AlertRule` 阈值列表整合在一起。

- **云资源或 API 月度预算护栏**：拖动月度预算滑块，即可实时观察各阈值对应的美元金额、进度条语义颜色（`bg-accent`、`bg-warning`、`bg-danger`）以及周期预测涨跌（`"+18% pace"`）联动更新。
- **多级通知渠道配置**：维护不同百分比的预警规则（如 `50%` Email、`80%` Email + Slack、`100%` Email + Slack + Webhook），支持逐条开关与 `"Triggered"` 触发状态徽章。
- **自定义阈值扩展**：输入整数百分比（`5%`–`100%`）并按 `Enter` 或点击 `"Add threshold"`，即可在进度条上实时增加对应刻度并参与越线判定，越界或重复值会显示内联校验错误。

## 何时不用

- **展示每日消费柱状图与分项计量超额明细**：请使用 [Usage billing](/arc/usage-billing)。
- **跨多部门或成本中心对比预算执行偏差**：请使用 [Budget variance](/arc/budget-variance)。
- **查看整个计费周期的消费预测曲线**：请使用 [Usage forecast](/arc/usage-forecast)。
- **仅需展示单条静态提示或瞬时消息**：请直接使用 [Alert](/arc/alert) 或 [Toast](/arc/toast)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SpendAlert Class="max-w-3xl mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var spendAlert = new SpendAlert
{
    Class = "max-w-3xl",
};
```

### 结构与交互状态

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.Bell` 图标、`"Monthly spend alert"` 标题、`"Track metered usage against your monthly budget and trigger alerts"` 副标题，以及占比徽章（`"{spendPct}% of budget"`，触发任意启用规则时为 `BadgeVariant.Warning`，否则为 `BadgeVariant.Success`）。
2. **三栏指标卡（`grid-cols-1 sm:grid-cols-3`）**：
   - **Current spend**：当前周期已支出金额（默认 `$820`）。
   - **Monthly budget**：随滑块实时调整的月度预算（默认 `$1,000`）。
   - **Projected cycle**：按 `spend * 1.18` 计算的周期预测总支出，附带 `"+18% pace"` 标识（未超预算为 `text-success`，超出则为 `text-danger`）。
3. **带阈值刻度的进度条与预算滑块**：
   - `h-3` 圆角进度条根据支出比例切换填充色（`>= 95%` 为 `bg-danger`，触发规则为 `bg-warning`，其余为 `bg-accent`），并在每个启用规则的 `Math.Clamp(r.Percent, 1, 99)%` 位置绘制竖向刻度线。
   - 下方 `Slider`（`Min = 500`、`Max = 3000`、`Step = 100`、`ShowValue = true`）可实时调节月度预算。
4. **越线预警横幅（`Alert`）**：当当前支出比例达到或超过最高已启用规则阈值时，自动显示 `AlertTone.Warning` 警告框（`"Spend crossed your {Percent}% threshold"`）。
5. **阈值规则编辑器与新增行**：按百分比升序排列 `AlertRule`，每行提供带 `aria-label="Toggle {Percent}% alert"` 的开关 `Switch`、百分比与折算金额、通知渠道说明、触发状态 `"Triggered"` 徽章及带 `aria-label="Remove {Percent}% alert"` 的删除按钮（`ArcIcons.X`）；底部提供百分比输入框（`"Threshold % (5–100)"`，支持 `OnSubmit` 回车提交）与 `"Add threshold"` 按钮。若输入非整数、超出 `5`–`100` 范围或与已有规则百分比重复，输入框会标记 `Invalid` 并显示内联错误提示（`"Enter a whole percentage between 5 and 100."` 或 `"An alert at {pct}% already exists."`），编辑输入时自动清除错误。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- `SpendAlert` 通过 `.arc-block-bar`（`arc-blocks.css` 中 `320ms var(--ease-arc-smooth)`）平滑过渡进度条宽度，并结合 `Slider` 与 `Switch` 响应 `ArcThemeManager.MotionLevel`：**Full** 播放条形填充与滑块动画；**Reduced** 将条形过渡简化为 `120ms` 淡变；**Off** 立即更新所有数值与宽度。

## 无障碍与键盘

- **实时状态播报**：`BlockAnnouncer`（`role="status"`、`aria-live="polite"`）会在新增规则校验出错时优先播报错误信息，否则在当前消费跨越任意已启用预警阈值时播报 `"Budget alert threshold crossed"`。
- **非纯色辅助表达与标签**：除进度条语义颜色外，同步提供 `"{spendPct}% of budget"`、`"Triggered"` 徽章、`Alert` 警告标题与具体金额，且每条规则的 `Switch` 与删除按钮均配置了描述性 `aria-label`。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动至预算 `Slider`、各规则行的 `Switch` 与删除 `Button`、`"Threshold % (5–100)"` `Input` 以及 `"Add threshold"` 按钮；在 `Slider` 上使用 `ArrowLeft` / `ArrowRight` 按 `$100` 步长调整预算，在输入框按 `Enter` 提交规则，使用 `Space` / `Enter` 切换开关或触发按钮。

## API 参考

`SpendAlert` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 配套类型

### `SpendAlert.AlertRule`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于行 `Key`、开关切换与删除过滤的唯一规则标识。 |
| `Percent` | `int` | `—` | 预算预警百分比阈值（通过编辑器新增时校验为 `5`–`100` 之间的整数）。 |
| `Channel` | `string` | `—` | 显示在阈值旁的通知渠道说明（如 `"Email + Slack"`）。 |
| `Enabled` | `bool` | `—` | 控制该规则是否在进度条上绘制刻度并参与越线判定。 |

## 相关组件

- [Usage billing](/arc/usage-billing)：按量计费周期概览，包含每日消费柱状图、分项用量条和可编辑消费上限。
- [Billing overview](/arc/billing-overview)：展示套餐卡片、付款方式编辑器与发票历史表格的账单概览。
- [Budget variance](/arc/budget-variance)：跨多部门预算与实际支出的差异对比区块。
- [Usage forecast](/arc/usage-forecast)：计费周期内的用量预测趋势图表区块。
- [Alert](/arc/alert)：触发预警时展示的内联横幅原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SpendAlert.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
