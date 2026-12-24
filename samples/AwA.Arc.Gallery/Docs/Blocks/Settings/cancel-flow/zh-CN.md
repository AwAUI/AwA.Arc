---
title: "取消订阅流程"
summary: "贴心的退订流程：询问原因、匹配挽留方案、展示到期影响、长按确认，并支持随时恢复。"
---

<Demo name="Cancel flow" />

## 何时使用

`CancelFlow` 将订阅取消过程拆解为结构清晰的四步向导（包裹在 `max-w-lg` 的 `BlockParts.Shell` 卡片 `arc-block-cancel-flow` 中）。它依次引导用户经过 **Reason（原因）**、按原因匹配的 **Offer（挽留方案）**、与 `RenewalDate` 绑定的 **Impact（影响说明）**，以及需要长按才能完成的 **Confirm（确认）**；同时在顶部栏与最终页脚始终保留一键返回的 `"Keep my plan"` 入口。

- **SaaS 订阅取消弹窗或独立页面**：从 [Billing overview](/arc/billing-overview) 触发退订流程，传入 `PlanName` 与 `RenewalDate`，让每个步骤都明确展示受影响的套餐与服务截止日期。
- **按原因匹配的挽留方案**：当用户选择 `"Taking a break between projects"`（`seasonal`）时，第 1 步展示 `"Pause option"`（`"Pause billing for 2 months at $0"`）；选择价格、缺少功能或更换工具等原因时，则展示 `"Loyalty offer"`（`"Stay on Pro with 30% off for 3 months"`）。
- **不可逆操作前的影响提示**：第 2 步使用 `AlertTone.Warning` 提示 `RenewalDate` 到期后变为只读的席位与暂停的功能，并说明数据不会自动删除、支持随时导出。
- **防误触长按确认与一键撤销**：第 3 步通过 `ButtonVariant.Danger` 的 `HoldToConfirm` 防止误点，完成取消后的结果页仍提供 `"Undo cancellation & keep plan"` 按钮以便立即恢复。

## 何时不用

- **就地移除单个成员、密钥或席位**：请在对应行旁使用 [Confirm morph](/arc/confirm-morph) 或 [Hold to confirm](/arc/hold-to-confirm)，无需四步流程。
- **在付费套餐之间升降级**：请使用 [Plan comparison](/arc/plan-comparison) 或 [Radio cards](/arc/radio-cards)，避免将降级呈现为退订。
- **无需收集原因或挽留的简单二次确认**：请直接使用 [Dialog](/arc/dialog) 配合确认/取消按钮。
- **收集注册后的多题偏好调研**：请使用 [Onboarding survey](/arc/onboarding-survey) 处理单选、多选与自由文本问卷。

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

<CancelFlow PlanName="Team Workspace"
            RenewalDate="Nov 1, 2026" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var cancelFlow = new CancelFlow
{
    PlanName = "Team Workspace",
    RenewalDate = "Nov 1, 2026",
    Class = "mx-auto",
};
```

### 结构与交互步骤

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.Heart` 图标、`"Cancel {PlanName}"` 标题、步骤计数 `"Step {n} of 4"`，以及可随时点击保留套餐的幽灵按钮 `"Keep my plan"`。
2. **步骤指示条（`Stepper`）**：显示四步进度（`Reason`、`Offer`、`Impact`、`Confirm`），已完成步骤呈 `StepStatus.Completed`，当前步骤呈 `StepStatus.Active`。
3. **第 0 步 — Reason**：显示 `"What's prompting the change?"` 与包含四个选项的 `RadioGroup`（`too-expensive`、`seasonal`、`missing-feature`、`switching`，默认选中 `"too-expensive"`）。
4. **第 1 步 — Offer**：展示带 `BadgeVariant.Accent` 标签的挽留方案面板：
   - 选中 `seasonal` 时：`"Pause option"` — `"Pause billing for 2 months at $0"`，主按钮为 `"Accept 2-month pause"`。
   - 选中其余原因时：`"Loyalty offer"` — `"Stay on Pro with 30% off for 3 months"`，主按钮为 `"Apply 30% discount"`。
   - 点击 `"No thanks, continue"` 进入第 2 步。
5. **第 2 步 — Impact**：展示 `"What changes on {RenewalDate}"`，配合 `AlertTone.Warning` 警告框（`"14 team seats will move to read-only"`）及 CSV/JSON 数据导出提示。
6. **第 3 步 — Confirm**：居中显示 `"Confirm subscription cancellation"`、危险色调 `HoldToConfirm`（`"Hold to cancel subscription"` -> `"Canceling..."` -> `"Canceled"`），以及页脚主按钮 `"Keep my plan"`。
7. **结果视图**：完成保留、暂停、折扣应用或预约取消后，卡片切换为居中的结果页（`canceled` 为警告时钟图标，其余为成功对勾图标），展示对应 `RenewalDate` 说明与重置按钮（`"Undo cancellation & keep plan"` 或 `"Restart flow"`）。

### 组合与外壳属性

`CancelFlow` 继承自 `AwAUI.UI.Component`，由 `BlockParts.Shell` 渲染根容器（`data-slot="arc-block-cancel-flow"`，`max-w-lg w-full`）。可通过 `Class` 调整对齐或宽度，通过 `Rest` 透传额外属性。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`, `--arc-warning-subtle`

## 动效

- 步骤切换、单选框高亮、警告面板及 `HoldToConfirm` 长按进度填充均遵循 `ArcThemeManager.MotionLevel`：**Full** 播放长按填充与控件过渡；**Reduced** 简化为快速透明淡变；**Off** 立即完成所有状态切换。

## 无障碍与键盘

- **结果状态播报**：进入任意结果态（`kept`、`paused`、`discounted`、`canceled`）时，内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）会播报结果标题。
- **长按防误触**：第 3 步采用 `HoldToConfirm`，需持续按住指针或在聚焦按钮上长按 `Space` / `Enter` 才会确认取消。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动至 `"Keep my plan"`、`RadioGroup` / 步骤操作、`"Back"` 与 `"Continue"` / `"Hold to cancel subscription"`；在 `RadioGroup` 内可使用 `ArrowUp` / `ArrowDown` 切换退订原因。

## API 参考

`CancelFlow` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PlanName` | `string` | `"Pro Workspace"` | 显示在标题栏与保留套餐结果文案中的订阅套餐名称。 |
| `RenewalDate` | `string` | `"Jun 1, 2026"` | 显示在影响摘要、确认提示与结果说明中的周期结束日期。 |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 相关组件

- [Billing overview](/arc/billing-overview)：展示当前套餐、付款方式和历史发票的账单概览，常作为退订入口。
- [Hold to confirm](/arc/hold-to-confirm)：最终确认步骤所用的长按确认原语。
- [Confirm morph](/arc/confirm-morph)：用于单个破坏性操作的轻量原地确认按钮。
- [Usage billing](/arc/usage-billing)：按量计费周期的费用、预测、柱状图与上限管理区块。
- [Onboarding survey](/arc/onboarding-survey)：支持单选、多选与自由文本的多步骤问卷向导。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/CancelFlow.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
